using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    // The lamps around the arena of the Poacher ("Light_*" of the models, and real lights). They go out one after the other
    // and come back all at once. Only what burned before is lit again.
    public sealed class PoacherLamps
    {
        const string Prefix = "Light_", RoofPanes = "Deco_Roof_Glow";
        // the fire in the hall is no lamp, it goes on burning
        const string Fire = "Light_Fire";

        readonly List<Renderer> lamps = new List<Renderer>();
        readonly List<Light> lights = new List<Light>();
        readonly List<Renderer> outLamps = new List<Renderer>();
        readonly List<Light> outLights = new List<Light>();
        bool found;

        public bool Dark { get; private set; }

        // Once: the map does not change its lamps.
        void Find(Vector3 home, float radius)
        {
            found = true;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                if (Named(r.transform) && BossMath.FlatDistance(r.bounds.center, home) <= radius)
                    lamps.Add(r);
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (light.type != LightType.Directional && light.GetComponentInParent<RangedEnemy>() == null && BossMath.FlatDistance(light.transform.position, home) <= radius)
                    lights.Add(light);
        }

        static bool Named(Transform t) => IsLamp(t.name) || t.parent != null && IsLamp(t.parent.name);

        static bool IsLamp(string name) => name.StartsWith(Prefix) && !name.StartsWith(Fire) || name.StartsWith(RoofPanes);

        // share: 0 all burn, 1 all are out.
        public void Dim(Vector3 home, float radius, float share)
        {
            if (!found)
                Find(home, radius);
            Dark = true;
            int count = Mathf.CeilToInt(lamps.Count * Mathf.Clamp01(share));
            for (int i = 0; i < count; i++)
                if (lamps[i] != null && !lamps[i].forceRenderingOff)
                {
                    lamps[i].forceRenderingOff = true;
                    outLamps.Add(lamps[i]);
                }
            count = Mathf.CeilToInt(lights.Count * Mathf.Clamp01(share));
            for (int i = 0; i < count; i++)
                if (lights[i] != null && lights[i].enabled)
                {
                    lights[i].enabled = false;
                    outLights.Add(lights[i]);
                }
        }

        public void Restore()
        {
            if (!Dark)
                return;
            Dark = false;
            foreach (Renderer lamp in outLamps)
                if (lamp != null)
                    lamp.forceRenderingOff = false;
            foreach (Light light in outLights)
                if (light != null)
                    light.enabled = true;
            outLamps.Clear();
            outLights.Clear();
        }
    }
}
