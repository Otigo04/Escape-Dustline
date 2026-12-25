using System;
using System.Collections.Generic;
using Dustline.Hub;
using Dustline.Pass;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Achievements
{
    // The achievements of the running game: hears of sales and forge jobs over the progress bus, gets every raid from the
    // RaidManager, and tells the player what is new in the camp or on the raid result, never in the fight.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class AchievementTracker
    {
        // Tungelheim Depot: whoever rides the 4:15 out stands in no exit zone (DepotDirector.Leave415)
        const string TrainExit = "The 4:15";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            Progress.Emitted -= OnEvent;
            Progress.Emitted += OnEvent;
        }

        // only while the game runs (edit mode tests emit too)
        static void OnEvent(ProgressEvent e)
        {
            if (!Application.isPlaying || !GameSession.IsLoaded)
                return;
            var book = new AchievementBook(GameSession.Current);
            if (e.Name == "craft")
                book.Crafted();
            else if (e.Name == "sell_coins")
                book.Sold(e.Count);
            else
                return;
            GameSession.MarkDirty();
        }

        // Called once by RaidManager.EndRaid, before the save is written. The tutorial and the arena do not count.
        public static void RaidEnded(RaidManager manager, bool extracted, int loot, int bosses)
        {
            GameState state = GameSession.Current;
            RaidMap map = RaidMaps.ForScene(SceneManager.GetActiveScene().name);
            if (state == null || map == null || manager.TutorialRun || !state.TutorialDone || Cheats.ArenaSession.Active)
                return;

            new AchievementBook(state).RaidEnded(new AchievementRaid
            {
                Map = map.Id,
                Exit = extracted ? ExitUsed(map) : null,
                Extracted = extracted,
                Night = RaidTimeChoice.Current == RaidTime.Night,
                VeryHard = map.Difficulty == RaidDifficulty.VeryHard,
                Kills = manager.Kills,
                Bosses = bosses,
                Loot = loot,
                Doors = RoomsOpened()
            });
        }

        // The exit the player stands in.
        static string ExitUsed(RaidMap map)
        {
            foreach (ExtractionZone zone in UnityEngine.Object.FindObjectsByType<ExtractionZone>())
                if (zone.PlayerInside)
                    return string.IsNullOrEmpty(zone.DisplayName) ? zone.name : zone.DisplayName;
            return map.Id == DepotPlan.MapId ? TrainExit : null;
        }

        // Locked rooms that were opened in this raid: only a key does that, and a room may have two doors.
        static int RoomsOpened()
        {
            var rooms = new HashSet<string>();
            foreach (LockedDoor door in LockedDoor.Active)
                if (!door.IsLocked && door.Room != null)
                    rooms.Add(door.Room.Key);
            return rooms.Count;
        }

        // The line for the raid result, null if there is nothing new.
        public static string TakeNews(GameState state) =>
            state == null || !state.TutorialDone || Cheats.ArenaSession.Active ? null : new AchievementBook(state).TakeNews();

        // Asked by the camp every second. free: nothing lies over the camp, a message would be seen.
        public static void Announce(GameState state, bool free, Action<string> say)
        {
            if (!free || state == null || state.CampStep < (int)CampStep.Done)
                return;
            string news = TakeNews(state);
            if (news == null)
                return;
            say(news);
            // the red dots, and what was told is saved
            state.NotifyStatsChanged();
        }
    }
}
