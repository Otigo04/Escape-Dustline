using UnityEngine;

namespace Dustline.Raid
{
    // The power of the Industrial Zone. Off for a minute during a blackout: lamps, conveyors and the transformer yard
    // stop, the vault opens and enemies see less. Whoever depends on it listens to Changed.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PowerGrid
    {
        public const float BlackoutSight = 0.65f;

        public static bool On { get; private set; } = true;
        public static event System.Action<bool> Changed;

        public static float Sight => On ? 1f : BlackoutSight;

        public static void Set(bool on)
        {
            if (On == on)
                return;
            On = on;
            Changed?.Invoke(on);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            On = true;
            Changed = null;
        }
    }
}
