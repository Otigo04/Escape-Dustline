using System.Linq;
using Dustline.Enemies;
using Dustline.Loot;
using UnityEngine;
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
            Assert.IsNotNull(table, "run Dustline > Build Suburbs Content");
            LootEntry[] entries = Entries(table);
            Assert.GreaterOrEqual(entries.Length, 3);
            foreach (LootEntry e in entries)
            {
                Assert.IsNotNull(e.item);
                Assert.That((int)e.item.Rarity, Is.InRange((int)lowest, (int)highest), e.item.Id);
                Assert.Greater(e.weight, 0f);
            }
        }

        [Test]
        public void TheBlockCaptain_IsABoss_WithItsOwnGunAndBody()
        {
            var captain = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/ScriptableObjects/Enemies/Enemy_Captain.asset");
            Assert.IsNotNull(captain, "run Dustline > Build Suburbs Content");
            Assert.AreEqual(EnemyRank.Boss, captain.Rank);
            Assert.GreaterOrEqual(captain.MaxHealth, 600f);
            Assert.AreEqual("Weapon_CaptainRifle", captain.Weapon.name);
            Assert.AreEqual(3, captain.Weapon.BurstCount);
            Assert.IsNotNull(captain.Grenade);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemies/Enemy_Captain.prefab");
            Assert.IsNotNull(prefab);
            Assert.AreSame(captain, prefab.GetComponent<RangedEnemy>().Definition);
        }

        [Test]
        public void TheCaptainsBody_GivesAtLeastOneEpic()
        {
            var captain = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/ScriptableObjects/Enemies/Enemy_Captain.asset");
            LootBonus bonus = captain.Corpse.Bonus;
            Assert.IsTrue(bonus.Active);
            Assert.AreEqual("Loot_Tier3", bonus.Table.name);
            Assert.GreaterOrEqual(bonus.Min, 1);

            // every roll of the body holds an item of tier 4 (epic) or better
            for (int seed = 0; seed < 30; seed++)
            {
                ContainerLoot loot = ContainerLoot.Roll(captain.Corpse.Table, captain.Corpse.MinItems, captain.Corpse.MaxItems,
                    new System.Random(seed), captain.Corpse.Guaranteed, bonus);
                Assert.IsTrue(loot.Items.Any(e => e.Item.Rarity >= Rarity.Epic), "seed " + seed);
            }
        }
    }
}
