using UnityEngine;

namespace Dustline.Raid
{
    // The models of MineContent and the colors of the mine. Everything else the mechanics share is in QuarryModels.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MineModels
    {
        public static readonly Color Rock = new Color(0.29f, 0.251f, 0.282f), Wood = new Color(0.478f, 0.333f, 0.204f), Iron = new Color(0.361f, 0.376f, 0.4f);
        public static readonly Color Rust = new Color(0.612f, 0.322f, 0.188f), Brass = new Color(0.788f, 0.6f, 0.227f);
        public static readonly Color Lamp = new Color(1f, 0.706f, 0.353f), Crystal = new Color(0.31f, 0.89f, 0.839f), Violet = new Color(0.706f, 0.42f, 1f);
        // the light of the ghost train is not the light of a lamp
        public static readonly Color Ghost = new Color(0.78f, 1f, 0.93f);
        public static readonly Color Dust = new Color(0.44f, 0.38f, 0.36f, 0.7f);

        static MineContent content;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => content = null;

        // A copy without colliders to bump into, or null.
        public static Transform Make(string model, Transform parent, Vector3 at, float yaw)
        {
            if (content == null)
                content = MineContent.Load();
            GameObject prefab = content != null ? content.Get(model) : null;
            if (prefab == null)
                return null;
            Transform made = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), parent).transform;
            made.name = model;
            HazardParts.DropColliders(made);
            foreach (Renderer r in made.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("COL_", System.StringComparison.Ordinal))
                    r.enabled = false;
                r.renderingLayerMask |= NightFill.FillLayer;
            }
            return made;
        }

        public static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }

    // Every sound the mechanics of the mine ask for. All of them exist already, recorded for other maps.
    public static class MineSounds
    {
        public const string Rumble = "rubble_fall", Crack = "rock_crack", Impact = "derail_crash";
        public const string TrainBell = "crossing_bell", TrainRoll = "wagon_roll", TrainStart = "coupling_clank", CrateDrop = "crate_drop";
        public const string Song = "whale_song", CrystalBreak = "tank_crack";
        public const string LampsOut = "power_down", LampsOn = "power_up";
        public const string LiftBell = "gondola_bell", LiftRun = "ropeway_run", LiftDock = "ropeway_dock";

        public static readonly string[] All =
        {
            Rumble, Crack, Impact, TrainBell, TrainRoll, TrainStart, CrateDrop, Song, CrystalBreak, LampsOut, LampsOn, LiftBell, LiftRun, LiftDock
        };
    }
}
