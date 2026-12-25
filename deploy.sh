#!/usr/bin/env bash
set -euo pipefail

# One-command Linux VPS / Cloud deployment for Diorama Restorer
# Usage:  DOMAIN="https://yourdomain.com" ./deploy.sh
# With MySQL 8+:  WITH_DB=1 DOMAIN="https://yourdomain.com" ./deploy.sh

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT_DIR"

DOMAIN="${DOMAIN:-http://localhost:4000}"

if [[ ! -f backend/.env ]]; then
  echo "[deploy] Generating backend/.env with strong random secrets..."
  JWT_SECRET="$(openssl rand -hex 32)"
  ADMIN_PASSWORD="$(openssl rand -hex 16)"
  RTDN_WEBHOOK_SECRET="$(openssl rand -hex 24)"
  MYSQL_PASSWORD="$(openssl rand -hex 16)"
  MYSQL_ROOT_PASSWORD="$(openssl rand -hex 16)"

  cat > backend/.env <<EOF
NODE_ENV=production
PORT=4000
CORS_ORIGINS=${DOMAIN}

JWT_SECRET=${JWT_SECRET}
ADMIN_PASSWORD=${ADMIN_PASSWORD}
RTDN_WEBHOOK_SECRET=${RTDN_WEBHOOK_SECRET}

MYSQL_DATABASE=diorama_restorer
MYSQL_USER=diorama
MYSQL_PASSWORD=${MYSQL_PASSWORD}
MYSQL_ROOT_PASSWORD=${MYSQL_ROOT_PASSWORD}

ADMOB_IS_TESTING=false
ADMOB_APP_ID=${ADMOB_APP_ID:-ca-app-pub-4092338212854824~4270827502}
ADMOB_BANNER_ID=${ADMOB_BANNER_ID:-ca-app-pub-4092338212854824/9442428985}
ADMOB_INTERSTITIAL_ID=${ADMOB_INTERSTITIAL_ID:-ca-app-pub-4092338212854824/2861155874}
ADMOB_REWARDED_ID=${ADMOB_REWARDED_ID:-ca-app-pub-4092338212854824/8464836348}

RAZORPAY_KEY_ID=${RAZORPAY_KEY_ID:-}
RAZORPAY_KEY_SECRET=${RAZORPAY_KEY_SECRET:-}
RAZORPAY_WEBHOOK_SECRET=${RAZORPAY_WEBHOOK_SECRET:-}
EOF
  chmod 600 backend/.env
  echo "[deploy] Created backend/.env (save ADMIN_PASSWORD from backend/.env to log into /admin)"
fi

if [[ "${WITH_DB:-0}" == "1" ]]; then
  docker compose --profile with-db up -d --build
else
  # Remove depends_on db check when launching single-container mode
  docker build -f backend/Dockerfile -t diorama-restorer:latest .
  docker rm -f diorama-restorer-app >/dev/null 2>&1 || true
  docker run -d --name diorama-restorer-app --restart unless-stopped \
    -p "${PORT:-4000}:4000" --env-file backend/.env diorama-restorer:latest
fi

echo "[deploy] Waiting for health check..."
for i in {1..15}; do
  if curl -fsS "http://127.0.0.1:${PORT:-4000}/health" >/dev/null; then
    echo "[deploy] OK! Live at ${DOMAIN} (/ , /play , /admin , /privacy , /delete-account)"
    exit 0
  fi
  sleep 2
done

echo "[deploy] ERROR: Health check timed out" >&2
exit 1
