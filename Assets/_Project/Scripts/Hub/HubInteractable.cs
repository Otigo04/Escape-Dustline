using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // Something in the hub the player can use when standing close: a building, a stall, the raid gate.
    // Registers itself, so the hub can ask which one is nearest.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HubInteractable : MonoBehaviour
    {
        static readonly List<HubInteractable> all = new List<HubInteractable>();

        public static IReadOnlyList<HubInteractable> All => all;

        public HubPlace Place { get; private set; }
        Transform point;

        public static HubInteractable Attach(GameObject target, HubPlace place, Transform interactionPoint)
        {
            var interactable = target.AddComponent<HubInteractable>();
            interactable.Place = place;
            interactable.point = interactionPoint != null ? interactionPoint : target.transform;
            return interactable;
        }

        // The foot of its picture sign (CampSigns): above this object, or wherever SignOffset puts it.
        public Vector3 SignOffset { get; set; } = new Vector3(0f, 2.4f, 0f);
        public Vector3 SignPoint => transform.position + SignOffset;

        // Where the player stands to use it.
        public Vector3 Point => point != null ? point.position : transform.position;

        void OnEnable() => all.Add(this);

        void OnDisable() => all.Remove(this);

        // Flat distance, so the height of the point does not matter.
        public float DistanceTo(Vector3 position)
        {
            Vector3 d = Point - position;
            d.y = 0f;
            return d.magnitude;
        }

        // The usable place closest to the position, or null if none is within range.
        public static HubInteractable Nearest(Vector3 position, float range) => Nearest(position, Vector3.zero, range, null);

        // The place the player means: within range, the one he looks at and stands closest to wins (Score). The one
        // picked before keeps its turn until another is clearly better, so the button does not flicker between two
        // neighbors (a trader in front of his stall, Mara beside the tent).
        public static HubInteractable Nearest(Vector3 position, Vector3 forward, float range, HubInteractable current)
        {
            HubInteractable best = null;
            float bestScore = float.MaxValue;
            foreach (HubInteractable candidate in all)
            {
                if (candidate.DistanceTo(position) > range)
                    continue;

                float score = Score(position, forward, candidate.Point);
                if (candidate == current)
                    score -= Stickiness;
                if (score < bestScore)
                {
                    best = candidate;
                    bestScore = score;
                }
            }

            return best;
        }

        public const float FacingBonus = 1.2f;
        public const float Stickiness = 0.35f;

        // Flat distance, less up to FacingBonus meters when the point lies straight ahead. Lower is better.
        public static float Score(Vector3 position, Vector3 forward, Vector3 point)
        {
            Vector3 d = point - position;
            d.y = 0f;
            forward.y = 0f;
            float distance = d.magnitude;
            if (distance < 0.001f || forward.sqrMagnitude < 0.001f)
                return distance;
            float facing = Mathf.Max(0f, Vector3.Dot(d / distance, forward.normalized));
            return distance - FacingBonus * facing;
        }
    }
}
