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
    }
}
