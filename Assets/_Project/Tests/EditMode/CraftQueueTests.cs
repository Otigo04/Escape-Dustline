using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CraftQueueTests
    {
        const long Then = 1000;

        ItemDefinition metal, grenade;
        CraftingRecipe recipe;
        GameState state;

        [SetUp]
        public void SetUp()
        {
            metal = ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Common, 50, id: "metal");
            grenade = ItemDefinition.CreateRuntime("Grenade", ItemCategory.Throwable, Rarity.Rare, 3, id: "grenade");
            recipe = CraftingRecipe.CreateRuntime(Workshop.WeaponForge, grenade, 1, 30, new Ingredient(metal, 2)).WithSeconds(30);
            state = GameState.CreateNew();
            state.Wallet.Add(Currency.Coins, 100000);
            state.Wallet.Add(Currency.Crystals, 100000);
            state.Storage.Add(metal, 200);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in new Object[] { metal, grenade, recipe })
                Object.DestroyImmediate(o);
        }

        [Test]
        public void Batch_PaysForAll_AndTakesLessTimeThanOneByOne()
        {
            int coins = state.Wallet.Coins;
            Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, Then, 3));
            Assert.AreEqual(coins - 90, state.Wallet.Coins);
            Assert.AreEqual(194, state.CountOwned(metal));
            Assert.AreEqual(Then + 60, state.CraftJobs[0].ReadyAt);
            Assert.AreEqual(CraftResult.Ok, CraftingService.Collect(state, state.CraftJobs[0], Then + 60));
            Assert.AreEqual(3, state.CountOwned(grenade));
        }

        [Test]
        public void Batch_IsLimitedByTheForgeAndTheMaterials()
        {
            Assert.AreEqual(3, CraftingService.Affordable(state, recipe));
            Assert.AreEqual(CraftResult.InvalidRecipe, CraftingService.Start(state, recipe, Then, 4));
            Assert.AreEqual(CraftResult.InvalidRecipe, CraftingService.Start(state, recipe, Then, 0));
            state.Storage.Remove(metal, 195);
            Assert.AreEqual(2, CraftingService.Affordable(state, recipe));
            Assert.AreEqual(CraftResult.MissingIngredients, CraftingService.Start(state, recipe, Then, 3));
            Assert.AreEqual(5, state.CountOwned(metal));
        }

        [Test]
        public void Batch_Cancel_GivesAllOfItBack()
        {
            int coins = state.Wallet.Coins;
            CraftingService.Start(state, recipe, Then, 3);
            Assert.AreEqual(CraftResult.Ok, CraftingService.Cancel(state, state.CraftJobs[0], recipe, Then + 5));
            Assert.AreEqual(coins, state.Wallet.Coins);
            Assert.AreEqual(200, state.CountOwned(metal));
        }

        [Test]
        public void Places_TwoFree_ThreeForCoins_TheRestForCrystals_EachDearer()
        {
            Assert.AreEqual(2, CraftPlaces.Unlocked(state));
            int last = 0;
            for (int number = 3; number <= CraftPlaces.Max; number++)
            {
                var (currency, amount) = CraftPlaces.Price(number);
                Assert.AreEqual(number <= 5 ? Currency.Coins : Currency.Crystals, currency);
                if (number == 6)
                    last = 0;
                Assert.Greater(amount, last);
                last = amount;

                int before = state.Wallet.Get(currency);
                Assert.IsTrue(CraftPlaces.Unlock(state));
                Assert.AreEqual(before - amount, state.Wallet.Get(currency));
            }

            Assert.AreEqual(20, CraftPlaces.Unlocked(state));
            Assert.IsFalse(CraftPlaces.Unlock(state));
        }

        [Test]
        public void Places_WithoutTheMoney_StayLocked()
        {
            state.Wallet.TrySpend(Currency.Coins, state.Wallet.Coins);
            Assert.IsFalse(CraftPlaces.Unlock(state));
            Assert.AreEqual(2, CraftPlaces.Unlocked(state));
        }

        [Test]
        public void CollectAll_TakesTheFinishedOnes_AndTheRestMovesUp()
        {
            for (int i = 0; i < 3; i++)
                CraftPlaces.Unlock(state);
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, Then));
            Assert.AreEqual(CraftResult.QueueFull, CraftingService.Start(state, recipe, Then));

            Assert.AreEqual(2, CraftingService.CollectAll(state, Workshop.WeaponForge, Then + 60, out int left));
            Assert.AreEqual(0, left);
            Assert.AreEqual(3, state.CraftJobs.Count);
            Assert.AreEqual(Then + 90, state.CraftJobs[0].ReadyAt);
            Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, Then + 60));
        }

        [Test]
        public void Places_SurviveSaving_AndOldFilesHaveTheFreeOnes()
        {
            CraftPlaces.Unlock(state);
            var items = ItemCatalog.CreateRuntime(metal, grenade);
            SaveData data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData()));
            Assert.AreEqual(3, CraftPlaces.Unlocked(GameState.FromSaveData(data, items)));
            data.craftPlaces = 0;
            Assert.AreEqual(2, CraftPlaces.Unlocked(GameState.FromSaveData(data, items)));
            Object.DestroyImmediate(items);
        }
    }
}
