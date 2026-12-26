using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Coop
{
    // The way of a body that somebody else moves. It is shown a little late, between two places that are known for sure, so
    // it walks smoothly although the places come in jumps. All times are those of the sender (CoopTiming).
    public sealed class CoopPath
    {
        // farther than anybody runs between two messages: put there, not walked
        const float Jump = 6f;
        // the messages stop: it goes on this long and is back at the last known place after that
        const float Guess = 0.12f, Back = 0.25f;
        // what turns out different than it was shown is made good within a moment
        const float Mends = 9f;
        const float Quiet = 0.35f;

        struct Point
        {
            public float At, Yaw;
            public Vector3 Place;
        }

        readonly List<Point> points = new List<Point>();
        readonly float delay;
        Vector3 slip;
        float slipYaw, shown;

        // every: the longest usual time between two messages
        public CoopPath(float every) => delay = every;

        public Vector3 Place { get; private set; }
        public float Yaw { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool Known => points.Count > 0;
        // where it was at last, without the delay
        public Vector3 Newest => points.Count > 0 ? points[points.Count - 1].Place : Place;

        public void Put(float at, Vector3 place, float yaw)
        {
            if (points.Count == 0 || (Newest - place).sqrMagnitude > Jump * Jump)
            {
                points.Clear();
                points.Add(new Point { At = at, Place = place, Yaw = yaw });
                Place = place;
                Yaw = yaw;
                Velocity = slip = Vector3.zero;
                slipYaw = 0f;
                return;
            }

            Look(shown, out Vector3 before, out float yawBefore);
            Point last = points[points.Count - 1];
            if (at <= last.At)
            {
                points.RemoveAt(points.Count - 1);
                at = last.At;
            }
            // it stood still and said nothing: the way starts now and not at the last message
            else if (at - last.At > Quiet)
            {
                last.At = at - delay;
                points.Clear();
                points.Add(last);
            }
            points.Add(new Point { At = at, Place = place, Yaw = yaw });
            Look(shown, out Vector3 after, out float yawAfter);
            slip += before - after;
            slipYaw += Mathf.DeltaAngle(yawAfter, yawBefore);
            if (slip.sqrMagnitude > Jump * Jump)
                slip = Vector3.zero;
        }

        // now: CoopTiming.Shown
        public void Tick(float now, float step)
        {
            if (points.Count == 0)
                return;
            shown = now - delay;
            while (points.Count > 2 && points[1].At <= shown)
                points.RemoveAt(0);

            Vector3 before = Place;
            float mend = Mathf.Exp(-step * Mends);
            slip *= mend;
            slipYaw *= mend;
            Look(shown, out Vector3 place, out float yaw);
            Place = place + slip;
            Yaw = yaw + slipYaw;
            if (step > 0f)
                Velocity = Vector3.Lerp(Velocity, (Place - before) / step, 1f - Mathf.Exp(-step * 14f));
        }

        void Look(float at, out Vector3 place, out float yaw)
        {
            int i = 0;
            while (i < points.Count - 2 && points[i + 1].At <= at)
                i++;
            Point a = points[i], b = points[Mathf.Min(i + 1, points.Count - 1)];
            float span = b.At - a.At;
            if (span <= 0f)
            {
                place = b.Place;
                yaw = b.Yaw;
                return;
            }
            float t = Mathf.Max(0f, (at - a.At) / span), over = at - b.At;
            if (over > 0f)
            {
                // past the newest place: on in the same direction for a moment, then back to what is known
                float guess = Mathf.Min(over, Guess) * (1f - Mathf.SmoothStep(0f, 1f, (over - Guess) / Back));
                t = 1f + guess / span;
            }
            place = Vector3.LerpUnclamped(a.Place, b.Place, t);
            yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t);
        }
    }
}
