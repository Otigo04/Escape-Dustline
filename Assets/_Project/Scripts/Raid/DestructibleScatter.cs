using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Puts explosive barrels, gas canisters, crates, plank fences and sandbags on a raid map when the raid starts, so every
    // fight has something to blow up or shoot to pieces. Seeded (a new seed each raid, logged), data driven
    // (DestructibleContent: pieces and counts per map), never at the start, an exit, loot, an enemy or in a narrow way
    // (ScatterRules), and only on the NavMesh; the pieces carve the NavMesh, so enemies walk around them.
    // Pieces placed by hand in a scene count against the map's numbers. Not in the tutorial or the cheat arena.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DestructibleScatter : MonoBehaviour
    {
        const int Candidates = 700;
        const float CoverProbe = 4f;
        const float GroundFloorTop = 1f;

        static readonly Collider[] probe = new Collider[24];

        public static int LastSeed { get; private set; }
        public static int LastPlaced { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Create(SceneManager.GetActiveScene());
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            LastSeed = 0;
            LastPlaced = 0;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Create(scene);

        static void Create(Scene scene)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || Cheats.ArenaSession.Active)
                return;
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<DestructibleScatter>() != null)
                return;
            var go = new GameObject("Destructible Scatter");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<DestructibleScatter>().mapId = map.Id;
        }

        string mapId;

        // after every Awake/OnEnable of the scene (squads registered, player placed), before the first frame of play
        void Start()
        {
            // The NavMesh does not hand out its triangles in the same order everywhere: in co-op only the host scatters.
            if (Coop.CoopSession.InRaid && !Coop.CoopSession.IsHost)
                return;
            DestructibleContent content = DestructibleContent.Load();
            DestructibleContent.MapScatter plan = content != null ? content.For(mapId) : null;
            if (plan == null)
                return;

            int seed = RaidDice.Of(gameObject.scene, "scatter").Next();
            float started = Time.realtimeSinceStartup;
            int placed = Scatter(content, plan, seed, transform);
            LastSeed = seed;
            LastPlaced = placed;
            Debug.Log($"[Scatter] {mapId}: {placed} destructibles, seed {seed}, {(Time.realtimeSinceStartup - started) * 1000f:0} ms");
        }

        // Co-op: a piece where the host has put it.
        public Destructible PlaceAsTold(string prefab, Vector3 at, float yaw)
        {
            foreach (DestructibleContent.Piece piece in DestructibleContent.Load().pieces)
                if (piece.prefab != null && piece.prefab.name == prefab)
                    return Place(piece, at, yaw, transform).GetComponentInChildren<Destructible>();
            return null;
        }

        // Places the plan's pieces. Returns how many. Public for the editor and tests in a scene with a NavMesh.
        public static int Scatter(DestructibleContent content, DestructibleContent.MapScatter plan, int seed, Transform parent)
        {
            var random = new System.Random(seed);
            NavMeshTriangulation mesh = NavMesh.CalculateTriangulation();
            if (mesh.indices == null || mesh.indices.Length < 3)
                return 0;

            // area-weighted triangles, so the spots are spread evenly over the walkable ground
            int triangles = mesh.indices.Length / 3;
            var cumulative = new float[triangles];
            float total = 0f;
            for (int t = 0; t < triangles; t++)
            {
                Vector3 a = mesh.vertices[mesh.indices[t * 3]], b = mesh.vertices[mesh.indices[t * 3 + 1]], c = mesh.vertices[mesh.indices[t * 3 + 2]];
                // with storeys only the ground floor: nothing in the middle of a stair or a gallery
                if (!Storeys.Active || Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < GroundFloorTop)
                    total += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                cumulative[t] = total;
            }

            ScatterRules.Keepout keep = Keepout(out List<Vector3> placed);
            var spots = new List<ScatterRules.Spot>(Candidates);
            for (int i = 0; i < Candidates; i++)
            {
                int t = System.Array.BinarySearch(cumulative, (float)(random.NextDouble() * total));
                if (t < 0)
                    t = ~t;
                t = Mathf.Clamp(t, 0, triangles - 1);
                Vector3 p = ScatterRules.PointOnTriangle(mesh.vertices[mesh.indices[t * 3]], mesh.vertices[mesh.indices[t * 3 + 1]],
                    mesh.vertices[mesh.indices[t * 3 + 2]], random.NextDouble(), random.NextDouble());
                spots.Add(Measure(p, keep));
            }

            // the counts of the plan minus the pieces already standing in the scene (placed by hand)
            var standing = new Dictionary<DestructibleKind, int>();
            foreach (Destructible d in Destructible.Active)
                if (d != null && !d.IsBroken)
                    standing[d.Kind] = standing.TryGetValue(d.Kind, out int n) ? n + 1 : 1;

            int count = 0;
            var weights = new List<float>(Candidates);
            foreach (DestructibleContent.Count entry in plan.counts)
            {
                DestructibleContent.Piece piece = content.Find(entry.piece);
                if (piece == null || piece.prefab == null)
                    continue;
                int want = entry.count;
                if (standing.TryGetValue(piece.kind, out int already))
                {
                    int used = Mathf.Min(already, want);
                    want -= used;
                    standing[piece.kind] = already - used;
                }

                for (int k = 0; k < want; k++)
                {
                    weights.Clear();
                    for (int i = 0; i < spots.Count; i++)
                    {
                        ScatterRules.Spot s = spots[i];
                        weights.Add(ScatterRules.Allowed(s, keep, placed) && Free(s.Position, piece.footprint) ? ScatterRules.Score(piece.spot, s) : 0f);
                    }

                    int pick = ScatterRules.PickWeighted(weights, random);
                    if (pick < 0)
                        break;
                    Vector3 at = spots[pick].Position;
                    Place(piece, at, (float)(random.NextDouble() * 360.0), parent);
                    placed.Add(at);
                    count++;

                    // explosives like company: one or two more right next to it (counted against the plan)
                    if (piece.clusters && k + 1 < want && random.NextDouble() < 0.6)
                    {
                        int extra = random.NextDouble() < 0.4 ? 2 : 1;
                        for (int e = 0; e < extra && k + 1 < want; e++)
                        {
                            float angle = (float)(random.NextDouble() * Mathf.PI * 2f);
                            Vector3 near = at + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (ScatterRules.ClusterSpacing + 0.2f * e);
                            if (!NavMesh.SamplePosition(near, out NavMeshHit hit, 0.4f, NavMesh.AllAreas) || !Free(hit.position, piece.footprint))
                                continue;
                            ScatterRules.Spot s = Measure(hit.position, keep);
                            if (!ScatterRules.Allowed(s, keep, placed, ScatterRules.ClusterSpacing * 0.9f))
                                continue;
                            Place(piece, hit.position, (float)(random.NextDouble() * 360.0), parent);
                            placed.Add(hit.position);
                            count++;
                            k++;
                        }
                    }
                }
            }

            return count;
        }

        // Start, exits, loot, enemies and blocked spots of the scene; placed gets the pieces already standing.
        static ScatterRules.Keepout Keepout(out List<Vector3> placed)
        {
            var exits = new List<Vector3>();
            foreach (ExtractionZone zone in FindObjectsByType<ExtractionZone>())
                exits.Add(zone.transform.position);
            var containers = new List<Vector3>();
            foreach (LootContainer container in FindObjectsByType<LootContainer>())
                containers.Add(container.transform.position);
            var enemies = new List<Vector3>();
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                enemies.Add(enemy.transform.position);
            var blocked = new List<Vector4>();
            foreach (ScatterBlocker b in FindObjectsByType<ScatterBlocker>())
                blocked.Add(new Vector4(b.transform.position.x, 0f, b.transform.position.z, b.Radius));
            placed = new List<Vector3>();
            foreach (Destructible d in Destructible.Active)
                if (d != null)
                    placed.Add(d.transform.position);

            RaidManager manager = RaidManager.Instance != null ? RaidManager.Instance : FindAnyObjectByType<RaidManager>();
            Vector3 start = manager != null && manager.Player != null ? manager.Player.transform.position : new Vector3(1e6f, 0f, 1e6f);
            return new ScatterRules.Keepout { Start = start, Exits = exits, Containers = containers, Enemies = enemies, Blocked = blocked };
        }

        // What is around a spot: cover, camps, buildings, and how wide the way through it is.
        static ScatterRules.Spot Measure(Vector3 p, in ScatterRules.Keepout keep)
        {
            var s = new ScatterRules.Spot { Position = p, ToCover = 99f, ToCamp = 99f, ToBuilding = 99f };

            int n = Physics.OverlapSphereNonAlloc(p + Vector3.up * 0.8f, CoverProbe, probe, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = probe[i];
                Bounds b = c.bounds;
                // body height, not the ground, not people, not the map's huge colliders
                if (b.max.y < p.y + 0.6f || b.min.y > p.y + 1.5f || b.size.x > 40f || b.size.z > 40f || c.GetComponentInParent<Health>() != null)
                    continue;
                float d = ScatterRules.FlatDistance(c.ClosestPointOnBounds(p + Vector3.up * 0.8f), p);
                if (d < s.ToCover)
                    s.ToCover = d;
            }

            foreach (SquadBrain squad in SquadBrain.All)
                if (squad != null)
                    s.ToCamp = Mathf.Min(s.ToCamp, ScatterRules.FlatDistance(SquadHome(squad), p));
            if (keep.Containers != null)
                for (int i = 0; i < keep.Containers.Count; i++)
                    s.ToBuilding = Mathf.Min(s.ToBuilding, ScatterRules.FlatDistance(keep.Containers[i], p));

            s.OpenWidth = OpenWidth(p);
            return s;
        }

        // At scene start the squads have not run Start yet: their first member stands at their post.
        static Vector3 SquadHome(SquadBrain squad)
        {
            foreach (RangedEnemy member in squad.Members)
                if (member != null)
                    return member.transform.position;
            return squad.transform.position;
        }

        // The narrowest walkable width through the spot, over four axes (NavMesh edges and carved obstacles).
        static float OpenWidth(Vector3 p)
        {
            const float Reach = 6f;
            float narrowest = float.MaxValue;
            for (int axis = 0; axis < 4; axis++)
            {
                float angle = axis * Mathf.PI * 0.25f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float width = Ray(p, dir, Reach) + Ray(p, -dir, Reach);
                narrowest = Mathf.Min(narrowest, width);
            }
            return narrowest;
        }

        static float Ray(Vector3 p, Vector3 dir, float reach) =>
            NavMesh.Raycast(p, p + dir * reach, out NavMeshHit hit, NavMesh.AllAreas) ? hit.distance : reach;

        // Nothing solid where the piece would stand.
        static bool Free(Vector3 p, float footprint) =>
            !Physics.CheckCapsule(p + Vector3.up * (footprint + 0.15f), p + Vector3.up * 1.2f, footprint, ~0, QueryTriggerInteraction.Ignore);

        static GameObject Place(DestructibleContent.Piece piece, Vector3 at, float yaw, Transform parent)
        {
            GameObject instance = Instantiate(piece.prefab, at, Quaternion.Euler(0f, yaw, 0f), parent);
            instance.name = piece.prefab.name;
            return instance;
        }
    }
}
