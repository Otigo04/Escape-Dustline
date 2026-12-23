using UnityEngine;

namespace Dustline.Raid
{
    public enum HarborZone { StiltVillage, Lighthouse, FishMarket, AnchorStreet, Aquarium, Boxtown, Basin, Barge, Freighter, Shipyard, CuttersBeach, FishFactory, Jungle, BossGrove }

    // The numbers of Rust Harbor that the layout, the mechanics, the events and the models share (contract, see
    // docs/superpowers/specs/2026-12-23-rust-harbor-design.md). Everything else about the map is in HarborLayout.
    // Meters, centered on (0, 0), +x is east, +z is north, the camera looks from (-x, -z). The land is a U around the harbor
    // basin, open to the sea in the west. All ground lies at 0, the water at WaterY. Only the freighter, the lighthouse and
    // Boxtown have storeys (0, 4, 8, World/Storeys).
    public static class HarborPlan
    {
        public const string MapId = "harbor";
        public const string SceneName = "Raid_Harbor";
        public const float HalfX = 115f, HalfZ = 95f;
        public const float WaterY = -1.1f;

        // Nobody walks on water. The boat drives in BoatWater, minus what floats there (BoatObstacles).
        public static readonly Rect Basin = Rect.MinMaxRect(-62f, -32f, 24f, 14f);
        public static readonly Rect Mouth = Rect.MinMaxRect(-HalfX, -44f, -62f, 14f);
        public static readonly Rect[] BoatWater = { Basin, Mouth };
        // shallow water under the stilt village, too shallow for the boat
        public static readonly Rect Lagoon = Rect.MinMaxRect(-HalfX, 24f, -66f, HalfZ);

        // The freighter MS Halden lies along the south quay, bow to the west. Hold at 0, deck at 4, bridge at 8.
        public static readonly Rect Freighter = Rect.MinMaxRect(-46f, -32f, 22f, -18f);
        // doors in her side towards the quay (z = -32), x of the middle, 3 m wide
        public static readonly float[] FreighterDoors = { -34f, -8f, 14f };
        // The floating casino in the middle of the basin, only the boat gets there. Deck at 0.
        public static readonly Rect Barge = Rect.MinMaxRect(-40f, -7f, -14f, 5f);
        public static readonly Rect[] BoatObstacles = { Freighter, Barge };

        // Where the boat may land. Water: where it floats. Land: where whoever gets out stands.
        public readonly struct Landing
        {
            public readonly string Id;
            public readonly Vector3 Water, Land;

            public Landing(string id, Vector3 water, Vector3 land)
            {
                Id = id;
                Water = water;
                Land = land;
            }
        }

        public static readonly Landing[] Landings =
        {
            new Landing("market", new Vector3(-44f, 0f, 11.4f), new Vector3(-44f, 0f, 16f)),
            new Landing("steps", new Vector3(21.4f, 0f, 2f), new Vector3(26f, 0f, 2f)),
            new Landing("mole", new Vector3(-84f, 0f, 11.4f), new Vector3(-84f, 0f, 16f)),
            new Landing("beach", new Vector3(-82f, 0f, -41.4f), new Vector3(-82f, 0f, -46f)),
            new Landing("south", new Vector3(-54f, 0f, -29.4f), new Vector3(-54f, 0f, -34f)),
            new Landing("barge", new Vector3(-20f, 0f, 7.6f), new Vector3(-20f, 0f, 3f)),
        };
        // the boats lie here when the raid starts, by the id of a landing
        public static readonly string[] BoatsAt = { "steps", "beach" };

        // The mole with the lighthouse at its end: ground, watch room, lamp.
        public static readonly Rect Mole = Rect.MinMaxRect(-112f, 14f, -66f, 24f);
        public static readonly Vector3 LighthouseAt = new Vector3(-103f, 0f, 19f);
        public const float LighthouseRadius = 6f;
        // where the lamp is lit, on the upper floor: the pilot boat (exit pilot_boat) sees it and comes
        public static readonly Vector3 LampSwitch = new Vector3(-103f, 8f, 16f);

        public static readonly Rect StiltVillage = Rect.MinMaxRect(-112f, 32f, -66f, 93f);
        public static readonly Rect FishMarket = Rect.MinMaxRect(-64f, 28f, -22f, 64f);
        public static readonly Rect AnchorStreet = Rect.MinMaxRect(-18f, 30f, 34f, 93f);
        public static readonly Rect Aquarium = Rect.MinMaxRect(48f, 52f, 82f, 82f);
        public static readonly Rect Boxtown = Rect.MinMaxRect(38f, 2f, 88f, 42f);
        public static readonly Rect Shipyard = Rect.MinMaxRect(-56f, -92f, -8f, -46f);
        public static readonly Rect CuttersBeach = Rect.MinMaxRect(-112f, -93f, -60f, -46f);
        public static readonly Rect FishFactory = Rect.MinMaxRect(-2f, -90f, 26f, -52f);
        public static readonly Rect Jungle = Rect.MinMaxRect(30f, -93f, 113f, -20f);

        // The great tank of the aquarium: shot open, its water sweeps the hall towards the doors.
        public static readonly Rect GreatTank = Rect.MinMaxRect(58f, 74f, 72f, 80f);
        public static readonly Rect TankFlood = Rect.MinMaxRect(52f, 54f, 78f, 74f);

        // Guns the player can man, yaw: where the barrel points. Harpoons go through everybody in a line, the water cannons
        // push people off their feet and off the quay.
        public static readonly (Vector3 at, float yaw)[] Harpoons = { (new Vector3(-43f, 4f, -25f), 180f), (new Vector3(-72f, 0f, 19f), 90f), (new Vector3(28f, 0f, -14f), 90f) };
        public static readonly (Vector3 at, float yaw)[] WaterCannons = { (new Vector3(-2f, 4f, -30f), 180f), (new Vector3(-24f, 0f, 24f), 180f) };
        // Nets full of fish on a hook: shoot the rope and they come down on whoever stands below.
        public static readonly Vector3[] FishNets = { new Vector3(-50f, 0f, 22f), new Vector3(-34f, 0f, 44f), new Vector3(8f, 0f, -42f), new Vector3(-30f, 0f, -38f) };

        // The grove of The Dschungelmungel: round and flat. Nothing of the other packages reaches into it. The hull of the
        // banana steamer stands behind it, out of reach.
        public static readonly Vector3 BossHome = new Vector3(80f, 0f, -58f);
        public const float ArenaRadius = 21f, BossLeash = 28f;
        public static readonly Rect SteamerHull = Rect.MinMaxRect(103f, -90f, 115f, -26f);
        // Old Gertrude, the plant that eats everything that comes too close, at the east edge of the arena
        public static readonly Vector3 GertrudeAt = new Vector3(97.5f, 0f, -52f);
        // what he swings between, over the edge of the arena, lianas hang down here
        public static readonly Vector3[] LianaPosts = { new Vector3(64f, 0f, -42f), new Vector3(96f, 0f, -42f), new Vector3(96f, 0f, -74f), new Vector3(64f, 0f, -74f) };

        public static bool InMap(float x, float z) => Mathf.Abs(x) <= HalfX && Mathf.Abs(z) <= HalfZ;

        public static bool InArena(Vector3 point) =>
            new Vector2(point.x - BossHome.x, point.z - BossHome.z).sqrMagnitude <= ArenaRadius * ArenaRadius;

        // Room for a boat whose middle is at this point, with this much water around it.
        public static bool IsBoatWater(float x, float z, float margin)
        {
            var p = new Vector2(x, z);
            foreach (Rect r in BoatObstacles)
                if (Grow(r, margin).Contains(p))
                    return false;
            // basin and mouth are one water: at the line between them neither has an edge
            if (x < -HalfX + margin)
                return false;
            float north = Basin.yMax - margin;
            if (x >= Mouth.xMax + margin)
                return x <= Basin.xMax - margin && z >= Basin.yMin + margin && z <= north;
            if (x >= Mouth.xMax - margin)
                return z >= Basin.yMin + margin && z <= north;
            return z >= Mouth.yMin + margin && z <= north;
        }

        static Rect Grow(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);
    }
}
