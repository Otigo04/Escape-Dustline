using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Enemies
{
    // How his fire looks: flat scorch, glow and tongues of flame as one see-through mesh with colored corners, so a place
    // that burns is one draw call and needs no light. Everything here is only for the eye.
    static class PaulingoFlames
    {
        public static readonly Color Scorch = new Color(0.09f, 0.06f, 0.05f, 0.72f), Glow = new Color(1f, 0.42f, 0.08f, 0.55f), Root = new Color(1f, 0.44f, 0.08f, 0.95f), Tip = new Color(1f, 0.86f, 0.32f, 0.7f);
        public static readonly Color Wet = new Color(0.16f, 0.12f, 0.2f, 0.55f), Shine = new Color(1f, 0.62f, 0.16f, 0.85f);

        const int Looks = 3, Around = 20, Tongues = 17;

        public static Material Material => AbilityFx.Clear(Color.white);

        public static MeshRenderer Show(GameObject go, Mesh mesh)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // A burning place of one metre radius and one metre height.
        public static Mesh Pool(int seed)
        {
            var dice = new System.Random(seed % Looks);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());
            var made = new Corners(2 * (Around + 1) + Tongues * 5, 2 * Around * 3 + Tongues * 12);
            Disc(made, 1f, 0f, Scorch, R);
            Disc(made, 0.84f, 0.01f, Glow, R);
            for (int i = 0; i < Tongues; i++)
            {
                // evenly spread like the seeds of a sunflower
                float far = Mathf.Sqrt((i + 0.4f) / Tongues) * 0.86f, turn = i * 137.5f + R(-14f, 14f);
                Vector3 at = PowdermanMath.Turned(Vector3.forward, turn) * far;
                made.Tongue(at, R(0.09f, 0.15f), R(0.45f, 1f) * (1.1f - 0.5f * far), new Vector3(R(-0.08f, 0.08f), 0f, R(-0.08f, 0.08f)), R(0f, 90f), Root, Tip);
            }
            return made.Mesh("Burning Pool");
        }

        static void Disc(Corners made, float radius, float height, Color color, System.Func<float, float, float> random)
        {
            int middle = made.Add(new Vector3(0f, height, 0f), color);
            color.a *= 0.7f;
            for (int i = 0; i < Around; i++)
                made.Add(PowdermanMath.Turned(Vector3.forward, i * 360f / Around) * (radius * random(0.9f, 1f)) + Vector3.up * height, color);
            for (int i = 0; i < Around; i++)
                made.Triangle(middle, middle + 1 + i, middle + 1 + (i + 1) % Around);
        }

        // Corners of a mesh that is written by hand.
        public sealed class Corners
        {
            public readonly Vector3[] At;
            public readonly Color[] Colors;
            readonly int[] triangles;
            int corners, sides;

            public Corners(int vertices, int indices)
            {
                At = new Vector3[vertices];
                Colors = new Color[vertices];
                triangles = new int[indices];
            }

            public void Again() => corners = 0;

            public int Add(Vector3 at, Color color)
            {
                At[corners] = at;
                Colors[corners] = color;
                return corners++;
            }

            public void Triangle(int a, int b, int c)
            {
                triangles[sides++] = a;
                triangles[sides++] = b;
                triangles[sides++] = c;
            }

            // Four sides and a tip. rewrite: the triangles are there already.
            public void Tongue(Vector3 foot, float wide, float high, Vector3 lean, float turn, Color root, Color tip, bool rewrite = false)
            {
                int first = corners;
                for (int i = 0; i < 4; i++)
                    Add(foot + PowdermanMath.Turned(Vector3.forward, turn + i * 90f) * wide, root);
                Add(foot + lean + Vector3.up * high, tip);
                if (rewrite)
                    return;
                for (int i = 0; i < 4; i++)
                    Triangle(first + i, first + 4, first + (i + 1) % 4);
            }

            public Mesh Mesh(string name)
            {
                var uv = new Vector2[At.Length];
                var normals = new Vector3[At.Length];
                for (int i = 0; i < At.Length; i++)
                {
                    uv[i] = new Vector2(0.5f, 0.5f);
                    normals[i] = Vector3.up;
                }
                var mesh = new Mesh { name = name, vertices = At, uv = uv, normals = normals, colors = Colors, triangles = triangles };
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }

    // A band on the ground with flames on it, written anew while it is seen: the wet line, burning steps, the ring.
    public sealed class PaulingoStrip
    {
        readonly GameObject root;
        readonly Mesh mesh;
        readonly PaulingoFlames.Corners corners;
        readonly int places;
        readonly bool closed;
        readonly float lift;

        public PaulingoStrip(string name, int places, float lift, bool closed = false)
        {
            this.places = places;
            this.lift = lift;
            this.closed = closed;
            root = new GameObject(name);
            corners = new PaulingoFlames.Corners(places * 7, (places * 2 + places * 4) * 3);
            for (int i = 0; i < places; i++)
            {
                corners.Add(Vector3.zero, Color.clear);
                corners.Add(Vector3.zero, Color.clear);
                corners.Tongue(Vector3.zero, 0f, 0f, Vector3.zero, 0f, Color.clear, Color.clear);
                // an open band ends at its last place
                int here = i * 7, there = (i + 1 < places ? i + 1 : closed ? 0 : i) * 7;
                corners.Triangle(here, there, there + 1);
                corners.Triangle(here, there + 1, here + 1);
            }
            mesh = corners.Mesh(name);
            mesh.MarkDynamic();
            PaulingoFlames.Show(root, mesh);
            root.SetActive(false);
        }

        public bool Visible => root != null && root.activeSelf;

        // ground: color of the band at each place, alpha 0 for none. fire: height of the flames in metres.
        public void Show(System.Collections.Generic.IReadOnlyList<Vector3> at, int count, float half, System.Func<int, Color> ground, System.Func<int, float> fire)
        {
            if (root == null || count < 2)
                return;
            count = Mathf.Min(count, places);
            corners.Again();
            float now = Time.time;
            for (int i = 0; i < places; i++)
            {
                int k = Mathf.Min(i, count - 1);
                Vector3 p = at[k] + Vector3.up * lift;
                Vector3 way = at[closed ? (k + 1) % count : Mathf.Min(k + 1, count - 1)] - at[closed ? (k + count - 1) % count : Mathf.Max(k - 1, 0)];
                way.y = 0f;
                way = way.sqrMagnitude > 0.0001f ? way.normalized : Vector3.forward;
                var aside = new Vector3(way.z, 0f, -way.x);
                bool there = i < count;
                Color color = there ? ground(k) : Color.clear;
                float wide = half * (0.88f + 0.12f * Mathf.Sin(k * 2.3f));
                corners.Add(p - aside * wide, color);
                corners.Add(p + aside * wide, color);
                float high = there ? fire(k) : 0f;
                high *= 0.78f + 0.3f * Mathf.Sin(now * 13f + k * 1.9f);
                Vector3 foot = p + aside * (half * 0.45f * Mathf.Sin(k * 4.1f));
                corners.Tongue(foot, high > 0f ? half * 0.42f : 0f, high, way * (0.12f * Mathf.Sin(now * 9f + k)), k * 37f, PaulingoFlames.Root, PaulingoFlames.Tip, true);
            }
            mesh.vertices = corners.At;
            mesh.colors = corners.Colors;
            mesh.RecalculateBounds();
            if (!root.activeSelf)
                root.SetActive(true);
        }

        public void Hide()
        {
            if (root != null && root.activeSelf)
                root.SetActive(false);
        }

        public void Destroy()
        {
            if (root != null)
                Object.Destroy(root);
            if (mesh != null)
                Object.Destroy(mesh);
        }
    }
}
