using Dustline.CameraRig;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The dark in the round hole of a building (OcclusionFader.Shades): it fills the inside and touches nothing outside.
    public class HouseShadeTests
    {
        static readonly Vector3 Centre = new Vector3(12f, 0f, -7f);
        static readonly Vector2 Size = new Vector2(9f, 6f);

        static bool InBox(Vector3 point, float yaw)
        {
            OcclusionFader.InnerBox(Centre, yaw, Size, OcclusionFader.ShellThickness, 0f, 2.7f, out Vector3 middle, out Quaternion turn, out Vector3 scale);
            Vector3 local = Quaternion.Inverse(turn) * (point - middle);
            return Mathf.Abs(local.x) <= scale.x * 0.5f && Mathf.Abs(local.y) <= scale.y * 0.5f && Mathf.Abs(local.z) <= scale.z * 0.5f;
        }

        [Test]
        public void TheDark_CoversTheRoom_NotTheWallsAndNobodyBesideThem()
        {
            foreach (float yaw in new[] { 0f, 30f, 90f, 213f })
            {
                Vector3 At(float x, float y, float z) => Centre + Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, y, z);
                Assert.IsTrue(InBox(At(0f, 0.02f, 0f), yaw), "the floor");
                Assert.IsTrue(InBox(At(0f, -0.1f, 0f), yaw), "the ground below a lowered floor");
                Assert.IsTrue(InBox(At(4f, 1f, 2.5f), yaw), "furniture in the corner");
                Assert.IsTrue(InBox(At(0f, 2.4f, 0f), yaw), "a head");
                Assert.IsFalse(InBox(At(4.5f, 1f, 0f), yaw), "the wall");
                Assert.IsFalse(InBox(At(0f, 1f, -3.1f), yaw), "somebody leaning on the wall outside");
                Assert.IsFalse(InBox(At(0f, 3.2f, 0f), yaw), "the roof");
            }
        }

        [Test]
        public void SightPoints_AllLieInTheRoom()
        {
            foreach (float yaw in new[] { 0f, 45f, 198f })
            {
                Vector3 door = Centre + Quaternion.Euler(0f, yaw, 0f) * new Vector3(2f, 0f, 3f);
                var room = new RoomArea(Centre, Size, yaw, door);
                for (int i = 0; i < OcclusionFader.SightPoints; i++)
                    Assert.IsTrue(room.Contains(OcclusionFader.SightPoint(room, i)), $"yaw {yaw}, point {i}");
            }
        }

        [Test]
        public void ARoom_KnowsItsStorey()
        {
            var room = new RoomArea(Centre + Vector3.up * 4f, Size, 0f, Centre);
            Assert.IsTrue(room.Contains(Centre + Vector3.up * 5.1f));
            Assert.IsFalse(room.Contains(Centre + Vector3.up * 1.1f));
            Assert.IsFalse(room.Contains(Centre + new Vector3(4.6f, 5f, 0f)));
            Assert.IsTrue(room.Contains(Centre + new Vector3(4.6f, 5f, 0f), 0.2f));
        }
    }
}
