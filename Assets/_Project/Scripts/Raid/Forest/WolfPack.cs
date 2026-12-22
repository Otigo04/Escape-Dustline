using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // A pack of wolves, or the hounds of the Poacher: puts them up out of the player's sight, notices prey, noise and
    // trails, asks WolfPackMind what to do and moves the animals (Wolf).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class WolfPack : MonoBehaviour
    {
        const float LookSeconds = 0.25f;
        // Wolves hear further than people: they also hear what is loud this far away from them.
        const float Ears = 14f;
        // a wolf that was hurt goes for whoever did it, however far away
        const float GrudgeSeconds = 8f;
        const float SpawnDistance = 14f, SpawnSearch = 36f;
        // a little beyond the edge of the picture counts as seen
        const float ScreenMargin = -0.08f;
        const float TrailRadius = 7f;
        const float Middle = 1.12f;
        const float LeaveAfter = 3f;

        static readonly List<WolfPack> packs = new List<WolfPack>();
        static WolfContent content;
        // reused for the search of a place
        static NavMeshPath probe;

        Wolf[] wolves = new Wolf[0];
        bool[] present = new bool[0];
        WolfSense[] senses = new WolfSense[0];
        readonly List<WolfPrey> prey = new List<WolfPrey>(16);
        readonly List<Health> bodies = new List<Health>(16);
        WolfPackMind mind;
        bool hunts, hounds;
        Health player, grudge;
        float nextLook, lastEar, grudgeUntil;
        bool hasTrail;
        Vector3 trail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            packs.Clear();
            content = null;
            probe = null;
        }

        // Do not modify.
        public static IReadOnlyList<WolfPack> All => packs;

        // Living ones, without those that ran away.
        public int Alive { get; private set; }
        public PackMood Mood => mind != null ? mind.Mood : PackMood.Roam;
        public bool IsHounds => hounds;
        // the middle of the living ones, the last place when all are gone
        public Vector3 Position { get; private set; }

        // Puts up a pack near a place, on walkable ground the player cannot see. The first of four or more is the alpha.
        // hunts: it goes for the player wherever he is, and its alpha carries good loot. It may be fewer than asked for
        // (WolfRules.MostAlive); null when there is room for none, or without the content.
        public static WolfPack Spawn(Vector3 at, int count, bool hunts) => Create(at, count, hunts, false);

        // The dogs of the Poacher: only after the player, not afraid of fire, and they never run.
        public static WolfPack SpawnHounds(Vector3 at, int count) => Create(at, count, false, true);

        // The nearest living wild wolf in range, for raiders looking for a target. Null without one.
        public static Health Threat(Vector3 from, float range)
        {
            Health best = null;
            for (int p = 0; p < packs.Count; p++)
            {
                WolfPack pack = packs[p];
                if (pack.hounds)
                    continue;
                for (int i = 0; i < pack.wolves.Length; i++)
                {
                    if (!pack.Living(i))
                        continue;
                    float distance = WolfRules.Flat(from, pack.wolves[i].transform.position);
                    if (distance > range)
                        continue;
                    range = distance;
                    best = pack.wolves[i].Health;
                }
            }
            return best;
        }

        public static int AliveTotal
        {
            get
            {
                int n = 0;
                for (int i = 0; i < packs.Count; i++)
                    n += packs[i].Alive;
                return n;
            }
        }

        // The round it walks while nothing happens (ForestLayout.WolfPaths).
        public void Walk(IReadOnlyList<Vector3> waypoints) => mind?.Walk(waypoints);

        // ----- putting up -----

        static WolfPack Create(Vector3 at, int count, bool hunts, bool hounds)
        {
            if (content == null)
                content = WolfContent.Load();
            if (content == null || content.Prefab(hounds ? WolfKind.Hound : WolfKind.Wolf) == null)
            {
                Debug.LogWarning("No wolves: run Dustline > Build Wolves.");
                return null;
            }

            Camera cam = Camera.main;
            Health player = FindPlayer();
            int alive = AliveTotal;
            if ((hunts || hounds) && count > WolfRules.MostAlive - alive)
                alive -= CallOff(count - (WolfRules.MostAlive - alive), cam, player);
            count = WolfRules.Room(alive, count);
            if (count == 0 || !FindPlace(at, 0f, SpawnSearch, cam, player, out Vector3 first))
                return null;

            var spots = new List<Vector3> { first };
            for (int i = 1; i < count; i++)
                if (FindPlace(first, 1.4f * i, 1.4f * i + 6f, cam, player, out Vector3 spot))
                    spots.Add(spot);

            var pack = new GameObject(hounds ? "Hounds" : "Wolf Pack").AddComponent<WolfPack>();
            pack.transform.position = first;
            pack.Fill(at, spots, hunts, hounds, player);
            return pack;
        }

        void Fill(Vector3 home, List<Vector3> spots, bool hunting, bool dogs, Health target)
        {
            hunts = hunting;
            hounds = dogs;
            player = target;
            int count = spots.Count;
            wolves = new Wolf[count];
            present = new bool[count];
            senses = new WolfSense[count];
            mind = new WolfPackMind(count, home, hunts, hounds, Random.Range(1, int.MaxValue));
            for (int i = 0; i < count; i++)
            {
                WolfKind kind = hounds ? WolfKind.Hound : i == 0 && (count >= 4 || hunts) ? WolfKind.Alpha : WolfKind.Wolf;
                wolves[i] = Instantiate(content.Prefab(kind), spots[i] + Vector3.up * Middle, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
                present[i] = true;
                wolves[i].Hurt += OnHurt;
                wolves[i].Health.Died += OnDied;
                for (int k = 0; k < i; k++)
                    Physics.IgnoreCollision(wolves[i].Controller, wolves[k].Controller);
            }
            Alive = count;
            Position = spots[0];
            lastEar = Time.time;
        }

        // Wild wolves nobody sees make room for a hunting pack: they are the ones that come along. Returns how many left.
        static int CallOff(int wish, Camera cam, Health player)
        {
            int left = 0;
            for (int p = 0; p < packs.Count; p++)
            {
                WolfPack pack = packs[p];
                if (pack.hounds || pack.hunts || pack.Mood == PackMood.Hunt)
                    continue;
                for (int i = 0; i < pack.wolves.Length && left < wish; i++)
                {
                    if (!pack.Living(i) || !Hidden(pack.wolves[i].transform.position, cam, player))
                        continue;
                    pack.Leave(i);
                    left++;
                }
            }
            return left;
        }

        // Not in the picture and not close to the player.
        static bool Hidden(Vector3 p, Camera cam, Health player)
        {
            if (player != null && WolfRules.Flat(p, player.transform.position) < SpawnDistance)
                return false;
            return cam == null || (!RangedEnemy.IsOnScreen(cam, p, ScreenMargin) && !RangedEnemy.IsOnScreen(cam, p + Vector3.up * 1.3f, ScreenMargin));
        }

        // The hidden place closest to a point, in rings around it, with a way to the player.
        static bool FindPlace(Vector3 at, float from, float to, Camera cam, Health player, out Vector3 place)
        {
            float turn = Random.Range(0f, 360f);
            for (float r = from; r <= to; r += 3f)
            {
                int tries = r < 0.1f ? 1 : 10;
                for (int i = 0; i < tries; i++)
                {
                    Vector3 p = at + Quaternion.Euler(0f, turn + i * 360f / tries, 0f) * Vector3.forward * r;
                    p.y = 0f;
                    if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) || !Hidden(hit.position, cam, player)
                        || BurningFires.Near(hit.position, WolfRules.FireDistance) || !Reaches(hit.position, player))
                        continue;
                    place = hit.position;
                    return true;
                }
            }
            place = at;
            return false;
        }

        static bool Reaches(Vector3 from, Health player)
        {
            if (player == null || !NavMesh.SamplePosition(player.transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                return true;
            probe ??= new NavMeshPath();
            return NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, probe) && probe.status == NavMeshPathStatus.PathComplete;
        }

        static Health FindPlayer()
        {
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].Team == Team.Player && !all[i].IsDead)
                    return all[i];
            return null;
        }

        // ----- every frame -----

        void OnEnable() => packs.Add(this);

        void OnDisable() => packs.Remove(this);

        bool Living(int i) => present[i] && wolves[i] != null && !wolves[i].Health.IsDead;

        void Update()
        {
            if (mind == null)
                return;
            float now = Time.time, dt = Time.deltaTime;
            if (now >= nextLook)
            {
                nextLook = now + LookSeconds;
                Look(now);
            }

            Vector3 middle = Vector3.zero;
            int alive = 0;
            for (int i = 0; i < wolves.Length; i++)
            {
                senses[i].Alive = Living(i);
                if (!senses[i].Alive)
                    continue;
                senses[i].Position = wolves[i].transform.position;
                senses[i].Held = wolves[i].IsHeld;
                middle += senses[i].Position;
                alive++;
            }
            Alive = alive;
            if (alive > 0)
                Position = middle / alive;

            // where they are now, who died or left since the last look is gone
            for (int i = prey.Count - 1; i >= 0; i--)
            {
                if (bodies[i] == null || bodies[i].IsDead)
                {
                    prey.RemoveAt(i);
                    bodies.RemoveAt(i);
                    continue;
                }
                WolfPrey p = prey[i];
                p.Position = bodies[i].transform.position;
                prey[i] = p;
            }

            mind.Tick(now, senses, prey, BurningFires.All, hasTrail, trail);
            Health target = Target();
            for (int i = 0; i < wolves.Length; i++)
            {
                if (senses[i].Alive)
                    wolves[i].Drive(mind.OrderOf(i), wolves, target, now, dt);
                else if (present[i] && wolves[i] != null)
                    wolves[i].Lie(dt);
            }
        }

        void LateUpdate()
        {
            if (mind == null)
                return;
            float dt = Time.deltaTime;
            for (int i = 0; i < wolves.Length; i++)
                if (Living(i))
                    wolves[i].Watch(mind.OrderOf(i), dt);
        }

        Health Target()
        {
            for (int i = 0; i < prey.Count; i++)
                if (prey[i].Id == mind.PreyId)
                    return bodies[i];
            return null;
        }

        // ----- a few times a second -----

        void Look(float now)
        {
            if (Alive == 0)
                return;
            if (player == null || player.IsDead)
                player = FindPlayer();
            for (int i = 0; i < wolves.Length; i++)
                if (Living(i))
                    wolves[i].Notice();

            prey.Clear();
            bodies.Clear();
            float sight = Mathf.Max(0.3f, RangedEnemy.SightScale());
            if (player != null && (hunts || Notices(player, sight)))
                Add(player, true);
            if (!hounds)
            {
                IReadOnlyList<RangedEnemy> all = RangedEnemy.Active;
                for (int i = 0; i < all.Count; i++)
                {
                    RangedEnemy enemy = all[i];
                    // not the boss, and nobody who stands frozen far away from the player
                    if (enemy == null || enemy.Asleep || enemy.Health.IsDead || !Factions.Hostile(Wolf.Wild, enemy.Faction)
                        || (enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss) || !Notices(enemy.Health, sight))
                        continue;
                    Add(enemy.Health, false);
                }
            }

            Health target = Target();
            for (int i = 0; i < wolves.Length; i++)
                if (Living(i))
                    senses[i].ClearWay = target != null && Clear(wolves[i].Ground, target.transform.position);

            Listen(now);
            hasTrail = false;
            if (mind.Mood == PackMood.Alert && SnowTracks.Current != null && mind.Leader >= 0 && Living(mind.Leader))
                hasTrail = SnowTracks.Current.TryFollow(wolves[mind.Leader].Ground, TrackKind.Player, TrailRadius, out trail);
            if (mind.Mood == PackMood.Flee)
                SlipAway(now);
        }

        bool Notices(Health body, float sight)
        {
            if (body == grudge && Time.time < grudgeUntil)
                return true;
            // hounds were sent: they start from further away
            float range = (body.GetHashCode() == mind.PreyId || hounds ? WolfRules.LoseSight : WolfRules.Sight) * sight * (hounds ? 1.6f : 1f);
            for (int i = 0; i < wolves.Length; i++)
                if (Living(i) && WolfRules.Flat(wolves[i].transform.position, body.transform.position) <= range)
                    return true;
            return false;
        }

        void Add(Health body, bool isPlayer)
        {
            Vector3 speed = body.TryGetComponent(out CharacterController walker) ? walker.velocity : Vector3.zero;
            speed.y = 0f;
            prey.Add(new WolfPrey { Id = body.GetHashCode(), Position = body.transform.position, Velocity = speed, IsPlayer = isPlayer });
            bodies.Add(body);
        }

        // No wall, tree or cliff on the straight way. Without a NavMesh: open.
        static bool Clear(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit a, 1f, NavMesh.AllAreas) || !NavMesh.SamplePosition(new Vector3(to.x, a.position.y, to.z), out NavMeshHit b, 1f, NavMesh.AllAreas))
                return true;
            return !NavMesh.Raycast(a.position, b.position, out _, NavMesh.AllAreas);
        }

        void Listen(float now)
        {
            float since = lastEar;
            lastEar = now;
            bool heard = NoiseBus.Heard(Position, since, out Vector3 at)
                         || NoiseBus.Heard(Position + Vector3.forward * Ears, since, out at) || NoiseBus.Heard(Position + Vector3.back * Ears, since, out at)
                         || NoiseBus.Heard(Position + Vector3.right * Ears, since, out at) || NoiseBus.Heard(Position + Vector3.left * Ears, since, out at);
            if (heard)
                mind.Hear(at);
        }

        // Fleeing wolves are gone as soon as nobody sees them.
        void SlipAway(float now)
        {
            Camera cam = Camera.main;
            for (int i = 0; i < wolves.Length; i++)
                if (Living(i) && now - mind.OrderOf(i).Since > LeaveAfter && Hidden(wolves[i].transform.position, cam, player))
                    Leave(i);
        }

        void Leave(int i)
        {
            present[i] = false;
            Alive = Mathf.Max(0, Alive - 1);
            Destroy(wolves[i].gameObject);
        }

        // ----- hurt and dead -----

        void OnHurt(Wolf wolf, DamageInfo info)
        {
            Health source = KillCredit.IsPlayerKill(info) ? player : info.Source != null && info.Source.TryGetComponent(out Health shooter) ? shooter : null;
            // hounds do not turn against the raiders
            if (source == null || (hounds && source != player))
                return;
            grudge = source;
            grudgeUntil = Time.time + GrudgeSeconds;
            mind.Provoke();
        }

        void OnDied(Health body)
        {
            Alive = Mathf.Max(0, Alive - 1);
            if (hounds)
                return;
            for (int i = 0; i < wolves.Length; i++)
                if (wolves[i] != null && wolves[i].Health == body)
                {
                    bool alpha = wolves[i].Kind == WolfKind.Alpha;
                    wolves[i].LeaveBody(alpha ? content.alphaCorpse : content.corpse, alpha && hunts ? content.moonLoot : null);
                }
        }
    }
}
