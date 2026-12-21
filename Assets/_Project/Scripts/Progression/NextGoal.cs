using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Orders;
using Dustline.Pass;
using Dustline.Save;
using Dustline.Trading;

namespace Dustline.Progression
{
    // Where tapping the goal line leads.
    public enum GoalTarget
    {
        Raid,
        Orders,
        Pass,
        Trader,
        Building,
        SkillTree,
        // the Quests tab of a trader (Id = building id; "#story" at the end opens the main story)
        Quests
    }

    public struct Goal
    {
        public GoalTarget Target;
        // building id of the trader stall or the camp building, else null
        public string Id;
        // one short line, English like the rest of the game
        public string Text;
        // 0..1 for a small bar, -1 = no bar
        public float Progress;

        public Goal(GoalTarget target, string text, string id = null, float progress = -1f)
        {
            Target = target;
            Text = text;
            Id = id;
            Progress = progress;
        }
    }

    // The single most useful next goal for the camp HUD and the raid result (MVP check P1-2). Pure logic: rewards
    // waiting first (they take one tap), then things that can be done right now, then the nearest thing to work
    // toward, then a raid.
    public static class NextGoal
    {
        public static Goal Pick(GameState state, Func<string, TraderStock> stockFor, OrderBoard orders, PassService pass,
            Func<string, bool> built = null, Quests.QuestBook quests = null)
        {
            built = built ?? (id => IsBuilt(state, id));

            // 1. rewards waiting
            if (orders != null && orders.Pending > 0)
                return new Goal(GoalTarget.Orders, orders.Pending == 1 ? "Order done: claim your reward" : $"{orders.Pending} orders done: claim your rewards");
            if (pass != null && pass.Phase == PassPhase.Active && pass.PendingCount - pass.TasksPending > 0)
                return new Goal(GoalTarget.Pass, $"Season Pass tier {pass.Tier} reached: claim it");
            Goal? questDone = QuestGoal(quests, Quests.QuestStatus.Ready);
            if (questDone.HasValue)
                return questDone.Value;

            var traders = new List<(Dealer dealer, TraderStock stock)>();
            if (stockFor != null)
                foreach (Dealer dealer in Dealers.All)
                {
                    TraderStock stock = stockFor(dealer.StockId);
                    if (stock != null && built(dealer.BuildingId) && TraderService.Next(state, stock) != null)
                        traders.Add((dealer, stock));
                }

            // 2. ready right now
            foreach (var (dealer, stock) in traders)
                if (TraderService.CanExpand(state, stock))
                    return new Goal(GoalTarget.Trader, $"{dealer.Name}: rank {state.Trader(stock.Id).level + 1} is ready", dealer.BuildingId, 1f);
            foreach (string id in BuildingLevels.Upgradable)
                if (BuildingService.Check(state, id) == UpgradeResult.Ok)
                    return new Goal(GoalTarget.Building, $"Upgrade the {BuildingName(id)} to level {state.Buildings.Level(id) + 1}", id);
            int points = state.FreeSkillPoints;
            if (points > 0)
                return new Goal(GoalTarget.SkillTree, points == 1 ? "Spend your skill point" : $"Spend {points} skill points");

            // 3. the questline: a running quest with its next objective, else a new quest to take
            Goal? quest = QuestGoal(quests, Quests.QuestStatus.Active) ?? QuestGoal(quests, Quests.QuestStatus.Available);
            if (quest.HasValue)
                return quest.Value;

            // 4. the trader rank closest to done (level met), with its first open task
            Goal? best = null;
            float bestShare = -1f;
            int lowestGate = int.MaxValue;
            (Dealer dealer, TraderStock stock) gated = default;
            foreach (var (dealer, stock) in traders)
            {
                if (!TraderService.LevelMet(state, stock))
                {
                    int gate = TraderService.RequiredLevel(state, stock);
                    if (gate < lowestGate)
                    {
                        lowestGate = gate;
                        gated = (dealer, stock);
                    }
                    continue;
                }

                TraderRank next = TraderService.Next(state, stock);
                Quest open = null;
                int done = 0, need = 0, openDone = 0;
                foreach (Quest q in next.quests)
                {
                    int d = TraderService.Done(state, stock, q);
                    done += d;
                    need += q.count;
                    if (open == null && d < q.count)
                    {
                        open = q;
                        openDone = d;
                    }
                }

                float share = need > 0 ? done / (float)need : 1f;
                string text;
                if (open != null)
                    text = $"{dealer.Name}: {TraderService.Describe(open)} {openDone}/{open.count}";
                else if (state.Wallet.Coins < next.coins)
                    text = $"{dealer.Name}: save {next.coins - state.Wallet.Coins} more coins for rank {state.Trader(stock.Id).level + 1}";
                else
                    text = $"{dealer.Name}: bring the goods for rank {state.Trader(stock.Id).level + 1}";
                if (share > bestShare)
                {
                    bestShare = share;
                    best = new Goal(GoalTarget.Trader, text, dealer.BuildingId, share);
                }
            }
            if (best.HasValue)
                return best.Value;

            // 5. today's open orders
            if (orders != null)
            {
                Goal? order = OpenOrder(orders);
                if (order.HasValue)
                    return order.Value;
            }

            // 6. a level gate: the trader rank that opens first
            if (gated.stock != null)
                return new Goal(GoalTarget.Trader, $"Reach level {lowestGate} for {gated.dealer.Name} rank {state.Trader(gated.stock.Id).level + 1}",
                    gated.dealer.BuildingId, state.Profile.Progress);

            // 7. the next building level to save up for
            Goal? saving = SaveFor(state);
            if (saving.HasValue)
                return saving.Value;

            // 8. the season pass
            if (pass != null && pass.Phase == PassPhase.Active && pass.Tier < pass.Pack.TierCount)
            {
                var (into, size) = pass.TierProgress;
                return new Goal(GoalTarget.Pass, $"Season Pass tier {pass.Tier + 1}: {into}/{size} SP", null, size > 0 ? into / (float)size : 0f);
            }

            return new Goal(GoalTarget.Raid, "Go on a raid: loot, XP and coins wait out there");
        }

        // A quest in this state: ready ones first by the order of the files, running ones the tracked first, new ones the
        // main story first. Null without one.
        static Goal? QuestGoal(Quests.QuestBook quests, Quests.QuestStatus status)
        {
            if (quests == null)
                return null;
            var candidates = new List<Quests.QuestDef>();
            if (status == Quests.QuestStatus.Active)
                candidates.AddRange(quests.TrackedOrRunning());
            foreach (Quests.QuestDef q in quests.Pack.quests)
                if (q.IsStory && !candidates.Contains(q))
                    candidates.Add(q);
            foreach (Quests.QuestDef q in quests.Pack.quests)
                if (!candidates.Contains(q))
                    candidates.Add(q);

            foreach (Quests.QuestDef q in candidates)
            {
                if (quests.Status(q) != status)
                    continue;
                string target = QuestTarget(q);
                string who = Quests.QuestKinds.GiverName(q.giver);
                switch (status)
                {
                    case Quests.QuestStatus.Ready:
                        return new Goal(GoalTarget.Quests, $"Quest done: turn in \"{q.name}\" ({who})", target, 1f);
                    case Quests.QuestStatus.Available:
                        return new Goal(GoalTarget.Quests, $"New quest from {who}: {q.name}", target);
                    default:
                    {
                        List<Quests.QuestObjective> list = quests.Objectives(q);
                        for (int i = 0; i < list.Count; i++)
                        {
                            int done = quests.Progress(q, i);
                            if (done >= list[i].count)
                                continue;
                            string task = Quests.QuestText.Objective(list[i], quests.Pack, quests.World.ItemName);
                            return new Goal(GoalTarget.Quests, $"{q.name}: {task} {done}/{list[i].count}", target, done / (float)Math.Max(1, list[i].count));
                        }
                        // a decision waits at the trader
                        return new Goal(GoalTarget.Quests, $"{q.name}: make your choice ({who})", target);
                    }
                }
            }
            return null;
        }

        // The stall whose window shows the quest: the giver's, Mara's story at the Trader Post.
        static string QuestTarget(Quests.QuestDef q)
        {
            if (q.IsStory)
                return "trader_post#story";
            foreach (Dealer dealer in Dealers.All)
                if (dealer.StockId == q.giver)
                    return dealer.BuildingId;
            return "trader_post";
        }

        // The open order with the most progress (today first, then this week).
        static Goal? OpenOrder(OrderBoard orders)
        {
            foreach (string scope in new[] { "daily", "weekly" })
            {
                PassTask pick = null;
                float pickShare = -1f;
                OrderDef pickDef = null;
                foreach (PassTask t in orders.Tasks(scope))
                {
                    OrderDef def = orders.Def(t.id);
                    if (def == null || t.done)
                        continue;
                    float share = t.count / (float)Math.Max(1, def.count);
                    if (share > pickShare)
                    {
                        pick = t;
                        pickShare = share;
                        pickDef = def;
                    }
                }
                if (pick != null)
                    return new Goal(GoalTarget.Orders, $"Order: {TaskText(pickDef)} {pick.count}/{pickDef.count}", null, pickShare);
            }
            return null;
        }

        static Goal? SaveFor(GameState state)
        {
            string cheapest = null;
            int cost = int.MaxValue;
            foreach (string id in BuildingLevels.Upgradable)
            {
                UpgradeResult check = BuildingService.Check(state, id);
                if (check != UpgradeResult.NotEnoughCoins && check != UpgradeResult.MissingMaterials)
                    continue;
                int c = BuildingLevels.CoinCost(state.Buildings.Level(id) + 1);
                if (c < cost)
                {
                    cost = c;
                    cheapest = id;
                }
            }
            if (cheapest == null)
                return null;

            int next = state.Buildings.Level(cheapest) + 1;
            int missing = cost - state.Wallet.Coins;
            string text = missing > 0
                ? $"Save {missing} more coins: {BuildingName(cheapest)} level {next}"
                : $"Find metal and electronics: {BuildingName(cheapest)} level {next}";
            return new Goal(GoalTarget.Building, text, cheapest, Math.Min(1f, state.Wallet.Coins / (float)Math.Max(1, cost)));
        }

        // The task of a season challenge or an order in one short line.
        public static string TaskText(PassChallenge c)
        {
            int n = c.count;
            string s = n == 1 ? "" : "s";
            switch (c.@event)
            {
                case "raid_extract": return n == 1 ? "Extract from a raid" : $"Extract from {n} raids";
                case "raid_extract_night": return $"Extract from {n} night raid{s}";
                case "raid_extract_value": return $"Extract with loot worth {c.minLoot}+ coins";
                case "raid_extract_streak": return $"Extract {n} raids in a row";
                case "kill": return $"Defeat {n} enem{(n == 1 ? "y" : "ies")}";
                case "boss_kill": return n == 1 ? "Defeat a boss" : $"Defeat {n} bosses";
                case "search": return $"Search {n} container{s}";
                case "handin_tag": return $"Sell {n} {c.tag} item{s}";
                case "handin_cat": return $"Sell {n} {c.cat} item{s}";
                case "sell_coins": return $"Sell goods worth {n} coins";
                case "craft": return $"Craft {n} item{s}";
                case "quest_daily": return $"Finish {n} daily order{s}";
                case "quest_story": return $"Expand traders {n} time{s}";
                case "raid_death": return $"Go on {n} raid{s}";
                case "daily_claim": return "Claim the daily bonus";
                case "quest_done": return $"Finish {n} quest{s}";
                default: return c.id;
            }
        }

        static string BuildingName(string id)
        {
            string title = Hub.HubPlaceInfo.Title(Hub.HubPlaceInfo.ForBuilding(id));
            return string.IsNullOrEmpty(title) ? id : title;
        }

        static bool IsBuilt(GameState state, string buildingId)
        {
            foreach (PlacedObject placed in state.Layout.Objects)
                if (placed.definitionId == buildingId)
                    return true;
            return false;
        }
    }
}
