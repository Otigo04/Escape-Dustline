using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // What stands round the clearing: the trees with the lianas, and the big blossoms that open when it is over. Also the
    // liana he swings on, drawn from the leaves over the clearing down to his hands. It glows, and can be shot.
    public sealed class MungelGrove
    {
        const int Points = 14, Blossoms = 10;
        const float Closed = 0.42f, Open = 1.15f, OpensIn = 2.2f;

        readonly List<Transform> blossoms = new List<Transform>();
        readonly LineRenderer liana, shine;
        Vector3 anchor;
        float openAt = float.PositiveInfinity;
        bool falls;
        float fallAt;
        Vector3 end;

        public MungelGrove(MungelThings things, MungelArena arena, GameObject post, GameObject blossomA, GameObject blossomB)
        {
            liana = AbilityFx.Line("Liana", things.Root, new Color(0.45f, 0.62f, 0.22f), 0.16f, Points);
            shine = AbilityFx.Line("Liana Glow", things.Root, Color.white, 0.42f, Points);
            shine.sharedMaterial = AbilityFx.Clear(new Color(0.78f, 1f, 0.42f, 0.4f));
            if (!arena.IsGrove)
                return;
            if (post != null)
                foreach (Vector3 at in HarborPlan.LianaPosts)
                {
                    Vector3 way = arena.Centre - at;
                    way.y = 0f;
                    Transform tree = things.Make(post, "Liana Tree");
                    tree.SetPositionAndRotation(new Vector3(at.x, arena.Centre.y, at.z), Quaternion.LookRotation(way));
                    var trunk = tree.gameObject.AddComponent<CapsuleCollider>();
                    trunk.center = Vector3.up * 2f;
                    trunk.height = 4f;
                    trunk.radius = 0.5f;
                }
            for (int i = 0; i < Blossoms; i++)
            {
                GameObject model = i % 2 == 0 ? blossomA : blossomB;
                Vector3 at = arena.Centre + PowdermanMath.Turned(Vector3.forward, 18f + 360f / Blossoms * i) * (arena.Radius + 0.3f);
                if (model == null || !arena.ClearOfGertrude(at, 1f))
                    continue;
                Transform flower = things.Make(model, "Blossom");
                flower.SetPositionAndRotation(at, Quaternion.Euler(0f, i * 73f, 0f));
                flower.localScale = Vector3.one * Closed;
                blossoms.Add(flower);
            }
        }

        // ----- the liana -----

        public Vector3 Anchor => anchor;

        public void Hang(Vector3 from)
        {
            anchor = from;
            falls = false;
        }

        public void Draw(Vector3 hands, bool glows)
        {
            end = hands;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                Vector3 p = Vector3.Lerp(anchor, hands, t) + Vector3.down * (0.5f * 4f * t * (1f - t) * Mathf.Clamp01(1f - (anchor - hands).magnitude / 22f));
                liana.SetPosition(i, p);
                shine.SetPosition(i, p);
            }
            liana.enabled = true;
            shine.enabled = glows;
            shine.widthMultiplier = 0.42f + 0.12f * Mathf.Sin(Time.time * 12f);
        }

        // Does this shot mean the liana? It hangs over the ground: seen from above, any place of it counts. toBody: angle
        // between the aim and the man on it.
        public Vector3? Shot(Vector3 muzzle, Vector3 aim, float range, float toBody)
        {
            for (int i = 1; i < 10; i++)
            {
                Vector3 at = Vector3.Lerp(anchor, end, i / 10f), to = at - muzzle;
                to.y = 0f;
                if (to.magnitude > 0.5f && to.magnitude <= range && PaulingoMath.MeansBottle(Vector3.Angle(aim, to), toBody))
                    return at;
            }
            return null;
        }

        public void Cut()
        {
            falls = true;
            fallAt = Time.time;
            shine.enabled = false;
            CombatFx.Rustle(end);
        }

        // He is off it, or it is cut and still falling.
        public void LetGo()
        {
            if (!falls)
                HideLiana();
        }

        public void HideLiana()
        {
            falls = false;
            liana.enabled = shine.enabled = false;
        }

        // ----- blossoms -----

        public void OpenAll() => openAt = Time.time;

        public void Tick()
        {
            float now = Time.time;
            if (falls)
            {
                float t = now - fallAt;
                for (int i = 0; i < Points; i++)
                {
                    Vector3 p = liana.GetPosition(i);
                    p.y = Mathf.Max(0.06f + anchor.y - MungelMath.LianaHigh, p.y - 14f * t * Time.deltaTime);
                    liana.SetPosition(i, p);
                }
                if (t > 1.4f)
                    HideLiana();
            }
            for (int i = 0; i < blossoms.Count; i++)
            {
                if (blossoms[i] == null)
                    continue;
                float t = Mathf.Clamp01((now - openAt - 0.15f * i) / OpensIn), k = 1f - Mathf.Pow(1f - t, 3f);
                float size = Mathf.Lerp(Closed, Open, float.IsNaN(k) ? 0f : k) * (1f + 0.02f * Mathf.Sin(now * 1.4f + i));
                blossoms[i].localScale = new Vector3(size * Mathf.Lerp(0.7f, 1f, k), size, size * Mathf.Lerp(0.7f, 1f, k));
            }
        }
    }

    // Four bushes round the player with eyes in them. Three pairs blink.
    public sealed class MungelBushes
    {
        sealed class Bush
        {
            public Transform Leaves, Eyes;
            public Vector3 At;
            public bool Stands;
        }

        readonly Bush[] bushes = new Bush[MungelMath.Bushes];
        float grown, gone = float.PositiveInfinity;
        bool on;

        public int His { get; private set; }

        public MungelBushes(MungelThings things, GameObject model)
        {
            for (int i = 0; i < bushes.Length; i++)
            {
                Transform leaves = things.Make(model, "Bush", null, "-Anim_Eyes");
                bushes[i] = new Bush { Leaves = leaves, Eyes = things.Make(model, "Eyes", leaves, "Anim_Eyes") };
                leaves.gameObject.SetActive(false);
            }
        }

        public Vector3 At(int i) => bushes[i].At;

        public void Grow(Vector3 player, float turn, in MungelArena arena, int his)
        {
            His = his;
            grown = Time.time;
            gone = float.PositiveInfinity;
            on = true;
            for (int i = 0; i < bushes.Length; i++)
            {
                Bush b = bushes[i];
                b.At = MungelMath.BushSpot(i, player, turn, arena);
                b.Stands = true;
                Vector3 look = player - b.At;
                look.y = 0f;
                b.Leaves.SetPositionAndRotation(b.At, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity);
                b.Leaves.gameObject.SetActive(true);
                CombatFx.Rustle(b.At + Vector3.up);
            }
        }

        public void Tick(Vector3 player)
        {
            if (!on)
                return;
            float now = Time.time, up = Mathf.Clamp01((now - grown) / MungelMath.BushGrows), down = Mathf.Clamp01(1f - (now - gone) / 0.35f);
            if (down <= 0f)
            {
                Clear();
                return;
            }
            for (int i = 0; i < bushes.Length; i++)
            {
                Bush b = bushes[i];
                float size = b.Stands ? up * down : Mathf.MoveTowards(b.Leaves.localScale.x, 0f, Time.deltaTime * 5f);
                b.Leaves.localScale = new Vector3(size, Mathf.Max(0.01f, size * (1f + 0.03f * Mathf.Sin(now * 5f + i))), size);
                if (!b.Stands && size <= 0f)
                    b.Leaves.gameObject.SetActive(false);
                Vector3 look = player - b.At;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                    b.Leaves.rotation = Quaternion.RotateTowards(b.Leaves.rotation, Quaternion.LookRotation(look), 200f * Time.deltaTime);
                b.Eyes.gameObject.SetActive(MungelMath.EyesOpen(i, His, now - grown));
            }
        }

        // The one this shot means, or -1.
        public int Shot(Vector3 muzzle, Vector3 aim, float range)
        {
            if (!on || gone < float.PositiveInfinity)
                return -1;
            int best = -1;
            float least = MungelMath.BushCone;
            for (int i = 0; i < bushes.Length; i++)
            {
                if (!bushes[i].Stands)
                    continue;
                Vector3 to = bushes[i].At - muzzle;
                to.y = 0f;
                float angle = Vector3.Angle(aim, to);
                if (to.magnitude > range || angle >= least)
                    continue;
                least = angle;
                best = i;
            }
            return best;
        }

        // Only leaves in it.
        public void Break(int i)
        {
            bushes[i].Stands = false;
            Leaves(bushes[i].At);
        }

        public static void Leaves(Vector3 at)
        {
            CombatFx.Rustle(at + Vector3.up);
            CombatFx.Shatter(at + Vector3.up * 0.8f, DestructibleKind.Sandbag, new Color(0.3f, 0.55f, 0.24f), 1.1f);
        }

        public void Wither() => gone = Mathf.Min(gone, Time.time);

        public void Clear()
        {
            on = false;
            foreach (Bush b in bushes)
            {
                b.Stands = false;
                b.Leaves.gameObject.SetActive(false);
            }
        }
    }

    // The giant vine: it breaks out of the ground under him and carries him up. Blossoms on it spit balls in five arms that
    // turn slowly, with wide lanes between them. Three bulbs at its foot feed it: shot, all of it comes down.
    public sealed class MungelThrone
    {
        const int Most = 64, PerBall = 10, Around = 4;
        static readonly Color Ball = new Color(1f, 0.56f, 0.82f, 0.95f), Core = new Color(1f, 0.92f, 0.98f, 1f), Spot = new Color(1f, 0.2f, 0.35f, 0.42f);

        readonly MungelThings things;
        readonly GameObject bulbModel;
        readonly Transform vine;
        readonly CapsuleCollider trunk;
        readonly List<Health> bulbs = new List<Health>();
        readonly LineRenderer[] lanes = new LineRenderer[MungelMath.Arms];
        readonly PaulingoFlames.Corners corners = new PaulingoFlames.Corners(Most * PerBall, Most * (Around * 6 + 6));
        readonly Mesh mesh;
        readonly GameObject balls;
        readonly HashSet<(int, int)> burst = new HashSet<(int, int)>();
        Vector3 foot;
        float turn, side;

        public MungelThrone(MungelThings things, GameObject vineModel, GameObject bulbModel)
        {
            this.things = things;
            this.bulbModel = bulbModel;
            vine = things.Make(vineModel, "Giant Vine");
            trunk = vine.gameObject.AddComponent<CapsuleCollider>();
            trunk.center = Vector3.up * 2f;
            trunk.height = 4f;
            trunk.radius = 1.05f;
            vine.gameObject.SetActive(false);
            for (int i = 0; i < Most; i++)
            {
                for (int k = 0; k < PerBall; k++)
                    corners.Add(Vector3.zero, k < 1 || k == 5 ? Core : k < 6 ? Ball : Spot);
                int a = i * PerBall;
                for (int k = 0; k < Around; k++)
                {
                    int p = a + 1 + k, q = a + 1 + (k + 1) % Around;
                    corners.Triangle(a, p, q);
                    corners.Triangle(a + 5, q, p);
                }
                corners.Triangle(a + 6, a + 7, a + 8);
                corners.Triangle(a + 6, a + 8, a + 9);
            }
            mesh = corners.Mesh("Seeds");
            balls = new GameObject("Seeds");
            balls.transform.SetParent(things.Root, false);
            PaulingoFlames.Show(balls, mesh);
            balls.SetActive(false);
            for (int i = 0; i < lanes.Length; i++)
            {
                lanes[i] = AbilityFx.Line("Seed Lane", things.Root, Color.white, 0.5f, 2);
                lanes[i].sharedMaterial = AbilityFx.Clear(new Color(1f, 0.25f, 0.4f, 0.35f));
                lanes[i].alignment = LineAlignment.TransformZ;
                lanes[i].transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        public int BulbsLeft
        {
            get
            {
                int n = 0;
                foreach (Health b in bulbs)
                    if (b != null && !b.IsDead)
                        n++;
                return n;
            }
        }

        // Out of the ground. player: nothing is aimed straight at him when it begins.
        public void Rise(Vector3 ground, Vector3 player, float random01, Collider rider)
        {
            foot = ground;
            side = random01 < 0.5f ? 1f : -1f;
            turn = PaulingoMath.Bearing(ground, player) + 180f / MungelMath.Arms;
            burst.Clear();
            vine.gameObject.SetActive(true);
            // he stands in the middle of it
            if (rider != null)
                Physics.IgnoreCollision(trunk, rider);
            Grow(0f);
            for (int i = 0; i < MungelMath.Bulbs; i++)
                bulbs.Add(Bulb(ground + PowdermanMath.Turned(Vector3.forward, turn + 36f + 120f * i) * MungelMath.BulbAt));
        }

        Health Bulb(Vector3 at)
        {
            Transform made = things.Make(bulbModel, "Vine Bulb");
            made.position = at;
            var solid = made.gameObject.AddComponent<CapsuleCollider>();
            solid.center = Vector3.up * 0.8f;
            solid.height = 1.7f;
            solid.radius = 0.55f;
            Health health = made.gameObject.AddComponent<Health>();
            health.Configure(Team.Enemy, MungelMath.BulbHealth);
            made.gameObject.AddComponent<EnemyHealthBar>();
            if (!made.TryGetComponent(out HitFlash _))
                made.gameObject.AddComponent<HitFlash>();
            health.Died += Burst;
            return health;
        }

        static void Burst(Health bulb)
        {
            Vector3 at = bulb.transform.position + Vector3.up * 0.7f;
            CombatFx.Shatter(at, DestructibleKind.Wood, new Color(1f, 0.75f, 0.2f), 1.1f);
            CombatFx.Shake(0.35f, 0.15f);
            PaulingoFire.Sound("mungel_bulb_burst", "impact_glass", at, 0.7f);
            bulb.gameObject.SetActive(false);
        }

        // 0: under the ground, 1: as high as it gets.
        public void Grow(float share)
        {
            float k = Mathf.Clamp01(share);
            vine.position = foot + Vector3.down * (0.02f + 0.3f * (1f - k));
            vine.rotation = Quaternion.Euler(0f, 200f * (1f - k), 0f);
            vine.localScale = new Vector3(MungelMath.VineScale * Mathf.Lerp(0.5f, 1f, k), Mathf.Max(0.01f, MungelMath.VineScale * k), MungelMath.VineScale * Mathf.Lerp(0.5f, 1f, k));
            foreach (Health bulb in bulbs)
                if (bulb != null && !bulb.IsDead)
                    bulb.transform.localScale = Vector3.one * Mathf.Max(0.05f, k * (1f + 0.07f * Mathf.Sin(Time.time * 7f)));
        }

        // The balls of this moment. age: since it stands.
        public void Spit(float age, float radius, GameObject owner, Faction faction, float damage)
        {
            Grow(1f);
            bool aims = age < MungelMath.SeedAim;
            for (int i = 0; i < lanes.Length; i++)
            {
                lanes[i].enabled = aims;
                if (!aims)
                    continue;
                Vector3 way = PowdermanMath.Turned(Vector3.forward, Degrees(i, MungelMath.SeedAim));
                lanes[i].SetPosition(0, foot + way * MungelMath.SeedFrom + Vector3.up * 0.07f);
                lanes[i].SetPosition(1, foot + way * Mathf.Lerp(MungelMath.SeedFrom, radius, age / MungelMath.SeedAim) + Vector3.up * 0.07f);
            }
            corners.Again();
            int shown = 0;
            for (int volley = 0; volley < MungelMath.SeedVolleys; volley++)
                for (int arm = 0; arm < MungelMath.Arms && shown < Most; arm++)
                {
                    if (burst.Contains((arm, volley)) || !Seed(arm, volley, age, radius, out Vector3 off))
                        continue;
                    Vector3 at = foot + off;
                    Write(at);
                    shown++;
                    for (int i = Health.Active.Count - 1; i >= 0; i--)
                    {
                        if (i >= Health.Active.Count)
                            continue;
                        Health who = Health.Active[i];
                        if (who.Team != Team.Player || BossMath.FlatDistance(who.transform.position, at) > MungelMath.SeedHit || Blast.Shielded(foot, who) || !AbilityFx.Hurt(who, at, damage, owner, faction, 2f))
                            continue;
                        burst.Add((arm, volley));
                        CombatFx.Splinters(at + Vector3.up, DestructibleKind.Sandbag, Ball);
                        break;
                    }
                }
            for (; shown < Most; shown++)
                for (int k = 0; k < PerBall; k++)
                    corners.Add(foot, k < 6 ? Ball : Spot);
            mesh.vertices = corners.At;
            mesh.colors = corners.Colors;
            mesh.RecalculateBounds();
            balls.SetActive(true);
        }

        float Degrees(int arm, float age) => turn + side * (MungelMath.ArmAt(arm, age, 0f));

        bool Seed(int arm, int volley, float age, float radius, out Vector3 off)
        {
            bool flies = MungelMath.Seed(arm, volley, age, 0f, radius, out off);
            // the other way round is the same mirrored
            off = PowdermanMath.Turned(new Vector3(off.x * side, 0f, off.z), turn);
            return flies;
        }

        void Write(Vector3 at)
        {
            const float R = 0.3f, Shadow = 0.42f;
            Vector3 middle = at + Vector3.up * 1.05f;
            corners.Add(middle + Vector3.up * R, Core);
            for (int k = 0; k < Around; k++)
                corners.Add(middle + PowdermanMath.Turned(Vector3.forward, 90f * k + Time.time * 200f) * R, Ball);
            corners.Add(middle + Vector3.down * R, Core);
            for (int k = 0; k < 4; k++)
                corners.Add(at + PowdermanMath.Turned(Vector3.forward, 90f * k) * Shadow + Vector3.up * 0.075f, Spot);
        }

        // No more balls: they burst in the air.
        public void Hush()
        {
            balls.SetActive(false);
            foreach (LineRenderer lane in lanes)
                lane.enabled = false;
        }

        public void Clear()
        {
            if (balls != null)
                Hush();
            foreach (Health bulb in bulbs)
                if (bulb != null)
                    Object.Destroy(bulb.gameObject);
            bulbs.Clear();
            if (vine != null)
                vine.gameObject.SetActive(false);
        }

        public void Destroy() => Object.Destroy(mesh);
    }
}
