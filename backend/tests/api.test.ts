import assert from 'node:assert/strict';
import crypto from 'node:crypto';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { after, before, describe, it } from 'node:test';
import { resolveJwtSecret } from '../src/auth/authService.ts';
import { fulfillRazorpayWebOrder, verifyRazorpayPaymentSignature } from '../src/billing/razorpayService.ts';
import { enableConfigPersistence, getRemoteConfig, loadShelvesCatalog, resetRuntimeConfigState, updateRuntimeConfig, updateShelfUnlockCost } from '../src/config/configCatalogService.ts';
import { createAppServer } from '../src/server.ts';
import { InMemoryStore } from '../src/store/inMemoryStore.ts';

let baseUrl = '';
let closeServer: () => Promise<void>;

async function req(
  path: string,
  options: RequestInit = {}
): Promise<{ status: number; body: Record<string, any> }> {
  const res = await fetch(`${baseUrl}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...(options.headers ?? {}),
    },
  });
  const body = (await res.json()) as Record<string, any>;
  return { status: res.status, body };
}

before(async () => {
  const { server } = createAppServer();
  await new Promise<void>((resolve) => server.listen(0, resolve));
  const addr = server.address();
  if (!addr || typeof addr === 'string') throw new Error('Failed to bind port');
  baseUrl = `http://127.0.0.1:${addr.port}`;
  closeServer = () => new Promise<void>((resolve, reject) => server.close((e) => (e ? reject(e) : resolve())));
});

after(async () => {
  await closeServer();
});

describe('Diorama Restorer API v1.2 — QA Regression Suite', () => {
  let tokenA = '';
  let tokenB = '';

  it('QA-004: fails fast when JWT_SECRET is missing in production', () => {
    assert.throws(() => resolveJwtSecret({ NODE_ENV: 'production' }), /JWT_SECRET/);
    assert.equal(resolveJwtSecret({ NODE_ENV: 'production', JWT_SECRET: 'a-very-strong-secret-123' }), 'a-very-strong-secret-123');
  });

  it('returns health, remote config, and starter catalog', async () => {
    const h = await req('/health');
    assert.equal(h.status, 200);
    assert.equal(h.body.version, '1.3.0');

    const d = await req('/v1/catalog/dioramas/diorama_001');
    assert.equal(d.status, 200);
    assert.equal(d.body.parts.length, 6);
  });

  it('QA-017: returns 400 on malformed JSON instead of 500', async () => {
    const res = await fetch(`${baseUrl}/v1/auth/device`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: '{not-valid-json',
    });
    assert.equal(res.status, 400);
  });

  it('authenticates two separate players silently via device UUID', async () => {
    const a = await req('/v1/auth/device', { method: 'POST', body: JSON.stringify({ deviceUuid: 'device-qa-player-a' }) });
    const b = await req('/v1/auth/device', { method: 'POST', body: JSON.stringify({ deviceUuid: 'device-qa-player-b' }) });
    assert.equal(a.status, 200);
    assert.equal(b.status, 200);
    tokenA = a.body.accessToken;
    tokenB = b.body.accessToken;
  });

  it('QA-002: computes coins server-side and blocks replay/arbitrary deltaCoins minting', async () => {
    const headers = { Authorization: `Bearer ${tokenA}` };

    // Unsupported/spoofed call without valid action fails with 400
    const bad = await req('/v1/ledger/coins', {
      method: 'POST',
      headers,
      body: JSON.stringify({ deltaCoins: 5000, idempotencyKey: 'hack_1' }),
    });
    assert.equal(bad.status, 400);

    // Valid completion computes exact diorama_001 total (40+25+35+30+25+20 + 120 = 295)
    const g1 = await req('/v1/ledger/coins', {
      method: 'POST',
      headers,
      body: JSON.stringify({ action: 'diorama_complete', refId: 'diorama_001', idempotencyKey: 'idem_complete_001' }),
    });
    assert.equal(g1.status, 200);
    assert.equal(g1.body.applied, true);
    assert.equal(g1.body.balance, 295);

    // Replaying with a *different* idempotencyKey still refuses double payout!
    const dup = await req('/v1/ledger/coins', {
      method: 'POST',
      headers,
      body: JSON.stringify({ action: 'diorama_complete', refId: 'diorama_001', idempotencyKey: 'idem_different_002' }),
    });
    assert.equal(dup.body.applied, false);
    assert.equal(dup.body.balance, 295);
  });

  it('QA-008 & QA-016: rejects array maskDeltas (400) and future baseRevision (409)', async () => {
    const headers = { Authorization: `Bearer ${tokenA}` };

    const badMask = await req('/v1/saves', {
      method: 'PUT',
      headers,
      body: JSON.stringify({
        baseRevision: 0,
        inProgressState: { currentDioramaId: 'diorama_001', snappedPartIds: [], maskDeltas: [] },
      }),
    });
    assert.equal(badMask.status, 400);

    const future = await req('/v1/saves', {
      method: 'PUT',
      headers,
      body: JSON.stringify({ baseRevision: 99, completedIds: ['diorama_001'] }),
    });
    assert.equal(future.status, 409);

    const ok = await req('/v1/saves', {
      method: 'PUT',
      headers,
      body: JSON.stringify({ baseRevision: 0, coins: 999999, completedIds: ['diorama_001'] }),
    });
    assert.equal(ok.status, 200);
    assert.equal(ok.body.snapshot.coins, 295);
    assert.equal(ok.body.snapshot.revision, 1);

    const stale = await req('/v1/saves', {
      method: 'PUT',
      headers,
      body: JSON.stringify({ baseRevision: 0, completedIds: ['diorama_002'] }),
    });
    assert.equal(stale.status, 409);
    assert.deepEqual(stale.body.mergedHint.completedIds.sort(), ['diorama_001', 'diorama_002']);
  });

  it('QA-001 & QA-003: blocks cross-account receipt replay, protects RTDN with secret, ref-counts no_ads, claws back bonus coins', async () => {
    const hA = { Authorization: `Bearer ${tokenA}` };
    const hB = { Authorization: `Bearer ${tokenB}` };

    // Player A buys starter pack (+250 coins -> 545, grants no_ads) and separate no_ads_pass
    const buy1 = await req('/v1/billing/verify', {
      method: 'POST', headers: hA,
      body: JSON.stringify({ productId: 'starter_pack_vintage', purchaseToken: 'gp_tok_starter_001' }),
    });
    assert.equal(buy1.status, 200);
    assert.equal(buy1.body.coinBalance, 545);

    const buy2 = await req('/v1/billing/verify', {
      method: 'POST', headers: hA,
      body: JSON.stringify({ productId: 'no_ads_pass', purchaseToken: 'gp_tok_noads_002' }),
    });
    assert.equal(buy2.status, 200);

    // Player B attempting to replay Player A's token is rejected with 409!
    const steal = await req('/v1/billing/verify', {
      method: 'POST', headers: hB,
      body: JSON.stringify({ productId: 'starter_pack_vintage', purchaseToken: 'gp_tok_starter_001' }),
    });
    assert.equal(steal.status, 409);

    // RTDN called with player JWT (no X-Rtdn-Secret) is rejected with 401!
    const badRtdn = await req('/v1/billing/rtdn', {
      method: 'POST', headers: hA,
      body: JSON.stringify({ purchaseToken: 'gp_tok_starter_001', event: 'revoked' }),
    });
    assert.equal(badRtdn.status, 401);

    // Legitimate RTDN revokes starter pack: bonus coins clawed back (-250 -> 295),
    // pack_starter_exclusive removed, BUT no_ads survives from no_ads_pass!
    const rtdn = await req('/v1/billing/rtdn', {
      method: 'POST',
      headers: { 'X-Rtdn-Secret': 'dev-rtdn-webhook-secret' },
      body: JSON.stringify({ purchaseToken: 'gp_tok_starter_001', event: 'revoked' }),
    });
    assert.equal(rtdn.status, 200);

    const save = await req('/v1/saves', { headers: hA });
    assert.equal(save.body.coins, 295);
    assert.equal(save.body.ownedEntitlements.includes('no_ads'), true);
    assert.equal(save.body.ownedEntitlements.includes('pack_starter_exclusive'), false);
  });

  it('QA-005 & QA-017: drops oversized telemetry and invalidates token after account deletion', async () => {
    const t = await req('/v1/telemetry/events', {
      method: 'POST',
      body: JSON.stringify({
        events: [
          { eventName: 'diorama_start', payload: { dioramaId: 'diorama_001' } },
          { eventName: 'diorama_start', payload: { huge: 'x'.repeat(2000) } },
          { eventName: 'unknown_event', payload: {} },
        ],
      }),
    });
    assert.equal(t.status, 202);
    assert.equal(t.body.accepted, 1);

    const hA = { Authorization: `Bearer ${tokenA}` };
    const del = await req('/v1/auth/account', { method: 'DELETE', headers: hA });
    assert.equal(del.status, 200);

    // Deleted player's JWT must immediately stop working.
    const afterDel = await req('/v1/saves', { headers: hA });
    assert.equal(afterDel.status, 401);

    // Player B still cannot claim Player A's retained receipt token after deletion!
    const replayAfterDel = await req('/v1/billing/verify', {
      method: 'POST',
      headers: { Authorization: `Bearer ${tokenB}` },
      body: JSON.stringify({ productId: 'no_ads_pass', purchaseToken: 'gp_tok_noads_002' }),
    });
    assert.equal(replayAfterDel.status, 409);
  });

  it('exposes safe AdMob config defaults (no secrets) and verifies Razorpay HMAC signatures', async () => {
    const cfg = await req('/v1/config');
    assert.equal(cfg.status, 200);
    assert.equal(cfg.body.ads.isTesting, true);
    assert.ok(cfg.body.ads.admob.appId.startsWith('ca-app-pub-'));
    assert.equal(cfg.body.billing.androidStoreProvider, 'google_play_billing');
    assert.equal('keySecret' in cfg.body.billing, false);

    // Unconfigured Razorpay route fails cleanly with 503
    const disabled = await req('/v1/billing/razorpay/verify', {
      method: 'POST',
      headers: { Authorization: `Bearer ${tokenB}` },
      body: JSON.stringify({ productId: 'no_ads_pass', orderId: 'order_1', paymentId: 'pay_1', signature: 'abc' }),
    });
    assert.equal(disabled.status, 503);

    // Direct HMAC verification tests
    const secret = 'test_rzp_secret_only';
    const orderId = 'order_test_001';
    const paymentId = 'pay_test_001';
    const validSig = crypto.createHmac('sha256', secret).update(`${orderId}|${paymentId}`).digest('hex');

    assert.equal(verifyRazorpayPaymentSignature(orderId, paymentId, validSig, secret), true);
    assert.equal(verifyRazorpayPaymentSignature(orderId, paymentId, 'bad_signature', secret), false);

    const localStore = new InMemoryStore();
    const ok = fulfillRazorpayWebOrder(
      localStore,
      'usr_web_1',
      { productId: 'starter_pack_vintage', orderId, paymentId, signature: validSig },
      { keyId: 'rzp_test_dummy', keySecret: secret, webhookSecret: 'wh_dummy' }
    );
    assert.equal(ok.ok, true);
    if (ok.ok) {
      assert.equal(ok.coinBalance, 250);
      assert.ok(ok.entitlements.includes('no_ads'));
    }
  });

  it('protects Admin API with role-scoped JWT and updates config & shelf prices live', async () => {
    // No token -> 401
    const noAuth = await req('/v1/admin/overview');
    assert.equal(noAuth.status, 401);

    // Player JWT -> 401 on admin route
    const playerTry = await req('/v1/admin/overview', { headers: { Authorization: `Bearer ${tokenB}` } });
    assert.equal(playerTry.status, 401);

    // Wrong password -> 401
    const badLogin = await req('/v1/admin/login', {
      method: 'POST', body: JSON.stringify({ password: 'wrong-password' }),
    });
    assert.equal(badLogin.status, 401);

    // Valid login -> admin token
    const goodLogin = await req('/v1/admin/login', {
      method: 'POST', body: JSON.stringify({ password: 'admin-local-change-me' }),
    });
    assert.equal(goodLogin.status, 200);
    const adminHeaders = { Authorization: `Bearer ${goodLogin.body.adminToken}` };

    // Admin token cannot impersonate player endpoints
    const adminOnPlayer = await req('/v1/saves', { headers: adminHeaders });
    assert.equal(adminOnPlayer.status, 401);

    // Live overview
    const ov = await req('/v1/admin/overview', { headers: adminHeaders });
    assert.equal(ov.status, 200);
    const expectedApkPath = path.resolve(process.cwd(), '../android_native/app/build/outputs/apk/release/app-release.apk');
    assert.equal(ov.body.apkAvailable, fs.existsSync(expectedApkPath));

    // Update remote config live & verify GET /v1/config reflects it
    const updCfg = await req('/v1/admin/config', {
      method: 'PUT', headers: adminHeaders,
      body: JSON.stringify({ introGraceDioramas: 5, interstitialCooldownSec: 210 }),
    });
    assert.equal(updCfg.status, 200);
    const publicCfg = await req('/v1/config');
    assert.equal(publicCfg.body.ads.introGraceDioramas, 5);
    assert.equal(publicCfg.body.ads.interstitialCooldownSec, 210);

    // Update shelf cost live & verify GET /v1/catalog/shelves reflects it
    const updShelf = await req('/v1/admin/catalog/shelves/shelf_old_study', {
      method: 'PUT', headers: adminHeaders,
      body: JSON.stringify({ unlockCostCoins: 175 }),
    });
    assert.equal(updShelf.status, 200);
    const pubShelves = await req('/v1/catalog/shelves');
    assert.equal(pubShelves.body.shelves.find((s: any) => s.id === 'shelf_old_study').unlockCostCoins, 175);

    // Admin grants coins to Player B & lists players
    const players = await req('/v1/admin/players', { headers: adminHeaders });
    const playerB = players.body.players.find((p: any) => !p.deletedAt);
    const grant = await req(`/v1/admin/players/${playerB.userId}/grant-coins`, {
      method: 'POST', headers: adminHeaders,
      body: JSON.stringify({ deltaCoins: 100, note: 'qa_test' }),
    });
    assert.equal(grant.status, 200);
    assert.equal(grant.body.balance, 100);
  });

  it('persists players, ledger balances, and entitlements across restarts', () => {
    const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'dr-store-'));
    const storeFile = path.join(tmpDir, 'store.json');
    try {
      const s1 = new InMemoryStore(storeFile);
      s1.players.set('usr_persist', {
        userId: 'usr_persist', deviceUuidHash: 'hash_p1', playGamesId: null,
        createdAt: new Date().toISOString(), deletedAt: null,
      });
      s1.grantEntitlement('usr_persist', 'no_ads', 'tok_p1');
      s1.appendLedger({
        idempotencyKey: 'persist_1', userId: 'usr_persist', deltaCoins: 295,
        reason: 'diorama_complete', refId: 'diorama_001', createdAt: new Date().toISOString(),
      });
      // Reopen fresh instance from disk
      const s2 = new InMemoryStore(storeFile);
      assert.equal(s2.getBalance('usr_persist'), 295);
      assert.deepEqual(s2.getEntitlements('usr_persist'), ['no_ads']);
      assert.equal(s2.players.has('usr_persist'), true);
    } finally {
      fs.rmSync(tmpDir, { recursive: true, force: true });
    }
  });

  it('persists admin config & shelf cost overrides to runtime-config.json and collects feedback', async () => {
    const tmpDir = fs.mkdtempSync(path.join(os.tmpdir(), 'dr-cfg-'));
    const cfgFile = path.join(tmpDir, 'runtime-config.json');
    try {
      enableConfigPersistence(cfgFile);
      updateRuntimeConfig({ introGraceDioramas: 7 });
      updateShelfUnlockCost('shelf_street_stalls', 399);

      // Simulate process restart
      resetRuntimeConfigState();
      enableConfigPersistence(cfgFile);
      assert.equal(getRemoteConfig().ads.introGraceDioramas, 7);
      assert.equal(loadShelvesCatalog().shelves.find((s) => s.id === 'shelf_street_stalls')?.unlockCostCoins, 399);
    } finally {
      resetRuntimeConfigState();
      fs.rmSync(tmpDir, { recursive: true, force: true });
    }

    // Submit feedback anonymously & verify admin can read it
    const badFb = await req('/v1/feedback', { method: 'POST', body: JSON.stringify({ rating: 5, message: '' }) });
    assert.equal(badFb.status, 400);

    const fb = await req('/v1/feedback', {
      method: 'POST',
      body: JSON.stringify({ dioramaId: 'diorama_001', rating: 5, message: 'Haptics and audio feel super cozy!', appVersion: '0.3.1' }),
    });
    assert.equal(fb.status, 201);

    const adminAuth = await req('/v1/admin/login', {
      method: 'POST', body: JSON.stringify({ password: 'admin-local-change-me' }),
    });
    const list = await req('/v1/admin/feedback', {
      headers: { Authorization: `Bearer ${adminAuth.body.adminToken}` },
    });
    assert.equal(list.status, 200);
    assert.equal(list.body.feedback.length, 1);
    assert.equal(list.body.feedback[0].rating, 5);
  });
});
