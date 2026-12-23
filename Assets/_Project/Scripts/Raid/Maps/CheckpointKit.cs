using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The pieces of Checkpoint Zero (tools/blender/checkpoint, one FBX each in Folder). CheckpointMeasures holds what was measured in
    // the models; until a model is there the size of the contract counts. Every piece of this map is its own.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheckpointKit
    {
        public const string Folder = "Assets/_Project/Art/Models/Checkpoint";
        // a box that begins higher than this is walked under
        public const float HeadRoom = 1.9f;

        public static readonly Dictionary<string, SuburbsKit.Piece> Props = Pieces();

        static Dictionary<string, SuburbsKit.Piece> Pieces()
        {
            var props = new Dictionary<string, SuburbsKit.Piece>();
            void Add(string name, float width, float height, float depth, bool solid = true)
            {
                if (!CheckpointMeasures.Models.ContainsKey(name))
                    props[name] = new SuburbsKit.Piece(name, width, depth, height, solid);
            }

            // whatever was measured, also pieces this list does not know
            foreach (var pair in CheckpointMeasures.Models)
                props[pair.Key] = new SuburbsKit.Piece(pair.Key, pair.Value.Size.x, pair.Value.Size.z, pair.Value.Size.y, pair.Value.Boxes.Length > 0);

            // the wall: x is its thickness, z its length
            Add("Wall_Barracks", 14f, 9f, 24f);
            Add("Wall_Breach", 14f, 9f, 12f);
            Add("Wall_Armoury", 14f, 9f, 32f);
            Add("Wall_Gatehouse", 14f, 14f, 24f);
            Add("Wall_Scanner", 14f, 9f, 24f);
            Add("Wall_Cells", 14f, 9f, 24f);
            Add("Wall_Signals", 14f, 15f, 20f);
            Add("Wall_Gate", 10.4f, 3.7f, 0.6f);
            Add("Wall_End", 14f, 9f, 16f);
            Add("Wall_Apron_8", 6f, 1.6f, 8f);
            Add("Wall_Searchlight", 1.6f, 2.4f, 1.6f);
            Add("Wall_Turret", 1.6f, 1.6f, 2.4f);
            Add("Wall_Gun", 1.6f, 1.6f, 2.4f);
            Add("Eye_Tower", 16f, 16f, 16f);

            // the places
            Add("Place_Canopy", 30f, 7f, 26f);
            Add("Place_CustomsHall", 40f, 8f, 30f);
            foreach (string kind in new[] { "Belt_4", "BeltCurve", "BeltEnd" })
                Add("Place_" + kind, 4f, 0.9f, 3f);
            Add("Place_ImpoundShed", 12f, 5f, 9f);
            Add("Place_Bridge", 24f, 10f, 16f);
            Add("Place_BorderHouse", 12f, 7f, 10f);
            foreach (string kind in new[] { "Cafe", "DutyFree", "GuestHouse" })
                Add("Place_" + kind, 14f, 8f, 12f);
            Add("Place_Chapel", 10f, 13f, 14f);
            Add("Place_Plaza", 44f, 0.1f, 44f, false);
            Add("Place_Bandstand", 10f, 6f, 8f);
            Add("Place_Pier", 8f, 1.4f, 3f, false);
            Add("Place_Raft", 3f, 1.4f, 3f, false);
            Add("Place_RaftRope", 24f, 1.5f, 0.8f, false);
            Add("Place_BoatHouse", 7f, 5f, 6f);
            Add("Place_RiverBoat", 3f, 3f, 8f, false);
            Add("Place_Kennels", 14f, 3f, 7f);
            Add("Place_CableMast", 2f, 6f, 2f);

            // the second round: more to search in the west, more to look at in the strip, a whole village
            Add("Place_PetrolStation", 16f, 6f, 12f);
            Add("Place_CaravanHotel", 14f, 8f, 9f);
            Add("Place_FieldHospital", 14f, 5f, 8f);
            Add("Place_Exchange", 7f, 5f, 6f);
            Add("Place_TruckHall", 16f, 7f, 10f);
            Add("Place_FarmRuin", 14f, 7f, 10f);
            Add("Place_Windmill", 9f, 14f, 9f);
            Add("Place_Greenhouse", 12f, 5f, 6f);
            Add("Place_Bunker", 10f, 4f, 8f);
            Add("Place_PlaneWreck", 14f, 4f, 12f);
            Add("Place_SpeakerTower", 4f, 11f, 4f);
            Add("Place_FerrisWheel", 14f, 15f, 6f);
            Add("Place_Bakery", 12f, 8f, 10f);
            Add("Place_Cinema", 14f, 9f, 12f);
            Add("Place_FireStation", 14f, 9f, 11f);
            Add("Place_RowHouses", 18f, 9f, 9f);
            Add("Place_SheepBarn", 12f, 7f, 9f);
            Add("Place_Market", 14f, 4f, 10f);
            Add("Place_Watermill", 11f, 8f, 9f);
            Add("Place_FlowerShop", 7f, 5f, 6f);
            Add("Place_Treehouse", 7f, 9f, 7f);

            // the queue
            foreach (string kind in new[] { "Hatch", "Estate", "Pickup", "Oldtimer", "Van", "Micro", "Taxi", "Police" })
                foreach (string version in new[] { "_A", "_B" })
                    Add("Car_" + kind + version, 1.9f, 2f, 4.5f);
            Add("Car_Flat", 2.3f, 0.6f, 4.6f);
            Add("Car_Camper", 2.4f, 3f, 6.5f);
            Add("Car_BakeryTruck", 2.4f, 3f, 6f);
            Add("Car_Truck", 2.6f, 3.4f, 9f);
            Add("Car_SchoolBus", 2.8f, 3.2f, 11f);
            Add("Car_RamTruck", 3.2f, 3.2f, 9.4f);
            Add("Tank_Border", 3.6f, 3f, 7f);
            Add("Tank_Wreck", 3.6f, 3f, 7f);
            Add("Balloon_Patchwork", 9f, 14f, 9f, false);
            foreach (string kind in new[] { "A", "B", "C", "D" })
                Add("Camp_Tent_" + kind, 4f, 2.6f, 4.5f);
            Add("Camp_Kitchen", 8f, 3f, 6f);
            Add("Camp_Barber", 3f, 2.8f, 3f);
            Add("Camp_TicketBooth", 2.4f, 3f, 2.4f);
            Add("Camp_Goal", 4f, 2.2f, 1.6f);
            Add("Camp_Washing", 4.4f, 2.2f, 1f, false);
            Add("Camp_Library", 3f, 2.4f, 2f);
            Add("Camp_FireBarrel", 0.9f, 1.4f, 0.9f);

            // the impound yard
            Add("Imp_Carousel", 8f, 6f, 8f);
            Add("Imp_PianoStack", 4f, 3f, 3f);
            Add("Imp_Sailboat", 3f, 8f, 7f);
            Add("Imp_Screen", 9f, 6f, 8f);
            Add("Imp_Bear", 1.4f, 2.6f, 1.4f);
            Add("Imp_BikeHeap", 5f, 2f, 4f);
            Add("Imp_Statue", 2f, 4f, 2f);
            Add("Imp_Instruments", 3f, 1.8f, 2.4f);
            Add("Imp_GardenGnomes", 3f, 1f, 2f);
            Add("Imp_ToyPile", 3f, 1.6f, 2.6f);

            // the strip
            foreach (string kind in new[] { "Poppies_A", "Poppies_B", "Poppies_C", "Grass_A", "Grass_B" })
                Add("Strip_" + kind, 4f, 0.7f, 4f, false);
            Add("Strip_Hedgehog", 1.6f, 1.3f, 1.6f);
            Add("Strip_Teeth", 4f, 1.1f, 1.6f);
            Add("Strip_Wire_4", 4f, 1.4f, 1f);
            Add("Strip_Crater", 4f, 0.4f, 4f, false);
            Add("Strip_Mine", 0.6f, 0.2f, 0.6f, false);
            Add("Strip_MineSign", 0.6f, 1.5f, 0.2f);
            Add("Strip_PatrolPath_8", 8f, 0.6f, 2.2f, false);
            Add("Strip_Scarecrow", 1.4f, 2.2f, 0.6f);

            // control posts and luggage
            Add("Post_Barrier", 6.1f, 1.4f, 0.9f);
            Add("Post_Booth", 2f, 2.8f, 2.4f);
            Add("Post_Pit", 5f, 1f, 2.2f, false);
            foreach (string kind in new[] { "A", "B" })
                Add("Post_Sandbags_" + kind, 3f, 1.1f, 1.2f);
            Add("Post_Cones", 2f, 0.7f, 1f, false);
            foreach (string kind in new[] { "A", "B", "C" })
                Add("Post_Signs_" + kind, 1.6f, 2.8f, 0.4f);
            Add("Post_Lamp", 2.7f, 5.2f, 0.7f);
            Add("Post_Loudspeaker", 1.5f, 4.1f, 1.5f);
            Add("Post_FlagRow", 5.4f, 4.9f, 0.5f);
            Add("Post_Barricade", 2.6f, 1.3f, 1.2f);
            Add("Post_Fence_4", 4f, 2.4f, 0.2f);
            foreach (string kind in new[] { "A", "B", "C", "D", "E" })
                Add("Bag_" + kind, 0.7f, 0.6f, 0.4f, false);
            Add("Bag_Cart", 2f, 1.6f, 1f);
            Add("Desk_Visa", 2.4f, 2.2f, 1.9f);

            // the other side
            Add("Far_Cherry_A", 5f, 6f, 5f);
            Add("Far_Cherry_B", 4f, 5f, 4f);
            Add("Far_Table", 3.5f, 1.3f, 2.2f);
            Add("Far_Lampions_6", 6f, 3.4f, 0.4f, false);
            Add("Far_Planter", 1.4f, 1.1f, 0.7f);
            Add("Far_Bench", 1.8f, 0.9f, 0.8f);
            Add("Far_Fountain", 3.8f, 2.2f, 3.8f);
            Add("Far_Signpost", 2.1f, 3.1f, 0.8f);
            Add("Far_Hedge_4", 4f, 1.3f, 0.9f);
            Add("Far_WelcomeArch", 7.1f, 4.8f, 1.2f, false);
            Add("Far_BikeStand", 2.4f, 1.1f, 1.8f);

            // the rooms: groups of furniture against a wall
            foreach (string kind in new[] { "Bunks", "Mess", "Washroom", "GunRacks", "Office", "Archive", "Cell_A", "Cell_B", "Radio", "Switchboard", "ScreenDesk", "Interview", "GuestBeds", "CafeCounter", "DutyFreeShelves", "EyeControl" })
                Add("Room_" + kind, 6f, 2.2f, 5f);
            return props;
        }

        // The boxes of a piece in the way of a body whose feet stand at this height over its origin (x, z, width, depth, before
        // its turn). Empty: walked over, under or through.
        public static Rect[] Footprint(string piece, float feet = 0f)
        {
            if (CheckpointMeasures.Models.TryGetValue(piece, out CheckpointMeasures.Model model))
            {
                var found = new List<Rect>();
                foreach (CheckpointMeasures.Solid s in model.Boxes)
                    if (s.Low < feet + HeadRoom && s.High > feet + 0.25f)
                        found.Add(s.Area);
                return found.ToArray();
            }
            Vector3 size = Info(piece).Size;
            if (piece.StartsWith("Far_Cherry"))
                size = new Vector3(0.7f, size.y, 0.7f);
            return Info(piece).Solid ? new[] { new Rect(-size.x * 0.5f, -size.z * 0.5f, size.x, size.z) } : new Rect[0];
        }

        public static bool Has(string piece) => Props.ContainsKey(piece);

        // a piece nobody has heard of counts as a meter of everything, CheckpointCheck names it
        public static SuburbsKit.Piece Info(string piece) => Props.TryGetValue(piece, out SuburbsKit.Piece info) ? info : new SuburbsKit.Piece(piece, 1f, 1f, 1f, true);

        public static string PathOf(string model) => $"{Folder}/{model}.fbx";
    }
}
