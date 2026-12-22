using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Hub
{
    // Over a building that is being upgraded: a time bar in the color of its quarter with the time that is left written on
    // it, and a hopping arrow beside its sign. All bars are one mesh with one material (Resources/Camp/UpgradeBar, painted
    // by tools/textures/upgrade_bar.py). Nothing is drawn while nobody builds.
    public class UpgradeBars : MonoBehaviour
    {
        public const string Texture = "Camp/UpgradeBar";
        public const float Width = 2.9f, Height = Width * 192f / 704f;
        // the foot of the bar over the foot of the sign, room for a status mark on the corner of the sign
        const float Over = CampSigns.Size + 0.24f;
        const float ArrowSize = 0.92f;
        const float InFront = CampSigns.InFront + 0.3f;
        const float ShineEvery = 2.4f, ShineSeconds = 1.1f, DoneSeconds = 1.3f;

        // The inside of the frame, in shares of its width and height, where the fill lies.
        const float InLeft = 44f / 704f, InRight = 660f / 704f, InBottom = 1f - 140f / 192f, InTop = 1f - 44f / 192f;

        // pixels of the texture: x, y from the top, width, height
        static readonly Rect Frame = Part(0, 0, 704, 192), Fill = Part(16, 208, 736, 96), Ring = Part(0, 320, 192, 192), Disc = Part(192, 320, 192, 192),
            Arrow = Part(384, 320, 192, 192), Shine = Part(576, 320, 192, 96), Glow = Part(768, 320, 192, 192);

        static Rect Part(float x, float y, float w, float h) => new Rect(x / 1024f, 1f - (y + h) / 512f, w / 1024f, h / 512f);

        // The board of the sign in a brighter tone, so the bar shines against the ground.
        public static Color ColorOf(HubPlace place)
        {
            switch (place)
            {
                case HubPlace.Storage:
                case HubPlace.WeaponForge:
                case HubPlace.ArmorForge: return new Color(0.12f, 0.52f, 1f);
                case HubPlace.Container:
                case HubPlace.RaidGate: return new Color(0.36f, 0.76f, 0.12f);
                case HubPlace.Elder: return new Color(0.93f, 0.68f, 0.36f);
                default: return new Color(1f, 0.46f, 0.06f);
            }
        }

        // Short, as it has to be read at a glance: 45s, 12m 30s, 3h 05m, 1d 4h.
        public static string TimeText(long seconds)
        {
            seconds = Math.Max(0, seconds);
            if (seconds < 60)
                return seconds + "s";
            long minutes = seconds / 60;
            if (minutes < 60)
                return $"{minutes}m {seconds % 60:00}s";
            long hours = minutes / 60;
            return hours < 24 ? $"{hours}h {minutes % 60:00}m" : $"{hours / 24}d {hours % 24}h";
        }

        sealed class Bar
        {
            public HubInteractable Place;
            public string Building;
            // kept, as the finished building is a new object
            public Vector3 Foot;
            public Color Color;
            public Transform Label;
            public TextMesh Text, Shadow;
            public long Shown = -1;
            // Time.unscaledTime at which it was finished, 0 while it runs
            public float Done;
        }

        GameState state;
        Font font;
        Material material;
        Mesh mesh;
        MeshRenderer board;
        readonly List<Bar> bars = new List<Bar>();
        bool look = true;
        float nextLook;

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        // For the tests and the log.
        public int Count => bars.Count;

        // Only in the camp itself, not while building.
        public bool Visible { get; set; } = true;

        public bool Shows(HubInteractable place)
        {
            foreach (Bar bar in bars)
                if (bar.Place == place)
                    return true;
            return false;
        }

        public void Init(GameState gameState, Material particle, Font labelFont)
        {
            state = gameState;
            font = labelFont;
            var texture = Resources.Load<Texture2D>(Texture);
            if (texture == null)
            {
                enabled = false;
                return;
            }

            material = new Material(particle) { name = "Upgrade Bars" };
            material.SetTexture("_BaseMap", texture);
            material.renderQueue = 3101;
            mesh = new Mesh { name = "Upgrade Bars" };
            mesh.MarkDynamic();
            var go = new GameObject("Upgrade Bars");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            board = go.AddComponent<MeshRenderer>();
            board.sharedMaterial = material;
            board.sortingOrder = 1;
            board.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            board.receiveShadows = false;
            board.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            board.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            state.Buildings.Changed += LookAgain;
            state.Buildings.Finished += OnFinished;
        }

        void OnDestroy()
        {
            if (state != null)
            {
                state.Buildings.Changed -= LookAgain;
                state.Buildings.Finished -= OnFinished;
            }
            if (mesh != null)
                Destroy(mesh);
            if (material != null)
                Destroy(material);
        }

        void LookAgain() => look = true;

        void OnFinished(string id, int level)
        {
            foreach (Bar bar in bars)
                if (bar.Building == id && bar.Done <= 0f)
                    bar.Done = Time.unscaledTime;
        }

        void LateUpdate()
        {
            // buildings appear a frame after the camp and can be moved
            if (look || Time.unscaledTime >= nextLook)
            {
                look = false;
                nextLook = Time.unscaledTime + 1f;
                foreach (Bar bar in bars)
                    if (bar.Done > 0f)
                        nextLook = Mathf.Min(nextLook, Mathf.Max(Time.unscaledTime, bar.Done + DoneSeconds));
                Collect();
            }

            Camera view = Camera.main;
            bool visible = Visible && bars.Count > 0 && view != null;
            if (board.enabled != visible)
                board.enabled = visible;
            foreach (Bar bar in bars)
                if (bar.Label.gameObject.activeSelf != visible)
                    bar.Label.gameObject.SetActive(visible);
            if (visible)
                Draw(view.transform);
        }

        void Collect()
        {
            for (int i = bars.Count - 1; i >= 0; i--)
            {
                Bar bar = bars[i];
                bool over = bar.Done > 0f ? Time.unscaledTime >= bar.Done + DoneSeconds : !state.Buildings.IsUpgrading(bar.Building);
                if ((bar.Place != null || bar.Done > 0f) && !over)
                    continue;
                Destroy(bar.Label.gameObject);
                bars.RemoveAt(i);
            }

            foreach (HubInteractable place in HubInteractable.All)
            {
                string building = CampSigns.BuildingAt(place.Place);
                if (building == null || !CampSigns.HasSign(place.Place) || !state.Buildings.IsUpgrading(building) || Shows(place))
                    continue;
                var label = new GameObject("Upgrade Time").transform;
                label.SetParent(transform, false);
                (TextMesh text, TextMesh shadow) = CampSigns.AddText(label, string.Empty, font, 0.052f, Color.white);
                text.GetComponent<MeshRenderer>().sortingOrder = 5;
                shadow.GetComponent<MeshRenderer>().sortingOrder = 4;
                bars.Add(new Bar { Place = place, Building = building, Foot = place.SignPoint, Color = ColorOf(place.Place), Label = label, Text = text, Shadow = shadow });
            }
        }

        // ----- Mesh -----

        void Draw(Transform view)
        {
            vertices.Clear();
            uvs.Clear();
            colors.Clear();
            triangles.Clear();
            long now = BuildingService.Now;
            float clock = Time.unscaledTime;
            Vector3 right = view.right, up = view.up;
            for (int i = 0; i < bars.Count; i++)
            {
                Bar bar = bars[i];
                if (bar.Place != null)
                    bar.Foot = bar.Place.SignPoint;
                float done = bar.Done > 0f ? Mathf.Clamp01((clock - bar.Done) / DoneSeconds) : 0f;
                // finished: it swells and fades
                float size = 1f + 0.22f * Mathf.Sin(done * Mathf.PI * 0.5f), alpha = 1f - done * done * done;
                Color color = bar.Color;
                Vector3 foot = bar.Foot - view.forward * InFront;
                Vector3 middle = foot + up * (Over + Height * 0.5f);
                Vector3 x = right * (Width * size), y = up * (Height * size);
                Vector3 corner = middle - x * 0.5f - y * 0.5f;

                float full = bar.Done > 0f ? 1f : Exact(bar.Building);
                Quad(corner, x, y, Frame, Tone(Color.white, alpha));
                DrawFill(corner + x * InLeft + y * InBottom, x * (InRight - InLeft), y * (InTop - InBottom), Width * (InRight - InLeft) / (Height * (InTop - InBottom)), full, color, alpha, done, clock + i * 0.7f);
                DrawArrow(foot + right * (CampSigns.Size * 0.5f + ArrowSize * 0.42f) + up * (CampSigns.Size * 0.5f), right * ArrowSize * size, up * ArrowSize * size, color, alpha, clock + i * 0.35f);

                Write(bar, now);
                bar.Label.SetPositionAndRotation(middle - view.forward * 0.1f + up * 0.012f, view.rotation);
                bar.Label.localScale = Vector3.one * size;
                Fade(bar, alpha);
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        // With the part of the second that has passed, so a short upgrade glides and does not jump.
        float Exact(string building)
        {
            BuildingUpgrades all = state.Buildings;
            double start = all.StartAt(building), ready = all.ReadyAt(building);
            double now = (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            // a clock the tests or the cheats have moved
            if (Math.Abs(now - BuildingService.Now) > 2.0)
                now = BuildingService.Now;
            return ready <= start ? 1f : Mathf.Clamp01((float)((now - start) / (ready - start)));
        }

        // The pill keeps its round ends however short it is: left end, middle, right end. ratio: length to height of the groove.
        void DrawFill(Vector3 corner, Vector3 x, Vector3 y, float ratio, float full, Color color, float alpha, float done, float clock)
        {
            float cap = 0.5f / ratio;
            // never shorter than a drop
            float end = Mathf.Lerp(cap * 2f, 1f, full);
            const float CapUv = 48f / 736f;
            Color tone = Tone(Color.Lerp(color, Color.white, done > 0f ? 0.75f * (1f - done) : 0f), alpha);
            Quad(corner, x * cap, y, Cut(Fill, 0f, CapUv), tone);
            Quad(corner + x * cap, x * (end - 2f * cap), y, Cut(Fill, CapUv, 1f - CapUv), tone);
            Quad(corner + x * (end - cap), x * cap, y, Cut(Fill, 1f - CapUv, 1f), tone);

            // the working end glows
            float beat = 0.5f + 0.5f * Mathf.Sin(clock * 4f);
            Vector3 tip = corner + x * (end - cap) + y * 0.5f, glow = y * 1.5f;
            Vector3 wide = x.normalized * glow.magnitude;
            Quad(tip - wide * 0.5f - glow * 0.5f, wide, glow, Glow, Tone(Color.Lerp(color, Color.white, 0.7f), alpha * (0.35f + 0.35f * beat)));

            // a light runs over the filled part, cut off at its ends
            float run = Mathf.Repeat(clock, ShineEvery) / ShineSeconds;
            if (run > 1f)
                return;
            float length = 2f / ratio, from = Mathf.Lerp(-length, end, run);
            float a = Mathf.Max(from, cap * 0.5f), b = Mathf.Min(from + length, end - cap * 0.5f);
            if (b > a)
                Quad(corner + x * a, x * (b - a), y, Cut(Shine, (a - from) / length, (b - from) / length), Tone(Color.white, alpha * 0.8f));
        }

        void DrawArrow(Vector3 middle, Vector3 x, Vector3 y, Color color, float alpha, float clock)
        {
            Vector3 corner = middle - x * 0.5f - y * 0.5f;
            Quad(corner, x, y, Ring, Tone(Color.white, alpha));
            Quad(corner, x, y, Disc, Tone(color, alpha));
            // two hops, then a rest
            float beat = Mathf.Repeat(clock, 1.6f) / 0.8f;
            float hop = beat < 1f ? Mathf.Abs(Mathf.Sin(beat * Mathf.PI * 2f)) : 0f;
            Quad(corner + y * (0.11f * hop - 0.01f), x, y, Arrow, Tone(Color.white, alpha));
        }

        void Write(Bar bar, long now)
        {
            long left = bar.Done > 0f ? -2 : state.Buildings.SecondsLeft(bar.Building, now);
            if (left == bar.Shown)
                return;
            bar.Shown = left;
            bar.Text.text = bar.Shadow.text = left == -2 ? "DONE!" : TimeText(left);
        }

        static void Fade(Bar bar, float alpha)
        {
            Color text = bar.Text.color, shadow = bar.Shadow.color;
            if (Mathf.Approximately(text.a, alpha))
                return;
            text.a = alpha;
            shadow.a = 0.9f * alpha;
            bar.Text.color = text;
            bar.Shadow.color = shadow;
        }

        static Color Tone(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // A part of a part, from a to b of its width.
        static Rect Cut(Rect part, float a, float b) => new Rect(part.x + part.width * a, part.y, part.width * (b - a), part.height);

        void Quad(Vector3 corner, Vector3 x, Vector3 y, Rect uv, Color color)
        {
            int n = vertices.Count;
            vertices.Add(corner);
            vertices.Add(corner + y);
            vertices.Add(corner + x + y);
            vertices.Add(corner + x);
            uvs.Add(new Vector2(uv.xMin, uv.yMin));
            uvs.Add(new Vector2(uv.xMin, uv.yMax));
            uvs.Add(new Vector2(uv.xMax, uv.yMax));
            uvs.Add(new Vector2(uv.xMax, uv.yMin));
            for (int i = 0; i < 4; i++)
                colors.Add(color);
            triangles.Add(n);
            triangles.Add(n + 1);
            triangles.Add(n + 2);
            triangles.Add(n);
            triangles.Add(n + 2);
            triangles.Add(n + 3);
        }
    }
}
