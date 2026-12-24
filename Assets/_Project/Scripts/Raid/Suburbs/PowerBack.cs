using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The power is back for a minute: every window and lamp of the suburb burns, whatever the time. On the plaza the lotto
    // machine wakes up. Whoever works its lever long enough wins, and it lets everybody know.
    public sealed class PowerBack : PlaceEvent
    {
        public const float Seconds = 60f, PullSeconds = 10f, Noise = 13f;
        const float DingEvery = 1.3f, BuzzEvery = 7f;
        static readonly Color body = new Color(0.62f, 0.16f, 0.2f), dark = new Color(0.12f, 0.13f, 0.16f), shine = new Color(1f, 0.82f, 0.36f);

        // the three wheels: soap, soap, silver. Ids of the item catalog.
        public static readonly string[] Prize = { "soap", "alarm_clock", "cigarettes", "silver_coins" };

        readonly Transform machine;
        readonly Renderer screen;
        readonly Transform lever;
        HoldSpot pull;
        Light glow;
        float t, nextDing, nextBuzz, before;
        bool used, won;

        public PowerBack(PlaceDirector director) : base(director)
        {
            // stands there the whole raid, dead
            machine = QuarryModels.Empty("Lotto Machine", director.transform, SuburbsEventPlan.Machine, 180f);
            HazardParts.Box(machine, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(1f, 1.9f, 0.7f), body);
            HazardParts.Box(machine, "Glass", new Vector3(0f, 1.3f, 0.33f), new Vector3(0.74f, 0.5f, 0.08f), dark);
            HazardParts.Box(machine, "Tray", new Vector3(0f, 0.55f, 0.4f), new Vector3(0.7f, 0.12f, 0.22f), HazardParts.Steel);
            screen = HazardParts.Box(machine, "Wheels", new Vector3(0f, 1.3f, 0.36f), new Vector3(0.62f, 0.34f, 0.06f), shine, true);
            screen.enabled = false;
            lever = HazardParts.Box(machine, "Lever", new Vector3(0.58f, 1.35f, 0f), new Vector3(0.08f, 0.6f, 0.08f), HazardParts.Steel).transform;
            PlaceModels.Solid(machine, new Vector3(0f, 0.95f, 0f), new Vector3(1.1f, 1.9f, 0.8f));
        }

        // before it, on the side the camera sees
        public static Vector3 Front => SuburbsEventPlan.Machine + new Vector3(0f, 0f, -1.4f);

        public override Vector3 Place => SuburbsEventPlan.Machine;
        public override Vector3 Beside => Front + new Vector3(-2f, 0f, -2f);
        public override string Hud => Line("POWER IS ON ", Seconds - t);
        public override bool HudAlarm => Seconds - t < 10f;

        public override bool Begin(Health player)
        {
            if (used)
                return false;
            used = Running = true;
            t = nextDing = before = 0f;
            nextBuzz = 3f;
            SuburbsLife.Power(true);
            Audio.Sfx.PlayFlat("power_up", 0.9f);
            screen.enabled = true;
            pull = new HoldSpot(machine, Front, 1f, PullSeconds, "PULL THE LEVER");
            glow = PlaceModels.Lamp(machine, "Machine Light", Front + Vector3.up * 1.6f, shine, 7f, 4f);
            return true;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            if (t >= Seconds)
            {
                Dark();
                return;
            }
            // the wheels blink until somebody has won
            screen.enabled = won || Mathf.Repeat(t, 0.5f) < 0.36f;
            if (t >= nextBuzz)
            {
                nextBuzz = t + BuzzEvery;
                Audio.Sfx.Play("neon_on", player.transform.position + new Vector3(6f, 3f, 6f), 0.4f);
            }
            bool done = pull.Tick(dt, player, !won);
            bool works = pull.Progress > before;
            before = pull.Progress;
            lever.localRotation = Quaternion.Euler(works ? 35f + 25f * Mathf.Sin(t * 9f) : 0f, 0f, 0f);
            if (works && t >= nextDing)
            {
                nextDing = t + DingEvery;
                Audio.Sfx.Play("crossing_bell", machine.position, 0.6f, 1.6f);
                NoiseBus.Emit(machine.position, Noise);
            }
            if (!done)
                return;
            won = true;
            BarkBubbles.Show(machine, 2.4f, "JACKPOT. TERMS APPLY", QuarryModels.Amber, true);
            Audio.Sfx.Play("market_music", machine.position, 0.9f, 1.6f);
            LuggageLook.Spill(Front, Prize);
        }

        void Dark()
        {
            if (!Running)
                return;
            Running = false;
            SuburbsLife.Power(false);
            Audio.Sfx.PlayFlat("power_down", 0.9f);
            screen.enabled = false;
            lever.localRotation = Quaternion.identity;
            pull.Tick(0f, on.PlayerNow, false);
            if (glow != null)
                Object.Destroy(glow.gameObject);
        }

        public override void Stop()
        {
            if (Running)
                SuburbsLife.Power(false);
            base.Stop();
        }

        public override void Destroy() => SuburbsLife.ForgetPower();
    }
}
