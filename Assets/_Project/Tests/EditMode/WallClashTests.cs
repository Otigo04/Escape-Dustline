using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class WallClashTests
    {
        // a wall 6 m long, 2.8 high, 0.2 thick, with its middle at x = 0, running along z
        static WallCut.Wall Wall(float yaw = 0f) =>
            WallCut.Of(Matrix4x4.TRS(new Vector3(0f, 1.4f, 0f), Quaternion.Euler(0f, yaw, 0f), Vector3.one), Vector3.zero, new Vector3(0.2f, 2.8f, 6f)).Value;

        // a box as triangles, like a prop
        static List<Vector3> Prop(Vector3 at, Vector3 size)
        {
            var list = new List<Vector3>();
            Vector3 P(int i) => at + Vector3.Scale(size, new Vector3((i & 1) - 0.5f, (i >> 1 & 1), (i >> 2 & 1) - 0.5f));
            foreach (var f in new[] { (0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5) })
                list.AddRange(new[] { P(f.Item1), P(f.Item2), P(f.Item3), P(f.Item1), P(f.Item3), P(f.Item4) });
            return list;
        }

        [Test]
        public void OnlyLongThinHighBoxes_AreWalls()
        {
            Assert.IsNull(WallCut.Of(Matrix4x4.identity, Vector3.zero, new Vector3(1f, 1f, 1f)));
            Assert.IsNull(WallCut.Of(Matrix4x4.identity, Vector3.zero, new Vector3(4f, 0.3f, 0.2f)));
            Assert.IsNull(WallCut.Of(Matrix4x4.identity, Vector3.zero, new Vector3(0.2f, 3f, 0.2f)), "a post");
            Assert.IsNotNull(WallCut.Of(Matrix4x4.identity, Vector3.zero, new Vector3(4f, 2.4f, 0.2f)));
        }

        [Test]
        public void ABoxFromBlender_IsAWallToo()
        {
            // lies on its side and is a hundred times too small, the model turns and scales it
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(5f, 1.2f, 3f), Quaternion.Euler(-90f, 30f, 0f), Vector3.one * 100f);
            WallCut.Wall? wall = WallCut.Of(place, Vector3.zero, new Vector3(0.04f, 0.002f, 0.024f));
            Assert.IsNotNull(wall);
            Assert.AreEqual(2f, wall.Value.Half.x, 0.001f);
            Assert.AreEqual(1.2f, wall.Value.Half.y, 0.001f);
            Assert.AreEqual(0.1f, wall.Value.Half.z, 0.001f);
        }

        [Test]
        public void ABicycleInTheWall_IsFound_OneBesideItIsNot()
        {
            WallCut.Wall wall = Wall();
            Assert.IsTrue(WallCut.Cuts(wall, Prop(new Vector3(0.3f, 0f, 1f), new Vector3(1.7f, 1f, 0.5f)), Vector3.zero));
            Assert.IsFalse(WallCut.Cuts(wall, Prop(new Vector3(1.0f, 0f, 1f), new Vector3(1.7f, 1f, 0.5f)), Vector3.zero));
            Assert.IsFalse(WallCut.Cuts(wall, Prop(new Vector3(0f, 0f, 4f), new Vector3(1.7f, 1f, 0.5f)), Vector3.zero), "past its end");
        }

        [Test]
        public void ThePropMovesToTheSideItIsMostlyOn()
        {
            foreach (float yaw in new[] { 0f, 33f, 90f, 200f })
            {
                Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                foreach (float side in new[] { -1f, 1f })
                {
                    List<Vector3> prop = Prop(new Vector3(side * 0.3f, 0f, 1f), new Vector3(1.0f, 1f, 0.5f)).ConvertAll(p => turn * p);
                    Vector3? out_ = WallCut.WayOut(new[] { Wall(yaw) }, prop);
                    Assert.IsNotNull(out_);
                    Vector3 local = Quaternion.Inverse(turn) * out_.Value;
                    Assert.AreEqual(side * 0.32f, local.x, 0.01f, $"yaw {yaw}, side {side}");
                    Assert.AreEqual(0f, local.z, 0.01f);
                    Assert.IsFalse(WallCut.Cuts(Wall(yaw), prop, out_.Value));
                }
            }
        }

        [Test]
        public void NoRoomBetweenTwoWalls_NoWayOut()
        {
            Matrix4x4 beside = Matrix4x4.TRS(new Vector3(0.9f, 1.4f, 0f), Quaternion.identity, Vector3.one);
            var walls = new[] { Wall(), WallCut.Of(beside, Vector3.zero, new Vector3(0.2f, 2.8f, 6f)).Value };
            Assert.IsNull(WallCut.WayOut(walls, Prop(new Vector3(0.45f, 0f, 0f), new Vector3(1.4f, 1f, 0.5f))));
            Assert.AreEqual(Vector3.zero, WallCut.WayOut(walls, Prop(new Vector3(0.45f, 0f, 0f), new Vector3(0.5f, 1f, 0.5f))));
        }

        [Test]
        public void NothingInValeria_StandsInTheWallOfAHouse()
        {
            foreach (PropSpot p in ValeriaDressing.Stories())
                Check(p.Piece, p.Position, p.Yaw);
            foreach (ValeriaLayout.Prop p in ValeriaLayout.Props)
                Check(p.Piece, p.Position, p.Yaw);
        }

        static void Check(string piece, Vector3 at, float yaw)
        {
            List<Vector3> prop = Prop(Vector3.zero, Vector3.Scale(ValeriaKit.Info(piece).Size, new Vector3(0.9f, 1f, 0.9f))).ConvertAll(p => at + Quaternion.Euler(0f, yaw, 0f) * p);
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                for (int side = 0; side < 4; side++)
                {
                    // the doors are shut here: nothing may stand in them either
                    bool alongX = side < 2;
                    float off = (side % 2 == 0 ? 1f : -1f) * ((alongX ? s.Size.y : s.Size.x) * 0.5f - 0.1f);
                    Matrix4x4 place = Matrix4x4.TRS(s.Center + Vector3.up * 1.4f, Quaternion.Euler(0f, s.Yaw, 0f), Vector3.one);
                    WallCut.Wall? wall = WallCut.Of(place, alongX ? new Vector3(0f, 0f, off) : new Vector3(off, 0f, 0f), alongX ? new Vector3(s.Size.x, 2.8f, 0.2f) : new Vector3(0.2f, 2.8f, s.Size.y));
                    if (wall != null)
                        Assert.IsFalse(WallCut.Cuts(wall.Value, prop, Vector3.zero), $"{piece} at {at} stands in the wall of {s.Id}");
                }
        }
    }
}
