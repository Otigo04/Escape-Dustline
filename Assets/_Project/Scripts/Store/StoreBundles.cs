using System;
using System.Collections.Generic;

namespace Dustline.Store
{
    // A number of one item, or of one kind of crate.
    public readonly struct BundlePart
    {
        public readonly string Id;
        public readonly int Count;

        public BundlePart(string id, int count)
        {
            Id = id;
            Count = count;
        }
    }

    // Items that arrive together in one letter. A letter is claimed as a whole, so keep each small enough for a storage
    // that is nearly full.
    public sealed class BundleParcel
    {
        public readonly string Subject;
        public readonly BundlePart[] Items;

        public BundleParcel(string subject, params (string id, int count)[] items)
        {
            Subject = subject;
            Items = Array.ConvertAll(items, i => new BundlePart(i.id, i.count));
        }
    }

    // A bundle for real money. Permanent things (skin, outfit, title) belong to the player for good and come back with
    // Restore purchases; everything else is handed out once.
    public sealed class StoreBundle : StoreOffer
    {
        public string Name { get; }
        public string About;
        // picture in Resources/Icons
        public string Icon;

        // ----- for good -----
        // id in WeaponSkins.Bought
        public string Skin;
        public string PlayerTitle;
        // ids in the CosmeticCatalog
        public string[] Outfit = Array.Empty<string>();

        // ----- handed out once -----
        public int Crystals;
        // openings of crystal crates (Economy.Crates)
        public BundlePart[] Crates = Array.Empty<BundlePart>();
        // sent as letters, so a full storage loses nothing
        public BundleParcel[] Parcels = Array.Empty<BundleParcel>();

        public StoreBundle(string id, string name, decimal fallbackPrice, bool oneTime = false, bool oncePerSave = false)
            : base("bundle_" + id, fallbackPrice, oneTime, oncePerSave) => Name = name;

        public override string Title => Name;
        public override int CrystalTotal => Crystals;
        public bool HasPermanent => Skin != null || PlayerTitle != null || Outfit.Length > 0;

        public IEnumerable<BundlePart> Items
        {
            get
            {
                foreach (BundleParcel parcel in Parcels)
                    foreach (BundlePart part in parcel.Items)
                        yield return part;
            }
        }
    }

    // THE place for what is in a bundle. The shop page, the letters and the tests all read it from here.
    // Weapons and armor: up to Epic in the Founder Bundle, up to Rare in the others (StoreBundleTests). Legendary gear comes
    // from crates and the late maps.
    public static class StoreBundles
    {
        public const string FounderSkin = "founder";

        public static readonly StoreBundle Founder = new StoreBundle("founder", "Founder Bundle", 19.99m, true)
        {
            About = "For everyone who is here from the start. An epic kit and a look nobody else can get.",
            Icon = "bundle_founder",
            Skin = FounderSkin,
            PlayerTitle = "Founder",
            Outfit = new[] { "founder_hat", "founder_jacket", "founder_pants" },
            Crystals = 1000,
            Crates = new[] { new BundlePart("outfit", 3) },
            Parcels = new[]
            {
                new BundleParcel("Founder Bundle: weapons", ("battle_rifle", 1), ("drumbeat_smg", 1)),
                new BundleParcel("Founder Bundle: gear", ("military_ruck", 1), ("assault_rig", 1), ("night_ops_helmet", 1)),
                new BundleParcel("Founder Bundle: ammo and meds", ("ammo_rifle", 280), ("ammo_pistol", 300), ("medkit", 10), ("bandage", 20), ("adrenaline", 3), ("frag_grenade", 6)),
                new BundleParcel("Founder Bundle: materials", ("scrap", 150), ("metal", 100), ("cloth", 100), ("electronics", 30), ("gun_parts", 10))
            }
        };

        public static readonly StoreBundle[] All =
        {
            Founder,
            new StoreBundle("starter", "Starter Bundle", 2.99m, oncePerSave: true)
            {
                About = "A decent kit for the first raids.",
                Icon = "bundle_starter",
                // far more than 2.99 buys as a pack, on purpose: the entry offer, only once per save
                Crystals = 350,
                Parcels = new[]
                {
                    new BundleParcel("Starter Bundle: gear", ("service_pistol", 1), ("raider_helmet", 1), ("pack_scout", 1)),
                    new BundleParcel("Starter Bundle: supplies", ("ammo_pistol", 180), ("medkit", 5), ("bandage", 10))
                }
            },
            new StoreBundle("raider", "Raider Supply", 4.99m, oncePerSave: true)
            {
                About = "Rounds, meds and grenades for many raids.",
                Icon = "bundle_raider",
                Crystals = 500,
                Parcels = new[]
                {
                    new BundleParcel("Raider Supply: rounds", ("ammo_rifle", 280), ("ammo_pistol", 300)),
                    new BundleParcel("Raider Supply: meds and grenades", ("medkit", 10), ("bandage", 20), ("adrenaline", 3), ("frag_grenade", 9))
                }
            },
            new StoreBundle("builder", "Builder Bundle", 9.99m)
            {
                About = "Materials for the camp and the forges.",
                Icon = "bundle_builder",
                Crystals = 500,
                Parcels = new[]
                {
                    new BundleParcel("Builder Bundle: scrap and cloth", ("scrap", 300), ("cloth", 200)),
                    new BundleParcel("Builder Bundle: metal and parts", ("metal", 200), ("electronics", 60), ("gun_parts", 20), ("duct_tape", 20))
                }
            }
        };

        public static StoreBundle Get(string sku) => Array.Find(All, b => b.Sku == sku);

        // The bundle that gives a skin, null if none does.
        public static StoreBundle WithSkin(string skin) => Array.Find(All, b => skin != null && b.Skin == skin);
    }
}
