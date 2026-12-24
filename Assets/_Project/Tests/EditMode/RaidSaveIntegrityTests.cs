using System;
using System.IO;
using Dustline.Cheats;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.Tests
{
    // MVP check finding 3 (P1-6): closing the app in the middle of a raid counts as a death.
    public class RaidSaveIntegrityTests
    {
        string directory;
        ItemDefinition scrap;
        ItemDefinition vest;
        ItemCatalog catalog;
        GameObject playerObject;
        GameObject managerObject;
        RaidManager manager;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "dustline-raid-save-" + Guid.NewGuid());
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, "scrap", 2);
            vest = ItemDefinition.CreateRuntime("Vest", ItemCategory.Equipment, Rarity.Common, 1, "test_vest", 50,
                equipSlot: EquipSlot.Body, damageReduction: 0.2f);
            catalog = ItemCatalog.CreateRuntime(scrap, vest);
        }

        [TearDown]
        public void TearDown()
        {
            ArenaSession.Exit();
            GameSession.Reset();
            if (playerObject != null) Object.DestroyImmediate(playerObject);
            if (managerObject != null) Object.DestroyImmediate(managerObject);
            foreach (Object o in new Object[] { catalog, scrap, vest })
                Object.DestroyImmediate(o);
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        GameState Veteran()
        {
            GameState state = GameState.CreateNew(null, catalog);
            state.FinishTutorial();
            state.Equipment.Set(EquipSlot.Body, vest);
            state.Backpack.Add(scrap, 5);
            state.SafeBox.Add(scrap, 2);
            return state;
        }

        RaidManager Manager()
        {
            playerObject = new GameObject("Player");
            var health = playerObject.AddComponent<Health>();
            health.Configure(Team.Player, 100f);
            var inventory = playerObject.AddComponent<PlayerInventory>();
            playerObject.AddComponent<InvulnerabilityFlag>();
            managerObject = new GameObject("Raid Manager");
            manager = managerObject.AddComponent<RaidManager>();
            manager.Configure(health, inventory);
            return manager;
        }

        SaveData OnDisk() => new SaveService(directory).Load(out _);

        [Test]
        public void RaidStart_WritesTheMark_AndAKilledAppCountsAsDeath()
        {
            GameState state = Veteran();
            GameSession.Use(state, new SaveService(directory));
            Manager().BeginRaidSave();
            Assert.AreNotEqual(0, OnDisk().raidSeed, "what a death costs is decided at the start");

            SaveData saved = OnDisk();
            saved.raidSeed = GearLossTests.Seed(state, keep: EquipSlot.Body);
            Assert.IsTrue(saved.raidInProgress, "the mark is on disk before the raid runs");
            Assert.AreEqual(5, saved.backpack[0].count);

            // the app dies here; the next start loads the file
            GameState next = GameState.FromSaveData(saved, catalog);
            Assert.IsTrue(next.ResolveAbandonedRaid());
            Assert.AreEqual(0, next.Backpack.CountOf(scrap), "the backpack is lost");
            Assert.AreEqual(2, next.SafeBox.CountOf(scrap), "the safe container keeps its content");
            Assert.AreEqual(vest, next.Equipment.Get(EquipSlot.Body), "this time the vest stays");
            Assert.AreEqual(GearWear.PerDeath, next.Equipment.WearOf(EquipSlot.Body), 0.0001f);
            Assert.AreEqual(1, next.Stats.deaths);
            Assert.IsTrue(next.AbandonedRaidNotice);
            Assert.IsFalse(next.ResolveAbandonedRaid(), "only once");
            Assert.IsTrue(next.QuestsSave.raidLost, "a running quest series breaks, as with a death");
            Assert.IsFalse(next.ToSaveData().raidInProgress);
        }

        [Test]
        public void NormalEnd_ClearsTheMark_NoSecondPenalty()
        {
            GameState state = Veteran();
            GameSession.Use(state, new SaveService(directory));
            Manager().BeginRaidSave();
            state.RaidSeed = GearLossTests.Seed(state, keep: EquipSlot.Body);
            manager.EndRaid(RaidState.Died);

            Assert.IsFalse(state.RaidInProgress);
            SaveData saved = OnDisk();
            Assert.IsFalse(saved.raidInProgress);
            Assert.AreEqual(1, saved.stats.deaths);
            GameState next = GameState.FromSaveData(saved, catalog);
            Assert.IsFalse(next.ResolveAbandonedRaid());
            Assert.AreEqual(1, next.Stats.deaths);
            Assert.AreEqual(GearWear.PerDeath, next.Equipment.WearOf(EquipSlot.Body), 0.0001f, "worn down once, not twice");
        }

        [Test]
        public void Extraction_ClearsTheMark()
        {
            GameState state = Veteran();
            GameSession.Use(state, new SaveService(directory));
            Manager().BeginRaidSave();
            manager.Extract();
            Assert.IsFalse(OnDisk().raidInProgress);
            Assert.AreEqual(0, OnDisk().stats.deaths);
        }

        [Test]
        public void TutorialRaid_SetsNoMark()
        {
            GameState state = GameState.CreateNew(null, catalog);
            GameSession.Use(state, new SaveService(directory));
            Manager().BeginRaidSave();
            Assert.IsFalse(state.RaidInProgress);
            Assert.IsFalse(File.Exists(Path.Combine(directory, SaveService.FileName)) && OnDisk().raidInProgress);
        }

        [Test]
        public void Arena_NeverWritesTheMark()
        {
            GameState real = Veteran();
            GameSession.Use(real, new SaveService(directory));
            GameSession.MarkDirty();
            GameSession.Flush();
            string before = File.ReadAllText(Path.Combine(directory, SaveService.FileName));

            ArenaSession.Enter(new ArenaConfig(), catalog);
            Manager().BeginRaidSave();
            ArenaSession.Exit();

            Assert.AreEqual(before, File.ReadAllText(Path.Combine(directory, SaveService.FileName)));
            Assert.IsFalse(OnDisk().raidInProgress);
        }

        [Test]
        public void OldFiles_HaveNoRaidRunning()
        {
            SaveData old = JsonUtility.FromJson<SaveData>("{\"version\":1,\"coins\":5}");
            Assert.IsFalse(GameState.FromSaveData(old, catalog).ResolveAbandonedRaid());
        }
    }
}
