using System.Collections.Generic;
using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Builds the blueprints of BlueprintPlan: items, catalog, the recipes they teach, shelves, container loot and loot tiers.
    // Also brings the price of the Thermal Scope (GadgetPlan) and the name of the Molotov (EconomyContent) into their assets.
    // Icons: UI/Icons/bp_*.png (bp_thermal: tools/textures/blueprint_icon.py). Safe to run again.
    public static class BlueprintBuilder
    {
        const string Items = "Assets/_Project/ScriptableObjects/Items";

        [MenuItem("Dustline/Build Blueprints")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var missing = new List<string>();
            foreach (EconomyContent.Item data in BlueprintPlan.Items)
            {
                ItemDefinition item = GearSupplyBuilder.Make(data, default, EquipSlot.None);
                if (AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/UI/Icons/{data.Id}.png") == null)
                    missing.Add(data.Id + ".png");
                if (item.Icon == null)
                    missing.Add(data.Id + " has no icon at all");
            }

            EconomyContent.Item thermal = GadgetPlan.Items.Single(i => i.Id == "scope_thermal");
            Change(thermal.Asset, so =>
            {
                so.FindProperty("sellValue").intValue = thermal.Sell;
                so.FindProperty("buyPrice").intValue = thermal.Buy;
            }, missing);
            EconomyContent.Item molotov = EconomyContent.Gear.Single(i => i.Id == "fire_bottle");
            Change(molotov.Asset, so => so.FindProperty("displayName").stringValue = molotov.Name, missing);

            GearSupplyBuilder.StockTraders();
            ForgeRecipeBuilder.Apply();
            // container loot, then the loot tiers, which are filled by rarity from the whole catalog
            EconomyContentBuilder.Build();
            CombatContentBuilder.BuildLootTiers();
            AssetDatabase.SaveAssets();
            if (missing.Count > 0)
                Debug.LogWarning("Blueprints, missing: " + string.Join(", ", missing));
            Debug.Log($"Blueprints built: {BlueprintPlan.All.Length}.");
        }

        static void Change(string asset, System.Action<SerializedObject> change, List<string> missing)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Items}/{asset}.asset");
            if (item == null)
            {
                missing.Add(asset);
                return;
            }

            var so = new SerializedObject(item);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
        }
    }
}
