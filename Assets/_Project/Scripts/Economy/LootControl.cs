using System;
using System.Collections.Generic;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Economy
{
    // Everything that can be searched belongs to exactly one of these.
    public enum LootGroup { Crates, Locked, Event, Bodies, Home, Bosses }

    // The knobs of one group or one kind of container. All at their start value: nothing changes.
    [Serializable]
    public sealed class LootTuning
    {
        [Range(0f, 2f), Tooltip("Zusätzliche Dinge. 0,25 = jede vierte Kiste hat eins mehr, 1 = immer eins mehr.")]
        public float more;
        [Range(0.2f, 3f), Tooltip("Wie voll. 1,1 = 10 % öfter liegt ein gewürfeltes Ding wirklich drin. Bosse verlieren nie etwas.")]
        public float fill = 1f;
        [Range(0f, 3f), Tooltip("Glück. 1,1 = gute Dinge bleiben 10 % öfter gut. Was es auf einer Karte nicht gibt, kommt auch damit nicht.")]
        public float luck = 1f;
        [Header("Wie oft jede Seltenheit gezogen wird (1 = normal)")]
        [Range(0f, 5f)] public float common = 1f;
        [Range(0f, 5f)] public float uncommon = 1f;
        [Range(0f, 5f)] public float rare = 1f;
        [Range(0f, 5f)] public float epic = 1f;
        [Range(0f, 5f)] public float legendary = 1f;
        [Range(0f, 5f)] public float unique = 1f;

        public float Of(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return common;
                case Rarity.Uncommon: return uncommon;
                case Rarity.Rare: return rare;
                case Rarity.Epic: return epic;
                case Rarity.Legendary: return legendary;
                default: return unique;
            }
        }
    }

    // What counts for one container: its group and its kind together.
    public sealed class LootOdds
    {
        public readonly float More, Fill, Luck;
        // by Rarity; null: all as in the table
        public readonly float[] Rarities;

        public LootOdds(LootTuning group, LootTuning kind)
        {
            More = Sum(group, kind);
            Fill = (group?.fill ?? 1f) * (kind?.fill ?? 1f);
            Luck = (group?.luck ?? 1f) * (kind?.luck ?? 1f);
            var all = new float[6];
            bool changed = false;
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = (group?.Of((Rarity)i) ?? 1f) * (kind?.Of((Rarity)i) ?? 1f);
                changed |= !Mathf.Approximately(all[i], 1f);
            }
            Rarities = changed ? all : null;
        }

        static float Sum(LootTuning a, LootTuning b) => Mathf.Max(0f, (a?.more ?? 0f) + (b?.more ?? 0f));

        // 1.25: one, and a second one in a quarter of all cases.
        public int Extra(System.Random random)
        {
            int whole = Mathf.FloorToInt(More);
            float rest = More - whole;
            return whole + (rest > 0f && random.NextDouble() < rest ? 1 : 0);
        }
    }

    // The control panel for loot (Dustline > Loot Control): how full and how good crates, bodies, bosses and event crates are.
    // It works on top of the loot tables and the level of the map (LootLevels), so no builder ever overwrites it, and a change
    // counts from the next crate on, also in play mode.
    [CreateAssetMenu(menuName = "Dustline/Loot Control", fileName = "LootControl")]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LootControl : ScriptableObject
    {
        [Serializable]
        public sealed class Kind
        {
            public ContainerDefinition container;
            public LootTuning tuning = new LootTuning();
        }

        [SerializeField, Range(0, 100), Tooltip("So viel Prozent mehr XP gibt alles: Raids, Quests und Tagesaufgaben.")] int extraXpPercent;
        [Header("Gruppen")]
        [SerializeField, Tooltip("Normale Kisten")] LootTuning crates = new LootTuning();
        [SerializeField, Tooltip("Kisten in Schlüsselräumen")] LootTuning locked = new LootTuning();
        [SerializeField, Tooltip("Kisten aus Events und gerufene Abwürfe")] LootTuning events = new LootTuning();
        [SerializeField, Tooltip("Gefallene Gegner")] LootTuning bodies = new LootTuning();
        [SerializeField, Tooltip("Gegner, die in Häusern wohnen")] LootTuning home = new LootTuning();
        [SerializeField, Tooltip("Bosse")] LootTuning bosses = new LootTuning();
        [Header("Einzelne Arten, zusätzlich zur Gruppe")]
        [SerializeField] List<Kind> kinds = new List<Kind>();

        static LootControl current;

        public static LootControl Current => current != null ? current : current = Resources.Load<LootControl>("LootControl");

        public int ExtraXpPercent => extraXpPercent;
        public IReadOnlyList<Kind> Kinds => kinds;

        public LootTuning Of(LootGroup group)
        {
            switch (group)
            {
                case LootGroup.Locked: return locked;
                case LootGroup.Event: return events;
                case LootGroup.Bodies: return bodies;
                case LootGroup.Home: return home;
                case LootGroup.Bosses: return bosses;
                default: return crates;
            }
        }

        public LootTuning Of(ContainerDefinition container)
        {
            foreach (Kind kind in kinds)
                if (kind.container != null && kind.container == container)
                    return kind.tuning;
            return null;
        }

        public static bool IsBody(ContainerDefinition box) => box.name.StartsWith("Container_Corpse", System.StringComparison.Ordinal);

        // The containers of a tab. Events copy these two (Raid.EventLoot), but can also raise what stands near.
        public static bool Belongs(ContainerDefinition box, LootGroup group)
        {
            switch (group)
            {
                case LootGroup.Bosses: return box.Trophy != null;
                case LootGroup.Bodies: return IsBody(box) && box.Trophy == null;
                case LootGroup.Home: return IsBody(box) && box.Trophy == null && !box.name.Contains("Wolf");
                case LootGroup.Event: return box.Id == Raid.EventLoot.Crate || box.Id == Raid.EventLoot.Weapons;
                default: return !IsBody(box);
            }
        }

        public static LootGroup GroupOf(LootSource source, bool fromEvent)
        {
            switch (source)
            {
                case LootSource.Boss: return LootGroup.Bosses;
                case LootSource.Body: return LootGroup.Bodies;
                case LootSource.Home: return LootGroup.Home;
                case LootSource.Locked: return LootGroup.Locked;
                default: return fromEvent ? LootGroup.Event : LootGroup.Crates;
            }
        }

        public LootOdds Odds(ContainerDefinition container, LootSource source, bool fromEvent) =>
            new LootOdds(Of(GroupOf(source, fromEvent)), Of(container));

        // Null without the file: everything as in the tables.
        public static LootOdds OddsFor(ContainerDefinition container, LootSource source, bool fromEvent = false) =>
            Current != null ? Current.Odds(container, source, fromEvent) : null;
    }
}
