# Google Play Store — Full Submission Kit & Copy-Paste Content

> **App:** Diorama Restorer · **Package:** `com.dioramarestorer.game` · **Build:** `v0.3.3-closedtest` (`versionCode=6`, `targetSdk=35`)

---

## 1. Ready Files to Upload (Exact Paths)

| Asset | File Path | Spec |
|---|---|---|
| **Signed App Bundle (`.aab`)** | `android_native/app/build/outputs/bundle/release/app-release.aab` | `774.7 KB` · Release-signed (`CN=Sushil Kumar`, valid until 2054) |
| **App Icon** | `play_store_assets/icon-512x512.png` | `512 × 512` PNG |
| **Feature Graphic** | `play_store_assets/feature-graphic-1024x500.png` | `1024 × 500` PNG |
| **Screenshot 1 (Before/After)** | `play_store_assets/screenshots/01-vintage-scooter.png` | `1280 × 720` PNG (16:9) |
| **Screenshot 2 (Clock)** | `play_store_assets/screenshots/02-brass-desk-clock.png` | `1280 × 720` PNG (16:9) |
| **Screenshot 3 (Chai Cart)** | `play_store_assets/screenshots/03-street-chai-cart.png` | `1280 × 720` PNG (16:9) |
| **Screenshot 4 (6 Shelves)** | `play_store_assets/screenshots/04-shelf-select.png` | `1280 × 720` PNG (16:9) |
| **Static Legal Website** | `website/` folder *(host on Netlify/Vercel/GitHub Pages)* | Gives live HTTPS `privacy.html` & `delete-account.html` URLs |

> [!TIP]
> Before uploading to Play Console, **drag-and-drop `website/`** onto Netlify Drop (free HTTPS in 60 seconds) so you immediately have:
> - **Website:** `https://<your-site>.netlify.app/`
> - **Privacy Policy URL:** `https://<your-site>.netlify.app/privacy.html`
> - **Account/Data Deletion URL:** `https://<your-site>.netlify.app/delete-account.html`

---

## 2. Create App in Play Console (Exact Inputs)

1. Open **Google Play Console** → **Create app**
2. **App name** *(16/30 chars)*:
   ```text
   Diorama Restorer
   ```
3. **Default language:** `English (United States)` (en-US) *(you can add `Hindi – hi-IN` later)*
4. **App or game:** `Game`
5. **Free or paid:** `Free`
6. Check the **Developer Program Policies** and **US export laws** declarations → **Create app**

---

## 3. Main Store Listing (Copy-Paste Ready)

### App Name *(16 / 30 chars)*
```text
Diorama Restorer
```

### Short Description *(76 / 80 chars)*
```text
Restore dusty miniatures to shine with ASMR cleaning, snapping & 6 dioramas!
```

### Full Description *(~1,450 / 4,000 chars)*
```text
Turn dusty, rusted vintage miniatures into gleaming keepsakes!

Diorama Restorer is a cozy, tactile restoration game designed for calm, satisfying sessions — completely offline-first with no account sign-in required.

HOW TO PLAY
1. Inspect & Orbit — Drag the background to rotate 360°, pinch to zoom, and double-tap to re-center.
2. Clean 4 Surface Layers — Follow the cozy workflow: Soft Brush (dust), Rust Scraper (oxidation), Sponge Polish (shine), and Paint Touch-Up (fresh color coat).
3. Unlock Seized Latches — Free jammed bolts and collars with oil spray, unscrewing, or heat gun hold interactions.
4. Drag & Snap Parts — Pull detached pieces from the tray onto glowing green ghost outlines with subtle haptic feedback.
5. Reveal & Share — Slide the Before/After wipe curtain, earn coins & stars, and export a 9:16 reveal card!

6 THEMED WORKSHOP SHELVES
• Vintage Garage — Vintage Scooter (Free)
• Old Study — Brass Desk Clock
• Street Stalls — Street Chai Cart
• Retro Cameras — Vintage Film Camera
• Mini Temples — Mini Temple Bell
• Classic Audio — Tabletop Radio

FEATURES
• 100% Offline-First — Progress, coins, unlocked shelves, and mask details save locally on your device.
• ASMR Scrub Audio & Cozy Ambient Rain — Velocity-mapped brushing sounds, pentatonic snap chimes, and native Android haptics.
• Trophy Display Shelf — Admire every restored miniature side-by-side in your gallery.
• Tool Skin Shop & Daily Bonus — Customize accents and claim a daily cozy coin reward.
• Step-by-Step Visual Guide — Illustrated How-to-Play guide included in English and हिन्दी (Hindi).
• Accessibility Options — Colorblind diagonal hatch hints, left-handed tray toggle, audio/rain/haptics toggles.
```

### Store Settings / Category
- **App or game:** `Game`
- **Category:** `Simulation` *(or `Casual`)*
- **Tags (pick up to 5):** `Casual`, `Simulation`, `Relaxing`, `Single player`, `Offline`
- **Email address:** `<your-support-email@gmail.com>` *(required)*
- **Website:** `https://<your-site>.netlify.app/`

---

## 4. App Content & Policy Declarations (Exact Answers)

| Section | Recommended Selection for `v0.3.3-closedtest` |
|---|---|
| **Privacy Policy** | `https://<your-site>.netlify.app/privacy.html` |
| **App Access** | `All functionality is available without special access` *(no login screen!)* |
| **Ads** | Check your exact APK state: currently `AndroidManifest.xml` includes `ADMOB_APP_ID` meta-data, **while no live AdMob SDK is initialized yet** (rewarded buttons are simulated previews). Select `No, my app does not contain ads` **only if** you remove the AdMob meta-data for closed testing; select `Yes, my app contains ads` once the live AdMob SDK is integrated. |
| **Content Rating (IARC)** | Enter email → Category `Game` → Answer **No** to violence, fear, sexuality, language, gambling, drugs, user-to-user chat, location sharing → Expected rating: **Everyone / 3+**. |
| **Target Audience** | Select **`13–15`, `16–17`, `18 and over`** *(avoid selecting under-13 to keep Families Policy compliance simple).* |
| **News App** | `No` |
| **COVID-19 / Health Apps** | `No` (`My app does not have any health features`) |
| **Government Apps** | `No` |
| **Financial Features** | `No` (`My app doesn't provide any financial features`) |
| **Data Safety** | For the **offline `v0.3.3` APK**: **No** personal data collected or shared off-device (all saves stay in local WebView storage). Account deletion URL: `https://<your-site>.netlify.app/delete-account.html`. *(Update Data Safety as soon as live AdMob SDK, Crashlytics, or remote backend sync are turned on!)* |

---

## 5. Closed Testing Release Setup (14-Day Rule)

1. Go to **Testing → Closed testing → Manage track → Create new release**
2. **Play App Signing:** Accept Google's managed Play App Signing (your `C:\secure\diorama-upload.jks` stays your **upload key**).
3. Upload **`android_native/app/build/outputs/bundle/release/app-release.aab`** (`774.7 KB`, `versionCode 6`).
4. **Release name:**
   ```text
   0.3.3-closedtest
   ```
5. **Release notes (`en-US`)** *(~290 / 500 chars)*:
   ```text
   <en-US>
   Closed Testing Preview v0.3.3:
   - 6 playable dioramas across themed workshop shelves
   - 4-layer restoration (Brush, Scraper, Polish, Paint) + latch micro-puzzles
   - Step-by-step visual How-to-Play guide (English & Hindi)
   - Trophy Display Shelf, Tool Skin Shop, Daily Bonus, 9:16 Share Card
   - ASMR audio, cozy ambient rain, native Android haptics & offline saves
   - Fixed detached part tray text contrast
   </en-US>
   ```
6. Click **Next → Save → Send for review** (usually approved within 1–3 days).
7. Under **Closed testing → Testers**:
   - Create an email list with **15–16 Gmail accounts** *(buffer above the 12-tester minimum!)*.
   - Copy the **Opt-in URL** (`Join on Android` / `Join on the web`).
   - Remind testers to **install and keep the app installed for 14 continuous days** and open/play at least a few times.

---

## 6. Ready-to-Send Tester Invite Message (WhatsApp / Telegram)

```text
Hey! I just launched the Closed Testing preview of my new cozy game "Diorama Restorer" on Google Play 🛠️✨

It's a tiny offline restoration game (~0.8 MB) with 6 vintage dioramas, ASMR cleaning sounds, haptics, and Hindi/English support.

How to join (takes 30 sec):
1. Open the tester link: <PASTE_PLAY_OPT_IN_URL>
2. Tap "Become a tester" → Download from Google Play
3. Try restoring the Vintage Scooter & please tap "Feedback" inside the game to share your rating!
4. Please keep it installed for 14 days so I can unlock the public Play Store launch 🙏
```

---

## 7. Quick Pre-Submit Sanity Checklist
- [ ] `website/` hosted on HTTPS & both `/privacy.html` and `/delete-account.html` open with `200 OK`
- [ ] `app-release.apk` tested once on a real Android phone (touch scrub, haptics, Share 9:16, EN/हि toggle)
- [ ] `C:\secure\diorama-upload.jks` + password backed up securely off-machine
- [ ] All Play Console left-sidebar checks show green (`Dashboard → Set up your app` 100%)
- [ ] At least **15–16 testers** opted in so the **12-tester / 14-day** clock never resets
