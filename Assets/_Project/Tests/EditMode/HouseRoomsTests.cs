using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The floor plans of the buildings (HousePlans, HouseRooms): the player gets through every front door into every room and
    // to every container, so do the enemies; and what may be locked shuts nothing else off.
    public class HouseRoomsTests
    {
        // PlayerController.BodyRadius and its skin; the NavMesh agent (0.5) with what the bake loses on its 17 cm voxels, worst
        // in a turned house. Measured on the baked maps: with 0.66 this finds the containers Audit Container Reach found,
        // and a strip of 1.4 m before one was gone as well (Roomy).
        const float Player = 0.395f, Agent = 0.65f, Roomy = 0.72f;

        static IEnumerable<(string Model, Vector3 Position, float Yaw, string Variant)> Containers(string map)
        {
            switch (map)
            {
                case "valeria": return ValeriaLayout.Containers.Select(c => (c.Model, c.Position, c.Yaw, c.Variant));
                case "suburbs": return SuburbsLayout.Containers.Select(c => (c.Model, c.Position, c.Yaw, c.Variant));
                case HarvestLayout.MapId: return HarvestLayout.Containers.Select(c => (c.Model, c.Position, c.Yaw, c.Variant));
                default: return DepotLayout.Containers.Select(c => (c.Model, c.Position, c.Yaw, c.Variant));
            }
        }

        static IEnumerable<(string Id, Vector3 At)> Posts(string map)
        {
            switch (map)
            {
                case "valeria": return ValeriaLayout.Squads.SelectMany(s => s.Waypoints.Prepend(s.Position).Select(p => (s.Id, p)));
                case "suburbs": return SuburbsLayout.Squads.SelectMany(s => s.Waypoints.Prepend(s.Position).Select(p => (s.Id, p)));
                case HarvestLayout.MapId: return HarvestLayout.Squads.SelectMany(s => s.Waypoints.Prepend(s.Position).Select(p => (s.Id, p)));
                default: return DepotLayout.Squads.SelectMany(s => s.Waypoints.Prepend(s.Position).Select(p => (s.Id, p)));
            }
        }

        // read by hand, JsonUtility needs the engine
        static List<(string Id, string Map, float X, float Z, float R)> Places()
        {
            var list = new List<(string, string, float, float, float)>();
            string json = System.IO.File.ReadAllText("Assets/_Project/Resources/Quests/quests.places.json");
            foreach (Match m in Regex.Matches(json, "\\{ *\"id\": *\"(\\w+)\", *\"map\": *\"(\\w+)\"[^}]*?\"x\": *([-\\d.]+), *\"z\": *([-\\d.]+)([^}]*)\\}"))
            {
                float N(string t) => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture);
                Match r = Regex.Match(m.Groups[5].Value, "\"r\": *([\\d.]+)");
                list.Add((m.Groups[1].Value, m.Groups[2].Value, N(m.Groups[3].Value), N(m.Groups[4].Value), r.Success ? N(r.Groups[1].Value) : 4f));
            }

            Assert.Greater(list.Count, 50, "quests.places.json could not be read");
            return list;
        }

        static bool Within(HouseRooms.Placed b, Vector3 p)
        {
            Vector2 l = b.Local(p);
            return b.Plan.Rooms.Any(r => Rect.MinMaxRect(r.Area.xMin - 0.35f, r.Area.yMin - 0.35f, r.Area.xMax + 0.35f, r.Area.yMax + 0.35f).Contains(l));
        }

        // the storeys of a plan, from the ground up
        static IEnumerable<HousePlan> Floors(HousePlan plan) => plan.Upper == null ? new[] { plan } : new[] { plan, plan.Upper };

        // which of them this stands on
        static HousePlan FloorAt(HouseRooms.Placed b, Vector3 p) => b.Plan.Upper != null && p.y - b.Centre.y > 2f ? b.Plan.Upper : b.Plan;

        [Test]
        public void EveryRoomOfEveryPlan_CanBeWalkedTo_ByThePlayerAndByTheEnemies()
        {
            foreach (string model in HousePlans.Models)
            {
                HousePlan whole = HousePlans.Of(model);
                Assert.IsNotEmpty(HouseWalk.FrontDoors(whole), model + " has no door to the outside");
                foreach (HousePlan plan in Floors(whole))
                foreach (float radius in new[] { Player, Agent })
                {
                    var walk = new HouseWalk(plan, radius, radius == Player ? HouseWalk.Leaves(plan) : null);
                    foreach (HousePlan.Room r in plan.Rooms)
                        Assert.Greater(walk.FloorIn(r), 0.25f, $"{model}: nobody with radius {radius} gets into the {r.Kind} at {r.Area.center}");
                }
            }
        }

        [Test]
        public void Doors_AreWideEnough()
        {
            foreach (string model in HousePlans.Models)
                foreach (HousePlan.Room r in Floors(HousePlans.Of(model)).SelectMany(f => f.Rooms))
                    Assert.GreaterOrEqual(r.DoorWidth, 1.1f, $"{model} {r.Kind}");
        }

        [Test]
        public void Homes_HaveTheRoomsOfAHome()
        {
            foreach (string model in HousePlans.Models.Where(m => (m.StartsWith("House_") && !m.StartsWith("House_Shop")) || m.StartsWith("Villa")))
            {
                List<HousePlan.Room> rooms = Floors(HousePlans.Of(model)).SelectMany(f => f.Rooms).ToList();
                foreach (RoomKind kind in new[] { RoomKind.Living, RoomKind.Bedroom, RoomKind.Bathroom })
                    Assert.IsTrue(rooms.Any(r => r.Kind == kind), $"{model} has no {kind}");
                // the terrace is three small flats with the stove in the living room
                if (!model.StartsWith("House_Terrace"))
                    Assert.IsTrue(rooms.Any(r => r.Kind == RoomKind.Kitchen), model + " has no kitchen");
            }
        }

        // The flight of a house with an upper floor: whoever is in the house gets to its foot, it is no steeper than the player
        // (45 degrees) and the NavMesh take, wide enough for the enemies, and rises by a whole storey under an open ceiling.
        [Test]
        public void Stairs_AreClimbed_ByThePlayerAndByTheEnemies()
        {
            string[] two = HousePlans.Models.Where(m => HousePlans.Of(m).Upper != null).ToArray();
            Assert.AreEqual(4, two.Length, "House_TwoStorey in four colours");
            foreach (string model in two)
            {
                HousePlan plan = HousePlans.Of(model);
                HousePlan.Flight stair = plan.Stair;
                Assert.Less(Mathf.Atan2(World.Storeys.Height, stair.Foot - stair.Head) * Mathf.Rad2Deg, 40f, model + ": too steep");
                Assert.GreaterOrEqual(stair.Width, 1.6f, model + ": too narrow for the NavMesh");
                foreach (float radius in new[] { Player, Agent })
                    Assert.IsTrue(new HouseWalk(plan, radius, radius == Player ? HouseWalk.Leaves(plan) : null).Reaches(new Vector2(stair.X, stair.Foot + radius), 0.25f), $"{model}: radius {radius} does not get to the foot of the stair");

                HousePlan.Room landing = plan.Upper.Rooms[0];
                Assert.AreEqual(stair.X, landing.DoorX, 0.01f, model);
                Assert.AreEqual(stair.Head, landing.DoorZ, 0.01f, model);
                // the opening in the floor is shut off on its long side, and long enough to walk up under it upright
                HousePlan.Solid hole = plan.Upper.Solids.First(s => Mathf.Abs(s.X - s.SizeX * 0.5f - (stair.X - stair.Width * 0.5f - 0.12f)) < 0.05f && s.Z - s.SizeZ * 0.5f < stair.Head + 0.05f);
                float rises = (stair.Foot - (hole.Z + hole.SizeZ * 0.5f)) / (stair.Foot - stair.Head) * World.Storeys.Height;
                Assert.GreaterOrEqual(World.Storeys.Height - 0.3f - rises, 2.3f, model + ": he hits his head on the floor above");
            }
        }

        [Test]
        public void UpperFloors_AreOnlyOnMapsThatCanShowThem_AndHoldAContainer()
        {
            foreach (string map in HouseRooms.Maps)
                foreach (HouseRooms.Placed b in HouseRooms.Buildings(map).Where(b => b.Plan.Upper != null))
                {
                    // the other builders make a building of one storey out of every model, and StoreyBuilding only knows N, E, S, W
                    Assert.AreEqual("valeria", map, b.Building);
                    Assert.AreEqual(0f, Mathf.Repeat(b.Yaw, 90f), 0.01f, b.Building + " stands askew");
                    Assert.IsTrue(Containers(map).Any(c => c.Variant == null && Within(b, c.Position) && FloorAt(b, c.Position).IsUpper), b.Building + ": no reason to go up");
                    List<HouseRoom> rooms = HouseRooms.In(map, b.Building);
                    CollectionAssert.AreEqual(Enumerable.Range(0, rooms.Count), rooms.Select(r => r.Index));
                    foreach (HouseRoom r in rooms.Where(r => r.Index >= b.Plan.Rooms.Length))
                    {
                        Assert.AreEqual(World.Storeys.Height, r.Floor, 0.01f, r.Id);
                        Assert.AreSame(r, HouseRooms.At(map, r.Centre + Vector3.up * 1.1f), r.Id);
                    }
                }
            Assert.AreEqual(3, HouseRooms.Buildings("valeria").Count(b => b.Plan.Upper != null));
        }

        [Test]
        public void Containers_StandFree_AndAreReached()
        {
            foreach (string map in HouseRooms.Maps)
            {
                foreach (HouseRooms.Placed b in HouseRooms.Buildings(map))
                foreach (HousePlan plan in Floors(b.Plan))
                {
                    var inside = Containers(map).Where(c => Within(b, c.Position) && FloorAt(b, c.Position) == plan).ToList();
                    List<HousePlan.Solid> solids = inside.Select(c => Box(b, c.Model, c.Position, c.Yaw)).ToList();
                    var walk = new HouseWalk(plan, Player, solids.Concat(HouseWalk.Leaves(plan)));
                    for (int i = 0; i < inside.Count; i++)
                    {
                        Vector2 at = b.Local(inside[i].Position), front = at + HouseWalk.In(inside[i].Yaw - b.Yaw) * 0.95f;
                        string who = $"{map} {b.Building} ({b.Model}): the {inside[i].Model} at {inside[i].Position}";
                        foreach (HousePlan.Solid s in plan.Solids)
                            Assert.IsFalse(Mathf.Abs(at.x - s.X) < (s.SizeX + solids[i].SizeX) * 0.5f - 0.05f && Mathf.Abs(at.y - s.Z) < (s.SizeZ + solids[i].SizeZ) * 0.5f - 0.05f, $"{who} stands in a wall or in furniture at ({s.X}, {s.Z})");
                        Assert.IsTrue(walk.Reaches(front, 0.35f), who + " cannot be reached from its front");
                    }

                    // with the containers in it every room is still open
                    foreach (HousePlan.Room r in plan.Rooms)
                        Assert.Greater(walk.FloorIn(r), 0.25f, $"{map} {b.Building}: the containers shut off the {r.Kind}");
                }
            }
        }

        // What the game asks before it opens a container (ReachLine.HasOpenSide): next to one of its sides the NavMesh is near
        // enough to stand on, and no wall, wardrobe or shelf stands on the line at chest height.
        [Test]
        public void Containers_HaveAnOpenSide()
        {
            const float StandOff = 0.55f, Within45 = 0.45f, OverCover = 1.4f;
            var closed = new List<string>();
            foreach (string map in HouseRooms.Maps)
                foreach (HouseRooms.Placed b in HouseRooms.Buildings(map))
                foreach (HousePlan plan in Floors(b.Plan))
                {
                    var inside = Containers(map).Where(c => Within(b, c.Position) && FloorAt(b, c.Position) == plan).ToList();
                    List<HousePlan.Solid> solids = inside.Select(c => Box(b, c.Model, c.Position, c.Yaw)).ToList();
                    var walk = new HouseWalk(plan, Agent, solids);
                    for (int i = 0; i < inside.Count; i++)
                    {
                        HousePlan.Solid own = solids[i];
                        bool open = false;
                        for (int k = 0; k < 12 && !open; k++)
                        {
                            float a = k * Mathf.PI / 6f;
                            var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            var middle = new Vector2(own.X, own.Z);
                            Vector2 edge = Closest(own, middle + way * 6f);
                            if (walk.Nearest(edge + way * StandOff, Within45, Roomy, out Vector2 stand))
                            {
                                Vector2 near = Vector2.Lerp(Closest(own, stand), middle, 0.35f);
                                open = !plan.Solids.Any(s => s.Height >= OverCover && Crosses(s, stand, near));
                            }
                        }

                        if (!open)
                            closed.Add($"{map} {b.Building} ({b.Model}): the {inside[i].Model} at {inside[i].Position}, in the model at ({own.X:0.00}, {own.Z:0.00})");
                    }
                }
            Assert.IsEmpty(closed, string.Join("\n", closed));
        }

        static HousePlan.Solid Box(HouseRooms.Placed b, string model, Vector3 position, float yaw)
        {
            Vector2 at = b.Local(position), size = DepotCheck.SizeOf(model);
            bool turned = Mathf.Abs(HouseWalk.In(yaw - b.Yaw).x) > 0.5f;
            return new HousePlan.Solid(at.x, at.y, turned ? size.y : size.x, turned ? size.x : size.y, 0.8f);
        }

        static Vector2 Closest(HousePlan.Solid s, Vector2 p) =>
            new Vector2(Mathf.Clamp(p.x, s.X - s.SizeX * 0.5f, s.X + s.SizeX * 0.5f), Mathf.Clamp(p.y, s.Z - s.SizeZ * 0.5f, s.Z + s.SizeZ * 0.5f));

        static bool Crosses(HousePlan.Solid s, Vector2 from, Vector2 to)
        {
            for (float t = 0f; t <= 1f; t += 0.02f)
            {
                Vector2 p = Vector2.Lerp(from, to, t);
                if (Mathf.Abs(p.x - s.X) < s.SizeX * 0.5f && Mathf.Abs(p.y - s.Z) < s.SizeZ * 0.5f)
                    return true;
            }
            return false;
        }

        [Test]
        public void EnemyPosts_AreNotInsideWallsOrFurniture()
        {
            foreach (string map in HouseRooms.Maps)
                foreach (HouseRooms.Placed b in HouseRooms.Buildings(map))
                {
                    var walk = new HouseWalk(b.Plan, Agent);
                    foreach ((string id, Vector3 at) in Posts(map))
                        if (Within(b, at))
                            Assert.IsTrue(walk.Reaches(b.Local(at), 0.6f), $"{map}: squad {id} stands in the furniture of {b.Building}");
                }
        }

        [Test]
        public void LockableRooms_ShutNothingElseOff_AndHoldNoQuestPlace()
        {
            List<(string Id, string Map, float X, float Z, float R)> places = Places();
            foreach (string map in HouseRooms.Maps)
            {
                List<HouseRoom> lockable = HouseRooms.Of(map).Where(r => r.Lockable).ToList();
                Assert.GreaterOrEqual(lockable.Count, 3, map + " has hardly a room to lock");
                foreach (HouseRoom r in lockable)
                {
                    foreach (var p in places.Where(p => p.Map == map))
                        Assert.IsFalse(r.Contains(new Vector3(p.X, 0f, p.Z)), $"{map}: quest place {p.Id} lies in the lockable room {r.Id} ({r.Kind})");
                    foreach (var c in Containers(map).Where(c => c.Variant == null))
                        Assert.IsFalse(r.Contains(c.Position) && Mathf.Abs(c.Position.y - r.Floor) < 2f, $"{map}: the {c.Model} at {c.Position} would be locked up in {r.Id}");
                    Assert.IsTrue(r.Spot.HasValue, $"{map}: no place for loot in {r.Id}");
                }
            }

            foreach (string model in HousePlans.Models)
            {
                HousePlan plan = HousePlans.Of(model);
                foreach (HousePlan.Room locked in plan.Rooms.Where(r => r.Lockable))
                {
                    bool turned = Mathf.Abs(HouseWalk.In(locked.DoorYaw).x) > 0.5f;
                    var door = new HousePlan.Solid(locked.DoorX, locked.DoorZ, turned ? 0.2f : locked.DoorWidth, turned ? locked.DoorWidth : 0.2f, 2f);
                    var walk = new HouseWalk(plan, Player, new[] { door });
                    foreach (HousePlan.Room r in plan.Rooms.Where(r => r != locked && !HouseWalk.FrontDoors(plan).Contains(locked)))
                        Assert.Greater(walk.FloorIn(r), 0.25f, $"{model}: with the {locked.Kind} locked one cannot get into the {r.Kind}");
                    if (!HouseWalk.FrontDoors(plan).Contains(locked))
                        Assert.Less(walk.FloorIn(locked), 0.01f, $"{model}: the {locked.Kind} has a second way in");
                }
            }
        }

        [Test]
        public void QuestPlacesInHouses_CanBeReached()
        {
            List<(string Id, string Map, float X, float Z, float R)> places = Places();
            foreach (string map in HouseRooms.Maps)
                foreach (HouseRooms.Placed b in HouseRooms.Buildings(map))
                {
                    var walk = new HouseWalk(b.Plan, Player);
                    foreach (var p in places.Where(p => p.Map == map))
                    {
                        var at = new Vector3(p.X, 0f, p.Z);
                        // roof places are reached from outside
                        if (Within(b, at) && !p.Id.EndsWith("roof"))
                            Assert.IsTrue(walk.Reaches(b.Local(at), Mathf.Min(p.R, 1.5f)), $"{map}: {p.Id} in {b.Building} cannot be reached");
                    }
                }
        }
    }
}
