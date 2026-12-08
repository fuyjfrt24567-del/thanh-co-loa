using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace CoLoa
{
    /// <summary>
    /// Hiệu ứng hình ảnh. Mỗi loại hiệu ứng dùng MỘT ParticleSystem và gọi Emit() tại vị trí cần
    /// (không Instantiate/Destroy mỗi lần → tiết kiệm bộ nhớ). Chữ nổi và vòng sóng dùng ObjectPool.
    /// </summary>
    public class Vfx : MonoBehaviour
    {
        public static Vfx Instance { get; private set; }

        ParticleSystem sparks, dust, burst, confetti, smoke;
        ObjectPool<TextMeshPro> textPool;
        ObjectPool<Transform> ringPool;
        TMP_FontAsset font;

        public static Vfx Create(Transform parent)
        {
            var go = new GameObject("VFX");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<Vfx>();
            Instance.Build();
            return Instance;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Build()
        {
            font = UIFactory.Font;
            sparks = MakeSystem("Sparks", 0.35f, 0.12f, 4f, 0.6f);
            dust = MakeSystem("Dust", 0.7f, 0.45f, 1.6f, 0.15f);
            burst = MakeSystem("Burst", 0.5f, 0.2f, 3f, 0.8f);
            confetti = MakeSystem("Confetti", 1.4f, 0.22f, 7f, 1.2f);
            smoke = MakeSystem("Smoke", 1.1f, 0.9f, 0.8f, -0.05f);

            textPool = new ObjectPool<TextMeshPro>(() =>
            {
                var go = new GameObject("FloatText");
                go.transform.SetParent(transform, false);
                var t = go.AddComponent<TextMeshPro>();
                t.font = font;
                t.fontSize = 5f;
                t.fontStyle = FontStyles.Bold;
                t.alignment = TextAlignmentOptions.Center;
                t.outlineWidth = 0.2f;
                t.outlineColor = Palette.Shadow;
                t.rectTransform.sizeDelta = new Vector2(6, 2);
                return t;
            }, t => t.gameObject.SetActive(true), t => t.gameObject.SetActive(false), t => { if (t) Destroy(t.gameObject); }, false, 16, 64);

            ringPool = new ObjectPool<Transform>(() =>
            {
                var go = ModelFactory.Part(transform, Shape.Ring, Vector3.zero, Vector3.one, Vector3.zero, Mats.Unlit(Palette.WithAlpha(Palette.Gold, 0.7f)), "Shockwave");
                return go.transform;
            }, t => t.gameObject.SetActive(true), t => t.gameObject.SetActive(false), t => { if (t) Destroy(t.gameObject); }, false, 8, 32);
        }

        ParticleSystem MakeSystem(string name, float lifetime, float size, float speed, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mats.Particle();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, int count, Color color, float sizeMul = 1f)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams
            {
                position = pos,
                applyShapeToPosition = true,
                startColor = color,
            };
            if (sizeMul != 1f) ep.startSize = ps.main.startSize.constantMax * sizeMul;
            ps.Emit(ep, count);
        }

        // ------------------------------------------------------------ API dùng trong gameplay
        public static void Hit(Vector3 pos, Color c) { if (Instance) Emit(Instance.sparks, pos, 5, c); }
        public static void Death(Vector3 pos, Color c, bool big = false)
        {
            if (!Instance) return;
            Emit(Instance.burst, pos + Vector3.up * 0.6f, big ? 40 : 12, c, big ? 1.6f : 1f);
            Emit(Instance.dust, pos, big ? 16 : 6, Palette.PathDark);
        }
        public static void Explosion(Vector3 pos, float radius)
        {
            if (!Instance) return;
            Emit(Instance.dust, pos, 18, Palette.PathDark, radius * 0.6f);
            Emit(Instance.sparks, pos + Vector3.up * 0.3f, 14, Palette.Gold);
            Emit(Instance.smoke, pos + Vector3.up * 0.4f, 5, Palette.WithAlpha(Palette.Stone, 0.7f));
        }
        public static void BuildDust(Vector3 pos)
        {
            if (!Instance) return;
            Emit(Instance.dust, pos, 22, Palette.Path, 1.4f);
            Emit(Instance.burst, pos + Vector3.up, 10, Palette.Gold);
        }
        public static void Coins(Vector3 pos) { if (Instance) Emit(Instance.burst, pos + Vector3.up * 1.2f, 8, Palette.Gold, 0.7f); }
        public static void Confetti(Vector3 pos)
        {
            if (!Instance) return;
            Emit(Instance.confetti, pos, 20, Palette.Gold);
            Emit(Instance.confetti, pos, 15, Palette.Roof);
            Emit(Instance.confetti, pos, 15, Palette.Jade);
        }
        public static void CastleSmoke(Vector3 pos) { if (Instance) Emit(Instance.smoke, pos + Vector3.up * 2f, 8, Palette.WithAlpha(Palette.Shadow, 0.6f)); }

        /// <summary>Chữ nổi bay lên rồi mờ dần (vd: "+7" vàng khi hạ địch).</summary>
        public static void FloatText(Vector3 pos, string text, Color color, float scale = 1f)
        {
            if (!Instance) return;
            Instance.StartCoroutine(Instance.FloatRoutine(pos, text, color, scale));
        }

        IEnumerator FloatRoutine(Vector3 pos, string text, Color color, float scale)
        {
            var t = textPool.Get();
            t.text = text;
            t.color = color;
            var cam = Camera.main;
            float dur = 0.8f;
            for (float e = 0; e < dur; e += Time.deltaTime)
            {
                float k = e / dur;
                t.transform.position = pos + Vector3.up * (1.6f + Ease.OutCubic(k) * 1.2f);
                if (cam) t.transform.rotation = cam.transform.rotation;
                float pop = k < 0.15f ? Ease.OutBack(k / 0.15f) : 1f;
                t.transform.localScale = Vector3.one * scale * pop;
                t.alpha = 1f - Mathf.Clamp01((k - 0.6f) / 0.4f);
                yield return null;
            }
            textPool.Release(t);
        }

        /// <summary>Vòng sóng lan toả trên mặt đất (tiếng trống đồng, đá rơi).</summary>
        public static void Shockwave(Vector3 pos, float radius, float duration = 0.45f)
        {
            if (!Instance) return;
            Instance.StartCoroutine(Instance.RingRoutine(pos, radius, duration));
        }

        IEnumerator RingRoutine(Vector3 pos, float radius, float duration)
        {
            var r = ringPool.Get();
            r.position = pos + Vector3.up * 0.08f;
            for (float e = 0; e < duration; e += Time.deltaTime)
            {
                float k = Ease.OutCubic(e / duration);
                r.localScale = new Vector3(radius * k, 1, radius * k);
                yield return null;
            }
            ringPool.Release(r);
        }
    }
}
