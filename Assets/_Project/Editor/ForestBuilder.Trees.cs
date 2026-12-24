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
    // its trees and drawn as copies (ForestTrees); the trunks go into the chunks of the dressing.
    public static partial class ForestBuilder
    {
        const string FallbackTree = "Tree_Pine";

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
    }
}
