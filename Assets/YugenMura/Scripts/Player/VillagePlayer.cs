using System.Collections;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace YugenMura
{
    [RequireComponent(typeof(CharacterController), typeof(AudioSource))]
    public sealed partial class VillagePlayer : MonoBehaviour
    {
        public VillageWorld world;
        public Camera eyes;
        public Transform menuCamera;
        public LineRenderer ray;
        public LineRenderer ring;
        public ParticleSystem arrival;
        public Font serif, sans;
        public bool startInExploration;
        public int groundLayer;
        public int bridgeLayer;
        public int waterLayer;
        public int walkableLayer;
        CharacterController body;
        AudioSource speaker;
        AudioClip arrivalTone;
        int viewMask;
        readonly Vector3[] landingRing = new Vector3[40];
        readonly Vector3[] rayPoints = new Vector3[2];
        readonly Vector2[] circlePoints = new Vector2[40];
        Collider sampledFloor;
        Vector3 sampledPoint, sampledNormal;
        float sampleExpiry;
        bool sampledClear, hasAimColor, lastAimValid;
        string measuredPrompt;
        float measuredPromptWidth;
        static readonly ProfilerMarker AimStartMarker = new("Yugen.Teleport.AimStart");
        static readonly ProfilerMarker RayMarker = new("Yugen.Teleport.Raycast");
        static readonly ProfilerMarker ClearanceMarker = new("Yugen.Teleport.Clearance");
        static readonly ProfilerMarker IndicatorMarker = new("Yugen.Teleport.Indicator");
        static readonly ProfilerMarker ConfirmMarker = new("Yugen.Teleport.Confirm");
        static readonly ProfilerMarker MoveMarker = new("Yugen.Teleport.RelocateAndEffects");
        static readonly ProfilerMarker TouchMarker = new("Yugen.Touch.Controls");
        VillageProp nearby;
        string panel = "main", back = "main", notice = "";
        float noticeUntil, yaw, pitch, vertical, fade;
        bool playing, aiming, valid, moving, photo, cursorMode;
        Vector3 target;
        int targetAnchor, activeSite;
        float sensitivity, volume, effects;
        int quality;
        int stickId = -1, lookId = -1;
        Vector2 stickOrigin, stick;
        bool mobile => Application.isMobilePlatform;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            speaker = GetComponent<AudioSource>();
            arrivalTone = Tone(535, .34f);
            viewMask = Physics.DefaultRaycastLayers & ~(1 << gameObject.layer);
            ring.positionCount = landingRing.Length;
            for (int i = 0; i < circlePoints.Length; i++)
            {
                float angle = i * Mathf.PI * 2 / circlePoints.Length;
                circlePoints[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            sensitivity = PlayerPrefs.GetFloat("Sensitivity", 1);
            volume = PlayerPrefs.GetFloat("Master", .8f);
            effects = PlayerPrefs.GetFloat("Effects", .8f);
            world.timeMode = Mathf.Clamp(PlayerPrefs.GetInt("Time", 0), 0, 4);
            SetQuality(PlayerPrefs.GetInt("Quality", mobile ? 0 : 2));
            Show("main");
        }

        void Show(string next)
        {
            panel = next;
            ResetPresentationFocus();
            stickId = lookId = -1;
            stick = Vector2.zero;
            cursorMode = false;
            UpdateCursor();
            if (next.Length != 0)
            {
                CancelAim();
            }
        }

        void UpdateCursor()
        {
            bool locked = playing && panel.Length == 0 && !mobile && !cursorMode && !photo;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void StartExploring()
        {
            playing = true;
            activeSite = 0;
            photo = false;
            Place(world.anchors[0].position, world.anchors[0].eulerAngles.y);
            Show("");
        }

        void Place(Vector3 p, float facing)
        {
            body.enabled = false;
            transform.position = p + Vector3.up * .06f;
            yaw = facing;
            pitch = 0;
            vertical = 0;
            body.enabled = true;
            SetLook();
        }

        void SetLook()
        {
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            eyes.transform.localPosition = new Vector3(0, 1.57f, 0);
            eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        void Start()
        {
            QueuePreview();
            if (startInExploration && !automation) StartExploring();
        }

        void Begin()
        {
            if (!automation && UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/YugenMura/Scenes/YugenMura.unity") >= 0)
                UnityEngine.SceneManagement.SceneManager.LoadScene("YugenMura");
            else StartExploring();
        }

        void ReturnToMain()
        {
            if (!automation && UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/YugenMura/Scenes/MainMenu.unity") >= 0)
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            else { playing = false; Show("main"); }
        }

        void Update()
        {
            if (automation && playing && !testControls) return;
            if (photoSaving) return;
            Keyboard keys = Keyboard.current;
            if (!playing)
            {
                if(keys != null && keys.escapeKey.wasPressedThisFrame && panel != "main") ClosePresentation();
                eyes.transform.SetPositionAndRotation(menuCamera.position, menuCamera.rotation);
                return;
            }
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                if(photo) { photo=false; UpdateCursor(); }
                else if(panel.Length==0) Show("pause");
                else ClosePresentation();
            }
            if (panel.Length != 0 || moving || photo) return;
            if (!mobile && keys != null && keys.tabKey.wasPressedThisFrame)
            {
                cursorMode = !cursorMode;
                UpdateCursor();
            }
            if (keys != null && keys.mKey.wasPressedThisFrame) { Open("destinations"); return; }
            if (keys != null && keys.yKey.wasPressedThisFrame) { Open("time"); return; }
            Vector2 movement = Vector2.zero;
            if (mobile) movement = TouchControls();
            else
            {
                if (keys != null)
                {
                    movement.x = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
                    movement.y = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
                    if (keys.tKey.wasPressedThisFrame) { if (aiming) CancelAim(); else BeginAim(); }
                    if (keys.f12Key.wasPressedThisFrame) { CancelAim(); photo=true; UpdateCursor(); }
                }
                if (!cursorMode && Mouse.current != null) Look(Mouse.current.delta.ReadValue(), .12f);
            }
            SetLook();
            vertical = body.isGrounded && vertical < 0 ? -2 : vertical - 22 * Time.deltaTime;
            float speed = !mobile && keys != null && keys.leftShiftKey.isPressed ? 7 : 4.2f;
            Vector3 walk = transform.rotation * new Vector3(movement.x, 0, movement.y);
            body.Move((Vector3.ClampMagnitude(walk, 1) * speed + Vector3.up * vertical) * Time.deltaTime);
            Vector3 p = transform.position;
            if (p.y < 0 || p.x < 1 || p.z < 1 || p.x > VillageWorld.Size - 1 || p.z > VillageWorld.Size - 1)
                Place(world.anchors[activeSite].position, world.anchors[activeSite].eulerAngles.y);
            float closest = float.PositiveInfinity;
            for (int i = 0; i < world.anchors.Length; i++)
            {
                float distance = (p - world.anchors[i].position).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                activeSite = i;
            }
            var viewRay = new Ray(eyes.transform.position, eyes.transform.forward);
            nearby = Physics.Raycast(viewRay, out RaycastHit prop, 4, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore)
                ? prop.collider.GetComponentInParent<VillageProp>() : null;
            if (keys != null && keys.eKey.wasPressedThisFrame && nearby) nearby.Use(this);
            if (aiming) UpdateAim(viewRay);
            if (!mobile && !cursorMode && aiming && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ConfirmRay();
        }

        void Look(Vector2 delta, float amount)
        {
            yaw += delta.x * sensitivity * amount;
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity * amount, -80, 80);
        }

        Vector2 TouchControls()
        {
            using var measure = TouchMarker.Auto();
            var screen = Touchscreen.current;
            if (screen == null)
            {
                ClearTouchOwners();
                return Vector2.zero;
            }
            Rect area = Screen.safeArea;
            float scale = Mathf.Max(.1f, Mathf.Min(area.width / 1000, area.height / 520));
            bool hasStick = false, hasLook = false;
            foreach (var touch in screen.touches)
            {
                int id = touch.touchId.ReadValue();
                var phase = touch.phase.ReadValue();
                var p = touch.position.ReadValue();
                if (phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    Vector2 local = new(p.x - area.xMin, area.yMax - p.y);
                    if (IsTouchHudZone(local,area.size,scale)) continue;
                    if (local.x < area.width * .44f && stickId == -1) { stickId = id; stickOrigin = p; }
                    else if (lookId == -1) lookId = id;
                }
                if (phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    if (id == stickId) { stickId = -1; stick = Vector2.zero; }
                    if (id == lookId) lookId = -1;
                    continue;
                }
                if (!touch.press.isPressed) continue;
                if (id == stickId)
                {
                    hasStick = true;
                    stick = Vector2.ClampMagnitude((p - stickOrigin) / (area.height * .115f), 1);
                }
                if (id == lookId)
                {
                    hasLook = true;
                    Look(touch.delta.ReadValue(), 108f / area.height);
                }
            }
            if (!hasStick) { stickId = -1; stick = Vector2.zero; }
            if (!hasLook) lookId = -1;
            return stick;
        }

        static bool IsTouchHudZone(Vector2 point,Vector2 viewport,float scale) =>
            point.y < 112 * scale || (point.x > viewport.x - 200 * scale && point.y > viewport.y - 170 * scale);

        void ClearTouchOwners()
        {
            stickId = lookId = -1;
            stick = Vector2.zero;
        }

        public bool IsSafe(Vector3 p, float slope, int layer) =>
            ValidLanding(p, slope, layer, body.radius, body.height, groundLayer, bridgeLayer, walkableLayer, gameObject.layer, waterLayer);

        public static bool ValidLanding(Vector3 p, float slope, int layer, float radius, float height,
            int groundLayer, int bridgeLayer, int walkableLayer, int playerLayer, int waterLayer)
        {
            if (layer != groundLayer && layer != bridgeLayer && layer != walkableLayer) return false;
            if (slope > 29 || p.x < 3 || p.z < 3 || p.x > VillageWorld.Size - 3 || p.z > VillageWorld.Size - 3) return false;
            if (layer == groundLayer && (Mathf.Abs(p.z - VillageWorld.River(p.x)) < 4.9f ||
                VillageWorld.PondDistance(p.x, p.z) < 12.5f)) return false;
            int obstacles = ~((1 << playerLayer) | (1 << waterLayer));
            return !Physics.CheckCapsule(p + Vector3.up * (radius + .12f),
                p + Vector3.up * (height - radius + .08f), radius, obstacles, QueryTriggerInteraction.Ignore);
        }

        void BeginAim()
        {
            using var measure = AimStartMarker.Auto();
            aiming = true;
            sampledFloor = null;
            UpdateAim(new Ray(eyes.transform.position, eyes.transform.forward));
        }

        void CancelAim()
        {
            aiming = valid = false;
            targetAnchor = -1;
            sampledFloor = null;
            ray.enabled = ring.enabled = false;
        }

        bool TryAimHit(Ray viewRay,out RaycastHit hit)
        {
            using var measure = RayMarker.Auto();
            return Physics.Raycast(viewRay,out hit,55,viewMask,QueryTriggerInteraction.Ignore);
        }

        bool SafeAimHit(RaycastHit hit,bool reuseClearance)
        {
            int layer = hit.collider.gameObject.layer;
            if (layer != groundLayer && layer != bridgeLayer && layer != walkableLayer)
                return false;
            if (reuseClearance && sampledFloor == hit.collider && Time.unscaledTime < sampleExpiry &&
                (sampledPoint-hit.point).sqrMagnitude < .0121f && Vector3.Dot(sampledNormal,hit.normal) > .9998f)
                return sampledClear;
            using var measure = ClearanceMarker.Auto();
            bool clear = IsSafe(hit.point,Vector3.Angle(hit.normal,Vector3.up),layer);
            if (reuseClearance)
            {
                sampledFloor = hit.collider;
                sampledPoint = hit.point;
                sampledNormal = hit.normal;
                sampledClear = clear;
                sampleExpiry = Time.unscaledTime + .10f;
            }
            return clear;
        }

        int AimAnchor(Vector3 landing)
        {
            for (int i = 0; i < world.anchors.Length; i++)
                if ((world.anchors[i].position - landing).sqrMagnitude < 2.25f) return i;
            return -1;
        }

        void UpdateAim(Ray viewRay)
        {
            if (!aiming) return;
            var found = TryAimHit(viewRay,out RaycastHit hit);
            target = found ? hit.point : viewRay.GetPoint(55);
            valid = found && SafeAimHit(hit,mobile);
            targetAnchor = valid ? AimAnchor(target) : -1;
            if (!found || (sampledFloor && sampledFloor != hit.collider)) sampledFloor = null;

            using var measure = IndicatorMarker.Auto();
            ray.enabled = true;
            ring.enabled = found;
            if (found)
            {
                Vector3 normal = hit.normal;
                Vector3 right = Vector3.Cross(normal,Vector3.forward).normalized;
                if (right.sqrMagnitude < .01f) right = Vector3.right;
                Vector3 forward = Vector3.Cross(right,normal);
                Vector3 center = target + normal * .045f;
                float radius = .45f + .045f*Mathf.Sin(Time.unscaledTime*4);
                for (int i = 0; i < landingRing.Length; i++)
                    landingRing[i] = center + radius*(circlePoints[i].x*right+circlePoints[i].y*forward);
                ring.SetPositions(landingRing);
            }
            if (!hasAimColor || lastAimValid != valid)
            {
                Color color = valid ? VillageWorld.Hex(0x61E9BE) : VillageWorld.Hex(0xF77975);
                ring.startColor = ring.endColor = color;
                ray.startColor = new Color(color.r,color.g,color.b,.19f);
                ray.endColor = new Color(color.r,color.g,color.b,.84f);
                hasAimColor = true;
                lastAimValid = valid;
            }
            rayPoints[0] = viewRay.origin + eyes.transform.TransformVector(new Vector3(.24f,-.21f,.42f));
            rayPoints[1] = target;
            ray.SetPositions(rayPoints);
        }

        void ConfirmRay()
        {
            using var measure = ConfirmMarker.Auto();
            if (moving || photo || panel.Length != 0 || !playing) return;
            if (!aiming) { BeginAim(); return; }
            var viewRay = new Ray(eyes.transform.position,eyes.transform.forward);
            if (!TryAimHit(viewRay,out RaycastHit hit) || !SafeAimHit(hit,false))
            {
                Message("Arahkan ke permukaan yang aman.");
                return;
            }
            int anchor = AimAnchor(hit.point);
            if (anchor >= 0) Go(anchor);
            else StartCoroutine(Teleport(hit.point,yaw,hit));
        }

        void Go(int index)
        {
            if (moving) return;
            var anchor = world.anchors[index];
            if (!Physics.Raycast(anchor.position + Vector3.up, Vector3.down, out RaycastHit hit, 2,
                ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore) ||
                !IsSafe(hit.point, Vector3.Angle(hit.normal, Vector3.up), hit.collider.gameObject.layer))
            { Message("Destinasi belum aman."); return; }
            activeSite = index;
            Show("");
            StartCoroutine(Teleport(hit.point, anchor.eulerAngles.y));
        }

        IEnumerator Teleport(Vector3 p, float facing, RaycastHit? aimedSurface = null)
        {
            moving = true;
            CancelAim();
            ClearTouchOwners();
            while (fade < 1) { fade = Mathf.MoveTowards(fade, 1, Time.unscaledDeltaTime * 6); yield return null; }
            using (MoveMarker.Auto())
            {
                if (!aimedSurface.HasValue || (aimedSurface.Value.collider &&
                    TryAimHit(new Ray(eyes.transform.position,eyes.transform.forward),out RaycastHit current) &&
                    current.collider == aimedSurface.Value.collider &&
                    (current.point - p).sqrMagnitude < .0004f && SafeAimHit(current,false)))
                {
                    Place(p, facing);
                    arrival.transform.position = p + Vector3.up * .15f;
                    arrival.Play();
                    speaker.PlayOneShot(arrivalTone,volume*effects*.23f);
                }
                else Message("Tujuan berubah. Bidik kembali.");
            }
            while (fade > 0) { fade = Mathf.MoveTowards(fade, 0, Time.unscaledDeltaTime * 4); yield return null; }
            moving = false;
        }

        public void Message(string value) { notice = value; noticeUntil = Time.unscaledTime + 3; }

        public void PlaySound(float frequency, float duration, float gain)
        {
            var clip = Tone(frequency, duration);
            speaker.PlayOneShot(clip, volume * effects * gain);
            Destroy(clip, duration + .1f);
        }

        public static AudioClip Tone(float frequency, float duration)
        {
            int count = Mathf.RoundToInt(22050 * duration);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / 22050f;
                float phase = t * frequency * Mathf.PI * 2;
                samples[i] = (Mathf.Sin(phase) + .34f * Mathf.Sin(phase * 2.41f)) * Mathf.Exp(-5 * t / duration) *
                    Mathf.Min(1, t * 240) * .44f;
            }
            var clip = AudioClip.Create("Village tone", count, 1, 22050, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void SetQuality(int value)
        {
            quality = Mathf.Clamp(value, 0, 2);
            QualitySettings.SetQualityLevel(Mathf.Min(quality, QualitySettings.names.Length - 1), true);
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            {
                pipeline.renderScale = quality == 0 ? .8f : quality == 1 ? .95f : 1;
                pipeline.shadowDistance = quality == 0 ? 32 : quality == 1 ? 60 : 95;
            }
            if (world.terrain) world.terrain.heightmapPixelError = quality == 0 ? 9 : quality == 1 ? 6 : 3;
            eyes.GetUniversalAdditionalCameraData().renderPostProcessing = quality > 0;
            Application.targetFrameRate = quality == 0 ? 30 : 60;
        }


    }
}
