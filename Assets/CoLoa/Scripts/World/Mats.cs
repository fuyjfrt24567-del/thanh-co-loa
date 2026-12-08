using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Thư viện vật liệu (material). Tạo bản sao từ các material gốc URP trong Resources/CoLoa/Materials
    /// và lưu cache theo màu để các vật cùng màu dùng chung 1 material (tối ưu batching).
    /// </summary>
    public static class Mats
    {
        static Material litBase, unlitBase, unlitTransparentBase, particleBase, litEmissiveBase;
        static readonly Dictionary<(Color, float, float), Material> litCache = new();
        static readonly Dictionary<Color, Material> unlitCache = new();
        static readonly Dictionary<Color, Material> emissiveCache = new();
        static Material particle;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        static readonly int Metallic = Shader.PropertyToID("_Metallic");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        static void Init()
        {
            if (litBase != null) return;
            litBase = Resources.Load<Material>("CoLoa/Materials/BaseLit");
            unlitBase = Resources.Load<Material>("CoLoa/Materials/BaseUnlit");
            particleBase = Resources.Load<Material>("CoLoa/Materials/BaseParticle");
            litEmissiveBase = Resources.Load<Material>("CoLoa/Materials/BaseLitEmissive");
            unlitTransparentBase = Resources.Load<Material>("CoLoa/Materials/BaseUnlitTransparent");
            if (litBase == null) litBase = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (unlitBase == null) unlitBase = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (litEmissiveBase == null) litEmissiveBase = litBase;
            if (particleBase == null) particleBase = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        }

        /// <summary>Material có chiếu sáng theo màu (cache).</summary>
        public static Material Lit(Color c, float smoothness = 0.12f, float metallic = 0f)
        {
            Init();
            var key = (c, smoothness, metallic);
            if (litCache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(litBase) { name = "Lit_" + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, smoothness);
            m.SetFloat(Metallic, metallic);
            litCache[key] = m;
            return m;
        }

        /// <summary>Material tự phát sáng (đồng thau lấp lánh, lửa...).</summary>
        public static Material Emissive(Color c, float intensity = 2f)
        {
            Init();
            if (emissiveCache.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(litEmissiveBase) { name = "Emit_" + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor(BaseColor, c);
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionColor, c * intensity);
            emissiveCache[c] = m;
            return m;
        }

        /// <summary>Material không chiếu sáng (thanh máu, vòng tầm bắn...).</summary>
        public static Material Unlit(Color c)
        {
            Init();
            if (unlitCache.TryGetValue(c, out var m) && m != null) return m;
            bool transparent = c.a < 0.999f;
            var src = transparent && unlitTransparentBase != null ? unlitTransparentBase : unlitBase;
            m = new Material(src) { name = "Unlit_" + ColorUtility.ToHtmlStringRGB(c) };
            m.SetColor(BaseColor, c);
            if (transparent && unlitTransparentBase == null) MakeTransparent(m);
            unlitCache[c] = m;
            return m;
        }

        /// <summary>Material hạt (particle) dạng chấm tròn mềm, tô màu bằng vertex color.</summary>
        public static Material Particle()
        {
            Init();
            if (particle != null) return particle;
            particle = new Material(particleBase) { name = "Particle_Soft" };
            particle.SetTexture(BaseMap, SoftDot());
            particle.SetColor(BaseColor, Color.white);
            return particle;
        }

        public static void MakeTransparent(Material m)
        {
            // Thiết lập Surface Type = Transparent cho shader URP
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        static Texture2D softDot;
        public static Texture2D SoftDot()
        {
            if (softDot != null) return softDot;
            const int n = 64;
            softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftDot" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            softDot.SetPixels32(px);
            softDot.Apply();
            return softDot;
        }
    }
}
