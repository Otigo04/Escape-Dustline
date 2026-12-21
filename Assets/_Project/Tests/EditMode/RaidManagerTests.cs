using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class RaidManagerTests
    {
        GameObject playerObject;
        GameObject managerObject;
        PlayerInventory inventory;
        Health health;
        RaidManager manager;
        ItemDefinition scrap;
        ItemDefinition watch;

        [SetUp]
        public void SetUp()
        {
            GameSession.Use(GameState.CreateNew());

            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20);
            watch = ItemDefinition.CreateRuntime("Old Watch", ItemCategory.Valuable, Rarity.Rare, 1);

            playerObject = new GameObject("Player");
            health = playerObject.AddComponent<Health>();
            health.Configure(Team.Player, 100f);
            inventory = playerObject.AddComponent<PlayerInventory>();
            playerObject.AddComponent<InvulnerabilityFlag>();

            managerObject = new GameObject("Raid Manager");
            manager = managerObject.AddComponent<RaidManager>();
            manager.Configure(health, inventory);

            inventory.Inventory.Add(scrap, 7);
            inventory.Inventory.Add(watch, 1);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(playerObject);
            Object.DestroyImmediate(managerObject);
            Object.DestroyImmediate(scrap);
            Object.DestroyImmediate(watch);
            GameSession.Reset();
        }

        [Test]
        public void StartsRunning()
        {
            Assert.AreEqual(RaidState.Running, manager.State);
            Assert.IsNull(manager.Result);
        }

        [Test]
        public void Extract_SecuresInventoryInStorage()
        {
            manager.Extract();

            Assert.AreEqual(RaidState.Extracted, manager.State);
            Assert.AreEqual(0, inventory.Inventory.UsedSlots);
            Assert.AreEqual(7, GameSession.Current.Storage.CountOf(scrap));
            Assert.AreEqual(1, GameSession.Current.Storage.CountOf(watch));
            Assert.AreEqual(RaidState.Extracted, manager.Result.Outcome);
            Assert.AreEqual(2, manager.Result.Items.Count);
            Assert.AreEqual(0, manager.Result.ItemsNotStored);
        }

        [Test]
        public void Extract_PutsLootIntoItsStorageCase()
        {
            SaveData data = SaveData.CreateEmpty();
            data.cases.Add(new SavedCase { id = StorageCases.JunkId, level = 1 });
            GameSession.Use(GameState.FromSaveData(data, null));

            manager.Extract();

            Assert.AreEqual(7, GameSession.Current.Case(StorageCases.JunkId).Grid.CountOf(scrap));
            Assert.AreEqual(0, GameSession.Current.Storage.CountOf(scrap));
            Assert.AreEqual(1, GameSession.Current.Storage.CountOf(watch));
            Assert.AreEqual(0, manager.Result.ItemsNotStored);
        }

        [Test]
        public void Death_LosesInventoryAndKeepsStorage()
        {
            GameSession.Current.Storage.Add(scrap, 3);   // already safe from an earlier raid

            manager.EndRaid(RaidState.Died);

            Assert.AreEqual(RaidState.Died, manager.State);
            Assert.AreEqual(0, inventory.Inventory.UsedSlots);
            Assert.AreEqual(3, GameSession.Current.Storage.CountOf(scrap));
            Assert.AreEqual(0, GameSession.Current.Storage.CountOf(watch));
            Assert.AreEqual(2, manager.Result.Items.Count);   // reported as lost
        }

        [Test]
        public void SecondEnd_IsIgnoredAndEventFiresOnce()
        {
            int ended = 0;
            manager.Ended += _ => ended++;

            manager.Extract();
            manager.EndRaid(RaidState.Died);
            manager.Extract();

            Assert.AreEqual(1, ended);
            Assert.AreEqual(RaidState.Extracted, manager.State);
            Assert.AreEqual(7, GameSession.Current.Storage.CountOf(scrap));
        }

        [Test]
        public void EndRaid_Running_IsIgnored()
        {
            manager.EndRaid(RaidState.Running);

            Assert.AreEqual(RaidState.Running, manager.State);
            Assert.AreEqual(2, inventory.Inventory.UsedSlots);
        }

        [Test]
        public void End_LocksInvulnerabilityOfPlayer()
        {
            manager.Extract();

            Assert.IsTrue(health.IsInvulnerable);
            Assert.IsFalse(health.TakeDamage(new DamageInfo(50f, Team.Enemy)));
        }

        [Test]
        public void End_WithoutInventory_DoesNotThrow()
        {
            manager.Configure(health, null);

            Assert.DoesNotThrow(() => manager.Extract());
            Assert.AreEqual(0, manager.Result.Items.Count);
        }

        // ----- Changing gear in the raid -----

        static ItemDefinition Gear(string name, EquipSlot slot, float armor = 0f, Vector2Int carry = default) =>
            ItemDefinition.CreateRuntime(name, ItemCategory.Equipment, Rarity.Common, 1, id: name, equipSlot: slot,
                damageReduction: armor, size: new Vector2Int(2, 2), carrySize: carry);

        [Test]
        public void Gear_StartsAsACopyOfTheSavedEquipment()
        {
            ItemDefinition helmet = Gear("Helmet", EquipSlot.Head);
            GameSession.Current.Equipment.Set(EquipSlot.Head, helmet);

            Assert.AreSame(helmet, manager.Gear.Get(EquipSlot.Head));
            Assert.AreNotSame(GameSession.Current.Equipment, manager.Gear);
            Object.DestroyImmediate(helmet);
        }

        [Test]
        public void EquipGear_ChangesTheRaidGear_NotTheSavedEquipment()
        {
            ItemDefinition helmet = Gear("Helmet", EquipSlot.Head);
            inventory.Inventory.Add(helmet, 1);

            RaidGearResult result = manager.EquipGear(inventory.Inventory.Find(i => i == helmet), new GridInventory(4, 4));

            Assert.AreEqual(RaidGearResult.Ok, result);
            Assert.AreSame(helmet, manager.Gear.Get(EquipSlot.Head));
            Assert.IsNull(GameSession.Current.Equipment.Get(EquipSlot.Head));
            Object.DestroyImmediate(helmet);
        }

        [Test]
        public void EquipGear_Armor_LowersTheDamageThePlayerTakes()
        {
            ItemDefinition vest = Gear("Vest", EquipSlot.Body, armor: 0.3f);
            inventory.Inventory.Add(vest, 1);

            manager.EquipGear(inventory.Inventory.Find(i => i == vest), new GridInventory(4, 4));

            Assert.AreEqual(0.7f, health.DamageTakenMultiplier, 0.001f);

            manager.TakeOffGear(EquipSlot.Body, new GridInventory(4, 4));
            Assert.AreEqual(1f, health.DamageTakenMultiplier, 0.001f);
            Object.DestroyImmediate(vest);
        }

        [Test]
        public void Extract_KeepsTheGearThatWasPutOn_AndTheNewBackpackSize()
        {
            ItemDefinition bigPack = Gear("Big Pack", EquipSlot.Backpack, carry: new Vector2Int(8, 5));
            ItemDefinition helmet = Gear("Helmet", EquipSlot.Head);
            var ground = new GridInventory(6, 4);
            ground.Add(bigPack, 1);
            ground.Add(helmet, 1);

            manager.EquipGear(ground.Find(i => i == bigPack), ground);
            manager.EquipGear(ground.Find(i => i == helmet), ground);
            manager.Extract();

            GameState state = GameSession.Current;
            Assert.AreSame(bigPack, state.Equipment.Get(EquipSlot.Backpack));
            Assert.AreSame(helmet, state.Equipment.Get(EquipSlot.Head));
            Assert.AreEqual(8, state.Backpack.Width);
            Assert.AreEqual(5, state.Backpack.Height);
            Assert.AreEqual(7, state.Storage.CountOf(scrap));
            Assert.AreEqual(1, state.Storage.CountOf(watch));
            Object.DestroyImmediate(bigPack);
            Object.DestroyImmediate(helmet);
        }

        [Test]
        public void Extract_TheOldGearGoesToStorage_NothingIsDuplicated()
        {
            ItemDefinition oldHelmet = Gear("Old Helmet", EquipSlot.Head);
            ItemDefinition newHelmet = Gear("New Helmet", EquipSlot.Head);
            GameSession.Current.Equipment.Set(EquipSlot.Head, oldHelmet);
            inventory.Inventory.Add(newHelmet, 1);

            manager.EquipGear(inventory.Inventory.Find(i => i == newHelmet), new GridInventory(4, 4));
            manager.Extract();

            GameState state = GameSession.Current;
            Assert.AreSame(newHelmet, state.Equipment.Get(EquipSlot.Head));
            Assert.AreEqual(1, state.Storage.CountOf(oldHelmet));
            Assert.AreEqual(0, state.Storage.CountOf(newHelmet));
            Assert.AreEqual(0, state.Backpack.CountOf(newHelmet));
            Object.DestroyImmediate(oldHelmet);
            Object.DestroyImmediate(newHelmet);
        }

        [Test]
        public void Death_KeepsTheGearThatWasBroughtIn_AndTheSizeOfItsBackpack()
        {
            ItemDefinition oldHelmet = Gear("Old Helmet", EquipSlot.Head);
            ItemDefinition newHelmet = Gear("New Helmet", EquipSlot.Head);
            ItemDefinition bigPack = Gear("Big Pack", EquipSlot.Backpack, carry: new Vector2Int(8, 5));
            GameSession.Current.Equipment.Set(EquipSlot.Head, oldHelmet);
            var ground = new GridInventory(6, 4);
            ground.Add(newHelmet, 1);
            ground.Add(bigPack, 1);
            int width = GameSession.Current.Backpack.Width, height = GameSession.Current.Backpack.Height;

            manager.EquipGear(ground.Find(i => i == newHelmet), ground);
            manager.EquipGear(ground.Find(i => i == bigPack), ground);
            manager.EndRaid(RaidState.Died);

            GameState state = GameSession.Current;
            Assert.AreSame(oldHelmet, state.Equipment.Get(EquipSlot.Head));
            Assert.IsNull(state.Equipment.Get(EquipSlot.Backpack));
            Assert.AreEqual(width, state.Backpack.Width);
            Assert.AreEqual(height, state.Backpack.Height);
            Assert.AreEqual(0, state.Backpack.UsedSlots);
            Assert.AreEqual(0, state.Storage.CountOf(newHelmet));
            Object.DestroyImmediate(oldHelmet);
            Object.DestroyImmediate(newHelmet);
            Object.DestroyImmediate(bigPack);
        }

        // ----- Full storage -----

        ItemDefinition FillStorage()
        {
            ItemDefinition filler = ItemDefinition.CreateRuntime("Filler", ItemCategory.Material, Rarity.Common, 1, id: "filler");
            GameSession.Current.Storage.Add(filler, GameSession.Current.Storage.Capacity);
            return filler;
        }

        [Test]
        public void Extract_FullStorage_KeepsTheLootInTheBackpack_AndSaysSo()
        {
            ItemDefinition filler = FillStorage();

            manager.Extract();

            GameState state = GameSession.Current;
            Assert.AreEqual(0, state.Storage.CountOf(watch));
            Assert.AreEqual(1, state.Backpack.CountOf(watch));
            Assert.AreEqual(7, state.Backpack.CountOf(scrap));
            Assert.AreEqual(8, manager.Result.ItemsNotStored);
            Assert.AreEqual(0, manager.Result.ItemsLost);
            Object.DestroyImmediate(filler);
        }
    }
}
