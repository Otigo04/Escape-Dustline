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
        public void Industrial_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("industrial");
            Assert.AreEqual("Raid_Industrial", map.Scene);
            Assert.AreSame(map, RaidMaps.ForScene(SceneNames.RaidIndustrial));
            Assert.AreEqual(RaidDifficulty.Hard, map.Difficulty);
            Assert.AreEqual(22f, map.Clock.Minutes);
            Assert.GreaterOrEqual(map.ReinforcementSpots.Length, 3);
            Assert.AreEqual(3, MapBosses.HomesFor(SceneNames.RaidIndustrial).Count);
            CollectionAssert.AreEqual(new[] { "valeria", "suburbs", "fields", "industrial" }, RaidMaps.All.Where(m => m.Available).Select(m => m.Id).ToArray());
        }
    }
}
