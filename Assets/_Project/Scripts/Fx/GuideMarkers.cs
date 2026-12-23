using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Fx
{
    // The 3D part of the guidance: a big arrow bobbing over the target, a pulsing ring around it and a trail of
    // chevrons on the ground that flows from the player towards it.
    public class GuideMarkers : MonoBehaviour
    {
        const int Chevrons = 10;
        const float Spacing = 1.5f;

        Transform arrow, ring;
        readonly List<Transform> trail = new List<Transform>();
        Material material;

        public static GuideMarkers Create()
        {
            var markers = new GameObject("Guide Markers").AddComponent<GuideMarkers>();
            markers.Build();
            return markers;
        }

        void Build()
        {
            var source = Resources.Load<Material>("Fx/Guide");
            material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.color = new Color(1f, 0.8f, 0.12f);

            arrow = Part("Arrow", ArrowMesh());
            ring = Part("Ring", RingMesh(1f, 0.8f, 40));
            Mesh chevron = ChevronMesh();
            for (int i = 0; i < Chevrons; i++)
                trail.Add(Part("Chevron", chevron));
            Hide();
        }

        Transform Part(string partName, Mesh mesh)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        public void Hide()
        {
            arrow.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
            foreach (Transform t in trail)
                t.gameObject.SetActive(false);
        }

        // Lifted off the ground towards the camera. The camera looks without perspective, so everything stays where it is on
        // the screen, but grass, kerbs, gravel and road edges no longer cut into the ring.
        const float Lift = 0.75f;

        static Vector3 OnGround(Vector3 point)
        {
            Camera cam = Camera.main;
            return cam != null && cam.orthographic ? point + Vector3.up * 0.05f - cam.transform.forward * Lift : point + Vector3.up * 0.12f;
        }

        // Always the ground at 0, except on a map with storeys: there the target's own height is its floor.
        static float Ground(Vector3 target) => Storeys.Active ? target.y : 0f;

        // Only the pulsing ring on the ground: where to stand, without pointing the way (quest places in a raid).
        public void ShowArea(Vector3 target, float radius)
        {
            arrow.gameObject.SetActive(false);
            foreach (Transform t in trail)
                t.gameObject.SetActive(false);
            target.y = Ground(target);
            ring.gameObject.SetActive(true);
            ring.position = OnGround(target);
            ring.localScale = Vector3.one * (radius * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f)));
        }

        // target is on the ground; height is where the arrow hangs; from is the player (no trail without it).
        public void Show(Vector3 target, float height, float radius, Vector3? from)
        {
            float time = Time.unscaledTime;
            target.y = Ground(target);

            arrow.gameObject.SetActive(true);
            arrow.position = target + Vector3.up * (height + Mathf.Abs(Mathf.Sin(time * 4f)) * 0.45f);
            arrow.rotation = Quaternion.Euler(0f, time * 120f, 0f);

            ring.gameObject.SetActive(true);
            ring.position = OnGround(target);
            ring.localScale = Vector3.one * (radius * (1f + 0.15f * Mathf.Sin(time * 5f)));

            Vector3 way = from.HasValue ? target - from.Value : Vector3.zero;
            way.y = 0f;
            float length = way.magnitude;
            Vector3 direction = length > 0.01f ? way / length : Vector3.forward;
            float flow = Mathf.Repeat(time * 1.8f, Spacing);
            for (int i = 0; i < trail.Count; i++)
            {
                float along = 1.1f + i * Spacing + flow;
                bool visible = from.HasValue && along < length - radius - 0.3f;
                trail[i].gameObject.SetActive(visible);
                if (!visible)
                    continue;

                Vector3 start = from.Value;
                start.y = Storeys.FeetOf(start);
                trail[i].position = OnGround(start + direction * along);
                trail[i].rotation = Quaternion.LookRotation(direction, Vector3.up);
                // the first and the last one fade by size
                float ease = Mathf.Clamp01(Mathf.Min(along - 0.8f, length - radius - along));
                trail[i].localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, ease);
            }
        }

        void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }

        // ----- Meshes (triangles on both sides, so the winding does not matter) -----

        static Mesh MakeMesh(List<Vector3> points, List<int> triangles)
        {
            int count = triangles.Count;
            for (int i = 0; i < count; i += 3)
            {
                triangles.Add(triangles[i]);
                triangles.Add(triangles[i + 2]);
                triangles.Add(triangles[i + 1]);
            }

            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // An arrow pointing down, built from four flat sides around the vertical axis.
        static Mesh ArrowMesh()
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < 2; i++)
            {
                Vector3 side = i == 0 ? Vector3.right : Vector3.forward;
                int n = points.Count;
                points.Add(Vector3.zero);
                points.Add(side * 0.55f + Vector3.up * 0.6f);
                points.Add(-side * 0.55f + Vector3.up * 0.6f);
                points.Add(side * 0.22f + Vector3.up * 0.6f);
                points.Add(-side * 0.22f + Vector3.up * 0.6f);
                points.Add(side * 0.22f + Vector3.up * 1.3f);
                points.Add(-side * 0.22f + Vector3.up * 1.3f);
                triangles.AddRange(new[] { n, n + 1, n + 2, n + 3, n + 5, n + 4, n + 4, n + 5, n + 6 });
            }

            return MakeMesh(points, triangles);
        }

        static Mesh RingMesh(float outer, float inner, int segments)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var direction = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                points.Add(direction * inner);
                points.Add(direction * outer);
                if (i == segments)
                    break;

                int n = i * 2;
                triangles.AddRange(new[] { n, n + 1, n + 3, n, n + 3, n + 2 });
            }

            return MakeMesh(points, triangles);
        }

        static Mesh ChevronMesh()
        {
            var points = new List<Vector3>
            {
                new Vector3(0f, 0f, 0.42f), new Vector3(0.48f, 0f, -0.05f), new Vector3(0.48f, 0f, -0.35f),
                new Vector3(0f, 0f, 0.1f), new Vector3(-0.48f, 0f, -0.35f), new Vector3(-0.48f, 0f, -0.05f)
            };
            var triangles = new List<int> { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };
            return MakeMesh(points, triangles);
        }
    }
}
