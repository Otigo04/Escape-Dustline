using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The models of the Industrial Zone (Art/Models/Industrial/Halls and /Props), read once as meshes, so the builder can
    // fold thousands of pieces without ever putting a prefab into the scene. A piece of the layout comes in a wanted size;
    // Fit looks through the piece and its variants (_A, _B, _Yard_A ...), turns, repeats and scales the best one. Without
    // a model a grey (tinted) box of the wanted size stands in, and End reports the missing names.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Industrial";

        // one submesh of a model, placed relative to the model's origin on the ground
        public struct Part
        {
            public string Name;
            public Mesh Mesh;
            public int Sub;
            public Material Material;
            public Matrix4x4 Local;
            // a child called Anim_*: the parts below it move together around Pivot
            public string Moves;
            public Matrix4x4 Pivot;
            public bool Glow;
        }

        public sealed class Model
        {
            public string Name;
            public bool StandIn;
            public readonly List<Part> Parts = new List<Part>();
            // COL_* boxes: the unit cube through this matrix
            public readonly List<Matrix4x4> Boxes = new List<Matrix4x4>();
            // Deck_* parts can be walked on
            public readonly List<(Mesh mesh, Matrix4x4 local)> Decks = new List<(Mesh, Matrix4x4)>();
            // what is seen, and the footprint used to match a size
            public Bounds Seen, Foot;
        }

        // How a model fills a wanted size: a quarter turn, a scale, and how often it repeats along its own x and z.
        public struct Fit
        {
            public Model Model;
            public bool Turned;
            public Vector3 Scale;
            public int CountX, CountZ;

            // the model matrices, relative to the middle of the wanted area on the ground
            public IEnumerable<Matrix4x4> Placements(bool flip = false)
            {
                Quaternion turn = Quaternion.Euler(0f, (Turned ? 90f : 0f) + (flip ? 180f : 0f), 0f);
                Vector3 step = new Vector3(Model.Foot.size.x * Scale.x, 0f, Model.Foot.size.z * Scale.z);
                // a model with its origin off the middle is moved onto it, its lowest point goes to the ground
                var origin = new Vector3(-Model.Foot.center.x, -Model.Seen.min.y, -Model.Foot.center.z);
                for (int x = 0; x < CountX; x++)
                    for (int z = 0; z < CountZ; z++)
                        yield return Matrix4x4.Rotate(turn) *
                                     Matrix4x4.Translate(new Vector3((x - (CountX - 1) * 0.5f) * step.x, 0f, (z - (CountZ - 1) * 0.5f) * step.z)) *
                                     Matrix4x4.Scale(Scale) * Matrix4x4.Translate(origin);
            }
        }

        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        static readonly Dictionary<string, List<string>> variants = new Dictionary<string, List<string>>();
        static readonly Dictionary<Color32, Material> tints = new Dictionary<Color32, Material>();
        static readonly SortedSet<string> missing = new SortedSet<string>();
        static readonly SortedSet<string> misfits = new SortedSet<string>();

        public static IReadOnlyCollection<string> Missing => missing;
        public static IReadOnlyCollection<string> Misfits => misfits;

        public static void Begin()
        {
            End();
            missing.Clear();
            misfits.Clear();
            if (!Directory.Exists(Folder))
                return;
            foreach (string file in Directory.GetFiles(Folder, "*.fbx", SearchOption.AllDirectories).OrderBy(f => f, System.StringComparer.Ordinal))
            {
                string path = file.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(path);
                if (!path.Contains("/Enemies/"))
                    Remember(name, path);
            }
            // inner walls of the layout are built from the wall pieces when there is no model of their own
            if (!variants.ContainsKey("Wall_In") && variants.ContainsKey("Wall_Inner_4"))
                variants["Wall_In"] = new List<string> { "Wall_Inner_4", "Wall_Inner_2" };
        }

        // the stand-in materials are only there to carry a color into the palette
        public static void End()
        {
            foreach (Material m in tints.Values)
                if (m != null)
                    Object.DestroyImmediate(m);
            tints.Clear();
            models.Clear();
            variants.Clear();
            paths.Clear();
        }

        static readonly Dictionary<string, string> paths = new Dictionary<string, string>();

        static void Remember(string name, string path)
        {
            paths[name] = path;
            string family = name;
            int cut = family.LastIndexOf('_');
            // Slab_Stack_Yard_B and Tank_Mid_A belong to Slab_Stack and Tank_Mid
            if (cut > 0 && cut == family.Length - 2 && char.IsUpper(family[cut + 1]))
                family = family.Substring(0, cut);
            if (family.EndsWith("_Yard"))
                family = family.Substring(0, family.Length - 5);
            foreach (string key in new HashSet<string> { name, family })
            {
                if (!variants.TryGetValue(key, out List<string> list))
                    variants[key] = list = new List<string>();
                if (!list.Contains(name))
                    list.Add(name);
            }
        }

        public static bool Has(string piece) => variants.ContainsKey(piece);

        // the model of exactly this name, null without one
        public static Model Load(string name)
        {
            if (models.TryGetValue(name, out Model model))
                return model;
            if (paths.TryGetValue(name, out string path))
                model = Read(name, path);
            models[name] = model;
            return model;
        }

        // Any FBX of the project in the same form (the stories borrow some from the Suburbs), null without one.
        // child: only this object of a file with several pieces.
        public static Model Read(string name, string path, string child = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && child != null)
            {
                Transform piece = prefab.transform.Find(child);
                prefab = piece != null ? piece.gameObject : null;
            }
            if (prefab == null)
                return null;

            var model = new Model { Name = name };
            Matrix4x4 toOrigin = Matrix4x4.Translate(-prefab.transform.position);
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;
                Matrix4x4 local = toOrigin * filter.transform.localToWorldMatrix;
                if (filter.name.StartsWith("COL_"))
                {
                    model.Boxes.Add(local * Matrix4x4.TRS(mesh.bounds.center, Quaternion.identity, mesh.bounds.size));
                    continue;
                }
                if (filter.name.StartsWith("Deck_"))
                    model.Decks.Add((mesh, local));
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null)
                    continue;

                Transform moving = Moving(filter.transform);
                Material[] own = renderer.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount && own.Length > 0; sub++)
                {
                    Material material = own[Mathf.Min(sub, own.Length - 1)];
                    model.Parts.Add(new Part
                    {
                        Name = filter.name, Mesh = mesh, Sub = sub, Material = material, Local = local,
                        Moves = moving != null ? moving.name : null,
                        Pivot = moving != null ? toOrigin * moving.localToWorldMatrix : Matrix4x4.identity,
                        Glow = filter.name.StartsWith("Glow_") || material != null && material.name.StartsWith("Glow_"),
                    });
                }
            }

            if (model.Parts.Count == 0)
                return null;
            model.Seen = BoundsOf(model.Parts.Select(p => (p.Mesh.bounds, p.Local)));
            model.Foot = model.Seen;
            // the collision boxes are the size of the layout, cables and pipes may stick out of them
            if (model.Boxes.Count > 0)
            {
                Bounds solid = BoundsOf(model.Boxes.Select(b => (new Bounds(Vector3.zero, Vector3.one), b)));
                if (solid.size.x > model.Seen.size.x * 0.75f && solid.size.z > model.Seen.size.z * 0.75f)
                    model.Foot = solid;
            }
            return model;
        }

        static Transform Moving(Transform t)
        {
            Transform found = null;
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_"))
                    found = t;
            return found;
        }

        public static Bounds BoundsOf(IEnumerable<(Bounds bounds, Matrix4x4 matrix)> parts)
        {
            var all = new Bounds();
            bool first = true;
            foreach (var (b, m) in parts)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1)));
                    if (first)
                        all = new Bounds(p, Vector3.zero);
                    else
                        all.Encapsulate(p);
                    first = false;
                }
            return all;
        }

        // The best model for an area of width (x) and depth (z). A height of 0 takes the height of the catalog.
        public static Fit Find(string piece, float width, float depth, float height = 0f, bool outdoors = false)
        {
            Fit best = default;
            float lowest = float.MaxValue;
            if (variants.TryGetValue(piece, out List<string> names))
                foreach (string name in names)
                {
                    Model model = Load(name);
                    if (model == null)
                        continue;
                    foreach (bool turned in new[] { false, true })
                    {
                        // the wanted size along the model's own axes
                        float w = turned ? depth : width, d = turned ? width : depth;
                        int nx = Repeat(w, model.Foot.size.x), nz = Repeat(d, model.Foot.size.z);
                        float sx = w / (nx * Mathf.Max(0.01f, model.Foot.size.x)), sz = d / (nz * Mathf.Max(0.01f, model.Foot.size.z));
                        float cost = Mathf.Abs(Mathf.Log(sx)) + Mathf.Abs(Mathf.Log(sz)) + 0.02f * (nx + nz - 2) + (turned ? 0.001f : 0f) +
                                     (name.Contains("_Yard_") != outdoors ? 0.0005f : 0f);
                        if (cost >= lowest)
                            continue;
                        lowest = cost;
                        // smaller models grow by a tenth at most, a bigger one shrinks into its area: it must not block a lane
                        best = new Fit { Model = model, Turned = turned, Scale = new Vector3(Mathf.Min(sx, 1.1f), 1f, Mathf.Min(sz, 1.1f)), CountX = nx, CountZ = nz };
                    }
                }

            if (best.Model != null && best.Scale.x > 0.55f && best.Scale.z > 0.55f)
            {
                if (lowest > 0.35f)
                    misfits.Add($"{piece} {width:0.#} x {depth:0.#} (took {best.Model.Name})");
                return best;
            }

            missing.Add(piece);
            if (height <= 0f)
                height = Size(piece).y;
            return new Fit { Model = Box(piece, new Vector3(width, height, depth)), Scale = Vector3.one, CountX = 1, CountZ = 1 };
        }

        static int Repeat(float wanted, float own) => own < 0.05f ? 1 : Mathf.Clamp(Mathf.RoundToInt(wanted / own), 1, 12);

        // A stand-in: a tinted box (a cylinder for what is round) with a darker foot, so it reads as a thing.
        public static Model Box(string piece, Vector3 size)
        {
            string key = $"{piece} {size}";
            if (models.TryGetValue(key, out Model model))
                return model;
            model = new Model { Name = piece, StandIn = true, Seen = new Bounds(Vector3.up * size.y * 0.5f, size) };
            model.Foot = model.Seen;
            bool round = Round.Contains(piece);
            Mesh mesh = Resources.GetBuiltinResource<Mesh>(round ? "Cylinder.fbx" : "Cube.fbx");
            Color color = ColorOf(piece);
            void Add(float from, float to, float shrink, Color c) => model.Parts.Add(new Part
            {
                Name = piece, Mesh = mesh, Material = Tint(c), Pivot = Matrix4x4.identity,
                Local = Matrix4x4.TRS(new Vector3(0f, (from + to) * 0.5f, 0f), Quaternion.identity,
                    new Vector3(size.x * shrink, (to - from) * (round ? 0.5f : 1f), size.z * shrink)),
            });
            float foot = Mathf.Min(0.25f, size.y * 0.25f);
            Add(0f, foot, 1f, color * 0.55f);
            Add(foot, size.y, 0.97f, color);
            if (!round)
                model.Boxes.Add(Matrix4x4.TRS(model.Seen.center, Quaternion.identity, size));
            models[key] = model;
            return model;
        }

        // One flat color as a material, for the palette. Lives until End.
        public static Material Tint(Color color)
        {
            Color32 key = color;
            key.a = 255;
            if (tints.TryGetValue(key, out Material material) && material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Tint", hideFlags = HideFlags.HideAndDontSave };
            material.SetColor("_BaseColor", key);
            tints[key] = material;
            return material;
        }

        // A piece as an object of its own, for the few that move or are switched by scripts (the vault door, the train).
        // Its meshes go into the store of the builder. It has to be placed here: the merger folds in world space, later.
        public static GameObject Piece(string name, float w, float d, float h, bool solid, Transform parent = null, Vector3 at = default, float yaw = 0f)
        {
            Fit fit = Find(name, w, d, h);
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            foreach (Matrix4x4 m in fit.Placements())
                IndustrialChunkMerger.AddModel(fit.Model, place * m, root.transform, name + " Mesh", "Ind_Pieces", true, false, root.transform);
            if (solid)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = Vector3.up * h * 0.5f;
                box.size = new Vector3(w, h, d);
            }
            return root;
        }

        // ----- sizes and stand-in colors -----

        // length, height, depth from the plan, section 3.2 (the smallest variant)
        public static Vector3 Size(string piece) => sizes.TryGetValue(piece, out Vector3 size) ? size : Vector3.one;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static readonly HashSet<string> Round = new HashSet<string>
        {
            "Tank_Big", "Tank_Mid", "Cooling_Tower_B", "Coal_Pile", "Silo", "Slag_Heap", "Column", "Flare_Stack", "Barrel_Group", "Vent_Cap",
            "Cable_Drum_Big", "Slag_Pot", "Ladle_Big", "Ladle_Small", "Tire_Pile", "Gallery_Post",
        };

        static Color ColorOf(string piece)
        {
            bool Is(params string[] starts) => starts.Any(piece.StartsWith);
            if (Is("Wall_Brick", "Wall_Corner_Brick")) return IndustrialGround.Hex(0x5E3B32);
            if (Is("Wall_Concrete", "Wall_Corner_Concrete", "Wall_In", "Yard_Wall", "Platform", "Pillar", "Barrier", "Vault_Wall", "Shower")) return IndustrialGround.Hex(0x77746A);
            if (Is("Wall_Metal", "Wall_Corner_Metal", "Roof_Metal", "Tank", "Silo", "Column")) return IndustrialGround.Hex(0x5A6468);
            if (Is("Car_", "Container_Stack", "Scrap", "Engine", "Rail_Wheels", "Wagon", "Coil", "Slab", "Pipe", "Valve", "Train")) return IndustrialGround.Hex(0x8A4B2A);
            if (Is("Locker", "Truck", "Locomotive", "Lathe", "Mill", "Generator", "Turbine", "Transformer", "Sofa", "Bunk", "Weighbridge")) return IndustrialGround.Hex(0x3E5F78);
            if (Is("Forklift", "Crane", "Magnet", "Press", "Robot", "Conveyor", "Rail_2", "Rail_1", "Fuse", "Yard_Gate")) return IndustrialGround.Hex(0x9C7A2C);
            if (Is("Fire", "Hose")) return IndustrialGround.Hex(0xA8362B);
            if (Is("Coal", "Slag", "Tire", "Roof", "Skyline", "Rail_Tunnel")) return IndustrialGround.Hex(0x33343A);
            if (Is("Crate", "Pallet", "Desk", "Bench", "Canteen", "Meeting", "Sleeper", "Cable", "Reception", "File", "Foreman", "Trophy")) return IndustrialGround.Hex(0x6B5138);
            return IndustrialGround.Hex(0x6B7378);
        }

        static readonly Dictionary<string, Vector3> sizes = new Dictionary<string, Vector3>
        {
            ["Desk_Guard"] = V(2f, 1.1f, 1f), ["Locker_Row"] = V(5f, 2f, 1.2f), ["Bench_Long"] = V(4f, 0.5f, 0.6f),
            ["Shower_Wall"] = V(3f, 2f, 0.3f), ["Rack_High"] = V(8f, 3.4f, 1.4f), ["Loading_Bay_Office"] = V(8f, 3f, 5f),
            ["Rack_Low"] = V(6f, 1.8f, 1.2f), ["Crate_Stack"] = V(3f, 1.8f, 2f), ["Desk_Office"] = V(2.4f, 1.1f, 1.2f),
            ["Rack_Cold"] = V(3.5f, 2.4f, 1.3f), ["Truck_Lifted"] = V(9f, 3.4f, 3f), ["Workbench_Long"] = V(5f, 1.2f, 1f),
            ["Tire_Rack"] = V(5f, 2f, 1.4f), ["Relay_Cabinet"] = V(4f, 2f, 1f), ["Lever_Frame"] = V(6f, 1.6f, 1f), ["Wall_In"] = V(5f, 3f, 0.2f),
            ["Reception"] = V(5f, 1.2f, 1.2f), ["Meeting_Table"] = V(8f, 0.8f, 2.4f), ["File_Shelves"] = V(6f, 2f, 0.8f),
            ["Canteen_Table"] = V(2.6f, 0.8f, 1f), ["Serving_Counter"] = V(10f, 1.2f, 1f), ["Fire_Truck"] = V(7.5f, 3f, 2.8f),
            ["Hose_Rack"] = V(4f, 2f, 1f), ["Conveyor_Long"] = V(12f, 0.5f, 1.6f), ["Press_Big"] = V(4f, 3.4f, 4f), ["Robot_Arm"] = V(2f, 2.6f, 2f),
            ["Car_Body"] = V(4.4f, 1.3f, 2f), ["Cable_Drum_Big"] = V(2f, 1.6f, 2f), ["Break_Room"] = V(8f, 3f, 5.1f),
            ["Office_Box"] = V(7f, 3f, 5.1f), ["Parts_Shelf"] = V(6f, 2f, 1.2f), ["Lathe"] = V(4f, 1.5f, 1.8f),
            ["Mill_Machine"] = V(2.6f, 2.2f, 2.6f), ["Sofa"] = V(3f, 0.9f, 1.4f), ["Bunk_Bed"] = V(2f, 1.8f, 1f), ["Lab_Bench"] = V(4f, 1.4f, 1.2f),
            ["Turbine"] = V(9f, 2.8f, 4f), ["Generator"] = V(5f, 2.6f, 4f), ["Pump_Block"] = V(3f, 1.6f, 2f), ["Switch_Panel_Row"] = V(3.5f, 2f, 1f),
            ["Control_Desk"] = V(8f, 1.2f, 1.3f), ["Server_Rack_Row"] = V(5f, 2f, 1f), ["Roller_Line"] = V(30f, 0.9f, 3f),
            ["Roll_Stand"] = V(4f, 3f, 2.3f), ["Reheat_Furnace"] = V(10f, 3.2f, 4.5f), ["Coil_Row"] = V(9.5f, 1.6f, 2.5f),
            ["Slab_Stack"] = V(6f, 1.4f, 3f), ["Crane_Cab"] = V(3f, 2.4f, 3f), ["Locomotive"] = V(11f, 3.6f, 3.2f),
            ["Rail_Buffer"] = V(2.4f, 1.2f, 1f), ["Sand_Bin"] = V(5f, 2.4f, 3.4f), ["Ore_Hopper"] = V(6f, 3.4f, 4.5f),
            ["Ore_Pile_S"] = V(4f, 1.8f, 3.3f), ["Car_Press"] = V(7f, 4.4f, 5.5f), ["Tool_Rack"] = V(6f, 2f, 1f),
            ["Blast_Furnace"] = V(9f, 7.5f, 8.5f), ["Ladle_Big"] = V(4f, 3f, 4f), ["Casting_Line"] = V(16f, 1.1f, 2.4f),
            ["Mold_Stack"] = V(4f, 1.8f, 4f), ["Slag_Channel"] = V(6f, 0.3f, 2f), ["Pillar_Big"] = V(1.4f, 7f, 1.4f),
            ["Vault_Wall"] = V(2f, 3.6f, 0.4f), ["Foreman_Desk"] = V(4f, 1.1f, 1.6f), ["Trophy_Shelf"] = V(7f, 2.4f, 0.8f),
            ["Container_Stack"] = V(12.2f, 5.2f, 2.5f), ["Crane_Leg"] = V(1.6f, 7f, 1.6f), ["Wagon_Box"] = V(12f, 3.6f, 3f),
            ["Wagon_Ore"] = V(12f, 2.6f, 3f), ["Wagon_Tank"] = V(12f, 3.4f, 3f), ["Platform"] = V(34f, 1f, 6f), ["Transformer"] = V(4f, 3f, 4f),
            ["Truck_Parked"] = V(7f, 3.2f, 2.8f), ["Column_Block"] = V(12f, 6f, 6f), ["Heat_Exchanger"] = V(5f, 2.4f, 3.6f),
            ["Car_Wall"] = V(5.8f, 3.6f, 3.5f), ["Magnet_Crane"] = V(4f, 8f, 4f), ["Slag_Wall"] = V(4f, 2.6f, 1f), ["Slag_Pot"] = V(3f, 2f, 3f),
            ["Monument_Clock"] = V(2f, 4.5f, 2f), ["Bus_Shelter"] = V(5f, 2.6f, 2.4f), ["Bike_Shed"] = V(7f, 2.2f, 2f),
            ["Weighbridge_Hut"] = V(4f, 2.8f, 2.5f), ["Tank_Big"] = V(12f, 7f, 12f), ["Tank_Mid"] = V(10f, 5.5f, 10f),
            ["Cooling_Tower_B"] = V(15f, 9f, 15f), ["Coal_Pile"] = V(11f, 3f, 11f), ["Silo"] = V(7f, 9f, 7f), ["Slag_Heap"] = V(10f, 2.6f, 10f),
            ["Column"] = V(3.6f, 9f, 3.6f), ["Flare_Stack"] = V(3f, 11f, 3f), ["Barrel_Group"] = V(1.6f, 1.2f, 1.6f),
            ["Barrier_Jersey"] = V(2.4f, 1.1f, 0.7f), ["Bin_Container"] = V(2.6f, 1.4f, 1.6f), ["Cage_Trolley"] = V(1.4f, 1.8f, 1f),
            ["Car_Cube"] = V(1.6f, 1.4f, 1.6f), ["Car_Rust"] = V(4.2f, 1.4f, 2f), ["Chair_Tipped"] = V(0.8f, 0.6f, 0.8f),
            ["Coil_Single"] = V(1.6f, 1.5f, 1.6f), ["Engine_Block"] = V(1.4f, 1f, 1f), ["Forklift"] = V(2.6f, 2.2f, 1.3f),
            ["Gas_Bottle_Cage"] = V(2f, 1.8f, 1.2f), ["Ingot_Stack"] = V(1.8f, 0.9f, 1.2f), ["Insulator_Stack"] = V(1.6f, 1.4f, 1.2f),
            ["Ladle_Small"] = V(1.8f, 1.6f, 1.8f), ["Locker_Pair"] = V(1f, 2f, 0.6f), ["Mold_Stack_S"] = V(2f, 1.4f, 1.6f),
            ["Pallet_Stack"] = V(1.4f, 1.3f, 1.2f), ["Parts_Bin"] = V(1.6f, 1f, 1.2f), ["Pipe_Elbow"] = V(2.4f, 1.6f, 2.4f),
            ["Pipe_Rack_S"] = V(4f, 1.6f, 1.4f), ["Planter_Dead"] = V(2f, 0.9f, 1.2f), ["Rail_Signal"] = V(0.6f, 3.6f, 0.6f),
            ["Rail_Wheels"] = V(2.2f, 1.1f, 1.6f), ["Scrap_Heap"] = V(3f, 1.6f, 2.6f), ["Slag_Lump"] = V(2f, 1.1f, 1.8f),
            ["Sleeper_Stack"] = V(2.6f, 1.2f, 1.6f), ["Tire_Pile"] = V(2.2f, 1.2f, 2.2f), ["Tool_Trolley"] = V(1.2f, 1.1f, 0.7f),
            ["Valve_Station"] = V(2.4f, 1.6f, 1.2f), ["Vent_Cap"] = V(1.6f, 1.2f, 1.6f), ["Washing_Machines"] = V(2f, 1.7f, 1.4f),
            ["Ceiling_Lamp_Chain"] = V(0.6f, 1.6f, 0.6f), ["Crane_Beam"] = V(8f, 1f, 1f), ["Drain_Grate"] = V(1.2f, 0.03f, 0.4f),
            ["Pipe_Bridge_S"] = V(10f, 6f, 2f), ["Fan_Big"] = V(2f, 2f, 0.5f), ["Train_Loco"] = V(12f, 3.8f, 3f),
            ["Train_Wagon_Open"] = V(12f, 3.4f, 3f), ["Crossing_Barrier"] = V(4.6f, 1.2f, 0.5f), ["Vault_Door"] = V(3f, 3f, 0.3f),
            ["Magnet_Hook"] = V(1.6f, 3f, 1.6f), ["Fuse_Box"] = V(1f, 1.6f, 0.6f), ["Press_Plate"] = V(6.6f, 0.6f, 2.3f),
            ["Rail_Buffer"] = V(2.4f, 1.2f, 1f), ["Wall_Pipe"] = V(1.2f, 2f, 0.4f), ["Wall_Vent"] = V(1.2f, 1f, 0.4f), ["Wall_Duct"] = V(1.6f, 1.6f, 0.5f),
            ["Wall_CableTray"] = V(2f, 0.4f, 0.3f), ["Wall_Poster"] = V(0.9f, 1.2f, 0.05f), ["Wall_Lamp"] = V(0.5f, 0.4f, 0.4f),
        };
    }
}
