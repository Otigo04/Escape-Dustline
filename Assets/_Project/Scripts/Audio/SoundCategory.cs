using UnityEngine;

namespace Dustline.Audio
{
    // The folder a sound lives in under Assets/_Project/Audio/Sfx is its category.
    public enum SoundCategory
    {
        Weapons,
        Impacts,
        Footsteps,
        Foley,
        UI,
        Music,
        Ambience
    }

    // How a category is mixed and placed in 3D. The files are already levelled (tools/audio/params.py), so these
    // volumes stay near 1 and only balance the groups against each other.
    public readonly struct CategoryMix
    {
        public readonly float Volume;
        public readonly int Priority;      // higher wins when the voices run out
        public readonly int MaxVoices;     // at most this many of the category at once
        public readonly float SpatialBlend; // 0 = flat 2D, 1 = fully 3D
        public readonly float MinDistance, MaxDistance;

        public CategoryMix(float volume, int priority, int maxVoices, float spatialBlend, float minDistance, float maxDistance)
        {
            Volume = volume;
            Priority = priority;
            MaxVoices = maxVoices;
            SpatialBlend = spatialBlend;
            MinDistance = minDistance;
            MaxDistance = maxDistance;
        }

        // Tuned for the top-down camera with the listener on the player: full level up close, gone by about 25 m.
        public static CategoryMix For(SoundCategory category)
        {
            switch (category)
            {
                case SoundCategory.Weapons: return new CategoryMix(1f, 80, 6, 0.75f, 3f, 28f);
                case SoundCategory.Impacts: return new CategoryMix(0.9f, 60, 5, 0.8f, 2f, 22f);
                case SoundCategory.Footsteps: return new CategoryMix(0.85f, 20, 4, 0.7f, 1.5f, 16f);
                case SoundCategory.Foley: return new CategoryMix(0.9f, 50, 4, 0.6f, 2f, 20f);
                case SoundCategory.UI: return new CategoryMix(0.8f, 90, 3, 0f, 1f, 10f);
                default: return new CategoryMix(1f, 100, 2, 0f, 1f, 10f);
            }
        }

        // Volume over distance (0..1 of MaxDistance): flat inside the near zone, then a soft fall to silence.
        public static AnimationCurve Rolloff(float minDistance, float maxDistance)
        {
            float near = Mathf.Clamp01(minDistance / maxDistance);
            var curve = new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f),
                new Keyframe(near, 1f, 0f, -1.6f),
                new Keyframe(Mathf.Lerp(near, 1f, 0.45f), 0.32f, -1.1f, -1.1f),
                new Keyframe(1f, 0f, -0.3f, 0f));
            return curve;
        }
    }
}
