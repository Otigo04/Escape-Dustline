using UnityEngine;

namespace Dustline.Raid
{
    // The rails of the mine (MinePlan.Rails) as one line with soft bends, for the ghost train and whoever lays the track.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GhostCourse
    {
        public const float Speed = 7.5f, WarnSeconds = 5f;
        // the red lane before the loco: 3.6 s of it
        public const float LaneAhead = 27f;
        public const int Cars = 5;
        public const float LocoHalf = 1.5f, CartHalf = 1f, HalfWidth = 0.7f, Gap = 0.35f;
        // how far beside the wheels it still hits, about the shoulder of a body
        public const float Reach = 0.35f;
        const float Soft = 2f;

        static readonly float[] starts = Starts();
        public static readonly float Length = starts[starts.Length - 1];
        // until the last cart is through
        public static float Seconds => WarnSeconds + (Length - Offset(Cars - 1)) / Speed;

        static float[] Starts()
        {
            var at = new float[MinePlan.Rails.Length];
            for (int i = 1; i < at.Length; i++)
                at[i] = at[i - 1] + Vector2.Distance(MinePlan.Rails[i - 1], MinePlan.Rails[i]);
            return at;
        }

        static Vector2 Raw(float s)
        {
            Vector2[] line = MinePlan.Rails;
            int i = 1;
            while (i < line.Length - 1 && s > starts[i])
                i++;
            return line[i - 1] + (line[i] - line[i - 1]) * ((s - starts[i - 1]) / (starts[i] - starts[i - 1]));
        }

        // on the ground; before the start and beyond the end it goes on straight
        public static Vector3 Point(float s)
        {
            Vector2 p = (Raw(s - Soft) + Raw(s - Soft * 0.5f) + Raw(s) + Raw(s + Soft * 0.5f) + Raw(s + Soft)) * 0.2f;
            return new Vector3(p.x, 0f, p.y);
        }

        public static Vector3 Way(float s) => (Point(s + 0.5f) - Point(s - 0.5f)).normalized;

        public static float HalfOf(int car) => car == 0 ? LocoHalf : CartHalf;

        // How far the middle of a car is behind the middle of the loco, 0 or negative.
        public static float Offset(int car) => car == 0 ? 0f : -(LocoHalf + Gap + CartHalf + (car - 1) * (2f * CartHalf + Gap));

        // Where the loco is this long after the event began.
        public static float At(float seconds) => (seconds - WarnSeconds) * Speed;

        // How long before the train the red lane lies here, in seconds.
        public static float WarningAt(float s) => Mathf.Min(WarnSeconds + (s - LocoHalf) / Speed, LaneAhead / Speed);

        public static bool Hits(Vector3 middle, Vector3 way, float half, Vector3 body)
        {
            float dx = body.x - middle.x, dz = body.z - middle.z;
            return Mathf.Abs(dx * way.x + dz * way.z) < half + Reach && Mathf.Abs(dx * way.z - dz * way.x) < HalfWidth + Reach;
        }

        // Flat distance from the middle of the track.
        public static float Beside(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = float.PositiveInfinity;
            for (int i = 1; i < MinePlan.Rails.Length; i++)
            {
                Vector2 a = MinePlan.Rails[i - 1], way = MinePlan.Rails[i] - a;
                best = Mathf.Min(best, Vector2.Distance(p, a + way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude)));
            }
            return best;
        }

        // The last cart loses its crate here, beside the track on its more open side.
        public const float DropBefore = 5f, DropAside = 2.4f;

        public static Vector3 Drop()
        {
            float s = Length - DropBefore;
            Vector3 at = Point(s), way = Way(s), right = new Vector3(way.z, 0f, -way.x) * DropAside;
            return MinePlan.Depth(at.x + right.x, at.z + right.z) >= MinePlan.Depth(at.x - right.x, at.z - right.z) ? at + right : at - right;
        }
    }
}
