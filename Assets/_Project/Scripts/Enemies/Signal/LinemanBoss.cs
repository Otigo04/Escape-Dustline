using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Lineman of the west dish: kept the lines of the mountain alive and listens to nothing but the current any more.
    // Bolts out of his line gun, cables that split the square, and up on the ropes between three masts, where nothing
    // reaches him: a shot at the glowing mast of his rope brings him down, and there he lies open. From half his health on he
    // turns the great dish over the square; behind the concrete one is safe. What and when: LinemanPlan.
    public sealed class LinemanBoss : BossBase, IDamageModifier, IInvulnerable
    {
        [SerializeField, Min(0f)] float boltDamage = 30f;
        [SerializeField, Min(0f)] float cableDamage = 18f;
        [SerializeField, Min(0f)] float dropDamage = 26f;
        [SerializeField, Min(0f)] float buttDamage = 24f;
        [SerializeField, Min(0f)] float dishDamage = 36f;

        static readonly Color Copper = new Color(0.16f, 0.13f, 0.12f);

        sealed class Cable
        {
            public GroundMark Mark;
            public LineRenderer Line;
            public Vector3 From, Way;
            public float Length, Born;
            public bool On;
        }

        struct Falling
        {
            public GroundMark Mark;
            public Vector3 At;
            public float Lands;
            public bool On;
        }

        readonly Cable[] cables = new Cable[LinemanMath.Cables];
        readonly Falling[] drops = new Falling[3];
        readonly List<LinemanFuse> masts = new List<LinemanFuse>();
        readonly List<Vector3> feet = new List<Vector3>();
        readonly LinemanPlan plan = new LinemanPlan();

        LinemanOutfit outfit;
        CharacterController body;
        GroundMark lane, ring;
        LampmanBeam beam;
        LineRenderer line;
        Transform world, dish;
        Quaternion dishRest;
        Vector3 centre, aim, from, to;
        LinemanAttack attack;
        float start, step, cableHurts, dishHurts, dishFrom, dishSide, dishLooks, nextDrop, nextJag, floor;
        int shots, dropped, mastA, mastB;
        bool struck, aloft, falling, arena, hinted, wasLeashed;

        public override BossKind Kind => BossKind.Lineman;
        protected override float[] PhaseAt => LinemanPlan.Phases;
        protected override float VaultDamage => 24f;
        protected override string VaultLine => "Mind the gap.";
        // the plan decides how long he breathes
        protected override float Rest => 0f;

        // on the rope only: while he falls he can be hit already
        public bool IsInvulnerable => aloft && !falling;
        public bool IsAloft => aloft;
        public LinemanAttack Attack => attack;
        public IReadOnlyList<LinemanFuse> Masts => masts;
        public float DamageFactor(in DamageInfo info) => Busy ? LinemanMath.FactorOf(attack) : 1f;

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out outfit);
            TryGetComponent(out body);
            beam = new LampmanBeam(transform);
        }

        protected override void Start()
        {
            base.Start();
            world = new GameObject("Lineman Wires").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(world.gameObject, gameObject.scene);
            floor = AbilityFx.GroundUnder(transform).y;
            arena = gameObject.scene.name == SignalPlan.SceneName && BossMath.FlatDistance(Home, LinemanArena.Home) < 6f;
            centre = arena ? LinemanArena.Centre : new Vector3(Home.x, floor, Home.z);
            var placed = new List<Transform>();
            GameObject machines = arena ? GameObject.Find("Signal Machines") : null;
            if (machines != null)
                foreach (Transform t in machines.transform)
                    if (t.name == "LinePylon")
                        placed.Add(t);
            for (int i = 0; i < LinemanArena.Masts; i++)
            {
                Vector3 at = arena ? LinemanArena.Mast(i) : centre + LinemanMath.Turned(Vector3.forward, i * 120f) * 9f;
                Transform mast = placed.Find(t => BossMath.FlatDistance(t.position, at) < 1f);
                at.y = floor;
                LinemanFuse fuse = LinemanFuse.Create(mast, at, world);
                fuse.Broken += OnFuseBroken;
                masts.Add(fuse);
                feet.Add(at);
            }
            for (int i = 0; i < masts.Count; i++)
                Rope(feet[i], feet[(i + 1) % feet.Count]);
            GameObject great = arena ? GameObject.Find("west_dish") : null;
            dish = great != null ? HazardParts.Find(great.transform, "Anim_Turn") : null;
            if (dish != null)
                dishRest = dish.rotation;
            // the bowl of the model looks to -z
            dishLooks = 180f;
            line = AbilityFx.Line("Line", world, Copper, 0.07f, 2);
        }

        void Rope(Vector3 a, Vector3 b)
        {
            const int Points = 9;
            LineRenderer rope = AbilityFx.Line("Rope", world, Copper, 0.07f, Points);
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                rope.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.up * (8.1f - 0.9f * Mathf.Sin(t * Mathf.PI)));
            }
            rope.enabled = true;
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (MayAttack)
                Begin(plan.Next(now, distance, clearShot), target);
            if (!Busy)
                return false;
            float age = now - start;
            switch (attack)
            {
                case LinemanAttack.Bolt: Bolt(target, dt); break;
                case LinemanAttack.Cables: Lay(age, dt); break;
                case LinemanAttack.Butt: Butt(target, age, dt); break;
                case LinemanAttack.Wires: Wires(target, age, dt); break;
                case LinemanAttack.Open: Open(age, dt); break;
                case LinemanAttack.Dish: Dish(target, age, dt); break;
                default:
                    Hold(transform.position, 0f, dt);
                    if (age >= LinemanMath.RestSeconds)
                        Through();
                    break;
            }
            return true;
        }

        void Begin(LinemanAttack next, Health target)
        {
            // nothing to hide behind in another place
            if (next == LinemanAttack.Dish && !arena)
            {
                plan.Done(next, Time.time);
                return;
            }
            if (next == LinemanAttack.None)
                return;
            attack = next;
            start = step = Time.time;
            shots = 0;
            struck = false;
            aim = DirectionTo(target.transform.position);
            switch (next)
            {
                case LinemanAttack.Bolt:
                    AttackStarts("Hold still. You carry well.", AbilityFx.Current, LinemanMath.BoltWarn);
                    Show(BossMove.Snipe);
                    Sound("charge_beep", 1.2f, 0.7f);
                    break;
                case LinemanAttack.Cables:
                    AttackStarts("Do not step on the voice.", AbilityFx.Current, LinemanMath.CableThrow);
                    Show(BossMove.Snare);
                    break;
                case LinemanAttack.Rest:
                    AttackStarts("Wait. The drum is empty.", AbilityFx.Order, 0.3f);
                    Sound("reload_bolt", 0.8f);
                    break;
                case LinemanAttack.Butt:
                    AttackStarts("Off my line!", AbilityFx.Danger, LinemanMath.ButtWarn);
                    Show(BossMove.Butt);
                    break;
                case LinemanAttack.Dish:
                    AttackStarts("SHE IS TURNING. BEHIND THE CONCRETE, IF YOU CAN.", AbilityFx.Danger, LinemanMath.DishWarn);
                    Show(BossMove.Whistle);
                    ClearCables();
                    Self.KeepsTrack = true;
                    dishSide = Random.value < 0.5f ? -1f : 1f;
                    dishFrom = LinemanMath.Bearing(centre, target.transform.position) + 180f;
                    dishHurts = 0f;
                    Sound("turntable_turn", 0.7f);
                    break;
                case LinemanAttack.Wires:
                    AttackStarts("Going up. She sings up there.", AbilityFx.Order, 0.3f);
                    GoUp(target);
                    break;
            }
        }

        void Through()
        {
            plan.Done(attack, Time.time);
            AttackEnds();
        }

        protected override void PhaseStarted(int phase) => plan.WakeDish();

        // ----- the line gun -----

        void Bolt(Health target, float dt)
        {
            float warn = shots == 0 ? LinemanMath.BoltWarn : LinemanMath.BoltAgain, age = Time.time - step;
            if (age < warn - LinemanMath.BoltLock)
                aim = DirectionTo(target.transform.position);
            Hold(transform.position + aim, 3f, dt);
            Vector3 ground = AbilityFx.GroundUnder(transform);
            float free = AbilityFx.FreeWay(ground + Vector3.up * LinemanMath.LightHeight, aim, LinemanMath.BoltLength, 0.12f);
            lane ??= Keep(GroundMark.Lane(AbilityFx.Current));
            if (age < warn)
            {
                lane.ShowLane(ground, aim, LinemanMath.BoltHalf * 2f, free, age / warn);
                return;
            }
            if (!struck)
            {
                struck = true;
                lane.Hide();
                Vector3 muzzle = outfit != null ? outfit.Muzzle : HandPosition, end = ground + aim * free + Vector3.up * LinemanMath.LightHeight;
                for (int i = 0; i < 3; i++)
                    CombatFx.Arc(muzzle, end, AbilityFx.Current);
                HurtLane(ground, aim, free, LinemanMath.BoltHalf, boltDamage);
                CombatFx.Shake(0.25f, 0.1f);
                Sound("electric_zap", 0.9f);
                NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
            }
            if (age < warn + LinemanMath.BoltEnd)
                return;
            struck = false;
            step = Time.time;
            if (++shots >= LinemanMath.Bolts)
                Through();
            else
                Show(BossMove.Snipe, LinemanMath.BoltWarn - LinemanMath.BoltAgain);
        }

        bool HurtLane(Vector3 ground, Vector3 way, float length, float half, float damage)
        {
            bool hit = false;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim != Body && BossMath.InLane(ground, way, victim.transform.position, length, half) && AbilityFx.Hurt(victim, ground, damage, gameObject, Self.Faction))
                    hit = true;
            }
            return hit;
        }

        // ----- cables -----

        void Lay(float age, float dt)
        {
            Hold(transform.position + aim, 2f, dt);
            if (!struck && age >= LinemanMath.CableThrow)
            {
                struck = true;
                Sound("reload_bolt", 1.3f);
                Vector3 ground = AbilityFx.GroundUnder(transform);
                for (int i = 0; i < cables.Length; i++)
                {
                    Cable c = cables[i] ??= new Cable { Mark = GroundMark.Lane(AbilityFx.Current), Line = AbilityFx.Line("Cable", world, AbilityFx.Current, 0.12f, 14) };
                    c.From = ground;
                    c.Way = LinemanMath.CableWay(aim, i);
                    c.Length = AbilityFx.FreeWay(ground + Vector3.up * 0.5f, c.Way, LinemanMath.CableLength, 0.1f);
                    c.Born = Time.time;
                    c.On = true;
                }
            }
            if (age >= LinemanMath.Busy(LinemanAttack.Cables))
                Through();
        }

        // They lie there while he goes on: first they glow, then they are under current.
        void TickCables()
        {
            float now = Time.time;
            bool jag = now >= nextJag;
            if (jag)
                nextJag = now + 0.07f;
            foreach (Cable c in cables)
            {
                if (c == null || !c.On)
                    continue;
                float age = now - c.Born;
                if (age > LinemanMath.CableGlow + LinemanMath.CableLive)
                {
                    Cut(c);
                    continue;
                }
                bool live = age >= LinemanMath.CableGlow;
                c.Mark.ShowLane(c.From, c.Way, LinemanMath.CableHalf * 2f, c.Length, live ? 1f : age / LinemanMath.CableGlow);
                if (jag)
                    AbilityFx.Jag(c.Line, c.From + Vector3.up * 0.15f, c.From + c.Way * c.Length + Vector3.up * 0.15f, live ? 0.32f : 0.04f);
                if (live && now >= cableHurts && HurtLane(c.From, c.Way, c.Length, LinemanMath.CableHalf, cableDamage))
                {
                    cableHurts = now + LinemanMath.CableHurtsAgain;
                    Sound("electric_crackle", 1f);
                }
            }
        }

        static void Cut(Cable c)
        {
            c.On = false;
            c.Mark.Hide();
            if (c.Line != null)
                c.Line.enabled = false;
        }

        void ClearCables()
        {
            foreach (Cable c in cables)
                if (c != null)
                    Cut(c);
        }

        // ----- close -----

        void Butt(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            Hold(target.transform.position, age < LinemanMath.ButtWarn ? 0.6f : 0f, dt);
            ring ??= Keep(GroundMark.Disc(AbilityFx.Danger));
            if (age < LinemanMath.ButtWarn)
            {
                ring.ShowDisc(ground, LinemanMath.ButtRadius, age / LinemanMath.ButtWarn);
                return;
            }
            if (!struck)
            {
                struck = true;
                ring.Hide();
                AbilityFx.HurtCircle(ground, LinemanMath.ButtRadius, buttDamage, gameObject, Self.Faction, 9f);
                CombatFx.Shake(0.3f, 0.15f);
            }
            if (age >= LinemanMath.Busy(LinemanAttack.Butt))
                Through();
        }

        // ----- up on the wires -----

        void GoUp(Health target)
        {
            mastA = LinemanMath.FirstMast(feet, transform.position, target.transform.position);
            mastB = (mastA + 1) % masts.Count;
            from = transform.position;
            to = Middle(LinemanMath.OnRope(feet[mastA], feet[mastB], 0f));
            aloft = true;
            falling = false;
            nextDrop = Time.time + LinemanMath.ClimbSeconds + 0.4f;
            dropped = 0;
            Self.KeepsTrack = true;
            // nobody bumps into a man on a rope, and no bullet stops at him
            if (body != null)
                body.enabled = false;
            Charge();
            Sound("ropeway_run", 1.4f, 0.8f);
            if (hinted)
                return;
            hinted = true;
            BarkBubbles.Show(masts[mastB].transform, 3.4f, "SHOOT THE GLOWING MAST", AbilityFx.Current, true);
        }

        Vector3 Middle(Vector3 ground) => new Vector3(ground.x, floor + Storeys.CentreHeight * transform.lossyScale.y, ground.z);

        // The two masts of his rope are under current.
        void Charge()
        {
            for (int i = 0; i < masts.Count; i++)
                if (i == mastA || i == mastB)
                    masts[i].Charge();
                else
                    masts[i].Quiet();
        }

        void Wires(Health target, float age, float dt)
        {
            Self.AbilityFace(DirectionTo(target.transform.position), dt * 2f);
            if (falling)
            {
                Fall();
                return;
            }
            if (age < LinemanMath.ClimbSeconds)
            {
                float up = Mathf.SmoothStep(0f, 1f, age / LinemanMath.ClimbSeconds);
                Self.AbilityFly(Vector3.Lerp(from, to, up));
                Lift(LinemanMath.WireHeight * up);
                line.SetPosition(0, feet[mastA] + Vector3.up * 8f);
                line.SetPosition(1, transform.position + Vector3.up * (LinemanMath.WireHeight * up + 1f));
                line.enabled = true;
                step = Time.time;
                return;
            }
            line.enabled = false;
            float gone = (Time.time - step) / LinemanMath.RopeSeconds(feet[mastA], feet[mastB]);
            if (gone >= 1f && age < LinemanMath.ClimbSeconds + LinemanMath.WireSeconds)
            {
                // over the top of the mast onto the next rope
                mastA = mastB;
                mastB = (mastA + 1) % masts.Count;
                step = Time.time;
                gone = 0f;
                Charge();
            }
            Self.AbilityFly(Vector3.MoveTowards(transform.position, Middle(LinemanMath.OnRope(feet[mastA], feet[mastB], gone)), 12f * dt));
            Lift(LinemanMath.WireHeight);
            if (age >= LinemanMath.ClimbSeconds + LinemanMath.WireSeconds)
            {
                // nobody shot him down: he comes by himself, on his feet
                Falls(false);
                return;
            }
            if (Time.time < nextDrop)
                return;
            nextDrop = Time.time + LinemanMath.DropEvery;
            Drop(target);
        }

        void Drop(Health target)
        {
            int i = dropped++ % drops.Length;
            drops[i].Mark ??= GroundMark.Disc(AbilityFx.Current);
            drops[i].At = AbilityFx.GroundUnder(target.transform);
            drops[i].Lands = Time.time + LinemanMath.DropWarn;
            drops[i].On = true;
            Show(BossMove.Shot);
            Sound("charge_beep", 1.5f, 0.5f);
        }

        void TickDrops()
        {
            for (int i = 0; i < drops.Length; i++)
            {
                if (!drops[i].On)
                    continue;
                float left = drops[i].Lands - Time.time;
                drops[i].Mark.ShowDisc(drops[i].At, LinemanMath.DropRadius, 1f - left / LinemanMath.DropWarn);
                if (left > 0f)
                    continue;
                drops[i].On = false;
                drops[i].Mark.Hide();
                Vector3 above = aloft ? transform.position + Vector3.up * LinemanMath.WireHeight : drops[i].At + Vector3.up * 8f;
                for (int k = 0; k < 2; k++)
                    CombatFx.Arc(above, drops[i].At, AbilityFx.Current);
                CombatFx.Shock(drops[i].At, LinemanMath.DropRadius);
                AbilityFx.HurtCircle(drops[i].At, LinemanMath.DropRadius, dropDamage, gameObject, Self.Faction);
                Sfx.Play("electric_zap", drops[i].At, 1f, 1.1f);
            }
        }

        void OnFuseBroken(LinemanFuse fuse)
        {
            if (aloft && !falling && attack == LinemanAttack.Wires)
                Falls(true);
        }

        void Falls(bool shot)
        {
            falling = true;
            struck = shot;
            step = Time.time;
            from = transform.position;
            to = from;
            if (Storeys.Sample(new Vector3(from.x, floor + 0.1f, from.z), floor, 4f, out Vector3 free))
                to = Middle(free);
            foreach (LinemanFuse fuse in masts)
                fuse.Quiet();
            line.enabled = false;
            if (shot)
                AbilityFx.Shout(Self, "NO! She let go!", AbilityFx.Current);
        }

        void Fall()
        {
            float seconds = struck ? LinemanMath.FallSeconds : LinemanMath.DownSeconds, gone = Mathf.Clamp01((Time.time - step) / seconds);
            Self.AbilityFly(Vector3.Lerp(from, to, gone));
            Lift(LinemanMath.WireHeight * (1f - gone * gone));
            if (gone < 1f)
                return;
            Land();
            if (!struck)
            {
                Through();
                return;
            }
            attack = LinemanAttack.Open;
            start = Time.time;
            Show(BossMove.Stun);
            CombatFx.Shatter(AbilityFx.GroundUnder(transform), DestructibleKind.Sandbag, new Color(0.52f, 0.5f, 0.42f), 1.2f);
            CombatFx.Shake(0.45f, 0.2f);
            CombatFx.PlaySound(FxSynth.Sound.Explosion, transform.position, 0.5f, 1.2f);
        }

        // Back on the ground, however it came to it.
        void Land()
        {
            if (!aloft)
                return;
            aloft = falling = false;
            Lift(0f);
            Self.AbilityFly(to);
            if (body != null && !Body.IsDead)
                body.enabled = true;
        }

        void Open(float age, float dt)
        {
            Hold(transform.position, 0f, dt);
            if (age >= LinemanMath.OpenSeconds)
                Through();
        }

        // ----- the great dish -----

        void Dish(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.5f, dt);
            float gone = age - LinemanMath.DishWarn, angle = LinemanMath.DishAngle(dishFrom, dishSide, gone);
            dishLooks = Mathf.MoveTowardsAngle(dishLooks, angle, 90f * dt);
            if (dish != null)
                dish.rotation = Quaternion.Euler(0f, dishLooks - 180f, 0f) * dishRest;
            Vector3 way = LinemanMath.Turned(Vector3.forward, angle), eye = centre + way * LinemanMath.DishFrom + Vector3.up * LinemanMath.LightHeight;
            float free = AbilityFx.FreeWay(eye, way, LinemanMath.DishLength - LinemanMath.DishFrom, 0.12f);
            Vector3 ground = eye + Vector3.down * LinemanMath.LightHeight;
            lane ??= Keep(GroundMark.Lane(AbilityFx.Current));
            lane.ShowLane(ground, way, LinemanMath.DishHalf * 2f, free, Mathf.Clamp01(age / LinemanMath.DishWarn));
            if (gone < 0f)
            {
                beam.Aim(eye, eye + way * free, age / LinemanMath.DishWarn);
                return;
            }
            if (!struck)
            {
                struck = true;
                CombatFx.Shake(0.4f, 0.2f);
                Sound("electric_zap", 0.6f);
            }
            beam.Burn(eye, eye + way * free, LinemanMath.DishHalf * 1.6f);
            if (Time.time >= dishHurts && HurtLane(ground, way, free, LinemanMath.DishHalf, dishDamage))
                dishHurts = Time.time + LinemanMath.DishHurtsAgain;
            if (gone >= LinemanMath.DishSeconds)
                Through();
        }

        // ----- always -----

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;
            TickCables();
            TickDrops();
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            // the player is gone: nothing burns behind him, and the next fight begins from the start
            if (Busy)
                Break();
            ClearAll();
            plan.Reset();
        }

        void ClearAll()
        {
            ClearCables();
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i].On = false;
                drops[i].Mark?.Hide();
            }
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            if (aloft)
            {
                if (!falling)
                    Falls(false);
                Land();
            }
            beam?.Off();
            if (line != null)
                line.enabled = false;
            Self.KeepsTrack = false;
            attack = LinemanAttack.None;
        }

        protected override void Dead()
        {
            ClearAll();
            AbilityFx.Shout(Self, "...quiet. At last.", AbilityFx.Order);
        }

        protected override void OnDestroy()
        {
            foreach (Cable c in cables)
                c?.Mark.Destroy();
            foreach (Falling drop in drops)
                drop.Mark?.Destroy();
            if (world != null)
                Destroy(world.gameObject);
            base.OnDestroy();
        }

        void Sound(string id, float pitch, float volume = 1f) => Sfx.Play(id, transform.position, volume, pitch);
    }
}
