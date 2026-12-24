using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.HarborLayout;

namespace Dustline.EditorTools
{
    // Everything of one floor: the houses, wrecks and halls one walks into, what floats or stands as a landmark, fences, the
    // gangways, the dressing in merged chunks, and what is only to be seen beyond the edge.
    public static partial class HarborBuilder
    {
        const float GroveHeight = 0.0146f;
        const float Chunk = 32f, TallPiece = 2.6f, FlatPiece = 1.4f;

        // one walks through or below these, their bodies never fade as a whole
        static readonly string[] Hollow = { "grove", "rope_bridge", "pond", "fish_hall", "crane", "penguins", "treehouse" };

        // ----- places -----

        // The houses are built for the camera (tools/blender/harbor/town.py): their walls to the south and west are low,
        // what is above goes away together with the roof while somebody is inside. Inner walls turn to ghosts.
        static void PlaceLandmarks(Transform level)
        {
            Transform root = Group(level, "Places");
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (!Layout.IsStoreyed(m))
                    Step("place " + m.Id, () => PlaceLandmark(root, m));
            // a wheel or a hand that turns by itself, as at Checkpoint Zero
            root.gameObject.AddComponent<PlaceMovers>();
            foreach (Layout.Prop way in Layout.Gangways)
            {
                GameObject plank = Walkway(way, root);
                ClipScan.Note("prop", plank);
                DepotFold.Merge(plank, _ => "Chunk Gangway", StorePiece);
            }
        }

        static void PlaceLandmark(Transform root, Layout.Landmark m)
        {
            GameObject placed = Place(m.Model, m.Center, m.Yaw, root);
            if (m.Id == "grove")
            {
                // pressed flat: its earth just above the ways that lead into it, the leaves on it at the top of the floor
                Bounds built = BoundsOf(placed);
                float squeeze = (MapFloor.Top - GroveHeight) / built.size.y;
                Vector3 up = placed.transform.InverseTransformDirection(Vector3.up);
                Vector3 scale = placed.transform.localScale;
                for (int axis = 0; axis < 3; axis++)
                    if (Mathf.Abs(up[axis]) > 0.5f)
                        scale[axis] *= squeeze;
                placed.transform.localScale = scale;
                placed.transform.position += Vector3.up * (MapFloor.Top - BoundsOf(placed).max.y);
                foreach (Collider c in placed.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }
            ClipScan.Note("building", placed);
            Settle(placed, true);

            // lamps in a roof or in an upper wall go with it
            bool Goes(Transform t) => DepotFold.Under(t, placed.transform, "Roof") || DepotFold.Under(t, placed.transform, DepotFold.Roof) || DepotFold.Under(t, placed.transform, "Wall_S") || DepotFold.Under(t, placed.transform, "Wall_W");
            Renderer[] lamps = placed.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Glows(r.transform, placed.transform) && Goes(r.transform)).ToArray();
            bool hollow = Hollow.Contains(m.Id);
            string body = hollow ? "Chunk " + m.Id : "Room";
            CheckpointBuilder.Merge(placed, t =>
            {
                if (DepotFold.Under(t, placed.transform, "Roof") || DepotFold.Under(t, placed.transform, DepotFold.Roof))
                    return DepotFold.Roof;
                foreach (string side in new[] { "Wall_N", "Wall_E", "Wall_S", "Wall_W", "Inner" })
                    if (DepotFold.Under(t, placed.transform, side))
                        return side;
                // a crown fades by itself, whoever stands below it
                foreach (string alone in new[] { "Crown" })
                    if (DepotFold.Under(t, placed.transform, alone))
                        return alone;
                return body;
            }, StorePiece, true);

            Renderer Part(string name)
            {
                foreach (Transform t in placed.transform)
                    if (t.name == name && t.TryGetComponent(out Renderer r))
                        return r;
                return null;
            }
            foreach (string name in new[] { DepotFold.Roof, "Wall_N", "Wall_E", "Wall_S", "Wall_W", "Inner", "Crown", body })
            {
                Renderer r = Part(name);
                if (r != null && !(hollow && name == body))
                    r.gameObject.AddComponent<CameraRig.FadeGroup>();
            }
            Renderer roof = Part(DepotFold.Roof);
            // only its room, not what stands before it
            Rect room = Layout.RoomOf(m);
            Vector3 middle = m.Center + Quaternion.Euler(0f, m.Yaw, 0f) * new Vector3(room.center.x, 0f, room.center.y);
            if (roof != null)
                placed.AddComponent<BuildingCutaway>().Setup(middle, m.Yaw, room.size, roof, Part("Wall_N"), Part("Inner"), null, Part("Wall_E"), Part(body), new[] { Part("Wall_S"), Part("Wall_W") }.Concat(lamps).Where(r => r != null).ToArray());
            else if (Layout.IsHouse(m) && HarborCheck.Measured(m.Model))
                notes.Add($"{m.Model} has no part Roof, it stays shut over whoever walks in");
            // the glass of the great tank breaks, the looks of a model are switched by the game
            foreach (Transform state in placed.GetComponentsInChildren<Transform>(true))
                if (state.name == "State_1")
                    state.gameObject.SetActive(false);
            if (Afloat(m.Model, m.Center))
                Loose(placed);
        }

        // Moored boats nod on the water (HarborMovers looks for them by name), so they are neither static nor part of a chunk.
        static bool Afloat(string model, Vector3 at) => at.y < -0.5f && new[] { "Ship_Rowboat", "Ship_Trawler", "Ship_Yacht", "Ship_Tug" }.Any(model.StartsWith);

        static void Loose(GameObject boat)
        {
            foreach (Transform t in boat.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        // Lit windows and lamps keep the material that glows; they stay behind as objects of their own.
        static void Glows(Transform piece, Transform to)
        {
            foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(true))
                if (r.enabled && DepotFold.Glows(r.transform, piece))
                    r.transform.SetParent(to, true);
        }

        // ----- fences -----

        static void PlaceFences(Transform level)
        {
            Transform root = Group(level, "Fences");
            var chunks = new Chunks();
            foreach (Layout.FenceLine f in Layout.Fences)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(f.Length / Layout.FenceStep));
                float part = f.Length / count, tall = HarborKit.Info(f.Piece).Size.y;
                for (int i = 0; i < count; i++)
                {
                    Vector2 at = Vector2.Lerp(f.From, f.To, (i + 0.5f) / count);
                    Transform holder = Group(root, f.Piece);
                    GameObject piece = Place(f.Piece, Vector3.zero, 0f, holder);
                    foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
                        Object.DestroyImmediate(c);
                    holder.localScale = new Vector3(part / Layout.FenceStep, 1f, 1f);
                    holder.SetPositionAndRotation(Layout.At(at.x, at.y), Quaternion.Euler(0f, f.Yaw, 0f));
                    ClipScan.Note("wall", piece);
                    Glows(holder, root);
                    Settle(piece, false);
                    Fold(holder, chunks.At(Layout.At(at.x, at.y), Chunk, true));
                    Object.DestroyImmediate(holder.gameObject);
                }
                Vector2 middle = (f.From + f.To) * 0.5f;
                Block(root, "Block fence", new Vector3(middle.x, tall * 0.5f, middle.y), new Vector3(f.Length, tall, Layout.FenceThick), f.Yaw);
            }
            chunks.Lay(root, "Chunk Fences");
        }

        // ----- dressing -----

        // what the ambience turns
        static bool Moves(string piece) => false;

        // too thin to hide anybody
        static bool Thin(string piece) => new[] { "Quay_Lamp", "Prop_Signs", "Prop_Antenna", "Prop_Laundry", "Dock_Lanterns", "Dock_Post", "Prop_Umbrella", "Wild_Lianas", "Net_Fish" }.Any(piece.StartsWith);

        static bool Green(string piece) => piece.StartsWith("Wild_Undergrowth") || piece.StartsWith("Wild_Fern") || piece.StartsWith("Wild_Reeds");

        static void PlaceDressing(Transform level)
        {
            Transform root = Group(level, "Dressing");
            foreach (Layout.Prop p in Layout.Barricades.Concat(Layout.Props))
                if (p.Variant == null && !InBuilding(new Vector2(p.X, p.Z)))
                    Place(p.Piece, OnStorey(p), p.Yaw, root);
            // small things and ferns cast no shadow (phones)
            foreach (Transform piece in root)
                foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
                    if (r.bounds.size.y < FlatPiece || Green(piece.name))
                        r.shadowCastingMode = ShadowCastingMode.Off;
            DressingGuard.Clear(root);
            ClipScan.NoteChildren("prop", root);
            MergeDressing(root, level);

            // The props of each variant under one RaidVariantMark; RaidVariants removes the whole object in raids without it.
            // The NavMesh is baked with every variant in place.
            Transform variants = Group(level, "Dressing Variants");
            foreach (var group in Layout.Props.Where(p => p.Variant != null && !InBuilding(new Vector2(p.X, p.Z))).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(variants, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (Layout.Prop p in group)
                    Settle(Place(p.Piece, OnStorey(p), p.Yaw, holder.transform), false);
                DressingGuard.Clear(holder.transform);
                ClipScan.NoteChildren("prop", holder.transform, group.Key);
                DepotFold.Merge(holder, _ => "Chunk Variant " + group.Key, StorePiece);
            }
        }

        sealed class Chunks : Dictionary<(int x, int z, bool shadows), Dictionary<Material, List<CombineInstance>>>
        {
            public Dictionary<Material, List<CombineInstance>> At(Vector3 at, float size, bool shadows)
            {
                var key = (Mathf.FloorToInt(at.x / size), Mathf.FloorToInt(at.z / size), shadows);
                if (!TryGetValue(key, out var byMaterial))
                    this[key] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                return byMaterial;
            }

            // one renderer each; the OcclusionFader leaves alone what is called Chunk
            public void Lay(Transform root, string name, System.Action<GameObject> each = null)
            {
                foreach (var pair in this.Where(p => p.Value.Count > 0).OrderBy(p => p.Key.x).ThenBy(p => p.Key.z).ThenBy(p => p.Key.shadows))
                {
                    Mesh merged = SuburbsPalette.Flatten($"{name} {pair.Key.x} {pair.Key.z}" + (pair.Key.shadows ? "" : " flat"), pair.Value);
                    StorePiece(merged);
                    GameObject go = DepotFold.Show(root, merged, SuburbsPalette.Material, pair.Key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off);
                    each?.Invoke(go);
                }
            }
        }

        // Everything still of a piece goes into the chunk of its place.
        static void Fold(Transform piece, Dictionary<Material, List<CombineInstance>> into, bool? shadows = null)
        {
            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!DepotFold.Plain(renderer, piece) || shadows != null && (renderer.shadowCastingMode != ShadowCastingMode.Off) != shadows)
                    continue;
                DepotFold.Collect(into, renderer, renderer.GetComponent<MeshFilter>().sharedMesh, renderer.localToWorldMatrix);
                DepotFold.Drop(renderer);
            }
        }

        // Low clutter becomes one mesh per chunk and shadow mode, tall pieces stay single and fade on their own.
        static void MergeDressing(Transform dressing, Transform level)
        {
            var low = new Chunks();
            foreach (Transform piece in dressing.Cast<Transform>().ToArray())
            {
                string name = piece.name;
                Settle(piece.gameObject, Moves(name));
                if (Afloat(name, piece.position))
                {
                    DepotFold.Merge(piece.gameObject, _ => "Boat", StorePiece);
                    Loose(piece.gameObject);
                    continue;
                }
                MeshRenderer[] renderers = piece.GetComponentsInChildren<MeshRenderer>(true).Where(r => DepotFold.Plain(r, piece)).ToArray();
                if (piece.GetComponentsInChildren<MeshRenderer>(true).Any(r => DepotFold.Glows(r.transform, piece)))
                    piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                if (renderers.Length == 0)
                    continue;
                // the crown of a tree hides whoever stands behind it and fades alone, its trunk does not
                if (renderers.Any(r => DepotFold.Under(r.transform, piece, "Crown")))
                {
                    foreach (MeshRenderer r in renderers.Where(r => !DepotFold.Under(r.transform, piece, "Crown")).ToArray())
                    {
                        DepotFold.Collect(low.At(piece.position, Chunk, true), r, r.GetComponent<MeshFilter>().sharedMesh, r.localToWorldMatrix);
                        DepotFold.Drop(r);
                    }
                    DepotFold.Merge(piece.gameObject, _ => "Crown", StorePiece);
                    if (!piece.TryGetComponent(out CameraRig.FadeGroup _))
                        piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }
                if (!Thin(name) && renderers.Max(r => r.bounds.max.y) - piece.position.y > TallPiece)
                {
                    DepotFold.Merge(piece.gameObject, r => DepotFold.Under(r.transform, piece, "Roof") || DepotFold.Under(r.transform, piece, DepotFold.Roof) ? DepotFold.Roof : "Piece", StorePiece);
                    if (!piece.TryGetComponent(out CameraRig.FadeGroup _))
                        piece.gameObject.AddComponent<CameraRig.FadeGroup>();
                    continue;
                }
                foreach (bool shadows in new[] { true, false })
                    if (renderers.Any(r => r != null && (r.shadowCastingMode != ShadowCastingMode.Off) == shadows))
                        Fold(piece, low.At(piece.position, Chunk, shadows), shadows);
                DepotFold.Prune(piece);
            }
            low.Lay(Group(level, "Dressing Chunks"), "Chunk");
        }

        // Crockery, papers, signs, chess boards: boxes in the colours of the kit, one mesh per chunk without shadows.
        static void PlaceSmallThings(Transform level)
        {
            Transform root = Group(level, "Small Things");
            HarborDressing.Raise(root, (key, color) => Mat("Harbor_Small_" + key, color), Chunk);
            var chunks = new Chunks();
            var upstairs = new SortedDictionary<string, (Transform storey, Dictionary<Material, List<CombineInstance>> parts)>(System.StringComparer.Ordinal);
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                if (r.transform.parent.name.Contains(" L"))
                    TakeUp(level, r, upstairs);
                else
                    DepotFold.Collect(chunks.At(r.bounds.center, Chunk, false), r, r.GetComponent<MeshFilter>().sharedMesh, r.localToWorldMatrix);
            foreach (Transform t in root.Cast<Transform>().ToArray())
                if (t.TryGetComponent(out Collider _))
                    SuburbsGeometry.NotWalkable(t.gameObject);
                else
                    Object.DestroyImmediate(t.gameObject);
            chunks.Lay(root, "Chunk Small");
            foreach (var pair in upstairs)
            {
                Mesh merged = SuburbsPalette.Flatten("Small " + pair.Key, pair.Value.parts);
                StoreStorey(merged);
                DepotFold.Show(pair.Value.storey, merged, SuburbsPalette.Material, ShadowCastingMode.Off).name = "Small Things";
            }
        }

        // What lies about on an upper storey goes with the storey of its building, or it would hang in the air as soon as
        // somebody walks below. One mesh may hold things of several buildings.
        static void TakeUp(Transform level, MeshRenderer r, SortedDictionary<string, (Transform storey, Dictionary<Material, List<CombineInstance>> parts)> into)
        {
            Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            int[] triangles = mesh.triangles;
            string storey = "L" + r.transform.parent.name[r.transform.parent.name.LastIndexOf(" L") + 2];
            foreach (var group in Enumerable.Range(0, triangles.Length / 3).GroupBy(t =>
                     {
                         Vector3 at = vertices[triangles[t * 3]];
                         return System.Array.FindIndex(Layout.Buildings, b => b.Holds(new Vector2(at.x, at.z)));
                     }))
            {
                Transform to = group.Key < 0 ? null : level.Find($"Storeys/{Layout.Buildings[group.Key].Name}/{storey}");
                if (to == null)
                {
                    notes.Add($"small things of {r.transform.parent.name} belong to no building");
                    continue;
                }
                int[] corners = group.SelectMany(t => new[] { triangles[t * 3], triangles[t * 3 + 1], triangles[t * 3 + 2] }).ToArray();
                var part = new Mesh { name = "Small", indexFormat = IndexFormat.UInt32 };
                part.SetVertices(corners.Select(i => vertices[i]).ToArray());
                part.SetNormals(corners.Select(i => normals[i]).ToArray());
                part.SetTriangles(Enumerable.Range(0, corners.Length).ToArray(), 0);
                string key = Layout.Buildings[group.Key].Name + " " + storey;
                if (!into.TryGetValue(key, out var found))
                    into[key] = found = (to, new Dictionary<Material, List<CombineInstance>>());
                DepotFold.Collect(found.parts, r, part, to.worldToLocalMatrix * r.localToWorldMatrix);
            }
        }

        // ----- beyond the edge -----

        static void PlaceBackdrop(Transform level)
        {
            Transform root = Group(level, "Backdrop");
            var chunks = new Chunks();
            foreach (Layout.Prop p in Layout.Backdrop)
            {
                GameObject piece = Place(p.Piece, p.Position, p.Yaw, root);
                foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                ClipScan.Note("prop", piece);
                Glows(piece.transform, root);
                Settle(piece, false);
                Fold(piece.transform, chunks.At(p.Position, Chunk, false));
                Object.DestroyImmediate(piece);
            }
            chunks.Lay(root, "Chunk Backdrop");
        }
    }
}
