using UnityEngine;

namespace Dustline.Profile
{
    public enum GraphicsLevel { Low = 0, Medium = 1, High = 2 }

    // Which effects may light up the world with a real (point) light.
    public enum EffectLights { None, Important, All }

    // Priority of an effect light: a bigger event takes the light from a smaller one.
    public enum FxLightKind { Small = 0, Shot = 1, Big = 2 }

    // Everything one graphics level changes. Pure data, so the table can be tested.
    public struct GraphicsKnobs
    {
        public float RenderScale;
        public int Msaa;                 // 1 = off, 2, 4
        public bool Hdr;
        public float ShadowDistance;
        public int ShadowResolution;     // main light shadow map
        public int FlashlightShadow;     // shadow map of the flashlight: 256, 512 or 1024 (LightBlockers)
        public int LightsPerObject;      // URP additional lights per object
        public EffectLights EffectLights;
        public int MaxEffectLights;      // simultaneous muzzle/impact/explosion lights
        public float ParticleDensity;    // 0..1, scales sparks, smoke and debris counts
        public bool Debris;              // shell casings and chunks (mesh particles with collision)
        public int Ragdolls;             // bodies that fall limp at the same time, the others use the clip
        public bool TelegraphLight;      // the red light while an enemy winds up a shot
    }

    // The three levels of the "Graphics" setting plus Auto, which picks one from the device.
    // Phone test (POCO X3, Snapdragon 732G, 6 GB): Auto gives Medium.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GraphicsLevels
    {
        public const int Auto = -1;

        public static readonly string[] Names = { "Low", "Medium", "High" };

        // The setting (-1 Auto, 0..2) as a level for this device.
        public static GraphicsLevel Resolve(int setting, DeviceInfo device) =>
            setting >= 0 && setting <= 2 ? (GraphicsLevel)setting : PickAuto(device);

        public struct DeviceInfo
        {
            public bool Mobile;
            public int MemoryMb;         // SystemInfo.systemMemorySize
            public int Cores;            // SystemInfo.processorCount
            public int GraphicsMemoryMb; // SystemInfo.graphicsMemorySize (shared memory on phones, says little there)

            public static DeviceInfo Current => new DeviceInfo
            {
                Mobile = Application.isMobilePlatform,
                MemoryMb = SystemInfo.systemMemorySize,
                Cores = SystemInfo.processorCount,
                GraphicsMemoryMb = SystemInfo.graphicsMemorySize
            };
        }

        // Phones: under ~4 GB or fewer than 6 cores -> Low; up to 8 GB (most mid-range phones, the POCO X3) -> Medium;
        // 12 GB flagships -> High. Computers: High, Medium on a small GPU.
        // The memory numbers phones report are a bit under the box value (6 GB reports ~5600, 8 GB ~7500).
        public static GraphicsLevel PickAuto(DeviceInfo d)
        {
            if (!d.Mobile)
                return d.GraphicsMemoryMb > 0 && d.GraphicsMemoryMb < 1500 ? GraphicsLevel.Medium : GraphicsLevel.High;
            if (d.MemoryMb > 0 && d.MemoryMb < 3800)
                return GraphicsLevel.Low;
            if (d.Cores > 0 && d.Cores < 6)
                return GraphicsLevel.Low;
            if (d.MemoryMb >= 11000)
                return GraphicsLevel.High;
            return GraphicsLevel.Medium;
        }

        public static GraphicsKnobs For(GraphicsLevel level)
        {
            switch (level)
            {
                case GraphicsLevel.Low:
                    return new GraphicsKnobs
                    {
                        RenderScale = 0.7f, Msaa = 1, Hdr = false, ShadowDistance = 20f, ShadowResolution = 1024, FlashlightShadow = 256, LightsPerObject = 2,
                        EffectLights = EffectLights.None, MaxEffectLights = 0, ParticleDensity = 0.4f, Ragdolls = 1, Debris = false, TelegraphLight = false
                    };
                case GraphicsLevel.Medium:
                    return new GraphicsKnobs
                    {
                        RenderScale = 0.85f, Msaa = 2, Hdr = true, ShadowDistance = 24f, ShadowResolution = 1024, FlashlightShadow = 512, LightsPerObject = 4,
                        EffectLights = EffectLights.Important, MaxEffectLights = 1, ParticleDensity = 0.7f, Ragdolls = 3, Debris = true, TelegraphLight = false
                    };
                default:
                    return new GraphicsKnobs
                    {
                        RenderScale = 1f, Msaa = 4, Hdr = true, ShadowDistance = 24f, ShadowResolution = 2048, FlashlightShadow = 1024, LightsPerObject = 4,
                        EffectLights = EffectLights.All, MaxEffectLights = 2, ParticleDensity = 1f, Ragdolls = 4, Debris = true, TelegraphLight = true
                    };
            }
        }

        // May an effect of this kind get a light at all on these knobs? Important: explosions, kills and the player's own shots.
        public static bool AllowsLight(GraphicsKnobs k, FxLightKind kind)
        {
            if (k.MaxEffectLights <= 0)
                return false;
            switch (k.EffectLights)
            {
                case EffectLights.All: return true;
                case EffectLights.Important: return kind != FxLightKind.Small;
                default: return false;
            }
        }

        // count scaled by the density, at least one if there was any (a hit always shows something).
        public static int Scale(int count, float density)
        {
            if (count <= 0)
                return 0;
            if (density >= 1f)
                return count;
            return Mathf.Max(1, Mathf.RoundToInt(count * Mathf.Max(0f, density)));
        }
    }
}
