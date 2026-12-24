using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.Tests
{
    // The houses of Checkpoint Zero are homes: every room can be walked into and every container in them opened.
    // Without a scene, from the boxes of the models (CheckpointMeasures), CheckpointRooms, the scenes and the containers.
    public class BorderRoomsTests
    {
        // x and z from the middle of the house: from the west, the south, the east, the north; before its doors
        static readonly (string house, Vector2[] doors, (string name, Rect area)[] rooms)[] homes =
        {
            ("guest_house", new[] { new Vector2(-2f, -5.9f) }, new[] { ("lounge", R(-3.5f, -4.6f, 1.2f, -0.5f)), ("bathroom", R(-5.9f, -4.6f, -3.7f, -0.5f)), ("family room", R(-5.9f, -0.3f, 1.2f, 4.6f)), ("south bedroom", R(1.4f, -4.6f, 5.9f, 0.2f)), ("north bedroom", R(1.4f, 0.4f, 5.9f, 4.6f)) }),
            ("border_house", new[] { new Vector2(-2.5f, -0.4f) }, new[] { ("office", R(-3.4f, 1.1f, 1.5f, 4.1f)), ("bedroom", R(1.6f, 1.1f, 4.6f, 4.1f)) }),
            ("caravan_hotel", new[] { new Vector2(0f, -2.2f) }, new[] { ("reception", R(-1.9f, -0.9f, 2.3f, 3.8f)), ("bedroom", R(-5.2f, -0.9f, -2f, 3.8f)), ("washroom", R(2.4f, -0.9f, 5.2f, 3.8f)) }),
            ("hospital", new[] { new Vector2(0f, -4.8f) }, new[] { ("ward", R(-6.4f, -3.2f, 3.4f, 3.2f)), ("doctor", R(3.6f, -3.2f, 6.4f, 3.2f)) }),
            ("bunker", new[] { new Vector2(2f, -4.7f) }, new[] { ("living room", R(-0.8f, -2.9f, 3.9f, 2.9f)), ("bedroom", R(-3.9f, -0.2f, -1f, 2.9f)), ("store", R(-3.9f, -2.9f, -1f, -0.3f)) }),
            ("bakery", new[] { new Vector2(2.4f, -5.9f) }, new[] { ("shop", R(-5f, -3.9f, 5f, -0.6f)), ("bakehouse", R(-5f, -0.4f, 5f, 3.9f)) }),
            ("fire_station", new[] { new Vector2(4.4f, -5.9f) }, new[] { ("hall", R(-6.4f, -4.3f, 2.3f, 4.9f)), ("watch room", R(2.5f, -4.3f, 6.4f, 1.6f)), ("bunk room", R(2.5f, 1.9f, 6.4f, 4.9f)) }),
            ("row_houses", new[] { new Vector2(-1.3f, -5f) }, new[] { ("parlour", R(-2.6f, -3.6f, 2.6f, 0.8f)), ("kitchen", R(-2.6f, 1.1f, 2.6f, 3.6f)) }),
        };

        static Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);

        static RoomsWalk Walk(string house, Vector2[] doors)
        {
            Layout.Landmark m = Layout.FindLandmark(house);
            var standing = CheckpointCheck.Solids(0).Concat(CheckpointCheck.Blocks());
            return new RoomsWalk(new Vector2(m.Center.x, m.Center.z), m.Yaw, m.Size, standing, CheckpointCheck.CratesOn(0), doors);
        }

        [Test]
        public void EveryRoom_CanBeWalkedInto()
        {
            var shut = new List<string>();
            foreach (var (house, doors, rooms) in homes)
            {
                RoomsWalk walk = Walk(house, doors);
                foreach (var (name, area) in rooms)
                    if (walk.FloorIn(area) < 0.8f)
                        shut.Add($"{house}: the {name}, {walk.FloorIn(area):0.0} m² to stand on");
            }
            Assert.IsEmpty(shut, string.Join("\n", shut));
        }

        // one stands 0.75 m before the lid and has 0.72 m to everything
        [Test]
        public void EveryContainer_HasRoomBeforeIt()
        {
            var closed = new List<string>();
            foreach (var (house, doors, _) in homes)
                foreach (string c in Walk(house, doors).Closed(Layout.FindLandmark(house).Size))
                    closed.Add($"{house}: {c}");
            Assert.IsEmpty(closed, string.Join("\n", closed));
        }

        // The locks of KeyPlan close the whole house: its rooms bring no way in that has no lock.
        [Test]
        public void LockedHouses_HaveNoOtherWayIn()
        {
            foreach (string house in new[] { "caravan_hotel", "bunker" })
                Assert.AreEqual(1, Layout.Doors.Count(d => d.House == house), house);
        }
    }
}
