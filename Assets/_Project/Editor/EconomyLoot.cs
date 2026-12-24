using System.Collections.Generic;
using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using UnityEditor;

namespace Dustline.EditorTools
{
    // Mixes the economy's goods into the container and body loot tables (EconomyContent.Loot) and gives the boss bodies
    // their trophies, and adds the gear of EconomyContent.GearLoot, WearLoot, GadgetPlan.Loot and BlueprintPlan.Loot (if their builders made it). Safe to run again: it first takes out its own entries. Loot_Tier1-3 are left alone, the combat
    // builder fills them by rarity. Build Combat Content and Build Suburbs Content call it at the end.
    public static class EconomyLoot
    {
        const string ItemFolder = "Assets/_Project/ScriptableObjects/Items";
        const string ContainerFolder = "Assets/_Project/ScriptableObjects/Containers";

        // Returns how many tables changed. Does not save; the caller does.
        public static int Apply()
        {
            // the guns of weapon pack 2 first: the goods take their share of what is in a table
            WeaponPack2Builder.AddLoot();
            var own = new HashSet<string>(EconomyContent.Items.Select(i => i.Id));
            var goods = new List<ItemDefinition>();
            var gearIds = new HashSet<string>(EconomyContent.Gear.Concat(EconomyContent.WearAndSupplies).Concat(GadgetPlan.Items).Concat(BlueprintPlan.Items).Select(i => i.Id));
            var gear = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && own.Contains(item.Id))
                    goods.Add(item);
                if (item != null && gearIds.Contains(item.Id))
                    gear[item.Id] = item;
            }
            goods.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

            int changed = 0;
            foreach (EconomyContent.Share share in EconomyContent.Loot)
            {
                var table = AssetDatabase.LoadAssetAtPath<LootTable>($"{ContainerFolder}/{share.Table}.asset");
                if (table == null)
                    continue;

                var additions = EconomyContent.GearLoot.Concat(EconomyContent.WearLoot).Concat(GadgetPlan.Loot).Concat(BlueprintPlan.Loot).Where(g => g.table == share.Table && gear.ContainsKey(g.item)).Select(g => (gear[g.item], g.percent)).ToList();
                LootEntry[] entries = LootShares.Mix(LootShares.WithGear(table.Entries, own, gearIds, additions), own, goods, share);
                var so = new SerializedObject(table);
                SerializedProperty list = so.FindProperty("entries");
                list.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    SerializedProperty p = list.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("item").objectReferenceValue = entries[i].item;
                    p.FindPropertyRelative("weight").floatValue = entries[i].weight;
                    p.FindPropertyRelative("minCount").intValue = entries[i].minCount;
                    p.FindPropertyRelative("maxCount").intValue = entries[i].maxCount;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(table);
                changed++;
            }

            foreach (var (corpse, trophyId) in EconomyContent.Trophies)
            {
                var body = AssetDatabase.LoadAssetAtPath<ContainerDefinition>($"{ContainerFolder}/{corpse}.asset");
                ItemDefinition trophy = goods.FirstOrDefault(i => i.Id == trophyId);
                if (body == null || trophy == null)
                    continue;
                var so = new SerializedObject(body);
                so.FindProperty("trophy").objectReferenceValue = trophy;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(body);
            }

            return changed;
        }
    }
}
