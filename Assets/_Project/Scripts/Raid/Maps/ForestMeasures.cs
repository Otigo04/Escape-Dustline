using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Written by tools/forest_measures.py from the exported models, do not edit: width, depth and height of each, then the
    // boxes it stands on (x, z, width, depth). Whoever has none is walked through, or over.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestMeasures
    {
        public readonly struct Model
        {
            public readonly Vector3 Size;
            public readonly Rect[] Boxes;

            public Model(Vector3 size, Rect[] boxes)
            {
                Size = size;
                Boxes = boxes;
            }
        }

        public static readonly Dictionary<string, Model> Models = Make();

        static Dictionary<string, Model> Make()
        {
            var models = new Dictionary<string, Model>();
            void Add(string name, float width, float depth, float height, params float[] boxes)
            {
                var rects = new Rect[boxes.Length / 4];
                for (int i = 0; i < rects.Length; i++)
                    rects[i] = new Rect(boxes[i * 4] - boxes[i * 4 + 2] * 0.5f, boxes[i * 4 + 1] - boxes[i * 4 + 3] * 0.5f, boxes[i * 4 + 2], boxes[i * 4 + 3]);
                models[name] = new Model(new Vector3(width, height, depth), rects);
            }

            Add("Forest_BearTrap", 1f, 1f, 0.23f);
            Add("Forest_Birch_A", 2.45f, 2.54f, 5.99f, 0f, 0f, 0.36f, 0.36f);
            Add("Forest_Birch_B", 3.72f, 2.06f, 5.94f, 0f, 0f, 0.6f, 0.4f);
            Add("Forest_Boathouse", 7.79f, 6.17f, 4.93f, -0.05f, 0.35f, 3.1f, 1.1f, 3.4f, 0f, 0.4f, 4.7f, -2.9f, -1.93f, 0.4f, 0.85f, -2.9f, 1.93f, 0.4f, 0.85f, 2.55f, 1.85f, 1.4f, 0.6f, -1.02f, -2.35f, 4.05f, 0.4f, 3.12f, -2.35f, 0.85f, 0.4f, 0.25f, 2.35f, 6.6f, 0.4f);
            Add("Forest_Bridge", 3.22f, 5.96f, 1.83f, -1.4f, 0f, 0.3f, 5.9f, 1.4f, 0f, 0.3f, 5.9f);
            Add("Forest_Bush_A", 1.63f, 1.61f, 1.08f);
            Add("Forest_Bush_B", 1.27f, 1.33f, 0.84f);
            Add("Forest_Campfire", 1.82f, 1.84f, 1.63f, 0f, 0f, 1.2f, 1.2f);
            Add("Forest_Carousel", 6.87f, 6.87f, 5.52f, 0f, 0f, 1.6f, 1.6f, 0f, 0f, 6.4f, 2.65f, -1.13f, 1.13f, 4.14f, 4.14f, 1.13f, -1.13f, 4.14f, 4.14f, 0f, 0f, 2.65f, 6.4f, 1.13f, 1.13f, 4.14f, 4.14f, -1.13f, -1.13f, 4.14f, 4.14f);
            Add("Forest_Cliff_A", 8f, 3.97f, 4.95f, 0f, -0.2f, 8f, 2.9f);
            Add("Forest_Cliff_B", 8f, 3.99f, 4.95f, 0f, -0.2f, 8f, 2.9f);
            Add("Forest_Den", 11.88f, 9.09f, 4.97f, 1f, 3.25f, 9.8f, 2.6f, 4.2f, 2.1f, 3.2f, 2f, -4.6f, 3.2f, 2.6f, 2.2f, 3.6f, -3.9f, 1.6f, 1f, 4.65f, -1f, 2.7f, 6f);
            Add("Forest_Drift_A", 4f, 1.9f, 0.48f);
            Add("Forest_Drift_B", 3f, 2.18f, 0.67f);
            Add("Forest_Drift_C", 6f, 2.61f, 0.85f);
            Add("Forest_FallenGiant", 13.83f, 3.09f, 2.44f, -6.3f, 0.1f, 1.3f, 2.4f, 5.4f, 0.15f, 2.4f, 0.8f, -0.8f, 0f, 10.4f, 1.3f);
            Add("Forest_Fence", 3f, 0.45f, 1.23f, 0f, 0f, 3f, 0.25f);
            Add("Forest_FishTent", 2.36f, 3.24f, 2.21f, 0f, -0.5f, 1.9f, 1.9f);
            Add("Forest_GondolaCabin", 3.02f, 3.98f, 4.49f, 0f, -1.82f, 2.6f, 0.2f, 0f, 1.82f, 2.6f, 0.2f, 0f, -1.47f, 2.3f, 0.5f, 0f, 1.47f, 2.3f, 0.5f, -1.3f, -1.33f, 0.16f, 0.97f, -1.3f, 1.33f, 0.16f, 0.97f, 1.3f, -1.33f, 0.16f, 0.97f, 1.3f, 1.33f, 0.16f, 0.97f);
            Add("Forest_GondolaMast", 3f, 2.92f, 11.98f, 0f, 0f, 2.2f, 2.2f);
            Add("Forest_GondolaStation", 14.02f, 11.89f, 7.91f, 3.5f, 4.5f, 2.4f, 0.55f, -5.15f, 2.9f, 1.15f, 3.1f, 0.1f, 4.3f, 1.6f, 0.8f, -1.9f, 1.9f, 1.9f, 1.5f, 6.2f, -2.45f, 0.45f, 0.45f, -6.1f, 0f, 0.5f, 10.2f, -4.85f, -5.1f, 2.9f, 0.5f, 3.05f, -5.1f, 6.9f, 0.5f, 0.1f, 5.1f, 12.8f, 0.5f);
            Add("Forest_HideRack", 3.04f, 1.12f, 2.29f, 0f, 0f, 2.9f, 0.5f);
            Add("Forest_HighSeat", 2.66f, 3.06f, 4.94f, -1f, -1.23f, 0.3f, 0.3f, -1f, 0.63f, 0.3f, 0.3f, 1f, -1.23f, 0.3f, 0.3f, 1f, 0.63f, 0.3f, 0.3f);
            Add("Forest_HunterHut", 5.02f, 4.11f, 4f, -0.85f, 1f, 1.85f, 0.88f, -1.3f, -0.4f, 0.45f, 0.45f, -2.35f, 0.25f, 0.36f, 1.6f, -1.95f, 0.2f, 0.5f, 2.7f, 1.95f, 0.2f, 0.5f, 2.7f, 1.3f, 0.92f, 0.8f, 0.75f, -1.21f, -1.15f, 1.92f, 0.5f, 1.76f, -1.15f, 0.82f, 0.5f, 0f, 1.55f, 4.34f, 0.5f);
            Add("Forest_IceFloe_A", 3f, 3f, 0.13f);
            Add("Forest_IceFloe_B", 3f, 3f, 0.13f);
            Add("Forest_IceFloe_C", 3f, 3f, 0.13f);
            Add("Forest_IceFloe_Safe", 3f, 3f, 0.2f);
            Add("Forest_Icicles", 2f, 0.26f, 0.9f);
            Add("Forest_Lantern", 0.97f, 0.5f, 2.24f, -0.2f, 0f, 0.2f, 0.2f);
            Add("Forest_LightPole", 1.66f, 0.87f, 3.99f, 0f, 0f, 0.32f, 0.32f);
            Add("Forest_Lodge", 17.5f, 11.55f, 9.97f, -4.05f, 1.75f, 1.31f, 1.33f, -0.15f, 1.75f, 1.31f, 1.33f, 4.35f, 1.55f, 1.1f, 1.1f, 6.9f, 1.7f, 1.1f, 1.1f, 6.6f, -2.35f, 2.1f, 1.15f, -6.1f, 1.75f, 2.3f, 3.5f, 0.9f, -2.6f, 0.6f, 0.6f, -2.1f, 3.85f, 3.4f, 1.2f, 6.7f, -4.12f, 2.3f, 0.7f, 3.3f, -2.45f, 0.5f, 1.9f, 3.3f, 2.65f, 0.5f, 3.9f, -4.82f, -4.85f, 0.5f, 0.5f, 0.62f, -4.85f, 0.5f, 0.5f, -4.82f, -4.2f, 0.2f, 1.3f, 0.62f, -4.2f, 0.2f, 1.3f, 7.05f, 3.92f, 1f, 0.8f, 0.12f, 4.13f, 1f, 0.46f, 2.55f, 4.13f, 1f, 0.46f, -7.95f, -2.65f, 0.5f, 1.5f, -7.95f, 2.3f, 0.5f, 4.6f, 7.95f, -2.55f, 0.5f, 1.7f, 7.95f, 2.35f, 0.5f, 4.5f, -6.1f, 1.75f, 1.15f, 3.6f, 5.6f, 3.95f, 1.5f, 0.75f, -5.8f, -3.4f, 4.8f, 0.5f, 3.7f, -3.4f, 9f, 0.5f, 0f, 4.6f, 16.4f, 0.5f);
            Add("Forest_LogPile_A", 4.07f, 2.34f, 1.69f, 0f, 0f, 4f, 2.2f, 0f, 0f, 4f, 1.2f);
            Add("Forest_LogPile_B", 2.52f, 1.79f, 1.25f, 0.45f, 0.55f, 0.5f, 0.5f, 0f, -0.46f, 2.5f, 0.8f);
            Add("Forest_LogTrap", 5.04f, 1.74f, 3.77f);
            Add("Forest_LogTruck", 2.7f, 9.09f, 3.21f, 0f, 3.4f, 2.4f, 2f, 0f, 1.6f, 2.4f, 1.8f, 0f, -1.95f, 2.5f, 5f);
            Add("Forest_MarketTree", 9.02f, 8.6f, 16f, 0f, 0f, 3.2f, 3.2f);
            Add("Forest_NetTrap", 2.53f, 2.54f, 2.86f);
            Add("Forest_Nutcracker", 1.6f, 1.3f, 4.02f, 0f, 0f, 1.5f, 1.24f);
            Add("Forest_Pine_A", 4.04f, 4f, 7f, 0f, 0f, 0.48f, 0.48f);
            Add("Forest_Pine_B", 2.94f, 3.13f, 9f, 0f, 0f, 0.46f, 0.46f);
            Add("Forest_Pine_C", 5.89f, 5.93f, 11f, 0f, 0f, 0.82f, 0.82f);
            Add("Forest_Pine_D", 3.74f, 3.62f, 5.1f, 0f, 0f, 0.36f, 0.36f);
            Add("Forest_Pine_Dead", 2.82f, 2.31f, 7f, 0f, 0f, 0.5f, 0.5f);
            Add("Forest_Presents_A", 1.77f, 1.64f, 1.08f, 0f, 0f, 1.3f, 1f);
            Add("Forest_Presents_B", 1.25f, 1.01f, 0.75f);
            Add("Forest_RangerHouse", 9f, 7.31f, 5.17f, -3f, 1.75f, 1.2f, 2.1f, -2.1f, -2.88f, 1.8f, 0.55f, 3.3f, 1f, 0.4f, 0.9f, -2.1f, 1.68f, 0.12f, 2.05f, -2.1f, -1.4f, 0.12f, 1.3f, -0.7f, -3.32f, 0.2f, 0.2f, 1.5f, -3.32f, 0.2f, 0.2f, -1f, 2.5f, 1f, 0.4f, -3.85f, 0.33f, 0.5f, 5.25f, 3.85f, 0.33f, 0.5f, 5.25f, 3.05f, 2.2f, 0.8f, 0.75f, 0.75f, 2.32f, 2.2f, 0.75f, 2.5f, -1.62f, 1.5f, 0.55f, -2.27f, -2.3f, 3.65f, 0.5f, 2.67f, -2.3f, 2.85f, 0.5f, 0f, 2.95f, 8.2f, 0.5f);
            Add("Forest_Reeds", 1.77f, 1.25f, 1.66f);
            Add("Forest_Rock_A", 1.47f, 1.14f, 0.95f, 0f, 0f, 1.2f, 1f);
            Add("Forest_Rock_B", 2.29f, 2.03f, 1.63f, 0.15f, 0.1f, 1.8f, 1.5f);
            Add("Forest_Rock_C", 2.84f, 2.66f, 2.56f, 0f, 0.15f, 2.8f, 1.9f);
            Add("Forest_Rock_D", 3.54f, 2.98f, 3.38f, 0f, 0.1f, 3.2f, 2.6f);
            Add("Forest_Sawmill", 21.84f, 12.1f, 7.87f, 8f, 3.7f, 3f, 1.5f, 4.4f, 3.8f, 2.5f, 1.5f, -10.05f, -3.1f, 1.5f, 1.5f, -7.35f, -2.3f, 2.2f, 3.7f, 3.75f, 0.3f, 1.2f, 0.9f, -5.6f, -2.7f, 0.4f, 0.4f, -5.6f, 2.7f, 0.4f, 0.4f, -2.5f, -2.7f, 0.4f, 0.4f, -2.5f, 2.7f, 0.4f, 0.4f, 2.5f, 2.7f, 0.4f, 0.4f, 7.4f, 2.7f, 0.4f, 0.4f, 6.3f, -0.8f, 6.6f, 1.4f, -3.75f, 3.3f, 1.7f, 1.7f, -8.6f, 0f, 0.5f, 10f, 10.2f, 0f, 0.5f, 10f, -6.6f, 4.35f, 3.4f, 0.85f, -5.45f, -5f, 6.7f, 0.5f, 6.25f, -5f, 8.3f, 0.5f, -5.45f, 5f, 6.7f, 0.5f, 6.25f, 5f, 8.3f, 0.5f);
            Add("Forest_Seaplane", 9.71f, 9.13f, 3.95f, -1.85f, -2.4f, 0.7f, 3f, 0.2f, 0.5f, 0.35f, 2f, -0.45f, 0.5f, 1.35f, 2f, -0.45f, -2.45f, 1.5f, 3.9f, -0.45f, 3f, 1.1f, 2.9f, 3.75f, -1.1f, 1.7f, 2f);
            Add("Forest_SignPost", 2.04f, 1.07f, 2.71f, 0f, 0f, 0.22f, 0.22f);
            Add("Forest_SkiRental", 7.13f, 5.03f, 3.98f, -1.6f, 1.2f, 1.5f, 0.45f, 1.4f, -0.35f, 2f, 0.65f, -2.95f, -2.2f, 0.2f, 0.2f, 2.95f, -2.2f, 0.2f, 0.2f, -2.5f, -2.2f, 1f, 0.3f, 2.55f, 0.75f, 0.44f, 2.2f, -2.95f, 0.42f, 0.4f, 3.35f, 2.95f, 0.42f, 0.4f, 3.35f, -2.5f, -1.25f, 1.2f, 0.4f, 1.5f, -1.25f, 3.2f, 0.4f, 0f, 2.1f, 6.2f, 0.4f);
            Add("Forest_Sled", 1.19f, 2.16f, 0.95f, 0f, 0f, 1.1f, 2.1f);
            Add("Forest_SledGate", 5.29f, 1f, 3.85f, -2.38f, 0f, 0.35f, 0.7f, 2.38f, 0f, 0.35f, 0.7f);
            Add("Forest_SnowCar_A", 2.42f, 4.84f, 1.71f, 0f, 0f, 1.8f, 4.2f);
            Add("Forest_SnowCar_B", 3.1f, 4.75f, 1.84f, 0.15f, 0f, 1.8f, 4.2f);
            Add("Forest_Snowman_A", 1.42f, 1.06f, 2.1f, 0f, 0f, 0.95f, 0.95f);
            Add("Forest_Snowman_B", 1.81f, 1.53f, 2.14f, -0.15f, -0.1f, 1f, 0.95f);
            Add("Forest_Snowmobile", 1.19f, 3.01f, 1.32f, 0f, 0f, 0.9f, 2.8f);
            Add("Forest_Stall_A", 3.04f, 2.54f, 3.27f, 0f, 0.88f, 2.8f, 0.62f, 0f, -0.28f, 2.8f, 1.75f);
            Add("Forest_Stall_B", 2.91f, 2.53f, 3.24f, 0f, 0.9f, 2.72f, 0.6f, 0f, -0.15f, 2.6f, 1.9f);
            Add("Forest_Stall_C", 2.96f, 2.48f, 3.31f, 0f, 0.88f, 2.8f, 0.62f, 0f, -0.28f, 2.8f, 1.75f);
            Add("Forest_Stall_D", 2.96f, 2.58f, 3.27f, 0f, 0.88f, 2.8f, 0.62f, 0f, -0.28f, 2.8f, 1.75f);
            Add("Forest_StoneCircle_A", 1.6f, 1.35f, 2.99f, 0f, 0.03f, 1.05f, 0.65f);
            Add("Forest_StoneCircle_B", 1.8f, 1.51f, 2.99f, 0.2f, 0.15f, 1f, 0.85f);
            Add("Forest_StoneCircle_C", 3.56f, 1.23f, 3f, -1.12f, 0f, 0.75f, 0.75f, 1.12f, 0f, 0.75f, 0.75f);
            Add("Forest_Stump_A", 1.33f, 1.22f, 0.6f);
            Add("Forest_Stump_B", 1.56f, 1.52f, 1.3f);
            Add("Forest_Tent_A", 2.7f, 3.03f, 1.92f, 0f, -0.1f, 2f, 2.5f);
            Add("Forest_Tent_B", 3.66f, 3.68f, 3.05f, 0f, 0f, 2.9f, 2.9f);
            Add("Forest_TrailBoard", 2.72f, 1.03f, 2.62f, 0f, 0f, 2.3f, 0.3f);
            return models;
        }
    }
}
