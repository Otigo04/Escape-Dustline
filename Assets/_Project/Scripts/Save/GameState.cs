using System;
using System.Collections.Generic;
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

        public GameState(int coins, int crystals)
        {
            Wallet = new Wallet(coins, crystals);
            Storage = new Inventory(StorageCapacity);

            Wallet.Changed += RaiseChanged;
            Storage.Changed += RaiseChanged;
        }

        public Wallet Wallet { get; }

        // The storage in the base (GDD: Storage building).
        public Inventory Storage { get; }

        // Fires when anything that gets saved has changed.
        public event Action Changed;

        public static GameState CreateNew() => new GameState(StartCoins, StartCrystals);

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

            return data;
        }

        // Builds the state from a save. Items the catalog does not know are skipped and listed in problems.
        public static GameState FromSaveData(SaveData data, ItemCatalog catalog, List<string> problems = null)
        {
            var state = new GameState(data.coins, data.crystals);

            foreach (SavedStack saved in data.storage)
            {
                if (saved == null || saved.count <= 0)
                    continue;

                if (catalog == null || !catalog.TryGet(saved.itemId, out ItemDefinition item))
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
