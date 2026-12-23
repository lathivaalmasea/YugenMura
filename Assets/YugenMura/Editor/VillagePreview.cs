using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        [MenuItem("Yugen Mura/Capture Preview Screenshots")]
        public static void Capture()
        {
            Validate();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Capture requires a graphics device. Remove -nographics.");
            Directory.CreateDirectory("Documentation/Screenshots");
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            Camera camera = player.eyes;
            var original = camera.transform.localPosition;
            Quaternion rotation = camera.transform.localRotation;
            float hour = world.hour;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var frame = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;

            try
            {
                world.hour = .42f;
                world.ApplyTime();
                Take("02_TerrainOverview", P(117, 76, 19), P(111, 14, 155));
                Take("03_EntranceGate", Eye(106, 27), P(106, 12, 77));
                Take("04_VillageStreet", Eye(105, 60), P(106, 11, 93));
                Take("05_TraditionalHouseExterior", Eye(87, 75), P(78, 7.9f, 79));
                float floor = world.terrain.SampleHeight(P(77, 0, 78));
                Take("06_TraditionalHouseInterior", P(80.15f, floor+1.98f, 80.2f), P(75, floor+1.08f, 77.8f));
                var gardenParticles=world.GetComponentsInChildren<ParticleSystem>();
                foreach(var emitter in gardenParticles) emitter.Simulate(5.1f,false,true,true);
                Take("07_SakuraGarden", Eye(149, 79), P(156, 11.8f, 111));
                Take("30_SakuraWalk",Eye(149.1f,76.3f),P(167,9.2f,83));
                foreach(var emitter in gardenParticles) emitter.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                Take("08_ShrineCourtyard", Eye(103, 142), P(104, 10, 174));
                Take("09_FujiViewpoint", Eye(56, 133.2f, 1.8f), P(134, 83, 473));
                Take("10_RedBridge", Eye(105, 102), P(106, 10, 130));
                Take("15_Daylight", Eye(54, 135, 2.1f), P(134, 83, 473));
                world.hour = .65f;
                world.ApplyTime();
                Take("16_GoldenHour", Eye(54, 135, 2.1f), P(134, 83, 473));
                world.hour = .91f;
                world.ApplyTime();
                Take("17_Moonlight", Eye(105, 60), P(106, 11, 93));
                world.hour = .24f;
                world.ApplyTime();
                Take("22_Morning",Eye(147,78),P(151,11,120));
            }
            finally
            {
                camera.transform.localPosition = original;
                camera.transform.localRotation = rotation;
                world.hour = hour;
                world.ApplyTime();
                RenderTexture.active = previous;
                frame.Release();
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(image);
            }

            Vector3 Eye(float x, float z, float height = 1.67f) => P(x, world.terrain.SampleHeight(P(x,0,z))+height,z);
            void Take(string name, Vector3 eye, Vector3 aim)
            {
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim-eye));
                var request = new RenderPipeline.StandardRequest { destination = frame };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("Current render pipeline does not support camera capture.");
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = frame;
                image.ReadPixels(new Rect(0, 0, frame.width, frame.height), 0, 0);
                image.Apply();
                File.WriteAllBytes($"Documentation/Screenshots/{name}.png", image.EncodeToPNG());
                Debug.Log("YUGEN CAPTURE: " + name);
            }
        }

        public static void CapturePolishRelease()
        {
            Generate();
            GenerateXr();
            Capture();
            BuildWindows();
        }

        public static void PreviewPolish()
        {
            Generate();
            Capture();
        }

        public static void GenerateCaptureAndBuildWindows()
        {
            Generate();
            try { Capture(); }
            catch (Exception error) { Debug.LogException(error); }
            BuildWindows();
        }

        [MenuItem("Yugen Mura/Generate Documentation")]
        public static void GenerateDocumentation()
        {
            string python = System.Environment.GetEnvironmentVariable("YUGEN_PYTHON");
            if (string.IsNullOrWhiteSpace(python)) python = "python";
            var settings = new System.Diagnostics.ProcessStartInfo(python, "\"Documentation/GeneratePreview.py\"")
            {
                WorkingDirectory = Path.GetFullPath("."),
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = System.Diagnostics.Process.Start(settings);
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException("Preview generation needs Python and python-docx. See README.");
            EditorUtility.RevealInFinder(Path.GetFullPath("Documentation/Preview/Preview_Project_Yugen_Mura.docx"));
        }
    }
}





