using System.Collections.Generic;
using UnityEngine;
using Prop = Dustline.Raid.OldTownLayout.Prop;

namespace Dustline.Raid
{
    // How the eighteen houses of Old Tungelheim are furnished: shop or hall below, a flat above, something of its own on the
    // roof. No room is rolled: each house tells who lived there (Tale) and when they left. Local meters from the middle of the
    // house, x to the east, z to the north. The furniture groups (Room_*) have tall
    // backs at +z and +x and a free lane that opens to -x. Below they stand as they are, open to the camera. Upstairs one has to
    // get in: the back rooms are entered from the south east, there the backs stand at the inner wall (180), and where the front
    // room is also the way from the stairs, the lane opens to it (90). The player is 1 m wide, every way is made for him
    // (OldTownContentTests walks it). Where a group leaves 0.7 m between two tall pieces, a planter behind them shuts it: that
    // looks like a way and is none. Only data; it goes into OldTownLayout.Props and the builder puts it into the storey.
    //
    // The houses (tools/blender/oldtown/houses.py): 14 m deep, doors in the middle of south and north. The ground floor is a
    // shop in the south and a yard hall in the north, the stairs go up in the north east (house D: north west). Above: a
    // front room in the west, one in the east and a back room in the north.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OldTownRooms
    {
        public readonly struct Item
        {
            public readonly string Piece;
            public readonly int Level;
            public readonly float X, Z, Yaw;

            public Item(string piece, int level, float x, float z, float yaw)
            {
                Piece = piece;
                Level = level;
                X = x;
                Z = z;
                Yaw = yaw;
            }
        }

        public sealed class Home
        {
            public readonly string House, Tale;
            public readonly Item[] Items;

            public Home(string house, string tale, params Item[] items)
            {
                House = house;
                Tale = tale;
                Items = items;
            }
        }

        static Item Down(string piece, float x, float z, float yaw = 0f) => new Item(piece, 0, x, z, yaw);
        static Item Up(string piece, float x, float z, float yaw = 0f) => new Item(piece, 1, x, z, yaw);
        static Item Roof(string piece, float x, float z, float yaw = 0f) => new Item("Town_" + piece, 2, x, z, yaw);

        // Yesterday's supper is in every one of them: all left in the same night, the clocks stand at twenty past eight.
        public static readonly Home[] Homes =
        {
            // ----- Linden Row -----
            new Home("nw1", "Adele Finck, the doll doctor. She promised every child its patient back by Sunday, so she sat up all night. The washing line on the roof is full of clothes no longer than a hand.",
                Down("Room_Shop_Dolls", 3.7f, -2.7f), Down("Town_Bench", -4.6f, -6.2f, 180f), Down("Town_Planter", -6f, -0.2f), Down("Town_CrateStack", -5.6f, 5.8f),
                Up("Room_Flat_Parlour", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Bedroom", -3.74f, 3.8f, 180f),
                Roof("Laundry_4", -3.9f, 4.8f), Roof("Laundry_4", -3.9f, 2.8f), Roof("Bench", 3.8f, -5.8f), Roof("Chimney_A", 5.8f, -5.8f), Roof("Planter", -5.8f, -5.8f)),
            new Home("nw2", "Linden Street 14, a family with two children. The bunk bed is made, the bicycles wait in the yard hall. Papa took the crates up to the roof to see how far the fires were.",
                Down("Room_Flat_Kitchen", 3.7f, -2.7f), Down("Town_Bench", -4.6f, -6.2f, 180f), Down("Town_BikeRack", -5.3f, 5.6f), Down("Town_Planter", 2.2f, 5.9f),
                Up("Room_Flat_Bath", -4.75f, -0.7f), Up("Room_Flat_Kids", 3.7f, -4.2f), Up("Room_Flat_Bedroom", -3.74f, 3.8f, 180f),
                Roof("CrateStack", 2.15f, -4.7f), Roof("CafeSet", -4f, 4.4f), Roof("Planter", -5.8f, -5.8f), Roof("Chimney_B", -3f, -6f), Roof("Planter", 6f, -5.9f)),
            new Home("nw3", "The rope maker. His ropes hang in the bells, the swings and the fire brigade's cable, and one of them hangs from this roof down the wall. He tied it for his neighbours and went last.",
                Down("Town_Laundry_4", 3.25f, -4.6f), Down("Town_Laundry_4", 3.25f, -2.6f), Down("Town_CrateStack", 4.5f, 0f), Down("Town_CrateStack", -4.5f, -5.6f), Down("Town_Bench", -4.6f, -3.4f, 270f), Down("Town_CrateStack", 4.4f, 5.7f),
                Up("Room_Flat_Kitchen", -2.7f, -3.75f, 90f), Up("Room_Flat_Bedroom", 2.7f, 4.15f), Up("Town_CrateStack", 4.4f, -5.8f),
                Roof("CrateStack", -4.5f, -5.6f), Roof("Laundry_4", -3.2f, -2.8f), Roof("Planter", 4.9f, 5.6f), Roof("Chimney_A", 2.2f, 6f)),
            new Home("w1", "Linden Street 3, the painter. Every day the same window, the same square, one person less in it. On the last picture there is nobody.",
                Down("Room_Flat_Parlour", 3.7f, -4.2f), Down("Town_BikeRack", -5.3f, -5.6f), Down("Town_CrateStack", -5.6f, 5.8f), Down("Town_Planter", 2.2f, 5.9f), Down("Town_Planter", 5.33f, -1.04f),
                Up("Room_Flat_Studio", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Parlour", -3.74f, 3.8f, 180f),
                Roof("RoofGarden", -4.2f, 4.6f), Roof("Chimney_A", -5.8f, -5.8f), Roof("Laundry_4", 3.9f, -5.2f)),
            new Home("w2", "The bakery of Hannes Semmel. He baked two hundred bull horns for the festival and a cake for Bruno. The oven is still warm, nobody can say why.",
                Down("Room_Shop_Bakery", 3.7f, -2.7f), Down("Town_Bench", -5.9f, -3.4f, 270f), Down("Town_CrateStack", -5.6f, 5.8f), Down("Town_CrateStack", -3.2f, 5.8f), Down("Town_Planter", -5.9f, -5.9f),
                Up("Room_Flat_Kitchen", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Kids", -3.74f, 3.8f, 180f),
                Roof("Chimney_B", -5.4f, 5.6f), Roof("RoofGarden", -4.2f, -4.8f), Roof("CrateStack", 4.8f, -5.4f), Roof("Planter", 2.6f, -5.8f)),
            new Home("w3", "The Brass Tap. The chairs are up, one stool is not: it is the wide one, for the doorman. Upstairs lived Rosalie Tauber, with forty pigeons on the roof and a game of chess in the parlour.",
                Down("Room_Shop_Pub", 2.7f, -2.7f), Down("Town_CrateStack", -4.5f, -5.7f), Down("Town_CrateStack", 4.4f, 5.7f), Down("Town_Bench", -5.1f, -3f, 270f), Down("Town_Planter", 4.15f, -2.93f),
                Up("Room_Flat_Bedroom", -2.7f, -3.75f, 90f), Up("Room_Flat_Parlour", 2.7f, 4.15f), Up("Town_CrateStack", 4.4f, -5.8f),
                Roof("Dovecote", 4.6f, 5.4f), Roof("Dovecote", 2.2f, 5.4f), Roof("Dovecote", -4.5f, -5.2f), Roof("Bench", -2f, -5.8f), Roof("Chimney_A", 1.2f, -5.8f)),
            new Home("sw1", "The flower shop. She sold roses at the city gate for people who came by bus and had forgotten somebody's birthday. The tubs were watered this morning, by the rain.",
                Down("Town_RoofGarden", 4.2f, -4.4f), Down("Town_Planter", 2.6f, -1.4f), Down("Town_Planter", 4.4f, -1.4f), Down("Town_Planter", -5.9f, -5.9f), Down("Town_Planter", -5.9f, -4.1f), Down("Town_Planter", -5.9f, -2.3f), Down("Town_CrateStack", -5.6f, 5.8f), Down("Town_BikeRack", -2.8f, 5.5f),
                Up("Room_Flat_Bath", -4.75f, -0.7f), Up("Room_Flat_Kitchen", 3.7f, -4.2f), Up("Room_Flat_Bedroom", -3.74f, 3.8f, 180f),
                Roof("RoofGarden", -4.2f, 4.6f), Roof("RoofGarden", -4.2f, -4.8f), Roof("Planter", 5.8f, -5.8f), Roof("Planter", 4f, -5.8f), Roof("Planter", 2.2f, -5.8f)),
            new Home("sw2", "Tram Street 9, the driver of line 4. He heard his own tram go by without him at night. The table is laid for four, the soup is for the cat now.",
                Down("Room_Flat_Parlour", 3.7f, -4.2f), Down("Town_BikeRack", -5.3f, -5.6f), Down("Town_Planter", -6f, 5.9f), Down("Town_CrateStack", -3.6f, 5.8f), Down("Town_Planter", 5.33f, -1.04f),
                Up("Room_Flat_Kitchen", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Kids", -3.74f, 3.8f, 180f),
                Roof("Laundry_4", -3.9f, 5f), Roof("CafeSet", 4.5f, -4.8f), Roof("Chimney_A", -5.8f, -5.8f), Roof("Planter", -3f, -5.8f)),
            new Home("sw3", "The tailor. A singlet of record width lies on his table: Bruno had grown out of the last one. The sheets on the roof were meant to become the curtain of the theatre.",
                Down("Room_Shop_Tailor", 2.7f, -2.7f), Down("Town_Bench", -4.4f, -6.2f, 180f), Down("Town_CrateStack", 4.4f, 5.7f), Down("Town_Planter", -4.9f, -3.6f),
                Up("Room_Flat_Parlour", -2.86f, -3.73f, 90f), Up("Room_Flat_Bedroom", 2.7f, 4.15f), Up("Town_Bench", 3.6f, -6.2f, 180f), Up("Town_Planter", 0.3f, -5.95f),
                Roof("CrateStack", 1.7f, 5.6f), Roof("Laundry_4", -3.2f, -5.2f), Roof("Laundry_4", -3.2f, -3f), Roof("Chimney_A", 4.9f, -5.8f)),
            // ----- Guild Row -----
            new Home("ne1", "The pharmacy of Agnes Lenz. The bags stand ready with a name on each, three were never fetched. What she sold as tea grew on her roof.",
                Down("Room_Shop_Pharmacy", 2.7f, -2.7f), Down("Town_Bench", -5f, -4f, 270f), Down("Town_CrateStack", -4.6f, 5.8f), Down("Town_Planter", -4.9f, -5.9f),
                Up("Room_Flat_Kitchen", 3.2f, -3.75f, 90f), Up("Room_Flat_Parlour", -2.74f, 3.8f, 180f), Up("Town_Planter", -4.9f, -5.9f),
                Roof("RoofGarden", -3.4f, 4.8f), Roof("RoofGarden", -3.4f, -4.8f), Roof("RoofGarden", 3.4f, -4.8f)),
            new Home("ne2", "Guild Street 8, a sign painter and his mother. He painted every shop sign in town, and at the end the barricades. She would not leave without the good coffee cups.",
                Down("Room_Flat_Studio", 3.7f, -4.2f), Down("Town_CrateStack", -5.6f, -5.8f), Down("Town_BikeRack", -5.3f, 5.6f), Down("Town_Planter", 2.2f, 5.9f), Down("Town_Planter", 6.05f, -1.04f),
                Up("Room_Flat_Bedroom", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Kitchen", -3.74f, 3.8f, 180f),
                Roof("CafeSet", 4.3f, -4.6f), Roof("Chimney_B", -5.4f, -5.8f), Roof("Laundry_4", -3.9f, 5f), Roof("Planter", -5.8f, 3f)),
            new Home("ne3", "Ferdinand Blei, the printer. By day he printed KEEP CALM for the mayor, by night LEAVE for everybody else, and hung the sheets on the roof to dry. Upstairs is the table with the forged passes.",
                Down("Room_Shop_Print", 3.7f, -2.7f), Down("Town_CrateStack", -5.6f, -5.8f), Down("Town_CrateStack", -5.6f, -3.6f), Down("Town_CrateStack", -5.6f, 5.8f), Down("Town_BikeRack", -2.8f, 5.5f),
                Up("Room_Flat_Bath", -4.75f, -0.7f), Up("Room_Flat_Parlour", 3.7f, -4.2f), Up("Town_Planter", 5.33f, -1.04f), Up("Room_Flat_Studio", -3.74f, 3.8f, 180f),
                Roof("Chimney_B", -5.4f, 5.8f), Roof("Laundry_4", -3.9f, 4.2f), Roof("Laundry_4", -3.9f, 2.4f), Roof("CrateStack", 5f, -5.4f), Roof("Bench", 2.8f, -5.9f)),
            new Home("e1", "The guest house. Two rooms, both booked for the festival, both beds turned down. One guest left her suitcase, the other left the bill.",
                Down("Room_Flat_Parlour", 2.7f, -2.7f), Down("Town_Bench", -4.4f, -6.2f, 180f), Down("Town_Planter", -4.9f, -3.6f), Down("Town_BikeRack", -4.2f, 5.6f),
                Up("Room_Flat_Bedroom", 3.2f, -3.75f, 90f), Up("Room_Flat_Bedroom", -2.74f, 3.8f, 180f), Up("Town_Bench", -3.5f, -6.2f, 180f),
                Roof("CafeSet", 3.9f, 4.5f), Roof("CafeSet", 3.9f, -4.5f), Roof("Planter", 1.4f, 5.8f), Roof("Planter", -1.7f, 5.8f), Roof("Chimney_A", -1.6f, -5.8f)),
            new Home("e2", "Valentin Uhl, the clockmaker. He kept the tower clock right for thirty years. When it stopped at twenty past eight he stopped all the others too, out of politeness. One he wound up again.",
                Down("Room_Shop_Clockmaker", 3.7f, -2.7f), Down("Town_Bench", -5.9f, -3.4f, 270f), Down("Town_Planter", -5.9f, -5.9f), Down("Town_CrateStack", -5.6f, 5.8f), Down("Town_Planter", 5.68f, 0.42f), Down("Town_Planter", 4.49f, -1.49f),
                Up("Room_Flat_Bath", -4.75f, -0.7f), Up("Room_Flat_Kitchen", 3.7f, -4.2f), Up("Room_Flat_Bedroom", -3.74f, 3.8f, 180f),
                Roof("CafeSet", -4.2f, 4.5f), Roof("Chimney_A", -5.9f, -5.9f), Roof("Bench", -3.6f, -5.8f), Roof("Planter", 4.4f, -5.8f), Roof("Planter", 2.6f, -5.8f)),
            new Home("e3", "Guild Street 2, brother and sister with their grandmother. The wooden train is packed, the wooden bull did not fit. The tomatoes on the roof are ripe.",
                Down("Room_Flat_Kitchen", 3.7f, -2.7f), Down("Town_BikeRack", -5.3f, -5.6f), Down("Town_Planter", -6f, -3f), Down("Town_CrateStack", -5.6f, 5.8f),
                Up("Room_Flat_Kids", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Bedroom", -3.74f, 3.8f, 180f),
                Roof("RoofGarden", -4.2f, 4.6f), Roof("Laundry_4", 3.9f, -5f), Roof("Chimney_A", -5.8f, -5.8f), Roof("Bench", -3.4f, -5.8f)),
            new Home("se1", "Tram Street 20, the stage painter. Half of the forest in the theatre was made on this floor. The landlady complained about the noise of the birds, he had to tell her they were painted.",
                Down("Room_Flat_Studio", 2.7f, -2.7f), Down("Town_CrateStack", -4.5f, -5.7f), Down("Town_CrateStack", -4.6f, 5.8f), Down("Town_Planter", -4.9f, 0f), Down("Town_Planter", 5.05f, 0.44f),
                Up("Room_Flat_Kitchen", 3.2f, -3.75f, 90f), Up("Room_Flat_Kids", -2.74f, 3.8f, 180f), Up("Town_Laundry_4", -3.5f, -5.2f),
                Roof("Laundry_4", -3.2f, -5f), Roof("CrateStack", 4.4f, -5.4f), Roof("Planter", 2.2f, -5.8f), Roof("Chimney_A", 1.2f, 6f)),
            new Home("se2", "Tram Street 22, the prompter. She knew every play by heart and whispered through the wall when the neighbour rehearsed. The night they came she piled up the hall and went over the roofs.",
                Down("Town_Barricade", 3.8f, -5.6f), Down("Town_CrateStack", 5.4f, -3.4f), Down("Town_CrateStack", -5.6f, -5.8f), Down("Town_Bench", -5.9f, -3f, 270f), Down("Town_Planter", 2.8f, -3f), Down("Town_BikeRack", -5.3f, 5.6f),
                Up("Room_Flat_Studio", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Parlour", -3.74f, 3.8f, 180f),
                Roof("CrateStack", -5.5f, -5f), Roof("Dovecote", 5.2f, -5f), Roof("Bench", 2.9f, -5.8f), Roof("Laundry_4", -3.9f, 4.8f)),
            new Home("se3", "Tram Street 24, the stage carpenter and his wife. Trap doors, thrones, one wooden whale. His own bed squeaks to this day.",
                Down("Room_Shop_Tailor", 3.7f, -4.2f), Down("Town_CrateStack", -5.6f, -5.8f), Down("Town_CrateStack", -5.6f, 5.8f), Down("Town_BikeRack", -2.8f, 5.5f),
                Up("Room_Flat_Parlour", -3.75f, -1.45f), Up("Room_Flat_Bath", 4.55f, -4.85f), Up("Room_Flat_Bedroom", -3.74f, 3.8f, 180f),
                Roof("RoofGarden", 4.2f, -4.8f), Roof("CafeSet", -4.4f, -4.6f), Roof("Chimney_B", -5.2f, 5.8f), Roof("Planter", -3f, 5.8f)),
        };
        public static OldTownPlan.House HouseOf(string id) => System.Array.Find(OldTownPlan.Houses, h => h.Id == id);
        public static Home Of(string house) => System.Array.Find(Homes, h => h.House == house);
        // a place of a house on the map, at a height
        public static Vector3 On(string house, float x, float z, float height)
        {
            Vector2 middle = HouseOf(house).Area.center;
            return new Vector3(middle.x + x, height, middle.y + z);
        }
        // everything in and on the houses, on the map
        public static List<Prop> Props()
        {
            var list = new List<Prop>();
            foreach (Home home in Homes)
                foreach (Item i in home.Items)
                {
                    Vector3 at = On(home.House, i.X, i.Z, 0f);
                    list.Add(new Prop(i.Piece, at.x, at.z, i.Yaw, i.Level));
                }
            return list;
        }
    }
}
