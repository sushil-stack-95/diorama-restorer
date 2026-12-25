import type { InMemoryStore, SaveSnapshot } from '../store/inMemoryStore.ts';

export interface SaveUpsertResult {
  status: 200 | 400 | 409;
  snapshot?: SaveSnapshot;
  mergedHint?: SaveSnapshot;
  error?: string;
}

const MAX_MASK_DELTAS = 32;
const MAX_RLE_LENGTH = 32_768;

function union(a: unknown, b: unknown): string[] {
  const la = Array.isArray(a) ? a.filter((x): x is string => typeof x === 'string') : [];
  const lb = Array.isArray(b) ? b.filter((x): x is string => typeof x === 'string') : [];
  return Array.from(new Set([...la, ...lb]));
}

function isValidInProgressState(state: unknown): boolean {
  if (state === null || state === undefined) return true;
  if (typeof state !== 'object') return false;
  const s = state as Record<string, unknown>;
  if (typeof s.currentDioramaId !== 'string' || !/^diorama_[0-9]{3,}$/.test(s.currentDioramaId)) {
    return false;
  }
  if (!Array.isArray(s.snappedPartIds)) return false;
  if (!s.maskDeltas || typeof s.maskDeltas !== 'object' || Array.isArray(s.maskDeltas)) {
    // Explicitly reject array-shaped maskDeltas (must be Record<partId, MaskDelta>).
    return false;
  }
  const entries = Object.entries(s.maskDeltas as Record<string, unknown>);
  if (entries.length > MAX_MASK_DELTAS) return false;
  for (const [, delta] of entries) {
    if (!delta || typeof delta !== 'object') return false;
    const d = delta as Record<string, unknown>;
    if (
      typeof d.width !== 'number' || d.width < 16 || d.width > 512 ||
      typeof d.height !== 'number' || d.height < 16 || d.height > 512 ||
      typeof d.channelMask !== 'number' || d.channelMask < 1 || d.channelMask > 15 ||
      typeof d.rleBase64 !== 'string' || d.rleBase64.length > MAX_RLE_LENGTH
    ) {
      return false;
    }
  }
  return true;
}

export function getOrCreateSave(store: InMemoryStore, userId: string): SaveSnapshot {
  const existing = store.saves.get(userId);
  if (existing) {
    return {
      ...existing,
      coins: store.getBalance(userId),
      ownedEntitlements: store.getEntitlements(userId),
    };
  }
  const fresh: SaveSnapshot = {
    userId,
    schemaVersion: 3,
    revision: 0,
    updatedAt: new Date().toISOString(),
    coins: store.getBalance(userId),
    stars: 0,
    completedIds: [],
    unlockedShelfIds: ['shelf_vintage_garage'],
    ownedEntitlements: store.getEntitlements(userId),
    activeBoosterExpiry: null,
    settings: {
      sfxVolume: 0.85,
      haptics: 'subtle',
      leftHandedTray: false,
      reducedMotion: false,
      colorblindHints: false,
    },
    inProgressState: null,
  };
  store.saves.set(userId, fresh);
  return fresh;
}

/**
 * Optimistic concurrency save reconciliation (SDD v1.1 + QA Fixes):
 * - Rejects malformed inProgressState / array maskDeltas with 400.
 * - Rejects impossible future baseRevision (> server.revision) with 409.
 * - Never trusts client clock (server state wins on inProgressState conflict unless user chooses).
 * - Coins and entitlements remain strictly server-authoritative.
 */
export function upsertSave(
  store: InMemoryStore,
  userId: string,
  incoming: Partial<SaveSnapshot>
): SaveUpsertResult {
  if (!isValidInProgressState(incoming.inProgressState)) {
    return { status: 400, error: 'INVALID_IN_PROGRESS_STATE' };
  }

  const current = getOrCreateSave(store, userId);
  const rawBase = incoming.baseRevision ?? incoming.revision ?? 0;
  if (typeof rawBase !== 'number' || !Number.isInteger(rawBase) || rawBase < 0) {
    return { status: 400, error: 'INVALID_BASE_REVISION' };
  }

  if (rawBase !== current.revision) {
    const mergedHint: SaveSnapshot = {
      ...current,
      coins: store.getBalance(userId),
      stars: Math.max(current.stars, typeof incoming.stars === 'number' ? Math.max(0, Math.trunc(incoming.stars)) : 0),
      completedIds: union(current.completedIds, incoming.completedIds),
      unlockedShelfIds: union(current.unlockedShelfIds, incoming.unlockedShelfIds),
      ownedEntitlements: store.getEntitlements(userId),
      settings: incoming.settings ?? current.settings,
      // Server-authoritative on conflict to avoid skewed device clocks clobbering cloud progress.
      inProgressState: current.inProgressState ?? incoming.inProgressState ?? null,
    };

    return { status: 409, snapshot: current, mergedHint };
  }

  const next: SaveSnapshot = {
    userId,
    schemaVersion: 3,
    revision: current.revision + 1,
    updatedAt: new Date().toISOString(),
    coins: store.getBalance(userId),
    stars: Math.max(current.stars, typeof incoming.stars === 'number' ? Math.max(0, Math.trunc(incoming.stars)) : 0),
    completedIds: union(current.completedIds, incoming.completedIds),
    unlockedShelfIds: union(current.unlockedShelfIds, incoming.unlockedShelfIds),
    ownedEntitlements: store.getEntitlements(userId),
    activeBoosterExpiry: incoming.activeBoosterExpiry ?? current.activeBoosterExpiry,
    settings: incoming.settings ?? current.settings,
    inProgressState: incoming.inProgressState === undefined ? current.inProgressState : incoming.inProgressState,
  };

  store.saves.set(userId, next);
  return { status: 200, snapshot: next };
}
