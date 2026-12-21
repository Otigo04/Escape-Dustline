using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // What the player sees of a hazard: a painted edge on the floor that is always there, a glow that builds up during
    // the warning, and embers, steam, gas or arcs. Built when the player first comes near, paused when he is away.
    // No lights, no colliders, and nothing is allocated once it stands.
    public sealed class HazardVisual : MonoBehaviour
    {
        const int CirclePoints = 40;
        const int ArcCount = 3, ArcPoints = 7;
        const float EdgeHeight = 0.05f;

        IndustrialLayout.HazardKind kind;
        Rect area;
        float radius;
        float ground;
        bool built;
        bool shown;
        HazardPhase lastPhase = (HazardPhase)(-1);
        bool lastPowered = true;
        float nextArc;

        LineRenderer edge;
        Renderer glow, fill;
        ParticleSystem particles, second;
        LineRenderer[] arcs;
        MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public void Setup(IndustrialLayout.HazardKind newKind, Rect newArea, float newRadius, float groundY)
        {
            kind = newKind;
            area = newArea;
            radius = newRadius;
            ground = groundY;
        }

        public void Resize(Rect newArea, float newRadius)
        {
            area = newArea;
            radius = newRadius;
            if (!built)
                return;
            PlaceEdge();
            PlaceGlow();
            if (particles != null)
            {
                ParticleSystem.ShapeModule shape = particles.shape;
                shape.scale = ParticleBox();
                ParticleSystem.EmissionModule emission = particles.emission;
                emission.rateOverTime = GasRate();
            }
        }

        // The colour of the painted edge and of the word over it.
        public static Color WarnColor(IndustrialLayout.HazardKind kind)
        {
            switch (kind)
            {
                case IndustrialLayout.HazardKind.Gas: return new Color(0.62f, 0.86f, 0.24f);
                case IndustrialLayout.HazardKind.Transformer: return new Color(0.35f, 0.85f, 1f);
                case IndustrialLayout.HazardKind.Steam: return new Color(0.92f, 0.94f, 0.96f);
                case IndustrialLayout.HazardKind.Conveyor: return new Color(0.95f, 0.72f, 0.18f);
                default: return new Color(1f, 0.5f, 0.14f);
            }
        }

        static Color HotColor(IndustrialLayout.HazardKind kind)
        {
            switch (kind)
            {
                case IndustrialLayout.HazardKind.Gas: return new Color(0.55f, 0.9f, 0.2f);
                case IndustrialLayout.HazardKind.Transformer: return new Color(0.4f, 0.9f, 1f);
                case IndustrialLayout.HazardKind.Steam: return Color.white;
                case IndustrialLayout.HazardKind.Press:
                case IndustrialLayout.HazardKind.Train: return new Color(1f, 0.14f, 0.08f);
                default: return new Color(1f, 0.36f, 0.06f);
            }
        }

        bool AlwaysHot => kind == IndustrialLayout.HazardKind.Gas || kind == IndustrialLayout.HazardKind.FurnaceHeat || kind == IndustrialLayout.HazardKind.Fire;
        bool Molten => kind == IndustrialLayout.HazardKind.SlagChannel || kind == IndustrialLayout.HazardKind.CastingLine;

        // Called every frame by the zone. progress runs 0..1 through the warning.
        public void Show(bool near, HazardPhase phase, float progress, bool powered)
        {
            if (!near)
            {
                if (shown)
                    SetShown(false);
                return;
            }
            if (!built)
                Build();
            if (!shown)
                SetShown(true);

            if (phase != lastPhase || powered != lastPowered)
            {
                lastPhase = phase;
                lastPowered = powered;
                ApplyPhase(phase);
            }
            Animate(phase, progress);
        }

        void SetShown(bool on)
        {
            shown = on;
            lastPhase = (HazardPhase)(-1);
            if (edge != null)
                edge.enabled = on;
            if (glow != null)
                glow.enabled = on;
            if (fill != null)
                fill.enabled = on;
            if (!on)
            {
                Emit(particles, false);
                Emit(second, false);
                ShowArcs(false);
            }
        }

        // ---------- building ----------

        void Build()
        {
            built = true;
            block = new MaterialPropertyBlock();
            FxAssets fx = FxAssets.Load();
            if (fx == null)
                return;

            // belts are moving parts with their own arrows (ConveyorBelt)
            if (kind != IndustrialLayout.HazardKind.Conveyor)
            {
                edge = HazardParts.Line(transform, "Hazard Edge", fx.solid, 0.1f);
                edge.loop = true;
                PlaceEdge();
            }

            if (Molten)
            {
                fill = HazardParts.Quad(transform, "Hazard Fill", fx.solid);
                fill.transform.position = new Vector3(area.center.x, ground + 0.03f, area.center.y);
                fill.transform.localScale = new Vector3(area.width - 0.3f, area.height - 0.3f, 1f);
            }

            if (kind != IndustrialLayout.HazardKind.Conveyor && kind != IndustrialLayout.HazardKind.Train)
            {
                glow = HazardParts.Quad(transform, "Hazard Glow", fx.glow);
                PlaceGlow();
            }

            Vector3 at = new Vector3(area.center.x, ground + 0.15f, area.center.y);
            Vector3 box = ParticleBox();
            switch (kind)
            {
                case IndustrialLayout.HazardKind.SlagChannel:
                case IndustrialLayout.HazardKind.CastingLine:
                    particles = AmbientParticles.Create(transform, "Embers", at, 26f, 1.1f, 2f, 0.14f, new Color(1f, 0.55f, 0.15f, 0.95f), box, fx.glow);
                    break;
                case IndustrialLayout.HazardKind.FurnaceHeat:
                    particles = AmbientParticles.Create(transform, "Heat", at, 12f, 1.6f, 1.6f, 0.5f, new Color(1f, 0.42f, 0.12f, 0.16f), box, fx.glow);
                    break;
                case IndustrialLayout.HazardKind.Transformer:
                    particles = AmbientParticles.Create(transform, "Sparks", at + Vector3.up, 22f, 0.35f, 3f, 0.13f, new Color(0.5f, 0.92f, 1f, 1f), box, fx.spark);
                    arcs = new LineRenderer[ArcCount];
                    for (int i = 0; i < ArcCount; i++)
                    {
                        arcs[i] = HazardParts.Line(transform, "Arc", fx.beam, 0.22f);
                        arcs[i].positionCount = ArcPoints;
                        arcs[i].startColor = arcs[i].endColor = new Color(0.55f, 0.92f, 1f);
                        arcs[i].enabled = false;
                    }
                    break;
                case IndustrialLayout.HazardKind.Steam:
                    // a thin thread that warns, and the plume
                    second = AmbientParticles.Create(transform, "Steam Thread", at, 9f, 0.8f, 2.6f, 0.22f, new Color(0.95f, 0.96f, 1f, 0.6f), new Vector3(0.12f, 0.1f, 0.12f), fx.smoke);
                    particles = AmbientParticles.Create(transform, "Steam Plume", at, 55f, 0.9f, 4.5f, 1.3f, new Color(0.93f, 0.95f, 0.98f, 0.62f), new Vector3(radius, 0.2f, radius), fx.smoke);
                    break;
                case IndustrialLayout.HazardKind.Gas:
                    particles = AmbientParticles.Create(transform, "Gas", at + Vector3.up * 0.3f, GasRate(), 3.2f, 0.3f, 2f, new Color(0.5f, 0.72f, 0.2f, 0.3f), box, fx.smoke);
                    break;
                case IndustrialLayout.HazardKind.Fire:
                    particles = AmbientParticles.Create(transform, "Flames", at, 34f, 0.75f, 2.2f, 0.75f, new Color(1f, 0.46f, 0.12f, 0.8f), box * 0.8f, fx.glow);
                    second = AmbientParticles.Create(transform, "Fire Smoke", at + Vector3.up * 1.1f, 5f, 2.4f, 1.5f, 1.1f, new Color(0.13f, 0.12f, 0.11f, 0.45f), box * 0.5f, fx.smoke);
                    break;
            }
        }

        float GasRate()
        {
            float surface = radius > 0f ? Mathf.PI * radius * radius : area.width * area.height;
            return Mathf.Clamp(surface * 0.16f, 6f, 30f);
        }

        Vector3 ParticleBox() => radius > 0f
            ? new Vector3(radius * 1.4f, 0.2f, radius * 1.4f)
            : new Vector3(Mathf.Max(0.2f, area.width - 0.6f), 0.2f, Mathf.Max(0.2f, area.height - 0.6f));

        void PlaceEdge()
        {
            if (edge == null)
                return;
            float y = ground + EdgeHeight;
            if (radius <= 0f)
            {
                edge.positionCount = 4;
                edge.SetPosition(0, new Vector3(area.xMin, y, area.yMin));
                edge.SetPosition(1, new Vector3(area.xMin, y, area.yMax));
                edge.SetPosition(2, new Vector3(area.xMax, y, area.yMax));
                edge.SetPosition(3, new Vector3(area.xMax, y, area.yMin));
                return;
            }
            edge.positionCount = CirclePoints;
            for (int i = 0; i < CirclePoints; i++)
            {
                float a = i * Mathf.PI * 2f / CirclePoints;
                edge.SetPosition(i, new Vector3(area.center.x + Mathf.Cos(a) * radius, y, area.center.y + Mathf.Sin(a) * radius));
            }
        }

        void PlaceGlow()
        {
            if (glow == null)
                return;
            // the soft dot fades towards its rim, so it is drawn a little larger than the zone
            glow.transform.position = new Vector3(area.center.x, ground + 0.07f, area.center.y);
            glow.transform.localScale = new Vector3(area.width * 1.5f + 0.4f, area.height * 1.5f + 0.4f, 1f);
        }

        // ---------- running ----------

        void ApplyPhase(HazardPhase phase)
        {
            bool hot = phase == HazardPhase.Hot, warn = phase == HazardPhase.Warn;
            switch (kind)
            {
                case IndustrialLayout.HazardKind.Steam:
                    Emit(particles, hot);
                    Emit(second, warn);
                    break;
                case IndustrialLayout.HazardKind.Transformer:
                    Emit(particles, hot || warn);
                    ShowArcs(hot);
                    break;
                case IndustrialLayout.HazardKind.SlagChannel:
                case IndustrialLayout.HazardKind.CastingLine:
                    Emit(particles, hot || warn);
                    break;
                default:
                    Emit(particles, hot);
                    Emit(second, hot);
                    break;
            }
        }

        void Animate(HazardPhase phase, float progress)
        {
            float time = Time.time;
            Color warnColor = WarnColor(kind), hotColor = HotColor(kind);
            // faster and faster until it goes off
            float blink = 0.5f + 0.5f * Mathf.Sin(time * Mathf.Lerp(9f, 24f, progress));
            float breath = 0.5f + 0.5f * Mathf.Sin(time * 2.3f);

            Color line;
            float width, shine;
            switch (phase)
            {
                case HazardPhase.Warn:
                    line = Color.Lerp(warnColor, hotColor, blink);
                    width = Mathf.Lerp(0.12f, 0.22f, blink);
                    shine = Mathf.Lerp(0.12f, 0.6f, progress);
                    break;
                case HazardPhase.Hot:
                    line = AlwaysHot ? warnColor : hotColor;
                    width = AlwaysHot ? 0.12f : 0.2f;
                    shine = AlwaysHot ? Mathf.Lerp(0.16f, 0.3f, breath) : Mathf.Lerp(0.7f, 0.95f, breath);
                    break;
                default:
                    // worn paint
                    line = warnColor * 0.42f;
                    width = 0.1f;
                    shine = 0f;
                    break;
            }

            if (edge != null)
            {
                Tint(edge, line);
                edge.widthMultiplier = width;
            }
            if (glow != null)
            {
                hotColor.a = shine;
                Tint(glow, hotColor);
            }
            if (fill != null)
            {
                float heat = phase == HazardPhase.Hot ? 0.85f + 0.15f * breath : phase == HazardPhase.Warn ? progress * 0.75f : 0f;
                Tint(fill, Color.Lerp(new Color(0.11f, 0.1f, 0.1f), new Color(1f, 0.45f, 0.08f), heat));
            }
            if (arcs != null && phase == HazardPhase.Hot && time >= nextArc)
            {
                nextArc = time + 0.07f;
                for (int i = 0; i < arcs.Length; i++)
                    Strike(arcs[i]);
            }
        }

        // a new jagged way across the yard
        void Strike(LineRenderer arc)
        {
            var from = new Vector3(Random.Range(area.xMin, area.xMax), ground + Random.Range(0.4f, 2.4f), area.yMin + Random.Range(0f, area.height * 0.4f));
            var to = new Vector3(Random.Range(area.xMin, area.xMax), ground + Random.Range(0.4f, 2.4f), area.yMax - Random.Range(0f, area.height * 0.4f));
            for (int i = 0; i < ArcPoints; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (ArcPoints - 1f));
                if (i > 0 && i < ArcPoints - 1)
                    p += new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.35f, 0.35f), Random.Range(-0.5f, 0.5f));
                arc.SetPosition(i, p);
            }
        }

        void ShowArcs(bool on)
        {
            if (arcs == null)
                return;
            foreach (LineRenderer arc in arcs)
                arc.enabled = on;
        }

        static void Emit(ParticleSystem system, bool on)
        {
            if (system == null)
                return;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = on;
        }

        void Tint(Renderer target, Color color)
        {
            block.SetColor(BaseColor, color);
            target.SetPropertyBlock(block);
        }
    }

    // Plain parts for the hazards and events: boxes, quads and lines from shared meshes and a few shared materials. They
    // stand in for models that are missing, and none of them casts light or collides by itself.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HazardParts
    {
        public static readonly Color Steel = new Color(0.25f, 0.27f, 0.29f);
        public static readonly Color Dark = new Color(0.13f, 0.13f, 0.14f);
        public static readonly Color Rust = new Color(0.42f, 0.23f, 0.14f);
        public static readonly Color Yellow = new Color(0.82f, 0.6f, 0.12f);
        public static readonly Color Red = new Color(0.72f, 0.13f, 0.09f);

        static readonly Dictionary<Color, Material> paints = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();
        static Mesh cube, quad;
        // the moving pieces the scene builder placed, looked up once per scene
        static readonly string[] MovingPieces = { "Press_Plate", "Train_Loco", "Train_Wagon_Open", "Crossing_Barrier", "Vault_Door", "Magnet_Hook", "Light_" };
        static readonly List<Transform> pieces = new List<Transform>();
        static readonly HashSet<Transform> taken = new HashSet<Transform>();
        static bool scanned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Release();

        // when the raid is over
        public static void Release()
        {
            foreach (Material m in paints.Values)
                if (m != null)
                    Object.Destroy(m);
            foreach (Material m in glows.Values)
                if (m != null)
                    Object.Destroy(m);
            paints.Clear();
            glows.Clear();
            pieces.Clear();
            taken.Clear();
            scanned = false;
        }

        static void Scan()
        {
            if (scanned)
                return;
            scanned = true;
            pieces.Clear();
            taken.Clear();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                string name = t.name;
                foreach (string prefix in MovingPieces)
                    // the root of a piece, not the mesh of the same name inside it
                    if (name.StartsWith(prefix, System.StringComparison.Ordinal) && (t.parent == null || !t.parent.name.StartsWith(prefix, System.StringComparison.Ordinal)))
                        pieces.Add(t);
            }
        }

        // The nearest placed piece with this name that nobody uses yet, or null.
        public static Transform InScene(string prefix, Vector3 near, float within)
        {
            Scan();
            Transform best = null;
            float bestSqr = within * within;
            foreach (Transform t in pieces)
            {
                if (t == null || taken.Contains(t) || !t.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    continue;
                float sqr = (t.position - near).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = t;
                }
            }
            if (best != null)
                taken.Add(best);
            return best;
        }

        public static void AllInScene(string prefix, List<Transform> into)
        {
            Scan();
            foreach (Transform t in pieces)
                if (t != null && t.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    into.Add(t);
        }

        static Mesh Shared(ref Mesh cached, PrimitiveType type)
        {
            if (cached == null)
            {
                GameObject probe = GameObject.CreatePrimitive(type);
                probe.SetActive(false);
                cached = probe.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(probe);
            }
            return cached;
        }

        static Material Paint(Color color)
        {
            if (paints.TryGetValue(color, out Material material) && material != null)
                return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return Glow(color);
            material = new Material(shader) { name = "Hazard Paint" };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            paints[color] = material;
            return material;
        }

        static Material Glow(Color color)
        {
            if (glows.TryGetValue(color, out Material material) && material != null)
                return material;
            FxAssets fx = FxAssets.Load();
            if (fx == null || fx.solid == null)
                return null;
            material = new Material(fx.solid) { name = "Hazard Glow" };
            material.SetColor("_BaseColor", color);
            glows[color] = material;
            return material;
        }

        static MeshRenderer Make(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            // the moonlight reaches what was made after the raid began, too
            renderer.renderingLayerMask |= NightFill.FillLayer;
            return renderer;
        }

        public static MeshRenderer Box(Transform parent, string name, Vector3 localPosition, Vector3 size, Color color, bool glows = false)
        {
            MeshRenderer renderer = Make(parent, name, Shared(ref cube, PrimitiveType.Cube), glows ? Glow(color) : Paint(color));
            renderer.transform.localPosition = localPosition;
            renderer.transform.localScale = size;
            if (glows)
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // A quad lying flat, facing up. Its local scale is x and z of the ground.
        public static MeshRenderer Quad(Transform parent, string name, Material material)
        {
            MeshRenderer renderer = Make(parent, name, Shared(ref quad, PrimitiveType.Quad), material);
            renderer.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        public static LineRenderer Line(Transform parent, string name, Material material, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        // The first child, at any depth, whose name starts like this (exported pieces may carry a suffix).
        public static Transform Find(Transform root, string prefix)
        {
            if (root == null)
                return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    return t;
            return null;
        }

        // Models keep their look; the part that owns them brings its own colliders.
        public static void DropColliders(Transform root)
        {
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
        }
    }
}
