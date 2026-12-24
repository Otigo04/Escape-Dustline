using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using Dustline.Trading;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The storage cases (docs/storage-cases.md): what goes in, that their content counts as owned, and that nothing gets lost.
    public class StorageCaseTests
    {
        ItemDefinition scrap, metal, cloth, electronics, wrench, battery, watch, vest, ammo, grenade, bandage, note;
        ItemCatalog catalog;
        GameState state;

        [SetUp]
        public void SetUp()
        {
            scrap = Item("scrap", ItemCategory.Material, 50, sell: 2);
            metal = Item("metal", ItemCategory.Material, 50, sell: 5);
            cloth = Item("cloth", ItemCategory.Material, 50);
            electronics = Item("electronics", ItemCategory.Material, 30);
            wrench = Item("pipe_wrench", ItemCategory.Barter, 3, new Vector2Int(1, 2));
            battery = Item("car_battery", ItemCategory.Barter, 1, new Vector2Int(2, 2));
            watch = Item("old_watch", ItemCategory.Valuable, 5);
            vest = ItemDefinition.CreateRuntime("Vest", ItemCategory.Equipment, Rarity.Common, 1, "vest", 25, equipSlot: EquipSlot.Body, size: new Vector2Int(2, 2));
            ammo = Item("ammo_pistol", ItemCategory.Ammo, 60);
            grenade = Item("frag_grenade", ItemCategory.Throwable, 3);
            bandage = Item("bandage", ItemCategory.Consumable, 10);
            note = Item("q_note", ItemCategory.Quest, 1);
            catalog = ItemCatalog.CreateRuntime(All());
            state = new GameState(0, 0);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in All())
                Object.DestroyImmediate(item);
            Object.DestroyImmediate(catalog);
        }

        ItemDefinition[] All() => new[] { scrap, metal, cloth, electronics, wrench, battery, watch, vest, ammo, grenade, bandage, note };

        static ItemDefinition Item(string id, ItemCategory category, int stack, Vector2Int? size = null, int sell = 1) =>
            ItemDefinition.CreateRuntime(id, category, Rarity.Common, stack, id, sell, size: size);

        // Pays for a case with goods put into the storage first. The materials are used up exactly.
        StorageCase Buy(string id)
        {
            StorageCase box = state.Case(id);
            state.Wallet.Add(Currency.Coins, box.Next.Coins);
            foreach (var (itemId, count) in box.Next.Materials)
            {
                Assert.IsTrue(catalog.TryGet(itemId, out ItemDefinition item));
                Assert.AreEqual(0, state.StoreItem(item, count));
            }

            Assert.AreEqual(CaseResult.Ok, state.BuyCase(id));
            return box;
        }

        static void Fill(GridInventory grid, ItemDefinition item) => grid.Add(item, 100000);

        // ----- What goes in -----

        [Test]
        public void EveryItem_BelongsToOneCaseAtMost()
        {
            var expected = new Dictionary<ItemDefinition, string>
            {
                { scrap, StorageCases.JunkId }, { wrench, StorageCases.JunkId }, { ammo, StorageCases.AmmoId },
                { grenade, StorageCases.AmmoId }, { bandage, StorageCases.MedicalId }, { watch, null }, { vest, null }, { note, null },
            };

            foreach (var pair in expected)
            {
                string found = null;
                foreach (StorageCaseDefinition definition in StorageCases.All)
                {
                    if (!definition.Accepts(pair.Key))
                        continue;
                    Assert.IsNull(found, $"{pair.Key.Id} fits in two cases");
                    found = definition.Id;
                }

                Assert.AreEqual(pair.Value, found, pair.Key.Id);
            }
        }

        [Test]
        public void CaseGrid_RefusesOtherGoods_OnEveryWay()
        {
            StorageCase junk = Buy(StorageCases.JunkId);

            Assert.AreEqual(1, junk.Grid.Add(watch, 1));
            Assert.IsNull(junk.Grid.Place(watch, 1, 0, 0, false));
            Assert.IsFalse(junk.Grid.CanFit(watch, 1));
            Assert.AreEqual(1, junk.Grid.Clone().Add(watch, 1), "a copy keeps the rule");

            GridInventory.Entry entry = state.Storage.Place(watch, 1, 0, 0, false);
            Assert.IsFalse(state.Storage.MoveToCell(entry, junk.Grid, 0, 0));
            Assert.AreEqual(0, state.Storage.MoveTo(entry, junk.Grid));
            Assert.AreEqual(1, state.Storage.CountOf(watch));
        }

        [Test]
        public void MovingPieces_BackToStorageAndBackpack_Works()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            GridInventory.Entry first = junk.Grid.Place(wrench, 2, 0, 0, true);
            GridInventory.Entry second = junk.Grid.Place(battery, 1, 3, 0, false);

            Assert.IsTrue(junk.Grid.MoveToCell(first, state.Storage, 5, 1));
            Assert.AreEqual(1, junk.Grid.MoveTo(second, state.Backpack));

            Assert.IsTrue(first.Rotated);
            Assert.AreEqual(2, state.Storage.CountOf(wrench));
            Assert.AreEqual(1, state.Backpack.CountOf(battery));
            Assert.AreEqual(0, junk.Grid.UsedSlots);
        }

        // ----- Count, take, store -----

        [Test]
        public void WithoutCases_EverythingWorksOnTheStorage()
        {
            Assert.AreEqual(0, state.StoreItem(scrap, 70));

            Assert.AreEqual(70, state.Storage.CountOf(scrap));
            Assert.AreEqual(70, state.CountOwned(scrap));
            Assert.AreEqual(70, state.TakeOwned(scrap, 100));
            Assert.AreEqual(0, state.CountOwned(scrap));
        }

        [Test]
        public void CountAndTake_CoverCasesAndStorage_CasesFirst()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            junk.Grid.Add(scrap, 60);
            state.Storage.Add(scrap, 40);

            Assert.AreEqual(100, state.CountOwned(scrap));
            Assert.AreEqual(50, state.TakeOwned(scrap, 50));
            Assert.AreEqual(10, junk.Grid.CountOf(scrap));
            Assert.AreEqual(40, state.Storage.CountOf(scrap));
            Assert.AreEqual(30, state.TakeOwned(scrap, 30));
            Assert.AreEqual(0, junk.Grid.CountOf(scrap));
            Assert.AreEqual(20, state.Storage.CountOf(scrap));
            Assert.AreEqual(20, state.TakeOwned(scrap, int.MaxValue));
            Assert.AreEqual(0, state.TakeOwned(scrap, 0));
        }

        [Test]
        public void StoreItem_FillsTheCase_ThenTheStorage_ThenReturnsTheRest()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            int inCase = junk.Grid.Capacity * scrap.MaxStack;
            int inStorage = state.Storage.Capacity * scrap.MaxStack;

            Assert.AreEqual(0, state.StoreItem(scrap, inCase));
            Assert.AreEqual(inCase, junk.Grid.CountOf(scrap));
            Assert.AreEqual(0, state.Storage.CountOf(scrap));

            Assert.IsTrue(state.CanStore(scrap, inStorage));
            Assert.IsFalse(state.CanStore(scrap, inStorage + 1));
            Assert.AreEqual(5, state.StoreItem(scrap, inStorage + 5));
            Assert.AreEqual(inCase + inStorage, state.CountOwned(scrap));
        }

        [Test]
        public void StoreItem_KeepsWear_AndGearStaysInTheStorage()
        {
            Buy(StorageCases.JunkId);

            Assert.AreEqual(0, state.StoreItem(new ItemStack(vest, 1, 0.4f)));

            Assert.AreEqual(1, state.Storage.CountOf(vest));
            Assert.AreEqual(0.4f, state.Storage.Find(i => i == vest).Wear, 0.001f);
        }

        [Test]
        public void SalePrice_AndSelling_CountTheCases()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            junk.Grid.Add(scrap, 10);
            state.Storage.Add(scrap, 5);

            Assert.AreEqual(30, state.SalePrice(scrap, int.MaxValue));
            Assert.AreEqual(30, Dealers.SellAll(state, Dealers.For("scrap_dealer")));
            Assert.AreEqual(30, state.Wallet.Coins);
            Assert.AreEqual(0, state.CountOwned(scrap));
        }

        [Test]
        public void StoreFrom_MovesABackpackStackIntoItsCase()
        {
            StorageCase medical = Buy(StorageCases.MedicalId);
            state.Backpack.Add(bandage, 7);
            state.Backpack.Add(watch, 2);

            foreach (GridInventory.Entry e in new List<GridInventory.Entry>(state.Backpack.Entries))
                state.StoreFrom(state.Backpack, e);

            Assert.AreEqual(0, state.Backpack.UsedSlots);
            Assert.AreEqual(7, medical.Grid.CountOf(bandage));
            Assert.AreEqual(2, state.Storage.CountOf(watch));
        }

        // ----- Buying -----

        [Test]
        public void Buying_TakesExactlyThePrice_AndUpgradesKeepTheContent()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            Assert.AreEqual(1, junk.Level);
            Assert.AreEqual(0, state.Wallet.Coins);
            Assert.AreEqual(0, state.CountOwned(scrap));
            Assert.AreEqual(0, state.CountOwned(metal));

            GridInventory.Entry kept = junk.Grid.Place(battery, 1, 6, 4, false);
            for (int level = 2; level <= junk.Definition.MaxLevel; level++)
            {
                Buy(StorageCases.JunkId);
                Assert.AreEqual(level, junk.Level);
                Assert.AreEqual(junk.Definition.Levels[level - 1].Cells, junk.Grid.Capacity);
            }

            Assert.IsTrue(junk.Grid.Contains(kept));
            Assert.AreEqual((6, 4), (kept.X, kept.Y));
            Assert.AreEqual(CaseResult.MaxLevel, state.BuyCase(StorageCases.JunkId));
        }

        [Test]
        public void Buying_WithoutCoinsOrMaterials_TakesNothing()
        {
            Assert.AreEqual(CaseResult.NotEnoughCoins, state.BuyCase(StorageCases.JunkId));

            state.Wallet.Add(Currency.Coins, 5000);
            state.Storage.Add(scrap, 30);
            state.Storage.Add(metal, 9);
            Assert.AreEqual(CaseResult.MissingMaterials, state.BuyCase(StorageCases.JunkId));

            Assert.AreEqual(5000, state.Wallet.Coins);
            Assert.AreEqual(30, state.CountOwned(scrap));
            Assert.AreEqual(9, state.CountOwned(metal));
            Assert.IsFalse(state.Case(StorageCases.JunkId).Owned);
            Assert.AreEqual(CaseResult.Unknown, state.BuyCase("no_such_case"));
        }

        [Test]
        public void EveryLevel_IsBiggerAndDearer_ThanTheOneBefore()
        {
            foreach (StorageCaseDefinition definition in StorageCases.All)
                for (int i = 1; i < definition.Levels.Length; i++)
                {
                    Assert.Greater(definition.Levels[i].Columns, definition.Levels[i - 1].Columns, definition.Id);
                    Assert.Greater(definition.Levels[i].Coins, definition.Levels[i - 1].Coins, definition.Id);
                }
        }

        // ----- Sorting -----

        [Test]
        public void Sorting_MovesWhatMatches_AndLosesNothing()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            StorageCase ammoCase = Buy(StorageCases.AmmoId);
            state.Storage.Place(wrench, 3, 0, 0, true);
            state.Storage.Add(battery, 2);
            state.Storage.Add(scrap, 130);
            state.Storage.Add(ammo, 90);
            state.Storage.Add(bandage, 4);
            state.Storage.Add(watch, 3);
            int events = 0;
            state.Changed += () => events++;

            int moved = state.SortIntoCases(out int left);

            Assert.AreEqual(3 + 2 + 130 + 90, moved);
            Assert.AreEqual(0, left);
            Assert.AreEqual(1, events, "one event for the whole sorting");
            Assert.AreEqual(130, junk.Grid.CountOf(scrap));
            Assert.AreEqual(3, junk.Grid.CountOf(wrench));
            Assert.AreEqual(90, ammoCase.Grid.CountOf(ammo));
            Assert.AreEqual(4, state.Storage.CountOf(bandage), "no medical case: stays");
            Assert.AreEqual(3, state.Storage.CountOf(watch));
            Assert.AreEqual(2, state.Storage.UsedSlots);
        }

        [Test]
        public void Sorting_IntoAFullCase_LeavesTheRestInTheStorage()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            Fill(junk.Grid, scrap);
            junk.Grid.Remove(scrap, 10);
            int before = junk.Grid.CountOf(scrap);
            state.Storage.Add(scrap, 45);
            state.Storage.Add(battery, 1);

            int moved = state.SortIntoCases(out int left);

            Assert.AreEqual(10, moved);
            Assert.AreEqual(36, left);
            Assert.AreEqual(before + 45, state.CountOwned(scrap));
            Assert.AreEqual(1, state.Storage.CountOf(battery));
        }

        [Test]
        public void Sorting_TakesTheLootOutOfTheBackpack_AndLeavesTheSupplies()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            StorageCase ammoCase = Buy(StorageCases.AmmoId);
            state.Backpack.Add(scrap, 5);
            state.Backpack.Add(watch, 1);
            state.Backpack.Add(ammo, 30);

            int moved = state.SortIntoCases(out int left);

            Assert.AreEqual(5, moved);
            Assert.AreEqual(0, left);
            Assert.AreEqual(5, junk.Grid.CountOf(scrap));
            Assert.AreEqual(1, state.Backpack.CountOf(watch), "no case for valuables");
            Assert.AreEqual(30, state.Backpack.CountOf(ammo), "packed for the raid");
            Assert.AreEqual(0, ammoCase.Grid.CountOf(ammo));
        }

        [Test]
        public void Sorting_PacksACaseAgain_WhenOnlyGapsAreLeft()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            // a full stack in every second cell: half of the case is free, but nowhere two by two cells
            for (int y = 0; y < junk.Grid.Height; y++)
                for (int x = (y & 1); x < junk.Grid.Width; x += 2)
                    Assert.IsNotNull(junk.Grid.Place(scrap, scrap.MaxStack, x, y, false));
            int before = junk.Grid.CountOf(scrap);
            state.Storage.Add(battery, 2);

            int moved = state.SortIntoCases(out int left);

            Assert.AreEqual(2, moved);
            Assert.AreEqual(0, left);
            Assert.AreEqual(2, junk.Grid.CountOf(battery));
            Assert.AreEqual(before, junk.Grid.CountOf(scrap));
        }

        [Test]
        public void SortMessage_NamesTheFullCase()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            Fill(junk.Grid, scrap);
            state.Storage.Add(scrap, 10);
            var full = new List<StorageCase>();

            int moved = state.SortIntoCases(out int left, full);

            CollectionAssert.AreEqual(new[] { junk }, full);
            Assert.AreEqual("Junk Case is full", StorageWindow.SortMessage(moved, left, full));
            Assert.AreEqual("Moved 3 pieces into your cases. Junk Case is full", StorageWindow.SortMessage(3, 1, full));
            Assert.AreEqual("Everything is in its case already", StorageWindow.SortMessage(0, 0, new List<StorageCase>()));
        }

        // ----- The rest of the game -----

        [Test]
        public void Changes_InACase_ReachTheState()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            int events = 0;
            state.Changed += () => events++;

            junk.Grid.Add(scrap, 1);

            Assert.AreEqual(1, events);
        }

        [Test]
        public void CampMaterials_AreCountedInTheCase()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            junk.Grid.Add(metal, 25);
            state.Storage.Add(metal, 5);

            Assert.AreEqual(30, BaseBuilding.BuildingService.CountOf(state, "metal"));
        }

        [Test]
        public void Crafting_PaysFromTheCase_AndCancelGivesItBack()
        {
            StorageCase junk = Buy(StorageCases.JunkId);
            StorageCase ammoCase = Buy(StorageCases.AmmoId);
            junk.Grid.Add(metal, 6);
            state.Storage.Add(metal, 4);
            CraftingRecipe recipe = CraftingRecipe.CreateRuntime(Workshop.WeaponForge, ammo, 30, 0, new Ingredient(metal, 10)).WithSeconds(10);
            try
            {
                Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, 1000));
                Assert.AreEqual(0, state.CountOwned(metal));

                Assert.AreEqual(CraftResult.Ok, CraftingService.Cancel(state, state.CraftJobs[0], recipe, 1000));
                Assert.AreEqual(10, state.CountOwned(metal));

                CraftingService.Start(state, recipe, 1000);
                Assert.AreEqual(CraftResult.Ok, CraftingService.Collect(state, state.CraftJobs[0], long.MaxValue));
                Assert.AreEqual(30, ammoCase.Grid.CountOf(ammo));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void CopyStorageFrom_CopiesTheCases_WithoutTouchingTheOriginal()
        {
            Buy(StorageCases.JunkId);
            StorageCase junk = Buy(StorageCases.JunkId);
            junk.Grid.Add(scrap, 60);
            state.Storage.Add(scrap, 5);

            var copy = new GameState(0, 0);
            copy.CopyStorageFrom(state);

            Assert.AreEqual(65, copy.CountOwned(scrap));
            Assert.AreEqual(junk.Grid.Capacity, copy.Case(StorageCases.JunkId).Grid.Capacity);
            copy.TakeOwned(scrap, 65);
            Assert.AreEqual(65, state.CountOwned(scrap));
        }

        // ----- Save -----

        [Test]
        public void SaveAndLoad_KeepsLevelsPlacesAndCounts()
        {
            Buy(StorageCases.JunkId);
            StorageCase junk = Buy(StorageCases.JunkId);
            junk.Grid.Place(wrench, 2, 11, 3, true);
            junk.Grid.Place(scrap, 17, 0, 5, false);

            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState copy = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), catalog);

            StorageCase loaded = copy.Case(StorageCases.JunkId);
            Assert.AreEqual(2, loaded.Level);
            Assert.AreEqual(junk.Grid.Capacity, loaded.Grid.Capacity);
            GridInventory.Entry entry = loaded.Grid.EntryAt(12, 3);
            Assert.IsNotNull(entry);
            Assert.AreEqual(wrench, entry.Item);
            Assert.AreEqual((11, 3, 2, true), (entry.X, entry.Y, entry.Count, entry.Rotated));
            Assert.AreEqual(17, copy.CountOwned(scrap));
            Assert.AreEqual(0, copy.Storage.UsedSlots);
            Assert.IsFalse(copy.Case(StorageCases.AmmoId).Owned);
        }

        [Test]
        public void OldSave_WithoutCases_LoadsUnchanged()
        {
            const string json = "{\"version\":1,\"coins\":70,\"stash\":[{\"itemId\":\"scrap\",\"count\":12,\"x\":4,\"y\":2}]}";

            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), catalog);

            Assert.AreEqual(70, loaded.Wallet.Coins);
            Assert.AreEqual(12, loaded.Storage.EntryAt(4, 2).Count);
            foreach (StorageCase box in loaded.Cases)
                Assert.IsFalse(box.Owned);

            SaveData none = SaveData.CreateEmpty();
            none.cases = null;
            Assert.DoesNotThrow(() => GameState.FromSaveData(none, catalog));
        }

        [Test]
        public void Load_UnknownItem_IsReported_AndMisplacedItemsGoToTheStorage()
        {
            SaveData data = SaveData.CreateEmpty();
            var saved = new SavedCase { id = StorageCases.JunkId, level = 1 };
            saved.cells.Add(new SavedCell { itemId = "removed_item", count = 2 });
            saved.cells.Add(new SavedCell { itemId = "old_watch", count = 1 });          // not for this case (any more)
            saved.cells.Add(new SavedCell { itemId = "scrap", count = 9, x = 99, y = 0 }); // outside
            data.cases.Add(saved);
            data.cases.Add(new SavedCase { id = "removed_case", level = 1, cells = { new SavedCell { itemId = "metal", count = 4 } } });
            var problems = new List<string>();

            GameState loaded = GameState.FromSaveData(data, catalog, null, problems);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("removed_item", problems[0]);
            Assert.AreEqual(1, loaded.Storage.CountOf(watch));
            Assert.AreEqual(9, loaded.CountOwned(scrap));
            Assert.AreEqual(4, loaded.CountOwned(metal));
        }

        // ----- Screen -----

        [Test]
        public void TabsAboveTheStorage_FitTheWindow()
        {
            var layout = new InventoryWindow.Layout
            {
                Width = 1748f, Height = 760f, Gear = true, PackColumns = 5, PackRows = 3, SafeRows = 1,
                OtherColumns = 7, OtherRows = StorageCases.Rows, PackMinWidth = 560f, OtherTabs = StorageCaseView.TabsHeight,
            };

            float cell = InventoryWindow.Pick(layout).Cell;

            Assert.GreaterOrEqual(cell, InventoryWindow.MinCell);
            Assert.LessOrEqual(StorageCaseView.TabsHeight + 66f + StorageCases.Rows * cell + 4f, layout.Height);
        }
    }
}
