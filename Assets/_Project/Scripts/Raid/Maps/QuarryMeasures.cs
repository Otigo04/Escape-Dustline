using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Written by tools/quarry_measures.py from the exported models, do not edit: width, depth and height of each, then the
    // boxes it stands on (x, z, width, depth). Whoever has none is walked through, or over.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryMeasures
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

            Add("Quarry_ArenaRock", 3f, 1.91f, 2.4f, 0f, 0f, 2.8f, 1.8f);
            Add("Quarry_Barrier", 4.81f, 0.72f, 1.19f, 0.2f, 0f, 4.1f, 0.2f, -1.95f, 0f, 0.8f, 0.6f);
            Add("Quarry_BeerTable", 2.2f, 1.78f, 0.97f, 0f, 0f, 2.2f, 1.75f);
            Add("Quarry_BeltHead", 3f, 1.5f, 1.01f);
            Add("Quarry_Belt_8", 3.02f, 8f, 0.4f);
            Add("Quarry_Berm_A", 4f, 0.97f, 0.7f, 0f, 0f, 4f, 0.8f);
            Add("Quarry_Berm_B", 4f, 1.03f, 0.7f, 0f, 0f, 4f, 0.8f);
            Add("Quarry_BlastBox", 0.77f, 0.73f, 1.11f, 0f, 0f, 0.7f, 0.6f);
            Add("Quarry_BlastMats", 2.47f, 1.82f, 1.08f, -0.22f, 0f, 2.2f, 1.7f);
            Add("Quarry_BlastSign", 1.34f, 0.59f, 1.95f, 0f, 0f, 1.3f, 0.3f);
            Add("Quarry_BlockStack", 3.99f, 3f, 3.19f, 0f, 0f, 4f, 2.8f, 0f, 0.1f, 3.7f, 1.9f);
            Add("Quarry_Block_A", 3.02f, 1.9f, 1.8f, 0f, 0f, 3f, 1.7f);
            Add("Quarry_Block_B", 2.02f, 1.67f, 2.5f, 0f, 0f, 2f, 1.6f);
            Add("Quarry_Block_C", 4.01f, 2.1f, 1.43f, 0f, 0f, 4f, 1.9f);
            Add("Quarry_BucketWheel", 26.04f, 8.86f, 11.82f, 3.2f, 0f, 5f, 5.2f, 10.4f, -1.9f, 2.8f, 1f, 3.2f, -3.5f, 8.4f, 1.8f, 3.2f, 3.5f, 8.4f, 1.8f, -10.2f, 0f, 5.4f, 2.8f);
            Add("Quarry_Bush_A", 1.44f, 1.31f, 0.8f);
            Add("Quarry_Bush_B", 1.08f, 1.01f, 0.81f);
            Add("Quarry_CableEnd", 5.06f, 5.07f, 5.93f, 0f, 0.7f, 1.3f, 2.6f, 0f, -1.7f, 2.6f, 1.7f);
            Add("Quarry_CableMast", 4.06f, 1.9f, 9.99f, 0f, 0f, 1.7f, 1.7f);
            Add("Quarry_CableTop", 8.64f, 7.93f, 8.94f, 0f, 3.35f, 7.4f, 0.3f, 2.3f, 2.95f, 1.7f, 0.45f, -2.7f, 2.72f, 1.05f, 0.7f, -0.55f, 1.35f, 2.4f, 1.2f, -3.7f, -3.3f, 0.7f, 0.7f, -3.7f, 3.35f, 0.7f, 0.7f, 3.7f, -3.3f, 0.7f, 0.7f, 3.7f, 3.35f, 0.7f, 0.7f);
            Add("Quarry_Canteen", 13.93f, 9.1f, 5f, 2.91f, -3.45f, 0.51f, 0.58f, 3.29f, -3.55f, 0.51f, 0.58f, 4.4f, -0.95f, 1.3f, 1.1f, 3.55f, 1.6f, 4.5f, 0.8f, -5.85f, 3.3f, 0.6f, 0.8f, 3.88f, 3.45f, 4.6f, 0.72f, -2.9f, -4.3f, 0.2f, 0.2f, 4.7f, -4.3f, 0.2f, 0.2f, -6.35f, 0.78f, 0.4f, 5.97f, 6.35f, -2f, 0.4f, 0.41f, 6.35f, 1.88f, 0.4f, 3.76f, -4.55f, 0.75f, 1.75f, 3.1f, -1.65f, 0.75f, 1.75f, 3.1f, -3.37f, -2.45f, 6.33f, 0.4f, 4.26f, -2.45f, 4.53f, 0.4f, 0f, 4f, 13.06f, 0.4f, -6.72f, -3.1f, 0.35f, 0.35f);
            Add("Quarry_CartTrack_4", 1.51f, 4.02f, 0.16f);
            Add("Quarry_Charge", 0.89f, 0.39f, 0.72f);
            Add("Quarry_CliffHigh_A", 8f, 3f, 9f, 0f, 0.15f, 8f, 2.7f);
            Add("Quarry_CliffHigh_B", 8f, 3f, 9f, 0f, 0.15f, 8f, 2.7f);
            Add("Quarry_Cliff_A", 8f, 1.59f, 4f, 0f, 0.1f, 8f, 1.4f);
            Add("Quarry_Cliff_B", 8f, 1.6f, 4f, 0f, 0.1f, 8f, 1.4f);
            Add("Quarry_Cliff_C", 8f, 1.64f, 4f, 0f, 0.1f, 8f, 1.4f);
            Add("Quarry_Cliff_Corner_In", 2f, 2f, 4f, 0.3f, 0f, 1.4f, 2f, 0f, 0.3f, 2f, 1.4f);
            Add("Quarry_Cliff_Corner_Out", 1.88f, 1.85f, 4f, 0.2f, 0.2f, 1.6f, 1.6f);
            Add("Quarry_Cliff_End", 1.99f, 1.93f, 4f, 0.15f, 0f, 1.7f, 1.8f);
            Add("Quarry_ControlHut", 4.06f, 3.97f, 3.97f, 0.25f, 0.4f, 3.2f, 2.9f, -1.45f, -1.5f, 0.66f, 0.56f);
            Add("Quarry_Crusher", 8.94f, 8.26f, 7.76f, 1f, 0f, 4.2f, 5f, -2.85f, -3.2f, 3.1f, 1.2f, -2.85f, 3.2f, 3.1f, 1.2f, 3.8f, 0f, 1.4f, 1.7f, 0.85f, -3.05f, 4.5f, 1.3f, 0.85f, 3.05f, 4.5f, 1.3f);
            Add("Quarry_Deckchairs", 2.96f, 1.54f, 1.02f, -0.99f, 0.08f, 1.03f, 1.34f, 0.99f, 0.08f, 1.03f, 1.34f);
            Add("Quarry_DrillRig", 2.96f, 4.91f, 5.98f, 0f, -0.5f, 2.9f, 3.8f, 0f, 1.8f, 1.2f, 0.9f);
            Add("Quarry_DynamiteCrate", 1.19f, 0.95f, 0.59f, -0.08f, 0f, 1f, 0.7f);
            Add("Quarry_Excavator", 3.86f, 8f, 4.94f, 0.12f, 2.6f, 1.3f, 3f, 0f, -1.6f, 3.9f, 5f);
            Add("Quarry_Fence", 4f, 0.5f, 1.23f, 0f, 0f, 4f, 0.3f);
            Add("Quarry_FuelTank", 4f, 2.09f, 2.78f, 1.72f, -0.42f, 0.65f, 0.5f, -0.2f, 0.12f, 3.6f, 1.8f);
            Add("Quarry_Garage", 19.97f, 11.87f, 7.88f, 8.65f, -0.6f, 1f, 1.7f, 8.55f, 3.2f, 1.35f, 1.4f, -0.9f, 1.2f, 1.48f, 1.25f, 6.54f, 4.92f, 3.2f, 0.55f, 0f, -4.75f, 0.35f, 0.35f, 0f, 4.98f, 0.35f, 0.35f, 2.9f, 4.9f, 2.2f, 0.54f, -9.4f, -2.1f, 0.4f, 6.2f, -9.4f, 4.1f, 0.4f, 2.6f, 9.4f, 0.1f, 0.4f, 10.6f, -8.6f, -2.4f, 1.1f, 2.2f, -5.2f, 4.7f, 4.6f, 0.8f, -0.15f, -5.65f, 3.4f, 0.5f, 8.45f, -3.4f, 1.6f, 1.6f, -8.4f, -5.2f, 2.4f, 0.4f, 0f, -5.2f, 4.4f, 0.4f, 8.4f, -5.2f, 2.4f, 0.4f, 0f, 5.4f, 19.2f, 0.4f, 5f, 0.9f, 1.1f, 2.6f);
            Add("Quarry_GrassDry", 0.96f, 0.96f, 0.56f);
            Add("Quarry_HaulTruck", 5.3f, 8.8f, 5.08f, 0f, 0f, 4.4f, 8.6f, 0f, 0.2f, 4.9f, 7f);
            Add("Quarry_HaulTruck_Wreck", 5.61f, 8.79f, 4.79f, 0f, 0f, 4.8f, 8.8f);
            Add("Quarry_Jetty", 3.06f, 7.09f, 1.15f, -1.27f, 3.2f, 0.24f, 0.24f, 1.27f, 3.2f, 0.24f, 0.24f, -1.3f, -1.85f, 0.18f, 2.5f, -1.3f, 0.5f, 0.18f, 2.2f, -1.3f, 2.4f, 0.18f, 1.6f);
            Add("Quarry_KegStack", 2.42f, 1.66f, 1.69f, 0.67f, -0.24f, 0.95f, 0.75f, -0.47f, 0.21f, 1.6f, 1.4f);
            Add("Quarry_Kestrel", 9.66f, 8.02f, 13.55f, 0f, 0.5f, 7.4f, 6.2f, 3.05f, -2.3f, 2.7f, 1.3f);
            Add("Quarry_LightTower", 1.97f, 1.8f, 5.35f, 0f, 0.05f, 1.3f, 1.7f);
            Add("Quarry_LooseRock", 1.8f, 1.8f, 1.8f, 0f, 0f, 1.5f, 1.5f);
            Add("Quarry_Magazine", 13.96f, 7.97f, 6.21f, 0f, -2.1f, 12.8f, 1.2f, 0f, 1f, 12.6f, 5.6f, -3.7f, -3.17f, 2.1f, 0.5f, 3.7f, -3.17f, 2.1f, 0.5f, -5.75f, -3.2f, 0.6f, 1.6f, 5.75f, -3.2f, 0.6f, 1.6f);
            Add("Quarry_Memorial", 2.14f, 1.58f, 1.44f, 0f, 0.3f, 1.15f, 0.5f);
            Add("Quarry_MineCart", 1.27f, 2f, 1.41f, 0f, 0f, 1.2f, 1.75f);
            Add("Quarry_Nest", 1.17f, 1.14f, 0.7f);
            Add("Quarry_OreBucket", 2.17f, 2.2f, 2.6f, -1f, 0f, 0.14f, 2.1f, 0f, -1f, 2f, 0.14f, 0f, 1f, 2f, 0.14f);
            Add("Quarry_Parasol", 2.48f, 2.37f, 2.52f, 0f, 0f, 0.8f, 0.8f);
            Add("Quarry_Pine", 3.81f, 3.12f, 4.13f, -0.35f, 0f, 0.5f, 0.5f);
            Add("Quarry_PowderKeg", 0.73f, 0.75f, 1.09f, 0f, 0f, 0.66f, 0.66f);
            Add("Quarry_Pump", 2.1f, 1.68f, 2f, 0f, 0f, 1.9f, 1.6f);
            Add("Quarry_Ramp_6", 5.94f, 16f, 4.42f, -2.69f, -2f, 0.62f, 4f, -2.69f, 2f, 0.62f, 4f, -2.69f, 6f, 0.62f, 4f, 2.69f, -2f, 0.62f, 4f, 2.69f, 2f, 0.62f, 4f, 2.69f, 6f, 0.62f, 4f, -2.69f, -0.12f, 0.62f, 16.49f, 2.69f, -0.12f, 0.62f, 16.49f);
            Add("Quarry_Ramp_9", 8.95f, 16f, 4.42f, -4.19f, -2f, 0.62f, 4f, -4.19f, 2f, 0.62f, 4f, -4.19f, 6f, 0.62f, 4f, 4.19f, -2f, 0.62f, 4f, 4.19f, 2f, 0.62f, 4f, 4.19f, 6f, 0.62f, 4f, -4.19f, -0.12f, 0.62f, 16.49f, 4.19f, -0.12f, 0.62f, 16.49f);
            Add("Quarry_Reeds", 1.35f, 0.8f, 1.9f);
            Add("Quarry_Rock_A", 4f, 3.2f, 3.02f, 0f, 0.1f, 3.6f, 2.7f);
            Add("Quarry_Rock_B", 2.73f, 2.2f, 2f, 0f, 0.05f, 2.5f, 1.8f);
            Add("Quarry_Rock_C", 2.2f, 1.61f, 1.14f, 0f, 0.05f, 1.9f, 1.4f);
            Add("Quarry_Rock_D", 1.57f, 1.38f, 0.8f, 0f, 0.05f, 1.4f, 1.2f);
            Add("Quarry_RowBoat", 1.43f, 3.4f, 0.74f, 0f, 0f, 1.3f, 3.2f);
            Add("Quarry_Rubble_Gorge", 13.9f, 2.9f, 4.5f, 0f, 0f, 14f, 2.4f);
            Add("Quarry_Rubble_Ramp", 6.83f, 15.5f, 4.88f);
            Add("Quarry_Scale", 4.36f, 9.56f, 0.5f, -2.05f, 0f, 0.28f, 9.1f, 2.05f, 0f, 0.28f, 9.1f);
            Add("Quarry_ScreenTower", 5.78f, 5.77f, 10.94f, -2f, 1.4f, 1.7f, 1.7f, 0.5f, -2.5f, 1.8f, 0.9f, 0f, 0f, 4.6f, 4.6f);
            Add("Quarry_Siren", 1.3f, 1.3f, 5f, 0f, 0f, 0.5f, 0.5f);
            Add("Quarry_SiteTrailer_A", 5.91f, 2.67f, 3f, 1.2f, -1.03f, 0.9f, 0.5f, -0.2f, 0.12f, 5.2f, 1.9f);
            Add("Quarry_SiteTrailer_B", 6.03f, 2.59f, 3.04f, 2.2f, -0.99f, 0.7f, 0.7f, 0f, 0.28f, 5.9f, 2f);
            Add("Quarry_StoneSaw", 5f, 3.12f, 4f, 0f, 0f, 3.3f, 2f, -2f, 0f, 0.4f, 3f, 2f, 0f, 0.4f, 3f);
            Add("Quarry_TireStack", 2.77f, 2.39f, 1.69f, -0.55f, 0.3f, 1.75f, 1.75f, 0.59f, -0.69f, 1.15f, 1.1f, 0.91f, 0.05f, 1.15f, 1.1f);
            Add("Quarry_ToolRack", 2.3f, 0.8f, 1.94f, 0f, 0f, 2.2f, 0.7f);
            Add("Quarry_WeighHouse", 5.89f, 4.91f, 4f, -2.1f, 0.2f, 0.75f, 2.2f, 0.42f, 1.7f, 0.55f, 0.6f, -0.6f, 1.7f, 0.6f, 0.6f, 2.24f, 0.9f, 0.44f, 1.7f, -2.6f, 0.17f, 0.3f, 3.61f, 2.6f, 0.17f, 0.3f, 3.61f, -1.09f, -1.75f, 3.23f, 0.3f, 2.44f, -1.75f, 0.53f, 0.3f, 0f, 2.1f, 5.4f, 0.3f);
            return models;
        }
    }
}
