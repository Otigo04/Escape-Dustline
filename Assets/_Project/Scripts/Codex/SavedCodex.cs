using System;
using System.Collections.Generic;

namespace Dustline.Codex
{
    // The codex block of the save file. Plain fields for JsonUtility; older files lack it and start with an empty book
    // (what they own is entered on first use).
    [Serializable]
    public class SavedCodex
    {
        // item ids and enemy ids (asset names) that were entered
        public List<string> items = new List<string>();
        public List<string> enemies = new List<string>();
        // paid milestones as "<page>:<percent>". Kept for good, so a growing catalog never pays twice.
        public List<string> claimed = new List<string>();

        public void Heal()
        {
            items ??= new List<string>();
            enemies ??= new List<string>();
            claimed ??= new List<string>();
            items.RemoveAll(string.IsNullOrEmpty);
            enemies.RemoveAll(string.IsNullOrEmpty);
            claimed.RemoveAll(string.IsNullOrEmpty);
        }
    }
}
