using Dustline.Combat;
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
        [SerializeField, TextArea] string description = "";
        [SerializeField, Min(0)] int buyPrice;
        [SerializeField] EquipSlot equipSlot = EquipSlot.None;
        [SerializeField] WeaponDefinition weapon;
        [SerializeField, Min(0)] int healAmount;
        [SerializeField, Range(0f, 0.8f)] float damageReduction;
        [SerializeField] GameObject worldModel;
        [SerializeField] Sprite icon;

        // Falls back to the asset name if no id was set.
        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public ItemCategory Category => category;
        public Rarity Rarity => rarity;
        public int MaxStack => Mathf.Max(1, maxStack);

        // Coins for selling one piece.
        public int SellValue => Mathf.Max(0, sellValue);

        public string Description => description;

        // Coins a trader asks for one piece. 0 means traders do not sell it.
        public int BuyPrice => Mathf.Max(0, buyPrice);

        public EquipSlot EquipSlot => equipSlot;

        // The weapon this item gives when equipped in the Weapon slot.
        public WeaponDefinition Weapon => weapon;

        // Health a consumable restores when used. 0 for everything else.
        public int HealAmount => Mathf.Max(0, healAmount);

        // Share of incoming damage an armor piece absorbs (0 to 0.8).
        public float DamageReduction => damageReduction;

        // Optional 3D model shown for pickups and previews.
        public GameObject WorldModel => worldModel;

        // Icon for menus and the HUD.
        public Sprite Icon => icon;

        public bool IsEquipment => equipSlot != EquipSlot.None;

        // Creates an item at runtime (tests, generated content). Assets are normally authored in the editor.
        public static ItemDefinition CreateRuntime(string displayName, ItemCategory category, Rarity rarity, int maxStack,
            string id = null, int sellValue = 0, int buyPrice = 0, EquipSlot equipSlot = EquipSlot.None,
            WeaponDefinition weapon = null, float damageReduction = 0f, int healAmount = 0)
        {
            var item = CreateInstance<ItemDefinition>();
            item.name = displayName;
            item.id = id;
            item.displayName = displayName;
            item.category = category;
            item.rarity = rarity;
            item.maxStack = Mathf.Max(1, maxStack);
            item.sellValue = Mathf.Max(0, sellValue);
            item.buyPrice = Mathf.Max(0, buyPrice);
            item.equipSlot = equipSlot;
            item.weapon = weapon;
            item.damageReduction = Mathf.Clamp(damageReduction, 0f, 0.8f);
            item.healAmount = Mathf.Max(0, healAmount);
            return item;
        }
    }
}
