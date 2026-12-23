using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // A whaling gun for the player: one shot goes through everybody in a line, as far as the first wall, and throws them
    // back, off the quay too. Ten shots, then it rests.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HarpoonGun : HarborGun
    {
        public const float Interval = 1.4f, Throw = 14f, RestSeconds = 40f, Reach = 38f;
        public const int Shots = 10;
        const float Damage = 150f, BossDamage = 85f, Wide = 0.75f, High = 1.3f;
        const float FlySpeed = 130f, RopeSeconds = 0.45f, NoiseRadius = 16f;

        // Where a harpoon hit somebody, and where it ended.
        public static event Action<Vector3> Hit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Hit = null;

        readonly List<Vector3> legs = new List<Vector3>();
        readonly List<Destructible> props = new List<Destructible>();
        readonly List<Health> struck = new List<Health>();
        LineRenderer rope;
        Transform harpoon;
        float flown = -1f, ropeLeft;

        protected override string Model => HarborContent.Harpoon;
        protected override string Hint => "MAN THE HARPOON";
        protected override float HalfArc => 80f;
        protected override float Range => Reach;
        protected override float LockCone => 6f;
        protected override DeviceCharge MakeCharge() => new DeviceCharge(Shots, RestSeconds);

        public static HarpoonGun Create(Transform parent, Vector3 at, float yaw, RoofThings things)
        {
            var made = QuarryModels.Empty("Harpoon Gun", parent, at).gameObject.AddComponent<HarpoonGun>();
            made.Build(yaw, things);
            made.rope = AbilityFx.Line("Harpoon Rope", made.transform, HarborModels.Wood, 0.06f, 3);
            made.harpoon = QuarryModels.Empty("Harpoon", made.transform, at);
            HazardParts.Box(made.harpoon, "Shaft", Vector3.zero, new Vector3(0.09f, 0.09f, 1.7f), HarborModels.Steel);
            HazardParts.Box(made.harpoon, "Head", new Vector3(0f, 0f, 0.85f), new Vector3(0.26f, 0.05f, 0.3f), HarborModels.Dark);
            made.harpoon.gameObject.SetActive(false);
            return made;
        }

        protected override WeaponDefinition MakeStandIn()
        {
            WeaponDefinition made = BorderWeapons.Make(null, "Harpoon", 40f, Interval, Reach, 60f, 0f);
            // no powder: neither flash nor shell
            JsonUtility.FromJsonOverwrite("{\"noiseScale\":0.2}", made);
            return made;
        }

        protected override void Fired()
        {
            if (Gunner == null || Gunner.IsDead || !Charge.Ready)
                return;
            Target(out Vector3 at);
            props.Clear();
            Course(at, legs, props);
            Mount.Kick(0.3f);
            CombatFx.Shake(0.3f);
            CombatFx.Kick(-Aim * 0.3f);
            QuarryPuffs.Burst(Mount.Muzzle, 0.3f, QuarryPuffs.Smoke, 4);
            NoiseBus.Emit(transform.position, NoiseRadius);
            HarborPathSounds.Play(HarborPathSounds.Harpoon, transform.position);

            float scale = GearEffects.Damage * (Save.GameSession.Current != null ? Save.GameSession.Current.Tree.DamageMultiplier : 1f);
            Strike(scale);
            foreach (Destructible prop in props)
                if (prop != null)
                    prop.TakeDamage(new DamageInfo(Damage * scale, Team.Player, prop.transform.position, Gunner.gameObject, DamageFlags.Piercing));
            Vector3 end = legs[legs.Count - 1];
            HarborPathSounds.Play(HarborPathSounds.HarpoonHit, end, 0.8f);
            Hit?.Invoke(end);
            flown = 0f;
            ropeLeft = RopeSeconds;
            harpoon.gameObject.SetActive(true);
            Charge.Use(1f);
            if (Charge.Ready)
                HarborPathSounds.Play(HarborPathSounds.HarpoonLoad, transform.position, 0.6f);
        }

        void Strike(float scale)
        {
            struck.Clear();
            var bodies = Health.Active;
            for (int leg = 0; leg + 1 < legs.Count; leg += 2)
                for (int i = bodies.Count - 1; i >= 0; i--)
                {
                    if (i >= bodies.Count)
                        continue;
                    Health body = bodies[i];
                    if (body == null || body.IsDead || body.Team == Team.Player || struck.Contains(body) ||
                        !LineHits.Near(legs[leg], legs[leg + 1], body.transform.position, Wide, High, out Vector3 at) || LineHits.Walled(at, body.transform.position))
                        continue;
                    struck.Add(body);
                    bool boss = QuarryModels.IsBoss(body);
                    HarborPaths.Cause = HarborCause.Harpoon;
                    bool hurt = body.TakeDamage(new DamageInfo((boss ? BossDamage : Damage) * scale, Team.Player, at, Gunner.gameObject, DamageFlags.Piercing));
                    HarborPaths.Cause = HarborCause.None;
                    if (!hurt)
                        continue;
                    if (Save.GameSession.Current != null)
                        Save.GameSession.Current.Stats.shotsHit++;
                    CombatFx.Impact(at, -Aim, Aim, Team.Player, Damage, body, body.IsDead);
                    Hit?.Invoke(at);
                    if (!body.IsDead && !boss)
                        HarborSplash.Shove(body, Aim * Throw, true);
                }
        }

        // The harpoon flies out on its rope, the rope hangs there for a moment.
        void Update()
        {
            if (flown < 0f || legs.Count < 2)
                return;
            flown += FlySpeed * Time.deltaTime;
            Vector3 from = Mount.Muzzle, at = legs[1], way = legs[1] - from, bend = legs[1];
            float first = way.magnitude;
            bool there = true;
            if (flown < first)
            {
                at = from + way.normalized * flown;
                bend = Vector3.Lerp(from, at, 0.5f);
                there = false;
            }
            else if (legs.Count > 3)
            {
                Vector3 down = legs[3] - legs[2];
                float second = down.magnitude;
                there = flown >= first + second;
                at = there ? legs[3] : legs[2] + down.normalized * (flown - first);
                way = down;
            }
            else
                bend = Vector3.Lerp(from, at, 0.5f);
            harpoon.position = at;
            if (way.sqrMagnitude > 0.001f)
                harpoon.rotation = Quaternion.LookRotation(way);
            rope.enabled = true;
            rope.SetPosition(0, from);
            rope.SetPosition(1, bend);
            rope.SetPosition(2, at);
            if (!there)
                return;
            ropeLeft -= Time.deltaTime;
            rope.widthMultiplier = 0.06f * Mathf.Clamp01(ropeLeft / RopeSeconds);
            if (ropeLeft > 0f)
                return;
            rope.enabled = false;
            rope.widthMultiplier = 0.06f;
            harpoon.gameObject.SetActive(false);
            flown = -1f;
        }
    }
}
