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
            { "Ground_WaterDeep", ("water", new Color(0.7f, 0.78f, 0.84f)) },
            { "Floor_Planks", ("planks", Color.white) },
            { "Floor_Tiles", ("tiles", Color.white) },
            { "Floor_Concrete", ("concrete", Color.white) },
            { "Valeria_Meadow", ("meadow", new Color(1f, 0.96f, 0.9f)) },
            { "Valeria_Garden", ("dirt", new Color(0.82f, 0.82f, 0.8f)) },
            { "Valeria_Road", ("asphalt", new Color(1f, 0.95f, 0.88f)) },
            { "Valeria_Verge", ("trampled", Color.white) },
            { "Valeria_Trampled", ("trampled", new Color(0.96f, 0.93f, 0.9f)) },
            { "Valeria_Dirt", ("dirt", Color.white) },
            { "Valeria_Cobbles", ("cobbles", Color.white) },
            { "Valeria_Wheat", ("field", new Color(1f, 0.97f, 0.9f)) },
            { "Valeria_Water", ("water", new Color(0.95f, 1f, 0.95f)) },
            { "Valeria_WaterDeep", ("water", new Color(0.66f, 0.76f, 0.76f)) },
            // Harvest Fields: dry and golden
            { "Harvest_Meadow", ("meadow", new Color(1.12f, 1f, 0.72f)) },
            { "Harvest_WheatSoil", ("dirt", new Color(1.05f, 0.92f, 0.7f)) },
            { "Harvest_Stubble", ("field", new Color(1.12f, 0.98f, 0.72f)) },
            { "Harvest_CornSoil", ("dirt", new Color(0.76f, 0.7f, 0.6f)) },
            { "Harvest_Strip", ("lawn", new Color(1.1f, 0.95f, 0.7f)) },
            { "Harvest_Gravel", ("gravel", new Color(1.06f, 0.98f, 0.84f)) },
            { "Harvest_Concrete", ("concrete", new Color(1f, 0.96f, 0.86f)) },
            { "Harvest_Cobbles", ("cobbles", new Color(1.04f, 0.96f, 0.82f)) },
            { "Harvest_Threshing", ("trampled", new Color(1.14f, 0.98f, 0.7f)) },
            { "Harvest_Garden", ("dirt", new Color(0.82f, 0.78f, 0.7f)) },
            { "Harvest_Dirt", ("dirt", new Color(1.08f, 0.98f, 0.82f)) },
            { "Harvest_Road", ("asphalt", new Color(1.04f, 0.97f, 0.86f)) },
            { "Harvest_Verge", ("trampled", new Color(1.05f, 0.95f, 0.78f)) },
            { "Harvest_Water", ("water", new Color(1f, 0.98f, 0.86f)) },
            { "Harvest_Ballast", ("gravel", new Color(0.8f, 0.76f, 0.7f)) },
            // Tungelheim Depot: a wet evening, dark ballast, coal and shining cobbles
            { "Depot_Meadow", ("meadow", new Color(0.86f, 0.92f, 0.84f)) },
            { "Depot_Garden", ("dirt", new Color(0.74f, 0.72f, 0.7f)) },
            { "Depot_Gravel", ("gravel", new Color(0.74f, 0.72f, 0.72f)) },
            { "Depot_Coal", ("gravel", new Color(0.36f, 0.36f, 0.39f)) },
            { "Depot_Ballast", ("gravel", new Color(0.62f, 0.6f, 0.59f)) },
            { "Depot_Yard", ("cobbles", new Color(0.82f, 0.8f, 0.78f)) },
            { "Depot_Square", ("cobbles", new Color(1f, 0.95f, 0.88f)) },
            { "Depot_Tiles", ("tiles", new Color(0.86f, 0.9f, 0.86f)) },
            { "Depot_Asphalt", ("asphalt", new Color(0.86f, 0.87f, 0.92f)) },
            { "Depot_Road", ("asphalt", new Color(0.8f, 0.82f, 0.88f)) },
            { "Depot_Verge", ("trampled", new Color(0.8f, 0.82f, 0.78f)) },
            { "Depot_Dirt", ("dirt", new Color(0.82f, 0.8f, 0.79f)) },
            { "Depot_Puddle", ("water", new Color(0.8f, 0.86f, 0.95f)) },
            // Blackpine Forest: blue snow, trodden ways, grey ice
            { "Forest_Snow", ("snow", Color.white) },
            { "Forest_Deep", ("snow", new Color(1.04f, 1.04f, 1.05f)) },
            { "Forest_Packed", ("snow_packed", new Color(1.02f, 1.02f, 1.04f)) },
            { "Forest_Path", ("snow_packed", new Color(0.9f, 0.88f, 0.87f)) },
            { "Forest_Edge", ("snow", new Color(0.93f, 0.95f, 0.98f)) },
            { "Forest_Road", ("snow_packed", new Color(0.8f, 0.8f, 0.84f)) },
            { "Forest_Rut", ("snow_packed", new Color(0.64f, 0.62f, 0.64f)) },
            { "Forest_Needles", ("snow_needles", Color.white) },
            { "Forest_Ice", ("ice", Color.white) },
            { "Forest_Run", ("ice", new Color(1.12f, 1.08f, 1.05f)) },
            { "Forest_Frost", ("snow", new Color(1.05f, 1.07f, 1.1f)) },
            // Old Tungelheim: warm stone after the rain, grey setts in the streets
            { "OldTown_Paving", ("sidewalk", new Color(0.98f, 0.91f, 0.8f)) },
            { "OldTown_Street", ("cobbles", new Color(0.78f, 0.75f, 0.73f)) },
            { "OldTown_Square", ("cobbles", new Color(1.05f, 0.94f, 0.79f)) },
            { "OldTown_Court", ("cobbles", new Color(0.88f, 0.86f, 0.85f)) },
            { "OldTown_Lawn", ("lawn", new Color(1.05f, 0.94f, 0.72f)) },
            { "OldTown_Gutter", ("gravel", new Color(0.58f, 0.56f, 0.55f)) },
            { "OldTown_Puddle", ("water", new Color(0.86f, 0.9f, 0.95f)) },
            // Checkpoint Zero: grey, wet and worn in the west, green in the strip, warm and tidy in the east
            { "Checkpoint_Meadow", ("meadow", new Color(0.88f, 0.94f, 0.86f)) },
            { "Checkpoint_MeadowDark", ("meadow", new Color(0.76f, 0.84f, 0.76f)) },
            { "Checkpoint_Road", ("asphalt", new Color(0.8f, 0.83f, 0.88f)) },
            { "Checkpoint_Worn", ("asphalt", new Color(0.68f, 0.71f, 0.76f)) },
            { "Checkpoint_Repair", ("asphalt", new Color(0.58f, 0.6f, 0.65f)) },
            { "Checkpoint_Concrete", ("concrete", new Color(0.86f, 0.89f, 0.92f)) },
            { "Checkpoint_Cobbles", ("cobbles", new Color(0.78f, 0.81f, 0.86f)) },
            { "Checkpoint_Mud", ("dirt", new Color(0.8f, 0.78f, 0.75f)) },
            { "Checkpoint_Trodden", ("trampled", new Color(0.84f, 0.84f, 0.8f)) },
            { "Checkpoint_Path", ("dirt", new Color(0.86f, 0.83f, 0.78f)) },
            { "Checkpoint_Puddle", ("water", new Color(0.82f, 0.88f, 0.96f)) },
            { "Checkpoint_Strip", ("meadow", new Color(1.04f, 1.12f, 0.82f)) },
            { "Checkpoint_StripDark", ("meadow", new Color(0.88f, 1f, 0.72f)) },
            { "Checkpoint_Flattened", ("trampled", new Color(1.08f, 1.1f, 0.86f)) },
            { "Checkpoint_Patrol", ("dirt", new Color(1.04f, 0.97f, 0.84f)) },
            { "Checkpoint_Bank", ("gravel", new Color(0.92f, 0.94f, 0.88f)) },
            { "Checkpoint_Water", ("water", new Color(0.92f, 1.08f, 1.05f)) },
            { "Checkpoint_WaterDeep", ("water", new Color(0.68f, 0.86f, 0.9f)) },
            { "Checkpoint_Quay", ("sidewalk", new Color(1.04f, 1f, 0.92f)) },
            { "Checkpoint_Lawn", ("lawn", new Color(1.04f, 1.06f, 0.86f)) },
            { "Checkpoint_LawnLight", ("lawn", new Color(1.14f, 1.14f, 0.92f)) },
            { "Checkpoint_Paving", ("sidewalk", new Color(1.08f, 1f, 0.86f)) },
            { "Checkpoint_Street", ("cobbles", new Color(1.12f, 1.03f, 0.88f)) },
            { "Checkpoint_StreetEdge", ("sidewalk", new Color(1.14f, 1.08f, 0.96f)) },
            // Rust Harbor: wet concrete and rust, warm sand in the south west, a dark green floor under the forest
            { "Harbor_Slab", ("concrete", new Color(0.8f, 0.83f, 0.85f)) },
            { "Harbor_SlabDark", ("concrete", new Color(0.68f, 0.72f, 0.75f)) },
            { "Harbor_Quay", ("sidewalk", new Color(0.86f, 0.9f, 0.92f)) },
            { "Harbor_Cobbles", ("cobbles", new Color(0.8f, 0.86f, 0.9f)) },
            { "Harbor_Paving", ("cobbles", new Color(0.86f, 0.76f, 0.86f)) },
            { "Harbor_Asphalt", ("asphalt", new Color(0.82f, 0.86f, 0.92f)) },
            { "Harbor_Gravel", ("gravel", new Color(0.9f, 0.86f, 0.82f)) },
            { "Harbor_Sand", ("snow_packed", new Color(1.02f, 0.87f, 0.6f)) },
            { "Harbor_SandDark", ("snow_packed", new Color(0.92f, 0.77f, 0.52f)) },
            { "Harbor_WetSand", ("snow_packed", new Color(0.74f, 0.64f, 0.47f)) },
            { "Harbor_Soil", ("dirt", new Color(0.86f, 0.8f, 0.7f)) },
            { "Harbor_Moss", ("meadow", new Color(0.72f, 0.98f, 0.62f)) },
            { "Harbor_MossDark", ("meadow", new Color(0.56f, 0.8f, 0.5f)) },
            { "Harbor_Path", ("dirt", new Color(0.78f, 0.7f, 0.6f)) },
            { "Harbor_Track", ("trampled", new Color(0.86f, 0.84f, 0.8f)) },
            { "Harbor_StreetEdge", ("sidewalk", new Color(0.9f, 0.9f, 0.92f)) },
            { "Harbor_Street", ("asphalt", new Color(0.72f, 0.75f, 0.82f)) },
            { "Harbor_AnchorStreet", ("cobbles", new Color(0.66f, 0.6f, 0.72f)) },
            { "Harbor_Puddle", ("water", new Color(0.8f, 0.92f, 0.98f)) },
            { "Harbor_Planks", ("planks", new Color(0.92f, 0.86f, 0.78f)) },
            { "Harbor_Water", ("water", new Color(0.62f, 1.08f, 1.04f)) },
            { "Harbor_WaterDeep", ("water", new Color(0.42f, 0.84f, 0.86f)) },
            // Kestrel Quarry: warm pale limestone, the same grain as trodden snow
            { "Quarry_Stone", ("snow_packed", new Color(1.01f, 0.9f, 0.71f)) },
            { "Quarry_Terrace", ("snow_packed", new Color(1.06f, 0.96f, 0.78f)) },
            { "Quarry_Rim", ("snow_packed", new Color(1.02f, 0.94f, 0.7f)) },
            { "Quarry_Dust", ("snow", new Color(1.02f, 0.93f, 0.76f)) },
            { "Quarry_Dry", ("meadow", new Color(1.5f, 1.2f, 1.05f)) },
            { "Quarry_Gravel", ("gravel", new Color(1.5f, 1.42f, 1.24f)) },
            { "Quarry_Edge", ("snow_packed", new Color(0.93f, 0.82f, 0.64f)) },
            { "Quarry_Path", ("snow_packed", new Color(0.9f, 0.79f, 0.61f)) },
            { "Quarry_Road", ("snow_packed", new Color(0.84f, 0.73f, 0.56f)) },
            { "Quarry_Rut", ("snow_packed", new Color(0.73f, 0.62f, 0.47f)) },
            { "Quarry_Bed", ("snow_packed", new Color(0.62f, 0.74f, 0.6f)) },
            { "Quarry_HeapFine", ("gravel", new Color(1.85f, 1.8f, 1.6f)) },
            { "Quarry_Water", ("water", new Color(1.05f, 1.85f, 1.65f)) },
            { "Quarry_WaterDeep", ("water", new Color(0.62f, 1.42f, 1.36f)) },
            // Signal Mountain: a green foot, more stone with every level, the summit nearly bare
            { "Signal_Ground_0", ("meadow", new Color(1f, 1.04f, 0.86f)) },
            { "Signal_Ground_1", ("meadow", new Color(1.1f, 1.08f, 0.92f)) },
            { "Signal_Ground_2", ("meadow", new Color(1.2f, 1.12f, 1.04f)) },
            { "Signal_Ground_3", ("meadow", new Color(1.32f, 1.16f, 1.22f)) },
            { "Signal_Ground_4", ("snow_packed", new Color(0.92f, 0.88f, 0.76f)) },
            { "Signal_Bare", ("gravel", new Color(1.12f, 1.14f, 1.1f)) },
            { "Signal_Dry", ("meadow", new Color(1.2f, 1.11f, 0.87f)) },
            { "Signal_DryRim", ("meadow", new Color(1.12f, 1.08f, 0.88f)) },
            { "Signal_Dark", ("meadow", new Color(0.91f, 0.99f, 0.78f)) },
            { "Signal_DarkRim", ("meadow", new Color(0.98f, 1.02f, 0.83f)) },
            { "Signal_DryHigh", ("meadow", new Color(1.35f, 1.16f, 0.96f)) },
            { "Signal_DryHighRim", ("meadow", new Color(1.3f, 1.15f, 1.04f)) },
            { "Signal_DarkHigh", ("meadow", new Color(1.08f, 1.05f, 0.92f)) },
            { "Signal_DarkHighRim", ("meadow", new Color(1.17f, 1.1f, 1.02f)) },
            { "Signal_Edge", ("trampled", new Color(1.02f, 1f, 0.86f)) },
            { "Signal_Path", ("dirt", new Color(1.1f, 1.2f, 1.22f)) },
            { "Signal_Road", ("gravel", new Color(1.2f, 1.12f, 1f)) },
            { "Signal_Paved", ("concrete", new Color(1.42f, 1.4f, 1.3f)) },
            { "Signal_Kerb", ("concrete", new Color(1f, 1f, 0.98f)) },
            { "Signal_Line", ("concrete", new Color(2.1f, 2.05f, 1.9f)) },
            { "Signal_LineRed", ("concrete", new Color(1.7f, 0.6f, 0.48f)) },
            { "Signal_Shore", ("gravel", new Color(1.28f, 1.22f, 1.04f)) },
            { "Signal_Water", ("water", new Color(0.72f, 1.02f, 1.1f)) },
            // the works: cold and sooty
            { "Industrial_Asphalt", ("asphalt", new Color(1.03f, 1.03f, 1.06f)) },
            { "Industrial_Road", ("concrete", new Color(0.8f, 0.83f, 0.88f)) },
            { "Industrial_Concrete", ("concrete", new Color(0.98f, 0.99f, 1.03f)) },
            { "Industrial_Scale", ("concrete", new Color(0.95f, 0.83f, 0.78f)) },
            { "Industrial_Cobbles", ("cobbles", new Color(0.92f, 0.95f, 1.01f)) },
            { "Industrial_Gravel", ("gravel", new Color(0.92f, 0.9f, 0.9f)) },
            { "Industrial_Dirt", ("dirt", new Color(0.79f, 0.82f, 0.95f)) },
            { "Industrial_Slag", ("gravel", new Color(0.63f, 0.63f, 0.71f)) },
            { "Industrial_Floor", ("concrete", new Color(0.9f, 0.9f, 0.9f)) },
            { "Industrial_Tiles", ("tiles", new Color(0.83f, 0.87f, 0.9f)) },
            { "Industrial_Planks", ("planks", new Color(0.83f, 0.87f, 0.96f)) },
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

        // Boards, tiles or concrete on the floor of a building: the top of its slab once more, a hair above it, painted.
        // Call after BuildingFloors.Lower and before the building is merged.
        public static void LayFloor(GameObject building, float yaw, string kind, System.Action<Mesh> store)
        {
            Material material = FloorMaterial(kind);
            if (material == null)
                return;
            Quaternion turn = Quaternion.Euler(0f, -yaw, 0f);
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            foreach (MeshFilter filter in building.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("Floor") || !filter.TryGetComponent(out MeshRenderer slab) || Mathf.Abs(slab.bounds.max.y - building.transform.position.y - MapFloor.Top) > 0.004f)
                    continue;
                Mesh mesh = filter.sharedMesh;
                Vector3[] own = mesh.vertices;
                int[] triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = filter.transform.TransformPoint(own[triangles[i]]), b = filter.transform.TransformPoint(own[triangles[i + 1]]), c = filter.transform.TransformPoint(own[triangles[i + 2]]);
                    if (Vector3.Cross(b - a, c - a).normalized.y < 0.9f)
                        continue;
                    foreach (Vector3 p in new[] { a, b, c })
                    {
                        vertices.Add(p + Vector3.up * 0.002f);
                        Vector3 local = turn * p;
                        uv.Add(new Vector2(local.x, local.z) / TileMeters);
                    }
                }
            }

            if (vertices.Count == 0)
                return;
            var floor = new Mesh { name = "Chunk Floor " + building.name };
            floor.SetVertices(vertices);
            floor.SetNormals(vertices.ConvertAll(_ => Vector3.up));
            floor.SetUVs(0, uv);
            floor.SetTriangles(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0, vertices.Count)), 0);
            floor.RecalculateBounds();
            store(floor);
            var go = new GameObject(floor.name);
            go.transform.SetParent(building.transform.parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = floor;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static Material FloorMaterial(string kind)
        {
            string name = "Floor_Planks";
            foreach (string word in new[] { "Barn", "Garage", "Shed", "Machine", "Post", "Ruin", "Fire", "Tower", "Bunker" })
                if (kind.Contains(word))
                    name = "Floor_Concrete";
            foreach (string word in new[] { "Shop", "Market", "Store", "Gas", "School", "Clinic", "Hospital", "Customs" })
                if (kind.Contains(word))
                    name = "Floor_Tiles";
            string path = "Assets/_Project/Art/Materials/Floors/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            return Dress(material) ? material : null;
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

        // A material of its own for ground that is not in the list above (MapBorderBuilder).
        public static Material Paint(string path, string texture, Color tint)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            if (!Dress(material, (texture, tint)))
                Debug.LogError($"No ground texture {texture} for {path}");
            return material;
        }

        static bool Dress(Material material) => material != null && Looks.TryGetValue(material.name, out var look) && Dress(material, look);

        static bool Dress(Material material, (string texture, Color tint) look)
        {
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
