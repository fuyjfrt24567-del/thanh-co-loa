using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Làm môi trường "sống": cây đung đưa theo gió, cờ bay, đuốc lửa lập loè, mây trôi, chim bay lượn, thuyền nhấp nhô.
    /// Một component duy nhất cập nhật tất cả (rẻ hơn nhiều so với mỗi vật một script).
    /// </summary>
    public class Ambience : MonoBehaviour
    {
        public static Ambience Instance { get; private set; }

        struct Sway { public Transform t; public Quaternion rest; public float phase, amp, speed; }
        struct Flame { public Transform t; public Vector3 scale; public Light light; public float baseIntensity, phase; }
        struct Cloud { public Transform t; public float speed; }
        struct Bird { public Transform t, wingL, wingR; public Vector3 center; public float radius, height, speed, phase; }
        struct Bob { public Transform t; public Vector3 rest; public float phase; }

        readonly List<Sway> sways = new();
        readonly List<Flame> flames = new();
        readonly List<Cloud> clouds = new();
        readonly List<Bird> birds = new();
        readonly List<Bob> bobs = new();
        float cloudWrap = 160f;
        Vector3 cloudCenter;

        public static Ambience Ensure(Transform parent)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Ambience");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<Ambience>();
            return Instance;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------ Đăng ký
        public static void AddSway(Transform t, float amp, float speed)
        {
            if (!Instance || !t) return;
            Instance.sways.Add(new Sway { t = t, rest = t.localRotation, amp = amp, speed = speed, phase = t.position.x * 0.13f + t.position.z * 0.07f });
        }

        public static void AddFlame(Transform t, Light light)
        {
            if (!Instance || !t) return;
            Instance.flames.Add(new Flame { t = t, scale = t.localScale, light = light, baseIntensity = light ? light.intensity : 0, phase = Random.value * 10f });
        }

        public static void AddCloud(Transform t, float speed) { if (Instance && t) Instance.clouds.Add(new Cloud { t = t, speed = speed }); }

        public static void SetCloudArea(Vector3 center, float halfSize)
        {
            if (!Instance) return;
            Instance.cloudCenter = center;
            Instance.cloudWrap = halfSize;
        }

        public static void AddBird(Transform t, Transform wingL, Transform wingR, Vector3 center, float radius, float height, float speed)
        {
            if (Instance && t) Instance.birds.Add(new Bird { t = t, wingL = wingL, wingR = wingR, center = center, radius = radius, height = height, speed = speed, phase = Random.value * Mathf.PI * 2 });
        }

        public static void AddBob(Transform t) { if (Instance && t) Instance.bobs.Add(new Bob { t = t, rest = t.localPosition, phase = Random.value * 10f }); }

        /// <summary>Ghi lại trạng thái gốc sau khi các nút được chuyển sang cha khác.</summary>
        public void Rebase()
        {
            for (int i = 0; i < sways.Count; i++) { var s = sways[i]; if (s.t) { s.rest = s.t.localRotation; sways[i] = s; } }
            for (int i = 0; i < flames.Count; i++) { var f = flames[i]; if (f.t) { f.scale = f.t.localScale; flames[i] = f; } }
            for (int i = 0; i < bobs.Count; i++) { var b = bobs[i]; if (b.t) { b.rest = b.t.localPosition; bobs[i] = b; } }
        }

        // ------------------------------------------------------------ Cập nhật
        void Update()
        {
            float time = Time.time, dt = Time.deltaTime;
            // gió thổi theo từng đợt (gust) để chuyển động không đều đều
            float gust = 0.75f + 0.25f * Mathf.Sin(time * 0.37f) + 0.15f * Mathf.Sin(time * 1.13f);

            for (int i = 0; i < sways.Count; i++)
            {
                var s = sways[i];
                if (!s.t) continue;
                float a = Mathf.Sin(time * s.speed + s.phase) * s.amp * gust;
                float b = Mathf.Sin(time * s.speed * 0.73f + s.phase * 1.7f) * s.amp * 0.5f * gust;
                s.t.localRotation = s.rest * Quaternion.Euler(a, 0, b);
            }

            for (int i = 0; i < flames.Count; i++)
            {
                var f = flames[i];
                if (!f.t) continue;
                float n = Mathf.PerlinNoise(time * 6f, f.phase);
                f.t.localScale = new Vector3(f.scale.x * (0.85f + 0.3f * n), f.scale.y * (0.8f + 0.45f * Mathf.PerlinNoise(f.phase, time * 7f)), f.scale.z * (0.85f + 0.3f * n));
                if (f.light) f.light.intensity = f.baseIntensity * (0.75f + 0.5f * n);
            }

            for (int i = 0; i < clouds.Count; i++)
            {
                var c = clouds[i];
                if (!c.t) continue;
                var p = c.t.position;
                p.x += c.speed * dt;
                if (p.x > cloudCenter.x + cloudWrap) p.x -= cloudWrap * 2f;
                c.t.position = p;
            }

            for (int i = 0; i < birds.Count; i++)
            {
                var b = birds[i];
                if (!b.t) continue;
                float ang = b.phase + time * b.speed / b.radius;
                var pos = b.center + new Vector3(Mathf.Cos(ang) * b.radius, b.height + Mathf.Sin(time * 0.6f + b.phase) * 1.5f, Mathf.Sin(ang) * b.radius * 0.7f);
                var dir = pos - b.t.position;
                b.t.position = pos;
                if (dir.sqrMagnitude > 0.0001f) b.t.rotation = Quaternion.LookRotation(dir, Vector3.up);
                float flap = Mathf.Sin(time * 9f + b.phase * 3f) * 35f;
                if (b.wingL) b.wingL.localRotation = Quaternion.Euler(0, 0, flap);
                if (b.wingR) b.wingR.localRotation = Quaternion.Euler(0, 0, -flap);
            }

            for (int i = 0; i < bobs.Count; i++)
            {
                var o = bobs[i];
                if (!o.t) continue;
                o.t.localPosition = o.rest + Vector3.up * Mathf.Sin(time * 1.3f + o.phase) * 0.06f;
                o.t.localRotation = Quaternion.Euler(Mathf.Sin(time * 1.1f + o.phase) * 2.5f, o.t.localEulerAngles.y, Mathf.Sin(time * 0.9f + o.phase * 2f) * 3f);
            }
        }
    }
}
