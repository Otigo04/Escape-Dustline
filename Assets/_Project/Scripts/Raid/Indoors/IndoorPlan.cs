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
        Squad
    }

    // Who is at home (Orhan: "in den haeusern sind nie raider oder scavs"). Every raid rolls which houses and what is going on in
    // them; how many men in all says DifficultyRules.Indoors. Plain C#, RaiderCamps puts them there.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndoorPlan
    {
        // nobody at home this close to where the raid starts, and houses with somebody in them are this far apart
        public const float FromStart = 30f, Apart = 14f;
        // for beginners, and from the next squad: a shot in a house is heard by others in houses up to 13 m away
        public const float EasyFromStart = 32f, EasyApart = 15f;
        // a house for a squad has this many square metres
        public const float SquadArea = 60f;
        // the map's own people indoors count, but somebody always comes on top
        public const int FewestMore = 2;
        // seconds beginners get on top before the first shot (RestRules.Startle)
        public const float EasyPatience = 0.8f;

        public static int Men(HouseScene scene) => scene == HouseScene.Squad ? 3 : scene == HouseScene.Cards ? 2 : 1;

        // on top of the scene, for the first levels in Valeria: level 1 meets two of them
        public static int EasyMen(int level) => level <= 1 ? 2 : 3;

        // How many are added to a map that has some indoors already. room: how many the map can still take.
        public static int More(DifficultyRules.Row rules, int inside, int room) => Mathf.Clamp(Mathf.Max(FewestMore, rules.Indoors - inside), 0, Mathf.Max(0, room));

        // What goes on in a house of this size. used: how often each scene is on the map already, so one raid shows many.
        public static HouseScene Pick(float area, int left, bool easy, RaidDifficulty difficulty, IReadOnlyList<int> used, System.Random random)
        {
            var scenes = (HouseScene[])System.Enum.GetValues(typeof(HouseScene));
            float total = 0f;
            foreach (HouseScene scene in scenes)
                total += Weight(scene, area, left, easy, difficulty, used);
            double roll = random.NextDouble() * total;
            foreach (HouseScene scene in scenes)
            {
                float weight = Weight(scene, area, left, easy, difficulty, used);
                if (weight > 0f && (roll -= weight) < 0)
                    return scene;
            }
            return HouseScene.Looter;
        }

        static float Weight(HouseScene scene, float area, int left, bool easy, RaidDifficulty difficulty, IReadOnlyList<int> used)
        {
            if (Men(scene) > left || scene == HouseScene.Squad && (easy || difficulty < RaidDifficulty.Medium || area < SquadArea) || scene == HouseScene.Window && easy)
                return 0f;
            float weight = scene == HouseScene.Looter ? 3f : scene == HouseScene.Sleeper ? 1.5f : scene == HouseScene.Squad ? 3f : 2f;
            return weight / (1f + 1.5f * used[(int)scene]);
        }

        // Enemy prefabs, one per man.
        public static List<string> Who(HouseScene scene, bool easy, DifficultyRules.Row rules, System.Random random)
        {
            var men = new List<string>();
            if (scene == HouseScene.Squad)
                return CampPlan.Men(3, rules, random);
            bool raiders = !easy && random.NextDouble() < (scene == HouseScene.Window ? 0.8f : scene == HouseScene.Cards ? 0.5f : 0.15f);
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
                case HouseScene.Squad: return man == 1 ? RestPose.Sit : RestPose.Stand;
                default: return RestPose.Stand;
            }
        }

        // Only what needs nothing brought along works upstairs: the house hides its upper storeys, not what was put there later.
        public static bool GroundOnly(HouseScene scene) => scene == HouseScene.Sleeper || scene == HouseScene.Cards || scene == HouseScene.Squad;
    }
}
