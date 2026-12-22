using System;
using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Codex
{
    // What a claim paid. Both empty: nothing was waiting.
    public struct CodexReward
    {
        public int Coins;
        public string Title;
        public bool Any => Coins > 0 || Title != null;
    }

    // The collection book of one save: everything found or defeated once stays entered, nothing is used up. Plain C#:
    // the game passes how to pay, tests their own.
    public class CodexBook
    {
        public static readonly int[] Milestones = { 25, 50, 75, 100 };

        public CodexCatalog Catalog { get; }
        public SavedCodex Save { get; }

        readonly Action<int> payCoins;
        readonly Action<string> giveTitle;
        readonly Action changed;
        readonly Action<string> newEntry;
        readonly HashSet<string> items;
        readonly HashSet<string> enemies;

        // changed: the save has to be written. newEntry: the name of something entered by playing (not by the sweep).
        public CodexBook(CodexCatalog catalog, SavedCodex save, Action<int> payCoins = null, Action<string> giveTitle = null,
            Action changed = null, Action<string> newEntry = null)
        {
            Catalog = catalog;
            Save = save;
            this.payCoins = payCoins;
            this.giveTitle = giveTitle;
            this.changed = changed;
            this.newEntry = newEntry;
            Save.Heal();
            items = new HashSet<string>(Save.items);
            enemies = new HashSet<string>(Save.enemies);
        }

        public static int Coins(int percent) => percent == 25 ? 50 : percent == 50 ? 100 : percent == 75 ? 150 : 0;

        // ----- entering -----

        // True if this was the first time.
        public bool Found(ItemDefinition item) => Enter(Catalog.Find(item), items, Save.items);

        public bool Defeated(EnemyDefinition enemy) => Enter(Catalog.Find(enemy), enemies, Save.enemies);

        bool Enter(CodexEntry entry, HashSet<string> set, List<string> saved)
        {
            if (entry == null || !set.Add(entry.Id))
                return false;
            saved.Add(entry.Id);
            changed?.Invoke();
            newEntry?.Invoke(entry.Name);
            return true;
        }

        // Enters everything the player owns (players from before the codex, and what was bought or built). Quiet: no
        // newEntry, one change.
        public void Sweep(GameState state)
        {
            bool dirty = false;
            void Add(ItemDefinition item)
            {
                CodexEntry entry = Catalog.Find(item);
                if (entry == null || !items.Add(entry.Id))
                    return;
                Save.items.Add(entry.Id);
                dirty = true;
            }

            foreach (ItemStack stack in state.Owned.Snapshot())
                Add(stack.Item);
            foreach (GridInventory.Entry e in state.Backpack.Entries)
                if (!e.Hidden)
                    Add(e.Item);
            foreach (GridInventory.Entry e in state.SafeBox.Entries)
                if (!e.Hidden)
                    Add(e.Item);
            foreach (KeyValuePair<EquipSlot, ItemDefinition> worn in state.Equipment.All)
                Add(worn.Value);

            if (dirty)
                changed?.Invoke();
        }

        // ----- reading -----

        public bool Has(CodexEntry entry) => entry != null && (entry.Enemy != null ? enemies : items).Contains(entry.Id);

        public int Count(CodexPage page)
        {
            int n = 0;
            foreach (CodexEntry e in page.Entries)
                if (Has(e))
                    n++;
            return n;
        }

        // whole numbers, so 25 % of 8 is exactly 2
        public bool Reached(CodexPage page, int percent) => page.Entries.Count > 0 && Count(page) * 100 >= percent * page.Entries.Count;

        public bool Claimed(CodexPage page, int percent) => Save.claimed.Contains(Key(page, percent));

        public bool CanClaim(CodexPage page)
        {
            foreach (int percent in Milestones)
                if (!Claimed(page, percent) && Reached(page, percent))
                    return true;
            return false;
        }

        // Pages with a reward waiting (the red dot).
        public int Waiting()
        {
            int n = 0;
            foreach (CodexPage page in Catalog.Pages)
                if (CanClaim(page))
                    n++;
            return n;
        }

        // ----- rewards -----

        // Pays every reached milestone of the page that was not paid before.
        public CodexReward Claim(CodexPage page)
        {
            var reward = new CodexReward();
            bool dirty = false;
            foreach (int percent in Milestones)
            {
                if (Claimed(page, percent) || !Reached(page, percent))
                    continue;
                Save.claimed.Add(Key(page, percent));
                reward.Coins += Coins(percent);
                if (percent == 100)
                    reward.Title = page.Title;
                dirty = true;
            }

            if (!dirty)
                return reward;
            if (reward.Coins > 0)
                payCoins?.Invoke(reward.Coins);
            if (reward.Title != null)
                giveTitle?.Invoke(reward.Title);
            changed?.Invoke();
            return reward;
        }

        static string Key(CodexPage page, int percent) => page.Id + ":" + percent;
    }
}
