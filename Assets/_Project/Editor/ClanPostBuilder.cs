using Dustline.BaseBuilding;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The Clan Post: a small building that opens the clan (Shop > Build). Safe to run again.
    // Model and shop icon come from tools/blender/camp/clan_post.py. The place equals its slot in Hub.CampQuarters.
    public static class ClanPostBuilder
    {
        const string Path = "Assets/_Project/ScriptableObjects/Base/Buildings/Building_ClanPost.asset";

        [MenuItem("Dustline/Build Clan Post")]
        public static void Build()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PlaceableCatalog>("Assets/_Project/Resources/PlaceableCatalog.asset");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Hub/clan_post.fbx");
            if (catalog == null || model == null || !Hub.CampQuarters.TryGetSlot("clan_post", out Hub.CampQuarters.Quarter quarter, out Hub.CampQuarters.Slot slot))
            {
                Debug.LogError("Clan Post: the catalog, the model or the slot is missing.");
                return;
            }

            var building = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(Path);
            if (building == null)
            {
                building = ScriptableObject.CreateInstance<BuildingDefinition>();
                AssetDatabase.CreateAsset(building, Path);
            }
            var so = new SerializedObject(building);
            so.FindProperty("id").stringValue = "clan_post";
            so.FindProperty("displayName").stringValue = "Clan Post";
            so.FindProperty("width").intValue = 3;
            so.FindProperty("depth").intValue = 3;
            so.FindProperty("height").floatValue = 3.2f;
            so.FindProperty("color").colorValue = new Color(0.65f, 0.2f, 0.16f);
            so.FindProperty("model").objectReferenceValue = model;
            so.FindProperty("defaultX").intValue = quarter.Anchor.x + slot.Cell.x;
            so.FindProperty("defaultZ").intValue = quarter.Anchor.y + slot.Cell.y;
            so.FindProperty("defaultRotation").intValue = slot.Rotation;
            so.FindProperty("coinCost").intValue = 50;
            so.FindProperty("purpose").stringValue = "Your clan, its members and the chat.";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(building);

            var catalogSo = new SerializedObject(catalog);
            SerializedProperty list = catalogSo.FindProperty("buildings");
            bool listed = false;
            for (int i = 0; i < list.arraySize; i++)
                listed |= list.GetArrayElementAtIndex(i).objectReferenceValue == building;
            if (!listed)
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = building;
            }
            catalogSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("Clan Post built.");
        }
    }
}
