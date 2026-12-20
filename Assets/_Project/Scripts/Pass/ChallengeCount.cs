using System;

namespace Dustline.Pass
{
    // How one progress event counts for one open task. Shared by the season pass challenges and the daily and weekly
    // orders (Dustline.Orders), so both read the same data the same way.
    public static class ChallengeCount
    {
        // Counts the event for the task. streak = extractions in a row without dying, after this event.
        // Returns true if the task changed. A task that reaches its count is done and stops counting.
        public static bool Apply(PassChallenge c, PassTask t, ProgressEvent e, int streak)
        {
            if (c == null || t == null || t.done)
                return false;

            if (c.@event == "raid_extract_streak" && e.Name == "raid_extract")
                t.count = Math.Max(t.count, streak);
            else if (Matches(c, e))
                t.count += c.@event == "raid_extract_value" ? 1 : e.Count;
            else
                return false;

            if (t.count >= c.count)
            {
                t.count = c.count;
                t.done = true;
            }
            return true;
        }

        public static bool Matches(PassChallenge c, ProgressEvent e)
        {
            if (c.@event != e.Name || e.Count <= 0)
                return false;
            if (c.@event == "handin_tag" && !e.HasTag(c.tag))
                return false;
            if (c.@event == "handin_cat" && !e.HasTag(c.cat))
                return false;
            if (c.@event == "raid_extract_value" && e.Value < c.minLoot)
                return false;
            return true;
        }
    }
}
