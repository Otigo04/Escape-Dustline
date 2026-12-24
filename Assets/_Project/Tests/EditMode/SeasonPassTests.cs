using System;
using System.Collections.Generic;
using System.IO;
using Dustline.Loot;
using Dustline.Pass;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Season pass (docs/superpowers/specs/2026-12-20-battle-pass-design.md, section 13): pure logic, no scene.
    public class SeasonPassTests
    {
        static string ToolsPack => Path.Combine(Application.dataPath, "..", "tools", "economy", "pass", "pk.se.staubwinter.json");

        class FakeRewards : IPassRewards
        {
            public int crystals;
            public int coins;
            public bool full;
            public readonly Dictionary<string, int> items = new Dictionary<string, int>();
            public readonly List<string> cosmetics = new List<string>();

            public int Crystals => crystals;

            public bool TrySpendCrystals(int amount)
            {
                if (crystals < amount)
                    return false;
                crystals -= amount;
                return true;
            }

            public bool CanFit(IEnumerable<PassReward> rewards) => !full;

            public void Grant(PassReward r)
            {
                if (r.kind == "COINS") coins += r.count;
                if (r.kind == "CRYSTALS") crystals += r.count;
                if (r.kind == "ITEM") items[r.id] = (items.TryGetValue(r.id, out int n) ? n : 0) + r.count;
                if (r.kind == "COSMETIC") cosmetics.Add(r.id);
            }
        }

        DateTime now;
        LiveClock clock;
        FakeRewards rewards;
        SavedPass save;
        List<SavedPassResult> history;
        PassPack pack;

        static PassPack LoadPack(string json = null)
        {
            var errors = new List<string>();
            PassPack p = PassPack.Load(json ?? File.ReadAllText(ToolsPack), null, errors);
            Assert.IsNotNull(p, string.Join("; ", errors));
            return p;
        }

        [SetUp]
        public void SetUp()
        {
            pack = LoadPack();
            now = pack.Start.AddHours(1);
            clock = new LiveClock(() => now, _ => TimeSpan.Zero);
            rewards = new FakeRewards();
            save = new SavedPass();
            history = new List<SavedPassResult>();
        }

        PassService Make(Func<string, bool> maps = null) => new PassService(pack, save, history, clock, rewards, maps);

        void AtDay(double day) => now = pack.Start.AddDays(day).AddHours(1);

        // ----- data -----

        [Test]
        public void ShippedPackMatchesTheToolsPackAndPassesTheGameChecks()
        {
            var shipped = Resources.Load<TextAsset>("Packs/pk.se.staubwinter");
            Assert.IsNotNull(shipped, "Resources/Packs/pk.se.staubwinter.json missing");
            Assert.AreEqual(File.ReadAllText(ToolsPack).Replace("\r\n", "\n").Trim(), shipped.text.Replace("\r\n", "\n").Trim(),
                "Copy tools/economy/pass/pk.se.staubwinter.json to Resources/Packs");

            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            var cosmetics = Resources.Load<Profile.CosmeticCatalog>("CosmeticCatalog");
            var checks = new PassChecks
            {
                Item = id => items.TryGet(id, out ItemDefinition item) ? item : null,
                CosmeticExists = id => cosmetics.TryGet(id, out _)
            };
            var errors = new List<string>();
            Assert.IsNotNull(PassPack.Load(shipped.text, checks, errors), string.Join("; ", errors));
            Assert.AreEqual(30, pack.TierCount);
            Assert.AreEqual(30000, pack.SpToFinish);
            Assert.AreEqual(8, pack.Weeks);
        }

        // Decided by Orhan (24.12.2026): 1000 crystals. The track gives some back, but clearly less than half.
        [Test]
        public void PremiumCostsAThousandAndGivesClearlyLessBack()
        {
            Assert.AreEqual(1000, Make().PremiumPrice);
            int back = 0;
            foreach (PassTier t in pack.season_pass.tiers)
                foreach (PassReward r in t.premium)
                    if (r.kind == "CRYSTALS")
                        back += r.count;
            Assert.Greater(back, 0);
            Assert.LessOrEqual(back, pack.season_pass.premium.price.crystals * PassValidator.MaxPremiumReturn);
            // nobody has to buy a second pack because a few crystals are missing
            Assert.That(Store.CrystalPacks.All, Has.Some.Matches<Store.CrystalPack>(p => p.Amount == pack.season_pass.premium.price.crystals));
        }

        static string Mutate(Action<PassPack> change)
        {
            PassPack p = JsonUtility.FromJson<PassPack>(File.ReadAllText(ToolsPack));
            change(p);
            return JsonUtility.ToJson(p);
        }

        static List<string> Errors(string json, PassChecks checks = null)
        {
            var errors = new List<string>();
            Assert.IsNull(PassPack.Load(json, checks, errors));
            return errors;
        }

        [Test]
        public void ValidatorRejectsPowerAndMoneyLoops()
        {
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[0].premium[0] = new PassReward { kind = "WEAPON", id = "scrap_pistol", count = 1 })),
                Has.Some.Contains("power"));
            Assert.That(Errors(Mutate(p => p.season_pass.premium.sp_boost = 1)), Has.Some.Contains("boost"));
            Assert.That(Errors(Mutate(p => p.season_pass.skip.price_crystals = 12)), Has.Some.Contains("Skip price"));
            Assert.That(Errors(Mutate(p => p.season_pass.premium.price.crystals = 100)), Has.Some.Contains("money loop"));
            Assert.That(Errors(Mutate(p => p.season_pass.premium.price.crystals = 200)), Has.Some.Contains("more than half"));
            Assert.That(Errors(Mutate(p => p.season_pass.sp.daily_cap = 900)), Has.Some.Contains("Daily cap"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[2].free[0].kind = "TITLE")), Has.Some.Contains("not supported"));
            Assert.That(Errors("{ not json"), Is.Not.Empty);

            // an equipment item in a track is power too
            ItemDefinition gun = ItemDefinition.CreateRuntime("Gun", ItemCategory.Equipment, Rarity.Common, 1, "scrap_pistol");
            var checks = new PassChecks { Item = id => id == "scrap_pistol" ? gun : ItemDefinition.CreateRuntime(id, ItemCategory.Material, Rarity.Common, 99, id) };
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[1].free[0] = new PassReward { kind = "ITEM", id = "scrap_pistol", count = 1 }), checks),
                Has.Some.Contains("power"));
        }

        // ----- tiers -----

        [Test]
        public void TierFollowsSpAtTheEdges()
        {
            Assert.AreEqual(0, PassMath.TierFor(pack, 0));
            Assert.AreEqual(0, PassMath.TierFor(pack, 599));
            Assert.AreEqual(1, PassMath.TierFor(pack, 600));
            Assert.AreEqual(5, PassMath.TierFor(pack, 3000));
            Assert.AreEqual(29, PassMath.TierFor(pack, 29999));
            Assert.AreEqual(30, PassMath.TierFor(pack, 30000));
            Assert.AreEqual(0, PassMath.OverflowFor(pack, 32499));
            Assert.AreEqual(1, PassMath.OverflowFor(pack, 32500));
            Assert.AreEqual(5, PassMath.OverflowFor(pack, 99999));
        }

        // ----- daily cap and catch-up -----

        [Test]
        public void DailyCapCutsAndResetsNextDay()
        {
            PassService pass = Make();
            save.sp = 2000; // on plan, no catch-up
            Assert.AreEqual(399, pass.AddSp(399, true));
            Assert.AreEqual(1, pass.AddSp(50, true));
            Assert.AreEqual(0, pass.AddSp(50, true));
            Assert.AreEqual(500, pass.AddSp(500, false), "weekly and season SP skip the cap");

            AtDay(1);
            Assert.AreEqual(50, pass.AddSp(50, true));
            Assert.AreEqual(50, pass.TodaySp);
        }

        [Test]
        public void CatchUpOnlyWhenBehind()
        {
            PassService pass = Make();
            AtDay(20); // plan: 20/56*30 = 10.7 tiers
            Assert.IsTrue(pass.CatchingUp);
            Assert.AreEqual(500, pass.DailyCap);
            Assert.AreEqual(50, pass.AddSp(40, true));

            save.sp = PassMath.SpAtTierStart(pack, 9); // tier 8: 2.7 behind
            Assert.IsFalse(pass.CatchingUp);
            Assert.AreEqual(40, pass.AddSp(40, true));
        }

        [Test]
        public void SpNeverPassTheLastOverflowLevel()
        {
            PassService pass = Make();
            save.sp = PassMath.MaxSp(pack) - 10;
            Assert.AreEqual(10, pass.AddSp(800, false));
        }

        // ----- claiming -----

        [Test]
        public void ClaimOnceFreeWithoutPremiumPremiumBlocked()
        {
            PassService pass = Make();
            Assert.AreEqual(PassResult.NotReached, pass.Claim(1, false));
            save.sp = 600;
            Assert.AreEqual(PassResult.Ok, pass.Claim(1, false));
            Assert.AreEqual(50, rewards.coins);
            Assert.AreEqual(PassResult.AlreadyClaimed, pass.Claim(1, false));
            Assert.AreEqual(50, rewards.coins);
            Assert.AreEqual(PassResult.NeedsPremium, pass.Claim(1, true));

            rewards.full = true;
            save.sp = 1200;
            Assert.AreEqual(PassResult.StorageFull, pass.Claim(2, false));
            Assert.IsFalse(pass.Claimed(2, false));
        }

        [Test]
        public void PremiumIsRetroactiveAndBoughtOnce()
        {
            PassService pass = Make();
            save.sp = PassMath.SpAtTierStart(pack, 13); // tier 12 reached
            rewards.crystals = 999;
            Assert.AreEqual(PassResult.NotEnoughCrystals, pass.BuyPremium(new CrystalPurchase()));
            Assert.IsFalse(save.premium);
            Assert.AreEqual(999, rewards.crystals);

            rewards.crystals = 1000;
            Assert.AreEqual(48, pass.RetroactiveCrystals);
            Assert.AreEqual(PassResult.Ok, pass.BuyPremium(new CrystalPurchase()));
            Assert.IsTrue(save.premium);
            Assert.AreEqual("crystals", save.premiumSource);
            Assert.AreEqual(48, rewards.crystals, "tiers 3, 6, 9, 12 give 12 each at once");
            Assert.AreEqual(12, save.claimedPremium.Count);
            Assert.Contains("top_black", rewards.cosmetics);
            Assert.AreEqual(PassResult.AlreadyPremium, pass.BuyPremium(new CrystalPurchase()));
            Assert.AreEqual(PassResult.AlreadyClaimed, pass.Claim(1, true));
        }

        [Test]
        public void SkipCostsCrystalsPaysTheTierAndIsCapped()
        {
            PassService pass = Make();
            rewards.crystals = 14;
            Assert.AreEqual(PassResult.NotEnoughCrystals, pass.Skip());

            rewards.crystals = 1000;
            Assert.AreEqual(PassResult.Ok, pass.Skip());
            Assert.AreEqual(1, pass.Tier);
            Assert.AreEqual(985, rewards.crystals);
            Assert.AreEqual(50, rewards.coins, "tier 1 free is paid");
            Assert.IsTrue(pass.Claimed(1, false));

            for (int i = 0; i < 9; i++)
                Assert.AreEqual(PassResult.Ok, pass.Skip());
            Assert.AreEqual(10, pass.Tier);
            Assert.AreEqual(PassResult.SkipLimit, pass.Skip());

            // not past tier 25
            save.skipped.Clear();
            save.sp = PassMath.SpAtTierStart(pack, 26);
            Assert.AreEqual(25, pass.Tier);
            Assert.AreEqual(PassResult.SkipLimit, pass.Skip());
        }

        [Test]
        public void OverflowClaimsEachLevelOnce()
        {
            PassService pass = Make();
            save.sp = pack.SpToFinish + 2 * 2500;
            Assert.AreEqual(2, pass.OverflowClaimable);
            Assert.AreEqual(PassResult.Ok, pass.ClaimOverflow());
            Assert.AreEqual(PassResult.Ok, pass.ClaimOverflow());
            Assert.AreEqual(PassResult.Nothing, pass.ClaimOverflow());
            Assert.AreEqual(160, rewards.coins);
            Assert.AreEqual(20, rewards.items["scrap"]);
        }

        // ----- challenges -----

        [Test]
        public void DrawIsDeterministicAndSkipsYesterday()
        {
            PassService a = Make();
            var first = save.tasks.FindAll(t => t.scope == "daily").ConvertAll(t => t.id);
            Assert.AreEqual(3, first.Count);
            Assert.AreEqual(4, save.tasks.FindAll(t => t.scope == "weekly").Count);
            Assert.AreEqual(6, save.tasks.FindAll(t => t.scope == "season").Count);

            var other = new SavedPass();
            new PassService(pack, other, new List<SavedPassResult>(), clock, new FakeRewards());
            CollectionAssert.AreEqual(first, other.tasks.FindAll(t => t.scope == "daily").ConvertAll(t => t.id));

            AtDay(1);
            a.Refresh();
            var second = save.tasks.FindAll(t => t.scope == "daily").ConvertAll(t => t.id);
            Assert.AreEqual(3, second.Count);
            foreach (string id in second)
                CollectionAssert.DoesNotContain(first, id);
        }

        [Test]
        public void NeedsFilterTheDraw()
        {
            for (int day = 0; day < 20; day++)
            {
                AtDay(day);
                save = new SavedPass();
                Make(map => map != "suburbs");
                foreach (PassTask t in save.tasks)
                    CollectionAssert.IsEmpty(pack.Challenge(t.id).needs ?? new List<string>(), t.id);
            }
        }

        [Test]
        public void ChallengeProgressClaimOnceAndNotOutsideTheWindow()
        {
            PassService pass = Make();
            PassTask kill = save.tasks.Find(t => t.id == "CH-S-6"); // 500 kills, from week 6
            PassTask extract = save.tasks.Find(t => t.id == "CH-S-1"); // 30 extractions, week 1
            pass.OnEvent(new ProgressEvent { Name = "kill", Count = 200 });
            Assert.AreEqual(0, kill.count, "locked until week 6");

            for (int i = 0; i < 30; i++)
                pass.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            Assert.IsTrue(extract.done);
            int sp = save.sp;
            Assert.AreEqual(PassResult.Ok, pass.ClaimTask("CH-S-1"));
            Assert.AreEqual(sp + 800, save.sp);
            Assert.AreEqual(PassResult.AlreadyClaimed, pass.ClaimTask("CH-S-1"));

            // before the start nothing counts (a fresh clock: the high-water mark never goes back)
            now = pack.Start.AddDays(-1);
            clock = new LiveClock(() => now, _ => TimeSpan.Zero);
            save = new SavedPass();
            PassService early = Make();
            early.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            Assert.AreEqual(PassPhase.Upcoming, early.Phase);
            Assert.AreEqual(0, save.sp);
            Assert.IsEmpty(save.tasks);
        }

        [Test]
        public void HandInAndLootValueFilters()
        {
            PassService pass = Make();
            var c = new PassChallenge { id = "X", scope = "daily", @event = "handin_tag", tag = "Material", count = 5, sp = 100 };
            pack.season_pass.challenges.Add(c);
            var v = new PassChallenge { id = "Y", scope = "daily", @event = "raid_extract_value", minLoot = 300, count = 1, sp = 100 };
            pack.season_pass.challenges.Add(v);
            save.tasks.Add(new PassTask { id = "X", scope = "daily", periodKey = clock.DayKey });
            save.tasks.Add(new PassTask { id = "Y", scope = "daily", periodKey = clock.DayKey });

            pass.OnEvent(new ProgressEvent { Name = "handin_tag", Count = 3, Tags = new[] { "Valuable" } });
            pass.OnEvent(new ProgressEvent { Name = "handin_tag", Count = 3, Tags = new[] { "Material", "Tools" } });
            Assert.AreEqual(3, pass.Task("X").count);
            pass.OnEvent(new ProgressEvent { Name = "raid_extract_value", Count = 1, Value = 299 });
            Assert.IsFalse(pass.Task("Y").done);
            pass.OnEvent(new ProgressEvent { Name = "raid_extract_value", Count = 1, Value = 300 });
            Assert.IsTrue(pass.Task("Y").done);
        }

        [Test]
        public void ProgressBusReachesThePass()
        {
            PassService pass = Make();
            save.sp = 3000;
            void Listen(ProgressEvent e) => pass.OnEvent(e);
            Progress.Emitted += Listen;
            try
            {
                Progress.RaidEnded(true, 4, 0, new List<ItemStack>(), false);
                Progress.Emit("daily_claim");
            }
            finally
            {
                Progress.Emitted -= Listen;
            }
            Assert.AreEqual(3000 + 40 + 50, save.sp);
            Assert.AreEqual(1, save.extractStreak);
        }

        // ----- time -----

        [Test]
        public void ClockNeverGoesBack()
        {
            PassService pass = Make();
            AtDay(3);
            int day = clock.DayKey;
            pass.AddSp(400, true);
            now = now.AddDays(-2);
            Assert.AreEqual(day, clock.DayKey, "turning the clock back opens no day");
            Assert.AreEqual(0, pass.AddSp(100, true));

            var restored = new LiveClock(() => pack.Start, _ => TimeSpan.Zero);
            restored.Restore(clock.LastSeenUtc);
            Assert.AreEqual(day, restored.DayKey);
        }

        [Test]
        public void DayStartsAtFourLocal()
        {
            var at = new DateTime(2027, 1, 4, 3, 59, 0);
            Assert.AreEqual(LiveClock.DayKeyOf(at) + 1, LiveClock.DayKeyOf(at.AddMinutes(1)));
            // Monday 04:00 starts a week, Monday 03:59 is still the old one
            Assert.AreEqual(LiveClock.WeekKeyOf(LiveClock.DayKeyOf(at)) + 1, LiveClock.WeekKeyOf(LiveClock.DayKeyOf(at.AddMinutes(1))));
            var forward = new LiveClock(() => at, _ => TimeSpan.FromHours(2));
            Assert.AreEqual(LiveClock.DayKeyOf(at.AddHours(2)), forward.DayKey);
        }

        [Test]
        public void GraceThenAutomaticSettlementOnce()
        {
            PassService pass = Make();
            save.sp = PassMath.SpAtTierStart(pack, 4); // tier 3
            save.premium = true;
            PassTask season = save.tasks.Find(t => t.id == "CH-S-1");
            season.count = 30;
            season.done = true;

            now = pack.End.AddHours(1);
            Assert.AreEqual(PassPhase.Grace, pass.Phase);
            int sp = save.sp;
            pass.OnEvent(new ProgressEvent { Name = "raid_extract", Count = 1 });
            Assert.AreEqual(sp, save.sp, "no SP after the end");
            Assert.AreEqual(PassResult.Ok, pass.Claim(1, false));
            Assert.AreEqual(PassResult.Closed, pass.BuyPremium(new GrantPurchase()));

            now = pack.GraceEnd.AddMinutes(1);
            pass.Refresh();
            Assert.AreEqual(PassPhase.Over, pass.Phase);
            Assert.IsTrue(save.settled);
            Assert.IsTrue(season.claimed);
            // 800 SP of the season challenge lift tier 3 to tier 4
            Assert.AreEqual(4, pass.Tier);
            Assert.AreEqual(4, save.claimedFree.Count);
            Assert.AreEqual(4, save.claimedPremium.Count);
            Assert.AreEqual(1, history.Count);
            Assert.IsNotEmpty(pass.LastSettlement);

            int coins = rewards.coins;
            pass.Refresh();
            Assert.AreEqual(coins, rewards.coins, "settled once");
            Assert.AreEqual(1, history.Count);
            Assert.AreEqual(PassResult.Closed, pass.Claim(4, false));
        }

        [Test]
        public void NewSeasonArchivesTheOldOne()
        {
            save.seasonId = "pk.se.old";
            save.sp = 9000;
            save.premium = true;
            save.lastSeenTier = 9;
            save.claimedFree.Add(1);
            Make();
            Assert.AreEqual(pack.id, save.seasonId);
            Assert.AreEqual(0, save.sp);
            Assert.IsFalse(save.premium);
            Assert.IsEmpty(save.claimedFree);
            Assert.AreEqual(1, history.Count);
            Assert.AreEqual("pk.se.old", history[0].id);
            Assert.AreEqual(9, history[0].tier);
            Assert.IsTrue(history[0].premium);
        }

        [Test]
        public void PendingCountsTiersOverflowAndChallenges()
        {
            PassService pass = Make();
            Assert.AreEqual(0, pass.PendingCount);
            save.sp = 1200;
            Assert.AreEqual(2, pass.PendingCount);
            save.tasks[0].done = true;
            Assert.AreEqual(3, pass.PendingCount);
            Assert.AreEqual(1, pass.TasksPending);
            Assert.AreEqual(3, pass.ClaimAll());
            Assert.AreEqual(0, pass.PendingCount);
        }

        // ----- save -----

        [Test]
        public void SaveRoundTripAndOldFilesLoad()
        {
            var state = GameState.CreateNew();
            state.PassSave.sp = 4321;
            state.PassSave.claimedFree.Add(2);
            state.PassHistory.Add(new SavedPassResult { id = "pk.se.old", tier = 12 });
            state.Clock.Restore(1_800_000_000);
            string json = JsonUtility.ToJson(state.ToSaveData());

            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), null);
            Assert.AreEqual(4321, loaded.PassSave.sp);
            CollectionAssert.AreEqual(new[] { 2 }, loaded.PassSave.claimedFree);
            Assert.AreEqual("pk.se.old", loaded.PassHistory[0].id);
            Assert.GreaterOrEqual(loaded.Clock.LastSeenUtc, 1_800_000_000);

            // a file from before the pass: defaults, nothing breaks
            GameState old = GameState.FromSaveData(JsonUtility.FromJson<SaveData>("{\"version\":1,\"coins\":50,\"crystals\":5}"), null);
            Assert.AreEqual(0, old.PassSave.sp);
            Assert.IsEmpty(old.PassHistory);
            Assert.AreEqual(50, old.Wallet.Coins);
        }
    }
}
