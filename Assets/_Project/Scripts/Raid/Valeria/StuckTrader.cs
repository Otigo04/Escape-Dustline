using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // A trader hides under his cart, the wheel lies beside it. Whoever puts it back on gets a crate for it. The hammering is
    // heard a little way off. If nobody comes he gives up and is gone.
    public sealed class StuckTrader : PlaceEvent
    {
        public const float Seconds = 85f, WorkSeconds = 8f, Noise = 9f;
        const float TalkEvery = 9f, KnockEvery = 1.1f, LeaveSeconds = 2.5f, NotCloser = 12f;
        static readonly string[] lines = { "PSST. UNDER THE CART", "IT IS THE WHEEL AGAIN", "I PAY. NOT WELL, BUT I PAY", "DO NOT TELL ANYBODY I CRIED" };
        static readonly Color wood = new Color(0.47f, 0.31f, 0.19f), cloth = new Color(0.78f, 0.3f, 0.22f);

        Transform cart, wheel;
        HoldSpot work;
        Vector3 place, spot;
        float t, nextTalk, nextKnock, before;
        int said;
        bool used, helped;

        public StuckTrader(PlaceDirector director) : base(director) { }

        public override Vector3 Place => place;
        public override Vector3 Beside => spot + new Vector3(-3f, 0f, -3f);
        public override string Hud => helped ? "TRADER SAYS THANKS" : Line("TRADER NEEDS A HAND ", Seconds - t);

        public override bool Begin(Health player)
        {
            if (used)
                return false;
            // a place that is free and that nobody looks at, starting with another one every raid
            for (int i = 0; i < ValeriaEventPlan.TraderSpots.Length; i++)
            {
                var (at, yaw) = ValeriaEventPlan.TraderSpots[(on.Seed % ValeriaEventPlan.TraderSpots.Length + ValeriaEventPlan.TraderSpots.Length + i) % ValeriaEventPlan.TraderSpots.Length];
                if (Flat(player.transform.position, at) < NotCloser || RangedEnemy.IsOnScreen(Camera.main, at) || !QuarryModels.Clear(at, 3f))
                    continue;
                Build(at, yaw);
                return true;
            }
            return false;
        }

        // where he works: beside the cart, on the side with the lost wheel
        public static Vector3 WorkAt(Vector3 at, float yaw) => at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-1.7f, 0f, 0f);

        void Build(Vector3 at, float yaw)
        {
            used = Running = true;
            place = at;
            PlaceEventContent content = PlaceEventContent.Load();
            cart = PlaceModels.Make(content != null ? content.handCart : null, "Trader Cart", on.transform, at, yaw, new Vector3(1.3f, 1.1f, 2f), wood);
            // a pole with a rag, to be seen from afar
            HazardParts.Box(cart, "Pole", new Vector3(0.45f, 1.7f, -0.6f), new Vector3(0.07f, 2.6f, 0.07f), wood);
            HazardParts.Box(cart, "Rag", new Vector3(0.45f, 2.75f, -0.3f), new Vector3(0.05f, 0.45f, 0.6f), cloth);
            wheel = HazardParts.Box(cart, "Wheel", new Vector3(-0.95f, 0.08f, 0.5f), new Vector3(0.6f, 0.12f, 0.6f), HazardParts.Dark).transform;
            PlaceModels.Solid(cart, new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 1.2f, 2f));
            spot = WorkAt(at, yaw);
            work = new HoldSpot(cart, spot, 1.1f, WorkSeconds, "HOLD THE WHEEL");
            t = nextTalk = nextKnock = before = 0f;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            if (helped)
            {
                if (t >= LeaveSeconds)
                    Leave();
                return;
            }
            if (work.Tick(dt, player, true))
            {
                Help();
                return;
            }
            bool working = work.Progress > before;
            before = work.Progress;
            if (working && t >= nextKnock)
            {
                nextKnock = t + KnockEvery;
                Audio.Sfx.Play("impact_wood", spot, 0.8f, 0.9f);
                NoiseBus.Emit(spot, Noise);
            }
            if (!working && t >= nextTalk && Flat(player.transform.position, place) < 16f)
            {
                nextTalk = t + TalkEvery;
                BarkBubbles.Show(cart, 1.4f, lines[said++ % lines.Length], QuarryModels.Amber, false);
            }
            // not while somebody works on it
            if (t >= Seconds && !working)
                Leave();
        }

        void Help()
        {
            helped = true;
            t = 0f;
            work.Tick(0f, on.PlayerNow, false);
            wheel.localPosition = new Vector3(-0.75f, 0.35f, 0.5f);
            wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);
            BarkBubbles.Show(cart, 1.4f, "TAKE IT, IT WAS HEAVY ANYWAY", QuarryModels.Amber, true);
            Audio.Sfx.Play("loot_reveal", place);
        }

        // Gone in a cloud of dust. Only who helped finds something.
        void Leave()
        {
            Running = false;
            QuarryPuffs.Burst(place, 1.4f, QuarryPuffs.Dust, 22, 1.2f);
            Audio.Sfx.Play("wagon_roll", place, 0.8f, 1.2f);
            Object.Destroy(cart.gameObject);
            if (helped)
                on.Crate(place, 0f);
        }
    }
}
