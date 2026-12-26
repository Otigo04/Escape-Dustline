using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Radio: calls a supply plane. Pump: a drink. Music: draws the enemies around to it. Fire: warms, slowly and not for ever.
    public enum LifeThing { Radio, Pump, Music, Fire }

    // What MapLife brings to a raid: the things to use, the unasked supply drop and the animals. Same seed, same plan. The
    // first two maps get all of it on top of their two events, the others only a little on top of theirs.
    public sealed class LifePlan
    {
        public const float DropFrom = 0.35f, DropTo = 0.6f;
        public const float BirdsFrom = 45f, BirdsTo = 100f;

        // under the ground: no birds, and no plane can drop anything
        public static bool HasSky(string map) => map != "mine";
        public static bool HasBirds(string map) => HasSky(map);
        // never more legs than this on a map
        public const int MostWalkers = 8;
        // hens come in fours
        public const int HensPerSpot = 4;

        public LifeThing[] Things { get; private set; }
        // seconds on the raid clock, infinite: none
        public float DropAt { get; private set; }

        public static bool IsQuiet(string mapId) => mapId == "valeria" || mapId == "suburbs";

        public static LifePlan Roll(int seed, string mapId, float duration)
        {
            // not the numbers the directors of the maps draw from the same seed
            var random = new System.Random(seed ^ 0x51F3);
            var things = new List<LifeThing>();
            float drop = float.PositiveInfinity;
            bool dropToday = random.Next(2) == 0;
            float dropShare = Mathf.Lerp(DropFrom, DropTo, (float)random.NextDouble());
            if (IsQuiet(mapId))
            {
                things.AddRange(new[] { LifeThing.Radio, LifeThing.Pump, LifeThing.Music, LifeThing.Fire });
                if (dropToday)
                    drop = dropShare * duration;
            }
            else
            {
                things.AddRange(Fitting(mapId));
                while (things.Count > 2)
                    things.RemoveAt(random.Next(things.Count));
            }
            return new LifePlan { Things = things.ToArray(), DropAt = drop };
        }

        // What makes sense there: Harvest Fields has its own supply plane, in the winter forest every pump is frozen,
        // and no plane reaches the mine.
        public static LifeThing[] Fitting(string mapId)
        {
            switch (mapId)
            {
                case "fields": return new[] { LifeThing.Pump, LifeThing.Music, LifeThing.Fire };
                case "forest": return new[] { LifeThing.Radio, LifeThing.Music, LifeThing.Fire };
                case "mine": return new[] { LifeThing.Pump, LifeThing.Music, LifeThing.Fire };
                default: return new[] { LifeThing.Radio, LifeThing.Pump, LifeThing.Music, LifeThing.Fire };
            }
        }

        // The animals of the maps that have none in their scene: kind (WildLife) and number of spots.
        public static (string kind, int spots)[] Animals(string mapId)
        {
            switch (mapId)
            {
                case "fields": return new[] { ("Hen", 1), ("Cat", 1), ("Dog", 1) };
                case "industrial": return new[] { ("Rat", 3), ("Dog", 1), ("Pigeon", 2) };
                case "depot": return new[] { ("Rat", 2), ("Cat", 1), ("Dog", 1), ("Pigeon", 2) };
                case "quarry": return new[] { ("Dog", 1), ("Crow", 2) };
                case "oldtown": return new[] { ("Cat", 3), ("Rat", 1), ("Pigeon", 3) };
                case "checkpoint": return new[] { ("Dog", 2), ("Rat", 1), ("Crow", 2) };
                case "harbor": return new[] { ("Cat", 2), ("Rat", 2) };
                case "mine": return new[] { ("Rat", 3) };
                // Valeria and the Suburbs have theirs, the forest has the stag and the wolves
                default: return new (string, int)[0];
            }
        }

        // ---------- where something may stand ----------

        // By the plan of the map: off the roads, out of the houses and out of the way of everything that drives. What
        // else stands there only the scene knows (LifePlaces).
        public static bool Fits(string mapId, Vector2 p, float radius)
        {
            if (LockPlan.KeptForHut(mapId, p, radius))
                return false;
            var at = new Vector3(p.x, 0f, p.y);
            switch (mapId)
            {
                case "valeria": return ValeriaDressing.Fits(at, radius);
                case "suburbs": return SuburbsDressing.IsFree(at, radius);
                case "fields": return HarvestDressing.Fits(at, radius) && FromLine(p, HarvestLayout.Rails) > 3f + radius;
                case "depot": return DepotDressing.Fits(at, radius, false);
                case "forest": return ForestDressing.Fits(p, radius);
                case "quarry": return QuarryDressing.Stands(p, radius, 0f, 0.3f);
                case "oldtown":
                    return !OldTownLayout.Indoors(at) && Mathf.Abs(p.y - OldTownLayout.TramNorthZ) > 2.6f + radius && Mathf.Abs(p.y - OldTownLayout.TramSouthZ) > 2.6f + radius;
                case "checkpoint": return CheckpointPlan.InMap(p.x, p.y) && !CheckpointLayout.Indoors(at) && FromLine(p, CheckpointLayout.TankCourse) > CheckpointLayout.TankLane * 0.5f + 1f + radius;
                case "harbor": return HarborPlan.InMap(p.x, p.y) && !HarborLayout.Indoors(at) && !HarborLayout.IsWet(p) && !HarborLayout.OnWay(p, radius);
                case "mine": return MineDressing.Fits(p, radius);
                case "industrial": return OnIndustrialGround(p, radius);
                default: return false;
            }
        }

        static bool OnIndustrialGround(Vector2 p, float radius)
        {
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
                if (p.x > b.Footprint.xMin - radius && p.x < b.Footprint.xMax + radius && p.y > b.Footprint.yMin - radius && p.y < b.Footprint.yMax + radius)
                    return false;
            foreach (IndustrialLayout.Track track in IndustrialLayout.Tracks)
                if (Mathf.Abs(p.x - track.X) < 2.6f + radius && p.y > track.From - 4f && p.y < track.To + 4f)
                    return false;
            foreach (IndustrialLayout.Lane lane in IndustrialLayout.Lanes)
                if (FromLine(p, lane.Points) < lane.Width * 0.5f + radius)
                    return false;
            return true;
        }

        static float FromLine(Vector2 p, Vector2[] line)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < line.Length; i++)
                best = Mathf.Min(best, CheckpointLayout.SegmentDistance(p, line[i - 1], line[i]));
            return best;
        }

        static float FromLine(Vector2 p, Vector3[] line)
        {
            float best = float.PositiveInfinity;
            for (int i = 1; i < line.Length; i++)
                best = Mathf.Min(best, CheckpointLayout.SegmentDistance(p, new Vector2(line[i - 1].x, line[i - 1].z), new Vector2(line[i].x, line[i].z)));
            return best;
        }

        // Half the longer side of the map, for a try anywhere on it.
        public static float HalfOf(string mapId)
        {
            switch (mapId)
            {
                case "valeria": return ValeriaLayout.Half;
                case "suburbs": return SuburbsLayout.Half;
                case "fields": return HarvestLayout.Half;
                case "depot": return DepotLayout.Half;
                case "forest": return ForestLayout.Half;
                case "quarry": return QuarryLayout.Half;
                case "oldtown": return OldTownLayout.Half;
                case "checkpoint": return CheckpointPlan.HalfX;
                case "harbor": return HarborPlan.HalfX;
                case "mine": return MineLayout.Half;
                default: return IndustrialLayout.Half;
            }
        }

        // ---------- birds ----------

        // Place of bird i in the wedge behind the first one (right, behind).
        public static Vector2 InWedge(int i)
        {
            int row = (i + 1) / 2;
            return new Vector2((i % 2 == 0 ? 1f : -1f) * row * 1.25f, -row * 1.05f);
        }

        // Degrees of a wing: a few strokes, then it glides.
        public static float Flap(float time, int bird)
        {
            float beat = Mathf.Clamp01(Mathf.Sin(time * 0.9f + bird * 0.7f) * 2f + 0.9f);
            return 6f + Mathf.Sin(time * 9f + bird * 1.3f) * 32f * beat;
        }
    }
}
