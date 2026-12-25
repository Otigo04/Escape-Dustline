using System.Linq;
using Dustline.BaseBuilding;
using Dustline.Loot;
using Dustline.Pass;
using Dustline.Profile;
using Dustline.Save;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The lasting perks of premium season passes: what they change, their limits and the save file.
    public class PerkTests
    {
        static GameState With(params string[] ids)
        {
            var state = new GameState(1000, 0);
            foreach (string id in ids)
                Assert.IsTrue(state.GrantPerk(id), id);
            return state;
        }

        [Test]
        public void EachPerkCountsOnce_UnknownOnesNever()
        {
            GameState state = With(Perks.Builder);
            Assert.IsFalse(state.GrantPerk(Perks.Builder));
            Assert.IsFalse(state.GrantPerk("nonsense"));
            Assert.AreEqual(1, state.OwnedPerks.Count);
            Assert.AreEqual(Perks.All.Length, Perks.All.Select(p => p.Id).Distinct().Count());
        }

        [Test]
        public void Builder_MakesUpgradesAQuarterShorter()
        {
            Assert.AreEqual(BuildingLevels.Seconds(5), With().UpgradeSeconds(5));
            for (int level = 2; level <= BuildingLevels.MaxLevel; level++)
                Assert.AreEqual(BuildingLevels.Seconds(level) * 0.75, With(Perks.Builder).UpgradeSeconds(level), 1.0);
        }

        [Test]
        public void Xp_GivesTenPercentMore_AlsoFromOrders()
        {
            int extra = Economy.LootControl.Current.ExtraXpPercent;
            int Of(int xp, int percent) => (xp * (100 + percent) + 99) / 100;
            Assert.AreEqual(Of(250, extra), With().XpGain(250));
            GameState state = With(Perks.Xp);
            Assert.AreEqual(Of(250, 10 + extra), state.XpGain(250));
            Assert.AreEqual(2, state.XpGain(1));
            Assert.AreEqual(0, state.XpGain(0));
            int before = state.Profile.Xp;
            Orders.DailyOrders.Grant(state, new Orders.OrderDef { xp = 20 });
            Assert.AreEqual(before + Of(20, 10 + extra), state.Profile.Xp);
        }

        [Test]
        public void Forge_AddsToTheForgeLevel_NeverBelowTheFloor()
        {
            GameState state = With(Perks.Forge);
            Assert.AreEqual(1f, With().CraftTimeFactor(1), 1e-4f);
            Assert.AreEqual(0.8f, state.CraftTimeFactor(1), 1e-4f);
            Assert.AreEqual(0.44f, state.CraftTimeFactor(10), 1e-4f);
            for (int level = 1; level <= BuildingLevels.MaxLevel; level++)
                Assert.GreaterOrEqual(state.CraftTimeFactor(level), Perks.CraftTimeFloor);
            StringAssert.Contains("20% faster", state.BuildingEffect("weapon_forge", 1));
        }

        [Test]
        public void Shelves_AddTwentyFourCells_AndSurviveTheSave()
        {
            GameState state = With();
            int before = state.Storage.Capacity;
            state.GrantPerk(Perks.Shelves);
            Assert.AreEqual(before + 24, state.Storage.Capacity);
            StringAssert.StartsWith((before + 24).ToString(), state.BuildingEffect("storage", 1));

            GameState loaded = GameState.FromSaveData(state.ToSaveData(), null);
            Assert.IsTrue(loaded.HasPerk(Perks.Shelves));
            Assert.AreEqual(before + 24, loaded.Storage.Capacity);
        }

        [Test]
        public void Trader_AddsFivePercent_AndTheSumIsCapped()
        {
            Assert.AreEqual(0, With().SellBonus);
            GameState state = With(Perks.Trader);
            Assert.AreEqual(50, state.SellBonus);
            state.Renown.Restore(Renown.SellBonusLevelCap, 0, 0);
            Assert.AreEqual(Perks.SellPermilleLimit, state.SellBonus);
            Assert.Less(1f + Perks.SellPermilleLimit / 1000f, Economy.PriceRules.MaxSellFactor, "buying to resell never pays");
        }

        [Test]
        public void Gift_PaysHalfAgainAsManyCoins_NotMoreCrystals()
        {
            GameState state = With(Perks.Gift);
            int coins = state.Wallet.Coins;
            state.Daily.Restore(99, 6);
            Assert.AreEqual(7, state.Daily.Claim(100, state.Wallet, state.DailyExtraPercent));
            Assert.AreEqual(coins + 300, state.Wallet.Coins);
            Assert.AreEqual(10, state.Wallet.Crystals);
            Assert.AreEqual(0, With().DailyExtraPercent);
        }

        [Test]
        public void Repair_CostsAQuarterLess()
        {
            ItemDefinition rifle = ItemDefinition.CreateRuntime("Rifle", ItemCategory.Equipment, Rarity.Epic, 1, "perk_test_rifle", 300, equipSlot: EquipSlot.Weapon);
            int full = GearWear.RepairCost(rifle, 0.5f);
            Assert.AreEqual(full, With().RepairCost(rifle, 0.5f));
            Assert.AreEqual(full * 0.75, With(Perks.Repair).RepairCost(rifle, 0.5f), 1.0);
            Assert.AreEqual(0, With(Perks.Repair).RepairCost(rifle, 0f));
        }

        [Test]
        public void OwnedPerk_InALaterSeason_PaysACrateInstead()
        {
            GameState state = With();
            var pay = new GameStateRewards(state, ItemCatalog.CreateRuntime(), UnityEngine.ScriptableObject.CreateInstance<CosmeticCatalog>());
            var perk = new PassReward { kind = "PERK", id = Perks.Builder, count = 1 };
            pay.Grant(perk);
            Assert.AreEqual(0, state.StoreSave.Crates(Perks.ReplacementCrate));
            pay.Grant(perk);
            Assert.AreEqual(1, state.StoreSave.Crates(Perks.ReplacementCrate));
            Assert.IsNotNull(Economy.Crates.Get(Perks.ReplacementCrate));
        }

        [Test]
        public void ANewSeason_KeepsThePerks_AndOldFilesHaveNone()
        {
            GameState state = With(Perks.Builder);
            state.PassSave.premium = true;
            state.PassSave.instantPaid = true;
            state.PassSave.Reset("next", "1.0.0");
            Assert.IsTrue(state.HasPerk(Perks.Builder));
            Assert.IsFalse(state.PassSave.instantPaid);

            SaveData old = new GameState(10, 0).ToSaveData();
            old.perks = null;
            Assert.AreEqual(0, GameState.FromSaveData(old, null).OwnedPerks.Count);
        }
    }
}
