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
    // Camp numbers that live in assets: the trader's levels, the smaller building plots and the loading screen panel.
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

            Trader();
            Buildings();
            LoadingPanel();
            AssetDatabase.SaveAssets();
            Debug.Log("Camp content built.");
        }

        static void Trader()
        {
            // what the trader asks for the goods that only the forge made so far
            var prices = new Dictionary<string, int>
            {
                { "scrap_vest", 220 }, { "work_helmet", 180 }, { "sawed_off", 420 }, { "rattler_smg", 750 }, { "adrenaline", 140 },
                { "trail_boots", 260 }, { "pack_scout", 320 }, { "hunting_rifle", 1800 }, { "hand_cannon", 950 }, { "arc_pistol", 1150 },
                { "pack_big", 800 }, { "ridge_dmr", 2600 }, { "dustline_ar", 4500 }, { "plasma_rifle", 5200 }, { "rail_gun", 9000 },
            };
            foreach (var pair in prices)
            {
                var so = new SerializedObject(items[pair.Key]);
                so.FindProperty("buyPrice").intValue = pair.Value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(items[pair.Key]);
            }

            var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_Quartermaster.asset");
            var ranks = new[]
            {
                Rank(new[] { "ammo_pistol", "bandage", "energy_bar", "painkillers", "pack_small" }, 0),
                Rank(new[] { "ammo_rifle", "medkit", "frag_grenade", "scrap_vest", "work_helmet", "sawed_off", "rattler_smg" }, 250,
                    new[] { Want(QuestKind.Extract, 2), Want(QuestKind.SearchCrates, 8) }, ("scrap", 6)),
                Rank(new[] { "energy_cell", "arc_pistol", "hand_cannon", "hunting_rifle", "trail_boots", "pack_scout", "adrenaline" }, 700,
                    new[] { Want(QuestKind.Extract, 3), Want(QuestKind.DefeatRaiders, 3), Want(QuestKind.HandIn, 3, "electronics") }, ("metal", 8)),
                Rank(new[] { "pack_big", "ridge_dmr", "dustline_ar", "plasma_rifle", "rail_gun" }, 2000,
                    new[] { Want(QuestKind.Extract, 5), Want(QuestKind.DefeatBoss, 1) }, ("metal", 15), ("electronics", 6)),
            };
            stock.SetRanks("quartermaster", ranks);
            EditorUtility.SetDirty(stock);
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
