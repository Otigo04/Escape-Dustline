using System.Collections.Generic;
using System.IO;
using Dustline.Combat;
using Dustline.Economy;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Builds the throwables, sights and suppressors of GadgetPlan: items, grenade data, catalog, shelves, recipes, container
    // loot and loot tiers. Models: Art/Models/Items (tools/blender/make_gadgets.py), icons: UI/Icons or Resources/Icons.
    // Safe to run again.
    public static class GadgetBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Models = "Assets/_Project/Art/Models/Items";
        static readonly string[] IconFolders = { "Assets/_Project/UI/Icons", "Assets/_Project/Resources/Icons" };

        [MenuItem("Dustline/Build Gadgets")]
        public static void Build()
        {
            var missing = new List<string>();
            foreach (GadgetPlan.Throwable plan in GadgetPlan.Throwables)
            {
                ItemDefinition item = GearSupplyBuilder.Make(plan.Item, default, EquipSlot.None);
                Dress(item, missing);
                GrenadeDefinition grenade = Grenade(plan, item.WorldModel);
                Set(item, so => so.FindProperty("grenade").objectReferenceValue = grenade);
            }

            foreach (GadgetPlan.Attachment plan in GadgetPlan.Attachments)
            {
                ItemDefinition item = GearSupplyBuilder.Make(plan.Item, plan.Mods, plan.Slot);
                Dress(item, missing);
                Set(item, so =>
                {
                    so.FindProperty("fits").intValue = (int)plan.Fits;
                    so.FindProperty("suppression").floatValue = plan.Suppression;
                    so.FindProperty("wearRate").floatValue = plan.WearRate;
                    so.FindProperty("thermal").boolValue = plan.Thermal;
                });
            }

            GearSupplyBuilder.StockTraders();
            ForgeRecipeBuilder.Apply();
            // container loot, deals and trophies, then the loot tiers, which are filled by rarity from the whole catalog
            EconomyContentBuilder.Build();
            CombatContentBuilder.BuildLootTiers();
            AssetDatabase.SaveAssets();
            if (missing.Count > 0)
                Debug.LogWarning("Gadgets, missing: " + string.Join(", ", missing));
            Debug.Log($"Gadgets built: {GadgetPlan.Throwables.Length} throwables, {GadgetPlan.Attachments.Length} sights and suppressors.");
        }

        // Its own model and icon instead of the borrowed ones. The thermal scope has only an icon.
        static void Dress(ItemDefinition item, List<string> missing)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{item.Id}.fbx");
            Sprite icon = null;
            foreach (string folder in IconFolders)
                if (icon == null)
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{item.Id}.png");
            if (icon == null)
                missing.Add(item.Id + ".png");
            if (model == null && item.Id != "scope_thermal")
                missing.Add(item.Id + ".fbx");
            Set(item, so =>
            {
                if (icon != null)
                    so.FindProperty("icon").objectReferenceValue = icon;
                if (model != null)
                    so.FindProperty("worldModel").objectReferenceValue = model;
            });
        }

        static GrenadeDefinition Grenade(GadgetPlan.Throwable plan, GameObject model)
        {
            string path = $"{Root}/Combat/{plan.Asset}.asset";
            var grenade = AssetDatabase.LoadAssetAtPath<GrenadeDefinition>(path);
            if (grenade == null)
            {
                Directory.CreateDirectory($"{Root}/Combat");
                grenade = ScriptableObject.CreateInstance<GrenadeDefinition>();
                AssetDatabase.CreateAsset(grenade, path);
            }

            Set(grenade, so =>
            {
                so.FindProperty("damage").floatValue = plan.Damage;
                so.FindProperty("radius").floatValue = plan.Radius;
                so.FindProperty("fuseSeconds").floatValue = plan.Fuse;
                so.FindProperty("flightSeconds").floatValue = plan.Flight;
                so.FindProperty("throwRange").floatValue = plan.Range;
                so.FindProperty("model").objectReferenceValue = model;
                so.FindProperty("burnDamage").floatValue = 0f;
                so.FindProperty("burnSeconds").floatValue = 0f;
                so.FindProperty("stunSeconds").floatValue = 0f;
                so.FindProperty("kind").intValue = (int)plan.Kind;
                so.FindProperty("effectSeconds").floatValue = plan.Effect;
                so.FindProperty("noiseRadius").floatValue = plan.Noise;
            });
            return grenade;
        }

        static void Set(Object asset, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
