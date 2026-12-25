using UnityEngine;

namespace Dustline.Raid
{
    // How a way out works. Always: stand in it for a few seconds. OpensAfter: closed until the raid clock passes a time.
    // CallIn: always open, but the pickup takes long and the signal is loud (enemies come to it).
    // Train: open only while the train stands there: from "opens after" on for TrainStands seconds, again every TrainEvery.
    // Gondola: the same for the cabin of Blackpine Forest (GondolaStands, GondolaEvery).
    // TwoBlasts: shut until BlastsNeeded ways of Kestrel Quarry are blasted free (QuarryBlasts.Opened).
    // TwoBells: shut until the clock of Old Tungelheim has struck BellsNeeded times (TownClock.Strikes).
    // Visa: shut until the player has a stamped exit visa of Checkpoint Zero (VisaDesk.Granted).
    // Lamp: shut until the lamp of the lighthouse of Rust Harbor burns (LighthouseLamp.Lit).
    public enum ExitRule { Always, OpensAfter, CallIn, Train, Gondola, TwoBlasts, TwoBells, Visa, Lamp }

    // The pure rules of an exit, for ExtractionZone and the tests.
    public static class ExitRules
    {
        // How long the player stands in an exit, the same on every map (no map or scene has its own number).
        public const float Hold = 8.5f;
        // a call-in takes a little longer: it is always open and pays for that with noise and time
        public const float CallInHold = 10f;
        // the one exit of the tutorial, nobody is after the player there
        public const float TutorialHold = 5f;
        // no skill makes it shorter than this
        public const float ShortestHold = 7f;
        // how often and how far a call-in exit is heard while the player holds it
        public const float CallInNoiseEvery = 2f;
        public const float CallInNoiseRadius = 24f;
        // the 4:15 of Tungelheim Depot (DepotTimetable drives the train by the same numbers)
        public const float TrainFirst = 255f, TrainEvery = 240f, TrainStands = 45f;
        // the last gondola of Blackpine Forest (ForestGondola moves the cabin by the same numbers)
        public const float GondolaFirst = 180f, GondolaEvery = 180f, GondolaStands = 40f;
        // the Rim Trail of Kestrel Quarry
        public const int BlastsNeeded = 2;
        // the Tower Rope of Old Tungelheim
        public const int BellsNeeded = 2;

        // Holding this exit is heard by the enemies: a call-in, until the storm opens every exit.
        public static bool IsLoud(ExitRule rule, bool forcedOpen) => rule == ExitRule.CallIn && !forcedOpen;

        // The storm of the raid clock (RaidClock, last call) opens every exit.
        // heldBackUntil: shut until this raid time whatever the rule says, 0 = not held back (RaidSpawns).
        // blasts: how many ways are blasted free so far (TwoBlasts), how often the clock has struck (TwoBells), or how many
        // visas the player has (Visa), 1 when the lamp burns (Lamp).
        public static bool IsOpen(ExitRule rule, float opensAfter, float elapsed, bool forcedOpen, float heldBackUntil = 0f, int blasts = 0) =>
            forcedOpen || elapsed >= OpenTime(rule, opensAfter, heldBackUntil) && (!Comes(rule) || Wait(rule, opensAfter, elapsed) <= 0f) && Missing(rule, blasts) == 0;

        static int Missing(ExitRule rule, int done) =>
            rule == ExitRule.TwoBlasts ? Mathf.Max(0, BlastsNeeded - done) : rule == ExitRule.TwoBells ? Mathf.Max(0, BellsNeeded - done) :
            rule == ExitRule.Visa || rule == ExitRule.Lamp ? Mathf.Max(0, 1 - done) : 0;

        // It is only there for a while, and comes again.
        static bool Comes(ExitRule rule) => rule == ExitRule.Train || rule == ExitRule.Gondola;

        static float Wait(ExitRule rule, float first, float elapsed) => rule == ExitRule.Gondola ? GondolaWait(first, elapsed) : TrainWait(first, elapsed);

        // Seconds until the train stands there, 0 while it does.
        public static float TrainWait(float first, float elapsed) => WaitFor(first, TrainEvery, TrainStands, elapsed);

        public static float GondolaWait(float first, float elapsed) => WaitFor(first, GondolaEvery, GondolaStands, elapsed);

        static float WaitFor(float first, float every, float stands, float elapsed)
        {
            if (elapsed < first)
                return first - elapsed;
            float since = Mathf.Repeat(elapsed - first, every);
            return since < stands ? 0f : every - since;
        }

        // Seconds until it leaves again, 0 when it is not there.
        public static float TrainLeaves(float first, float elapsed) =>
            elapsed < first ? 0f : Mathf.Max(0f, TrainStands - Mathf.Repeat(elapsed - first, TrainEvery));

        public static float GondolaLeaves(float first, float elapsed) =>
            elapsed < first ? 0f : Mathf.Max(0f, GondolaStands - Mathf.Repeat(elapsed - first, GondolaEvery));

        static float OpenTime(ExitRule rule, float opensAfter, float heldBackUntil) =>
            rule == ExitRule.OpensAfter || Comes(rule) ? Mathf.Max(opensAfter, heldBackUntil) : heldBackUntil;

        // skill: what the skill tree makes of the time (1 = nothing)
        public static float HoldSeconds(ExitRule rule, bool forcedOpen, float skill = 1f) =>
            Mathf.Max(ShortestHold, (rule == ExitRule.CallIn && !forcedOpen ? CallInHold : Hold) * skill);

        // A short line for the minimap and the HUD: "opens 2:13", "call-in", "train in 2:13", "gondola in 2:13", "2 blasts to go", "1 bell to go",
        // "needs exit visa", "light the lighthouse" or empty.
        public static string Status(ExitRule rule, float opensAfter, float elapsed, bool forcedOpen, float heldBackUntil = 0f, int blasts = 0)
        {
            if (forcedOpen)
                return "";
            if (Comes(rule))
            {
                // held back as well: the first one after that
                float from = Mathf.Max(elapsed, heldBackUntil);
                float wait = from - elapsed + Wait(rule, opensAfter, from);
                bool train = rule == ExitRule.Train;
                return wait > 0f ? (train ? "train in " : "gondola in ") + Clock(wait) : "leaves in " + Clock(train ? TrainLeaves(opensAfter, elapsed) : GondolaLeaves(opensAfter, elapsed));
            }
            int missing = Missing(rule, blasts);
            if (missing > 0 && rule == ExitRule.Visa)
                return "needs exit visa";
            if (missing > 0 && rule == ExitRule.Lamp)
                return "light the lighthouse";
            if (missing > 0)
                return missing + (rule == ExitRule.TwoBells ? " bell" : " blast") + (missing == 1 ? " to go" : "s to go");
            float open = OpenTime(rule, opensAfter, heldBackUntil);
            if (elapsed < open)
                return "opens in " + Clock(open - elapsed);
            return rule == ExitRule.CallIn ? "call-in, loud" : "";
        }

        // m:ss, rounded up so "0:00" only shows when the time is over
        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
