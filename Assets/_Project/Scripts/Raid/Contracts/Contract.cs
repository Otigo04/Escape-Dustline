using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // A house rule the player may take into a raid on top of the map. Heat is what it is worth.
    public sealed class ContractRule
    {
        public readonly string Id, Name, Text;
        public readonly int Heat;

        public ContractRule(string id, string name, int heat, string text)
        {
            Id = id;
            Name = name;
            Heat = heat;
            Text = text;
        }
    }

    // Contract raids (docs/liveops-konzept.md 2.1): up to three rules make a known map harder, their heat pays with more
    // items and XP. Never new or stronger items, only more rolls of what the map gives. Heat n + 1 of a map opens after an
    // extraction with heat n there (ContractBook). Pure rules; Active below is the contract of the running raid.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Contract
    {
        public const string Shells = "shells", Ears = "ears", Dry = "dry", Elite = "elite", Storm = "storm", Skin = "skin";

        public const int MaxHeat = 5, MaxRules = 3;
        public const int UnlockLevel = 10;
        // per point of heat
        public const float LootPerHeat = 0.1f, XpPerHeat = 0.1f;
        // walking to the nearest exit is no contract
        public const int KillsNeeded = 5;

        public const float ShellsHealth = 1.25f, EarsNoise = 1.4f, DryHealing = 0.6f, EliteTier = 0.25f, StormTime = 0.6f, SkinDamage = 1.2f;

        public static readonly ContractRule[] Rules =
        {
            new ContractRule(Shells, "Hard Shells", 1, "Every enemy has 25% more health."),
            new ContractRule(Ears, "Sharp Ears", 1, "Your shots and steps are heard much farther away."),
            new ContractRule(Dry, "Dry Bandages", 1, "Everything that heals you heals 40% less."),
            new ContractRule(Elite, "Elite Patrols", 2, "Many more veterans and champions in every squad."),
            new ContractRule(Storm, "Early Storm", 2, "The storm comes after 60% of the usual time."),
            new ContractRule(Skin, "Thin Skin", 2, "You take 20% more damage.")
        };

        public static ContractRule Find(string id) => System.Array.Find(Rules, r => r.Id == id);

        public static int HeatOf(IEnumerable<string> rules)
        {
            int heat = 0;
            if (rules != null)
                foreach (string id in rules)
                    heat += Find(id)?.Heat ?? 0;
            return heat;
        }

        // May the rule join the others, with this much heat open on the map?
        public static bool Fits(ICollection<string> chosen, ContractRule rule, int openHeat) =>
            !chosen.Contains(rule.Id) && chosen.Count < MaxRules && HeatOf(chosen) + rule.Heat <= Mathf.Min(openHeat, MaxHeat);

        // ----- the running raid -----

        static readonly HashSet<string> current = new HashSet<string>();

        // Set by RaidDeploy when the player leaves the camp. Null or empty: a normal raid.
        public static void Take(IEnumerable<string> rules)
        {
            current.Clear();
            if (rules != null)
                foreach (string id in rules)
                    if (Find(id) != null)
                        current.Add(id);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => current.Clear();

        static bool Counts => current.Count > 0 && !Cheats.ArenaSession.Active;
        public static bool Has(string rule) => Counts && current.Contains(rule);
        public static int Heat => Counts ? HeatOf(current) : 0;

        public static float EnemyHealth => Has(Shells) ? ShellsHealth : 1f;
        public static float Noise => Has(Ears) ? EarsNoise : 1f;
        public static float Healing => Has(Dry) ? DryHealing : 1f;
        public static float TierBonus => Has(Elite) ? EliteTier : 0f;
        public static float DamageTaken => Has(Skin) ? SkinDamage : 1f;

        public static RaidClockSettings Clock(RaidClockSettings settings)
        {
            if (!Has(Storm))
                return settings;
            RaidClockSettings shorter = settings.Copy();
            shorter.Minutes *= StormTime;
            return shorter;
        }

        // ----- the pay -----

        public static int Xp(int xp, int heat) => Mathf.RoundToInt(xp * (1f + XpPerHeat * heat));

        // Extra items for a container of min to max items, the rest by chance. Without heat no random number is drawn.
        public static int ExtraItems(int minItems, int maxItems, int heat, System.Random random)
        {
            if (heat <= 0)
                return 0;
            float bonus = (minItems + maxItems) * 0.5f * LootPerHeat * heat;
            int whole = Mathf.FloorToInt(bonus);
            return whole + (random.NextDouble() < bonus - whole ? 1 : 0);
        }

        // Once for every step of heat on a map.
        public static (int coins, int crystals) FirstClear(int heat) => (150 * heat, 1);

        // "+35% loot and XP": night and heat together, 0 for nothing.
        public static int BonusPercent(int heat, bool night) => Mathf.RoundToInt(100f * (LootPerHeat * heat + (night ? NightRaid.LootBonus : 0f)));
    }

    // The highest heat the player brought home from a map, in the save file.
    [System.Serializable]
    public sealed class SavedHeat
    {
        public string map;
        public int heat;
    }

    public sealed class ContractBook
    {
        readonly Dictionary<string, int> best = new Dictionary<string, int>();

        public int Best(string map) => best.TryGetValue(map, out int heat) ? heat : 0;
        // What may be chosen there: one step more than was managed.
        public int Open(string map) => Mathf.Min(Contract.MaxHeat, Best(map) + 1);

        // Returns true if this is a new best. A jump over a step cannot happen (Open).
        public bool Cleared(string map, int heat)
        {
            heat = Mathf.Min(heat, Contract.MaxHeat);
            if (string.IsNullOrEmpty(map) || heat <= Best(map))
                return false;
            best[map] = heat;
            return true;
        }

        public List<SavedHeat> ToSave()
        {
            var list = new List<SavedHeat>();
            foreach (KeyValuePair<string, int> pair in best)
                list.Add(new SavedHeat { map = pair.Key, heat = pair.Value });
            return list;
        }

        public void Restore(List<SavedHeat> saved)
        {
            best.Clear();
            if (saved != null)
                foreach (SavedHeat s in saved)
                    if (s != null)
                        Cleared(s.map, s.heat);
        }
    }
}
