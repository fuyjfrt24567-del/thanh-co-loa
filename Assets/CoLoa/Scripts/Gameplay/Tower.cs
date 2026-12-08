using System.Collections;
using UnityEngine;

namespace CoLoa
{
    /// <summary>
    /// Trụ phòng thủ. Mỗi khung hình: tìm mục tiêu trong tầm (ưu tiên địch đi xa nhất), xoay về phía mục tiêu
    /// và bắn theo tốc độ bắn. Trống Đồng thì phát sóng gây sát thương + làm chậm mọi địch xung quanh.
    /// </summary>
    public class Tower : MonoBehaviour
    {
        public TowerData Data { get; private set; }
        public int Level { get; private set; } = 1;
        public Vector2Int Cell { get; private set; }
        public TowerLevel Stats => Data.levels[Level - 1];
        public bool CanUpgrade => Level < Data.MaxLevel;
        public int UpgradeCost => CanUpgrade ? Data.levels[Level].upgradeCost : 0;
        public int SellValue => Mathf.FloorToInt(Data.TotalInvested(Level) * 0.7f);
        public int Kills { get; set; }
        public float DamageDealt { get; set; }

        LevelSession session;
        GameObject model;
        Transform head, muzzle, arm, drumTop;
        Enemy target;
        float cooldown;
        float retarget;

        public void Init(TowerData data, Vector2Int cell, LevelSession s)
        {
            Data = data;
            Cell = cell;
            session = s;
            Level = 1;
            cooldown = 0.3f;
            Rebuild();
            StartCoroutine(Pop());
        }

        public void Upgrade()
        {
            if (!CanUpgrade) return;
            Level++;
            var oldRot = head ? head.localRotation : Quaternion.identity;
            Rebuild();
            if (head) head.localRotation = oldRot;
            StartCoroutine(Pop());
        }

        void Rebuild()
        {
            if (model) Destroy(model);
            model = ModelFactory.Tower(Data.kind, Level, transform);
            head = model.transform.Find("Head");
            muzzle = head ? head.Find("Muzzle") : null;
            arm = head ? head.Find("Arm") : null;
            drumTop = head ? head.Find("Drum") : null;
        }

        IEnumerator Pop()
        {
            var t = model.transform;
            yield return Ease.Tween(0.35f, k => { if (t) t.localScale = new Vector3(1f, Mathf.LerpUnclamped(0.2f, 1f, k), 1f) * Mathf.LerpUnclamped(0.6f, 1f, k); }, Ease.OutBack, unscaled: false);
        }

        void Update()
        {
            if (session == null || !session.IsRunning) return;
            float dt = Time.deltaTime;
            cooldown -= dt;

            if (Data.kind == TowerKind.Drum)
            {
                if (cooldown <= 0 && AnyInRange())
                {
                    cooldown = 1f / Stats.fireRate;
                    DrumPulse();
                }
                return;
            }

            retarget -= dt;
            if (target == null || !target.Alive || !InRange(target) || retarget <= 0)
            {
                target = FindTarget();
                retarget = 0.25f;
            }
            if (target == null) return;

            // Xoay đầu trụ về phía mục tiêu (chỉ quay ngang)
            if (head)
            {
                var dir = target.transform.position - head.position;
                dir.y = 0;
                if (dir.sqrMagnitude > 0.01f)
                    head.rotation = Quaternion.Slerp(head.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-14f * dt));
            }

            if (cooldown <= 0)
            {
                cooldown = 1f / Stats.fireRate;
                Fire(target);
            }
        }

        bool InRange(Enemy e)
        {
            var d = e.transform.position - transform.position;
            d.y = 0;
            return d.sqrMagnitude <= Stats.range * Stats.range;
        }

        bool AnyInRange()
        {
            foreach (var e in Enemy.Active) if (InRange(e)) return true;
            return false;
        }

        /// <summary>Chọn mục tiêu: địch trong tầm gần thành nhất (quãng đường còn lại ngắn nhất).</summary>
        Enemy FindTarget()
        {
            Enemy best = null;
            float bestRemain = float.MaxValue;
            foreach (var e in Enemy.Active)
            {
                if (!InRange(e)) continue;
                if (e.RemainingDistance < bestRemain) { bestRemain = e.RemainingDistance; best = e; }
            }
            return best;
        }

        void Fire(Enemy t)
        {
            var origin = muzzle ? muzzle.position : transform.position + Vector3.up * 1.5f;
            switch (Data.kind)
            {
                case TowerKind.Archer:
                    session.Projectiles.Arrow(this, origin, t, Stats.damage);
                    AudioManager.PlayStatic(Sfx.Arrow, 0.35f, 0.15f, 0.05f);
                    break;
                case TowerKind.Crossbow:
                {
                    var dir = t.Center - origin;
                    dir.y = 0;
                    session.Projectiles.Bolt(this, origin, dir.normalized, Stats.range + 4f, Stats.damage, Stats.pierce);
                    AudioManager.PlayStatic(Sfx.Bolt, 0.6f);
                    StartCoroutine(Recoil());
                    break;
                }
                case TowerKind.Catapult:
                {
                    const float flight = 0.95f;
                    var landing = t.PredictPosition(flight);
                    session.Projectiles.Stone(this, origin, landing, flight, Stats.damage, Stats.splashRadius);
                    AudioManager.PlayStatic(Sfx.Catapult, 0.6f);
                    StartCoroutine(Swing());
                    break;
                }
            }
        }

        void DrumPulse()
        {
            float r = Stats.range;
            foreach (var e in Enemy.Active.ToArray())
            {
                if (!InRange(e)) continue;
                e.ApplySlow(Stats.slow, 1.6f);
                e.TakeDamage(Stats.damage, ignoreArmor: true);
                if (!e.Alive) Kills++;
                DamageDealt += Stats.damage;
            }
            Vfx.Shockwave(transform.position, r);
            AudioManager.PlayStatic(Sfx.Drum, 0.5f, 0.05f, 0.15f);
            if (drumTop) StartCoroutine(DrumBounce());
        }

        IEnumerator DrumBounce()
        {
            var t = drumTop;
            var baseScale = t.localScale;
            yield return Ease.Tween(0.25f, k =>
            {
                if (t) t.localScale = new Vector3(baseScale.x * (1f + 0.08f * (1 - k)), baseScale.y * (1f - 0.15f * (1 - k)), baseScale.z * (1f + 0.08f * (1 - k)));
            }, Ease.OutCubic, unscaled: false);
        }

        IEnumerator Recoil()
        {
            if (!head) yield break;
            var h = head;
            var basePos = h.localPosition;
            yield return Ease.Tween(0.25f, k => { if (h) h.localPosition = basePos - h.parent.InverseTransformDirection(h.forward) * 0.25f * (1 - k); }, Ease.OutCubic, unscaled: false);
        }

        IEnumerator Swing()
        {
            if (!arm) yield break;
            var a = arm;
            yield return Ease.Tween(0.18f, k => { if (a) a.localRotation = Quaternion.Euler(Mathf.Lerp(-25, 70, k), 0, 0); }, Ease.OutCubic, unscaled: false);
            yield return Ease.Tween(0.6f, k => { if (a) a.localRotation = Quaternion.Euler(Mathf.Lerp(70, -25, k), 0, 0); }, Ease.OutCubic, unscaled: false);
        }
    }
}
