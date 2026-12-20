using System;
using Dustline.Orders;
using Dustline.Pass;
using Dustline.Profile;
using Dustline.Progression;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class NextGoalTests
    {
        TraderStock quartermaster;
        GameState state;
        LiveClock clock;

        [SetUp]
        public void SetUp()
        {
            state = GameState.CreateNew();
            clock = new LiveClock(() => new DateTime(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc), _ => TimeSpan.Zero);
            quartermaster = TraderStock.CreateRuntime("Quartermaster");
            quartermaster.SetRanks("quartermaster", new[]
            {
                new TraderRank(),
                new TraderRank { coins = 50, quests = new[] { new Quest { kind = QuestKind.DefeatEnemies, count = 10 } } }
            });
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(quartermaster);

        Goal Pick(OrderBoard orders = null, bool withTrader = false) =>
            NextGoal.Pick(state, id => withTrader && id == "quartermaster" ? quartermaster : null, orders, null, _ => true);

        void ReachLevel(int level)
        {
            int need = 0;
            for (int l = state.Profile.Level; l < level; l++)
                need += PlayerProfile.XpForLevel(l);
            state.Profile.AddXp(need);
        }

        OrderBoard Orders()
        {
            var pack = new OrderPack { id = OrderPack.BaseId, weekly_draw = 0 };
            foreach (string diff in OrderPack.Difficulties)
                pack.orders.Add(new OrderDef { id = "D-" + diff, scope = "daily", diff = diff, @event = "kill", count = 4, xp = 400, coins = 90, name = diff });
            return new OrderBoard(pack, state.OrdersSave, clock, _ => { });
        }

        [Test]
        public void NothingElse_GoOnARaid()
        {
            Goal goal = Pick();
            Assert.AreEqual(GoalTarget.Raid, goal.Target);
            Assert.IsFalse(string.IsNullOrEmpty(goal.Text));
        }

        [Test]
        public void FreeSkillPoint_ComesBeforeLongGoals()
        {
            ReachLevel(2);
            Goal goal = Pick(Orders(), withTrader: true);
            Assert.AreEqual(GoalTarget.SkillTree, goal.Target);
            StringAssert.Contains("skill point", goal.Text);
        }

        [Test]
        public void TraderRank_ShowsTheOpenTaskWithProgress()
        {
            ReachLevel(2);
            Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Reload));
            state.Trader("quartermaster");     // first visit: counting starts here
            state.Stats.scavengerKills = 4;
            Goal goal = Pick(Orders(), withTrader: true);
            Assert.AreEqual(GoalTarget.Trader, goal.Target);
            Assert.AreEqual("trader_post", goal.Id);
            StringAssert.Contains("4/10", goal.Text);
            Assert.AreEqual(0.4f, goal.Progress, 0.001f);

            state.Stats.scavengerKills = 10;
            goal = Pick(Orders(), withTrader: true);
            StringAssert.Contains("is ready", goal.Text);
        }

        [Test]
        public void LevelGate_WhenNoRankIsOpen_AfterTheOrders()
        {
            state.Trader("quartermaster");
            OrderBoard orders = Orders();
            Goal goal = Pick(orders, withTrader: true);
            Assert.AreEqual(GoalTarget.Orders, goal.Target, "orders come before a level gate");
            StringAssert.StartsWith("Order: Defeat 4 enemies 0/4", goal.Text);

            goal = Pick(null, withTrader: true);
            Assert.AreEqual(GoalTarget.Trader, goal.Target);
            StringAssert.Contains("Reach level 2", goal.Text);
        }

        [Test]
        public void FinishedOrder_IsTheFirstThingToDo()
        {
            ReachLevel(2);
            OrderBoard orders = Orders();
            orders.OnEvent(new ProgressEvent { Name = "kill", Count = 4 });
            Goal goal = Pick(orders, withTrader: true);
            Assert.AreEqual(GoalTarget.Orders, goal.Target);
            StringAssert.Contains("claim", goal.Text);
        }

        [Test]
        public void Building_SaveUpForTheCheapestNextLevel()
        {
            ReachLevel(2);
            Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Reload));
            Goal goal = Pick();
            Assert.AreEqual(GoalTarget.Building, goal.Target);
            StringAssert.Contains("Save", goal.Text);
            Assert.That(goal.Progress, Is.InRange(0f, 1f));
        }

        [Test]
        public void TaskText_IsShortAndReadable()
        {
            Assert.AreEqual("Extract from a raid", NextGoal.TaskText(new PassChallenge { @event = "raid_extract", count = 1 }));
            Assert.AreEqual("Defeat 12 enemies", NextGoal.TaskText(new PassChallenge { @event = "kill", count = 12 }));
            Assert.AreEqual("Sell 3 Medical items", NextGoal.TaskText(new PassChallenge { @event = "handin_tag", count = 3, tag = "Medical" }));
            Assert.AreEqual("Finish 6 daily orders", NextGoal.TaskText(new PassChallenge { @event = "quest_daily", count = 6 }));
        }
    }
}
