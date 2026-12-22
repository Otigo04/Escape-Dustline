using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models of Tungelheim Depot that are not in its scene: the trains and what the events bring along
    // (Resources/Depot/DepotContent.asset, filled by DepotContentBuilder). Looked up by the name of the model file.
    // What is missing is replaced by plain boxes of the same size (DepotStock).
    public sealed class DepotContent : ScriptableObject
    {
        public const string ResourcePath = "Depot/DepotContent";

        public const string Express = "Depot_Express", ExpressCoach = "Depot_Express_Coach";
        public const string FreightLoco = "Depot_FreightLoco", Flat = "Depot_Flat", Gondola = "Depot_Gondola";
        public const string BoxcarA = "Depot_Boxcar_A", BoxcarB = "Depot_Boxcar_B", Tanker = "Depot_Tanker", Hopper = "Depot_Hopper";
        public const string Shunter = "Depot_Shunter";
        public const string Loco415 = "Depot_415_Loco", Coach415 = "Depot_415_Coach";
        public const string ArmoredLoco = "Depot_Armored_Loco", ArmoredGun = "Depot_Armored_Gun", ArmoredVault = "Depot_Armored_Vault";
        public const string GhostCoach = "Depot_Ghost_Coach";
        public const string Rolling = "Depot_Rolling";
        public const string MailBag = "Depot_MailBag";

        // every model the trains and events ask for
        public static readonly string[] Needed =
        {
            Express, ExpressCoach, FreightLoco, Flat, Gondola, BoxcarA, BoxcarB, Tanker, Hopper, Shunter, Loco415, Coach415,
            ArmoredLoco, ArmoredGun, ArmoredVault, GhostCoach, Rolling, MailBag
        };

        public GameObject[] prefabs = new GameObject[0];

        public static DepotContent Load() => Resources.Load<DepotContent>(ResourcePath);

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
