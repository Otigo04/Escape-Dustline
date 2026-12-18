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

        public GameObject CharacterModel => characterModel;
        public GameObject Fence => fence;
        public GameObject Tree => tree;
        public Dustline.Trading.TraderStock QuartermasterStock => quartermasterStock;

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
