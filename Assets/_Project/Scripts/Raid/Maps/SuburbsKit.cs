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
        // one FBX for all the props that tell stories (tools/blender/make_suburbs_life.py, docs/suburbs-life-props.md):
        // every piece is a root object of its own in it, all at the origin; the placer takes the child by name
        public const string LifeFile = "suburbs_life";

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
        public static string PathOf(string model) => $"{Folder}/{(IsLifeProp(model) ? LifeFile : model)}.fbx";

        static readonly HashSet<string> lifeProps = new HashSet<string>();

        public static bool IsLifeProp(string model) => lifeProps.Contains(model);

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

            void Life(string name, float w, float d, float h, bool solid)
            {
                Add(name, w, d, h, solid);
                lifeProps.Add(name);
            }

            Life("Wreck_Burned", 1.9f, 3.8f, 1.9f, true);
            Life("Wreck_Flipped", 2.0f, 4.2f, 1.7f, true);
            Life("Wreck_Pickup", 1.9f, 5.2f, 1.5f, true);
            Life("Cart_Overturned", 1.2f, 1.1f, 0.7f, false);
            Life("Mattress", 2.1f, 1.6f, 0.35f, false);
            Life("Sandbags", 2.4f, 0.4f, 0.8f, true);
            Life("Tent_Small", 2.5f, 2.9f, 1.3f, true);
            Life("Tarp_Shelter", 3.2f, 2.4f, 2.1f, true);
            Life("Campfire", 2.3f, 1.4f, 0.4f, false);
            Life("Crates_Stack", 2.2f, 1.3f, 1.6f, true);
            Life("Barrels_Group", 1.5f, 2.3f, 0.9f, true);
            Life("JerryCans", 1.3f, 0.8f, 0.5f, false);
            Life("RoadSign_Bent", 0.6f, 0.6f, 2.5f, false);
            Life("Cones", 0.7f, 0.5f, 0.6f, false);
            Life("Dumpster", 2.0f, 1.9f, 1.6f, true);
            Life("BusStop_Wreck", 3.3f, 1.6f, 2.7f, true);
            Life("Billboard_Torn", 3.9f, 0.7f, 4.7f, true);
            Life("Clothesline_Colorful", 4.0f, 0.1f, 1.9f, false);
            Life("Toys_Pile", 1.0f, 0.9f, 0.3f, false);
            Life("Bike_KidsFallen", 1.2f, 0.7f, 0.4f, false);
            Life("Gnome_Green", 0.6f, 0.3f, 0.6f, false);
            Life("Gnome_Fallen", 0.5f, 0.5f, 0.25f, false);
            Life("BirdFeeder", 0.4f, 0.4f, 2.1f, false);
            Life("Scarecrow", 1.7f, 0.6f, 2.0f, false);
            Life("Couch_Outdoor", 2.3f, 1.8f, 0.9f, true);
            Life("Fridge_Dumped", 0.9f, 0.8f, 1.7f, true);
            Life("Graffiti_Tag", 1.8f, 0.04f, 1.2f, false);
            Life("Graffiti_Face", 1.2f, 0.04f, 1.4f, false);
            Life("Graffiti_Poster", 1.0f, 0.03f, 1.5f, false);
            Life("Board_Graffiti", 2.2f, 0.2f, 1.9f, true);
            Life("StringLights", 4.1f, 0.1f, 2.6f, false);
            Life("Lantern_Post", 0.3f, 0.7f, 2.2f, false);
            Life("Trash_Burnt", 1.6f, 1.6f, 0.6f, false);
            Life("Tree_Fallen", 5.2f, 2.2f, 1.8f, true);
            Life("Planter_Overgrown", 1.3f, 0.7f, 1.1f, false);
            Life("Swing_Fixed", 3.5f, 1.7f, 2.5f, true);
            Life("Seesaw_Fixed", 0.7f, 3.0f, 0.8f, true);

            // kit2 street pieces (tools/blender/kit2/street.py, ADD_TO make_suburbs_life): walls, gate, street edge
            Life("Wall_Garden", 2.0f, 0.5f, 0.83f, true);
            Life("Wall_Stone", 2.0f, 0.72f, 0.75f, true);
            Life("Gate_Garden", 2.1f, 0.64f, 1.06f, true);
            Life("Pole_Power", 1.8f, 2.4f, 6.6f, true);
            Life("Hydrant", 0.48f, 0.42f, 0.8f, true);
            Life("Sign_Street", 0.92f, 0.82f, 2.7f, false);
            Life("Mailbox_Row", 1.5f, 0.83f, 1.3f, true);
            Life("Bins_Group", 1.92f, 1.03f, 1.62f, true);

            // kit2 story pieces (tools/blender/kit2/stories.py, ADD_TO make_suburbs_life)
            Life("Grave_Stone", 0.8f, 0.4f, 1.0f, true);
            Life("Grave_Cross", 1.0f, 2.0f, 1.1f, false);
            Life("Picnic_Set", 2.2f, 1.8f, 0.4f, false);
            Life("Shelf_Fallen", 2.2f, 1.2f, 0.7f, true);
            Life("Luggage_Pile", 1.6f, 1.2f, 0.9f, false);
            Life("Greenhouse_Broken", 3.0f, 2.4f, 2.1f, true);
            Life("Hunting_Stand", 1.8f, 2.2f, 4.2f, true);
            Life("Goal_Post", 5.0f, 1.4f, 2.1f, true);
            Life("Barrier_Pole", 4.6f, 0.5f, 1.1f, true);
            Life("Workbench", 2.0f, 0.8f, 1.2f, true);
            Life("Coop", 1.8f, 1.4f, 1.5f, true);
            Life("Reed_Clump", 1.2f, 1.2f, 1.3f, false);
            Life("Grass_Tuft", 0.7f, 0.7f, 0.45f, false);
            Life("Flower_Patch", 0.9f, 0.9f, 0.35f, false);
            Life("Crop_Row", 3.0f, 0.6f, 0.6f, false);
        }

        // what may stand in the outer edge band of a sidewalk (SuburbsLayout.Road.Blocks); everything else keeps off
        static readonly HashSet<string> streetEdge = new HashSet<string>
        {
            "Lamp", "Lantern_Post", "Pole_Power", "Hydrant", "Sign_Street", "RoadSign_Bent", "Mailbox", "Mailbox_Row",
            "TrashBin", "Bins_Group",
        };

        public static bool IsStreetEdge(string piece) => piece != null && streetEdge.Contains(piece);

        public static readonly string[] Animals = { "Cat", "Dog", "Crow", "Hen" };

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
