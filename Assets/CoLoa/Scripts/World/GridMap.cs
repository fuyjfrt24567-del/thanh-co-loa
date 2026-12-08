using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    public enum TileType { Grass, Path, Spawn, Castle, Tree, Rock, Water, House, Reserved }

    /// <summary>
    /// Lưới bản đồ dạng ô vuông. Mỗi ô rộng TileSize đơn vị. Chuyển đổi qua lại giữa toạ độ ô và toạ độ thế giới.
    /// Hàng 0 của dữ liệu là phía bắc (z lớn nhất).
    /// </summary>
    public class GridMap
    {
        public const float TileSize = 2f;

        public readonly int Width, Height;
        readonly TileType[,] tiles;
        readonly Tower[,] towers;
        public readonly List<Vector2Int> Spawns = new();
        public Vector2Int Castle { get; private set; }

        public GridMap(string[] rows)
        {
            Height = rows.Length;
            Width = 0;
            foreach (var r in rows) Width = Mathf.Max(Width, r.Length);
            tiles = new TileType[Width, Height];
            towers = new Tower[Width, Height];
            for (int row = 0; row < Height; row++)
            for (int x = 0; x < Width; x++)
            {
                char ch = x < rows[row].Length ? rows[row][x] : '.';
                int y = Height - 1 - row; // đảo để hàng 0 ở phía bắc
                var t = ch switch
                {
                    '#' => TileType.Path,
                    'S' => TileType.Spawn,
                    'C' => TileType.Castle,
                    'T' => TileType.Tree,
                    'R' => TileType.Rock,
                    'W' => TileType.Water,
                    'H' => TileType.House,
                    _ => TileType.Grass
                };
                tiles[x, y] = t;
                if (t == TileType.Spawn) Spawns.Add(new Vector2Int(x, y));
                if (t == TileType.Castle) Castle = new Vector2Int(x, y);
            }
            // sắp xếp cổng theo thứ tự đọc (trái → phải) để chỉ số cổng ổn định
            Spawns.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : b.y.CompareTo(a.y));
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;
        public TileType Get(Vector2Int c) => tiles[c.x, c.y];
        public TileType Get(int x, int y) => tiles[x, y];

        public bool IsWalkable(Vector2Int c) => InBounds(c) && tiles[c.x, c.y] is TileType.Path or TileType.Spawn or TileType.Castle;
        public bool IsBuildable(Vector2Int c) => InBounds(c) && tiles[c.x, c.y] == TileType.Grass && towers[c.x, c.y] == null;

        /// <summary>Đánh dấu ô cỏ bị công trình trang trí chiếm chỗ (không xây trụ được).</summary>
        public void Reserve(Vector2Int c) { if (InBounds(c) && tiles[c.x, c.y] == TileType.Grass) tiles[c.x, c.y] = TileType.Reserved; }

        public Tower TowerAt(Vector2Int c) => InBounds(c) ? towers[c.x, c.y] : null;
        public void SetTower(Vector2Int c, Tower t) { if (InBounds(c)) towers[c.x, c.y] = t; }

        /// <summary>Tâm của bản đồ trong toạ độ thế giới.</summary>
        public Vector3 Center => new((Width - 1) * TileSize * 0.5f, 0, (Height - 1) * TileSize * 0.5f);
        public Vector2 SizeWorld => new(Width * TileSize, Height * TileSize);

        public Vector3 ToWorld(Vector2Int c) => new(c.x * TileSize, 0, c.y * TileSize);

        public Vector2Int ToCell(Vector3 world) =>
            new(Mathf.RoundToInt(world.x / TileSize), Mathf.RoundToInt(world.z / TileSize));
    }
}
