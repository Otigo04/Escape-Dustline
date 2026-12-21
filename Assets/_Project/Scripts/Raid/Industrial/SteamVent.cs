using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // A valve that lets off steam: hits everyone in its circle once per blow and pushes them about two metres away.
    [RequireComponent(typeof(HazardZone))]
    public sealed class SteamVent : MonoBehaviour
    {
        // with the damping of a throw (KnockbackReceiver) this is about two metres
        const float Push = 13f;

        HazardZone zone;
        readonly List<Health> hit = new List<Health>(8);

        public void Setup(IndustrialLayout.Hazard data) => GetComponent<HazardZone>().Setup(data);

        void Start()
        {
            zone = GetComponent<HazardZone>();
            zone.PhaseChanged += OnPhase;
        }

        void OnDestroy()
        {
            if (zone != null)
                zone.PhaseChanged -= OnPhase;
        }

        void OnPhase(HazardPhase phase) => hit.Clear();

        void Update()
        {
            if (!zone.Hot)
                return;
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running)
                return;

            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !zone.Contains(body.transform.position) || hit.Contains(body))
                    continue;
                // rolling through it is allowed, but the end of the roll counts again
                if (!zone.Strike(body, HazardMath.Damage(zone.Spec.Blow, 1f, body.Team, zone.Spec.Permanent)))
                    continue;
                hit.Add(body);
                Vector3 away = body.transform.position - transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                    away = -body.transform.forward;
                KnockbackReceiver.Throw(body.gameObject, away.normalized * Push);
            }
        }
    }
}
