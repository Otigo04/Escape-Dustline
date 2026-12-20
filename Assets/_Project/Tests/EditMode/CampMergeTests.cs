using System.Collections.Generic;
using Dustline.Hub;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Tests
{
    public class CampMergeTests
    {
        readonly List<Object> trash = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in trash)
                if (o != null)
                    Object.DestroyImmediate(o);
            trash.Clear();
        }

        Material Mat(float r, float smooth = 0.25f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = $"M{r}" };
            m.SetColor("_BaseColor", new Color(r, 0.5f, 0.5f));
            m.SetFloat("_Smoothness", smooth);
            trash.Add(m);
            return m;
        }

        GameObject Part(Transform parent, string name, Material material, Vector3 position, float size = 1f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        Transform Root()
        {
            var root = new GameObject("Root");
            trash.Add(root);
            return root.transform;
        }

        // The primitive cube mesh is not readable in a build, but is in the editor: readable parts are what the camp models are.
        static int Enabled(Transform root) => CampMerge.CountRenderers(root);

        [Test]
        public void SameLook_BecomesOneRenderer_WithAllGeometry()
        {
            Transform root = Root();
            Material a = Mat(0.2f), same = Mat(0.2f), other = Mat(0.8f);
            Part(root, "p1", a, new Vector3(0, 0, 0));
            Part(root, "p2", same, new Vector3(3, 0, 0));
            Part(root, "p3", other, new Vector3(6, 0, 0));
            Assert.AreEqual(3, Enabled(root));

            CampMerge.Result result = CampMerge.Merge(root, root, CampMerge.Options.Object);

            Assert.AreEqual(3, result.PartsMerged);
            Assert.AreEqual(2, result.Created.Count, "two different looks, two renderers (identical copies of a material share one)");
            Assert.AreEqual(2, Enabled(root));
            int vertices = 0;
            foreach (MeshRenderer r in result.Created)
                vertices += r.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            Assert.AreEqual(3 * 24, vertices);
        }

        [Test]
        public void DifferentSmoothness_IsADifferentLook()
        {
            Transform root = Root();
            Part(root, "p1", Mat(0.2f, 0.1f), Vector3.zero);
            Part(root, "p2", Mat(0.2f, 0.9f), Vector3.right * 3f);
            Assert.AreEqual(2, CampMerge.Merge(root, root, CampMerge.Options.Object).Created.Count);
        }

        [Test]
        public void MergedMesh_StaysInPlace_WhenTheRootMoves()
        {
            Transform root = Root();
            root.position = new Vector3(10, 0, 5);
            root.rotation = Quaternion.Euler(0, 90, 0);
            Material m = Mat(0.3f);
            Part(root, "p1", m, new Vector3(0, 0, 4));
            Bounds before = root.GetComponentInChildren<MeshRenderer>().bounds;

            CampMerge.Merge(root, root, CampMerge.Options.Object);

            Bounds after = root.GetComponentInChildren<MeshRenderer>().bounds;
            Assert.AreEqual(before.center.x, after.center.x, 1e-3f);
            Assert.AreEqual(before.center.z, after.center.z, 1e-3f);
            Assert.AreEqual(before.size.x, after.size.x, 1e-3f);
        }

        [Test]
        public void Chunks_SplitFarApartParts()
        {
            Transform root = Root();
            Material m = Mat(0.4f);
            Part(root, "near1", m, new Vector3(1, 0, 1));
            Part(root, "near2", m, new Vector3(3, 0, 2));
            Part(root, "far", m, new Vector3(40, 0, 1));

            CampMerge.Result result = CampMerge.Merge(root, root, new CampMerge.Options { Chunk = 12f, Name = "T" });

            Assert.AreEqual(2, result.Created.Count);
        }

        [Test]
        public void HugeParts_AreLeftAlone()
        {
            Transform root = Root();
            Material m = Mat(0.4f);
            GameObject ground = Part(root, "ground", m, Vector3.zero, 60f);
            Part(root, "small", m, new Vector3(1, 0, 1));

            CampMerge.Result result = CampMerge.Merge(root, root, CampMerge.Options.Scenery(12f));

            Assert.AreEqual(1, result.PartsMerged);
            Assert.AreEqual(1, result.PartsLeft);
            Assert.IsTrue(ground.GetComponent<MeshRenderer>().enabled);
        }

        [Test]
        public void SmallParts_CastNoShadow_TallOnesDo()
        {
            Transform root = Root();
            Material m = Mat(0.5f);
            Part(root, "tiny", m, Vector3.zero, 0.2f);
            Part(root, "tall", m, new Vector3(3, 0, 0), 2f);

            CampMerge.Result result = CampMerge.Merge(root, root, new CampMerge.Options { NoShadowHeight = 0.35f, Name = "T" });

            Assert.AreEqual(2, result.Created.Count, "same look but different shadow setting");
            int casters = 0;
            foreach (MeshRenderer r in result.Created)
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                    casters++;
            Assert.AreEqual(1, casters);
        }

        [Test]
        public void PartWithCollider_KeepsItsCollider_AndItsMesh()
        {
            Transform root = Root();
            GameObject wall = Part(root, "Wall_1", Mat(0.6f), Vector3.zero);
            wall.AddComponent<MeshCollider>().sharedMesh = wall.GetComponent<MeshFilter>().sharedMesh;

            CampMerge.Merge(root, root, CampMerge.Options.Object);

            Assert.IsNotNull(wall.GetComponent<MeshCollider>());
            Assert.IsNotNull(wall.GetComponent<MeshCollider>().sharedMesh);
            Assert.IsNotNull(wall.GetComponent<MeshFilter>(), "the filter stays while a collider is on the part");
            Assert.IsFalse(wall.GetComponent<MeshRenderer>() != null && wall.GetComponent<MeshRenderer>().enabled);
        }

        [Test]
        public void AnimatedParts_AreNotMerged()
        {
            Transform root = Root();
            GameObject group = new GameObject("Animated");
            group.transform.SetParent(root, false);
            group.AddComponent<Animator>();
            Part(group.transform, "flag", Mat(0.7f), Vector3.zero);
            Part(root, "static", Mat(0.7f), Vector3.right * 3f);

            CampMerge.Result result = CampMerge.Merge(root, root, CampMerge.Options.Object);

            Assert.AreEqual(1, result.PartsMerged);
            Assert.AreEqual(1, result.PartsLeft);
        }

        [Test]
        public void Floors_Roofs_AndWalls_StayInSeparateRenderers_WithTheNamesTheFaderKnows()
        {
            Transform root = Root();
            Material m = Mat(0.5f);
            Part(root, "Floor_1", m, Vector3.zero);
            Part(root, "Deco_RoofCloth", m, Vector3.up * 3f);
            Part(root, "Prop_Box", m, Vector3.right * 3f, 1.5f);
            GameObject board = Part(root, "Deco_Board", m, Vector3.right * 6f);
            board.transform.localScale = new Vector3(2f, 0.1f, 2f); // low and flat: counts as floor

            CampMerge.Result result = CampMerge.Merge(root, root, CampMerge.Options.Object);

            Assert.AreEqual(3, result.Created.Count);
            int floors = 0, roofs = 0, normal = 0;
            foreach (MeshRenderer r in result.Created)
            {
                if (r.name.StartsWith("Floor"))
                    floors++;
                else if (r.name.StartsWith("Deco_Roof"))
                    roofs++;
                else
                    normal++;
            }

            Assert.AreEqual(1, floors);
            Assert.AreEqual(1, roofs);
            Assert.AreEqual(1, normal);
        }

        [Test]
        public void BoundsHint_KeepsTheBoxOfEveryPart_AlsoAfterTheRootMovedAndTurned()
        {
            Transform root = Root();
            Material m = Mat(0.5f);
            Part(root, "Prop_A", m, new Vector3(0, 0.5f, 0));
            Part(root, "Prop_B", m, new Vector3(5, 0.5f, 0), 2f);
            root.position = new Vector3(3, 0, 4);
            root.rotation = Quaternion.Euler(0, 90, 0);
            Bounds a = root.GetChild(0).GetComponent<MeshRenderer>().bounds;
            Bounds b = root.GetChild(1).GetComponent<MeshRenderer>().bounds;

            CampMerge.Result result = CampMerge.Merge(root, root, CampMerge.Options.Object);
            var hint = result.Created[0].GetComponent<MergedBoundsHint>();
            var boxes = new List<Bounds>();
            root.position += new Vector3(10, 0, 0); // moved after merging, like a building in build mode
            hint.WorldBounds(boxes);

            Assert.AreEqual(2, boxes.Count);
            Assert.AreEqual(a.center.x + 10f, boxes[0].center.x, 1e-3f);
            Assert.AreEqual(a.size.z, boxes[0].size.z, 1e-3f);
            Assert.AreEqual(b.center.z, boxes[1].center.z, 1e-3f);
            Assert.AreEqual(b.size.x, boxes[1].size.x, 1e-3f);
        }

        [Test]
        public void InFrustum_RejectsWhatIsFarOutside_AndKeepsTheMargin()
        {
            var camera = new GameObject("Cam").AddComponent<Camera>();
            trash.Add(camera.gameObject);
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.aspect = 2f;
            camera.transform.position = new Vector3(0, 10, 0);
            camera.transform.rotation = Quaternion.Euler(90, 0, 0);
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);

            Assert.IsTrue(CampCulling.InFrustum(planes, Vector3.zero, 0f));
            Assert.IsFalse(CampCulling.InFrustum(planes, new Vector3(30, 0, 0), 2.5f));
            Assert.IsTrue(CampCulling.InFrustum(planes, new Vector3(11, 0, 0), 2.5f), "just outside, inside the margin");
        }

        // ----- Clutter -----

        [Test]
        public void Scatter_IsDeterministic_AndEveryFourthIsAPebble()
        {
            List<CampClutter.Item> a = CampClutter.Scatter(40, 32f, 32f, new System.Random(11));
            List<CampClutter.Item> b = CampClutter.Scatter(40, 32f, 32f, new System.Random(11));
            Assert.AreEqual(40, a.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Position, b[i].Position);
                Assert.AreEqual(i % 4 == 0, a[i].Stone);
            }
        }

        static Mesh Quad()
        {
            var mesh = new Mesh();
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.forward };
            mesh.triangles = new[] { 0, 2, 1 };
            return mesh;
        }

        [Test]
        public void Clutter_FewRenderers_AndBuildingsHideWhatLiesUnderThem()
        {
            Transform parent = Root();
            var list = CampClutter.Scatter(170, 32f, 32f, new System.Random(11));
            Mesh tuft = Quad(), pebble = Quad();
            trash.Add(tuft);
            trash.Add(pebble);
            var clutter = new CampClutter(parent, list, tuft, pebble, Mat(0.5f), Mat(0.6f));

            clutter.Apply(new List<RectInt>());
            Assert.AreEqual(170, clutter.VisibleCount);
            Assert.LessOrEqual(clutter.RendererCount, 8, "2 x 2 chunks, 2 kinds at most, instead of 170 objects");

            clutter.Apply(new List<RectInt> { new RectInt(0, 0, 32, 32) });
            Assert.AreEqual(0, clutter.VisibleCount);
            Assert.AreEqual(0, clutter.RendererCount);

            var half = new List<RectInt> { new RectInt(0, 0, 16, 32) };
            clutter.Apply(half);
            int expected = 0;
            foreach (CampClutter.Item item in list)
                if (item.Cell.x >= 16)
                    expected++;
            Assert.AreEqual(expected, clutter.VisibleCount);
            clutter.Destroy();
        }
    }
}
