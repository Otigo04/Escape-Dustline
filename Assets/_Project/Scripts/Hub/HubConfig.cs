using UnityEngine;

namespace Dustline.Hub
{
    // The models the hub is built from. One asset in a Resources folder, so scenes need no wiring.
    [CreateAssetMenu(menuName = "Dustline/Hub/Hub Config", fileName = "HubConfig")]
    public class HubConfig : ScriptableObject
    {
        [SerializeField] GameObject characterModel;
        [SerializeField] GameObject homeTent;
        [SerializeField] GameObject signpost;
        [SerializeField] GameObject fence;
        [SerializeField] GameObject tree;
        [SerializeField] Dustline.Trading.TraderStock quartermasterStock;
        // the stocks of the three dealers (Stock_WeaponDealer and so on)
        [SerializeField] Dustline.Trading.TraderStock[] dealerStocks = System.Array.Empty<Dustline.Trading.TraderStock>();

        public GameObject CharacterModel => characterModel;
        public GameObject Fence => fence;
        public GameObject Tree => tree;
        public Dustline.Trading.TraderStock QuartermasterStock => quartermasterStock;

        // The stock of a trader by his id ("quartermaster", "weapon_dealer" ...), or null.
        public Dustline.Trading.TraderStock StockFor(string stockId)
        {
            if (quartermasterStock != null && quartermasterStock.Id == stockId)
                return quartermasterStock;

            foreach (Dustline.Trading.TraderStock stock in dealerStocks)
                if (stock != null && stock.Id == stockId)
                    return stock;

            return null;
        }

        public GameObject StructureModel(string key)
        {
            switch (key)
            {
                case "home_tent": return homeTent;
                case "signpost": return signpost;
                default: return null;
            }
        }
    }
}
