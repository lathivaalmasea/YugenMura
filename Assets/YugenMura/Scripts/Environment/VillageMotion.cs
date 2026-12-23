using UnityEngine;

namespace YugenMura
{
    public sealed class VillageMotion : MonoBehaviour
    {
        public float speed = .28f, phase, radius = 5;
        public Vector3 center;
        public bool koi;
        public Material surface;

        void Update()
        {
            float t = Time.time * speed + phase;
            if (koi)
            {
                float a = t + .16f * Mathf.Sin(t * .6f);
                transform.localPosition = center + new Vector3(Mathf.Cos(a) * radius, .05f * Mathf.Sin(a * 3), Mathf.Sin(a) * radius * .68f);
                transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0, .68f * Mathf.Cos(a)));
            }
            else if (surface) surface.SetFloat("_Flow", t);
        }
    }
}

