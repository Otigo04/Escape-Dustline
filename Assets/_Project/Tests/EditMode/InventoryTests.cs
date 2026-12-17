using Dustline.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class InventoryTests
    {
        ItemDefinition scrap;   // stackable, 5 per slot
        ItemDefinition watch;   // single item per slot
        ItemDefinition metal;

        [SetUp]
        public void SetUp()
        {
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 5);
            watch = ItemDefinition.CreateRuntime("Old Watch", ItemCategory.Valuable, Rarity.Rare, 1);
            metal = ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Uncommon, 5);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(scrap);
            Object.DestroyImmediate(watch);
            Object.DestroyImmediate(metal);
        }

        [Test]
        public void Add_StacksUpToMaxStackThenUsesNextSlot()
        {
            var inventory = new Inventory(8);

            int leftover = inventory.Add(scrap, 7);

            Assert.AreEqual(0, leftover);
            Assert.AreEqual(2, inventory.UsedSlots);
            Assert.AreEqual(5, inventory.GetSlot(0).Count);
            Assert.AreEqual(2, inventory.GetSlot(1).Count);
            Assert.AreEqual(7, inventory.CountOf(scrap));
        }

        [Test]
        public void Add_FillsExistingStackBeforeOpeningNewSlot()
        {
            var inventory = new Inventory(8);
            inventory.Add(scrap, 3);

            inventory.Add(scrap, 2);

            Assert.AreEqual(1, inventory.UsedSlots);
            Assert.AreEqual(5, inventory.GetSlot(0).Count);
        }

        [Test]
        public void Add_WhenFull_ReturnsLeftoverAndDoesNotChange()
        {
            var inventory = new Inventory(2);
            inventory.Add(watch, 2);
            int changed = 0;
            inventory.Changed += () => changed++;

            int leftover = inventory.Add(watch, 1);

            Assert.AreEqual(1, leftover);
            Assert.AreEqual(2, inventory.UsedSlots);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void Add_PartialFit_ReturnsRemainder()
        {
            var inventory = new Inventory(1);

            int leftover = inventory.Add(scrap, 8);

            Assert.AreEqual(3, leftover);
            Assert.AreEqual(5, inventory.CountOf(scrap));
        }

        [Test]
        public void Add_DifferentItemsDoNotMerge()
        {
            var inventory = new Inventory(8);

            inventory.Add(scrap, 1);
            inventory.Add(metal, 1);

            Assert.AreEqual(2, inventory.UsedSlots);
        }

        [Test]
        public void Add_NullOrNonPositive_DoesNothing()
        {
            var inventory = new Inventory(8);

            Assert.AreEqual(3, inventory.Add(null, 3));
            Assert.AreEqual(0, inventory.Add(scrap, 0));
            Assert.AreEqual(0, inventory.Add(scrap, -2));
            Assert.AreEqual(0, inventory.UsedSlots);
        }

        [Test]
        public void Add_FiresChangedOnceOnSuccess()
        {
            var inventory = new Inventory(8);
            int changed = 0;
            inventory.Changed += () => changed++;

            inventory.Add(scrap, 12);

            Assert.AreEqual(1, changed);
        }

        [Test]
        public void CanFit_ChecksFreeRoomIncludingStackSpace()
        {
            var inventory = new Inventory(2);
            inventory.Add(scrap, 3);   // slot 0: 3/5, slot 1 empty

            Assert.IsTrue(inventory.CanFit(scrap, 7));    // 2 + 5
            Assert.IsFalse(inventory.CanFit(scrap, 8));
            Assert.IsTrue(inventory.CanFit(watch, 1));
            Assert.IsFalse(inventory.CanFit(watch, 2));   // only one empty slot left
        }

        [Test]
        public void TakeAll_ReturnsStacksAndEmptiesInventory()
        {
            var inventory = new Inventory(8);
            inventory.Add(scrap, 7);
            inventory.Add(watch, 1);
            int changed = 0;
            inventory.Changed += () => changed++;

            var taken = inventory.TakeAll();

            Assert.AreEqual(3, taken.Count);
            Assert.AreEqual(0, inventory.UsedSlots);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void TakeAll_OnEmpty_FiresNothing()
        {
            var inventory = new Inventory(8);
            int changed = 0;
            inventory.Changed += () => changed++;

            Assert.AreEqual(0, inventory.TakeAll().Count);
            Assert.AreEqual(0, changed);
        }

        [Test]
        public void Remove_TakesFromLastStacksFirstAndReportsRemoved()
        {
            var inventory = new Inventory(4);
            inventory.Add(scrap, 7);   // 5 + 2

            int removed = inventory.Remove(scrap, 3);

            Assert.AreEqual(3, removed);
            Assert.AreEqual(4, inventory.CountOf(scrap));
            Assert.AreEqual(1, inventory.UsedSlots);   // the 2-stack is gone, 1 more came from the 5-stack
            Assert.AreEqual(4, inventory.GetSlot(0).Count);
        }

        [Test]
        public void Remove_MoreThanOwned_RemovesOnlyWhatExists()
        {
            var inventory = new Inventory(4);
            inventory.Add(scrap, 4);

            Assert.AreEqual(4, inventory.Remove(scrap, 10));
            Assert.AreEqual(0, inventory.UsedSlots);
        }

        [Test]
        public void Remove_UnknownItemOrNonPositive_DoesNothingAndFiresNothing()
        {
            var inventory = new Inventory(4);
            inventory.Add(scrap, 4);
            int changed = 0;
            inventory.Changed += () => changed++;

            Assert.AreEqual(0, inventory.Remove(watch, 1));
            Assert.AreEqual(0, inventory.Remove(scrap, 0));
            Assert.AreEqual(0, inventory.Remove(null, 1));
            Assert.AreEqual(0, changed);
            Assert.AreEqual(4, inventory.CountOf(scrap));
        }

        [Test]
        public void Remove_FiresChangedOnce()
        {
            var inventory = new Inventory(4);
            inventory.Add(scrap, 9);
            int changed = 0;
            inventory.Changed += () => changed++;

            inventory.Remove(scrap, 6);

            Assert.AreEqual(1, changed);
        }
    }
}
