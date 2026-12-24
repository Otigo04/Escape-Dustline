using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The ice cream truck still drives its round: jingle, three stops, and whoever comes to the hatch gets a cone that does
    // him good. The jingle is heard by others, too. It waits for everybody in its way and hurts nobody. At the end of the
    // Weiherstrasse the engine dies and the last box falls out.
    public sealed class IceCreamTruck : PlaceEvent
    {
        public const float Speed = 6f, StopSeconds = 9f, Patience = 8f, MostSeconds = 118f;
        public const float ConeHealth = 20f;
        const float HatchReach = 3.4f, JingleEvery = 5.2f, Noise = 13f, Brake = 5f, HonkEvery = 4f;
        static readonly Color cream = new Color(0.96f, 0.93f, 0.85f), pink = new Color(0.93f, 0.52f, 0.62f), waffle = new Color(0.79f, 0.56f, 0.3f);

        Transform truck;
        PlaceRide ride;
        float[] stops;
        float t, speed, waits, nextJingle, nextHonk, stands;
        int next;
        bool used, served;

        public IceCreamTruck(PlaceDirector director) : base(director) { }

        public static StreetCourse Course() => new StreetCourse(SuburbsEventPlan.TruckWay, 3f, SuburbsEventPlan.TruckHalfLength, SuburbsEventPlan.TruckHalfWidth);
        public static float SecondsOf(StreetCourse way) => way.Length / Speed + SuburbsEventPlan.TruckStops.Length * (StopSeconds + 2f * Speed / Brake * 0.5f);

        public override Vector3 Place => truck != null ? truck.position : SuburbsEventPlan.TruckWay[0];
        // the street before its first stop, not the edge of the map
        public override Vector3 Beside => Running && ride.At > 40f ? Place + new Vector3(-4f, 0f, 4f) : SuburbsEventPlan.TruckStops[0] + new Vector3(-4f, 0f, 4f);
        public override string Hud => stands > 0f ? Line("ICE CREAM SERVED ", stands) : "ICE CREAM TRUCK, STOP " + Mathf.Min(next + 1, stops.Length + 1) + " OF " + (stops.Length + 1);

        public override bool Begin(Health player)
        {
            if (used)
                return false;
            used = Running = true;
            t = speed = waits = nextJingle = nextHonk = stands = 0f;
            next = 0;
            Build();
            StreetCourse course = Course();
            ride = new PlaceRide(course, truck);
            ride.Move(0f);
            stops = new float[SuburbsEventPlan.TruckStops.Length];
            for (int i = 0; i < stops.Length; i++)
                stops[i] = course.Nearest(SuburbsEventPlan.TruckStops[i]);
            return true;
        }

        void Build()
        {
            PlaceEventContent content = PlaceEventContent.Load();
            truck = PlaceModels.Make(content != null ? content.van : null, "Ice Cream Truck", on.transform, SuburbsEventPlan.TruckWay[0], 270f, new Vector3(2f, 2.2f, 5f), cream);
            HazardParts.Box(truck, "Stripe", new Vector3(0f, 0.95f, -0.2f), new Vector3(2.08f, 0.26f, 3.6f), pink);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                    HazardParts.Box(truck, "Awning", new Vector3(side * 1.25f, 1.95f, -1.2f + i * 0.5f), new Vector3(0.5f, 0.06f, 0.5f), i % 2 == 0 ? pink : cream);
            // the big cone on the roof
            HazardParts.Box(truck, "Cone", new Vector3(0f, 2.55f, -0.3f), new Vector3(0.4f, 0.7f, 0.4f), waffle);
            HazardParts.Box(truck, "Scoop", new Vector3(0f, 3.1f, -0.3f), new Vector3(0.75f, 0.5f, 0.75f), cream);
            HazardParts.Box(truck, "Cherry", new Vector3(0f, 3.45f, -0.3f), new Vector3(0.24f, 0.24f, 0.24f), HazardParts.Red);
            // nobody walks through it. It never drives into anybody (Ahead).
            var box = truck.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.1f, 0f);
            box.size = new Vector3(2f, 2.2f, 5f);
            truck.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            if (t >= nextJingle)
            {
                nextJingle = t + JingleEvery;
                Audio.Sfx.Play("market_music", truck.position + Vector3.up * 2f, 0.9f, 1.35f);
            }
            if (stands > 0f)
            {
                Serve(player);
                stands = Mathf.Max(0f, stands - dt);
                return;
            }

            // slows down for the next stop, for the end and for whoever is in the way
            float goal = next < stops.Length ? stops[next] : ride.Course.Length;
            bool held = ride.Ahead(1.6f) != null;
            float most = held ? 0f : Mathf.Min(Speed, Mathf.Sqrt(2f * Brake * Mathf.Max(0.02f, goal - ride.At)));
            speed = Mathf.MoveTowards(speed, most, dt * Brake * (held ? 4f : 1f));
            ride.Move(speed * dt);
            ride.Smash(1.6f);
            waits = held ? waits + dt : 0f;
            if (held && t >= nextHonk)
            {
                nextHonk = t + HonkEvery;
                Audio.Sfx.Play("truck_horn", truck.position, 0.5f, 1.5f);
            }
            if (ride.Blocked(1.2f) || ride.Arrived || t > MostSeconds || waits > Patience)
                End();
            else if (next < stops.Length && ride.At >= stops[next] - 0.15f)
            {
                next++;
                stands = StopSeconds;
                speed = 0f;
                served = false;
                NoiseBus.Emit(truck.position, Noise);
                BarkBubbles.Show(truck, 3.6f, "ONE EACH. NO CREDIT", QuarryModels.Amber, false);
            }
        }

        void Serve(Health player)
        {
            if (served || player.IsDead || Flat(player.transform.position, truck.position) > HatchReach)
                return;
            served = true;
            player.Heal(ConeHealth);
            BarkBubbles.Show(truck, 3.6f, next == 1 ? "VANILLA. ONLY VANILLA" : "VANILLA AGAIN. YOU ARE WELCOME", QuarryModels.Amber, true);
            CombatFx.Sparkle(player.transform.position + Vector3.up * 0.5f);
            Audio.Sfx.Play("loot_reveal", player.transform.position);
        }

        // The engine dies: it stays where it is, and people walk around it.
        void End()
        {
            Running = false;
            Vector3 at = truck.position, way = ride.Way;
            Audio.Sfx.Play("power_down", at, 0.8f, 0.8f);
            QuarryPuffs.Cloud(at + way * 2f + Vector3.up, 0.8f, QuarryPuffs.Smoke, 5, 5f);
            QuarryModels.Block(truck, new Vector3(0f, 1.1f, 0f), new Vector3(2f, 2.2f, 5f));
            on.Crate(at - way * 3.7f, Quaternion.LookRotation(way).eulerAngles.y + 90f);
        }
    }
}
