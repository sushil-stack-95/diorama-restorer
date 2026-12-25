import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const CATALOG_DIR = path.resolve(__dirname, '../../../shared/catalog');

// Official Google AdMob TEST IDs (safe default for dev & closed testing).
const TEST_ADMOB = {
  appId: 'ca-app-pub-3940256099942544~3347511713',
  banner: 'ca-app-pub-3940256099942544/6300978111',
  interstitial: 'ca-app-pub-3940256099942544/1033173712',
  rewarded: 'ca-app-pub-3940256099942544/5224354917',
};

export interface RuntimeConfigOverrides {
  configVersion: number;
  isTesting?: boolean;
  introGraceDioramas?: number;
  interstitialCooldownSec?: number;
  rewarded2xEnabled?: boolean;
  hyperBrushDurationSec?: number;
  reelsExportEnabled?: boolean;
  microPuzzlesEnabled?: boolean;
  colorblindHintHatch?: boolean;
}

let overrides: RuntimeConfigOverrides = { configVersion: 4 };
let shelfCostOverrides = new Map<string, number>();
let configPersistPath: string | null = null;

export function enableConfigPersistence(filePath: string): void {
  configPersistPath = filePath;
  if (!fs.existsSync(filePath)) return;
  try {
    const raw = JSON.parse(fs.readFileSync(filePath, 'utf8'));
    if (raw.overrides && typeof raw.overrides === 'object') {
      overrides = { configVersion: 4, ...raw.overrides };
    }
    if (Array.isArray(raw.shelfCosts)) {
      shelfCostOverrides = new Map(raw.shelfCosts);
    }
  } catch (err) {
    console.error('[Config] Failed to load runtime-config.json:', err);
  }
}

export function resetRuntimeConfigState(): void {
  overrides = { configVersion: 4 };
  shelfCostOverrides = new Map();
  configPersistPath = null;
}

function saveConfigToDisk(): void {
  if (!configPersistPath) return;
  try {
    fs.mkdirSync(path.dirname(configPersistPath), { recursive: true });
    const tmp = `${configPersistPath}.tmp`;
    fs.writeFileSync(
      tmp,
      JSON.stringify({ overrides, shelfCosts: Array.from(shelfCostOverrides.entries()) }, null, 2),
      'utf8'
    );
    fs.renameSync(tmp, configPersistPath);
  } catch (err) {
    console.error('[Config] Failed to persist runtime-config.json:', err);
  }
}

export function updateRuntimeConfig(patch: Partial<RuntimeConfigOverrides>) {
  if (typeof patch.isTesting === 'boolean') overrides.isTesting = patch.isTesting;
  if (typeof patch.introGraceDioramas === 'number' && patch.introGraceDioramas >= 0 && patch.introGraceDioramas <= 20) {
    overrides.introGraceDioramas = Math.trunc(patch.introGraceDioramas);
  }
  if (typeof patch.interstitialCooldownSec === 'number' && patch.interstitialCooldownSec >= 30 && patch.interstitialCooldownSec <= 900) {
    overrides.interstitialCooldownSec = Math.trunc(patch.interstitialCooldownSec);
  }
  if (typeof patch.rewarded2xEnabled === 'boolean') overrides.rewarded2xEnabled = patch.rewarded2xEnabled;
  if (typeof patch.hyperBrushDurationSec === 'number' && patch.hyperBrushDurationSec >= 5 && patch.hyperBrushDurationSec <= 120) {
    overrides.hyperBrushDurationSec = Math.trunc(patch.hyperBrushDurationSec);
  }
  if (typeof patch.reelsExportEnabled === 'boolean') overrides.reelsExportEnabled = patch.reelsExportEnabled;
  if (typeof patch.microPuzzlesEnabled === 'boolean') overrides.microPuzzlesEnabled = patch.microPuzzlesEnabled;
  if (typeof patch.colorblindHintHatch === 'boolean') overrides.colorblindHintHatch = patch.colorblindHintHatch;
  overrides.configVersion += 1;
  saveConfigToDisk();
  return getRemoteConfig();
}

export function getRemoteConfig() {
  const isTesting = overrides.isTesting ?? (process.env.ADMOB_IS_TESTING !== 'false');
  return {
    configVersion: overrides.configVersion,
    minClientVersion: '1.0.0',
    ads: {
      isTesting,
      admob: {
        appId: process.env.ADMOB_APP_ID?.trim() || TEST_ADMOB.appId,
        banner: process.env.ADMOB_BANNER_ID?.trim() || TEST_ADMOB.banner,
        interstitial: process.env.ADMOB_INTERSTITIAL_ID?.trim() || TEST_ADMOB.interstitial,
        rewarded: process.env.ADMOB_REWARDED_ID?.trim() || TEST_ADMOB.rewarded,
      },
      introGraceDioramas: overrides.introGraceDioramas ?? 3,
      interstitialCooldownSec: overrides.interstitialCooldownSec ?? 165,
      rewarded2xEnabled: overrides.rewarded2xEnabled ?? true,
      hyperBrushDurationSec: overrides.hyperBrushDurationSec ?? 30,
      hyperBrushRadiusMultiplier: 1.8,
    },
    billing: {
      androidStoreProvider: 'google_play_billing',
      webStoreRazorpayEnabled: Boolean(process.env.RAZORPAY_KEY_ID?.trim() && process.env.RAZORPAY_KEY_SECRET?.trim()),
      razorpayKeyId: process.env.RAZORPAY_KEY_ID?.trim() || null,
    },
    economy: {
      starterShelfFree: true,
      rewardedHintCooldownSec: 20,
      completionStarsThresholds: [0.85, 0.92, 0.98],
    },
    featureFlags: {
      reelsExportEnabled: overrides.reelsExportEnabled ?? true,
      microPuzzlesEnabled: overrides.microPuzzlesEnabled ?? true,
      colorblindHintHatch: overrides.colorblindHintHatch ?? true,
      playIntegrityRequiredForIap: process.env.NODE_ENV === 'production',
    },
  };
}

export function loadShelvesCatalog(): { catalogVersion: number; shelves: Array<{ id: string; title: string; unlockCostCoins: number; theme: string; dioramaIds: string[] }> } {
  const file = path.join(CATALOG_DIR, 'shelves.json');
  const raw = JSON.parse(fs.readFileSync(file, 'utf8')) as {
    catalogVersion: number;
    shelves: Array<{ id: string; title: string; unlockCostCoins: number; theme: string; dioramaIds: string[] }>;
  };
  return {
    ...raw,
    shelves: raw.shelves.map((s) => ({
      ...s,
      unlockCostCoins: shelfCostOverrides.get(s.id) ?? s.unlockCostCoins,
    })),
  };
}

export function updateShelfUnlockCost(shelfId: string, costCoins: number): boolean {
  if (!Number.isInteger(costCoins) || costCoins < 0 || costCoins > 50_000) return false;
  const catalog = loadShelvesCatalog();
  if (!catalog.shelves.some((s) => s.id === shelfId)) return false;
  shelfCostOverrides.set(shelfId, costCoins);
  saveConfigToDisk();
  return true;
}

export function loadDioramaManifest(dioramaId: string): unknown | null {
  if (!/^diorama_[0-9]{3,}$/.test(dioramaId)) return null;
  const file = path.join(CATALOG_DIR, `${dioramaId}.json`);
  if (!fs.existsSync(file)) return null;
  return JSON.parse(fs.readFileSync(file, 'utf8'));
}
