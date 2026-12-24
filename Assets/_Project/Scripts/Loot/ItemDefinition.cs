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
        // What kind of thing it is for traders, loot spots, the swap board and collections.
        [SerializeField] ItemTag tags;
        [SerializeField, Min(1)] int maxStack = 1;
        [SerializeField, Min(0)] int sellValue;
        [SerializeField, TextArea] string description = "";
        [SerializeField, Min(0)] int buyPrice;
        [SerializeField] EquipSlot equipSlot = EquipSlot.None;
        // Ammunition only: how hard a round hits a body without armor, compared with the plain one (AP 0.9, HP 1.25), and its
        // grade, which decides what armor does to it (Ballistics).
        [SerializeField] float ammoDamage = 1f;
        [SerializeField] AmmoTier ammoTier;
        [SerializeField] WeaponDefinition weapon;
        [SerializeField, Min(0)] int healAmount;
        [SerializeField, Range(0f, 0.8f)] float damageReduction;
        // Armor only: the wearer does not catch fire (BurnStatus).
        [SerializeField] bool fireProof;
        // Worn gear: what it changes besides armor, as long as it is worn and not broken. Supplies: the same for effectSeconds.
        [SerializeField] GearModifiers modifiers;
        [SerializeField, Min(0f)] float effectSeconds;
        [SerializeField] GameObject worldModel;
        [SerializeField] Sprite icon;
        // Cells the item takes in a grid inventory (width x height).
        [SerializeField] Vector2Int size = new Vector2Int(1, 1);
        // Ammunition: which weapons it feeds. None for everything else.
        [SerializeField] AmmoType ammoType = AmmoType.None;
        // Grenades: what happens when it is thrown.
        [SerializeField] GrenadeDefinition grenade;
        // Sights and suppressors: the guns they go on (none = all), the share of the shot's noise a suppressor swallows, and
        // whether a sight shows warm bodies in the dark (ThermalView).
        [SerializeField] GunKinds fits;
        [SerializeField, Range(0f, 0.9f)] float suppression;
        [SerializeField] bool thermal;
        // Worn gear: how fast it wears out, 1 = like everything else.
        [SerializeField, Min(0f)] float wearRate = 1f;
        // Backpacks: the size of the inventory grid while it is worn, and the model part shown on the character.
        [SerializeField] Vector2Int carrySize;
        [SerializeField] string wornModel = "";
        [SerializeField] Color wornColor = Color.white;

        // Falls back to the asset name if no id was set.
        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public ItemCategory Category => category;
        public Rarity Rarity => rarity;
        public ItemTag Tags => tags;
        public bool HasTag(ItemTag tag) => (tags & tag) != 0;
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

        public bool FireProof => fireProof;

        public GearModifiers Modifiers => modifiers;

        public GunKinds Fits => fits;
        public float Suppression => suppression;
        public bool Thermal => thermal;
        public float WearRate => wearRate > 0f ? wearRate : 1f;

        // Supplies: how long the effect of one piece lasts.
        public float EffectSeconds => Mathf.Max(0f, effectSeconds);

        // Food and stims that do something for a while, on top of the health they give.
        public bool HasEffect => !IsEquipment && effectSeconds > 0f && !modifiers.IsNone;

        // What gear or a stim changes, in one line: "+12% move speed  |  45 s". Empty if it changes nothing.
        public string EffectText => modifiers.IsNone ? string.Empty : HasEffect ? $"{modifiers.Text}  |  {EffectSeconds:0} s" : modifiers.Text;

        // Optional 3D model shown for pickups and previews.
        public GameObject WorldModel => worldModel;

        // Icon for menus and the HUD.
        public Sprite Icon => icon;

        public bool IsEquipment => equipSlot != EquipSlot.None;

        public int Width => Mathf.Max(1, size.x);
        public int Height => Mathf.Max(1, size.y);
        public AmmoType AmmoType => ammoType;
        public float AmmoDamage => ammoDamage > 0f ? ammoDamage : 1f;
        public AmmoTier AmmoTier => ammoTier;
        // How hard it hits a body with this armor, 1 = the plain round.
        public float AmmoDamageAgainst(ArmorClass armor) => AmmoDamage * Ballistics.ArmorFactor(ammoTier, armor);
        public GrenadeDefinition Grenade => grenade;
        public Vector2Int CarrySize => carrySize;
        public string WornModel => wornModel;
        public Color WornColor => wornColor;

        // Items the player keeps in the backpack after a raid instead of putting them into storage.
        public bool IsSupply => category == ItemCategory.Consumable || category == ItemCategory.Ammo || category == ItemCategory.Throwable;

        // Creates an item at runtime (tests, generated content). Assets are normally authored in the editor.
        public static ItemDefinition CreateRuntime(string displayName, ItemCategory category, Rarity rarity, int maxStack,
            string id = null, int sellValue = 0, int buyPrice = 0, EquipSlot equipSlot = EquipSlot.None,
            WeaponDefinition weapon = null, float damageReduction = 0f, int healAmount = 0, Vector2Int? size = null,
            AmmoType ammoType = AmmoType.None, Vector2Int carrySize = default, float ammoDamage = 1f, ItemTag tags = ItemTag.None,
            GearModifiers modifiers = default, float effectSeconds = 0f, AmmoTier ammoTier = AmmoTier.Plain)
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
            item.size = size ?? new Vector2Int(1, 1);
            item.ammoType = ammoType;
            item.carrySize = carrySize;
            item.ammoDamage = ammoDamage;
            item.ammoTier = ammoTier;
            item.tags = tags;
            item.modifiers = modifiers;
            item.effectSeconds = Mathf.Max(0f, effectSeconds);
            return item;
        }

        // A sight or a suppressor.
        public static ItemDefinition CreateAttachment(string id, EquipSlot slot, GunKinds fits, GearModifiers modifiers = default,
            float suppression = 0f, float wearRate = 1f, bool thermal = false)
        {
            ItemDefinition item = CreateRuntime(id, ItemCategory.Equipment, Rarity.Rare, 1, id, equipSlot: slot, modifiers: modifiers);
            item.fits = fits;
            item.suppression = suppression;
            item.wearRate = wearRate;
            item.thermal = thermal;
            return item;
        }
    }
}
