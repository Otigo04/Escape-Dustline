using System.Collections.Generic;

namespace Dustline.Audio
{
    // Picks a random variation but never the one that played last, so a burst never sounds like a machine gun of copies.
    public sealed class NoRepeatPicker
    {
        int last = -1;

        public int Next(int count, System.Random random)
        {
            if (count <= 0)
                return -1;
            if (count == 1)
                return last = 0;

            int pick = random.Next(count - 1);
            if (pick >= last && last >= 0)
                pick++;
            return last = pick;
        }
    }

    // Decides which voice a new sound gets when all are busy. Pure logic, so the tests can drive it.
    public static class VoiceLimiter
    {
        public struct Voice
        {
            public bool Busy;
            public int Priority;
            public float StartTime;
            public int Category;
        }

        // Index of the voice to use, or -1 to drop the new sound.
        // Free voice first. Category full: steal the oldest of that category. All busy: steal the oldest voice with a lower
        // (or equal) priority. A new sound never cuts off something more important.
        public static int Choose(IReadOnlyList<Voice> voices, int priority, int category, int categoryLimit)
        {
            int inCategory = 0, oldestOfCategory = -1;
            for (int i = 0; i < voices.Count; i++)
            {
                if (!voices[i].Busy || voices[i].Category != category)
                    continue;
                inCategory++;
                if (oldestOfCategory < 0 || voices[i].StartTime < voices[oldestOfCategory].StartTime)
                    oldestOfCategory = i;
            }

            if (inCategory >= categoryLimit && oldestOfCategory >= 0)
                return oldestOfCategory;

            for (int i = 0; i < voices.Count; i++)
                if (!voices[i].Busy)
                    return i;

            int best = -1;
            for (int i = 0; i < voices.Count; i++)
            {
                if (voices[i].Priority > priority)
                    continue;
                if (best < 0 || voices[i].Priority < voices[best].Priority ||
                    (voices[i].Priority == voices[best].Priority && voices[i].StartTime < voices[best].StartTime))
                    best = i;
            }

            return best;
        }
    }

    // Stops the same sound from stacking: six shotgun pellets hitting the same wall make one impact, not six.
    public sealed class RateLimiter
    {
        readonly Dictionary<int, float> lastPlayed = new Dictionary<int, float>();

        public bool Allow(int key, float now, float minInterval)
        {
            if (lastPlayed.TryGetValue(key, out float last) && now - last < minInterval)
                return false;
            lastPlayed[key] = now;
            return true;
        }

        public void Clear() => lastPlayed.Clear();
    }

    // Short dip of one category's volume (footsteps duck under gun shots). Pure value with fake time for tests.
    public sealed class Ducker
    {
        float until;
        float depth = 1f;

        public void Trigger(float now, float seconds, float gain)
        {
            depth = now >= until + 0.15f ? gain : System.Math.Min(depth, gain);
            if (now + seconds > until)
                until = now + seconds;
        }

        // 1 = no ducking. Recovers over 0.15 s after the hold.
        public float Gain(float now)
        {
            if (now >= until + 0.15f)
            {
                depth = 1f;
                return 1f;
            }

            if (now <= until)
                return depth;
            float k = (now - until) / 0.15f;
            return depth + (1f - depth) * k;
        }
    }
}
