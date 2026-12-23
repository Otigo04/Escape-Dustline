using System.Collections.Generic;
using UnityEngine;
using Prop = Dustline.Raid.OldTownLayout.Prop;

namespace Dustline.Raid
{
    // What stands on the streets and in the tunnel of Old Tungelheim, every piece placed by hand and each for a reason: the
    // stalls of the city festival that never closed, the avenue of lindens along the old wall, benches where one waits for a
    // tram, crates where somebody unloaded them. Nothing on a street, in the lane of a tram or the float, where somebody
    // lands from a roof, or before a door (OldTownCheck). Only data; it goes into OldTownLayout.Props. What is in and on the
    // houses is in OldTownRooms.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OldTownDressing
    {
        static Prop P(string piece, float x, float z, float yaw = 0f, string variant = null) => new Prop("Town_" + piece, x, z, yaw, 0, variant);

        // Somebody still heats there: smoke rises from these chimneys (OldTownRooms puts them on the roofs).
        public static readonly Vector3[] WarmChimneys = { OldTownRooms.On("w2", -5.4f, 5.6f, 10.3f), OldTownRooms.On("w3", 1.2f, -5.8f, 10.3f), OldTownRooms.On("e1", -1.6f, -5.8f, 10.3f) };

        // Where nothing may stand: below the zip line, the awnings, and in front of the tunnel stairs. Point and radius.
        public static readonly Vector3[] Landings =
        {
            new Vector3(-17.5f, 2f, 8f), new Vector3(17.5f, 2f, 8f), new Vector3(17.5f, 2f, 35f), new Vector3(-10f, 2f, -8f),
            new Vector3(-75f, 2f, 23f), new Vector3(0f, 2f, -38f), new Vector3(74f, 2f, -42f), new Vector3(-50f, 2f, -132f), new Vector3(0f, 2f, -148f), new Vector3(50f, 2f, -132f)
        };

        public static readonly Prop[] Streets =
        {
            // the market: the festival was to begin at noon. One row of stalls behind the fountain, the way to the town hall stays open
            P("Stall_A", -13.4f, 26f), P("Stall_B", -8.4f, 26f), P("Stall_C", 6.6f, 27.6f), P("Stall_A", 11.4f, 27.6f), P("CrateStack", -10.9f, 29.3f), P("CrateStack", 9f, 30.2f),
            P("Bench", -5.4f, 12f, 270f), P("Bench", 0f, 17.6f), P("Bench", 0f, 6.8f, 180f),
            P("Planter", -4.6f, 34f), P("Planter", 4.6f, 34f), P("Planter", -4.6f, 40f), P("Planter", 4.6f, 40f), P("Lantern", -4.6f, 37f), P("Lantern", 4.6f, 37f), P("PosterColumn", 8.6f, 36.6f),
            // the café in the south east corner, its chairs still out
            P("CafeSet", 11f, -7.4f), P("CafeSet", 15f, -7f), P("CafeSet", 11.4f, -11.4f), P("CafeSet", 15.4f, -11f), P("Planter", 8f, -9.2f), P("Planter", 18.4f, -13.6f), P("Kiosk", -15.4f, -15f), P("BikeRack", -15.6f, -10.6f, 90f),
            // no carts beyond this point
            P("Bollard", -12f, -20f), P("Bollard", -8f, -20f), P("Bollard", -4f, -20f), P("Bollard", 4f, -20f), P("Bollard", 8f, -20f), P("Bollard", 12f, -20f), P("Lantern", -18.6f, -19.4f), P("Lantern", 18.6f, -19.4f),
            P("Lantern", 18.8f, 16.6f), P("Lantern", -18.8f, 18f), P("ManHole", 5f, 21f), P("ManHole", -13f, 4.6f),

            // the avenue along the old wall, and the way up from the station
            P("Linden", -79.1f, -13f), P("Linden", -79.1f, -6f), P("Linden", -79.1f, 1f), P("Linden", -79.1f, 8f), P("Linden", -79.1f, 15f), P("Linden", -79.1f, 34f), P("Linden", -79.1f, 41f),
            P("Bench", -79.2f, -9.5f, 270f), P("Bench", -79.2f, 4.5f, 270f), P("Bench", -79.2f, 11.5f, 270f), P("Bench", -79.2f, 37.5f, 270f), P("Lantern", -79f, 19f),
            // Linden Row: everybody leaves something in the alley
            P("Lantern", -56.4f, 18.6f), P("Lantern", -37.4f, 18.6f), P("BikeRack", -53.2f, 36f, 90f), P("CrateStack", -35.2f, 38f), P("CrateStack", -53.1f, 12f), P("Planter", -35f, 6f), P("Planter", -53f, 6f), P("CrateStack", -35.1f, -12f), P("BikeRack", -53.2f, -15f, 90f),
            P("Bench", -48f, 18.7f, 180f), P("Planter", -41.6f, 18.8f), P("Bench", -66f, 18.7f, 180f), P("Planter", -59.6f, 18.8f), P("Bench", -31f, 18.7f, 180f),
            P("Lantern", -56.4f, -5.4f), P("Lantern", -37.4f, -5.4f), P("Bench", -49f, -5.3f, 180f), P("Planter", -66.4f, -5.2f), P("ManHole", -60f, 23f), P("ManHole", -34f, -2f), P("ManHole", -75f, 32f),
            P("Bench", -66f, 42.8f, 180f), P("Planter", -41f, 42.8f), P("Planter", -51f, 49.3f), P("Planter", -41.2f, 49.3f), P("Lantern", -62f, 49.3f), P("Bench", -57f, 49.4f), P("CrateStack", -70f, 49.2f),

            // Guild Row: wagons were loaded here until the last evening
            P("Lantern", 36.6f, 18.6f), P("Lantern", 54.6f, 18.6f), P("CrateStack", 37f, 38f), P("CrateStack", 54.9f, 36f), P("BikeRack", 36.8f, 9f, 90f), P("Planter", 55f, 6f), P("CrateStack", 54.9f, 13f), P("Planter", 37f, -16f), P("CrateStack", 55f, -12f),
            P("Bench", 31.6f, 18.7f, 180f), P("Planter", 41.6f, 18.8f), P("Bench", 49f, 18.7f, 180f), P("Planter", 66.6f, 18.8f), P("Bench", 60f, 18.7f, 180f),
            P("Lantern", 36.6f, -5.4f), P("Lantern", 54.6f, -5.4f), P("Planter", 41f, -5.2f), P("Bench", 59f, -5.3f, 180f), P("ManHole", 30f, 24.6f), P("ManHole", 60f, -1f), P("ManHole", 75f, 8f),
            P("Bench", 33f, 42.8f, 180f), P("Planter", 60f, 42.8f), P("Planter", 41.2f, 49.3f), P("Planter", 51f, 49.3f), P("Lantern", 61f, 49.3f), P("CrateStack", 31f, 49.2f), P("Bench", 56f, 49.4f),
            P("Lantern", 79.2f, 34f), P("Lantern", 79.2f, 18f), P("Lantern", 79.2f, 2f), P("Planter", 79.2f, 26f), P("Bench", 79.3f, 10f, 90f), P("CrateStack", 79f, -7f),

            // the tram street: two stops, and a lawn below the wall where people waited in the shade
            P("Bench", -5f, -23f), P("Bench", 5f, -23f), P("PosterColumn", 9f, -23f), P("Lantern", -40f, -23.6f), P("Lantern", -62f, -23.6f), P("Lantern", 26f, -23.6f), P("Lantern", 48f, -23.6f), P("Lantern", 68f, -23.6f), P("Planter", -30f, -23.2f), P("Planter", 38f, -23.2f),
            P("Lantern", -30f, -36f), P("Lantern", -52f, -36f), P("Lantern", 14f, -36f), P("Lantern", 38f, -36f), P("Lantern", 62f, -36f), P("Kiosk", 9.4f, -38f), P("Bench", 5.4f, -36.6f), P("Bench", 20f, -36.8f), P("Bench", 44f, -36.8f), P("CrateStack", 25f, -43.4f),
            P("Linden", -50f, -42f), P("Linden", -43f, -48.6f), P("Linden", -36f, -42f), P("Linden", -29f, -48.6f), P("Linden", -22f, -42f), P("Bench", -43f, -39.6f), P("Bench", -29f, -39.6f), P("ManHole", 30f, -30f), P("ManHole", -45f, -30f),
            P("Linden", 52f, -40.6f), P("Linden", 60f, -40.6f), P("Bench", 56f, -40.4f),

            // the city gate: who came by bus, bought flowers here for whoever lived upstairs
            P("Bench", -56f, -64.4f), P("PosterColumn", -52f, -64.2f), P("Lantern", -48f, -63.4f), P("Lantern", -61.4f, -63.6f), P("Stall_A", -42f, -64.2f), P("Planter", -39f, -64.4f), P("Planter", -45f, -64.4f), P("Lantern", -29f, -63.4f),
            P("Linden", -55f, -73f), P("Linden", -46f, -76.4f), P("Linden", -29.4f, -76.4f), P("Bench", -50f, -71f), P("Lantern", -62.6f, -72f), P("Planter", -75.4f, -61f), P("BikeRack", -75f, -57f), P("CrateStack", -77.6f, -50f),
            P("Lantern", -16f, -53.8f), P("Lantern", -40f, -54.2f), P("Lantern", -8f, -53.8f), P("Bench", -3f, -53.6f), P("CrateStack", 4f, -51f), P("Bench", 10f, -53.6f), P("Planter", 7f, -53.6f),

            // Theatre Place: tonight, the last performance
            P("Linden", -3f, -76f), P("Linden", 1.6f, -68.4f), P("Linden", 16f, -76.4f), P("Linden", 22f, -69f), P("Bench", 11.6f, -66.4f), P("Lantern", 6f, -64.6f), P("Bench", -4f, -66f),
            P("PosterColumn", 28.4f, -51f), P("Planter", 32.4f, -54f), P("Planter", 32.4f, -64f), P("Lantern", 27f, -65.6f), P("Lantern", 26.6f, -47.6f), P("BikeRack", 30f, -69f), P("Bench", 31.8f, -49f, 90f),
            // behind the theatre: scenery, trunks and the cart that was to fetch them
            P("CrateStack", 69f, -50f), P("CrateStack", 77.6f, -58f), P("CrateStack", 68.4f, -64f), P("BikeRack", 77.4f, -52f, 90f), P("Lantern", 67.4f, -57f), P("Planter", 68f, -46f), P("Lantern", 67.4f, -72f), P("Barricade", 58f, -76.4f),
        };

        // ----- the tunnel -----

        // North platform z -137 to -128, south platform z -152 to -143. The smugglers have made themselves at home.
        public static readonly Prop[] Below =
        {
            P("SmugglerCamp", -29f, -130.6f), P("CrateStack", -33.4f, -129.6f), P("CrateStack", -24f, -129.4f), P("Bench", -40f, -129.4f), P("Bench", -14f, -129.4f), P("PosterColumn", -8f, -130f), P("Kiosk", 4f, -130f), P("Bench", 13.4f, -129.4f),
            P("SmugglerCamp", 25f, -130.6f), P("CrateStack", 20.4f, -129.6f), P("Barricade", 34f, -130f), P("Bench", 40f, -129.4f), P("CrateStack", 58f, -130f), P("CrateStack", -59f, -130f),
            P("Bench", -10f, -150.4f, 180f), P("CrateStack", -20f, -149.8f), P("SmugglerCamp", -36f, -149.4f), P("CrateStack", -44f, -149.8f), P("Bench", 12f, -150.4f, 180f), P("CrateStack", 24f, -149.8f), P("Barricade", 36f, -149f), P("CrateStack", 50f, -149.6f), P("BikeRack", 43f, -150f), P("CrateStack", -56f, -149.8f),
        };
    }
}
