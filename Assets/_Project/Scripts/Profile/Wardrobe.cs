using System;
using System.Collections.Generic;
using Dustline.Economy;

namespace Dustline.Profile
{
    public enum WardrobeResult
    {
        Ok,
        Unknown,
        AlreadyOwned,
        NotOwned,
        NotEnoughCoins,
        NotEnoughCrystals
    }

    // The cosmetics the player owns and what is currently worn. Free cosmetics count as owned from the start.
    public class Wardrobe
    {
        readonly HashSet<string> owned = new HashSet<string>();
        readonly CosmeticCatalog catalog;

        public Wardrobe(CosmeticCatalog catalog)
        {
            this.catalog = catalog;
            Look = new Appearance();
        }

        public Appearance Look { get; private set; }
        public event Action Changed;

        public IEnumerable<string> OwnedIds => owned;

        public bool Owns(CosmeticDefinition cosmetic) => cosmetic != null && (cosmetic.IsFree || owned.Contains(cosmetic.Id));

        public WardrobeResult Buy(CosmeticDefinition cosmetic, Wallet wallet)
        {
            if (cosmetic == null)
                return WardrobeResult.Unknown;
            if (Owns(cosmetic))
                return WardrobeResult.AlreadyOwned;
            if (cosmetic.StoreOnly)
                return WardrobeResult.Unknown;
            if (!wallet.CanAfford(Currency.Coins, cosmetic.CoinPrice))
                return WardrobeResult.NotEnoughCoins;
            if (!wallet.CanAfford(Currency.Crystals, cosmetic.CrystalPrice))
                return WardrobeResult.NotEnoughCrystals;

            wallet.TrySpend(Currency.Coins, cosmetic.CoinPrice);
            wallet.TrySpend(Currency.Crystals, cosmetic.CrystalPrice);
            owned.Add(cosmetic.Id);
            Changed?.Invoke();
            return WardrobeResult.Ok;
        }

        // A cosmetic that was won. False if it is owned already.
        public bool Grant(CosmeticDefinition cosmetic)
        {
            if (cosmetic == null || Owns(cosmetic))
                return false;

            owned.Add(cosmetic.Id);
            Changed?.Invoke();
            return true;
        }

        // Part of a purchase: kept by id, so it cannot get lost even if this version does not know the piece yet.
        public void GrantBought(string id)
        {
            if (!string.IsNullOrEmpty(id) && owned.Add(id))
                Changed?.Invoke();
        }

        // Wears an owned cosmetic. For optional slots (hat, backpack, hair) Unwear takes it off.
        public WardrobeResult Wear(CosmeticDefinition cosmetic)
        {
            if (cosmetic == null)
                return WardrobeResult.Unknown;
            if (!Owns(cosmetic))
                return WardrobeResult.NotOwned;

            Set(cosmetic.Slot, cosmetic.Id);
            Changed?.Invoke();
            return WardrobeResult.Ok;
        }

        public void Unwear(CosmeticSlot slot)
        {
            // Top and pants always need something.
            if (slot == CosmeticSlot.Top || slot == CosmeticSlot.Pants)
                return;

            Set(slot, "");
            Changed?.Invoke();
        }

        public string WornId(CosmeticSlot slot)
        {
            switch (slot)
            {
                case CosmeticSlot.Hair: return Look.hair;
                case CosmeticSlot.Hat: return Look.hat;
                case CosmeticSlot.Top: return Look.top;
                case CosmeticSlot.Pants: return Look.pants;
                default: return Look.backpack;
            }
        }

        public bool IsWorn(CosmeticDefinition cosmetic) => cosmetic != null && WornId(cosmetic.Slot) == cosmetic.Id;

        public void SetSkinTone(int index)
        {
            Look.skinTone = Math.Max(0, Math.Min(index, CharacterPalette.SkinTones.Length - 1));
            Changed?.Invoke();
        }

        public void SetHairColor(int index)
        {
            Look.hairColor = Math.Max(0, Math.Min(index, CharacterPalette.HairColors.Length - 1));
            Changed?.Invoke();
        }

        // Replaces the state from a save. Worn items the player does not own (or that no longer exist) fall back to defaults.
        public void Restore(Appearance look, IEnumerable<string> ownedIds)
        {
            owned.Clear();
            if (ownedIds != null)
                foreach (string id in ownedIds)
                    if (!string.IsNullOrEmpty(id))
                        owned.Add(id);

            Look = look != null ? look.Copy() : new Appearance();
            Look.skinTone = Math.Max(0, Math.Min(Look.skinTone, CharacterPalette.SkinTones.Length - 1));
            Look.hairColor = Math.Max(0, Math.Min(Look.hairColor, CharacterPalette.HairColors.Length - 1));

            var defaults = new Appearance();
            Look.hair = Validate(Look.hair, CosmeticSlot.Hair, defaults.hair);
            Look.hat = Validate(Look.hat, CosmeticSlot.Hat, "");
            Look.top = Validate(Look.top, CosmeticSlot.Top, defaults.top);
            Look.pants = Validate(Look.pants, CosmeticSlot.Pants, defaults.pants);
            // backpacks are gear now, an old cosmetic one is dropped
            Look.backpack = "";
        }

        string Validate(string id, CosmeticSlot slot, string fallback)
        {
            if (string.IsNullOrEmpty(id))
                return fallback;

            if (catalog != null && catalog.TryGet(id, out CosmeticDefinition c) && c.Slot == slot && Owns(c))
                return id;

            return fallback;
        }

        void Set(CosmeticSlot slot, string id)
        {
            switch (slot)
            {
                case CosmeticSlot.Hair: Look.hair = id; break;
                case CosmeticSlot.Hat: Look.hat = id; break;
                case CosmeticSlot.Top: Look.top = id; break;
                case CosmeticSlot.Pants: Look.pants = id; break;
                default: Look.backpack = id; break;
            }
        }

        public static string Describe(WardrobeResult result)
        {
            switch (result)
            {
                case WardrobeResult.AlreadyOwned: return "You already own this";
                case WardrobeResult.NotOwned: return "Buy this first";
                case WardrobeResult.NotEnoughCoins: return "Not enough coins";
                case WardrobeResult.NotEnoughCrystals: return "Not enough crystals";
                case WardrobeResult.Unknown: return "This is not available";
                default: return string.Empty;
            }
        }
    }
}
