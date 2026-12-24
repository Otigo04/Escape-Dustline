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

            public readonly List<string> perks = new List<string>();

            public int level = 50;
            public int Level => level;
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
                if (r.kind == "PERK") perks.Add(r.id);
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
                CosmeticExists = id => cosmetics.TryGet(id, out _),
                SkinExists = id => Mastery.WeaponSkins.IsBought(Mastery.WeaponSkins.Find(id))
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
        public void ValidatorRejectsShortcutsEarlyGearAndMoneyLoops()
        {
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[0].premium[0] = new PassReward { kind = "XP_BOOST", id = "xp", count = 1 })),
                Has.Some.Contains("shortcut"));
            Assert.That(Errors(Mutate(p => p.season_pass.premium.sp_boost = 1)), Has.Some.Contains("boost"));
            Assert.That(Errors(Mutate(p => p.season_pass.skip.price_crystals = 12)), Has.Some.Contains("Skip price"));
            Assert.That(Errors(Mutate(p => p.season_pass.premium.price.crystals = 100)), Has.Some.Contains("money loop"));
            Assert.That(Errors(Mutate(p => p.season_pass.premium.price.crystals = 500)), Has.Some.Contains("more than half"));
            Assert.That(Errors(Mutate(p => p.season_pass.sp.daily_cap = 900)), Has.Some.Contains("Daily cap"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[2].free[0].kind = "TITLE")), Has.Some.Contains("not supported"));
            Assert.That(Errors("{ not json"), Is.Not.Empty);

            // gear: never free, strong pieces not early and only with the level for them, few legendary ones
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            var checks = new PassChecks { Item = id => items.TryGet(id, out ItemDefinition item) ? item : null };
            PassReward Gun(string id, int count = 1) => new PassReward { kind = "ITEM", id = id, count = count };
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[1].free[0] = Gun("scrap_pistol")), checks), Has.Some.Contains("only for premium"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[5].premium[0] = Gun("battle_rifle")), checks), Has.Some.Contains("not before tier"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[24].premium_level = 0), checks), Has.Some.Contains("not before tier"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[24].premium[0].count = 2), checks), Has.Some.Contains("one piece"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[29].premium[1] = Gun("rail_gun")), checks), Has.Some.Contains("legendary pieces"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[29].premium[0] = Gun("storm_coil")), checks), Has.Some.Contains("never given away"));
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
            rewards.level = 11;
            Assert.AreEqual(100, pass.RetroactiveCrystals);
            Assert.AreEqual(PassResult.Ok, pass.BuyPremium(new CrystalPurchase()));
            Assert.IsTrue(save.premium);
            Assert.AreEqual("crystals", save.premiumSource);
            Assert.AreEqual(100, rewards.crystals, "tiers 3 and 8 give 50 each at once");
            Assert.AreEqual(11, save.claimedPremium.Count, "the epic gear of tier 10 waits for level 12");
            Assert.Contains("glacier_hat", rewards.cosmetics);
            Assert.AreEqual(PassResult.NeedsLevel, pass.Claim(10, true));
            Assert.IsFalse(rewards.items.ContainsKey("assault_rig"));
            rewards.level = 12;
            Assert.AreEqual(PassResult.Ok, pass.Claim(10, true));
            Assert.AreEqual(1, rewards.items["assault_rig"]);
            Assert.AreEqual(PassResult.AlreadyPremium, pass.BuyPremium(new CrystalPurchase()));
            Assert.AreEqual(PassResult.AlreadyClaimed, pass.Claim(1, true));
        }

        [Test]
        public void SkipCostsCrystalsPaysTheTierAndIsCapped()
        {
            PassService pass = Make();
            rewards.crystals = 59;
            Assert.AreEqual(PassResult.NotEnoughCrystals, pass.Skip());

            rewards.crystals = 2000;
            Assert.AreEqual(PassResult.Ok, pass.Skip());
            Assert.AreEqual(1, pass.Tier);
            Assert.AreEqual(1940, rewards.crystals);
            Assert.AreEqual(80, pass.SkipPrice, "every skip is dearer than the last one");
            Assert.AreEqual(50, rewards.coins, "tier 1 free is paid");
            Assert.IsTrue(pass.Claimed(1, false));

            for (int i = 0; i < 7; i++)
                Assert.AreEqual(PassResult.Ok, pass.Skip());
            Assert.AreEqual(8, pass.Tier);
            Assert.AreEqual(2000 - 1040 + 5, rewards.crystals, "eight skips cost more than premium itself; tier 8 free gives 5 back");
            Assert.AreEqual(PassResult.SkipLimit, pass.Skip());

            // not past tier 25
            save.skipped.Clear();
            save.sp = PassMath.SpAtTierStart(pack, 26);
            Assert.AreEqual(25, pass.Tier);
            Assert.AreEqual(PassResult.SkipLimit, pass.Skip());
        }

        // Every fifth tier is a highlight, and nothing in the premium track is a shortcut.
        [Test]
        public void PremiumTrack_HasGearAtEveryFifthTier_AndFewCoins()
        {
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            int coins = 0;
            foreach (PassTier t in pack.season_pass.tiers)
            {
                bool gear = false;
                foreach (PassReward r in t.premium)
                {
                    gear |= r.kind == "ITEM" && items.TryGet(r.id, out ItemDefinition item) && item.IsEquipment && item.Rarity >= Rarity.Rare;
                    coins += r.kind == "COINS" ? r.count : 0;
                }
                if (t.tier % 5 == 0)
                    Assert.IsTrue(gear, "tier " + t.tier);
                Assert.LessOrEqual(t.premium.Count, 2, "a card shows two rewards");
                Assert.LessOrEqual(t.free.Count, 2);
            }
            Assert.LessOrEqual(coins, 1000);
        }

        [Test]
        public void OldPackVersion_KeepsProgress_AndOpensThePremiumTiersAgain()
        {
            Make();
            save.sp = 3000;
            save.premium = true;
            save.packVersion = "1.0.1";
            save.claimedFree.AddRange(new[] { 1, 2 });
            save.claimedPremium.AddRange(new[] { 1, 2 });
            save.skipped.Add(6);

            PassService pass = Make();
            Assert.AreEqual(6, pass.Tier);
            Assert.IsTrue(save.premium);
            Assert.IsTrue(pass.Claimed(1, false));
            Assert.AreEqual(PassResult.Ok, pass.Claim(1, true));
            Make();
            Assert.IsTrue(save.claimedPremium.Contains(1), "only once");
        }

        // The first perk comes with the purchase, the others at their tiers.
        [Test]
        public void Premium_GivesTheFirstPerkAtOnce_AndOnlyOnce()
        {
            PassService pass = Make();
            rewards.crystals = 1000;
            Assert.AreEqual(PassResult.Ok, pass.BuyPremium(new CrystalPurchase()));
            CollectionAssert.AreEqual(new[] { "builder", "xp" }, rewards.perks);
            pass.Refresh();
            Make();
            Assert.AreEqual(2, rewards.perks.Count);

            save.sp = PassMath.SpAtTierStart(pack, 4); // tier 3
            pass = Make();
            Assert.AreEqual(PassResult.Ok, pass.Claim(3, true));
            CollectionAssert.AreEqual(new[] { "builder", "xp", "forge" }, rewards.perks);
        }

        // Premium was bought before there were perks: the file has no instantPaid.
        [Test]
        public void RunningPremium_FromBeforeThePerks_GetsThemOnce()
        {
            Make();
            save.sp = PassMath.SpAtTierStart(pack, 8); // tier 7
            save.premium = true;
            save.packVersion = "2.0.0";
            save.claimedPremium.AddRange(new[] { 1, 2, 3, 4, 5, 6, 7 });

            PassService pass = Make();
            CollectionAssert.AreEqual(new[] { "builder", "xp" }, rewards.perks);
            pass.ClaimAll();
            CollectionAssert.AreEqual(new[] { "builder", "xp", "forge", "shelves" }, rewards.perks);
            Make().ClaimAll();
            Assert.AreEqual(4, rewards.perks.Count);
        }

        [Test]
        public void EveryPerkIsInTheSeasonOnce_ThreeOfThemEarly_NoneFree()
        {
            var at = new Dictionary<string, int>();
            foreach (PassReward r in pack.season_pass.premium.instant)
                if (r.kind == "PERK")
                    at.Add(r.id, 0);
            foreach (PassTier t in pack.season_pass.tiers)
                foreach (PassReward r in t.premium)
                    if (r.kind == "PERK")
                        at.Add(r.id, t.tier);
            CollectionAssert.AreEquivalent(Array.ConvertAll(Profile.Perks.All, p => p.Id), at.Keys);
            Assert.AreEqual(0, at[Profile.Perks.Builder]);
            Assert.AreEqual(0, at[Profile.Perks.Xp]);
            Assert.LessOrEqual(at[Profile.Perks.Forge], 7);
            Assert.LessOrEqual(at[Profile.Perks.Shelves], 7);

            var perk = new PassReward { kind = "PERK", id = "gift", count = 1 };
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[1].free[0] = perk)), Has.Some.Contains("belongs to premium"));
            Assert.That(Errors(Mutate(p => p.season_pass.tiers[1].premium[0] = perk)), Has.Some.Contains("twice"));
        }

        [Test]
        public void GameRewards_PayCratesCasesAndSkins()
        {
            GameState state = GameState.CreateNew();
            var pay = new GameStateRewards(state);
            pay.Grant(new PassReward { kind = "CRATE", id = "raider", count = 2 });
            Assert.AreEqual(2, state.StoreSave.Crates("raider"));
            pay.Grant(new PassReward { kind = "WEAPON_SKIN", id = "glacier", count = 1 });
            pay.Grant(new PassReward { kind = "WEAPON_SKIN", id = "glacier", count = 1 });
            Assert.AreEqual(1, state.StoreSave.skins.Count);

            int coins = state.Wallet.Coins;
            for (int i = 0; i < 3; i++)
                pay.Grant(new PassReward { kind = "CASE", id = StorageCases.AmmoId, count = 1 });
            Assert.AreEqual(3, state.Case(StorageCases.AmmoId).Level);
            Assert.AreEqual(coins, state.Wallet.Coins);
            pay.Grant(new PassReward { kind = "CASE", id = StorageCases.AmmoId, count = 1 });
            Assert.AreEqual(coins + GameStateRewards.FullCaseCoins, state.Wallet.Coins);
        }

        // Buying premium late or the end of the season pays without asking for room: nothing may be sold off.
        [Test]
        public void GameRewards_GearWithoutRoom_WaitsInTheMailbox()
        {
            GameState state = GameState.CreateNew();
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            Assert.IsTrue(items.TryGet("battle_rifle", out ItemDefinition rifle));
            for (int i = 0; i < 1000 && state.StoreItem(rifle, 1) == 0; i++) { }
            int coins = state.Wallet.Coins, letters = state.MailSave.inbox.Count;

            new GameStateRewards(state).Grant(new PassReward { kind = "ITEM", id = "battle_rifle", count = 1 });
            Assert.AreEqual(coins, state.Wallet.Coins);
            Assert.AreEqual(letters + 1, state.MailSave.inbox.Count);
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
            PassTask kill = save.tasks.Find(t => t.id == "CH-S-6"); // 250 kills, from week 6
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
