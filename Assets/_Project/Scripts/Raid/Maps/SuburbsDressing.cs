using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public readonly struct PropSpot
    {
        public readonly string Piece;
        public readonly Vector3 Position;
        public readonly float Yaw;
        // along its width: the pieces of a fence are drawn out from post to post (FenceRun)
        public readonly float Stretch;

        public PropSpot(string piece, Vector3 position, float yaw, float stretch = 1f)
        {
            Piece = piece;
            Position = position;
            Yaw = yaw;
            Stretch = stretch;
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
        static readonly string[] Graffiti = { "Graffiti_Tag", "Graffiti_Face", "Graffiti_Poster" };
        // towards the street something low, between and behind the gardens something higher
        static readonly string[] FrontFence = { "Fence_Wood", "Wall_Garden", "Fence_Wood", "Wall_Garden" };
        static readonly string[] BackFence = { "Hedge", "Fence_Wire", "Hedge", "Fence_Wire" };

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

            // a torn piece of wire, from the post it still hangs on
            public void Tear(Vector2 post, Vector2 end)
            {
                PropSpot spot = FenceRun.Piece("Fence_Wire", post, end);
                Spots.Add(spot);
                taken.Add((spot.Position, 0.6f));
            }

            public bool TryAdd(string piece, Vector3 p, float yaw, float radius, float gap = 0.3f, bool onRoad = false, float stretch = 1f)
            {
                if (!IsFree(p, radius, onRoad, SuburbsKit.IsStreetEdge(piece)))
                    return false;
                // a street-edge piece on a raised sidewalk stands on its top
                if (SuburbsLayout.OnSidewalk(new Vector2(p.x, p.z)))
                    p.y = SuburbsLayout.Road.SidewalkTop;
                foreach (var (q, r) in taken)
                    if ((Flat(p) - Flat(q)).sqrMagnitude < (radius + r + gap) * (radius + r + gap))
                        return false;

                Spots.Add(new PropSpot(piece, p, yaw, stretch));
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
            foreach (PropSpot story in Stories())
                village.Reserve(story.Position, Mathf.Min(SuburbsKit.Props[story.Piece].Radius, 1.6f));
            Fences(village);
            Cemetery(village);
            Mailboxes(village);
            Lamps(village);
            Poles(village);
            StreetEdge(village);
            EndCaps(village);
            Square(village);
            Camps(village);
            Junk(village);
            Parking(village);
            Driveways(village);
            Park(village);
            Allotments(village);
            Barrels(village);
            Roadblocks(village);
            IdleTruckSpot(village);
            Laundry(village);
            Gardens(village);
            Walls(village);
            Trees(village);
            Greenery(village);
            GardenGates.Open(village.Spots, Stories());
            FenceRun.Join(village.Spots);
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

        static bool InAnyPatch(Vector3 p, float by, string except)
        {
            foreach (SuburbsLayout.Patch patch in SuburbsLayout.Patches)
                if (patch.Id != except && Grow(patch.Area, by).Contains(new Vector2(p.x, p.z)))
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
                // from post to post over the whole blocker (which is invisible)
                int count = Mathf.Max(1, Mathf.CeilToInt(b.Area.width / 2f - 0.01f));
                float step = b.Area.width / count;
                for (int i = 0; i < count; i++)
                    v.Spots.Add(FenceRun.Piece("Fence_Wire", new Vector2(b.Area.xMin + step * i, b.Area.center.y), new Vector2(b.Area.xMin + step * (i + 1), b.Area.center.y)));
            }
        }

        // torn wire at each breach: the last piece hangs on its post and is bent outwards, the gap itself stays free to walk through
        static void Breaches(Village v)
        {
            foreach (SuburbsLayout.FenceOpening o in SuburbsLayout.FenceOpenings)
            {
                if (o.Gate)
                    continue;
                float z = SuburbsLayout.FenceZ + 0.5f;
                v.Tear(new Vector2(o.XMin, z), new Vector2(o.XMin - 0.5f, z - 1.8f));
                v.Tear(new Vector2(o.XMax, z), new Vector2(o.XMax + 0.65f, z - 1.75f));
            }
        }

        // the main gate: barricades on both sides of the approach and a guard post (a shed) by the road;
        // the wrecked van in the gate itself is in OnRoads
        static void GatePost(Village v)
        {
            SuburbsLayout.FenceOpening gate = System.Array.Find(SuburbsLayout.FenceOpenings, o => o.Gate);
            float z = SuburbsLayout.FenceZ;
            v.TryAdd("Roadblock", new Vector3(gate.XMin - 2.6f, 0f, z - 1.35f), 0f, 1f);
            v.TryAdd("Roadblock", new Vector3(gate.XMax + 2.6f, 0f, z - 1.7f), 25f, 1f);
            v.TryAdd("Shed", new Vector3(gate.XMax + 6.5f, 0f, z - 3.2f), 270f, 1.5f);
            v.TryAdd("Sandbags", new Vector3(gate.XMax + 1.6f, 0f, z - 1.3f), 0f, 1.2f);
            v.TryAdd("Lantern_Post", new Vector3(gate.XMax + 2.2f, 0f, z - 4.3f), 270f, 0.4f);
            v.TryAdd("Board_Graffiti", new Vector3(gate.XMin - 7.8f, 0f, z - 1f), 180f, 1.1f);
            v.TryAdd("Cones", new Vector3(gate.XMin - 1.2f, 0f, z - 2.6f), 30f, 0.4f);
        }

        // what lies around the dead of SuburbsLayout.Bodies (the body itself is a piece of its own when the kit has it)
        static void Vignettes(Village v)
        {
            // the bodies themselves are built by the builder (SuburbsLayout.Bodies); keep their room
            foreach (var (x, z, _) in SuburbsLayout.Bodies)
                v.Reserve(new Vector3(x, 0f, z), 1f);

            // the medic's way out of the gym: a bin and a bike left behind
            v.TryAdd("Bicycle", new Vector3(60.5f, 0f, 5.5f), 70f, 0.5f);
        }

        // Pieces of about 2 m along every lot edge, a little inside: low towards the street, higher at the sides and the back.
        // The door corridor leaves the gate open, a driveway its gap. A shop has its forecourt open and only a back fence.
        // Where two lots share an edge only the first one fences it.
        static void Fences(Village v)
        {
            SuburbsLayout.Plot[] plots = SuburbsLayout.Plots;
            for (int n = 0; n < plots.Length; n++)
            {
                SuburbsLayout.Plot plot = plots[n];
                Rect r = plot.Area;
                bool shop = plot.House == HouseType.Shop;
                bool driveway = Driveway(plot, out Vector3 drive, out _);
                var edges = new (Vector2 from, Vector2 to, Vector2 outward)[]
                {
                    (new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(0f, -1f)),
                    (new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(0f, 1f)),
                    (new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(-1f, 0f)),
                    (new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(1f, 0f)),
                };
                foreach (var (from, to, outward) in edges)
                {
                    float facing = outward.x * plot.Front.x + outward.y * plot.Front.z;
                    bool front = facing > 0.7f, back = facing < -0.7f;
                    if (shop && !back)
                        continue;
                    string piece = (front ? FrontFence : BackFence)[plot.Palette % 4];
                    float room = RoomBeside(plot, outward), inset = front ? FenceInset : InsetFor(piece, room);
                    float length = Vector2.Distance(from, to);
                    int count = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
                    float stretch = length / count / FenceRun.Span(piece);
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 on = Vector2.Lerp(from, to, (i + 0.5f) / count);
                        if (FencedByNeighbour(plots, n, on + outward * 0.6f))
                            continue;
                        Vector2 at = on - outward * inset;
                        var p = new Vector3(at.x, 0f, at.y);
                        float yaw = outward.x != 0f ? 90f : 0f;
                        if (front && driveway && Mathf.Abs(Vector3.Dot(p - drive, Vector3.Cross(Vector3.up, plot.Front))) < DrivewayGap)
                            continue;
                        if (v.TryAdd(piece, p, yaw, 0f, stretch: stretch) || inset == FenceInset)
                            continue;
                        // no room further out (a sidewalk): beside the house its wall is border enough, else the usual place
                        if (!plot.InsideHouse(p, room + 0.5f))
                            v.TryAdd(piece, new Vector3(on.x - outward.x * FenceInset, 0f, on.y - outward.y * FenceInset), yaw, 0f, stretch: stretch);
                    }
                }
            }
        }

        const float FenceInset = 0.3f;
        // the player is 0.76 m wide; this much stays free wherever it looks as if he could walk
        const float WalkWidth = 1.05f;
        // half the opening in the front fence for a car
        const float DrivewayGap = 2.9f;

        // from the wall of the house to the edge of its lot on this side
        static float RoomBeside(SuburbsLayout.Plot plot, Vector2 outward)
        {
            Vector3 right = Vector3.Cross(Vector3.up, plot.Front);
            float half = Mathf.Abs(outward.x * right.x + outward.y * right.z) > 0.7f ? plot.HouseSize.x * 0.5f : plot.HouseSize.y * 0.5f;
            Vector2 center = plot.Area.center;
            return (center.x - plot.Center.x) * outward.x + (center.y - plot.Center.z) * outward.y +
                   Mathf.Abs(outward.x) * plot.Area.width * 0.5f + Mathf.Abs(outward.y) * plot.Area.height * 0.5f - half;
        }

        // How far inside the lot a side or back fence stands. Between it and the house one can walk, or plainly not: a
        // wire moves out until there is room, a hedge grows right up to the wall.
        static float InsetFor(string piece, float room)
        {
            float half = SuburbsKit.Props[piece].Size.z * 0.5f, free = room - FenceInset - half;
            if (free < 0.35f || free >= WalkWidth)
                return FenceInset;
            return piece == "Hedge" ? room - half - 0.12f : room - half - WalkWidth;
        }

        // True if the lot across the edge comes earlier in the list and so has the fence already
        static bool FencedByNeighbour(SuburbsLayout.Plot[] plots, int index, Vector2 across)
        {
            for (int i = 0; i < index; i++)
                if (plots[i].House != HouseType.Shop && plots[i].Area.Contains(across))
                    return true;
            return false;
        }

        // Where a car stands on the lot: in front of the garage, or beside the house at the lot's edge where the lot leaves
        // 4 m (so the way to the back garden stays open). False if there is no room.
        static bool Driveway(SuburbsLayout.Plot plot, out Vector3 at, out bool garage)
        {
            Vector3 right = Vector3.Cross(Vector3.up, plot.Front);
            garage = plot.House == HouseType.BungalowGarage;
            // the garage door: x 3.5 to 7.5 of the model, set back 1 m from the house front
            at = plot.Center + right * 5.5f + plot.Front * (plot.HouseSize.y * 0.5f + 1.2f);
            if (garage)
                return true;

            float best = 0f;
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 away = right * side;
                Vector2 center = plot.Area.center, half = plot.Area.size * 0.5f;
                float edge = (center.x - plot.Center.x) * away.x + (center.y - plot.Center.z) * away.z + Mathf.Abs(away.x) * half.x + Mathf.Abs(away.z) * half.y;
                float gap = edge - plot.HouseSize.x * 0.5f;
                if (gap < 3.9f || gap <= best || HasCover(plot, away))
                    continue;
                best = gap;
                at = plot.Center + away * (edge - 1.85f) + plot.Front * (plot.HouseSize.y * 0.5f - 1f);
            }
            return best > 0f;
        }

        // hand-placed cover or a find on this side of the house: no car there
        static bool HasCover(SuburbsLayout.Plot plot, Vector3 away)
        {
            foreach (SuburbsLayout.Prop p in SuburbsLayout.Props)
                if (plot.Area.Contains(new Vector2(p.X, p.Z)) && Vector3.Dot(p.Position - plot.Center, away) > plot.HouseSize.x * 0.5f)
                    return true;
            return false;
        }

        static readonly string[] ShortCars = { "Car_Small", "Car_Small", "Wreck_Burned" };

        static void Driveways(Village v)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                if (Driveway(plot, out Vector3 at, out bool garage) &&
                    v.TryAdd(v.Pick(garage ? ShortCars : Cars), at, plot.Yaw + v.Random.Next(2) * 180f + v.Range(-4f, 4f), 1f, 0.1f))
                {
                    // a car is longer than its circle
                    v.Reserve(at + plot.Front * 1.6f, 1f);
                    v.Reserve(at - plot.Front * 1.6f, 1f);
                }
        }

        // the low wall around the churchyard, open in the middle towards the Kirchstrasse and the lane; the garden fences
        // of the neighbours and the church close the other sides
        static void Cemetery(Village v)
        {
            Rect r = System.Array.Find(SuburbsLayout.Patches, p => p.Id == "cemetery").Area;
            foreach (float x in new[] { r.xMin + 0.4f, r.xMax - 0.4f })
                for (float z = r.yMin + 1f; z < r.yMax; z += 2f)
                    if (Mathf.Abs(z - r.center.y) > 1.9f)
                        v.TryAdd("Wall_Stone", new Vector3(x, 0f, z), 90f, 0f);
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

        // where the car before a garage stands out to the curb
        static bool BeforeGarage(Vector2 p)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                if (plot.House == HouseType.BungalowGarage && Driveway(plot, out Vector3 at, out _) && Near(new Vector3(p.x, 0f, p.y), at, 3f))
                    return true;
            return false;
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
                    if (!BeforeGarage(at))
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
            posts.Add(new Vector3(-75f, 0f, 28f));
            posts.Add(new Vector3(24f, 0f, -70f));
            posts.Add(new Vector3(72f, 0f, 52f));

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
                    // on the other side of the fire when a fence or a house is in the way
                    foreach (Vector3 at in new[] { post + offset, post + new Vector3(-offset.x, 0f, offset.z) })
                        if (HasRoom(v, piece, at) && v.TryAdd(piece, at, yaw, radius))
                            break;
            }
        }

        // what a village leaves behind: bent signs, a torn billboard, a wrecked bus stop, dumped things behind the
        // supermarket, fallen trees, scarecrows in the field
        static void Junk(Village v)
        {
            var spots = new (string piece, float x, float z, float yaw, float radius)[]
            {
                ("Billboard_Torn", -75.9f, -68.5f, 120f, 2f), ("RoadSign_Bent", -49.6f, -51.7f, 30f, 0.3f), ("RoadSign_Bent", 16.1f, -9f, -20f, 0.3f),
                ("RoadSign_Bent", 55f, -9.8f, 80f, 0.3f), ("Cones", -20f, -62f, 0f, 0.4f), ("Cones", 30f, -20f, 50f, 0.4f),
                ("BusStop_Wreck", 55.5f, 73.8f, 0f, 1.65f), ("Dumpster", 30f, 41.5f, 0f, 1.1f), ("Fridge_Dumped", 40f, 42f, 200f, 0.5f),
                ("Barrels_Group", 26.5f, 42.3f, 90f, 1.2f), ("Crates_Stack", 44f, 41.5f, 90f, 1.1f), ("Tree_Fallen", -74.5f, 53f, 25f, 2.6f),
                ("Tree_Fallen", 66f, 70f, -60f, 2.6f), ("Scarecrow", -36f, -75f, 160f, 0.9f), ("Scarecrow", -40.5f, -71f, 200f, 0.9f),
                ("Trash_Burnt", -27.5f, -37.6f, 0f, 0.8f), ("Trash_Burnt", 53.5f, 21.5f, 0f, 0.8f), ("Couch_Outdoor", 76.2f, -4.5f, 250f, 1.2f),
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
            v.Spots.Add(new PropSpot("Graffiti_Tag", new Vector3(21f, 0f, 24.97f), 180f));
            v.Spots.Add(new PropSpot("Graffiti_Poster", new Vector3(57f, 0f, 22.97f), 180f));
            v.Spots.Add(new PropSpot("Graffiti_Face", new Vector3(75.03f, 0f, 10.5f), 90f));
        }

        // two rows on the supermarket's parking lot, one at the station (people left for the train)
        static void Parking(Village v)
        {
            void Row(string patch, float z, float chance)
            {
                Rect lot = System.Array.Find(SuburbsLayout.Patches, p => p.Id == patch).Area;
                for (float x = lot.xMin + 2f; x <= lot.xMax - 1.5f; x += 3.3f)
                    if (v.Random.NextDouble() < chance)
                        v.TryAdd(v.Pick(Cars), new Vector3(x, 0f, lot.yMin + z), v.Random.Next(2) * 180f, 1f, 0.1f);
            }

            Row("parking", 2.6f, 0.55f);
            Row("parking", 10.4f, 0.55f);
            Row("station_lot", 3.4f, 0.8f);
        }

        // Cars left at the curb, some of them burnt out: on the carriageway close to its edge (the sidewalk is for walking),
        // never at a crossing or in the gate. Placed with OnRoads.
        static void StreetCars(Village v)
        {
            var streets = System.Array.FindAll(SuburbsLayout.Roads, r => r.Kind == RoadKind.Street);
            int placed = 0;
            for (int attempt = 0; attempt < 200 && placed < 16; attempt++)
            {
                SuburbsLayout.Road road = v.Pick(streets);
                road.Sample(v.Range(4f, road.Length - 4f), out Vector2 point, out Vector2 direction);
                float side = v.Random.Next(2) == 0 ? 1f : -1f;
                Vector2 at = point + new Vector2(-direction.y, direction.x) * side * Mathf.Max(LaneOffset, road.HalfWidth - 1f);
                float yaw = YawOf(direction) + (v.Random.Next(2) * 180f) + v.Range(-5f, 5f);
                if (AtCrossing(road, at) || Mathf.Abs(at.y - SuburbsLayout.FenceZ) < 8f)
                    continue;
                if (v.TryAdd(v.Pick(Cars), new Vector3(at.x, 0f, at.y), yaw, 1f, 3f, true))
                    placed++;
            }
        }

        // where another road or path meets this one, with room for half a car
        static bool AtCrossing(SuburbsLayout.Road road, Vector2 p)
        {
            foreach (SuburbsLayout.Road other in SuburbsLayout.Roads)
                if (other != road && other.DistanceTo(p) < other.OuterHalfWidth + 2.2f)
                    return true;
            return false;
        }

        static void Park(Village v)
        {
            // the swing set with seats on pivots (it sways, SuburbsLife), a seesaw and what the children left
            v.TryAdd("Swing_Fixed", new Vector3(-60f, 0f, 40f), 20f, 1.8f);
            v.TryAdd("Slide", new Vector3(-58f, 0f, 36.5f), -30f, 1.8f);
            v.TryAdd("Seesaw_Fixed", new Vector3(-61f, 0f, 36f), 20f, 1.5f);
            v.TryAdd("Toys_Pile", new Vector3(-58.5f, 0f, 39.5f), 0f, 0.5f);
            v.TryAdd("Bike_KidsFallen", new Vector3(-56.5f, 0f, 41.5f), 40f, 0.6f);
            foreach (string id in new[] { "parkweg", "parkrunde" })
            {
                SuburbsLayout.Road path = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                for (float d = 5f; d < path.Length; d += 9f)
                {
                    path.Sample(d, out Vector2 point, out Vector2 direction);
                    Vector2 normal = new Vector2(-direction.y, direction.x);
                    // across the path when a garden fence is too close
                    foreach (Vector2 side in new[] { normal, -normal })
                    {
                        Vector2 at = point + side * (path.Width * 0.5f + 1.2f);
                        var p = new Vector3(at.x, 0f, at.y);
                        if (HasRoom(v, "Bench", p) && v.TryAdd("Bench", p, YawOf(-side), 1f))
                            break;
                    }
                }
            }
        }

        // The allotments: four little gardens on each side of the Gartenweg, each with a shed at the far end and beds, wire
        // between them.
        static void Allotments(Village v)
        {
            Rect r = System.Array.Find(SuburbsLayout.Patches, p => p.Id == "allotments").Area;
            SuburbsLayout.Road path = System.Array.Find(SuburbsLayout.Roads, x => x.Id == "gartenweg");
            float middle = path.Points[0].y, width = r.width / 4f;
            foreach (float side in new[] { -1f, 1f })
            {
                float near = middle + side * (path.HalfWidth + 0.3f), far = side < 0f ? r.yMin : r.yMax;
                for (int i = 0; i < 4; i++)
                {
                    float cx = r.xMin + width * (i + 0.5f);
                    v.TryAdd("Shed", new Vector3(cx - 0.9f, 0f, far - side * 1.7f), side < 0f ? 0f : 180f, 1.6f);
                    v.TryAdd("VegBed", new Vector3(cx + 2.1f, 0f, far - side * 1.6f), 0f, 1f);
                    v.TryAdd("VegBed", new Vector3(cx + 2.1f, 0f, far - side * 4f), 0f, 1f);
                    if (i % 2 == 0)
                        v.TryAdd("Clothesline_Colorful", new Vector3(cx - 1.4f, 0f, far - side * 4.6f), 0f, 0.9f);
                    if (i > 0)
                        for (int k = 0; k < 3; k++)
                            v.TryAdd("Fence_Wire", new Vector3(r.xMin + width * i, 0f, far - side * (1f + k * 2f)), 90f, 0f);
                    // the front towards the path, open where one walks in
                    v.TryAdd("Fence_Wire", new Vector3(cx - 2.4f, 0f, near), 0f, 0f);
                    v.TryAdd("Fence_Wire", new Vector3(cx + 2.4f, 0f, near), 0f, 0f);
                }
            }
        }

        // the squads keep a fire going
        static void Barrels(Village v)
        {
            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
                foreach (Vector3 offset in new[] { new Vector3(2.5f, 0f, 2.5f), new Vector3(-2.5f, 0f, 2.5f), new Vector3(2.5f, 0f, -2.5f), new Vector3(-2.5f, 0f, -2.5f) })
                    if (HasRoom(v, "FireBarrel", squad.Position + offset) && v.TryAdd("FireBarrel", squad.Position + offset, 0f, 0.5f))
                        break;
        }

        // barricades along the way to the boss and at the way in
        static void Roadblocks(Village v)
        {
            foreach (string id in new[] { "heights", "landstrasse" })
            {
                SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                int placed = 0;
                for (int attempt = 0; attempt < 40 && placed < (id == "heights" ? 5 : 2); attempt++)
                {
                    road.Sample(id == "landstrasse" ? v.Range(24f, 75f) : v.Range(2f, road.Length - 2f), out Vector2 point, out Vector2 direction);
                    float side = v.Random.Next(2) == 0 ? 1f : -1f;
                    Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.OuterHalfWidth + 1.1f);
                    if (HasRoom(v, "Roadblock", new Vector3(at.x, 0f, at.y)) && v.TryAdd("Roadblock", new Vector3(at.x, 0f, at.y), YawOf(direction) + v.Range(-15f, 15f), 1f, 1.2f))
                        placed++;
                }
            }
        }

        // a van left running behind the supermarket (SuburbsLife puffs exhaust from its back)
        public static readonly Vector3 IdleTruck = new Vector3(36f, 0f, 41.5f);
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
            v.Force("Wreck_Van", new Vector3(gate.XMin + 2.65f, 0f, SuburbsLayout.FenceZ + 0.5f), 96f, 1.2f);
            v.TryAdd("Roadblock", new Vector3(gate.XMin + 1.5f, 0f, SuburbsLayout.FenceZ + 3.2f), 8f, 1f, 0.3f, true);

            Jam(v, "heights", -78f, -24f, -1f, -58f, -44f);
            Jam(v, "allee", 62f, 77f, 1f, 0f, 0f);
            // the traveller's car, shot up in its lane (the body and the suitcase lie beside it, SuburbsLayout.Bodies)
            v.TryAdd("Wreck_Kombi", new Vector3(-27f, 0f, -54.3f), 95f, 1.2f, 0.3f, true);
            StreetCars(v);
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
                if (AtCrossing(road, at))
                    continue;
                float yaw = YawOf(direction) + v.Range(-9f, 9f) + (v.Random.Next(4) == 0 ? 180f : 0f);
                v.TryAdd(v.Pick(JamCars), new Vector3(at.x, 0f, at.y), yaw, 1.2f, 0.4f, true);
            }
        }

        // What people do in a garden, each corner as a small group turned like the house: (piece, right, back) in meters
        // from the corner's middle.
        static readonly (string piece, float right, float back, float yaw)[][] Corners =
        {
            // the kitchen garden
            new[] { ("VegBed", -1.2f, 0f, 0f), ("VegBed", 1.2f, 0f, 0f), ("BirdFeeder", 0f, 1.3f, 0f), ("Flower_Patch", 2.6f, 1f, 0f) },
            // sitting outside
            new[] { ("Bench", 0f, 0.8f, 0f), ("Planter_Overgrown", 1.7f, 0.8f, 0f), ("Flower_Patch", -1.6f, 0.6f, 30f), ("Gnome", 1.2f, -0.7f, 20f) },
            // where the children played
            new[] { ("Toys_Pile", 0f, 0f, 20f), ("Bike_KidsFallen", 1.3f, -0.6f, 50f), ("Gnome_Fallen", -1.2f, 0.6f, 0f), ("Bush", 1.4f, 1.2f, 0f) },
            // what was carried out and left
            new[] { ("Couch_Outdoor", 0f, 0.6f, 180f), ("Fridge_Dumped", 2.7f, 0.7f, 200f), ("TrashBin", -1.9f, 0.6f, 0f), ("Trash_Burnt", 0.4f, -1.4f, 0f) },
            // flowers and hens
            new[] { ("Coop", 0f, 0.6f, 180f), ("Flower_Patch", -1.6f, 0.3f, 0f), ("Flower_Patch", 1.7f, 0.2f, 60f), ("Gnome_Green", 1.4f, 1.1f, 160f) },
        };

        // Every lot gets one corner behind the house or beside it and a tree in its back, by the lot's number.
        static void Gardens(Village v)
        {
            for (int n = 0; n < SuburbsLayout.Plots.Length; n++)
            {
                SuburbsLayout.Plot plot = SuburbsLayout.Plots[n];
                if (plot.House == HouseType.Shop)
                    continue;
                Vector3 right = Vector3.Cross(Vector3.up, plot.Front), back = -plot.Front;
                var center = new Vector3(plot.Area.center.x, 0f, plot.Area.center.y);
                float halfRight = Mathf.Abs(right.x) * plot.Area.width * 0.5f + Mathf.Abs(right.z) * plot.Area.height * 0.5f;
                float halfBack = Mathf.Abs(back.x) * plot.Area.width * 0.5f + Mathf.Abs(back.z) * plot.Area.height * 0.5f;
                int placed = 0;
                for (int attempt = 0; attempt < 40 && placed < 2; attempt++)
                {
                    var corner = Corners[(n + placed * 2 + attempt / 5) % Corners.Length];
                    Vector3 middle = center + right * v.Range(-halfRight + 2.2f, halfRight - 2.2f) + back * v.Range(-halfBack + 1.8f, halfBack - 1.6f);
                    int fits = 0;
                    foreach (var (piece, r, b, _) in corner)
                        if (IsFree(middle + right * r + back * b, Room(piece)) && HasRoom(v, piece, middle + right * r + back * b))
                            fits++;
                    if (fits < corner.Length - 1)
                        continue;
                    int added = 0;
                    foreach (var (piece, r, b, yaw) in corner)
                        if (HasRoom(v, piece, middle + right * r + back * b) && v.TryAdd(piece, middle + right * r + back * b, plot.Yaw + yaw + v.Range(-5f, 5f), Room(piece), 0.05f))
                            added++;
                    if (added > 1)
                        placed++;
                }

                for (int attempt = 0; attempt < 12; attempt++)
                {
                    Vector3 tree = center + right * v.Range(-halfRight + 1.5f, halfRight - 1.5f) + back * v.Range(0f, halfBack - 1.5f);
                    if (HasRoom(v, "Tree_Leaf", tree) && v.TryAdd("Tree_Leaf", tree, v.Range(0f, 360f), 1.3f))
                        break;
                }
                // flowers along the front of the house, beside the door
                foreach (float side in new[] { -1f, 1f })
                    v.TryAdd("Flower_Patch", plot.Center + plot.Front * (plot.HouseSize.y * 0.5f + 0.6f) + right * side * (plot.HouseSize.x * 0.5f - 0.7f), v.Range(0f, 360f), 0.4f, 0f);
            }
        }

        // Solid things leave room to walk between them and a fence or a house (of a tree only the trunk counts).
        static bool HasRoom(Village v, string piece, Vector3 p)
        {
            SuburbsKit.Piece info = SuburbsKit.Props[piece];
            if (!info.Solid)
                return true;
            float body = piece.StartsWith("Tree") ? 0.35f : info.Radius;
            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
                if (Grow(b.Footprint, body + WalkWidth).Contains(new Vector2(p.x, p.z)))
                    return false;
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                if (plot.InsideHouse(p, body + WalkWidth))
                    return false;
            foreach (PropSpot s in v.Spots)
            {
                if (!s.Piece.StartsWith("Fence") && !s.Piece.StartsWith("Wall_") && s.Piece != "Hedge")
                    continue;
                Vector3 local = Quaternion.Euler(0f, -s.Yaw, 0f) * (p - s.Position), size = SuburbsKit.Props[s.Piece].Size;
                float x = Mathf.Max(0f, Mathf.Abs(local.x) - size.x * 0.5f), z = Mathf.Max(0f, Mathf.Abs(local.z) - size.z * 0.5f);
                if (x * x + z * z < (body + WalkWidth) * (body + WalkWidth))
                    return false;
            }
            return true;
        }

        static float Room(string piece) => Mathf.Min(SuburbsKit.Props[piece].Radius, 1.1f);

        // Trees stand in groups: thick along the edge of the map, in the park, and in clumps on the free ground.
        static void Trees(Village v)
        {
            int edge = 0;
            for (int attempt = 0; attempt < 2200 && edge < 120; attempt++)
            {
                float along = v.Range(-SuburbsLayout.Half, SuburbsLayout.Half), inward = SuburbsLayout.Half - 2f - v.Range(0f, 6f) * v.Range(0.3f, 1f);
                Vector3 p = v.Random.Next(4) switch
                {
                    0 => new Vector3(along, 0f, inward),
                    1 => new Vector3(inward, 0f, along),
                    2 => new Vector3(along, 0f, -inward),
                    _ => new Vector3(-inward, 0f, along),
                };
                if (InAnyPatch(p, 1f, "park"))
                    continue;
                bool tree = v.Random.NextDouble() < 0.6;
                if ((!tree || HasRoom(v, "Tree_Pine", p)) && v.TryAdd(tree ? "Tree_Pine" : "Bush", p, v.Range(0f, 360f), tree ? 1.2f : 0.7f, 0.5f))
                    edge++;
            }

            int clumps = 0;
            for (int attempt = 0; attempt < 2400 && clumps < 36; attempt++)
            {
                var middle = new Vector3(v.Range(-74f, 74f), 0f, v.Range(-74f, 74f));
                if (InAnyPatch(middle, 1f, "park") || !IsFree(middle, 1.4f) || !HasRoom(v, "Tree_Leaf", middle) || !v.TryAdd("Tree_Leaf", middle, v.Range(0f, 360f), 1.4f, 0.6f))
                    continue;
                clumps++;
                for (int i = 0; i < 6; i++)
                {
                    float angle = v.Range(0f, Mathf.PI * 2f), distance = v.Range(2.2f, 4.5f);
                    Vector3 p = middle + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                    bool tree = i < 2;
                    if (!InAnyPatch(p, 0.5f, "park") && (!tree || HasRoom(v, "Tree_Leaf", p)))
                        v.TryAdd(tree ? (i == 0 ? "Tree_Leaf" : "Tree_Pine") : "Bush", p, v.Range(0f, 360f), tree ? 1.3f : 0.7f, 0.2f);
                }
            }
        }

        // The small green: high grass along fences, walls, trunks and road edges, reed around the pond, rows on the fields.
        static void Greenery(Village v)
        {
            foreach (PropSpot at in v.Spots.ToArray())
            {
                bool line = at.Piece.StartsWith("Fence") || at.Piece.StartsWith("Wall") || at.Piece == "Hedge";
                bool trunk = at.Piece.StartsWith("Tree") || at.Piece.StartsWith("Wreck") || at.Piece == "Shed" || at.Piece == "Pole_Power";
                if (!(line && v.Random.NextDouble() < 0.3) && !(trunk && v.Random.NextDouble() < 0.6))
                    continue;
                float reach = line ? 0.55f : SuburbsKit.Props[at.Piece].Radius * 0.7f + 0.3f;
                Vector3 out_ = Quaternion.Euler(0f, line ? at.Yaw + v.Random.Next(2) * 180f : v.Range(0f, 360f), 0f) * Vector3.forward;
                Vector3 p = at.Position + out_ * reach + Quaternion.Euler(0f, at.Yaw, 0f) * Vector3.right * v.Range(-0.7f, 0.7f);
                p.y = 0f;
                if (IsFree(p, 0.3f))
                    v.Spots.Add(new PropSpot(v.Random.NextDouble() < 0.12 ? "Flower_Patch" : "Grass_Tuft", p, v.Range(0f, 360f)));
            }

            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
                if (b.Id == "pond")
                    for (int i = 0; i < 26; i++)
                    {
                        bool sideways = v.Random.Next(2) == 0;
                        float end = v.Random.Next(2) == 0 ? -0.7f : 0.7f;
                        var p = sideways
                            ? new Vector3(end < 0f ? b.Area.xMin + end : b.Area.xMax + end, 0f, v.Range(b.Area.yMin, b.Area.yMax))
                            : new Vector3(v.Range(b.Area.xMin, b.Area.xMax), 0f, end < 0f ? b.Area.yMin + end : b.Area.yMax + end);
                        if (!v.TryAdd("Reed_Clump", p, v.Range(0f, 360f), 0.5f, 0f))
                            continue;
                        // room beside the pond: it stands on the bank next to it
                        PropSpot reed = v.Spots[v.Spots.Count - 1];
                        Vector2 bank = Pond.Suburbs.Beside(Flat(p), end < 0f ? 0.2f : 0.45f);
                        v.Spots[v.Spots.Count - 1] = new PropSpot(reed.Piece, new Vector3(bank.x, 0f, bank.y), reed.Yaw);
                    }

            foreach (string id in new[] { "field", "field_east" })
            {
                Rect r = System.Array.Find(SuburbsLayout.Patches, p => p.Id == id).Area;
                for (float z = r.yMin + 1f; z < r.yMax - 0.5f; z += 1.6f)
                for (float x = r.xMin + 1.8f; x < r.xMax - 1.4f; x += 3f)
                    if (v.Random.NextDouble() < 0.7)
                        v.TryAdd("Crop_Row", new Vector3(x, 0f, z), 0f, 0.3f, 0f);
            }
        }

        // power poles every 24 m along the Landstrasse, the Allee and the Heights (PowerLines hangs the wires)
        static void Poles(Village v)
        {
            foreach (var (id, side) in new[] { ("landstrasse", -1f), ("allee", 1f), ("heights", 1f) })
            {
                SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                for (float d = 10f; d < road.Length; d += 24f)
                    foreach (float shift in new[] { 0f, 1.5f, -1.5f, 3f, -3f })
                    {
                        road.Sample(d + shift, out Vector2 point, out Vector2 direction);
                        Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.OuterHalfWidth - 0.35f);
                        if (v.TryAdd("Pole_Power", new Vector3(at.x, 0f, at.y), YawOf(direction), 0.3f, 0.2f))
                            break;
                    }
            }
        }

        // hydrants, street signs, letter boxes and bins at the curb
        static void StreetEdge(Village v)
        {
            string[] pieces = { "Bins_Group", "Hydrant", "Sign_Street", "Mailbox_Row", "Bins_Group" };
            int n = 0;
            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
            {
                if (!road.HasRaisedSidewalk)
                    continue;
                for (float d = 13f; d < road.Length - 4f; d += 13f, n++)
                {
                    road.Sample(d, out Vector2 point, out Vector2 direction);
                    float side = n % 2 == 0 ? -1f : 1f;
                    var normal = new Vector2(-direction.y, direction.x) * side;
                    Vector2 at = point + normal * (road.OuterHalfWidth - 0.35f);
                    string piece = pieces[n % pieces.Length];
                    if (BeforeGarage(at) || !v.TryAdd(piece, new Vector3(at.x, 0f, at.y), YawOf(-normal), 0.3f) || SuburbsKit.Props[piece].Size.x < 1.2f)
                        continue;
                    // the wide ones reach further along the curb than their circle
                    foreach (float s in new[] { -0.8f, 0.8f })
                        v.Reserve(new Vector3(at.x + direction.x * s, 0f, at.y + direction.y * s), 0.5f);
                }
            }
        }

        // ----- the twelve small stories (docs/superpowers/specs/2026-12-21-layout-suburbs-entwurf.md), placed by hand -----

        // Placed by the builder next to Generate, which keeps their room free. They may stand on a sidewalk or in a lane.
        public static List<PropSpot> Stories()
        {
            var spots = new List<PropSpot>();
            void Add(string piece, float x, float z, float yaw = 0f)
            {
                var p = new Vector3(x, 0f, z);
                spots.Add(new PropSpot(piece, new Vector3(x, SuburbsLayout.GroundHeight(p), z), yaw));
            }

            // 1 the looted pharmacy: a shelf dragged out of the door, boxes on the sidewalk
            Add("Shelf_Fallen", 8.2f, 19f, 80f); Add("Cart_Overturned", 8.2f, 13.2f, 40f);
            // 2 the barricade at the crossing
            Add("Wreck_Kombi", -10.4f, -49.6f, 98f); Add("Sandbags", -4.4f, -47.6f, 0f); Add("Cones", -6.8f, -50.6f, 30f);
            // 3 the picnic by the pond
            Add("Picnic_Set", -70f, 17.3f, 20f); Add("Bike_KidsFallen", -72.2f, 18.4f, 70f);
            // 4 the crash in the Schulstrasse
            Add("Car_Small", 53.05f, -17.4f, 60f); Add("Cones", 51f, -15.8f, 0f);
            // 5 the camp in the garden of h11
            Add("Tent_Small", 74.6f, -32.6f, 250f); Add("Campfire", 71f, -31.6f, 0f); Add("JerryCans", 73f, -30.4f, 40f);
            // 6 the move that never got finished
            Add("Car_Van", 34f, -54f, 91f); Add("Mattress", 37.6f, -52.1f, 10f); Add("Luggage_Pile", 31f, -52.1f, 0f);
            // 7 fresh graves among the old ones
            Add("Grave_Cross", -31.5f, 3.2f, 90f); Add("Grave_Cross", -31.5f, 5f, 90f); Add("Grave_Cross", -31.5f, 6.8f, 90f);
            foreach (float x in new[] { -37f, -34.8f, -26f, -23.8f })
                foreach (float z in new[] { 1.4f, 7.8f })
                    Add("Grave_Stone", x, z, z < 4f ? 0f : 180f);
            Add("Flower_Patch", -29.8f, 3.2f, 0f);
            // 8 the workshop in the backyard
            Add("Workbench", -7f, 20.6f, 180f); Add("Wreck_Pickup", -9.8f, 14.9f, 5f); Add("Barrels_Group", -5.5f, 17.8f, 0f);
            // 9 the pitch: one goal still standing, one tipped over
            Add("Goal_Post", 57.6f, 38.5f, 90f); Add("Goal_Post", 76.4f, 38.5f, 290f); Add("Luggage_Pile", 62.5f, 35.2f, 30f);
            // 10 the flight to the train
            Add("Luggage_Pile", 47f, 74.6f, 10f); Add("Luggage_Pile", 50.6f, 75f, 200f); Add("Bike_KidsFallen", 52.8f, 74.8f, 0f);
            // 11 the greenhouse in shards
            Add("Greenhouse_Broken", 68.5f, -73.4f, 90f); Add("Coop", 73.1f, -72.6f, 0f); Add("Gnome_Fallen", 70.6f, -72.4f, 40f);
            // 12 the queue at the gas station
            foreach (float x in new[] { -70.5f, -65.2f, -55f })
                Add(x < -70f ? "Car_Kombi" : x < -60f ? "Wreck_Kombi" : "Car_Small", x, -57.8f, 90f);
            Add("JerryCans", -62f, -61.4f, 0f);
            return spots;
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

            foreach (string id in new[] { "landstrasse", "allee", "marktstrasse", "heights" })
            {
                SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                // the streets run on into the forest, the dogs do not
                Vector2 point;
                do
                    road.Sample(Range(5f, road.Length - 5f), out point, out _);
                while (Mathf.Abs(point.x) > SuburbsLayout.Half - 4f || SuburbsLayout.IsSolid(new Vector3(point.x, 0f, point.y)));
                spots.Add(new LifeSpot("Dog", new Vector3(point.x, 0f, point.y)));
            }

            // the two fields, the park, the villas, the allotments, the pitch, the loading yard
            foreach (var area in new[] { new Rect(-50f, -79f, 18f, 16f), new Rect(12f, -79f, 22f, 16f), new Rect(-78f, 14f, 28f, 28f), new Rect(-40f, 62f, 60f, 12f), new Rect(50f, -78f, 28f, 16f), new Rect(56f, 34f, 22f, 9f), new Rect(17f, 39.5f, 30f, 4f) })
                TryIn("Crow", area, 30);

            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                if (road.Kind == RoadKind.Street)
                {
                    road.Sample(road.Length * 0.5f, out Vector2 point, out _);
                    spots.Add(new LifeSpot("Leaves", new Vector3(point.x, 0f, point.y)));
                }

            spots.Add(new LifeSpot("Leaves", new Vector3(0f, 0f, -5f)));

            // pigeons on the square and by the bakery, they lift as one flock
            foreach (var (x, z) in new[] { (-4f, -6f), (-6f, -1.5f) })
                spots.Add(new LifeSpot("Pigeon", new Vector3(x, 0f, z)));

            // rats by the bins, behind the supermarket, at the barn and the gym
            foreach (var (x, z) in new[] { (-10.5f, -8.5f), (22f, 42f), (-14f, -66.5f), (65f, 19f), (-61f, -3f) })
                spots.Add(new LifeSpot("Rat", new Vector3(x, 0f, z)));

            // paper and plastic blowing along the streets
            foreach (var (x, z) in new[] { (-44f, -46f), (40f, -14f), (12f, 24f), (0f, -16f), (-30f, 61.5f) })
                spots.Add(new LifeSpot("Trash", new Vector3(x, 0f, z)));

            // smoke columns over ruins far off, seen from everywhere: a villa, a house in the Allee, the barn
            spots.Add(new LifeSpot("Smoke", new Vector3(-66f, 4f, 72f)));
            spots.Add(new LifeSpot("Smoke", new Vector3(70f, 4f, -25f)));
            spots.Add(new LifeSpot("Smoke", new Vector3(-14f, 5f, -72f)));

            // steam from the drain outlet and the vents on the supermarket roof
            spots.Add(new LifeSpot("Steam", new Vector3(76f, 0.2f, 18f)));
            spots.Add(new LifeSpot("Steam", new Vector3(36f, 5.2f, 34f)));
            return spots;
        }
    }
}
