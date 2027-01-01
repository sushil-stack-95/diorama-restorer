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

## Starter workshop material pass

The procedural workshop generator now applies differentiated surface responses to the scooter materials:
- **Enamel paint:** tuned metallic/smoothness values with a restrained URP clear-coat layer where the active shader exposes the supported properties.
- **Chrome and metal hardware:** higher metallic response and tighter highlights; the reflection probe supplies the workshop environment for reflection sampling.
- **Rubber:** non-metallic, lower-smoothness finish to avoid a wet/plastic appearance.
- **Leather:** non-metallic satin finish rather than chrome-like highlights.
- **Brake rotors/tool metal:** controlled mid-to-high metallic response with less polish than the chrome trim.

These are material parameter refinements, not a replacement for authored PBR texture maps. Fine-grain rubber bump, leather grain, paint micro-scratches and physically captured environment reflections still require texture assets and in-Unity visual tuning. The generator has not yet been compiled or rendered in Unity, so shader-property compatibility and the final appearance must be checked in the Editor.

## Procedural PBR surface maps

The workshop generator now creates small deterministic surface textures in `Assets/_Game/Art/Textures/` for enamel paint, rubber, leather, wood and concrete. Each applicable material receives a subtle greyscale albedo modulation map and a generated normal map; rubber and leather use stronger surface variation than the painted bodywork. The generator imports normal textures with Unity's Normal Map texture type before assigning them to the material.

These are procedural micro-surface breakup maps, not bespoke scanned materials or finished UV-authored assets. The maps are intentionally subtle and tileable; inspect scale and intensity on the generated scooter in Unity, especially on curved meshes and small parts. Chrome and polished metal are left texture-free so their reflection response is not blurred by unnecessary surface noise. The scene still needs Unity Editor compilation and visual QA.

## Vintage scooter decals and controlled wear

The starter scooter generator now adds a restrained fictional **AUREL 150** model identity: a small inset front badge, fine ivory/gold pinstripes, and a compact rear-cowl service label. These are generated as scene-level details using TextMeshPro and simple geometry, so no third-party scooter logo or external decal image is required.

A few muted edge accents suggest light handling wear around exposed panel edges. Wear is intentionally sparse; it is not a full damage, chipped-paint, or weathering simulation. Review decal placement, text scale, orientation and material contrast in the Unity Editor camera before treating the pass as final. TextMeshPro's default font asset and shader availability should also be confirmed in the target Unity installation.

## Scooter mechanical finishing pass

The procedural scooter now includes visible front-brake and throttle cable runs, a small fuel-filler cap assembly, a side kick-start lever with rubber toe pad, a rear-brake pedal/linkage, and wheel valve stems. These details are generated as separate editable scene objects and use dedicated dark cable, brass, chrome and rubber material responses.

This is a presentation-detail pass rather than a mechanically simulated drivetrain. Cable routing, fuel-cap clearance around the saddle, pedal placement and valve-stem visibility need camera-angle review in Unity. The generator source has been updated, but Unity compilation and rendered-scene QA have not yet been performed.

## Rear suspension coil refinement

The rear shock assemblies now include separate helical coil springs wrapped around the damper bodies, with upper and lower mount details. Each spring is built from short editable cylinder segments aligned along the shock axis, rather than a straight placeholder core. Coil spacing and silhouette should be checked from the final camera angles in Unity; this remains a procedural presentation mesh, not a physically simulated suspension.

## Scooter control cable routing refinement

The front-brake and throttle cable runs now use segmented cubic-Bezier sweeps to soften the bends between the handlebar controls and lower steering assembly. Four small retainers with visible fasteners have been added at selected points to visually anchor the cables to the steering area. The cables and clips remain separate editable scene objects; confirm that the clips sit against the intended frame surfaces and do not intersect the shield or fork when viewed in Unity.

## Formed rear cowl and body-panel transitions

The rear engine cowl has been upgraded from a single ellipsoid to a longitudinally shaped mesh with changing cross-sections. The front shoulder and tail taper toward their ends while the centre retains more engine volume, producing a more intentional pressed-shell silhouette. The mesh is closed at both ends.

New narrow upper shoulder beads and lower return lines follow sampled points from the same cowl profile, with a small tail closing seam and paired fasteners to clarify the panel boundary. These details are separate editable objects rather than baked decoration.

This is still procedural geometry: inspect normals, the saddle-to-cowl transition, rear wheel clearance, trim intersections and the final camera silhouette in Unity. Unity Editor compilation and rendered-scene QA have not yet been performed.

## Integrated scooter footboard and shield transition

The lower chassis block has been replaced with a closed, longitudinally segmented formed-deck mesh. Its bevelled eight-point cross-section, subtly tapered ends and shallow crowned upper surface give the footboard a more pressed-metal profile while keeping the deck as a single editable mesh asset.

Short chrome transition beads now bridge the lower front shield into the deck shoulders, with small dark press seams to define the junction. Existing rubber grip strips and footboard edge beads remain separate detailing layers.

Unity validation is still required: check mesh winding and shading, footboard contact with the shield, grip-strip offsets, ground clearance and camera-angle intersections. This is procedural geometry and has not yet been compiled or rendered in the Unity Editor.

## Rear wheel housing and engine casing integration

A separate formed rear mudguard now follows the rear tyre crown with a clearance gap, visually tying the wheel into the rear body without replacing the existing formed side cowl. The rear hub area gains a layered cast-engine casing, painted inspection cover, perimeter lip, central boss, cover fasteners and restrained cooling ribs. A support bracket and two silencer clamps connect the casing area to the existing exhaust assembly.

The mudguard generator now builds separate outer and inner skins with closed lateral returns and end caps, so the rear and front fenders are thin formed shells rather than single zero-thickness surfaces. Rear mudguard stays, mounting bosses and lower engine/frame transition details further connect the wheel, casing and exhaust region.

These are editable presentation meshes and fittings, not a mechanically accurate engine or suspension simulation. Inspect rear-wheel clearance, casing-to-spoke overlap, stay placement, exhaust clamp alignment, mesh normals and visibility from both side and three-quarter camera angles in Unity. Unity compilation and rendered-scene QA remain pending.

## Saddle mounting and rear-body proportion refinement

The saddle has been lifted above the formed rear cowl and now sits on a pair of visible dark-metal support rails. This removes the earlier deep overlap between the leather seat and the cowl volume and gives the seat-to-body junction a clearer mechanical read.

The fuel filler assembly has been moved from the top centreline beneath the saddle to the visible outer side of the rear cowl, with its ring, cap and centre fastener reoriented to face outward. This keeps the filler detail readable after the saddle height correction.

These are proportion and detail-placement refinements based on the generator's current coordinate layout. The final seat clearance, rail attachment points, filler visibility and side-panel intersection still need Unity camera-angle inspection; Unity compilation and rendered-scene QA remain pending.

## Starter workshop structural validation

After generating the starter scene, run **Diorama Restorer → Validate Starter Workshop Scene** from the Unity Editor. The validator opens the generated workshop scene and checks that the primary wheel, body, saddle, both saddle support rails and headlamp renderers exist, confirms the main camera object is present, reports front/rear tyre-to-floor contact gaps, checks the full 3D bounds separation between the saddle and rear cowl, verifies that both support rails reach the saddle mounting bounds, and warns if the combined scooter renderer bounds extend outside the Main Camera frustum.

This is a structural/bounds sanity check, not a substitute for rendered visual inspection. Material appearance, mesh normals, occlusion from the intended camera, reflections, shadows and actual play-mode behaviour still require opening the scene in Unity and inspecting it. The validator itself must be run in the Unity Editor; source-level checks alone do not establish that the scene compiles or passes these runtime bounds checks.

## Scooter cable-retainer mounting detail

The four steering-area cable retainers now include paired low-profile mounting feet and small brass bolt heads at the ends of each bridge. This makes the clips read more like attached brackets and keeps the mounting details independently editable in the generated scene. The existing centre retainer screw remains as a separate detail.

Check the feet and bolt heads for overlap with the cable, fork and shield in Unity from front and three-quarter views. This is a procedural geometry refinement only; Unity compilation and rendered visual QA have not yet been performed.

## Front shield formed-panel press ribs

The front leg shield now has two subtle transverse press ribs in addition to its centre press line and rolled edge beads. Each rib is built from short segments whose depth is sampled from the curved shield profile, so the detail follows the panel crown instead of using a straight bar across the surface.

The rib profile and dark-metal contrast are procedural approximations. Inspect their surface contact, shading, visibility and intersections with the edge trim in Unity from front and three-quarter views. Unity compilation and rendered visual QA remain pending.

## Steering and front-fork mechanical detailing

The procedural scooter now includes four additional steering-area detail groups:

- An upper steering-stem collar, handlebar clamp bridge and paired clamp bolts.
- Paired lower front-fork clamp bands with visible pinch bolts.
- Left and right headlamp stays connecting the lamp area back toward the steering assembly, with separate stay fasteners.

These are independent generated objects for easier inspection and editing. Their positions are based on the current blockout coordinates; confirm fit, orientation, visibility and intersections in Unity before treating the geometry as final. Unity compilation and rendered QA have not yet been performed.

## Headlamp retaining detail

The headlamp now has a separate retaining bezel and two small bezel fasteners around the lens area. These parts are separate generated objects so their depth and alignment can be adjusted independently. Inspect the bezel-to-lens overlap and screw placement in Unity; the current source-level geometry has not yet been rendered or visually approved.


## Engine, exhaust, suspension and hub finishing

The latest scooter detailing pass adds a secondary engine inspection plate with four screws, backing saddles and paired fasteners at the existing exhaust clamp locations, retaining collars and bolts at the rear shock eyes, plus bearing caps and five small retainer heads on each wheel face. These fittings reuse the current blockout coordinates and materials and remain separate editable objects.

The details are visual hardware approximations, not validated mechanical assemblies. In Unity, check that the inspection plate remains visible above the existing casing, exhaust saddle fasteners do not intersect the silencer, shock collars align with the damper eyes, and hub nuts remain clear of spokes and brake rotors. Unity compilation and rendered-scene QA have not yet been performed.


## Brake, frame and lighting hardware detail

The next scooter detailing pass adds front brake-caliper housings with bridge pieces and bleed screws, flexible caliper hose runs, two lower frame cross-members with gusset plates and fasteners, front axle end plates with retaining nuts and lock-pin accents, and a layered rear tail-lamp backing plate and bezel. All pieces are generated as separate editable scene objects and use the existing wheel, fork and body coordinate layout.

These additions are visual blockout hardware, not validated brake or chassis engineering. In Unity, inspect caliper-to-rotor alignment, hose clearance through steering travel, cross-member clearance beneath the footboard, axle hardware clearance against the hub/spokes, and tail-lamp bezel overlap. Unity compilation and rendered-scene QA have not yet been performed.

## Scooter lighting, mudguard and side-panel finishing

The latest finishing pass adds five detail groups to the procedural scooter:

- A ruby-red rear tail-lamp lens with three shallow optical flutes and a dedicated emissive material.
- Left/right rear amber indicators with metal stalks, mounting collars and bezels.
- Chrome bezels and retaining details around the existing front indicator pods.
- Paired front mudguard stays with separate fork-side and fender-side fasteners.
- Layered rear-cowl side badge plates, inset trim and small perimeter screws.

All additions are separate generated scene objects and reuse the current scooter coordinate system. They are visual detailing approximations, not certified lighting or structural components. Inspect lens overlap and emissive intensity, rear-indicator clearance around the cowl, front-stay clearance through the wheel/fork area, and side-badge contact with the formed cowl in Unity. Unity compilation and rendered-scene QA have not yet been performed.

## Final scooter surface and upholstery detail

The next finishing pass adds five groups of small, independently editable details:

- Fine transverse grooves across the existing footboard grip pads.
- Protective dust caps and lock collars on the front and rear tyre valve stems.
- Narrow chrome rolled-edge beads following the front and rear formed mudguards.
- Quarter-turn latch hardware and slot details on both rear-cowl access-panel areas.
- Restrained saddle side piping and short upholstery stitch accents.

The new geometry follows the current procedural blockout coordinates. It is intended to improve close-up readability, not to represent manufactured or mechanically certified components. Inspect footboard groove contact, valve-cap alignment, mudguard edge clearance, access-latch contact and saddle piping/stitch intersections from multiple camera angles in Unity. Unity compilation and rendered-scene QA have not yet been performed.

## Procedural mesh and material quality validation

The Unity Editor validation command now scans every mesh under the generated scooter root. It checks vertex coordinates and mesh bounds for non-finite values, reports missing or near-zero vertex normals, counts degenerate triangles, and checks renderer material slots for missing assignments. The scan reports the mesh/filter count and contributes findings to the overall validation result.

This is a diagnostic pass, not an automatic mesh-repair operation: it deliberately does not recalculate normals or rewrite topology because doing so could hide incorrect winding or damage hard-surface shading. Review any reported mesh by name and inspect its face orientation, smoothing boundaries and material response in Unity. The source change has not been compiled or run in the Unity Editor; these checks are implemented but remain unverified against an actual generated scene.

## Workshop lighting and reflection validation

The Unity Editor scene validator now reviews the generated lighting setup alongside scooter mesh quality. It reports missing or redundant directional shadow-casting lights, point lights that unexpectedly cast realtime shadows, a missing or low-resolution workshop reflection probe, a probe volume that does not contain the scooter bounds, and flat ambient lighting. The checks are diagnostic and do not silently change scene lighting.

Material creation also now fails gracefully with a clear Editor error if neither the URP Lit nor built-in Standard shader can be found, rather than attempting to construct a material with a null shader. Confirm the active render pipeline, shader inclusion and actual metal/enamel reflections in the Unity Editor. This source update has not been compiled or visually verified in Unity.

## Mesh topology safety checks

The scooter mesh validator now checks triangle index-array shape and verifies every triangle vertex index is within the mesh vertex array before reading triangle positions. Invalid indices are reported as errors and skipped safely, preventing the diagnostic pass itself from throwing while inspecting malformed generated geometry. Degenerate triangle detection continues for valid indices. This is still a diagnostic check; it does not repair topology or establish correct face winding, which must be reviewed in Unity.

## Formed scooter panel tessellation and seam shading

The procedural front shield, footboard, rear cowl and wheel-fender meshes use denser longitudinal, vertical, arc and cross-width sampling to reduce visibly faceted silhouettes and broad shading steps at close camera distances. The rear cowl also averages normals across its duplicated angular seam vertices, preventing a lighting discontinuity where the shell profile wraps around. Hard-surface trim remains separate geometry so panel boundaries and rolled edges retain their distinct appearance. Unity scene rendering and close-up visual inspection are still required to confirm the final result.


## Procedural wheel and body-shell shading refinement

The next mesh-quality pass increases sampling on the rounded tyre, ellipsoid fittings, front shield, rear cowl and formed wheel fenders. The tyre and ellipsoid generators now also average normals across duplicated parametric seam vertices, reducing the chance of a thin highlight break where each generated surface wraps back to its start. Existing separate trim and hard-surface parts are left untouched so their intentional boundaries are preserved.

This is a source-level geometry refinement only. Higher tessellation increases generated vertex and triangle counts, so inspect Editor generation time and mesh memory on the target machine. Confirm tyre tread alignment, shell shading, silhouette smoothness and the final material response in Unity; compilation and rendered-scene QA have not yet been performed.


## Wheel and mudguard clearance validation

Tyre and mudguard dimensions now share named generator constants. The scene validator checks the configured radial gap between the tyre's outer envelope and each mudguard's inner radius, plus the lateral coverage margin beyond the tyre tube. It reports warnings when radial clearance falls below 0.03 m or lateral margin falls below 0.04 m. These are parametric design checks, not collision simulations; rendered inspection is still required to confirm fit after transforms, tread details and camera perspective are considered.


The wheel/fender validation also requires both generated mudguard renderers to exist, and the wheel radius/tube dimensions used by tyre, tread and clearance checks are sourced from the same named constants to reduce configuration drift.


## Workshop scene component and collider validation

The starter-scene validator now checks the Main Camera's AudioListener and orbit-camera component, validates its field-of-view and clipping-plane ranges, and confirms that the workshop floor, backdrop and restoration bench have enabled colliders. Missing required scene objects or components are reported as validation errors; trigger colliders on the backdrop or bench are reported as warnings for review.

These checks verify scene wiring and basic collider availability only. They do not prove that collision shapes match the visible geometry, that the scooter has gameplay-ready interaction colliders, or that physics behaves correctly at runtime. Run the validator in the Unity Editor and test actual interactions in Play mode. Unity compilation and rendered-scene QA have not been performed as part of this source update.


## Scooter interaction collider readiness

The procedural scooter generator now adds non-convex MeshColliders to seven primary static interaction surfaces: both tyres, both formed mudguards, the front leg shield, the footboard and the rear engine cowl. The scene validator checks that each named surface exists, has a mesh, and has an enabled MeshCollider referencing the same mesh; it also rejects an unexpected convex setting. This gives raycast-based inspection and selection a collider surface to target without adding physics colliders to every decorative bolt, trim bead or cable.

These colliders are intended for static scene interaction and are not a complete dynamic vehicle collision setup. Non-convex MeshColliders should not be used on moving Rigidbody objects; use simplified convex collider compounds for any future moving scooter physics. The generator now adds a serialized starter-part bootstrap to each of these surfaces; see **Scooter restoration surface binding** below. Unity compilation, collider baking and Play Mode raycast testing have not been performed.


## Scooter restoration surface binding

The starter workshop generator now configures all seven primary scooter interaction surfaces with a dedicated material using `DioramaRestorer/UnifiedRestorationURP` and a serialized `StarterWorkshopPartBootstrap`. The generator preserves the source material's base tint, base texture, normal map and key metallic/smoothness values when creating the restoration material. Interaction meshes also receive recalculated tangent frames for the shader's normal-map path.

The generator also creates a shared material for the existing `Hidden/DioramaRestorer/MaskBrushBlit` shader and serializes that reference into each bootstrap. When the generated scene enters Play mode, each bootstrap creates or retrieves its `MaskPainter` and `PartController`, assigns the brush material, initializes the linear RGBA mask from the configured dirty-state values, creates a runtime `PartManifest`, and connects `PartRestorationProgressLink`. Brush updates are forwarded to the part controller as dust, rust, polish and paint stage progress. The Editor validator checks that all seven surfaces have the bootstrap and the expected restoration shader.

The starter scooter parts are intentionally configured as already installed (`startsDetached = false`) and do not receive snap sockets. This pass enables restoration-mask setup and progress reporting on the visual surfaces; it does not yet implement raycast-to-UV brush input, tool selection, detachable-part assembly, puzzle gating or persistence of mask deltas. The existing non-convex MeshColliders provide static raycast targets only. Unity compilation, scene regeneration, shader rendering, runtime initialization and Play Mode painting tests have not been performed, so verify the complete path in the Unity Editor before treating it as runtime-approved.

## Starter workshop brush interaction

The generated workshop camera now includes a lightweight pointer-to-surface restoration controller. Click or drag with the left mouse button, or touch and drag on mobile, over one of the seven configured scooter surfaces to paint its UV mask. Number keys **1–4** select Dust Brush, Rust Scraper, Sponge Polish and Paint Touch-Up; hold **Shift** for a larger/stronger brush. A runtime workshop panel shows the active tool, last surface hit and live completion percentages for dust removal, rust removal, polishing and paint repair. Pointer input is ignored while the pointer is over an EventSystem UI element.

This interaction forwards `RaycastHit.textureCoord` to each surface's `MaskPainter`, so the existing RGBA mask channels and stage-progress events are now reachable from the starter scene. The generated camera receives the controller automatically when the scene is regenerated. The controller uses the Unity Input System package already listed by the project. The scene still needs to be regenerated in Unity and tested in Play Mode; actual pointer behaviour, UI arbitration, shader output and touch-device behaviour have not been runtime-verified in this environment. The starter surfaces remain attached and no detach/snap assembly or persistent save/load flow is wired in this pass.

The progress panel subscribes to the active surface's stage-progress events and displays the four stage completion values. Switching to another scooter surface initializes the display from that surface's current CPU mask mirror; the panel is informational and does not replace the manifest's clean-threshold assembly checks.
