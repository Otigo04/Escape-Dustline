using System.Collections.Generic;
using System.Linq;
using Dustline.CameraRig;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class DoorTests
    {
        // a house with its openings in the front wall, felt along like the camera does it
        static List<Doorway> Feel(Vector3 center, float yaw, Vector2 size, params (float x, float width)[] doors)
        {
            Quaternion back = Quaternion.Euler(0f, -yaw, 0f);
            return Doorways.Find(center, yaw, size, (point, outward) =>
            {
                Vector3 local = back * (point - center);
                return Mathf.Abs(local.z - size.y * 0.5f) < 0.01f && doors.Any(d => Mathf.Abs(local.x - d.x) < d.width * 0.5f - 0.2f);
            });
        }

        [Test]
        public void EveryHouse_ShowsAllItsEntrances()
        {
            foreach (HouseType house in System.Enum.GetValues(typeof(HouseType)))
                foreach (float yaw in new[] { 0f, 90f, 217f })
                {
                    SuburbsLayout.HouseDoor[] doors = SuburbsLayout.DoorsOf(house);
                    var center = new Vector3(12f, 1f, -7f);
                    List<Doorway> found = Feel(center, yaw, SuburbsLayout.SizeOf(house), doors.Select(d => (d.X, d.Width)).ToArray());
                    Assert.AreEqual(doors.Length, found.Count, $"{house} {yaw}");
                    Vector3 front = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    foreach (Doorway door in found)
                    {
                        Assert.Greater(Vector3.Dot(door.Out, front), 0.99f, $"{house} {yaw}");
                        Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * (door.Position - center);
                        Assert.IsTrue(doors.Any(d => Mathf.Abs(d.X - local.x) < 0.3f), $"{house} {yaw}: {local}");
                    }
                }
        }

        [Test]
        public void CracksAndMissingWalls_AreNoEntrances()
        {
            Assert.IsEmpty(Feel(Vector3.zero, 0f, new Vector2(12f, 8f), (0f, 0.8f)));
            Assert.IsEmpty(Feel(Vector3.zero, 0f, new Vector2(12f, 8f), (0f, 9f)));
        }

        [Test]
        public void Door_OpensBeforeSomebodyReachesTheLeaf()
        {
            Assert.IsTrue(SwingDoorMath.Near(Vector3.zero, new Vector3(1.5f, 0f, 1.5f)));
            Assert.IsFalse(SwingDoorMath.Near(Vector3.zero, new Vector3(2.4f, 0f, 0f)));
            // somebody on the storey above does not open it
            Assert.IsFalse(SwingDoorMath.Near(Vector3.zero, new Vector3(0f, 4f, 0f)));
            // the leaf reaches 1.6 m into the room; at a run (6 m/s) it is open before he is there
            const float leaf = 1.6f, body = 0.38f, run = 6f;
            Assert.Greater(SwingDoorMath.OpenAt + body, run * 0.12f);
            Assert.Greater(SwingDoorMath.OpenAt, leaf + body);
        }

        [Test]
        public void Leaf_DoesNotCloseOnSomebody()
        {
            Vector3 hinge = Vector3.zero, edge = new Vector3(1f, 0f, 0f);
            Assert.IsTrue(SwingDoorMath.InTheWay(hinge, edge, new Vector3(0.5f, 0f, 0.3f), 0.5f));
            Assert.IsTrue(SwingDoorMath.InTheWay(hinge, edge, new Vector3(1.3f, 0f, 0f), 0.5f));
            Assert.IsFalse(SwingDoorMath.InTheWay(hinge, edge, new Vector3(0.5f, 0f, 0.6f), 0.5f));
        }

        [Test]
        public void SomeDoors_StandOpen_ButNotAll()
        {
            var doors = SuburbsLayout.Plots.SelectMany(p => p.Doors).ToList();
            int open = doors.Count(SwingDoorMath.StandsOpen);
            Assert.Greater(open, 0);
            Assert.Less(open, doors.Count * 2 / 3);
        }

        // an open leaf stands beside its door, near the wall of the house, not across the way
        [Test]
        public void OpenLeaves_StandAtTheirHouse()
        {
            foreach (string model in OpenDoorLeaves.Models)
                foreach (OpenDoorLeaves.Leaf leaf in OpenDoorLeaves.Of(model))
                {
                    Assert.Less(new Vector2(leaf.Center.x, leaf.Center.z).magnitude, 5f, model);
                    Vector2 middle = new Vector2(leaf.Center.x, leaf.Center.z);
                    Assert.AreEqual(leaf.Width * 0.5f, (middle - leaf.Hinge).magnitude, 0.001f, model);
                }
        }
    }
}
