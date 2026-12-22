using UnityEngine;

namespace Dustline.Raid
{
    public enum ForestZone { Trailhead, WinterMarket, Sawmill, FrozenLake, HuntersCamp, GondolaStation, DeepWood, WolfDen, Lodge }

    // The numbers of Blackpine Forest that the layout, the mechanics, the boss and the models share (contract, see
    // docs/superpowers/specs/2026-12-22-blackpine-forest-design.md). Everything else about the map is in ForestLayout.
    // Meters, centered on (0, 0), +z is north, the camera looks from (-x, -z).
    public static class ForestPlan
    {
        public const string MapId = "forest";
        public const string SceneName = "Raid_Forest";
        public const float Half = 88f;

        // The frozen lake: an ellipse. Outside LakeSafe (share of the radius) the ice always holds, inside it can break.
        public static readonly Vector2 LakeCenter = new Vector2(-42f, 20f);
        public static readonly Vector2 LakeRadius = new Vector2(30f, 22f);
        public const float LakeSafe = 0.82f;

        // The toboggan run, one way from the lodge road down to the winter market. Kept free of anything solid.
        public static readonly Vector2[] SledRun =
        {
            new Vector2(30f, 64f), new Vector2(18f, 56f), new Vector2(12f, 44f), new Vector2(2f, 34f), new Vector2(-6f, 22f), new Vector2(-4f, 8f),
            new Vector2(4f, -4f), new Vector2(4f, -18f), new Vector2(0f, -30f)
        };
        public const float SledWidth = 4f;

        // The big tree in the middle of the winter market.
        public static readonly Vector3 MarketTree = new Vector3(0f, 0f, -48f);
        // where the cabin of the gondola stands with its door open; the cable leaves the map to the east
        public static readonly Vector3 GondolaStop = new Vector3(72f, 0f, -4f);

        // The clearing of the hunting lodge, the arena of the Poacher.
        public static readonly Vector3 BossHome = new Vector3(56f, 0f, 58f);
        public const float ArenaRadius = 20f;
        public const float BossLeash = 32f;

        // 0 in the middle of the lake, 1 on the shore
        public static float LakeShare(float x, float z)
        {
            float dx = (x - LakeCenter.x) / LakeRadius.x, dz = (z - LakeCenter.y) / LakeRadius.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static bool OnLake(float x, float z) => LakeShare(x, z) < 1f;

        public static bool OnThinIce(float x, float z) => LakeShare(x, z) < LakeSafe;
    }
}
