# Diorama Restorer — Unity Client (URP Mobile)

Open `client/` in **Unity 2022.3.20f1**. The repository now includes a Unity package manifest with URP 14, Input System, Addressables, TextMeshPro and Unity Test Framework dependencies. Open the folder as a Unity project and allow Package Manager to resolve dependencies on first launch. The project scaffold and an Editor menu command for generating a starter workshop scene with a procedural scooter blockout are present. The generated scene must still be created and checked in the Unity Editor.

## Directory Mapping (SDD v1.1 §3.1)
- `Assets/_Game/Core/` — `GameStateMachine`, `SaveService` (atomic offline-first v3 save + non-blocking sync queue), `AudioHapticsService` (velocity-mapped ASMR + pentatonic chimes).
- `Assets/_Game/Diorama/` — `DioramaManifestModels`, `MaskPainter` (512×512 RGBA8 RT + 64×64 CPU progress mirror + `"DR"` RLE encoder), `PartController`, `SnapSocket`, `DioramaOrbitCamera`.
- `Assets/_Game/Art/Shaders/` — `UnifiedRestoration.shader` (URP PBR restoration surface with dynamic RGBA MaskMap, before/after wipe, colorblind hint hatch, normal/metallic/AO/emission texture support) and `MaskBrushBlit.shader`.

## Unity project bootstrap

The `client/` directory is now a recognized Unity project root with:
- `ProjectSettings/ProjectVersion.txt` pinned to Unity 2022.3.20f1.
- `Packages/manifest.json` declaring URP 14.0.11, Input System, Addressables, TextMeshPro, UGUI and Unity Test Framework.
- Root `.gitignore` rules for Unity-generated folders and build outputs.

Unity will generate its local `Library/` cache and resolved package lock on first open. These generated files are intentionally not committed. No scene, scooter mesh, prefab or authored texture has been fabricated; those will be added as the next build step using repository-safe starter assets and editor tooling.
## Step 2 — Starter scene generation

After opening `client/` in Unity and allowing packages to resolve:
1. Wait for script compilation to finish.
2. From the top menu, choose **Diorama Restorer → Generate Starter Workshop Scene**.
3. Unity creates `Assets/_Game/Scenes/WorkshopStarter.unity` and reusable materials under `Assets/_Game/Art/Materials/`.
4. Open the generated scene and press Play. The procedural scooter is a proportion/material blockout for iteration, not a final production mesh.
5. The current generator creates a curved pressed-metal front shield and front mudguard, rounded torus tyres, custom ellipsoid meshes for the rear cowl, saddle and mirror housings, paired brake rotors with drill details, radial wheel spokes and segmented tyre tread. The scooter blockout also includes rear suspension dampers, front fork gaiters, chrome side rails, amber front indicators and a rear tail lamp. The latest fine-detail pass adds front-shield and rear-cowl seam accents, panel fasteners, rubberised footboard strips, heel plates, an exhaust header/silencer with heat shield, handlebar grips, control pods, brake levers, saddle piping and a rear grab rail. These are still procedural blockout details; inspect their placement and refine proportions/materials in Unity before treating them as production-ready. Do not overwrite generated material assets without checking their references.

The latest silhouette pass adds paired lower-body beltline trim, rear-cowl access-panel seams and cooling slots, plus raised footboard edge beads. The next surface-finish pass increases the deep-teal enamel smoothness, enables URP Lit clear-coat where supported, and adds rolled chrome shield-edge beads, a subtle centre press line and lower mounting details. These details are intended to visually connect the shield, floorboard and rear shell while keeping the scooter's main proportions readable. The latest presentation pass tunes the camera to a tighter 34-degree showcase view with HDR/MSAA enabled and a dark neutral background. Workshop lighting now uses a softer warm key, restrained cool fill, warm rim and a low-intensity overhead practical; a 128px box-projected realtime reflection probe refreshes once on awake for local chrome/enamel reflections. The key light uses softened shadow strength and adjusted bias. These are starter values: check probe refresh cost and lighting balance on target mobile hardware, and bake reflections/lighting for production if runtime capture is too expensive. It is editor tooling; the scene is created locally by Unity when the menu command is run, not by GitHub CI.

The workshop set-dressing pass adds a restrained service-bay floor outline with short safety ticks, a wall pegboard with tool silhouettes, a side shelf and a compact parts cabinet. These props are deliberately placed around the scooter's central display area to add workshop context without intentionally covering its silhouette. Final framing and occlusion still need visual review in Unity.
## Phase 1 — Visual Upgrade

The restoration shader now supports the following material maps while retaining the existing RGBA restoration-mask contract:

| Map / property | Purpose | Authoring guidance |
| --- | --- | --- |
| Base Map | Clean albedo / paint finish | Use authored base-color textures; avoid baked lighting or shadows. |
| Normal Map | Fine dents, stamped details and surface grain | Import as **Normal Map**; start with strength 0.6–1.0 on mobile. |
| Metallic Gloss Map | Metallic in R, smoothness in A | Enable **Use Metallic Map** only when this map is assigned. |
| AO Map | Contact grime and crevice shading in G | Keep subtle; AO should not replace real lighting. |
| Emission Map | Small lamps, indicators and workshop accents | Keep emission restrained to preserve a believable miniature look. |
| Dynamic Mask Map | R=dust, G=rust, B=polish, A=paint | Preserve channel order; restoration tools depend on it. |

### Vintage Scooter material pass

- Body panels: painted metal, medium metallic response, controlled smoothness.
- Chrome parts: high metallic response and smoothness; use separate materials where needed.
- Rubber: near-zero metallic, low smoothness, subtle normal detail.
- Seat: low metallic, soft smoothness, fine-grain normal map.
- Rust/dust: continue to use the runtime RGBA mask so cleaning visibly reveals the clean surface.

### Mobile rendering checklist

1. Use URP-compatible texture compression and mipmaps for all tiling/detail maps.
2. Prefer 1K maps for hero parts and 512px or lower for small accessories.
3. Keep real-time shadow distance and additional per-object lights conservative.
4. Use baked lighting for the workshop where possible; reserve reflection probes for key metallic surfaces.
5. Verify tangent-space normal maps on meshes with valid tangents.
6. Profile on a representative Android device; do not treat Editor frame rate as a mobile performance result.

### Validation status

The editor generator now builds the additional wheel and body details procedurally and saves its generated meshes as Unity assets when the menu command is run. The actual Unity scene and generated mesh assets are still created locally by the Editor and are not committed by this source change. Shader/C# compilation, visual QA, and Android profiling must therefore be completed in the full Unity project before treating this phase as visually verified.

## Runtime material profiles

`DioramaMaterialBinder` applies reusable material presets through `MaterialPropertyBlock`, avoiding per-renderer material instantiation. Add it to a scooter part or material-family parent, assign its target renderers, choose a preset (PaintedMetal, Chrome, Rubber, Leather, Glass, Wood or Stone), and optionally assign detail maps. The emission map can be tinted with the binder's HDR emission color. Use separate binders for different material families; the component applies safe mobile-oriented defaults and only enables the metallic/AO maps when textures are assigned. Custom values can be enabled for art-directed overrides.

Suggested Vintage Scooter mapping: chassis and cowling → PaintedMetal; headlight housing and trim → Chrome; tyres → Rubber; saddle → Leather; mirror lens → Glass.

## Quick Scene Setup (Vertical Slice `diorama_001`)
1. Place meshes with pivots named `part_*` and child anchor transforms named `socket_*` matching `../shared/catalog/diorama_001.json`.
2. Assign `UnifiedRestoration.shader` to restorable part materials and `MaskBrushBlit.shader` to the `MaskPainter.brushBlitMaterial` slot.
3. Assign optional normal, metallic/smoothness, AO and emission maps as appropriate. Enable **Use Metallic Map** only when a valid metallic gloss map is assigned.
4. Add the starter shelf (`diorama_001`–`diorama_003`) to the **Local/Built-In** Addressables group so onboarding stays offline-ready.
5. Before committing new assets, run: `python ../tools/asset-validator/validate_assets.py`.

## Restoration-gated part assembly

`PartController` checks each stage listed in `PartManifest.stages` against `cleanThreshold` before allowing a detached part to snap into its socket. A blocked drop reports `restoration` through `OnSnapBlocked`.

To enable the gate in a scene:
1. Add `PartRestorationProgressLink` beside the part's `MaskPainter` and `PartController` components.
2. Assign the matching painter and controller references in the Inspector (or keep them on the same GameObject and use Reset auto-assignment).
3. Ensure `PartManifest.stages` contains stage keys used by the painter: `dust`, `rust`, `polish` and/or `paint`.
4. Set `cleanThreshold` to the required completion ratio (for example, `0.9` means 90% stage completion).

If `stages` is null or empty, the part keeps its previous assembly behavior. The link subscribes/unsubscribes safely and synchronizes current progress when enabled. Each successful brush stroke now recalculates and emits progress for its affected stage, so the assembly gate receives live updates rather than relying on an external polling call.

## Phase 1 verification still required

- Compile in the project's exact URP package version.
- Check normal-map tangent basis, shadow casting, depth texture and before/after wipe on device.
- Compare scooter body, chrome, rubber and seat materials under the intended workshop lighting.
- Capture Android GPU/frame-time and memory measurements before tuning texture sizes or shader variants.

The latest grounding/depth pass lowers both scooter wheel centres by 0.02 scene units so the rounded tyre profile meets the workshop floor surface (the floor top is at y=-0.02). It also adds a low back-wall skirting strip and two narrow structural pilasters to give the workshop stronger architectural scale while keeping the central display zone clear. These are geometry/layout adjustments only; confirm tyre contact, cast shadows and prop framing in the generated Unity scene because no Editor render or device capture has been performed.

The shadow pass now uses the warm directional key as the single realtime shadow-casting light, with high shadow resolution, a 14-unit shadow distance, two cascades and stable-fit projection. Its bias/normal-bias values were tightened to reduce visibly detached contact shadows. The cool fill, warm rim and overhead practical point lights no longer cast realtime shadows, reducing additional shadow-map work on mobile hardware. Validate shadow acne, contact quality and GPU cost in the target Unity/URP build; these settings are starter tuning, not measured device results.
