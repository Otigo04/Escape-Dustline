using System.Collections.Generic;
using UnityEngine;
using Zone = Dustline.Raid.CheckpointZone;

namespace Dustline.Raid
{
    // The second round of scenes, between the houses of the second round: what the farms left behind in the strip, a fair and
    // front gardens in the village, and in the west what belongs before a door. Every one is there once.
    public static partial class CheckpointDressing
    {
        // ----- more things -----

        // a dry stone wall from one point to another, no two stones alike. Low enough to look over, high enough to hide behind.
        static void StoneWall(Scene s, float x1, float z1, float x2, float z2, float gap = -1f)
        {
            Vector2 a = new Vector2(x1, z1), d = new Vector2(x2, z2) - a;
            float yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, length = d.magnitude;
            string[] stone = { "concrete", "canvas_d", "steel", "canvas" };
            int n = Mathf.RoundToInt(length / 0.9f);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                if (Mathf.Abs(t - gap) < 0.6f / n)
                    continue;
                Vector2 p = a + d * t;
                int odd = i * 7 + Mathf.RoundToInt(x1 * 3f + z1);
                s.Box(p.x, 0f, p.y, length / n + 0.06f, 0.46f, 0.5f + odd % 3 * 0.04f, stone[(odd % 4 + 4) % 4], yaw + (odd % 5 - 2) * 2f);
                if (i % 5 != 3)
                    s.Box(p.x, 0.46f, p.y, length / n - 0.08f, 0.32f, 0.4f, stone[((odd + 2) % 4 + 4) % 4], yaw - (odd % 5 - 2) * 3f);
            }
            Vector2 m = a + d * 0.5f;
            s.Solid(m.x, m.y, length, 0.5f, 0.8f, yaw);
        }

        static void HayBale(Scene s, float x, float y, float z, float yaw, bool solid = true)
        {
            s.Box(x, y, z, 1.1f, 0.5f, 0.6f, "hazard", yaw);
            foreach (float a in new[] { -0.3f, 0.3f })
            {
                Vector2 q = CheckpointLayout.Turn(new Vector2(a, 0f), yaw);
                s.Box(x + q.x, y - 0.005f, z + q.y, 0.05f, 0.52f, 0.62f, "wood_d", yaw);
            }
            if (solid)
                s.Solid(x, z, 1.1f, 0.6f, y + 0.5f, yaw);
        }

        // a wheel that stands, its axle along the turned x
        static void Wheel(Scene s, float x, float z, float r, float yaw, string rim = "wood_d")
        {
            const int Parts = 10;
            for (int i = 0; i < Parts; i++)
            {
                float a = (i + 0.5f) / Parts * Mathf.PI * 2f, b = Mathf.PI / Parts;
                float ya = r + Mathf.Cos(a - b) * r * 0.94f, yb = r + Mathf.Cos(a + b) * r * 0.94f;
                Vector2 pa = CheckpointLayout.Turn(new Vector2(0f, Mathf.Sin(a - b) * r * 0.94f), yaw), pb = CheckpointLayout.Turn(new Vector2(0f, Mathf.Sin(a + b) * r * 0.94f), yaw);
                s.Bar(x + pa.x, ya, z + pa.y, x + pb.x, yb, z + pb.y, 0.08f, rim);
                if (i % 2 == 0)
                    s.Bar(x, r, z, x + (pa.x + pb.x) * 0.5f, (ya + yb) * 0.5f, z + (pa.y + pb.y) * 0.5f, 0.05f, "wood");
            }
        }

        // an upturned rowing boat on two blocks, its keel along the turned x
        static void Boat(Scene s, float x, float z, float yaw, string paint, string keel)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector2 q = CheckpointLayout.Turn(new Vector2((i - 2) * 0.72f, 0f), yaw);
                float wide = i == 0 || i == 4 ? 0.66f : i == 2 ? 1.36f : 1.2f, high = i == 0 || i == 4 ? 0.3f : 0.44f;
                s.Box(x + q.x, 0.2f, z + q.y, 0.73f, high, wide, paint, yaw);
                s.Box(x + q.x, 0.2f + high, z + q.y, 0.74f, 0.09f, wide * 0.5f, keel, yaw);
            }
            foreach (float a in new[] { -1f, 1f })
            {
                Vector2 q = CheckpointLayout.Turn(new Vector2(a, 0f), yaw);
                s.Box(x + q.x, 0f, z + q.y, 0.2f, 0.2f, 1f, "wood_d", yaw);
            }
            s.Solid(x, z, 3.5f, 1.25f, 0.7f, yaw);
        }

        // white pickets with a gate left open at `gap` (0 to 1, less than 0 = none)
        static void Pickets(Scene s, float x1, float z1, float x2, float z2, float gap = -1f, string color = "white")
        {
            Vector2 a = new Vector2(x1, z1), d = new Vector2(x2, z2) - a;
            float length = d.magnitude, yaw = -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, half = gap < 0f ? 0f : 0.7f / length;
            foreach ((float from, float to) in gap < 0f ? new[] { (0f, 1f) } : new[] { (0f, gap - half), (gap + half, 1f) })
            {
                if (to - from < 0.02f)
                    continue;
                Vector2 m = a + d * ((from + to) * 0.5f);
                float part = length * (to - from);
                foreach (float y in new[] { 0.2f, 0.56f })
                    s.Box(m.x, y, m.y, part, 0.07f, 0.04f, color, yaw);
                int n = Mathf.Max(2, Mathf.RoundToInt(part / 0.36f));
                for (int i = 0; i <= n; i++)
                {
                    Vector2 p = a + d * Mathf.Lerp(from, to, i / (float)n);
                    s.Box(p.x, 0f, p.y, 0.1f, i == 0 || i == n ? 0.94f : 0.8f, 0.05f, color, yaw);
                }
                s.Solid(m.x, m.y, part, 0.12f, 0.8f, yaw);
            }
        }

        static void Barrel(Scene s, float x, float z, string color, string band = "iron", float r = 0.3f, float h = 0.86f)
        {
            s.Drum(x, 0f, z, r, h, color);
            foreach (float y in new[] { 0.24f, 0.68f })
                s.Drum(x, h * y, z, r * 1.04f, 0.04f, band);
            s.Solid(x, z, r * 1.8f, r * 1.8f, h);
        }

        static void Hen(Scene s, float x, float z, float yaw, string color)
        {
            Vector2 head = CheckpointLayout.Turn(new Vector2(0f, -0.17f), yaw), tail = CheckpointLayout.Turn(new Vector2(0f, 0.17f), yaw), beak = CheckpointLayout.Turn(new Vector2(0f, -0.25f), yaw);
            s.Drum(x, 0f, z, 0.02f, 0.12f, "hazard", 4);
            s.Box(x, 0.1f, z, 0.2f, 0.18f, 0.3f, color, yaw);
            s.Box(x + head.x, 0.24f, z + head.y, 0.11f, 0.17f, 0.11f, color, yaw);
            s.Box(x + head.x, 0.41f, z + head.y, 0.03f, 0.05f, 0.09f, "red", yaw);
            s.Box(x + beak.x, 0.32f, z + beak.y, 0.04f, 0.03f, 0.05f, "hazard", yaw);
            s.Box(x + tail.x, 0.2f, z + tail.y, 0.05f, 0.2f, 0.1f, color, yaw);
        }

        static readonly Vector2 Pond = new Vector2(32.6f, -69.6f);

        // ----- the strip: the land from before the border -----

        static IEnumerable<Scene> OldLand()
        {
            yield return new Scene("old_orchard", Zone.PoppyStrip, 1f, 63f, "The orchard of the farm. It was cut in two by the wall, and it still blooms on the same day on both sides.", s =>
            {
                s.P("Far_Cherry_A", -4.4f, -9.6f, 40f);
                s.P("Far_Cherry_B", 4.2f, -3f, 150f);
                s.P("Far_Cherry_B", -3.4f, 0.6f, 250f);
                s.P("Far_Cherry_A", 4.6f, 7.4f, 310f);
                s.P("Far_Cherry_B", -2.6f, 9.8f, 100f);
                // somebody still prunes them, at night
                s.Bar(3.3f, 0f, -3.9f, 4f, 2.3f, -3.3f, 0.06f, "wood_l");
                s.Bar(3.8f, 0f, -4.3f, 4.4f, 2.3f, -3.7f, 0.06f, "wood_l");
                for (int i = 1; i < 6; i++)
                    s.Bar(3.3f + i * 0.12f, i * 0.38f, -3.9f + i * 0.1f, 3.8f + i * 0.1f, i * 0.38f, -4.3f + i * 0.1f, 0.05f, "wood_l");
                s.Drum(2.6f, 0f, -2.6f, 0.22f, 0.26f, "wood_l");
                s.Drum(2.6f, 0.22f, -2.6f, 0.19f, 0.08f, "poppy", 7);
                StoneWall(s, -4.4f, 4.4f, 1.4f, 5f, 0.7f);
            });
            yield return new Scene("bus_stop", Zone.PoppyStrip, 33.4f, 62.4f, "Line 7, every half hour, last stop Market Square. The timetable is behind glass and still in force.", s =>
            {
                foreach (float x in new[] { -1.7f, 1.7f })
                {
                    s.Box(x, 0f, 0.7f, 0.12f, 2.4f, 0.12f, "petrol");
                    s.Box(x, 0f, -0.6f, 0.12f, 2.2f, 0.12f, "petrol");
                    s.Box(x, 0.5f, 0.05f, 0.05f, 1.3f, 1.2f, "glass");
                }
                s.Box(0f, 0.3f, 0.72f, 3.3f, 1.8f, 0.08f, "mint");
                s.Box(0f, 2.36f, 0.05f, 3.9f, 0.1f, 1.9f, "petrol", 0f, -5f);
                s.Bench(0.3f, 0.4f, 2.2f, 0f, "wood_l");
                s.Box(-1.1f, 1f, 0.66f, 0.6f, 0.8f, 0.03f, "paper");
                for (int i = 0; i < 5; i++)
                    s.Box(-1.1f, 1.1f + i * 0.14f, 0.64f, 0.46f, 0.04f, 0.02f, i == 4 ? "poppy" : "steel_d");
                // the sign, and who still waits
                s.Pole(2.8f, -0.5f, 2.6f, "steel", 0.08f);
                s.Drum(2.8f, 2.3f, -0.55f, 0.36f, 0.06f, "hazard", 10, 90f);
                s.Box(2.8f, 2.5f, -0.6f, 0.26f, 0.06f, 0.03f, "black");
                s.Box(2.86f, 2.24f, -0.6f, 0.06f, 0.28f, 0.03f, "black", 0f, 0f, 20f);
                s.Case(0.9f, 0f, -0.2f, "leather", 8f, 0.6f, 0.44f, 0.2f);
                s.Teddy(0.6f, 0.44f, 0.4f, "canvas_d");
                s.Solid(0f, 0.4f, 3.6f, 0.9f, 2.4f);
                s.Solid(2.8f, -0.5f, 0.2f, 0.2f, 2.4f);
            });
            yield return new Scene("tractor", Zone.PoppyStrip, 20.4f, 19f, "The tractor stopped in the middle of the field on the day of the first fence. The key is still in it, the farmer meant to be right back.", s =>
            {
                Wheel(s, -0.75f, 0.9f, 0.72f, 0f, "rubber");
                Wheel(s, 0.75f, 0.9f, 0.72f, 0f, "rubber");
                Wheel(s, -0.6f, -1.3f, 0.42f, 0f, "rubber");
                Wheel(s, 0.6f, -1.3f, 0.42f, 0f, "rubber");
                s.Box(0f, 0.6f, -0.7f, 0.66f, 0.62f, 1.7f, "rust");
                s.Box(0f, 1.2f, -0.7f, 0.5f, 0.08f, 1.6f, "red");
                s.Box(0f, 0.62f, -1.57f, 0.5f, 0.5f, 0.06f, "steel_d");
                s.Box(0f, 0.5f, 0.7f, 0.9f, 0.4f, 1f, "rust");
                s.Box(0f, 0.95f, 0.95f, 0.5f, 0.1f, 0.46f, "leather");
                s.Box(0f, 1f, 1.16f, 0.5f, 0.4f, 0.06f, "leather", 0f, -10f);
                s.Bar(0f, 1.1f, 0.1f, 0f, 1.5f, 0.4f, 0.04f, "iron");
                s.Drum(0f, 1.46f, 0.4f, 0.2f, 0.03f, "iron", 9, 24f);
                s.Drum(0.2f, 1.26f, -1f, 0.05f, 0.8f, "iron", 6);
                // poppies grow through the engine
                foreach (Vector2 p in new[] { new Vector2(-0.2f, -0.9f), new Vector2(0.1f, -0.4f), new Vector2(-0.05f, -1.3f) })
                {
                    s.Box(p.x, 1.28f, p.y, 0.03f, 0.3f, 0.03f, "grass_d");
                    s.Drum(p.x, 1.56f, p.y, 0.09f, 0.08f, "poppy", 6);
                }
                s.Solid(0f, 0f, 1.7f, 3.4f, 1.4f);
            });
            yield return new Scene("phone_box", Zone.PoppyStrip, 20.4f, 29f, "A call box in the middle of nowhere. It rings every evening at six. Nobody has a coin, and nobody would know which side is calling.", s =>
            {
                s.Box(0f, 0f, 0f, 1.1f, 0.14f, 1.1f, "concrete");
                foreach (float x in new[] { -0.44f, 0.44f })
                    foreach (float z in new[] { -0.44f, 0.44f })
                        s.Box(x, 0.14f, z, 0.1f, 2.1f, 0.1f, "hazard");
                s.Box(0f, 2.2f, 0f, 1.1f, 0.24f, 1.1f, "hazard");
                s.Box(0f, 2.44f, 0f, 0.8f, 0.1f, 0.8f, "hazard");
                s.Box(0f, 0.14f, 0.44f, 0.8f, 2.06f, 0.04f, "glass");
                s.Box(0.44f, 0.14f, 0f, 0.04f, 2.06f, 0.8f, "glass");
                s.Box(-0.44f, 0.14f, 0f, 0.04f, 0.7f, 0.8f, "hazard");
                s.Box(0f, 1f, 0.34f, 0.44f, 0.6f, 0.16f, "steel_d");
                s.Box(0.02f, 1.3f, 0.24f, 0.3f, 0.08f, 0.08f, "black", 0f, 0f, 14f);
                // the receiver hangs
                s.Bar(-0.14f, 1.2f, 0.24f, -0.2f, 0.62f, 0.1f, 0.02f, "black");
                s.Box(-0.2f, 0.44f, 0.1f, 0.07f, 0.24f, 0.07f, "black", 20f);
                s.Solid(0f, 0f, 1.1f, 1.1f, 2.4f);
            });
            yield return new Scene("cold_frames", Zone.PoppyStrip, 4f, 30.4f, "Seedlings under old windows. The labels give the date of the first frost, the date of the last one, and a question mark.", s =>
            {
                string[] sprout = { "grass_l", "grass_d", "grass", "tent_g" };
                for (int i = 0; i < 4; i++)
                {
                    float x = -4.6f + i * 3f, z = i % 2 * 0.7f, yaw = i * 5f - 7f;
                    s.Box(x, 0f, z, 2.1f, 0.42f, 1.2f, "wood", yaw);
                    s.Box(x, 0.42f, z, 1.96f, 0.02f, 1.06f, "soil_d", yaw);
                    for (int k = 0; k < 8; k++)
                    {
                        Vector2 q = CheckpointLayout.Turn(new Vector2(-0.72f + k % 4 * 0.48f, k / 4 * 0.5f - 0.25f), yaw);
                        s.Drum(x + q.x, 0.43f, z + q.y, 0.07f, 0.1f + (k + i) % 3 * 0.04f, sprout[(k + i) % 4], 5);
                    }
                    if (i != 2)
                        s.Box(x, 0.66f, z + 0.12f, 2.1f, 0.03f, 1.16f, i == 1 ? "sky" : "glass", yaw, 14f);
                    s.Solid(x, z, 2.1f, 1.2f, 0.6f, yaw);
                }
                // the third window leans on its frame
                s.Box(1.4f, 0.02f, 1f, 1.9f, 1.1f, 0.05f, "glass", 3f, 22f);
                s.Drum(6.2f, 0f, 0.4f, 0.18f, 0.34f, "petrol_l");
            });
            yield return new Scene("the_well", Zone.PoppyStrip, 0.2f, -20.8f, "The well of the farm. Both armies drank from it, on different days, and both left a cup.", s =>
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2f;
                    s.Box(Mathf.Sin(a) * 0.85f, 0f, Mathf.Cos(a) * 0.85f, 0.56f, i % 3 == 0 ? 0.86f : 0.8f, 0.34f, i % 2 == 0 ? "concrete" : "canvas_d", a * Mathf.Rad2Deg);
                }
                s.Drum(0f, 0.3f, 0f, 0.72f, 0.05f, "petrol", 10);
                foreach (float x in new[] { -0.95f, 0.95f })
                    s.Box(x, 0f, 0f, 0.14f, 2.3f, 0.14f, "wood_d");
                s.Bar(-1f, 1.7f, 0f, 1f, 1.7f, 0f, 0.14f, "wood");
                s.Bar(1f, 1.7f, 0f, 1.22f, 1.7f, 0f, 0.05f, "iron");
                s.Bar(1.22f, 1.7f, 0f, 1.22f, 1.4f, 0.1f, 0.05f, "iron");
                s.Bar(0.1f, 1.7f, 0f, 0.1f, 1.1f, 0f, 0.03f, "canvas");
                s.Drum(0.1f, 0.84f, 0f, 0.16f, 0.28f, "wood_l");
                s.Box(0f, 2.36f, -0.42f, 2.4f, 0.07f, 1.05f, "rust", 0f, -32f);
                s.Box(0f, 2.36f, 0.42f, 2.4f, 0.07f, 1.05f, "rust", 0f, 32f);
                s.Cup(-0.5f, 0.86f, -0.7f, "olive");
                s.Cup(0.4f, 0.86f, -0.76f, "petrol_l");
                s.Solid(0f, 0f, 2.1f, 1.9f, 2f);
                StoneWall(s, -4.4f, 3.6f, 1.6f, 4.8f, 0.35f);
            });
            yield return new Scene("first_tower", Zone.PoppyStrip, 37.2f, -15.2f, "The very first watchtower, all of wood. It fell over in the first storm. The next one was built of concrete, and nobody asked why it had fallen this way.", s =>
            {
                // it lies along x, its cabin to the east
                foreach (float z in new[] { -0.8f, 0.8f })
                {
                    s.Bar(-4f, 0.14f, z * 1.2f, 1f, 0.16f, z, 0.18f, "wood_d");
                    s.Bar(-3.6f, 1.5f, z * 1.1f, 1f, 1.5f, z, 0.18f, "wood_d");
                    s.Bar(-3.4f, 0.2f, z * 1.15f, -1.2f, 1.45f, z, 0.1f, "wood");
                    s.Bar(-1.2f, 0.2f, z, 0.8f, 1.45f, z, 0.1f, "wood");
                }
                for (int i = 0; i < 4; i++)
                    s.Bar(-3.2f + i * 1.3f, 1.56f, -0.9f, -3.2f + i * 1.3f, 1.56f, 0.9f, 0.09f, "wood");
                s.Box(1.8f, 0f, 0f, 1.7f, 1.8f, 1.9f, "olive", 3f);
                s.Box(1.5f, 1.8f, 0f, 0.6f, 0.04f, 1.3f, "black", 3f);
                s.Box(2.75f, 0.05f, 0f, 0.12f, 2f, 2.3f, "wood_d", 3f, 0f, 6f);
                s.Drum(0.6f, 0f, -1.7f, 0.2f, 0.36f, "steel", 8, 80f);
                s.Solid(-1.4f, 0f, 4.8f, 2f, 1.6f);
                s.Solid(1.8f, 0f, 2f, 2f, 1.9f);
            });
            yield return new Scene("the_door", Zone.PoppyStrip, 2.4f, -32.8f, "All that is left of the neighbour's house is the front door. It is locked, and everybody walks around it, out of politeness.", s =>
            {
                foreach (float x in new[] { -0.56f, 0.56f })
                    s.Box(x, 0f, 0f, 0.16f, 2.2f, 0.2f, "white");
                s.Box(0f, 2.2f, 0f, 1.4f, 0.18f, 0.26f, "white");
                s.Box(0f, 0.08f, 0f, 0.98f, 2.12f, 0.08f, "petrol");
                foreach (float y in new[] { 0.3f, 1.2f })
                    s.Box(0f, y, -0.05f, 0.7f, 0.7f, 0.03f, "petrol_l");
                s.Drum(0.36f, 1.02f, -0.08f, 0.04f, 0.08f, "brass", 6);
                s.Box(0f, 0f, -0.6f, 1.6f, 0.16f, 1f, "concrete");
                s.Box(0f, 0.16f, -0.6f, 0.9f, 0.02f, 0.5f, "wood");
                s.Box(-0.95f, 0f, 0.1f, 0.5f, 0.7f, 0.4f, "rust");
                s.Box(1.1f, 0f, 0.1f, 0.8f, 0.42f, 0.4f, "rust");
                s.Flowers(0.62f, 0.16f, -0.7f, "white", "coral");
                s.Solid(0f, 0f, 2.6f, 0.4f, 2.2f);
            });
            yield return new Scene("propeller", Zone.PoppyStrip, 16f, -34.2f, "The propeller came down two fields further. It stands as if somebody had planted it, and a wren lives in the hub.", s =>
            {
                s.Box(0f, 0f, 0f, 0.36f, 1.5f, 0.09f, "steel", 24f, 0f, 12f);
                s.Box(-0.26f, 1.4f, 0f, 0.36f, 1.4f, 0.09f, "steel", -14f, 0f, 12f);
                s.Drum(-0.16f, 1.2f, 0f, 0.26f, 0.46f, "red", 8, 90f);
                s.Drum(-0.16f, 1.28f, -0.34f, 0.15f, 0.3f, "red", 7, 90f);
                s.Box(0.02f, 0f, 0f, 1.4f, 0.16f, 1f, "soil", 30f);
                for (int i = 0; i < 6; i++)
                    s.Box(Mathf.Sin(i * 2.2f) * 1.4f, 0.012f, Mathf.Cos(i * 2.2f) * 1.1f, 0.24f, 0.012f, 0.16f, i % 3 == 0 ? "sky" : "paper", i * 47f);
                s.Solid(-0.1f, 0f, 0.9f, 0.6f, 2f);
            });
            yield return new Scene("last_stove", Zone.River, 45.8f, -36.8f, "Four walls and a roof went, the stove stayed. The kettle is on it, as if she had only gone to the well.", s =>
            {
                s.Box(0f, 0f, 0f, 3.4f, 0.1f, 2.6f, "rust", 4f);
                s.Box(-0.5f, 0.1f, 0.5f, 1.5f, 0.86f, 0.8f, "iron", 4f);
                s.Box(-0.5f, 0.96f, 0.5f, 1.6f, 0.06f, 0.9f, "steel", 4f);
                foreach (float x in new[] { -0.86f, -0.16f })
                    s.Box(x, 0.34f, 0.08f, 0.5f, 0.4f, 0.04f, "black", 4f);
                s.Drum(-0.2f, 1.02f, 0.5f, 0.15f, 0.2f, "tent_b", 8);
                s.Box(0.85f, 0.1f, 0.7f, 0.9f, 2.7f, 0.8f, "rust", 4f);
                s.Box(0.85f, 2.8f, 0.7f, 1.06f, 0.14f, 0.96f, "concrete", 4f);
                s.Box(-1.5f, 0.1f, 0.9f, 0.24f, 0.7f, 1f, "white", 4f);
                s.Chair(-0.7f, -0.75f, 24f, "wood");
                s.Solid(0f, 0.55f, 2.8f, 0.9f, 1.6f, 4f);
            });
            yield return new Scene("village_swing", Zone.PoppyStrip, 2.6f, 45.6f, "The playground of a village that is no longer on any map. One end of the seesaw is still up, somebody has just got off.", s =>
            {
                foreach (float x in new[] { -1.5f, 1.5f })
                {
                    s.Bar(x, 0f, 0.5f, x, 2.2f, 1.2f, 0.09f, "rust");
                    s.Bar(x, 0f, 1.9f, x, 2.2f, 1.2f, 0.09f, "rust");
                }
                s.Bar(-1.6f, 2.2f, 1.2f, 1.6f, 2.2f, 1.2f, 0.09f, "rust");
                foreach (float x in new[] { -0.95f, -0.5f })
                    s.Bar(x, 2.2f, 1.2f, x, 0.5f, 1.2f, 0.025f, "iron");
                s.Box(-0.72f, 0.46f, 1.2f, 0.56f, 0.05f, 0.24f, "wood");
                // the second one hangs on one chain
                s.Bar(0.5f, 2.2f, 1.2f, 0.5f, 0.6f, 1.2f, 0.025f, "iron");
                s.Box(0.62f, 0.12f, 1.2f, 0.05f, 0.54f, 0.24f, "wood", 0f, 0f, 14f);
                s.Solid(0f, 1.2f, 3.2f, 1.4f, 2f);
                s.Bar(-1.6f, 0.16f, -1.7f, 1.6f, 0.92f, -1.3f, 0.2f, "tent_o");
                s.Drum(0f, 0f, -1.5f, 0.16f, 0.5f, "concrete", 7);
                s.Solid(0f, -1.5f, 3.1f, 0.4f, 0.6f, -7f);
            });
            yield return new Scene("milk_ramp", Zone.PoppyStrip, 15f, -58.6f, "The dairy lorry came at six every morning. On the day it did not come, they left the cans out, to be polite.", s =>
            {
                s.Box(0f, 0.62f, 0f, 2.6f, 0.1f, 1.2f, "wood_l", 14f);
                foreach (int a in new[] { -1, 1 })
                {
                    Vector2 q = CheckpointLayout.Turn(new Vector2(a * 0.95f, 0f), 14f);
                    s.Box(q.x, 0f, q.y, 0.34f, 0.62f, 1f, "concrete", 14f);
                }
                for (int i = 0; i < 4; i++)
                {
                    Vector2 q = CheckpointLayout.Turn(new Vector2(-0.9f + i * 0.56f, i % 2 * 0.24f - 0.1f), 14f);
                    s.Drum(q.x, 0.72f, q.y, 0.2f, 0.5f, i == 2 ? "rust" : "steel", 8);
                    s.Drum(q.x, 1.22f, q.y, 0.12f, 0.14f, "iron", 8);
                }
                s.Drum(1.8f, 0f, -0.7f, 0.2f, 0.5f, "steel", 8);
                s.Solid(0f, 0f, 2.6f, 1.2f, 1.2f, 14f);
            });
            yield return new Scene("the_piano", Zone.PoppyStrip, 10.4f, -23.6f, "It was too heavy for the last lorry. When the wind is right it plays one note, always the same one.", s =>
            {
                s.Box(0f, 0f, 0f, 1.6f, 1.24f, 0.55f, "wood_d", 192f);
                Vector2 Q(float x, float z) => CheckpointLayout.Turn(new Vector2(x, z), 192f);
                Vector2 keys = Q(0f, 0.42f), lid = Q(0f, 0.3f), sheet = Q(-0.2f, 0.33f), stool = Q(0.1f, 1.15f);
                s.Box(keys.x, 0.66f, keys.y, 1.5f, 0.08f, 0.34f, "wood_d", 192f);
                s.Box(keys.x, 0.74f, keys.y, 1.34f, 0.025f, 0.2f, "white", 192f);
                for (int i = 0; i < 9; i++)
                {
                    Vector2 k = Q(-0.58f + i * 0.145f, 0.37f);
                    s.Box(k.x, 0.765f, k.y, 0.05f, 0.02f, 0.11f, "black", 192f);
                }
                s.Box(lid.x, 1.24f, lid.y - 0.2f, 1.7f, 0.05f, 0.66f, "wood", 192f);
                s.Box(sheet.x, 0.86f, sheet.y, 0.4f, 0.28f, 0.02f, "paper", 192f);
                s.Stool(stool.x, stool.y, "poppy");
                s.Flowers(0.4f, 1.29f, 0.05f, "blossom", "hazard");
                s.Solid(0f, 0f, 1.7f, 0.9f, 1.3f, 192f);
            });
            yield return new Scene("the_bed", Zone.PoppyStrip, 18.6f, -26.6f, "An iron bed, made, in the middle of a field. The poppies have come up through the springs and nobody has the heart.", s =>
            {
                foreach (float z in new[] { -1f, 1f })
                {
                    float high = z > 0f ? 1.15f : 0.8f;
                    Vector2 a = CheckpointLayout.Turn(new Vector2(-0.55f, z), 340f), b = CheckpointLayout.Turn(new Vector2(0.55f, z), 340f);
                    s.Bar(a.x, 0f, a.y, a.x, high, a.y, 0.06f, "iron");
                    s.Bar(b.x, 0f, b.y, b.x, high, b.y, 0.06f, "iron");
                    s.Bar(a.x, high, a.y, b.x, high, b.y, 0.05f, "iron");
                    s.Bar(a.x, high - 0.3f, a.y, b.x, high - 0.3f, b.y, 0.03f, "brass");
                }
                s.Box(0f, 0.36f, 0f, 1.06f, 0.18f, 1.9f, "canvas", 340f);
                Vector2 quilt = CheckpointLayout.Turn(new Vector2(0f, -0.3f), 340f), pillow = CheckpointLayout.Turn(new Vector2(0f, 0.7f), 340f);
                s.Box(quilt.x, 0.54f, quilt.y, 1.12f, 0.08f, 1.24f, "petrol", 340f);
                s.Box(pillow.x, 0.54f, pillow.y, 0.7f, 0.12f, 0.36f, "white", 334f);
                s.Flowers(0.2f, 0.6f, -0.4f, "poppy", "poppy");
                s.Solid(0f, 0f, 1.1f, 2f, 0.7f, 340f);
            });
            yield return new Scene("ferry_bell", Zone.River, 47.2f, -27.4f, "Ring twice for the ferry. The rope is worn through where every hand held it, and the ferry lies on the other side.", s =>
            {
                foreach (float x in new[] { -0.55f, 0.55f })
                    s.Box(x, 0f, 0f, 0.14f, 2.3f, 0.14f, "wood_d");
                s.Box(0f, 2.3f, 0f, 1.5f, 0.12f, 0.2f, "wood_d");
                s.Box(-0.4f, 2.46f, 0f, 0.95f, 0.05f, 0.7f, "petrol", 0f, 0f, 26f);
                s.Box(0.4f, 2.46f, 0f, 0.95f, 0.05f, 0.7f, "petrol", 0f, 0f, -26f);
                s.Drum(0f, 1.9f, 0f, 0.22f, 0.14f, "brass", 9);
                s.Drum(0f, 2.04f, 0f, 0.14f, 0.2f, "brass", 9);
                s.Bar(0f, 1.9f, 0f, 0.1f, 1.05f, -0.06f, 0.03f, "canvas");
                s.Board(1.7f, 0.1f, 0f, 1.1f, 0.6f, "wood_l", "black", "poppy");
                s.Solid(0f, 0f, 1.3f, 0.3f, 2.3f);
            });
            yield return new Scene("the_easel", Zone.FarSide, 71.4f, 38.2f, "She paints the other bank every day and leaves out the wall. Twelve pictures so far, and it is getting easier.", s =>
            {
                s.Bar(-0.45f, 0f, 0.1f, -0.06f, 1.9f, 0.4f, 0.05f, "wood");
                s.Bar(0.45f, 0f, 0.1f, 0.06f, 1.9f, 0.4f, 0.05f, "wood");
                s.Bar(0f, 0f, 1f, 0f, 1.8f, 0.42f, 0.05f, "wood");
                s.Box(0f, 0.86f, 0.18f, 1.1f, 0.05f, 0.12f, "wood_l");
                s.Box(0f, 0.92f, 0.22f, 1f, 0.72f, 0.03f, "white", 0f, 9f);
                s.Box(0f, 1.28f, 0.215f, 0.92f, 0.3f, 0.03f, "sky", 0f, 9f);
                s.Box(0f, 0.97f, 0.165f, 0.92f, 0.2f, 0.03f, "grass", 0f, 9f);
                s.Stool(0.1f, -0.8f, "coral");
                s.Box(1.2f, 0f, -0.2f, 0.5f, 0.3f, 0.34f, "wood", 18f);
                string[] tubes = { "poppy", "hazard", "petrol", "white", "blossom" };
                for (int i = 0; i < tubes.Length; i++)
                    s.Drum(1.02f + i * 0.09f, 0.3f, -0.24f + i % 2 * 0.1f, 0.03f, 0.1f, tubes[i], 6);
                s.Solid(0f, 0.4f, 1.1f, 0.9f, 1.8f);
            });
            yield return new Scene("wayside_cross", Zone.PoppyStrip, 1.6f, -55.4f, "The shrine at the old crossroads. The candle is new. It has been new every night for eleven weeks.", s =>
            {
                s.Box(0f, 0f, 0f, 1.5f, 0.24f, 1.3f, "concrete");
                s.Box(0f, 0.24f, 0.1f, 1f, 1.5f, 0.8f, "white");
                s.Box(0f, 0.86f, -0.32f, 0.6f, 0.7f, 0.06f, "petrol");
                s.Drum(0f, 0.86f, -0.36f, 0.1f, 0.26f, "sky", 6);
                s.Drum(0f, 1.12f, -0.36f, 0.06f, 0.1f, "cream", 6);
                s.Box(-0.3f, 1.8f, 0.1f, 0.8f, 0.08f, 1.1f, "coral", 0f, 0f, 34f);
                s.Box(0.3f, 1.8f, 0.1f, 0.8f, 0.08f, 1.1f, "coral", 0f, 0f, -34f);
                s.Box(0f, 2.1f, 0.1f, 0.06f, 0.5f, 0.06f, "iron");
                s.Box(0f, 2.36f, 0.1f, 0.3f, 0.06f, 0.06f, "iron");
                s.Drum(0.3f, 0.24f, -0.46f, 0.04f, 0.16f, "white", 6);
                s.Flowers(-0.5f, 0.24f, -0.45f, "poppy", "brass");
                s.Solid(0f, 0f, 1.5f, 1.3f, 2f);
                s.Bench(2f, 0.2f, 1.5f, 80f);
                s.Solid(2f, 0.2f, 1.5f, 0.35f, 0.44f, 80f);
            });
            yield return new Scene("hay_wagon", Zone.PoppyStrip, 22.6f, -57.4f, "The harvest of the last summer, loaded and tied. The horse was let go, it is said to live well on the other side.", s =>
            {
                foreach (float x in new[] { -1.3f, 1.3f })
                    foreach (float z in new[] { -0.95f, 0.95f })
                        Wheel(s, x, z, 0.52f, 90f);
                s.Box(0f, 0.72f, 0f, 4f, 0.12f, 1.7f, "wood");
                foreach (float z in new[] { -0.86f, 0.86f })
                    s.Box(0f, 0.84f, z, 4f, 0.3f, 0.06f, "wood_l");
                s.Bar(-2f, 0.66f, 0f, -4f, 0.1f, 0.3f, 0.12f, "wood_d");
                for (int i = 0; i < 3; i++)
                    foreach (float z in new[] { -0.42f, 0.42f })
                        HayBale(s, -1.2f + i * 1.2f, 0.85f, z, i * 4f - 4f, false);
                HayBale(s, -0.5f, 1.35f, -0.1f, 6f, false);
                HayBale(s, 0.8f, 1.35f, 0.1f, 94f, false);
                HayBale(s, 3.2f, 0f, -1.4f, 30f);
                s.Bar(2.3f, 0f, 1.1f, 1.7f, 1.7f, 0.9f, 0.05f, "wood_l");
                s.Solid(0f, 0f, 4f, 2f, 1.8f);
            });
            yield return new Scene("field_walls", Zone.PoppyStrip, 35f, -56f, "Whose field ended where was settled a hundred years ago, with stones. No border since has been as low, or held as long.", s =>
            {
                StoneWall(s, -4.6f, 1.6f, 2.4f, 2f, 0.6f);
                StoneWall(s, 0.8f, -6.4f, 5.2f, -5f);
                StoneWall(s, 3.4f, 105f, 3.4f, 110f, 0.4f);
                StoneWall(s, 0.4f, 126.6f, 1.6f, 130.4f);
            });
            yield return new Scene("duck_pond", Zone.PoppyStrip, Pond.x, Pond.y, "The village pond. The ducks have a house, a jetty and no nationality.", s =>
            {
                s.Drum(0f, 0f, 0f, 3.5f, 0.02f, "grass_d", 16);
                s.Drum(0f, 0.02f, 0f, 3.1f, 0.012f, "petrol_l", 16, 0f, 11f);
                s.Drum(0.5f, 0.032f, 0.3f, 2.1f, 0.01f, "sky", 14, 0f, 5f);
                for (int i = 0; i < 22; i++)
                {
                    float a = i * 0.29f + i / 11 * 1.4f, r = 3.05f + i % 3 * 0.16f, h = 0.7f + i % 4 * 0.18f;
                    s.Box(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r, 0.035f, h, 0.035f, "grass", i * 40f, i % 5 * 3f - 6f);
                    if (i % 2 == 0)
                        s.Drum(Mathf.Sin(a) * r, h - 0.05f, Mathf.Cos(a) * r, 0.04f, 0.22f, "wood_d", 5);
                }
                // the house on its island
                s.Drum(0.6f, 0f, 0.9f, 0.9f, 0.14f, "grass", 9);
                s.Box(0.6f, 0.14f, 0.9f, 0.9f, 0.6f, 0.8f, "white", 14f);
                s.Box(0.5f, 0.2f, 0.52f, 0.26f, 0.34f, 0.06f, "black", 14f);
                s.Box(0.38f, 0.8f, 0.95f, 0.66f, 0.06f, 1f, "red", 14f, 0f, 34f);
                s.Box(0.84f, 0.8f, 0.84f, 0.66f, 0.06f, 1f, "red", 14f, 0f, -34f);
                s.Solid(0.6f, 0.9f, 1.3f, 1.2f, 1f);
                foreach (Vector3 d in new[] { new Vector3(-1.2f, -0.6f, 30f), new Vector3(-0.8f, -1f, 50f), new Vector3(1.6f, -0.9f, 200f) })
                {
                    Vector2 head = CheckpointLayout.Turn(new Vector2(0f, -0.16f), d.z);
                    s.Box(d.x, 0.04f, d.y, 0.2f, 0.14f, 0.34f, "wood", d.z);
                    s.Box(d.x + head.x, 0.16f, d.y + head.y, 0.11f, 0.15f, 0.12f, "green", d.z);
                    s.Box(d.x + head.x * 1.7f, 0.2f, d.y + head.y * 1.7f, 0.06f, 0.03f, 0.08f, "hazard", d.z);
                }
                for (int i = 0; i < 6; i++)
                    s.Box(-3.6f + i * 0.32f, 0.24f, -0.2f, 0.28f, 0.05f, 0.9f, i % 2 == 0 ? "wood" : "wood_l");
                foreach (float x in new[] { -3.6f, -2f })
                    foreach (float z in new[] { -0.6f, 0.2f })
                        s.Box(x, 0f, z, 0.09f, 0.5f, 0.09f, "wood_d");
                s.Solid(-2.8f, -0.2f, 1.9f, 0.9f, 0.4f);
            });
            yield return new Scene("scarecrow_family", Zone.PoppyStrip, 24.6f, -75f, "Father, mother, three children. The soldiers saluted them for a week before anybody noticed.", s =>
            {
                string[] coat = { "cloth_b", "cloth_r", "hazard", "mint", "blossom" }, hat = { "wood_d", "cream", "red", "petrol", "white" };
                float[] at = { -1.6f, -0.6f, 0.3f, 1f, 1.6f }, size = { 1f, 0.92f, 0.7f, 0.58f, 0.46f };
                for (int i = 0; i < 5; i++)
                {
                    float x = at[i], k = size[i], z = i % 2 * 0.24f;
                    s.Box(x, 0f, z, 0.07f, 1.7f * k, 0.07f, "wood");
                    s.Bar(x - 0.7f * k, 1.3f * k, z, x + 0.7f * k, 1.3f * k, z, 0.06f, "wood");
                    s.Box(x, 0.66f * k, z, 0.5f * k, 0.72f * k, 0.2f * k, coat[i]);
                    s.Box(x, 1.2f * k, z, 1.16f * k, 0.18f * k, 0.18f * k, coat[i]);
                    s.Drum(x, 1.46f * k, z, 0.15f * k, 0.28f * k, "canvas", 7);
                    s.Drum(x, 1.7f * k, z, 0.26f * k, 0.03f, hat[i], 8);
                    s.Drum(x, 1.72f * k, z, 0.15f * k, 0.14f * k, hat[i], 7);
                }
                s.Solid(-0.1f, 0.1f, 3.8f, 0.5f, 1.6f);
            });
            yield return new Scene("haystacks", Zone.PoppyStrip, 17.4f, -72.6f, "Three haystacks. In one of them somebody has lived for a while, and he had good taste in books.", s =>
            {
                void Stack(float x, float z, float k)
                {
                    s.Drum(x, 0f, z, 1.2f * k, 0.8f * k, "hazard", 9, 0f, x * 20f);
                    s.Drum(x, 0.8f * k, z, 1f * k, 0.6f * k, "wood_l", 9, 0f, x * 31f);
                    s.Drum(x, 1.4f * k, z, 0.62f * k, 0.5f * k, "hazard", 8);
                    s.Drum(x, 1.9f * k, z, 0.24f * k, 0.36f * k, "wood_l", 6);
                    s.Solid(x, z, 2f * k, 2f * k, 1.8f * k);
                }
                Stack(-3f, 1.2f, 1.1f);
                Stack(6.6f, 1f, 0.9f);
                Stack(-2.6f, -3.6f, 0.8f);
                s.Box(-2.2f, 0.004f, -0.2f, 0.9f, 0.03f, 0.6f, "cloth_b", 12f);
                s.Book(-2.4f, 0.034f, -0.2f, "red", 20f);
                s.Book(-2f, 0.034f, -0.1f, "petrol_l", 70f);
            });
        }

        // the western bank between the patrol path and the water
        static IEnumerable<Scene> WestBank()
        {
            yield return new Scene("upturned_boats", Zone.River, 47.4f, 60f, "Three boats, upside down for the winter. That was three winters ago.", s =>
            {
                Boat(s, 0f, 0f, 84f, "sky", "white");
                Boat(s, 0.2f, 5.2f, 100f, "poppy", "cream");
                Boat(s, -0.2f, -9.4f, 78f, "mint", "wood_d");
                s.Bar(-1f, 0f, 1.4f, -0.4f, 0.9f, 0.6f, 0.05f, "wood_l");
                s.Drum(0.9f, 0f, -2.6f, 0.17f, 0.34f, "steel");
                s.Drum(0.9f, 0.32f, -2.6f, 0.14f, 0.03f, "sky", 7);
            });
            yield return new Scene("eel_smoker", Zone.River, 47.2f, 34f, "The smoke tells the other bank what there is for supper. On Fridays it answers.", s =>
            {
                Barrel(s, 0f, 0f, "rust", "iron", 0.42f, 1.3f);
                s.Drum(0f, 1.3f, 0f, 0.5f, 0.08f, "iron", 9);
                s.Drum(0.1f, 1.38f, 0f, 0.08f, 0.5f, "iron", 6);
                for (int i = 0; i < 5; i++)
                    s.Bar(1.1f, 0.12f + i % 2 * 0.2f, -0.7f + i * 0.34f, 1.6f, 0.12f + i % 2 * 0.2f, -0.72f + i * 0.34f, 0.18f, i % 2 == 0 ? "wood" : "wood_d");
                s.Table(-0.1f, -1.7f, 1.4f, 0.7f, "wood", 6f, 0.8f);
                for (int i = 0; i < 4; i++)
                    s.Box(-0.5f + i * 0.28f, 0.8f, -1.7f, 0.07f, 0.05f, 0.44f, "steel", i * 9f - 10f);
                s.Stool(-0.6f, 0.9f, "tent_b");
            });
            yield return new Scene("the_willow", Zone.River, 47.4f, -17.6f, "Under this willow three treaties were drawn up, all of them by children, and all of them were kept.", s =>
            {
                s.Drum(0f, 0f, 0f, 0.42f, 1.5f, "wood_d", 7);
                s.Bar(0f, 1.3f, 0f, -0.5f, 2.9f, 0.3f, 0.36f, "wood_d");
                s.Bar(0f, 1.3f, 0f, 0.6f, 3f, -0.3f, 0.3f, "wood_d");
                s.Drum(0f, 2.8f, 0f, 1.5f, 0.7f, "grass", 9);
                s.Drum(0f, 3.5f, 0f, 1f, 0.5f, "grass_l", 8);
                for (int i = 0; i < 18; i++)
                {
                    float a = i / 18f * Mathf.PI * 2f, r = 1.45f + i % 3 * 0.16f, h = 1.2f + i * 7 % 5 * 0.24f;
                    s.Box(Mathf.Sin(a) * r, 3.1f - h, Mathf.Cos(a) * r, 0.34f, h, 0.07f, i % 2 == 0 ? "grass_l" : "grass", a * Mathf.Rad2Deg);
                }
                s.Solid(0f, 0f, 0.8f, 0.8f, 3f);
                s.Bench(-0.6f, 2.6f, 1.6f, 90f, "mint");
                s.Solid(-0.6f, 2.6f, 1.6f, 0.35f, 0.44f, 90f);
            });
            yield return new Scene("driftwood", Zone.River, 47.2f, -66f, "What the river brings: planks, a door, once a whole piano stool. It is sorted by the ferryman, he is waiting for a roof.", s =>
            {
                for (int i = 0; i < 6; i++)
                    s.Bar(-0.7f + i % 3 * 0.5f, 0.16f + i / 3 * 0.3f, -1.9f + i * 0.08f, -0.6f + i % 3 * 0.5f, 0.16f + i / 3 * 0.3f, 1.8f - i * 0.12f, 0.28f, i % 2 == 0 ? "wood" : "canvas_d");
                s.Solid(-0.15f, 0f, 1.6f, 3.8f, 0.7f);
                s.Box(1f, 0f, 2.2f, 0.9f, 1.9f, 0.08f, "petrol_l", 70f, 16f);
                s.Drum(-0.4f, 0f, 2.9f, 0.18f, 0.44f, "leather", 8);
                s.Bar(0.2f, 0f, -3f, 0.4f, 1.6f, -3.1f, 0.06f, "wood_l");
                s.P("Strip_Grass_A", -0.6f, -5.4f, 30f);
            });
            yield return new Scene("bank_goal", Zone.River, 46.6f, -9.4f, "Half a football pitch. The other half was on the other bank, and every goal of theirs was an international one.", s =>
            {
                foreach (float x in new[] { -1.2f, 1.2f })
                    s.Pole(x, 0f, 1.7f, "white", 0.09f);
                s.Bar(-1.2f, 1.7f, 0f, 1.2f, 1.7f, 0f, 0.09f, "white");
                for (int i = 0; i < 6; i++)
                    s.Bar(-1.1f + i * 0.44f, 1.66f, 0.04f, -1.1f + i * 0.44f, 0.04f, 0.8f, 0.02f, "cloth_w");
                foreach (float y in new[] { 0.5f, 1f })
                    s.Bar(-1.15f, y, 0.55f - y * 0.3f, 1.15f, y, 0.55f - y * 0.3f, 0.02f, "cloth_w");
                s.Ball(0.5f, 0f, -0.9f, 0.13f, "hazard", "black");
                s.Solid(0f, 0.3f, 2.5f, 0.8f, 1.7f);
            });
        }

        // ----- the village: the fair, and what belongs before a front door -----

        static IEnumerable<Scene> Fair()
        {
            yield return new Scene("popcorn", Zone.FarSide, 78.8f, 37.4f, "Popcorn. The machine was tested every Sunday for three years, and the village cannot stand it any more.", s =>
            {
                s.Box(0f, 0.5f, 0f, 1.5f, 0.6f, 0.9f, "poppy");
                s.Box(0f, 1.1f, 0f, 1.6f, 0.06f, 1f, "white");
                s.Box(0f, 1.16f, 0f, 1.1f, 0.34f, 0.6f, "cream");
                foreach (float x in new[] { -0.7f, 0.7f })
                    foreach (float z in new[] { -0.42f, 0.42f })
                        s.Box(x, 1.16f, z, 0.05f, 0.96f, 0.05f, "brass");
                for (int i = 0; i < 6; i++)
                    s.Box(-0.8f + i * 0.32f, 2.1f, 0f, 0.32f, 0.08f, 1.3f, i % 2 == 0 ? "poppy" : "white");
                Wheel(s, -0.5f, -0.5f, 0.36f, 90f, "brass");
                Wheel(s, -0.5f, 0.5f, 0.36f, 90f, "brass");
                s.Box(0.6f, 0f, 0f, 0.07f, 0.5f, 0.6f, "wood_d");
                for (int i = 0; i < 5; i++)
                    s.Box(-0.5f + i * 0.2f, 1.16f, -0.42f, 0.13f, 0.2f, 0.1f, i % 2 == 0 ? "white" : "poppy");
                s.Solid(0f, 0f, 1.6f, 1.1f, 2f);
            });
            yield return new Scene("photo_wall", Zone.ZeroPlaza, 87.4f, 28.6f, "Put your face through the hole: astronaut, bride, bear. The village has photographs of all of itself.", s =>
            {
                string[] body = { "white", "blossom", "leather" };
                for (int i = 0; i < 3; i++)
                {
                    float x = -1.1f + i * 1.1f;
                    s.Box(x, 0f, 0f, 1.08f, 1.3f, 0.1f, "sky");
                    s.Box(x, 1.72f, 0f, 1.08f, 0.36f, 0.1f, "sky");
                    foreach (float a in new[] { -0.4f, 0.4f })
                        s.Box(x + a, 1.3f, 0f, 0.28f, 0.42f, 0.1f, "sky");
                    s.Box(x, 0.16f, -0.07f, i == 1 ? 0.8f : 0.6f, 0.6f, 0.04f, body[i]);
                    s.Box(x, 0.7f, -0.07f, 0.46f, 0.56f, 0.04f, body[i]);
                    s.Box(x + 0.3f, 0.8f, -0.075f, 0.14f, 0.5f, 0.04f, i == 0 ? "steel" : body[i], 0f, 0f, 24f);
                    s.Bar(x, 1.7f, 0.1f, x, 0.02f, 0.9f, 0.07f, "wood_d");
                }
                s.Drum(0f, 1f, -0.12f, 0.07f, 0.06f, "poppy", 6);
                s.Bar(0.2f, 0f, -3f, 0f, 1.2f, -2.8f, 0.04f, "wood_d");
                s.Bar(-0.3f, 0f, -2.9f, 0f, 1.2f, -2.8f, 0.04f, "wood_d");
                s.Bar(0f, 0f, -2.5f, 0f, 1.2f, -2.8f, 0.04f, "wood_d");
                s.Box(0f, 1.2f, -2.8f, 0.34f, 0.28f, 0.3f, "black");
                s.Solid(0f, 0.2f, 3.4f, 0.6f, 2f);
            });
            yield return new Scene("news_stand", Zone.ZeroPlaza, 95.4f, 24.6f, "The paper of tomorrow. It has been printed every day with the same front page: THEY ARE HERE.", s =>
            {
                s.Box(0f, 0f, 0.3f, 2.4f, 1.1f, 1f, "green");
                s.Box(0f, 1.1f, 0.3f, 2.5f, 0.06f, 1.3f, "wood_l");
                s.Box(0f, 1.16f, 0.76f, 2.4f, 1f, 0.08f, "green");
                foreach (float x in new[] { -1.16f, 1.16f })
                    s.Box(x, 1.16f, 0.3f, 0.08f, 1f, 1f, "green");
                s.Box(0f, 2.16f, 0.1f, 2.9f, 0.1f, 1.8f, "poppy", 0f, -6f);
                for (int i = 0; i < 5; i++)
                {
                    s.Box(-0.95f + i * 0.47f, 1.16f, -0.05f, 0.36f, 0.08f + i % 3 * 0.07f, 0.46f, "paper", i * 3f - 6f);
                    s.Box(-0.95f + i * 0.47f, 1.5f, 0.7f, 0.36f, 0.5f, 0.04f, new[] { "sky", "coral", "hazard", "mint", "blossom" }[i]);
                }
                s.Board(1.9f, -0.7f, -14f, 0.7f, 0.5f, "white", "black", "black", "poppy");
                s.Solid(0f, 0.3f, 2.5f, 1.2f, 2.2f);
            });
            yield return new Scene("maypole", Zone.ZeroPlaza, 107.6f, 22.8f, "The maypole has twelve ribbons and the village only eleven children. They are keeping one free.", s =>
            {
                s.Drum(0f, 0f, 0f, 0.8f, 0.2f, "wood", 10);
                s.Drum(0f, 0.2f, 0f, 0.13f, 5.6f, "white", 8);
                for (int i = 0; i < 7; i++)
                    s.Box(0f, 0.7f + i * 0.7f, 0f, 0.27f, 0.16f, 0.27f, i % 2 == 0 ? "poppy" : "sky", i * 25f);
                s.Drum(0f, 5.2f, 0f, 0.9f, 0.16f, "grass_d", 12);
                string[] ribbon = { "poppy", "white", "sky", "hazard", "blossom", "mint" };
                for (int i = 0; i < 12; i++)
                {
                    float a = i / 12f * Mathf.PI * 2f, far = i == 5 ? 0.3f : 2.3f;
                    s.Bar(Mathf.Sin(a) * 0.85f, 5.2f, Mathf.Cos(a) * 0.85f, Mathf.Sin(a) * far, i == 5 ? 0.5f : 0.3f, Mathf.Cos(a) * far, 0.05f, ribbon[i % 6]);
                    if (i != 5)
                        s.Drum(Mathf.Sin(a) * 2.3f, 0f, Mathf.Cos(a) * 2.3f, 0.09f, 0.3f, "wood_l", 6);
                    s.Box(Mathf.Sin(a) * 0.88f, 5.18f, Mathf.Cos(a) * 0.88f, 0.16f, 0.2f, 0.16f, i % 2 == 0 ? "blossom" : "poppy", i * 30f);
                }
                s.Solid(0f, 0f, 1.2f, 1.2f, 5f);
            });
            yield return new Scene("bread_cart", Zone.FarSide, 89f, -20.2f, "Four hundred rolls, every morning. What is left over in the evening goes to the river, which is why the ducks are on our side.", s =>
            {
                s.Box(0f, 0.5f, 0f, 1.6f, 0.34f, 0.9f, "wood_l");
                Wheel(s, 0f, -0.52f, 0.42f, 90f);
                Wheel(s, 0f, 0.52f, 0.42f, 90f);
                s.Bar(-0.8f, 0.6f, -0.3f, -1.7f, 0.9f, -0.3f, 0.05f, "wood");
                s.Bar(-0.8f, 0.6f, 0.3f, -1.7f, 0.9f, 0.3f, 0.05f, "wood");
                s.Box(0.7f, 0f, 0f, 0.07f, 0.5f, 0.07f, "wood_d");
                for (int i = 0; i < 12; i++)
                    s.Box(-0.6f + i % 4 * 0.4f, 0.84f + i / 8 * 0.1f, -0.28f + i / 4 % 2 * 0.4f, 0.32f, 0.13f, 0.2f, i % 3 == 0 ? "wood" : "wood_l", i * 23f % 40f - 20f);
                s.Solid(0f, 0f, 1.7f, 1.2f, 1f);
            });
            yield return new Scene("front_gardens", Zone.FarSide, 94.4f, -75.7f, "Three front doors, three gardens, three opinions on what a garden is.", s =>
            {
                // left the tidy one, right the wild one; the one in the middle got as far as the gnome
                Pickets(s, -8.8f, -0.4f, -3.2f, -0.4f, 0.8f);
                Pickets(s, 3.2f, -0.4f, 8.8f, -0.4f, 0.2f, "sky");
                for (int i = 0; i < 7; i++)
                    s.Flowers(-8.4f + i * 0.5f, 0f, -0.05f, i % 2 == 0 ? "poppy" : "white", "coral");
                for (int i = 0; i < 14; i++)
                {
                    float x = 5f + i * 11 % 14 * 0.27f, z = -0.1f + i % 3 * 0.12f;
                    s.Box(x, 0f, z, 0.04f, 0.4f + i % 4 * 0.12f, 0.04f, "grass_d");
                    s.Drum(x, 0.4f + i % 4 * 0.12f, z, 0.08f, 0.07f, new[] { "blossom", "hazard", "sky", "poppy" }[i % 4], 6);
                }
                s.Drum(-2.2f, 0f, 0f, 0.13f, 0.3f, "petrol_l", 7);
                s.Drum(-2.2f, 0.3f, 0f, 0.09f, 0.14f, "cream", 7);
                s.Drum(-2.2f, 0.42f, 0f, 0.1f, 0.22f, "red", 5);
            });
            yield return new Scene("hose_drill", Zone.ZeroPlaza, 110.4f, 21f, "Hoses in front, buckets behind them. The last fire was a birthday cake.", s =>
            {
                for (int i = 0; i < 3; i++)
                {
                    s.Drum(-0.8f + i * 0.8f, 0f, 0.3f, 0.3f, 0.12f, i == 1 ? "canvas" : "cloth_w", 10);
                    s.Drum(-0.8f + i * 0.8f, 0.12f, 0.3f, 0.12f, 0.03f, "brass", 8);
                }
                for (int i = 0; i < 5; i++)
                {
                    s.Drum(-0.9f + i * 0.42f, 0f, 1.2f, 0.15f, 0.28f, "poppy", 7);
                    s.Drum(-0.9f + i * 0.42f, 0.26f, 1.2f, 0.13f, 0.03f, "sky", 7);
                }
            });
            yield return new Scene("ticket_office", Zone.ZeroPlaza, 117f, 62.4f, "Row 1 to 12, all of them best seats. On every ticket the same time: when everybody has sat down.", s =>
            {
                s.Box(0f, 0f, 0f, 1.3f, 1f, 1.1f, "petrol", -30f);
                s.Box(0f, 1f, 0f, 1.4f, 0.06f, 1.2f, "brass", -30f);
                foreach (int a in new[] { -1, 1 })
                    foreach (int b in new[] { -1, 1 })
                    {
                        Vector2 q = CheckpointLayout.Turn(new Vector2(a * 0.58f, b * 0.48f), -30f);
                        s.Box(q.x, 1.06f, q.y, 0.09f, 1f, 0.09f, "petrol", -30f);
                    }
                s.Box(0f, 2.06f, 0f, 1.5f, 0.12f, 1.3f, "poppy", -30f);
                s.Box(0f, 2.18f, 0f, 1f, 0.14f, 0.8f, "hazard", -30f);
                s.Drum(0.1f, 1.06f, 0f, 0.12f, 0.1f, "coral", 8);
                s.Solid(0f, 0f, 1.4f, 1.2f, 2.2f, -30f);
            });
            yield return new Scene("barnyard", Zone.FarSide, 114.2f, -73.8f, "The hens belong to nobody in particular. They hold a meeting every morning, and so far it has always ended without a result.", s =>
            {
                HayBale(s, -1.6f, 0f, -0.4f, 12f);
                HayBale(s, 0f, 0f, 1.6f, 84f);
                string[] coat = { "white", "rust", "wood_l", "white", "black" };
                for (int i = 0; i < 5; i++)
                    Hen(s, Mathf.Sin(i * 1.26f) * 0.8f - 0.2f, Mathf.Cos(i * 1.26f) * 0.7f - 0.6f, 180f + i * 72f, coat[i]);
            });
            yield return new Scene("nine_sheets", Zone.FarSide, 108.2f, -72.6f, "The sheets of the guest house, washed every Monday. Nobody has slept in them yet, they only smell of the wind.", s =>
            {
                string[][] sheets = { new[] { "cloth_w", "cloth_w", "sky" }, new[] { "blossom", "cloth_w", "cloth_w" }, new[] { "cloth_w", "mint", "cloth_w" } };
                for (int i = 0; i < 3; i++)
                {
                    float x = -1.9f + i * 1.7f;
                    foreach (float z in new[] { -1.9f, 1.9f })
                    {
                        s.Box(x, 0f, z, 0.09f, 2.1f, 0.09f, "wood_d");
                        s.Box(x, 2f, z, 0.7f, 0.07f, 0.07f, "wood_d");
                    }
                    s.Washing(x, 2.04f, -1.9f, x, 2.04f, 1.9f, i == 1 ? "bkb" : "bbb", sheets[i]);
                }
                s.Drum(2.4f, 0f, 1.2f, 0.27f, 0.24f, "canvas", 9);
                s.Box(2.4f, 0.2f, 1.2f, 0.34f, 0.1f, 0.3f, "cloth_w", 24f);
            });
            yield return new Scene("flour_sacks", Zone.FarSide, 77.6f, -40.2f, "Flour for the bakery, a sack a day. On the last one somebody has drawn a face, and since then nobody wants to open it.", s =>
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = i < 4 ? -0.7f + i * 0.5f : -0.45f + (i - 4) * 0.5f, y = i < 4 ? 0f : 0.42f;
                    s.Box(x, y, 0f, 0.46f, 0.42f, 0.62f, i % 2 == 0 ? "canvas" : "cloth_w", i * 7f % 11f - 5f);
                    s.Box(x, y + 0.42f, 0.02f, 0.16f, 0.07f, 0.2f, "canvas_d", i * 9f);
                }
                foreach (float x in new[] { -0.07f, 0.09f })
                    s.Box(x + 0.03f, 0.66f, -0.32f, 0.04f, 0.06f, 0.02f, "black");
                s.Box(0.05f, 0.54f, -0.32f, 0.2f, 0.03f, 0.02f, "black");
                s.Box(1.7f, 0.3f, -0.2f, 0.6f, 0.08f, 0.9f, "wood", 16f);
                s.Bar(1.6f, 0.34f, 0.2f, 1.9f, 0.8f, 1.2f, 0.05f, "wood_d");
                Wheel(s, 1.6f, -0.8f, 0.24f, 16f);
                s.Solid(0f, 0f, 2.2f, 0.7f, 0.9f);
            });
            yield return new Scene("bouquets", Zone.FarSide, 106f, -18.6f, "One bunch for each, four hundred. They are bound fresh every morning, and in the evening the whole village smells of them.", s =>
            {
                string[] bloom = { "poppy", "blossom", "hazard", "sky", "white", "coral" };
                for (int step = 0; step < 3; step++)
                {
                    s.Box(0f, 0f, 0.6f - step * 0.42f, 1.7f, 0.66f - step * 0.22f, 0.42f, "mint");
                    for (int i = 0; i < 4; i++)
                        s.Flowers(-0.6f + i * 0.4f, 0.66f - step * 0.22f, 0.6f - step * 0.42f, bloom[(i + step * 2) % 6], "steel");
                }
                s.Solid(0f, 0.2f, 1.7f, 1.3f, 0.8f);
            });
            yield return new Scene("signpost_home", Zone.FarSide, 80.6f, -53.2f, "Every arrow of the village signpost says the same: HERE.", s =>
            {
                s.Pole(0f, 0f, 2.7f, "white", 0.12f);
                string[] paint = { "coral", "sky", "hazard", "mint" };
                for (int i = 0; i < 4; i++)
                {
                    Vector2 q = CheckpointLayout.Turn(new Vector2(0.42f, 0f), i * 78f + 20f);
                    s.Box(q.x, 1.5f + i * 0.28f, q.y, 0.95f, 0.22f, 0.05f, paint[i], i * 78f + 20f);
                }
                s.Solid(0f, 0f, 0.3f, 0.3f, 2.4f);
            });
        }

        // ----- the west: before the doors -----

        static IEnumerable<Scene> WestDoors()
        {
            yield return new Scene("last_customer", Zone.LongQueue, -110.4f, -14.2f, "The last customer paid with a wristwatch and got half a litre. The price has gone up to ASK since then.", s =>
            {
                // at the second pump, and behind the shop what the owner kept for himself
                s.C("Micro_B", 0.2f, -2.9f, 5f, Red);
                Barrel(s, -5.6f, 3.4f, "petrol_l");
                Barrel(s, -5f, 4f, "coral");
                Barrel(s, -4.9f, 3.2f, "olive");
                s.Tyre(-6.6f, 0f, 3.4f);
                s.Tyre(-6.6f, 0.22f, 3.4f);
                s.Drum(-6f, 0f, 2.6f, 0.13f, 0.34f, "red", 6);
            });
            yield return new Scene("hotel_terrace", Zone.LongQueue, -108.4f, -78f, "Hotel Horizon, full board. The stars on the sign were painted by the guests, one for each kind word.", s =>
            {
                s.DeckChair(0f, 0.2f, 200f, "tent_o");
                s.DeckChair(1.3f, 0f, 170f, "sky");
                s.Umbrella(0.7f, 0.9f, 2.3f, 1.4f, "coral", "white");
                s.Solid(0.7f, 0.9f, 0.2f, 0.2f, 2f);
                s.Crate(-0.8f, 0.6f, 0.5f, 0.4f, 0.4f);
                s.Bottle(-0.8f, 0.4f, 0.6f, "glass");
                s.Cup(-0.65f, 0.4f, 0.5f, "coral");
            });
            yield return new Scene("sick_parade", Zone.WaitingTown, -84.8f, 64.6f, "Sick parade at nine. Most of them had homesickness, and against that there was tea.", s =>
            {
                // a stretcher on two trestles, crutches, a tea urn
                s.Box(0f, 0.6f, 0f, 1.9f, 0.05f, 0.6f, "cloth_w");
                foreach (float z in new[] { -0.32f, 0.32f })
                    s.Bar(-1.3f, 0.62f, z, 1.3f, 0.62f, z, 0.06f, "wood_l");
                foreach (float x in new[] { -0.7f, 0.7f })
                    s.Box(x, 0f, 0f, 0.07f, 0.58f, 0.7f, "wood_d");
                s.Box(-0.7f, 0.65f, 0f, 0.36f, 0.1f, 0.44f, "white");
                s.Solid(0f, 0f, 2.4f, 0.7f, 0.7f);
                s.Bar(1.9f, 0f, 0.4f, 1.7f, 1.2f, 0.6f, 0.05f, "wood");
                s.Bar(2.1f, 0f, 0.4f, 1.9f, 1.2f, 0.6f, 0.05f, "wood");
                s.Drum(-2f, 0f, 0.3f, 0.2f, 0.56f, "steel");
                s.Drum(-2f, 0.56f, 0.3f, 0.21f, 0.05f, "brass");
                s.Cup(-1.7f, 0f, 0.1f, "mint");
            });
            yield return new Scene("tower_flowers", Zone.WaitingTown, -125.4f, 45.4f, "From this tower came the announcement, every morning the same one. The children have stuffed the lower horn with daisies.", s =>
            {
                for (int i = 0; i < 3; i++)
                    s.Stool(-0.9f + i * 0.8f, i % 2 * 0.3f, new[] { "coral", "wood_l", "sky" }[i]);
                s.Board(0.2f, 1.2f, 6f, 1.2f, 0.6f, "white", "poppy", "steel_d");
                s.Drum(1.4f, 0f, 0.2f, 0.16f, 0.24f, "steel");
                for (int i = 0; i < 6; i++)
                    s.Drum(1.4f + Mathf.Sin(i * 1.1f) * 0.1f, 0.24f, 0.2f + Mathf.Cos(i * 1.1f) * 0.1f, 0.05f, 0.1f, i % 2 == 0 ? "white" : "hazard", 6);
            });
            yield return new Scene("small_change", Zone.Inspection, -50.6f, -14f, "Whoever came out of the exchange threw the rest away. The coins of eleven countries lie here, and together they are worth one bus ticket.", s =>
            {
                for (int i = 0; i < 26; i++)
                    s.Drum(Mathf.Sin(i * 2.4f) * 0.16f * Mathf.Sqrt(i) * 1.6f, 0.004f, Mathf.Cos(i * 2.4f) * 0.12f * Mathf.Sqrt(i), 0.045f + i % 3 * 0.012f, 0.014f, i % 4 == 0 ? "steel" : "brass", 7);
            });
            yield return new Scene("spare_engine", Zone.CustomsHall, -57.8f, 65.4f, "The engine of a lorry, on a pallet, with a label: suspicious noise. It is the only one in the yard that still starts.", s =>
            {
                s.Box(0f, 0f, 0f, 1.5f, 0.14f, 1.2f, "wood");
                s.Box(0f, 0.14f, 0f, 1f, 0.6f, 0.66f, "steel_d", 6f);
                s.Box(0f, 0.74f, 0f, 0.86f, 0.16f, 0.4f, "coral", 6f);
                s.Drum(-0.6f, 0.3f, 0f, 0.22f, 0.12f, "iron", 9, 0f);
                for (int i = 0; i < 4; i++)
                    s.Drum(-0.3f + i * 0.2f, 0.9f, 0f, 0.05f, 0.1f, "brass", 6);
                s.Box(0.3f, 0.5f, -0.4f, 0.2f, 0.26f, 0.012f, "paper", 0f, 0f, 8f);
                s.Solid(0f, 0f, 1.5f, 1.2f, 0.9f);
            });
            yield return new Scene("bottle_wall", Zone.Inspection, -46.4f, -9.4f, "Seized bottles. A guard played the scale on them in his break, two crates are still tuned.", s =>
            {
                string[] glass = { "green", "glass", "tent_b", "rust" };
                for (int c = 0; c < 3; c++)
                    for (int up = 0; up < 2 - c / 2; up++)
                    {
                        float x = -1f + c * 0.96f, y = up * 0.44f;
                        s.Box(x, y, 0f, 0.86f, 0.26f, 0.6f, c % 2 == 0 ? "wood_l" : "wood", c * 6f - 6f);
                        for (int i = 0; i < 6; i++)
                            s.Drum(x - 0.28f + i % 3 * 0.28f, y + 0.26f, i / 3 * 0.26f - 0.13f, 0.05f, 0.16f, glass[(i + c + up) % 4], 6);
                    }
                s.Solid(0f, 0f, 3f, 0.7f, 0.9f);
            });
            yield return new Scene("safe_street", Zone.Impound, -47.4f, -52.6f, "Seven safes, all of them locked. The owners were not allowed to say what is inside, so it says on the list: air.", s =>
            {
                float[] at = { -1.9f, -0.8f, 0.3f, 1.3f };
                string[] paint = { "petrol", "olive", "steel_d", "leather" };
                for (int i = 0; i < 4; i++)
                {
                    float h = 0.8f + i * 5 % 3 * 0.3f, yaw = i * 11f % 17f - 8f;
                    s.Box(at[i], 0f, 0f, 0.9f, h, 0.8f, paint[i], yaw);
                    s.Box(at[i], 0.1f, -0.41f, 0.72f, h - 0.2f, 0.05f, "steel", yaw);
                    s.Drum(at[i] - 0.1f, h * 0.5f, -0.46f, 0.1f, 0.06f, "brass", 9, 90f);
                    s.Solid(at[i], 0f, 0.95f, 0.9f, h, yaw);
                }
                s.Box(-0.75f, 1.42f, 0.02f, 0.6f, 0.5f, 0.5f, "red", 12f);
                s.Drum(1.3f, 0.82f, 0f, 0.1f, 0.18f, "steel", 7);
            });
            yield return new Scene("lost_umbrellas", Zone.Inspection, -60.4f, 16.2f, "Umbrellas count as luggage. Two hundred and ten were left behind, always on the first dry day.", s =>
            {
                Barrel(s, 0f, 0f, "steel", "steel_d", 0.36f, 0.7f);
                string[] silk = { "black", "poppy", "sky", "black", "hazard", "petrol", "coral" };
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 0.9f;
                    s.Bar(Mathf.Sin(a) * 0.14f, 0.3f, Mathf.Cos(a) * 0.14f, Mathf.Sin(a) * 0.34f, 1.2f, Mathf.Cos(a) * 0.34f, 0.07f, silk[i]);
                }
                s.Drum(1.3f, 0.05f, 0.4f, 0.7f, 0.12f, "poppy", 8, 24f);
                s.Drum(1.3f, 0.14f, 0.36f, 0.36f, 0.12f, "coral", 8, 24f);
            });
        }
    }
}
