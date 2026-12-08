using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Dựng bối cảnh bao quanh khu vực chơi (thành Cổ Loa và vùng quê Âu Lạc):
    ///  - Địa hình đồi núi sinh bằng nhiễu Perlin (mesh low-poly), dãy núi xa mờ trong sương
    ///  - Hào nước có sen, lau sậy; tường thành đất (thành ốc) có hàng rào cọc, chòi canh 4 góc
    ///  - Cầu gỗ + cổng thành bị phá + đường đất dẫn tới trại giặc ở mỗi cổng xuất quân
    ///  - Ruộng lúa nước, làng nhà sàn, lũy tre, hồ nước có thuyền, rừng cây
    ///  - Mây trôi, chim bay, bụi lơ lửng trong nắng
    /// Khoảng cách d được đo theo "chuẩn Chebyshev" từ mép khối nền bản đồ ra ngoài.
    /// </summary>
    public static class EnvironmentBuilder
    {
        // Các mốc khoảng cách tính từ mép bản đồ (đơn vị thế giới)
        const float MoatIn = 0.9f, MoatOut = 3.3f;
        const float RampartD = 6.6f, RampartWidth = 3.4f, RampartHeight = 1.8f;
        const float FieldsFrom = 11f, FieldsTo = 26f;
        const float GroundY = -0.4f;

        static Vector3 center;
        static float hx, hz;
        static readonly List<(Vector3 p, float r)> reserved = new();

        /// <summary>Hướng ra ngoài tại mỗi cổng xuất quân (để làm cầu, cổng phá, trại giặc).</summary>
        public struct Gate { public Vector3 edgePos; public Vector3 outward; }

        public static void Build(GridMap map, Transform staticRoot, Transform dynamicRoot, List<Gate> gates)
        {
            center = map.Center;
            hx = map.SizeWorld.x * 0.5f;
            hz = map.SizeWorld.y * 0.5f;
            reserved.Clear();

            Terrain(staticRoot);
            Moat(staticRoot);
            Rampart(staticRoot, gates);
            foreach (var g in gates) GateAndCamp(staticRoot, g);
            Fields(staticRoot);
            Village(staticRoot);
            Pond(staticRoot);
            Forest(staticRoot);
            Mountains(staticRoot);
            Sky(dynamicRoot);
            var motes = ModelFactory.LoopingParticles(dynamicRoot, center + new Vector3(0, 3f, 0), Palette.WithAlpha(Palette.Cream, 0.55f),
                6f, 10f, 0.13f, 0.12f, -0.005f, "Motes", new Vector3(map.SizeWorld.x + 10, 5, map.SizeWorld.y + 10));
            motes.transform.position = center + new Vector3(0, 3f, 0);
        }

        // ------------------------------------------------------------ Hàm độ cao địa hình
        static float D(float x, float z) => Mathf.Max(Mathf.Abs(x - center.x) - hx, Mathf.Abs(z - center.z) - hz);

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        public static float Height(float x, float z)
        {
            float d = D(x, z);
            if (d < 9f) return GroundY;
            float n1 = Mathf.PerlinNoise(x * 0.028f + 100f, z * 0.028f + 37f);
            float n2 = Mathf.PerlinNoise(x * 0.09f + 11f, z * 0.09f + 71f);
            float small = (n2 - 0.5f) * 0.3f * Smooth(9f, 13f, d);
            float hills = Smooth(25f, 48f, d) * (n1 * 0.7f + n2 * 0.3f) * 10f;
            float mount = Smooth(55f, 120f, d) * (10f + n1 * 22f);
            return GroundY + small + hills + mount;
        }

        static Vector3 OnGround(float x, float z) => new(x, Height(x, z), z);

        static bool Free(Vector3 p, float r)
        {
            foreach (var (q, rr) in reserved)
            {
                float dx = p.x - q.x, dz = p.z - q.z;
                if (dx * dx + dz * dz < (r + rr) * (r + rr)) return false;
            }
            return true;
        }

        static float Angle(Vector3 p) => Mathf.Atan2(p.z - center.z, p.x - center.x) * Mathf.Rad2Deg;

        static float Rand(int i, int k)
        {
            uint h = (uint)(i * 374761393 + k * 668265263 + 1013904223);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }

        // ------------------------------------------------------------ Địa hình
        static void Terrain(Transform parent)
        {
            float S = Mathf.Max(hx, hz) + 125f;
            const float step = 4f;
            int n = Mathf.CeilToInt(2 * S / step);
            var verts = new List<Vector3>();
            var subs = new List<int>[4] { new(), new(), new(), new() };
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                float x0 = center.x - S + i * step, z0 = center.z - S + j * step;
                var a = OnGround(x0, z0); var b = OnGround(x0 + step, z0);
                var c = OnGround(x0 + step, z0 + step); var d = OnGround(x0, z0 + step);
                AddTri(verts, subs, a, d, c);
                AddTri(verts, subs, a, c, b);
            }
            var mesh = new Mesh { name = "Terrain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 4;
            for (int k = 0; k < 4; k++) mesh.SetTriangles(subs[k], k);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Terrain");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[]
            {
                Mats.Lit(Palette.TerrainLow), Mats.Lit(Color.Lerp(Palette.TerrainLow, Palette.GrassDark, 0.5f)),
                Mats.Lit(Palette.TerrainMid), Mats.Lit(Palette.TerrainHigh)
            };
        }

        static void AddTri(List<Vector3> v, List<int>[] subs, Vector3 a, Vector3 b, Vector3 c)
        {
            var nrm = Vector3.Cross(b - a, c - a).normalized;
            float y = (a.y + b.y + c.y) / 3f;
            int k;
            if (nrm.y < 0.8f || y > 16f) k = 3;            // vách đá
            else if (y > 2.5f) k = 2;                       // đồi
            else k = Mathf.PerlinNoise(a.x * 0.05f, a.z * 0.05f) > 0.5f ? 1 : 0; // đồng cỏ loang lổ
            int baseIdx = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            subs[k].Add(baseIdx); subs[k].Add(baseIdx + 1); subs[k].Add(baseIdx + 2);
        }

        // ------------------------------------------------------------ Hào nước
        static void Moat(Transform parent)
        {
            var water = Mats.Lit(Palette.Water, 0.92f);
            var mud = Mats.Lit(Color.Lerp(Palette.PathDark, Palette.Shadow, 0.25f));
            float w = MoatOut - MoatIn, y = GroundY + 0.08f;
            float ox = hx + MoatIn + w / 2, oz = hz + MoatIn + w / 2;
            float lx = (hx + MoatOut) * 2, lz = (hz + MoatOut) * 2;
            void Strip(Vector3 p, Vector3 s) => ModelFactory.Part(parent, Shape.Cube, p, s, Vector3.zero, water, "Moat");
            Strip(center + new Vector3(0, y, oz), new Vector3(lx, 0.1f, w));
            Strip(center + new Vector3(0, y, -oz), new Vector3(lx, 0.1f, w));
            Strip(center + new Vector3(ox, y, 0), new Vector3(w, 0.1f, lz - 2 * w));
            Strip(center + new Vector3(-ox, y, 0), new Vector3(w, 0.1f, lz - 2 * w));
            // bờ bùn mép ngoài
            float mo = MoatOut + 0.15f;
            ModelFactory.Part(parent, Shape.Cube, center + new Vector3(0, GroundY + 0.05f, hz + mo), new Vector3(lx + 0.6f, 0.12f, 0.35f), Vector3.zero, mud);
            ModelFactory.Part(parent, Shape.Cube, center + new Vector3(0, GroundY + 0.05f, -hz - mo), new Vector3(lx + 0.6f, 0.12f, 0.35f), Vector3.zero, mud);
            ModelFactory.Part(parent, Shape.Cube, center + new Vector3(hx + mo, GroundY + 0.05f, 0), new Vector3(0.35f, 0.12f, lz), Vector3.zero, mud);
            ModelFactory.Part(parent, Shape.Cube, center + new Vector3(-hx - mo, GroundY + 0.05f, 0), new Vector3(0.35f, 0.12f, lz), Vector3.zero, mud);

            // sen và lau sậy rải dọc hào
            int count = Mathf.RoundToInt((hx + hz) * 1.2f);
            for (int i = 0; i < count; i++)
            {
                var p = PerimeterPoint(Rand(i, 1), MoatIn + 0.4f + Rand(i, 2) * (w - 0.8f));
                if (Rand(i, 3) > 0.45f) ModelFactory.LilyPad(parent, new Vector3(p.x, y + 0.06f, p.z), Rand(i, 4) * 10);
                else ModelFactory.Reeds(parent, new Vector3(p.x, y, p.z), Rand(i, 5) * 10);
            }
        }

        /// <summary>Điểm trên chu vi hình chữ nhật cách mép bản đồ một khoảng 'off', tham số t ∈ [0,1).</summary>
        static Vector3 PerimeterPoint(float t, float off)
        {
            float ax = hx + off, az = hz + off;
            float per = 4 * (ax + az);
            float s = t * per;
            Vector3 p;
            if (s < 2 * ax) p = new Vector3(-ax + s, 0, az);
            else if ((s -= 2 * ax) < 2 * az) p = new Vector3(ax, 0, az - s);
            else if ((s -= 2 * az) < 2 * ax) p = new Vector3(ax - s, 0, -az);
            else { s -= 2 * ax; p = new Vector3(-ax, 0, -az + s); }
            return center + p;
        }

        // ------------------------------------------------------------ Tường thành đất (thành ốc)
        static void Rampart(Transform parent, List<Gate> gates)
        {
            var earth = Mats.Lit(Palette.Rampart);
            var grassTop = Mats.Lit(Color.Lerp(Palette.TerrainLow, Palette.Rampart, 0.35f));
            float ax = hx + RampartD, az = hz + RampartD;
            // 4 cạnh: (điểm đầu, điểm cuối)
            var sides = new (Vector3 a, Vector3 b)[]
            {
                (new Vector3(-ax, 0, az), new Vector3(ax, 0, az)),
                (new Vector3(ax, 0, az), new Vector3(ax, 0, -az)),
                (new Vector3(ax, 0, -az), new Vector3(-ax, 0, -az)),
                (new Vector3(-ax, 0, -az), new Vector3(-ax, 0, az)),
            };
            int seed = 0;
            foreach (var (a0, b0) in sides)
            {
                var a = center + a0; var b = center + b0;
                float len = Vector3.Distance(a, b);
                int n = Mathf.CeilToInt(len / 4f);
                var dir = (b - a) / len;
                float yaw = Mathf.Atan2(dir.z, dir.x) * -Mathf.Rad2Deg;
                for (int i = 0; i < n; i++)
                {
                    var p0 = a + dir * (i * len / n);
                    var p1 = a + dir * ((i + 1) * len / n);
                    var mid = (p0 + p1) / 2;
                    if (InGate(mid, gates, 2.6f)) continue;
                    ModelFactory.Part(parent, Shape.Bank, new Vector3(mid.x, GroundY, mid.z), new Vector3(len / n + 0.05f, RampartHeight, RampartWidth), new Vector3(0, yaw, 0), earth, "Rampart");
                    ModelFactory.Part(parent, Shape.Cube, new Vector3(mid.x, GroundY + RampartHeight + 0.01f, mid.z), new Vector3(len / n + 0.05f, 0.06f, RampartWidth * 0.45f), new Vector3(0, yaw, 0), grassTop, "RampartTop");
                    // hàng rào cọc trên đỉnh tường, phía trong
                    var inward = (center - mid); inward.y = 0; inward = inward.normalized * 0.35f;
                    ModelFactory.Palisade(parent, p0 + inward + Vector3.up * (GroundY + RampartHeight - 0.05f), p1 + inward + Vector3.up * (GroundY + RampartHeight - 0.05f), seed++, 0.5f);
                    if (i % 3 == 1) ModelFactory.Torch(parent, mid - inward * 2f + Vector3.up * (GroundY + RampartHeight - 0.05f), false, 1.1f);
                }
            }
            // chòi canh ở 4 góc trên ụ đất
            foreach (var (sx, sz) in new[] { (-1, 1), (1, 1), (1, -1), (-1, -1) })
            {
                var p = center + new Vector3(sx * ax, GroundY, sz * az);
                ModelFactory.Part(parent, Shape.LowCylinder, p + new Vector3(0, RampartHeight * 0.5f, 0), new Vector3(5f, RampartHeight + 0.2f, 5f), Vector3.zero, earth, "Mound");
                ModelFactory.WatchTower(parent, p + new Vector3(0, RampartHeight + 0.1f, 0), Mathf.Atan2(sx, sz) * Mathf.Rad2Deg);
                ModelFactory.Banner(parent, p + new Vector3(sx * -1.8f, RampartHeight + 0.1f, sz * -1.8f), Palette.Roof, Palette.Gold, 3f);
            }
        }

        static bool InGate(Vector3 p, List<Gate> gates, float halfWidth)
        {
            foreach (var g in gates)
            {
                var rel = p - g.edgePos;
                var side = Vector3.Cross(Vector3.up, g.outward);
                if (Mathf.Abs(Vector3.Dot(rel, side)) < halfWidth && Vector3.Dot(rel, g.outward) > 0) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ Cổng phá, cầu, đường, trại giặc
        static void GateAndCamp(Transform parent, Gate g)
        {
            float yaw = Mathf.Atan2(g.outward.x, g.outward.z) * Mathf.Rad2Deg;
            var side = Vector3.Cross(Vector3.up, g.outward);
            // cầu gỗ qua hào
            ModelFactory.Bridge(parent, g.edgePos + g.outward * 0.4f + Vector3.up * (GroundY + 0.28f), yaw, MoatOut + 0.6f, 1.9f);
            // đường đất từ cầu tới trại
            var road = Mats.Lit(Color.Lerp(Palette.Path, Palette.PathDark, 0.3f));
            for (float t = MoatOut + 1f; t < 17f; t += 1.5f)
            {
                var p = g.edgePos + g.outward * t + side * Mathf.Sin(t * 0.35f) * 0.6f;
                ModelFactory.Part(parent, Shape.Cube, new Vector3(p.x, Height(p.x, p.z) + 0.02f, p.z), new Vector3(2.0f, 0.06f, 1.7f), new Vector3(0, yaw + Mathf.Cos(t * 0.35f) * 12f, 0), road, "Road");
            }
            // trụ cổng bị phá
            var gatePos = g.edgePos + g.outward * RampartD;
            foreach (var s in new[] { -1f, 1f })
            {
                var p = gatePos + side * s * 2.3f + Vector3.up * GroundY;
                ModelFactory.Part(parent, Shape.LowCylinder, p + Vector3.up * 1.4f, new Vector3(0.45f, 2.8f, 0.45f), new Vector3(s * 6, 0, 0), Mats.Lit(Palette.Wood), "GatePost");
                ModelFactory.Banner(parent, p + g.outward * 0.8f, Palette.EnemyRed, Palette.EnemyIron, 2.6f);
            }
            // cánh cổng gãy nằm dưới đất
            ModelFactory.Part(parent, Shape.Cube, gatePos + side * 1.2f + g.outward * 1.4f + Vector3.up * (GroundY + 0.1f), new Vector3(1.6f, 0.15f, 2.2f), new Vector3(0, yaw + 20, 0), Mats.Lit(Palette.WoodLight), "BrokenDoor");
            // trại giặc
            var campPos = g.edgePos + g.outward * 17.5f;
            campPos.y = Height(campPos.x, campPos.z);
            ModelFactory.EnemyCamp(parent, campPos, yaw);
            reserved.Add((campPos, 7f));
            for (float t = MoatOut + 1f; t < 17f; t += 3f) reserved.Add((g.edgePos + g.outward * t, 2.6f));
        }

        // ------------------------------------------------------------ Ruộng lúa
        static void Fields(Transform parent)
        {
            const float w = 4.6f, d = 3.4f;
            float range = FieldsTo + Mathf.Max(hx, hz);
            int i = 0;
            for (float x = center.x - range; x < center.x + range; x += w + 0.45f)
            for (float z = center.z - range; z < center.z + range; z += d + 0.45f, i++)
            {
                var p = new Vector3(x, 0, z);
                float dist = D(x, z);
                if (dist < FieldsFrom || dist > FieldsTo) continue;
                float a = Angle(p);
                bool sector = a < 30f && a > -165f; // phía nam & đông
                if (!sector || Rand(i, 1) < 0.08f || !Free(p, 2.8f)) continue;
                p.y = Height(x, z) + 0.02f;
                ModelFactory.PaddyField(parent, p, w, d, Rand(i, 2) * 10f);
                if (Rand(i, 3) > 0.93f) ModelFactory.Haystack(parent, p + new Vector3(w / 2 + 0.2f, 0, 0), Rand(i, 4) * 10);
                if (Rand(i, 5) > 0.95f) ModelFactory.PalmTree(parent, p + new Vector3(-w / 2 - 0.2f, 0, d / 2), Rand(i, 6) * 10, 1f);
            }
        }

        // ------------------------------------------------------------ Làng
        static void Village(Transform parent)
        {
            var houses = new List<Vector3>();
            for (int i = 0; i < 400 && houses.Count < 9; i++)
            {
                float a = Mathf.Lerp(95f, 175f, Rand(i, 1)) * Mathf.Deg2Rad;
                float r = Mathf.Max(hx, hz) + Mathf.Lerp(12f, 23f, Rand(i, 2));
                var p = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float dist = D(p.x, p.z);
                if (dist < 11f || dist > 25f || !Free(p, 4f)) continue;
                bool spaced = true;
                foreach (var h in houses) if ((h - p).sqrMagnitude < 36f) spaced = false;
                if (!spaced) continue;
                p.y = Height(p.x, p.z);
                houses.Add(p);
                var toCenter = center - p;
                float yaw = Mathf.Atan2(toCenter.x, toCenter.z) * Mathf.Rad2Deg;
                ModelFactory.StiltHouse(parent, p, yaw + 180f + (Rand(i, 3) - 0.5f) * 30f, Rand(i, 4) * 10f, 1f);
                reserved.Add((p, 3.5f));
                var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var right = Vector3.Cross(Vector3.up, fwd);
                if (Rand(i, 5) > 0.3f) ModelFactory.BananaTree(parent, OnGround((p + right * 2.4f).x, (p + right * 2.4f).z), Rand(i, 6) * 10);
                if (Rand(i, 7) > 0.4f) ModelFactory.Haystack(parent, OnGround((p - right * 2.6f + fwd).x, (p - right * 2.6f + fwd).z), Rand(i, 8) * 10);
                if (Rand(i, 9) > 0.5f)
                {
                    var f0 = p + fwd * 2.4f - right * 2f; var f1 = p + fwd * 2.4f + right * 2f;
                    ModelFactory.Fence(parent, OnGround(f0.x, f0.z), OnGround(f1.x, f1.z));
                }
                ModelFactory.Flowers(parent, OnGround((p + fwd * 1.8f).x, (p + fwd * 1.8f).z), Rand(i, 10) * 10);
            }
            // lũy tre bao quanh làng
            for (int i = 0; i < 26; i++)
            {
                float a = Mathf.Lerp(90f, 180f, i / 25f) * Mathf.Deg2Rad;
                float r = Mathf.Max(hx, hz) + 27f + Rand(i, 20) * 3f;
                var p = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (!Free(p, 1.5f)) continue;
                ModelFactory.Bamboo(parent, OnGround(p.x, p.z), Rand(i, 21) * 10, 0.9f + Rand(i, 22) * 0.4f);
                reserved.Add((p, 1.6f));
            }
        }

        // ------------------------------------------------------------ Hồ nước có thuyền
        static void Pond(Transform parent)
        {
            Vector3 p = default;
            bool found = false;
            for (int i = 0; i < 60 && !found; i++)
            {
                float a = Mathf.Lerp(35f, 85f, Rand(i, 30)) * Mathf.Deg2Rad;
                float r = Mathf.Max(hx, hz) + 16f + Rand(i, 31) * 4f;
                p = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (Free(p, 8f)) found = true;
            }
            if (!found) return;
            p.y = GroundY;
            ModelFactory.Part(parent, Shape.Disc, p + Vector3.up * 0.32f, new Vector3(7.5f, 1, 5.5f), Vector3.zero, Mats.Lit(Palette.Water, 0.92f), "Pond");
            ModelFactory.Part(parent, Shape.Disc, p + Vector3.up * 0.3f, new Vector3(8.2f, 1, 6.2f), Vector3.zero, Mats.Lit(Color.Lerp(Palette.PathDark, Palette.Shadow, 0.25f)), "PondBank");
            reserved.Add((p, 9f));
            for (int i = 0; i < 18; i++)
            {
                float a = Rand(i, 40) * Mathf.PI * 2;
                var e = p + new Vector3(Mathf.Cos(a) * 7.6f, 0.3f, Mathf.Sin(a) * 5.6f);
                ModelFactory.Reeds(parent, e, i);
                if (i % 3 == 0) ModelFactory.LilyPad(parent, p + new Vector3(Mathf.Cos(a) * 4.5f, 0.36f, Mathf.Sin(a) * 3f), i);
            }
            ModelFactory.Boat(parent, p + new Vector3(-1.5f, 0.3f, 0.5f), 35f);
            ModelFactory.BroadTree(parent, OnGround(p.x + 8.5f, p.z + 4f), 3.3f, 1.4f);
        }

        // ------------------------------------------------------------ Rừng, đồi, núi
        static void Forest(Transform parent)
        {
            for (int i = 0; i < 520; i++)
            {
                float a = Rand(i, 50) * Mathf.PI * 2;
                float r = Mathf.Max(hx, hz) + Mathf.Lerp(15f, 85f, Mathf.Pow(Rand(i, 51), 0.8f));
                var p = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float dist = D(p.x, p.z);
                if (dist < 9.5f) continue;
                float ang = Angle(p);
                bool inFields = dist < FieldsTo + 1f && ang < 30f && ang > -165f;
                if (inFields && Rand(i, 52) > 0.12f) continue;
                if (!Free(p, 1.4f)) continue;
                p = OnGround(p.x, p.z);
                float kind = Rand(i, 53);
                float size = 1f + Smooth(30f, 70f, dist) * 0.8f + Rand(i, 54) * 0.4f;
                if (kind < 0.62f) ModelFactory.BroadTree(parent, p, Rand(i, 55) * 10f, size);
                else if (kind < 0.8f) ModelFactory.PalmTree(parent, p, Rand(i, 56) * 10f, size);
                else if (kind < 0.9f) ModelFactory.Bamboo(parent, p, Rand(i, 57) * 10f, size * 0.9f);
                else if (kind < 0.96f) ModelFactory.RockV(parent, p, Rand(i, 58) * 10f, size * 1.5f);
                else ModelFactory.Bush(parent, p, Rand(i, 59) * 10f, size * 1.5f);
                reserved.Add((p, 1.2f));
            }
            // bụi cây, hoa dại lác đác vùng đồng bằng
            for (int i = 0; i < 160; i++)
            {
                float a = Rand(i, 60) * Mathf.PI * 2;
                float r = Mathf.Max(hx, hz) + Mathf.Lerp(9f, 30f, Rand(i, 61));
                var p = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (D(p.x, p.z) < 9.5f || !Free(p, 1f)) continue;
                p = OnGround(p.x, p.z);
                if (Rand(i, 62) > 0.5f) ModelFactory.Bush(parent, p, i, 0.8f);
                else ModelFactory.Flowers(parent, p, i);
            }
        }

        static void Mountains(Transform parent)
        {
            float baseR = Mathf.Max(hx, hz) + 110f;
            for (int i = 0; i < 22; i++)
            {
                float a = (i / 22f + Rand(i, 70) * 0.03f) * Mathf.PI * 2;
                float r = baseR + Rand(i, 71) * 40f;
                var p = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                p.y = Height(p.x, p.z) - 4f;
                float h = 30f + Rand(i, 72) * 35f;
                var c = Color.Lerp(Palette.Mountain, Palette.MountainFar, Rand(i, 73));
                ModelFactory.Mountain(parent, p, h, 16f + Rand(i, 74) * 14f, i * 1.7f, c);
            }
        }

        // ------------------------------------------------------------ Bầu trời
        static void Sky(Transform dynamicRoot)
        {
            float area = Mathf.Max(hx, hz) + 120f;
            Ambience.SetCloudArea(center, area);
            for (int i = 0; i < 14; i++)
            {
                var p = center + new Vector3((Rand(i, 80) - 0.5f) * 2 * area, 38f + Rand(i, 81) * 14f, (Rand(i, 82) - 0.5f) * 2 * area);
                var cloud = ModelFactory.Cloud(dynamicRoot, p, i * 3.1f, 1.2f + Rand(i, 83) * 1.2f);
                Ambience.AddCloud(cloud, 1.2f + Rand(i, 84) * 1.5f);
            }
            for (int i = 0; i < 8; i++)
            {
                var bird = ModelFactory.Bird(dynamicRoot, out var wl, out var wr);
                bird.localScale = Vector3.one * 0.9f;
                Ambience.AddBird(bird, wl, wr, center + new Vector3((Rand(i, 90) - 0.5f) * 20f, 0, (Rand(i, 91) - 0.5f) * 20f),
                    18f + Rand(i, 92) * 26f, 9f + Rand(i, 93) * 5f, 5f + Rand(i, 94) * 3f);
            }
        }

        // ------------------------------------------------------------ Hoàn tất: tách phần động / gộp phần tĩnh
        /// <summary>
        /// 1) Chuyển các nút "~..." (chuyển động) gần khu vực chơi sang dynamicRoot và đăng ký hiệu ứng gió / nhấp nhô.
        ///    Cây ở xa giữ nguyên tĩnh (không ai nhìn rõ chúng đung đưa) để tiết kiệm.
        /// 2) Gộp toàn bộ phần tĩnh thành vài trăm mesh lớn theo (material, ô lưới 40x40) → giảm hàng nghìn lần vẽ.
        /// </summary>
        public static void Finalize(Transform staticRoot, Transform dynamicRoot)
        {
            var movers = new List<Transform>();
            Collect(staticRoot, movers);
            foreach (var t in movers)
            {
                t.SetParent(dynamicRoot, true);
                string n = t.name;
                if (n.StartsWith("~Crown")) Ambience.AddSway(t, 2.2f, 1.1f);
                else if (n.StartsWith("~Culms")) Ambience.AddSway(t, 3.2f, 0.8f);
                else if (n.StartsWith("~Cloth")) Ambience.AddSway(t, 9f, 2.3f);
                else if (n.StartsWith("~Boat")) Ambience.AddBob(t);
            }
            Ambience.Instance?.Rebase();
            CombineStatic(staticRoot);
        }

        static void Collect(Transform t, List<Transform> list)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                var c = t.GetChild(i);
                if (c.name.StartsWith(ModelFactory.DynamicPrefix))
                {
                    bool sway = c.name.StartsWith("~Crown") || c.name.StartsWith("~Culms");
                    if (!sway || D(c.position.x, c.position.z) < 20f) list.Add(c);
                }
                else Collect(c, list);
            }
        }

        static void CombineStatic(Transform staticRoot)
        {
            const float chunk = 40f;
            var groups = new Dictionary<(Material, int, int), List<CombineInstance>>();
            foreach (var mf in staticRoot.GetComponentsInChildren<MeshFilter>())
            {
                var mr = mf.GetComponent<MeshRenderer>();
                var mesh = mf.sharedMesh;
                if (!mr || !mesh || mesh.subMeshCount != 1 || mr.sharedMaterials.Length != 1 || !mesh.isReadable) continue;
                var p = mr.bounds.center;
                var key = (mr.sharedMaterial, Mathf.FloorToInt(p.x / chunk), Mathf.FloorToInt(p.z / chunk));
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, transform = mf.transform.localToWorldMatrix });
                Object.Destroy(mr);
                Object.Destroy(mf);
            }
            var combined = new GameObject("Combined").transform;
            combined.SetParent(staticRoot.parent, false);
            foreach (var kv in groups)
            {
                var m = new Mesh { name = "Combined_" + kv.Key.Item1.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                var go = new GameObject(m.name);
                go.transform.SetParent(combined, false);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key.Item1;
            }
            // Xoá các nhánh rỗng (mọi renderer đã được gộp); nhánh còn renderer chưa gộp được thì giữ lại
            PruneEmpty(staticRoot);
        }

        static void PruneEmpty(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var c = root.GetChild(i);
                bool keep = false;
                foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                    if (r is not MeshRenderer || r.GetComponent<MeshFilter>() == null || !r.GetComponent<MeshFilter>().sharedMesh || !r.GetComponent<MeshFilter>().sharedMesh.isReadable
                        || r.sharedMaterials.Length != 1 || r.GetComponent<MeshFilter>().sharedMesh.subMeshCount != 1) { keep = true; break; }
                if (!keep && c.GetComponentInChildren<Light>(true) == null) Object.Destroy(c.gameObject);
            }
        }
    }
}
