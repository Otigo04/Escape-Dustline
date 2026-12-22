using System;
using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Pass;

namespace Dustline.Orders
{
    public enum OrderResult
    {
        Ok,
        Unknown,
        NotDone,
        AlreadyClaimed,
        CannotReroll,
        NoCoins,
        NoChest,
        StorageFull
    }

    // Daily and weekly orders (Tagesaufträge, Wochenaufträge; questline masterplan 11.1/11.2) for one save. Plain C#:
    // the game passes its clock, rewards and progress bus, tests their own. New orders are drawn at 04:00 local (daily)
    // and Monday 04:00 (weekly) from the LiveClock, the same for every player (seeded by the day). A finished order that
    // was not claimed is paid when its period ends: nothing earned is lost.
    public class OrderBoard
    {
        // a new daily order costs this much of the old one's coins, rounded up
        public const int RerollPercent = 10;
        // days in a row with a finished daily order that earn a loyalty chest
        public const int LoyaltyGoal = 7;

        public OrderPack Pack { get; }
        public SavedOrders Save { get; }
        public LiveClock Clock { get; }

        readonly Action<OrderDef> pay;
        readonly Func<string, bool> mapAvailable;
        readonly Func<int> playerLevel;
        readonly Action changed;
        readonly Action<string> emit;
        readonly List<string> toEmit = new List<string>();

        // pay: gives the rewards (XP, coins, crystals). emit: tells the progress bus (quest_daily, quest_weekly) so the
        // season pass counts them. changed: the save has to be written.
        public OrderBoard(OrderPack pack, SavedOrders save, LiveClock clock, Action<OrderDef> pay, Func<string, bool> mapAvailable = null,
            Func<int> playerLevel = null, Action changed = null, Action<string> emit = null)
        {
            Pack = pack;
            Save = save;
            Clock = clock;
            this.pay = pay;
            this.mapAvailable = mapAvailable ?? (_ => true);
            this.playerLevel = playerLevel ?? (() => int.MaxValue);
            this.changed = changed;
            this.emit = emit;
            Save.Heal();
            Refresh();
        }

        public TimeSpan UntilNextDay => LiveClock.DayStart(Clock.DayKey + 1) - Clock.NowLocal;
        // a week starts on Monday: day keys 7w-3 (see LiveClock.WeekKeyOf)
        public TimeSpan UntilNextWeek => LiveClock.DayStart(7 * (Clock.WeekKey + 1) - 3) - Clock.NowLocal;

        public OrderDef Def(string orderId) => Pack.Find(orderId);

        public List<PassTask> Tasks(string scope) => Save.tasks.FindAll(t => t.scope == scope);

        // Finished orders waiting for their reward (the number on the gift button).
        public int Pending
        {
            get
            {
                int n = 0;
                foreach (PassTask t in Save.tasks)
                    if (t.done && !t.claimed)
                        n++;
                return n;
            }
        }

        // ----- time -----

        // New day or week: pays what is left, draws new orders. Safe to call often.
        public void Refresh()
        {
            bool dirty = Draw("daily", Clock.DayKey) | Draw("weekly", Clock.WeekKey);
            if (dirty)
                changed?.Invoke();
            FlushEmits();
        }

        bool Draw(string scope, int period)
        {
            if (Save.tasks.Exists(x => x.scope == scope && x.periodKey == period))
                return false;

            var last = new HashSet<string>();
            foreach (PassTask t in Save.tasks)
                if (t.scope == scope && t.periodKey == period - 1)
                    last.Add(t.id);

            foreach (PassTask t in Save.tasks.FindAll(x => x.scope == scope))
                if (t.done && !t.claimed)
                    PayTask(t);
            Save.tasks.RemoveAll(x => x.scope == scope);

            if (scope == "daily")
            {
                Save.rerolled.Clear();
                foreach (string diff in OrderPack.Difficulties)
                {
                    List<PassChallenge> pool = Pool(o => o.scope == "daily" && o.diff == diff);
                    foreach (PassChallenge c in PassMath.Draw(pool, Pack.daily_draw.For(diff), $"{Pack.id}:d:{period}:{diff}", last))
                        Save.tasks.Add(new PassTask { id = c.id, scope = scope, periodKey = period });
                }
            }
            else
            {
                List<PassChallenge> pool = Pool(o => o.scope == "weekly");
                foreach (PassChallenge c in PassMath.Draw(pool, Pack.weekly_draw, $"{Pack.id}:w:{period}", last))
                    Save.tasks.Add(new PassTask { id = c.id, scope = scope, periodKey = period });
            }
            return true;
        }

        List<PassChallenge> Pool(Predicate<OrderDef> match)
        {
            var pool = new List<PassChallenge>();
            foreach (OrderDef o in Pack.orders)
                if (match(o) && NeedsMet(o))
                    pool.Add(o);
            return pool;
        }

        // needs: "map:<id>" (the map is open) and "level:<n>" (player level), so nobody draws what they cannot do yet
        public bool NeedsMet(OrderDef o)
        {
            if (o.needs == null)
                return true;
            foreach (string need in o.needs)
            {
                if (need.StartsWith("map:", StringComparison.Ordinal) && !mapAvailable(need.Substring(4)))
                    return false;
                if (need.StartsWith("level:", StringComparison.Ordinal) && int.TryParse(need.Substring(6), out int level) && playerLevel() < level)
                    return false;
            }
            return true;
        }

        // ----- progress -----

        public void OnEvent(ProgressEvent e)
        {
            Refresh();
            if (string.IsNullOrEmpty(e.Name))
                return;

            bool dirty = Count(e);
            if (dirty)
                changed?.Invoke();
        }

        bool Count(ProgressEvent e)
        {
            bool dirty = false;
            if (e.Name == "raid_extract")
            {
                Save.extractStreak++;
                dirty = true;
            }
            else if (e.Name == "raid_death")
            {
                Save.extractStreak = 0;
                dirty = true;
            }

            foreach (PassTask t in Save.tasks)
                dirty |= ChallengeCount.Apply(Def(t.id), t, e, Save.extractStreak);
            return dirty;
        }

        // ----- reroll -----

        public static int RerollCost(OrderDef o) => Math.Max(1, (o.coins * RerollPercent + 99) / 100);

        // Only daily orders that are not finished, and only if their difficulty has another one to offer.
        public bool CanReroll(string orderId)
        {
            PassTask t = Save.tasks.Find(x => x.id == orderId);
            return t != null && t.scope == "daily" && !t.done && Def(t.id) != null && RerollPool(Def(t.id)).Count > 0;
        }

        List<PassChallenge> RerollPool(OrderDef old) =>
            Pool(o => o.scope == "daily" && o.diff == old.diff && !Save.tasks.Exists(t => t.id == o.id));

        // Swaps an open daily order for another of the same difficulty. Its progress is gone.
        // spend: takes the coins, false if there are not enough.
        public OrderResult Reroll(string orderId, Func<int, bool> spend)
        {
            Refresh();
            int slot = Save.tasks.FindIndex(x => x.id == orderId);
            if (slot < 0)
                return OrderResult.Unknown;
            if (!CanReroll(orderId))
                return OrderResult.CannotReroll;

            PassTask task = Save.tasks[slot];
            OrderDef old = Def(orderId);
            if (!spend(RerollCost(old)))
                return OrderResult.NoCoins;

            string seed = $"{Pack.id}:d:{task.periodKey}:{old.diff}:r{Save.rerolled.Count}";
            PassChallenge next = PassMath.Draw(RerollPool(old), 1, seed, Save.rerolled)[0];
            Save.rerolled.Add(orderId);
            Save.tasks[slot] = new PassTask { id = next.id, scope = task.scope, periodKey = task.periodKey };
            changed?.Invoke();
            return OrderResult.Ok;
        }

        // ----- loyalty chest -----

        // Days in a row so far; a missed day starts over.
        public int LoyaltyDays => Save.loyaltyDay >= Clock.DayKey - 1 ? Save.loyaltyDays : 0;

        // One day counts once, however many orders were finished on it.
        void CountLoyalty(int day)
        {
            if (day <= Save.loyaltyDay)
                return;
            Save.loyaltyDays = day == Save.loyaltyDay + 1 ? Save.loyaltyDays + 1 : 1;
            Save.loyaltyDay = day;
            if (Save.loyaltyDays < LoyaltyGoal)
                return;
            Save.loyaltyDays = 0;
            Save.loyaltyChests++;
        }

        // What the chest can hold: valuables from Common to Rare, no trophies.
        public static bool InLoyaltyChest(ItemDefinition item) =>
            item != null && item.Category == ItemCategory.Valuable && item.Rarity <= Rarity.Rare && !item.HasTag(ItemTag.Trophy);

        // Opens one waiting chest. The item is fixed by the number of chests opened, so loading an old save changes nothing.
        // store: puts the item into the storage, false if it does not fit (the chest then waits).
        public OrderResult OpenChest(IEnumerable<ItemDefinition> items, Func<ItemDefinition, bool> store, out ItemDefinition item)
        {
            item = null;
            if (Save.loyaltyChests <= 0)
                return OrderResult.NoChest;
            var pool = new List<ItemDefinition>();
            foreach (ItemDefinition i in items)
                if (InLoyaltyChest(i))
                    pool.Add(i);
            if (pool.Count == 0)
                return OrderResult.NoChest;

            item = pool[(int)(PassMath.Hash($"{Save.loyaltyOpened}:{Pack.id}:loyalty") % (uint)pool.Count)];
            if (!store(item))
                return OrderResult.StorageFull;
            Save.loyaltyChests--;
            Save.loyaltyOpened++;
            changed?.Invoke();
            return OrderResult.Ok;
        }

        // ----- rewards -----

        public OrderResult Claim(string orderId)
        {
            Refresh();
            PassTask t = Save.tasks.Find(x => x.id == orderId);
            if (t == null)
                return OrderResult.Unknown;
            if (!t.done)
                return OrderResult.NotDone;
            if (t.claimed)
                return OrderResult.AlreadyClaimed;

            PayTask(t);
            changed?.Invoke();
            FlushEmits();
            return OrderResult.Ok;
        }

        public int ClaimAll()
        {
            int n = 0;
            foreach (PassTask t in new List<PassTask>(Save.tasks))
                if (t.done && !t.claimed && Claim(t.id) == OrderResult.Ok)
                    n++;
            return n;
        }

        void PayTask(PassTask t)
        {
            t.claimed = true;
            OrderDef def = Def(t.id);
            if (def == null)
                return;

            pay?.Invoke(def);
            bool daily = t.scope == "daily";
            if (daily)
            {
                Save.dailyDone++;
                // the day the order belongs to: one paid at the reset still counts for yesterday
                CountLoyalty(t.periodKey);
            }
            else
                Save.weeklyDone++;
            toEmit.Add(daily ? "quest_daily" : "quest_weekly");
            // a weekly order can ask for daily orders ("Supply chain")
            if (daily)
                Count(new ProgressEvent { Name = "quest_daily", Count = 1 });
        }

        void FlushEmits()
        {
            if (toEmit.Count == 0)
                return;
            var names = new List<string>(toEmit);
            toEmit.Clear();
            foreach (string name in names)
                emit?.Invoke(name);
        }

        // "+400 XP  130 coins  2 crystals"
        public static string RewardText(OrderDef o)
        {
            var parts = new List<string>();
            if (o.xp > 0) parts.Add($"+{o.xp} XP");
            if (o.coins > 0) parts.Add($"{o.coins} coins");
            if (o.crystals > 0) parts.Add($"{o.crystals} {(o.crystals == 1 ? "crystal" : "crystals")}");
            return string.Join("  ", parts);
        }
    }
}
