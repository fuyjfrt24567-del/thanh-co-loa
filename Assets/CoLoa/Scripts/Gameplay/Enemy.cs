using System.Collections.Generic;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Quân địch: di chuyển dọc theo các điểm mốc (waypoint) do A* tính sẵn, nhận sát thương,
    /// bị làm chậm, và gây mất máu thành khi lọt vào. Đối tượng được tái sử dụng qua pool.
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        /// <summary>Danh sách địch đang sống (trụ dùng để tìm mục tiêu).</summary>
        public static readonly List<Enemy> Active = new();
        /// <summary>Phóng to mô hình để dễ nhìn từ góc camera chiến thuật.</summary>
        public const float VisualScale = 1.35f;

        public EnemyData Data { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        /// <summary>Quãng đường đã đi được dọc theo lối đi (dùng để chọn mục tiêu "đi xa nhất").</summary>
        public float Distance { get; private set; }
        public bool Alive { get; private set; }
        public float RemainingDistance => totalLength - Distance;
        public float CurrentSpeed => Data.speed * (1f - slow);
        public Vector3 Center => transform.position + Vector3.up * (0.7f * Data.modelScale * VisualScale * HeightFactor);

        float HeightFactor => Data.kind == EnemyKind.Elephant ? 2f : Data.kind == EnemyKind.Cavalry ? 1.6f : 1f;

        LevelSession session;
        List<Vector3> path;
        float[] cumulative;
        float totalLength;
        float slow, slowTimer;
        float summonTimer;
        float flashTimer, punchTimer;
        float bobPhase;
        Transform body, hpBar, hpFill;
        Renderer[] renderers;
        MaterialPropertyBlock mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        Camera cam;

        /// <summary>Dựng mô hình một lần khi tạo đối tượng cho pool.</summary>
        public void Build(EnemyData data)
        {
            Data = data;
            var model = ModelFactory.Enemy(data.kind, transform);
            model.transform.localScale = Vector3.one * data.modelScale * VisualScale;
            body = model.transform.Find("Body");
            float barHeight = (data.kind switch { EnemyKind.Elephant => 2.9f, EnemyKind.Cavalry => 2.3f, _ => 1.65f }) * data.modelScale * VisualScale;
            hpBar = ModelFactory.HealthBar(transform, barHeight, data.isBoss ? 1.8f : 0.9f);
            hpFill = hpBar.Find("FillPivot");
            renderers = model.GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
        }

        public void Spawn(LevelSession s, List<Vector3> waypoints, float hpMultiplier, float startDistance = 0f)
        {
            session = s;
            path = waypoints;
            cumulative = new float[path.Count];
            totalLength = 0;
            for (int i = 1; i < path.Count; i++)
            {
                totalLength += Vector3.Distance(path[i - 1], path[i]);
                cumulative[i] = totalLength;
            }
            MaxHp = Hp = Data.maxHp * hpMultiplier;
            Distance = Mathf.Clamp(startDistance, 0, totalLength);
            slow = 0; slowTimer = 0; flashTimer = 0; punchTimer = 0;
            summonTimer = 5f;
            bobPhase = Random.value * 10f;
            Alive = true;
            cam = Camera.main;
            ClearFlash();
            UpdateBar();
            Place(0.0001f);
            Active.Add(this);
        }

        void Update()
        {
            if (!Alive) return;
            float dt = Time.deltaTime;

            if (slowTimer > 0) { slowTimer -= dt; if (slowTimer <= 0) slow = 0; }
            Distance += CurrentSpeed * dt;
            if (Distance >= totalLength) { ReachCastle(); return; }
            Place(dt);

            // Tướng giặc định kỳ gọi thêm quân
            if (Data.isBoss)
            {
                summonTimer -= dt;
                if (summonTimer <= 0)
                {
                    summonTimer = 7f;
                    session.SummonMinions(this, path, 3);
                }
            }

            // Hiệu ứng nháy sáng khi trúng đòn
            if (flashTimer > 0)
            {
                flashTimer -= dt;
                if (flashTimer <= 0) ClearFlash();
            }
            if (punchTimer > 0)
            {
                punchTimer -= dt;
                float k = Mathf.Clamp01(punchTimer / 0.12f);
                transform.localScale = Vector3.one * (1f + 0.12f * k);
            }
        }

        void LateUpdate()
        {
            if (!Alive || hpBar == null) return;
            if (cam == null) cam = Camera.main;
            if (cam) hpBar.rotation = cam.transform.rotation;
        }

        /// <summary>Đặt vị trí theo quãng đường đã đi; xoay mặt theo hướng di chuyển; nhún nhảy khi bước.</summary>
        void Place(float dt)
        {
            var (pos, dir) = Sample(Distance);
            transform.position = pos;
            if (dir.sqrMagnitude > 0.0001f)
            {
                var target = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, dt > 0.001f ? 1f - Mathf.Exp(-12f * dt) : 1f);
            }
            if (body)
            {
                bobPhase += dt * CurrentSpeed * 3.2f;
                float bob = Mathf.Abs(Mathf.Sin(bobPhase)) * 0.08f;
                body.localPosition = new Vector3(0, bob, 0);
                body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(bobPhase) * 4f);
            }
        }

        (Vector3 pos, Vector3 dir) Sample(float d)
        {
            if (path == null || path.Count == 0) return (transform.position, Vector3.forward);
            if (d <= 0) return (path[0], path.Count > 1 ? (path[1] - path[0]).normalized : Vector3.forward);
            for (int i = 1; i < path.Count; i++)
            {
                if (d <= cumulative[i])
                {
                    float seg = cumulative[i] - cumulative[i - 1];
                    float t = seg > 0 ? (d - cumulative[i - 1]) / seg : 0;
                    var dir = (path[i] - path[i - 1]).normalized;
                    return (Vector3.Lerp(path[i - 1], path[i], t), dir);
                }
            }
            return (path[^1], (path[^1] - path[^2]).normalized);
        }

        /// <summary>Vị trí dự đoán sau 't' giây (để máy bắn đá ngắm đón đầu).</summary>
        public Vector3 PredictPosition(float t) => Sample(Mathf.Min(totalLength, Distance + CurrentSpeed * t)).pos;

        public void TakeDamage(float amount, bool ignoreArmor = false)
        {
            if (!Alive) return;
            float dmg = Mathf.Max(1f, amount - (ignoreArmor ? Data.armor * 0.25f : Data.armor));
            Hp -= dmg;
            session?.RegisterDamage(dmg);
            Flash();
            UpdateBar();
            if (Hp <= 0) Die();
        }

        public void ApplySlow(float amount, float duration)
        {
            if (Data.isBoss) amount *= 0.5f; // tướng giặc kháng làm chậm
            if (amount >= slow) slow = amount;
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        void Flash()
        {
            flashTimer = 0.08f;
            punchTimer = 0.12f;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                mpb.SetColor(BaseColorId, Palette.Cream);
                r.SetPropertyBlock(mpb);
            }
        }

        void ClearFlash()
        {
            if (renderers == null) return;
            foreach (var r in renderers) if (r) r.SetPropertyBlock(null);
            transform.localScale = Vector3.one;
        }

        void UpdateBar()
        {
            if (hpFill == null) return;
            float k = Mathf.Clamp01(Hp / MaxHp);
            hpFill.localScale = new Vector3(k, 1, 1);
            hpBar.gameObject.SetActive(k < 0.999f || Data.isBoss);
        }

        void Die()
        {
            Alive = false;
            Active.Remove(this);
            Vfx.Death(transform.position, Palette.EnemyRed, Data.isBoss || Data.kind == EnemyKind.Elephant);
            session?.OnEnemyKilled(this);
            session?.ReleaseEnemy(this);
        }

        void ReachCastle()
        {
            Alive = false;
            Active.Remove(this);
            session?.OnEnemyReachedCastle(this);
            session?.ReleaseEnemy(this);
        }

        /// <summary>Gỡ khỏi danh sách khi màn chơi kết thúc / dọn dẹp.</summary>
        public void Despawn()
        {
            Alive = false;
            Active.Remove(this);
        }
    }
}
