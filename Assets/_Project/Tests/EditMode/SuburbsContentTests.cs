using System.Linq;
using Dustline.Loot;
using NUnit.Framework;
using UnityEditor;

namespace Dustline.Tests
{
    // Data made by Dustline > Build Combat Content for the suburbs: loot tiers and the boss.
    public class SuburbsContentTests
    {
        const string TableFolder = "Assets/_Project/ScriptableObjects/LootTables";

        static LootEntry[] Entries(LootTable table)
        {
            var so = new SerializedObject(table);
            var list = so.FindProperty("entries");
            return Enumerable.Range(0, list.arraySize).Select(i =>
            {
                var p = list.GetArrayElementAtIndex(i);
                return new LootEntry { item = (ItemDefinition)p.FindPropertyRelative("item").objectReferenceValue, weight = p.FindPropertyRelative("weight").floatValue };
            }).ToArray();
        }

        [TestCase(1, Rarity.Uncommon, Rarity.Rare)]
        [TestCase(2, Rarity.Rare, Rarity.Epic)]
        [TestCase(3, Rarity.Epic, Rarity.Legendary)]
        public void TierTables_HoldOnlyTheirRarities(int tier, Rarity lowest, Rarity highest)
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>($"{TableFolder}/Loot_Tier{tier}.asset");
            Assert.IsNotNull(table, "run Dustline > Build Combat Content");
            LootEntry[] entries = Entries(table);
            Assert.GreaterOrEqual(entries.Length, 3);
            foreach (LootEntry e in entries)
            {
                Assert.IsNotNull(e.item);
                Assert.That((int)e.item.Rarity, Is.InRange((int)lowest, (int)highest), e.item.Id);
                Assert.Greater(e.weight, 0f);
            }
        }
    }
}
