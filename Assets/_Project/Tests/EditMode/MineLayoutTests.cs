using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Hollow Mine as numbers: MineLayout and MineDressing against MinePlan, and the rock around it. No scene needed.
    public class MineLayoutTests
    {
        [Test]
        public void Layout_HasNoProblems()
        {
            List<string> problems = MineCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Squads_AreEnough_WithOneBossAtHome()
        {
            int men = MineLayout.Squads.Sum(s => s.Members.Sum(m => m.Count));
            Assert.GreaterOrEqual(men, RaidMaps.Get("mine").EnemiesMax);
            MineLayout.Squad boss = MineLayout.Squads.Single(s => s.Boss);
            Assert.AreEqual(MinePlan.BossHome, boss.Position);
            Assert.AreEqual(MineLayout.BossPrefab, boss.Members.Single().Prefab);
            CollectionAssert.AllItemsAreUnique(MineLayout.Squads.Select(s => s.Id));
            Assert.AreSame(boss, MineLayout.FindSquad("Squad " + boss.Id));
            // a quest counts them
            Assert.GreaterOrEqual(MineLayout.Squads.Where(s => s.Zone == MineZone.LiftHall).Sum(s => s.Members.Sum(m => m.Count)), 6);
        }

        [Test]
        public void EveryZone_HasLoot_AndTheEventsHaveCratesToCopy()
        {
            foreach (MineZone zone in System.Enum.GetValues(typeof(MineZone)))
                Assert.GreaterOrEqual(MineLayout.Containers.Count(c => c.Zone == zone && c.Variant == null), 4, zone.ToString());
            foreach (string model in new[] { "SupplyCrate", "WeaponCase" })
                Assert.IsTrue(MineLayout.Containers.Any(c => c.Model == model && c.Variant == null), model);
        }

        [Test]
        public void PlacesOfOthers_AreTheSame()
        {
            CollectionAssert.AreEqual(CrystalSong.Places, MineLayout.Rare);
            RoomDoor door = LockPlan.Of(KeyPlan.Rooms.First(r => r.Key == "mine_powder_key")).Single().Doors.Single();
            Assert.Less(Vector2.Distance(MineLayout.Flat(door.Position), MineLayout.Flat(MineLayout.PowderDoor)), 0.1f);
        }

        [Test]
        public void Rock_LeavesAllOpenGroundFree()
        {
            foreach (MineWalls.Edge e in MineWalls.Blocks())
                for (float t = 0f; t <= 1f; t += 0.1f)
                {
                    Vector2 p = Vector2.Lerp(e.From, e.To, t);
                    Assert.LessOrEqual(MinePlan.Depth(p.x, p.y), 0.02f, $"at {p}");
                }
        }

        // between the camera in the south-west and open ground the rock is low
        [Test]
        public void Rock_HidesNobody()
        {
            for (float x = -MinePlan.Half; x <= MinePlan.Half; x += 1.5f)
                for (float z = -MinePlan.Half; z <= MinePlan.Half; z += 1.5f)
                    if (MinePlan.Depth(x, z) < -0.6f && MinePlan.Depth(x + 1.8f, z + 1.8f) > 0.5f)
                        Assert.LessOrEqual(MineWalls.TopAt(x, z), MineWalls.Low, $"at {x},{z}");
        }

        [Test]
        public void Under_IsAlwaysNight_AndGloomIsDarkerButNotBlack()
        {
            SkyState usual = MineAmbience.Under(0f), gloom = MineAmbience.Under(1f);
            Assert.AreEqual(1f, usual.Darkness);
            Assert.AreEqual(0f, usual.ShadowStrength);
            Assert.Less(gloom.AmbientSky.maxColorComponent, usual.AmbientSky.maxColorComponent * 0.5f);
            Assert.Greater(gloom.AmbientSky.maxColorComponent, 0.02f);
            try
            {
                MapSky.FixedDarkness = 1f;
                Assert.AreEqual(1f, MapSky.DarknessOf(SkyKeyframes.Day));
            }
            finally
            {
                MapSky.FixedDarkness = null;
            }
            Assert.AreEqual(0f, MapSky.DarknessOf(SkyKeyframes.Day));
        }
    }
}
