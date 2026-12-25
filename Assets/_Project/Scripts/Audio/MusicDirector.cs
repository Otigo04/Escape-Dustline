using System;
using System.Collections.Generic;

namespace Dustline.Audio
{
    public enum MusicMood
    {
        None,
        Base,
        Explore,
        Night,
        Combat,
        Boss
    }

    // Decides which music and which background bed fit the moment, how loud and how fast it comes and goes. Pure, the
    // MusicPlayer does the playing.
    public static class MusicDirector
    {
        // Combat music stays this long after the last enemy lost interest, so it does not flicker.
        public const float CombatHold = 10f;
        // The music of a boss is his: it goes with him, a moment after he fell or let go of the player.
        public const float BossHold = 4f;
        public const float NightDarkness = 0.5f;

        // Fade times in seconds.
        public const float FightIn = 0.5f;
        public const float FightOut = 3.5f;
        public const float MoodFade = 2.5f;
        // from the end of one track into the next of the set
        public const float TrackFade = 3f;

        public static readonly string[] Ambiences = { "amb_camp", "amb_day", "amb_night", "amb_industrial" };

        // What each map plays by day, picked by title and mood. Names of files in Audio/Music, one may serve several maps.
        static readonly string[] valeria = { "music_explore_01", "music_explore_02", "music_explore_03", "music_explore_06" };
        static readonly string[] suburbs = { "music_explore_02", "music_explore_04", "music_explore_05" };
        // not Factory Ambiance (13): the background bed of this map is made of the same recording
        static readonly string[] industrial = { "music_explore_05", "music_explore_07", "music_explore_08" };
        static readonly string[] harvest = { "music_explore_01", "music_explore_06", "music_explore_11" };
        static readonly string[] depot = { "music_explore_04", "music_explore_08", "music_explore_13" };
        static readonly string[] forest = { "music_explore_09", "music_explore_10", "music_explore_11", "music_explore_14" };
        static readonly string[] quarry = { "music_explore_04", "music_explore_06", "music_explore_07", "music_explore_12" };
        static readonly string[] oldTown = { "music_explore_02", "music_explore_03", "music_explore_05", "music_explore_08" };

        // placeholders until the map has tracks of its own
        static readonly string[] checkpoint = { "music_explore_05", "music_explore_12", "music_explore_13" };

        static readonly string[] harbor = { "music_explore_03", "music_explore_09", "music_explore_12", "music_explore_14" };

        // it is always night down there; these play until the dark sets in and while the crystals shine
        static readonly string[] mine = { "music_explore_07", "music_explore_08", "music_explore_13", "music_explore_14" };

        // Every boss has his own piece (one or two): whoever hears it knows who is coming. The Industrial Zone has three bosses
        // and three pieces. The first bosses get those that start at full strength; music_boss_01 takes its time.
        static readonly string[] warlord = { "music_boss_03" };
        static readonly string[] captain = { "music_boss_02" };
        static readonly string[] reaper = { "music_boss_06", "music_boss_01" };
        static readonly string[] foundry = { "music_boss_05", "music_boss_08", "music_boss_03" };
        static readonly string[] switchman = { "music_boss_04" };
        static readonly string[] powderman = { "music_boss_05" };
        static readonly string[] mungel = { "music_boss_08" };
        static readonly string[] bullnuss = { "music_boss_07" };
        static readonly string[] poacher = { "music_boss_06" };
        static readonly string[] lampman = { "music_boss_01", "music_boss_08" };
        static readonly string[] paulingo = { "music_boss_07", "music_boss_03" };

        // The night tracks plus a dark one that suits the map.
        static readonly string[] nightDrone = { "music_night_01", "music_night_02", "music_explore_07" };
        static readonly string[] nightMenace = { "music_night_01", "music_night_02", "music_explore_08" };
        static readonly string[] nightForest = { "music_night_01", "music_night_02", "music_explore_14" };

        // signalling: the player holds a loud exit, everybody around is on the way to him.
        public static MusicMood Mood(string scene, float sinceCombat, float sinceBoss, float darkness, bool signalling = false)
        {
            if (IsCamp(scene))
                return MusicMood.Base;
            if (!IsRaid(scene))
                return MusicMood.None;
            if (sinceBoss < BossHold)
                return MusicMood.Boss;
            if (signalling || sinceCombat < CombatHold)
                return MusicMood.Combat;
            return darkness > NightDarkness ? MusicMood.Night : MusicMood.Explore;
        }

        public static string TrackId(MusicMood mood)
        {
            switch (mood)
            {
                case MusicMood.Base: return "music_base";
                case MusicMood.Explore: return "music_explore";
                case MusicMood.Night: return "music_night";
                case MusicMood.Combat: return "music_combat";
                case MusicMood.Boss: return "music_boss";
                default: return null;
            }
        }

        // The map's own set, or null: then every track of the mood may play.
        public static IReadOnlyList<string> MapSet(MusicMood mood, string scene)
        {
            if (mood == MusicMood.Explore)
            {
                switch (scene)
                {
                    case Core.SceneNames.Raid:
                    case Core.SceneNames.RaidTutorial: return valeria;
                    case Core.SceneNames.RaidSuburbs: return suburbs;
                    case Core.SceneNames.RaidIndustrial: return industrial;
                    case Core.SceneNames.RaidHarvest: return harvest;
                    case Core.SceneNames.RaidDepot: return depot;
                    case Core.SceneNames.RaidForest: return forest;
                    case Core.SceneNames.RaidQuarry: return quarry;
                    case Core.SceneNames.RaidOldTown: return oldTown;
                    case Core.SceneNames.RaidCheckpoint: return checkpoint;
                    case Core.SceneNames.RaidHarbor: return harbor;
                    case Core.SceneNames.RaidMine: return mine;
                }
            }
            else if (mood == MusicMood.Night)
            {
                switch (scene)
                {
                    case Core.SceneNames.RaidIndustrial:
                    case Core.SceneNames.RaidQuarry:
                    case Core.SceneNames.RaidMine:
                    case Core.SceneNames.RaidCheckpoint: return nightDrone;
                    case Core.SceneNames.RaidSuburbs:
                    case Core.SceneNames.RaidDepot:
                    case Core.SceneNames.RaidHarbor:
                    case Core.SceneNames.RaidOldTown: return nightMenace;
                    case Core.SceneNames.RaidHarvest:
                    case Core.SceneNames.RaidForest: return nightForest;
                }
            }

            else if (mood == MusicMood.Boss)
            {
                switch (scene)
                {
                    case Core.SceneNames.Raid: return warlord;
                    case Core.SceneNames.RaidSuburbs: return captain;
                    case Core.SceneNames.RaidHarvest: return reaper;
                    case Core.SceneNames.RaidIndustrial: return foundry;
                    case Core.SceneNames.RaidDepot: return switchman;
                    case Core.SceneNames.RaidQuarry: return powderman;
                    case Core.SceneNames.RaidHarbor: return mungel;
                    case Core.SceneNames.RaidOldTown: return bullnuss;
                    case Core.SceneNames.RaidForest: return poacher;
                    case Core.SceneNames.RaidMine: return lampman;
                    case Core.SceneNames.RaidCheckpoint: return paulingo;
                }
            }

            return null;
        }

        // What plays when the wanted track has no file yet.
        public static MusicMood Fallback(MusicMood mood)
        {
            switch (mood)
            {
                case MusicMood.Boss: return MusicMood.Combat;
                case MusicMood.Combat:
                case MusicMood.Night: return MusicMood.Explore;
                default: return MusicMood.None;
            }
        }

        public static bool IsFight(MusicMood mood) => mood == MusicMood.Combat || mood == MusicMood.Boss;

        // The music of the map waits during a fight and goes on where it stopped. A fight starts a new track.
        public static bool Resumes(MusicMood mood) => mood != MusicMood.None && !IsFight(mood);

        // A fight cuts in at once and lets go slowly.
        public static float FadeSeconds(MusicMood from, MusicMood to)
        {
            if (IsFight(to))
                return FightIn;
            return IsFight(from) ? FightOut : MoodFade;
        }

        // True once it is time to start the next track of the set, early enough for the crossfade.
        public static bool NextIsDue(float time, float length, bool stillPlaying) =>
            !stillPlaying || time >= length - Math.Min(TrackFade, length * 0.25f);

        // How loud a mood is heard at full music volume (1 = the level of the file). Lower while exploring, so steps
        // stay audible; the camp has no shots to compete with.
        public static float Level(MusicMood mood)
        {
            switch (mood)
            {
                case MusicMood.Base: return 0.7f;
                case MusicMood.Combat: return 0.5f;
                // clearly above the music of an ordinary fight, or nobody notices the change
                case MusicMood.Boss: return 0.72f;
                default: return 0.4f;
            }
        }

        // The first eight tracks were mastered quieter than the rest (-16 LUFS): this lifts them to the same loudness.
        public static float Trim(string track)
        {
            switch (track)
            {
                case "music_base_01": return 1.74f;    // -20.8 LUFS
                case "music_base_02": return 2.14f;    // -22.6
                case "music_explore_01": return 2.37f; // -23.5
                case "music_explore_02": return 2.63f; // -24.4
                case "music_night_01": return 2.99f;   // -25.5
                case "music_night_02": return 3.8f;    // -27.6
                case "music_combat_01": return 1.91f;  // -21.6
                case "music_boss_01": return 1.86f;    // -21.4
                default: return 1f;
            }
        }

        // Equal power: two tracks that cross keep the same loudness together. mix runs from 0 to 1.
        public static float FadeGain(float mix) =>
            mix <= 0f ? 0f : mix >= 1f ? 1f : (float)Math.Sin(mix * Math.PI * 0.5);

        public static string Ambience(string scene, float darkness)
        {
            if (IsCamp(scene))
                return "amb_camp";
            if (!IsRaid(scene))
                return null;
            if (scene.EndsWith("Industrial", StringComparison.Ordinal))
                return "amb_industrial";
            return darkness > NightDarkness ? "amb_night" : "amb_day";
        }

        static bool IsCamp(string scene) => scene == Core.SceneNames.Base;
        static bool IsRaid(string scene) => scene != null && scene.StartsWith(Core.SceneNames.Raid, StringComparison.Ordinal);
    }

    // Picks the next track of a set at random: first the ones not heard yet, never the last one again. Remembers across
    // sets, because maps share tracks.
    public sealed class TrackPicker
    {
        readonly List<string> played = new List<string>();

        public string Next(IReadOnlyList<string> set, Random random)
        {
            if (set == null || set.Count == 0)
                return null;

            int fresh = CountFresh(set);
            if (fresh == 0 && set.Count > 1)
            {
                // all heard: start over, only the last one has to wait
                string last = played[played.Count - 1];
                for (int i = 0; i < set.Count; i++)
                    if (set[i] != last)
                        played.Remove(set[i]);
                fresh = CountFresh(set);
            }

            string pick = set[0];
            int skip = fresh > 0 ? random.Next(fresh) : 0;
            for (int i = 0; i < set.Count; i++)
            {
                if (played.Contains(set[i]))
                    continue;
                if (skip-- == 0)
                {
                    pick = set[i];
                    break;
                }
            }

            played.Remove(pick);
            played.Add(pick);
            return pick;
        }

        int CountFresh(IReadOnlyList<string> set)
        {
            int n = 0;
            for (int i = 0; i < set.Count; i++)
                if (!played.Contains(set[i]))
                    n++;
            return n;
        }
    }
}
