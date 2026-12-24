using UnityEngine;

namespace Dustline.Raid
{
    // How the small animals of a map walk, without Unity objects: which leg is where in a step, and how they take a corner.
    public static class AnimalGait
    {
        // legs in the order front left, front right, back left, back right; a hen has the first two
        public const int Legs = 4;

        // Turn of a leg around the hip in degrees. phase counts whole steps; the legs across from each other go together,
        // as cats and dogs do at a walk or a trot, the two of a hen take turns.
        public static float Swing(int leg, float phase, float reach)
        {
            bool first = leg == 0 || leg == 3;
            return Mathf.Sin((phase + (first ? 0f : 0.5f)) * Mathf.PI * 2f) * reach;
        }

        // Steps per meter: a leg of this length swinging by reach degrees to both sides covers twice its throw with each step.
        public static float StepsPerMeter(float legLength, float reach) =>
            1f / Mathf.Max(0.05f, 4f * legLength * Mathf.Sin(reach * Mathf.Deg2Rad));

        // The body goes down a little whenever the legs are spread.
        public static float Dip(float phase, float legLength, float reach) =>
            -legLength * (1f - Mathf.Cos(Swing(0, phase, reach) * Mathf.Deg2Rad));

        // One moment of walking: it turns at most turnSpeed degrees a second towards the goal and goes where it looks, slower
        // the more it still has to turn, so its way bends instead of having corners.
        public static void Walk(ref Vector3 at, ref float yaw, ref float speed, Vector3 goal, float topSpeed, float turnSpeed, float dt)
        {
            Vector3 way = goal - at;
            way.y = 0f;
            float wanted = way.sqrMagnitude > 1e-6f ? Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg : yaw;
            yaw = Mathf.MoveTowardsAngle(yaw, wanted, turnSpeed * dt);
            float off = Mathf.Abs(Mathf.DeltaAngle(yaw, wanted));
            // close by it must slow down, or it circles around the goal
            float near = Mathf.Clamp01(way.magnitude / 0.8f);
            float aim = topSpeed * Mathf.Clamp01(1.15f - off / 75f) * Mathf.Lerp(0.35f, 1f, near);
            speed = Mathf.MoveTowards(speed, aim, topSpeed * 3f * dt);
            float r = yaw * Mathf.Deg2Rad;
            at += new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r)) * Mathf.Min(speed * dt, way.magnitude);
        }
    }
}
