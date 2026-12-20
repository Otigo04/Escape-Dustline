using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Creates the binary container for generated meshes (SuburbsMeshStore) and adds meshes to it.
    public static class SuburbsAssetStore
    {
        public static SuburbsMeshStore Create(string path)
        {
            AssetDatabase.DeleteAsset(path);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var store = ScriptableObject.CreateInstance<SuburbsMeshStore>();
            store.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(store, path);
            return store;
        }

        public static void Add(SuburbsMeshStore store, Mesh mesh) => AssetDatabase.AddObjectToAsset(mesh, store);
    }
}
