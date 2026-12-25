using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The pieces of Hollow Mine (tools/blender/make_mine_kit.py, one FBX each in Folder), by the table of the contract
    // (docs/superpowers/specs/2026-12-25-hollow-mine-design.md): width, depth, height, and what of them stands on the ground.
    // The builder makes the colliders from these footprints when a model brings no COL_ boxes.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MineKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Mine";
        // where the light of a lamp post sits, before its turn
        public static readonly Vector3 PostLight = new Vector3(0f, 1.95f, -0.45f);

        static readonly Dictionary<string, Rect[]> footprints = new Dictionary<string, Rect[]>();
        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float depth, float height, params Rect[] stands)
            {
                name = "Mine_" + name;
                props[name] = new SuburbsKit.Piece(name, width, depth, height, stands.Length > 0);
                footprints[name] = stands;
            }
            void Solid(string name, float width, float depth, float height) => Add(name, width, depth, height, Box(0f, 0f, width, depth));
            // round things: a little less than their box
            void Rock(string name, float size, float height) => Add(name, size, size, height, Box(0f, 0f, size * 0.84f, size * 0.84f));

            Add("Frame", 6f, 0.5f, 3.2f, Box(-2.75f, 0f, 0.4f, 0.4f), Box(2.75f, 0f, 0.4f, 0.4f));
            Add("FrameBroken", 6f, 1.2f, 2.4f, Box(-2.75f, 0f, 0.4f, 0.5f), Box(2.75f, 0f, 0.4f, 0.5f));
            Solid("Post", 0.5f, 0.5f, 3f);
            Add("LampPost", 0.5f, 0.5f, 2.4f, Box(0f, 0f, 0.3f, 0.3f));
            Add("LampWall", 0.4f, 0.4f, 0.6f);
            Add("LampFloor", 0.4f, 0.4f, 0.5f);
            Add("Rail_4", 1.4f, 4f, 0.15f);
            Solid("RailEnd", 1.6f, 1f, 1f);
            foreach (string cart in new[] { "Cart", "CartOre" })
                Solid(cart, 1.3f, 2f, 1.3f);
            Solid("CartTipped", 2.4f, 2f, 1.3f);
            Solid("Loco", 1.4f, 3f, 1.9f);
            // three sides and a floor, open to -z
            Add("Lift", 4f, 4f, 6f, Box(-1.85f, 0f, 0.3f, 4f), Box(1.85f, 0f, 0.3f, 4f), Box(0f, 1.85f, 4f, 0.3f));
            Solid("Winch", 3f, 2.4f, 2.2f);
            Add("Bell", 0.8f, 0.8f, 2.2f, Box(0f, 0f, 0.4f, 0.4f));
            Rock("CrystalBig", 3f, 3.2f);
            Rock("CrystalMid", 1.6f, 1.6f);
            Add("CrystalSmall", 0.8f, 0.8f, 0.6f);
            Add("Mushrooms", 1.2f, 1.2f, 0.6f);
            Rock("RockBig", 2.6f, 2.2f);
            Rock("RockMid", 1.5f, 1.2f);
            Add("RockSmall", 0.7f, 0.7f, 0.5f);
            Rock("Stalagmites", 1.8f, 2f);
            Add("ArenaRock", 4f, 4f, MinePlan.ArenaRockHeight, Box(0f, 0f, 3.7f, 2.6f), Box(0f, 0f, 2.6f, 3.7f));
            Rock("EternalStone", 2.6f, MinePlan.StoneHeight);
            Rock("OrePile", 3f, 1.3f);
            Solid("StampMill", 5f, 2.8f, 3.8f);
            Solid("Conveyor", 1.2f, 5f, 1.4f);
            Add("Fossil", 9f, 3f, 3f, Box(0f, 0.3f, 8.6f, 2.2f));
            Add("Bones", 1.6f, 1.2f, 0.5f);
            Solid("Altar", 2.4f, 1f, 1.2f);
            Solid("Pew", 2.2f, 0.7f, 0.9f);
            Solid("Barbara", 1f, 1f, 2.6f);
            Add("Candles", 0.8f, 0.8f, 0.4f);
            Solid("TagBoard", 3f, 0.3f, 2.2f);
            Solid("LampShelf", 2.4f, 0.6f, 2f);
            Solid("Bench", 2f, 0.5f, 0.5f);
            Solid("Locker", 0.9f, 0.5f, 1.9f);
            Solid("PowderKegs", 1.6f, 1.2f, 1.1f);
            Solid("Crates", 1.6f, 1.4f, 1.4f);
            Solid("Tools", 1.2f, 0.5f, 1.2f);
            Add("Pipe_4", 0.4f, 4f, 0.5f);
            Solid("Pump", 1.8f, 1.4f, 1.5f);
            Solid("Boat", 1.4f, 3.2f, 0.8f);
            Add("Planks_4", 2f, 4f, 0.1f);
            Solid("AditGate", 5f, 1f, 3.4f);
            Solid("DrainGate", 3.4f, 1f, 2.6f);
            return props;
        }

        static Rect Box(float x, float z, float width, float depth) => new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);

        // What of a piece stands on the ground (x, z, width, depth, before its turn). Empty: walked over or through.
        public static Rect[] Footprint(string piece) => footprints[piece];
        public static bool Has(string piece) => Props.ContainsKey(piece);
        public static SuburbsKit.Piece Info(string piece) => Props[piece];
        public static string PathOf(string model) => $"{Folder}/{model}.fbx";
    }
}
