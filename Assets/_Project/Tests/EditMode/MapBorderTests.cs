using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layer = Dustline.Raid.MapBorder.Layer;
using Style = Dustline.Raid.MapBorder.Style;

namespace Dustline.Tests
{
    // What stands and grows around the maps (MapBorder, MapBorders).
    public class MapBorderTests
    {
        static readonly (char side, Vector2 along, Vector2 outward)[] sides =
        {
            ('N', Vector2.right, Vector2.up), ('S', Vector2.right, Vector2.down), ('E', Vector2.up, Vector2.right), ('W', Vector2.up, Vector2.left)
        };

        static readonly Dictionary<MapBorder.Course, List<MapBorder.Spot>> planted = new Dictionary<MapBorder.Course, List<MapBorder.Spot>>();

        static List<MapBorder.Spot> Plant(MapBorder.Course c) => planted.TryGetValue(c, out var spots) ? spots : planted[c] = MapBorder.Plant(c);

        // the rectangle of a piece on the ground
        static bool Covers(MapBorder.Spot spot, Vector2 at, float by)
        {
            MapBorderKit.Size size = spot.Size;
            float a = spot.Yaw * Mathf.Deg2Rad;
            Vector2 d = at - new Vector2(spot.At.x, spot.At.z), right = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)), front = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            float x = Vector2.Dot(d, right), z = Vector2.Dot(d, front);
            return Mathf.Abs(x) <= size.Wide * spot.Scale + by && z >= -size.Front * spot.Scale - by && z <= size.Back * spot.Scale + by;
        }

        [Test]
        public void EveryRaidMap_HasABorder()
        {
            foreach (string scene in new[] { Core.SceneNames.Raid, Core.SceneNames.RaidSuburbs, Core.SceneNames.RaidHarvest, Core.SceneNames.RaidIndustrial, Core.SceneNames.RaidDepot, Core.SceneNames.RaidForest,
                         Core.SceneNames.RaidQuarry, Core.SceneNames.RaidOldTown, Core.SceneNames.RaidCheckpoint, Core.SceneNames.RaidHarbor, Core.SceneNames.RaidTutorial })
                Assert.Greater(MapBorders.Of(scene).Sum(c => Plant(c).Count), 300, scene);
        }

        // Where the player is stopped by the edge there is something to see, right before him.
        [Test]
        public void FirstRow_ShowsSomethingWhereverItBlocks()
        {
            foreach (MapBorder.Course c in MapBorders.All)
            {
                var open = new List<string>();
                MapBorder.Spot[] row = Plant(c).Where(s => s.First).ToArray();
                foreach (var (side, along, outward) in sides)
                {
                    bool wide = along.x > 0f;
                    float half = wide ? c.HalfX : c.HalfZ, edge = wide ? c.HalfZ : c.HalfX;
                    for (float s = -half + 0.4f; s < half - 0.4f; s += 0.25f)
                    {
                        Style style = c.StyleAt(side, s);
                        Vector2 at = outward * (edge + 0.35f) + along * s;
                        // rails, water, a fence of the map; next to them a piece may end a little earlier
                        if (style == Style.None || style == Style.Own || style == Style.Yard || c.Own != null && c.Own(at) < 0.8f || c.ToWay(at, out MapBorder.Way way) < 0.7f && way.Kind == MapBorder.WayKind.Free)
                            continue;
                        if (!row.Any(p => Covers(p, at, 0.3f)))
                            open.Add($"{side} {s:0.0}");
                    }
                }
                Assert.IsEmpty(open, c.Scene + c.Name + " " + string.Join(", ", open.Take(20)));
            }
        }

        // Rust Harbor is closed by four things that take turns: its fences, the sea, the beach and the jungle.
        [Test]
        public void Harbor_IsClosedAllAround()
        {
            var open = new List<string>();
            foreach (var (side, along, outward) in sides)
            {
                bool wide = along.x > 0f;
                float half = wide ? HarborLayout.HalfX : HarborLayout.HalfZ, edge = wide ? HarborLayout.HalfZ : HarborLayout.HalfX;
                for (float s = -half + 0.5f; s < half; s += 0.5f)
                {
                    Vector2 at = outward * (edge + 0.35f) + along * s;
                    if (HarborLayout.IsWet(at) || HarborLayout.Fences.Any(f => MapBorder.Distance(at, f.From, f.To) < 1.3f) || HarborLayout.Ways.Any(w => w.Kind == RoadKind.Street && w.DistanceTo(at) < w.HalfWidth + 0.8f) || HarborLayout.Barricades.Any(b => new Vector2(b.Position.x - at.x, b.Position.z - at.y).magnitude < 2.2f)
                        || new[] { MapBorders.HarborJungle, MapBorders.HarborBeach }.Any(c => Plant(c).Any(p => p.First && Covers(p, at, 0.35f))))
                        continue;
                    open.Add($"{side} {s:0.0}");
                }
            }
            Assert.IsEmpty(open, string.Join(", ", open));
        }

        // Nothing reaches into the ground the player can stand on, nothing stands on a road, on rails or in the sea.
        [Test]
        public void Things_StayOutside()
        {
            foreach (MapBorder.Course c in MapBorders.All)
                foreach (MapBorder.Spot spot in Plant(c))
                {
                    var at = new Vector2(spot.At.x, spot.At.z);
                    Assert.IsFalse(c.Skip(at) && !spot.First, $"{c.Scene}{c.Name}: {spot.Piece} at {at} is where another course begins");
                    if (spot.First)
                    {
                        // its front is the edge itself
                        for (int side = -1; side <= 1; side++)
                        {
                            float a = spot.Yaw * Mathf.Deg2Rad;
                            Vector2 front = at + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * side * spot.Size.Wide * spot.Scale - new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * spot.Size.Front * spot.Scale;
                            Assert.Less(Mathf.Min(c.HalfX - Mathf.Abs(front.x), c.HalfZ - Mathf.Abs(front.y)), 0.75f, $"{c.Scene}{c.Name}: {spot.Piece} at {at} stands on the map");
                        }
                        continue;
                    }
                    Assert.Greater(c.Depth(at), 0.3f, $"{c.Scene}{c.Name}: {spot.Piece} at {at}");
                    if (c.ToWay(at, out MapBorder.Way way) < 0f)
                        Assert.AreEqual(MapBorder.WayKind.Street, way.Kind, $"{c.Scene}{c.Name}: {spot.Piece} at {at} stands on a way that is not closed");
                }
        }

        // On the camera side nothing hides a player who stands on the map.
        [Test]
        public void Things_StayBelowTheLookOfTheCamera()
        {
            foreach (MapBorder.Course c in MapBorders.All)
                foreach (MapBorder.Spot spot in Plant(c))
                {
                    var at = new Vector2(spot.At.x, spot.At.z);
                    float top = spot.At.y + spot.Size.High * spot.Scale;
                    if (spot.First || spot.Piece == "Barrier")
                        Assert.IsTrue(at.x > -c.HalfX && at.y > -c.HalfZ || top < 1.75f, $"{c.Scene}{c.Name}: {spot.Piece} at {at} is {top:0.00} m high");
                    else
                        Assert.LessOrEqual(top, MapBorder.HighestAt(c, at) + 0.35f, $"{c.Scene}{c.Name}: {spot.Piece} at {at}");
                }
        }

        // The ground goes on from the edge without a step or a hole, as far as the camera sees.
        [Test]
        public void Ground_BeginsLevelAndHasNoHoles()
        {
            foreach (MapBorder.Course c in MapBorders.All.Where(c => !c.Over))
            {
                Dictionary<Layer, List<Vector3>> ground = MapBorder.Ground(c);
                float area = 0f;
                foreach (List<Vector3> corners in ground.Values)
                    for (int i = 0; i < corners.Count; i += 3)
                    {
                        Vector3 a = corners[i], b = corners[i + 1], d = corners[i + 2];
                        area += Mathf.Abs((b.x - a.x) * (d.z - a.z) - (b.z - a.z) * (d.x - a.x)) * 0.5f;
                        foreach (Vector3 p in new[] { a, b, d })
                            if (c.Depth(new Vector2(p.x, p.z)) < 0.001f)
                                Assert.AreEqual(0f, p.y, 0.001f, $"{c.Scene}: a step at {p}");
                    }
                float reach = MapBorder.Reach, least = 4f * reach * (c.HalfX + c.HalfZ) + Mathf.PI * reach * reach;
                Assert.Greater(area, least, c.Scene + " has holes");
                Assert.GreaterOrEqual(ground.Count, 4, c.Scene + ": one flat color again");
            }
        }

        [Test]
        public void EveryPieceAndTexture_IsThere()
        {
            foreach (string piece in MapBorderKit.Sizes.Keys)
                Assert.IsTrue(File.Exists(MapBorderKit.Folder + "Border_" + piece + ".fbx"), piece);
            foreach (MapBorder.Course c in MapBorders.All)
            {
                foreach (var ground in c.Grounds.Values)
                    Assert.IsTrue(File.Exists("Assets/_Project/Art/Textures/Ground/" + ground.texture + ".png"), ground.texture);
                foreach (string piece in $"{c.Tall} {c.Young} {c.Shrubs} {c.Small} {c.Yard} {c.Boxes}".Split(' '))
                    Assert.IsTrue(MapBorderKit.Sizes.ContainsKey(piece.Split('*')[0]), piece);
            }
        }

        // Never one shape in a row (a hedge is one, that is what it is): no kind makes up more than a third of the first row of a wood, and few stand next to their like.
        [Test]
        public void TheEdgeOfAWood_IsMixed()
        {
            foreach (MapBorder.Course c in MapBorders.All.Where(c => !c.Over))
            {
                string[] row = Plant(c).Where(s => s.First && c.StyleAt(new Vector2(s.At.x, s.At.z)) != Style.Hedge && !new[] { "Fence", "Fence_Broken", "Wall", "Block", "Gate", "Grass", "Flowers" }.Contains(s.Piece)).Select(s => s.Piece).ToArray();
                Assert.Less(row.GroupBy(p => p).Max(g => g.Count()), row.Length * 0.38f, c.Scene);
                Assert.Less(Enumerable.Range(1, row.Length - 1).Count(i => row[i] == row[i - 1]), row.Length * 0.15f, c.Scene);
            }
        }

        // Where the map has ground of its own, the border starts just above its sheets: in one height they would flicker.
        [Test]
        public void OverTheGroundOfAMap_TheBorderStaysAboveIt()
        {
            foreach (MapBorder.Course c in MapBorders.All.Where(c => c.Over))
                foreach (var layer in MapBorder.Ground(c))
                    foreach (Vector3 p in layer.Value)
                        Assert.GreaterOrEqual(p.y, MapBorder.Sheets - 0.0001f, $"{c.Scene} {c.Name} {layer.Key} at {p}");
        }

        // The great hall of Old Tungelheim reaches out over the gardens: a tree beside it must not cover a player in it.
        [Test]
        public void BesideTheGreatHall_NothingHidesWhoIsInIt()
        {
            Rect hall = MapBorders.OldTownGardens.Annex.Value;
            Assert.Less(MapBorder.HighestAt(MapBorders.OldTownGardens, new Vector2(hall.xMin - 0.5f, hall.center.y)), 2f);
            Assert.Greater(MapBorder.HighestAt(MapBorders.OldTownGardens, new Vector2(hall.xMax + 5f, hall.center.y)), 100f);
        }
    }
}
