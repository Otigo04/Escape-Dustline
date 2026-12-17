using System.Collections.Generic;
using Dustline.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class LootTableTests
    {
        ItemDefinition common;
        ItemDefinition rare;
        LootTable table;

        [SetUp]
        public void SetUp()
        {
            common = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 10);
            rare = ItemDefinition.CreateRuntime("Old Watch", ItemCategory.Valuable, Rarity.Rare, 1);
            table = LootTable.CreateRuntime(new[]
            {
                new LootEntry { item = common, weight = 3f, minCount = 1, maxCount = 4 },
                new LootEntry { item = rare, weight = 1f, minCount = 1, maxCount = 1 }
            }, 1, 2);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(table);
            Object.DestroyImmediate(common);
            Object.DestroyImmediate(rare);
        }

        [Test]
        public void TryPick_LowSelector_PicksFirstEntry()
        {
            Assert.IsTrue(table.TryPick(0f, 0f, out ItemStack stack));
            Assert.AreSame(common, stack.Item);
        }

        [Test]
        public void TryPick_SelectorRespectsWeights()
        {
            // Weights 3 and 1: the first entry covers [0, 0.75), the second [0.75, 1].
            table.TryPick(0.74f, 0f, out ItemStack first);
            table.TryPick(0.76f, 0f, out ItemStack second);
            table.TryPick(1f, 0f, out ItemStack last);

            Assert.AreSame(common, first.Item);
            Assert.AreSame(rare, second.Item);
            Assert.AreSame(rare, last.Item);
        }

        [Test]
        public void TryPick_CountStaysInsideRange()
        {
            table.TryPick(0f, 0f, out ItemStack min);
            table.TryPick(0f, 1f, out ItemStack max);
            table.TryPick(0f, 0.5f, out ItemStack mid);

            Assert.AreEqual(1, min.Count);
            Assert.AreEqual(4, max.Count);
            Assert.That(mid.Count, Is.InRange(1, 4));
        }

        [Test]
        public void TryPick_IgnoresInvalidEntries()
        {
            var onlyInvalid = LootTable.CreateRuntime(new[]
            {
                new LootEntry { item = null, weight = 5f, minCount = 1, maxCount = 1 },
                new LootEntry { item = common, weight = 0f, minCount = 1, maxCount = 1 }
            }, 1, 1);

            Assert.IsFalse(onlyInvalid.TryPick(0.5f, 0.5f, out _));

            Object.DestroyImmediate(onlyInvalid);
        }

        [Test]
        public void Roll_ProducesRollCountWithinBounds()
        {
            var random = new System.Random(1234);

            for (int run = 0; run < 50; run++)
            {
                var results = new List<ItemStack>();
                table.Roll(random, results);

                Assert.That(results.Count, Is.InRange(1, 2));
                foreach (ItemStack stack in results)
                {
                    Assert.IsNotNull(stack.Item);
                    Assert.That(stack.Count, Is.InRange(1, 4));
                }
            }
        }

        [Test]
        public void Roll_EmptyTable_GivesNothing()
        {
            var empty = LootTable.CreateRuntime(new LootEntry[0], 1, 2);
            var results = new List<ItemStack>();

            empty.Roll(new System.Random(1), results);

            Assert.AreEqual(0, results.Count);
            Object.DestroyImmediate(empty);
        }
    }
}
