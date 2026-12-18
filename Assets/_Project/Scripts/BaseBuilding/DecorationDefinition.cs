using UnityEngine;

namespace Dustline.BaseBuilding
{
    // A cosmetic object the player buys and places. It has no effect on gameplay (Orhan, 2026-12-17).
    [CreateAssetMenu(menuName = "Dustline/Base/Decoration", fileName = "Decoration")]
    public class DecorationDefinition : PlaceableDefinition
    {
        // Placeholder prices until balancing. A decoration costs coins, crystals or both.
        [SerializeField, Min(0)] int coinCost = 50;
        [SerializeField, Min(0)] int crystalCost;

        // Listed under Defense in the shop. Looks only for now, there are no attacks on the base yet.
        [SerializeField] bool defense;

        public bool Defense => defense;
        public override int CoinCost => Mathf.Max(0, coinCost);
        public override int CrystalCost => Mathf.Max(0, crystalCost);

        public override PlaceableKind Kind => PlaceableKind.Decoration;

        public static DecorationDefinition CreateRuntime(string id, string displayName, int width, int depth, int coinCost = 50, int crystalCost = 0)
        {
            var definition = CreateInstance<DecorationDefinition>();
            definition.Setup(id, displayName, width, depth, Color.gray, 1f);
            definition.coinCost = coinCost;
            definition.crystalCost = crystalCost;
            return definition;
        }
    }
}
