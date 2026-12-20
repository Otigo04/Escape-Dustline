using UnityEngine;

namespace Dustline.Cheats
{
    // Switches of the cheat menu that the game code asks for (one line each in PlayerWeapon, PlayerController, Health).
    // Only the cheat menu sets them, and it exists only in the editor and in development builds, so in a release build
    // every switch stays off.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheatFlags
    {
        // True where cheats may run at all: the editor and development builds.
        public static bool Allowed => Application.isEditor || Debug.isDebugBuild;

        public static bool GodMode;
        public static bool InfiniteAmmo;
        public static bool NoReload;
        public static bool InfiniteGrenades;
        public static bool OneHitKill;

        // Factor on the player's walking speed (1 = normal).
        public static float SpeedMultiplier = 1f;

        public static float Speed => SpeedMultiplier > 0f ? SpeedMultiplier : 1f;

        // Damage a player hit deals to an enemy with one-hit-kill on.
        public static float PlayerDamage(float amount, Dustline.Combat.Team source, Dustline.Combat.Team target) =>
            OneHitKill && source == Dustline.Combat.Team.Player && target != Dustline.Combat.Team.Player ? 1e9f : amount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll()
        {
            GodMode = false;
            InfiniteAmmo = false;
            NoReload = false;
            InfiniteGrenades = false;
            OneHitKill = false;
            SpeedMultiplier = 1f;
        }
    }
}
