using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace CoLoa
{
    /// <summary>
    /// Điều khiển một màn chơi: dựng bản đồ, tính đường đi (A*), sinh các đợt quân, quản lý vàng / máu thành,
    /// xây – nâng cấp – bán trụ, và xác định thắng / thua. Phát sự kiện để UI và hiệu ứng lắng nghe.
    /// </summary>
    public class LevelSession : MonoBehaviour
    {
        public const float WaveGap = 20f;
        public const float SellRatio = 0.7f;

        public LevelData Level { get; private set; }
        public GridMap Map { get; private set; }
        public readonly List<List<Vector3>> Paths = new();
        public Projectiles Projectiles { get; private set; }
        public Transform MapRoot { get; private set; }

        public int Gold { get; private set; }
        public int Lives { get; private set; }
        public int WavesStarted { get; private set; }
        public int Kills { get; private set; }
        public int GoldEarned { get; private set; }
        public float Elapsed { get; private set; }
        public float DamageTotal { get; private set; }
        public int TotalWaves => Level.waves.Length;
        /// <summary>Đếm ngược tới đợt sau; &lt; 0 nghĩa là đang chờ người chơi bấm bắt đầu hoặc đang ra quân.</summary>
        public float Countdown { get; private set; } = -1f;
        public bool WaitingFirstWave => WavesStarted == 0;
        public bool Spawning => activeGroups > 0;
        public bool Finished { get; private set; }
        public bool Won { get; private set; }
        public bool IsRunning => !Finished && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;
        public bool CanCallWave => !Finished && WavesStarted < TotalWaves && !Spawning;
        public IReadOnlyList<Tower> Towers => towers;

        public event Action Changed;
        public event Action<int> WaveStarted;
        public event Action CastleHit;
        public event Action<bool> Ended;

        readonly Dictionary<string, ObjectPool<Enemy>> enemyPools = new();
        readonly List<Tower> towers = new();
        Transform enemyRoot, towerRoot;
        int activeGroups;
        Vector3 castlePos;

        public void Setup(LevelData level)
        {
            Level = level;
            Enemy.Active.Clear();
            Map = new GridMap(level.map);
            MapRoot = MapBuilder.Build(Map, transform);
            castlePos = Map.ToWorld(Map.Castle);

            Paths.Clear();
            foreach (var s in Map.Spawns)
            {
                var cells = Pathfinder.FindPath(Map, s, Map.Castle);
                if (cells == null) { Debug.LogError($"[CoLoa] Không tìm được đường từ cổng {s} tới thành!"); continue; }
                Paths.Add(Pathfinder.ToWaypoints(Map, cells));
            }

            enemyRoot = new GameObject("Enemies").transform;
            enemyRoot.SetParent(transform, false);
            towerRoot = new GameObject("Towers").transform;
            towerRoot.SetParent(transform, false);
            Projectiles = new GameObject("Projectiles").AddComponent<Projectiles>();
            Projectiles.transform.SetParent(transform, false);
            Projectiles.Init(this);

            Gold = level.startGold;
            Lives = level.lives;
            WavesStarted = 0; Kills = 0; GoldEarned = 0; Elapsed = 0; DamageTotal = 0;
            Countdown = -1f;
            Finished = false;
            Changed?.Invoke();
        }

        void OnDestroy() => Enemy.Active.Clear();

        void Update()
        {
            if (!IsRunning) return;
            Elapsed += Time.deltaTime;

            if (Countdown > 0)
            {
                Countdown -= Time.deltaTime;
                if (Countdown <= 0) StartNextWave();
            }

            if (WavesStarted >= TotalWaves && !Spawning && Enemy.Active.Count == 0 && Lives > 0)
                Finish(true);
        }

        // ------------------------------------------------------------ Đợt quân
        /// <summary>Bắt đầu đợt kế tiếp. Gọi sớm khi đang đếm ngược sẽ được thưởng vàng.</summary>
        public void StartNextWave()
        {
            if (!CanCallWave) return;
            if (Countdown > 1f && WavesStarted > 0)
            {
                int bonus = Mathf.CeilToInt(Countdown) * 2;
                Earn(bonus);
                Vfx.FloatText(castlePos, $"+{bonus} gọi sớm", Palette.Gold, 1.2f);
                AudioManager.PlayStatic(Sfx.Coin);
            }
            int index = WavesStarted;
            WavesStarted++;
            Countdown = -1f;
            AudioManager.PlayStatic(Sfx.Horn, 0.7f, 0f);
            WaveStarted?.Invoke(index);
            Changed?.Invoke();

            float hpMul = Level.hpMultiplier * (1f + 0.09f * index);
            var wave = Level.waves[index];
            foreach (var g in wave.groups) StartCoroutine(RunGroup(g, hpMul));
        }

        IEnumerator RunGroup(SpawnGroup g, float hpMul)
        {
            activeGroups++;
            var data = GameContent.Enemy(g.enemyId);
            if (g.delay > 0) yield return new WaitForSeconds(g.delay);
            for (int i = 0; i < g.count && !Finished; i++)
            {
                if (data != null && Paths.Count > 0)
                {
                    int spawn = g.spawnIndex >= 0 ? g.spawnIndex % Paths.Count : i % Paths.Count;
                    SpawnEnemy(data, Paths[spawn], hpMul, 0f);
                }
                yield return new WaitForSeconds(g.interval);
            }
            activeGroups--;
            if (activeGroups == 0 && !Finished && WavesStarted < TotalWaves)
            {
                Countdown = WaveGap;
                Changed?.Invoke();
            }
        }

        Enemy SpawnEnemy(EnemyData data, List<Vector3> path, float hpMul, float startDistance)
        {
            if (!enemyPools.TryGetValue(data.id, out var pool))
            {
                pool = new ObjectPool<Enemy>(() =>
                {
                    var go = new GameObject(data.id);
                    go.transform.SetParent(enemyRoot, false);
                    var e = go.AddComponent<Enemy>();
                    e.Build(data);
                    return e;
                }, e => e.gameObject.SetActive(true), e => e.gameObject.SetActive(false), e => { if (e) Destroy(e.gameObject); }, false, 8, 300);
                enemyPools[data.id] = pool;
            }
            var enemy = pool.Get();
            enemy.Spawn(this, path, hpMul, startDistance);
            return enemy;
        }

        /// <summary>Tướng giặc gọi thêm bộ binh xuất hiện ngay sau lưng.</summary>
        public void SummonMinions(Enemy boss, List<Vector3> path, int count)
        {
            var footman = GameContent.Enemy("footman");
            if (footman == null) return;
            float hpMul = Level.hpMultiplier * (1f + 0.09f * Mathf.Max(0, WavesStarted - 1));
            for (int i = 0; i < count; i++)
                SpawnEnemy(footman, path, hpMul, boss.Distance - 0.9f * (i + 1));
            Vfx.Shockwave(boss.transform.position, 3f);
            Vfx.FloatText(boss.transform.position, "Gọi quân!", Palette.Danger, 1.1f);
            AudioManager.PlayStatic(Sfx.Horn, 0.4f, 0.1f);
        }

        public void ReleaseEnemy(Enemy e)
        {
            if (enemyPools.TryGetValue(e.Data.id, out var pool)) pool.Release(e);
            else Destroy(e.gameObject);
        }

        public void RegisterDamage(float d) => DamageTotal += d;

        public void OnEnemyKilled(Enemy e)
        {
            Kills++;
            Earn(e.Data.reward);
            Vfx.FloatText(e.transform.position, "+" + e.Data.reward, Palette.Gold, e.Data.isBoss ? 2f : 1f);
            Vfx.Coins(e.transform.position);
            AudioManager.PlayStatic(Sfx.EnemyDie, 0.45f, 0.15f, 0.05f);
            AudioManager.PlayStatic(Sfx.Coin, 0.3f, 0.1f, 0.06f);
            if (e.Data.isBoss) Shake(0.8f);
        }

        public void OnEnemyReachedCastle(Enemy e)
        {
            if (Finished) return;
            Lives = Mathf.Max(0, Lives - e.Data.castleDamage);
            Vfx.CastleSmoke(castlePos);
            Vfx.FloatText(castlePos, "-" + e.Data.castleDamage, Palette.Danger, 1.4f);
            AudioManager.PlayStatic(Sfx.CastleHit, 0.8f);
            Shake(0.35f + 0.1f * e.Data.castleDamage);
            CastleHit?.Invoke();
            Changed?.Invoke();
            if (Lives <= 0) Finish(false);
        }

        public void Shake(float strength)
        {
            if (CameraRig.Instance) CameraRig.Instance.Shake(strength);
        }

        // ------------------------------------------------------------ Kinh tế
        public bool CanAfford(int cost) => Gold >= cost;

        void Earn(int amount)
        {
            Gold += amount;
            GoldEarned += amount;
            Changed?.Invoke();
        }

        bool Spend(int amount)
        {
            if (Gold < amount) return false;
            Gold -= amount;
            Changed?.Invoke();
            return true;
        }

        // ------------------------------------------------------------ Trụ
        public bool CanBuildAt(Vector2Int cell) => Map.IsBuildable(cell);

        public Tower BuildTower(TowerData data, Vector2Int cell)
        {
            if (Finished || !Map.IsBuildable(cell) || !Spend(data.cost)) return null;
            var go = new GameObject("Tower_" + data.id);
            go.transform.SetParent(towerRoot, false);
            go.transform.position = Map.ToWorld(cell) + Vector3.up * 0.06f;
            var t = go.AddComponent<Tower>();
            t.Init(data, cell, this);
            Map.SetTower(cell, t);
            towers.Add(t);
            Vfx.BuildDust(go.transform.position);
            AudioManager.PlayStatic(Sfx.Build, 0.8f);
            Changed?.Invoke();
            return t;
        }

        public bool UpgradeTower(Tower t)
        {
            if (Finished || t == null || !t.CanUpgrade || !Spend(t.UpgradeCost)) return false;
            t.Upgrade();
            Vfx.BuildDust(t.transform.position);
            Vfx.FloatText(t.transform.position + Vector3.up, "Cấp " + t.Level, Palette.Gold, 1.1f);
            AudioManager.PlayStatic(Sfx.Build, 0.8f);
            Changed?.Invoke();
            return true;
        }

        public void SellTower(Tower t)
        {
            if (Finished || t == null) return;
            int value = t.SellValue;
            Map.SetTower(t.Cell, null);
            towers.Remove(t);
            Gold += value;
            Vfx.FloatText(t.transform.position, "+" + value, Palette.Gold, 1.1f);
            Vfx.BuildDust(t.transform.position);
            AudioManager.PlayStatic(Sfx.Sell, 0.7f);
            Destroy(t.gameObject);
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ Kết thúc & tính điểm
        void Finish(bool won)
        {
            if (Finished) return;
            Finished = true;
            Won = won;
            StopAllCoroutines();
            activeGroups = 0;
            Ended?.Invoke(won);
        }

        /// <summary>Bỏ cuộc giữa chừng (về menu) – vẫn ghi nhận trận đấu.</summary>
        public void Abandon()
        {
            if (Finished) return;
            Finished = true;
            Won = false;
            StopAllCoroutines();
        }

        public int WavesCleared => Won ? TotalWaves : Mathf.Max(0, WavesStarted - 1);

        /// <summary>Số sao: thắng và còn ≥90% máu thành = 3 sao, ≥50% = 2 sao, còn lại 1 sao.</summary>
        public int Stars
        {
            get
            {
                if (!Won) return 0;
                float k = (float)Lives / Level.lives;
                return k >= 0.9f ? 3 : k >= 0.5f ? 2 : 1;
            }
        }

        /// <summary>Điểm = vàng kiếm được × 10 + máu thành × 150 + thưởng thắng (1500 × số màn) / số đợt đã qua × 60.</summary>
        public int Score => GoldEarned * 10 + Lives * 150 + (Won ? 1500 * Level.number : WavesCleared * 60);
    }
}
