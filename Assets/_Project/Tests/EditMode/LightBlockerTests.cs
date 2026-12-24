using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What stops the flashlight (LightBlockers).
    public class LightBlockerTests
    {
        static bool Of(Vector3 at, Vector3 size, out LightBlockers.Block block, float feet = 0f, Quaternion? turn = null) =>
            LightBlockers.Of(Matrix4x4.TRS(at, turn ?? Quaternion.identity, Vector3.one), Vector3.zero, size, feet, out block);

        [Test]
        public void AWall_ReachesOverTheLamp_AndLiesInsideItself()
        {
            Assert.IsTrue(Of(new Vector3(0f, 1.2f, 0f), new Vector3(4f, 2.4f, 0.12f), out LightBlockers.Block wall));
            Assert.Greater(wall.Top, LightBlockers.LampHeight);
            Assert.Less(wall.Bottom, 0f);
            Assert.Greater(wall.A.magnitude, 2f, "tight at its corners");
            Assert.Less(wall.B.magnitude, 0.06f, "not in its own shadow");
            Assert.Greater(wall.B.magnitude, 0.02f);
        }

        [Test]
        public void AModelThatLiesDown_IsTheSameWall()
        {
            Assert.IsTrue(Of(new Vector3(0f, 1.5f, 0f), new Vector3(4f, 0.25f, 3f), out LightBlockers.Block wall, 0f, Quaternion.Euler(-90f, 0f, 0f)));
            Assert.Greater(wall.Top, LightBlockers.LampHeight);
            Assert.Less(Mathf.Min(wall.A.magnitude, wall.B.magnitude), 0.125f);
        }

        [Test]
        public void LowThings_Ramps_AndTheEdgeOfTheMap_LetItPass()
        {
            Assert.IsFalse(Of(new Vector3(0f, 0.6f, 0f), new Vector3(3f, 1.2f, 0.3f), out _), "a fence");
            Assert.IsFalse(Of(new Vector3(0f, 1.5f, 0f), new Vector3(1.4f, 0.2f, 6f), out _, 0f, Quaternion.Euler(35f, 0f, 0f)), "a stair");
            Assert.IsFalse(Of(new Vector3(0f, 2f, 0f), new Vector3(130f, 4f, 1f), out _), "the edge of the map");
            Assert.IsFalse(Of(new Vector3(0f, 6f, 0f), new Vector3(4f, 4f, 0.25f), out _), "the storey above");
        }

        [Test]
        public void Upstairs_TheFloorStopsIt_AndTheWallsBelowDoNotMatter()
        {
            Assert.IsTrue(Of(new Vector3(0f, 3.9f, 0f), new Vector3(6f, 0.2f, 8f), out LightBlockers.Block floor, 4f));
            Assert.Less(floor.Top, 4f, "the boards themselves stay lit");
            Assert.IsFalse(Of(new Vector3(0f, 1.95f, 0f), new Vector3(6f, 3.9f, 0.25f), out _, 4f));
            Assert.IsFalse(Of(new Vector3(0f, -0.1f, 0f), new Vector3(60f, 0.2f, 60f), out _), "the ground");
        }

        [Test]
        public void TheReach_EndsBehindTheWall_AndIsFullOutside()
        {
            Assert.AreEqual(PlayerFlashlight.Range, PlayerFlashlight.ReachFor(PlayerFlashlight.Range));
            Assert.Less(PlayerFlashlight.ReachFor(4f), 10f);
            for (float wall = 0.5f; wall < 18f; wall += 0.5f)
                Assert.Greater(PlayerFlashlight.ReachFor(wall), wall, "the wall itself is lit");
        }
    }
}
