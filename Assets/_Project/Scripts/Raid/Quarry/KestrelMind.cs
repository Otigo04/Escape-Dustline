using UnityEngine;

namespace Dustline.Raid
{
    // The falcons of the quarry without a scene: they sit on the walls, rise when somebody runs below them, circle and look
    // for another perch. One circles over the hidden crate until it is open, and for an event all of them circle over a place.
    public sealed class KestrelMind
    {
        public enum Mood { Sits, Circles, Glides, Guards }

        public struct Bird
        {
            public Mood Mood;
            public Vector3 At;
            // where it looks, and how far it leans into the turn (degrees)
            public float Yaw, Bank;
            // 0 wings folded, 1 spread
            public float Spread;
            public int Perch;
            public Vector3 Center;
            public float Radius, Angle, Until;
        }

        public const float ShyWithin = 10f, ShyHeight = 6f;
        // whoever is faster than this runs: a guard on his round is not, one who is alarmed is
        public const float RunSpeed = 2.2f;
        public const float FlySpeed = 9f;
        const float CircleSpeed = 6.5f, CircleRadius = 6.5f, CircleRise = 7f, CircleFrom = 8f, CircleTo = 15f;
        const float TurnSpeed = 260f;

        readonly Vector3[] perches;
        readonly Bird[] birds;
        readonly System.Random random;
        // the place all of them circle over
        bool gathered;
        // the first bird guards this
        bool guards;
        Vector3 guarded;
        float guardRadius, guardHeight;

        public KestrelMind(int seed, int count, Vector3[] perches)
        {
            this.perches = perches;
            random = new System.Random(seed ^ 0x2F6D);
            birds = new Bird[Mathf.Min(count, perches.Length)];
            for (int i = 0; i < birds.Length; i++)
            {
                birds[i].Perch = -1;
                int perch = FreePerch(new Vector3(0f, -1000f, 0f));
                birds[i].Perch = perch;
                birds[i].At = perches[perch];
                birds[i].Yaw = random.Next(360);
            }
        }

        public int Count => birds.Length;
        public Bird this[int index] => birds[index];
        public bool Guarding => guards;

        // The first bird circles here from now on.
        public void Guard(Vector3 place, float radius, float height)
        {
            guards = true;
            guarded = place;
            guardRadius = radius;
            guardHeight = height;
            birds[0].At = place + new Vector3(radius, height, 0f);
            Circle(0, Mood.Guards, place + Vector3.up * height, radius, float.PositiveInfinity);
        }

        public void Unguard()
        {
            if (!guards)
                return;
            guards = false;
            if (!gathered)
                birds[0].Until = float.NegativeInfinity;
        }

        // All of them, in one ring.
        public void Gather(Vector3 place, float radius, float height)
        {
            gathered = true;
            for (int i = 0; i < birds.Length; i++)
            {
                Circle(i, Mood.Guards, place + Vector3.up * (height + i % 2 * 1.4f), radius, float.PositiveInfinity);
                birds[i].Angle = i * Mathf.PI * 2f / birds.Length;
            }
        }

        public void Scatter(float now)
        {
            if (!gathered)
                return;
            gathered = false;
            for (int i = 0; i < birds.Length; i++)
                birds[i].Until = now + i * 0.8f;
            if (guards)
                Circle(0, Mood.Guards, guarded + Vector3.up * guardHeight, guardRadius, float.PositiveInfinity);
        }

        void Circle(int i, Mood mood, Vector3 center, float radius, float until)
        {
            Vector3 d = birds[i].At - center;
            birds[i].Mood = mood;
            birds[i].Center = center;
            birds[i].Radius = radius;
            birds[i].Angle = Mathf.Atan2(d.z, d.x);
            birds[i].Until = until;
            birds[i].Perch = -1;
        }

        // Somebody runs here (its feet or middle). Returns the first bird that rises because of it, -1 = none.
        public int Scare(Vector3 runner, float now)
        {
            int first = -1;
            for (int i = 0; i < birds.Length; i++)
            {
                if (birds[i].Mood != Mood.Sits)
                    continue;
                Vector3 d = birds[i].At - runner;
                if (d.x * d.x + d.z * d.z > ShyWithin * ShyWithin || Mathf.Abs(d.y) > ShyHeight)
                    continue;
                Circle(i, Mood.Circles, birds[i].At + Vector3.up * CircleRise, CircleRadius, now + Mathf.Lerp(CircleFrom, CircleTo, (float)random.NextDouble()));
                first = first < 0 ? i : first;
            }
            return first;
        }

        // A perch nobody sits on or flies to, not right beside this point.
        int FreePerch(Vector3 away)
        {
            int start = random.Next(perches.Length), any = start;
            for (int n = 0; n < perches.Length; n++)
            {
                int i = (start + n) % perches.Length;
                bool taken = false;
                foreach (Bird bird in birds)
                    taken |= bird.Perch == i;
                if (taken)
                    continue;
                any = i;
                Vector3 d = perches[i] - away;
                if (d.x * d.x + d.z * d.z > ShyWithin * ShyWithin * 2.5f)
                    return i;
            }
            return any;
        }

        public void Tick(float now, float dt, Vector3 player)
        {
            for (int i = 0; i < birds.Length; i++)
            {
                Mood mood = birds[i].Mood;
                birds[i].Spread = Mathf.MoveTowards(birds[i].Spread, mood == Mood.Sits ? 0f : 1f, dt * 5f);
                if (mood == Mood.Sits)
                {
                    birds[i].Bank = Mathf.MoveTowards(birds[i].Bank, 0f, dt * 120f);
                    continue;
                }

                Vector3 to;
                if (mood == Mood.Glides)
                    to = perches[birds[i].Perch];
                else
                {
                    if (now >= birds[i].Until)
                    {
                        birds[i].Perch = FreePerch(player);
                        birds[i].Mood = Mood.Glides;
                        continue;
                    }
                    birds[i].Angle = Mathf.Repeat(birds[i].Angle + CircleSpeed / birds[i].Radius * dt, Mathf.PI * 2f);
                    to = birds[i].Center + new Vector3(Mathf.Cos(birds[i].Angle), 0f, Mathf.Sin(birds[i].Angle)) * birds[i].Radius;
                }

                Vector3 before = birds[i].At;
                float left = (to - before).magnitude;
                // it lands softly
                float speed = mood == Mood.Glides ? Mathf.Min(FlySpeed, 1.5f + left * 1.6f) : FlySpeed;
                birds[i].At = Vector3.MoveTowards(before, to, speed * dt);
                Vector3 step = birds[i].At - before;
                if (step.x * step.x + step.z * step.z > 0.000001f)
                {
                    float yaw = Mathf.MoveTowardsAngle(birds[i].Yaw, Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg, TurnSpeed * dt);
                    float turn = Mathf.DeltaAngle(birds[i].Yaw, yaw);
                    birds[i].Bank = Mathf.MoveTowards(birds[i].Bank, dt > 0f ? Mathf.Clamp(-turn / dt * 0.45f, -40f, 40f) : 0f, dt * 90f);
                    birds[i].Yaw = yaw;
                }
                if (mood == Mood.Glides && left < 0.05f)
                {
                    birds[i].At = to;
                    birds[i].Mood = Mood.Sits;
                }
            }
        }
    }
}
