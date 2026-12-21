using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Enemies
{
    // Ranged enemy (GDD type 1): keeps its distance and shoots. The shot is telegraphed by a short windup, so the
    // dodge can be timed. With a NavMesh in the scene it walks around walls and waits for a clear line before it shoots.
    // On its own (Valeria) it stands idle until the player comes close or it gets hurt, then it stays engaged.
    // In a squad (SquadBrain) an EnemyMind decides instead: guard, camp or patrol, go where the squad heard something,
    // fight, search where the player was last seen, and go back.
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
        const float FuseDistance = 2.2f;

        bool started;
        float zigzagPhase;
        EnemyTiers.Stats tierStats = EnemyTiers.For(EnemyTier.Standard);

        // walks around walls when the scene has a NavMesh, points straight at the player otherwise
        readonly EnemyNavigator navigator = new EnemyNavigator();
        float nextLineCheck;
        bool lineOpen = true;
        static readonly RaycastHit[] lineHits = new RaycastHit[8];

        // Set by Tag-Nacht part 2 (DayNightCycle): how far enemies see, as a factor on the detection range.
        public static System.Func<float> DetectionScale = () => 1f;
        // Set by NightRaid: a factor on the health of every enemy, read when its health is set (Awake, SetTier).
        public static System.Func<float> HealthScale = () => 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            DetectionScale = () => 1f;
            HealthScale = () => 1f;
            active.Clear();
        }

        // The distance at which this enemy notices the player, used for every "do I see the player" decision.
        public float EffectiveDetectionRange() => definition != null ? definition.DetectionRange * Mathf.Max(0f, DetectionScale()) : 0f;

        EnemyMind mind;
        bool wasHit;
        float lookYaw;
        float nextLookTurn;
        // how long this enemy has wanted to walk without getting anywhere (squad mates or a car in the way)
        float stuckFor;

        // every enemy in the raid, to keep some room between squad mates
        static readonly System.Collections.Generic.List<RangedEnemy> active = new System.Collections.Generic.List<RangedEnemy>();
        const float Personal = 1.2f;
        const float StuckSeconds = 2f;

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

        Transform MuzzleTransform => avatar != null && avatar.Visual != null ? avatar.Visual.Muzzle : null;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            flash = GetComponent<HitFlash>();
            avatar = GetComponent<EnemyAvatar>();
            vest = GetComponent<ExplosiveVest>();
            zigzagPhase = Random.Range(0f, 6.3f);
            tierStats = EnemyTiers.For(tier);

            if (definition != null)
                health.Configure(Team.Enemy, definition.MaxHealth * tierStats.Health * Mathf.Max(0.1f, HealthScale()));
            health.DamageTakenMultiplier = tierStats.DamageTaken;
            if (tier != EnemyTier.Standard)
                transform.localScale *= tierStats.Scale;
        }

        void Start()
        {
            started = true;
            ShowTier();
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
                health.Configure(Team.Enemy, definition.MaxHealth * tierStats.Health * Mathf.Max(0.1f, HealthScale()));
            health.DamageTakenMultiplier = tierStats.DamageTaken;
            transform.localScale *= tierStats.Scale / oldScale;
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
            if (health.IsDead || definition == null)
                return;

            if (Time.time >= nextTargetSearch)
            {
                target = FindPlayer();
                nextTargetSearch = Time.time + 0.25f;
            }

            Vector3 desired = Vector3.zero;

            if (mind != null)
                Think();

            if (target != null && !target.IsDead)
            {
                Vector3 offset = target.transform.position - transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;

                // only what the player can see may notice, shoot or throw
                bool seen = IsOnScreen(Camera.main, transform.position);
                if (mind == null && !engaged && seen && distance <= EffectiveDetectionRange())
                    engaged = true;

                // the first grenade comes a little after the fight starts
                if (engaged && float.IsPositiveInfinity(nextGrenadeTime))
                    nextGrenadeTime = Time.time + definition.GrenadeCooldown * 0.6f;

                if (engaged && Time.time >= nextFlankThink)
                {
                    flanking = definition.FlankChance > 0f && Random.value < definition.FlankChance && MatesFighting() > 0;
                    if (flanking)
                        strafeSign = Random.value < 0.5f ? -1f : 1f;
                    nextFlankThink = Time.time + Random.Range(4f, 6f);
                }

                if (engaged && vest != null)
                {
                    desired = UpdateBomber(offset, distance, seen);
                    Move(desired);
                    return;
                }

                if (engaged && distance > 0.01f)
                {
                    Vector3 toward = offset / distance;
                    // around walls when there is a NavMesh, straight at the player when not
                    Vector3 walk = navigator.Direction(transform.position, target.transform.position, Time.time);
                    if (walk == Vector3.zero)
                        walk = toward;
                    // with a NavMesh: no shots into stone, walk until there is a line to the player
                    bool openShot = !navigator.HasPath || HasClearShot();
                    FaceTowards(openShot ? toward : walk);
                    if (seen && openShot)
                    {
                        coveredSince = float.PositiveInfinity;
                        if (definition.GrenadeOnlyAtCover || !UpdateThrowing(distance))
                            UpdateShooting(toward, distance);

                        // Stand still while winding up, so the shot is readable.
                        if (!windingUp && !throwing)
                            desired = ChooseMovement(toward, walk, distance);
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
                            desired = walk * definition.MoveSpeed;
                        }
                    }
                }
            }
            else
            {
                StopAim();
                windingUp = false;
                throwing = false;
                burstLeft = 0;
            }

            if (mind != null && !engaged)
            {
                StopAim();
                windingUp = false;
                throwing = false;
                burstLeft = 0;
                desired = FollowMind();
            }

            Move(desired);
        }

        // What the squad member noticed this frame goes to its mind; the mind's fight state is this enemy's engaged.
        void Think()
        {
            var sense = new MindSense { Time = Time.time, Position = transform.position, WasHit = wasHit, Blocked = stuckFor >= StuckSeconds };
            wasHit = false;
            if (sense.Blocked)
                stuckFor = 0f;
            if (target != null && !target.IsDead)
            {
                sense.PlayerPosition = target.transform.position;
                Vector3 offset = target.transform.position - transform.position;
                offset.y = 0f;
                sense.SeesPlayer = IsOnScreen(Camera.main, transform.position) && offset.magnitude <= EffectiveDetectionRange()
                                   && (!navigator.HasPath || HasClearShot());
            }

            mind.Tick(sense);
            engaged = mind.State == MindState.Engaged;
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

            walk = (walk + KeepRoom()).normalized;
            FaceTowards(walk);
            lookYaw = transform.eulerAngles.y;

            // wanted to walk last frame but hardly moved: count up, the mind takes a long block as "arrived"
            Vector3 moved = controller.velocity;
            moved.y = 0f;
            stuckFor = moved.sqrMagnitude < 0.04f ? stuckFor + Time.deltaTime : 0f;

            float pace = mind.State == MindState.Alerted ? 0.9f : mind.State == MindState.Search ? 0.65f : 0.45f;
            return walk * definition.MoveSpeed * pace;
        }

        // A push away from enemies standing closer than an arm's length, so a squad does not jam in a doorway.
        Vector3 KeepRoom()
        {
            Vector3 push = Vector3.zero;
            Vector3 here = transform.position;
            foreach (RangedEnemy other in active)
            {
                if (other == this || other.health.IsDead)
                    continue;
                Vector3 away = here - other.transform.position;
                away.y = 0f;
                float distance = away.magnitude;
                if (distance > 0.01f && distance < Personal)
                    push += away / distance * (Personal - distance);
            }

            return push * 1.5f;
        }

        // A guard turns its head now and then, a searcher looks around more often; by the fire nobody moves.
        void LookAround()
        {
            bool searching = mind.State == MindState.Search;
            if (mind.Routine == SquadRoutine.Camp && !searching)
                return;

            if (Time.time >= nextLookTurn)
            {
                lookYaw += Random.Range(-1f, 1f) * (searching ? 110f : 60f);
                nextLookTurn = Time.time + (searching ? Random.Range(1f, 2f) : Random.Range(3f, 6f));
            }

            Quaternion wanted = Quaternion.Euler(0f, lookYaw, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, definition.TurnSpeed * 0.35f * Time.deltaTime);
        }

        // True if the position is inside the picture of this camera, a little away from the edge. Without a camera: true.
        public static bool IsOnScreen(Camera camera, Vector3 position, float margin = 0.03f)
        {
            if (camera == null)
                return true;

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
                    nextShotTime = Time.time + weapon.FireInterval;
                    aimLocked = false;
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

            if (distance <= weapon.Range && Time.time >= nextShotTime)
            {
                aimLocked = false;
                windingUp = true;
                windupEnd = Time.time + definition.WindupSeconds;
                if (flash != null)
                    flash.Flash(telegraphColor, definition.WindupSeconds);
                CombatFx.Telegraph(MuzzleTransform, definition.WindupSeconds);
            }
        }

        // Winds up and throws a grenade at the player. True while busy with it.
        bool UpdateThrowing(float distance)
        {
            GrenadeDefinition grenade = definition.Grenade;
            if (grenade == null)
                return false;

            if (throwing)
            {
                if (Time.time < throwEnd)
                    return true;

                throwing = false;
                nextGrenadeTime = Time.time + definition.GrenadeCooldown;
                Vector2 scatter = Random.insideUnitCircle * 0.8f;
                Vector3 to = target.transform.position + new Vector3(scatter.x, 0f, scatter.y);
                Grenade.Throw(grenade, Team.Enemy, transform.position + Vector3.up * 1.2f, to, gameObject);
                CombatFx.PlaySound(FxSynth.Sound.Whoosh, transform.position, 0.8f);
                return false;
            }

            if (windingUp || burstLeft > 0 || Time.time < nextGrenadeTime || distance > grenade.ThrowRange || distance < grenade.Radius)
                return false;

            throwing = true;
            throwEnd = Time.time + 0.6f;
            if (flash != null)
                flash.Flash(new Color(1f, 0.45f, 0.15f), 0.6f);
            return true;
        }

        Vector3 ChooseMovement(Vector3 toward, Vector3 walk, float distance)
        {
            float speed = definition.MoveSpeed;
            Vector3 side = Vector3.Cross(Vector3.up, toward);

            if (distance > definition.PreferredMaxDistance)
            {
                // the stormer comes in zigzag, harder to hit on the way
                if (definition.Role == EnemyRole.Stormer)
                    return (walk + side * (Mathf.Sin(Time.time * 4.5f + zigzagPhase) * 0.8f)).normalized * speed;
                return walk * speed;
            }
            if (distance < definition.PreferredMinDistance)
                return -toward * speed;

            // a flanker keeps circling one way, so the squad ends up on two sides of the player
            if (flanking)
                return (side * strafeSign + KeepRoom()).normalized * (speed * 0.85f);

            // In the preferred band: drift sideways so the enemy is not a static target.
            if (Time.time >= nextStrafeFlip)
            {
                strafeSign = Random.value < 0.5f ? -1f : 1f;
                nextStrafeFlip = Time.time + Random.Range(1.5f, 3f);
            }

            return side * (strafeSign * speed * 0.4f);
        }

        // How many other enemies within 15 m are fighting right now.
        int MatesFighting()
        {
            int count = 0;
            foreach (RangedEnemy other in active)
                if (other != this && other.engaged && !other.health.IsDead && (other.transform.position - transform.position).sqrMagnitude < 225f)
                    count++;
            return count;
        }

        // The bomber runs straight at the player and lights its vest next to it, then staggers on slowly until it goes off.
        Vector3 UpdateBomber(Vector3 offset, float distance, bool seen)
        {
            Vector3 walk = navigator.Direction(transform.position, target.transform.position, Time.time);
            if (walk == Vector3.zero)
                walk = distance > 0.01f ? offset / distance : transform.forward;
            FaceTowards(walk);

            if (!vest.IsLit && seen && distance <= FuseDistance)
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

        float Lead() => EnemyAim.RollLead(Mathf.Min(1f, definition.AimLead + (definition.AimLead > 0f ? tierStats.LeadBonus : 0f)),
            definition.AimNoise * tierStats.Noise, EnemyAim.Gaussian);

        // Where the next bullet goes, from origin: the locked direction, else the lead point of the moving player.
        Vector3 AimDirection(Vector3 origin, WeaponDefinition weapon, float extraSeconds = 0f)
        {
            if (aimLocked)
                return lockedDirection;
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
            ShowAimLine(origin, direction, weapon.Range, aimLocked);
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

        // True if nothing solid stands between this enemy and the player. Looked up five times a second, only when a
        // NavMesh exists (so never in Valeria).
        bool HasClearShot()
        {
            if (Time.time < nextLineCheck)
                return lineOpen;

            nextLineCheck = Time.time + 0.2f;
            Vector3 delta = target.transform.position - transform.position;
            float length = delta.magnitude;
            lineOpen = true;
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

            return lineOpen;
        }

        void Move(Vector3 horizontal)
        {
            verticalVelocity = controller.isGrounded ? -1f : verticalVelocity + Physics.gravity.y * Time.deltaTime;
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
            if (target == null || target.IsDead)
                return;

            Transform muzzle = MuzzleTransform;
            Vector3 flat = (target.transform.position - transform.position).normalized;
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * muzzleHeight + flat * muzzleForward;

            // from the gun towards the player, so a gun held to the side still points at the target
            Vector3 toTarget = target.transform.position - origin;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f)
                return;

            // where the player will be when the bullet gets there (EnemyAim), or the locked marksman line
            Vector3 aimed = AimDirection(origin, weapon);
            if (aimed == Vector3.zero)
                aimed = toTarget.normalized;
            Vector3 direction = aimed;
            float spreadDegrees = weapon.SpreadDegrees * tierStats.Spread;
            // a shotgun fires several pellets at once, each with its own spread
            for (int i = 0; i < weapon.Pellets; i++)
            {
                float spread = Random.Range(-spreadDegrees, spreadDegrees) * 0.5f;
                direction = Quaternion.AngleAxis(spread, Vector3.up) * aimed;
                Projectile.Spawn(weapon, Team.Enemy, origin, direction, gameObject, tierStats.Damage);
            }

            CombatFx.Muzzle(origin, weapon.Pellets > 1 ? aimed : direction, Team.Enemy, weapon);
            NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
        }

        Health FindPlayer()
        {
            Health best = null;
            float bestSqr = float.MaxValue;
            var all = Health.Active;

            for (int i = 0; i < all.Count; i++)
            {
                Health candidate = all[i];
                if (candidate.Team != Team.Player || candidate.IsDead)
                    continue;

                float sqr = (candidate.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }

            return best;
        }

        void OnDamaged(Health source, DamageInfo info)
        {
            engaged = true;
            wasHit = true;
        }

        void OnDied(Health source)
        {
            StopAim();
            windingUp = false;
            throwing = false;
            burstLeft = 0;
            controller.enabled = false;
            enabled = false;

            // the body stays and can be searched like a container
            if (definition != null && definition.Corpse != null)
            {
                var body = gameObject.AddComponent<LootContainer>();
                body.SetupCorpse(definition.Corpse);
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
