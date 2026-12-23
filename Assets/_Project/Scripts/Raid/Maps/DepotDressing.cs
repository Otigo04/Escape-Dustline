#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The clutter of Tungelheim Depot, generated from a seed: fences and walls (DepotLayout.Walls), telegraph poles, street
    // lamps, freight in the goods yard, scrap and sleepers in the yards, coal, flowers in the town, birches behind the
    // Nordstern and in the east, weeds in the ballast. Never on rails, a road, in a building or on a sidings lane, never on
    // a container, an exit, a squad post, a quest place or a story prop. Same seed, same depot.
    public static class DepotDressing
    {
        public const int Seed = 415;
        const int Clumps = 58;

        // where the wagons are moved and people have to find their way: only weeds
        static readonly Rect Yard = new Rect(-3f, -67f, 78f, 34f);
        // the fight with the Switchman: nothing but what the layout puts there
        const float ArenaClear = DepotPlan.ArenaRadius + 0.5f;

        static List<PropSpot> cache;

        // a fresh list of the same spots
        public static List<PropSpot> Generate()
        {
            cache ??= Make();
            return new List<PropSpot>(cache);
        }

        static List<PropSpot> Make()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<PropSpot>();

            foreach (ValeriaLayout.WallLine wall in DepotLayout.Walls)
                Line(spots, wall.Piece, wall.From, wall.To);
            Along(spots, "Pole_Power", "service_road", 1f, 20f, 1.4f, 90f);
            Along(spots, "Pole_Power", "garden_path", -1f, 19f, 1.6f, 90f);
            Along(spots, "Depot_Lamp", "station_street", 1f, 17f, 0.7f, 0f);
            Along(spots, "Depot_Lamp", "north_street", -1f, 15f, 0.7f, 0f);

            void Scatter(string piece, float x, float z, float gap)
            {
                var p = new Vector3(x, 0f, z);
                if (Free(p, RoomFor(piece) + gap, spots) && !(Soft(piece) && Hard(p)))
                    spots.Add(new PropSpot(piece, p, Next(0f, 360f)));
            }

            // tries times somewhere in the area; things that were put down lie along x or z
            void Strew(float xMin, float zMin, float xMax, float zMax, int tries, float gap, params string[] pieces)
            {
                for (int i = 0; i < tries; i++)
                {
                    string piece = pieces[random.Next(pieces.Length)];
                    var p = new Vector3(Next(xMin, xMax), 0f, Next(zMin, zMax));
                    if (!Free(p, RoomFor(piece) + gap, spots))
                        continue;
                    var spot = new PropSpot(piece, p, Soft(piece) ? Next(0f, 360f) : random.Next(4) * 90f + Next(-7f, 7f));
                    if (Soft(piece) || !LeavesSlit(spot, spots))
                        spots.Add(spot);
                }
            }

            // freight and mail: the delivery yard, the apron of the dock, the forecourt
            Strew(-60f, -57f, -26.5f, -44.5f, 70, 0.7f, "Crates_Stack", "Barrels_Group", "Depot_LuggageCart", "Depot_Luggage_A", "Crates_Stack");
            Strew(-66f, -32f, -33f, -28.5f, 30, 0.5f, "Crates_Stack", "Barrels_Group");
            Strew(-74f, -67f, -47f, -52f, 40, 0.7f, "Depot_Luggage_A", "Depot_Luggage_C", "Crates_Stack", "TrashBin", "Depot_LuggageCart");
            // around the marshalling yard: spare wheels, rails, sleepers
            Strew(-18f, -69f, -3f, -30f, 90, 0.8f, "Depot_SleeperPile", "Depot_WheelSets", "Barrels_Group", "Depot_CoalHeap_B", "Trash_Burnt", "Depot_RailStack");
            Strew(0f, -33.4f, 74f, -29.6f, 60, 0.6f, "Depot_SleeperPile", "Barrels_Group", "Crates_Stack", "JerryCans");
            Strew(72f, -68f, 82f, -44f, 40, 0.8f, "Depot_WheelSets", "Depot_SleeperPile", "Barrels_Group", "Trash_Burnt");
            // the coal yard: what fell off the hoppers
            Strew(-85f, 15f, -43.5f, 53f, 110, 0.9f, "Depot_CoalHeap_B", "Barrels_Group", "Depot_CoalHeap_B", "Depot_WheelSets", "JerryCans", "Depot_SleeperPile");
            // the gangers, and the engine shed yard south of the turntable
            Strew(48f, -17f, 82f, -2.5f, 50, 0.8f, "Depot_SleeperPile", "Barrels_Group", "JerryCans", "Depot_RailStack");
            Strew(46.6f, 13.6f, 70f, 27f, 50, 0.9f, "Depot_WheelSets", "Depot_CoalHeap_B", "Barrels_Group", "Depot_SleeperPile");
            // between station and town: flowers in tubs, benches, what the travellers left
            foreach (var (xMin, zMin, xMax, zMax) in new[] { (-26.6f, 20.6f, -18f, 40f), (18f, 20.6f, 36f, 38f) })
            {
                Strew(xMin, zMin, xMax, zMax, 26, 0.7f, "Depot_Planter", "Depot_Bench", "Depot_Luggage_C", "Depot_Planter");
                Strew(xMin, zMin, xMax, zMax, 40, 0.1f, "Tree_Leaf", "Bush", "Flower_Patch", "Bush");
            }
            Strew(3f, 47f, 27.5f, 70.5f, 24, 1.2f, "Depot_Planter", "Depot_Bench", "TrashBin");

            // birches behind the Nordstern and the hotel, along the east edge and behind the coal yard: north and east of
            // whoever walks there, so they never hide him
            for (int i = 0; i < 2600; i++)
            {
                bool north = Next(0f, 1f) < 0.6f;
                float x = north ? Next(-87f, 60f) : Next(83.6f, 87f), z = north ? Next(83.4f, 87f) : Next(-32f, 87f);
                Scatter(Next(0f, 1f) < 0.62f ? "Tree_Leaf" : "Bush", x, z, 0.1f);
            }
            void Grove(float xMin, float zMin, float xMax, float zMax, int tries)
            {
                for (int i = 0; i < tries; i++)
                    Scatter(Next(0f, 1f) < 0.5f ? "Tree_Leaf" : Next(0f, 1f) < 0.7f ? "Bush" : "Tree_Pine", Next(xMin, xMax), Next(zMin, zMax), 0.5f);
            }
            Grove(-87f, 75f, -8f, 83f, 90);
            Grove(-87f, -50f, -67f, -24f, 60);
            Grove(72f, 12f, 87f, 34f, 40);
            Grove(74f, 66f, 87f, 87f, 40);
            Grove(28f, 72f, 50f, 87f, 40);
            Grove(-45f, 20f, -33f, 24f, 16);
            Grove(-50f, 42f, -44f, 56f, 20);

            // elsewhere bushes in clumps with high grass around them
            for (int i = 0, clumps = 0; i < 3000 && clumps < Clumps; i++)
            {
                var middle = new Vector3(Next(-86f, 86f), 0f, Next(-86f, 86f));
                string first = Next(0f, 1f) < 0.94f ? "Bush" : "Tree_Fallen";
                if (Hard(middle) || !Free(middle, RoomFor(first) + 0.2f, spots))
                    continue;
                clumps++;
                spots.Add(new PropSpot(first, middle, Next(0f, 360f)));
                for (int k = 0; k < 10; k++)
                {
                    float angle = Next(0f, Mathf.PI * 2f), distance = Next(1.2f, 3.6f);
                    Scatter(k < 3 ? "Bush" : k < 8 ? "Grass_Tuft" : "Flower_Patch", middle.x + Mathf.Cos(angle) * distance, middle.z + Mathf.Sin(angle) * distance, 0f);
                }
            }

            // nobody weeds the sidings any more: grass between the sleepers of everything the fast trains do not use
            foreach (DepotLayout.Track track in DepotLayout.Tracks)
            {
                if (track.Tram || track.Points[0].x < -DepotLayout.Half && track.Id != "nordstern")
                    continue;
                for (float d = 1f; d < track.Line.Length; d += Next(1.6f, 4.4f))
                {
                    track.Line.Sample(d, out Vector2 at, out Vector2 way);
                    at += new Vector2(-way.y, way.x) * Next(-1.6f, 1.6f);
                    var p = new Vector3(at.x, 0f, at.y);
                    if (Fits(p, 0.3f, true) && !OnFastTrack(at))
                        spots.Add(new PropSpot(Next(0f, 1f) < 0.12f ? "Flower_Patch" : "Grass_Tuft", p, Next(0f, 360f)));
                }
            }

            // high grass and flowers at the foot of fences, walls and trunks
            foreach (PropSpot at in spots.ToArray())
            {
                bool line = at.Piece.StartsWith("Fence") || at.Piece.StartsWith("Wall") || at.Piece == "Hedge";
                if (!line && at.Piece != "Tree_Leaf" && at.Piece != "Depot_SleeperPile" || Next(0f, 1f) < 0.5f)
                    continue;
                float reach = line ? 0.75f : DepotKit.Info(at.Piece).Radius * 0.7f;
                Vector2 off = DepotLayout.Turn(new Vector2(line ? Next(-0.8f, 0.8f) : 0f, reach), line ? at.Yaw + random.Next(2) * 180f : Next(0f, 360f));
                Vector3 p = at.Position + new Vector3(off.x, 0f, off.y);
                if (Fits(p, 0.35f, false) && !Hard(p))
                    spots.Add(new PropSpot(Next(0f, 1f) < 0.2f ? "Flower_Patch" : "Grass_Tuft", p, Next(0f, 360f)));
            }

            return spots;
        }

        // Would the player see a way between this and what stands there already that he does not fit through?
        static bool LeavesSlit(PropSpot s, List<PropSpot> spots)
        {
            foreach (DepotCheck.Box own in DepotCheck.Of(s.Piece, s.Position.x, s.Position.z, s.Yaw, null))
                foreach (PropSpot other in spots)
                    if (!Soft(other.Piece) && DepotKit.Info(other.Piece).Solid)
                        foreach (DepotCheck.Box b in DepotCheck.Of(other.Piece, other.Position.x, other.Position.z, other.Yaw, null))
                            if (DepotCheck.Box.Slit(own, b))
                                return true;
            return false;
        }

        static bool OnFastTrack(Vector2 p)
        {
            foreach (float z in new[] { DepotPlan.FreightZ, DepotPlan.MainZ, DepotPlan.PlatformZ })
                if (Mathf.Abs(p.y - z) < 2f)
                    return true;
            return false;
        }

        // things that grow
        static bool Soft(string piece) => piece == "Bush" || piece == "Grass_Tuft" || piece == "Flower_Patch" || piece.StartsWith("Tree_");

        // Poles or lamps beside a road, every step meters, a little to and fro where something is in the way. turn: their
        // yaw against the direction of the road (PowerLines hangs the wires between poles).
        static void Along(List<PropSpot> spots, string piece, string id, float side, float step, float gap, float turn)
        {
            SuburbsLayout.Road road = System.Array.Find(DepotLayout.Roads, r => r.Id == id);
            for (float d = 5f; d < road.Length - 3f; d += step)
                foreach (float shift in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f, 6f, -6f, 7.5f, -7.5f })
                {
                    road.Sample(d + shift, out Vector2 point, out Vector2 direction);
                    Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.OuterHalfWidth + gap);
                    var p = new Vector3(at.x, 0f, at.y);
                    if (!Fits(p, 0.9f, false) || Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > DepotLayout.Half - 1.5f || (at - new Vector2(DepotPlan.Turntable.x, DepotPlan.Turntable.z)).magnitude < 23f || NearAny(p, spots, 1.8f))
                        continue;
                    spots.Add(new PropSpot(piece, p, Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg + turn - 90f));
                    break;
                }
        }

        static bool NearAny(Vector3 p, List<PropSpot> spots, float distance)
        {
            foreach (PropSpot s in spots)
                if (Flat(s.Position, p) < distance)
                    return true;
            return false;
        }

        // the fallen tree reaches further to one side than its size says
        static float RoomFor(string piece) => DepotKit.Info(piece).Radius + (piece == "Tree_Fallen" ? 0.6f : 0f);

        static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // a fence or wall as pieces side by side, each turned along the line
        static void Line(List<PropSpot> spots, string piece, Vector2 from, Vector2 to)
        {
            float length = DepotKit.Info(piece).Size.x;
            Vector2 dir = (to - from).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f;
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / length));
            for (int i = 0; i < n; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, (i + 0.5f) / n);
                spots.Add(new PropSpot(piece, new Vector3(at.x, 0f, at.y), yaw));
            }
        }

        // asphalt, cobbles, tiles or the platform: nothing grows there
        static bool Hard(Vector3 p)
        {
            foreach (SuburbsLayout.Patch patch in DepotLayout.Patches)
                if ((patch.Kind == PatchKind.Asphalt || patch.Kind == PatchKind.Paving) && patch.Area.Contains(new Vector2(p.x, p.z)))
                    return true;
            return false;
        }

        // Room for something small or placed by hand: closer to things than Free allows, but never in the way.
        public static bool Fits(Vector3 p, float radius, bool onRails) => Room(p, radius, 0f, onRails);

        // room for a piece of this radius: also away from what matters and from everything placed already
        public static bool Free(Vector3 p, float radius, List<PropSpot> placed)
        {
            if (!Room(p, radius, 1f, false) || Yard.Contains(new Vector2(p.x, p.z)))
                return false;
            foreach (PropSpot other in placed)
                if (Flat(p, other.Position) < radius + RoomFor(other.Piece))
                    return false;
            return true;
        }

        // generous: 0 only keeps out of things, 1 leaves room to walk and fight around them
        static bool Room(Vector3 p, float radius, float generous, bool onRails)
        {
            var flat = new Vector2(p.x, p.z);
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > DepotLayout.Half - Mathf.Max(0.5f, radius * 0.7f))
                return false;
            if (!onRails && DepotLayout.ToTrack(flat) < DepotLayout.BallastWidth * 0.5f + 0.4f + radius)
                return false;
            foreach (SuburbsLayout.Road road in DepotLayout.Roads)
                if (road.DistanceTo(flat) < (generous > 0f ? road.OuterHalfWidth + 0.4f : road.HalfWidth) + radius)
                    return false;
            // both crossings stay open to the eye
            foreach (float x in new[] { DepotPlan.CrossingWest, DepotPlan.CrossingEast })
                if (Mathf.Abs(p.x - x) < 5f + radius && p.z > DepotPlan.FreightZ - 6f && p.z < DepotPlan.PlatformZ + 5f && !onRails)
                    return false;
            if ((flat - new Vector2(DepotPlan.Turntable.x, DepotPlan.Turntable.z)).magnitude < ArenaClear + radius || DepotLayout.InStalls(flat, radius + 0.6f + generous * 0.6f))
                return false;
            foreach (DepotLayout.Floor f in DepotLayout.Floors)
                if (Grow(f.Area, radius + 0.5f + generous * 0.6f).Contains(flat))
                    return false;
            foreach (DepotLayout.Structure s in DepotLayout.Structures)
            {
                if (s.Inside(p, radius + 0.6f + generous))
                    return false;
                for (int i = 0; i < s.Doors.Length; i++)
                    if (Flat(p, s.Door(i)) < radius + s.Doors[i].Width * 0.5f + 1.5f)
                        return false;
            }
            foreach (DepotLayout.ContainerSpot c in DepotLayout.Containers)
                if (Flat(p, new Vector3(c.X, 0f, c.Z)) < radius + 1.2f + generous * 0.6f)
                    return false;
            foreach (ValeriaLayout.Exit e in DepotLayout.Exits)
                if (Flat(p, e.Position) < radius + 2.6f + generous * 2f)
                    return false;
            foreach (HarvestLayout.Place place in DepotLayout.QuestPlaces)
                if ((flat - place.At).magnitude < radius + 1.5f + generous)
                    return false;
            foreach (DepotLayout.Squad s in DepotLayout.Squads)
            {
                if ((flat - new Vector2(s.Position.x, s.Position.z)).magnitude < radius + 1.5f + generous * 1.5f)
                    return false;
                foreach (Vector3 w in s.Waypoints)
                    if ((flat - new Vector2(w.x, w.z)).magnitude < radius + 1.2f)
                        return false;
            }
            foreach (ValeriaLayout.Prop prop in DepotLayout.Props)
                if (Hits(prop, flat, radius + 0.35f + generous * 0.4f))
                    return false;
            foreach (ValeriaLayout.Prop prop in DepotLayout.LineProps)
                if (Hits(prop, flat, radius + 0.35f + generous * 0.4f))
                    return false;
            foreach (var (at, _) in DepotLayout.Buffers)
                if ((flat - at).magnitude < radius + 1.7f)
                    return false;
            foreach (Vector2 start in DepotLayout.PlayerStarts)
                if ((flat - start).magnitude < radius + 3f + generous)
                    return false;
            foreach (Vector2 spot in DepotLayout.ReinforcementSpots)
                if ((flat - spot).magnitude < radius + 1.5f)
                    return false;
            return true;
        }

        static bool Hits(ValeriaLayout.Prop prop, Vector2 p, float gap)
        {
            Vector2 local = DepotLayout.Turn(new Vector2(p.x - prop.X, p.y - prop.Z), -prop.Yaw);
            foreach (Rect r in DepotKit.Footprint(prop.Piece))
                if (Grow(r, gap).Contains(local))
                    return true;
            return false;
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);
    }
}
#endif
