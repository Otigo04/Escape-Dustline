using UnityEngine;

namespace Dustline.Raid
{
    // Where a beam is on the ground: along its path and back again, with a short rest at both ends. No scene.
    public sealed class BeamSweep
    {
        public const float Rest = 1.2f;
        const float Soft = 1f;

        readonly Vector2[] path;
        readonly float[] starts;
        readonly SoftRun run;

        public float Length { get; }
        // there and back
        public float Period => 2f * (run.Seconds + Rest);

        public BeamSweep(Vector2[] path, float speed = CheckpointPlan.BeamSpeed)
        {
            this.path = path;
            starts = new float[path.Length];
            for (int i = 1; i < path.Length; i++)
                starts[i] = starts[i - 1] + (path[i] - path[i - 1]).magnitude;
            Length = starts[path.Length - 1];
            run = new SoftRun(Length, speed, Soft, Soft);
        }

        public Vector2 At(float time)
        {
            float t = Mathf.Repeat(time, Period), half = Period * 0.5f;
            float along = t < half ? run.Along(t) : Length - run.Along(t - half);
            int leg = 0;
            while (leg < path.Length - 2 && along >= starts[leg + 1])
                leg++;
            return Vector2.Lerp(path[leg], path[leg + 1], (along - starts[leg]) / (starts[leg + 1] - starts[leg]));
        }
    }

    public static class SearchlightRules
    {
        // Is somebody with his feet here in the light on the ground? Only down there: the wall walk is above it.
        public static bool InSpot(Vector2 spot, Vector3 body, float feet)
        {
            float x = body.x - spot.x, z = body.z - spot.y;
            return feet < 1.5f && x * x + z * z <= CheckpointPlan.BeamRadius * CheckpointPlan.BeamRadius;
        }

        // Is he inside the building that carries the lamp, the tower or the wall, below its top?
        public static bool IsBelow(bool tower, Vector3 at, float feet)
        {
            if (feet > CheckpointPlan.WalkLevel - 0.6f)
                return false;
            if (!tower)
                return CheckpointPlan.Wall.Contains(new Vector2(at.x, at.z));
            float x = at.x - CheckpointPlan.Eye.x, z = at.z - CheckpointPlan.Eye.z;
            return x * x + z * z < CheckpointPlan.EyeRadius * CheckpointPlan.EyeRadius;
        }

        // Is there a roof over this place, whatever its model has for colliders?
        public static bool UnderRoof(Vector3 at)
        {
            var p = new Vector2(at.x, at.z);
            Vector2 eye = new Vector2(CheckpointPlan.Eye.x, CheckpointPlan.Eye.z);
            return CheckpointPlan.Wall.Contains(p) || CheckpointPlan.Canopy.Contains(p) || CheckpointPlan.CustomsHall.Contains(p) || BeamRoofs.Covers(p.x, p.y) ||
                   (p - eye).sqrMagnitude < CheckpointPlan.EyeRadius * CheckpointPlan.EyeRadius;
        }
    }

    // How much of him they have seen: fills up in the light, runs empty outside of it.
    public sealed class SpotMeter
    {
        const float Forget = 1.3f;
        float seen;

        public float Share => Mathf.Clamp01(seen / CheckpointPlan.SpottedAfter);

        // True in the moment he is found out.
        public bool Tick(float dt, bool lit)
        {
            seen = lit ? seen + dt : Mathf.Max(0f, seen - dt * Forget);
            if (seen < CheckpointPlan.SpottedAfter)
                return false;
            seen = 0f;
            return true;
        }

        public void Clear() => seen = 0f;
    }
}
