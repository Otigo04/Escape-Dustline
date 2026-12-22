using System;
using Dustline.Economy;
using Dustline.Save;

namespace Dustline.Crafting
{
    // The places in the queue of a forge. Two are always there, the rest is unlocked one after the other: the next three with
    // coins, the ones after that with crystals, each dearer than the one before. An unlocked place counts for both forges.
    public static class CraftPlaces
    {
        public const int Free = 2;
        public const int Max = 20;

        static readonly int[] Coins = { 500, 1500, 4000 };

        // place 6 to 20
        static readonly int[] Crystals = { 15, 25, 40, 55, 75, 95, 120, 145, 175, 205, 240, 275, 315, 355, 400 };

        public static int Unlocked(GameState state) => Math.Min(Max, Free + Math.Max(0, state.CraftPlacesBought));

        // What a place costs (number 3 is the first that has to be unlocked).
        public static (Currency currency, int amount) Price(int number)
        {
            int i = number - Free - 1;
            if (i < 0 || number > Max)
                return (Currency.Coins, 0);
            return i < Coins.Length ? (Currency.Coins, Coins[i]) : (Currency.Crystals, Crystals[i - Coins.Length]);
        }

        public static bool CanUnlock(GameState state)
        {
            int next = Unlocked(state) + 1;
            if (next > Max)
                return false;
            var (currency, amount) = Price(next);
            return state.Wallet.CanAfford(currency, amount);
        }

        // Unlocks the next place.
        public static bool Unlock(GameState state)
        {
            if (!CanUnlock(state))
                return false;

            var (currency, amount) = Price(Unlocked(state) + 1);
            // the place first: paying saves the game
            state.CraftPlacesBought++;
            state.Wallet.TrySpend(currency, amount);
            return true;
        }
    }
}
