using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The places between the houses of Valeria (ValeriaScenes): nothing in the way of anybody, and no more empty land.
    public class ValeriaScenesTests
    {
        static readonly string[] Green = { "Bush", "Grass_Tuft", "Flower_Patch", "Tree_Leaf", "Tree_Pine", "Tree_Fallen", "Crop_Row", "Reed_Clump", "Pole_Power" };

        // id and position of the quest places, read without JsonUtility so the test also runs outside of Unity
        static IEnumerable<(string id, Vector2 at)> Places()
        {
            float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
            foreach (Match m in Regex.Matches(File.ReadAllText("Assets/_Project/Resources/Quests/quests.places.json"),
                         "\"id\": \"(\\w+)\", \"map\": \"valeria\".*?\"x\": (-?[\\d.]+), \"z\": (-?[\\d.]+)"))
                yield return (m.Groups[1].Value, new Vector2(Number(m.Groups[2].Value), Number(m.Groups[3].Value)));
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        // half width and half depth of a piece
        static Vector2 Half(string piece)
        {
            Vector3 size = ValeriaKit.Info(piece).Size;
            return new Vector2(size.x, size.z) * 0.5f;
        }

        // from a point to the turned footprint of a piece
        static float Away(Vector2 p, PropSpot spot)
        {
            float a = spot.Yaw * Mathf.Deg2Rad;
            Vector2 d = p - Flat(spot.Position), half = Half(spot.Piece);
            float x = Mathf.Abs(d.x * Mathf.Cos(a) - d.y * Mathf.Sin(a)) - half.x * spot.Stretch, z = Mathf.Abs(d.x * Mathf.Sin(a) + d.y * Mathf.Cos(a)) - half.y;
            return new Vector2(Mathf.Max(0f, x), Mathf.Max(0f, z)).magnitude;
        }

        static IEnumerable<Vector2> Outline(PropSpot spot)
        {
            float a = spot.Yaw * Mathf.Deg2Rad;
            Vector2 half = Half(spot.Piece), right = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)), forward = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            for (float u = -1f; u <= 1f; u += 0.5f)
                for (float v = -1f; v <= 1f; v += 0.5f)
                    yield return Flat(spot.Position) + right * (half.x * u) + forward * (half.y * v);
        }

        [Test]
        public void Scenes_AreInNobodysWay()
        {
            Assert.That(Places().Count(), Is.GreaterThan(8));
            var bad = new List<string>();
            var others = ValeriaLayout.Props.Select(p => new PropSpot(p.Piece, p.Position, p.Yaw)).Concat(ValeriaDressing.Stories().Where(s => !ValeriaScenes.Spots().Any(q => q.Position == s.Position))).ToArray();
            foreach (ValeriaScenes.Scene scene in ValeriaScenes.All)
                foreach (PropSpot part in scene.Parts)
                {
                    Assert.IsTrue(ValeriaKit.Known(part.Piece), part.Piece);
                    if (part.Piece == "Flower_Patch")
                        continue;
                    string who = $"{scene.Id}: {part.Piece} at {part.Position.x},{part.Position.z}";
                    void Clear(Vector2 from, float least, string what)
                    {
                        float d = Away(from, part);
                        if (d < least)
                            bad.Add($"{who}: {d:0.0} m to {what}");
                    }
                    foreach (Vector2 p in Outline(part))
                    {
                        var at = new Vector3(p.x, 0f, p.y);
                        if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > ValeriaLayout.Half - 0.2f)
                            bad.Add(who + ": off the map");
                        bad.AddRange(ValeriaLayout.Roads.Where(r => r.DistanceTo(p) < r.HalfWidth).Select(r => $"{who}: on {r.Id}"));
                        bad.AddRange(ValeriaLayout.Structures.Where(s => s.Inside(at, 0.4f)).Select(s => $"{who}: in {s.Id}"));
                        if (ValeriaLayout.IsSolid(at))
                            bad.Add(who + ": in something solid");
                        // the wall and the yard of a stronghold (FortPlanner)
                        foreach (FortPlan.Site fort in FortPlan.Sites("valeria"))
                        {
                            ValeriaLayout.Structure house = ValeriaLayout.Structures.First(s => s.Inside(new Vector3(fort.At.x, 0f, fort.At.y), 0f));
                            if (house.Inside(at, FortPlanner.WallAt + 0.8f))
                                bad.Add($"{who}: where {fort.Id} gets its wall");
                        }
                    }
                    foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures.Where(s => s.Enterable))
                        foreach (Vector3 door in s.Doors)
                            Clear(Flat(door), 1.8f, "a door of " + s.Id);
                    foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers.Where(c => c.Level == 0))
                        Clear(Flat(c.Position), 1.3f, "a crate");
                    foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                        Clear(Flat(e.Position), 4f, e.Id);
                    foreach (Vector2 start in ValeriaLayout.PlayerStarts)
                        Clear(start, 3.5f, "a start");
                    foreach (Vector2 spot in ValeriaLayout.ReinforcementSpots)
                        Clear(spot, 1.5f, "a reinforcement spot");
                    foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
                        foreach (Vector3 post in s.Waypoints.Append(s.Position))
                            Clear(Flat(post), 1.2f, "squad " + s.Id);
                    foreach (CampPlan.Site site in CampPlan.Sites("valeria"))
                        Clear(Flat(site.At), CampKits.Of(site.Size).Ground, "camp " + site.Id);
                    foreach (var (id, at) in Places())
                        Clear(at, 1.5f, id);
                    foreach (PropSpot other in others.Concat(ValeriaScenes.Spots().Where(q => q.Position != part.Position)).Where(o => o.Piece != "Flower_Patch"))
                        if (Outline(other).Any(p => Away(p, part) < 0.15f) || Outline(part).Any(p => Away(p, other) < 0.15f))
                            bad.Add($"{who}: in {other.Piece} at {other.Position.x},{other.Position.z}");
                    foreach (ValeriaLayout.WallLine wall in ValeriaLayout.Walls)
                        for (float t = 0f; t <= 1f; t += 0.05f)
                            if (Away(Vector2.Lerp(wall.From, wall.To, t), part) < 0.4f)
                            {
                                bad.Add($"{who}: in a {wall.Piece}");
                                break;
                            }
                }
            Assert.IsEmpty(bad, string.Join("\n", bad.Distinct()));
        }

        // A walk over a grid of a quarter metre with everything solid of the plan in it, half a metre away from it as the NavMesh
        // is: from the first start to every other start, exit, squad post, corner of a round, quest place, crate and door outside.
        [Test]
        public void EverywhereYouHaveToGo_YouStillGet()
        {
            const float Cell = 0.25f, Clear = 0.45f;
            int n = Mathf.RoundToInt(ValeriaLayout.Half * 2f / Cell);
            var shut = new bool[n, n];
            Vector2 At(int x, int z) => new Vector2((x + 0.5f) * Cell - ValeriaLayout.Half, (z + 0.5f) * Cell - ValeriaLayout.Half);
            int Index(float v) => Mathf.Clamp(Mathf.FloorToInt((v + ValeriaLayout.Half) / Cell), 0, n - 1);

            // of a tree only the trunk stands in the way
            foreach (PropSpot spot in ValeriaDressing.Generate().Concat(ValeriaLayout.Props.Select(p => new PropSpot(p.Piece, p.Position, p.Yaw))))
            {
                SuburbsKit.Piece info = ValeriaKit.Info(spot.Piece);
                if (!info.Solid)
                    continue;
                bool tree = spot.Piece == "Tree_Leaf" || spot.Piece == "Tree_Pine";
                float reach = info.Size.magnitude;
                for (int x = Index(spot.Position.x - reach); x <= Index(spot.Position.x + reach); x++)
                    for (int z = Index(spot.Position.z - reach); z <= Index(spot.Position.z + reach); z++)
                        shut[x, z] |= tree ? Vector2.Distance(At(x, z), Flat(spot.Position)) < 0.25f + Clear : Away(At(x, z), spot) < Clear;
            }
            for (int x = 0; x < n; x++)
                for (int z = 0; z < n; z++)
                {
                    var p = new Vector3(At(x, z).x, 0f, At(x, z).y);
                    shut[x, z] |= ValeriaLayout.IsSolid(p) || ValeriaLayout.Structures.Any(s => s.Inside(p, 0.2f));
                }

            var seen = new bool[n, n];
            var open = new Queue<(int x, int z)>();
            void Go(int x, int z)
            {
                if (x < 0 || z < 0 || x >= n || z >= n || seen[x, z] || shut[x, z])
                    return;
                seen[x, z] = true;
                open.Enqueue((x, z));
            }
            Go(Index(ValeriaLayout.PlayerStart.x), Index(ValeriaLayout.PlayerStart.z));
            while (open.Count > 0)
            {
                var (x, z) = open.Dequeue();
                Go(x + 1, z);
                Go(x - 1, z);
                Go(x, z + 1);
                Go(x, z - 1);
            }

            var bad = new List<string>();
            void Reach(Vector2 to, float within, string what)
            {
                if (ValeriaLayout.Structures.Any(s => s.Inside(new Vector3(to.x, 0f, to.y), 0.2f)))
                    return;
                for (int x = Index(to.x - within); x <= Index(to.x + within); x++)
                    for (int z = Index(to.y - within); z <= Index(to.y + within); z++)
                        if (seen[x, z] && Vector2.Distance(At(x, z), to) <= within)
                            return;
                bad.Add($"{what} at {to}");
            }
            foreach (Vector2 start in ValeriaLayout.PlayerStarts)
                Reach(start, 0.5f, "start");
            foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                Reach(Flat(e.Position), 0.5f, e.Id);
            foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
                foreach (Vector3 post in s.Waypoints.Append(s.Position))
                    Reach(Flat(post), 1f, "squad " + s.Id);
            foreach (Vector2 spot in ValeriaLayout.ReinforcementSpots)
                Reach(spot, 1.5f, "reinforcements");
            foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers.Where(c => c.Level == 0))
                Reach(Flat(c.Position), 1.4f, "crate");
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures.Where(s => s.Enterable))
                foreach (Vector3 door in s.Doors)
                    Reach(Flat(door) + (Flat(door) - Flat(s.Center)).normalized * 1.2f, 1.2f, "door of " + s.Id);
            // the ground of a raider camp and of a quarrel (RaiderCamps.Free)
            foreach (CampPlan.Site site in CampPlan.Sites("valeria"))
                for (int i = 0; i < 17; i++)
                {
                    float around = i == 0 ? 0f : (CampKits.Of(site.Size).Ground - 0.6f) * (i > 8 ? 1f : 0.5f);
                    Vector2 p = Flat(site.At) + new Vector2(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f)) * around;
                    if (!seen[Index(p.x), Index(p.y)])
                        bad.Add($"camp {site.Id} at {p}");
                }
            Assert.IsEmpty(bad, "nobody gets there: " + string.Join(", ", bad));
        }

        // Whoever walks through the valley always has something of people near him: a house, a wreck, a camp, a place.
        [Test]
        public void ThereIsNoMoreEmptyLand()
        {
            var things = ValeriaDressing.Generate().Where(s => !Green.Contains(s.Piece) && !FenceRun.IsLine(s.Piece)).Select(s => Flat(s.Position))
                .Concat(ValeriaLayout.Props.Where(p => p.Variant == null).Select(p => Flat(p.Position))).Concat(ValeriaLayout.Containers.Where(c => c.Variant == null).Select(c => Flat(c.Position))).ToArray();
            int all = 0, empty = 0;
            for (float x = -53f; x <= 53f; x++)
                for (float z = -53f; z <= 53f; z++)
                {
                    var p = new Vector3(x, 0f, z);
                    if (ValeriaLayout.IsSolid(p) || ValeriaLayout.Structures.Any(s => s.Inside(p, 0f)))
                        continue;
                    all++;
                    float near = Mathf.Min(things.Min(t => Vector2.Distance(t, new Vector2(x, z))), ValeriaLayout.Structures.Min(s => Vector2.Distance(Flat(s.Center), new Vector2(x, z)) - 3f));
                    Assert.That(near, Is.LessThan(12f), $"nothing around {x},{z}");
                    if (near > 8f)
                        empty++;
                }
            // it was a tenth of the map
            Assert.That(empty / (float)all, Is.LessThan(0.02f));
        }
    }
}
