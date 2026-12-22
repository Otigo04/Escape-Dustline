using UnityEngine;

namespace Dustline.Raid
{
    // The toboggan run as one line with soft bends, asked by the meters from its start.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SledCourse
    {
        static readonly float[] starts = Starts();
        public static readonly float Length = starts[starts.Length - 1];
        const float Soft = 2.2f;

        static float[] Starts()
        {
            var at = new float[ForestPlan.SledRun.Length];
            for (int i = 1; i < at.Length; i++)
                at[i] = at[i - 1] + (ForestPlan.SledRun[i] - ForestPlan.SledRun[i - 1]).magnitude;
            return at;
        }

        static Vector2 Raw(float s)
        {
            Vector2[] run = ForestPlan.SledRun;
            int i = 1;
            while (i < run.Length - 1 && s > starts[i])
                i++;
            // before the start and after the end it goes straight on, so the ends stay where they are
            return run[i - 1] + (run[i] - run[i - 1]) * ((s - starts[i - 1]) / (starts[i] - starts[i - 1]));
        }

        public static Vector2 Point(float s) => (Raw(s - Soft) + Raw(s - Soft * 0.5f) + Raw(s) + Raw(s + Soft * 0.5f) + Raw(s + Soft)) * 0.2f;

        public static Vector2 Way(float s) => (Point(s + 0.5f) - Point(s - 0.5f)).normalized;
    }

    // One ride, as plain numbers: how far, how fast, how far to the side. The stick steers across and brakes.
    public struct SledMotion
    {
        public const float Fastest = 13f, SteerSpeed = 3.6f;
        // what is left of the run beside the sled and whoever sits on it
        public const float SideMost = ForestPlan.SledWidth * 0.5f - 0.75f;
        const float Gain = 4.5f, Brake = 9f, RollOut = 5f, Crawl = 1f;

        public float At, Side, Speed;
        // stands, because the rider brakes
        public float Stopped;

        public bool AtEnd => At >= SledCourse.Length - 0.2f;

        public Vector2 Position
        {
            get
            {
                Vector2 way = SledCourse.Way(At);
                return SledCourse.Point(At) + new Vector2(way.y, -way.x) * Side;
            }
        }

        // along: stick with (1) or against (-1) the run, across: to its right.
        public void Tick(float along, float across, float dt)
        {
            float left = Mathf.Max(0f, SledCourse.Length - At);
            bool brakes = along < -0.35f;
            // it rolls out before the end by itself
            float most = Mathf.Min(Fastest, Mathf.Max(Crawl, Mathf.Sqrt(2f * RollOut * left)));
            Speed = brakes ? Mathf.MoveTowards(Speed, 0f, Brake * dt) : Speed + Gain * dt;
            Speed = Mathf.Min(Speed, most);
            At = Mathf.Min(SledCourse.Length, At + Speed * dt);
            Side = Mathf.Clamp(Side + across * SteerSpeed * Mathf.Clamp01(Speed / 3f) * dt, -SideMost, SideMost);
            Stopped = brakes && Speed <= 0.05f ? Stopped + dt : 0f;
        }

        // Nobody on it any more: it slides on and stops.
        public void Slide(float dt)
        {
            Speed = Mathf.MoveTowards(Speed, 0f, RollOut * dt);
            At = Mathf.Min(SledCourse.Length, At + Speed * dt);
        }
    }
}
