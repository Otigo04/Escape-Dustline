using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // All lamps of the depot at once, for the train without a number. Signals are no lamps, they keep working.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DepotLamps
    {
        static readonly List<Renderer> lamps = new List<Renderer>();
        static readonly List<Light> lights = new List<Light>();

        public static bool Dark { get; private set; }
        // fires with true when they go out; for lights that others switch on themselves
        public static event System.Action<bool> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            lamps.Clear();
            lights.Clear();
            Dark = false;
            Changed = null;
        }

        public static void Set(bool dark)
        {
            if (Dark == dark)
                return;
            Dark = dark;
            if (dark)
                Find();
            foreach (Renderer lamp in lamps)
                if (lamp != null)
                    lamp.forceRenderingOff = dark;
            foreach (Light light in lights)
                if (light != null)
                    light.enabled = !dark;
            if (!dark)
            {
                lamps.Clear();
                lights.Clear();
            }
            Changed?.Invoke(dark);
        }

        static void Find()
        {
            foreach (Transform t in DepotParts.All("Light"))
                if (!DepotParts.Is(t, "Light_Red") && !DepotParts.Is(t, "Light_Green") && !DepotParts.Is(t, "Light_Gate"))
                    lamps.AddRange(t.GetComponentsInChildren<Renderer>(true));
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (light.enabled && light.type != LightType.Directional)
                    lights.Add(light);
        }

        // The raid is over, the scene goes: nothing to switch on again.
        public static void Forget()
        {
            lamps.Clear();
            lights.Clear();
            Dark = false;
        }
    }
}
