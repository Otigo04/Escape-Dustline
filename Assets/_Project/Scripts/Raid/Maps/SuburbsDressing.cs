using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public readonly struct PropSpot
    {
        public readonly string Piece;
        public readonly Vector3 Position;
        public readonly float Yaw;

        public PropSpot(string piece, Vector3 position, float yaw)
        {
            Piece = piece;
            Position = position;
            Yaw = yaw;
        }
    }

    public readonly struct LifeSpot
    {
        public readonly string Kind;
        public readonly Vector3 Position;

        public LifeSpot(string kind, Vector3 position)
        {
            Kind = kind;
            Position = position;
        }
    }

    // Everything small that makes Tungelheim look lived in: fences and hedges around the gardens, garden things,
    // street lamps, parked and wrecked cars, benches, the playground, sheds in the allotments, fire barrels at the
    // squad posts, trees. Worked out from the layout and a seed, so the same seed always gives the same village.
    // Nothing lands on a road, in a house, in front of a door or next to a container, exit, squad post or the start.
    public static class SuburbsDressing
    {
        public const int Seed = 1312;
        const float Margin = 2f;
        const float CorridorLength = 8f;
        const float CorridorHalfWidth = 1.5f;
        const float KeepClear = 1.5f;

        static readonly string[] Cars = { "Car_Kombi", "Car_Small", "Car_Van", "Wreck_Kombi", "Wreck_Van", "Wreck_Burned", "Wreck_Flipped", "Wreck_Pickup" };
        static readonly string[] GardenThings =
        {
            "Tree_Leaf", "Bush", "Bush", "Clothesline_Colorful", "Gnome", "Bicycle", "VegBed", "TrashBin", "Gnome_Green", "Gnome_Fallen",
            "BirdFeeder", "Toys_Pile", "Couch_Outdoor", "Planter_Overgrown", "Bike_KidsFallen", "Fridge_Dumped",
        };
        static readonly string[] Graffiti = { "Graffiti_Tag", "Graffiti_Face", "Graffiti_Poster" };
        static readonly string[] PlotFence = { "Fence_Wood", "Hedge", "Fence_Wood", "Fence_Wire" };

        sealed class Village
        {
            public readonly System.Random Random;
            public readonly List<PropSpot> Spots = new List<PropSpot>();
            readonly List<(Vector3 position, float radius)> taken = new List<(Vector3, float)>();

            public Village(int seed) => Random = new System.Random(seed);

            public float Range(float a, float b) => a + (float)Random.NextDouble() * (b - a);
            public T Pick<T>(T[] options) => options[Random.Next(options.Length)];

            // Places the piece if the spot is free, keeping `radius` around it for later pieces (0 = do not reserve).
            public void Reserve(Vector3 p, float radius) => taken.Add((p, radius));

            // a piece placed by hand where the rules would say no (at the fence, in the gate), still reserving its room
            public void Force(string piece, Vector3 p, float yaw, float radius)
            {
                Spots.Add(new PropSpot(piece, p, yaw));
                taken.Add((p, radius));
            }

            public bool TryAdd(string piece, Vector3 p, float yaw, float radius, float gap = 0.3f, bool onRoad = false)
            {
                if (!IsFree(p, radius, onRoad, SuburbsKit.IsStreetEdge(piece)))
                    return false;
                // a street-edge piece on a raised sidewalk stands on its top
                if (SuburbsLayout.OnSidewalk(new Vector2(p.x, p.z)))
                    p.y = SuburbsLayout.Road.SidewalkTop;
                foreach (var (q, r) in taken)
                    if ((Flat(p) - Flat(q)).sqrMagnitude < (radius + r + gap) * (radius + r + gap))
                        return false;

                Spots.Add(new PropSpot(piece, p, yaw));
                if (radius > 0f)
                    taken.Add((p, radius));
                return true;
            }
        }

        public static List<PropSpot> Generate(int seed = Seed)
        {
            var village = new Village(seed);
            FenceLine(village);
            Breaches(village);
            GatePost(village);
            Vignettes(village);
            Fences(village);
            Mailboxes(village);
            Lamps(village);
            EndCaps(village);
            Square(village);
            Camps(village);
            Junk(village);
            Parking(village);
            StreetCars(village);
            Park(village);
            Allotments(village);
            Barrels(village);
            Roadblocks(village);
            IdleTruckSpot(village);
            Laundry(village);
            Gardens(village);
            Walls(village);
            Trees(village);
            return village.Spots;
        }

        // ----- the rules -----

        // True if a piece of the given radius can stand here.
        public static bool IsFree(Vector3 p, float radius) => IsFree(p, radius, false, false);

        // True if this piece can stand here: street-edge pieces (lamps, poles, bins, mailboxes) may stand in the outer
        // band of a sidewalk, everything else keeps off sidewalks as off the carriageway.
        public static bool IsFree(string piece, Vector3 p, float radius) => IsFree(p, radius, false, SuburbsKit.IsStreetEdge(piece));

        // onRoad: the roads do not count (cars stuck in a lane)
        static bool IsFree(Vector3 p, float radius, bool onRoad, bool streetEdge)
        {
            float limit = SuburbsLayout.Half - Margin - radius;
            if (Mathf.Abs(p.x) > limit || Mathf.Abs(p.z) > limit)
                return false;

            var flat = new Vector2(p.x, p.z);
            if (!onRoad)
            {
                foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                    if (road.Blocks(flat, radius, streetEdge))
                        return false;
                if (RoadEnds.InTurningCircle(SuburbsLayout.Roads, flat))
                    return false;
            }

            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
            {
                if (Grow(b.Footprint, radius).Contains(flat))
                    return false;
                if (b.Enterable && InCorridor(b.DoorPoint, b.Front, p, radius))
                    return false;
            }

            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
            {
                if (plot.InsideHouse(p, radius))
                    return false;
                foreach (Vector3 door in plot.Doors)
                    if (InCorridor(door, plot.Front, p, radius))
                        return false;
            }

            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
                if (Grow(b.Area, radius).Contains(flat))
                    return false;

            float clear = KeepClear + radius;
            if (Near(p, SuburbsLayout.PlayerStart, clear))
                return false;
            foreach (var e in SuburbsLayout.Extractions)
                if (Near(p, e.Position, clear))
                    return false;
            foreach (var s in SuburbsLayout.Squads)
            {
                if (Near(p, s.Position, clear))
                    return false;
                // nothing on a patrol's round, it would walk into it forever
                foreach (Vector3 w in s.Waypoints)
                    if (Near(p, w, clear + 1f))
                        return false;
            }
            foreach (var c in SuburbsLayout.Containers)
                if (Near(p, new Vector3(c.X, 0f, c.Z), clear))
                    return false;
            // the props placed by hand (cover, camps, roadblocks), with or without a variant
            foreach (SuburbsLayout.Prop prop in SuburbsLayout.Props)
                if (Near(p, prop.Position, clear + SuburbsKit.Props[prop.Piece].Radius))
                    return false;

            return true;
        }

        static bool InCorridor(Vector3 door, Vector3 front, Vector3 p, float radius)
        {
            Vector3 d = Flat(p) - Flat(door);
            float along = Vector3.Dot(d, front);
            float side = Vector3.Cross(front, d).y;
            return along > -0.5f - radius && along < CorridorLength + radius && Mathf.Abs(side) < CorridorHalfWidth + radius;
        }

        static bool Near(Vector3 a, Vector3 b, float distance) => (Flat(a) - Flat(b)).sqrMagnitude < distance * distance;
        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static float YawOf(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;

        static bool InAnyPatch(Vector3 p, float by)
        {
            foreach (SuburbsLayout.Patch patch in SuburbsLayout.Patches)
                if (Grow(patch.Area, by).Contains(new Vector2(p.x, p.z)))
                    return true;
            return false;
        }

        // ----- the parts -----

        // the wire fence in front of Sunset Heights: the blocker keeps people out, these pieces show it
        static void FenceLine(Village v)
        {
            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
            {
                if (!b.Id.StartsWith("fence"))
                    continue;
                // 2 m pieces, squeezed a little so they run from post to post (the blocker is invisible)
                int count = Mathf.Max(1, Mathf.CeilToInt(b.Area.width / 2f - 0.01f));
                float step = b.Area.width / count;
                for (int i = 0; i < count; i++)
                    v.Spots.Add(new PropSpot("Fence_Wire", new Vector3(b.Area.xMin + step * (i + 0.5f), 0f, b.Area.center.y), 0f));
            }
        }

        // torn wire at each breach: the ends bent outwards, the gap itself stays free to walk through
        static void Breaches(Village v)
        {
            foreach (SuburbsLayout.FenceOpening o in SuburbsLayout.FenceOpenings)
            {
                if (o.Gate)
                    continue;
                v.Force("Fence_Wire", new Vector3(o.XMin - 0.3f, 0f, SuburbsLayout.FenceZ - 0.7f), 38f, 0.6f);
                v.Force("Fence_Wire", new Vector3(o.XMax + 0.3f, 0f, SuburbsLayout.FenceZ - 0.7f), -42f, 0.6f);
            }
        }

        // the main gate: barricades on both sides of the approach and a guard post (a shed) by the road;
        // the wrecked van in the gate itself is in OnRoads
        static void GatePost(Village v)
        {
            SuburbsLayout.FenceOpening gate = System.Array.Find(SuburbsLayout.FenceOpenings, o => o.Gate);
            float z = SuburbsLayout.FenceZ;
            v.TryAdd("Roadblock", new Vector3(gate.XMin - 3f, 0f, z - 1.7f), -25f, 1f);
            v.TryAdd("Roadblock", new Vector3(gate.XMax + 3f, 0f, z - 1.7f), 25f, 1f);
            v.TryAdd("Shed", new Vector3(gate.XMax + 4.5f, 0f, z - 4f), 270f, 1.5f);
            v.TryAdd("Sandbags", new Vector3(gate.XMax + 1.6f, 0f, z - 1.3f), 0f, 1.2f);
            v.TryAdd("Lantern_Post", new Vector3(gate.XMax + 2.6f, 0f, z - 6.4f), 270f, 0.4f);
            v.TryAdd("Board_Graffiti", new Vector3(gate.XMin - 2.6f, 0f, z - 4.2f), 160f, 1.1f);
            v.TryAdd("Cones", new Vector3(gate.XMin - 0.8f, 0f, z - 2.4f), 30f, 0.4f);
        }

        // what lies around the dead of SuburbsLayout.Bodies (the body itself is a piece of its own when the kit has it)
        static void Vignettes(Village v)
        {
            // the bodies themselves are built by the builder (SuburbsLayout.Bodies); keep their room
            foreach (var (x, z, _) in SuburbsLayout.Bodies)
                v.Reserve(new Vector3(x, 0f, z), 1f);

            // the traveller's car, shot up on the main road
            v.TryAdd("Wreck_Kombi", new Vector3(-29.5f, 0f, -50f), 120f, 1.2f);
            // the medic's way out of the gym: a bin and a bike left behind
            v.TryAdd("Bicycle", new Vector3(61f, 0f, 1.5f), 70f, 0.5f);
        }

        // 2 m pieces along every plot edge, a little inside; the door corridor leaves the gate open
        static void Fences(Village v)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
            {
                string piece = PlotFence[plot.Palette % PlotFence.Length];
                Rect r = plot.Area;
                float inset = 0.3f;
                int count = Mathf.RoundToInt(r.width / 2f);
                for (int i = 0; i < count; i++)
                {
                    float along = r.xMin + 1f + i * 2f;
                    v.TryAdd(piece, new Vector3(along, 0f, r.yMin + inset), 0f, 0f);
                    v.TryAdd(piece, new Vector3(along, 0f, r.yMax - inset), 0f, 0f);
                    float up = r.yMin + 1f + i * 2f;
                    v.TryAdd(piece, new Vector3(r.xMin + inset, 0f, up), 90f, 0f);
                    v.TryAdd(piece, new Vector3(r.xMax - inset, 0f, up), 90f, 0f);
                }
            }
        }

        // one mailbox beside the garden gate, where the door corridor leaves the plot
        static void Mailboxes(Village v)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
            {
                Vector3 gate = plot.Door;
                for (float t = 0f; t < 12f; t += 0.25f)
                {
                    gate = plot.Door + plot.Front * t;
                    if (!plot.Area.Contains(new Vector2(gate.x, gate.z)))
                        break;
                }

                Vector3 right = Vector3.Cross(Vector3.up, plot.Front);
                v.TryAdd("Mailbox", gate - plot.Front * 0.8f + right * 2.2f, plot.Yaw, 0.3f);
            }
        }

        // a lamp every 16 m along the streets, sides taking turns
        static void Lamps(Village v)
        {
            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
            {
                if (road.Kind != RoadKind.Street)
                    continue;
                int n = 0;
                for (float d = 6f; d < road.Length; d += 16f, n++)
                {
                    road.Sample(d, out Vector2 point, out Vector2 direction);
                    float side = n % 2 == 0 ? 1f : -1f;
                    // on a sidewalk 0.4 m inside its outer edge, else beside the carriageway
                    float off = road.HasRaisedSidewalk ? road.OuterHalfWidth - 0.4f : road.Width * 0.5f + 0.9f;
                    Vector2 at = point + new Vector2(-direction.y, direction.x) * side * off;
                    v.TryAdd("Lamp", new Vector3(at.x, 0f, at.y), YawOf(direction), 0.3f);
                }
            }
        }

        // the barrier, gate or field gate across a road end that has one (SuburbsLayout.Road.CapEnd)
        static void EndCaps(Village v)
        {
            foreach (PropSpot cap in RoadEnds.CapSpots(SuburbsLayout.Roads, false))
                v.Force(cap.Piece, cap.Position, cap.Yaw, SuburbsKit.Props[cap.Piece].Radius);
        }

        static void Square(Village v)
        {
            foreach (var (x, z) in new[] { (-9f, -17f), (9f, -17f), (-9f, -3f), (9f, -3f) })
            {
                var p = new Vector3(x, 0f, z);
                v.TryAdd("Bench", p, YawOf(new Vector2(-x, -10f - z)), 1f);
            }

            v.TryAdd("TrashBin", new Vector3(-10.5f, 0f, -10f), 0f, 0.4f);
            v.TryAdd("TrashBin", new Vector3(10.5f, 0f, -10f), 0f, 0.4f);

            // strings of bulbs around the square, lit at night
            foreach (var (x, z, yaw) in new[] { (-5f, -19f, 0f), (5f, -19f, 0f), (-5.5f, -1.5f, 0f), (-11.2f, -14f, 90f), (11.2f, -5.5f, 90f) })
                v.TryAdd("StringLights", new Vector3(x, 0f, z), yaw, 2.05f, 0.2f);
        }

        // where people sat: the raider posts by the fire (Camp squads) and three left camps
        static void Camps(Village v)
        {
            var posts = new List<Vector3>();
            foreach (SuburbsLayout.Squad s in SuburbsLayout.Squads)
                if (s.Routine == Enemies.SquadRoutine.Camp)
                    posts.Add(s.Position);
            posts.Add(new Vector3(-47f, 0f, 33f));
            posts.Add(new Vector3(-63f, 0f, -33f));
            posts.Add(new Vector3(-43f, 0f, 67.5f));

            foreach (Vector3 post in posts)
            {
                var around = new (string piece, Vector3 offset, float yaw, float radius)[]
                {
                    ("Campfire", new Vector3(0f, 0f, -3.2f), 0f, 1.2f),
                    ("Tent_Small", new Vector3(-4.2f, 0f, 1.5f), 120f, 1.5f),
                    ("Tarp_Shelter", new Vector3(3.8f, 0f, 2.6f), 210f, 1.6f),
                    ("Mattress", new Vector3(-3.5f, 0f, -3.5f), 30f, 1f),
                    ("JerryCans", new Vector3(4.2f, 0f, -2f), 0f, 0.7f),
                    ("Crates_Stack", new Vector3(0.5f, 0f, 4.5f), 0f, 1.1f),
                    ("Lantern_Post", new Vector3(2.4f, 0f, -4.6f), 0f, 0.4f),
                    ("Trash_Burnt", new Vector3(-5.5f, 0f, -1.2f), 0f, 0.8f),
                };
                foreach (var (piece, offset, yaw, radius) in around)
                    v.TryAdd(piece, post + offset, yaw, radius);
            }
        }

        // what a village leaves behind: bent signs, a torn billboard, a wrecked bus stop, dumped things behind the
        // supermarket, fallen trees, scarecrows in the field
        static void Junk(Village v)
        {
            var spots = new (string piece, float x, float z, float yaw, float radius)[]
            {
                ("Billboard_Torn", -74f, -45f, 120f, 2f), ("RoadSign_Bent", -54f, -52f, 30f, 0.3f), ("RoadSign_Bent", 14.5f, -9f, -20f, 0.3f),
                ("RoadSign_Bent", 56f, -6f, 80f, 0.3f), ("Cones", -40f, -40f, 0f, 0.4f), ("Cones", 30f, -20f, 50f, 0.4f),
                ("BusStop_Wreck", 46f, -18.3f, 0f, 1.65f), ("Dumpster", 18f, 41.5f, 0f, 1.1f), ("Fridge_Dumped", 40f, 42f, 200f, 0.5f),
                ("Barrels_Group", 24f, 42.5f, 90f, 1.2f), ("Crates_Stack", 43f, 36f, 90f, 1.1f), ("Tree_Fallen", -48f, 0f, 25f, 2.6f),
                ("Tree_Fallen", 70f, 42f, -60f, 2.6f), ("Scarecrow", -30f, -76f, 160f, 0.9f), ("Scarecrow", -41f, -74.5f, 200f, 0.9f),
                ("Trash_Burnt", -20f, -30f, 0f, 0.8f), ("Trash_Burnt", 50f, 22f, 0f, 0.8f), ("Couch_Outdoor", 66f, -2f, 250f, 1.2f),
            };
            foreach (var (piece, x, z, yaw, radius) in spots)
                v.TryAdd(piece, new Vector3(x, 0f, z), yaw, radius);

            // shopping carts left on the parking lot
            SuburbsLayout.Patch parking = System.Array.Find(SuburbsLayout.Patches, p => p.Id == "parking");
            for (int i = 0, placed = 0; i < 30 && placed < 4; i++)
            {
                var p = new Vector3(v.Range(parking.Area.xMin + 1f, parking.Area.xMax - 1f), 0f, v.Range(parking.Area.yMin + 1f, parking.Area.yMax - 1f));
                if (v.TryAdd("Cart_Overturned", p, v.Range(0f, 360f), 0.6f))
                    placed++;
            }
        }

        // sprayed tags on the side walls of every third house and on the long walls of the big buildings
        static void Walls(Village v)
        {
            for (int i = 0; i < SuburbsLayout.Plots.Length; i += 3)
            {
                SuburbsLayout.Plot plot = SuburbsLayout.Plots[i];
                Vector3 right = Vector3.Cross(Vector3.up, plot.Front);
                float side = i % 2 == 0 ? 1f : -1f;
                v.Spots.Add(new PropSpot(Graffiti[i % Graffiti.Length], plot.Center + right * side * (plot.HouseSize.x * 0.5f + 0.03f), plot.Yaw + 90f * side));
            }

            // supermarket front left of the door, school front, gym back
            v.Spots.Add(new PropSpot("Graffiti_Tag", new Vector3(17f, 0f, 24.97f), 180f));
            v.Spots.Add(new PropSpot("Graffiti_Poster", new Vector3(57f, 0f, 21.47f), 180f));
            v.Spots.Add(new PropSpot("Graffiti_Face", new Vector3(75.53f, 0f, 9f), 90f));
        }

        static void Parking(Village v)
        {
            foreach (float z in new[] { 14.6f, 21.4f })
                for (float x = 15f; x <= 39f; x += 2.6f)
                    if (v.Random.NextDouble() < 0.55)
                        v.TryAdd(v.Pick(Cars), new Vector3(x, 0f, z), v.Random.Next(2) * 180f, 1f, 0.1f);
        }

        // cars left at the side of the streets, some of them burnt out
        static void StreetCars(Village v)
        {
            var streets = System.Array.FindAll(SuburbsLayout.Roads, r => r.Kind == RoadKind.Street);
            int placed = 0;
            for (int attempt = 0; attempt < 120 && placed < 16; attempt++)
            {
                SuburbsLayout.Road road = v.Pick(streets);
                road.Sample(v.Range(4f, road.Length - 4f), out Vector2 point, out Vector2 direction);
                float side = v.Random.Next(2) == 0 ? 1f : -1f;
                Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.Width * 0.5f + 1.3f);
                float yaw = YawOf(direction) + (v.Random.Next(2) * 180f) + v.Range(-12f, 12f);
                if (v.TryAdd(v.Pick(Cars), new Vector3(at.x, 0f, at.y), yaw, 1f, 1.5f))
                    placed++;
            }
        }

        static void Park(Village v)
        {
            // the swing set with seats on pivots (it sways, SuburbsLife), a seesaw and what the children left
            v.TryAdd("Swing_Fixed", new Vector3(-32f, 0f, 34f), 20f, 1.8f);
            v.TryAdd("Slide", new Vector3(-26f, 0f, 30f), -30f, 1.8f);
            v.TryAdd("Seesaw_Fixed", new Vector3(-28.5f, 0f, 37f), 20f, 1.5f);
            v.TryAdd("Toys_Pile", new Vector3(-29.5f, 0f, 32f), 0f, 0.5f);
            v.TryAdd("Bike_KidsFallen", new Vector3(-34.5f, 0f, 30.5f), 40f, 0.6f);
            SuburbsLayout.Road path = System.Array.Find(SuburbsLayout.Roads, r => r.Id == "park");
            for (float d = 5f; d < path.Length; d += 9f)
            {
                path.Sample(d, out Vector2 point, out Vector2 direction);
                Vector2 normal = new Vector2(-direction.y, direction.x);
                Vector2 at = point + normal * (path.Width * 0.5f + 1.2f);
                v.TryAdd("Bench", new Vector3(at.x, 0f, at.y), YawOf(-normal), 1f);
            }
        }

        // a shed and beds in each little garden of the allotments
        static void Allotments(Village v)
        {
            SuburbsLayout.Patch patch = System.Array.Find(SuburbsLayout.Patches, p => p.Id == "allotments");
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    float cx = patch.Area.xMin + 5f + i * 10f, cz = patch.Area.yMin + 5f + j * 10f;
                    v.TryAdd("Shed", new Vector3(cx - 2.5f, 0f, cz + 2.5f), v.Random.Next(4) * 90f, 1.6f);
                    v.TryAdd("VegBed", new Vector3(cx + 1.5f, 0f, cz - 0.5f), 0f, 1f);
                    v.TryAdd("VegBed", new Vector3(cx + 1.5f, 0f, cz - 3f), 0f, 1f);
                    if ((i + j) % 3 == 0)
                        v.TryAdd("Clothesline_Colorful", new Vector3(cx - 1f, 0f, cz - 3.5f), 90f, 1f);
                    for (int k = 0; k < 5; k++)
                    {
                        float along = cx - 4f + k * 2f;
                        v.TryAdd("Fence_Wire", new Vector3(along, 0f, cz - 4.8f), 0f, 0f);
                    }
                }
            }
        }

        // the squads keep a fire going
        static void Barrels(Village v)
        {
            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
                foreach (Vector3 offset in new[] { new Vector3(2.5f, 0f, 2.5f), new Vector3(-2.5f, 0f, 2.5f), new Vector3(2.5f, 0f, -2.5f), new Vector3(-2.5f, 0f, -2.5f) })
                    if (v.TryAdd("FireBarrel", squad.Position + offset, 0f, 0.5f))
                        break;
        }

        // barricades along the way to the boss and at the way in
        static void Roadblocks(Village v)
        {
            foreach (string id in new[] { "heights", "main" })
            {
                SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                int placed = 0;
                for (int attempt = 0; attempt < 40 && placed < (id == "heights" ? 5 : 2); attempt++)
                {
                    road.Sample(v.Range(2f, id == "main" ? 30f : road.Length - 2f), out Vector2 point, out Vector2 direction);
                    float side = v.Random.Next(2) == 0 ? 1f : -1f;
                    Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.Width * 0.5f + 1.1f);
                    if (v.TryAdd("Roadblock", new Vector3(at.x, 0f, at.y), YawOf(direction) + v.Range(-15f, 15f), 1f, 0.5f))
                        placed++;
                }
            }
        }

        // a van left running behind the supermarket (SuburbsLife puffs exhaust from its back)
        public static readonly Vector3 IdleTruck = new Vector3(34f, 0f, 45f);
        public const float IdleTruckYaw = 90f;

        static void IdleTruckSpot(Village v) => v.TryAdd("Car_Van", IdleTruck, IdleTruckYaw, 1.5f);

        // washing lines behind half of the houses
        static void Laundry(Village v)
        {
            for (int i = 0; i < SuburbsLayout.Plots.Length; i += 2)
            {
                SuburbsLayout.Plot plot = SuburbsLayout.Plots[i];
                Vector3 right = Vector3.Cross(Vector3.up, plot.Front);
                foreach (Vector3 at in new[] { -plot.Front * (plot.HouseSize.y * 0.5f + 2.6f), right * (plot.HouseSize.x * 0.5f + 2.4f), -right * (plot.HouseSize.x * 0.5f + 2.4f) })
                {
                    float yaw = Vector3.Dot(at.normalized, plot.Front) < -0.5f ? plot.Yaw : plot.Yaw + 90f;
                    if (v.TryAdd("Clothesline_Colorful", plot.Center + at, yaw, 0.9f))
                        break;
                }
            }
        }

        // Cars stuck in one lane of a road, the other lane stays free. Placed by the builder next to Generate.
        public static List<PropSpot> OnRoads(int seed = Seed)
        {
            var v = new Village(seed + 7);

            // the wrecked van across half of the main gate, the gap beside it is the way in
            SuburbsLayout.FenceOpening gate = System.Array.Find(SuburbsLayout.FenceOpenings, o => o.Gate);
            v.Force("Wreck_Van", new Vector3(gate.XMin + 2.4f, 0f, SuburbsLayout.FenceZ + 0.5f), 96f, 1.2f);
            v.TryAdd("Roadblock", new Vector3(gate.XMin + 1.5f, 0f, SuburbsLayout.FenceZ + 3.2f), 8f, 1f, 0.3f, true);

            Jam(v, "heights", -78f, -24f, -1f, -58f, -44f);
            Jam(v, "allee", 62f, 77f, 1f, 0f, 0f);
            return v.Spots;
        }

        public const float LaneOffset = 1.7f;
        static readonly string[] JamCars = { "Wreck_Kombi", "Wreck_Van", "Car_Small", "Wreck_Burned", "Wreck_Flipped", "Wreck_Pickup" };

        // a line of cars in one lane between x from and to, leaving out x skipFrom to skipTo; side picks the lane
        static void Jam(Village v, string roadId, float from, float to, float side, float skipFrom, float skipTo)
        {
            SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == roadId);
            for (float d = 0f; d < road.Length; d += 5.6f)
            {
                road.Sample(d, out Vector2 point, out Vector2 direction);
                if (point.x < from || point.x > to || (point.x > skipFrom && point.x < skipTo) || v.Random.NextDouble() < 0.25)
                    continue;
                Vector2 at = point + new Vector2(-direction.y, direction.x) * side * LaneOffset;
                float yaw = YawOf(direction) + v.Range(-9f, 9f) + (v.Random.Next(4) == 0 ? 180f : 0f);
                v.TryAdd(v.Pick(JamCars), new Vector3(at.x, 0f, at.y), yaw, 1.2f, 0.4f, true);
            }
        }

        static void Gardens(Village v)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
            {
                int placed = 0;
                for (int attempt = 0; attempt < 30 && placed < 4; attempt++)
                {
                    string piece = v.Pick(GardenThings);
                    float radius = Mathf.Min(SuburbsKit.Props[piece].Radius, 1.6f);
                    var p = new Vector3(v.Range(plot.Area.xMin + 1f, plot.Area.xMax - 1f), 0f, v.Range(plot.Area.yMin + 1f, plot.Area.yMax - 1f));
                    if (v.TryAdd(piece, p, v.Range(0f, 360f), radius))
                        placed++;
                }
            }
        }

        // trees and bushes on the free ground between everything, pines towards the edges
        static void Trees(Village v)
        {
            int trees = 0, bushes = 0;
            for (int attempt = 0; attempt < 2500 && (trees < 150 || bushes < 50); attempt++)
            {
                var p = new Vector3(v.Range(-SuburbsLayout.Half, SuburbsLayout.Half), 0f, v.Range(-SuburbsLayout.Half, SuburbsLayout.Half));
                if (InAnyPatch(p, 1f))
                    continue;
                bool tree = trees < 150 && (bushes >= 50 || v.Random.NextDouble() < 0.7);
                if (tree)
                {
                    bool edge = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > 62f;
                    string piece = edge || v.Random.NextDouble() < 0.25 ? "Tree_Pine" : "Tree_Leaf";
                    if (v.TryAdd(piece, p, v.Range(0f, 360f), 1.4f, 1.2f))
                        trees++;
                }
                else if (v.TryAdd("Bush", p, v.Range(0f, 360f), 0.7f, 0.4f))
                {
                    bushes++;
                }
            }
        }

        // ----- animals and moving things -----

        public static List<LifeSpot> Life(int seed = Seed)
        {
            var random = new System.Random(seed + 1);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<LifeSpot>();

            void TryIn(string kind, Rect area, int tries)
            {
                for (int i = 0; i < tries; i++)
                {
                    var p = new Vector3(Range(area.xMin + 1f, area.xMax - 1f), 0f, Range(area.yMin + 1f, area.yMax - 1f));
                    if (IsFree(p, 0.4f))
                    {
                        spots.Add(new LifeSpot(kind, p));
                        return;
                    }
                }
            }

            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                if (random.NextDouble() < 0.45)
                    TryIn("Cat", plot.Area, 20);

            foreach (string id in new[] { "main", "allee", "market", "heights" })
            {
                SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                road.Sample(Range(5f, road.Length - 5f), out Vector2 point, out _);
                spots.Add(new LifeSpot("Dog", new Vector3(point.x, 0f, point.y)));
            }

            foreach (var area in new[] { new Rect(-48f, -80f, 30f, 9f), new Rect(-70f, 10f, 40f, 30f), new Rect(-40f, 62f, 60f, 12f), new Rect(46f, -76f, 30f, 30f), new Rect(-60f, -35f, 20f, 20f), new Rect(40f, 40f, 30f, 12f) })
                TryIn("Crow", area, 30);

            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                if (road.Kind == RoadKind.Street)
                {
                    road.Sample(road.Length * 0.5f, out Vector2 point, out _);
                    spots.Add(new LifeSpot("Leaves", new Vector3(point.x, 0f, point.y)));
                }

            spots.Add(new LifeSpot("Leaves", new Vector3(0f, 0f, -5f)));

            // pigeons on the square and by the bakery, they lift as one flock
            foreach (var (x, z) in new[] { (-4f, -6f), (-7f, 2.5f) })
                spots.Add(new LifeSpot("Pigeon", new Vector3(x, 0f, z)));

            // rats by the bins, behind the supermarket, at the barn and the gym
            foreach (var (x, z) in new[] { (-10.5f, -8.5f), (22f, 42f), (-14f, -68.5f), (64f, 3f), (-66f, -12f) })
                spots.Add(new LifeSpot("Rat", new Vector3(x, 0f, z)));

            // paper and plastic blowing along the streets
            foreach (var (x, z) in new[] { (-40f, -46f), (40f, -14f), (8f, 24f), (0f, -16f), (-30f, 59.5f) })
                spots.Add(new LifeSpot("Trash", new Vector3(x, 0f, z)));

            // smoke columns over ruins far off, seen from everywhere: a villa, a house in the Allee, the barn
            spots.Add(new LifeSpot("Smoke", new Vector3(-56f, 4f, 70f)));
            spots.Add(new LifeSpot("Smoke", new Vector3(68f, 4f, -24f)));
            spots.Add(new LifeSpot("Smoke", new Vector3(-14f, 5f, -74f)));

            // steam from the drain outlet and the vents on the supermarket roof
            spots.Add(new LifeSpot("Steam", new Vector3(76f, 0.2f, 18f)));
            spots.Add(new LifeSpot("Steam", new Vector3(32f, 5.2f, 34f)));
            return spots;
        }
    }
}
