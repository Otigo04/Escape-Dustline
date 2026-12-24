using System;
using UnityEngine;

namespace Dustline.Raid
{
    // The edge of each map that has no walls or fences of its own there (MapEdge). The Industrial Zone, the Old Town and
    // Checkpoint Zero are closed by what they are built of, the Quarry up to its two road gates.
    public static class MapEdges
    {
        public sealed class Course
        {
            public readonly string Scene;
            public readonly float HalfX, HalfZ;
            public readonly int Seed;
            public readonly Func<Vector2, MapEdge.Kind> KindAt;

            public Course(string scene, float halfX, float halfZ, int seed, Func<Vector2, MapEdge.Kind> kindAt)
            {
                Scene = scene;
                HalfX = halfX;
                HalfZ = halfZ;
                Seed = seed;
                KindAt = kindAt;
            }
        }

        // The walls of the tutorial. In the south-west corner stands the shut gate of the road.
        public const float TutorialHalf = 19.5f;

        public static readonly Course Tutorial = new Course(Core.SceneNames.RaidTutorial, TutorialHalf, TutorialHalf, 7, p => p.x + p.y < -34f ? MapEdge.Kind.Barrier : MapEdge.Kind.Bush);
        public static readonly Course Valeria = new Course(Core.SceneNames.Raid, ValeriaLayout.Half, ValeriaLayout.Half, 11, MapEdge.ByRoads(ValeriaLayout.Roads, MapEdge.Kind.Bush));
        public static readonly Course Suburbs = new Course(Core.SceneNames.RaidSuburbs, SuburbsLayout.Half, SuburbsLayout.Half, 13, MapEdge.ByRoads(SuburbsLayout.Roads, MapEdge.Kind.Bush));
        public static readonly Course Harvest = new Course(Core.SceneNames.RaidHarvest, HarvestLayout.Half, HarvestLayout.Half, 17, MapEdge.ByRoads(HarvestLayout.Roads, MapEdge.Kind.Bush, OnHarvestRails));
        public static readonly Course Depot = new Course(Core.SceneNames.RaidDepot, DepotLayout.Half, DepotLayout.Half, 19, MapEdge.ByRoads(DepotLayout.Roads, MapEdge.Kind.Bush, p => DepotLayout.ToTrack(p) < 1.7f));
        public static readonly Course Forest = new Course(Core.SceneNames.RaidForest, ForestLayout.Half, ForestLayout.Half, 23, MapEdge.ByRoads(ForestLayout.Roads, MapEdge.Kind.Bush,
            p => ForestLayout.Brook.DistanceTo(p) < ForestLayout.Brook.HalfWidth));
        public static readonly Course Harbor = new Course(Core.SceneNames.RaidHarbor, HarborLayout.HalfX, HarborLayout.HalfZ, 29, AtHarbor);

        public static readonly Course Quarry = new Course(Core.SceneNames.RaidQuarry, QuarryLayout.Half, QuarryLayout.Half, 31, AtQuarry);

        public static readonly Course[] All = { Tutorial, Valeria, Suburbs, Harvest, Depot, Forest, Harbor, Quarry };

        static bool OnHarvestRails(Vector2 p)
        {
            for (int i = 1; i < HarvestLayout.Rails.Length; i++)
                if (Distance(p, HarvestLayout.Rails[i - 1], HarvestLayout.Rails[i]) < 1.9f)
                    return true;
            return false;
        }

        // The fence is open for the haul road in the west. In the east the stone truck comes in: only its lane stays free.
        static MapEdge.Kind AtQuarry(Vector2 p)
        {
            if (p.x < -QuarryLayout.Half && p.y > -84f && p.y < -69f)
                return MapEdge.Kind.Barrier;
            return p.x > QuarryLayout.Half && p.y > -78.5f && p.y < -69f && Mathf.Abs(p.y + 73.4f) > 2.8f ? MapEdge.Kind.Rock : MapEdge.Kind.None;
        }

        // Most of the harbor ends at a fence or in the sea. Open are the jungle, the beach and the road.
        static MapEdge.Kind AtHarbor(Vector2 p)
        {
            if (HarborLayout.IsWet(p))
                return MapEdge.Kind.None;
            foreach (HarborLayout.FenceLine fence in HarborLayout.Fences)
                if (Distance(p, fence.From, fence.To) < 1.2f)
                    return MapEdge.Kind.None;
            HarborLayout.GroundKind ground = HarborLayout.GroundAt(p);
            MapEdge.Kind wild = ground == HarborLayout.GroundKind.Moss || ground == HarborLayout.GroundKind.Soil ? MapEdge.Kind.Bush : MapEdge.Kind.Rock;
            foreach (SuburbsLayout.Road way in HarborLayout.Ways)
                if (way.Kind == RoadKind.Street && way.DistanceTo(p) < way.HalfWidth + 0.2f)
                    return MapEdge.Kind.Barrier;
            return wild;
        }

        public static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            float t = way.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude);
            return Vector2.Distance(p, a + way * t);
        }
    }
}
