using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // Runaway truck: a haul truck breaks loose on the rim and comes down the whole haul road (TruckCourse), its horn and a red
    // lane ahead of it. At the end it tips over and loses its load. Solid only once it lies there and nobody is in the way.
    public sealed class RunawayTruck
    {
        const float EnemyHit = 400f, PlayerHit = 120f, BossHit = 60f, Shove = 15f;
        const float LaneAhead = 34f, TipSeconds = 1.3f, TipDegrees = 82f, HornEvery = 4f, WheelRadius = 1.3f;

        readonly Transform parent;
        readonly HazardZone hand;
        readonly LaneRibbon lane;
        readonly List<Transform> wheels = new List<Transform>();
        readonly HashSet<Health> struck = new HashSet<Health>();
        Transform truck;
        float t, nextHorn, nextDust, nextBreak;
        bool solid, spilled;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }

        public RunawayTruck(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Runaway Truck Hits");
            lane = new LaneRibbon(parent, "Truck Lane");
        }

        // Only one a raid: the wreck of the first lies at the end of the road.
        public bool Begin()
        {
            if (truck != null)
                return false;
            Vector3 at = TruckCourse.Point(0f);
            truck = QuarryModels.Make(QuarryContent.HaulTruck, parent, at, 0f);
            if (truck == null)
            {
                truck = QuarryModels.Empty("Runaway Truck", parent, at);
                HazardParts.Box(truck, "Body", new Vector3(0f, 2.6f, -0.6f), new Vector3(4.6f, 2.8f, 7.4f), QuarryModels.Yellow);
                HazardParts.Box(truck, "Cabin", new Vector3(-0.8f, 3.4f, 3.6f), new Vector3(2.4f, 1.8f, 1.6f), HazardParts.Dark);
            }
            QuarryModels.Parts(truck, "Anim_Wheel", wheels);
            Pose(0f);
            Place = at;
            t = 0f;
            nextHorn = 0f;
            Running = true;
            Audio.Sfx.PlayFlat(QuarrySounds.TruckHorn, 0.8f);
            return true;
        }

        void Pose(float s)
        {
            Vector3 at = TruckCourse.Point(s), way = TruckCourse.Way(s);
            float rise = TruckCourse.Point(s + 2.5f).y - TruckCourse.Point(s - 2.5f).y;
            truck.SetPositionAndRotation(at, Quaternion.LookRotation(way + Vector3.up * (rise / 5f)));
        }

        public void Tick(float dt, EventLoot loot)
        {
            if (!Running)
            {
                if (truck != null && !solid)
                    Settle();
                return;
            }
            t += dt;
            float s = (t - TruckCourse.WarnSeconds) * TruckCourse.Speed;
            if (Time.time >= nextHorn && s < TruckCourse.Length)
            {
                nextHorn = Time.time + HornEvery;
                Audio.Sfx.Play(QuarrySounds.TruckHorn, truck.position);
                Audio.Sfx.Play(QuarrySounds.TruckEngine, truck.position);
            }
            if (s < TruckCourse.Length)
            {
                float from = Mathf.Max(0f, s);
                lane.Show(from + TruckCourse.HalfLength * 0.6f, Mathf.Min(TruckCourse.Length + TruckCourse.HalfLength, from + LaneAhead), TruckCourse.HalfWidth);
                if (s <= 0f)
                    return;
                Pose(s);
                Place = truck.position;
                Roll(dt);
                Hit(s);
                return;
            }

            lane.Hide();
            Place = truck.position;
            float tip = (s - TruckCourse.Length) / TruckCourse.Speed / TipSeconds;
            Pose(TruckCourse.Length);
            truck.rotation *= Quaternion.Euler(0f, 0f, TipDegrees * Mathf.Clamp01(tip * tip));
            // it lies on its side, not in the ground
            truck.position += Vector3.up * (TruckCourse.HalfWidth * 0.8f * Mathf.Clamp01(tip));
            if (tip < 1f)
                return;
            Running = false;
            Spill(loot);
        }

        void Roll(float dt)
        {
            foreach (Transform wheel in wheels)
                wheel.Rotate(Vector3.right, TruckCourse.Speed * dt / WheelRadius * Mathf.Rad2Deg, Space.Self);
            CombatFx.Shake(0.12f * QuarryModels.Near(truck.position, 16f));
            if (Time.time < nextDust)
                return;
            nextDust = Time.time + 0.12f;
            QuarryPuffs.Burst(truck.position - truck.forward * TruckCourse.HalfLength, 1.8f, QuarryPuffs.Dust, 2, 1.4f);
        }

        void Hit(float s)
        {
            Vector3 way = TruckCourse.Way(s), at = truck.position;
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || struck.Contains(body) || !TruckCourse.Hits(at, way, body.transform.position, QuarryModels.Feet(body)))
                    continue;
                bool boss = QuarryModels.IsBoss(body);
                // whoever rolls in front of it gets another chance to be out of the way in time
                if (!hand.Strike(body, body.Team == Team.Player ? PlayerHit : boss ? BossHit : EnemyHit))
                    continue;
                struck.Add(body);
                if (body == null || body.IsDead || boss)
                    continue;
                // out to the side where there is ground: beside the ramps there is a wall or an edge, KnockbackReceiver knows
                var right = new Vector3(way.z, 0f, -way.x);
                Vector3 d = body.transform.position - at;
                KnockbackReceiver.Throw(body.gameObject, (right * (Vector3.Dot(d, right) < 0f ? -1f : 1f) + way * 0.4f).normalized * Shove);
            }
            if (Time.time < nextBreak)
                return;
            nextBreak = Time.time + 0.25f;
            Destructible.BlastAll(at + way * TruckCourse.HalfLength + Vector3.up * 0.2f, EnemyHit, 2.2f, hand.gameObject);
        }

        void Spill(EventLoot loot)
        {
            if (spilled)
                return;
            spilled = true;
            Vector3 at = truck.position;
            at.y = QuarryPlan.GroundAt(at.x, at.z);
            CombatFx.BigExplosion(at + Vector3.up, 3f, false);
            CombatFx.Shake(0.6f * QuarryModels.Near(at, 40f));
            QuarryPuffs.Cloud(at + Vector3.up, 4f, QuarryPuffs.Dust, 6, 4f);
            Audio.Sfx.Play(QuarrySounds.TruckCrash, at);
            NoiseBus.Emit(at, NoiseBus.Explosion);
            Vector3 way = TruckCourse.Way(TruckCourse.Length), right = new Vector3(way.z, 0f, -way.x);
            string[] load = { EventLoot.Weapons, EventLoot.Crate, EventLoot.Crate };
            for (int i = 0; i < load.Length; i++)
            {
                Vector3 to = at + way * (i * 2.4f - 2.4f) + right * 5f;
                if (!QuarryModels.Stand(to, 3f, out Vector3 ground))
                    ground = to;
                loot.Make(load[i], ground, Quaternion.Euler(0f, 160f + i * 37f, 0f), null);
            }
        }

        void Settle()
        {
            Vector3 at = truck.position;
            at.y = QuarryPlan.GroundAt(at.x, at.z);
            if (!QuarryModels.Clear(at, TruckCourse.HalfLength + 1f))
                return;
            solid = true;
            Transform block = QuarryModels.Empty("Truck Wreck", parent, at, Quaternion.LookRotation(TruckCourse.Way(TruckCourse.Length)).eulerAngles.y);
            var size = new Vector3(4.6f, 4f, TruckCourse.HalfLength * 2f);
            var box = block.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 2f;
            box.size = size;
            QuarryModels.Block(block, Vector3.up * 2f, size);
        }

        public void Stop() => lane.Hide();

        public void Destroy() => lane.Destroy();
    }
}
