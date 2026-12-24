using UnityEngine;
using Dustline.Loot;

namespace Dustline.Profile
{
    public enum CosmeticSlot
    {
        Hair,
        Hat,
        Top,
        Pants,
        Backpack
    }

    // One cosmetic: a model part of the character (found by name below the character root) and a tint color.
    [CreateAssetMenu(menuName = "Dustline/Cosmetic", fileName = "Cosmetic")]
    public class CosmeticDefinition : ScriptableObject
    {
        [SerializeField] string id;
        [SerializeField] string displayName = "Cosmetic";
        [SerializeField] CosmeticSlot slot;
        [SerializeField] Rarity rarity = Rarity.Common;
        [SerializeField, Min(0)] int coinPrice;
        [SerializeField, Min(0)] int crystalPrice;
        // Comes with a bundle from the shop (Store.StoreBundles) or the premium season pass and in no other way.
        [SerializeField] bool storeOnly;
        [SerializeField] string modelName = "";
        [SerializeField] Color color = Color.white;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public CosmeticSlot Slot => slot;
        public Rarity Rarity => rarity;
        public int CoinPrice => Mathf.Max(0, coinPrice);
        public int CrystalPrice => Mathf.Max(0, crystalPrice);

        // Name of the child object that is switched on when this cosmetic is worn.
        public string ModelName => modelName;
        public Color Color => color;

        public bool StoreOnly => storeOnly;
        public bool IsFree => !storeOnly && CoinPrice == 0 && CrystalPrice == 0;

        public static CosmeticDefinition CreateRuntime(string id, string displayName, CosmeticSlot slot, int coinPrice = 0, int crystalPrice = 0,
            string modelName = "", Color? color = null, Rarity rarity = Rarity.Common, bool storeOnly = false)
        {
            var c = CreateInstance<CosmeticDefinition>();
            c.name = id;
            c.id = id;
            c.displayName = displayName;
            c.slot = slot;
            c.coinPrice = coinPrice;
            c.crystalPrice = crystalPrice;
            c.modelName = modelName;
            c.color = color ?? Color.white;
            c.rarity = rarity;
            c.storeOnly = storeOnly;
            return c;
        }
    }
}
