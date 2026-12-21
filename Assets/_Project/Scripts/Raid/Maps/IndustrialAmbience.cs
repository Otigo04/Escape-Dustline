using System.Collections.Generic;
using Dustline.Core;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // The air of the Industrial Zone: soot drifting down, a drizzle with wet patches in some raids, and fixed sources
    // (steam at pipes, sparks over the transformers, embers over the smelter, the refinery flare). Everything lives
    // around the player only and stays out of the buildings. No sounds, no colliders, no lights, no effect on the fight.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class IndustrialAmbience : MonoBehaviour
    {
        public const int MaxSoot = 60, MaxDrops = 110;
        public const float RainChance = 0.4f;
        public const float SourceRange = 30f;
        const float SootLife = 5f, DropLife = 0.55f;
        // half of the area around the player that gets soot and rain (the view is about 23 x 14 m)
        const float Reach = 15f;
        const int Puddles = 60;

        static readonly Color Soot = new Color(0.42f, 0.404f, 0.392f, 0.75f); // #6B6764
        static readonly Color Drop = new Color(0.72f, 0.78f, 0.84f, 0.4f);
        static readonly Color Steam = new Color(0.82f, 0.85f, 0.87f, 0.3f);
        static readonly Color Spark = new Color(0.7f, 0.88f, 1f, 0.95f);
        static readonly Color Ember = new Color(1f, 0.45f, 0.12f, 0.9f);
        static readonly Color Flame = new Color(1f, 0.52f, 0.16f, 0.75f);

        // pipes, tanks and the cooling tower; the steam valves that hurt are hazards of their own
        static readonly Vector3[] SteamAt =
        {
            new Vector3(-76f, 8.5f, 50f), new Vector3(-18.2f, 2.6f, 11.5f), new Vector3(-18f, 9f, 46f), new Vector3(-8f, 9f, 46f),
            new Vector3(-48f, 7f, 30f), new Vector3(-30f, 5.6f, 50f), new Vector3(-12f, 6f, 32f), new Vector3(88f, 1.8f, 80.5f)
        };
        static readonly Vector3[] SparksAt = { new Vector3(-81f, 3.1f, -1f), new Vector3(-73.5f, 3.1f, -1f), new Vector3(-77.2f, 3.1f, 6.4f) };
        static readonly Vector3[] EmbersAt = { new Vector3(52.5f, 3f, 86f), new Vector3(51.5f, 0.4f, 77f) };
        static readonly Vector3 FlareAt = new Vector3(0f, 11.1f, 52f);

        struct Source
        {
            public ParticleSystem System;
            public Vector3 At;
        }

        readonly List<Source> sources = new List<Source>();
        ParticleSystem soot, rain;
        Mesh puddles;
        Material wet;
        float sootDue, rainDue, nextCheck;

        public bool Raining => rain != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => SceneManager.sceneLoaded -= OnSceneLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            if (scene.name != SceneNames.RaidIndustrial || FindAnyObjectByType<IndustrialAmbience>() != null)
                return;
            var go = new GameObject("Industrial Ambience");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<IndustrialAmbience>();
        }

        void Start()
        {
            var soft = Resources.Load<Material>("Fx/CampParticle");
            if (soft == null)
            {
                enabled = false;
                return;
            }

            // both are fed by hand (Fall), so nothing falls inside a building
            soot = AmbientParticles.Create(transform, "Soot", Vector3.zero, 0f, SootLife, -0.8f, 0.09f, Soot, Vector3.one, soft, new Vector2(-0.5f, -0.4f));
            Limit(soot, MaxSoot);
            if (Random.value < RainChance)
                StartRain(soft);

            foreach (Vector3 at in SteamAt)
                Add(at, AmbientParticles.Create(transform, "Steam", at, 5f, 2.4f, 0.9f, 0.9f, Steam, new Vector3(0.4f, 0.1f, 0.4f), soft));
            foreach (Vector3 at in SparksAt)
                Add(at, AmbientParticles.Create(transform, "Sparks", at, 7f, 0.35f, 1.6f, 0.07f, Spark, new Vector3(1.6f, 0.2f, 1.6f), soft));
            foreach (Vector3 at in EmbersAt)
                Add(at, AmbientParticles.Create(transform, "Embers", at, 12f, 2.2f, 1.6f, 0.08f, Ember, new Vector3(3f, 0.4f, 3f), soft));
            Add(FlareAt, AmbientParticles.Create(transform, "Flare", FlareAt, 26f, 0.7f, 2.6f, 0.9f, Flame, new Vector3(0.5f, 0.1f, 0.5f), soft));
        }

        void OnDestroy()
        {
            if (puddles != null)
                Destroy(puddles);
            if (wet != null)
                Destroy(wet);
        }

        void Add(Vector3 at, ParticleSystem system)
        {
            system.gameObject.SetActive(false);
            sources.Add(new Source { System = system, At = at });
        }

        static void Limit(ParticleSystem system, int max)
        {
            ParticleSystem.MainModule main = system.main;
            main.maxParticles = max;
        }

        void StartRain(Material soft)
        {
            rain = AmbientParticles.Create(transform, "Drizzle", Vector3.zero, 0f, DropLife, -13f, 0.035f, Drop, Vector3.one, soft, new Vector2(-1f, -0.6f));
            Limit(rain, MaxDrops);
            var streaks = rain.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = 0.05f;
            streaks.lengthScale = 2f;
            WetPatches(soft);
        }

        // Soft wet spots on the roads, one mesh for the whole map.
        void WetPatches(Material soft)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            IndustrialLayout.Road[] roads = IndustrialLayout.Roads;
            for (int i = 0; i < Puddles && roads.Length > 0; i++)
            {
                IndustrialLayout.Road road = roads[i % roads.Length];
                float along = Random.Range(road.From, road.To), across = road.At + Random.Range(-0.4f, 0.4f) * road.Width;
                Vector3 at = road.AlongX ? new Vector3(along, 0.05f, across) : new Vector3(across, 0.05f, along);
                Quaternion turn = Quaternion.Euler(0f, Random.value * 360f, 0f);
                Vector3 x = turn * Vector3.right * Random.Range(0.8f, 1.9f), z = turn * Vector3.forward * Random.Range(0.6f, 1.2f);
                int first = vertices.Count;
                vertices.AddRange(new[] { at - x - z, at - x + z, at + x + z, at + x - z });
                uvs.AddRange(new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
                // clockwise from above, so they face up
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                for (int k = 0; k < 4; k++)
                    colors.Add(new Color(0.24f, 0.29f, 0.34f, 0.5f));
            }

            puddles = new Mesh { name = "Wet Patches" };
            puddles.SetVertices(vertices);
            puddles.SetUVs(0, uvs);
            puddles.SetColors(colors);
            puddles.SetTriangles(triangles, 0);
            wet = new Material(soft) { name = "Wet Patches" };
            var go = new GameObject("Wet Patches");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = puddles;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = wet;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            RaidManager raid = RaidManager.Instance;
            if (raid == null || raid.Player == null)
                return;
            Vector3 focus = raid.Player.transform.position;

            Fall(soot, focus, MaxSoot / SootLife, 1f, 5f, ref sootDue);
            if (rain != null)
                Fall(rain, focus, MaxDrops / DropLife, 4f, 7f, ref rainDue);

            if (Time.time < nextCheck)
                return;
            nextCheck = Time.time + 0.4f;
            foreach (Source s in sources)
            {
                Vector3 d = s.At - focus;
                bool near = d.x * d.x + d.z * d.z < SourceRange * SourceRange;
                if (s.System.gameObject.activeSelf != near)
                    s.System.gameObject.SetActive(near);
            }
        }

        static void Fall(ParticleSystem system, Vector3 focus, float rate, float low, float high, ref float due)
        {
            due = Mathf.Min(due + rate * Time.deltaTime, 20f);
            while (due >= 1f)
            {
                due -= 1f;
                var at = new Vector3(focus.x + Random.Range(-Reach, Reach), focus.y + Random.Range(low, high), focus.z + Random.Range(-Reach, Reach));
                if (Roofed(at.x, at.z))
                    continue;
                system.Emit(new ParticleSystem.EmitParams { position = at }, 1);
            }
        }

        // inside the walls of a building, where nothing falls from the sky
        public static bool Roofed(float x, float z)
        {
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
                if (b.Footprint.Contains(new Vector2(x, z)))
                    return true;
            return false;
        }
    }
}
