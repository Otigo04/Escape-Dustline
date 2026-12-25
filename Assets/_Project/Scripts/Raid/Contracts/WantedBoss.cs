using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Hub;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Raid
{
    public enum WantedVariant
    {
        // much more health
        Plated,
        // a guard of veterans and champions, a little more health
        Guarded
    }

    // This week's wanted boss, in the save file: picked once per week, so a map that opens on Wednesday changes nothing.
    [System.Serializable]
    public sealed class SavedWanted
    {
        public int week;
        // the trophy of the boss (TrophyWall.Hooks); empty before the first pick
        public string trophy = "";
        public bool paid;
    }

    // One boss a week is wanted (docs/liveops-konzept.md 2.2): he is tougher than usual, his trophy drops more often, and the
    // first time he falls and the player gets out alive there is a reward. Weeks change on Monday 04:00 (Pass.LiveClock).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class WantedBoss
    {
        public const float PlatedHealth = 1.4f, GuardedHealth = 1.15f, GuardTier = 0.45f;
        // instead of BossTrophies.RepeatChance
        public const float TrophyChance = 0.5f;
        public const int Coins = 500, Crystals = 5;

        public static WantedVariant VariantOf(int week) => week % 2 == 0 ? WantedVariant.Plated : WantedVariant.Guarded;

        public static string Describe(WantedVariant variant) => variant == WantedVariant.Plated
            ? $"Plated: {Mathf.RoundToInt((PlatedHealth - 1f) * 100f)}% more health"
            : "Guarded: an elite guard and a little more health";

        // The boss of a week among those the player can reach. Everybody with the same maps gets the same one, and the same
        // boss never comes twice in a row as long as there is another.
        public static TrophyWall.Hook? Pick(int week, IReadOnlyList<TrophyWall.Hook> open, string last)
        {
            if (open.Count == 0)
                return null;
            int at = (int)((uint)week * 2654435761u >> 8) % open.Count;
            if (open[at].Item == last && open.Count > 1)
                at = (at + 1) % open.Count;
            return open[at];
        }

        // The wanted boss right now. Picks a new one when a new week has begun.
        public static TrophyWall.Hook? Current(GameState state)
        {
            if (state == null || state.Profile.Level < Contract.UnlockLevel)
                return null;
            SavedWanted saved = state.Wanted;
            int week = state.Clock.WeekKey;
            if (saved.trophy == "" || week > saved.week)
            {
                var open = new List<TrophyWall.Hook>();
                foreach (TrophyWall.Hook hook in TrophyWall.Hooks)
                    if (RaidMapAccess.CanPlay(state, hook.Map))
                        open.Add(hook);
                TrophyWall.Hook? pick = Pick(week, open, saved.trophy);
                if (pick == null)
                    return null;
                saved.week = week;
                saved.trophy = pick.Value.Item;
                saved.paid = false;
            }
            foreach (TrophyWall.Hook hook in TrophyWall.Hooks)
                if (hook.Item == saved.trophy)
                    return hook;
            return null;
        }

        public static bool Is(EnemyDefinition enemy, TrophyWall.Hook? wanted) =>
            enemy != null && enemy.Rank == EnemyRank.Boss && wanted != null && enemy.DisplayName == wanted.Value.Boss;

        // ----- the running raid -----

        // The week does not change in the middle of a raid: read once when the player leaves the camp (RaidDeploy).
        static TrophyWall.Hook? hunted;
        static WantedVariant variant;

        public static void Take(TrophyWall.Hook? wanted, int week)
        {
            hunted = wanted;
            variant = VariantOf(week);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => hunted = null;

        public static bool IsHunted(EnemyDefinition enemy) => !Cheats.ArenaSession.Active && Is(enemy, hunted);
        public static bool IsHuntedTrophy(string item) => !Cheats.ArenaSession.Active && hunted != null && hunted.Value.Item == item;

        public static float HealthOf(EnemyDefinition enemy) =>
            !IsHunted(enemy) ? 1f : variant == WantedVariant.Plated ? PlatedHealth : GuardedHealth;

        // His own squad, not that of another boss on the same map.
        public static float GuardBonus(SquadBrain brain)
        {
            if (hunted == null || variant != WantedVariant.Guarded)
                return 0f;
            foreach (RangedEnemy member in brain.Members)
                if (member != null && IsHunted(member.Definition))
                    return GuardTier;
            return 0f;
        }
    }
}
