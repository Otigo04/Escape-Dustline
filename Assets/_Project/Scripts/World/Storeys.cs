using System.Runtime.CompilerServices;
using Dustline.Combat;
using UnityEngine;
using UnityEngine.AI;

[assembly: InternalsVisibleTo("Dustline.Tests.EditMode")]

namespace Dustline.World
{
    // Maps with walkable upper floors. One rule: nothing reaches from one storey to another (sight, shots, blasts, loot,
    // zones), only noise does, at half range. Off until a map registers its storeys (FloorTracker); while it is off every
    // check says "same floor" and every height is the ground at 0, so the flat maps behave as they always did.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Storeys
    {
        public const float Height = 4f;
        // Two points closer in height than this count as one storey: halfway up a stair (2 m) counts for both ends.
        public const float SameWithin = 2.2f;
        // how far the middle of a character stands over its feet, at scale 1
        public const float CentreHeight = 1.1f;
        // The highest storey of a map: 2, unless its FloorTracker says otherwise (Signal Mountain has five levels). Whatever is
        // higher still counts as the highest, as the ropeway of the quarry does.
        public const int UsualMaxFloor = 2;
        public static int MaxFloor { get; private set; } = UsualMaxFloor;

        // from here up the search for the ground starts, and how far down it goes (from a gallery into the hall)
        const float ProbeUp = 0.3f;
        const float ProbeDown = 12f;
        // smaller differences in height are not a slope: the shot stays level
        const float LevelWithin = 0.3f;

        static readonly RaycastHit[] hits = new RaycastHit[16];
        static int registered;

        public static bool Active => registered > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            registered = 0;
            MaxFloor = UsualMaxFloor;
        }

        // Only for FloorTracker and tests.
        internal static void Register(int maxFloor = UsualMaxFloor)
        {
            registered++;
            MaxFloor = maxFloor;
        }

        internal static void Unregister()
        {
            registered = Mathf.Max(0, registered - 1);
            if (registered == 0)
                MaxFloor = UsualMaxFloor;
        }

        public static bool Same(float ya, float yb) => !Active || Mathf.Abs(ya - yb) < SameWithin;

        public static bool Same(Vector3 a, Vector3 b) => Same(a.y, b.y);

        // The same storey for two characters of any size: compares where their feet are.
        public static bool SameFeet(Transform a, Transform b) => !Active || Same(Feet(a), Feet(b));

        // 0 to MaxFloor
        public static int FloorOf(float feetY) => Mathf.Clamp(Mathf.RoundToInt(feetY / Height), 0, MaxFloor);

        // The feet of a character from its middle (transform.position). 0 on flat maps.
        public static float FeetOf(Vector3 centre, float scale = 1f) => Active ? centre.y - CentreHeight * scale : 0f;

        public static float Feet(Transform body) => Active ? FeetOf(body.position, body.lossyScale.y) : 0f;

        // The ground below a point (a character's middle or a spot on the ground), bodies do not count. On flat maps the
        // fallback, so pass the fixed height used so far. Over an open hall it is the floor of the hall.
        public static float GroundAt(Vector3 point, float fallback)
        {
            if (!Active)
                return fallback;

            int count = Physics.RaycastNonAlloc(point + Vector3.up * ProbeUp, Vector3.down, hits, ProbeDown, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            float y = FloorOf(point.y) * Height;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= nearest || hits[i].collider.GetComponentInParent<Health>() != null)
                    continue;
                nearest = hits[i].distance;
                y = hits[i].point.y;
            }

            return y;
        }

        // Leans a flat shot up or down a stair. Pass comparable points for both ends (feet and feet, or middle and
        // middle). Unchanged on flat maps, between storeys, and when both stand about level.
        public static Vector3 Tilt(Vector3 flatDirection, Vector3 origin, Vector3 target)
        {
            if (!Active || !Same(origin, target))
                return flatDirection;
            float rise = target.y - origin.y;
            if (Mathf.Abs(rise) < LevelWithin)
                return flatDirection;
            Vector3 flat = new Vector3(flatDirection.x, 0f, flatDirection.z);
            if (flat.sqrMagnitude < 0.0001f)
                return flatDirection;
            float run = new Vector2(target.x - origin.x, target.z - origin.z).magnitude;
            float slope = Mathf.Clamp(rise / Mathf.Max(0.5f, run), -1f, 1f);
            return (flat.normalized + Vector3.up * slope).normalized;
        }

        // Downward speed of a walking character that stands on the ground. On maps with stairs enough to stay on a stair on
        // the way down (else it hops from step to step), on flat maps the small constant pull.
        public static float GroundPull(Vector3 horizontal) => Active ? -1f - new Vector2(horizontal.x, horizontal.z).magnitude : -1f;

        // The nearest NavMesh point on the storey of these feet. On flat maps plain NavMesh.SamplePosition from the centre.
        public static bool Sample(Vector3 centre, float feet, float radius, out Vector3 point)
        {
            Vector3 from = centre;
            if (Active)
                from.y = feet;
            if (!NavMesh.SamplePosition(from, out NavMeshHit hit, radius, NavMesh.AllAreas) || !Same(hit.position.y, from.y))
            {
                point = centre;
                return false;
            }

            point = hit.position;
            return true;
        }
    }
}
