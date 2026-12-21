using System.Collections.Generic;

namespace Dustline.Loot
{
    // Everything stored at home seen as one place: the bought cases first, the storage last. Goods are taken from and put into
    // the cases before the storage. Clone gives a copy to try something on ("does it fit once the materials are gone?").
    public sealed class OwnedGrids
    {
        readonly List<GridInventory> grids;

        public OwnedGrids(IEnumerable<GridInventory> casesThenStorage) => grids = new List<GridInventory>(casesThenStorage);

        public int Count(ItemDefinition item)
        {
            int n = 0;
            foreach (GridInventory grid in grids)
                n += grid.CountOf(item);
            return n;
        }

        // Returns the number removed.
        public int Take(ItemDefinition item, int count)
        {
            int taken = 0;
            foreach (GridInventory grid in grids)
                if (taken < count)
                    taken += grid.Remove(item, count - taken);
            return taken;
        }

        // Returns the rest that did not fit, like GridInventory.Add.
        public int Store(ItemDefinition item, int count) => Store(new ItemStack(item, count));

        // Keeps the wear of the stack.
        public int Store(ItemStack stack)
        {
            int left = stack.Count;
            foreach (GridInventory grid in grids)
                if (left > 0 && grid.Allows(stack.Item))
                    left = grid.Add(new ItemStack(stack.Item, left, stack.Wear));
            return left < 0 ? 0 : left;
        }

        public bool CanStore(ItemDefinition item, int count) => item == null || count <= 0 || Clone().Store(item, count) == 0;

        public OwnedGrids Clone()
        {
            var copies = new List<GridInventory>();
            foreach (GridInventory grid in grids)
                copies.Add(grid.Clone());
            return new OwnedGrids(copies);
        }

        // Every stack in the order Take uses it up. Do not change the grids while going through it.
        public IEnumerable<GridInventory.Entry> InTakeOrder()
        {
            foreach (GridInventory grid in grids)
                for (int i = grid.Entries.Count - 1; i >= 0; i--)
                    if (!grid.Entries[i].Hidden)
                        yield return grid.Entries[i];
        }

        public List<ItemStack> Snapshot()
        {
            var stacks = new List<ItemStack>();
            foreach (GridInventory grid in grids)
                stacks.AddRange(grid.Snapshot());
            return stacks;
        }

        // The stored item with this id, null if there is none.
        public ItemDefinition Find(string itemId)
        {
            foreach (GridInventory.Entry e in InTakeOrder())
                if (e.Item != null && e.Item.Id == itemId)
                    return e.Item;
            return null;
        }
    }
}
