using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace CoLoa
{
    /// <summary>
    /// Quản lý đạn của các trụ, dùng ObjectPool để tái sử dụng đối tượng:
    ///  - Mũi tên: bay đuổi theo mục tiêu (homing)
    ///  - Tên nỏ thần: bay thẳng, xuyên qua nhiều địch
    ///  - Đá: bay theo đường parabol, nổ gây sát thương lan
    /// </summary>
    public class Projectiles : MonoBehaviour
    {
        enum Kind { Arrow, Bolt, Stone }

        class Shot
        {
            public Kind kind;
            public Transform tr;
            public Tower owner;
            public Enemy target;
            public Vector3 lastTargetPos, start, end, dir;
            public float damage, speed, traveled, maxDistance, flight, time, splash;
            public int pierceLeft;
            public HashSet<Enemy> hit = new();
        }

        readonly List<Shot> live = new();
        readonly Dictionary<Kind, ObjectPool<Transform>> pools = new();
        LevelSession session;

        public void Init(LevelSession s)
        {
            session = s;
            pools[Kind.Arrow] = MakePool(() =>
            {
                var root = new GameObject("Arrow").transform;
                ModelFactory.Part(root, Shape.Cube, Vector3.zero, new Vector3(0.05f, 0.05f, 0.7f), Vector3.zero, Mats.Lit(Palette.Wood));
                ModelFactory.Part(root, Shape.Pyramid, new Vector3(0, 0, 0.35f), new Vector3(0.1f, 0.18f, 0.1f), new Vector3(90, 0, 0), Mats.Lit(Palette.Stone));
                return root;
            });
            pools[Kind.Bolt] = MakePool(() =>
            {
                var root = new GameObject("Bolt").transform;
                ModelFactory.Part(root, Shape.Cylinder, Vector3.zero, new Vector3(0.09f, 0.6f, 0.09f), new Vector3(90, 0, 0), Mats.Emissive(Palette.Gold, 1.5f));
                ModelFactory.Part(root, Shape.Pyramid, new Vector3(0, 0, 0.6f), new Vector3(0.2f, 0.3f, 0.2f), new Vector3(90, 0, 0), Mats.Lit(Palette.Bronze, 0.6f, 0.6f));
                return root;
            });
            pools[Kind.Stone] = MakePool(() =>
            {
                var root = new GameObject("Stone").transform;
                ModelFactory.Part(root, Shape.Sphere, Vector3.zero, Vector3.one * 0.5f, Vector3.zero, Mats.Lit(Palette.Stone));
                return root;
            });
        }

        ObjectPool<Transform> MakePool(System.Func<Transform> create) =>
            new(() => { var t = create(); t.SetParent(transform, false); return t; },
                t => t.gameObject.SetActive(true), t => t.gameObject.SetActive(false), t => { if (t) Destroy(t.gameObject); }, false, 16, 200);

        public void Arrow(Tower owner, Vector3 from, Enemy target, float damage)
        {
            var s = New(Kind.Arrow, owner, from);
            s.target = target;
            s.lastTargetPos = target.Center;
            s.damage = damage;
            s.speed = 24f;
        }

        public void Bolt(Tower owner, Vector3 from, Vector3 dir, float maxDistance, float damage, int pierce)
        {
            var s = New(Kind.Bolt, owner, from);
            s.dir = dir;
            s.maxDistance = maxDistance;
            s.damage = damage;
            s.pierceLeft = pierce;
            s.speed = 32f;
            s.tr.rotation = Quaternion.LookRotation(dir);
        }

        public void Stone(Tower owner, Vector3 from, Vector3 landing, float flight, float damage, float splash)
        {
            var s = New(Kind.Stone, owner, from);
            s.start = from;
            s.end = landing;
            s.flight = flight;
            s.damage = damage;
            s.splash = splash;
        }

        Shot New(Kind kind, Tower owner, Vector3 from)
        {
            var s = new Shot { kind = kind, owner = owner, tr = pools[kind].Get() };
            s.tr.position = from;
            live.Add(s);
            return s;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var s = live[i];
                bool done = s.kind switch
                {
                    Kind.Arrow => StepArrow(s, dt),
                    Kind.Bolt => StepBolt(s, dt),
                    _ => StepStone(s, dt)
                };
                if (done)
                {
                    pools[s.kind].Release(s.tr);
                    live.RemoveAt(i);
                }
            }
        }

        bool StepArrow(Shot s, float dt)
        {
            if (s.target != null && s.target.Alive) s.lastTargetPos = s.target.Center;
            var to = s.lastTargetPos - s.tr.position;
            float step = s.speed * dt;
            if (to.magnitude <= step + 0.15f)
            {
                if (s.target != null && s.target.Alive)
                {
                    Damage(s, s.target, false);
                    Vfx.Hit(s.lastTargetPos, Palette.Cream);
                }
                return true;
            }
            s.tr.position += to.normalized * step;
            s.tr.rotation = Quaternion.LookRotation(to);
            return false;
        }

        bool StepBolt(Shot s, float dt)
        {
            float step = s.speed * dt;
            s.tr.position += s.dir * step;
            s.traveled += step;
            var p = s.tr.position;
            foreach (var e in Enemy.Active.ToArray())
            {
                if (s.hit.Contains(e)) continue;
                var d = e.transform.position - p;
                d.y = 0;
                float radius = e.Data.kind == EnemyKind.Elephant || e.Data.isBoss ? 1.2f : 0.7f;
                if (d.sqrMagnitude > radius * radius) continue;
                s.hit.Add(e);
                Damage(s, e, true);
                Vfx.Hit(e.Center, Palette.Gold);
                if (--s.pierceLeft <= 0) return true;
            }
            return s.traveled >= s.maxDistance;
        }

        bool StepStone(Shot s, float dt)
        {
            s.time += dt;
            float k = Mathf.Clamp01(s.time / s.flight);
            var flat = Vector3.Lerp(s.start, s.end, k);
            float arc = 4f * k * (1 - k) * (3f + Vector3.Distance(s.start, s.end) * 0.25f);
            s.tr.position = flat + Vector3.up * (Mathf.Lerp(s.start.y, 0.3f, k) - flat.y + arc);
            s.tr.Rotate(400f * dt, 200f * dt, 0);
            if (k < 1f) return false;

            // Nổ: sát thương lan trong bán kính, giảm dần ra rìa
            foreach (var e in Enemy.Active.ToArray())
            {
                var d = e.transform.position - s.end;
                d.y = 0;
                float dist = d.magnitude;
                if (dist > s.splash) continue;
                float falloff = Mathf.Lerp(1f, 0.5f, dist / s.splash);
                Damage(s, e, false, falloff);
            }
            Vfx.Explosion(s.end, s.splash);
            Vfx.Shockwave(s.end, s.splash, 0.3f);
            AudioManager.PlayStatic(Sfx.Impact, 0.55f, 0.1f, 0.08f);
            session.Shake(0.15f);
            return true;
        }

        void Damage(Shot s, Enemy e, bool ignoreArmor, float mul = 1f)
        {
            e.TakeDamage(s.damage * mul, ignoreArmor);
            if (s.owner)
            {
                s.owner.DamageDealt += s.damage * mul;
                if (!e.Alive) s.owner.Kills++;
            }
            AudioManager.PlayStatic(Sfx.Hit, 0.25f, 0.2f, 0.05f);
        }

        public void Clear()
        {
            foreach (var s in live) pools[s.kind].Release(s.tr);
            live.Clear();
        }
    }
}
