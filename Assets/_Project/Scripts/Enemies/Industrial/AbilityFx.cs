using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Enemies
{
    // What the abilities of the industrial enemies share: colors, warnings on the ground, lines, puffs, shouted lines and
    // the damage of an area. Everything that is shown is built once per enemy and then only switched on and off.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class AbilityFx
    {
        // orange is heat, cyan is current, green is gas, red is a hit that is coming
        public static readonly Color Heat = new Color(1f, 0.48f, 0.12f);
        public static readonly Color Current = new Color(0.37f, 0.89f, 1f);
        public static readonly Color Gas = new Color(0.66f, 0.88f, 0.29f);
        public static readonly Color Danger = new Color(1f, 0.2f, 0.12f);
        public static readonly Color Order = new Color(0.95f, 0.92f, 0.82f);

        // half the height of a standing figure plus its skin: from the middle of the body down to the soles
        const float HalfBody = 1.08f;
        // two area attacks never start at the same moment, so there is always one to dodge first
        const float AreaGap = 0.7f;

        static readonly Dictionary<Color, Material> clear = new Dictionary<Color, Material>();
        static readonly RaycastHit[] hits = new RaycastHit[16];
        static Mesh disc, lane, edge;
        static float nextArea;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            clear.Clear();
            disc = lane = edge = null;
            nextArea = 0f;
        }

        // ----- rules -----

        // One area attack at a time in the whole raid. Books the slot when it is free.
        public static bool TryStartArea()
        {
            if (Time.time < nextArea)
                return false;
            nextArea = Time.time + AreaGap;
            return true;
        }

        public static bool OnScreen(Vector3 position) => RangedEnemy.IsOnScreen(Camera.main, position);

        // The floor under a body.
        public static Vector3 GroundUnder(Transform body)
        {
            Vector3 p = body.position;
            p.y = Storeys.GroundAt(p, p.y - HalfBody * body.lossyScale.y);
            return p;
        }

        // How far a body of this radius can go before something solid stops it. Bodies do not count.
        public static float FreeWay(Vector3 from, Vector3 direction, float distance, float radius)
        {
            int count = Physics.SphereCastNonAlloc(from, radius, direction, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float free = distance;
            for (int i = 0; i < count; i++)
                if (hits[i].distance < free && hits[i].collider.GetComponentInParent<Health>() == null)
                    free = hits[i].distance;
            return free;
        }

        // Hurts whoever may be hurt by this enemy in a circle on its floor, but nobody behind a wall. ground is a point on the floor.
        public static int HurtCircle(Vector3 ground, float radius, float damage, GameObject source, Faction faction, float shove = 0f)
        {
            int hurt = 0;
            IReadOnlyList<Health> all = Health.Active;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (i >= all.Count)
                    continue;
                Health victim = all[i];
                Vector3 at = victim.transform.position;
                if (BossMath.FlatDistance(at, ground) <= radius && !Blast.Shielded(ground, victim) && Hurt(victim, ground, damage, source, faction, shove))
                    hurt++;
            }
            return hurt;
        }

        // One victim, if it is an enemy of the source, on its floor and not dodging. from: where the shove comes from.
        public static bool Hurt(Health victim, Vector3 from, float damage, GameObject source, Faction faction, float shove = 0f)
        {
            if (victim == null || victim.IsDead || !Factions.CanHurt(Team.Enemy, faction, victim.Team, victim.Faction))
                return false;
            Vector3 at = victim.transform.position;
            if (!Storeys.Same(at.y, from.y + HalfBody))
                return false;
            if (!victim.TakeDamage(new DamageInfo(damage, Team.Enemy, at, source, DamageFlags.None, faction)))
                return false;
            if (shove > 0f && !victim.IsDead)
                KnockbackReceiver.Throw(victim.gameObject, BlastMath.ThrowDirection(from, at, Vector3.forward) * shove);
            return true;
        }

        // A line over the head, for what is about to happen. Not limited like the small talk of Barks: it is a warning.
        public static void Shout(RangedEnemy speaker, string line, Color color)
        {
            if (speaker != null && !string.IsNullOrEmpty(line) && OnScreen(speaker.transform.position))
                BarkBubbles.Show(speaker.transform, speaker.HeadHeight, line, color, true);
        }

        // ----- things to look at -----

        // A see-through flat color (one shared material per color).
        public static Material Clear(Color color)
        {
            if (clear.TryGetValue(color, out Material material) && material != null)
                return material;
            FxAssets assets = FxAssets.Load();
            if (assets == null || assets.smoke == null)
                return EnemyAccents.MaterialFor(color);
            material = new Material(assets.smoke) { name = "AbilityMark" };
            material.SetColor("_BaseColor", color);
            clear[color] = material;
            return material;
        }

        public static LineRenderer Line(string name, Transform parent, Color color, float width, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = EnemyAccents.MaterialFor(color);
            line.enabled = false;
            return line;
        }

        // A jagged line between two points, new on every call: current.
        public static void Jag(LineRenderer line, Vector3 from, Vector3 to, float amount)
        {
            int last = line.positionCount - 1;
            for (int i = 0; i <= last; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)last);
                if (i > 0 && i < last)
                    p += Random.insideUnitSphere * amount;
                line.SetPosition(i, p);
            }
            line.enabled = true;
        }

        // A small particle system that is switched with Play and Stop (soft puffs or glowing sparks).
        public static ParticleSystem Puffs(string name, Transform parent, bool glow, Color color, float size, float life, float rate, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.startSpeed = 0f;
            main.maxParticles = max;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1f));
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            FxAssets assets = FxAssets.Load();
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = assets != null ? (glow ? assets.glow : assets.smoke) : EnemyAccents.MaterialFor(color);
            return system;
        }

        // ----- flat meshes, one meter in size, looking up -----

        public static Mesh Disc => disc != null ? disc : disc = Sector(360f);

        public static Mesh Edge => edge != null ? edge : edge = Band(0.94f);

        public static Mesh Lane => lane != null ? lane : lane = Flat("AbilityLane",
            new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 1f), new Vector3(0.5f, 0f, 1f), new Vector3(0.5f, 0f, 0f) }, new[] { 0, 1, 2, 0, 2, 3 });

        // A slice of a circle around +z with its tip at the origin.
        public static Mesh Sector(float degrees)
        {
            int steps = Mathf.Max(6, Mathf.CeilToInt(degrees / 10f));
            var vertices = new Vector3[steps + 2];
            var triangles = new int[steps * 3];
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(-degrees * 0.5f, degrees * 0.5f, i / (float)steps);
                vertices[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                if (i == steps)
                    break;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            return Flat("AbilitySector", vertices, triangles);
        }

        static Mesh Band(float inner)
        {
            const int Steps = 48;
            var vertices = new Vector3[Steps * 2];
            var triangles = new int[Steps * 6];
            for (int i = 0; i < Steps; i++)
            {
                float a = i * Mathf.PI * 2f / Steps;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                vertices[i * 2] = dir * inner;
                vertices[i * 2 + 1] = dir;
                int n = (i + 1) % Steps * 2, t = i * 6;
                triangles[t] = i * 2; triangles[t + 1] = i * 2 + 1; triangles[t + 2] = n + 1;
                triangles[t + 3] = i * 2; triangles[t + 4] = n + 1; triangles[t + 5] = n;
            }
            return Flat("AbilityEdge", vertices, triangles);
        }

        static Mesh Flat(string name, Vector3[] vertices, int[] triangles)
        {
            // the see-through material carries a soft dot: every vertex looks at its middle, so the color is even
            var uv = new Vector2[vertices.Length];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                uv[i] = new Vector2(0.5f, 0.5f);
                normals[i] = Vector3.up;
                colors[i] = Color.white;
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, normals = normals, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // A warning on the ground: a pale shape that shows where it hits and a fill that shows when. Lies in the world, not
    // under the enemy, so it does not turn or grow with it. The owner hides it and destroys it with itself.
    public sealed class GroundMark
    {
        const float Lift = 0.06f;

        readonly GameObject root;
        readonly Transform fill;

        GroundMark(string name, Mesh shape, Mesh outline, Color color)
        {
            root = new GameObject(name);
            Color pale = color;
            pale.a = 0.22f;
            Add("Area", shape, AbilityFx.Clear(pale), 0f);
            Color strong = color;
            strong.a = 0.45f;
            fill = Add("Fill", shape, AbilityFx.Clear(strong), 0.01f);
            if (outline != null)
                Add("Edge", outline, EnemyAccents.MaterialFor(color), 0.02f);
            root.SetActive(false);
        }

        public static GroundMark Disc(Color color) => new GroundMark("Warning Ring", AbilityFx.Disc, AbilityFx.Edge, color);
        public static GroundMark Lane(Color color) => new GroundMark("Warning Lane", AbilityFx.Lane, null, color);
        public static GroundMark Sector(Color color, float degrees) => new GroundMark("Warning Cone", AbilityFx.Sector(degrees), null, color);

        Transform Add(string name, Mesh mesh, Material material, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        public bool Visible => root != null && root.activeSelf;

        public void ShowDisc(Vector3 ground, float radius, float filled) => Show(ground, Vector3.forward, radius, radius, filled, filled);

        public void ShowSector(Vector3 ground, Vector3 direction, float range, float filled) => Show(ground, direction, range, range, filled, filled);

        public void ShowLane(Vector3 ground, Vector3 direction, float width, float length, float filled) => Show(ground, direction, width, length, 1f, filled);

        void Show(Vector3 ground, Vector3 direction, float width, float length, float fillX, float fillZ)
        {
            if (root == null)
                return;
            Transform t = root.transform;
            direction.y = 0f;
            t.SetPositionAndRotation(new Vector3(ground.x, ground.y + Lift, ground.z),
                direction.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(direction) : Quaternion.identity);
            t.localScale = new Vector3(width, 1f, length);
            fill.localScale = new Vector3(Mathf.Clamp01(fillX), 1f, Mathf.Clamp01(fillZ));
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
        }
    }
}
