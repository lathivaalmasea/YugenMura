using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        const string Root = "Assets/YugenMura";
        const int GeneratedRevision = 8;
        const string Generated = Root + "/Generated";
        const string Scene = Root + "/Scenes/YugenMura.unity";

        const string MenuScene = Root + "/Scenes/MainMenu.unity";
        const int Ground = 8, Bridge = 9, Water = 10, Player = 11, Walkable = 12;
        static Terrain terrain;
        static System.Random random;
        static Material wood, dark, cream, roof, red, stone, gold, glow, paper, green, water, pink, white, indigo;
        static Material[] foliage, flowers;
        static Transform environment;
        static VillageWorld world;
        static readonly Vector3[] Angles = { new(0, 2, 30), new(0, 2, 62), new(0, 2, 78),
            new(0, 2, 79), new(0, 2, 152), new(0, 2, 132), new(0, 2, 114) };

        [MenuItem("Yugen Mura/Generate Complete Project")]
        public static void Generate()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (string path in new[] { Generated, Generated + "/Materials", Generated + "/Textures",
                Generated + "/Meshes", Root + "/Scenes", "Documentation/Screenshots", "Documentation/Testing",
                "Documentation/Preview", "Submission", "Builds/Android", "Builds/Windows", "Builds/XR" })
                Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
            random = new System.Random(2026);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Configure();
            Materials();
            treeArt.Clear();
            Array.Clear(bankStoneShapes,0,bankStoneShapes.Length);
            FinishMaterials();
            environment = new GameObject("Yūgen Mura / Shared Environment").transform;
            world = environment.gameObject.AddComponent<VillageWorld>();
            world.generatedRevision = GeneratedRevision;
            BuildTerrain();
            world.terrain = terrain;
            BuildWater();
            BuildFuji();
            BuildSky();
            BuildEntrance();
            BuildStreet();
            BuildHouseArea();
            BuildGarden();
            BuildShrine();
            BuildViewpoint();
            BuildBridge();
            Scatter();
            BuildAnchors();
            BuildBackdrop();
            FujiLayers();
            SpringMeadows();
            RiverbankFinish();
            DistrictFinish();
            CombineArchitecture();
            SaveEnvironment();
            var player = BuildPlayer();
            ConfigureGrade();
            world.ApplyTime();
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(activeScene, MenuScene, true);
            player.startInExploration = true;
            EditorSceneManager.SaveScene(activeScene, Scene);
            ConfigureScenes();
            AssetDatabase.SaveAssets();
            Validate();
        }

        [MenuItem("Yugen Mura/Generate Environment")]
        public static void EnvironmentOnly() => Generate();

        static void Configure()
        {
            PlayerSettings.companyName = "Lathiva Safina Almasea";
            PlayerSettings.productName = "Yugen Mura";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.yugenmura.vrexploration");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.useCustomKeystore = false;
            var mobileAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobileAsset)
            {
                var renderSettings = new SerializedObject(mobileAsset);
                renderSettings.FindProperty("m_SupportsHDR").boolValue = false;
                renderSettings.ApplyModifiedPropertiesWithoutUndo();
            }
            PlayerSettings.Android.splitApplicationBinary = false;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            string[] layerNames = { "VillageTerrain", "VillageBridge", "VillageWater", "VillagePlayer", "VillageWalkable" };
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            for (int i = 0; i < layerNames.Length; i++)
            {
                var layer = layers.GetArrayElementAtIndex(Ground + i);
                if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != layerNames[i])
                    throw new InvalidOperationException("Layer slot already in use: " + layer.stringValue);
                layer.stringValue = layerNames[i];
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Save<T>(T asset, string path, bool destroyTemporary = true) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old)
            {
                EditorUtility.CopySerialized(asset, old);
                if (destroyTemporary) Object.DestroyImmediate(asset);
                return old;
            }
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material Mat(string name, int rgb, bool emitting = false)
        {
            var material = new Material(Shader.Find(emitting ? "Yugen Mura/Glowing Washi" : "Universal Render Pipeline/Lit")) {
                name = name, color = VillageWorld.Hex(rgb), enableInstancing = true
            };
            if (!emitting) material.SetFloat("_Smoothness", .16f);
            if (emitting)
            {
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            return Save(material, Generated + "/Materials/" + name + ".mat");
        }

        static void Materials()
        {
            wood = Mat("Cedar", 0x8B6048); dark = Mat("Smoked timber", 0x4C3530);
            cream = Mat("Lime plaster", 0xF4EBDC); roof = Mat("Charcoal roof tile", 0x4D5559);
            red = Mat("Vermilion lacquer", 0xB84C3D); stone = Mat("Weathered granite", 0x817D76);
            gold = Mat("Silk amber", 0xEAC37D); glow = Mat("Lantern paper", 0xF7D9A0, true);
            paper = Mat("Shoji paper", 0xF4E8CF, true); green = Mat("Bamboo", 0x71866A);
            pink = Mat("Sakura rose", 0xE8A9BC); white = Mat("Porcelain", 0xFCF3E6);
            indigo = Mat("Indigo dye", 0x34435C); water = Mat("River and pond", 0x57928E);
            water.SetFloat("_Smoothness", .83f);
            foreach (Material doubleSided in new[] { roof, indigo })
            {
                doubleSided.SetFloat("_Cull", 0);
                EditorUtility.SetDirty(doubleSided);
            }
            flowers = new[] { Mat("Petal blush", 0xE4A4B6), Mat("Petal cream pink", 0xF5CED5),
                Mat("Petal coral", 0xC87999), Mat("Petal pale", 0xFFE0E4) };
            foliage = new[] { green, Mat("Leaf sage", 0x8C9C6E), Mat("Leaf fern", 0x526B54), Mat("Leaf tea", 0xA2A574) };
        }

        static float Next(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        static Transform Group(string name, Transform parent, Vector3 local)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = local;
            return node;
        }
        static Transform Site(string name, float x, float z, float lift = 0) =>
            Group(name, environment, new Vector3(x, terrain.SampleHeight(new Vector3(x, 0, z)) + lift, z));
        static Vector3 P(float x, float y, float z) => new(x, y, z);
        static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
            Material material, bool collision = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        static GameObject Block(Transform p, string name, float x, float y, float z, float w, float h, float d,
            Material m, bool solid = false) => Shape(PrimitiveType.Cube, name, p, P(x,y,z), P(w,h,d), m, solid);
        static void Beam(Transform p, string name, Vector3 a, Vector3 b, float width, Material m, bool round = false)
        {
            Vector3 length = b - a;
            var go = Shape(round ? PrimitiveType.Cylinder : PrimitiveType.Cube, name, p, (a+b)/2,
                P(width, round ? length.magnitude / 2 : length.magnitude, width), m);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, length);
        }

        static void BuildTerrain()
        {
            const int n = 257, alpha = 256;
            var data = new TerrainData { heightmapResolution = n, alphamapResolution = alpha, baseMapResolution = 512,
                size = new Vector3(VillageWorld.Size, 28, VillageWorld.Size) };
            var heights = new float[n, n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    heights[y, x] = VillageWorld.Height(x * VillageWorld.Size / (n - 1), y * VillageWorld.Size / (n - 1)) / 28;
            data.SetHeights(0, 0, heights);
            data.terrainLayers = new[] { Layer("Spring moss", 0x6C794F, 4.8f), Layer("Gravel path", 0xA48B72, 3.5f),
                Layer("River silt", 0x7B786A, 4), Layer("Meadow", 0xA1A261, 5) };
            var weights = new float[alpha, alpha, 4];
            for (int y = 0; y < alpha; y++)
                for (int x = 0; x < alpha; x++)
                {
                    float px = x * VillageWorld.Size / (alpha - 1), pz = y * VillageWorld.Size / (alpha - 1);
                    float noise = Mathf.PerlinNoise(px * .16f, pz * .16f);
                    float road = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(1.8f, 4.3f, VillageWorld.PathDistance(px, pz) + (noise-.45f)*1.5f));
                    float silt = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(3.7f, 7.2f, Mathf.Abs(pz - VillageWorld.River(px))));
                    silt = Mathf.Max(silt, Mathf.SmoothStep(1, 0, Mathf.InverseLerp(10.5f, 13.4f, VillageWorld.PondDistance(px, pz))));
                    float meadow = Mathf.SmoothStep(.10f,.94f,Mathf.PerlinNoise(px*.047f,pz*.047f)*.78f+noise*.22f);
                    weights[y, x, 0] = (1 - silt) * (1 - road) * (1 - meadow);
                    weights[y, x, 1] = (1 - silt) * road;
                    weights[y, x, 2] = silt;
                    weights[y, x, 3] = (1 - silt) * (1 - road) * meadow;
                }
            data.SetAlphamaps(0, 0, weights);
            var asset = Save(data, Generated + "/Village terrain.asset");
            var node = Terrain.CreateTerrainGameObject(asset);
            node.transform.SetParent(environment, false);
            node.name = "Spring valley / Unity Terrain";
            node.layer = Ground;
            terrain = node.GetComponent<Terrain>();
            terrain.materialTemplate = Save(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")),
                Generated + "/Materials/Terrain.mat");
            terrain.heightmapPixelError = 5;
            terrain.basemapDistance = 90;
        }

        static TerrainLayer Layer(string name, int rgb, float size)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGB24, true) { name = name, wrapMode = TextureWrapMode.Repeat };
            Color baseColor = VillageWorld.Hex(rgb);
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float grain = Mathf.PerlinNoise(x * .23f, z * .23f);
                    float groundVariation = Mathf.PerlinNoise(x * .065f, z * .065f);
                    tex.SetPixel(x, z, baseColor * (.81f + grain * .23f + groundVariation * .13f + Next(-.055f, .055f)));
                }
            tex.Apply();
            var texture = Save(tex, Generated + "/Textures/" + name + ".asset");
            return Save(new TerrainLayer { name = name, diffuseTexture = texture, tileSize = Vector2.one * size },
                Generated + "/Textures/" + name + ".terrainlayer");
        }

        static GameObject MeshObject(Transform p, string name, Vector3[] v, int[] tris, Material material)
        {
            var mesh = new Mesh { name = name, vertices = v, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = Group(name, p, Vector3.zero).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static void PersistMeshes()
        {
            var seen = new Dictionary<Mesh, Mesh>();
            foreach (var filter in environment.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (!mesh || AssetDatabase.Contains(mesh)) continue;
                if (!seen.TryGetValue(mesh, out Mesh saved))
                {
                    saved = Save(mesh, $"{Generated}/Meshes/{seen.Count:D4} {mesh.name.Replace("/", "-")}.asset", false);
                    seen.Add(mesh, saved);
                }
                filter.sharedMesh = saved;
                if (filter.TryGetComponent(out MeshCollider collider)) collider.sharedMesh = saved;
            }
            foreach (var pair in seen) if (pair.Key != pair.Value) Object.DestroyImmediate(pair.Key);
        }

        static void SaveEnvironment()
        {
            PersistMeshes();
            var sceneWorld = world;
            world.ApplyTime();
            var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(environment.gameObject,
                Generated + "/Spring Valley.prefab", InteractionMode.AutomatedAction);
            if (!prefab) throw new InvalidOperationException("Shared environment could not be saved.");
            world = sceneWorld;
        }

        static void CombineArchitecture()
        {
            foreach (Transform area in environment)
            {
                if (!area.name.StartsWith("Area ")) continue;
                var batch = new Dictionary<Material, List<CombineInstance>>();
                foreach (var item in area.GetComponentsInChildren<MeshFilter>())
                {
                    if (item.GetComponentInParent<VillageProp>() || item.GetComponentInParent<VillageMotion>() ||
                        item.GetComponentInParent<LODGroup>()) continue;
                    var renderer = item.GetComponent<MeshRenderer>();
                    if (!renderer || !renderer.enabled || !renderer.sharedMaterial || renderer.sharedMaterials.Length != 1) continue;
                    var material = renderer.sharedMaterial;
                    if (!batch.TryGetValue(material, out var list)) batch.Add(material, list = new List<CombineInstance>());
                    list.Add(new CombineInstance { mesh = item.sharedMesh, transform = area.worldToLocalMatrix * item.transform.localToWorldMatrix });
                    Object.DestroyImmediate(renderer);
                    Object.DestroyImmediate(item);
                }
                foreach (var pair in batch)
                {
                    var mesh = new Mesh { name = "Architecture " + pair.Key.name, indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                    var node = Group("Batched " + pair.Key.name, area, Vector3.zero).gameObject;
                    node.AddComponent<MeshFilter>().sharedMesh = mesh;
                    node.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
                }
            }
        }

        static void BuildAnchors()
        {
            world.anchors = new Transform[VillageWorld.Sites.Length];
            var container = Group("Seven destinations", environment, Vector3.zero);
            for (int i = 0; i < world.anchors.Length; i++)
            {
                var site = VillageWorld.Sites[i];
                float y = terrain.SampleHeight(P(site.x, 0, site.y));
                if (i == 6) y = BridgeHeight(site.y) + .08f;
                var anchor = Group(VillageWorld.Places[i], container, P(site.x, y, site.y));
                anchor.localEulerAngles = P(0, i == 2 ? -90 : i == 5 ? 12.5f : 0, 0);
                world.anchors[i] = anchor;
                var medallion = Group("Inlaid destination stone", anchor, Vector3.zero);
                Shape(PrimitiveType.Cylinder, "Granite marker", medallion, P(0,.016f,0), P(1.4f,.023f,1.4f), stone);
                Shape(PrimitiveType.Cylinder, "Brass rim", medallion, P(0,.04f,0), P(1.1f,.009f,1.1f), gold);
                Shape(PrimitiveType.Cylinder, "Indigo center", medallion, P(0,.056f,0), P(.95f,.009f,.95f), indigo);
            }
        }

        static VillagePlayer BuildPlayer()
        {
            var go = new GameObject("Handheld and desktop player");
            go.layer = Player;
            var cc = go.AddComponent<CharacterController>();
            cc.center = Vector3.up * .89f;
            cc.height = 1.78f;
            cc.radius = .29f;
            cc.stepOffset = .37f;
            cc.slopeLimit = 45;
            go.AddComponent<AudioSource>().playOnAwake = false;
            var player = go.AddComponent<VillagePlayer>();
            player.world = world;
            player.groundLayer = Ground; player.bridgeLayer = Bridge; player.waterLayer = Water; player.walkableLayer = Walkable;
            player.serif = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Title.ttf");
            player.sans = AssetDatabase.LoadAssetAtPath<Font>(Root+"/Art/VillageSans.ttf");
            if (!player.sans) player.sans = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!player.serif) player.serif = player.sans;
            var camera = Group("View / only active camera", go.transform, P(0,1.57f,0)).gameObject;
            camera.tag = "MainCamera";
            player.eyes = camera.AddComponent<Camera>();
            camera.AddComponent<UniversalAdditionalCameraData>();
            camera.AddComponent<AudioListener>();
            player.eyes.farClipPlane = 1100; player.eyes.nearClipPlane = .065f;
            player.eyes.fieldOfView = 63;
            player.menuCamera = Group("Main menu composition", null, P(145.4f, 17.35f, 64));
            player.menuCamera.LookAt(P(45, 35, 377));
            player.ray = Line("Teleport aim", 2, .034f, false);
            player.ring = Line("Landing ring", 40, .055f, true);
            player.arrival = Particles(Group("Teleport arrival", null, Vector3.zero), false);
            player.arrival.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return player;
        }

        static LineRenderer Line(string name, int count, float width, bool loop)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.positionCount = count;
            line.loop = loop;
            line.widthMultiplier = width;
            line.sharedMaterial = Save(new Material(Shader.Find("Sprites/Default")), Generated + "/Materials/Teleport.mat");
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.enabled = false;
            return line;
        }

        static ParticleSystem Particles(Transform p, bool petals)
        {
            var ps = p.gameObject.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = petals;
            main.playOnAwake = petals;
            main.maxParticles = petals ? 52 : 28;
            main.duration = petals ? 10 : .35f;
            main.startLifetime = petals ? new ParticleSystem.MinMaxCurve(4.2f, 7) : new ParticleSystem.MinMaxCurve(.35f, .65f);
            main.startSpeed = petals ? .29f : 1.3f;
            main.startSize = petals ? new ParticleSystem.MinMaxCurve(.035f, .085f) : new ParticleSystem.MinMaxCurve(.035f, .09f);
            main.gravityModifier = petals ? .04f : -.09f;
            main.startColor = petals ? VillageWorld.Hex(0xF8B7C9) : VillageWorld.Hex(0x76EDD4);
            var shape = ps.shape;
            shape.shapeType = petals ? ParticleSystemShapeType.Box : ParticleSystemShapeType.Circle;
            shape.scale = petals ? P(8, 1, 7) : Vector3.one;
            shape.radius = .5f;
            var emission = ps.emission;
            emission.rateOverTime = petals ? 7 : 0;
            if (!petals) emission.SetBursts(new[] { new ParticleSystem.Burst(0, 25) });
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Save(new Material(Shader.Find("Sprites/Default")), Generated + "/Materials/Particles.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        static void ConfigureScenes() => EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuScene, true), new EditorBuildSettingsScene(Scene, true) };

        [MenuItem("Yugen Mura/Open Main Menu")]
        public static void OpenMain()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MenuScene);
        }

        [MenuItem("Yugen Mura/Open Exploration Scene")]
        public static void OpenExploration()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Scene);
        }

        [MenuItem("Yugen Mura/Validate Project")]
        public static void Validate()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != Scene) scene = EditorSceneManager.OpenScene(Scene);
            world = Object.FindAnyObjectByType<VillageWorld>();
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!world || !player || !world.terrain.GetComponent<TerrainCollider>() || world.anchors.Length != 7)
                throw new InvalidOperationException("Missing world, terrain collider, anchors or player.");
            if (Object.FindObjectsByType<Camera>().Length != 1 ||
                Object.FindObjectsByType<AudioListener>().Length != 1)
                throw new InvalidOperationException("Exactly one camera and audio listener required.");
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) > 0)
                        throw new InvalidOperationException("Missing script: " + node.name);
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    foreach (Material material in renderer.sharedMaterials)
                        if (!material || !material.shader || material.shader.name == "Hidden/InternalErrorShader")
                            throw new InvalidOperationException("Missing material: " + renderer.name);
            }
            Debug.Log("YUGEN VALIDATION PASS: Terrain collider, seven anchors, one camera/listener, scene scripts and material references.");
        }

        [MenuItem("Yugen Mura/Build Android APK")]
        public static void BuildAndroid()
        {
            Validate();
            if (world.generatedRevision != GeneratedRevision)
            {
                Generate();
                if (!world || world.generatedRevision != GeneratedRevision)
                    throw new InvalidOperationException("Regenerate the environment before building Android.");
            }
            Build(BuildTarget.Android, "Builds/Android/YugenMura.apk");
        }

        [MenuItem("Yugen Mura/Build Windows")]
        public static void BuildWindows() => BuildWindowsWithoutXr();

        static void Build(BuildTarget target, string path)
        {
            Validate();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { MenuScene, Scene }, target = target, locationPathName = path, options = BuildOptions.None
            });
            Debug.Log($"YUGEN BUILD {target}: {result.summary.result}, {result.summary.totalSize} bytes");
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build failed: {target}, see Unity log.");
        }
    }
}




















