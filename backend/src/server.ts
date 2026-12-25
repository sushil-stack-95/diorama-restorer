import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { InMemoryStore } from './store/inMemoryStore.ts';
import {
  silentSignIn,
  signAdminToken,
  verifyAdminPassword,
  verifyAdminToken,
  verifyRtdnSecret,
  verifyToken,
} from './auth/authService.ts';
import {
  enableConfigPersistence,
  getRemoteConfig,
  loadDioramaManifest,
  loadShelvesCatalog,
  updateRuntimeConfig,
  updateShelfUnlockCost,
} from './config/configCatalogService.ts';
import { getOrCreateSave, upsertSave } from './saves/saveService.ts';
import { applyValidatedCoinAction, handleRtdnRevocation, verifyGooglePlayReceipt } from './billing/billingService.ts';
import { fulfillRazorpayWebOrder, getRazorpayConfig } from './billing/razorpayService.ts';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PROTOTYPE_DIR = path.resolve(__dirname, '../../prototype');
const PUBLIC_DIR = path.resolve(__dirname, '../public');
const APK_PATH = path.resolve(__dirname, '../../android_native/app/build/outputs/apk/release/app-release.apk');
const RTDN_WEBHOOK_SECRET = process.env.RTDN_WEBHOOK_SECRET ?? 'dev-rtdn-webhook-secret';
const ALLOWED_ORIGINS = new Set(
  (process.env.CORS_ORIGINS ?? 'http://localhost:4000,http://127.0.0.1:4000')
    .split(',')
    .map((s) => s.trim())
    .filter(Boolean)
);

const ALLOWED_TELEMETRY = new Set([
  'diorama_start',
  'diorama_complete',
  'mask_stage_complete',
  'part_snapped',
  'micro_puzzle_complete',
  'showcase_replay_export',
  'rewarded_ad_watched',
  'interstitial_shown',
  'bundle_download_fail',
  'perf_frame_drop',
]);

class HttpError extends Error {
  status: number;
  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

async function readJson(req: http.IncomingMessage, maxBytes = 262_144): Promise<Record<string, unknown>> {
  const chunks: Buffer[] = [];
  let total = 0;
  for await (const chunk of req) {
    const buf = Buffer.isBuffer(chunk) ? chunk : Buffer.from(chunk);
    total += buf.length;
    if (total > maxBytes) throw new HttpError(413, 'PAYLOAD_TOO_LARGE');
    chunks.push(buf);
  }
  if (total === 0) return {};
  try {
    const parsed = JSON.parse(Buffer.concat(chunks).toString('utf8'));
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) {
      throw new HttpError(400, 'INVALID_JSON_OBJECT');
    }
    return parsed as Record<string, unknown>;
  } catch (err) {
    if (err instanceof HttpError) throw err;
    throw new HttpError(400, 'MALFORMED_JSON');
  }
}

function corsHeaders(originHeader: string | undefined): Record<string, string> {
  const origin = originHeader && ALLOWED_ORIGINS.has(originHeader) ? originHeader : '';
  const headers: Record<string, string> = {
    'Access-Control-Allow-Headers': 'Content-Type, Authorization, X-Rtdn-Secret',
    'Access-Control-Allow-Methods': 'GET, POST, PUT, DELETE, OPTIONS',
  };
  if (origin) {
    headers['Access-Control-Allow-Origin'] = origin;
    headers['Vary'] = 'Origin';
  }
  return headers;
}

function sendJson(res: http.ServerResponse, status: number, body: unknown, originHeader?: string): void {
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    ...corsHeaders(originHeader),
  });
  res.end(JSON.stringify(body));
}

function serveFile(res: http.ServerResponse, filePath: string, contentType: string, downloadName?: string): boolean {
  if (!fs.existsSync(filePath) || !fs.statSync(filePath).isFile()) return false;
  const headers: Record<string, string> = { 'Content-Type': contentType };
  if (downloadName) headers['Content-Disposition'] = `attachment; filename="${downloadName}"`;
  res.writeHead(200, headers);
  fs.createReadStream(filePath).pipe(res);
  return true;
}

const MIME: Record<string, string> = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
};

const telemetryHits = new Map<string, number[]>();
function allowTelemetryRate(ip: string, limit = 30, windowMs = 60_000): boolean {
  const now = Date.now();
  const list = (telemetryHits.get(ip) ?? []).filter((t) => now - t < windowMs);
  if (list.length >= limit) {
    telemetryHits.set(ip, list);
    return false;
  }
  list.push(now);
  telemetryHits.set(ip, list);
  return true;
}

export function createAppServer(store = new InMemoryStore()) {
  const server = http.createServer(async (req, res) => {
    const originHeader = req.headers.origin;
    try {
      const method = req.method ?? 'GET';
      const url = new URL(req.url ?? '/', 'http://localhost');
      const pathname = url.pathname;

      if (method === 'OPTIONS') {
        res.writeHead(204, corsHeaders(originHeader));
        res.end();
        return;
      }

      if (method === 'GET' && pathname === '/health') {
        sendJson(res, 200, { status: 'ok', service: 'diorama-restorer-api', version: '1.3.0' }, originHeader);
        return;
      }

      // --- Public Web Pages (Landing, Play Demo, Admin UI, Compliance) ---
      if (method === 'GET' && pathname === '/') {
        if (serveFile(res, path.join(PUBLIC_DIR, 'landing.html'), MIME['.html'])) return;
      }
      if (method === 'GET' && pathname === '/admin') {
        if (serveFile(res, path.join(PUBLIC_DIR, 'admin.html'), MIME['.html'])) return;
      }
      if (method === 'GET' && pathname === '/privacy') {
        if (serveFile(res, path.join(PUBLIC_DIR, 'privacy.html'), MIME['.html'])) return;
      }
      if (method === 'GET' && pathname === '/delete-account') {
        if (serveFile(res, path.join(PUBLIC_DIR, 'delete-account.html'), MIME['.html'])) return;
      }
      if (method === 'GET' && (pathname === '/icon.png' || pathname === '/feature.png')) {
        if (serveFile(res, path.join(PUBLIC_DIR, pathname.slice(1)), MIME['.png'])) return;
      }
      if (method === 'GET' && pathname.startsWith('/guide/') && pathname.endsWith('.png')) {
        const safeGuide = path.normalize(path.join(PUBLIC_DIR, pathname.slice(1)));
        if (safeGuide.startsWith(path.join(PUBLIC_DIR, 'guide')) && serveFile(res, safeGuide, MIME['.png'])) return;
      }
      if (method === 'GET' && pathname === '/download/diorama-restorer.apk') {
        if (serveFile(res, APK_PATH, 'application/vnd.android.package-archive', 'DioramaRestorer-v0.3.0.apk')) return;
        sendJson(res, 404, { error: 'APK_NOT_BUILT' }, originHeader);
        return;
      }

      // Playable web demo at /play (plus /styles.css, /app.js, /prototype/*)
      const isPlayAsset =
        pathname === '/play' ||
        pathname === '/styles.css' ||
        pathname === '/app.js' ||
        pathname.startsWith('/prototype/');
      if (method === 'GET' && isPlayAsset) {
        const rel = pathname === '/play'
          ? 'index.html'
          : pathname.startsWith('/prototype/')
            ? pathname.replace('/prototype/', '')
            : pathname.slice(1);
        const safePath = path.normalize(path.join(PROTOTYPE_DIR, rel));
        if (safePath.startsWith(PROTOTYPE_DIR) && serveFile(res, safePath, MIME[path.extname(safePath)] ?? 'application/octet-stream')) {
          return;
        }
      }

      // --- Admin Auth & Management API ---
      if (method === 'POST' && pathname === '/v1/admin/login') {
        const body = await readJson(req, 4096);
        const password = typeof body.password === 'string' ? body.password : '';
        const check = verifyAdminPassword(password);
        if (!check.configured) {
          sendJson(res, 503, { error: 'ADMIN_PASSWORD_NOT_CONFIGURED' }, originHeader);
          return;
        }
        if (!check.ok) {
          sendJson(res, 401, { error: 'INVALID_ADMIN_PASSWORD' }, originHeader);
          return;
        }
        sendJson(res, 200, { adminToken: signAdminToken() }, originHeader);
        return;
      }

      if (pathname.startsWith('/v1/admin/')) {
        if (!verifyAdminToken(req.headers.authorization)) {
          sendJson(res, 401, { error: 'ADMIN_UNAUTHORIZED' }, originHeader);
          return;
        }

        if (method === 'GET' && pathname === '/v1/admin/overview') {
          const allPlayers = Array.from(store.players.values());
          const activePlayers = allPlayers.filter((p) => !p.deletedAt);
          let totalCoins = 0;
          for (const p of activePlayers) totalCoins += store.getBalance(p.userId);
          sendJson(res, 200, {
            playersTotal: allPlayers.length,
            playersActive: activePlayers.length,
            playersDeleted: allPlayers.length - activePlayers.length,
            savesCount: store.saves.size,
            totalCoinsBalance: totalCoins,
            receiptsCount: store.receipts.size,
            telemetryCount: store.telemetry.length,
            apkAvailable: fs.existsSync(APK_PATH),
            config: getRemoteConfig(),
            shelves: loadShelvesCatalog().shelves,
          }, originHeader);
          return;
        }

        if (method === 'GET' && pathname === '/v1/admin/players') {
          const players = Array.from(store.players.values()).map((p) => {
            const save = store.saves.get(p.userId);
            return {
              userId: p.userId,
              createdAt: p.createdAt,
              deletedAt: p.deletedAt,
              coins: store.getBalance(p.userId),
              stars: save?.stars ?? 0,
              completedIds: save?.completedIds ?? [],
              unlockedShelfIds: save?.unlockedShelfIds ?? ['shelf_vintage_garage'],
              entitlements: store.getEntitlements(p.userId),
            };
          });
          sendJson(res, 200, { players }, originHeader);
          return;
        }

        const grantMatch = pathname.match(/^\/v1\/admin\/players\/([a-z0-9_]+)\/grant-coins$/);
        if (method === 'POST' && grantMatch) {
          const targetId = grantMatch[1];
          const player = store.players.get(targetId);
          if (!player || player.deletedAt) {
            sendJson(res, 404, { error: 'PLAYER_NOT_FOUND' }, originHeader);
            return;
          }
          const body = await readJson(req, 2048);
          const delta = typeof body.deltaCoins === 'number' ? Math.trunc(body.deltaCoins) : 0;
          if (delta === 0 || Math.abs(delta) > 50_000) {
            sendJson(res, 400, { error: 'INVALID_DELTA' }, originHeader);
            return;
          }
          try {
            const out = store.appendLedger({
              idempotencyKey: `admin:${Date.now()}:${Math.random().toString(36).slice(2, 8)}`,
              userId: targetId,
              deltaCoins: delta,
              reason: 'admin_grant',
              refId: typeof body.note === 'string' ? body.note.slice(0, 64) : 'admin_panel',
              createdAt: new Date().toISOString(),
            }, true);
            sendJson(res, 200, out, originHeader);
          } catch (err) {
            sendJson(res, 400, { error: err instanceof Error ? err.message : 'ERROR' }, originHeader);
          }
          return;
        }

        const delMatch = pathname.match(/^\/v1\/admin\/players\/([a-z0-9_]+)$/);
        if (method === 'DELETE' && delMatch) {
          const deleted = store.deletePlayer(delMatch[1]);
          sendJson(res, deleted ? 200 : 404, { deleted }, originHeader);
          return;
        }

        if (method === 'GET' && pathname === '/v1/admin/receipts') {
          sendJson(res, 200, { receipts: Array.from(store.receipts.values()) }, originHeader);
          return;
        }

        if (method === 'GET' && pathname === '/v1/admin/telemetry') {
          const filter = url.searchParams.get('eventName')?.trim();
          const list = filter
            ? store.telemetry.filter((e) => e.eventName === filter)
            : store.telemetry;
          sendJson(res, 200, { events: list.slice(-100).reverse() }, originHeader);
          return;
        }

        if (method === 'GET' && pathname === '/v1/admin/feedback') {
          sendJson(res, 200, { feedback: store.feedback.slice(-100).reverse() }, originHeader);
          return;
        }

        if (method === 'GET' && pathname === '/v1/admin/config') {
          sendJson(res, 200, getRemoteConfig(), originHeader);
          return;
        }
        if (method === 'PUT' && pathname === '/v1/admin/config') {
          const body = await readJson(req, 8192);
          const updated = updateRuntimeConfig(body);
          sendJson(res, 200, updated, originHeader);
          return;
        }

        if (method === 'GET' && pathname === '/v1/admin/catalog') {
          const shelves = loadShelvesCatalog();
          const dioramas = shelves.shelves.flatMap((s) =>
            s.dioramaIds.map((id) => loadDioramaManifest(id)).filter(Boolean)
          );
          sendJson(res, 200, { shelves: shelves.shelves, dioramas }, originHeader);
          return;
        }
        const shelfMatch = pathname.match(/^\/v1\/admin\/catalog\/shelves\/([a-z0-9_]+)$/);
        if (method === 'PUT' && shelfMatch) {
          const body = await readJson(req, 2048);
          const cost = typeof body.unlockCostCoins === 'number' ? Math.trunc(body.unlockCostCoins) : -1;
          if (!updateShelfUnlockCost(shelfMatch[1], cost)) {
            sendJson(res, 400, { error: 'INVALID_SHELF_UPDATE' }, originHeader);
            return;
          }
          sendJson(res, 200, loadShelvesCatalog(), originHeader);
          return;
        }

        sendJson(res, 404, { error: 'ADMIN_NOT_FOUND' }, originHeader);
        return;
      }

      // --- Public Game API ---
      if (method === 'POST' && pathname === '/v1/auth/device') {
        const body = await readJson(req, 4096);
        const deviceUuid = typeof body.deviceUuid === 'string' ? body.deviceUuid.trim() : '';
        if (deviceUuid.length < 6 || deviceUuid.length > 128) {
          sendJson(res, 400, { error: 'INVALID_DEVICE_UUID' }, originHeader);
          return;
        }
        const { player, accessToken } = silentSignIn(store, deviceUuid);
        sendJson(res, 200, { userId: player.userId, accessToken }, originHeader);
        return;
      }

      if (method === 'POST' && pathname === '/v1/billing/rtdn') {
        const secret = typeof req.headers['x-rtdn-secret'] === 'string' ? req.headers['x-rtdn-secret'] : undefined;
        if (!verifyRtdnSecret(secret, RTDN_WEBHOOK_SECRET)) {
          sendJson(res, 401, { error: 'INVALID_RTDN_SIGNATURE' }, originHeader);
          return;
        }
        const body = await readJson(req, 16_384);
        const event = body.event === 'revoked' ? 'revoked' : body.event === 'refunded' ? 'refunded' : null;
        if (!event) {
          sendJson(res, 400, { error: 'INVALID_RTDN_EVENT' }, originHeader);
          return;
        }
        const out = handleRtdnRevocation(store, String(body.purchaseToken ?? ''), event);
        sendJson(res, out.ok ? 200 : 404, out, originHeader);
        return;
      }

      if (method === 'GET' && pathname === '/v1/config') {
        sendJson(res, 200, getRemoteConfig(), originHeader);
        return;
      }
      if (method === 'GET' && pathname === '/v1/catalog/shelves') {
        sendJson(res, 200, loadShelvesCatalog(), originHeader);
        return;
      }
      const dioramaMatch = pathname.match(/^\/v1\/catalog\/dioramas\/([a-z0-9_]+)$/);
      if (method === 'GET' && dioramaMatch) {
        const manifest = loadDioramaManifest(dioramaMatch[1]);
        if (!manifest) {
          sendJson(res, 404, { error: 'DIORAMA_NOT_FOUND' }, originHeader);
          return;
        }
        sendJson(res, 200, manifest, originHeader);
        return;
      }

      if (method === 'POST' && pathname === '/v1/feedback') {
        const clientIp = req.socket.remoteAddress ?? 'unknown';
        if (!allowTelemetryRate(clientIp)) {
          sendJson(res, 429, { error: 'RATE_LIMITED' }, originHeader);
          return;
        }
        const body = await readJson(req, 4096);
        const rating = typeof body.rating === 'number' ? Math.max(1, Math.min(5, Math.trunc(body.rating))) : 0;
        const message = typeof body.message === 'string' ? body.message.trim().slice(0, 500) : '';
        if (rating < 1 || !message) {
          sendJson(res, 400, { error: 'INVALID_FEEDBACK' }, originHeader);
          return;
        }
        const entry = {
          id: `fb_${Date.now()}_${Math.random().toString(36).slice(2, 6)}`,
          dioramaId: typeof body.dioramaId === 'string' ? body.dioramaId.slice(0, 32) : 'general',
          rating,
          message,
          appVersion: typeof body.appVersion === 'string' ? body.appVersion.slice(0, 32) : '0.3.1',
          createdAt: new Date().toISOString(),
        };
        store.feedback.push(entry);
        store.saveToDisk();
        sendJson(res, 201, { accepted: true, id: entry.id }, originHeader);
        return;
      }

      if (method === 'POST' && pathname === '/v1/telemetry/events') {
        const clientIp = req.socket.remoteAddress ?? 'unknown';
        if (!allowTelemetryRate(clientIp)) {
          sendJson(res, 429, { error: 'RATE_LIMITED' }, originHeader);
          return;
        }
        const body = await readJson(req, 32_768);
        const events = Array.isArray(body.events) ? body.events : [];
        const userId = verifyToken(req.headers.authorization);
        let accepted = 0;
        for (const raw of events.slice(0, 25)) {
          if (!raw || typeof raw !== 'object') continue;
          const ev = raw as Record<string, unknown>;
          const name = typeof ev.eventName === 'string' ? ev.eventName : '';
          if (!ALLOWED_TELEMETRY.has(name)) continue;
          const payloadObj = typeof ev.payload === 'object' && ev.payload && !Array.isArray(ev.payload)
            ? (ev.payload as Record<string, unknown>)
            : {};
          if (JSON.stringify(payloadObj).length > 1024) continue;
          store.pushTelemetry({
            userId,
            eventName: name,
            payload: payloadObj,
            clientTs: typeof ev.clientTs === 'string' ? ev.clientTs : new Date().toISOString(),
            ingestedAt: new Date().toISOString(),
          });
          accepted++;
        }
        sendJson(res, 202, { accepted }, originHeader);
        return;
      }

      // --- Authenticated Player API ---
      const userId = verifyToken(req.headers.authorization);
      const player = userId ? store.players.get(userId) : null;
      if (!userId || !player || player.deletedAt) {
        sendJson(res, 401, { error: 'UNAUTHORIZED' }, originHeader);
        return;
      }

      if (method === 'DELETE' && pathname === '/v1/auth/account') {
        const deleted = store.deletePlayer(userId);
        sendJson(res, deleted ? 200 : 404, { deleted }, originHeader);
        return;
      }

      if (method === 'GET' && pathname === '/v1/saves') {
        sendJson(res, 200, getOrCreateSave(store, userId), originHeader);
        return;
      }
      if (method === 'PUT' && pathname === '/v1/saves') {
        const body = await readJson(req, 262_144);
        const result = upsertSave(store, userId, body);
        if (result.status === 200) store.saveToDisk();
        sendJson(res, result.status, result, originHeader);
        return;
      }

      if (method === 'POST' && pathname === '/v1/ledger/coins') {
        const body = await readJson(req, 4096);
        const out = applyValidatedCoinAction(store, userId, {
          action: typeof body.action === 'string' ? body.action : '',
          refId: typeof body.refId === 'string' ? body.refId : '',
          idempotencyKey: typeof body.idempotencyKey === 'string' ? body.idempotencyKey : '',
        });
        sendJson(res, out.ok ? 200 : 400, out, originHeader);
        return;
      }

      if (method === 'POST' && pathname === '/v1/billing/verify') {
        const body = await readJson(req, 8192);
        const out = verifyGooglePlayReceipt(store, userId, {
          productId: String(body.productId ?? ''),
          purchaseToken: String(body.purchaseToken ?? ''),
        });
        sendJson(res, out.status, out, originHeader);
        return;
      }

      if (method === 'POST' && pathname === '/v1/billing/razorpay/verify') {
        const rzpConfig = getRazorpayConfig();
        if (!rzpConfig) {
          sendJson(res, 503, { error: 'RAZORPAY_NOT_CONFIGURED' }, originHeader);
          return;
        }
        const body = await readJson(req, 8192);
        const out = fulfillRazorpayWebOrder(
          store,
          userId,
          {
            productId: String(body.productId ?? ''),
            orderId: String(body.orderId ?? ''),
            paymentId: String(body.paymentId ?? ''),
            signature: String(body.signature ?? ''),
          },
          rzpConfig
        );
        sendJson(res, out.status, out, originHeader);
        return;
      }

      sendJson(res, 404, { error: 'NOT_FOUND' }, originHeader);
    } catch (err) {
      if (err instanceof HttpError) {
        sendJson(res, err.status, { error: err.message }, originHeader);
        return;
      }
      const msg = err instanceof Error ? err.message : 'INTERNAL_ERROR';
      sendJson(res, 500, { error: msg }, originHeader);
    }
  });

  return { server, store };
}

const isMain = process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) {
  const port = Number(process.env.PORT ?? 4000);
  const dataDir = path.resolve(process.env.DATA_DIR ?? path.join(__dirname, '../data'));
  enableConfigPersistence(path.join(dataDir, 'runtime-config.json'));
  const dataFile = path.join(dataDir, 'store.json');
  const persistentStore = new InMemoryStore(dataFile);
  const { server } = createAppServer(persistentStore);
  server.listen(port, () => {
    console.log(`[Diorama Restorer] Persistent data: ${dataFile}`);
    console.log(`[Diorama Restorer] Landing Page:    http://localhost:${port}/`);
    console.log(`[Diorama Restorer] Play Demo:       http://localhost:${port}/play`);
    console.log(`[Diorama Restorer] Admin Panel:     http://localhost:${port}/admin`);
    console.log(`[Diorama Restorer] Privacy/Del:     http://localhost:${port}/privacy  |  /delete-account`);
  });
}
