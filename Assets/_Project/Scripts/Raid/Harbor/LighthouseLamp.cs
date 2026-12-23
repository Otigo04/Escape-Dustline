using System;
using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The lamp of the lighthouse: two seconds at the switch on the upper floor, then it burns for the rest of the raid, its
    // beams go round, and the pilot boat sees it and comes (ExitRule.Lamp).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LighthouseLamp : MonoBehaviour
    {
        public const float HoldSeconds = 2f;
        const float SpotRadius = 1.3f, LampHeight = 1.9f, TurnSpeed = 28f, BeamFrom = 1.4f, BeamLength = 46f, NearWide = 0.35f, FarWide = 3.6f;
        const int Around = 10;
        static readonly Color Light = new Color(1f, 0.93f, 0.72f, 0.3f);

        // It burns, in this raid.
        public static bool Lit { get; private set; }
        public static event Action LitChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Lit = false;
            LitChanged = null;
        }

        HoldSpot spot;
        Transform lamp, beams;
        Renderer[] lights = new Renderer[0];
        Mesh beam;

        internal static LighthouseLamp Create(Transform parent, RoofThings things)
        {
            // a new raid: dark again. Whoever listens already stays.
            Lit = false;
            var made = QuarryModels.Empty("Lighthouse Lamp", parent, HarborPlan.LampSwitch).gameObject.AddComponent<LighthouseLamp>();
            made.Build(things);
            return made;
        }

        void Build(RoofThings things)
        {
            spot = new HoldSpot(transform, HarborPlan.LampSwitch, SpotRadius, HoldSeconds, "LIGHT THE LAMP");
            things.Add(transform);
            var found = new List<Transform>();
            ForestModels.InScene("Ship_Lighthouse", HarborPlan.LighthouseAt, HarborPlan.LighthouseRadius, found);
            foreach (Transform tower in found)
            {
                if (lamp == null)
                    lamp = HarborModels.Part(tower, "Anim_Lamp");
                Transform light = HarborModels.Part(tower, "Light_Lamp");
                if (light != null && lights.Length == 0)
                    lights = light.GetComponentsInChildren<Renderer>(true);
            }
            QuarryModels.Switch(lights, false);
        }

        internal void Tick(float dt, Combat.Health player)
        {
            if (!Lit)
            {
                if (spot.Tick(dt, player, true))
                    Ignite();
                return;
            }
            spot.Tick(dt, player, false);
            Quaternion turn = Quaternion.AngleAxis(TurnSpeed * dt, Vector3.up);
            if (lamp != null)
                lamp.rotation = turn * lamp.rotation;
            beams.rotation = turn * beams.rotation;
        }

        void Ignite()
        {
            Lit = true;
            QuarryModels.Switch(lights, true);
            Vector3 at = lights.Length > 0 && lights[0] != null ? lights[0].bounds.center : HarborPlan.LighthouseAt + Vector3.up * (HarborPlan.LampSwitch.y + LampHeight);
            beams = QuarryModels.Empty("Beams", transform, at);
            beam = BorderLight.Tube("Lighthouse Beam", Around, 1f, 0f);
            var rings = new Vector3[Around * 2];
            for (int i = 0; i < Around; i++)
            {
                float a = i * Mathf.PI * 2f / Around;
                var round = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                rings[i * 2] = round * NearWide + Vector3.forward * BeamFrom;
                rings[i * 2 + 1] = round * FarWide + Vector3.forward * BeamLength;
            }
            BorderLight.Set(beam, rings);
            foreach (float yaw in new[] { 0f, 180f })
                BorderLight.Shape("Beam", beams, beam, BorderLight.Glow(Light)).transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            HarborPathSounds.Play(HarborPathSounds.LampOn, transform.position);
            CombatFx.Shake(0.15f);
            RaidEscalation.Announce("THE LIGHTHOUSE BURNS. THE PILOT BOAT SEES IT");
            LitChanged?.Invoke();
        }

        void OnDestroy()
        {
            if (beam != null)
                Destroy(beam);
        }
    }
}
