using UnityEngine;

namespace Dustline.Hub
{
    // Walks the player to a place that was tapped in the world (Mara, a stall, a building): straight at its point,
    // as if the stick were pushed that way. Stops when close enough, or when a wall keeps the player from getting closer.
    public class HubWalkTo
    {
        // Close enough to use it (the interact range is 3.1 m; closer, so the character really stands at it).
        public const float ArriveDistance = 1.6f;
        // No progress of at least this much within StuckSeconds: something is in the way.
        public const float MinProgress = 0.2f;
        public const float StuckSeconds = 0.8f;
        public const float GiveUpSeconds = 12f;

        public enum Step
        {
            Idle,
            Walking,
            Arrived,
            Stuck
        }

        Vector3 goal;
        float best;
        float sinceProgress;
        float elapsed;

        public HubInteractable Target { get; private set; }

        public bool Active => Target != null;

        public void Begin(HubInteractable target, Vector3 goalPoint, Vector3 from)
        {
            Target = target;
            goal = goalPoint;
            best = FlatDistance(from, goal);
            sinceProgress = 0f;
            elapsed = 0f;
        }

        public void Cancel() => Target = null;

        // One frame: the stick input that walks the player towards the goal, and whether the walk is over.
        public Step Tick(Vector3 position, Vector3 cameraForward, float deltaTime, out Vector2 input)
        {
            input = Vector2.zero;
            if (Target == null)
                return Step.Idle;

            float distance = FlatDistance(position, goal);
            if (distance <= ArriveDistance)
                return Step.Arrived;

            elapsed += deltaTime;
            if (distance < best - MinProgress)
            {
                best = distance;
                sinceProgress = 0f;
            }
            else
            {
                sinceProgress += deltaTime;
            }

            if (sinceProgress >= StuckSeconds || elapsed >= GiveUpSeconds)
                return Step.Stuck;

            input = InputToward(position, goal, cameraForward);
            return Step.Walking;
        }

        // The stick direction (x right, y forward on screen) that moves from one point to another, for a camera looking
        // along cameraForward. Same mapping as PlayerController: forward = camera forward flattened, right = up x forward.
        public static Vector2 InputToward(Vector3 from, Vector3 to, Vector3 cameraForward)
        {
            Vector3 d = to - from;
            d.y = 0f;
            Vector3 forward = Vector3.ProjectOnPlane(cameraForward, Vector3.up);
            if (d.sqrMagnitude < 1e-6f || forward.sqrMagnitude < 1e-6f)
                return Vector2.zero;

            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            d.Normalize();
            return new Vector2(Vector3.Dot(d, right), Vector3.Dot(d, forward));
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
