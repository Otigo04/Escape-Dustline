using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CutawayMathTests
    {
        static readonly Vector3 FromCamera = new Vector3(-1f, 1f, -1f);

        [Test]
        public void Inside_FollowsTheTurnOfTheHouse()
        {
            var center = new Vector3(10f, 0f, 10f);
            var size = new Vector2(9f, 8f);
            // turned by 90 degrees, the 9 m side runs along world z
            Assert.IsTrue(CutawayMath.Inside(center, 90f, size, center + new Vector3(0f, 0f, 4.2f), 0f));
            Assert.IsFalse(CutawayMath.Inside(center, 90f, size, center + new Vector3(4.2f, 0f, 0f), 0f));
            Assert.IsFalse(CutawayMath.Inside(center, 0f, size, center + new Vector3(0f, 0f, 4.3f), 0f));
            Assert.IsTrue(CutawayMath.Inside(center, 0f, size, center + new Vector3(0f, 0f, 4.3f), 0.5f));
        }

        [TestCase(0f, WallSide.Back, WallSide.Left)]
        [TestCase(180f, WallSide.Front, WallSide.Right)]
        [TestCase(90f, WallSide.Back, WallSide.Right)]
        [TestCase(270f, WallSide.Front, WallSide.Left)]
        public void NearSides_AreTheOnesFacingTheCamera(float yaw, WallSide a, WallSide b)
        {
            List<WallSide> near = CutawayMath.NearSides(yaw, FromCamera);
            CollectionAssert.AreEquivalent(new[] { a, b }, near);
        }

        [Test]
        public void NearSides_AreAlwaysTwo()
        {
            for (float yaw = 0f; yaw < 360f; yaw += 7.5f)
                Assert.AreEqual(2, CutawayMath.NearSides(yaw, FromCamera).Count, "yaw " + yaw);
        }
    }
}
