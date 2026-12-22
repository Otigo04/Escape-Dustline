using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models of Blackpine Forest that the game puts up while it runs (Resources/Forest/ForestContent.asset, filled by
    // ForestContentBuilder). Looked up by the name of the model file. What is missing is replaced by plain shapes.
    public sealed class ForestContent : ScriptableObject
    {
        public const string ResourcePath = "Forest/ForestContent";

        public const string IceFloeA = "Forest_IceFloe_A", IceFloeB = "Forest_IceFloe_B", IceFloeC = "Forest_IceFloe_C";
        // thick white ice that never breaks
        public const string IceFloeSafe = "Forest_IceFloe_Safe";
        public const string Sled = "Forest_Sled";
        public const string BearTrap = "Forest_BearTrap", NetTrap = "Forest_NetTrap", LogTrap = "Forest_LogTrap";
        public const string GondolaCabin = "Forest_GondolaCabin";
        public const string PresentsA = "Forest_Presents_A", PresentsB = "Forest_Presents_B";

        // every model the mechanics and events ask for
        public static readonly string[] Needed =
        {
            IceFloeA, IceFloeB, IceFloeC, IceFloeSafe, Sled, BearTrap, NetTrap, LogTrap, GondolaCabin, PresentsA, PresentsB
        };

        public GameObject[] prefabs = new GameObject[0];

        public static ForestContent Load() => Resources.Load<ForestContent>(ResourcePath);

        // null when it is not in the list
        public GameObject Get(string model)
        {
            foreach (GameObject prefab in prefabs)
                if (prefab != null && prefab.name == model)
                    return prefab;
            return null;
        }

        // The needed models the list does not have, for the builder and the tests.
        public List<string> Missing()
        {
            var missing = new List<string>();
            foreach (string model in Needed)
                if (Get(model) == null)
                    missing.Add(model);
            return missing;
        }
    }
}
