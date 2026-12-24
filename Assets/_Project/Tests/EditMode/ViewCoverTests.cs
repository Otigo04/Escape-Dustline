using System.Collections.Generic;
using Dustline.CameraRig;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Which neighbour has to go while the player is in a house (OcclusionFader.Neighbours). The camera looks down at 50
    // degrees towards north east, so it stands in the south west.
    public class ViewCoverTests
    {
        static readonly Vector3 ToCamera = -(Quaternion.Euler(50f, 45f, 0f) * Vector3.forward);
        static readonly Vector2 Size = new Vector2(7f, 9f);

        static List<Vector3> House(float floor = 0f)
        {
            var points = new List<Vector3>();
            ViewCover.Points(new Vector3(0f, floor, 0f), 0f, Size, points);
            return points;
        }

        [Test]
        public void TheHouseBeforeIt_Hides_TheOneBehindDoesNot()
        {
            List<Vector3> points = House();
            Assert.IsTrue(ViewCover.Hides(new Vector3(-7f, 0f, -7f), 0f, Size, 0f, 8f, points, ToCamera), "south west, before it");
            Assert.IsTrue(ViewCover.Hides(new Vector3(-9f, 0f, 0f), 30f, Size, 0f, 8f, points, ToCamera), "west, turned");
            Assert.IsFalse(ViewCover.Hides(new Vector3(8f, 0f, 9f), 0f, Size, 0f, 8f, points, ToCamera), "north east, behind it");
            Assert.IsFalse(ViewCover.Hides(new Vector3(-25f, 0f, -25f), 0f, Size, 0f, 8f, points, ToCamera), "far before it");
        }

        [Test]
        public void UpstairsALowNeighbour_HidesNothing()
        {
            var at = new Vector3(-10f, 0f, -8f);
            Assert.IsTrue(ViewCover.Hides(at, 0f, Size, 0f, 5f, House(), ToCamera));
            Assert.IsFalse(ViewCover.Hides(at, 0f, Size, 0f, 5f, House(4f), ToCamera));
        }

        [Test]
        public void AHouseWallToWall_DoesNotHideByItsEaves()
        {
            Assert.IsFalse(ViewCover.Hides(new Vector3(7f, 0f, 0f), 0f, Size, 0f, 8f, House(), ToCamera));
        }

        [Test]
        public void ATree_HidesTheHouseBehindIt()
        {
            var tree = new Bounds(new Vector3(-6f, 3f, -6f), new Vector3(3f, 6f, 3f));
            Assert.IsTrue(ViewCover.Hides(tree, House(), ToCamera));
            tree.center = new Vector3(9f, 3f, 9f);
            Assert.IsFalse(ViewCover.Hides(tree, House(), ToCamera));
        }
    }
}
