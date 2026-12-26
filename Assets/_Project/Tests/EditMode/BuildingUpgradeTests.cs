using Dustline.BaseBuilding;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // B5 / T4: building upgrades with coins, materials, a level gate and a real-time timer.
    public class BuildingUpgradeTests
    {
        const long Then = 1_800_000_000;

        ItemDefinition metal;
        ItemDefinition electronics;
        ItemDefinition crate;

        [SetUp]
        public void SetUp()
        {
            metal = ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Common, 50, id: "metal", sellValue: 5);
            electronics = ItemDefinition.CreateRuntime("Electronics", ItemCategory.Material, Rarity.Common, 30, id: "electronics", sellValue: 12);
            crate = ItemDefinition.CreateRuntime("Crate", ItemCategory.Material, Rarity.Common, 1, id: "crate", sellValue: 10);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(metal);
            Object.DestroyImmediate(electronics);
            Object.DestroyImmediate(crate);
        }

        static void ReachLevel(GameState state, int level)
        {
            while (state.Profile.Level < level)
                state.Profile.AddXp(state.Profile.XpToNext, silent: true);
        }

        // A player who can afford the next upgrade of everything.
        GameState RichState(int playerLevel = 50)
        {
            var state = new GameState(0, 0);
            ReachLevel(state, playerLevel);
            state.Wallet.Add(Currency.Coins, 1_000_000);
            state.Storage.Add(metal, 2000);
            state.Storage.Add(electronics, 600);
            return state;
        }

        [Test]
        public void Table_FollowsTheProposal()
        {
            Assert.AreEqual(0, BuildingLevels.CoinCost(1));
            Assert.AreEqual(500, BuildingLevels.CoinCost(2));
            Assert.AreEqual(875, BuildingLevels.CoinCost(3));
            Assert.AreEqual(43982, BuildingLevels.CoinCost(10));
            Assert.AreEqual(5 * 60, BuildingLevels.Seconds(2));
            Assert.AreEqual(24 * 3600, BuildingLevels.Seconds(10));
            Assert.AreEqual(2, BuildingLevels.RequiredPlayerLevel(2));
            Assert.AreEqual(38, BuildingLevels.RequiredPlayerLevel(10));
            // about 10 % of the coins as materials
            Assert.AreEqual(6, BuildingLevels.MetalCost(2));
            Assert.AreEqual(2, BuildingLevels.ElectronicsCost(2));
            for (int level = 3; level <= BuildingLevels.MaxLevel; level++)
            {
                Assert.Greater(BuildingLevels.CoinCost(level), BuildingLevels.CoinCost(level - 1));
                Assert.Greater(BuildingLevels.Seconds(level), BuildingLevels.Seconds(level - 1));
                Assert.Greater(BuildingLevels.RequiredPlayerLevel(level), BuildingLevels.RequiredPlayerLevel(level - 1));
            }
        }

        [Test]
        public void Upgrade_TakesCostOnce_AndFinishesAfterTheTime()
        {
            GameState state = RichState();
            int coins = state.Wallet.Coins;

            Assert.AreEqual(UpgradeResult.Ok, BuildingService.Start(state, "weapon_forge", Then));
            Assert.AreEqual(coins - 500, state.Wallet.Coins);
            Assert.AreEqual(2000 - 6, state.Storage.CountOf(metal));
            Assert.AreEqual(600 - 2, state.Storage.CountOf(electronics));
            Assert.IsTrue(state.Buildings.IsUpgrading("weapon_forge"));
            Assert.AreEqual(1, state.Buildings.Level("weapon_forge"));

            // a second start does not pay again
            Assert.AreEqual(UpgradeResult.Busy, BuildingService.Start(state, "weapon_forge", Then));
            Assert.AreEqual(coins - 500, state.Wallet.Coins);

            Assert.AreEqual(0, state.Buildings.Complete(Then + 299));
            Assert.AreEqual(1, state.Buildings.Level("weapon_forge"));
            Assert.AreEqual(1, state.Buildings.Complete(Then + 300));
            Assert.AreEqual(2, state.Buildings.Level("weapon_forge"));
            Assert.IsFalse(state.Buildings.IsUpgrading("weapon_forge"));
        }

        [Test]
        public void Upgrade_NeedsPlayerLevel_Coins_Materials_AndAFreeBuilder()
        {
            var state = new GameState(0, 0);
            Assert.AreEqual(UpgradeResult.LevelTooLow, BuildingService.Check(state, "storage"));
            ReachLevel(state, 2);
            Assert.AreEqual(UpgradeResult.NotEnoughCoins, BuildingService.Check(state, "storage"));
            state.Wallet.Add(Currency.Coins, 500);
            Assert.AreEqual(UpgradeResult.MissingMaterials, BuildingService.Check(state, "storage"));
            state.Storage.Add(metal, 6);
            state.Storage.Add(electronics, 2);
            Assert.AreEqual(UpgradeResult.Ok, BuildingService.Check(state, "storage"));
            Assert.AreEqual(UpgradeResult.NotUpgradable, BuildingService.Check(state, "weapon_dealer"));

            GameState rich = RichState();
            Assert.AreEqual(UpgradeResult.Ok, BuildingService.Start(rich, "storage", Then));
            Assert.AreEqual(UpgradeResult.Ok, BuildingService.Start(rich, "armor_forge", Then));
            // two builders (base-plan), the third has to wait
            Assert.AreEqual(UpgradeResult.NoBuilder, BuildingService.Check(rich, "container"));
        }

        [Test]
        public void Upgrade_LevelGateBlocksHigherLevels()
        {
            GameState state = RichState(playerLevel: 4);
            Assert.AreEqual(UpgradeResult.Ok, BuildingService.Start(state, "container", Then));
            state.Buildings.Complete(Then + 10_000);
            Assert.AreEqual(UpgradeResult.Ok, BuildingService.Start(state, "container", Then + 10_000));
            state.Buildings.Complete(Then + 100_000);
            Assert.AreEqual(3, state.Buildings.Level("container"));
            // level 4 needs player level 7
            Assert.AreEqual(UpgradeResult.LevelTooLow, BuildingService.Check(state, "container"));
        }

        [Test]
        public void Upgrade_StopsAtLevelTen()
        {
            GameState state = RichState();
            long now = Then;
            for (int i = 0; i < 20; i++)
            {
                BuildingService.Start(state, "container", now);
                now += 100_000;
                state.Buildings.Complete(now);
            }

            Assert.AreEqual(BuildingLevels.MaxLevel, state.Buildings.Level("container"));
            Assert.AreEqual(UpgradeResult.MaxLevel, BuildingService.Check(state, "container"));
        }

        [Test]
        public void Skip_CostsCrystalsForTheTimeLeft()
        {
            GameState state = RichState();
            BuildingService.Start(state, "storage", Then);
            // 5 minutes left = one quarter hour = 1 crystal
            Assert.AreEqual(1, BuildingService.SkipCost(state, "storage", Then));
            Assert.AreEqual(UpgradeResult.NotEnoughCrystals, BuildingService.FinishNow(state, "storage", Then));
            state.Wallet.Add(Currency.Crystals, 1);
            Assert.AreEqual(UpgradeResult.Ok, BuildingService.FinishNow(state, "storage", Then));
            Assert.AreEqual(0, state.Wallet.Crystals);
            Assert.AreEqual(2, state.Buildings.Level("storage"));
            Assert.AreEqual(96, BuildingLevels.SkipCrystals(24 * 3600));
        }

        [Test]
        public void Save_KeepsLevelsAndRunningTimers_AndFinishesOffline()
        {
            GameState state = RichState();
            BuildingService.Start(state, "storage", Then);
            state.Buildings.Complete(Then + 300);
            BuildingService.Start(state, "storage", Then + 300);

            SaveData data = state.ToSaveData();
            string json = JsonUtility.ToJson(data);
            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), null);

            Assert.AreEqual(2, loaded.Buildings.Level("storage"));
            Assert.IsTrue(loaded.Buildings.IsUpgrading("storage"));
            Assert.AreEqual(Then + 300 + 30 * 60, loaded.Buildings.ReadyAt("storage"));
            // the game was closed for a day: the upgrade is done when the camp looks next
            loaded.Buildings.Complete(Then + 86_400);
            Assert.AreEqual(3, loaded.Buildings.Level("storage"));
        }

        [Test]
        public void Save_OldFileWithoutBuildings_StartsAtLevelOne()
        {
            SaveData data = JsonUtility.FromJson<SaveData>("{\"version\":1,\"coins\":50}");
            GameState loaded = GameState.FromSaveData(data, null);
            Assert.AreEqual(1, loaded.Buildings.Level("storage"));
            Assert.AreEqual(BuildingUpgrades.StartBuilders, loaded.Buildings.Builders);
            Assert.AreEqual(GameState.StorageCapacity, loaded.Storage.Capacity);
        }

        [Test]
        public void Storage_GrowsWithItsLevel_AndKeepsItemsAfterLoad()
        {
            GameState state = RichState();
            BuildingService.Start(state, "storage", Then);
            state.Buildings.Complete(Then + 300);
            Assert.AreEqual(BuildingLevels.StorageRows(2) * BuildingLevels.StorageColumns, state.Storage.Capacity);
            Assert.AreEqual(168, state.Storage.Capacity);

            // fill past the old size, then load: nothing may fall out
            int added = 0;
            while (state.Storage.Add(crate, 1) == 0)
                added++;
            int crates = state.Storage.CountOf(crate);
            GameState loaded = GameState.FromSaveData(state.ToSaveData(), Catalog());
            Assert.AreEqual(168, loaded.Storage.Capacity);
            Assert.AreEqual(crates, loaded.Storage.CountOf(crate));
            Assert.Greater(added, 0);
        }

        ItemCatalog Catalog()
        {
            return ItemCatalog.CreateRuntime(metal, electronics, crate);
        }

        [Test]
        public void Forge_LevelMakesCraftingFasterAndBatchesBigger()
        {
            Assert.AreEqual(3, BuildingLevels.CraftBatch(1));
            Assert.AreEqual(12, BuildingLevels.CraftBatch(3));
            Assert.AreEqual(40, BuildingLevels.CraftBatch(10));
            Assert.AreEqual(100, BuildingLevels.CraftSeconds(100, 1));
            Assert.AreEqual(55, BuildingLevels.CraftSeconds(100, 10));

            GameState state = RichState();
            Assert.AreEqual(3, CraftingService.MaxBatch(state, Workshop.WeaponForge));
            long now = Then;
            for (int i = 0; i < 3; i++)
            {
                BuildingService.Start(state, "weapon_forge", now);
                now += 100_000;
                state.Buildings.Complete(now);
            }

            Assert.AreEqual(4, state.Buildings.Level("weapon_forge"));
            Assert.AreEqual(15, CraftingService.MaxBatch(state, Workshop.WeaponForge));
            Assert.AreEqual(3, CraftingService.MaxBatch(state, Workshop.ArmorForge));
        }

        [Test]
        public void Locker_SafeSlotsGrowFromFour()
        {
            Assert.AreEqual(4, BuildingLevels.SafeSlots(1));
            Assert.AreEqual(5, BuildingLevels.SafeSlots(3));
            Assert.AreEqual(8, BuildingLevels.SafeSlots(10));
        }
    }
}
