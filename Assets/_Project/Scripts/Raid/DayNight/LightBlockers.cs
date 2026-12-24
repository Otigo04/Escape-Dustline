using System.Collections.Generic;
using Dustline.CameraRig;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // What stops the flashlight. The walls one sees are no use for that: those between the camera and the room are cut down
    // or gone, roofs too, and inner walls are drawn only knee-high to a man. So the colliders decide, like for sight and
    // bullets: every wall around the player becomes a plain box in one invisible mesh, and every door leaf a box that swings
    // with it. Only the flashlight's shadow map draws them (rendering layer), the sun knows nothing of them.
    // One draw call for all walls, one for each door near him.
    public sealed class LightBlockers
    {
        public const uint Layer = 1u << 6;
        // the lamp hangs this high over his feet (PlayerFlashlight.Mount), walls must reach over it
        public const float LampHeight = 3f;
        const float Around = PlayerFlashlight.Range + 3f, UpDown = 6f;
        // lower things let it pass over them
        const float LowTop = 2f;
        const float LookSeconds = 0.25f, StaleSeconds = 1.5f, Moved = 2.5f;

        // An upright box: middle, half of its two sides along the ground, from Bottom to Top.
        public struct Block
        {
            public Vector3 Middle, A, B;
            public float Bottom, Top;
        }

        readonly Transform player;
        readonly Collider[] found = new Collider[2048];
        readonly List<Vector3> corners = new List<Vector3>();
        readonly List<int> triangles = new List<int>();
        readonly Dictionary<Collider, Renderer> doors = new Dictionary<Collider, Renderer>();
        readonly List<Mesh> doorMeshes = new List<Mesh>();
        readonly Dictionary<Collider, bool> counts = new Dictionary<Collider, bool>();
        GameObject walls;
        Mesh mesh;
        Material material;
        Vector3 builtAt;
        float nextLook, builtTime = float.NegativeInfinity;

        public LightBlockers(Transform who) => player = who;

        // The box that stands for a collider while the player's feet are at this height, or false if light goes past it.
        public static bool Of(Matrix4x4 toWorld, Vector3 centre, Vector3 size, float feet, out Block block)
        {
            block = default;
            Vector3 x = toWorld.MultiplyVector(new Vector3(size.x * 0.5f, 0f, 0f)), y = toWorld.MultiplyVector(new Vector3(0f, size.y * 0.5f, 0f)), z = toWorld.MultiplyVector(new Vector3(0f, 0f, size.z * 0.5f));
            // models are built lying down: any of the three can be the upright one
            Vector3 up = Mathf.Abs(y.normalized.y) > 0.95f ? y : Mathf.Abs(z.normalized.y) > 0.95f ? z : x;
            // a ramp
            if (Mathf.Abs(up.normalized.y) <= 0.95f)
                return false;
            Vector3 a = up == x ? y : x, b = up == z ? y : z;
            a.y = b.y = 0f;
            Vector3 middle = toWorld.MultiplyPoint3x4(centre);
            float half = Mathf.Abs(up.y), top = middle.y + half, bottom = middle.y - half, lamp = feet + LampHeight;
            float la = a.magnitude, lb = b.magnitude;
            if (la < 0.01f || lb < 0.01f || Mathf.Max(la, lb) > 35f)
                return false;

            // the boards he stands on upstairs: no light on the street through them
            if (top - bottom <= 0.6f && la * lb * 4f >= 2f && bottom > 0.8f && top > feet - 0.7f && top < feet + 0.3f)
            {
                block = new Block { Middle = middle, A = a, B = b, Bottom = Mathf.Min(bottom, top - 0.12f), Top = top - 0.1f };
                return true;
            }
            if (top < feet + LowTop || bottom > lamp + 0.3f)
                return false;

            // a little inside the wall one sees, or that would lie in its own shadow; longer, so corners are tight
            const float Inset = 0.05f, Longer = 0.06f;
            bool solid = Mathf.Min(la, lb) > 0.6f;
            float wantA = solid || la <= lb ? la - Mathf.Min(Inset, la * 0.3f) : la + Longer, wantB = solid || lb < la ? lb - Mathf.Min(Inset, lb * 0.3f) : lb + Longer;
            block = new Block
            {
                Middle = middle, A = a * (wantA / la), B = b * (wantB / lb),
                Bottom = bottom < feet + 0.5f ? bottom - 0.3f : bottom, Top = Mathf.Max(top, lamp + 0.5f)
            };
            return true;
        }

        public void Show(bool on)
        {
            if (walls != null)
                walls.SetActive(on);
            foreach (var pair in doors)
                if (pair.Value != null)
                    pair.Value.enabled = on;
            if (on)
                nextLook = 0f;
        }

        // Every frame while the lamp is on.
        public void Follow(float feet)
        {
            if (Time.time < nextLook)
                return;
            nextLook = Time.time + LookSeconds;
            Vector3 at = player.position;
            // something may have been blown up or opened since
            if ((at - builtAt).sqrMagnitude < Moved * Moved && Mathf.Abs(at.y - builtAt.y) < 0.8f && Time.time - builtTime < StaleSeconds)
                return;
            builtAt = at;
            builtTime = Time.time;
            Build(at, feet);
        }

        void Build(Vector3 at, float feet)
        {
            if (walls == null)
            {
                var shader = Resources.Load<Shader>("Fx/LightBlock");
                if (shader == null)
                    return;
                material = new Material(shader) { name = "Light Block" };
                mesh = new Mesh { name = "Light Blockers" };
                mesh.MarkDynamic();
                walls = new GameObject("Light Blockers");
                Dress(walls, mesh);
            }

            corners.Clear();
            triangles.Clear();
            if (counts.Count > 6000)
                counts.Clear();
            int count = Physics.OverlapBoxNonAlloc(at, new Vector3(Around, UpDown, Around), found, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!(found[i] is BoxCollider box))
                    continue;
                if (!counts.TryGetValue(box, out bool stops))
                    counts[box] = stops = Stops(box);
                if (!stops || doors.ContainsKey(box) || !Of(box.transform.localToWorldMatrix, box.center, box.size, feet, out Block block))
                    continue;
                if (box.GetComponentInParent<SwingDoor>() != null)
                    HangDoor(box, block);
                else
                    Add(block, corners, triangles, Matrix4x4.identity);
            }

            mesh.Clear();
            mesh.indexFormat = corners.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(corners);
            mesh.SetTriangles(triangles, 0);
        }

        static bool Stops(BoxCollider box) =>
            box.attachedRigidbody == null && !box.name.StartsWith("Boundary") && !box.name.StartsWith("Water Edge") &&
            box.GetComponentInParent<Enemies.RangedEnemy>() == null && box.GetComponentInParent<Player.PlayerController>() == null;

        // It swings with the leaf, so its corners are kept in the leaf's own space. While a door swings its collider is off.
        void HangDoor(BoxCollider box, in Block block)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            Add(block, points, faces, box.transform.worldToLocalMatrix);
            var leaf = new Mesh { name = "Light Blocker Door" };
            leaf.SetVertices(points);
            leaf.SetTriangles(faces, 0);
            doorMeshes.Add(leaf);
            var go = new GameObject("Light Blocker");
            go.transform.SetParent(box.transform, false);
            doors[box] = Dress(go, leaf);
        }

        Renderer Dress(GameObject go, Mesh shape)
        {
            // the camera's fader leaves it alone
            go.AddComponent<StaysSolid>();
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            r.receiveShadows = false;
            r.renderingLayerMask = Layer;
            return r;
        }

        static readonly int[] Faces = { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5, 2, 6, 7, 2, 7, 3, 0, 1, 5, 0, 5, 4 };

        static void Add(in Block block, List<Vector3> points, List<int> faces, Matrix4x4 to)
        {
            int start = points.Count;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = block.Middle + block.A * ((i & 1) * 2 - 1) + block.B * ((i >> 2 & 1) * 2 - 1);
                p.y = (i >> 1 & 1) == 0 ? block.Bottom : block.Top;
                points.Add(to.MultiplyPoint3x4(p));
            }
            foreach (int index in Faces)
                faces.Add(start + index);
        }

        public void Drop()
        {
            if (walls != null)
                Object.Destroy(walls);
            if (mesh != null)
                Object.Destroy(mesh);
            if (material != null)
                Object.Destroy(material);
            foreach (Mesh leaf in doorMeshes)
                Object.Destroy(leaf);
            doorMeshes.Clear();
            doors.Clear();
        }
    }
}
