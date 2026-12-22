using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Keeps the APK small. The AI Inference package (it comes with Unity's assistant, the game does not use it) has its
    // shaders in a Resources folder, so every build would carry about 30 MB of them: they are emptied here.
    class InferenceShaderStripper : IPreprocessComputeShaders, IPreprocessShaders
    {
        const string Package = "Packages/com.unity.ai.inference/";

        public int callbackOrder => 0;

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> data)
        {
            if (AssetDatabase.GetAssetPath(shader).StartsWith(Package))
                data.Clear();
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (AssetDatabase.GetAssetPath(shader).StartsWith(Package))
                data.Clear();
        }
    }

    // The size every picture has in the game. Icons are painted with 512 pixels but never shown larger than about 200.
    class PictureSizes : AssetPostprocessor
    {
        const int IconSize = 256;

        static readonly string[] IconFolders = { "Assets/_Project/Resources/Icons/", "Assets/_Project/UI/Icons/" };

        // big pictures that were stored without any compression
        static bool IsBigPicture(string path) =>
            path.StartsWith("Assets/_Project/Resources/Portraits/") ||
            path.StartsWith("Assets/_Project/Resources/UI/map_") || path == "Assets/_Project/Resources/UI/logo.png" ||
            path == "Assets/_Project/Resources/UI/world_map.png";

        static bool IsIcon(string path) => IconFolders.Any(path.StartsWith);

        // crates fill the screen while they are opened
        static int SizeFor(string path) => Path.GetFileName(path).StartsWith("crate_") ? 512 : IconSize;

        void OnPreprocessTexture() => Apply((TextureImporter)assetImporter);

        static bool Apply(TextureImporter importer)
        {
            string path = importer.assetPath;
            if (IsIcon(path) && importer.maxTextureSize != SizeFor(path))
            {
                importer.maxTextureSize = SizeFor(path);
                return true;
            }

            if (IsBigPicture(path) && importer.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                return true;
            }

            return false;
        }

        [MenuItem("Dustline/Shrink Pictures")]
        static void ShrinkAll()
        {
            var changed = new List<string>();
            foreach (string path in AssetDatabase.GetAllAssetPaths())
                if ((IsIcon(path) || IsBigPicture(path)) && AssetImporter.GetAtPath(path) is TextureImporter importer && Apply(importer))
                    changed.Add(path);

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in changed)
                    AssetDatabase.WriteImportSettingsIfDirty(path);
                foreach (string path in changed)
                    AssetDatabase.ImportAsset(path);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            Debug.Log($"[PictureSizes] {changed.Count} pictures changed");
        }
    }
}
