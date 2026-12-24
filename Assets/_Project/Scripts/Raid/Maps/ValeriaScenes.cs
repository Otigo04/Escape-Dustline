using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The small places of Valeria between the houses: what people left behind when the towns were cleared, and who came after
    // them. Without them half of the open land was only grass (Orhan, 24.12.: "in valeria ist viel zu wenig los"). Things to
    // see and to hide behind, no loot. ValeriaScenesTests keeps the ways, doors, crates, camps and strongholds free.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ValeriaScenes
    {
        public sealed class Scene
        {
            public readonly string Id;
            public readonly Vector2 At;
            public readonly PropSpot[] Parts;

            public Scene(string id, params PropSpot[] parts)
            {
                Id = id;
                Parts = parts;
                foreach (PropSpot p in parts)
                    At += new Vector2(p.Position.x, p.Position.z) / parts.Length;
            }
        }

        static PropSpot P(string piece, float x, float z, float yaw = 0f) => new PropSpot(piece, new Vector3(x, 0f, z), yaw);

        public static readonly Scene[] All =
        {
            // ----- the south-west, the way in -----
            // the bus to the city stopped coming, the bags are still waiting
            new Scene("last_bus", P("BusStop_Wreck", -53f, -42.3f, 163f), P("Luggage_Pile", -51.6f, -39.8f, 20f), P("Bicycle", -54.2f, -39.6f, 80f)),
            // the last advertisement of the valley
            new Scene("billboard", P("Billboard_Torn", -47.4f, -52.6f, 343f), P("Trash_Burnt", -50.6f, -53f), P("Bench", -53.4f, -54.2f, 340f)),
            // a family with everything on the roof got as far as the hedge
            new Scene("trek", P("Car_Kombi", -50.5f, -34.5f, 15f), P("Luggage_Pile", -48.4f, -32f, 30f), P("Cart_Overturned", -51.5f, -30.6f, 60f), P("Mattress", -48f, -36.6f, 10f),
                P("Grave_Cross", -52.6f, -27.4f), P("Flower_Patch", -51.4f, -27.2f)),
            // somebody fished here every evening
            new Scene("fishing_spot", P("Bench", -42.2f, -28.4f, 90f), P("FireBarrel", -43.6f, -30.4f), P("Bicycle", -44.2f, -27.4f, 20f), P("Lantern_Post", -41.8f, -26.4f)),
            // washing day at the pond, nobody took it down
            new Scene("pond_laundry", P("Clothesline_Colorful", -35.4f, -21.7f), P("Bench", -38.6f, -21.6f, 0f), P("Luggage_Pile", -32.4f, -22f, 70f)),
            // a van that became a home
            new Scene("caravan", P("Car_Van", -14.9f, -50.4f, 0f), P("Couch_Outdoor", -11.9f, -48.3f, 200f), P("FireBarrel", -10.6f, -46.4f)),

            // ----- the west -----
            // the last match: nil-nil, abandoned
            new Scene("football_pitch", P("Goal_Post", -51f, 25.2f, 180f), P("Goal_Post", -48.4f, 13f, 0f), P("Bike_KidsFallen", -54f, 20.4f, 30f), P("Bench", -54.3f, 17.4f, 90f), P("Toys_Pile", -53.2f, 14.4f)),
            // tomatoes behind broken glass
            new Scene("greenhouse", P("Greenhouse_Broken", -53.2f, 31.2f, 90f), P("VegBed", -53.4f, 34.6f), P("VegBed", -53.4f, 36.4f), P("Gnome_Fallen", -52f, 33.2f, 40f), P("BirdFeeder", -51.4f, 28.8f)),
            // apples for cider, the press stands still
            new Scene("cider_press", P("Barrels_Group", -35.6f, -8f, 0f), P("Crates_Stack", -32.2f, -6f, 30f), P("Workbench", -33.6f, -11.4f, 180f), P("Cart_Overturned", -36.4f, -4.4f, 100f)),
            // wood for a winter nobody stayed for
            new Scene("woodcutters", P("HayCart", -41f, 51.4f, 70f), P("Workbench", -40.8f, 54f, 0f), P("Tree_Fallen", -46.4f, 53.8f, 10f), P("Lantern_Post", -43.4f, 50.4f)),

            // ----- the middle -----
            // the nurse had two mattresses and one tent, and then more crosses than mattresses
            new Scene("field_hospital", P("Tarp_Shelter", -15.2f, -20.8f, 180f), P("Mattress", -12.4f, -19f, 90f), P("Mattress", -12.2f, -21.8f, 80f), P("Lantern_Post", -13.8f, -18f),
                P("Grave_Cross", -9.8f, -18.2f), P("Grave_Cross", -8.2f, -17f), P("Flower_Patch", -9f, -20f)),
            // market day on the square
            new Scene("market", P("Tarp_Shelter", -13.9f, 8.7f, 180f), P("Tarp_Shelter", -7.6f, 8.8f, 180f), P("Crates_Stack", -10.6f, 9.1f), P("StringLights", -7.2f, 6.9f),
                P("Workbench", -12.4f, 0.6f, 180f), P("Cart_Overturned", -10.2f, 0.4f, 30f)),
            // the playground behind the terrace
            new Scene("playground", P("Swing_Fixed", 15.4f, 42.4f), P("Slide", 19.4f, 42f, 180f), P("Seesaw_Fixed", 18.2f, 38f, 40f), P("Toys_Pile", 15.4f, 38.6f), P("Bench", 21.4f, 39.4f, 270f)),

            // ----- the north -----
            // the other bus stop, the other people who waited
            new Scene("north_bus", P("BusStop_Wreck", -2f, 52.4f, 270f), P("Luggage_Pile", 0.6f, 53.4f, 50f), P("Bike_KidsFallen", 1f, 51.4f, 10f)),
            // two raiders had enough of the Warlord and got two hundred metres far
            new Scene("deserters", P("Tent_Small", 19.6f, 49f, 200f), P("Campfire", 16.6f, 47.4f), P("Couch_Outdoor", 17.4f, 51.8f, 180f), P("JerryCans", 20.6f, 46f, 20f)),
            // and what the Warlord does with deserters
            new Scene("warning", P("Grave_Cross", 24f, 53f), P("Grave_Cross", 25.7f, 53f), P("Grave_Cross", 27.4f, 53f), P("Board_Graffiti", 23.8f, 50.6f, 20f)),

            // ----- the east -----
            // the cars the camp lives on
            new Scene("car_graveyard", P("Wreck_Kombi", 52.4f, 48f, 20f), P("Wreck_Burned", 49f, 50.6f, 100f), P("Fridge_Dumped", 53.8f, 44.2f, 250f), P("Barrels_Group", 50.8f, 44.4f), P("Trash_Burnt", 48.6f, 47f)),
            // an allotment, still weeded by somebody
            new Scene("allotment", P("Shed", 53f, 39.4f, 270f), P("VegBed", 50.6f, 35f), P("VegBed", 50.6f, 37f), P("Scarecrow", 53.2f, 35f, 230f), P("Planter_Overgrown", 50.4f, 39.6f)),
            // the kitchen of the guard post, the soup is cold
            new Scene("field_kitchen", P("Tarp_Shelter", 38f, 27f, 180f), P("Workbench", 34.8f, 27.6f), P("Picnic_Set", 36.4f, 23.6f, 20f), P("FireBarrel", 39.8f, 24f), P("Crates_Stack", 41f, 27.6f, 90f)),
            // the cows are gone, the hay is not
            new Scene("pasture", P("Trough", 50.4f, -12.2f), P("HayBale", 48.4f, -18f, 30f), P("HayBale", 51f, -17.6f, 75f), P("HayCart", 53.4f, -15f, 10f)),

            // ----- the farm -----
            // the potato harvest, half loaded
            new Scene("potato_harvest", P("HayCart", 13f, -46f, 10f), P("Crates_Stack", 12.6f, -50f, 80f), P("Cart_Overturned", 13.4f, -53f, 20f)),
            // the tractor man repaired everything but the tractor
            new Scene("yard_workshop", P("Workbench", 31.6f, -32.2f, 180f), P("Barrels_Group", 20f, -35.2f, 0f), P("JerryCans", 29.6f, -33.4f, 30f)),
        };

        public static IEnumerable<PropSpot> Spots()
        {
            foreach (Scene scene in All)
                foreach (PropSpot part in scene.Parts)
                    yield return part;
        }

        // Is something of a scene closer than this to its rim?
        public static bool Near(Vector3 p, float gap)
        {
            foreach (Scene scene in All)
                foreach (PropSpot part in scene.Parts)
                {
                    float reach = ValeriaKit.Info(part.Piece).Radius * 0.8f + gap;
                    if ((part.Position - new Vector3(p.x, 0f, p.z)).sqrMagnitude < reach * reach)
                        return true;
                }
            return false;
        }
    }
}
