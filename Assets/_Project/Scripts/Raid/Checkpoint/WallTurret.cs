using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // An automatic gun on the wall. Sleeps with its barrel down until the alarm rings. Then it looks for the player in its
    // half circle; a red line shows for 0.8 s where it will shoot, and it stops following him before it does (TurretCycle).
    // Can be shot to pieces, for the rest of the raid. Enemies are none of its business.
    public sealed class WallTurret : MonoBehaviour, IBorderTarget
    {
        const float MaxHealth = 190f, Damage = 7f, Spread = 3f, BulletSpeed = 30f, TurnSpeed = 150f;
        const float BarrelHeight = 1.24f, BarrelLength = 1.5f, SleepPitch = 32f, LookEvery = 0.12f;
        const float MarkRadius = 0.95f;

        float yaw;
        Health health;
        WeaponDefinition gun;
        Transform visual;
        MountedGun model;
        BoxCollider body;
        LineRenderer line;
        WarnMark mark;
        readonly TurretCycle cycle = new TurretCycle();
        Vector3 aim, aimedAt;
        float pitch = SleepPitch, nextLook;
        bool sees, dead, wasAwake;

        public bool CanBeShot => !dead;
        public bool OnGround => false;
        public Vector3 Aim => transform.position + Vector3.up * 0.95f;
        public Transform Root => transform;

        public static WallTurret Create(Transform parent, Vector3 at, RoofThings things)
        {
            bool west = at.x < (CheckpointPlan.WallWest + CheckpointPlan.WallEast) * 0.5f;
            Transform root = QuarryModels.Empty("Wall Turret", parent, TurretRules.BehindTheParapet(at));
            var made = root.gameObject.AddComponent<WallTurret>();
            made.Build(west ? 270f : 90f, things);
            return made;
        }

        void Build(float facing, RoofThings things)
        {
            yaw = facing;
            aim = TurretRules.Facing(yaw);
            visual = QuarryModels.Empty("Visual", transform, transform.position);
            model = new MountedGun(CheckpointContent.Turret, visual, aim, new Vector3(0f, BarrelHeight, BarrelLength));
            model.Look(false);
            things.Add(visual);

            body = gameObject.AddComponent<BoxCollider>();
            body.center = Vector3.up * 0.8f;
            body.size = new Vector3(1.3f, 1.6f, 1.3f);
            QuarryModels.Block(transform, body.center, body.size);
            health = gameObject.AddComponent<Health>();
            health.Configure(Team.Enemy, MaxHealth);
            health.Armor = ArmorClass.Heavy;
            health.Died += OnDied;
            gameObject.AddComponent<EnemyHealthBar>().Height = 2.1f;
            gameObject.AddComponent<HitFlash>();

            line = AbilityFx.Line("Aim", transform, AbilityFx.Danger, 0.05f, 2);
            mark = WarnMark.Disc(AbilityFx.Danger);
        }

        Vector3 Barrel => model.Muzzle;

        // Where its shots really begin: outside, past the parapet.
        Vector3 Muzzle(Vector3 way) => TurretRules.PastTheEdge(transform.position + Vector3.up * (BarrelHeight + 0.1f), way);

        public void Tick(float dt, Health player, bool awake)
        {
            if (dead)
                return;
            if (awake != wasAwake)
            {
                wasAwake = awake;
                model.Look(awake);
                nextLook = 0f;
                if (awake && QuarryModels.Near(transform.position, 45f) > 0f)
                    BorderSounds.Play(BorderSounds.TurretWake, transform.position);
            }
            if (awake && Time.time >= nextLook)
            {
                nextLook = Time.time + LookEvery;
                sees = Sees(player);
            }
            TurretPhase before = cycle.Phase;
            bool shoots = cycle.Tick(dt, awake, awake && sees);
            if (cycle.Phase == TurretPhase.Aim && before != TurretPhase.Aim)
                BorderSounds.Play(BorderSounds.TurretAim, player.transform.position, 0.9f, 1.3f);
            if (awake && sees && cycle.Follows)
                aimedAt = player.transform.position;

            Point(dt, awake);
            bool shows = cycle.Phase == TurretPhase.Aim || cycle.Phase == TurretPhase.Fire;
            line.enabled = shows;
            if (!shows)
                mark.Hide();
            else
            {
                line.SetPosition(0, Barrel);
                line.SetPosition(1, aimedAt);
                // thin while it follows, thick once it is fixed
                line.widthMultiplier = cycle.Follows ? 0.05f : 0.12f;
                mark.ShowDisc(new Vector3(aimedAt.x, World.Storeys.GroundAt(aimedAt, 0f), aimedAt.z), MarkRadius, cycle.AimShare);
            }
            if (shoots)
                Shoot(player);
        }

        void Point(float dt, bool awake)
        {
            Vector3 wanted = awake && cycle.Phase != TurretPhase.Rest ? TurretRules.Clamp(yaw, aimedAt - transform.position, TurretRules.HalfArc) : TurretRules.Facing(yaw);
            bool watching = awake && (sees || cycle.Phase == TurretPhase.Aim || cycle.Phase == TurretPhase.Fire);
            if (!watching)
                // looks around
                wanted = awake ? TurretRules.Facing(yaw + Mathf.Sin(Time.time * 0.9f + yaw) * 45f) : TurretRules.Facing(yaw);
            aim = Vector3.RotateTowards(aim, wanted, TurnSpeed * Mathf.Deg2Rad * dt, 0f);
            float down = SleepPitch;
            if (watching)
            {
                Vector3 to = aimedAt - Barrel;
                down = Mathf.Atan2(-to.y, Mathf.Max(0.5f, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg;
            }
            else if (awake)
                down = 12f;
            pitch = Mathf.MoveTowards(pitch, down, 90f * dt);
            model.Aim(dt, aim, pitch);
        }

        bool Sees(Health player)
        {
            Vector3 at = player.transform.position;
            if (player.IsDead || !TurretRules.InArc(transform.position, yaw, at) || SmokeCloud.Blocks(transform.position, at) || SearchlightRules.UnderRoof(at))
                return false;
            Vector3 from = Muzzle(at - transform.position);
            return !Physics.Linecast(from, at, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<Health>() == player;
        }

        void Shoot(Health player)
        {
            if (gun == null)
            {
                WeaponDefinition bullet = BorderWeapons.WithBullet(player);
                if (bullet == null)
                    return;
                gun = BorderWeapons.Make(bullet, "Wall LMG", Damage, TurretCycle.ShotEvery, TurretRules.Range, BulletSpeed, Spread);
            }
            Vector3 from = Muzzle(aimedAt - transform.position), way = (aimedAt - from).normalized;
            way = Quaternion.AngleAxis(Random.Range(-0.5f, 0.5f) * Spread, Vector3.up) * way;
            Projectile.Spawn(gun, Team.Enemy, from, way, gameObject);
            CombatFx.Muzzle(Barrel, aim, Team.Enemy, gun);
            model.Kick(0.12f);
        }

        void OnDied(Health source)
        {
            dead = true;
            line.enabled = false;
            mark.Hide();
            model.Look(false);
            body.enabled = false;
            Vector3 at = transform.position + Vector3.up * 0.8f;
            CombatFx.BigExplosion(at, 2f, false);
            CombatFx.Shatter(at, DestructibleKind.Wood, CheckpointModels.Steel, 1.2f);
            // the barrel hangs, and it smokes
            model.Aim(1f, aim, 48f);
            ParticleSystem smoke = AbilityFx.Puffs("Smoke", transform, false, new Color(0.16f, 0.15f, 0.14f, 0.55f), 1.3f, 2.4f, 4f, 12);
            smoke.transform.position = at;
            ParticleSystem.VelocityOverLifetimeModule rise = smoke.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.y = 1.1f;
            smoke.Play();
        }

        void OnDestroy()
        {
            mark?.Destroy();
            if (gun != null)
                Destroy(gun);
        }
    }

    // The two models of guns on the wall: Anim_Yaw turns, Anim_Pitch in it tilts and jumps back with every shot. Unlike the
    // others they look to +z.
    public sealed class MountedGun
    {
        const float MostKick = 0.25f, ComesBack = 1.6f;

        readonly Transform turning, tilting, muzzle;
        readonly Vector3 rest;
        readonly Quaternion turningRest, tiltingRest;
        readonly Renderer[] eye = new Renderer[0];
        float kick;

        // the tip of the barrel, and where it points
        public Vector3 Muzzle => muzzle.position;

        // muzzleAt: where the tip is while it looks to +z.
        public MountedGun(string name, Transform parent, Vector3 aim, Vector3 muzzleAt)
        {
            Transform model = CheckpointModels.Make(name, parent, parent.position, 0f);
            turning = HazardParts.Find(model, "Anim_Yaw");
            tilting = HazardParts.Find(turning, "Anim_Pitch");
            muzzle = HazardParts.Find(tilting, "Muzzle");
            Transform lamp = HazardParts.Find(model, "Light_Eye");
            if (lamp != null)
                eye = lamp.GetComponentsInChildren<Renderer>(true);
            if (model == null)
            {
                HazardParts.Box(parent, "Foot", new Vector3(0f, 0.35f, 0f), new Vector3(0.8f, 0.7f, 0.8f), CheckpointModels.Steel);
                turning = QuarryModels.Empty("Anim_Yaw", parent, parent.position + Vector3.up * 0.7f);
                HazardParts.Box(turning, "Fork", new Vector3(0f, 0.18f, 0f), new Vector3(0.7f, 0.36f, 0.5f), CheckpointModels.Petrol);
                tilting = QuarryModels.Empty("Anim_Pitch", turning, parent.position + Vector3.up * 1.15f);
                HazardParts.Box(tilting, "Box", new Vector3(0f, 0f, -0.1f), new Vector3(0.42f, 0.36f, 0.9f), CheckpointModels.Steel);
                foreach (float x in new[] { -0.11f, 0.11f })
                    HazardParts.Box(tilting, "Barrel", new Vector3(x, 0.03f, 0.85f), new Vector3(0.11f, 0.11f, 1.2f), HazardParts.Dark);
            }
            if (muzzle == null)
                muzzle = QuarryModels.Empty("Muzzle", tilting != null ? tilting : turning != null ? turning : parent, parent.position + muzzleAt);
            if (turning != null)
                turningRest = turning.rotation;
            if (tilting != null)
            {
                rest = tilting.localPosition;
                tiltingRest = tilting.rotation;
            }
            Aim(0f, aim, 0f);
        }

        // aim: flat. down: how far the barrel looks down (degrees).
        public void Aim(float dt, Vector3 aim, float down)
        {
            kick = Mathf.MoveTowards(kick, 0f, ComesBack * dt);
            Quaternion yaw = Quaternion.LookRotation(aim), barrel = yaw * Quaternion.Euler(down, 0f, 0f);
            if (turning != null)
                turning.rotation = yaw * turningRest;
            if (tilting == null)
                return;
            tilting.localPosition = rest;
            tilting.rotation = barrel * tiltingRest;
            tilting.position -= barrel * Vector3.forward * kick;
        }

        public void Kick(float by) => kick = Mathf.Min(MostKick, kick + by);

        // The red eye of the turret.
        public void Look(bool awake) => QuarryModels.Switch(eye, awake);
    }
}
