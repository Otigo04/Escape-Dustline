using UnityEngine;

namespace Dustline.Raid
{
    // Written by tools/blender/kit2/rooms.py, do not edit: the floor plans the walls and the furniture of the models are built from.
    public static partial class HousePlans
    {
        static HousePlans()
        {
            byModel["House_Single_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -4.25f, -0.4f, 1.2f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(-2.813f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.32f, 0.35f, 4.25f, 3.75f, 1.26f, 1.35f, 1.4f, 90f, false, new Vector3(3.64f, 270f, 2.285f)),
                    new HousePlan.Room(RoomKind.Bedroom, -4.25f, -3.75f, -0.9f, -0.52f, -2f, -0.46f, 1.4f, 180f, false, new Vector3(-3.64f, 90f, -1.823f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.78f, -3.75f, 1.2f, -0.52f, 0.2f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 1.32f, -3.75f, 4.25f, 0.23f, 3f, 0.29f, 1.4f, 180f, true, new Vector3(3.64f, 270f, -2.916f)),
                },
                new[] { 1.26f, -1.55f, 0.12f, 4.4f, 2.4f, 1.26f, 2.9f, 0.12f, 1.7f, 2.4f, 1.78f, 0.29f, 1.04f, 0.12f, 2.4f, 3.975f, 0.29f, 0.55f, 0.12f, 2.4f, -3.475f, -0.46f, 1.55f, 0.12f, 2.4f, -0.9f, -0.46f, 0.8f, 0.12f, 2.4f, 1.08f, -0.46f, 0.36f, 0.12f, 2.4f, -0.84f, -2.105f, 0.12f, 3.29f, 2.4f, -3.795f, 0.63f, 0.85f, 2f, 0.8f, -3.995f, 3.07f, 0.45f, 1.3f, 1.1f, -1.676f, 3.295f, 0.85f, 0.85f, 0.8f, -3.069f, -0.145f, 0.45f, 0.45f, 0.9f, 2.25f, 3.395f, 1.8f, 0.65f, 0.95f, 3.87f, 3.38f, 0.7f, 0.68f, 1.75f, 3.888f, 0.555f, 0.35f, 0.35f, 0.5f, -3.22f, -3.22f, 2f, 1f, 0.9f, -3.57f, -0.85f, 1.3f, 0.6f, 1.75f, -1.944f, -3.52f, 0.45f, 0.4f, 0.75f, -0.41f, -3.344f, 0.68f, 0.45f, 0.85f, -0.525f, -2.765f, 0.45f, 0.65f, 1.5f, -0.44f, -1.91f, 0.62f, 0.62f, 0.9f, 2.15f, -3.495f, 1.6f, 0.45f, 1.75f, 1.825f, -0.175f, 0.95f, 0.75f, 1f, 1.65f, -1.005f, 0.6f, 0.6f, 0.9f, 3.995f, -0.454f, 0.45f, 1f, 1.75f, 3.92f, -1.76f, 0.6f, 0.9f, 0.55f });
            byModel["House_Single_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.2f, -0.95f, 1.2f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, -4.25f, -0.95f, -1.32f, 3.75f, -1.26f, 1.2f, 1.4f, 270f, false, new Vector3(-2.157f, 0f, -0.34f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.32f, 1f, 4.25f, 3.75f, 1.26f, 1.85f, 1.4f, 90f, false, new Vector3(3.64f, 270f, 1.834f)),
                    new HousePlan.Room(RoomKind.Bathroom, 1.32f, -1.55f, 4.25f, 0.88f, 1.26f, 0.1f, 1.4f, 90f),
                    new HousePlan.Room(RoomKind.Bedroom, -4.25f, -3.75f, 1.2f, -1.07f, 0.2f, -1.01f, 1.4f, 180f, false, new Vector3(-0.692f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, 1.32f, -3.75f, 4.25f, -1.67f, 1.26f, -2.75f, 1.4f, 90f, true, new Vector3(3.64f, 270f, -3.07f)),
                },
                new[] { -1.26f, -0.255f, 0.12f, 1.51f, 2.4f, -1.26f, 2.825f, 0.12f, 1.85f, 2.4f, 1.26f, -3.6f, 0.12f, 0.3f, 2.4f, 1.26f, -1.325f, 0.12f, 1.45f, 2.4f, 1.26f, 0.975f, 0.12f, 0.35f, 2.4f, 1.26f, 3.15f, 0.12f, 1.2f, 2.4f, -2.375f, -1.01f, 3.75f, 0.12f, 2.4f, 1.08f, -1.01f, 0.36f, 0.12f, 2.4f, 2.755f, 0.94f, 2.99f, 0.12f, 2.4f, 2.755f, -1.61f, 2.99f, 0.12f, 2.4f, -1.01f, -0.52f, 0.32f, 0.8f, 1.7f, -0.945f, 0.236f, 0.45f, 0.45f, 0.9f, -3.22f, 3.295f, 2f, 0.85f, 0.8f, -3.57f, -0.695f, 1.3f, 0.45f, 1.1f, -1.525f, 3.12f, 0.35f, 1.2f, 1.75f, -3.47f, 1.714f, 1.5f, 1.5f, 0.75f, -3.795f, 0.415f, 0.85f, 0.85f, 0.8f, -1.575f, 2.254f, 0.45f, 0.45f, 0.9f, 2.25f, 3.395f, 1.8f, 0.65f, 0.95f, 3.87f, 3.38f, 0.7f, 0.68f, 1.75f, 1.525f, 2.765f, 0.35f, 0.35f, 0.5f, 1.69f, -1.135f, 0.68f, 0.45f, 0.85f, 3.895f, 0.625f, 0.65f, 0.45f, 1.5f, 3.91f, -1.21f, 0.62f, 0.62f, 0.9f, 3.1f, 0.675f, 0.35f, 0.35f, 0.5f, -3.22f, -1.6f, 2f, 1f, 0.9f, -3.92f, -3.07f, 0.6f, 1.3f, 1.75f, -3.223f, -3.52f, 0.45f, 0.4f, 0.75f, 3.261f, -1.925f, 1.6f, 0.45f, 1.75f });
            byModel["House_Single_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -1.2f, -0.4f, 4.25f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(3.64f, 270f, 0.9f)),
                    new HousePlan.Room(RoomKind.Kitchen, -4.25f, 0.35f, -1.32f, 3.75f, -1.26f, 1.35f, 1.4f, 270f, false, new Vector3(-3.64f, 90f, 2.285f)),
                    new HousePlan.Room(RoomKind.Bedroom, 0.9f, -3.75f, 4.25f, -0.52f, 2f, -0.46f, 1.4f, 180f, false, new Vector3(3.64f, 270f, -1.356f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.2f, -3.75f, 0.78f, -0.52f, -0.2f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, -4.25f, -3.75f, -1.32f, 0.23f, -3f, 0.29f, 1.4f, 180f, true, new Vector3(-2f, 0f, -3.14f)),
                },
                new[] { -1.26f, -1.55f, 0.12f, 4.4f, 2.4f, -1.26f, 2.9f, 0.12f, 1.7f, 2.4f, -3.975f, 0.29f, 0.55f, 0.12f, 2.4f, -1.78f, 0.29f, 1.04f, 0.12f, 2.4f, -1.08f, -0.46f, 0.36f, 0.12f, 2.4f, 0.9f, -0.46f, 0.8f, 0.12f, 2.4f, 3.475f, -0.46f, 1.55f, 0.12f, 2.4f, 0.84f, -2.105f, 0.12f, 3.29f, 2.4f, 3.795f, 2.72f, 0.85f, 2f, 0.8f, 3.57f, -0.145f, 1.3f, 0.45f, 1.1f, 2.689f, 3.545f, 1.2f, 0.35f, 1.75f, 1.525f, 3.295f, 0.85f, 0.85f, 0.8f, 1.062f, -0.145f, 0.45f, 0.45f, 0.9f, -2.25f, 3.395f, 1.8f, 0.65f, 0.95f, -3.88f, 3.37f, 0.68f, 0.7f, 1.75f, -4.045f, 0.555f, 0.35f, 0.35f, 0.5f, 1.43f, -2.72f, 1f, 2f, 0.9f, 3.57f, -3.42f, 1.3f, 0.6f, 1.75f, 2.575f, -3.52f, 0.45f, 0.4f, 0.75f, -0.83f, -3.344f, 0.68f, 0.45f, 0.85f, -0.945f, -2.765f, 0.45f, 0.65f, 1.5f, -0.86f, -2.06f, 0.62f, 0.62f, 0.9f, -1.575f, -0.6f, 0.45f, 1.6f, 1.75f, -3.745f, -3.345f, 0.95f, 0.75f, 1f, -3.92f, -2.213f, 0.6f, 0.6f, 0.9f, -3.995f, -0.3f, 0.45f, 1f, 1.75f, -3.92f, -1.307f, 0.6f, 0.9f, 0.55f });
            byModel["House_Single_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.2f, -0.95f, 1.2f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, 1.32f, -0.95f, 4.25f, 3.75f, 1.26f, 1.2f, 1.4f, 90f, false, new Vector3(2f, 0f, -0.34f)),
                    new HousePlan.Room(RoomKind.Kitchen, -4.25f, 1f, -1.32f, 3.75f, -1.26f, 1.85f, 1.4f, 270f, false, new Vector3(-2f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, -4.25f, -1.55f, -1.32f, 0.88f, -1.26f, 0.1f, 1.4f, 270f),
                    new HousePlan.Room(RoomKind.Bedroom, -1.2f, -3.75f, 4.25f, -1.07f, -0.2f, -1.01f, 1.4f, 180f, false, new Vector3(1.449f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, -4.25f, -3.75f, -1.32f, -1.67f, -1.26f, -2.75f, 1.4f, 270f, true, new Vector3(-3.64f, 90f, -2.53f)),
                },
                new[] { 1.26f, -0.255f, 0.12f, 1.51f, 2.4f, 1.26f, 2.825f, 0.12f, 1.85f, 2.4f, -1.26f, -3.6f, 0.12f, 0.3f, 2.4f, -1.26f, -1.325f, 0.12f, 1.45f, 2.4f, -1.26f, 0.975f, 0.12f, 0.35f, 2.4f, -1.26f, 3.15f, 0.12f, 1.2f, 2.4f, -1.08f, -1.01f, 0.36f, 0.12f, 2.4f, 2.375f, -1.01f, 3.75f, 0.12f, 2.4f, -2.755f, 0.94f, 2.99f, 0.12f, 2.4f, -2.755f, -1.61f, 2.99f, 0.12f, 2.4f, 1.01f, -0.52f, 0.32f, 0.8f, 1.7f, 0.945f, 0.236f, 0.45f, 0.45f, 0.9f, 3.795f, 2.72f, 0.85f, 2f, 0.8f, 1.575f, 3.07f, 0.45f, 1.3f, 1.1f, 3.468f, -0.745f, 1.2f, 0.35f, 1.75f, 3.47f, 0.301f, 1.5f, 1.5f, 0.75f, 2.397f, 3.295f, 0.85f, 0.85f, 0.8f, 3.088f, 3.495f, 0.45f, 0.45f, 0.9f, -3.895f, 1.93f, 0.65f, 1.8f, 0.95f, -3.88f, 3.37f, 0.68f, 0.7f, 1.75f, -3.012f, 1.68f, 0.9f, 1.3f, 0.75f, -3.1f, 3.545f, 0.35f, 0.35f, 0.5f, -3.844f, -1.18f, 0.45f, 0.68f, 0.85f, -3.736f, 0.625f, 0.65f, 0.45f, 1.5f, -1.952f, -1.07f, 0.9f, 0.9f, 1.75f, -3.16f, -1.21f, 0.62f, 0.62f, 0.9f, -3.1f, 0.675f, 0.35f, 0.35f, 0.5f, 3.22f, -3.22f, 2f, 1f, 0.9f, 3.92f, -1.75f, 0.6f, 1.3f, 1.75f, 3.223f, -1.3f, 0.45f, 0.4f, 0.75f, -3.42f, -3.495f, 1.6f, 0.45f, 1.75f });
            byModel["House_SingleUpper_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.2f, -0.95f, 1.2f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, -4.25f, -0.95f, -1.32f, 3.75f, -1.26f, 1.2f, 1.4f, 270f, false, new Vector3(-2f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.32f, 1f, 4.25f, 3.75f, 1.26f, 1.85f, 1.4f, 90f, false, new Vector3(2.157f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, 1.32f, -1.55f, 4.25f, 0.88f, 1.26f, 0.1f, 1.4f, 90f),
                    new HousePlan.Room(RoomKind.Bedroom, -4.25f, -3.75f, 1.2f, -1.07f, 0.2f, -1.01f, 1.4f, 180f, false, new Vector3(-0.692f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, 1.32f, -3.75f, 4.25f, -1.67f, 1.26f, -2.75f, 1.4f, 90f, true, new Vector3(3.64f, 270f, -3.07f)),
                },
                new[] { -1.26f, -0.255f, 0.12f, 1.51f, 2.4f, -1.26f, 2.825f, 0.12f, 1.85f, 2.4f, 1.26f, -3.6f, 0.12f, 0.3f, 2.4f, 1.26f, -1.325f, 0.12f, 1.45f, 2.4f, 1.26f, 0.975f, 0.12f, 0.35f, 2.4f, 1.26f, 3.15f, 0.12f, 1.2f, 2.4f, -2.375f, -1.01f, 3.75f, 0.12f, 2.4f, 1.08f, -1.01f, 0.36f, 0.12f, 2.4f, 2.755f, 0.94f, 2.99f, 0.12f, 2.4f, 2.755f, -1.61f, 2.99f, 0.12f, 2.4f, -1.01f, -0.366f, 0.32f, 0.8f, 1.7f, -3.795f, 0.08f, 0.85f, 2f, 0.8f, -1.575f, -0.27f, 0.45f, 1.3f, 1.1f, -4.045f, 3.12f, 0.35f, 1.2f, 1.75f, -3.329f, 3.295f, 0.85f, 0.85f, 0.8f, -2.18f, -0.695f, 0.45f, 0.45f, 0.9f, -3.995f, 1.855f, 0.45f, 1f, 1.3f, 3.895f, 2.82f, 0.65f, 1.8f, 0.95f, 3.88f, 1.38f, 0.68f, 0.7f, 1.75f, 3.012f, 1.68f, 0.9f, 1.3f, 0.75f, 3.1f, 3.545f, 0.35f, 0.35f, 0.5f, 3.844f, 0.51f, 0.45f, 0.68f, 0.85f, 3.895f, -1.295f, 0.65f, 0.45f, 1.5f, 1.952f, -1.07f, 0.9f, 0.9f, 1.75f, 3.415f, 0.675f, 0.35f, 0.35f, 0.5f, -3.22f, -1.6f, 2f, 1f, 0.9f, -3.92f, -2.905f, 0.6f, 1.3f, 1.75f, -3.223f, -3.52f, 0.45f, 0.4f, 0.75f, 3.42f, -1.925f, 1.6f, 0.45f, 1.75f });
            byModel["House_SingleUpper_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -4.25f, -0.4f, 1.2f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(-2.661f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.32f, 0.35f, 4.25f, 3.75f, 1.26f, 1.35f, 1.4f, 90f, false, new Vector3(3.64f, 270f, 2.128f)),
                    new HousePlan.Room(RoomKind.Bedroom, -4.25f, -3.75f, -0.9f, -0.52f, -2f, -0.46f, 1.4f, 180f, false, new Vector3(-3.64f, 90f, -1.823f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.78f, -3.75f, 1.2f, -0.52f, 0.2f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 1.32f, -3.75f, 4.25f, 0.23f, 3f, 0.29f, 1.4f, 180f, true, new Vector3(1.93f, 90f, -3.07f)),
                },
                new[] { 1.26f, -1.55f, 0.12f, 4.4f, 2.4f, 1.26f, 2.9f, 0.12f, 1.7f, 2.4f, 1.78f, 0.29f, 1.04f, 0.12f, 2.4f, 3.975f, 0.29f, 0.55f, 0.12f, 2.4f, -3.475f, -0.46f, 1.55f, 0.12f, 2.4f, -0.9f, -0.46f, 0.8f, 0.12f, 2.4f, 1.08f, -0.46f, 0.36f, 0.12f, 2.4f, -0.84f, -2.105f, 0.12f, 3.29f, 2.4f, -3.795f, 2.559f, 0.85f, 2f, 0.8f, -3.57f, -0.145f, 1.3f, 0.45f, 1.1f, -4.045f, 0.838f, 0.35f, 1.2f, 1.75f, -1.525f, 3.295f, 0.85f, 0.85f, 0.8f, -1.062f, -0.145f, 0.45f, 0.45f, 0.9f, 2.403f, 3.395f, 1.8f, 0.65f, 0.95f, 3.88f, 3.215f, 0.68f, 0.7f, 1.75f, 4.045f, 0.555f, 0.35f, 0.35f, 0.5f, -1.93f, -3.22f, 2f, 1f, 0.9f, -3.57f, -0.85f, 1.3f, 0.6f, 1.75f, -1.13f, -2.437f, 0.4f, 0.45f, 0.75f, -0.362f, -3.38f, 0.45f, 0.68f, 0.85f, 0.527f, -3.495f, 0.65f, 0.45f, 1.5f, 0.995f, -2.918f, 0.35f, 0.35f, 0.5f, 3.995f, -2.765f, 0.45f, 1.6f, 1.75f, 1.825f, -0.175f, 0.95f, 0.75f, 1f, 1.65f, -1.156f, 0.6f, 0.6f, 0.9f, 3.995f, -0.607f, 0.45f, 1f, 1.75f });
            byModel["House_SingleUpper_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.2f, -0.95f, 1.2f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, 1.32f, -0.95f, 4.25f, 3.75f, 1.26f, 1.2f, 1.4f, 90f, false, new Vector3(2f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Kitchen, -4.25f, 1f, -1.32f, 3.75f, -1.26f, 1.85f, 1.4f, 270f, false, new Vector3(-2f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, -4.25f, -1.55f, -1.32f, 0.88f, -1.26f, 0.1f, 1.4f, 270f),
                    new HousePlan.Room(RoomKind.Bedroom, -1.2f, -3.75f, 4.25f, -1.07f, -0.2f, -1.01f, 1.4f, 180f, false, new Vector3(2.358f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, -4.25f, -3.75f, -1.32f, -1.67f, -1.26f, -2.75f, 1.4f, 270f, true, new Vector3(-3.64f, 90f, -2.35f)),
                },
                new[] { 1.26f, -0.255f, 0.12f, 1.51f, 2.4f, 1.26f, 2.825f, 0.12f, 1.85f, 2.4f, -1.26f, -3.6f, 0.12f, 0.3f, 2.4f, -1.26f, -1.325f, 0.12f, 1.45f, 2.4f, -1.26f, 0.975f, 0.12f, 0.35f, 2.4f, -1.26f, 3.15f, 0.12f, 1.2f, 2.4f, -1.08f, -1.01f, 0.36f, 0.12f, 2.4f, 2.375f, -1.01f, 3.75f, 0.12f, 2.4f, -2.755f, 0.94f, 2.99f, 0.12f, 2.4f, -2.755f, -1.61f, 2.99f, 0.12f, 2.4f, 1.01f, -0.366f, 0.32f, 0.8f, 1.7f, 3.22f, -0.495f, 2f, 0.85f, 0.8f, 3.57f, 3.495f, 1.3f, 0.45f, 1.1f, 1.525f, -0.32f, 0.35f, 1.2f, 1.75f, 3.47f, 2.342f, 1.5f, 1.5f, 0.75f, 3.795f, 0.415f, 0.85f, 0.85f, 0.8f, 3.995f, 1.167f, 0.45f, 0.45f, 0.9f, -3.32f, 1.355f, 1.8f, 0.65f, 0.95f, -3.87f, 3.38f, 0.7f, 0.68f, 1.75f, -3.57f, 2.456f, 1.3f, 0.9f, 0.75f, -3.258f, 3.545f, 0.35f, 0.35f, 0.5f, -1.69f, -1.135f, 0.68f, 0.45f, 0.85f, -3.895f, -1.295f, 0.65f, 0.45f, 1.5f, -3.76f, 0.54f, 0.62f, 0.62f, 0.9f, -2.785f, 0.675f, 0.35f, 0.35f, 0.5f, 3.72f, -2.72f, 1f, 2f, 0.9f, 3.57f, -1.4f, 1.3f, 0.6f, 1.75f, 1.371f, -3.52f, 0.45f, 0.4f, 0.75f, -3.42f, -3.495f, 1.6f, 0.45f, 1.75f });
            byModel["House_SingleUpper_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -1.2f, -0.4f, 4.25f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(2.358f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Kitchen, -4.25f, 0.35f, -1.32f, 3.75f, -1.26f, 1.35f, 1.4f, 270f, false, new Vector3(-2.785f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, 0.9f, -3.75f, 4.25f, -0.52f, 2f, -0.46f, 1.4f, 180f, false, new Vector3(3.64f, 270f, -1.2f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.2f, -3.75f, 0.78f, -0.52f, -0.2f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, -4.25f, -3.75f, -1.32f, 0.23f, -3f, 0.29f, 1.4f, 180f, true, new Vector3(-2f, 0f, -3.14f)),
                },
                new[] { -1.26f, -1.55f, 0.12f, 4.4f, 2.4f, -1.26f, 2.9f, 0.12f, 1.7f, 2.4f, -3.975f, 0.29f, 0.55f, 0.12f, 2.4f, -1.78f, 0.29f, 1.04f, 0.12f, 2.4f, -1.08f, -0.46f, 0.36f, 0.12f, 2.4f, 0.9f, -0.46f, 0.8f, 0.12f, 2.4f, 3.475f, -0.46f, 1.55f, 0.12f, 2.4f, 0.84f, -2.105f, 0.12f, 3.29f, 2.4f, 3.795f, 2.559f, 0.85f, 2f, 0.8f, 3.995f, 0.28f, 0.45f, 1.3f, 1.1f, 3.19f, 0.055f, 0.85f, 0.85f, 0.8f, 3.995f, 1.22f, 0.45f, 0.45f, 0.9f, -3.895f, 2.82f, 0.65f, 1.8f, 0.95f, -1.69f, 3.215f, 0.68f, 0.7f, 1.75f, -4.045f, 0.555f, 0.35f, 0.35f, 0.5f, 1.93f, -3.22f, 2f, 1f, 0.9f, 3.92f, -3.07f, 0.6f, 1.3f, 1.75f, 1.13f, -2.437f, 0.4f, 0.45f, 0.75f, -0.83f, -3.344f, 0.68f, 0.45f, 0.85f, -0.945f, -2.607f, 0.45f, 0.65f, 1.5f, -0.86f, -1.91f, 0.62f, 0.62f, 0.9f, -1.575f, -0.6f, 0.45f, 1.6f, 1.75f, -3.845f, -3.245f, 0.75f, 0.95f, 1f, -3.92f, -2.364f, 0.6f, 0.6f, 0.9f, -3.995f, -0.3f, 0.45f, 1f, 1.75f, -3.92f, -1.307f, 0.6f, 0.9f, 0.55f });
            byModel["House_Double_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.3f, -0.4f, 1.3f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, -6.25f, -0.4f, -1.42f, 3.75f, -1.36f, 1.2f, 1.4f, 270f, false, new Vector3(-2.251f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.42f, -0.4f, 6.25f, 3.75f, 1.36f, 1.2f, 1.4f, 90f, false, new Vector3(2.854f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.25f, -3.75f, -1.42f, -0.52f, -3.6f, -0.46f, 1.4f, 180f, false, new Vector3(-2.1f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.3f, -3.75f, 1.3f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, 1.42f, -3.75f, 4.2f, -0.52f, 2.6f, -0.46f, 1.4f, 180f, false, new Vector3(2.1f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, 4.32f, -3.75f, 6.25f, -0.52f, 5.3f, -0.46f, 1.4f, 180f, true, new Vector3(5.57f, 0f, -3.14f)),
                },
                new[] { -1.36f, -1.625f, 0.12f, 4.25f, 2.4f, -1.36f, 2.825f, 0.12f, 1.85f, 2.4f, 1.36f, -1.625f, 0.12f, 4.25f, 2.4f, 1.36f, 2.825f, 0.12f, 1.85f, 2.4f, -5.275f, -0.46f, 1.95f, 0.12f, 2.4f, -1.8f, -0.46f, 2.2f, 0.12f, 2.4f, 1.3f, -0.46f, 1.2f, 0.12f, 2.4f, 3.95f, -0.46f, 1.3f, 0.12f, 2.4f, 6.125f, -0.46f, 0.25f, 0.12f, 2.4f, 4.26f, -2.105f, 0.12f, 3.29f, 2.4f, -1.11f, 0.03f, 0.32f, 0.8f, 1.7f, 1.095f, 0.03f, 0.35f, 0.8f, 0.45f, -1.045f, 2.13f, 0.45f, 0.45f, 0.9f, -5.795f, 0.63f, 0.85f, 2f, 0.8f, -5.92f, 2.92f, 0.6f, 1.6f, 1.2f, -4.691f, 2.97f, 1.5f, 1.5f, 0.75f, -2.05f, -0.195f, 1.2f, 0.35f, 1.75f, -4.89f, 0.055f, 0.85f, 0.85f, 0.8f, -1.675f, 2.282f, 0.45f, 0.45f, 0.9f, 5.02f, 3.395f, 2.4f, 0.65f, 0.95f, 1.8f, 3.38f, 0.7f, 0.68f, 1.75f, 5.57f, 2.207f, 1.3f, 0.9f, 0.75f, 1.66f, 2.447f, 0.42f, 1f, 1.7f, 1.625f, -0.195f, 0.35f, 0.35f, 0.5f, -5.47f, -2.695f, 1.5f, 2.05f, 0.95f, -5.419f, -0.85f, 1.3f, 0.6f, 1.75f, -3.064f, -3.52f, 0.45f, 0.4f, 0.75f, -1.95f, -0.775f, 1f, 0.45f, 1.3f, -1.675f, -1.379f, 0.45f, 0.45f, 0.9f, 0.93f, -3.344f, 0.68f, 0.45f, 0.85f, -1.045f, -3.395f, 0.45f, 0.65f, 1.5f, 0.82f, -2.513f, 0.9f, 0.9f, 1.75f, -1.095f, -0.725f, 0.35f, 0.35f, 0.5f, 3.62f, -2.968f, 1.1f, 1.2f, 1.1f, 3.945f, -1f, 0.45f, 0.9f, 1.3f, 3.795f, -1.898f, 0.75f, 0.8f, 1f, 1.675f, -0.775f, 0.45f, 0.45f, 0.9f, 4.575f, -2.92f, 0.45f, 1.6f, 1.75f });
            byModel["House_Double_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -6.25f, 0.1f, 1.3f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(-5.64f, 90f, 1.696f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.42f, 0.1f, 6.25f, 3.75f, 1.36f, 1.3f, 1.4f, 90f, false, new Vector3(5.64f, 270f, 2.154f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.25f, -3.75f, -2.7f, -0.02f, -4.2f, 0.04f, 1.4f, 180f, false, new Vector3(-5.64f, 90f, -0.858f)),
                    new HousePlan.Room(RoomKind.Bathroom, -2.58f, -3.75f, -0.4f, -0.02f, -1.5f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -0.28f, -3.75f, 2.9f, -0.02f, 0.5f, 0.04f, 1.4f, 180f, false, new Vector3(0.4f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, 3.02f, -3.75f, 6.25f, -0.02f, 4.7f, 0.04f, 1.4f, 180f, true, new Vector3(5.57f, 0f, -3.14f)),
                },
                new[] { 1.36f, 0.32f, 0.12f, 0.56f, 2.4f, 1.36f, 2.875f, 0.12f, 1.75f, 2.4f, -5.575f, 0.04f, 1.35f, 0.12f, 2.4f, -2.85f, 0.04f, 1.3f, 0.12f, 2.4f, -0.5f, 0.04f, 0.6f, 0.12f, 2.4f, 2.6f, 0.04f, 2.8f, 0.12f, 2.4f, 5.825f, 0.04f, 0.85f, 0.12f, 2.4f, -2.64f, -1.855f, 0.12f, 3.79f, 2.4f, -0.34f, -1.855f, 0.12f, 3.79f, 2.4f, 2.96f, -1.855f, 0.12f, 3.79f, 2.4f, -5.067f, 3.295f, 2f, 0.85f, 0.8f, -5.57f, 0.355f, 1.3f, 0.45f, 1.1f, -3.319f, 3.545f, 1.2f, 0.35f, 1.75f, -1.784f, 2.97f, 1.5f, 1.5f, 0.75f, -2.928f, 0.555f, 0.85f, 0.85f, 0.8f, -0.485f, 0.355f, 0.45f, 0.45f, 0.9f, 5.02f, 3.395f, 2.4f, 0.65f, 0.95f, 1.79f, 3.37f, 0.68f, 0.7f, 1.75f, 2.674f, 3.07f, 0.9f, 1.3f, 0.75f, 1.95f, 0.34f, 1f, 0.42f, 1.7f, 6.045f, 0.305f, 0.35f, 0.35f, 0.5f, -5.47f, -2.695f, 1.5f, 2.05f, 0.95f, -3.38f, -3.42f, 1.3f, 0.6f, 1.75f, -4.323f, -3.52f, 0.45f, 0.4f, 0.75f, -2.955f, -0.55f, 0.45f, 1f, 1.3f, -2.955f, -2.422f, 0.45f, 0.45f, 0.9f, -0.807f, -3.38f, 0.45f, 0.68f, 0.85f, -2.225f, -3.495f, 0.65f, 0.45f, 1.5f, -1.49f, -3.41f, 0.62f, 0.62f, 0.9f, -0.605f, -0.225f, 0.35f, 0.35f, 0.5f, 2.37f, -2.72f, 1f, 2f, 0.9f, 2.22f, -0.35f, 1.3f, 0.6f, 1.75f, 1.389f, -3.52f, 0.45f, 0.4f, 0.75f, 3.275f, -0.85f, 0.45f, 1.6f, 1.75f, 3.525f, -3.345f, 0.95f, 0.75f, 1f, 5.92f, -0.504f, 0.6f, 0.6f, 0.9f, 3.275f, -2.435f, 0.45f, 1f, 1.75f });
            byModel["House_Double_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.3f, -0.4f, 1.3f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, 1.42f, -0.4f, 6.25f, 3.75f, 1.36f, 1.2f, 1.4f, 90f, false, new Vector3(5.64f, 270f, 0.28f)),
                    new HousePlan.Room(RoomKind.Kitchen, -6.25f, -0.4f, -1.42f, 3.75f, -1.36f, 1.2f, 1.4f, 270f, false, new Vector3(-5.64f, 90f, 2.295f)),
                    new HousePlan.Room(RoomKind.Bedroom, 1.42f, -3.75f, 6.25f, -0.52f, 3.6f, -0.46f, 1.4f, 180f, false, new Vector3(2.03f, 90f, -1.2f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.3f, -3.75f, 1.3f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, -4.2f, -3.75f, -1.42f, -0.52f, -2.6f, -0.46f, 1.4f, 180f, false, new Vector3(-3.59f, 90f, -2.291f)),
                    new HousePlan.Room(RoomKind.Storeroom, -6.25f, -3.75f, -4.32f, -0.52f, -5.3f, -0.46f, 1.4f, 180f, true, new Vector3(-5f, 0f, -3.14f)),
                },
                new[] { 1.36f, -1.625f, 0.12f, 4.25f, 2.4f, 1.36f, 2.825f, 0.12f, 1.85f, 2.4f, -1.36f, -1.625f, 0.12f, 4.25f, 2.4f, -1.36f, 2.825f, 0.12f, 1.85f, 2.4f, -6.125f, -0.46f, 0.25f, 0.12f, 2.4f, -3.95f, -0.46f, 1.3f, 0.12f, 2.4f, -1.3f, -0.46f, 1.2f, 0.12f, 2.4f, 1.8f, -0.46f, 2.2f, 0.12f, 2.4f, 5.275f, -0.46f, 1.95f, 0.12f, 2.4f, -4.26f, -2.105f, 0.12f, 3.29f, 2.4f, -1.11f, 0.03f, 0.32f, 0.8f, 1.7f, 1.095f, 0.03f, 0.35f, 0.8f, 0.45f, 1.045f, 2.13f, 0.45f, 0.45f, 0.9f, 5.795f, 2.559f, 0.85f, 2f, 0.8f, 1.75f, 2.92f, 0.6f, 1.6f, 1.2f, 2.979f, 2.97f, 1.5f, 1.5f, 0.75f, 2.205f, -0.195f, 1.2f, 0.35f, 1.75f, 4.89f, 3.295f, 0.85f, 0.85f, 0.8f, 4.144f, 3.495f, 0.45f, 0.45f, 0.9f, -2.65f, 3.395f, 2.4f, 0.65f, 0.95f, -5.88f, 3.37f, 0.68f, 0.7f, 1.75f, -2.1f, 2.51f, 1.3f, 0.9f, 0.75f, -4.966f, 3.51f, 1f, 0.42f, 1.7f, -1.625f, -0.195f, 0.35f, 0.35f, 0.5f, 5.195f, -2.97f, 2.05f, 1.5f, 0.95f, 5.92f, -1.2f, 0.6f, 1.3f, 1.75f, 5.224f, -0.75f, 0.45f, 0.4f, 0.75f, 1.675f, -3.22f, 0.45f, 1f, 1.3f, 1.675f, -2.437f, 0.45f, 0.45f, 0.9f, 0.93f, -3.344f, 0.68f, 0.45f, 0.85f, -0.945f, -3.495f, 0.65f, 0.45f, 1.5f, 0.82f, -2.059f, 0.9f, 0.9f, 1.75f, 1.095f, -0.725f, 0.35f, 0.35f, 0.5f, -2.202f, -3.17f, 1.2f, 1.1f, 1.1f, -3.72f, -3.495f, 0.9f, 0.45f, 1.3f, -1.625f, -1.15f, 0.35f, 1.2f, 1.75f, -3.795f, -1.108f, 0.75f, 0.8f, 1f, -5.995f, -2.92f, 0.45f, 1.6f, 1.75f });
            byModel["House_Double_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -1.3f, 0.1f, 6.25f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(5.64f, 270f, 1.696f)),
                    new HousePlan.Room(RoomKind.Kitchen, -6.25f, 0.1f, -1.42f, 3.75f, -1.36f, 1.3f, 1.4f, 270f, false, new Vector3(-2.03f, 270f, 3.07f)),
                    new HousePlan.Room(RoomKind.Bedroom, 2.7f, -3.75f, 6.25f, -0.02f, 4.2f, 0.04f, 1.4f, 180f, false, new Vector3(3.38f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, 0.4f, -3.75f, 2.58f, -0.02f, 1.5f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -2.9f, -3.75f, 0.28f, -0.02f, -0.5f, 0.04f, 1.4f, 180f, false, new Vector3(-2.29f, 90f, -0.7f)),
                    new HousePlan.Room(RoomKind.Storeroom, -6.25f, -3.75f, -3.02f, -0.02f, -4.7f, 0.04f, 1.4f, 180f, true, new Vector3(-5.57f, 0f, -3.14f)),
                },
                new[] { -1.36f, 0.32f, 0.12f, 0.56f, 2.4f, -1.36f, 2.875f, 0.12f, 1.75f, 2.4f, -5.825f, 0.04f, 0.85f, 0.12f, 2.4f, -2.6f, 0.04f, 2.8f, 0.12f, 2.4f, 0.5f, 0.04f, 0.6f, 0.12f, 2.4f, 2.85f, 0.04f, 1.3f, 0.12f, 2.4f, 5.575f, 0.04f, 1.35f, 0.12f, 2.4f, 2.64f, -1.855f, 0.12f, 3.79f, 2.4f, 0.34f, -1.855f, 0.12f, 3.79f, 2.4f, -2.96f, -1.855f, 0.12f, 3.79f, 2.4f, 5.22f, 3.295f, 2f, 0.85f, 0.8f, 5.57f, 0.355f, 1.3f, 0.45f, 1.1f, 3.472f, 3.545f, 1.2f, 0.35f, 1.75f, 1.937f, 2.97f, 1.5f, 1.5f, 0.75f, 2.928f, 0.555f, 0.85f, 0.85f, 0.8f, 0.485f, 0.355f, 0.45f, 0.45f, 0.9f, -5.02f, 3.395f, 2.4f, 0.65f, 0.95f, -5.88f, 0.632f, 0.68f, 0.7f, 1.75f, -5.57f, 1.688f, 1.3f, 0.9f, 0.75f, -1.95f, 0.34f, 1f, 0.42f, 1.7f, -2.692f, 0.305f, 0.35f, 0.35f, 0.5f, 5.317f, -2.695f, 1.5f, 2.05f, 0.95f, 5.92f, -0.7f, 0.6f, 1.3f, 1.75f, 5.235f, -0.25f, 0.45f, 0.4f, 0.75f, 2.955f, -0.864f, 0.45f, 1f, 1.3f, 0.807f, -3.38f, 0.45f, 0.68f, 0.85f, 2.225f, -3.495f, 0.65f, 0.45f, 1.5f, 1.49f, -3.41f, 0.62f, 0.62f, 0.9f, 0.605f, -0.225f, 0.35f, 0.35f, 0.5f, -2.37f, -2.72f, 1f, 2f, 0.9f, -0.05f, -3.07f, 0.6f, 1.3f, 1.75f, -0.603f, -3.52f, 0.45f, 0.4f, 0.75f, -4.007f, -3.495f, 1.6f, 0.45f, 1.75f, -3.525f, -0.425f, 0.95f, 0.75f, 1f, -5.92f, -0.35f, 0.6f, 0.6f, 0.9f, -3.275f, -1.335f, 0.45f, 1f, 1.75f, -3.35f, -2.654f, 0.6f, 0.9f, 0.55f });
            byModel["House_DoubleUpper_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -6.25f, 0.1f, 1.3f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(-5.64f, 90f, 1.696f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.42f, 0.1f, 6.25f, 3.75f, 1.36f, 1.3f, 1.4f, 90f, false, new Vector3(2.1f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.25f, -3.75f, -2.7f, -0.02f, -4.2f, 0.04f, 1.4f, 180f, false, new Vector3(-5.64f, 90f, -1.016f)),
                    new HousePlan.Room(RoomKind.Bathroom, -2.58f, -3.75f, -0.4f, -0.02f, -1.5f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -0.28f, -3.75f, 2.9f, -0.02f, 0.5f, 0.04f, 1.4f, 180f, false, new Vector3(0.4f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, 3.02f, -3.75f, 6.25f, -0.02f, 4.7f, 0.04f, 1.4f, 180f, true, new Vector3(3.63f, 90f, -3.07f)),
                },
                new[] { 1.36f, 0.32f, 0.12f, 0.56f, 2.4f, 1.36f, 2.875f, 0.12f, 1.75f, 2.4f, -5.575f, 0.04f, 1.35f, 0.12f, 2.4f, -2.85f, 0.04f, 1.3f, 0.12f, 2.4f, -0.5f, 0.04f, 0.6f, 0.12f, 2.4f, 2.6f, 0.04f, 2.8f, 0.12f, 2.4f, 5.825f, 0.04f, 0.85f, 0.12f, 2.4f, -2.64f, -1.855f, 0.12f, 3.79f, 2.4f, -0.34f, -1.855f, 0.12f, 3.79f, 2.4f, 2.96f, -1.855f, 0.12f, 3.79f, 2.4f, -5.067f, 3.295f, 2f, 0.85f, 0.8f, -5.57f, 0.355f, 1.3f, 0.45f, 1.1f, -2.705f, 3.545f, 1.2f, 0.35f, 1.75f, -1.57f, 3.295f, 0.85f, 0.85f, 0.8f, -3.24f, 0.355f, 0.45f, 0.45f, 0.9f, 4.862f, 3.395f, 2.4f, 0.65f, 0.95f, 5.88f, 0.48f, 0.68f, 0.7f, 1.75f, 5.57f, 2.479f, 1.3f, 0.9f, 0.75f, 6.01f, 1.392f, 0.42f, 1f, 1.7f, 1.625f, 0.305f, 0.35f, 0.35f, 0.5f, -5.195f, -2.97f, 2.05f, 1.5f, 0.95f, -3.38f, -3.42f, 1.3f, 0.6f, 1.75f, -6.02f, -1.962f, 0.4f, 0.45f, 0.75f, -2.955f, -0.707f, 0.45f, 1f, 1.3f, -2.955f, -2.728f, 0.45f, 0.45f, 0.9f, -0.77f, -3.342f, 0.68f, 0.45f, 0.85f, -0.655f, -2.64f, 0.45f, 0.65f, 1.5f, -0.88f, -1.731f, 0.9f, 0.9f, 1.75f, -0.605f, -0.225f, 0.35f, 0.35f, 0.5f, 2.37f, -1.05f, 1f, 2f, 0.9f, 2.22f, -3.42f, 1.3f, 0.6f, 1.75f, 1.546f, -0.25f, 0.45f, 0.4f, 0.75f, 5.995f, -2.92f, 0.45f, 1.6f, 1.75f, 5.845f, -0.525f, 0.75f, 0.95f, 1f, 3.35f, -0.35f, 0.6f, 0.6f, 0.9f, 3.275f, -1.178f, 0.45f, 1f, 1.75f, 5.92f, -1.577f, 0.6f, 0.9f, 0.55f });
            byModel["House_DoubleUpper_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.3f, -0.4f, 1.3f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, -6.25f, -0.4f, -1.42f, 3.75f, -1.36f, 1.2f, 1.4f, 270f, false, new Vector3(-5.64f, 90f, 3.07f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.42f, -0.4f, 6.25f, 3.75f, 1.36f, 1.2f, 1.4f, 90f, false, new Vector3(5.64f, 270f, 2.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.25f, -3.75f, -1.42f, -0.52f, -3.6f, -0.46f, 1.4f, 180f, false, new Vector3(-5.64f, 90f, -1.356f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.3f, -3.75f, 1.3f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, 1.42f, -3.75f, 4.2f, -0.52f, 2.6f, -0.46f, 1.4f, 180f, false, new Vector3(3.52f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Storeroom, 4.32f, -3.75f, 6.25f, -0.52f, 5.3f, -0.46f, 1.4f, 180f, true, new Vector3(5f, 0f, -3.14f)),
                },
                new[] { -1.36f, -1.625f, 0.12f, 4.25f, 2.4f, -1.36f, 2.825f, 0.12f, 1.85f, 2.4f, 1.36f, -1.625f, 0.12f, 4.25f, 2.4f, 1.36f, 2.825f, 0.12f, 1.85f, 2.4f, -5.275f, -0.46f, 1.95f, 0.12f, 2.4f, -1.8f, -0.46f, 2.2f, 0.12f, 2.4f, 1.3f, -0.46f, 1.2f, 0.12f, 2.4f, 3.95f, -0.46f, 1.3f, 0.12f, 2.4f, 6.125f, -0.46f, 0.25f, 0.12f, 2.4f, 4.26f, -2.105f, 0.12f, 3.29f, 2.4f, -1.11f, 0.03f, 0.32f, 0.8f, 1.7f, 1.095f, 0.03f, 0.35f, 0.8f, 0.45f, 1.045f, 2.13f, 0.45f, 0.45f, 0.9f, -5.795f, 0.63f, 0.85f, 2f, 0.8f, -1.75f, 2.92f, 0.6f, 1.6f, 1.2f, -2.823f, 2.97f, 1.5f, 1.5f, 0.75f, -2.205f, -0.195f, 1.2f, 0.35f, 1.75f, -4.89f, 0.055f, 0.85f, 0.85f, 0.8f, -3.835f, 3.495f, 0.45f, 0.45f, 0.9f, 4.862f, 3.395f, 2.4f, 0.65f, 0.95f, 1.8f, 3.38f, 0.7f, 0.68f, 1.75f, 2.829f, 3.07f, 0.9f, 1.3f, 0.75f, 1.66f, 2.447f, 0.42f, 1f, 1.7f, 1.625f, -0.039f, 0.35f, 0.35f, 0.5f, -2.475f, -2.97f, 2.05f, 1.5f, 0.95f, -2.1f, -0.85f, 1.3f, 0.6f, 1.75f, -1.65f, -1.531f, 0.4f, 0.45f, 0.75f, -5.72f, -3.495f, 1f, 0.45f, 1.3f, -5.995f, -2.891f, 0.45f, 0.45f, 0.9f, 0.93f, -3.193f, 0.68f, 0.45f, 0.85f, -1.045f, -3.395f, 0.45f, 0.65f, 1.5f, 0.82f, -2.362f, 0.9f, 0.9f, 1.75f, 1.095f, -1.038f, 0.35f, 0.35f, 0.5f, 2f, -3.12f, 1.1f, 1.2f, 1.1f, 1.675f, -1f, 0.45f, 0.9f, 1.3f, 3.795f, -0.95f, 0.75f, 0.8f, 1f, 1.675f, -1.833f, 0.45f, 0.45f, 0.9f, 5.995f, -2.606f, 0.45f, 1.6f, 1.75f });
            byModel["House_DoubleUpper_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -1.3f, 0.1f, 6.25f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(5.64f, 270f, 1.391f)),
                    new HousePlan.Room(RoomKind.Kitchen, -6.25f, 0.1f, -1.42f, 3.75f, -1.36f, 1.3f, 1.4f, 270f, false, new Vector3(-2.03f, 270f, 2.917f)),
                    new HousePlan.Room(RoomKind.Bedroom, 2.7f, -3.75f, 6.25f, -0.02f, 4.2f, 0.04f, 1.4f, 180f, false, new Vector3(5.64f, 270f, -0.7f)),
                    new HousePlan.Room(RoomKind.Bathroom, 0.4f, -3.75f, 2.58f, -0.02f, 1.5f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -2.9f, -3.75f, 0.28f, -0.02f, -0.5f, 0.04f, 1.4f, 180f, false, new Vector3(-2.29f, 90f, -0.858f)),
                    new HousePlan.Room(RoomKind.Storeroom, -6.25f, -3.75f, -3.02f, -0.02f, -4.7f, 0.04f, 1.4f, 180f, true, new Vector3(-3.7f, 0f, -3.14f)),
                },
                new[] { -1.36f, 0.32f, 0.12f, 0.56f, 2.4f, -1.36f, 2.875f, 0.12f, 1.75f, 2.4f, -5.825f, 0.04f, 0.85f, 0.12f, 2.4f, -2.6f, 0.04f, 2.8f, 0.12f, 2.4f, 0.5f, 0.04f, 0.6f, 0.12f, 2.4f, 2.85f, 0.04f, 1.3f, 0.12f, 2.4f, 5.575f, 0.04f, 1.35f, 0.12f, 2.4f, 2.64f, -1.855f, 0.12f, 3.79f, 2.4f, 0.34f, -1.855f, 0.12f, 3.79f, 2.4f, -2.96f, -1.855f, 0.12f, 3.79f, 2.4f, 5.22f, 3.295f, 2f, 0.85f, 0.8f, 5.57f, 0.355f, 1.3f, 0.45f, 1.1f, 3.319f, 3.545f, 1.2f, 0.35f, 1.75f, 1.784f, 2.97f, 1.5f, 1.5f, 0.75f, 2.928f, 0.555f, 0.85f, 0.85f, 0.8f, 5.995f, 2.553f, 0.45f, 0.45f, 0.9f, -5.02f, 3.395f, 2.4f, 0.65f, 0.95f, -5.88f, 0.48f, 0.68f, 0.7f, 1.75f, -5.57f, 2.479f, 1.3f, 0.9f, 0.75f, -1.95f, 0.34f, 1f, 0.42f, 1.7f, -2.692f, 0.305f, 0.35f, 0.35f, 0.5f, 3.755f, -2.97f, 2.05f, 1.5f, 0.95f, 3.03f, -0.7f, 0.6f, 1.3f, 1.75f, 2.93f, -1.655f, 0.4f, 0.45f, 0.75f, 5.72f, -3.495f, 1f, 0.45f, 1.3f, 5.995f, -2.882f, 0.45f, 0.45f, 0.9f, 2.173f, -3.38f, 0.45f, 0.68f, 0.85f, 0.755f, -3.495f, 0.65f, 0.45f, 1.5f, 1.49f, -3.41f, 0.62f, 0.62f, 0.9f, 0.605f, -0.225f, 0.35f, 0.35f, 0.5f, -0.75f, -3.063f, 2f, 1f, 0.9f, -2.57f, -3.07f, 0.6f, 1.3f, 1.75f, 0.05f, -2.268f, 0.4f, 0.45f, 0.75f, -5.42f, -3.495f, 1.6f, 0.45f, 1.75f, -3.525f, -0.425f, 0.95f, 0.75f, 1f, -5.92f, -0.35f, 0.6f, 0.6f, 0.9f, -5.995f, -1.178f, 0.45f, 1f, 1.75f, -5.92f, -2.501f, 0.6f, 0.9f, 0.55f });
            byModel["House_DoubleUpper_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.3f, -0.4f, 1.3f, 3.75f, 0f, 4f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, 1.42f, -0.4f, 6.25f, 3.75f, 1.36f, 1.2f, 1.4f, 90f, false, new Vector3(2.251f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Kitchen, -6.25f, -0.4f, -1.42f, 3.75f, -1.36f, 1.2f, 1.4f, 270f, false, new Vector3(-3.005f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, 1.42f, -3.75f, 6.25f, -0.52f, 3.6f, -0.46f, 1.4f, 180f, false, new Vector3(2.03f, 90f, -1.356f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.3f, -3.75f, 1.3f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, -4.2f, -3.75f, -1.42f, -0.52f, -2.6f, -0.46f, 1.4f, 180f, false, new Vector3(-3.59f, 90f, -2.291f)),
                    new HousePlan.Room(RoomKind.Storeroom, -6.25f, -3.75f, -4.32f, -0.52f, -5.3f, -0.46f, 1.4f, 180f, true, new Vector3(-5f, 0f, -3.14f)),
                },
                new[] { 1.36f, -1.625f, 0.12f, 4.25f, 2.4f, 1.36f, 2.825f, 0.12f, 1.85f, 2.4f, -1.36f, -1.625f, 0.12f, 4.25f, 2.4f, -1.36f, 2.825f, 0.12f, 1.85f, 2.4f, -6.125f, -0.46f, 0.25f, 0.12f, 2.4f, -3.95f, -0.46f, 1.3f, 0.12f, 2.4f, -1.3f, -0.46f, 1.2f, 0.12f, 2.4f, 1.8f, -0.46f, 2.2f, 0.12f, 2.4f, 5.275f, -0.46f, 1.95f, 0.12f, 2.4f, -4.26f, -2.105f, 0.12f, 3.29f, 2.4f, 1.11f, 0.03f, 0.32f, 0.8f, 1.7f, -1.095f, 0.03f, 0.35f, 0.8f, 0.45f, -1.045f, 2.13f, 0.45f, 0.45f, 0.9f, 5.22f, 3.295f, 2f, 0.85f, 0.8f, 5.42f, -0.07f, 1.6f, 0.6f, 1.2f, 5.47f, 2.056f, 1.5f, 1.5f, 0.75f, 2.05f, -0.195f, 1.2f, 0.35f, 1.75f, 5.795f, 0.826f, 0.85f, 0.85f, 0.8f, 3.835f, 3.495f, 0.45f, 0.45f, 0.9f, -5.895f, 2.52f, 0.65f, 2.4f, 0.95f, -1.951f, 3.38f, 0.7f, 0.68f, 1.75f, -4.841f, 3.07f, 0.9f, 1.3f, 0.75f, -1.66f, 2.447f, 0.42f, 1f, 1.7f, -1.625f, -0.195f, 0.35f, 0.35f, 0.5f, 5.47f, -2.695f, 1.5f, 2.05f, 0.95f, 2.1f, -3.42f, 1.3f, 0.6f, 1.75f, 3.064f, -3.52f, 0.45f, 0.4f, 0.75f, 5.72f, -0.775f, 1f, 0.45f, 1.3f, 1.675f, -2.437f, 0.45f, 0.45f, 0.9f, 0.93f, -3.193f, 0.68f, 0.45f, 0.85f, 1.045f, -0.875f, 0.45f, 0.65f, 1.5f, 0.82f, -2.362f, 0.9f, 0.9f, 1.75f, -0.939f, -0.725f, 0.35f, 0.35f, 0.5f, -2.05f, -3.17f, 1.2f, 1.1f, 1.1f, -3.72f, -3.495f, 0.9f, 0.45f, 1.3f, -1.625f, -1.15f, 0.35f, 1.2f, 1.75f, -3.77f, -0.925f, 0.8f, 0.75f, 1f, -5.995f, -2.92f, 0.45f, 1.6f, 1.75f });
            byModel["House_Bungalow_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -5.25f, -0.35f, 1.3f, 3.25f, 0f, 3.5f, 2f, 180f, false, new Vector3(-3.501f, 180f, 2.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.42f, -0.35f, 5.25f, 3.25f, 1.36f, 1f, 1.4f, 90f, false, new Vector3(4.64f, 270f, 1.77f)),
                    new HousePlan.Room(RoomKind.Bedroom, -5.25f, -3.25f, -1.5f, -0.47f, -2.7f, -0.41f, 1.4f, 180f, false, new Vector3(-2.18f, 0f, -2.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.38f, -3.25f, 1.3f, -0.47f, 0f, -0.41f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 1.42f, -3.25f, 5.25f, -0.47f, 4f, -0.41f, 1.4f, 180f, true, new Vector3(3.952f, 0f, -2.64f)),
                },
                new[] { 1.36f, -1.475f, 0.12f, 3.55f, 2.4f, 1.36f, 2.475f, 0.12f, 1.55f, 2.4f, -4.325f, -0.41f, 1.85f, 0.12f, 2.4f, -1.35f, -0.41f, 1.3f, 0.12f, 2.4f, 2f, -0.41f, 2.6f, 0.12f, 2.4f, 4.975f, -0.41f, 0.55f, 0.12f, 2.4f, -1.44f, -1.83f, 0.12f, 2.84f, 2.4f, -4.795f, 2.22f, 0.85f, 2f, 0.8f, -4.995f, 0.49f, 0.45f, 1.3f, 1.1f, -4.015f, -0.145f, 1.2f, 0.35f, 1.75f, -1.899f, 2.47f, 1.5f, 1.5f, 0.75f, -1.137f, 0.105f, 0.85f, 0.85f, 0.8f, 1.045f, -0.095f, 0.45f, 0.45f, 0.9f, 3.868f, 2.895f, 2.4f, 0.65f, 0.95f, 2.107f, 2.88f, 0.7f, 0.68f, 1.75f, 1.95f, -0.11f, 1f, 0.42f, 1.7f, 5.045f, -0.145f, 0.35f, 0.35f, 0.5f, -4.47f, -2.195f, 1.5f, 2.05f, 0.95f, -4.411f, -0.8f, 1.3f, 0.6f, 1.75f, -3.144f, -3.02f, 0.45f, 0.4f, 0.75f, -1.755f, -0.725f, 0.45f, 0.45f, 0.9f, -1.01f, -2.844f, 0.68f, 0.45f, 0.85f, 0.945f, -2.995f, 0.65f, 0.45f, 1.5f, -1.04f, -0.81f, 0.62f, 0.62f, 0.9f, 1.095f, -0.675f, 0.35f, 0.35f, 0.5f, 4.995f, -2.26f, 0.45f, 1.6f, 1.75f, 2.082f, -2.845f, 0.95f, 0.75f, 1f, 1.901f, -0.8f, 0.6f, 0.6f, 0.9f, 1.675f, -1.938f, 0.45f, 1f, 1.75f, 2.806f, -0.8f, 0.9f, 0.6f, 0.55f });
            byModel["House_Bungalow_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.3f, -0.3f, 1.3f, 3.25f, 0f, 3.5f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, -5.25f, -0.3f, -1.42f, 3.25f, -1.36f, 1f, 1.4f, 270f, false, new Vector3(-2.1f, 180f, 2.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.42f, -0.3f, 5.25f, 3.25f, 1.36f, 1f, 1.4f, 90f, false, new Vector3(2.1f, 180f, 2.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, -5.25f, -3.25f, -1.42f, -0.42f, -3.4f, -0.36f, 1.4f, 180f, false, new Vector3(-4.57f, 0f, -2.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.3f, -3.25f, 1.3f, -0.42f, 0f, -0.36f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, 1.42f, -3.25f, 5.25f, -0.42f, 3.4f, -0.36f, 1.4f, 180f, true, new Vector3(4.57f, 0f, -2.64f)),
                },
                new[] { -1.36f, -1.475f, 0.12f, 3.55f, 2.4f, -1.36f, 2.475f, 0.12f, 1.55f, 2.4f, 1.36f, -1.475f, 0.12f, 3.55f, 2.4f, 1.36f, 2.475f, 0.12f, 1.55f, 2.4f, -4.675f, -0.36f, 1.15f, 0.12f, 2.4f, -1.7f, -0.36f, 2f, 0.12f, 2.4f, 1.7f, -0.36f, 2f, 0.12f, 2.4f, 4.675f, -0.36f, 1.15f, 0.12f, 2.4f, -1.045f, -0.045f, 0.45f, 0.45f, 0.9f, -4.795f, 0.73f, 0.85f, 2f, 0.8f, -4.42f, 2.92f, 1.6f, 0.6f, 1.2f, -2.05f, -0.095f, 1.2f, 0.35f, 1.75f, -4.995f, 2.235f, 0.45f, 0.45f, 0.9f, 4.895f, 0.93f, 0.65f, 2.4f, 0.95f, 4.88f, 2.87f, 0.68f, 0.7f, 1.75f, 4.015f, 2.57f, 0.9f, 1.3f, 0.75f, 1.95f, -0.06f, 1f, 0.42f, 1.7f, 3.335f, 3.045f, 0.35f, 0.35f, 0.5f, -2.45f, -2.559f, 2f, 1f, 0.9f, -1.75f, -1.1f, 0.6f, 1.3f, 1.75f, -2.43f, -0.65f, 0.45f, 0.4f, 0.75f, 0.884f, -2.88f, 0.45f, 0.68f, 0.85f, -0.945f, -2.995f, 0.65f, 0.45f, 1.5f, 0.32f, -2.91f, 0.62f, 0.62f, 0.9f, -1.095f, -0.625f, 0.35f, 0.35f, 0.5f, 2f, -2.463f, 1.1f, 1.2f, 1.1f, 1.9f, -0.675f, 0.9f, 0.45f, 1.3f, 3.259f, -3.045f, 1.2f, 0.35f, 1.75f, 4.995f, -0.675f, 0.45f, 0.45f, 0.9f });
            byModel["House_Bungalow_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -1.3f, -0.35f, 5.25f, 3.25f, 0f, 3.5f, 2f, 180f, false, new Vector3(3.959f, 180f, 2.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, -5.25f, -0.35f, -1.42f, 3.25f, -1.36f, 1f, 1.4f, 270f, false, new Vector3(-4.64f, 90f, 1.77f)),
                    new HousePlan.Room(RoomKind.Bedroom, 1.5f, -3.25f, 5.25f, -0.47f, 2.7f, -0.41f, 1.4f, 180f, false, new Vector3(2.339f, 0f, -2.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.3f, -3.25f, 1.38f, -0.47f, 0f, -0.41f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, -5.25f, -3.25f, -1.42f, -0.47f, -4f, -0.41f, 1.4f, 180f, true, new Vector3(-2.254f, 180f, -1.08f)),
                },
                new[] { -1.36f, -1.475f, 0.12f, 3.55f, 2.4f, -1.36f, 2.475f, 0.12f, 1.55f, 2.4f, -4.975f, -0.41f, 0.55f, 0.12f, 2.4f, -2f, -0.41f, 2.6f, 0.12f, 2.4f, 1.35f, -0.41f, 1.3f, 0.12f, 2.4f, 4.325f, -0.41f, 1.85f, 0.12f, 2.4f, 1.44f, -1.83f, 0.12f, 2.84f, 2.4f, 4.795f, 0.68f, 0.85f, 2f, 0.8f, 4.995f, 2.57f, 0.45f, 1.3f, 1.1f, 2.655f, 3.045f, 1.2f, 0.35f, 1.75f, 3.88f, 0.105f, 0.85f, 0.85f, 0.8f, -1.045f, -0.095f, 0.45f, 0.45f, 0.9f, 1.518f, 2.995f, 1f, 0.45f, 1.3f, -4.02f, 2.895f, 2.4f, 0.65f, 0.95f, -1.79f, 2.554f, 0.68f, 0.7f, 1.75f, -5.01f, 0.339f, 0.42f, 1f, 1.7f, -1.625f, -0.145f, 0.35f, 0.35f, 0.5f, 4.47f, -1.525f, 1.5f, 2.05f, 0.95f, 4.57f, -2.92f, 1.3f, 0.6f, 1.75f, 1.755f, -0.7f, 0.45f, 0.4f, 0.75f, 1.755f, -1.469f, 0.45f, 1f, 1.3f, 3.606f, -2.995f, 0.45f, 0.45f, 0.9f, -0.735f, -2.88f, 0.45f, 0.68f, 0.85f, 1.125f, -2.895f, 0.45f, 0.65f, 1.5f, 1.04f, -0.81f, 0.62f, 0.62f, 0.9f, -1.095f, -0.675f, 0.35f, 0.35f, 0.5f, -4.995f, -1.3f, 0.45f, 1.6f, 1.75f, -4.745f, -2.845f, 0.95f, 0.75f, 1f, -1.75f, -2.92f, 0.6f, 0.6f, 0.9f });
            byModel["House_Bungalow_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.3f, -0.3f, 1.3f, 3.25f, 0f, 3.5f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, 1.42f, -0.3f, 5.25f, 3.25f, 1.36f, 1f, 1.4f, 90f, false, new Vector3(4.64f, 270f, 1.631f)),
                    new HousePlan.Room(RoomKind.Kitchen, -5.25f, -0.3f, -1.42f, 3.25f, -1.36f, 1f, 1.4f, 270f, false, new Vector3(-2.254f, 180f, 2.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, 1.42f, -3.25f, 5.25f, -0.42f, 3.4f, -0.36f, 1.4f, 180f, false, new Vector3(2.03f, 90f, -1.263f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.3f, -3.25f, 1.3f, -0.42f, 0f, -0.36f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, -5.25f, -3.25f, -1.42f, -0.42f, -3.4f, -0.36f, 1.4f, 180f, true, new Vector3(-4.57f, 0f, -2.64f)),
                },
                new[] { 1.36f, -1.475f, 0.12f, 3.55f, 2.4f, 1.36f, 2.475f, 0.12f, 1.55f, 2.4f, -1.36f, -1.475f, 0.12f, 3.55f, 2.4f, -1.36f, 2.475f, 0.12f, 1.55f, 2.4f, -4.675f, -0.36f, 1.15f, 0.12f, 2.4f, -1.7f, -0.36f, 2f, 0.12f, 2.4f, 1.7f, -0.36f, 2f, 0.12f, 2.4f, 4.675f, -0.36f, 1.15f, 0.12f, 2.4f, -1.045f, -0.045f, 0.45f, 0.45f, 0.9f, 4.22f, 2.795f, 2f, 0.85f, 0.8f, 2.25f, 2.92f, 1.6f, 0.6f, 1.2f, 5.045f, 0.33f, 0.35f, 1.2f, 1.75f, 1.875f, 2.174f, 0.85f, 0.85f, 0.8f, 1.675f, -0.045f, 0.45f, 0.45f, 0.9f, -4.895f, 2.02f, 0.65f, 2.4f, 0.95f, -4.87f, 0.07f, 0.7f, 0.68f, 1.75f, -4.015f, 2.57f, 0.9f, 1.3f, 0.75f, -2.104f, -0.06f, 1f, 0.42f, 1.7f, -3.335f, 3.045f, 0.35f, 0.35f, 0.5f, 4.22f, -2.72f, 2f, 1f, 0.9f, 2.1f, -2.92f, 1.3f, 0.6f, 1.75f, 5.02f, -1.912f, 0.4f, 0.45f, 0.75f, 0.93f, -2.84f, 0.68f, 0.45f, 0.85f, -0.945f, -2.995f, 0.65f, 0.45f, 1.5f, 0.96f, -2.142f, 0.62f, 0.62f, 0.9f, 1.095f, -0.625f, 0.35f, 0.35f, 0.5f, -2f, -1.05f, 1.1f, 1.2f, 1.1f, -1.675f, -2.614f, 0.45f, 0.9f, 1.3f, -2.655f, -3.045f, 1.2f, 0.35f, 1.75f, -4.844f, -0.675f, 0.45f, 0.45f, 0.9f });
            byModel["House_Townhouse_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -3.25f, 0.5f, 3.25f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(-2.64f, 90f, 2.933f)),
                    new HousePlan.Room(RoomKind.Kitchen, -3.25f, -4.25f, -0.35f, 0.38f, -1.9f, 0.44f, 1.4f, 180f, false, new Vector3(-2.64f, 90f, -2.791f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.23f, -1.4f, 3.25f, 0.38f, 0.7f, 0.44f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -0.23f, -4.25f, 3.25f, -1.52f, -0.29f, -3f, 1.4f, 90f, true, new Vector3(1.51f, 0f, -3.64f)),
                },
                new[] { -2.925f, 0.44f, 0.65f, 0.12f, 2.4f, -0.6f, 0.44f, 1.2f, 0.12f, 2.4f, 2.325f, 0.44f, 1.85f, 0.12f, 2.4f, -0.29f, -3.975f, 0.12f, 0.55f, 2.4f, -0.29f, -0.93f, 0.12f, 2.74f, 2.4f, 1.48f, -1.46f, 3.54f, 0.12f, 2.4f, 2.7f, 1.25f, 1.1f, 1.5f, 2.4f, 2.067f, 3.795f, 2f, 0.85f, 0.8f, -2.268f, 3.995f, 1.3f, 0.45f, 1.1f, -3.045f, 1.13f, 0.35f, 1.2f, 1.75f, 2.795f, 2.848f, 0.85f, 0.85f, 0.8f, 1.766f, 0.755f, 0.45f, 0.45f, 0.9f, -0.604f, 0.755f, 1f, 0.45f, 1.3f, -0.705f, -0.55f, 0.65f, 1.8f, 0.95f, -2.88f, -3.87f, 0.68f, 0.7f, 1.75f, -3.045f, 0.175f, 0.35f, 0.35f, 0.5f, 2.88f, -0.986f, 0.68f, 0.45f, 0.85f, 2.995f, -0.128f, 0.45f, 0.65f, 1.5f, 0.266f, -1.06f, 0.62f, 0.62f, 0.9f, 0.896f, -1.195f, 0.35f, 0.35f, 0.5f, 2.72f, -3.22f, 1f, 2f, 0.9f, 2.419f, -1.85f, 1.3f, 0.6f, 1.75f, 0.494f, -4.02f, 0.45f, 0.4f, 0.75f });
            byModel["House_Townhouse_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -3.25f, 0.5f, 3.25f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(2.64f, 270f, 2.933f)),
                    new HousePlan.Room(RoomKind.Kitchen, 0.35f, -4.25f, 3.25f, 0.38f, 1.9f, 0.44f, 1.4f, 180f, false, new Vector3(2.64f, 270f, -2.791f)),
                    new HousePlan.Room(RoomKind.Bathroom, -3.25f, -1.4f, 0.23f, 0.38f, -0.7f, 0.44f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -3.25f, -4.25f, 0.23f, -1.52f, 0.29f, -3f, 1.4f, 270f, true, new Vector3(-1.51f, 180f, -2.13f)),
                },
                new[] { -2.325f, 0.44f, 1.85f, 0.12f, 2.4f, 0.6f, 0.44f, 1.2f, 0.12f, 2.4f, 2.925f, 0.44f, 0.65f, 0.12f, 2.4f, 0.29f, -3.975f, 0.12f, 0.55f, 2.4f, 0.29f, -0.93f, 0.12f, 2.74f, 2.4f, -1.48f, -1.46f, 3.54f, 0.12f, 2.4f, -2.7f, 1.25f, 1.1f, 1.5f, 2.4f, -2.22f, 3.795f, 2f, 0.85f, 0.8f, 2.419f, 3.995f, 1.3f, 0.45f, 1.1f, 3.045f, 1.13f, 0.35f, 1.2f, 1.75f, -2.795f, 2.848f, 0.85f, 0.85f, 0.8f, 2.995f, 1.989f, 0.45f, 0.45f, 0.9f, 0.604f, 0.755f, 1f, 0.45f, 1.3f, 0.705f, -0.55f, 0.65f, 1.8f, 0.95f, 2.87f, -3.88f, 0.7f, 0.68f, 1.75f, 2.889f, 0.175f, 0.35f, 0.35f, 0.5f, -2.88f, -0.034f, 0.68f, 0.45f, 0.85f, -2.995f, -0.892f, 0.45f, 0.65f, 1.5f, -0.11f, -1.06f, 0.62f, 0.62f, 0.9f, -0.743f, -1.195f, 0.35f, 0.35f, 0.5f, -2.72f, -2.55f, 1f, 2f, 0.9f, -2.419f, -3.92f, 1.3f, 0.6f, 1.75f, -0.494f, -1.75f, 0.45f, 0.4f, 0.75f });
            byModel["House_Townhouse_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -3.25f, 0.5f, 3.25f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(-1.663f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, -3.25f, -4.25f, -0.35f, 0.38f, -1.9f, 0.44f, 1.4f, 180f, false, new Vector3(-2.64f, 90f, -2.791f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.23f, -1.4f, 3.25f, 0.38f, 0.7f, 0.44f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -0.23f, -4.25f, 3.25f, -1.52f, -0.29f, -3f, 1.4f, 90f, true, new Vector3(1.51f, 180f, -2.13f)),
                },
                new[] { -2.925f, 0.44f, 0.65f, 0.12f, 2.4f, -0.6f, 0.44f, 1.2f, 0.12f, 2.4f, 2.325f, 0.44f, 1.85f, 0.12f, 2.4f, -0.29f, -3.975f, 0.12f, 0.55f, 2.4f, -0.29f, -0.93f, 0.12f, 2.74f, 2.4f, 1.48f, -1.46f, 3.54f, 0.12f, 2.4f, 2.7f, 1.25f, 1.1f, 1.5f, 2.4f, 2.795f, 3.22f, 0.85f, 2f, 0.8f, -2.995f, 3.251f, 0.45f, 1.3f, 1.1f, -3.045f, 1.286f, 0.35f, 1.2f, 1.75f, 1.586f, 3.795f, 0.85f, 0.85f, 0.8f, 1.766f, 0.755f, 0.45f, 0.45f, 0.9f, -0.604f, 0.755f, 1f, 0.45f, 1.3f, -0.705f, -0.55f, 0.65f, 1.8f, 0.95f, -2.87f, -3.88f, 0.7f, 0.68f, 1.75f, -3.045f, 0.175f, 0.35f, 0.35f, 0.5f, 2.88f, -0.034f, 0.68f, 0.45f, 0.85f, 2.995f, -1.045f, 0.45f, 0.65f, 1.5f, 0.11f, -1.06f, 0.62f, 0.62f, 0.9f, 0.896f, -1.195f, 0.35f, 0.35f, 0.5f, 2.72f, -2.55f, 1f, 2f, 0.9f, 2.419f, -3.92f, 1.3f, 0.6f, 1.75f, 0.494f, -1.75f, 0.45f, 0.4f, 0.75f });
            byModel["House_Townhouse_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -3.25f, 0.5f, 3.25f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(2.57f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, 0.35f, -4.25f, 3.25f, 0.38f, 1.9f, 0.44f, 1.4f, 180f, false, new Vector3(2.64f, 270f, -2.791f)),
                    new HousePlan.Room(RoomKind.Bathroom, -3.25f, -1.4f, 0.23f, 0.38f, -0.7f, 0.44f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -3.25f, -4.25f, 0.23f, -1.52f, 0.29f, -3f, 1.4f, 270f, true, new Vector3(-1.51f, 0f, -3.64f)),
                },
                new[] { -2.325f, 0.44f, 1.85f, 0.12f, 2.4f, 0.6f, 0.44f, 1.2f, 0.12f, 2.4f, 2.925f, 0.44f, 0.65f, 0.12f, 2.4f, 0.29f, -3.975f, 0.12f, 0.55f, 2.4f, 0.29f, -0.93f, 0.12f, 2.74f, 2.4f, -1.48f, -1.46f, 3.54f, 0.12f, 2.4f, -2.7f, 1.25f, 1.1f, 1.5f, 2.4f, -2.067f, 3.795f, 2f, 0.85f, 0.8f, 2.995f, 1.18f, 0.45f, 1.3f, 1.1f, -3.045f, 2.686f, 0.35f, 1.2f, 1.75f, 1.435f, 3.795f, 0.85f, 0.85f, 0.8f, -1.766f, 0.755f, 0.45f, 0.45f, 0.9f, 0.604f, 0.755f, 1f, 0.45f, 1.3f, 0.705f, -0.55f, 0.65f, 1.8f, 0.95f, 2.87f, -3.88f, 0.7f, 0.68f, 1.75f, 0.555f, -4.045f, 0.35f, 0.35f, 0.5f, -0.14f, -0.986f, 0.68f, 0.45f, 0.85f, -2.995f, -1.045f, 0.45f, 0.65f, 1.5f, -2.754f, 0.04f, 0.62f, 0.62f, 0.9f, -2.124f, 0.175f, 0.35f, 0.35f, 0.5f, -2.72f, -3.22f, 1f, 2f, 0.9f, -2.57f, -1.85f, 1.3f, 0.6f, 1.75f, -0.494f, -4.02f, 0.45f, 0.4f, 0.75f });
            byModel["House_Terrace_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -8.75f, 0.1f, -3.06f, 3.75f, -6f, 4f, 1.6f, 180f, false, new Vector3(-4.513f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, -8.75f, -3.75f, -5.71f, -0.02f, -7f, 0.04f, 1.4f, 180f, false, new Vector3(-6.32f, 270f, -1.806f)),
                    new HousePlan.Room(RoomKind.Bathroom, -5.59f, -3.75f, -3.06f, -0.02f, -4.3f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Living, -2.94f, 0.1f, 2.94f, 3.75f, 0f, 4f, 1.6f, 180f, false, new Vector3(2.33f, 270f, 0.78f)),
                    new HousePlan.Room(RoomKind.Bathroom, -2.94f, -3.75f, -0.41f, -0.02f, -1.7f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -0.29f, -3.75f, 2.94f, -0.02f, 1f, 0.04f, 1.4f, 180f, true, new Vector3(2.33f, 270f, -0.7f)),
                    new HousePlan.Room(RoomKind.Living, 3.06f, 0.1f, 8.75f, 3.75f, 6f, 4f, 1.6f, 180f, false, new Vector3(4.513f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, 3.06f, -3.75f, 6.29f, -0.02f, 5f, 0.04f, 1.4f, 180f, false, new Vector3(3.67f, 90f, -1.016f)),
                    new HousePlan.Room(RoomKind.Bathroom, 6.41f, -3.75f, 8.75f, -0.02f, 7.7f, 0.04f, 1.4f, 180f),
                },
                new[] { -3f, 0f, 0.12f, 7.5f, 2.4f, 3f, 0f, 0.12f, 7.5f, 2.4f, -8.225f, 0.04f, 1.05f, 0.12f, 2.4f, -5.65f, 0.04f, 1.3f, 0.12f, 2.4f, -3.33f, 0.04f, 0.54f, 0.12f, 2.4f, -5.65f, -1.855f, 0.12f, 3.79f, 2.4f, -2.67f, 0.04f, 0.54f, 0.12f, 2.4f, -0.35f, 0.04f, 1.3f, 0.12f, 2.4f, 2.32f, 0.04f, 1.24f, 0.12f, 2.4f, -0.35f, -1.855f, 0.12f, 3.79f, 2.4f, 3.68f, 0.04f, 1.24f, 0.12f, 2.4f, 6.35f, 0.04f, 1.3f, 0.12f, 2.4f, 8.575f, 0.04f, 0.35f, 0.12f, 2.4f, 6.35f, -1.855f, 0.12f, 3.79f, 2.4f, -3.415f, 2.52f, 0.65f, 2.4f, 0.95f, -8.295f, 2.561f, 0.85f, 2f, 0.8f, -8.38f, 0.48f, 0.68f, 0.7f, 1.75f, -7.355f, 3.07f, 0.9f, 1.3f, 0.75f, -6.74f, -3.063f, 2f, 1f, 0.9f, -8.42f, -3.07f, 0.6f, 1.3f, 1.75f, -5.94f, -0.888f, 0.4f, 0.45f, 0.75f, -3.47f, -3.38f, 0.45f, 0.68f, 0.85f, -5.235f, -3.495f, 0.65f, 0.45f, 1.5f, -5.11f, -1.577f, 0.9f, 0.9f, 1.75f, -5.234f, -0.225f, 0.35f, 0.35f, 0.5f, -2.585f, 2.52f, 0.65f, 2.4f, 0.95f, 2.485f, 2.72f, 0.85f, 2f, 0.8f, 1.656f, 3.38f, 0.7f, 0.68f, 1.75f, -1.507f, 3.495f, 1.3f, 0.45f, 1.1f, -0.308f, 0.78f, 0.9f, 1.3f, 0.75f, -0.82f, -3.38f, 0.45f, 0.68f, 0.85f, -2.685f, -3.244f, 0.45f, 0.65f, 1.5f, -2.46f, -1.577f, 0.9f, 0.9f, 1.75f, -2.6f, -2.495f, 0.62f, 0.62f, 0.9f, -2.584f, -0.225f, 0.35f, 0.35f, 0.5f, 1.91f, -3.063f, 2f, 1f, 0.9f, 0.04f, -3.07f, 0.6f, 1.3f, 1.75f, 2.71f, -1.655f, 0.4f, 0.45f, 0.75f, 3.415f, 2.35f, 0.65f, 2.4f, 0.95f, 8.295f, 2.402f, 0.85f, 2f, 0.8f, 3.43f, 0.48f, 0.68f, 0.7f, 1.75f, 7.355f, 3.07f, 0.9f, 1.3f, 0.75f, 3.59f, -2.72f, 1f, 2f, 0.9f, 5.96f, -3.07f, 0.6f, 1.3f, 1.75f, 5.279f, -3.52f, 0.45f, 0.4f, 0.75f, 6.78f, -3.342f, 0.68f, 0.45f, 0.85f, 8.495f, -3.395f, 0.45f, 0.65f, 1.5f, 8.27f, -1.577f, 0.9f, 0.9f, 1.75f, 6.615f, -0.225f, 0.35f, 0.35f, 0.5f });
            byModel["House_Terrace_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, 3.06f, 0.1f, 8.75f, 3.75f, 6f, 4f, 1.6f, 180f, false, new Vector3(7.606f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, 5.71f, -3.75f, 8.75f, -0.02f, 7f, 0.04f, 1.4f, 180f, false, new Vector3(6.695f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, 3.06f, -3.75f, 5.59f, -0.02f, 4.3f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Living, -2.94f, 0.1f, 2.94f, 3.75f, 0f, 4f, 1.6f, 180f, false, new Vector3(2.33f, 270f, 2.917f)),
                    new HousePlan.Room(RoomKind.Bathroom, 0.41f, -3.75f, 2.94f, -0.02f, 1.7f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -2.94f, -3.75f, 0.29f, -0.02f, -1f, 0.04f, 1.4f, 180f, true, new Vector3(-2.33f, 90f, -0.858f)),
                    new HousePlan.Room(RoomKind.Living, -8.75f, 0.1f, -3.06f, 3.75f, -6f, 4f, 1.6f, 180f, false, new Vector3(-3.67f, 270f, 0.933f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.29f, -3.75f, -3.06f, -0.02f, -5f, 0.04f, 1.4f, 180f, false, new Vector3(-5.61f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, -8.75f, -3.75f, -6.41f, -0.02f, -7.7f, 0.04f, 1.4f, 180f),
                },
                new[] { 3f, 0f, 0.12f, 7.5f, 2.4f, -3f, 0f, 0.12f, 7.5f, 2.4f, 3.33f, 0.04f, 0.54f, 0.12f, 2.4f, 5.65f, 0.04f, 1.3f, 0.12f, 2.4f, 8.225f, 0.04f, 1.05f, 0.12f, 2.4f, 5.65f, -1.855f, 0.12f, 3.79f, 2.4f, -2.32f, 0.04f, 1.24f, 0.12f, 2.4f, 0.35f, 0.04f, 1.3f, 0.12f, 2.4f, 2.67f, 0.04f, 0.54f, 0.12f, 2.4f, 0.35f, -1.855f, 0.12f, 3.79f, 2.4f, -8.575f, 0.04f, 0.35f, 0.12f, 2.4f, -6.35f, 0.04f, 1.3f, 0.12f, 2.4f, -3.68f, 0.04f, 1.24f, 0.12f, 2.4f, -6.35f, -1.855f, 0.12f, 3.79f, 2.4f, 8.395f, 1.33f, 0.65f, 2.4f, 0.95f, 4.09f, 3.295f, 2f, 0.85f, 0.8f, 3.43f, 2.153f, 0.68f, 0.7f, 1.75f, 3.315f, 0.78f, 0.45f, 1.3f, 1.1f, 5.524f, 0.78f, 0.9f, 1.3f, 0.75f, 8.22f, -1.05f, 1f, 2f, 0.9f, 8.07f, -3.42f, 1.3f, 0.6f, 1.75f, 5.965f, -0.25f, 0.45f, 0.4f, 0.75f, 3.43f, -3.342f, 0.68f, 0.45f, 0.85f, 5.335f, -3.244f, 0.45f, 0.65f, 1.5f, 3.465f, -2.283f, 0.75f, 1.6f, 0.6f, 3.416f, -0.225f, 0.35f, 0.35f, 0.5f, -2.585f, 1.33f, 0.65f, 2.4f, 0.95f, -1.91f, 3.295f, 2f, 0.85f, 0.8f, 2.57f, 1.545f, 0.68f, 0.7f, 1.75f, 0.154f, 0.78f, 0.9f, 1.3f, 0.75f, 0.78f, -3.342f, 0.68f, 0.45f, 0.85f, 2.685f, -3.395f, 0.45f, 0.65f, 1.5f, 2.46f, -1.731f, 0.9f, 0.9f, 1.75f, 2.6f, -2.647f, 0.62f, 0.62f, 0.9f, 2.735f, -0.225f, 0.35f, 0.35f, 0.5f, -0.24f, -2.72f, 1f, 2f, 0.9f, -2.104f, -3.42f, 1.3f, 0.6f, 1.75f, -1.174f, -3.52f, 0.45f, 0.4f, 0.75f, -8.395f, 2.52f, 0.65f, 2.4f, 0.95f, -3.515f, 2.72f, 0.85f, 2f, 0.8f, -4.518f, 3.38f, 0.7f, 0.68f, 1.75f, -7.355f, 3.07f, 0.9f, 1.3f, 0.75f, -3.745f, -1.05f, 1f, 2f, 0.9f, -3.74f, -3.42f, 1.3f, 0.6f, 1.75f, -6.035f, -0.25f, 0.45f, 0.4f, 0.75f, -6.78f, -3.342f, 0.68f, 0.45f, 0.85f, -6.665f, -0.375f, 0.45f, 0.65f, 1.5f, -6.815f, -2.283f, 0.75f, 1.6f, 0.6f, -8.545f, -3.394f, 0.35f, 0.35f, 0.5f });
            byModel["House_Terrace_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -8.75f, 0.1f, -3.06f, 3.75f, -6f, 4f, 1.6f, 180f, false, new Vector3(-3.67f, 270f, 1.849f)),
                    new HousePlan.Room(RoomKind.Bedroom, -8.75f, -3.75f, -5.71f, -0.02f, -7f, 0.04f, 1.4f, 180f, false, new Vector3(-6.32f, 270f, -1.964f)),
                    new HousePlan.Room(RoomKind.Bathroom, -5.59f, -3.75f, -3.06f, -0.02f, -4.3f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Living, -2.94f, 0.1f, 2.94f, 3.75f, 0f, 4f, 1.6f, 180f, false, new Vector3(1.808f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, -2.94f, -3.75f, -0.41f, -0.02f, -1.7f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -0.29f, -3.75f, 2.94f, -0.02f, 1f, 0.04f, 1.4f, 180f, true, new Vector3(0.702f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Living, 3.06f, 0.1f, 8.75f, 3.75f, 6f, 4f, 1.6f, 180f, false, new Vector3(3.67f, 90f, 0.78f)),
                    new HousePlan.Room(RoomKind.Bedroom, 3.06f, -3.75f, 6.29f, -0.02f, 5f, 0.04f, 1.4f, 180f, false, new Vector3(3.67f, 90f, -0.7f)),
                    new HousePlan.Room(RoomKind.Bathroom, 6.41f, -3.75f, 8.75f, -0.02f, 7.7f, 0.04f, 1.4f, 180f),
                },
                new[] { -3f, 0f, 0.12f, 7.5f, 2.4f, 3f, 0f, 0.12f, 7.5f, 2.4f, -8.225f, 0.04f, 1.05f, 0.12f, 2.4f, -5.65f, 0.04f, 1.3f, 0.12f, 2.4f, -3.33f, 0.04f, 0.54f, 0.12f, 2.4f, -5.65f, -1.855f, 0.12f, 3.79f, 2.4f, -2.67f, 0.04f, 0.54f, 0.12f, 2.4f, -0.35f, 0.04f, 1.3f, 0.12f, 2.4f, 2.32f, 0.04f, 1.24f, 0.12f, 2.4f, -0.35f, -1.855f, 0.12f, 3.79f, 2.4f, 3.68f, 0.04f, 1.24f, 0.12f, 2.4f, 6.35f, 0.04f, 1.3f, 0.12f, 2.4f, 8.575f, 0.04f, 0.35f, 0.12f, 2.4f, 6.35f, -1.855f, 0.12f, 3.79f, 2.4f, -8.395f, 2.52f, 0.65f, 2.4f, 0.95f, -4.09f, 3.295f, 2f, 0.85f, 0.8f, -8.38f, 0.48f, 0.68f, 0.7f, 1.75f, -7.355f, 3.07f, 0.9f, 1.3f, 0.75f, -6.74f, -3.22f, 2f, 1f, 0.9f, -8.42f, -3.07f, 0.6f, 1.3f, 1.75f, -5.94f, -1.042f, 0.4f, 0.45f, 0.75f, -3.43f, -3.342f, 0.68f, 0.45f, 0.85f, -5.335f, -3.395f, 0.45f, 0.65f, 1.5f, -3.465f, -2.283f, 0.75f, 1.6f, 0.6f, -3.265f, -0.225f, 0.35f, 0.35f, 0.5f, 2.585f, 1.33f, 0.65f, 2.4f, 0.95f, -1.91f, 3.295f, 2f, 0.85f, 0.8f, -2.57f, 2.457f, 0.68f, 0.7f, 1.75f, -2.685f, 0.933f, 0.45f, 1.3f, 1.1f, -0.308f, 0.78f, 0.9f, 1.3f, 0.75f, -0.82f, -3.38f, 0.45f, 0.68f, 0.85f, -2.282f, -3.495f, 0.65f, 0.45f, 1.5f, -2.46f, -1.577f, 0.9f, 0.9f, 1.75f, -2.735f, -0.225f, 0.35f, 0.35f, 0.5f, 2.41f, -2.72f, 1f, 2f, 0.9f, 2.61f, -0.858f, 0.6f, 1.3f, 1.75f, 1.627f, -3.52f, 0.45f, 0.4f, 0.75f, 8.395f, 2.35f, 0.65f, 2.4f, 0.95f, 4.09f, 3.295f, 2f, 0.85f, 0.8f, 7.6f, 3.38f, 0.7f, 0.68f, 1.75f, 3.315f, 2.154f, 0.45f, 1.3f, 1.1f, 6.439f, 0.78f, 0.9f, 1.3f, 0.75f, 3.59f, -2.72f, 1f, 2f, 0.9f, 5.96f, -3.07f, 0.6f, 1.3f, 1.75f, 5.279f, -3.52f, 0.45f, 0.4f, 0.75f, 6.97f, -3.38f, 0.45f, 0.68f, 0.85f, 8.232f, -3.495f, 0.65f, 0.45f, 1.5f, 6.75f, -1.427f, 0.62f, 0.62f, 0.9f, 6.615f, -0.376f, 0.35f, 0.35f, 0.5f });
            byModel["House_Terrace_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, 3.06f, 0.1f, 8.75f, 3.75f, 6f, 4f, 1.6f, 180f, false, new Vector3(7.606f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, 5.71f, -3.75f, 8.75f, -0.02f, 7f, 0.04f, 1.4f, 180f, false, new Vector3(6.695f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, 3.06f, -3.75f, 5.59f, -0.02f, 4.3f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Living, -2.94f, 0.1f, 2.94f, 3.75f, 0f, 4f, 1.6f, 180f, false, new Vector3(-2.33f, 90f, 0.78f)),
                    new HousePlan.Room(RoomKind.Bathroom, 0.41f, -3.75f, 2.94f, -0.02f, 1.7f, 0.04f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -2.94f, -3.75f, 0.29f, -0.02f, -1f, 0.04f, 1.4f, 180f, true, new Vector3(-0.546f, 0f, -3.14f)),
                    new HousePlan.Room(RoomKind.Living, -8.75f, 0.1f, -3.06f, 3.75f, -6f, 4f, 1.6f, 180f, false, new Vector3(-3.67f, 270f, 0.78f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.29f, -3.75f, -3.06f, -0.02f, -5f, 0.04f, 1.4f, 180f, false, new Vector3(-5.68f, 90f, -1.806f)),
                    new HousePlan.Room(RoomKind.Bathroom, -8.75f, -3.75f, -6.41f, -0.02f, -7.7f, 0.04f, 1.4f, 180f),
                },
                new[] { 3f, 0f, 0.12f, 7.5f, 2.4f, -3f, 0f, 0.12f, 7.5f, 2.4f, 3.33f, 0.04f, 0.54f, 0.12f, 2.4f, 5.65f, 0.04f, 1.3f, 0.12f, 2.4f, 8.225f, 0.04f, 1.05f, 0.12f, 2.4f, 5.65f, -1.855f, 0.12f, 3.79f, 2.4f, -2.32f, 0.04f, 1.24f, 0.12f, 2.4f, 0.35f, 0.04f, 1.3f, 0.12f, 2.4f, 2.67f, 0.04f, 0.54f, 0.12f, 2.4f, 0.35f, -1.855f, 0.12f, 3.79f, 2.4f, -8.575f, 0.04f, 0.35f, 0.12f, 2.4f, -6.35f, 0.04f, 1.3f, 0.12f, 2.4f, -3.68f, 0.04f, 1.24f, 0.12f, 2.4f, -6.35f, -1.855f, 0.12f, 3.79f, 2.4f, 8.395f, 1.33f, 0.65f, 2.4f, 0.95f, 3.515f, 2.72f, 0.85f, 2f, 0.8f, 4.364f, 3.38f, 0.7f, 0.68f, 1.75f, 3.315f, 0.78f, 0.45f, 1.3f, 1.1f, 5.829f, 0.78f, 0.9f, 1.3f, 0.75f, 8.22f, -2.72f, 1f, 2f, 0.9f, 8.42f, -0.7f, 0.6f, 1.3f, 1.75f, 5.94f, -2.268f, 0.4f, 0.45f, 0.75f, 5.22f, -3.342f, 0.68f, 0.45f, 0.85f, 3.315f, -3.395f, 0.45f, 0.65f, 1.5f, 5.185f, -2.283f, 0.75f, 1.6f, 0.6f, 5.385f, -0.225f, 0.35f, 0.35f, 0.5f, 2.585f, 2.52f, 0.65f, 2.4f, 0.95f, -1.91f, 3.295f, 2f, 0.85f, 0.8f, 1.807f, 3.38f, 0.7f, 0.68f, 1.75f, -2.685f, 2.154f, 0.45f, 1.3f, 1.1f, 0.308f, 0.78f, 0.9f, 1.3f, 0.75f, 0.82f, -3.38f, 0.45f, 0.68f, 0.85f, 2.685f, -3.395f, 0.45f, 0.65f, 1.5f, 2.46f, -1.577f, 0.9f, 0.9f, 1.75f, 2.6f, -2.647f, 0.62f, 0.62f, 0.9f, 2.735f, -0.225f, 0.35f, 0.35f, 0.5f, -2.41f, -1.05f, 1f, 2f, 0.9f, -2.61f, -3.07f, 0.6f, 1.3f, 1.75f, 0.035f, -0.25f, 0.45f, 0.4f, 0.75f, -8.395f, 2.52f, 0.65f, 2.4f, 0.95f, -3.515f, 2.72f, 0.85f, 2f, 0.8f, -7.6f, 3.38f, 0.7f, 0.68f, 1.75f, -4.455f, 3.07f, 0.9f, 1.3f, 0.75f, -4.09f, -3.22f, 2f, 1f, 0.9f, -3.39f, -0.7f, 0.6f, 1.3f, 1.75f, -3.29f, -1.655f, 0.4f, 0.45f, 0.75f, -6.78f, -3.342f, 0.68f, 0.45f, 0.85f, -6.665f, -2.64f, 0.45f, 0.65f, 1.5f, -6.89f, -1.731f, 0.9f, 0.9f, 1.75f, -6.615f, -0.225f, 0.35f, 0.35f, 0.5f });
            byModel["House_Shop_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.SalesRoom, -3.75f, -0.7f, 3.75f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(-3.14f, 90f, 2.79f)),
                    new HousePlan.Room(RoomKind.Storeroom, -3.75f, -4.25f, -0.9f, -0.82f, -2.2f, -0.76f, 1.4f, 180f, false, new Vector3(-3.14f, 90f, -3.092f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.78f, -4.25f, 0.9f, -0.82f, 0.05f, -0.76f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, 1.02f, -4.25f, 3.75f, -0.82f, 2.4f, -0.76f, 1.4f, 180f, true, new Vector3(1.63f, 90f, -2.615f)),
                },
                new[] { -3.325f, -0.76f, 0.85f, 0.12f, 2.4f, -1.075f, -0.76f, 0.85f, 0.12f, 2.4f, 1.225f, -0.76f, 0.95f, 0.12f, 2.4f, 3.425f, -0.76f, 0.65f, 0.12f, 2.4f, -0.84f, -2.505f, 0.12f, 3.49f, 2.4f, 0.96f, -2.505f, 0.12f, 3.49f, 2.4f, -2.35f, 1f, 2.2f, 0.7f, 1.05f, 3.495f, 0.13f, 0.45f, 1.6f, 1.75f, -2.92f, 3.995f, 1.6f, 0.45f, 1.75f, 3.37f, 3.52f, 0.7f, 1.4f, 1.75f, -3.495f, -0.17f, 0.45f, 1f, 1.75f, 2.49f, 3.845f, 0.95f, 0.75f, 1f, 1.672f, 3.995f, 0.45f, 0.45f, 0.9f, -1.73f, -3.995f, 1.6f, 0.45f, 1.75f, -3.345f, -1.476f, 0.75f, 0.95f, 1f, -1.155f, -1.35f, 0.45f, 1f, 1.75f, -0.358f, -3.88f, 0.45f, 0.68f, 0.85f, 0.222f, -3.995f, 0.65f, 0.45f, 1.5f, 0.695f, -3.441f, 0.35f, 0.35f, 0.5f, 3.17f, -3.62f, 1.1f, 1.2f, 1.1f, 1.5f, -3.995f, 0.9f, 0.45f, 1.3f, 1.275f, -1.382f, 0.45f, 0.45f, 0.9f });
            byModel["House_Shop_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.SalesRoom, -3.75f, -0.7f, 3.75f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(3.14f, 270f, 2.946f)),
                    new HousePlan.Room(RoomKind.Storeroom, 0.9f, -4.25f, 3.75f, -0.82f, 2.2f, -0.76f, 1.4f, 180f, false, new Vector3(1.51f, 90f, -3.252f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.9f, -4.25f, 0.78f, -0.82f, -0.05f, -0.76f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, -3.75f, -4.25f, -1.02f, -0.82f, -2.4f, -0.76f, 1.4f, 180f, true, new Vector3(-3.14f, 90f, -2.615f)),
                },
                new[] { -3.425f, -0.76f, 0.65f, 0.12f, 2.4f, -1.225f, -0.76f, 0.95f, 0.12f, 2.4f, 1.075f, -0.76f, 0.85f, 0.12f, 2.4f, 3.325f, -0.76f, 0.85f, 0.12f, 2.4f, 0.84f, -2.505f, 0.12f, 3.49f, 2.4f, -0.96f, -2.505f, 0.12f, 3.49f, 2.4f, 2.35f, 1f, 2.2f, 0.7f, 1.05f, -3.495f, 3.42f, 0.45f, 1.6f, 1.75f, 2.92f, 3.995f, 1.6f, 0.45f, 1.75f, -2.114f, 3.87f, 1.4f, 0.7f, 1.75f, 3.495f, -0.17f, 0.45f, 1f, 1.75f, 1.585f, 3.845f, 0.95f, 0.75f, 1f, -3.495f, -0.445f, 0.45f, 0.45f, 0.9f, 1.155f, -1.65f, 0.45f, 1.6f, 1.75f, 3.42f, -1.15f, 0.6f, 0.6f, 0.9f, 3.495f, -3.72f, 0.45f, 1f, 1.75f, 2.64f, -3.92f, 0.9f, 0.6f, 0.55f, -0.311f, -3.88f, 0.45f, 0.68f, 0.85f, 0.263f, -3.995f, 0.65f, 0.45f, 1.5f, -0.695f, -3.29f, 0.35f, 0.35f, 0.5f, -1.65f, -3.67f, 1.2f, 1.1f, 1.1f, -3.495f, -3.77f, 0.45f, 0.9f, 1.3f, -2.697f, -3.845f, 0.8f, 0.75f, 1f, -1.275f, -1.075f, 0.45f, 0.45f, 0.9f });
            byModel["House_Shop_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.SalesRoom, -3.75f, -0.7f, 3.75f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(-2.456f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Storeroom, -3.75f, -4.25f, -0.9f, -0.82f, -2.2f, -0.76f, 1.4f, 180f, false, new Vector3(-3.14f, 90f, -3.092f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.78f, -4.25f, 0.9f, -0.82f, 0.05f, -0.76f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, 1.02f, -4.25f, 3.75f, -0.82f, 2.4f, -0.76f, 1.4f, 180f, true, new Vector3(3.07f, 0f, -3.64f)),
                },
                new[] { -3.325f, -0.76f, 0.85f, 0.12f, 2.4f, -1.075f, -0.76f, 0.85f, 0.12f, 2.4f, 1.225f, -0.76f, 0.95f, 0.12f, 2.4f, 3.425f, -0.76f, 0.65f, 0.12f, 2.4f, -0.84f, -2.505f, 0.12f, 3.49f, 2.4f, 0.96f, -2.505f, 0.12f, 3.49f, 2.4f, -2.35f, 1f, 2.2f, 0.7f, 1.05f, 3.495f, 0.13f, 0.45f, 1.6f, 1.75f, -3.495f, 3.263f, 0.45f, 1.6f, 1.75f, 3.37f, 3.52f, 0.7f, 1.4f, 1.75f, -3.495f, -0.17f, 0.45f, 1f, 1.75f, 2.188f, 3.845f, 0.95f, 0.75f, 1f, -3.495f, 2.005f, 0.45f, 0.45f, 0.9f, -1.9f, -3.995f, 1.6f, 0.45f, 1.75f, -3.345f, -1.325f, 0.75f, 0.95f, 1f, -1.155f, -1.35f, 0.45f, 1f, 1.75f, -0.191f, -3.88f, 0.45f, 0.68f, 0.85f, 0.383f, -3.995f, 0.65f, 0.45f, 1.5f, -0.575f, -3.29f, 0.35f, 0.35f, 0.5f, 1.65f, -3.67f, 1.2f, 1.1f, 1.1f, 1.275f, -1.3f, 0.45f, 0.9f, 1.3f, 3.545f, -1.45f, 0.35f, 1.2f, 1.75f, 1.425f, -2.611f, 0.75f, 0.8f, 1f });
            byModel["House_Shop_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.SalesRoom, -3.75f, -0.7f, 3.75f, 4.25f, 0f, 4.5f, 1.8f, 180f, false, new Vector3(-2.456f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Storeroom, 0.9f, -4.25f, 3.75f, -0.82f, 2.2f, -0.76f, 1.4f, 180f, false, new Vector3(3.14f, 270f, -3.092f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.9f, -4.25f, 0.78f, -0.82f, -0.05f, -0.76f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, -3.75f, -4.25f, -1.02f, -0.82f, -2.4f, -0.76f, 1.4f, 180f, true, new Vector3(-3.14f, 90f, -2.615f)),
                },
                new[] { -3.425f, -0.76f, 0.65f, 0.12f, 2.4f, -1.225f, -0.76f, 0.95f, 0.12f, 2.4f, 1.075f, -0.76f, 0.85f, 0.12f, 2.4f, 3.325f, -0.76f, 0.85f, 0.12f, 2.4f, 0.84f, -2.505f, 0.12f, 3.49f, 2.4f, -0.96f, -2.505f, 0.12f, 3.49f, 2.4f, 2.35f, 1f, 2.2f, 0.7f, 1.05f, -3.495f, 3.42f, 0.45f, 1.6f, 1.75f, 2.92f, 3.995f, 1.6f, 0.45f, 1.75f, 3.37f, 2.761f, 0.7f, 1.4f, 1.75f, 3.495f, -0.014f, 0.45f, 1f, 1.75f, -3.345f, 1.623f, 0.75f, 0.95f, 1f, -3.495f, -0.292f, 0.45f, 0.45f, 0.9f, 1.73f, -3.995f, 1.6f, 0.45f, 1.75f, 3.345f, -1.325f, 0.75f, 0.95f, 1f, 3.057f, -3.995f, 1f, 0.45f, 1.75f, 0.358f, -3.88f, 0.45f, 0.68f, 0.85f, -0.222f, -3.995f, 0.65f, 0.45f, 1.5f, -0.695f, -3.441f, 0.35f, 0.35f, 0.5f, -1.6f, -3.62f, 1.1f, 1.2f, 1.1f, -3.27f, -3.995f, 0.9f, 0.45f, 1.3f, -1.275f, -1.075f, 0.45f, 0.45f, 0.9f });
            byModel["House_Farmhouse_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.4f, -0.4f, 1.4f, 4.25f, 0f, 4.5f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, -6.75f, -0.4f, -1.52f, 4.25f, -1.46f, 1.5f, 1.4f, 270f, false, new Vector3(-2.2f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.52f, -0.4f, 6.75f, 4.25f, 1.46f, 1.5f, 1.4f, 90f, false, new Vector3(6.14f, 270f, 2.63f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.75f, -4.25f, -1.52f, -0.52f, -4f, -0.46f, 1.4f, 180f, false, new Vector3(-2.13f, 270f, -1.2f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.4f, -4.25f, 1.4f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, 1.52f, -4.25f, 4.3f, -0.52f, 2.7f, -0.46f, 1.4f, 180f, false, new Vector3(2.13f, 90f, -2.464f)),
                    new HousePlan.Room(RoomKind.Storeroom, 4.42f, -4.25f, 6.75f, -0.52f, 5.6f, -0.46f, 1.4f, 180f, true, new Vector3(5.1f, 0f, -3.64f)),
                },
                new[] { -1.46f, -1.725f, 0.12f, 5.05f, 2.4f, -1.46f, 3.225f, 0.12f, 2.05f, 2.4f, 1.46f, -1.725f, 0.12f, 5.05f, 2.4f, 1.46f, 3.225f, 0.12f, 2.05f, 2.4f, -5.725f, -0.46f, 2.05f, 0.12f, 2.4f, -2f, -0.46f, 2.6f, 0.12f, 2.4f, 1.35f, -0.46f, 1.3f, 0.12f, 2.4f, 4.15f, -0.46f, 1.5f, 0.12f, 2.4f, 6.525f, -0.46f, 0.45f, 0.12f, 2.4f, 4.36f, -2.355f, 0.12f, 3.79f, 2.4f, -1.21f, 3.82f, 0.32f, 0.8f, 1.7f, -1.195f, 0.03f, 0.35f, 0.8f, 0.45f, 1.145f, -0.145f, 0.45f, 0.45f, 0.9f, -6.295f, 0.63f, 0.85f, 2f, 0.8f, -5.765f, 3.92f, 1.6f, 0.6f, 1.2f, -5.97f, 2.697f, 1.5f, 1.5f, 0.75f, -2.15f, -0.195f, 1.2f, 0.35f, 1.75f, -5.369f, 0.055f, 0.85f, 0.85f, 0.8f, -1.775f, 0.468f, 0.45f, 0.45f, 0.9f, 5.52f, 3.895f, 2.4f, 0.65f, 0.95f, 1.9f, 3.88f, 0.7f, 0.68f, 1.75f, 2.763f, 3.57f, 0.9f, 1.3f, 0.75f, 1.76f, 0.286f, 0.42f, 1f, 1.7f, 6.545f, -0.195f, 0.35f, 0.35f, 0.5f, -5.97f, -1.575f, 1.5f, 2.05f, 0.95f, -6.42f, -3.57f, 0.6f, 1.3f, 1.75f, -4.972f, -0.75f, 0.45f, 0.4f, 0.75f, -1.775f, -3.72f, 0.45f, 1f, 1.3f, -2.689f, -3.995f, 0.45f, 0.45f, 0.9f, 0.992f, -0.89f, 0.45f, 0.68f, 0.85f, -1.145f, -0.875f, 0.45f, 0.65f, 1.5f, 0.57f, -3.845f, 1.6f, 0.75f, 0.6f, -0.92f, -3.77f, 0.9f, 0.9f, 1.75f, 1.06f, -2.995f, 0.62f, 0.62f, 0.9f, -1.195f, -1.63f, 0.35f, 0.35f, 0.5f, 2.55f, -3.72f, 2f, 1f, 0.9f, 3.97f, -3.57f, 0.6f, 1.3f, 1.75f, 1.75f, -1.542f, 0.4f, 0.45f, 0.75f, 6.495f, -3.42f, 0.45f, 1.6f, 1.75f, 6.42f, -2.077f, 0.6f, 0.9f, 0.55f });
            byModel["House_Farmhouse_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.4f, -0.4f, 1.4f, 4.25f, 0f, 4.5f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, 1.52f, -0.4f, 6.75f, 4.25f, 1.46f, 1.5f, 1.4f, 90f, false, new Vector3(2.2f, 0f, 0.21f)),
                    new HousePlan.Room(RoomKind.Kitchen, -6.75f, -0.4f, -1.52f, 4.25f, -1.46f, 1.5f, 1.4f, 270f, false, new Vector3(-2.974f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, 1.52f, -4.25f, 6.75f, -0.52f, 4f, -0.46f, 1.4f, 180f, false, new Vector3(6.07f, 0f, -3.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.4f, -4.25f, 1.4f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -4.3f, -4.25f, -1.52f, -0.52f, -2.7f, -0.46f, 1.4f, 180f, false, new Vector3(-3.69f, 90f, -2.306f)),
                    new HousePlan.Room(RoomKind.Storeroom, -6.75f, -4.25f, -4.42f, -0.52f, -5.6f, -0.46f, 1.4f, 180f, true, new Vector3(-6.07f, 0f, -3.64f)),
                },
                new[] { 1.46f, -1.725f, 0.12f, 5.05f, 2.4f, 1.46f, 3.225f, 0.12f, 2.05f, 2.4f, -1.46f, -1.725f, 0.12f, 5.05f, 2.4f, -1.46f, 3.225f, 0.12f, 2.05f, 2.4f, -6.525f, -0.46f, 0.45f, 0.12f, 2.4f, -4.15f, -0.46f, 1.5f, 0.12f, 2.4f, -1.35f, -0.46f, 1.3f, 0.12f, 2.4f, 2f, -0.46f, 2.6f, 0.12f, 2.4f, 5.725f, -0.46f, 2.05f, 0.12f, 2.4f, -4.36f, -2.355f, 0.12f, 3.79f, 2.4f, 1.21f, 3.82f, 0.32f, 0.8f, 1.7f, -1.195f, 3.82f, 0.35f, 0.8f, 0.45f, 1.145f, -0.145f, 0.45f, 0.45f, 0.9f, 5.72f, 3.795f, 2f, 0.85f, 0.8f, 5.765f, -0.07f, 1.6f, 0.6f, 1.2f, 2.3f, 3.47f, 1.5f, 1.5f, 0.75f, 6.545f, 1.155f, 0.35f, 1.2f, 1.75f, 6.295f, 2.86f, 0.85f, 0.85f, 0.8f, 3.602f, 3.995f, 0.45f, 0.45f, 0.9f, -6.395f, 3.02f, 0.65f, 2.4f, 0.95f, -1.9f, 3.88f, 0.7f, 0.68f, 1.75f, -5.507f, 3.57f, 0.9f, 1.3f, 0.75f, -6.51f, 0.286f, 0.42f, 1f, 1.7f, -1.725f, 3.288f, 0.35f, 0.35f, 0.5f, 2.3f, -3.195f, 1.5f, 2.05f, 0.95f, 1.85f, -1.2f, 0.6f, 1.3f, 1.75f, 5.125f, -4.02f, 0.45f, 0.4f, 0.75f, 6.495f, -1.05f, 0.45f, 1f, 1.3f, 5.886f, -0.775f, 0.45f, 0.45f, 0.9f, -0.992f, -0.89f, 0.45f, 0.68f, 0.85f, 1.045f, -0.775f, 0.65f, 0.45f, 1.5f, 0.57f, -3.845f, 1.6f, 0.75f, 0.6f, -0.92f, -3.77f, 0.9f, 0.9f, 1.75f, 1.06f, -2.995f, 0.62f, 0.62f, 0.9f, -1.195f, -2.989f, 0.35f, 0.35f, 0.5f, -3.27f, -3.563f, 2f, 1f, 0.9f, -1.85f, -3.57f, 0.6f, 1.3f, 1.75f, -4.07f, -1.388f, 0.4f, 0.45f, 0.75f, -4.675f, -3.42f, 0.45f, 1.6f, 1.75f, -4.75f, -2.077f, 0.6f, 0.9f, 0.55f });
            byModel["House_Farmhouse_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.4f, -0.4f, 1.4f, 4.25f, 0f, 4.5f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, -6.75f, -0.4f, -1.52f, 4.25f, -1.46f, 1.5f, 1.4f, 270f, false, new Vector3(-6.14f, 90f, 0.28f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.52f, -0.4f, 6.75f, 4.25f, 1.46f, 1.5f, 1.4f, 90f, false, new Vector3(2.974f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.75f, -4.25f, -1.52f, -0.52f, -4f, -0.46f, 1.4f, 180f, false, new Vector3(-6.14f, 90f, -1.358f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.4f, -4.25f, 1.4f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, 1.52f, -4.25f, 4.3f, -0.52f, 2.7f, -0.46f, 1.4f, 180f, false, new Vector3(3.69f, 270f, -2.464f)),
                    new HousePlan.Room(RoomKind.Storeroom, 4.42f, -4.25f, 6.75f, -0.52f, 5.6f, -0.46f, 1.4f, 180f, true, new Vector3(5.747f, 0f, -3.64f)),
                },
                new[] { -1.46f, -1.725f, 0.12f, 5.05f, 2.4f, -1.46f, 3.225f, 0.12f, 2.05f, 2.4f, 1.46f, -1.725f, 0.12f, 5.05f, 2.4f, 1.46f, 3.225f, 0.12f, 2.05f, 2.4f, -5.725f, -0.46f, 2.05f, 0.12f, 2.4f, -2f, -0.46f, 2.6f, 0.12f, 2.4f, 1.35f, -0.46f, 1.3f, 0.12f, 2.4f, 4.15f, -0.46f, 1.5f, 0.12f, 2.4f, 6.525f, -0.46f, 0.45f, 0.12f, 2.4f, 4.36f, -2.355f, 0.12f, 3.79f, 2.4f, -1.21f, 0.03f, 0.32f, 0.8f, 1.7f, 1.195f, 0.03f, 0.35f, 0.8f, 0.45f, 1.145f, 2.462f, 0.45f, 0.45f, 0.9f, -2.55f, 3.795f, 2f, 0.85f, 0.8f, -2.35f, -0.07f, 1.6f, 0.6f, 1.2f, -5.97f, 3.316f, 1.5f, 1.5f, 0.75f, -6.545f, 1.617f, 0.35f, 1.2f, 1.75f, -1.975f, 2.704f, 0.85f, 0.85f, 0.8f, -4.82f, 3.995f, 0.45f, 0.45f, 0.9f, 6.395f, 2.864f, 0.65f, 2.4f, 0.95f, 1.9f, 3.88f, 0.7f, 0.68f, 1.75f, 5.508f, 3.57f, 0.9f, 1.3f, 0.75f, 1.76f, 0.13f, 0.42f, 1f, 1.7f, 6.545f, -0.195f, 0.35f, 0.35f, 0.5f, -2.575f, -3.47f, 2.05f, 1.5f, 0.95f, -1.85f, -1.2f, 0.6f, 1.3f, 1.75f, -1.75f, -2.155f, 0.4f, 0.45f, 0.75f, -6.495f, -3.72f, 0.45f, 1f, 1.3f, -2.689f, -0.775f, 0.45f, 0.45f, 0.9f, 1.03f, -3.842f, 0.68f, 0.45f, 0.85f, -1.145f, -1.026f, 0.45f, 0.65f, 1.5f, 0.995f, -2.783f, 0.75f, 1.6f, 0.6f, 1.06f, -1.318f, 0.62f, 0.62f, 0.9f, 1.195f, -0.725f, 0.35f, 0.35f, 0.5f, 3.27f, -3.72f, 2f, 1f, 0.9f, 1.85f, -3.57f, 0.6f, 1.3f, 1.75f, 4.07f, -1.542f, 0.4f, 0.45f, 0.75f, 4.675f, -3.42f, 0.45f, 1.6f, 1.75f, 6.42f, -2.077f, 0.6f, 0.9f, 0.55f });
            byModel["House_Farmhouse_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -1.4f, -0.4f, 1.4f, 4.25f, 0f, 4.5f, 2f, 180f),
                    new HousePlan.Room(RoomKind.Living, 1.52f, -0.4f, 6.75f, 4.25f, 1.46f, 1.5f, 1.4f, 90f, false, new Vector3(2.355f, 0f, 0.21f)),
                    new HousePlan.Room(RoomKind.Kitchen, -6.75f, -0.4f, -1.52f, 4.25f, -1.46f, 1.5f, 1.4f, 270f, false, new Vector3(-5.141f, 180f, 3.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, 1.52f, -4.25f, 6.75f, -0.52f, 4f, -0.46f, 1.4f, 180f, false, new Vector3(6.07f, 0f, -3.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.4f, -4.25f, 1.4f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Bedroom, -4.3f, -4.25f, -1.52f, -0.52f, -2.7f, -0.46f, 1.4f, 180f, false, new Vector3(-3.69f, 90f, -2.464f)),
                    new HousePlan.Room(RoomKind.Storeroom, -6.75f, -4.25f, -4.42f, -0.52f, -5.6f, -0.46f, 1.4f, 180f, true, new Vector3(-6.07f, 0f, -3.64f)),
                },
                new[] { 1.46f, -1.725f, 0.12f, 5.05f, 2.4f, 1.46f, 3.225f, 0.12f, 2.05f, 2.4f, -1.46f, -1.725f, 0.12f, 5.05f, 2.4f, -1.46f, 3.225f, 0.12f, 2.05f, 2.4f, -6.525f, -0.46f, 0.45f, 0.12f, 2.4f, -4.15f, -0.46f, 1.5f, 0.12f, 2.4f, -1.35f, -0.46f, 1.3f, 0.12f, 2.4f, 2f, -0.46f, 2.6f, 0.12f, 2.4f, 5.725f, -0.46f, 2.05f, 0.12f, 2.4f, -4.36f, -2.355f, 0.12f, 3.79f, 2.4f, -1.21f, 0.03f, 0.32f, 0.8f, 1.7f, 1.195f, 0.03f, 0.35f, 0.8f, 0.45f, 1.145f, 2.462f, 0.45f, 0.45f, 0.9f, 5.72f, 0.055f, 2f, 0.85f, 0.8f, 5.92f, 3.92f, 1.6f, 0.6f, 1.2f, 2.3f, 3.47f, 1.5f, 1.5f, 0.75f, 6.545f, 2.695f, 0.35f, 1.2f, 1.75f, 6.295f, 1.302f, 0.85f, 0.85f, 0.8f, 4.516f, 3.995f, 0.45f, 0.45f, 0.9f, -2.75f, 3.895f, 2.4f, 0.65f, 0.95f, -6.216f, 3.88f, 0.7f, 0.68f, 1.75f, -2.2f, 2.848f, 1.3f, 0.9f, 0.75f, -1.76f, 0.13f, 0.42f, 1f, 1.7f, -6.545f, -0.195f, 0.35f, 0.35f, 0.5f, 2.575f, -3.47f, 2.05f, 1.5f, 0.95f, 2.2f, -0.85f, 1.3f, 0.6f, 1.75f, 1.75f, -1.542f, 0.4f, 0.45f, 0.75f, 6.495f, -1.05f, 0.45f, 1f, 1.3f, 5.886f, -0.775f, 0.45f, 0.45f, 0.9f, 0.992f, -0.89f, 0.45f, 0.68f, 0.85f, -1.045f, -0.775f, 0.65f, 0.45f, 1.5f, 0.57f, -3.845f, 1.6f, 0.75f, 0.6f, -0.92f, -3.77f, 0.9f, 0.9f, 1.75f, 1.06f, -2.995f, 0.62f, 0.62f, 0.9f, -1.195f, -2.838f, 0.35f, 0.35f, 0.5f, -3.27f, -3.72f, 2f, 1f, 0.9f, -1.85f, -3.412f, 0.6f, 1.3f, 1.75f, -4.07f, -1.542f, 0.4f, 0.45f, 0.75f, -4.675f, -3.261f, 0.45f, 1.6f, 1.75f, -4.75f, -1.925f, 0.6f, 0.6f, 0.9f });
            byModel["House_BungalowGarage_0"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -7.25f, -0.35f, -0.7f, 3.25f, -2f, 3.5f, 2f, 180f, false, new Vector3(-6.64f, 90f, 0.81f)),
                    new HousePlan.Room(RoomKind.Kitchen, -0.58f, -0.9f, 3.27f, 3.25f, -0.64f, 1f, 1.4f, 90f, false, new Vector3(2.66f, 270f, 1.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, -7.25f, -3.25f, -3.5f, -0.47f, -4.7f, -0.41f, 1.4f, 180f, false, new Vector3(-4.18f, 0f, -2.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -3.38f, -3.25f, -0.7f, -0.47f, -2f, -0.41f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, -0.58f, -3.25f, 3.27f, -1.02f, 1.2f, -0.96f, 1.4f, 180f, false, new Vector3(2.66f, 270f, -2.048f)),
                    new HousePlan.Room(RoomKind.Garage, 3.48f, -3.25f, 7.25f, 2.25f, 3.42f, 0.2f, 1.4f, 90f, true, new Vector3(4.09f, 90f, 1.57f)),
                },
                new[] { -0.64f, -1.475f, 0.12f, 3.55f, 2.4f, -0.64f, 2.475f, 0.12f, 1.55f, 2.4f, -6.325f, -0.41f, 1.85f, 0.12f, 2.4f, -3.35f, -0.41f, 1.3f, 0.12f, 2.4f, -0.97f, -0.41f, 0.66f, 0.12f, 2.4f, -0.07f, -0.96f, 1.14f, 0.12f, 2.4f, 2.585f, -0.96f, 1.37f, 0.12f, 2.4f, -3.44f, -1.83f, 0.12f, 2.84f, 2.4f, -6.065f, 2.795f, 2f, 0.85f, 0.8f, -6.265f, -0.095f, 1.3f, 0.45f, 1.1f, -4.202f, 3.045f, 1.2f, 0.35f, 1.75f, -3.137f, 0.105f, 0.85f, 0.85f, 0.8f, -0.955f, -0.095f, 0.45f, 0.45f, 0.9f, 2.04f, 2.895f, 2.4f, 0.65f, 0.95f, -0.21f, 2.87f, 0.68f, 0.7f, 1.75f, -0.34f, -0.215f, 0.42f, 1f, 1.7f, 0.094f, -0.695f, 0.35f, 0.35f, 0.5f, -6.314f, -1.525f, 1.5f, 2.05f, 0.95f, -6.57f, -2.92f, 1.3f, 0.6f, 1.75f, -3.755f, -0.7f, 0.45f, 0.4f, 0.75f, -5.606f, -2.995f, 0.45f, 0.45f, 0.9f, -2.97f, -2.88f, 0.45f, 0.68f, 0.85f, -0.955f, -2.895f, 0.45f, 0.65f, 1.5f, -3.04f, -0.81f, 0.62f, 0.62f, 0.9f, -0.905f, -0.675f, 0.35f, 0.35f, 0.5f, 0.406f, -2.995f, 1.6f, 0.45f, 1.75f, -0.1f, -1.35f, 0.9f, 0.6f, 0.55f, -0.25f, -2.135f, 0.6f, 0.6f, 0.9f, 2.585f, -2.995f, 1f, 0.45f, 1.75f, 6.22f, -2.91f, 2f, 0.62f, 1.1f, 3.86f, -2.87f, 0.7f, 0.7f, 0.75f, 6.995f, 1.42f, 0.45f, 1.6f, 1.75f, 4.587f, -2.92f, 0.6f, 0.6f, 0.9f, 3.885f, -1.816f, 0.75f, 0.95f, 1f, 3.375f, -1.875f, 0.21f, 2.75f, 2.4f, 3.375f, 2.075f, 0.21f, 2.35f, 2.4f });
            byModel["House_BungalowGarage_1"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -7.25f, -0.35f, -0.7f, 3.25f, -2f, 3.5f, 2f, 180f, false, new Vector3(-5.959f, 180f, 2.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, -0.58f, -0.9f, 3.27f, 3.25f, -0.64f, 1f, 1.4f, 90f, false, new Vector3(2.66f, 270f, 1.795f)),
                    new HousePlan.Room(RoomKind.Bedroom, -7.25f, -3.25f, -3.5f, -0.47f, -4.7f, -0.41f, 1.4f, 180f, false, new Vector3(-6.64f, 90f, -1.15f)),
                    new HousePlan.Room(RoomKind.Bathroom, -3.38f, -3.25f, -0.7f, -0.47f, -2f, -0.41f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, -0.58f, -3.25f, 3.27f, -1.02f, 1.2f, -0.96f, 1.4f, 180f, false, new Vector3(2.66f, 270f, -2.048f)),
                    new HousePlan.Room(RoomKind.Garage, 3.48f, -3.25f, 7.25f, 2.25f, 3.42f, 0.2f, 1.4f, 90f, true, new Vector3(4.311f, 180f, 1.64f)),
                },
                new[] { -0.64f, -1.475f, 0.12f, 3.55f, 2.4f, -0.64f, 2.475f, 0.12f, 1.55f, 2.4f, -6.325f, -0.41f, 1.85f, 0.12f, 2.4f, -3.35f, -0.41f, 1.3f, 0.12f, 2.4f, -0.97f, -0.41f, 0.66f, 0.12f, 2.4f, -0.07f, -0.96f, 1.14f, 0.12f, 2.4f, 2.585f, -0.96f, 1.37f, 0.12f, 2.4f, -3.44f, -1.83f, 0.12f, 2.84f, 2.4f, -6.795f, 0.68f, 0.85f, 2f, 0.8f, -6.995f, 2.57f, 0.45f, 1.3f, 1.1f, -4.202f, 3.045f, 1.2f, 0.35f, 1.75f, -5.88f, 0.105f, 0.85f, 0.85f, 0.8f, -0.955f, -0.095f, 0.45f, 0.45f, 0.9f, -3.212f, -0.095f, 1f, 0.45f, 1.3f, 0.65f, 2.895f, 2.4f, 0.65f, 0.95f, 2.581f, 2.88f, 0.7f, 0.68f, 1.75f, -0.05f, -0.66f, 1f, 0.42f, 1.7f, 3.065f, -0.695f, 0.35f, 0.35f, 0.5f, -4.555f, -2.47f, 2.05f, 1.5f, 0.95f, -6.92f, -2.57f, 0.6f, 1.3f, 1.75f, -3.73f, -1.33f, 0.4f, 0.45f, 0.75f, -3.755f, -0.725f, 0.45f, 0.45f, 0.9f, -2.97f, -0.84f, 0.45f, 0.68f, 0.85f, -3.025f, -2.995f, 0.65f, 0.45f, 1.5f, -1.105f, -2.42f, 0.75f, 1.6f, 0.6f, -1.963f, -2.91f, 0.62f, 0.62f, 0.9f, -0.905f, -0.675f, 0.35f, 0.35f, 0.5f, 2.44f, -2.995f, 1.6f, 0.45f, 1.75f, -0.25f, -2.77f, 0.6f, 0.9f, 0.55f, -0.25f, -1.35f, 0.6f, 0.6f, 0.9f, 0.725f, -2.995f, 1f, 0.45f, 1.75f, 6.22f, -2.91f, 2f, 0.62f, 1.1f, 6.87f, 1.87f, 0.7f, 0.7f, 0.75f, 4.31f, -2.995f, 1.6f, 0.45f, 1.75f, 3.81f, -2.164f, 0.6f, 0.6f, 0.9f, 6.845f, 0.971f, 0.75f, 0.95f, 1f, 3.375f, -1.875f, 0.21f, 2.75f, 2.4f, 3.375f, 2.075f, 0.21f, 2.35f, 2.4f });
            byModel["House_BungalowGarage_2"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -7.25f, -0.35f, -0.7f, 3.25f, -2f, 3.5f, 2f, 180f, false, new Vector3(-4.891f, 180f, 2.64f)),
                    new HousePlan.Room(RoomKind.Kitchen, -0.58f, -0.9f, 3.27f, 3.25f, -0.64f, 1f, 1.4f, 90f, false, new Vector3(2.66f, 270f, 1.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, -7.25f, -3.25f, -3.5f, -0.47f, -4.7f, -0.41f, 1.4f, 180f, false, new Vector3(-4.499f, 0f, -2.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -3.38f, -3.25f, -0.7f, -0.47f, -2f, -0.41f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, -0.58f, -3.25f, 3.27f, -1.02f, 1.2f, -0.96f, 1.4f, 180f, false, new Vector3(2.66f, 270f, -2.57f)),
                    new HousePlan.Room(RoomKind.Garage, 3.48f, -3.25f, 7.25f, 2.25f, 3.42f, 0.2f, 1.4f, 90f, true, new Vector3(4.09f, 90f, -2.417f)),
                },
                new[] { -0.64f, -1.475f, 0.12f, 3.55f, 2.4f, -0.64f, 2.475f, 0.12f, 1.55f, 2.4f, -6.325f, -0.41f, 1.85f, 0.12f, 2.4f, -3.35f, -0.41f, 1.3f, 0.12f, 2.4f, -0.97f, -0.41f, 0.66f, 0.12f, 2.4f, -0.07f, -0.96f, 1.14f, 0.12f, 2.4f, 2.585f, -0.96f, 1.37f, 0.12f, 2.4f, -3.44f, -1.83f, 0.12f, 2.84f, 2.4f, -6.795f, 0.68f, 0.85f, 2f, 0.8f, -6.57f, 2.995f, 1.3f, 0.45f, 1.1f, -6.795f, 2.162f, 0.85f, 0.85f, 0.8f, -0.955f, -0.095f, 0.45f, 0.45f, 0.9f, -3.67f, 2.995f, 1f, 0.45f, 1.3f, 0.65f, 2.895f, 2.4f, 0.65f, 0.95f, 2.9f, 2.87f, 0.68f, 0.7f, 1.75f, -0.34f, -0.37f, 0.42f, 1f, 1.7f, 3.065f, -0.695f, 0.35f, 0.35f, 0.5f, -6.47f, -1.525f, 1.5f, 2.05f, 0.95f, -6.57f, -2.92f, 1.3f, 0.6f, 1.75f, -3.755f, -0.7f, 0.45f, 0.4f, 0.75f, -3.755f, -1.469f, 0.45f, 1f, 1.3f, -5.452f, -2.995f, 0.45f, 0.45f, 0.9f, -1.11f, -2.88f, 0.45f, 0.68f, 0.85f, -0.955f, -0.825f, 0.45f, 0.65f, 1.5f, -2.975f, -2.42f, 0.75f, 1.6f, 0.6f, -1.805f, -2.77f, 0.9f, 0.9f, 1.75f, -3.04f, -0.81f, 0.62f, 0.62f, 0.9f, -0.325f, -1.85f, 0.45f, 1.6f, 1.75f, 2.79f, -1.35f, 0.9f, 0.6f, 0.55f, 0.661f, -2.92f, 0.6f, 0.6f, 0.9f, 4.51f, 1.91f, 2f, 0.62f, 1.1f, 6.87f, 1.564f, 0.7f, 0.7f, 0.75f, 6.42f, -2.995f, 1.6f, 0.45f, 1.75f, 6.143f, 1.92f, 0.6f, 0.6f, 0.9f, 6.845f, -2.126f, 0.75f, 0.95f, 1f, 3.375f, -1.875f, 0.21f, 2.75f, 2.4f, 3.375f, 2.075f, 0.21f, 2.35f, 2.4f });
            byModel["House_BungalowGarage_3"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -7.25f, -0.35f, -0.7f, 3.25f, -2f, 3.5f, 2f, 180f, false, new Vector3(-6.64f, 90f, 0.81f)),
                    new HousePlan.Room(RoomKind.Kitchen, -0.58f, -0.9f, 3.27f, 3.25f, -0.64f, 1f, 1.4f, 90f, false, new Vector3(2.66f, 270f, 1.64f)),
                    new HousePlan.Room(RoomKind.Bedroom, -7.25f, -3.25f, -3.5f, -0.47f, -4.7f, -0.41f, 1.4f, 180f, false, new Vector3(-4.18f, 0f, -2.64f)),
                    new HousePlan.Room(RoomKind.Bathroom, -3.38f, -3.25f, -0.7f, -0.47f, -2f, -0.41f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, -0.58f, -3.25f, 3.27f, -1.02f, 1.2f, -0.96f, 1.4f, 180f, false, new Vector3(2.66f, 270f, -2.57f)),
                    new HousePlan.Room(RoomKind.Garage, 3.48f, -3.25f, 7.25f, 2.25f, 3.42f, 0.2f, 1.4f, 90f, true, new Vector3(4.311f, 180f, 1.64f)),
                },
                new[] { -0.64f, -1.475f, 0.12f, 3.55f, 2.4f, -0.64f, 2.475f, 0.12f, 1.55f, 2.4f, -6.325f, -0.41f, 1.85f, 0.12f, 2.4f, -3.35f, -0.41f, 1.3f, 0.12f, 2.4f, -0.97f, -0.41f, 0.66f, 0.12f, 2.4f, -0.07f, -0.96f, 1.14f, 0.12f, 2.4f, 2.585f, -0.96f, 1.37f, 0.12f, 2.4f, -3.44f, -1.83f, 0.12f, 2.84f, 2.4f, -6.22f, 2.795f, 2f, 0.85f, 0.8f, -6.417f, -0.095f, 1.3f, 0.45f, 1.1f, -4.504f, 3.045f, 1.2f, 0.35f, 1.75f, -3.441f, 2.795f, 0.85f, 0.85f, 0.8f, -0.955f, -0.095f, 0.45f, 0.45f, 0.9f, -3.212f, -0.095f, 1f, 0.45f, 1.3f, 2.04f, 2.895f, 2.4f, 0.65f, 0.95f, -0.2f, 2.88f, 0.7f, 0.68f, 1.75f, -0.34f, -0.37f, 0.42f, 1f, 1.7f, 0.094f, -0.695f, 0.35f, 0.35f, 0.5f, -6.47f, -2.195f, 1.5f, 2.05f, 0.95f, -6.57f, -0.8f, 1.3f, 0.6f, 1.75f, -5.144f, -3.02f, 0.45f, 0.4f, 0.75f, -3.755f, -0.876f, 0.45f, 0.45f, 0.9f, -3.01f, -2.844f, 0.68f, 0.45f, 0.85f, -3.125f, -0.825f, 0.45f, 0.65f, 1.5f, -1.105f, -2.42f, 0.75f, 1.6f, 0.6f, -3.04f, -2.01f, 0.62f, 0.62f, 0.9f, -0.905f, -0.675f, 0.35f, 0.35f, 0.5f, -0.325f, -1.85f, 0.45f, 1.6f, 1.75f, 2.638f, -1.35f, 0.9f, 0.6f, 0.55f, 0.661f, -2.92f, 0.6f, 0.6f, 0.9f, 6.22f, -2.91f, 2f, 0.62f, 1.1f, 4.01f, -2.87f, 0.7f, 0.7f, 0.75f, 6.995f, 1.42f, 0.45f, 1.6f, 1.75f, 6.92f, -2.164f, 0.6f, 0.6f, 0.9f, 6.132f, 1.845f, 0.95f, 0.75f, 1f, 3.375f, -1.875f, 0.21f, 2.75f, 2.4f, 3.375f, 2.075f, 0.21f, 2.35f, 2.4f });
            byModel["Villa"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Living, -4.25f, -0.4f, 1.2f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(-3.64f, 90f, 1.131f)),
                    new HousePlan.Room(RoomKind.Kitchen, 1.32f, 0.35f, 4.25f, 3.75f, 1.26f, 1.35f, 1.4f, 90f, false, new Vector3(2.785f, 180f, 3.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, -4.25f, -3.75f, -0.9f, -0.52f, -2f, -0.46f, 1.4f, 180f, false, new Vector3(-3.64f, 90f, -1.2f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.78f, -3.75f, 1.2f, -0.52f, 0.2f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 1.32f, -3.75f, 4.25f, 0.23f, 3f, 0.29f, 1.4f, 180f, true, new Vector3(3.64f, 270f, -3.07f)),
                },
                new[] { 1.26f, -1.55f, 0.12f, 4.4f, 2.4f, 1.26f, 2.9f, 0.12f, 1.7f, 2.4f, 1.78f, 0.29f, 1.04f, 0.12f, 2.4f, 3.975f, 0.29f, 0.55f, 0.12f, 2.4f, -3.475f, -0.46f, 1.55f, 0.12f, 2.4f, -0.9f, -0.46f, 0.8f, 0.12f, 2.4f, 1.08f, -0.46f, 0.36f, 0.12f, 2.4f, -0.84f, -2.105f, 0.12f, 3.29f, 2.4f, -3.066f, 3.295f, 2f, 0.85f, 0.8f, -3.419f, -0.145f, 1.3f, 0.45f, 1.1f, -1.525f, 3.295f, 0.85f, 0.85f, 0.8f, -3.995f, 2.433f, 0.45f, 0.45f, 0.9f, 3.895f, 2.82f, 0.65f, 1.8f, 0.95f, 1.7f, 3.38f, 0.7f, 0.68f, 1.75f, 4.045f, 0.555f, 0.35f, 0.35f, 0.5f, -1.93f, -3.22f, 2f, 1f, 0.9f, -3.92f, -2.914f, 0.6f, 1.3f, 1.75f, -1.13f, -2.437f, 0.4f, 0.45f, 0.75f, -0.198f, -3.38f, 0.45f, 0.68f, 0.85f, 0.527f, -3.495f, 0.65f, 0.45f, 1.5f, 0.995f, -2.918f, 0.35f, 0.35f, 0.5f, 3.995f, -0.6f, 0.45f, 1.6f, 1.75f, 1.725f, -0.275f, 0.75f, 0.95f, 1f, 1.65f, -1.156f, 0.6f, 0.6f, 0.9f, 1.575f, -3.066f, 0.45f, 1f, 1.75f, 3.92f, -1.911f, 0.6f, 0.9f, 0.55f });
            byModel["VillaLarge"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -2.2f, 0.1f, 2.2f, 4.75f, 0f, 5f, 2f, 180f, false, new Vector3(1.59f, 270f, 4.07f)),
                    new HousePlan.Room(RoomKind.Living, -6.75f, -0.4f, -2.32f, 4.75f, -2.26f, 1.6f, 1.4f, 270f, false, new Vector3(-6.14f, 90f, 0.583f)),
                    new HousePlan.Room(RoomKind.Kitchen, 2.32f, -0.4f, 6.75f, 4.75f, 2.26f, 1.6f, 1.4f, 90f, false, new Vector3(6.14f, 270f, 0.28f)),
                    new HousePlan.Room(RoomKind.Office, -2.2f, -4.75f, 2.2f, -0.02f, 0f, 0.04f, 1.4f, 180f, false, new Vector3(-1.29f, 0f, -4.14f)),
                    new HousePlan.Room(RoomKind.Bedroom, -6.75f, -4.75f, -2.32f, -0.52f, -4.2f, -0.46f, 1.4f, 180f, false, new Vector3(-2.93f, 270f, -4.07f)),
                    new HousePlan.Room(RoomKind.Bathroom, 2.32f, -2.44f, 6.75f, -0.52f, 3.4f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 2.32f, -4.75f, 6.75f, -2.56f, 2.26f, -3.7f, 1.4f, 90f, true, new Vector3(6.14f, 270f, -3.406f)),
                },
                new[] { -2.26f, -1.925f, 0.12f, 5.65f, 2.4f, -2.26f, 3.525f, 0.12f, 2.45f, 2.4f, 2.26f, -4.575f, 0.12f, 0.35f, 2.4f, 2.26f, -1.05f, 0.12f, 3.9f, 2.4f, 2.26f, 3.525f, 0.12f, 2.45f, 2.4f, -1.48f, 0.04f, 1.56f, 0.12f, 2.4f, 1.48f, 0.04f, 1.56f, 0.12f, 2.4f, -5.825f, -0.46f, 1.85f, 0.12f, 2.4f, -2.88f, -0.46f, 1.24f, 0.12f, 2.4f, 2.48f, -0.46f, 0.44f, 0.12f, 2.4f, 5.425f, -0.46f, 2.65f, 0.12f, 2.4f, 4.505f, -2.5f, 4.49f, 0.12f, 2.4f, -2.01f, 4.32f, 0.32f, 0.8f, 1.7f, -1.616f, 0.305f, 0.8f, 0.35f, 0.45f, -1.478f, 4.495f, 0.45f, 0.45f, 0.9f, -3.35f, 4.295f, 2f, 0.85f, 0.8f, -5.92f, 4.42f, 1.6f, 0.6f, 1.2f, -5.97f, 3.033f, 1.5f, 1.5f, 0.75f, -2.525f, 0.23f, 0.35f, 1.2f, 1.75f, -2.775f, 3.386f, 0.85f, 0.85f, 0.8f, -3.027f, -0.145f, 0.45f, 0.45f, 0.9f, 2.675f, 3.52f, 0.65f, 2.4f, 0.95f, 6.38f, 4.37f, 0.68f, 0.7f, 1.75f, 5.516f, 4.07f, 0.9f, 1.3f, 0.75f, 3.769f, 4.51f, 1f, 0.42f, 1.7f, 2.525f, -0.195f, 0.35f, 0.35f, 0.5f, -1.57f, -0.6f, 1.2f, 1.1f, 1.1f, 1.945f, -0.5f, 0.45f, 0.9f, 1.3f, -1.995f, -1.857f, 0.35f, 1.2f, 1.75f, 1.795f, -1.534f, 0.75f, 0.8f, 1f, 1.167f, -0.275f, 0.45f, 0.45f, 0.9f, -5.97f, -3.695f, 1.5f, 2.05f, 0.95f, -2.65f, -1.2f, 0.6f, 1.3f, 1.75f, -4.837f, -4.52f, 0.45f, 0.4f, 0.75f, -6.22f, -0.775f, 1f, 0.45f, 1.3f, -6.495f, -1.395f, 0.45f, 0.45f, 0.9f, 2.69f, -2.028f, 0.68f, 0.45f, 0.85f, 6.495f, -2.085f, 0.45f, 0.65f, 1.5f, 6.11f, -0.86f, 0.62f, 0.62f, 0.9f, 2.525f, -0.725f, 0.35f, 0.35f, 0.5f, 5.92f, -4.495f, 1.6f, 0.45f, 1.75f, 3.913f, -4.345f, 0.95f, 0.75f, 1f, 4.761f, -4.42f, 0.6f, 0.6f, 0.9f });
            byModel["Supermarket"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.SalesRoom, -13.75f, -2.9f, 13.75f, 6.75f, 0f, 7f, 4f, 180f, false, new Vector3(-13.07f, 0f, -2.29f)),
                    new HousePlan.Room(RoomKind.Storeroom, -13.75f, -6.75f, -4.6f, -3.02f, -7f, -2.96f, 1.6f, 180f, false, new Vector3(-13.14f, 90f, -5.596f)),
                    new HousePlan.Room(RoomKind.Office, -4.48f, -6.75f, 0.2f, -3.02f, -2.2f, -2.96f, 1.4f, 180f, false, new Vector3(-0.48f, 0f, -6.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, 0.32f, -6.75f, 3.4f, -3.02f, 1.8f, -2.96f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 3.52f, -6.75f, 13.75f, -3.02f, 7f, -2.96f, 1.6f, 180f, false, new Vector3(4.2f, 0f, -6.14f)),
                },
                new[] { -10.775f, -2.96f, 5.95f, 0.12f, 2.4f, -4.55f, -2.96f, 3.3f, 0.12f, 2.4f, -0.2f, -2.96f, 2.6f, 0.12f, 2.4f, 4.35f, -2.96f, 3.7f, 0.12f, 2.4f, 10.775f, -2.96f, 5.95f, 0.12f, 2.4f, -4.54f, -4.855f, 0.12f, 3.79f, 2.4f, 0.26f, -4.855f, 0.12f, 3.79f, 2.4f, 3.46f, -4.855f, 0.12f, 3.79f, 2.4f, -9f, 1f, 0.9f, 5f, 1.8f, -4.5f, 1f, 0.9f, 5f, 1.8f, 4.5f, 1f, 0.9f, 5f, 1.8f, 9f, 1f, 0.9f, 5f, 1.8f, -6f, 5.6f, 2.4f, 0.8f, 0.9f, 6f, 5.6f, 2.4f, 0.8f, 0.9f, 13.495f, -2.07f, 0.45f, 1.6f, 1.75f, 13.495f, 5.92f, 0.45f, 1.6f, 1.75f, -13.02f, 6.37f, 1.4f, 0.7f, 1.75f, 12.619f, -2.645f, 1f, 0.45f, 1.75f, 12.342f, 6.345f, 0.95f, 0.75f, 1f, -13.495f, 5.733f, 0.45f, 0.45f, 0.9f, -12.92f, -6.495f, 1.6f, 0.45f, 1.75f, -13.345f, -3.525f, 0.75f, 0.95f, 1f, -4.93f, -3.503f, 0.6f, 0.6f, 0.9f, -5.13f, -6.495f, 1f, 0.45f, 1.75f, -4.93f, -5.654f, 0.6f, 0.9f, 0.55f, -0.43f, -3.6f, 1.2f, 1.1f, 1.1f, -4f, -3.275f, 0.9f, 0.45f, 1.3f, -3.85f, -6.545f, 1.2f, 0.35f, 1.75f, -4.075f, -5.716f, 0.75f, 0.8f, 1f, -4.225f, -4.042f, 0.45f, 0.45f, 0.9f, 3.03f, -6.342f, 0.68f, 0.45f, 0.85f, 0.575f, -6.395f, 0.45f, 0.65f, 1.5f, 3.195f, -3.225f, 0.35f, 0.35f, 0.5f, 13.37f, -3.75f, 0.7f, 1.4f, 1.75f, 13.37f, -6.02f, 0.7f, 1.4f, 1.75f, 3.925f, -3.676f, 0.75f, 0.95f, 1f, 4.932f, -3.425f, 0.95f, 0.75f, 1f, 12.468f, -3.275f, 1f, 0.45f, 1.75f });
            byModel["School"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Hall, -2.6f, -0.4f, 2.6f, 4.25f, 0f, 4.5f, 4f, 180f),
                    new HousePlan.Room(RoomKind.Classroom, -10.75f, -1.64f, -2.72f, 4.25f, -2.66f, 1.2f, 1.6f, 270f, false, new Vector3(-10.14f, 90f, 3.419f)),
                    new HousePlan.Room(RoomKind.Classroom, 2.72f, -1.64f, 10.75f, 4.25f, 2.66f, 1.2f, 1.6f, 90f, false, new Vector3(10.14f, 270f, -0.96f)),
                    new HousePlan.Room(RoomKind.Bathroom, -2.6f, -4.25f, 2.6f, -0.52f, 0f, -0.46f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Office, -10.75f, -4.25f, -2.72f, -1.76f, -4.2f, -1.7f, 1.4f, 180f, true, new Vector3(-3.33f, 270f, -3.57f)),
                    new HousePlan.Room(RoomKind.Storeroom, 2.72f, -4.25f, 10.75f, -1.76f, 4.2f, -1.7f, 1.4f, 180f, false, new Vector3(10.14f, 270f, -2.44f)),
                },
                new[] { -2.66f, -1.925f, 0.12f, 4.65f, 2.4f, -2.66f, 3.125f, 0.12f, 2.25f, 2.4f, 2.66f, -1.925f, 0.12f, 4.65f, 2.4f, 2.66f, 3.125f, 0.12f, 2.25f, 2.4f, -1.68f, -0.46f, 1.96f, 0.12f, 2.4f, 1.68f, -0.46f, 1.96f, 0.12f, 2.4f, -7.825f, -1.7f, 5.85f, 0.12f, 2.4f, -3.08f, -1.7f, 0.84f, 0.12f, 2.4f, 3.08f, -1.7f, 0.84f, 0.12f, 2.4f, 7.825f, -1.7f, 5.85f, 0.12f, 2.4f, 2.41f, 3.82f, 0.32f, 0.8f, 1.7f, -2.395f, 3.82f, 0.35f, 0.8f, 0.45f, 2.345f, -0.145f, 0.45f, 0.45f, 0.9f, -8.7f, 0.3f, 1.2f, 0.6f, 0.75f, -8.7f, 2.1f, 1.2f, 0.6f, 0.75f, -5.7f, 0.3f, 1.2f, 0.6f, 0.75f, -5.7f, 2.1f, 1.2f, 0.6f, 0.75f, -10.2f, 1f, 0.8f, 1.6f, 0.8f, 5.7f, 0.3f, 1.2f, 0.6f, 0.75f, 5.7f, 2.1f, 1.2f, 0.6f, 0.75f, 8.7f, 0.3f, 1.2f, 0.6f, 0.75f, 8.7f, 2.1f, 1.2f, 0.6f, 0.75f, 10.2f, 1f, 0.8f, 1.6f, 0.8f, -2.194f, -0.89f, 0.45f, 0.68f, 0.85f, 2.345f, -3.895f, 0.45f, 0.65f, 1.5f, -2.395f, -4.045f, 0.35f, 0.35f, 0.5f, -10.12f, -2.34f, 1.2f, 1.1f, 1.1f, -10.495f, -3.464f, 0.45f, 0.9f, 1.3f, -9.217f, -4.045f, 1.2f, 0.35f, 1.75f, -3.125f, -2.353f, 0.75f, 0.8f, 1f, -8.089f, -3.995f, 0.45f, 0.45f, 0.9f, 9.92f, -3.995f, 1.6f, 0.45f, 1.75f, 3.378f, -3.845f, 0.95f, 0.75f, 1f, 3.05f, -2.09f, 0.6f, 0.6f, 0.9f, 2.975f, -2.926f, 0.45f, 1f, 1.75f, 4.403f, -3.92f, 0.9f, 0.6f, 0.55f });
            byModel["Gym"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Gym, -6.75f, -4.25f, 3.2f, 4.25f, 0f, 4.5f, 4f, 180f, false, new Vector3(2.59f, 270f, 3.57f)),
                    new HousePlan.Room(RoomKind.Storeroom, 3.32f, 0.1f, 6.75f, 4.25f, 3.26f, 1.6f, 1.4f, 90f, true, new Vector3(3.93f, 90f, 3.57f)),
                    new HousePlan.Room(RoomKind.Storeroom, 3.32f, -4.25f, 6.75f, -0.02f, 3.26f, -1.8f, 1.4f, 90f, false, new Vector3(6.14f, 270f, -3.419f)),
                },
                new[] { 3.26f, -3.375f, 0.12f, 1.75f, 2.4f, 3.26f, -0.1f, 0.12f, 2f, 2.4f, 3.26f, 3.275f, 0.12f, 1.95f, 2.4f, 5.005f, 0.04f, 3.49f, 0.12f, 2.4f, -3.9f, 3.9f, 3f, 0.4f, 0.45f, 5.82f, 0.355f, 1.8f, 0.45f, 1.75f, 6.52f, 3.42f, 0.4f, 1.6f, 0.45f, 6.495f, 1.641f, 0.45f, 1.8f, 1.75f, 5.941f, 4.045f, 0.35f, 0.35f, 0.5f, 3.575f, -3.42f, 0.45f, 1.6f, 1.75f, 3.825f, -0.425f, 0.95f, 0.75f, 1f, 6.42f, -0.35f, 0.6f, 0.6f, 0.9f, 5.588f, -0.275f, 1f, 0.45f, 1.75f, 6.42f, -1.279f, 0.6f, 0.9f, 0.55f });
            byModel["Pub"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.Bar, -4.75f, -1.34f, 4.75f, 3.75f, 0f, 4f, 2f, 180f, false, new Vector3(4.14f, 270f, -0.505f)),
                    new HousePlan.Room(RoomKind.Kitchen, -4.75f, -3.75f, -0.7f, -1.46f, -2.9f, -1.4f, 1.4f, 180f, false, new Vector3(-1.31f, 270f, -2.14f)),
                    new HousePlan.Room(RoomKind.Bathroom, -0.58f, -3.75f, 1.7f, -1.46f, 0.8f, -1.4f, 1.4f, 180f),
                    new HousePlan.Room(RoomKind.Storeroom, 1.82f, -3.75f, 4.75f, -1.46f, 2.6f, -1.4f, 1.4f, 180f, true, new Vector3(4.14f, 270f, -2.14f)),
                },
                new[] { -4.175f, -1.4f, 1.15f, 0.12f, 2.4f, -1.05f, -1.4f, 2.3f, 0.12f, 2.4f, 1.7f, -1.4f, 0.4f, 0.12f, 2.4f, 4.025f, -1.4f, 1.45f, 0.12f, 2.4f, -0.64f, -2.575f, 0.12f, 2.35f, 2.4f, 1.76f, -2.575f, 0.12f, 2.35f, 2.4f, -1.5f, 0.5f, 3f, 0.7f, 1.05f, 3.97f, 2.97f, 1.5f, 1.5f, 0.75f, -3.97f, 2.97f, 1.5f, 1.5f, 0.75f, -4.27f, -0.66f, 0.9f, 1.3f, 0.75f, 4.42f, 1.129f, 0.6f, 0.6f, 0.9f, -3.82f, -3.395f, 1.8f, 0.65f, 0.95f, -4.38f, -2.146f, 0.68f, 0.7f, 1.75f, -1.38f, -3.27f, 1.3f, 0.9f, 0.75f, -3.787f, -1.665f, 0.35f, 0.35f, 0.5f, 1.123f, -3.38f, 0.45f, 0.68f, 0.85f, 0.089f, -3.495f, 0.65f, 0.45f, 1.5f, -0.375f, -1.665f, 0.35f, 0.35f, 0.5f, 4.22f, -3.495f, 1f, 0.45f, 1.75f, 2.301f, -3.42f, 0.6f, 0.6f, 0.9f, 3.125f, -3.345f, 0.95f, 0.75f, 1f });
            byModel["Bakery"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.SalesRoom, -3.75f, 0.1f, 3.75f, 3.25f, 0f, 3.5f, 1.8f, 180f, false, new Vector3(-3.14f, 90f, 2.57f)),
                    new HousePlan.Room(RoomKind.Workshop, -3.75f, -3.25f, 1.3f, -0.02f, 0.3f, 0.04f, 1.4f, 180f, false, new Vector3(-3.14f, 90f, -2.258f)),
                    new HousePlan.Room(RoomKind.Storeroom, 1.42f, -3.25f, 3.75f, -0.02f, 2.6f, 0.04f, 1.4f, 180f, true, new Vector3(2.262f, 0f, -2.64f)),
                },
                new[] { -2.075f, 0.04f, 3.35f, 0.12f, 2.4f, 1.45f, 0.04f, 0.9f, 0.12f, 2.4f, 3.525f, 0.04f, 0.45f, 0.12f, 2.4f, 1.36f, -1.605f, 0.12f, 3.29f, 2.4f, -2.3f, 0.95f, 2.2f, 0.7f, 1f, -3.32f, -0.75f, 0.8f, 1.4f, 1.5f, 0.96f, -2.22f, 0.62f, 2f, 1.1f, -0.3f, -2.995f, 1.6f, 0.45f, 1.75f, -2.361f, -0.35f, 0.9f, 0.6f, 0.55f, -2.058f, -2.92f, 0.9f, 0.6f, 0.55f, 3.495f, -2.42f, 0.45f, 1.6f, 1.75f, 1.675f, -0.55f, 0.45f, 1f, 1.75f });
            byModel["GasStation"] = new HousePlan(
                new[]
                {
                    new HousePlan.Room(RoomKind.SalesRoom, -5.75f, -2.4f, 0.75f, 0.75f, -2.5f, 1f, 2f, 180f, false, new Vector3(-0.837f, 180f, 0.14f)),
                    new HousePlan.Room(RoomKind.Office, -5.75f, -4.75f, -2f, -2.52f, -3.4f, -2.46f, 1.4f, 180f, true, new Vector3(-5.14f, 90f, -3.374f)),
                    new HousePlan.Room(RoomKind.Bathroom, -1.88f, -4.75f, 0.75f, -2.52f, -0.6f, -2.46f, 1.4f, 180f),
                },
                new[] { -4.925f, -2.46f, 1.65f, 0.12f, 2.4f, -2f, -2.46f, 1.4f, 0.12f, 2.4f, 0.425f, -2.46f, 0.65f, 0.12f, 2.4f, -1.94f, -3.605f, 0.12f, 2.29f, 2.4f, 0.495f, -0.08f, 0.45f, 1.6f, 1.75f, -5.495f, -1.57f, 0.45f, 1.6f, 1.75f, -5.37f, 0.02f, 0.7f, 1.4f, 1.75f, 0.495f, -1.709f, 0.45f, 1f, 1.75f, -4.635f, -1.995f, 0.95f, 0.75f, 1f, -4.727f, 0.495f, 0.45f, 0.45f, 0.9f, -2.63f, -4.17f, 1.2f, 1.1f, 1.1f, -5.27f, -4.495f, 0.9f, 0.45f, 1.3f, -4.031f, -4.545f, 1.2f, 0.35f, 1.75f, -2.255f, -3.088f, 0.45f, 0.45f, 0.9f, 0.38f, -4.339f, 0.68f, 0.45f, 0.85f, -1.625f, -2.875f, 0.45f, 0.65f, 1.5f, 0.545f, -2.877f, 0.35f, 0.35f, 0.5f });
        }
    }
}
