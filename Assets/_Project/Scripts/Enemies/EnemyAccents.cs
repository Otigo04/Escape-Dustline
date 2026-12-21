using System.Collections.Generic;
using Dustline.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Enemies
{
    // Small pieces made from primitives that make a type or a tier readable from above: armor plates, an explosive vest,
    // a glowing visor, a banner, a ring on the ground. One shared material per color, no colliders, no shadows, so an
    // elite costs two or three draw calls on top of its baked body (CharacterBake). Gear is lit like the body (unlit it
    // shone like a lamp at night, phone test); only real light sources glow: the fuse light, the blast ring, a visor.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemyAccents
    {
        static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> litMaterials = new Dictionary<Color, Material>();
        static readonly Dictionary<PrimitiveType, Mesh> meshes = new Dictionary<PrimitiveType, Mesh>();
        static Mesh ringMesh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            materials.Clear();
            litMaterials.Clear();
            meshes.Clear();
            ringMesh = null;
        }

        public static Material MaterialFor(Color color, bool glow)
        {
            if (glow)
                return MaterialFor(color);
            if (litMaterials.TryGetValue(color, out Material lit) && lit != null)
                return lit;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return MaterialFor(color);
            lit = new Material(shader) { name = "EnemyAccentLit" };
            lit.SetColor("_BaseColor", color);
            lit.SetFloat("_Smoothness", 0.2f);
            litMaterials[color] = lit;
            return lit;
        }

        public static Material MaterialFor(Color color)
        {
            if (materials.TryGetValue(color, out Material material) && material != null)
                return material;

            var source = Resources.Load<Material>("Fx/Guide");
            material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.color = color;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            material.name = "EnemyAccent";
            materials[color] = material;
            return material;
        }

        static Mesh MeshOf(PrimitiveType type)
        {
            if (meshes.TryGetValue(type, out Mesh mesh) && mesh != null)
                return mesh;
            GameObject temp = GameObject.CreatePrimitive(type);
            mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            meshes[type] = mesh;
            return mesh;
        }

        // A colored box, sphere or cylinder under parent, in the parent's space.
        public static Transform Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size, Color color, bool glow = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = MeshOf(type);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(color, glow);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        // A flat ring on the ground around the feet (tier mark), as one mesh.
        public static Transform Ring(Transform parent, float radius, float width, Color color, bool glow = false)
        {
            if (ringMesh == null)
                ringMesh = BuildRing(1f, 0.82f, 32);
            var go = new GameObject("Tier Ring");
            go.transform.SetParent(parent, false);
            var controller = parent.GetComponent<CharacterController>();
            float feet = controller != null ? controller.center.y - controller.height * 0.5f - controller.skinWidth : 0f;
            go.transform.localPosition = new Vector3(0f, feet + 0.04f, 0f);
            go.transform.localScale = new Vector3(radius, 1f, radius);
            go.AddComponent<MeshFilter>().sharedMesh = width >= 0.25f ? BuildRing(1f, 1f - width, 32) : ringMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(color, glow);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        static Mesh BuildRing(float outer, float inner, int segments)
        {
            var vertices = new Vector3[segments * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices[i * 2] = dir * outer;
                vertices[i * 2 + 1] = dir * inner;
                int n = (i + 1) % segments;
                int t = i * 6;
                triangles[t] = i * 2; triangles[t + 1] = i * 2 + 1; triangles[t + 2] = n * 2;
                triangles[t + 3] = n * 2; triangles[t + 4] = i * 2 + 1; triangles[t + 5] = n * 2 + 1;
            }

            var mesh = new Mesh { name = "EnemyRing", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // The chest of the character (moves with the animation), else the enemy itself.
        public static Transform Chest(GameObject enemy)
        {
            var avatar = enemy.GetComponent<EnemyAvatar>();
            Transform chest = avatar != null && avatar.Visual != null ? avatar.Visual.Chest : null;
            return chest != null ? chest : enemy.transform;
        }

        public static Transform Head(GameObject enemy)
        {
            var avatar = enemy.GetComponent<EnemyAvatar>();
            Transform head = avatar != null && avatar.Visual != null ? avatar.Visual.Head : null;
            return head != null ? head : enemy.transform;
        }

        // A part placed in the enemy's own space (x right, y up, z forward, relative to the bone's position) and then
        // hung on the bone, so it moves with the animation whatever the bone's axes are. size is in the enemy's space too.
        public static Transform Attach(GameObject enemy, Transform bone, string name, PrimitiveType type, Vector3 offset, Vector3 size, Color color, bool glow = false)
        {
            Transform root = enemy.transform;
            Vector3 anchor = bone != root ? root.InverseTransformPoint(bone.position) : new Vector3(0f, 1.1f, 0f);
            Transform part = Part(root, name, type, anchor + offset, size, color, glow);
            if (bone != root)
                part.SetParent(bone, true);
            return part;
        }

        // The tier marks: a ring at the feet for both, orange shoulder plates for a veteran; a champion gets gold plates,
        // a glowing visor and a banner on the back, a clear silhouette at phone size.
        public static void AddTierMarks(GameObject enemy, EnemyTier tier)
        {
            if (tier == EnemyTier.Standard)
                return;

            Color color = EnemyTiers.For(tier).Color;
            bool champion = tier == EnemyTier.Champion;
            Ring(enemy.transform, champion ? 0.85f : 0.7f, champion ? 0.26f : 0.18f, color);

            Transform chest = Chest(enemy);
            float pad = champion ? 0.2f : 0.16f;
            Attach(enemy, chest, "Shoulder L", PrimitiveType.Cube, new Vector3(-0.25f, 0.14f, 0f), new Vector3(pad, 0.08f, 0.22f), color);
            Attach(enemy, chest, "Shoulder R", PrimitiveType.Cube, new Vector3(0.25f, 0.14f, 0f), new Vector3(pad, 0.08f, 0.22f), color);

            if (!champion)
                return;

            Attach(enemy, Head(enemy), "Visor", PrimitiveType.Cube, new Vector3(0f, 0.04f, 0.15f), new Vector3(0.28f, 0.06f, 0.05f), new Color(1f, 0.25f, 0.15f), glow: true);
            Attach(enemy, chest, "Banner Pole", PrimitiveType.Cube, new Vector3(0f, 0.35f, -0.2f), new Vector3(0.03f, 0.8f, 0.03f), new Color(0.2f, 0.18f, 0.16f));
            Attach(enemy, chest, "Banner", PrimitiveType.Cube, new Vector3(0.14f, 0.55f, -0.21f), new Vector3(0.26f, 0.32f, 0.02f), color);
        }
    }
}
