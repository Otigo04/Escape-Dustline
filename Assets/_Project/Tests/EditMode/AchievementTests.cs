using System;
using System.Collections.Generic;
using System.Linq;
using Dustline.Achievements;
using Dustline.BaseBuilding;
using Dustline.Codex;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Quests;
using Dustline.Raid;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class AchievementTests
    {
        static GameState Camp()
        {
            GameState state = GameState.CreateNew();
            state.FinishTutorial();
            return state;
        }

        static GameState Reload(GameState state) =>
            GameState.FromSaveData(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData())), null);

        // A file as the game before the achievements wrote it: the block is missing.
        static SaveData OldFile(Action<SaveData> fill)
        {
            SaveData data = SaveData.CreateEmpty();
            data.tutorialDone = true;
            fill(data);
            string json = JsonUtility.ToJson(data);
            int at = json.IndexOf("\"achievements\":", StringComparison.Ordinal), end = json.IndexOf("\"unlockedMaps\":", StringComparison.Ordinal);
            Assert.Greater(at, 0);
            Assert.Greater(end, at);
            return JsonUtility.FromJson<SaveData>(json.Remove(at, end - at));
        }

        static Achievement Get(string id)
        {
            Achievement a = AchievementList.Find(id);
            Assert.IsNotNull(a, id);
            return a;
        }

        static AchievementRaid Raid(string map = "valeria", bool extracted = true) =>
            new AchievementRaid { Map = map, Exit = "North Road", Extracted = extracted, Kills = 3 };

        // ----- the list -----

        [Test]
        public void List_IsSound()
        {
            Assert.AreEqual(31, AchievementList.All.Length);
            Assert.AreEqual(AchievementList.All.Length, AchievementList.All.Select(a => a.Id).Distinct().Count());
            Assert.AreEqual(AchievementList.All.Length, AchievementList.All.Select(a => a.Name).Distinct().Count());
            foreach (AchievementGroup group in Enum.GetValues(typeof(AchievementGroup)))
                Assert.IsNotEmpty(AchievementList.In(group), group.ToString());

            foreach (Achievement a in AchievementList.All)
            {
                Assert.That(a.Tiers, Is.InRange(1, AchievementList.TierCoins.Length), a.Id);
                Assert.Greater(a.Goals[0], 0, a.Id);
                for (int i = 1; i < a.Tiers; i++)
                    Assert.Greater(a.Goals[i], a.Goals[i - 1], a.Id);
                for (int i = 0; i < a.Tiers; i++)
                    StringAssert.DoesNotContain("{", a.Describe(i), a.Id);
                Assert.IsNotNull(Resources.Load<Sprite>("Icons/" + a.Icon), a.Icon);
            }
        }

        [Test]
        public void Rewards_StaySmall()
        {
            int coins = 0, crystals = 0;
            foreach (Achievement a in AchievementList.All)
                for (int i = 0; i < a.Tiers; i++)
                {
                    coins += a.Coins(i);
                    crystals += a.CrystalsAt(i);
                }
            Assert.AreEqual(14000, coins);
            Assert.AreEqual(45, crystals);
        }

        // Nothing is met by a new player who has only done the tutorial.
        [Test]
        public void NewGame_HasNothingReached()
        {
            var book = new AchievementBook(Camp());
            Assert.AreEqual(0, book.Waiting());
            Assert.IsNull(book.TakeNews());
        }

        // ----- every goal can be reached in the game as it is -----

        [Test]
        public void Goals_FitWhatTheGameHas()
        {
            int Top(string id) => Get(id).Goals[Get(id).Tiers - 1];

            Assert.LessOrEqual(Top("maps"), RaidMaps.All.Count(m => m.Available));
            Assert.IsTrue(RaidMaps.All.Any(m => m.Available && m.Difficulty == RaidDifficulty.VeryHard));
            // three on every one of the eleven maps, four in the Industrial Zone
            Assert.LessOrEqual(Top("exits"), RaidMaps.All.Count(m => m.Available) * 3);
            Assert.IsNotEmpty(KeyPlan.Rooms);
            Assert.LessOrEqual(Top("level"), PlayerProfile.MaxLevel);
            Assert.LessOrEqual(Top("building"), BuildingLevels.MaxLevel);
            Assert.LessOrEqual(BuildingLevels.RequiredPlayerLevel(Top("building")), PlayerProfile.MaxLevel);
            Assert.LessOrEqual(Top("all_buildings"), BuildingLevels.MaxLevel);
            Assert.LessOrEqual(Top("blueprints"), BlueprintPlan.All.Length);
            Assert.LessOrEqual(Top("mastery"), Mastery.WeaponMastery.MaxLevel);
            // the biggest maps have more enemies than the best raid asks for
            Assert.LessOrEqual(Top("best_kills"), RaidMaps.All.Max(m => m.EnemiesMin));
            Assert.IsNotNull(QuestRuntime.Pack);
            Assert.LessOrEqual(Top("quests"), QuestRuntime.Pack.quests.Count);

            CodexCatalog codex = CodexCatalog.FromGame();
            Assert.LessOrEqual(Top("codex_enemies"), codex.Page(CodexCatalog.EnemyPage).Entries.Count);
            Assert.LessOrEqual(Top("codex_items"), codex.Pages.Where(p => !p.Enemies).Sum(p => p.Entries.Count));
        }

        // The thirteen names are the ones the codex enters, and there is no fourteenth boss.
        [Test]
        public void Bosses_AreTheOnesInTheCodex()
        {
            CodexCatalog codex = CodexCatalog.FromGame();
            var bosses = codex.Page(CodexCatalog.EnemyPage).Entries.Where(e => e.Enemy.Rank == Enemies.EnemyRank.Boss).Select(e => e.Id);
            CollectionAssert.AreEquivalent(AchievementList.Bosses, bosses);
            Assert.AreEqual(AchievementList.Bosses.Length, Get("boss_types").Goals[2]);
        }

        // Every achievement moves to its top by what the game writes down.
        [Test]
        public void EveryAchievement_ReachesItsTop()
        {
            GameState start = Camp();
            var counted = new AchievementBook(start);
            foreach (RaidMap map in RaidMaps.All.Where(m => m.Available))
                for (int i = 0; i < 3; i++)
                    counted.RaidEnded(new AchievementRaid
                    {
                        Map = map.Id, Exit = "Exit " + i, Extracted = true, Night = true, VeryHard = true, Kills = 0, Bosses = 2, Loot = 500, Doors = 1
                    });
            for (int i = 0; i < 150; i++)
                counted.Crafted();
            counted.Sold(100000);

            SaveData data = start.ToSaveData();
            data.totalXp = Enumerable.Range(1, 30).Sum(PlayerProfile.XpForLevel);
            data.stats = new PlayerStats
            {
                raids = 200, extractions = 200, scavengerKills = 2000, raiderKills = 1200, bossKills = 40, containersSearched = 1200,
                bodiesSearched = 1200, grenadesThrown = 250, lootValue = 150000, bestLootValue = 2000, bestKills = 20
            };
            data.buildings.Clear();
            foreach (string id in BuildingLevels.Upgradable)
                data.buildings.Add(new SavedBuilding { id = id, level = 8 });
            data.renownLevel = 10;
            data.mastery.GetOrAdd("rifle").kills = 1200;
            for (int i = 0; i < 160; i++)
                data.codex.items.Add("item" + i);
            data.codex.enemies.AddRange(AchievementList.Bosses);
            for (int i = 0; i < 18; i++)
                data.codex.enemies.Add("enemy" + i);
            for (int i = 0; i < 100; i++)
                data.quests.quests.Add(new SavedQuest { id = "q" + i, state = QuestState.Done });
            data.blueprints.Clear();
            data.blueprints.AddRange(BlueprintPlan.All.Select(b => b.Item.Id));

            var book = new AchievementBook(GameState.FromSaveData(data, null));
            foreach (Achievement a in AchievementList.All)
                Assert.AreEqual(a.Tiers, book.Reached(a), $"{a.Id}: {book.Value(a)}");
        }

        // ----- counting -----

        [Test]
        public void Raid_CountsOnlyWhatItWas()
        {
            GameState state = Camp();
            var book = new AchievementBook(state);
            SavedAchievements save = state.AchievementsSave;

            book.RaidEnded(new AchievementRaid { Map = "forest", Exit = "Forest Road", Extracted = false, Night = true, VeryHard = true, Bosses = 2, Loot = 900, Doors = 1 });
            Assert.AreEqual(1, save.doorsOpened);
            Assert.AreEqual(1, save.doubleBosses);
            Assert.AreEqual(0, save.nightRuns + save.hardRuns + save.bossRuns + save.quietRuns + save.bestStreak + save.maps.Count + save.exits.Count);

            book.RaidEnded(Raid());
            book.RaidEnded(Raid());
            CollectionAssert.AreEqual(new[] { "valeria" }, save.maps);
            CollectionAssert.AreEqual(new[] { "valeria:North Road" }, save.exits);
            Assert.AreEqual(0, save.nightRuns + save.hardRuns + save.bossRuns + save.quietRuns);

            // without a kill, but with nothing in the pack
            book.RaidEnded(new AchievementRaid { Map = "valeria", Extracted = true, Loot = AchievementList.QuietLoot - 1 });
            Assert.AreEqual(0, save.quietRuns);
            book.RaidEnded(new AchievementRaid { Map = "valeria", Extracted = true, Loot = AchievementList.QuietLoot });
            Assert.AreEqual(1, save.quietRuns);
        }

        [Test]
        public void Streak_BreaksWithADeath_AndWithAnAbandonedRaid()
        {
            GameState state = Camp();
            var book = new AchievementBook(state);
            for (int i = 0; i < 4; i++)
                book.RaidEnded(Raid());
            Assert.AreEqual(4, state.AchievementsSave.streak);

            state.Stats.deaths++;
            book.RaidEnded(Raid(extracted: false));
            book.RaidEnded(Raid());
            Assert.AreEqual(1, state.AchievementsSave.streak);

            state.MarkRaidStarted();
            state = Reload(state);
            Assert.IsTrue(state.ResolveAbandonedRaid());
            book = new AchievementBook(state);
            book.RaidEnded(Raid());
            Assert.AreEqual(1, state.AchievementsSave.streak);
            Assert.AreEqual(4, state.AchievementsSave.bestStreak);
        }

        [Test]
        public void Tutorial_DoesNotCount()
        {
            GameState state = GameState.CreateNew();
            state.Stats.extractions = 1;
            state.Stats.scavengerKills = 4;
            state.Stats.containersSearched = 3;
            state.FinishTutorial();
            var book = new AchievementBook(state);
            Assert.AreEqual(0, book.Value(Get("extract")));
            Assert.AreEqual(0, book.Value(Get("kills")));
            Assert.AreEqual(0, book.Value(Get("crates")));

            state.Stats.scavengerKills++;
            // asked again later (test switches): what was done since then stays
            state.FinishTutorial();
            Assert.AreEqual(1, new AchievementBook(Reload(state)).Value(Get("kills")));
        }

        // The end of a raid outside of a raid map (tests, tutorial scene) counts nothing.
        [Test]
        public void RaidManager_OutsideOfARaidMap_CountsNothing()
        {
            GameState state = Camp();
            GameSession.Use(state);
            var go = new GameObject("Raid Manager");
            try
            {
                go.AddComponent<RaidManager>().Extract();
                Assert.AreEqual(0, state.AchievementsSave.streak);
                Assert.IsEmpty(state.AchievementsSave.maps);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                GameSession.Reset();
            }
        }

        // ----- tiers and rewards -----

        [Test]
        public void Tiers_ArePaidOnceEach()
        {
            GameState state = Camp();
            var book = new AchievementBook(state);
            Achievement extract = Get("extract");
            int coins = state.Wallet.Coins;

            state.Stats.extractions = 4;
            Assert.IsFalse(book.Claim(extract).Any);
            state.Stats.extractions = 5;
            Assert.AreEqual(1, book.Reached(extract));
            Assert.AreEqual(1, book.Waiting(AchievementGroup.Raids));
            Assert.AreEqual(50, book.Claim(extract).Coins);
            Assert.IsFalse(book.Claim(extract).Any);
            Assert.AreEqual(1, book.Open(extract));

            // two tiers at once
            state.Stats.extractions = 100;
            AchievementReward rest = book.Claim(extract);
            Assert.AreEqual(2, rest.Tiers);
            Assert.AreEqual(425, rest.Coins);
            Assert.AreEqual(3, book.Open(extract));
            Assert.AreEqual(coins + 475, state.Wallet.Coins);
            Assert.AreEqual(0, book.Waiting());
        }

        // The camp's windows look at the save on every change, also in the middle of a payment.
        [Test]
        public void Claim_InsideAClaim_PaysNothing()
        {
            GameState state = Camp();
            state.Stats.scavengerKills = 2000;
            state.Changed += () => new AchievementBook(state).ClaimAll();
            int coins = state.Wallet.Coins, crystals = state.Wallet.Crystals;

            new AchievementBook(state).Claim(Get("kills"));
            Assert.AreEqual(coins + 475, state.Wallet.Coins);
            Assert.AreEqual(crystals + 5, state.Wallet.Crystals);
        }

        // Whatever the file holds, money and mark are in it together.
        [Test]
        public void ClosedApp_NeverPaysTwice()
        {
            GameState state = Camp();
            state.Stats.scavengerKills = 60;
            GameState before = Reload(state);
            Assert.AreEqual(50, new AchievementBook(state).ClaimAll().Coins);
            GameState after = Reload(state);

            // killed before the save was written: nothing paid, still waiting
            Assert.AreEqual(state.Wallet.Coins - 50, before.Wallet.Coins);
            Assert.AreEqual(1, new AchievementBook(before).Waiting());
            // killed after it: paid, nothing waiting
            Assert.AreEqual(state.Wallet.Coins, after.Wallet.Coins);
            Assert.IsFalse(new AchievementBook(after).ClaimAll().Any);
        }

        [Test]
        public void Rewards_AreNoXp()
        {
            GameState state = Camp();
            state.Stats.scavengerKills = 2000;
            int xp = state.Profile.TotalXp;
            Assert.IsTrue(new AchievementBook(state).ClaimAll().Any);
            Assert.AreEqual(xp, state.Profile.TotalXp);
        }

        // ----- telling -----

        [Test]
        public void News_AreToldOnce_ManyInOneLine()
        {
            GameState state = Camp();
            state.Stats.extractions = 5;
            StringAssert.Contains("Way Home I.", new AchievementBook(state).TakeNews());
            Assert.IsNull(new AchievementBook(Reload(state)).TakeNews());

            state.Stats.extractions = 100;
            state.Stats.scavengerKills = 50;
            StringAssert.StartsWith("3 achievements", new AchievementBook(state).TakeNews());
            Assert.IsNull(new AchievementBook(state).TakeNews());
        }

        [Test]
        public void Camp_TellsNothingWhileAWindowIsOpen_OrInTheGuidedCamp()
        {
            GameState state = Camp();
            state.Stats.extractions = 5;
            var said = new List<string>();
            AchievementTracker.Announce(state, true, said.Add);
            Assert.IsEmpty(said);

            state.SetCampStep((int)Hub.CampStep.Done);
            AchievementTracker.Announce(state, false, said.Add);
            Assert.IsEmpty(said);
            AchievementTracker.Announce(state, true, said.Add);
            AchievementTracker.Announce(state, true, said.Add);
            Assert.AreEqual(1, said.Count);
        }

        // ----- older saves -----

        [Test]
        public void OldSave_CountsWhatItProves_AndTellsItInOneLine()
        {
            SaveData data = OldFile(d =>
            {
                d.stats = new PlayerStats { raids = 31, extractions = 26, deaths = 5, scavengerKills = 300, raiderKills = 90, bossKills = 12 };
                d.buildings.Add(new SavedBuilding { id = "storage", level = 5 });
                d.codex.enemies.AddRange(new[] { "Enemy_Warlord", "Enemy_Captain", "Enemy_Reaper" });
                for (int i = 0; i < 6; i++)
                    d.quests.quests.Add(new SavedQuest { id = "q" + i, state = i < 5 ? QuestState.Done : QuestState.Active });
            });
            Assert.AreEqual(0, data.achievements.version);

            GameState state = GameState.FromSaveData(data, null);
            var book = new AchievementBook(state);
            // one extraction was the tutorial
            Assert.AreEqual(25, book.Value(Get("extract")));
            Assert.AreEqual(2, book.Reached(Get("extract")));
            Assert.AreEqual(2, book.Reached(Get("building")));
            Assert.AreEqual(0, book.Reached(Get("all_buildings")));
            Assert.AreEqual(1, book.Reached(Get("boss_types")));
            Assert.AreEqual(1, book.Reached(Get("quests")));

            StringAssert.Contains("achievements reached", book.TakeNews());
            Assert.IsNull(book.TakeNews());

            // the tutorial is taken off once, not with every start
            Assert.AreEqual(25, new AchievementBook(Reload(Reload(state))).Value(Get("extract")));
            // the first row starts with the first raid from now on
            book.RaidEnded(Raid());
            Assert.AreEqual(1, state.AchievementsSave.streak);
        }

        [Test]
        public void OldSave_WithoutARaid_StartsAtZero()
        {
            GameState state = GameState.FromSaveData(OldFile(d => d.blueprintsVersion = GameState.BlueprintsVersion), null);
            foreach (Achievement a in AchievementList.All)
                Assert.GreaterOrEqual(new AchievementBook(state).Value(a), 0, a.Id);
            Assert.AreEqual(0, new AchievementBook(state).Waiting());
        }

        [Test]
        public void Save_KeepsEverything()
        {
            GameState state = Camp();
            var book = new AchievementBook(state);
            book.RaidEnded(new AchievementRaid { Map = "depot", Exit = "The 4:15", Extracted = true, Night = true, Bosses = 1, Doors = 2, Kills = 1 });
            book.Crafted();
            book.Sold(1234);
            state.Stats.extractions = 5;
            book.ClaimAll();
            book.TakeNews();

            Assert.AreEqual(JsonUtility.ToJson(state.AchievementsSave), JsonUtility.ToJson(Reload(state).AchievementsSave));
        }

        [Test]
        public void BrokenBlock_IsHealed()
        {
            var save = new SavedAchievements { claimed = null, told = null, maps = new List<string> { null, "", "valeria" }, exits = null, before = null };
            save.Heal();
            Assert.IsNotNull(save.before);
            CollectionAssert.AreEqual(new[] { "valeria" }, save.maps);
            Assert.IsEmpty(save.claimed);
            Assert.IsEmpty(save.told);
            Assert.IsEmpty(save.exits);
        }
    }
}
