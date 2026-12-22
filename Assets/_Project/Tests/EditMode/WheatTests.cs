using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class WheatTests
    {
        static readonly Vector2 East = new Vector2(1f, 0f);

        static CropGrid Real(int seed = 5) => new CropGrid(HarvestLayout.Fields, HarvestLayout.IsBare, HarvestLayout.Half, seed);

        static CropGrid Square(int seed = 5, string id = "square") =>
            new CropGrid(new[] { new HarvestLayout.Field(id, Crop.Wheat, -20f, -20f, 40f, 40f) }, null, 24f, seed);

        static int Count(CropGrid grid, CropState state)
        {
            int n = 0;
            for (int i = 0; i < grid.Mask.Length; i++)
                if (grid[i] == state)
                    n++;
            return n;
        }

        static int BurnOut(CropGrid grid, List<Vector2> down = null)
        {
            int steps = 0;
            while (grid.Burning.Count > 0 && steps < 5000)
            {
                grid.StepFire(East, down);
                steps++;
            }
            return steps;
        }

        [TearDown]
        public void Clean() => Wheat.End();

        [Test]
        public void Grid_FollowsTheLayout()
        {
            CropGrid grid = Real();
            Assert.AreEqual(CropState.Tall, grid.StateAt(-20f, -10f));
            Assert.AreEqual(CropState.None, grid.StateAt(HarvestLayout.CropCircle.x, HarvestLayout.CropCircle.z), "crop circle");
            Assert.AreEqual(CropState.None, grid.StateAt(58f, 58f), "threshing floor");
            Assert.AreEqual(CropState.Tall, grid.StateAt(58f, 58f + 18f), "ring");
            Assert.AreEqual(CropState.None, grid.StateAt(-72f, -70f), "start");
            Assert.AreEqual(CropState.None, grid.StateAt(500f, 0f), "outside");
            Assert.AreEqual(Crop.Corn, grid.KindOf(grid.IndexAt(46f, -30f)));
            Assert.AreEqual(Count(grid, CropState.Tall), grid.TallAtStart);
        }

        [Test]
        public void Cut_FlattensACircle_Once()
        {
            CropGrid grid = Square();
            Assert.AreEqual(1f, grid.Cover(0f, 0f, 3f));
            int fell = grid.Cut(0f, 0f, 3f);
            Assert.That(fell * CropGrid.Cell * CropGrid.Cell, Is.EqualTo(Mathf.PI * 9f).Within(2.5f));
            Assert.AreEqual(0f, grid.Cover(0f, 0f, 3f));
            Assert.AreEqual(CropState.Tall, grid.StateAt(4f, 0f));
            Assert.AreEqual(0, grid.Cut(0f, 0f, 3f));
            Assert.That(grid.Cover(3f, 0f, 3f), Is.InRange(0.3f, 0.8f));
        }

        [Test]
        public void Strip_IsAsWideAsAsked()
        {
            CropGrid grid = Square();
            grid.CutStrip(-10f, 0f, 10f, 0f, 5f);
            for (float x = -9.75f; x < 10f; x += 0.5f)
            {
                Assert.AreEqual(CropState.Cut, grid.StateAt(x, 2.1f));
                Assert.AreEqual(CropState.Cut, grid.StateAt(x, -2.1f));
                Assert.AreEqual(CropState.Tall, grid.StateAt(x, 2.9f));
                Assert.AreEqual(CropState.Tall, grid.StateAt(x, -2.9f));
            }
            Assert.AreEqual(CropState.Tall, grid.StateAt(13.5f, 0f));
        }

        [Test]
        public void Fire_EndsByItself_AndNeverTakesMoreThanItsShare()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                CropGrid grid = Square(seed);
                for (float x = -15f; x <= 15f; x += 10f)
                    grid.Ignite(x, 0f, 3f, 250);
                int steps = BurnOut(grid);
                Assert.Less(steps, 5000, "never ends");
                Assert.AreEqual(0, Count(grid, CropState.Burning));
                Assert.AreEqual(grid.Burnt, Count(grid, CropState.Ash));
                Assert.LessOrEqual(grid.Burnt, grid.TallAtStart * CropGrid.BurnLimit);
                Assert.Greater(grid.Burnt, grid.TallAtStart * 0.2f, "it did not spread");
            }
        }

        [Test]
        public void Fire_RunsWithTheWind()
        {
            CropGrid grid = Square();
            grid.Ignite(0f, 0f, 1f, 40);
            BurnOut(grid);
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < grid.Mask.Length; i++)
                if (grid[i] == CropState.Ash)
                {
                    sum += grid.PlaceOf(i).x;
                    n++;
                }
            Assert.Greater(sum / n, 1f);
        }

        [Test]
        public void Fire_SameSeed_SameAsh()
        {
            CropGrid a = Square(3), b = Square(3), c = Square(4);
            foreach (CropGrid grid in new[] { a, b, c })
            {
                grid.Ignite(0f, 0f, 1f);
                BurnOut(grid);
            }
            bool same = true;
            for (int i = 0; i < a.Mask.Length; i++)
            {
                Assert.AreEqual(a[i], b[i]);
                same &= a[i] == c[i];
            }
            Assert.IsFalse(same, "the seed does nothing");
        }

        [Test]
        public void ReaperRing_KeepsAThird_HoweverOftenItIsLit()
        {
            CropGrid grid = Real();
            int Standing()
            {
                int n = 0;
                HarvestLayout.Field ring = System.Array.Find(HarvestLayout.Fields, f => f.Id == CropGrid.RingId);
                for (int i = 0; i < grid.Mask.Length; i++)
                {
                    Vector2 at = grid.PlaceOf(i);
                    if (grid[i] == CropState.Tall && ring.Contains(at.x, at.y))
                        n++;
                }
                return n;
            }
            int before = Standing();
            Assert.Greater(before, 1000, "no ring");
            for (int round = 0; round < 3; round++)
            {
                for (int a = 0; a < 360; a += 30)
                    grid.Ignite(58f + Mathf.Sin(a * Mathf.Deg2Rad) * 18f, 58f + Mathf.Cos(a * Mathf.Deg2Rad) * 18f, 3f, 250);
                BurnOut(grid);
            }
            Assert.GreaterOrEqual(Standing(), before * 0.49f);
        }

        [Test]
        public void Rain_PutsItOut_AndCutCropDoesNotBurn()
        {
            CropGrid grid = Square();
            grid.Ignite(0f, 0f, 2f);
            grid.StepFire(East, null);
            Assert.Greater(grid.Extinguish(0f, 0f, 10f), 0);
            Assert.AreEqual(0, grid.Burning.Count);
            Assert.AreEqual(0, grid.Burnt, "young flames leave no ash");

            grid.Cut(0f, 0f, 3f);
            Assert.AreEqual(0, grid.Ignite(0f, 0f, 2.4f));
        }

        [Test]
        public void BurnedBlocks_AreTold()
        {
            CropGrid grid = Square();
            var down = new List<Vector2>();
            for (int round = 0; round < 4; round++)
            {
                grid.Ignite(0f, 0f, 6f, 80);
                BurnOut(grid, down);
            }
            Assert.Greater(down.Count, 0);
            foreach (Vector2 at in down)
                Assert.AreEqual(0f, grid.Cover(at.x, at.y, 1.4f));
        }

        [Test]
        public void Hiding_Rule()
        {
            Assert.AreEqual(float.PositiveInfinity, CropHiding.Range(false, 0f, 99f));
            Assert.AreEqual(7f, CropHiding.Range(true, 1.5f, 99f));
            Assert.AreEqual(14f, CropHiding.Range(true, 4f, 99f));
            Assert.AreEqual(float.PositiveInfinity, CropHiding.Range(true, 0f, 1f), "a shot gives it away");
            Assert.AreEqual(7f, CropHiding.Range(true, 0f, 1.6f));
            Assert.IsTrue(CropHiding.BarHidden(true, 9.5f, 99f));
            Assert.IsFalse(CropHiding.BarHidden(true, 8.5f, 99f));
            Assert.IsFalse(CropHiding.BarHidden(false, 20f, 99f));
        }

        [Test]
        public void Facade_IsHarmless_WithoutAField()
        {
            Wheat.End();
            Assert.IsFalse(Wheat.Active);
            Assert.IsFalse(Wheat.IsTall(Vector3.zero));
            Assert.AreEqual(0f, Wheat.Cover(Vector3.zero, 3f));
            Assert.DoesNotThrow(() =>
            {
                Wheat.Cut(Vector3.zero, 2f);
                Wheat.CutStrip(Vector3.zero, Vector3.one, 2f);
                Wheat.Ignite(Vector3.zero, 2f);
                Wheat.Wake(Vector3.zero, 2f);
            });
        }

        [Test]
        public void Facade_TellsWhatFell_OnlyWhenSomethingDid()
        {
            Wheat.Begin(Square());
            int told = 0;
            System.Action<Vector3, float> count = (at, radius) => told++;
            Wheat.Fell += count;
            try
            {
                Assert.IsTrue(Wheat.IsTall(new Vector3(0f, 1.1f, 0f)));
                Assert.IsFalse(Wheat.IsTall(new Vector3(0f, 4f, 0f)), "on a roof");
                Wheat.Cut(Vector3.zero, 2f);
                Wheat.Cut(Vector3.zero, 2f);
                Assert.AreEqual(1, told);
                Assert.IsFalse(Wheat.IsTall(Vector3.zero));
            }
            finally
            {
                Wheat.Fell -= count;
            }
        }
    }
}
