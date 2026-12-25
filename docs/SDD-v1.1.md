# Solution Design Document: Diorama Restorer

**Version:** 1.1 (Reviewed & Implementation-Ready — MVP + LiveOps + Monetization)
**Target Platform:** Android (Google Play Store), optional iOS later
**Core Loop:** Touch-orbit 3D inspection → Dust/rust cleaning, polishing & paint touch-up → Micro-puzzle release → Part snapping/assembly → Before-after wipe reveal & shelf unlock
**Primary Goal:** Maximum organic installs via short-form Reels/Shorts ("dust-to-shine" clips) + strong D1/D7 cozy retention.

> [!NOTE]
> **Changelog (v1.0 → v1.1):** Fixed raw LaTeX leaks and truncated Phase Exit Criteria table; expanded the state machine (`Paused`, `Tutorial`, `MicroPuzzle`, `ShelfSelect`); packed **Paint Touch-Up** into the unused `A` channel of the MaskMap (`RGBA8`); replaced GPU `ReadPixels` stalls with a coarse CPU progress mirror; added gesture arbitration rules, per-part `maskDeltas` + `dependsOn` DAG schema, immutable coin/IAP ledger for anti-tamper, MySQL 8+ migrations, Google Play Billing v7+ / RTDN / UMP / account deletion compliance, Play Integrity attestation, audio/ASMR synthesis specs, accessibility controls, and revised geo-aware unit economics.

---

## 1. Product & Gameplay Architecture

### 1.1 Core Gameplay States (State Machine)

A central runtime state machine governs the player experience across nine explicit states (expanded from the original four to handle mobile lifecycle, onboarding, and puzzle interactions):

| State | Responsibility | Entry / Exit Triggers |
|---|---|---|
| `Boot` | Load offline save, initialize audio/haptics, read starter shelf manifest, trigger non-blocking remote config & UMP consent check. | App launch → `ShelfSelect` or resume `inProgressState`. |
| `ShelfSelect` | Browse themed shelves, trigger background prefetch of upcoming bundles, launch diorama or shop. | Select unlocked diorama → `Tutorial` (first run) or `InspectOrbit`. |
| `Tutorial` | Step-highlighted gesture prompts (Orbit → Dust → Snap) for diorama #1 only; skippable after first step. | Complete 3 prompts → `InspectOrbit` / `SurfaceRestoration`. |
| `InspectOrbit` | 360-degree damped camera orbit around diorama bounding box, pinch-to-zoom, double-tap auto-center reset. | Tool selected & surface tapped → `SurfaceRestoration`; part dragged → `PartAssembly`. |
| `SurfaceRestoration` | Per-part dynamic UV RGBA8 mask painting via touch-drag raycasts. | Drag off surface / switch to Orbit lock → `InspectOrbit`; part latch tapped → `MicroPuzzle`; all part stages >= threshold & tray items left → `PartAssembly`. |
| `MicroPuzzle` | Short tactile unlock interaction (e.g., spray WD-40, hold heat gun, unscrew jammed latch) gating locked parts. | Puzzle complete → returns to prior active state with part unlocked. |
| `PartAssembly` | Drag detached components from bottom inventory tray (or floating staging) into magnetic target sockets respecting `dependsOn` order. | Drag released / cancelled → `SurfaceRestoration` or `InspectOrbit`; all parts cleaned & snapped → `CompletionShowcase`. |
| `CompletionShowcase` | Cinematic before/after wiping reveal curtain, directional light bloom, turntable orbit (9:16 Reels/Shorts export frame), coin/star disbursement, optional 2x rewarded offer. | Continue → `ShelfSelect` (with next shelf/diorama unlock pulse). |
| `Paused` | Freeze timers, ad/audio ducking, checkpoint save flush to disk. | App background / OS call / pause button → resumes exact prior state. |

#### Gesture Arbitration Rule (Critical Mobile UX Fix)
To prevent accidental orbiting while scrubbing or vice versa:
1. **Priority 1 — Inventory Tray Drag:** Pointer-down inside the bottom part tray always drags a part (`PartAssembly`).
2. **Priority 2 — Active Tool Hit:** If a restoration tool (`brush`, `scraper`, `polish`, `paint`, `puzzle`) is armed **and** pointer-down raycasts onto an active restorable part collider, lock gesture to painting/puzzle until pointer-up.
3. **Priority 3 — Background / Multi-touch:** Two-finger gesture always triggers pinch-zoom/pan; single-finger pointer-down on empty space (or when `orbit` mode is active) orbits the camera.
4. **Quick Toggle:** Single-tap `Inspect / Orbit` pill or double-tap empty background resets camera center and clears focus.

### 1.2 Surface Restoration & Packed RGBA8 MaskMap

Each restorable part uses a single packed `512×512` `RGBA8` dynamic `MaskMap` (1 MB uncompressed, pooled across levels) so a **single-pass URP shader** handles all four tools without multi-pass fill-rate bottlenecks:

| Channel | Tool | Initial Value (Dirty) | Target Value (Restored) | Shader Effect |
|---|---|---|---|---|
| **R** (Dust) | Soft Brush | `1.0` (thick dust) | `0.0` (clean) | Linearly attenuates matte dust albedo blend & raises roughness. |
| **G** (Rust / Grime) | Rust Scraper | `1.0` (heavy oxidation) | `0.0` (bare metal) | Abrasive screen-space mask clearing rust albedo & normal pitting. |
| **B** (Polish / Scratches) | Sponge & Polish | `0.0` (dull/scratched) | `1.0` (mirror gloss) | Raises URP smoothness, specular intensity & reflection probe weight. |
| **A** (Paint Touch-Up) | Paint Touch-Up | `0.0` (chipped primer) | `1.0` (fresh coat) | Restores vibrant primary base color map over cleared dust/rust areas. |

**Stage Dependency & Progress Rules:**
- Recommended tool order per part: `dust` (`R`) → `rust` (`G`) → `polish` (`B`) → `paint` (`A`). Some parts may only require a subset of stages declared in their manifest (e.g., chrome trim omits `paint`).
- **No GPU `ReadPixels` stalls:** Maintain a lightweight `64×64` CPU mirror grid per active part (4 KB per part × 10 parts = 40 KB) updated synchronously alongside every brush stroke stamp. Calculate per-channel completion % in `< 0.1 ms` on CPU during pointer-up or throttled at 4 Hz.
- **Before/After Wipe Snapshot:** Capture each part's initial mask state once on load (as a compact template reference ID, *not* a duplicated runtime RenderTexture) so the completion reveal shader can interpolate between `Mask_Before` and `Mask_Current` smoothly.

### 1.3 Part Assembly & Snapping
- Detached parts live in a scrollable bottom inventory tray (configurable left/right alignment for accessibility) or hover slightly offset near their socket.
- Dragging a part whose `dependsOn` prerequisites are already snapped reveals a glowing **magnetic ghost hull** preview at the target socket.
- Releasing inside `snapToleranceRadius` (default `0.45 m`) and within `snapAngleThresholdDeg` (default `< 25°`, auto-aligning beyond that when inside magnetic lock zone) triggers:
  - Exponential spring-damped settle interpolation (`180–260 ms`)
  - Micro-haptic impulse + pentatonic harmonic chime (ascending pitch on consecutive snaps)
  - Optional dust-puff particle burst on seating.
- If `dependsOn` prerequisites are not yet installed, tapping/dragging highlights the blocking prerequisite socket with an amber pulse and gentle muted thud.

### 1.4 Audio, ASMR & Accessibility
- **ASMR Velocity Synthesis:** Continuous scrub audio loops dynamically modulate bandpass cutoff frequency and gain from touch drag velocity (`px/s`), with distinct material profiles (`painted_metal`, `chrome`, `wood`, `glass`, `ceramic`, `fabric`).
- **Harmonic Snap Escalation:** Consecutive snaps within 6 seconds step up a cozy C-major pentatonic scale (`C5 → D5 → E5 → G5 → A5 → C6`).
- **Accessibility:**
  - Colorblind-safe shader pulse highlights for missed rust/dust spots (diagonal hatch + emissive rim instead of red-green tint alone).
  - Haptic intensity slider (`Off / Subtle / Full`).
  - Single-finger zoom slider fallback for pinch-zoom.
  - Reduced-motion toggle (instant cut instead of turntable spin).

### 1.5 Progression & Content Model
- **Chapters / Shelves:** 4–6 themed shelves (*Vintage Garage*, *Old Study*, *Street Stalls*, *Mini Temples*, *Retro Cameras*, *Classic Bikes*), each housing 5–8 thematic dioramas.
- **Pacing:** Early starter levels: 6–8 parts (60–90 second sessions). Mid/late tiers introduce ordered `dependsOn` assembly chains and `MicroPuzzle` blockers (WD-40 spray, heat gun, latch screw).
- **Offline-First Save:** 100% of core gameplay, progression, and local unlocks run offline with atomic disk writes (`temp → fsync → rename`). Remote sync runs through a non-blocking exponential-backoff queue.

---

## 2. Recommended Client & Backend Stack

### 2.1 Client Engine & Rendering
- **Engine:** Unity (LTS, Universal Render Pipeline — Mobile Target) using optimized Scriptable Render Passes and Unity Addressables.
- **Art Pipeline:** Low-to-mid poly modular GLB/FBX assets (target `8k–25k` tris per diorama total, `1k–4k` tris per part), baked ambient occlusion (AO) on UV1, consolidated texture atlases per diorama (`1024×1024` or `2048×2048` ASTC 6×6 on Android).
- **Binary Budget Rule:** Base APK/AAB shell capped at **60–90 MB** including the entire **starter shelf (first 3 dioramas)** so first-time user onboarding never stalls on a network call. Remaining packs delivered on demand via Addressables behind AWS S3 / CloudFront.
- **Performance Tiers:** Dynamic auto-scaling targeting 60 fps on mid/high devices and 30 fps thermal cap + 0.85× render scale when frame time exceeds 22 ms sustained or battery saver is enabled.

### 2.2 Backend & Services
- **API Layer:** Node.js (TypeScript) — NestJS-structured modular service (`config`, `auth`, `saves`, `catalog`, `billing`, `telemetry`).
- **Database:** MySQL 8+ relational schema storing:
  - `players`, `player_auth_identities`
  - `save_snapshots` (versioned JSON with optimistic lock `revision`)
  - `coin_ledger` (immutable append-only reward/spend ledger with `idempotency_key` to prevent save-edit cheating)
  - `iap_receipts` & `player_entitlements` (signed Google Play receipts + RTDN state)
  - `diorama_catalog`, `remote_configs`, `telemetry_events`
- **Authentication:** Device UUID silent onboarding backed by **short-lived JWT access tokens + refresh rotation** and optional **Google Play Games Sign-In** for cross-device sync. Validate sensitive billing/reward mutations with **Google Play Integrity API** attestation tokens.
- **Storage & CDN:** AWS S3 + CloudFront for Addressable asset bundles, signed master manifests, and optional share-ready showcase frames.

---

## 3. Data Model, Save Conflict Resolution & Folder Structure

### 3.1 Repository Layout

```text
diorama-restorer/
├── docs/
│   └── SDD-v1.1.md                  # Living solution design specification
├── shared/
│   ├── schemas/                     # JSON Schemas (manifest, save, config, telemetry)
│   └── catalog/                     # Sample shelf & diorama manifests
├── client/
│   └── Assets/_Game/
│       ├── Core/                    # GameStateMachine, SaveService, AudioHapticsService, Telemetry
│       ├── Diorama/                 # DioramaManifestModels, MaskPainter, PartController, SnapSocket, DioramaOrbitCamera
│       ├── UI/                      # HUD, Tray, BeforeAfterView, Shop (extensible stubs)
│       ├── Addressables/            # Remote catalog & bundle config
│       └── Art/
│           ├── Meshes/              # Base geometry & socket pivots (part_*, socket_*)
│           ├── MaskMaps/            # Default RGBA8 uncleaned states
│           ├── Shaders/             # Unified single-pass URP restoration shader
│           └── SFX/                 # ASMR scraping, dusting, polishing, snapping clips
├── backend/
│   ├── migrations/                  # MySQL 8+ relational DDL migrations
│   ├── src/
│   │   ├── auth/                    # Silent UUID auth, JWT, Play Games linking
│   │   ├── config/                  # Dynamic economy, A/B toggles, ad pacing
│   │   ├── saves/                   # Optimistic-lock snapshot sync & conflict merge
│   │   ├── catalog/                 # Shelves & diorama manifest delivery
│   │   ├── billing/                 # Google Play Billing verification, RTDN, coin ledger
│   │   └── telemetry/               # Batched event ingestion
│   └── tests/                       # Automated API & domain unit/integration tests
├── tools/
│   └── asset-validator/             # Headless CI validator (JSON schema, DAG, GLB, RLE, masks)
└── prototype/                       # Self-contained offline browser vertical slice (Vintage Scooter)
```

### 3.2 Save Conflict Resolution & RLE Mask Format
- **Optimistic Concurrency:** Every `PUT /v1/saves` sends `baseRevision`. If `server.revision > baseRevision`, the server returns `409 Conflict` with the current server snapshot and executes a deterministic merge hint:
  - `completedIds`: **union** (never lose completed dioramas)
  - `unlockedShelfIds`: **union**
  - `ownedEntitlements`: **server-authoritative** (derived from `iap_receipts`)
  - `coins`: **ledger-reconciled** (client delta capped/verified via `idempotencyKey` events)
  - `inProgressState`: highest `updatedAt` wins (user may be prompted on cross-device conflict if both have >15% progress).
- **Per-Part RLE Mask Delta Spec (`MaskDeltaEntry`):**
  - Stored per `partId` (fixing v1.0's unkeyed single string).
  - Binary format: `[magic: "DR" (2B)][version: u8][width: u16 LE][height: u16 LE][channelMask: u8][pairs: (runLength: u16 LE, value: u8)*]` encoded as Base64.
  - Quantizing each channel to 4-bit (16 steps) or 8-bit delta before RLE compresses a typical 64×64 progress mirror to **< 400 bytes per part**.

---

## 4. Monetization Strategy (Hybrid Model)

### 4.1 Rewarded Video Ads (Primary Free-User Revenue)
- **Hint / Highlight:** Pulses missed microscopic dust/rust patches with colorblind-safe emissive hatches or highlights blocking prerequisite sockets.
- **2× Coins Bonus:** Opt-in double payout presented strictly on the Completion Showcase card.
- **Instant Shelf Unlock / Skip Wait:** Bypasses coin progression gate to immediately unlock the next shelf.
- **Hyper-Brush Bonus (30s):** Purely optional *bonus* speed booster (wider raycast radius, faster attenuation) — **never an energy gate that blocks cozy play.**

### 4.2 In-App Purchases (IAP — High Margin)
- **Starter Pack (₹49–₹99):** 1 exclusive vintage diorama + permanent removal of non-rewarded interstitials + brass aesthetic brush skin.
- **Themed Shelf Packs (₹149–₹299):** Modular packs (5–8 dioramas each).
- **Cosmetic Tools & Workshop Themes:** Golden tools, studio lighting rigs, hardwood plinths.
- **No-Ads Pass (₹199–₹399 one-time):** Permanently disables non-opt-in interstitials.

### 4.3 Optional Interstitials & Pacing
- **Grace Period:** First 3–4 dioramas contain **zero** interstitials.
- **Cooldown:** Strictly between level-complete transitions, minimum `150–180 s` interval, never mid-restoration, maximum 1 per level.

### 4.4 Reels / Shorts Viral Pipeline (Zero-CAC Acquisition)
- Capture `9:16` (`1080×1920`) showcase turntable + before/after wipe directly using Android `MediaCodec` + scoped-storage `MediaStore` export (no legacy `WRITE_EXTERNAL_STORAGE` permission).
- Optional subtle corner watermark + native Android share intent sheet.

### 4.5 Revised Monthly Revenue Model (10,000 DAU Baseline — Explicit Assumptions)
- **Rewarded Ads:** Assuming India-first mix (~70% India at ~₹60–₹110 eCPM / ~$0.75–$1.30, ~30% Tier-1/2 at ~₹350–₹800 eCPM), 2.2 rewarded views/DAU, 85% fill rate → **~₹45,000–₹1,20,000/month** gross (₹15k–₹45k conservative all-Tier-3 floor matches v1.0).
- **IAP:** 1.2–2.0% monthly payer conversion on ~₹149 blended ARPPU → **~₹18,000–₹60,000/month** net of **15% Google Play Small Business fee** (before applicable GST).

---

## 5. Telemetry, Compliance & Reliability

### 5.1 Telemetry Events
- `diorama_start` / `diorama_complete` (`durationSec`, `toolSwitches`, `hintsUsed`)
- `mask_stage_complete` (`partId`, `channel`, `durationSec`, `cleanPct`)
- `part_snapped` (`partId`, `dropAttempts`, `orientationMissDeg`, `blockedByDep`)
- `micro_puzzle_complete` (`puzzleId`, `durationSec`)
- `showcase_replay_export` (`aspectRatio`, `sharedTarget`)
- `rewarded_ad_watched` / `interstitial_shown` (`placement`, `ecpmHint`)
- `bundle_download_fail` (`bundleKey`, `httpStatus`, `retryCount`)
- `perf_frame_drop` (`avgFps`, `thermalState`, `deviceTier`)

### 5.2 Google Play Store & Privacy Compliance
- **Google Play Billing Library:** Always target latest required Play Billing Library (**v7+**; verify annual Play minimum before submission) with **backend server verification** + **Real-Time Developer Notifications (RTDN)** via Cloud Pub/Sub for refunds/chargebacks/revocations.
- **Consent & Privacy:** Integrate **Google UMP SDK** (GDPR/EEA/UK/CCPA) before initializing AdMob mediation.
- **Account & Data Deletion:** Provide both an in-app button and a public web URL endpoint (`DELETE /v1/auth/account`) per Google Play User Data Policy.
- **Crash & ANR Targets (Play Vitals):** Crash rate `< 1.09%`, ANR rate `< 0.47%` monitored via Crashlytics / Unity Cloud Diagnostics.
- **Staged Rollout:** Internal Testing → Closed Testing (`20+` testers for 14 days for new personal developer accounts) → Phased Open Rollout (`10% → 50% → 100%`).

---

## 6. Phased Delivery Plan (With Complete Exit Criteria)

| Phase | Timeline | Deliverables | Exit Criteria |
|---|---|---|---|
| **Phase 0: Vertical Slice** | Weeks 1–3 | 1 test diorama (*Vintage Scooter*), orbit touch controls, RGBA8 dynamic mask painter + CPU mirror, 6 snap parts + dependency check, procedural ASMR SFX/haptics, headless browser prototype. | Stable 60 fps on mid-range Android (Snapdragon 680/732G); < 4% touch-misclassification in 5 playtests; core loop playable end-to-end in < 90s. |
| **Phase 1: Core Loop & Content** | Weeks 4–9 | 12–15 dioramas across 2 shelves, offline-first save + RLE delta persistence, modular tool tray, micro-puzzles, hint shader, CI asset validator. | Zero schema/DAG validation failures in CI; base AAB <= 90 MB with 3 starter dioramas bundled; cold-start to playable < 3.5s. |
| **Phase 2: Backend & LiveOps** | Weeks 10–13 | Modular Node.js/NestJS API, MySQL 8+ migrations, coin ledger, optimistic-lock cloud sync, S3/CloudFront Addressables staging, remote config & telemetry ingestion. | 99.5% API availability in staging load test (200 RPS); 0 lost saves across forced 409 conflict & offline-reconnect tests. |
| **Phase 3: Monetization & Launch** | Weeks 14–16 | AdMob mediation + UMP consent, Play Billing v7+ server verification + RTDN, account deletion flow, Play Console compliance, closed track → public rollout. | Crash rate < 0.8%, ANR < 0.35% during closed beta; 100% IAP receipt verification pass; D1 retention >= 38% target before 100% rollout. |

---

## 7. Key Technical Risks & Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| **Dynamic Mask Memory Bloat** | Thermal throttling & OOM crashes on 3–4 GB RAM phones. | Pooled `512×512` `RGBA8` textures (1 MB/part) + `64×64` CPU progress mirror + quantized RLE delta buffers persisted on exit. |
| **GPU `ReadPixels` Stalls** | Frame hitches during scrubbing when computing clean %. | Strictly prohibited during active drag; use CPU mirror grid updated per stamp. |
| **Snapping Precision Frustration** | Player drops & D1 churn on small screens. | Broad magnetic radii (`0.45 m`), ghost hulls, `< 25°` auto-align, single-tap socket focus, prerequisite pulse feedback. |
| **Gesture Conflict (Orbit vs. Scrub)** | Erratic camera motion while trying to clean fine details. | Deterministic 3-tier gesture arbitration + explicit `Inspect/Orbit` pill toggle. |
| **CDN / Addressable Delivery Failure** | Stalled onboarding or blocked shelf progression. | Bundle starter shelf (first 3 dioramas) directly in base APK/AAB; async prefetch next shelf; exponential retry with offline banner. |
| **Save Tampering / Coin Exploits** | Eroded IAP & rewarded ad revenue. | Server-authoritative `entitlements`, append-only `coin_ledger` with `idempotency_key`, Play Integrity checks on grants. |
