using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The school bell calls a fire drill, and up to three squads that walk about line up in the yard out of old habit. Their
    // posts are empty, and behind the school stands the box with everything anybody ever lost.
    public sealed class FireDrill : PlaceEvent
    {
        public const float Seconds = 50f;
        public const float CallWithin = 60f, PlayerAway = 20f;
        const float RingEvery = 0.85f, RingFor = 5f, Pause = 9f;

        readonly PlaceCall call = new PlaceCall();
        LootContainer box;
        float t, nextRing;

        public FireDrill(PlaceDirector director) : base(director) { }

        public override Vector3 Place => SuburbsEventPlan.LostAndFound;
        public override string Hud => Line("FIRE DRILL ", Seconds - t);

        public override bool Begin(Health player)
        {
            // never onto somebody who stands right there
            if (box != null || Flat(player.transform.position, SuburbsEventPlan.Yard) < PlayerAway)
                return false;
            box = on.Crate(SuburbsEventPlan.LostAndFound, 200f);
            if (box == null)
                return false;
            t = nextRing = 0f;
            call.Begin(SuburbsEventPlan.Yard, CallWithin);
            Running = true;
            return true;
        }

        public override void Tick(float dt, Health player)
        {
            if (!Running)
                return;
            t += dt;
            if (t >= Seconds)
            {
                call.End();
                Running = false;
                return;
            }
            call.Tick(dt);
            if (t < nextRing)
                return;
            nextRing = Mathf.Repeat(t, RingFor + Pause) < RingFor ? t + RingEvery : t + Pause;
            Audio.Sfx.PlayFlat("crossing_bell", 0.2f + 0.6f * QuarryModels.Near(SuburbsEventPlan.Yard, 70f), 1.25f);
        }
    }
}
