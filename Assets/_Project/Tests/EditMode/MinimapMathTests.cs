using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class MinimapMathTests
    {
        const float Eps = 1e-4f;

        static void Near(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Eps, "x");
            Assert.AreEqual(expected.y, actual.y, Eps, "y");
        }

        [Test]
        public void CenterMapsToMiddle()
        {
            Near(new Vector2(0.5f, 0.5f), MinimapMath.WorldToMap(new Vector3(10f, 3f, -20f), new Vector2(10f, -20f), 100f, 45f));
        }

        [Test]
        public void ANameGoesWhereNoOtherNameIs()
        {
            var at = new Vector2(100f, 100f);
            var name = new Vector2(80f, 20f);
            var taken = new System.Collections.Generic.List<Rect>();
            Assert.AreEqual(0, MinimapMath.FreeSide(at, 30f, name, false, taken, out Rect right));
            Assert.Greater(right.xMin, 130f);
            Assert.AreEqual(0, MinimapMath.FreeSide(at, 30f, name, true, taken, out Rect left));
            Assert.Less(left.xMax, 100f);

            // both sides taken: above, then below, then not at all
            taken.Add(right);
            Assert.AreEqual(1, MinimapMath.FreeSide(at, 30f, name, false, taken, out Rect turned));
            Near(left.position, turned.position);
            taken.Add(left);
            Assert.AreEqual(2, MinimapMath.FreeSide(at, 30f, name, false, taken, out Rect above));
            Assert.LessOrEqual(above.yMax, 100f);
            taken.Add(above);
            Assert.AreEqual(3, MinimapMath.FreeSide(at, 30f, name, false, taken, out Rect below));
            Assert.GreaterOrEqual(below.yMin, 130f);
            taken.Add(below);
            Assert.AreEqual(-1, MinimapMath.FreeSide(at, 30f, name, false, taken, out _));
        }

        [Test]
        public void WithoutYawNorthIsUpAndEastIsRight()
        {
            Near(new Vector2(0.75f, 0.5f), MinimapMath.WorldToMap(new Vector3(25f, 0f, 0f), Vector2.zero, 100f, 0f));
            Near(new Vector2(0.5f, 0.75f), MinimapMath.WorldToMap(new Vector3(0f, 0f, 25f), Vector2.zero, 100f, 0f));
        }

        [Test]
        public void GameCameraForwardIsMapUp()
        {
            // the iso camera at yaw 45 looks along +x +z: that is straight up on the map
            Vector3 forward = new Vector3(1f, 0f, 1f).normalized * 20f;
            Vector2 map = MinimapMath.WorldToMap(forward, Vector2.zero, 100f, 45f);
            Assert.AreEqual(0.5f, map.x, Eps);
            Assert.AreEqual(0.7f, map.y, Eps);
        }

        [Test]
        public void MapToWorldInvertsWorldToMap()
        {
            var center = new Vector2(-12f, 7f);
            foreach (float yaw in new[] { 0f, 45f, 130f, -60f })
            {
                var world = new Vector3(31f, 0f, -44f);
                Vector2 map = MinimapMath.WorldToMap(world, center, 168f, yaw);
                Vector3 back = MinimapMath.MapToWorld(map, center, 168f, yaw);
                Assert.AreEqual(world.x, back.x, 1e-3f, $"yaw {yaw}");
                Assert.AreEqual(world.z, back.z, 1e-3f, $"yaw {yaw}");
            }
        }

        [Test]
        public void CornersStayInside()
        {
            // a map square of 100 m holds the world square of 100 m it was baked from
            Vector2 c = MinimapMath.WorldToMap(MinimapMath.MapToWorld(new Vector2(1f, 1f), Vector2.zero, 100f, 45f), Vector2.zero, 100f, 45f);
            Near(new Vector2(1f, 1f), c);
        }

        [Test]
        public void HeadingIsClockwiseFromUp()
        {
            Assert.AreEqual(0f, MinimapMath.Heading(new Vector3(1f, 0f, 1f), 45f), 1e-3f);
            Assert.AreEqual(90f, MinimapMath.Heading(new Vector3(1f, 0f, -1f), 45f), 1e-3f);
            Assert.AreEqual(-90f, MinimapMath.Heading(new Vector3(-1f, 0f, 1f), 45f), 1e-3f);
            Assert.AreEqual(180f, Mathf.Abs(MinimapMath.Heading(new Vector3(-1f, 0f, -1f), 45f)), 1e-3f);
            Assert.AreEqual(90f, MinimapMath.Heading(Vector3.right, 0f), 1e-3f);
        }

        [Test]
        public void FitSizeHoldsTheTurnedSquare()
        {
            Assert.AreEqual(160f, MinimapMath.FitSize(new Vector2(80f, 80f), 0f), 1e-3f);
            Assert.AreEqual(160f * Mathf.Sqrt(2f), MinimapMath.FitSize(new Vector2(80f, 80f), 45f), 1e-3f);

            // every corner of the world square lands inside the map
            float size = MinimapMath.FitSize(new Vector2(80f, 50f), 45f);
            foreach (Vector3 corner in new[] { new Vector3(80f, 0f, 50f), new Vector3(-80f, 0f, 50f), new Vector3(80f, 0f, -50f), new Vector3(-80f, 0f, -50f) })
            {
                Vector2 m = MinimapMath.WorldToMap(corner, Vector2.zero, size, 45f);
                Assert.That(m.x, Is.InRange(-1e-4f, 1.0001f));
                Assert.That(m.y, Is.InRange(-1e-4f, 1.0001f));
            }
        }

        [Test]
        public void ClampPinsFarPointsToTheEdge()
        {
            Vector2 inside = MinimapMath.ClampToSquare(new Vector2(10f, -20f), 50f, out bool c1);
            Assert.IsFalse(c1);
            Near(new Vector2(10f, -20f), inside);

            Vector2 far = MinimapMath.ClampToSquare(new Vector2(200f, 100f), 50f, out bool c2);
            Assert.IsTrue(c2);
            Near(new Vector2(50f, 25f), far);
        }
    }
}
