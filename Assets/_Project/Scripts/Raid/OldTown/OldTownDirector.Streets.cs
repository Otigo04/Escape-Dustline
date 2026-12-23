using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // A way through the streets as one line with soft bends, for what rolls along it: the tram and the parade float.
    // All of it at street level.
    public sealed class StreetCourse
    {
        readonly Vector3[] line;
        readonly float[] starts;
        readonly float soft;

        // half the size of what rolls here
        public readonly float HalfLength, HalfWidth;
        public readonly float Length;

        public StreetCourse(Vector3[] points, float softBends, float halfLength, float halfWidth)
        {
            line = points;
            soft = softBends;
            HalfLength = halfLength;
            HalfWidth = halfWidth;
            starts = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
                starts[i] = starts[i - 1] + (points[i] - points[i - 1]).magnitude;
            Length = starts[starts.Length - 1];
        }

        Vector3 Raw(float s)
        {
            int i = 1;
            while (i < line.Length - 1 && s > starts[i])
                i++;
            return line[i - 1] + (line[i] - line[i - 1]) * ((s - starts[i - 1]) / (starts[i] - starts[i - 1]));
        }

        public Vector3 Point(float s) => soft <= 0f ? Raw(s) : (Raw(s - soft) + Raw(s - soft * 0.5f) + Raw(s) + Raw(s + soft * 0.5f) + Raw(s + soft)) * 0.2f;

        public Vector3 Way(float s) => (Point(s + 0.5f) - Point(s - 0.5f)).normalized;

        // How far along the nearest point of the way is, in steps of half a meter.
        public float Nearest(Vector3 to)
        {
            float best = 0f, least = float.MaxValue;
            for (float s = 0f; s <= Length; s += 0.5f)
            {
                Vector3 d = Point(s) - to;
                float far = d.x * d.x + d.z * d.z;
                if (far >= least)
                    continue;
                least = far;
                best = s;
            }
            return best;
        }

        // Before or under the front of it, when its middle is here? The front is what runs somebody over: who steps off at the
        // side is not hit. Street level only.
        public bool Hits(Vector3 middle, Vector3 way, Vector3 body, float feet, float reach = 0.35f)
        {
            Vector3 d = body - middle;
            float ahead = d.x * way.x + d.z * way.z, side = d.x * way.z - d.z * way.x;
            return ahead < HalfLength + 0.6f && ahead > HalfLength - 2.5f && Mathf.Abs(side) < HalfWidth + reach && Mathf.Abs(feet - middle.y) < World.Storeys.SameWithin;
        }
    }

    // What rolls through the streets and flattens whoever stands before it, each body once.
    public sealed class StreetRoller
    {
        public const float EnemyHit = 400f, PlayerHit = 90f, BossHit = 60f;
        const float Shove = 14f;

        readonly StreetCourse course;
        readonly HazardZone hand;
        readonly HashSet<Health> struck = new HashSet<Health>();
        float nextBreak;

        public StreetRoller(Transform parent, string name, StreetCourse course)
        {
            this.course = course;
            hand = QuarryModels.Hand(parent, name + " Hits");
        }

        public void Forget() => struck.Clear();

        // aboard: rides on it and is never hit
        public void Hit(Vector3 at, Vector3 way, Health aboard = null)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || body == aboard || struck.Contains(body) || !course.Hits(at, way, body.transform.position, QuarryModels.Feet(body)))
                    continue;
                bool boss = QuarryModels.IsBoss(body);
                // whoever rolls in front of it gets another chance to be out of the way in time
                if (!hand.Strike(body, body.Team == Team.Player ? PlayerHit : boss ? BossHit : EnemyHit))
                    continue;
                struck.Add(body);
                if (body == null || body.IsDead || boss)
                    continue;
                var right = new Vector3(way.z, 0f, -way.x);
                KnockbackReceiver.Throw(body.gameObject, (right * (Vector3.Dot(body.transform.position - at, right) < 0f ? -1f : 1f) + way * 0.4f).normalized * Shove);
            }
            if (Time.time < nextBreak)
                return;
            nextBreak = Time.time + 0.25f;
            Destructible.BlastAll(at + way * course.HalfLength + Vector3.up * 0.2f, EnemyHit, course.HalfWidth, hand.gameObject);
        }
    }

    // The red lane before it. Follows the bends, one mesh that is written anew every frame.
    public sealed class StreetLane
    {
        const int Steps = 14;

        readonly StreetCourse course;
        readonly GameObject root;
        readonly Mesh mesh;
        readonly Vector3[] vertices = new Vector3[(Steps + 1) * 2];

        public StreetLane(Transform parent, string name, StreetCourse course)
        {
            this.course = course;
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
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * OldTownPlan.Half * 4f);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            Color color = OldTownModels.Red;
            color.a = 0.5f;
            renderer.sharedMaterial = AbilityFx.Clear(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            root.SetActive(false);
        }

        // from, to: meters along the way
        public void Show(float from, float to)
        {
            from = Mathf.Max(0f, from);
            to = Mathf.Min(course.Length, to);
            if (to - from < 0.5f)
            {
                Hide();
                return;
            }
            for (int i = 0; i <= Steps; i++)
            {
                float s = Mathf.Lerp(from, to, i / (float)Steps);
                Vector3 at = course.Point(s) + Vector3.up * 0.1f, way = course.Way(s);
                var side = new Vector3(way.z, 0f, -way.x) * course.HalfWidth;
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
