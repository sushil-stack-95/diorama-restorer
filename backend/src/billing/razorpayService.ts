import crypto from 'node:crypto';
import type { InMemoryStore } from '../store/inMemoryStore.ts';

/**
 * Razorpay payment & webhook signature verification — FOR WEB COMPANION STORE ONLY.
 * Google Play Store policy requires Google Play Billing Library for digital in-app goods
 * inside Android apps distributed on Play (unless enrolled in User Choice Billing).
 *
 * All secrets are read strictly from environment variables; never hardcoded.
 */
export interface RazorpayConfig {
  keyId: string;
  keySecret: string;
  webhookSecret: string;
}

export function getRazorpayConfig(env: NodeJS.ProcessEnv = process.env): RazorpayConfig | null {
  const keyId = env.RAZORPAY_KEY_ID?.trim() ?? '';
  const keySecret = env.RAZORPAY_KEY_SECRET?.trim() ?? '';
  const webhookSecret = env.RAZORPAY_WEBHOOK_SECRET?.trim() ?? '';
  if (!keyId || !keySecret) return null;
  return { keyId, keySecret, webhookSecret };
}

export function verifyRazorpayPaymentSignature(
  orderId: string,
  paymentId: string,
  signature: string,
  keySecret: string
): boolean {
  if (!orderId || !paymentId || !signature || !keySecret) return false;
  const expected = crypto
    .createHmac('sha256', keySecret)
    .update(`${orderId}|${paymentId}`)
    .digest('hex');
  const a = Buffer.from(signature, 'utf8');
  const b = Buffer.from(expected, 'utf8');
  if (a.length !== b.length) return false;
  return crypto.timingSafeEqual(a, b);
}

export function verifyRazorpayWebhookSignature(
  rawBody: string,
  signature: string,
  webhookSecret: string
): boolean {
  if (!rawBody || !signature || !webhookSecret) return false;
  const expected = crypto
    .createHmac('sha256', webhookSecret)
    .update(rawBody)
    .digest('hex');
  const a = Buffer.from(signature, 'utf8');
  const b = Buffer.from(expected, 'utf8');
  if (a.length !== b.length) return false;
  return crypto.timingSafeEqual(a, b);
}

const WEB_PACK_GRANTS: Record<string, { entitlements: string[]; bonusCoins: number }> = {
  no_ads_pass: { entitlements: ['no_ads'], bonusCoins: 0 },
  starter_pack_vintage: { entitlements: ['no_ads', 'brush_brass_skin', 'pack_starter_exclusive'], bonusCoins: 250 },
};

export function fulfillRazorpayWebOrder(
  store: InMemoryStore,
  userId: string,
  input: { productId: string; orderId: string; paymentId: string; signature: string },
  config: RazorpayConfig
) {
  const grant = WEB_PACK_GRANTS[input.productId];
  if (!grant) return { ok: false as const, status: 400, error: 'UNKNOWN_PRODUCT_ID' };

  const valid = verifyRazorpayPaymentSignature(
    input.orderId,
    input.paymentId,
    input.signature,
    config.keySecret
  );
  if (!valid) return { ok: false as const, status: 401, error: 'INVALID_RAZORPAY_SIGNATURE' };

  const token = `rzp:${input.paymentId}`;
  const existing = store.receipts.get(token);
  if (existing && existing.userId !== userId) {
    return { ok: false as const, status: 409, error: 'PAYMENT_ALREADY_CLAIMED' };
  }
  if (!existing) {
    store.receipts.set(token, {
      purchaseToken: token,
      userId,
      productId: input.productId,
      status: 'verified',
      verifiedAt: new Date().toISOString(),
    });
  }

  for (const ent of grant.entitlements) {
    store.grantEntitlement(userId, ent, token);
  }
  let balance = store.getBalance(userId);
  if (grant.bonusCoins > 0) {
    const res = store.appendLedger({
      idempotencyKey: `rzp:${input.paymentId}`,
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
