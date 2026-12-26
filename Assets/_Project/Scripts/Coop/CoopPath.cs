using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Coop
{
    // The way of a body that somebody else moves. It is shown a little late, between two places that are known for sure, so
    // it walks smoothly although the places come in jumps.
    public sealed class CoopPath
    {
        public const float Delay = 0.15f;
        // farther than anybody runs between two messages: put there, not walked
        const float Jump = 6f;
        // the messages stop: it goes on this long and then stands
        const float Guess = 0.15f;

        struct Point
        {
            public float At, Yaw;
            public Vector3 Place;
        }

        readonly List<Point> points = new List<Point>();

        public Vector3 Place { get; private set; }
        public float Yaw { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool Known => points.Count > 0;
        // where it was at last, without the delay
        public Vector3 Newest => points.Count > 0 ? points[points.Count - 1].Place : Place;

        public void Put(float now, Vector3 place, float yaw)
        {
            if (points.Count > 0 && (points[points.Count - 1].Place - place).sqrMagnitude > Jump * Jump)
                points.Clear();
            // it stood still and said nothing: the way starts now and not at the last message
            else if (points.Count > 0 && now - points[points.Count - 1].At > 0.35f)
            {
                Point stood = points[points.Count - 1];
                stood.At = now - 0.1f;
                points.Clear();
                points.Add(stood);
            }
            points.Add(new Point { At = now, Place = place, Yaw = yaw });
            if (points.Count == 1)
            {
                Place = place;
                Yaw = yaw;
                Velocity = Vector3.zero;
            }
        }

        public void Tick(float now, float step)
        {
            if (points.Count == 0)
                return;
            float show = now - Delay;
            while (points.Count > 2 && points[1].At <= show)
                points.RemoveAt(0);

            Vector3 before = Place;
            Point a = points[0], b = points[points.Count > 1 ? 1 : 0];
            float t = b.At > a.At ? (show - a.At) / (b.At - a.At) : 1f;
            float most = b.At > a.At ? 1f + Guess / (b.At - a.At) : 1f;
            // past the newest place: on in the same direction for a moment, then back to what is known
            if (t > most)
                t = 1f;
            Place = Vector3.LerpUnclamped(a.Place, b.Place, Mathf.Max(0f, t));
            Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, Mathf.Clamp01(t));
            if (step > 0f)
                Velocity = Vector3.Lerp(Velocity, (Place - before) / step, 1f - Mathf.Exp(-step * 14f));
        }
    }
}
