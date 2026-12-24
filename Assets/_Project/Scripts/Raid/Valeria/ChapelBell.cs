using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The chapel bell rings by itself, and up to three squads that walk about go to the square to see who does it. Their
    // posts are empty meanwhile, and in the churchyard, right behind their backs, stands what somebody left for the church.
    public sealed class ChapelBell : PlaceEvent
    {
        public const float Seconds = 45f;
        public const float CallWithin = 62f, PlayerAway = 18f;
        const float RingEvery = 3.2f;

        readonly PlaceCall call = new PlaceCall();
        LootContainer box;
        float t, nextRing;

        public ChapelBell(PlaceDirector director) : base(director) { }

        public override Vector3 Place => ValeriaEventPlan.Churchyard;
        public override string Hud => Line("THE BELL RINGS ", Seconds - t);

        public override bool Begin(Health player)
        {
            // never onto somebody who stands right there
            if (box != null || Flat(player.transform.position, ValeriaEventPlan.Square) < PlayerAway)
                return false;
            box = on.Crate(ValeriaEventPlan.Churchyard, 20f);
            if (box == null)
                return false;
            t = nextRing = 0f;
            call.Begin(ValeriaEventPlan.Square, CallWithin);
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
            nextRing = t + RingEvery;
            // over the whole village, louder close by
            Audio.Sfx.PlayFlat("furnace_bell", 0.3f + 0.5f * QuarryModels.Near(ValeriaEventPlan.Bell, 60f), 0.85f);
            QuarryPuffs.Burst(ValeriaEventPlan.Bell, 1.2f, QuarryPuffs.Dust, 6);
        }
    }
}
