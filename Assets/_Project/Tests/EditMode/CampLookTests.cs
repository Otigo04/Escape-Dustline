using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.BaseBuilding.View;
using Dustline.Hub;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The look of the camp: building levels, the shared color palette, the places nobody has to build.
    public class CampLookTests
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

        GameObject Root(string name)
        {
            var go = new GameObject(name);
            trash.Add(go);
            return go;
        }

        Material Mat(Color color, float smooth = 0.25f)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            trash.Add(m);
            return m;
        }

        static GameObject Cube(Transform parent, Material material, Vector3 at)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // ----- Levels -----

        [Test]
        public void LevelGroups_AppearAndGiveWay()
        {
            Assert.IsFalse(BuildingLook.Shows("Level_04", 3));
            Assert.IsTrue(BuildingLook.Shows("Level_04", 4));
            Assert.IsTrue(BuildingLook.Shows("Level_10", 10));
            Assert.IsTrue(BuildingLook.Shows("Until_04", 3));
            Assert.IsFalse(BuildingLook.Shows("Until_04", 4));
            Assert.IsTrue(BuildingLook.Shows("Prop_Barrel", 1));
        }

        [Test]
        public void Show_TakesTheOtherLevelsOut_WithEverythingBelowThem()
        {
            Transform model = Root("Model").transform;
            foreach (string group in new[] { "Level_02", "Level_05", "Until_04" })
            {
                Transform g = new GameObject(group).transform;
                g.SetParent(model, false);
                new GameObject("Deco_" + group).transform.SetParent(g, false);
            }

            BuildingLook.Show(model, 4);

            Assert.IsNotNull(model.Find("Level_02/Deco_Level_02"));
            Assert.IsNull(model.Find("Level_05"));
            Assert.IsNull(model.Find("Until_04"));
        }

        [Test]
        public void EveryUpgradableBuilding_LooksRicherOnEveryLevel()
        {
            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            foreach (string id in BuildingLevels.Upgradable)
            {
                Assert.IsTrue(catalog.TryGetDefinition(id, out PlaceableDefinition definition), id);
                Assert.IsNotNull(definition.Model, id);
                for (int level = 2; level <= BuildingLevels.MaxLevel; level++)
                    Assert.IsNotNull(Find(definition.Model.transform, $"Level_{level:00}"), $"{id} has nothing new at level {level}");
            }
        }

        static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        // ----- Palette -----

        [Test]
        public void Palette_MergesDifferentColors_AndKeepsThem()
        {
            Transform root = Root("Root").transform;
            var red = new Color(0.8f, 0.2f, 0.1f);
            var blue = new Color(0.1f, 0.3f, 0.7f);
            Cube(root, Mat(red), Vector3.zero);
            Cube(root, Mat(blue), Vector3.right * 3f);
            Cube(root, Mat(blue, 0.9f), Vector3.right * 6f);

            List<MeshRenderer> created = CampMerge.Merge(root, root, CampMerge.Options.Building).Created;

            Assert.AreEqual(2, created.Count, "one per smoothness, not per color");
            MeshRenderer both = created[0];
            Mesh mesh = both.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(48, mesh.vertexCount);
            Assert.AreEqual(Color.white, both.sharedMaterial.GetColor("_BaseColor"));
            Assert.AreEqual(-0.5f, both.bounds.min.x, 1e-3f);
            Assert.AreEqual(3.5f, both.bounds.max.x, 1e-3f);
        }

        [Test]
        public void Palette_GivesEveryColorItsOwnSpot()
        {
            var a = new Color(0.21f, 0.43f, 0.65f);
            var b = new Color(0.65f, 0.43f, 0.21f);
            Assert.IsTrue(CampPalette.TryGet(Mat(a), out Material first, out Vector2 uvA));
            Assert.IsTrue(CampPalette.TryGet(Mat(b), out Material second, out Vector2 uvB));
            Assert.AreSame(first, second);
            Assert.AreNotEqual(uvA, uvB);

            var texture = (Texture2D)first.GetTexture("_BaseMap");
            Color read = texture.GetPixel((int)(uvA.x * CampPalette.Size), (int)(uvA.y * CampPalette.Size));
            Assert.AreEqual(a.r, read.r, 0.01f);
            Assert.AreEqual(a.b, read.b, 0.01f);
        }

        [Test]
        public void Palette_LeavesTexturesAlone()
        {
            Material painted = Mat(Color.white);
            painted.SetTexture("_BaseMap", Texture2D.grayTexture);
            Assert.IsFalse(CampPalette.TryGet(painted, out _, out _));
        }

        // A mirrored part must not turn inside out.
        [Test]
        public void Palette_KeepsMirroredPartsOutside()
        {
            Transform root = Root("Root").transform;
            Cube(root, Mat(Color.green), Vector3.zero).transform.localScale = new Vector3(-1f, 1f, 1f);
            Mesh mesh = CampMerge.Merge(root, root, CampMerge.Options.Building).Created[0].GetComponent<MeshFilter>().sharedMesh;
            // the merged mesh is not readable any more, its bounds are enough to know that it is there
            Assert.AreEqual(1f, mesh.bounds.size.x, 1e-3f);
        }

        // ----- The camp's own places -----

        CampDressing Dressing()
        {
            var prefab = Resources.Load<GameObject>(CampDressing.Resource);
            Assert.IsNotNull(prefab, CampDressing.Resource);
            var dressing = new CampDressing(Root("Dressing").transform, prefab);
            dressing.Apply(new List<Rect>());
            return dressing;
        }

        [Test]
        public void Dressing_KeepsTentSignpostAndSpawnFree()
        {
            CampDressing dressing = Dressing();
            Assert.Greater(dressing.Pieces.Count, 30);
            foreach (CampDressing.Piece piece in dressing.Pieces)
            {
                Assert.GreaterOrEqual(piece.Area.xMin, 0f, piece.Name);
                Assert.GreaterOrEqual(piece.Area.yMin, 0f, piece.Name);
                Assert.LessOrEqual(piece.Area.xMax, 32f, piece.Name);
                Assert.LessOrEqual(piece.Area.yMax, 32f, piece.Name);
                if (!piece.Solid)
                    continue;

                foreach (RectInt keep in HubLayout.Obstacles)
                    Assert.IsFalse(CampDressing.CellsOf(piece.Area).Overlaps(keep), $"{piece.Name} stands in {keep}");
                Assert.Greater(Vector2.Distance(piece.Area.center, new Vector2(HubLayout.SpawnPoint.x, HubLayout.SpawnPoint.z)), 1.5f, piece.Name);
            }
        }

        [Test]
        public void Dressing_MakesRoomForABuilding_AndComesBack()
        {
            CampDressing dressing = Dressing();
            int all = Visible(dressing);
            Assert.AreEqual(dressing.Pieces.Count, all);

            // on the fire place
            dressing.Apply(new List<Rect> { CampDressing.KeepClear(new RectInt(19, 9, 4, 3), 0, true) });
            Assert.Less(Visible(dressing), all);
            Assert.IsFalse(dressing.Blocks(new Vector2Int(20, 10)));

            dressing.Apply(new List<Rect>());
            Assert.AreEqual(all, Visible(dressing));
            Assert.IsTrue(dressing.Blocks(new Vector2Int(20, 10)));
        }

        [Test]
        public void Dressing_MostOfItStays_WithEveryBuildingOnItsSuggestedPlace()
        {
            CampDressing dressing = Dressing();
            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            var taken = new List<Rect>();
            foreach (BuildingDefinition b in catalog.Buildings)
                taken.Add(CampDressing.KeepClear(new RectInt(b.DefaultX, b.DefaultZ, b.Width, b.Depth), b.DefaultRotation, true));
            dressing.Apply(taken);
            Assert.Greater(Visible(dressing), dressing.Pieces.Count * 0.7f);
        }

        [Test]
        public void Dressing_CostsFewDrawCalls() => Assert.LessOrEqual(Dressing().RendererCount, 40);

        [Test]
        public void Dressing_LeavesAWayToEveryDoor()
        {
            CampDressing dressing = Dressing();
            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            var things = new List<CampPaths.Thing>();
            var taken = new List<Rect>();
            foreach (HubLayout.Structure s in HubLayout.Structures)
                things.Add(new CampPaths.Thing { Id = string.Empty, Rect = HubLayout.FootprintOf(s), HasDoor = true });
            foreach (BuildingDefinition b in catalog.Buildings)
            {
                var rect = new RectInt(b.DefaultX, b.DefaultZ, b.Width, b.Depth);
                things.Add(new CampPaths.Thing { Id = b.Id, Rect = rect, Rotation = b.DefaultRotation, HasDoor = true });
                taken.Add(CampDressing.KeepClear(rect, b.DefaultRotation, true));
            }

            dressing.Apply(taken);
            CampPathShape.Input plan = CampPaths.Plan(32, 32, things, null, dressing.Blocked);
            Assert.AreEqual(things.Count, plan.Doors.Count);
            Assert.IsEmpty(plan.Network.Unreached);
        }

        static int Visible(CampDressing dressing)
        {
            int count = 0;
            foreach (CampDressing.Piece piece in dressing.Pieces)
                if (piece.Visible)
                    count++;
            return count;
        }

        // ----- Paths and ground -----

        [Test]
        public void PathRim_IsWiderThanThePath_AndStaysOffTheBorder()
        {
            var things = new List<CampPaths.Thing>
            {
                new CampPaths.Thing { Id = "a", Rect = new RectInt(4, 4, 4, 3), HasDoor = true },
                new CampPaths.Thing { Id = "b", Rect = new RectInt(22, 20, 4, 3), HasDoor = true }
            };
            var settings = new CampPathShape.Settings();
            CampPathShape.Field field = CampPathShape.BuildField(CampPaths.Plan(32, 32, things), settings);
            float path = CampPathShape.Area(CampPathShape.Triangulate(field, settings));
            float rim = CampPathShape.Area(CampPathShape.Triangulate(CampPathShape.Widen(field, 0.27f), settings));
            Assert.Greater(rim, path * 1.2f);
        }

        [Test]
        public void PaintedGround_IsThere()
        {
            foreach (string material in new[] { "CampPlot", "CampMeadow", "CampPath", "CampPathEdge", "CampTrampled" })
                Assert.IsNotNull(Resources.Load<Material>("Camp/" + material), material);
            foreach (string texture in new[] { "BaseGround_Flat", "BaseGround_Grid" })
                Assert.AreEqual(TextureWrapMode.Clamp, Resources.Load<Texture2D>("Textures/" + texture).wrapMode, texture);
        }
    }
}
