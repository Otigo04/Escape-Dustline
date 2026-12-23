using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The pieces of Rust Harbor (tools/blender/harbor, one FBX each in Folder). HarborMeasures holds what was measured in
    // the models; until a model is there the size of the contract counts. Every piece of this map is its own.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarborKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Harbor";
        // a box that begins higher than this is walked under
        public const float HeadRoom = 1.9f;

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float height, float depth, bool solid = true)
            {
                if (!HarborMeasures.Models.ContainsKey(name))
                    props[name] = new SuburbsKit.Piece(name, width, depth, height, solid);
            }

            // whatever was measured, also pieces this list does not know
            foreach (var pair in HarborMeasures.Models)
                props[pair.Key] = new SuburbsKit.Piece(pair.Key, pair.Value.Size.x, pair.Value.Size.z, pair.Value.Size.y, pair.Value.Boxes.Length > 0);

            // the ships: x is their length
            Add("Ship_Bow", 17f, 11.2f, 14f);
            Add("Ship_HoldA", 17f, 9f, 14f);
            Add("Ship_HoldB", 17f, 12.4f, 14f);
            Add("Ship_Stern", 17f, 16f, 14f);
            Add("Ship_Gangway", 3f, 5f, 8f);
            Add("Ship_Barge", 26f, 9f, 12f);
            Add("Ship_Skiff", 2.1f, 1.8f, 5.1f, false);
            Add("Ship_GhostLiner", 60f, 18f, 14.8f, false);
            Add("Ship_FireBarge", 14f, 3f, 6f, false);
            Add("Ship_PilotBoat", 3f, 4f, 9f, false);
            Add("Ship_NightSub", 4f, 5f, 16f, false);
            Add("Ship_Trawler_A", 4.7f, 5.6f, 12.1f);
            Add("Ship_Trawler_B", 4.7f, 5.6f, 12.1f);
            Add("Ship_Rowboat_A", 1.6f, 1f, 4f);
            Add("Ship_Rowboat_B", 1.6f, 1f, 4f);
            Add("Ship_Yacht", 3.4f, 11.8f, 11f);
            Add("Ship_Tug", 5f, 7.3f, 10.7f);
            Add("Ship_WreckA", 30f, 9f, 10f);
            Add("Ship_WreckB", 26f, 9f, 10f);
            Add("Ship_WreckC", 24f, 8f, 9f);
            Add("Ship_SubWreck", 26f, 6f, 6f);
            Add("Ship_SlipHull", 40f, 11f, 14f);
            Add("Ship_Whale", 6f, 5f, 16f, false);
            Add("Ship_Lighthouse", 14f, 22f, 14f);

            // the town
            Add("Town_FishHall", 34f, 9f, 20f);
            Add("Town_Smokehouse", 8f, 7f, 7f);
            Add("Town_NetLoft", 10f, 8f, 8f);
            Add("Town_Karaoke", 13f, 8f, 11f);
            Add("Town_Tattoo", 8f, 6f, 8f);
            Add("Town_Pawn", 8f, 6f, 8f);
            Add("Town_Laundry", 8f, 6f, 8f);
            Add("Town_Hotel", 14f, 11f, 10f);
            Add("Town_Diner", 14f, 6f, 8f);
            Add("Town_Church", 10f, 13f, 14f);
            Add("Town_Aquarium", 34f, 11f, 30f);
            Add("Town_PenguinYard", 12f, 3f, 9f);
            foreach (string name in new[] { "Town_BoxA", "Town_BoxB", "Town_BoxC", "Town_BoxD", "Town_BoxE", "Town_BoxF" })
                Add(name, 12f, 8.6f, 6f);
            Add("Town_BoxDeck_4", 4f, 1.2f, 4f);
            Add("Town_BoxDeck_4_Gate", 4f, 1.2f, 4f);
            Add("Town_BoxDeck_4_End", 4f, 1.2f, 4f);
            Add("Town_BoxRail_2", 2f, 1.1f, 0.1f);
            Add("Town_BoxStair", 3.4f, 5f, 6f);
            Add("Town_BoxBridge_6", 6f, 1.2f, 2f);
            Add("Town_Factory", 24f, 10f, 30f);
            Add("Town_FruitHall", 20f, 8f, 22f);
            Add("Town_SailLoft", 12f, 7f, 9f);
            foreach (string name in new[] { "Town_StiltA", "Town_StiltB", "Town_StiltC", "Town_StiltD", "Town_StiltE" })
                Add(name, 6f, 5f, 6f);
            Add("Town_PortOffice", 9f, 11f, 9f);
            foreach (string name in new[] { "Town_Skyline_A", "Town_Skyline_B", "Town_Skyline_C" })
                Add(name, 40f, 20f, 6f);

            // what grows
            Add("Wild_Steamer", 12f, 20f, 64f);
            foreach (string name in new[] { "Wild_Tree_A", "Wild_Tree_B", "Wild_Tree_C", "Wild_Tree_D" })
                Add(name, 9f, 12f, 9f);
            foreach (string name in new[] { "Wild_Palm_A", "Wild_Palm_B", "Wild_Palm_C" })
                Add(name, 5f, 7f, 5f);
            foreach (string name in new[] { "Wild_Banana_A", "Wild_Banana_B" })
                Add(name, 2.4f, 3.4f, 2.4f, false);
            foreach (string name in new[] { "Wild_Fern_A", "Wild_Fern_B", "Wild_Fern_C" })
                Add(name, 1.6f, 1f, 1.6f, false);
            foreach (string name in new[] { "Wild_Undergrowth_A", "Wild_Undergrowth_B", "Wild_Undergrowth_C", "Wild_Undergrowth_D" })
                Add(name, 4f, 1f, 4f, false);
            foreach (string name in new[] { "Wild_Flower_A", "Wild_Flower_B", "Wild_Flower_C", "Wild_Flower_D" })
                Add(name, 1.6f, 2.2f, 1.6f);
            foreach (string name in new[] { "Wild_Mushrooms_A", "Wild_Mushrooms_B" })
                Add(name, 2f, 1.4f, 2f);
            foreach (string name in new[] { "Wild_Lianas_A", "Wild_Lianas_B" })
                Add(name, 4f, 5f, 1f, false);
            foreach (string name in new[] { "Wild_Roots_A", "Wild_Roots_B", "Wild_Roots_C" })
                Add(name, 4f, 1f, 3f);
            Add("Wild_Treehouse", 9f, 9f, 9f);
            Add("Wild_RopeBridge_8", 8f, 1.4f, 2.4f, false);
            Add("Wild_Pond", 7f, 0.4f, 6f);
            Add("Wild_Idol", 3f, 5f, 3f);
            Add("Wild_BananaPile", 3f, 1.6f, 2.4f);
            Add("Wild_Kitchen", 6f, 3f, 5f);
            Add("Wild_Grove", 42f, 0.1f, 42f, false);
            foreach (string name in new[] { "Wild_BloomA", "Wild_BloomB", "Wild_BloomC" })
                Add(name, 3f, 3f, 3f, false);
            foreach (string name in new[] { "Wild_Fruit_Mango", "Wild_Fruit_Coconut", "Wild_Fruit_GoldBanana" })
                Add(name, 0.5f, 0.5f, 0.5f, false);
            foreach (string name in new[] { "Wild_Rocks_A", "Wild_Rocks_B", "Wild_Rocks_C" })
                Add(name, 3f, 1.8f, 2.6f);
            foreach (string name in new[] { "Wild_Driftwood_A", "Wild_Driftwood_B", "Wild_Driftwood_C" })
                Add(name, 3f, 0.8f, 1.4f);
            Add("Wild_WhaleBones", 8f, 3f, 5f);
            Add("Wild_Reeds", 3f, 1.6f, 1.4f, false);
            Add("Wild_Dune", 5f, 0.9f, 3f, false);
            Add("Wild_Parrot", 0.8f, 0.6f, 0.5f, false);
            Add("Wild_Gull", 1.2f, 0.5f, 0.6f, false);
            Add("Wild_Parrot_Sit", 0.4f, 0.9f, 1.2f, false);
            Add("Wild_Gull_Sit", 0.3f, 0.6f, 1.1f, false);
            Add("Wild_Pelican", 1.6f, 1f, 0.8f, false);
            Add("Wild_Crab", 0.6f, 0.3f, 0.4f, false);
            Add("Wild_Penguin", 0.5f, 0.9f, 0.4f, false);

            // the quay, the walks, the guns
            Add("Quay_Edge_4", 4f, 1.8f, 0.6f);
            Add("Quay_Corner", 0.6f, 1.8f, 0.6f);
            Add("Quay_Steps", 4f, 1.6f, 2f, false);
            Add("Quay_Bollard", 0.7f, 0.7f, 0.7f);
            Add("Quay_Ladder", 0.8f, 1.8f, 0.4f, false);
            Add("Quay_Lamp", 1.2f, 5f, 0.6f);
            Add("Quay_Crane", 6f, 14f, 6f);
            Add("Quay_Rail_4", 4f, 1.1f, 0.2f);
            Add("Dock_Plank_4", 4f, 0.2f, 3f, false);
            Add("Dock_Corner", 3f, 0.2f, 3f, false);
            Add("Dock_Post", 0.4f, 2.8f, 0.4f, false);
            Add("Dock_Rail_4", 4f, 1f, 0.2f);
            Add("Dock_Lanterns_6", 6f, 3f, 0.4f, false);
            Add("Gun_Harpoon", 1.4f, 1.6f, 2.2f, false);
            Add("Gun_Water", 1.4f, 1.6f, 2f, false);
            Add("Net_Fish", 3f, 6f, 3f, false);
            Add("Net_Pile", 4f, 1.2f, 4f, false);

            // the clutter
            foreach (string name in new[] { "Prop_Crates_A", "Prop_Crates_B", "Prop_Crates_C" })
                Add(name, 2f, 1.6f, 1.6f);
            foreach (string name in new[] { "Prop_Pots_A", "Prop_Pots_B" })
                Add(name, 1.8f, 1.4f, 1.4f);
            foreach (string name in new[] { "Prop_Barrels_A", "Prop_Barrels_B" })
                Add(name, 1.6f, 1.2f, 1.4f);
            foreach (string name in new[] { "Prop_Ropes_A", "Prop_Ropes_B" })
                Add(name, 1.2f, 0.5f, 1.2f);
            foreach (string name in new[] { "Prop_Buoys_A", "Prop_Buoys_B", "Prop_Buoys_C" })
                Add(name, 1.6f, 1.8f, 1.6f);
            Add("Prop_Anchor", 2.4f, 2.4f, 1.2f);
            Add("Prop_Propeller", 3f, 3f, 1.6f);
            foreach (string name in new[] { "Prop_Nets_A", "Prop_Nets_B" })
                Add(name, 3f, 1.6f, 1.6f);
            foreach (string name in new[] { "Prop_IceTable_A", "Prop_IceTable_B" })
                Add(name, 2.6f, 1.1f, 1.2f);
            Add("Prop_Tuna", 3.4f, 1f, 1.2f);
            Add("Prop_Swordfish", 3.4f, 1.6f, 0.8f);
            Add("Prop_Forklift", 1.4f, 2.2f, 2.8f);
            Add("Prop_HandCart", 1.2f, 1.1f, 1.8f);
            Add("Prop_Scooter", 0.7f, 1.2f, 1.8f);
            foreach (string name in new[] { "Prop_FoodCart_A", "Prop_FoodCart_B" })
                Add(name, 2.6f, 2.6f, 1.8f);
            Add("Prop_Jukebox", 1.2f, 1.7f, 0.8f);
            foreach (string name in new[] { "Prop_NeonSign_A", "Prop_NeonSign_B", "Prop_NeonSign_C", "Prop_NeonSign_D", "Prop_NeonSign_E", "Prop_NeonSign_F" })
                Add(name, 2f, 3f, 0.6f);
            Add("Prop_Umbrella", 2.6f, 2.5f, 2.6f);
            Add("Prop_CafeTable", 2f, 0.9f, 2f);
            Add("Prop_Bench", 1.8f, 0.9f, 0.7f);
            Add("Prop_Bin", 0.8f, 1.1f, 0.8f);
            foreach (string name in new[] { "Prop_Planter_A", "Prop_Planter_B", "Prop_Planter_C" })
                Add(name, 1.6f, 1.2f, 0.8f);
            foreach (string name in new[] { "Prop_Laundry_A", "Prop_Laundry_B" })
                Add(name, 4f, 2.4f, 0.6f, false);
            Add("Prop_Hammock", 3f, 1.6f, 1f);
            Add("Prop_Antenna", 1.4f, 3f, 1.4f);
            Add("Prop_WaterTank", 2.4f, 3f, 2.4f);
            Add("Prop_Grill", 1.4f, 1.2f, 0.8f);
            Add("Prop_Goal", 3f, 2f, 1.2f);
            foreach (string name in new[] { "Prop_Mural_A", "Prop_Mural_B", "Prop_Mural_C" })
                Add(name, 4f, 3f, 0.3f);
            foreach (string name in new[] { "Prop_Cans_A", "Prop_Cans_B" })
                Add(name, 1.6f, 1.4f, 1.2f);
            Add("Prop_Weld", 1.6f, 1.4f, 1f);
            Add("Prop_Scaffold_4", 4f, 5f, 1.4f);
            Add("Prop_Timber", 4f, 1.2f, 1.6f);
            Add("Prop_Fence_4", 4f, 2.2f, 0.2f);
            Add("Prop_Barrier", 3f, 1.2f, 0.6f);
            Add("Prop_Sandbags", 3f, 1.1f, 1f);
            foreach (string name in new[] { "Prop_Signs_A", "Prop_Signs_B", "Prop_Signs_C" })
                Add(name, 1.4f, 2.6f, 0.4f);
            Add("Prop_LifeRing", 0.9f, 0.9f, 0.3f, false);
            Add("Prop_Campfire", 1.6f, 0.8f, 1.6f);
            Add("Prop_Tent", 3f, 2f, 3f);
            Add("Prop_Surfboard", 0.7f, 2.4f, 0.5f);
            Add("Prop_Statue", 1.6f, 3.6f, 1.6f);
            return props;
        }

        // The boxes of a piece in the way of a body whose feet stand at this height over its origin (x, z, width, depth, before
        // its turn). Empty: walked over, under or through.
        public static Rect[] Footprint(string piece, float feet = 0f)
        {
            if (HarborMeasures.Models.TryGetValue(piece, out HarborMeasures.Model model))
            {
                var found = new List<Rect>();
                foreach (HarborMeasures.Solid s in model.Boxes)
                    if (s.Low < feet + HeadRoom && s.High > feet + 0.25f)
                        found.Add(s.Area);
                return found.ToArray();
            }
            Vector3 size = Info(piece).Size;
            if (piece.StartsWith("Wild_Tree") || piece.StartsWith("Wild_Palm"))
                size = new Vector3(0.7f, size.y, 0.7f);
            return Info(piece).Solid ? new[] { new Rect(-size.x * 0.5f, -size.z * 0.5f, size.x, size.z) } : new Rect[0];
        }

        public static bool Has(string piece) => Props.ContainsKey(piece);

        // a piece nobody has heard of counts as a meter of everything, HarborCheck names it
        public static SuburbsKit.Piece Info(string piece) => Props.TryGetValue(piece, out SuburbsKit.Piece info) ? info : new SuburbsKit.Piece(piece, 1f, 1f, 1f, true);

        public static string PathOf(string model) => $"{Folder}/{model}.fbx";
    }
}
