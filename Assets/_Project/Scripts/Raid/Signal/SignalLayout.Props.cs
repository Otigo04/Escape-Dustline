using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public static partial class SignalLayout
    {
        static List<Spot> props;

        // Everything placed by hand: the places, the rooms, the technical gear along the ways.
        public static List<Spot> Props => props ??= MakeProps();

        static List<Spot> MakeProps()
        {
            var list = new List<Spot>();
            void P(string piece, float x, float z, float yaw = 0f, float lift = 0f, float scale = 1f) => list.Add(new Spot(piece, x, z, yaw, lift, scale));
            // things in a ring around a middle, looking outwards (turn 0) or wherever turn says
            void Ring(string piece, float x, float z, float radius, float from, int count, float turn, float step = 0f)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = from + i * (step == 0f ? 360f / count : step);
                    P(piece, x + Mathf.Sin(a * Mathf.Deg2Rad) * radius, z + Mathf.Cos(a * Mathf.Deg2Rad) * radius, a + turn);
                }
            }
            void Row(string piece, float x, float z, float dx, float dz, int count, float yaw)
            {
                for (int i = 0; i < count; i++)
                    P(piece, x + dx * i, z + dz * i, yaw);
            }

            // ----- the foot: pass road -----
            P("Van_Tipped", -93f, -106f, 24f);
            P("Barrier", -108f, -100f, 84f);
            P("Signpost", -99.6f, -92.6f, 20f);
            P("Sandbags", -104f, -93f, 10f);
            P("Sandbags", -107f, -93.4f, -14f);
            P("ConcreteBlock", -99f, -112f, 70f);
            P("ConcreteBlock", -112f, -109f, 100f);
            P("Lamp", -101f, -95f, 200f);
            P("CrateStack", -87f, -100f, 30f);
            P("Crate", -85.4f, -97.6f, 12f);
            Row("GuardRail", -72.6f, -76f, 1.1f, 3.84f, 4, 254f);
            Row("GuardRail", -112f, -116f, 4f, 0f, 9, 180f);
            P("NoticeBoard", -86f, -90.6f, 40f);

            // ----- pilgrim camp -----
            P("RadioShrine", -99f, -47.4f, 0f);
            P("Campfire", -98f, -56f);
            Ring("Bench", -98f, -56f, 3.4f, 60f, 3, 0f);
            P("Tent_A", -107f, -52f, 70f);
            P("Tent_B", -108f, -58f, 95f);
            P("Tent_A", -104f, -64f, 150f);
            P("Tent_B", -97f, -66.4f, 185f);
            P("Tent_A", -90.6f, -61f, 240f);
            P("Tent_B", -91f, -52f, 290f);
            P("RadioLine", -104f, -46f, 10f);
            P("RadioLine", -91f, -67f, -40f);
            P("Flags", -98f, -51.6f, 6f);
            P("Flags", -110f, -66f, 60f);
            P("Laundry", -111f, -49f, 80f);
            P("CableDrum_Side", -94.4f, -57.6f, 30f);
            P("Crate", -101.8f, -60.4f, 20f);
            P("Loudspeaker", -84f, -50f, 15f);

            // ----- valley station -----
            P("Gondola", -53.2f, -96.6f, 0f, 0.17f);
            P("Bench", -65.6f, -92f, 270f);
            P("Bench", -64.8f, -98.4f, 180f);
            P("Showcase", -65f, -88.6f);
            P("Table", -61f, -92f, 90f);
            P("Gondola", -47f, -84f, 38f);
            P("CrateStack", -50f, -102.4f, -10f);
            P("CableDrum", -47.4f, -91f, 20f);
            P("CableDrum", -46.8f, -94f, -12f);
            P("Generator", -69.6f, -86f, 90f);
            P("Loudspeaker", -70f, -107.6f, 30f);
            P("Lamp", -61.4f, -103.4f, 90f);
            P("Lamp", -47f, -104.6f, 90f);
            P("Signpost", -40f, -106f, 0f);
            // the line up the mountain
            P("CablePylon", -52.4f, -76f, 175f);
            P("CablePylon", -50f, -20f, 175f);
            P("CablePylon", -47.4f, 16f, 175f);
            P("CablePylon", -45f, 47f, 175f);

            // ----- antenna farm -----
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 4; k++)
                    if (!(i == 1 && k == 2))
                        P("WireMast", -103f + i * 8.4f + (k % 2) * 2.4f, -14f + k * 8.2f, 20f + (i * 37 + k * 53) % 60);
            Ring("GuyAnchor", -90f, -2f, 18f, 20f, 8, 0f);
            P("Searchlight", -92f, 2.6f, 200f);
            P("Generator", -89f, -5.4f, 20f);
            P("Rack", -84.6f, 5f, 0f);
            P("CableDrum", -96f, -8f, 50f);
            P("CableDrum_Side", -80f, -9f, 10f);
            P("CrateStack", -98f, 12f, -20f);
            P("Dish_S", -76f, 8f, 30f);
            P("Dish_S", -78f, 11.4f, 45f);
            P("Loudspeaker", -73f, -4f, 0f);
            P("Sandbags", -88f, -18.6f, 5f);
            P("ConcreteBlock", -101f, 4f, 60f);

            // ----- radio museum -----
            P("BigRadio", -37.4f, -45.6f, 0f);
            P("Showcase", -43f, -46.2f);
            P("Showcase", -40.6f, -46.2f);
            P("Showcase", -33.4f, -46.2f);
            P("Showcase", -42.8f, -51f, 90f);
            P("Bench", -36f, -50.4f, 180f);
            P("TapeMachine", -32f, -51.4f, 270f);
            P("Dish_M", -50f, -45f, 40f);
            P("Dish_M", -28f, -58f, 45f);
            P("DishWreck", -47.6f, -58.4f, 30f);
            P("Bench", -44f, -57f, 180f);
            P("Bench", -33.6f, -57f, 180f);
            P("Lamp", -39f, -57.4f, 90f);
            P("NoticeBoard", -30.4f, -54.4f, 20f);
            P("Loudspeaker", -27.4f, -44f, 45f);
            P("Signpost", -47.4f, -33.6f, 10f);

            // ----- truck park -----
            P("Truck", 14f, -96f, 200f);
            P("Truck", 19f, -97f, 188f);
            P("Truck", 28f, -103f, 262f);
            P("Van_Tipped", 12f, -108f, -30f);
            P("Generator", 24.6f, -92f, 0f);
            P("CrateStack", 32f, -96f, 15f);
            P("Crate", 30f, -93.4f, 40f);
            P("Sandbags", 22f, -88f, 0f);
            P("Sandbags", 25f, -88f, 6f);
            P("ConcreteBlock", 9f, -90f, 20f);
            P("ConcreteBlock", 36f, -108f, 80f);
            P("CableDrum", 20f, -108f, 15f);
            P("CableDrum", 22.6f, -107.6f, -5f);
            P("CableDrum_Side", 17f, -103f, 0f);
            P("Lamp", 25f, -90f, 100f);
            P("Loudspeaker", 37f, -83f, 0f);
            P("Dish_S", 8f, -99f, 60f);

            // ----- west dish: the square of The Lineman -----
            Ring("LinePylon", -82f, 80f, 18f, 0f, 3, 180f);
            Ring("ConcreteTall", -82f, 80f, 12.6f, 30f, 6, 0f);
            Ring("ConcreteBlock", -82f, 80f, 21.4f, 60f, 3, 0f);
            P("Transmitter", -98f, 96f, 35f);
            P("Rack", -101f, 92.6f, 60f);
            P("Rack", -94.4f, 98.6f, 15f);
            P("Generator", -49.4f, 103f, 90f);
            P("CableDrum", -84f, 101.4f, 20f);
            P("CableDrum", -61f, 88f, 80f);
            P("Searchlight", -106f, 74f, 120f);
            P("Loudspeaker", -61f, 66f, 20f);
            P("CrateStack", -103f, 64f, 40f);
            Row("Fence", -96f, 56.6f, 4f, 0f, 3, 180f);
            Row("Fence", -78f, 56.6f, 4f, 0f, 4, 180f);

            // ----- tape archive -----
            for (int i = 0; i < 4; i++)
                foreach (float z in new[] { 69.4f, 71.6f })
                    if (!(i == 1 && z < 70f))
                        P("TapeShelf", -45.6f + i * 3.1f, z, z < 70f ? 0f : 180f);
            for (int i = 0; i < 5; i++)
                P("TapeShelf", -46f + i * 2.5f, 75.3f);
            P("TapeMachine", -33.2f, 75f);
            P("TapeMachine", -33.4f, 70.4f, 270f);
            P("Console", -36.4f, 67.4f, 180f);
            P("Bench", -47f, 62.4f, 200f);
            P("Lamp", -45.6f, 61.6f, 100f);
            P("Loudspeaker", -29.4f, 63f, 30f);
            P("CrateStack", -52f, 66f, 80f);
            P("Dish_M", -61f, 72f, 30f);

            // ----- staff village -----
            void Home(float x, float z, int kind)
            {
                P("Bed", x - 3f, z + 1.6f, 180f + 180f);
                P("Kitchen", x + 1.6f, z + 2.3f);
                if (kind % 2 == 0)
                    P("Table", x - 0.6f, z - 0.4f, 12f);
                else
                    P("Sofa", x - 1.2f, z + 2.1f);
                if (kind == 1)
                    P("TapeMachine", x + 3.1f, z - 1.4f, 90f);
            }
            Home(-33f, 37f, 0);
            Home(-20f, 39f, 1);
            Home(-7f, 35f, 2);
            Home(-34f, 19.4f, 1);
            Home(-3.6f, 15f, 2);
            Home(57f, 108f, 2);
            Home(4f, 100f, 1);
            Home(21f, -66f, 0);
            Home(-104f, 110f, 2);
            P("SchoolDesk", -20.4f, 12.6f);
            P("SchoolDesk", -18.2f, 12.6f);
            P("SchoolDesk", -14.6f, 12.6f);
            P("NoticeBoard", -20.6f, 15.8f);
            P("RadioShrine", -17f, 30.4f, 15f, 0f, 0.8f);
            P("Bench", -21.6f, 31.6f, 300f);
            P("Bench", -14f, 29f, 80f);
            P("Lamp", -28.4f, 23.4f, 0f);
            P("Lamp", -12f, 23f, 90f);
            P("Lamp", -27.6f, 31f, 60f);
            P("Lamp", 4f, 27f, 90f);
            P("Laundry", -13.6f, 38.6f, 80f);
            P("Laundry", -39.6f, 37f, 86f);
            P("Laundry", -9.4f, 22f, 0f);
            P("Flags", -20f, 21.8f, 4f);
            P("Loudspeaker", -9f, 29f, 0f);
            P("WindTurbine", -39f, 30.8f, 30f);
            P("Dish_S", -30.4f, 12.4f, 40f);
            P("Signpost", -35f, 4f, 0f);
            P("NoticeBoard", -1.6f, 28.6f, 40f);
            P("Campfire", -40f, 23.6f);

            // ----- relay hall -----
            P("Transmitter", 40f, -10f);
            for (int i = 0; i < 5; i++)
            {
                P("Rack", 30.4f + i * 1.4f, -8.9f);
                P("Rack", 43.8f + i * 1.4f, -8.9f);
            }
            for (int i = 0; i < 4; i++)
            {
                P("Rack", 32f + i * 1.15f, -14f, 180f);
                P("Rack", 32f + i * 1.15f, -13.1f);
                P("Rack", 44.4f + i * 1.15f, -16f, 180f);
                P("Rack", 44.4f + i * 1.15f, -15.1f);
            }
            P("Console", 38.4f, -14f, 180f);
            P("Console", 41.4f, -14f, 180f);
            P("Generator", 47.6f, -20f, 0f);
            P("CableDrum", 31.4f, -20f, 30f);
            P("Dish_M", 25f, -8f, 45f);
            P("Dish_M", 26f, -33f, 45f);
            P("Dish_M", 56f, -24f, 40f);
            P("ConcreteBlock", 36f, -27f, 0f);
            P("ConcreteBlock", 45f, -27f, 0f);
            P("Sandbags", 33f, -26f, 15f);
            P("Sandbags", 48.6f, -26.4f, -15f);
            P("Searchlight", 54.6f, -35f, 180f);
            P("Loudspeaker", 30.6f, -25.6f, 30f);
            P("Loudspeaker", 53.4f, -10f, 0f);
            P("Lamp", 36f, -24.4f, 0f);
            P("Lamp", 44f, -24.4f, 180f);
            P("LinePylon", 21f, -2f, 10f);
            P("Generator", 27.4f, -20f, 90f);

            // ----- weather garden: the field of The Weatherman -----
            // the road runs along the north-western side
            P("LightningRod", 106f, -84.6f, 75f);
            P("LightningRod", 105f, -94.4f, 120f);
            P("LightningRod", 90.6f, -101f, 190f);
            P("LightningRod", 82f, -95.8f, 235f);
            Ring("ConcreteTall", 96f, -91f, 7.4f, 20f, 4, 0f);
            P("WeatherHut", 84f, -103f, 10f);
            P("WeatherHut", 87f, -106f, -10f);
            P("WeatherHut", 113f, -86f, 280f);
            P("Anemometer", 90f, -105f);
            P("Anemometer", 112.6f, -80f);
            P("Anemometer", 72.6f, -84f);
            Row("RainGauge", 79f, -100f, 1.2f, -1.2f, 5, 0f);
            P("BalloonWeather", 96.6f, -110f, 0f);
            P("BalloonWeather", 108f, -107.6f, 40f);
            P("BalloonWeather", 113.6f, -96f, 10f);
            P("CrateStack", 111.6f, -112.4f, 90f);
            P("Crate", 105f, -113.6f, 10f);
            P("Transmitter", 88f, -68.6f, 0f);
            P("Rack", 84.6f, -69f, -10f);
            P("Rack", 91.4f, -69f, 10f);
            P("Generator", 95.6f, -67.4f, 10f);
            P("Loudspeaker", 113f, -72f, 0f);
            P("WindTurbine", 72f, -110f, 200f);
            P("WindTurbine", 79f, -113f, 200f);
            Row("Fence", 86f, -113.4f, 4f, 0f, 3, 180f);

            // ----- bunker door -----
            P("Sandbags", -19f, 107.4f, 30f);
            P("Sandbags", -9f, 107.4f, -30f);
            P("Lamp", -20.6f, 104f, 0f);
            P("CrateStack", -5f, 109.6f, -20f);
            P("Generator", -23.4f, 110.6f, 70f);
            P("ConcreteBlock", -12f, 97.6f, 10f);
            P("Loudspeaker", -8f, 99f, 0f);
            P("Dish_M", -28f, 104f, 40f);

            // ----- concert hall: the stage lies half a metre up -----
            P("Piano", 22f, 68.8f, 150f, 0.52f);
            P("MicStand", 26.4f, 67.2f, 0f, 0.52f);
            P("MicStand", 28f, 67.4f, 30f, 0.52f);
            P("Bench", 30f, 69.6f, 0f, 0.52f);
            P("OnAirSign", 25f, 70.2f, 0f, 1.6f);
            for (int i = 0; i < 4; i++)
            {
                P("SeatRow", 21.4f, 57.6f + i * 1.9f, 180f);
                P("SeatRow", 28.6f, 57.6f + i * 1.9f, 180f);
            }
            P("Lamp", 21.6f, 52.8f, 0f);
            P("Lamp", 28.4f, 52.8f, 180f);
            P("Flags", 32f, 51.4f, 0f);
            P("NoticeBoard", 17.6f, 51.4f, 10f);
            P("Bench", 10f, 56f, 270f);
            P("Bench", 10f, 60f, 270f);
            P("Loudspeaker", 9f, 50f, 0f);
            P("Truck", 11f, 68f, 6f);
            P("Dish_S", 44.4f, 70f, 30f);

            // ----- mirror lake -----
            P("Jetty", 75f, 5.4f, 0f, 0f, 0.9f);
            P("RowBoat", 81f, 10.6f, 60f, -0.3f);
            P("RowBoat", 87f, 4f, 110f);
            P("Bench", 68f, 23.6f, 330f);
            P("Bench", 80f, 24.4f, 20f);
            P("Flags", 74f, 26f, -4f);
            P("Cairn", 62f, 16f);
            P("Cairn", 88f, 20f);
            P("Lamp", 67f, 3f, 90f);
            P("Loudspeaker", 90f, 8f, 0f);
            P("Tent_A", 86f, 28f, 210f);
            P("Campfire", 82.6f, 28.4f);

            // ----- the studio: the ring of The Announcer -----
            for (int i = 0; i < 20; i++)
            {
                // open where the three ways come in
                float a = i * 18f;
                if (a == 288f || a == 270f || a == 216f || a == 198f || a == 144f || a == 162f)
                    continue;
                P("StudioWall", 86f + Mathf.Sin(a * Mathf.Deg2Rad) * 23.4f, 87f + Mathf.Cos(a * Mathf.Deg2Rad) * 23.4f, a);
            }
            Ring("ConcreteTall", 86f, 87f, 14.4f, 36f, 5, 0f);
            Ring("Loudspeaker", 86f, 87f, 19.4f, 60f, 3, 0f);
            P("OnAirSign", 86f, 93.4f, 0f, 0f, 1.4f);
            P("Console", 81f, 97f, 330f);
            P("TapeMachine", 91.4f, 97.6f, 30f);

            // ----- between the places -----
            // before the Broadcasting House: breastworks across the drive, a truck that brought them, dishes on the lawns
            P("Sandbags", -3.4f, -64.6f, 180f);
            P("Sandbags", 7.6f, -64.4f, 180f);
            P("Searchlight", -8.4f, -61.6f, 20f);
            P("Searchlight", 12.4f, -61.6f, 340f);
            P("Loudspeaker", -5.4f, -68f, 200f);
            P("Dish_M", -12f, -66f, 45f);
            P("Dish_M", -10f, -72f, 45f, 0f, 1.25f);
            P("Dish_M", 11.6f, -72.6f, 45f);
            P("DishWreck", -1f, -34f, 10f);
            P("CableDrum", 8f, -33f, 30f);
            P("Rack", -7f, -39.4f, 0f);
            P("Laundry", 21f, -73f, 10f);
            // before Hotel Longwave: the guards made themselves at home between the trunks
            P("Sandbags", -69.6f, 95.4f, 200f);
            P("Sandbags", -60.2f, 99.4f, 120f);
            P("Dish_M", -85.4f, 108f, 40f);
            P("Loudspeaker", -51.4f, 98f, 160f);
            P("Lamp", -72.6f, 99.4f, 160f);
            P("Lamp", -55.6f, 97.4f, 200f);
            P("CrateStack", -82.4f, 112.4f, 10f);
            // the western meadow
            P("DishWreck", -60f, -12f, 60f);
            P("ConcreteBlock", -56f, -18f, 30f);
            P("Truck", -66f, -18f, 280f);
            P("Dish_S", -58f, 2f, 40f);
            P("Tent_B", -68f, 14f, 160f);
            P("Campfire", -65f, 10f);
            P("RadioLine", -62f, 16f, 20f);
            P("Cairn", -82f, 24f);
            P("Cairn", -96f, 26f);
            Row("Fence", -84f, 21f, 4f, 0f, 3, 176f);
            // wrecks between the relay hall and the weather garden
            P("DishWreck", 60f, -52f, 20f);
            P("DishWreck", 64f, -62f, 130f);
            P("LinePylon", 56f, -56f, 30f);
            P("LinePylon", 76f, -48f, 60f);
            P("CableDrum", 80f, -54f, 40f);
            P("Searchlight", 84f, -44f, 200f);
            P("Dish_M", 90f, -52f, 45f);
            P("Dish_M", 98f, -56f, 45f);
            P("ConcreteBlock", 78f, -38f, 10f);
            P("CrateStack", 74f, -34f, 25f);
            P("Truck", 80f, -28f, 300f);
            P("Loudspeaker", 74f, -64f, 0f);
            // the shoulder in the west
            P("WindTurbine", -62.4f, 58.4f, 30f);
            P("WindTurbine", -114f, 56f, 30f);
            P("Cairn", -90f, 112f);
            P("Bench", -112f, 104f, 300f);
            P("Flags", -92f, 108f, 20f);
            P("Fence", -98f, 114f, 180f);
            P("DishWreck", -46f, 92f, 40f);
            P("Searchlight", -34f, 84f, 180f);
            P("RadioLine", -34f, 52f, 5f);
            // the shoulder in the middle
            P("Truck", 6f, 8f, 100f);
            P("Sandbags", 14f, 6f, 20f);
            P("Dish_S", 2f, -6f, 40f);
            P("Dish_S", -4f, -4f, 50f);
            P("Searchlight", 24f, 12f, 200f);
            P("CrateStack", 30f, 6f, 60f);
            P("ConcreteBlock", 24f, 22f, 90f);
            P("DishWreck", 38f, 18f, 30f);
            P("Tent_B", 36f, 8f, 150f);
            P("Campfire", 32f, 12f);
            // the ridge
            P("WindTurbine", 114f, -20f, 230f);
            P("WindTurbine", 114f, -6f, 230f);
            P("WindTurbine", 114f, 8f, 230f);
            P("WindTurbine", 92f, -10f, 230f);
            P("Searchlight", 100f, 4f, 210f);
            P("Cairn", 101f, -30f);
            P("ConcreteBlock", 84f, -9f, 0f);
            P("Dish_M", 96f, 20f, 40f);
            P("Generator", 110f, 16f, 80f);
            P("Dish_M", 12f, 94f, 45f);
            P("Dish_M", 20f, 104f, 45f);
            P("Dish_M", 28f, 96f, 45f);
            P("Searchlight", 12f, 110f, 200f);
            P("CableDrum_Side", 22f, 92f, 0f);
            P("Flags", -4f, 82f, 14f);
            P("Laundry", 9.6f, 104f, 80f);
            P("Cairn", 4f, 70f);
            P("Bench", 1f, 62f, 300f);
            P("Loudspeaker", 30f, 86f, 0f);
            // the summit
            P("Generator", 95f, 115f, 0f);
            P("CableDrum", 110f, 104f, 60f);
            P("Dish_M", 114f, 92f, 45f);
            P("Dish_M", 114f, 80f, 45f);
            P("Dish_M", 62f, 74f, 45f);
            P("Searchlight", 112f, 64f, 220f);
            P("CrateStack", 74f, 114f, 10f);
            P("Laundry", 51f, 109f, 85f);
            P("Bench", 48f, 95f, 240f);
            P("Cairn", 58f, 66f);
            P("Flags", 88f, 58f, 8f);
            P("ConcreteBlock", 66f, 62f, 30f);
            P("ConcreteBlock", 102f, 56f, 80f);
            P("Fence", 100f, 48f, 170f);

            // the bridge, one metre below the way, between its two piers
            Vector2 way = BridgeTo - BridgeFrom;
            float yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            Vector2 step = way.normalized;
            float free = way.magnitude - PierOut * 2f;
            for (int i = 0; i < BridgePieces; i++)
            {
                Vector2 at = BridgeFrom + step * (PierOut + free * (i + 0.5f) / BridgePieces);
                P("Bridge", at.x, at.y, yaw, 11f - SignalPlan.GroundAt(at.x, at.y), free / BridgePieces / 8f);
            }
            P("BridgeHead", BridgeFrom.x, BridgeFrom.y, yaw, 8f - SignalPlan.GroundAt(BridgeFrom.x, BridgeFrom.y));
            P("BridgeHead", BridgeTo.x, BridgeTo.y, yaw + 180f, 8f - SignalPlan.GroundAt(BridgeTo.x, BridgeTo.y));
            return list;
        }
    }
}
