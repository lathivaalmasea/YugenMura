using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;


namespace YugenMura
{
    public sealed partial class VillagePlayer
    {
        bool automation, testControls, previewExit;
        string previewDirectory;

        void QueuePreview()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-yugen-preview");
            if (Application.isMobilePlatform || flag < 0 || flag + 1 >= args.Length) return;
            previewDirectory = Path.GetFullPath(args[flag + 1]);
            Directory.CreateDirectory(previewDirectory);
            automation = true;
            StartCoroutine(Preview());
        }

        IEnumerator Preview()
        {
            world.timeMode = 0;
            world.hour = .42f;
            yield return new WaitForSecondsRealtime(.5f);
            Check(panel == "main" && Camera.main == eyes, "Main menu camera");
            yield return Snapshot("01_MainMenu");
            yield return Click("main.guide",()=>panel=="guide");
            yield return Snapshot("26_Guide");
            yield return Click("modal.back",()=>panel=="main");
            yield return Click("main.settings",()=>panel=="settings");
            yield return Snapshot("27_Settings");
            int initialQuality=quality;
            for(int i=0;i<QualityNames.Length;i++)
            {
                int option=i;
                yield return Click("quality."+option,()=>quality==option);
            }
            SetQuality(initialQuality);
            yield return Click("modal.back",()=>panel=="main");
            yield return Click("main.about",()=>panel=="about");
            yield return Snapshot("28_About");
            yield return Click("modal.back",()=>panel=="main");
            yield return Click("main.exit",()=>previewExit);
            yield return Click("main.start",()=>playing&&panel=="");
            yield return null;
            Check(panel.Length == 0 && Vector3.Distance(transform.position, world.anchors[0].position) < .2f, "Spawn");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            testControls = true;
            Vector3 startedAt = transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return new WaitForSecondsRealtime(.42f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Check(Vector3.Distance(startedAt, transform.position) > .8f, "WASD input moves Character Controller");
            testControls = false;
            InputSystem.RemoveDevice(keyboard);
            Place(world.anchors[0].position, world.anchors[0].eulerAngles.y);
            yield return Snapshot("12_TeleportationBefore");
            yield return Snapshot("21_ExplorationHUD");

            pitch = 19;
            SetLook();
            aiming = true;
            UpdateAim(new Ray(eyes.transform.position, eyes.transform.forward));
            Check(valid && ring.enabled, "Valid terrain ray");
            yield return Snapshot("11_TeleportationRay");
            Vector3 landing = target;
            Vector3 before = transform.position;
            ConfirmRay();
            ConfirmRay();
            RayCheck(moving && !aiming && !ray.enabled && !ring.enabled, "Confirmation consumes aim and ignores duplicate input");
            yield return new WaitForSecondsRealtime(.65f);
            Check(Vector3.Distance(transform.position, landing) < .25f && Vector3.Distance(before, landing) > 2f, "Actual ray displacement");
            Debug.Log($"YUGEN TELEPORT POSITION: {before:F2} -> {transform.position:F2}");
            yield return Snapshot("13_TeleportationAfter");
            Check(!IsSafe(landing, 60, groundLayer) &&
                !IsSafe(landing, 0, waterLayer) && !IsSafe(Vector3.zero, 0, groundLayer) &&
                !IsSafe(new Vector3(106, 2.6f, VillageWorld.River(106)), 0, groundLayer),
                "Rejection of steep, water and outside destinations");

            Place(world.anchors[0].position, world.anchors[0].eulerAngles.y);
            pitch = 19;
            SetLook();
            BeginAim();
            RayCheck(aiming && valid && ray.enabled && ring.enabled, "Aim activates its existing indicators");
            CancelAim();
            RayCheck(!aiming && !valid && !ray.enabled && !ring.enabled, "Cancel clears aim and its indicators");

            BeginAim();
            pitch = -30;
            SetLook();
            ConfirmRay();
            RayCheck(!moving && aiming, "Confirmation rejects a changed aim before the next preview update");
            UpdateAim(new Ray(eyes.transform.position, eyes.transform.forward));
            RayCheck(!valid, "Updated preview marks an unsafe aim as invalid");
            RayCheck(!IsSafe(landing, 0, 0), "Non-walkable wall and roof layers are rejected");

            pitch = 19;
            SetLook();
            ConfirmRay();
            yield return new WaitForSecondsRealtime(.65f);
            RayCheck(!moving && !aiming && Vector3.Distance(transform.position, landing) < .25f,
                "A second confirmed ray relocates the player");

            for (int i = 0; i < world.anchors.Length; i++)
            {
                yield return Click("hud.destinations",()=>panel=="destinations");
                int site=i;
                yield return Click("destination."+site,()=>activeSite==site&&panel=="");
                yield return new WaitForSecondsRealtime(.58f);
                Check(Vector3.Distance(transform.position, world.anchors[i].position) < .25f, "Destination " + VillageWorld.Places[i]);
                if (i == 5)
                {
                    world.hour=.43f;
                    world.ApplyTime();
                    yield return Snapshot("31_FujiViewpointHUD");
                }
            }

            yield return Click("hud.destinations",()=>panel=="destinations");
            yield return Snapshot("18_DestinationMenu");
            float destinationWidth = (660 - 48 - 18f)/3 - 39;
            UiCheck(VillageWorld.Places.All(place => destinationFace.CalcSize(new GUIContent(place)).x <= destinationWidth),
                "All seven destination names fit their cards");
            yield return Click("modal.back",()=>panel=="");
            yield return Click("hud.time",()=>panel=="time");
            for(int i=0;i<TimeNames.Length;i++)
            {
                int time=i;
                yield return Click("time."+time,()=>world.timeMode==time);
            }
            yield return Click("time.0",()=>world.timeMode==0);
            world.hour=.42f;
            yield return Snapshot("23_TimeMenu");
            yield return Click("modal.back",()=>panel=="");

            var props = FindObjectsByType<VillageProp>();
            var door = props.Single(prop => prop.kind == VillageProp.Kind.Shoji);
            Place(world.anchors[2].position,world.anchors[2].eulerAngles.y);
            activeSite=2;
            var hinge=door.GetComponentInChildren<BoxCollider>();
            Vector3 eye=eyes.transform.position;
            eyes.transform.rotation=Quaternion.LookRotation(hinge.bounds.center-eye);
            nearby=Physics.Raycast(eye,eyes.transform.forward,out var hit,4,~(1<<gameObject.layer),QueryTriggerInteraction.Ignore)
                ? hit.collider.GetComponentInParent<VillageProp>():null;
            UiCheck(nearby==door,"Shoji prompt follows the actual ray");
            yield return Snapshot("24_ShojiPrompt");
            nearby=null;
            Vector3 closed = door.transform.localPosition;
            door.Use(this);
            yield return new WaitForSecondsRealtime(1f);
            Check(Vector3.Distance(door.transform.localPosition, closed + door.travel) < .03f &&
                door.GetComponentInChildren<BoxCollider>().enabled, "Shoji moves its collider");
            var tea = props.Single(prop => prop.kind == VillageProp.Kind.Tea);
            Vector3 teaView = tea.transform.TransformPoint(new Vector3(1.56f, .8f, -2.3f));
            eyes.transform.SetPositionAndRotation(teaView, Quaternion.LookRotation(tea.transform.position - teaView));
            nearby=tea;
            yield return Snapshot("25_TeaPrompt");
            tea.Use(this);
            nearby=null;
            Check(notice.Contains("sencha"), "Tea inspection shows description");
            yield return Snapshot("14_ObjectInteraction");
            door.Use(this);
            yield return new WaitForSecondsRealtime(1f);
            Check(Vector3.Distance(door.transform.localPosition, closed) < .03f, "Shoji closes");

            var lamp = props.First(prop => prop.kind == VillageProp.Kind.Lantern);
            var block = new MaterialPropertyBlock();
            lamp.Use(this);
            yield return null;
            yield return null;
            lamp.glow.GetPropertyBlock(block);
            float brightness = block.GetColor("_EmissionColor").maxColorComponent;
            lamp.Use(this);
            yield return null;
            yield return null;
            lamp.glow.GetPropertyBlock(block);
            Check(Mathf.Abs(brightness - block.GetColor("_EmissionColor").maxColorComponent) > 1f, "Lantern toggles emission");

            var bell = props.Single(prop => prop.kind == VillageProp.Kind.Bell);
            Quaternion rest = bell.transform.localRotation;
            bell.Use(this);
            yield return new WaitForSecondsRealtime(.14f);
            Check(Quaternion.Angle(rest, bell.transform.localRotation) > 3f, "Shrine bell animates");
            Vector3 sunAngle = world.sun.transform.eulerAngles;
            world.timeMode = 4;
            yield return new WaitForSecondsRealtime(2.2f);
            Check(world.Night > .9f && world.moon.gameObject.activeSelf &&
                Vector3.Distance(world.sun.transform.eulerAngles, sunAngle) > 10f, "Time transition and moon");
            yield return Click("hud.pause",()=>panel=="pause");
            Check(panel == "pause", "Pause menu state");
            yield return Snapshot("29_Pause");
            yield return Click("pause.destinations",()=>panel=="destinations");
            yield return Click("modal.back",()=>panel=="pause");
            yield return Click("pause.settings",()=>panel=="settings");
            yield return Click("modal.back",()=>panel=="pause");
            yield return Click("pause.guide",()=>panel=="guide");
            yield return Click("modal.back",()=>panel=="pause");
            yield return Click("pause.photo",()=>photo);
            yield return CheckPhotoCapture();
            yield return Click("photo.back",()=>!photo&&panel=="");
            yield return Click("hud.pause",()=>panel=="pause");
            yield return Click("modal.back",()=>panel=="");
            Check(panel.Length == 0, "Resume menu state");
            yield return Click("hud.pause",()=>panel=="pause");
            yield return Click("pause.home",()=>!playing&&panel=="main");
            Debug.Log("YUGEN QA COMPLETE");
            Application.Quit(previewFailed ? 1 : 0);
        }

        IEnumerator CheckPhotoCapture()
        {
            world.timeMode = 2;
            world.ApplyTime();
            yield return new WaitForSecondsRealtime(.4f);
            previewPhotoFolder = Path.Combine(previewDirectory, "CapturedPhotos");
            Directory.CreateDirectory(previewPhotoFolder);
            int initial = Directory.GetFiles(previewPhotoFolder, "*.png").Length;
            yield return Snapshot("PhotoMode_WithControls");
            float previousScale = Time.timeScale;
            Time.timeScale = 0;
            yield return Click("photo.capture", () => photoSaving);
            PhotoCheck(!RequestPhoto(), "A busy capture rejects a duplicate");
            yield return WaitForPhoto();
            Time.timeScale = previousScale;
            string[] first = Directory.GetFiles(previewPhotoFolder, "*.png");
            PhotoCheck(photoStatus == PhotoSuccess && first.Length == initial + 1,
                "Photo button saves one PNG and displays success at time scale zero");
            PhotoCheck(photo && !photoFrameHidden && !photoSaving, "Photo mode controls return after saving");

            yield return Click("photo.capture", () => photoSaving);
            yield return WaitForPhoto();
            string[] second = Directory.GetFiles(previewPhotoFolder, "*.png");
            PhotoCheck(photoStatus == PhotoSuccess && second.Length == initial + 2 &&
                second.Except(first).Count() == 1, "Consecutive captures create distinct files");

            string blocked = Path.Combine(previewDirectory, "PhotoBlockedPath");
            File.WriteAllText(blocked, "A file occupies the intended folder");
            previewPhotoFolder = blocked;
            yield return Click("photo.capture", () => photoSaving);
            yield return WaitForPhoto();
            PhotoCheck(photoStatus == PhotoFailure && photoLocation == null &&
                photo && !photoSaving && !photoFrameHidden, "Write failure displays failure and restores controls");
            PhotoCheck(File.ReadAllText(blocked) == "A file occupies the intended folder" &&
                Directory.GetFiles(Path.Combine(previewDirectory, "CapturedPhotos"), "*.partial").Length == 0,
                "No partial PNG or replacement of the blocked path");
            previewPhotoFolder = null;
        }

        IEnumerator WaitForPhoto()
        {
            float deadline = Time.realtimeSinceStartup + 12;
            while (photoSaving && Time.realtimeSinceStartup < deadline) yield return null;
        }

        void PhotoCheck(bool condition, string name)
        {
            if (condition) Debug.Log("YUGEN PHOTO PASS: " + name);
            else { previewFailed = true; Debug.LogError("YUGEN PHOTO FAIL: " + name); }
        }

        IEnumerator Click(string id,Func<bool> result)
        {
            previewAction=id;
            yield return new WaitForEndOfFrame();
            UiCheck(previewAction==null&&result(),id);
            previewAction=null;
            yield return null;
        }

        void UiCheck(bool condition,string check)
        {
            if(condition) Debug.Log("YUGEN UI PASS: "+check);
            else { previewFailed=true;Debug.LogError("YUGEN UI FAIL: "+check); }
        }

        void RayCheck(bool condition, string check)
        {
            if (condition) Debug.Log("YUGEN RAY PASS: " + check);
            else { previewFailed = true; Debug.LogError("YUGEN RAY FAIL: " + check); }
        }

        bool previewFailed;

        void Check(bool condition, string check)
        {
            if (!condition) previewFailed = true;
            if (condition) Debug.Log("YUGEN QA PASS: " + check);
            else Debug.LogError("YUGEN QA FAIL: " + check);
        }

        IEnumerator Snapshot(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(previewDirectory, name + ".png"), image.EncodeToPNG());
            Destroy(image);
        }
    }
}



