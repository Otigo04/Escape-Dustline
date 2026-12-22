using Dustline.BaseBuilding;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The three dealers' stalls: buildings the player puts up to sell loot (Shop > Trading). Safe to run again.
    // Models and shop icons come from tools/blender/camp/stalls.py (Art/Models/Hub/dealer_*.fbx, Resources/Icons/bld_*_dealer.png).
    // Without the model the stall falls back to the Trader Post model.
    public static class DealerContentBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects/Base/Buildings";

        static readonly (string id, string name, int coins, string purpose, int x, int z, int rotation, string model)[] Dealers =
        {
            ("weapon_dealer", "Weapon Dealer", 120, "Guns from sawed-off to rail gun. Buys yours.", 12, 12, 0, "dealer_weapon"),
            ("armor_dealer", "Armor Dealer", 120, "Armor and packs, plated up. Buys yours.", 7, 12, 0, "dealer_armor"),
            ("scrap_dealer", "Scrap Dealer", 80, "Scrap, parts and swaps. Goods for goods.", 25, 7, 1, "dealer_scrap"),
        };

        [MenuItem("Dustline/Build Dealers")]
        public static void Build()
        {
            var post = AssetDatabase.LoadAssetAtPath<BuildingDefinition>($"{Root}/Building_TraderPost.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<PlaceableCatalog>("Assets/_Project/Resources/PlaceableCatalog.asset");
            if (post == null || catalog == null)
            {
                Debug.LogError("Dealers: Trader Post or the placeable catalog is missing.");
                return;
            }

            var catalogSo = new SerializedObject(catalog);
            SerializedProperty list = catalogSo.FindProperty("buildings");

            foreach (var (id, name, coins, purpose, x, z, rotation, modelName) in Dealers)
            {
                string path = $"{Root}/Building_{name.Replace(" ", "")}.asset";
                var building = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(path);
                if (building == null)
                {
                    building = ScriptableObject.CreateInstance<BuildingDefinition>();
                    AssetDatabase.CreateAsset(building, path);
                }

                var source = new SerializedObject(post);
                var so = new SerializedObject(building);
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("width").intValue = source.FindProperty("width").intValue;
                so.FindProperty("depth").intValue = source.FindProperty("depth").intValue;
                so.FindProperty("height").floatValue = source.FindProperty("height").floatValue;
                so.FindProperty("color").colorValue = source.FindProperty("color").colorValue;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Art/Models/Hub/{modelName}.fbx");
                so.FindProperty("model").objectReferenceValue = model != null ? model : source.FindProperty("model").objectReferenceValue;
                so.FindProperty("defaultX").intValue = x;
                so.FindProperty("defaultZ").intValue = z;
                so.FindProperty("defaultRotation").intValue = rotation;
                so.FindProperty("coinCost").intValue = coins;
                so.FindProperty("purpose").stringValue = purpose;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(building);

                if (!Listed(list, building))
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = building;
                }
            }

            catalogSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Dealers built: Weapon, Armor and Scrap Dealer are in the shop (Trading).");
        }

        static bool Listed(SerializedProperty list, Object building)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == building)
                    return true;
            return false;
        }
    }
}
