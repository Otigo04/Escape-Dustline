using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // The places of the camp nobody has to build: fire place, workshop corner, supplies, garden, laundry, lamps.
    // The model Resources/Camp/Camp_Dressing (tools/blender/camp/dressing.py) holds every piece at its place on the plot:
    // "Piece_Solid_*" is walked around, "Piece_Open_*" (a roof on posts, a string of lights) is not. The whole plot stays
    // free to build on: a piece goes away while something stands on it or right beside it, and comes back afterwards.
    public class CampDressing
    {
        public const string Resource = "Camp/Camp_Dressing";
        const float Chunk = 16f;

        public class Piece
        {
            public string Name;
            public bool Solid;
            // on the ground, in meters
            public Rect Area;
            public bool Visible;
            // a roof to stand under: it fades like a building
            public bool Roof;
            internal Transform Source;
            internal GameObject Collider;
        }

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<RectInt> blocked = new List<RectInt>();
        readonly Transform parent;
        GameObject merged;

        public IReadOnlyList<Piece> Pieces => pieces;

        // The cells the visible solid pieces stand on, for the paths and the settlers.
        public IReadOnlyList<RectInt> Blocked => blocked;

        public int RendererCount => merged == null ? 0 : CampMerge.CountRenderers(merged.transform);

        public CampDressing(Transform parent, GameObject model)
        {
            this.parent = parent;
            GameObject source = Object.Instantiate(model, parent);
            source.name = "Pieces";
            source.transform.SetPositionAndRotation(Vector3.zero, model.transform.rotation);
            source.SetActive(false);

            foreach (Transform t in source.transform)
            {
                if (!t.name.StartsWith("Piece_", System.StringComparison.Ordinal))
                    continue;

                var piece = new Piece { Name = t.name, Solid = t.name.StartsWith("Piece_Solid", System.StringComparison.Ordinal), Roof = t.name.EndsWith("Roof", System.StringComparison.Ordinal), Source = t };
                Bounds world = BoundsOf(t, Matrix4x4.identity);
                piece.Area = Rect.MinMaxRect(world.min.x, world.min.z, world.max.x, world.max.z);
                if (piece.Solid)
                    piece.Collider = BuildCollider(t);
                pieces.Add(piece);
            }
        }

        // The ground a building needs around it: a hand's width beside a decoration, room to walk around everything with a
        // door, and more in front of the door. Rotation in quarter turns: 0 opens toward -z, 1 -x, 2 +z, 3 +x.
        public static Rect KeepClear(RectInt rect, int rotation, bool hasDoor)
        {
            float side = hasDoor ? 0.7f : 0.05f, front = hasDoor ? 1.8f : side;
            float left = side, right = side, near = side, far = side;
            switch (((rotation % 4) + 4) % 4)
            {
                case 1: left = front; break;
                case 2: far = front; break;
                case 3: right = front; break;
                default: near = front; break;
            }

            return Rect.MinMaxRect(rect.xMin - left, rect.yMin - near, rect.xMax + right, rect.yMax + far);
        }

        public void Apply(IReadOnlyList<Rect> taken)
        {
            bool changed = merged == null;
            foreach (Piece piece in pieces)
            {
                bool visible = true;
                foreach (Rect rect in taken)
                    visible &= !rect.Overlaps(piece.Area);
                changed |= visible != piece.Visible;
                piece.Visible = visible;
            }

            if (changed)
                Rebuild();
        }

        public bool Blocks(Vector2Int cell)
        {
            foreach (RectInt rect in blocked)
                if (rect.Contains(cell))
                    return true;
            return false;
        }

        // The visible pieces as a few meshes: the parts are copied and merged like a building.
        void Rebuild()
        {
            if (merged != null)
            {
                merged.SetActive(false);
                Dispose(merged);
            }

            merged = new GameObject("Dressing");
            merged.transform.SetParent(parent, false);
            blocked.Clear();
            Transform low = Child("Copies"), roofs = Child("Roofs");
            foreach (Piece piece in pieces)
            {
                if (piece.Collider != null)
                    piece.Collider.SetActive(piece.Visible);
                if (!piece.Visible)
                    continue;

                Transform copy = Object.Instantiate(piece.Source, piece.Roof ? roofs : low);
                copy.SetPositionAndRotation(piece.Source.position, piece.Source.rotation);
                if (piece.Solid)
                    blocked.Add(CellsOf(piece.Area));
            }

            CampMerge.Options options = CampMerge.Options.Scenery(Chunk);
            options.NoShadowHeight = 0.3f;
            // Small things never fade: a whole chunk of them would turn into ghosts because of one lamp. The OcclusionFader
            // leaves everything alone that is called ground.
            foreach (MeshRenderer renderer in CampMerge.Merge(low, merged.transform, options).Created)
                renderer.name = "Ground " + renderer.name;
            Dispose(low.gameObject);

            CampMerge.Merge(roofs, roofs, CampMerge.Options.Building);
            roofs.gameObject.AddComponent<Dustline.CameraRig.FadeGroup>();
        }

        Transform Child(string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(merged.transform, false);
            return t;
        }

        // The cells a piece really fills: one that only reaches a little into a cell leaves it free.
        public static RectInt CellsOf(Rect area)
        {
            const float slack = 0.25f;
            int x0 = Mathf.FloorToInt(area.xMin + slack), z0 = Mathf.FloorToInt(area.yMin + slack);
            int x1 = Mathf.CeilToInt(area.xMax - slack), z1 = Mathf.CeilToInt(area.yMax - slack);
            return new RectInt(x0, z0, Mathf.Max(1, x1 - x0), Mathf.Max(1, z1 - z0));
        }

        GameObject BuildCollider(Transform piece)
        {
            // the box turns with the piece
            Bounds local = BoundsOf(piece, piece.worldToLocalMatrix);
            var go = new GameObject("Collider " + piece.name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(piece.position, piece.rotation);
            var box = go.AddComponent<BoxCollider>();
            Vector3 scale = piece.lossyScale;
            box.center = Vector3.Scale(local.center, scale);
            box.size = Vector3.Scale(local.size, scale);
            return go;
        }

        // Box of all meshes below t in the given space. Worked out from the meshes: the source is switched off, and a
        // renderer that never was active has no bounds yet.
        static Bounds BoundsOf(Transform t, Matrix4x4 space)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (MeshFilter filter in t.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;

                Matrix4x4 matrix = space * filter.transform.localToWorldMatrix;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? mesh.min.x : mesh.max.x, (i & 2) == 0 ? mesh.min.y : mesh.max.y, (i & 4) == 0 ? mesh.min.z : mesh.max.z);
                    Vector3 p = matrix.MultiplyPoint3x4(corner);
                    if (first)
                        bounds = new Bounds(p, Vector3.zero);
                    else
                        bounds.Encapsulate(p);
                    first = false;
                }
            }

            return bounds;
        }

        static void Dispose(Object target)
        {
            if (Application.isPlaying)
                Object.Destroy(target);
            else
                Object.DestroyImmediate(target);
        }
    }
}
