using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models of Hollow Mine that the game puts up while it runs (Resources/Mine/MineContent.asset, filled by
    // MineContentBuilder). Looked up by the name of the model file. What is missing is replaced by plain shapes.
    public sealed class MineContent : ScriptableObject
    {
        public const string ResourcePath = "Mine/MineContent";

        // front is -z
        public const string Loco = "Mine_Loco";
        public const string Cart = "Mine_Cart", CartOre = "Mine_CartOre";
        public const string Rock = "Mine_RockMid", RockSmall = "Mine_RockSmall";
        public const string OrePile = "Mine_OrePile";
        public const string Crystal = "Mine_CrystalMid";

        // every model the mechanics and events ask for
        public static readonly string[] Needed = { Loco, Cart, CartOre, Rock, RockSmall, OrePile, Crystal };

        public GameObject[] prefabs = new GameObject[0];

        public static MineContent Load() => Resources.Load<MineContent>(ResourcePath);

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
