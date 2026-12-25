# Diorama Restorer — Unity Client (URP Mobile)

Open `client/` in **Unity 2022.3 LTS** (or Unity 6 LTS) with the **Universal Render Pipeline (URP)** mobile template and **Addressables** package installed.

## Directory Mapping (SDD v1.1 §3.1)
- `Assets/_Game/Core/` — `GameStateMachine`, `SaveService` (atomic offline-first v3 save + non-blocking sync queue), `AudioHapticsService` (velocity-mapped ASMR + pentatonic chimes).
- `Assets/_Game/Diorama/` — `DioramaManifestModels`, `MaskPainter` (512×512 RGBA8 RT + 64×64 CPU progress mirror + `"DR"` RLE encoder), `PartController`, `SnapSocket`, `DioramaOrbitCamera`.
- `Assets/_Game/Art/Shaders/` — `UnifiedRestoration.shader` (single-pass RGBA MaskMap + before/after wipe + colorblind hint hatch) and `MaskBrushBlit.shader`.

## Quick Scene Setup (Vertical Slice `diorama_001`)
1. Place meshes with pivots named `part_*` and child anchor transforms named `socket_*` matching `../shared/catalog/diorama_001.json`.
2. Assign `UnifiedRestoration.shader` to restorable part materials and `MaskBrushBlit.shader` to the `MaskPainter.brushBlitMaterial` slot.
3. Add the starter shelf (`diorama_001`–`diorama_003`) to the **Local/Built-In** Addressables group so onboarding stays offline-ready.
4. Before committing new assets, run: `python ../tools/asset-validator/validate_assets.py`.
