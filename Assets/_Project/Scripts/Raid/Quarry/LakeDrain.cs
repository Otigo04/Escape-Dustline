using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The lake drains: the water sinks, the old truck on the ground stands dry with its crate, and after a while the water
    // comes back. The builder of the map puts up the water and what keeps everybody out of the deep, under these names; both
    // must not be static.
    public sealed class LakeDrain
    {
        public const string WaterName = "Lake Water", DeepName = "Lake Deep";
        public const float SinkSeconds = 20f, DrySeconds = 90f, RiseSeconds = 20f;
        public const float Seconds = SinkSeconds + DrySeconds + RiseSeconds;
        // share of the way down from which on one can walk in, and on the way up from which on the deep is closed
        const float OpenAt = 0.6f;

        readonly List<Transform> water = new List<Transform>();
        readonly List<float> levels = new List<float>();
        readonly List<Collider> deep = new List<Collider>();
        LootContainer crate;
        float t, nextPuff;
        bool open;

        public bool Running { get; private set; }
        public static Vector3 Beside => new Vector3(QuarryPlan.LakeCenter.x, 0f, QuarryPlan.LakeCenter.y - QuarryPlan.LakeRadius.y - 3f);

        // 0 full, 1 drained
        public static float Drained(float t) =>
            t < SinkSeconds ? Mathf.SmoothStep(0f, 1f, t / SinkSeconds) : 1f - Mathf.SmoothStep(0f, 1f, (t - SinkSeconds - DrySeconds) / RiseSeconds);

        // seconds until the deep is closed again
        float Left => Seconds - RiseSeconds * 0.5f - t;

        public string Line => !Running || !open ? "" : t < SinkSeconds + DrySeconds - 30f ? "" : "WATER RETURNS " + ExitRules.Clock(Mathf.Max(0f, Left));

        public void Begin(EventLoot loot)
        {
            if (water.Count == 0)
            {
                Vector3 middle = new Vector3(QuarryPlan.LakeCenter.x, 0f, QuarryPlan.LakeCenter.y);
                ForestModels.InScene(WaterName, middle, QuarryPlan.LakeRadius.x * 1.5f, water);
                foreach (Transform w in water)
                    levels.Add(w.position.y);
                var found = new List<Transform>();
                ForestModels.InScene(DeepName, middle, QuarryPlan.LakeRadius.x * 1.5f, found);
                foreach (Transform d in found)
                    foreach (Collider c in d.GetComponentsInChildren<Collider>())
                        if (!deep.Contains(c))
                            deep.Add(c);
            }
            // a second time (cheats) finds the same crate
            if (crate == null)
                crate = loot.Make(EventLoot.Weapons, QuarryLayout.LakeCrate, Quaternion.Euler(0f, 200f, 0f), null);
            t = 0f;
            nextPuff = 0f;
            Running = true;
            Audio.Sfx.PlayFlat(QuarrySounds.LakeDrain, 0.4f + 0.5f * QuarryModels.Near(QuarryLayout.LakeTruck, 90f));
        }

        public void Tick(float dt)
        {
            float before = t;
            t += dt;
            float share = Drained(t);
            for (int i = 0; i < water.Count; i++)
                if (water[i] != null)
                {
                    Vector3 p = water[i].position;
                    water[i].position = new Vector3(p.x, levels[i] - QuarryLayout.DrainDepth * share, p.z);
                }
            Open(share >= OpenAt);
            if (t < SinkSeconds && t >= nextPuff)
            {
                nextPuff = t + 0.4f;
                QuarryPuffs.Burst(QuarryLayout.LakeTruck + Vector3.up * (QuarryLayout.LakeDepth - QuarryLayout.DrainDepth * share), 3f, QuarryPuffs.Water, 3, 1.3f);
            }
            if (before < SinkSeconds + DrySeconds && t >= SinkSeconds + DrySeconds)
                Audio.Sfx.PlayFlat(QuarrySounds.LakeFill, 0.4f + 0.5f * QuarryModels.Near(QuarryLayout.LakeTruck, 90f));
            if (t >= Seconds)
                Running = false;
        }

        void Open(bool now)
        {
            if (open == now)
                return;
            // nobody is walled in: whoever is still down there is washed ashore first
            if (!now)
                WashAshore();
            open = now;
            foreach (Collider c in deep)
                if (c != null)
                    c.enabled = !now;
        }

        static void WashAshore()
        {
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 p = body.transform.position;
                if (QuarryPlan.LakeShare(p.x, p.z) >= QuarryPlan.LakeDeep + 0.03f || !World.Storeys.Same(QuarryModels.Feet(body), 0f))
                    continue;
                QuarryPuffs.Burst(p, 1f, QuarryPuffs.Water, 8);
                QuarryModels.PutDown(body.transform, Shore(p));
            }
        }

        // The nearest place on the shore where one can stand, straight outwards first.
        public static Vector3 Shore(Vector3 from)
        {
            var middle = new Vector2(QuarryPlan.LakeCenter.x, QuarryPlan.LakeCenter.y);
            float angle = Mathf.Atan2((from.z - middle.y) / QuarryPlan.LakeRadius.y, (from.x - middle.x) / QuarryPlan.LakeRadius.x);
            Vector3 first = Edge(angle);
            for (int i = 0; i < 12; i++)
            {
                Vector3 to = Edge(angle + (i + 1) / 2 * (i % 2 == 0 ? 0.25f : -0.25f));
                if (QuarryModels.Stand(to, 1.5f, out Vector3 at) && ForestBodies.HasRoom(at))
                    return at;
            }
            return first;
        }

        static Vector3 Edge(float angle)
        {
            const float Share = 1.06f;
            return new Vector3(QuarryPlan.LakeCenter.x + Mathf.Cos(angle) * QuarryPlan.LakeRadius.x * Share, 0f, QuarryPlan.LakeCenter.y + Mathf.Sin(angle) * QuarryPlan.LakeRadius.y * Share);
        }
    }
}
