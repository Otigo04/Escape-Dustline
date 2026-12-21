using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Import settings of the camp ground picture (with and without grid lines). The picture itself is painted by
    // tools/textures/camp_ground.py; it covers the whole plot of 32 x 32 m once.
    // Run after painting it anew, if the settings got lost: Dustline > Import Base Ground Textures.
    public static class BaseGroundTextureBuilder
    {
        const string Folder = "Assets/_Project/Resources/Textures";

        [MenuItem("Dustline/Import Base Ground Textures")]
        public static void Build()
        {
            foreach (string path in new[] { Folder + "/BaseGround_Grid.png", Folder + "/BaseGround_Flat.png" })
            {
                AssetDatabase.ImportAsset(path);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                {
                    Debug.LogError($"{path} is missing, run tools/textures/camp_ground.py.");
                    continue;
                }

                // clamp: the picture does not repeat, its opposite edges must not bleed into each other
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            Debug.Log("Base ground textures imported.");
        }
    }
}
