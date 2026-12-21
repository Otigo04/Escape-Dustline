using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The tank's steel plate: hits from the front (120 degree arc) take only 35 %, the fuel canister on the back is the
    // weak point (130 %). Piercing shots (Rail Gun) and blasts ignore the plate. The tank turns slowly, so walking around it
    // or a dodge to its side is the answer.
    [RequireComponent(typeof(Health))]
    public class TankPlate : MonoBehaviour, IDamageModifier
    {
        public const float FrontFactor = 0.35f;
        public const float BackFactor = 1.3f;
        public const float FrontHalfAngle = 60f;
        public const float BackHalfAngle = 50f;

        static readonly Color Steel = new Color(0.56f, 0.6f, 0.64f);
        static readonly Color Hazard = new Color(1f, 0.78f, 0.1f);
        static readonly Color Canister = new Color(1f, 0.35f, 0.12f);

        void Start()
        {
            Transform chest = EnemyAccents.Chest(gameObject);
            EnemyAccents.Attach(gameObject, chest, "Plate", PrimitiveType.Cube, new Vector3(0f, -0.08f, 0.24f), new Vector3(0.78f, 0.8f, 0.08f), Steel);
            EnemyAccents.Attach(gameObject, chest, "Plate Stripe", PrimitiveType.Cube, new Vector3(0f, 0.24f, 0.29f), new Vector3(0.78f, 0.08f, 0.02f), Hazard);
            EnemyAccents.Attach(gameObject, chest, "Pauldron L", PrimitiveType.Cube, new Vector3(-0.36f, 0.16f, 0.02f), new Vector3(0.26f, 0.14f, 0.36f), Steel);
            EnemyAccents.Attach(gameObject, chest, "Pauldron R", PrimitiveType.Cube, new Vector3(0.36f, 0.16f, 0.02f), new Vector3(0.26f, 0.14f, 0.36f), Steel);
            Transform can = EnemyAccents.Attach(gameObject, chest, "Fuel Canister", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.3f), new Vector3(0.26f, 0.26f, 0.26f), Canister);
            can.localScale = Vector3.Scale(can.localScale, new Vector3(1f, 1.4f, 1f));
            GetComponent<HitFlash>()?.Refresh();
        }

        public float DamageFactor(in DamageInfo info)
        {
            // under current (Shock Grenade) the plate hangs down
            if (StunStatus.On(gameObject))
                return 1f;
            Vector3 from = info.Source != null ? info.Source.transform.position : info.HitPoint;
            return FactorFor(transform.forward, from - transform.position, info.Flags);
        }

        // The factor for a hit coming from the direction toAttacker (from the tank to the shooter).
        public static float FactorFor(Vector3 forward, Vector3 toAttacker, DamageFlags flags)
        {
            if ((flags & (DamageFlags.Piercing | DamageFlags.Explosive)) != 0)
                return 1f;

            forward.y = 0f;
            toAttacker.y = 0f;
            if (forward.sqrMagnitude < 1e-6f || toAttacker.sqrMagnitude < 1e-6f)
                return 1f;

            float angle = Vector3.Angle(forward, toAttacker);
            if (angle <= FrontHalfAngle)
                return FrontFactor;
            if (angle >= 180f - BackHalfAngle)
                return BackFactor;
            return 1f;
        }
    }
}
