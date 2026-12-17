using System;
using UnityEngine;

namespace Dustline.Economy
{
    // Balance of both currencies. Never negative, never overflows.
    public class Wallet
    {
        int coins;
        int crystals;

        public Wallet(int coins, int crystals)
        {
            this.coins = Mathf.Max(0, coins);
            this.crystals = Mathf.Max(0, crystals);
        }

        public int Coins => coins;
        public int Crystals => crystals;

        public event Action Changed;

        public int Get(Currency currency) => currency == Currency.Coins ? coins : crystals;

        public bool CanAfford(Currency currency, int amount) => amount <= 0 || Get(currency) >= amount;

        // Adds money. Ignores zero and negative amounts, caps at int.MaxValue.
        public void Add(Currency currency, int amount)
        {
            if (amount <= 0)
                return;

            int next = (int)Math.Min((long)Get(currency) + amount, int.MaxValue);
            Set(currency, next);
        }

        // Takes the amount if the balance is high enough. Returns false and changes nothing otherwise.
        public bool TrySpend(Currency currency, int amount)
        {
            if (amount < 0)
                return false;
            if (amount == 0)
                return true;
            if (Get(currency) < amount)
                return false;

            Set(currency, Get(currency) - amount);
            return true;
        }

        void Set(Currency currency, int value)
        {
            if (currency == Currency.Coins)
                coins = value;
            else
                crystals = value;

            Changed?.Invoke();
        }
    }
}
