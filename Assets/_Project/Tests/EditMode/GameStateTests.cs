using System;
using System.Collections.Generic;
using System.IO;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.Tests
{
    public class GameStateTests
    {
        ItemDefinition scrap;
        ItemDefinition watch;
        ItemCatalog catalog;
        string directory;

        [SetUp]
        public void SetUp()
        {
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, "scrap", 2);
            watch = ItemDefinition.CreateRuntime("Old Watch", ItemCategory.Valuable, Rarity.Rare, 1, "old_watch", 40);
            catalog = ItemCatalog.CreateRuntime(scrap, watch);
            directory = Path.Combine(Path.GetTempPath(), "dustline-tests-" + Guid.NewGuid());
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Reset();
            UnityEngine.Object.DestroyImmediate(catalog);
            UnityEngine.Object.DestroyImmediate(scrap);
            UnityEngine.Object.DestroyImmediate(watch);
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        [Test]
        public void CreateNew_HasStartValuesAndEmptyStorage()
        {
            GameState state = GameState.CreateNew();

            Assert.AreEqual(GameState.StartCoins, state.Wallet.Coins);
            Assert.AreEqual(GameState.StartCrystals, state.Wallet.Crystals);
            Assert.AreEqual(0, state.Storage.UsedSlots);
            Assert.AreEqual(GameState.StorageCapacity, state.Storage.Capacity);
        }

        [Test]
        public void SaveDataRoundTrip_KeepsWalletAndStorage()
        {
            GameState state = new GameState(55, 9);
            state.Storage.Add(scrap, 25);   // two stacks
            state.Storage.Add(watch, 1);

            GameState copy = GameState.FromSaveData(state.ToSaveData(), catalog);

            Assert.AreEqual(55, copy.Wallet.Coins);
            Assert.AreEqual(9, copy.Wallet.Crystals);
            Assert.AreEqual(25, copy.Storage.CountOf(scrap));
            Assert.AreEqual(1, copy.Storage.CountOf(watch));
        }

        [Test]
        public void SearchingSkill_SurvivesSaveRoundTrip_AndOldFilesStartAtLevelOne()
        {
            GameState state = new GameState(10, 1);
            state.Skills.AddSearchingXp(700);
            int level = state.Skills.SearchingLevel;
            Assert.Greater(level, 1);

            GameState copy = GameState.FromSaveData(state.ToSaveData(), catalog);
            Assert.AreEqual(700, copy.Skills.SearchingTotalXp);
            Assert.AreEqual(level, copy.Skills.SearchingLevel);

            // a file from before the slower curve keeps every level and the way to the next one
            SaveData fast = state.ToSaveData();
            fast.skillCurve = 0;
            fast.searchingXp = 300 + 560 + 470;
            fast.marksmanshipXp = 300;
            fast.reloadingXp = 1_000_000;
            fast.throwingXp = 299;
            Dustline.Profile.PlayerSkills kept = GameState.FromSaveData(fast, catalog).Skills;
            Assert.AreEqual(3, kept.Level(Dustline.Profile.Skill.Searching));
            Assert.AreEqual(0.5f, kept.SearchingProgress, 0.01f);
            Assert.AreEqual(2, kept.Level(Dustline.Profile.Skill.Marksmanship));
            Assert.AreEqual(10, kept.Level(Dustline.Profile.Skill.Reloading));
            Assert.AreEqual(1, kept.Level(Dustline.Profile.Skill.Throwing));

            // a file from before the skill existed has no value (0) and must not break
            SaveData old = SaveData.CreateEmpty();
            Assert.AreEqual(1, GameState.FromSaveData(old, catalog).Skills.SearchingLevel);
        }

        [Test]
        public void FromSaveData_UnknownItemIsSkippedAndReported()
        {
            SaveData data = SaveData.CreateEmpty();
            data.storage.Add(new SavedStack { itemId = "scrap", count = 3 });
            data.storage.Add(new SavedStack { itemId = "removed_item", count = 2 });
            var problems = new List<string>();

            GameState state = GameState.FromSaveData(data, catalog, null, problems);

            Assert.AreEqual(3, state.Storage.CountOf(scrap));
            Assert.AreEqual(1, state.Storage.UsedSlots);
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("removed_item", problems[0]);
        }

        [Test]
        public void FromSaveData_IgnoresEmptyAndNegativeEntries()
        {
            SaveData data = SaveData.CreateEmpty();
            data.storage.Add(new SavedStack { itemId = "scrap", count = 0 });
            data.storage.Add(new SavedStack { itemId = "scrap", count = -4 });
            data.storage.Add(null);

            GameState state = GameState.FromSaveData(data, catalog);

            Assert.AreEqual(0, state.Storage.UsedSlots);
        }

        [Test]
        public void SellFromStorage_PaysSellValueAndRemovesItems()
        {
            GameState state = new GameState(0, 0);
            state.Storage.Add(scrap, 10);

            int paid = state.SellFromStorage(scrap, 4);

            Assert.AreEqual(8, paid);
            Assert.AreEqual(8, state.Wallet.Coins);
            Assert.AreEqual(6, state.Storage.CountOf(scrap));
        }

        [Test]
        public void SellFromStorage_MoreThanOwned_PaysOnlyForWhatExists()
        {
            GameState state = new GameState(0, 0);
            state.Storage.Add(watch, 1);

            int paid = state.SellFromStorage(watch, 5);

            Assert.AreEqual(40, paid);
            Assert.AreEqual(0, state.Storage.CountOf(watch));
        }

        [Test]
        public void SellFromStorage_NothingOwnedOrInvalid_PaysNothing()
        {
            GameState state = new GameState(10, 0);

            Assert.AreEqual(0, state.SellFromStorage(watch, 1));
            Assert.AreEqual(0, state.SellFromStorage(null, 1));
            Assert.AreEqual(0, state.SellFromStorage(scrap, 0));
            Assert.AreEqual(10, state.Wallet.Coins);
        }

        [Test]
        public void DepositToStorage_ReportsWhatDidNotFit()
        {
            GameState state = new GameState(0, 0);
            for (int i = 0; i < GameState.StorageCapacity; i++)
                state.Storage.Add(watch, 1);   // fills every slot, watches do not stack

            int notStored = state.DepositToStorage(new[] { new ItemStack(watch, 2), new ItemStack(scrap, 3) });

            Assert.AreEqual(5, notStored);
        }

        [Test]
        public void Changed_FiresForWalletAndStorageChanges()
        {
            GameState state = new GameState(0, 0);
            int changed = 0;
            state.Changed += () => changed++;

            state.Wallet.Add(Currency.Coins, 5);
            state.Storage.Add(scrap, 1);

            Assert.AreEqual(2, changed);
        }

        [Test]
        public void Session_ChangeMarksDirty_FlushWritesFile_ReloadMatches()
        {
            var service = new SaveService(directory);
            GameSession.Use(new GameState(10, 1), service);
            Assert.IsFalse(GameSession.IsDirty);

            GameSession.Current.Wallet.Add(Currency.Coins, 5);
            Assert.IsTrue(GameSession.IsDirty);

            GameSession.Flush();

            Assert.IsFalse(GameSession.IsDirty);
            SaveData onDisk = service.Load(out string warning);
            Assert.IsNull(warning);
            Assert.AreEqual(15, onDisk.coins);
        }

        [Test]
        public void Session_WithoutService_NeverWritesAndNeverGoesDirty()
        {
            GameSession.Use(new GameState(10, 1));

            GameSession.Current.Wallet.Add(Currency.Coins, 5);

            Assert.IsFalse(GameSession.IsDirty);
            Assert.DoesNotThrow(() => GameSession.Flush());
            Assert.IsFalse(Directory.Exists(directory));
        }

        [Test]
        public void Session_Use_ReplacesStateAndStopsListeningToTheOldOne()
        {
            var service = new SaveService(directory);
            GameState first = new GameState(1, 1);
            GameSession.Use(first, service);
            GameSession.Use(new GameState(2, 2), service);

            first.Wallet.Add(Currency.Coins, 100);

            Assert.IsFalse(GameSession.IsDirty);
            Assert.AreEqual(2, GameSession.Current.Wallet.Coins);
        }

        // ----- Base layout in the save -----

        PlaceableCatalog MakePlaceables(out BuildingDefinition forge, out DecorationDefinition crate)
        {
            forge = BuildingDefinition.CreateRuntime("forge", "Forge", 4, 4, 2, 2);
            crate = DecorationDefinition.CreateRuntime("crate", "Crate", 1, 1);
            return PlaceableCatalog.CreateRuntime(new[] { forge }, new[] { crate });
        }

        [Test]
        public void Layout_SurvivesSaveRoundTrip_IncludingOwnedDecorations()
        {
            PlaceableCatalog placeables = MakePlaceables(out BuildingDefinition forge, out DecorationDefinition crate);
            try
            {
                GameState state = GameState.CreateNew(placeables);
                state.Layout.AddOwned("crate", 3);
                state.Layout.TryPlace("crate", 10, 10, 0, out PlacedObject placedCrate);
                state.Layout.AddOwned("forge", 1);
                state.Layout.TryPlace("forge", 2, 2, 0, out _);
                state.Layout.TryMove(state.Layout.Objects[0].uid, 5, 6);

                GameState copy = GameState.FromSaveData(state.ToSaveData(), catalog, placeables);

                Assert.AreEqual(2, copy.Layout.Objects.Count);
                Assert.AreEqual(5, copy.Layout.Find(state.Layout.Objects[0].uid).x);
                Assert.AreEqual(6, copy.Layout.Find(state.Layout.Objects[0].uid).z);
                Assert.AreEqual(3, copy.Layout.OwnedCount("crate"));
                Assert.AreEqual(2, copy.Layout.AvailableCount("crate"));
                Assert.IsNotNull(copy.Layout.Find(placedCrate.uid));
            }
            finally
            {
                Object.DestroyImmediate(placeables);
                Object.DestroyImmediate(forge);
                Object.DestroyImmediate(crate);
            }
        }

        [Test]
        public void FromSaveData_FileWithoutLayout_StartsWithAnEmptyCamp()
        {
            PlaceableCatalog placeables = MakePlaceables(out BuildingDefinition forge, out DecorationDefinition crate);
            try
            {
                SaveData oldFile = SaveData.CreateEmpty();   // like a save written before the layout existed
                oldFile.coins = 77;

                GameState state = GameState.FromSaveData(oldFile, catalog, placeables);

                Assert.AreEqual(77, state.Wallet.Coins);
                Assert.AreEqual(0, state.Layout.Objects.Count);
                Assert.IsFalse(state.TutorialDone);
            }
            finally
            {
                Object.DestroyImmediate(placeables);
                Object.DestroyImmediate(forge);
                Object.DestroyImmediate(crate);
            }
        }

        [Test]
        public void LayoutChange_MarksTheSessionDirty()
        {
            PlaceableCatalog placeables = MakePlaceables(out BuildingDefinition forge, out DecorationDefinition crate);
            try
            {
                GameSession.Use(GameState.CreateNew(placeables), new SaveService(directory));

                GameSession.Current.Layout.AddOwned("crate", 1);

                Assert.IsTrue(GameSession.IsDirty);
            }
            finally
            {
                GameSession.Reset();
                Object.DestroyImmediate(placeables);
                Object.DestroyImmediate(forge);
                Object.DestroyImmediate(crate);
            }
        }

        // ----- The storage is a grid -----

        [Test]
        public void StorageGrid_KeepsThePlaceOfItsItems_ThroughASave()
        {
            ItemDefinition rifle = ItemDefinition.CreateRuntime("Rifle", ItemCategory.Equipment, Rarity.Common, 1, id: "rifle", size: new Vector2Int(3, 1));
            ItemDefinition scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, id: "scrap");
            ItemCatalog catalog = ItemCatalog.CreateRuntime(rifle, scrap);
            var state = GameState.CreateNew();
            state.Storage.Place(rifle, 1, 7, 3, false);
            state.Storage.Place(scrap, 12, 11, 0, false);

            GameState loaded = GameState.FromSaveData(state.ToSaveData(), catalog);

            Assert.AreEqual(2, loaded.Storage.UsedSlots);
            Assert.AreSame(rifle, loaded.Storage.EntryAt(8, 3).Item);
            Assert.AreEqual(7, loaded.Storage.EntryAt(8, 3).X);
            Assert.AreEqual(12, loaded.Storage.EntryAt(11, 0).Count);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(rifle);
            Object.DestroyImmediate(scrap);
        }

        [Test]
        public void StorageGrid_LoadsAnOlderSaveThatOnlyKnewStacks()
        {
            ItemDefinition scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, id: "scrap");
            ItemCatalog catalog = ItemCatalog.CreateRuntime(scrap);
            SaveData data = SaveData.CreateEmpty();
            data.storage.Add(new SavedStack { itemId = "scrap", count = 35 });

            GameState loaded = GameState.FromSaveData(data, catalog);

            Assert.AreEqual(35, loaded.Storage.CountOf(scrap));
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(scrap);
        }
    }
}
