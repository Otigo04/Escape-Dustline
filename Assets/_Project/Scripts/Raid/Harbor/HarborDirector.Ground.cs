using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Where something may come down on this map, by its plan alone: on open ground, never in the water, on the freighter, in
    // a house or in the grove that is kept free for the boss.
    public static class HarborGround
    {
        const float Edge = 4f;

        // room: how far away all of that has to be
        public static bool Open(float x, float z, float room = 1f)
        {
            if (Mathf.Abs(x) > HarborPlan.HalfX - Edge || Mathf.Abs(z) > HarborPlan.HalfZ - Edge)
                return false;
            if (Within(HarborPlan.Basin, x, z, room) || Within(HarborPlan.Mouth, x, z, room) || Within(HarborPlan.Lagoon, x, z, room) ||
                Within(HarborPlan.Freighter, x, z, room) || Within(HarborPlan.SteamerHull, x, z, room))
                return false;
            float bx = x - HarborPlan.BossHome.x, bz = z - HarborPlan.BossHome.z, far = HarborPlan.ArenaRadius + room;
            if (bx * bx + bz * bz < far * far)
                return false;
            var at = new Vector2(x, z);
            foreach (HarborLayout.Landmark landmark in HarborLayout.Landmarks)
                if (landmark.Holds(at, room))
                    return false;
            // nothing falls through the walks of Boxtown, nor onto its stairs
            foreach (Rect deck in HarborLayout.BoxDecks)
                if (x > deck.xMin - 7f - room && x < deck.xMax + room && z > deck.yMin - room && z < deck.yMax + room)
                    return false;
            foreach (HarborLayout.Prop way in HarborLayout.Gangways)
                if (Mathf.Abs(x - way.X) < 2f + room && Mathf.Abs(z - way.Z) < 4.5f + room)
                    return false;
            return true;
        }

        static bool Within(Rect r, float x, float z, float room) => x > r.xMin - room && x < r.xMax + room && z > r.yMin - room && z < r.yMax + room;

        // The nearest open place, in the spiral of CheckpointGround.
        public static bool Nearest(Vector3 wanted, float room, out Vector3 at)
        {
            for (int i = 0; i < CheckpointGround.SpiralPoints; i++)
            {
                at = CheckpointGround.Around(wanted, i);
                if (Open(at.x, at.z, room))
                    return true;
            }
            at = new Vector3(wanted.x, 0f, wanted.z);
            return false;
        }
    }

    // The same in the scene: a place that also can be walked to from the start of the map, so nothing worth taking lands
    // where nobody gets it.
    public sealed class HarborLanding
    {
        const int MostPaths = 8;

        readonly Vector3 home;
        readonly NavMeshPath path = new NavMeshPath();

        public HarborLanding()
        {
            // the first start lies on the walks of the stilt village, the third on land
            Vector2 start = HarborLayout.PlayerStarts[2];
            var at = new Vector3(start.x, 0f, start.y);
            home = NavMesh.SamplePosition(at, out NavMeshHit hit, 6f, NavMesh.AllAreas) ? hit.position : at;
        }

        public Vector3 Find(Vector3 wanted, float room = 1f)
        {
            int paths = 0;
            Vector3 second = default;
            bool any = false;
            for (int i = 0; i < CheckpointGround.SpiralPoints && paths < MostPaths; i++)
            {
                Vector3 at = CheckpointGround.Around(wanted, i);
                if (!HarborGround.Open(at.x, at.z, room) || !QuarryModels.Stand(at, 1f, out Vector3 ground) || ground.y > 1f || !HarborGround.Open(ground.x, ground.z, room * 0.5f))
                    continue;
                if (!any)
                {
                    any = true;
                    second = ground;
                }
                paths++;
                if (NavMesh.CalculatePath(home, ground, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    return ground;
            }
            // no way found from the start: at least a place one can stand on
            if (any)
                return second;
            HarborGround.Nearest(wanted, room, out Vector3 plain);
            return plain;
        }
    }

    // Hits in the name of an event, on one storey and never through a wall. The boss loses little, is not thrown and never
    // loses his last bit (HazardZone).
    public static class HarborHits
    {
        public const float MostForBoss = 60f;

        // inside: does it reach a body that stands here? from: where it comes from, for the walls between and the throw.
        // done: whoever was hit is entered and not hit again, null = no memory. Returns how many were hit.
        public static int Strike(HazardZone hand, float ground, System.Predicate<Vector3> inside, System.Func<Vector3, Vector3> from, float enemy, float player, float shove, float stun, HashSet<Health> done = null)
        {
            int hit = 0;
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || done != null && done.Contains(body) || !World.Storeys.Same(QuarryModels.Feet(body), ground))
                    continue;
                Vector3 at = body.transform.position;
                if (!inside(at))
                    continue;
                Vector3 source = from(at);
                source.y = ground;
                if (Blast.Shielded(source, body))
                    continue;
                bool boss = QuarryModels.IsBoss(body);
                if (!hand.Strike(body, body.Team == Team.Player ? player : boss ? Mathf.Min(enemy, MostForBoss) : enemy))
                    continue;
                hit++;
                done?.Add(body);
                if (body == null || body.IsDead)
                    continue;
                if (stun > 0f && body.Team != Team.Player && !boss)
                    Fx.KnockbackReceiver.Stun(body.gameObject, stun);
                if (shove > 0f && !boss)
                    // over the edge of the quay he falls into the water
                    HarborSplash.Shove(body, BlastMath.ThrowDirection(source, at, Vector3.back) * shove);
            }
            return hit;
        }

        public static int Circle(HazardZone hand, Vector3 at, float radius, float enemy, float player, float shove, float stun = 0f, HashSet<Health> done = null)
        {
            int hit = Strike(hand, 0f, p => (p.x - at.x) * (p.x - at.x) + (p.z - at.z) * (p.z - at.z) <= radius * radius, _ => at, enemy, player, shove, stun, done);
            Destructible.BlastAll(new Vector3(at.x, 0.2f, at.z), enemy, radius, hand.gameObject);
            return hit;
        }
    }

    // The large ships that come and go in the water. The boats go around them and are pushed aside (HarborBoats).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarborTraffic
    {
        static readonly Dictionary<string, BoatObstacle> ships = new Dictionary<string, BoatObstacle>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ships.Clear();

        public static void Clear()
        {
            foreach (BoatObstacle ship in ships.Values)
                HarborBoats.RemoveObstacle(ship);
            ships.Clear();
        }

        // way: where its length points
        public static void Set(string id, Vector3 middle, Vector3 way, float halfLength, float halfWidth)
        {
            if (!ships.TryGetValue(id, out BoatObstacle ship))
            {
                ships[id] = ship = new BoatObstacle();
                HarborBoats.AddObstacle(ship);
            }
            ship.Center = new Vector2(middle.x, middle.z);
            ship.Half = new Vector2(halfWidth, halfLength);
            ship.Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }

        public static void Remove(string id)
        {
            if (!ships.TryGetValue(id, out BoatObstacle ship))
                return;
            HarborBoats.RemoveObstacle(ship);
            ships.Remove(id);
        }

        // Is a ship here, or closer than the margin?
        public static bool Blocked(Vector3 at, float margin)
        {
            foreach (BoatObstacle ship in ships.Values)
            {
                Vector3 local = Quaternion.Euler(0f, -ship.Yaw, 0f) * new Vector3(at.x - ship.Center.x, 0f, at.z - ship.Center.y);
                if (Mathf.Abs(local.x) < ship.Half.x + margin && Mathf.Abs(local.z) < ship.Half.y + margin)
                    return true;
            }
            return false;
        }
    }

    // One system of soft puffs for all events: spray, fog, steam, embers. Only one event runs at a time, so they share it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarborSpray
    {
        // The 250 of the map: 110 for the air (HarborAmbience), 36 for the boat or the water cannon, 104 for the events, of which
        // the shared dust gets 44.
        public const int Most = 60, MostDust = 44;

        static ParticleSystem system;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => system = null;

        public static void Begin(Transform parent)
        {
            system = Enemies.AbilityFx.Puffs("Harbor Spray", parent, false, Color.white, 1f, 1f, 0f, Most);
            system.Play();
        }

        // QuarryPuffs is made for more than there is room for here. Call it right after its Begin.
        public static void Thin(Transform parent)
        {
            ParticleSystem[] dust = parent.GetComponentsInChildren<ParticleSystem>(true);
            float all = 0f;
            foreach (ParticleSystem one in dust)
                all += one.main.maxParticles;
            foreach (ParticleSystem one in dust)
            {
                ParticleSystem.MainModule main = one.main;
                main.maxParticles = Mathf.FloorToInt(main.maxParticles * Mathf.Min(1f, MostDust / all));
            }
        }

        public static int Share(int count) => Mathf.CeilToInt(count * Profile.GraphicsApplier.Knobs.ParticleDensity);

        public static void One(Vector3 at, Vector3 velocity, Color color, float size, float life)
        {
            if (system != null)
                system.Emit(new ParticleSystem.EmitParams { position = at, velocity = velocity, startColor = color, startSize = size, startLifetime = life }, 1);
        }

        // Thrown up from a circle on the water and outwards.
        public static void Ring(Vector3 at, float radius, int count, float force)
        {
            count = Share(count);
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value) / count * Mathf.PI * 2f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                One(at + way * (radius * Random.Range(0.6f, 1f)), way * (force * 0.6f) + Vector3.up * (force * Random.Range(0.6f, 1.3f)), HarborModels.Spray, Random.Range(0.9f, 1.8f), Random.Range(0.8f, 1.5f));
            }
        }

        // Steam or smoke that rises.
        public static void Rise(Vector3 at, float radius, Color color, float size, float life)
        {
            Vector2 around = Random.insideUnitCircle * radius;
            One(at + new Vector3(around.x, 0f, around.y), new Vector3(around.x * 0.2f, Random.Range(1f, 2.2f), around.y * 0.2f), color, size * Random.Range(0.7f, 1.2f), life);
        }
    }

    // Tints the light of the map for an event and gives it back slowly.
    public sealed class HarborSky
    {
        const float FadeSeconds = 4f, Every = 0.25f;

        readonly System.Func<SkyState, SkyState> mine;
        readonly Color tint;
        readonly float dim;
        System.Func<SkyState, SkyState> inner;
        float strength, shown, next;
        bool on;

        public HarborSky(Color tint, float dim)
        {
            this.tint = tint;
            this.dim = dim;
            mine = Tint;
        }

        SkyState Tint(SkyState s)
        {
            if (inner != null)
                s = inner(s);
            if (strength <= 0f)
                return s;
            SkyState other = s;
            other.SunColor = Color.Lerp(s.SunColor, tint, 0.7f);
            other.SunIntensity = s.SunIntensity * (1f - dim);
            other.ShadowStrength = s.ShadowStrength * 0.4f;
            other.AmbientSky = s.AmbientSky * tint;
            other.AmbientEquator = s.AmbientEquator * tint;
            return SkyState.Lerp(s, other, strength);
        }

        public void Tick(float dt, bool wanted)
        {
            if (!on)
            {
                if (!wanted)
                    return;
                on = true;
                inner = World.MapSky.Modifier;
                World.MapSky.Modifier = mine;
            }
            strength = Mathf.MoveTowards(strength, wanted ? 1f : 0f, dt / FadeSeconds);
            if (Time.time >= next && strength != shown)
            {
                next = Time.time + Every;
                shown = strength;
                if (DayNightCycle.Instance != null)
                    DayNightCycle.Instance.Refresh();
            }
            if (wanted || strength > 0f || shown > 0f)
                return;
            // Somebody may have put a new one over it, then ours only passes the light on.
            on = false;
            if (World.MapSky.Modifier == mine)
                World.MapSky.Modifier = inner;
        }

        // the map may have taken its own sky away already, so it is not put back
        public void Destroy()
        {
            if (on && World.MapSky.Modifier == mine)
                World.MapSky.Modifier = null;
        }
    }

    // The shapes no model exists for: the crest of a wave and the funnel of the waterspout. Seen from both sides.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarborMeshes
    {
        const int Steps = 16, Around = 12, Rings = 9;

        static Mesh crest, funnel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => crest = funnel = null;

        // One meter long (x), high and deep, thin at both ends, its steep front to +z.
        public static Mesh Crest => crest != null ? crest : crest = MakeCrest();

        // One meter high, one meter wide at the top, a third of it at the foot.
        public static Mesh Funnel => funnel != null ? funnel : funnel = MakeFunnel();

        static Mesh MakeCrest()
        {
            Vector2[] side = { new Vector2(-0.7f, 0f), new Vector2(-0.2f, 0.55f), new Vector2(0.12f, 1f), new Vector2(0.3f, 0.75f), new Vector2(0.18f, 0f) };
            var points = new List<Vector3>();
            for (int i = 0; i <= Steps; i++)
            {
                float x = i / (float)Steps - 0.5f, thick = Mathf.Sqrt(Mathf.Max(0.02f, 1f - 4f * x * x)) * (0.86f + 0.14f * Mathf.Sin(i * 2.3f));
                foreach (Vector2 p in side)
                    points.Add(new Vector3(x, p.y * thick, p.x * thick));
            }
            return Skin("HarborCrest", points, side.Length, false);
        }

        static Mesh MakeFunnel()
        {
            var points = new List<Vector3>();
            for (int i = 0; i < Rings; i++)
            {
                float h = i / (float)(Rings - 1), wide = 0.5f * Mathf.Lerp(0.3f, 1f, h * h) * (1f + 0.12f * Mathf.Sin(i * 1.9f));
                for (int k = 0; k < Around; k++)
                {
                    // a five sided edge that winds up, so one sees it turn
                    float a = k * Mathf.PI * 2f / Around + h * 2.4f, r = wide * (k % 3 == 0 ? 1.18f : 0.94f);
                    points.Add(new Vector3(Mathf.Cos(a) * r + Mathf.Sin(h * 5f) * 0.09f, h, Mathf.Sin(a) * r + Mathf.Cos(h * 4f) * 0.07f));
                }
            }
            return Skin("HarborFunnel", points, Around, true);
        }

        // Rows of points, one next to the other, as one skin.
        static Mesh Skin(string name, List<Vector3> points, int row, bool closed)
        {
            var triangles = new List<int>();
            for (int i = 0; i + row < points.Count; i += row)
                for (int k = 0; k < (closed ? row : row - 1); k++)
                {
                    int a = i + k, b = i + (k + 1) % row, c = a + row, d = b + row;
                    triangles.AddRange(new[] { a, b, c, b, d, c, a, c, b, b, c, d });
                }
            var uv = new Vector2[points.Count];
            var colors = new Color[points.Count];
            var normals = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                uv[i] = new Vector2(0.5f, 0.5f);
                colors[i] = Color.white;
                normals[i] = Vector3.up;
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.normals = normals;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Transform Show(string name, Transform parent, Mesh mesh, Color color)
        {
            Transform made = QuarryModels.Empty(name, parent, Vector3.zero);
            made.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = made.gameObject.AddComponent<MeshRenderer>();
            look.sharedMaterial = Enemies.AbilityFx.Clear(color);
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            return made;
        }
    }
}
