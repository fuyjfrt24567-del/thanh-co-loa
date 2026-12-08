using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Dựng cảnh 3D của khu vực chơi từ GridMap: ô cỏ, lối đi có viền đá, cây cối, nhà, thành Cổ Loa, cờ giặc ở cổng;
    /// sau đó gọi EnvironmentBuilder dựng bối cảnh xung quanh. Phần tĩnh được gộp (Static Batching), phần động tách riêng.
    /// </summary>
    public static class MapBuilder
    {
        static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        public static Transform Build(GridMap map, Transform parent)
        {
            var root = new GameObject("Map").transform;
            root.SetParent(parent, false);
            var staticRoot = new GameObject("Static").transform;
            staticRoot.SetParent(root, false);
            var dynamicRoot = new GameObject("Dynamic").transform;
            dynamicRoot.SetParent(root, false);
            Ambience.Ensure(root);

            float ts = GridMap.TileSize;
            var center = map.Center;
            var size = map.SizeWorld;

            // Khối nền đất nện nâng cao khu vực thành
            ModelFactory.Part(staticRoot, Shape.Cube, center + new Vector3(0, -0.35f, 0), new Vector3(size.x + 1.2f, 0.5f, size.y + 1.2f), Vector3.zero, Mats.Lit(Color.Lerp(Palette.Rampart, Palette.Shadow, 0.12f)), "Plinth");
            ModelFactory.Part(staticRoot, Shape.Cube, center + new Vector3(0, -0.13f, 0), new Vector3(size.x + 0.5f, 0.06f, size.y + 0.5f), Vector3.zero, Mats.Lit(Palette.TerrainLow), "PlinthTop");

            var tiles = Node(staticRoot, "Tiles");
            var deco = Node(staticRoot, "Decor");
            var curbMat = Mats.Lit(Color.Lerp(Palette.Stone, Palette.PathDark, 0.25f));
            var gates = new List<EnvironmentBuilder.Gate>();

            // Ô cạnh thành bị tường cánh chiếm chỗ
            ReserveCitadelWings(map);

            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var c = new Vector2Int(x, y);
                var t = map.Get(c);
                var pos = map.ToWorld(c);
                float seed = Hash(x, y);
                bool walk = map.IsWalkable(c);

                // màu ô biến thiên mượt theo nhiễu (không còn kẻ caro)
                float n = Mathf.PerlinNoise(x * 0.35f + 3.1f, y * 0.35f + 7.7f);
                float h = walk ? 0.04f : 0.16f;
                Color col = walk
                    ? Color.Lerp(Palette.Path, Palette.PathDark, n * 0.5f + seed * 0.15f)
                    : Color.Lerp(Palette.Grass, Palette.GrassDark, n * 0.7f + seed * 0.12f);
                ModelFactory.Part(tiles, Shape.Cube, pos + new Vector3(0, h / 2 - 0.1f, 0), new Vector3(ts * 0.992f, h + 0.2f, ts * 0.992f), Vector3.zero,
                    Mats.Lit(Quantize(col)), $"Tile_{x}_{y}");

                if (walk) PathDetails(map, c, pos, seed, deco, curbMat);

                var jitter = new Vector3((seed - 0.5f) * 0.5f, 0.06f, (Hash(y, x) - 0.5f) * 0.5f);
                // không đặt đồ trang trí sát thành (tránh đè lên tường cánh)
                bool nearCastle = Mathf.Abs(c.x - map.Castle.x) <= 1 && Mathf.Abs(c.y - map.Castle.y) <= 1;
                if (nearCastle && t is TileType.Tree or TileType.House or TileType.Rock or TileType.Reserved) t = TileType.Reserved;
                switch (t)
                {
                    case TileType.Tree:
                        ModelFactory.Tree(deco, pos + jitter, seed * 10f);
                        if (seed > 0.5f) ModelFactory.Bush(deco, pos + new Vector3(-0.6f, 0.06f, 0.55f), seed * 7f, 0.6f);
                        break;
                    case TileType.Rock: ModelFactory.RockV(deco, pos + jitter, seed * 10f, 1f); break;
                    case TileType.House:
                        ModelFactory.House(deco, pos + Vector3.up * 0.06f, seed * 10f);
                        ModelFactory.Haystack(deco, pos + new Vector3(0.75f, 0.06f, -0.7f), seed * 3f).localScale *= 0.55f;
                        break;
                    case TileType.Water:
                        ModelFactory.Part(deco, Shape.Cube, pos + new Vector3(0, 0.02f, 0), new Vector3(ts, 0.1f, ts), Vector3.zero, Mats.Lit(Palette.Water, 0.9f));
                        break;
                    case TileType.Spawn:
                    {
                        var outward = OutwardDir(map, c);
                        var side = Vector3.Cross(Vector3.up, outward);
                        ModelFactory.Banner(deco, pos + side * 0.85f + outward * 0.3f + Vector3.up * 0.06f, Palette.EnemyRed, Palette.EnemyIron, 2.4f);
                        ModelFactory.Banner(deco, pos - side * 0.85f + outward * 0.3f + Vector3.up * 0.06f, Palette.EnemyIron, Palette.EnemyRed, 2.4f);
                        gates.Add(new EnvironmentBuilder.Gate { edgePos = pos + outward * ts * 0.5f, outward = outward });
                        break;
                    }
                    case TileType.Castle:
                    {
                        var prev = FirstPathNeighbor(map, c);
                        var faceDir = map.ToWorld(prev) - pos;
                        var cit = ModelFactory.Citadel(deco, pos + OutwardDir(map, c) * 0.5f + Vector3.up * 0.06f);
                        // cổng thành (mặt -Z của mô hình) quay về phía con đường
                        if (faceDir.sqrMagnitude > 0.01f) cit.transform.rotation = Quaternion.LookRotation(-faceDir.normalized);
                        break;
                    }
                    case TileType.Grass:
                        GrassDetails(deco, pos, seed, x, y);
                        break;
                }
            }

            EnvironmentBuilder.Build(map, staticRoot, dynamicRoot, gates);
            EnvironmentBuilder.Finalize(staticRoot, dynamicRoot);
            return root;
        }

        static Transform Node(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>Viền đá dọc mép lối đi + sỏi lác đác.</summary>
        static void PathDetails(GridMap map, Vector2Int c, Vector3 pos, float seed, Transform parent, Material curb)
        {
            float half = GridMap.TileSize * 0.5f;
            foreach (var d in Dirs)
            {
                if (map.IsWalkable(c + d)) continue;
                var n = new Vector3(d.x, 0, d.y);
                var side = new Vector3(-d.y, 0, d.x);
                // 3 viên đá nhỏ dọc mép
                for (int i = 0; i < 3; i++)
                {
                    float s = (i - 1) * 0.62f + (Hash(c.x * 7 + i, c.y * 3 + d.x) - 0.5f) * 0.15f;
                    var p = pos + n * (half - 0.14f) + side * s + Vector3.up * 0.05f;
                    ModelFactory.PartV(parent, Shape.Rock, (c.x + c.y + i) % MeshFactory.VariantCount, p,
                        new Vector3(0.6f, 0.2f, 0.3f), new Vector3(0, Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg, 0), curb, "Curb");
                }
            }
            int pebbles = seed > 0.6f ? 3 : seed > 0.3f ? 1 : 0;
            for (int i = 0; i < pebbles; i++)
            {
                var p = pos + new Vector3((Hash(c.x * 5 + i, c.y) - 0.5f) * 1.2f, 0.04f, (Hash(c.x, c.y * 5 + i) - 0.5f) * 1.2f);
                ModelFactory.PartV(parent, Shape.Rock, i, p, Vector3.one * (0.1f + Hash(i, c.x) * 0.1f), Vector3.zero, curb, "Pebble");
            }
        }

        /// <summary>Chi tiết trên ô cỏ (không cản việc xây trụ): khóm cỏ, hoa dại.</summary>
        static void GrassDetails(Transform parent, Vector3 pos, float seed, int x, int y)
        {
            int tufts = seed > 0.55f ? 3 : seed > 0.25f ? 1 : 0;
            for (int i = 0; i < tufts; i++)
                ModelFactory.GrassTuft(parent, pos + new Vector3((Hash(x * 3 + i, y) - 0.5f) * 1.5f, 0.06f, (Hash(x, y * 3 + i) - 0.5f) * 1.5f), seed * 10 + i);
            if (Hash(x * 13, y * 17) > 0.8f)
                ModelFactory.Flowers(parent, pos + new Vector3((Hash(x, y + 9) - 0.5f) * 1f, 0.06f, (Hash(x + 9, y) - 0.5f) * 1f), seed * 31f);
        }

        static void ReserveCitadelWings(GridMap map)
        {
            var c = map.Castle;
            var prev = FirstPathNeighbor(map, c);
            var dir = prev - c;
            var lateral = new Vector2Int(-dir.y, dir.x);
            map.Reserve(c + lateral);
            map.Reserve(c - lateral);
            map.Reserve(c - dir); // phía sau thành
            map.Reserve(c - dir + lateral);
            map.Reserve(c - dir - lateral);
        }

        /// <summary>Hướng từ ô ra phía ngoài lối đi (ngược hướng với ô đường liền kề).</summary>
        static Vector3 OutwardDir(GridMap map, Vector2Int c)
        {
            var n = FirstPathNeighbor(map, c);
            var d = map.ToWorld(c) - map.ToWorld(n);
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
        }

        static Vector2Int FirstPathNeighbor(GridMap map, Vector2Int c)
        {
            foreach (var d in Dirs)
                if (map.IsWalkable(c + d)) return c + d;
            return c;
        }

        static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }

        /// <summary>Làm tròn màu về một số mức để các ô dùng chung material (giảm số material).</summary>
        static Color Quantize(Color c)
        {
            const float q = 24f;
            return new Color(Mathf.Round(c.r * q) / q, Mathf.Round(c.g * q) / q, Mathf.Round(c.b * q) / q, 1f);
        }
    }
}
