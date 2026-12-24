using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class ContainerLootTests
    {
        static ItemDefinition Item(string name, Rarity rarity = Rarity.Common, int stack = 10) =>
            ItemDefinition.CreateRuntime(name, ItemCategory.Material, rarity, stack, id: name);

        static List<ItemStack> Three() => new List<ItemStack>
        {
            new ItemStack(Item("a"), 2), new ItemStack(Item("b", Rarity.Rare), 1), new ItemStack(Item("c", Rarity.Epic), 1)
        };

        [Test]
        public void Items_ShowUpOneByOne_EachAfterTheRevealTime()
        {
            var loot = ContainerLoot.FromStacks(Three());
            Assert.AreEqual(0, loot.AvailableCount);

            Assert.AreEqual(0, loot.Tick(0.9f, 1f), "0.9 s is not enough for the first");
            Assert.AreEqual(1, loot.Tick(0.2f, 1f));
            Assert.AreEqual(1, loot.AvailableCount);
            Assert.IsFalse(loot.Items[0].Hidden);
            Assert.IsTrue(loot.Items[1].Hidden);
        }

        [Test]
        public void ALongFrame_RevealsSeveralAtOnce_ButNeverMoreThanThereAre()
        {
            var loot = ContainerLoot.FromStacks(Three());
            Assert.AreEqual(3, loot.Tick(10f, 1f));
            Assert.IsTrue(loot.FullyRevealed);
            Assert.AreEqual(0, loot.Tick(1f, 1f));
        }

        [Test]
        public void Revealed_FiresWithTheEntry_InOrder()
        {
            var loot = ContainerLoot.FromStacks(Three());
            var order = new List<GridInventory.Entry>();
            loot.Revealed += order.Add;
            loot.Tick(3.1f, 1f);
            CollectionAssert.AreEqual(loot.Items, order);
        }

        [Test]
        public void ARevealTimeOfZero_IsClamped_SoItNeverLoopsForever()
        {
            var loot = ContainerLoot.FromStacks(Three());
            Assert.DoesNotThrow(() => loot.Tick(1f, 0f));
            Assert.AreEqual(3, loot.Items.Count);
        }

        [Test]
        public void Take_MovesOnlyRevealedItems()
        {
            var loot = ContainerLoot.FromStacks(Three());
            var bag = new GridInventory(4, 2);
            Assert.IsFalse(loot.Take(loot.Items[0], bag), "not revealed yet");
            Assert.AreEqual(0, bag.UsedSlots);

            loot.Tick(1f, 1f);
            Assert.IsTrue(loot.Take(loot.Items[0], bag));
            Assert.AreEqual(1, bag.UsedSlots);
            Assert.IsFalse(loot.Take(loot.Items[0], bag), "cannot take twice");
        }

        [Test]
        public void Take_WithAFullBackpack_LeavesTheItemInTheContainer()
        {
            var filler = Item("filler", stack: 1);
            var bag = new GridInventory(1, 1);
            bag.Add(filler, 1);

            var loot = ContainerLoot.FromStacks(Three());
            loot.Tick(1f, 1f);
            Assert.IsFalse(loot.Take(loot.Items[0], bag));
            Assert.IsTrue(loot.Grid.Contains(loot.Items[0]), "still there");
            Assert.AreEqual(1, loot.AvailableCount);
        }

        [Test]
        public void Take_PartialFit_KeepsTheRestInTheContainer()
        {
            var stackable = Item("ammo", stack: 5);
            var bag = new GridInventory(1, 1);
            bag.Add(stackable, 3);

            var loot = ContainerLoot.FromStacks(new[] { new ItemStack(stackable, 4) });
            loot.Tick(1f, 1f);
            Assert.IsFalse(loot.Take(loot.Items[0], bag), "only 2 fit");
            Assert.AreEqual(5, bag.CountOf(stackable));
            Assert.AreEqual(2, loot.Items[0].Count);
            Assert.IsTrue(loot.Grid.Contains(loot.Items[0]));
        }

        [Test]
        public void TakeAll_TakesEverythingThatIsShownAndFits()
        {
            var loot = ContainerLoot.FromStacks(Three());
            var bag = new GridInventory(4, 2);
            loot.Tick(2.1f, 1f);                       // two of three shown
            Assert.AreEqual(2, loot.TakeAll(bag));
            Assert.IsFalse(loot.IsEmpty, "the third is still hidden");

            loot.Tick(1f, 1f);
            Assert.AreEqual(1, loot.TakeAll(bag));
            Assert.IsTrue(loot.IsEmpty);
        }

        [Test]
        public void Roll_GivesBetweenMinAndMaxItems_AndNeverAnEmptyContainer()
        {
            var table = LootTable.CreateRuntime(new[]
            {
                new LootEntry { item = Item("x"), weight = 1f, minCount = 1, maxCount = 2 },
                new LootEntry { item = Item("y"), weight = 2f, minCount = 1, maxCount = 1 }
            }, 0, 1);

            for (int seed = 0; seed < 60; seed++)
            {
                ContainerLoot loot = ContainerLoot.Roll(table, 2, 5, new System.Random(seed));
                Assert.GreaterOrEqual(loot.Items.Count, 2, "seed " + seed);
                Assert.LessOrEqual(loot.Items.Count, 5, "seed " + seed);
            }
        }

        [Test]
        public void Roll_GuaranteedEntries_ComeOnTopOfTheTable()
        {
            var gun = Item("gun", stack: 1);
            var never = Item("never", stack: 1);
            var guaranteed = new[]
            {
                new LootEntry { item = gun, weight = 1f, minCount = 1, maxCount = 1 },
                new LootEntry { item = never, weight = 0f, minCount = 1, maxCount = 1 }
            };

            ContainerLoot loot = ContainerLoot.Roll(null, 0, 0, new System.Random(3), guaranteed);
            Assert.AreEqual(1, loot.Items.Count);
            Assert.AreSame(gun, loot.Items[0].Item);
        }

        [Test]
        public void Roll_WithoutATable_IsEmptyButSafe()
        {
            ContainerLoot loot = ContainerLoot.Roll(null, 2, 4, new System.Random(1));
            Assert.AreEqual(0, loot.Items.Count);
            Assert.IsTrue(loot.IsEmpty);
            Assert.IsTrue(loot.FullyRevealed);
        }

        static LootTable OneOf(ItemDefinition item) =>
            LootTable.CreateRuntime(new[] { new LootEntry { item = item, weight = 1f, minCount = 1, maxCount = 1 } }, 1, 1);

        [Test]
        public void Roll_BonusTable_AddsBetweenMinAndMaxItems_OnTopOfTheNormalRoll()
        {
            var common = Item("common", stack: 1);
            var epic = Item("epic", Rarity.Epic, stack: 1);
            for (int seed = 0; seed < 40; seed++)
            {
                ContainerLoot loot = ContainerLoot.Roll(OneOf(common), 2, 2, new System.Random(seed), null,
                    new LootBonus(OneOf(epic), 1, 2));
                int bonus = 0;
                foreach (GridInventory.Entry e in loot.Items)
                    if (e.Item == epic)
                        bonus++;
                Assert.AreEqual(2, loot.Items.Count - bonus, "seed " + seed);
                Assert.That(bonus, Is.InRange(1, 2), "seed " + seed);
            }
        }

        [Test]
        public void Roll_WithoutBonus_IsTheSameAsBefore()
        {
            var table = LootTable.CreateRuntime(new[]
            {
                new LootEntry { item = Item("x"), weight = 1f, minCount = 1, maxCount = 3 },
                new LootEntry { item = Item("y"), weight = 2f, minCount = 1, maxCount = 1 }
            }, 1, 2);

            for (int seed = 0; seed < 20; seed++)
            {
                ContainerLoot plain = ContainerLoot.Roll(table, 2, 4, new System.Random(seed));
                ContainerLoot none = ContainerLoot.Roll(table, 2, 4, new System.Random(seed), null, default);
                Assert.AreEqual(plain.Items.Count, none.Items.Count);
                for (int i = 0; i < plain.Items.Count; i++)
                {
                    Assert.AreSame(plain.Items[i].Item, none.Items[i].Item);
                    Assert.AreEqual(plain.Items[i].Count, none.Items[i].Count);
                }
            }
        }
    }

    public class PlayerSkillsTests
    {
        [Test]
        public void StartsAtLevelOne_WithNoBonus()
        {
            var skills = new PlayerSkills();
            Assert.AreEqual(1, skills.SearchingLevel);
            Assert.AreEqual(1f, skills.SearchTimeMultiplier, 0.0001f);
        }

        [Test]
        public void XP_LevelsUp_AndSpeedsSearchingUp()
        {
            var skills = new PlayerSkills();
            int gained = skills.AddSearchingXp(PlayerSkills.XpForLevel(Skill.Searching, 1));
            Assert.AreEqual(1, gained);
            Assert.AreEqual(2, skills.SearchingLevel);
            Assert.AreEqual(1f - PlayerSkills.SpeedBonusPerLevel, skills.SearchTimeMultiplier, 0.0001f);
            Assert.AreEqual(0, skills.SearchingXpInLevel);
        }

        [Test]
        public void ABigXpGain_CanSkipSeveralLevels()
        {
            var skills = new PlayerSkills();
            int need = PlayerSkills.XpForLevel(Skill.Searching, 1) + PlayerSkills.XpForLevel(Skill.Searching, 2) + PlayerSkills.XpForLevel(Skill.Searching, 3) + 5;
            Assert.AreEqual(3, skills.AddSearchingXp(need));
            Assert.AreEqual(4, skills.SearchingLevel);
            Assert.AreEqual(5, skills.SearchingXpInLevel);
        }

        [Test]
        public void MaxLevel_StopsAndTheTimeNeverDropsBelowTheMinimum()
        {
            var skills = new PlayerSkills();
            skills.AddSearchingXp(1_000_000);
            Assert.AreEqual(PlayerSkills.MaxLevel, skills.SearchingLevel);
            Assert.IsTrue(skills.SearchingMaxed);
            Assert.GreaterOrEqual(skills.SearchTimeMultiplier, PlayerSkills.MinTimeMultiplier);
            Assert.AreEqual(1f, skills.SearchingProgress);
            Assert.AreEqual(0, skills.AddSearchingXp(50), "no gain when maxed");
        }

        [Test]
        public void RarerFinds_GiveMoreXp()
        {
            Assert.Greater(PlayerSkills.XpForFind(Rarity.Rare), PlayerSkills.XpForFind(Rarity.Common));
            Assert.Greater(PlayerSkills.XpForFind(Rarity.Unique), PlayerSkills.XpForFind(Rarity.Legendary));
        }

        [Test]
        public void NegativeOrZeroXp_IsIgnored_AndRestoreKeepsTheValue()
        {
            var skills = new PlayerSkills();
            Assert.AreEqual(0, skills.AddSearchingXp(-20));
            Assert.AreEqual(0, skills.SearchingTotalXp);

            int second = PlayerSkills.XpForLevel(Skill.Searching, 1);
            skills.RestoreSearching(second);
            Assert.AreEqual(second, skills.SearchingTotalXp);
            Assert.AreEqual(2, skills.SearchingLevel);
        }
    }
}
