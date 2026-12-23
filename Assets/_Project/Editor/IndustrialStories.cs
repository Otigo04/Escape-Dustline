using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The 26 small scenes of the Industrial Zone (IndustrialLayout.Stories): what people left behind when the works
    // stopped. Put together from the St_ models, pieces of the Suburbs, and a few plain boxes for paper, blankets and
    // blood. What is higher than a knee is solid, everything stays inside the radius the layout keeps free.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialStories
    {
        static readonly Color Paper = IndustrialGround.Hex(0xC9C5B8), Blue = IndustrialGround.Hex(0x3E5F78), Red = IndustrialGround.Hex(0xA8362B),
            Yellow = IndustrialGround.Hex(0xC99A2E), Steel = IndustrialGround.Hex(0x6B7378), Dark = IndustrialGround.Hex(0x3F464B), Rust = IndustrialGround.Hex(0x8A4B2A),
            Wood = IndustrialGround.Hex(0x6B5138), Blood = IndustrialGround.Hex(0x3A1714), Olive = IndustrialGround.Hex(0x5C5F3C), Flame = IndustrialGround.Hex(0xFFB45C);

        static readonly HashSet<string> missing = new HashSet<string>();
        static IndustrialLayout.Story story;
        static Transform parent;

        // Returns the models that were not there, for the report.
        public static IReadOnlyCollection<string> Build()
        {
            missing.Clear();
            foreach (IndustrialLayout.Story s in IndustrialLayout.Stories)
            {
                story = s;
                parent = IndustrialBuildingAssembler.LevelAt(s.At, s.Floor);
                if (parent == null)
                    parent = IndustrialDresser.Outside;
                if (!Tell(s.Id))
                    missing.Add("story " + s.Id);
            }
            return missing;
        }

        // The camera looks from the south west: fronts (+z) turn to about 225 degrees.
        static bool Tell(string id)
        {
            switch (id)
            {
                case "last_bus":
                    Model("Luggage_Pile", 0.7f, 0.5f, 210f);
                    Suitcase(-0.7f, -0.3f, 20f, Blue);
                    Suitcase(-0.2f, -0.9f, -35f, Rust);
                    Sheets(-0.4f, 0.4f, 7, 1.1f);
                    return true;
                case "time_clock":
                    Model("St_TimeClock", 0.1f, 0.2f, 225f);
                    Sheets(-0.2f, -0.3f, 9, 0.7f);
                    return true;
                case "picket_line":
                    Model("St_StrikeSigns", 0.1f, 0.2f, 215f, 0.7f);
                    Model("FireBarrel", -0.72f, -0.62f, 0f);
                    Box(0.45f, -0.5f, 0f, 0.12f, 0.32f, 0.12f, Steel);
                    Box(0.65f, -0.35f, 0f, 0.12f, 0.3f, 0.12f, Red);
                    return true;
                case "driverless_truck":
                    // the trail of blood leads to the hall in the south
                    for (int i = 0; i < 6; i++)
                        Box(-0.5f + i * 0.17f, 0.7f - i * 0.3f, 0f, 0.28f - i * 0.03f, 0.008f, 0.2f, Blood, i * 31f);
                    Box(0.5f, 0.5f, 0f, 0.45f, 0.04f, 0.32f, Wood, 24f);
                    Box(0.5f, 0.5f, 0.04f, 0.34f, 0.01f, 0.24f, Paper, 24f);
                    return true;
                case "rack_barricade":
                    for (int i = 0; i < 5; i++)
                    {
                        // pallets on edge in a half circle towards the door
                        float a = (-70f + i * 35f) * Mathf.Deg2Rad;
                        Pallet(Mathf.Sin(a) * 1.25f, -Mathf.Cos(a) * 1.25f, -a * Mathf.Rad2Deg);
                    }
                    Blanket(0.1f, 0.2f, 80f, Olive);
                    for (int i = 0; i < 12; i++)
                        Box(-0.7f + i * 0.11f, -0.7f + i % 3 * 0.09f, 0f, 0.07f, 0.025f, 0.025f, Yellow, i * 47f);
                    return true;
                case "driver_camp":
                    Model("Tent_Small", 0.1f, 0.35f, 225f, 0.8f);
                    Box(-0.9f, -0.7f, 0f, 0.3f, 0.16f, 0.3f, Blue);
                    Box(-0.9f, -0.7f, 0.16f, 0.2f, 0.12f, 0.2f, Steel);
                    Sheets(0.1f, -1.1f, 1, 0f);
                    return true;
                case "half_container":
                    // the cut open end of a container, somebody's room
                    Box(0f, 1.1f, 0f, 2.4f, 1.9f, 0.08f, Rust);
                    Box(1.15f, 0.3f, 0f, 0.08f, 1.9f, 1.6f, Rust);
                    Box(0f, 0.2f, 0f, 2.3f, 0.02f, 1.7f, Wood);
                    Model("St_BabyCorner", 0f, 0.1f, 180f, 0.75f);
                    Lights(-1f, 1.0f, 1.05f, 1.0f, 1.7f);
                    return true;
                case "switchman":
                    Model("St_TeaTable", 0f, 0f, 225f);
                    Sheets(-0.45f, -0.45f, 2, 0.2f);
                    Box(-0.45f, -0.4f, 0.012f, 0.12f, 0.006f, 0.02f, Red, 20f);
                    return true;
                case "relief_train":
                    Model("St_Stretchers", 0f, 0.4f, 180f, 0.9f);
                    Blanket(-0.9f, -0.5f, 10f, Dark);
                    foreach (float x in new[] { 0.1f, 0.8f })
                    {
                        Box(x, -0.9f, 0f, 0.55f, 0.4f, 0.4f, Paper, x * 14f);
                        Box(x, -0.9f, 0.4f, 0.3f, 0.01f, 0.09f, Red, x * 14f);
                        Box(x, -0.9f, 0.4f, 0.09f, 0.012f, 0.3f, Red, x * 14f);
                    }
                    return true;
                case "directors_farewell":
                    // an open, empty safe
                    Box(0.4f, 0.5f, 0f, 0.8f, 1f, 0.7f, Dark, 45f);
                    Box(0.12f, 0.22f, 0.1f, 0.6f, 0.8f, 0.03f, IndustrialGround.Hex(0x17191B), 45f);
                    Box(-0.42f, 0.2f, 0.05f, 0.7f, 0.9f, 0.08f, Steel, -20f);
                    Sheets(-0.3f, -0.4f, 11, 0.9f);
                    Box(0.6f, -0.5f, 0f, 0.09f, 0.34f, 0.09f, Olive);
                    return true;
                case "canteen_menu":
                    Model("St_Notice", 0f, 0.2f, 225f);
                    Sheets(-0.3f, -0.4f, 3, 0.5f);
                    return true;
                case "fire_brigade":
                    Box(0f, 0.6f, 1.5f, 2.1f, 0.14f, 0.06f, Wood);
                    foreach (float x in new[] { -0.9f, 0.9f })
                        Box(x, 0.6f, 0f, 0.08f, 1.55f, 0.08f, Wood);
                    // the sixth hook stays empty
                    for (int i = 0; i < 6; i++)
                    {
                        Box(-0.85f + i * 0.34f, 0.54f, 1.46f, 0.04f, 0.05f, 0.08f, Steel);
                        if (i < 5)
                        {
                            Box(-0.85f + i * 0.34f, 0.44f, 1.22f, 0.26f, 0.2f, 0.26f, Red);
                            Box(-0.85f + i * 0.34f, 0.44f, 1.2f, 0.31f, 0.04f, 0.33f, Yellow);
                        }
                    }
                    return true;
                case "half_car":
                    Model("Flower_Patch", 0.2f, 0.1f, 0f);
                    Candles(-0.3f, -0.3f, 4);
                    return true;
                case "belt_birthday":
                    Model("St_CakeMetal", 0f, 0f, 225f);
                    Lights(-1.1f, 0.7f, 1.1f, 0.7f, 1.9f);
                    foreach (float x in new[] { -1.1f, 1.1f })
                        Box(x, 0.7f, 0f, 0.06f, 1.95f, 0.06f, Steel);
                    Sheets(0.3f, -0.6f, 4, 0.6f);
                    return true;
                case "locker_14":
                    Box(0.25f, 0.4f, 0f, 0.55f, 1.9f, 0.5f, Blue, 30f);
                    Box(-0.05f, 0.05f, 0.1f, 0.44f, 1.65f, 0.03f, Dark, 30f);
                    Box(-0.45f, 0.1f, 0f, 0.5f, 1.7f, 0.04f, Blue, -38f);
                    Sheets(-0.2f, -0.5f, 3, 0.3f);
                    return true;
                case "test_9":
                    foreach (var (x, z) in new[] { (-0.2f, 0.4f), (0.35f, 0.2f), (0.05f, -0.2f) })
                    {
                        Cylinder(x, z, 0f, 0.42f, 0.7f, Yellow);
                        Cylinder(x, z, 0.3f, 0.43f, 0.12f, Dark);
                    }
                    foreach (var (x, z) in new[] { (-0.85f, -0.6f), (0.85f, -0.6f), (0.85f, 0.75f), (-0.85f, 0.75f) })
                        Box(x, z, 0f, 0.06f, 0.95f, 0.06f, Steel);
                    foreach (float z in new[] { -0.6f, 0.75f })
                        Box(0f, z, 0.82f, 1.7f, 0.07f, 0.015f, Yellow);
                    foreach (float x in new[] { -0.85f, 0.85f })
                        Box(x, 0.075f, 0.82f, 0.015f, 0.07f, 1.35f, Yellow);
                    return true;
                case "hand_power":
                    if (!Model("St_BikeDynamo", 0f, 0f, 200f))
                        Model("Bicycle", 0f, 0f, 200f);
                    Box(0.7f, 0.5f, 0f, 0.4f, 0.3f, 0.3f, Rust, 12f);
                    Box(0.3f, 0.4f, 0f, 0.7f, 0.03f, 0.04f, Dark, 20f);
                    return true;
                case "chalk_crosses":
                    Model("St_ChalkCrosses", 0f, 0.6f, 180f);
                    if (!Model("St_CandleGroup", 0f, -0.1f, 0f))
                        Candles(0f, -0.1f, 9);
                    return true;
                case "patched_leak":
                    Cylinder(0.2f, 0.6f, 0f, 0.5f, 1.1f, Rust);
                    Model("Mattress", 0.2f, 0.35f, 100f, 0.6f, 0.35f);
                    Box(0.2f, 0.3f, 0.5f, 0.75f, 0.03f, 0.75f, Steel);
                    // the protective suit, laid out beside it
                    Box(-0.5f, -0.5f, 0f, 0.5f, 0.07f, 0.65f, Yellow, 30f);
                    Box(-0.75f, -0.92f, 0f, 0.18f, 0.06f, 0.5f, Yellow, 24f);
                    Box(-0.5f, -0.98f, 0f, 0.18f, 0.06f, 0.5f, Yellow, 38f);
                    return true;
                case "flare_watch":
                    // the chair looks at the flare in the west
                    Box(0.1f, 0f, 0.38f, 0.5f, 0.05f, 0.5f, Olive);
                    Box(0.36f, 0f, 0.4f, 0.05f, 0.55f, 0.5f, Olive);
                    foreach (var (x, z) in new[] { (-0.12f, -0.22f), (0.32f, -0.22f), (-0.12f, 0.22f), (0.32f, 0.22f) })
                        Box(x, z, 0f, 0.04f, 0.38f, 0.04f, Steel);
                    Box(-0.3f, -0.6f, 0f, 0.34f, 0.24f, 0.16f, Dark, 25f);
                    Box(-0.2f, -0.55f, 0.24f, 0.02f, 0.5f, 0.02f, Steel);
                    return true;
                case "last_slab":
                    // WE WERE HERE, welded into the last slab: strokes that still glow
                    Box(0f, 0f, 0f, 2f, 0.4f, 1.1f, Dark);
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 9; i++)
                            if ((i + row) % 4 != 3)
                                Box(-0.8f + i * 0.2f, 0.22f - row * 0.42f, 0.4f, 0.03f, 0.012f, 0.26f, Flame, i % 2 == 0 ? 0f : 28f, true);
                    return true;
                case "wedding":
                    Model("St_AltarHood", 0f, 0.5f, 180f, 0.7f);
                    foreach (float x in new[] { -0.5f, 0.5f })
                    {
                        Box(x, -0.5f, 0.05f, 0.55f, 0.25f, 0.55f, Dark);
                        Box(x, -0.8f, 0.05f, 0.55f, 0.85f, 0.14f, Dark);
                    }
                    Model("Flower_Patch", -1.1f, 0.6f, 0f);
                    Model("Flower_Patch", 1.1f, 0.6f, 90f);
                    return true;
                case "bear_trap":
                    Model("St_DogHut", 0.1f, 0.15f, 215f, 0.7f);
                    // a long chain and no dog
                    for (int i = 0; i < 12; i++)
                        Box(-0.1f - i * 0.07f, -0.1f - 0.07f * i + 0.12f * Mathf.Sin(i * 0.9f), 0f, 0.09f, 0.03f, 0.035f, Steel, i % 2 * 60f + 20f);
                    return true;
                case "coal_children":
                    // two mine tubs as beds
                    foreach (float x in new[] { -0.45f, 0.45f })
                    {
                        Box(x, 0.4f, 0.1f, 0.65f, 0.4f, 0.95f, Rust);
                        Box(x, 0.35f, 0.5f, 0.55f, 0.08f, 0.75f, x < 0f ? Blue : Red);
                        Box(x, 0.68f, 0.5f, 0.4f, 0.12f, 0.2f, Paper);
                    }
                    for (int i = 0; i < 4; i++)
                        Box(-0.3f + i * 0.13f + i / 2 * 0.3f, -0.45f, 0f, 0.07f, 0.06f, 0.16f, i < 2 ? Red : Wood, 5f * i);
                    Model("Toys_Pile", 0f, -0.75f, 30f, 0.6f);
                    return true;
                case "foundry_bell":
                    Box(0f, 0f, 0f, 1.7f, 0.06f, 1.5f, IndustrialGround.Hex(0x4A3D31), 20f);
                    if (!Model("St_BellHalf", 0f, 0f, 200f, 0.75f))
                        Cylinder(0f, 0f, 0f, 1f, 0.7f, IndustrialGround.Hex(0x8C6A34));
                    return true;
                case "rivet_wall":
                    if (!Model("St_RivetWall", 0f, 0.4f, 180f, 0.6f))
                    {
                        Box(0f, 0.4f, 0f, 1.7f, 1.9f, 0.08f, Dark);
                        for (int i = 0; i < 40; i++)
                            Box(-0.7f + i % 10 * 0.155f, 0.35f, 0.5f + i / 10 * 0.32f, 0.05f, 0.05f, 0.04f, Steel);
                    }
                    Sheets(-0.2f, -0.3f, 2, 0.3f);
                    return true;
                default:
                    return false;
            }
        }

        // ----- parts, x and z from the middle of the story, y from its floor -----

        static Vector3 At(float x, float y, float z) => IndustrialLayout.World(story.At, story.Floor) + new Vector3(x, y, z);

        static string Chunk => "Chunk Story " + story.Id;

        static void Box(float x, float z, float y, float w, float h, float d, Color color, float yaw = 0f, bool glows = false)
        {
            Matrix4x4 place = Matrix4x4.TRS(At(x, y + h * 0.5f, z), Quaternion.Euler(0f, yaw, 0f), new Vector3(w, h, d));
            IndustrialSpace.Add(IndustrialSpace.Box("story " + story.Id, place), "story " + story.Id);
            Block("Story " + story.Id, place);
            IndustrialChunkMerger.Add(parent, Chunk, "Ind_Stories", true, false, IndustrialBuildingAssembler.Cube, 0, IndustrialKit.Tint(color), place, glows);
        }

        // Nobody walks through a locker or a tent. Low things, thin posts and what hangs in the air stay open.
        static void Block(string name, Matrix4x4 box)
        {
            Vector3 middle = box.GetColumn(3);
            float high = box.GetColumn(1).magnitude, wide = box.GetColumn(0).magnitude, deep = box.GetColumn(2).magnitude, low = middle.y - high * 0.5f - story.Floor * IndustrialLayout.StoreyHeight;
            if (low + high < 0.45f || low > 1f || Mathf.Max(wide, deep) < 0.3f)
                return;
            IndustrialBuildingAssembler.Solid(name, middle, new Vector3(wide, high, deep)).transform.rotation = Quaternion.LookRotation(box.GetColumn(2), box.GetColumn(1));
        }

        static void Cylinder(float x, float z, float y, float wide, float h, Color color)
        {
            Block("Story " + story.Id, Matrix4x4.TRS(At(x, y + h * 0.5f, z), Quaternion.identity, new Vector3(wide * 0.85f, h, wide * 0.85f)));
            IndustrialChunkMerger.Add(parent, Chunk, "Ind_Stories", true, false, Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"), 0, IndustrialKit.Tint(color),
                Matrix4x4.TRS(At(x, y + h * 0.5f, z), Quaternion.identity, new Vector3(wide, h * 0.5f, wide)));
        }

        // A model of the works, else of the Suburbs. False (and noted) without one.
        static bool Model(string piece, float x, float z, float yaw, float scale = 1f, float y = 0f)
        {
            IndustrialKit.Model model = IndustrialKit.Load(piece);
            if (model == null && !piece.StartsWith("St_"))
                model = IndustrialKit.Read(piece, SuburbsKit.PathOf(piece), SuburbsKit.IsLifeProp(piece) ? piece : null);
            if (model == null)
            {
                missing.Add(piece);
                return false;
            }

            Matrix4x4 place = Matrix4x4.TRS(At(x, y, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale) *
                              Matrix4x4.Translate(new Vector3(-model.Foot.center.x, -model.Seen.min.y, -model.Foot.center.z));
            IndustrialSpace.Add(IndustrialSpace.Of("story " + story.Id + " " + piece, model, place), "story " + story.Id);
            Block(piece, place * Matrix4x4.TRS(model.Seen.center, Quaternion.identity, model.Seen.size));
            IndustrialChunkMerger.AddModel(model, place, parent, Chunk, "Ind_Stories", true, false);
            return true;
        }

        // loose paper: always the same scatter for the same story
        static void Sheets(float x, float z, int count, float spread)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.4f, far = spread * Mathf.Sqrt((i + 0.3f) / count) * 0.8f;
                Box(x + Mathf.Cos(angle) * far, z + Mathf.Sin(angle) * far, 0.001f * (i % 5), 0.21f, 0.008f, 0.15f, i % 3 == 2 ? Paper * 0.85f : Paper, i * 73f);
            }
        }

        static void Suitcase(float x, float z, float yaw, Color color)
        {
            Box(x, z, 0f, 0.6f, 0.4f, 0.2f, color, yaw);
            Box(x, z, 0.4f, 0.16f, 0.05f, 0.04f, Dark, yaw);
        }

        static void Pallet(float x, float z, float yaw)
        {
            for (int i = 0; i < 4; i++)
                Box(x, z, 0.02f + i * 0.21f, 0.8f, 0.13f, 0.09f, i % 2 == 0 ? Wood : Wood * 0.85f, yaw);
        }

        static void Blanket(float x, float z, float yaw, Color color)
        {
            Box(x, z, 0f, 0.65f, 0.09f, 1.6f, color, yaw);
            Box(x, z, 0.09f, 0.5f, 0.05f, 0.4f, Paper * 0.8f, yaw);
        }

        static void Candles(float x, float z, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.4f, far = 0.12f * Mathf.Sqrt(i) + 0.05f, cx = x + Mathf.Cos(angle) * far * 1.6f, cz = z + Mathf.Sin(angle) * far;
                Box(cx, cz, 0f, 0.08f, 0.14f + i % 3 * 0.05f, 0.08f, Red);
                Box(cx, cz, 0.14f + i % 3 * 0.05f, 0.03f, 0.05f, 0.03f, Flame, 0f, true);
            }
        }

        // a sagging string of small lamps between two points
        static void Lights(float x0, float z0, float x1, float z1, float y)
        {
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f, sag = 0.3f * 4f * t * (1f - t);
                Box(Mathf.Lerp(x0, x1, t), Mathf.Lerp(z0, z1, t), y - sag, 0.06f, 0.08f, 0.06f, i % 2 == 0 ? Flame : Yellow, 0f, true);
            }
        }
    }
}
