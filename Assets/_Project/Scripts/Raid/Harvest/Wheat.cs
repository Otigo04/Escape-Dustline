using UnityEngine;

namespace Dustline.Raid
{
    // The living crop of Harvest Fields: where it stands, who it hides, cutting and burning it. Safe to call anywhere:
    // on every other map nothing happens and nothing is tall.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Wheat
    {
        // A piece was cut or burned down: middle and radius.
        public static event System.Action<Vector3, float> Fell;

        public static bool Active => false;

        // Uncut crop at this point, high enough to hide in.
        public static bool IsTall(Vector3 point) => false;

        // Share of the circle that is still uncut, 0..1.
        public static float Cover(Vector3 center, float radius) => 0f;

        public static void Cut(Vector3 center, float radius) => Fell?.Invoke(center, 0f);

        public static void CutStrip(Vector3 from, Vector3 to, float width) { }

        // Sets it on fire; the fire spreads with the wind by itself.
        public static void Ignite(Vector3 center, float radius) { }

        // A moving dent, as if somebody hidden walked there (the Reaper's trail). Call every frame.
        public static void Wake(Vector3 at, float radius) { }
    }
}
