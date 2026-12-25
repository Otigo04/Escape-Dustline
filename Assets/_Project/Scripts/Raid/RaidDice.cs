using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // The dice of a raid: everything that decides something at its start or in a crate draws from one seed. Each user has a
    // strand of its own by name, so one more roll in one place changes nothing in another. The same seed gives the same
    // camps, keys and crates again: to repeat a raid with a bug in it, and for the host of a co-op raid.
    // Things that only look or feel alive (scatter of a shot, sparkles) stay with UnityEngine.Random.
    public static class RaidDice
    {
        static readonly Dictionary<string, int> asked = new Dictionary<string, int>();
        static Scene raid;
        static int seed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            asked.Clear();
            raid = default;
            seed = 0;
        }

        // The seed of the raid in this scene, new with every load. The scene is asked for because during its Awake the
        // active scene is still the one before.
        public static int Seed(Scene scene)
        {
            if (scene != raid || seed == 0)
                Begin(scene, RaidVariants.ForcedSeed ?? Guid.NewGuid().GetHashCode());
            return seed;
        }

        public static void Begin(Scene scene, int withSeed)
        {
            raid = scene;
            seed = withSeed != 0 ? withSeed : 1;
            asked.Clear();
        }

        // The next strand of this name. Asking twice gives two different ones, in the same order each time.
        public static System.Random Of(Scene scene, string name)
        {
            int from = Seed(scene);
            asked.TryGetValue(name, out int before);
            asked[name] = before + 1;
            return new System.Random(Mix(from, name, before));
        }

        // FNV-1a and a last stir: string.GetHashCode differs from device to device
        public static int Mix(int seed, string name, int number)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in name)
                    h = (h ^ c) * 16777619;
                h = (h ^ (uint)seed) * 16777619;
                h = (h ^ (uint)number) * 16777619;
                h ^= h >> 16;
                h *= 0x85ebca6b;
                h ^= h >> 13;
                return (int)h;
            }
        }
    }
}
