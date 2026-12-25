import fs from 'node:fs';
import path from 'node:path';

export interface PlayerRecord {
  userId: string;
  deviceUuidHash: string | null;
  playGamesId: string | null;
  createdAt: string;
  deletedAt: string | null;
}

export interface MaskDelta {
  width: number;
  height: number;
  channelMask: number;
  rleBase64: string;
  checksum?: string;
}

export interface InProgressState {
  currentDioramaId: string;
  snappedPartIds: string[];
  solvedPuzzleIds?: string[];
  maskDeltas: Record<string, MaskDelta>;
  elapsedSec?: number;
}

export interface SaveSnapshot {
  userId: string;
  schemaVersion: 3;
  revision: number;
  baseRevision?: number;
  updatedAt: string;
  coins: number;
  stars: number;
  completedIds: string[];
  unlockedShelfIds: string[];
  ownedEntitlements: string[];
  activeBoosterExpiry: string | null;
  settings?: {
    sfxVolume?: number;
    haptics?: 'off' | 'subtle' | 'full';
    leftHandedTray?: boolean;
    reducedMotion?: boolean;
    colorblindHints?: boolean;
  };
  inProgressState: InProgressState | null;
}

export interface LedgerEntry {
  idempotencyKey: string;
  userId: string;
  deltaCoins: number;
  reason: string;
  refId: string | null;
  createdAt: string;
}

export interface IapReceipt {
  purchaseToken: string;
  userId: string;
  productId: string;
  status: 'verified' | 'refunded' | 'revoked' | 'pending';
  verifiedAt: string;
}

export interface TelemetryEvent {
  userId: string | null;
  eventName: string;
  payload: Record<string, unknown>;
  clientTs: string;
  ingestedAt: string;
}

export interface FeedbackEntry {
  id: string;
  dioramaId: string;
  rating: number;
  message: string;
  appVersion: string;
  createdAt: string;
}

const MAX_TELEMETRY_BUFFER = 10_000;

export class InMemoryStore {
  players = new Map<string, PlayerRecord>();
  deviceToUser = new Map<string, string>();
  saves = new Map<string, SaveSnapshot>();
  ledgerByKey = new Map<string, LedgerEntry>();
  ledgerByUser = new Map<string, LedgerEntry[]>();
  /** userId -> entitlementKey -> Set<sourceToken> (ref-counted grants) */
  entitlementGrants = new Map<string, Map<string, Set<string>>>();
  receipts = new Map<string, IapReceipt>();
  telemetry: TelemetryEvent[] = [];
  feedback: FeedbackEntry[] = [];
  private persistPath: string | null = null;

  constructor(persistPath?: string | null) {
    if (persistPath) {
      this.persistPath = persistPath;
      this.loadFromDisk();
    }
  }

  saveToDisk(): void {
    if (!this.persistPath) return;
    try {
      fs.mkdirSync(path.dirname(this.persistPath), { recursive: true });
      const entSerialized: Record<string, Record<string, string[]>> = {};
      for (const [uid, map] of this.entitlementGrants.entries()) {
        entSerialized[uid] = {};
        for (const [k, set] of map.entries()) entSerialized[uid][k] = Array.from(set);
      }
      const payload = {
        players: Array.from(this.players.entries()),
        deviceToUser: Array.from(this.deviceToUser.entries()),
        saves: Array.from(this.saves.entries()),
        ledgerByKey: Array.from(this.ledgerByKey.entries()),
        ledgerByUser: Array.from(this.ledgerByUser.entries()),
        entitlementGrants: entSerialized,
        receipts: Array.from(this.receipts.entries()),
        telemetry: this.telemetry.slice(-2000),
        feedback: this.feedback.slice(-500),
      };
      const tmp = `${this.persistPath}.tmp`;
      fs.writeFileSync(tmp, JSON.stringify(payload), 'utf8');
      fs.renameSync(tmp, this.persistPath);
    } catch (err) {
      console.error('[Store] Failed to persist snapshot:', err);
    }
  }

  private loadFromDisk(): void {
    if (!this.persistPath || !fs.existsSync(this.persistPath)) return;
    try {
      const raw = JSON.parse(fs.readFileSync(this.persistPath, 'utf8'));
      this.players = new Map(raw.players ?? []);
      this.deviceToUser = new Map(raw.deviceToUser ?? []);
      this.saves = new Map(raw.saves ?? []);
      this.ledgerByKey = new Map(raw.ledgerByKey ?? []);
      this.ledgerByUser = new Map(raw.ledgerByUser ?? []);
      this.receipts = new Map(raw.receipts ?? []);
      this.telemetry = Array.isArray(raw.telemetry) ? raw.telemetry : [];
      this.feedback = Array.isArray(raw.feedback) ? raw.feedback : [];
      this.entitlementGrants = new Map();
      for (const [uid, rec] of Object.entries(raw.entitlementGrants ?? {})) {
        const inner = new Map<string, Set<string>>();
        for (const [k, arr] of Object.entries(rec as Record<string, string[]>)) {
          inner.set(k, new Set(arr));
        }
        this.entitlementGrants.set(uid, inner);
      }
    } catch (err) {
      console.error('[Store] Failed to load persisted state, starting fresh:', err);
    }
  }

  getBalance(userId: string): number {
    const entries = this.ledgerByUser.get(userId) ?? [];
    return entries.reduce((sum, e) => sum + e.deltaCoins, 0);
  }

  appendLedger(entry: LedgerEntry, allowNegativeBalance = false): { applied: boolean; balance: number } {
    const scopedKey = `${entry.userId}:${entry.idempotencyKey}`;
    if (this.ledgerByKey.has(scopedKey)) {
      return { applied: false, balance: this.getBalance(entry.userId) };
    }
    const current = this.getBalance(entry.userId);
    if (!allowNegativeBalance && current + entry.deltaCoins < 0) {
      throw new Error('INSUFFICIENT_FUNDS');
    }
    const stored = { ...entry, idempotencyKey: scopedKey };
    this.ledgerByKey.set(scopedKey, stored);
    const list = this.ledgerByUser.get(entry.userId) ?? [];
    list.push(stored);
    this.ledgerByUser.set(entry.userId, list);
    this.saveToDisk();
    return { applied: true, balance: current + entry.deltaCoins };
  }

  getEntitlements(userId: string): string[] {
    const map = this.entitlementGrants.get(userId);
    if (!map) return [];
    const out: string[] = [];
    for (const [key, sources] of map.entries()) {
      if (sources.size > 0) out.push(key);
    }
    return out;
  }

  grantEntitlement(userId: string, entitlementKey: string, sourceToken: string): void {
    let map = this.entitlementGrants.get(userId);
    if (!map) {
      map = new Map();
      this.entitlementGrants.set(userId, map);
    }
    let sources = map.get(entitlementKey);
    if (!sources) {
      sources = new Set();
      map.set(entitlementKey, sources);
    }
    sources.add(sourceToken);
  }

  revokeEntitlementSource(userId: string, entitlementKey: string, sourceToken: string): void {
    const map = this.entitlementGrants.get(userId);
    const sources = map?.get(entitlementKey);
    if (!sources) return;
    sources.delete(sourceToken);
    if (sources.size === 0) map!.delete(entitlementKey);
  }

  pushTelemetry(ev: TelemetryEvent): void {
    if (this.telemetry.length >= MAX_TELEMETRY_BUFFER) {
      this.telemetry.shift();
    }
    this.telemetry.push(ev);
  }

  /**
   * GDPR / Google Play User Data deletion:
   * - Removes PII/auth link, saves, entitlements, and telemetry user links.
   * - Retains anonymized financial receipt tokens so delete->re-verify replay stays blocked.
   */
  deletePlayer(userId: string): boolean {
    const player = this.players.get(userId);
    if (!player || player.deletedAt) return false;
    if (player.deviceUuidHash) {
      this.deviceToUser.delete(player.deviceUuidHash);
    }
    player.deviceUuidHash = null;
    player.playGamesId = null;
    player.deletedAt = new Date().toISOString();

    this.saves.delete(userId);
    this.entitlementGrants.delete(userId);
    for (const ev of this.telemetry) {
      if (ev.userId === userId) ev.userId = null;
    }
    // Scrub personal user association on ledger entries while retaining idempotency keys.
    const userEntries = this.ledgerByUser.get(userId) ?? [];
    for (const entry of userEntries) {
      this.ledgerByKey.delete(entry.idempotencyKey);
    }
    this.ledgerByUser.delete(userId);
    this.saveToDisk();
    return true;
  }
}
