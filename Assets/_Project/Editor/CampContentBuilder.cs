using System.Collections.Generic;
using System.Linq;
using Dustline.BaseBuilding;
using Dustline.Loot;
using Dustline.Trading;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.EditorTools
{
    // Camp numbers that live in assets: the smaller building plots and the loading screen panel (the traders are in TraderContentBuilder).
    // Safe to run again. Run "Dustline/Build Weapon Pack" first, the trader sells those weapons.
    public static class CampContentBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";

        static Dictionary<string, ItemDefinition> items;

        [MenuItem("Dustline/Build Camp Content")]
        public static void Build()
        {
            items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    items[item.Id] = item;
            }

            Buildings();
            LoadingPanel();
            AssetDatabase.SaveAssets();
            Debug.Log("Camp content built.");
        }

        static Quest Want(QuestKind kind, int count, string item = null) =>
            new Quest { kind = kind, count = count, item = item != null ? items[item] : null };

        static TraderRank Rank(string[] goods, int coins, Quest[] quests = null, params (string id, int count)[] materials) => new TraderRank
        {
            items = goods.Select(id => items[id]).ToArray(),
            coins = coins,
            quests = quests ?? new Quest[0],
            materials = materials.Select(m => new Crafting.Ingredient(items[m.id], m.count)).ToArray()
        };

        // Storage and both forges: small plots now, the models bring their own look.
        static void Buildings()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:BuildingDefinition", new[] { Root }))
            {
                var building = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (building.Id != "storage" && building.Id != "weapon_forge" && building.Id != "armor_forge")
                    continue;

                var so = new SerializedObject(building);
                so.FindProperty("width").intValue = 4;
                so.FindProperty("depth").intValue = 4;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(building);
            }
        }

        // The loading screen lies on top of everything else.
        static void LoadingPanel()
        {
            const string path = "Assets/_Project/Resources/UI/LoadingPanel.asset";
            if (AssetDatabase.LoadAssetAtPath<PanelSettings>(path) == null)
                AssetDatabase.CopyAsset("Assets/_Project/UI/Base/BasePanelSettings.asset", path);

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            panel.sortingOrder = 1000;
            EditorUtility.SetDirty(panel);
        }
    }
}
