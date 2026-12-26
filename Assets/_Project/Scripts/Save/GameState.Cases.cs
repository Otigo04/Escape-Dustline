using System;
using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Save
{
    public enum CaseResult
    {
        Ok,
        Unknown,
        MaxLevel,
        NotEnoughCoins,
        MissingMaterials
    }

    // Where goods lie that a trader can buy.
    public enum GoodsPlace
    {
        // the storage and its cases
        Storage,
        Backpack,
        Safe
    }

    // Storage cases (docs/storage-cases.md) and the one way to ask "do I own it", "take it" and "put it away" at home.
    // What lies in a case counts as owned everywhere, so nothing but the storage screen should look at Storage for goods.
    public partial class GameState
    {
        // All cases there are, also the ones that are not bought yet (StorageCase.Owned).
        public IReadOnlyList<StorageCase> Cases { get; } = StorageCase.CreateAll();

        // The bought cases and the storage as one place.
        public OwnedGrids Owned
        {
            get
            {
                var grids = new List<GridInventory>();
                foreach (StorageCase box in Cases)
                    if (box.Owned)
                        grids.Add(box.Grid);
                grids.Add(Storage);
                return new OwnedGrids(grids);
            }
        }

        public int CountOwned(ItemDefinition item) => Owned.Count(item);

        // Takes from the cases first, then from the storage. Returns the number removed.
        public int TakeOwned(ItemDefinition item, int count) => Owned.Take(item, count);

        public bool CanStore(ItemDefinition item, int count) => KeyRing.IsKey(item) || Owned.CanStore(item, count);

        // Into the matching case if it is bought, then into the storage. Returns the rest that did not fit.
        // A key goes on the key ring, there is always room for it.
        public int StoreItem(ItemDefinition item, int count) => StoreItem(new ItemStack(item, count));

        // The same for a stack that keeps its wear.
        public int StoreItem(ItemStack stack)
        {
            if (!KeyRing.IsKey(stack.Item))
                return Owned.Store(stack);
            Keys.Add(stack.Item, stack.Count);
            return 0;
        }

        // The keys the player owns, with him in every raid.
        public KeyRing Keys { get; } = new KeyRing();

        // Hangs up the keys that lie in the grids: after a raid (safe container, a full backpack) and after loading.
        public int HangUpKeys()
        {
            int moved = Keys.TakeFrom(Storage) + Keys.TakeFrom(Backpack) + Keys.TakeFrom(SafeBox);
            foreach (StorageCase box in Cases)
                if (box.Owned)
                    moved += Keys.TakeFrom(box.Grid);
            return moved;
        }

        // Puts one stack of another grid (the backpack) away. Returns the number of pieces moved.
        public int StoreFrom(GridInventory source, GridInventory.Entry entry)
        {
            StorageCase box = CaseFor(entry?.Item);
            int moved = box != null ? source.MoveTo(entry, box.Grid) : 0;
            return moved + source.MoveTo(entry, Storage);
        }

        public StorageCase Case(string id)
        {
            foreach (StorageCase box in Cases)
                if (box.Definition.Id == id)
                    return box;
            return null;
        }

        // The bought case this item belongs in, null if there is none.
        public StorageCase CaseFor(ItemDefinition item)
        {
            foreach (StorageCase box in Cases)
                if (box.Owned && box.Definition.Accepts(item))
                    return box;
            return null;
        }

        public int SortIntoCases(out int left) => SortIntoCases(out left, null);

        // Moves everything that matches from the storage and the loot in the backpack into the bought cases, big things first.
        // Ammo, healing items and grenades in the backpack are packed for the next raid and stay there ("Store loot" leaves
        // them too). What finds no room stays, but only after the case was packed again without gaps.
        // Returns the number of pieces moved, left is the number that stayed behind although it matches, full gets the cases
        // that had no room.
        public int SortIntoCases(out int left, ICollection<StorageCase> full)
        {
            int moved = 0, stayed = 0;
            Batch(() =>
            {
                var matching = new List<(GridInventory From, GridInventory.Entry Entry)>();
                foreach (GridInventory.Entry e in Storage.Entries)
                    if (!e.Hidden && CaseFor(e.Item) != null)
                        matching.Add((Storage, e));
                foreach (GridInventory.Entry e in Backpack.Entries)
                    if (!e.Hidden && !e.Item.IsSupply && CaseFor(e.Item) != null)
                        matching.Add((Backpack, e));
                matching.Sort((a, b) => (b.Entry.Width * b.Entry.Height).CompareTo(a.Entry.Width * a.Entry.Height));

                var packed = new HashSet<StorageCase>();
                foreach (var (from, e) in matching)
                {
                    StorageCase box = CaseFor(e.Item);
                    int count = e.Count;
                    int gone = from.MoveTo(e, box.Grid);
                    if (gone < count && packed.Add(box) && box.Grid.Sort())
                        gone += from.MoveTo(e, box.Grid);
                    moved += gone;
                    stayed += count - gone;
                    if (gone < count && full != null && !full.Contains(box))
                        full.Add(box);
                }
            });
            left = stayed;
            return moved;
        }

        // Whether the case can be bought, or made bigger if it is bought already.
        public CaseResult CheckCase(string id)
        {
            StorageCase box = Case(id);
            if (box == null)
                return CaseResult.Unknown;

            StorageCaseLevel next = box.Next;
            if (next == null)
                return CaseResult.MaxLevel;
            if (!Wallet.CanAfford(Currency.Coins, next.Coins))
                return CaseResult.NotEnoughCoins;

            OwnedGrids owned = Owned;
            foreach (var (itemId, count) in next.Materials)
                if (owned.Count(owned.Find(itemId)) < count)
                    return CaseResult.MissingMaterials;
            return CaseResult.Ok;
        }

        // Buys the case or its next size. Takes nothing if it does not work.
        public CaseResult BuyCase(string id)
        {
            CaseResult check = CheckCase(id);
            if (check != CaseResult.Ok)
                return check;

            StorageCase box = Case(id);
            StorageCaseLevel next = box.Next;
            Batch(() =>
            {
                Wallet.TrySpend(Currency.Coins, next.Coins);
                foreach (var (itemId, count) in next.Materials)
                    TakeOwned(Owned.Find(itemId), count);
                box.RaiseTo(box.Level + 1);
            });
            return CaseResult.Ok;
        }

        // The next size as a gift (season pass). False if it is the biggest already.
        public bool GrowCase(string id)
        {
            StorageCase box = Case(id);
            if (box == null || box.Next == null)
                return false;
            box.RaiseTo(box.Level + 1);
            return true;
        }

        public static string Describe(CaseResult result)
        {
            switch (result)
            {
                case CaseResult.MaxLevel: return "This is the biggest size";
                case CaseResult.NotEnoughCoins: return "Not enough coins";
                case CaseResult.MissingMaterials: return "You are missing materials";
                case CaseResult.Unknown: return "This case is not available";
                default: return string.Empty;
            }
        }

        // The same storage and cases as another state (to try a deal without paying).
        public void CopyStorageFrom(GameState other)
        {
            Batch(() =>
            {
                Storage.CopyFrom(other.Storage);
                for (int i = 0; i < Cases.Count; i++)
                {
                    Cases[i].RaiseTo(other.Cases[i].Level);
                    Cases[i].Grid.CopyFrom(other.Cases[i].Grid);
                }
            });
        }

        // ----- Save -----

        List<SavedCase> SaveCases()
        {
            var saved = new List<SavedCase>();
            foreach (StorageCase box in Cases)
            {
                if (!box.Owned)
                    continue;

                var data = new SavedCase { id = box.Definition.Id, level = box.Level };
                foreach (GridInventory.Entry e in box.Grid.Entries)
                    data.cells.Add(new SavedCell { itemId = e.Item.Id, count = e.Count, x = e.X, y = e.Y, rotated = e.Rotated, wear = e.Wear });
                saved.Add(data);
            }

            return saved;
        }

        // After the storage: what finds no place in its case goes there. Older files have no cases.
        void RestoreCases(List<SavedCase> saved, bool oldShape, ItemCatalog items, List<string> problems)
        {
            if (saved == null)
                return;

            foreach (SavedCase data in saved)
                if (data != null)
                    Case(data.id)?.RaiseTo(data.level);

            foreach (SavedCase data in saved)
            {
                if (data?.cells == null)
                    continue;

                StorageCase box = Case(data.id);
                if (box != null && box.Owned)
                {
                    if (oldShape)
                    {
                        RestoreOldShape(box.Grid, data.cells, items, problems);
                        continue;
                    }
                    MakeRoom(box.Grid, data.cells, items);
                }
                foreach (SavedCell cell in data.cells)
                {
                    if (cell == null || cell.count <= 0)
                        continue;

                    if (items == null || !items.TryGet(cell.itemId, out ItemDefinition item))
                    {
                        problems?.Add($"Unknown item '{cell.itemId}' x{cell.count} in the case '{data.id}' was skipped.");
                        continue;
                    }

                    float wear = GearWear.Clamp(cell.wear);
                    GridInventory.Entry placed = box != null && box.Owned ? box.Grid.Place(item, cell.count, cell.x, cell.y, cell.rotated) : null;
                    if (placed != null)
                        placed.Wear = wear;

                    int rest = cell.count - (placed?.Count ?? 0);
                    int left = KeepItem(new ItemStack(item, rest, wear));
                    if (left > 0)
                        problems?.Add($"Storage is full, {left} of '{cell.itemId}' moved into the backpack.");
                }
            }
        }

        // ----- Events -----

        int batchDepth;
        bool batchChanged;

        // Many moves, one Changed event at the end.
        void Batch(Action work)
        {
            batchDepth++;
            try
            {
                work();
            }
            finally
            {
                batchDepth--;
                if (batchDepth == 0 && batchChanged)
                {
                    batchChanged = false;
                    TellChanged();
                }
            }
        }

        void TellChanged()
        {
            PruneTracked();
            Changed?.Invoke();
        }

        void RaiseChanged()
        {
            if (batchDepth > 0)
                batchChanged = true;
            else
                TellChanged();
        }
    }
}
