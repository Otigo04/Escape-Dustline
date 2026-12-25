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
        // The weather of the region, over whatever the map does (WeatherDirector). Null: none.
        public static System.Func<SkyState, SkyState> Weather;
        // A map without a sky (the mine) is always this dark, also for the enemies' sight. Null: by the clock.
        public static float? FixedDarkness;
        // how much of the moonlight that keeps shapes readable (NightFill) there is
        public static float Fill = 1f;

        public static float DarknessOf(SkyState s) => FixedDarkness ?? s.Darkness;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Modifier = null;
            Weather = null;
            FixedDarkness = null;
            Fill = 1f;
        }

        public static SkyState Apply(SkyState s)
        {
            if (Modifier != null)
                s = Modifier(s);
            return Weather == null || FixedDarkness != null ? s : Weather(s);
        }
    }
}
