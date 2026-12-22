using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Written by tools/depot_measures.py from the exported models, do not edit: width, depth and height of each, then the
    // boxes it stands on (x, z, width, depth). Whoever has none is walked through, or over.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DepotMeasures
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

            Add("Depot_415_Coach", 3.05f, 14f, 3.83f, 0f, -6.62f, 2.74f, 0.12f, 0f, 6.62f, 2.74f, 0.12f, -1.11f, -5.55f, 0.68f, 2.3f, -1.11f, 0f, 0.68f, 5.6f, -1.11f, 5.55f, 0.68f, 2.3f, 1.11f, -5.55f, 0.68f, 2.3f, 1.11f, 0f, 0.68f, 5.6f, 1.11f, 5.55f, 0.68f, 2.3f);
            Add("Depot_415_Loco", 3.06f, 12f, 4f, 0f, 0f, 3f, 11.6f);
            Add("Depot_Armored_Gun", 2.97f, 10f, 3.98f, 0f, -4.45f, 2.7f, 0.5f, 0f, 4.45f, 2.7f, 0.5f, 0f, 0f, 2.4f, 2.4f, -1.39f, -3.73f, 0.14f, 1.95f, -1.39f, 0f, 0.14f, 3.5f, -1.39f, 3.73f, 0.14f, 1.95f, 1.39f, -3.73f, 0.14f, 1.95f, 1.39f, 0f, 0.14f, 3.5f, 1.39f, 3.73f, 0.14f, 1.95f);
            Add("Depot_Armored_Loco", 2.97f, 11.98f, 3.98f, 0f, -0.2f, 3f, 11.2f);
            Add("Depot_Armored_Vault", 3f, 10f, 4f, 1f, -0.2f, 0.6f, 4.4f, 0.75f, 3.9f, 1.1f, 0.8f, 0f, -4.6f, 2.64f, 0.12f, 0f, 4.6f, 2.64f, 0.12f, 0f, -4f, 2.4f, 1.2f, -1.34f, -2.69f, 0.12f, 3.98f, -1.34f, 3.59f, 0.12f, 2.18f, 1.34f, 0f, 0.12f, 9.36f);
            Add("Depot_Barrier", 5.87f, 0.9f, 2.07f, -2.2f, -0.05f, 0.9f, 0.9f);
            Add("Depot_Bell", 1.23f, 0.96f, 3.12f, 0f, 0f, 0.8f, 0.8f);
            Add("Depot_Bench", 2.36f, 0.8f, 1.08f, 0f, 0f, 2.4f, 0.75f);
            Add("Depot_Board", 8f, 0.54f, 3.21f, 0f, 0f, 8f, 0.5f);
            Add("Depot_Boxcar_A", 2.96f, 10f, 3.74f, 0f, 0f, 3f, 9.6f);
            Add("Depot_Boxcar_B", 2.97f, 10f, 3.8f, 0f, 0f, 3f, 9.6f);
            Add("Depot_Buffer", 2.9f, 2.21f, 1.65f, 0f, -0.2f, 2.6f, 1.6f);
            Add("Depot_Chandelier", 2.8f, 2.79f, 2.4f);
            Add("Depot_ClockPillar", 1.63f, 1.62f, 5f, 0f, 0f, 1.2f, 1.2f);
            Add("Depot_CoalHeap_A", 5.22f, 4.26f, 1.95f, -0.25f, 0f, 3.3f, 2.9f, 1.5f, 0.7f, 1.4f, 1.4f);
            Add("Depot_CoalHeap_B", 3.05f, 2.58f, 1.05f, -0.5f, 0f, 1.7f, 1.7f);
            Add("Depot_CoalStage", 13.79f, 7.82f, 10.99f, 2.4f, 0.6f, 3.4f, 2.2f, -5.6f, 0.45f, 2.4f, 2.4f, -1f, -2.2f, 1.1f, 1.1f, -1f, 3.1f, 1.1f, 1.1f, 2.4f, -2.2f, 1.1f, 1.1f, 2.4f, 3.1f, 1.1f, 1.1f, 5.8f, -2.2f, 1.1f, 1.1f, 5.8f, 3.1f, 1.1f, 1.1f, -2.96f, 0.45f, 0.5f, 2.9f);
            Add("Depot_Express", 3.05f, 16.02f, 3.92f, 0f, -1.2f, 3f, 13.4f, 0f, 6.6f, 2.4f, 2.6f);
            Add("Depot_Express_Coach", 3.08f, 16f, 3.82f, 0f, 0f, 3f, 15.6f);
            Add("Depot_Flat", 3f, 10f, 1.2f);
            Add("Depot_FreightLoco", 3f, 12f, 4.01f, 0f, 0f, 3f, 11.4f);
            Add("Depot_Gantry", 16f, 1.02f, 7f, -7.6f, 0f, 0.8f, 1f, 7.6f, 0f, 0.8f, 1f);
            Add("Depot_Gatehouse", 5f, 3.84f, 3.41f, -0.05f, 0f, 4.1f, 3.1f);
            Add("Depot_Ghost_Coach", 3f, 14f, 3.83f, 0f, -6.62f, 2.74f, 0.12f, 0f, 6.62f, 2.74f, 0.12f, -1.11f, -5.55f, 0.68f, 2.3f, -1.11f, 0f, 0.68f, 5.6f, -1.11f, 5.55f, 0.68f, 2.3f, 1.11f, -5.55f, 0.68f, 2.3f, 1.11f, 0f, 0.68f, 5.6f, 1.11f, 5.55f, 0.68f, 2.3f);
            Add("Depot_Gondola", 2.99f, 10f, 2f, 0f, -4.63f, 2.7f, 0.16f, 0f, 4.63f, 2.7f, 0.16f, 1.4f, 0f, 0.16f, 9.4f, -1.4f, -3.35f, 0.16f, 2.7f, -1.4f, 3.35f, 0.16f, 2.7f);
            Add("Depot_GoodsShed", 26.07f, 12.08f, 7.99f, -8.4f, -2.3f, 0.45f, 0.45f, -8.4f, 2.3f, 0.45f, 0.45f, -4.6f, -2.3f, 0.45f, 0.45f, -4.6f, 2.3f, 0.45f, 0.45f, 4.6f, -2.3f, 0.45f, 0.45f, 4.6f, 2.3f, 0.45f, 0.45f, 8.4f, -2.3f, 0.45f, 0.45f, 8.4f, 2.3f, 0.45f, 0.45f, -6.5f, 0.3f, 0.6f, 0.4f, -9.75f, 4.52f, 3.7f, 0.85f, 9.6f, 4.52f, 3.7f, 0.85f, -12.2f, 0f, 0.75f, 10.6f, 12.2f, 0f, 0.75f, 10.6f, -7.35f, -5.2f, 10.7f, 0.75f, 7.35f, -5.2f, 10.7f, 0.75f, -7.35f, 5.2f, 10.7f, 0.75f, 7.35f, 5.2f, 10.7f, 0.75f);
            Add("Depot_Handcar", 1.7f, 2.71f, 1.6f, 0f, 0f, 1.7f, 2.5f);
            Add("Depot_Hopper", 2.94f, 10f, 3.73f, 0f, 0f, 3f, 9.6f);
            Add("Depot_Hotel", 21.45f, 9.35f, 14f, 0f, 4f, 3f, 1.4f, 0f, 0f, 21.4f, 8f);
            Add("Depot_HumpTower", 4.98f, 4.98f, 12f, 0f, 0f, 3.2f, 3.2f);
            Add("Depot_Kiosk_A", 2.94f, 2.4f, 3f, 0f, -0.15f, 2.8f, 2f);
            Add("Depot_Kiosk_B", 2.94f, 2.4f, 2.98f, 0f, -0.15f, 2.8f, 2f);
            Add("Depot_Lamp", 1.7f, 0.5f, 4.3f, 0f, 0f, 0.4f, 0.4f);
            Add("Depot_LuggageCart", 1.5f, 2.64f, 1.78f, 0f, -0.1f, 1.4f, 2.2f);
            Add("Depot_Luggage_A", 1.69f, 1.26f, 1.38f, -0.05f, 0.03f, 1.5f, 0.95f);
            Add("Depot_Luggage_B", 1.49f, 1.13f, 1.46f, 0f, -0.12f, 1.4f, 0.75f);
            Add("Depot_Luggage_C", 1.03f, 1.07f, 0.94f, -0.05f, 0.02f, 1f, 0.85f);
            Add("Depot_MailBag", 1.12f, 1.07f, 0.72f);
            Add("Depot_MailCar", 2.02f, 4.5f, 2.18f, 0f, 0f, 1.9f, 4.1f);
            Add("Depot_Mannequin", 0.9f, 0.6f, 1.94f, 0.01f, -0.03f, 0.5f, 0.45f);
            Add("Depot_Phone", 1.22f, 1.22f, 2.78f, 0f, -0.02f, 1.15f, 1.1f);
            Add("Depot_Planter", 2.05f, 1.87f, 2.03f, 0f, 0f, 1.3f, 1.3f);
            Add("Depot_Platform", 12f, 6.2f, 1f);
            Add("Depot_PlatformRamp", 3f, 6.2f, 1f);
            Add("Depot_RailStack", 6.09f, 1.94f, 0.92f, 0f, 0f, 5.9f, 1.5f);
            Add("Depot_Rolling", 2.63f, 5.99f, 2.98f, 0f, 0f, 2.6f, 5.9f);
            Add("Depot_Roundhouse_Stall", 15.52f, 15.45f, 10f);
            Add("Depot_Shunter", 2.77f, 7f, 3.4f, 0f, 0f, 2.7f, 6.6f, 0f, 0f, 2.4f, 1.6f);
            Add("Depot_Signal", 2f, 0.8f, 5.19f, -0.5f, 0f, 0.7f, 0.7f);
            Add("Depot_SignalBox", 6.99f, 5.07f, 7f, 0.72f, 0f, 5.2f, 4.3f, -2.72f, 0.1f, 1.2f, 4.6f);
            Add("Depot_SleeperPile", 2.6f, 2.42f, 1.19f, 0f, 0f, 2.5f, 2.3f);
            Add("Depot_St_CafeTable", 1.79f, 1.63f, 1.25f, -0.65f, -0.1f, 0.5f, 0.5f, 0f, 0f, 1f, 1f);
            Add("Depot_St_LostChildren", 2.54f, 1.21f, 2.58f, 0.33f, -0.1f, 1.5f, 0.5f, -0.85f, -0.2f, 0.3f, 0.3f);
            Add("Depot_St_LuggageCat", 1.45f, 1.22f, 1.53f, 0.05f, -0.02f, 1.3f, 0.95f);
            Add("Depot_St_NameBoard", 4.99f, 0.82f, 2.79f, 0f, 0f, 4.3f, 0.4f);
            Add("Depot_St_Piano", 1.85f, 1.66f, 1.73f, 0f, -0.2f, 1.8f, 0.8f, 0.12f, 0.6f, 0.45f, 0.45f);
            Add("Depot_St_Queue", 3.5f, 1.46f, 2.07f, -0.1f, 0.05f, 2.7f, 0.6f);
            Add("Depot_St_ShoeShine", 1.53f, 1.66f, 2.36f, 0f, -0.2f, 1.3f, 1.1f);
            Add("Depot_St_TimetablePillar", 1.83f, 1.8f, 3.5f, 0f, 0f, 1.6f, 1.6f);
            Add("Depot_Station", 33.87f, 16.72f, 16f, -10.2f, -3.2f, 0.5f, 2.3f, -10.2f, 3.2f, 0.5f, 2.3f, 10.2f, -3.2f, 0.5f, 2.3f, 10.2f, 3.2f, 0.5f, 2.3f, -10.2f, -4.7f, 0.85f, 0.85f, -10.2f, 4.7f, 0.85f, 0.85f, -5.9f, -4.7f, 0.85f, 0.85f, -5.9f, 4.7f, 0.85f, 0.85f, 5.9f, -4.7f, 0.85f, 0.85f, 5.9f, 4.7f, 0.85f, 0.85f, 10.2f, -4.7f, 0.85f, 0.85f, 10.2f, 4.7f, 0.85f, 0.85f, 15.6f, 0f, 0.75f, 13.4f, -2.14f, -5.98f, 0.24f, 1.75f, 2.14f, -5.98f, 0.24f, 1.75f, -2.14f, 5.98f, 0.24f, 1.75f, 2.14f, 5.98f, 0.24f, 1.75f, -16.1f, 0f, 0.95f, 14.8f, 16.1f, 0f, 0.95f, 14.8f, -9.2f, -7.2f, 14.4f, 0.95f, 9.2f, -7.2f, 14.4f, 0.95f, -9.2f, 7.2f, 14.4f, 0.95f, 9.2f, 7.2f, 14.4f, 0.95f);
            Add("Depot_Statue", 3.15f, 2.36f, 4.25f, 0f, 0f, 2.2f, 2.2f);
            Add("Depot_SteamCrane", 3f, 6.04f, 6f, 0f, -0.4f, 2.4f, 5.1f);
            Add("Depot_Switch", 2.7f, 0.96f, 1.73f, -0.1f, 0f, 1.4f, 0.8f);
            Add("Depot_Tanker", 2.96f, 10f, 3.79f, 0f, 0f, 2.9f, 9.6f);
            Add("Depot_TicketDesk", 4.16f, 1.36f, 2.7f, 0f, 0f, 4.1f, 1.2f, 0f, 0.24f, 4.1f, 0.3f);
            Add("Depot_Track_Straight", 3f, 6f, 0.32f);
            Add("Depot_TrainShed", 24f, 14f, 9f, -9f, -6.45f, 0.7f, 0.7f, -9f, 6.45f, 0.7f, 0.7f, -3f, -6.45f, 0.7f, 0.7f, -3f, 6.45f, 0.7f, 0.7f, 3f, -6.45f, 0.7f, 0.7f, 3f, 6.45f, 0.7f, 0.7f, 9f, -6.45f, 0.7f, 0.7f, 9f, 6.45f, 0.7f, 0.7f);
            Add("Depot_Tram", 2.66f, 10f, 3.42f, 0f, 0f, 2.6f, 9.8f);
            Add("Depot_Turntable", 18f, 18f, 2.95f, 2.42f, 6.1f, 1.7f, 1.9f, -2.35f, -6.1f, 1.2f, 1.8f);
            Add("Depot_WaitingRow", 3.2f, 1.44f, 1.23f, 0f, 0f, 3.2f, 1.35f);
            Add("Depot_WaterTower", 6f, 6.05f, 13.01f, 0f, 0f, 4.2f, 2.4f, 0f, 0f, 2.4f, 4.2f);
            Add("Depot_WheelSets", 2.02f, 3.69f, 1.19f, 0f, 0f, 1.95f, 2.9f);
            Add("Nordstern_Dining", 4.41f, 14f, 4.18f, -1.44f, -6.63f, 1.18f, 0.14f, 1.44f, -6.63f, 1.18f, 0.14f, -1.44f, 6.63f, 1.18f, 0.14f, 1.44f, 6.63f, 1.18f, 0.14f, 1.62f, -4.55f, 0.74f, 3.4f, -1.52f, -2.35f, 0.9f, 0.84f, -1.52f, -0.35f, 0.9f, 0.84f, -1.52f, 1.65f, 0.9f, 0.84f, -1.52f, 3.65f, 0.9f, 0.84f, 1.52f, -1.1f, 0.9f, 0.84f, 1.52f, 0.95f, 0.9f, 0.84f, 1.52f, 3f, 0.9f, 0.84f, 1.52f, 5.05f, 0.9f, 0.84f, -1.62f, -6.1f, 0.5f, 0.8f, -2.06f, -6.08f, 0.14f, 1.27f, -2.06f, 1.49f, 0.14f, 10.47f, 2.06f, 0f, 0.14f, 13.44f);
            Add("Nordstern_Gangway", 2.32f, 1.97f, 3.36f, -1.03f, 0f, 0.2f, 2f, 1.03f, 0f, 0.2f, 2f);
            Add("Nordstern_Loco", 4.36f, 14.02f, 4.18f, 0f, 2.45f, 4.2f, 8.6f, -1.44f, -6.63f, 1.18f, 0.14f, 1.44f, -6.63f, 1.18f, 0.14f, 1.66f, -5.6f, 0.6f, 1.5f, -2.06f, -5.96f, 0.14f, 1.52f, -2.06f, -2.59f, 0.14f, 1.82f, 2.06f, -4.2f, 0.14f, 5.04f);
            Add("Nordstern_Salon", 4.41f, 14f, 4.21f, -1.45f, 0.62f, 0.9f, 0.9f, -1.45f, -2.55f, 0.9f, 0.9f, 0.96f, 3.35f, 0.66f, 4.44f, 1.62f, -5.9f, 0.62f, 0.8f, -1.44f, -6.63f, 1.18f, 0.14f, 1.44f, -6.63f, 1.18f, 0.14f, -1.44f, 6.63f, 1.18f, 0.14f, 1.44f, 6.63f, 1.18f, 0.14f, 1.28f, -3.18f, 1.34f, 2.3f, 1.83f, 3.35f, 0.34f, 4f, -1.6f, 3.2f, 0.8f, 2.9f, -1.5f, -0.95f, 0.6f, 0.6f, -2.06f, -6.08f, 0.14f, 1.27f, -2.06f, 1.49f, 0.14f, 10.47f, 2.06f, 0f, 0.14f, 13.44f);
            Add("Nordstern_Sleeper", 4.41f, 14f, 4.21f, 1.74f, 6.1f, 0.5f, 1f, 1f, -2.22f, 2f, 0.9f, 1f, 1.44f, 2f, 0.9f, 1f, 5f, 2f, 0.9f, 1.68f, -6f, 0.6f, 1f, -1.44f, -6.63f, 1.18f, 0.14f, 1.44f, -6.63f, 1.18f, 0.14f, -1.44f, 6.63f, 1.18f, 0.14f, 1.44f, 6.63f, 1.18f, 0.14f, -0.42f, -5.07f, 0.1f, 0.42f, -0.42f, -2.38f, 0.1f, 2.16f, -0.42f, 1.23f, 0.1f, 2.26f, -0.42f, 4.67f, 0.1f, 1.82f, 0.84f, -5.24f, 2.4f, 0.1f, 0.84f, -1.68f, 2.4f, 0.1f, 0.84f, 1.98f, 2.4f, 0.1f, 0.84f, 5.54f, 2.4f, 0.1f, 1.72f, -4.75f, 0.5f, 0.62f, 1.72f, -1.19f, 0.5f, 0.62f, 1.72f, 2.47f, 0.5f, 0.62f, -2.06f, -6.08f, 0.14f, 1.27f, -2.06f, 1.49f, 0.14f, 10.47f, 2.06f, 0f, 0.14f, 13.44f);
            Add("Nordstern_Steps", 1.76f, 1.66f, 1.9f);
            return models;
        }
    }
}
