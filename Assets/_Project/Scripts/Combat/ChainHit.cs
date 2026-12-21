using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // Lightning that jumps from the body it hit to the nearest ones around it (Storm Coil).
    public static class ChainHit
    {
        // Fills result with up to count bodies within range of from, nearest first: never the first body, never one twice,
        // never a dead one or one on another storey. The caller passes only bodies the shot may hurt.
        public static int Pick(Vector3 from, IReadOnlyList<Health> all, Health first, int count, float range, List<Health> result)
        {
            result.Clear();
            while (result.Count < count)
            {
                Health best = null;
                float bestDistance = range * range;
                for (int i = 0; i < all.Count; i++)
                {
                    Health other = all[i];
                    if (other == null || other == first || other.IsDead || result.Contains(other))
                        continue;

                    Vector3 at = other.transform.position;
                    if (!Storeys.Same(from, at))
                        continue;
                    at -= from;
                    at.y = 0f;
                    float distance = at.sqrMagnitude;
                    if (distance <= bestDistance && (best == null || distance < bestDistance))
                    {
                        best = other;
                        bestDistance = distance;
                    }
                }

                if (best == null)
                    break;
                result.Add(best);
            }

            return result.Count;
        }
    }
}
