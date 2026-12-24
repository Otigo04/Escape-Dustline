using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models MapLife puts up on every raid map (Resources/Life/LifeContent.asset, filled by LifeContentBuilder). What is
    // missing is left out.
    public sealed class LifeContent : ScriptableObject
    {
        public const string ResourcePath = "Life/LifeContent";

        // Glow_On: only while it runs. Anim_Dish, Anim_Handle and Anim_Disc turn
        public const string Radio = "Life_Radio", Pump = "Life_Pump", Music = "Life_Music", Fire = "Life_Fire";
        // Anim_Wing_L, Anim_Wing_R
        public const string Bird = "Life_Bird";

        public static readonly string[] Needed = { Radio, Pump, Music, Fire, Bird };

        public GameObject[] prefabs = new GameObject[0];
        // the animals of WildLife, straight from the kit
        public GameObject cat, dog, crow, hen;

        public static LifeContent Load() => Resources.Load<LifeContent>(ResourcePath);

        // null when it is not in the list
        public GameObject Get(string model)
        {
            foreach (GameObject prefab in prefabs)
                if (prefab != null && prefab.name == model)
                    return prefab;
            return null;
        }

        // What the asset does not have, for the builder and the tests.
        public List<string> Missing()
        {
            var missing = new List<string>();
            foreach (string model in Needed)
                if (Get(model) == null)
                    missing.Add(model);
            foreach (var (animal, name) in new[] { (cat, "Cat"), (dog, "Dog"), (crow, "Crow"), (hen, "Hen") })
                if (animal == null)
                    missing.Add(name);
            return missing;
        }
    }
}
