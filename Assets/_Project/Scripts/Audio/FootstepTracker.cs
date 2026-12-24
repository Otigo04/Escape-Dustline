using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Audio
{
    // Footsteps for every character with Health (player and enemies) without touching their movement code: it watches how
    // far each one moved and puts a step down every stride. Faster = longer stride, but more steps per second, and from
    // RunSpeed on the run variation. The surface comes from SurfaceMap. Enemies are quieter and only heard up close.
    public sealed class FootstepTracker
    {
        public const float RunSpeed = 2.8f * Dustline.World.Pace.Walk;
        public const float EnemyHearing = 16f;

        sealed class Walker
        {
            public Vector3 Last;
            public float Distance;
            public float Speed;
            public CharacterController Controller;
            public DodgeAbility Dodge;
            public PlayerController Mover;
            public bool Player;
        }

        static readonly string[,] Ids = BuildIds();

        readonly AudioService service;
        readonly Dictionary<Health, Walker> walkers = new Dictionary<Health, Walker>();
        readonly List<Health> stale = new List<Health>();
        float nextCleanup;

        public int StepsPlayed { get; private set; }
        public Surface LastPlayerSurface { get; private set; }

        public FootstepTracker(AudioService service) => this.service = service;

        static string[,] BuildIds()
        {
            int n = System.Enum.GetValues(typeof(Surface)).Length;
            var ids = new string[n, 2];
            for (int i = 0; i < n; i++)
            {
                var s = (Surface)i;
                string name = (s == Surface.Unknown ? Surface.Grass : s).ToString().ToLowerInvariant();
                ids[i, 0] = "step_" + name + "_walk";
                ids[i, 1] = "step_" + name + "_run";
            }

            return ids;
        }

        public static string StepId(Surface surface, bool run) => Ids[(int)surface, run ? 1 : 0];

        // Stride length (m) for a ground speed (m/s): short shuffles when creeping, long strides at a run.
        public static float Stride(float speed) => Mathf.Lerp(0.7f, 1.25f, Mathf.InverseLerp(0.5f, 4.5f, speed));

        public void Clear() => walkers.Clear();

        public void Update(float dt)
        {
            if (dt <= 0f)
                return;

            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
            {
                Health h = all[i];
                if (h == null || h.IsDead)
                    continue;

                Vector3 pos = h.transform.position;
                if (!walkers.TryGetValue(h, out Walker w))
                {
                    w = new Walker
                    {
                        Last = pos,
                        Controller = h.GetComponent<CharacterController>(),
                        Dodge = h.GetComponent<DodgeAbility>(),
                        Mover = h.GetComponent<PlayerController>(),
                        Player = h.Team == Team.Player
                    };
                    walkers[h] = w;
                    continue;
                }

                float moved = new Vector2(pos.x - w.Last.x, pos.z - w.Last.z).magnitude;
                float climb = Mathf.Abs(pos.y - w.Last.y);
                w.Last = pos;
                // in a boat, on a rope: moved along without a step
                if (moved > 3f || (w.Mover != null && w.Mover.Carried))
                {
                    w.Distance = 0f; // teleport
                    continue;
                }

                w.Speed = Mathf.Lerp(w.Speed, moved / dt, 1f - Mathf.Exp(-dt * 10f));
                bool airborne = (w.Controller != null && w.Controller.enabled && !w.Controller.isGrounded && climb > 0.02f) || climb > 0.25f;
                if ((w.Dodge != null && w.Dodge.IsDodging) || airborne)
                {
                    w.Distance = 0f;
                    continue;
                }

                if (w.Speed < 0.35f)
                {
                    // standing: the next start puts a foot down soon
                    w.Distance = Mathf.Max(w.Distance, Stride(1f) * 0.6f);
                    continue;
                }

                w.Distance += moved;
                float stride = Stride(w.Speed);
                if (w.Distance < stride)
                    continue;
                w.Distance -= stride;
                if (w.Distance > stride)
                    w.Distance = 0f;

                if (!w.Player && service.DistanceToListener(pos) > EnemyHearing)
                    continue;

                Surface surface = SurfaceMap.At(pos);
                if (w.Player)
                    LastPlayerSurface = surface;
                bool run = w.Speed >= RunSpeed;
                if (service.Play(service.Find(StepId(surface, run)), pos, w.Player ? 1f : 0.6f, w.Player ? 1f : 0.97f, 0f, false, false))
                    StepsPlayed++;
            }

            if (Time.unscaledTime >= nextCleanup)
            {
                nextCleanup = Time.unscaledTime + 5f;
                stale.Clear();
                foreach (KeyValuePair<Health, Walker> kv in walkers)
                    if (kv.Key == null || kv.Key.IsDead)
                        stale.Add(kv.Key);
                foreach (Health h in stale)
                    walkers.Remove(h);
            }
        }
    }

    // A bullet from an enemy that passes close by the player whizzes. Projectiles register when their tracer is made.
    public sealed class FlybyTracker
    {
        public const float Radius = 1.8f;

        struct Bullet
        {
            public Transform T;
            public float Closest;
            public bool Done;
        }

        readonly AudioService service;
        readonly List<Bullet> bullets = new List<Bullet>(32);

        public FlybyTracker(AudioService service) => this.service = service;

        public void Clear() => bullets.Clear();

        public void Track(Transform projectile)
        {
            if (projectile == null)
                return;
            for (int i = 0; i < bullets.Count; i++)
                if (bullets[i].T == projectile)
                    return;
            if (bullets.Count >= 48)
                bullets.RemoveAt(0);
            bullets.Add(new Bullet { T = projectile, Closest = float.MaxValue });
        }

        public void Update()
        {
            Transform player = service.Player;
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                Bullet b = bullets[i];
                if (b.T == null || b.Done || player == null)
                {
                    bullets.RemoveAt(i);
                    continue;
                }

                Vector3 d = b.T.position - player.position;
                float distance = new Vector2(d.x, d.z).magnitude;
                if (distance < b.Closest)
                {
                    b.Closest = distance;
                }
                else if (b.Closest < Radius)
                {
                    // it was close and now flies away: it missed
                    service.Play("bullet_whiz", b.T.position, 1f, 1f, 0.08f);
                    b.Done = true;
                }

                bullets[i] = b;
            }
        }
    }
}
