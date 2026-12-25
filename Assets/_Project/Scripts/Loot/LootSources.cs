using System;
using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Loot
{
    // Where an item is found, for the info card in the camp. The asset (Resources/LootSources.asset) only lists the crates and
    // bodies there are; what lies in them is read from their real loot tables, so the text is right after every change of them.
    public class LootSources : ScriptableObject
    {
        [Serializable]
        public struct Place
        {
            public ContainerDefinition container;
            // ids of the raid maps, separated by commas, if it only stands on a few of them. Empty = everywhere.
            public string maps;
        }

        [SerializeField] Place[] places = Array.Empty<Place>();

        const int Shown = 3;
        // a place that holds it much less often than the best one is not worth a mention
        const float WorthNaming = 0.3f;

        public IReadOnlyList<Place> Places => places;

        public static LootSources Load() => Resources.Load<LootSources>("LootSources");

        public static LootSources CreateRuntime(params Place[] places)
        {
            var sources = CreateInstance<LootSources>();
            sources.places = places;
            return sources;
        }

        // How many stacks of the item one container of this kind holds on average, before the map thins them out.
        public static float Expected(ContainerDefinition container, ItemDefinition item)
        {
            if (container == null || item == null)
                return 0f;

            float sum = Share(container.Table, item) * (container.MinItems + container.MaxItems) * 0.5f;
            LootBonus bonus = container.Bonus;
            if (bonus.Active)
                sum += Share(bonus.Table, item) * (bonus.Min + bonus.Max) * 0.5f;
            foreach (LootEntry entry in container.Guaranteed)
                if (entry.item == item)
                    sum += Mathf.Clamp01(entry.weight);
            return container.Trophy == item ? sum + 1f : sum;
        }

        static float Share(LootTable table, ItemDefinition item)
        {
            if (table == null)
                return 0f;

            float all = 0f, own = 0f;
            foreach (LootEntry entry in table.Entries)
            {
                if (entry.item == null || entry.weight <= 0f)
                    continue;
                all += entry.weight;
                if (entry.item == item)
                    own += entry.weight;
            }

            return all > 0f ? own / all : 0f;
        }

        // "Tool Cabinet (Industrial), Toolbox, Duffel Bag": the places that hold it most often. Bosses are named only for what
        // nothing else holds. Empty if none of them has it.
        public string Where(ItemDefinition item)
        {
            var common = new List<(float amount, string name)>();
            var local = new List<(float amount, string name)>();
            var bosses = new List<(float amount, string name)>();
            foreach (Place place in places)
            {
                float amount = Expected(place.container, item);
                if (amount <= 0f)
                    continue;
                if (place.container.Trophy != null)
                    bosses.Add((amount, place.container.DisplayName));
                else if (!string.IsNullOrEmpty(place.maps))
                    local.Add((amount, $"{NameOf(place.container)} ({MapNames(place.maps)})"));
                else
                    common.Add((amount, NameOf(place.container)));
            }

            // a place of a few maps only if it is better than what stands everywhere, and then it comes first
            local.RemoveAll(l => common.Exists(c => c.amount >= l.amount));
            List<string> names = Best(local, common.Count == 0 ? Shown : 1);
            names.AddRange(Best(common, Shown - names.Count));
            if (names.Count == 0)
                names = Best(bosses, Shown);
            return string.Join(", ", names);
        }

        static List<string> Best(List<(float amount, string name)> found, int most)
        {
            found.Sort((a, b) => a.amount != b.amount ? b.amount.CompareTo(a.amount) : string.CompareOrdinal(a.name, b.name));
            var names = new List<string>();
            foreach (var (amount, name) in found)
                if (names.Count < most && amount >= found[0].amount * WorthNaming)
                    names.Add(name);
            return names;
        }

        // "Toolbox", "Raider bodies"
        static string NameOf(ContainerDefinition container) =>
            container.Id.StartsWith("corpse", StringComparison.Ordinal) ? container.DisplayName + " bodies" : container.DisplayName;

        static string MapNames(string ids)
        {
            var names = new List<string>();
            foreach (string id in ids.Split(','))
            {
                RaidMap map = Array.Find(RaidMaps.All, m => m.Id == id.Trim());
                if (map != null)
                    names.Add(map.Short);
            }

            return string.Join(", ", names);
        }

        // The first map (by player level) whose loot has this rarity at all, null if that is every map (Economy.LootLevels).
        public static RaidMap FirstMap(ItemDefinition item)
        {
            if (item == null || !LootLevels.Graded(item))
                return null;

            RaidMap first = null, start = null;
            foreach (RaidMap map in RaidMaps.All)
            {
                if (!map.Available)
                    continue;
                if (start == null || map.UnlockLevel < start.UnlockLevel)
                    start = map;
                if (LootLevels.For(map).Allows(item.Rarity) && (first == null || map.UnlockLevel < first.UnlockLevel))
                    first = map;
            }

            return first == start ? null : first;
        }
    }
}
