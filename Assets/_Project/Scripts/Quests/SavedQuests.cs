using System;
using System.Collections.Generic;

namespace Dustline.Quests
{
    // Where one quest stands. Only quests the player has touched are stored; every other quest is open or locked by its rules.
    public enum QuestState
    {
        Active = 1,
        Done = 2
    }

    [Serializable]
    public class SavedQuest
    {
        public string id;
        public QuestState state = QuestState.Active;
        // progress per objective, in the order of QuestDef.Objectives(choice); live objectives (goods, ranks) stay 0
        public List<int> counts = new List<int>();
        // the option of a decision, empty until picked
        public string choice = "";

        public int Count(int index) => index >= 0 && index < counts.Count ? counts[index] : 0;

        public void Set(int index, int value)
        {
            while (counts.Count <= index)
                counts.Add(0);
            counts[index] = value;
        }

        public SavedQuest Copy() => new SavedQuest { id = id, state = state, counts = new List<int>(counts), choice = choice };
    }

    // The quests block of the save file. Plain fields for JsonUtility; older files lack it and start with no quests.
    [Serializable]
    public class SavedQuests
    {
        public List<SavedQuest> quests = new List<SavedQuest>();
        // shown in the raid HUD (at most QuestPack.MaxTracked)
        public List<string> tracked = new List<string>();
        // world state flags (masterplan 2.5): change dialog and endings, never access
        public List<string> flags = new List<string>();
        public List<string> titles = new List<string>();
        // cosmetics the Tailor does not have yet, given when they exist
        public List<string> cosmetics = new List<string>();
        // deals opened early, "trader:item"
        public List<string> deals = new List<string>();
        // reward items that are not in the game yet or did not fit into storage, paid when possible
        public List<SavedOwed> owed = new List<SavedOwed>();
        // new quests the player has looked at in the journal or at the trader (they stop counting as new)
        public List<string> seen = new List<string>();
        // the quests that are open now, offered or taken (QuestBook.UpdateOpen); one that is done leaves it when the next step
        // of its line has been looked for
        public List<string> wave = new List<string>();
        // up to 0.6.1 the open quests of earlier waves; now they are part of the list above
        public List<string> leftover = new List<string>();
        // the app was closed in the middle of a raid: the next QuestBook.Refresh breaks the running series (STREAK)
        public bool raidLost;

        public SavedQuest Find(string questId)
        {
            foreach (SavedQuest q in quests)
                if (q.id == questId)
                    return q;
            return null;
        }

        public void Heal()
        {
            quests ??= new List<SavedQuest>();
            tracked ??= new List<string>();
            flags ??= new List<string>();
            titles ??= new List<string>();
            cosmetics ??= new List<string>();
            deals ??= new List<string>();
            owed ??= new List<SavedOwed>();
            seen ??= new List<string>();
            wave ??= new List<string>();
            leftover ??= new List<string>();
            quests.RemoveAll(q => q == null || string.IsNullOrEmpty(q.id));
            foreach (SavedQuest q in quests)
            {
                q.counts ??= new List<int>();
                q.choice ??= "";
                if (q.state != QuestState.Active && q.state != QuestState.Done)
                    q.state = QuestState.Active;
            }
            owed.RemoveAll(o => o == null || string.IsNullOrEmpty(o.item) || o.count <= 0);
            tracked.RemoveAll(string.IsNullOrEmpty);
            wave.RemoveAll(string.IsNullOrEmpty);
            foreach (string id in leftover)
                if (!string.IsNullOrEmpty(id) && !wave.Contains(id))
                    wave.Add(id);
            leftover.Clear();
        }
    }

    [Serializable]
    public class SavedOwed
    {
        public string item;
        public int count;
    }
}
