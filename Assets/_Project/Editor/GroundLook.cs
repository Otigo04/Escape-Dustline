using System.Collections.Generic;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Paints the ground: the materials of the flat ground meshes get tiling textures (tools/textures/ground.py), laid out
    // in world x/z so all surfaces of one kind join without a seam. A soft cloud texture at another scale lies over it
    // as detail map and hides the repetition.
    public static class GroundLook
    {
        const string Folder = "Assets/_Project/Art/Textures/Ground/";
        const float TileMeters = 12f, CloudMeters = 43f;

        static readonly Dictionary<string, (string texture, Color tint)> Looks = new Dictionary<string, (string, Color)>
        {
            { "Ground_Grass", ("meadow", new Color(1f, 1f, 0.98f)) },
            { "Ground_Garden", ("lawn", Color.white) },
            { "Ground_Asphalt", ("asphalt", Color.white) },
            { "Ground_Paving", ("cobbles", Color.white) },
            { "Ground_Sidewalk", ("sidewalk", Color.white) },
            { "Ground_Curb", ("gravel", new Color(1f, 0.98f, 0.94f)) },
            { "Ground_Dirt", ("dirt", Color.white) },
            { "Ground_Field", ("field", Color.white) },
            { "Ground_Gravel", ("gravel", Color.white) },
            { "Ground_Water", ("water", Color.white) },
            { "Valeria_Meadow", ("meadow", new Color(1f, 0.96f, 0.9f)) },
            { "Valeria_Garden", ("dirt", new Color(0.82f, 0.82f, 0.8f)) },
            { "Valeria_Road", ("asphalt", new Color(1f, 0.95f, 0.88f)) },
            { "Valeria_Verge", ("trampled", Color.white) },
            { "Valeria_Trampled", ("trampled", new Color(0.96f, 0.93f, 0.9f)) },
            { "Valeria_Dirt", ("dirt", Color.white) },
            { "Valeria_Cobbles", ("cobbles", Color.white) },
            { "Valeria_Wheat", ("field", new Color(1f, 0.97f, 0.9f)) },
            { "Valeria_Water", ("water", new Color(0.95f, 1f, 0.95f)) },
        };

        // Call after the ground meshes of a level exist; store keeps the new mesh of the base slab.
        public static void Apply(Transform level, System.Action<Mesh> store)
        {
            foreach (MeshRenderer renderer in level.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.name.StartsWith("Ground") || !Dress(renderer.sharedMaterial))
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (renderer.name == "Ground")
                {
                    // the slab is a scaled cube: only its top is ever seen, as a plane with the same scale
                    filter.sharedMesh = Top();
                    store(filter.sharedMesh);
                }

                LayOut(filter.sharedMesh, filter.transform.localToWorldMatrix);
                EditorUtility.SetDirty(filter.sharedMesh);
            }
        }

        // The textured material a mark of the ground detail is made of, null: a plain palette color.
        public static Material MaterialOf(GroundMark mark, bool valeria)
        {
            string name;
            switch (mark)
            {
                case GroundMark.GrassLight:
                case GroundMark.GrassDark: name = valeria ? "Valeria/Valeria_Meadow" : "Suburbs/Ground_Grass"; break;
                case GroundMark.Dirt:
                case GroundMark.Mud: name = valeria ? "Valeria/Valeria_Dirt" : "Suburbs/Ground_Dirt"; break;
                default: return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/" + name + ".mat");
            return material != null && Dress(material) ? material : null;
        }

        // Texture coordinates from the place in the world.
        public static void LayOut(Mesh mesh, Matrix4x4 toWorld)
        {
            Vector3[] vertices = mesh.vertices;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                Vector3 p = toWorld.MultiplyPoint3x4(vertices[i]);
                uv[i] = new Vector2(p.x, p.z) / TileMeters;
            }

            mesh.uv = uv;
        }

        static bool Dress(Material material)
        {
            if (material == null || !Looks.TryGetValue(material.name, out var look))
                return false;
            Texture2D texture = Load(look.texture), clouds = Load("macro");
            if (texture == null || clouds == null)
                return false;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", look.tint);
            material.SetFloat("_Smoothness", look.texture == "water" ? 0.6f : 0f);
            material.SetTexture("_DetailAlbedoMap", clouds);
            material.SetTextureScale("_DetailAlbedoMap", Vector2.one * (TileMeters / CloudMeters));
            material.SetFloat("_DetailAlbedoMapScale", 1f);
            material.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(material);
            return true;
        }

        static Texture2D Load(string name)
        {
            string path = Folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return null;
            bool data = name == "macro";
            if (importer.wrapMode != TextureWrapMode.Repeat || importer.anisoLevel != 4 || importer.sRGBTexture == data || importer.maxTextureSize != (data ? 256 : 1024))
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.sRGBTexture = !data;
                importer.maxTextureSize = data ? 256 : 1024;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Mesh Top() => new Mesh
        {
            name = "Ground Top",
            vertices = new[] { new Vector3(-0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, -0.5f) },
            normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
    }
}
