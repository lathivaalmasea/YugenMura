using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        const string CheckSession = "YugenXrCheck";
        static XROrigin checkOrigin;
        static VillageXrAnchor[] checkAnchors;
        static double checkSince;
        static int checkIndex;
        static bool checkRequested;

        public static void CheckXrInPlayMode()
        {
            EditorSceneManager.OpenScene(XrScene);
            SessionState.SetBool(CheckSession, true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void ConfigureXrCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CheckSession, false)) return;
                checkOrigin = Object.FindAnyObjectByType<XROrigin>();
                checkAnchors = Object.FindObjectsByType<VillageXrAnchor>()
                    .OrderBy(anchor => anchor.name == "Entrance Gate").ToArray();
                checkSince = EditorApplication.timeSinceStartup;
                checkIndex = 0;
                checkRequested = false;
                EditorApplication.update += UpdateXrCheck;
            };
        }

        static void UpdateXrCheck()
        {
            double elapsed = EditorApplication.timeSinceStartup-checkSince;
            if (!checkOrigin || checkAnchors.Length != 7) { Finish(false, "Required XR components unavailable"); return; }
            bool devices = InputSystem.devices.Any(device => device is XRHMD) &&
                InputSystem.devices.Any(device => device is XRController);
            if (!devices)
            {
                if (elapsed > 18) Finish(false, "Simulator did not register both an HMD and controller");
                return;
            }
            if (!checkRequested)
            {
                if (checkIndex == 0) Debug.Log("YUGEN XR QA PASS: Simulator registered HMD and controller input layouts");
                if (checkIndex == checkAnchors.Length)
                {
                    Debug.Log($"YUGEN XR RENDER SAMPLE: draws {UnityStats.drawCalls}, SetPass {UnityStats.setPassCalls}, triangles {UnityStats.triangles}");
                    CaptureXrFrame(checkOrigin.Camera);
                    Finish(true, "All seven XR anchors resolved through the Teleportation Provider");
                    return;
                }
                checkAnchors[checkIndex].RequestTeleport();
                checkSince = EditorApplication.timeSinceStartup;
                checkRequested = true;
                return;
            }
            Vector3 offset = checkOrigin.Camera.transform.position - checkAnchors[checkIndex].transform.position;
            if (elapsed > .25 && new Vector2(offset.x,offset.z).magnitude < .37f)
            {
                Debug.Log("YUGEN XR QA PASS: " + checkAnchors[checkIndex].name);
                checkIndex++;
                checkRequested = false;
            }
            else if (elapsed > 4) Finish(false, "XR anchor did not move origin: " + checkAnchors[checkIndex].name);
        }

        static void CaptureXrFrame(Camera camera)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var frame = new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
            var texture = new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest { destination=frame });
                RenderTexture.active=frame;
                texture.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);
                texture.Apply();
                Directory.CreateDirectory("Documentation/Screenshots");
                File.WriteAllBytes("Documentation/Screenshots/20_XRSimulation.png",texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                frame.Release();
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(texture);
            }
        }

        static void Finish(bool passed, string detail)
        {
            EditorApplication.update -= UpdateXrCheck;
            SessionState.SetBool(CheckSession,false);
            if (passed) Debug.Log("YUGEN XR QA PASS: " + detail);
            else Debug.LogError("YUGEN XR QA FAIL: " + detail);
            if (Application.isBatchMode) EditorApplication.Exit(passed ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}


