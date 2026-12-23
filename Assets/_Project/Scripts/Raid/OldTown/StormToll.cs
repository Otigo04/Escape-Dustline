using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The only pressure at the end of a raid on a map without reinforcements (RaidClockSettings.Reinforcements): nobody
    // comes, but once the last call is over the storm itself takes health from the player, less of it under a roof and in
    // tunnels. RaidEscalation puts it up. The warnings: two minutes before the storm, at the last call and ten seconds
    // before it begins to hurt; a beginner (BeginnerValeria) hears it more often and loses half as much.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class StormToll : MonoBehaviour
    {
        // health per second
        public const float Outdoors = 3f, Sheltered = 1f;
        public const float BeginnerShare = 0.5f;
        // it bites in steps, so the picture does not flash all the time
        public const float Tick = 1f;
        // seconds before it hurts
        public const float LastWarning = 10f;
        const float GustEvery = 5f, LookEvery = 0.25f;
        // a roof: something solid this far above the head, over three points around it (a branch or a sign is none)
        const float RoofReach = 14f, AboveHead = 1.1f, ProbeAround = 0.7f;

        // a beginner is told once more at these times before the storm, in seconds
        static readonly float[] BeginnerReminders = { 60f, 25f };

        static readonly RaycastHit[] hits = new RaycastHit[12];
        static StormToll current;
        public static StormToll Current => current;

        RaidClock clock;
        bool beginner;
        BuildingCutaway[] houses;
        ParticleSystem dust;
        float bite, nextGust, nextLook, before = float.PositiveInfinity;
        bool sheltered, oldTown, checkpoint, harbor;

        // For the line under the raid clock, empty as long as it does not hurt.
        public string Line { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        // ---------- rules ----------

        public static float PerSecond(RaidClock clock, bool sheltered, bool beginner) =>
            clock == null || !clock.StormHurts ? 0f : (sheltered ? Sheltered : Outdoors) * (beginner ? BeginnerShare : 1f);

        public static string EarlyWarning(float remaining, bool beginner) => beginner
            ? $"Dust storm in {ExitRules.Clock(remaining)}. Staying will cost health: go to an exit now"
            : $"Dust storm in {ExitRules.Clock(remaining)}. It will take your health, head for an exit";

        public static string LastCall(float remaining) => $"Every exit is open, get out! The storm hurts in {ExitRules.Clock(remaining)}";

        public const string Here = "The storm takes your health. It is weaker indoors";

        public static string LineFor(float perSecond, bool sheltered) =>
            perSecond <= 0f ? "" : "STORM -" + perSecond.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " HEALTH/S" + (sheltered ? " INDOORS" : "");

        // Did the time to the storm pass one of the reminders for beginners? Their number, or -1.
        public static int Reminder(float remainingBefore, float remaining)
        {
            for (int i = 0; i < BeginnerReminders.Length; i++)
                if (remainingBefore > BeginnerReminders[i] && remaining <= BeginnerReminders[i])
                    return i;
            return -1;
        }

        // Full steps since the last call. More than one after a long frame, none lost.
        public static int Bites(ref float since, float dt)
        {
            since += dt;
            int bites = Mathf.FloorToInt(since / Tick + 0.0001f);
            since = Mathf.Max(0f, since - bites * Tick);
            return bites;
        }

        // The places of Old Tungelheim that are known from its plan. feet: the height of the feet: on the roof of a house one
        // stands outside, and the town hall has lost its roof.
        public static bool UnderRoofOfOldTown(Vector3 at, float feet)
        {
            if (OldTownPlan.InTunnel(at))
                return true;
            if (feet >= OldTownPlan.RoofLevel - Storeys.SameWithin)
                return false;
            Vector3 tower = OldTownPlan.ClockTower;
            return OldTownPlan.HouseAt(at.x, at.z) != null || OldTownPlan.Theatre.Contains(new Vector2(at.x, at.z)) || Mathf.Abs(at.x - tower.x) < 4f && Mathf.Abs(at.z - tower.z) < 4f;
        }

        // The same for Checkpoint Zero: true under a roof, false under the open sky, null where its plan does not know. In the
        // wall one is indoors, on top of it and in the gap the truck tore one is not.
        public static bool? UnderRoofOfCheckpoint(Vector3 at, float feet)
        {
            CheckpointPlan.Section? section = CheckpointPlan.SectionAt(at.x, at.z);
            if (section != null)
                return feet < CheckpointPlan.WalkLevel - Storeys.SameWithin && section.Value.Kind != CheckpointPlan.SectionKind.Breach;
            float x = at.x - CheckpointPlan.Eye.x, z = at.z - CheckpointPlan.Eye.z;
            if (x * x + z * z < CheckpointPlan.EyeRadius * CheckpointPlan.EyeRadius)
                return feet < CheckpointPlan.WalkLevel - Storeys.SameWithin;
            var flat = new Vector2(at.x, at.z);
            return CheckpointPlan.CustomsHall.Contains(flat) || CheckpointPlan.Canopy.Contains(flat) || CheckpointLayout.VaultSpot.Area.Contains(flat) ? true : (bool?)null;
        }

        // The same for Rust Harbor. In the hold of the freighter one is indoors, on her deck one is not, and on her bridge one is
        // again. The lighthouse is closed on every floor. The other houses are found like everywhere (null).
        public static bool? UnderRoofOfHarbor(Vector3 at, float feet)
        {
            if (HarborPlan.Freighter.Contains(new Vector2(at.x, at.z)))
                return Storeys.FloorOf(feet) != 1;
            float x = at.x - HarborPlan.LighthouseAt.x, z = at.z - HarborPlan.LighthouseAt.z;
            return x * x + z * z < HarborPlan.LighthouseRadius * HarborPlan.LighthouseRadius ? true : (bool?)null;
        }

        // Inside a building with storeys? On top of its last storey one is outside, and so on an open structure.
        public static bool Covers(StoreyBuilding building, Vector3 at, float feet) =>
            !building.IsOpenStructure && building.Contains(at) && Storeys.FloorOf(feet) < building.Storeys;

        // ---------- life ----------

        public void Init(RaidClock raidClock, bool forBeginner)
        {
            clock = raidClock;
            beginner = forBeginner;
            string map = RaidMaps.ForScene(gameObject.scene.name)?.Id;
            oldTown = map == OldTownPlan.MapId;
            checkpoint = map == CheckpointPlan.MapId;
            harbor = map == HarborPlan.MapId;
            current = this;
        }

        void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (clock == null || manager == null || manager.State != RaidState.Running || manager.Player == null || manager.Player.IsDead)
            {
                Line = "";
                Blow(0f, Vector3.zero);
                return;
            }
            Warn();
            if (!clock.ExitsForced)
                return;

            Health player = manager.Player;
            Vector3 at = player.transform.position;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookEvery;
                sheltered = IsSheltered(player.transform);
            }
            // it thickens through the last call
            float strong = 1f - Mathf.Clamp01(clock.LastCallRemaining / Mathf.Max(1f, clock.Settings.LastCallSeconds)) * 0.7f;
            Blow(sheltered ? 0f : strong, at);
            if (Time.time >= nextGust)
            {
                nextGust = Time.time + GustEvery;
                Audio.Sfx.PlayFlat("storm_gust", (sheltered ? 0.25f : 0.7f) * strong);
            }

            float perSecond = PerSecond(clock, sheltered, beginner);
            Line = LineFor(perSecond, sheltered);
            if (perSecond <= 0f)
                return;
            for (int bites = Bites(ref bite, Time.deltaTime); bites > 0 && !player.IsDead; bites--)
                Bite(player, perSecond * Tick);
        }

        // The first two are said by RaidEscalation, which knows when the phases change.
        void Warn()
        {
            // until it hurts
            float left = Mathf.Max(0f, clock.OvertimeTime - clock.Elapsed), last = before;
            before = left;
            if (last <= left)
                return;
            if (last > LastWarning && left <= LastWarning)
            {
                // skipped by a cheat: it is here already
                if (left > 0f)
                    RaidEscalation.Announce($"The storm hurts in {LastWarning:0} seconds. Get out, or at least inside");
                Audio.Sfx.PlayFlat("storm_siren", 0.7f);
            }
            else if (beginner && clock.Remaining > 0f && Reminder(last - clock.Settings.LastCallSeconds, clock.Remaining) >= 0)
                RaidEscalation.Announce(EarlyWarning(clock.Remaining, true));
        }

        // Dust goes through every vest: the numbers are the health that is lost.
        void Bite(Health player, float health)
        {
            float taken = player.DamageTakenMultiplier;
            player.TakeDamage(new DamageInfo(taken > 0.01f ? health / taken : health, Team.Enemy, player.transform.position, gameObject));
        }

        // ---------- under a roof ----------

        // Valeria, Suburbs, Harvest, Depot, Blackpine and the quarry have BuildingCutaway, the Industrial Zone and the houses
        // of Old Tungelheim StoreyBuilding. Caves, cellars, gateways and what else has a ceiling is found by looking up.
        bool IsSheltered(Transform body)
        {
            Vector3 at = body.position;
            float feet = Storeys.Feet(body);
            if (oldTown && UnderRoofOfOldTown(at, feet))
                return true;
            bool? known = checkpoint ? UnderRoofOfCheckpoint(at, feet) : harbor ? UnderRoofOfHarbor(at, feet) : null;
            if (known.HasValue)
                return known.Value;
            for (int i = 0; i < StoreyBuilding.All.Count; i++)
                if (Covers(StoreyBuilding.All[i], at, feet))
                    return true;
            houses ??= FindObjectsByType<BuildingCutaway>();
            foreach (BuildingCutaway house in houses)
                if (house != null && house.Contains(at))
                    return true;
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                if (!Covered(at + new Vector3(Mathf.Cos(a) * ProbeAround, AboveHead, Mathf.Sin(a) * ProbeAround)))
                    return false;
            }
            return true;
        }

        static bool Covered(Vector3 head)
        {
            int count = Physics.RaycastNonAlloc(head, Vector3.up, hits, RoofReach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<Health>() == null)
                    return true;
            return false;
        }

        // ---------- to look at ----------

        void Blow(float strong, Vector3 at)
        {
            if (dust == null)
            {
                FxAssets fx = strong > 0f ? FxAssets.Load() : null;
                if (fx == null)
                    return;
                dust = AmbientParticles.Create(transform, "Storm Dust", at, 0f, 1.2f, 0.6f, 1.1f, new Color(0.8f, 0.64f, 0.42f, 0.5f), new Vector3(26f, 2.5f, 26f), fx.smoke, new Vector2(9f, 5f));
                ParticleSystem.MainModule main = dust.main;
                main.prewarm = false;
                main.maxParticles = 30;
            }
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTime = 22f * strong * Profile.GraphicsApplier.Knobs.ParticleDensity;
            if (strong > 0f)
                dust.transform.position = at + new Vector3(-6f, 1.2f, -3f);
        }
    }
}
