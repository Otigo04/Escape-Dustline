using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models of Kestrel Quarry that the game puts up while it runs (Resources/Quarry/QuarryContent.asset, filled by
    // QuarryContentBuilder). Looked up by the name of the model file. What is missing is replaced by plain shapes.
    public sealed class QuarryContent : ScriptableObject
    {
        public const string ResourcePath = "Quarry/QuarryContent";

        // Anim_Rock_*: the pieces that fly
        public const string RubbleRamp = "Quarry_Rubble_Ramp", RubbleGorge = "Quarry_Rubble_Gorge";
        // Anim_Plunger, Light_Ready
        public const string BlastBox = "Quarry_BlastBox";
        public const string Charge = "Quarry_Charge";
        public const string OreBucket = "Quarry_OreBucket";
        public const string Belt = "Quarry_Belt_8", BeltHead = "Quarry_BeltHead";
        public const string LooseRock = "Quarry_LooseRock";
        // Anim_Wheel_*
        public const string HaulTruck = "Quarry_HaulTruck";

        // every model the mechanics and events ask for
        public static readonly string[] Needed = { RubbleRamp, RubbleGorge, BlastBox, Charge, OreBucket, Belt, BeltHead, LooseRock, HaulTruck };

        public GameObject[] prefabs = new GameObject[0];

        public static QuarryContent Load() => Resources.Load<QuarryContent>(ResourcePath);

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
