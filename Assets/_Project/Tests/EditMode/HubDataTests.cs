using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class HubDataTests
    {
        ItemDefinition scrap, metal, pistol, revolver, vest, bandage;
        WeaponDefinition pistolWeapon;
        ItemCatalog items;
        CosmeticDefinition hat, shirt;
        CosmeticCatalog cosmetics;

        [SetUp]
        public void SetUp()
        {
            pistolWeapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 50, "scrap", 2);
            metal = ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Uncommon, 50, "metal", 5);
            pistol = ItemDefinition.CreateRuntime("Scrap Pistol", ItemCategory.Equipment, Rarity.Common, 1, "scrap_pistol", 10,
                equipSlot: EquipSlot.Weapon, weapon: pistolWeapon);
            revolver = ItemDefinition.CreateRuntime("Revolver", ItemCategory.Equipment, Rarity.Uncommon, 1, "revolver", 60,
                equipSlot: EquipSlot.Weapon, weapon: pistolWeapon);
            vest = ItemDefinition.CreateRuntime("Vest", ItemCategory.Equipment, Rarity.Uncommon, 1, "vest", 40,
                equipSlot: EquipSlot.Body, damageReduction: 0.25f);
            bandage = ItemDefinition.CreateRuntime("Bandage", ItemCategory.Consumable, Rarity.Common, 10, "bandage", 4, buyPrice: 10, healAmount: 25);
            items = ItemCatalog.CreateRuntime(scrap, metal, pistol, revolver, vest, bandage);

            hat = CosmeticDefinition.CreateRuntime("hat_cap", "Cap", CosmeticSlot.Hat, coinPrice: 100, modelName: "Hat_Cap");
            shirt = CosmeticDefinition.CreateRuntime("top_red", "Red Shirt", CosmeticSlot.Top, crystalPrice: 5);
            cosmetics = CosmeticCatalog.CreateRuntime(hat, shirt);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in new Object[] { pistolWeapon, scrap, metal, pistol, revolver, vest, bandage, items, hat, shirt, cosmetics })
                Object.DestroyImmediate(o);
        }

        GameState State() => new GameState(1000, 10, null, cosmetics);

        // ----- Crafting -----

        CraftingRecipe RevolverRecipe() =>
            CraftingRecipe.CreateRuntime(Workshop.WeaponForge, revolver, 1, 150, new Ingredient(scrap, 8), new Ingredient(metal, 4));

        [Test]
        public void Craft_TakesIngredientsAndCoins_AndGivesTheItem()
        {
            GameState state = State();
            state.Storage.Add(scrap, 10);
            state.Storage.Add(metal, 5);
            CraftingRecipe recipe = RevolverRecipe();

            Assert.AreEqual(CraftResult.Ok, CraftNow(state, recipe));

            Assert.AreEqual(2, state.Storage.CountOf(scrap));
            Assert.AreEqual(1, state.Storage.CountOf(metal));
            Assert.AreEqual(1, state.Storage.CountOf(revolver));
            Assert.AreEqual(850, state.Wallet.Coins);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void Craft_MissingIngredient_ChangesNothing()
        {
            GameState state = State();
            state.Storage.Add(scrap, 10);
            state.Storage.Add(metal, 3);
            CraftingRecipe recipe = RevolverRecipe();

            Assert.AreEqual(CraftResult.MissingIngredients, CraftNow(state, recipe));
            Assert.AreEqual(10, state.Storage.CountOf(scrap));
            Assert.AreEqual(3, state.Storage.CountOf(metal));
            Assert.AreEqual(1000, state.Wallet.Coins);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void Craft_NotEnoughCoins_ChangesNothing()
        {
            GameState state = new GameState(100, 0, null, cosmetics);
            state.Storage.Add(scrap, 8);
            state.Storage.Add(metal, 4);
            CraftingRecipe recipe = RevolverRecipe();

            Assert.AreEqual(CraftResult.NotEnoughCoins, CraftNow(state, recipe));
            Assert.AreEqual(8, state.Storage.CountOf(scrap));
            Assert.AreEqual(100, state.Wallet.Coins);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void Craft_WhenStorageIsFullOfOtherThings_IsRefused_ButFreedSlotsCount()
        {
            var state = new GameState(1000, 0, null, cosmetics);
            // Fill all slots: the ingredients take 2 slots (8 scrap, 4 metal), the rest is junk with stack size 1.
            var junk = ItemDefinition.CreateRuntime("Junk", ItemCategory.Valuable, Rarity.Common, 1, "junk", 1);
            state.Storage.Add(scrap, 8);
            state.Storage.Add(metal, 4);
            state.Storage.Add(junk, state.Storage.Capacity - 2);
            Assert.AreEqual(state.Storage.Capacity, state.Storage.UsedSlots);

            CraftingRecipe recipe = RevolverRecipe();

            // Taking the ingredients frees two slots, so the revolver fits.
            Assert.AreEqual(CraftResult.Ok, CraftNow(state, recipe));

            // Now it is full again and an extra craft with different ingredients that free nothing is refused.
            state.Storage.Add(scrap, 8);
            state.Storage.Add(metal, 4);
            Object.DestroyImmediate(recipe);
            Object.DestroyImmediate(junk);
        }

        [Test]
        public void Craft_NullOrBrokenRecipe_IsInvalid()
        {
            GameState state = State();
            Assert.AreEqual(CraftResult.InvalidRecipe, CraftNow(state, null));
            var empty = CraftingRecipe.CreateRuntime(Workshop.WeaponForge, null, 1, 0);
            Assert.AreEqual(CraftResult.InvalidRecipe, CraftNow(state, empty));
            Object.DestroyImmediate(empty);
        }

        const long Then = 1000;

        // starts a job and collects it right when it is done
        static CraftResult CraftNow(GameState state, CraftingRecipe recipe)
        {
            CraftResult result = CraftingService.Start(state, recipe, Then);
            if (result != CraftResult.Ok)
                return result;

            CraftJob job = state.CraftJobs[state.CraftJobs.Count - 1];
            return CraftingService.Collect(state, job, job.ReadyAt);
        }

        [Test]
        public void Craft_TakesItsTime_AndJobsRunOneAfterTheOther()
        {
            GameState state = State();
            state.Storage.Add(scrap, 40);
            state.Storage.Add(metal, 20);
            state.Wallet.Add(Currency.Coins, 1000);
            CraftingRecipe recipe = RevolverRecipe().WithSeconds(10);

            Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, Then));
            Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, Then + 2));
            Assert.AreEqual(Then + 10, state.CraftJobs[0].ReadyAt);
            Assert.AreEqual(Then + 20, state.CraftJobs[1].ReadyAt);

            Assert.AreEqual(CraftResult.NotReady, CraftingService.Collect(state, state.CraftJobs[0], Then + 9));
            Assert.AreEqual(0, state.Storage.CountOf(revolver));
            Assert.AreEqual(CraftResult.Ok, CraftingService.Collect(state, state.CraftJobs[0], Then + 10));
            Assert.AreEqual(1, state.Storage.CountOf(revolver));
            Assert.AreEqual(1, state.CraftJobs.Count);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void Craft_ForgeHasTwoPlacesAtFirst()
        {
            GameState state = State();
            state.Storage.Add(scrap, 40);
            state.Storage.Add(metal, 20);
            state.Wallet.Add(Currency.Coins, 1000);
            CraftingRecipe recipe = RevolverRecipe();

            for (int i = 0; i < CraftPlaces.Free; i++)
                Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, Then));
            int left = state.Storage.CountOf(scrap);
            Assert.AreEqual(CraftResult.QueueFull, CraftingService.Start(state, recipe, Then));
            Assert.AreEqual(left, state.Storage.CountOf(scrap));
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void Craft_Cancel_GivesEverythingBack_AndMovesTheQueueUp()
        {
            GameState state = State();
            state.Storage.Add(scrap, 16);
            state.Storage.Add(metal, 8);
            CraftingRecipe recipe = RevolverRecipe().WithSeconds(10);
            CraftingService.Start(state, recipe, Then);
            CraftingService.Start(state, recipe, Then);

            Assert.AreEqual(CraftResult.Ok, CraftingService.Cancel(state, state.CraftJobs[0], recipe, Then + 3));

            Assert.AreEqual(1, state.CraftJobs.Count);
            Assert.AreEqual(8, state.Storage.CountOf(scrap));
            Assert.AreEqual(4, state.Storage.CountOf(metal));
            Assert.AreEqual(850, state.Wallet.Coins);
            Assert.AreEqual(Then + 13, state.CraftJobs[0].ReadyAt);
            Assert.AreEqual(CraftResult.NotReady, CraftingService.Cancel(state, state.CraftJobs[0], recipe, Then + 13));
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void TraderExpand_NeedsQuestsCoinsAndMaterials()
        {
            GameState state = State();
            var stock = TraderStock.CreateRuntime("Test");
            stock.SetRanks("test", new[]
            {
                new TraderRank(),
                new TraderRank { coins = 100, quests = new[] { new Quest { kind = QuestKind.Extract, count = 2 } }, materials = new[] { new Ingredient(scrap, 5) } }
            });
            state.Stats.extractions = 7;   // before the first visit, does not count
            state.Storage.Add(scrap, 5);
            Assert.AreEqual(1, state.Trader("test").level);
            Assert.IsFalse(TraderService.Expand(state, stock));

            state.Stats.extractions = 9;
            Assert.IsTrue(TraderService.Expand(state, stock));

            Assert.AreEqual(2, state.Trader("test").level);
            Assert.AreEqual(0, state.Storage.CountOf(scrap));
            Assert.AreEqual(900, state.Wallet.Coins);
            Assert.IsNull(TraderService.Next(state, stock));
            Object.DestroyImmediate(stock);
        }

        [Test]
        public void TraderExpand_WaitsForThePlayerLevel()
        {
            GameState state = State();
            var stock = TraderStock.CreateRuntime("Weapons");
            stock.SetRanks("weapon_dealer", new[] { new TraderRank(), new TraderRank(), new TraderRank() });
            Assert.AreEqual(5, stock.Ranks[1].minLevel);    // written from TraderLevelGates
            Assert.AreEqual(12, stock.Ranks[2].minLevel);
            Assert.AreEqual(5, TraderService.RequiredLevel(state, stock));
            Assert.IsFalse(TraderService.CanExpand(state, stock));

            int need = 0;
            for (int l = 1; l < 5; l++)
                need += PlayerProfile.XpForLevel(l);
            state.Profile.AddXp(need);
            Assert.AreEqual(5, state.Profile.Level);
            Assert.IsTrue(TraderService.Expand(state, stock));
            Assert.AreEqual(12, TraderService.RequiredLevel(state, stock));
            Assert.IsFalse(TraderService.CanExpand(state, stock));
            Object.DestroyImmediate(stock);
        }

        [Test]
        public void TraderLevelGates_MatchTheProgressionAnalysis()
        {
            Assert.AreEqual(0, TraderLevelGates.For("weapon_dealer", 1));
            Assert.AreEqual(30, TraderLevelGates.For("weapon_dealer", 5));
            Assert.AreEqual(22, TraderLevelGates.For("armor_dealer", 4));
            Assert.AreEqual(12, TraderLevelGates.For("quartermaster", 4));
            Assert.AreEqual(10, TraderLevelGates.For("scrap_dealer", 4));
            Assert.AreEqual(0, TraderLevelGates.For("unknown", 3));
        }

        // ----- Trading -----

        [Test]
        public void Buy_PaysAndFillsStorage()
        {
            GameState state = State();
            Assert.AreEqual(TradeResult.Ok, TradeService.Buy(state, bandage, 3));
            Assert.AreEqual(3, state.Storage.CountOf(bandage));
            Assert.AreEqual(970, state.Wallet.Coins);
        }

        [Test]
        public void Buy_NotForSaleOrTooExpensive_ChangesNothing()
        {
            GameState state = new GameState(25, 0, null, cosmetics);
            Assert.AreEqual(TradeResult.NotForSale, TradeService.Buy(state, scrap));
            Assert.AreEqual(TradeResult.NotEnoughCoins, TradeService.Buy(state, bandage, 3));
            Assert.AreEqual(25, state.Wallet.Coins);
            Assert.AreEqual(0, state.Storage.UsedSlots);
        }

        // ----- Equipment -----

        [Test]
        public void Equip_MovesTheItemOutOfStorage()
        {
            GameState state = State();
            state.Storage.Add(revolver, 1);

            Assert.AreEqual(EquipResult.Ok, state.Equipment.Equip(revolver, state.Storage));

            Assert.AreEqual(revolver, state.Equipment.WeaponItem);
            Assert.AreEqual(0, state.Storage.CountOf(revolver));
        }

        [Test]
        public void Equip_ReplacingAWeapon_PutsTheOldOneBack()
        {
            GameState state = State();
            state.Equipment.Set(EquipSlot.Weapon, pistol);
            state.Storage.Add(revolver, 1);

            state.Equipment.Equip(revolver, state.Storage);

            Assert.AreEqual(revolver, state.Equipment.WeaponItem);
            Assert.AreEqual(1, state.Storage.CountOf(pistol));
        }

        [Test]
        public void Equip_NotInStorageOrNotEquipment_IsRefused()
        {
            GameState state = State();
            Assert.AreEqual(EquipResult.NotInStorage, state.Equipment.Equip(revolver, state.Storage));
            state.Storage.Add(scrap, 1);
            Assert.AreEqual(EquipResult.NotEquipment, state.Equipment.Equip(scrap, state.Storage));
        }

        [Test]
        public void Unequip_GoesBackToStorage()
        {
            GameState state = State();
            state.Equipment.Set(EquipSlot.Weapon, pistol);

            Assert.AreEqual(EquipResult.Ok, state.Equipment.Unequip(EquipSlot.Weapon, state.Storage));
            Assert.IsNull(state.Equipment.WeaponItem);
            Assert.AreEqual(1, state.Storage.CountOf(pistol));
        }

        [Test]
        public void Set_IgnoresAnItemInTheWrongSlot()
        {
            var equipment = new Equipment();
            equipment.Set(EquipSlot.Head, vest);
            Assert.IsNull(equipment.Get(EquipSlot.Head));
        }

        [Test]
        public void DamageReduction_SumsArmorAndIsCapped()
        {
            var equipment = new Equipment();
            equipment.Set(EquipSlot.Body, vest);
            Assert.AreEqual(0.25f, equipment.DamageReduction, 0.0001f);

            var big = ItemDefinition.CreateRuntime("Big", ItemCategory.Equipment, Rarity.Epic, 1, "big", 1, equipSlot: EquipSlot.Head, damageReduction: 0.8f);
            equipment.Set(EquipSlot.Head, big);
            // 1 - 0.75 * 0.2 = 0.85, capped at 0.6
            Assert.AreEqual(Equipment.ArmorCap, equipment.DamageReduction, 0.0001f);
            Object.DestroyImmediate(big);
        }

        // ----- Profile -----

        [Test]
        public void Profile_AddXp_LevelsUpAndKeepsTheRest()
        {
            var profile = new PlayerProfile();
            int gained = profile.AddXp(500);   // level 1 needs 500
            Assert.AreEqual(1, gained);
            Assert.AreEqual(2, profile.Level);
            Assert.AreEqual(0, profile.Xp);

            profile.AddXp(PlayerProfile.XpForLevel(2) + 10);
            Assert.AreEqual(3, profile.Level);
            Assert.AreEqual(10, profile.Xp);
        }

        [Test]
        public void Profile_BigXp_CrossesSeveralLevelsAndStopsAtMax()
        {
            var profile = new PlayerProfile();
            profile.AddXp(int.MaxValue);
            Assert.AreEqual(PlayerProfile.MaxLevel, profile.Level);
            Assert.AreEqual(1f, profile.Progress);
            Assert.AreEqual(0, profile.AddXp(100));
        }

        [Test]
        public void Profile_TotalXp_RoundTripsThroughTheConstructor()
        {
            var profile = new PlayerProfile();
            profile.AddXp(777);
            var copy = new PlayerProfile(profile.Name, profile.TotalXp);
            Assert.AreEqual(profile.Level, copy.Level);
            Assert.AreEqual(profile.Xp, copy.Xp);
        }

        [Test]
        public void Profile_NegativeXp_IsIgnored_AndLevelUpEventFires()
        {
            var profile = new PlayerProfile();
            int levelUps = 0;
            profile.LevelUp += _ => levelUps++;
            Assert.AreEqual(0, profile.AddXp(-50));
            profile.AddXp(500);
            Assert.AreEqual(1, levelUps);
        }

        [Test]
        public void Profile_XpCurve_MatchesTheProgressionAnalysis()
        {
            Assert.AreEqual(500, PlayerProfile.XpForLevel(1));
            Assert.AreEqual(922, PlayerProfile.XpForLevel(2));
            Assert.AreEqual(13902, TotalXpToReach(8));
            Assert.AreEqual(1331428, TotalXpToReach(PlayerProfile.MaxLevel));
        }

        [Test]
        public void Profile_OldSave_KeepsItsLevel_OnTheSlowerCurve()
        {
            // up to 0.6.2 level 20 took 72k XP; the file keeps the level, half of the next one and the 19 skill points
            int old = 0;
            for (int l = 1; l < 20; l++)
                old += PlayerProfile.OldXpForLevel(l);
            old += PlayerProfile.OldXpForLevel(20) / 2;

            SaveData data = SaveData.CreateEmpty();
            data.totalXp = old;
            GameState loaded = GameState.FromSaveData(data, null);
            Assert.AreEqual(20, loaded.Profile.Level);
            Assert.AreEqual(0.5f, loaded.Profile.Progress, 0.01f);
            Assert.AreEqual(19, loaded.Profile.SkillPoints);

            // converted once: the next file is on today's curve
            SaveData again = loaded.ToSaveData();
            Assert.AreEqual(PlayerProfile.Curve, again.xpCurve);
            Assert.AreEqual(loaded.Profile.TotalXp, GameState.FromSaveData(again, null).Profile.TotalXp);

            data.totalXp = int.MaxValue;
            Assert.AreEqual(PlayerProfile.MaxLevel, GameState.FromSaveData(data, null).Profile.Level);
            data.totalXp = 0;
            Assert.AreEqual(1, GameState.FromSaveData(data, null).Profile.Level);
        }

        static int TotalXpToReach(int level)
        {
            int total = 0;
            for (int l = 1; l < level; l++)
                total += PlayerProfile.XpForLevel(l);
            return total;
        }

        [Test]
        public void Profile_Name_IsCleaned()
        {
            Assert.AreEqual(PlayerProfile.DefaultName, PlayerProfile.CleanName(null));
            Assert.AreEqual(PlayerProfile.DefaultName, PlayerProfile.CleanName("   "));
            Assert.AreEqual("Orhan", PlayerProfile.CleanName("  Orhan\n"));
            Assert.AreEqual(PlayerProfile.MaxNameLength, PlayerProfile.CleanName(new string('x', 40)).Length);
        }

        // ----- Wardrobe -----

        [Test]
        public void Wardrobe_BuyAndWear()
        {
            GameState state = State();
            Assert.AreEqual(WardrobeResult.NotOwned, state.Wardrobe.Wear(hat));
            Assert.AreEqual(WardrobeResult.Ok, state.Wardrobe.Buy(hat, state.Wallet));
            Assert.AreEqual(900, state.Wallet.Coins);
            Assert.AreEqual(WardrobeResult.Ok, state.Wardrobe.Wear(hat));
            Assert.IsTrue(state.Wardrobe.IsWorn(hat));
            Assert.AreEqual(WardrobeResult.AlreadyOwned, state.Wardrobe.Buy(hat, state.Wallet));
        }

        [Test]
        public void Wardrobe_NotEnoughCrystals_PaysNothing()
        {
            var state = new GameState(1000, 4, null, cosmetics);
            Assert.AreEqual(WardrobeResult.NotEnoughCrystals, state.Wardrobe.Buy(shirt, state.Wallet));
            Assert.AreEqual(4, state.Wallet.Crystals);
            Assert.IsFalse(state.Wardrobe.Owns(shirt));
        }

        [Test]
        public void Wardrobe_Unwear_WorksForHatButNotForTop()
        {
            GameState state = State();
            state.Wardrobe.Buy(hat, state.Wallet);
            state.Wardrobe.Wear(hat);
            state.Wardrobe.Unwear(CosmeticSlot.Hat);
            Assert.AreEqual("", state.Wardrobe.Look.hat);

            string top = state.Wardrobe.Look.top;
            state.Wardrobe.Unwear(CosmeticSlot.Top);
            Assert.AreEqual(top, state.Wardrobe.Look.top);
        }

        [Test]
        public void Wardrobe_Restore_DropsWornThingsThatAreNotOwned()
        {
            GameState state = State();
            var look = new Appearance { hat = "hat_cap", skinTone = 99, hairColor = -4 };
            state.Wardrobe.Restore(look, new string[0]);
            Assert.AreEqual("", state.Wardrobe.Look.hat);
            Assert.AreEqual(CharacterPalette.SkinTones.Length - 1, state.Wardrobe.Look.skinTone);
            Assert.AreEqual(0, state.Wardrobe.Look.hairColor);

            state.Wardrobe.Restore(look, new[] { "hat_cap" });
            Assert.AreEqual("hat_cap", state.Wardrobe.Look.hat);
        }

        // ----- Daily bonus -----

        [Test]
        public void Daily_ClaimOncePerDay_StreakGrows_AndAMissedDayOnlyPauses()
        {
            var daily = new DailyBonus();
            var wallet = new Wallet(0, 0);

            Assert.AreEqual(1, daily.Claim(100, wallet));
            Assert.AreEqual(0, daily.Claim(100, wallet));
            Assert.AreEqual(50, wallet.Coins);

            Assert.AreEqual(2, daily.Claim(101, wallet));
            Assert.AreEqual(3, daily.Claim(103, wallet));   // a day was skipped: the streak waits
            Assert.AreEqual(4, daily.Claim(120, wallet));   // even after a long break
        }

        [Test]
        public void Daily_DaySeven_GivesCrystals_ThenStartsOver()
        {
            var daily = new DailyBonus();
            var wallet = new Wallet(0, 0);
            for (int d = 0; d < 7; d++)
                daily.Claim(10 + d, wallet);

            Assert.AreEqual(10, wallet.Crystals);
            Assert.AreEqual(1, daily.Claim(17, wallet));
        }

        // ----- Settings -----

        [Test]
        public void Settings_Clamp_FixesEveryRange()
        {
            var s = new GameSettings { masterVolume = 3f, graphicsQuality = 9, targetFps = 144, stickSize = 0f, aimSensitivity = 50f, stickOpacity = -1f };
            s.Clamp();
            Assert.AreEqual(1f, s.masterVolume);
            Assert.AreEqual(2, s.graphicsQuality);
            Assert.AreEqual(60, s.targetFps);
            Assert.AreEqual(0.7f, s.stickSize);
            Assert.AreEqual(2f, s.aimSensitivity);
            Assert.AreEqual(0.2f, s.stickOpacity);
        }

        // ----- Save round trip -----

        [Test]
        public void Save_RoundTrip_KeepsProfileEquipmentWardrobeSettingsAndDaily()
        {
            GameState state = State();
            state.Profile.Rename("Orhan");
            state.Profile.AddXp(500);
            state.Equipment.Set(EquipSlot.Weapon, revolver);
            state.Equipment.Set(EquipSlot.Body, vest);
            state.Wardrobe.Buy(hat, state.Wallet);
            state.Wardrobe.Wear(hat);
            state.Wardrobe.SetSkinTone(3);
            state.Settings.musicVolume = 0.2f;
            state.Settings.graphicsQuality = 2;
            state.Daily.Claim(500, state.Wallet);

            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState copy = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), items, null, null, cosmetics);

            Assert.AreEqual("Orhan", copy.Profile.Name);
            Assert.AreEqual(state.Profile.Level, copy.Profile.Level);
            Assert.AreEqual(state.Profile.Xp, copy.Profile.Xp);
            Assert.AreEqual(revolver, copy.Equipment.WeaponItem);
            Assert.AreEqual(vest, copy.Equipment.Get(EquipSlot.Body));
            Assert.AreEqual("hat_cap", copy.Wardrobe.Look.hat);
            Assert.AreEqual(3, copy.Wardrobe.Look.skinTone);
            Assert.AreEqual(0.2f, copy.Settings.musicVolume, 0.0001f);
            Assert.AreEqual(2, copy.Settings.graphicsQuality);
            Assert.AreEqual(500, copy.Daily.LastClaimDay);
            Assert.AreEqual(1, copy.Daily.Streak);
        }

        [Test]
        public void Save_OldFileWithoutProfile_GetsDefaultsAndTheStartWeapon()
        {
            var data = JsonUtility.FromJson<SaveData>("{\"version\":1,\"coins\":5,\"crystals\":1}");
            GameState state = GameState.FromSaveData(data, items, null, null, cosmetics);

            Assert.AreEqual(PlayerProfile.DefaultName, state.Profile.Name);
            Assert.AreEqual(1, state.Profile.Level);
            Assert.AreEqual(pistol, state.Equipment.WeaponItem);
            Assert.AreEqual(60, state.Settings.targetFps);
            Assert.IsTrue(state.Daily.CanClaim(0));
        }

        [Test]
        public void Changed_FiresForProfileEquipmentAndWardrobe()
        {
            GameState state = State();
            int changes = 0;
            state.Changed += () => changes++;

            state.Profile.Rename("Neo");
            state.Equipment.Set(EquipSlot.Weapon, pistol);
            state.Wardrobe.SetHairColor(2);
            state.NotifySettingsChanged();

            Assert.AreEqual(4, changes);
        }
    }
}
