using UnityEngine;

namespace Dustline.Raid
{
    public enum SignalZone { PassRoad, PilgrimCamp, ValleyStation, AntennaFarm, RadioMuseum, TruckPark, WestDish, TapeArchive, StaffVillage, RelayHall, WeatherGarden, BunkerDoor, ConcertHall, MirrorLake, Studio }

    // The numbers of Signal Mountain that the layout, the mechanics, the bosses and the models share (contract, see
    // docs/superpowers/specs/2026-12-25-signal-mountain-design.md). Meters, centered on (0, 0), +z is north, the camera
    // looks from (-x, -z). Five open levels of 4 m (Storeys), from the pass road in the south-west to the mast in the
    // north-east. Ground only rises towards +x and +z, so no cliff ever hides the player.
    public static class SignalPlan
    {
        public const string MapId = "signal";
        public const string SceneName = "Raid_Signal";
        public const float Half = 120f;
        public const int Levels = 5;

        // A round piece of level ground that belongs to one place.
        public readonly struct Place
        {
            public readonly SignalZone Zone;
            public readonly Vector2 Center;
            public readonly float Radius;
            public readonly int Level;

            public Place(SignalZone zone, float x, float z, float radius, int level)
            {
                Zone = zone;
                Center = new Vector2(x, z);
                Radius = radius;
                Level = level;
            }

            public Vector3 Ground => new Vector3(Center.x, Level * World.Storeys.Height, Center.y);
        }

        // A walkable slope of one level over Length. It runs along +z (or +x) from From on, Across is its middle on the
        // other axis. Level is the one at its foot.
        public readonly struct Ramp
        {
            public const float Length = 16f;

            public readonly string Id;
            public readonly bool AlongX;
            public readonly float Across, From, Width;
            public readonly int Level;

            public Ramp(string id, bool alongX, float across, float from, float width, int level)
            {
                Id = id;
                AlongX = alongX;
                Across = across;
                From = from;
                Width = width;
                Level = level;
            }

            // The middle of the slope, meters from its foot (below 0 before it, above Length behind it).
            public Vector3 At(float along) => new Vector3(AlongX ? From + along : Across,
                (Level + Mathf.Clamp01(along / Length)) * World.Storeys.Height, AlongX ? Across : From + along);
        }

        // The cliffs. Edge k is where level k + 1 begins: everything north and east of it. From the west to the east every
        // edge only runs southwards, that is what keeps the high ground behind the player.
        public static readonly Vector2[][] Edges =
        {
            new[] { new Vector2(-120f, -22f), new Vector2(-90f, -28f), new Vector2(-72f, -44f), new Vector2(-56f, -66f), new Vector2(-40f, -72f), new Vector2(-20f, -84f), new Vector2(0f, -104f), new Vector2(6f, -120f) },
            new[] { new Vector2(-120f, 42f), new Vector2(-84f, 38f), new Vector2(-64f, 30f), new Vector2(-46f, 2f), new Vector2(-22f, -6f), new Vector2(4f, -16f), new Vector2(18f, -38f), new Vector2(44f, -48f), new Vector2(58f, -70f), new Vector2(68f, -112f), new Vector2(72f, -120f) },
            new[] { new Vector2(-52f, 120f), new Vector2(-42f, 96f), new Vector2(-28f, 90f), new Vector2(-8f, 78f), new Vector2(4f, 44f), new Vector2(22f, 38f), new Vector2(50f, 37.5f), new Vector2(54f, 0f), new Vector2(60f, -8f), new Vector2(84f, -18f), new Vector2(100f, -40f), new Vector2(120f, -44f) },
            new[] { new Vector2(30f, 120f), new Vector2(40f, 96f), new Vector2(50f, 72f), new Vector2(58f, 56f), new Vector2(76f, 50f), new Vector2(96f, 40f), new Vector2(120f, 36f) }
        };

        public static readonly Place[] Places =
        {
            new Place(SignalZone.PassRoad, -100f, -100f, 12f, 0),
            new Place(SignalZone.PilgrimCamp, -98f, -55f, 14f, 0),
            new Place(SignalZone.ValleyStation, -60f, -97f, 15f, 0),
            new Place(SignalZone.AntennaFarm, -90f, -2f, 19f, 1),
            new Place(SignalZone.RadioMuseum, -38f, -50f, 13f, 1),
            new Place(SignalZone.TruckPark, 22f, -98f, 14f, 1),
            new Place(SignalZone.WestDish, -82f, 80f, 24f, 2),
            new Place(SignalZone.TapeArchive, -40f, 70f, 13f, 2),
            new Place(SignalZone.StaffVillage, -20f, 26f, 21f, 2),
            new Place(SignalZone.RelayHall, 40f, -16f, 19f, 2),
            new Place(SignalZone.WeatherGarden, 93f, -88f, 22f, 2),
            new Place(SignalZone.BunkerDoor, -14f, 106f, 12f, 3),
            new Place(SignalZone.ConcertHall, 25f, 62f, 17f, 3),
            new Place(SignalZone.MirrorLake, 74f, 14f, 15f, 3),
            new Place(SignalZone.Studio, 86f, 87f, 25f, 4),
        };

        // At least three ways up to every level.
        public static readonly Ramp[] Ramps =
        {
            new Ramp("foot_west", false, -106f, -39f, 9f, 0),
            new Ramp("foot_road", false, -76f, -52f, 8f, 0),
            new Ramp("foot_east", false, -12f, -105f, 6f, 0),
            new Ramp("farm_dish", false, -106f, 25f, 7f, 1),
            new Ramp("museum_village", false, -32f, -17f, 9f, 1),
            new Ramp("park_relay", false, 32f, -58f, 7f, 1),
            new Ramp("park_garden", true, -100f, 50f, 7f, 1),
            new Ramp("archive_bunker", false, -18f, 70f, 6f, 2),
            new Ramp("village_hall", false, 14f, 26f, 8f, 2),
            new Ramp("relay_lake", false, 66f, -24f, 8f, 2),
            new Ramp("garden_lake", false, 108f, -57f, 6f, 2),
            new Ramp("hall_mast", false, 40f, 88f, 6f, 3),
            new Ramp("lake_mast", false, 70f, 38f, 9f, 3),
            new Ramp("goat_mast", false, 106f, 23f, 6f, 3),
        };

        public static readonly SignalZone[] Transmitters = { SignalZone.WestDish, SignalZone.WeatherGarden, SignalZone.RelayHall };

        public static Place Of(SignalZone zone) => System.Array.Find(Places, p => p.Zone == zone);

        // The z where the edge runs at this x: infinite west of it, minus infinite east of it.
        public static float EdgeAt(int edge, float x)
        {
            Vector2[] line = Edges[edge];
            if (x < line[0].x)
                return float.PositiveInfinity;
            for (int i = 1; i < line.Length; i++)
                if (x <= line[i].x)
                    return Mathf.Lerp(line[i - 1].y, line[i].y, Mathf.InverseLerp(line[i - 1].x, line[i].x, x));
            return float.NegativeInfinity;
        }

        // 0 to 4, without the ramps
        public static int LevelAt(float x, float z)
        {
            int level = 0;
            for (int i = 0; i < Edges.Length; i++)
                if (z >= EdgeAt(i, x))
                    level++;
            return level;
        }

        // The height of the ground, ramps included.
        public static float GroundAt(float x, float z)
        {
            foreach (Ramp r in Ramps)
            {
                float along = (r.AlongX ? x : z) - r.From, across = (r.AlongX ? z : x) - r.Across;
                if (Mathf.Abs(across) <= r.Width * 0.5f && along >= 0f && along <= Ramp.Length)
                    return (r.Level + along / Ramp.Length) * World.Storeys.Height;
            }

            return LevelAt(x, z) * World.Storeys.Height;
        }
    }
}
