using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Economy
{
    public enum CrateRewardKind
    {
        Item,
        Coins,
        Cosmetic,
        Decoration
    }

    // One thing that can come out of a crate. Weights are relative inside their crate.
    public readonly struct CrateDrop
    {
        public readonly CrateRewardKind Kind;
        public readonly string Id;
        public readonly int Min, Max;
        public readonly Rarity Rarity;
        public readonly float Weight;

        public CrateDrop(CrateRewardKind kind, string id, int min, int max, Rarity rarity, float weight)
        {
            Kind = kind;
            Id = id;
            Min = Mathf.Max(1, min);
            Max = Mathf.Max(Min, max);
            Rarity = rarity;
            Weight = weight;
        }
    }

    public readonly struct CrateReward
    {
        public readonly CrateDrop Drop;
        public readonly int Count;

        public CrateReward(CrateDrop drop, int count)
        {
            Drop = drop;
            Count = count;
        }
    }

    public class CrateType
    {
        public string Id;
        public string Name;
        public string Blurb;
        public int Price;        // crystals
        public Color Color;
        public CrateDrop[] Drops;

        // Rewards per opening; the best one is the big reveal.
        public const int RewardsPerCrate = 3;
        // The main reward is at least this good.
        public Rarity Guaranteed;
    }

    // The crates sold for crystals. Crystals can be bought for money, so the odds of every
    // single drop have to stay visible (store rules, Store.CrateOdds). Plain C#, tested without a scene.
    public static class Crates
    {
        static CrateDrop I(string id, int min, int max, Rarity r, float w) => new CrateDrop(CrateRewardKind.Item, id, min, max, r, w);
        static CrateDrop C(int min, int max, Rarity r, float w) => new CrateDrop(CrateRewardKind.Coins, "coins", min, max, r, w);
        static CrateDrop K(string id, Rarity r, float w) => new CrateDrop(CrateRewardKind.Cosmetic, id, 1, 1, r, w);
        static CrateDrop D(string id, Rarity r, float w) => new CrateDrop(CrateRewardKind.Decoration, id, 1, 1, r, w);

        public static readonly CrateType[] All =
        {
            new CrateType
            {
                Id = "scrap", Name = "Scrap Crate", Blurb = "Supplies, materials and the odd weapon.", Price = 25,
                Color = new Color(0.72f, 0.56f, 0.36f), Guaranteed = Rarity.Common,
                Drops = new[]
                {
                    I("scrap", 8, 20, Rarity.Common, 16), I("cloth", 6, 14, Rarity.Common, 14), I("metal", 4, 10, Rarity.Common, 12),
                    I("bandage", 2, 4, Rarity.Common, 10), I("ammo_pistol", 30, 60, Rarity.Common, 10), C(60, 150, Rarity.Common, 10),
                    I("medkit", 1, 2, Rarity.Uncommon, 8), I("pack_small", 1, 1, Rarity.Uncommon, 5), I("dust_revolver", 1, 1, Rarity.Uncommon, 5),
                    D("barrel", Rarity.Uncommon, 4), I("rattler_smg", 1, 1, Rarity.Rare, 3), I("electronics", 3, 6, Rarity.Rare, 4),
                    K("hat_helmet", Rarity.Epic, 1.2f), I("gold_ring", 1, 1, Rarity.Epic, 1), I("dustline_ar", 1, 1, Rarity.Legendary, 0.3f)
                }
            },
            new CrateType
            {
                Id = "raider", Name = "Raider Crate", Blurb = "Better guns and gear. Rare or better inside.", Price = 60,
                Color = new Color(0.45f, 0.62f, 0.95f), Guaranteed = Rarity.Rare,
                Drops = new[]
                {
                    I("metal", 10, 20, Rarity.Uncommon, 14), I("electronics", 4, 9, Rarity.Uncommon, 10), I("medkit", 2, 4, Rarity.Uncommon, 12),
                    I("ammo_rifle", 40, 90, Rarity.Uncommon, 10), I("frag_grenade", 2, 4, Rarity.Uncommon, 10), C(200, 450, Rarity.Uncommon, 10),
                    I("rattler_smg", 1, 1, Rarity.Rare, 9), I("pack_big", 1, 1, Rarity.Rare, 7), I("old_watch", 1, 2, Rarity.Rare, 7),
                    D("tent", Rarity.Rare, 5), K("hat_goggles", Rarity.Epic, 3), I("hunting_rifle", 1, 1, Rarity.Epic, 3),
                    I("gold_ring", 1, 2, Rarity.Epic, 3), K("top_gold", Rarity.Legendary, 0.8f), I("dustline_ar", 1, 1, Rarity.Legendary, 1.2f)
                }
            },
            new CrateType
            {
                Id = "warlord", Name = "Warlord Vault", Blurb = "The boss hoard. Epic or better inside.", Price = 150,
                Color = new Color(1f, 0.7f, 0.2f), Guaranteed = Rarity.Epic,
                Drops = new[]
                {
                    I("electronics", 10, 20, Rarity.Rare, 14), I("medkit", 4, 6, Rarity.Rare, 12), I("adrenaline", 2, 4, Rarity.Rare, 10),
                    I("ammo_rifle", 90, 180, Rarity.Rare, 10), C(500, 1200, Rarity.Rare, 10), I("hunting_rifle", 1, 1, Rarity.Epic, 12),
                    I("gold_ring", 2, 4, Rarity.Epic, 10), K("hat_goggles", Rarity.Epic, 8), K("hat_cowboy", Rarity.Epic, 8),
                    I("dustline_ar", 1, 1, Rarity.Legendary, 6), K("top_gold", Rarity.Legendary, 5), C(2500, 4000, Rarity.Legendary, 3)
                }
            },
            new CrateType
            {
                Id = "medic", Name = "Medic Crate", Blurb = "Bandages, kits and the odd adrenaline shot.", Price = 40,
                Color = new Color(0.4f, 0.85f, 0.5f), Guaranteed = Rarity.Uncommon,
                Drops = new[]
                {
                    I("bandage", 4, 8, Rarity.Common, 14), I("painkillers", 3, 6, Rarity.Common, 12), I("energy_bar", 4, 8, Rarity.Common, 10),
                    C(50, 120, Rarity.Common, 8), I("medkit", 2, 4, Rarity.Uncommon, 14), C(120, 260, Rarity.Uncommon, 8),
                    I("silver_locket", 1, 2, Rarity.Uncommon, 4), I("adrenaline", 1, 3, Rarity.Rare, 10), I("medkit", 5, 8, Rarity.Rare, 6),
                    I("adrenaline", 4, 6, Rarity.Epic, 3), C(1500, 2500, Rarity.Legendary, 1)
                }
            },
            new CrateType
            {
                Id = "armory", Name = "Armory Crate", Blurb = "Guns and ammunition. Rare or better inside.", Price = 90,
                Color = new Color(0.95f, 0.45f, 0.25f), Guaranteed = Rarity.Rare,
                Drops = new[]
                {
                    I("ammo_pistol", 40, 90, Rarity.Common, 10), I("ammo_rifle", 30, 60, Rarity.Uncommon, 10), I("energy_cell", 20, 40, Rarity.Uncommon, 8),
                    I("frag_grenade", 2, 5, Rarity.Uncommon, 10), I("ammo_pistol_ap", 30, 60, Rarity.Uncommon, 6), I("ammo_rifle_ap", 30, 60, Rarity.Uncommon, 6),
                    I("ammo_rifle_hp", 20, 40, Rarity.Rare, 6), I("ammo_pistol_hp", 20, 40, Rarity.Rare, 5), I("energy_cell_hp", 15, 30, Rarity.Rare, 4),
                    I("sawed_off", 1, 1, Rarity.Uncommon, 8), I("dust_revolver", 1, 1, Rarity.Uncommon, 8),
                    I("rattler_smg", 1, 1, Rarity.Rare, 10), I("hand_cannon", 1, 1, Rarity.Rare, 9), I("arc_pistol", 1, 1, Rarity.Rare, 8),
                    I("hunting_rifle", 1, 1, Rarity.Epic, 7), I("ridge_dmr", 1, 1, Rarity.Epic, 6), I("grinder_lmg", 1, 1, Rarity.Epic, 5),
                    I("tesla_scatter", 1, 1, Rarity.Epic, 5), I("plasma_rifle", 1, 1, Rarity.Epic, 3),
                    I("dustline_ar", 1, 1, Rarity.Legendary, 3), I("rail_gun", 1, 1, Rarity.Legendary, 1.2f)
                }
            },
            new CrateType
            {
                Id = "plate", Name = "Plate Crate", Blurb = "Armor and packs. Rare or better inside.", Price = 100,
                Color = new Color(0.62f, 0.68f, 0.78f), Guaranteed = Rarity.Rare,
                Drops = new[]
                {
                    I("metal", 8, 16, Rarity.Common, 10), I("cloth", 8, 16, Rarity.Common, 10), C(60, 140, Rarity.Common, 6),
                    I("raider_helmet", 1, 1, Rarity.Uncommon, 9), I("runner_boots", 1, 1, Rarity.Uncommon, 9), I("pack_scout", 1, 1, Rarity.Uncommon, 7),
                    I("plate_carrier", 1, 1, Rarity.Rare, 9), I("riot_helmet", 1, 1, Rarity.Rare, 8), I("heavy_boots", 1, 1, Rarity.Rare, 8),
                    I("pack_big", 1, 1, Rarity.Rare, 6), I("warlord_plate", 1, 1, Rarity.Epic, 5), K("hat_helmet", Rarity.Epic, 3),
                    K("top_gold", Rarity.Legendary, 1), C(3000, 5000, Rarity.Legendary, 1.5f)
                }
            },
            new CrateType
            {
                Id = "outfit", Name = "Outfit Crate", Blurb = "Hair, hats, jackets and camp decorations.", Price = 80,
                Color = new Color(0.7f, 0.45f, 0.95f), Guaranteed = Rarity.Uncommon,
                Drops = new[]
                {
                    C(50, 120, Rarity.Common, 12), K("hat_cap", Rarity.Common, 8), K("pants_basic", Rarity.Common, 6),
                    K("hat_beanie", Rarity.Uncommon, 10), K("hair_bun", Rarity.Uncommon, 8), K("top_red", Rarity.Uncommon, 9), K("top_blue", Rarity.Uncommon, 9),
                    K("pants_camo", Rarity.Uncommon, 7), D("campfire", Rarity.Uncommon, 6), D("bench", Rarity.Uncommon, 6),
                    K("hair_mohawk", Rarity.Rare, 8), K("hat_cowboy", Rarity.Rare, 8), K("top_black", Rarity.Rare, 8), D("lamp", Rarity.Rare, 5),
                    K("hat_goggles", Rarity.Epic, 6), K("hat_helmet", Rarity.Epic, 6), K("hair_long", Rarity.Epic, 5),
                    K("top_gold", Rarity.Legendary, 3)
                }
            },
            new CrateType
            {
                Id = "treasure", Name = "Treasure Chest", Blurb = "Rings, coins and the finest guns. Epic or better.", Price = 220,
                Color = new Color(1f, 0.82f, 0.25f), Guaranteed = Rarity.Epic,
                Drops = new[]
                {
                    C(200, 500, Rarity.Common, 10), I("metal", 10, 20, Rarity.Common, 8), I("silver_locket", 2, 3, Rarity.Uncommon, 8),
                    I("old_watch", 3, 5, Rarity.Rare, 8), I("gold_ring", 2, 4, Rarity.Epic, 14), C(1500, 3000, Rarity.Epic, 12),
                    I("plasma_rifle", 1, 1, Rarity.Epic, 6), I("warlord_plate", 1, 1, Rarity.Epic, 6), I("tesla_scatter", 1, 1, Rarity.Epic, 5),
                    I("dustline_ar", 1, 1, Rarity.Legendary, 4), I("rail_gun", 1, 1, Rarity.Legendary, 2), K("top_gold", Rarity.Legendary, 3),
                    C(5000, 9000, Rarity.Legendary, 3)
                }
            }
        };

        public static CrateType Get(string id) => Array.Find(All, c => c.Id == id);

        // The rewards, weakest first: the last one is the main prize.
        public static List<CrateReward> Roll(CrateType crate, System.Random random)
        {
            var rewards = new List<CrateReward> { Pick(crate, random, crate.Guaranteed) };
            while (rewards.Count < CrateType.RewardsPerCrate)
                rewards.Add(Pick(crate, random, Rarity.Common));
            rewards.Sort((a, b) => a.Drop.Rarity.CompareTo(b.Drop.Rarity));
            return rewards;
        }

        public static CrateReward Pick(CrateType crate, System.Random random, Rarity atLeast)
        {
            float total = 0f;
            foreach (CrateDrop d in crate.Drops)
                if (d.Rarity >= atLeast)
                    total += d.Weight;

            float target = (float)random.NextDouble() * total;
            CrateDrop chosen = default;
            foreach (CrateDrop d in crate.Drops)
            {
                if (d.Rarity < atLeast)
                    continue;

                chosen = d;
                target -= d.Weight;
                if (target < 0f)
                    break;
            }

            return new CrateReward(chosen, random.Next(chosen.Min, chosen.Max + 1));
        }

        // Chance of each rarity for the main reward, 0 to 1.
        public static List<(Rarity rarity, float chance)> Odds(CrateType crate)
        {
            var sums = new SortedDictionary<Rarity, float>();
            float total = 0f;
            foreach (CrateDrop d in crate.Drops)
            {
                if (d.Rarity < crate.Guaranteed)
                    continue;

                sums.TryGetValue(d.Rarity, out float sum);
                sums[d.Rarity] = sum + d.Weight;
                total += d.Weight;
            }

            var odds = new List<(Rarity, float)>();
            foreach (KeyValuePair<Rarity, float> pair in sums)
                odds.Add((pair.Key, pair.Value / total));
            return odds;
        }

        // An opening from a bundle is used first, then crystals.
        public static bool CanOpen(CrateType crate, GameState state) =>
            state.StoreSave.Crates(crate.Id) > 0 || state.Wallet.CanAfford(Currency.Crystals, crate.Price);

        // Pays for the crate and puts everything where it belongs right away, so closing the game during the show loses
        // nothing. Null if there are not enough crystals.
        public static List<CrateReward> Open(CrateType crate, GameState state, ItemCatalog items, CosmeticCatalog cosmetics, System.Random random)
        {
            if (crate == null || !(state.StoreSave.TakeCrate(crate.Id) || state.Wallet.TrySpend(Currency.Crystals, crate.Price)))
                return null;

            List<CrateReward> rewards = Roll(crate, random);
            foreach (CrateReward reward in rewards)
                Grant(crate, reward, state, items, cosmetics);
            return rewards;
        }

        // Coins paid instead of something that cannot be taken (owned outfit); items without room go to the mailbox.
        public static int Compensation(Rarity rarity) => 40 << (int)rarity;

        static void Grant(CrateType crate, CrateReward reward, GameState state, ItemCatalog items, CosmeticCatalog cosmetics)
        {
            CrateDrop drop = reward.Drop;
            switch (drop.Kind)
            {
                case CrateRewardKind.Coins:
                    state.Wallet.Add(Currency.Coins, reward.Count);
                    break;

                case CrateRewardKind.Decoration:
                    if (!state.Layout.AddOwned(drop.Id, reward.Count))
                        state.Wallet.Add(Currency.Coins, Compensation(drop.Rarity));
                    break;

                case CrateRewardKind.Cosmetic:
                    if (cosmetics == null || !cosmetics.TryGet(drop.Id, out CosmeticDefinition cosmetic) || !state.Wardrobe.Grant(cosmetic))
                        state.Wallet.Add(Currency.Coins, Compensation(drop.Rarity));
                    break;

                default:
                    if (items == null || !items.TryGet(drop.Id, out ItemDefinition item))
                    {
                        state.Wallet.Add(Currency.Coins, Compensation(drop.Rarity));
                        break;
                    }

                    int left = state.StoreItem(item, reward.Count);
                    if (left > 0)
                        Store.StoreGoods.SendRest(state, crate.Name, drop.Id, left);
                    break;
            }
        }
    }
}
