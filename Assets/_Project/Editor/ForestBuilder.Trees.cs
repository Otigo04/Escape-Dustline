using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Layout = Dustline.Raid.ForestLayout;

namespace Dustline.EditorTools
{
    // The wood of Blackpine Forest. Of every tree model there is one crown mesh with the one palette material, shared by all
    // its trees and drawn as copies (ForestTrees); the trunks go into the chunks of the dressing. Around the map: patches
    // of wood that repeat, and cliffs.
    public static partial class ForestBuilder
    {
        const string FallbackTree = "Tree_Pine";
        const float OuterEnd = 114f, PatchSize = 12f;

        // A tree model taken apart: what is a trunk, what is a crown, standing in the middle of the world.
        sealed class TreeModel
        {
            public GameObject Model;
            public readonly List<MeshRenderer> Trunk = new List<MeshRenderer>(), Crown = new List<MeshRenderer>();
            public Matrix4x4 Fit = Matrix4x4.identity;
            public Mesh CrownMesh;
        }

        static readonly Dictionary<string, TreeModel> trees = new Dictionary<string, TreeModel>();

        static TreeModel Tree(string piece)
        {
            if (trees.TryGetValue(piece, out TreeModel tree))
                return tree;
            trees[piece] = tree = new TreeModel();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKit.PathOf(piece));
            bool own = source != null;
            if (!own)
            {
                notes.Add($"no model for {piece}, {FallbackTree} takes the place");
                source = AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(FallbackTree));
                if (source == null)
                    return tree;
            }

            tree.Model = Object.Instantiate(source);
            tree.Model.transform.SetPositionAndRotation(Vector3.zero, source.transform.rotation);
            foreach (MeshRenderer r in tree.Model.GetComponentsInChildren<MeshRenderer>(true))
                if (!r.name.StartsWith("COL_") && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    (DepotFold.Under(r.transform, tree.Model.transform, "Crown") ? tree.Crown : tree.Trunk).Add(r);
            // a dead tree has no crown: all of it is drawn like one
            if (tree.Crown.Count == 0)
            {
                tree.Crown.AddRange(tree.Trunk);
                tree.Trunk.Clear();
            }
            if (tree.Crown.Count == 0)
                return tree;
            if (!own)
                tree.Fit = Matrix4x4.Scale(Vector3.one * (ForestKit.Info(piece).Size.y / Mathf.Max(0.1f, tree.Crown.Max(r => r.bounds.max.y))));

            var parts = new Dictionary<Material, List<CombineInstance>>();
            CollectTree(parts, tree, tree.Crown, Matrix4x4.identity);
            tree.CrownMesh = SuburbsPalette.Flatten(piece + " Crown", parts);
            StorePiece(tree.CrownMesh);
            return tree;
        }

        static void CollectTree(Dictionary<Material, List<CombineInstance>> into, TreeModel tree, List<MeshRenderer> parts, Matrix4x4 place)
        {
            foreach (MeshRenderer r in parts)
                DepotFold.Collect(into, r, r.GetComponent<MeshFilter>().sharedMesh, place * tree.Fit * r.localToWorldMatrix);
        }

        static void DropTreeModels()
        {
            foreach (TreeModel tree in trees.Values)
                if (tree.Model != null)
                    Object.DestroyImmediate(tree.Model);
            trees.Clear();
        }

        // The trees people walk among. The crown is a set piece of its own for the OcclusionFader, the trunk below it stays.
        static void PlantTrees(Transform level, Dictionary<(int x, int z, bool shadows), Dictionary<Material, List<CombineInstance>>> chunks)
        {
            Transform crowns = Group(level, "Wood Crowns"), trunks = Group(level, "Wood Trunks");
            var cells = new SortedDictionary<(int, int), GameObject>();
            foreach (PropSpot spot in ForestDressing.Generate())
            {
                if (!ForestKit.IsTree(spot.Piece))
                    continue;
                TreeModel tree = Tree(spot.Piece);
                if (tree.CrownMesh == null)
                    continue;
                float size = ForestDressing.Scale(spot);
                Quaternion turn = Quaternion.Euler(0f, spot.Yaw, 0f);
                if (tree.Trunk.Count > 0)
                    CollectTree(Chunk(chunks, spot.Position, false), tree, tree.Trunk, Matrix4x4.TRS(spot.Position, turn, Vector3.one * size));

                var key = (Mathf.FloorToInt(spot.Position.x / ForestTrees.CellSize), Mathf.FloorToInt(spot.Position.z / ForestTrees.CellSize));
                if (!cells.TryGetValue(key, out GameObject cell))
                {
                    cells[key] = cell = new GameObject($"Cell {key.Item1} {key.Item2}");
                    cell.transform.SetParent(crowns, false);
                    cell.transform.position = new Vector3(key.Item1 + 0.5f, 0f, key.Item2 + 0.5f) * ForestTrees.CellSize;
                }
                GameObject crown = DepotFold.Show(cell.transform, tree.CrownMesh, SuburbsPalette.Material, ShadowCastingMode.On, false);
                crown.name = "Crown";
                crown.transform.SetPositionAndRotation(spot.Position, turn);
                crown.transform.localScale = Vector3.one * size;
                crown.AddComponent<CameraRig.FadeGroup>();
                crown.name = spot.Piece;
                ClipScan.Note("tree", crown);
                crown.name = "Crown";

                var trunk = new GameObject("Trunk");
                trunk.transform.SetParent(trunks, false);
                trunk.transform.SetPositionAndRotation(spot.Position, turn);
                trunk.transform.localScale = Vector3.one * size;
                foreach (Rect r in ForestKit.Footprint(spot.Piece))
                {
                    var box = trunk.AddComponent<BoxCollider>();
                    box.center = new Vector3(r.center.x, 1.2f, r.center.y);
                    box.size = new Vector3(r.width, 2.4f, r.height);
                }
                SuburbsGeometry.NotWalkable(trunk);
            }
            crowns.gameObject.AddComponent<ForestTrees>().Setup(cells.Values.ToArray());
        }

        // Nobody gets there: patches of twelve meters that repeat in four turns, low where the camera looks over them. Along the
        // road, the brook and the cable single trees keep the way open, so all of them run on into the wood.
        static void PlantSurroundings(Transform level)
        {
            Transform root = Group(level, "Surroundings");
            List<PropSpot> rim = ForestDressing.Rim();
            foreach (PropSpot cliff in rim)
            {
                GameObject piece = Place(cliff.Piece, cliff.Position, cliff.Yaw, root);
                DepotFold.Merge(piece, _ => "Forest Cliff", StorePiece);
                foreach (Collider c in piece.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }

            var random = new System.Random(ForestDressing.Seed + 5);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            // tall, tall, low
            var patches = new Mesh[3];
            for (int i = 0; i < patches.Length; i++)
            {
                var parts = new Dictionary<Material, List<CombineInstance>>();
                for (int k = 0; k < 9; k++)
                {
                    var at = new Vector3((k % 3 - 1) * 3.9f + Next(-1.2f, 1.2f), 0f, (k / 3 - 1) * 3.9f + Next(-1.2f, 1.2f));
                    TreeModel tree = Tree(i == 2 ? "Forest_Pine_D" : k % 4 == 0 ? "Forest_Pine_C" : k % 3 == 0 ? "Forest_Pine_A" : "Forest_Pine_B");
                    if (tree.CrownMesh == null)
                        continue;
                    Matrix4x4 place = Matrix4x4.TRS(at, Quaternion.Euler(0f, Next(0f, 360f), 0f), Vector3.one * Next(0.8f, 1.1f));
                    CollectTree(parts, tree, tree.Trunk, place);
                    CollectTree(parts, tree, tree.Crown, place);
                }
                if (parts.Count == 0)
                    return;
                patches[i] = SuburbsPalette.Flatten("Forest Patch " + i, parts);
                StoreGround(patches[i]);
            }

            var single = new Dictionary<string, Mesh>();
            foreach (string piece in new[] { "Forest_Pine_A", "Forest_Pine_B", "Forest_Pine_D" })
            {
                TreeModel tree = Tree(piece);
                if (tree.CrownMesh == null)
                    continue;
                var parts = new Dictionary<Material, List<CombineInstance>>();
                CollectTree(parts, tree, tree.Trunk, Matrix4x4.identity);
                CollectTree(parts, tree, tree.Crown, Matrix4x4.identity);
                single[piece] = SuburbsPalette.Flatten("Forest Tree " + piece, parts);
                StoreGround(single[piece]);
            }

            void Stand(Mesh mesh, Vector2 at, float yaw, float scale)
            {
                GameObject go = DepotFold.Show(root, mesh, SuburbsPalette.Material, ShadowCastingMode.Off, false);
                go.transform.SetPositionAndRotation(Layout.On(at), Quaternion.Euler(0f, yaw, 0f));
                go.transform.localScale = Vector3.one * scale;
            }

            // is p this close to a cliff, along its face and away from it?
            bool AtCliff(Vector2 p, float along, float across) => rim.Exists(c =>
            {
                Vector2 local = Layout.Turn(p - Layout.Flat(c.Position), -c.Yaw);
                return Mathf.Abs(local.x) < 4f + along && Mathf.Abs(local.y) < 2f + across;
            });

            // the innermost patches begin two meters behind the edge
            float first = Layout.Half + 2f + PatchSize * 0.5f;
            int steps = Mathf.CeilToInt(OuterEnd / PatchSize);
            for (int i = -steps; i <= steps; i++)
                for (int k = -steps; k <= steps; k++)
                {
                    var at = new Vector2(i, k) * PatchSize;
                    float far = Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y));
                    if (far < first - 0.1f)
                        continue;
                    // seen from the south-west they stand in front of the player
                    bool low = Mathf.Min(at.x, at.y) < -Layout.Half && far < first + PatchSize * 0.9f;
                    // at a cliff tree by tree, so that none stands in the rock
                    if (OuterWay(at) > PatchSize * 0.5f + 2.5f && !AtCliff(at, PatchSize * 0.5f, PatchSize * 0.5f))
                    {
                        Stand(patches[low ? 2 : random.Next(2)], at, random.Next(4) * 90f, 1f);
                        continue;
                    }
                    for (int n = 0; n < 9; n++)
                    {
                        Vector2 p = at + new Vector2((n % 3 - 1) * 4f + Next(-1f, 1f), (n / 3 - 1) * 4f + Next(-1f, 1f));
                        string piece = low || OuterWay(p) < 4f ? "Forest_Pine_D" : random.Next(2) == 0 ? "Forest_Pine_A" : "Forest_Pine_B";
                        if (OuterWay(p) > 2.2f && !AtCliff(p, 2f, 2f) && single.TryGetValue(piece, out Mesh mesh))
                            Stand(mesh, p, Next(0f, 360f), Next(0.8f, 1.1f));
                    }
                }
        }

        // meters to the edge of what leaves the map: the road, the brook, the cable
        static float OuterWay(Vector2 p)
        {
            float best = Layout.Brook.DistanceTo(p) - Layout.Brook.HalfWidth;
            foreach (SuburbsLayout.Road road in Layout.Roads)
                best = Mathf.Min(best, road.DistanceTo(p) - road.HalfWidth);
            return p.x > 0f ? Mathf.Min(best, Mathf.Abs(p.y - Layout.GondolaFrom.y) - 2f) : best;
        }
    }
}
