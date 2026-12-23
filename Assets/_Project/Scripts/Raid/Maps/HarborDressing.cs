using System.Collections.Generic;
using UnityEngine;
using Draw = Dustline.Raid.CheckpointDressing.Scene;
using Prop = Dustline.Raid.HarborLayout.Prop;
using Small = Dustline.Raid.CheckpointDressing.Small;
using Zone = Dustline.Raid.HarborZone;

namespace Dustline.Raid
{
    // What stands under the open sky of Rust Harbor, placed by hand as small scenes (Scene): each has a place, a tale and
    // things that belong to it, and no scene is there twice. Three kinds of things, as at Checkpoint Zero:
    //  - pieces of the kit (P). They go into HarborLayout.Props.
    //  - small things in the colours of the kit, drawn with the tools of CheckpointDressing.Scene (cups, tables, washing).
    //    Raise makes meshes of them, one per colour and chunk.
    //  - blocks: what is solid of the small things.
    // This part: the tools. The scenes are in HarborDressing.North.cs, .East.cs and .South.cs, the rooms in HarborRooms.
    // Nothing stands on a way, before a door, on a landing or in the grove (HarborContentTests).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class HarborDressing
    {
        // ----- colours -----

        static Dictionary<string, Color32> ownPalette;

        // The palette of tools/blender/harbor/kit.py, as far as the small things need it. What Checkpoint Zero has already has the
        // same numbers there.
        public static Dictionary<string, Color32> Palette => ownPalette ??= new Dictionary<string, Color32>(CheckpointDressing.Palette)
        {
            ["hull"] = Hex(0xA5452F), ["hull_w"] = Hex(0xD9D3C2), ["hull_k"] = Hex(0x33383B), ["deck"] = Hex(0x8C6A4A), ["deck_d"] = Hex(0x64492F), ["teal"] = Hex(0x2E8C8A), ["teal_l"] = Hex(0x63B7AE),
            ["algae"] = Hex(0x5D7A4A), ["sand"] = Hex(0xD8C08C), ["sand_d"] = Hex(0xB59A68), ["rope"] = Hex(0xC2A06A), ["rope_d"] = Hex(0x8E7145), ["buoy"] = Hex(0xE2622F), ["buoy_w"] = Hex(0xEFE8D8),
            ["ice"] = Hex(0xCFE6EA), ["fish"] = Hex(0x9FB6BF), ["fish_d"] = Hex(0x5F7A86), ["salmon"] = Hex(0xE39178), ["pink"] = Hex(0xD9518A), ["violet"] = Hex(0x6B5494), ["banana"] = Hex(0xF0C93C),
            ["leaf"] = Hex(0x4C8C3C), ["leaf_d"] = Hex(0x2C5E2E), ["leaf_l"] = Hex(0x8CBF4A), ["moss"] = Hex(0x6C8B3A), ["trunk"] = Hex(0x6E5334), ["coconut"] = Hex(0x6A452B), ["orchid"] = Hex(0xC765B5),
            ["hibiscus"] = Hex(0xE5463C), ["bone"] = Hex(0xE4DBC3), ["char"] = Hex(0x35312E), ["concrete_d"] = Hex(0x7E8482), ["box_r"] = Hex(0xB24A35), ["box_b"] = Hex(0x3C6C94), ["box_g"] = Hex(0x5D8757),
            ["box_y"] = Hex(0xD9A53C), ["box_t"] = Hex(0x4AA09A),
        };

        static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // ----- a scene -----

        public sealed class Scene
        {
            public readonly string Id, Tale;
            public readonly Zone Zone;
            public readonly Vector2 At;
            // the storey it stands on
            public readonly int Level;
            public readonly List<Prop> Props = new List<Prop>();
            public readonly List<Small> Smalls = new List<Small>();
            // what hangs on a line and swings in the wind, by the point it hangs from; HarborDressingLife shows it, not Raise
            public readonly List<(Small part, Vector3 hook, float yaw)> Cloths = new List<(Small, Vector3, float)>();
            // where it smokes
            public readonly List<Vector3> Smokes = new List<Vector3>();
            // x, z, width and depth before the turn (yaw), height over its storey
            public readonly List<(Rect area, float yaw, float height)> Blocks;

            // build: s takes the pieces of the kit, d draws the small things. Both in meters from the middle of the scene, y from
            // the floor.
            public Scene(string id, Zone zone, float x, float z, string tale, System.Action<Scene, Draw> build, int level = 0)
            {
                Id = id;
                Zone = zone;
                At = new Vector2(x, z);
                Level = level;
                Tale = tale;
                var draw = new Draw(id, default, x, z, tale, d => build(this, d));
                Vector3 up = Vector3.up * (level * World.Storeys.Height);
                foreach (Small s in draw.Smalls)
                    Smalls.Add(Lift(s, up));
                foreach (var (part, hook, yaw) in draw.Cloths)
                    Cloths.Add((Lift(part, up), hook + up, yaw));
                Blocks = draw.Blocks;
            }

            static Small Lift(Small s, Vector3 up) => new Small(s.Center + up, s.Size, s.Color, s.Yaw, s.Pitch, s.Roll, s.Sides);

            // lift: over the floor of the scene; what floats lies at HarborPlan.WaterY
            public void P(string piece, float x, float z, float yaw = 0f, float lift = 0f) => Props.Add(new Prop(piece, At.x + x, At.y + z, Mathf.Repeat(yaw, 360f), Level, null, lift));

            public void Smoke(float x, float y, float z) => Smokes.Add(new Vector3(At.x + x, y + Level * World.Storeys.Height, At.y + z));
        }

        // ----- small things only a harbor has -----

        static Vector2 Off(float x, float z, float yaw) => CheckpointLayout.Turn(new Vector2(x, z), yaw);

        // a fish lying on its side, its head to the local -x
        static void Fish(Draw d, float x, float y, float z, float length, string color = "fish", float yaw = 0f)
        {
            Vector2 head = Off(-length * 0.36f, 0f, yaw), tail = Off(length * 0.44f, 0f, yaw);
            d.Box(x, y, z, length * 0.62f, 0.05f, length * 0.26f, color, yaw);
            d.Box(x + head.x, y + 0.002f, z + head.y, length * 0.18f, 0.04f, length * 0.18f, "fish_d", yaw);
            d.Box(x + tail.x, y + 0.008f, z + tail.y, length * 0.16f, 0.02f, length * 0.26f, "fish_d", yaw);
        }

        static void Coil(Draw d, float x, float z, float r = 0.34f, string color = "rope")
        {
            for (int i = 0; i < 3; i++)
                d.Drum(x + i * 0.02f, i * 0.07f, z - i * 0.015f, r - i * 0.05f, 0.07f, i % 2 == 0 ? color : "rope_d", 10);
        }

        static void Lantern(Draw d, float x, float y, float z, string color = "hazard")
        {
            d.Drum(x, y, z, 0.1f, 0.04f, "iron", 6);
            d.Drum(x, y + 0.04f, z, 0.075f, 0.17f, color, 6);
            d.Drum(x, y + 0.21f, z, 0.1f, 0.05f, "iron", 6);
        }

        static void Bucket(Draw d, float x, float z, string color, string content = null)
        {
            d.Drum(x, 0f, z, 0.17f, 0.32f, color);
            if (content != null)
                d.Drum(x, 0.32f, z, 0.14f, 0.03f, content);
        }

        // a can as the cannery filled them; the hobby of a whole harbor
        static void Can(Draw d, float x, float y, float z, string color = "red") => Label(d, x, y, z, 0.06f, 0.13f, color);

        static void Label(Draw d, float x, float y, float z, float r, float h, string color)
        {
            d.Drum(x, y, z, r, h, "steel", 8);
            d.Drum(x, y + h * 0.2f, z, r * 1.04f, h * 0.6f, color, 8);
        }

        static void Crab(Draw d, float x, float z, float yaw)
        {
            d.Box(x, 0.05f, z, 0.24f, 0.09f, 0.17f, "buoy", yaw);
            foreach (int a in new[] { -1, 1 })
            {
                Vector2 claw = Off(a * 0.17f, -0.11f, yaw), legs = Off(a * 0.16f, 0.02f, yaw);
                d.Box(x + claw.x, 0.05f, z + claw.y, 0.09f, 0.06f, 0.12f, "hull", yaw + a * 20f);
                d.Box(x + legs.x, 0.01f, z + legs.y, 0.1f, 0.05f, 0.18f, "hull", yaw);
            }
        }

        static void Bananas(Draw d, float x, float y, float z, float yaw = 0f)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 q = Off((i - 1.5f) * 0.055f, 0f, yaw);
                d.Box(x + q.x, y, z + q.y, 0.045f, 0.05f, 0.22f, "banana", yaw + (i - 1.5f) * 9f);
            }
            Vector2 stem = Off(0f, 0.12f, yaw);
            d.Box(x + stem.x, y + 0.02f, z + stem.y, 0.1f, 0.05f, 0.05f, "wood_d", yaw);
        }

        // what is made for a wall (its back at +z): on a last piece of masonry, so it needs no house behind it
        static void Wall(Scene s, Draw d, string piece, float x, float z, float yaw, string color = "concrete_d")
        {
            s.P(piece, x, z, yaw);
            Vector2 back = Off(0f, 0.13f, yaw), left = Off(-1.1f, 0.13f, yaw);
            d.Box(x + back.x, 0f, z + back.y, 3.6f, 2.36f, 0.2f, color, yaw);
            d.Box(x + left.x, 2.36f, z + left.y, 1.1f, 0.22f, 0.2f, color, yaw);
            d.Solid(x + back.x, z + back.y, 3.6f, 0.24f, 2.4f, yaw);
        }

        // ... and a sign that belongs above the heads, between two poles
        static void Hung(Scene s, Draw d, string piece, float x, float z, float yaw, float top)
        {
            s.P(piece, x, z, yaw, 2.4f);
            foreach (int a in new[] { -1, 1 })
            {
                Vector2 pole = Off(a * 0.75f, 0.23f, yaw);
                d.Box(x + pole.x, 0f, z + pole.y, 0.12f, 2.4f + top, 0.12f, "iron", yaw);
                d.Solid(x + pole.x, z + pole.y, 0.2f, 0.2f, 2.4f, yaw);
            }
        }

        // wet concrete, spilled paint, soot: thin and flat, never two at the same height
        static void Stain(Draw d, float x, float z, float r, string color, float y = 0.006f) => d.Drum(x, 0f, z, r, y, color, 9);

        // ----- all of it -----

        // Puts all small things below parent: per chunk one object, in it one renderer per colour ("Small <key>") and the
        // BoxColliders of the Blocks. material: what a key of Palette is painted with. For the builder of the map.
        public static void Raise(Transform parent, System.Func<string, Color32, Material> material, float chunk = 32f)
        {
            var byChunk = new SortedDictionary<(int x, int z, int level), SortedDictionary<string, (List<Vector3> corners, List<int> triangles)>>();
            foreach (Scene scene in Scenes)
                foreach (Small s in scene.Smalls)
                {
                    var key = (Mathf.FloorToInt(s.Center.x / chunk), Mathf.FloorToInt(s.Center.z / chunk), scene.Level);
                    if (!byChunk.TryGetValue(key, out var colors))
                        byChunk[key] = colors = new SortedDictionary<string, (List<Vector3>, List<int>)>(System.StringComparer.Ordinal);
                    if (!colors.TryGetValue(s.Color, out var lists))
                        colors[s.Color] = lists = (new List<Vector3>(), new List<int>());
                    CheckpointDressing.Shape(s, lists.corners, lists.triangles);
                }
            foreach (var pair in byChunk)
            {
                string where = $"{pair.Key.x} {pair.Key.z}" + (pair.Key.level > 0 ? $" L{pair.Key.level}" : "");
                var holder = new GameObject("Small Things " + where);
                holder.transform.SetParent(parent, false);
                foreach (var color in pair.Value)
                {
                    var mesh = new Mesh { name = $"Small {color.Key} {where}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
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
                    go.transform.SetPositionAndRotation(new Vector3(area.center.x, scene.Level * World.Storeys.Height + height * 0.5f, area.center.y), Quaternion.Euler(0f, yaw, 0f));
                    go.AddComponent<BoxCollider>().size = new Vector3(area.width, height, area.height);
                }
        }

        // Made when first asked for, like the lists of the layout it reads.
        static Scene[] ownScenes;
        public static Scene[] Scenes => ownScenes ??= Together(Stilts(), MoleAndMarket(), Street(), AquariumSide(), Boxes(), Quays(), Yard(), Beach(), Factory(), Forest(), HarborRooms.Rooms());

        static Scene[] Together(params IEnumerable<Scene>[] parts)
        {
            var all = new List<Scene>();
            foreach (IEnumerable<Scene> part in parts)
                all.AddRange(part);
            return all.ToArray();
        }

        // Everything that is a piece of the kit.
        public static IEnumerable<Prop> AllProps()
        {
            foreach (Scene s in Scenes)
                foreach (Prop p in s.Props)
                    yield return p;
            foreach (Prop p in Grown())
                yield return p;
        }
    }
}
