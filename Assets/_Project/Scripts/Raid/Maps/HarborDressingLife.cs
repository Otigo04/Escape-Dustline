using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // What moves in the scenes of Rust Harbor without being an enemy: washing on its lines, smoke over ovens and fires, crabs
    // that scuttle off sideways when somebody comes. Made by HarborAmbience; gulls, parrots and boats are HarborMovers.
    // Nothing ticks farther than CheckpointLife.Within from the player. There is one smoke and one group of crabs, they are
    // always at the place next to the player.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HarborDressingLife : MonoBehaviour
    {
        public const float SmokeRate = 1.8f, SmokeLife = 7f;
        const float LookEvery = 0.5f;

        static Vector3[] smokes;
        public static Vector3[] Smokes => smokes ??= FindSmokes();

        static Vector3[] FindSmokes()
        {
            var found = new List<Vector3>();
            foreach (HarborDressing.Scene s in HarborDressing.Scenes)
                found.AddRange(s.Smokes);
            return found.ToArray();
        }

        // Open sand and planks where crabs sit, CrabRoom free around them.
        public const float CrabRoom = 1.2f;
        static Vector3[] crabPlaces;
        public static Vector3[] CrabPlaces => crabPlaces ??= HarborDressing.CrabPlaces();

        // ----- vertex colours -----

        // The material takes no light, so each side gets its own shade.
        static void Paint(CheckpointDressing.Small part, List<Vector3> corners, List<int> triangles, List<Color> colors)
        {
            int first = triangles.Count;
            CheckpointDressing.Shape(part, corners, triangles);
            Color plain = ((Color)HarborDressing.Palette[part.Color]).linear;
            while (colors.Count < corners.Count)
                colors.Add(plain);
            for (int t = first; t < triangles.Count; t += 3)
            {
                Vector3 a = corners[triangles[t]], n = Vector3.Cross(corners[triangles[t + 1]] - a, corners[triangles[t + 2]] - a).normalized;
                Color shade = plain * (0.72f + 0.24f * Vector3.Dot(n, new Vector3(-0.35f, 0.8f, -0.48f)));
                shade.a = 1f;
                for (int k = 0; k < 3; k++)
                    colors[triangles[t + k]] = shade;
            }
        }

        MeshRenderer Show(string title, Mesh mesh, Material material)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = go.AddComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
            painted.Add(shown);
            return shown;
        }

        // ----- washing -----

        // The washing of one scene as one mesh; each piece swings around its line.
        sealed class Line
        {
            public Vector3 Middle;
            public Mesh Mesh;
            public Vector3[] Rest, Now;
            public (int from, int to, Vector3 hook, Vector3 axis, float phase)[] Pieces;

            public void Swing(float time)
            {
                foreach (var (from, to, hook, axis, phase) in Pieces)
                {
                    // sea wind: longer breaths than on land
                    float gust = 0.6f + 0.4f * Mathf.Sin(time * 0.31f + hook.x * 0.15f);
                    Quaternion turn = Quaternion.AngleAxis(gust * (9f + 10f * Mathf.Sin(time * 1.7f + phase)), axis);
                    for (int i = from; i < to; i++)
                        Now[i] = hook + turn * (Rest[i] - hook);
                }
                Mesh.SetVertices(Now);
            }
        }

        readonly List<Line> lines = new List<Line>();
        readonly List<MeshRenderer> painted = new List<MeshRenderer>();
        MaterialPropertyBlock paint;

        void Hang(Material material)
        {
            foreach (HarborDressing.Scene scene in HarborDressing.Scenes)
            {
                if (scene.Cloths.Count == 0)
                    continue;
                var corners = new List<Vector3>();
                var triangles = new List<int>();
                var colors = new List<Color>();
                var pieces = new List<(int, int, Vector3, Vector3, float)>();
                foreach (var (part, hook, yaw) in scene.Cloths)
                {
                    int from = corners.Count;
                    Paint(part, corners, triangles, colors);
                    float a = yaw * Mathf.Deg2Rad;
                    pieces.Add((from, corners.Count, hook, new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)), hook.x * 1.7f + hook.z * 2.3f));
                }
                Mesh mesh = Made("Washing " + scene.Id, corners, triangles, colors);
                mesh.MarkDynamic();
                // room to swing
                Bounds room = mesh.bounds;
                room.Expand(1.2f);
                mesh.bounds = room;
                Show(mesh.name, mesh, material);
                lines.Add(new Line { Middle = room.center, Mesh = mesh, Rest = corners.ToArray(), Now = corners.ToArray(), Pieces = pieces.ToArray() });
            }
        }

        static Mesh Made(string title, List<Vector3> corners, List<int> triangles, List<Color> colors)
        {
            var mesh = new Mesh { name = title };
            mesh.SetVertices(corners);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ----- crabs -----

        const int Crabs = 6;
        const float Scare = 3.4f, Speed = 2.6f, Seen = 24f;
        readonly Transform[] crabs = new Transform[Crabs];
        readonly Vector3[] goals = new Vector3[Crabs];
        readonly float[] rests = new float[Crabs];
        Mesh crab;
        int beach = -1;

        void Hatch(Material material)
        {
            var corners = new List<Vector3>();
            var triangles = new List<int>();
            var colors = new List<Color>();
            foreach (CheckpointDressing.Small part in HarborDressing.CrabParts())
                Paint(part, corners, triangles, colors);
            crab = Made("Crab", corners, triangles, colors);
            for (int i = 0; i < Crabs; i++)
            {
                crabs[i] = Show("Crab " + i, crab, material).transform;
                crabs[i].localScale = Vector3.one * (0.75f + i % 3 * 0.2f);
                crabs[i].gameObject.SetActive(false);
            }
        }

        void Settle(int place)
        {
            beach = place;
            for (int i = 0; i < Crabs; i++)
            {
                crabs[i].gameObject.SetActive(place >= 0);
                if (place < 0)
                    continue;
                goals[i] = Seat(i);
                crabs[i].SetPositionAndRotation(goals[i], Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                rests[i] = Time.time + Random.Range(1f, 5f);
            }
        }

        Vector3 Seat(int i)
        {
            float a = i * 2.4f + Random.Range(-0.4f, 0.4f), r = CrabRoom * Mathf.Sqrt((i + 0.5f) / Crabs);
            return CrabPlaces[beach] + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
        }

        void Scuttle(Vector3 player, float now)
        {
            for (int i = 0; i < Crabs; i++)
            {
                Vector3 at = crabs[i].position, off = at - player;
                off.y = 0f;
                bool afraid = off.sqrMagnitude < Scare * Scare;
                if (afraid)
                {
                    // away, but within its free room: outside of it things stand
                    Vector3 flight = at + off.normalized * 1.2f - CrabPlaces[beach];
                    goals[i] = CrabPlaces[beach] + Vector3.ClampMagnitude(new Vector3(flight.x, 0f, flight.z), CrabRoom);
                    rests[i] = now + Random.Range(2f, 6f);
                }
                else if (now > rests[i])
                {
                    goals[i] = Seat(i);
                    rests[i] = now + Random.Range(3f, 9f);
                }
                Vector3 way = goals[i] - at;
                if (way.sqrMagnitude < 0.0025f)
                    continue;
                at = Vector3.MoveTowards(at, goals[i], (afraid ? Speed : Speed * 0.35f) * Time.deltaTime);
                // sideways, as crabs do
                Quaternion turn = Quaternion.Euler(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + 90f, Mathf.Sin(now * 31f + i) * 5f);
                crabs[i].SetPositionAndRotation(at, Quaternion.RotateTowards(crabs[i].rotation, turn, 540f * Time.deltaTime));
            }
        }

        // ----- all of it -----

        Transform player;
        ParticleSystem smoke;
        float nextLook, shownDark = -1f;
        int smokeAt = -1;

        public static HarborDressingLife Create(Transform parent, Transform player, Material particles)
        {
            var go = new GameObject("Harbor Life");
            go.transform.SetParent(parent, false);
            var life = go.AddComponent<HarborDressingLife>();
            life.player = player;
            life.paint = new MaterialPropertyBlock();
            FxAssets fx = FxAssets.Load();
            if (fx != null && fx.solid != null)
            {
                life.Hang(fx.solid);
                life.Hatch(fx.solid);
            }
            if (particles != null && Smokes.Length > 0)
            {
                life.smoke = AmbientParticles.Create(go.transform, "Smoke", Smokes[0], SmokeRate, SmokeLife, 0.7f, 0.9f, new Color(0.56f, 0.55f, 0.53f, 0.3f), new Vector3(0.2f, 0.1f, 0.2f), particles, new Vector2(0.45f, 0.2f));
                ParticleSystem.EmissionModule emission = life.smoke.emission;
                emission.enabled = false;
                life.smoke.Clear();
            }
            return life;
        }

        void OnDestroy()
        {
            foreach (Line line in lines)
                Destroy(line.Mesh);
            if (crab != null)
                Destroy(crab);
        }

        void Update()
        {
            if (player == null)
                return;
            Vector3 at = player.position;
            float now = Time.time;
            if (now >= nextLook)
            {
                nextLook = now + LookEvery;
                Look(at);
            }
            foreach (Line line in lines)
                if (Near(line.Middle, at, CheckpointLife.Within))
                    line.Swing(now);
            if (beach >= 0 && Near(CrabPlaces[beach], at, 30f))
                Scuttle(at, now);
        }

        static bool Near(Vector3 a, Vector3 b, float within)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz < within * within;
        }

        void Look(Vector3 at)
        {
            if (smoke != null)
            {
                int place = CheckpointLife.Nearest(Smokes, at);
                if (place != smokeAt)
                {
                    smokeAt = place;
                    ParticleSystem.EmissionModule emission = smoke.emission;
                    emission.enabled = place >= 0;
                    if (place >= 0)
                        smoke.transform.position = Smokes[place];
                }
            }
            if (crab != null)
            {
                // crabs one can see stay where they are
                int place = CheckpointLife.Nearest(CrabPlaces, at);
                if (place != beach && (beach < 0 || !Near(CrabPlaces[beach], at, Seen)))
                    Settle(place);
            }
            float dark = Mathf.Clamp01(DayNightCycle.CurrentDarkness);
            if (Mathf.Abs(dark - shownDark) < 0.02f)
                return;
            shownDark = dark;
            float bright = Mathf.Lerp(1f, 0.22f, dark);
            paint.SetColor("_BaseColor", new Color(bright, bright, bright * Mathf.Lerp(1f, 1.25f, dark)));
            foreach (MeshRenderer r in painted)
                r.SetPropertyBlock(paint);
        }
    }
}
