import crypto from 'node:crypto';
import type { InMemoryStore, PlayerRecord } from '../store/inMemoryStore.ts';

const DEV_FALLBACK_SECRET = 'dev-only-diorama-restorer-secret-change-in-prod';

export function resolveJwtSecret(env: NodeJS.ProcessEnv = process.env): string {
  const secret = env.JWT_SECRET?.trim();
  if (secret && secret.length >= 16) return secret;
  if (env.NODE_ENV === 'production') {
    throw new Error('FATAL: JWT_SECRET (min 16 chars) must be set when NODE_ENV=production');
  }
  return DEV_FALLBACK_SECRET;
}

const JWT_SECRET = resolveJwtSecret();

function base64Url(input: Buffer | string): string {
  return Buffer.from(input)
    .toString('base64')
    .replace(/=/g, '')
    .replace(/\+/g, '-')
    .replace(/\//g, '_');
}

function timingSafeEquals(aStr: string, bStr: string): boolean {
  const a = Buffer.from(aStr);
  const b = Buffer.from(bStr);
  if (a.length !== b.length) return false;
  return crypto.timingSafeEqual(a, b);
}

export function hashDeviceId(deviceUuid: string): string {
  return crypto.createHash('sha256').update(deviceUuid).digest('hex');
}

function signPayload(payloadObj: Record<string, unknown>, ttlSeconds: number): string {
  const header = base64Url(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
  const payload = base64Url(
    JSON.stringify({ ...payloadObj, exp: Math.floor(Date.now() / 1000) + ttlSeconds })
  );
  const sig = base64Url(
    crypto.createHmac('sha256', JWT_SECRET).update(`${header}.${payload}`).digest()
  );
  return `${header}.${payload}.${sig}`;
}

function decodeVerifiedToken(authHeader: string | undefined): Record<string, unknown> | null {
  if (!authHeader || !authHeader.startsWith('Bearer ')) return null;
  const token = authHeader.slice(7);
  const parts = token.split('.');
  if (parts.length !== 3) return null;

  const [header, payload, sig] = parts;
  const expected = base64Url(
    crypto.createHmac('sha256', JWT_SECRET).update(`${header}.${payload}`).digest()
  );
  if (!timingSafeEquals(sig, expected)) return null;

  try {
    const decoded = JSON.parse(Buffer.from(payload, 'base64url').toString('utf8')) as Record<string, unknown>;
    if (typeof decoded.exp !== 'number' || decoded.exp < Math.floor(Date.now() / 1000)) {
      return null;
    }
    return decoded;
  } catch {
    return null;
  }
}

export function signToken(userId: string, ttlSeconds = 3600): string {
  return signPayload({ sub: userId, role: 'player' }, ttlSeconds);
}

export function signAdminToken(ttlSeconds = 7200): string {
  return signPayload({ sub: 'admin', role: 'admin' }, ttlSeconds);
}

export function verifyToken(authHeader: string | undefined): string | null {
  const decoded = decodeVerifiedToken(authHeader);
  if (!decoded || typeof decoded.sub !== 'string') return null;
  if (decoded.role === 'admin') return null; // Admin tokens are scoped to /v1/admin/*
  return decoded.sub;
}

export function verifyAdminToken(authHeader: string | undefined): boolean {
  const decoded = decodeVerifiedToken(authHeader);
  return Boolean(decoded && decoded.role === 'admin' && decoded.sub === 'admin');
}

export function verifyAdminPassword(password: string, env: NodeJS.ProcessEnv = process.env): { ok: boolean; configured: boolean } {
  const expected = env.ADMIN_PASSWORD?.trim();
  if (!expected) {
    if (env.NODE_ENV === 'production') return { ok: false, configured: false };
    return { ok: timingSafeEquals(password, 'admin-local-change-me'), configured: true };
  }
  return { ok: timingSafeEquals(password, expected), configured: true };
}

export function verifyRtdnSecret(headerValue: string | undefined, expectedSecret: string): boolean {
  if (!headerValue || !expectedSecret) return false;
  return timingSafeEquals(headerValue, expectedSecret);
}

export function silentSignIn(
  store: InMemoryStore,
  deviceUuid: string
): { player: PlayerRecord; accessToken: string } {
  const hash = hashDeviceId(deviceUuid);
  const existingId = store.deviceToUser.get(hash);
  if (existingId) {
    const player = store.players.get(existingId);
    if (player && !player.deletedAt) {
      return { player, accessToken: signToken(player.userId) };
    }
  }

  const userId = `usr_${crypto.randomBytes(6).toString('hex')}`;
  const player: PlayerRecord = {
    userId,
    deviceUuidHash: hash,
    playGamesId: null,
    createdAt: new Date().toISOString(),
    deletedAt: null,
  };
  store.players.set(userId, player);
  store.deviceToUser.set(hash, userId);

  return { player, accessToken: signToken(userId) };
}
