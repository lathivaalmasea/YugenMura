using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

namespace YugenMura
{
    public sealed class VillageXrFeedback : MonoBehaviour
    {
        TextMesh label;
        float until;
        XRManagerSettings manager;

        IEnumerator Start()
        {
            var note = new GameObject("XR interaction caption");
            note.transform.SetParent(transform, false);
            note.transform.localPosition = new Vector3(0, -.24f, 1.45f);
            label = note.AddComponent<TextMesh>();
            label.alignment = TextAlignment.Center;
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 36;
            label.characterSize = .021f;
            label.color = VillageWorld.Hex(0xF4EBDC);
            if (Application.isEditor) yield break;
            manager = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if (!manager)
            {
                Message("OpenXR belum dikonfigurasi.");
                yield break;
            }
            yield return manager.InitializeLoader();
            if (manager.activeLoader) manager.StartSubsystems();
            else Message("Headset atau runtime OpenXR tidak tersedia.");
        }

        void OnDestroy()
        {
            if (!manager || !manager.isInitializationComplete) return;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }

        public void Sound(float frequency, float duration, float gain)
        {
            var clip = VillagePlayer.Tone(frequency, duration);
            AudioSource.PlayClipAtPoint(clip, transform.position + transform.forward, gain);
            Destroy(clip, duration + .1f);
        }
        public void Message(string text) { label.text = text; until = Time.time + 3; }
        void Update() { if (label && Time.time >= until && label.text.Length > 0) label.text = ""; }
    }
}

