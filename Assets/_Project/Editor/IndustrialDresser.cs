using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEngine;
using Layout = Dustline.Raid.IndustrialLayout;

namespace Dustline.EditorTools
{
    // Puts the things of the layout into the Industrial Zone: machines and shelves, what blocks the yards, the loose
    // props, tracks, the works wall with the skyline behind it, and the pieces the hazards and events move. A model gets
    // its own collision boxes when they stay inside the area of the layout, else one box of exactly that area.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialDresser
    {
        static readonly List<(Rect area, float radius, int floor)> taken = new List<(Rect, float, int)>();
        static Transform outside, pieces;

        // what stands in the yards and belongs to no building
        public static Transform Outside => outside;
        static int count;

        public static void Begin(Transform level)
        {
            count = 0;
            outside = new GameObject("Industrial Yard").transform;
            outside.SetParent(level, false);
            pieces = new GameObject("Industrial Pieces").transform;
            pieces.SetParent(level, false);

            taken.Clear();
            foreach (Layout.Building b in Layout.Buildings.Append(Layout.Catwalk))
            {
                foreach (Layout.Fixture f in b.Fixtures)
                    taken.Add((f.Area, 0f, f.Floor));
                foreach (Layout.Stair s in b.Stairs)
                {
                    // with room to get on and off
                    Rect run = IndustrialBuildingAssembler.Direction(s.Up).x != 0f ? Grow(s.Area, 1.5f, 0f) : Grow(s.Area, 0f, 1.5f);
                    taken.Add((run, 0f, s.From));
                    taken.Add((run, 0f, s.From + 1));
                }
                foreach (Layout.Opening d in b.Doors)
                    Occupy(IndustrialBuildingAssembler.DoorPoint(b, d), Mathf.Max(2f, d.Width * 0.5f), 0);
            }
            foreach (Layout.Block b in Layout.Blocks)
                if (b.Piece != "Cooling_Tower_Broken")
                    taken.Add((b.Area, b.Radius, 0));
            foreach (Layout.Prop p in Layout.Props)
                Occupy(p.At, Mathf.Max(Loose(p.Piece).x, Loose(p.Piece).z) * 0.5f, p.Floor);
            foreach (Layout.Container c in Layout.Containers)
                Occupy(c.At, 0.9f, c.Floor);
            foreach (Layout.Story s in Layout.Stories)
                Occupy(s.At, s.Radius, s.Floor);
        }

        // ----- free ground -----

        public static void Occupy(Vector2 at, float radius, int floor) =>
            taken.Add((Rect.MinMaxRect(at.x - radius, at.y - radius, at.x + radius, at.y + radius), radius, floor));

        public static void Occupy(Rect area, int floor) => taken.Add((area, 0f, floor));

        // A flat mark on the ground, only where it lies free (IndustrialSpace.Mark). Inside a hall it goes with its floor.
        public static bool Stain(string piece, Vector2 at, float yaw, Transform level)
        {
            IndustrialKit.Model model = IndustrialKit.Load(piece);
            if (model == null)
                return false;
            IndustrialKit.Fit fit = IndustrialKit.Find(piece, model.Foot.size.x, model.Foot.size.z);
            var spot = new Vector3(at.x, 0f, at.y);
            if (!IndustrialSpace.Mark(IndustrialSpace.Of(piece, fit, spot, yaw, false)[0]))
                return false;
            return Show(piece, model.Foot.size.x, model.Foot.size.z, spot, yaw, 0, level, 0.4f, $"Ground {(level != null ? "Stains" : "Decals")} {Mathf.FloorToInt(at.x / 32f)} {Mathf.FloorToInt(at.y / 32f)}");
        }

        // Nothing of the layout, no road and no lane within radius of a point.
        public static bool IsFree(Vector2 at, float radius, int floor, bool onRoads = false)
        {
            foreach (var (area, round, own) in taken)
                if (own == floor && (round > 0f ? Vector2.Distance(at, area.center) < round + radius : Grow(area, radius, radius).Contains(at)))
                    return false;
            if (floor > 0)
                return true;
            foreach (Layout.Road r in Layout.Roads)
                if (!onRoads && Grow(r.Area, radius, radius).Contains(at))
                    return false;
            foreach (Layout.Lane lane in Layout.Lanes)
                if (IndustrialGround.ToLane(at, lane) < lane.Width * 0.5f + radius)
                    return false;
            return Layout.Tracks.All(t => Mathf.Abs(at.x - t.X) > 1.6f + radius || at.y > t.To);
        }

        static Rect Grow(Rect r, float x, float z) => Rect.MinMaxRect(r.xMin - x, r.yMin - z, r.xMax + x, r.yMax + z);

        // ----- one thing -----

        // Puts a fitted model down: low things into the chunk of their floor, tall ones each on their own, so they can fade.
        public static void Place(string piece, IndustrialKit.Fit fit, Vector3 at, float yaw, bool flip, int floor, Transform parent = null, bool chunked = false, bool structure = false)
        {
            IndustrialSpace.Add(IndustrialSpace.Of(piece, fit, at, yaw, flip), null, structure);
            Transform level = parent != null ? parent : IndustrialBuildingAssembler.LevelAt(new Vector2(at.x, at.z), floor);
            bool inside = level != null;
            if (!inside)
                level = outside;
            float height = fit.Model.Seen.size.y * fit.Scale.y;
            bool tall = height > IndustrialChunkMerger.Tall && !chunked, shadows = height >= IndustrialChunkMerger.ShadowFrom;
            string name = tall ? $"Piece {piece} {count++}"
                : $"Chunk {Mathf.FloorToInt(at.x / IndustrialChunkMerger.ChunkSize)} {Mathf.FloorToInt(at.z / IndustrialChunkMerger.ChunkSize)}" + (shadows ? "" : " flat");
            string store = IndustrialChunkMerger.Quarter(inside ? "Ind_Inside" : "Ind_Chunks", at);
            Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            foreach (Matrix4x4 m in fit.Placements(flip))
                IndustrialChunkMerger.AddModel(fit.Model, place * m, level, name, store, shadows, tall, null);
        }

        // The collision of a piece that fills an area (yaw 0). Returns after making sure nothing sticks out into a lane.
        static void Collide(string piece, IndustrialKit.Fit fit, Rect area, float radius, float y, bool flip)
        {
            float height = Mathf.Max(0.3f, fit.Model.Seen.size.y);
            Matrix4x4 place = Matrix4x4.Translate(new Vector3(area.center.x, y, area.center.y));
            var boxes = fit.Placements(flip).SelectMany(m => fit.Model.Boxes.Select(b => place * m * b)).ToList();
            // what can be stepped on (belts, the slag channel) is only as solid as its deck
            if (boxes.Count == 0 && fit.Model.Decks.Count > 0)
            {
                foreach (Matrix4x4 m in fit.Placements(flip))
                    foreach (var (mesh, local) in fit.Model.Decks)
                        StepOn(mesh, place * m * local);
                if (piece == "Conveyor_Long")
                    foreach (float end in new[] { -1f, 1f })
                    {
                        bool alongX = area.width > area.height;
                        float to = Mathf.Max(area.width, area.height) * 0.5f + BeltRamp * 0.5f;
                        var at = new Vector3(area.center.x + (alongX ? end * to : 0f), y, area.center.y + (alongX ? 0f : end * to));
                        // somebody put a crate at the end of one belt
                        if (Layout.Containers.Any(c => c.Floor == 0 && Vector2.Distance(c.At, new Vector2(at.x, at.z)) < 1.2f))
                            continue;
                        float yaw = (alongX ? 90f : 0f) + (end > 0f ? 180f : 0f), wide = Mathf.Min(area.width, area.height);
                        IndustrialBuildingAssembler.Ramp(at, yaw, wide, BeltRamp, height);
                        BeltPlate(at, yaw, wide, height);
                    }
                return;
            }

            if (Rounded.Contains(piece))
            {
                SolidRound(piece, new Vector3(area.center.x, y, area.center.y), 0f, new Vector3(area.width, height, area.height));
                if (height > 1.9f)
                    IndustrialBuildingAssembler.NoGround(Grow(area, -area.width * 0.15f, -area.height * 0.15f), y);
                return;
            }

            // the box around a round piece would stick out at its corners
            bool fits = boxes.Count > 0 && !fit.Model.StandIn && radius <= 0f;
            if (fits)
            {
                Bounds all = IndustrialKit.BoundsOf(boxes.Select(b => (new Bounds(Vector3.zero, Vector3.one), b)));
                fits = all.min.x > area.xMin - 0.12f && all.max.x < area.xMax + 0.12f && all.min.z > area.yMin - 0.12f && all.max.z < area.yMax + 0.12f;
            }

            if (fits)
                foreach (Matrix4x4 box in boxes)
                    Box(piece, box);
            else if (radius > 0f)
            {
                // eight sides are round enough
                for (int i = 0; i < 4; i++)
                {
                    float across = radius * 2f * Mathf.Cos(Mathf.PI / 8f), side = radius * 2f * Mathf.Sin(Mathf.PI / 8f);
                    IndustrialBuildingAssembler.Solid(piece, new Vector3(area.center.x, y + height * 0.5f, area.center.y), new Vector3(across, height, side)).transform.rotation = Quaternion.Euler(0f, i * 45f, 0f);
                }
            }
            else
                IndustrialBuildingAssembler.Solid(piece, new Vector3(area.center.x, y + height * 0.5f, area.center.y), new Vector3(area.width, height, area.height));

            if (height > 1.9f)
                IndustrialBuildingAssembler.NoGround(radius > 0f ? Grow(area, -radius * 0.3f, -radius * 0.3f) : area, y);
        }

        // round or heaped: a plain box would stop the player at corners where nothing is drawn
        static readonly HashSet<string> Rounded = new HashSet<string> { "Ladle_Big", "Ladle_Small", "Ore_Pile_S", "Scrap_Heap", "Slag_Lump", "Tire_Pile" };

        // The collision of a loose piece that stands on a floor.
        public static void SolidLoose(string piece, Vector3 at, float yaw, Vector3 size)
        {
            if (Rounded.Contains(piece))
                SolidRound(piece, at, yaw, size);
            else
                IndustrialBuildingAssembler.Solid(piece, at + Vector3.up * size.y * 0.5f, size).transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // three crossing boxes that follow the oval inside the area
        static void SolidRound(string piece, Vector3 at, float yaw, Vector3 size)
        {
            var whole = new GameObject(piece).transform;
            whole.SetParent(IndustrialBuildingAssembler.Solids, false);
            whole.SetPositionAndRotation(at + Vector3.up * size.y * 0.5f, Quaternion.Euler(0f, yaw, 0f));
            foreach (var (x, z) in new[] { (0.97f, 0.4f), (0.74f, 0.74f), (0.4f, 0.97f) })
            {
                GameObject part = IndustrialBuildingAssembler.Solid("COL_Round", whole.position, new Vector3(size.x * x, size.y, size.z * z));
                part.transform.rotation = whole.rotation;
                part.transform.SetParent(whole, true);
            }
        }

        static void Box(string piece, Matrix4x4 box)
        {
            GameObject go = IndustrialBuildingAssembler.Solid(piece, box.GetColumn(3), new Vector3(box.GetColumn(0).magnitude, box.GetColumn(1).magnitude, box.GetColumn(2).magnitude));
            go.transform.rotation = Quaternion.LookRotation(box.GetColumn(2), box.GetColumn(1));
        }

        const float BeltRamp = 1f;

        // the sheet of steel over a ramp
        static void BeltPlate(Vector3 at, float yaw, float wide, float high)
        {
            float slope = Mathf.Atan2(high, BeltRamp) * Mathf.Rad2Deg, along = Mathf.Sqrt(high * high + BeltRamp * BeltRamp);
            Transform level = IndustrialBuildingAssembler.LevelAt(new Vector2(at.x, at.z), 0);
            IndustrialChunkMerger.Add(level != null ? level : outside, "Chunk Belt Ramps", IndustrialChunkMerger.Quarter("Ind_Inside", at), false, false, IndustrialBuildingAssembler.Cube, 0,
                IndustrialKit.Tint(IndustrialGround.Hex(0x3F464B)), Matrix4x4.TRS(at + Vector3.up * (high * 0.5f - 0.02f), Quaternion.Euler(-slope, yaw, 0f), new Vector3(wide, 0.04f, along)));
        }

        // The player can stand on it. No NavMesh: the baker climbs higher than the enemies can step.
        static void StepOn(Mesh mesh, Matrix4x4 at)
        {
            var go = new GameObject("Belt Top");
            go.transform.SetParent(IndustrialBuildingAssembler.Solids, false);
            go.transform.SetPositionAndRotation(at.GetColumn(3), at.rotation);
            go.transform.localScale = at.lossyScale;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // ----- the tables -----

        public static void Fixtures()
        {
            foreach (Layout.Building b in Layout.Buildings)
                foreach (Layout.Fixture f in b.Fixtures)
                {
                    IndustrialKit.Fit fit = IndustrialKit.Find(f.Piece, f.Area.width, f.Area.height);
                    float y = f.Floor * Layout.StoreyHeight;
                    bool flip = Flip(fit, f.Area, b.Footprint);
                    Place(f.Piece, fit, new Vector3(f.Area.center.x, y, f.Area.center.y), 0f, flip, f.Floor);
                    Collide(f.Piece, fit, f.Area, 0f, y, flip);
                }
        }

        // The front of a piece is its +z. It turns its back to a wall close by, else its front to the camera (south west).
        static bool Flip(IndustrialKit.Fit fit, Rect area, Rect room)
        {
            float ahead = fit.Turned ? room.xMax - area.xMax : room.yMax - area.yMax;
            float behind = fit.Turned ? area.xMin - room.xMin : area.yMin - room.yMin;
            return !(behind < 1.6f && behind < ahead);
        }

        public static void Blocks()
        {
            foreach (Layout.Block b in Layout.Blocks)
            {
                if (b.Piece == "Cooling_Tower_Broken")
                    continue;
                IndustrialKit.Fit fit = IndustrialKit.Find(b.Piece, b.Area.width, b.Area.height, 0f, true);
                bool flip = count % 2 == 0 || b.Piece == "Bus_Shelter" || b.Piece == "Transformer";
                // the bus stop looks north to the yard, away from the works wall
                if (b.Piece == "Bus_Shelter")
                    flip = false;
                Place(b.Piece, fit, new Vector3(b.Area.center.x, 0f, b.Area.center.y), 0f, flip, 0);
                Collide(b.Piece, fit, b.Area, b.Radius, 0f, flip);
            }
        }

        // the size of a loose prop: the catalog, except where the same name is a bigger fixed piece
        public static Vector3 Loose(string piece) => piece == "Crate_Stack" ? new Vector3(2f, 1.8f, 2f) : IndustrialKit.Size(piece);

        // props of the layout without a free place
        public static readonly List<string> LeftOut = new List<string>();

        public static void Props()
        {
            LeftOut.Clear();
            foreach (Layout.Prop p in Layout.Props)
            {
                Vector3 size = Loose(p.Piece);
                bool indoors = IndustrialBuildingAssembler.LevelAt(p.At, p.Floor) != null;
                IndustrialKit.Fit fit = IndustrialKit.Find(p.Piece, size.x, size.z, size.y, !indoors);
                var at = new Vector3(p.At.x, p.Floor * Layout.StoreyHeight, p.At.y);
                // pushed aside when something stands there already, but never into a lane
                float LaneRoom(Vector2 by) => p.Floor > 0 || Layout.Lanes.Length == 0 ? 0f : Layout.Lanes.Min(l => IndustrialGround.ToLane(p.At + by, l) - l.Width * 0.5f);
                float room = LaneRoom(Vector2.zero), wide = Mathf.Max(size.x, size.z) * 0.5f;
                Vector2? way = IndustrialSpace.WayOut(IndustrialSpace.Of(p.Piece, fit, at, p.Yaw, false), 1.6f, by => LaneRoom(by) >= Mathf.Min(room, wide));
                if (way == null)
                {
                    LeftOut.Add($"{p.Piece} at {p.At}");
                    continue;
                }
                at += new Vector3(way.Value.x, 0f, way.Value.y);
                Place(p.Piece, fit, at, p.Yaw, false, p.Floor);
                // one box is enough for small things
                SolidLoose(p.Piece, at, p.Yaw, size);
            }
        }

        // ----- tracks, bridges, beams, drains -----

        // Something only seen, left out (with a note) when its model is missing: a grey box would be in the way.
        static bool Show(string piece, float w, float d, Vector3 at, float yaw, int floor, Transform parent = null, float flatten = 1f, string bucket = null, float sink = 0f)
        {
            IndustrialKit.Fit fit = IndustrialKit.Find(piece, w, d);
            if (fit.Model.StandIn)
                return false;
            fit.Scale.y = flatten;
            at.y -= sink;
            if (bucket == null)
                Place(piece, fit, at, yaw, false, floor, parent);
            else
                foreach (Matrix4x4 m in fit.Placements())
                    IndustrialChunkMerger.AddModel(fit.Model, Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one) * m, parent != null ? parent : outside, bucket, "Ind_Scenery", false, false);
            return true;
        }

        public static void Rails()
        {
            Color steel = IndustrialGround.Hex(0x6B7378), wood = IndustrialGround.Hex(0x3B3029);
            foreach (Layout.Track track in Layout.Tracks)
            {
                IndustrialSpace.KeepClean(Rect.MinMaxRect(track.X - 1.5f, track.From, track.X + 1.5f, track.To));
                int n = Mathf.RoundToInt((track.To - track.From) / 8f);
                float step = (track.To - track.From) / n;
                for (int i = 0; i < n; i++)
                {
                    float z = track.From + (i + 0.5f) * step;
                    string bucket = $"Ground Rails {Mathf.FloorToInt(z / 32f)}";
                    // pressed flat: only the rail heads stand out, nobody wades in the ballast
                    if (Show("Rail_Track_8", step, 3f, new Vector3(track.X, 0f, z), 90f, 0, null, 0.4f, bucket, 0.02f))
                        continue;
                    foreach (float side in new[] { -0.75f, 0.75f })
                        IndustrialChunkMerger.Add(outside, bucket, "Ind_Scenery", false, false, IndustrialBuildingAssembler.Cube, 0, IndustrialKit.Tint(steel),
                            Matrix4x4.TRS(new Vector3(track.X + side, 0.01f, z), Quaternion.identity, new Vector3(0.12f, 0.05f, step)));
                    for (float s = 0.4f; s < step; s += 0.9f)
                        IndustrialChunkMerger.Add(outside, bucket, "Ind_Scenery", false, false, IndustrialBuildingAssembler.Cube, 0, IndustrialKit.Tint(wood),
                            Matrix4x4.TRS(new Vector3(track.X, -0.01f, z - step * 0.5f + s), Quaternion.identity, new Vector3(2.4f, 0.03f, 0.28f)));
                }

                foreach (Layout.Road road in Layout.Roads)
                    if (road.AlongX && track.From < road.At && track.To > road.At)
                        Show("Rail_Crossing_8", 8f, 8f, new Vector3(track.X, 0f, road.At), 90f, 0, null, 0.3f, "Ground Crossing " + road.Id, 0.015f);
            }
        }

        public static void Scenery()
        {
            // bridges of pipes over the roads, their feet beside the carriageway
            foreach (var (x, z, yaw) in new[] { (10f, -30f, 0f), (10f, 30f, 0f), (-30f, -58f, 90f) })
                Show("Pipe_Bridge_S", 10f, 2f, new Vector3(x, 0f, z), yaw, 0);

            // drains in the gutters, their top level with the ground
            foreach (Layout.Road road in Layout.Roads)
                for (float d = road.From + 5f; d < road.To - 2f; d += 12f)
                    foreach (float side in new[] { -4.2f, 4.2f })
                    {
                        Vector3 at = road.AlongX ? new Vector3(d, 0f, road.At + side) : new Vector3(road.At + side, 0f, d);
                        if (Mathf.Abs(d) < Layout.Inner && Layout.Roads.All(r => r == road || !r.Area.Contains(new Vector2(at.x, at.z))))
                        {
                            Show("Drain_Grate", 1.2f, 0.4f, at, road.AlongX ? 0f : 90f, 0, null, 1f, $"Ground Drains {road.Id}", 0.02f);
                            IndustrialSpace.KeepClean(new Rect(at.x - 0.6f, at.z - 0.6f, 1.2f, 1.2f));
                        }
                    }

            // crane beams below the roofs of the three big halls; they go with the roof
            foreach (Layout.Building b in Layout.Buildings)
                if (b.Id == "assembly" || b.Id == "rolling_mill" || b.Id == "foundry_hall")
                {
                    Transform roof = IndustrialBuildingAssembler.RoofOf(b.Id);
                    Rect f = b.Footprint;
                    for (float x = f.xMin + 10f; x < f.xMax - 6f; x += 16f)
                        Show("Crane_Beam", 1f, f.height - 1f, new Vector3(x, b.Storeys * Layout.StoreyHeight - 1.1f, f.center.y), 0f, 0, roof, 1f, "Deco_Roof Beams " + Mathf.RoundToInt(x));
                }

            // big fans high up on the outer walls; they turn
            foreach (var (id, x, z, yaw) in new[] { ("assembly", -55f, -38f, 270f), ("assembly", -14f, -50f, 180f), ("turbine_hall", -96f, 12f, 180f), ("rolling_mill", 28f, 8f, 180f), ("rolling_mill", 17f, 28f, 270f), ("foundry_hall", 52f, 70f, 180f) })
            {
                IndustrialKit.Fit fit = IndustrialKit.Find("Fan_Big", 2f, 0.5f);
                Transform level = IndustrialBuildingAssembler.LevelOf(id, 1);
                if (fit.Model.StandIn || level == null)
                    continue;
                Vector3 outward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                Matrix4x4 place = Matrix4x4.TRS(new Vector3(x, 5f, z) + outward * 0.24f, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
                Transform wall = level.Find(yaw == 180f ? "Wall_S" : "Wall_W");
                foreach (Matrix4x4 m in fit.Placements())
                    IndustrialChunkMerger.AddModel(fit.Model, place * m, wall, $"Fan {x} {z}", "Ind_Pieces", true, true, wall);
            }
        }

        // Flat marks of the kit beside the painted ones: oil and tire tracks on the roads, puddles and rust in the yards,
        // mill scale around the foundry. Pressed to 4 mm, nobody notices the step.
        public static void Decals()
        {
            var random = new System.Random(77);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            string Any(string kind) => "Decal_" + kind + "_" + "ABC"[random.Next(3)];
            void Lay(string piece, float x, float z, float yaw) => Stain(piece, new Vector2(x, z), yaw, null);

            foreach (Layout.Road road in Layout.Roads)
                for (float d = road.From + Next(4f, 12f); d < road.To - 4f; d += Next(9f, 20f))
                {
                    float side = Next(-2.6f, 2.6f), x = road.AlongX ? d : road.At + side, z = road.AlongX ? road.At + side : d;
                    if (Mathf.Abs(d) < Layout.Inner - 3f)
                        Lay(Any(random.Next(3) == 0 ? "Oil" : random.Next(2) == 0 ? "Puddle" : "Tracks"), x, z, road.AlongX ? Next(-8f, 8f) : 90f + Next(-8f, 8f));
                }
            for (int i = 0; i < 420; i++)
            {
                var at = new Vector2(Next(-Layout.Inner + 3f, Layout.Inner - 3f), Next(-Layout.Inner + 3f, Layout.Inner - 3f));
                if (!IsFree(at, 1.6f, 0) || Layout.Buildings.Any(b => Grow(b.Footprint, 1.8f, 1.8f).Contains(at)))
                    continue;
                bool foundry = at.x > 14f && at.y > 4f;
                Lay(Any(foundry ? (i % 3 == 0 ? "Rust" : "Scale") : i % 3 == 0 ? "Rust" : i % 3 == 1 ? "Puddle" : "Oil"), at.x, at.y, Next(0f, 360f));
            }
        }

        // ----- the edge of the map -----

        public static void Boundary()
        {
            const float inner = Layout.Inner, line = inner + 0.3f, high = 6f;
            foreach (var (x, z, sx, sz) in new[] { (0f, inner + 1f, 222f, 2f), (0f, -inner - 1f, 222f, 2f), (inner + 1f, 0f, 2f, 222f), (-inner - 1f, 0f, 2f, 222f) })
                IndustrialBuildingAssembler.Solid("Boundary", new Vector3(x, high * 0.5f, z), new Vector3(sx, high, sz));

            // gates where a road leaves, the tunnel where the tracks do
            Side(true, -line, 0f, new[] { (-62f, 8f, "Yard_Gate_8"), (92f, 18f, "") });
            Side(true, line, 180f, new (float, float, string)[0]);
            Side(false, -line, 90f, new[] { (-58f, 8f, "Yard_Gate_8") });
            Side(false, line, 270f, new[] { (-58f, 8f, "Yard_Gate_8"), (0f, 8f, "Yard_Gate_8") });
            Show("Rail_Tunnel", 18f, 6f, new Vector3(92f, 0f, -inner - 3f), 0f, 0, null, 1f, "Forest Tunnel");
            // what blocks the closed gates from outside
            Show("Truck_Parked", 10f, 2.8f, new Vector3(114.5f, 0f, -57.4f), 8f, 0, null, 1f, "Forest Truck");
            foreach (float z in new[] { -60.5f, -57.5f, -55f })
                Show("Scrap_Heap", 3f, 2.6f, new Vector3(-111.4f, 0f, z), z * 40f, 0, null, 1f, "Forest Heap");

            // dark halls behind the wall, on the far sides close and in two rows ("Forest": the OcclusionFader leaves it)
            string[] skyline = { "Skyline_A", "Skyline_B", "Skyline_C", "Skyline_D" };
            for (int i = 0; i < 12; i++)
            {
                float at = -112f + i * 20.4f;
                Show(skyline[i % 4], 20f, 6f, new Vector3(at, 0f, 121f), 180f, 0, null, 1f, "Forest Skyline N " + i / 3);
                Show(skyline[(i + 2) % 4], 20f, 6f, new Vector3(at + 9f, 0f, 133f), 180f, 0, null, 1.35f, "Forest Skyline N " + i / 3);
                Show(skyline[(i + 1) % 4], 20f, 6f, new Vector3(121f, 0f, at), 270f, 0, null, 1f, "Forest Skyline E " + i / 3);
                Show(skyline[(i + 3) % 4], 20f, 6f, new Vector3(133f, 0f, at + 9f), 270f, 0, null, 1.35f, "Forest Skyline E " + i / 3);
            }

            void Side(bool alongX, float at, float yaw, (float middle, float width, string piece)[] gaps)
            {
                float start = -inner;
                foreach (var (middle, width, piece) in gaps)
                {
                    Run(start, middle - width * 0.5f, "Yard_Wall_8");
                    if (piece.Length > 0)
                        Run(middle - width * 0.5f, middle + width * 0.5f, piece);
                    start = middle + width * 0.5f;
                }
                Run(start, inner, "Yard_Wall_8");

                void Run(float from, float to, string piece)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt((to - from) / 8f));
                    float step = (to - from) / n;
                    for (int i = 0; i < n; i++)
                    {
                        float along = from + (i + 0.5f) * step;
                        Vector3 p = alongX ? new Vector3(along, 0f, at) : new Vector3(at, 0f, along);
                        IndustrialKit.Fit fit = IndustrialKit.Find(piece, step, 0.5f, 4f);
                        if (!fit.Turned && fit.CountX == 1)
                            fit.Scale.x = step / fit.Model.Foot.size.x;
                        // each on its own: on the near sides it stands between camera and player
                        Place(piece, fit, p, yaw, false, 0, null, false, true);
                    }
                }
            }
        }

        // ----- pieces the scripts move -----

        // The hazards and events (HazardParts.InScene) look for these names and use the models in place of plain boxes.
        public static void Movers()
        {
            Mover("Vault_Door", 3f, 0.3f, 3f, new Vector3(92.8f, 0f, 88.5f), 90f);
            Mover("Press_Plate", 6.6f, 2.3f, 0.6f, new Vector3(-93.5f, 3f, 93.25f), 0f);
            Mover("Magnet_Hook", 1.6f, 1.6f, 3f, new Vector3(-60f, 3.5f, 81f), 0f);
            // out of sight behind the tunnel until the train is due
            Mover("Train_Loco", 12f, 3f, 3.8f, new Vector3(98f, 0f, -122f), 270f);
            Mover("Train_Wagon_Open", 12f, 3f, 3.4f, new Vector3(103f, 0f, -122f), 270f);
            Mover("Train_Wagon_Open", 12f, 3f, 3.4f, new Vector3(108f, 0f, -122f), 270f);
            foreach (float z in new[] { -58f, 0f })
            {
                Mover("Crossing_Barrier", 4.6f, 0.5f, 1.2f, new Vector3(95.4f, 0f, z - 2.3f), 90f);
                Mover("Crossing_Barrier", 4.6f, 0.5f, 1.2f, new Vector3(100.6f, 0f, z + 2.3f), 270f);
            }
        }

        static void Mover(string piece, float w, float d, float h, Vector3 at, float yaw)
        {
            if (!IndustrialKit.Has(piece))
            {
                // the scripts bring their own stand-in
                IndustrialKit.Find(piece, w, d, h);
                return;
            }
            // the train is not there most of the time
            if (!piece.StartsWith("Train"))
                IndustrialSpace.Add(IndustrialSpace.Of(piece, IndustrialKit.Find(piece, w, d, h), at, yaw, false));
            IndustrialKit.Piece(piece, w, d, h, false, pieces, at, yaw).AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }
    }
}
