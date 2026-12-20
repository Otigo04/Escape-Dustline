using System;
using System.Collections.Generic;
using Dustline.Pass;

namespace Dustline.Orders
{
    // The orders block of the save file. Plain fields for JsonUtility; older files lack it and start with no orders
    // (the first look at the board draws them).
    [Serializable]
    public class SavedOrders
    {
        // the drawn orders of today (scope daily, periodKey = day) and this week (weekly, week key)
        public List<PassTask> tasks = new List<PassTask>();
        // extractions in a row without dying (raid_extract_streak)
        public int extractStreak;
        // finished and paid, all time (statistics, later achievements)
        public int dailyDone;
        public int weeklyDone;

        public void Heal()
        {
            if (tasks == null)
                tasks = new List<PassTask>();
            tasks.RemoveAll(t => t == null || string.IsNullOrEmpty(t.id));
        }
    }
}
