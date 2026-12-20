using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // T3: worn gear loses durability (1 % per extraction, 25 % per death), is repaired in the forge and is never lost.
    public class GearWearTests
    {
        ItemDefinition helmet, vest, rifle, pack, scrap;
        readonly List<Object> created = new List<Object>();

        ItemDefinition Piece(string id, EquipSlot slot, int buy, float armor = 0f, int w = 1, int h = 1)
        {
            ItemDefinition item = ItemDefinition.CreateRuntime(id, ItemCategory.Equipment, Rarity.Common, 1, id: id, buyPrice: buy,
                equipSlot: slot, damageReduction: armor, size: new Vector2Int(w, h), carrySize: slot == EquipSlot.Backpack ? new Vector2Int(4, 2) : default);
            created.Add(item);
            return item;
        }

        [SetUp]
        public void SetUp()
        {
            helmet = Piece("wear_helmet", EquipSlot.Head, 600, 0.1f);
            vest = Piece("wear_vest", EquipSlot.Body, 3200, 0.3f, 2, 2);
            rifle = Piece("wear_rifle", EquipSlot.Weapon, 9000, 0f, 3, 1);
            pack = Piece("wear_pack", EquipSlot.Backpack, 500, 0f, 2, 2);
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, id: "wear_scrap");
            created.Add(scrap);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created)
                Object.DestroyImmediate(o);
            created.Clear();
            GameSession.Reset();
        }

        [Test]
        public void RepairCost_IsAFifthOfThePriceTimesTheLostShare()
        {
            Assert.AreEqual(450, GearWear.RepairCost(rifle, 0.25f));
            Assert.AreEqual(160, GearWear.RepairCost(vest, 0.25f));
            Assert.AreEqual(0, GearWear.RepairCost(rifle, 0f));
            Assert.AreEqual(1, GearWear.RepairCost(helmet, 0.001f));   // always at least one coin
        }

        [Test]
        public void ApplyWear_HitsWeaponAndArmor_NotTheBackpack_AndStopsAtBroken()
        {
            var gear = new Equipment();
            gear.Set(EquipSlot.Weapon, rifle);
            gear.Set(EquipSlot.Head, helmet);
            gear.Set(EquipSlot.Backpack, pack);

            for (int i = 0; i < 5; i++)
                gear.ApplyWear(GearWear.PerDeath);

            Assert.AreEqual(1f, gear.WearOf(EquipSlot.Weapon), 1e-4f);
            Assert.AreEqual(1f, gear.WearOf(EquipSlot.Head), 1e-4f);
            Assert.AreEqual(0f, gear.WearOf(EquipSlot.Backpack));
            Assert.IsTrue(gear.IsBroken(EquipSlot.Head));
            Assert.AreSame(helmet, gear.Get(EquipSlot.Head), "broken gear is never lost");
        }

        [Test]
        public void BrokenArmor_GivesNoProtection()
        {
            var gear = new Equipment();
            gear.Set(EquipSlot.Head, helmet);
            gear.Set(EquipSlot.Body, vest, 0.99f);
            // pieces stack multiplicatively: 1 - 0.9 * 0.7
            Assert.AreEqual(0.37f, gear.DamageReduction, 1e-4f, "worn but not broken still protects fully");

            gear.SetWear(EquipSlot.Body, 1f);
            Assert.AreEqual(0.1f, gear.DamageReduction, 1e-4f);
        }

        [Test]
        public void BrokenWeapon_IsNotUsed()
        {
            WeaponDefinition data = ScriptableObject.CreateInstance<WeaponDefinition>();
            created.Add(data);
            ItemDefinition gun = ItemDefinition.CreateRuntime("Gun", ItemCategory.Equipment, Rarity.Common, 1, id: "wear_gun",
                equipSlot: EquipSlot.Weapon, weapon: data);
            created.Add(gun);
            var gear = new Equipment();
            gear.Set(EquipSlot.Weapon, gun, 0.5f);
            Assert.AreSame(data, gear.Weapon);

            gear.SetWear(EquipSlot.Weapon, 1f);
            Assert.IsNull(gear.Weapon);
            Assert.AreSame(gun, gear.WeaponItem);
        }

        [Test]
        public void WornPieces_KeepTheirWear_InTheGrids()
        {
            var a = new GridInventory(6, 4);
            var b = new GridInventory(6, 4);
            a.Add(new ItemStack(helmet, 1, 0.3f));
            a.Add(helmet, 1);

            Assert.AreEqual(2, a.UsedSlots);
            Assert.AreEqual(0.3f, a.Clone().Entries[0].Wear, 1e-4f);

            Assert.AreEqual(1, a.MoveTo(a.Entries[0], b));
            Assert.AreEqual(0.3f, b.Entries[0].Wear, 1e-4f);
            Assert.AreEqual(0.3f, b.Snapshot()[0].Wear, 1e-4f);
        }

        [Test]
        public void RaidGear_SwapKeepsTheWearOfBothPieces_AndRefusesBrokenOnes()
        {
            ItemDefinition other = Piece("wear_helmet2", EquipSlot.Head, 900, 0.15f);
            var gear = new Equipment();
            gear.Set(EquipSlot.Head, helmet, 0.5f);
            var backpack = new GridInventory(4, 2);
            var ground = new GridInventory(6, 4);
            ground.Add(new ItemStack(other, 1, 0.2f));

            Assert.AreEqual(RaidGearResult.Ok, RaidGear.Equip(gear, backpack, ground, ground.Entries[0]));
            Assert.AreEqual(0.2f, gear.WearOf(EquipSlot.Head), 1e-4f);
            Assert.AreEqual(0.5f, backpack.Entries[0].Wear, 1e-4f);

            backpack.Entries[0].Wear = 1f;
            Assert.AreEqual(RaidGearResult.Broken, RaidGear.Equip(gear, backpack, ground, backpack.Entries[0]));

            Assert.AreEqual(RaidGearResult.Ok, RaidGear.TakeOff(gear, backpack, ground, EquipSlot.Head));
            Assert.AreEqual(0.2f, backpack.Find(i => i == other).Wear, 1e-4f);
        }

        [Test]
        public void Equipment_EquipFromStorage_TakesTheLeastWornPiece_AndUnequipKeepsWear()
        {
            var gear = new Equipment();
            var storage = new GridInventory(8, 4);
            storage.Add(new ItemStack(helmet, 1, 0.6f));
            storage.Add(new ItemStack(helmet, 1, 0.1f));

            Assert.AreEqual(EquipResult.Ok, gear.Equip(helmet, storage));
            Assert.AreEqual(0.1f, gear.WearOf(EquipSlot.Head), 1e-4f);
            Assert.AreEqual(0.6f, storage.Entries[0].Wear, 1e-4f);

            Assert.AreEqual(EquipResult.Ok, gear.Unequip(EquipSlot.Head, storage));
            Assert.AreEqual(2, storage.CountOf(helmet));
            float total = 0f;
            foreach (GridInventory.Entry e in storage.Entries)
                total += e.Wear;
            Assert.AreEqual(0.7f, total, 1e-4f);
        }

        [Test]
        public void Equipment_RefusesABrokenPieceFromStorage()
        {
            var gear = new Equipment();
            var storage = new GridInventory(8, 4);
            storage.Add(new ItemStack(helmet, 1, 1f));

            Assert.AreEqual(EquipResult.Broken, gear.Equip(helmet, storage));
            Assert.AreEqual(1, storage.CountOf(helmet));
        }

        [Test]
        public void Save_KeepsTheWear_AndOldFilesAreLikeNew()
        {
            ItemCatalog catalog = ItemCatalog.CreateRuntime(helmet, vest, rifle, scrap);
            created.Add(catalog);
            GameState state = GameState.CreateNew();
            state.Equipment.Set(EquipSlot.Body, vest, 0.26f);
            state.Storage.Add(new ItemStack(helmet, 1, 0.5f));
            state.Backpack.Add(new ItemStack(rifle, 1, 0.75f));

            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), catalog);

            Assert.AreEqual(0.26f, loaded.Equipment.WearOf(EquipSlot.Body), 1e-4f);
            Assert.AreEqual(0.5f, loaded.Storage.Find(i => i == helmet).Wear, 1e-4f);
            Assert.AreEqual(0.75f, loaded.Backpack.Find(i => i == rifle).Wear, 1e-4f);

            // a file from before gear wear has no "wear" at all
            string old = json.Replace("\"wear\":", "\"oldField\":");
            GameState fresh = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(old), catalog);
            Assert.AreEqual(0f, fresh.Equipment.WearOf(EquipSlot.Body));
            Assert.AreEqual(0f, fresh.Storage.Find(i => i == helmet).Wear);
        }

        [Test]
        public void Repair_CostsCoins_AndMakesThePieceLikeNew()
        {
            GameState state = GameState.CreateNew();
            state.Wallet.Add(Currency.Coins, 10000 - state.Wallet.Coins);
            state.Equipment.Set(EquipSlot.Weapon, rifle, 0.25f);
            state.Storage.Add(new ItemStack(vest, 1, 0.5f));

            List<GearRepair.Piece> weapons = GearRepair.Damaged(state, Workshop.WeaponForge);
            List<GearRepair.Piece> armor = GearRepair.Damaged(state, Workshop.ArmorForge);
            Assert.AreEqual(1, weapons.Count);
            Assert.AreEqual(1, armor.Count);
            Assert.IsTrue(weapons[0].IsWorn);

            Assert.AreEqual(RepairResult.Ok, GearRepair.Repair(state, weapons[0]));
            Assert.AreEqual(10000 - 450, state.Wallet.Coins);
            Assert.AreEqual(0f, state.Equipment.WearOf(EquipSlot.Weapon));

            Assert.AreEqual(RepairResult.Ok, GearRepair.Repair(state, armor[0]));
            Assert.AreEqual(10000 - 450 - 320, state.Wallet.Coins);
            Assert.AreEqual(0f, state.Storage.Find(i => i == vest).Wear);
            Assert.AreEqual(RepairResult.NothingToRepair, GearRepair.Repair(state, armor[0]));
        }

        [Test]
        public void Repair_WithoutEnoughCoins_ChangesNothing()
        {
            GameState state = GameState.CreateNew();
            state.Wallet.TrySpend(Currency.Coins, state.Wallet.Coins);
            state.Equipment.Set(EquipSlot.Weapon, rifle, 0.25f);

            GearRepair.Piece piece = GearRepair.Damaged(state, Workshop.WeaponForge)[0];
            Assert.AreEqual(RepairResult.NotEnoughCoins, GearRepair.Repair(state, piece));
            Assert.AreEqual(0.25f, state.Equipment.WearOf(EquipSlot.Weapon), 1e-4f);
        }

        // ----- raid end -----

        RaidManager StartRaid(out GameObject player, out GameObject managerObject)
        {
            GameSession.Use(GameState.CreateNew());
            GameSession.Current.Equipment.Set(EquipSlot.Weapon, rifle);
            GameSession.Current.Equipment.Set(EquipSlot.Body, vest, 0.1f);
            GameSession.Current.Equipment.Set(EquipSlot.Backpack, pack);

            player = new GameObject("Player");
            var health = player.AddComponent<Health>();
            health.Configure(Team.Player, 100f);
            var inventory = player.AddComponent<PlayerInventory>();
            managerObject = new GameObject("Raid Manager");
            var manager = managerObject.AddComponent<RaidManager>();
            manager.Configure(health, inventory);
            created.Add(player);
            created.Add(managerObject);
            return manager;
        }

        [Test]
        public void Extraction_WearsTheGearDownByOnePercent()
        {
            RaidManager manager = StartRaid(out _, out _);
            manager.Extract();

            Equipment saved = GameSession.Current.Equipment;
            Assert.AreEqual(0.01f, saved.WearOf(EquipSlot.Weapon), 1e-4f);
            Assert.AreEqual(0.11f, saved.WearOf(EquipSlot.Body), 1e-4f);
            Assert.AreEqual(0f, saved.WearOf(EquipSlot.Backpack));
        }

        [Test]
        public void Death_WearsTheGearDownByAQuarter_AndKeepsIt()
        {
            RaidManager manager = StartRaid(out _, out _);
            manager.EndRaid(RaidState.Died);

            Equipment saved = GameSession.Current.Equipment;
            Assert.AreSame(rifle, saved.Get(EquipSlot.Weapon));
            Assert.AreEqual(0.25f, saved.WearOf(EquipSlot.Weapon), 1e-4f);
            Assert.AreEqual(0.35f, saved.WearOf(EquipSlot.Body), 1e-4f);
        }

        [Test]
        public void Briefing_WarnsBelow30Percent_AndWhenBroken_NotBefore()
        {
            var gear = new Equipment();
            var storage = new GridInventory(10, 6);
            storage.Add(helmet, 1);
            storage.Add(vest, 1);
            storage.Add(rifle, 1);
            gear.Equip(helmet, storage);
            gear.Equip(vest, storage);
            gear.Equip(rifle, storage);
            Assert.AreEqual(0, GearWear.Warnings(gear).Count);

            gear.SetWear(EquipSlot.Head, 0.69f);   // 31 % left
            Assert.AreEqual(0, GearWear.Warnings(gear).Count);
            gear.SetWear(EquipSlot.Head, 0.71f);   // 29 % left
            gear.SetWear(EquipSlot.Weapon, 1f);    // broken
            var lines = GearWear.Warnings(gear);
            Assert.AreEqual(2, lines.Count);
            StringAssert.Contains("wear_helmet is worn out", string.Join("|", lines));
            StringAssert.Contains("repair at the Forge", lines[0]);
            Assert.AreEqual(0, GearWear.Warnings(null).Count);
        }
    }
}
