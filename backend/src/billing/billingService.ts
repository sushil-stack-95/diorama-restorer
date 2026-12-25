import type { InMemoryStore } from '../store/inMemoryStore.ts';
import { loadDioramaManifest, loadShelvesCatalog } from '../config/configCatalogService.ts';

const PRODUCT_GRANTS: Record<string, { entitlements: string[]; bonusCoins: number }> = {
  no_ads_pass: { entitlements: ['no_ads'], bonusCoins: 0 },
  starter_pack_vintage: { entitlements: ['no_ads', 'brush_brass_skin', 'pack_starter_exclusive'], bonusCoins: 250 },
  shelf_pack_retro_cameras: { entitlements: ['shelf_retro_cameras'], bonusCoins: 100 },
  shelf_pack_mini_temples: { entitlements: ['shelf_mini_temples'], bonusCoins: 100 },
};

/**
 * Server-validated coin reward/spend handler preventing arbitrary client-supplied deltaCoins.
 * Clients claim a semantic action (`diorama_complete`, `rewarded_2x`, `shelf_unlock`); the server
 * computes the exact coin delta from the authoritative catalog manifest.
 */
export function applyValidatedCoinAction(
  store: InMemoryStore,
  userId: string,
  input: { action: string; refId: string; idempotencyKey: string }
): { ok: true; applied: boolean; balance: number; deltaCoins: number } | { ok: false; error: string } {
  const { action, refId, idempotencyKey } = input;
  if (!idempotencyKey || idempotencyKey.length < 4 || idempotencyKey.length > 128) {
    return { ok: false, error: 'INVALID_IDEMPOTENCY_KEY' };
  }

  let deltaCoins = 0;
  let scopedIdemKey = idempotencyKey;

  if (action === 'diorama_complete' || action === 'rewarded_2x') {
    const manifest = loadDioramaManifest(refId) as {
      completionBonusCoins?: number;
      parts?: Array<{ rewardCoins?: number }>;
    } | null;
    if (!manifest) return { ok: false, error: 'UNKNOWN_DIORAMA' };
    const partsTotal = (manifest.parts ?? []).reduce((s, p) => s + (p.rewardCoins ?? 0), 0);
    const baseBonus = manifest.completionBonusCoins ?? 0;
    deltaCoins = action === 'diorama_complete' ? partsTotal + baseBonus : baseBonus;
    // Key strictly to (user, action, dioramaId) so a player cannot replay random keys to farm coins.
    scopedIdemKey = `${action}:${refId}`;
  } else if (action === 'shelf_unlock') {
    const catalog = loadShelvesCatalog() as {
      shelves: Array<{ id: string; unlockCostCoins: number }>;
    };
    const shelf = catalog.shelves.find((s) => s.id === refId);
    if (!shelf) return { ok: false, error: 'UNKNOWN_SHELF' };
    if (shelf.unlockCostCoins <= 0) return { ok: false, error: 'SHELF_ALREADY_FREE' };
    deltaCoins = -shelf.unlockCostCoins;
    scopedIdemKey = `shelf_unlock:${refId}`;
  } else {
    return { ok: false, error: 'UNSUPPORTED_ACTION' };
  }

  try {
    const res = store.appendLedger({
      idempotencyKey: scopedIdemKey,
      userId,
      deltaCoins,
      reason: action,
      refId,
      createdAt: new Date().toISOString(),
    });
    return { ok: true, applied: res.applied, balance: res.balance, deltaCoins };
  } catch (err) {
    return { ok: false, error: err instanceof Error ? err.message : 'LEDGER_ERROR' };
  }
}

export function verifyGooglePlayReceipt(
  store: InMemoryStore,
  userId: string,
  input: { productId: string; purchaseToken: string }
) {
  const grant = PRODUCT_GRANTS[input.productId];
  if (!grant) {
    return { ok: false as const, error: 'UNKNOWN_PRODUCT_ID', status: 400 };
  }
  if (!input.purchaseToken || input.purchaseToken.length < 8) {
    return { ok: false as const, error: 'INVALID_PURCHASE_TOKEN', status: 400 };
  }

  // Prevent cross-account receipt replay / theft.
  const existing = store.receipts.get(input.purchaseToken);
  if (existing && existing.userId !== userId) {
    return { ok: false as const, error: 'RECEIPT_ALREADY_CLAIMED', status: 409 };
  }
  if (existing && existing.status !== 'verified') {
    return { ok: false as const, error: 'RECEIPT_NOT_ACTIVE', status: 409 };
  }

  // Production hook: verify via Google Play Developer API + Play Integrity attestation token.
  if (!existing) {
    store.receipts.set(input.purchaseToken, {
      purchaseToken: input.purchaseToken,
      userId,
      productId: input.productId,
      status: 'verified',
      verifiedAt: new Date().toISOString(),
    });
  }

  for (const ent of grant.entitlements) {
    store.grantEntitlement(userId, ent, input.purchaseToken);
  }

  let balance = store.getBalance(userId);
  if (grant.bonusCoins > 0) {
    const res = store.appendLedger({
      idempotencyKey: `iap:${input.purchaseToken}`,
      userId,
      deltaCoins: grant.bonusCoins,
      reason: 'iap_pack',
      refId: input.productId,
      createdAt: new Date().toISOString(),
    });
    balance = res.balance;
  }

  return {
    ok: true as const,
    status: 200,
    entitlements: store.getEntitlements(userId),
    coinBalance: balance,
  };
}

export function handleRtdnRevocation(
  store: InMemoryStore,
  purchaseToken: string,
  event: 'refunded' | 'revoked'
) {
  const receipt = store.receipts.get(purchaseToken);
  if (!receipt) return { ok: false as const, error: 'RECEIPT_NOT_FOUND' };
  if (receipt.status === event) {
    return { ok: true as const, userId: receipt.userId, status: event, alreadyProcessed: true };
  }

  receipt.status = event;
  const grant = PRODUCT_GRANTS[receipt.productId];
  if (grant) {
    for (const ent of grant.entitlements) {
      // Only removes this receipt's source token; overlapping grants (e.g., no_ads_pass) survive!
      store.revokeEntitlementSource(receipt.userId, ent, purchaseToken);
    }
    if (grant.bonusCoins > 0) {
      // Record refund clawback (allowNegativeBalance so clawback is auditable even if spent).
      store.appendLedger(
        {
          idempotencyKey: `iap_rev:${purchaseToken}`,
          userId: receipt.userId,
          deltaCoins: -grant.bonusCoins,
          reason: 'iap_refund',
          refId: receipt.productId,
          createdAt: new Date().toISOString(),
        },
        true
      );
    }
  }
  return { ok: true as const, userId: receipt.userId, status: event, alreadyProcessed: false };
}
