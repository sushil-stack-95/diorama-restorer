# Google Play Store Release Checklist & Build Guide

> **Important:** Google Play requires an **`.aab` (Android App Bundle)** signed with your **upload keystore** for all new app submissions. Use **`.apk`** builds only for local sideload testing.

## Why a Play Store Build Is Currently Blocked
1. **Unity Editor is not installed** on this machine (OpenJDK 21, Android SDK 34–37, and Flutter 3.50.3 *are* installed).
2. `client/` currently contains C# scripts and URP shaders only — it still needs:
   - Unity `ProjectSettings/` and enabled scenes (`Boot`, `ShelfSelect`, `DioramaScene`).
   - 3D `.glb`/`.fbx` meshes (`part_*`, `socket_*`) with baked AO and consolidated atlases validated by `tools/asset-validator/validate_assets.py`.
   - Live SDK wiring for **Google Play Billing v7+**, **AdMob + UMP Consent**, **Play Integrity API**, and **Firebase Crashlytics**.
3. **Production backend & signing secrets** are not yet configured:
   - Hosted API backed by MySQL 8+ (`backend/migrations/001_initial_schema.sql`), `JWT_SECRET`, `RTDN_WEBHOOK_SECRET`, Google Pub/Sub OIDC verification, and HTTPS `CORS_ORIGINS`.
   - Private **upload keystore** (`upload-keystore.jks`) stored securely outside git.

## Build Steps Once Unity LTS Is Installed
1. Install **Unity 2022.3 LTS** (or Unity 6 LTS) with **Android Build Support** (IL2CPP + OpenJDK + Android SDK/NDK).
2. Open `client/` in Unity, install **URP** and **Addressables**, add scenes to *Build Settings*, and confirm `targetSdkVersion >= 35` (check current Google Play annual API requirement).
3. Generate an upload keystore locally (do **not** commit it to git):
   ```powershell
   keytool -genkey -v -keystore upload-keystore.jks -alias upload -keyalg RSA -keysize 2048 -validity 10000
   ```
4. Export the signed Play Store `.aab` via [PlayStoreBuild.cs](../client/Assets/Editor/PlayStoreBuild.cs):
   ```powershell
   $env:ANDROID_KEYSTORE_PATH = "C:\secure\upload-keystore.jks"
   $env:ANDROID_KEYSTORE_PASS = "<password>"
   $env:ANDROID_KEY_ALIAS     = "upload"
   $env:ANDROID_KEY_PASS      = "<password>"
   $env:APP_VERSION_NAME      = "1.0.0"
   $env:APP_VERSION_CODE      = "1"

   & "C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe" `
     -batchmode -nographics -quit -projectPath "client" `
     -executeMethod DioramaRestorer.Editor.PlayStoreBuild.BuildReleaseAab
   ```
5. Upload `client/Builds/Android/DioramaRestorer-release.aab` to **Play Console → Internal Testing → Closed Testing (20+ testers, 14 days for new personal accounts) → Phased Production Rollout (`10% → 50% → 100%`)**.
6. Complete Play Console **Data Safety**, **App Content**, **Account Deletion URL** (`DELETE /v1/auth/account`), privacy policy, and store listing assets (`9:16` Shorts trailer + screenshots).
