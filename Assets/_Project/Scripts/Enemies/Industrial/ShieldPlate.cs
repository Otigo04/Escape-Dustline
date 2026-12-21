using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // A steel door in front of the body (Loader, Compactor): hits from the front take only a part, hits in the back more.
    // Piercing shots and blasts ignore it, as with the tank's plate. The bearer turns slowly: walk around him.
    [RequireComponent(typeof(Health))]
    public class ShieldPlate : MonoBehaviour, IDamageModifier
    {
        [SerializeField, Range(0f, 180f)] float frontHalfAngle = 55f;
        [SerializeField, Range(0f, 180f)] float backHalfAngle = 50f;
        [SerializeField, Min(0f)] float frontFactor = 0.25f;
        [SerializeField, Min(0f)] float backFactor = 1.3f;
        // the part of IndustrialGear that is the door
        [SerializeField] string part = "Shield";

        Transform door;
        Quaternion rest;
        bool lowered;

        // The door hangs in a hand and the animation moves it (bosses): nothing to turn here.
        public bool Animated { get; set; }

        // Down: the door protects nothing (the Compactor is stunned).
        public bool Lowered
        {
            get => lowered;
            set
            {
                if (lowered == value)
                    return;
                lowered = value;
                if (Animated)
                    return;
                if (door == null && TryGetComponent(out IndustrialGear gear))
                {
                    door = gear.Find(part);
                    if (door != null)
                        rest = door.localRotation;
                }
                if (door != null)
                    door.localRotation = lowered ? rest * Quaternion.Euler(65f, 0f, 0f) : rest;
            }
        }

        public float DamageFactor(in DamageInfo info)
        {
            // under current (Shock Grenade) the door hangs down
            if (lowered || StunStatus.On(gameObject))
                return 1f;
            Vector3 from = info.Source != null ? info.Source.transform.position : info.HitPoint;
            return FactorFor(transform.forward, from - transform.position, info.Flags, frontHalfAngle, frontFactor, backHalfAngle, backFactor);
        }

        // The factor for a hit coming from the direction toAttacker (from the bearer to the shooter).
        public static float FactorFor(Vector3 forward, Vector3 toAttacker, DamageFlags flags, float frontHalf = 55f, float front = 0.25f,
            float backHalf = 50f, float back = 1.3f)
        {
            if ((flags & (DamageFlags.Piercing | DamageFlags.Explosive)) != 0)
                return 1f;

            forward.y = 0f;
            toAttacker.y = 0f;
            if (forward.sqrMagnitude < 1e-6f || toAttacker.sqrMagnitude < 1e-6f)
                return 1f;

            float angle = Vector3.Angle(forward, toAttacker);
            return angle <= frontHalf ? front : angle >= 180f - backHalf ? back : 1f;
        }
    }
}
