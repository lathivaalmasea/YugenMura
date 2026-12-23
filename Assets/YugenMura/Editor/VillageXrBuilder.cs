using System;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using Object = UnityEngine.Object;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        const string XrScene = Root + "/Scenes/YugenMuraXR.unity";
        const string Xri = "com.unity.xr.interaction.toolkit";

        public static void ImportXrSamples()
        {
            SamplePath("Starter Assets");
            SamplePath("XR Interaction Simulator");
        }

        [MenuItem("Yugen Mura/Generate XR Demo")]
        public static void GenerateXr()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var starter = SamplePath("Starter Assets");
            var simulator = SamplePath("XR Interaction Simulator");
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(starter + "/Prefabs/XR Origin (XR Rig).prefab");
            var simulatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(simulator + "/XR Interaction Simulator.prefab");
            if (!rigPrefab || !simulatorPrefab) throw new InvalidOperationException("XRI rig or simulator prefab is unavailable.");
            var shared = AssetDatabase.LoadAssetAtPath<GameObject>(Generated + "/Spring Valley.prefab");
            if (!shared) throw new InvalidOperationException("Generate Complete Project before generating XR.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var village = (GameObject)PrefabUtility.InstantiatePrefab(shared);
            var xrWorld = village.GetComponent<VillageWorld>();
            var manager = new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rig.layer = Player;
            rig.name = "XR Origin";
            rig.transform.SetPositionAndRotation(xrWorld.anchors[0].position + Vector3.up * .045f, xrWorld.anchors[0].rotation);
            var origin = rig.GetComponent<XROrigin>();
            origin.CameraYOffset = 1.63f;
            origin.Camera.farClipPlane = 1100;
            origin.Camera.nearClipPlane = .065f;
            origin.Camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var provider = rig.GetComponentInChildren<TeleportationProvider>(true);
            var sim = (GameObject)PrefabUtility.InstantiatePrefab(simulatorPrefab);
            sim.name = "XR Interaction Simulator";
            sim.tag = "EditorOnly";
            var teleportMask = new InteractionLayerMask { value = 1 << 31 };

            foreach (var ray in rig.GetComponentsInChildren<XRRayInteractor>(true))
            {
                if ((ray.interactionLayers.value & teleportMask.value) == 0) continue;
                ray.raycastMask = ~(1 << Player);
                ray.raycastTriggerInteraction = QueryTriggerInteraction.Collide;
                ray.hitDetectionType = XRRayInteractor.HitDetectionType.Raycast;
            }

            AddArea(xrWorld.terrain.GetComponent<TerrainCollider>());
            var bridge = village.GetComponentsInChildren<MeshCollider>().Single(collider => collider.gameObject.layer == Bridge);
            AddArea(bridge);
            foreach (Transform anchor in xrWorld.anchors)
            {
                var collider = anchor.gameObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0, .103f, 0);
                collider.size = new Vector3(1.35f, .21f, 1.35f);
                collider.isTrigger = true;
                var destination = anchor.gameObject.AddComponent<VillageXrAnchor>();
                destination.interactionManager = manager;
                destination.interactionLayers = teleportMask;
                destination.teleportationProvider = provider;
                destination.teleportAnchorTransform = anchor;
                destination.matchOrientation = MatchOrientation.TargetUpAndForward;
            }

            origin.Camera.gameObject.AddComponent<VillageXrFeedback>();
            foreach (VillageProp prop in village.GetComponentsInChildren<VillageProp>())
            {
                var interaction = prop.gameObject.AddComponent<XRSimpleInteractable>();
                interaction.interactionManager = manager;
                interaction.colliders.AddRange(prop.GetComponentsInChildren<Collider>());
                var binding = prop.gameObject.AddComponent<VillageXrProp>();
                binding.interactable = interaction;
                binding.prop = prop;
            }
            xrWorld.ApplyTime();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), XrScene);
            AssetDatabase.SaveAssets();
            if (!origin || !provider || Object.FindObjectsByType<VillageXrAnchor>().Length != 7 ||
                Object.FindObjectsByType<VillageXrArea>().Length != 2 || Object.FindObjectsByType<Camera>().Length != 1 ||
                Object.FindObjectsByType<AudioListener>().Length != 1)
                throw new InvalidOperationException("XR scene is missing required locomotion, destinations, camera or audio.");
            Debug.Log("YUGEN XR VALIDATION PASS: XR Origin, simulator, two areas and seven anchors.");

            void AddArea(Collider collider)
            {
                var area = collider.gameObject.AddComponent<VillageXrArea>();
                area.interactionManager = manager;
                area.interactionLayers = teleportMask;
                area.teleportationProvider = provider;
            }
        }

        static string SamplePath(string name)
        {
            var sample = Sample.FindByPackage(Xri, null).Single(item => item.displayName == name);
            if (!sample.isImported && !sample.Import())
                throw new InvalidOperationException("Could not import XR sample " + name);
            string path = sample.importPath.Replace('\\', '/');
            return Path.IsPathRooted(path) ? FileUtil.GetProjectRelativePath(path) : path;
        }

        [MenuItem("Yugen Mura/Open XR Demo")]
        public static void OpenXr()
        {
            if (!File.Exists(XrScene)) { GenerateXr(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(XrScene);
        }

        [MenuItem("Yugen Mura/Configure Windows OpenXR")]
        public static void ConfigureOpenXr()
        {
            if (!EditorBuildSettings.TryGetConfigObject<XRGeneralSettingsPerBuildTarget>(XRGeneralSettings.k_SettingsKey, out var settings))
            {
                Directory.CreateDirectory(Root + "/Settings");
                AssetDatabase.Refresh();
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, Root + "/Settings/XR Settings.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            }
            var target = BuildTargetGroup.Standalone;
            if (!settings.HasSettingsForBuildTarget(target)) settings.CreateDefaultSettingsForBuildTarget(target);
            var general = settings.SettingsForBuildTarget(target);
            if (!general.AssignedSettings)
            {
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                manager.name = "Windows XR Loader Manager";
                AssetDatabase.AddObjectToAsset(manager, settings);
                general.AssignedSettings = manager;
            }
            if (!general.AssignedSettings.activeLoaders.Any(loader => loader is OpenXRLoader) &&
                !XRPackageMetadataStore.AssignLoader(general.AssignedSettings, typeof(OpenXRLoader).FullName, target))
                throw new InvalidOperationException("Could not assign the Windows OpenXR loader.");
            general.InitManagerOnStart = false;
            var open = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
            if (open)
            {
                foreach (var feature in open.GetFeatures<UnityEngine.XR.OpenXR.Features.OpenXRInteractionFeature>())
                {
                    if (feature is OculusTouchControllerProfile || feature is ValveIndexControllerProfile ||
                        feature is MicrosoftMotionControllerProfile || feature is HTCViveControllerProfile)
                    {
                        feature.enabled = true;
                        EditorUtility.SetDirty(feature);
                    }
                }
            }
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(general);
            AssetDatabase.SaveAssets();
            Debug.Log("YUGEN OPENXR: Windows loader configured for explicit startup.");
        }

        [MenuItem("Yugen Mura/Build Windows XR")]
        public static void BuildWindowsXr()
        {
            if (!File.Exists(XrScene)) GenerateXr();
            ConfigureOpenXr();
            Directory.CreateDirectory("Builds/XR");
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { XrScene },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = "Builds/XR/YugenMuraXR.exe",
                options = BuildOptions.None
            });
            if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Windows XR build failed.");
        }

        static void BuildWindowsWithoutXr()
        {
            const BuildTargetGroup target = BuildTargetGroup.Standalone;
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(target);
            var manager = settings ? settings.AssignedSettings : null;
            string loader = typeof(OpenXRLoader).FullName;
            bool active = manager && manager.activeLoaders.Any(candidate => candidate is OpenXRLoader);
            if (active && !XRPackageMetadataStore.RemoveLoader(manager, loader, target))
                throw new InvalidOperationException("Could not isolate the handheld Windows build from the OpenXR loader.");
            try { Build(BuildTarget.StandaloneWindows64, "Builds/Windows/YugenMura.exe"); }
            finally
            {
                if (active && !XRPackageMetadataStore.AssignLoader(manager, loader, target))
                    Debug.LogError("Windows XR build setup needs the OpenXR loader to be reassigned.");
            }
        }

        public static void PrepareXrAndFinalWindows()
        {
            Generate();
            GenerateXr();
            ConfigureOpenXr();
            EditorSceneManager.OpenScene(Scene);
            Capture();
            BuildWindows();
        }
    }
}




