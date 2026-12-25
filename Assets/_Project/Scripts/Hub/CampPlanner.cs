using System.Collections.Generic;
using Dustline.BaseBuilding;
using UnityEngine;

namespace Dustline.Hub
{
    // Mara's eye for the camp: where a new building fits best, and how all of them would stand in their quarters.
    // Only suggestions, the player decides. Pure logic.
    //
    // A spot is good when the building fits, one can walk from the tent to its door, and every door that could be reached
    // before still can. The dressing counts as it would be with the building there (CampDressingPlan).
    public static class CampPlanner
    {
        public enum Where
        {
            Quarter,   // in its quarter
            Full,      // the quarter is full: the nearest spot outside
            Nowhere    // nothing on the whole plot
        }

        public struct Suggestion
        {
            public Where Where;
            public CampQuarters.Quarter Quarter;
            public int X;
            public int Z;
            public int Rotation;
        }

        // ----- Suggest -----

        // The best spot for a building that does not stand yet.
        public static Suggestion Suggest(BaseLayout layout, CampQuarterPlaces places, string id) => new Plot(layout, places, true).Find(id);

        // One line from Mara for the suggestion; null when there is nothing to say.
        public static string Line(Suggestion s, string buildingId)
        {
            if (s.Quarter == null || s.Where == Where.Nowhere)
                return null;
            if (s.Where == Where.Full)
                return $"The {s.Quarter.Name} is full, so I took the nearest free spot.";
            switch (buildingId)
            {
                case "trader_post": return "By the fire, everyone passes the Trader Post.";
                case "weapon_dealer": return "Next to the other stalls, people like to compare.";
                case "armor_dealer": return "At the end of the row, with room to try things on.";
                case "scrap_dealer": return "Close to the fire. Scrap sells better with a warm seat.";
                case "tailor_tent": return "Right by the washing line, a tailor will like that.";
                case "storage": return "In the Workyard, so the forges have it close.";
                case "weapon_forge": return "By the trough. A forge needs water at hand.";
                case "armor_forge": return "Next to the workshop, all the tools are there.";
                case "clan_post": return "On the way from the fire to the gate, so nobody walks past it.";
                case "container": return "By the gate, so you gear up on the way out.";
                default: return $"It would fit well in the {s.Quarter.Name}.";
            }
        }

        // ----- Tidy up -----

        // New places for all placed buildings, sorted by quarter; decorations stay where they are. Null if there is no way
        // to do it with every door reachable. Uids are kept, so the result goes straight into BaseLayout.TryArrange.
        public static List<PlacedObject> Tidy(BaseLayout layout, CampQuarterPlaces places)
        {
            var order = new List<PlacedObject>();
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                foreach (CampQuarters.Slot slot in quarter.Slots)
                    foreach (PlacedObject placed in layout.Objects)
                        if (placed.definitionId == slot.Building)
                            order.Add(placed);
            if (order.Count == 0)
                return null;

            // The first order gives the nicest camp. In a crowded one a building may take the last spot of another; then
            // other orders are tried, always the same ones for the same camp.
            var random = new System.Random(7);
            for (int attempt = 0; attempt < 12; attempt++)
            {
                List<PlacedObject> result = TidyInOrder(layout, places, order);
                if (result != null)
                    return result;
                for (int i = order.Count - 1; i > 0; i--)
                {
                    int k = random.Next(i + 1);
                    (order[i], order[k]) = (order[k], order[i]);
                }
            }
            return null;
        }

        static List<PlacedObject> TidyInOrder(BaseLayout layout, CampQuarterPlaces places, List<PlacedObject> order)
        {
            var plot = new Plot(layout, places, false);
            var result = new List<PlacedObject>();
            foreach (PlacedObject placed in order)
            {
                Suggestion s = plot.Find(placed.definitionId);
                if (s.Where == Where.Nowhere)
                    return null;
                plot.Add(placed.definitionId, s.X, s.Z, s.Rotation);
                result.Add(new PlacedObject { uid = placed.uid, definitionId = placed.definitionId, x = s.X, z = s.Z, rotation = s.Rotation });
            }
            return result;
        }

        // Can one walk from the tent to the door of everything that has one? For the tests and the log.
        public static bool AllDoorsReachable(BaseLayout layout, CampQuarterPlaces places)
        {
            foreach (int access in new Plot(layout, places, true).Access())
                if (access < 2)
                    return false;
            return true;
        }

        // ----- The plot while planning -----

        class Plot
        {
            struct Candidate
            {
                public int X, Z, Rotation;
                public RectInt Rect;
                public float Cost;
            }

            readonly BaseLayout layout;
            readonly CampQuarterPlaces places;
            readonly CampDressingPlan dressing;
            readonly List<CampPaths.Thing> things = new List<CampPaths.Thing>();
            readonly List<Rect> taken = new List<Rect>();
            readonly List<RectInt> solid = new List<RectInt>();

            public Plot(BaseLayout layout, CampQuarterPlaces places, bool withBuildings)
            {
                this.layout = layout;
                this.places = places;
                dressing = new CampDressingPlan(places);
                foreach (CampPaths.Thing thing in CampPathView.Things(layout))
                    if (withBuildings || string.IsNullOrEmpty(thing.Id) || !layout.IsBuilding(thing.Id))
                        things.Add(thing);
            }

            public void Add(string id, int x, int z, int rotation) => things.Add(ThingAt(id, x, z, rotation));

            CampPaths.Thing ThingAt(string id, int x, int z, int rotation)
            {
                layout.TryGetBounds(id, x, z, rotation, out RectInt rect);
                return new CampPaths.Thing { Id = id, Rect = rect, Rotation = rotation, HasDoor = true };
            }

            public Suggestion Find(string id)
            {
                var none = new Suggestion { Where = Where.Nowhere };
                if (!CampQuarters.TryGetSlot(id, out CampQuarters.Quarter quarter, out CampQuarters.Slot slot))
                    return none;

                none.Quarter = quarter;
                Vector2Int anchor = places.At(quarter.Id);
                List<int> before = Access();
                RectInt[] reserved = Reserved(id);
                layout.TryGetBounds(id, anchor.x + slot.Cell.x, anchor.y + slot.Cell.y, slot.Rotation, out RectInt ideal);

                List<Candidate> inside = new List<Candidate>(), outside = new List<Candidate>();
                // only fronts one can see: 0 opens toward the camera on the left, 1 on the right
                for (int rotation = 0; rotation < 2; rotation++)
                    for (int z = 0; z < layout.Depth; z++)
                        for (int x = 0; x < layout.Width; x++)
                        {
                            if (!layout.TryGetBounds(id, x, z, rotation, out RectInt rect) || !Fits(rect))
                                continue;
                            var c = new Candidate { X = x, Z = z, Rotation = rotation, Rect = rect };
                            c.Cost = Vector2.Distance(rect.center, ideal.center) + (rotation == slot.Rotation ? 0f : 1.5f) + Crowding(rect, reserved);
                            // nothing is ever put on the fire place, the workshop or the map table (CampRoom)
                            if (CoversHeart(rect, rotation, out int pieces))
                                continue;
                            c.Cost += pieces * 0.6f;
                            if (CampQuarters.OnGround(quarter, anchor, rect.center))
                                inside.Add(c);
                            else
                                outside.Add(c);
                        }

                foreach ((List<Candidate> list, Where where) in new[] { (inside, Where.Quarter), (outside, Where.Full) })
                {
                    list.Sort(Compare);
                    foreach (Candidate c in list)
                        if (IsGood(id, c, before))
                            return new Suggestion { Where = where, Quarter = quarter, X = c.X, Z = c.Z, Rotation = c.Rotation };
                }
                return none;
            }

            // the same order every time, also for equal costs
            static int Compare(Candidate a, Candidate b)
            {
                int byCost = a.Cost.CompareTo(b.Cost);
                if (byCost != 0)
                    return byCost;
                int byZ = a.Z.CompareTo(b.Z);
                if (byZ != 0)
                    return byZ;
                return a.X != b.X ? a.X.CompareTo(b.X) : a.Rotation.CompareTo(b.Rotation);
            }

            bool Fits(RectInt rect)
            {
                if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > layout.Width || rect.yMax > layout.Depth)
                    return false;
                foreach (RectInt obstacle in layout.Obstacles)
                    if (rect.Overlaps(obstacle))
                        return false;
                foreach (CampPaths.Thing thing in things)
                    if (rect.Overlaps(thing.Rect))
                        return false;
                return true;
            }

            // The spots of the buildings that do not stand yet: better not to take them.
            RectInt[] Reserved(string except)
            {
                var list = new List<RectInt>();
                foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                    foreach (CampQuarters.Slot slot in quarter.Slots)
                    {
                        bool stands = slot.Building == except;
                        foreach (CampPaths.Thing thing in things)
                            stands |= thing.Id == slot.Building;
                        Vector2Int cell = places.At(quarter.Id) + slot.Cell;
                        if (!stands && layout.TryGetBounds(slot.Building, cell.x, cell.y, slot.Rotation, out RectInt rect))
                            list.Add(rect);
                    }
                return list.ToArray();
            }

            // Wall to wall looks cramped and closes ways; one cell between is enough.
            float Crowding(RectInt rect, RectInt[] reserved)
            {
                float cost = 0f;
                var wide = new RectInt(rect.xMin - 1, rect.yMin - 1, rect.width + 2, rect.height + 2);
                foreach (CampPaths.Thing thing in things)
                    if (thing.HasDoor && wide.Overlaps(thing.Rect))
                        cost += 1.5f;
                foreach (RectInt spot in reserved)
                    if (rect.Overlaps(spot))
                        cost += 4f;
                return cost;
            }

            // How many dressing pieces that are there now would have to move, and is the heart of a quarter among them?
            bool CoversHeart(RectInt rect, int rotation, out int pieces)
            {
                pieces = 0;
                bool heart = false;
                Rect clear = CampDressingPlan.KeepClear(rect, rotation, true);
                foreach (CampDressingPlan.Entry e in dressing.Entries)
                {
                    if (!e.Visible || !clear.Overlaps(e.Area))
                        continue;
                    pieces++;
                    heart |= CampDressingPlan.IsHeart(e.Piece);
                }
                return heart;
            }

            bool IsGood(string id, Candidate c, List<int> before)
            {
                things.Add(new CampPaths.Thing { Id = id, Rect = c.Rect, Rotation = c.Rotation, HasDoor = true });
                List<int> after = Access();
                things.RemoveAt(things.Count - 1);

                if (after[after.Count - 1] < 2)
                    return false;
                for (int i = 0; i < before.Count; i++)
                    if (after[i] < before[i])
                        return false;
                return true;
            }

            // For everything with a door, in the order of things: 2 = the door can be reached, 1 = only another side,
            // 0 = walled in. Leaves the dressing as it is with these things.
            public List<int> Access()
            {
                taken.Clear();
                foreach (CampPaths.Thing thing in things)
                    if (!string.IsNullOrEmpty(thing.Id))
                        taken.Add(CampDressingPlan.KeepClear(thing.Rect, thing.Rotation, thing.HasDoor));
                dressing.Apply(taken);

                solid.Clear();
                foreach (CampPaths.Thing thing in things)
                    solid.Add(thing.Rect);
                dressing.Blocked(solid);
                bool[] blocked = CampPaths.Rasterize(layout.Width, layout.Depth, solid);
                bool[] reached = CampPaths.Reachable(layout.Width, layout.Depth, blocked, CampPaths.HomeDoor);

                var access = new List<int>();
                foreach (CampPaths.Thing thing in things)
                    if (thing.HasDoor)
                        access.Add(AccessOf(thing, reached));
                return access;
            }

            int AccessOf(CampPaths.Thing thing, bool[] reached)
            {
                if (Reached(CampPaths.FrontCell(thing.Rect, thing.Rotation), reached))
                    return 2;
                for (int x = thing.Rect.xMin; x < thing.Rect.xMax; x++)
                    if (Reached(new Vector2Int(x, thing.Rect.yMin - 1), reached) || Reached(new Vector2Int(x, thing.Rect.yMax), reached))
                        return 1;
                for (int z = thing.Rect.yMin; z < thing.Rect.yMax; z++)
                    if (Reached(new Vector2Int(thing.Rect.xMin - 1, z), reached) || Reached(new Vector2Int(thing.Rect.xMax, z), reached))
                        return 1;
                return 0;
            }

            bool Reached(Vector2Int c, bool[] reached) =>
                c.x >= 0 && c.y >= 0 && c.x < layout.Width && c.y < layout.Depth && reached[c.x + c.y * layout.Width];
        }
    }
}
