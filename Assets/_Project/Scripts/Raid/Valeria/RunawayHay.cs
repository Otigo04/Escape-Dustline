using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // A hay cart without a brake: it creaks at the upper end of the village, then rolls down the street to the crash site.
    // A red lane runs before it. Whoever stays in it is pushed aside and bruised, never killed. Where it stops a crate
    // falls out of the hay.
    public sealed class RunawayHay : PlaceEvent
    {
        public const float WarnSeconds = 5f, Speed = 5.2f, PlayerHit = 15f, EnemyHit = 45f;
        const float Shove = 8f, LaneSeconds = 3f, RollEvery = 2.2f, PlayerLeaves = 1f;
        static readonly Color hay = new Color(0.82f, 0.68f, 0.3f);

        readonly HashSet<Health> struck = new HashSet<Health>();
        Transform cart;
        PlaceRide ride;
        StreetLane lane;
        HazardZone hand;
        float t, speed, nextRoll;
        bool used;

        public RunawayHay(PlaceDirector director) : base(director) { }

        public static StreetCourse Course() => new StreetCourse(ValeriaEventPlan.HayWay, 3f, ValeriaEventPlan.HayHalfLength, ValeriaEventPlan.HayHalfWidth);

        public override Vector3 Place => cart != null ? cart.position : ValeriaEventPlan.HayWay[0];
        public override string Hud => t < WarnSeconds ? Line("HAY CART ", WarnSeconds - t) : "HAY CART ROLLS";
        public override bool HudAlarm => true;

        public override bool Begin(Health player)
        {
            if (used || !QuarryModels.Clear(ValeriaEventPlan.HayWay[0], 3f))
                return false;
            used = Running = true;
            t = speed = nextRoll = 0f;
            PlaceEventContent content = PlaceEventContent.Load();
            cart = PlaceModels.Make(content != null ? content.hayCart : null, "Runaway Hay Cart", on.transform, ValeriaEventPlan.HayWay[0], 180f, new Vector3(2f, 1.6f, 3.6f), hay);
            StreetCourse course = Course();
            ride = new PlaceRide(course, cart);
            ride.Move(0f);
            lane = new StreetLane(on.transform, "Hay Lane", course);
            hand = QuarryModels.Hand(on.transform, "Hay Cart Hits");
            Audio.Sfx.Play("train_brake", cart.position, 0.7f, 0.7f);
            return true;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            lane.Show(ride.At, ride.At + 4f + Mathf.Max(speed, 3f) * LaneSeconds);
            if (t < WarnSeconds)
            {
                // it strains at the last stone under its wheel
                cart.rotation = Quaternion.LookRotation(ride.Way) * Quaternion.Euler(Mathf.Sin(t * 14f) * 1.2f, 0f, 0f);
                return;
            }
            speed = Mathf.MoveTowards(speed, Speed, dt * 2.5f);
            ride.Move(speed * dt);
            Hit();
            ride.Smash(1.2f);
            if (t >= nextRoll)
            {
                nextRoll = t + RollEvery;
                Audio.Sfx.Play("wagon_roll", cart.position, 0.9f, 0.8f);
                QuarryPuffs.Burst(cart.position, 1f, hay, 5);
            }
            if (ride.Arrived || ride.Blocked(0.8f))
                Crash();
        }

        void Hit()
        {
            Vector3 at = ride.Point, way = ride.Way;
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || struck.Contains(body) || !ride.Course.Hits(at, way, body.transform.position, QuarryModels.Feet(body)))
                    continue;
                struck.Add(body);
                hand.Strike(body, body.Team == Team.Player ? Bruise(body.Current) : EnemyHit);
                if (body == null || body.IsDead)
                    continue;
                var right = new Vector3(way.z, 0f, -way.x);
                KnockbackReceiver.Throw(body.gameObject, right * (Vector3.Dot(body.transform.position - at, right) < 0f ? -Shove : Shove));
            }
        }

        // It never takes the last of him.
        public static float Bruise(float health) => Mathf.Clamp((health - PlayerLeaves) * 0.5f, 0f, PlayerHit);

        void Crash()
        {
            Running = false;
            lane.Hide();
            Vector3 way = ride.Way, at = cart.position;
            Audio.Sfx.Play("truck_crash", at, 0.7f, 1.2f);
            CombatFx.Shake(0.35f * QuarryModels.Near(at, 25f));
            QuarryPuffs.Burst(at + Vector3.up, 1.6f, hay, 24, 1.4f);
            PlaceDirector.MakeRoom(at, 2.4f);
            PlaceModels.Solid(cart, new Vector3(0f, 0.8f, 0f), new Vector3(2f, 1.6f, 3.4f));
            // behind it on the road it came down, that way is free for sure
            on.Crate(at - way * 3.4f, Quaternion.LookRotation(way).eulerAngles.y + 90f);
        }

        public override void Stop()
        {
            base.Stop();
            lane?.Hide();
        }

        public override void Destroy() => lane?.Destroy();
    }
}
