using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The pieces of Kestrel Quarry (tools/blender/quarry, one FBX each in Folder). QuarryMeasures holds what was measured in the
    // models; until a model is there the size of the contract counts. Every piece of this map is its own.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Quarry";

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float height, float depth, bool solid = true)
            {
                name = "Quarry_" + name;
                if (QuarryMeasures.Models.TryGetValue(name, out QuarryMeasures.Model m))
                    props[name] = new SuburbsKit.Piece(name, m.Size.x, m.Size.z, m.Size.y, m.Boxes.Length > 0);
                else
                    props[name] = new SuburbsKit.Piece(name, width, depth, height, solid);
            }

            // rock
            foreach (string kind in new[] { "A", "B", "C" })
                Add("Cliff_" + kind, 8f, 4f, 1.6f);
            Add("Cliff_Corner_In", 2f, 4f, 2f);
            Add("Cliff_Corner_Out", 2f, 4f, 2f);
            Add("Cliff_End", 2f, 4f, 2f);
            Add("CliffHigh_A", 8f, 9f, 3f);
            Add("CliffHigh_B", 8f, 9f, 3f);
            Add("Ramp_9", 9f, 4f, 16f, false);
            Add("Ramp_6", 6f, 4f, 16f, false);
            Add("Rubble_Ramp", 7f, 5f, 16f);
            Add("Rubble_Gorge", 14f, 4.5f, 3f);
            Add("Berm_A", 4f, 0.7f, 1f);
            Add("Berm_B", 4f, 0.7f, 1f);
            Add("Rock_A", 1.5f, 1f, 1.4f);
            Add("Rock_B", 2.2f, 1.5f, 2f);
            Add("Rock_C", 3f, 2.1f, 2.6f);
            Add("Rock_D", 4f, 2.8f, 3.4f);
            Add("LooseRock", 1.8f, 1.8f, 1.8f);
            Add("ArenaRock", 3f, 2.4f, 2f);
            Add("Block_A", 2f, 1.4f, 1.4f);
            Add("Block_B", 3f, 1.6f, 1.6f);
            Add("Block_C", 2.4f, 1.2f, 2f);
            Add("BlockStack", 4f, 2.6f, 2.4f);
            Add("Kestrel", 9f, 14f, 8f);
            Add("Pine", 3f, 4.5f, 3f);
            Add("Bush_A", 1.4f, 0.9f, 1.4f, false);
            Add("Bush_B", 1.2f, 0.8f, 1.2f, false);
            Add("GrassDry", 0.9f, 0.6f, 0.9f, false);
            Add("Reeds", 1.2f, 1.4f, 1.2f, false);

            // machines
            Add("BucketWheel", 26f, 12f, 9f);
            Add("HaulTruck", 5f, 5f, 9f);
            Add("HaulTruck_Wreck", 5f, 5f, 9f);
            Add("Crusher", 9f, 8f, 8f);
            Add("Belt_8", 3f, 0.35f, 8f, false);
            Add("BeltHead", 3f, 1f, 1.5f, false);
            Add("DrillRig", 3f, 6f, 5f);
            Add("Excavator", 4f, 5f, 8f);
            Add("StoneSaw", 5f, 4f, 3f);
            Add("Pump", 2f, 2f, 2f);

            // buildings
            Add("Garage", 20f, 8f, 12f);
            Add("Canteen", 14f, 5f, 9f);
            Add("WeighHouse", 6f, 4f, 5f);
            Add("ControlHut", 4f, 4f, 4f);
            Add("SiteTrailer_A", 6f, 3f, 2.6f);
            Add("SiteTrailer_B", 6f, 3f, 2.6f);
            Add("Magazine", 14f, 6f, 8f);
            Add("CableTop", 9f, 9f, 8f);
            Add("CableMast", 2f, 10f, 2f);
            Add("CableEnd", 5f, 6f, 5f);
            Add("OreBucket", 2.2f, 2.6f, 2.2f, false);
            Add("ScreenTower", 6f, 11f, 6f);

            // furnishings
            Add("BlastBox", 0.8f, 1.1f, 0.8f);
            Add("Siren", 1f, 5f, 1f);
            Add("BlastSign", 1f, 2f, 0.3f);
            Add("Charge", 0.4f, 0.4f, 0.3f, false);
            Add("PowderKeg", 0.7f, 1f, 0.7f);
            Add("KegStack", 2f, 1.8f, 1.6f);
            Add("DynamiteCrate", 1f, 0.7f, 0.7f);
            Add("BlastMats", 2.4f, 0.8f, 2f);
            Add("Jetty", 2.4f, 0.7f, 6f, false);
            Add("Deckchairs", 2.6f, 1f, 1.8f);
            Add("Parasol", 2.4f, 2.5f, 2.4f);
            Add("RowBoat", 1.5f, 0.7f, 3.4f);
            Add("Scale", 4.4f, 0.2f, 9f, false);
            Add("Barrier", 4f, 1.2f, 0.6f);
            Add("TireStack", 2.2f, 2.2f, 2.2f);
            Add("FuelTank", 4.6f, 2.8f, 2.4f);
            Add("MineCart", 1.4f, 1.3f, 2.2f);
            Add("CartTrack_4", 1.4f, 0.15f, 4f, false);
            Add("BeerTable", 2.2f, 0.9f, 1.8f);
            Add("LightTower", 1.8f, 6f, 1.8f);
            Add("ToolRack", 2f, 1.8f, 0.7f);
            Add("Fence", 4f, 2f, 0.2f);
            Add("Nest", 1f, 0.5f, 1f, false);
            Add("Memorial", 1.8f, 1.4f, 1.2f);
            return props;
        }

        // What of a piece stands on the ground (x, z, width, depth, before its turn). Empty: walked over or through.
        public static Rect[] Footprint(string piece)
        {
            if (QuarryMeasures.Models.TryGetValue(piece, out QuarryMeasures.Model model))
                return model.Boxes;
            Vector3 size = Info(piece).Size;
            Rect Box(float x, float z, float width, float depth) => new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
            switch (piece)
            {
                case "Quarry_Pine": return new[] { Box(0f, 0f, 0.6f, 0.6f) };
                // one walks between its tracks and below the boom
                case "Quarry_BucketWheel": return new[] { Box(5f, 0f, 10f, 7f), Box(-11f, 0f, 3f, 3f) };
                case "Quarry_CableEnd": return new[] { Box(-2f, 0f, 0.6f, size.z), Box(2f, 0f, 0.6f, size.z) };
                case "Quarry_Parasol": return new[] { Box(0f, 0f, 0.4f, 0.4f) };
            }
            return Info(piece).Solid ? new[] { Box(0f, 0f, size.x, size.z) } : new Rect[0];
        }

        public static bool Has(string piece) => Props.ContainsKey(piece);

        public static SuburbsKit.Piece Info(string piece) => Props[piece];

        public static string PathOf(string model) => $"{Folder}/{model}.fbx";
    }
}
