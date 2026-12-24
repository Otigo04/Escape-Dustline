namespace Dustline.Profile
{
    // How far the player was told about renown. Saved as a number; older files start at Hint.
    public enum RenownIntroStep { Hint, Read, Over }

    // The short introduction to renown: from level 5 the page is open and Mara mentions it once in the camp, the red dot
    // stays until the page was opened, and the page explains itself the first time (CampWindow). No scene, so it can be tested.
    public static class RenownIntro
    {
        public const int FromLevel = 5;

        // Unknown numbers count as over: nobody is told twice.
        public static RenownIntroStep Read(int saved) =>
            saved < 0 || saved > (int)RenownIntroStep.Over ? RenownIntroStep.Over : (RenownIntroStep)saved;

        // Whoever gave coins before keeps the page, whatever the level.
        public static bool Open(int level, Renown renown) => level >= FromLevel || renown.Level > 0 || renown.TotalDonated > 0;

        // The line in the camp: once, and not for players who already know it.
        public static bool Mention(RenownIntroStep step, int level, Renown renown) =>
            step == RenownIntroStep.Hint && Open(level, renown) && renown.TotalDonated <= 0;

        // The red dot on the way to the page.
        public static bool Waiting(RenownIntroStep step, int level, Renown renown) =>
            step != RenownIntroStep.Over && Open(level, renown) && renown.TotalDonated <= 0;

        // The page explains itself when it is opened for the first time.
        public static bool Explain(RenownIntroStep step) => step != RenownIntroStep.Over;
    }
}
