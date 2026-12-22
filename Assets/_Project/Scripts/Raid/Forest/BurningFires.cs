using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The campfires that burn in Blackpine Forest. Wolves keep away from them. Empty on every other map.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BurningFires
    {
        static readonly List<Vector3> fires = new List<Vector3>();
        public static IReadOnlyList<Vector3> All => fires;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => fires.Clear();

        public static void Add(Vector3 at) => fires.Add(at);

        public static bool Near(Vector3 p, float radius)
        {
            for (int i = 0; i < fires.Count; i++)
            {
                float dx = fires[i].x - p.x, dz = fires[i].z - p.z;
                if (dx * dx + dz * dz <= radius * radius)
                    return true;
            }
            return false;
        }
    }
}
