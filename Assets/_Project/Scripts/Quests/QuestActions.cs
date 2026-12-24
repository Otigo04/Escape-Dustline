using System;
using System.Collections.Generic;

namespace Dustline.Quests
{
    // The work a quest asks for with the hands: put something down, read a board, hack a terminal. The player presses a button
    // in the place and stays at it for Seconds, always the same time. Standing somewhere (hold, reach) needs no button.
    // Rules only, without Unity objects: the QuestRaidDirector knows the places, UI/Hub/QuestInteraction shows the button.
    public static class QuestActions
    {
        public const float Seconds = 15f;

        // what the button says, and what the bar says while it runs
        public readonly struct Verb
        {
            public readonly string Button, Doing;

            public Verb(string button, string doing)
            {
                Button = button;
                Doing = doing;
            }
        }

        // the default of PLACE
        const string Put = "place";

        // The words an objective may use in "action". At most ten letters, the button is no wider.
        static readonly Dictionary<string, Verb> verbs = new Dictionary<string, Verb>
        {
            { Put, new Verb("Place", "Placing") },
            { "plant", new Verb("Plant", "Planting") },
            { "install", new Verb("Install", "Installing") },
            { "connect", new Verb("Connect", "Connecting") },
            { "hang", new Verb("Hang", "Hanging") },
            { "light", new Verb("Light", "Lighting") },
            { "pour", new Verb("Pour", "Pouring") },
            { "inspect", new Verb("Inspect", "Inspecting") },
            { "read", new Verb("Read", "Reading") },
            { "search", new Verb("Search", "Searching") },
            { "hack", new Verb("Hack", "Hacking") },
            { "tune", new Verb("Tune", "Tuning") },
            { "operate", new Verb("Operate", "Operating") },
            { "scratch", new Verb("Scratch", "Scratching") },
            { "water", new Verb("Water", "Watering") }
        };

        public static IEnumerable<string> Words => verbs.Keys;

        public static bool Known(string action) => action != null && verbs.ContainsKey(action);

        public static Verb Of(QuestObjective o) =>
            verbs.TryGetValue(string.IsNullOrEmpty(o.action) ? Put : o.action, out Verb verb) ? verb : verbs[Put];

        // How many pieces go down now: what the objective still needs, as far as the player has it.
        // saved: counted in raids before, put: put down in this raid
        public static int ToPut(int count, int saved, int put, int have) => Math.Max(0, Math.Min(Left(count, saved, put), have));

        public static int Left(int count, int saved, int put) => Math.Max(0, count - saved - put);

        // Which of two jobs at one spot the button offers: one that can be done now, then a tracked quest, then the nearer
        // place, then the order in the quest.
        public static bool Before(in Offer a, in Offer b)
        {
            if (a.Ready != b.Ready)
                return a.Ready;
            if (a.Tracked != b.Tracked)
                return a.Tracked;
            if (Math.Abs(a.Distance - b.Distance) > 0.05f)
                return a.Distance < b.Distance;
            return a.Order < b.Order;
        }

        public readonly struct Offer
        {
            public readonly bool Ready, Tracked;
            public readonly float Distance;
            public readonly int Order;

            public Offer(bool ready, bool tracked, float distance, int order)
            {
                Ready = ready;
                Tracked = tracked;
                Distance = distance;
                Order = order;
            }
        }
    }

    // One action from the button to the end. Broken off it starts from zero again, nothing is used up before the end.
    public sealed class QuestActionRun
    {
        public enum Step { Idle, Running, Broken, Done }

        float elapsed;

        public bool Running { get; private set; }
        public float Progress => Math.Min(1f, elapsed / QuestActions.Seconds);
        public float SecondsLeft => Math.Max(0f, QuestActions.Seconds - elapsed);
        // a second tap right after the first is no cancel
        public bool CanCancel => Running && elapsed >= 0.5f;

        public void Start()
        {
            elapsed = 0f;
            Running = true;
        }

        // disturbed: the player walks, aims, dodges, heals or was hit. possible: he is in the place and has what it takes.
        public Step Tick(float seconds, bool disturbed, bool possible)
        {
            if (!Running)
                return Step.Idle;
            if (disturbed || !possible)
            {
                Stop();
                return Step.Broken;
            }
            elapsed += seconds;
            if (elapsed < QuestActions.Seconds)
                return Step.Running;
            Running = false;
            return Step.Done;
        }

        public void Stop()
        {
            Running = false;
            elapsed = 0f;
        }
    }
}
