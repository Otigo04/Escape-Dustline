using System;
using System.Collections.Generic;
using System.Globalization;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Pass
{
    // A season pack as written in pack.json (spec section 8). Field names follow the JSON, so JsonUtility reads it.
    [Serializable]
    public class PassPack
    {
        public int schema;
        public string id;
        public string version;
        public string kind;
        public string name_key;
        public PackWindow window = new PackWindow();
        public PackBudget budget = new PackBudget();
        public SeasonPassData season_pass;

        // Filled by Load: start, end and grace in local wall time.
        [NonSerialized] public DateTime Start;
        [NonSerialized] public DateTime End;
        [NonSerialized] public DateTime GraceEnd;

        public int TierCount => season_pass.tiers.Count;
        public int Weeks => Math.Max(1, (int)Math.Round((End - Start).TotalDays / 7.0));
        public int Days => Math.Max(1, (int)Math.Round((End - Start).TotalDays));

        // The season name for the screen: "pk.se.staubwinter" shows as "Staubwinter" until strings exist.
        public string DisplayName
        {
            get
            {
                string last = id ?? "";
                int dot = last.LastIndexOf('.');
                if (dot >= 0)
                    last = last.Substring(dot + 1);
                return last.Length > 0 ? char.ToUpperInvariant(last[0]) + last.Substring(1) : "Season";
            }
        }

        public int SpToFinish
        {
            get
            {
                int total = 0;
                foreach (PassTier tier in season_pass.tiers)
                    total += tier.sp;
                return total;
            }
        }

        public PassChallenge Challenge(string challengeId)
        {
            foreach (PassChallenge c in season_pass.challenges)
                if (c.id == challengeId)
                    return c;
            return null;
        }

        // Parses and checks a pack. Null with the errors when anything is wrong: the pass then stays hidden.
        public static PassPack Load(string json, PassChecks checks, List<string> errors)
        {
            PassPack pack;
            try
            {
                pack = JsonUtility.FromJson<PassPack>(json);
            }
            catch (Exception e)
            {
                errors.Add("Pack is not valid JSON: " + e.Message);
                return null;
            }

            if (pack == null || pack.season_pass == null)
            {
                errors.Add("Pack has no season_pass block");
                return null;
            }

            PassValidator.Check(pack, checks, errors);
            return errors.Count == 0 ? pack : null;
        }

        public static bool TryParseTime(string text, out DateTime time) =>
            DateTime.TryParseExact(text, "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    [Serializable]
    public class PackWindow
    {
        public string start;
        public string end;
        public string tz = "local";
        public int grace_hours = 72;
    }

    [Serializable]
    public class PackBudget
    {
        public int coins_in_max;
        public int crystals_in_max;
        public int value_in_max;
    }

    [Serializable]
    public class SeasonPassData
    {
        public PassSp sp = new PassSp();
        public PassPremium premium = new PassPremium();
        public PassSkip skip = new PassSkip();
        public PassOverflow overflow = new PassOverflow();
        public List<PassTier> tiers = new List<PassTier>();
        public List<PassChallenge> challenges = new List<PassChallenge>();
    }

    [Serializable]
    public class PassSp
    {
        public int daily_cap = 400;
        public PassCatchup catchup = new PassCatchup();
        public List<PassSource> sources = new List<PassSource>();
        public PassDraw daily_draw = new PassDraw();
        public int weekly_draw = 4;
    }

    [Serializable]
    public class PassCatchup
    {
        public int behind_tiers = 3;
        public float mult = 1.25f;
    }

    [Serializable]
    public class PassSource
    {
        public string @event;
        public int sp;
        public bool capped;
    }

    [Serializable]
    public class PassDraw
    {
        public int easy = 1;
        public int medium = 1;
        public int hard = 1;
    }

    [Serializable]
    public class PassPremium
    {
        public PassPrice price = new PassPrice();
        // the store product for a later real-money purchase (spec section 15); empty today
        public string iap_sku;
        public bool retroactive = true;
        public int sp_boost;
        // Who claimed premium tiers of an older pack than this may claim them again: their contents were replaced since.
        public string reopens_before;
        // paid the moment premium is bought, whatever tier the player has
        public List<PassReward> instant = new List<PassReward>();
    }

    [Serializable]
    public class PassPrice
    {
        public int crystals;
    }

    [Serializable]
    public class PassSkip
    {
        // the first skip of the season; every further one costs price_step more
        public int price_crystals;
        public int price_step;
        public int max_per_season;
        public int max_tier;
    }

    [Serializable]
    public class PassOverflow
    {
        public int every_sp;
        public int max;
        public List<PassReward> reward = new List<PassReward>();
    }

    [Serializable]
    public class PassTier
    {
        public int tier;
        public int sp;
        // The premium reward waits until the player has this level (0 = at once), so gear cannot arrive too early.
        public int premium_level;
        public List<PassReward> free = new List<PassReward>();
        public List<PassReward> premium = new List<PassReward>();
    }

    [Serializable]
    public class PassReward
    {
        public string kind;
        public string id;
        public int count;
    }

    [Serializable]
    public class PassChallenge
    {
        public string id;
        public string scope;
        public string diff;
        public int sp;
        public string @event;
        public int count;
        public List<string> needs = new List<string>();
        public string tag;
        public string cat;
        public int minLoot;
        public List<int> weeks = new List<int>();
    }

    // What the validator may ask the game. Null functions skip that check (tools, tests without catalogs).
    public class PassChecks
    {
        public Func<string, ItemDefinition> Item;
        public Func<string, bool> CosmeticExists;
        public Func<string, bool> SkinExists;
    }

    // The load-time checks of spec section 12 that the game can run (V1 to V9 and the runtime clamps of LiveGuards).
    public static class PassValidator
    {
        public const int MaxDailyCap = 600;
        public const int MinSkipPrice = 12;
        public const int MaxCrystalsPerTier = 55;
        // the premium track gives back at most this share of its price
        public const float MaxPremiumReturn = 0.5f;

        public static readonly string[] KnownEvents =
        {
            "raid_extract", "raid_death", "daily_claim", "quest_daily", "quest_story", "quest_weekly", "kill", "search", "boss_kill",
            "handin_tag", "handin_cat", "sell_coins", "craft", "raid_extract_night", "raid_extract_value", "raid_extract_streak",
            "quest_done"
        };

        // What this build can pay out; DECO, TITLE, FRAME, PROSPERITY need their systems first (spec P9).
        // CRATE = openings of a crystal crate, CASE = the next size of a storage case, WEAPON_SKIN = one of WeaponSkins.Bought,
        // PERK = one of Profile.Perks, kept forever, premium only.
        public static readonly string[] SupportedKinds = { "ITEM", "COINS", "CRYSTALS", "COSMETIC", "CRATE", "CASE", "WEAPON_SKIN", "PERK" };

        // Never in a track. Premium may make a player stronger (decided by Orhan, 24.12.2026), but not skip the way: no XP, no
        // SP, no finished buildings.
        public static readonly string[] ShortcutKinds = { "XP_BOOST", "SP_BOOST", "TIMER_SKIP" };

        static readonly ItemCategory[] AllowedCategories =
            { ItemCategory.Material, ItemCategory.Consumable, ItemCategory.Ammo, ItemCategory.Component, ItemCategory.Barter, ItemCategory.Throwable };

        // Weapons and armor: only on the premium track, one piece, and no earlier than this tier and player level.
        // Indexed by rarity, Common to Legendary; Unique gear stays with its boss.
        // Epic from tier 5 and level 8: a strong piece after about 25 raids is what premium is bought for (Orhan, 24.12.2026).
        static readonly int[] gearTier = { 1, 1, 1, 5, 28 };
        static readonly int[] gearLevel = { 1, 1, 3, 8, 22 };
        public const int MaxLegendaries = 2;

        public static void Check(PassPack pack, PassChecks checks, List<string> errors)
        {
            SeasonPassData p = pack.season_pass;
            checks = checks ?? new PassChecks();

            if (pack.kind != "season")
                errors.Add($"Pack kind '{pack.kind}' is not a season");
            if (string.IsNullOrEmpty(pack.id))
                errors.Add("Pack has no id");

            // window
            if (!PassPack.TryParseTime(pack.window.start, out pack.Start) || !PassPack.TryParseTime(pack.window.end, out pack.End))
                errors.Add("Window start/end must look like 2027-03-01T04:00:00");
            else if (pack.End <= pack.Start)
                errors.Add("Window ends before it starts");
            if (pack.window.grace_hours < 0)
                errors.Add("grace_hours < 0");
            pack.GraceEnd = pack.End.AddHours(Math.Max(0, pack.window.grace_hours));

            // V1 tiers, V2 kinds, V3 items, V4 budget
            if (p.tiers.Count == 0)
                errors.Add("No tiers");
            int coins = 0, crystals = 0, premiumCrystals = 0, maxTierCrystals = 0, legendaries = 0;
            var cosmeticIds = new HashSet<string>();
            for (int i = 0; i < p.tiers.Count; i++)
            {
                PassTier tier = p.tiers[i];
                if (tier.tier != i + 1)
                    errors.Add($"Tier {tier.tier}: expected {i + 1}");
                if (tier.sp <= 0)
                    errors.Add($"Tier {tier.tier}: sp <= 0");

                int tierCrystals = 0;
                foreach (bool premium in new[] { false, true })
                {
                    List<PassReward> track = premium ? tier.premium : tier.free;
                    string name = $"Tier {tier.tier} {(premium ? "premium" : "free")}";
                    if (track == null || track.Count == 0)
                    {
                        errors.Add(name + ": empty");
                        continue;
                    }

                    foreach (PassReward r in track)
                    {
                        CheckReward(r, name, checks, errors, cosmeticIds, premium ? tier : null, premium);
                        if (r.kind == "ITEM" && checks.Item?.Invoke(r.id) is ItemDefinition gear && gear.IsEquipment && gear.Rarity >= Rarity.Legendary)
                            legendaries++;
                        if (r.kind == "COINS")
                            coins += r.count;
                        if (r.kind == "CRYSTALS")
                        {
                            crystals += r.count;
                            tierCrystals += r.count;
                            if (premium)
                                premiumCrystals += r.count;
                        }
                    }
                }

                maxTierCrystals = Math.Max(maxTierCrystals, tierCrystals);
            }

            if (legendaries > MaxLegendaries)
                errors.Add($"{legendaries} legendary pieces (max {MaxLegendaries})");

            foreach (PassReward r in p.premium.instant)
            {
                CheckReward(r, "Premium at once", checks, errors, cosmeticIds, perks: true);
                if (r.kind == "COINS")
                    coins += r.count;
                if (r.kind == "CRYSTALS")
                {
                    crystals += r.count;
                    premiumCrystals += r.count;
                }
            }

            foreach (PassReward r in p.overflow.reward)
            {
                CheckReward(r, "Overflow", checks, errors, null);
                if (r.kind == "COINS")
                    coins += r.count * Math.Max(0, p.overflow.max);
                if (r.kind == "CRYSTALS")
                    errors.Add("Overflow must not give crystals");
            }
            if (p.overflow.max > 0 && p.overflow.every_sp <= 0)
                errors.Add("Overflow every_sp <= 0");

            if (pack.budget.coins_in_max > 0 && coins > pack.budget.coins_in_max)
                errors.Add($"Coins {coins} over budget {pack.budget.coins_in_max}");
            if (pack.budget.crystals_in_max > 0 && crystals > pack.budget.crystals_in_max)
                errors.Add($"Crystals {crystals} over budget {pack.budget.crystals_in_max}");

            // V5 premium, V6 skip, V7 no boost, LiveGuards clamps
            int price = p.premium.price.crystals;
            if (price <= 0)
                errors.Add("Premium price must be above 0");
            if (premiumCrystals >= price)
                errors.Add($"Premium gives back {premiumCrystals} crystals for a price of {price}: money loop");
            else if (premiumCrystals > price * MaxPremiumReturn)
                errors.Add($"Premium gives back {premiumCrystals} crystals, more than half of its price {price}");
            if (p.premium.sp_boost != 0)
                errors.Add("Premium must not boost SP");
            if (maxTierCrystals > MaxCrystalsPerTier)
                errors.Add($"A tier gives {maxTierCrystals} crystals (max {MaxCrystalsPerTier})");
            if (p.skip.max_per_season > 0)
            {
                if (p.skip.price_crystals <= maxTierCrystals || p.skip.price_crystals < MinSkipPrice)
                    errors.Add($"Skip price {p.skip.price_crystals} must be above the crystals of a tier and at least {MinSkipPrice}");
                if (p.skip.price_step < 0)
                    errors.Add("Skips must not get cheaper");
                if (p.skip.max_tier > p.tiers.Count - 4)
                    errors.Add("Skips must not reach the last 4 tiers");
            }
            if (p.sp.daily_cap <= 0 || p.sp.daily_cap > MaxDailyCap)
                errors.Add($"Daily cap {p.sp.daily_cap} outside 1..{MaxDailyCap}");
            if (p.sp.catchup.mult < 1f || p.sp.catchup.mult > 2f)
                errors.Add("Catch-up multiplier outside 1..2");

            // V8 events and challenges
            foreach (PassSource s in p.sp.sources)
            {
                if (Array.IndexOf(KnownEvents, s.@event) < 0)
                    errors.Add("Unknown event " + s.@event);
                if (s.sp <= 0)
                    errors.Add($"Source {s.@event}: sp <= 0");
            }

            var ids = new HashSet<string>();
            foreach (PassChallenge c in p.challenges)
            {
                if (string.IsNullOrEmpty(c.id) || !ids.Add(c.id))
                    errors.Add($"Challenge id '{c.id}' empty or twice");
                if (Array.IndexOf(KnownEvents, c.@event) < 0)
                    errors.Add($"{c.id}: unknown event {c.@event}");
                if (c.@event == "handin_tag" && string.IsNullOrEmpty(c.tag))
                    errors.Add($"{c.id}: tag missing");
                if (c.count < 1 || c.sp <= 0)
                    errors.Add($"{c.id}: count/sp");
                if (c.scope != "daily" && c.scope != "weekly" && c.scope != "season")
                    errors.Add($"{c.id}: unknown scope {c.scope}");
                if (c.scope == "season" && (c.weeks == null || c.weeks.Count != 2 || c.weeks[0] < 1 || c.weeks[1] < c.weeks[0]))
                    errors.Add($"{c.id}: weeks must be [from, to]");
                if (c.needs != null)
                    foreach (string need in c.needs)
                        if (!need.StartsWith("map:", StringComparison.Ordinal))
                            errors.Add($"{c.id}: unknown condition {need}");
            }

            // V9 draw pools
            foreach (string diff in new[] { "easy", "medium", "hard" })
            {
                int all = 0, plain = 0;
                foreach (PassChallenge c in p.challenges)
                    if (c.scope == "daily" && c.diff == diff)
                    {
                        all++;
                        if (c.needs == null || c.needs.Count == 0)
                            plain++;
                    }
                if (all < 3 || plain < 2)
                    errors.Add($"Daily pool {diff}: needs 3 challenges, 2 of them without condition");
            }

            int weekly = 0;
            foreach (PassChallenge c in p.challenges)
                if (c.scope == "weekly")
                    weekly++;
            if (weekly < p.sp.weekly_draw * 2)
                errors.Add("Weekly pool smaller than twice the draw");
        }

        static void CheckReward(PassReward r, string where, PassChecks checks, List<string> errors, HashSet<string> cosmeticIds, PassTier premiumTier = null, bool perks = false)
        {
            if (r == null)
            {
                errors.Add(where + ": empty reward");
                return;
            }

            if (Array.IndexOf(ShortcutKinds, r.kind) >= 0)
            {
                errors.Add($"{where}: shortcut reward {r.kind}");
                return;
            }
            if (Array.IndexOf(SupportedKinds, r.kind) < 0)
            {
                errors.Add($"{where}: reward kind {r.kind} is not supported");
                return;
            }
            if (r.count < 1)
                errors.Add(where + ": count < 1");

            if (r.kind == "ITEM")
            {
                if (checks.Item == null)
                    return;
                ItemDefinition item = checks.Item(r.id);
                if (item == null)
                    errors.Add($"{where}: item {r.id} is not in the catalog");
                else if (item.IsEquipment)
                    CheckGear(r, item, where, premiumTier, errors);
                else if (Array.IndexOf(AllowedCategories, item.Category) < 0)
                    errors.Add($"{where}: {r.id} is {item.Category}, not allowed");
                else if (item.Rarity > Rarity.Rare)
                    errors.Add($"{where}: {r.id} is above rare");
            }
            else if (r.kind == "COSMETIC")
            {
                if (cosmeticIds != null && !cosmeticIds.Add(r.id ?? ""))
                    errors.Add($"{where}: cosmetic {r.id} twice");
                if (checks.CosmeticExists != null && !checks.CosmeticExists(r.id))
                    errors.Add($"{where}: cosmetic {r.id} does not exist");
            }
            else if (r.kind == "PERK")
            {
                if (!perks)
                    errors.Add($"{where}: perk {r.id} belongs to premium");
                if (Profile.Perks.Get(r.id) == null)
                    errors.Add($"{where}: perk {r.id} does not exist");
                if (!cosmeticIds.Add("perk:" + r.id))
                    errors.Add($"{where}: perk {r.id} twice");
            }
            else if (r.kind == "CRATE" && Economy.Crates.Get(r.id) == null)
                errors.Add($"{where}: crate {r.id} does not exist");
            else if (r.kind == "CASE" && Array.Find(StorageCases.All, c => c.Id == r.id) == null)
                errors.Add($"{where}: storage case {r.id} does not exist");
            else if (r.kind == "WEAPON_SKIN" && checks.SkinExists != null && !checks.SkinExists(r.id))
                errors.Add($"{where}: weapon skin {r.id} does not exist");
        }

        static void CheckGear(PassReward r, ItemDefinition item, string where, PassTier tier, List<string> errors)
        {
            int rarity = (int)item.Rarity;
            if (tier == null)
                errors.Add($"{where}: {r.id} is gear, only for premium tiers");
            else if (rarity >= gearTier.Length)
                errors.Add($"{where}: {r.id} is {item.Rarity} gear, that is never given away");
            else if (r.count != 1)
                errors.Add($"{where}: {r.id} must be one piece");
            else if (tier.tier < gearTier[rarity] || tier.premium_level < gearLevel[rarity])
                errors.Add($"{where}: {r.id} is {item.Rarity} gear, not before tier {gearTier[rarity]} and level {gearLevel[rarity]}");
        }
    }
}
