using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    public enum TrackKind { Player, Raider, Wolf, Poacher, Stag }

    // The footprints of Blackpine Forest: who walked here, and where he went. The player and the raiders near him are
    // watched here, wolves and the Poacher put theirs down themselves (Step). All prints are one mesh with one material.
    // Current is null on every other map.
    [DefaultExecutionOrder(480)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SnowTracks : MonoBehaviour
    {
        const float RaidersWithin = 28f;
        const float Lift = 0.035f;
        const float FadeEvery = 0.2f;
        const int Kinds = 5;
        // the texture is a row of these, one for each kind
        const int Tile = 32;

        static SnowTracks current;
        public static SnowTracks Current => current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        // bigger than life, a phone is small
        static readonly Vector2[] Sizes = { new Vector2(0.26f, 0.46f), new Vector2(0.28f, 0.48f), new Vector2(0.3f, 0.32f), new Vector2(0.44f, 0.95f), new Vector2(0.3f, 0.36f) };
        static readonly float[] Apart = { 0.14f, 0.16f, 0.13f, 0.26f, 0.12f };
        // the player's own trail is a little bluer than the others
        static readonly Color[] Tints =
        {
            new Color(0.2f, 0.31f, 0.46f, 0.85f), new Color(0.27f, 0.27f, 0.33f, 0.8f), new Color(0.24f, 0.26f, 0.32f, 0.85f),
            new Color(0.17f, 0.18f, 0.25f, 0.95f), new Color(0.62f, 0.93f, 1f, 1f)
        };

        sealed class Walker
        {
            public Vector3 Last;
            public float Way, Speed;
            public DodgeAbility Dodge;
        }

        readonly Dictionary<Health, Walker> walkers = new Dictionary<Health, Walker>();
        readonly List<Health> gone = new List<Health>();
        readonly Vector3[] vertices = new Vector3[SnowTrackLog.Most * 4];
        readonly Vector2[] uvs = new Vector2[SnowTrackLog.Most * 4];
        readonly Color32[] colors = new Color32[SnowTrackLog.Most * 4];
        SnowTrackLog log;
        Mesh mesh;
        Material material;
        Texture2D texture;
        MeshRenderer view;
        float nextFade, nextTidy, huntedUntil, lostUntil, nextShout;
        bool moved;

        public SnowTrackLog Log => log ??= new SnowTrackLog();
        // Loose snow keeps a footprint; a way, the ice, the sled run and a floor do not: there one shakes off whoever follows.
        public static bool Keeps(float x, float z) =>
            Mathf.Abs(x) < ForestPlan.Half && Mathf.Abs(z) < ForestPlan.Half && !ForestLayout.KeepsNoTracks(new Vector2(x, z));
        // somebody follows the player's trail right now
        public bool Hunted => Time.time < huntedUntil;
        // he shook them off a moment ago
        public bool ShakenOff => !Hunted && Time.time < lostUntil;

        void Awake() => current = this;

        void Start() => Build();

        void OnDestroy()
        {
            if (current == this)
                current = null;
            Destroy(mesh);
            Destroy(material);
            Destroy(texture);
        }

        // ---------- the trail ----------

        // One footprint. yaw: where the foot points (degrees), depth: 0..1, deeper ones last longer. Left and right take turns.
        // Nothing happens where there is no loose snow.
        public void Step(Vector3 at, float yaw, TrackKind kind, float depth)
        {
            if (kind != TrackKind.Stag && !Keeps(at.x, at.z))
                return;
            int slot = Log.Add(at.x, at.z, yaw, kind, depth, Time.time);
            Lay(slot);
        }

        // The place to walk to next on the freshest trail of this kind near a point. False: no trail, or its end.
        public bool TryFollow(Vector3 from, TrackKind kind, float radius, out Vector3 next)
        {
            bool found = Log.TryFollow(from.x, from.z, kind, radius, Time.time, out int slot);
            next = found ? new Vector3(Log[slot].X, 0f, Log[slot].Z) : from;
            return found;
        }

        // Called by every enemy with a squad after it made up its mind. Sends it on along the player's trail.
        internal static void Hunt(ref TrailFollower trail, RangedEnemy enemy)
        {
            if (current == null || enemy.Mind == null)
                return;
            trail ??= new TrailFollower();
            EnemyMind mind = enemy.Mind;
            if (trail.Tick(mind.State, enemy.TargetIsPlayer, mind.HasDestination, mind.LastKnown, enemy.transform.position, current.Log, Time.time, out Vector3 next))
            {
                mind.Alarm(next);
                current.Shout(enemy);
            }
            if (trail.Following)
                current.Report();
        }

        // Somebody is on the player's trail (events tell it, too).
        internal void Report()
        {
            huntedUntil = Time.time + 1.5f;
            lostUntil = Time.time + 5f;
        }

        internal void Shout(RangedEnemy enemy)
        {
            if (Time.time < nextShout)
                return;
            nextShout = Time.time + 7f;
            AbilityFx.Shout(enemy, Lines[Random.Range(0, Lines.Length)], AbilityFx.Danger);
        }

        static readonly string[] Lines = { "Fresh tracks!", "He went this way!", "Follow the prints!" };

        // The storm: what lies there is gone at once, new prints last only a moment. Zero: calm again.
        public void Blow(float seconds)
        {
            Log.LongestLife = seconds > 0f ? seconds : float.PositiveInfinity;
            if (seconds > 0f)
                Log.Blow(seconds, Time.time);
        }

        // ---------- who walks ----------

        void LateUpdate()
        {
            RaidManager manager = RaidManager.Instance;
            float dt = Time.deltaTime;
            if (manager != null && manager.State == RaidState.Running && manager.Player != null && dt > 0f)
            {
                Watch(manager.Player, TrackKind.Player, dt);
                Vector3 player = manager.Player.transform.position;
                var enemies = RangedEnemy.Active;
                for (int i = 0; i < enemies.Count; i++)
                {
                    RangedEnemy enemy = enemies[i];
                    // the Poacher wears snowshoes and puts his prints down himself
                    if (enemy == null || enemy.Asleep || enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss)
                        continue;
                    if (Flat(enemy.transform.position - player) < RaidersWithin * RaidersWithin)
                        Watch(enemy.Health, TrackKind.Raider, dt);
                }
            }
            if (Time.time >= nextTidy)
                Tidy();
            Show();
        }

        void Watch(Health body, TrackKind kind, float dt)
        {
            if (body == null || body.IsDead)
                return;
            Vector3 at = body.transform.position;
            if (!walkers.TryGetValue(body, out Walker walker))
            {
                walker = new Walker { Last = at };
                body.TryGetComponent(out walker.Dodge);
                walkers[body] = walker;
                return;
            }
            Vector3 d = at - walker.Last;
            d.y = 0f;
            float way = d.magnitude;
            walker.Last = at;
            // put somewhere else, in the air, or sitting on the sled
            if (way > 2f || walker.Dodge != null && walker.Dodge.IsDodging || ForestBodies.SpeedOf(body.transform) <= 0f)
            {
                walker.Way = 0f;
                return;
            }
            walker.Speed = Mathf.Lerp(walker.Speed, way / dt, 1f - Mathf.Exp(-dt * 10f));
            walker.Way += way;
            bool runs = walker.Speed >= FootstepTracker.RunSpeed;
            if (way < 0.0001f || walker.Way < (runs ? 1.1f : 0.75f))
                return;
            walker.Way = 0f;
            Step(at, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, kind, runs ? 1f : 0.5f);
        }

        void Tidy()
        {
            nextTidy = Time.time + 5f;
            gone.Clear();
            foreach (KeyValuePair<Health, Walker> pair in walkers)
                if (pair.Key == null || pair.Key.IsDead)
                    gone.Add(pair.Key);
            for (int i = 0; i < gone.Count; i++)
                walkers.Remove(gone[i]);
        }

        static float Flat(Vector3 d) => d.x * d.x + d.z * d.z;

        // ---------- the picture ----------

        void Build()
        {
            FxAssets fx = FxAssets.Load();
            if (fx == null || fx.smoke == null)
                return;
            texture = Paint();
            material = new Material(fx.smoke) { name = "Snow Tracks", mainTexture = texture };
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            // on the ground, under every other mark and puff
            material.renderQueue = (int)RenderQueue.Transparent - 50;

            var triangles = new int[SnowTrackLog.Most * 6];
            for (int i = 0; i < SnowTrackLog.Most; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "Snow Tracks" };
            mesh.MarkDynamic();
            var up = new Vector3[vertices.Length];
            for (int i = 0; i < up.Length; i++)
                up[i] = Vector3.up;
            mesh.SetVertices(vertices);
            mesh.SetNormals(up);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(ForestPlan.Half * 2f, 2f, ForestPlan.Half * 2f));

            var go = new GameObject("Footprints");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            view = go.AddComponent<MeshRenderer>();
            view.sharedMaterial = material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
        }

        void Lay(int slot)
        {
            ref readonly SnowTrackLog.Print print = ref Log[slot];
            int kind = (int)print.Kind, v = slot * 4;
            float a = print.Yaw * Mathf.Deg2Rad, half = Sizes[kind].x * 0.5f, length = Sizes[kind].y * 0.5f, side = (print.Left ? -1f : 1f) * Apart[kind];
            var forward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 middle = new Vector3(print.X, Lift, print.Z) + right * side;
            vertices[v] = middle - right * half - forward * length;
            vertices[v + 1] = middle - right * half + forward * length;
            vertices[v + 2] = middle + right * half + forward * length;
            vertices[v + 3] = middle + right * half - forward * length;
            float u0 = kind / (float)Kinds, u1 = (kind + 1) / (float)Kinds;
            // the left foot is the right one mirrored
            float inner = print.Left ? u1 : u0, outer = print.Left ? u0 : u1;
            uvs[v] = new Vector2(inner, 0f);
            uvs[v + 1] = new Vector2(inner, 1f);
            uvs[v + 2] = new Vector2(outer, 1f);
            uvs[v + 3] = new Vector2(outer, 0f);
            Tint(slot, Time.time);
            moved = true;
        }

        void Tint(int slot, float now)
        {
            float strength = Log.Strength(slot, now);
            int v = slot * 4;
            if (strength <= 0f && colors[v].a == 0)
                return;
            Color color = Tints[(int)Log[slot].Kind];
            if (Log[slot].Kind == TrackKind.Stag)
                color.a = strength > 0f ? 0.75f + 0.25f * Mathf.Sin(now * 3f - slot * 0.5f) : 0f;
            else
            {
                // an old print is paler, not only thinner
                color = Color.Lerp(new Color(0.56f, 0.65f, 0.73f, color.a), color, strength);
                color.a *= strength;
            }
            Color32 c = color;
            colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
        }

        void Show()
        {
            if (mesh == null)
                return;
            bool fade = Time.time >= nextFade;
            if (!fade && !moved)
                return;
            if (fade)
            {
                nextFade = Time.time + FadeEvery;
                for (int i = 0; i < SnowTrackLog.Most; i++)
                    Tint(i, Time.time);
                // the prints have no light of their own, so they follow the hour
                Color light = RenderSettings.ambientSkyColor;
                Light sun = RenderSettings.sun;
                float bright = Mathf.Clamp(light.maxColorComponent + (sun != null ? sun.intensity * 0.3f : 0f), 0.35f, 1f);
                material.SetColor("_BaseColor", new Color(bright, bright, bright, 1f));
            }
            if (moved)
            {
                mesh.SetVertices(vertices, 0, vertices.Length, Quiet);
                mesh.SetUVs(0, uvs, 0, uvs.Length, Quiet);
            }
            mesh.SetColors(colors, 0, colors.Length, Quiet);
            moved = false;
        }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

        // The five soles, white with soft edges: boot, boot with a heel, paw, snowshoe, hoof.
        static Texture2D Paint()
        {
            var pixels = new Color32[Tile * Kinds * Tile];
            for (int kind = 0; kind < Kinds; kind++)
                for (int y = 0; y < Tile; y++)
                    for (int x = 0; x < Tile; x++)
                    {
                        float a = Sole((TrackKind)kind, (x + 0.5f) / Tile * 2f - 1f, (y + 0.5f) / Tile * 2f - 1f);
                        pixels[y * Tile * Kinds + kind * Tile + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(a)));
                    }
            var made = new Texture2D(Tile * Kinds, Tile, TextureFormat.RGBA32, false) { name = "Snow Tracks", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            made.SetPixels32(pixels);
            made.Apply(false, true);
            return made;
        }

        // x: left to right, y: heel to toe, both -1..1. How much of the foot is here.
        internal static float Sole(TrackKind kind, float x, float y)
        {
            switch (kind)
            {
                case TrackKind.Player:
                    return Mathf.Max(Oval(x, y, 0.05f, 0.3f, 0.62f, 0.6f), Oval(x, y, -0.05f, -0.62f, 0.45f, 0.3f));
                case TrackKind.Raider:
                {
                    // broad, with bars across
                    float boot = Mathf.Max(Oval(x, y, 0f, 0.3f, 0.8f, 0.62f), Oval(x, y, 0f, -0.62f, 0.66f, 0.32f));
                    return boot * (Mathf.Abs(Mathf.Repeat(y * 3f, 1f) - 0.5f) < 0.18f ? 0.35f : 1f);
                }
                case TrackKind.Wolf:
                    return Mathf.Max(Mathf.Max(Oval(x, y, 0f, -0.35f, 0.52f, 0.42f), Oval(x, y, -0.62f, 0.2f, 0.2f, 0.32f)),
                        Mathf.Max(Oval(x, y, 0.62f, 0.2f, 0.2f, 0.32f), Mathf.Max(Oval(x, y, -0.24f, 0.62f, 0.2f, 0.32f), Oval(x, y, 0.24f, 0.62f, 0.2f, 0.32f))));
                case TrackKind.Poacher:
                {
                    // a long frame with a net in it
                    float frame = Oval(x, y, 0f, 0.05f, 0.86f, 0.9f), inside = Oval(x, y, 0f, 0.05f, 0.62f, 0.74f);
                    bool net = Mathf.Abs(Mathf.Repeat((x + y) * 2.5f, 1f) - 0.5f) > 0.36f || Mathf.Abs(Mathf.Repeat((x - y) * 2.5f, 1f) - 0.5f) > 0.36f;
                    return Mathf.Max(frame - inside, inside * (net ? 0.9f : 0.3f));
                }
                default:
                    return Mathf.Max(Oval(x, y, -0.32f, 0.05f, 0.27f, 0.8f), Oval(x, y, 0.32f, 0.05f, 0.27f, 0.8f));
            }
        }

        static float Oval(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return Mathf.Clamp01((1.12f - Mathf.Sqrt(dx * dx + dy * dy)) * 5f);
        }
    }
}
