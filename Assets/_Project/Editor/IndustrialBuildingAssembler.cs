using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using Unity.AI.Navigation;
using UnityEngine;
using Layout = Dustline.Raid.IndustrialLayout;

namespace Dustline.EditorTools
{
    // Puts a building of the Industrial Zone together from wall, deck, rail, stair and roof pieces: one object per floor
    // (L0, L1, L2, Roof) with the outer walls under Wall_N/E/S/W, so StoreyBuilding can hide them. The models are only
    // seen. What is solid is built here from the numbers of the layout: walls with exact door gaps, plates with their top
    // on 4 and 8, stairs as wedges, rails on every open edge. All colliders live under one root, the walkable ones apart.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialBuildingAssembler
    {
        const float Wall = 0.4f, High = Layout.StoreyHeight, DeckThick = 0.3f, RailHigh = 1.1f;

        static Transform floors, solids;
        static System.Random random;
        static readonly Dictionary<string, Transform[]> levels = new Dictionary<string, Transform[]>();

        // Floors: walkable colliders. Solids: everything else, never walkable.
        public static Transform Floors => floors;
        public static Transform Solids => solids;

        public static void Begin(Transform level)
        {
            random = new System.Random(2112);
            levels.Clear();
            Transform root = new GameObject("Colliders").transform;
            root.SetParent(level, false);
            floors = new GameObject("Floors").transform;
            floors.SetParent(root, false);
            solids = new GameObject("Solids").transform;
            solids.SetParent(root, false);
            NeverWalkable(solids.gameObject);
        }

        static void NeverWalkable(GameObject go)
        {
            var modifier = go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // built-in "Not Walkable"
            modifier.applyToChildren = true;
        }

        // ----- colliders -----

        public static GameObject Floor(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        public static GameObject Solid(string name, Vector3 center, Vector3 size) => Floor(solids, name, center, size);

        // No NavMesh on the ground inside of something big and hollow: the baker only sees surfaces.
        public static void NoGround(Rect area, float floorY)
        {
            if (area.width < 1.2f || area.height < 1.2f)
                return;
            var go = new GameObject("No Ground");
            go.transform.SetParent(solids, false);
            go.transform.position = new Vector3(area.center.x, floorY + 0.1f, area.center.y);
            var volume = go.AddComponent<NavMeshModifierVolume>();
            volume.center = Vector3.zero;
            volume.size = new Vector3(area.width - 0.1f, 0.6f, area.height - 0.1f);
            volume.area = 1;
        }

        // ----- where things belong -----

        // The object of a floor of a building; props and machines on it hang below it and vanish with it. Null outside.
        public static Transform LevelAt(Vector2 at, int floor)
        {
            foreach (Layout.Building b in Layout.Buildings)
                if (b.Footprint.Contains(at) && levels.TryGetValue(b.Id, out Transform[] own) && floor < own.Length - 1)
                    return own[floor];
            if (floor > 0)
                foreach (string arm in new[] { "catwalk", "catwalk_east" })
                    if (levels.TryGetValue(arm, out Transform[] own) && ArmOf(at) == arm)
                        return own[1];
            return null;
        }

        public static Transform LevelOf(string building, int floor) =>
            levels.TryGetValue(building, out Transform[] own) && floor < own.Length - 1 ? own[floor] : null;

        public static Transform RoofOf(string building) => levels[building][levels[building].Length - 1];

        static string ArmOf(Vector2 at) => at.x < -37.4f ? "catwalk" : "catwalk_east";

        public static Vector2 Direction(DoorSide side) => side == DoorSide.North ? Vector2.up : side == DoorSide.South ? Vector2.down
            : side == DoorSide.East ? Vector2.right : Vector2.left;

        public static Vector2 DoorPoint(Layout.Building b, Layout.Opening d)
        {
            switch (d.Side)
            {
                case DoorSide.North: return new Vector2(d.At, b.Footprint.yMax);
                case DoorSide.South: return new Vector2(d.At, b.Footprint.yMin);
                case DoorSide.East: return new Vector2(b.Footprint.xMax, d.At);
                default: return new Vector2(b.Footprint.xMin, d.At);
            }
        }

        static float Yaw(DoorSide side) => side == DoorSide.North ? 0f : side == DoorSide.East ? 90f : side == DoorSide.South ? 180f : 270f;

        // "3 1": the 8 m field, counted from the corner of the building like StoreyBuilding does
        static string Field(Rect footprint, float x, float z) =>
            $"{Mathf.FloorToInt((x - footprint.xMin) / IndustrialChunkMerger.FieldSize)} {Mathf.FloorToInt((z - footprint.yMin) / IndustrialChunkMerger.FieldSize)}";

        static void Put(IndustrialKit.Fit fit, Vector3 at, float yaw, Transform parent, string name, string store, bool fades, bool shadows = true)
        {
            Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            foreach (Matrix4x4 m in fit.Placements())
                IndustrialChunkMerger.AddModel(fit.Model, place * m, parent, name, store, shadows, fades);
        }

        // ----- buildings -----

        public static StoreyBuilding Assemble(Layout.Building b, Transform parent)
        {
            Transform root = NewLevels(b.Id, b.Storeys, parent, out Transform[] own);
            foreach (DoorSide side in new[] { DoorSide.North, DoorSide.East, DoorSide.South, DoorSide.West })
                for (int floor = 0; floor < b.Storeys; floor++)
                    BuildWall(b, side, floor, own[floor]);
            Corners(b, own);
            Decks(b, _ => own);
            foreach (Layout.Stair s in b.Stairs)
                BuildStair(b, s, own[s.From]);
            Posts(b, own);
            Roof(b, own[b.Storeys]);

            var storeys = root.gameObject.AddComponent<StoreyBuilding>();
            storeys.Setup(b.Footprint, b.Storeys, false);
            return storeys;
        }

        // The pipe bridge: no walls, no roof, two arms so that nobody beside it counts as below it.
        public static void AssembleCatwalk(Layout.Building b, Transform parent)
        {
            Transform west = NewLevels("catwalk", 2, parent, out Transform[] ownWest);
            Transform east = NewLevels("catwalk_east", 2, parent, out Transform[] ownEast);
            Transform[] LevelsAt(Vector2 at) => ArmOf(at) == "catwalk" ? ownWest : ownEast;
            Decks(b, LevelsAt);
            foreach (Layout.Stair s in b.Stairs)
                BuildStair(b, s, LevelsAt(s.Area.center)[s.From]);
            Rect arm = b.Plates[0].Area, other = b.Plates[1].Area;
            PostsAlong(b, arm, 1, ownWest[0]);
            PostsAlong(b, other, 1, ownEast[0]);
            west.gameObject.AddComponent<StoreyBuilding>().Setup(Rect.MinMaxRect(arm.xMin, b.Footprint.yMin, arm.xMax, arm.yMax), 2, true);
            east.gameObject.AddComponent<StoreyBuilding>().Setup(Rect.MinMaxRect(other.xMin, other.yMin, b.Footprint.xMax, other.yMax), 2, true);
        }

        static Transform NewLevels(string id, int storeys, Transform parent, out Transform[] own)
        {
            Transform root = new GameObject(id).transform;
            root.SetParent(parent, false);
            own = new Transform[storeys + 1];
            for (int i = 0; i <= storeys; i++)
            {
                own[i] = new GameObject(i < storeys ? "L" + i : "Roof").transform;
                own[i].SetParent(root, false);
            }
            levels[id] = own;
            return root;
        }

        // ----- walls -----

        static void BuildWall(Layout.Building b, DoorSide side, int floor, Transform level)
        {
            bool alongX = side == DoorSide.North || side == DoorSide.South;
            Rect f = b.Footprint;
            float from = alongX ? f.xMin : f.yMin, to = alongX ? f.xMax : f.yMax;
            float line = side == DoorSide.North ? f.yMax - Wall * 0.5f : side == DoorSide.South ? f.yMin + Wall * 0.5f
                : side == DoorSide.East ? f.xMax - Wall * 0.5f : f.xMin + Wall * 0.5f;
            float y = floor * High;
            var parent = new GameObject("Wall_" + side.ToString()[0]).transform;
            parent.SetParent(level, false);

            Vector3 Point(float along, float height) => alongX ? new Vector3(along, height, line) : new Vector3(line, height, along);
            Vector3 Size(float along, float height, float thick) => alongX ? new Vector3(along, height, thick) : new Vector3(thick, height, along);
            string Name(float along)
            {
                Vector3 p = Point(along, 0f);
                return "Wall " + Field(b.Footprint, p.x, p.z);
            }
            string store = "Ind_Buildings_L" + floor;

            void Stretch(float a, float z)
            {
                float length = z - a;
                if (length < 0.02f)
                    return;
                // solid from edge to edge, the seen pieces between the corner posts
                Vector3 middle = Point((a + z) * 0.5f, y + High * 0.5f), whole = Size(length, High, Wall);
                Solid($"Wall {b.Id}", middle, whole);
                IndustrialSpace.Add(IndustrialSpace.Of("wall " + b.Id, new Rect(middle.x - whole.x * 0.5f, middle.z - whole.z * 0.5f, whole.x, whole.z), y, y + High), null, true);
                float left = Mathf.Max(a, from + Wall), right = Mathf.Min(z, to - Wall);
                float seen = right - left;
                if (seen < 0.05f)
                    return;
                int fours = Mathf.FloorToInt((seen + 0.3f) / 4f), rest = Mathf.RoundToInt(seen - fours * 4f);
                var pieces = new List<int>();
                for (int i = 0; i < fours; i++)
                    pieces.Add(4);
                for (; rest >= 2; rest -= 2)
                    pieces.Add(2);
                if (rest == 1 || pieces.Count == 0)
                    pieces.Add(1);
                // the short ones not always at the same end
                if (random.Next(2) == 0)
                    pieces.Reverse();
                float scale = seen / pieces.Sum(), at = left;
                for (int i = 0; i < pieces.Count; i++)
                {
                    float width = pieces[i] * scale;
                    bool window = pieces[i] == 4 && Windows(b, floor) && random.NextDouble() < (floor == 0 ? 0.55 : 0.75);
                    string piece = $"Wall_{b.Wall}_{(window ? "Window" : "Solid")}_{pieces[i]}";
                    Put(IndustrialKit.Find(piece, width, Wall, High), Point(at + width * 0.5f, y), Yaw(side), parent, Name(at + width * 0.5f), store, true);
                    at += width;
                }
            }

            var doors = b.Doors.Where(d => floor == 0 && d.Side == side).OrderBy(d => d.At).ToArray();
            float start = from;
            foreach (Layout.Opening d in doors)
            {
                Stretch(start, d.At - d.Width * 0.5f);
                start = d.At + d.Width * 0.5f;
                BuildDoor(b, d, Point, Size, parent, Name(d.At), store);
            }
            Stretch(start, to);
            Dress(b, side, floor, from, to, doors, Point, parent, store);
        }

        static bool Windows(Layout.Building b, int floor) => b.Id != "cold_store" && b.Id != "press_shed" && (b.Id != "ore_bunker" && b.Id != "switchgear" || floor > 0);

        static void BuildDoor(Layout.Building b, Layout.Opening d, System.Func<float, float, Vector3> point, System.Func<float, float, float, Vector3> size, Transform parent, string name, string store)
        {
            // 2.6 m clear for a door, 3.4 m for a gate, the rest above is wall
            float clear = d.Width <= 3f ? 2.6f : 3.4f;
            Solid($"Lintel {b.Id}", point(d.At, (clear + High) * 0.5f), size(d.Width, High - clear, Wall));
            string piece = $"Wall_{b.Wall}_Door";
            int near = new[] { 2, 3, 4, 5, 6 }.OrderBy(w => Mathf.Abs(Mathf.Log(w / d.Width))).First();
            if (IndustrialKit.Has($"{piece}_{near}"))
                Put(IndustrialKit.Find($"{piece}_{near}", d.Width, Wall, High), point(d.At, 0f), Yaw(d.Side), parent, name, store, true);
            else
                Put(IndustrialKit.Find($"{piece}_{near}", d.Width, Wall, High - clear), point(d.At, clear), Yaw(d.Side), parent, name, store, true);
        }

        static void Corners(Layout.Building b, Transform[] own)
        {
            Rect f = b.Footprint;
            for (int floor = 0; floor < b.Storeys; floor++)
                foreach (float x in new[] { f.xMin + Wall * 0.5f, f.xMax - Wall * 0.5f })
                    foreach (float z in new[] { f.yMin + Wall * 0.5f, f.yMax - Wall * 0.5f })
                    {
                        // the post on the camera's side goes with the south wall
                        bool south = z < f.center.y;
                        Transform parent = own[floor].Find(south ? "Wall_S" : x < f.center.x ? "Wall_W" : "Wall_N");
                        Put(IndustrialKit.Find("Wall_Corner_" + b.Wall, Wall, Wall, High), new Vector3(x, floor * High, z), 0f, parent, "Wall " + Field(b.Footprint, x, z), "Ind_Buildings_L" + floor, true);
                    }
        }

        // Pipes, vents, cable trays, posters and lamps on the outside, 5 to 7 m apart, a meter away from every door.
        static readonly (string piece, float height)[] dressing =
        {
            ("Wall_Pipe", 0f), ("Wall_Vent", 2.3f), ("Wall_Duct", 1.9f), ("Wall_CableTray", 2.9f), ("Wall_Poster", 1.2f), ("Wall_Lamp", 2.8f),
        };

        static void Dress(Layout.Building b, DoorSide side, int floor, float from, float to, Layout.Opening[] doors, System.Func<float, float, Vector3> point, Transform parent, string store)
        {
            int last = -1;
            Vector2 outward = Direction(side);
            for (float at = from + 1.8f + (float)random.NextDouble() * 2f; at < to - 1.6f; at += 5f + (float)random.NextDouble() * 2f)
            {
                int pick = random.Next(dressing.Length);
                if (pick == last)
                    pick = (pick + 1) % dressing.Length;
                last = pick;
                (string piece, float height) = dressing[pick];
                if (doors.Any(d => Mathf.Abs(d.At - at) < d.Width * 0.5f + 2f) || floor > 0 && piece == "Wall_Poster" || !IndustrialKit.Has(piece))
                    continue;
                Vector3 size = IndustrialKit.Size(piece);
                IndustrialKit.Model model = IndustrialKit.Load(piece) ?? IndustrialKit.Find(piece, size.x, size.z).Model;
                Bounds seen = model.Seen;
                // the back of the piece touches the wall, whatever its origin is
                float top = Mathf.Min(height, High - 0.05f - seen.size.y);
                Vector3 wall = point(at, floor * High + Mathf.Max(0f, top)) + new Vector3(outward.x, 0f, outward.y) * (Wall * 0.5f - 0.01f);
                Matrix4x4 place = Matrix4x4.TRS(wall, Quaternion.Euler(0f, Yaw(side), 0f), Vector3.one) *
                                  Matrix4x4.Translate(new Vector3(-seen.center.x, -seen.min.y, -seen.min.z));
                Vector3 p = point(at, 0f);
                IndustrialSpace.Add(IndustrialSpace.Of(piece, model, place), null, true);
                // a pipe down to the ground is in the way, a lamp over the head is not
                if (floor == 0 && top < 1.5f && seen.size.z > 0.12f)
                {
                    GameObject solid = Solid(piece, place.MultiplyPoint3x4(seen.center), seen.size);
                    solid.transform.rotation = Quaternion.Euler(0f, Yaw(side), 0f);
                }
                IndustrialChunkMerger.AddModel(model, place, parent, "Wall " + Field(b.Footprint, p.x, p.z), store, true, true);
            }
        }

        // ----- decks and rails -----

        static void Decks(Layout.Building b, System.Func<Vector2, Transform[]> levelsAt)
        {
            for (int floor = 1; floor < 3; floor++)
            {
                Rect inner = b == Layout.Catwalk ? b.Footprint : Shrink(b.Footprint, Wall * 0.5f);
                Rect[] plates = b.Plates.Where(p => p.Floor == floor).Select(p => Clip(p.Area, inner)).ToArray();
                if (plates.Length == 0)
                    continue;
                Layout.Stair[] stairs = b.Stairs.Where(s => s.From == floor - 1).ToArray();
                float[] xs = Cuts(plates.SelectMany(p => new[] { p.xMin, p.xMax }).Concat(stairs.SelectMany(s => new[] { s.Area.xMin, s.Area.xMax })));
                float[] zs = Cuts(plates.SelectMany(p => new[] { p.yMin, p.yMax }).Concat(stairs.SelectMany(s => new[] { s.Area.yMin, s.Area.yMax })));
                bool Filled(int i, int j)
                {
                    if (i < 0 || j < 0 || i >= xs.Length - 1 || j >= zs.Length - 1)
                        return false;
                    var c = new Vector2((xs[i] + xs[i + 1]) * 0.5f, (zs[j] + zs[j + 1]) * 0.5f);
                    return plates.Any(p => p.Contains(c)) && !stairs.Any(s => s.Area.Contains(c));
                }

                // join the cells of a row, then equal rows: few big plates
                var done = new bool[xs.Length, zs.Length];
                for (int j = 0; j < zs.Length - 1; j++)
                    for (int i = 0; i < xs.Length - 1; i++)
                    {
                        if (!Filled(i, j) || done[i, j])
                            continue;
                        int i2 = i, j2 = j;
                        while (Filled(i2 + 1, j) && !done[i2 + 1, j])
                            i2++;
                        while (Enumerable.Range(i, i2 - i + 1).All(k => Filled(k, j2 + 1) && !done[k, j2 + 1]))
                            j2++;
                        for (int k = i; k <= i2; k++)
                            for (int l = j; l <= j2; l++)
                                done[k, l] = true;
                        Deck(b, floor, Rect.MinMaxRect(xs[i], zs[j], xs[i2 + 1], zs[j2 + 1]), levelsAt);
                    }

                // a rail wherever a filled cell meets an open one inside of the building, except at the mouth of a stair
                Rect room = b == Layout.Catwalk ? Shrink(b.Footprint, -5f) : Shrink(b.Footprint, Wall + 0.1f);
                for (int i = 0; i < xs.Length - 1; i++)
                    for (int j = 0; j < zs.Length - 1; j++)
                    {
                        if (!Filled(i, j))
                            continue;
                        // a strip between a stair and the wall is no way to walk
                        bool thinX = xs[i + 1] - xs[i] < 0.7f && !Filled(i - 1, j) && !Filled(i + 1, j);
                        bool thinZ = zs[j + 1] - zs[j] < 0.7f && !Filled(i, j - 1) && !Filled(i, j + 1);
                        if (!thinX && !Filled(i + 1, j))
                            Rail(b, floor, new Vector2(xs[i + 1], zs[j]), new Vector2(xs[i + 1], zs[j + 1]), DoorSide.West, room, stairs, levelsAt);
                        if (!thinX && !Filled(i - 1, j))
                            Rail(b, floor, new Vector2(xs[i], zs[j]), new Vector2(xs[i], zs[j + 1]), DoorSide.East, room, stairs, levelsAt);
                        if (!thinZ && !Filled(i, j + 1))
                            Rail(b, floor, new Vector2(xs[i], zs[j + 1]), new Vector2(xs[i + 1], zs[j + 1]), DoorSide.South, room, stairs, levelsAt);
                        if (!thinZ && !Filled(i, j - 1))
                            Rail(b, floor, new Vector2(xs[i], zs[j]), new Vector2(xs[i + 1], zs[j]), DoorSide.North, room, stairs, levelsAt);
                    }
            }
        }

        static float[] Cuts(IEnumerable<float> values)
        {
            var cuts = new List<float>();
            foreach (float v in values.OrderBy(v => v))
                if (cuts.Count == 0 || v - cuts[cuts.Count - 1] > 0.02f)
                    cuts.Add(v);
            return cuts.ToArray();
        }

        static bool Grated(Layout.Building b) => b.Id != "admin" && b.Id != "social_block" && b.Id != "signal_box" && b.Id != "foreman_tower";

        static void Deck(Layout.Building b, int floor, Rect area, System.Func<Vector2, Transform[]> levelsAt)
        {
            float top = floor * High;
            Floor(floors, "Deck_L" + floor, new Vector3(area.center.x, top - DeckThick * 0.5f, area.center.y), new Vector3(area.width, DeckThick, area.height));

            if (!Grated(b))
                IndustrialGround.UpperFloor(levelsAt(area.center)[floor], area, top, b.Id);

            // tiles of about 4 m; narrow strips take the 2 m tile
            int nx = Mathf.Max(1, Mathf.RoundToInt(area.width / 4f)), nz = Mathf.Max(1, Mathf.RoundToInt(area.height / 4f));
            float w = area.width / nx, d = area.height / nz;
            string kind = Grated(b) ? "Deck_Grate_" : "Deck_Concrete_";
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    var at = new Vector2(area.xMin + (x + 0.5f) * w, area.yMin + (z + 0.5f) * d);
                    Transform parent = levelsAt(at)[floor];
                    string piece = b == Layout.Catwalk && Mathf.Min(w, d) > 2.8f && IndustrialKit.Has("Catwalk_4") ? "Catwalk_4" : kind + (Mathf.Min(w, d) < 2.8f ? "2x2" : "4x4");
                    IndustrialKit.Model model = Tile(piece, w, d, out bool turned, out Vector3 scale);
                    // the top of the tile's walking surface goes exactly onto the floor's height
                    Matrix4x4 place = Matrix4x4.TRS(new Vector3(at.x, top, at.y), Quaternion.Euler(0f, turned ? 90f : 0f, 0f), scale) *
                                      Matrix4x4.Translate(new Vector3(-model.Foot.center.x, -TopOf(model), -model.Foot.center.z));
                    IndustrialChunkMerger.AddModel(model, place, parent, "Deck " + Field(b.Footprint, at.x, at.y), "Ind_Buildings_L" + floor, true, true);
                }
        }

        // a deck tile stretched to fit exactly, there must be no gaps to look through
        static IndustrialKit.Model Tile(string piece, float w, float d, out bool turned, out Vector3 scale)
        {
            IndustrialKit.Model model = IndustrialKit.Load(piece);
            turned = false;
            scale = Vector3.one;
            if (model == null)
                return IndustrialKit.Find(piece, w, d, DeckThick).Model;
            Vector3 own = model.Foot.size;
            turned = Mathf.Abs(Mathf.Log(d / own.x)) + Mathf.Abs(Mathf.Log(w / own.z)) + 0.01f < Mathf.Abs(Mathf.Log(w / own.x)) + Mathf.Abs(Mathf.Log(d / own.z));
            scale = turned ? new Vector3(d / own.x, 1f, w / own.z) : new Vector3(w / own.x, 1f, d / own.z);
            return model;
        }

        // Kit decks have their walking surface on 0 (bolts may stick out a little), stand-ins on their upper side.
        static float TopOf(IndustrialKit.Model model) => model.StandIn || model.Seen.max.y < -0.02f || model.Seen.max.y > 0.12f ? model.Seen.max.y : 0f;

        static void Rail(Layout.Building b, int floor, Vector2 a, Vector2 z, DoorSide inward, Rect room, Layout.Stair[] stairs, System.Func<Vector2, Transform[]> levelsAt)
        {
            Vector2 middle = (a + z) * 0.5f, into = Direction(inward);
            float length = Vector2.Distance(a, z);
            if (!room.Contains(middle) || length < 0.1f)
                return;
            // the mouth: the upper edge of a stair, seen from the plate (inward is the way up)
            foreach (Layout.Stair s in stairs)
                if (s.Up == inward && Mathf.Abs(Vector2.Dot(s.Area.center + Direction(s.Up) * 3.5f - middle, into)) < 0.1f && Between(s, middle))
                    return;

            float top = floor * High;
            Vector2 at = middle + into * 0.07f;
            bool alongX = Mathf.Abs(a.x - z.x) > 0.01f;
            Solid("Rail " + b.Id, new Vector3(at.x, top + RailHigh * 0.5f, at.y), alongX ? new Vector3(length, RailHigh, 0.1f) : new Vector3(0.1f, RailHigh, length));
            Transform parent = levelsAt(middle)[floor];
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
            float step = length / count;
            Vector2 along = (z - a) / length;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = a + along * (i + 0.5f) * step + into * 0.07f;
                IndustrialSpace.Add(IndustrialSpace.Of("rail", alongX ? new Rect(p.x - step * 0.5f, p.y - 0.06f, step, 0.12f) : new Rect(p.x - 0.06f, p.y - step * 0.5f, 0.12f, step), top, top + RailHigh), null, true);
                Put(IndustrialKit.Find(step < 1.4f ? "Rail_1" : "Rail_2", step, 0.1f, RailHigh), new Vector3(p.x, top, p.y), Yaw(inward) + 180f, parent, "Rail " + Field(b.Footprint, p.x, p.y), "Ind_Buildings_L" + floor, true, false);
            }
        }

        static bool Between(Layout.Stair s, Vector2 p) => s.Up == DoorSide.North || s.Up == DoorSide.South
            ? p.x > s.Area.xMin - 0.05f && p.x < s.Area.xMax + 0.05f : p.y > s.Area.yMin - 0.05f && p.y < s.Area.yMax + 0.05f;

        // ----- stairs -----

        // A solid wedge from floor to floor: its top is the ramp people walk on, nobody gets below it. The cheeks on both
        // sides keep them on it.
        static void BuildStair(Layout.Building b, Layout.Stair s, Transform level)
        {
            const float length = 7f, width = 2.4f, cheek = 0.1f;
            float y = s.From * High;
            IndustrialSpace.Add(IndustrialSpace.Of("stair " + b.Id, s.Area, y, y + High), null, true);
            var go = new GameObject("Deck_Ramp");
            go.transform.SetParent(floors, false);
            go.transform.SetPositionAndRotation(new Vector3(s.Area.center.x, y, s.Area.center.y), Quaternion.Euler(0f, Yaw(s.Up), 0f));
            Convex(go, Wedge(-width * 0.5f, width * 0.5f, -length * 0.5f, length * 0.5f, 0f, High));

            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (width - cheek) * 0.5f;
                var wall = new GameObject("Stair Cheek");
                wall.transform.SetParent(solids, false);
                wall.transform.SetPositionAndRotation(go.transform.position, go.transform.rotation);
                Convex(wall, Slanted(x - cheek * 0.5f, x + cheek * 0.5f, -length * 0.5f, length * 0.5f, High, RailHigh));
            }

            // the ground below the high half of the wedge
            Vector2 up = Direction(s.Up);
            Vector2 high = s.Area.center + up * 1.7f;
            NoGround(Mathf.Abs(up.x) > 0.5f ? new Rect(high.x - 1.8f, high.y - 1.2f, 3.6f, 2.4f) : new Rect(high.x - 1.2f, high.y - 1.8f, 2.4f, 3.6f), y);

            string piece = Grated(b) ? "Stair_Steel" : "Stair_Concrete", store = "Ind_Buildings_L" + s.From, name = "Stair " + Field(b.Footprint, s.Area.center.x, s.Area.center.y);
            IndustrialKit.Model model = IndustrialKit.Load(piece);
            if (model != null)
            {
                Matrix4x4 at = Matrix4x4.TRS(go.transform.position, go.transform.rotation, Vector3.one) *
                               Matrix4x4.Translate(new Vector3(-model.Seen.center.x, -model.Seen.min.y, 0f));
                IndustrialChunkMerger.AddModel(model, at, level, name, store, true, true);
                return;
            }

            IndustrialKit.Find(piece, width, length, High);
            Color steel = IndustrialGround.Hex(Grated(b) ? 0x5A6468 : 0x77746A);
            const int steps = 14;
            for (int i = 0; i < steps; i++)
            {
                float h = High / steps * (i + 0.75f);
                IndustrialChunkMerger.Add(level, name, store, true, true, Cube, 0, IndustrialKit.Tint(i % 2 == 0 ? steel : steel * 0.86f),
                    go.transform.localToWorldMatrix * Matrix4x4.TRS(new Vector3(0f, h * 0.5f, -length * 0.5f + length / steps * (i + 0.5f)), Quaternion.identity, new Vector3(width - 0.2f, h, length / steps)));
            }
        }

        // A slope up to a low top (the ends of a belt), climbing along yaw. Only the player uses it, the NavMesh goes around.
        public static void Ramp(Vector3 middle, float yaw, float width, float length, float high)
        {
            var go = new GameObject("Belt Ramp");
            go.transform.SetParent(solids, false);
            go.transform.SetPositionAndRotation(middle, Quaternion.Euler(0f, yaw, 0f));
            Convex(go, Wedge(-width * 0.5f, width * 0.5f, -length * 0.5f, length * 0.5f, 0f, high));
        }

        static void Convex(GameObject go, Vector3[] corners)
        {
            // eight corners in the order of a box: bottom four, top four
            var mesh = new Mesh { name = go.name, vertices = corners };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            IndustrialChunkMerger.Store(mesh, "Ind_Pieces");
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
        }

        // From the ground up to the slope. The low end keeps a finger's height, so the hull stays a body.
        static Vector3[] Wedge(float x0, float x1, float z0, float z1, float low, float high) => new[]
        {
            new Vector3(x0, -0.05f, z0), new Vector3(x0, -0.05f, z1), new Vector3(x1, -0.05f, z1), new Vector3(x1, -0.05f, z0),
            new Vector3(x0, low, z0), new Vector3(x0, high, z1), new Vector3(x1, high, z1), new Vector3(x1, low, z0),
        };

        static Vector3[] Slanted(float x0, float x1, float z0, float z1, float high, float rail) => new[]
        {
            new Vector3(x0, 0f, z0), new Vector3(x0, high, z1), new Vector3(x1, high, z1), new Vector3(x1, 0f, z0),
            new Vector3(x0, rail, z0), new Vector3(x0, high + rail, z1), new Vector3(x1, high + rail, z1), new Vector3(x1, rail, z0),
        };

        // ----- posts and roof -----

        // steel posts below the open edges of the galleries, every 8 m, never in a lane, a door or another thing
        static void Posts(Layout.Building b, Transform[] own)
        {
            for (int floor = 1; floor < b.Storeys; floor++)
            {
                // a floor that covers the whole building rests on its walls
                float covered = b.Plates.Where(p => p.Floor == floor).Sum(p => p.Area.width * p.Area.height);
                if (covered > b.Footprint.width * b.Footprint.height * 0.9f)
                    continue;
                foreach (Layout.Plate plate in b.Plates.Where(p => p.Floor == floor))
                    PostsAlong(b, plate.Area, floor, own[floor - 1]);
            }
        }

        static void PostsAlong(Layout.Building b, Rect plate, int floor, Transform level)
        {
            Rect inner = Shrink(b.Footprint, b == Layout.Catwalk ? -1f : 1.5f);
            // room to walk between a post and the machine in front of the gallery
            float edge = b == Layout.Catwalk ? 0.35f : 0.75f;
            void Row(Vector2 from, Vector2 to)
            {
                float length = Vector2.Distance(from, to);
                int count = Mathf.Max(1, Mathf.FloorToInt(length / 8f));
                for (int i = 0; i <= count; i++)
                    // the planned place, else a bit further along
                    foreach (float shift in new[] { 0f, 1.2f, -1.2f, 2.4f, -2.4f })
                    {
                        float d = Mathf.Clamp(length * i / count + shift, 0.5f, length - 0.5f);
                        Vector2 p = Vector2.Lerp(from, to, d / length);
                        if (!inner.Contains(p) || !IndustrialDresser.IsFree(p, 0.5f, floor - 1))
                            continue;
                        IndustrialDresser.Occupy(p, 0.4f, floor - 1);
                        Vector3 at = new Vector3(p.x, (floor - 1) * High, p.y);
                        Put(IndustrialKit.Find("Gallery_Post", 0.4f, 0.4f, High - DeckThick), at, 0f, level, "Post " + Field(b.Footprint, p.x, p.y), "Ind_Buildings_L" + (floor - 1), true);
                        IndustrialSpace.Add(IndustrialSpace.Of("post " + b.Id, new Rect(p.x - 0.22f, p.y - 0.22f, 0.44f, 0.44f), at.y, at.y + High - DeckThick), null, true);
                        Solid("Post " + b.Id, at + Vector3.up * (High - DeckThick) * 0.5f, new Vector3(0.4f, High - DeckThick, 0.4f));
                        break;
                    }
            }

            Row(new Vector2(plate.xMin + edge, plate.yMin + edge), new Vector2(plate.xMin + edge, plate.yMax - edge));
            Row(new Vector2(plate.xMax - edge, plate.yMin + edge), new Vector2(plate.xMax - edge, plate.yMax - edge));
            Row(new Vector2(plate.xMin + edge, plate.yMin + edge), new Vector2(plate.xMax - edge, plate.yMin + edge));
            Row(new Vector2(plate.xMin + edge, plate.yMax - edge), new Vector2(plate.xMax - edge, plate.yMax - edge));
        }

        static void Roof(Layout.Building b, Transform roof)
        {
            Rect f = b.Footprint;
            float y = b.Storeys * High;
            string kind = b.Id == "assembly" || b.Id == "rolling_mill" ? "Roof_Saw_8x8" : b.Wall == IndustrialWall.Metal || b.Id == "foundry_hall" || b.Id == "turbine_hall" ? "Roof_Metal_8x8" : "Roof_Flat_8x8";
            float thick = kind == "Roof_Flat_8x8" ? 0.4f : kind == "Roof_Metal_8x8" ? 0.7f : 1.2f;
            int nx = Mathf.Max(1, Mathf.RoundToInt(f.width / 8f)), nz = Mathf.Max(1, Mathf.RoundToInt(f.height / 8f));
            float w = f.width / nx, d = f.height / nz;
            string NameAt(float x, float z) =>
                $"Deco_Roof {Mathf.Clamp(Mathf.FloorToInt((x - f.xMin) / w), 0, nx - 1)} {Mathf.Clamp(Mathf.FloorToInt((z - f.yMin) / d), 0, nz - 1)}";
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    var at = new Vector3(f.xMin + (x + 0.5f) * w, y, f.yMin + (z + 0.5f) * d);
                    IndustrialKit.Model model = IndustrialKit.Load(kind);
                    if (model == null)
                        Put(IndustrialKit.Find(kind, w, d, thick), at, 0f, roof, NameAt(at.x, at.z), "Ind_Buildings_Roof", true);
                    else
                        IndustrialChunkMerger.AddModel(model, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(w / model.Foot.size.x, 1f, d / model.Foot.size.z)) *
                            Matrix4x4.Translate(new Vector3(-model.Foot.center.x, -Mathf.Min(0f, model.Seen.min.y), -model.Foot.center.z)), roof, NameAt(at.x, at.z), "Ind_Buildings_Roof", true, true);
                }

            foreach (DoorSide side in new[] { DoorSide.North, DoorSide.East, DoorSide.South, DoorSide.West })
            {
                bool alongX = side == DoorSide.North || side == DoorSide.South;
                float length = alongX ? f.width : f.height;
                int count = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
                for (int i = 0; i < count; i++)
                {
                    float along = (alongX ? f.xMin : f.yMin) + (i + 0.5f) * length / count;
                    Vector3 at = side == DoorSide.North ? new Vector3(along, y, f.yMax - 0.2f) : side == DoorSide.South ? new Vector3(along, y, f.yMin + 0.2f)
                        : side == DoorSide.East ? new Vector3(f.xMax - 0.2f, y, along) : new Vector3(f.xMin + 0.2f, y, along);
                    Put(IndustrialKit.Find($"Wall_{b.Wall}_Parapet_4", length / count, Wall, 1.5f), at, Yaw(side), roof, NameAt(at.x, at.z), "Ind_Buildings_Roof", true);
                }
            }
        }

        // ----- the broken cooling tower -----

        // A ring of boxes with the way in on the east side. Whoever is inside sees the whole tower fade.
        public static void AssembleTower(Layout.Building b, Transform parent)
        {
            const float outer = 8f, thick = 0.6f, high = 9f;
            const int parts = 36;
            Transform root = NewLevels(b.Id, 1, parent, out Transform[] own);
            Vector2 c = b.Footprint.center;
            float half = b.Doors[0].Width * 0.5f, middle = outer - thick * 0.5f, wide = 2f * Mathf.PI * outer / parts + 0.05f;
            IndustrialKit.Model model = IndustrialKit.Load("Cooling_Tower_Broken");
            for (int i = 0; i < parts; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / parts;
                var at = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * middle;
                if (at.x > 0f && Mathf.Abs(at.y) < half + wide * 0.45f)
                    continue;
                float yaw = 90f - angle * Mathf.Rad2Deg;
                GameObject box = Solid("Tower Wall", new Vector3(c.x + at.x, high * 0.5f, c.y + at.y), new Vector3(wide, high, thick));
                box.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (model != null)
                    continue;
                float broken = 6f + 3f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                IndustrialChunkMerger.Add(own[0], "Tower", "Ind_Buildings_L0", true, true, Cube, 0, IndustrialKit.Tint(IndustrialGround.Hex(i % 3 == 0 ? 0x6C6A62 : 0x77746A)),
                    Matrix4x4.TRS(new Vector3(c.x + at.x, broken * 0.5f, c.y + at.y), Quaternion.Euler(0f, yaw, 0f), new Vector3(wide, broken, thick)));
            }
            // the posts of the way in close the gap to exactly the width of the layout
            foreach (float side in new[] { -1f, 1f })
                Solid("Tower Wall", new Vector3(c.x + middle - 0.2f, high * 0.5f, c.y + side * (half + 0.3f)), new Vector3(1f, high, 0.6f));

            if (model != null)
                IndustrialChunkMerger.AddModel(model, Matrix4x4.Translate(new Vector3(c.x - (model.Foot.center.x), -model.Seen.min.y, c.y - model.Foot.center.z)), own[0], "Tower", "Ind_Buildings_L0", true, true);
            else
                IndustrialKit.Find("Cooling_Tower_Broken", 16f, 16f, high);
        }

        // ----- helpers -----

        public static Mesh Cube => Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        static Rect Shrink(Rect r, float by) => Rect.MinMaxRect(r.xMin + by, r.yMin + by, r.xMax - by, r.yMax - by);

        static Rect Clip(Rect r, Rect to) => Rect.MinMaxRect(Mathf.Max(r.xMin, to.xMin), Mathf.Max(r.yMin, to.yMin), Mathf.Min(r.xMax, to.xMax), Mathf.Min(r.yMax, to.yMax));
    }
}
