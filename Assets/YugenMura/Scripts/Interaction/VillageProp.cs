using UnityEngine;

namespace YugenMura
{
    public sealed class VillageProp : MonoBehaviour
    {
        public enum Kind { Shoji, Lantern, Bell, Tea }
        public Kind kind;
        public Transform movingPart;
        public Vector3 travel;
        public Renderer glow;
        public VillageWorld world;
        bool active;
        bool manual;
        float activated = -10;
        Vector3 rest;
        Quaternion restRotation;
        MaterialPropertyBlock properties;
        public string Label => kind switch {
            Kind.Shoji => active ? "Tutup pintu shoji" : "Buka pintu shoji",
            Kind.Lantern => "Ubah cahaya lentera",
            Kind.Bell => "Bunyikan lonceng kuil",
            _ => "Amati perangkat teh"
        };
        void Awake()
        {
            if (!movingPart) movingPart = transform;
            rest = movingPart.localPosition;
            restRotation = movingPart.localRotation;
            properties = new MaterialPropertyBlock();
        }
        public void Use(VillagePlayer player) => Use(player.PlaySound, player.Message);

        public void Use(System.Action<float, float, float> play, System.Action<string> message)
        {
            if (kind == Kind.Bell && Time.time - activated < 2.4f) return;
            if (kind == Kind.Lantern && !manual) active = world.Night > .4f;
            active = !active;
            manual = true;
            activated = Time.time;
            play(kind == Kind.Bell ? 185 : kind == Kind.Shoji ? 105 : 440,
                kind == Kind.Bell ? 1.9f : .2f, kind == Kind.Bell ? .34f : .18f);
            if (kind == Kind.Tea) message("Perangkat teh  /  Teko dan cangkir keramik untuk menikmati sencha.");
        }
        void Update()
        {
            if (kind == Kind.Shoji)
                movingPart.localPosition = Vector3.MoveTowards(movingPart.localPosition, rest + (active ? travel : Vector3.zero), Time.deltaTime * 2.3f);
            if (kind == Kind.Bell)
            {
                float t = Time.time - activated;
                movingPart.localRotation = restRotation * Quaternion.Euler(Mathf.Sin(t * 13) * 24 * Mathf.Clamp01(1 - t / 2.3f), 0, 0);
            }
            if (kind == Kind.Lantern && glow)
            {
                properties.SetColor("_EmissionColor", VillageWorld.Hex(0xFFB361) * (manual ? (active ? 2.4f : 0) : world.Night * 2.4f));
                glow.SetPropertyBlock(properties);
            }
        }
    }
}


