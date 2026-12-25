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

        // a leaf of 1 m that turns from +x towards +z
        [Test]
        public void MovingLeaf_MakesRoom_OnlyWhereItGoes()
        {
            Vector3 hinge = Vector3.zero, now = new Vector3(1f, 0f, 0f), next = Quaternion.Euler(0f, -10f, 0f) * now;
            Assert.Greater(next.z, 0f);
            float need = SwingDoorMath.GiveWay(hinge, now, next, new Vector3(0.6f, 0f, 0.45f), 0.46f, out Vector3 way);
            Assert.Greater(need, 0f, "it comes towards him");
            Assert.Greater(way.z, 0.9f, "he goes ahead of it");
            Vector3 after = new Vector3(0.6f, 0f, 0.45f) + way * need;
            Assert.LessOrEqual(SwingDoorMath.GiveWay(hinge, now, next, after, 0.46f, out Vector3 _), 0.001f, "that is enough");
            Assert.AreEqual(0f, SwingDoorMath.GiveWay(hinge, now, next, new Vector3(0.6f, 0f, -0.3f), 0.46f, out Vector3 _), "it goes away from whoever is behind it");
            Assert.AreEqual(0f, SwingDoorMath.GiveWay(hinge, now, next, new Vector3(2f, 0f, 0.2f), 0.46f, out Vector3 _), "past its reach");
            Assert.AreEqual(0f, SwingDoorMath.GiveWay(hinge, now, next, new Vector3(-0.3f, 0f, 0.1f), 0.46f, out Vector3 _), "behind the hinge");
            // the other way round
            Assert.Greater(SwingDoorMath.GiveWay(hinge, next, now, new Vector3(0.6f, 0f, -0.3f), 0.46f, out way), 0f);
            Assert.Less(way.z, -0.9f);
        }

        // somebody in a corner: the leaf waits, nobody goes through the wall, and after a moment it lets go
        [Test]
        public void MovingLeaf_WaitsForSomebodyWhoCannotGetAway()
        {
            var wall = new GameObject("Corner");
            var who = new GameObject("Somebody");
            try
            {
                wall.transform.position = new Vector3(500.6f, 1f, 0.95f);
                wall.AddComponent<BoxCollider>().size = new Vector3(4f, 4f, 0.2f);
                // the side he would slide to
                var side = wall.AddComponent<BoxCollider>();
                side.center = new Vector3(-0.5f, 0f, -0.5f);
                side.size = new Vector3(0.2f, 4f, 1f);
                who.transform.position = new Vector3(500.6f, 1.1f, 0.45f);
                var body = who.AddComponent<CharacterController>();
                body.radius = 0.34f;
                body.skinWidth = 0.04f;
                var people = new[] { who.AddComponent<Combat.Health>() };
                Physics.SyncTransforms();
                Vector3 hinge = new Vector3(500f, 0f, 0f), now = hinge + Vector3.right, next = hinge + Quaternion.Euler(0f, -30f, 0f) * Vector3.right;
                var sweep = new DoorSweep();
                for (int i = 0; i < 10; i++)
                    Assert.IsFalse(sweep.Clear(hinge, now, next, 0.03f, people) || sweep.Wait(0.03f), "step " + i);
                Assert.Less(who.transform.position.z, 0.55f, "not into the wall");
                for (int i = 0; i < 10; i++)
                    sweep.Wait(0.03f);
                Assert.IsTrue(sweep.GaveUp && sweep.Clear(hinge, now, next, 0.03f, people), "nobody is held for good");
            }
            finally
            {
                Object.DestroyImmediate(wall);
                Object.DestroyImmediate(who);
            }
        }

        [Test]
        public void HourDoor_IsSolidUntilOneCanStepOverIt()
        {
            Assert.IsTrue(HourDoorRules.Solid(3.2f, 0f));
            Assert.IsTrue(HourDoorRules.Solid(3.2f, 0.5f), "halfway it still stands chest high");
            Assert.IsFalse(HourDoorRules.Solid(3.2f, 1f));
            for (float down = 0f; down <= 1f; down += 0.05f)
                if (!HourDoorRules.Solid(3.2f, down))
                    Assert.LessOrEqual(HourDoorRules.Standing(3.2f, down), 0.3f, "the step height of the player");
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
