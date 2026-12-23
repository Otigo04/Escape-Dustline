using System.Collections.Generic;
using UnityEngine;
using Prop = Dustline.Raid.CheckpointLayout.Prop;
using Zone = Dustline.Raid.CheckpointZone;

namespace Dustline.Raid
{
    // What stands under the open sky of Checkpoint Zero, placed by hand as small scenes (Scene): each one has a place, a tale
    // and things that belong to it, and no scene is there twice. Three kinds of things:
    //  - models of the kit. They go into CheckpointLayout.Props.
    //  - Small: a cup, a chessboard, washing on a line. Boxes and drums in the colours of the kit, too small for a model of
    //    their own. Raise makes meshes of them, one per colour and chunk, for the builder to fold into its own chunks.
    //  - Blocks: what is solid of the small things (a table, a bed of beans).
    // Poppies and grass are lists of their own (Meadow, Strays): patches of the kit and single flowers around them. Cars are painted by PaintOf.
    // Nothing stands on a way, in the lane of the tank, on the belt, before a door or in the arena (CheckpointContentTests).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class CheckpointDressing
    {
        // ----- colours -----

        // The palette of tools/blender/checkpoint/kit.py, as far as the small things need it.
        public static readonly Dictionary<string, Color32> Palette = new Dictionary<string, Color32>
        {
            { "concrete", Hex(0xA9ADA8) }, { "asphalt_d", Hex(0x3B4145) }, { "line", Hex(0xE8E4D6) }, { "hazard", Hex(0xE3B02E) }, { "petrol", Hex(0x2F5D6B) }, { "petrol_l", Hex(0x4F8492) },
            { "mint", Hex(0x9DBFAE) }, { "olive", Hex(0x6B7048) }, { "poppy", Hex(0xD8392B) }, { "grass", Hex(0x7F9A4E) }, { "grass_d", Hex(0x5B7438) }, { "grass_l", Hex(0xA3B968) }, { "soil", Hex(0x6A5440) },
            { "soil_d", Hex(0x4A3A2C) }, { "blossom", Hex(0xF0B9C4) }, { "white", Hex(0xF1EEE4) }, { "cream", Hex(0xE9DEC2) }, { "sky", Hex(0x7FB2C6) }, { "coral", Hex(0xE0785E) }, { "wood", Hex(0x9A7148) },
            { "wood_d", Hex(0x6B4B2E) }, { "wood_l", Hex(0xC39A67) }, { "steel", Hex(0x7F8B91) }, { "steel_d", Hex(0x4D575C) }, { "iron", Hex(0x3A4044) }, { "rust", Hex(0x96522F) }, { "brass", Hex(0xC9973E) },
            { "glass", Hex(0x8FB3B8) }, { "rubber", Hex(0x2A2B2D) }, { "canvas", Hex(0xC9BE9C) }, { "canvas_d", Hex(0x968B6B) }, { "leather", Hex(0x774A2F) }, { "cloth_r", Hex(0xB4524A) }, { "cloth_b", Hex(0x50718F) },
            { "cloth_w", Hex(0xE5DDC9) }, { "paper", Hex(0xEFE5CC) }, { "red", Hex(0xB7352C) }, { "blue", Hex(0x35587A) }, { "green", Hex(0x4E7A58) }, { "tent_o", Hex(0xDB8A3A) }, { "tent_b", Hex(0x4B7FA0) },
            { "tent_g", Hex(0x6F8F5B) }, { "black", Hex(0x222326) },
            { "car_r", Hex(0xA8413A) }, { "car_b", Hex(0x4A6F92) }, { "car_w", Hex(0xDAD7CB) }, { "car_y", Hex(0xD7A840) }, { "car_g", Hex(0x5F8065) }, { "car_t", Hex(0x9A7B5C) }, { "car_k", Hex(0x45484C) },
        };

        static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // A car has exactly one material whose name begins like this; the builder puts the colour of PaintOf there.
        public const string PaintMaterial = "Mat_Checkpoint_car_";

        const string Red = "car_r", Blue = "car_b", White = "car_w", Yellow = "car_y", Green = "car_g", Tan = "car_t", Black = "car_k";

        // the CrushableCars of the layout, in their order
        static readonly string[] crushPaint = { Blue, Green, Black, Red, Yellow, White };

        // The colour of a car (a key of Palette). Null: it keeps the one of its model.
        public static string PaintOf(string piece, float x, float z)
        {
            foreach (Car c in AllCars())
                if (c.Model == piece && Mathf.Abs(c.X - x) < 0.05f && Mathf.Abs(c.Z - z) < 0.05f)
                    return c.Paint;
            return null;
        }

        public readonly struct Car
        {
            public readonly string Model, Paint;
            public readonly float X, Z, Yaw;

            public Car(string model, float x, float z, float yaw, string paint)
            {
                Model = model;
                X = x;
                Z = z;
                Yaw = yaw;
                Paint = paint;
            }
        }

        // every car of the map, those the tank flattens as well
        public static IEnumerable<Car> AllCars()
        {
            foreach (Scene s in Scenes)
                foreach (Car c in s.Cars)
                    yield return c;
            for (int i = 0; i < CheckpointLayout.CrushableCars.Length; i++)
            {
                CheckpointLayout.CrushableCar c = CheckpointLayout.CrushableCars[i];
                yield return new Car(c.Model, c.Position.x, c.Position.z, c.Yaw, crushPaint[i % crushPaint.Length]);
            }
        }

        // ----- small things -----

        // A box, or a drum with Sides > 0. Center in world meters; Pitch leans it to its front, Roll to its side, then Yaw.
        public readonly struct Small
        {
            public readonly Vector3 Center, Size;
            public readonly float Yaw, Pitch, Roll;
            public readonly int Sides;
            public readonly string Color;

            public Small(Vector3 center, Vector3 size, string color, float yaw, float pitch, float roll, int sides)
            {
                Center = center;
                Size = size;
                Color = color;
                Yaw = yaw;
                Pitch = pitch;
                Roll = roll;
                Sides = sides;
            }

            // from the box to the world
            public Vector3 Point(Vector3 local)
            {
                Rotate(ref local.x, ref local.y, Roll);
                Rotate(ref local.y, ref local.z, Pitch);
                Rotate(ref local.z, ref local.x, Yaw);
                return Center + local;
            }

            static void Rotate(ref float a, ref float b, float degrees)
            {
                if (degrees == 0f)
                    return;
                float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r), was = a;
                a = was * c - b * s;
                b = was * s + b * c;
            }
        }

        public sealed class Scene
        {
            public readonly string Id, Tale;
            public readonly Zone Zone;
            public readonly Vector2 At;
            public readonly List<Prop> Props = new List<Prop>();
            public readonly List<Car> Cars = new List<Car>();
            public readonly List<Small> Smalls = new List<Small>();
            // what hangs on a line and swings in the wind, by the point it hangs from; CheckpointLife shows it, not Raise
            public readonly List<(Small part, Vector3 hook, float yaw)> Cloths = new List<(Small, Vector3, float)>();
            // x, z, width and depth before the turn (yaw), height
            public readonly List<(Rect area, float yaw, float height)> Blocks = new List<(Rect, float, float)>();

            public Scene(string id, Zone zone, float x, float z, string tale, System.Action<Scene> build)
            {
                Id = id;
                Zone = zone;
                At = new Vector2(x, z);
                Tale = tale;
                build(this);
            }

            // All of them take meters from the middle of the scene, y from the ground.
            public void P(string piece, float x, float z, float yaw = 0f) => Props.Add(new Prop(piece, At.x + x, At.y + z, yaw));

            public void C(string model, float x, float z, float yaw, string paint)
            {
                Cars.Add(new Car("Car_" + model, At.x + x, At.y + z, yaw, paint));
                Props.Add(new Prop("Car_" + model, At.x + x, At.y + z, yaw));
            }

            public void Box(float x, float y, float z, float w, float h, float d, string color, float yaw = 0f, float pitch = 0f, float roll = 0f) =>
                Smalls.Add(new Small(new Vector3(At.x + x, y + h * 0.5f, At.y + z), new Vector3(w, h, d), color, yaw, pitch, roll, 0));

            public void Drum(float x, float y, float z, float r, float h, string color, int sides = 8, float pitch = 0f, float yaw = 0f) =>
                Smalls.Add(new Small(new Vector3(At.x + x, y + h * 0.5f, At.y + z), new Vector3(r * 2f, h, r * 2f), color, yaw, pitch, 0f, sides));

            public void Solid(float x, float z, float w, float d, float h, float yaw = 0f) => Blocks.Add((new Rect(At.x + x - w * 0.5f, At.y + z - d * 0.5f, w, d), yaw, h));

            // a straight bar between two points
            public void Bar(float x1, float y1, float z1, float x2, float y2, float z2, float w, string color)
            {
                var from = new Vector3(x1, y1, z1);
                Vector3 d = new Vector3(x2, y2, z2) - from, m = from + d * 0.5f;
                float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
                Smalls.Add(new Small(new Vector3(At.x + m.x, m.y, At.y + m.z), new Vector3(w, w, d.magnitude), color, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg, 0f, 0));
            }

            // a local offset, turned like the thing it belongs to
            static Vector2 T(float x, float z, float yaw) => CheckpointLayout.Turn(new Vector2(x, z), yaw);

            // ----- furniture -----

            public void Table(float x, float z, float w, float d, string color, float yaw = 0f, float h = 0.74f, string cloth = null)
            {
                Box(x, h - 0.05f, z, w, 0.05f, d, color, yaw);
                foreach (int a in new[] { -1, 1 })
                    foreach (int b in new[] { -1, 1 })
                    {
                        Vector2 leg = T(a * (w * 0.5f - 0.08f), b * (d * 0.5f - 0.08f), yaw);
                        Box(x + leg.x, 0f, z + leg.y, 0.06f, h - 0.05f, 0.06f, "wood_d", yaw);
                    }
                if (cloth != null)
                {
                    Box(x, h, z, w * 0.96f, 0.012f, d * 1.06f, cloth, yaw);
                    foreach (int b in new[] { -1, 1 })
                    {
                        Vector2 fall = T(0f, b * d * 0.535f, yaw);
                        Box(x + fall.x, h - 0.2f, z + fall.y, w * 0.94f, 0.2f, 0.012f, cloth, yaw);
                    }
                }
                Solid(x, z, w, d, h, yaw);
            }

            // somebody on it looks along the yaw: 0 = to the south, like every front
            public void Chair(float x, float z, float yaw, string color = "wood_l")
            {
                Box(x, 0.42f, z, 0.42f, 0.05f, 0.42f, color, yaw);
                Vector2 back = T(0f, 0.2f, yaw);
                Box(x + back.x, 0.47f, z + back.y, 0.42f, 0.42f, 0.04f, color, yaw);
                foreach (int a in new[] { -1, 1 })
                    foreach (int b in new[] { -1, 1 })
                    {
                        Vector2 leg = T(a * 0.17f, b * 0.17f, yaw);
                        Box(x + leg.x, 0f, z + leg.y, 0.04f, 0.42f, 0.04f, "wood_d", yaw);
                    }
            }

            public void Stool(float x, float z, string color = "wood_l")
            {
                Drum(x, 0.4f, z, 0.18f, 0.06f, color);
                Drum(x, 0f, z, 0.05f, 0.4f, "wood_d", 5);
                Drum(x, 0f, z, 0.15f, 0.03f, "wood_d", 6);
            }

            public void DeckChair(float x, float z, float yaw, string color)
            {
                Vector2 seat = T(0f, -0.12f, yaw), back = T(0f, 0.38f, yaw);
                Box(x + seat.x, 0.28f, z + seat.y, 0.56f, 0.03f, 0.66f, color, yaw, 8f);
                Box(x + back.x, 0.56f, z + back.y, 0.56f, 0.03f, 0.74f, color, yaw, -52f);
                foreach (int a in new[] { -1, 1 })
                {
                    Vector2 leg = T(a * 0.3f, 0f, yaw);
                    Box(x + leg.x, 0f, z + leg.y, 0.04f, 0.3f, 0.7f, "wood_l", yaw);
                }
            }

            public void Bench(float x, float z, float w, float yaw = 0f, string color = "wood")
            {
                Box(x, 0.38f, z, w, 0.06f, 0.3f, color, yaw);
                foreach (int a in new[] { -1, 1 })
                {
                    Vector2 leg = T(a * (w * 0.5f - 0.2f), 0f, yaw);
                    Box(x + leg.x, 0f, z + leg.y, 0.08f, 0.38f, 0.26f, "wood_d", yaw);
                }
            }

            public void Rug(float x, float z, float w, float d, string color, string border, float yaw = 0f)
            {
                Box(x, 0.012f, z, w, 0.014f, d, border, yaw);
                Box(x, 0.03f, z, w - 0.24f, 0.006f, d - 0.24f, color, yaw);
                Box(x, 0.04f, z, w * 0.36f, 0.006f, d * 0.36f, border, yaw + 45f);
            }

            public void Bed(float x, float z, float yaw, string blanket)
            {
                Box(x, 0.02f, z, 0.86f, 0.16f, 1.9f, "canvas", yaw);
                Vector2 b = T(0f, -0.28f, yaw), p = T(0f, 0.72f, yaw);
                Box(x + b.x, 0.18f, z + b.y, 0.9f, 0.05f, 1.3f, blanket, yaw);
                Box(x + p.x, 0.18f, z + p.y, 0.6f, 0.1f, 0.34f, "white", yaw + 4f);
            }

            // ----- things on tables and on the ground -----

            public void Cup(float x, float y, float z, string color = "white") => Drum(x, y, z, 0.045f, 0.09f, color, 6);

            public void Plate(float x, float y, float z, string food = null, string color = "white")
            {
                Drum(x, y, z, 0.13f, 0.02f, color);
                if (food != null)
                    Drum(x, y + 0.02f, z, 0.07f, 0.03f, food, 6);
            }

            public void Bottle(float x, float y, float z, string color = "green")
            {
                Drum(x, y, z, 0.045f, 0.2f, color, 6);
                Drum(x, y + 0.2f, z, 0.018f, 0.1f, color, 5);
            }

            public void Pot(float x, float y, float z, string color = "petrol", float r = 0.16f)
            {
                Drum(x, y, z, r, r * 1.2f, color);
                Drum(x, y + r * 1.2f, z, r * 1.06f, 0.025f, "steel");
                Drum(x, y + r * 1.2f + 0.025f, z, 0.03f, 0.04f, "iron", 5);
            }

            public void Flowers(float x, float y, float z, string bloom, string pot = "coral")
            {
                Drum(x, y, z, 0.11f, 0.18f, pot);
                Drum(x, y + 0.18f, z, 0.15f, 0.12f, "grass_d", 6);
                Box(x - 0.06f, y + 0.29f, z - 0.04f, 0.09f, 0.07f, 0.09f, bloom, 20f);
                Box(x + 0.07f, y + 0.31f, z + 0.02f, 0.09f, 0.07f, 0.09f, bloom, 50f);
                Box(x, y + 0.34f, z + 0.08f, 0.08f, 0.07f, 0.08f, bloom);
            }

            public void Shoes(float x, float z, float yaw, string color)
            {
                foreach (int a in new[] { -1, 1 })
                {
                    Vector2 one = T(a * 0.08f, a * 0.03f, yaw), heel = T(a * 0.08f, a * 0.03f + 0.08f, yaw);
                    Box(x + one.x, 0.01f, z + one.y, 0.1f, 0.07f, 0.27f, color, yaw + a * 5f);
                    Box(x + heel.x, 0.08f, z + heel.y, 0.1f, 0.06f, 0.11f, color, yaw + a * 5f);
                }
            }

            public void Crate(float x, float z, float w, float h, float d, string color = "wood_l", float yaw = 0f, float y = 0f, string content = null)
            {
                Box(x, y, z, w, h, d, color, yaw);
                Box(x, y + h * 0.42f, z, w + 0.03f, h * 0.14f, d + 0.03f, "wood_d", yaw);
                if (content != null)
                    Box(x, y + h, z, w - 0.1f, 0.06f, d - 0.1f, content, yaw);
                if (y < 0.1f && h > 0.3f)
                    Solid(x, z, w, d, h, yaw);
            }

            public void Case(float x, float y, float z, string color, float yaw = 0f, float w = 0.62f, float h = 0.2f, float d = 0.42f)
            {
                Box(x, y, z, w, h, d, color, yaw);
                Box(x, y + h * 0.45f, z, w + 0.012f, 0.025f, d + 0.012f, "brass", yaw);
            }

            public void Tyre(float x, float y, float z)
            {
                Drum(x, y, z, 0.33f, 0.2f, "rubber", 10);
                Drum(x, y + 0.2f, z, 0.19f, 0.012f, "steel", 8);
            }

            public void Book(float x, float y, float z, string color, float yaw = 0f)
            {
                Box(x, y, z, 0.2f, 0.04f, 0.28f, color, yaw);
                Box(x, y + 0.04f, z, 0.18f, 0.012f, 0.26f, "paper", yaw);
            }

            public void Teddy(float x, float y, float z, string color = "leather")
            {
                Drum(x, y, z, 0.1f, 0.18f, color, 6);
                Drum(x, y + 0.18f, z, 0.075f, 0.13f, color, 6);
                foreach (int a in new[] { -1, 1 })
                {
                    Drum(x + a * 0.06f, y + 0.29f, z, 0.03f, 0.04f, color, 5);
                    Box(x + a * 0.08f, y, z - 0.12f, 0.06f, 0.06f, 0.16f, color, a * -12f);
                }
            }

            public void Ball(float x, float y, float z, float r, string color, string band)
            {
                Drum(x, y, z, r * 0.62f, r * 0.45f, color);
                Drum(x, y + r * 0.45f, z, r, r * 1.1f, color);
                Drum(x, y + r * 0.85f, z, r * 1.02f, r * 0.3f, band);
                Drum(x, y + r * 1.55f, z, r * 0.62f, r * 0.45f, color);
            }

            public void Radio(float x, float y, float z, float yaw = 0f, string color = "coral")
            {
                Box(x, y, z, 0.42f, 0.24f, 0.14f, color, yaw);
                Vector2 dial = T(0.1f, -0.075f, yaw);
                Box(x + dial.x, y + 0.08f, z + dial.y, 0.14f, 0.1f, 0.01f, "cream", yaw);
                Bar(x, y + 0.24f, z, x + 0.12f, y + 0.72f, z + 0.05f, 0.012f, "steel");
            }

            // chess on whatever has room for it: the board and a game that is nearly over
            public void Chess(float x, float y, float z, float yaw = 0f, float pitch = 0f)
            {
                Box(x, y, z, 0.52f, 0.03f, 0.52f, "wood_d", yaw, pitch);
                Box(x, y + 0.03f, z, 0.46f, 0.006f, 0.46f, "cream", yaw, pitch);
                // the board leans with a bonnet, the pieces stay on it
                float slope = -Mathf.Tan(pitch * Mathf.Deg2Rad);
                for (int i = 0; i < 32; i++)
                {
                    int row = i / 4;
                    float over = (i % 4 * 2 + row % 2 - 3.5f) * 0.0575f, up = (row - 3.5f) * 0.0575f;
                    Vector2 q = T(over, up, yaw);
                    Box(x + q.x, y + 0.036f + up * slope, z + q.y, 0.055f, 0.005f, 0.055f, "black", yaw, pitch);
                }
                float[] at = { -0.2f, -0.2f, -0.09f, -0.14f, 0.03f, 0.08f, 0.14f, 0.2f, -0.14f, 0.14f, 0.2f, -0.03f, 0.09f, -0.2f };
                for (int i = 0; i < at.Length; i += 2)
                {
                    Vector2 q = T(at[i], at[i + 1], yaw);
                    Drum(x + q.x, y + 0.04f + at[i + 1] * slope, z + q.y, 0.02f, 0.08f + i % 3 * 0.03f, i % 4 == 0 ? "white" : "black", 5);
                }
            }

            // ----- lines -----

            public void Pole(float x, float z, float h, string color = "wood_l", float w = 0.07f)
            {
                Box(x, 0f, z, w, h, w, color);
                Box(x, 0f, z, w * 3f, 0.05f, w * 3f, "wood_d", 45f);
            }

            // little flags from one point to another, sagging
            public void Bunting(float x1, float y1, float z1, float x2, float y2, float z2, int flags, params string[] colors)
            {
                float yaw = Mathf.Atan2(x2 - x1, z2 - z1) * Mathf.Rad2Deg - 90f, sag = 0.05f * flags;
                Vector3 last = new Vector3(x1, y1, z1);
                for (int i = 1; i <= flags; i++)
                {
                    float t = i / (float)flags, middle = t - 0.5f / flags;
                    var p = new Vector3(Mathf.Lerp(x1, x2, t), Mathf.Lerp(y1, y2, t) - sag * 4f * t * (1f - t), Mathf.Lerp(z1, z2, t));
                    Bar(last.x, last.y, last.z, p.x, p.y, p.z, 0.02f, "cloth_w");
                    float y = Mathf.Lerp(y1, y2, middle) - sag * 4f * middle * (1f - middle);
                    Box(Mathf.Lerp(x1, x2, middle), y - 0.22f, Mathf.Lerp(z1, z2, middle), 0.17f, 0.17f, 0.012f, colors[i % colors.Length], yaw, 0f, 45f);
                    last = p;
                }
            }

            // Washing from one point to another: s = shirt, t = trousers, b = bed sheet, k = small things of a child, o = socks.
            public void Washing(float x1, float y1, float z1, float x2, float y2, float z2, string items, params string[] colors)
            {
                float yaw = Mathf.Atan2(x2 - x1, z2 - z1) * Mathf.Rad2Deg - 90f;
                Bar(x1, y1, z1, x2, y2, z2, 0.025f, "cloth_w");
                for (int i = 0; i < items.Length; i++)
                {
                    float t = (i + 0.7f) / (items.Length + 0.4f), x = Mathf.Lerp(x1, x2, t), y = Mathf.Lerp(y1, y2, t), z = Mathf.Lerp(z1, z2, t), lean = i % 3 * 3f - 3f;
                    string color = colors[i % colors.Length];
                    int first = Smalls.Count;
                    switch (items[i])
                    {
                        case 's':
                            Box(x, y - 0.62f, z, 0.44f, 0.6f, 0.03f, color, yaw, lean);
                            Box(x, y - 0.24f, z, 0.86f, 0.2f, 0.035f, color, yaw, lean);
                            break;
                        case 't':
                            Box(x, y - 0.24f, z, 0.4f, 0.22f, 0.035f, color, yaw, lean);
                            foreach (int a in new[] { -1, 1 })
                            {
                                Vector2 leg = T(a * 0.11f, 0f, yaw);
                                Box(x + leg.x, y - 0.88f, z + leg.y, 0.16f, 0.66f, 0.03f, color, yaw, lean);
                            }
                            break;
                        case 'b':
                            Box(x, y - 1.02f, z, 1.1f, 1f, 0.025f, color, yaw, lean);
                            Box(x, y - 0.9f, z, 1.11f, 0.08f, 0.03f, "white", yaw, lean);
                            break;
                        case 'k':
                            Box(x, y - 0.34f, z, 0.24f, 0.32f, 0.03f, color, yaw, lean);
                            Box(x, y - 0.15f, z, 0.44f, 0.12f, 0.035f, color, yaw, lean);
                            break;
                        default:
                            foreach (int a in new[] { -1, 1 })
                            {
                                Vector2 sock = T(a * 0.09f, 0f, yaw);
                                Box(x + sock.x, y - 0.28f, z + sock.y, 0.08f, 0.26f, 0.03f, color, yaw, lean);
                            }
                            break;
                    }
                    for (int n = first; n < Smalls.Count; n++)
                        Cloths.Add((Smalls[n], new Vector3(At.x + x, y, At.y + z), yaw));
                    Smalls.RemoveRange(first, Smalls.Count - first);
                }
            }

            public void Umbrella(float x, float z, float h, float r, string a, string b)
            {
                Bar(x, 0f, z, x, h, z, 0.05f, "wood_l");
                Drum(x, h - 0.1f, z, r, 0.05f, a, 8);
                Drum(x, h - 0.05f, z, r * 0.7f, 0.07f, b, 8);
                Drum(x, h + 0.02f, z, r * 0.36f, 0.07f, a, 8);
            }

            // ----- on the ground -----

            public void Chalk(float x, float z, float w, float d, float yaw = 0f, string color = "line") => Box(x, 0.004f, z, w, 0.012f, d, color, yaw);

            // days, in fives
            public void Tally(float x, float z, int days, float yaw = 0f)
            {
                for (int i = 0; i < days; i++)
                {
                    int five = i / 5, one = i % 5;
                    Vector2 q = T(five * 0.75f + (one == 4 ? 0.2f : one * 0.13f), 0f, yaw);
                    if (one == 4)
                        Box(x + q.x, 0.018f, z + q.y, 0.05f, 0.01f, 0.72f, "line", yaw + 58f);
                    else
                        Chalk(x + q.x, z + q.y, 0.05f, 0.5f, yaw);
                }
            }

            public void Hopscotch(float x, float z, float yaw = 0f)
            {
                float row = 0f;
                foreach (int wide in new[] { 1, 1, 2, 1, 2, 1 })
                {
                    for (int i = 0; i < wide; i++)
                    {
                        float side = wide == 1 ? 0f : (i - 0.5f) * 0.52f;
                        foreach (int a in new[] { -1, 1 })
                        {
                            Vector2 up = T(side + a * 0.25f, row, yaw), across = T(side, row + a * 0.25f, yaw);
                            Chalk(x + up.x, z + up.y, 0.04f, 0.46f, yaw);
                            Chalk(x + across.x, z + across.y, 0.46f, 0.04f, yaw, "blossom");
                        }
                    }
                    row += 0.54f;
                }
            }

            // a bed of vegetables between boards, one colour per row
            public void Bed4(float x, float z, float w, float d, float yaw, params string[] rows)
            {
                Box(x, 0f, z, w, 0.3f, d, "wood", yaw);
                Box(x, 0.3f, z, w - 0.12f, 0.02f, d - 0.12f, "soil_d", yaw);
                for (int r = 0; r < rows.Length; r++)
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 q = T(((i + 0.5f) / 5f - 0.5f) * (w - 0.3f), ((r + 0.5f) / rows.Length - 0.5f) * (d - 0.2f), yaw);
                        Drum(x + q.x, 0.32f, z + q.y, 0.11f, 0.12f + (i * 7 + r * 3) % 4 * 0.03f, "grass_d", 6);
                        Box(x + q.x, 0.42f + (i * 5 + r) % 3 * 0.03f, z + q.y, 0.1f, 0.09f, 0.1f, rows[r], i * 31f);
                    }
                Solid(x, z, w, d, 0.4f, yaw);
            }

            // a board on two legs. lines: how many painted lines, one color each
            public void Board(float x, float z, float yaw, float w, float h, string color, params string[] lines)
            {
                foreach (int a in new[] { -1, 1 })
                {
                    Vector2 leg = T(a * (w * 0.5f - 0.1f), 0.05f, yaw);
                    Box(x + leg.x, 0f, z + leg.y, 0.07f, 0.8f + h, 0.07f, "wood_d", yaw);
                }
                Box(x, 0.8f, z, w, h, 0.05f, color, yaw);
                for (int i = 0; i < lines.Length; i++)
                {
                    float long_ = w * (0.86f - (i * 5 + lines.Length) % 4 * 0.13f), step = (h - 0.12f) / lines.Length;
                    Vector2 q = T((long_ - w * 0.86f) * 0.5f, -0.032f, yaw);
                    Box(x + q.x, 0.8f + h - 0.06f - step * (i + 0.75f), z + q.y, long_, step * 0.5f, 0.012f, lines[i], yaw);
                }
                Solid(x, z, w, 0.2f, 0.8f + h, yaw);
            }
        }

        // ----- as meshes -----

        // The corners of a small thing, four or more to a face, and its triangles. The bottom is left out: nobody sees it.
        public static void Shape(Small s, List<Vector3> corners, List<int> triangles)
        {
            Vector3 h = s.Size * 0.5f;
            if (s.Sides > 0)
            {
                int top = corners.Count;
                for (int i = 0; i < s.Sides; i++)
                    corners.Add(s.Point(OnRim(s, i, h.y)));
                for (int i = 1; i < s.Sides - 1; i++)
                    Triangle(triangles, top, top + i, top + i + 1);
                for (int i = 0; i < s.Sides; i++)
                    Quad(corners, triangles, s.Point(OnRim(s, i, -h.y)), s.Point(OnRim(s, i, h.y)), s.Point(OnRim(s, i + 1, h.y)), s.Point(OnRim(s, i + 1, -h.y)), true);
                return;
            }
            Vector3 V(int x, int y, int z) => new Vector3(h.x * x, h.y * y, h.z * z);
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Quad(corners, triangles, s.Point(a), s.Point(b), s.Point(c), s.Point(d), false);
            }
            Face(V(-1, 1, -1), V(-1, 1, 1), V(1, 1, 1), V(1, 1, -1));
            Face(V(-1, -1, -1), V(-1, 1, -1), V(1, 1, -1), V(1, -1, -1));
            Face(V(1, -1, 1), V(1, 1, 1), V(-1, 1, 1), V(-1, -1, 1));
            Face(V(-1, -1, 1), V(-1, 1, 1), V(-1, 1, -1), V(-1, -1, -1));
            Face(V(1, -1, -1), V(1, 1, -1), V(1, 1, 1), V(1, -1, 1));
        }

        // clockwise from above
        static Vector3 OnRim(in Small s, int i, float y)
        {
            float a = 2f * Mathf.PI * (i + 0.5f) / s.Sides;
            return new Vector3(Mathf.Sin(a) * s.Size.x * 0.5f, y, Mathf.Cos(a) * s.Size.z * 0.5f);
        }

        static void Triangle(List<int> triangles, int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        static void Quad(List<Vector3> corners, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool turned)
        {
            int n = corners.Count;
            corners.Add(a);
            corners.Add(b);
            corners.Add(c);
            corners.Add(d);
            Triangle(triangles, n, turned ? n + 2 : n + 1, turned ? n + 1 : n + 2);
            Triangle(triangles, n, turned ? n + 3 : n + 2, turned ? n + 2 : n + 3);
        }

        // Puts all small things below parent: per chunk one object, in it one renderer per colour ("Small <key>") and the
        // BoxColliders of the Blocks. material: what a key of Palette is painted with. For the builder of the map.
        public static void Raise(Transform parent, System.Func<string, Color32, Material> material, float chunk = 32f)
        {
            var byChunk = new SortedDictionary<(int x, int z), SortedDictionary<string, (List<Vector3> corners, List<int> triangles)>>();
            var all = new List<Small>(Strays);
            foreach (Scene scene in Scenes)
                all.AddRange(scene.Smalls);
            foreach (Small s in all)
            {
                var key = (Mathf.FloorToInt(s.Center.x / chunk), Mathf.FloorToInt(s.Center.z / chunk));
                if (!byChunk.TryGetValue(key, out var colors))
                    byChunk[key] = colors = new SortedDictionary<string, (List<Vector3>, List<int>)>(System.StringComparer.Ordinal);
                if (!colors.TryGetValue(s.Color, out var lists))
                    colors[s.Color] = lists = (new List<Vector3>(), new List<int>());
                Shape(s, lists.corners, lists.triangles);
            }
            foreach (var pair in byChunk)
            {
                var holder = new GameObject($"Small Things {pair.Key.x} {pair.Key.z}");
                holder.transform.SetParent(parent, false);
                foreach (var color in pair.Value)
                {
                    var mesh = new Mesh { name = $"Small {color.Key} {pair.Key.x} {pair.Key.z}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.SetVertices(color.Value.corners);
                    mesh.SetTriangles(color.Value.triangles, 0);
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    var go = new GameObject("Small " + color.Key);
                    go.transform.SetParent(holder.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material(color.Key, Palette[color.Key]);
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            foreach (Scene scene in Scenes)
                foreach (var (area, yaw, height) in scene.Blocks)
                {
                    var go = new GameObject("Block " + scene.Id);
                    go.transform.SetParent(parent, false);
                    go.transform.SetPositionAndRotation(new Vector3(area.center.x, height * 0.5f, area.center.y), Quaternion.Euler(0f, yaw, 0f));
                    go.AddComponent<BoxCollider>().size = new Vector3(area.width, height, area.height);
                }
        }

        // Made when first asked for, like the lists of the layout it reads.
        static Scene[] ownScenes;
        public static Scene[] Scenes => ownScenes ??= Together(Queue(), Town(), Border(), ImpoundYard(), Strip(), Banks(), Village(), WestLawn(), StaffYard(), Asphalt(), VillageGardens(), OldLand(), WestBank(), Fair(), WestDoors(), CheckpointRooms.Village());

        static Scene[] Together(params IEnumerable<Scene>[] parts)
        {
            var all = new List<Scene>();
            foreach (IEnumerable<Scene> part in parts)
                all.AddRange(part);
            return all.ToArray();
        }

        // ----- the scenes -----

        // The lanes of the queue: a car every six meters, never quite straight, here and there one is missing.
        // From west to east, everybody looks to the gate (270). The middle lane is CheckpointLayout.CrushableCars.
        static Scene Lanes() => new Scene("lanes", Zone.LongQueue, -104f, 0f, "Three lanes, eleven weeks. Whoever left his place for an hour painted his number on the road first.", s =>
        {
            s.C("Estate_B", -22f, 5.2f, 269f, Tan);
            s.C("Van_A", -15.6f, 5.5f, 272f, White);
            s.C("Oldtimer_A", -9.4f, 5f, 267f, Green);
            s.C("Camper", 3.4f, 5.6f, 271f, null);
            s.C("Oldtimer_B", 10.2f, 5f, 268f, Green);
            s.C("Pickup_A", 16.4f, 5.4f, 273f, Blue);
            s.C("Micro_A", 22.6f, 5f, 268f, Yellow);
            s.C("Taxi_B", -20.6f, -4.7f, 272f, null);
            s.C("Pickup_B", -14.2f, -4.6f, 268f, Green);
            s.C("Truck", -5.6f, -5.1f, 270f, null);
            s.C("Hatch_B", 3.2f, -4.5f, 266f, Yellow);
            s.C("Van_B", 9.6f, -5f, 271f, Red);
            s.C("Estate_A", 15.55f, -4.6f, 273f, Black);
            s.C("BakeryTruck", 21.8f, -5.7f, 270f, null);
            // eleven weeks, one stroke a day, along the edge of the road
            s.Tally(-24f, 8f, 25);
            s.Tally(-12f, 7.9f, 25);
            s.Tally(12f, 7.8f, 27);
            // the children of lane one own the gap
            s.Hopscotch(-3.6f, 3.4f, 4f);
            s.Ball(-2.4f, 0f, 4.2f, 0.13f, "coral", "white");
            // somebody began a scarf on the first day and never found a reason to stop: from car to car, a colour for every week
            string[] weeks = { "cloth_r", "hazard", "cloth_b", "blossom", "grass_l", "tent_o", "white", "petrol_l", "poppy", "mint", "canvas" };
            for (int i = 0; i < weeks.Length; i++)
                s.Box(-22.6f + i * 1.5f, 0.05f + (i % 2 == 0 ? 0.02f : 0f), -7.6f + (i % 3 - 1) * 0.12f, 1.62f, 0.02f, 0.26f, weeks[i], (i % 3 - 1) * 9f);
            s.Stool(-5.2f, -7.7f, "coral");
            s.Drum(-5.2f, 0.46f, -7.7f, 0.13f, 0.14f, "canvas", 7);
            s.Bar(-5.4f, 0.55f, -7.7f, -5f, 0.72f, -7.6f, 0.02f, "steel");
        });

        static IEnumerable<Scene> Queue()
        {
            yield return Lanes();

            // north of the road
            yield return new Scene("birthday", Zone.LongQueue, -113.6f, 13.2f, "Mina turned seven between lane one and the ditch. Everybody gave a candle, the baker gave the cake.", s =>
            {
                s.C("Estate_A", -4.4f, 0.4f, 4f, Green);
                s.C("Hatch_B", 4.6f, 0.2f, 355f, Blue);
                s.Table(0f, 0f, 2.3f, 0.95f, "wood_l", 0f, 0.74f, "cloth_w");
                s.Drum(0f, 0.755f, 0f, 0.26f, 0.12f, "blossom", 10);
                s.Drum(0f, 0.875f, 0f, 0.18f, 0.1f, "white", 10);
                for (int i = 0; i < 7; i++)
                    s.Drum(Mathf.Sin(i * 0.9f) * 0.13f, 0.975f, Mathf.Cos(i * 0.9f) * 0.13f, 0.012f, 0.1f, i % 2 == 0 ? "poppy" : "hazard", 4);
                string[] hats = { "poppy", "hazard", "sky", "grass_l", "coral" };
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.9f + i * 0.45f, z = i % 2 == 0 ? -0.3f : 0.3f;
                    s.Plate(x, 0.755f, z, "coral");
                    s.Cup(x + 0.17f, 0.755f, z, hats[i]);
                }
                s.Chair(-0.75f, 0.85f, 0f, "coral");
                s.Chair(0f, 0.9f, 4f, "hazard");
                s.Chair(0.8f, 0.85f, -6f, "petrol_l");
                s.Stool(-0.5f, -0.95f, "mint");
                s.Stool(0.45f, -1f, "coral");
                // the hats stayed on the chairs
                s.Drum(-0.75f, 0.47f, 0.82f, 0.09f, 0.12f, "poppy", 6);
                s.Drum(0.45f, 0.46f, -1f, 0.09f, 0.12f, "sky", 6);
                s.Bunting(-3.7f, 2f, 0.4f, 3.9f, 1.9f, 0.4f, 12, "poppy", "hazard", "sky", "grass_l", "blossom");
                s.Box(1.6f, 0f, -1.7f, 0.4f, 0.3f, 0.4f, "sky", 20f);
                s.Box(1.6f, 0f, -1.7f, 0.42f, 0.31f, 0.09f, "poppy", 20f);
                s.Teddy(2f, 0f, -1.2f);
            });
            yield return new Scene("chess", Zone.LongQueue, -95.4f, 13.4f, "The doctor of lane one against the driver of lane three, game 212. White moves in four days.", s =>
            {
                s.C("Hatch_A", -1.6f, 0.6f, 0f, White);
                s.C("Oldtimer_A", 3.2f, 0.4f, 8f, Red);
                // the board stands on the bonnet, two chairs beside the nose
                s.Chess(-1.6f, 0.86f, -0.9f, 0f, -9f);
                s.Chair(-3.1f, -1f, 270f, "petrol_l");
                s.Chair(-0.1f, -1.1f, 90f, "coral");
                s.Bottle(-0.95f, 0.84f, -1f);
                s.Cup(-2.2f, 0.84f, -1f, "hazard");
                // the score, in chalk on the ground
                s.Tally(-3.6f, -2.6f, 14);
                s.Tally(-0.6f, -2.6f, 13);
                s.Umbrella(-3.8f, 0.1f, 2.2f, 1.1f, "cloth_b", "white");
                s.Solid(-3.8f, 0.1f, 0.2f, 0.2f, 2f);
            });
            yield return new Scene("washing_day", Zone.LongQueue, -86.6f, 13.2f, "Wednesday is washing day, from the roof of the blue van to the roof of the red one. Both families have forgotten whose socks are whose.", s =>
            {
                s.C("Van_B", -2.9f, 0.6f, 356f, Blue);
                s.C("Van_A", 3f, 0.8f, 5f, Red);
                s.Washing(-2f, 2.45f, 0.2f, 2.1f, 2.4f, 0.3f, "skbok", "cloth_b", "hazard", "cloth_w", "coral", "mint");
                s.Washing(-2f, 2.3f, 1.8f, 2.1f, 2.35f, 1.9f, "tsb", "canvas_d", "cloth_r", "sky");
                s.Drum(-0.4f, 0f, -0.9f, 0.32f, 0.3f, "steel", 10);
                s.Drum(-0.4f, 0.3f, -0.9f, 0.28f, 0.02f, "sky", 10);
                s.Box(-0.4f, 0.12f, -1.15f, 0.36f, 0.56f, 0.04f, "wood_l", 0f, -18f);
                s.Crate(0.5f, -0.8f, 0.55f, 0.28f, 0.4f, "canvas", 12f, 0f, "cloth_w");
                s.Shoes(0.9f, -1.6f, 30f, "leather");
            });

            // south of the road
            yield return new Scene("orchestra", Zone.LongQueue, -123.4f, -12.6f, "The Lane Three Orchestra: two violins, a cello, a comb. They only know the one waltz, and now everybody does.", s =>
            {
                s.P("Camp_FireBarrel", 0.4f, 1.9f);
                for (int i = 0; i < 4; i++)
                {
                    float turn = i * 38f - 57f, a = turn * Mathf.Deg2Rad;
                    s.Chair(Mathf.Sin(a) * 1.9f, 1.2f - Mathf.Cos(a) * 1.9f, 180f - turn, i % 2 == 0 ? "wood" : "cloth_r");
                    float x = Mathf.Sin(a) * 1.15f, z = 1.2f - Mathf.Cos(a) * 1.15f;
                    s.Box(x, 0f, z, 0.03f, 0.9f, 0.03f, "iron");
                    s.Box(x, 0.9f, z, 0.36f, 0.26f, 0.02f, "paper", -turn, 24f);
                }
                // the cello rests on its chair, a violin on the next
                s.Box(-1.6f, 0.47f, 0.2f, 0.4f, 0.62f, 0.16f, "leather", 40f, -14f);
                s.Box(-1.62f, 1.05f, 0.27f, 0.05f, 0.6f, 0.05f, "wood_d", 40f, -14f);
                s.Box(0.6f, 0.48f, -0.6f, 0.2f, 0.06f, 0.36f, "rust", 70f);
                s.Box(0.6f, 0.52f, -0.6f, 0.03f, 0.03f, 0.62f, "wood_d", 70f);
                s.Drum(-2.6f, 0f, 0.9f, 0.2f, 0.03f, "leather", 8);
                s.Drum(-2.6f, 0.03f, 0.9f, 0.05f, 0.012f, "brass", 6);
            });
            yield return new Scene("corner_shop", Zone.LongQueue, -97.4f, -21.8f, "The corner shop has no corner, but it has hours. Soap against eggs, eggs against news, news for nothing.", s =>
            {
                s.C("Estate_B", 3.6f, 0.4f, 352f, White);
                s.Table(-0.4f, -0.3f, 2.4f, 0.8f, "wood", 0f, 0.8f, "tent_g");
                s.Crate(-1.2f, -0.3f, 0.5f, 0.2f, 0.5f, "wood_l", 0f, 0.82f, "poppy");
                s.Crate(-0.6f, -0.3f, 0.5f, 0.2f, 0.5f, "wood_l", 0f, 0.82f, "hazard");
                for (int i = 0; i < 5; i++)
                    s.Drum(i * 0.14f, 0.82f, -0.2f + i % 2 * 0.12f, 0.05f, 0.13f, i % 2 == 0 ? "steel" : "red", 6);
                s.Bottle(0.65f, 0.82f, -0.35f, "glass");
                s.Umbrella(-0.4f, 0.4f, 2.5f, 1.7f, "tent_g", "white");
                s.Board(-2.7f, -0.6f, 14f, 0.9f, 0.7f, "black", "line", "line", "hazard", "line");
                s.Stool(-0.2f, 0.9f, "hazard");
                s.Crate(1.4f, 0.5f, 0.6f, 0.4f, 0.5f, "wood_l", -14f, 0f, "grass_l");
                s.Crate(1.4f, 0.5f, 0.5f, 0.3f, 0.4f, "wood", 9f, 0.46f, "canvas");
            });
            yield return new Scene("dance_floor", Zone.LongQueue, -99f, -13f, "Twelve pallets make a dance floor. Saturdays until ten, then only slow ones because of the babies.", s =>
            {
                for (int i = 0; i < 12; i++)
                    s.Box(-1.65f + i % 4 * 1.1f, 0f, -1.1f + i / 4 * 1.1f, 1.06f, 0.11f, 1.06f, (i + i / 4) % 2 == 0 ? "wood" : "wood_l", i % 5 - 2f);
                foreach (float x in new[] { -2.5f, 2.5f })
                    foreach (float z in new[] { -1.9f, 1.9f })
                    {
                        s.Pole(x, z, 2.3f);
                        s.Solid(x, z, 0.2f, 0.2f, 2.3f);
                    }
                s.Bunting(-2.5f, 2.25f, -1.9f, 2.5f, 2.25f, 1.9f, 11, "tent_o", "white", "cloth_b");
                s.Bunting(2.5f, 2.25f, -1.9f, -2.5f, 2.25f, 1.9f, 11, "blossom", "white", "mint");
                s.Crate(-3.1f, 0.4f, 0.6f, 0.6f, 0.5f, "wood_d");
                s.Box(-3.1f, 0.6f, 0.4f, 0.46f, 0.14f, 0.4f, "leather");
                s.Drum(-3.1f, 0.74f, 0.4f, 0.16f, 0.015f, "black", 10);
                s.Drum(-2.9f, 0.76f, 0.56f, 0.2f, 0.16f, "brass", 8, -65f, 200f);
                s.Shoes(0.4f, -0.5f, 200f, "red");
                s.Shoes(0.5f, 0f, 20f, "black");
            });
            yield return new Scene("bath", Zone.LongQueue, -88.6f, -13f, "The bath. Hot on Fridays, families first, singers last because they never come out again.", s =>
            {
                s.C("Pickup_A", 3.6f, 0.6f, 8f, Tan);
                s.Box(0f, 0.12f, 0f, 1.7f, 0.5f, 0.8f, "white");
                s.Box(0f, 0.6f, 0f, 1.5f, 0.03f, 0.6f, "sky");
                s.Drum(-0.4f, 0.63f, 0.1f, 0.1f, 0.08f, "white", 6);
                s.Drum(0.3f, 0.63f, -0.1f, 0.14f, 0.1f, "white", 6);
                s.Box(0.6f, 0.63f, 0.05f, 0.12f, 0.08f, 0.16f, "hazard", 40f);
                foreach (float x in new[] { -0.7f, 0.7f })
                    s.Box(x, 0f, 0f, 0.1f, 0.12f, 0.6f, "iron");
                s.Solid(0f, 0f, 1.7f, 0.8f, 0.7f);
                // three sheets for decency, on the side of the road
                foreach (float x in new[] { -1.9f, 1.7f })
                {
                    s.Pole(x, 1.2f, 2.1f);
                    s.Solid(x, 1.2f, 0.2f, 0.2f, 2f);
                }
                s.Washing(-1.9f, 2.05f, 1.2f, 1.7f, 2.05f, 1.2f, "bbb", "sky", "cloth_w", "blossom");
                s.P("Camp_FireBarrel", -2.8f, -0.6f);
                s.Drum(-1.15f, 0f, 0.66f, 0.17f, 0.32f, "steel", 8);
                s.Shoes(-0.9f, -0.9f, 170f, "leather");
                s.Chair(1.4f, -0.3f, 60f, "mint");
                s.Box(1.4f, 0.47f, -0.3f, 0.4f, 0.1f, 0.4f, "cloth_r", 50f);
            });

            // the overflow meadow: when the road was full, the guards opened the gate to the field and closed it behind them
            yield return new Scene("drive_in", Zone.LongQueue, -110.6f, -45f, "The drive-in. Two bed sheets and the projector of the travelling cinema. They have one film, about the sea.", s =>
            {
                foreach (float x in new[] { -2.9f, 2.9f })
                {
                    s.Pole(x, 7f, 4f, "wood", 0.14f);
                    s.Solid(x, 7f, 0.4f, 0.4f, 4f);
                }
                s.Box(-1.4f, 1.1f, 7f, 2.8f, 2.7f, 0.04f, "white");
                s.Box(1.4f, 1.12f, 7.02f, 2.8f, 2.7f, 0.04f, "cloth_w");
                // the sea, as it hangs in everybody's head
                s.Box(0f, 1.3f, 6.95f, 5.2f, 0.7f, 0.02f, "sky");
                s.Box(0.9f, 1.95f, 6.93f, 0.7f, 0.14f, 0.02f, "red");
                s.Box(1f, 2.1f, 6.93f, 0.4f, 0.5f, 0.02f, "canvas", 0f, 0f, 12f);
                s.Bar(-2.9f, 3.9f, 7f, 2.9f, 3.9f, 7f, 0.06f, "wood_d");
                s.C("Estate_A", -6.4f, -1.6f, 194f, Red);
                s.C("Oldtimer_A", -2.2f, -2.8f, 184f, Black);
                s.C("Hatch_A", 2.2f, -2.8f, 177f, Yellow);
                s.C("Estate_B", 6.6f, -1.4f, 168f, Blue);
                s.Crate(0f, -0.6f, 0.6f, 0.9f, 0.6f, "wood");
                s.Box(0f, 0.92f, -0.6f, 0.26f, 0.32f, 0.5f, "iron");
                s.Drum(0f, 1.24f, -0.72f, 0.18f, 0.05f, "steel", 10, 90f, 90f);
                s.Drum(0f, 1.24f, -0.42f, 0.18f, 0.05f, "steel", 10, 90f, 90f);
                s.DeckChair(-1.7f, 2.4f, 176f, "tent_o");
                s.DeckChair(-0.7f, 2.2f, 182f, "cloth_b");
                s.Rug(1.6f, 2.6f, 2f, 1.5f, "cloth_r", "cream", 8f);
                s.Teddy(1.3f, 0.05f, 2.7f, "canvas_d");
                s.Teddy(1.8f, 0.05f, 2.5f, "leather");
            });
            yield return new Scene("allotment", Zone.LongQueue, -90.4f, -30.4f, "Three beds of beans, one of sunflowers. They planted in the second week, when planting still sounded like a joke.", s =>
            {
                s.C("Camper", 2.2f, 4.2f, 90f, null);
                s.Bed4(-2.6f, 1f, 2.4f, 1.1f, 0f, "poppy", "grass_l", "hazard");
                s.Bed4(0.9f, 1f, 2.4f, 1.1f, 0f, "grass_l", "coral");
                s.Bed4(-2.6f, -1.4f, 2.4f, 1.1f, 0f, "blossom", "white", "blossom");
                s.Bed4(0.9f, -1.4f, 2.4f, 1.1f, 0f, "tent_o", "grass_l", "poppy");
                for (int i = 0; i < 6; i++)
                {
                    float x = -3.6f + i * 0.5f, h = 1.3f + i * 7 % 4 * 0.14f;
                    s.Bar(x, 0f, 2.3f, x + 0.04f, h, 2.3f, 0.04f, "grass_d");
                    s.Drum(x + 0.04f, h - 0.05f, 2.25f, 0.17f, 0.05f, "hazard", 8, -65f);
                    s.Drum(x + 0.04f, h - 0.02f, 2.21f, 0.08f, 0.05f, "leather", 7, -65f);
                }
                s.Drum(3.2f, 0f, 0.6f, 0.19f, 0.34f, "tent_g", 8);
                s.Bar(3.3f, 0.2f, 0.6f, 3.66f, 0.42f, 0.5f, 0.05f, "tent_g");
                s.Chair(3.3f, -1.2f, 70f, "wood");
            });
            yield return new Scene("workshop", Zone.LongQueue, -98.4f, -63.2f, "Every engine in the queue was mended here at least twice. None of them had to go anywhere.", s =>
            {
                s.C("Taxi_A", -4.4f, 1.6f, 12f, null);
                s.C("Pickup_B", 4.6f, 0.4f, 340f, White);
                foreach (int a in new[] { -1, 1 })
                {
                    s.Bar(a * 1.2f, 0f, 1.4f, 0f, 2.8f, 2f, 0.1f, "wood_d");
                    s.Bar(a * 1.2f, 0f, 2.8f, 0f, 2.8f, 2f, 0.1f, "wood_d");
                }
                s.Solid(0f, 2f, 2.2f, 1.2f, 2.4f);
                s.Bar(0f, 2.7f, 2f, 0f, 1.5f, 2f, 0.03f, "steel");
                s.Box(0f, 0.95f, 2f, 0.6f, 0.5f, 0.45f, "steel_d", 15f);
                s.Box(0f, 1.42f, 2f, 0.4f, 0.12f, 0.3f, "rust", 15f);
                s.Tyre(1.45f, 0f, 2.7f);
                s.Tyre(1.45f, 0.22f, 2.72f);
                s.Tyre(1.47f, 0.44f, 2.68f);
                s.Solid(1.45f, 2.7f, 0.6f, 0.6f, 0.6f);
                s.Table(-0.6f, -1.7f, 1.9f, 0.7f, "wood");
                s.Box(-1.1f, 0.74f, -1.7f, 0.4f, 0.2f, 0.2f, "red", 8f);
                s.Box(-0.5f, 0.74f, -1.6f, 0.05f, 0.03f, 0.34f, "steel", 40f);
                s.Box(-0.3f, 0.74f, -1.8f, 0.05f, 0.03f, 0.28f, "steel", 100f);
                s.Drum(0.1f, 0.74f, -1.7f, 0.08f, 0.2f, "hazard", 7);
                s.Box(-0.2f, 0.004f, 0.3f, 1.2f, 0.014f, 0.8f, "asphalt_d", 24f);
            });
            yield return new Scene("wedding", Zone.LongQueue, -109.6f, -72.6f, "Lane one married lane three. The registrar was in lane two, he had his stamp with him.", s =>
            {
                s.C("Oldtimer_B", 1.4f, 5.8f, 290f, White);
                foreach (float x in new[] { -1.1f, 1.1f })
                {
                    s.Pole(x, 2.6f, 2.3f, "wood_l", 0.09f);
                    s.Solid(x, 2.6f, 0.3f, 0.3f, 2.3f);
                    for (int i = 0; i < 4; i++)
                        s.Box(x + (i % 2 - 0.5f) * 0.1f, 0.5f + i * 0.46f, 2.56f, 0.22f, 0.2f, 0.2f, i % 2 == 0 ? "grass_d" : "blossom", i * 33f);
                }
                s.Bar(-1.1f, 2.3f, 2.6f, 1.1f, 2.3f, 2.6f, 0.09f, "wood_l");
                for (int i = 0; i < 7; i++)
                    s.Box(-0.95f + i * 0.31f, 2.26f + i % 2 * 0.08f, 2.56f, 0.26f, 0.2f, 0.24f, i % 3 == 0 ? "poppy" : i % 3 == 1 ? "grass_d" : "white", i * 27f);
                s.Box(0f, 0.012f, 0f, 1f, 0.016f, 5f, "cloth_w");
                string[] seats = { "wood", "coral", "wood_l", "petrol_l", "canvas_d", "wood", "hazard", "wood_l" };
                for (int i = 0; i < 8; i++)
                    s.Chair((i % 2 == 0 ? -1f : 1f) * (1f + i / 2 % 2 * 0.6f), -1.6f + i / 4 * 1.2f, 180f + i * 5 % 7 - 3f, seats[i]);
                for (int i = 0; i < 14; i++)
                    s.Box(Mathf.Sin(i * 2.4f) * 0.8f, 0.034f, i * 0.33f - 2f, 0.07f, 0.012f, 0.06f, i % 3 == 0 ? "poppy" : "blossom", i * 40f);
                s.Table(-3f, 1.8f, 0.9f, 0.6f, "wood_l", 0f, 0.74f, "white");
                s.Book(-3f, 0.755f, 1.8f, "red", 12f);
            });
            yield return new Scene("turned_back", Zone.LongQueue, -86.9f, -72.6f, "They were turned back four times. The fifth time they stayed at the fire and told the others how it goes.", s =>
            {
                s.C("Van_A", 0.2f, 5.6f, 84f, Tan);
                s.C("Micro_A", -0.6f, -4.8f, 95f, Green);
                s.P("Camp_FireBarrel", 0f, 0f);
                s.Bar(-1.8f, 0.2f, -0.9f, -1.5f, 0.2f, 0.8f, 0.36f, "wood_d");
                s.Bar(-0.7f, 0.2f, -1.9f, 1f, 0.2f, -1.7f, 0.36f, "wood_d");
                s.Bar(2.15f, 0.2f, -0.7f, 2.05f, 0.2f, 0.9f, 0.36f, "wood_d");
                s.Cup(-1.65f, 0.38f, 0f, "steel");
                s.Cup(0.2f, 0.38f, -1.8f, "steel");
                s.Box(2.1f, 0.38f, 0.1f, 0.5f, 0.08f, 0.5f, "cloth_b", 12f);
                // the four refusals, nailed to a post
                s.Pole(2.8f, -1.4f, 1.6f, "wood", 0.12f);
                for (int i = 0; i < 4; i++)
                    s.Box(2.8f, 0.6f + i * 0.24f, -1.48f, 0.3f, 0.2f, 0.012f, i == 3 ? "coral" : "paper", 0f, 0f, i * 5 - 8f);
            });
            yield return new Scene("stargazer", Zone.LongQueue, -122.4f, -49.6f, "He counts the lamps on the wall every night and writes down which one blinks. He says they answer.", s =>
            {
                s.C("Micro_B", -2.6f, 1.4f, 60f, Blue);
                foreach (float a in new[] { 0f, 2.1f, 4.2f })
                    s.Bar(Mathf.Sin(a) * 0.4f, 0f, Mathf.Cos(a) * 0.4f, 0f, 1.1f, 0f, 0.05f, "wood");
                s.Bar(-0.4f, 0.95f, -0.1f, 0.5f, 1.4f, 0.15f, 0.13f, "brass");
                s.Bar(0.5f, 1.4f, 0.15f, 0.85f, 1.57f, 0.25f, 0.17f, "petrol");
                s.Solid(0f, 0f, 0.6f, 0.6f, 1.2f);
                s.Stool(-0.8f, -0.4f, "wood");
                s.Table(0.9f, -1.3f, 0.8f, 0.6f, "wood_l", 10f);
                s.Book(0.85f, 0.74f, -1.3f, "blue", 24f);
                s.Drum(1.15f, 0.74f, -1.15f, 0.05f, 0.2f, "brass", 6);
                // the wall in chalk, with every lamp
                for (int i = 0; i < 6; i++)
                    s.Chalk(-0.9f + i * 0.4f, -2.3f, 0.12f, 0.12f, 45f, i == 4 ? "poppy" : "hazard");
                s.Chalk(0.1f, -2.6f, 2.6f, 0.06f);
            });
            yield return new Scene("puppets", Zone.LongQueue, -122.6f, -72.4f, "A puppet stage made of a wardrobe. Tonight: The Guard Who Lost His Key. The guards came too, in the back row.", s =>
            {
                s.C("Hatch_B", 4.6f, 0f, 200f, Tan);
                s.Box(0f, 0f, 1.6f, 1.7f, 1f, 0.6f, "wood");
                s.Box(-0.78f, 1f, 1.6f, 0.14f, 1f, 0.6f, "wood_d");
                s.Box(0.78f, 1f, 1.6f, 0.14f, 1f, 0.6f, "wood_d");
                s.Box(0f, 2f, 1.6f, 1.9f, 0.16f, 0.7f, "wood_d");
                s.Box(0f, 1f, 1.86f, 1.4f, 1f, 0.04f, "petrol_l");
                s.Solid(0f, 1.6f, 1.8f, 0.6f, 2.1f);
                foreach (int a in new[] { -1, 1 })
                    s.Box(a * 0.55f, 1.05f, 1.36f, 0.3f, 0.92f, 0.08f, "red", 0f, 0f, a * 4f);
                s.Box(-0.16f, 1.02f, 1.5f, 0.16f, 0.34f, 0.1f, "blue");
                s.Drum(-0.16f, 1.36f, 1.5f, 0.07f, 0.13f, "cream", 7);
                s.Box(0.2f, 1.02f, 1.52f, 0.16f, 0.28f, 0.1f, "blossom", 12f);
                s.Drum(0.2f, 1.3f, 1.52f, 0.07f, 0.13f, "cream", 7);
                s.Bench(-0.2f, -0.2f, 1.8f);
                s.Bench(0.1f, -1f, 2f, 3f);
                s.Bench(-0.1f, -1.9f, 2.4f, -2f, "steel_d");
                s.Box(0.4f, 0.44f, -1.9f, 0.26f, 0.1f, 0.28f, "olive", 12f);
            });
            yield return new Scene("kites", Zone.LongQueue, -106.6f, -31.6f, "The children tried to send letters over with kites. One arrived, the answer was a drawing of a cake.", s =>
            {
                s.P("Post_Signs_B", 2.6f, 1.8f);
                s.Table(0f, 0f, 1.8f, 0.8f, "wood_l", -8f);
                string[] sails = { "poppy", "sky", "hazard" };
                for (int i = 0; i < 3; i++)
                {
                    float x = -2.3f + i * 0.3f, z = 0.9f - i * 1.3f;
                    s.Box(x, 0.03f + i * 0.004f, z, 0.6f, 0.02f, 0.6f, sails[i], 45f + i * 12f);
                    for (int k = 1; k < 5; k++)
                        s.Box(x - 0.3f - k * 0.2f, 0.02f, z - 0.35f - k * 0.06f * i, 0.1f, 0.012f, 0.14f, k % 2 == 0 ? "white" : sails[(i + 1) % 3], k * 35f);
                }
                s.Box(-0.4f, 0.75f, 0.05f, 0.5f, 0.012f, 0.36f, "sky", 20f);
                s.Drum(0.3f, 0.75f, 0f, 0.07f, 0.12f, "wood", 8);
                s.Box(0.6f, 0.75f, 0.1f, 0.2f, 0.012f, 0.14f, "paper", 40f);
                s.Bench(0.1f, -0.8f, 1.6f, -8f);
            });
            yield return new Scene("way_home", Zone.LongQueue, -117f, -26.6f, "The board says how far it is to everywhere else. Somebody has corrected all the numbers upwards.", s =>
            {
                s.P("Post_Signs_A", 0f, 0.6f);
                s.C("Hatch_A", 4.4f, -3.4f, 118f, Green);
                s.Case(-1.1f, 0f, -0.2f, "leather", 14f);
                s.Case(-1.1f, 0.21f, -0.2f, "petrol", -6f, 0.5f);
                s.Drum(1.1f, 0f, 0f, 0.13f, 0.4f, "cloth_b", 7);
                s.Shoes(-0.4f, -0.8f, 40f, "leather");
            });
        }

        // The town that grew out of the queue: lanes with names, a middle with a fire, quarters after the numbers people drew.
        static IEnumerable<Scene> Town()
        {
            yield return new Scene("numbers", Zone.WaitingTown, -97.8f, 21.6f, "Draw a number, wait until it is called. The board has said NOW SERVING 0 since the morning it was hung up.", s =>
            {
                s.P("Camp_TicketBooth", 0f, 1f);
                s.P("Post_Loudspeaker", -2.9f, 1.8f);
                // ropes for a line that goes three times around itself, and the numbers of those who gave up
                for (int row = 0; row < 3; row++)
                    for (int i = 0; i < 4; i++)
                    {
                        s.Drum(-2.2f + i * 1.3f, 0f, -1.2f - row * 0.85f, 0.04f, 0.85f, "brass", 6);
                        s.Drum(-2.2f + i * 1.3f, 0f, -1.2f - row * 0.85f, 0.14f, 0.03f, "brass", 8);
                        if (i < 3)
                            s.Bar(-2.2f + i * 1.3f, 0.78f, -1.2f - row * 0.85f, -0.9f + i * 1.3f, 0.78f, -1.2f - row * 0.85f, 0.045f, "red");
                    }
                for (int i = 0; i < 16; i++)
                    s.Box(Mathf.Sin(i * 4.1f) * 2.6f, 0.014f + i % 3 * 0.004f, -1.6f + Mathf.Cos(i * 2.7f) * 1.4f, 0.13f, 0.01f, 0.09f, i % 4 == 0 ? "coral" : "paper", i * 47f);
            });
            yield return new Scene("first_hundred", Zone.WaitingTown, -112.4f, 23f, "The First Hundred. They say it like a title, and they still get up first in the morning.", s =>
            {
                s.P("Camp_Tent_A", -4f, -0.4f);
                s.P("Camp_Tent_C", 3.4f, -0.2f, 6f);
                s.Table(-0.2f, 0.2f, 1.2f, 0.8f, "wood_l", 6f);
                s.Pot(-0.4f, 0.74f, 0.2f, "red");
                s.Cup(0.05f, 0.74f, 0f);
                s.Cup(0.2f, 0.74f, 0.35f, "petrol_l");
                s.Stool(-1f, 0.1f, "coral");
                s.Stool(0.6f, 0.7f, "wood");
                s.Board(-0.3f, 2f, 0f, 1.4f, 0.5f, "cream", "petrol", "coral");
                s.Shoes(-4.6f, -3.1f, 10f, "leather");
                s.Shoes(-4.2f, -3.2f, -8f, "red");
                s.Shoes(-3.9f, -3.1f, 14f, "blue");
                s.Flowers(1.2f, 0f, -2.8f, "poppy");
                s.Flowers(1.6f, 0f, -3f, "hazard", "steel");
            });
            yield return new Scene("hammock", Zone.WaitingTown, -90f, 21.8f, "Number 311 has the hammock on even days, number 312 on odd ones. On the 31st there was trouble.", s =>
            {
                s.P("Camp_Tent_B", -3.4f, 0f, 4f);
                s.P("Camp_Tent_D", 3.6f, 0.4f, 356f);
                foreach (float z in new[] { -1.7f, 1.3f })
                {
                    s.Pole(0f, z, 1.5f, "wood", 0.1f);
                    s.Solid(0f, z, 0.25f, 0.25f, 1.5f);
                }
                s.Bar(0f, 1.3f, -1.7f, 0f, 0.75f, -0.9f, 0.05f, "canvas");
                s.Bar(0f, 1.3f, 1.3f, 0f, 0.75f, 0.5f, 0.05f, "canvas");
                s.Box(0f, 0.6f, -0.2f, 0.7f, 0.08f, 1.5f, "tent_o");
                s.Box(0f, 0.6f, -0.2f, 0.72f, 0.09f, 0.2f, "white");
                s.Box(0f, 0.7f, 0.35f, 0.42f, 0.1f, 0.26f, "cloth_b");
                s.Book(0.6f, 0f, -0.6f, "green", 30f);
                s.Book(0.6f, 0.055f, -0.58f, "red", 12f);
                s.Drum(-0.7f, 0f, -0.4f, 0.12f, 0.24f, "steel", 7);
            });
            yield return new Scene("pump_yard", Zone.WaitingTown, -114.6f, 39.4f, "Pump Yard. Whoever fetches water brings news, that is the price. Four families, one line, no secrets.", s =>
            {
                s.P("Camp_Tent_D", -3.4f, -4.4f, 352f);
                s.P("Camp_Tent_A", 4.2f, -3.8f, 8f);
                s.P("Camp_Tent_C", -3.2f, 5.6f, 4f);
                s.P("Camp_Tent_B", 4f, 6.2f, 350f);
                s.P("Camp_Washing", 1.9f, 1.4f, 10f);
                s.Drum(0f, 0f, -0.8f, 0.5f, 0.12f, "concrete", 10);
                s.Drum(0f, 0.12f, -0.8f, 0.12f, 1f, "tent_g", 8);
                s.Drum(0f, 1.12f, -0.8f, 0.16f, 0.12f, "iron", 8);
                s.Bar(0f, 1f, -0.85f, 0f, 0.86f, -1.25f, 0.08f, "tent_g");
                s.Bar(0f, 1.18f, -0.7f, 0f, 1.5f, -0.2f, 0.05f, "iron");
                s.Solid(0f, -0.8f, 0.6f, 0.6f, 1.3f);
                s.Drum(0f, 0.12f, -1.25f, 0.14f, 0.26f, "steel", 8);
                s.Drum(-0.8f, 0f, -1.3f, 0.15f, 0.28f, "sky", 8);
                s.Drum(-1.1f, 0f, -1f, 0.15f, 0.28f, "coral", 8);
                s.Drum(0.8f, 0f, -1.4f, 0.15f, 0.28f, "hazard", 8);
                for (int i = 0; i < 5; i++)
                    s.Box(-0.6f + i * 0.5f, 0.012f, -2.1f - i % 2 * 0.24f, 0.4f, 0.03f, 0.34f, "concrete", i * 17f);
            });
            yield return new Scene("middle", Zone.WaitingTown, -99f, 47.4f, "The Middle. Here the days were called out, the soup was shared, and every evening somebody read the announcement aloud with a different voice.", s =>
            {
                s.P("Camp_Library", -8.2f, 5.2f);
                s.P("Camp_Barber", -7.4f, -6f);
                s.P("Camp_FireBarrel", 1.4f, 3.6f);
                s.P("Post_Loudspeaker", 4.6f, 1.6f);
                s.Bench(0f, 4.6f, 1.6f, 30f);
                s.Bench(3.9f, 5.2f, 1.6f, -34f, "coral");
                // the pole with an arm for every place somebody wanted to go to
                s.Pole(1.2f, -2f, 3f, "wood", 0.14f);
                s.Solid(1.2f, -2f, 0.4f, 0.4f, 3f);
                string[] arms = { "white", "hazard", "coral", "mint", "sky", "white" };
                for (int i = 0; i < arms.Length; i++)
                    s.Box(1.2f + (i % 2 == 0 ? 0.42f : -0.42f), 1.2f + i * 0.3f, -2.1f, 0.95f, 0.2f, 0.04f, arms[i], i * 16f - 40f);
                // wishes under stones
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 0.7f, r = 0.8f + i % 2 * 0.24f;
                    s.Box(1.2f + Mathf.Sin(a) * r, 0.012f, -2f + Mathf.Cos(a) * r, 0.17f, 0.012f, 0.12f, i % 3 == 0 ? "blossom" : "paper", i * 40f);
                    s.Drum(1.2f + Mathf.Sin(a) * r, 0.028f, -2f + Mathf.Cos(a) * r, 0.05f, 0.05f, "concrete", 6);
                }
                s.Bunting(-7f, 2.7f, 4.4f, 4.6f, 3f, 1.6f, 17, "tent_o", "white", "tent_b", "blossom");
            });
            yield return new Scene("soup", Zone.WaitingTown, -94f, 32.6f, "One soup for four hundred. The recipe is on the pot: take what there is, add what somebody brings, never say what it was.", s =>
            {
                s.Table(-1.8f, 0f, 2.6f, 0.8f, "wood", 0f, 0.74f, "cloth_b");
                s.Table(2f, 0f, 2.6f, 0.8f, "wood", 0f, 0.74f, "canvas");
                foreach (float x in new[] { -1.8f, 2f })
                {
                    s.Bench(x, 0.8f, 2.4f);
                    s.Bench(x, -0.8f, 2.4f);
                }
                string[] soup = { "tent_o", "coral", "grass_l" };
                for (int i = 0; i < 8; i++)
                    s.Plate(-2.7f + i * 0.72f + (i > 3 ? 0.6f : 0f), 0.755f, i % 2 == 0 ? -0.2f : 0.2f, soup[i % 3]);
                s.Pot(-1.8f, 0.755f, 0f, "red", 0.2f);
                s.Box(2f, 0.755f, 0f, 0.34f, 0.12f, 0.16f, "wood_l", 14f);
                s.Crate(5f, 1.6f, 0.7f, 0.5f, 0.5f, "wood_l", 12f, 0f, "canvas");
                s.Crate(5.1f, 0.8f, 0.6f, 0.4f, 0.5f, "wood", -8f, 0f, "grass_l");
            });
            yield return new Scene("school", Zone.WaitingTown, -111.6f, 55.8f, "School is every morning at eight in the yellow bus, and outside when it is warm. Geography is hardest: nobody knows where they are.", s =>
            {
                s.Board(0f, 2.6f, 0f, 2.2f, 1.1f, "petrol", "line", "hazard", "line", "line");
                for (int row = 0; row < 3; row++)
                    foreach (float x in new[] { -1.4f, 1.4f })
                        s.Bench(x, 0.8f - row, 1.9f, 180f, row % 2 == 0 ? "wood_l" : "coral");
                s.Table(2.4f, 2.4f, 0.8f, 0.6f, "wood");
                s.Drum(2.4f, 0.74f, 2.4f, 0.1f, 0.04f, "brass", 7);
                s.Drum(2.4f, 0.8f, 2.4f, 0.15f, 0.26f, "sky");
                s.Drum(2.4f, 0.88f, 2.4f, 0.155f, 0.08f, "grass");
                s.Drum(-2.2f, 0f, 2.4f, 0.1f, 0.5f, "wood_d", 6);
                s.Drum(-2.2f, 0.5f, 2.4f, 0.12f, 0.16f, "brass", 7);
                s.Hopscotch(4.4f, -1.4f, -6f);
                s.Ball(-3.4f, 0f, -0.4f, 0.15f, "sky", "poppy");
                for (int i = 0; i < 6; i++)
                    s.Shoes(-1.6f + i * 0.45f, 4f, i * 8f - 16f, i % 3 == 0 ? "red" : i % 3 == 1 ? "leather" : "blue");
            });
            yield return new Scene("balconies", Zone.WaitingTown, -90.2f, 46.6f, "Balcony Row. No tent has a balcony, so they hung the flower boxes on the ropes. One neighbour complained about the noise of the tomatoes.", s =>
            {
                s.P("Camp_Tent_C", -3.8f, -0.8f, 354f);
                s.P("Camp_Tent_A", 1.6f, -1f, 6f);
                s.P("Camp_Tent_D", 4f, 4.4f, 350f);
                for (int i = 0; i < 4; i++)
                {
                    float z = -2.4f + i * 0.75f;
                    s.Box(-1.2f, 0f, z, 0.24f, 0.2f, 0.62f, "coral", 4f);
                    s.Box(-1.2f, 0.2f, z, 0.2f, 0.12f, 0.56f, "grass_d", 4f);
                    s.Box(-1.22f, 0.32f, z - 0.12f, 0.1f, 0.08f, 0.1f, i % 2 == 0 ? "poppy" : "blossom", 30f);
                    s.Box(-1.16f, 0.3f, z + 0.18f, 0.1f, 0.08f, 0.1f, i % 2 == 0 ? "white" : "hazard", 60f);
                }
                s.DeckChair(0.6f, 3f, 20f, "poppy");
                s.Radio(1.4f, 0f, 2.8f, 14f);
                s.Umbrella(-0.6f, 3.4f, 2.1f, 1.1f, "hazard", "white");
                s.Solid(-0.6f, 3.4f, 0.2f, 0.2f, 2f);
            });
            yield return new Scene("football", Zone.WaitingTown, -93.6f, 69f, "Lanes against tents, every Sunday. It stands 114 to 109, and both sides say they are behind.", s =>
            {
                s.P("Camp_Goal", -6.4f, 0.4f, 270f);
                s.P("Camp_Goal", 4.4f, 0.4f, 90f);
                foreach (float z in new[] { -4f, 4.8f })
                    s.Box(-1f, 0.006f, z, 10f, 0.014f, 0.09f, "line");
                foreach (float x in new[] { -6f, -1f, 4f })
                    s.Box(x, 0.006f, 0.4f, 0.09f, 0.014f, 8.7f, "line");
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * 360f;
                    Vector2 q = CheckpointLayout.Turn(new Vector2(0f, 1.6f), a);
                    s.Box(-1f + q.x, 0.006f, 0.4f + q.y, 0.64f, 0.012f, 0.09f, "line", a);
                }
                s.Ball(1.6f, 0f, 1.2f, 0.14f, "white", "black");
                s.Board(-3f, 6f, 0f, 1.6f, 0.8f, "black", "line", "hazard");
                s.Bench(1.4f, 6.1f, 2f);
                s.Box(0.9f, 0.44f, 6.1f, 0.4f, 0.06f, 0.3f, "tent_o", 14f);
                s.Box(1.8f, 0.44f, 6.1f, 0.4f, 0.06f, 0.3f, "sky", -8f);
                s.Drum(2.8f, 0f, 6f, 0.16f, 0.3f, "steel");
            });
            yield return new Scene("post_office", Zone.WaitingTown, -94.6f, 77.4f, "The post office. Letters to the other side go up on the wire and wait for wind. Outgoing: 1,204. Incoming: one cake.", s =>
            {
                s.Table(4f, 0f, 1.6f, 0.7f, "wood", 0f, 0.9f);
                s.Box(3.6f, 0.9f, 0f, 0.4f, 0.24f, 0.3f, "hazard", 6f);
                s.Box(3.6f, 1.05f, -0.16f, 0.24f, 0.03f, 0.01f, "black", 6f);
                s.Box(4.2f, 0.9f, 0.05f, 0.24f, 0.1f, 0.17f, "paper", 12f);
                s.Box(4.55f, 0.9f, -0.1f, 0.2f, 0.05f, 0.14f, "paper", 40f);
                foreach (float x in new[] { -2.6f, 2.6f })
                {
                    s.Pole(x, 1f, 2.4f);
                    s.Solid(x, 1f, 0.2f, 0.2f, 2.4f);
                }
                for (int line = 0; line < 3; line++)
                {
                    float y = 1.3f + line * 0.5f;
                    s.Bar(-2.6f, y, 1f, 2.6f, y, 1f, 0.02f, "steel");
                    for (int i = 0; i < 11; i++)
                        if ((i + line * 3) % 5 != 0)
                            s.Box(-2.2f + i * 0.44f, y - 0.2f, 1f, 0.24f, 0.17f, 0.01f, (i * 3 + line) % 7 == 0 ? "blossom" : (i + line) % 4 == 0 ? "sky" : "paper", i * 7 % 12 - 6f, i % 3 * 8f - 8f);
                }
            });
            yield return new Scene("last_street", Zone.WaitingTown, -115.4f, 74.6f, "The last street, numbers from 390. From here one sees the wall best, so the rents would be highest, if there were any.", s =>
            {
                s.P("Camp_Tent_B", -3.6f, 1.4f, 8f);
                s.C("Pickup_B", -8.6f, 0.6f, 350f, Red);
                s.Rug(-0.4f, 0.4f, 1.8f, 1.2f, "petrol", "cream", 12f);
                s.Box(-0.8f, 0.05f, 0.5f, 0.4f, 0.12f, 0.4f, "cloth_r", 20f);
                s.Box(0f, 0.05f, 0.2f, 0.4f, 0.12f, 0.4f, "hazard", -12f);
                s.Drum(-0.4f, 0.05f, 0.4f, 0.16f, 0.2f, "brass");
                s.Cup(-0.2f, 0.05f, 0.65f, "coral");
            });
        }

        // The crossing: everything is ready to let somebody through, and has never done it.
        static IEnumerable<Scene> Border()
        {
            yield return new Scene("lane_check", Zone.Inspection, -79f, 11f, "The first look at the papers. The box says APPROVED, it is empty and has a cobweb. The other one needed a second box.", s =>
            {
                s.C("Police_A", -0.6f, 6.6f, 268f, null);
                s.P("Camp_FireBarrel", 2.4f, 1.4f);
                s.P("Post_Sandbags_A", -3f, -1.6f, 90f);
                s.Table(2.2f, -1.6f, 1.4f, 0.7f, "steel_d", 4f);
                s.Crate(1.8f, -1.6f, 0.32f, 0.2f, 0.4f, "tent_g", 4f, 0.74f);
                s.Crate(2.3f, -1.6f, 0.32f, 0.2f, 0.4f, "red", 4f, 0.74f, "paper");
                s.Box(2.32f, 0.94f, -1.6f, 0.26f, 0.12f, 0.34f, "paper", 10f);
                s.Box(2.9f, 0f, -1.9f, 0.3f, 0.14f, 0.24f, "paper", 30f);
                s.Chair(2.2f, -0.8f, 180f, "olive");
                s.Stool(1.4f, 2.6f, "olive");
                s.Stool(3.4f, 2.4f, "hazard");
            });
            yield return new Scene("booths", Zone.Inspection, -59f, 0f, "Two islands, two booths. In one the lamp is still on. The driving instructor used the outer lane for lessons, nobody was in the way.", s =>
            {
                s.P("Post_Booth", -1f, 4.8f, 0f);
                s.P("Post_Booth", -1f, -7.6f, 180f);
                s.P("Post_Barrier", 11.4f, 8.4f, 90f);
                s.P("Post_Barrier", 11.4f, -8.8f, 90f);
                s.P("Post_Pit", -8.4f, 7.6f);
                s.C("Estate_A", 3.6f, 7.6f, 271f, Yellow);
                for (int i = 0; i < 5; i++)
                {
                    s.Drum(-12f + i * 2f, 0f, i % 2 == 0 ? -7f : -8.4f, 0.17f, 0.04f, "black", 6);
                    s.Drum(-12f + i * 2f, 0.04f, i % 2 == 0 ? -7f : -8.4f, 0.1f, 0.42f, i == 3 ? "white" : "tent_o", 7);
                }
            });
            yield return new Scene("searched", Zone.Inspection, -52.6f, -19.4f, "They took the camper apart in one afternoon and laid everything on the ground, in rows, with numbers. Nothing was found. Nobody put it back.", s =>
            {
                s.C("Camper", -1.4f, -4.9f, 92f, null);
                string[] things = { "leather", "cloth_r", "petrol_l", "white", "hazard", "sky", "wood_l", "coral" };
                for (int row = 0; row < 4; row++)
                    for (int i = 0; i < 7; i++)
                    {
                        float x = -5f + i * 1.15f, z = -2.4f + row * 1.1f;
                        s.Chalk(x + 0.42f, z - 0.32f, 0.12f, 0.16f, 0f, "hazard");
                        string color = things[(i * 3 + row * 5) % things.Length];
                        switch ((i + row * 3) % 7)
                        {
                            case 0: s.Case(x, 0f, z, color, 0f, 0.6f); break;
                            case 1: s.Shoes(x, z, 0f, color); break;
                            case 2: s.Drum(x, 0f, z, 0.14f, 0.18f, "steel"); break;
                            case 3: s.Box(x, 0f, z, 0.46f, 0.06f, 0.36f, color); s.Box(x, 0.06f, z, 0.42f, 0.05f, 0.32f, things[(i + row) % 8]); break;
                            case 4: s.Book(x - 0.12f, 0f, z, "red"); s.Book(x + 0.14f, 0f, z, "blue"); break;
                            case 5: s.Bottle(x, 0f, z); s.Cup(x + 0.2f, 0f, z, color); break;
                            default: s.Teddy(x, 0f, z); break;
                        }
                    }
                s.Board(-6.6f, 1.6f, 20f, 0.8f, 0.5f, "white", "petrol", "coral");
            });
            yield return new Scene("lost_children", Zone.Inspection, -57f, 19.6f, "The corner for children who lost their parents, or the other way round. Small chairs, a big one, and a list with both sorts of names.", s =>
            {
                s.Rug(0f, 0f, 3.2f, 2.2f, "sky", "hazard");
                s.Table(0f, 0f, 0.9f, 0.7f, "coral", 0f, 0.46f);
                foreach (float x in new[] { -0.8f, 0.8f })
                {
                    s.Box(x, 0.05f, 0f, 0.32f, 0.26f, 0.32f, x < 0f ? "hazard" : "mint");
                    s.Box(x + Mathf.Sign(x) * 0.15f, 0.31f, 0f, 0.05f, 0.28f, 0.32f, x < 0f ? "hazard" : "mint");
                }
                for (int i = 0; i < 6; i++)
                    s.Box(-0.2f + i % 3 * 0.17f, 0.47f + i / 3 * 0.12f, i / 3 * 0.02f, 0.12f, 0.12f, 0.12f, i % 3 == 0 ? "poppy" : i % 3 == 1 ? "sky" : "hazard", i * 13f);
                s.Teddy(-0.9f, 0.05f, 0.7f, "canvas_d");
                s.Board(2.4f, 0.8f, -10f, 1f, 0.9f, "cream", "coral", "petrol", "coral", "petrol");
                s.Bench(-2.7f, 0.5f, 1.8f, 90f, "mint");
            });
            yield return new Scene("forecourt", Zone.Inspection, -37.4f, 0f, "Twenty steps before the gate. The lines on the ground are for a queue of four. The kettle belongs to the man in the tin suit.", s =>
            {
                s.P("Post_Sandbags_B", 0.6f, 10.6f, 90f);
                s.P("Post_Sandbags_A", -1.6f, -10.4f, 90f);
                s.P("Post_Signs_C", -4.6f, 9.6f);
                s.P("Post_Loudspeaker", 3f, -11.4f);
                s.P("Post_FlagRow", 1.6f, 18.4f);
                s.P("Post_Cones", -5.6f, -8.4f, 20f);
                s.Table(4.9f, 10.4f, 0.8f, 0.6f, "steel_d", 90f);
                s.Drum(4.9f, 0.74f, 10.4f, 0.11f, 0.17f, "red");
                s.Cup(5f, 0.74f, 10.1f, "white");
                for (int i = 0; i < 4; i++)
                    s.Chalk(-6f, 1.6f + i * 0.9f, 0.5f, 0.09f, 90f, "hazard");
            });
            yield return new Scene("lamps", Zone.Inspection, -60f, 0f, "Light for every corner, so that nobody can say he did not see the sign.", s =>
            {
                s.P("Post_Lamp", -20.4f, -9.6f, 180f);
                s.P("Post_Lamp", -4f, -16.8f, 180f);
                s.P("Post_Lamp", 18f, 16.8f);
                s.C("Police_B", -19.6f, -14.6f, 24f, null);
            });

            // the staff yard behind the hall
            yield return new Scene("waiting_room", Zone.CustomsHall, -69.4f, 43f, "The waiting room. Ticket 0214 and the needles are still here, she only went to look whether something is moving.", s =>
            {
                // the ticket roll, unrolled over the floor by somebody with time
                for (int i = 0; i < 14; i++)
                    s.Box(-3f + i * 0.3f, 0.014f, Mathf.Sin(i * 0.8f) * 0.26f - 0.3f, 0.32f, 0.012f, 0.13f, i % 2 == 0 ? "paper" : "cream", Mathf.Cos(i * 0.8f) * -34f);
                s.Drum(1.36f, 0f, -0.5f, 0.11f, 0.13f, "paper", 9);
                // two suitcases as a table for cards
                s.Crate(2.9f, 0.4f, 0.8f, 0.3f, 0.5f, "leather", 6f);
                s.Box(2.9f, 0.31f, 0.4f, 0.72f, 0.26f, 0.46f, "petrol", 4f);
                s.Solid(2.9f, 0.4f, 0.8f, 0.5f, 0.6f, 6f);
                for (int i = 0; i < 5; i++)
                    s.Box(2.68f + i * 0.1f, 0.576f + i * 0.004f, 0.36f, 0.08f, 0.006f, 0.12f, i == 3 ? "coral" : "white", i * 12f - 24f);
                s.Shoes(-1.4f, 0.8f, 180f, "coral");
                s.Drum(-0.6f, 0f, 0.8f, 0.14f, 0.16f, "wood_l", 9);
                s.Ball(-0.6f, 0.12f, 0.8f, 0.1f, "blossom", "white");
            });
            yield return new Scene("unclaimed", Zone.CustomsHall, -46.4f, 57.8f, "Unclaimed. The belt brought it, nobody came. After a year somebody arranged it by colour, and one can tell he was happy for a while.", s =>
            {
                string[] rainbow = { "red", "coral", "tent_o", "hazard", "grass_l", "tent_g", "mint", "sky", "tent_b", "blue", "leather", "canvas_d" };
                for (int column = 0; column < 12; column++)
                {
                    int high = 7 - Mathf.Abs(column - 6) * 5 / 6;
                    for (int row = 0; row < high; row++)
                        for (int deep = 0; deep < 2; deep++)
                            if (deep == 1 || row < high - 2)
                                s.Case(-4.4f + column * 0.78f, row * 0.215f, deep * 0.52f + 0.2f, rainbow[column], (column * 7 + row * 5 + deep * 3) % 9 - 4f, 0.7f, 0.2f, 0.46f);
                }
                s.Solid(-0.1f, 0.45f, 9.6f, 1.2f, 1.4f);
                s.P("Bag_Cart", -3.2f, -2.4f, 14f);
                s.P("Bag_A", 1.4f, -1.2f, 20f);
                s.P("Bag_C", 2.4f, -1.5f, 200f);
                s.P("Bag_E", -0.6f, -1.3f, 70f);
                s.Stool(0.6f, -2.2f, "wood");
                s.Case(3.6f, 0f, -1.4f, "blossom", 24f);
            });
            yield return new Scene("volleyball", Zone.CustomsHall, -65.2f, 67.6f, "The staff yard. Customs against Border Guard, the net is a fishing net from evidence room four.", s =>
            {
                foreach (float z in new[] { -3.4f, 3.4f })
                {
                    s.Pole(0f, z, 2.4f, "white", 0.1f);
                    s.Solid(0f, z, 0.3f, 0.3f, 2.4f);
                }
                for (int i = 0; i < 4; i++)
                    s.Bar(0f, 1.5f + i * 0.27f, -3.4f, 0f, 1.5f + i * 0.27f, 3.4f, 0.03f, i == 3 ? "hazard" : "white");
                for (int i = 1; i < 14; i++)
                    s.Box(0f, 1.5f, -3.4f + i * 0.486f, 0.02f, 0.83f, 0.025f, "white");
                foreach (float z in new[] { -4f, 4f })
                    s.Chalk(0f, z, 12f, 0.1f);
                foreach (float x in new[] { -6f, 6f })
                    s.Chalk(x, 0f, 0.1f, 7.9f);
                s.Ball(2.6f, 0f, -1.2f, 0.13f, "white", "hazard");
                s.Bench(-1.6f, 5.2f, 2f);
                s.Bench(1.8f, 5.2f, 2f, 0f, "petrol_l");
                s.Box(1.4f, 0.44f, 5.2f, 0.36f, 0.1f, 0.3f, "petrol", 12f);
                s.Drum(3.4f, 0f, 5.1f, 0.16f, 0.36f, "tent_o");
            });
            yield return new Scene("back_door", Zone.CustomsHall, -36.6f, 68f, "The removal lorry came for the furniture of the old director. It is still waiting for an exit permit.", s =>
            {
                s.C("Truck", 0f, 0f, 2f, null);
                s.Chair(-2.4f, -3.4f, 40f, "leather");
                s.Table(-2.5f, -1.8f, 0.9f, 0.6f, "wood_d", 12f);
                s.Flowers(-2.5f, 0.74f, -1.8f, "blossom", "brass");
                s.Rug(-2.6f, -4.4f, 1.4f, 0.9f, "cloth_r", "brass", 20f);
            });
        }

        // The yard of things that were not allowed over: sorted into streets, with a number on everything.
        static IEnumerable<Scene> ImpoundYard()
        {
            yield return new Scene("music_street", Zone.Impound, -77f, -36f, "Music. Eleven pianos, and every one of them out of tune in its own way. When it rains one hears which strings are left.", s =>
            {
                s.P("Imp_PianoStack", 0f, 1.6f);
                s.P("Imp_Instruments", 0.4f, 6f);
                s.Stool(-1f, -1f, "black");
                s.Stool(0.8f, -1.2f, "leather");
                s.Board(3f, 0.4f, -8f, 0.7f, 0.5f, "white", "petrol");
                for (int i = 0; i < 9; i++)
                    s.Box(-0.8f + i * 0.31f, 0.012f, -2.2f + Mathf.Sin(i * 1.7f) * 0.4f, 0.2f, 0.01f, 0.28f, "paper", i * 31f);
            });
            yield return new Scene("wheel_street", Zone.Impound, -78.4f, -45.6f, "Bicycles. Four hundred and six, all locked together with one lock, and the key is in the river.", s =>
            {
                s.P("Imp_BikeHeap", 0f, 0f, 90f);
                s.Tyre(2.9f, 0f, 2f);
                s.Tyre(3f, 0.22f, 2.1f);
                s.Board(3f, -2.6f, 12f, 0.7f, 0.5f, "white", "petrol");
            });
            yield return new Scene("the_sea", Zone.Impound, -45.2f, -64.4f, "A sailing boat, two hundred kilometers from any sea. The owner declared it as a hat.", s =>
            {
                s.P("Imp_Sailboat", 0f, 0f, 8f);
                s.Box(-2.7f, 0f, 0.6f, 0.7f, 0.26f, 0.5f, "tent_o", 18f);
                s.Drum(-2.8f, 0f, -0.8f, 0.24f, 0.12f, "red", 10);
                s.Drum(-2.8f, 0.12f, -0.8f, 0.24f, 0.05f, "white", 10);
                s.DeckChair(-3f, -2.4f, 30f, "cloth_b");
            });
            yield return new Scene("cinema_street", Zone.Impound, -74.6f, -66.4f, "The screen of the travelling cinema. It was held back because of one film, about the sea.", s =>
            {
                s.P("Imp_Screen", 0f, 0f);
                s.Drum(-4.2f, 0f, -3.4f, 0.3f, 0.06f, "steel", 12);
                s.Drum(-4.2f, 0.06f, -3.4f, 0.3f, 0.06f, "steel_d", 12);
                s.Drum(-4.1f, 0.12f, -3.3f, 0.3f, 0.06f, "steel", 12);
            });
            yield return new Scene("the_guests", Zone.Impound, -53.6f, -42.4f, "Garden gnomes and the bear from the hunting lodge, seated so that they can see the carousel. The night guard did that. He says they asked.", s =>
            {
                s.P("Imp_Bear", -1.2f, 1.2f, 40f);
                s.P("Imp_GardenGnomes", 2.4f, 0.4f, 50f);
                s.Drum(-0.1f, 0f, 0.3f, 0.3f, 0.42f, "wood_l", 10);
                s.Cup(-0.2f, 0.42f, 0.3f, "blossom");
                s.Cup(0.02f, 0.42f, 0.4f, "white");
                s.Pot(-0.05f, 0.42f, 0.16f, "sky", 0.09f);
            });
            yield return new Scene("toy_street", Zone.Impound, -64.8f, -62.8f, "Toys. The tag says: subject to inspection by a qualified child.", s =>
            {
                s.P("Imp_ToyPile", 0f, 0f, 14f);
                s.Teddy(-2.4f, 0f, 0.8f, "canvas_d");
                s.Ball(2.3f, 0f, 1.6f, 0.16f, "poppy", "white");
                for (int i = 0; i < 5; i++)
                {
                    s.Box(-2.8f + i * 0.44f, 0f, 2.1f, 0.36f, 0.16f, 0.2f, new[] { "red", "sky", "hazard", "grass_l", "coral" }[i]);
                    s.Drum(-2.8f + i * 0.44f, 0.16f, 2.1f, 0.06f, 0.1f, "black", 6);
                }
            });
            yield return new Scene("the_founder", Zone.Impound, -41.4f, -42.2f, "The statue of the founder. Seized on the way out, one hand still raised for a taxi.", s =>
            {
                s.P("Imp_Statue", 0f, 0f, 60f);
                s.Flowers(-1.4f, 0f, -0.8f, "hazard", "steel");
                s.Drum(-1.5f, 0f, 0.6f, 0.14f, 0.26f, "canvas", 7);
            });
            yield return new Scene("held_cars", Zone.Impound, -59.6f, -68.8f, "Held cars, washed every Friday by a guard who could not stand to see them dusty. The keys are in them.", s =>
            {
                s.C("Oldtimer_B", -4.6f, 0.2f, 180f, Yellow);
                s.C("Micro_B", -1.4f, 0.2f, 182f, Green);
                s.C("Oldtimer_A", 2f, 0.3f, 178f, Blue);
                s.C("Hatch_A", 5.4f, 0.2f, 181f, Black);
                s.Drum(3.7f, 0f, 3f, 0.16f, 0.3f, "steel");
                s.Drum(3.7f, 0.25f, 3f, 0.14f, 0.03f, "sky");
                s.Box(4.1f, 0f, 3.2f, 0.24f, 0.09f, 0.15f, "hazard", 20f);
            });
            yield return new Scene("auction", Zone.Impound, -67.4f, -39.4f, "The auction. On the first day the guards bid against each other for a lamp, and it became so friendly that nobody finished it.", s =>
            {
                s.Table(0f, 1.6f, 1.6f, 0.7f, "wood_d", 0f, 0.9f, "cloth_r");
                s.Drum(-0.4f, 0.915f, 1.6f, 0.13f, 0.03f, "brass");
                s.Drum(-0.4f, 0.945f, 1.6f, 0.03f, 0.3f, "brass", 6);
                s.Drum(-0.4f, 1.2f, 1.6f, 0.19f, 0.2f, "blossom", 9);
                s.Box(0.35f, 0.915f, 1.5f, 0.1f, 0.09f, 0.18f, "wood", 24f);
                s.Bar(0.35f, 0.96f, 1.5f, 0.62f, 0.96f, 1.42f, 0.03f, "wood_l");
                string[] seats = { "leather", "canvas_d", "wood_l", "petrol_l", "coral", "black" };
                for (int i = 0; i < 6; i++)
                    s.Chair(-1.2f + i % 3 * 1.2f, -0.6f - i / 3 * 1.1f, 180f + i * 7 % 11 - 5f, seats[i]);
                s.Box(0f, 0.47f, -0.6f, 0.1f, 0.3f, 0.02f, "white", 10f);
            });

            // between yard and wall
            yield return new Scene("diggers", Zone.Impound, -34f, -67f, "A tunnel, four meters long and very well built. They stopped when somebody noticed that the truck had made a bigger one.", s =>
            {
                s.Box(0f, 0.01f, 0f, 1.6f, 0.02f, 1.3f, "black", 8f);
                foreach (float x in new[] { -0.85f, 0.85f })
                    s.Box(x, 0f, 0f, 0.16f, 0.14f, 1.6f, "wood_d", 8f);
                foreach (float z in new[] { -0.75f, 0.75f })
                    s.Box(0f, 0f, z, 1.7f, 0.12f, 0.16f, "wood_d", 8f);
                s.Bar(-0.3f, 0f, 0.4f, -0.3f, 1.2f, 0.95f, 0.06f, "wood_l");
                s.Bar(0.2f, 0f, 0.4f, 0.2f, 1.2f, 0.95f, 0.06f, "wood_l");
                for (int i = 0; i < 4; i++)
                    s.Box(-0.05f, 0.2f + i * 0.27f, 0.48f + i * 0.125f, 0.5f, 0.05f, 0.05f, "wood_l");
                s.Drum(-2f, 0f, 1.4f, 0.9f, 0.4f, "soil", 9);
                s.Drum(-2f, 0.4f, 1.4f, 0.5f, 0.3f, "soil_d", 7);
                s.Solid(-2f, 1.4f, 1.5f, 1.5f, 0.6f);
                s.Bar(-1.9f, 0.5f, 1.2f, -1.6f, 1.5f, 1f, 0.05f, "wood");
                s.Crate(1.8f, 0.8f, 0.5f, 0.3f, 0.4f, "tent_g", 14f, 0f, "canvas");
                s.Drum(1.7f, 0f, -0.6f, 0.13f, 0.16f, "hazard", 7);
                s.Shoes(1.3f, -1.2f, 200f, "rubber");
            });
            yield return new Scene("wall_of_names", Zone.Impound, -31.6f, -38.6f, "Somebody began to write down who made it. A flower for every name, the guards water them at night.", s =>
            {
                string[] blooms = { "poppy", "white", "hazard", "blossom" };
                for (int i = 0; i < 8; i++)
                    s.Flowers((i % 2) * 0.3f, 0f, -2.8f + i * 0.72f, blooms[i % 4], i % 3 == 0 ? "steel" : i % 3 == 1 ? "coral" : "petrol");
                for (int i = 0; i < 5; i++)
                {
                    s.Drum(-0.4f, 0f, -2.2f + i * 1.1f, 0.05f, 0.12f + i % 3 * 0.05f, "cream", 6);
                    s.Drum(-0.4f, 0.12f + i % 3 * 0.05f, -2.2f + i * 1.1f, 0.018f, 0.05f, "hazard", 5);
                }
            });
        }

        // The strip: for years nobody has set foot in it, so everything is either from before or from a very brave afternoon.
        static IEnumerable<Scene> Strip()
        {
            yield return new Scene("nothing_to_report", Zone.PoppyStrip, -2.2f, 9.8f, "The guard of post three wrote NOTHING TO REPORT three thousand times. On the last page he drew the flowers.", s =>
            {
                s.DeckChair(0f, 0f, 180f, "canvas");
                s.Umbrella(-1f, 0.5f, 2.2f, 1.2f, "olive", "canvas");
                s.Solid(-1f, 0.5f, 0.2f, 0.2f, 2f);
                s.Crate(0.9f, 0f, 0.5f, 0.42f, 0.4f, "olive");
                s.Book(0.85f, 0.42f, 0f, "green", 18f);
                s.Drum(1.02f, 0.42f, 0.12f, 0.05f, 0.2f, "steel", 6);
                s.Flowers(1.6f, 0f, -0.3f, "poppy", "olive");
            });
            yield return new Scene("picnic", Zone.PoppyStrip, 28f, -43.4f, "One blanket, exactly in the middle, two baskets from two sides. They met every Sunday at three. The mines were laid around it, the plan has a small hole there.", s =>
            {
                s.Rug(0f, 0f, 2.6f, 2f, "cloth_r", "white", 6f);
                s.Crate(-0.9f, 0.6f, 0.5f, 0.24f, 0.34f, "wood_l", 14f, 0.05f, "cloth_b");
                s.Crate(0.9f, -0.6f, 0.5f, 0.24f, 0.34f, "wood_d", -10f, 0.05f, "blossom");
                s.Plate(-0.3f, 0.05f, 0.1f, "coral");
                s.Plate(0.35f, 0.05f, -0.1f, "coral");
                s.Bottle(0f, 0.05f, 0.4f);
                s.Cup(-0.1f, 0.05f, -0.3f);
                s.Cup(0.14f, 0.05f, 0.2f);
                s.Shoes(-1.6f, -0.2f, 80f, "leather");
                s.Shoes(1.6f, 0.3f, 265f, "red");
            });
            yield return new Scene("the_wing", Zone.PoppyStrip, 36f, -22.6f, "A wing made of tent, broomsticks and hope. It flew for eleven seconds. Everybody on the wall clapped, then remembered themselves.", s =>
            {
                s.Box(-1.6f, 0.4f, 0f, 3.4f, 0.05f, 1.5f, "tent_o", 12f, 0f, 9f);
                s.Box(1.5f, 0.35f, 0.4f, 3f, 0.05f, 1.5f, "tent_b", 18f, 0f, -7f);
                s.Bar(-3.2f, 0.2f, -0.2f, 0f, 0.72f, 0.2f, 0.06f, "wood_l");
                s.Bar(3f, 0.2f, 0.1f, 0f, 0.72f, 0.2f, 0.06f, "wood_l");
                s.Bar(0f, 0.1f, 0.2f, 0.2f, 0.8f, 1.8f, 0.07f, "wood");
                s.Box(0.2f, 0.7f, 1.9f, 0.9f, 0.04f, 0.5f, "white", 10f);
                s.Tyre(0.1f, 0f, -0.9f);
                s.Solid(0f, 0.2f, 5.6f, 1.3f, 0.7f, 12f);
            });
            yield return new Scene("lost_balls", Zone.PoppyStrip, 12f, 63.6f, "Every ball that ever came over the wall. The dog of kennel four fetched them. He was the only one who always came back.", s =>
            {
                string[] colors = { "poppy", "white", "hazard", "sky", "coral", "grass_l", "blossom" };
                for (int i = 0; i < 26; i++)
                {
                    float a = i * 2.4f, r = 0.17f * Mathf.Sqrt(i) * 1.7f;
                    s.Ball(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r, 0.11f + i % 3 * 0.025f, colors[i % 7], colors[(i * 3 + 1) % 7]);
                }
                s.Drum(2.2f, 0f, 0.3f, 0.2f, 0.12f, "steel", 9);
                s.Box(2.2f, 0f, 1.4f, 1.1f, 0.12f, 0.8f, "cloth_b", 8f);
            });
            yield return new Scene("tower_foot", Zone.PoppyStrip, 31f, 43f, "Bicycles of the last shift. They went home on foot, one after the other, and each took a different direction.", s =>
            {
                s.P("Far_BikeStand", 0f, -2.4f, 90f);
                s.P("Post_Sandbags_B", -1.6f, -6.8f, 180f);
                s.Bench(3.4f, 0.4f, 1.8f, 90f);
            });
            yield return new Scene("letter_box", Zone.PoppyStrip, 11.4f, -7.6f, "The letter box of no man's land. Two postmen emptied it on Thursdays, one from each side, and never spoke a word.", s =>
            {
                s.Pole(0f, 0f, 1f, "iron", 0.1f);
                s.Box(0f, 1f, 0f, 0.5f, 0.6f, 0.36f, "hazard");
                s.Box(0f, 1.6f, 0f, 0.56f, 0.06f, 0.42f, "iron");
                s.Box(0f, 1.4f, -0.19f, 0.34f, 0.04f, 0.02f, "iron");
                s.Box(0f, 1.1f, -0.19f, 0.24f, 0.16f, 0.02f, "paper");
                s.Solid(0f, 0f, 0.5f, 0.4f, 1.6f);
                // it is full, the rest lies under a stone
                for (int i = 0; i < 5; i++)
                    s.Box(-0.5f + i % 3 * 0.12f, 0.012f + i * 0.014f, -0.5f + i % 2 * 0.1f, 0.24f, 0.012f, 0.16f, i % 2 == 0 ? "paper" : "sky", i * 34f);
                s.Drum(-0.4f, 0.084f, -0.45f, 0.07f, 0.06f, "concrete", 6);
            });
            yield return new Scene("old_teeth", Zone.PoppyStrip, 0f, 0f, "The older border, from the time when they were afraid of tanks. Now birds use it.", s =>
            {
                s.P("Strip_Teeth", 1f, 37.6f, 4f);
                s.P("Strip_Teeth", 6f, 38f, 356f);
                s.P("Strip_Hedgehog", -2.6f, 35.4f, 20f);
                s.P("Strip_Hedgehog", 10.4f, 36.4f, 50f);
                s.P("Strip_Hedgehog", 5f, -43.6f, 10f);
                s.P("Strip_Hedgehog", 0.4f, -42.4f, 65f);
                s.P("Strip_Hedgehog", 38.6f, -27.4f, 30f);
                s.P("Strip_Teeth", 33f, 38.6f, 90f);
                s.P("Strip_Hedgehog", 39f, 11f, 45f);
                s.P("Strip_Teeth", 1.6f, -12f, 90f);
                s.P("Strip_Crater", 33.6f, -26.6f, 30f);
                s.P("Strip_Crater", 14.4f, 15.4f, 100f);
                s.P("Strip_Crater", 1.6f, 57f, 200f);
                s.P("Strip_Crater", 27.4f, -58f, 60f);
                s.P("Strip_Scarecrow", 11.6f, -30f, 200f);
                s.P("Strip_Scarecrow", 31.6f, 13.4f, 170f);
                s.P("Strip_Scarecrow", 12f, -70f, 150f);
                s.P("Post_Signs_C", 30.4f, 9.6f, 180f);
            });
        }

        static IEnumerable<Scene> Banks()
        {
            yield return new Scene("anglers", Zone.River, 47.4f, 21f, "The anglers of both banks have the same fish in common, he is called Consul and has never been caught.", s =>
            {
                s.Stool(-0.6f, -1.2f, "wood");
                s.Stool(-0.5f, 1.4f, "petrol_l");
                foreach (float z in new[] { -0.9f, 1.7f })
                    s.Bar(0.2f, 0.3f, z, 2.9f, 1.8f, z + 0.3f, 0.035f, "wood_l");
                s.Drum(-0.6f, 0f, 0.2f, 0.17f, 0.3f, "steel");
                s.Drum(-0.6f, 0.24f, 0.2f, 0.15f, 0.02f, "sky");
                s.Crate(-1.2f, 0.4f, 0.46f, 0.24f, 0.3f, "tent_g", 10f);
            });
            yield return new Scene("river_gauge", Zone.River, 47.4f, 9f, "Somebody measured the river every morning, like a child at a door frame. In spring it was proud.", s =>
            {
                s.Box(0f, 0f, 0f, 0.24f, 2.4f, 0.08f, "white");
                for (int i = 0; i < 11; i++)
                    s.Box(i % 5 == 0 ? 0f : -0.06f, 0.2f + i * 0.2f, -0.046f, i % 5 == 0 ? 0.24f : 0.12f, 0.03f, 0.012f, i == 8 ? "coral" : "petrol");
                s.Solid(0f, 0f, 0.3f, 0.2f, 2.4f);
                s.Stool(-0.9f, -0.4f, "sky");
                s.Book(-0.9f, 0.47f, -0.4f, "green", 24f);
            });
            yield return new Scene("dry_nets", Zone.River, 47.2f, 42.4f, "The net dries on this bank, the fish on the other one. That was the first treaty between the two.", s =>
            {
                foreach (float z in new[] { -2f, 0f, 2f })
                {
                    s.Pole(0f, z, 1.9f, "wood");
                    s.Solid(0f, z, 0.2f, 0.2f, 1.9f);
                }
                foreach (float y in new[] { 0.5f, 0.85f, 1.2f, 1.55f, 1.85f })
                    s.Bar(0f, y, -2f, 0f, y, 2f, 0.02f, "petrol_l");
                for (int i = 0; i < 13; i++)
                    s.Bar(0f, 0.5f, -1.95f + i * 0.325f, 0f, 1.85f, -1.95f + i * 0.325f, 0.02f, "petrol_l");
                // floats
                for (int i = 0; i < 6; i++)
                    s.Drum(0f, 1.83f, -1.7f + i * 0.68f, 0.07f, 0.1f, i % 2 == 0 ? "tent_o" : "white", 6);
                s.Crate(-0.9f, 1f, 0.5f, 0.3f, 0.36f, "tent_b", 14f);
            });
            yield return new Scene("raft_house", Zone.River, 48f, -46f, "The ferryman takes nobody across. He only holds the rope, he says, and looks the other way so well that he sees the sunrise.", s =>
            {
                s.Bench(-0.4f, 0.6f, 1.6f, 90f);
                s.Drum(0.4f, 0f, 1.9f, 0.12f, 0.3f, "brass", 7);
                s.Pole(0.6f, -1.6f, 1.9f);
                s.Box(0.6f, 1.4f, -1.68f, 0.8f, 0.4f, 0.04f, "white", 0f, 0f, 3f);
            });
            yield return new Scene("east_quay", Zone.River, 68.4f, 0f, "The first bench on the other side. It faces the river, so that one can see where one came from.", s =>
            {
                s.P("Far_Bench", 0.6f, 14f, 90f);
                s.P("Far_Bench", 0.6f, -14f, 90f);
                s.P("Far_Planter", 0.8f, 11.4f, 90f);
                s.P("Far_Planter", 0.8f, -11.4f, 90f);
                s.P("Far_Bench", 0.6f, 50f, 90f);
                s.P("Far_Planter", 0.8f, 47.4f, 90f);
            });
        }

        // The other side. Everything has its place and stands on it, to the centimeter. It has been laid for them since the first evening.
        static IEnumerable<Scene> Village()
        {
            yield return new Scene("welcome", Zone.FarSide, 78.4f, 0f, "The band has practised, the ribbon is ironed. Every morning somebody takes the sign down, dusts it and hangs it up again.", s =>
            {
                s.P("Far_WelcomeArch", 0f, 0f, 90f);
                s.P("Far_Signpost", -4.6f, 5.6f);
                s.P("Far_Planter", -1.4f, -4.6f, 90f);
                s.P("Far_Planter", 1.4f, -4.6f, 90f);
                s.Table(-4.2f, -5.8f, 1.8f, 0.8f, "wood_l", 0f, 0.74f, "white");
                for (int i = 0; i < 12; i++)
                    s.Cup(-4.95f + i % 6 * 0.3f, 0.755f, -5.98f + i / 6 * 0.34f, "white");
            });
            yield return new Scene("avenue", Zone.FarSide, 100f, 0f, "Cherry trees, planted in the year of the wall. The village meant to have fruit ready.", s =>
            {
                foreach (float x in new[] { -17f, -1f })
                    s.P(x < -9f ? "Far_Cherry_B" : "Far_Cherry_A", x, -7f, x * 41f);
                s.P("Far_Lampions_6", -13f, -4.9f);
                s.P("Far_Lampions_6", -6.4f, -4.9f);
                s.P("Far_Cherry_B", 8f, 4.4f, 50f);
                s.P("Far_Cherry_B", 19.4f, -15f, 20f);
                s.P("Far_Cherry_A", -25f, -9f, 130f);
                s.P("Far_Signpost", 6.4f, -9f);
                s.P("Far_Bench", 18f, -14.2f, 0f);
            });
            yield return new Scene("long_table", Zone.FarSide, 79f, -23f, "The table for four hundred. They began with eight chairs, then somebody looked over with field glasses and counted.", s =>
            {
                for (int row = 0; row < 3; row++)
                {
                    float z = -5f + row * 5f;
                    s.Table(0f, z, 8f, 0.9f, "wood_l", 0f, 0.74f, "white");
                    s.Bench(-2f, z + 0.95f, 3.6f, 0f, "wood_l");
                    s.Bench(2f, z + 0.95f, 3.6f, 0f, "wood_l");
                    s.Bench(-2f, z - 0.95f, 3.6f, 0f, "wood_l");
                    s.Bench(2f, z - 0.95f, 3.6f, 0f, "wood_l");
                    for (int i = 0; i < 9; i++)
                        foreach (float side in new[] { -0.24f, 0.24f })
                        {
                            s.Plate(-3.6f + i * 0.9f, 0.755f, z + side);
                            s.Cup(-3.36f + i * 0.9f, 0.755f, z + side, "sky");
                        }
                    for (int i = 0; i < 3; i++)
                        s.Flowers(-2.25f + i * 2.25f, 0.755f, z, row == 1 ? "blossom" : "poppy", "white");
                }
                s.P("Far_Lampions_6", 0f, -2.5f);
                s.P("Far_Lampions_6", 0f, 2.5f);
            });
            yield return new Scene("square", Zone.FarSide, 103f, -44.4f, "The square. On every table stands a card with a name from the other side. The names are right.", s =>
            {
                s.P("Far_Fountain", -8f, 0f);
                foreach (float x in new[] { 6.8f, 13.4f })
                    foreach (float z in new[] { -4f, 4f })
                        s.P("Far_Table", x, z);
                s.P("Far_Table", -14.6f, -4.6f);
                s.P("Far_Table", -8f, -5f);
                s.P("Far_Lampions_6", 7f, 0f);
                s.P("Far_Lampions_6", 13.5f, 0f);
                s.P("Far_Planter", -3f, 6.6f);
                s.P("Far_Planter", 3f, 6.6f);
                s.P("Far_Planter", -3f, -7f);
                s.P("Far_Planter", 3f, -7f);
                s.P("Far_Bench", -8f, 4.4f, 0f);
                s.P("Far_Signpost", -4.2f, 3.4f);
            });
            yield return new Scene("guest_garden", Zone.FarSide, 88f, 4.8f, "Fresh sheets every Monday. The slippers stand in pairs beside the door, in sizes that were estimated from a distance.", s =>
            {
                s.P("Far_Planter", -4.4f, 1.2f);
                s.P("Far_Planter", 0.6f, 1.2f);
                s.P("Far_Bench", 4f, 1.2f, 0f);
                for (int i = 0; i < 6; i++)
                    s.Shoes(-3.4f + i * 0.28f, 0.9f, 0f, new[] { "cloth_b", "cloth_r", "mint", "canvas", "blossom", "petrol_l" }[i]);
                s.P("Far_BikeStand", 8.8f, 6f, 90f);
            });
            yield return new Scene("croquet", Zone.FarSide, 82f, 22f, "Croquet, set up for beginners.", s =>
            {
                for (int i = 0; i < 6; i++)
                {
                    float x = i % 3 * 2.2f, z = i / 3 * 1.8f - 0.6f;
                    foreach (float a in new[] { -0.16f, 0.16f })
                        s.Box(x + a, 0f, z, 0.03f, 0.3f, 0.03f, "white");
                    s.Box(x, 0.28f, z, 0.35f, 0.03f, 0.03f, "white");
                }
                string[] balls = { "poppy", "sky", "hazard", "black" };
                for (int i = 0; i < 4; i++)
                {
                    s.Ball(-1.6f, 0f, -0.8f + i * 0.4f, 0.07f, balls[i], "white");
                    s.Bar(-2.1f, 0.05f, -0.8f + i * 0.4f, -3f, 0.05f, -0.8f + i * 0.4f, 0.04f, "wood_l");
                    s.Box(-2.05f, 0f, -0.8f + i * 0.4f, 0.12f, 0.12f, 0.26f, balls[i]);
                }
            });
            yield return new Scene("shop_windows", Zone.FarSide, 103.2f, -22f, "Lanterns, bicycles, two planters. The village bicycle is not locked. Nobody here knows what the ring is for.", s =>
            {
                s.P("Far_Planter", -3f, -7f, 90f);
                s.P("Far_Planter", -3f, -11f, 90f);
                s.P("Far_BikeStand", -3f, 5.4f, 90f);
                s.P("Far_Bench", 4f, -7f, 270f);
                s.P("Far_Cherry_A", 14f, 3f, 20f);
            });
            yield return new Scene("chapel_yard", Zone.FarSide, 113f, -72f, "One bell for every child that came over. It has been polished so often that one can see the wall in it.", s =>
            {
                s.P("Far_Bench", -4.2f, 2.4f, 180f);
                s.P("Far_Bench", 2.2f, 2.4f, 180f);
                s.P("Far_Planter", -2.4f, 2.7f);
                s.P("Far_Cherry_B", 9.4f, 13f, 80f);
                for (int i = 0; i < 7; i++)
                    s.Flowers(-7.8f, 0f, 6f + i * 1.1f, i % 2 == 0 ? "blossom" : "white", "white");
            });
            yield return new Scene("orchard", Zone.FarSide, 82f, -70f, "The orchard, one ladder, forty baskets in a row. In one lies a list: who likes jam.", s =>
            {
                s.P("Far_Cherry_A", -6.4f, 4f, 15f);
                s.P("Far_Cherry_B", -2.4f, -6f, 40f);
                for (int i = 0; i < 10; i++)
                {
                    s.Drum(-8.4f + i * 0.62f, 0f, -7.6f, 0.2f, 0.24f, "wood_l", 8);
                    s.Drum(-8.4f + i * 0.62f, 0.2f, -7.6f, 0.17f, 0.08f, i < 6 ? "poppy" : "wood_d", 7);
                }
                s.P("Place_BoatHouse", -9.4f, 11.4f);
            });
            yield return new Scene("north_lawn", Zone.FarSide, 74f, 60f, "The last cherry tree before the river stands so that both banks have something of it. In May the petals choose a side.", s =>
            {
                s.P("Far_Cherry_A", 53.4f, -19.4f, 210f);
                s.P("Far_Cherry_B", 1f, -45f, 75f);
                s.P("Far_Hedge_4", 4.4f, 16.6f);
            });
        }

        // ----- more of them: the west lawn, the staff yard, cover on the asphalt, the village that prepared too much -----

        static IEnumerable<Scene> WestLawn()
        {
            yield return new Scene("potatoes", Zone.LongQueue, -110.6f, -56.8f, "In the third week somebody buried his potatoes so that they would not be stolen. In the sixth week he had a field.", s =>
            {
                for (int row = 0; row < 5; row++)
                {
                    float z = -2.8f + row * 1.35f;
                    s.Box(0f, 0f, z, 7.4f, 0.12f, 0.62f, "soil_d", row % 2 * 1.5f - 0.7f);
                    for (int i = 0; i < 9; i++)
                        // the last ones in the last row are dug out already
                        if (row < 4 || i < 5)
                            s.Drum(-3.2f + i * 0.8f, 0.11f, z + (i * 5 + row) % 3 * 0.06f - 0.06f, 0.19f, 0.2f + (i * 3 + row) % 4 * 0.04f, (i + row) % 4 == 0 ? "grass" : "grass_d", 5);
                }
                s.Drum(1.6f, 0.05f, 2.7f, 0.22f, 0.26f, "wood_l");
                s.Drum(1.6f, 0.28f, 2.7f, 0.19f, 0.07f, "canvas_d", 6);
                s.Bar(2.6f, 0f, 2.5f, 2.9f, 1.25f, 2.6f, 0.045f, "wood_l");
                s.Box(2.58f, 0f, 2.49f, 0.2f, 0.24f, 0.03f, "steel");
                s.Board(-4.3f, 2.2f, 10f, 0.9f, 0.5f, "white", "petrol", "coral");
            });
            yield return new Scene("laundrette", Zone.LongQueue, -88f, -43f, "The laundrette. One tub for whites, one for coloureds, one for uniforms of guards who asked very politely.", s =>
            {
                s.P("Camp_Washing", 0f, 2.2f, 82f);
                string[] water = { "white", "coral", "olive" };
                for (int i = 0; i < 3; i++)
                {
                    s.Drum(-1.5f + i * 1.3f, 0f, -2.4f, 0.46f, 0.52f, "steel", 10);
                    s.Drum(-1.5f + i * 1.3f, 0.5f, -2.4f, 0.4f, 0.03f, "sky", 10);
                    s.Box(-1.4f + i * 1.3f, 0.52f, -2.3f, 0.34f, 0.07f, 0.26f, water[i], i * 40f);
                    s.Solid(-1.5f + i * 1.3f, -2.4f, 0.8f, 0.8f, 0.55f);
                }
                s.Table(0f, -4.2f, 1.9f, 0.7f, "wood", 4f);
                for (int i = 0; i < 4; i++)
                    s.Box(-0.68f + i * 0.45f, 0.75f, -4.2f, 0.34f, 0.1f + i % 3 * 0.07f, 0.44f, new[] { "white", "sky", "blossom", "olive" }[i], 4f);
                s.Stool(1.7f, -4.1f, "mint");
            });
            yield return new Scene("prams", Zone.LongQueue, -101.6f, -51f, "Eleven weeks are long enough to outgrow a pram. They stand here in a row, in case somebody small moves in.", s =>
            {
                string[] hood = { "petrol", "cloth_r", "cream", "olive", "sky", "coral" };
                for (int i = 0; i < 6; i++)
                {
                    float x = -3.1f + i * 1.2f, z = Mathf.Sin(i * 1.4f) * 0.16f;
                    s.Box(x, 0.42f, z, 0.46f, 0.3f, 0.82f, hood[i]);
                    s.Box(x, 0.7f, z + 0.24f, 0.48f, 0.3f, 0.34f, hood[i], 0f, 14f);
                    s.Box(x, 0.72f, z - 0.14f, 0.36f, 0.04f, 0.4f, "white");
                    s.Bar(x, 0.62f, z + 0.4f, x, 0.98f, z + 0.72f, 0.05f, "steel");
                    foreach (float a in new[] { -0.25f, 0.25f })
                        foreach (float b in new[] { -0.28f, 0.28f })
                            s.Box(x + a, 0f, z + b, 0.04f, 0.32f, 0.32f, "rubber", 0f, 45f);
                    s.Solid(x, z, 0.5f, 0.8f, 0.9f);
                }
                // a hen has moved in
                s.Drum(-0.7f, 0.76f, -0.2f, 0.13f, 0.18f, "white", 6);
                s.Drum(-0.7f, 0.92f, -0.3f, 0.06f, 0.12f, "white", 5);
                s.Box(-0.7f, 1.03f, -0.3f, 0.03f, 0.05f, 0.08f, "poppy");
            });
            yield return new Scene("home_stage", Zone.LongQueue, -121.8f, -58.4f, "The Lane Three Theatre, tonight: The Visa, a comedy in one act. The act has been running for nine weeks.", s =>
            {
                // the boards, on pallets, with a curtain of bed sheets
                for (int i = 0; i < 7; i++)
                    s.Box(-1.8f + i * 0.6f, 0f, 1.2f, 0.56f, 0.34f, 2.4f, i % 3 == 1 ? "wood_l" : "wood");
                s.Solid(0f, 1.2f, 4.2f, 2.4f, 0.36f);
                foreach (float x in new[] { -2f, 2f })
                    s.Box(x, 0.34f, 2.3f, 0.09f, 2.1f, 0.09f, "wood_d");
                s.Bar(-2f, 2.4f, 2.3f, 2f, 2.4f, 2.3f, 0.05f, "wood_d");
                for (int i = 0; i < 9; i++)
                    if (i < 3 || i > 5)
                        s.Box(-1.76f + i * 0.44f, 0.4f, 2.3f + i % 2 * 0.08f, 0.44f, 1.98f, 0.05f, i % 2 == 0 ? "cloth_r" : "poppy");
                for (int i = 0; i < 5; i++)
                    s.Drum(-1.6f + i * 0.8f, 0.34f, 0.14f, 0.08f, 0.13f, "hazard", 6);
                s.Chair(0.5f, 1.3f, 20f, "white");
                s.Table(-0.7f, 1.4f, 0.7f, 0.5f, "wood_l", 0f, 0.9f);
                for (int row = 0; row < 3; row++)
                    s.Bench(row * 0.3f - 0.3f, -1.5f - row * 1.2f, 3f, row * 2f - 2f, row == 1 ? "coral" : "wood");
            });
            yield return new Scene("look_out", Zone.LongQueue, -125.4f, -31f, "From the ladder one sees over the cars to the wall. Ten minutes each, and whoever comes down has to tell the others.", s =>
            {
                foreach (float x in new[] { -0.36f, 0.36f })
                {
                    s.Bar(x, 0f, -0.8f, x * 0.8f, 2.3f, 0f, 0.07f, "wood_l");
                    s.Bar(x, 0f, 0.8f, x * 0.8f, 2.3f, 0f, 0.07f, "wood_l");
                }
                for (int i = 1; i < 7; i++)
                    s.Box(0f, i * 0.32f, -0.8f + i * 0.111f, 0.66f, 0.05f, 0.08f, "wood");
                s.Box(0f, 2.28f, 0f, 0.7f, 0.06f, 0.5f, "coral");
                s.Solid(0f, 0f, 0.8f, 1.6f, 2.2f);
                s.Bench(2.2f, -0.6f, 1.8f, 80f);
                s.Stool(1f, -2f, "mint");
                s.Tally(-1.6f, -2.2f, 15);
            });
            yield return new Scene("sundial", Zone.LongQueue, -125.2f, -44f, "They sold their watches in the fourth week. The sun is free, it only stops when it rains, and then nobody has an appointment.", s =>
            {
                s.Bar(0f, 0f, 0f, 0f, 1.7f, 0.5f, 0.09f, "hazard");
                for (int i = 0; i < 9; i++)
                {
                    float a = (i - 4f) * 0.34f;
                    float x = Mathf.Sin(a) * 2f, z = Mathf.Cos(a) * 2f;
                    s.Drum(x, 0f, z, 0.17f, 0.1f + i % 3 * 0.03f, i == 4 ? "white" : "concrete", 6);
                    s.Box(x * 1.18f, 0.012f, z * 1.18f, 0.06f, 0.012f, 0.26f, "line", a * Mathf.Rad2Deg);
                }
                s.DeckChair(1.3f, -1.4f, 40f, "tent_b");
            });
            yield return new Scene("hen_house", Zone.LongQueue, -88.4f, -61.6f, "The hen house has four doors, all of them from a car. The hens use the one of the driver.", s =>
            {
                s.Box(0f, 0.3f, 0f, 1.7f, 0.95f, 1.1f, "wood_l", 8f);
                s.Box(-0.42f, 0.4f, -0.58f, 0.7f, 0.74f, 0.05f, "blue", 8f);
                s.Box(0.4f, 0.4f, -0.7f, 0.7f, 0.74f, 0.05f, "red", 30f);
                s.Box(-0.42f, 0.8f, -0.61f, 0.5f, 0.26f, 0.02f, "glass", 8f);
                s.Box(0f, 1.25f, -0.32f, 1.9f, 0.06f, 0.8f, "rust", 8f, -24f);
                s.Box(0f, 1.25f, 0.34f, 1.9f, 0.06f, 0.8f, "rust", 8f, 24f);
                foreach (float x in new[] { -0.7f, 0.7f })
                    s.Box(x, 0f, 0f, 0.1f, 0.3f, 0.9f, "wood_d", 8f);
                s.Solid(0f, 0f, 1.8f, 1.2f, 1.4f, 8f);
                for (int i = 0; i < 6; i++)
                {
                    float x = -2.1f + i * 0.86f, z = -1.7f + Mathf.Sin(i * 2.1f) * 0.6f;
                    string feathers = i % 3 == 0 ? "leather" : "white";
                    s.Drum(x, 0.1f, z, 0.13f, 0.19f, feathers, 6);
                    s.Drum(x + 0.12f, 0.24f, z, 0.06f, 0.15f, feathers, 5);
                    s.Box(x + 0.12f, 0.38f, z, 0.08f, 0.05f, 0.03f, "poppy");
                    s.Box(x, 0f, z, 0.03f, 0.1f, 0.1f, "hazard");
                }
            });
        }

        static IEnumerable<Scene> StaffYard()
        {
            yield return new Scene("table_tennis", Zone.CustomsHall, -57f, 60.6f, "Table tennis over a net of red tape. The ball was declared, stamped and sealed after every set.", s =>
            {
                s.Table(0f, 0f, 2.7f, 1.5f, "petrol", 0f, 0.76f);
                s.Box(0f, 0.765f, 0f, 0.04f, 0.006f, 1.5f, "white");
                s.Box(0f, 0.77f, 0f, 0.02f, 0.15f, 1.6f, "poppy");
                s.Box(-0.9f, 0.77f, 0.3f, 0.17f, 0.025f, 0.24f, "red", 30f);
                s.Box(1f, 0.77f, -0.4f, 0.17f, 0.025f, 0.24f, "green", 70f);
                s.Drum(-0.5f, 0.77f, -0.2f, 0.03f, 0.05f, "white", 6);
                s.Bench(0f, 1.9f, 2.2f);
            });
            yield return new Scene("uniforms", Zone.CustomsHall, -75.4f, 61.2f, "Thirty uniforms on a rail, all pressed. They were handed in on one evening, with a receipt for each.", s =>
            {
                foreach (float z in new[] { -2.2f, 0f, 2.2f })
                {
                    s.Pole(0f, z, 1.8f, "steel", 0.06f);
                    s.Solid(0f, z, 0.2f, 0.2f, 1.8f);
                }
                s.Bar(0f, 1.78f, -2.2f, 0f, 1.78f, 2.2f, 0.05f, "steel");
                for (int i = 0; i < 15; i++)
                    if (i != 7)
                    {
                        float z = -2f + i * 0.28f;
                        s.Box(0f, 0.95f, z, 0.5f, 0.78f, 0.09f, i % 5 == 3 ? "petrol" : "olive");
                        s.Box(0f, 1.52f, z - 0.05f, 0.3f, 0.1f, 0.012f, "brass");
                    }
                // the boots below it, in pairs, polished
                for (int i = 0; i < 8; i++)
                    s.Shoes(0.05f, -1.9f + i * 0.54f, 90f, "black");
            });
            yield return new Scene("yard_stacks", Zone.CustomsHall, -56.4f, 76.6f, "Forms, printed for the next twenty years. The guards built a wall of them against the wind, their best one.", s =>
            {
                void Stack(float x, float z, float yaw, int high)
                {
                    s.Box(x, 0f, z, 1.3f, 0.14f, 1f, "wood", yaw);
                    for (int i = 0; i < high; i++)
                        s.Box(x, 0.14f + i * 0.3f, z, 1.2f, 0.28f, 0.92f, i % 2 == 0 ? "paper" : "cream", yaw + i % 3 * 2f - 2f);
                    s.Box(x, 0.13f, z, 0.1f, high * 0.3f + 0.02f, 0.97f, "petrol_l", yaw);
                    s.Solid(x, z, 1.3f, 1f, 0.14f + high * 0.3f, yaw);
                }
                Stack(-2.2f, 0f, 4f, 4);
                Stack(-0.8f, 0.1f, -3f, 5);
                Stack(0.6f, -0.1f, 2f, 3);
                Stack(2.2f, 0f, 86f, 4);
                s.Drum(0.6f, 1.06f, 0f, 0.06f, 0.22f, "green", 6);
                s.Chair(0.4f, -1.3f, 10f, "petrol_l");
            });
        }

        // Things of the customs that one can stand behind, a different one at each corner of the open asphalt.
        static IEnumerable<Scene> Asphalt()
        {
            yield return new Scene("counters_out", Zone.Inspection, -69f, -19.4f, "On hot days the officers carried their counters out. NEXT PLEASE hangs on all three, and arrows point from each to the next.", s =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = -3.4f + i * 3.4f, z = i % 2 * 1.8f - 0.9f, yaw = i * 8f - 8f;
                    s.Box(x, 0f, z, 2f, 1.05f, 0.66f, "petrol", yaw);
                    s.Box(x, 1.05f, z, 2.12f, 0.06f, 0.8f, "wood_l", yaw);
                    s.Box(x, 0.5f, z - 0.34f, 1.96f, 0.1f, 0.03f, "hazard", yaw);
                    s.Solid(x, z, 2.1f, 0.8f, 1.1f, yaw);
                    s.Box(x + 0.6f, 1.11f, z, 0.24f, 0.12f, 0.2f, "steel_d", yaw);
                    s.Box(x - 0.4f, 1.11f, z + 0.05f, 0.24f, 0.012f, 0.32f, "paper", yaw + 14f);
                    if (i < 2)
                        s.Box(x + 1.7f, 0.004f, -1.9f, 1.3f, 0.012f, 0.1f, "line", i == 0 ? -20f : 20f);
                }
            });
            yield return new Scene("barrier_garden", Zone.Inspection, -39.4f, -17.4f, "Concrete against lorries. The cleaning lady filled the holes with earth, and since then it is a garden with a very strong fence.", s =>
            {
                void Barrier(float x, float z, float yaw, string bloom)
                {
                    s.Box(x, 0f, z, 2.4f, 0.3f, 0.66f, "concrete", yaw);
                    s.Box(x, 0.3f, z, 2.4f, 0.62f, 0.34f, "concrete", yaw);
                    s.Box(x, 0.9f, z, 2.2f, 0.05f, 0.24f, "soil_d", yaw);
                    s.Box(x, 0.4f, z - 0.01f, 0.5f, 0.3f, 0.37f, "hazard", yaw);
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 q = CheckpointLayout.Turn(new Vector2(-0.9f + i * 0.36f, 0f), yaw);
                        s.Drum(x + q.x, 0.94f, z + q.y, 0.1f, 0.1f, "grass_d", 5);
                        s.Box(x + q.x, 1.03f, z + q.y, 0.1f, 0.08f, 0.1f, i % 3 == 0 ? "white" : bloom, i * 25f);
                    }
                    s.Solid(x, z, 2.4f, 0.66f, 1f, yaw);
                }
                Barrier(-0.4f, -4.9f, 6f, "poppy");
                Barrier(1f, 0.4f, -8f, "blossom");
                Barrier(3.4f, 2.8f, 82f, "hazard");
                s.Drum(-0.4f, 0f, -1.4f, 0.14f, 0.22f, "mint");
                s.Bar(-0.28f, 0.14f, -1.4f, 0.02f, 0.3f, -1.4f, 0.04f, "mint");
            });
            yield return new Scene("tyre_fort", Zone.Inspection, -69.2f, 20f, "Spare tyres are not allowed over the border, nobody remembers why. The children of the queue were allowed to build with them.", s =>
            {
                void Pile(float x, float z, int high)
                {
                    for (int i = 0; i < high; i++)
                        s.Tyre(x + i % 2 * 0.05f, i * 0.21f, z);
                    s.Solid(x, z, 0.62f, 0.62f, high * 0.21f);
                }
                int[] high = { 5, 5, 4, 5, 3 };
                for (int i = 0; i < 5; i++)
                    Pile(-1.5f + i * 0.72f, Mathf.Sin(i * 0.9f) * 0.3f, high[i]);
                Pile(2.3f, -0.9f, 4);
                Pile(2.4f, -1.6f, 2);
                s.Pole(-1.5f, 0.62f, 2f);
                s.Box(-1.18f, 1.7f, 0.62f, 0.6f, 0.36f, 0.02f, "poppy");
            });
            yield return new Scene("exhibits", Zone.Inspection, -46.4f, 19f, "Seized, item by item: one door, one bath, one door that belongs to the bath. Everything has a number, nothing has an owner.", s =>
            {
                s.Box(-1.8f, 0f, 0f, 1.8f, 0.62f, 0.84f, "white", 10f);
                s.Box(-1.8f, 0.6f, 0f, 1.56f, 0.03f, 0.6f, "steel", 10f);
                s.Solid(-1.8f, 0f, 1.8f, 0.84f, 0.7f, 10f);
                s.Box(0.8f, 0f, 0.4f, 1.5f, 1.3f, 0.6f, "wood", -6f);
                s.Box(0.45f, 0.1f, 0.08f, 0.62f, 1.1f, 0.03f, "wood_l", -6f);
                s.Box(1.18f, 0.1f, 0.16f, 0.62f, 1.1f, 0.03f, "wood_l", -6f);
                s.Solid(0.8f, 0.4f, 1.5f, 0.6f, 1.3f, -6f);
                s.Box(3f, 0f, -0.7f, 0.9f, 1.05f, 0.9f, "cream", 24f);
                s.Box(3f, 1.05f, -0.7f, 0.94f, 0.05f, 0.94f, "steel_d", 24f);
                s.Solid(3f, -0.7f, 0.9f, 0.9f, 1.1f, 24f);
                for (int i = 0; i < 3; i++)
                    s.Box(new[] { -1.8f, 0.8f, 3f }[i], 0.004f, -1.5f, 0.5f, 0.012f, 0.3f, "hazard", i * 7f - 5f);
            });
        }

        static IEnumerable<Scene> VillageGardens()
        {
            yield return new Scene("river_row", Zone.FarSide, 74.4f, 0f, "The second row of cherries. The first one was for the view, this one is for whoever does not like to be seen crying.", s =>
            {
                float[] at = { 27f, -14.6f, -46.6f };
                for (int i = 0; i < at.Length; i++)
                    s.P(i % 2 == 0 ? "Far_Cherry_A" : "Far_Cherry_B", i % 2 * 0.7f, at[i], i * 67f);
                s.P("Far_Cherry_B", 5.8f, -36.6f, 140f);
                s.P("Far_Cherry_A", 5.6f, -43.4f, 250f);
                s.P("Far_Bench", -1.6f, 26.8f, 90f);
            });
            yield return new Scene("name_gardens", Zone.FarSide, 117f, 12f, "Six gardens, dug, sown and watered. On each sign stands a family of the queue, and what they said they miss.", s =>
            {
                string[][] rows = { new[] { "coral", "coral", "white" }, new[] { "grass_l", "poppy" }, new[] { "hazard", "tent_o", "hazard" }, new[] { "blossom", "white" }, new[] { "grass_l", "grass_l", "coral" }, new[] { "poppy", "hazard" } };
                for (int i = 0; i < 6; i++)
                {
                    float x = -4.2f + i % 3 * 4.2f, z = i / 3 * 4f - 2f;
                    s.Bed4(x, z, 3f, 1.7f, 0f, rows[i]);
                    s.Box(x - 1.2f, 0f, z - 1.15f, 0.05f, 0.66f, 0.05f, "wood_d");
                    s.Box(x - 1.2f, 0.5f, z - 1.18f, 0.6f, 0.26f, 0.03f, "white", i * 3f - 7f);
                    s.Box(x - 1.2f, 0.58f, z - 1.2f, 0.4f, 0.05f, 0.02f, i % 2 == 0 ? "petrol" : "coral", i * 3f - 7f);
                }
                s.Drum(2.1f, 0f, 0.1f, 0.16f, 0.26f, "sky");
                s.Bar(2.24f, 0.14f, 0.1f, 2.6f, 0.36f, 0.1f, 0.04f, "sky");
            });
            yield return new Scene("flower_lines", Zone.FarSide, 105f, 16f, "The beds follow the walk like people at a parade. Somebody waters them every evening and tells them who is coming.", s =>
            {
                string[] east = { "poppy", "white", "blossom", "hazard" }, west = { "blossom", "sky", "white", "coral" };
                void Row(float x, float z, float length, float yaw, string a, string b)
                {
                    s.Box(x, 0f, z, 0.9f, 0.1f, length, "soil_d", yaw);
                    int n = Mathf.FloorToInt(length / 0.42f);
                    for (int i = 0; i < n; i++)
                        foreach (int side in new[] { -1, 1 })
                        {
                            Vector2 q = CheckpointLayout.Turn(new Vector2(side * 0.22f, (i + 0.5f) / n * length - length * 0.5f), yaw);
                            s.Drum(x + q.x, 0.1f, z + q.y, 0.15f, 0.14f, "grass_d", 5);
                            s.Box(x + q.x, 0.23f + (i + side) % 2 * 0.04f, z + q.y, 0.16f, 0.09f, 0.16f, i / 3 % 2 == 0 ? a : b, i * 37f);
                        }
                }
                Row(-0.8f, -5.6f, 5f, 0f, east[0], east[1]);
                Row(-1.4f, 6.4f, 5f, 0f, east[3], east[0]);
                Row(-8f, 0.4f, 5f, 0f, west[0], west[2]);
                Row(-8.4f, 6.4f, 5f, 0f, west[3], west[1]);
                Row(-25.1f, -22.5f, 4.5f, 90f, west[0], west[2]);
            });
            yield return new Scene("first_concert", Zone.ZeroPlaza, 112.4f, 70f, "Rows of chairs for the first concert. On each lies a programme, and point one is: a minute in which nobody has to be quiet.", s =>
            {
                // so far that one gets through between two rows
                const float RowDeep = 1.6f;
                for (int block = 0; block < 2; block++)
                    for (int row = 0; row < 3; row++)
                    {
                        float yaw = block == 0 ? 98f : 262f, side = block == 0 ? 1f : -1f, x0 = block == 0 ? -3.4f : -22.6f;
                        for (int i = 0; i < 5; i++)
                        {
                            // one chair is missing, somebody wanted to sit closer to the river
                            if (block == 1 && row == 2 && i == 3)
                                continue;
                            Vector2 q = CheckpointLayout.Turn(new Vector2((i - 2f) * 0.82f, 0f), yaw);
                            float x = x0 + side * row * RowDeep + q.x, z = q.y + 1.4f;
                            s.Chair(x, z, yaw, (i + row) % 3 == 0 ? "blossom" : "white");
                            if ((i * 3 + row) % 4 != 1)
                                s.Box(x, 0.472f, z, 0.15f, 0.008f, 0.21f, "coral", yaw + i * 11f);
                        }
                        s.Solid(x0 + side * row * RowDeep, 1.4f, 3.8f, 0.5f, 0.9f, yaw);
                    }
            });
            yield return new Scene("guest_rope", Zone.ZeroPlaza, 81.2f, 65.6f, "A rope for the crowd in front of the wheel, four times back and forth. It leads past a bowl of cherries. One round each, as often as you like.", s =>
            {
                for (int row = 0; row < 4; row++)
                {
                    float z = 2.1f - row * 1.4f, from = row % 2 == 0 ? -3f : -1.8f;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = from + i * 1.6f;
                        s.Drum(x, 0f, z, 0.17f, 0.04f, "brass", 8);
                        s.Drum(x, 0.04f, z, 0.03f, 0.9f, "brass", 5);
                        s.Drum(x, 0.94f, z, 0.06f, 0.07f, "brass", 6);
                        if (i < 3)
                        {
                            s.Bar(x, 0.88f, z, x + 0.8f, 0.64f, z, 0.05f, "poppy");
                            s.Bar(x + 0.8f, 0.64f, z, x + 1.6f, 0.88f, z, 0.05f, "poppy");
                        }
                    }
                }
                s.Table(4.2f, -1.4f, 1.2f, 0.7f, "wood_l", 90f, 0.74f, "white");
                s.Drum(4.2f, 0.755f, -1.4f, 0.2f, 0.1f, "sky", 9);
                s.Drum(4.2f, 0.84f, -1.4f, 0.16f, 0.06f, "poppy", 7);
            });
            yield return new Scene("mown_stripes", Zone.FarSide, 86f, 25.2f, "The lawn is mown in stripes, every second day, against the light. The man who does it was a border guard. Straight lines calm him.", s =>
            {
                for (int i = 0; i < 6; i++)
                    s.Box(1.4f, 0.004f, -2.2f + i * 0.9f, 11.6f - i * 0.9f, 0.014f, 0.45f, "grass_l", 0f);
                // his mower, at the end of the last one
                s.Box(-5.6f, 0.12f, 2.3f, 0.5f, 0.16f, 0.4f, "poppy");
                s.Drum(-5.6f, 0.28f, 2.3f, 0.11f, 0.12f, "iron", 7);
                foreach (float z in new[] { 2.06f, 2.54f })
                    foreach (float x in new[] { -5.8f, -5.4f })
                        s.Box(x, 0f, z, 0.2f, 0.2f, 0.05f, "rubber");
                s.Bar(-5.8f, 0.24f, 2.12f, -6.6f, 0.95f, 2.12f, 0.035f, "steel");
                s.Bar(-5.8f, 0.24f, 2.48f, -6.6f, 0.95f, 2.48f, 0.035f, "steel");
                s.Bar(-6.6f, 0.95f, 2.08f, -6.6f, 0.95f, 2.52f, 0.045f, "rubber");
            });
            yield return new Scene("picnics", Zone.FarSide, 123f, -57.4f, "Five blankets, five baskets. The village has practised sitting next to strangers, it goes quite well.", s =>
            {
                string[] cloth = { "poppy", "sky", "hazard", "mint", "blossom" };
                float[] xs = { -2.4f, 0.6f, 3.4f, -1.4f, 2.6f }, zs = { 3.6f, 0.6f, 3.4f, -3.2f, -2.6f };
                for (int i = 0; i < 5; i++)
                {
                    float x = xs[i], z = zs[i], yaw = i * 23f - 40f;
                    s.Rug(x, z, 2f, 1.6f, cloth[i], "white", yaw);
                    Vector2 q = CheckpointLayout.Turn(new Vector2(0.62f, 0.36f), yaw), p = CheckpointLayout.Turn(new Vector2(-0.4f, 0.1f), yaw);
                    s.Crate(x + q.x, z + q.y, 0.44f, 0.24f, 0.3f, "wood_l", yaw, 0.045f, i % 2 == 0 ? "white" : "coral");
                    s.Plate(x + p.x, 0.046f, z + p.y, i % 2 == 0 ? "tent_o" : "grass_l");
                    s.Plate(x + p.x * 0.2f, 0.046f, z + p.y - 0.44f, i % 2 == 0 ? "cream" : "poppy");
                    s.Bottle(x - q.x * 0.4f, 0.046f, z + q.y * 0.9f, i % 2 == 0 ? "green" : "tent_b");
                }
            });
            yield return new Scene("stepping_stones", Zone.FarSide, 76.4f, 19f, "Stones from the guest house to the water. The distance was measured with the steps of a child.", s =>
            {
                for (int i = 0; i < 15; i++)
                {
                    float t = i / 14f;
                    s.Drum(Mathf.Lerp(3.6f, -4.8f, t), 0f, Mathf.Lerp(-6.6f, 5.6f, t) + Mathf.Sin(t * 6f) * 0.8f, 0.3f + i * 7 % 3 * 0.04f, 0.05f, i % 4 == 1 ? "cream" : "concrete", 7, 0f, i * 31f);
                }
                s.Shoes(-4.4f, 4.4f, 200f, "coral");
            });
            yield return new Scene("bee_street", Zone.FarSide, 125.4f, -21f, "Bee Street, numbers 1 to 5. The bees never stopped flying over the wall, they brought poppy honey and no papers.", s =>
            {
                string[] paint = { "sky", "hazard", "blossom", "mint", "coral" };
                for (int i = 0; i < 5; i++)
                {
                    float z = -3.6f + i * 1.8f;
                    s.Box(0f, 0f, z, 0.5f, 0.3f, 0.5f, "wood_d");
                    s.Box(0f, 0.3f, z, 0.62f, 0.34f, 0.62f, paint[i]);
                    s.Box(0f, 0.65f, z, 0.58f, 0.24f, 0.58f, "white");
                    s.Box(0f, 0.89f, z, 0.72f, 0.07f, 0.72f, "steel");
                    s.Box(-0.33f, 0.32f, z, 0.08f, 0.05f, 0.4f, "wood_d");
                    s.Solid(0f, z, 0.62f, 0.62f, 0.95f);
                    s.Flowers(-1.1f, 0f, z + 0.5f, i % 2 == 0 ? "poppy" : "hazard", "white");
                }
            });
            yield return new Scene("jam_stall", Zone.FarSide, 81.4f, -55.6f, "Free jam. The till is only there because the children insisted that a shop needs one.", s =>
            {
                s.Table(0f, 0f, 2.6f, 0.8f, "wood_l", 0f, 0.86f, "blossom");
                string[] jam = { "poppy", "tent_o", "cloth_r", "hazard" };
                for (int i = 0; i < 14; i++)
                {
                    float x = -1.05f + i % 7 * 0.26f, z = i / 7 * 0.28f - 0.06f;
                    s.Drum(x, 0.875f, z, 0.07f, 0.14f, jam[i % 4], 7);
                    s.Drum(x, 1.015f, z, 0.075f, 0.03f, "white", 7);
                }
                s.Box(0.95f, 0.875f, 0f, 0.34f, 0.24f, 0.3f, "petrol", -10f);
                foreach (float x in new[] { -1.4f, 1.4f })
                    foreach (float z in new[] { -0.6f, 0.7f })
                        s.Box(x, 0f, z, 0.06f, z < 0f ? 1.95f : 2.25f, 0.06f, "white");
                for (int i = 0; i < 6; i++)
                    s.Box(-1.25f + i * 0.5f, 2.06f, 0.05f, 0.5f, 0.05f, 1.66f, i % 2 == 0 ? "coral" : "white", 0f, -12.5f);
            });
            yield return new Scene("lantern_makers", Zone.FarSide, 108.6f, 9.6f, "Four hundred lanterns, one for each. They are at three hundred and twelve and have run out of yellow.", s =>
            {
                s.Table(0f, 0f, 2.4f, 0.9f, "wood_l", 0f, 0.74f);
                string[] silk = { "poppy", "sky", "blossom", "mint", "coral", "white" };
                for (int i = 0; i < 5; i++)
                    s.Drum(-0.95f + i * 0.44f, 0.74f, 0.1f, 0.14f, 0.24f, silk[i], 8);
                s.Box(0.9f, 0.74f, -0.22f, 0.4f, 0.03f, 0.3f, "blossom", 12f);
                s.Chair(-0.5f, 0.95f, 0f, "white");
                s.Chair(0.6f, -0.95f, 180f, "white");
                // the finished ones, in rows on the grass
                for (int i = 0; i < 15; i++)
                {
                    float x = -3.4f + i % 3 * 0.42f, z = -0.8f + i / 3 * 0.42f;
                    s.Drum(x, 0f, z, 0.15f, 0.26f, silk[(i * 5 + 2) % 6], 8);
                    s.Drum(x, 0.26f, z, 0.07f, 0.03f, "wood_d", 6);
                }
            });
            yield return new Scene("sheep", Zone.FarSide, 109.4f, -76.4f, "Five sheep for the corners the mower does not reach. The one in front has been told that visitors are coming.", s =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = -5f + i * 2.5f, z = Mathf.Sin(i * 2.3f) * 0.7f, yaw = i * 67f;
                    Vector2 head = CheckpointLayout.Turn(new Vector2(0f, -0.56f), yaw);
                    s.Drum(x, 0.3f, z, 0.34f, 0.24f, i == 2 ? "canvas_d" : "white", 7);
                    s.Drum(x, 0.54f, z, 0.4f, 0.2f, i == 2 ? "canvas_d" : "white", 7);
                    s.Drum(x, 0.74f, z, 0.25f, 0.1f, i == 2 ? "canvas_d" : "white", 7);
                    s.Box(x + head.x, 0.48f, z + head.y, 0.2f, 0.24f, 0.3f, "black", yaw, 12f);
                    foreach (int a in new[] { -1, 1 })
                        foreach (int b in new[] { -1, 1 })
                        {
                            Vector2 leg = CheckpointLayout.Turn(new Vector2(a * 0.15f, b * 0.2f), yaw);
                            s.Box(x + leg.x, 0f, z + leg.y, 0.07f, 0.32f, 0.07f, "black", yaw);
                        }
                    s.Solid(x, z, 0.7f, 0.8f, 0.8f, yaw);
                }
            });
            yield return new Scene("stone_letters", Zone.FarSide, 80.4f, 31.4f, "White stones in the grass. From the ground it is nothing, from a balloon it says HELLO.", s =>
            {
                // five by three, as the letters of a scoreboard
                string[] letters = { "101101111101101", "111100110100111", "100100100100111", "100100100100111", "111101101101111" };
                for (int l = 0; l < letters.Length; l++)
                    for (int i = 0; i < 15; i++)
                        if (letters[l][i] == '1')
                            s.Drum(-4.4f + l * 2f + i % 3 * 0.52f, 0f, 0.9f - i / 3 * 0.46f, 0.17f, 0.1f, (i + l) % 5 == 0 ? "cream" : "white", 6, 0f, i * 40f);
            });
            yield return new Scene("field_glasses", Zone.River, 69f, -29.4f, "Here they counted. A telescope, a stool and a slate with a stroke for everybody who waved back.", s =>
            {
                foreach (float a in new[] { 0.4f, 2.5f, 4.6f })
                    s.Bar(Mathf.Sin(a) * 0.36f, 0f, Mathf.Cos(a) * 0.36f, 0f, 1.12f, 0f, 0.05f, "wood_d");
                s.Bar(0.4f, 1.08f, 0f, -0.5f, 1.24f, 0f, 0.14f, "brass");
                s.Bar(-0.5f, 1.24f, 0f, -0.8f, 1.29f, 0f, 0.18f, "petrol");
                s.Stool(0.9f, 0.3f, "blossom");
                s.Board(0.3f, 1.9f, 0f, 1.1f, 0.7f, "asphalt_d", "line", "line", "line");
            });
        }

        // ----- flowers -----

        // The strip in patches of 4 m: poppies where nobody walks, drifts of grass between them, nothing on paths, road and
        // buildings. The fields are blobs (Thick, High): patches lie in them turned freely and lap over each other, so the middle
        // is dense, and where a patch would show its square edge single flowers go on, fewer and fewer, out into the grass
        // (Strays). The one list for all of it, the same in every raid.
        static Prop[] ownMeadow;
        public static Prop[] Meadow => ownMeadow ??= Sown();

        static Small[] ownStrays;
        public static Small[] Strays => ownStrays ??= Scattered();

        public const float Tile = 4f;
        const float HalfZ = CheckpointPlan.HalfZ;

        // 0 to 1, always the same for a place
        static float Chance(float x, float z, float salt)
        {
            float v = Mathf.Sin(x * 12.9898f + z * 78.233f + salt * 37.719f) * 437.5853f;
            return v - Mathf.Floor(v);
        }

        static float Ramp(float from, float to, float v)
        {
            float t = Mathf.Clamp01((v - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        // big soft shapes, with bays of a few meters in their outline
        static float Drift(Vector2 p, float salt) =>
            0.55f * Mathf.Sin(p.x * 0.15f + p.y * 0.08f + salt) + 0.45f * Mathf.Sin(p.y * 0.17f - p.x * 0.07f + salt * 2.3f) + 0.28f * Mathf.Sin(p.x * 0.41f + p.y * 0.33f + salt * 3.1f)
            + 0.2f * Mathf.Sin(p.y * 0.63f - p.x * 0.52f + salt * 1.7f);

        // How thick the poppies stand at a place, 0 to 1.
        static float Thick(Vector2 p) => Ramp(-0.95f, -0.45f, Drift(p, 1.3f)) * Ramp(0f, 1.9f, Room(p) + 0.8f * Mathf.Sin(p.x * 0.9f + p.y * 0.5f) * Mathf.Sin(p.y * 0.8f - p.x * 0.3f));

        // How high the grass stands, mostly where no poppies are.
        static float High(Vector2 p) => (1f - Thick(p)) * Ramp(-0.35f, 0.4f, Drift(p, 4.1f)) * Ramp(0f, 2.4f, Room(p));

        static List<Scene> ownOpen, ownOld;

        // Meters to the next thing that wants its place: a path keeps its trodden middle, the road and the lane of the tank their
        // width, and around what somebody built or laid down the ground stays open. Hedgehogs and craters stand in the flowers.
        static float Room(Vector2 p)
        {
            Rect strip = CheckpointPlan.Strip;
            float room = Mathf.Min(Mathf.Min(p.x - strip.xMin, strip.xMax - p.x), HalfZ - 1f - Mathf.Abs(p.y)) - 0.5f;
            room = Mathf.Min(room, Mathf.Abs(p.y) - CheckpointPlan.RoadWidth * 0.5f - 0.3f);
            room = Mathf.Min(room, (p - CheckpointLayout.Flat(CheckpointPlan.Eye)).magnitude - CheckpointPlan.EyeRadius - 1f);
            foreach (CheckpointLayout.SafePath path in CheckpointLayout.SafePaths)
                room = Mathf.Min(room, path.Distance(p) - 1.2f);
            for (int i = 1; i < CheckpointLayout.TankCourse.Length; i++)
                room = Mathf.Min(room, CheckpointLayout.SegmentDistance(p, CheckpointLayout.Flat(CheckpointLayout.TankCourse[i - 1]), CheckpointLayout.Flat(CheckpointLayout.TankCourse[i])) - CheckpointLayout.TankLane * 0.5f);
            foreach (CheckpointLayout.Landmark m in CheckpointLayout.Landmarks)
                if (m.Id != "tank_wreck" && m.Area.xMax > strip.xMin && m.Area.xMin < strip.xMax)
                {
                    float dx = Mathf.Max(m.Area.xMin - p.x, p.x - m.Area.xMax), dz = Mathf.Max(m.Area.yMin - p.y, p.y - m.Area.yMax);
                    room = Mathf.Min(room, dx > 0f && dz > 0f ? Mathf.Sqrt(dx * dx + dz * dz) : Mathf.Max(dx, dz));
                }
            ownOpen ??= new List<Scene>(Strip()).FindAll(s => s.Id != "old_teeth");
            foreach (Scene s in ownOpen)
                room = Mathf.Min(room, (p - s.At).magnitude - 2.4f);
            // what the farms left stands deep in the flowers, only the pond is wet
            ownOld ??= new List<Scene>(OldLand());
            foreach (Scene s in ownOld)
                foreach (var b in s.Blocks)
                    room = Mathf.Min(room, (p - b.area.center).magnitude - Mathf.Min(b.area.width, b.area.height) * 0.5f - 0.2f);
            room = Mathf.Min(room, (p - Pond).magnitude - 3.6f);
            return room;
        }

        static Prop[] Sown()
        {
            var list = new List<Prop>();
            string[] red = { "Strip_Poppies_A", "Strip_Poppies_B", "Strip_Poppies_C" };
            Rect strip = CheckpointPlan.Strip;
            const float step = 3.55f;
            // where all of a turned patch stands thick enough
            bool Fits(Vector2 at, float yaw, System.Func<Vector2, float> field, float middle, float corner)
            {
                if (field(at) < middle)
                    return false;
                foreach (int a in new[] { -1, 0, 1 })
                    foreach (int b in new[] { -1, 0, 1 })
                    {
                        Vector2 p = at + CheckpointLayout.Turn(new Vector2(a, b) * (Tile * 0.5f), yaw);
                        if (field(p) < corner || Room(p) < 0.1f)
                            return false;
                    }
                return true;
            }
            for (int column = 0; strip.xMin + 2f + column * step < strip.xMax; column++)
                for (int row = 0; 2f + row * step < HalfZ * 2f; row++)
                {
                    float x = strip.xMin + 2f + column * step, z = 2f - HalfZ + (row + column % 2 * 0.5f) * step;
                    // a few tries to lie so that it fits
                    for (int k = 0; k < 10; k++)
                    {
                        var at = new Vector2(x + (Chance(x, z, k) - 0.5f) * 1.3f, z + (Chance(x, z, k + 20) - 0.5f) * 1.3f);
                        float yaw = Mathf.Round(Chance(x, z, k + 40) * 360f);
                        bool poppies = Fits(at, yaw, Thick, 0.7f, 0.22f);
                        if (!poppies && !Fits(at, yaw, High, 0.6f, 0.2f))
                            continue;
                        // an older neighbour keeps most of its place
                        if (list.Exists(p => (new Vector2(p.X, p.Z) - at).sqrMagnitude < 3f * 3f))
                            continue;
                        int i = Mathf.FloorToInt(Chance(x, z, 60f) * 12f);
                        list.Add(new Prop(poppies ? red[i % 3] : i % 2 == 0 ? "Strip_Grass_A" : "Strip_Grass_B", at.x, at.y, yaw));
                        break;
                    }
                }
            return list.ToArray();
        }

        // Single flowers and blades around the patches, and the blossom meadows of the other side.
        static Small[] Scattered()
        {
            var list = new List<Small>();
            Rect strip = CheckpointPlan.Strip;
            bool Covered(Vector2 p)
            {
                foreach (Prop t in Meadow)
                {
                    Vector2 d = p - new Vector2(t.X, t.Z);
                    if (d.sqrMagnitude > 8f)
                        continue;
                    d = CheckpointLayout.Turn(d, -t.Yaw);
                    if (Mathf.Abs(d.x) < Tile * 0.5f && Mathf.Abs(d.y) < Tile * 0.5f)
                        return true;
                }
                return false;
            }
            const float step = 0.62f;
            for (float x = strip.xMin + 0.6f; x < strip.xMax; x += step)
                for (float z = 1f - HalfZ; z < HalfZ - 1f; z += step)
                {
                    var p = new Vector2(x + (Chance(x, z, 1f) - 0.5f) * step * 1.7f, z + (Chance(x, z, 2f) - 0.5f) * step * 1.7f);
                    float dice = Chance(x, z, 3f);
                    if (dice > 0.8f || Room(p) < 0.15f)
                        continue;
                    float thick = Thick(p);
                    if (dice < thick * thick * 0.7f + 0.006f)
                    {
                        if (!Covered(p))
                            Bloom(list, p, "poppy", 0.3f + 0.3f * Chance(x, z, 4f) * (0.4f + thick), 0.09f + 0.03f * Chance(x, z, 5f));
                    }
                    else if (dice < High(p) * 0.4f && !Covered(p))
                        Blade(list, p, 0.24f + 0.26f * Chance(x, z, 4f), Chance(x, z, 5f) < 0.6f ? "grass_l" : "grass_d");
                }
            foreach (Vector4 lawn in BlossomLawns)
                Blossom(list, lawn);
            return list.ToArray();
        }

        static void Bloom(List<Small> list, Vector2 p, string color, float height, float r)
        {
            float turn = Chance(p.x, p.y, 9f) * 90f;
            list.Add(new Small(new Vector3(p.x, height * 0.5f, p.y), new Vector3(0.035f, height, 0.035f), "grass_d", turn, 0f, 0f, 3));
            list.Add(new Small(new Vector3(p.x, height + 0.03f, p.y), new Vector3(r * 2f, 0.07f, r * 2f), color, turn, 0f, 0f, 4));
        }

        static void Blade(List<Small> list, Vector2 p, float height, string color) =>
            list.Add(new Small(new Vector3(p.x, height * 0.5f, p.y), new Vector3(0.05f, height, 0.05f), color, Chance(p.x, p.y, 9f) * 120f, Chance(p.x, p.y, 10f) * 24f - 12f, 0f, 3));

        // The other side does not mow these: x, z and the radii. Pink, white and a little yellow.
        public static readonly Vector4[] BlossomLawns =
        {
            new Vector4(127f, 59f, 1.8f, 5f), new Vector4(125.6f, 37f, 2.6f, 4.8f), new Vector4(126.4f, -65f, 2f, 3.6f), new Vector4(125.6f, -43f, 2.6f, 7f), new Vector4(76.6f, 8.6f, 2.6f, 3f),
        };

        // the high grass in the middle of them, two turned patches each where there is room
        static IEnumerable<Prop> LawnGrass()
        {
            foreach (Vector4 lawn in BlossomLawns)
                for (int i = 0; i < 2; i++)
                    if (lawn.w > 4.5f)
                        yield return new Prop(i == 0 ? "Strip_Grass_B" : "Strip_Grass_A", lawn.x + (i - 0.5f) * 0.7f, lawn.y + (i - 0.5f) * 3.7f, Mathf.Round(Chance(lawn.x, lawn.y, i) * 360f));
        }

        static void Blossom(List<Small> list, Vector4 lawn)
        {
            const float step = 0.5f;
            for (float x = -lawn.z; x <= lawn.z; x += step)
                for (float z = -lawn.w; z <= lawn.w; z += step)
                {
                    var p = new Vector2(lawn.x + x + (Chance(x, z, lawn.x) - 0.5f) * step * 1.6f, lawn.y + z + (Chance(x, z, lawn.y) - 0.5f) * step * 1.6f);
                    float out_ = new Vector2((p.x - lawn.x) / lawn.z, (p.y - lawn.y) / lawn.w).magnitude + 0.16f * Mathf.Sin(p.x * 1.3f + p.y * 0.9f), dice = Chance(p.x, p.y, 3f);
                    if (dice > 0.75f * Ramp(1.1f, 0.35f, out_))
                        continue;
                    int i = Mathf.FloorToInt(Chance(p.x, p.y, 4f) * 10f);
                    if (i < 3)
                        Blade(list, p, 0.2f + 0.2f * Chance(p.x, p.y, 5f), i == 0 ? "grass_d" : "grass_l");
                    else
                        Bloom(list, p, i < 7 ? "blossom" : i < 9 ? "white" : "hazard", 0.2f + 0.24f * Chance(p.x, p.y, 5f), 0.07f + 0.03f * Chance(p.x, p.y, 6f));
                }
        }

        // The trodden line of the guards, laid along the safe paths in pieces of 8 m.
        public static IEnumerable<Prop> Trails()
        {
            foreach (CheckpointLayout.SafePath path in CheckpointLayout.SafePaths)
            {
                for (int i = 1; i < path.Points.Length; i++)
                {
                    Vector2 a = path.Points[i - 1], d = path.Points[i] - a;
                    int count = Mathf.FloorToInt((d.magnitude - 1f) / 8f);
                    for (int k = 0; k < count; k++)
                    {
                        Vector2 at = a + d * ((k + 0.5f) / count);
                        // the road has no trail
                        if (Mathf.Abs(at.y) < CheckpointPlan.RoadWidth * 0.5f + 4f)
                            continue;
                        yield return new Prop("Strip_PatrolPath_8", at.x, at.y, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    }
                }
            }
        }

        // Nothing scattered by the raid (barrels, crates) may lie here: x, z and radius. Paths and the arena.
        public static IEnumerable<Vector3> KeepClear()
        {
            yield return new Vector3(CheckpointPlan.BossHome.x, CheckpointPlan.BossHome.z, CheckpointPlan.ArenaRadius + 1f);
            for (int i = 1; i < CheckpointLayout.TankCourse.Length; i++)
            {
                Vector2 a = CheckpointLayout.Flat(CheckpointLayout.TankCourse[i - 1]), b = CheckpointLayout.Flat(CheckpointLayout.TankCourse[i]);
                int steps = Mathf.Max(1, Mathf.CeilToInt((b - a).magnitude / 3f));
                for (int k = 0; k <= steps; k++)
                {
                    Vector2 at = Vector2.Lerp(a, b, k / (float)steps);
                    yield return new Vector3(at.x, at.y, CheckpointLayout.TankLane * 0.5f + 0.8f);
                }
            }
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
                foreach (float x in new[] { CheckpointPlan.WallWest - 2f, CheckpointPlan.ApronEast + 2f })
                    yield return new Vector3(x, p.Z, p.Width * 0.5f + 1.5f);
        }

        // Everything that is a piece of the kit, the rooms as well.
        public static IEnumerable<Prop> AllProps()
        {
            foreach (Scene s in Scenes)
                foreach (Prop p in s.Props)
                    yield return p;
            foreach (Prop p in CheckpointRooms.Props())
                yield return p;
            foreach (Prop p in Trails())
                yield return p;
            foreach (Prop p in Meadow)
                yield return p;
            foreach (Prop p in LawnGrass())
                yield return p;
        }
    }
}
