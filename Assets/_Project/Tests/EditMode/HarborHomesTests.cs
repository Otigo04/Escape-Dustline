using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.HarborLayout;

namespace Dustline.Tests
{
    // The houses of Rust Harbor that have rooms: every one can be walked into and every container in them opened. Like
    // BorderRoomsTests, from the boxes of the models (HarborMeasures), the scenes and the containers.
    public class HarborHomesTests
    {
        // x and z in the space of the model
        static readonly (string house, Vector2[] doors, (string name, Rect area)[] rooms)[] homes =
        {
            ("hotel", new[] { new Vector2(0f, -5.4f) }, new[] { ("lobby", R(-6.3f, -4.1f, 6.3f, 1f)), ("room 1", R(-6.3f, 1.3f, -2.5f, 4.4f)), ("bathroom", R(-2.3f, 1.3f, 0.4f, 4.4f)), ("room 2", R(0.6f, 1.3f, 6.3f, 4.4f)) }),
            ("port_office", new[] { new Vector2(-1.3f, -4.8f) }, new[] { ("office", R(-3.8f, -3.5f, 0.2f, 0.5f)), ("archive", R(-3.8f, 0.7f, 0.2f, 3.5f)), ("harbor master's room", R(0.4f, -3.5f, 3.8f, 3.5f)) }),
            ("karaoke", new[] { new Vector2(0f, -5.8f) }, new[] { ("bar", R(-5.9f, -4.6f, 5.9f, 1.4f)), ("back room", R(2.1f, 1.7f, 5.9f, 5f)) }),
        };

        static Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);

        static RoomsWalk Walk(string house, Vector2[] doors)
        {
            Layout.Landmark m = Layout.FindLandmark(house);
            return new RoomsWalk(Layout.Flat(m.Center), m.Yaw, m.Size, HarborCheck.Solids(0).Concat(HarborCheck.Blocks()), HarborCheck.CratesOn(0), doors);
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

        // The key of the port office locks both of its doors, they are where they were.
        [Test]
        public void ThePortOffice_HasTwoDoors() => Assert.AreEqual(2, Layout.Doors.Count(d => d.House == "port_office"));
    }
}
