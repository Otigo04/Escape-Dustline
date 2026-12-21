using System.Collections.Generic;
using Dustline.Hub;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CampPathsTests
    {
        const int W = 32, D = 32;

        static bool[] Blocked(params RectInt[] rects) => CampPaths.Rasterize(W, D, rects);

        // Every path cell reaches every other one through path cells (8 neighbors).
        static int Components(CampPaths.Result r)
        {
            var seen = new bool[W * D];
            int parts = 0;
            for (int i = 0; i < W * D; i++)
            {
                if (!r.Path[i] || seen[i])
                    continue;
                parts++;
                var stack = new Stack<int>();
                stack.Push(i);
                seen[i] = true;
                while (stack.Count > 0)
                {
                    int c = stack.Pop();
                    int x = c % W, z = c / W;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            int nx = x + dx, nz = z + dz;
                            if (nx < 0 || nz < 0 || nx >= W || nz >= D)
                                continue;
                            int n = nx + nz * W;
                            if (r.Path[n] && !seen[n])
                            {
                                seen[n] = true;
                                stack.Push(n);
                            }
                        }
                }
            }
            return parts;
        }

        static int Count(bool[] cells)
        {
            int n = 0;
            foreach (bool c in cells)
                if (c)
                    n++;
            return n;
        }

        [Test]
        public void DoorCell_FollowsTheRotation()
        {
            var rect = new RectInt(10, 10, 4, 3);
            var free = new bool[W * D];
            Assert.AreEqual(new Vector2Int(12, 9), CampPaths.DoorCell(rect, 0, W, D, free));
            Assert.AreEqual(new Vector2Int(9, 11), CampPaths.DoorCell(rect, 1, W, D, free));
            Assert.AreEqual(new Vector2Int(12, 13), CampPaths.DoorCell(rect, 2, W, D, free));
            Assert.AreEqual(new Vector2Int(14, 11), CampPaths.DoorCell(rect, 3, W, D, free));
        }

        [Test]
        public void DoorCell_SideStepsWhenTheFrontIsTaken_AndIsNullWhenWalledIn()
        {
            var rect = new RectInt(10, 10, 4, 3);
            bool[] blocked = Blocked(rect, new RectInt(11, 9, 3, 1));
            Vector2Int? door = CampPaths.DoorCell(rect, 0, W, D, blocked);
            Assert.IsTrue(door.HasValue);
            Assert.AreEqual(new Vector2Int(10, 9), door.Value);

            bool[] closed = Blocked(rect, new RectInt(9, 9, 6, 1), new RectInt(9, 13, 6, 1), new RectInt(9, 10, 1, 3), new RectInt(14, 10, 1, 3));
            Assert.IsFalse(CampPaths.DoorCell(rect, 0, W, D, closed).HasValue);

            // at the edge of the plot the door moves around the side
            Vector2Int? edge = CampPaths.DoorCell(new RectInt(4, 0, 4, 4), 0, W, D, Blocked(new RectInt(4, 0, 4, 4)));
            Assert.IsTrue(edge.HasValue);
            Assert.IsTrue(edge.Value.y >= 0);
        }

        [Test]
        public void Build_JoinsEveryDoorToTheRoot_AsOneNetwork_NeverUnderAFootprint()
        {
            var rects = new[] { new RectInt(3, 20, 4, 4), new RectInt(24, 22, 4, 3), new RectInt(22, 4, 4, 4), new RectInt(5, 4, 3, 3) };
            bool[] blocked = Blocked(rects);
            var doors = new List<Vector2Int>();
            for (int i = 0; i < rects.Length; i++)
                doors.Add(CampPaths.DoorCell(rects[i], i, W, D, blocked).Value);

            CampPaths.Result r = CampPaths.Build(W, D, blocked, new[] { new Vector2Int(16, 16) }, doors);

            Assert.IsEmpty(r.Unreached);
            Assert.AreEqual(1, Components(r));
            Assert.IsTrue(r.IsPath(new Vector2Int(16, 16)));
            foreach (Vector2Int door in doors)
                Assert.IsTrue(r.IsPath(door), door.ToString());
            for (int i = 0; i < W * D; i++)
                Assert.IsFalse(r.Path[i] && blocked[i], $"path under a footprint at {i % W},{i / W}");
        }

        [Test]
        public void Build_NeighborsShareATrunk_InsteadOfParallelPaths()
        {
            // three stalls in a row far from the root, all facing it
            var rects = new[] { new RectInt(4, 24, 4, 3), new RectInt(10, 24, 4, 3), new RectInt(16, 24, 4, 3) };
            bool[] blocked = Blocked(rects);
            var doors = new List<Vector2Int>();
            foreach (RectInt rect in rects)
                doors.Add(CampPaths.DoorCell(rect, 0, W, D, blocked).Value);
            var root = new[] { new Vector2Int(12, 3) };

            CampPaths.Result together = CampPaths.Build(W, D, blocked, root, doors);

            int alone = 0;
            foreach (Vector2Int door in doors)
                alone += Count(CampPaths.Build(W, D, blocked, root, new[] { door }).Path);

            // one trunk with short branches is far less ground than three separate ways
            Assert.Less(Count(together.Path), alone * 0.6f);
            Assert.AreEqual(1, Components(together));
        }

        [Test]
        public void Build_AddsAShortcut_OnlyBetweenNeighborsFarApartAlongTheTree()
        {
            // two doors on a line, the root far below between them: the second joins the first one's way halfway down
            var doors = new[] { new Vector2Int(6, 22), new Vector2Int(18, 22) };
            var root = new[] { new Vector2Int(12, 2) };
            bool[] blocked = new bool[W * D];

            CampPaths.Result plain = CampPaths.Build(W, D, blocked, root, doors);
            var eager = new CampPaths.Settings { ShortcutRange = 14f, Detour = 1.2f, DetourSlack = 0f };
            CampPaths.Result linked = CampPaths.Build(W, D, blocked, root, doors, eager);
            CampPaths.Result none = CampPaths.Build(W, D, blocked, root, doors, new CampPaths.Settings { ShortcutRange = 14f, Detour = 1.2f, DetourSlack = 0f, MaxShortcuts = 0 });

            Assert.AreEqual(0, plain.Shortcuts);
            Assert.AreEqual(1, linked.Shortcuts);
            Assert.AreEqual(0, none.Shortcuts);
            Assert.IsTrue(linked.IsPath(new Vector2Int(12, 22)) || linked.IsPath(new Vector2Int(12, 21)) || linked.IsPath(new Vector2Int(12, 23)));
            Assert.IsFalse(plain.IsPath(new Vector2Int(12, 22)));
        }

        [Test]
        public void Build_ReportsWalledInDoors_AndStillJoinsTheOthers()
        {
            bool[] blocked = Blocked(new RectInt(19, 19, 5, 1), new RectInt(19, 23, 5, 1), new RectInt(19, 20, 1, 3), new RectInt(23, 20, 1, 3));
            var doors = new[] { new Vector2Int(21, 21), new Vector2Int(5, 5) };
            CampPaths.Result r = CampPaths.Build(W, D, blocked, new[] { new Vector2Int(10, 10) }, doors);

            CollectionAssert.AreEqual(new[] { new Vector2Int(21, 21) }, r.Unreached);
            Assert.IsTrue(r.IsPath(new Vector2Int(5, 5)));
        }

        static List<CampPaths.Thing> Camp(bool campfire)
        {
            var things = new List<CampPaths.Thing>
            {
                new CampPaths.Thing { Id = "", Rect = new RectInt(15, 29, 2, 1), HasDoor = true },
                new CampPaths.Thing { Id = "", Rect = new RectInt(16, 17, 6, 4), HasDoor = true },
                new CampPaths.Thing { Id = "storage", Rect = new RectInt(28, 0, 4, 4), Rotation = 1, HasDoor = true },
                new CampPaths.Thing { Id = "weapon_forge", Rect = new RectInt(20, 0, 4, 4), Rotation = 0, HasDoor = true },
                new CampPaths.Thing { Id = "armor_forge", Rect = new RectInt(28, 4, 4, 4), Rotation = 1, HasDoor = true },
                new CampPaths.Thing { Id = "container", Rect = new RectInt(28, 8, 4, 4), Rotation = 1, HasDoor = true },
                new CampPaths.Thing { Id = "trader_post", Rect = new RectInt(28, 12, 3, 4), Rotation = 1, HasDoor = true },
                new CampPaths.Thing { Id = "weapon_dealer", Rect = new RectInt(3, 22, 4, 3), Rotation = 3, HasDoor = true },
                new CampPaths.Thing { Id = "armor_dealer", Rect = new RectInt(3, 15, 4, 3), Rotation = 3, HasDoor = true },
                new CampPaths.Thing { Id = "scrap_dealer", Rect = new RectInt(3, 8, 4, 3), Rotation = 3, HasDoor = true },
                new CampPaths.Thing { Id = "tailor_tent", Rect = new RectInt(9, 26, 4, 3), Rotation = 0, HasDoor = true },
                new CampPaths.Thing { Id = "tent", Rect = new RectInt(10, 2, 2, 2), Rotation = 0, HasDoor = true },
                new CampPaths.Thing { Id = "crate", Rect = new RectInt(14, 10, 1, 1) },
                new CampPaths.Thing { Id = "barrel", Rect = new RectInt(18, 12, 1, 1) },
                new CampPaths.Thing { Id = "bench", Rect = new RectInt(12, 14, 2, 1) },
            };
            if (campfire)
                things.Add(new CampPaths.Thing { Id = CampPaths.CampfireId, Rect = new RectInt(16, 10, 1, 1) });
            return things;
        }

        [Test]
        public void Plan_GrowsFromTheCampfire_WithAPlaza_AndGivesOnlyBuildingsDoors()
        {
            CampPathShape.Input input = CampPaths.Plan(W, D, Camp(true));

            // 2 fixed structures, 9 buildings and the tent; the crate, barrel, bench and fire have none
            Assert.AreEqual(12, input.Doors.Count);
            Assert.IsTrue(input.Plaza.HasValue);
            Assert.AreEqual(new Vector2(16.5f, 10.5f), input.Plaza.Value);
            Assert.IsEmpty(input.Network.Unreached);
            Assert.IsTrue(input.Network.IsPath(new Vector2Int(16, 9)) || input.Network.IsPath(new Vector2Int(15, 10)));
            Assert.AreEqual(1, Components(input.Network));
        }

        [Test]
        public void Plan_WithoutCampfire_StartsAtTheFirstDoor()
        {
            CampPathShape.Input input = CampPaths.Plan(W, D, Camp(false));
            Assert.IsFalse(input.Plaza.HasValue);
            Assert.IsEmpty(input.Network.Unreached);
            Assert.AreEqual(1, Components(input.Network));
        }

        [Test]
        public void Shape_CoversThePaths_NotTheFootprints_AndFacesUp()
        {
            CampPathShape.Input input = CampPaths.Plan(W, D, Camp(true));
            CampPathShape.Field field = CampPathShape.BuildField(input);

            foreach (Vector2Int door in input.Doors)
                Assert.IsTrue(field.OnPath(door.x + 0.5f, door.y + 0.5f), $"door {door}");
            // the smoothed lines run on the shape (they may cut the staircase of the cells)
            foreach (List<Vector2Int> branch in input.Branches)
            {
                Assert.IsTrue(field.OnPath(branch[0].x + 0.5f, branch[0].y + 0.5f));
                Assert.IsTrue(field.OnPath(branch[branch.Count - 1].x + 0.5f, branch[branch.Count - 1].y + 0.5f));
                foreach (Vector2 p in CampPathShape.Smooth(branch, input.Blocked, W, D))
                    Assert.IsTrue(field.OnPath(p.x, p.y), $"point {p} of a path lies off the shape");
            }

            Dictionary<Vector2Int, CampPathShape.ChunkMesh> chunks = CampPathShape.Triangulate(field);
            Assert.LessOrEqual(chunks.Count, 4);
            int vertices = 0;
            foreach (CampPathShape.ChunkMesh mesh in chunks.Values)
            {
                vertices += mesh.Vertices.Count;
                for (int t = 0; t < mesh.Triangles.Count; t += 3)
                {
                    Vector3 a = mesh.Vertices[mesh.Triangles[t]], b = mesh.Vertices[mesh.Triangles[t + 1]], c = mesh.Vertices[mesh.Triangles[t + 2]];
                    Assert.GreaterOrEqual(Vector3.Cross(b - a, c - a).y, 0f, "triangle faces down");
                    Vector3 mid = (a + b + c) / 3f;
                    // the edge may reach one sample (a third of a meter) under a footprint: the wall hides it
                    foreach (RectInt r in input.Footprints)
                        Assert.IsFalse(mid.x > r.xMin + 0.34f && mid.x < r.xMax - 0.34f && mid.z > r.yMin + 0.34f && mid.z < r.yMax - 0.34f,
                            $"path triangle at {mid} under {r}");
                }
            }

            float area = CampPathShape.Area(chunks);
            int cells = Count(input.Network.Path);
            // a path is about 1.25 m wide, the plaza and the door aprons add some
            Assert.Greater(area, cells * 0.7f);
            Assert.Less(area, cells * 2.2f + 40f);
            Assert.Less(vertices, 20000);
        }

        [Test]
        public void WholeCamp_RebuildsFastEnoughForAPhone()
        {
            List<CampPaths.Thing> camp = Camp(true);
            CampPathShape.Triangulate(CampPathShape.BuildField(CampPaths.Plan(W, D, camp)));

            var watch = System.Diagnostics.Stopwatch.StartNew();
            const int runs = 5;
            for (int i = 0; i < runs; i++)
                CampPathShape.Triangulate(CampPathShape.BuildField(CampPaths.Plan(W, D, camp)));
            double each = watch.Elapsed.TotalMilliseconds / runs;
            Debug.Log($"Camp paths: {each:0.0} ms per rebuild in the editor");
            // the phone is several times slower than the editor; this keeps a placement far below a 50 ms hitch there
            Assert.Less(each, 12.0, $"{each:0.0} ms");
        }

        [Test]
        public void Clutter_LosesItsGrassOnPaths_ButKeepsThePebbles()
        {
            var parent = new GameObject("Clutter").transform;
            try
            {
                var items = CampClutter.Scatter(80, 32f, 32f, new System.Random(3));
                Mesh tuft = new Mesh(), pebble = new Mesh();
                var clutter = new CampClutter(parent, items, tuft, pebble, null, null);
                clutter.Apply(new List<RectInt>(), p => p.x < 16f);
                for (int i = 0; i < items.Count; i++)
                    Assert.AreEqual(!items[i].Stone && items[i].Position.x < 16f, clutter.IsCovered(i));
                clutter.Destroy();
                Object.DestroyImmediate(tuft);
                Object.DestroyImmediate(pebble);
            }
            finally
            {
                Object.DestroyImmediate(parent.gameObject);
            }
        }

        [Test]
        public void Interact_PrefersWhatThePlayerFaces_WithinReach()
        {
            Vector3 player = Vector3.zero;
            Vector3 ahead = new Vector3(0f, 0f, 2.2f), behind = new Vector3(0f, 0f, -1.6f);
            Assert.Less(HubInteractable.Score(player, Vector3.forward, ahead), HubInteractable.Score(player, Vector3.forward, behind));
            // without a facing it is plain distance
            Assert.AreEqual(1.6f, HubInteractable.Score(player, Vector3.zero, behind), 1e-4f);
            // something right at the feet still wins over something far ahead
            Assert.Less(HubInteractable.Score(player, Vector3.forward, new Vector3(0.3f, 0f, -0.3f)), HubInteractable.Score(player, Vector3.forward, new Vector3(0f, 0f, 3f)));
        }
    }
}
