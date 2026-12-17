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
        public static HubInteractable Nearest(Vector3 position, float range)
        {
            HubInteractable best = null;
            float bestDistance = range;
            foreach (HubInteractable candidate in all)
            {
                float distance = candidate.DistanceTo(position);
                if (distance <= bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }
    }
}
