using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Every PNG in the icon folders becomes a Sprite (512 px, no mip maps, clamped), so new icons work right after copying them in.
    public class IconImportPostprocessor : AssetPostprocessor
    {
        static bool IsIcon(string path) =>
            path.EndsWith(".png") &&
            (path.StartsWith("Assets/_Project/Resources/Icons/") || path.StartsWith("Assets/_Project/UI/Icons/"));

        void OnPreprocessTexture()
        {
            // 9-slice art for the UI: plain textures, sharp, uncompressed
            if (assetPath.StartsWith("Assets/_Project/Resources/UI/") && assetPath.EndsWith(".png"))
            {
                var ui = (TextureImporter)assetImporter;
                ui.textureType = TextureImporterType.Default;
                ui.mipmapEnabled = false;
                ui.alphaIsTransparency = true;
                ui.wrapMode = TextureWrapMode.Clamp;
                ui.filterMode = FilterMode.Bilinear;
                ui.npotScale = TextureImporterNPOTScale.None;
                ui.maxTextureSize = assetPath.EndsWith("/world_map.png") ? 2048 : 1024;
                ui.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }

            if (!IsIcon(assetPath))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}
