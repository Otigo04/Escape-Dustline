using System.Linq;
using Dustline.Core;
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class RaidMapsTests
    {
        [Test]
        public void Suburbs_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("suburbs");
            Assert.IsTrue(map.Available);
            Assert.AreEqual(SceneNames.RaidSuburbs, map.Scene);
            Assert.AreEqual("Raid_Suburbs", SceneNames.RaidSuburbs);
        }

        [Test]
        public void HarvestFields_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("fields");
            Assert.AreEqual(HarvestLayout.MapId, map.Id);
            Assert.AreEqual("Raid_Harvest", map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidHarvest));
            Assert.AreEqual(RaidDifficulty.Medium, map.Difficulty);
            Assert.AreEqual(7, map.UnlockLevel);
            Assert.AreEqual(16f, map.Clock.Minutes);
            Assert.GreaterOrEqual(map.ReinforcementSpots.Length, 4);
            CollectionAssert.AreEqual(new[] { HarvestLayout.BossHome }, MapBosses.HomesFor(SceneNames.RaidHarvest));
        }

        [Test]
        public void Depot_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("depot");
            Assert.AreEqual(DepotLayout.MapId, map.Id);
            Assert.AreEqual("Raid_Depot", map.Scene);
            Assert.AreEqual(DepotPlan.SceneName, map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidDepot));
            Assert.AreEqual(RaidDifficulty.Hard, map.Difficulty);
            Assert.AreEqual(12, map.UnlockLevel);
            Assert.AreEqual(18f, map.Clock.Minutes);
            Assert.GreaterOrEqual(map.ReinforcementSpots.Length, 4);
            CollectionAssert.AreEqual(new[] { DepotPlan.BossHome }, MapBosses.HomesFor(SceneNames.RaidDepot));
        }

        [Test]
        public void Forest_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("forest");
            Assert.AreEqual(ForestLayout.MapId, map.Id);
            Assert.AreEqual("Raid_Forest", map.Scene);
            Assert.AreEqual(ForestPlan.SceneName, map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidForest));
            Assert.AreEqual(RaidDifficulty.VeryHard, map.Difficulty);
            Assert.AreEqual(18, map.UnlockLevel);
            Assert.AreEqual(20f, map.Clock.Minutes);
            Assert.GreaterOrEqual(map.ReinforcementSpots.Length, 4);
            CollectionAssert.AreEqual(new[] { ForestPlan.BossHome }, MapBosses.HomesFor(SceneNames.RaidForest));
        }

        [Test]
        public void Quarry_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("quarry");
            Assert.AreEqual(QuarryPlan.MapId, map.Id);
            Assert.AreEqual("Raid_Quarry", map.Scene);
            Assert.AreEqual(QuarryPlan.SceneName, map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidQuarry));
            Assert.AreEqual(RaidDifficulty.Hard, map.Difficulty);
            Assert.AreEqual(14, map.UnlockLevel);
            Assert.AreEqual(20f, map.Clock.Minutes);
            Assert.GreaterOrEqual(map.ReinforcementSpots.Length, 4);
            CollectionAssert.AreEqual(new[] { QuarryPlan.BossHome }, MapBosses.HomesFor(SceneNames.RaidQuarry));
        }

        [Test]
        public void Mine_IsPlayable_AndNobodyComesLater()
        {
            RaidMap map = RaidMaps.Get("mine");
            Assert.AreEqual(MinePlan.MapId, map.Id);
            Assert.AreEqual("Raid_Mine", map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidMine));
            Assert.AreEqual(RaidDifficulty.VeryHard, map.Difficulty);
            Assert.AreEqual(20, map.UnlockLevel);
            Assert.AreEqual(22f, map.Clock.Minutes);
            Assert.IsFalse(map.Clock.Reinforcements);
            Assert.AreEqual(20, map.EnemiesMin);
            Assert.AreEqual(26, map.EnemiesMax);
            Assert.AreEqual("The Lampman", map.Boss);
            CollectionAssert.AreEqual(new[] { MinePlan.BossHome }, MapBosses.HomesFor(SceneNames.RaidMine));
        }

        [Test]
        public void OldTown_IsPlayable_AndNobodyComesLater()
        {
            RaidMap map = RaidMaps.Get("oldtown");
            Assert.AreEqual(OldTownPlan.MapId, map.Id);
            Assert.AreEqual("Raid_OldTown", map.Scene);
            Assert.AreEqual(OldTownPlan.SceneName, map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidOldTown));
            Assert.AreEqual(RaidDifficulty.Hard, map.Difficulty);
            Assert.AreEqual(17, map.UnlockLevel);
            Assert.AreEqual(22f, map.Clock.Minutes);
            Assert.IsFalse(map.Clock.Reinforcements);
            Assert.AreEqual("The Bullnuss", map.Boss);
            CollectionAssert.AreEqual(new[] { OldTownPlan.BossHome }, MapBosses.HomesFor(SceneNames.RaidOldTown));
        }

        [Test]
        public void Checkpoint_IsPlayable_AndNobodyComesLater()
        {
            RaidMap map = RaidMaps.Get("checkpoint");
            Assert.AreEqual(CheckpointPlan.MapId, map.Id);
            Assert.AreEqual("Raid_Checkpoint", map.Scene);
            Assert.AreEqual(CheckpointPlan.SceneName, map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidCheckpoint));
            Assert.AreEqual(RaidDifficulty.VeryHard, map.Difficulty);
            Assert.AreEqual(22, map.UnlockLevel);
            Assert.AreEqual(24f, map.Clock.Minutes);
            Assert.IsFalse(map.Clock.Reinforcements);
            Assert.AreEqual(20, map.EnemiesMin);
            Assert.AreEqual(28, map.EnemiesMax);
            Assert.AreEqual("Paulingo", map.Boss);
            CollectionAssert.AreEqual(new[] { CheckpointPlan.BossHome }, MapBosses.HomesFor(SceneNames.RaidCheckpoint));
        }

        [Test]
        public void Harbor_IsPlayable_AndNobodyComesLater()
        {
            RaidMap map = RaidMaps.Get("harbor");
            Assert.AreEqual(HarborPlan.MapId, map.Id);
            Assert.AreEqual("Raid_Harbor", map.Scene);
            Assert.AreEqual(HarborPlan.SceneName, map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidHarbor));
            Assert.AreEqual(RaidDifficulty.Hard, map.Difficulty);
            Assert.AreEqual(15, map.UnlockLevel);
            Assert.AreEqual(22f, map.Clock.Minutes);
            Assert.IsFalse(map.Clock.Reinforcements);
            Assert.AreEqual(18, map.EnemiesMin);
            Assert.AreEqual(26, map.EnemiesMax);
            Assert.AreEqual("The Dschungelmungel", map.Boss);
            CollectionAssert.AreEqual(new[] { HarborPlan.BossHome }, MapBosses.HomesFor(SceneNames.RaidHarbor));
        }

        [Test]
        public void Industrial_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("industrial");
            Assert.AreEqual("Raid_Industrial", map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidIndustrial));
            Assert.AreEqual(RaidDifficulty.Hard, map.Difficulty);
            Assert.AreEqual(22f, map.Clock.Minutes);
            Assert.GreaterOrEqual(map.ReinforcementSpots.Length, 3);
            Assert.AreEqual(3, MapBosses.HomesFor(SceneNames.RaidIndustrial).Count);
            CollectionAssert.AreEqual(new[] { "valeria", "suburbs", "fields", "industrial", "depot", "quarry", "harbor", "oldtown", "forest", "mine", "checkpoint" }, RaidMaps.All.Where(m => m.Available).Select(m => m.Id).ToArray());
        }
    }
}
