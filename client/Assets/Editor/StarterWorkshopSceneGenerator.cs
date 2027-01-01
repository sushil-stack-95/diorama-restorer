#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TMPro;

namespace DioramaRestorer.Editor
{
    /// <summary>
    /// Creates a deterministic, editable starter workshop scene and a blockout
    /// Vintage Scooter from Unity primitives. Replace blockout parts with authored
    /// meshes as the art pass progresses.
    /// </summary>
    public static class StarterWorkshopSceneGenerator
    {
        private const string SceneFolder = "Assets/_Game/Scenes";
        private const string MaterialFolder = "Assets/_Game/Art/Materials";
        private const string ScenePath = SceneFolder + "/WorkshopStarter.unity";
        private const float ScooterTyreMajorRadius = 0.335f;
        private const float ScooterTyreTubeRadius = 0.095f;
        private const float FrontFenderInnerRadius = 0.50f;
        private const float FrontFenderHalfWidth = 0.28f;
        private const float RearFenderInnerRadius = 0.52f;
        private const float RearFenderHalfWidth = 0.265f;

        [MenuItem("Diorama Restorer/Validate Starter Workshop Scene")]
        public static void ValidateGeneratedScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError("[Diorama Restorer] Workshop scene not found. Generate it before validation.");
                return;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int errors = 0;
            int warnings = 0;

            errors += ValidateRendererExists("Front Tyre - Rounded Tread");
            errors += ValidateRendererExists("Rear Tyre - Rounded Tread");
            errors += ValidateRendererExists("Front Mudguard - Curved Mesh");
            errors += ValidateRendererExists("Rear Wheel Housing - Formed Mudguard");
            errors += ValidateRendererExists("Rear Engine Cowl - Formed Shell");
            errors += ValidateRendererExists("Saddle - Sculpted Leather");
            errors += ValidateRendererExists("Saddle Support Rail Left");
            errors += ValidateRendererExists("Saddle Support Rail Right");
            errors += ValidateRendererExists("Headlamp Lens");
            errors += ValidateObjectExists("Main Camera");
            warnings += ValidateWheelFenderClearance();

            var floor = GameObject.Find("Workshop Floor");
            var frontTyre = GameObject.Find("Front Tyre - Rounded Tread");
            var rearTyre = GameObject.Find("Rear Tyre - Rounded Tread");
            var cowl = GameObject.Find("Rear Engine Cowl - Formed Shell");
            var saddle = GameObject.Find("Saddle - Sculpted Leather");
            var leftRail = GameObject.Find("Saddle Support Rail Left");
            var rightRail = GameObject.Find("Saddle Support Rail Right");
            var scooterRoot = GameObject.Find("Vintage Scooter - Procedural Blockout");
            var mainCamera = Camera.main;
            errors += ValidateWorkshopSceneComponents(mainCamera, floor);
            errors += ValidateWorkshopCollider("Workshop Backdrop");
            errors += ValidateWorkshopCollider("Restoration Bench");
            if (scooterRoot != null)
            {
                warnings += ValidateScooterMeshQuality(scooterRoot);
                errors += ValidateScooterInteractionColliders(scooterRoot);
                errors += ValidateScooterRestorationBindings(scooterRoot);
                warnings += ValidateLightingAndReflection(scooterRoot);
                if (mainCamera != null)
                    warnings += ValidateScooterCameraFraming(mainCamera, scooterRoot);
            }

            if (floor != null && frontTyre != null)
                warnings += ValidateTyreGrounding("Front", floor, frontTyre);
            if (floor != null && rearTyre != null)
                warnings += ValidateTyreGrounding("Rear", floor, rearTyre);

            if (cowl != null && saddle != null)
            {
                var cowlRenderer = cowl.GetComponent<Renderer>();
                var saddleRenderer = saddle.GetComponent<Renderer>();
                if (cowlRenderer != null && saddleRenderer != null)
                {
                    Bounds saddleBounds = saddleRenderer.bounds;
                    Bounds cowlBounds = cowlRenderer.bounds;
                    float verticalClearance = saddleBounds.min.y - cowlBounds.max.y;
                    bool boundsIntersect = saddleBounds.Intersects(cowlBounds);
                    if (boundsIntersect || verticalClearance < -0.025f)
                    {
                        errors++;
                        Debug.LogError("[Diorama Restorer] Saddle/cowl bounds intersect; "
                            + "vertical clearance is " + verticalClearance.ToString("F3") + " m.");
                    }
                    else
                    {
                        Debug.Log("[Diorama Restorer] Saddle/cowl bounds are separated; vertical "
                            + "clearance: " + verticalClearance.ToString("F3") + " m.");
                    }

                    if (leftRail != null)
                        errors += ValidateRailSeatContact("Left", leftRail, saddle);
                    if (rightRail != null)
                        errors += ValidateRailSeatContact("Right", rightRail, saddle);
                }
            }

            if (errors == 0)
                Debug.Log("[Diorama Restorer] Structural validation passed with " + warnings
                    + " grounding warning(s). Rendered visual QA still requires a Unity view.");
            else
                Debug.LogError("[Diorama Restorer] Structural validation found " + errors
                    + " error(s) and " + warnings + " warning(s).");
        }

        private static int ValidateWorkshopSceneComponents(Camera mainCamera, GameObject floor)
        {
            int errors = 0;
            if (mainCamera == null)
            {
                errors++;
                Debug.LogError("[Diorama Restorer] Main Camera is missing or is not tagged MainCamera.");
            }
            else
            {
                if (mainCamera.GetComponent<AudioListener>() == null)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Main Camera is missing its AudioListener.");
                }
                if (mainCamera.GetComponent<DioramaRestorer.Diorama.DioramaOrbitCamera>() == null)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Main Camera is missing DioramaOrbitCamera.");
                }
                if (mainCamera.GetComponent<DioramaRestorer.Diorama.WorkshopRestorationInput>() == null)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Main Camera is missing WorkshopRestorationInput.");
                }
                if (mainCamera.nearClipPlane <= 0f || mainCamera.farClipPlane <= mainCamera.nearClipPlane
                    || mainCamera.fieldOfView <= 1f || mainCamera.fieldOfView >= 179f)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Main Camera clipping planes or field of view are invalid.");
                }
            }
            if (floor == null)
            {
                errors++;
                Debug.LogError("[Diorama Restorer] Workshop Floor is missing.");
            }
            else
            {
                var floorCollider = floor.GetComponent<Collider>();
                if (floorCollider == null || !floorCollider.enabled)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Workshop Floor requires an enabled collider.");
                }
            }
            return errors;
        }

        private static int ValidateWorkshopCollider(string objectName)
        {
            var go = GameObject.Find(objectName);
            if (go == null)
            {
                Debug.LogError("[Diorama Restorer] Cannot validate collider; missing scene object: "
                    + objectName + ".");
                return 1;
            }
            var collider = go.GetComponent<Collider>();
            if (collider == null || !collider.enabled)
            {
                Debug.LogError("[Diorama Restorer] Missing or disabled collider on " + objectName + ".");
                return 1;
            }
            if (collider.isTrigger)
                Debug.LogWarning("[Diorama Restorer] " + objectName
                    + " collider is a trigger; confirm this is intentional for workshop physics.");
            return 0;
        }
        private static int ValidateWheelFenderClearance()
        {
            float tyreOuterRadius = ScooterTyreMajorRadius + ScooterTyreTubeRadius;
            float frontRadialClearance = FrontFenderInnerRadius - tyreOuterRadius;
            float rearRadialClearance = RearFenderInnerRadius - tyreOuterRadius;
            float frontLateralClearance = FrontFenderHalfWidth - ScooterTyreTubeRadius;
            float rearLateralClearance = RearFenderHalfWidth - ScooterTyreTubeRadius;
            const float minimumRadialClearance = 0.03f;
            const float minimumLateralClearance = 0.04f;
            int warnings = 0;

            if (frontRadialClearance < minimumRadialClearance)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Front mudguard radial clearance is "
                    + frontRadialClearance.ToString("F3") + " m; minimum target is "
                    + minimumRadialClearance.ToString("F3") + " m.");
            }
            if (rearRadialClearance < minimumRadialClearance)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Rear mudguard radial clearance is "
                    + rearRadialClearance.ToString("F3") + " m; minimum target is "
                    + minimumRadialClearance.ToString("F3") + " m.");
            }
            if (frontLateralClearance < minimumLateralClearance)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Front mudguard lateral coverage margin is below "
                    + minimumLateralClearance.ToString("F3") + " m.");
            }
            if (rearLateralClearance < minimumLateralClearance)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Rear mudguard lateral coverage margin is below "
                    + minimumLateralClearance.ToString("F3") + " m.");
            }

            Debug.Log("[Diorama Restorer] Wheel/fender geometry: front radial "
                + frontRadialClearance.ToString("F3") + " m, rear radial "
                + rearRadialClearance.ToString("F3") + " m, front lateral "
                + frontLateralClearance.ToString("F3") + " m, rear lateral "
                + rearLateralClearance.ToString("F3") + " m.");
            return warnings;
        }

        private static int ValidateScooterInteractionColliders(GameObject scooterRoot)
        {
            string[] interactionSurfaceNames =
            {
                "Front Tyre - Rounded Tread",
                "Rear Tyre - Rounded Tread",
                "Front Mudguard - Curved Mesh",
                "Rear Wheel Housing - Formed Mudguard",
                "Front Leg Shield - Curved Pressed Panel",
                "Footboard - Formed Pressed Deck",
                "Rear Engine Cowl - Formed Shell"
            };

            int errors = 0;
            int validColliders = 0;
            for (int i = 0; i < interactionSurfaceNames.Length; i++)
            {
                Transform surface = scooterRoot.transform.Find(interactionSurfaceNames[i]);
                if (surface == null)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Interaction surface is missing: "
                        + interactionSurfaceNames[i] + ".");
                    continue;
                }

                var meshFilter = surface.GetComponent<MeshFilter>();
                var meshCollider = surface.GetComponent<MeshCollider>();
                if (meshFilter == null || meshFilter.sharedMesh == null || meshCollider == null
                    || !meshCollider.enabled || meshCollider.sharedMesh != meshFilter.sharedMesh)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Missing, disabled or mismatched mesh interaction collider on "
                        + interactionSurfaceNames[i] + ".");
                    continue;
                }

                if (meshCollider.convex)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Static interaction surface must use a non-convex mesh collider: "
                        + interactionSurfaceNames[i] + ".");
                    continue;
                }
                validColliders++;
            }

            Debug.Log("[Diorama Restorer] Scooter interaction collider scan: "
                + validColliders + "/" + interactionSurfaceNames.Length + " primary surfaces ready.");
            return errors;
        }

        private static int ValidateScooterRestorationBindings(GameObject scooterRoot)
        {
            string[] surfaceNames =
            {
                "Front Tyre - Rounded Tread",
                "Rear Tyre - Rounded Tread",
                "Front Mudguard - Curved Mesh",
                "Rear Wheel Housing - Formed Mudguard",
                "Front Leg Shield - Curved Pressed Panel",
                "Footboard - Formed Pressed Deck",
                "Rear Engine Cowl - Formed Shell"
            };

            int errors = 0;
            int configured = 0;
            for (int i = 0; i < surfaceNames.Length; i++)
            {
                Transform surface = scooterRoot.transform.Find(surfaceNames[i]);
                if (surface == null) continue;

                var bootstrap = surface.GetComponent<DioramaRestorer.Diorama.StarterWorkshopPartBootstrap>();
                var renderer = surface.GetComponent<Renderer>();
                if (bootstrap == null)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Missing StarterWorkshopPartBootstrap on "
                        + surfaceNames[i] + ".");
                    continue;
                }

                if (!bootstrap.HasValidConfiguration || !bootstrap.HasBrushMaterial)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] " + surfaceNames[i]
                        + " has incomplete manifest stages or a missing mask brush material.");
                    continue;
                }

                if (renderer == null || renderer.sharedMaterial == null
                    || renderer.sharedMaterial.shader == null
                    || renderer.sharedMaterial.shader.name != "DioramaRestorer/UnifiedRestorationURP")
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] " + surfaceNames[i]
                        + " is not using the UnifiedRestoration shader material.");
                    continue;
                }
                configured++;
            }

            Debug.Log("[Diorama Restorer] Scooter restoration binding scan: "
                + configured + "/" + surfaceNames.Length + " surfaces configured.");
            return errors;
        }

        private static int ValidateScooterMeshQuality(GameObject scooterRoot)
        {
            int warnings = 0;
            int errors = 0;
            int meshCount = 0;
            int degenerateTriangles = 0;
            int invalidVertices = 0;
            int invalidNormals = 0;

            var meshFilters = scooterRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < meshFilters.Length; i++)
            {
                var filter = meshFilters[i];
                var mesh = filter.sharedMesh;
                if (mesh == null)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Missing mesh on " + filter.name + ".");
                    continue;
                }

                meshCount++;
                Vector3[] vertices = mesh.vertices;
                Vector3[] normals = mesh.normals;
                for (int v = 0; v < vertices.Length; v++)
                {
                    Vector3 point = vertices[v];
                    if (!IsFinite(point.x) || !IsFinite(point.y) || !IsFinite(point.z))
                        invalidVertices++;
                }

                if (normals == null || normals.Length != vertices.Length)
                {
                    invalidNormals++;
                }
                else
                {
                    for (int n = 0; n < normals.Length; n++)
                    {
                        Vector3 normal = normals[n];
                        if (!IsFinite(normal.x) || !IsFinite(normal.y) || !IsFinite(normal.z)
                            || normal.sqrMagnitude < 0.25f)
                            invalidNormals++;
                    }
                }

                int[] triangles = mesh.triangles;
                bool invalidTriangleIndex = false;
                if (triangles.Length % 3 != 0)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Mesh '" + filter.name
                        + "' has a triangle index count that is not divisible by three.");
                }

                for (int t = 0; t + 2 < triangles.Length; t += 3)
                {
                    int ia = triangles[t];
                    int ib = triangles[t + 1];
                    int ic = triangles[t + 2];
                    if (ia < 0 || ib < 0 || ic < 0
                        || ia >= vertices.Length || ib >= vertices.Length || ic >= vertices.Length)
                    {
                        invalidTriangleIndex = true;
                        continue;
                    }

                    Vector3 a = vertices[ia];
                    Vector3 b = vertices[ib];
                    Vector3 c = vertices[ic];
                    if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f)
                        degenerateTriangles++;
                }

                if (invalidTriangleIndex)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Mesh '" + filter.name
                        + "' contains triangle indices outside its vertex array.");
                }

                Bounds bounds = mesh.bounds;
                if (!IsFinite(bounds.center.x) || !IsFinite(bounds.center.y)
                    || !IsFinite(bounds.center.z) || !IsFinite(bounds.size.x)
                    || !IsFinite(bounds.size.y) || !IsFinite(bounds.size.z))
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Non-finite mesh bounds on " + filter.name + ".");
                }
            }

            var renderers = scooterRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var materials = renderers[i].sharedMaterials;
                if (materials == null || materials.Length == 0)
                {
                    errors++;
                    Debug.LogError("[Diorama Restorer] Renderer has no material: "
                        + renderers[i].name + ".");
                    continue;
                }

                for (int m = 0; m < materials.Length; m++)
                {
                    if (materials[m] == null)
                    {
                        errors++;
                        Debug.LogError("[Diorama Restorer] Renderer has a missing material slot: "
                            + renderers[i].name + ".");
                    }
                }
            }

            if (invalidVertices > 0)
            {
                errors++;
                Debug.LogError("[Diorama Restorer] Found " + invalidVertices
                    + " non-finite mesh vertex coordinate(s).");
            }
            if (invalidNormals > 0)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Found " + invalidNormals
                    + " missing, non-finite or near-zero mesh normal(s).");
            }
            if (degenerateTriangles > 0)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Found " + degenerateTriangles
                    + " degenerate triangle(s) across scooter meshes.");
            }

            Debug.Log("[Diorama Restorer] Mesh quality scan: " + meshCount + " meshes, "
                + meshFilters.Length + " mesh filters, " + errors + " error(s), "
                + warnings + " warning(s).");
            return errors + warnings;
        }

        private static int ValidateLightingAndReflection(GameObject scooterRoot)
        {
            int warnings = 0;
            var lights = Object.FindObjectsOfType<Light>();
            int directionalShadowLights = 0;
            int realtimePointLights = 0;

            for (int i = 0; i < lights.Length; i++)
            {
                var light = lights[i];
                if (light.type == LightType.Directional && light.shadows != LightShadows.None)
                    directionalShadowLights++;
                if (light.type == LightType.Point)
                {
                    realtimePointLights++;
                    if (light.shadows != LightShadows.None)
                    {
                        warnings++;
                        Debug.LogWarning("[Diorama Restorer] Point light '" + light.name
                            + "' has realtime shadows enabled; consider keeping fill/rim lights shadowless.");
                    }
                }
            }

            if (directionalShadowLights == 0)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] No directional shadow-casting key light was found.");
            }
            else if (directionalShadowLights > 1)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Found " + directionalShadowLights
                    + " directional shadow-casting lights; check for redundant shadow maps.");
            }

            var probes = Object.FindObjectsOfType<ReflectionProbe>();
            ReflectionProbe workshopProbe = null;
            for (int i = 0; i < probes.Length; i++)
            {
                if (probes[i].name == "Workshop Reflection Probe")
                {
                    workshopProbe = probes[i];
                    break;
                }
            }

            if (workshopProbe == null)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Workshop reflection probe is missing.");
            }
            else
            {
                if (workshopProbe.mode != ReflectionProbeMode.Realtime)
                {
                    warnings++;
                    Debug.LogWarning("[Diorama Restorer] Workshop reflection probe is not realtime; "
                        + "confirm baked probe data exists before changing its mode.");
                }

                if (workshopProbe.resolution < 64)
                {
                    warnings++;
                    Debug.LogWarning("[Diorama Restorer] Reflection probe resolution is below 64.");
                }

                Bounds probeBounds = workshopProbe.bounds;
                var renderers = scooterRoot.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    Bounds scooterBounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        scooterBounds.Encapsulate(renderers[i].bounds);

                    if (!probeBounds.Contains(scooterBounds.min)
                        || !probeBounds.Contains(scooterBounds.max))
                    {
                        warnings++;
                        Debug.LogWarning("[Diorama Restorer] Scooter bounds extend beyond the "
                            + "workshop reflection probe volume; inspect metallic reflections from "
                            + "the main camera.");
                    }
                }
            }

            if (RenderSettings.ambientMode == AmbientMode.Flat)
            {
                warnings++;
                Debug.LogWarning("[Diorama Restorer] Flat ambient lighting is active; "
                    + "metal and enamel may lose useful environment fill.");
            }

            Debug.Log("[Diorama Restorer] Lighting scan: " + lights.Length + " lights, "
                + directionalShadowLights + " directional shadow caster(s), "
                + realtimePointLights + " point light(s), " + probes.Length
                + " reflection probe(s), " + warnings + " warning(s).");
            return warnings;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static int ValidateObjectExists(string objectName)
        {
            if (GameObject.Find(objectName) == null)
            {
                Debug.LogError("[Diorama Restorer] Missing scene object: " + objectName);
                return 1;
            }
            return 0;
        }

        private static int ValidateRendererExists(string objectName)
        {
            var go = GameObject.Find(objectName);
            if (go == null || go.GetComponent<Renderer>() == null)
            {
                Debug.LogError("[Diorama Restorer] Missing renderer: " + objectName);
                return 1;
            }
            return 0;
        }

        private static int ValidateScooterCameraFraming(Camera camera, GameObject scooterRoot)
        {
            var renderers = scooterRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                Debug.LogWarning("[Diorama Restorer] Scooter has no renderers to frame.");
                return 1;
            }

            Bounds scooterBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                scooterBounds.Encapsulate(renderers[i].bounds);

            Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(camera);
            if (!GeometryUtility.TestPlanesAABB(frustumPlanes, scooterBounds))
            {
                Debug.LogWarning("[Diorama Restorer] Combined scooter bounds extend outside "
                    + "the Main Camera frustum. Review the initial orbit distance and framing.");
                return 1;
            }

            Debug.Log("[Diorama Restorer] Combined scooter bounds fit inside the Main Camera frustum.");
            return 0;
        }

        private static int ValidateRailSeatContact(string label, GameObject rail, GameObject saddle)
        {
            var railRenderer = rail.GetComponent<Renderer>();
            var saddleRenderer = saddle.GetComponent<Renderer>();
            if (railRenderer == null || saddleRenderer == null) return 0;

            if (!railRenderer.bounds.Intersects(saddleRenderer.bounds))
            {
                Debug.LogError("[Diorama Restorer] " + label
                    + " saddle support rail does not reach the saddle bounds.");
                return 1;
            }

            Debug.Log("[Diorama Restorer] " + label
                + " saddle support rail intersects the saddle mounting bounds.");
            return 0;
        }

        private static int ValidateTyreGrounding(string label, GameObject floor, GameObject tyre)
        {
            var floorRenderer = floor.GetComponent<Renderer>();
            var tyreRenderer = tyre.GetComponent<Renderer>();
            if (floorRenderer == null || tyreRenderer == null) return 0;

            float gap = tyreRenderer.bounds.min.y - floorRenderer.bounds.max.y;
            if (Mathf.Abs(gap) > 0.035f)
            {
                Debug.LogWarning("[Diorama Restorer] " + label + " tyre/floor gap is "
                    + gap.ToString("F3") + " m; expected near-zero contact.");
                return 1;
            }

            Debug.Log("[Diorama Restorer] " + label + " tyre contact gap: "
                + gap.ToString("F3") + " m.");
            return 0;
        }

        [MenuItem("Diorama Restorer/Generate Starter Workshop Scene")]
        public static void Generate()
        {
            EnsureFolder("Assets/_Game", "Scenes");
            EnsureFolder("Assets/_Game/Art", "Materials");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironment();
            CreateWorkshop();
            CreateScooter();
            ConfigureScooterRestorationBindings();

            var pivot = new GameObject("CameraTarget_Scooter").transform;
            pivot.position = new Vector3(0f, 1.05f, 0f);

            var cameraObject = new GameObject("Main Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 34f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.065f, 0.078f);
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.useOcclusionCulling = true;
            cameraObject.AddComponent<AudioListener>();
            var orbit = cameraObject.AddComponent<DioramaRestorer.Diorama.DioramaOrbitCamera>();
            SetPrivateField(orbit, "targetPivot", pivot);
            orbit.Configure(4.55f);

            var restorationInput = cameraObject.AddComponent<DioramaRestorer.Diorama.WorkshopRestorationInput>();
            restorationInput.Configure(camera);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log("[Diorama Restorer] Starter workshop scene generated at " + ScenePath);
        }

        private static void ConfigureEnvironment()
        {
            // Keep one well-controlled shadow source for a readable contact shadow
            // while avoiding three additional realtime point-light shadow maps.
            QualitySettings.shadowDistance = 14f;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.31f, 0.36f, 0.43f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.20f, 0.23f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.065f, 0.06f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.13f, 0.14f, 0.16f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.018f;

            var sunObject = new GameObject("Key Light - Warm Softbox");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.82f, 0.64f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.84f;
            sun.shadowBias = 0.025f;
            sun.shadowNormalBias = 0.20f;
            sun.shadowResolution = LightShadowResolution.High;
            sunObject.transform.rotation = Quaternion.Euler(38f, -28f, 0f);

            AddPointLight("Fill Light - Cool", new Vector3(-2.2f, 2.55f, -1.45f),
                new Color(0.48f, 0.66f, 1f), 30f, 4.2f);
            AddPointLight("Rim Light - Warm", new Vector3(1.65f, 2.45f, 1.75f),
                new Color(1f, 0.55f, 0.28f), 38f, 3.5f);
            AddPointLight("Workshop Practical - Soft Overhead", new Vector3(-0.35f, 3.15f, 0.15f),
                new Color(1f, 0.83f, 0.66f), 18f, 3.2f);

            var probeObject = new GameObject("Workshop Reflection Probe");
            probeObject.transform.position = new Vector3(0f, 1.15f, 0f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.resolution = 128;
            probe.size = new Vector3(5.5f, 3.4f, 5.5f);
            probe.center = Vector3.zero;
            probe.boxProjection = true;
            probe.intensity = 0.65f;
        }

        private static void CreateWorkshop()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Workshop Floor";
            floor.transform.position = new Vector3(0f, -0.12f, 0f);
            floor.transform.localScale = new Vector3(8f, 0.2f, 8f);
            Apply(floor, MakeMaterial("Workshop Concrete", new Color(0.20f, 0.21f, 0.22f), 0.05f, 0.35f));

            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "Workshop Backdrop";
            backWall.transform.position = new Vector3(0f, 1.8f, 3.6f);
            backWall.transform.localScale = new Vector3(8f, 3.8f, 0.15f);
            Apply(backWall, MakeMaterial("Backdrop Charcoal", new Color(0.075f, 0.085f, 0.10f), 0f, 0.5f));

            var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bench.name = "Restoration Bench";
            bench.transform.position = new Vector3(-2.1f, 0.55f, 0.8f);
            bench.transform.localScale = new Vector3(1.8f, 0.12f, 1.1f);
            var benchWood = MakeMaterial("Bench Wood", new Color(0.22f, 0.105f, 0.045f), 0f, 0.38f);
            Apply(bench, benchWood);

            CreateWorkshopSetDressing();
            CreateWorkshopDepthDetails();
        }

        private static void CreateWorkshopSetDressing()
        {
            var steel = MakeMaterial("Workshop Painted Steel", new Color(0.12f, 0.15f, 0.17f), 0.68f, 0.48f);
            var toolMetal = MakeMaterial("Workshop Tool Metal", new Color(0.42f, 0.46f, 0.49f), 0.82f, 0.62f);
            var safetyYellow = MakeMaterial("Workshop Safety Marking", new Color(0.82f, 0.55f, 0.12f), 0.12f, 0.42f);
            var pegboard = MakeMaterial("Workshop Pegboard", new Color(0.16f, 0.19f, 0.21f), 0.18f, 0.38f);

            // Low-contrast service-bay boundary and short hazard ticks anchor the scooter.
            CreatePart(null, "Service Bay Border - Left", PrimitiveType.Cube,
                new Vector3(-1.05f, -0.014f, 0f), new Vector3(0.025f, 0.008f, 3.0f),
                Quaternion.identity, safetyYellow);
            CreatePart(null, "Service Bay Border - Right", PrimitiveType.Cube,
                new Vector3(1.05f, -0.014f, 0f), new Vector3(0.025f, 0.008f, 3.0f),
                Quaternion.identity, safetyYellow);
            for (int i = 0; i < 5; i++)
            {
                float z = -1.2f + i * 0.22f;
                CreatePart(null, "Bay Marking Tick " + i, PrimitiveType.Cube,
                    new Vector3(-1.18f, -0.013f, z), new Vector3(0.12f, 0.008f, 0.025f),
                    Quaternion.identity, safetyYellow);
            }

            // Wall-mounted pegboard, shelves and a compact tool silhouette set.
            var board = CreatePart(null, "Workshop Tool Pegboard", PrimitiveType.Cube,
                new Vector3(-2.55f, 1.85f, 3.48f), new Vector3(1.65f, 1.45f, 0.08f),
                Quaternion.identity, pegboard);
            var shelf = CreatePart(null, "Workshop Wall Shelf", PrimitiveType.Cube,
                new Vector3(2.25f, 1.35f, 3.35f), new Vector3(1.55f, 0.10f, 0.42f),
                Quaternion.identity, steel);
            CreatePart(null, "Workshop Shelf Upright Left", PrimitiveType.Cube,
                new Vector3(1.58f, 0.92f, 3.48f), new Vector3(0.07f, 0.82f, 0.10f),
                Quaternion.identity, steel);
            CreatePart(null, "Workshop Shelf Upright Right", PrimitiveType.Cube,
                new Vector3(2.92f, 0.92f, 3.48f), new Vector3(0.07f, 0.82f, 0.10f),
                Quaternion.identity, steel);

            for (int i = 0; i < 4; i++)
            {
                float x = -3.12f + i * 0.38f;
                CreatePart(null, "Pegboard Tool Handle " + i, PrimitiveType.Cube,
                    new Vector3(x, 1.83f, 3.40f), new Vector3(0.045f, 0.48f, 0.045f),
                    Quaternion.Euler(0f, 0f, (i % 2 == 0) ? -8f : 8f), toolMetal);
                CreatePart(null, "Pegboard Tool Head " + i, PrimitiveType.Cube,
                    new Vector3(x, 2.08f, 3.40f), new Vector3(0.16f, 0.055f, 0.055f),
                    Quaternion.identity, toolMetal);
            }

            // Small parts cabinet sits to the right of the display area, outside the scooter silhouette.
            CreatePart(null, "Workshop Parts Cabinet", PrimitiveType.Cube,
                new Vector3(3.18f, 0.62f, 2.75f), new Vector3(0.72f, 1.18f, 0.52f),
                Quaternion.identity, steel);
            for (int row = 0; row < 3; row++)
            {
                float y = 0.28f + row * 0.34f;
                CreatePart(null, "Cabinet Drawer " + row, PrimitiveType.Cube,
                    new Vector3(3.18f, y, 2.475f), new Vector3(0.62f, 0.27f, 0.025f),
                    Quaternion.identity, pegboard);
                CreatePart(null, "Cabinet Drawer Pull " + row, PrimitiveType.Cube,
                    new Vector3(3.18f, y, 2.445f), new Vector3(0.18f, 0.025f, 0.025f),
                    Quaternion.identity, toolMetal);
            }
        }

        private static void CreateWorkshopDepthDetails()
        {
            var trim = MakeMaterial("Workshop Wall Base Trim", new Color(0.10f, 0.12f, 0.14f), 0.42f, 0.48f);
            var column = MakeMaterial("Workshop Structural Column", new Color(0.085f, 0.10f, 0.12f), 0.22f, 0.38f);

            // A low wall skirting strip and narrow pilasters add scale and depth
            // without intruding into the scooter's central presentation area.
            CreatePart(null, "Workshop Back Wall Skirting", PrimitiveType.Cube,
                new Vector3(0f, 0.10f, 3.48f), new Vector3(7.85f, 0.20f, 0.10f),
                Quaternion.identity, trim);
            CreatePart(null, "Workshop Left Wall Pilaster", PrimitiveType.Cube,
                new Vector3(-3.78f, 1.80f, 3.48f), new Vector3(0.18f, 3.55f, 0.18f),
                Quaternion.identity, column);
            CreatePart(null, "Workshop Right Wall Pilaster", PrimitiveType.Cube,
                new Vector3(3.78f, 1.80f, 3.48f), new Vector3(0.18f, 3.55f, 0.18f),
                Quaternion.identity, column);
        }

        private static void CreateScooter()
        {
            var root = new GameObject("Vintage Scooter - Procedural Blockout");
            var paint = MakeMaterial("Scooter - Deep Teal Enamel", new Color(0.035f, 0.30f, 0.31f), 0.72f, 0.82f);
            var chrome = MakeMaterial("Scooter - Chrome", new Color(0.72f, 0.76f, 0.80f), 0.92f, 0.88f);
            var rubber = MakeMaterial("Scooter - Rubber", new Color(0.025f, 0.028f, 0.03f), 0f, 0.32f);
            var leather = MakeMaterial("Scooter - Saddle Leather", new Color(0.16f, 0.055f, 0.025f), 0.02f, 0.48f);
            var lamp = MakeMaterial("Scooter - Headlamp Glass", new Color(0.72f, 0.84f, 0.92f), 0.2f, 0.9f);
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(0.12f, 0.18f, 0.22f));

            // Rounded torus tyres provide a believable sidewall and tread silhouette.
            CreateTorusTyre(root.transform, "Rear Tyre - Rounded Tread", new Vector3(0f, 0.41f, 0.72f),
                ScooterTyreMajorRadius, ScooterTyreTubeRadius, rubber);
            CreateTorusTyre(root.transform, "Front Tyre - Rounded Tread", new Vector3(0f, 0.41f, -0.83f),
                ScooterTyreMajorRadius, ScooterTyreTubeRadius, rubber);
            CreatePart(root.transform, "Rear Hub", PrimitiveType.Cylinder,
                new Vector3(0f, 0.41f, 0.72f), new Vector3(0.185f, 0.20f, 0.20f),
                Quaternion.Euler(0f, 0f, 90f), chrome);
            CreatePart(root.transform, "Front Hub", PrimitiveType.Cylinder,
                new Vector3(0f, 0.41f, -0.83f), new Vector3(0.185f, 0.20f, 0.20f),
                Quaternion.Euler(0f, 0f, 90f), chrome);

            var rotor = MakeMaterial("Scooter - Brake Rotor", new Color(0.38f, 0.41f, 0.43f), 0.88f, 0.72f);
            var darkMetal = MakeMaterial("Scooter - Dark Hardware", new Color(0.075f, 0.085f, 0.09f), 0.78f, 0.55f);
            AddWheelDetails(root.transform, "Rear", new Vector3(0f, 0.41f, 0.72f),
                ScooterTyreMajorRadius, rotor, chrome, darkMetal);
            AddWheelDetails(root.transform, "Front", new Vector3(0f, 0.41f, -0.83f),
                ScooterTyreMajorRadius, rotor, chrome, darkMetal);

            CreateFormedFootboard(root.transform, paint, chrome, darkMetal);
            CreateCurvedFrontShield(root.transform, paint);
            AddFrontShieldEdgeFinishing(root.transform, chrome, darkMetal);
            CreateFormedRearCowl(root.transform, paint, chrome, darkMetal);
            CreateWheelFender(root.transform, "Front Mudguard - Curved Mesh",
                new Vector3(0f, 0.41f, -0.83f), 0.54f, FrontFenderInnerRadius,
                FrontFenderHalfWidth, paint);
            AddRearAssemblyIntegration(root.transform, paint, chrome, darkMetal);

            CreatePart(root.transform, "Front Fork", PrimitiveType.Cylinder,
                new Vector3(0f, 0.95f, -0.82f), new Vector3(0.055f, 0.48f, 0.055f),
                Quaternion.Euler(-12f, 0f, 0f), chrome);
            CreatePart(root.transform, "Handlebar Stem", PrimitiveType.Cylinder,
                new Vector3(0f, 1.68f, -0.52f), new Vector3(0.045f, 0.25f, 0.045f),
                Quaternion.identity, chrome);
            CreatePart(root.transform, "Handlebar", PrimitiveType.Cylinder,
                new Vector3(0f, 1.88f, -0.52f), new Vector3(0.035f, 0.48f, 0.035f),
                Quaternion.Euler(0f, 0f, 90f), chrome);

            // Steering stem collar and a compact two-bolt handlebar clamp.
            CreatePart(root.transform, "Steering Stem Upper Collar", PrimitiveType.Cylinder,
                new Vector3(0f, 1.775f, -0.52f), new Vector3(0.058f, 0.035f, 0.058f),
                Quaternion.identity, darkMetal);
            CreatePart(root.transform, "Handlebar Clamp Bridge", PrimitiveType.Cube,
                new Vector3(0f, 1.895f, -0.52f), new Vector3(0.16f, 0.035f, 0.085f),
                Quaternion.identity, darkMetal);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root.transform, "Handlebar Clamp Bolt " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.052f, 1.918f, -0.52f),
                    new Vector3(0.012f, 0.009f, 0.012f), Quaternion.identity, chrome);
            }

            // Paired fork clamp bands and small lower pinch bolts add a readable
            // mechanical transition between the fork leg and front axle area.
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root.transform, "Front Fork Clamp Band " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.075f, 0.635f, -0.82f),
                    new Vector3(0.064f, 0.028f, 0.064f), Quaternion.identity, darkMetal);
                CreatePart(root.transform, "Front Fork Clamp Pinch Bolt " + side, PrimitiveType.Sphere,
                    new Vector3(side * 0.132f, 0.635f, -0.82f),
                    new Vector3(0.012f, 0.012f, 0.012f), Quaternion.identity, chrome);
            }

            // Short triangulated headlamp stays visually tie the lamp housing
            // back to the steering assembly without relying on a floating pod.
            CreateRodBetween(root.transform, "Headlamp Stay Left",
                new Vector3(-0.075f, 1.53f, -0.77f), new Vector3(-0.12f, 1.42f, -0.79f),
                0.012f, darkMetal);
            CreateRodBetween(root.transform, "Headlamp Stay Right",
                new Vector3(0.075f, 1.53f, -0.77f), new Vector3(0.12f, 1.42f, -0.79f),
                0.012f, darkMetal);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root.transform, "Headlamp Stay Bolt " + side, PrimitiveType.Sphere,
                    new Vector3(side * 0.12f, 1.42f, -0.79f),
                    new Vector3(0.018f, 0.018f, 0.012f), Quaternion.identity, chrome);
            }
            // Raise the saddle clear of the formed cowl and support it on visible rails.
            CreateRodBetween(root.transform, "Saddle Support Rail Left",
                new Vector3(-0.205f, 1.245f, 0.12f), new Vector3(-0.205f, 1.335f, 0.78f),
                0.014f, darkMetal);
            CreateRodBetween(root.transform, "Saddle Support Rail Right",
                new Vector3(0.205f, 1.245f, 0.12f), new Vector3(0.205f, 1.335f, 0.78f),
                0.014f, darkMetal);
            CreateEllipsoidPart(root.transform, "Saddle - Sculpted Leather",
                new Vector3(0f, 1.445f, 0.43f), new Vector3(0.29f, 0.13f, 0.53f), leather);
            CreatePart(root.transform, "Headlamp Housing", PrimitiveType.Cylinder,
                new Vector3(0f, 1.58f, -0.72f), new Vector3(0.10f, 0.19f, 0.19f),
                Quaternion.Euler(0f, 0f, 90f), chrome);
            CreatePart(root.transform, "Headlamp Lens", PrimitiveType.Sphere,
                new Vector3(0f, 1.58f, -0.83f), new Vector3(0.055f, 0.14f, 0.14f),
                Quaternion.identity, lamp);
            CreatePart(root.transform, "Headlamp Lens Retaining Bezel", PrimitiveType.Cylinder,
                new Vector3(0f, 1.58f, -0.875f), new Vector3(0.155f, 0.066f, 0.155f),
                Quaternion.Euler(90f, 0f, 0f), darkMetal);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root.transform, "Headlamp Bezel Screw " + side, PrimitiveType.Sphere,
                    new Vector3(side * 0.105f, 1.58f, -0.885f),
                    new Vector3(0.009f, 0.009f, 0.006f), Quaternion.identity, chrome);
            }

            CreatePart(root.transform, "Left Mirror Stem", PrimitiveType.Cylinder,
                new Vector3(-0.25f, 1.98f, -0.55f), new Vector3(0.018f, 0.23f, 0.018f),
                Quaternion.Euler(0f, 0f, -18f), chrome);
            CreatePart(root.transform, "Right Mirror Stem", PrimitiveType.Cylinder,
                new Vector3(0.25f, 1.98f, -0.55f), new Vector3(0.018f, 0.23f, 0.018f),
                Quaternion.Euler(0f, 0f, 18f), chrome);
            CreateEllipsoidPart(root.transform, "Left Mirror - Rounded Housing",
                new Vector3(-0.30f, 2.18f, -0.55f), new Vector3(0.11f, 0.07f, 0.12f), chrome);
            CreateEllipsoidPart(root.transform, "Right Mirror - Rounded Housing",
                new Vector3(0.30f, 2.18f, -0.55f), new Vector3(0.11f, 0.07f, 0.12f), chrome);

            var amber = MakeMaterial("Scooter - Amber Indicator", new Color(1f, 0.34f, 0.035f), 0.08f, 0.62f);
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_EmissionColor", new Color(0.28f, 0.055f, 0.005f));
            AddScooterDetails(root.transform, chrome, paint, rubber, amber, darkMetal);
            AddScooterFineDetails(root.transform, chrome, paint, rubber, darkMetal, leather);
            AddScooterSilhouettePass(root.transform, chrome, darkMetal, rubber);
            AddScooterDecalsAndWear(root.transform, paint, chrome, darkMetal);
            AddMechanicalFinishing(root.transform, chrome, rubber, darkMetal);
            AddEngineAndChassisFinishing(root.transform, chrome, darkMetal, rubber);
            AddBrakeAndFrameDetailPass(root.transform, chrome, darkMetal, rubber, amber);
            AddFinalSurfaceAndPanelPass(root.transform, chrome, darkMetal, rubber, leather);

            var stand = CreatePart(root.transform, "Centre Stand", PrimitiveType.Cylinder,
                new Vector3(0f, 0.20f, 0.22f), new Vector3(0.025f, 0.27f, 0.025f),
                Quaternion.Euler(0f, 0f, 12f), chrome);
            stand.isStatic = false;
        }

        private static void CreateTorusTyre(Transform parent, string name, Vector3 centre,
            float majorRadius, float tubeRadius, Material material)
        {
            const int ringSegments = 64;
            const int tubeSegments = 16;
            var vertices = new Vector3[(ringSegments + 1) * (tubeSegments + 1)];
            var triangles = new int[ringSegments * tubeSegments * 6];

            for (int ring = 0; ring <= ringSegments; ring++)
            {
                float u = ring / (float)ringSegments * Mathf.PI * 2f;
                for (int tube = 0; tube <= tubeSegments; tube++)
                {
                    float v = tube / (float)tubeSegments * Mathf.PI * 2f;
                    float radial = majorRadius + tubeRadius * Mathf.Cos(v);
                    float x = tubeRadius * Mathf.Sin(v);
                    float y = centre.y + radial * Mathf.Cos(u);
                    float z = centre.z + radial * Mathf.Sin(u);
                    vertices[ring * (tubeSegments + 1) + tube] = new Vector3(x, y, z);
                }
            }

            int ti = 0;
            for (int ring = 0; ring < ringSegments; ring++)
            for (int tube = 0; tube < tubeSegments; tube++)
            {
                int a = ring * (tubeSegments + 1) + tube;
                int b = a + tubeSegments + 1;
                // Outward-facing winding for the tyre's rounded outer surface.
                // Outward-facing winding for the ellipsoid shell.
                triangles[ti++] = a; triangles[ti++] = a + 1; triangles[ti++] = b;
                triangles[ti++] = a + 1; triangles[ti++] = b + 1; triangles[ti++] = b;
            }

            var mesh = new Mesh { name = name.Replace(" ", "_") };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();

            // Both parametric directions duplicate their seam vertices. Average
            // the matching normals so the tyre has continuous highlights around
            // the circumference and across the tube closure.
            Vector3[] tyreNormals = mesh.normals;
            for (int tube = 0; tube <= tubeSegments; tube++)
            {
                int first = tube;
                int last = ringSegments * (tubeSegments + 1) + tube;
                Vector3 seamNormal = (tyreNormals[first] + tyreNormals[last]).normalized;
                tyreNormals[first] = seamNormal;
                tyreNormals[last] = seamNormal;
            }
            for (int ring = 0; ring <= ringSegments; ring++)
            {
                int first = ring * (tubeSegments + 1);
                int last = first + tubeSegments;
                Vector3 seamNormal = (tyreNormals[first] + tyreNormals[last]).normalized;
                tyreNormals[first] = seamNormal;
                tyreNormals[last] = seamNormal;
            }
            mesh.normals = tyreNormals;
            mesh.RecalculateBounds();
            CreateMeshPart(parent, name, mesh, material);
        }


        private static void AddWheelDetails(Transform parent, string label, Vector3 centre,
            float wheelRadius, Material rotor, Material chrome, Material darkMetal)
        {
            // Twin slim brake rotors sit just outside each hub face.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.112f;
                CreateBrakeRotor(parent, label + " Brake Rotor " + side, centre, x,
                    wheelRadius * 0.72f, rotor, darkMetal);
                CreateWheelSpokes(parent, label + " Spokes " + side, centre, x,
                    wheelRadius * 0.91f, chrome);
            }

            // Compact axle caps and a visible rear/front hub fastener.
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(parent, label + " Axle Cap " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.145f, centre.y, centre.z),
                    new Vector3(0.055f, 0.055f, 0.055f),
                    Quaternion.Euler(0f, 0f, 90f), darkMetal);
            }
            CreateTyreTread(parent, label + " Tyre Tread", centre, wheelRadius,
                ScooterTyreTubeRadius, darkMetal);
        }

        private static void CreateBrakeRotor(Transform parent, string name, Vector3 centre,
            float x, float radius, Material material, Material darkMetal)
        {
            const int segments = 48;
            const float innerRadius = 0.095f;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                float y = Mathf.Cos(a);
                float z = Mathf.Sin(a);
                vertices[i * 2] = new Vector3(x, centre.y + y * radius, centre.z + z * radius);
                vertices[i * 2 + 1] = new Vector3(x, centre.y + y * innerRadius, centre.z + z * innerRadius);
                if (i == segments) continue;
                int k = i * 6;
                int p = i * 2;
                triangles[k] = p; triangles[k + 1] = p + 2; triangles[k + 2] = p + 1;
                triangles[k + 3] = p + 1; triangles[k + 4] = p + 2; triangles[k + 5] = p + 3;
            }
            var mesh = new Mesh { name = name.Replace(" ", "_") };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CreateMeshPart(parent, name, mesh, material);

            // Six dark rotor drill marks provide a perforated-disc read at game scale.
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                var p = new Vector3(x + Mathf.Sign(x) * 0.002f,
                    centre.y + Mathf.Cos(a) * radius * 0.78f,
                    centre.z + Mathf.Sin(a) * radius * 0.78f);
                CreatePart(parent, name + " Drill " + i, PrimitiveType.Sphere, p,
                    new Vector3(0.008f, 0.018f, 0.018f), Quaternion.identity, darkMetal);
            }
        }

        private static void CreateWheelSpokes(Transform parent, string name, Vector3 centre,
            float x, float radius, Material material)
        {
            const int spokeCount = 10;
            for (int i = 0; i < spokeCount; i++)
            {
                float a = i / (float)spokeCount * Mathf.PI * 2f;
                float b = a + Mathf.PI / spokeCount;
                var start = new Vector3(x, centre.y + Mathf.Cos(a) * 0.105f,
                    centre.z + Mathf.Sin(a) * 0.105f);
                var end = new Vector3(x, centre.y + Mathf.Cos(b) * radius,
                    centre.z + Mathf.Sin(b) * radius);
                CreateRodBetween(parent, name + " " + i, start, end, 0.009f, material);
            }
        }

        private static void CreateTyreTread(Transform parent, string name, Vector3 centre,
            float majorRadius, float tubeRadius, Material material)
        {
            const int around = 48;
            const int across = 3;
            var vertices = new Vector3[around * across * 4];
            var triangles = new int[around * across * 6];
            int vi = 0, ti = 0;
            for (int i = 0; i < around; i++)
            {
                float a0 = (i + 0.12f) / around * Mathf.PI * 2f;
                float a1 = (i + 0.88f) / around * Mathf.PI * 2f;
                for (int row = 0; row < across; row++)
                {
                    float x0 = Mathf.Lerp(-tubeRadius * 0.82f, tubeRadius * 0.82f, row / (float)across);
                    float x1 = Mathf.Lerp(-tubeRadius * 0.82f, tubeRadius * 0.82f, (row + 1f) / across);
                    float r = majorRadius + tubeRadius + 0.006f;
                    vertices[vi++] = new Vector3(x0, centre.y + Mathf.Cos(a0) * r, centre.z + Mathf.Sin(a0) * r);
                    vertices[vi++] = new Vector3(x0, centre.y + Mathf.Cos(a1) * r, centre.z + Mathf.Sin(a1) * r);
                    vertices[vi++] = new Vector3(x1, centre.y + Mathf.Cos(a0) * r, centre.z + Mathf.Sin(a0) * r);
                    vertices[vi++] = new Vector3(x1, centre.y + Mathf.Cos(a1) * r, centre.z + Mathf.Sin(a1) * r);
                    int p = vi - 4;
                    triangles[ti++] = p; triangles[ti++] = p + 1; triangles[ti++] = p + 2;
                    triangles[ti++] = p + 2; triangles[ti++] = p + 1; triangles[ti++] = p + 3;
                }
            }
            var mesh = new Mesh { name = name.Replace(" ", "_") };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CreateMeshPart(parent, name, mesh, material);
        }

        private static void CreateHelicalSpring(Transform parent, string name,
            Vector3 start, Vector3 end, float coilRadius, int turns, int segmentsPerTurn,
            float wireRadius, Material material)
        {
            Vector3 axis = end - start;
            float length = axis.magnitude;
            if (length < 0.001f || turns < 1 || segmentsPerTurn < 3) return;

            Vector3 direction = axis / length;
            Vector3 reference = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.92f
                ? Vector3.right : Vector3.up;
            Vector3 basisA = Vector3.Cross(direction, reference).normalized;
            Vector3 basisB = Vector3.Cross(direction, basisA).normalized;
            int segmentCount = turns * segmentsPerTurn;
            Vector3 previous = start;
            for (int i = 1; i <= segmentCount; i++)
            {
                float t = i / (float)segmentCount;
                float angle = t * turns * Mathf.PI * 2f;
                Vector3 radial = basisA * Mathf.Cos(angle) + basisB * Mathf.Sin(angle);
                Vector3 point = Vector3.Lerp(start, end, t) + radial * coilRadius;
                CreateRodBetween(parent, name + " Segment " + i,
                    previous, point, wireRadius, material);
                previous = point;
            }
        }

        private static void CreateFlexibleCable(Transform parent, string name,
            Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float radius, Material material)
        {
            const int segments = 12;
            Vector3 previous = p0;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float oneMinusT = 1f - t;
                Vector3 point = oneMinusT * oneMinusT * oneMinusT * p0
                    + 3f * oneMinusT * oneMinusT * t * p1
                    + 3f * oneMinusT * t * t * p2
                    + t * t * t * p3;
                CreateRodBetween(parent, name + " Segment " + i,
                    previous, point, radius, material);
                previous = point;
            }
        }

        private static void AddCableRetainer(Transform parent, string name,
            Vector3 cablePoint, Material darkMetal, Material brass)
        {
            // A narrow bridge and visible fastener imply a small bolted cable clip.
            Vector3 left = cablePoint + new Vector3(-0.026f, 0.008f, 0.012f);
            Vector3 right = cablePoint + new Vector3(0.026f, 0.008f, 0.012f);
            CreateRodBetween(parent, name + " Clip Bridge", left, right, 0.006f, darkMetal);

            // Two low-profile mounting feet make the clip read as a bolted bracket,
            // rather than a bridge floating beside the cable. Small brass heads sit
            // at the ends of the bridge and remain separate editable scene objects.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = cablePoint + new Vector3(side * 0.026f, 0.001f, 0.010f);
                CreatePart(parent, name + " Mounting Foot " + side, PrimitiveType.Cube,
                    foot, new Vector3(0.014f, 0.006f, 0.018f),
                    Quaternion.identity, darkMetal);
                CreatePart(parent, name + " Mounting Bolt " + side, PrimitiveType.Sphere,
                    foot + new Vector3(0f, 0.005f, 0f),
                    new Vector3(0.007f, 0.005f, 0.007f),
                    Quaternion.identity, brass);
            }

            CreatePart(parent, name + " Retainer Screw", PrimitiveType.Sphere,
                cablePoint + new Vector3(0f, 0.012f, 0.014f),
                new Vector3(0.012f, 0.012f, 0.008f), Quaternion.identity, brass);
        }

        private static void CreateRodBetween(Transform parent, string name, Vector3 start,
            Vector3 end, float radius, Material material)
        {
            Vector3 delta = end - start;
            var rod = CreatePart(parent, name, PrimitiveType.Cylinder,
                (start + end) * 0.5f, new Vector3(radius, delta.magnitude * 0.5f, radius),
                Quaternion.FromToRotation(Vector3.up, delta.normalized), material);
            rod.isStatic = false;
        }

        private static void AddScooterDetails(Transform root, Material chrome, Material paint,
            Material rubber, Material amber, Material darkHardware)
        {
            // Rear twin shock absorbers.
            for (int side = -1; side <= 1; side += 2)
            {
                var top = new Vector3(side * 0.31f, 0.99f, 0.50f);
                var bottom = new Vector3(side * 0.31f, 0.48f, 0.72f);
                CreateRodBetween(root, "Rear Suspension Damper " + side, bottom, top, 0.035f, chrome);
                CreateRodBetween(root, "Rear Suspension Spring Core " + side, bottom, top, 0.012f, rubber);
                CreateHelicalSpring(root, "Rear Suspension Coil Spring " + side,
                    bottom + (top - bottom) * 0.12f, top - (top - bottom) * 0.12f,
                    0.052f, 7, 8, 0.008f, darkHardware);
                CreatePart(root, "Rear Shock Upper Mount " + side, PrimitiveType.Sphere,
                    top, new Vector3(0.065f, 0.065f, 0.065f), Quaternion.identity, darkHardware);
                CreatePart(root, "Rear Shock Lower Mount " + side, PrimitiveType.Sphere,
                    bottom, new Vector3(0.055f, 0.055f, 0.055f), Quaternion.identity, darkHardware);
            }

            // Front fork gaiters and restrained chrome body rails.
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root, "Front Fork Gaiter " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.075f, 0.78f, -0.82f), new Vector3(0.07f, 0.13f, 0.07f),
                    Quaternion.identity, rubber);
                CreateRodBetween(root, "Side Chrome Rail " + side,
                    new Vector3(side * 0.255f, 0.73f, -0.35f),
                    new Vector3(side * 0.255f, 0.77f, 0.45f), 0.018f, chrome);
            }

            // Amber front indicators and a compact rear tail lamp.
            CreatePart(root, "Left Front Indicator", PrimitiveType.Sphere,
                new Vector3(-0.28f, 1.34f, -0.66f), new Vector3(0.07f, 0.055f, 0.065f),
                Quaternion.identity, amber);
            CreatePart(root, "Right Front Indicator", PrimitiveType.Sphere,
                new Vector3(0.28f, 1.34f, -0.66f), new Vector3(0.07f, 0.055f, 0.065f),
                Quaternion.identity, amber);
            CreatePart(root, "Rear Tail Lamp", PrimitiveType.Sphere,
                new Vector3(0f, 1.12f, 1.12f), new Vector3(0.11f, 0.07f, 0.055f),
                Quaternion.identity, amber);
        }


        private static void AddScooterFineDetails(Transform root, Material chrome,
            Material paint, Material rubber, Material darkMetal, Material leather)
        {
            // Pressed-panel seam accents follow the front shield's outer edges.
            for (int side = -1; side <= 1; side += 2)
            {
                CreateRodBetween(root, "Front Shield Edge Bead " + side,
                    new Vector3(side * 0.19f, 0.76f, -0.625f),
                    new Vector3(side * 0.225f, 1.32f, -0.625f), 0.008f, chrome);
                CreateRodBetween(root, "Rear Cowl Panel Seam " + side,
                    new Vector3(side * 0.37f, 0.88f, 0.34f),
                    new Vector3(side * 0.37f, 0.88f, 0.91f), 0.006f, darkMetal);
            }

            // Small fasteners around the shield, cowl and mudguard.
            Vector3[] boltPositions =
            {
                new Vector3(-0.17f, 0.83f, -0.635f), new Vector3(0.17f, 0.83f, -0.635f),
                new Vector3(-0.18f, 1.28f, -0.635f), new Vector3(0.18f, 1.28f, -0.635f),
                new Vector3(-0.39f, 0.72f, 0.50f), new Vector3(0.39f, 0.72f, 0.50f),
                new Vector3(-0.38f, 0.96f, 0.80f), new Vector3(0.38f, 0.96f, 0.80f)
            };
            for (int i = 0; i < boltPositions.Length; i++)
            {
                CreatePart(root, "Body Panel Hex Fastener " + i, PrimitiveType.Cylinder,
                    boltPositions[i], new Vector3(0.018f, 0.008f, 0.018f),
                    Quaternion.Euler(90f, 0f, 0f), chrome);
            }

            // Rubberised footboard strips and heel plates.
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root, "Footboard Rubber Grip " + side, PrimitiveType.Cube,
                    new Vector3(side * 0.145f, 0.805f, -0.05f),
                    new Vector3(0.105f, 0.018f, 0.43f), Quaternion.identity, rubber);
                CreatePart(root, "Footrest Heel Plate " + side, PrimitiveType.Cube,
                    new Vector3(side * 0.265f, 0.72f, 0.20f),
                    new Vector3(0.12f, 0.045f, 0.22f), Quaternion.identity, chrome);
            }

            // Side-mounted exhaust silencer with a dark outlet and chrome end cap.
            CreateRodBetween(root, "Exhaust Silencer", new Vector3(0.31f, 0.36f, 0.34f),
                new Vector3(0.31f, 0.36f, 1.04f), 0.075f, darkMetal);
            CreateRodBetween(root, "Exhaust Chrome Heat Shield", new Vector3(0.385f, 0.39f, 0.48f),
                new Vector3(0.385f, 0.39f, 0.88f), 0.048f, chrome);
            CreatePart(root, "Exhaust Outlet", PrimitiveType.Cylinder,
                new Vector3(0.31f, 0.36f, 1.055f), new Vector3(0.052f, 0.052f, 0.035f),
                Quaternion.Euler(90f, 0f, 0f), darkMetal);
            CreateRodBetween(root, "Exhaust Header Pipe", new Vector3(0.27f, 0.55f, 0.20f),
                new Vector3(0.31f, 0.36f, 0.48f), 0.035f, chrome);

            // Handlebar grips, control pods and brake levers.
            for (int side = -1; side <= 1; side += 2)
            {
                CreateRodBetween(root, "Handlebar Rubber Grip " + side,
                    new Vector3(side * 0.25f, 1.88f, -0.52f),
                    new Vector3(side * 0.46f, 1.88f, -0.52f), 0.045f, rubber);
                CreatePart(root, "Handlebar Control Pod " + side, PrimitiveType.Cube,
                    new Vector3(side * 0.22f, 1.91f, -0.52f),
                    new Vector3(0.075f, 0.07f, 0.11f), Quaternion.identity, darkMetal);
                CreateRodBetween(root, "Brake Lever " + side,
                    new Vector3(side * 0.18f, 1.91f, -0.55f),
                    new Vector3(side * 0.34f, 1.82f, -0.62f), 0.012f, chrome);
            }

            // Seat piping and rear grab rail.
            CreateRodBetween(root, "Saddle Side Piping Left",
                new Vector3(-0.24f, 1.17f, 0.05f), new Vector3(-0.24f, 1.17f, 0.78f),
                0.009f, leather);
            CreateRodBetween(root, "Saddle Side Piping Right",
                new Vector3(0.24f, 1.17f, 0.05f), new Vector3(0.24f, 1.17f, 0.78f),
                0.009f, leather);
            CreateRodBetween(root, "Rear Grab Rail Left",
                new Vector3(-0.29f, 1.13f, 0.62f), new Vector3(-0.29f, 1.20f, 1.02f),
                0.018f, chrome);
            CreateRodBetween(root, "Rear Grab Rail Right",
                new Vector3(0.29f, 1.13f, 0.62f), new Vector3(0.29f, 1.20f, 1.02f),
                0.018f, chrome);
            CreateRodBetween(root, "Rear Grab Rail Crossbar",
                new Vector3(-0.29f, 1.20f, 1.02f), new Vector3(0.29f, 1.20f, 1.02f),
                0.018f, chrome);
        }

        private static void AddScooterSilhouettePass(Transform root, Material chrome,
            Material darkMetal, Material rubber)
        {
            // A restrained lower body beltline makes the leg shield and rear cowl
            // read as connected pressed-metal panels instead of separate primitives.
            CreateRodBetween(root, "Lower Body Chrome Beltline Left",
                new Vector3(-0.245f, 0.69f, -0.39f), new Vector3(-0.43f, 0.70f, 0.40f),
                0.012f, chrome);
            CreateRodBetween(root, "Lower Body Chrome Beltline Right",
                new Vector3(0.245f, 0.69f, -0.39f), new Vector3(0.43f, 0.70f, 0.40f),
                0.012f, chrome);

            // Subtle side access-panel seam and cooling slots on the rear cowl.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.455f;
                CreateRodBetween(root, "Rear Cowl Access Panel Seam " + side,
                    new Vector3(x, 0.73f, 0.48f), new Vector3(x, 0.73f, 0.84f),
                    0.006f, darkMetal);
                for (int slot = 0; slot < 3; slot++)
                {
                    float z = 0.55f + slot * 0.095f;
                    CreateRodBetween(root, "Rear Cowl Cooling Slot " + side + " " + slot,
                        new Vector3(x + side * 0.004f, 0.86f, z),
                        new Vector3(x + side * 0.004f, 0.88f, z + 0.045f),
                        0.008f, darkMetal);
                }
            }

            // Raised rubber edge strips give the footboard a defined silhouette.
            CreateRodBetween(root, "Footboard Edge Bead Left",
                new Vector3(-0.255f, 0.83f, -0.48f), new Vector3(-0.255f, 0.83f, 0.36f),
                0.009f, rubber);
            CreateRodBetween(root, "Footboard Edge Bead Right",
                new Vector3(0.255f, 0.83f, -0.48f), new Vector3(0.255f, 0.83f, 0.36f),
                0.009f, rubber);
        }

        private static void AddMechanicalFinishing(Transform root, Material chrome,
            Material rubber, Material darkMetal)
        {
            var cable = MakeMaterial("Scooter - Control Cable", new Color(0.045f, 0.052f, 0.058f), 0.18f, 0.42f);
            var brass = MakeMaterial("Scooter - Mechanical Brass", new Color(0.55f, 0.36f, 0.14f), 0.72f, 0.58f);

            // Swept cable runs use multiple short segments so the routing reads as flexible,
            // rather than as a set of rigid rods meeting at visible corners.
            CreateFlexibleCable(root, "Front Brake Cable",
                new Vector3(-0.31f, 1.91f, -0.56f),
                new Vector3(-0.24f, 1.70f, -0.61f),
                new Vector3(-0.18f, 1.28f, -0.68f),
                new Vector3(-0.08f, 0.90f, -0.83f), 0.009f, cable);
            CreateFlexibleCable(root, "Throttle Cable",
                new Vector3(0.31f, 1.91f, -0.55f),
                new Vector3(0.29f, 1.72f, -0.59f),
                new Vector3(0.23f, 1.34f, -0.65f),
                new Vector3(0.13f, 1.05f, -0.68f), 0.007f, cable);

            // Small retainers keep the visible cable runs visually tied to the steering stem.
            AddCableRetainer(root, "Brake Cable Guide Upper", new Vector3(-0.235f, 1.67f, -0.615f), darkMetal, brass);
            AddCableRetainer(root, "Brake Cable Guide Lower", new Vector3(-0.145f, 1.16f, -0.725f), darkMetal, brass);
            AddCableRetainer(root, "Throttle Cable Guide Upper", new Vector3(0.275f, 1.62f, -0.605f), darkMetal, brass);
            AddCableRetainer(root, "Throttle Cable Guide Lower", new Vector3(0.205f, 1.22f, -0.665f), darkMetal, brass);

            // Fuel cap and its shallow retaining ring on the rear body shoulder.
            // Side-mounted filler is kept visible beside the raised saddle.
            CreatePart(root, "Fuel Filler Brass Ring", PrimitiveType.Cylinder,
                new Vector3(0.474f, 0.995f, 0.83f), new Vector3(0.085f, 0.012f, 0.085f),
                Quaternion.Euler(0f, 0f, 90f), brass);
            CreatePart(root, "Fuel Filler Cap", PrimitiveType.Cylinder,
                new Vector3(0.490f, 0.995f, 0.83f), new Vector3(0.061f, 0.012f, 0.061f),
                Quaternion.Euler(0f, 0f, 90f), darkMetal);
            CreatePart(root, "Fuel Cap Centre Fastener", PrimitiveType.Cylinder,
                new Vector3(0.506f, 0.995f, 0.83f), new Vector3(0.014f, 0.008f, 0.014f),
                Quaternion.Euler(0f, 0f, 90f), chrome);

            // Side-operated kick-start lever with a rubber toe pad.
            CreateRodBetween(root, "Kick Start Pivot",
                new Vector3(0.43f, 0.53f, 0.66f), new Vector3(0.49f, 0.48f, 0.70f),
                0.035f, brass);
            CreateRodBetween(root, "Kick Start Lever Arm",
                new Vector3(0.49f, 0.48f, 0.70f), new Vector3(0.49f, 0.30f, 0.88f),
                0.018f, chrome);
            CreateRodBetween(root, "Kick Start Rubber Toe Pad",
                new Vector3(0.49f, 0.30f, 0.88f), new Vector3(0.49f, 0.30f, 1.02f),
                0.027f, rubber);

            // Rear brake pedal and its compact linkage.
            CreateRodBetween(root, "Rear Brake Pedal Linkage",
                new Vector3(-0.25f, 0.55f, 0.25f), new Vector3(-0.39f, 0.43f, 0.18f),
                0.014f, darkMetal);
            CreateRodBetween(root, "Rear Brake Pedal Rubber",
                new Vector3(-0.39f, 0.43f, 0.18f), new Vector3(-0.49f, 0.43f, 0.18f),
                0.025f, rubber);

            // Valve stems and small caps make the wheel assemblies feel serviceable.
            for (int side = -1; side <= 1; side += 2)
            {
                CreateRodBetween(root, "Front Tyre Valve Stem " + side,
                    new Vector3(side * 0.105f, 0.41f, -0.83f),
                    new Vector3(side * 0.145f, 0.45f, -0.83f), 0.008f, brass);
                CreateRodBetween(root, "Rear Tyre Valve Stem " + side,
                    new Vector3(side * 0.105f, 0.41f, 0.72f),
                    new Vector3(side * 0.145f, 0.45f, 0.72f), 0.008f, brass);
            }
        }


        private static void AddEngineAndChassisFinishing(Transform root, Material chrome,
            Material darkMetal, Material rubber)
        {
            // Secondary inspection plate on the visible engine-casing face.
            // The existing casing centre is x=0.269; these shallow fittings sit just proud.
            CreatePart(root, "Engine Secondary Inspection Plate", PrimitiveType.Cylinder,
                new Vector3(0.286f, 0.425f, 0.72f), new Vector3(0.068f, 0.012f, 0.068f),
                Quaternion.Euler(0f, 0f, 90f), chrome);
            CreatePart(root, "Engine Inspection Plate Centre", PrimitiveType.Cylinder,
                new Vector3(0.299f, 0.425f, 0.72f), new Vector3(0.026f, 0.008f, 0.026f),
                Quaternion.Euler(0f, 0f, 90f), darkMetal);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                CreatePart(root, "Engine Inspection Plate Screw " + i, PrimitiveType.Sphere,
                    new Vector3(0.301f, 0.425f + Mathf.Cos(angle) * 0.052f,
                        0.72f + Mathf.Sin(angle) * 0.052f),
                    new Vector3(0.007f, 0.007f, 0.007f), Quaternion.identity, chrome);
            }

            // Reinforce the two existing silencer clamp positions with backing saddles
            // and paired fastener heads; all parts remain individually editable.
            for (int clamp = 0; clamp < 2; clamp++)
            {
                float z = clamp == 0 ? 0.63f : 0.91f;
                CreatePart(root, "Exhaust Clamp Backing Saddle " + clamp, PrimitiveType.Cube,
                    new Vector3(0.333f, 0.36f, z), new Vector3(0.018f, 0.052f, 0.105f),
                    Quaternion.identity, darkMetal);
                for (int side = -1; side <= 1; side += 2)
                {
                    CreatePart(root, "Exhaust Clamp Bolt " + clamp + " " + side,
                        PrimitiveType.Sphere,
                        new Vector3(0.353f, 0.36f + side * 0.034f, z),
                        new Vector3(0.009f, 0.009f, 0.009f),
                        Quaternion.identity, chrome);
                }
            }

            // Upper and lower shock-eye collars make the rear damper mounts legible.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 upper = new Vector3(side * 0.31f, 0.99f, 0.50f);
                Vector3 lower = new Vector3(side * 0.31f, 0.48f, 0.72f);
                CreatePart(root, "Rear Shock Upper Mount Collar " + side, PrimitiveType.Cylinder,
                    upper, new Vector3(0.047f, 0.018f, 0.047f),
                    Quaternion.Euler(90f, 0f, 0f), darkMetal);
                CreatePart(root, "Rear Shock Lower Mount Collar " + side, PrimitiveType.Cylinder,
                    lower, new Vector3(0.043f, 0.016f, 0.043f),
                    Quaternion.Euler(90f, 0f, 0f), darkMetal);
                CreatePart(root, "Rear Shock Upper Retaining Bolt " + side, PrimitiveType.Sphere,
                    upper + new Vector3(side * 0.034f, 0f, 0f),
                    new Vector3(0.012f, 0.012f, 0.012f), Quaternion.identity, chrome);
                CreatePart(root, "Rear Shock Lower Retaining Bolt " + side, PrimitiveType.Sphere,
                    lower + new Vector3(side * 0.031f, 0f, 0f),
                    new Vector3(0.011f, 0.011f, 0.011f), Quaternion.identity, chrome);
            }

            // Small hub bearing caps and perimeter nuts finish both wheel faces.
            foreach (string wheel in new[] { "Front", "Rear" })
            {
                float z = wheel == "Front" ? -0.83f : 0.72f;
                for (int side = -1; side <= 1; side += 2)
                {
                    CreatePart(root, wheel + " Hub Bearing Cap " + side, PrimitiveType.Cylinder,
                        new Vector3(side * 0.164f, 0.41f, z),
                        new Vector3(0.038f, 0.018f, 0.038f),
                        Quaternion.Euler(0f, 0f, 90f), darkMetal);
                    for (int nut = 0; nut < 5; nut++)
                    {
                        float angle = nut * Mathf.PI * 2f / 5f;
                        CreatePart(root, wheel + " Hub Retainer Nut " + side + " " + nut,
                            PrimitiveType.Sphere,
                            new Vector3(side * 0.179f,
                                0.41f + Mathf.Cos(angle) * 0.075f,
                                z + Mathf.Sin(angle) * 0.075f),
                            new Vector3(0.009f, 0.009f, 0.009f),
                            Quaternion.identity, chrome);
                    }
                }
            }
        }


        private static void AddBrakeAndFrameDetailPass(Transform root, Material chrome,
            Material darkMetal, Material rubber, Material amber)
        {
            // Compact front calipers sit beside the existing rotor discs. Their
            // placement follows the front wheel centre and stays outside the hub.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.145f;
                Vector3 caliper = new Vector3(x, 0.565f, -0.985f);
                CreatePart(root, "Front Brake Caliper Housing " + side, PrimitiveType.Cube,
                    caliper, new Vector3(0.055f, 0.115f, 0.105f),
                    Quaternion.Euler(0f, side * 8f, 0f), darkMetal);
                CreatePart(root, "Front Brake Caliper Bridge " + side, PrimitiveType.Cube,
                    caliper + new Vector3(side * 0.027f, 0f, 0.006f),
                    new Vector3(0.018f, 0.075f, 0.075f),
                    Quaternion.identity, chrome);
                CreatePart(root, "Front Brake Caliper Bleed Screw " + side, PrimitiveType.Cylinder,
                    caliper + new Vector3(side * 0.034f, 0.045f, 0.018f),
                    new Vector3(0.009f, 0.012f, 0.009f),
                    Quaternion.Euler(0f, 0f, 90f), chrome);
                CreateFlexibleCable(root, "Front Brake Caliper Hose " + side,
                    new Vector3(side * 0.18f, 0.61f, -0.94f),
                    new Vector3(side * 0.19f, 0.76f, -0.91f),
                    new Vector3(side * 0.17f, 1.02f, -0.78f),
                    new Vector3(side * 0.12f, 1.22f, -0.68f), 0.006f, rubber);
            }

            // Small frame cross-members and gusset plates clarify how the
            // footboard and rear chassis regions meet without changing the silhouette.
            CreateRodBetween(root, "Lower Frame Crossmember Front",
                new Vector3(-0.19f, 0.49f, -0.34f), new Vector3(0.19f, 0.49f, -0.34f),
                0.018f, darkMetal);
            CreateRodBetween(root, "Lower Frame Crossmember Centre",
                new Vector3(-0.19f, 0.49f, 0.18f), new Vector3(0.19f, 0.49f, 0.18f),
                0.018f, darkMetal);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root, "Frame Gusset Plate " + side, PrimitiveType.Cube,
                    new Vector3(side * 0.205f, 0.525f, 0.30f),
                    new Vector3(0.018f, 0.105f, 0.16f),
                    Quaternion.Euler(0f, side * 12f, 0f), darkMetal);
                CreatePart(root, "Frame Gusset Bolt " + side, PrimitiveType.Sphere,
                    new Vector3(side * 0.218f, 0.55f, 0.25f),
                    new Vector3(0.012f, 0.012f, 0.012f),
                    Quaternion.identity, chrome);
                CreatePart(root, "Frame Gusset Bolt Lower " + side, PrimitiveType.Sphere,
                    new Vector3(side * 0.218f, 0.50f, 0.35f),
                    new Vector3(0.012f, 0.012f, 0.012f),
                    Quaternion.identity, chrome);
            }

            // Front axle retainers and fork-end plates add a clearer load path
            // from the fork leg to the hub on both wheel faces.
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root, "Front Fork Axle End Plate " + side, PrimitiveType.Cube,
                    new Vector3(side * 0.105f, 0.41f, -0.83f),
                    new Vector3(0.035f, 0.105f, 0.09f),
                    Quaternion.identity, darkMetal);
                CreatePart(root, "Front Axle Retaining Nut " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.191f, 0.41f, -0.83f),
                    new Vector3(0.027f, 0.018f, 0.027f),
                    Quaternion.Euler(0f, 0f, 90f), chrome);
                CreatePart(root, "Front Axle Nut Lock Pin " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.208f, 0.41f, -0.83f),
                    new Vector3(0.005f, 0.022f, 0.005f),
                    Quaternion.Euler(0f, 0f, 90f), amber);
            }

            // Tail lamp receives a dark backing plate, bright rim and two mounts.
            CreatePart(root, "Rear Tail Lamp Backing Plate", PrimitiveType.Cube,
                new Vector3(0f, 1.12f, 1.155f), new Vector3(0.19f, 0.105f, 0.025f),
                Quaternion.identity, darkMetal);
            CreatePart(root, "Rear Tail Lamp Chrome Bezel", PrimitiveType.Cube,
                new Vector3(0f, 1.12f, 1.174f), new Vector3(0.155f, 0.082f, 0.018f),
                Quaternion.identity, chrome);
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root, "Rear Tail Lamp Mount Bolt " + side, PrimitiveType.Sphere,
                    new Vector3(side * 0.078f, 1.12f, 1.19f),
                    new Vector3(0.009f, 0.009f, 0.006f),
                    Quaternion.identity, chrome);
            }

            // Pass 1: add a formed red lens and shallow optical ribs to the rear lamp.
            var tailRed = MakeMaterial("Scooter - Tail Lamp Ruby Lens",
                new Color(0.62f, 0.018f, 0.025f), 0.12f, 0.78f);
            tailRed.EnableKeyword("_EMISSION");
            tailRed.SetColor("_EmissionColor", new Color(0.22f, 0.006f, 0.008f));
            CreatePart(root, "Rear Tail Lamp Ruby Lens", PrimitiveType.Cube,
                new Vector3(0f, 1.12f, 1.192f), new Vector3(0.125f, 0.058f, 0.012f),
                Quaternion.identity, tailRed);
            for (int rib = -1; rib <= 1; rib++)
            {
                CreatePart(root, "Rear Tail Lamp Lens Flute " + rib, PrimitiveType.Cube,
                    new Vector3(rib * 0.034f, 1.12f, 1.201f),
                    new Vector3(0.006f, 0.044f, 0.003f),
                    Quaternion.identity, darkMetal);
            }

            // Pass 2: rear amber indicators sit on short metal stalks outside the cowl.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 lampPoint = new Vector3(side * 0.36f, 1.045f, 1.02f);
                CreateRodBetween(root, "Rear Indicator Stalk " + side,
                    new Vector3(side * 0.245f, 1.055f, 0.91f), lampPoint, 0.012f, darkMetal);
                CreatePart(root, "Rear Indicator Mount Collar " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.27f, 1.052f, 0.94f),
                    new Vector3(0.022f, 0.012f, 0.022f),
                    Quaternion.Euler(90f, 0f, 0f), chrome);
                CreatePart(root, "Rear Indicator Lens " + side, PrimitiveType.Sphere,
                    lampPoint, new Vector3(0.065f, 0.052f, 0.055f),
                    Quaternion.identity, amber);
                CreatePart(root, "Rear Indicator Bezel " + side, PrimitiveType.Cylinder,
                    lampPoint + new Vector3(0f, 0f, 0.035f),
                    new Vector3(0.064f, 0.012f, 0.064f),
                    Quaternion.Euler(90f, 0f, 0f), darkMetal);
            }

            // Pass 3: front indicator bezels and retaining screws finish the lamp pods.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 indicator = new Vector3(side * 0.28f, 1.34f, -0.66f);
                CreatePart(root, "Front Indicator Chrome Bezel " + side, PrimitiveType.Cylinder,
                    indicator + new Vector3(0f, 0f, -0.018f),
                    new Vector3(0.078f, 0.012f, 0.072f),
                    Quaternion.Euler(90f, 0f, 0f), chrome);
                CreatePart(root, "Front Indicator Retainer " + side, PrimitiveType.Sphere,
                    indicator + new Vector3(0f, -0.047f, -0.024f),
                    new Vector3(0.008f, 0.008f, 0.006f),
                    Quaternion.identity, darkMetal);
            }

            // Pass 4: paired front mudguard stays bridge the fork to the formed fender.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 forkMount = new Vector3(side * 0.105f, 0.62f, -0.78f);
                Vector3 fenderMount = new Vector3(side * 0.205f, 0.68f, -0.61f);
                CreateRodBetween(root, "Front Mudguard Stay " + side,
                    forkMount, fenderMount, 0.009f, chrome);
                CreatePart(root, "Front Mudguard Stay Fork Bolt " + side,
                    PrimitiveType.Cylinder, forkMount,
                    new Vector3(0.016f, 0.009f, 0.016f),
                    Quaternion.Euler(90f, 0f, 0f), darkMetal);
                CreatePart(root, "Front Mudguard Stay Fender Bolt " + side,
                    PrimitiveType.Sphere, fenderMount,
                    new Vector3(0.012f, 0.012f, 0.012f),
                    Quaternion.identity, chrome);
            }

            // Pass 5: small pressed-metal cowl badge plates and perimeter fasteners.
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root, "Rear Cowl Side Badge Plate " + side, PrimitiveType.Cube,
                    new Vector3(side * 0.454f, 1.075f, 0.66f),
                    new Vector3(0.014f, 0.075f, 0.145f),
                    Quaternion.Euler(0f, side * 8f, 0f), darkMetal);
                CreatePart(root, "Rear Cowl Side Badge Inset " + side, PrimitiveType.Cube,
                    new Vector3(side * 0.464f, 1.075f, 0.66f),
                    new Vector3(0.006f, 0.045f, 0.105f),
                    Quaternion.Euler(0f, side * 8f, 0f), chrome);
                for (int end = -1; end <= 1; end += 2)
                {
                    CreatePart(root, "Rear Cowl Side Badge Screw " + side + " " + end,
                        PrimitiveType.Sphere,
                        new Vector3(side * 0.471f, 1.075f + end * 0.027f, 0.66f),
                        new Vector3(0.006f, 0.006f, 0.006f),
                        Quaternion.identity, amber);
                }
            }
        }

        private static void AddFinalSurfaceAndPanelPass(Transform root, Material chrome,
            Material darkMetal, Material rubber, Material leather)
        {
            // Pass 1: add short transverse grip ribs to the existing rubber footboard pads.
            // They sit just above the formed deck and remain independent for easy tuning.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int groove = 0; groove < 5; groove++)
                {
                    float z = -0.30f + groove * 0.105f;
                    CreateRodBetween(root, "Footboard Grip Pad Groove " + side + " " + groove,
                        new Vector3(side * 0.115f - 0.052f, 0.779f, z),
                        new Vector3(side * 0.115f + 0.052f, 0.779f, z),
                        0.0035f, darkMetal);
                }
            }

            // Pass 2: finish each tyre valve with a small protective cap and lock collar.
            foreach (string wheel in new[] { "Front", "Rear" })
            {
                float z = wheel == "Front" ? -0.83f : 0.72f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 valveTip = new Vector3(side * 0.145f, 0.45f, z);
                    CreatePart(root, wheel + " Tyre Valve Lock Collar " + side,
                        PrimitiveType.Cylinder, valveTip,
                        new Vector3(0.012f, 0.009f, 0.012f),
                        Quaternion.Euler(0f, 0f, 90f), darkMetal);
                    CreatePart(root, wheel + " Tyre Valve Dust Cap " + side,
                        PrimitiveType.Cylinder, valveTip + new Vector3(side * 0.012f, 0f, 0f),
                        new Vector3(0.009f, 0.014f, 0.009f),
                        Quaternion.Euler(0f, 0f, 90f), chrome);
                }
            }

            // Pass 3: thin rolled-edge beads follow both formed wheel mudguards.
            foreach (string wheel in new[] { "Front", "Rear" })
            {
                Vector3 centre = wheel == "Front"
                    ? new Vector3(0f, 0.41f, -0.83f)
                    : new Vector3(0f, 0.41f, 0.72f);
                float radius = wheel == "Front" ? 0.548f : 0.588f;
                float halfWidth = wheel == "Front" ? 0.272f : 0.258f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 previous = new Vector3(side * halfWidth, centre.y + radius, centre.z);
                    for (int segment = 1; segment <= 18; segment++)
                    {
                        float angle = Mathf.Lerp(-68f, 68f, segment / 18f) * Mathf.Deg2Rad;
                        Vector3 next = new Vector3(side * halfWidth,
                            centre.y + Mathf.Cos(angle) * radius,
                            centre.z + Mathf.Sin(angle) * radius);
                        CreateRodBetween(root, wheel + " Mudguard Rolled Edge " + side + " " + segment,
                            previous, next, 0.0045f, chrome);
                        previous = next;
                    }
                }
            }

            // Pass 4: small rear-cowl access-panel quarter-turn latches clarify service access.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 latch = new Vector3(side * 0.462f, 0.735f, 0.78f);
                CreatePart(root, "Rear Cowl Access Quarter Turn Latch " + side,
                    PrimitiveType.Cylinder, latch,
                    new Vector3(0.012f, 0.018f, 0.012f),
                    Quaternion.Euler(0f, 0f, 90f), chrome);
                CreatePart(root, "Rear Cowl Access Latch Slot " + side,
                    PrimitiveType.Cube, latch + new Vector3(side * 0.014f, 0f, 0f),
                    new Vector3(0.003f, 0.003f, 0.018f),
                    Quaternion.identity, darkMetal);
            }

            // Pass 5: subtle saddle side piping and short stitch marks add a finished
            // upholstery edge without changing the seat's sculpted silhouette.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 previous = new Vector3(side * 0.22f, 1.49f, 0.10f);
                for (int stitch = 1; stitch <= 12; stitch++)
                {
                    float t = stitch / 12f;
                    Vector3 next = new Vector3(side * (0.22f - 0.015f * t),
                        1.49f + 0.012f * Mathf.Sin(t * Mathf.PI),
                        Mathf.Lerp(0.10f, 0.74f, t));
                    CreateRodBetween(root, "Saddle Side Piping " + side + " " + stitch,
                        previous, next, 0.0035f, leather);
                    if (stitch % 2 == 0)
                    {
                        CreatePart(root, "Saddle Stitch " + side + " " + stitch,
                            PrimitiveType.Sphere,
                            next + new Vector3(side * 0.003f, 0.002f, 0f),
                            new Vector3(0.004f, 0.003f, 0.004f),
                            Quaternion.identity, chrome);
                    }
                    previous = next;
                }
            }
        }

        private static void AddScooterDecalsAndWear(Transform root, Material paint,
            Material chrome, Material darkMetal)
        {
            var warmIvory = MakeMaterial("Scooter - Decal Warm Ivory", new Color(0.91f, 0.82f, 0.63f), 0.12f, 0.52f);
            var mutedGold = MakeMaterial("Scooter - Decal Muted Brass", new Color(0.62f, 0.39f, 0.13f), 0.58f, 0.62f);
            var agedTeal = MakeMaterial("Scooter - Subtle Edge Wear", new Color(0.12f, 0.36f, 0.35f), 0.48f, 0.58f);

            // Small pinstripes follow the lower shield contour; they are accents, not large graphic blocks.
            for (int side = -1; side <= 1; side += 2)
            {
                CreateRodBetween(root, "Shield Ivory Pinstripe " + side,
                    new Vector3(side * 0.115f, 0.91f, -0.641f),
                    new Vector3(side * 0.145f, 1.20f, -0.641f), 0.0045f, warmIvory);
                CreateRodBetween(root, "Cowl Fine Brass Pinstripe " + side,
                    new Vector3(side * 0.445f, 0.93f, 0.48f),
                    new Vector3(side * 0.445f, 0.93f, 0.78f), 0.004f, mutedGold);
            }

            // Fictional model medallion and restrained front-panel lettering.
            CreatePart(root, "Shield Model Badge - Brass Rim", PrimitiveType.Cylinder,
                new Vector3(0f, 1.18f, -0.646f), new Vector3(0.070f, 0.008f, 0.070f),
                Quaternion.Euler(90f, 0f, 0f), mutedGold);
            CreatePart(root, "Shield Model Badge - Dark Inset", PrimitiveType.Cylinder,
                new Vector3(0f, 1.18f, -0.654f), new Vector3(0.055f, 0.008f, 0.055f),
                Quaternion.Euler(90f, 0f, 0f), darkMetal);
            CreateWorldLabel(root, "Fictional Scooter Model Decal", "AUREL",
                new Vector3(0f, 1.045f, -0.651f), new Vector3(0.24f, 0.055f, 1f),
                warmIvory, 4.2f);
            CreateWorldLabel(root, "Fictional Scooter Displacement Decal", "150  •  CLASSIC",
                new Vector3(0f, 0.985f, -0.651f), new Vector3(0.30f, 0.035f, 1f),
                mutedGold, 2.6f);

            // Tiny service and inspection labels sit on the rear cowl, away from the main silhouette.
            CreateWorldLabel(root, "Rear Cowl Service Label", "SERVICE  /  1962",
                new Vector3(0.462f, 0.78f, 0.66f), new Vector3(0.30f, 0.045f, 1f),
                warmIvory, 2.2f, Quaternion.Euler(0f, 90f, 0f));

            // Restrained edge wear: short muted highlights near exposed panel edges, not random scratches.
            CreateRodBetween(root, "Shield Lower Edge Patina Left",
                new Vector3(-0.205f, 0.70f, -0.608f), new Vector3(-0.19f, 0.76f, -0.618f),
                0.0035f, agedTeal);
            CreateRodBetween(root, "Shield Lower Edge Patina Right",
                new Vector3(0.205f, 0.70f, -0.608f), new Vector3(0.19f, 0.76f, -0.618f),
                0.0035f, agedTeal);
            CreatePart(root, "Cowl Small Paint Wear Left", PrimitiveType.Sphere,
                new Vector3(-0.452f, 0.69f, 0.57f), new Vector3(0.006f, 0.018f, 0.028f),
                Quaternion.identity, agedTeal);
            CreatePart(root, "Cowl Small Paint Wear Right", PrimitiveType.Sphere,
                new Vector3(0.452f, 0.69f, 0.57f), new Vector3(0.006f, 0.018f, 0.028f),
                Quaternion.identity, agedTeal);
        }

        private static void CreateWorldLabel(Transform parent, string objectName, string content,
            Vector3 position, Vector3 size, Material material, float fontSize)
        {
            CreateWorldLabel(parent, objectName, content, position, size, material,
                fontSize, Quaternion.Euler(0f, 180f, 0f));
        }

        private static void CreateWorldLabel(Transform parent, string objectName, string content,
            Vector3 position, Vector3 size, Material material, float fontSize, Quaternion rotation)
        {
            var labelObject = new GameObject(objectName);
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.localPosition = position;
            labelObject.transform.localRotation = rotation;
            var label = labelObject.AddComponent<TextMeshPro>();
            label.text = content;
            label.fontSize = fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = false;
            label.color = material.HasProperty("_BaseColor")
                ? material.GetColor("_BaseColor") : material.color;
            label.rectTransform.sizeDelta = new Vector2(size.x, size.y);
            label.rectTransform.localScale = new Vector3(size.z, size.z, size.z);
            label.richText = false;
            label.raycastTarget = false;
        }

        private static void CreateFormedFootboard(Transform parent, Material paint,
            Material chrome, Material darkMetal)
        {
            const int lengthSegments = 24;
            const int sectionPoints = 8;
            var vertices = new Vector3[(lengthSegments + 1) * sectionPoints + 2];
            var triangles = new int[(lengthSegments * sectionPoints + sectionPoints) * 6];
            float[] sectionX = { -0.215f, 0.215f, 0.255f, 0.255f, 0.215f, -0.215f, -0.255f, -0.255f };
            float[] sectionY = { 0.555f, 0.555f, 0.595f, 0.725f, 0.765f, 0.765f, 0.725f, 0.595f };

            for (int length = 0; length <= lengthSegments; length++)
            {
                float t = length / (float)lengthSegments;
                float z = Mathf.Lerp(-0.635f, 0.615f, t);
                float endTaper = Mathf.Lerp(0.88f, 1f, Mathf.Sin(t * Mathf.PI));
                for (int point = 0; point < sectionPoints; point++)
                {
                    float x = sectionX[point] * endTaper;
                    float y = sectionY[point];
                    if (point == 3 || point == 4 || point == 5)
                        y += 0.012f * Mathf.Sin(t * Mathf.PI);
                    vertices[length * sectionPoints + point] = new Vector3(x, y, z);
                }
            }

            int ti = 0;
            for (int length = 0; length < lengthSegments; length++)
            for (int point = 0; point < sectionPoints; point++)
            {
                int nextPoint = (point + 1) % sectionPoints;
                int a = length * sectionPoints + point;
                int b = length * sectionPoints + nextPoint;
                int cc = (length + 1) * sectionPoints + point;
                int d = (length + 1) * sectionPoints + nextPoint;
                triangles[ti++] = a; triangles[ti++] = b; triangles[ti++] = cc;
                triangles[ti++] = b; triangles[ti++] = d; triangles[ti++] = cc;
            }

            int frontCentre = (lengthSegments + 1) * sectionPoints;
            int rearCentre = frontCentre + 1;
            vertices[frontCentre] = new Vector3(0f, 0.66f, -0.635f);
            vertices[rearCentre] = new Vector3(0f, 0.66f, 0.615f);
            for (int point = 0; point < sectionPoints; point++)
            {
                int nextPoint = (point + 1) % sectionPoints;
                triangles[ti++] = frontCentre; triangles[ti++] = nextPoint; triangles[ti++] = point;
                int rear = lengthSegments * sectionPoints;
                triangles[ti++] = rearCentre; triangles[ti++] = rear + point; triangles[ti++] = rear + nextPoint;
            }

            var mesh = new Mesh { name = "Scooter_Formed_Footboard_Deck" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CreateMeshPart(parent, "Footboard - Formed Pressed Deck", mesh, paint);

            for (int side = -1; side <= 1; side += 2)
            {
                CreateRodBetween(parent, "Shield to Footboard Transition Bead " + side,
                    new Vector3(side * 0.205f, 0.705f, -0.59f),
                    new Vector3(side * 0.235f, 0.735f, -0.34f), 0.008f, chrome);
                CreateRodBetween(parent, "Footboard Front Press Seam " + side,
                    new Vector3(side * 0.18f, 0.772f, -0.57f),
                    new Vector3(side * 0.18f, 0.772f, -0.43f), 0.004f, darkMetal);
            }
        }

        private static void CreateFormedRearCowl(Transform parent, Material paint,
            Material chrome, Material darkMetal)
        {
            const int lengthSegments = 48;
            const int aroundSegments = 56;
            var vertices = new Vector3[(lengthSegments + 1) * (aroundSegments + 1) + 2];
            var triangles = new int[(lengthSegments * aroundSegments + aroundSegments) * 6];

            // Cross-sections tuck in at both ends and carry more volume through the centre.
            for (int length = 0; length <= lengthSegments; length++)
            {
                float t = length / (float)lengthSegments;
                float fullness = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.72f);
                float radiusX = Mathf.Lerp(0.285f, 0.475f, fullness);
                float radiusY = Mathf.Lerp(0.255f, 0.515f, fullness);
                float centreY = 0.765f + 0.035f * Mathf.Sin(t * Mathf.PI) - 0.018f * t;
                float z = Mathf.Lerp(0.10f, 1.22f, t);
                for (int around = 0; around <= aroundSegments; around++)
                {
                    float angle = around / (float)aroundSegments * Mathf.PI * 2f;
                    vertices[length * (aroundSegments + 1) + around] = new Vector3(
                        Mathf.Cos(angle) * radiusX, centreY + Mathf.Sin(angle) * radiusY, z);
                }
            }

            int ti = 0;
            for (int length = 0; length < lengthSegments; length++)
            for (int around = 0; around < aroundSegments; around++)
            {
                int a = length * (aroundSegments + 1) + around;
                int b = a + aroundSegments + 1;
                triangles[ti++] = a; triangles[ti++] = a + 1; triangles[ti++] = b;
                triangles[ti++] = a + 1; triangles[ti++] = b + 1; triangles[ti++] = b;
            }

            int frontCentre = (lengthSegments + 1) * (aroundSegments + 1);
            int rearCentre = frontCentre + 1;
            vertices[frontCentre] = new Vector3(0f, 0.765f, 0.10f);
            vertices[rearCentre] = new Vector3(0f, 0.747f, 1.22f);
            int frontRing = 0;
            int rearRing = lengthSegments * (aroundSegments + 1);
            for (int around = 0; around < aroundSegments; around++)
            {
                // Close both ends so the formed shell has no open cross-section.
                triangles[ti++] = frontCentre;
                triangles[ti++] = frontRing + around + 1;
                triangles[ti++] = frontRing + around;
                triangles[ti++] = rearCentre;
                triangles[ti++] = rearRing + around;
                triangles[ti++] = rearRing + around + 1;
            }
            var mesh = new Mesh { name = "Scooter_Rear_Cowl_Formed_Shell" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();

            // The first and last ring vertices occupy the same seam positions.
            // RecalculateNormals treats them as separate vertices, so average
            // their normals to avoid a visible lighting discontinuity down the shell.
            Vector3[] shellNormals = mesh.normals;
            for (int length = 0; length <= lengthSegments; length++)
            {
                int first = length * (aroundSegments + 1);
                int last = first + aroundSegments;
                Vector3 seamNormal = (shellNormals[first] + shellNormals[last]).normalized;
                shellNormals[first] = seamNormal;
                shellNormals[last] = seamNormal;
            }
            mesh.normals = shellNormals;
            mesh.RecalculateBounds();
            CreateMeshPart(parent, "Rear Engine Cowl - Formed Shell", mesh, paint);

            // Shoulder beads and lower returns are sampled from the same cross-section profile.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 previous = GetRearCowlSurfacePoint(0f, side, 0.34f);
                for (int step = 1; step <= 18; step++)
                {
                    float t = step / 18f;
                    Vector3 next = GetRearCowlSurfacePoint(t, side, 0.34f);
                    CreateRodBetween(parent, "Rear Cowl Upper Shoulder Bead " + side + " " + step,
                        previous, next, 0.0065f, chrome);
                    previous = next;
                }
                previous = GetRearCowlSurfacePoint(0.12f, side, -0.56f);
                for (int step = 1; step <= 13; step++)
                {
                    float t = 0.12f + step / 13f * 0.76f;
                    Vector3 next = GetRearCowlSurfacePoint(t, side, -0.56f);
                    CreateRodBetween(parent, "Rear Cowl Lower Return " + side + " " + step,
                        previous, next, 0.0045f, darkMetal);
                    previous = next;
                }
            }

            CreateRodBetween(parent, "Rear Cowl Tail Closing Seam",
                new Vector3(-0.19f, 0.937f, 1.205f), new Vector3(0.19f, 0.937f, 1.205f),
                0.005f, darkMetal);
            for (int side = -1; side <= 1; side += 2)
                CreatePart(parent, "Rear Cowl Tail Fastener " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.155f, 0.965f, 1.212f), new Vector3(0.018f, 0.006f, 0.018f),
                    Quaternion.Euler(90f, 0f, 0f), chrome);
        }

        private static Vector3 GetRearCowlSurfacePoint(float t, int side, float angle)
        {
            t = Mathf.Clamp01(t);
            float fullness = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.72f);
            float radiusX = Mathf.Lerp(0.285f, 0.475f, fullness);
            float radiusY = Mathf.Lerp(0.255f, 0.515f, fullness);
            float centreY = 0.765f + 0.035f * Mathf.Sin(t * Mathf.PI) - 0.018f * t;
            return new Vector3(side * Mathf.Cos(angle) * radiusX,
                centreY + Mathf.Sin(angle) * radiusY, Mathf.Lerp(0.10f, 1.22f, t));
        }
        private static void CreateEllipsoidPart(Transform parent, string name, Vector3 position,
            Vector3 scale, Material material)
        {
            const int longitudeSegments = 32;
            const int latitudeSegments = 24;
            var vertices = new Vector3[(longitudeSegments + 1) * (latitudeSegments + 1)];
            var triangles = new int[longitudeSegments * latitudeSegments * 6];

            for (int lat = 0; lat <= latitudeSegments; lat++)
            {
                float phi = Mathf.PI * lat / latitudeSegments;
                for (int lon = 0; lon <= longitudeSegments; lon++)
                {
                    float theta = Mathf.PI * 2f * lon / longitudeSegments;
                    float x = Mathf.Sin(phi) * Mathf.Cos(theta) * scale.x;
                    float y = Mathf.Cos(phi) * scale.y;
                    float z = Mathf.Sin(phi) * Mathf.Sin(theta) * scale.z;
                    vertices[lat * (longitudeSegments + 1) + lon] = new Vector3(x, y, z);
                }
            }

            int ti = 0;
            for (int lat = 0; lat < latitudeSegments; lat++)
            for (int lon = 0; lon < longitudeSegments; lon++)
            {
                int a = lat * (longitudeSegments + 1) + lon;
                int b = a + longitudeSegments + 1;
                triangles[ti++] = a; triangles[ti++] = b; triangles[ti++] = a + 1;
                triangles[ti++] = a + 1; triangles[ti++] = b; triangles[ti++] = b + 1;
            }

            var mesh = new Mesh { name = name.Replace(" ", "_") };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();

            // Longitude zero and 2π are coincident but stored separately.
            // Share their averaged normals to keep the mirror and saddle
            // ellipsoids free of a narrow specular seam.
            Vector3[] ellipsoidNormals = mesh.normals;
            for (int lat = 0; lat <= latitudeSegments; lat++)
            {
                int first = lat * (longitudeSegments + 1);
                int last = first + longitudeSegments;
                Vector3 seamNormal = (ellipsoidNormals[first] + ellipsoidNormals[last]).normalized;
                ellipsoidNormals[first] = seamNormal;
                ellipsoidNormals[last] = seamNormal;
            }
            mesh.normals = ellipsoidNormals;
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var filter = go.AddComponent<MeshFilter>();
            EnsureFolder("Assets/_Game/Art", "Meshes");
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                "Assets/_Game/Art/Meshes/" + mesh.name + ".asset");
            AssetDatabase.CreateAsset(mesh, assetPath);
            filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void CreateCurvedFrontShield(Transform parent, Material material)
        {
            const int widthSegments = 32;
            const int heightSegments = 36;
            const float halfWidth = 0.235f;
            const float height = 0.76f;
            var vertices = new Vector3[(widthSegments + 1) * (heightSegments + 1)];
            var triangles = new int[widthSegments * heightSegments * 6];

            for (int y = 0; y <= heightSegments; y++)
            {
                float v = y / (float)heightSegments;
                for (int x = 0; x <= widthSegments; x++)
                {
                    float u = x / (float)widthSegments;
                    float across = (u * 2f) - 1f;
                    float widthTaper = Mathf.Lerp(0.78f, 1f, v);
                    float px = across * halfWidth * widthTaper;
                    float py = 0.64f + v * height;
                    // A gently crowned pressed-metal panel, fuller at the centre.
                    float pz = -0.56f - (1f - across * across) * 0.075f
                        + Mathf.Sin(v * Mathf.PI) * 0.018f;
                    vertices[y * (widthSegments + 1) + x] = new Vector3(px, py, pz);
                }
            }

            int ti = 0;
            for (int y = 0; y < heightSegments; y++)
            for (int x = 0; x < widthSegments; x++)
            {
                int a = y * (widthSegments + 1) + x;
                int b = a + widthSegments + 1;
                triangles[ti++] = a; triangles[ti++] = b; triangles[ti++] = a + 1;
                triangles[ti++] = a + 1; triangles[ti++] = b; triangles[ti++] = b + 1;
            }

            var mesh = new Mesh { name = "Scooter_Front_Shield_Curved" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CreateMeshPart(parent, "Front Leg Shield - Curved Pressed Panel", mesh, material);
        }

        private static void AddFrontShieldEdgeFinishing(Transform root, Material chrome,
            Material darkMetal)
        {
            // Narrow edge beads visually communicate a formed panel with a finished return.
            CreateRodBetween(root, "Front Shield Left Rolled Edge",
                new Vector3(-0.183f, 0.64f, -0.56f),
                new Vector3(-0.235f, 1.40f, -0.56f), 0.010f, chrome);
            CreateRodBetween(root, "Front Shield Right Rolled Edge",
                new Vector3(0.183f, 0.64f, -0.56f),
                new Vector3(0.235f, 1.40f, -0.56f), 0.010f, chrome);

            // Small recessed-looking centre channel and lower mounting details.
            CreateRodBetween(root, "Front Shield Centre Press Line",
                new Vector3(0f, 0.78f, -0.635f),
                new Vector3(0f, 1.28f, -0.635f), 0.006f, darkMetal);

            // Two shallow transverse press ribs follow the shield crown. Each rib
            // is segmented and its depth is sampled from the same curved panel
            // profile, avoiding a straight trim bar floating across the surface.
            float[] ribHeights = { 0.91f, 1.12f };
            for (int rib = 0; rib < ribHeights.Length; rib++)
            {
                float v = (ribHeights[rib] - 0.64f) / 0.76f;
                for (int segment = 0; segment < 4; segment++)
                {
                    float x0 = Mathf.Lerp(-0.145f, 0.145f, segment / 4f);
                    float x1 = Mathf.Lerp(-0.145f, 0.145f, (segment + 1) / 4f);
                    float across0 = x0 / 0.235f;
                    float across1 = x1 / 0.235f;
                    float z0 = -0.56f - (1f - across0 * across0) * 0.075f
                        + Mathf.Sin(v * Mathf.PI) * 0.018f - 0.004f;
                    float z1 = -0.56f - (1f - across1 * across1) * 0.075f
                        + Mathf.Sin(v * Mathf.PI) * 0.018f - 0.004f;
                    CreateRodBetween(root, "Front Shield Press Rib " + rib + " Segment " + segment,
                        new Vector3(x0, ribHeights[rib], z0),
                        new Vector3(x1, ribHeights[rib], z1), 0.0045f, darkMetal);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                CreatePart(root, "Front Shield Lower Mount " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.145f, 0.70f, -0.615f),
                    new Vector3(0.025f, 0.009f, 0.025f), Quaternion.Euler(90f, 0f, 0f), chrome);
            }
        }

        private static void AddRearAssemblyIntegration(Transform root, Material paint,
            Material chrome, Material darkMetal)
        {
            // A formed rear mudguard follows the tyre crown and leaves a deliberate
            // clearance gap; it is separate from the broad side cowl above it.
            CreateWheelFender(root, "Rear Wheel Housing - Formed Mudguard",
                new Vector3(0f, 0.41f, 0.72f), 0.58f, RearFenderInnerRadius,
                RearFenderHalfWidth, paint);

            // Layered side casing sits outboard of the rear hub and gives the engine
            // area a readable mechanical boundary without covering the outer tyre.
            CreatePart(root, "Rear Engine Casing - Main Casting", PrimitiveType.Cylinder,
                new Vector3(0.185f, 0.425f, 0.72f), new Vector3(0.315f, 0.105f, 0.325f),
                Quaternion.Euler(0f, 0f, 90f), darkMetal);
            CreatePart(root, "Rear Engine Casing - Painted Cover", PrimitiveType.Cylinder,
                new Vector3(0.246f, 0.425f, 0.72f), new Vector3(0.275f, 0.038f, 0.285f),
                Quaternion.Euler(0f, 0f, 90f), paint);

            // Two narrow stays support the rear mudguard from the body-side mounts.
            // Their attachment points sit outside the tyre envelope and remain visible
            // without crossing the spokes or the shock springs.
            for (int side = -1; side <= 1; side += 2)
            {
                CreateRodBetween(root, "Rear Mudguard Stay " + side,
                    new Vector3(side * 0.235f, 0.70f, 0.40f),
                    new Vector3(side * 0.245f, 0.88f, 0.58f), 0.010f, chrome);
                CreatePart(root, "Rear Mudguard Stay Mount " + side, PrimitiveType.Cylinder,
                    new Vector3(side * 0.245f, 0.88f, 0.58f),
                    new Vector3(0.018f, 0.008f, 0.018f),
                    Quaternion.Euler(90f, 0f, 0f), darkMetal);
            }

            // A compact lower transition strap ties the engine casing into the
            // rear frame line and gives the underside a more continuous silhouette.
            CreateRodBetween(root, "Engine Casing Lower Frame Transition",
                new Vector3(0.245f, 0.31f, 0.47f),
                new Vector3(0.245f, 0.31f, 0.92f), 0.018f, darkMetal);
            CreateRodBetween(root, "Engine Casing Front Mount",
                new Vector3(0.245f, 0.47f, 0.43f),
                new Vector3(0.30f, 0.53f, 0.53f), 0.016f, chrome);

            // A raised perimeter lip, central inspection boss and evenly spaced
            // fasteners make the cover read as a serviceable cast assembly.
            const int rimSegments = 28;
            Vector3 previous = new Vector3(0.269f, 0.425f + 0.139f, 0.72f);
            for (int i = 1; i <= rimSegments; i++)
            {
                float angle = i / (float)rimSegments * Mathf.PI * 2f;
                Vector3 next = new Vector3(0.269f,
                    0.425f + Mathf.Cos(angle) * 0.139f,
                    0.72f + Mathf.Sin(angle) * 0.139f);
                CreateRodBetween(root, "Engine Casing Cover Rim " + i,
                    previous, next, 0.006f, chrome);
                previous = next;
            }

            CreatePart(root, "Engine Casing Inspection Boss", PrimitiveType.Cylinder,
                new Vector3(0.271f, 0.425f, 0.72f), new Vector3(0.095f, 0.025f, 0.095f),
                Quaternion.Euler(0f, 0f, 90f), darkMetal);
            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                CreatePart(root, "Engine Casing Cover Bolt " + i, PrimitiveType.Cylinder,
                    new Vector3(0.273f, 0.425f + Mathf.Cos(angle) * 0.119f,
                        0.72f + Mathf.Sin(angle) * 0.119f),
                    new Vector3(0.018f, 0.009f, 0.018f),
                    Quaternion.Euler(0f, 0f, 90f), chrome);
            }

            // Short cooling ribs and exhaust clamps visually connect the casing
            // to the existing silencer/header instead of leaving it as a loose prop.
            for (int rib = 0; rib < 4; rib++)
            {
                float y = 0.345f + rib * 0.045f;
                CreateRodBetween(root, "Engine Casing Cooling Rib " + rib,
                    new Vector3(0.276f, y, 0.585f),
                    new Vector3(0.276f, y, 0.855f), 0.005f, darkMetal);
            }
            CreateRodBetween(root, "Exhaust Casing Support Bracket",
                new Vector3(0.30f, 0.43f, 0.49f),
                new Vector3(0.34f, 0.37f, 0.61f), 0.014f, darkMetal);
            for (int clamp = 0; clamp < 2; clamp++)
            {
                float z = clamp == 0 ? 0.63f : 0.91f;
                CreatePart(root, "Exhaust Silencer Mounting Clamp " + clamp,
                    PrimitiveType.Cylinder, new Vector3(0.31f, 0.36f, z),
                    new Vector3(0.086f, 0.018f, 0.086f),
                    Quaternion.Euler(90f, 0f, 0f), chrome);
            }
        }

        private static void CreateWheelFender(Transform parent, string name, Vector3 centre,
            float outerRadius, float innerRadius, float halfWidth, Material material)
        {
            const int arcSegments = 64;
            const int widthSegments = 8;
            if (outerRadius <= innerRadius || innerRadius <= 0f) return;

            int layerVertexCount = (arcSegments + 1) * (widthSegments + 1);
            var vertices = new Vector3[layerVertexCount * 2];
            var triangles = new int[
                (arcSegments * widthSegments * 12) +
                (arcSegments * 12) + (widthSegments * 12)];

            for (int layer = 0; layer < 2; layer++)
            {
                float radius = layer == 0 ? outerRadius : innerRadius;
                int offset = layer * layerVertexCount;
                for (int a = 0; a <= arcSegments; a++)
                {
                    float angle = Mathf.Lerp(-72f, 72f, a / (float)arcSegments) * Mathf.Deg2Rad;
                    for (int w = 0; w <= widthSegments; w++)
                    {
                        float across = Mathf.Lerp(-halfWidth, halfWidth, w / (float)widthSegments);
                        vertices[offset + a * (widthSegments + 1) + w] = new Vector3(
                            across, centre.y + Mathf.Cos(angle) * radius,
                            centre.z + Mathf.Sin(angle) * radius);
                    }
                }
            }

            int ti = 0;
            for (int a = 0; a < arcSegments; a++)
            for (int w = 0; w < widthSegments; w++)
            {
                int p = a * (widthSegments + 1) + w;
                int q = p + widthSegments + 1;
                int innerP = layerVertexCount + p;
                int innerQ = layerVertexCount + q;

                // Outer skin uses the established outward winding; inner skin reverses it.
                triangles[ti++] = p; triangles[ti++] = q; triangles[ti++] = p + 1;
                triangles[ti++] = p + 1; triangles[ti++] = q; triangles[ti++] = q + 1;
                triangles[ti++] = innerP; triangles[ti++] = innerP + 1; triangles[ti++] = innerQ;
                triangles[ti++] = innerP + 1; triangles[ti++] = innerQ + 1; triangles[ti++] = innerQ;

                // Close both lateral edges so the mudguard has a real formed return.
                if (w == 0)
                {
                    triangles[ti++] = p; triangles[ti++] = innerP; triangles[ti++] = q;
                    triangles[ti++] = q; triangles[ti++] = innerP; triangles[ti++] = innerQ;
                }
                if (w == widthSegments - 1)
                {
                    triangles[ti++] = p + 1; triangles[ti++] = q + 1; triangles[ti++] = innerP + 1;
                    triangles[ti++] = q + 1; triangles[ti++] = innerQ + 1; triangles[ti++] = innerP + 1;
                }
            }

            // Close the two open ends of the curved strip.
            for (int w = 0; w < widthSegments; w++)
            {
                int front = w;
                int rear = arcSegments * (widthSegments + 1) + w;
                triangles[ti++] = front; triangles[ti++] = front + 1;
                triangles[ti++] = layerVertexCount + front;
                triangles[ti++] = front + 1; triangles[ti++] = layerVertexCount + front + 1;
                triangles[ti++] = layerVertexCount + front;

                triangles[ti++] = rear; triangles[ti++] = layerVertexCount + rear;
                triangles[ti++] = rear + 1;
                triangles[ti++] = rear + 1; triangles[ti++] = layerVertexCount + rear;
                triangles[ti++] = layerVertexCount + rear + 1;
            }

            var mesh = new Mesh { name = name.Replace(" ", "_") };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CreateMeshPart(parent, name, mesh, material);
        }

        private static void ConfigureScooterRestorationBindings()
        {
            string[] surfaceNames =
            {
                "Front Tyre - Rounded Tread",
                "Rear Tyre - Rounded Tread",
                "Front Mudguard - Curved Mesh",
                "Rear Wheel Housing - Formed Mudguard",
                "Front Leg Shield - Curved Pressed Panel",
                "Footboard - Formed Pressed Deck",
                "Rear Engine Cowl - Formed Shell"
            };

            Material brushMaterial = CreateMaskBrushMaterial();
            if (brushMaterial == null) return;

            for (int i = 0; i < surfaceNames.Length; i++)
            {
                GameObject surface = GameObject.Find(surfaceNames[i]);
                if (surface == null)
                {
                    Debug.LogError("[Diorama Restorer] Cannot bind restoration workflow; missing surface: "
                        + surfaceNames[i] + ".");
                    continue;
                }

                var renderer = surface.GetComponent<Renderer>();
                if (renderer == null)
                {
                    Debug.LogError("[Diorama Restorer] Cannot bind restoration workflow; missing renderer on "
                        + surfaceNames[i] + ".");
                    continue;
                }

                Material restorationMaterial = CreateRestorationMaterial(renderer, surfaceNames[i]);
                if (restorationMaterial == null) continue;
                renderer.sharedMaterial = restorationMaterial;

                var bootstrap = surface.GetComponent<DioramaRestorer.Diorama.StarterWorkshopPartBootstrap>();
                if (bootstrap == null)
                    bootstrap = surface.AddComponent<DioramaRestorer.Diorama.StarterWorkshopPartBootstrap>();

                bootstrap.Configure(
                    brushMaterial,
                    "scooter_" + i.ToString("00"),
                    surfaceNames[i],
                    new[] { "dust", "rust", "polish", "paint" },
                    0.85f, 0.70f, 0.05f, 0.20f,
                    0.90f);
                EditorUtility.SetDirty(bootstrap);
                EditorUtility.SetDirty(renderer);
            }
        }

        private static Material CreateMaskBrushMaterial()
        {
            const string shaderName = "Hidden/DioramaRestorer/MaskBrushBlit";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[Diorama Restorer] Mask brush shader not found: " + shaderName + ".");
                return null;
            }

            const string folder = "Assets/_Game/Art/Materials";
            EnsureFolder("Assets/_Game/Art", "Materials");
            const string path = folder + "/Starter_MaskBrushBlit.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null && material.shader == shader) return material;

            material = new Material(shader) { name = "Starter Mask Brush Blit" };
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Material CreateRestorationMaterial(Renderer target, string surfaceName)
        {
            const string shaderName = "DioramaRestorer/UnifiedRestorationURP";
            Shader shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogError("[Diorama Restorer] Restoration shader not found: " + shaderName
                    + ". The surface will retain its original material.");
                return null;
            }

            Material original = target.sharedMaterial;
            string safeName = surfaceName.Replace(" ", "_").Replace("-", "_");
            string folder = "Assets/_Game/Art/Materials";
            EnsureFolder("Assets/_Game/Art", "Materials");
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Restoration_" + safeName + ".mat");
            var material = new Material(shader) { name = "Restoration " + surfaceName };

            if (original != null)
            {
                Texture baseMap = original.HasProperty("_BaseMap")
                    ? original.GetTexture("_BaseMap")
                    : original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null;
                Color baseColor = original.HasProperty("_BaseColor")
                    ? original.GetColor("_BaseColor")
                    : original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white;
                if (baseMap != null) material.SetTexture("_BaseMap", baseMap);
                material.SetColor("_BaseColor", baseColor);
                if (original.HasProperty("_BumpMap"))
                {
                    Texture normalMap = original.GetTexture("_BumpMap");
                    if (normalMap != null) material.SetTexture("_BumpMap", normalMap);
                    if (original.HasProperty("_BumpScale"))
                        material.SetFloat("_BumpScale", original.GetFloat("_BumpScale"));
                }
                if (original.HasProperty("_Metallic"))
                    material.SetFloat("_Metallic", original.GetFloat("_Metallic"));
                if (original.HasProperty("_Smoothness"))
                {
                    float smoothness = original.GetFloat("_Smoothness");
                    material.SetFloat("_MinSmoothness", Mathf.Clamp01(smoothness * 0.25f));
                    material.SetFloat("_MaxSmoothness", Mathf.Clamp01(smoothness));
                }
            }

            material.SetColor("_DustColor", new Color(0.76f, 0.72f, 0.64f, 1f));
            material.SetColor("_RustColor", new Color(0.48f, 0.22f, 0.10f, 1f));
            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void CreateMeshPart(Transform parent, string name, Mesh mesh, Material material)
        {
            string meshFolder = "Assets/_Game/Art/Meshes";
            EnsureFolder("Assets/_Game/Art", "Meshes");
            if (IsScooterInteractionSurface(name))
                mesh.RecalculateTangents();
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(meshFolder + "/" +
                mesh.name + ".asset");
            AssetDatabase.CreateAsset(mesh, assetPath);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            if (IsScooterInteractionSurface(name))
            {
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
            }
        }

        private static bool IsScooterInteractionSurface(string name)
        {
            return name == "Front Tyre - Rounded Tread"
                || name == "Rear Tyre - Rounded Tread"
                || name == "Front Mudguard - Curved Mesh"
                || name == "Rear Wheel Housing - Formed Mudguard"
                || name == "Front Leg Shield - Curved Pressed Panel"
                || name == "Footboard - Formed Pressed Deck"
                || name == "Rear Engine Cowl - Formed Shell";
        }

        private static GameObject CreatePart(Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = rotation;
            Apply(go, material);
            return go;
        }

        private static void Apply(GameObject go, Material material)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
        }

        private static Material MakeMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialFolder + "/" + name.Replace(" ", "_") + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null)
                {
                    Debug.LogError("[Diorama Restorer] Could not find a supported shader for material '"
                        + name + "'. Check the active render pipeline and shader inclusion settings.");
                    return null;
                }
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            ConfigureSurfaceResponse(material, name, metallic, smoothness);
            ApplyProceduralSurfaceMaps(material, name);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ApplyProceduralSurfaceMaps(Material material, string materialName)
        {
            bool isPaint = materialName.Contains("Enamel");
            bool isRubber = materialName.Contains("Rubber");
            bool isLeather = materialName.Contains("Leather");
            bool isWood = materialName.Contains("Wood");
            bool isConcrete = materialName.Contains("Concrete");
            bool isApplicable = isPaint || isRubber || isLeather || isWood || isConcrete;
            if (!isApplicable) return;

            EnsureFolder("Assets/_Game/Art", "Textures");
            string safeName = materialName.Replace(" ", "_");
            string basePath = "Assets/_Game/Art/Textures/" + safeName + "_Surface.png";
            string normalPath = "Assets/_Game/Art/Textures/" + safeName + "_Normal.png";

            float colourAmplitude = isRubber ? 0.075f : isLeather ? 0.055f :
                isWood ? 0.045f : isConcrete ? 0.035f : 0.018f;
            float normalStrength = isRubber ? 0.34f : isLeather ? 0.26f :
                isWood ? 0.20f : isConcrete ? 0.18f : 0.10f;
            float noiseScale = isRubber ? 0.19f : isLeather ? 0.12f :
                isWood ? 0.055f : isConcrete ? 0.085f : 0.16f;
            const int textureSize = 128;
            // Use a stable name hash so regenerated texture assets keep the same pattern.
            int seed = 17;
            for (int i = 0; i < materialName.Length; i++)
                seed = (seed * 31 + materialName[i]) % 997;

            if (!System.IO.File.Exists(basePath) || !System.IO.File.Exists(normalPath))
            {
                var albedo = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, true, false);
                var normal = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, true, true);
                albedo.wrapMode = TextureWrapMode.Repeat;
                normal.wrapMode = TextureWrapMode.Repeat;
                albedo.filterMode = FilterMode.Bilinear;
                normal.filterMode = FilterMode.Bilinear;

                for (int y = 0; y < textureSize; y++)
                for (int x = 0; x < textureSize; x++)
                {
                    float u = x / (float)textureSize;
                    float v = y / (float)textureSize;
                    float n = Mathf.PerlinNoise((u * textureSize + seed) * noiseScale,
                        (v * textureSize + seed * 0.37f) * noiseScale);
                    float modulation = 1f + (n - 0.5f) * colourAmplitude;
                    albedo.SetPixel(x, y, new Color(modulation, modulation, modulation, 1f));

                    float left = Mathf.PerlinNoise(((u - 1f / textureSize) * textureSize + seed) * noiseScale,
                        (v * textureSize + seed * 0.37f) * noiseScale);
                    float right = Mathf.PerlinNoise(((u + 1f / textureSize) * textureSize + seed) * noiseScale,
                        (v * textureSize + seed * 0.37f) * noiseScale);
                    float down = Mathf.PerlinNoise((u * textureSize + seed) * noiseScale,
                        ((v - 1f / textureSize) * textureSize + seed * 0.37f) * noiseScale);
                    float up = Mathf.PerlinNoise((u * textureSize + seed) * noiseScale,
                        ((v + 1f / textureSize) * textureSize + seed * 0.37f) * noiseScale);
                    Vector3 tangentNormal = new Vector3(
                        -(right - left) * normalStrength * 5f,
                        -(up - down) * normalStrength * 5f, 1f).normalized;
                    normal.SetPixel(x, y, new Color(
                        tangentNormal.x * 0.5f + 0.5f,
                        tangentNormal.y * 0.5f + 0.5f,
                        tangentNormal.z * 0.5f + 0.5f, 1f));
                }

                albedo.Apply(true, false);
                normal.Apply(true, false);
                System.IO.File.WriteAllBytes(basePath, albedo.EncodeToPNG());
                System.IO.File.WriteAllBytes(normalPath, normal.EncodeToPNG());
                Object.DestroyImmediate(albedo);
                Object.DestroyImmediate(normal);
                AssetDatabase.ImportAsset(basePath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(normalPath, ImportAssetOptions.ForceUpdate);
            }

            var baseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            var normalTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (baseTexture != null)
            {
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseTexture);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", baseTexture);
            }
            if (normalTexture != null)
            {
                var importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                    normalTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                }
                if (material.HasProperty("_BumpMap"))
                {
                    material.SetTexture("_BumpMap", normalTexture);
                    material.EnableKeyword("_NORMALMAP");
                    SetFloatIfPresent(material, "_BumpScale", normalStrength);
                }
            }
        }

        private static void ConfigureSurfaceResponse(Material material, string name,
            float metallic, float smoothness)
        {
            // Keep highlights physically distinct: painted enamel gets a restrained
            // clear coat, chrome stays highly reflective, and rubber remains broad/matte.
            float coatMask = 0f;
            float coatSmoothness = 0.0f;
            float finalMetallic = metallic;
            float finalSmoothness = smoothness;

            if (name.Contains("Enamel"))
            {
                coatMask = 0.38f;
                coatSmoothness = 0.94f;
                finalMetallic = 0.68f;
                finalSmoothness = 0.78f;
            }
            else if (name.Contains("Chrome"))
            {
                finalMetallic = 0.96f;
                finalSmoothness = 0.94f;
            }
            else if (name.Contains("Rubber"))
            {
                finalMetallic = 0.0f;
                finalSmoothness = 0.24f;
            }
            else if (name.Contains("Leather"))
            {
                finalMetallic = 0.0f;
                finalSmoothness = 0.38f;
            }
            else if (name.Contains("Brake Rotor") || name.Contains("Tool Metal"))
            {
                finalMetallic = Mathf.Max(finalMetallic, 0.78f);
                finalSmoothness = Mathf.Clamp(finalSmoothness, 0.48f, 0.68f);
            }

            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", finalMetallic);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", finalSmoothness);

            // URP versions expose clear-coat properties with these names. Keep the
            // legacy aliases too, so the generator remains tolerant of shader variants.
            SetFloatIfPresent(material, "_ClearCoatMask", coatMask);
            SetFloatIfPresent(material, "_ClearCoatSmoothness", coatSmoothness);
            SetFloatIfPresent(material, "_CoatMask", coatMask);
            SetFloatIfPresent(material, "_CoatSmoothness", coatSmoothness);
            if (coatMask > 0f)
            {
                material.EnableKeyword("_CLEARCOAT");
            }
            else
            {
                material.DisableKeyword("_CLEARCOAT");
            }

            if (material.HasProperty("_SpecularHighlights"))
                material.SetFloat("_SpecularHighlights", 1f);
            if (material.HasProperty("_EnvironmentReflections"))
                material.SetFloat("_EnvironmentReflections", 1f);
        }

        private static void SetFloatIfPresent(Material material, string propertyName, float value)
        {
            if (material.HasProperty(propertyName))
                material.SetFloat(propertyName, value);
        }

        private static void AddPointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            // The directional key light owns scene shadows; point lights remain
            // shadowless fill/rim accents to reduce mobile shadow-map cost.
            light.shadows = LightShadows.None;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }

        private static void SetPrivateField<T>(T target, string fieldName, object value) where T : Component
        {
            var field = typeof(T).GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field != null) field.SetValue(target, value);
        }
    }
}
#endif
