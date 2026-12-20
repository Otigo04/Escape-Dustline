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
        public void OnlyTheIndustrialZone_IsStillAnnounced()
        {
            string[] announced = RaidMaps.All.Where(m => !m.Available).Select(m => m.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "industrial" }, announced);
        }
    }
}
