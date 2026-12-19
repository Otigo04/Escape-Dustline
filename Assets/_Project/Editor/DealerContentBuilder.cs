using Dustline.BaseBuilding;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The three dealers' stalls: buildings the player puts up to sell loot (Shop > Trading). Safe to run again.
    // Until they have their own models they look like the Trader Post and use its shop icon (copied under their own name,
    // so a real icon only has to replace the file).
    public static class DealerContentBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects/Base/Buildings";
        const string Icons = "Assets/_Project/Resources/Icons";

        static readonly (string id, string name, int coins, string purpose, int x, int z)[] Dealers =
        {
            ("weapon_dealer", "Weapon Dealer", 120, "Sell the guns you find.", 10, 20),
            ("armor_dealer", "Armor Dealer", 120, "Sell vests, helmets, boots and packs.", 10, 11),
            ("scrap_dealer", "Scrap Dealer", 80, "Sell scrap, parts and valuables.", 26, 11),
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

            foreach (var (id, name, coins, purpose, x, z) in Dealers)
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
                so.FindProperty("model").objectReferenceValue = source.FindProperty("model").objectReferenceValue;
                so.FindProperty("defaultX").intValue = x;
                so.FindProperty("defaultZ").intValue = z;
                so.FindProperty("coinCost").intValue = coins;
                so.FindProperty("purpose").stringValue = purpose;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(building);

                if (!Listed(list, building))
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = building;
                }

                string icon = $"{Icons}/bld_{id}.png";
                if (AssetDatabase.LoadAssetAtPath<Object>(icon) == null)
                    AssetDatabase.CopyAsset($"{Icons}/bld_trader_post.png", icon);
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
