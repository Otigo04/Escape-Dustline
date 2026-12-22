using UnityEngine;

namespace Dustline.Raid
{
    // The rope of the ore buckets as one line with soft bends, asked by the meters from the top.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RopewayCourse
    {
        const float Soft = 4f;
        static readonly float[] starts = Starts();
        public static readonly float Length = starts[starts.Length - 1];

        static float[] Starts()
        {
            Vector3[] line = QuarryPlan.Ropeway;
            var at = new float[line.Length];
            for (int i = 1; i < at.Length; i++)
                at[i] = at[i - 1] + (line[i] - line[i - 1]).magnitude;
            return at;
        }

        static Vector3 Raw(float s)
        {
            Vector3[] line = QuarryPlan.Ropeway;
            int i = 1;
            while (i < line.Length - 1 && s > starts[i])
                i++;
            return Vector3.Lerp(line[i - 1], line[i], (s - starts[i - 1]) / (starts[i] - starts[i - 1]));
        }

        public static Vector3 Point(float s)
        {
            s = Mathf.Clamp(s, 0f, Length);
            // no softening at the ends: they stay where they are
            float soft = Mathf.Min(Soft, Mathf.Min(s, Length - s));
            return (Raw(s - soft) + Raw(s - soft * 0.5f) + Raw(s) + Raw(s + soft * 0.5f) + Raw(s + soft)) * 0.2f;
        }

        // flat
        public static Vector3 Way(float s)
        {
            Vector3 d = Point(s + 0.6f) - Point(s - 0.6f);
            d.y = 0f;
            return d.normalized;
        }
    }

    public enum BucketPhase { Docked, Down, Unloading, Below, Up, Above }

    // Four buckets go round and round. One leaves the top every 9 s, stands there before for whoever wants to get in, runs
    // down with 7 m/s, stops for a moment and comes back up empty, beside and above the way down.
    public static class RopewayLoop
    {
        public const float Every = 9f, Speed = 7f;
        public const int Buckets = 4;
        public const float Round = Every * Buckets;
        public const float DockSeconds = 3.6f, UnloadSeconds = 1f, TurnSeconds = 1.4f;
        const float RampSeconds = 1.6f;
        // the way back beside the way down
        const float ReturnSide = 2.8f, ReturnRise = 3f;

        public static float DownSeconds => RopewayCourse.Length / Speed + RampSeconds;
        static float UpSeconds => Round - DockSeconds - DownSeconds - UnloadSeconds - 2f * TurnSeconds;

        // Meters after t seconds: starts and stops softly.
        static float Run(float t, float seconds)
        {
            float speed = RopewayCourse.Length / (seconds - RampSeconds);
            t = Mathf.Clamp(t, 0f, seconds);
            if (t < RampSeconds)
                return speed * t * t / (2f * RampSeconds);
            if (t > seconds - RampSeconds)
                return RopewayCourse.Length - speed * (seconds - t) * (seconds - t) / (2f * RampSeconds);
            return speed * (t - RampSeconds * 0.5f);
        }

        // time: seconds since this bucket came to its stop at the top (any number of rounds). way: where it looks, flat.
        public static BucketPhase At(float time, out Vector3 position, out Vector3 way, out float along)
        {
            float t = Mathf.Repeat(time, Round);
            BucketPhase phase;
            float back = 0f;
            if (t < DockSeconds)
            {
                phase = BucketPhase.Docked;
                along = 0f;
            }
            else if ((t -= DockSeconds) < DownSeconds)
            {
                phase = BucketPhase.Down;
                along = Run(t, DownSeconds);
            }
            else if ((t -= DownSeconds) < UnloadSeconds)
            {
                phase = BucketPhase.Unloading;
                along = RopewayCourse.Length;
            }
            else if ((t -= UnloadSeconds) < TurnSeconds)
            {
                phase = BucketPhase.Below;
                along = RopewayCourse.Length;
                back = t / TurnSeconds;
            }
            else if ((t -= TurnSeconds) < UpSeconds)
            {
                phase = BucketPhase.Up;
                along = RopewayCourse.Length - Run(t, UpSeconds);
                back = 1f;
            }
            else
            {
                phase = BucketPhase.Above;
                along = 0f;
                back = 1f - Mathf.Clamp01((t - UpSeconds) / TurnSeconds);
            }
            way = RopewayCourse.Way(along);
            position = RopewayCourse.Point(along) + Aside(way) * Mathf.SmoothStep(0f, 1f, back);
            return phase;
        }

        // to the left of the way down: away from the camera, so an empty bucket never covers the rider
        public static Vector3 Aside(Vector3 way) => new Vector3(-way.z, 0f, way.x) * ReturnSide + Vector3.up * ReturnRise;

        // One gets in while it stands, and in its first meter.
        public static bool CanBoard(BucketPhase phase, float along) => phase == BucketPhase.Docked || phase == BucketPhase.Down && along < 1f;
    }
}
