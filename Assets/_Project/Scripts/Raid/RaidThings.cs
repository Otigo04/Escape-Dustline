using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dustline.Raid
{
    // Fixed numbers for the things of a map (crates, doors, barrels), the same on every device that loads the same scene.
    // So one message can say "crate 41 is open" and hundreds of things need no network object of their own.
    // Take the numbers right after the scene is there, before anything is added. The checksum tells whether two devices
    // number the same world; if not, they must not start a raid together.
    public sealed class RaidThings
    {
        readonly List<Component> things = new List<Component>();
        readonly Dictionary<Component, int> numbers = new Dictionary<Component, int>();

        public int Count => things.Count;
        public uint Checksum { get; }
        // Things nobody can tell apart: same name, same parents, same place. Has to be 0 on a map for co-op.
        public int Twins { get; }

        public RaidThings(IEnumerable<Component> found)
        {
            var keys = new List<(string key, Component thing)>();
            foreach (Component thing in found)
                if (thing != null)
                    keys.Add((Key(thing), thing));
            keys.Sort((a, b) => string.CompareOrdinal(a.key, b.key));

            // FNV-1a: string.GetHashCode differs from device to device
            uint sum = 2166136261;
            for (int i = 0; i < keys.Count; i++)
            {
                numbers[keys[i].thing] = things.Count;
                things.Add(keys[i].thing);
                if (i > 0 && keys[i].key == keys[i - 1].key)
                    Twins++;
                foreach (char c in keys[i].key)
                    sum = unchecked((sum ^ c) * 16777619);
                sum = unchecked((sum ^ '\n') * 16777619);
            }
            Checksum = sum;
        }

        // -1: not one of them (it came later, e.g. the body of an enemy)
        public int NumberOf(Component thing) => thing != null && numbers.TryGetValue(thing, out int n) ? n : -1;

        // null: no such number, or the thing is gone
        public Component Of(int number) => number >= 0 && number < things.Count && things[number] != null ? things[number] : null;

        // The type, the names up to the root and the places as they are stored in the scene. No world positions: those are
        // calculated and may differ in the last digit between two processors.
        static string Key(Component thing)
        {
            var key = new StringBuilder(thing.GetType().Name);
            for (Transform t = thing.transform; t != null; t = t.parent)
            {
                Vector3 at = t.localPosition;
                key.Append('/').Append(t.name).Append('@').Append(Bits(at.x)).Append(',').Append(Bits(at.y)).Append(',').Append(Bits(at.z));
            }
            return key.ToString();
        }

        static int Bits(float value) => BitConverter.SingleToInt32Bits(value);
    }
}
