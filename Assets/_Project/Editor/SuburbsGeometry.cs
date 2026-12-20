using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // The ground of Tungelheim Suburbs: grass with patches (square, parking lots, gardens, field), road and path bands
    // with curbs, the blockers, the invisible edge, and the greybox walls and boxes everything falls back to.
    // Ground meshes are named "Ground ..." so the OcclusionFader leaves them alone; only the base slab has a collider.
    public static class SuburbsGeometry
    {
        public const string MaterialFolder = "Assets/_Project/Art/Materials/Suburbs";
        const string RoadMeshAsset = "Assets/_Project/Art/Models/Suburbs/Generated/SuburbsGround.asset";
        public const float WallThickness = 0.3f;

        static Mesh firstMesh;

        public static void BuildGround(Transform level)
        {
            float size = SuburbsLayout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Material("Ground_Grass", new Color(0.42f, 0.47f, 0.26f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            firstMesh = null;
            AssetDatabase.DeleteAsset(RoadMeshAsset);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RoadMeshAsset));

            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                Quad(level, "Ground Garden " + plot.Id, plot.Area, 0.006f, Material("Ground_Garden", new Color(0.47f, 0.55f, 0.28f)));

            foreach (SuburbsLayout.Patch patch in SuburbsLayout.Patches)
                Quad(level, "Ground " + patch.Id, patch.Area, 0.008f, PatchMaterial(patch.Kind));

            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
            {
                if (road.Kind == RoadKind.Street)
                {
                    Band(level, $"Ground Curb {road.Id}", road.Points, road.Width + 0.8f, 0.012f, Material("Ground_Curb", new Color(0.62f, 0.6f, 0.55f)));
                    Band(level, $"Ground Road {road.Id}", road.Points, road.Width, 0.016f, Material("Ground_Asphalt", new Color(0.29f, 0.29f, 0.3f)));
                }
                else
                {
                    Band(level, $"Ground Path {road.Id}", road.Points, road.Width, 0.014f, Material("Ground_Dirt", new Color(0.55f, 0.45f, 0.32f)));
                }
            }

            AssetDatabase.SaveAssets();
        }

        static Material PatchMaterial(PatchKind kind)
        {
            switch (kind)
            {
                case PatchKind.Paving: return Material("Ground_Paving", new Color(0.6f, 0.56f, 0.5f));
                case PatchKind.Asphalt: return Material("Ground_Asphalt", new Color(0.29f, 0.29f, 0.3f));
                case PatchKind.Field: return Material("Ground_Field", new Color(0.62f, 0.55f, 0.3f));
                default: return Material("Ground_Garden", new Color(0.47f, 0.55f, 0.28f));
            }
        }

        static void Quad(Transform level, string name, Rect area, float height, Material material)
        {
            var points = new[] { new Vector2(area.center.x, area.yMin), new Vector2(area.center.x, area.yMax) };
            Band(level, name, points, area.width, height, material);
        }

        static void Band(Transform level, string name, Vector2[] points, float width, float height, Material material)
        {
            RoadMesh.Strip(points, width, out Vector3[] vertices, out int[] triangles);
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < normals.Length; i++)
                normals[i] = Vector3.up;

            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles, normals = normals };
            mesh.RecalculateBounds();
            if (firstMesh == null)
            {
                firstMesh = mesh;
                AssetDatabase.CreateAsset(mesh, RoadMeshAsset);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, firstMesh);
            }

            var go = new GameObject(name);
            go.transform.SetParent(level, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ----- blockers and edge -----

        public static void BuildBlockers(Transform level)
        {
            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
            {
                Rect r = b.Area;
                if (b.Id == "pond")
                {
                    // a low invisible wall keeps people out, the water is a flat band
                    Slab(level, "pond", r.center.x, r.center.y, r.width, r.height, 0.8f, Material("Ground_Water", new Color(0.24f, 0.38f, 0.42f)))
                        .GetComponent<Renderer>().enabled = false;
                    Quad(level, "Ground Water", r, 0.02f, Material("Ground_Water", new Color(0.24f, 0.38f, 0.42f)));
                }
                else if (b.Id.StartsWith("fence"))
                {
                    Slab(level, b.Id, r.center.x, r.center.y, r.width, r.height, 2.2f, Material("Greybox_Fence", new Color(0.45f, 0.45f, 0.42f)));
                }
                else if (b.Id == "rail_embankment")
                {
                    Slab(level, b.Id, r.center.x, r.center.y, r.width, r.height, 1.4f, Material("Greybox_Gravel", new Color(0.5f, 0.47f, 0.42f)));
                }
                else
                {
                    GameObject slab = Slab(level, b.Id, r.center.x, r.center.y, r.width, r.height, 1f, Material("Greybox_Stone", new Color(0.62f, 0.6f, 0.56f)));
                    // a kit model of the same name stands in it (the fountain), the box only blocks
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(char.ToUpper(b.Id[0]) + b.Id.Substring(1))) != null)
                        slab.GetComponent<Renderer>().enabled = false;
                }
            }
        }

        public static void BuildBoundary(Transform level)
        {
            float h = SuburbsLayout.Half, span = h * 2f + 2f;
            var sides = new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) };
            foreach (var (name, x, z, sx, sz) in sides)
                Slab(level, "Boundary_" + name, x, z, sx, sz, 4f, Material("Greybox_Wall", Color.grey)).GetComponent<Renderer>().enabled = false;
        }

        // ----- greybox pieces -----

        // four walls, the front one (local +z) with a door gap in the middle, no roof (the greybox is looked into from
        // above). The walls hang under one object that carries the position and the turn.
        public static GameObject BuildHollow(Transform parent, string id, Vector3 center, Vector2 size, float yaw, float h, float door)
        {
            Material material = Material("Greybox_Wall", new Color(0.62f, 0.6f, 0.56f));
            var group = new GameObject(id).transform;
            group.SetParent(parent, false);
            group.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            float t = WallThickness, hx = size.x * 0.5f, hz = size.y * 0.5f;

            Slab(group, id + "_Back", 0f, -hz + t * 0.5f, size.x, t, h, material);
            Slab(group, id + "_Left", -hx + t * 0.5f, 0f, t, size.y, h, material);
            Slab(group, id + "_Right", hx - t * 0.5f, 0f, t, size.y, h, material);
            float piece = (size.x - door) * 0.5f;
            Slab(group, id + "_Front_a", -hx + piece * 0.5f, hz - t * 0.5f, piece, t, h, material);
            Slab(group, id + "_Front_b", hx - piece * 0.5f, hz - t * 0.5f, piece, t, h, material);
            return group.gameObject;
        }

        // a solid box that is never walkable, not even on its top, so no NavMesh islands form on roofs and walls
        public static GameObject Slab(Transform parent, string name, float cx, float cz, float sx, float sz, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(cx, height * 0.5f, cz);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(sx, height, sz);
            go.GetComponent<Renderer>().sharedMaterial = material;
            NotWalkable(go);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        public static void NotWalkable(GameObject go)
        {
            var modifier = go.GetComponent<NavMeshModifier>() ?? go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // built-in "Not Walkable"
        }

        public static Material Material(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            System.IO.Directory.CreateDirectory(MaterialFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
