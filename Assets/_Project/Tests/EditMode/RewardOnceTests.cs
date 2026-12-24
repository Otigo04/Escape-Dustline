using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // A reward arrives once. The camp's windows look at the quests on every change of the game state, also in the middle of
    // paying a reward; one service pistol became 31 that way (feedback 0.6.1).
    public class RewardOnceTests
    {
        ItemDefinition pistol, ammo, metal;
        ItemCatalog items;
        GameState state;

        [SetUp]
        public void SetUp()
        {
            pistol = ItemDefinition.CreateRuntime("Service Pistol", ItemCategory.Equipment, Rarity.Uncommon, 1, id: "service_pistol");
            ammo = ItemDefinition.CreateRuntime("Pistol Ammo", ItemCategory.Ammo, Rarity.Common, 60, id: "ammo_pistol");
            metal = ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Common, 50, id: "metal");
            items = ItemCatalog.CreateRuntime(pistol, ammo, metal);
            state = GameState.CreateNew();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in new Object[] { pistol, ammo, metal, items })
                Object.DestroyImmediate(o);
        }

        [Test]
        public void QuestReward_IsPaidOnce_WhileTheWindowsLookAtTheQuests()
        {
            var book = new QuestBook(new QuestPack(), state.QuestsSave, new QuestWorld(state, items), null);
            state.Changed += () => book.PayOwed();
            state.QuestsSave.owed.Add(new SavedOwed { item = "service_pistol", count = 1 });
            state.QuestsSave.owed.Add(new SavedOwed { item = "ammo_pistol", count = 40 });

            Assert.IsTrue(book.PayOwed());
            Assert.AreEqual(1, state.CountOwned(pistol));
            Assert.AreEqual(40, state.CountOwned(ammo));
            Assert.AreEqual(0, state.QuestsSave.owed.Count);
            Assert.IsFalse(book.PayOwed());
        }

        [Test]
        public void QuestReward_WhatDoesNotFit_StaysOwed()
        {
            var book = new QuestBook(new QuestPack(), state.QuestsSave, new QuestWorld(state, items), null);
            state.Changed += () => book.PayOwed();
            while (state.CanStore(metal, 50))
                state.StoreItem(metal, 50);
            state.QuestsSave.owed.Add(new SavedOwed { item = "service_pistol", count = 1 });

            Assert.IsFalse(book.PayOwed());
            Assert.AreEqual(1, state.QuestsSave.owed.Count);
            Assert.AreEqual(1, state.QuestsSave.owed[0].count);
        }

        [Test]
        public void Forge_MakesGearOneByOne()
        {
            CraftingRecipe recipe = CraftingRecipe.CreateRuntime(Workshop.WeaponForge, pistol, 1, 10, new Ingredient(metal, 1));
            state.Wallet.Add(Currency.Coins, 1000);
            state.StoreItem(metal, 20);
            Assert.AreEqual(1, CraftingService.MaxBatch(state, recipe));
            Assert.AreEqual(1, CraftingService.Affordable(state, recipe));
            Assert.AreEqual(CraftResult.InvalidRecipe, CraftingService.Start(state, recipe, 1000, 2));
            Object.DestroyImmediate(recipe);
        }
    }
}
