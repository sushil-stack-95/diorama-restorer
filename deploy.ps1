<#
.SYNOPSIS
  One-command setup, verification, and deploy runner for Diorama Restorer.
.EXAMPLE
  .\deploy.ps1 -Action verify           # Run asset validator + Python tests + backend tests
  .\deploy.ps1 -Action init-prod-env    # Generate strong random secrets in backend/.env.production
  .\deploy.ps1 -Action build-android    # Rebuild signed APK & AAB (uses android_native/key.properties if present)
  .\deploy.ps1 -Action start-local      # Start Landing (/), Play (/play), Admin (/admin) & API on :4000
  .\deploy.ps1 -Action docker-up        # Build & launch production container via docker compose
#>
param(
  [ValidateSet('verify', 'init-prod-env', 'build-android', 'start-local', 'docker-up')]
  [string]$Action = 'verify',
  [string]$Domain = 'https://yourdomain.com'
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root

function New-RandomHex([int]$Bytes = 24) {
  $buf = New-Object byte[] $Bytes
  [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($buf)
  return -join ($buf | ForEach-Object { $_.ToString('x2') })
}

function Invoke-Verify {
  Write-Host "=== [1/3] Asset Validator ===" -ForegroundColor Cyan
  python tools/asset-validator/validate_assets.py
  if ($LASTEXITCODE -ne 0) { throw "Asset validator failed" }

  Write-Host "=== [2/3] Validator Negative Tests ===" -ForegroundColor Cyan
  python -m unittest discover -s tools/asset-validator -p "test_*.py" -v
  if ($LASTEXITCODE -ne 0) { throw "Validator unit tests failed" }

  Write-Host "=== [3/3] Backend API Regression Tests ===" -ForegroundColor Cyan
  Push-Location backend
  try {
    npm test
    if ($LASTEXITCODE -ne 0) { throw "Backend tests failed" }
  } finally {
    Pop-Location
  }
  Write-Host "ALL CHECKS PASSED" -ForegroundColor Green
}

function Initialize-ProdEnv {
  $target = Join-Path $Root "backend\.env.production"
  if (Test-Path $target) {
    Write-Host "backend\.env.production already exists (not overwriting)." -ForegroundColor Yellow
    return
  }
  $jwt = New-RandomHex 32
  $admin = New-RandomHex 16
  $rtdn = New-RandomHex 24
  $dbPass = New-RandomHex 16
  $rootPass = New-RandomHex 16
  $content = @"
NODE_ENV=production
PORT=4000
CORS_ORIGINS=$Domain

JWT_SECRET=$jwt
ADMIN_PASSWORD=$admin
RTDN_WEBHOOK_SECRET=$rtdn

MYSQL_DATABASE=diorama_restorer
MYSQL_USER=diorama
MYSQL_PASSWORD=$dbPass
MYSQL_ROOT_PASSWORD=$rootPass

ADMOB_IS_TESTING=false
ADMOB_APP_ID=ca-app-pub-4092338212854824~4270827502
ADMOB_BANNER_ID=ca-app-pub-4092338212854824/9442428985
ADMOB_INTERSTITIAL_ID=ca-app-pub-4092338212854824/2861155874
ADMOB_REWARDED_ID=ca-app-pub-4092338212854824/8464836348

RAZORPAY_KEY_ID=
RAZORPAY_KEY_SECRET=
RAZORPAY_WEBHOOK_SECRET=
"@
  Set-Content -Path $target -Value $content -Encoding UTF8
  Write-Host "Created backend\.env.production with strong random secrets (gitignored)." -ForegroundColor Green
  Write-Host "Copy/rename to backend\.env on your server (never commit it)." -ForegroundColor Yellow
}

function Sync-WebAssets {
  Write-Host "=== Syncing prototype -> android_native/assets & website/play ===" -ForegroundColor Cyan
  $androidAssets = Join-Path $Root "android_native\app\src\main\assets"
  $websitePlay = Join-Path $Root "website\play"
  New-Item -ItemType Directory -Force -Path $androidAssets, $websitePlay | Out-Null
  Copy-Item "prototype\*" $androidAssets -Recurse -Force
  Copy-Item "shared\catalog\*.json" $androidAssets -Force
  Copy-Item "prototype\*" $websitePlay -Recurse -Force
}

function Build-Android {
  Sync-WebAssets
  Push-Location "android_native"
  try {
    .\gradlew.bat assembleRelease bundleRelease --no-daemon
    if ($LASTEXITCODE -ne 0) { throw "Android build failed" }
  } finally {
    Pop-Location
  }
  Get-Item "android_native\app\build\outputs\apk\release\app-release.apk",
           "android_native\app\build\outputs\bundle\release\app-release.aab" |
    Select-Object FullName, @{N='SizeKB';E={[math]::Round($_.Length/1KB,1)}}
}

switch ($Action) {
  'verify' { Invoke-Verify }
  'init-prod-env' { Initialize-ProdEnv }
  'build-android' { Build-Android }
  'start-local' {
    Push-Location backend
    try { npm start } finally { Pop-Location }
  }
  'docker-up' {
    Invoke-Verify
    if (-not (Test-Path "backend\.env")) {
      throw "Missing backend\.env. Run: .\deploy.ps1 -Action init-prod-env and copy it to backend\.env"
    }
    docker compose up -d --build
    if ($LASTEXITCODE -ne 0) { throw "docker compose failed" }
    Start-Sleep -Seconds 3
    Invoke-RestMethod "http://127.0.0.1:4000/health" | ConvertTo-Json
  }
}
