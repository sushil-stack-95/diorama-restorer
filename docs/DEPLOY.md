# Server Deployment Guide — Diorama Restorer

One Node 24+ service serves **everything** out of the box (zero npm dependencies):

| Route | Purpose |
|---|---|
| `/` | Marketing Landing Page (with hero artwork, APK download, Play Demo CTA) |
| `/play` | Playable Web Game (3 dioramas, Shelf Select, Tutorial, ASMR) |
| `/admin` | Protected Admin Console (KPIs, Players, Shelf Prices, Live Config, Receipts, Telemetry) |
| `/privacy` | Public Privacy Policy URL for Google Play Console |
| `/delete-account` | Public Account Deletion URL for Google Play Console |
| `/download/diorama-restorer.apk` | Direct APK download (served when built locally) |
| `/v1/*` | REST API (Auth, Saves, Catalog, Coin Ledger, Play Billing, RTDN, Razorpay Web, Admin) |

## Quick Deploy (Docker — VPS / Railway / Render / Fly.io)
```bash
docker build -f backend/Dockerfile -t diorama-restorer .
docker run -d -p 4000:4000 \
  -e NODE_ENV=production \
  -e JWT_SECRET="<strong-random-32+chars>" \
  -e ADMIN_PASSWORD="<strong-admin-password>" \
  -e RTDN_WEBHOOK_SECRET="<strong-rtdn-secret>" \
  -e CORS_ORIGINS="https://yourdomain.com" \
  -e ADMOB_IS_TESTING=false \
  -e ADMOB_APP_ID="ca-app-pub-..." \
  diorama-restorer
```

## Direct Node 24+ Run (PM2 / systemd)
```bash
cd backend
cp .env.example .env   # Fill strong JWT_SECRET, ADMIN_PASSWORD, RTDN_WEBHOOK_SECRET
npm start
```

> [!IMPORTANT]
> Put Nginx / Caddy / Cloudflare in front for **HTTPS (TLS)** before pasting `/privacy` and `/delete-account` URLs into Google Play Console. Replace the in-memory store with the MySQL 8+ migration (`backend/migrations/001_initial_schema.sql`) before scaling past single-node closed testing.
