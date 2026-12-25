using System;
using System.Collections.Generic;
using System.IO;
using Dustline.Loot;
using Dustline.Orders;
using Dustline.Pass;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class OrderBoardTests
    {
        const string BundledPath = "Assets/_Project/Resources/Orders/orders.base.json";

        DateTime nowUtc;
        LiveClock clock;
        readonly List<OrderDef> paid = new List<OrderDef>();
        readonly List<string> emitted = new List<string>();
        int level;

        [SetUp]
        public void SetUp()
        {
            // a Wednesday, 12:00 UTC, the clock runs on UTC
            nowUtc = new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);
            clock = new LiveClock(() => nowUtc, _ => TimeSpan.Zero);
            paid.Clear();
            emitted.Clear();
            level = 1;
        }

        static OrderPack Bundled()
        {
            var errors = new List<string>();
            OrderPack pack = OrderPack.Load(File.ReadAllText(BundledPath), errors);
            Assert.IsNotNull(pack, string.Join("; ", errors));
            return pack;
        }

        OrderBoard Board(OrderPack pack, SavedOrders save = null) =>
            new OrderBoard(pack, save ?? new SavedOrders(), clock, paid.Add, _ => true, () => level, null, emitted.Add);

        static OrderPack Small()
        {
            var pack = new OrderPack { id = OrderPack.BaseId, weekly_draw = 1 };
            foreach (string diff in OrderPack.Difficulties)
                for (int i = 0; i < 2; i++)
                    pack.orders.Add(new OrderDef { id = $"D-{diff}-{i}", scope = "daily", diff = diff, @event = "kill", count = 3, xp = 400, coins = 100, name = "Kill" });
            pack.orders.Add(new OrderDef { id = "W-1", scope = "weekly", @event = "quest_daily", count = 2, xp = 2000, coins = 300, crystals = 2, name = "Chain" });
            return pack;
        }

        [Test]
        public void BundledFile_IsValid_AndFollowsTheMasterplan()
        {
            OrderPack pack = Bundled();
            Assert.AreEqual(3, pack.daily_draw.easy + pack.daily_draw.medium + pack.daily_draw.hard, "3 dailies a day");
            Assert.AreEqual(4, pack.weekly_draw);
            foreach (OrderDef o in pack.orders)
            {
                Assert.GreaterOrEqual(o.xp, o.scope == "daily" ? OrderPack.MinDailyXp : OrderPack.MinWeeklyXp, o.id);
                Assert.Greater(o.coins, 0, o.id);
                Assert.IsFalse(string.IsNullOrEmpty(o.name), o.id);
            }
            Assert.IsEmpty(OrderPack.Validate(pack, true));
        }

        [Test]
        public void Validate_FindsBrokenOrders()
        {
            OrderPack pack = Small();
            pack.orders.Add(new OrderDef { id = "bad", scope = "daily", diff = "easy", @event = "dance", count = 0, xp = 10 });
            pack.orders.Add(new OrderDef { id = "W-2", scope = "weekly", @event = "kill", count = 5, xp = 2000, crystals = 9 });
            List<string> errors = OrderPack.Validate(pack, true);
            Assert.IsTrue(errors.Exists(e => e.Contains("unknown event")));
            Assert.IsTrue(errors.Exists(e => e.Contains("count")));
            Assert.IsTrue(errors.Exists(e => e.Contains("50 XP")));
            Assert.IsTrue(errors.Exists(e => e.Contains("crystals a week")));
        }

        [Test]
        public void Draw_ThreeDailyAndFourWeekly_TheSameForEveryPlayer()
        {
            OrderBoard a = Board(Bundled());
            OrderBoard b = Board(Bundled());
            Assert.AreEqual(3, a.Tasks("daily").Count);
            Assert.AreEqual(4, a.Tasks("weekly").Count);
            CollectionAssert.AreEqual(a.Tasks("daily").ConvertAll(t => t.id), b.Tasks("daily").ConvertAll(t => t.id));
            CollectionAssert.AreEqual(a.Tasks("weekly").ConvertAll(t => t.id), b.Tasks("weekly").ConvertAll(t => t.id));
            // one per difficulty
            var diffs = new HashSet<string>();
            foreach (PassTask t in a.Tasks("daily"))
                diffs.Add(a.Def(t.id).diff);
            Assert.AreEqual(3, diffs.Count);
        }

        [Test]
        public void Needs_KeepOrdersAwayFromLowLevels()
        {
            OrderPack pack = Small();
            pack.orders.Add(new OrderDef { id = "W-boss", scope = "weekly", @event = "boss_kill", count = 1, xp = 2000, needs = new List<string> { "level:8" } });
            OrderBoard board = Board(pack);
            Assert.IsFalse(board.NeedsMet(pack.Find("W-boss")));
            level = 8;
            Assert.IsTrue(board.NeedsMet(pack.Find("W-boss")));
        }

        [Test]
        public void Events_FinishAnOrder_ClaimPays_AndTellsThePass()
        {
            OrderBoard board = Board(Small());
            PassTask task = board.Tasks("daily")[0];
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 2 });
            Assert.AreEqual(OrderResult.NotDone, board.Claim(task.id));
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 5 });
            Assert.IsTrue(task.done);
            Assert.AreEqual(3, task.count, "never counts past the goal");
            Assert.AreEqual(3, board.Pending);

            Assert.AreEqual(OrderResult.Ok, board.Claim(task.id));
            Assert.AreEqual(OrderResult.AlreadyClaimed, board.Claim(task.id));
            Assert.AreEqual(1, paid.Count);
            Assert.AreEqual(400, paid[0].xp);
            CollectionAssert.AreEqual(new[] { "quest_daily" }, emitted);

            // the weekly "finish 2 daily orders" counts the claim
            PassTask weekly = board.Tasks("weekly")[0];
            Assert.AreEqual(1, weekly.count);
            // the two other dailies, and the weekly they finish on the way
            Assert.AreEqual(3, board.ClaimAll());
            Assert.IsTrue(weekly.done && weekly.claimed);
            Assert.AreEqual("quest_weekly", emitted[emitted.Count - 1]);
            Assert.AreEqual(3, board.Save.dailyDone);
            Assert.AreEqual(1, board.Save.weeklyDone);
        }

        [Test]
        public void NewDay_At0400_DrawsAgain_AndPaysWhatWasLeft()
        {
            OrderBoard board = Board(Small());
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 3 });
            Assert.AreEqual(3, board.Pending);
            int today = clock.DayKey;

            // 03:59 the next morning is still the same order day
            nowUtc = new DateTime(2026, 12, 24, 3, 59, 0, DateTimeKind.Utc);
            board.Refresh();
            Assert.AreEqual(0, paid.Count);

            nowUtc = new DateTime(2026, 12, 24, 4, 0, 0, DateTimeKind.Utc);
            board.Refresh();
            Assert.AreEqual(3, paid.Count, "finished and not claimed: paid at the reset");
            Assert.AreEqual(3, board.Tasks("daily").Count);
            Assert.IsTrue(board.Tasks("daily").TrueForAll(t => t.periodKey == today + 1 && !t.done));
            Assert.AreEqual(1, board.Tasks("weekly").Count, "the week goes on");
        }

        [Test]
        public void NewWeek_StartsOnMonday0400()
        {
            OrderBoard board = Board(Small());
            int week = clock.WeekKey;
            Assert.AreEqual(new TimeSpan(4, 16, 0, 0), board.UntilNextWeek);
            nowUtc = new DateTime(2026, 12, 28, 4, 0, 0, DateTimeKind.Utc);
            board.Refresh();
            Assert.AreEqual(week + 1, board.Tasks("weekly")[0].periodKey);
        }

        [Test]
        public void Streak_CountsExtractionsInARow()
        {
            var pack = Small();
            pack.orders.Add(new OrderDef { id = "W-streak", scope = "weekly", @event = "raid_extract_streak", count = 3, xp = 2000 });
            pack.weekly_draw = 2;
            OrderBoard board = Board(pack);
            PassTask streak = board.Save.tasks.Find(t => t.id == "W-streak");
            Assert.IsNotNull(streak);
            board.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            board.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            board.OnEvent(new ProgressEvent { Name = "raid_death", Count = 1 });
            board.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            Assert.AreEqual(2, streak.count, "the best streak counts");
            board.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            board.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            Assert.IsTrue(streak.done);
        }

        [Test]
        public void Grant_GivesXpCoinsAndCrystals()
        {
            GameState state = GameState.CreateNew();
            DailyOrders.Grant(state, new OrderDef { xp = 400, coins = 130, crystals = 2 });
            Assert.AreEqual(state.XpGain(400), state.Profile.TotalXp);
            Assert.AreEqual(GameState.StartCoins + 130, state.Wallet.Coins);
            Assert.AreEqual(GameState.StartCrystals + 2, state.Wallet.Crystals);
        }

        [Test]
        public void Orders_SurviveSaveAndLoad_AndOldFilesStartEmpty()
        {
            GameState state = GameState.CreateNew();
            OrderBoard board = new OrderBoard(Small(), state.OrdersSave, clock, paid.Add);
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 1 });

            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), null);
            Assert.AreEqual(4, loaded.OrdersSave.tasks.Count);
            Assert.AreEqual(1, loaded.OrdersSave.tasks[0].count);

            // a file from before the orders
            SaveData old = JsonUtility.FromJson<SaveData>("{\"version\":1,\"coins\":5}");
            old.orders = null;
            GameState fromOld = GameState.FromSaveData(old, null);
            Assert.IsNotNull(fromOld.OrdersSave);
            Assert.AreEqual(4, new OrderBoard(Small(), fromOld.OrdersSave, clock, paid.Add).Save.tasks.Count);
        }

        [Test]
        public void Reroll_CostsTenPercent_AndKeepsTheDifficulty()
        {
            OrderBoard board = Board(Small());
            PassTask old = board.Tasks("daily")[1];
            string diff = board.Def(old.id).diff;
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 1 });

            int cost = 0;
            Assert.AreEqual(OrderResult.NoCoins, board.Reroll(old.id, _ => false));
            Assert.AreEqual(old.id, board.Tasks("daily")[1].id, "no coins, no change");
            Assert.AreEqual(OrderResult.Ok, board.Reroll(old.id, c => { cost = c; return true; }));
            Assert.AreEqual(10, cost);

            PassTask now = board.Tasks("daily")[1];
            Assert.AreNotEqual(old.id, now.id);
            Assert.AreEqual(diff, board.Def(now.id).diff);
            Assert.AreEqual(0, now.count);
            Assert.AreEqual(old.periodKey, now.periodKey);
            Assert.AreEqual(OrderResult.Unknown, board.Reroll(old.id, _ => true));
        }

        [Test]
        public void Reroll_OnlyOpenDailyOrders()
        {
            OrderBoard board = Board(Small());
            bool asked = false;
            Assert.AreEqual(OrderResult.CannotReroll, board.Reroll("W-1", _ => asked = true));
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 3 });
            Assert.AreEqual(OrderResult.CannotReroll, board.Reroll(board.Tasks("daily")[0].id, _ => asked = true));
            Assert.IsFalse(asked, "nothing paid");
        }

        [Test]
        public void Reroll_ShowsEveryOtherOrderBeforeOneComesBack()
        {
            OrderBoard board = Board(Bundled());
            var seen = new HashSet<string> { board.Tasks("daily")[0].id };
            // four easy orders without needs
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(OrderResult.Ok, board.Reroll(board.Tasks("daily")[0].id, _ => true));
                Assert.IsTrue(seen.Add(board.Tasks("daily")[0].id));
            }
        }

        // Finishes and claims one daily order on the current day.
        void DoOneDaily(OrderBoard board)
        {
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 3 });
            Assert.AreEqual(OrderResult.Ok, board.Claim(board.Tasks("daily")[0].id));
        }

        [Test]
        public void Loyalty_SevenDaysInARow_EarnAChest()
        {
            OrderBoard board = Board(Small());
            for (int day = 1; day <= 7; day++)
            {
                Assert.AreEqual(0, board.Save.loyaltyChests);
                DoOneDaily(board);
                board.ClaimAll();
                Assert.AreEqual(day % 7, board.LoyaltyDays, "a day counts once");
                nowUtc = nowUtc.AddDays(1);
            }
            Assert.AreEqual(1, board.Save.loyaltyChests);
            DoOneDaily(board);
            Assert.AreEqual(1, board.LoyaltyDays, "the next chest starts at one");
        }

        [Test]
        public void Loyalty_AMissedDayStartsOver_ButTheResetPaysForYesterday()
        {
            OrderBoard board = Board(Small());
            DoOneDaily(board);
            nowUtc = nowUtc.AddDays(1);
            board.OnEvent(new ProgressEvent { Name = "kill", Count = 3 });
            nowUtc = nowUtc.AddDays(1);
            board.Refresh();
            Assert.AreEqual(2, board.LoyaltyDays, "finished yesterday, paid at the reset");

            nowUtc = nowUtc.AddDays(1);
            board.Refresh();
            Assert.AreEqual(0, board.LoyaltyDays);
            DoOneDaily(board);
            Assert.AreEqual(1, board.LoyaltyDays);
        }

        [Test]
        public void LoyaltyChest_GivesACommonToRareValuable_AndWaitsForRoom()
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            OrderBoard board = Board(Small());
            Assert.AreEqual(OrderResult.NoChest, board.OpenChest(catalog.Items, _ => true, out _));

            board.Save.loyaltyChests = 1;
            Assert.AreEqual(OrderResult.StorageFull, board.OpenChest(catalog.Items, _ => false, out ItemDefinition refused));
            Assert.AreEqual(1, board.Save.loyaltyChests);

            GameState state = GameState.CreateNew();
            Assert.AreEqual(OrderResult.Ok, DailyOrders.OpenChest(state, board, catalog, out ItemDefinition item));
            Assert.AreSame(refused, item, "waiting does not change the item");
            Assert.AreEqual(ItemCategory.Valuable, item.Category);
            Assert.LessOrEqual(item.Rarity, Rarity.Rare);
            Assert.AreEqual(1, state.CountOwned(item));
            Assert.AreEqual(0, board.Save.loyaltyChests);
        }

        [Test]
        public void Merge_AddsEventFilesToThePools()
        {
            OrderPack baseFile = Small();
            var eventFile = new OrderPack { id = "orders.ev.winter" };
            eventFile.orders.Add(new OrderDef { id = "EV-1", scope = "weekly", @event = "kill", count = 9, xp = 2000 });
            eventFile.orders.Add(new OrderDef { id = "W-1", scope = "weekly", @event = "kill", count = 1, xp = 2000 });
            OrderPack merged = OrderPack.Merge(new[] { eventFile, baseFile });
            Assert.AreEqual(OrderPack.BaseId, merged.id);
            Assert.AreEqual(1, merged.weekly_draw);
            Assert.IsNotNull(merged.Find("EV-1"));
            Assert.AreEqual(1, merged.orders.FindAll(o => o.id == "W-1").Count);
        }
    }
}
