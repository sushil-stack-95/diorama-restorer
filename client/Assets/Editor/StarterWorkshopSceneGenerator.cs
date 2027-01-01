#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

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

        [MenuItem("Diorama Restorer/Generate Starter Workshop Scene")]
        public static void Generate()
        {
            EnsureFolder("Assets/_Game", "Scenes");
            EnsureFolder("Assets/_Game/Art", "Materials");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureEnvironment();
            CreateWorkshop();
            CreateScooter();

            var pivot = new GameObject("CameraTarget_Scooter").transform;
            pivot.position = new Vector3(0f, 1.05f, 0f);

            var cameraObject = new GameObject("Main Camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 100f;
            cameraObject.AddComponent<AudioListener>();
            var orbit = cameraObject.AddComponent<DioramaRestorer.Diorama.DioramaOrbitCamera>();
            SetPrivateField(orbit, "targetPivot", pivot);
            orbit.Configure(4.8f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Debug.Log("[Diorama Restorer] Starter workshop scene generated at " + ScenePath);
        }

        private static void ConfigureEnvironment()
        {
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
            sunObject.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            AddPointLight("Fill Light - Cool", new Vector3(-2.5f, 2.8f, -1.8f),
                new Color(0.48f, 0.66f, 1f), 42f, 4.5f);
            AddPointLight("Rim Light - Warm", new Vector3(1.8f, 2.4f, 2.1f),
                new Color(1f, 0.55f, 0.28f), 55f, 3.8f);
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
            Apply(bench, MakeMaterial("Bench Wood", new Color(0.22f, 0.105f, 0.045f), 0f, 0.38f));
        }

        private static void CreateScooter()
        {
            var root = new GameObject("Vintage Scooter - Procedural Blockout");
            var paint = MakeMaterial("Scooter - Deep Teal Enamel", new Color(0.035f, 0.30f, 0.31f), 0.72f, 0.68f);
            var chrome = MakeMaterial("Scooter - Chrome", new Color(0.72f, 0.76f, 0.80f), 0.92f, 0.88f);
            var rubber = MakeMaterial("Scooter - Rubber", new Color(0.025f, 0.028f, 0.03f), 0f, 0.32f);
            var leather = MakeMaterial("Scooter - Saddle Leather", new Color(0.16f, 0.055f, 0.025f), 0.02f, 0.48f);
            var lamp = MakeMaterial("Scooter - Headlamp Glass", new Color(0.72f, 0.84f, 0.92f), 0.2f, 0.9f);
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(0.12f, 0.18f, 0.22f));

            // Rounded torus tyres provide a believable sidewall and tread silhouette.
            CreateTorusTyre(root.transform, "Rear Tyre - Rounded Tread", new Vector3(0f, 0.43f, 0.72f), 0.335f, 0.095f, rubber);
            CreateTorusTyre(root.transform, "Front Tyre - Rounded Tread", new Vector3(0f, 0.43f, -0.83f), 0.335f, 0.095f, rubber);
            CreatePart(root.transform, "Rear Hub", PrimitiveType.Cylinder,
                new Vector3(0f, 0.43f, 0.72f), new Vector3(0.185f, 0.20f, 0.20f),
                Quaternion.Euler(0f, 0f, 90f), chrome);
            CreatePart(root.transform, "Front Hub", PrimitiveType.Cylinder,
                new Vector3(0f, 0.43f, -0.83f), new Vector3(0.185f, 0.20f, 0.20f),
                Quaternion.Euler(0f, 0f, 90f), chrome);

            CreatePart(root.transform, "Lower Chassis", PrimitiveType.Cube,
                new Vector3(0f, 0.66f, -0.02f), new Vector3(0.48f, 0.24f, 1.25f),
                Quaternion.identity, paint);
            CreateCurvedFrontShield(root.transform, paint);
            CreateEllipsoidPart(root.transform, "Rear Engine Cowl - Rounded Shell",
                new Vector3(0f, 0.80f, 0.66f), new Vector3(0.48f, 0.55f, 0.55f), paint);
            CreateWheelFender(root.transform, "Front Mudguard - Curved Mesh",
                new Vector3(0f, 0.43f, -0.83f), 0.54f, 0.50f, 0.28f, paint);

            CreatePart(root.transform, "Front Fork", PrimitiveType.Cylinder,
                new Vector3(0f, 0.95f, -0.82f), new Vector3(0.055f, 0.48f, 0.055f),
                Quaternion.Euler(-12f, 0f, 0f), chrome);
            CreatePart(root.transform, "Handlebar Stem", PrimitiveType.Cylinder,
                new Vector3(0f, 1.68f, -0.52f), new Vector3(0.045f, 0.25f, 0.045f),
                Quaternion.identity, chrome);
            CreatePart(root.transform, "Handlebar", PrimitiveType.Cylinder,
                new Vector3(0f, 1.88f, -0.52f), new Vector3(0.035f, 0.48f, 0.035f),
                Quaternion.Euler(0f, 0f, 90f), chrome);
            CreateEllipsoidPart(root.transform, "Saddle - Sculpted Leather",
                new Vector3(0f, 1.13f, 0.43f), new Vector3(0.29f, 0.13f, 0.53f), leather);
            CreatePart(root.transform, "Headlamp Housing", PrimitiveType.Cylinder,
                new Vector3(0f, 1.58f, -0.72f), new Vector3(0.10f, 0.19f, 0.19f),
                Quaternion.Euler(0f, 0f, 90f), chrome);
            CreatePart(root.transform, "Headlamp Lens", PrimitiveType.Sphere,
                new Vector3(0f, 1.58f, -0.83f), new Vector3(0.055f, 0.14f, 0.14f),
                Quaternion.identity, lamp);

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

            var stand = CreatePart(root.transform, "Centre Stand", PrimitiveType.Cylinder,
                new Vector3(0f, 0.20f, 0.22f), new Vector3(0.025f, 0.27f, 0.025f),
                Quaternion.Euler(0f, 0f, 12f), chrome);
            stand.isStatic = false;
        }

        private static void CreateTorusTyre(Transform parent, string name, Vector3 centre,
            float majorRadius, float tubeRadius, Material material)
        {
            const int ringSegments = 40;
            const int tubeSegments = 12;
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
            mesh.RecalculateBounds();
            CreateMeshPart(parent, name, mesh, material);
        }

        private static void CreateEllipsoidPart(Transform parent, string name, Vector3 position,
            Vector3 scale, Material material)
        {
            const int longitudeSegments = 24;
            const int latitudeSegments = 16;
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
            const int widthSegments = 12;
            const int heightSegments = 14;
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

        private static void CreateWheelFender(Transform parent, string name, Vector3 centre,
            float outerRadius, float innerRadius, float halfWidth, Material material)
        {
            const int arcSegments = 28;
            const int widthSegments = 4;
            var vertices = new Vector3[(arcSegments + 1) * (widthSegments + 1)];
            var triangles = new int[arcSegments * widthSegments * 6];

            for (int a = 0; a <= arcSegments; a++)
            {
                float angle = Mathf.Lerp(-68f, 68f, a / (float)arcSegments) * Mathf.Deg2Rad;
                float radius = Mathf.Lerp(innerRadius, outerRadius, 0.5f);
                for (int w = 0; w <= widthSegments; w++)
                {
                    float across = Mathf.Lerp(-halfWidth, halfWidth, w / (float)widthSegments);
                    float y = centre.y + Mathf.Cos(angle) * radius;
                    float z = centre.z + Mathf.Sin(angle) * radius;
                    vertices[a * (widthSegments + 1) + w] = new Vector3(across, y, z);
                }
            }

            int ti = 0;
            for (int a = 0; a < arcSegments; a++)
            for (int w = 0; w < widthSegments; w++)
            {
                int p = a * (widthSegments + 1) + w;
                int q = p + widthSegments + 1;
                // Reverse winding so the visible outer fender surface faces away from the wheel.
                triangles[ti++] = p; triangles[ti++] = q; triangles[ti++] = p + 1;
                triangles[ti++] = p + 1; triangles[ti++] = q; triangles[ti++] = q + 1;
            }

            var mesh = new Mesh { name = name.Replace(" ", "_") };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CreateMeshPart(parent, name, mesh, material);
        }

        private static void CreateMeshPart(Transform parent, string name, Mesh mesh, Material material)
        {
            string meshFolder = "Assets/_Game/Art/Meshes";
            EnsureFolder("Assets/_Game/Art", "Meshes");
            string assetPath = AssetDatabase.GenerateUniqueAssetPath(meshFolder + "/" +
                mesh.name + ".asset");
            AssetDatabase.CreateAsset(mesh, assetPath);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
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
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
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
            light.shadows = LightShadows.Soft;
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
