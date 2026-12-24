using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // One car alarm sets off the next, from the parking lot down the Marktstrasse to the plaza. Whoever is near goes and
    // looks. The last car opens its boot, and shuts it again when the noise is over.
    public sealed class CarAlarms : PlaceEvent
    {
        public const float NextAfter = 6f, Noise = 14f, BootAt = NextAfter * 3f, Seconds = 65f;
        const float HonkEvery = 1.5f, BlinksPerSecond = 2.5f;
        static readonly Color amber = new Color(1f, 0.62f, 0.12f);

        readonly GameObject[] blinkers = new GameObject[SuburbsEventPlan.Cars.Length];
        LootContainer box;
        float t, nextHonk;
        int started;
        bool used, opened;

        public CarAlarms(PlaceDirector director) : base(director) { }

        public override Vector3 Place => SuburbsEventPlan.Boot;
        public override Vector3 Beside => SuburbsEventPlan.Boot + new Vector3(-4f, 0f, -3f);
        public override string Hud => opened ? Line("BOOT SHUTS ", Seconds - t) : Line("ALARMS, BOOT OPENS ", BootAt - t);
        public override bool HudAlarm => Seconds - t < 10f;

        public override bool Begin(Health player)
        {
            if (used)
                return false;
            used = Running = true;
            t = nextHonk = 0f;
            started = 0;
            return true;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            if (t >= Seconds)
            {
                Quiet();
                PlaceDirector.TakeBack(box);
                return;
            }
            if (started < blinkers.Length && t >= started * NextAfter)
                SetOff(started++);
            if (!opened && t >= BootAt)
            {
                opened = true;
                box = on.Crate(SuburbsEventPlan.Boot, 0f);
                Audio.Sfx.Play("door_open", SuburbsEventPlan.Boot, 1f, 0.8f);
            }
            bool lit = Mathf.Repeat(t * BlinksPerSecond, 1f) < 0.55f;
            for (int i = 0; i < started; i++)
                if (blinkers[i].activeSelf != lit)
                    blinkers[i].SetActive(lit);
            if (t < nextHonk)
                return;
            nextHonk = t + HonkEvery;
            // one after another, never all at once
            int loud = Mathf.FloorToInt(t / HonkEvery) % started;
            Audio.Sfx.Play("truck_horn", SuburbsEventPlan.Cars[loud].At + Vector3.up, 0.5f, 1.7f + loud * 0.12f);
        }

        void SetOff(int car)
        {
            var (at, half) = SuburbsEventPlan.Cars[car];
            Transform root = QuarryModels.Empty("Car Alarm " + (car + 1), on.transform, at);
            for (int i = 0; i < 4; i++)
                HazardParts.Box(root, "Blinker", new Vector3((i % 2 * 2 - 1) * (half.x - 0.1f), 0.85f, (i / 2 * 2 - 1) * (half.z + 0.02f)), new Vector3(0.26f, 0.18f, 0.12f), amber, true);
            blinkers[car] = root.gameObject;
            NoiseBus.Emit(at, Noise);
        }

        void Quiet()
        {
            Running = false;
            foreach (GameObject one in blinkers)
                if (one != null)
                    Object.Destroy(one);
        }

        public override void Stop()
        {
            if (Running)
                Quiet();
        }
    }
}
