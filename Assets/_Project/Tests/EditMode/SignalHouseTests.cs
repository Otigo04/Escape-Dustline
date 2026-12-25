using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The big houses of Signal Mountain: they fit under the five storeys of the map, and every lock closes a room of its own.
    public class SignalHouseTests
    {
        static IEnumerable<SignalLayout.Building> Big => SignalLayout.Buildings.Where(b => b.Storeys > 1);

        // The locks and keys ask for the map of the scene; without an answer every locked room of the mountain stands open.
        [Test]
        public void TheScene_KnowsItsMap_BeforeAnybodyCanTravelThere()
        {
            RaidMap map = RaidMaps.ForScene(SignalPlan.SceneName);
            Assert.IsNotNull(map);
            Assert.AreEqual("signal", map.Id);
            Assert.IsFalse(map.Available, "open it only with its exits, then Draft becomes Scene");
        }

        [Test]
        public void EveryStorey_IsOneTheMapCanTell()
        {
            Assert.IsNotEmpty(Big);
            foreach (SignalLayout.Building b in Big)
                Assert.That(SignalPlan.LevelAt(b.X, b.Z) + b.Storeys - 1, Is.LessThan(SignalPlan.Levels), b.Id);
        }

        [Test]
        public void EveryLockedRoom_LiesInItsHouse_WithTheDoorInItsWall()
        {
            foreach (SignalLayout.LockRoom r in SignalLayout.LockRooms)
            {
                SignalLayout.Building b = SignalLayout.HouseOf(r.House);
                Assert.That(r.Storey, Is.LessThan(b.Storeys), r.Id);
                foreach (Vector2 corner in new[] { r.Area.min, r.Area.max })
                    Assert.IsTrue(b.Walls.Contains(corner + new Vector2(b.X, b.Z)), r.Id);
                LockPlace place = SignalLayout.LockOf(r.House, r.Id);
                RoomDoor door = place.Doors.Single();
                float yaw = door.Yaw * Mathf.Deg2Rad;
                var into = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                Assert.IsTrue(place.Contains(door.Position + into), r.Id + ": one step in");
                Assert.IsFalse(place.Contains(door.Position - into), r.Id + ": one step back");
                Assert.That(place.Centre.y, Is.EqualTo(b.Position.y + r.Storey * Storeys.Height).Within(0.01f), r.Id);
            }
        }

        [Test]
        public void EveryLockedRoom_HasOneKey_AndEveryKeyItsRoom()
        {
            LockedRoom[] keys = KeyPlan.On(SignalPlan.MapId).ToArray();
            CollectionAssert.AreEquivalent(SignalLayout.LockRooms.Select(r => r.House + "/" + r.Id), keys.Select(k => k.Building + "/" + k.Room));
            foreach (LockedRoom key in keys)
                Assert.That(LockPlan.Of(key).Count, Is.EqualTo(1), key.Key);
        }

        [Test]
        public void NobodyIsPosted_BehindALock()
        {
            foreach (SignalLayout.Squad squad in SignalLayout.Squads)
            {
                Assert.IsNotEmpty(squad.Members, squad.Id);
                foreach (LockedRoom key in KeyPlan.On(SignalPlan.MapId))
                    foreach (LockPlace place in LockPlan.Of(key))
                        Assert.IsFalse(place.Contains(squad.Position, 0.5f), squad.Id + " in " + key.Room);
            }
        }
    }
}
