using UnityEngine;

namespace Dustline.Loot
{
    // Static data of one item type. Names are in-game labels, so they are English (see GDD glossary).
    [CreateAssetMenu(menuName = "Dustline/Item", fileName = "Item")]
    public class ItemDefinition : ScriptableObject
    {
        // Stable id used in save files. Never change it once players could have the item.
        [SerializeField] string id;
        [SerializeField] string displayName = "Item";
        [SerializeField] ItemCategory category = ItemCategory.Material;
        [SerializeField] Rarity rarity = Rarity.Common;
        [SerializeField, Min(1)] int maxStack = 1;
        [SerializeField, Min(0)] int sellValue;

        // Falls back to the asset name if no id was set.
        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public ItemCategory Category => category;
        public Rarity Rarity => rarity;
        public int MaxStack => Mathf.Max(1, maxStack);

        // Coins for selling one piece.
        public int SellValue => Mathf.Max(0, sellValue);

        // Creates an item at runtime (tests, generated content). Assets are normally authored in the editor.
        public static ItemDefinition CreateRuntime(string displayName, ItemCategory category, Rarity rarity, int maxStack,
            string id = null, int sellValue = 0)
        {
            var item = CreateInstance<ItemDefinition>();
            item.name = displayName;
            item.id = id;
            item.displayName = displayName;
            item.category = category;
            item.rarity = rarity;
            item.maxStack = Mathf.Max(1, maxStack);
            item.sellValue = Mathf.Max(0, sellValue);
            return item;
        }
    }
}
