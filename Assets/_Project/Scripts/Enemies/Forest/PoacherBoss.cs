using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Poacher: Elias Kray, a ranger who found everybody by their tracks, until he took every track for an animal's.
    // One shot through the whole clearing, two bear traps, the butt of his rifle up close. From 65 % he whistles for his
    // dogs. From 30 % the lights go out: he cannot be seen, only his footprints and his breath. He attacks three times out
    // of the dark, always announced; whoever hits him there first tears him out and has four seconds.
    public sealed class PoacherBoss : BossBase, IDamageModifier
    {
        // for the muzzle flash and the sound of his shot
        [SerializeField] WeaponDefinition rifle;
        [SerializeField, Min(0f)] float shotDamage = 38f;
        [SerializeField, Min(0f)] float buttDamage = 28f;

        public const float SnareDamage = 18f;
        // the traps leave his hand
        public const float SnareRelease = 0.55f;
        public const float WhistleWarn = 1f;
        public const float OpenSeconds = 4f, OpenFactor = 1.5f;
        public const int Hounds = 2;

        const float ShotEnd = 1.9f, ButtEnd = 1.45f, SnareEnd = 1.2f, WhistleEnd = 1.5f;
        const float ShotHeight = 1f, TracerSeconds = 0.14f;
        const float HiddenSpeed = 5.2f * Dustline.World.Pace.Walk;
        // he circles in the clearing, hunts a little beyond it, and turns off the lamps of all of it
        const float ArenaReach = 19f, HuntReach = 25f, LampReach = 34f;
        const float Far = 13f, StepIn = 5.5f;

        readonly PoacherPlan plan = new PoacherPlan();
        readonly PoacherHunt hunt = new PoacherHunt();
        readonly PoacherLamps lamps = new PoacherLamps();
        readonly EnemyNavigator walk = new EnemyNavigator();
        readonly PoacherSnare[] snares = new PoacherSnare[2];
        PoacherOutfit outfit;
        PoacherTrail trail;
        EnemyHealthBar bar;
        Canvas barCanvas;
        GroundMark lane, cone;
        LineRenderer tracer;
        WolfPack pack;

        PoacherAttack attack;
        Vector3 direction, spot;
        float start, free, openUntil = float.NegativeInfinity, tracerUntil;
        bool landed, wasLeashed, concealed;

        // walking between the attacks
        float side = 1f, nextTurn;
        bool resting;
        Vector3 stuckAt;
        float nextStuck;

        public override BossKind Kind => BossKind.Poacher;
        protected override float[] PhaseAt => PoacherPlan.Phases;

        protected override float VaultDamage => 26f;
        protected override bool MayVault => !IsOpen && !IsHidden;
        // a marksman keeps his distance: he only comes over what the player hides behind
        protected override bool Chases => false;
        protected override string VaultLine => "OUT OF YOUR DEN!";

        public bool IsOpen => Time.time < openUntil;
        public bool IsHidden => hunt.Hidden;
        public float DamageFactor(in DamageInfo info) => IsOpen ? OpenFactor : 1f;

        protected override void Awake()
        {
            base.Awake();
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
            if (!TryGetComponent(out bar))
                bar = null;
            Body.Damaged += OnDamaged;
        }

        protected override void Start()
        {
            base.Start();
            trail = new PoacherTrail(AbilityFx.GroundUnder(transform));
            for (int i = 0; i < snares.Length; i++)
                snares[i] = new PoacherSnare(outfit != null ? outfit.Trap : null, transform.lossyScale.x);
        }

        protected override void PhaseStarted(int phase) =>
            AbilityFx.Shout(Self, phase == 1 ? "So many tracks go in. None come out." : "I can still find you in the dark.", AbilityFx.Order);

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (IsOpen)
            {
                if (!Shows(BossMove.Stun))
                    Show(BossMove.Stun, OpenSeconds - (openUntil - now));
                Hold(transform.position, 0f, dt);
                return true;
            }

            if (!Busy)
            {
                // his dogs are help too: no whistle where bosses call nobody
                PoacherAttack next = plan.Next(now, Phase, distance, clearShot, pack != null && pack.Alive > 0 || !CallsHelp);
                if (next != PoacherAttack.None && MayAttack)
                    Begin(next, target);
            }
            if (!Busy)
            {
                Between(target, distance, clearShot, dt);
                return true;
            }

            float age = now - start;
            switch (attack)
            {
                case PoacherAttack.Shot:
                    Shot(target, age, dt);
                    if (age >= ShotEnd)
                        AttackEnds();
                    break;
                case PoacherAttack.Butt:
                    Butt(target, age, dt);
                    if (age >= ButtEnd)
                        AttackEnds();
                    break;
                case PoacherAttack.Snare: Snare(age, dt); break;
                case PoacherAttack.Hounds: Whistle(target, age, dt); break;
                case PoacherAttack.LightsOut: LightsOut(target, distance, clearShot, dt); break;
            }
            return true;
        }

        void Begin(PoacherAttack next, Health target)
        {
            attack = next;
            Announce(target);
            switch (next)
            {
                case PoacherAttack.Shot:
                    AttackStarts("STAND STILL NOW.", AbilityFx.Danger, PoacherMath.ShotWarn);
                    Show(BossMove.Snipe);
                    break;
                case PoacherAttack.Butt:
                    AttackStarts("GET BACK!", AbilityFx.Danger, PoacherMath.ButtWarn);
                    Show(BossMove.Butt);
                    break;
                case PoacherAttack.Snare:
                    AttackStarts("MIND YOUR STEP.", AbilityFx.Heat, SnareRelease);
                    Show(BossMove.Snare);
                    break;
                case PoacherAttack.Hounds:
                    AttackStarts("FIND THEM, GIRLS!", AbilityFx.Order, WhistleWarn);
                    Show(BossMove.Whistle);
                    break;
                case PoacherAttack.LightsOut:
                    AttackStarts("QUIET NOW. LISTEN.", AbilityFx.Current, PoacherMath.LightsWarn);
                    hunt.Begin(Time.time, Random.value < 0.5f);
                    // he has to see it through, also when the player runs out of the picture
                    Self.KeepsTrack = true;
                    Show(BossMove.Vanish);
                    break;
            }
        }

        // A new warning begins now.
        void Announce(Health target)
        {
            start = Time.time;
            landed = false;
            direction = DirectionTo(target.transform.position);
            spot = AbilityFx.GroundUnder(target.transform);
        }

        // ----- between the attacks -----

        // Keeps his distance and walks round the player, a few steps at a time. Without a free line he comes closer.
        void Between(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time, speed = Self.Definition.MoveSpeed;
            Vector3 goal = target.transform.position;
            bool stepIn = distance < StepIn && distance > PoacherPlan.ButtReach * 0.85f && plan.ButtReady(now);
            if (!clearShot || distance > Far || stepIn)
            {
                Walk(goal, speed, dt);
                return;
            }
            if (now >= nextTurn)
            {
                resting = !resting;
                nextTurn = now + (resting ? 1.1f : 1.9f);
                if (!resting && Random.value < 0.4f)
                    side = -side;
            }
            Vector3 way = DirectionTo(PoacherMath.Stalk(transform.position, goal, Mathf.Clamp(distance, 7f, 10f), side, Home, ArenaReach));
            if (!resting && AbilityFx.FreeWay(transform.position, way, 1.4f, 0.4f) < 1.2f)
            {
                side = -side;
                resting = true;
                nextTurn = now + 0.5f;
            }
            if (resting)
            {
                Hold(goal, 1f, dt);
                return;
            }
            Self.AbilityFace(DirectionTo(goal), dt);
            Self.AbilityMove(way * (speed * 0.8f));
        }

        void Walk(Vector3 goal, float speed, float dt)
        {
            Vector3 way = walk.Direction(transform.position, goal, Time.time);
            if (way == Vector3.zero)
                way = DirectionTo(goal);
            Self.AbilityFace(way, dt * 1.5f);
            Self.AbilityMove(way * speed);
        }

        // ----- the shot -----

        void Shot(Health target, float age, float dt)
        {
            if (landed)
            {
                Hold(transform.position, 0f, dt);
                return;
            }
            // the line lies still for the last moment: that is the time to leave it
            if (age < PoacherMath.ShotWarn - PoacherMath.ShotLock)
                direction = DirectionTo(target.transform.position);
            Hold(transform.position + direction, 2f, dt);
            Vector3 ground = AbilityFx.GroundUnder(transform);
            // what stops the line stops the bullet
            free = AbilityFx.FreeWay(ground + Vector3.up * ShotHeight, direction, PoacherMath.ShotLength, 0.15f);
            lane ??= Keep(GroundMark.Lane(AbilityFx.Danger));
            lane.ShowLane(ground, direction, PoacherMath.ShotHalf * 2f, free, age / PoacherMath.ShotWarn);
            if (age < PoacherMath.ShotWarn)
                return;

            landed = true;
            lane.Hide();
            for (int i = Health.Active.Count - 1; i >= 0; i--)
                if (i < Health.Active.Count && Health.Active[i] != Body && BossMath.InLane(ground, direction, Health.Active[i].transform.position, free, PoacherMath.ShotHalf))
                    AbilityFx.Hurt(Health.Active[i], ground, shotDamage, gameObject, Self.Faction, 4f);
            Vector3 muzzle = outfit != null ? outfit.Muzzle : HandPosition;
            CombatFx.Muzzle(muzzle, direction, Team.Enemy, rifle);
            CombatFx.Shake(0.3f, 0.15f);
            if (tracer == null)
                tracer = AbilityFx.Line("Tracer", transform, AbilityFx.Heat, 0.09f, 2);
            Vector3 end = ground + direction * free;
            end.y = muzzle.y;
            tracer.SetPosition(0, muzzle);
            tracer.SetPosition(1, end);
            tracer.enabled = true;
            tracerUntil = Time.time + TracerSeconds;
        }

        // ----- the butt -----

        void Butt(Health target, float age, float dt)
        {
            if (landed)
            {
                Hold(transform.position, 0f, dt);
                return;
            }
            if (age < PoacherMath.ButtWarn - PoacherMath.ButtLock)
                direction = DirectionTo(target.transform.position);
            Hold(transform.position + direction, 2f, dt);
            Vector3 ground = AbilityFx.GroundUnder(transform);
            cone ??= Keep(GroundMark.Sector(AbilityFx.Danger, PoacherMath.ButtDegrees));
            cone.ShowSector(ground, direction, PoacherMath.ButtRange, age / PoacherMath.ButtWarn);
            if (age < PoacherMath.ButtWarn)
                return;
            landed = true;
            cone.Hide();
            for (int i = Health.Active.Count - 1; i >= 0; i--)
                if (i < Health.Active.Count && Health.Active[i] != Body &&
                    BossMath.InSector(transform.position, direction, Health.Active[i].transform.position, PoacherMath.ButtRange, PoacherMath.ButtDegrees))
                    AbilityFx.Hurt(Health.Active[i], ground, buttDamage, gameObject, Self.Faction, 8f);
            CombatFx.Shake(0.25f, 0.12f);
        }

        // ----- the traps -----

        // One where the player stood, one beside it: he has to move, and to look where.
        void Snare(float age, float dt)
        {
            Hold(spot, 2f, dt);
            outfit?.HoldTrap(age >= 0.16f && age < SnareRelease);
            if (!landed && age >= SnareRelease)
            {
                landed = true;
                snares[0].Throw(HandPosition, spot);
                Vector3 second = PoacherMath.Beside(spot, transform.position, Random.value < 0.5f ? 1f : -1f);
                if (Storeys.Sample(second, spot.y, 1.5f, out Vector3 floor))
                    second = floor;
                snares[1].Throw(HandPosition, second);
            }
            if (age >= SnareEnd)
                AttackEnds();
        }

        // ----- the dogs -----

        void Whistle(Health target, float age, float dt)
        {
            Hold(target.transform.position, 1f, dt);
            if (!landed && age >= WhistleWarn)
            {
                landed = true;
                Sound("poacher_whistle", "train_horn", 1.7f);
                pack = WolfPack.SpawnHounds(Kennel(target.transform.position), Hounds);
            }
            if (age >= WhistleEnd)
                AttackEnds();
        }

        // The door of the lodge, on another map the edge of the arena behind him.
        Vector3 Kennel(Vector3 player)
        {
            bool forest = BossMath.FlatDistance(Home, ForestPlan.BossHome) < 1f && SnowTracks.Current != null;
            Vector3 away = Home - player;
            away.y = 0f;
            Vector3 at = Home + (forest ? Vector3.forward : away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward) * (forest ? 17f : 14f);
            at.y = transform.position.y;
            return Storeys.Sample(at, Storeys.Feet(transform), 6f, out Vector3 floor) ? floor : transform.position;
        }

        // ----- lights out -----

        void LightsOut(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            switch (hunt.Tick(now, distance, clearShot, AbilityFx.OnScreen(transform.position)))
            {
                case HuntEvent.Vanished: Conceal(true); break;
                case HuntEvent.Announce:
                    // the mark on the ground, two eyes and the move he makes: three ways to see it coming
                    Announce(target);
                    outfit?.ShowEyes();
                    Show(hunt.Attack == PoacherAttack.Butt ? BossMove.Butt : BossMove.Snipe);
                    break;
                case HuntEvent.Strike:
                    Strike(target, now - start, dt);
                    Conceal(false);
                    return;
                case HuntEvent.GaveUp: Conceal(false); break;
                case HuntEvent.Over:
                    AttackEnds();
                    return;
            }

            float age = hunt.Age(now);
            switch (hunt.Step)
            {
                case HuntStep.Vanishing:
                    Hold(target.transform.position, 0.5f, dt);
                    outfit?.LampOut(age > 0.95f);
                    lamps.Dim(Home, LampReach, age / PoacherMath.LightsWarn);
                    break;
                case HuntStep.Prowl: Prowl(target, distance, clearShot, age, dt); break;
                case HuntStep.Warn: Strike(target, now - start, dt); break;
                default: Hold(target.transform.position, 0.4f, dt); break;
            }
        }

        void Strike(Health target, float age, float dt)
        {
            if (hunt.Attack == PoacherAttack.Butt)
                Butt(target, age, dt);
            else
                Shot(target, age, dt);
        }

        // Round the player in the dark, then to where his next attack reaches.
        void Prowl(Health target, float distance, bool clearShot, float age, float dt)
        {
            Vector3 player = target.transform.position, at = transform.position;
            if (Time.time >= nextStuck)
            {
                nextStuck = Time.time + 0.4f;
                if (BossMath.FlatDistance(at, stuckAt) < 0.4f)
                    side = -side;
                stuckAt = at;
            }
            bool comes = hunt.Attack == PoacherAttack.Butt ? age > 1.1f : !clearShot && age > 2.4f;
            if (comes && distance < PoacherHunt.ButtFrom * 0.85f)
            {
                Hold(player, 1f, dt);
                return;
            }
            Walk(comes ? player : PoacherMath.Stalk(at, player, 7f, side, Home, HuntReach), HiddenSpeed, dt);
        }

        void Conceal(bool hide)
        {
            if (concealed == hide)
                return;
            concealed = hide;
            trail?.Gust(AbilityFx.GroundUnder(transform));
            outfit?.Hide(hide);
            if (bar == null)
                return;
            if (barCanvas == null)
                barCanvas = bar.GetComponentInChildren<Canvas>(true);
            bar.enabled = !hide;
            if (barCanvas != null)
                barCanvas.enabled = !hide;
        }

        void OnDamaged(Health body, DamageInfo info)
        {
            // a fire on him that burns on is no hit
            bool burning = !info.Has(DamageFlags.Explosive) && info.HitPoint == transform.position;
            if (burning || attack != PoacherAttack.LightsOut || !hunt.CanBeTornOut(Time.time))
                return;
            openUntil = Time.time + OpenSeconds;
            Break();
            Show(BossMove.Stun);
            CombatFx.Shake(0.3f, 0.15f);
            AbilityFx.Shout(Self, "You... you are not a deer.", AbilityFx.Current);
        }

        // ----- always -----

        protected override void Update()
        {
            base.Update();
            if (tracer != null && tracer.enabled && Time.time >= tracerUntil)
                tracer.enabled = false;
            foreach (PoacherSnare snare in snares)
                snare?.Tick(gameObject, Self.Faction);
            bool dark = hunt.Step != HuntStep.Off;
            trail?.Tick(AbilityFx.GroundUnder(transform), outfit != null ? outfit.Mouth : transform.position + Vector3.up, hunt.Hidden, Time.time);
            trail?.Drift(dark, dark && Self.Target != null ? Self.Target.transform.position : transform.position);
            if (Body.IsDead || Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            // the player is gone: light again, nothing pending, and the next fight begins from the start
            if (Busy)
                Break();
            openUntil = float.NegativeInfinity;
            foreach (PoacherSnare snare in snares)
                snare?.Stop();
            plan.Reset();
        }

        // Also after every attack that ran to its end: he can be seen and the lamps burn.
        protected override void Interrupt()
        {
            base.Interrupt();
            hunt.Stop();
            Conceal(false);
            lamps.Restore();
            outfit?.LampOut(false);
            outfit?.HoldTrap(false);
            Self.KeepsTrack = false;
            plan.Done(attack, Time.time, Phase);
            attack = PoacherAttack.None;
        }

        protected override void Dead()
        {
            openUntil = float.NegativeInfinity;
            foreach (PoacherSnare snare in snares)
                snare?.Stop();
            outfit?.Die();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Body != null)
                Body.Damaged -= OnDamaged;
            lamps.Restore();
            trail?.Destroy();
            foreach (PoacherSnare snare in snares)
                snare?.Destroy();
        }

        // Until it is recorded, an older sound takes its place.
        void Sound(string id, string standIn, float pitch)
        {
            AudioService service = AudioService.Instance;
            bool there = service != null && service.Find(id) != null;
            Sfx.Play(there ? id : standIn, transform.position, 1f, there ? 1f : pitch);
        }
    }
}
