using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.EditorTools
{
    // Everything that stands around the wall: the places one walks into, fences and hedges, the cars that wait for the tank,
    // the dressing in merged chunks, and what is only to be seen beyond the edge.
    public static partial class CheckpointBuilder
    {
        const float PlazaHeight = 0.0146f;
        const float Chunk = 32f, TallPiece = 2.6f, FlatPiece = 1.4f;

        // one walks through or below these, their bodies never fade as a whole
        static readonly string[] Hollow = { "canopy", "bridge", "plaza", "bandstand", "kennels", "market", "farm", "mail_plane", "ferris_wheel" };

        // ----- places -----

        // The houses are built for the camera (tools/blender/checkpoint/places.py): their walls to the south and west are low,
        // what is above goes away together with the roof while somebody is inside. Inner walls turn to ghosts.
        static void PlaceLandmarks(Transform level)
        {
            Transform root = Group(level, "Places");
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (m.Id != "eye")
                    Step("place " + m.Id, () => PlaceLandmark(root, m));
            root.gameObject.AddComponent<PlaceMovers>();
        }

        static void PlaceLandmark(Transform root, Layout.Landmark m)
        {
            GameObject placed = Place(m.Model, m.Center, m.Yaw, root);
            if (m.Id == "plaza")
            {
                // pressed flat: its paving just above the roads that lead into it, the petals on it at the top of the floor
                Bounds built = BoundsOf(placed);
                float squeeze = (MapFloor.Top - PlazaHeight) / built.size.y;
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
            Merge(placed, t =>
            {
                if (DepotFold.Under(t, placed.transform, "Roof") || DepotFold.Under(t, placed.transform, DepotFold.Roof))
                    return DepotFold.Roof;
                foreach (string side in new[] { "Wall_N", "Wall_E", "Wall_S", "Wall_W", "Inner" })
                    if (DepotFold.Under(t, placed.transform, side))
                        return side;
                // the arch of the bridge stands behind the road and fades by itself, so does the crown over whoever is below the tree
                foreach (string alone in new[] { "Arch", "Crown" })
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
            foreach (string name in new[] { DepotFold.Roof, "Wall_N", "Wall_E", "Wall_S", "Wall_W", "Inner", "Arch", "Crown", body })
            {
                Renderer r = Part(name);
                if (r != null && !(hollow && name == body))
                    r.gameObject.AddComponent<CameraRig.FadeGroup>();
            }
            Renderer roof = Part(DepotFold.Roof);
            // only its room, not the forecourt or the race of the mill
            Rect room = Layout.RoomOf(m);
            Vector3 middle = m.Center + Quaternion.Euler(0f, m.Yaw, 0f) * new Vector3(room.center.x, 0f, room.center.y);
            if (roof != null)
                placed.AddComponent<BuildingCutaway>().Setup(middle, m.Yaw, room.size, roof, Part("Wall_N"), Part("Inner"), null, Part("Wall_E"), Part(body), new[] { Part("Wall_S"), Part("Wall_W") }.Concat(lamps).Where(r => r != null).ToArray());
            else if (Layout.IsHouse(m) && m.Id != "farm" && CheckpointCheck.Measured(m.Model))
                notes.Add($"{m.Model} has no part Roof, it stays shut over whoever walks in");
            // the shed burns down, the looks of a model are switched by the event
            foreach (Transform state in placed.GetComponentsInChildren<Transform>(true))
                if (state.name == "State_1")
                    state.gameObject.SetActive(false);
        }

        // DepotFold.Merge, but every look of a model (State_0, State_1) stays an object of its own with all that belongs to it,
        // so the game can switch it.
        public static void Merge(GameObject piece, System.Func<Transform, string> groupOf, System.Action<Mesh> store, bool still)
        {
            string StateOf(Transform t)
            {
                for (; t != null && t != piece.transform; t = t.parent)
                    if (t.name.StartsWith("State_") && t.name.Length > 6)
                        return t.name.Substring(0, 7);
                return null;
            }

            // colliders and lamps of a look, before the empty rest is thrown away. A collider outside of the looks says by its
            // last number which one it belongs to (COL_Shed_1).
            Transform[] all = piece.GetComponentsInChildren<Transform>(true);
            bool looks = all.Any(t => StateOf(t) != null);
            string StateOfAny(Transform t)
            {
                string[] name = t.name.Split('.')[0].Split('_');
                string last = name[name.Length - 1];
                return StateOf(t) ?? (looks && name[0] == "COL" && (last == "0" || last == "1") ? "State_" + last : null);
            }
            var belongs = new List<(Transform part, string state)>();
            foreach (Transform t in all)
                if (StateOfAny(t) is string state && (t.TryGetComponent(out Collider _) || t.TryGetComponent(out MeshRenderer lamp) && DepotFold.Glows(t, piece.transform)))
                    belongs.Add((t, state));
            DepotFold.Merge(piece, r => StateOf(r.transform) is string state ? "Look " + state : groupOf(r.transform), store, still);
            if (!piece.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("Look State_")) && belongs.Count == 0)
                return;
            foreach (string state in new[] { "State_0", "State_1", "State_2" })
            {
                Transform look = piece.transform.Cast<Transform>().FirstOrDefault(t => t.name == "Look " + state);
                (Transform part, string state)[] own = belongs.Where(b => b.state == state && b.part != null).ToArray();
                if (look == null && own.Length == 0)
                    continue;
                Transform holder = Group(piece.transform, state);
                if (look != null)
                {
                    look.SetParent(holder, true);
                    look.name = "Body";
                    GameObjectUtility.SetStaticEditorFlags(look.gameObject, 0);
                }
                foreach (var b in own)
                    b.part.SetParent(holder, true);
            }
            // the empty shells of the model must not answer to the same names
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true).Reverse().ToArray())
                if (t != null && t.name.StartsWith("State_") && t.parent != piece.transform && t.childCount == 0 && t.GetComponents<Component>().Length == 1)
                    Object.DestroyImmediate(t.gameObject);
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
                float part = f.Length / count, tall = CheckpointKit.Info(f.Piece).Size.y;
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
                // the model has its posts at the start and in the middle: the run ends with one of its own, at a gate or a corner
                if (f.Piece == "Post_Fence_4")
                {
                    // local x runs to the east, or to the south on a line that runs north
                    Vector2 end = f.Yaw == 0f ? (f.From.x > f.To.x ? f.From : f.To) : f.From.y < f.To.y ? f.From : f.To;
                    Transform holder = Group(root, "Post_Fence_End");
                    var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(post.GetComponent<Collider>());
                    post.transform.SetParent(holder, false);
                    post.transform.localPosition = new Vector3(-0.065f, 1.15f, 0f);
                    post.transform.localScale = new Vector3(0.13f, 2.3f, 0.13f);
                    post.GetComponent<Renderer>().sharedMaterial = WallStone(0);
                    holder.SetPositionAndRotation(Layout.At(end.x, end.y), Quaternion.Euler(0f, f.Yaw, 0f));
                    Fold(holder, chunks.At(Layout.At(end.x, end.y), Chunk, true));
                    Object.DestroyImmediate(holder.gameObject);
                }
                Vector2 middle = (f.From + f.To) * 0.5f;
                Block(root, "Block fence", new Vector3(middle.x, tall * 0.5f, middle.y), new Vector3(f.Length, tall, Layout.FenceThick), f.Yaw);
            }
            chunks.Lay(root, "Chunk Fences");
        }

        // ----- the cars on the way of the tank -----

        // Each of its own and named by its place in the list (Breakthrough looks for "Crush 0"). The NavMesh runs through below:
        // a car carves itself out while it stands.
        static void PlaceCrushables(Transform level)
        {
            Transform root = Group(level, "Crushable Cars");
            for (int i = 0; i < Layout.CrushableCars.Length; i++)
            {
                Layout.CrushableCar car = Layout.CrushableCars[i];
                Transform holder = Group(root, "Crush " + i);
                holder.SetPositionAndRotation(car.Position, Quaternion.Euler(0f, car.Yaw, 0f));
                GameObject piece = Place(car.Model, car.Position, car.Yaw, holder);
                ClipScan.Note("prop", piece);
                Settle(piece, false);
                DepotFold.Merge(piece, _ => "Body", StorePiece, false);
                foreach (Transform t in holder.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                    if (t.TryGetComponent(out Collider _))
                        LeaveOut(t.gameObject);
                }
                Vector3 size = CheckpointKit.Info(car.Model).Size;
                var carve = holder.gameObject.AddComponent<NavMeshObstacle>();
                carve.shape = NavMeshObstacleShape.Box;
                carve.center = Vector3.up * (size.y * 0.5f);
                carve.size = size;
                carve.carving = true;
            }
        }

        // ----- dressing -----

        // stands in the wall or in the tower and belongs to that building
        static bool InBuilding(Layout.Prop p) => CheckpointPlan.SectionAt(p.X, p.Z) != null || Layout.InTower(p.X, p.Z);

        // what an event breaks or a mechanic turns, by name: the arm of a barrier, the wheel on the mast of the escape line
        static bool Moves(string piece) => piece == "Post_Barrier" || piece == "Place_CableMast";

        // too thin to hide anybody
        static bool Thin(string piece) => new[] { "Post_Lamp", "Post_Signs", "Post_Loudspeaker", "Post_FlagRow", "Far_Signpost", "Far_Lampions", "Camp_Washing" }.Any(piece.StartsWith);

        static bool Flower(string piece) => piece.StartsWith("Strip_Poppies") || piece.StartsWith("Strip_Grass");

        static void PlaceDressing(Transform level)
        {
            Transform root = Group(level, "Dressing");
            foreach (Layout.Prop p in Layout.Barricades.Concat(Layout.LineMasts()).Append(Layout.RaftRope).Concat(Layout.Props))
                if (p.Variant == null && p.Piece != OldTrack && !InBuilding(p))
                    Place(p.Piece, OnStorey(p.Position), p.Yaw, root);
            foreach (Layout.Prop p in Layout.Piers)
                foreach (Collider c in Place(p.Piece, p.Position, p.Yaw, root).GetComponentsInChildren<Collider>(true))
                    // to look at: the edge of the river runs before it
                    Object.DestroyImmediate(c);
            // small things and flowers cast no shadow (phones)
            foreach (Transform piece in root)
                foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
                    if (r.bounds.size.y < FlatPiece || Flower(piece.name))
                        r.shadowCastingMode = ShadowCastingMode.Off;
            DressingGuard.Clear(root);
            ClipScan.NoteChildren("prop", root);
            MergeDressing(root, level);

            // The props of each variant under one RaidVariantMark; RaidVariants removes the whole object in raids without it.
            // The NavMesh is baked with every variant in place.
            Transform variants = Group(level, "Dressing Variants");
            foreach (var group in Layout.Props.Where(p => p.Variant != null && !InBuilding(p)).GroupBy(p => p.Variant))
            {
                var holder = new GameObject("Variant " + group.Key);
                holder.transform.SetParent(variants, false);
                holder.AddComponent<RaidVariantMark>().Variant = group.Key;
                foreach (Layout.Prop p in group)
                    Settle(Place(p.Piece, OnStorey(p.Position), p.Yaw, holder.transform), false);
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
            CheckpointDressing.Raise(root, (key, color) => Mat("Checkpoint_" + key, color), Chunk);
            var chunks = new Chunks();
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                DepotFold.Collect(chunks.At(r.bounds.center, Chunk, false), r, r.GetComponent<MeshFilter>().sharedMesh, r.localToWorldMatrix);
            foreach (Transform t in root.Cast<Transform>().ToArray())
                if (t.TryGetComponent(out Collider _))
                    SuburbsGeometry.NotWalkable(t.gameObject);
                else
                    Object.DestroyImmediate(t.gameObject);
            chunks.Lay(root, "Chunk Small");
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
