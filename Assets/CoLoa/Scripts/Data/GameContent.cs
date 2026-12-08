using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Kho dữ liệu game. Ưu tiên đọc các asset ScriptableObject trong Resources/CoLoa/Data
    /// (do công cụ "Co Loa/Build Project" sinh ra, có thể chỉnh trong Inspector).
    /// Nếu chưa có asset thì dùng bộ dữ liệu mặc định định nghĩa ngay trong code.
    /// </summary>
    public static class GameContent
    {
        public const string ResourcePath = "CoLoa/Data";

        static List<TowerData> towers;
        static List<EnemyData> enemies;
        static List<LevelData> levels;

        public static IReadOnlyList<TowerData> Towers { get { Load(); return towers; } }
        public static IReadOnlyList<EnemyData> Enemies { get { Load(); return enemies; } }
        public static IReadOnlyList<LevelData> Levels { get { Load(); return levels; } }

        public static EnemyData Enemy(string id) => Enemies.FirstOrDefault(e => e.id == id);
        public static LevelData Level(string id) => Levels.FirstOrDefault(l => l.id == id);
        public static LevelData LevelByNumber(int n) => Levels.FirstOrDefault(l => l.number == n);

        static void Load()
        {
            if (towers != null) return;
            towers = Resources.LoadAll<TowerData>(ResourcePath).OrderBy(t => t.order).ToList();
            enemies = Resources.LoadAll<EnemyData>(ResourcePath).ToList();
            levels = Resources.LoadAll<LevelData>(ResourcePath).OrderBy(l => l.number).ToList();
            if (towers.Count == 0) towers = CreateDefaultTowers();
            if (enemies.Count == 0) enemies = CreateDefaultEnemies();
            if (levels.Count == 0) levels = CreateDefaultLevels();
        }

        // ------------------------------------------------------------------ Trụ
        public static List<TowerData> CreateDefaultTowers()
        {
            TowerData T(string id, string name, string desc, TowerKind kind, int order, int cost, string key, params TowerLevel[] lv)
            {
                var t = ScriptableObject.CreateInstance<TowerData>();
                t.name = id; t.id = id; t.displayName = name; t.description = desc; t.kind = kind;
                t.order = order; t.cost = cost; t.hotkey = key; t.levels = lv;
                return t;
            }

            return new List<TowerData>
            {
                T("archer", "Chòi Cung Thủ", "Bắn nhanh, rẻ. Hợp để chặn bộ binh và kỵ binh.", TowerKind.Archer, 0, 70, "1",
                    new TowerLevel { range = 6.5f, damage = 14, fireRate = 1.25f },
                    new TowerLevel { upgradeCost = 60, range = 7f, damage = 22, fireRate = 1.4f },
                    new TowerLevel { upgradeCost = 90, range = 7.5f, damage = 34, fireRate = 1.6f }),
                T("crossbow", "Nỏ Thần", "Tầm rất xa, tên xuyên thủng nhiều địch và xuyên giáp tốt.", TowerKind.Crossbow, 1, 130, "2",
                    new TowerLevel { range = 10f, damage = 48, fireRate = 0.45f, pierce = 3 },
                    new TowerLevel { upgradeCost = 110, range = 11f, damage = 75, fireRate = 0.5f, pierce = 4 },
                    new TowerLevel { upgradeCost = 160, range = 12.5f, damage = 115, fireRate = 0.55f, pierce = 6 }),
                T("catapult", "Máy Bắn Đá", "Ném đá sát thương lan, mạnh khi địch đi thành đàn.", TowerKind.Catapult, 2, 110, "3",
                    new TowerLevel { range = 8f, damage = 32, fireRate = 0.4f, splashRadius = 2.4f },
                    new TowerLevel { upgradeCost = 100, range = 8.5f, damage = 50, fireRate = 0.45f, splashRadius = 2.7f },
                    new TowerLevel { upgradeCost = 150, range = 9f, damage = 76, fireRate = 0.5f, splashRadius = 3f }),
                T("drum", "Trống Đồng", "Tiếng trống làm chậm và gây sát thương mọi địch xung quanh.", TowerKind.Drum, 3, 90, "4",
                    new TowerLevel { range = 4.5f, damage = 6, fireRate = 0.8f, slow = 0.3f },
                    new TowerLevel { upgradeCost = 80, range = 5f, damage = 10, fireRate = 0.9f, slow = 0.38f },
                    new TowerLevel { upgradeCost = 120, range = 5.5f, damage = 16, fireRate = 1f, slow = 0.45f }),
            };
        }

        // ------------------------------------------------------------------ Địch
        public static List<EnemyData> CreateDefaultEnemies()
        {
            EnemyData E(string id, string name, EnemyKind kind, float hp, float speed, float armor, int reward, int dmg, float scale, bool boss = false)
            {
                var e = ScriptableObject.CreateInstance<EnemyData>();
                e.name = id; e.id = id; e.displayName = name; e.kind = kind; e.maxHp = hp; e.speed = speed;
                e.armor = armor; e.reward = reward; e.castleDamage = dmg; e.modelScale = scale; e.isBoss = boss;
                return e;
            }

            return new List<EnemyData>
            {
                E("footman", "Bộ binh", EnemyKind.Footman, 70, 2.2f, 0, 7, 1, 1f),
                E("cavalry", "Kỵ binh", EnemyKind.Cavalry, 55, 3.8f, 0, 9, 1, 1f),
                E("shield", "Khiên binh", EnemyKind.Shield, 150, 1.7f, 6, 13, 1, 1.05f),
                E("elephant", "Voi chiến", EnemyKind.Elephant, 600, 1.3f, 3, 40, 3, 1f),
                E("general", "Tướng giặc", EnemyKind.General, 5000, 1.0f, 8, 250, 10, 1.6f, true),
            };
        }

        // ------------------------------------------------------------------ Màn chơi
        public static List<LevelData> CreateDefaultLevels()
        {
            var l1 = Lvl("level1", 1, "Cửa Nam", "Quân giặc kéo đến cửa Nam thành Cổ Loa. Hãy dựng chòi canh và giữ vững cổng thành!",
                260, 20, 0.9f,
                new[]
                {
                    "TT.....T......TT..",
                    "S#######.....T....",
                    "T......#..........",
                    "..T....#...######.",
                    ".......#...#....#.",
                    "..######...#..T.#.",
                    "..#........#....#.",
                    "..#...T....#....#.",
                    "..##########....#.",
                    "T..H............C.",
                    "TT..R.......T...TT",
                },
                new[]
                {
                    "footman*6/1.3",
                    "footman*10/1.0",
                    "footman*6/1.0; cavalry*4/0.8+5",
                    "cavalry*8/0.7; footman*6/0.9+3",
                    "shield*4/1.6; footman*8/0.8+2",
                    "footman*10/0.6; shield*5/1.4+4; cavalry*6/0.6+8",
                    "shield*8/1.2; cavalry*10/0.5+6",
                    "footman*12/0.5; shield*6/1.0+4; elephant*1/1+10",
                });

            var l2 = Lvl("level2", 2, "Thành Ngoại", "Giặc chia hai ngả đánh vào vòng thành ngoài. Hai cánh quân sẽ hợp lại trước cổng.",
                300, 20, 1.0f,
                new[]
                {
                    "S###.....TT.....###S",
                    "...#............#...",
                    ".T.#..T......T..#.T.",
                    "...#######..#####...",
                    "....T....#..#....T..",
                    ".........####.......",
                    "..T.......#.....T...",
                    "...########.........",
                    "...#......R.........",
                    "...#....T....T....H.",
                    "...##############C..",
                    "TT...R....TT....R.TT",
                },
                new[]
                {
                    "footman*10/1.0",
                    "footman*8/1.0@0; cavalry*6/0.8@1+2",
                    "shield*4/1.5@0; shield*4/1.5@1; footman*8/0.7+4",
                    "cavalry*14/0.5",
                    "footman*12/0.6; shield*6/1.2+3; elephant*1/1@1+8",
                    "shield*10/1.0; cavalry*10/0.5+4",
                    "elephant*2/4.0; footman*16/0.5+2",
                    "cavalry*12/0.4@0; shield*8/1.0@1+2; elephant*1/1+10",
                    "shield*12/0.8; elephant*3/3.0+6",
                    "footman*20/0.35; cavalry*14/0.4+4; shield*10/0.8+8; elephant*3/2.5+14",
                });

            var l3 = Lvl("level3", 3, "Thành Nội", "Trận quyết chiến! Tướng giặc đích thân cầm quân đánh vào thành Nội. Nỏ Thần là hy vọng cuối cùng.",
                380, 20, 1.45f,
                new[]
                {
                    "T..S..T.......T....S",
                    "...#...........R...#",
                    ".T.#..T....T.......#",
                    "...#################",
                    ".T.........#.....T..",
                    "..##########...T....",
                    "..#........R........",
                    "..#....T.....T......",
                    "..################..",
                    ".T...............#..",
                    "....H....R.......#.T",
                    "...C##############..",
                    "TT...R....TT.....RTT",
                },
                new[]
                {
                    "footman*12/0.8",
                    "cavalry*10/0.6@0; footman*10/0.8@1",
                    "shield*8/1.2; footman*10/0.6+3",
                    "elephant*2/3.0; cavalry*10/0.5+3",
                    "shield*12/0.9@0; cavalry*12/0.5@1",
                    "footman*24/0.35; elephant*2/3.0+6",
                    "shield*14/0.7; cavalry*14/0.4+4",
                    "elephant*4/2.5; shield*10/0.8+5",
                    "cavalry*20/0.3@0; footman*20/0.3@1+2; elephant*2/3+8",
                    "shield*16/0.6; elephant*4/2.0+6",
                    "footman*20/0.3; cavalry*16/0.35+3; shield*14/0.6+6; elephant*4/2+10",
                    "general*1/1; shield*12/0.8+4; elephant*3/3+10; cavalry*16/0.4+14",
                });

            return new List<LevelData> { l1, l2, l3 };
        }

        static LevelData Lvl(string id, int number, string title, string story, int gold, int lives, float hpMul, string[] map, string[] waves)
        {
            var l = ScriptableObject.CreateInstance<LevelData>();
            l.name = id; l.id = id; l.number = number; l.title = title; l.story = story;
            l.startGold = gold; l.lives = lives; l.hpMultiplier = hpMul; l.map = map;
            l.waves = waves.Select(ParseWave).ToArray();
            return l;
        }

        /// <summary>
        /// Phân tích cú pháp mô tả đợt quân, ví dụ: "footman*10/0.8@1+3"
        /// = 10 bộ binh, cách nhau 0.8 giây, từ cổng 1, bắt đầu sau 3 giây. Các nhóm cách nhau dấu ';'.
        /// </summary>
        public static WaveData ParseWave(string text)
        {
            var groups = new List<SpawnGroup>();
            foreach (var raw in text.Split(';'))
            {
                var s = raw.Trim();
                if (s.Length == 0) continue;
                var g = new SpawnGroup();
                int plus = s.IndexOf('+');
                if (plus >= 0) { g.delay = float.Parse(s.Substring(plus + 1), System.Globalization.CultureInfo.InvariantCulture); s = s.Substring(0, plus); }
                int at = s.IndexOf('@');
                if (at >= 0) { g.spawnIndex = int.Parse(s.Substring(at + 1)); s = s.Substring(0, at); }
                int slash = s.IndexOf('/');
                if (slash >= 0) { g.interval = float.Parse(s.Substring(slash + 1), System.Globalization.CultureInfo.InvariantCulture); s = s.Substring(0, slash); }
                int star = s.IndexOf('*');
                g.enemyId = star >= 0 ? s.Substring(0, star) : s;
                g.count = star >= 0 ? int.Parse(s.Substring(star + 1)) : 1;
                groups.Add(g);
            }
            return new WaveData { groups = groups.ToArray() };
        }
    }
}
