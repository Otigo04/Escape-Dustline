using System;
using System.Collections.Generic;

namespace Dustline.Store
{
    // The purchase block of the save file: every store transaction that was paid out. It lies in the same file as the
    // crystals, so both are written together or not at all. Older files lack it: nothing bought yet.
    [Serializable]
    public class SavedStore
    {
        public List<SavedPurchase> purchases = new List<SavedPurchase>();

        public bool Knows(string transactionId)
        {
            foreach (SavedPurchase p in purchases)
                if (p.transactionId == transactionId)
                    return true;
            return false;
        }

        public void Heal()
        {
            purchases ??= new List<SavedPurchase>();
            purchases.RemoveAll(p => p == null || string.IsNullOrEmpty(p.transactionId));
        }
    }

    [Serializable]
    public class SavedPurchase
    {
        public string transactionId;
        public string sku;
        public int crystals;
        // seconds since 1970, UTC
        public long at;
    }
}
