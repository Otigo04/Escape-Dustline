using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Weatherman of the weather garden: foretold the weather until he decided to make it himself. His umbrella stops
    // nearly everything from the front. The lightning strikes the highest point beside him: lure him to a lightning rod and it
    // goes through him and breaks the umbrella. In the fog he is gone, only his barometer ticks. From 40 % on a balloon
    // carries him; shoot its rope. What and when: WeathermanPlan.
    public sealed class WeathermanBoss : BossBase, IDamageModifier, IInvulnerable
    {
        [SerializeField, Min(0f)] float gustDamage = 22f;
        [SerializeField, Min(0f)] float hailDamage = 26f;
        [SerializeField, Min(0f)] float stormDamage = 48f;
        [SerializeField, Min(0f)] float boltDamage = 24f;
        [SerializeField, Min(0f)] float slamDamage = 34f;

        static readonly Color Ice = new Color(0.72f, 0.88f, 1f), Flash1 = new Color(0.8f, 0.9f, 1f);

        readonly WeathermanPlan plan = new WeathermanPlan();
        readonly BossDrops hail = new BossDrops(WeathermanMath.HailStones, Ice, WeathermanMath.HailRadius, WeathermanMath.HailWarn);
        readonly BossDrops bolts = new BossDrops(4, AbilityFx.Current, WeathermanMath.BoltRadius, WeathermanMath.BoltWarn);
        readonly EnemyNavigator way = new EnemyNavigator();
        readonly List<Vector3> rods = new List<Vector3>();
        readonly List<Renderer[]> rodLamps = new List<Renderer[]>();

        WeathermanOutfit outfit;
        BossFlight flight;
        SignalTarget tether;
        LineRenderer rope;
        Transform world;
        GroundMark lane, ring;
        Vector3 aim, from;
        WeathermanAttack attack, began;
        float start, step, nextCall, nextTick, mended;
        int count, litRod = -1;
        bool struck, broken, hidden, hinted, wasLeashed;

        public override BossKind Kind => BossKind.Weatherman;
        protected override float[] PhaseAt => WeathermanPlan.Phases;
        protected override float Rest => 0f;

        public bool IsInvulnerable => IsAloft && !flight.Falling;
        public bool IsAloft => flight != null && flight.Aloft;
        public bool IsHidden => hidden;
        public bool UmbrellaBroken => broken;
        public WeathermanAttack Attack => attack;
        public SignalTarget Tether => tether;

        public float DamageFactor(in DamageInfo info)
        {
            if (!WeathermanMath.Covers(attack, broken))
                return WeathermanMath.FactorOf(attack);
            Vector3 at = info.Source != null ? info.Source.transform.position : info.HitPoint;
            return ShieldPlate.FactorFor(transform.forward, at - transform.position, info.Flags & ~DamageFlags.Piercing, WeathermanMath.FrontHalfAngle, WeathermanMath.FrontFactor,
                WeathermanMath.BackHalfAngle, WeathermanMath.BackFactor);
        }

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out outfit);
            flight = new BossFlight(Self, Lift);
            Self.Relentless = true;
        }

        protected override void Start()
        {
            base.Start();
            world = new GameObject("Weatherman World").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(world.gameObject, gameObject.scene);
            float floor = AbilityFx.GroundUnder(transform).y;
            bool arena = gameObject.scene.name == SignalPlan.SceneName && BossMath.FlatDistance(Home, WeathermanArena.Home) < 6f;
            GameObject machines = arena ? GameObject.Find("Signal Machines") : null;
            if (machines != null)
            {
                foreach (Transform t in machines.transform)
                    if (t.name == "LightningRod")
                        AddRod(t);
            }
            else
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = Home + Quaternion.Euler(0f, 60f + i * 120f, 0f) * Vector3.forward * 9f;
                    at.y = floor;
                    Transform rod = EnemyAccents.Part(world, "Lightning Rod", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.3f, 3f, 0.3f), new Color(0.72f, 0.42f, 0.24f));
                    rod.position = at + Vector3.up * 3f;
                    rods.Add(at);
                    rodLamps.Add(new Renderer[0]);
                }
            tether = SignalTarget.Create<SignalTarget>("Balloon Rope", world, AbilityFx.GroundUnder(transform), Quaternion.identity, 1.1f, WeathermanMath.TetherHealth, AbilityFx.Heat);
            tether.Broken += OnTetherBroken;
            rope = AbilityFx.Line("Rope", world, new Color(0.45f, 0.36f, 0.25f), 0.09f, 2);
        }

        void AddRod(Transform t)
        {
            rods.Add(t.position);
            Transform light = HazardParts.Find(t, "Light_Charge");
            Renderer[] lamps = light != null ? light.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            QuarryModels.Switch(lamps, false);
            rodLamps.Add(lamps);
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (MayAttack)
                Begin(plan.Next(now, distance), target);
            if (!Busy)
                return false;
            float age = now - start;
            switch (attack)
            {
                case WeathermanAttack.Gust: Gust(target, dt); break;
                case WeathermanAttack.Storm: Storm(target, age, dt); break;
                case WeathermanAttack.Hail: Hail(target, age, dt); break;
                case WeathermanAttack.Fog: Fog(target, age, dt); break;
                case WeathermanAttack.Slam: Slam(target, age, dt); break;
                case WeathermanAttack.Balloon: Balloon(target, age, dt); break;
                case WeathermanAttack.Open: Open(age, dt); break;
                default:
                    Hold(transform.position, 0f, dt);
                    if (age >= WeathermanMath.RestSeconds)
                        Through();
                    break;
            }
            return true;
        }

        void Begin(WeathermanAttack next, Health target)
        {
            if (next == WeathermanAttack.None)
                return;
            attack = began = next;
            start = step = Time.time;
            count = 0;
            struck = false;
            aim = DirectionTo(target.transform.position);
            switch (next)
            {
                case WeathermanAttack.Gust:
                    AttackStarts("Strong winds from the north.", Ice, WeathermanMath.GustWarn);
                    Show(BossMove.Warn);
                    Sound("steam_hiss", 0.6f);
                    break;
                case WeathermanAttack.Storm:
                    AttackStarts("THUNDERSTORM. It takes whatever is tallest.", AbilityFx.Current, WeathermanMath.StormRaise);
                    Show(BossMove.Roar);
                    Sound("electric_crackle", 0.6f);
                    Self.KeepsTrack = true;
                    nextCall = Time.time + WeathermanMath.BoltFirst;
                    ring ??= Keep(GroundMark.Disc(AbilityFx.Current));
                    break;
                case WeathermanAttack.Hail:
                    AttackStarts("HAIL. Local, and very heavy.", Ice, WeathermanMath.HailCall);
                    Show(BossMove.Crane);
                    break;
                case WeathermanAttack.Fog:
                    AttackStarts("Fog. Visibility: none.", AbilityFx.Order, 0.3f);
                    SmokeCloud.Create(AbilityFx.GroundUnder(transform), WeathermanMath.FogRadius, WeathermanMath.FogSeconds + 1f);
                    Sound("steam_burst", 0.7f);
                    Self.KeepsTrack = true;
                    nextTick = Time.time + 0.5f;
                    break;
                case WeathermanAttack.Slam:
                    AttackStarts("Pressure is rising.", AbilityFx.Danger, WeathermanMath.SlamWarn);
                    Show(BossMove.Crane);
                    break;
                case WeathermanAttack.Rest:
                    AttackStarts("One moment... the barometer...", AbilityFx.Order, 0.3f);
                    Show(BossMove.Stun);
                    break;
                case WeathermanAttack.Balloon:
                    AttackStarts("AND NOW THE VIEW FROM ABOVE.", AbilityFx.Heat, 0.4f);
                    from = transform.position;
                    flight.TakeOff();
                    outfit?.Balloon(true);
                    nextCall = Time.time + WeathermanMath.RiseSeconds + 0.4f;
                    tether.Place(AbilityFx.GroundUnder(transform));
                    tether.Charge();
                    Sound("steam_burst", 1.3f);
                    if (!hinted)
                        BarkBubbles.Show(tether.transform, 3f, "SHOOT THE ROPE", AbilityFx.Heat, true);
                    hinted = true;
                    break;
            }
        }

        void Through()
        {
            plan.Done(began, Time.time);
            AttackEnds();
        }

        protected override void PhaseStarted(int phase) => plan.Inflate();

        // ----- wind -----

        void Gust(Health target, float dt)
        {
            float warn = count == 0 ? WeathermanMath.GustWarn : WeathermanMath.GustAgain, age = Time.time - step;
            if (age < warn - WeathermanMath.GustLock)
                aim = DirectionTo(target.transform.position);
            Hold(transform.position + aim, 3f, dt);
            Vector3 ground = AbilityFx.GroundUnder(transform);
            float free = AbilityFx.FreeWay(ground + Vector3.up * 1.1f, aim, WeathermanMath.GustLength, 0.2f);
            lane ??= Keep(GroundMark.Lane(Ice));
            if (age < warn)
            {
                lane.ShowLane(ground, aim, WeathermanMath.GustHalf * 2f, free, age / warn);
                return;
            }
            if (!struck)
            {
                struck = true;
                lane.Hide();
                Show(BossMove.Shot);
                for (float d = 1f; d < free; d += 1.6f)
                    CombatFx.SmokePuff(ground + aim * d + Vector3.up * 0.7f, 0.9f);
                for (int i = Health.Active.Count - 1; i >= 0; i--)
                {
                    if (i >= Health.Active.Count)
                        continue;
                    Health victim = Health.Active[i];
                    if (victim != Body && BossMath.InLane(ground, aim, victim.transform.position, free, WeathermanMath.GustHalf))
                        AbilityFx.Hurt(victim, ground, gustDamage, gameObject, Self.Faction, WeathermanMath.GustShove);
                }
                CombatFx.Shake(0.3f, 0.15f);
                Sound("steam_burst", 0.8f);
            }
            if (age < warn + WeathermanMath.GustEnd)
                return;
            struck = false;
            step = Time.time;
            if (++count >= WeathermanMath.Gusts)
                Through();
            else
                Show(BossMove.Warn);
        }

        // ----- thunderstorm -----

        void Storm(Health target, float age, float dt)
        {
            float follows = WeathermanMath.StormRaise + WeathermanMath.StormFollow;
            Vector3 ground = AbilityFx.GroundUnder(transform);
            if (struck)
            {
                Hold(transform.position, 0f, dt);
                if (age >= WeathermanMath.Busy(WeathermanAttack.Storm))
                    Through();
                return;
            }
            if (age < WeathermanMath.StormRaise || age >= follows)
                Hold(target.transform.position, 1f, dt);
            else
                Walk(target.transform.position, WeathermanMath.StormSpeed, 1.6f, dt);
            Light(WeathermanMath.RodFor(rods, transform.position));
            ring.ShowDisc(ground, WeathermanMath.StormRadius, age / WeathermanMath.StormSeconds);
            if (Time.time >= nextTick)
            {
                nextTick = Time.time + 0.18f;
                Vector3 top = transform.position + Vector3.up * (1.6f * transform.lossyScale.y);
                Vector3 to = litRod >= 0 ? rods[litRod] + Vector3.up * 6.4f : top + new Vector3(Random.Range(-1.5f, 1.5f), 2.5f, Random.Range(-1.5f, 1.5f));
                CombatFx.Arc(top, to, AbilityFx.Current);
            }
            if (Time.time >= nextCall && age < follows - 0.4f)
            {
                nextCall = Time.time + WeathermanMath.BoltEvery;
                bolts.Call(AbilityFx.GroundUnder(target.transform));
            }
            if (age < WeathermanMath.StormSeconds)
                return;

            struck = true;
            ring.Hide();
            int rod = litRod;
            Lightning(rod >= 0 ? rods[rod] : ground);
            if (rod < 0)
            {
                AbilityFx.HurtCircle(ground, WeathermanMath.StormRadius, stormDamage, gameObject, Self.Faction, 10f);
                CombatFx.Shock(ground, WeathermanMath.StormRadius);
                return;
            }
            // through the rod and over the umbrella into him
            for (int i = 0; i < 4; i++)
                CombatFx.Arc(rods[rod] + Vector3.up * 5f, transform.position + Vector3.up, AbilityFx.Current);
            BreakUmbrella();
            Topple("...that was not in the forecast.");
        }

        void Lightning(Vector3 ground)
        {
            Vector3 sky = ground + new Vector3(2f, 18f, 2f);
            for (int i = 0; i < 3; i++)
                CombatFx.Arc(sky, ground, Flash1);
            CombatFx.Shake(0.6f, 0.3f);
            CombatFx.PlaySound(FxSynth.Sound.Explosion, ground, 0.9f, 1.4f);
            Sfx.Play("electric_zap", ground, 1f, 0.6f);
            NoiseBus.Emit(ground, NoiseBus.EnemyShot);
        }

        void Bolted(Vector3 at)
        {
            CombatFx.Arc(at + new Vector3(1f, 14f, 1f), at, Flash1);
            CombatFx.Shock(at, WeathermanMath.BoltRadius);
            AbilityFx.HurtCircle(at, WeathermanMath.BoltRadius, boltDamage, gameObject, Self.Faction);
            Sfx.Play("electric_zap", at, 0.8f, 1f);
        }

        // The rod he stands at glows: now it would take him.
        void Light(int rod)
        {
            if (rod == litRod)
                return;
            if (litRod >= 0)
                QuarryModels.Switch(rodLamps[litRod], false);
            litRod = rod;
            if (rod >= 0)
                QuarryModels.Switch(rodLamps[rod], true);
        }

        void Walk(Vector3 goal, float speed, float near, float dt)
        {
            Vector3 to = goal - transform.position;
            to.y = 0f;
            Vector3 step = to.magnitude > near ? way.Direction(transform.position, goal, Time.time) : Vector3.zero;
            Self.AbilityFace(to, dt);
            Self.AbilityMove(step * speed);
        }

        void BreakUmbrella()
        {
            broken = true;
            mended = Time.time + WeathermanMath.MendSeconds;
            outfit?.Umbrella(false);
            CombatFx.Shatter(transform.position + transform.forward + Vector3.up, DestructibleKind.Wood, new Color(0.2f, 0.5f, 0.55f), 1.4f);
        }

        // On the ground, whatever he was doing.
        void Topple(string line)
        {
            foreach (GroundMark mark in new[] { lane, ring })
                mark?.Hide();
            attack = WeathermanAttack.Open;
            start = Time.time;
            Light(-1);
            Show(BossMove.Stun);
            AbilityFx.Shout(Self, line, AbilityFx.Current);
            CombatFx.Shake(0.4f, 0.2f);
        }

        void Open(float age, float dt)
        {
            Hold(transform.position, 0f, dt);
            // the clip is shorter than he lies there
            if (!Shows(BossMove.Stun) && WeathermanMath.OpenSeconds - age > 0.6f)
                Show(BossMove.Stun, Mathf.Max(0.3f, BossMath.StunSeconds - (WeathermanMath.OpenSeconds - age)));
            if (age >= WeathermanMath.OpenSeconds)
                Through();
        }

        // ----- hail -----

        void Hail(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.6f, dt);
            while (count < WeathermanMath.HailStones && age >= WeathermanMath.HailCall + count * WeathermanMath.HailEvery)
                CallHail(count++, target);
            if (age >= WeathermanMath.Busy(WeathermanAttack.Hail))
                Through();
        }

        // Every other one is meant for him, the rest comes down around him where there is ground.
        void CallHail(int i, Health target)
        {
            Vector3 at = AbilityFx.GroundUnder(target.transform);
            if (i % 2 != 0)
            {
                Vector3 beside = at + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(WeathermanMath.HailNear, WeathermanMath.HailFar);
                if (!Storeys.Sample(beside + Vector3.up * 0.1f, at.y, 1f, out at))
                    return;
            }
            hail.Call(at);
        }

        void Hailed(Vector3 at)
        {
            CombatFx.Shatter(at + Vector3.up * 0.2f, DestructibleKind.Sandbag, Ice, WeathermanMath.HailRadius * 0.7f);
            AbilityFx.HurtCircle(at, WeathermanMath.HailRadius, hailDamage, gameObject, Self.Faction, 4f);
            Sfx.Play("impact_glass", at, 0.9f, 0.7f);
            CombatFx.Shake(0.15f, 0.05f);
        }

        // ----- fog -----

        void Fog(Health target, float age, float dt)
        {
            if (age < WeathermanMath.FogSeconds)
            {
                Hide(age > 0.35f);
                // behind the player; one hears and sees where he is
                Vector3 behind = target.transform.position - target.transform.forward * WeathermanMath.FogBehind;
                Walk(behind, WeathermanMath.FogSpeed, 0.6f, dt);
                if (Time.time < nextTick)
                    return;
                nextTick = Time.time + WeathermanMath.FogTick;
                Sound("charge_beep", 0.5f, 0.8f);
                CombatFx.Twinkle(transform.position + Vector3.up * 0.6f, AbilityFx.Heat);
                return;
            }
            if (hidden)
            {
                Hide(false);
                AbilityFx.Shout(Self, "Clearing up.", AbilityFx.Danger);
                Show(BossMove.Crane);
                CombatFx.SmokePuff(transform.position, 2f);
            }
            Slam(target, age - WeathermanMath.FogSeconds, dt);
        }

        void Hide(bool hide)
        {
            if (hidden == hide)
                return;
            hidden = hide;
            outfit?.Hide(hide);
        }

        void Slam(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            Hold(target.transform.position, age < WeathermanMath.SlamWarn ? 0.5f : 0f, dt);
            ring ??= Keep(GroundMark.Disc(AbilityFx.Current));
            if (age < WeathermanMath.SlamWarn)
            {
                ring.ShowDisc(ground, WeathermanMath.SlamRadius, age / WeathermanMath.SlamWarn);
                return;
            }
            if (!struck)
            {
                struck = true;
                ring.Hide();
                AbilityFx.HurtCircle(ground, WeathermanMath.SlamRadius, slamDamage, gameObject, Self.Faction, 10f);
                CombatFx.Shatter(ground, DestructibleKind.Sandbag, new Color(0.5f, 0.48f, 0.4f), 1.6f);
                CombatFx.Shake(0.4f, 0.2f);
            }
            if (age >= WeathermanMath.SlamWarn + WeathermanMath.SlamEnd)
                Through();
        }

        // ----- the balloon -----

        void Balloon(Health target, float age, float dt)
        {
            Self.AbilityFace(DirectionTo(target.transform.position), dt);
            if (flight.Falling)
            {
                if (!flight.TickFall())
                    return;
                outfit?.Balloon(false);
                if (!struck)
                {
                    Through();
                    return;
                }
                BreakUmbrella();
                Topple("Falling... temperatures...");
                CombatFx.Shatter(AbilityFx.GroundUnder(transform), DestructibleKind.Sandbag, new Color(0.5f, 0.48f, 0.4f), 1.8f);
                return;
            }
            Vector3 middle = from;
            if (age >= WeathermanMath.RiseSeconds)
            {
                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                float far = to.magnitude;
                middle = transform.position + (far > WeathermanMath.FlyKeeps ? to / far * Mathf.Min(far - WeathermanMath.FlyKeeps, WeathermanMath.FlySpeed * dt) : Vector3.zero);
            }
            flight.Fly(middle, WeathermanMath.FlyHeight * Mathf.SmoothStep(0f, 1f, age / WeathermanMath.RiseSeconds));
            // the rope hangs down to where it can be shot
            Vector3 below = new Vector3(transform.position.x, flight.Floor, transform.position.z);
            tether.Place(below);
            rope.SetPosition(0, below + Vector3.up * 0.2f);
            rope.SetPosition(1, transform.position + Vector3.up * flight.Height);
            rope.enabled = true;
            if (age >= WeathermanMath.RiseSeconds + WeathermanMath.FlySeconds)
            {
                Down(false);
                return;
            }
            if (Time.time < nextCall)
                return;
            nextCall = Time.time + WeathermanMath.FlyHailEvery;
            CallHail(0, target);
            CallHail(1, target);
            Show(BossMove.Shot);
        }

        void OnTetherBroken(SignalTarget broke)
        {
            if (IsAloft && !flight.Falling && attack == WeathermanAttack.Balloon)
                Down(true);
        }

        void Down(bool shot)
        {
            struck = shot;
            rope.enabled = false;
            tether.Quiet();
            flight.Fall(shot ? WeathermanMath.FallSeconds : WeathermanMath.DownSeconds);
            if (shot)
                CombatFx.PlaySound(FxSynth.Sound.Explosion, transform.position, 0.5f, 1.8f);
        }

        // ----- always -----

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;
            hail.Tick(Hailed);
            bolts.Tick(Bolted);
            if (broken && Time.time >= mended && !Busy)
            {
                broken = false;
                outfit?.Umbrella(true);
            }
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            if (Busy)
                Break();
            hail.Clear();
            bolts.Clear();
            plan.Reset();
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            flight?.Land();
            Hide(false);
            Light(-1);
            outfit?.Balloon(false);
            tether?.Quiet();
            if (rope != null)
                rope.enabled = false;
            Self.KeepsTrack = false;
            attack = began = WeathermanAttack.None;
        }

        protected override void Dead()
        {
            hail.Clear();
            bolts.Clear();
            AbilityFx.Shout(Self, "Tomorrow... sunny.", AbilityFx.Order);
        }

        protected override void OnDestroy()
        {
            hail.Destroy();
            bolts.Destroy();
            if (world != null)
                Destroy(world.gameObject);
            base.OnDestroy();
        }

        void Sound(string id, float pitch, float volume = 1f) => Sfx.Play(id, transform.position, volume, pitch);
    }
}
