using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Switchman: Ahlers, who still keeps a timetable no train follows. His lantern shows what comes next. Green: he
    // walks up to the player and swings the switch lever. Red: a wagon out of a gate of the roundhouse, or the lantern
    // itself. From 65 % he turns the turntable under the player, at 30 % the last train runs: three numbers on the board,
    // three wagons in this order, and then he is out of breath. Away from the turntable sparks run along the ground
    // instead of wagons, so he works anywhere.
    public sealed class SwitchmanBoss : BossBase, IDamageModifier
    {
        [SerializeField] GameObject lanternModel;
        [SerializeField, Min(0f)] float leverDamage = 30f;
        [SerializeField, Min(0f)] float backDamage = 26f;
        [SerializeField, Min(0f)] float sparkDamage = 28f;

        public const float LeverWarn = 1f, BackWarn = 0.9f;
        public const float LeverRange = 4.5f;
        const float LeverDegrees = 140f, LeverLock = 0.45f, LeverEnd = 1.35f;

        public const float PointsStrike = 0.6f;
        // the gate glows and the turntable shows the track this long before the wagon
        public const float WagonWarn = 1.3f;
        const float PointsEnd = 1.2f, SecondWagon = 1.1f;
        const float TrackWidth = SwitchmanMath.WagonHalf * 2f, SparkLength = 12f, SparkWidth = 2f;

        public const float ThrowWarn = 0.9f;
        const float Flight = 0.6f, ThrowEnd = 1.45f;

        public const float TurnStrike = 0.8f;
        public const float SpinSpeed = 18f, SpinSeconds = 8f;
        const float TurnEnd = 1.4f;

        public const float SignalRaised = 0.5f;
        public const float ExhaustedSeconds = 4f;
        public const float ExhaustedFactor = 1.5f;

        const float RunSpeed = 4.3f * Dustline.World.Pace.Walk;

        static readonly string[] Clear = Lines("STAND CLEAR OF TRACK ", "!");
        static readonly int[] NoStalls = new int[0];

        readonly SwitchmanPlan plan = new SwitchmanPlan();
        readonly EnemyNavigator walk = new EnemyNavigator();
        // where no wagon comes: three for the last train and the one before
        readonly SwitchmanTrack[] tracks = new SwitchmanTrack[SwitchmanMath.Trains + 1];
        SwitchmanOutfit outfit;
        BossAnimator moves;
        LanternFire fire;
        GroundMark cone;
        SwitchmanAttack attack;
        Vector3 direction, fireAt;
        float start, exhaustedUntil = float.NegativeInfinity, secondAt = float.PositiveInfinity;
        int lastStall = -1;
        bool landed, second, saidGreen, saidRed;

        int[] order;
        int nextTrain;
        float trainsStart;
        bool trainsRun, toldOrder;

        public override BossKind Kind => BossKind.Switchman;
        protected override float[] PhaseAt => SwitchmanPlan.Phases;

        protected override float VaultDamage => 24f;
        protected override bool MayVault => !IsExhausted && !trainsRun;
        // with the red light he stands and lets the line do the work
        protected override bool Chases => plan.Signal == LanternSignal.Green;
        protected override string VaultLine => "NO DELAYS!";

        public bool IsExhausted => Time.time < exhaustedUntil;
        public float DamageFactor(in DamageInfo info) => IsExhausted ? ExhaustedFactor : 1f;

        static string[] Lines(string before, string after)
        {
            var lines = new string[DepotPlan.Stalls];
            for (int i = 0; i < lines.Length; i++)
                lines[i] = before + (i + 1) + after;
            return lines;
        }

        protected override void Awake()
        {
            base.Awake();
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
            moves = GetComponent<BossAnimator>();
            for (int i = 0; i < tracks.Length; i++)
                tracks[i] = new SwitchmanTrack();
        }

        protected override void PhaseStarted(int phase)
        {
            AbilityFx.Shout(Self, phase == 1 ? "The board is never wrong." : "Nobody misses the last train.", AbilityFx.Order);
            if (phase < 2 || !TryGetComponent(out IndustrialGear gear))
                return;
            foreach (string eye in new[] { "Glow L", "Glow R" })
            {
                Transform t = gear.Find(eye);
                if (t != null)
                    t.localScale *= 1.5f;
            }
        }

        // The turntable, while the player is on it or in the yard around it.
        static DepotTurntable TableFor(Vector3 player)
        {
            DepotTurntable table = DepotTurntable.Current;
            return table != null && BossMath.FlatDistance(DepotPlan.Turntable, player) <= DepotPlan.ArenaRadius ? table : null;
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (IsExhausted)
            {
                outfit?.Show(LanternSignal.Off);
                if (!Shows(BossMove.Stun))
                    Show(BossMove.Stun, ExhaustedSeconds - (exhaustedUntil - now));
                Hold(transform.position, 0f, dt);
                return true;
            }
            if (trainsRun)
            {
                // the lantern swings until the last one is through
                outfit?.Show(LanternSignal.Red);
                if (!Shows(BossMove.Signal))
                    Show(BossMove.Signal);
                Hold(target.transform.position, 1f, dt);
                return true;
            }

            if (!Busy)
            {
                SwitchmanAttack next = plan.Next(now, Phase, distance, clearShot, TableFor(target.transform.position) != null);
                Signal(plan.Signal);
                if (next != SwitchmanAttack.None && MayAttack)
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
                case SwitchmanAttack.Lever: Lever(target, age, dt); break;
                case SwitchmanAttack.Points: Points(target, age, dt); break;
                case SwitchmanAttack.Lantern: Lantern(age, dt); break;
                case SwitchmanAttack.Turntable: Turntable(target, age, dt); break;
            }
            return true;
        }

        // He says it once each, after that the colour has to do.
        void Signal(LanternSignal signal)
        {
            outfit?.Show(signal);
            if (signal == LanternSignal.Green && !saidGreen)
            {
                saidGreen = true;
                AbilityFx.Shout(Self, "Green. I come to you.", SwitchmanOutfit.Come);
            }
            else if (signal == LanternSignal.Red && !saidRed)
            {
                saidRed = true;
                AbilityFx.Shout(Self, "Red. The line comes to you.", SwitchmanOutfit.Stop);
            }
        }

        // Nothing runs: with the green light he comes, with the red one he stands and only looks for a free line.
        void Between(Health target, float distance, bool clearShot, float dt)
        {
            Vector3 goal = target.transform.position;
            bool hunts = plan.Signal == LanternSignal.Green;
            float speed = hunts ? RunSpeed : Self.Definition.MoveSpeed;
            bool goes = hunts ? distance > SwitchmanPlan.LeverReach * 0.8f : !clearShot || distance > SwitchmanPlan.LanternMax;
            if (!goes)
            {
                StopRun();
                Hold(goal, 1f, dt);
                return;
            }
            Vector3 way = walk.Direction(transform.position, goal, Time.time);
            if (way == Vector3.zero)
                way = DirectionTo(goal);
            Self.AbilityFace(way, dt * 1.5f);
            Self.AbilityMove(way * speed);
            if (!hunts)
                StopRun();
            else if (!Shows(BossMove.Run) && !Shows(BossMove.Rage))
                Show(BossMove.Run);
        }

        void StopRun()
        {
            if (moves != null && moves.Current == BossMove.Run)
                moves.Finish();
        }

        void Begin(SwitchmanAttack next, Health target)
        {
            attack = next;
            start = Time.time;
            landed = second = false;
            direction = DirectionTo(target.transform.position);
            switch (next)
            {
                case SwitchmanAttack.Lever:
                    AttackStarts("MIND THE GAP!", AbilityFx.Danger, LeverWarn);
                    Show(BossMove.Sweep);
                    break;
                case SwitchmanAttack.Points:
                    AttackStarts("POINTS SET!", AbilityFx.Danger, PointsStrike);
                    Show(BossMove.Points);
                    break;
                case SwitchmanAttack.Lantern:
                    AttackStarts("LIGHTS OUT!", AbilityFx.Heat, ThrowWarn);
                    if (fire == null)
                        fire = LobbedHazard.Create<LanternFire>(Self, lanternModel);
                    // the ring lies still from now on: walk out of it
                    fireAt = AbilityFx.GroundUnder(target.transform);
                    fire.Announce(fireAt, ThrowWarn + Flight);
                    Show(BossMove.Throw);
                    break;
                case SwitchmanAttack.Turntable:
                    AttackStarts("ALL CHANGE!", AbilityFx.Order, TurnStrike);
                    Show(BossMove.Turn);
                    break;
                case SwitchmanAttack.LastTrain:
                    AttackStarts("LAST TRAIN. READ THE BOARD.", AbilityFx.Danger, SignalRaised);
                    StartTrains();
                    Show(BossMove.Signal);
                    break;
            }
        }

        // ----- lever -----

        void Lever(Health target, float age, float dt)
        {
            float warn = second ? BackWarn : LeverWarn;
            if (!landed)
            {
                // the cone stands still for the last moment: that is the time to step out
                if (age < warn - LeverLock)
                    direction = DirectionTo(target.transform.position);
                Hold(transform.position + direction, 2f, dt);
                Vector3 ground = AbilityFx.GroundUnder(transform);
                cone ??= Keep(GroundMark.Sector(AbilityFx.Danger, LeverDegrees));
                cone.ShowSector(ground, direction, LeverRange, age / warn);
                if (age < warn)
                    return;
                landed = true;
                cone.Hide();
                for (int i = Health.Active.Count - 1; i >= 0; i--)
                    if (i < Health.Active.Count && Health.Active[i] != Body && BossMath.InSector(transform.position, direction, Health.Active[i].transform.position, LeverRange, LeverDegrees))
                        AbilityFx.Hurt(Health.Active[i], ground, second ? backDamage : leverDamage, gameObject, Self.Faction, 7f);
                CombatFx.Shake(0.25f, 0.12f);
                return;
            }
            Hold(transform.position, 0f, dt);
            if (age < LeverEnd - LeverWarn + warn)
                return;
            if (second || Phase < 2)
            {
                AttackEnds();
                return;
            }
            // the way back, with a warning of its own
            second = true;
            landed = false;
            start = Time.time;
            direction = DirectionTo(target.transform.position);
            Flash?.Flash(AbilityFx.Danger, BackWarn);
            Show(BossMove.Back);
        }

        // ----- wagons -----

        void Points(Health target, float age, float dt)
        {
            Hold(target.transform.position, 1f, dt);
            if (!landed && age >= PointsStrike)
            {
                landed = true;
                CombatFx.Splinters(AbilityFx.GroundUnder(transform) + transform.forward * 0.9f, DestructibleKind.Wood, AbilityFx.Heat);
                CombatFx.Shake(0.2f, 0.08f);
                SendWagon(target);
                if (Phase >= 1)
                    secondAt = Time.time + SecondWagon;
            }
            if (age >= PointsEnd)
                AttackEnds();
        }

        // One wagon along the track the player stands on; where there is none, sparks from the lever to him.
        void SendWagon(Health target)
        {
            Vector3 at = target.transform.position;
            DepotTurntable table = TableFor(at);
            if (table != null)
            {
                int stall = SwitchmanMath.StallThrough(at, lastStall);
                if (table.Launch(stall, WagonWarn))
                {
                    lastStall = stall;
                    AbilityFx.Shout(Self, Clear[stall], AbilityFx.Danger);
                    return;
                }
            }
            Sparks(at, WagonWarn);
        }

        void Sparks(Vector3 at, float warn)
        {
            Vector3 way = DirectionTo(at);
            float free = Mathf.Max(2f, AbilityFx.FreeWay(transform.position, way, SparkLength, 0.3f));
            FreeTrack().Warn(AbilityFx.GroundUnder(transform), way, free, SparkWidth, warn, sparkDamage);
        }

        // The mouth of a gate, on the ground he stands on.
        Vector3 StallGround(int stall)
        {
            Vector3 mouth = DepotPlan.StallMouth(stall);
            mouth.y = AbilityFx.GroundUnder(transform).y;
            return mouth;
        }

        SwitchmanTrack FreeTrack()
        {
            foreach (SwitchmanTrack track in tracks)
                if (!track.Active)
                    return track;
            return tracks[0];
        }

        // ----- lantern -----

        void Lantern(float age, float dt)
        {
            Hold(fireAt, 2f, dt);
            if (!landed && age >= ThrowWarn)
            {
                landed = true;
                outfit?.Throw();
                fire.Launch(HandPosition);
            }
            if (age >= ThrowEnd)
                AttackEnds();
        }

        // ----- turntable -----

        void Turntable(Health target, float age, float dt)
        {
            Hold(target.transform.position, 1f, dt);
            if (!landed && age >= TurnStrike)
            {
                landed = true;
                if (DepotTurntable.Current != null)
                    DepotTurntable.Current.Spin(Random.value < 0.5f ? SpinSpeed : -SpinSpeed, SpinSeconds);
                CombatFx.Shake(0.35f, 0.3f);
            }
            if (age >= TurnEnd)
                AttackEnds();
        }

        // ----- last train -----

        void StartTrains()
        {
            order = SwitchmanMath.Order(Random.value);
            nextTrain = 0;
            trainsStart = Time.time;
            trainsRun = true;
            secondAt = float.PositiveInfinity;
            toldOrder = false;
            // he has to see it through, also when the player runs out of the picture
            Self.KeepsTrack = true;
            if (DepotTurntable.Current != null)
                DepotTurntable.Current.ShowStalls(order);
        }

        // On its own clock: a blast may throw him, the trains still come.
        void RunTrains()
        {
            float age = Time.time - trainsStart;
            bool board = DepotTurntable.Current != null;
            if (!toldOrder && age >= 1f && board)
            {
                toldOrder = true;
                AbilityFx.Shout(Self, "TRACKS " + (order[0] + 1) + ", " + (order[1] + 1) + ", " + (order[2] + 1), AbilityFx.Order);
            }
            if (nextTrain < SwitchmanMath.Trains)
            {
                if (age < SwitchmanMath.LaunchAt(nextTrain))
                    return;
                int stall = order[nextTrain++];
                if (board && DepotTurntable.Current.Launch(stall, SwitchmanMath.TrainWarn))
                    return;
                if (board)
                    // the gate is stuck: sparks run along the track that was announced
                    FreeTrack().Warn(StallGround(stall), -DepotPlan.StallDirection(stall), DepotPlan.ArenaRadius * 2f, TrackWidth, SwitchmanMath.TrainWarn, sparkDamage);
                else if (Self.Target != null)
                    Sparks(Self.Target.transform.position, SwitchmanMath.TrainWarn);
                return;
            }
            if (age < SwitchmanMath.LastTrainSeconds)
                return;
            StopTrains();
            plan.Done(SwitchmanAttack.LastTrain, Time.time);
            exhaustedUntil = Time.time + ExhaustedSeconds;
            Break();
            Show(BossMove.Stun);
            AbilityFx.Shout(Self, "That was... the last one...", AbilityFx.Current);
        }

        void StopTrains()
        {
            trainsRun = false;
            Self.KeepsTrack = false;
            if (DepotTurntable.Current != null)
                DepotTurntable.Current.ShowStalls(NoStalls);
        }

        protected override void Update()
        {
            base.Update();
            for (int i = 0; i < tracks.Length; i++)
                tracks[i].Tick(gameObject, Self.Faction);
            if (Body.IsDead)
                return;
            if (Leashed)
            {
                // nobody there to run over: no new wagon
                secondAt = float.PositiveInfinity;
                if (trainsRun)
                {
                    bool none = nextTrain == 0;
                    StopTrains();
                    if (none)
                        plan.LastTrainStopped(Time.time);
                    else
                        plan.Done(SwitchmanAttack.LastTrain, Time.time);
                }
                return;
            }
            if (trainsRun)
                RunTrains();
            else if (Time.time >= secondAt)
            {
                secondAt = float.PositiveInfinity;
                if (Fighting && Self.Target != null)
                    SendWagon(Self.Target);
            }
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            if (fire != null && attack == SwitchmanAttack.Lantern)
                fire.Cancel();
            // the last train books itself when it is through
            if (attack != SwitchmanAttack.LastTrain)
                plan.Done(attack, Time.time);
            attack = SwitchmanAttack.None;
        }

        protected override void Dead()
        {
            secondAt = float.PositiveInfinity;
            foreach (SwitchmanTrack track in tracks)
                track.Stop();
            if (trainsRun)
                StopTrains();
            outfit?.Die();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (SwitchmanTrack track in tracks)
                track?.Destroy();
            if (fire != null)
                fire.Release();
        }
    }
}
