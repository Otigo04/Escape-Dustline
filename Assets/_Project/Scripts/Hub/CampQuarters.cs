using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // The three quarters of the camp. The number is only used in memory, save files use the key.
    public enum QuarterId
    {
        Market,
        Workyard,
        Departure
    }

    // What belongs to which quarter of the camp, as plain data: the ground, the dressing pieces with their places, and
    // where Mara would put each building. Everything is measured from the anchor of the quarter (a corner of a grid cell),
    // so a quarter that is moved takes all of it along; the player's buildings stay where they are.
    //
    // Pure data, no scene. The models of the pieces are in Resources/Camp/Camp_Dressing (tools/blender/camp/dressing.py),
    // the painted ground in Resources/Camp/CampQuarters (tools/textures/camp_quarters.py, which has the same sizes).
    // docs/devlog/camp-viertel shows the default camp drawn from this file.
    public static class CampQuarters
    {
        public class Piece
        {
            // name of the model without "Piece_"
            public string Model;
            public Vector2 At;
            public float Yaw;
            // walked around, with a collider; the others (a roof on posts, a string of lights) are walked under
            public bool Solid = true;
            // a roof to stand under: it fades like a building
            public bool Roof;
            // the heart of the quarter: nothing can be built over it (CampRoom)
            public bool Core;
            // makes no sense alone: goes away together with the piece of this model in its quarter
            public string With;
            // only there once the story has set this flag (a choice in Q-MAIN-5-02); belongs to no size of the quarter
            public string Flag;
        }

        // Where a building of this quarter goes: the lower-left cell of its footprint and its quarter turns.
        public struct Slot
        {
            public string Building;
            public Vector2Int Cell;
            public int Rotation;
        }

        public class Quarter
        {
            public QuarterId Id;
            // in the save file, never change it
            public string Key;
            public string Name;
            // default place on the plot
            public Vector2Int Anchor;
            // the painted ground, and where it lies in the texture (0..1)
            public Rect Ground;
            public Rect Uv;
            // where the main way of the camp arrives
            public Vector2 Hub;
            public Color Color;
            public Piece[] Pieces;
            public Slot[] Slots;
        }

        // Two quarters (and a quarter and the tent or the signpost) keep this far apart, measured as a square around the
        // anchor. Their edges may run into each other.
        public const int CoreHalf = 3;

        // Pixels of the painted ground per meter; with the texture size it gives the places in the atlas.
        public const float GroundPixels = 56f, GroundTexture = 2048f;

        static Piece P(string model, float x, float z, float yaw = 0f, bool solid = true, bool roof = false, bool core = false, string with = null, string flag = null) =>
            new Piece { Model = model, At = new Vector2(x, z), Yaw = yaw, Solid = solid, Roof = roof, Core = core, With = with, Flag = flag };

        static Slot S(string building, int x, int z, int rotation = 0) =>
            new Slot { Building = building, Cell = new Vector2Int(x, z), Rotation = rotation };

        static Rect Atlas(float left, float bottom, Rect ground) => new Rect(left / GroundTexture, bottom / GroundTexture,
            ground.width * GroundPixels / GroundTexture, ground.height * GroundPixels / GroundTexture);

        static readonly Rect MarketGround = new Rect(-12f, -6.5f, 24f, 16f);
        static readonly Rect YardGround = new Rect(-5f, -9.5f, 12f, 18f);
        static readonly Rect DepartureGround = new Rect(-10.5f, -5f, 18f, 12f);

        // In the order Mara tidies up.
        public static readonly Quarter[] All =
        {
            // seats around the fire under two strings of lights, goods along the street, the stalls behind and beside
            new Quarter
            {
                Id = QuarterId.Market, Key = "market", Name = "Market", Anchor = new Vector2Int(18, 7),
                Ground = MarketGround, Uv = Atlas(0f, 0f, MarketGround), Hub = new Vector2(0f, 3f), Color = new Color(0.85f, 0.44f, 0.2f),
                Pieces = new[]
                {
                    P("Fire", 0f, 0f, core: true),
                    P("SeatLogA", -1.95f, -0.2f, 84f, with: "Fire"),
                    P("SeatLogB", 0.1f, -1.95f, 4f, with: "Fire"),
                    P("Stump", 1.7f, -1.35f, with: "Fire"),
                    P("Stump", -1.45f, 1.55f, 40f, with: "Fire"),
                    P("Couch", 2.3f, 0.6f, -78f, with: "Fire"),
                    P("Lights", 0f, 0f, solid: false, with: "Fire"),
                    P("Lights", 0f, -0.6f, 180f, solid: false, with: "Fire"),
                    P("GoodsTable", -5.6f, 1.3f, 4f),
                    P("Sacks", -7.8f, 1.1f, 6f),
                    P("Barrels", -8f, -0.6f),
                    P("Cart", -5.4f, -1.6f, 28f),
                    P("Laundry", 3.2f, -4.6f, 180f),
                    P("Washtub", 0.4f, -4.5f, 10f),
                    P("Lamp", -2.4f, 2.9f),
                    P("Lamp", 2.3f, 2.9f, 180f),
                    P("Lamp", -3.2f, -4f),
                    // turned to the camera, behind the couch
                    P(TrophyWall.Piece, 4.04f, 2.08f, 45f),
                    // whom the loot of the Foreman helped: one of the four, behind the stalls
                    P("Infirmary", -8f, 10.8f, flag: "FLAG_END_QM"),
                    P("Smithy", -8f, 10.8f, flag: "FLAG_END_WD"),
                    P("Watchtower", -8f, 10.8f, flag: "FLAG_END_AD"),
                    P("Caravan", -8f, 10.8f, flag: "FLAG_END_SD")
                },
                Slots = new[]
                {
                    S("trader_post", 2, 5), S("weapon_dealer", -6, 5), S("scrap_dealer", 7, 0, 1), S("armor_dealer", -11, 5), S("tailor_tent", 7, -5, 1)
                }
            },

            // a court with a coal fire, open toward the tent: storage behind it, the forges on the right, the workshop in the corner
            new Quarter
            {
                Id = QuarterId.Workyard, Key = "workyard", Name = "Workyard", Anchor = new Vector2Int(25, 23),
                Ground = YardGround, Uv = Atlas(1360f, 0f, YardGround), Hub = new Vector2(-1.5f, -0.5f), Color = new Color(0.32f, 0.47f, 0.62f),
                Pieces = new[]
                {
                    P("Brazier", -1f, 0.9f, core: true),
                    P("WorkshopRoof", 4.2f, 5.2f, solid: false, roof: true, core: true),
                    P("Workbench", 3.65f, 6.05f, 180f),
                    P("Engine", 5.3f, 5.8f, 12f),
                    P("SawHorse", 4.7f, 3.9f, -8f),
                    P("Tires", 1.1f, 3.7f),
                    P("WoodPile", 4.4f, -3.5f),
                    P("ChopBlock", -3.9f, 1.4f, 20f),
                    P("Pump", -2.3f, -5.9f),
                    P("Trough", -2.2f, -4.3f, 90f),
                    P("Lamp", -3.4f, -1.2f),
                    P("Lamp", 1.7f, -3.5f, 180f)
                },
                Slots = new[] { S("storage", -4, 4), S("weapon_forge", 2, -9, 1), S("armor_forge", 2, -2, 1) }
            },

            // what is needed before a raid: map, crates and a target to warm up, beside the gate
            new Quarter
            {
                Id = QuarterId.Departure, Key = "departure", Name = "Departure", Anchor = new Vector2Int(13, 24),
                Ground = DepartureGround, Uv = Atlas(0f, 912f, DepartureGround), Hub = new Vector2(1.5f, -0.5f), Color = new Color(0.42f, 0.55f, 0.27f),
                Pieces = new[]
                {
                    P("MapTable", 0f, 0f, -14f, core: true),
                    P("StoolA", 0.65f, 0.75f, 50f, with: "MapTable"),
                    P("StoolB", -0.9f, -0.85f, 200f, with: "MapTable"),
                    P("AmmoCrates", 0.75f, 3.7f, -4f),
                    P("GateBags", 0.4f, 6.1f, 12f),
                    P("GateBags", 5.6f, 6.1f, -10f),
                    P("Notice", 5.8f, 2.6f),
                    P("TarpStack", 5.6f, -0.3f, -3f),
                    P("Target", -6.6f, 0.2f),
                    P("DummyRed", -7.8f, 0f),
                    P("DummyBlue", -5.4f, 0.1f),
                    P("Bale", -8.9f, -1.2f, 24f),
                    P("Lamp", -3.4f, -1.4f),
                    P("Lamp", 3.6f, 1.1f, 180f)
                },
                Slots = new[] { S("container", -6, 3), S("clan_post", -5, -3) }
            }
        };

        // Size of the models on the ground at yaw 0 around their own origin, in meters (measured from the FBX).
        static readonly Dictionary<string, Rect> Sizes = new Dictionary<string, Rect>
        {
            ["AmmoCrates"] = Rect.MinMaxRect(-0.64f, -0.48f, 0.64f, 0.48f),
            ["Bale"] = Rect.MinMaxRect(-0.54f, -0.32f, 0.54f, 0.32f),
            ["Barrels"] = Rect.MinMaxRect(-0.75f, -0.68f, 0.70f, 0.58f),
            ["Brazier"] = Rect.MinMaxRect(-0.40f, -0.42f, 0.40f, 0.35f),
            ["Cart"] = Rect.MinMaxRect(-1.00f, -1.67f, 1.00f, 0.76f),
            ["Caravan"] = Rect.MinMaxRect(-1.65f, -1.73f, 1.57f, 1.30f),
            ["ChopBlock"] = Rect.MinMaxRect(-0.68f, -0.72f, 0.78f, 0.53f),
            ["Couch"] = Rect.MinMaxRect(-1.11f, -0.55f, 1.28f, 1.30f),
            ["DummyBlue"] = Rect.MinMaxRect(-0.25f, -0.22f, 0.25f, 0.22f),
            ["DummyRed"] = Rect.MinMaxRect(-0.23f, -0.20f, 0.24f, 0.20f),
            ["Engine"] = Rect.MinMaxRect(-0.54f, -0.41f, 0.51f, 0.41f),
            ["Fire"] = Rect.MinMaxRect(-0.96f, -0.81f, 0.96f, 0.81f),
            ["GateBags"] = Rect.MinMaxRect(-0.95f, -0.22f, 0.94f, 0.24f),
            ["GoodsTable"] = Rect.MinMaxRect(-1.04f, -0.51f, 1.03f, 0.50f),
            ["Infirmary"] = Rect.MinMaxRect(-1.71f, -1.16f, 1.71f, 1.17f),
            ["Lamp"] = Rect.MinMaxRect(-0.59f, -0.19f, 0.18f, 0.19f),
            ["Laundry"] = Rect.MinMaxRect(-1.86f, -0.05f, 1.96f, 0.05f),
            ["Lights"] = Rect.MinMaxRect(-2.67f, 1.73f, 2.76f, 2.27f),
            ["MapTable"] = Rect.MinMaxRect(-0.66f, -0.67f, 0.66f, 0.67f),
            ["Notice"] = Rect.MinMaxRect(-0.79f, -0.26f, 0.78f, 0.16f),
            ["Pump"] = Rect.MinMaxRect(-0.46f, -0.38f, 0.53f, 0.51f),
            ["Sacks"] = Rect.MinMaxRect(-0.66f, -0.46f, 0.66f, 0.46f),
            ["SawHorse"] = Rect.MinMaxRect(-0.91f, -0.30f, 1.03f, 0.31f),
            ["SeatLogA"] = Rect.MinMaxRect(-0.76f, -0.26f, 0.76f, 0.27f),
            ["SeatLogB"] = Rect.MinMaxRect(-0.86f, -0.27f, 0.86f, 0.26f),
            ["StoolA"] = Rect.MinMaxRect(-0.24f, -0.24f, 0.24f, 0.24f),
            ["StoolB"] = Rect.MinMaxRect(-0.24f, -0.24f, 0.24f, 0.24f),
            ["Smithy"] = Rect.MinMaxRect(-1.51f, -1.16f, 1.51f, 1.16f),
            ["Stump"] = Rect.MinMaxRect(-0.26f, -0.25f, 0.26f, 0.25f),
            ["Target"] = Rect.MinMaxRect(-0.54f, -0.66f, 0.53f, 0.65f),
            ["TarpStack"] = Rect.MinMaxRect(-0.99f, -0.78f, 1.00f, 0.99f),
            ["Tires"] = Rect.MinMaxRect(-0.37f, -0.39f, 0.75f, 0.44f),
            ["TrophyWall"] = Rect.MinMaxRect(-1.28f, -0.35f, 1.29f, 0.14f),
            ["Trough"] = Rect.MinMaxRect(-0.78f, -0.37f, 0.79f, 0.37f),
            ["Washtub"] = Rect.MinMaxRect(-0.43f, -0.44f, 0.43f, 0.44f),
            ["Watchtower"] = Rect.MinMaxRect(-1.29f, -1.16f, 1.51f, 1.16f),
            ["WoodPile"] = Rect.MinMaxRect(-1.23f, -0.45f, 1.23f, 0.45f),
            ["Workbench"] = Rect.MinMaxRect(-1.01f, -0.40f, 1.01f, 0.42f),
            ["WorkshopRoof"] = Rect.MinMaxRect(-2.16f, -1.67f, 2.02f, 1.77f),
        };

        public static IEnumerable<string> Models => Sizes.Keys;

        public static Quarter Of(QuarterId id) => All[(int)id];

        // The quarter a building belongs to, or null (decorations belong nowhere).
        public static Quarter ForBuilding(string buildingId)
        {
            foreach (Quarter quarter in All)
                foreach (Slot slot in quarter.Slots)
                    if (slot.Building == buildingId)
                        return quarter;
            return null;
        }

        public static bool TryGetSlot(string buildingId, out Quarter quarter, out Slot slot)
        {
            quarter = ForBuilding(buildingId);
            slot = default;
            if (quarter == null)
                return false;
            foreach (Slot s in quarter.Slots)
                if (s.Building == buildingId)
                    slot = s;
            return true;
        }

        // The model's own rectangle at yaw 0.
        public static Rect SizeOf(string model) => Sizes.TryGetValue(model, out Rect size) ? size : new Rect(-0.5f, -0.5f, 1f, 1f);

        // The ground a piece takes when its quarter stands at the anchor.
        public static Rect AreaOf(Piece piece, Vector2Int anchor)
        {
            Rect size = SizeOf(piece.Model);
            float a = piece.Yaw * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? size.xMin : size.xMax, z = (i & 2) == 0 ? size.yMin : size.yMax;
                // a turn around the up axis like in Unity: clockwise seen from above
                var p = new Vector2(x * cos + z * sin, -x * sin + z * cos);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            Vector2 at = piece.At + anchor;
            return Rect.MinMaxRect(at.x + min.x, at.y + min.y, at.x + max.x, at.y + max.y);
        }

        // Is the point on the ground of the quarter? The painted shape is a ragged, rounded rectangle; this is its middle line.
        public static bool OnGround(Quarter quarter, Vector2Int anchor, Vector2 point) => GroundDepth(quarter, anchor, point) > 0f;

        // About how many meters inside the ground (negative outside). tools/textures/camp_quarters.py paints the same shape.
        public static float GroundDepth(Quarter quarter, Vector2Int anchor, Vector2 point)
        {
            const float border = 1.1f, corner = 3.2f;
            Rect g = quarter.Ground;
            Vector2 p = point - anchor - g.center;
            float x = Mathf.Abs(p.x) - (g.width * 0.5f - border - corner), z = Mathf.Abs(p.y) - (g.height * 0.5f - border - corner);
            float outside = new Vector2(Mathf.Max(x, 0f), Mathf.Max(z, 0f)).magnitude;
            return corner - outside - Mathf.Min(Mathf.Max(x, z), 0f);
        }
    }
}
