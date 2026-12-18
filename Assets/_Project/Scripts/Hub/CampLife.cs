using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Characters;
using Dustline.Profile;
using UnityEngine;

namespace Dustline.Hub
{
    // What makes the camp feel lived in: a camp fire with smoke and flickering light, dust in the air, tufts of dry grass
    // and pebbles on the empty ground, and people who move in and wander about as the camp grows.
    public class CampLife : MonoBehaviour
    {
        const int MaxSettlers = 6;
        const float SettlerSpeed = 1.3f;
        const int Tufts = 170;

        class Settler
        {
            public Transform Root;
            public CharacterVisual Visual;
            public Vector3 Target;
            public float WaitUntil;
        }

        static readonly Vector3 FireSpot = new Vector3(22f, 0f, 17f);

        BaseLayout layout;
        GameObject model;
        CosmeticCatalog cosmetics;
        Material particleMaterial, grassMaterial, stoneMaterial;
        Light fireLight;
        readonly List<Settler> settlers = new List<Settler>();
        readonly List<(Transform t, Vector2Int cell)> clutter = new List<(Transform, Vector2Int)>();
        System.Random random = new System.Random(11);

        public void Init(BaseLayout baseLayout, GameObject characterModel, CosmeticCatalog catalog)
        {
            layout = baseLayout;
            model = characterModel;
            cosmetics = catalog;

            var particle = Resources.Load<Material>("Fx/CampParticle");
            var lit = Resources.Load<Material>("Fx/Clutter");
            if (particle != null)
                particleMaterial = new Material(particle);
            if (lit != null)
            {
                grassMaterial = new Material(lit) { color = new Color(0.55f, 0.56f, 0.24f) };
                stoneMaterial = new Material(lit) { color = new Color(0.52f, 0.47f, 0.41f) };
            }

            if (particleMaterial != null)
                BuildFire();
            if (grassMaterial != null)
                BuildClutter();

            layout.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (layout != null)
                layout.Changed -= Refresh;
            Destroy(particleMaterial);
            Destroy(grassMaterial);
            Destroy(stoneMaterial);
        }

        int Buildings
        {
            get
            {
                int count = 0;
                foreach (PlacedObject placed in layout.Objects)
                    if (HubPlaceInfo.ForBuilding(placed.definitionId) != HubPlace.None)
                        count++;
                return count;
            }
        }

        // Clutter disappears under whatever is built on it, and every building brings somebody along.
        void Refresh()
        {
            var occupied = new List<RectInt>();
            foreach (PlacedObject placed in layout.Objects)
                occupied.Add(layout.GetBounds(placed));

            foreach (var (t, cell) in clutter)
            {
                bool free = true;
                foreach (RectInt rect in occupied)
                    free &= !rect.Contains(cell);
                t.gameObject.SetActive(free);
            }

            // nobody stays walled in: whoever stands where something was built moves to the fire
            foreach (Settler s in settlers)
                foreach (RectInt rect in occupied)
                    if (rect.Contains(new Vector2Int((int)s.Root.position.x, (int)s.Root.position.z)))
                        s.Root.position = s.Target = FireSpot + new Vector3(-2f, 0f, -1f);

            // the fire only burns once the player has put up a camp fire
            PlacedObject campfire = null;
            foreach (PlacedObject placed in layout.Objects)
                if (placed.definitionId == "campfire")
                    campfire = placed;
            if (fireRoot != null)
            {
                fireRoot.gameObject.SetActive(campfire != null);
                if (campfire != null)
                {
                    Vector2 center = layout.GetBounds(campfire).center;
                    fireRoot.position = new Vector3(center.x, 0f, center.y) - FireSpot;
                }
            }

            int wanted = Mathf.Min(MaxSettlers, Buildings);
            while (settlers.Count < wanted && model != null)
                AddSettler();
        }

        // ----- Fire and air -----

        Transform fireRoot;

        void BuildFire()
        {
            fireRoot = new GameObject("Fire").transform;
            fireRoot.SetParent(transform, false);
            Particles("Flames", FireSpot + Vector3.up * 0.25f, 18f, 0.7f, 0.9f, 0.45f, new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.45f, 0.1f, 0.45f));
            Particles("Sparks", FireSpot + Vector3.up * 0.5f, 6f, 1.6f, 1.5f, 0.08f, new Color(1f, 0.8f, 0.3f, 1f), new Vector3(0.4f, 0.1f, 0.4f));
            Particles("Smoke", FireSpot + Vector3.up * 1.1f, 5f, 5f, 0.8f, 0.9f, new Color(0.55f, 0.53f, 0.5f, 0.28f), new Vector3(0.3f, 0.1f, 0.3f));
            Particles("Dust", new Vector3(layout.Width * 0.5f, 1.6f, layout.Depth * 0.5f), 14f, 7f, 0.12f, 0.09f, new Color(1f, 0.9f, 0.65f, 0.5f),
                new Vector3(layout.Width, 2.5f, layout.Depth));

            var go = new GameObject("Fire Light");
            go.transform.SetParent(transform, false);
            go.transform.SetParent(fireRoot, false);
            go.transform.position = FireSpot + Vector3.up * 1.2f;
            fireLight = go.AddComponent<Light>();
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.62f, 0.25f);
            fireLight.range = 9f;
            fireLight.intensity = 3f;
        }

        void Particles(string particleName, Vector3 position, float rate, float life, float speed, float size, Color color, Vector3 box)
        {
            var go = new GameObject(particleName);
            go.SetActive(false);
            go.transform.SetParent(fireRoot, false);
            go.transform.position = position;

            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;
            main.prewarm = true;
            main.loop = true;

            var emission = system.emission;
            emission.rateOverTime = rate;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.05f, 0.35f);
            velocity.y = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(true);
        }

        // ----- Ground clutter -----

        void BuildClutter()
        {
            Mesh tuft = TuftMesh();
            GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh pebble = probe.GetComponent<MeshFilter>().sharedMesh;
            Destroy(probe);

            var parent = new GameObject("Clutter").transform;
            parent.SetParent(transform, false);
            for (int i = 0; i < Tufts; i++)
            {
                float x = (float)random.NextDouble() * layout.Width;
                float z = (float)random.NextDouble() * layout.Depth;
                bool stone = i % 4 == 0;

                var go = new GameObject(stone ? "Pebble" : "Tuft");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(x, stone ? 0.02f : 0f, z);
                go.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                float s = 0.6f + (float)random.NextDouble() * 0.8f;
                go.transform.localScale = stone ? new Vector3(0.3f, 0.14f, 0.24f) * s : Vector3.one * s;
                go.AddComponent<MeshFilter>().sharedMesh = stone ? pebble : tuft;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = stone ? stoneMaterial : grassMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                clutter.Add((go.transform, new Vector2Int((int)x, (int)z)));
            }
        }

        // A few upright blades, seen from both sides.
        static Mesh TuftMesh()
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f;
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 foot = side * 0.12f;
                var across = new Vector3(-side.z, 0f, side.x) * 0.05f;
                int n = points.Count;
                points.Add(foot - across);
                points.Add(foot + across);
                points.Add(foot + side * 0.14f + Vector3.up * (0.28f + 0.1f * (i % 3)));
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 1 });
            }

            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            var up = new Vector3[points.Count];
            for (int i = 0; i < up.Length; i++)
                up[i] = Vector3.up;
            mesh.normals = up;
            return mesh;
        }

        // ----- Settlers -----

        static readonly string[] Hair = { "hair_short", "hair_long", "hair_bun", "hair_buzz", "hair_mohawk" };
        static readonly string[] Tops = { "top_basic", "top_green", "top_blue", "top_red", "top_black" };
        static readonly string[] Pants = { "pants_basic", "pants_brown", "pants_black", "pants_camo" };
        static readonly string[] Hats = { "", "", "hat_cap", "hat_beanie", "hat_cowboy" };

        string Any(string[] options) => options[random.Next(options.Length)];

        void AddSettler()
        {
            var go = new GameObject("Settler");
            go.transform.SetParent(transform, false);
            // the first one sits by the fire, later ones arrive from the gate
            go.transform.position = settlers.Count == 0 ? FireSpot + new Vector3(-2f, 0f, 0f) : new Vector3(16f + (float)random.NextDouble() * 2f - 1f, 0f, 26f);

            CharacterVisual visual = CharacterVisual.Create(model, go.transform);
            visual.Apply(new Appearance
            {
                skinTone = random.Next(4),
                hairColor = random.Next(6),
                hair = Any(Hair),
                hat = Any(Hats),
                top = Any(Tops),
                pants = Any(Pants),
                backpack = string.Empty
            }, cosmetics);

            settlers.Add(new Settler { Root = go.transform, Visual = visual, Target = go.transform.position, WaitUntil = Time.time + 1f });
        }

        bool Walkable(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            int steps = Mathf.CeilToInt(way.magnitude / 0.5f);
            for (int i = 1; i <= steps; i++)
            {
                Vector3 p = from + way * (i / (float)steps);
                if (p.x < 1f || p.z < 1f || p.x > layout.Width - 1f || p.z > layout.Depth - 1f)
                    return false;

                var cell = new Vector2Int((int)p.x, (int)p.z);
                foreach (PlacedObject placed in layout.Objects)
                    if (layout.GetBounds(placed).Contains(cell))
                        return false;
                foreach (RectInt obstacle in layout.Obstacles)
                    if (obstacle.Contains(cell) && i > 2)
                        return false;
            }

            return true;
        }

        void Update()
        {
            if (fireLight != null)
                fireLight.intensity = 2.6f + Mathf.PerlinNoise(Time.time * 7f, 0.3f) * 1.4f;

            foreach (Settler s in settlers)
            {
                Vector3 way = s.Target - s.Root.position;
                way.y = 0f;
                bool walking = way.magnitude > 0.15f && Time.time >= s.WaitUntil;
                if (walking)
                {
                    s.Root.position += way.normalized * Mathf.Min(way.magnitude, SettlerSpeed * Time.deltaTime);
                    s.Root.rotation = Quaternion.RotateTowards(s.Root.rotation, Quaternion.LookRotation(way), 360f * Time.deltaTime);
                }
                else if (way.magnitude <= 0.15f)
                {
                    // rest a moment, then look for the next place that can be reached in a straight line
                    s.WaitUntil = Time.time + 2f + (float)random.NextDouble() * 5f;
                    Vector3 next = s.Root.position + new Vector3((float)random.NextDouble() * 14f - 7f, 0f, (float)random.NextDouble() * 14f - 7f);
                    if (Walkable(s.Root.position, next))
                        s.Target = next;
                }

                s.Visual.Tick(Time.deltaTime, walking ? 0.35f : 0f, false, false);
            }
        }
    }
}
