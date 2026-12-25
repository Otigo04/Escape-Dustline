using Dustline.Enemies;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What shows of a building with storeys (StoreyMath, StoreyBuilding), and who sleeps far away.
    public class StoreyRuleTests
    {
        [TestCase(0, 0f, 0)]
        [TestCase(0, 2.3f, 0)]
        [TestCase(0, 2.4f, 1)]
        [TestCase(1, 2.3f, 1)]
        [TestCase(1, 1.7f, 1)]
        [TestCase(1, 1.6f, 0)]
        [TestCase(1, 4f, 1)]
        [TestCase(1, 6.3f, 1)]
        [TestCase(1, 6.4f, 2)]
        [TestCase(2, 5.7f, 2)]
        [TestCase(2, 5.6f, 1)]
        [TestCase(2, 0f, 0)]
        [TestCase(0, 8f, 2)]
        [TestCase(2, 40f, Storeys.MaxFloor)]
        public void FloorChangesWithSlack(int current, float feet, int expected) =>
            Assert.AreEqual(expected, StoreyMath.NextFloor(current, feet));

        // The camera looks from the south-west. A wall along x at z 10, one along z at x 10.
        [TestCase(true, 0f, 12f, false, true)]
        [TestCase(true, 0f, 8f, false, false)]
        [TestCase(false, 12f, 0f, false, true)]
        [TestCase(false, 8f, 0f, false, false)]
        // in the doorway it stays the way it is
        [TestCase(true, 0f, 9.9f, true, true)]
        [TestCase(true, 0f, 9.9f, false, false)]
        [TestCase(true, 0f, 9.5f, true, false)]
        public void PartitionInFrontOfThePlayerIsCut(bool alongX, float x, float z, bool cut, bool expected) =>
            Assert.AreEqual(expected, StoreyMath.WallInFront(new Vector3(10f, 2f, 10f), alongX, new Vector3(x, 1f, z), new Vector3(-0.7f, 0f, -0.7f), cut));

        // part floor, roof, player floor, inside, blocking
        // 1. inside: the roof and everything above is gone, his own storey and those below stay
        [TestCase(2, true, 0, true, false, true)]
        [TestCase(1, false, 0, true, false, true)]
        [TestCase(0, false, 0, true, false, false)]
        [TestCase(2, false, 1, true, false, true)]
        [TestCase(1, false, 1, true, false, false)]
        [TestCase(0, false, 1, true, false, false)]
        [TestCase(2, true, 2, true, false, true)]
        // 2. outside and covered: the roof and the storeys above him go
        [TestCase(2, true, 0, false, true, true)]
        [TestCase(1, false, 0, false, true, true)]
        [TestCase(0, false, 0, false, true, false)]
        // 3. outside, nothing in the way: all of it shows
        [TestCase(2, true, 0, false, false, false)]
        [TestCase(1, false, 0, false, false, false)]
        [TestCase(0, false, 0, false, false, false)]
        public void WhatIsHidden(int part, bool roof, int player, bool inside, bool blocking, bool hidden) =>
            Assert.AreEqual(hidden, StoreyMath.Hidden(part, roof, player, inside, blocking));

        [Test]
        public void FootprintWithMargin()
        {
            var hall = new Rect(-10f, 5f, 20f, 8f);
            Assert.IsTrue(StoreyMath.Contains(hall, 0f, new Vector3(0f, 9f, 6f)));
            Assert.IsFalse(StoreyMath.Contains(hall, 0f, new Vector3(0f, 0f, 4.9f)));
            Assert.IsTrue(StoreyMath.Contains(hall, 0.2f, new Vector3(0f, 0f, 4.9f)));
            Assert.IsFalse(StoreyMath.Contains(hall, 0.2f, new Vector3(10.3f, 0f, 6f)));
        }

        [Test]
        public void PartNames()
        {
            Assert.AreEqual(0, StoreyBuilding.FloorNumber("L0"));
            Assert.AreEqual(2, StoreyBuilding.FloorNumber("L2"));
            Assert.AreEqual(-1, StoreyBuilding.FloorNumber("Roof"));
            Assert.AreEqual(-1, StoreyBuilding.FloorNumber("Lamp"));
            Assert.AreEqual(0, StoreyBuilding.WallNumber("Wall_N"));
            Assert.AreEqual(2, StoreyBuilding.WallNumber("Wall_S"));
            Assert.AreEqual(3, StoreyBuilding.WallNumber("Wall_W_2"));
            Assert.AreEqual(-1, StoreyBuilding.WallNumber("Wall_Pipe"));
            Assert.AreEqual(-1, StoreyBuilding.WallNumber("Wall_Steel"));
            Assert.AreEqual(-1, StoreyBuilding.WallNumber("Wall_Brick_Solid_4"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ACutWallKeepsItsPlinthAndItsDoor(bool alongX)
        {
            // two pillars with a gap of 2 m between them, 4 m high, 0.4 m thick, joined by a lintel at the top
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh box = cube.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 Box(float along, float width, float y, float height) => alongX
                ? Matrix4x4.TRS(new Vector3(along, y, 0f), Quaternion.identity, new Vector3(width, height, 0.4f))
                : Matrix4x4.TRS(new Vector3(0f, y, along), Quaternion.identity, new Vector3(0.4f, height, width));
            var wall = new Mesh();
            wall.CombineMeshes(new[]
            {
                new CombineInstance { mesh = box, transform = Box(-2f, 2f, 2f, 4f) },
                new CombineInstance { mesh = box, transform = Box(2f, 2f, 2f, 4f) },
                new CombineInstance { mesh = box, transform = Box(0f, 2f, 3.5f, 1f) }
            });
            Mesh cut = WallCut.Below(wall, Matrix4x4.identity, 0.8f, alongX);
            Object.DestroyImmediate(cube);

            Assert.AreEqual(0.8f, cut.bounds.max.y, 1e-3f);
            Assert.AreEqual(0f, cut.bounds.min.y, 1e-3f);
            Assert.AreEqual(6f, alongX ? cut.bounds.size.x : cut.bounds.size.z, 1e-3f);

            // the top is closed over the pillars, faces up, and leaves the door open
            Vector3[] v = cut.vertices;
            int[] t = cut.triangles;
            float top = 0f;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                if (Mathf.Min(a.y, Mathf.Min(b.y, c.y)) < 0.799f)
                    continue;
                Vector3 cross = Vector3.Cross(b - a, c - a);
                Assert.Greater(cross.y, 0f);
                top += cross.magnitude * 0.5f;
            }

            Assert.AreEqual(2f * 2f * 0.4f, top, 1e-3f);
            Object.DestroyImmediate(cut);
            Object.DestroyImmediate(wall);
        }

        // a garage front that is set back 1 m and touches the wall of the house: no slab from one to the other
        [Test]
        public void ACutWall_ClosesEveryPieceForItself()
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh box = cube.GetComponent<MeshFilter>().sharedMesh;
            var wall = new Mesh();
            wall.CombineMeshes(new[]
            {
                new CombineInstance { mesh = box, transform = Matrix4x4.TRS(new Vector3(-2f, 1.5f, 0f), Quaternion.identity, new Vector3(4f, 3f, 0.25f)) },
                new CombineInstance { mesh = box, transform = Matrix4x4.TRS(new Vector3(1.5f, 1.5f, -1f), Quaternion.identity, new Vector3(3f, 3f, 0.25f)) }
            });
            Mesh cut = WallCut.Below(wall, Matrix4x4.identity, 0.8f, true);
            Object.DestroyImmediate(cube);
            Vector3[] v = cut.vertices;
            int[] t = cut.triangles;
            float top = 0f;
            for (int i = 0; i < t.Length; i += 3)
                if (Mathf.Min(v[t[i]].y, Mathf.Min(v[t[i + 1]].y, v[t[i + 2]].y)) > 0.799f)
                    top += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude * 0.5f;
            Assert.AreEqual((4f + 3f) * 0.25f, top, 1e-3f);
            Object.DestroyImmediate(cut);
            Object.DestroyImmediate(wall);
        }

        [TestCase(false, true, 44f, false)]
        [TestCase(false, true, 46f, true)]
        [TestCase(true, true, 42f, true)]
        [TestCase(true, true, 39f, false)]
        [TestCase(true, false, 90f, false)]
        [TestCase(false, false, 90f, false)]
        public void WhoSleeps(bool asleep, bool idle, float distance, bool sleeps) =>
            Assert.AreEqual(sleeps, EnemySleep.ShouldSleep(asleep, idle, distance));
    }
}
