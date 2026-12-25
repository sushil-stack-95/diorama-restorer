# Diorama Restorer — Deployment Checklist (Updated v0.3.0)

> **Build:** `v0.3.0-closedtest` (`versionCode=3`, `targetSdk=35`)

---

## Completed ✅
- [x] Reviewed & upgraded SDD ([SDD-v1.1.md](SDD-v1.1.md))
- [x] Shared schemas + **6 playable dioramas** across 6 shelves (`Scooter`, `Clock`, `Chai Cart`, `Film Camera`, `Temple Bell`, `Tabletop Radio`)
- [x] Cosmetic Tool Skin Shop + **Daily Cozy Bonus (`+50c/day`)**
- [x] **9:16 Before/After Share Card** (native Android MediaStore Share Sheet + web PNG download)
- [x] **3-step Interactive Tutorial**, RLE offline saves, ASMR + **Cozy Ambient Rain** audio, **native Android haptics**
- [x] Custom adaptive launcher icon + dark launch theme (`#171412`)
- [x] Play Store graphics: `icon-512x512.png`, `feature-graphic-1024x500.png`, and **4 landscape `1280×720` screenshots** (`play_store_assets/screenshots/`)
- [x] Private upload keystore generated (`C:\secure\diorama-upload.jks`) & configured via `android_native/key.properties`
- [x] **Release-signed `.aab` & `.apk`** built & verified (SHA-256 matched)
- [x] Existing AdMob App/Unit IDs configured in `backend/.env` & `android_native/local.properties`
- [x] Restart-safe **persistent backend disk store** (`backend/data/store.json`) + client telemetry hook
- [x] Standalone static `website/` folder + server Landing (`/`), Play (`/play`), Admin (`/admin`), Privacy (`/privacy`), Account Deletion (`/delete-account`)
- [x] One-command deploy kit (`deploy.ps1` with auto-sync, `deploy.sh`, `docker-compose.yml`, `backend/Dockerfile`, GitHub Actions CI)
- [x] **Git repository initialized** with safe `.gitignore` protecting all secrets

---

## Remaining — Manual Go-Live Actions
- [ ] **Back up `C:\secure\diorama-upload.jks` + password** to encrypted cloud storage (losing it blocks future Play Store updates)
- [ ] **Smoke-test `app-release.apk` on 1 real Android phone** (verify touch scrub, haptics, share sheet, audio, landscape lock)
- [ ] **Host `website/` on HTTPS** (Netlify Drop / Vercel / GitHub Pages) to get live `privacy.html` & `delete-account.html` URLs
- [ ] **Upload `android_native/app/build/outputs/bundle/release/app-release.aab`** to **Play Console → Closed Testing** with `icon-512x512.png`, `feature-graphic-1024x500.png`, and `screenshots/*.png`
- [ ] Complete Play Console forms: Privacy URL, Account Deletion URL, Data Safety, Content Rating, App Access (*no login required*), Ads Declaration (*match live SDK state*)
- [ ] Enroll **15–16 testers** (buffer above 12 minimum) for **14 continuous days**
- [ ] Before public launch: rotate strong production secrets in server `.env`, create dedicated *Diorama Restorer* AdMob app, integrate live **AdMob + UMP + Google Play Billing v7+** *(keep Razorpay strictly for web companion store)*
