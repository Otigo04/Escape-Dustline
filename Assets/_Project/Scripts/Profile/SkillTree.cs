using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Profile
{
    public enum TreeBranch
    {
        Combat,
        Survival,
        Scavenger
    }

    // The order is saved (SaveData.treeRanks): only append.
    public enum TreeSkill
    {
        Reload,
        Accuracy,
        FireRate,
        Damage,
        Health,
        Healing,
        Dodge,
        Quiet,
        Looting,
        Extraction,
        LootLuck,
        Inventory
    }

    // The skill tree of the GDD (T9 in docs/analyse-progression.md): 3 branches with 4 skills, 5 ranks each. Plain C#.
    // Every character level gives 1 point; rank 5 of a skill costs 2, so the full tree costs 72 and level 50 (49 points)
    // fills about 68 %: a player has to choose. Within a branch the skills open one after the other (tier t needs 3*t
    // points spent in that branch). All effects are small and capped (plateau, docs/liveops-konzept.md): no power creep.
    // The use-based skills (PlayerSkills) keep growing by use; where both touch the same value, a combined floor applies.
    public class SkillTree
    {
        public const int MaxRank = 5;
        public const int SkillCount = 12;
        public const int PointsPerTier = 3;
        public const int PocketStep = 2;
        public const int FullTreeCost = SkillCount * (MaxRank + 1);

        // Respec: 100 coins per spent point, doubled with every respec, never more than RespecCap.
        public const int RespecPerPoint = 100;
        public const int RespecCap = 15000;

        // Per rank. Totals at rank 5 in brackets.
        public const float DamagePerRank = 0.02f;        // +10 % damage
        public const float FireRatePerRank = 0.02f;      // -10 % time between shots
        public const float AccuracyPerRank = 0.04f;      // -20 % spread
        public const float ReloadPerRank = 0.04f;        // -20 % reload time
        public const int HealthPerRank = 4;              // +20 max HP
        public const float HealingPerRank = 0.05f;       // +25 % healing
        public const float DodgePerRank = 0.15f;         // -0.75 s dodge cooldown (3 s -> 2.25 s)
        public const float QuietPerRank = 0.04f;         // -20 % shot noise radius
        public const float LootingPerRank = 0.04f;       // -20 % search and reveal time
        public const float ExtractionPerRank = 0.03f;    // -15 % extraction time (8.5 s -> 7.2 s), never below ExitRules.ShortestHold
        public const float LootLuckPerRank = 0.04f;      // 20 % chance for one more item per crate or body
        public const int InventoryPerRank = 1;           // +1 cell in the safe container per rank

        // Floors where the use-based skills (PlayerSkills, up to level 10) and the tree touch the same value.
        public const float ReloadFloor = 0.45f;
        public const float SpreadFloor = 0.45f;
        public const float SearchFloor = 0.32f;

        public static float Combine(float useMultiplier, float treeMultiplier, float floor) =>
            Mathf.Max(floor, useMultiplier * treeMultiplier);

        public struct Node
        {
            public TreeSkill Skill;
            public TreeBranch Branch;
            public int Tier;
            public string Name;
            public string Icon;
        }

        static readonly Node[] nodes =
        {
            new Node { Skill = TreeSkill.Reload, Branch = TreeBranch.Combat, Tier = 0, Name = "Reloading", Icon = "stat_magazine" },
            new Node { Skill = TreeSkill.Accuracy, Branch = TreeBranch.Combat, Tier = 1, Name = "Accuracy", Icon = "scope_reddot" },
            new Node { Skill = TreeSkill.FireRate, Branch = TreeBranch.Combat, Tier = 2, Name = "Fire rate", Icon = "stat_firerate" },
            new Node { Skill = TreeSkill.Damage, Branch = TreeBranch.Combat, Tier = 3, Name = "Damage", Icon = "stat_damage" },
            new Node { Skill = TreeSkill.Health, Branch = TreeBranch.Survival, Tier = 0, Name = "Toughness", Icon = "stat_health" },
            new Node { Skill = TreeSkill.Healing, Branch = TreeBranch.Survival, Tier = 1, Name = "First aid", Icon = "stat_heal" },
            new Node { Skill = TreeSkill.Dodge, Branch = TreeBranch.Survival, Tier = 2, Name = "Evasion", Icon = "act_dodge" },
            new Node { Skill = TreeSkill.Quiet, Branch = TreeBranch.Survival, Tier = 3, Name = "Silent", Icon = "set_sound" },
            new Node { Skill = TreeSkill.Looting, Branch = TreeBranch.Scavenger, Tier = 0, Name = "Quick hands", Icon = "act_search" },
            new Node { Skill = TreeSkill.Extraction, Branch = TreeBranch.Scavenger, Tier = 1, Name = "Escape artist", Icon = "raid_extract" },
            new Node { Skill = TreeSkill.LootLuck, Branch = TreeBranch.Scavenger, Tier = 2, Name = "Lucky find", Icon = "crate_treasure" },
            new Node { Skill = TreeSkill.Inventory, Branch = TreeBranch.Scavenger, Tier = 3, Name = "Hidden pocket", Icon = "bld_container" },
        };

        public static IReadOnlyList<Node> Nodes => nodes;
        public static Node NodeOf(TreeSkill skill) => nodes[(int)skill];

        public static string BranchName(TreeBranch branch) =>
            branch == TreeBranch.Combat ? "Combat" : branch == TreeBranch.Survival ? "Survival" : "Scavenger";

        readonly int[] ranks = new int[SkillCount];

        public event Action Changed;

        public int Rank(TreeSkill skill) => ranks[(int)skill];
        public bool Maxed(TreeSkill skill) => Rank(skill) >= MaxRank;
        public int Respecs { get; private set; }

        // ----- Points -----

        // Cost of going from rank - 1 to rank.
        public static int CostOfRank(int rank) => rank >= MaxRank ? 2 : rank <= 0 ? 0 : 1;

        public static int CostUpTo(int rank)
        {
            int sum = 0;
            for (int r = 1; r <= Mathf.Min(rank, MaxRank); r++)
                sum += CostOfRank(r);
            return sum;
        }

        public int Spent
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < SkillCount; i++)
                    sum += CostUpTo(ranks[i]);
                return sum;
            }
        }

        public int SpentIn(TreeBranch branch)
        {
            int sum = 0;
            foreach (Node n in nodes)
                if (n.Branch == branch)
                    sum += CostUpTo(ranks[(int)n.Skill]);
            return sum;
        }

        public static int TierRequirement(int tier) => tier * PointsPerTier;

        // Points in the branch the next rank asks for. Hidden pocket wants 2 more for every rank it already has, on top of its
        // own points: every cell of the safe container is a decision for the branch (feedback 0.6.1). Learned ranks stay.
        public int Requirement(TreeSkill skill)
        {
            int needed = TierRequirement(NodeOf(skill).Tier);
            return skill == TreeSkill.Inventory ? needed + Rank(skill) * PocketStep + CostUpTo(Rank(skill)) : needed;
        }

        public bool Unlocked(TreeSkill skill) => SpentIn(NodeOf(skill).Branch) >= Requirement(skill);

        public int NextCost(TreeSkill skill) => Maxed(skill) ? 0 : CostOfRank(Rank(skill) + 1);

        public bool CanRaise(TreeSkill skill, int freePoints) =>
            !Maxed(skill) && Unlocked(skill) && freePoints >= NextCost(skill);

        public bool Raise(TreeSkill skill, int freePoints)
        {
            if (!CanRaise(skill, freePoints))
                return false;

            ranks[(int)skill]++;
            Changed?.Invoke();
            return true;
        }

        // ----- Respec -----

        public int RespecCost
        {
            get
            {
                int spent = Spent;
                if (spent <= 0)
                    return 0;

                long cost = (long)RespecPerPoint * spent << Mathf.Min(Respecs, 20);
                return (int)Math.Min(cost, RespecCap);
            }
        }

        // Takes every point back. Paying is up to the caller (GameState.TryRespec).
        public void Reset()
        {
            Array.Clear(ranks, 0, ranks.Length);
            Respecs++;
            Changed?.Invoke();
        }

        // ----- Save -----

        public List<int> ToSave() => new List<int>(ranks);

        // Older files have no ranks: everything at 0. Unknown entries are ignored, ranks are clamped.
        public void Restore(IList<int> saved, int respecs)
        {
            Array.Clear(ranks, 0, ranks.Length);
            if (saved != null)
                for (int i = 0; i < Mathf.Min(saved.Count, SkillCount); i++)
                    ranks[i] = Mathf.Clamp(saved[i], 0, MaxRank);
            Respecs = Mathf.Max(0, respecs);
        }

        // ----- Effects (all capped by MaxRank) -----

        float Share(TreeSkill skill, float perRank) => perRank * Rank(skill);

        public float DamageMultiplier => 1f + Share(TreeSkill.Damage, DamagePerRank);
        public float FireIntervalMultiplier => 1f - Share(TreeSkill.FireRate, FireRatePerRank);
        public float SpreadMultiplier => 1f - Share(TreeSkill.Accuracy, AccuracyPerRank);
        public float ReloadMultiplier => 1f - Share(TreeSkill.Reload, ReloadPerRank);
        public int BonusHealth => HealthPerRank * Rank(TreeSkill.Health);
        public float HealMultiplier => 1f + Share(TreeSkill.Healing, HealingPerRank);
        public float DodgeCooldownCut => Share(TreeSkill.Dodge, DodgePerRank);
        public float NoiseMultiplier => 1f - Share(TreeSkill.Quiet, QuietPerRank);
        public float SearchMultiplier => 1f - Share(TreeSkill.Looting, LootingPerRank);
        public float ExtractionMultiplier => 1f - Share(TreeSkill.Extraction, ExtractionPerRank);
        public float ExtraItemChance => Share(TreeSkill.LootLuck, LootLuckPerRank);
        public int BonusSafeSlots => InventoryPerRank * Rank(TreeSkill.Inventory);

        // Text for the card: what the skill does at a rank (0 = nothing yet).
        public static string EffectText(TreeSkill skill, int rank)
        {
            int p(float perRank) => Mathf.RoundToInt(perRank * rank * 100f);
            switch (skill)
            {
                case TreeSkill.Reload: return $"Reload -{p(ReloadPerRank)}%";
                case TreeSkill.Accuracy: return $"Spread -{p(AccuracyPerRank)}%";
                case TreeSkill.FireRate: return $"Fire rate +{p(FireRatePerRank)}%";
                case TreeSkill.Damage: return $"Damage +{p(DamagePerRank)}%";
                case TreeSkill.Health: return $"Max health +{HealthPerRank * rank}";
                case TreeSkill.Healing: return $"Healing +{p(HealingPerRank)}%";
                case TreeSkill.Dodge: return "Dodge cooldown -" + (DodgePerRank * rank).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "s";
                case TreeSkill.Quiet: return $"Shot noise -{p(QuietPerRank)}%";
                case TreeSkill.Looting: return $"Search time -{p(LootingPerRank)}%";
                case TreeSkill.Extraction: return $"Extract time -{p(ExtractionPerRank)}%";
                case TreeSkill.LootLuck: return $"{p(LootLuckPerRank)}% chance: +1 item";
                default: return $"Safe container +{InventoryPerRank * rank}";
            }
        }
    }
}
