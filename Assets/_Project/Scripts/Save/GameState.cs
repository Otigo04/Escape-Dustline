using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Save
{
    // Everything the player owns between raids. Plain C#, so it can be built and checked without a scene.
    public class GameState
    {
        // Placeholder values until balancing (docs/base-plan.md).
        public const int StartCoins = 200;
        public const int StartCrystals = 20;
        public const int StorageCapacity = 100;

        // Used when no placeable catalog is given (tests): an empty plot that knows nothing.
        sealed class EmptyCatalog : IPlaceableCatalog
        {
            public bool TryGet(string id, out PlaceableInfo info)
            {
                info = default;
                return false;
            }
        }

        public GameState(int coins, int crystals, BaseLayout layout = null)
        {
            Wallet = new Wallet(coins, crystals);
            Storage = new Inventory(StorageCapacity);
            Layout = layout ?? new BaseLayout(PlaceableCatalog.DefaultPlotWidth, PlaceableCatalog.DefaultPlotDepth, new EmptyCatalog());

            Wallet.Changed += RaiseChanged;
            Storage.Changed += RaiseChanged;
            Layout.Changed += RaiseChanged;
        }

        public Wallet Wallet { get; }

        // The storage in the base (GDD: Storage building).
        public Inventory Storage { get; }

        // Buildings and decorations on the base plot.
        public BaseLayout Layout { get; }

        // Fires when anything that gets saved has changed.
        public event Action Changed;

        public static GameState CreateNew(PlaceableCatalog placeables = null)
        {
            BaseLayout layout = placeables != null ? placeables.CreateStartLayout() : null;
            return new GameState(StartCoins, StartCrystals, layout);
        }

        // Puts stacks into storage. Returns how many items did not fit.
        public int DepositToStorage(IEnumerable<ItemStack> stacks)
        {
            int notStored = 0;
            foreach (ItemStack stack in stacks)
                notStored += Storage.Add(stack.Item, stack.Count);
            return notStored;
        }

        // Sells up to count pieces from storage. Returns the coins that were paid.
        public int SellFromStorage(ItemDefinition item, int count)
        {
            if (item == null || count <= 0)
                return 0;

            int sold = Storage.Remove(item, count);
            long coins = (long)sold * item.SellValue;
            int paid = (int)Math.Min(coins, int.MaxValue);
            Wallet.Add(Currency.Coins, paid);
            return paid;
        }

        public SaveData ToSaveData()
        {
            SaveData data = SaveData.CreateEmpty();
            data.coins = Wallet.Coins;
            data.crystals = Wallet.Crystals;

            foreach (ItemStack stack in Storage.Snapshot())
                data.storage.Add(new SavedStack { itemId = stack.Item.Id, count = stack.Count });

            foreach (PlacedObject placed in Layout.Objects)
            {
                data.placed.Add(new PlacedObject
                {
                    uid = placed.uid,
                    definitionId = placed.definitionId,
                    x = placed.x,
                    z = placed.z,
                    rotation = placed.rotation
                });
            }

            foreach (KeyValuePair<string, int> pair in Layout.OwnedCounts)
                data.ownedDecorations.Add(new SavedDecoration { definitionId = pair.Key, count = pair.Value });

            return data;
        }

        // Builds the state from a save. Things the catalogs do not know are skipped and listed in problems.
        // Buildings that are missing from the save (old file, or a building added by an update) are added.
        public static GameState FromSaveData(SaveData data, ItemCatalog items, PlaceableCatalog placeables = null, List<string> problems = null)
        {
            BaseLayout layout = null;
            if (placeables != null)
            {
                layout = new BaseLayout(PlaceableCatalog.DefaultPlotWidth, PlaceableCatalog.DefaultPlotDepth, placeables);

                var owned = new List<KeyValuePair<string, int>>();
                foreach (SavedDecoration saved in data.ownedDecorations)
                    if (saved != null)
                        owned.Add(new KeyValuePair<string, int>(saved.definitionId ?? string.Empty, saved.count));

                layout.Restore(data.placed, owned, problems);
                placeables.EnsureBuildings(layout);
            }

            var state = new GameState(data.coins, data.crystals, layout);

            foreach (SavedStack saved in data.storage)
            {
                if (saved == null || saved.count <= 0)
                    continue;

                if (items == null || !items.TryGet(saved.itemId, out ItemDefinition item))
                {
                    problems?.Add($"Unknown item '{saved.itemId}' x{saved.count} was skipped.");
                    continue;
                }

                int leftover = state.Storage.Add(item, saved.count);
                if (leftover > 0)
                    problems?.Add($"Storage is full, {leftover} of '{saved.itemId}' did not fit.");
            }

            return state;
        }

        void RaiseChanged() => Changed?.Invoke();
    }
}
