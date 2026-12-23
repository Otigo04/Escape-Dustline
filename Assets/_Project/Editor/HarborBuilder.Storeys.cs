using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.HarborLayout;

namespace Dustline.EditorTools
{
    // The freighter, the lighthouse and Boxtown. Every entry of HarborLayout.Buildings becomes one StoreyBuilding with the
    // children L0, L1, L2 and Roof. Per storey: one mesh for each outer wall, one for the rooms, one for each inner wall and
    // stair, one for the deck. What moves and what is switched (Anim_, Light_) keeps its own object.
    public static partial class HarborBuilder
    {
        const float TallInRoom = 2.4f;
        const int RoofLevel = 3;

        sealed class StoreyParts
        {
            readonly Transform root;
            readonly Transform[] levels = new Transform[RoofLevel + 1];
            readonly SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>[] solid = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>[RoofLevel + 1];
            readonly Dictionary<(int, string, Material), List<CombineInstance>> glow = new Dictionary<(int, string, Material), List<CombineInstance>>();
            readonly List<Renderer> rooms = new List<Renderer>();
            readonly int closedTo;

            public Transform Level(int i) => levels[i];

            // closedTo: up to this storey the rooms have walls all around and are only drawn from near by, -1 = none
            public StoreyParts(Transform root, int closedTo)
            {
                this.root = root;
                this.closedTo = closedTo;
                for (int i = 0; i < levels.Length; i++)
                {
                    levels[i] = Group(root, i == RoofLevel ? "Roof" : "L" + i);
                    solid[i] = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>(System.StringComparer.Ordinal);
                }
            }

            // Sorts a model into the parts and destroys what is left of it. level -1: it brings its own storeys. group null: by
            // the names of the model.
            public void Take(GameObject model, int level = -1, string group = null)
            {
                int On(Transform t, float y) => level >= 0 ? level : LevelOf(t, model.transform, y);
                // lamps that turn: the whole part, with what it carries
                foreach (Transform mover in model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Anim_") && DepotFold.Mover(t.parent, model.transform) == null).ToArray())
                    mover.SetParent(levels[On(mover, mover.position.y)], true);
                foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>(true).ToArray())
                {
                    if (!r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !r.enabled)
                        continue;
                    int on = On(r.transform, r.bounds.center.y);
                    string part = group ?? PartOf(r.transform, model.transform);
                    if (r.name.StartsWith("Light_"))
                    {
                        r.transform.SetParent(levels[on], true);
                        if (on <= closedTo && !part.StartsWith("Wall_"))
                            rooms.Add(r);
                        continue;
                    }
                    Matrix4x4 place = root.worldToLocalMatrix * r.localToWorldMatrix;
                    if (!DepotFold.Glows(r.transform, model.transform))
                    {
                        if (!solid[on].TryGetValue(part, out var byMaterial))
                            solid[on][part] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                        DepotFold.Collect(byMaterial, r, filter.sharedMesh, place);
                        continue;
                    }
                    // a group of lamps with a name of its own is switched as one
                    string lamp = LampOf(r.transform, model.transform) ?? part + " Glow";
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    {
                        var key = (on, lamp, r.sharedMaterials[Mathf.Min(sub, r.sharedMaterials.Length - 1)]);
                        if (!glow.TryGetValue(key, out var list))
                            glow[key] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = place });
                    }
                }
                foreach (Collider c in model.GetComponentsInChildren<Collider>(true).ToArray())
                    c.transform.SetParent(levels[On(c.transform, c.bounds.min.y + 0.1f)], true);
                Object.DestroyImmediate(model);
            }

            static int LevelOf(Transform t, Transform model, float y)
            {
                for (; t != null && t != model; t = t.parent)
                {
                    // Blender numbers the copies: "Roof.005"
                    if (t.name == "Roof" || t.name.StartsWith("Roof_") || t.name.StartsWith("Roof."))
                        return RoofLevel;
                    int level = t.name.Length >= 2 && t.name[0] == 'L' ? StoreyBuilding.FloorNumber(t.name.Substring(0, 2)) : -1;
                    if (level >= 0 && (t.name.Length == 2 || !char.IsLetterOrDigit(t.name[2])))
                        return Mathf.Min(level, 2);
                }
                return y < Storeys.Height ? 0 : y < Storeys.Height * 2f - 0.4f ? 1 : 2;
            }

            static string Plain(string name) => name.Split('.')[0].Replace("_Mesh", "");

            static string LampOf(Transform t, Transform model)
            {
                for (; t != null && t != model; t = t.parent)
                    if (t.name.StartsWith("Light_"))
                        return Plain(t.name);
                return null;
            }

            static string PartOf(Transform t, Transform model)
            {
                for (; t != null && t != model; t = t.parent)
                {
                    if (t.name.StartsWith("Stair"))
                        return "Stair";
                    int wall = StoreyBuilding.WallNumber(t.name);
                    if (wall >= 0)
                        return "Wall_" + "NESW"[wall];
                    if (t.name.StartsWith("Inner"))
                        return Plain(t.name);
                }
                return "Rooms";
            }

            public void Lay(Layout.Building b)
            {
                for (int i = 0; i < levels.Length; i++)
                    foreach (var part in solid[i])
                    {
                        GameObject go = DepotFold.Add(levels[i], $"{root.name} {levels[i].name} {part.Key}", part.Key, part.Value, StoreStorey, true);
                        if (i > closedTo || part.Key.StartsWith("Wall_") || part.Key == "Deck" || part.Key == "Stair")
                            continue;
                        // seen from inside only, and the sun does not get there
                        var r = go.GetComponent<MeshRenderer>();
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        rooms.Add(r);
                    }
                foreach (var g in glow)
                {
                    Renderer r = Glowing(levels[g.Key.Item1], g.Key.Item2, g.Key.Item3, g.Value);
                    if (g.Key.Item1 <= closedTo && !g.Key.Item2.StartsWith("Wall_"))
                        rooms.Add(r);
                }
                foreach (Transform level in levels.Where(l => l.childCount == 0).ToArray())
                    Object.DestroyImmediate(level.gameObject);
                root.gameObject.AddComponent<StoreyBuilding>().Setup(b.Area, b.Storeys, b.Open);
                if (closedTo >= 0)
                    root.gameObject.AddComponent<OldTownInteriors>().Setup(b.Area, rooms.ToArray(), new Renderer[0], new Renderer[0]);
            }

            // Triangle by triangle, the meshes of the models may have packed normals. The root of the building and its storeys share
            // one place, so the mesh fits below each of them.
            Renderer Glowing(Transform parent, string name, Material material, List<CombineInstance> parts)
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
                var mesh = new Mesh { name = $"{root.name} {name}", indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetTriangles(Enumerable.Range(0, vertices.Count).ToArray(), 0);
                mesh.RecalculateBounds();
                StoreStorey(mesh);
                GameObject go = DepotFold.Show(parent, mesh, material, ShadowCastingMode.Off, false);
                go.name = name;
                return go.GetComponent<Renderer>();
            }
        }

        static bool InBuilding(Vector2 p) => Layout.Buildings.Any(b => b.Holds(p));

        static void PlaceStoreyed(Transform level)
        {
            Transform root = Group(level, "Storeys");
            foreach (Layout.Building b in Layout.Buildings)
                Step("building " + b.Name, () => PlaceBuilding(root, b));
        }

        static void PlaceBuilding(Transform root, Layout.Building b)
        {
            Transform house = Group(root, b.Name);
            house.position = Layout.At(b.Area.center.x, b.Area.center.y);
            var parts = new StoreyParts(house, b.ClosedTo);
            foreach (string id in b.Marks)
            {
                Layout.Landmark m = Layout.FindLandmark(id);
                GameObject placed = PlaceOwn(m.Model, m.Center, m.Yaw, house);
                if (placed == null)
                {
                    notes.Add($"no model for {m.Model}, {b.Name} is a grey deck");
                    StandIn(parts.Level(0), m, b);
                    continue;
                }
                ClipScan.Note("building", placed);
                Settle(placed, true);
                LowerWalls(placed);
                parts.Take(placed);
            }

            // the walks of Boxtown, the gangways of the freighter: with the house they lead along
            foreach (Layout.Prop deck in Layout.BoxWalks)
                if (b.Holds(new Vector2(deck.X, deck.Z)))
                    parts.Take(Walkway(deck, house), Layout.DeckLevel, "Deck");
            foreach (var (x, z, length) in Layout.BoxRails)
                if (b.Holds(new Vector2(x, z)))
                {
                    GameObject rail = PlaceOwn("Town_BoxRail_2", Layout.At(x, z, Layout.DeckLevel), 0f, house);
                    if (rail == null)
                        continue;
                    Settle(rail, false);
                    Stretch(rail, new Vector3(length * 0.5f, 1f, 1f));
                    parts.Take(rail, Layout.DeckLevel, "Deck");
                }
            foreach (Layout.Prop stair in Layout.BoxStairs)
                if (b.Holds(new Vector2(stair.X, stair.Z)))
                    parts.Take(Walkway(stair, house), 0, "Stair");
            foreach (Layout.Prop bridge in Layout.BoxBridges)
                if (b.Holds(new Vector2(bridge.X, bridge.Z)))
                    parts.Take(Walkway(bridge, house), 1, "Deck");

            int number = 0;
            foreach (Layout.Prop p in Layout.Props)
            {
                if (!b.Holds(new Vector2(p.X, p.Z)))
                    continue;
                GameObject piece = Place(p.Piece, OnStorey(p), p.Yaw, house);
                ClipScan.Note("prop", piece, p.Variant);
                Settle(piece, false);
                if (p.Variant != null)
                {
                    // goes as a whole when the raid does not have the variant
                    var holder = new GameObject($"Variant {p.Variant} {number++}");
                    holder.transform.SetParent(parts.Level(p.Level), false);
                    holder.AddComponent<RaidVariantMark>().Variant = p.Variant;
                    piece.transform.SetParent(holder.transform, true);
                    DepotFold.Merge(piece, _ => "Piece", StoreStorey);
                    continue;
                }
                // what could hide somebody is a part of its own and turns to a ghost
                bool tall = BoundsOf(piece).max.y - p.Level * Storeys.Height > TallInRoom;
                parts.Take(piece, p.Level, tall ? "Thing " + number++ : p.Level > 0 && !Layout.Indoors(Layout.At(p.X, p.Z, p.Level)) ? "Deck" : "Rooms");
            }
            parts.Lay(b);
        }

        // along the x and z of the world, however the model was imported
        static void Stretch(GameObject piece, Vector3 by)
        {
            Vector3 scale = piece.transform.localScale;
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 way = Vector3.zero;
                way[axis] = 1f;
                way = piece.transform.rotation * way;
                scale[axis] *= Mathf.Abs(way.x) > 0.7f ? by.x : Mathf.Abs(way.z) > 0.7f ? by.z : by.y;
            }
            piece.transform.localScale = scale;
        }

        // A stair, a bridge or a gangway by its model, or a plain board one can walk on.
        static GameObject Walkway(Layout.Prop p, Transform parent)
        {
            GameObject placed = PlaceOwn(p.Piece, p.Position, p.Yaw, parent);
            if (placed != null)
            {
                Settle(placed, false);
                return placed;
            }
            notes.Add("no model for " + p.Piece);
            Vector3 size = HarborKit.Info(p.Piece).Size;
            if (p.Piece.StartsWith("Town_BoxBridge") || p.Piece.StartsWith("Town_BoxDeck"))
                return Slab(parent, p.Piece, p.Position, new Vector3(size.x, 0.3f, size.z), Quaternion.Euler(0f, p.Yaw, 0f));
            // rises towards its +z
            float rise = Storeys.Height, length = Mathf.Sqrt(size.z * size.z + rise * rise);
            return Slab(parent, p.Piece, p.Position + Vector3.up * (rise * 0.5f), new Vector3(size.x, 0.3f, length), Quaternion.Euler(0f, p.Yaw, 0f) * Quaternion.Euler(-Mathf.Atan2(rise, size.z) * Mathf.Rad2Deg, 0f, 0f));
        }

        // a grey board, its upper side at this point, walked on
        static GameObject Slab(Transform parent, string name, Vector3 top, Vector3 size, Quaternion turn)
        {
            GameObject box = SuburbsGeometry.Slab(parent, name, 0f, 0f, size.x, size.z, size.y, Grey());
            box.transform.SetPositionAndRotation(top - turn * Vector3.up * (size.y * 0.5f), turn);
            if (box.TryGetComponent(out Unity.AI.Navigation.NavMeshModifier shut))
                Object.DestroyImmediate(shut);
            return box;
        }

        // Floors without walls, so the map can be walked through before its models are there.
        static void StandIn(Transform ground, Layout.Landmark m, Layout.Building b)
        {
            for (int i = 0; i < b.Storeys; i++)
                Slab(ground, m.Model, m.Center + Vector3.up * (i * Storeys.Height), new Vector3(m.Size.x, 0.3f, m.Size.y), Quaternion.Euler(0f, m.Yaw, 0f));
        }

        // The walls end level with the floor above them. Nobody walks on a wall, so where two parts of a building meet they would
        // cut the NavMesh of the next storey. Their tops go down into the slab.
        static void LowerWalls(GameObject model)
        {
            const float Into = 0.25f;
            foreach (BoxCollider box in model.GetComponentsInChildren<BoxCollider>(true))
            {
                float top = box.bounds.max.y;
                if (Walked.Any(box.name.StartsWith) || Mathf.Abs(top - Storeys.Height * 2f) > 0.06f && Mathf.Abs(top - Storeys.Height) > 0.06f || box.bounds.size.y < Into * 2f)
                    continue;
                Vector3 up = box.transform.InverseTransformVector(Vector3.up * Into);
                box.center -= up * 0.5f;
                box.size -= new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            }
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
