using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // Where somebody ends who is thrown towards the water, without a scene.
    public static class SplashMath
    {
        // a throw of this speed carries about this far (KnockbackReceiver brakes with 6.5 per second)
        const float Brake = 6.5f;
        // the edge itself is in the way of a body, so it goes over a little earlier
        const float Lean = 0.7f, Step = 0.25f;
        const float Inland = 0.9f;

        public static float Reach(float speed) => speed / Brake + Lean;

        // The first water on the way of a throw. False: it ends on land.
        public static bool Over(Vector3 from, Vector3 velocity, out Vector3 water)
        {
            velocity.y = 0f;
            float speed = velocity.magnitude;
            water = from;
            if (speed < 0.5f)
                return false;
            Vector3 way = velocity / speed;
            for (float s = 0f; s <= Reach(speed); s += Step)
            {
                water = from + way * s;
                if (!HarborLayout.InWater(BoatMooring.Flat(water)))
                    continue;
                // clear of the wall of the quay
                Vector3 further = water + way * 0.9f;
                if (HarborLayout.InWater(BoatMooring.Flat(further)))
                    water = further;
                return true;
            }
            return false;
        }

        // The nearest water around a place.
        public static bool Nearest(Vector3 from, float within, out Vector3 water)
        {
            water = from;
            for (float r = 0f; r <= within; r += 0.5f)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    water = from + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r;
                    if (HarborLayout.InWater(BoatMooring.Flat(water)))
                        return true;
                }
            return false;
        }

        // The nearest place on the quays, the mole or the beach.
        public static Vector3 Shore(Vector3 water)
        {
            Rect basin = HarborPlan.Basin, mouth = HarborPlan.Mouth;
            Vector3 best = default;
            float bestSqr = float.MaxValue;
            void Try(float x, float z)
            {
                float sqr = (x - water.x) * (x - water.x) + (z - water.z) * (z - water.z);
                if (sqr >= bestSqr)
                    return;
                bestSqr = sqr;
                best = new Vector3(x, 0f, z);
            }
            Try(Mathf.Clamp(water.x, HarborPlan.Mole.xMin + 1f, basin.xMax - 1f), basin.yMax + Inland);
            Try(basin.xMax + Inland, Mathf.Clamp(water.z, basin.yMin + 1f, basin.yMax - 1f));
            Try(Mathf.Clamp(water.x, basin.xMin + 1f, basin.xMax), basin.yMin - Inland);
            Try(Mathf.Clamp(water.x, mouth.xMin + 2f, mouth.xMax - 1f), mouth.yMin - Inland);
            return best;
        }
    }

    // Enemies thrown over the edge of a quay fall into the harbor and are done for. A life ring brings back what they had on
    // them. Bosses do not fall in, and the player never does. Run by HarborPaths, which also watches for the throws of
    // grenades and barrels.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarborSplash
    {
        const float WallHeight = 1.6f;
        // more than anybody has, whatever he wears
        const float Enough = 100000f;
        // a body that is thrown goes at least this fast
        const float Flies = 2.5f;

        static readonly List<Adrift> adrift = new List<Adrift>();
        static readonly Dictionary<Health, Vector3> before = new Dictionary<Health, Vector3>();
        static readonly List<Health> gone = new List<Health>();
        static Transform root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            adrift.Clear();
            before.Clear();
            root = null;
        }

        internal static void Begin(Transform parent)
        {
            ResetStatics();
            root = parent;
        }

        internal static void Close(Transform parent)
        {
            if (root == parent)
                ResetStatics();
        }

        // Nothing carries here: basin, sea or lagoon, no walk and no ship. Heights do not count.
        public static bool OverWater(Vector3 at) => HarborLayout.InWater(BoatMooring.Flat(at));

        // Into the nearest water with him. An ordinary death, and the kill is the player's unless byPlayer is false. Returns
        // false: he is not one who falls in, or no water is near.
        public static bool Drown(Health body, bool byPlayer = true) =>
            CanFall(body) && SplashMath.Nearest(body.transform.position, 12f, out Vector3 water) && Drown(body, water, byPlayer);

        // Throws somebody like a blast does. Over the edge when the throw reaches it and no wall stands before it. True: he fell in.
        public static bool Shove(Health body, Vector3 velocity, bool byPlayer = false)
        {
            if (body == null || body.IsDead || body.IsInvulnerable)
                return false;
            if (CanFall(body) && SplashMath.Over(body.transform.position, velocity, out Vector3 water) && !Fenced(body, water) && Drown(body, water, byPlayer))
                return true;
            KnockbackReceiver.Throw(body.gameObject, velocity);
            return false;
        }

        static bool CanFall(Health body) => root != null && body != null && !body.IsDead && body.Team == Team.Enemy && !QuarryModels.IsBoss(body) && body.TryGetComponent(out Enemies.RangedEnemy _);

        // A wall between him and the water, not a railing.
        static bool Fenced(Health body, Vector3 water)
        {
            Vector3 from = body.transform.position;
            from.y = QuarryModels.Feet(body) + WallHeight;
            water.y = from.y;
            return LineHits.Walled(from, water);
        }

        // An ordinary death (Health.Died), so it counts like every other kill.
        static bool Drown(Health body, Vector3 water, bool byPlayer)
        {
            Vector3 from = body.transform.position;
            from.y = QuarryModels.Feet(body);
            HarborPaths.Cause = HarborCause.Water;
            // without a source the kill is the player's (KillCredit)
            body.TakeDamage(new DamageInfo(Enough, Team.Player, body.transform.position, byPlayer ? null : root.gameObject, DamageFlags.Piercing));
            HarborPaths.Cause = HarborCause.None;
            if (!body.IsDead)
                return false;
            adrift.Add(new Adrift(root, body.transform, from, water));
            return true;
        }

        internal static void Tick(float dt)
        {
            for (int i = adrift.Count - 1; i >= 0; i--)
                if (!adrift[i].Tick(dt))
                    adrift.RemoveAt(i);
            if (dt > 0f)
                Watch(dt);
        }

        // Whoever a blast throws towards the water.
        static void Watch(float dt)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team != Team.Enemy)
                    continue;
                Vector3 at = body.transform.position;
                if (!body.TryGetComponent(out KnockbackReceiver thrown) || !thrown.IsStaggered)
                {
                    before.Remove(body);
                    continue;
                }
                if (before.TryGetValue(body, out Vector3 last))
                {
                    Vector3 speed = (at - last) / dt;
                    speed.y = 0f;
                    float pace = speed.magnitude;
                    // faster is no throw, somebody put him elsewhere
                    if (pace > Flies && pace < 25f && CanFall(body) && SplashMath.Over(at, speed / pace * 0.6f, out Vector3 water) && !Fenced(body, water) &&
                        Drown(body, water, KillCredit.IsPlayerKill(body)))
                        continue;
                }
                before[body] = at;
            }
            gone.Clear();
            foreach (Health body in before.Keys)
                if (body == null || body.IsDead)
                    gone.Add(body);
            foreach (Health body in gone)
                before.Remove(body);
        }

        // One who fell in: over the edge in a bow, a splash, then a life ring floats to the shore with his things.
        sealed class Adrift
        {
            const float FallSeconds = 0.55f, FallHeight = 1.1f, UnderSeconds = 0.5f, DriftSpeed = 2.4f, LeastDrift = 0.9f, HopSeconds = 0.4f;

            readonly Transform parent, body;
            readonly Vector3 from, water, shore;
            readonly float drift;
            Transform ring;
            float time;
            bool splashed;

            public Adrift(Transform parent, Transform body, Vector3 from, Vector3 water)
            {
                this.parent = parent;
                this.body = body;
                this.from = from;
                water.y = HarborPlan.WaterY;
                this.water = water;
                // where he stood one gets to; from a deck he does not float up again
                Vector3 back = from.y < 1f ? from : SplashMath.Shore(water);
                back.y = 0f;
                shore = QuarryModels.Stand(back, 3f, out Vector3 free) ? free : back;
                drift = Mathf.Max(LeastDrift, (shore - water).magnitude / DriftSpeed);
            }

            public bool Tick(float dt)
            {
                time += dt;
                if (time < FallSeconds)
                {
                    float u = time / FallSeconds;
                    Vector3 at = Vector3.Lerp(from, water, u);
                    at.y = Mathf.Lerp(from.y, water.y - 1.2f, u * u) + FallHeight * 4f * u * (1f - u);
                    Put(at, Quaternion.Euler(u * 200f, 0f, u * 60f));
                    return true;
                }
                if (!splashed)
                    Splash();
                float floats = time - FallSeconds - UnderSeconds;
                if (floats < 0f)
                    return true;
                if (ring == null)
                    ring = Ring();
                Vector3 edge = Vector3.MoveTowards(shore, water, Mathf.Min(1.4f, (shore - water).magnitude));
                edge.y = water.y;
                Vector3 ringAt;
                bool there = false;
                if (floats < drift)
                {
                    ringAt = Vector3.Lerp(water, edge, Mathf.SmoothStep(0f, 1f, floats / drift));
                    ringAt.y += 0.06f + Mathf.Sin(Time.time * 2.4f) * 0.05f;
                }
                else
                {
                    float u = Mathf.Clamp01((floats - drift) / HopSeconds);
                    ringAt = Vector3.Lerp(edge, shore, u);
                    ringAt.y += 0.03f + 0.8f * 4f * u * (1f - u);
                    there = u >= 1f;
                }
                ring.SetPositionAndRotation(ringAt, Quaternion.Euler(0f, time * 25f, 0f));
                Put(ringAt, Quaternion.identity);
                if (there && body == null)
                    // nothing to find in it
                    Object.Destroy(ring.gameObject, 4f);
                return !there;
            }

            void Put(Vector3 feet, Quaternion turn)
            {
                if (body != null)
                    body.SetPositionAndRotation(feet + Vector3.up * (ForestBodies.Middle * body.lossyScale.y), turn);
            }

            void Splash()
            {
                splashed = true;
                QuarryPuffs.Burst(water + Vector3.up * 0.2f, 0.9f, HarborModels.Spray, 14, 2.6f);
                HarborPathSounds.Play(HarborPathSounds.Splash, water);
                if (body == null)
                    return;
                foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            }

            Transform Ring()
            {
                Transform made = HarborModels.Make(HarborContent.LifeRing, parent, water, 0f);
                if (made != null)
                    return made;
                made = QuarryModels.Empty(HarborContent.LifeRing, parent, water);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f;
                    MeshRenderer part = HazardParts.Box(made, "Ring", Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.08f, 0.38f), new Vector3(0.34f, 0.16f, 0.18f), i % 2 == 0 ? HarborModels.White : HarborModels.Coral);
                    part.transform.localRotation = Quaternion.Euler(0f, a, 0f);
                }
                return made;
            }
        }
    }
}
