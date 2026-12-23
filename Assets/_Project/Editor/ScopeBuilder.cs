using Dustline.Economy;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Builds the scopes (docs/wirtschaft-katalog.md, "Optik"): worn in their own place next to the weapon, they give range and
    // let the player zoom out farther in the raid. The Weapon Dealer sells them, containers hold them by rarity. Safe to run
    // again. The Thermal Scope is still to come: it needs enemies that glow at night.
    public static class ScopeBuilder
    {
        const string Icons = "Assets/_Project/Resources/Icons";

        static readonly (EconomyContent.Item item, GearModifiers mods)[] Scopes =
        {
            (Scope("scope_reddot", "Item_ScopeRedDot", "Red Dot", Rarity.Uncommon, 25, 100, "Put the dot on it. Pull."),
                new GearModifiers { Range = 0.1f, Spread = 0.1f, View = 0.08f }),
            (Scope("scope_2x", "Item_Scope2x", "2x Scope", Rarity.Uncommon, 30, 120, "A little closer."),
                new GearModifiers { Range = 0.2f, View = 0.16f }),
            (Scope("scope_4x", "Item_Scope4x", "4x Scope", Rarity.Rare, 85, 340, "See them before they see you."),
                new GearModifiers { Range = 0.35f, View = 0.3f })
        };

        public static readonly (string stock, int level, string item)[] Shelves =
        {
            ("WeaponDealer", 1, "scope_reddot"), ("WeaponDealer", 2, "scope_2x"), ("WeaponDealer", 4, "scope_4x")
        };

        static EconomyContent.Item Scope(string id, string asset, string name, Rarity rarity, int sell, int buy, string about) =>
            new EconomyContent.Item(id, asset, name, ItemCategory.Equipment, rarity, ItemTag.None, 1, 1, 1, sell, buy, "binoculars", about);

        [MenuItem("Dustline/Build Scopes")]
        public static void Build()
        {
            foreach (var (data, mods) in Scopes)
            {
                ItemDefinition item = GearSupplyBuilder.Make(data, mods, EquipSlot.Optic);
                var so = new SerializedObject(item);
                so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{Icons}/{data.Id}.png");
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
            }

            GearSupplyBuilder.StockTraders();
            // the loot tiers are filled by rarity from the whole catalog
            CombatContentBuilder.BuildLootTiers();
            AssetDatabase.SaveAssets();
            Debug.Log($"Scopes built: {Scopes.Length}.");
        }
    }
}
