using UnityEngine;

namespace Dustline.Loot
{
    // Static data of one item type. Names are in-game labels, so they are English (see GDD glossary).
    [CreateAssetMenu(menuName = "Dustline/Item", fileName = "Item")]
    public class ItemDefinition : ScriptableObject
    {
        [SerializeField] string displayName = "Item";
        [SerializeField] ItemCategory category = ItemCategory.Material;
        [SerializeField] Rarity rarity = Rarity.Common;
        [SerializeField, Min(1)] int maxStack = 1;

        public string DisplayName => displayName;
        public ItemCategory Category => category;
        public Rarity Rarity => rarity;
        public int MaxStack => Mathf.Max(1, maxStack);

        // Creates an item at runtime (tests, generated content). Assets are normally authored in the editor.
        public static ItemDefinition CreateRuntime(string displayName, ItemCategory category, Rarity rarity, int maxStack)
        {
            var item = CreateInstance<ItemDefinition>();
            item.name = displayName;
            item.displayName = displayName;
            item.category = category;
            item.rarity = rarity;
            item.maxStack = Mathf.Max(1, maxStack);
            return item;
        }
    }
}
