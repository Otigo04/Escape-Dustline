using Dustline.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Enemies
{
    // Hands out veterans and champions at the start of a raid, so the same map is not the same fight every time.
    // AssignSquad works for any map (one champion per squad at most, a boss's escort is at least veteran).
    // For Tungelheim Suburbs it runs by itself: the difficulty comes from the zone of each squad (SuburbsLayout), the inner
    // zones and Sunset Heights get more elites.
    public static class SquadTiers
    {
        public const string SuburbsScene = "Raid_Suburbs";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (RaidMaps.ForScene(scene.name)?.Id == EnemyRoster.IndustrialMap)
                AssignIndustrial(scene);
            if (scene.name == Core.SceneNames.RaidHarvest)
                AssignHarvest(scene);
            if (scene.name == Core.SceneNames.RaidDepot)
                AssignDepot(scene);
            if (scene.name == Core.SceneNames.RaidForest)
                AssignForest(scene);
            if (scene.name == Core.SceneNames.RaidQuarry)
                AssignQuarry(scene);
            if (scene.name == OldTownPlan.SceneName)
                AssignOldTown(scene);
            if (scene.name == CheckpointPlan.SceneName)
                AssignCheckpoint(scene);
            if (scene.name == Core.SceneNames.RaidMine)
                AssignMine(scene);
            if (scene.name == HarborPlan.SceneName)
                AssignHarbor(scene);
            if (scene.name != SuburbsScene)
                return;

            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    SuburbsLayout.Squad squad = FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, ZoneDifficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Industrial Zone: by the zone of each squad (IndustrialLayout), as in the Suburbs.
        static void AssignIndustrial(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    IndustrialLayout.Squad squad = IndustrialLayout.FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, IndustrialLayout.Difficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Harvest Fields: by the zone of each squad (HarvestLayout).
        static void AssignHarvest(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    HarvestLayout.Squad squad = HarvestLayout.FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, HarvestLayout.Difficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Tungelheim Depot: by the zone of each squad (DepotLayout).
        static void AssignDepot(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    DepotLayout.Squad squad = DepotLayout.FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, DepotLayout.Difficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Blackpine Forest: by the zone of each squad (ForestLayout).
        static void AssignForest(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    ForestLayout.Squad squad = ForestLayout.FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, ForestLayout.Difficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Kestrel Quarry: by the zone of each squad (QuarryLayout).
        static void AssignQuarry(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    QuarryLayout.Squad squad = QuarryLayout.FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, QuarryLayout.Difficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Hollow Mine: by the zone of each squad (MineLayout).
        static void AssignMine(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    MineLayout.Squad squad = MineLayout.FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, MineLayout.Difficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Old Tungelheim: by the zone of each squad (OldTownLayout).
        static void AssignOldTown(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    OldTownLayout.Squad squad = OldTownLayout.FindSquad(brain.name);
                    if (squad != null)
                        AssignSquad(brain, OldTownLayout.Difficulty(squad.Zone), squad.Boss, random);
                }
        }

        // Checkpoint Zero has at least this many veterans and champions before the raid sends up to 8 people away (EnemyRange),
        // so 4 are left for the quests. About as many as the zones roll anyway.
        public const int CheckpointElites = 12;

        // Checkpoint Zero: by the zone of each squad (CheckpointLayout).
        static void AssignCheckpoint(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            var plain = new System.Collections.Generic.List<(RangedEnemy enemy, float difficulty)>();
            int elites = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    CheckpointLayout.Squad squad = CheckpointLayout.FindSquad(brain.name);
                    if (squad == null)
                        continue;
                    float difficulty = CheckpointLayout.Difficulty(squad.Zone);
                    elites += AssignSquad(brain, difficulty, squad.Boss, random);
                    foreach (RangedEnemy member in brain.Members)
                        if (member != null && member.Tier == EnemyTier.Standard && member.Definition != null && member.Definition.Rank != EnemyRank.Boss)
                            plain.Add((member, difficulty));
                }
            // the hardest places first
            plain.Sort((a, b) => b.difficulty.CompareTo(a.difficulty));
            for (int i = 0; i < plain.Count && elites < CheckpointElites; i++, elites++)
                plain[i].enemy.SetTier(EnemyTier.Veteran);
        }

        // Rust Harbor has at least this many veterans and champions before the raid sends up to 8 people away (EnemyRange),
        // so 4 are left for the quests. About as many as the zones roll anyway.
        public const int HarborElites = 12;

        // Rust Harbor: by the zone of each squad (HarborLayout).
        static void AssignHarbor(Scene scene)
        {
            var random = new System.Random(System.Environment.TickCount);
            var plain = new System.Collections.Generic.List<(RangedEnemy enemy, float difficulty)>();
            int elites = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    HarborLayout.Squad squad = HarborLayout.FindSquad(brain.name);
                    if (squad == null)
                        continue;
                    float difficulty = HarborLayout.Difficulty(squad.Zone);
                    elites += AssignSquad(brain, difficulty, squad.Boss, random);
                    foreach (RangedEnemy member in brain.Members)
                        if (member != null && member.Tier == EnemyTier.Standard && member.Definition != null && member.Definition.Rank != EnemyRank.Boss)
                            plain.Add((member, difficulty));
                }
            // the hardest places first
            plain.Sort((a, b) => b.difficulty.CompareTo(a.difficulty));
            for (int i = 0; i < plain.Count && elites < HarborElites; i++, elites++)
                plain[i].enemy.SetTier(EnemyTier.Veteran);
        }

        // How hard a squad's spot is (0 to 1): by its zone on the raid maps, 0.3 anywhere else.
        public static float DifficultyOf(SquadBrain brain, out bool bossSquad)
        {
            bossSquad = false;
            string scene = brain.gameObject.scene.name;
            if (scene == SuburbsScene)
            {
                SuburbsLayout.Squad squad = FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return ZoneDifficulty(squad.Zone);
                }
            }
            else if (RaidMaps.ForScene(scene)?.Id == EnemyRoster.IndustrialMap)
            {
                IndustrialLayout.Squad squad = IndustrialLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return IndustrialLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == Core.SceneNames.RaidHarvest)
            {
                HarvestLayout.Squad squad = HarvestLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return HarvestLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == Core.SceneNames.RaidDepot)
            {
                DepotLayout.Squad squad = DepotLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return DepotLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == Core.SceneNames.RaidForest)
            {
                ForestLayout.Squad squad = ForestLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return ForestLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == Core.SceneNames.RaidQuarry)
            {
                QuarryLayout.Squad squad = QuarryLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return QuarryLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == Core.SceneNames.RaidMine)
            {
                MineLayout.Squad squad = MineLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return MineLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == OldTownPlan.SceneName)
            {
                OldTownLayout.Squad squad = OldTownLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return OldTownLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == CheckpointPlan.SceneName)
            {
                CheckpointLayout.Squad squad = CheckpointLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return CheckpointLayout.Difficulty(squad.Zone);
                }
            }
            else if (scene == HarborPlan.SceneName)
            {
                HarborLayout.Squad squad = HarborLayout.FindSquad(brain.name);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return HarborLayout.Difficulty(squad.Zone);
                }
            }
            else if (RaidMaps.ForScene(scene)?.Id == "valeria")
            {
                ValeriaLayout.Squad squad = ValeriaLayout.Nearest(brain.transform.position);
                if (squad != null)
                {
                    bossSquad = squad.Boss;
                    return ValeriaLayout.Difficulty(squad.Zone);
                }
            }
            return 0.3f;
        }

        static SuburbsLayout.Squad FindSquad(string brainName)
        {
            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
                if (brainName == "Squad " + squad.Id)
                    return squad;
            return null;
        }

        // 0 at the entrance, 0.9 in the boss quarter behind the fence.
        public static float ZoneDifficulty(SuburbsZone zone)
        {
            switch (zone)
            {
                case SuburbsZone.Entrance: return 0.05f;
                case SuburbsZone.LindenAllee: return 0.3f;
                case SuburbsZone.Park: return 0.4f;
                case SuburbsZone.Supermarket: return 0.55f;
                case SuburbsZone.School: return 0.65f;
                case SuburbsZone.SunsetHeights: return 0.9f;
                default: return 0.3f;
            }
        }

        // Rolls a tier for every member of the squad (bosses stay as they are). Returns the number of elites.
        public static int AssignSquad(SquadBrain brain, float difficulty, bool bossSquad, System.Random random)
        {
            // night raids roll tougher squads
            difficulty += NightRaid.Active ? NightRaid.TierBonus : 0f;
            // a contract and the guard of the wanted boss as well
            difficulty += Contract.TierBonus + WantedBoss.GuardBonus(brain);
            // and the later maps have more of them everywhere
            difficulty += RaidThreat.Of(brain.gameObject.scene.name).Elite;
            int elites = 0;
            bool champion = false;
            foreach (RangedEnemy member in brain.Members)
            {
                if (member == null || member.Definition == null || member.Definition.Rank == EnemyRank.Boss)
                    continue;

                EnemyTier tier = EnemyTiers.Roll(difficulty, random);
                if (tier == EnemyTier.Champion && (champion || difficulty < 0.2f))
                    tier = EnemyTier.Veteran;
                if (bossSquad && tier == EnemyTier.Standard)
                    tier = EnemyTier.Veteran;
                champion |= tier == EnemyTier.Champion;
                if (tier != EnemyTier.Standard)
                    elites++;
                member.SetTier(tier);
            }

            return elites;
        }
    }
}
