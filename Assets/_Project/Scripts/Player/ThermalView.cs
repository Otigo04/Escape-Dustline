using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Player
{
    // The Thermal Scope: living enemies in sight glow warm in the dark. No look through walls: only bodies the player has a free
    // line to, and the glow lies behind walls like everything else. Smoke does not hide them from it. Few looks a second.
    public sealed class ThermalView : MonoBehaviour
    {
        public const float Reach = 26f;
        const float Every = 0.2f;
        static readonly RaycastHit[] hits = new RaycastHit[8];

        Health health;
        float next;

        // How strong the glow is: nothing in daylight, all of it at night.
        public static float Strength(float darkness) => Mathf.Clamp01((darkness - 0.2f) / 0.5f);

        void Awake() => health = GetComponent<Health>();

        void Update()
        {
            if (Time.time < next)
                return;
            next = Time.time + Every;
            float strength = Strength(DayNightCycle.CurrentDarkness);
            if (strength <= 0f || health == null || health.IsDead)
                return;
            Profile.Equipment gear = GearEffects.Worn;
            ItemDefinition sight = gear != null ? gear.Attachment(EquipSlot.Optic) : null;
            if (sight == null || !sight.Thermal)
                return;

            IReadOnlyList<Health> all = Health.Active;
            Vector3 eye = transform.position + Vector3.up * 0.9f;
            for (int i = 0; i < all.Count; i++)
            {
                Health body = all[i];
                if (body.Team == health.Team || body.IsDead || !Storeys.SameFeet(transform, body.transform)
                    || (body.transform.position - transform.position).sqrMagnitude > Reach * Reach || !Free(eye, body.transform.position + Vector3.up * 0.6f))
                    continue;
                float size = body.transform.lossyScale.y;
                CombatFx.Heat(body.transform.position + Vector3.up * 0.15f * size, 1.7f * size, strength);
            }
        }

        static bool Free(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.01f)
                return true;
            int count = Physics.RaycastNonAlloc(from, way / length, hits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<Health>() == null)
                    return false;
            return true;
        }
    }
}
