using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The clutter of Valeria Village, generated from a seed: the walls and fences of ValeriaLayout.Walls, the
    // orchard, the forest edge in the north and east, clumps of bushes, reed, crops, power poles, small stories. Never on a road, in a building, on a container, an exit, a squad
    // post or a hand-placed prop (ValeriaLayout.Props). Same seed, same village.
    public static class ValeriaDressing
    {
        public const int Seed = 1871;

        static readonly string[] Trees = { "Tree_Leaf", "Tree_Leaf", "Tree_Pine" };

        const int Clumps = 22;

        static readonly Rect[] Orchards = { new Rect(-54f, -14f, 27f, 14f) };

        public static List<PropSpot> Generate()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<PropSpot>();

            // the farm walls, churchyard, pasture, guard post, scrapyard and hedges, with their gates
            foreach (ValeriaLayout.WallLine wall in ValeriaLayout.Walls)
                Fence(spots, wall.Piece, wall.From, wall.To);

            spots.AddRange(Stories());
            Poles(spots);

            // the kitchen garden, trampled in the middle
            Add(spots, "VegBed", -27.5f, 26.5f, 0f);
            Add(spots, "VegBed", -27.5f, 29f, 0f);
            Add(spots, "VegBed", -21.5f, 26.5f, 0f);
            Add(spots, "VegBed", -21.5f, 29f, 0f);
            Add(spots, "Clothesline", -17f, 28.5f, 0f);
            Add(spots, "Bench", -1.6f, 7.6f, 270f);
            Add(spots, "Bicycle", -10.5f, 27.5f, 60f);
            Add(spots, "TrashBin", -8f, 27.5f, 0f);
            Add(spots, "Mailbox", -9.6f, 16.2f, 180f);
            Add(spots, "FireBarrel", 22.5f, -9f, 0f);

            // the orchard: leaf trees in a 5 m grid, some long gone
            foreach (Rect area in Orchards)
                for (float x = area.xMin + 2.5f; x < area.xMax; x += 5f)
                for (float z = area.yMin + 2f; z < area.yMax; z += 5f)
                {
                    var p = new Vector3(x + Next(-0.4f, 0.4f), 0f, z + Next(-0.4f, 0.4f));
                    if (Next(0f, 1f) < 0.85f && Free(p, ValeriaKit.Info("Tree_Leaf").Radius, spots, 0.6f))
                        spots.Add(new PropSpot("Tree_Leaf", p, Next(0f, 360f)));
                }

            // the gates and barriers across the road ends that lead nowhere else (SuburbsLayout.Road.CapEnd)
            spots.AddRange(RoadEnds.CapSpots(ValeriaLayout.Roads, true));

            // the forest edge in the north and east, thick with undergrowth
            for (int i = 0; i < 1500; i++)
            {
                bool north = Next(0f, 1f) < 0.65f;
                float x = north ? Next(-54f, 54f) : Next(46f, 54f);
                float z = north ? Next(45f, 54f) : Next(20f, 45f);
                string piece = Next(0f, 1f) < 0.6f ? Trees[random.Next(Trees.Length)] : "Bush";
                Scatter(piece, x, z, 0.1f);
            }

            // elsewhere only bushes, in clumps with high grass around them: trees on the camera side would hide the player
            for (int i = 0, clumps = 0; i < 400 && clumps < Clumps; i++)
            {
                var middle = new Vector3(Next(-53f, 53f), 0f, Next(-53f, 43f));
                if (!Free(middle, 0.9f, spots))
                    continue;
                clumps++;
                spots.Add(new PropSpot(Next(0f, 1f) < 0.94f ? "Bush" : "Tree_Fallen", middle, Next(0f, 360f)));
                for (int k = 0; k < 9; k++)
                {
                    float angle = Next(0f, Mathf.PI * 2f), distance = Next(1.2f, 3.4f);
                    Scatter(k < 3 ? "Bush" : k < 8 ? "Grass_Tuft" : "Flower_Patch", middle.x + Mathf.Cos(angle) * distance, middle.z + Mathf.Sin(angle) * distance, 0f);
                }
            }

            // high grass and flowers at the foot of walls, fences and trunks
            foreach (PropSpot at in spots.ToArray())
            {
                bool line = at.Piece.StartsWith("Fence") || at.Piece.StartsWith("Wall") || at.Piece == "Hedge";
                if (!(line && Next(0f, 1f) < 0.55f) && !(at.Piece.StartsWith("Tree") && Next(0f, 1f) < 0.5f))
                    continue;
                float reach = line ? 0.6f : ValeriaKit.Info(at.Piece).Radius * 0.6f;
                Vector3 p = at.Position + Quaternion.Euler(0f, line ? at.Yaw + random.Next(2) * 180f : Next(0f, 360f), 0f) * Vector3.forward * reach +
                            Quaternion.Euler(0f, at.Yaw, 0f) * Vector3.right * Next(-0.8f, 0.8f);
                if (Fits(p, 0.3f))
                    spots.Add(new PropSpot(Next(0f, 1f) < 0.15f ? "Flower_Patch" : "Grass_Tuft", p, Next(0f, 360f)));
            }

            // reed around the pond
            foreach (SuburbsLayout.Blocker b in ValeriaLayout.Blockers)
                if (b.Id == "pond")
                    for (int i = 0; i < 30; i++)
                    {
                        bool sideways = random.Next(2) == 0, low = random.Next(2) == 0;
                        var p = sideways
                            ? new Vector3(low ? b.Area.xMin - 0.6f : b.Area.xMax + 0.6f, 0f, Next(b.Area.yMin, b.Area.yMax))
                            : new Vector3(Next(b.Area.xMin, b.Area.xMax), 0f, low ? b.Area.yMin - 0.6f : b.Area.yMax + 0.6f);
                        // room beside the pond: then it stands on the bank next to it
                        Vector2 bank = Pond.Valeria.Beside(new Vector2(p.x, p.z), low ? 0.2f : 0.45f);
                        if (Fits(p, 0.5f))
                            spots.Add(new PropSpot("Reed_Clump", new Vector3(bank.x, 0f, bank.y), Next(0f, 360f)));
                    }

            // rows on the fields
            foreach (SuburbsLayout.Patch patch in ValeriaLayout.Patches)
                if (patch.Kind == PatchKind.Field)
                    for (float z = patch.Area.yMin + 0.9f; z < patch.Area.yMax - 0.4f; z += 1.4f)
                    for (float x = patch.Area.xMin + 1.7f; x < patch.Area.xMax - 1.4f; x += 3f)
                        if (Next(0f, 1f) < 0.75f && Fits(new Vector3(x, 0f, z), 0.8f))
                            spots.Add(new PropSpot("Crop_Row", new Vector3(x, 0f, z), 0f));

            void Scatter(string piece, float x, float z, float gap)
            {
                var p = new Vector3(x, 0f, z);
                if (Free(p, ValeriaKit.Info(piece).Radius + gap, spots))
                    spots.Add(new PropSpot(piece, p, Next(0f, 360f)));
            }

            FenceRun.Join(spots);
            return spots;
        }

        // The small stories the layout's props do not tell yet (docs/superpowers/specs/2026-12-21-layout-valeria-entwurf.md).
        public static List<PropSpot> Stories()
        {
            var spots = new List<PropSpot>();
            // 3 the looted store
            Add(spots, "Shelf_Fallen", -9.6f, 15.9f, 12f);
            // 4 the churchyard: old stones in two rows, fresh graves by the south gate
            foreach (float x in new[] { -24.5f, -22.4f, -20.3f, -14.6f, -12.4f })
            {
                Add(spots, "Grave_Stone", x, -7.4f, 180f);
                if (x < -20f)
                    Add(spots, "Grave_Stone", x, -10.6f, 180f);
            }
            Add(spots, "Grave_Cross", -14.4f, -12.4f, 0f);
            Add(spots, "Grave_Cross", -12.4f, -12.4f, 0f);
            Add(spots, "Flower_Patch", -13.4f, -11f, 0f);
            // 6 the picnic in the orchard
            Add(spots, "Picnic_Set", -49.5f, -5f, 25f);
            Add(spots, "Bike_KidsFallen", -48.8f, -2.5f, 60f);
            // 7 the camp in the kitchen garden
            Add(spots, "Mattress", -24.5f, 29.6f, 5f);
            Add(spots, "JerryCans", -26f, 30.2f, 30f);
            // 8 what fell off the hay cart
            Add(spots, "HayBale", 8.6f, -37.6f, 60f);
            // 9 the scarecrow in the wheat
            Add(spots, "Scarecrow", 50f, -39f, 200f);
            // 10 the barrier of the guard post
            Add(spots, "Workbench", 22f, 11.4f, 0f);
            // 11 the stand with a view of the camp
            Add(spots, "Hunting_Stand", 24.6f, 29f, 60f);
            // 12 refugees gave up here
            Add(spots, "Luggage_Pile", -5.6f, 44f, 40f);
            // hens by the farmhouse
            Add(spots, "Coop", 20.6f, -31.4f, 180f);
            // and the places between the houses
            spots.AddRange(ValeriaScenes.Spots());
            return spots;
        }

        // power poles along the country road and through the village (PowerLines hangs the wires)
        static void Poles(List<PropSpot> spots)
        {
            foreach (var (id, side) in new[] { ("country_road", 1f), ("village_street", -1f) })
            {
                SuburbsLayout.Road road = System.Array.Find(ValeriaLayout.Roads, r => r.Id == id);
                for (float d = 26f; d < road.Length - 6f; d += 20f)
                    foreach (float shift in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f })
                    {
                        road.Sample(d + shift, out Vector2 point, out Vector2 direction);
                        Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.OuterHalfWidth + 0.7f);
                        var p = new Vector3(at.x, 0f, at.y);
                        if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) > ValeriaLayout.Half - 1f || !Fits(p, 0.5f) || NearAny(p, spots, 1.2f))
                            continue;
                        spots.Add(new PropSpot("Pole_Power", p, Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg));
                        break;
                    }
            }
        }

        static bool NearAny(Vector3 p, List<PropSpot> spots, float distance)
        {
            foreach (PropSpot s in spots)
                if ((s.Position - p).sqrMagnitude < distance * distance)
                    return true;
            return false;
        }

        // Room for something small or placed by hand: closer to things than Free allows, but never in the way.
        public static bool Fits(Vector3 p, float radius)
        {
            var flat = new Vector2(p.x, p.z);
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > ValeriaLayout.Half - 0.5f)
                return false;
            foreach (SuburbsLayout.Road road in ValeriaLayout.Roads)
                if (road.DistanceTo(flat) < road.HalfWidth + radius)
                    return false;
            foreach (SuburbsLayout.Patch patch in ValeriaLayout.Patches)
                if ((patch.Kind == PatchKind.Paving || patch.Kind == PatchKind.Asphalt) && patch.Area.Contains(flat))
                    return false;
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
            {
                if (s.Inside(p, radius + 0.1f))
                    return false;
                if (s.Enterable && Vector3.Distance(p, s.Door) < radius + 1.8f)
                    return false;
            }
            foreach (SuburbsLayout.Blocker b in ValeriaLayout.Blockers)
                if (p.x > b.Area.xMin - 0.3f && p.x < b.Area.xMax + 0.3f && p.z > b.Area.yMin - 0.3f && p.z < b.Area.yMax + 0.3f)
                    return false;
            foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers)
                if (Vector3.Distance(p, c.Position) < radius + 1.2f)
                    return false;
            foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                if (Vector3.Distance(p, e.Position) < radius + 2.5f)
                    return false;
            foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
                if (Vector3.Distance(p, s.Position) < radius + 1.5f)
                    return false;
            foreach (ValeriaLayout.Prop prop in ValeriaLayout.Props)
                if (Vector3.Distance(p, prop.Position) < radius + 0.6f)
                    return false;
            if (ValeriaScenes.Near(p, radius + 0.1f))
                return false;
            return Vector3.Distance(p, ValeriaLayout.PlayerStart) > radius + 3f;
        }

        // where the animals live (WildLife): crows on the fields and in the churchyard, hens on the farm, two dogs, cats
        public static List<LifeSpot> Life()
        {
            var spots = new List<LifeSpot>();
            foreach (var (kind, x, z) in new[]
                     {
                         ("Crow", 49f, -47f), ("Crow", 15f, -47f), ("Crow", -18f, -11f), ("Crow", 46f, -14f), ("Crow", -42f, -12f), ("Crow", 20f, 45f),
                         ("Pigeon", -3f, 1.5f), ("Pigeon", -9.5f, 2f), ("Hen", 22.4f, -33f), ("Hen", 30f, -40f), ("Dog", 10f, -28f), ("Dog", -8f, 28.6f),
                         ("Cat", -19f, 26f), ("Cat", -7f, -12f), ("Cat", 36f, -22f), ("Rat", 0f, -47f), ("Rat", 39f, 46f),
                         // 0.6.1: the new places (ValeriaScenes) have theirs
                         ("Crow", -46.5f, -34f), ("Crow", 51f, 46f), ("Crow", 25.5f, 51.6f), ("Crow", 12.5f, -48f), ("Crow", -10f, -21f),
                         ("Pigeon", -51f, -41f), ("Pigeon", 17f, 40.2f), ("Hen", -51.5f, 34.5f), ("Dog", -48f, -31f), ("Cat", -9f, 7f), ("Cat", 38f, 25f), ("Rat", 1f, 50.4f),
                     })
                spots.Add(new LifeSpot(kind, new Vector3(x, 0f, z)));
            return spots;
        }

        static void Add(List<PropSpot> spots, string piece, float x, float z, float yaw) => spots.Add(new PropSpot(piece, new Vector3(x, 0f, z), yaw));

        static void Fence(List<PropSpot> spots, string piece, Vector2 from, Vector2 to) =>
            FenceRun.Lay(spots, piece, ValeriaKit.Info(piece).Size.x, from, to);

        // room for a piece of this radius here: off the roads, out of buildings and blockers, away from what matters
        public static bool Free(Vector3 p, float radius, List<PropSpot> placed, float buildingGap = 2f)
        {
            var flat = new Vector2(p.x, p.z);
            foreach (SuburbsLayout.Road road in ValeriaLayout.Roads)
                if (road.DistanceTo(flat) < road.OuterHalfWidth + radius + 0.5f)
                    return false;
            if (RoadEnds.InTurningCircle(ValeriaLayout.Roads, flat))
                return false;
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                if (s.Inside(p, radius + buildingGap))
                    return false;
            foreach (SuburbsLayout.Blocker b in ValeriaLayout.Blockers)
                if (p.x > b.Area.xMin - radius - 1f && p.x < b.Area.xMax + radius + 1f && p.z > b.Area.yMin - radius - 1f && p.z < b.Area.yMax + radius + 1f)
                    return false;
            foreach (SuburbsLayout.Patch patch in ValeriaLayout.Patches)
                if (patch.Kind != PatchKind.Field && patch.Area.Contains(flat))
                    return false;
            foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers)
                if (Vector3.Distance(p, c.Position) < radius + 2f)
                    return false;
            foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                if (Vector3.Distance(p, e.Position) < radius + 5f)
                    return false;
            foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
            {
                if (Vector3.Distance(p, s.Position) < radius + 4f)
                    return false;
                foreach (Vector3 w in s.Waypoints)
                    if (Vector3.Distance(p, w) < radius + 2f)
                        return false;
            }
            foreach (ValeriaLayout.Prop prop in ValeriaLayout.Props)
                if (Vector3.Distance(p, prop.Position) < radius + 1.5f)
                    return false;
            if (Vector3.Distance(p, ValeriaLayout.PlayerStart) < radius + 6f)
                return false;
            // the ground a raider camp may take (CampPlan)
            foreach (CampPlan.Site site in CampPlan.Sites("valeria"))
                if (Vector3.Distance(p, site.At) < radius + CampKits.Of(site.Size).Ground)
                    return false;
            foreach (PropSpot other in placed)
                if (Vector3.Distance(p, other.Position) < radius + ValeriaKit.Info(other.Piece).Radius)
                    return false;
            return true;
        }
    }
}
