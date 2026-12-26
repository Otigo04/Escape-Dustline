using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What MapLife brings to the raid maps, and that every map has room for it.
    public class LifePlanTests
    {
        [Test]
        public void SameSeed_SamePlan()
        {
            foreach (RaidMap map in RaidMaps.All)
                for (int seed = 0; seed < 20; seed++)
                {
                    LifePlan a = LifePlan.Roll(seed, map.Id, 900f), b = LifePlan.Roll(seed, map.Id, 900f);
                    CollectionAssert.AreEqual(a.Things, b.Things);
                    Assert.AreEqual(a.DropAt, b.DropAt);
                }
        }

        [Test]
        public void QuietMaps_HaveEverything_TheOthersTwoThings()
        {
            int drops = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                foreach (RaidMap map in RaidMaps.All)
                {
                    LifePlan plan = LifePlan.Roll(seed, map.Id, 1000f);
                    CollectionAssert.AllItemsAreUnique(plan.Things);
                    Assert.AreEqual(LifePlan.IsQuiet(map.Id) ? 4 : 2, plan.Things.Length, map.Id);
                    if (!LifePlan.IsQuiet(map.Id))
                        Assert.IsTrue(float.IsPositiveInfinity(plan.DropAt), map.Id + " has events of its own");
                }
                float at = LifePlan.Roll(seed, "valeria", 1000f).DropAt;
                if (float.IsPositiveInfinity(at))
                    continue;
                drops++;
                Assert.That(at, Is.InRange(LifePlan.DropFrom * 1000f, LifePlan.DropTo * 1000f));
            }
            Assert.That(drops, Is.InRange(70, 130), "about every second raid");
        }

        [Test]
        public void HarvestFields_HasNoSecondPlane_AndForestNoFrozenPump()
        {
            CollectionAssert.DoesNotContain(LifePlan.Fitting("fields"), LifeThing.Radio);
            CollectionAssert.DoesNotContain(LifePlan.Fitting("forest"), LifeThing.Pump);
        }

        // under the ground nothing falls from the sky
        [Test]
        public void TheMine_HasNoRadio_AndNoPlane()
        {
            CollectionAssert.DoesNotContain(LifePlan.Fitting("mine"), LifeThing.Radio);
            for (int seed = 0; seed < 200; seed++)
                Assert.IsTrue(float.IsPositiveInfinity(LifePlan.Roll(seed, "mine", 1000f).DropAt));
        }

        [Test]
        public void Animals_StayFew()
        {
            foreach (RaidMap map in RaidMaps.All)
            {
                int walkers = LifePlan.Animals(map.Id).Where(a => a.kind != "Crow" && a.kind != "Pigeon").Sum(a => a.kind == "Hen" ? a.spots * LifePlan.HensPerSpot : a.spots);
                Assert.LessOrEqual(walkers, LifePlan.MostWalkers, map.Id);
            }
        }

        [Test]
        public void EveryMap_HasRoom_AwayFromItsExits()
        {
            foreach (RaidMap map in RaidMaps.All.Where(m => m.Available))
            {
                float half = LifePlan.HalfOf(map.Id);
                int free = 0, all = 0;
                for (float x = -half + 1f; x < half; x += 4f)
                    for (float z = -half + 1f; z < half; z += 4f)
                    {
                        all++;
                        if (LifePlan.Fits(map.Id, new Vector2(x, z), 1.1f))
                            free++;
                    }
                // twelve tries a frame for forty frames have to find some of it
                Assert.Greater(free, all / 40, map.Id);
            }
        }

        [Test]
        public void NothingStands_OnRailsOrInTheWayOfTheTank()
        {
            foreach (Vector2 p in HarvestLayout.Rails)
                Assert.IsFalse(LifePlan.Fits("fields", p, 1f));
            foreach (DepotLayout.Track track in DepotLayout.Tracks)
                foreach (Vector2 p in track.Points)
                    Assert.IsFalse(LifePlan.Fits("depot", p, 1f), track.Id);
            foreach (IndustrialLayout.Track track in IndustrialLayout.Tracks)
                Assert.IsFalse(LifePlan.Fits("industrial", new Vector2(track.X, (track.From + track.To) * 0.5f), 1f), track.Id);
            foreach (Vector3 p in CheckpointLayout.TankCourse)
                Assert.IsFalse(LifePlan.Fits("checkpoint", new Vector2(p.x, p.z), 1f));
            for (float x = -78f; x < 78f; x += 6f)
                Assert.IsFalse(LifePlan.Fits("oldtown", new Vector2(x, OldTownLayout.TramNorthZ), 1f));
        }

        [Test]
        public void Birds_FlyApartInAWedge()
        {
            var places = new List<Vector2>();
            for (int i = 0; i < 7; i++)
                places.Add(LifePlan.InWedge(i));
            Assert.AreEqual(0f, places[0].magnitude, 0.001f);
            for (int i = 0; i < places.Count; i++)
                for (int k = 0; k < i; k++)
                    Assert.Greater((places[i] - places[k]).magnitude, 1.2f);
            for (float t = 0f; t < 20f; t += 0.05f)
                Assert.That(LifePlan.Flap(t, 3), Is.InRange(-40f, 45f));
        }

        [Test]
        public void NoBirds_UnderTheGround()
        {
            Assert.IsNotNull(RaidMaps.ForScene(Core.SceneNames.RaidMine));
            foreach (RaidMap map in RaidMaps.All)
                Assert.AreEqual(map.Scene != Core.SceneNames.RaidMine, LifePlan.HasBirds(map.Id), map.Id);
        }
    }
}
