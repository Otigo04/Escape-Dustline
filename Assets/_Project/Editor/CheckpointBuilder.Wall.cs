using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;
using UnityEngine.Rendering;
using Kind = Dustline.Raid.CheckpointPlan.SectionKind;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.EditorTools
{
    // The wall as a house and The Eye. Every section becomes one StoreyBuilding with the children L0, L1 and L2. The wall walk
    // is the third storey and not a "Roof": StoreyBuilding takes a Roof away while somebody stands in the house, but here one
    // walks on it. Per storey: one mesh for each outer wall, one for the rooms, one for each inner wall and each stair, and on
    // the walk one for everything that is taller than a parapet.
    public static partial class CheckpointBuilder
    {
        // higher than this over the walk it can hide whoever stands behind it
        const float TallOnWalk = 1.7f, TallInRoom = 2.4f;

        sealed class StoreyParts
        {
            readonly Transform root;
            readonly Transform[] levels = new Transform[3];
            readonly SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>[] solid = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>[3];
            readonly Dictionary<(int, string, Material), List<CombineInstance>> glow = new Dictionary<(int, string, Material), List<CombineInstance>>();
            readonly List<Renderer> rooms = new List<Renderer>();

            // the glowing helper names its meshes by it
            Transform Root => root;
            public Transform Level(int i) => levels[i];

            public StoreyParts(Transform root)
            {
                this.root = root;
                for (int i = 0; i < 3; i++)
                {
                    levels[i] = Group(root, "L" + i);
                    solid[i] = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>(System.StringComparer.Ordinal);
                }
            }

            // Sorts a model into the parts and destroys what is left of it. level -1: it brings its own storeys. group null: by
            // the names of the model.
            public void Take(GameObject model, int level = -1, string group = null)
            {
                foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>(true).ToArray())
                {
                    if (!r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !r.enabled)
                        continue;
                    int on = level >= 0 ? level : LevelOf(r.transform, model.transform, r.bounds.center.y);
                    string part = group ?? PartOf(r, model.transform, on);
                    Matrix4x4 place = root.worldToLocalMatrix * r.localToWorldMatrix;
                    if (!DepotFold.Glows(r.transform, model.transform))
                    {
                        if (!solid[on].TryGetValue(part, out var byMaterial))
                            solid[on][part] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                        DepotFold.Collect(byMaterial, r, filter.sharedMesh, place);
                        continue;
                    }
                    // a lamp keeps its object: the ambience and the mechanics find it by its name
                    if (r.name.StartsWith("Light_"))
                    {
                        r.transform.SetParent(levels[on], true);
                        if (on < 2 && !part.StartsWith("Wall_"))
                            rooms.Add(r);
                        continue;
                    }
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    {
                        var key = (on, part, r.sharedMaterials[Mathf.Min(sub, r.sharedMaterials.Length - 1)]);
                        if (!glow.TryGetValue(key, out var list))
                            glow[key] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = place });
                    }
                }
                foreach (Collider c in model.GetComponentsInChildren<Collider>(true).ToArray())
                {
                    int on = level >= 0 ? level : LevelOf(c.transform, model.transform, c.bounds.min.y + 0.1f);
                    c.transform.SetParent(levels[on], true);
                }
                Object.DestroyImmediate(model);
            }

            static int LevelOf(Transform t, Transform model, float y)
            {
                for (; t != null && t != model; t = t.parent)
                {
                    // Blender numbers the copies: "Roof.005"
                    if (t.name == "Roof" || t.name.StartsWith("Roof_") || t.name.StartsWith("Roof."))
                        return 2;
                    int level = t.name.Length >= 2 && t.name[0] == 'L' ? StoreyBuilding.FloorNumber(t.name.Substring(0, 2)) : -1;
                    if (level >= 0 && (t.name.Length == 2 || !char.IsLetterOrDigit(t.name[2])))
                        return Mathf.Min(level, 2);
                }
                return y < Storeys.Height ? 0 : y < Storeys.Height * 2f - 0.4f ? 1 : 2;
            }

            static string PartOf(Renderer r, Transform model, int level)
            {
                string Plain(string name) => name.Split('.')[0].Replace("_Mesh", "");
                for (Transform t = r.transform; t != null && t != model; t = t.parent)
                {
                    if (t.name.StartsWith("Stair"))
                        return "Stair";
                    if (level == 2)
                        continue;
                    int wall = StoreyBuilding.WallNumber(t.name);
                    if (wall >= 0)
                        return "Wall_" + "NESW"[wall];
                    if (t.name.StartsWith("Inner"))
                        return Plain(t.name);
                }
                if (level < 2)
                    return "Rooms";
                return r.bounds.max.y - CheckpointPlan.WalkLevel > TallOnWalk ? "Tower " + Plain(r.name) : "Deck";
            }

            // hide: what is inside is only drawn while the player is near (a section with an open passage shows it always)
            public void Lay(Rect area, bool hide)
            {
                for (int i = 0; i < 3; i++)
                    foreach (var part in solid[i])
                    {
                        GameObject go = DepotFold.Add(levels[i], $"{root.name} L{i} {part.Key}", part.Key, part.Value, StoreWall, true);
                        if (i == 2 || part.Key.StartsWith("Wall_"))
                            continue;
                        // seen from inside only, and the sun does not get there
                        var r = go.GetComponent<MeshRenderer>();
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        rooms.Add(r);
                    }
                foreach (var g in glow)
                {
                    Renderer r = Glowing(levels[g.Key.Item1], $"{g.Key.Item2} Glow", g.Key.Item3, g.Value, true);
                    if (g.Key.Item1 < 2 && !g.Key.Item2.StartsWith("Wall_"))
                        rooms.Add(r);
                }
                root.gameObject.AddComponent<StoreyBuilding>().Setup(area, 3, false);
                if (hide)
                    root.gameObject.AddComponent<OldTownInteriors>().Setup(area, rooms.ToArray(), new Renderer[0], new Renderer[0]);
            }

            // Triangle by triangle, the meshes of the models may have packed normals. The root of the building and its storeys share
            // one place, so the mesh fits below each of them.
            Renderer Glowing(Transform parent, string name, Material material, List<CombineInstance> parts, bool still)
            {
                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                foreach (CombineInstance part in parts)
                {
                    Vector3[] v = part.mesh.vertices, n = part.mesh.normals;
                    foreach (int i in part.mesh.GetTriangles(part.subMeshIndex))
                    {
                        vertices.Add(part.transform.MultiplyPoint3x4(v[i]));
                        normals.Add(part.transform.MultiplyVector(n[i]).normalized);
                    }
                }
                var mesh = new Mesh { name = $"{Root.name} {name}", indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetTriangles(Enumerable.Range(0, vertices.Count).ToArray(), 0);
                mesh.RecalculateBounds();
                StoreWall(mesh);
                GameObject go = DepotFold.Show(parent, mesh, material, ShadowCastingMode.Off, still);
                go.name = name;
                return go.GetComponent<Renderer>();
            }
        }

        static void PlaceWall(Transform level)
        {
            Transform root = Group(level, "Wall");
            foreach (CheckpointPlan.Section s in CheckpointPlan.Sections)
                Step("wall section " + s.Id, () =>
                {
                    Vector2 middle = s.Area.center;
                    bool open = s.Kind == Kind.Breach || s.Kind == Kind.Gatehouse;
                    PlaceStoreyed(root, "Section " + s.Id, Layout.WallModels[s.Kind], Layout.At(middle.x, middle.y), s.Area, !open, p => CheckpointPlan.SectionAt(p.x, p.z)?.Id == s.Id, parts => StandIn(parts, s));
                });
        }

        static void PlaceTower(Transform level)
        {
            Vector3 at = CheckpointPlan.Eye;
            const float R = CheckpointPlan.EyeRadius;
            PlaceStoreyed(level, "The Eye", "Eye_Tower", at, Rect.MinMaxRect(at.x - R, at.z - R, at.x + R, at.z + R), true, p => Layout.InTower(p.x, p.z),
                // as high as its roof, the lamps of the searchlights stand at the edge of it
                parts => SuburbsGeometry.Slab(parts, "Eye_Tower", 0f, 0f, R * 1.7f, R * 1.7f, CheckpointPlan.WalkLevel, Grey()));
        }

        static void PlaceStoreyed(Transform parent, string name, string model, Vector3 center, Rect area, bool hide, System.Predicate<Vector3> holds, System.Action<Transform> standIn)
        {
            Transform house = Group(parent, name);
            house.position = center;
            var parts = new StoreyParts(house);
            GameObject placed = PlaceOwn(model, center, 0f, house);
            if (placed == null)
            {
                notes.Add($"no model for {model}, {name} is a grey block with its passages");
                standIn(parts.Level(2));
            }
            else
            {
                ClipScan.Note("building", placed);
                LowerWalls(placed);
                parts.Take(placed);
            }

            int number = 0;
            foreach (Layout.Prop p in Layout.Props)
            {
                if (!holds(p.Position))
                    continue;
                GameObject piece = Place(p.Piece, OnStorey(p.Position), p.Yaw, house);
                // its meshes go into the storey, the mechanics look for this one by name (BorderPaths)
                if (p.Piece == "Room_EyeControl")
                    Group(parts.Level(p.Level), p.Piece).SetPositionAndRotation(piece.transform.position, Quaternion.Euler(0f, p.Yaw, 0f));
                ClipScan.Note("prop", piece, p.Variant);
                if (p.Variant != null)
                {
                    // goes as a whole when the raid does not have the variant
                    var holder = new GameObject($"Variant {p.Variant} {number++}");
                    holder.transform.SetParent(parts.Level(p.Level), false);
                    holder.AddComponent<RaidVariantMark>().Variant = p.Variant;
                    piece.transform.SetParent(holder.transform, true);
                    Settle(piece, false);
                    DepotFold.Merge(piece, _ => "Piece", StoreWall);
                    continue;
                }
                // what could hide somebody is a part of its own and turns to a ghost
                bool tall = BoundsOf(piece).max.y - p.Position.y > (p.Level == 2 ? TallOnWalk : TallInRoom);
                parts.Take(piece, p.Level, tall ? "Thing " + number++ : p.Level == 2 ? "Deck" : "Rooms");
            }
            parts.Lay(area, hide);
        }

        // Closed blocks beside the passages and a deck over them, so the map can be walked through before its models are there.
        static void StandIn(Transform walk, CheckpointPlan.Section s)
        {
            float middle = s.Area.center.y, from = s.South;
            void Block(float a, float b)
            {
                if (b - a > 0.1f)
                    SuburbsGeometry.Slab(walk, "Block", 0f, (a + b) * 0.5f - middle, s.Area.width, b - a, CheckpointPlan.WalkLevel - 0.3f, Grey());
            }
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages.Where(p => p.Z > s.South && p.Z < s.North))
            {
                Block(from, p.Z - p.Width * 0.5f);
                from = p.Z + p.Width * 0.5f;
            }
            Block(from, s.North);
            GameObject deck = SuburbsGeometry.Slab(walk, "Deck", 0f, 0f, s.Area.width, s.Area.height, 0.3f, Grey());
            deck.transform.localPosition = Vector3.up * (CheckpointPlan.WalkLevel - 0.15f);
            Object.DestroyImmediate(deck.GetComponent<Unity.AI.Navigation.NavMeshModifier>());
        }

        // The walls end level with the floor above them. Nobody walks on a wall, so where two sections meet they would cut the
        // NavMesh of the next storey. Their tops go down into the slab.
        static void LowerWalls(GameObject model)
        {
            const float Into = 0.25f;
            foreach (BoxCollider box in model.GetComponentsInChildren<BoxCollider>(true))
            {
                if (Walked.Any(box.name.StartsWith) || Mathf.Abs(box.bounds.max.y - CheckpointPlan.WalkLevel) > 0.06f && Mathf.Abs(box.bounds.max.y - Storeys.Height) > 0.06f || box.bounds.size.y < Into * 2f)
                    continue;
                Vector3 up = box.transform.InverseTransformVector(Vector3.up * Into);
                box.center -= up * 0.5f;
                box.size -= new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            }
        }

        // The wall goes on beyond the map, and along its whole eastern foot runs the wire.
        static void PlaceWallEnds(Transform level)
        {
            Transform root = Group(level, "Wall Ends");
            var chunks = new Chunks();
            void Lay(string model, Vector3 at, float stretch, string kind)
            {
                // the scale runs along the wall, whatever way the model was imported
                Transform holder = Group(root, model);
                GameObject piece = Place(model, Vector3.zero, 0f, holder);
                foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                holder.localScale = new Vector3(1f, 1f, stretch);
                holder.position = at;
                ClipScan.Note(kind, piece);
                Glows(holder, root);
                Settle(piece, false);
                Fold(holder, chunks.At(at, Chunk, true));
                Object.DestroyImmediate(holder.gameObject);
            }

            const float End = 16f, Middle = (CheckpointPlan.WallWest + CheckpointPlan.WallEast) * 0.5f;
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 2; i++)
                    Lay("Wall_End", Layout.At(Middle, side * (Layout.HalfZ + End * (i + 0.5f))), 1f, "building");

            const float Wire = 8f;
            var stretches = Layout.Aprons().ToList();
            stretches.Add(Rect.MinMaxRect(CheckpointPlan.WallEast, -Layout.HalfZ - End * 2f, CheckpointPlan.ApronEast, -Layout.HalfZ));
            stretches.Add(Rect.MinMaxRect(CheckpointPlan.WallEast, Layout.HalfZ, CheckpointPlan.ApronEast, Layout.HalfZ + End * 2f));
            foreach (Rect r in stretches)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(r.height / Wire));
                float part = r.height / count;
                for (int i = 0; i < count; i++)
                    Lay("Wall_Apron_8", Layout.At(r.center.x, r.yMin + part * (i + 0.5f)), part / Wire, "prop");
            }
            chunks.Lay(root, "Chunk Wall Ends");
            // low enough to shoot over; the mud goes on for half a meter behind the dragon's teeth, there one can stand
            const float Mud = 0.45f;
            foreach (Rect r in Layout.Aprons())
                Block(root, "Block wire", new Vector3(r.center.x - Mud * 0.5f, 0.7f, r.center.y), new Vector3(r.width - Mud, 1.4f, r.height));
        }

        static Bounds BoundsOf(GameObject piece)
        {
            Renderer[] renderers = piece.GetComponentsInChildren<Renderer>(true);
            Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(piece.transform.position, Vector3.one);
            foreach (Renderer r in renderers)
                b.Encapsulate(r.bounds);
            return b;
        }
    }
}
