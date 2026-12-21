using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Player;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What the heal button uses: the player's choice, and what it falls back to.
    public class HealSelectionTests
    {
        readonly List<ItemDefinition> made = new List<ItemDefinition>();
        ItemDefinition bar, bandage, medkit, scrap;
        GridInventory grid;

        ItemDefinition Item(string name, int heal, ItemCategory category = ItemCategory.Consumable)
        {
            var item = ItemDefinition.CreateRuntime(name, category, Rarity.Common, 5, id: name, healAmount: heal);
            made.Add(item);
            return item;
        }

        [SetUp]
        public void SetUp()
        {
            bar = Item("bar", 15);
            bandage = Item("bandage", 25);
            medkit = Item("medkit", 70);
            scrap = Item("scrap", 0, ItemCategory.Material);
            grid = new GridInventory(6, 6);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in made)
                Object.DestroyImmediate(item);
            made.Clear();
        }

        [Test]
        public void WithoutAChoice_TakesTheSmallestThatCovers()
        {
            grid.Add(medkit, 1);
            grid.Add(bandage, 1);
            grid.Add(bar, 1);
            var selection = new HealSelection();
            Assert.AreSame(bar, selection.Current(grid, 10f).Item);
            Assert.AreSame(bandage, selection.Current(grid, 20f).Item);
            Assert.AreSame(medkit, selection.Current(grid, 95f).Item);
        }

        [Test]
        public void TheChoiceHolds_WhateverIsMissing()
        {
            grid.Add(medkit, 1);
            grid.Add(bandage, 2);
            var selection = new HealSelection();
            selection.Choose(medkit);
            Assert.AreSame(medkit, selection.Current(grid, 5f).Item);
            selection.Choose(bandage);
            Assert.AreSame(bandage, selection.Current(grid, 95f).Item);
        }

        [Test]
        public void ChoiceRunsOut_FallsBack_AndReturnsWhenFoundAgain()
        {
            grid.Add(medkit, 1);
            grid.Add(bandage, 1);
            grid.Add(bar, 1);
            var selection = new HealSelection();
            selection.Choose(bandage);
            grid.TakeFrom(selection.Current(grid, 60f), 1);
            Assert.AreSame(medkit, selection.Current(grid, 60f).Item, "smallest that covers");
            Assert.AreSame(medkit, selection.Current(grid, 90f).Item, "else the strongest");
            Assert.AreSame(bar, selection.Current(grid, 10f).Item);
            grid.Add(bandage, 1);
            Assert.AreSame(bandage, selection.Current(grid, 60f).Item);
        }

        [Test]
        public void NothingThatHeals_GivesNothing()
        {
            grid.Add(scrap, 3);
            var selection = new HealSelection();
            Assert.IsNull(selection.Current(grid, 50f));
            selection.Choose(medkit);
            Assert.IsNull(selection.Current(grid, 50f));
            Assert.AreEqual(0, HealSelection.CountOf(grid));
        }

        [Test]
        public void TheList_MergesStacks_WeakestFirst_OnlyWhatHeals()
        {
            grid.Add(medkit, 1);
            grid.Add(scrap, 2);
            grid.Add(bandage, 7);
            grid.Add(bar, 1);
            var kinds = new List<HealSelection.Kind>();
            HealSelection.List(grid, kinds);
            Assert.AreEqual(3, kinds.Count);
            Assert.AreSame(bar, kinds[0].Item);
            Assert.AreSame(bandage, kinds[1].Item);
            Assert.AreEqual(7, kinds[1].Count, "two stacks, one entry");
            Assert.AreSame(medkit, kinds[2].Item);
            Assert.AreEqual(9, HealSelection.CountOf(grid));
            Assert.AreEqual(7, HealSelection.CountOf(grid, bandage));
        }

        [Test]
        public void HiddenItemsDoNotCount()
        {
            grid.Place(medkit, 1, 0, 0, false, true);
            Assert.IsNull(new HealSelection().Current(grid, 50f));
        }

        [Test]
        public void ShortPressIsATap_LongPressOpensOnce()
        {
            var press = new HoldPress();
            press.Begin(10f);
            Assert.IsFalse(press.Tick(10.1f));
            Assert.IsTrue(press.End());

            press.Begin(20f);
            Assert.IsTrue(press.Tick(20.26f));
            Assert.IsFalse(press.Tick(20.4f));
            Assert.IsTrue(press.Held);
            Assert.IsFalse(press.End(), "a hold does not heal");

            press.Begin(30f);
            press.Cancel();
            Assert.IsFalse(press.Tick(31f));
            Assert.IsFalse(press.End());
        }
    }
}
