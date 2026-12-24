namespace Dustline.Profile
{
    // The camp wants to know who it is dealing with: Mara asks for the name once, right after the arrival from the tutorial.
    // Players from before are asked at a quiet moment, unless they gave themselves a name already (GameState.NameAsked).
    // No scene, so it can be tested. The dialog is UI.NameWindow, HubGuide opens it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class NameIntro
    {
        // newcomer: Mara has only just said welcome, the question belongs to it. walking: in the camp, no window open.
        // calm: and that for a moment already.
        public static bool Due(bool asked, bool newcomer, bool walking, bool calm) => !asked && walking && (newcomer || calm);

        public const string Question =
            "I am Mara, I keep this place together. We are not many, so here everybody knows everybody. And you, what do we call you?";

        public static string Welcome(string name) => $"Good to have you here, {name}. I will tell the others.";
        public const string Skipped = "Tell me when you feel like it. Your name is on the Character page.";

        static readonly string[] Greetings =
        {
            "There you are, {0}. The fire is still warm.",
            "Good to see you, {0}.",
            "The others asked about you, {0}.",
            "Sit down for a moment, {0}. You look tired."
        };

        // What Mara says when the player comes into the camp, another line after every raid.
        public static string Greeting(string name, int raids) => string.Format(Greetings[(raids % Greetings.Length + Greetings.Length) % Greetings.Length], name);
    }
}
