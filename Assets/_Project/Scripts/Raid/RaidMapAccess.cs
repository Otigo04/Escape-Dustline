using System;
using System.Collections.Generic;
using Dustline.Quests;
using Dustline.Save;

namespace Dustline.Raid
{
    public enum RaidMapLock
    {
        Open,
        // the player's level is too low
        Level,
        // the level is reached, a quest is still missing
        Quest,
        // announced, there is no scene yet
        ComingSoon
    }

    // Whether the player may go to a map, and the words for it.
    public readonly struct RaidMapStatus
    {
        public readonly RaidMapLock Lock;
        // for the signpost: "Level 10"; empty when open
        public readonly string Short;
        // a sentence for the side panel; empty when open
        public readonly string Text;

        public RaidMapStatus(RaidMapLock mapLock, string shortText, string text)
        {
            Lock = mapLock;
            Short = shortText;
            Text = text;
        }

        public bool Open => Lock == RaidMapLock.Open;
    }

    // The one rule for unlocking maps: a map is open when it exists and the player has its level (and its quest, for the late
    // ones), or when the save keeps it open (GameState.UnlockedMaps: maps an older save could already play, and the cheat menu).
    public static class RaidMapAccess
    {
        public static RaidMapStatus Of(RaidMap map, int level, Func<string, bool> questDone = null, Func<string, bool> keptOpen = null,
            Func<string, string> questName = null)
        {
            bool needsQuest = !string.IsNullOrEmpty(map.UnlockQuest);
            string quest = needsQuest ? questName?.Invoke(map.UnlockQuest) : null;
            if (string.IsNullOrEmpty(quest))
                quest = "a story quest";
            else
                quest = $"\"{quest}\"";

            if (!map.Available)
                return new RaidMapStatus(RaidMapLock.ComingSoon, "Coming soon",
                    needsQuest ? $"Coming soon. Planned for level {map.UnlockLevel} and after {quest}." : $"Coming soon. Planned for level {map.UnlockLevel}.");

            if (keptOpen != null && keptOpen(map.Id))
                return new RaidMapStatus(RaidMapLock.Open, "", "");

            if (level < map.UnlockLevel)
                return new RaidMapStatus(RaidMapLock.Level, $"Level {map.UnlockLevel}",
                    needsQuest
                        ? $"Unlocks at level {map.UnlockLevel} and after {quest}. You are level {level}."
                        : $"Unlocks at level {map.UnlockLevel}. You are level {level}.");

            if (needsQuest && (questDone == null || !questDone(map.UnlockQuest)))
                return new RaidMapStatus(RaidMapLock.Quest, "Quest", $"Finish {quest} to unlock this map.");

            return new RaidMapStatus(RaidMapLock.Open, "", "");
        }

        public static RaidMapStatus Of(GameState state, RaidMap map) => Of(map, state.Profile.Level,
            id => state.QuestsSave.Find(id)?.state == QuestState.Done, state.IsMapKeptOpen, id => QuestRuntime.Pack?.Find(id)?.name);

        // Playable for this player right now. False for ids that are no map. For things that run out (daily orders, season tasks).
        public static bool CanPlay(GameState state, string mapId)
        {
            RaidMap map = Array.Find(RaidMaps.All, m => m.Id == mapId);
            return map != null && Of(state, map).Open;
        }

        // The hardest map the player may go to. Valeria is always open.
        public static RaidMap Best(GameState state) => Array.FindLast(RaidMaps.All, m => Of(state, m).Open) ?? RaidMaps.All[0];
    }

    // The only way from the camp into a raid.
    public static class RaidDeploy
    {
        // False (and nothing happens) without a weapon or if the map is locked.
        public static bool Start(GameState state, RaidMap map, RaidTime time, ICollection<string> contract = null)
        {
            if (!Allowed(state, map))
                return false;
            // alone: the group does not come along
            Coop.CoopSession.Leave();
            RaidTimeChoice.Current = time;
            // more heat than the map has open does not count
            Contract.Take(contract != null && Contract.HeatOf(contract) <= state.Contracts.Open(map.Id) ? contract : null);
            WantedBoss.Take(WantedBoss.Current(state), state.Wanted.week);
            UI.LoadingScreen.Load(map.Scene);
            return true;
        }

        public static bool Allowed(GameState state, RaidMap map) =>
            state != null && map != null && state.Equipment.Weapon != null && RaidMapAccess.Of(state, map).Open;
    }
}
