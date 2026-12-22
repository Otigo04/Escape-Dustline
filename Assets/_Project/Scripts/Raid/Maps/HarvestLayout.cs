using UnityEngine;

namespace Dustline.Raid
{
    public enum HarvestZone { Roadside, Homestead, GoldenSea, PivotField, CornMaze, Graveyard, Airstrip, Cathedral, ThreshingFloor }

    public enum Crop { Wheat, Corn, Sunflower }

    // Everything fixed about Harvest Fields, as plain data: 168 x 168 m, centered on (0, 0). Design and zone table:
    // docs/superpowers/specs/2026-12-22-harvest-fields-design.md. Built by Dustline > Build Harvest Fields.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarvestLayout
    {
        public const string MapId = "fields";
        public const float Half = 84f;
        public const float BossLeash = 30f;
        public static readonly Vector3 PlayerStart = new Vector3(-72f, 0f, -70f);
        public static readonly Vector3 BossHome = new Vector3(58f, 0f, 58f);
        public static readonly Vector3 PivotCenter = new Vector3(46f, 0f, -46f);
        public static readonly Vector3 CropCircle = new Vector3(0f, 0f, 8f);

        // A field of living crop: a rectangle, or a ring when Outer > 0 (Inner = the bare middle).
        public readonly struct Field
        {
            public readonly string Id;
            public readonly Crop Crop;
            public readonly Rect Area;
            public readonly Vector2 Center;
            public readonly float Inner, Outer;

            public Field(string id, Crop crop, float xMin, float zMin, float width, float depth)
            {
                Id = id;
                Crop = crop;
                Area = new Rect(xMin, zMin, width, depth);
                Center = Area.center;
                Inner = Outer = 0f;
            }

            public Field(string id, Crop crop, Vector2 center, float inner, float outer)
            {
                Id = id;
                Crop = crop;
                Center = center;
                Inner = inner;
                Outer = outer;
                Area = new Rect(center.x - outer, center.y - outer, outer * 2f, outer * 2f);
            }

            public bool Contains(float x, float z)
            {
                if (Outer <= 0f)
                    return Area.Contains(new Vector2(x, z));
                float d = (new Vector2(x, z) - Center).magnitude;
                return d >= Inner && d <= Outer;
            }
        }

        public static readonly Field[] Fields =
        {
            new Field("golden_sea", Crop.Wheat, -32f, -22f, 64f, 56f),
            new Field("pivot", Crop.Corn, new Vector2(46f, -46f), 4f, 24f),
            new Field("sunflowers", Crop.Sunflower, -78f, 73f, 48f, 9f),
            new Field("reaper_ring", Crop.Wheat, new Vector2(58f, 58f), 13f, 24f),
        };

        // Bare lanes and spots inside the fields (paths, the crop circle): no crop grows here.
        public static bool IsBare(float x, float z) =>
            (new Vector2(x, z) - new Vector2(CropCircle.x, CropCircle.z)).sqrMagnitude < 25f;
    }
}
