# Diorama Restorer

Implementation workspace based on the reviewed **Solution Design Document v1.1** ([docs/SDD-v1.1.md](docs/SDD-v1.1.md)).

## Structure
- `docs/SDD-v1.1.md` — Reviewed & upgraded Solution Design Document (complete exit criteria, RGBA8 MaskMap, gesture arbitration, anti-tamper coin ledger, Play Billing v7+/RTDN/UMP/deletion compliance, audio/ASMR, accessibility, geo-aware unit economics).
- `shared/` — JSON Schemas (`diorama-manifest.v2`, `save-snapshot.v3`) and the 3 bundled starter dioramas (`diorama_001` Vintage Scooter, `diorama_002` Brass Desk Clock, `diorama_003` Street Chai Cart).
- `client/` — Unity URP C# core scripts (`GameStateMachine`, `SaveService`, `AudioHapticsService`, `MaskPainter`, `PartController`, `SnapSocket`, `DioramaOrbitCamera`) and single-pass RGBA8 restoration shaders (`UnifiedRestoration.shader`, `MaskBrushBlit.shader`).
- `backend/` — Zero-dependency modular TypeScript API (Node 24+) + MySQL 8+ DDL migration (`migrations/001_initial_schema.sql`) + automated integration tests (`npm test`).
- `tools/asset-validator/` — Headless Python CI validator checking schemas, naming rules, dependency DAG acyclicity, GLB 2.0 headers/nodes, and `"DR"` RLE codec round-trip integrity.
- `prototype/` — Playable offline browser vertical slice (*Vintage Scooter*) served at `http://localhost:4000/` when running the backend.

## Quick Commands
```powershell
# 1. Run headless asset & schema validator
python tools/asset-validator/validate_assets.py

# 2. Run backend API integration tests
cd backend; npm test

# 3. Launch API + playable Vintage Scooter vertical slice at http://localhost:4000/
cd backend; npm start
```
