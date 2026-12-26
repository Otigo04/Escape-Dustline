using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // Ranged enemy (GDD type 1): keeps its distance and shoots. The shot is telegraphed by a short windup, so the
    // dodge can be timed. With a NavMesh in the scene it walks around walls and waits for a clear line before it shoots.
    // On its own (Valeria) it stands idle until the player comes close or it gets hurt, then it stays engaged.
    // In a squad (SquadBrain) an EnemyMind decides instead: guard, camp or patrol, go where the squad heard something,
    // fight, search where the player was last seen, and go back. The squad can send it round the player's side (flank)
    // or keep it shooting (suppress). It reloads after a few volleys, shouts short lines (Barks), and on the raid maps
    // fights the other faction too (scavengers against raiders, Factions) when they meet.
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Health))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class RangedEnemy : MonoBehaviour
    {
        [SerializeField] EnemyDefinition definition;
        [SerializeField] float muzzleHeight = 0.3f;
        [SerializeField] float muzzleForward = 0.6f;
        [SerializeField] Color telegraphColor = new Color(1f, 0.9f, 0.3f);
        [SerializeField, Min(0f)] float deathDelay = 0.35f;
        // Standard, Veteran or Champion (EnemyTiers); maps and spawners set it with SetTier
        [SerializeField] EnemyTier tier = EnemyTier.Standard;

        CharacterController controller;
        Health health;
        HitFlash flash;
        EnemyAvatar avatar;

        Health target;
        float nextTargetSearch;
        bool engaged;

        bool windingUp;
        float windupEnd;
        float nextShotTime;

        int burstLeft;
        float nextBurstShot;

        float nextGrenadeTime = float.PositiveInfinity;
        float throwEnd;
        bool throwing;

        float strafeSign = 1f;
        float nextStrafeFlip;
        float verticalVelocity;

        // aim: the player's body for its velocity, a locked direction (marksman), the thin aim line of the telegraph
        CharacterController targetBody;
        Health bodyOf;
        bool aimLocked;
        Vector3 lockedDirection;
        LineRenderer aimLine;

        // squad tactics: circling to the side, grenades at a player who hides behind cover
        bool flanking;
        float nextFlankThink;
        float coveredSince = float.PositiveInfinity;
        const float CoverGrenadeAfter = 2.5f;

        // the bomber's vest, null for all others
        ExplosiveVest vest;

        // scavenger or raider (set by the squad, or from the rank for a lone enemy on a raid map); None = no infighting
        Faction faction;
        bool factionSet;
        // the target is the player (false: an enemy of the other faction)
        bool targetIsPlayer = true;
        // the player hurt this enemy lately: he is the target, whatever else is around
        float playerAggroUntil;
        // who made it angry: the others are safe for that long
        Health shotBy;
        const float PlayerAggroSeconds = 6f;
        // the other faction is noticed a little closer than the player (squads camped across a field leave each other
        // alone until a feud or a noise brings them together)
        const float RivalSight = 0.75f;
        // a fight between factions nobody watches goes slower, so it is still going when the player gets there
        const float UnseenInfightPace = 1.8f;

        // grenades: its own (definition) or the raiders' one for veterans (EnemyGrenades); where the next one goes
        GrenadeDefinition grenade;
        float grenadeCooldown;
        bool grenadeOnlyAtCover;
        Vector3 throwTarget;
        LineRenderer throwArc;
        const float ThrowWindup = 0.75f;

        // veterans of the hard maps carry a flashbang too; one of them flies at most every FlashPause seconds in the whole raid
        GrenadeDefinition flashbang;
        bool throwsFlash;
        static float nextFlashbang;

        // smoke or a flash between it and the target: it only knows where he was, shoots there blindly for a moment and
        // then goes to look
        bool veiled;
        float veiledSince, nextVeilLook;
        bool veilLook;
        Vector3 knownAt;
        const float BlindFireSeconds = 3f;
        const float BlindFireSpread = 16f;
        const float BlindPace = 0.3f;

        // reloads: volleys left in the magazine, -1 = not loaded yet
        int volleysLeft = -1;
        bool reloading;
        float reloadEnd;

        // squad orders (SquadBrain): walk round to a point at the player's side, or stay and keep shooting
        bool flankOrder;
        Vector3 flankPoint;
        float flankUntil;
        float suppressUntil;

        // a blast throws the enemy (KnockbackReceiver): no shots, no steps until it lands
        Fx.KnockbackReceiver knock;

        // barks: when it last said something, the mind's state last frame
        public float LastBark { get; set; } = float.NegativeInfinity;
        MindState lastState = MindState.Routine;
        const float FuseDistance = 2.2f;

        bool started;
        float zigzagPhase;
        EnemyTiers.Stats tierStats = EnemyTiers.For(EnemyTier.Standard);

        // the footprints it follows after it lost the player (Blackpine Forest), null on all other maps
        Dustline.Raid.TrailFollower trail;

        // walks around walls when the scene has a NavMesh, points straight at the player otherwise
        readonly EnemyNavigator navigator = new EnemyNavigator();
        float nextLineCheck;
        bool lineOpen = true;
        // the same line as low as a gun of ordinary size is held: a big one sees over things that stop the player's bullets
        bool shotOpen = true;
        static readonly RaycastHit[] lineHits = new RaycastHit[8];

        // Co-op: nobody acts by themselves. While the raid waits for everybody, and on every device but the one of the host.
        public static bool Hold { get; set; }
        // Its shot: weapon, muzzle, direction, scatter in degrees.
        public static event System.Action<RangedEnemy, WeaponDefinition, Vector3, Vector3, float> Shot;
        // Where it came into the world.
        public Vector3 BornAt { get; private set; }

        // Set by Tag-Nacht part 2 (DayNightCycle): how far enemies see, as a factor on the detection range.
        public static System.Func<float> DetectionScale = () => 1f;
        // Set by NightRaid: a factor on the health of an enemy (night, contract, wanted boss), read when its health is set (Awake, SetTier).
        public static System.Func<EnemyDefinition, float> HealthScale = _ => 1f;
        // Set by a map (the power cut of the industrial zone): one more factor on how far enemies see.
        public static System.Func<float> SightScale = () => 1f;
        // Set by the weather (WeatherDirector). Haze: the player beyond this many metres is not seen, shot at or hit by an ability,
        // whatever else the enemy knows, because the player cannot see him either. WeatherNotice: factor on the detection range.
        public static float Haze = float.PositiveInfinity;
        public static float WeatherNotice = 1f;
        // Set by a map with cover to hide in (the crop of Harvest Fields): from how far this body can be seen at most.
        public static System.Func<Health, float> CoverRange = NoCover;
        static float NoCover(Health body) => float.PositiveInfinity;
        public static void ForgetCover() => CoverRange = NoCover;
        // Time.time at which an enemy (a boss) last fought the player. The music listens to this.
        public static float PlayerEngagedAt { get; private set; } = float.NegativeInfinity;
        public static float BossEngagedAt { get; private set; } = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            DetectionScale = () => 1f;
            HealthScale = _ => 1f;
            SightScale = () => 1f;
            CoverRange = NoCover;
            Haze = float.PositiveInfinity;
            WeatherNotice = 1f;
            PlayerEngagedAt = BossEngagedAt = float.NegativeInfinity;
            Hold = false;
            Shot = null;
            active.Clear();
            sharedGrenade = null;
            nextFlashbang = 0f;
        }

        // The distance at which this enemy notices the player, used for every "do I see the player" decision.
        public float EffectiveDetectionRange() => definition != null ? definition.DetectionRange * Mathf.Max(0f, DetectionScale()) * Mathf.Max(0f, SightScale()) * WeatherNotice : 0f;

        // The same for one body, which may hide in something.
        // Tall crop hides nobody from this one (The Reaper: it is his field).
        public bool SeesThroughCover { get; set; }

        // Set by an ability that hunts the player from outside the picture (the Reaper in the wheat): he is not lost meanwhile.
        public bool KeepsTrack { get; set; }
        // A boss who jumps after the player does not forget him behind a crate, once the fight has begun.
        public bool Relentless { get; set; }
        const float RelentlessWithin = 20f;
        // Set by a boss while he walks home, the player is out of his arena.
        public bool LetsGo
        {
            get => letsGo;
            set
            {
                if (value && !letsGo && engaged)
                    BossFightOver();
                letsGo = value;
            }
        }
        bool letsGo;

        // The boss fell or let go: the music fades now and does not go through the hold of a fight first. Whoever is still
        // fighting (his guards, another boss) sets the times again in the next frame.
        static void BossFightOver() => PlayerEngagedAt = BossEngagedAt = float.NegativeInfinity;

        // How fast it walks: 1 = normal. Set by an ability.
        public float MovePace { get; set; } = 1f;

        float SightTo(Health body)
        {
            float range = Mathf.Min(EffectiveDetectionRange() * (mind != null && mind.IsWary(Time.time) ? WarySight : 1f), CoverTo(body));
            if (targetIsPlayer)
                range = Mathf.Min(range, Haze);
            return Rest != null ? Rest.Sight(range) : range;
        }

        // The player stands behind the fog.
        public bool Hazed() => HazedFrom(transform.position);

        // The same for something of his that looks from another place (MiniTurret).
        public bool HazedFrom(Vector3 eye)
        {
            if (!targetIsPlayer || float.IsPositiveInfinity(Haze) || target == null)
                return false;
            Vector3 d = target.transform.position - eye;
            d.y = 0f;
            return d.sqrMagnitude > Haze * Haze;
        }

        // busy with something else when the raid starts (EnemyRest.Settle), null for most
        public EnemyRest Rest { get; set; }
        // on guard since the squad found one of its dead (BodyWatch)
        const float WarySight = 1.15f;
        // one of the people in the houses (Raid/Indoors): sleeps sooner than others, and his body holds less
        public bool AtHome { get; set; }
        // goes about its round however far the player is (EnemySleep)
        public bool StaysAwake { get; set; }

        float CoverTo(Health body) => SeesThroughCover ? float.PositiveInfinity : CoverRange(body);

        // Time.time of its last shot.
        public float LastShotAt { get; private set; } = float.NegativeInfinity;

        EnemyMind mind;
        bool wasHit;
        float lookYaw;
        float nextLookTurn;
        // how long this enemy has wanted to walk without getting anywhere (squad mates or a car in the way)
        float stuckFor;

        // every enemy in the raid, to keep some room between squad mates
        static readonly System.Collections.Generic.List<RangedEnemy> active = new System.Collections.Generic.List<RangedEnemy>();
        const float Personal = 1.35f;
        const float StuckSeconds = 2f;

        // the spot of this enemy around the player (EnemyRing), and whether it is any use
        Vector3 slotPoint;
        bool slotGood;
        float nextSlot;
        float slotBanUntil;
        // wants to walk but does not get on: a step aside, the other way the next time
        float jammedFor;
        float detourUntil;
        Vector3 detour;
        float detourSide = 1f;
        const float JamSeconds = 0.45f;

        // every living enemy that is switched on
        public static System.Collections.Generic.IReadOnlyList<RangedEnemy> Active => active;

        // a special way of fighting (IEnemyAbility), null for most
        IEnemyAbility ability;
        bool abilityMoved;
        bool asleep;

        // How fast it shoots and reloads: 1 = normal, 1.25 = a quarter faster (boss phases).
        public float WeaponPace { get; set; } = 1f;
        // After every shot of its own weapon, with the target.
        public System.Action<Health> OnFired;

        // Far away with nothing to do (EnemySleep): Update rests, the animation stands still.
        public bool Asleep
        {
            get => asleep;
            set
            {
                if (asleep == value)
                    return;
                asleep = value;
                // the avatar drives the animation by hand; without it the figure stands frozen and costs nothing off screen
                if (avatar != null)
                    avatar.enabled = !value;
                // a houseful of people far away: not even a figure
                if (AtHome && avatar != null && avatar.Visual != null)
                    avatar.Visual.gameObject.SetActive(!value);
            }
        }

        // Walks this way for this frame (m/s, flat). Only inside IEnemyAbility.Tick, once.
        public void AbilityMove(Vector3 flatVelocity)
        {
            flatVelocity.y = 0f;
            abilityMoved = true;
            Move(flatVelocity);
        }

        // Puts it there, through the air: nothing on the way stops it. Only inside IEnemyAbility.Tick.
        public void AbilityFly(Vector3 to)
        {
            abilityMoved = true;
            verticalVelocity = 0f;
            transform.position = to;
            // or the CharacterController goes on from where it was
            Physics.SyncTransforms();
        }

        // Turns towards a direction as fast as this type turns.
        public void AbilityFace(Vector3 flatDirection, float dt)
        {
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.0001f)
                return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flatDirection, Vector3.up), definition.TurnSpeed * dt);
        }

        // True if the point is on this storey and nothing solid stands in between (bodies do not count). A new look every
        // call, so not for every frame.
        public bool ClearShotTo(Vector3 point)
        {
            if (!Storeys.Same(Storeys.Feet(transform), point.y))
                return false;
            // up to chest height, so the ground at a spot on the ground is not in the way
            Vector3 from = transform.position;
            point.y = Mathf.Max(point.y, Storeys.GroundAt(point, 0f) + 0.6f);
            return Open(from, point);
        }

        // No shot, throw or flank reaches another storey.
        bool SameStorey(Component other) => Storeys.SameFeet(transform, other.transform);

        // Puts this enemy under the orders of a squad (SquadBrain). Without it the enemy acts on its own as before.
        public void JoinSquad(EnemyMind squadMind)
        {
            mind = squadMind;
            lookYaw = transform.eulerAngles.y;
        }

        public EnemyMind Mind => mind;

        public bool IsEngaged => engaged;
        public EnemyDefinition Definition => definition;
        public Health Health => health;
        public EnemyTier Tier => tier;
        public bool IsFlanking => flanking;
        public string Title => definition != null ? EnemyTiers.Title(tier, definition.DisplayName) : name;
        public Faction Faction => faction;
        public Health Target => target;
        public bool TargetIsPlayer => targetIsPlayer;
        public bool HasFlankOrder => flankOrder;
        public bool IsSuppressing => Time.time < suppressUntil;
        public bool IsReloading => reloading;
        public bool CarriesGrenade => grenade != null;
        // smoke or a flash hides the target from it right now
        public bool IsVeiled => veiled;
        // where a bark floats, over the head
        public float HeadHeight => 2.1f * transform.lossyScale.y;

        // Scavenger or raider. Called by the squad at its start; a lone enemy takes its rank's side.
        public void SetFaction(Faction newFaction)
        {
            faction = newFaction;
            factionSet = true;
            if (health != null)
                health.Faction = newFaction;
        }

        // Squad orders (SquadBrain): go round to this point, then fight on from there.
        public void OrderFlank(Vector3 point, float seconds)
        {
            flankOrder = true;
            flankPoint = point;
            flankUntil = Time.time + seconds;
            suppressUntil = 0f;
        }

        // Squad orders: stay and keep the player busy, a bit faster shooting for a while.
        public void OrderSuppress(float seconds)
        {
            flankOrder = false;
            suppressUntil = Time.time + seconds;
        }

        public void ClearOrders()
        {
            flankOrder = false;
            suppressUntil = 0f;
        }

        Transform MuzzleTransform => avatar != null && avatar.Visual != null ? avatar.Visual.Muzzle : null;

        void Awake()
        {
            BornAt = transform.position;
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            flash = GetComponent<HitFlash>();
            avatar = GetComponent<EnemyAvatar>();
            vest = GetComponent<ExplosiveVest>();
            TryGetComponent(out ability);
            zigzagPhase = Random.Range(0f, 6.3f);
            tierStats = EnemyTiers.For(tier);

            if (definition != null)
                health.Configure(Team.Enemy, definition.MaxHealth * tierStats.Health * Mathf.Max(0.1f, HealthScale(definition)));
            health.DamageTakenMultiplier = tierStats.DamageTaken;
            if (definition != null)
                health.Armor = EnemyArmor.Of(definition.Rank, definition.MaxHealth, tier);
            if (tier != EnemyTier.Standard)
                transform.localScale *= tierStats.Scale;
            PickGrenade();
        }

        void Start()
        {
            started = true;
            ShowTier();
            // a lone enemy on a raid map takes its rank's side; a squad sets the squad's side (SquadBrain.Start)
            if (!factionSet && definition != null && EnemyFactions.ActiveIn(gameObject.scene.name))
                SetFaction(EnemyFactions.FromRank(definition.Rank));
        }

        // Its own grenade, or the raiders' grenade for veteran and champion gunners and stormers (EnemyGrenades).
        void PickGrenade()
        {
            if (definition == null)
                return;
            grenade = definition.Grenade;
            grenadeCooldown = definition.GrenadeCooldown;
            grenadeOnlyAtCover = definition.GrenadeOnlyAtCover;
            if (grenade == null && EnemyGrenades.Carries(false, definition.Rank, definition.Role, tier))
            {
                grenade = SharedGrenade();
                grenadeCooldown = Mathf.Max(definition.GrenadeCooldown, 9f) * EnemyGrenades.VeteranCooldownScale;
                grenadeOnlyAtCover = true;
            }
            flashbang = EnemyGrenades.CarriesFlash(RaidThreat.Difficulty, definition.Rank, definition.Role, tier) ? EnemyGrenades.Flashbang() : null;
        }

        static GrenadeDefinition sharedGrenade;

        // The raider's grenade (Enemy_Raider), read from the roster so no extra asset is needed.
        static GrenadeDefinition SharedGrenade()
        {
            if (sharedGrenade != null)
                return sharedGrenade;
            GameObject raider = EnemyContent.Load()?.Prefab(EnemyRoster.Raider);
            RangedEnemy enemy = raider != null ? raider.GetComponent<RangedEnemy>() : null;
            sharedGrenade = enemy != null && enemy.definition != null ? enemy.definition.Grenade : null;
            return sharedGrenade;
        }

        // Makes this enemy a veteran or champion (or back to standard, before the fight): health, armor, size, aim, marks
        // and loot. Call right after spawning or placing it, before it was hurt.
        public void SetTier(EnemyTier newTier)
        {
            if (newTier == tier || health == null || health.IsDead)
                return;

            float oldScale = tierStats.Scale;
            tier = newTier;
            tierStats = EnemyTiers.For(tier);
            if (definition != null)
                health.Configure(Team.Enemy, definition.MaxHealth * tierStats.Health * Mathf.Max(0.1f, HealthScale(definition)));
            health.DamageTakenMultiplier = tierStats.DamageTaken;
            if (definition != null)
                health.Armor = EnemyArmor.Of(definition.Rank, definition.MaxHealth, tier);
            transform.localScale *= tierStats.Scale / oldScale;
            PickGrenade();
            if (started)
                ShowTier();
        }

        void ShowTier()
        {
            if (tier == EnemyTier.Standard)
                return;
            EnemyAccents.AddTierMarks(gameObject, tier);
            GetComponent<EnemyHealthBar>()?.SetColor(tierStats.Color);
            flash?.Refresh();
        }

        void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            // enemies slip past each other (MakeRoom keeps them apart), a doorway full of them cannot jam any more
            foreach (RangedEnemy other in active)
                if (other != null && other.controller != null && other.controller.enabled)
                    Physics.IgnoreCollision(controller, other.controller);
            active.Add(this);
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
            active.Remove(this);
        }

        void Update()
        {
            if (health.IsDead || definition == null || asleep || Hold)
                return;

            if (Time.time >= nextTargetSearch)
            {
                target = FindTarget();
                nextTargetSearch = Time.time + 0.25f;
                if (knock == null)
                    TryGetComponent(out knock);
            }

            Vector3 desired = Vector3.zero;

            if (mind != null)
                Think();
            if (engaged && targetIsPlayer && target != null && !target.IsDead)
                FightsPlayer();

            // still getting to his feet
            if (Rest != null && Rest.Holds)
            {
                StopAim();
                StopArc();
                windingUp = false;
                throwing = false;
                burstLeft = 0;
                Move(Vector3.zero);
                return;
            }

            // thrown by a blast: nothing but the fall
            if (knock != null && knock.IsStaggered)
            {
                StopAim();
                StopArc();
                windingUp = false;
                throwing = false;
                burstLeft = 0;
                Move(Vector3.zero);
                return;
            }

            if (reloading && Time.time >= reloadEnd)
            {
                reloading = false;
                volleysLeft = -1;
            }

            // blinded: staggers back, no shots, no sense of direction
            if (FlashStatus.On(gameObject))
            {
                StopAim();
                StopArc();
                windingUp = false;
                throwing = false;
                burstLeft = 0;
                flankOrder = false;
                Vector3 stagger = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.7f + zigzagPhase) * 100f, 0f) * -transform.forward;
                Move(EnemySteps.Free(transform.position, Storeys.Feet(transform), stagger, 0.8f) * (definition.MoveSpeed * BlindPace));
                return;
            }

            if (target != null && !target.IsDead)
            {
                LookThroughSmoke();
                Vector3 offset = Known - transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;

                // only what the player can see may notice, shoot or throw at him; a fight with the other faction goes on
                // anywhere (that is how the player comes across one)
                bool level = SameStorey(target);
                bool seen = level && (!targetIsPlayer || InPicture(Camera.main) && !Hazed());
                if (mind == null && !engaged && seen && distance <= SightTo(target) && NoWallBefore())
                    engaged = true;

                // the first grenade comes a little after the fight starts
                if (engaged && float.IsPositiveInfinity(nextGrenadeTime))
                    nextGrenadeTime = Time.time + grenadeCooldown * 0.6f;

                if (engaged && Time.time >= nextFlankThink)
                {
                    flanking = definition.FlankChance > 0f && Random.value < definition.FlankChance && MatesFighting() > 0;
                    if (flanking)
                        strafeSign = Random.value < 0.5f ? -1f : 1f;
                    nextFlankThink = Time.time + Random.Range(4f, 6f);
                }

                if (engaged && level && ability != null)
                {
                    abilityMoved = false;
                    if (ability.Tick(this, target, distance, seen && !veiled && HasClearShot() && shotOpen, Time.deltaTime))
                    {
                        StopAim();
                        StopArc();
                        windingUp = false;
                        throwing = false;
                        burstLeft = 0;
                        if (!abilityMoved)
                            Move(Vector3.zero);
                        return;
                    }
                }

                if (engaged && vest != null)
                {
                    desired = UpdateBomber(offset, distance, seen);
                    Move(desired);
                    return;
                }

                // sent round the player's side by the squad: walk there, no shots on the way
                if (engaged && flankOrder && targetIsPlayer)
                {
                    Vector3 to = flankPoint - transform.position;
                    to.y = 0f;
                    if (Time.time >= flankUntil || to.sqrMagnitude < 2.25f || stuckFor >= StuckSeconds || !level)
                    {
                        flankOrder = false;
                        stuckFor = 0f;
                    }
                    else
                    {
                        StopAim();
                        StopArc();
                        windingUp = false;
                        throwing = false;
                        burstLeft = 0;
                        Vector3 route = navigator.Direction(transform.position, flankPoint, Time.time);
                        if (route == Vector3.zero)
                            route = to.normalized;
                        route = Unjam(route);
                        FaceTowards(route);
                        Vector3 moved = controller.velocity;
                        moved.y = 0f;
                        stuckFor = moved.sqrMagnitude < 0.04f ? stuckFor + Time.deltaTime : 0f;
                        Move(route * definition.MoveSpeed * 1.15f);
                        return;
                    }
                }

                if (engaged && distance > 0.01f)
                {
                    Vector3 toward = offset / distance;
                    // around walls when there is a NavMesh, straight at the player when not
                    Vector3 walk = navigator.Direction(transform.position, Goal(level, distance), Time.time);
                    if (walk == Vector3.zero)
                        walk = toward;
                    // with a NavMesh: no shots into stone, walk until there is a line to the player
                    // nor over a machine the player cannot shoot back over
                    bool openShot = level && NoWallBefore() && shotOpen;
                    FaceTowards(openShot ? toward : walk);
                    if (seen && openShot)
                    {
                        coveredSince = float.PositiveInfinity;
                        if (grenadeOnlyAtCover || !UpdateThrowing(distance))
                            UpdateShooting(toward, distance);

                        // Stand still while winding up, so the shot is readable.
                        // A boss does not: his warnings are bigger, and he must not be a target that waits.
                        if (!windingUp && !throwing)
                            desired = ChooseMovement(toward, walk, distance);
                        else if (Weight == 2 && !throwing)
                            desired = ChooseMovement(toward, walk, distance) * BossWindupPace;
                    }
                    else if (veiled && !Hunts)
                    {
                        // into the smoke where he was seen last, for a moment; then there, and look
                        coveredSince = float.PositiveInfinity;
                        throwing = false;
                        StopArc();
                        if (seen && Time.time - veiledSince < BlindFireSeconds && distance > 0.5f && level)
                        {
                            FaceTowards(toward);
                            UpdateShooting(toward, distance);
                        }
                        else
                        {
                            StopAim();
                            windingUp = false;
                            burstLeft = 0;
                            desired = distance > EnemyMind.ArriveDistance ? Unjam(walk) * (definition.MoveSpeed * VeiledPace) : Vector3.zero;
                        }
                    }
                    else
                    {
                        // a player who hides behind cover for a while gets a grenade (seen, but no line to shoot)
                        if (seen && float.IsPositiveInfinity(coveredSince))
                            coveredSince = Time.time;
                        bool camping = seen && Time.time - coveredSince >= CoverGrenadeAfter;
                        if (!seen)
                            coveredSince = float.PositiveInfinity;

                        // out of the picture or behind a wall: no shots from nowhere, come closer first
                        StopAim();
                        windingUp = false;
                        burstLeft = 0;
                        if (camping && UpdateThrowing(distance))
                            desired = Vector3.zero;
                        else
                        {
                            throwing = false;
                            StopArc();
                            desired = Unjam(walk) * (definition.MoveSpeed * Hurry(distance));
                        }
                    }
                }
            }
            else
            {
                StopAim();
                StopArc();
                windingUp = false;
                throwing = false;
                burstLeft = 0;
            }

            if (mind != null && !engaged)
            {
                StopAim();
                StopArc();
                windingUp = false;
                throwing = false;
                burstLeft = 0;
                flankOrder = false;
                desired = FollowMind();
            }

            Move(desired);
        }

        const float VeiledPace = 0.7f;

        // Knows where the player is without seeing him (an ability, a boss in the fight): smoke only costs him the shot.
        bool Hunts => KeepsTrack || Relentless;

        // Where it believes the target to be.
        Vector3 Known => veiled && !Hunts ? knownAt : target.transform.position;

        // Remembers the last place while smoke or a flash hides the target. Looks five times a second.
        void LookThroughSmoke()
        {
            bool now = Veil();
            if (now && !veiled)
            {
                veiledSince = Time.time;
                flankOrder = false;
                slotGood = false;
            }
            veiled = now;
            if (!veiled)
                knownAt = target.transform.position;
        }

        bool Veil()
        {
            if (Hazed())
                return true;
            if (!SmokeCloud.Any)
                return FlashStatus.On(gameObject);
            if (Time.time >= nextVeilLook)
            {
                nextVeilLook = Time.time + 0.2f;
                veilLook = SmokeCloud.Blocks(transform.position, target.transform.position, Weight == 2 ? SmokeSight.BossNear : SmokeSight.Near);
            }
            return veilLook || FlashStatus.On(gameObject);
        }

        // What the squad member noticed this frame goes to its mind; the mind's fight state is this enemy's engaged.
        void Think()
        {
            var sense = new MindSense { Time = Time.time, Position = transform.position, Feet = Storeys.Feet(transform), WasHit = wasHit, Blocked = stuckFor >= StuckSeconds };
            wasHit = false;
            if (sense.Blocked)
                stuckFor = 0f;
            if (target != null && !target.IsDead)
            {
                sense.PlayerPosition = target.transform.position;
                Vector3 offset = target.transform.position - transform.position;
                offset.y = 0f;
                // a rival was only picked in range and in line of sight (FindTarget)
                sense.SeesPlayer = SameStorey(target) && (targetIsPlayer
                    ? KeepsTrack || Relentless && engaged && offset.sqrMagnitude < RelentlessWithin * RelentlessWithin || InPicture(Camera.main) && offset.magnitude <= SightTo(target) && NoWallBefore()
                    : offset.magnitude <= SightTo(target));
            }

            mind.Tick(sense);
            engaged = mind.State == MindState.Engaged;
            if (Rest != null)
            {
                if (!mind.IsIdle)
                    Rest.Rise();
                // whoever comes through his door has a moment before the first shot
                if (engaged && targetIsPlayer && Rest.Startle() is float moment && moment > 0f)
                    nextShotTime = Mathf.Max(nextShotTime, Time.time + moment);
            }
            Dustline.Raid.SnowTracks.Hunt(ref trail, this);
            BarkOnChange(mind.State);
        }

        // The music listens. A boss on his way home (LetsGo) is no fight any more.
        void FightsPlayer()
        {
            if (LetsGo)
                return;
            PlayerEngagedAt = Time.time;
            if (definition.Rank == EnemyRank.Boss)
                BossEngagedAt = Time.time;
        }

        // Says what changed: the player (or the other faction) spotted, a noise heard, the player lost.
        void BarkOnChange(MindState state)
        {
            MindState before = lastState;
            lastState = state;
            if (state == before)
                return;
            if (state == MindState.Engaged)
                Barks.Say(this, targetIsPlayer ? BarkKind.Spotted : Barks.RivalLine(faction));
            else if (state == MindState.Alerted && before == MindState.Routine)
                Barks.Say(this, mind.Careful ? BarkKind.Body : BarkKind.Alerted);
            else if (state == MindState.Search && before == MindState.Engaged && targetIsPlayer)
                Barks.Say(this, BarkKind.Searching);
        }

        // Walking for routine, alarm, search and the way back: slow on a round, quick to an alarm.
        Vector3 FollowMind()
        {
            if (!mind.HasDestination)
            {
                stuckFor = 0f;
                LookAround();
                return Vector3.zero;
            }

            Vector3 walk = navigator.Direction(transform.position, mind.Destination, Time.time);
            if (walk == Vector3.zero)
                return Vector3.zero;

            walk = Unjam(walk);
            FaceTowards(walk);
            lookYaw = transform.eulerAngles.y;

            // wanted to walk last frame but hardly moved: count up, the mind takes a long block as "arrived"
            Vector3 moved = controller.velocity;
            moved.y = 0f;
            // the steps aside of Unjam are movement too: at the end of a way that does not get there they would go on forever
            stuckFor = moved.sqrMagnitude < 0.04f || navigator.AtEnd(transform.position) ? stuckFor + Time.deltaTime : 0f;

            float pace = mind.Careful ? 0.55f : mind.State == MindState.Alerted ? 0.9f : mind.State == MindState.Search ? 0.65f : 0.45f;
            return walk * definition.MoveSpeed * pace;
        }

        // Slides apart from others standing too close, m/s. The boss and a brute do not give way to smaller ones.
        Vector3 MakeRoom()
        {
            Vector3 push = Vector3.zero;
            Vector3 here = transform.position;
            float size = transform.lossyScale.y;
            for (int i = 0; i < active.Count; i++)
            {
                RangedEnemy other = active[i];
                if (other == this)
                    continue;
                Vector3 away = here - other.transform.position;
                away.y = 0f;
                // at the post they may sit closer together, by the fire for example
                float room = (engaged ? Personal : 0.95f) * 0.5f * (size + other.transform.lossyScale.y);
                if (away.sqrMagnitude >= room * room || other.health.IsDead || !SameStorey(other) || Weight > other.Weight)
                    continue;
                float distance = away.magnitude;
                // exactly in the same spot: everybody has an own way out
                Vector3 way = distance > 0.02f ? away / distance : Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward;
                push += way * EnemySteps.Push(distance, room);
            }

            return Vector3.ClampMagnitude(push, 3f);
        }

        int Weight => definition == null ? 0 : definition.Rank == EnemyRank.Boss ? 2 : definition.Role == EnemyRole.Tank ? 1 : 0;

        // Where to walk in the fight: the own spot around the player when it is reachable and has a line to him, else he himself.
        Vector3 Goal(bool level, float distance)
        {
            Vector3 at = Known;
            if (veiled && !Hunts)
                return at;
            if (!level || !targetIsPlayer || Weight == 2 || Time.time < slotBanUntil || distance < 2f)
                return at;

            Vector3 left = slotPoint - transform.position;
            left.y = 0f;
            if (Time.time >= nextSlot)
            {
                nextSlot = Time.time + Random.Range(0.5f, 0.8f);
                slotGood = FindSlot(at);
            }
            else if (slotGood && left.sqrMagnitude < 0.8f)
            {
                // there, and still no shot: straight at him for a while
                if (!lineOpen || !shotOpen)
                {
                    slotGood = false;
                    slotBanUntil = Time.time + 2.5f;
                }
            }
            return slotGood ? slotPoint : at;
        }

        bool FindSlot(Vector3 at)
        {
            if (!EnemyRing.Find(this, out EnemyRing.Slot slot))
                return false;
            // inside the picture, otherwise it could not shoot from there
            float far = Mathf.Clamp((definition.PreferredMinDistance + definition.PreferredMaxDistance) * 0.5f, 1.2f, 6f);
            Vector3 way = Quaternion.Euler(0f, slot.Angle, 0f) * Vector3.forward;
            for (int i = 0; i < 2; i++, far *= 0.6f)
            {
                Vector3 wish = at + way * far;
                if (!Storeys.Sample(wish, Storeys.FeetOf(at), 1f, out Vector3 spot))
                    continue;
                if (!Open(at, new Vector3(spot.x, at.y, spot.z)))
                    continue;
                slotPoint = spot;
                return true;
            }
            return false;
        }

        // Out of the picture nobody strolls, and a boss who lost touch comes with long strides.
        float Hurry(float distance)
        {
            if (!targetIsPlayer || distance <= definition.PreferredMaxDistance + 1f)
                return 1f;
            float far = distance > 12f ? 0.2f : 0f;
            return (Weight == 2 ? 1.5f : 1.25f) + far;
        }

        // The way on, or a step aside when something holds it up.
        Vector3 Unjam(Vector3 way)
        {
            if (Time.time < detourUntil && detour != Vector3.zero)
                return detour;
            Vector3 moved = controller.velocity;
            moved.y = 0f;
            jammedFor = moved.sqrMagnitude < 0.15f ? jammedFor + Time.deltaTime : 0f;
            if (jammedFor < JamSeconds)
                return way;
            jammedFor = 0f;
            detourSide = -detourSide;
            detour = EnemySteps.Free(transform.position, Storeys.Feet(transform), Quaternion.Euler(0f, 75f * detourSide, 0f) * way, 0.8f);
            detourUntil = Time.time + 0.5f;
            slotGood = false;
            slotBanUntil = Time.time + 1.5f;
            return detour != Vector3.zero ? detour : way;
        }

        // A guard turns its head now and then, a searcher looks around more often; by the fire nobody moves.
        void LookAround()
        {
            bool searching = mind.State == MindState.Search;
            if (!searching && (mind.Routine == SquadRoutine.Camp || Rest != null && Rest.Resting && Rest.Pose != RestPose.Stand))
                return;

            if (Time.time >= nextLookTurn)
            {
                lookYaw += Random.Range(-1f, 1f) * (searching ? 110f : 60f);
                nextLookTurn = Time.time + (searching ? Random.Range(1f, 2f) : Random.Range(3f, 6f));
            }

            Quaternion wanted = Quaternion.Euler(0f, lookYaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, definition.TurnSpeed * 0.35f * Time.deltaTime);
        }

        // Of somebody as tall as a boss the feet are enough: the player has him before his eyes long before his middle is there.
        public bool InPicture(Camera camera)
        {
            Vector3 at = transform.position;
            float tall = transform.lossyScale.y;
            return IsOnScreen(camera, at) || tall > 1.25f && IsOnScreen(camera, at + Vector3.down * (Storeys.CentreHeight * tall * 0.9f));
        }

        // True if the position is inside the picture of this camera, a little away from the edge. Without a camera: true.
        // With friends in the raid also inside the picture of one of them: nothing may appear or vanish in front of anybody.
        public static bool IsOnScreen(Camera camera, Vector3 position, float margin = 0.03f)
        {
            if (camera == null || InPicture(camera, position, margin))
                return true;
            Raid.RaidPlayers players = Raid.RaidManager.Instance != null ? Raid.RaidManager.Instance.Players : null;
            if (players == null)
                return false;
            for (int i = 0; i < players.All.Count; i++)
                if (players.All[i] != players.Local && players.All[i].Alive && InPicture(camera, players.InLocalPicture(position, players.All[i].Body), margin))
                    return true;
            return false;
        }

        // The same for the picture of this one player: an enemy only starts on somebody who can see it.
        public static bool IsOnScreenOf(Health viewer, Vector3 position, float margin = 0.03f)
        {
            Camera camera = Camera.main;
            if (camera == null)
                return true;
            Raid.RaidManager raid = Raid.RaidManager.Instance;
            return InPicture(camera, raid != null ? raid.Players.InLocalPicture(position, viewer) : position, margin);
        }

        static bool InPicture(Camera camera, Vector3 position, float margin)
        {
            Vector3 p = camera.WorldToViewportPoint(position);
            return p.z > 0f && p.x > margin && p.x < 1f - margin && p.y > margin && p.y < 1f - margin;
        }

        void UpdateShooting(Vector3 toward, float distance)
        {
            WeaponDefinition weapon = definition.Weapon;
            if (weapon == null)
                return;

            if (burstLeft > 0)
            {
                if (Time.time < nextBurstShot)
                    return;

                burstLeft--;
                nextBurstShot = Time.time + weapon.BurstInterval;
                Fire(weapon);
                if (burstLeft == 0)
                {
                    // the squad's suppressors shoot a little faster while their mates go round
                    float pace = IsSuppressing ? 0.7f : 1f;
                    if (!targetIsPlayer && !IsOnScreen(Camera.main, transform.position))
                        pace = UnseenInfightPace;
                    nextShotTime = Time.time + weapon.FireInterval * pace / Mathf.Max(0.1f, WeaponPace * RaidThreat.Current.Pace);
                    aimLocked = false;
                    if (--volleysLeft <= 0)
                        StartReload(weapon);
                }
                return;
            }

            if (windingUp)
            {
                UpdateAim(weapon);
                if (Time.time < windupEnd)
                    return;

                StopAim();
                windingUp = false;
                burstLeft = weapon.BurstCount;
                nextBurstShot = Time.time;
                return;
            }

            if (volleysLeft < 0)
                volleysLeft = EnemyReload.Volleys(weapon.MagazineSize, weapon.BurstCount);
            if (reloading)
                return;

            if (distance <= weapon.Range && Time.time >= nextShotTime)
            {
                aimLocked = false;
                windingUp = true;
                float windup = RaidThreat.Windup(definition.WindupSeconds, definition.Rank);
                windupEnd = Time.time + windup;
                if (flash != null)
                    flash.Flash(telegraphColor, windup);
                CombatFx.Telegraph(MuzzleTransform, windup);
            }
        }

        // Winds up and throws a grenade at the target. True while busy with it. Telegraphed: the spot is chosen when the
        // windup starts, a dashed arc shows where it will land, the enemy glows orange and shouts "Grenade!".
        bool UpdateThrowing(float distance)
        {
            if (grenade == null)
                return false;

            if (throwing)
            {
                if (Time.time < throwEnd)
                {
                    ShowArc(HandPosition(), throwTarget);
                    return true;
                }

                throwing = false;
                StopArc();
                nextGrenadeTime = Time.time + grenadeCooldown;
                Grenade.Throw(throwsFlash ? flashbang : grenade, Team.Enemy, HandPosition(), throwTarget, gameObject, faction);
                Dustline.Audio.Sfx.GrenadeThrow(transform.position);
                return false;
            }

            if (windingUp || burstLeft > 0 || reloading || Time.time < nextGrenadeTime || distance > grenade.ThrowRange || distance < grenade.Radius)
                return false;

            Vector2 scatter = Random.insideUnitCircle * 0.8f;
            throwTarget = target.transform.position + new Vector3(scatter.x, 0f, scatter.y);
            throwTarget.y = target.transform.position.y;
            // a house in the way: come closer first
            if (!Grenade.FliesFree(HandPosition(), throwTarget, out _))
            {
                nextGrenadeTime = Time.time + 1f;
                return false;
            }

            // now and then the flashbang instead: same arc, same shout, no damage worth the name
            throwsFlash = flashbang != null && targetIsPlayer && Time.time >= nextFlashbang && Random.value < EnemyGrenades.FlashChance;
            if (throwsFlash)
                nextFlashbang = Time.time + EnemyGrenades.FlashPause;
            throwing = true;
            throwEnd = Time.time + ThrowWindup;
            if (flash != null)
                flash.Flash(new Color(1f, 0.45f, 0.15f), ThrowWindup);
            Barks.Say(this, BarkKind.Grenade);
            ShowArc(HandPosition(), throwTarget);
            return true;
        }

        Vector3 HandPosition() => transform.position + Vector3.up * 1.2f;

        // The flight of the coming grenade as a dashed orange arc (same curve as Grenade.Update).
        void ShowArc(Vector3 from, Vector3 to)
        {
            const int Points = 14;
            if (throwArc == null)
            {
                var go = new GameObject("Grenade Arc");
                go.transform.SetParent(transform, false);
                throwArc = go.AddComponent<LineRenderer>();
                throwArc.useWorldSpace = true;
                throwArc.positionCount = Points;
                throwArc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                throwArc.receiveShadows = false;
                throwArc.numCapVertices = 2;
                throwArc.sharedMaterial = EnemyAccents.MaterialFor(new Color(1f, 0.45f, 0.15f));
            }

            float pulse = 0.06f + 0.025f * Mathf.Sin(Time.time * 18f);
            throwArc.widthMultiplier = pulse;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                Vector3 p = Vector3.Lerp(from, to, t);
                p.y += 4f * 1.6f * t * (1f - t);
                throwArc.SetPosition(i, p);
            }
            throwArc.enabled = true;
        }

        void StopArc()
        {
            if (throwArc != null && throwArc.enabled)
                throwArc.enabled = false;
        }

        void StartReload(WeaponDefinition weapon)
        {
            reloading = true;
            float seconds = weapon.ReloadSeconds / Mathf.Max(0.1f, WeaponPace * RaidThreat.Current.Pace);
            reloadEnd = Time.time + seconds;
            if (IsOnScreen(Camera.main, transform.position))
            {
                Barks.Say(this, BarkKind.Reloading);
                Dustline.Audio.Sfx.Reload(weapon, seconds, transform);
            }
        }

        // how fast a boss goes sideways while he shoots, and what is left of his pace while he takes aim
        const float BossDrift = 0.8f, BossWindupPace = 0.6f;

        Vector3 ChooseMovement(Vector3 toward, Vector3 walk, float distance)
        {
            float speed = definition.MoveSpeed;
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            float nearest = definition.PreferredMinDistance, farthest = definition.PreferredMaxDistance;
            bool placed = false;
            if (targetIsPlayer && EnemyRing.Find(this, out EnemyRing.Slot slot))
            {
                // its turn to put the player under pressure
                if (slot.Push && definition.Role != EnemyRole.Marksman)
                {
                    nearest *= 0.55f;
                    farthest = Mathf.Max(nearest + 1f, farthest * 0.6f);
                }
                // round the player to the own side, shooting all the way
                float now = Mathf.Atan2(-toward.x, -toward.z) * Mathf.Rad2Deg;
                float turn = Mathf.DeltaAngle(now, slot.Angle);
                if (Weight < 2 && Mathf.Abs(turn) > 14f && Time.time >= nextStrafeFlip)
                {
                    // the side vector points against the growing angle
                    strafeSign = turn > 0f ? -1f : 1f;
                    placed = true;
                }
            }

            if (distance > farthest)
            {
                walk = Unjam(walk);
                speed *= Hurry(distance);
                // the stormer comes in zigzag, harder to hit on the way
                if (definition.Role == EnemyRole.Stormer)
                    return (walk + side * (Mathf.Sin(Time.time * 4.5f + zigzagPhase) * 0.8f)).normalized * speed;
                return walk * speed;
            }
            Vector3 here = transform.position;
            float feet = Storeys.Feet(transform);
            if (distance < nearest)
            {
                // back, but not into a wall and not out of the picture; with the back to the wall it stands and shoots
                Vector3 back = navigator.HasPath ? EnemySteps.Free(here, feet, -toward) : -toward;
                if (!targetIsPlayer || IsOnScreen(Camera.main, here + back * 1.5f, 0.05f))
                    return back * speed;
            }

            // a wall or a machine on this side: the other way
            if (navigator.HasPath && !EnemySteps.IsFree(here, feet, side * strafeSign))
            {
                strafeSign = -strafeSign;
                nextStrafeFlip = Time.time + Random.Range(1.5f, 3f);
                placed = false;
                if (!EnemySteps.IsFree(here, feet, side * strafeSign))
                    return Vector3.zero;
            }
            if (placed)
                return side * (strafeSign * speed * 0.8f);

            // a flanker keeps circling one way, so the squad ends up on two sides of the player
            if (flanking)
                return side * (strafeSign * speed * 0.85f);

            // In the preferred band: drift sideways so the enemy is not a static target.
            if (Time.time >= nextStrafeFlip)
            {
                strafeSign = Random.value < 0.5f ? -1f : 1f;
                nextStrafeFlip = Time.time + Random.Range(1.5f, 3f);
            }

            // the harder the map, the less anybody stands about
            return side * (strafeSign * speed * (Weight == 2 ? BossDrift : 0.4f * (2f * RaidThreat.Current.Pace - 1f)));
        }

        // How many other enemies within 15 m are fighting right now.
        int MatesFighting()
        {
            int count = 0;
            foreach (RangedEnemy other in active)
                if (other != this && other.engaged && !other.health.IsDead && SameStorey(other) && (other.transform.position - transform.position).sqrMagnitude < 225f)
                    count++;
            return count;
        }

        // The bomber runs straight at the player and lights its vest next to it, then staggers on slowly until it goes off.
        Vector3 UpdateBomber(Vector3 offset, float distance, bool seen)
        {
            Vector3 walk = navigator.Direction(transform.position, target.transform.position, Time.time);
            if (walk == Vector3.zero)
                walk = distance > 0.01f ? offset / distance : transform.forward;
            walk = Unjam(walk);
            FaceTowards(walk);

            if (!vest.IsLit && seen && distance <= FuseDistance && NoWallBefore())
                vest.LightFuse();

            return walk * definition.MoveSpeed * (vest.IsLit ? 0.3f : 1f);
        }

        // The player's velocity (its CharacterController), zero for anything else.
        Vector3 TargetVelocity()
        {
            if (target == null)
                return Vector3.zero;
            if (bodyOf != target)
            {
                bodyOf = target;
                targetBody = target.GetComponent<CharacterController>();
            }
            return targetBody != null ? targetBody.velocity : Vector3.zero;
        }

        float Lead() => EnemyAim.RollLead(Mathf.Min(1f, definition.AimLead + (definition.AimLead > 0f ? tierStats.LeadBonus + RaidThreat.Current.Lead : 0f)),
            definition.AimNoise * tierStats.Noise, EnemyAim.Gaussian);

        // Where the next bullet goes, from origin: the locked direction, else the lead point of the moving player.
        Vector3 AimDirection(Vector3 origin, WeaponDefinition weapon, float extraSeconds = 0f)
        {
            if (aimLocked)
                return lockedDirection;
            if (veiled && !Hunts)
            {
                Vector3 blind = knownAt - origin;
                blind.y = 0f;
                return blind.sqrMagnitude > 0.0001f ? blind.normalized : Vector3.zero;
            }
            Vector3 point = EnemyAim.LeadPoint(origin, target.transform.position, TargetVelocity(), weapon.ProjectileSpeed, Lead(), extraSeconds);
            Vector3 to = point - origin;
            to.y = 0f;
            return to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.zero;
        }

        // During the windup: locks the aim for the last moments (marksman) and shows the aim line at the end (or the
        // whole windup for a marksman). The line is the readable warning on a phone screen.
        void UpdateAim(WeaponDefinition weapon)
        {
            if (target == null)
                return;

            float left = windupEnd - Time.time;
            Vector3 origin = MuzzleOrigin();
            if (!aimLocked && definition.AimLockSeconds > 0f && left <= definition.AimLockSeconds)
            {
                lockedDirection = AimDirection(origin, weapon, Mathf.Max(0f, left));
                aimLocked = lockedDirection != Vector3.zero;
            }

            bool marksman = definition.Role == EnemyRole.Marksman;
            if (!definition.AimLine || (!marksman && left > 0.3f))
            {
                StopAim();
                return;
            }

            Vector3 direction = aimLocked ? lockedDirection : AimDirection(origin, weapon, Mathf.Max(0f, left));
            if (direction == Vector3.zero)
                return;
            ShowAimLine(origin, Leaned(direction), weapon.Range, aimLocked);
        }

        // Up or down a stair towards the target; unchanged on level ground.
        Vector3 Leaned(Vector3 direction)
        {
            if (!Storeys.Active || target == null)
                return direction;
            Vector3 from = transform.position, to = target.transform.position;
            from.y = Storeys.Feet(transform);
            to.y = Storeys.Feet(target.transform);
            return Storeys.Tilt(direction, from, to);
        }

        void ShowAimLine(Vector3 origin, Vector3 direction, float range, bool locked)
        {
            if (aimLine == null)
            {
                var go = new GameObject("Aim Line");
                go.transform.SetParent(transform, false);
                aimLine = go.AddComponent<LineRenderer>();
                aimLine.useWorldSpace = true;
                aimLine.positionCount = 2;
                aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                aimLine.receiveShadows = false;
                aimLine.numCapVertices = 2;
            }

            bool marksman = definition.Role == EnemyRole.Marksman;
            Color color = locked ? new Color(1f, 0.95f, 0.9f) : new Color(1f, 0.15f, 0.1f);
            aimLine.sharedMaterial = EnemyAccents.MaterialFor(color);
            aimLine.widthMultiplier = (marksman ? 0.06f : 0.035f) * (locked ? 1.5f : 1f);
            Vector3 start = origin;
            start.y = Mathf.Max(0.15f, origin.y - 0.2f);
            aimLine.SetPosition(0, start);
            aimLine.SetPosition(1, start + direction * range);
            aimLine.enabled = true;
        }

        void StopAim()
        {
            if (aimLine != null && aimLine.enabled)
                aimLine.enabled = false;
        }

        Vector3 MuzzleOrigin()
        {
            Transform muzzle = MuzzleTransform;
            if (muzzle != null)
                return muzzle.position;
            Vector3 flat = target != null ? (target.transform.position - transform.position) : transform.forward;
            flat.y = 0f;
            return transform.position + Vector3.up * muzzleHeight + flat.normalized * muzzleForward;
        }

        // Nothing solid between this enemy and its target. Only a map without a NavMesh has no walls to ask for.
        // Smoke and a flash in the eyes count as well.
        bool NoWallBefore() => !Veil() && (!navigator.OnMesh(transform.position, Time.time) || HasClearShot());

        // True if nothing solid stands between this enemy and the player. Looked up five times a second, only when a
        // NavMesh exists (NoWallBefore).
        bool HasClearShot()
        {
            if (Time.time < nextLineCheck)
                return lineOpen;

            nextLineCheck = Time.time + 0.2f;
            Vector3 delta = target.transform.position - transform.position;
            float length = delta.magnitude;
            lineOpen = shotOpen = true;
            if (length < 0.01f)
                return true;

            int count = Physics.RaycastNonAlloc(transform.position, delta / length, lineHits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // bodies of the player and other enemies do not block, walls, houses and cover do
                if (lineHits[i].collider.GetComponentInParent<Health>() == null)
                {
                    lineOpen = false;
                    break;
                }
            }

            // a boss has his own ways round a crate (BossBase)
            float scale = transform.lossyScale.y;
            if (lineOpen && engaged && Weight < 2 && scale > 1f)
                shotOpen = Open(EnemyAim.ShotFrom(transform.position, scale), target.transform.position);
            return lineOpen;
        }

        void Move(Vector3 horizontal)
        {
            if (knock == null || !knock.IsStaggered)
                horizontal += MakeRoom();
            horizontal *= MovePace * Dustline.Raid.PivotSprinkler.SpeedAt(transform.position) * Dustline.Raid.ForestBodies.SpeedOf(transform);
            verticalVelocity = controller.isGrounded ? Storeys.GroundPull(horizontal) : verticalVelocity + Physics.gravity.y * Time.deltaTime;
            controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        void FaceTowards(Vector3 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;
            Quaternion wanted = Quaternion.LookRotation(direction, Vector3.up);
            // a tank in the middle of a burst swings round only half as fast: the moment to get to its back
            float turn = definition.TurnSpeed * (definition.Role == EnemyRole.Tank && burstLeft > 0 ? 0.5f : 1f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, turn * Time.deltaTime);
        }

        void Fire(WeaponDefinition weapon)
        {
            // not the rest of a burst either, once the fog has closed
            if (target == null || target.IsDead || Hazed())
                return;

            Transform muzzle = MuzzleTransform;
            Vector3 flat = (Known - transform.position).normalized;
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * muzzleHeight + flat * muzzleForward;
            origin = Projectile.ClearMuzzle(transform.position, origin);

            // from the gun towards the player, so a gun held to the side still points at the target
            Vector3 toTarget = Known - origin;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f)
                return;

            // where the player will be when the bullet gets there (EnemyAim), or the locked marksman line
            Vector3 aimed = AimDirection(origin, weapon);
            if (aimed == Vector3.zero)
                aimed = toTarget.normalized;
            aimed = Leaned(aimed);
            float spreadDegrees = weapon.SpreadDegrees * tierStats.Spread + (veiled ? BlindFireSpread : 0f);
            Shoot(weapon, origin, aimed, spreadDegrees);
            NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
            LastShotAt = Time.time;
            Shot?.Invoke(this, weapon, origin, aimed, spreadDegrees);
            OnFired?.Invoke(target);
        }

        // Also for a shot it fired on the device of the host.
        public void Shoot(WeaponDefinition weapon, Vector3 origin, Vector3 aimed, float spreadDegrees)
        {
            Vector3 direction = aimed;
            // a shotgun fires several pellets at once, each with its own spread
            for (int i = 0; i < weapon.Pellets; i++)
            {
                float spread = Random.Range(-spreadDegrees, spreadDegrees) * 0.5f;
                direction = Quaternion.AngleAxis(spread, Vector3.up) * aimed;
                Projectile.Spawn(weapon, Team.Enemy, origin, direction, gameObject, tierStats.Damage, faction);
            }

            CombatFx.Muzzle(origin, weapon.Pellets > 1 ? aimed : direction, Team.Enemy, weapon);
        }

        // Co-op: what it does over there. near: the player of this device is around, so the music hears of the fight.
        public void Told(bool isEngaged, bool near)
        {
            engaged = isEngaged;
            if (isEngaged && near)
                FightsPlayer();
        }

        // The player when he is in sight or hurt this enemy lately; else the nearest enemy of the other faction in range and
        // in line of sight; else the player (as before: the squad mind decides whether it is seen).
        Health FindTarget()
        {
            Health player = Time.time < playerAggroUntil && shotBy != null && !shotBy.IsDead ? shotBy : FindPlayer();
            targetIsPlayer = true;
            if (faction == Faction.None)
                return player;

            float range = EffectiveDetectionRange();
            if (player != null)
            {
                Vector3 d = player.transform.position - transform.position;
                d.y = 0f;
                float seen = Mathf.Min(range, CoverTo(player), Haze);
                if (SameStorey(player) && (Time.time < playerAggroUntil || (d.sqrMagnitude <= seen * seen && IsOnScreenOf(player, transform.position))))
                    return player;
            }

            Health rival = NearestRival(range * RivalSight);
            if (rival == null)
                rival = Dustline.Raid.WolfPack.Threat(transform.position, range * RivalSight);
            if (rival != null)
            {
                targetIsPlayer = false;
                return rival;
            }

            return player;
        }

        Health NearestRival(float range)
        {
            RangedEnemy best = null;
            float bestSqr = range * range;
            Vector3 here = transform.position;
            for (int i = 0; i < active.Count; i++)
            {
                RangedEnemy other = active[i];
                if (other == this || !Factions.Hostile(faction, other.faction) || other.health.IsDead || !SameStorey(other))
                    continue;
                Vector3 d = other.transform.position - here;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr < bestSqr)
                {
                    float cover = CoverTo(other.health);
                    if (sqr > cover * cover)
                        continue;
                    bestSqr = sqr;
                    best = other;
                }
            }

            if (best == null)
                return null;
            // the one we fight already stays the target without a new look
            if (target == best.health)
                return best.health;
            return InLineOfSight(best.transform.position) ? best.health : null;
        }

        bool InLineOfSight(Vector3 to)
        {
            Vector3 from = transform.position + Vector3.up * 1f;
            if (SmokeCloud.Blocks(transform.position, to))
                return false;
            to += Vector3.up * 1f;
            return Open(from, to);
        }

        // Nothing solid between two points; bodies do not count.
        static bool Open(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f)
                return true;
            int count = Physics.RaycastNonAlloc(from, delta / length, lineHits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (lineHits[i].collider.GetComponentInParent<Health>() == null)
                    return false;
            return true;
        }

        Health FindPlayer() => Raid.RaidPlayers.NearestBody(transform.position);

        void OnDamaged(Health source, DamageInfo info)
        {
            Asleep = false;
            engaged = true;
            wasHit = true;

            // whoever shot gets the attention: the player at once, a rival when nothing else is going on
            if (KillCredit.IsPlayerKill(info))
            {
                playerAggroUntil = Time.time + PlayerAggroSeconds;
                shotBy = KillCredit.Killer(info);
                Health player = shotBy != null && !shotBy.IsDead ? shotBy : FindPlayer();
                if (player != null)
                {
                    target = player;
                    targetIsPlayer = true;
                    // that is where the shot came from
                    knownAt = player.transform.position;
                }
            }
            else if (info.SourceFaction != Faction.None && info.Source != null && (target == null || !targetIsPlayer || Time.time >= playerAggroUntil)
                     && info.Source.TryGetComponent(out Health shooter) && !shooter.IsDead)
            {
                target = shooter;
                targetIsPlayer = false;
            }

            if (Random.value < 0.35f)
                Barks.Say(this, BarkKind.Hurt);
        }

        void OnDied(Health source)
        {
            StopAim();
            StopArc();
            windingUp = false;
            throwing = false;
            burstLeft = 0;
            controller.enabled = false;
            enabled = false;
            // his music ends with him; another boss who is still fighting brings it back in the same moment
            if (definition != null && definition.Rank == EnemyRank.Boss)
                BossFightOver();

            BodyWatch.Fell(this);
            // the body stays and can be searched like a container
            if (definition != null && definition.Corpse != null)
            {
                var body = gameObject.AddComponent<LootContainer>();
                body.SetupCorpse(definition.Corpse);
                body.AtHome = AtHome;
                // veterans and champions carry something better (existing tier tables, EnemyContent)
                EnemyContent content = tier != EnemyTier.Standard ? EnemyContent.Load() : null;
                if (content != null && content.LootFor(tier) != null)
                    body.SetBonus(content.LootFor(tier), tierStats.BonusMin, tierStats.BonusMax);
                return;
            }

            Destroy(gameObject, deathDelay);
        }
    }
}
