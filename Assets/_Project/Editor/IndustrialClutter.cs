using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEngine;
using Layout = Dustline.Raid.IndustrialLayout;

namespace Dustline.EditorTools
{
    // Fills what the layout leaves empty: small groups that belong together (a pallet with its crates, a workbench corner),
    // rows along the inner walls and stains on the hall floors. Always the same picture, the random numbers are fixed.
    // Every group keeps a way of Walk metres around it, more in small rooms, and IndustrialNavCheck looks at the result.
    public static class IndustrialClutter
    {
        const float Walk = 0.8f, WalkInRooms = 1.4f, SmallRoom = 600f;
        const int Tries = 6;

        static System.Random random;

        // The first piece of a group is its anchor, the others lean on it.
        static readonly Dictionary<string, string[][]> Themes = new Dictionary<string, string[][]>
        {
            ["store"] = new[]
            {
                new[] { "Pallet_Stack", "Crate_Stack", "Barrel_Group" }, new[] { "Crate_Stack", "Pallet_Stack" },
                new[] { "Cage_Trolley", "Cage_Trolley", "Pallet_Stack" }, new[] { "Barrel_Group", "Tool_Trolley" }, new[] { "Forklift", "Pallet_Stack" },
                new[] { "Crate_Stack", "Barrel_Group", "Cage_Trolley" },
            },
            ["works"] = new[]
            {
                new[] { "Parts_Bin", "Tool_Trolley", "Engine_Block" }, new[] { "Engine_Block", "Parts_Bin" }, new[] { "Pipe_Rack_S", "Tool_Trolley" },
                new[] { "Parts_Bin", "Parts_Bin", "Barrel_Group" }, new[] { "Crate_Stack", "Parts_Bin", "Tool_Trolley" },
                new[] { "Gas_Bottle_Cage", "Tool_Trolley" }, new[] { "Mold_Stack_S", "Parts_Bin" }, new[] { "Forklift", "Pallet_Stack", "Barrel_Group" },
            },
            ["foundry"] = new[]
            {
                new[] { "Mold_Stack_S", "Ingot_Stack", "Ingot_Stack" }, new[] { "Ladle_Small", "Ingot_Stack" }, new[] { "Ingot_Stack", "Barrel_Group" },
                new[] { "Slag_Lump", "Slag_Lump" }, new[] { "Mold_Stack_S", "Mold_Stack_S", "Tool_Trolley" }, new[] { "Gas_Bottle_Cage", "Ingot_Stack" },
            },
            ["power"] = new[]
            {
                new[] { "Insulator_Stack", "Tool_Trolley" }, new[] { "Pipe_Elbow", "Parts_Bin" }, new[] { "Valve_Station", "Barrel_Group" },
                new[] { "Cable_Drum_Big", "Insulator_Stack" }, new[] { "Pipe_Rack_S", "Pipe_Elbow" },
            },
            ["rooms"] = new[]
            {
                new[] { "Chair_Tipped", "Barrel_Group" }, new[] { "Crate_Stack", "Chair_Tipped" }, new[] { "Washing_Machines", "Cage_Trolley" },
                new[] { "Pallet_Stack", "Chair_Tipped" }, new[] { "Planter_Dead", "Chair_Tipped" }, new[] { "Tool_Trolley", "Chair_Tipped" },
            },
            ["scrap"] = new[]
            {
                new[] { "Scrap_Heap", "Tire_Pile" }, new[] { "Car_Cube", "Car_Cube" }, new[] { "Car_Rust", "Tire_Pile" }, new[] { "Tire_Pile", "Engine_Block" },
                new[] { "Washing_Machines", "Scrap_Heap" }, new[] { "Car_Cube", "Engine_Block", "Barrel_Group" },
            },
            ["rail"] = new[]
            {
                new[] { "Sleeper_Stack", "Rail_Wheels" }, new[] { "Pallet_Stack", "Barrel_Group" }, new[] { "Rail_Wheels", "Parts_Bin" },
                new[] { "Crate_Stack", "Cage_Trolley" }, new[] { "Sleeper_Stack", "Barrel_Group" },
            },
            ["yard"] = new[]
            {
                new[] { "Barrier_Jersey", "Barrel_Group" }, new[] { "Bin_Container", "Pallet_Stack" }, new[] { "Pallet_Stack", "Crate_Stack" },
                new[] { "Planter_Dead", "Bin_Container" }, new[] { "Vent_Cap", "Barrel_Group" }, new[] { "Car_Rust", "Tire_Pile" },
            },
        };

        static readonly Dictionary<string, string[]> WallRows = new Dictionary<string, string[]>
        {
            ["store"] = new[] { "Locker_Pair", "Pallet_Stack", "Crate_Stack", "Rack_Cold", "Cage_Trolley" },
            ["works"] = new[] { "Locker_Pair", "Parts_Bin", "Tool_Trolley", "Gas_Bottle_Cage", "Switch_Panel_Row", "Pipe_Rack_S" },
            ["foundry"] = new[] { "Ingot_Stack", "Locker_Pair", "Gas_Bottle_Cage", "Mold_Stack_S", "Hose_Rack" },
            ["power"] = new[] { "Relay_Cabinet", "Switch_Panel_Row", "Locker_Pair", "Insulator_Stack", "Hose_Rack" },
            ["rooms"] = new[] { "Locker_Pair", "Locker_Pair", "Bench_Long", "Washing_Machines", "Crate_Stack" },
        };

        static string InsideTheme(Layout.Building b)
        {
            switch (b.Id)
            {
                case "wh_a": case "cold_store": case "sand_house": return "store";
                case "foundry_hall": case "ore_bunker": return "foundry";
                case "turbine_hall": case "switchgear": case "pump_house": return "power";
                case "assembly": case "machine_hall": case "truck_shop": case "rolling_mill": case "engine_shed": case "press_shed": case "fire_station": return "works";
                case "cooling_tower_a": return null;
                default: return "rooms";
            }
        }

        static string OutsideTheme(IndustrialZone zone)
        {
            switch (zone)
            {
                case IndustrialZone.Scrapyard: return "scrap";
                case IndustrialZone.RailYard: return "rail";
                case IndustrialZone.Foundry: return "foundry";
                case IndustrialZone.Refinery: case IndustrialZone.PowerPlant: return "power";
                case IndustrialZone.Warehouses: return "store";
                default: return "yard";
            }
        }

        // Last of all, when everything else has its place.
        public static string Build()
        {
            random = new System.Random(4711);
            Reserve();
            Look();
            int rows = 0, inside = 0, yard = 0;
            foreach (Layout.Building b in Layout.Buildings)
            {
                string theme = InsideTheme(b);
                if (theme == null)
                    continue;
                rows += AlongWalls(b, 0, b.Footprint, WallRows[theme]);
                inside += Fill(b.Footprint, 0, 4.6f, 0.86f, 1.2f, p => theme);
                foreach (Layout.Plate plate in b.Plates)
                {
                    rows += AlongWalls(b, plate.Floor, plate.Area, WallRows[theme]);
                    inside += Fill(plate.Area, plate.Floor, 5f, 0.75f, 1.4f, p => theme);
                }
            }

            const float edge = Layout.Inner - 1.5f;
            Rect all = Rect.MinMaxRect(-edge, -edge, edge, edge);
            yard = Fill(all, 0, 6f, 0.7f, 0f, p => Layout.Buildings.Any(b => Near(b.Footprint, p, 1.6f)) ? null : OutsideTheme(ZoneOf(p)));
            int road = Roadsides();
            return $"clutter: {rows} along walls, {inside} groups inside, {yard} in the yards, {road} at the roads";
        }

        static readonly string[][] Wrecks =
        {
            new[] { "Car_Rust", "Tire_Pile" }, new[] { "Barrier_Jersey", "Barrel_Group" }, new[] { "Barrier_Jersey", "Barrier_Jersey" }, new[] { "Bin_Container", "Pallet_Stack" },
            new[] { "Car_Rust" }, new[] { "Crate_Stack", "Cage_Trolley" }, new[] { "Pallet_Stack", "Barrel_Group" }, new[] { "Forklift", "Pallet_Stack" },
        };

        // Left standing at the kerb, on alternating sides, so half of the carriageway is always open. Crossings stay clear.
        static int Roadsides()
        {
            int placed = 0;
            foreach (Layout.Road road in Layout.Roads)
            {
                float side = 1f;
                for (float d = road.From + 9f; d < road.To - 7f; d += Next(7f, 13f))
                {
                    string[] group = Any(Wrecks);
                    float beside = road.At + side * (road.Width * 0.5f - 1.3f);
                    var at = road.AlongX ? new Vector2(d, beside) : new Vector2(beside, d);
                    if (Layout.Roads.Any(r => r != road && Near(r.Area, at, 4f)) || Layout.Tracks.Any(t => Mathf.Abs(t.X - at.x) < 5f && at.y < t.To + 3f)
                        || !IndustrialDresser.IsFree(at, 1.9f, 0, true))
                        continue;
                    float along = road.AlongX ? 0f : 90f;
                    if (!Put(group[0], at, along + Next(-13f, 13f), 0))
                        continue;
                    if (group.Length > 1)
                    {
                        Beside(group[1], at, road.AlongX ? Vector2.right : Vector2.up, Reach(group[0]), along + Next(-30f, 30f), 0);
                    }
                    IndustrialDresser.Occupy(at, 2.4f, 0);
                    side = -side;
                    placed++;
                }
            }
            return placed;
        }

        // Where people fight, arrive, leave or get hurt stays open.
        static void Reserve()
        {
            foreach (Vector2 start in Layout.PlayerStarts)
                IndustrialDresser.Occupy(start, 5f, 0);
            foreach (Layout.Exit e in Layout.Exits)
                IndustrialDresser.Occupy(e.At, 4.5f, 0);
            foreach (Vector2 spot in Layout.ReinforcementSpots)
                IndustrialDresser.Occupy(spot, 3f, 0);
            foreach (Layout.Squad s in Layout.Squads)
            {
                IndustrialDresser.Occupy(s.At, s.Boss ? 5.5f : 2.4f, s.Floor);
                foreach (Vector2 way in s.Way)
                    IndustrialDresser.Occupy(way, 1.2f, s.Floor);
            }
            // off a stair and past its end
            foreach (Layout.Building b in Layout.Buildings.Append(Layout.Catwalk))
                foreach (Layout.Stair s in b.Stairs)
                    foreach (float end in new[] { -1f, 1f })
                    {
                        Vector3 way = IndustrialBuildingAssembler.Direction(s.Up);
                        Vector2 at = s.Area.center + new Vector2(way.x, way.z) * (end * 5f);
                        IndustrialDresser.Occupy(at, 2.1f, end > 0f ? s.From + 1 : s.From);
                    }
            foreach (Layout.Hazard h in Layout.Hazards)
                IndustrialDresser.Occupy(h.Area.center, Mathf.Max(0.5f, h.Radius), h.Floor);
            foreach (Layout.Hazard h in Layout.Hazards.Where(h => h.Radius <= 0f))
                IndustrialDresser.Occupy(h.Area, h.Floor);
            foreach (Layout.EventSpot e in Layout.EventSpots)
                IndustrialDresser.Occupy(e.At, 3f, 0);
            foreach (Layout.QuestSpot q in Layout.QuestSpots)
                IndustrialDresser.Occupy(q.At, 1.8f, q.Floor);
        }

        static float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

        static T Any<T>(IReadOnlyList<T> of) => of[random.Next(of.Count)];

        static bool Near(Rect r, Vector2 p, float by) => p.x > r.xMin - by && p.x < r.xMax + by && p.y > r.yMin - by && p.y < r.yMax + by;

        static IndustrialZone ZoneOf(Vector2 at)
        {
            IndustrialZone zone = IndustrialZone.Gate;
            float best = float.MaxValue;
            void Try(IndustrialZone own, Rect area)
            {
                float dx = Mathf.Max(area.xMin - at.x, 0f, at.x - area.xMax), dz = Mathf.Max(area.yMin - at.y, 0f, at.y - area.yMax);
                if (dx * dx + dz * dz < best)
                {
                    best = dx * dx + dz * dz;
                    zone = own;
                }
            }

            foreach (Layout.Building b in Layout.Buildings)
                Try(b.Zone, b.Footprint);
            foreach (Layout.Block b in Layout.Blocks)
                Try(b.Zone, b.Area);
            return zone;
        }

        static float Reach(string piece)
        {
            Vector3 size = IndustrialDresser.Loose(piece);
            return Mathf.Max(size.x, size.z) * 0.5f;
        }

        static int Fill(Rect area, int floor, float step, float chance, float margin, System.Func<Vector2, string> themeAt)
        {
            int placed = 0;
            for (float x = area.xMin + step * 0.5f; x < area.xMax; x += step)
                for (float z = area.yMin + step * 0.5f; z < area.yMax; z += step)
                {
                    if (Next(0f, 1f) > chance)
                        continue;
                    // the later tries make do with a single piece
                    for (int i = 0; i < Tries; i++)
                    {
                        var at = new Vector2(x + Next(-0.5f, 0.5f) * step, z + Next(-0.5f, 0.5f) * step);
                        string theme = themeAt(at);
                        if (theme == null)
                            continue;
                        string[] group = Any(Themes[theme]);
                        if (i >= Tries / 2)
                            group = new[] { group[group.Length - 1] };
                        if (!Group(group, at, floor, area, margin))
                            continue;
                        placed++;
                        break;
                    }
                }
            return placed;
        }

        static bool Group(string[] group, Vector2 at, int floor, Rect area, float margin)
        {
            float anchor = Reach(group[0]), whole = anchor;
            for (int i = 1; i < group.Length; i++)
                whole = Mathf.Max(whole, anchor + Reach(group[i]) * 1.6f);
            if (!Near(area, at, -(whole + margin)) || !IndustrialDresser.IsFree(at, whole + (area.width * area.height < SmallRoom ? WalkInRooms : Walk), floor))
                return false;

            float yaw = Any(new[] { 0f, 90f, 180f, 270f }) + Next(-14f, 14f), around = Next(0f, 360f);
            if (!Put(group[0], at, yaw, floor))
                return false;
            for (int i = 1; i < group.Length; i++)
            {
                float angle = (around + i * Next(80f, 130f)) * Mathf.Deg2Rad;
                Beside(group[i], at, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), anchor * 0.5f, yaw + Next(-35f, 35f), floor);
            }
            IndustrialDresser.Occupy(at, whole, floor);
            return true;
        }

        // As close to the anchor as it goes without touching it, or not at all.
        static void Beside(string piece, Vector2 anchor, Vector2 way, float from, float yaw, int floor)
        {
            for (float far = from; far < from + 2.6f; far += 0.12f)
                if (Put(piece, anchor + way * far, yaw, floor))
                    return;
        }

        // False when something stands there already.
        static bool Put(string piece, Vector2 at, float yaw, int floor)
        {
            Vector3 size = IndustrialDresser.Loose(piece);
            IndustrialKit.Fit fit = IndustrialKit.Find(piece, size.x, size.z, size.y, IndustrialBuildingAssembler.LevelAt(at, floor) == null);
            var spot = new Vector3(at.x, floor * Layout.StoreyHeight, at.y);
            if (!IndustrialSpace.Fits(IndustrialSpace.Of(piece, fit, spot, yaw, false)))
                return false;
            IndustrialSpace.Shape body = IndustrialSpace.Box(piece, Matrix4x4.TRS(spot + Vector3.up * size.y * 0.5f, Quaternion.Euler(0f, yaw, 0f), size));
            if (Pinches(body))
                return false;
            IndustrialDresser.Place(piece, fit, spot, yaw, false, floor, null, true);
            IndustrialDresser.SolidLoose(piece, spot, yaw, size);
            solids.Add(body);
            return true;
        }

        // ----- gaps -----

        // The player is 0.76 m wide. Narrower than Shut looks shut, wider than Open he walks through with ease; what lies
        // between looks open and stops him, so nothing is put down that leaves such a gap.
        const float Shut = 0.3f, Open = 1f, Touch = 0.05f;
        static readonly List<IndustrialSpace.Shape> solids = new List<IndustrialSpace.Shape>();

        // everything solid that stands before the clutter
        static void Look()
        {
            solids.Clear();
            Physics.SyncTransforms();
            foreach (BoxCollider box in IndustrialBuildingAssembler.Solids.GetComponentsInChildren<BoxCollider>())
                solids.Add(IndustrialSpace.Box(box.name, box.transform.localToWorldMatrix * Matrix4x4.TRS(box.center, Quaternion.identity, box.size)));
            // the ramps belong to the floors
            foreach (Layout.Building b in Layout.Buildings.Append(Layout.Catwalk))
                foreach (Layout.Stair s in b.Stairs)
                    solids.Add(IndustrialSpace.Of("stair " + b.Id, s.Area, s.From * Layout.StoreyHeight, (s.From + 1) * Layout.StoreyHeight));
        }

        // Too close to something solid to walk between them and too far to look shut, or its collision stands in it.
        static bool Pinches(IndustrialSpace.Shape body)
        {
            foreach (IndustrialSpace.Shape other in solids)
            {
                // over the step he takes and below his head
                if (other.High < body.Low + 0.4f || other.Low > body.Low + 2f || other.Box.xMin - body.Box.xMax > Open || body.Box.xMin - other.Box.xMax > Open ||
                    other.Box.yMin - body.Box.yMax > Open || body.Box.yMin - other.Box.yMax > Open)
                    continue;
                float depth = IndustrialSpace.Depth(body.Hull, other.Hull);
                if (depth > Touch)
                    return true;
                float gap = depth > 0f ? 0f : Mathf.Min(Between(body.Hull, other.Hull), Between(other.Hull, body.Hull));
                if (gap > Shut && gap < Open)
                    return true;
            }
            return false;
        }

        // from the corners of one outline to the sides of another
        static float Between(Vector2[] corners, Vector2[] sides)
        {
            float least = float.MaxValue;
            foreach (Vector2 p in corners)
                for (int i = 0; i < sides.Length; i++)
                {
                    Vector2 a = sides[i], way = sides[(i + 1) % sides.Length] - a;
                    float along = Mathf.Clamp01(Vector2.Dot(p - a, way) / Mathf.Max(1e-6f, way.sqrMagnitude));
                    least = Mathf.Min(least, Vector2.Distance(p, a + way * along));
                }
            return least;
        }

        // Backs to the wall, with gaps, never in front of a door. Only where the area ends at an outer wall.
        static int AlongWalls(Layout.Building b, int floor, Rect area, string[] pieces)
        {
            int placed = 0;
            foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
            {
                bool alongX = yaw == 0f || yaw == 180f;
                bool low = yaw == 0f || yaw == 90f;
                float wall = alongX ? (low ? b.Footprint.yMin : b.Footprint.yMax) : (low ? b.Footprint.xMin : b.Footprint.xMax);
                if (Mathf.Abs(wall - (alongX ? (low ? area.yMin : area.yMax) : (low ? area.xMin : area.xMax))) > 0.1f)
                    continue;
                float from = (alongX ? area.xMin : area.yMin) + 1.2f, to = (alongX ? area.xMax : area.yMax) - 1.2f;
                for (float d = from + Next(0f, 1.5f); d < to;)
                {
                    string piece = Any(pieces);
                    Vector3 size = IndustrialDresser.Loose(piece);
                    float half = size.x * 0.5f, off = 0.45f + size.z * 0.5f;
                    float line = wall + (low ? off : -off), middle = d + half;
                    var at = alongX ? new Vector2(middle, line) : new Vector2(line, middle);
                    d += size.x + (random.Next(3) == 0 ? Next(1.6f, 4f) : 0.15f);
                    if (middle + half > to)
                        break;
                    // free over the whole length, tested at both ends and in the middle
                    Vector2 run = (alongX ? Vector2.right : Vector2.up) * Mathf.Max(0f, half - size.z * 0.5f);
                    float reach = size.z * 0.5f + 0.05f;
                    if (!IndustrialDresser.IsFree(at, reach, floor) || !IndustrialDresser.IsFree(at - run, reach, floor) || !IndustrialDresser.IsFree(at + run, reach, floor))
                        continue;
                    if (!Put(piece, at, yaw, floor))
                        continue;
                    rowsTaken.Add((at, half));
                    placed++;
                }
            }

            // only now, or a row would push itself away
            foreach ((Vector2 at, float half) in rowsTaken)
                IndustrialDresser.Occupy(at, half, floor);
            rowsTaken.Clear();
            return placed;
        }

        static readonly List<(Vector2, float)> rowsTaken = new List<(Vector2, float)>();

        // On what is left of the hall floors, after everything else.
        public static void Stains()
        {
            foreach (Layout.Building b in Layout.Buildings)
                if (InsideTheme(b) != null)
                    Stains(b);
        }

        static void Stains(Layout.Building b)
        {
            Transform level = IndustrialBuildingAssembler.LevelAt(b.Footprint.center, 0);
            if (level == null || b.Footprint.width * b.Footprint.height < 250f)
                return;
            int n = Mathf.RoundToInt(b.Footprint.width * b.Footprint.height / 22f);
            for (int i = 0; i < n; i++)
            {
                var at = new Vector2(Next(b.Footprint.xMin + 3f, b.Footprint.xMax - 3f), Next(b.Footprint.yMin + 3f, b.Footprint.yMax - 3f));
                string kind = b.Id == "foundry_hall" ? (i % 2 == 0 ? "Scale" : "Rust") : i % 4 == 0 ? "Puddle" : i % 4 == 1 ? "Tracks" : "Oil";
                IndustrialDresser.Stain("Decal_" + kind + "_" + "ABC"[random.Next(3)], at, Next(0f, 360f), level);
            }
        }
    }
}
