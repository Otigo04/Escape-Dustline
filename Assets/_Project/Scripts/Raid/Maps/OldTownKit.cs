using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The pieces of Old Tungelheim (tools/blender/oldtown, one FBX each in Folder). OldTownMeasures holds what was measured in
    // the models; until a model is there the size of the contract counts. Every piece of this map is its own.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OldTownKit
    {
        public const string Folder = "Assets/_Project/Art/Models/OldTown";
        // a box that begins higher than this is walked under
        public const float HeadRoom = 1.9f;

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float height, float depth, bool solid = true)
            {
                if (!OldTownMeasures.Models.ContainsKey(name))
                    props[name] = new SuburbsKit.Piece(name, width, depth, height, solid);
            }

            // whatever was measured, also pieces this list does not know
            foreach (var pair in OldTownMeasures.Models)
                props[pair.Key] = new SuburbsKit.Piece(pair.Key, pair.Value.Size.x, pair.Value.Size.z, pair.Value.Size.y, pair.Value.Boxes.Length > 0);

            // houses
            foreach (string kind in new[] { "A", "B", "C" })
                Add("Town_House_" + kind, 14f, 8.9f, 14f);
            Add("Town_House_D", 12f, 8.9f, 14f);
            Add("Town_House_E", 12f, 8.9f, 14f);
            Add("Town_RoofStair", 3.8f, 6.57f, 5.67f, false);
            foreach (string kind in new[] { "Bakery", "Clock", "Dolls", "Pub", "Print", "Pharmacy", "Flowers", "Plain_A", "Plain_B" })
                Add("Town_Front_" + kind, 12f, 3.5f, 0.8f);
            Add("Town_Balcony", 2.6f, 1.46f, 1.16f, false);
            Add("Town_Ivy_A", 2.8f, 3.7f, 0.3f, false);
            Add("Town_Ivy_B", 4.4f, 3f, 0.3f, false);
            Add("Town_Chimney_A", 1.24f, 2.3f, 0.94f);
            Add("Town_Chimney_B", 0.9f, 1.95f, 0.9f);
            Add("Town_Dormer", 2.3f, 2.1f, 1.8f);
            Add("Town_Bridge_4", 2.44f, 1.72f, 6.4f, false);
            Add("Town_Bridge_10", 2.44f, 2.16f, 12.4f, false);
            Add("Town_Plank_4", 2.4f, 1.05f, 6.4f, false);
            Add("Town_FacadeRow_A", 16f, 11f, 3f);
            Add("Town_FacadeRow_B", 16f, 11f, 3f);

            // landmarks
            Add("Town_ClockTower", 8f, 26f, 8f);
            Add("Town_Hall", 40f, 12f, 30f);
            Add("Town_HallColumn", 1.6f, 6f, 1.6f);
            Add("Town_FallenBell", 3.4f, 3f, 3.4f);
            Add("Town_CityGate", 14f, 12f, 6f);
            Add("Town_Fountain", 7f, 6f, 7f);
            Add("Town_Theatre", 32f, 9f, 26f);
            Add("Town_Tram", 2.6f, 3.4f, 14f);
            Add("Town_TramWreck", 2.6f, 3.4f, 14f);
            Add("Town_StationStair", 5f, 3f, 6f);
            Add("Town_Tunnel_8", 8f, 5.2f, 24.8f, false);
            Add("Town_Tunnel_End", 1f, 5.2f, 24.8f);
            Add("Town_TunnelColumn", 1f, 4.6f, 1f);
            Add("Town_Platform_8", 8f, 0.2f, 9f, false);
            Add("Town_TunnelRoom", 8f, 3.4f, 6f);
            Add("Town_HourDoor", 3f, 3.2f, 0.5f);
            Add("Town_Float", 4f, 5f, 8f);

            // furnishings of the streets and roofs
            Add("Town_Track_8", 8f, 0.06f, 3.1f, false);
            Add("Town_Lantern", 1.13f, 4.35f, 0.93f);
            Add("Town_Awning", 4.6f, 3.35f, 2.75f, false);
            Add("Town_Stall_A", 3.1f, 2.7f, 2.3f);
            Add("Town_Stall_B", 3.1f, 2.6f, 2.1f);
            Add("Town_Stall_C", 2.8f, 3.15f, 2.75f);
            Add("Town_CafeSet", 3f, 2.45f, 3f);
            Add("Town_PosterColumn", 1.75f, 3.9f, 1.75f);
            Add("Town_Bench", 1.89f, 0.95f, 0.9f);
            Add("Town_Planter", 1.35f, 1.6f, 1.35f);
            Add("Town_Linden", 5.3f, 6.6f, 5.2f);
            Add("Town_Dovecote", 1.76f, 3.05f, 1.71f);
            Add("Town_Laundry_4", 4.42f, 2.2f, 1.08f, false);
            Add("Town_RoofGarden", 4.03f, 1.91f, 2.93f);
            Add("Town_ZipPost", 1.54f, 2.96f, 2.07f);
            Add("Town_JumpMark", 2.1f, 0.07f, 1.5f, false);
            Add("Town_Barricade", 4.7f, 1.85f, 1.61f);
            Add("Town_CrateStack", 2.03f, 1.63f, 1.54f);
            Add("Town_Kiosk", 3f, 3.7f, 2.7f);
            Add("Town_Bollard", 0.42f, 1.02f, 0.42f);
            Add("Town_BikeRack", 2.35f, 1.03f, 1.8f);
            Add("Town_SmugglerCamp", 4.5f, 1.27f, 3.4f);
            Add("Town_ManHole", 1.1f, 0.05f, 1.1f, false);

            // the rooms: groups of furniture against a wall
            Add("Room_Shop_Bakery", 6f, 2.2f, 5f);
            Add("Room_Shop_Clockmaker", 6f, 2.2f, 5f);
            Add("Room_Shop_Dolls", 6f, 2.2f, 5f);
            Add("Room_Shop_Pub", 6f, 2.2f, 5f);
            Add("Room_Shop_Print", 6f, 2.2f, 5f);
            Add("Room_Shop_Pharmacy", 6f, 2.2f, 5f);
            Add("Room_Shop_Tailor", 6f, 2.2f, 5f);
            Add("Room_Flat_Kitchen", 6f, 2.2f, 5f);
            Add("Room_Flat_Bedroom", 6f, 2.2f, 5f);
            Add("Room_Flat_Parlour", 6f, 2.2f, 5f);
            Add("Room_Flat_Bath", 4.3f, 2.2f, 3.7f);
            Add("Room_Flat_Kids", 5.75f, 2.05f, 4.9f);
            Add("Room_Flat_Studio", 6f, 2.2f, 5f);
            return props;
        }

        // The boxes of a piece in the way of a body whose feet stand at this height over its origin (x, z, width, depth, before
        // its turn). Empty: walked over, under or through.
        public static Rect[] Footprint(string piece, float feet = 0f)
        {
            if (OldTownMeasures.Models.TryGetValue(piece, out OldTownMeasures.Model model))
            {
                var found = new List<Rect>();
                foreach (OldTownMeasures.Solid s in model.Boxes)
                    if (s.Low < feet + HeadRoom && s.High > feet + 0.25f)
                        found.Add(s.Area);
                return found.ToArray();
            }
            Vector3 size = Info(piece).Size;
            if (piece == "Town_Linden")
                size = new Vector3(0.7f, size.y, 0.7f);
            return Info(piece).Solid ? new[] { new Rect(-size.x * 0.5f, -size.z * 0.5f, size.x, size.z) } : new Rect[0];
        }

        public static bool Has(string piece) => Props.ContainsKey(piece);

        // a piece nobody has heard of counts as a meter of everything, OldTownCheck names it
        public static SuburbsKit.Piece Info(string piece) => Props.TryGetValue(piece, out SuburbsKit.Piece info) ? info : new SuburbsKit.Piece(piece, 1f, 1f, 1f, true);

        public static string PathOf(string model) => $"{Folder}/{model}.fbx";
    }
}
