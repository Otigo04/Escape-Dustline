using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Engineer's turret: folds out over a good second, then turns slowly after the player and fires while he is in
    // front of the barrel. A thin line shows where it points. Bullets break it, and it stops when its builder falls.
    public sealed class MiniTurret : MonoBehaviour
    {
        const float MaxHealth = 60f;
        public const float TurnSpeed = 90f;
        const float FireAngle = 7f;
        const int Salvo = 8;
        const float SalvoPause = 1.3f;
        const float LookEvery = 0.2f;

        RangedEnemy owner;
        WeaponDefinition weapon;
        Health health;
        CapsuleCollider body;
        Transform model, head;
        LineRenderer line;
        GroundMark mark;
        Faction side;
        float buildStart, buildSeconds, nextShot, nextLook, offAt = float.PositiveInfinity;
        int salvoLeft = Salvo;
        // where the barrel points; the legs stay
        Vector3 aim;
        bool sees;
        Health target;

        public bool IsReady { get; private set; }
        public bool IsGone => health == null || health.IsDead;

        // Starts to fold out at a point on the floor.
        public static MiniTurret Place(RangedEnemy builder, WeaponDefinition gun, GameObject turretModel, Vector3 ground, Vector3 facing, float seconds)
        {
            var go = new GameObject("Mini Turret");
            go.transform.SetPositionAndRotation(ground, Quaternion.LookRotation(facing));
            var turret = go.AddComponent<MiniTurret>();
            turret.Setup(builder, gun, turretModel, seconds);
            return turret;
        }

        void Setup(RangedEnemy builder, WeaponDefinition gun, GameObject turretModel, float seconds)
        {
            owner = builder;
            weapon = gun;
            aim = transform.forward;
            side = builder.Faction;
            buildStart = Time.time;
            buildSeconds = seconds;

            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            if (turretModel != null)
            {
                GameObject instance = Instantiate(turretModel, model);
                foreach (Collider c in instance.GetComponentsInChildren<Collider>())
                    Destroy(c);
                foreach (Transform t in instance.GetComponentsInChildren<Transform>())
                    if (t.name == "Anim_Head")
                        head = t;
            }
            else
            {
                EnemyAccents.Part(model, "Foot", PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.4f, 0.3f, 0.4f), new Color(0.25f, 0.27f, 0.3f));
                head = new GameObject("Anim_Head").transform;
                head.SetParent(model, false);
                head.localPosition = new Vector3(0f, 0.85f, 0f);
                EnemyAccents.Part(head, "Box", PrimitiveType.Cube, Vector3.zero, new Vector3(0.45f, 0.35f, 0.5f), new Color(0.79f, 0.6f, 0.18f));
                EnemyAccents.Part(head, "Barrel", PrimitiveType.Cube, new Vector3(0f, 0f, 0.45f), new Vector3(0.12f, 0.12f, 0.6f), new Color(0.2f, 0.22f, 0.24f));
            }

            if (head == null)
                head = model;
            body = gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.9f, 0f);
            body.height = 1.8f;
            body.radius = 0.38f;
            health = gameObject.AddComponent<Health>();
            health.Configure(Team.Enemy, MaxHealth);
            health.Armor = ArmorClass.Heavy;
            health.Faction = side;
            health.Died += OnDied;
            gameObject.AddComponent<EnemyHealthBar>();
            gameObject.AddComponent<HitFlash>();

            line = AbilityFx.Line("Aim", transform, AbilityFx.Danger, 0.035f, 2);
            mark = GroundMark.Disc(AbilityFx.Danger);
        }

        // Shuts down: the builder fell, or was stopped before it was ready.
        public void ShutDown(float seconds) => offAt = Mathf.Min(offAt, Time.time + seconds);

        void OnDestroy() => mark?.Destroy();

        void Update()
        {
            if (health.IsDead)
                return;
            float now = Time.time;
            if (now >= offAt)
            {
                health.TakeDamage(new DamageInfo(MaxHealth * 2f, Team.Player, transform.position, gameObject));
                return;
            }

            if (!IsReady)
            {
                float built = Mathf.Clamp01((now - buildStart) / buildSeconds);
                model.localScale = new Vector3(1f, Mathf.Lerp(0.1f, 1f, built), 1f);
                mark.ShowDisc(transform.position, 0.9f, built);
                IsReady = built >= 1f;
                if (!IsReady)
                    return;
                mark.Hide();
            }

            if (now >= nextLook)
            {
                nextLook = now + LookEvery;
                target = owner != null ? owner.Target : null;
                sees = target != null && !target.IsDead && !owner.HazedFrom(transform.position) && Sees(target.transform.position);
            }
            if (!sees || target == null)
            {
                line.enabled = false;
                return;
            }

            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            float off = Vector3.SignedAngle(aim, to, Vector3.up);
            float turn = Mathf.Clamp(off, -TurnSpeed * Time.deltaTime, TurnSpeed * Time.deltaTime);
            Quaternion step = Quaternion.AngleAxis(turn, Vector3.up);
            aim = step * aim;
            head.rotation = step * head.rotation;

            Vector3 muzzle = Muzzle;
            line.SetPosition(0, muzzle);
            line.SetPosition(1, muzzle + aim * weapon.Range);
            line.enabled = true;

            if (Mathf.Abs(off) > FireAngle || now < nextShot)
                return;
            Projectile.Spawn(weapon, Team.Enemy, Projectile.ClearMuzzle(transform.position, muzzle), aim, gameObject, 1f, side);
            CombatFx.Muzzle(muzzle, aim, Team.Enemy, weapon);
            nextShot = now + weapon.FireInterval;
            if (--salvoLeft <= 0)
            {
                salvoLeft = Salvo;
                nextShot = now + SalvoPause;
            }
        }

        Vector3 Muzzle => transform.position + Vector3.up * 1f + aim * 0.65f;

        bool Sees(Vector3 at)
        {
            Vector3 from = transform.position + Vector3.up;
            Vector3 to = at - from;
            to.y = 0f;
            float far = to.magnitude;
            return far <= weapon.Range && Storeys.Same(transform.position.y + 1f, at.y) && AbilityFx.OnScreen(from)
                   && (far < 0.1f || AbilityFx.FreeWay(from, to / far, far, 0.05f) >= far - 0.01f);
        }

        void OnDied(Health source)
        {
            line.enabled = false;
            body.enabled = false;
            mark.Hide();
            CombatFx.Shatter(transform.position + Vector3.up * 0.6f, DestructibleKind.Wood, new Color(0.42f, 0.45f, 0.47f), 0.9f);
            model.gameObject.SetActive(false);
            Destroy(gameObject, 0.5f);
        }
    }
}
