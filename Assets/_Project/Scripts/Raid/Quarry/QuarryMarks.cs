using Dustline.Enemies;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // The red zone of a blast: a disc on the lower storey and, where the zone reaches over the edge of the upper one, the
    // slice of it up there. The part of the lower disc under the terrace is hidden by the rock.
    public sealed class BlastMark
    {
        const float Lift = 0.08f;

        readonly Mark low;
        readonly GameObject high;
        readonly Vector3 center;
        readonly float radius;

        // edge: how far from the middle the upper storey begins, along way. Not below the radius: there is none.
        public BlastMark(Transform parent, Vector3 center, float radius, Vector3 way, float edge, float rise)
        {
            this.center = center + Vector3.up * 0.02f;
            this.radius = radius;
            low = Mark.Disc(QuarryModels.Red);
            if (rise <= 0f || edge >= radius - 0.05f)
                return;
            high = new GameObject("Blast Zone Upper");
            high.transform.SetParent(parent, false);
            high.transform.SetPositionAndRotation(center + Vector3.up * (rise + Lift), Quaternion.LookRotation(way));
            high.AddComponent<MeshFilter>().sharedMesh = Slice(radius, edge);
            var renderer = high.AddComponent<MeshRenderer>();
            Color color = QuarryModels.Red;
            color.a = 0.45f;
            renderer.sharedMaterial = AbilityFx.Clear(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            high.SetActive(false);
        }

        // The part of a circle beyond a line across +z.
        static Mesh Slice(float radius, float edge)
        {
            const int Steps = 16;
            float half = Mathf.Acos(Mathf.Clamp(edge / radius, -1f, 1f));
            var vertices = new Vector3[Steps + 1];
            var uv = new Vector2[Steps + 1];
            var normals = new Vector3[Steps + 1];
            var triangles = new int[(Steps - 1) * 3];
            for (int i = 0; i <= Steps; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)Steps);
                vertices[i] = new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius);
                uv[i] = new Vector2(0.5f, 0.5f);
                normals[i] = Vector3.up;
                if (i < 1 || i >= Steps)
                    continue;
                triangles[(i - 1) * 3 + 1] = i;
                triangles[(i - 1) * 3 + 2] = i + 1;
            }
            var colors = new Color[Steps + 1];
            for (int i = 0; i <= Steps; i++)
                colors[i] = Color.white;
            var mesh = new Mesh { name = "Blast Slice", vertices = vertices, uv = uv, normals = normals, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Show(float filled)
        {
            low.ShowDisc(center, radius, filled);
            // it blinks faster and faster
            if (high != null)
                high.SetActive(filled < 0.15f || Mathf.Repeat(filled * filled * 14f, 1f) < 0.65f);
        }

        public void Hide()
        {
            low.Hide();
            if (high != null)
                high.SetActive(false);
        }

        public void Destroy()
        {
            low.Destroy();
            if (high == null)
                return;
            Object.Destroy(high.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(high);
        }
    }

    // The red lane before the runaway truck. Follows bends and slopes, one mesh that is written anew every frame.
    public sealed class LaneRibbon
    {
        const int Steps = 14;

        readonly GameObject root;
        readonly Mesh mesh;
        readonly Vector3[] vertices = new Vector3[(Steps + 1) * 2];

        public LaneRibbon(Transform parent, string name)
        {
            root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var uv = new Vector2[vertices.Length];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[Steps * 6];
            for (int i = 0; i < vertices.Length; i++)
            {
                uv[i] = new Vector2(0.5f, 0.5f);
                normals[i] = Vector3.up;
                // fades towards its far end
                colors[i] = new Color(1f, 1f, 1f, 1f - i / 2 / (float)Steps * 0.7f);
            }
            for (int i = 0; i < Steps; i++)
            {
                int v = i * 2, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 3;
                triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 1;
            }
            mesh = new Mesh { name = name, vertices = vertices, uv = uv, normals = normals, colors = colors, triangles = triangles };
            mesh.MarkDynamic();
            // always drawn while it is shown: it moves all over the map
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * QuarryPlan.Half * 4f);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            Color color = QuarryModels.Red;
            color.a = 0.5f;
            renderer.sharedMaterial = AbilityFx.Clear(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.SetActive(false);
        }

        // from, to: meters on the course of the truck
        public void Show(float from, float to, float halfWidth)
        {
            for (int i = 0; i <= Steps; i++)
            {
                float s = Mathf.Lerp(from, to, i / (float)Steps);
                Vector3 at = TruckCourse.Point(s) + Vector3.up * 0.1f, way = TruckCourse.Way(s);
                var side = new Vector3(way.z, 0f, -way.x) * halfWidth;
                vertices[i * 2] = at - side;
                vertices[i * 2 + 1] = at + side;
            }
            mesh.SetVertices(vertices);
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
            if (mesh != null)
                Object.Destroy(mesh);
            if (root != null)
                Object.Destroy(root);
        }
    }
}
