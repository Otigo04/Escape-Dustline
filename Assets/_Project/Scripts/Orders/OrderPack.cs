using System;
using System.Collections.Generic;
using Dustline.Pass;
using UnityEngine;

namespace Dustline.Orders
{
    // One daily or weekly order (questline masterplan 11.1/11.2). The task part is the season pass challenge schema
    // (event, count, needs, tag, cat, minLoot), counted by the same code (Pass.ChallengeCount); the order adds its rewards.
    [Serializable]
    public class OrderDef : PassChallenge
    {
        // short title shown above the task, e.g. "Patrol"
        public string name = "";
        public int xp;
        public int coins;
        public int crystals;
    }

    [Serializable]
    public class OrderDraw
    {
        public int easy = 1;
        public int medium = 1;
        public int hard = 1;

        public int For(string diff) => diff == "easy" ? easy : diff == "medium" ? medium : diff == "hard" ? hard : 0;
    }

    // A file of orders in Resources/Orders. More files (events, later content) only add orders to the pools:
    // the draw settings come from the base file. JsonUtility-friendly: lists of plain classes only.
    [Serializable]
    public class OrderPack
    {
        public const string BaseId = "orders.base";
        public static readonly string[] Difficulties = { "easy", "medium", "hard" };

        // what an order may count; anything else would never finish
        public static readonly string[] KnownEvents =
        {
            "raid_extract", "raid_extract_night", "raid_extract_value", "raid_extract_streak", "raid_death",
            "kill", "search", "boss_kill", "handin_tag", "handin_cat", "sell_coins", "craft", "quest_story", "quest_daily",
            "daily_claim", "quest_done"
        };

        // Design floors (masterplan 11.1/11.2, analyse-progression F9) and the weekly crystal cap (liveops 3.5).
        public const int MinDailyXp = 400;
        public const int MinWeeklyXp = 2000;
        public const int WeeklyCrystalCap = 8;

        public int schema = 1;
        public string id = "";
        public OrderDraw daily_draw = new OrderDraw();
        public int weekly_draw = 4;
        public List<OrderDef> orders = new List<OrderDef>();

        public OrderDef Find(string orderId)
        {
            foreach (OrderDef o in orders)
                if (o.id == orderId)
                    return o;
            return null;
        }

        // Reads and checks one file. Null (and the reasons in errors) if it is broken.
        public static OrderPack Load(string json, List<string> errors)
        {
            OrderPack pack;
            try
            {
                pack = JsonUtility.FromJson<OrderPack>(json);
            }
            catch (Exception ex)
            {
                errors?.Add("not valid JSON: " + ex.Message);
                return null;
            }

            if (pack == null)
            {
                errors?.Add("empty file");
                return null;
            }

            pack.Heal();
            List<string> found = Validate(pack, pack.id == BaseId);
            if (found.Count == 0)
                return pack;
            errors?.AddRange(found);
            return null;
        }

        void Heal()
        {
            if (id == null) id = "";
            if (daily_draw == null) daily_draw = new OrderDraw();
            if (orders == null) orders = new List<OrderDef>();
            orders.RemoveAll(o => o == null);
            foreach (OrderDef o in orders)
            {
                if (o.needs == null) o.needs = new List<string>();
                if (o.weeks == null) o.weeks = new List<int>();
                if (o.name == null) o.name = "";
            }
        }

        // The checks of a file. isBase: the file that also sets the draws, so its pools must be big enough.
        public static List<string> Validate(OrderPack pack, bool isBase)
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(pack.id))
                errors.Add("id missing");

            var ids = new HashSet<string>();
            int maxWeeklyCrystals = 0;
            foreach (OrderDef o in pack.orders)
            {
                string at = $"order '{o.id}'";
                if (string.IsNullOrEmpty(o.id) || !ids.Add(o.id))
                    errors.Add($"{at}: id missing or used twice");
                if (o.scope != "daily" && o.scope != "weekly")
                    errors.Add($"{at}: scope must be daily or weekly");
                if (o.scope == "daily" && Array.IndexOf(Difficulties, o.diff) < 0)
                    errors.Add($"{at}: a daily order needs diff easy, medium or hard");
                if (Array.IndexOf(KnownEvents, o.@event) < 0)
                    errors.Add($"{at}: unknown event '{o.@event}'");
                if (o.count <= 0)
                    errors.Add($"{at}: count must be at least 1");
                if (o.scope == "daily" && o.xp < MinDailyXp)
                    errors.Add($"{at}: a daily order gives at least {MinDailyXp} XP");
                if (o.scope == "weekly" && o.xp < MinWeeklyXp)
                    errors.Add($"{at}: a weekly order gives at least {MinWeeklyXp} XP");
                if (o.coins < 0 || o.crystals < 0)
                    errors.Add($"{at}: rewards cannot be negative");
                if (o.scope == "daily" && o.crystals > 0)
                    errors.Add($"{at}: crystals only come from weekly orders");
                if ((o.@event == "handin_tag" && string.IsNullOrEmpty(o.tag)) || (o.@event == "handin_cat" && string.IsNullOrEmpty(o.cat)))
                    errors.Add($"{at}: hand-in orders need a tag or cat");
                if (o.scope == "weekly")
                    maxWeeklyCrystals = Math.Max(maxWeeklyCrystals, o.crystals);
            }

            if (!isBase)
                return errors;

            // every draw finds enough orders that a newcomer can do (no needs), with one to spare so yesterday's can rest
            foreach (string diff in Difficulties)
            {
                int open = pack.orders.FindAll(o => o.scope == "daily" && o.diff == diff && o.needs.Count == 0).Count;
                if (open < pack.daily_draw.For(diff) + 1)
                    errors.Add($"daily {diff}: needs at least {pack.daily_draw.For(diff) + 1} orders without needs");
            }
            int weeklyOpen = pack.orders.FindAll(o => o.scope == "weekly" && o.needs.Count == 0).Count;
            if (weeklyOpen < pack.weekly_draw)
                errors.Add($"weekly: needs at least {pack.weekly_draw} orders without needs");
            if (pack.weekly_draw * maxWeeklyCrystals > WeeklyCrystalCap)
                errors.Add($"weekly orders can give more than {WeeklyCrystalCap} crystals a week");
            return errors;
        }

        // The base file's draws with the orders of all files. Ids that come twice keep the first.
        public static OrderPack Merge(IList<OrderPack> packs)
        {
            OrderPack first = null;
            foreach (OrderPack p in packs)
                if (p != null && (first == null || p.id == BaseId))
                {
                    first = p;
                    if (p.id == BaseId)
                        break;
                }
            if (first == null)
                return null;

            var merged = new OrderPack { id = first.id, schema = first.schema, daily_draw = first.daily_draw, weekly_draw = first.weekly_draw };
            var seen = new HashSet<string>();
            foreach (OrderPack p in packs)
                if (p != null)
                    foreach (OrderDef o in p.orders)
                        if (seen.Add(o.id))
                            merged.orders.Add(o);
            return merged;
        }
    }
}
