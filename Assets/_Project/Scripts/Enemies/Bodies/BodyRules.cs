using System.Collections.Generic;
using Dustline.Combat;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // How somebody notices a dead comrade, and where his squad looks afterwards. Plain C#, used by BodyWatch.
    public static class BodyRules
    {
        // half of the angle an enemy looks at; right at his feet he notices a body wherever he looks
        public const float HalfView = 100f;
        public const float AtFeet = 2.5f;
        // how far the squad goes in the direction the shot came from, and round the body when nobody knows it
        public const float TowardsShot = 12f, AroundBody = 8f;
        const float Fan = 32f;

        // Near enough, in front of him and on his storey. What stands in between is asked separately, it costs a ray.
        public static bool InView(Vector3 eye, Vector3 forward, Vector3 body, float sight)
        {
            Vector3 to = body - eye;
            if (!Storeys.Same(eye, body))
                return false;
            to.y = forward.y = 0f;
            float distance = to.sqrMagnitude;
            if (distance > sight * sight)
                return false;
            return distance <= AtFeet * AtFeet || Vector3.Angle(forward, to) <= HalfView;
        }

        // Where one of the squad looks after the body: spread out towards the shot, never further than the shot came from.
        // Without a direction everybody takes another side.
        public static Vector3 Further(Vector3 body, Vector3? shotFrom, int index, int count)
        {
            Vector3 way = shotFrom.HasValue ? shotFrom.Value - body : Vector3.zero;
            way.y = 0f;
            float far = way.magnitude;
            if (far < 1f)
                return body + Quaternion.Euler(0f, index * 360f / Mathf.Max(1, count) + 45f, 0f) * Vector3.forward * AroundBody;
            float side = (index - (count - 1) * 0.5f) * Fan;
            return body + Quaternion.Euler(0f, side, 0f) * (way / far) * Mathf.Min(TowardsShot, far * 0.75f);
        }
    }

    // The bodies of a raid and which squads know them. A body tells a squad something only once. Holds the newest Most.
    public sealed class BodyLedger
    {
        public const int Most = 48;

        // Is the line from the eye to the body free?
        public delegate bool Line(Vector3 eye, Vector3 body);

        public sealed class Body
        {
            public Vector3 At;
            public Vector3? ShotFrom;
            public Faction Side;
            internal readonly List<object> Known = new List<object>(4);
        }

        readonly List<Body> bodies = new List<Body>(Most);

        public int Count => bodies.Count;

        public Body Add(Vector3 at, Faction side, Vector3? shotFrom)
        {
            if (bodies.Count >= Most)
                bodies.RemoveAt(0);
            var body = new Body { At = at, Side = side, ShotFrom = shotFrom };
            bodies.Add(body);
            return body;
        }

        public bool Knows(object squad, Body body) => body.Known.Contains(squad);

        // The first body of his own side that he sees and his squad does not know yet; from then on the squad knows it.
        // Asks for at most maxLines lines, the rest has to wait for the next look.
        public Body Look(object squad, Faction side, Vector3 eye, Vector3 forward, float sight, Line free, ref int maxLines)
        {
            for (int i = bodies.Count - 1; i >= 0 && maxLines > 0; i--)
            {
                Body body = bodies[i];
                if (body.Side != side || !BodyRules.InView(eye, forward, body.At, sight) || body.Known.Contains(squad))
                    continue;
                maxLines--;
                if (free != null && !free(eye, body.At))
                    continue;
                body.Known.Add(squad);
                return body;
            }
            return null;
        }
    }
}
