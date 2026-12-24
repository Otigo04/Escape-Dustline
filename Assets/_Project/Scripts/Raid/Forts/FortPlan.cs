using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Where the raiders may have turned a building into their stronghold, how many live there and what they do all day. One of
    // the places is taken per raid. The buildings belong to the maps; the wall, the yard and the men come when a raid
    // starts (FortPlanner, RaiderCamps). Chosen by free ground around the house, distance to starts, exits and the boss.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FortPlan
    {
        // from the start to the wall of the fortress
        public const float FromStart = 19f, EasyFromStart = 24f;
        // nothing of it stands this close to an exit
        public const float FromExit = 7f;
        // the player is told when he comes this close to the wall
        public const float WarnAt = 24f;
        // men of a beginner's Valeria: none in the first raids (BeginnerValeria.LastFirstLevel), then a few
        public const int EasyMen = 3;

        public readonly struct Site
        {
            public readonly string Id;
            // a point in the building
            public readonly Vector2 At;

            public Site(string id, float x, float z)
            {
                Id = id;
                At = new Vector2(x, z);
            }
        }

        static readonly Site[] noSites = new Site[0];
        static readonly Rect[] noRects = new Rect[0];

        static readonly Dictionary<string, Site[]> sites = new Dictionary<string, Site[]>
        {
            { "valeria", new[] { new Site("tractor_shed", 26f, -46.5f), new Site("machine_barn", 34f, -13f), new Site("crash_farm", -31f, -49f) } },
            { "suburbs", new[] { new Site("supermarket", 31f, 32f), new Site("farm_shed", 4f, -72f), new Site("barn", -14f, -72f) } },
            { "fields", new[] { new Site("cathedral", 6f, 58f), new Site("fuel_stop", 0f, -61.5f), new Site("workshop", -21.2f, -41.5f) } },
            { "industrial", new[] { new Site("machine_hall", 42f, -39f), new Site("cold_store", 27f, -72f), new Site("social_block", 30f, -15f) } },
            { "depot", new[] { new Site("goods_shed", -42f, -38f), new Site("post_office", -39f, 46.5f), new Site("keeper_house", -19.4f, -8.6f) } },
            { "quarry", new[] { new Site("garage", 4f, -65.9f), new Site("canteen", -10f, 69.2f) } },
            { "harbor", new[] { new Site("fish_hall", -43f, 46f), new Site("factory", 12f, -71f) } },
            { "oldtown", new[] { new Site("house_se3", 63f, -13f), new Site("house_se1", 28f, -13f) } },
            { "forest", new[] { new Site("sawmill", 54.8f, -54f), new Site("lodge", 56f, 82.6f) } },
            { "checkpoint", new[] { new Site("truck_hall", -49f, 69.2f), new Site("bakery", 92.4f, -14.4f), new Site("duty_free", 115f, -30f) } }
        };

        // Where something drives or rolls beside those buildings (rails, lanes of the forklifts and cranes, the runaway courses):
        // nothing is built there.
        static readonly Dictionary<string, Rect[]> lanes = new Dictionary<string, Rect[]>
        {
            { "industrial", new[]
                {
                    Lane(50f, -57f, 54.2f, -50f), Lane(39.3f, -61f, 44.4f, -50f), Lane(9.3f, -27.7f, 72.4f, -21.5f), Lane(42.3f, -27.7f, 48.4f, -1.6f), Lane(47f, -23f, 54.7f, -21.5f),
                    Lane(9f, -85.2f, 10.4f, -61f), Lane(9f, -85.2f, 44.4f, -79.8f), Lane(15f, -81f, 24.7f, -65.3f), Lane(11.2f, -22.2f, 12.4f, -18f), Lane(39.8f, -2.7f, 43.7f, -1.6f)
                } },
            { "depot", new[] { Lane(-32.7f, -46.4f, -22.6f, -25.6f), Lane(-33f, 36f, -28f, 44f), Lane(-30.2f, -19.7f, -10.6f, -17.3f), Lane(-30.2f, -19.7f, -27.3f, 1f), Lane(-27.2f, 1f, -12f, 2.4f) } },
            { "oldtown", new[] { Lane(-80f, -26.7f, 80f, -25f) } }
        };

        static Rect Lane(float xMin, float zMin, float xMax, float zMax) => Rect.MinMaxRect(xMin, zMin, xMax, zMax);

        public static IReadOnlyList<Site> Sites(string mapId) => mapId != null && sites.TryGetValue(mapId, out Site[] list) ? list : noSites;

        public static IReadOnlyList<Rect> Lanes(string mapId) => mapId != null && lanes.TryGetValue(mapId, out Rect[] list) ? list : noRects;

        // ----- who -----

        // How many live there, their leader included.
        public static int Men(DifficultyRules.Row rules, bool easy, int level) => !easy ? rules.FortMen : level <= BeginnerValeria.LastFirstLevel ? 0 : EasyMen;

        // Of these so many are in the house with the leader, and so many walk round it. The rest is in the yard.
        public static int Inside(int men) => men >= 9 ? 3 : men >= 7 ? 2 : 1;
        public static int Walkers(int men) => men >= 7 ? 2 : 0;

        // From Medium on a chief who drives the others; in Valeria just the strongest of them.
        public static string Leader(DifficultyRules.Row rules) => rules.FortMen >= 7 ? EnemyRoster.CampChief : EnemyRoster.Raider;

        // What the men in the yard do, in this order.
        static readonly FortPlanner.Task[] day =
        {
            FortPlanner.Task.Gate, FortPlanner.Task.Fire, FortPlanner.Task.Fire, FortPlanner.Task.Sleep, FortPlanner.Task.Train, FortPlanner.Task.Eat, FortPlanner.Task.Gate, FortPlanner.Task.Eat,
            FortPlanner.Task.Watch, FortPlanner.Task.Fire, FortPlanner.Task.Train, FortPlanner.Task.Sleep
        };

        // The posts to fill, as many as there are men or posts.
        public static List<FortPlanner.Post> Posts(IReadOnlyList<FortPlanner.Post> all, int men)
        {
            var left = new List<FortPlanner.Post>(all);
            var taken = new List<FortPlanner.Post>();
            foreach (FortPlanner.Task task in day)
            {
                int at = taken.Count < men ? left.FindIndex(p => p.Task == task) : -1;
                if (at < 0)
                    continue;
                taken.Add(left[at]);
                left.RemoveAt(at);
            }
            while (taken.Count < men && left.Count > 0)
            {
                taken.Add(left[0]);
                left.RemoveAt(0);
            }
            return taken;
        }

        public static RestPose Pose(FortPlanner.Task task)
        {
            switch (task)
            {
                case FortPlanner.Task.Fire:
                case FortPlanner.Task.Eat: return RestPose.Sit;
                case FortPlanner.Task.Train: return RestPose.Train;
                case FortPlanner.Task.Sleep: return RestPose.Sleep;
                default: return RestPose.Stand;
            }
        }
    }
}
