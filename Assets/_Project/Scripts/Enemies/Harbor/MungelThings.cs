using System;
using System.Collections.Generic;
using Dustline.Characters;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.Enemies
{
    // Everything that lies, flies and grows in the grove more than once: every model becomes one mesh with one material that all
    // its copies share. Belongs to one boss and goes with him.
    public sealed class MungelThings
    {
        readonly Dictionary<(GameObject, string), (Mesh mesh, Material material)> shapes = new Dictionary<(GameObject, string), (Mesh, Material)>();

        public Transform Root { get; } = new GameObject("The Grove").transform;

        // A copy without a collider. only: a part of the model ("Anim_Eyes"); "-Anim_Eyes": all but that. Without a model a
        // plain ball stands in.
        public Transform Make(GameObject model, string label, Transform parent = null, string only = "")
        {
            Transform made = new GameObject(label).transform;
            made.SetParent(parent != null ? parent : Root, false);
            if (model == null)
            {
                EnemyAccents.Part(made, "Stand In", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.4f, AbilityFx.Gas);
                return made;
            }
            if (!shapes.TryGetValue((model, only), out (Mesh mesh, Material material) shape))
                shapes[(model, only)] = shape = Bake(model, only);
            made.gameObject.AddComponent<MeshFilter>().sharedMesh = shape.mesh;
            made.gameObject.AddComponent<MeshRenderer>().sharedMaterial = shape.material;
            return made;
        }

        static (Mesh, Material) Bake(GameObject model, string only)
        {
            var root = new GameObject("Bake");
            GameObject copy = Object.Instantiate(model, root.transform);
            bool all = only.Length == 0, not = only.StartsWith("-");
            string name = not ? only.Substring(1) : only;
            var parts = new List<Renderer>();
            foreach (Renderer part in copy.GetComponentsInChildren<Renderer>(true))
                if (all || Under(part.transform, name) != not)
                    parts.Add(part);
            SkinnedMeshRenderer baked = CharacterBake.Bake(root.transform, parts, null);
            Mesh mesh = baked.sharedMesh;
            // it does not move in itself: an ordinary mesh
            mesh.boneWeights = Array.Empty<BoneWeight>();
            mesh.bindposes = Array.Empty<Matrix4x4>();
            Material material = baked.sharedMaterial;
            Object.Destroy(root);
            return (mesh, material);
        }

        static bool Under(Transform part, string name)
        {
            for (; part != null; part = part.parent)
                if (part.name == name)
                    return true;
            return false;
        }

        public void Destroy()
        {
            if (Root != null)
                Object.Destroy(Root.gameObject);
            foreach ((Mesh mesh, Material material) in shapes.Values)
            {
                if (material != null)
                    Object.Destroy(material.GetTexture("_BaseMap"));
                Object.Destroy(material);
                Object.Destroy(mesh);
            }
            shapes.Clear();
        }
    }
}
