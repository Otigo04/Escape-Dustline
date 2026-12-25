using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // What the three bosses of the Industrial Zone share: phases by health (each starts once), one special attack at a
    // time with a breather in between, and a leash: a player who leaves the arena is not chased, the boss walks home and
    // heals, unless the player goes on shooting at him from out there: then he comes. Everything works in any scene without setup; the map may set home and leash with Configure.
    public abstract class BossBase : EnemyAbility
    {
        [SerializeField, Min(5f)] float leash = 36f;

        const float Breather = 0.8f;

        readonly PhaseGate gate = new PhaseGate();
        readonly EnemyNavigator navigator = new EnemyNavigator();
        Vector3 home;
        bool homeSet;
        float nextAttack;
        float nextLook;
        Health player;
        BossAnimator animator;
        bool landed;

        // the jump after a player who hides behind things (VaultMath)
        const float Impatient = 1.2f, LookEvery = 0.15f, ChaseBeyond = 5f;
        readonly ChasePatience patience = new ChasePatience();
        GroundMark landing;
        Transform figure;
        Vector3 jumpFrom, jumpTo;
        float jumpStart, jumpLift, nextWay, figureFloor;
        bool jumping, inAir, wayBlocked, begun;

        public abstract BossKind Kind { get; }
        public int Phase => gate.Phase;
        public Vector3 Home => home;
        // on the way home, the player is out of the arena
        public bool Leashed { get; private set; }
        // the player hurt him a moment ago
        float provokedUntil = float.NegativeInfinity;
        public bool IsProvoked => Time.time < provokedUntil;

        protected abstract float[] PhaseAt { get; }

        // What the landing takes. 0: this boss does not jump.
        protected virtual float VaultDamage => 0f;
        // Not while he is stunned, hidden or busy with something bigger.
        protected virtual bool MayVault => true;
        // Is he after the player now? Then he also jumps when nothing is in the way but the player keeps his distance.
        protected virtual bool Chases => true;
        // His ordinary walk, and how long nothing new begins after an attack.
        protected virtual float BasePace => 1f;
        protected virtual float Rest => Breather;
        protected virtual string VaultLine => "";
        // The clip of the jump. A boss without one of his own borrows an attack: its blow lands when he does.
        protected virtual BossMove VaultMove => BossMove.Leap;

        // Who comes when he calls, by the difficulty of the map (BossGuards.CallsHelp): nobody on Easy and Medium.
        string[] reserve;
        string[] Reserve => reserve ??= BossGuards.Reserve(Kind, Dustline.Raid.RaidMaps.ForScene(gameObject.scene.name));
        protected bool CallsHelp => Reserve.Length > 0;
        // He calls with an attack of his own; the others get their men when their first phase is over.
        protected virtual bool AnnouncesHelp => false;
        // From the second phase on where nobody comes: he makes up for it himself, with shorter breathers and a jump at
        // once. Not against a beginner in Valeria.
        protected bool Furious => Phase > 0 && !CallsHelp && !Dustline.Raid.BeginnerValeria.ActiveIn(gameObject.scene.name);
        const float FuriousRest = 0.8f;
        float RestNow => Furious ? Rest * FuriousRest : Rest;
        float showVaultAt;
        public bool IsVaulting => jumping;
        // Where the warning lies for a landing here, and what the landing does to the ground.
        protected virtual Vector3 VaultMark(Vector3 ground) => ground;
        protected virtual void Vaulted(Vector3 ground) { }

        public void Configure(Vector3 newHome, float newLeash)
        {
            home = newHome;
            leash = Mathf.Max(5f, newLeash);
            homeSet = true;
        }

        protected override void Awake()
        {
            base.Awake();
            animator = GetComponent<BossAnimator>();
            Self.Relentless = VaultDamage > 0f;
            Body.Damaged += Provoked;
        }

        protected override void OnDestroy()
        {
            if (Body != null)
                Body.Damaged -= Provoked;
            base.OnDestroy();
        }

        void Provoked(Health hurt, DamageInfo info)
        {
            if (!KillCredit.IsPlayerKill(info))
                return;
            provokedUntil = Time.time + BossMath.ProvokedSeconds;
            // not only at the next look
            nextLook = 0f;
        }

        // Plays a move, age seconds into it. Only for the eye: without a BossAnimator the fight is the same.
        protected void Show(BossMove move, float age = 0f)
        {
            if (animator != null)
                animator.Play(move, age);
        }

        protected bool Shows(BossMove move) => animator != null && animator.Current == move;

        // Throws a worn piece off. False: nobody does it, the caller has to hide it.
        protected bool ThrowOff(string part) => animator != null && animator.ThrowOff(part);

        // The current of something in the arena carries this boss right now.
        public virtual bool Carried => false;

        protected virtual void Start()
        {
            // his long warnings must not paint over the swing they announce
            if (Flash != null)
                Flash.KeepsDetail = true;
            if (!homeSet)
                home = transform.position;
            homeSet = true;
        }

        protected sealed override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            while (gate.Advance(Body.Fraction, PhaseAt))
            {
                PhaseStarted(gate.Phase);
                Show(BossMove.Rage);
                if (gate.Phase == 1 && CallsHelp && !AnnouncesHelp && Self.TargetIsPlayer)
                    CallReserve(target);
                if (Furious)
                    patience.Enrage(Time.time);
            }

            if (Leashed)
            {
                if (Busy)
                    Break();
                Vector3 way = home - transform.position;
                way.y = 0f;
                if (way.sqrMagnitude < 1f)
                    return true;
                Vector3 walk = navigator.Direction(transform.position, home, Time.time);
                if (walk == Vector3.zero)
                    walk = way.normalized;
                Self.AbilityFace(walk, dt);
                Self.AbilityMove(walk * Self.Definition.MoveSpeed);
                return true;
            }

            if (VaultDamage > 0f && Vault(target, distance, dt))
                return true;
            return Fight(target, distance, clearShot, dt);
        }

        // ----- the jump -----

        // True while he crouches, flies or gets up again.
        bool Vault(Health target, float distance, float dt)
        {
            float now = Time.time;
            if (jumping)
            {
                Jump(target, now - jumpStart, dt);
                return true;
            }
            if (!begun)
            {
                begun = true;
                patience.Begin(now);
            }
            if (Busy || !MayVault)
            {
                Self.MovePace = BasePace;
                return false;
            }
            if (now >= nextWay)
            {
                nextWay = now + LookEvery;
                wayBlocked = distance > VaultMath.Nearest && !WayFree(target.transform.position, distance);
            }
            bool wants = patience.Tick(now, dt, wayBlocked, Chases && distance > ChaseBeyond);
            Self.MovePace = BasePace * (patience.Hurries && Chases ? Impatient : 1f);
            if (!wants || now < nextAttack || distance < VaultMath.Nearest || distance > VaultMath.Farthest)
                return false;
            if (!PlanJump(target))
            {
                patience.Failed();
                return false;
            }

            jumping = true;
            inAir = false;
            jumpStart = now;
            jumpFrom = transform.position;
            Self.MovePace = 1f;
            Self.KeepsTrack = true;
            patience.Jumped(now, Phase);
            AttackStarts(VaultLine, AbilityFx.Danger, VaultMath.Land);
            float early = BossMoves.TryGet(Kind, VaultMove, out BossMoveInfo clip) ? VaultMath.Land - clip.Contact : 0f;
            showVaultAt = early > 0f ? early : float.PositiveInfinity;
            if (early <= 0f)
                Show(VaultMove, -early);
            Jump(target, 0f, dt);
            return true;
        }

        // Could he simply walk there? Low, so that a bag on the ground counts.
        bool WayFree(Vector3 goal, float distance)
        {
            const float Body = 0.35f, Low = 0.5f;
            float far = distance - 0.8f;
            return AbilityFx.FreeWay(AbilityFx.GroundUnder(transform) + Vector3.up * Low, DirectionTo(goal), far, Body) >= far;
        }

        // Where he comes down, and how high he has to go for it.
        bool PlanJump(Health target)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform), player = target.transform.position, way = DirectionTo(player);
            for (int i = 0; i < VaultMath.Spots; i++)
            {
                // looked for from the floor up: from the middle of a body it is farther than the search goes
                Vector3 wish = VaultMath.Spot(player, way, i);
                wish.y = Storeys.GroundAt(player, Storeys.FeetOf(player)) + 0.1f;
                if (!Storeys.Sample(wish, Storeys.FeetOf(player), 0.5f, out Vector3 floor) || Mathf.Abs(floor.y - ground.y) > 1.5f)
                    continue;
                // the player has to stand on the same side of a wall
                Vector3 last = player - floor;
                last.y = 0f;
                if (AbilityFx.FreeWay(floor + Vector3.up, last.normalized, last.magnitude, 0.2f) < last.magnitude)
                    continue;
                Vector3 toward = floor - ground;
                toward.y = 0f;
                float far = toward.magnitude;
                if (far < 1f || !VaultMath.Clears(h => AbilityFx.FreeWay(ground + Vector3.up * h, toward / far, far, 0.45f) >= far, out float lift))
                    continue;
                jumpTo = floor;
                jumpLift = lift;
                return true;
            }
            return false;
        }

        void Jump(Health target, float age, float dt)
        {
            if (age >= showVaultAt)
            {
                showVaultAt = float.PositiveInfinity;
                Show(VaultMove);
            }
            if (age < VaultMath.Follow)
                PlanJump(target);
            Vector3 way = jumpTo - transform.position;
            way.y = 0f;
            Self.AbilityFace(way, dt * 3f);
            landing ??= Keep(GroundMark.Disc(AbilityFx.Danger));
            if (age < VaultMath.Start)
            {
                // whatever pushed him meanwhile, he takes off from where he is
                jumpFrom = transform.position;
                Hold(transform.position, 0f, dt);
                landing.ShowDisc(VaultMark(jumpTo), VaultMath.Radius, age / VaultMath.Land);
                return;
            }
            if (age < VaultMath.Land)
            {
                if (!inAir)
                {
                    inAir = true;
                    CombatFx.Shake(0.15f, 0.08f);
                }
                float gone = VaultMath.Way(age);
                Self.AbilityFly(Vector3.Lerp(jumpFrom, Feet(jumpTo), gone));
                Lift(VaultMath.Height(gone, jumpLift));
                landing.ShowDisc(VaultMark(jumpTo), VaultMath.Radius, age / VaultMath.Land);
                return;
            }
            if (landing.Visible)
            {
                TouchDown();
                landing.Hide();
                AbilityFx.HurtCircle(jumpTo, VaultMath.Radius, VaultDamage, gameObject, Self.Faction, VaultMath.Shove);
                Vaulted(jumpTo);
                CombatFx.Shake(0.45f, 0.22f);
            }
            Hold(transform.position, 0f, dt);
            if (age >= VaultMath.End)
                AttackEnds();
        }

        // His middle when he stands on this floor.
        Vector3 Feet(Vector3 floor) => floor + Vector3.up * (Storeys.CentreHeight * transform.lossyScale.y);

        // Both ends of the jump are free ground, a point in between may be inside a wagon.
        void TouchDown()
        {
            if (!inAir)
                return;
            inAir = false;
            Self.AbilityFly(Feet(jumpTo));
            Lift(0f);
        }

        // Only the figure goes up; what can be hit stays where the ring and the shadows say.
        protected void Lift(float metres)
        {
            if (figure == null)
            {
                if (!TryGetComponent(out Characters.EnemyAvatar avatar) || avatar.Visual == null)
                    return;
                figure = avatar.Visual.transform;
                figureFloor = figure.localPosition.y;
            }
            Vector3 p = figure.localPosition;
            p.y = figureFloor + metres / Mathf.Max(0.01f, transform.lossyScale.y);
            figure.localPosition = p;
        }

        // One frame of the fight inside the arena.
        protected abstract bool Fight(Health target, float distance, bool clearShot, float dt);

        // A new phase begins (1, 2), once each.
        protected virtual void PhaseStarted(int phase) { }

        // May a special attack start now? Books the breather after the last one.
        protected bool MayAttack => !Busy && Time.time >= nextAttack && AbilityFx.OnScreen(transform.position);

        protected void AttackStarts(string line, Color color, float warnSeconds)
        {
            Busy = true;
            Flash?.Flash(color, warnSeconds);
            AbilityFx.Shout(Self, line, color);
        }

        protected void AttackEnds()
        {
            nextAttack = Time.time + RestNow;
            // the blow has landed: its follow-through belongs to it
            landed = true;
            Break();
            landed = false;
            if (animator != null)
                animator.Finish();
        }

        protected override void Interrupt()
        {
            nextAttack = Mathf.Max(nextAttack, Time.time + RestNow);
            if (jumping)
            {
                TouchDown();
                jumping = false;
                Self.KeepsTrack = false;
            }
            if (!landed && animator != null)
                animator.Interrupt();
        }

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;

            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.25f;
                if (player == null || player.IsDead)
                    player = FindPlayer();
                Leashed = player != null && homeSet && BossMath.OutOfLeash(home, player.transform.position, BossMath.Leash(leash, IsProvoked), Leashed);
                Self.LetsGo = Leashed;
                // four times a second is enough for the health bar
                if (BossMath.Heals(Leashed, IsProvoked) && Body.Fraction < 1f)
                    Body.Heal(BossMath.Healing(Body.Max, 0.25f));
            }
        }

        static Health FindPlayer()
        {
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Team == Team.Player && !all[i].IsDead)
                    return all[i];
            return null;
        }

        // Help from out of sight, behind him: nobody appears in the picture. With no such place nobody comes.
        protected void CallReserve(Health target)
        {
            if (!CallsHelp)
                return;
            Vector3 player = target.transform.position, away = transform.position - player;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : -transform.forward;
            float feet = Storeys.Feet(transform);
            if (!Storeys.Sample(transform.position, feet, 2f, out Vector3 here))
                return;
            wayIn ??= new UnityEngine.AI.NavMeshPath();
            for (int i = 0; i < 30; i++)
            {
                // farther round every time, then farther off
                float turn = (i % 6 + 1) / 2 * 32f * (i % 2 == 0 ? 1f : -1f);
                Vector3 wish = transform.position + Quaternion.Euler(0f, turn, 0f) * away * (12f + i / 6 * 4f);
                if (!Storeys.Sample(wish, feet, 2f, out Vector3 door) || RangedEnemy.IsOnScreen(Camera.main, door, -0.08f) && Camera.main != null)
                    continue;
                if (!UnityEngine.AI.NavMesh.CalculatePath(here, door, UnityEngine.AI.NavMesh.AllAreas, wayIn) || wayIn.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)
                    continue;
                CallSquad(door, player);
                return;
            }
        }

        UnityEngine.AI.NavMeshPath wayIn;

        // Calls help: a small squad at a point near by that walks to the player. They are taken
        // from the far ends of the map (EnemyRange.MakeRoom): when it is cleared, nobody comes.
        protected void CallSquad(Vector3 at, Vector3 lookAt)
        {
            string[] prefabs = Reserve;
            if (prefabs.Length == 0)
                return;
            float feet = Storeys.Feet(transform);
            if (!Storeys.Sample(new Vector3(at.x, transform.position.y, at.z), feet, 6f, out Vector3 door))
                door = transform.position - transform.forward * 3f;

            var squad = new List<RangedEnemy>(prefabs.Length);
            Vector3 toward = lookAt - door;
            toward.y = 0f;
            Quaternion look = toward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toward) : Quaternion.identity;
            int room = Dustline.Raid.EnemyRange.MakeRoom(prefabs.Length);
            for (int i = 0; i < room; i++)
            {
                Vector3 spot = door + look * new Vector3((i - (prefabs.Length - 1) * 0.5f) * 1.7f, 0f, 0f);
                if (Storeys.Sample(spot, door.y, 2f, out Vector3 free))
                    spot = free;
                RangedEnemy enemy = EnemyRoster.Spawn(prefabs[i], EnemyTier.Standard, spot + Vector3.up * Storeys.CentreHeight, look);
                if (enemy == null)
                    continue;
                enemy.name = prefabs[i] + " (Called)";
                squad.Add(enemy);
            }
            if (squad.Count == 0)
                return;

            var brain = new GameObject("Squad (Called)").AddComponent<SquadBrain>();
            brain.transform.position = door;
            brain.Setup(SquadRoutine.Guard, null, squad.ToArray());
            called = brain;
            calledTo = lookAt;
            // its members get their minds in the next frame
            Invoke(nameof(SendCalled), 0.3f);
        }

        SquadBrain called;
        Vector3 calledTo;

        void SendCalled()
        {
            if (called != null)
                called.SendTo(player != null ? player.transform.position : calledTo);
        }
    }
}
