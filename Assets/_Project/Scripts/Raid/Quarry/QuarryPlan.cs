using UnityEngine;

namespace Dustline.Raid
{
    public enum QuarryZone { WeighStation, TurquoiseLake, PitFloor, Garage, CrusherPlant, DrillField, StatueYard, CableStation, Canteen, Magazine }

    // The numbers of Kestrel Quarry that the layout, the mechanics, the boss and the models share (contract, see
    // docs/superpowers/specs/2026-12-23-kestrel-quarry-design.md). Everything else about the map is in QuarryLayout.
    // Meters, centered on (0, 0), +z is north, the camera looks from (-x, -z). Three open levels of 4 m (Storeys): the pit
    // floor at 0, the terrace at 4, the rim at 8. Ground only rises towards +x and +z, so no cliff ever hides the player.
    public static class QuarryPlan
    {
        public const string MapId = "quarry";
        public const string SceneName = "Raid_Quarry";
        public const float Half = 88f;

        // The terrace starts north of TerraceNorth and east of TerraceEast, the rim north of RimNorth and east of RimEast.
        // The eastern arm of both ends at SouthEnd: the crusher plant below it lies on the pit floor.
        public const float TerraceNorth = 20f, TerraceEast = 24f, RimNorth = 46f, RimEast = 50f, SouthEnd = -30f;

        // A walkable slope of 4 m over 16 m. From is the middle of the lower edge, To the middle of the upper one.
        public readonly struct Ramp
        {
            public readonly string Id;
            public readonly Vector3 From, To;
            public readonly float Width;
            // buried under rubble until its charge goes off
            public readonly bool Buried;

            public Ramp(string id, Vector3 from, Vector3 to, float width, bool buried)
            {
                Id = id;
                From = from;
                To = to;
                Width = width;
                Buried = buried;
            }
        }

        // The haul road is the one way up, and it runs the whole length of the terrace. The cuts are what the blasts open.
        public static readonly Ramp[] Ramps =
        {
            new Ramp("haul_low", new Vector3(-68f, 0f, 4f), new Vector3(-68f, 4f, 20f), 9f, false),
            new Ramp("haul_high", new Vector3(34f, 4f, -20f), new Vector3(50f, 8f, -20f), 9f, false),
            new Ramp("north_cut", new Vector3(-8f, 0f, 4f), new Vector3(-8f, 4f, 20f), 6f, true),
            new Ramp("east_cut", new Vector3(8f, 0f, -14f), new Vector3(24f, 4f, -14f), 6f, true),
            new Ramp("falcon_cut", new Vector3(-40f, 4f, 30f), new Vector3(-40f, 8f, 46f), 6f, true),
        };

        // A gorge in the northern cliff at the height of the terrace, open to the sky, closed by rubble until its blast.
        public static readonly Rect Vein = Rect.MinMaxRect(4f, 46f, 18f, 58f);

        // Turquoise water in the pit, an ellipse. Wading at the edge, nobody walks inside LakeDeep (share of the radius).
        public static readonly Vector2 LakeCenter = new Vector2(-46f, -28f);
        public static readonly Vector2 LakeRadius = new Vector2(24f, 16f);
        public const float LakeDeep = 0.86f;

        // The ropeway: hop on at the rim, hop off in the pit. The rider stands in the bucket at these points.
        public static readonly Vector3[] Ropeway =
        {
            new Vector3(-62f, 8f, 58f), new Vector3(-54f, 11.9f, 44f), new Vector3(-38f, 7.7f, 18f), new Vector3(-24f, 4f, -8f), new Vector3(-16f, 0f, -24f)
        };

        // The belt that feeds the crusher: whoever stands on it is carried from the first point into the jaws at the last.
        public static readonly Vector3 BeltFrom = new Vector3(30f, 0f, -56f), BeltTo = new Vector3(56f, 0f, -56f);
        public const float BeltWidth = 3f;

        // The great unfinished kestrel of stone on the terrace.
        public static readonly Vector3 Statue = new Vector3(38f, 4f, 8f);

        // The yard before the powder magazine, the arena of the Powderman, on the rim.
        public static readonly Vector3 BossHome = new Vector3(68f, 8f, 66f);
        public const float ArenaRadius = 17f;
        public const float BossLeash = 28f;

        // 0, 1 or 2 without ramps, the Vein counts as terrace
        public static int LevelAt(float x, float z)
        {
            if (Vein.Contains(new Vector2(x, z)))
                return 1;
            if (z >= RimNorth || x >= RimEast && z >= SouthEnd)
                return 2;
            return z >= TerraceNorth || x >= TerraceEast && z >= SouthEnd ? 1 : 0;
        }

        // The height of the ground, ramps included (those still buried too).
        public static float GroundAt(float x, float z)
        {
            foreach (Ramp r in Ramps)
            {
                bool alongX = Mathf.Abs(r.To.x - r.From.x) > 1f;
                float along = alongX ? x : z, across = alongX ? z - r.From.z : x - r.From.x;
                float from = alongX ? r.From.x : r.From.z, to = alongX ? r.To.x : r.To.z;
                if (Mathf.Abs(across) <= r.Width * 0.5f && along >= from && along <= to)
                    return Mathf.Lerp(r.From.y, r.To.y, Mathf.InverseLerp(from, to, along));
            }

            return LevelAt(x, z) * World.Storeys.Height;
        }

        // 0 in the middle of the lake, 1 on the shore
        public static float LakeShare(float x, float z)
        {
            float dx = (x - LakeCenter.x) / LakeRadius.x, dz = (z - LakeCenter.y) / LakeRadius.y;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
