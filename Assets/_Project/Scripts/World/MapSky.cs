using Dustline.Raid;
using UnityEngine;

namespace Dustline.World
{
    // The one place where a map may change the sky before DayNightCycle puts it on the sun. Null: the plain sky.
    // The enemies' sight does not read the changed darkness, only lamps and glow do.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MapSky
    {
        public static System.Func<SkyState, SkyState> Modifier;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Modifier = null;

        public static SkyState Apply(SkyState s) => Modifier == null ? s : Modifier(s);
    }
}
