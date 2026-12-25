using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // T5: the safe container goes into every raid and keeps its content, on death as on extraction.
    public class SafeBoxTests
    {
        ItemDefinition watch, scrap, helmet;
        readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            watch = ItemDefinition.CreateRuntime("Old Watch", ItemCategory.Valuable, Rarity.Rare, 1, id: "safe_watch");
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, id: "safe_scrap");
            helmet = ItemDefinition.CreateRuntime("Helmet", ItemCategory.Equipment, Rarity.Common, 1, id: "safe_helmet", equipSlot: EquipSlot.Head);
            created.AddRange(new Object[] { watch, scrap, helmet });
            GameSession.Use(GameState.CreateNew());
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created)
                Object.DestroyImmediate(o);
            created.Clear();
            GameSession.Reset();
        }

        RaidManager StartRaid(out PlayerInventory inventory)
        {
            var player = new GameObject("Player");
            var health = player.AddComponent<Health>();
            health.Configure(Team.Player, 100f);
            inventory = player.AddComponent<PlayerInventory>();
            var managerObject = new GameObject("Raid Manager");
            var manager = managerObject.AddComponent<RaidManager>();
            manager.Configure(health, inventory);
            created.Add(player);
            created.Add(managerObject);
            return manager;
        }

        [Test]
        public void Size_StartsAtFourCells_AndGrowsToEight()
        {
            Assert.AreEqual(4, SafeBox.Slots(1));
            Assert.AreEqual(4, SafeBox.Slots(2));
            Assert.AreEqual(5, SafeBox.Slots(3));
            Assert.AreEqual(8, SafeBox.Slots(10));

            GridInventory safe = GameSession.Current.SafeBox;
            Assert.AreEqual(4, safe.Capacity);
            Assert.AreEqual(1, safe.Height);

            GameSession.Current.ResizeSafeBox(6);
            Assert.AreEqual(6, safe.Width);
            GameSession.Current.ResizeSafeBox(4);
            Assert.AreEqual(6, safe.Width, "the safe container never shrinks");
        }

        [Test]
        public void TheContainerBuilding_GivesTheCells()
        {
            SaveData data = GameSession.Current.ToSaveData();
            data.buildings.Add(new BaseBuilding.SavedBuilding { id = "container", level = 3 });

            GameState loaded = GameState.FromSaveData(data, null);

            Assert.AreEqual(BaseBuilding.BuildingLevels.SafeSlots(3), loaded.SafeBox.Width);
            Assert.AreEqual(SafeBox.Slots(3), loaded.SafeBox.Width);
        }

        [Test]
        public void ALockerUpgrade_AddsACell()
        {
            GameState state = GameSession.Current;
            state.Buildings.Begin("container", 100, 60);
            state.Buildings.Complete(1000);

            Assert.AreEqual(2, state.Buildings.Level("container"));
            Assert.AreEqual(SafeBox.Slots(2), state.SafeBox.Width);
        }

        [Test]
        public void OnlyLootGoesIn()
        {
            Assert.IsTrue(SafeBox.Allows(watch));
            Assert.IsTrue(SafeBox.Allows(scrap));
            Assert.IsFalse(SafeBox.Allows(helmet));
            Assert.IsFalse(SafeBox.Allows(null));
        }

        [Test]
        public void Death_KeepsWhatIsInTheSafeContainer()
        {
            RaidManager manager = StartRaid(out PlayerInventory inventory);
            inventory.Inventory.Add(watch, 1);
            inventory.Inventory.Add(scrap, 5);
            inventory.Inventory.MoveTo(inventory.Inventory.Find(i => i == watch), manager.Safe);

            manager.EndRaid(RaidState.Died);

            GameState state = GameSession.Current;
            Assert.AreEqual(1, state.SafeBox.CountOf(watch));
            Assert.AreEqual(0, state.Storage.CountOf(scrap), "the backpack is still lost");
            Assert.AreEqual(0, state.Storage.CountOf(watch));
        }

        [Test]
        public void Extraction_KeepsTheSafeContainerFilled()
        {
            GameSession.Current.SafeBox.Add(scrap, 3);   // from an earlier raid
            RaidManager manager = StartRaid(out PlayerInventory inventory);
            inventory.Inventory.Add(watch, 1);
            inventory.Inventory.MoveTo(inventory.Inventory.Find(i => i == watch), manager.Safe);

            manager.Extract();

            GameState state = GameSession.Current;
            Assert.AreEqual(1, state.SafeBox.CountOf(watch));
            Assert.AreEqual(3, state.SafeBox.CountOf(scrap));
            Assert.AreEqual(0, state.Storage.CountOf(watch), "not counted twice");
        }

        [Test]
        public void Extraction_CountsLootInTheSafe_ForLootValueAndXp_NotTwice()
        {
            ItemDefinition gem = ItemDefinition.CreateRuntime("Gem", ItemCategory.Valuable, Rarity.Rare, 1, id: "safe_gem", sellValue: 300);
            created.Add(gem);
            GameSession.Current.SafeBox.Add(gem, 1);   // earlier raid: must not count again
            RaidManager manager = StartRaid(out PlayerInventory inventory);
            manager.Safe.Add(gem, 1);                  // this raid
            manager.Safe.Add(scrap, 2);
            int xpBefore = GameSession.Current.Profile.Xp;

            manager.Extract();

            GameState state = GameSession.Current;
            Assert.AreEqual(2, state.SafeBox.CountOf(gem));
            Assert.AreEqual(300, state.Stats.lootValue, "only the new gem (scrap is worth 0)");
            // the open scene may be a raid map, a harder one gives more
            float factor = Economy.LootLevels.Current?.Xp ?? 1f;
            Assert.AreEqual(state.XpGain(Mathf.RoundToInt(RaidRewards.XpExtractBonus * factor) + 300 / RaidRewards.LootValueDivisor), state.Profile.Xp - xpBefore);
            Assert.AreEqual(0, state.Storage.CountOf(gem));
        }

        [Test]
        public void Death_GivesNoXpForTheSafeLoot()
        {
            ItemDefinition gem = ItemDefinition.CreateRuntime("Gem", ItemCategory.Valuable, Rarity.Rare, 1, id: "safe_gem2", sellValue: 300);
            created.Add(gem);
            RaidManager manager = StartRaid(out PlayerInventory inventory);
            manager.Safe.Add(gem, 1);
            int xpBefore = GameSession.Current.Profile.Xp;

            manager.EndRaid(RaidState.Died);

            Assert.AreEqual(GameSession.Current.XpGain(RaidRewards.XpSurviveConsolation), GameSession.Current.Profile.Xp - xpBefore);
            Assert.AreEqual(0, GameSession.Current.Stats.lootValue);
        }

        [Test]
        public void TheRaidWorksOnACopy_UntilItEnds()
        {
            RaidManager manager = StartRaid(out PlayerInventory inventory);
            manager.Safe.Add(watch, 1);

            Assert.AreNotSame(GameSession.Current.SafeBox, manager.Safe);
            Assert.AreEqual(0, GameSession.Current.SafeBox.CountOf(watch));
        }

        [Test]
        public void Save_KeepsTheContentAndTheWidth_AndOldFilesStartEmpty()
        {
            ItemCatalog catalog = ItemCatalog.CreateRuntime(watch, scrap);
            created.Add(catalog);
            GameState state = GameSession.Current;
            state.ResizeSafeBox(6);
            state.SafeBox.Place(watch, 1, 5, 0, false);
            state.SafeBox.Place(scrap, 7, 0, 0, false);

            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), catalog);

            Assert.AreEqual(6, loaded.SafeBox.Width);
            Assert.AreSame(watch, loaded.SafeBox.EntryAt(5, 0).Item);
            Assert.AreEqual(7, loaded.SafeBox.CountOf(scrap));

            GameState old = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json.Replace("\"safeBox\":", "\"oldField\":").Replace("\"safeSlots\":", "\"oldSlots\":")), catalog);
            Assert.AreEqual(0, old.SafeBox.UsedSlots);
            Assert.AreEqual(4, old.SafeBox.Capacity);
        }
    }
}
