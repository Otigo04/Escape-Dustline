using UnityEngine;

namespace Dustline.Raid
{
    // The haul road as one line with soft bends, for the runaway truck. Heights come from the ground (QuarryPlan).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TruckCourse
    {
        public const float Speed = 11f, WarnSeconds = 5f;
        // half the length and width of the truck, and how far beyond the wheels it still hits
        public const float HalfLength = 4.5f, HalfWidth = 2.5f, Reach = 0.35f;
        const float Soft = 3f;

        static readonly float[] starts = Starts();
        public static readonly float Length = starts[starts.Length - 1];
        public static float Seconds => WarnSeconds + Length / Speed;

        static float[] Starts()
        {
            Vector3[] line = QuarryLayout.HaulRoad;
            var at = new float[line.Length];
            for (int i = 1; i < at.Length; i++)
                at[i] = at[i - 1] + Flat(line[i] - line[i - 1]).magnitude;
            return at;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static Vector3 Raw(float s)
        {
            Vector3[] line = QuarryLayout.HaulRoad;
            int i = 1;
            while (i < line.Length - 1 && s > starts[i])
                i++;
            return Flat(line[i - 1] + (line[i] - line[i - 1]) * ((s - starts[i - 1]) / (starts[i] - starts[i - 1])));
        }

        // on the ground
        public static Vector3 Point(float s)
        {
            Vector3 p = (Raw(s - Soft) + Raw(s - Soft * 0.5f) + Raw(s) + Raw(s + Soft * 0.5f) + Raw(s + Soft)) * 0.2f;
            p.y = QuarryPlan.GroundAt(p.x, p.z);
            return p;
        }

        public static Vector3 Way(float s) => Flat(Point(s + 0.5f) - Point(s - 0.5f)).normalized;

        // Under the wheels or before the grille of a truck whose middle is here? On its own storey only.
        public static bool Hits(Vector3 truck, Vector3 way, Vector3 body, float feet)
        {
            Vector3 d = body - truck;
            float ahead = d.x * way.x + d.z * way.z, side = d.x * way.z - d.z * way.x;
            return ahead < HalfLength + 0.6f && ahead > -HalfLength && Mathf.Abs(side) < HalfWidth + Reach && Mathf.Abs(feet - truck.y) < World.Storeys.SameWithin;
        }
    }
}
