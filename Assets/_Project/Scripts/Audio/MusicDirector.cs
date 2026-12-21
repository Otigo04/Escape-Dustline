using System;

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

    // Decides which music and which background bed fit the moment. Pure, the MusicPlayer does the playing.
    public static class MusicDirector
    {
        // Combat music stays this long after the last enemy lost interest, so it does not flicker.
        public const float CombatHold = 10f;
        public const float NightDarkness = 0.5f;

        public static readonly string[] Ambiences = { "amb_camp", "amb_day", "amb_night", "amb_industrial" };

        public static MusicMood Mood(string scene, float sinceCombat, float sinceBoss, float darkness)
        {
            if (IsCamp(scene))
                return MusicMood.Base;
            if (!IsRaid(scene))
                return MusicMood.None;
            if (sinceBoss < CombatHold)
                return MusicMood.Boss;
            if (sinceCombat < CombatHold)
                return MusicMood.Combat;
            return darkness > NightDarkness ? MusicMood.Night : MusicMood.Explore;
        }

        public static string TrackId(MusicMood mood) => mood == MusicMood.None ? null : "music_" + mood.ToString().ToLowerInvariant();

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
}
