using System;
using System.Collections.Generic;

namespace Dustline.Pass
{
    // The season pass block of the save file (spec section 9). Plain public fields for JsonUtility; older files lack it
    // and get these defaults. Pack data is never saved, only the progress under the pack id.
    [Serializable]
    public class SavedPass
    {
        public string seasonId = "";
        public string packVersion = "";
        public int sp;
        public int dayKey = -1;
        public int daySp;
        public bool premium;
        // crystals, store, grant
        public string premiumSource = "";
        // what premium gives at once was paid; older files lack it, then it is paid on the next load
        public bool instantPaid;
        public List<int> claimedFree = new List<int>();
        public List<int> claimedPremium = new List<int>();
        public List<int> skipped = new List<int>();
        public int overflowClaimed;
        public List<PassTask> tasks = new List<PassTask>();
        public int lastSeenTier;
        public bool settled;
        // extractions in a row without dying (raid_extract_streak)
        public int extractStreak;
        // the tab the gift window showed last (0 daily, 1 pass, 2 challenges), -1 = the pass was never opened this season
        public int lastTab = -1;

        public void Reset(string id, string version)
        {
            seasonId = id ?? "";
            packVersion = version ?? "";
            sp = 0;
            dayKey = -1;
            daySp = 0;
            premium = false;
            premiumSource = "";
            instantPaid = false;
            claimedFree.Clear();
            claimedPremium.Clear();
            skipped.Clear();
            overflowClaimed = 0;
            tasks.Clear();
            lastSeenTier = 0;
            settled = false;
            extractStreak = 0;
            lastTab = -1;
        }

        // JsonUtility leaves lists null in hand-written files.
        public void Heal()
        {
            if (seasonId == null) seasonId = "";
            if (packVersion == null) packVersion = "";
            if (premiumSource == null) premiumSource = "";
            if (claimedFree == null) claimedFree = new List<int>();
            if (claimedPremium == null) claimedPremium = new List<int>();
            if (skipped == null) skipped = new List<int>();
            if (tasks == null) tasks = new List<PassTask>();
            tasks.RemoveAll(t => t == null || string.IsNullOrEmpty(t.id));
        }
    }

    // One drawn challenge: daily (periodKey = day), weekly (week) or season (0).
    [Serializable]
    public class PassTask
    {
        public string id;
        public string scope;
        public int periodKey;
        public int count;
        public bool done;
        public bool claimed;
    }

    // A finished season (title, archive, rerun later).
    [Serializable]
    public class SavedPassResult
    {
        public string id;
        public int tier;
        public bool premium;
    }
}
