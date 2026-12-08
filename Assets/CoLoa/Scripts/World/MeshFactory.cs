using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    public enum Shape { Cube, Sphere, Cylinder, Capsule, Quad, Pyramid, Cone, Ring, Disc, ThinRing, Blob, Rock, LowCylinder, LowCone, Gable, Bank }

    /// <summary>Sinh lưới (mesh) thủ tục: kim tự tháp (mái nhà), nón, vòng tròn, đĩa... và cache mesh khối cơ bản.</summary>
    public static class MeshFactory
    {
        static readonly Dictionary<Shape, Mesh> cache = new();
        static readonly Dictionary<(Shape, int), Mesh> variants = new();
        public const int VariantCount = 6;

        /// <summary>Lấy mesh có biến thể (khối méo ngẫu nhiên cố định theo hạt giống) — dùng cho tán cây, đá, mây.</summary>
        public static Mesh Get(Shape shape, int variant)
        {
            if (shape is not (Shape.Blob or Shape.Rock)) return Get(shape);
            variant = ((variant % VariantCount) + VariantCount) % VariantCount;
            if (variants.TryGetValue((shape, variant), out var m) && m != null) return m;
            m = shape == Shape.Blob ? IcoSphere(1, 0.16f, variant * 7919 + 13) : IcoSphere(1, 0.32f, variant * 104729 + 7);
            m.name = shape + "_" + variant;
            variants[(shape, variant)] = m;
            return m;
        }

        public static Mesh Get(Shape shape)
        {
            if (cache.TryGetValue(shape, out var m) && m != null) return m;
            m = shape switch
            {
                Shape.Cube => Builtin(PrimitiveType.Cube),
                Shape.Sphere => Builtin(PrimitiveType.Sphere),
                Shape.Cylinder => Builtin(PrimitiveType.Cylinder),
                Shape.Capsule => Builtin(PrimitiveType.Capsule),
                Shape.Quad => Builtin(PrimitiveType.Quad),
                Shape.Pyramid => Cone(4, 45f),
                Shape.Cone => Cone(10, 0f),
                Shape.Ring => Ring(0.86f, 1f, 64),
                Shape.Disc => Ring(0f, 1f, 48),
                Shape.ThinRing => Ring(0.97f, 1f, 96),
                Shape.Blob => IcoSphere(1, 0.16f, 1),
                Shape.Rock => IcoSphere(1, 0.32f, 2),
                Shape.LowCylinder => Prism(8, 1f),
                Shape.LowCone => Prism(7, 0f),
                Shape.Gable => GableRoof(),
                Shape.Bank => Embankment(),
                _ => Builtin(PrimitiveType.Cube)
            };
            cache[shape] = m;
            return m;
        }

        static Mesh Builtin(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go);
            return mesh;
        }

        /// <summary>Hình nón/chóp có đáy rộng 1 (bán kính 0.5), cao 1, đáy ở y=0. Shading phẳng.</summary>
        static Mesh Cone(int sides, float startAngle)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var apex = new Vector3(0, 1, 0);
            float r = sides == 4 ? 0.7071f : 0.5f; // chóp vuông có cạnh = 1
            for (int i = 0; i < sides; i++)
            {
                float a0 = (startAngle + 360f * i / sides) * Mathf.Deg2Rad;
                float a1 = (startAngle + 360f * (i + 1) / sides) * Mathf.Deg2Rad;
                var p0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r);
                var p1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                int b = verts.Count;
                verts.Add(p0); verts.Add(apex); verts.Add(p1);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                // đáy
                b = verts.Count;
                verts.Add(Vector3.zero); verts.Add(p0); verts.Add(p1);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            }
            var m = new Mesh { name = sides == 4 ? "Pyramid" : "Cone" };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Vòng tròn phẳng (mặt XZ, hướng lên). inner = 0 thì thành đĩa tròn.</summary>
        static Mesh Ring(float inner, float outer, int segments)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();
            for (int i = 0; i <= segments; i++)
            {
                float a = 2f * Mathf.PI * i / segments;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                verts.Add(dir * inner);
                verts.Add(dir * outer);
                uvs.Add(new Vector2((float)i / segments, 0));
                uvs.Add(new Vector2((float)i / segments, 1));
            }
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
            var m = new Mesh { name = inner > 0 ? "Ring" : "Disc" };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ================================================================ Khối low-poly (shading phẳng)
        static Mesh FlatMesh(List<Vector3> tris, string name)
        {
            var m = new Mesh { name = name };
            var idx = new int[tris.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            m.SetVertices(tris);
            m.SetTriangles(idx, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static float Hash01(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }

        /// <summary>Khối cầu đa diện (icosphere) đường kính 1, đỉnh dịch ngẫu nhiên theo bán kính → kiểu low-poly.</summary>
        static Mesh IcoSphere(int subdivisions, float jitter, int seed)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            var f = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var mid = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (mid.TryGetValue(key, out int i)) return i;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                mid[key] = v.Count - 1;
                return v.Count - 1;
            }
            for (int s = 0; s < subdivisions; s++)
            {
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            for (int i = 0; i < v.Count; i++) v[i] *= 0.5f * (1f + (Hash01(i, seed) - 0.5f) * 2f * jitter);
            var tris = new List<Vector3>(f.Count);
            // icosahedron chuẩn có thứ tự đỉnh ngược chiều so với quy ước Unity → đảo lại
            for (int i = 0; i < f.Count; i += 3) { tris.Add(v[f[i]]); tris.Add(v[f[i + 2]]); tris.Add(v[f[i + 1]]); }
            return FixOutward(FlatMesh(tris, "IcoSphere"), Vector3.zero);
        }

        /// <summary>Lăng trụ / chóp cụt n cạnh, cao 1 (y từ -0.5 đến 0.5), đường kính đáy 1. topScale = 0 → hình nón.</summary>
        static Mesh Prism(int sides, float topScale)
        {
            var tris = new List<Vector3>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = 2 * Mathf.PI * i / sides, a1 = 2 * Mathf.PI * (i + 1) / sides;
                var b0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                var b1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                var t0 = new Vector3(b0.x * topScale, 0.5f, b0.z * topScale);
                var t1 = new Vector3(b1.x * topScale, 0.5f, b1.z * topScale);
                var top = new Vector3(0, 0.5f, 0);
                var bot = new Vector3(0, -0.5f, 0);
                tris.AddRange(new[] { b0, t0, t1 });
                if (topScale > 0) { tris.AddRange(new[] { b0, t1, b1 }); tris.AddRange(new[] { top, t1, t0 }); }
                else tris.AddRange(new[] { b0, t1, b1 });
                tris.AddRange(new[] { bot, b0, b1 });
            }
            // kiểm tra chiều pháp tuyến: đảo nếu cần để mặt hướng ra ngoài
            return FixOutward(FlatMesh(tris, topScale > 0 ? "LowCylinder" : "LowCone"), Vector3.zero);
        }

        /// <summary>Mái nhà hai dốc (lăng trụ tam giác) dài theo trục X: rộng 1 (z), cao 1 (y: 0..1), dài 1.</summary>
        static Mesh GableRoof()
        {
            var l = new Vector3(-0.5f, 0, -0.5f); var r = new Vector3(-0.5f, 0, 0.5f); var tp = new Vector3(-0.5f, 1, 0);
            var l2 = new Vector3(0.5f, 0, -0.5f); var r2 = new Vector3(0.5f, 0, 0.5f); var tp2 = new Vector3(0.5f, 1, 0);
            var tris = new List<Vector3>
            {
                l, tp, r,          // đầu hồi trái
                l2, r2, tp2,       // đầu hồi phải
                l, l2, tp2, l, tp2, tp,   // mái trước
                r, tp, tp2, r, tp2, r2,   // mái sau
                l, r, r2, l, r2, l2,      // đáy
            };
            return FixOutward(FlatMesh(tris, "Gable"), new Vector3(0, 0.33f, 0));
        }

        /// <summary>Bờ đất hình thang (tường thành đất): đáy rộng 1, đỉnh rộng 0.45, cao 1 (y: 0..1), dài 1 theo X.</summary>
        static Mesh Embankment()
        {
            float tw = 0.225f;
            Vector3 P(float x, float y, float z) => new(x, y, z);
            var a = P(-0.5f, 0, -0.5f); var b = P(-0.5f, 0, 0.5f); var c = P(-0.5f, 1, tw); var d = P(-0.5f, 1, -tw);
            var a2 = P(0.5f, 0, -0.5f); var b2 = P(0.5f, 0, 0.5f); var c2 = P(0.5f, 1, tw); var d2 = P(0.5f, 1, -tw);
            var tris = new List<Vector3>
            {
                a, d, c, a, c, b,            // đầu trái
                a2, b2, c2, a2, c2, d2,      // đầu phải
                a, a2, d2, a, d2, d,         // sườn trước
                b, c, c2, b, c2, b2,         // sườn sau
                d, d2, c2, d, c2, c,         // mặt trên
            };
            return FixOutward(FlatMesh(tris, "Bank"), new Vector3(0, 0.4f, 0));
        }

        /// <summary>Đảm bảo mọi tam giác quay ra ngoài so với tâm (sửa chiều nếu viết nhầm).</summary>
        static Mesh FixOutward(Mesh m, Vector3 center)
        {
            var verts = m.vertices;
            var idx = m.triangles;
            for (int i = 0; i < idx.Length; i += 3)
            {
                var p0 = verts[idx[i]]; var p1 = verts[idx[i + 1]]; var p2 = verts[idx[i + 2]];
                var n = Vector3.Cross(p1 - p0, p2 - p0);
                if (Vector3.Dot(n, (p0 + p1 + p2) / 3f - center) < 0) (idx[i + 1], idx[i + 2]) = (idx[i + 2], idx[i + 1]);
            }
            m.triangles = idx;
            m.RecalculateNormals();
            return m;
        }

        static void FlipWinding(Mesh m)
        {
            var idx = m.triangles;
            for (int i = 0; i < idx.Length; i += 3) (idx[i + 1], idx[i + 2]) = (idx[i + 2], idx[i + 1]);
            m.triangles = idx;
            m.RecalculateNormals();
        }
    }
}
