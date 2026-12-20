using System.Collections.Generic;
using Dustline.Characters;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CharacterBakeTests
    {
        GameObject root;
        Material red, blue;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Character");
            red = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Mat_Top" };
            red.SetColor("_BaseColor", Color.red);
            blue = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Mat_Pants" };
            blue.SetColor("_BaseColor", Color.blue);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(red);
            Object.DestroyImmediate(blue);
        }

        Renderer Part(string name, Vector3 position, Material material, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent != null ? parent : root.transform, false);
            go.transform.localPosition = position;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        [Test]
        public void Bake_MakesOneSkinnedRenderer_WithOneMaterial_AndHidesTheParts()
        {
            var parts = new List<Renderer> { Part("Torso", Vector3.zero, red), Part("ArmL", Vector3.left, red), Part("Leg", Vector3.down, blue) };

            SkinnedMeshRenderer baked = CharacterBake.Bake(root.transform, parts, null);

            Assert.IsNotNull(baked);
            Assert.AreEqual(3, baked.bones.Length);
            Assert.AreEqual(1, baked.sharedMesh.subMeshCount);
            Assert.AreEqual(1, baked.sharedMaterials.Length);
            Assert.AreEqual(24 * 3, baked.sharedMesh.vertexCount);
            foreach (Renderer part in parts)
                Assert.IsFalse(part.enabled);
        }

        [Test]
        public void Bake_PutsEachColorIntoTheTexture_WhereItsVerticesLook()
        {
            var parts = new List<Renderer> { Part("Torso", Vector3.zero, red), Part("Leg", Vector3.down, blue) };
            SkinnedMeshRenderer baked = CharacterBake.Bake(root.transform, parts, null);

            var texture = (Texture2D)baked.sharedMaterial.GetTexture("_BaseMap");
            Assert.AreEqual(Color.white, baked.sharedMaterial.GetColor("_BaseColor"));
            Vector2[] uv = baked.sharedMesh.uv;
            // point filtered in the game: the pixel under the uv
            Color Under(Vector2 p) => texture.GetPixel((int)(p.x * texture.width), (int)(p.y * texture.height));
            Color torso = Under(uv[0]);
            Color leg = Under(uv[uv.Length - 1]);
            Assert.AreEqual(1f, torso.r, 0.01f);
            Assert.AreEqual(0f, torso.b, 0.01f);
            Assert.AreEqual(1f, leg.b, 0.01f);
            Assert.AreEqual(0f, leg.r, 0.01f);
        }

        [Test]
        public void Bake_SkipsHiddenParts_AndFollowsTheBones()
        {
            Renderer arm = Part("ArmL", Vector3.left, red);
            Renderer hat = Part("Hat_Cap", Vector3.up, blue);
            hat.gameObject.SetActive(false);

            SkinnedMeshRenderer baked = CharacterBake.Bake(root.transform, new List<Renderer> { arm, hat }, null);
            Assert.AreEqual(1, baked.bones.Length);

            // moving the arm moves its vertices
            var before = new Mesh();
            baked.BakeMesh(before);
            arm.transform.localPosition += new Vector3(0f, 2f, 0f);
            var after = new Mesh();
            baked.BakeMesh(after);
            Assert.AreEqual(before.vertices[0].y + 2f, after.vertices[0].y, 0.001f);
            Object.DestroyImmediate(before);
            Object.DestroyImmediate(after);
        }

        [Test]
        public void Bake_Again_ReplacesTheOldMesh()
        {
            var parts = new List<Renderer> { Part("Torso", Vector3.zero, red) };
            SkinnedMeshRenderer first = CharacterBake.Bake(root.transform, parts, null);
            Mesh firstMesh = first.sharedMesh;

            parts.Add(Part("Leg", Vector3.down, blue));
            SkinnedMeshRenderer second = CharacterBake.Bake(root.transform, parts, first);

            Assert.AreSame(first, second);
            Assert.AreEqual(2, second.bones.Length);
            Assert.IsTrue(firstMesh == null, "the old mesh is destroyed");
        }
    }
}
