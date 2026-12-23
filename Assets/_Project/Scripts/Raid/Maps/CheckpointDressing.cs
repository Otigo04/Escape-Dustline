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
    // Poppies and grass are a list of their own (Meadow): big, flat, without shadows. Cars are painted by PaintOf.
    // Nothing stands on a way, in the lane of the tank, on the belt, before a door or in the arena (CheckpointContentTests).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheckpointDressing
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
            foreach (Scene scene in Scenes)
                foreach (Small s in scene.Smalls)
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
        public static Scene[] Scenes => ownScenes ??= Together(Queue(), Town(), Border(), ImpoundYard(), Strip(), Banks(), Village(), CheckpointRooms.Village());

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
            s.C("Estate_A", 15.8f, -4.6f, 273f, Black);
            s.C("BakeryTruck", 21.6f, -5.7f, 270f, null);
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
            yield return new Scene("orchestra", Zone.LongQueue, -118.6f, -13.2f, "The Lane Three Orchestra: two violins, a cello, a comb. They only know the one waltz, and now everybody does.", s =>
            {
                s.C("Micro_B", 4.4f, 0.8f, 20f, Red);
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
            yield return new Scene("corner_shop", Zone.LongQueue, -108.6f, -13f, "The corner shop has no corner, but it has hours. Soap against eggs, eggs against news, news for nothing.", s =>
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
            yield return new Scene("workshop", Zone.LongQueue, -98.4f, -63.6f, "Every engine in the queue was mended here at least twice. None of them had to go anywhere.", s =>
            {
                s.C("Taxi_A", -4.4f, 1.6f, 12f, null);
                s.C("Pickup_B", 4.6f, -0.4f, 340f, White);
                foreach (int a in new[] { -1, 1 })
                {
                    s.Bar(a * 1.2f, 0f, 1.4f, 0f, 2.8f, 2f, 0.1f, "wood_d");
                    s.Bar(a * 1.2f, 0f, 2.8f, 0f, 2.8f, 2f, 0.1f, "wood_d");
                }
                s.Solid(0f, 2f, 2.2f, 1.2f, 2.4f);
                s.Bar(0f, 2.7f, 2f, 0f, 1.5f, 2f, 0.03f, "steel");
                s.Box(0f, 0.95f, 2f, 0.6f, 0.5f, 0.45f, "steel_d", 15f);
                s.Box(0f, 1.42f, 2f, 0.4f, 0.12f, 0.3f, "rust", 15f);
                s.Tyre(1.9f, 0f, 2.7f);
                s.Tyre(1.9f, 0.22f, 2.72f);
                s.Tyre(1.92f, 0.44f, 2.68f);
                s.Solid(1.9f, 2.7f, 0.6f, 0.6f, 0.6f);
                s.Table(-0.6f, -1.7f, 1.9f, 0.7f, "wood");
                s.Box(-1.1f, 0.74f, -1.7f, 0.4f, 0.2f, 0.2f, "red", 8f);
                s.Box(-0.5f, 0.74f, -1.6f, 0.05f, 0.03f, 0.34f, "steel", 40f);
                s.Box(-0.3f, 0.74f, -1.8f, 0.05f, 0.03f, 0.28f, "steel", 100f);
                s.Drum(0.1f, 0.74f, -1.7f, 0.08f, 0.2f, "hazard", 7);
                s.Box(-0.2f, 0.004f, 0.3f, 1.2f, 0.014f, 0.8f, "asphalt_d", 24f);
            });
            yield return new Scene("wedding", Zone.LongQueue, -105.4f, -72.6f, "Lane one married lane three. The registrar was in lane two, he had his stamp with him.", s =>
            {
                s.C("Oldtimer_B", 5.2f, 1.2f, 330f, White);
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
            yield return new Scene("turned_back", Zone.LongQueue, -89.4f, -72.2f, "They were turned back four times. The fifth time they stayed at the fire and told the others how it goes.", s =>
            {
                s.C("Van_A", 1.6f, 4.3f, 84f, Tan);
                s.C("Micro_A", -4.4f, 2.4f, 130f, Green);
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
            yield return new Scene("football", Zone.WaitingTown, -91.4f, 69f, "Lanes against tents, every Sunday. It stands 114 to 109, and both sides say they are behind.", s =>
            {
                s.P("Camp_Goal", -6.4f, 0.4f, 270f);
                s.P("Camp_Goal", 6f, 0.4f, 90f);
                foreach (float z in new[] { -4f, 4.8f })
                    s.Box(-0.2f, 0.006f, z, 11.6f, 0.014f, 0.09f, "line");
                foreach (float x in new[] { -6f, -0.2f, 5.6f })
                    s.Box(x, 0.006f, 0.4f, 0.09f, 0.014f, 8.7f, "line");
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * 360f;
                    Vector2 q = CheckpointLayout.Turn(new Vector2(0f, 1.6f), a);
                    s.Box(-0.2f + q.x, 0.006f, 0.4f + q.y, 0.64f, 0.012f, 0.09f, "line", a);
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
            yield return new Scene("searched", Zone.Inspection, -52.6f, -20.6f, "They took the camper apart in one afternoon and laid everything on the ground, in rows, with numbers. Nothing was found. Nobody put it back.", s =>
            {
                s.C("Camper", 5.6f, 0.4f, 2f, null);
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
            yield return new Scene("unclaimed", Zone.CustomsHall, -48f, 68f, "Unclaimed. The belt brought it, nobody came. After a year somebody arranged it by colour, and one can tell he was happy for a while.", s =>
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
            yield return new Scene("volleyball", Zone.CustomsHall, -66.4f, 67.6f, "The staff yard. Customs against Border Guard, the net is a fishing net from evidence room four.", s =>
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
            yield return new Scene("nothing_to_report", Zone.PoppyStrip, 3f, 11f, "The guard of post three wrote NOTHING TO REPORT three thousand times. On the last page he drew the flowers.", s =>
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
            yield return new Scene("the_wing", Zone.PoppyStrip, 23f, -11.4f, "A wing made of tent, broomsticks and hope. It flew for eleven seconds. Everybody on the wall clapped, then remembered themselves.", s =>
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
                s.P("Strip_Teeth", 5.6f, 38f, 356f);
                s.P("Strip_Hedgehog", -2.6f, 35.4f, 20f);
                s.P("Strip_Hedgehog", 10.4f, 36.4f, 50f);
                s.P("Strip_Hedgehog", 5f, -43.6f, 10f);
                s.P("Strip_Hedgehog", 0.4f, -42.4f, 65f);
                s.P("Strip_Hedgehog", 36.4f, -39f, 30f);
                s.P("Strip_Teeth", 33f, 38.6f, 90f);
                s.P("Strip_Hedgehog", 36f, 12f, 45f);
                s.P("Strip_Teeth", 1.6f, -12f, 90f);
                s.P("Strip_Crater", 30f, -31.6f, 30f);
                s.P("Strip_Crater", 12f, 15.6f, 100f);
                s.P("Strip_Crater", 1.6f, 57f, 200f);
                s.P("Strip_Crater", 27f, -70.6f, 60f);
                s.P("Strip_Scarecrow", 11.6f, -30f, 200f);
                s.P("Strip_Scarecrow", 33.6f, 24f, 170f);
                s.P("Strip_Scarecrow", 12f, -70f, 150f);
                s.P("Post_Signs_C", 33.4f, 9.4f, 180f);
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
                s.P("Far_Bench", 0.6f, -34f, 90f);
                s.P("Far_Planter", 0.8f, -36.6f, 90f);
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
                foreach (float x in new[] { -17f, -9f, -1f })
                    s.P(x == -9f ? "Far_Cherry_B" : "Far_Cherry_A", x, -7f, x * 41f);
                s.P("Far_Lampions_6", -13f, -4.9f);
                s.P("Far_Lampions_6", -6.4f, -4.9f);
                s.P("Far_Cherry_B", 8f, 4.4f, 50f);
                s.P("Far_Cherry_A", 11.4f, -13f, 200f);
                s.P("Far_Cherry_B", 19.4f, -15f, 20f);
                s.P("Far_Cherry_A", -25f, -9f, 130f);
                s.P("Far_Signpost", 6.4f, -9f);
                s.P("Far_Bench", 15.6f, -14f, 0f);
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
                s.P("Far_BikeStand", -7f, 0.4f);
                s.P("Far_Bench", 4f, -7f, 270f);
                s.P("Far_Cherry_B", -14f, 1.6f, 70f);
                s.P("Far_Cherry_A", 14f, 3f, 20f);
            });
            yield return new Scene("chapel_yard", Zone.FarSide, 113f, -72f, "One bell for every child that came over. It has been polished so often that one can see the wall in it.", s =>
            {
                s.P("Far_Bench", -4.2f, 2.4f, 180f);
                s.P("Far_Bench", 4.2f, 2.4f, 180f);
                s.P("Far_Planter", -2.4f, 2.7f);
                s.P("Far_Planter", 2.4f, 2.7f);
                s.P("Far_Cherry_A", 9.6f, 2f, 10f);
                s.P("Far_Cherry_B", 9.4f, 13f, 80f);
                for (int i = 0; i < 7; i++)
                    s.Flowers(-7.8f, 0f, 6f + i * 1.1f, i % 2 == 0 ? "blossom" : "white", "white");
            });
            yield return new Scene("orchard", Zone.FarSide, 82f, -70f, "The orchard, one ladder, forty baskets in a row. In one lies a list: who likes jam.", s =>
            {
                s.P("Far_Cherry_A", -6.4f, 4f, 15f);
                s.P("Far_Cherry_B", 2.4f, -4f, 95f);
                s.P("Far_Cherry_A", 9f, -3f, 170f);
                s.P("Far_Cherry_B", 9.6f, 4f, 230f);
                s.P("Far_Cherry_A", 16f, -4f, 300f);
                s.P("Far_Cherry_B", 16.4f, 4f, 40f);
                for (int i = 0; i < 10; i++)
                {
                    s.Drum(7f + i * 0.62f, 0f, 0.4f, 0.2f, 0.24f, "wood_l", 8);
                    s.Drum(7f + i * 0.62f, 0.2f, 0.4f, 0.17f, 0.08f, i < 6 ? "poppy" : "wood_d", 7);
                }
                s.P("Place_BoatHouse", -9.4f, 11.4f);
            });
            yield return new Scene("north_lawn", Zone.FarSide, 74f, 60f, "The last trees before the river. On one hangs a swing, on the side with the view.", s =>
            {
                s.P("Far_Cherry_A", 1f, 12f, 33f);
                s.P("Far_Cherry_B", 0.6f, 3.4f, 120f);
                s.P("Far_Cherry_A", 1.4f, -4.4f, 210f);
                s.P("Far_Cherry_B", 1f, -45f, 75f);
                s.P("Far_Cherry_A", 47f, -31f, 20f);
                s.P("Far_Cherry_B", 53f, -36f, 160f);
                s.P("Far_Cherry_B", 53f, 14f, 260f);
                s.P("Far_Cherry_A", 47f, 16f, 90f);
                s.P("Far_Hedge_4", 4.4f, 16.6f);
            });
        }

        // ----- flowers -----

        // The strip in tiles of 4 m: poppies where nobody walks, grass at their edges, nothing on paths, road and buildings.
        // No tile lies on another one. The one list for all of it, the same in every raid.
        static Prop[] ownMeadow;
        public static Prop[] Meadow => ownMeadow ??= Sown();

        public const float Tile = 4f;

        static Prop[] Sown()
        {
            var list = new List<Prop>();
            string[] red = { "Strip_Poppies_A", "Strip_Poppies_B", "Strip_Poppies_C" };
            Rect strip = CheckpointPlan.Strip;
            // around what somebody built or laid down the ground stays open; hedgehogs and craters stand in the flowers
            var open = new List<Scene>(Strip()).FindAll(s => s.Id != "old_teeth");
            for (int column = 0; strip.xMin + 2.4f + column * Tile <= strip.xMax - 2f; column++)
                for (int row = 0; 3f + row * Tile <= HalfZ * 2f - 3f; row++)
                {
                    float x = strip.xMin + 2.4f + column * Tile, z = 3f - HalfZ + row * Tile;
                    var at = new Vector2(x, z);
                    if (!Free(at) || open.Exists(s => Mathf.Abs(s.At.x - x) < Tile * 0.5f + 2f && Mathf.Abs(s.At.y - z) < Tile * 0.5f + 1.6f))
                        continue;
                    int i = Mathf.RoundToInt(Mathf.Sin(x * 12.9f + z * 78.2f) * 50f);
                    // the grass comes in drifts, three of four tiles are red
                    bool grass = Mathf.Sin(x * 0.13f + 1f) + Mathf.Sin(z * 0.11f) + Mathf.Sin((x + z) * 0.07f + 2f) > 1.1f;
                    i = Mathf.Abs(i);
                    list.Add(new Prop(grass ? i % 2 == 0 ? "Strip_Grass_A" : "Strip_Grass_B" : red[i % 3], x, z, i % 4 * 90f));
                }
            return list.ToArray();
        }

        const float HalfZ = CheckpointPlan.HalfZ;

        // Room for a tile: a path keeps its trodden middle, the road and the lane of the tank their width.
        static bool Free(Vector2 at)
        {
            const float half = Tile * 0.5f;
            if (Mathf.Abs(at.y) < CheckpointPlan.RoadWidth * 0.5f + half + 0.2f || CheckpointLayout.InTower(at.x, at.y))
                return false;
            if ((at - CheckpointLayout.Flat(CheckpointPlan.Eye)).magnitude < CheckpointPlan.EyeRadius + half + 1f)
                return false;
            foreach (CheckpointLayout.SafePath path in CheckpointLayout.SafePaths)
                if (path.Distance(at) < half + 0.9f)
                    return false;
            for (int i = 1; i < CheckpointLayout.TankCourse.Length; i++)
                if (CheckpointLayout.SegmentDistance(at, CheckpointLayout.Flat(CheckpointLayout.TankCourse[i - 1]), CheckpointLayout.Flat(CheckpointLayout.TankCourse[i])) < half + CheckpointLayout.TankLane * 0.5f)
                    return false;
            var tile = new Rect(at.x - half, at.y - half, Tile, Tile);
            foreach (CheckpointLayout.Landmark m in CheckpointLayout.Landmarks)
                if (m.Area.Overlaps(tile) && m.Id != "tank_wreck")
                    return false;
            return true;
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
        }
    }
}
