using System;
using System.Collections.Generic;

namespace Dustline.Store
{
    // The purchase block of the save file: every store transaction that was paid out. It lies in the same file as the
    // crystals and the mail, so all of it is written together or not at all. Older files lack it: nothing bought yet.
    [Serializable]
    public class SavedStore
    {
        public List<SavedPurchase> purchases = new List<SavedPurchase>();
        // weapon skins that were bought (WeaponSkins.Bought)
        public List<string> skins = new List<string>();
        // crate openings that are paid already
        public List<SavedCrates> crates = new List<SavedCrates>();

        public bool Knows(string transactionId) => purchases.Exists(p => p.transactionId == transactionId);

        public bool Owns(string sku) => purchases.Exists(p => p.sku == sku);

        public bool OwnsSkin(string skin) => skins.Contains(skin);

        public int Crates(string id) => crates.Find(c => c.id == id)?.count ?? 0;

        public void AddCrates(string id, int count)
        {
            SavedCrates saved = crates.Find(c => c.id == id);
            if (saved == null)
                crates.Add(saved = new SavedCrates { id = id });
            saved.count += Math.Max(0, count);
        }

        // Uses one paid opening. False if there is none.
        public bool TakeCrate(string id)
        {
            SavedCrates saved = crates.Find(c => c.id == id);
            if (saved == null || saved.count <= 0)
                return false;
            saved.count--;
            return true;
        }

        public void Heal()
        {
            purchases ??= new List<SavedPurchase>();
            skins ??= new List<string>();
            crates ??= new List<SavedCrates>();
            purchases.RemoveAll(p => p == null || string.IsNullOrEmpty(p.transactionId));
            crates.RemoveAll(c => c == null || string.IsNullOrEmpty(c.id));
        }
    }

    [Serializable]
    public class SavedPurchase
    {
        public string transactionId;
        public string sku;
        public int crystals;
        // came back with Restore purchases: only the permanent things were given
        public bool restored;
        // seconds since 1970, UTC
        public long at;
    }

    [Serializable]
    public class SavedCrates
    {
        public string id;
        public int count;
    }
}
