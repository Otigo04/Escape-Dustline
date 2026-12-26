using UnityEngine;

namespace Dustline.Coop
{
    // The clock of another device, as far as it can be seen from here. Every place comes with the moment it was true over
    // there, so it does not matter that one message takes longer than the next. What is shown lies a little behind: as much as
    // the line has been uneven lately, not more. The clock never jumps by itself, it runs a little faster or slower.
    public sealed class CoopTiming
    {
        // how much later than the quickest message the usual one may be: reserve on top, at least, at most
        const float Reserve = 0.015f, Least = 0.03f, Most = 0.35f;
        // a late message is remembered for about so long
        const float Forgets = 8f;
        // the two clocks do not run equally fast: seconds per second the quickest way may grow
        const float Drift = 0.002f;
        const float Hurry = 2f, MostHurry = 0.12f, Leap = 0.5f;
        // a stamp starts again after 65 s
        const float Silence = 20f;

        bool known;
        int stamp;
        float heard, quickest, late, ticked = float.NegativeInfinity;

        // the moment of the newest message and the moment that is shown now, both on the clock of the sender
        public float Newest { get; private set; }
        public float Shown { get; private set; }
        // how much is held back because of the line
        public float Late => Mathf.Clamp(late + Reserve, Least, Most);

        public static int Stamp(float now) => (int)((long)(now * 1000.0) & 0xffff);

        // A message with this stamp is here. Returns its moment.
        public float Take(int sent, float now)
        {
            if (!known)
            {
                known = true;
                Newest = 0f;
                quickest = now;
                Shown = -Late;
            }
            else
            {
                float passed = now - heard;
                Newest += passed > Silence ? passed : (short)(sent - stamp) / 1000f;
                quickest += passed * Drift;
                late *= Mathf.Exp(-passed / Forgets);
            }
            stamp = sent;
            heard = now;
            float way = now - Newest;
            if (way < quickest)
            {
                // quicker than any before: the others were later than it seemed
                late += quickest - way;
                quickest = way;
            }
            late = Mathf.Min(Mathf.Max(late, way - quickest), Most);
            return Newest;
        }

        // Once in every frame, more often does no harm.
        public void Tick(float now, float step)
        {
            if (!known || now == ticked)
                return;
            ticked = now;
            float off = now - quickest - Late - Shown;
            if (Mathf.Abs(off) > Leap)
                Shown += off;
            else
                Shown += step * (1f + Mathf.Clamp((off - step) * Hurry, -MostHurry, MostHurry));
        }
    }
}
