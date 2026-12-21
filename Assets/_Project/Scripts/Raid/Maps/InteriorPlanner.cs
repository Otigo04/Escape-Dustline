using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Clutter for the inside of a building (Orhan: "houses are partly completely empty"): crates, barrels, mattresses,
    // junk along the walls, never in the way from the door, never on the model's own furniture or a container.
    // Works in the building's local space: the room is centered on (0, 0), x across, z from the back wall (-z) to the
    // door wall (+z). Plain data in, plain data out; the builders turn it into props (ValeriaBuilder, SuburbsBuilder).
    public static class InteriorPlanner
    {
        public readonly struct Piece
        {
            public readonly string Name;
            // width along the wall, depth into the room
            public readonly float Width, Depth;

            public Piece(string name, float width, float depth)
            {
                Name = name;
                Width = width;
                Depth = depth;
            }
        }

        public readonly struct Placement
        {
            public readonly string Name;
            public readonly Vector2 Center;
            public readonly float Yaw;
            public readonly Rect Area;

            public Placement(string name, Vector2 center, float yaw, Rect area)
            {
                Name = name;
                Center = center;
                Yaw = yaw;
                Area = area;
            }
        }

        public const float WallInset = 0.35f;
        public const float Gap = 0.25f;
        public const float DoorLane = 2.4f;
        const float Step = 0.4f;
        static readonly float[] MiddleDoor = { 0f };

        // How many pieces a room of this size gets: one per 10 m² of floor, 1 to 6.
        public static int CountFor(Vector2 size) => Mathf.Clamp(Mathf.RoundToInt(size.x * size.y / 10f), 1, 6);

        // Puts as many of the wanted pieces as fit (in order, skipping what does not) against the walls of a room of
        // the given size. blocked: what already stands there (furniture, containers), in local space. doorXs: the x of
        // each door in the front wall (a lane stays free from each); null = one door in the middle.
        public static List<Placement> Plan(Vector2 size, IList<Rect> blocked, IList<Piece> wanted, System.Random random, IList<float> doorXs = null)
        {
            var placed = new List<Placement>();
            float hx = size.x * 0.5f - WallInset, hz = size.y * 0.5f - WallInset;
            if (hx <= 0.5f || hz <= 0.5f)
                return placed;

            foreach (Piece piece in wanted)
            {
                var options = new List<Placement>();
                // back wall (-z), left (-x), right (+x), the door wall (+z) beside the door
                for (int side = 0; side < 4; side++)
                {
                    bool alongX = side == 0 || side == 3;
                    float wallLength = alongX ? hx * 2f : hz * 2f;
                    float w = piece.Width, d = piece.Depth;
                    if (w > wallLength)
                        continue;
                    for (float t = -wallLength * 0.5f + w * 0.5f; t <= wallLength * 0.5f - w * 0.5f + 0.001f; t += Step)
                    {
                        Vector2 c;
                        Rect area;
                        float yaw;
                        switch (side)
                        {
                            case 0: c = new Vector2(t, -hz + d * 0.5f); area = new Rect(t - w * 0.5f, -hz, w, d); yaw = 0f; break;
                            case 1: c = new Vector2(-hx + d * 0.5f, t); area = new Rect(-hx, t - w * 0.5f, d, w); yaw = 90f; break;
                            case 2: c = new Vector2(hx - d * 0.5f, t); area = new Rect(hx - d, t - w * 0.5f, d, w); yaw = 270f; break;
                            default: c = new Vector2(t, hz - d * 0.5f); area = new Rect(t - w * 0.5f, hz - d, w, d); yaw = 180f; break;
                        }

                        if (Fits(area, hx, hz, blocked, placed, doorXs))
                            options.Add(new Placement(piece.Name, c, yaw, area));
                    }
                }

                if (options.Count > 0)
                    placed.Add(options[random.Next(options.Count)]);
            }

            return placed;
        }

        // inside the room, out of the lane from the door to the middle, off everything else (with a gap to walk by)
        public static bool Fits(Rect area, float hx, float hz, IList<Rect> blocked, IList<Placement> placed, IList<float> doorXs = null)
        {
            if (area.xMin < -hx - 0.001f || area.xMax > hx + 0.001f || area.yMin < -hz - 0.001f || area.yMax > hz + 0.001f)
                return false;
            if (doorXs == null || doorXs.Count == 0)
                doorXs = MiddleDoor;
            foreach (float x in doorXs)
            {
                // from the door into the middle of the room
                var lane = new Rect(x - DoorLane * 0.5f, -0.5f, DoorLane, hz + 1f);
                if (area.Overlaps(lane))
                    return false;
            }
            Rect grown = new Rect(area.xMin - Gap, area.yMin - Gap, area.width + Gap * 2f, area.height + Gap * 2f);
            foreach (Rect b in blocked)
                if (grown.Overlaps(b))
                    return false;
            foreach (Placement p in placed)
                if (grown.Overlaps(p.Area))
                    return false;
            return true;
        }

        // What lies about in a building, by what it was (kit pieces, see SuburbsKit/ValeriaKit for their sizes).
        public static string[] Theme(string kind)
        {
            switch (kind)
            {
                case "Barn": return new[] { "HayBale", "Crates_Stack", "Barrels_Group", "JerryCans", "HayBale", "Cart_Overturned" };
                case "Church": return new[] { "Mattress", "Crates_Stack", "Mattress", "JerryCans", "Trash_Burnt" };
                case "School":
                case "Gym": return new[] { "Mattress", "Crates_Stack", "Toys_Pile", "Mattress", "Trash_Burnt", "Barrels_Group" };
                case "Pub":
                case "Bakery":
                case "Supermarket":
                case "GasStation": return new[] { "Crates_Stack", "Barrels_Group", "TrashBin", "JerryCans", "Trash_Burnt", "Crates_Stack" };
                case "Villa":
                case "VillaLarge": return new[] { "Crates_Stack", "JerryCans", "Mattress", "Barrels_Group" };
                case "Ruin": return new[] { "Trash_Burnt", "Fridge_Dumped", "Cart_Overturned", "Mattress" };
                default: return new[] { "Mattress", "Crates_Stack", "Fridge_Dumped", "Toys_Pile", "JerryCans", "Bicycle" };
            }
        }

        // the pieces of a theme with their sizes (width = the model's x, depth = its z), the first count of them
        public static List<Piece> Pieces(string kind, int count, System.Func<string, Vector3> sizeOf)
        {
            var list = new List<Piece>();
            string[] names = Theme(kind);
            for (int i = 0; i < count; i++)
            {
                Vector3 size = sizeOf(names[i % names.Length]);
                list.Add(new Piece(names[i % names.Length], size.x, size.z));
            }

            return list;
        }
    }
}
