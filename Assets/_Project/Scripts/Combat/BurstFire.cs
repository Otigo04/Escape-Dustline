namespace Dustline.Combat
{
    // The rounds that follow the first one of a trigger pull (burst rifles). Only the timing; the weapon does the shooting.
    public sealed class BurstFire
    {
        int left;
        float interval, next;

        // Rounds are still to come.
        public bool Active => left > 0;

        // The first round of a burst has been fired. A count of 1 is an ordinary shot, nothing follows.
        public void Begin(int count, float seconds, float now)
        {
            left = count - 1;
            interval = seconds;
            next = now + seconds;
        }

        // True if the next round is due now, at most one per call.
        public bool Next(float now)
        {
            if (left <= 0 || now < next)
                return false;
            left--;
            next += interval;
            return true;
        }

        public void Cancel() => left = 0;
    }
}
