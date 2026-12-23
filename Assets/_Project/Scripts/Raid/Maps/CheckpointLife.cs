using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // What moves at Checkpoint Zero without being an enemy: washing on its lines, smoke over ovens and barrels, pigeons that
    // fly up when somebody comes. Made by CheckpointAmbience. Nothing ticks farther than Within from the player, there is one
    // smoke and one flock, they are always at the place next to the player.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CheckpointLife : MonoBehaviour
    {
        public const float Within = 60f;
        public const float SmokeRate = 1.8f, SmokeLife = 7f;
        const float LookEvery = 0.5f;

        // where a house smokes, from its middle before the turn
        static readonly (string house, Vector3 at)[] chimneys = { ("bakery", new Vector3(3.75f, 6.6f, 2.7f)) };

        // the pipe of the eel smoker stands in its scene
        static readonly Vector3 eelPipe = new Vector3(0.1f, 1.9f, 0f);

        static Vector3[] smokes;

        public static Vector3[] Smokes => smokes ??= FindSmokes();

        static Vector3[] FindSmokes()
        {
            var found = new List<Vector3>();
            foreach (var (house, at) in chimneys)
            {
                Vector2 p = CheckpointLayout.FindLandmark(house).Point(at.x, at.z);
                found.Add(new Vector3(p.x, at.y, p.y));
            }
            foreach (CheckpointLayout.Prop p in CheckpointLayout.Props)
                if (p.Piece == "Camp_FireBarrel" && p.Level == 0 && p.Variant == null)
                    found.Add(new Vector3(p.X, 1.1f, p.Z));
            foreach (CheckpointDressing.Scene s in CheckpointDressing.Scenes)
                if (s.Id == "eel_smoker")
                    found.Add(new Vector3(s.At.x, 0f, s.At.y) + eelPipe);
            return found.ToArray();
        }

        // Open ground where pigeons pick crumbs.
        public static readonly Vector2[] Flocks =
        {
            new Vector2(-88f, 58f), new Vector2(-60f, 20.4f), new Vector2(-57f, -34f), new Vector2(10f, 0f), new Vector2(72f, 20f), new Vector2(88.6f, -22.6f), new Vector2(107f, -66.5f), new Vector2(92f, 72f)
        };

        // The nearest place within reach, -1: none.
        public static int Nearest(IReadOnlyList<Vector3> places, Vector3 player)
        {
            int best = -1;
            float least = Within * Within;
            for (int i = 0; i < places.Count; i++)
            {
                float dx = places[i].x - player.x, dz = places[i].z - player.z, d = dx * dx + dz * dz;
                if (d < least)
                {
                    least = d;
                    best = i;
                }
            }
            return best;
        }

        // ----- washing -----

        // The washing of one scene as one mesh in the colours of the cloths; each piece swings around its line.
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
                    float gust = 0.55f + 0.45f * Mathf.Sin(time * 0.43f + hook.x * 0.2f);
                    Quaternion turn = Quaternion.AngleAxis(gust * (7f + 9f * Mathf.Sin(time * 1.9f + phase)), axis);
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
            foreach (CheckpointDressing.Scene scene in CheckpointDressing.Scenes)
            {
                if (scene.Cloths.Count == 0)
                    continue;
                var corners = new List<Vector3>();
                var triangles = new List<int>();
                var colors = new List<Color>();
                var pieces = new List<(int, int, Vector3, Vector3, float)>();
                foreach (var (part, hook, yaw) in scene.Cloths)
                {
                    int from = corners.Count, first = triangles.Count;
                    CheckpointDressing.Shape(part, corners, triangles);
                    Color plain = ((Color)CheckpointDressing.Palette[part.Color]).linear;
                    while (colors.Count < corners.Count)
                        colors.Add(plain);
                    // the material takes no light, so each side gets its own shade
                    for (int t = first; t < triangles.Count; t += 3)
                    {
                        Vector3 a = corners[triangles[t]], n = Vector3.Cross(corners[triangles[t + 1]] - a, corners[triangles[t + 2]] - a).normalized;
                        Color shade = plain * (0.72f + 0.24f * Vector3.Dot(n, new Vector3(-0.35f, 0.8f, -0.48f)));
                        shade.a = 1f;
                        for (int k = 0; k < 3; k++)
                            colors[triangles[t + k]] = shade;
                    }
                    float a2 = yaw * Mathf.Deg2Rad;
                    pieces.Add((from, corners.Count, hook, new Vector3(Mathf.Cos(a2), 0f, -Mathf.Sin(a2)), hook.x * 1.7f + hook.z * 2.3f));
                }
                var mesh = new Mesh { name = "Washing " + scene.Id };
                mesh.MarkDynamic();
                mesh.SetVertices(corners);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                // room to swing
                Bounds room = mesh.bounds;
                room.Expand(1.2f);
                mesh.bounds = room;
                painted.Add(Show(mesh.name, mesh, material));
                lines.Add(new Line { Middle = room.center, Mesh = mesh, Rest = corners.ToArray(), Now = corners.ToArray(), Pieces = pieces.ToArray() });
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
            return shown;
        }

        // ----- pigeons -----

        const int Birds = 9, Corners = 12;
        const float Scare = 6.5f, Flight = 5f, BackAfter = 35f;
        readonly Vector3[] seats = new Vector3[Birds], ways = new Vector3[Birds], points = new Vector3[Birds * Corners];
        readonly float[] turns = new float[Birds];
        Mesh flock;
        MeshRenderer flockShown;
        int perch = -1;
        float flownAt = -1f;
        bool away;

        void Hatch(Material material)
        {
            var triangles = new int[Birds * Corners * 2];
            for (int i = 0; i < Birds * Corners / 3; i++)
            {
                int c = i * 3, t = i * 6;
                // seen from both sides
                triangles[t] = triangles[t + 3] = c;
                triangles[t + 1] = triangles[t + 5] = c + 1;
                triangles[t + 2] = triangles[t + 4] = c + 2;
            }
            var colors = new Color[Birds * Corners];
            for (int i = 0; i < colors.Length; i++)
            {
                bool head = i % Corners >= 9;
                float grey = 0.2f + (i / Corners) % 4 * 0.09f;
                colors[i] = head ? new Color(0.09f, 0.16f, 0.17f) : new Color(grey, grey, grey * 1.12f);
            }
            flock = new Mesh { name = "Pigeons" };
            flock.MarkDynamic();
            flock.vertices = points;
            flock.colors = colors;
            flock.triangles = triangles;
            flockShown = Show("Pigeons", flock, material);
            flockShown.enabled = false;
            painted.Add(flockShown);
        }

        void Settle(int place)
        {
            perch = place;
            away = false;
            flownAt = -1f;
            flockShown.enabled = place >= 0;
            if (place < 0)
                return;
            for (int i = 0; i < Birds; i++)
            {
                float a = i * 2.4f, r = 0.35f + 0.28f * Mathf.Sqrt(i) + Random.Range(0f, 0.12f);
                seats[i] = new Vector3(Flocks[place].x + Mathf.Cos(a) * r, 0f, Flocks[place].y + Mathf.Sin(a) * r);
                turns[i] = Random.Range(0f, 6.28f);
            }
            flock.bounds = new Bounds(new Vector3(Flocks[place].x, 6f, Flocks[place].y), new Vector3(40f, 14f, 40f));
        }

        void FlyUp(Vector3 from)
        {
            flownAt = Time.time;
            for (int i = 0; i < Birds; i++)
            {
                Vector3 off = seats[i] - from;
                off.y = 0f;
                Vector3 way = off.normalized * 2.4f + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
                ways[i] = new Vector3(way.x, Random.Range(2f, 3.2f), way.z);
                turns[i] = Mathf.Atan2(way.x, way.z);
            }
            OldTownPathSounds.Play(OldTownPathSounds.Pigeons, seats[0], 0.35f);
        }

        void Flap(float now)
        {
            bool flying = flownAt >= 0f;
            float age = now - flownAt;
            for (int i = 0; i < Birds; i++)
            {
                Vector3 at = seats[i], ahead = new Vector3(Mathf.Sin(turns[i]), 0f, Mathf.Cos(turns[i])), right = new Vector3(ahead.z, 0f, -ahead.x), wing;
                float dip = 0f, span = 0.1f;
                if (flying)
                {
                    // off one after the other
                    float t = Mathf.Max(0f, age - i * 0.05f);
                    at += ways[i] * (t * (0.7f + 0.3f * t));
                    at.y += 0.14f;
                    wing = Vector3.up * (Mathf.Sin(now * (19f + i % 3 * 2f) + i) * 0.17f);
                    span = 0.3f;
                }
                else
                {
                    at.y = 0.14f;
                    wing = Vector3.down * 0.05f;
                    // picks a few times, then looks around
                    dip = Mathf.Sin(now * 0.6f + i * 2.1f) > 0.1f ? Mathf.Max(0f, Mathf.Sin(now * 6f + i)) * 0.13f : 0f;
                }
                int c = i * Corners;
                points[c] = at + ahead * 0.16f;
                points[c + 1] = at - ahead * 0.24f + right * 0.05f;
                points[c + 2] = at - ahead * 0.24f - right * 0.05f;
                points[c + 3] = at + ahead * 0.1f + Vector3.up * 0.02f;
                points[c + 4] = at + right * span + wing;
                points[c + 5] = at - ahead * 0.13f + Vector3.up * 0.02f;
                points[c + 6] = points[c + 3];
                points[c + 7] = at - right * span + wing;
                points[c + 8] = points[c + 5];
                points[c + 9] = at + ahead * 0.13f + right * 0.045f + Vector3.up * 0.06f;
                points[c + 10] = at + ahead * 0.13f - right * 0.045f + Vector3.up * 0.06f;
                points[c + 11] = at + ahead * 0.27f + Vector3.up * (0.06f - dip);
            }
            flock.SetVertices(points);
        }

        // ----- all of it -----

        Transform player;
        ParticleSystem smoke;
        Vector3[] perches;
        float nextLook, shownDark = -1f;
        int smokeAt = -1;

        public static CheckpointLife Create(Transform parent, Transform player, Material particles)
        {
            var go = new GameObject("Checkpoint Life");
            go.transform.SetParent(parent, false);
            var life = go.AddComponent<CheckpointLife>();
            life.player = player;
            FxAssets fx = FxAssets.Load();
            life.paint = new MaterialPropertyBlock();
            life.perches = System.Array.ConvertAll(Flocks, f => new Vector3(f.x, 0f, f.y));
            if (fx != null && fx.solid != null)
            {
                life.Hang(fx.solid);
                life.Hatch(fx.solid);
            }
            if (particles != null)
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
            if (flock != null)
                Destroy(flock);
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
                if (Near(line.Middle, at, Within))
                    line.Swing(now);
            if (flock == null || perch < 0 || away)
                return;
            if (flownAt < 0f && Near(perches[perch], at, Scare))
                FlyUp(at);
            if (flownAt >= 0f && now - flownAt > Flight)
            {
                away = true;
                flockShown.enabled = false;
                return;
            }
            Flap(now);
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
                int place = Nearest(Smokes, at);
                if (place != smokeAt)
                {
                    smokeAt = place;
                    ParticleSystem.EmissionModule emission = smoke.emission;
                    emission.enabled = place >= 0;
                    if (place >= 0)
                        smoke.transform.position = Smokes[place];
                }
            }
            if (flock != null)
            {
                // who was scared comes back when nobody is near any more
                bool flying = flownAt >= 0f && !away;
                int place = Nearest(perches, at);
                // and a flock one can see stays where it is
                bool leave = perch < 0 || (away ? !Near(perches[perch], at, BackAfter) : place != perch && !Near(perches[perch], at, 24f));
                if (!flying && leave)
                    Settle(place >= 0 && Near(perches[place], at, Scare * 2f) ? -1 : place);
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
