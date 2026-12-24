using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // What somebody does in a house.
    public enum HouseScene
    {
        // goes through the cupboards
        Looter,
        Sleeper,
        // looks out
        Window,
        // two at a game of cards
        Cards,
        // three raiders in a big house
        Squad,
        // sits at a table and eats
        Meal,
        // two who stand together and talk
        Talk,
        // sits where one cannot see him from the door, and keeps still until somebody is in the house
        Hider,
        // a raider and a scavenger who want the same house
        Rivals
    }

    // Who is at home (Orhan: "in den haeusern sind nie raider oder scavs", and again: "in den gebaeuden, aktuell ist wirklich
    // nichts los"). Every raid rolls which houses and what is going on in them; in how many says DifficultyRules.Homes.
    // Plain C#, RaiderCamps puts them there.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndoorPlan
    {
        // nobody at home this close to where the raid starts, and houses with somebody in them are this far apart: a shot in a
        // house is heard by others in houses up to PlayerShot * HearsIndoors away
        public const float FromStart = 24f, Apart = 10f;
        // for beginners, also from the next squad outside
        public const float EasyFromStart = 28f, EasyApart = 11f;
        // what gets through walls and doors of a noise; less for whoever sleeps, nothing for whoever hides
        public const float HearsIndoors = 0.45f, HearsAsleep = 0.3f;
        // a house for a squad has this many square metres, one for two who fight in it this many
        public const float SquadArea = 60f, RivalsArea = 45f;
        // the map's own people indoors count, but somebody always comes on top
        public const int FewestMore = 2;
        // so many of a beginner's people at home count for DifficultyRules.Most, the others are extra
        public const int EasyCounted = 3;
        // seconds beginners get on top before the first shot (RestRules.Startle), and everybody gets from one who hid
        public const float EasyPatience = 0.8f, HiderPatience = 0.5f;
        // how much of his sight somebody keeps who talks
        public const float TalkAttention = 0.6f;

        public static int Men(HouseScene scene) => scene == HouseScene.Squad ? 3 : scene == HouseScene.Cards || scene == HouseScene.Talk || scene == HouseScene.Rivals ? 2 : 1;

        // The very first levels in Valeria: every third house, one man each as a rule, nobody who shoots out of a window.
        static bool First(bool easy, int level) => easy && level <= BeginnerValeria.LastFirstLevel;

        // In how many of the houses somebody lives, those of the scene and the stronghold included.
        public static int Homes(DifficultyRules.Row rules, bool easy, int level, int houses) => Mathf.RoundToInt(houses * (First(easy, level) ? 0.34f : rules.Homes));

        // How many men are added at most.
        public static int Most(DifficultyRules.Row rules, bool easy, int level, int inside) => First(easy, level) ? 10 : Mathf.Max(FewestMore, rules.HomeMen - inside);

        // Those of them who count for DifficultyRules.Most. inside: how many the scene has indoors already, room: how many the
        // map can still take.
        public static int Counted(DifficultyRules.Row rules, bool easy, int inside, int room) => Mathf.Clamp(easy ? EasyCounted : Mathf.Max(FewestMore, rules.Indoors - inside), 0, Mathf.Max(0, room));

        // What goes on in a house of this size. used: how often each scene is on the map already, so one raid shows many.
        public static HouseScene Pick(float area, int left, bool easy, int level, RaidDifficulty difficulty, IReadOnlyList<int> used, System.Random random)
        {
            var scenes = (HouseScene[])System.Enum.GetValues(typeof(HouseScene));
            float total = 0f;
            foreach (HouseScene scene in scenes)
                total += Weight(scene, area, left, easy, level, difficulty, used);
            double roll = random.NextDouble() * total;
            foreach (HouseScene scene in scenes)
            {
                float weight = Weight(scene, area, left, easy, level, difficulty, used);
                if (weight > 0f && (roll -= weight) < 0)
                    return scene;
            }
            return HouseScene.Looter;
        }

        static float Weight(HouseScene scene, float area, int left, bool easy, int level, RaidDifficulty difficulty, IReadOnlyList<int> used)
        {
            if (Men(scene) > left)
                return 0f;
            bool first = First(easy, level);
            float weight;
            switch (scene)
            {
                case HouseScene.Looter: weight = 3f; break;
                case HouseScene.Sleeper: weight = first ? 2.5f : 1.5f; break;
                case HouseScene.Window: weight = first ? 0f : easy ? 1f : 2f; break;
                case HouseScene.Cards: weight = first ? 0.6f : 1.5f; break;
                case HouseScene.Squad: weight = easy || difficulty < RaidDifficulty.Medium || area < SquadArea ? 0f : 2.5f; break;
                case HouseScene.Meal: weight = first ? 1.5f : 2f; break;
                case HouseScene.Talk: weight = first ? 0.6f : 1.5f; break;
                case HouseScene.Hider: weight = first ? 0f : 1.2f; break;
                // one a raid
                default: weight = first || area < RivalsArea || used[(int)scene] > 0 ? 0f : 1.5f; break;
            }
            return weight / (1f + 0.7f * used[(int)scene]);
        }

        // Enemy prefabs, one per man.
        public static List<string> Who(HouseScene scene, bool easy, DifficultyRules.Row rules, System.Random random)
        {
            if (scene == HouseScene.Squad)
                return CampPlan.Men(3, rules, random);
            if (scene == HouseScene.Rivals)
                return new List<string> { EnemyRoster.Raider, EnemyRoster.Scavenger };
            var men = new List<string>();
            bool raiders = !easy && random.NextDouble() < (scene == HouseScene.Window ? 0.8f : scene == HouseScene.Cards || scene == HouseScene.Talk ? 0.5f : scene == HouseScene.Meal ? 0.35f : 0.15f);
            for (int i = 0; i < Men(scene); i++)
                men.Add(!raiders ? EnemyRoster.Scavenger : scene == HouseScene.Window ? CampPlan.Regular(rules, random) : EnemyRoster.Raider);
            return men;
        }

        public static RestPose Pose(HouseScene scene, int man)
        {
            switch (scene)
            {
                case HouseScene.Looter: return RestPose.Search;
                case HouseScene.Sleeper: return RestPose.Sleep;
                case HouseScene.Cards: return RestPose.Cards;
                case HouseScene.Meal:
                case HouseScene.Hider: return RestPose.Sit;
                case HouseScene.Squad: return man == 1 ? RestPose.Sit : RestPose.Stand;
                default: return RestPose.Stand;
            }
        }

        public static float Hearing(HouseScene scene) => scene == HouseScene.Hider ? 0f : scene == HouseScene.Sleeper ? HearsAsleep : HearsIndoors;

        // A group needs the room of the ground floor and its ways out.
        public static bool GroundOnly(HouseScene scene) => scene == HouseScene.Squad || scene == HouseScene.Rivals;
    }
}
