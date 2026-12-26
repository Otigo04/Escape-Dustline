using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Coop
{
    // The enemies think on the device of the host. The others move the same figures the way they are told, let them shoot real
    // bullets (each device hurts only its own player) and send their hits over.
    public sealed partial class CoopRaid
    {
        const float EnemyEvery = 0.1f;
        // what one enemy takes in EnemyMove: number, place, yaw, flags
        const int MostInOne = 300, MoveBytes = 11;
        const float MusicWithin = 25f;

        sealed class Tracked
        {
            public int Id;
            public RangedEnemy Enemy;
            // host: what was said last
            public Vector3 Place;
            public float Yaw, Life = 1f;
            public int Flags = -1;
            public bool Down, Walks;
            // the others
            public CoopPath Path;
            public EnemyAvatar Avatar;
        }

        readonly Dictionary<int, Tracked> enemies = new Dictionary<int, Tracked>();
        readonly Dictionary<RangedEnemy, Tracked> numbers = new Dictionary<RangedEnemy, Tracked>();
        // the others: enemies of the map the host has not claimed yet
        readonly Dictionary<int, List<RangedEnemy>> unclaimed = new Dictionary<int, List<RangedEnemy>>();
        readonly List<Tracked> moved = new List<Tracked>();
        int nextEnemy = 1;
        float nextEnemies;

        public int EnemiesKnown => enemies.Count;

        void StartEnemies()
        {
            if (Host)
                RangedEnemy.Shot += OnEnemyShot;
        }

        void StopEnemies() => RangedEnemy.Shot -= OnEnemyShot;

        int NumberOf(RangedEnemy enemy) => enemy != null && numbers.TryGetValue(enemy, out Tracked t) ? t.Id : CoopCatalog.None;
        RangedEnemy EnemyOf(int id) => enemies.TryGetValue(id, out Tracked t) ? t.Enemy : null;

        void SettleEnemies()
        {
            if (Host)
            {
                CountEnemies();
                return;
            }
            foreach (SquadBrain brain in FindObjectsByType<SquadBrain>())
                brain.enabled = false;
            foreach (RangedEnemy enemy in new List<RangedEnemy>(RangedEnemy.Active))
            {
                int key = CoopCatalog.KeyOf(enemy);
                if (!unclaimed.TryGetValue(key, out List<RangedEnemy> same))
                    unclaimed[key] = same = new List<RangedEnemy>();
                same.Add(enemy);
            }
        }

        void TickEnemies()
        {
            if (!Host)
            {
                WalkEnemies();
                return;
            }
            if (Time.time < nextEnemies)
                return;
            nextEnemies = Time.time + EnemyEvery;
            CountEnemies();
            if (Running)
                TellEnemies();
        }

        // ----- host -----

        // Also those who come during the raid.
        void CountEnemies()
        {
            IReadOnlyList<RangedEnemy> all = RangedEnemy.Active;
            for (int i = 0; i < all.Count; i++)
            {
                RangedEnemy enemy = all[i];
                if (enemy == null || enemy.Definition == null || enemy.Health.IsDead || numbers.ContainsKey(enemy))
                    continue;
                var t = new Tracked { Id = nextEnemy++, Enemy = enemy, Place = enemy.transform.position };
                enemies[t.Id] = t;
                numbers[enemy] = t;
                enemy.Health.Died += _ => OnEnemyDown(t);
                if (Running)
                    SendEnemy(CoopOp.Others, t);
            }
        }

        static int FlagsOf(RangedEnemy enemy)
        {
            int flags = enemy.IsEngaged ? 1 : 0;
            if (enemy.Rest == null || !enemy.Rest.Resting)
                flags |= 2;
            if (enemy.TryGetComponent(out ExplosiveVest vest) && vest.IsLit)
                flags |= 4;
            return flags;
        }

        void SendEnemy(int to, Tracked t)
        {
            RangedEnemy e = t.Enemy;
            Send(to, CoopKind.Enemy, w.Clear().Short(t.Id).Int(CoopCatalog.KeyOf(e)).Short(catalog.Of(e.Definition)).Byte((int)e.Tier).Byte((int)e.Faction)
                .Place(e.transform.position).Angle(e.transform.eulerAngles.y).Float(e.Health.Max).Share(e.Health.Fraction).Byte(FlagsOf(e)));
        }

        void SendEnemies(int to)
        {
            foreach (Tracked t in enemies.Values)
                if (t.Down)
                    SendDown(to, t);
                else if (t.Enemy != null)
                    SendEnemy(to, t);
            Send(to, CoopKind.EnemiesDone);
        }

        // Once in a while also those who stand still: their last step may have been lost.
        void TellAllEnemies()
        {
            foreach (Tracked t in enemies.Values)
            {
                t.Flags = -1;
                t.Life = -1f;
            }
        }

        void TellEnemies()
        {
            moved.Clear();
            foreach (Tracked t in enemies.Values)
            {
                if (t.Down || t.Enemy == null)
                    continue;
                Transform body = t.Enemy.transform;
                int flags = FlagsOf(t.Enemy);
                bool walks = (body.position - t.Place).sqrMagnitude > 0.0009f;
                // whoever stops says so once more, otherwise the others see them go on for a moment
                if (walks || t.Walks || Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, t.Yaw)) > 2f || flags != t.Flags)
                {
                    t.Walks = walks;
                    t.Place = body.position;
                    t.Yaw = body.eulerAngles.y;
                    t.Flags = flags;
                    moved.Add(t);
                }
                float life = t.Enemy.Health.Fraction;
                if (Mathf.Abs(life - t.Life) > 0.001f)
                {
                    t.Life = life;
                    All(CoopKind.EnemyLife, w.Clear().Short(t.Id).Share(life));
                }
            }
            for (int from = 0; from < moved.Count; from += MostInOne)
            {
                int count = Mathf.Min(MostInOne, moved.Count - from);
                w.Clear().Short(count);
                for (int i = from; i < from + count; i++)
                    w.Short(moved[i].Id).Place(moved[i].Place).Angle(moved[i].Yaw).Byte(moved[i].Flags);
                w.Short(CoopTiming.Stamp(Time.unscaledTime));
                All(CoopKind.EnemyMove, w);
            }
        }

        void OnEnemyDown(Tracked t)
        {
            t.Down = true;
            t.Place = t.Enemy.transform.position;
            if (Running)
                SendDown(CoopOp.Others, t);
        }

        void SendDown(int to, Tracked t)
        {
            // cleared away already, with nothing on it: the others know, or never saw it
            if (t.Enemy == null)
                return;
            DamageInfo blow = t.Enemy.Health.LastDamage;
            Send(to, CoopKind.EnemyDown, w.Clear().Short(t.Id).Place(t.Place).Byte(SlotOf(KillCredit.Killer(blow))).Place(blow.HitPoint)
                .Byte((int)blow.Flags).Short(catalog.Of(blow.Weapon)));
        }

        int SlotOf(Health body)
        {
            if (body == null)
                return 255;
            if (body == manager.Player)
                return Me;
            foreach (CoopFriend friend in friends.Values)
                if (friend != null && friend.Body == body)
                    return friend.Slot;
            return 255;
        }

        void OnEnemyShot(RangedEnemy enemy, WeaponDefinition weapon, Vector3 origin, Vector3 aimed, float scatter)
        {
            if (Running && numbers.TryGetValue(enemy, out Tracked t))
                All(CoopKind.EnemyShot, w.Clear().Short(t.Id).Short(catalog.Of(weapon)).Place(origin).Unit(aimed).Float(scatter));
        }

        // A friend hit an enemy: here it counts, with everything the enemy wears.
        void OnHit(int from, CoopReader r)
        {
            RangedEnemy enemy = EnemyOf(r.UShort());
            float amount = r.Float();
            Vector3 at = r.Place();
            var flags = (DamageFlags)r.Byte();
            WeaponDefinition weapon = catalog.Weapon(r.UShort());
            var round = (AmmoTier)r.Byte();
            if (enemy == null || !(amount > 0f) || !friends.TryGetValue(from, out CoopFriend friend) || friend == null)
                return;
            enemy.Health.TakeDamage(new DamageInfo(Mathf.Min(amount, 10000f), Team.Player, at, friend.gameObject, flags, Faction.None, weapon, round));
        }

        // ----- the others -----

        void WalkEnemies()
        {
            CoopTiming host = TimingOf(0);
            host.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
            foreach (Tracked t in enemies.Values)
            {
                if (t.Down || t.Enemy == null || t.Path == null)
                    continue;
                t.Path.Tick(host.Shown, Time.unscaledDeltaTime);
                if (!t.Path.Known)
                    continue;
                t.Enemy.transform.SetPositionAndRotation(t.Path.Place, Quaternion.Euler(0f, t.Path.Yaw, 0f));
                if (t.Avatar != null)
                    t.Avatar.Walks = t.Path.Velocity;
            }
        }

        void HearEnemies(CoopKind kind, CoopReader r)
        {
            switch (kind)
            {
                case CoopKind.Enemy:
                    Claim(r);
                    break;

                case CoopKind.EnemiesDone:
                    // what the host does not have is not there
                    foreach (List<RangedEnemy> rest in unclaimed.Values)
                        foreach (RangedEnemy enemy in rest)
                            if (enemy != null)
                                Destroy(enemy.gameObject);
                    unclaimed.Clear();
                    break;

                case CoopKind.EnemyMove:
                    int count = r.UShort();
                    float at = Moment(0, r.After(count * MoveBytes));
                    for (int n = count; n > 0; n--)
                    {
                        int id = r.UShort();
                        Vector3 place = r.Place();
                        float yaw = r.Angle();
                        int flags = r.Byte();
                        if (enemies.TryGetValue(id, out Tracked t) && !t.Down)
                        {
                            t.Path.Put(at, place, yaw);
                            Told(t, flags);
                        }
                    }
                    break;

                case CoopKind.EnemyLife:
                    RangedEnemy hurt = EnemyOf(r.UShort());
                    if (hurt != null)
                        hurt.Health.Show(r.Share());
                    break;

                case CoopKind.EnemyShot:
                    RangedEnemy shooter = EnemyOf(r.UShort());
                    WeaponDefinition weapon = catalog.Weapon(r.UShort());
                    Vector3 origin = r.Place(), aimed = r.Unit();
                    if (shooter != null && weapon != null && !shooter.Health.IsDead)
                        shooter.Shoot(weapon, origin, aimed, r.Float());
                    break;

                case CoopKind.EnemyDown:
                    Fell(r);
                    break;
            }
        }

        // The same enemy as the one the map has placed here, or a new one.
        void Claim(CoopReader r)
        {
            int id = r.UShort(), key = r.Int(), kind = r.UShort();
            var tier = (EnemyTier)r.Byte();
            var faction = (Faction)r.Byte();
            Vector3 place = r.Place();
            float yaw = r.Angle(), most = r.Float(), share = r.Share();
            int flags = r.Byte();

            if (!enemies.TryGetValue(id, out Tracked t))
            {
                RangedEnemy enemy = null;
                if (unclaimed.TryGetValue(key, out List<RangedEnemy> same) && same.Count > 0)
                {
                    enemy = same[same.Count - 1];
                    same.RemoveAt(same.Count - 1);
                }
                if (enemy == null)
                {
                    string prefab = catalog.Prefab(kind);
                    enemy = prefab != null ? EnemyRoster.Spawn(prefab, tier, place, Quaternion.Euler(0f, yaw, 0f)) : null;
                    if (enemy == null)
                    {
                        Debug.LogWarning($"[Coop] enemy {id} of kind {kind} is unknown here");
                        return;
                    }
                }
                t = new Tracked { Id = id, Enemy = enemy, Path = new CoopPath(EnemyEvery * 1.2f), Avatar = enemy.GetComponent<EnemyAvatar>() };
                enemies[id] = t;
                numbers[enemy] = t;
                enemy.Health.Elsewhere = info => OnPuppetHit(t, info);
            }
            if (t.Down || t.Enemy == null)
                return;
            t.Enemy.SetTier(tier);
            t.Enemy.SetFaction(faction);
            if (!Mathf.Approximately(t.Enemy.Health.Max, most) && most > 0f)
                t.Enemy.Health.Configure(Team.Enemy, most);
            t.Enemy.Health.Show(share);
            t.Path.Put(TimingOf(0).Newest, place, yaw);
            Told(t, flags);
        }

        void Told(Tracked t, int flags)
        {
            bool near = manager.Player != null && (manager.Player.transform.position - t.Path.Newest).sqrMagnitude < MusicWithin * MusicWithin;
            t.Enemy.Told((flags & 1) != 0, near);
            if ((flags & 2) != 0 && t.Enemy.Rest != null)
                t.Enemy.Rest.Rise();
            if ((flags & 4) != 0 && t.Enemy.TryGetComponent(out ExplosiveVest vest))
                vest.LightFuse();
        }

        // Only the own hits go over: what a barrel or another enemy does, the host sees himself.
        void OnPuppetHit(Tracked t, DamageInfo info)
        {
            if (KillCredit.Killer(info) != manager.Player)
                return;
            Send(0, CoopKind.Hit, w.Clear().Short(t.Id).Float(info.Amount).Place(info.HitPoint).Byte((int)info.Flags).Short(catalog.Of(info.Weapon)).Byte((int)info.Round));
        }

        void Fell(CoopReader r)
        {
            int id = r.UShort();
            Vector3 place = r.Place();
            int slot = r.Byte();
            Vector3 at = r.Place();
            var flags = (DamageFlags)r.Byte();
            WeaponDefinition weapon = catalog.Weapon(r.UShort());
            if (!enemies.TryGetValue(id, out Tracked t) || t.Down)
                return;
            t.Down = true;
            if (t.Enemy == null)
                return;
            t.Enemy.transform.position = place;
            GameObject killer = slot == Me ? manager.Player.gameObject : friends.TryGetValue(slot, out CoopFriend friend) && friend != null ? friend.gameObject : null;
            t.Enemy.Health.Fall(new DamageInfo(t.Enemy.Health.Max, killer != null ? Team.Player : Team.Enemy, at, killer, flags, Faction.None, weapon));
        }
    }
}
