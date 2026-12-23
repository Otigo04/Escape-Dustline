using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.EditorTools
{
    // The houses to walk into and the bridges between their roofs. Every house becomes one StoreyBuilding with the children
    // L0, L1 and L2, its roof is the third storey and not a "Roof": StoreyBuilding takes a Roof away while somebody stands
    // in the house, but here one walks on it. Per storey: one mesh for each outer wall, one for the rooms, one for each inner
    // wall. The windows that LightsOn switches hang beside the storeys, OldTownInteriors lets them go with their wall.
    public static partial class OldTownBuilder
    {
        const string PlasterPrefix = "Mat_OldTown_";
        // the plaster a model comes with; only this one is swapped
        static readonly Dictionary<string, string> PlasterOf = new Dictionary<string, string>
        {
            { "Town_House_A", "mustard" }, { "Town_House_B", "dove" }, { "Town_House_C", "salmon" }, { "Town_House_D", "sage" }, { "Town_House_E", "cream" }
        };

        static readonly Dictionary<Layout.Plaster, (Color plain, Color dark)> Plasters = new Dictionary<Layout.Plaster, (Color, Color)>
        {
            { Layout.Plaster.Mustard, (Hex(0xD3A24A), Hex(0xA67C33)) }, { Layout.Plaster.Salmon, (Hex(0xC97B62), Hex(0x9C5946)) }, { Layout.Plaster.Sage, (Hex(0x8FA083), Hex(0x6B7A61)) },
            { Layout.Plaster.Dove, (Hex(0x6F8797), Hex(0x51646F)) }, { Layout.Plaster.Cream, (Hex(0xE2D2B0), Hex(0xBBAA88)) }
        };

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        // One house while it is sorted into its parts.
        sealed class HouseParts
        {
            public readonly Transform Root;
            public readonly Transform[] Levels = new Transform[3];
            public readonly OldTownPlan.House House;
            readonly SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>[] solid = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>[3];
            // (storey, part, material) and (storey, wall, name of the light, material)
            readonly Dictionary<(int, string, Material), List<CombineInstance>> glow = new Dictionary<(int, string, Material), List<CombineInstance>>();
            readonly Dictionary<(int, string, string, Material), List<CombineInstance>> lights = new Dictionary<(int, string, string, Material), List<CombineInstance>>();
            readonly List<Renderer> rooms = new List<Renderer>();

            public HouseParts(Transform root, OldTownPlan.House house)
            {
                Root = root;
                House = house;
                for (int i = 0; i < 3; i++)
                {
                    Levels[i] = Group(root, "L" + i);
                    solid[i] = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>(System.StringComparer.Ordinal);
                }
            }

            // Sorts a model into the parts of the house and destroys what is left of it. level -1: it brings its own storeys.
            // group null: by the names of the model.
            public void Take(GameObject model, int level = -1, string group = null)
            {
                foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>(true).ToArray())
                {
                    if (!r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !r.enabled)
                        continue;
                    int on = level >= 0 ? level : LevelOf(r.transform, model.transform, r.bounds.center.y);
                    string part = group ?? PartOf(r.transform, model.transform, on);
                    Matrix4x4 place = Root.worldToLocalMatrix * r.localToWorldMatrix;
                    if (!DepotFold.Glows(r.transform, model.transform))
                    {
                        if (!solid[on].TryGetValue(part, out var byMaterial))
                            solid[on][part] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                        DepotFold.Collect(byMaterial, r, filter.sharedMesh, place);
                        continue;
                    }
                    bool window = r.name.StartsWith("Light_Window") && part.StartsWith("Wall_");
                    // a lamp in a room keeps its object: the ambience finds its light by its name
                    if (r.name.StartsWith("Light_") && !window)
                    {
                        r.transform.SetParent(Levels[on], true);
                        if (on < 2)
                            rooms.Add(r);
                        continue;
                    }
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    {
                        Material material = r.sharedMaterials[Mathf.Min(sub, r.sharedMaterials.Length - 1)];
                        var piece = new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = place };
                        if (window)
                            Into(lights, (on, part, r.name, material)).Add(piece);
                        else
                            Into(glow, (on, part, material)).Add(piece);
                    }
                }
                foreach (Collider c in model.GetComponentsInChildren<Collider>(true).ToArray())
                {
                    int on = level >= 0 ? level : LevelOf(c.transform, model.transform, c.bounds.min.y + 0.1f);
                    c.transform.SetParent(Levels[on], true);
                }
                Object.DestroyImmediate(model);
            }

            static List<CombineInstance> Into<T>(Dictionary<T, List<CombineInstance>> lists, T key)
            {
                if (!lists.TryGetValue(key, out var list))
                    lists[key] = list = new List<CombineInstance>();
                return list;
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

            static string PartOf(Transform t, Transform model, int level)
            {
                if (level == 2)
                    return "Deck";
                for (; t != null && t != model; t = t.parent)
                {
                    int wall = StoreyBuilding.WallNumber(t.name);
                    if (wall >= 0)
                        return "Wall_" + "NESW"[wall];
                    if (t.name.StartsWith("Inner"))
                        return t.name.Split('.')[0].Replace("_Mesh", "");
                }
                return "Rooms";
            }

            public void Lay()
            {
                var walls = new Dictionary<(int, string), Renderer>();
                for (int i = 0; i < 3; i++)
                    foreach (var part in solid[i])
                    {
                        GameObject go = DepotFold.Add(Levels[i], $"{Root.name} L{i} {part.Key}", part.Key, part.Value, StoreHouse, true);
                        var r = go.GetComponent<MeshRenderer>();
                        if (part.Key.StartsWith("Wall_"))
                            walls[(i, part.Key)] = r;
                        else if (i < 2)
                        {
                            // seen from inside only, and the sun does not get there
                            r.shadowCastingMode = ShadowCastingMode.Off;
                            rooms.Add(r);
                        }
                    }
                foreach (var g in glow)
                {
                    Renderer r = Glowing(Levels[g.Key.Item1], $"{g.Key.Item2} Glow", g.Key.Item3, g.Value, true);
                    if (g.Key.Item1 < 2 && !g.Key.Item2.StartsWith("Wall_"))
                        rooms.Add(r);
                }

                var shine = new List<Renderer>();
                var theirs = new List<Renderer>();
                Transform beside = null;
                foreach (var l in lights)
                {
                    if (beside == null)
                        beside = Group(Root, "Window Lights");
                    // the game switches it, so it is not static
                    Renderer r = Glowing(beside, l.Key.Item3, l.Key.Item4, l.Value, false);
                    r.gameObject.AddComponent<CameraRig.FadeGroup>();
                    if (walls.TryGetValue((l.Key.Item1, l.Key.Item2), out Renderer wall))
                    {
                        shine.Add(r);
                        theirs.Add(wall);
                    }
                }
                Root.gameObject.AddComponent<StoreyBuilding>().Setup(House.Area, 3, false);
                Root.gameObject.AddComponent<OldTownInteriors>().Setup(House.Area, rooms.ToArray(), shine.ToArray(), theirs.ToArray());
            }

            // Triangle by triangle, the meshes of the models may have packed normals. The root of the house and its storeys share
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
                StoreHouse(mesh);
                GameObject go = DepotFold.Show(parent, mesh, material, ShadowCastingMode.Off, still);
                go.name = name;
                return go.GetComponent<Renderer>();
            }
        }

        static void PlaceHouses(Transform level)
        {
            Transform root = Group(level, "Houses");
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
                Step("house " + h.Id, () => PlaceHouse(root, h));
            foreach (Material m in painted)
                Object.DestroyImmediate(m);
            painted.Clear();
        }

        static void PlaceHouse(Transform root, OldTownPlan.House h)
        {
            Layout.HouseLook look = Layout.LookOf(h.Id);
            Vector2 middle = h.Area.center;
            Vector3 center = Layout.At(middle.x, middle.y);
            Transform house = Group(root, "House " + h.Id);
            house.position = center;
            var parts = new HouseParts(house, h);

            GameObject model = PlaceOwn(look.Model, center, 0f, house);
            if (model == null)
            {
                notes.Add("no model for " + look.Model + ", its houses are closed boxes");
                StandIn(parts.Levels[2], h);
            }
            else
            {
                ClipScan.Note("building", model);
                Repaint(model, look);
                OpenRails(model, h);
                if (h.RoofStairs)
                {
                    GameObject stair = RoofStair(model, h, house);
                    if (stair != null)
                        parts.Take(stair, -1, "Stair");
                }
                LowerWalls(model);
                parts.Take(model);
            }

            GameObject front = PlaceOwn(look.Front, Layout.At(middle.x, h.Area.yMin - Layout.FrontDepth * 0.5f), 0f, house);
            if (front != null)
            {
                ClipScan.Note("building", front);
                parts.Take(front, 0, "Wall_S front");
            }
            else
                notes.Add("no model for " + look.Front);

            int number = 0;
            foreach (Layout.Prop p in Layout.Props)
            {
                if (HouseOf(p)?.Id != h.Id)
                    continue;
                GameObject piece = Place(p.Piece, OnFloor(p.Position), p.Yaw, house);
                ClipScan.Note("prop", piece, p.Variant);
                if (p.Variant != null)
                {
                    // goes as a whole when the raid does not have the variant
                    var holder = new GameObject($"Variant {p.Variant} {number++}");
                    holder.transform.SetParent(parts.Levels[p.Level], false);
                    holder.AddComponent<RaidVariantMark>().Variant = p.Variant;
                    piece.transform.SetParent(holder.transform, true);
                    Settle(piece, false);
                    DepotFold.Merge(piece, _ => "Piece", StoreHouse);
                    continue;
                }
                float tall = BoundsOf(piece).max.y - p.Position.y;
                if (!h.Area.Contains(new Vector2(p.X, p.Z)))
                    parts.Take(piece, p.Level, p.Level == 2 ? "Deck" : "Wall_" + "NESW"[SideOf(h, new Vector2(p.X, p.Z))] + " deco");
                // what could hide somebody is a part of its own and turns to a ghost
                else if (p.Level == 2)
                    parts.Take(piece, 2, tall > 1.5f ? "Thing " + number++ : "Deck");
                else
                    parts.Take(piece, p.Level, tall > 2.4f ? "Thing " + number++ : "Rooms");
            }
            parts.Lay();
        }

        // the wall a point is next to, N E S W
        static int SideOf(OldTownPlan.House h, Vector2 p)
        {
            float[] far = { Mathf.Abs(p.y - h.Area.yMax), Mathf.Abs(p.x - h.Area.xMax), Mathf.Abs(p.y - h.Area.yMin), Mathf.Abs(p.x - h.Area.xMin) };
            return System.Array.IndexOf(far, far.Min());
        }

        // A closed block of the size of the house, but one can stand on it.
        static void StandIn(Transform roof, OldTownPlan.House h)
        {
            GameObject box = SuburbsGeometry.Slab(roof, "House", 0f, 0f, h.Area.width, h.Area.height, OldTownPlan.RoofLevel, Grey());
            Object.DestroyImmediate(box.GetComponent<Unity.AI.Navigation.NavMeshModifier>());
        }

        static readonly List<Material> painted = new List<Material>();

        // The plaster of the model gets the color of this house. The palette goes by the color, so the materials only live as
        // long as the build.
        static void Repaint(GameObject model, Layout.HouseLook look)
        {
            string own = PlasterPrefix + PlasterOf[look.Model];
            (Color plain, Color dark) = Plasters[look.Color];
            var fresh = new Dictionary<Material, Material>();
            foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material m = materials[i];
                    if (m == null || m.name != own && m.name != own + "_d")
                        continue;
                    if (!fresh.TryGetValue(m, out Material swap))
                    {
                        fresh[m] = swap = new Material(m) { name = m.name + " " + look.Id };
                        if (swap.HasProperty("_BaseColor"))
                            swap.SetColor("_BaseColor", m.name == own ? plain : dark);
                        else
                            swap.color = m.name == own ? plain : dark;
                        painted.Add(swap);
                    }
                    materials[i] = swap;
                    changed = true;
                }
                if (changed)
                    r.sharedMaterials = materials;
            }
            if (fresh.Count == 0)
                notes.Add($"{look.Model} has no material {own}, its houses all look alike");
        }

        // where the straight line of a way crosses the edge of the roof it starts from
        static Vector3 Crossing(Rect area, Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float tx = Mathf.Abs(way.x) < 0.01f ? float.MaxValue : ((way.x > 0f ? area.xMax : area.xMin) - from.x) / way.x;
            float tz = Mathf.Abs(way.z) < 0.01f ? float.MaxValue : ((way.z > 0f ? area.yMax : area.yMin) - from.z) / way.z;
            return from + way * Mathf.Min(tx, tz);
        }

        // Where a way leaves the roof the piece of the railing goes. At jumps and awnings the mechanics put an invisible edge
        // there, over a bridge one walks. Ziplines get none from them, so there the collider stays: nobody falls off by accident.
        static void OpenRails(GameObject model, OldTownPlan.House h)
        {
            Transform[] all = model.GetComponentsInChildren<Transform>(true);
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                foreach (bool start in new[] { true, false })
                {
                    Vector3 end = start ? link.From : link.To, other = start ? link.To : link.From;
                    if (Layout.LevelOf(end) != 2 || OldTownPlan.HouseAt(end.x, end.z)?.Id != h.Id)
                        continue;
                    bool zip = link.Kind == OldTownPlan.LinkKind.Zipline;
                    Vector3 edge = Crossing(h.Area, end, other);
                    Transform rail = null;
                    float best = 0.6f;
                    foreach (Transform t in all)
                    {
                        if (t == null || !t.name.StartsWith("COL_Rail_") || !t.TryGetComponent(out Collider c))
                            continue;
                        Vector3 near = c.bounds.ClosestPoint(edge);
                        float far = Vector2.Distance(new Vector2(near.x, near.z), new Vector2(edge.x, edge.z));
                        if (far < best)
                        {
                            best = far;
                            rail = t;
                        }
                    }
                    if (rail == null)
                    {
                            notes.Add($"house {h.Id}: no piece of the railing to open for the way {link.Id}");
                        continue;
                    }
                    string name = rail.name.Substring(4).Split('.')[0];
                    foreach (Transform t in all)
                        if (t != null && (t.name.Split('.')[0] == name || !zip && t.name.Split('.')[0] == "COL_" + name))
                            Object.DestroyImmediate(t.gameObject);
                }
        }

        // The outer walls end level with the roof. Nobody walks on a wall, so they would cut the NavMesh at the edge of the roof,
        // just where a bridge begins. Their tops go down into the slab, which is as thick as that.
        static void LowerWalls(GameObject model)
        {
            const float Into = 0.25f;
            foreach (BoxCollider box in model.GetComponentsInChildren<BoxCollider>(true))
            {
                if (!box.name.StartsWith("COL_Wall") || Mathf.Abs(box.bounds.max.y - OldTownPlan.RoofLevel) > 0.05f)
                    continue;
                Vector3 up = box.transform.InverseTransformVector(Vector3.up * Into);
                box.center -= up * 0.5f;
                box.size -= new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
            }
        }

        // Takes the lid off the roof and the railing off the end of the upper flight, and puts the stair there.
        static GameObject RoofStair(GameObject model, OldTownPlan.House h, Transform house)
        {
            Vector3? hole = null;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("COL_Deck_Hatch") && t.TryGetComponent(out Collider c))
                    hole = c.bounds.center;
            if (hole == null)
            {
                notes.Add($"house {h.Id}: no COL_Deck_Hatch in {Layout.LookOf(h.Id).Model}, nobody gets onto its roof");
                return null;
            }
            GameObject stair = PlaceOwn("Town_RoofStair", new Vector3(hole.Value.x, Storeys.Height, hole.Value.z), 0f, house);
            if (stair == null)
            {
                notes.Add("no model for Town_RoofStair, nobody gets onto the roofs");
                return null;
            }
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t != null && new[] { "Hatch", "COL_Deck_Hatch", "Guard_Stair", "COL_Guard_Stair" }.Any(t.name.StartsWith))
                    Object.DestroyImmediate(t.gameObject);
            return stair;
        }

        // ----- bridges -----

        // The model lies between two roofs, its point "Seat" at their height; what carries is a box of our own.
        static void PlaceBridges(Transform level)
        {
            const float Wide = 2.2f, Thick = 0.3f, Rail = 1.1f;
            Transform root = Group(level, "Bridges");
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
            {
                if (link.Kind != OldTownPlan.LinkKind.Bridge)
                    continue;
                Vector3 way = link.To - link.From, middle = (link.From + link.To) * 0.5f;
                bool alongX = Mathf.Abs(way.x) > Mathf.Abs(way.z);
                // the map leaves out what ends like this
                Transform bridge = Group(root, $"Bridge {link.Id}_L2");
                GameObject placed = Place(way.magnitude > 8f ? "Town_Bridge_10" : "Town_Bridge_4", middle, alongX ? 90f : 0f, bridge);
                foreach (Transform t in placed.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Seat")
                    {
                        // a hair over the roofs, or the ends flicker in them
                        placed.transform.position += Vector3.up * (middle.y + 0.015f - t.position.y);
                        break;
                    }
                foreach (Collider c in placed.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                ClipScan.Note("building", placed);
                DepotFold.Merge(placed, _ => "Piece", StorePiece);
                placed.AddComponent<CameraRig.FadeGroup>();

                // from edge to edge
                float length = way.magnitude - 2.4f;
                Transform deck = Group(bridge, "Deck");
                deck.position = middle + Vector3.down * (Thick * 0.5f);
                deck.gameObject.AddComponent<BoxCollider>().size = alongX ? new Vector3(length, Thick, Wide) : new Vector3(Wide, Thick, length);
                Vector3 side = alongX ? Vector3.forward : Vector3.right;
                foreach (float s in new[] { -1f, 1f })
                    Block(bridge, "Rail", middle + side * (s * (Wide * 0.5f + 0.06f)) + Vector3.up * (Rail * 0.5f), alongX ? new Vector3(length, Rail, 0.12f) : new Vector3(0.12f, Rail, length));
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
