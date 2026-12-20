using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The pieces Tungelheim Suburbs is built from: one FBX per piece in Folder (tools/blender/make_suburbs_kit.py and
    // make_suburbs_props.py). Sizes are width (x), depth (z), height (y) in meters; the builder uses them for the greybox
    // stand-in when a model is missing, the dressing for spacing. Solid pieces carry COL_ boxes.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SuburbsKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Suburbs";
        public const int Palettes = 4;

        public readonly struct Piece
        {
            public readonly string Name;
            public readonly Vector3 Size;
            public readonly bool Solid;

            public Piece(string name, float width, float depth, float height, bool solid)
            {
                Name = name;
                Size = new Vector3(width, height, depth);
                Solid = solid;
            }

            // half the larger side: how much room the piece needs around its center
            public float Radius => Mathf.Max(Size.x, Size.z) * 0.5f;
        }

        public static string HouseModel(HouseType type, int palette) => $"House_{type}_{palette}";
        public static string LandmarkModel(BuildingKind kind) => kind.ToString();
        public static string PathOf(string model) => $"{Folder}/{model}.fbx";

        static readonly Dictionary<string, Piece> props = new Dictionary<string, Piece>();

        public static IReadOnlyDictionary<string, Piece> Props => props;

        static SuburbsKit()
        {
            void Add(string name, float w, float d, float h, bool solid) => props[name] = new Piece(name, w, d, h, solid);

            Add("Car_Kombi", 1.8f, 4.4f, 1.5f, true);
            Add("Car_Small", 1.7f, 3.6f, 1.5f, true);
            Add("Car_Van", 2.0f, 5.0f, 2.2f, true);
            Add("Wreck_Kombi", 1.8f, 4.4f, 1.2f, true);
            Add("Wreck_Van", 2.0f, 5.0f, 2.0f, true);
            Add("Fence_Wood", 2f, 0.15f, 1.0f, true);
            Add("Fence_Wire", 2f, 0.1f, 1.2f, true);
            Add("Hedge", 2f, 0.8f, 1.2f, true);
            Add("Tree_Leaf", 3.2f, 3.2f, 6f, true);
            Add("Tree_Pine", 2.6f, 2.6f, 6.5f, true);
            Add("Bush", 1.4f, 1.4f, 1f, false);
            Add("Lamp", 0.4f, 0.4f, 4f, true);
            Add("Mailbox", 0.4f, 0.4f, 1.2f, false);
            Add("TrashBin", 0.7f, 0.7f, 1.1f, true);
            Add("Bench", 1.8f, 0.6f, 0.9f, true);
            Add("Swing", 3f, 2f, 2.4f, true);
            Add("Slide", 1f, 3.5f, 2f, true);
            Add("Clothesline", 4f, 0.4f, 1.9f, false);
            Add("Gnome", 0.3f, 0.3f, 0.5f, false);
            Add("Bicycle", 1.7f, 0.5f, 1f, false);
            Add("VegBed", 2f, 1.2f, 0.3f, false);
            Add("Roadblock", 3f, 0.8f, 1.1f, true);
            Add("FireBarrel", 0.7f, 0.7f, 1f, true);
            Add("Shed", 3f, 2.5f, 2.4f, true);
            Add("Fountain", 3f, 3f, 1.6f, true);
        }

        public static readonly string[] Animals = { "Cat", "Dog", "Crow" };

        public static IEnumerable<string> AllModels()
        {
            foreach (HouseType type in System.Enum.GetValues(typeof(HouseType)))
                for (int palette = 0; palette < Palettes; palette++)
                    yield return HouseModel(type, palette);
            foreach (BuildingKind kind in System.Enum.GetValues(typeof(BuildingKind)))
                yield return LandmarkModel(kind);
            foreach (string name in props.Keys)
                yield return name;
            foreach (string animal in Animals)
                yield return animal;
        }
    }
}
