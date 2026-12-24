using System.Collections.Generic;
using Dustline.Loot;

namespace Dustline.Player
{
    // What is in the magazine, kind by kind: the rounds loaded last leave first. Before, a single special round on top made
    // the whole magazine special, also when it was unloaded again.
    public sealed class LoadedRounds
    {
        readonly List<ItemStack> stacks = new List<ItemStack>(3);

        public int Count { get; private set; }

        // The kind the next shot fires, null if it is empty.
        public ItemDefinition Next => stacks.Count > 0 ? stacks[stacks.Count - 1].Item : null;

        public void Load(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return;
            Count += count;
            int top = stacks.Count - 1;
            if (top >= 0 && stacks[top].Item == item)
                stacks[top] = new ItemStack(item, stacks[top].Count + count);
            else
                stacks.Add(new ItemStack(item, count));
        }

        public void Spend()
        {
            if (stacks.Count == 0)
                return;
            Count--;
            int top = stacks.Count - 1;
            if (stacks[top].Count > 1)
                stacks[top] = new ItemStack(stacks[top].Item, stacks[top].Count - 1);
            else
                stacks.RemoveAt(top);
        }

        public List<ItemStack> TakeAll()
        {
            var all = new List<ItemStack>(stacks);
            stacks.Clear();
            Count = 0;
            return all;
        }
    }
}
