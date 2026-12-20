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

        // walks around walls when the scene has a NavMesh, points straight at the player otherwise
        readonly EnemyNavigator navigator = new EnemyNavigator();
        float nextLineCheck;
        bool lineOpen = true;
        static readonly RaycastHit[] lineHits = new RaycastHit[8];

        // Set by Tag-Nacht part 2 (DayNightCycle): how far enemies see, as a factor on the detection range.
        public static System.Func<float> DetectionScale = () => 1f;

        // Fires for enemies created while the raid runs (reinforcements), once they are fully set up.
        // Enemies placed in the scene are not announced.
        public static event System.Action<RangedEnemy> Spawned;

        public static void AnnounceSpawned(RangedEnemy enemy) => Spawned?.Invoke(enemy);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            DetectionScale = () => 1f;
            Spawned = null;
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

        Transform MuzzleTransform => avatar != null && avatar.Visual != null ? avatar.Visual.Muzzle : null;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            flash = GetComponent<HitFlash>();
            avatar = GetComponent<EnemyAvatar>();

            if (definition != null)
                health.Configure(Team.Enemy, definition.MaxHealth);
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
                        if (!UpdateThrowing(distance))
                            UpdateShooting(toward, distance);

                        // Stand still while winding up, so the shot is readable.
                        if (!windingUp && !throwing)
                            desired = ChooseMovement(toward, walk, distance);
                    }
                    else
                    {
                        // out of the picture or behind a wall: no shots from nowhere, come closer first
                        windingUp = false;
                        throwing = false;
                        burstLeft = 0;
                        desired = walk * definition.MoveSpeed;
                    }
                }
            }
            else
            {
                windingUp = false;
                throwing = false;
                burstLeft = 0;
            }

            if (mind != null && !engaged)
            {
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
                    nextShotTime = Time.time + weapon.FireInterval;
                return;
            }

            if (windingUp)
            {
                if (Time.time < windupEnd)
                    return;

                windingUp = false;
                burstLeft = weapon.BurstCount;
                nextBurstShot = Time.time;
                return;
            }

            if (distance <= weapon.Range && Time.time >= nextShotTime)
            {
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

            if (distance > definition.PreferredMaxDistance)
                return walk * speed;
            if (distance < definition.PreferredMinDistance)
                return -toward * speed;

            // In the preferred band: drift sideways so the enemy is not a static target.
            if (Time.time >= nextStrafeFlip)
            {
                strafeSign = Random.value < 0.5f ? -1f : 1f;
                nextStrafeFlip = Time.time + Random.Range(1.5f, 3f);
            }

            return Vector3.Cross(Vector3.up, toward) * (strafeSign * speed * 0.4f);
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
            Quaternion wanted = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, definition.TurnSpeed * Time.deltaTime);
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

            Vector3 aimed = toTarget.normalized;
            Vector3 direction = aimed;
            // a shotgun fires several pellets at once, each with its own spread
            for (int i = 0; i < weapon.Pellets; i++)
            {
                float spread = Random.Range(-weapon.SpreadDegrees, weapon.SpreadDegrees) * 0.5f;
                direction = Quaternion.AngleAxis(spread, Vector3.up) * aimed;
                Projectile.Spawn(weapon, Team.Enemy, origin, direction, gameObject);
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
            windingUp = false;
            throwing = false;
            burstLeft = 0;
            controller.enabled = false;
            enabled = false;

            // the body stays and can be searched like a container
            if (definition != null && definition.Corpse != null)
            {
                gameObject.AddComponent<LootContainer>().SetupCorpse(definition.Corpse);
                return;
            }

            Destroy(gameObject, deathDelay);
        }
    }
}
