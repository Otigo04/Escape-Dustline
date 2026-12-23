using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;
using Layout = Dustline.Raid.HarborLayout;
using Scene = Dustline.Raid.HarborDressing.Scene;

namespace Dustline.Tests
{
    // Who waits at Rust Harbor, what lies there and what stands there: as numbers, without a scene. Does anything stand in
    // something else or on a way, is every gap wide enough or shut, is the harbor empty anywhere.
    public class HarborContentTests
    {
        // a gap is either shut (up to Shut) or wide enough to walk (from Walk)
        const float Shut = 0.35f, Walk = 1.1f;

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        static int Size(Layout.Squad s) => s.Members.Sum(m => m.Count);

        static IEnumerable<Layout.Squad> Guards => Layout.Squads.Where(s => !s.Boss);

        static void None(IEnumerable<string> problems)
        {
            string[] all = problems.Distinct().ToArray();
            Assert.IsEmpty(all, string.Join("\n", all.Take(40)));
        }

        // ----- people -----

        [Test]
        public void TwentySixWithTheBoss()
        {
            Assert.AreEqual(26, Layout.Squads.Sum(Size));
            Assert.AreEqual(Layout.Squads.Length, Layout.Squads.Select(s => s.Id).Distinct().Count());
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(HarborPlan.BossHome, boss.Position);
            Assert.AreEqual(EnemyRoster.Dschungelmungel, boss.Members.Single().Prefab);
            None(Layout.Squads.Where(s => Layout.ZoneAt(s.Position) != s.Zone).Select(s => $"{s.Id} says {s.Zone}, stands in {Layout.ZoneAt(s.Position)}"));
            RaidMap map = RaidMaps.Get(HarborPlan.MapId);
            Assert.AreEqual(26, map.EnemiesMax);
            Assert.GreaterOrEqual(SquadTiers.HarborElites - (26 - map.EnemiesMin), 4, "veterans that stay in every raid");
        }

        [Test]
        public void NobodyWaitsAtAStart()
        {
            foreach (Layout.Squad s in Layout.Squads)
                foreach (Vector3 p in s.Waypoints.Append(s.Position))
                    foreach (Vector2 start in Layout.PlayerStarts)
                        Assert.GreaterOrEqual((Flat(p) - start).magnitude, Layout.StartClear, $"{s.Id} and the start {start}");
        }

        [Test]
        public void TheQuietCornersAreQuiet()
        {
            foreach (Layout.Squad s in Guards)
                foreach (Vector3 p in s.Waypoints.Append(s.Position))
                {
                    Assert.IsFalse(HarborPlan.StiltVillage.Contains(Flat(p)) && p.z > 70f, s.Id);
                    Assert.IsFalse(HarborPlan.CuttersBeach.Contains(Flat(p)) && p.x < -84f, s.Id);
                    Assert.IsFalse(HarborPlan.AnchorStreet.Contains(Flat(p)) && p.z > 62f, s.Id);
                    Assert.IsFalse(HarborPlan.InArena(p), s.Id);
                    if (p.y < 1f)
                        Assert.IsFalse(Layout.InWater(Flat(p)), s.Id);
                }
            Assert.AreEqual(Layout.Snipers.Length, Layout.Squads.Count(s => s.Members.Any(m => m.Prefab == EnemyRoster.Marksman)));
            foreach (HarborZone zone in new[] { HarborZone.Barge, HarborZone.Aquarium })
                Assert.IsTrue(Layout.Squads.Any(s => s.Zone == zone && s.Members.Any(m => m.Prefab == EnemyRoster.Tank)), "armour at " + zone);
        }

        // ----- loot -----

        [Test]
        public void LootForAHardMap()
        {
            Layout.ContainerSpot[] all = Layout.Containers;
            Assert.That(all.Length, Is.InRange(140, 190));
            Assert.That(all.Count(c => c.Model == "WeaponCase"), Is.InRange(14, 28));
            Assert.That(all.Count(c => c.Model == "ArmoredCrate"), Is.InRange(6, 16));
            foreach (HarborZone zone in System.Enum.GetValues(typeof(HarborZone)))
                if (zone != HarborZone.Basin && zone != HarborZone.BossGrove)
                    Assert.GreaterOrEqual(all.Count(c => c.Zone == zone), 4, zone.ToString());
            Assert.AreEqual(0, all.Count(c => c.Zone == HarborZone.Basin || c.Zone == HarborZone.BossGrove));
            // something to search around every start before the first fight
            foreach (Vector2 start in Layout.PlayerStarts)
                Assert.GreaterOrEqual(all.Count(c => (new Vector2(c.X, c.Z) - start).magnitude < Layout.StartClear), 4, start.ToString());
        }

        // The quests of the harbor hide things in crates at these places.
        [Test]
        public void CratesForTheQuests()
        {
            Layout.ContainerSpot[] all = Layout.Containers.Where(c => c.Variant == null).ToArray();
            int Near(string id, float radius)
            {
                Layout.QuestSpot spot = Layout.QuestPlaces.Single(q => q.Id == id);
                return all.Count(c => c.Level == spot.Floor && (new Vector2(c.X, c.Z) - spot.Flat).magnitude <= radius);
            }
            foreach (string id in new[] { "b_market", "b_karaoke", "b_bridge" })
                Assert.GreaterOrEqual(Near(id, 9f), 1, id);
            Assert.GreaterOrEqual(Near("b_fruit", 18f), 8, "in and around the fruit hall");
            Assert.GreaterOrEqual(all.Count(c => c.Zone == HarborZone.StiltVillage), 3);
            Assert.GreaterOrEqual(all.Count(c => HarborPlan.FishFactory.Contains(new Vector2(c.X, c.Z))), 4);
            Assert.GreaterOrEqual(all.Count(c => c.Zone == HarborZone.Boxtown), 4);
            Assert.GreaterOrEqual(all.Count(c => c.Zone == HarborZone.Barge), 3);
        }

        // what lies behind the great pane comes out with the water (GreatTank)
        [Test]
        public void TheGreatTankIsEmpty()
        {
            None(Layout.Containers.Where(c => c.Level == 0 && Crate(c).Corners().Any(HarborPlan.GreatTank.Contains)).Select(c => $"{c.Model} at {c.X},{c.Z} lies in the tank"));
            Assert.AreEqual(1, Layout.Props.Count(p => p.Piece == "Wild_Penguin"), "there is one penguin");
        }

        // ----- scenes -----

        [Test]
        public void EverySceneTellsSomethingElse()
        {
            Scene[] all = HarborDressing.Scenes;
            Assert.GreaterOrEqual(all.Length, 120);
            Assert.AreEqual(all.Length, all.Select(s => s.Id).Distinct().Count());
            Assert.AreEqual(all.Length, all.Select(s => s.Tale).Distinct().Count());
            foreach (Scene s in all)
            {
                Assert.Greater(s.Tale.Length, 20, s.Id);
                Assert.Greater(s.Props.Count + s.Smalls.Count, 0, s.Id);
                foreach (CheckpointDressing.Small small in s.Smalls)
                {
                    Assert.IsTrue(HarborDressing.Palette.ContainsKey(small.Color), $"{s.Id}: {small.Color}");
                    Assert.IsTrue(HarborPlan.InMap(small.Center.x, small.Center.z), s.Id);
                }
            }
            None(Layout.Props.Where(p => !HarborKit.Has(p.Piece)).Select(p => p.Piece + " is not in the kit"));
        }

        [Test]
        public void SmallThingsAreCheap()
        {
            var perChunk = new Dictionary<(int, int), int>();
            foreach (CheckpointDressing.Small s in HarborDressing.Scenes.SelectMany(s => s.Smalls))
            {
                var corners = new List<Vector3>();
                var list = new List<int>();
                CheckpointDressing.Shape(s, corners, list);
                var chunk = (Mathf.FloorToInt(s.Center.x / 32f), Mathf.FloorToInt(s.Center.z / 32f));
                perChunk.TryGetValue(chunk, out int before);
                perChunk[chunk] = before + list.Count / 3;
            }
            Assert.Less(perChunk.Values.Sum(), 60000);
            Assert.Less(perChunk.Values.Max(), 6000);
        }

        // ----- where things stand -----

        static Box Crate(Layout.ContainerSpot c)
        {
            Vector2 size = ForestDressing.Crate(c.Model);
            return new Box($"{c.Model} at {c.X},{c.Z}", new Vector2(c.X, c.Z), size.x, size.y, c.Yaw, 0.8f);
        }

        static IEnumerable<Box> Of(string name, string piece, float x, float z, float yaw, float feet = 0f)
        {
            foreach (Rect r in HarborKit.Footprint(piece, feet))
                yield return new Box(name, new Vector2(x, z) + Layout.Turn(r.center, yaw), r.width, r.height, yaw, HarborKit.Info(piece).Size.y);
        }

        static IEnumerable<Box> Of(Layout.Prop p) => Of($"{p.Piece} at {p.X},{p.Z}", p.Piece, p.X, p.Z, p.Yaw);

        // what belongs to the content: solid things, and of the small ones what stands on the floor
        static IEnumerable<(string group, Box box, bool soft)> Content(int level)
        {
            foreach (Layout.Prop p in Layout.Props.Where(p => p.Level == level && p.Lift >= 0f))
                foreach (Box b in Of(p))
                    yield return (b.Name, b, false);
            foreach (Layout.ContainerSpot c in Layout.Containers.Where(c => c.Level == level))
                yield return ("crate " + Crate(c).Name, Crate(c), false);
            foreach (Scene s in HarborDressing.Scenes.Where(s => s.Level == level))
            {
                foreach (var (area, yaw, height) in s.Blocks)
                    yield return (s.Id, new Box("block of " + s.Id, area.center, area.width, area.height, yaw, height), false);
                foreach (CheckpointDressing.Small small in s.Smalls)
                {
                    float low = small.Center.y - small.Size.y * 0.5f - level * Storeys.Height;
                    if (low < 0.3f && small.Size.y >= 0.05f && small.Pitch == 0f && small.Size.x > 0.05f)
                        yield return (s.Id, new Box($"a {small.Color} thing of {s.Id}", Flat(small.Center), small.Size.x, small.Size.z, small.Yaw, small.Size.y), true);
                }
            }
        }

        // What the map puts there: the measured models, of houses nobody measured yet at least the ground.
        static IEnumerable<Box> Fixed(int level)
        {
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (level == 0 || Layout.IsStoreyed(m) && HarborMeasures.Models.ContainsKey(m.Model))
                    if (HarborMeasures.Models.ContainsKey(m.Model) || !m.Open)
                        foreach (Box b in Of(m.Id, m.Model, m.Center.x, m.Center.z, m.Yaw, level * Storeys.Height + (level > 0 ? 0.05f : 0f)))
                            yield return b;
            if (level > 0)
                yield break;
            foreach (Layout.Prop p in Layout.Barricades.Concat(Layout.Gangways).Concat(Layout.BoxStairs))
                foreach (Box b in Of(p))
                    yield return b;
            foreach (Layout.FenceLine f in Layout.Fences)
                yield return new Box("a fence", (f.From + f.To) * 0.5f, f.Length, Layout.FenceThick, f.Yaw, 2f);
        }

        static bool Far(Box a, Box b) => (a.Center - b.Center).magnitude > a.Reach + b.Reach + Walk;

        // a crate or the scene of a room, in a house, a ship or a wreck
        static bool Indoors((string group, Box box, bool soft) thing, int level) =>
            thing.group.StartsWith("in_") || thing.group.StartsWith("crate ") && (level > 0 || Layout.Landmarks.Any(m => m.Open && m.Id != "grove" && m.Holds(thing.box.Center)));

        // small things may lie on a piece of their own scene
        static bool Belongs((string group, Box box, bool soft) small, (string group, Box box, bool soft) piece)
        {
            Scene scene = System.Array.Find(HarborDressing.Scenes, s => s.Id == small.group);
            return scene != null && scene.Props.Any(p => $"{p.Piece} at {p.X},{p.Z}" == piece.group);
        }

        [Test]
        public void NothingStandsInAnythingAndNoSlits()
        {
            var problems = new List<string>();
            for (int level = 0; level < 3; level++)
            {
                (string group, Box box, bool soft)[] own = Content(level).ToArray();
                Box[] others = Fixed(level).ToArray();
                void Look(Box a, Box b, bool soft)
                {
                    if (Far(a, b))
                        return;
                    if (Box.Overlap(a, b) > 0.06f)
                        problems.Add($"level {level}: {a.Name} stands in {b.Name}");
                    float gap = Box.Gap(a, b);
                    if (!soft && gap > Shut + 0.02f && gap < Walk - 0.02f)
                        problems.Add($"level {level}: {gap:0.00} m between {a.Name} and {b.Name}");
                }
                for (int i = 0; i < own.Length; i++)
                {
                    // Furnished rooms are full of nooks. A crate in one stands against something, then the gap beside it is no way;
                    // whether one gets to the crate HarborCheck looks after.
                    bool room = Indoors(own[i], level);
                    float back = float.MaxValue;
                    foreach (Box b in others)
                    {
                        Look(own[i].box, b, own[i].soft || room);
                        if (room && !Far(own[i].box, b))
                            back = Mathf.Min(back, Box.Gap(own[i].box, b));
                    }
                    if (room && !own[i].soft && back > Shut + 0.02f && back < Walk - 0.02f)
                        problems.Add($"level {level}: {own[i].box.Name} stands loose, {back:0.00} m from the next thing");
                    for (int k = i + 1; k < own.Length; k++)
                        if (own[i].group != own[k].group && !(own[i].soft && own[k].soft) && !Far(own[i].box, own[k].box) && !Belongs(own[i], own[k]) && !Belongs(own[k], own[i]))
                            Look(own[i].box, own[k].box, own[i].soft || own[k].soft);
                }
            }
            None(problems);
        }

        [Test]
        public void WaysStayFree()
        {
            var own = Content(0).Where(b => !b.soft).ToArray();
            var problems = new List<string>();
            void Free(string what, Vector2 at, float radius) =>
                problems.AddRange(own.Where(b => b.box.Distance(at) < radius).Select(b => $"{b.box.Name} is in the way of {what} at {at}"));
            void Line(string what, Vector2 from, Vector2 to, float radius)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude / 0.5f));
                for (int i = 0; i <= steps; i++)
                    Free(what, Vector2.Lerp(from, to, i / (float)steps), radius);
            }
            foreach (Vector2 start in Layout.PlayerStarts)
                Free("a start", start, 1.6f);
            foreach (var exit in Layout.Exits)
                Free("an exit", Flat(exit.Position), 2f);
            foreach (HarborPlan.Landing landing in HarborPlan.Landings)
                Line("the landing " + landing.Id, Flat(landing.Land), Flat(landing.Water), 1.5f);
            foreach (Vector3 net in HarborPlan.FishNets)
                Free("a fish net", Flat(net), 1.8f);
            // room for the gunner, and nothing in front of the barrel
            foreach (var (at, yaw) in HarborPlan.WaterCannons.Where(g => g.at.y < 1f))
                Line("the water cannon", Flat(at), Flat(at) + Heading(yaw) * 10f, 1.5f);
            foreach (var (at, yaw) in HarborPlan.Harpoons.Where(g => g.at.y < 1f))
            {
                Free("the harpoon", Flat(at), 1.5f);
                Line("the harpoon", Flat(at), Flat(at) + Heading(yaw) * 12f, 1.2f);
            }
            foreach (Layout.Prop b in Layout.Backdrop.Where(p => p.Piece == "Wild_Brook_8"))
                Line("the brook", new Vector2(b.X - 3.5f, b.Z), new Vector2(b.X + 3.5f, b.Z), 2f);
            foreach (Layout.Squad s in Guards.Where(s => s.Level == 0))
                foreach (Vector3 p in s.Waypoints.Append(s.Position))
                    Free(s.Id, Flat(p), 0.5f);
            foreach (float x in HarborPlan.FreighterDoors)
                Line("a door of the freighter", new Vector2(x, -37f), new Vector2(x, -32f), 1.4f);
            foreach (SuburbsLayout.Road way in Layout.Ways)
                for (int i = 1; i < way.Points.Length; i++)
                    Line(way.Id, way.Points[i - 1], way.Points[i], way.HalfWidth - 0.3f);
            for (int i = 1; i < Layout.QuayRing.Length; i++)
                Line("the way around the basin", Layout.QuayRing[i - 1], Layout.QuayRing[i], Layout.RingWidth * 0.5f - 0.1f);
            None(problems);
        }

        // nobody finds a crate among the leaves
        [Test]
        public void NoCrateInTheBushes()
        {
            Layout.Prop[] bushes = Layout.Props.Where(p => p.Piece.StartsWith("Wild_Undergrowth")).ToArray();
            Assert.IsNotEmpty(bushes);
            None(Layout.Containers.Where(c => c.Level == 0).SelectMany(c => bushes
                .Where(b => Crate(c).Distance(new Vector2(b.X, b.Z)) < 2f).Select(b => $"{c.Model} at {c.X},{c.Z} lies in {b.Piece}")));
        }

        static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        // not even the crown of a tree
        [Test]
        public void TheGroveIsLeftAlone()
        {
            Vector2 home = Flat(HarborPlan.BossHome);
            None(Layout.Props.Where(p => p.Level == 0 && (new Vector2(p.X, p.Z) - home).magnitude
                < HarborPlan.ArenaRadius + Mathf.Max(HarborKit.Info(p.Piece).Size.x, HarborKit.Info(p.Piece).Size.z) * 0.5f)
                .Select(p => $"{p.Piece} at {p.X},{p.Z} reaches into the grove"));
            None(Content(0).Where(b => b.box.Distance(home) < HarborPlan.ArenaRadius).Select(b => b.box.Name + " stands in the grove"));
        }

        [Test]
        public void NothingStandsInTheWater()
        {
            None(Content(0).Where(b => Layout.InWater(b.box.Center)).Select(b => b.box.Name + " stands in the water"));
            None(Layout.Props.Where(p => p.Lift < -0.5f && !Layout.InWater(new Vector2(p.X, p.Z))).Select(p => $"{p.Piece} at {p.X},{p.Z} floats on land"));
        }

        // Nowhere farther than about six meters from something solid, but on the roads, the quays, the pitch and the grove.
        [Test]
        public void TheHarborIsNowhereEmpty()
        {
            // a house counts from its walls, measured or not
            Box[] solids = Fixed(0).Concat(Content(0).Where(b => !b.soft).Select(b => b.box))
                .Concat(Layout.Landmarks.Where(m => m.Id != "grove").Select(m => new Box(m.Id, Flat(m.Center), m.Size.x, m.Size.y, m.Yaw, 4f))).ToArray();
            var problems = new List<string>();
            for (float x = -112f; x <= 112f; x += 2f)
                for (float z = -92f; z <= 92f; z += 2f)
                {
                    var at = new Vector2(x, z);
                    Layout.Surface surface = Layout.SurfaceAt(at);
                    if (surface == Layout.Surface.Water || surface == Layout.Surface.Ship || HarborPlan.InArena(Layout.At(x, z)) || Layout.Pitch.Contains(at) || Layout.OnWay(at, 1.5f))
                        continue;
                    // boats need room to land
                    if (Layout.Landmarks.Any(m => m.Holds(at)) || HarborPlan.Landings.Any(l => (Flat(l.Land) - at).magnitude < 4f))
                        continue;
                    if (!solids.Any(b => b.Distance(at) < 6.5f))
                        problems.Add($"nothing around {at}, {Layout.ZoneAt(Layout.At(x, z))}");
                }
            None(problems);
        }

        // ----- the air -----

        [Test]
        public void EveryQuarterHasItsLight()
        {
            var noon = new SkyState { SunColor = Color.white, SunIntensity = 1f, AmbientSky = Color.gray, AmbientEquator = Color.gray, AmbientGround = Color.gray };
            SkyState At(float x, float z) => HarborAmbience.Tint(noon, new Vector2(x, z));
            Assert.Greater(At(8f, 60f).AmbientEquator.r, At(8f, 60f).AmbientEquator.g + 0.08f, "pink in Anchor Street");
            Assert.Greater(At(65f, 67f).SunColor.b, At(65f, 67f).SunColor.r, "cold at the aquarium");
            Assert.Greater(At(50f, -50f).AmbientSky.g, At(50f, -50f).AmbientSky.b, "green in the jungle");
            Assert.Greater(At(-90f, -70f).SunColor.r, At(-90f, -70f).SunColor.b + 0.1f, "warm on the beach");
            for (float z = -90f; z <= 90f; z += 6f)
                for (float x = -112f; x < 112f; x += 2f)
                {
                    Color a = At(x, z).AmbientSky, b = At(x + 2f, z).AmbientSky;
                    Assert.Less(Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b), 0.12f, $"a jump in the light at {x},{z}");
                }
            SkyState night = noon;
            night.Darkness = 1f;
            Assert.AreEqual(night.AmbientSky.b, HarborAmbience.Tint(night, new Vector2(8f, 60f)).AmbientSky.b, 0.0001f);
        }

        [Test]
        public void AirWithinTheLimits()
        {
            Assert.LessOrEqual(HarborAmbience.MostParticles, HarborAmbience.MaxParticles);
            Assert.LessOrEqual(HarborAmbience.Lights, 4);
            Assert.IsTrue(HarborAmbience.Glow("Light_Neon", out _));
            Assert.IsFalse(HarborAmbience.Glow("Light_Windows", out _));
        }

        // a voice at a place, never a noise that covers steps; the new ones (harbor_) are silent until they are recorded
        [Test]
        public void VoicesAreQuiet()
        {
            foreach (CheckpointAmbience.Voice v in HarborAmbience.Voices)
            {
                if (!v.Sound.StartsWith("harbor_"))
                    Assert.IsNotEmpty(System.IO.Directory.GetFiles("Assets/_Project/Audio/Sfx", v.Sound + "_*.wav", System.IO.SearchOption.AllDirectories), v.Sound);
                Assert.LessOrEqual(v.Volume, 0.4f, v.Sound);
                Assert.GreaterOrEqual(v.From, 3f, v.Sound);
                Assert.Greater(v.To, v.From, v.Sound);
                Assert.IsFalse(HarborPlan.InArena(v.At), v.Sound);
            }
        }

        [Test]
        public void CrabsHaveRoom()
        {
            Assert.GreaterOrEqual(HarborDressing.Scenes.Count(s => s.Cloths.Count > 0), 4);
            Box[] solids = Fixed(0).Concat(Content(0).Where(b => !b.soft).Select(b => b.box)).ToArray();
            Vector3[] places = HarborDressing.CrabPlaces().ToArray();
            Assert.IsNotEmpty(places);
            None(places.SelectMany(c => solids.Where(b => b.Distance(Flat(c)) < HarborDressingLife.CrabRoom).Select(b => $"crabs at {c} sit in {b.Name}")));
            None(places.Where(c => Layout.InWater(Flat(c))).Select(c => $"crabs at {c} swim"));
        }
    }
}
