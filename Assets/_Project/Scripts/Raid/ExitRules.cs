using UnityEngine;

namespace Dustline.Raid
{
    // How a way out works. Always: stand in it for a few seconds. OpensAfter: closed until the raid clock passes a time.
    // CallIn: always open, but the pickup takes long and the signal is loud (enemies come to it).
    public enum ExitRule { Always, OpensAfter, CallIn }

    // The pure rules of an exit, for ExtractionZone and the tests.
    public static class ExitRules
    {
        public const float CallInHold = 10f;
        // how often and how far a call-in exit is heard while the player holds it
        public const float CallInNoiseEvery = 2f;
        public const float CallInNoiseRadius = 24f;

        // The storm of the raid clock (RaidClock, last call) opens every exit.
        public static bool IsOpen(ExitRule rule, float opensAfter, float elapsed, bool forcedOpen) =>
            forcedOpen || rule != ExitRule.OpensAfter || elapsed >= opensAfter;

        public static float HoldSeconds(ExitRule rule, float baseHold, bool forcedOpen) =>
            rule == ExitRule.CallIn && !forcedOpen ? Mathf.Max(baseHold, CallInHold) : baseHold;

        // A short line for the minimap and the HUD: "opens 2:13", "call-in" or empty.
        public static string Status(ExitRule rule, float opensAfter, float elapsed, bool forcedOpen)
        {
            if (forcedOpen)
                return "";
            if (rule == ExitRule.OpensAfter && elapsed < opensAfter)
                return "opens in " + Clock(opensAfter - elapsed);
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
