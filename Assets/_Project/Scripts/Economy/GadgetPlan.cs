using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Loot;

namespace Dustline.Economy
{
    // The tactical gear in one place: throwables that do more than explode, sights and suppressors, with every number.
    // Dustline > Build Gadgets writes it into the assets, the tests read it here. Prices are the same as in
    // tools/economy/data2.js (E.gadgets), recipes are in ForgeRecipes.
    public static class GadgetPlan
    {
        public sealed class Throwable
        {
            public EconomyContent.Item Item;
            public string Asset;
            public GrenadeKind Kind;
            public float Damage, Radius, Fuse, Flight, Range, Effect, Noise;
        }

        public sealed class Attachment
        {
            public EconomyContent.Item Item;
            public EquipSlot Slot;
            public GearModifiers Mods;
            public GunKinds Fits;
            public float Suppression;
            public float WearRate = 1f;
            public bool Thermal;
        }

        // NoiseBus: from this radius on the lake ice and the traps of the forest take a noise for an explosion.
        public const float ExplosionNoise = 25f;

        static EconomyContent.Item Thrown(string id, string asset, string name, Rarity rarity, ItemTag tags, int stack, int sell, int buy, string about) =>
            new EconomyContent.Item(id, asset, name, ItemCategory.Throwable, rarity, tags, 1, 1, stack, sell, buy, "frag_grenade", about);

        static EconomyContent.Item Part(string id, string asset, string name, Rarity rarity, int width, int sell, int buy, string about) =>
            new EconomyContent.Item(id, asset, name, ItemCategory.Equipment, rarity, ItemTag.None, width, 1, 1, sell, buy, "binoculars", about);

        public static readonly Throwable[] Throwables =
        {
            new Throwable
            {
                Item = Thrown("noise_maker", "Item_NoiseMaker", "Noise Maker", Rarity.Common, ItemTag.Household, 5, 4, 15,
                    "A tin can, a battery and a bad idea. Enemies who hear it ring come to look."),
                Asset = "Grenade_NoiseMaker", Kind = GrenadeKind.Decoy, Damage = 1f, Radius = 1.5f, Fuse = 0.8f, Flight = 0.75f, Range = 13f, Effect = 8f, Noise = 19f
            },
            new Throwable
            {
                Item = Thrown("smoke_grenade", "Item_SmokeGrenade", "Smoke Grenade", Rarity.Uncommon, ItemTag.Chemical, 5, 10, 40,
                    "Now you see me. Enemies lose you behind the smoke and shoot at where you were."),
                Asset = "Grenade_Smoke", Kind = GrenadeKind.Smoke, Damage = 1f, Radius = 3.5f, Fuse = 0.9f, Flight = 0.7f, Range = 9f, Effect = 11f, Noise = 8f
            },
            new Throwable
            {
                Item = Thrown("flashbang", "Item_Flashbang", "Flashbang", Rarity.Uncommon, ItemTag.Chemical, 5, 12, 48,
                    "Very bright. Very loud. Blinds every enemy in sight, and you too if you look."),
                Asset = "Grenade_Flashbang", Kind = GrenadeKind.Flash, Damage = 2f, Radius = 7f, Fuse = 1.1f, Flight = 0.7f, Range = 9f, Effect = 3.5f, Noise = 20f
            },
            new Throwable
            {
                Item = Thrown("sticky_bomb", "Item_StickyBomb", "Sticky Bomb", Rarity.Rare, ItemTag.Chemical, 3, 20, 80,
                    "Duct tape makes everything better. Clings to one enemy, then one enemy less."),
                Asset = "Grenade_Sticky", Kind = GrenadeKind.Sticky, Damage = 110f, Radius = 1.8f, Fuse = 0.6f, Flight = 0.6f, Range = 8f, Effect = 2.2f
            },
            new Throwable
            {
                Item = Thrown("tripwire_mine", "Item_TripwireMine", "Tripwire Mine", Rarity.Rare, ItemTag.Chemical | ItemTag.Tools, 3, 22, 90,
                    "Watch your step. They won't. Arms itself, waits, and knows its friends."),
                Asset = "Grenade_Mine", Kind = GrenadeKind.Mine, Damage = 85f, Radius = 2.8f, Fuse = 0.55f, Flight = 0.5f, Range = 5f, Effect = 120f
            }
        };

        const GunKinds LongGuns = GunKinds.Smg | GunKinds.Rifle | GunKinds.Sniper | GunKinds.Lmg | GunKinds.Energy;

        public static readonly Attachment[] Attachments =
        {
            new Attachment
            {
                Item = Part("scope_holo", "Item_ScopeHolo", "Holo Sight", Rarity.Rare, 1, 45, 180, "A ring of light that is always where you want it. The steadiest sight for close work."),
                Slot = EquipSlot.Optic, Mods = new GearModifiers { Spread = 0.22f, Range = 0.06f, View = 0.06f, Reload = 0.04f }
            },
            new Attachment
            {
                Item = Part("scope_3x", "Item_Scope3x", "3x Prism Sight", Rarity.Rare, 1, 60, 240, "A thick little brick of glass. Far enough, steady enough."),
                Slot = EquipSlot.Optic, Fits = LongGuns, Mods = new GearModifiers { Range = 0.27f, View = 0.22f, Spread = 0.08f }
            },
            new Attachment
            {
                Item = Part("scope_6x", "Item_Scope6x", "6x Long Scope", Rarity.Epic, 1, 170, 680, "Count their buttons. Heavy, slow, and nobody gets close enough to complain."),
                Slot = EquipSlot.Optic, Fits = GunKinds.Rifle | GunKinds.Sniper, Mods = new GearModifiers { Range = 0.45f, View = 0.42f, MoveSpeed = -0.05f, Reload = -0.08f }
            },
            new Attachment
            {
                Item = Part("scope_thermal", "Item_ScopeThermal", "Thermal Scope", Rarity.Epic, 1, 260, 7500, "Warm bodies glow. In the dark and through smoke, never through walls."),
                Slot = EquipSlot.Optic, Fits = LongGuns, Mods = new GearModifiers { Range = 0.25f, View = 0.2f }, Thermal = true
            },
            new Attachment
            {
                Item = Part("soda_suppressor", "Item_SodaSuppressor", "Soda Can Suppressor", Rarity.Common, 1, 8, 30, "It works. Barely. Wears out fast."),
                Slot = EquipSlot.Muzzle, Fits = GunKinds.Pistol | GunKinds.Smg, Suppression = 0.45f, WearRate = 4f, Mods = new GearModifiers { Damage = -0.1f, Range = -0.08f }
            },
            new Attachment
            {
                Item = Part("suppressor", "Item_Suppressor", "Suppressor", Rarity.Rare, 2, 90, 360, "Pfft."),
                Slot = EquipSlot.Muzzle, Fits = GunKinds.Pistol | GunKinds.Smg | GunKinds.Rifle, Suppression = 0.6f, WearRate = 1.5f, Mods = new GearModifiers { Damage = -0.07f, Range = -0.06f }
            },
            new Attachment
            {
                Item = Part("suppressor_long", "Item_SuppressorLong", "Long Suppressor", Rarity.Epic, 2, 190, 760, "As long as your arm. They hear the bullet, not where it came from."),
                Slot = EquipSlot.Muzzle, Fits = GunKinds.Rifle | GunKinds.Sniper, Suppression = 0.7f, WearRate = 1.5f, Mods = new GearModifiers { Damage = -0.06f, MoveSpeed = -0.03f }
            }
        };

        public static IEnumerable<EconomyContent.Item> Items => Throwables.Select(t => t.Item).Concat(Attachments.Select(a => a.Item));

        // Traders: stock asset, level of the post, item. The thermal scope is for the last rank and costs like the best guns:
        // the blueprint (BlueprintPlan) is the way to it.
        public static readonly (string stock, int level, string item)[] Shelves =
        {
            ("Quartermaster", 1, "noise_maker"), ("Quartermaster", 2, "smoke_grenade"), ("Quartermaster", 3, "tripwire_mine"),
            ("WeaponDealer", 1, "soda_suppressor"), ("WeaponDealer", 2, "flashbang"), ("WeaponDealer", 3, "sticky_bomb"),
            ("WeaponDealer", 3, "scope_holo"), ("WeaponDealer", 3, "scope_3x"), ("WeaponDealer", 3, "suppressor"),
            ("WeaponDealer", 4, "suppressor_long"), ("WeaponDealer", 5, "scope_6x"),
            ("WeaponDealer", 5, "scope_thermal")
        };

        // Percent of a container table's ordinary weight (like EconomyContent.GearLoot): they take the place of other things, a
        // container does not hold more than before. The loot tiers find everything from Uncommon up by rarity.
        public static readonly (string table, string item, int percent)[] Loot =
        {
            ("Loot_Toolbox", "noise_maker", 3), ("Loot_DuffelBag", "noise_maker", 2),
            ("Loot_SupplyCrate", "smoke_grenade", 3), ("Loot_DuffelBag", "smoke_grenade", 2), ("Loot_CorpseRaider", "smoke_grenade", 2),
            ("Loot_WeaponCase", "flashbang", 4), ("Loot_CorpseRaider", "flashbang", 2),
            ("Loot_WeaponCase", "sticky_bomb", 2), ("Loot_WeaponCase", "tripwire_mine", 2),
            ("Loot_Toolbox", "soda_suppressor", 2), ("Loot_WeaponCase", "suppressor", 1), ("Loot_WeaponCase", "scope_holo", 1)
        };
    }
}
