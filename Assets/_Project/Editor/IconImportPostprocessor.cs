using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Every PNG in the icon folders becomes a Sprite (clamped, with mip maps), so new icons work right after copying them in.
    // Its size is set by PictureSizes.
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

            // the painted grounds and signs of the camp: atlases with soft edges, read at an angle and from far away
            if (assetPath == "Assets/_Project/Resources/Camp/CampQuarters.png" || assetPath == "Assets/_Project/Resources/Camp/CampSigns.png"
                || assetPath == "Assets/_Project/Resources/Camp/UpgradeBar.png")
            {
                var atlas = (TextureImporter)assetImporter;
                atlas.textureType = TextureImporterType.Default;
                atlas.mipmapEnabled = true;
                atlas.alphaIsTransparency = true;
                atlas.wrapMode = TextureWrapMode.Clamp;
                atlas.filterMode = FilterMode.Trilinear;
                atlas.maxTextureSize = 2048;
                atlas.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }

            if (!IsIcon(assetPath))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // most icons are shown at a quarter of their size: without mip maps their edges turn jagged there
            importer.mipmapEnabled = true;
            importer.mipMapBias = -0.5f;
            // a low texture quality must not blur them
            importer.ignoreMipmapLimit = true;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}
