namespace Dustline.Raid
{
    public enum TutorialStep
    {
        Story,
        Ruin,
        GuardPost,
        Fight,
        LootBody,
        Backpack,
        Heal,
        Map,
        Exit
    }

    // What the tutorial needs to know to decide whether the current step is done.
    public struct TutorialFacts
    {
        public bool StoryRead;
        public bool RuinSearched;
        public int PostSearched;
        public bool EnemyDown;
        public bool BodySearched;
        public bool BackpackClosed;
        public bool Healed;
        // looked at, sent away or waited out (MapDone); also true if there is no map to show
        public bool MapSeen;
        public bool WindowOpen;
    }

    // The order of the tutorial. Plain C#, so it is tested without a scene.
    public static class TutorialScript
    {
        public const int PostCrates = 2;

        // The step after the facts. Never goes back and takes at most one step at a time.
        public static TutorialStep Next(TutorialStep step, in TutorialFacts facts)
        {
            switch (step)
            {
                case TutorialStep.Story: return facts.StoryRead ? TutorialStep.Ruin : step;
                // a crate counts once its window is closed again, so the next instruction is not hidden behind it
                case TutorialStep.Ruin: return facts.RuinSearched && !facts.WindowOpen ? TutorialStep.GuardPost : step;
                case TutorialStep.GuardPost: return facts.PostSearched >= PostCrates && !facts.WindowOpen ? TutorialStep.Fight : step;
                case TutorialStep.Fight: return facts.EnemyDown ? TutorialStep.LootBody : step;
                case TutorialStep.LootBody: return facts.BodySearched && !facts.WindowOpen ? TutorialStep.Backpack : step;
                case TutorialStep.Backpack: return facts.BackpackClosed ? TutorialStep.Heal : step;
                case TutorialStep.Heal: return !facts.Healed ? step : facts.MapSeen ? TutorialStep.Exit : TutorialStep.Map;
                case TutorialStep.Map: return facts.MapSeen ? TutorialStep.Exit : step;
                default: return step;
            }
        }

        // The map is explained for at most this long, then the way out follows by itself.
        public const float MapSeconds = 25f;

        // Nobody has to open the map: the X, the time or walking into the exit end the step as well.
        public static bool MapDone(bool opened, bool openNow, bool dismissed, float waited, bool atExit) =>
            dismissed || atExit || !openNow && (opened || waited >= MapSeconds);
    }
}
