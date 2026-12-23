using UnityEngine;

namespace YugenMura
{
    public sealed class VillageWorld : MonoBehaviour
    {
        public const float Size = 220;
        public static readonly string[] Places = {
            "Entrance Gate", "Village Street", "Traditional House", "Sakura Garden",
            "Shrine Courtyard", "Fuji Viewpoint", "Red Bridge"
        };
        public static readonly Vector2[] Sites = {
            new(106, 27), new(106, 62), new(84, 78), new(143, 79),
            new(103, 152), new(56, 132), new(106, 113)
        };
        public int generatedRevision;
        public Terrain terrain;
        public Light sun;
        public Material sky;
        public Material water;
        public Material windows;
        public GameObject stars;
        public Transform moon;
        public Transform[] anchors;
        public Light[] eveningLights;
        public float cycleSeconds = 660;
        public float hour = .32f;
        public int timeMode;
        public static readonly float[] Hours = { .24f, .43f, .65f, .91f };
        static readonly Color[] Skies = { Hex(0x6E9ABA), Hex(0x4C8CB9), Hex(0x8B7D9C), Hex(0x202E50) };
        static readonly Color[] Horizons = { Hex(0xEED8CC), Hex(0xB9D7E5), Hex(0xFFB47D), Hex(0x536891) };
        static readonly Color[] Lights = { Hex(0xFFE0BD), Hex(0xFFF4E6), Hex(0xFFBA79), Hex(0xACBDFF) };
        static readonly float[] Elevations = { 24, 52, 13, 29 };
        static readonly float[] Bearings = { 131, 158, 249, 320 };
        static readonly float[] Intensities = { 1.26f, 1.35f, 1.30f, .48f };

        public static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        public static float River(float x) => 117 + Mathf.Sin(x * .041f) * 4.2f;
        public static readonly Vector2 Pond = new(157, 90);
        public static float PondDistance(float x, float z) => Vector2.Distance(new(x, (z - Pond.y) * 1.4f + Pond.y), Pond);
        public static float Height(float x, float z)
        {
            float softHills = 4 + 1.25f * Mathf.PerlinNoise(x * .033f, z * .031f)
                + 2.6f * Mathf.PerlinNoise(43 + x * .011f, 22 + z * .014f);
            float outside = Mathf.Max(Mathf.SmoothStep(0,1,Mathf.InverseLerp(73,19,x)),
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(157,209,x)));
            float separation = Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,16,PathDistance(x,z)));
            float rollingHills = outside * separation * (Mathf.PerlinNoise(83+x*.032f,52+z*.029f)-.33f)*7.4f;
            float viewpoint = 10 * Mathf.Exp(-((x - 54) * (x - 54) + (z - 135) * (z - 135)) / 660);
            float edges = Mathf.SmoothStep(3.5f, 0, Mathf.Min(x, z, Size - x, Size - z) / 28);
            float river = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(3.1f, 8, Mathf.Abs(z - River(x))));
            float pond = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(9, 15, PondDistance(x, z)));
            return Mathf.Lerp(softHills + rollingHills + viewpoint + edges, 2.6f, Mathf.Max(river, pond));
        }

        public static float PathDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float nearest = 1000;
            nearest = Mathf.Min(nearest, Segment(p, Sites[0], Sites[3]), Segment(p, Sites[1], Sites[2]),
                Segment(p, Sites[0], Sites[1]), Segment(p, Sites[1], Sites[6]),
                Segment(p, Sites[6], Sites[4]), Segment(p, Sites[4], Sites[5]),
                Segment(p, Sites[3], Sites[6]), Segment(p, Sites[5], new(62, 148)));
            return nearest;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b) =>
            Vector2.Distance(p, a + (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude));

        void OnEnable() => ApplyTime();
        void Update()
        {
            if (timeMode == 0) hour = Mathf.Repeat(hour + Time.deltaTime / Mathf.Max(1, cycleSeconds), 1);
            else hour = Mathf.Repeat(hour + Mathf.Clamp(Mathf.DeltaAngle(hour * 360, Hours[timeMode - 1] * 360),
                -90 * Time.deltaTime, 90 * Time.deltaTime) / 360, 1);
            ApplyTime();
        }

        public void ApplyTime()
        {
            if (!sun || !sky) return;
            int a = 3, b = 0;
            float start = Hours[3], end = 1 + Hours[0], now = hour < Hours[0] ? hour + 1 : hour;
            for (int i = 0; i < 3; i++)
            {
                if (hour < Hours[i] || hour >= Hours[i + 1]) continue;
                a = i;
                b = i + 1;
                start = Hours[a];
                end = Hours[b];
                now = hour;
                break;
            }
            float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, now));
            Color horizon = Color.Lerp(Horizons[a], Horizons[b], blend);
            float night = Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(Mathf.DeltaAngle(hour * 360, 328)) / 82);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(Elevations[a], Elevations[b], blend),
                Mathf.LerpAngle(Bearings[a],Bearings[b],blend),0);
            sun.color = Color.Lerp(Lights[a], Lights[b], blend);
            sun.intensity = Mathf.Lerp(Intensities[a], Intensities[b], blend);
            RenderSettings.skybox = sky;
            sky.SetColor("_SkyTint", Color.Lerp(Skies[a], Skies[b], blend));
            sky.SetColor("_GroundColor", horizon);
            sky.SetFloat("_Exposure", Mathf.Lerp(1.04f, .74f, night));
            sky.SetFloat("_Night",night);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Hex(0xABBACC), Hex(0x7A91BE), night);
            RenderSettings.ambientEquatorColor = Color.Lerp(Hex(0xB4A78D), Hex(0x655D75), night);
            RenderSettings.ambientGroundColor = Color.Lerp(Hex(0x5E6545), Hex(0x4C4B5F), night);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = Mathf.Lerp(.00132f, .00224f, night);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(horizon, Hex(0xA2BDCD), .36f), Hex(0x535F7E), night);
            if (windows) windows.SetColor("_EmissionColor", Hex(0xEAC37D) * (night * 1.32f));
            if (water)
            {
                water.SetColor("_BaseColor", Color.Lerp(Hex(0x367C70), Hex(0x30466D), night));
                water.SetColor("_ReflectionTint",Color.Lerp(horizon,Hex(0x778FB9),night));
            }
            if (eveningLights != null)
                foreach (var lamp in eveningLights) if (lamp) lamp.intensity = 2.35f * night;
            if (stars) stars.SetActive(night > .52f);
            if (moon) moon.gameObject.SetActive(night > .28f);
            Night = night;
        }

        public float Night { get; private set; }
    }
}



