using System.Collections.Generic;
using System.Text.RegularExpressions;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The last word on every prop a map builder sets down: nothing stands in a wall. A prop that does is moved off it, or
    // left out if there is no room beside it. Works on the models as they are, so it also holds for walls no layout knows
    // (rooms, landmarks). Every builder calls Clear on its dressing before it folds it into chunks.
    public static class DressingGuard
    {
        static readonly Regex BuildingWall = new Regex(@"^(COL_(Wall|Front|Back|Left|Right|Side|Partition|Inner|Gable|End)|Wall )");
        static readonly Regex Line = new Regex(@"^(COL_(Fence|Hedge)|fence_)");
        // green stuff may grow through a fence
        static readonly Regex Green = new Regex("Grass|Flower|Bush|Reed|Ivy|Fern|Tree|Crop|Weed|Liana|Bramble|Palm|Moss");
        // the pieces of fences and garden walls run into each other and up to the houses
        static readonly Regex LinePiece = new Regex("Fence|Hedge|Wall|Gate|Barrier|Pipe");

        const float Big = 2.5f;

        // The walls of the scene, without those of the props under except.
        public static List<WallCut.Wall> Walls(Transform except, bool lines)
        {
            var list = new List<WallCut.Wall>();
            foreach (BoxCollider box in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude))
            {
                if (box.isTrigger || except != null && box.transform.IsChildOf(except) || !(BuildingWall.IsMatch(box.name) || lines && Line.IsMatch(box.name)))
                    continue;
                WallCut.Wall? wall = WallCut.Of(box.transform.localToWorldMatrix, box.center, box.size);
                if (wall != null)
                    list.Add(wall.Value);
            }
            return list;
        }

        // ----- the finished map (MapAudit) -----

        static readonly Regex Dressing = new Regex("Dressing|Chunk|Small Things|Yard|Pieces");
        static readonly Regex NotDressing = new Regex("^(Buildings|Storeys|Edge|Colliders|Quay|Tunnel)$|Ramp|Lake|Chunk Floor|Ground|Forest|Chunk Edge");

        static bool Under(Transform t, Regex name)
        {
            for (; t != null; t = t.parent)
                if (name.IsMatch(t.name))
                    return true;
            return false;
        }

        public static bool IsDressing(Transform t) => t.name.StartsWith("Chunk Inside") || Under(t, Dressing) && !Under(t, NotDressing);

        // A landmark in one piece (Place_Kennels, Town_Theatre) is drawn by a chunk that hangs right beside its own walls. The
        // furniture of a house is a chunk of its own and stays checked.
        public static bool SameModel(Transform drawn, Transform wall) =>
            drawn.name.StartsWith("Chunk ") && !drawn.name.StartsWith("Chunk Inside") && wall.parent != null && drawn.parent == wall.parent;

        // The walls of buildings: those of a prop (a bus stop, a stall) are drawn by the same chunk as the prop.
        public static List<(BoxCollider box, WallCut.Wall wall)> BuildingWalls()
        {
            var list = new List<(BoxCollider, WallCut.Wall)>();
            foreach (BoxCollider box in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude))
            {
                if (box.isTrigger || !BuildingWall.IsMatch(box.name) || Under(box.transform, Dressing))
                    continue;
                WallCut.Wall? wall = WallCut.Of(box.transform.localToWorldMatrix, box.center, box.size);
                if (wall != null)
                    list.Add((box, wall.Value));
            }
            return list;
        }

        // The fences of a map are dressing themselves.
        static IEnumerable<WallCut.Wall> Lines(Transform dressing)
        {
            foreach (BoxCollider box in dressing.GetComponentsInChildren<BoxCollider>(false))
            {
                Transform piece = PieceOf(box.transform, dressing);
                if (box.isTrigger || !box.name.StartsWith("COL_") || !Regex.IsMatch(piece.name, "Fence|Hedge|Wall_"))
                    continue;
                WallCut.Wall? wall = WallCut.Of(box.transform.localToWorldMatrix, box.center, box.size);
                if (wall != null)
                    yield return wall.Value;
            }
        }

        static Transform PieceOf(Transform t, Transform root)
        {
            while (t.parent != null && t.parent != root)
                t = t.parent;
            return t;
        }

        public static void Clear(Transform dressing)
        {
            List<WallCut.Wall> walls = Walls(dressing, false), lines = Walls(dressing, true);
            lines.AddRange(Lines(dressing));
            var said = new List<string>();
            for (int i = dressing.childCount - 1; i >= 0; i--)
            {
                Transform piece = dressing.GetChild(i);
                if (LinePiece.IsMatch(piece.name))
                    continue;
                List<Vector3> corners = Corners(piece, out Bounds bounds);
                if (corners.Count == 0)
                    continue;
                bounds.Expand(WallCut.Farthest * 2f);
                List<WallCut.Wall> near = (Green.IsMatch(piece.name) ? walls : lines).FindAll(w => w.Bounds.Intersects(bounds));
                if (near.Count == 0)
                    continue;
                Vector3? shift = WallCut.WayOut(near, corners);
                if (shift == Vector3.zero)
                    continue;
                Vector3 at = piece.position;
                if (shift == null)
                {
                    // something this big was put here on purpose: a person has to look
                    if (Mathf.Max(bounds.size.x, bounds.size.z) - WallCut.Farthest * 2f > Big)
                    {
                        Debug.LogWarning(System.FormattableString.Invariant($"{dressing.name}: {piece.name} stands in a wall at ({at.x:0.0}, {at.y:0.0}, {at.z:0.0}) and finds no room beside it"), piece);
                        continue;
                    }
                    said.Add(System.FormattableString.Invariant($"{piece.name} left out at ({at.x:0.0}, {at.y:0.0}, {at.z:0.0})"));
                    Object.DestroyImmediate(piece.gameObject);
                    continue;
                }
                piece.position = at + shift.Value;
                said.Add(System.FormattableString.Invariant($"{piece.name} moved {shift.Value.magnitude:0.00} m at ({at.x:0.0}, {at.y:0.0}, {at.z:0.0})"));
            }
            if (said.Count > 0)
                Debug.Log($"{dressing.name}: {said.Count} props stood in a wall\n" + string.Join("\n", said));
        }

        // What stands in a building the player can enter belongs to the building, not to the chunk of the ground around it:
        // it has to go with the hole the OcclusionFader opens (OcclusionFader.Houses: "Interior"). Moves it there; merge
        // folds what came together in one building into one renderer of this name. Call after Clear, before the chunks.
        public static void Indoors(Transform dressing, System.Action<GameObject, string> merge)
        {
            BuildingCutaway[] buildings = Object.FindObjectsByType<BuildingCutaway>(FindObjectsInactive.Exclude);
            var rooms = new Dictionary<BuildingCutaway, Transform>();
            for (int i = dressing.childCount - 1; i >= 0; i--)
            {
                Transform piece = dressing.GetChild(i);
                BuildingCutaway house = System.Array.Find(buildings, b => CutawayMath.Inside(b.Center, b.Yaw, b.Size, piece.position, -0.1f));
                if (house == null || LinePiece.IsMatch(piece.name) || piece.position.y > house.transform.position.y + CutawayMath.RoomMaxHeight)
                    continue;
                if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(piece.gameObject))
                    UnityEditor.PrefabUtility.UnpackPrefabInstance(piece.gameObject, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
                if (!rooms.TryGetValue(house, out Transform room))
                {
                    rooms[house] = room = new GameObject("Interior").transform;
                    room.SetParent(house.transform, false);
                }
                piece.SetParent(room, true);
            }
            foreach (var pair in rooms)
            {
                merge(pair.Value.gameObject, "Chunk Inside " + pair.Key.name);
                foreach (Renderer r in pair.Value.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        static List<Vector3> Corners(Transform piece, out Bounds bounds)
        {
            var list = new List<Vector3>();
            bounds = default;
            foreach (MeshRenderer r in piece.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled || r.name.StartsWith("COL_") || !r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                bounds = list.Count == 0 ? r.bounds : Joined(bounds, r.bounds);
                Matrix4x4 place = r.localToWorldMatrix;
                Vector3[] vertices = filter.sharedMesh.vertices;
                foreach (int index in filter.sharedMesh.triangles)
                    list.Add(place.MultiplyPoint3x4(vertices[index]));
            }
            return list;
        }

        static Bounds Joined(Bounds a, Bounds b)
        {
            a.Encapsulate(b);
            return a;
        }
    }
}
