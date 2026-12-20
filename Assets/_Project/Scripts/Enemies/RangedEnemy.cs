using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Enemies
{
    // Ranged enemy (GDD type 1): keeps its distance and shoots. The shot is telegraphed by a short windup, so the
    // dodge can be timed. Idle until the player comes close or the enemy gets hurt, then it stays engaged.
    // With a NavMesh in the scene it walks around walls and waits for a clear line before it shoots.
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
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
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

            if (target != null && !target.IsDead)
            {
                Vector3 offset = target.transform.position - transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;

                // only what the player can see may notice, shoot or throw
                bool seen = IsOnScreen(Camera.main, transform.position);
                if (!engaged && seen && distance <= definition.DetectionRange)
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

            Move(desired);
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

            Vector3 direction = toTarget.normalized;
            float spread = Random.Range(-weapon.SpreadDegrees, weapon.SpreadDegrees) * 0.5f;
            direction = Quaternion.AngleAxis(spread, Vector3.up) * direction;

            Projectile.Spawn(weapon, Team.Enemy, origin, direction, gameObject);
            CombatFx.Muzzle(origin, direction, Team.Enemy, weapon);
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

        void OnDamaged(Health source, DamageInfo info) => engaged = true;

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
