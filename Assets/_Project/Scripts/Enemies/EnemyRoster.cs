using UnityEngine;

namespace Dustline.Enemies
{
    // All enemy types by prefab name (Assets/_Project/Prefabs/Enemies, also in Resources/Enemies/EnemyContent.asset) and a
    // spawn table for maps, squads and reinforcements that do not want to hand-pick: Pick(difficulty) gives a type and a
    // tier. Difficulty 0 = entrance of an easy map, 1 = boss quarter; add EnemyTiers.Escalation(minutes) for a long raid.
    // Bosses (Warlord, Captain) are never picked: one per map, placed by the map.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemyRoster
    {
        public const string Scavenger = "Enemy_Ranged";
        public const string Raider = "Enemy_Raider";
        public const string Rifleman = "Enemy_Rifleman";
        public const string Shotgunner = "Enemy_Shotgunner";
        public const string Tank = "Enemy_Tank";
        public const string Bomber = "Enemy_Bomber";
        public const string Stormer = "Enemy_Stormer";
        public const string Marksman = "Enemy_Marksman";
        public const string Warlord = "Enemy_Warlord";
        public const string Captain = "Enemy_Captain";

        // Tungelheim Industrial Zone (Industrial/, built by Dustline > Build Industrial Enemies)
        public const string Riveter = "Enemy_Riveter";
        public const string Welder = "Enemy_Welder";
        public const string Loader = "Enemy_Loader";
        public const string Ripper = "Enemy_Ripper";
        public const string Electrician = "Enemy_Electrician";
        public const string Gasser = "Enemy_Gasser";
        public const string Engineer = "Enemy_Engineer";
        public const string Overseer = "Enemy_Overseer";
        public const string Slagger = "Enemy_Slagger";
        public const string Drone = "Enemy_Drone";
        public const string Foreman = "Enemy_Foreman";
        public const string Dynamo = "Enemy_Dynamo";
        public const string Compactor = "Enemy_Compactor";
        // Harvest Fields (Enemies/Harvest, built by Dustline > Build Harvest Enemies)
        public const string Reaper = "Enemy_Reaper";
        // Tungelheim Depot (Enemies/Depot, built by Dustline > Build Depot Enemies)
        public const string Switchman = "Enemy_Switchman";
        // Blackpine Forest (Enemies/Forest, built by Dustline > Build Forest Enemies)
        public const string Poacher = "Enemy_Poacher";
        // Kestrel Quarry (Enemies/Quarry, built by Dustline > Build Quarry Enemies)
        public const string Powderman = "Enemy_Powderman";
        // Old Tungelheim (Enemies/OldTown, built by Dustline > Build Old Town Enemies)
        public const string Bullnuss = "Enemy_Bullnuss";
        // Checkpoint Zero (Enemies/Checkpoint, built by Dustline > Build Checkpoint Enemies)
        public const string Paulingo = "Enemy_Paulingo";
        // Rust Harbor (Enemies/Harbor, built by Dustline > Build Harbor Enemies)
        public const string Dschungelmungel = "Enemy_Dschungelmungel";
        // Hollow Mine (Enemies/Mine, built by Dustline > Build Mine Enemies)
        public const string Lampman = "Enemy_Lampman";
        public const string Lineman = "Enemy_Lineman";
        public const string Weatherman = "Enemy_Weatherman";
        public const string Announcer = "Enemy_Announcer";

        // the raiders' specialists, on every map (Enemies/Raiders, built by Dustline > Build Raider Specialists)
        public const string Medic = "Enemy_Medic";
        public const string Grenadier = "Enemy_Grenadier";
        public const string Hornblower = "Enemy_Hornblower";
        public const string MachineGunner = "Enemy_MachineGunner";
        public const string Trapper = "Enemy_Trapper";
        // leads a camp (Raid/Camps), never picked for a squad
        public const string CampChief = "Enemy_CampChief";

        // the map (RaidMaps id) that uses the industrial ones
        public const string IndustrialMap = "industrial";

        public const string PrefabFolder = "Assets/_Project/Prefabs/Enemies";

        public static readonly string[] Regular = { Scavenger, Raider, Rifleman, Shotgunner, Tank, Bomber, Stormer, Marksman };
        public static readonly string[] Bosses = { Warlord, Captain };
        public static readonly string[] Industrial = { Riveter, Welder, Loader, Ripper, Electrician, Gasser, Engineer, Overseer, Slagger, Drone };
        public static readonly string[] IndustrialBosses = { Foreman, Dynamo, Compactor };
        public static readonly string[] Specialists = { Hornblower, Medic, Trapper, Grenadier, MachineGunner };
        // who comes in the Industrial Zone when nobody is hand-picked: its own types and two old hands
        static readonly string[] industrialMix = { Riveter, Raider, Ripper, Welder, Loader, Electrician, Gasser, Slagger, Engineer, Overseer, Drone, Rifleman };

        // How often a type comes at a difficulty; 0 = not yet. Scavengers thin out, tanks only from the middle on.
        public static float Weight(string prefab, float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            switch (prefab)
            {
                case Scavenger: return Mathf.Lerp(5f, 1f, d);
                case Raider: return 4f;
                case Rifleman: return 2f;
                case Shotgunner: return 2f;
                case Bomber: return d >= 0.15f ? 1.5f : 0f;
                case Stormer: return d >= 0.2f ? Mathf.Lerp(1f, 3f, d) : 0f;
                case Marksman: return d >= 0.3f ? Mathf.Lerp(1f, 2f, d) : 0f;
                case Tank: return d >= 0.5f ? Mathf.Lerp(0.5f, 1.5f, d) : 0f;
                default: return 0f;
            }
        }

        // The same for the Industrial Zone.
        public static float IndustrialWeight(string prefab, float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            switch (prefab)
            {
                case Riveter: return 4f;
                case Raider:
                case Ripper: return 2f;
                case Welder:
                case Loader:
                case Electrician:
                case Gasser:
                case Slagger: return d >= 0.5f ? 1.5f : 0f;
                case Engineer:
                case Overseer: return d >= 0.6f ? 1f : 0f;
                case Drone: return 1.5f;
                case Rifleman: return 1f;
                default: return 0f;
            }
        }

        // The same for the specialists: first those who help their mates, then those who hurt.
        public static float SpecialistWeight(string prefab, float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            switch (prefab)
            {
                case Hornblower: return 2f;
                case Medic: return d >= 0.15f ? 2f : 0f;
                case Trapper: return d >= 0.25f ? 2f : 0f;
                case Grenadier: return d >= 0.4f ? Mathf.Lerp(1f, 2.5f, d) : 0f;
                case MachineGunner: return d >= 0.5f ? Mathf.Lerp(1f, 2.5f, d) : 0f;
                default: return 0f;
            }
        }

        // One of them that is not in the group yet; null when it has everybody who comes at this difficulty.
        public static string PickSpecialist(float difficulty, System.Collections.Generic.ICollection<string> group, System.Random random)
        {
            float total = 0f;
            foreach (string prefab in Specialists)
                if (!group.Contains(prefab))
                    total += SpecialistWeight(prefab, difficulty);
            if (total <= 0f)
                return null;
            double roll = random.NextDouble() * total;
            string last = null;
            foreach (string prefab in Specialists)
            {
                float weight = group.Contains(prefab) ? 0f : SpecialistWeight(prefab, difficulty);
                if (weight <= 0f)
                    continue;
                last = prefab;
                roll -= weight;
                if (roll < 0)
                    break;
            }
            return last;
        }

        // One enemy for a spawn on this map (RaidMaps id): the Industrial Zone has its own mix, every other map the old one.
        public static (string prefab, EnemyTier tier) Pick(string mapId, float difficulty, System.Random random)
        {
            if (mapId != IndustrialMap)
                return Pick(difficulty, random);

            float total = 0f;
            foreach (string prefab in industrialMix)
                total += IndustrialWeight(prefab, difficulty);
            double roll = random.NextDouble() * total;
            string chosen = Riveter;
            foreach (string prefab in industrialMix)
            {
                roll -= IndustrialWeight(prefab, difficulty);
                if (roll < 0)
                {
                    chosen = prefab;
                    break;
                }
            }

            return (chosen, EnemyTiers.Roll(difficulty, random));
        }

        // One enemy for a spawn: its prefab name and tier.
        public static (string prefab, EnemyTier tier) Pick(float difficulty, System.Random random)
        {
            float total = 0f;
            foreach (string prefab in Regular)
                total += Weight(prefab, difficulty);

            double roll = random.NextDouble() * total;
            string chosen = Scavenger;
            foreach (string prefab in Regular)
            {
                roll -= Weight(prefab, difficulty);
                if (roll < 0)
                {
                    chosen = prefab;
                    break;
                }
            }

            return (chosen, EnemyTiers.Roll(difficulty, random));
        }

        // Spawns a picked enemy at a point (reinforcements) and registers it with the raid. Null if the prefab is unknown.
        // The caller adds it to a squad (SquadBrain.Setup, or JoinSquad with its own EnemyMind) or lets it fight alone.
        public static RangedEnemy Spawn(string prefab, EnemyTier tier, Vector3 position, Quaternion rotation)
        {
            EnemyContent content = EnemyContent.Load();
            GameObject source = content != null ? content.Prefab(prefab) : null;
            if (source == null)
                return null;

            GameObject instance = Object.Instantiate(source, position, rotation);
            var enemy = instance.GetComponent<RangedEnemy>();
            if (enemy != null)
            {
                enemy.SetTier(tier);
                // counts for kills, XP and the raid result
                Dustline.Raid.RaidManager.Instance?.Register(enemy);
            }
            return enemy;
        }
    }
}
