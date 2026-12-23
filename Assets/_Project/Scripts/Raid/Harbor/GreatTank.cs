using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // The rules of the great tank without a scene: how many hits its glass takes, how its water runs, how it cracks.
    public static class TankRules
    {
        public const int Hits = 3;
        // the pellets of one shot are one hit
        public const float HitGap = 0.15f;
        public const float FloodSeconds = 2.5f;
        // the doors of the hall, south and west
        static readonly Vector2 South = new Vector2(65f, 51f), West = new Vector2(47f, 67f);

        // How far south the water has come.
        public static float Front(float t)
        {
            float u = Mathf.Clamp01(t / FloodSeconds);
            return Mathf.Lerp(HarborPlan.TankFlood.yMax, HarborPlan.TankFlood.yMin, 1f - (1f - u) * (1f - u));
        }

        public static bool Reaches(Vector3 body, float t) =>
            t < FloodSeconds && HarborPlan.TankFlood.Contains(new Vector2(body.x, body.z)) && body.z >= Front(t);

        // Where it carries somebody: to the nearer door.
        public static Vector3 Flow(Vector3 at)
        {
            var p = new Vector2(at.x, at.z);
            Vector2 way = ((South - p).sqrMagnitude <= (West - p).sqrMagnitude ? South : West) - p;
            way = way.sqrMagnitude < 0.01f ? Vector2.down : way.normalized;
            return new Vector3(way.x, 0f, way.y);
        }

        // One star of cracks: pairs of points, x along the glass, y up.
        public static List<Vector2> Crack(Vector2 at, float size, int rays, System.Random random)
        {
            var lines = new List<Vector2>();
            for (int i = 0; i < rays; i++)
            {
                float angle = (i + (float)random.NextDouble() * 0.6f) * Mathf.PI * 2f / rays;
                Vector2 from = at;
                const int Parts = 4;
                for (int k = 0; k < Parts; k++)
                {
                    angle += ((float)random.NextDouble() - 0.5f) * 0.7f;
                    Vector2 to = from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (size / Parts * (0.7f + 0.6f * (float)random.NextDouble()));
                    lines.Add(from);
                    lines.Add(to);
                    from = to;
                }
            }
            return lines;
        }
    }

    // The great tank of the aquarium. Three hits of the player: the cracks grow, then the glass breaks and its water sweeps
    // the hall towards the doors. Enemies are swept off their feet, the player is only pushed. What lay on its ground can
    // be taken then.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GreatTank : MonoBehaviour
    {
        const float GlassHeight = 4f, GlassThick = 0.3f, Damage = 45f, PlayerDamage = 6f, Throw = 11f, StunSeconds = 1.2f;
        const float PushEvery = 0.15f, EnemyPush = 3.4f, PlayerPush = 3.2f, DrySeconds = 2f, NoiseRadius = 34f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Water = new Color(0.25f, 0.72f, 0.78f, 0.5f), Line = new Color(0.93f, 1f, 1f, 0.9f);

        static GreatTank current;
        public static GreatTank Current => current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        readonly List<Mesh> made = new List<Mesh>();
        readonly HashSet<Health> swept = new HashSet<Health>();
        readonly List<GameObject> cracks = new List<GameObject>();
        System.Random random;
        EventLoot loot;
        BoxCollider glass;
        Destructible pane;
        MeshRenderer sheet, crest;
        MaterialPropertyBlock block;
        int hits;
        float lastHit = -1f, flood = -1f, nextPush, nextFoam;
        bool byPlayer;

        public bool Broken { get; private set; }

        internal static GreatTank Create(Transform parent, EventLoot loot)
        {
            Rect area = HarborPlan.GreatTank;
            var made = QuarryModels.Empty("Great Tank", parent, new Vector3(area.center.x, 0f, area.yMin - GlassThick * 0.5f)).gameObject.AddComponent<GreatTank>();
            current = made;
            made.loot = loot;
            made.random = new System.Random(7);
            made.block = new MaterialPropertyBlock();
            made.glass = made.gameObject.AddComponent<BoxCollider>();
            made.glass.center = Vector3.up * (GlassHeight * 0.5f);
            made.glass.size = new Vector3(area.width, GlassHeight, GlassThick);
            Transform nothing = QuarryModels.Empty("Nothing", made.transform, made.transform.position);
            made.pane = made.gameObject.AddComponent<Destructible>();
            // counts the hits itself, never breaks as a prop
            made.pane.Configure(DestructibleKind.Sandbag, 1000000f, nothing, HarborModels.Spray, 0f);
            made.pane.Damaged += made.OnHit;
            return made;
        }

        void OnHit(Destructible prop, DamageInfo info)
        {
            bool blast = info.Has(DamageFlags.Explosive), his = KillCredit.IsPlayerKill(info);
            if (Broken || !his && !blast || Time.time - lastHit < TankRules.HitGap)
                return;
            lastHit = Time.time;
            byPlayer |= his;
            hits += blast ? 2 : 1;
            Vector3 at = info.HitPoint;
            Rect area = HarborPlan.GreatTank;
            at.x = Mathf.Clamp(at.x, area.xMin + 1f, area.xMax - 1f);
            at.y = Mathf.Clamp(at.y, 0.8f, GlassHeight - 0.6f);
            if (hits >= TankRules.Hits)
            {
                Burst(byPlayer);
                return;
            }
            Crack(at, hits == 1 ? 1.1f : 2.6f, hits == 1 ? 6 : 10);
            HarborPathSounds.Play(HarborPathSounds.GlassCrack, at, 0.8f + 0.2f * hits, 1.1f - 0.1f * hits);
            CombatFx.Shake(0.1f * hits);
        }

        void Crack(Vector3 at, float size, int rays)
        {
            List<Vector2> lines = TankRules.Crack(new Vector2(at.x, at.y), size, rays, random);
            float z = HarborPlan.GreatTank.yMin - GlassThick - 0.02f - cracks.Count * 0.005f;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i + 1 < lines.Count; i += 2)
            {
                Vector2 way = lines[i + 1] - lines[i], side = new Vector2(way.y, -way.x).normalized * Mathf.Lerp(0.035f, 0.012f, i / 2 % 4 / 3f);
                int v = vertices.Count;
                foreach (Vector2 p in new[] { lines[i] - side, lines[i] + side, lines[i + 1] - side, lines[i + 1] + side })
                    vertices.Add(new Vector3(p.x, Mathf.Clamp(p.y, 0.05f, GlassHeight), z));
                // seen from both sides
                triangles.AddRange(new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3, v, v + 1, v + 2, v + 1, v + 3, v + 2 });
            }
            var mesh = new Mesh { name = "Tank Crack" };
            var uv = new Vector2[vertices.Count];
            var colors = new Color[vertices.Count];
            for (int i = 0; i < uv.Length; i++)
            {
                uv[i] = new Vector2(0.5f, 0.5f);
                colors[i] = Color.white;
            }
            mesh.SetVertices(vertices);
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            made.Add(mesh);
            MeshRenderer shown = BorderLight.Shape("Crack", transform, mesh, AbilityFx.Clear(Line));
            shown.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            cracks.Add(shown.gameObject);
        }

        // The glass breaks now. byPlayer: what the water kills is his.
        public void Burst(bool byPlayer = false)
        {
            if (Broken)
                return;
            Broken = true;
            this.byPlayer |= byPlayer;
            glass.enabled = false;
            foreach (GameObject crack in cracks)
                crack.SetActive(false);
            Open();
            flood = 0f;
            Rect area = HarborPlan.GreatTank, hall = HarborPlan.TankFlood;
            var middle = new Vector3(area.center.x, 1.5f, area.yMin);
            for (int i = 0; i < 4; i++)
                CombatFx.Shatter(new Vector3(Mathf.Lerp(area.xMin + 1.5f, area.xMax - 1.5f, i / 3f), 1.6f, area.yMin - 0.4f), DestructibleKind.Wood, HarborModels.Spray, 1.4f);
            HarborPathSounds.Play(HarborPathSounds.GlassBurst, middle);
            HarborPathSounds.Play(HarborPathSounds.Flood, middle);
            CombatFx.Shake(0.7f * QuarryModels.Near(middle, 45f));
            NoiseBus.Emit(middle, NoiseRadius);
            sheet = BorderLight.Shape("Flood", transform, AbilityFx.Lane, AbilityFx.Clear(Water));
            crest = BorderLight.Shape("Flood Crest", transform, AbilityFx.Lane, AbilityFx.Clear(HarborModels.Spray));
            foreach (MeshRenderer flat in new[] { sheet, crest })
                flat.transform.SetPositionAndRotation(new Vector3(hall.center.x, flat == sheet ? 0.14f : 0.17f, hall.yMax), Quaternion.identity);
            Lay(hall.yMax - 0.1f);
        }

        // What the scene has of it: broken state, no glass to bump into.
        void Open()
        {
            Rect area = HarborPlan.GreatTank;
            var found = new List<Transform>();
            ForestModels.InScene("Town_Aquarium", new Vector3(area.center.x, 0f, area.center.y), 20f, found);
            foreach (Transform hall in found)
            {
                bool states = CheckpointModels.SetState(hall, 1);
                foreach (Transform part in hall.GetComponentsInChildren<Transform>(true))
                {
                    if (part.name.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    // the glass of the tunnel and of the small tanks stays
                    bool front = part.name.StartsWith("Anim_Glass", System.StringComparison.Ordinal);
                    foreach (Collider c in part.GetComponentsInChildren<Collider>(true))
                        if (front || HarborLayout.Grown(area, 0.6f).Contains(new Vector2(c.bounds.center.x, c.bounds.center.z)))
                            c.enabled = false;
                    if (front)
                        foreach (Renderer r in part.GetComponentsInChildren<Renderer>(true))
                            r.enabled = false;
                }
                if (states)
                    return;
            }
        }

        void Lay(float front)
        {
            Rect hall = HarborPlan.TankFlood;
            Transform t = sheet.transform;
            t.position = new Vector3(t.position.x, t.position.y, front);
            t.localScale = new Vector3(hall.width, 1f, hall.yMax - front);
            t = crest.transform;
            t.position = new Vector3(t.position.x, t.position.y, front);
            t.localScale = new Vector3(hall.width, 1f, 0.7f);
        }

        internal void Tick(float dt)
        {
            if (flood < 0f)
                return;
            flood += dt;
            if (flood < TankRules.FloodSeconds)
            {
                float front = TankRules.Front(flood);
                Lay(front);
                if (Time.time >= nextFoam)
                {
                    nextFoam = Time.time + 0.09f;
                    Rect hall = HarborPlan.TankFlood;
                    QuarryPuffs.Burst(new Vector3(Random.Range(hall.xMin + 1f, hall.xMax - 1f), 0.2f, front), 1.2f, HarborModels.Spray, 4, 1.5f);
                }
                Sweep(Time.time >= nextPush);
                return;
            }
            // runs off
            float left = 1f - Mathf.Clamp01((flood - TankRules.FloodSeconds) / DrySeconds);
            crest.enabled = false;
            Color pale = Water;
            pale.a *= left;
            block.SetColor(BaseColor, pale);
            sheet.SetPropertyBlock(block);
            if (left > 0f)
                return;
            flood = -1f;
            sheet.enabled = false;
            Leave();
        }

        void Sweep(bool pushes)
        {
            if (pushes)
                nextPush = Time.time + PushEvery;
            Rect tank = HarborPlan.GreatTank;
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 at = body.transform.position;
                bool first = !swept.Contains(body);
                if (!first && !pushes || !TankRules.Reaches(at, flood) || !World.Storeys.Same(QuarryModels.Feet(body), 0f))
                    continue;
                // whoever stands behind a wall stays dry
                if (Blast.Shielded(new Vector3(Mathf.Clamp(at.x, tank.xMin + 1f, tank.xMax - 1f), 0.3f, tank.yMin - 0.8f), body))
                    continue;
                bool enemy = body.Team == Team.Enemy, boss = QuarryModels.IsBoss(body);
                Vector3 flow = TankRules.Flow(at);
                if (first)
                {
                    swept.Add(body);
                    HarborPaths.Cause = HarborCause.Flood;
                    body.TakeDamage(new DamageInfo(enemy ? Damage : PlayerDamage, enemy ? Team.Player : Team.Enemy, at, enemy && byPlayer ? null : gameObject));
                    HarborPaths.Cause = HarborCause.None;
                    if (body.IsDead || boss)
                        continue;
                    KnockbackReceiver.Throw(body.gameObject, flow * (enemy ? Throw : PlayerPush));
                    if (enemy)
                        KnockbackReceiver.Stun(body.gameObject, StunSeconds);
                }
                else if (!boss)
                    KnockbackReceiver.Throw(body.gameObject, flow * (enemy ? EnemyPush : PlayerPush));
            }
        }

        // Puddles, and what lay on the ground of the tank.
        void Leave()
        {
            Rect hall = HarborPlan.TankFlood, tank = HarborPlan.GreatTank;
            for (int i = 0; i < 8; i++)
            {
                MeshRenderer puddle = BorderLight.Shape("Puddle", transform, AbilityFx.Disc, AbilityFx.Clear(new Color(0.3f, 0.62f, 0.68f, 0.35f)));
                float size = Random.Range(1.2f, 2.6f);
                puddle.transform.SetPositionAndRotation(new Vector3(Random.Range(hall.xMin + 3f, hall.xMax - 3f), 0.03f + i * 0.004f, Random.Range(hall.yMin + 2f, hall.yMax - 1.5f)), Quaternion.Euler(0f, i * 47f, 0f));
                puddle.transform.localScale = new Vector3(size, 1f, size * 0.7f);
            }
            if (loot == null)
                return;
            foreach ((string id, float x) in new[] { (EventLoot.Weapons, tank.center.x - 3f), (EventLoot.Crate, tank.center.x + 3f) })
            {
                var at = new Vector3(x, 0f, tank.yMin + 0.9f);
                if (!OldTownPathParts.Floor(at, out Vector3 ground))
                    ground = new Vector3(x, 0f, tank.yMin - 0.9f);
                loot.Make(id, ground, Quaternion.identity, transform);
            }
        }

        void OnDestroy()
        {
            foreach (Mesh mesh in made)
                Destroy(mesh);
            if (current == this)
                current = null;
        }
    }
}
