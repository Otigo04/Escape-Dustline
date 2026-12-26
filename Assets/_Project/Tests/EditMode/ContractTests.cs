using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Contract raids and the wanted boss of the week.
    public class ContractTests
    {
        PlaceableCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            Contract.Take(null);
            WantedBoss.Take(null, 0);
        }

        [TearDown]
        public void TearDown()
        {
            Contract.Take(null);
            WantedBoss.Take(null, 0);
        }

        // ----- Rules -----

        [Test]
        public void WithoutAContract_NothingChanges()
        {
            Assert.AreEqual(0, Contract.Heat);
            Assert.AreEqual(1f, Contract.EnemyHealth);
            Assert.AreEqual(1f, Contract.Noise);
            Assert.AreEqual(1f, Contract.Healing);
            Assert.AreEqual(1f, Contract.DamageTaken);
            Assert.AreEqual(0f, Contract.TierBonus);
            var clock = new RaidClockSettings();
            Assert.AreSame(clock, Contract.Clock(clock));
            Assert.AreEqual(100, Contract.Xp(100, 0));
        }

        // Day seeds must stay what they were.
        [Test]
        public void WithoutHeat_NoRandomNumberIsDrawn()
        {
            var a = new System.Random(5);
            var b = new System.Random(5);
            Assert.AreEqual(0, Contract.ExtraItems(2, 4, 0, a));
            Assert.AreEqual(b.Next(), a.Next());
        }

        [Test]
        public void EveryRule_DoesWhatItSays()
        {
            Contract.Take(new[] { Contract.Shells });
            Assert.AreEqual(Contract.ShellsHealth, Contract.EnemyHealth);
            Contract.Take(new[] { Contract.Ears });
            Assert.Greater(Contract.Noise, 1f);
            Contract.Take(new[] { Contract.Dry });
            Assert.Less(Contract.Healing, 1f);
            Contract.Take(new[] { Contract.Elite });
            Assert.Greater(Contract.TierBonus, 0f);
            Contract.Take(new[] { Contract.Skin });
            Assert.Greater(Contract.DamageTaken, 1f);
            Contract.Take(new[] { Contract.Storm });
            var clock = new RaidClockSettings { Minutes = 10f };
            Assert.AreEqual(6f, Contract.Clock(clock).Minutes, 0.001f);
            Assert.AreEqual(10f, clock.Minutes);
            foreach (ContractRule rule in Contract.Rules)
                Assert.Greater(rule.Heat, 0, rule.Id);
        }

        [Test]
        public void Rules_AreLimitedByOpenHeat_AndByCount()
        {
            var chosen = new List<string>();
            Assert.IsTrue(Contract.Fits(chosen, Contract.Find(Contract.Shells), 1));
            Assert.IsFalse(Contract.Fits(chosen, Contract.Find(Contract.Elite), 1));
            chosen.Add(Contract.Shells);
            Assert.IsFalse(Contract.Fits(chosen, Contract.Find(Contract.Shells), 5));
            chosen.Add(Contract.Ears);
            chosen.Add(Contract.Dry);
            Assert.IsFalse(Contract.Fits(chosen, Contract.Find(Contract.Elite), 5), "three rules at most");
            Assert.IsFalse(Contract.Fits(new[] { Contract.Elite, Contract.Storm }, Contract.Find(Contract.Skin), 5), "heat 6");
        }

        // Every step up to the highest heat can be chosen.
        [Test]
        public void EveryHeat_CanBeReached()
        {
            var possible = new HashSet<int>();
            for (int mask = 1; mask < 1 << Contract.Rules.Length; mask++)
            {
                var set = new List<string>();
                for (int i = 0; i < Contract.Rules.Length; i++)
                    if ((mask & 1 << i) != 0)
                        set.Add(Contract.Rules[i].Id);
                if (set.Count <= Contract.MaxRules)
                    possible.Add(Contract.HeatOf(set));
            }
            for (int heat = 1; heat <= Contract.MaxHeat; heat++)
                Assert.IsTrue(possible.Contains(heat), heat.ToString());
        }

        [Test]
        public void ExtraItems_AreTenPercentPerHeat_OnAverage()
        {
            var random = new System.Random(3);
            int sum = 0;
            for (int i = 0; i < 20000; i++)
                sum += Contract.ExtraItems(2, 4, 3, random);
            Assert.AreEqual(0.9, sum / 20000.0, 0.02);
        }

        // RangedEnemy resets its hooks in SubsystemRegistration. A hook set in the same step was lost again: until December
        // 2026 the extra health of the night never counted.
        [Test]
        public void HealthHook_IsSetAfterTheReset()
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            var hook = typeof(NightRaid).GetMethod("Hook", flags);
            var when = (RuntimeInitializeOnLoadMethodAttribute)hook.GetCustomAttributes(typeof(RuntimeInitializeOnLoadMethodAttribute), false)[0];
            Assert.AreEqual(RuntimeInitializeLoadType.BeforeSceneLoad, when.loadType);

            var before = Dustline.Enemies.RangedEnemy.HealthScale;
            // the editor remembers the last raid that was played, and one at night counts as well
            RaidTime time = RaidTimeChoice.Current;
            try
            {
                RaidTimeChoice.Current = RaidTime.Day;
                hook.Invoke(null, null);
                Contract.Take(new[] { Contract.Shells });
                Assert.AreEqual(Contract.ShellsHealth, Dustline.Enemies.RangedEnemy.HealthScale(null), 0.001f);
            }
            finally
            {
                RaidTimeChoice.Current = time;
                Dustline.Enemies.RangedEnemy.HealthScale = before;
            }
        }

        // ----- Progress -----

        [Test]
        public void Heat_OpensStepByStep_AndPaysOnce()
        {
            var book = new ContractBook();
            Assert.AreEqual(1, book.Open("harbor"));
            Assert.IsTrue(book.Cleared("harbor", 1));
            Assert.IsFalse(book.Cleared("harbor", 1));
            Assert.AreEqual(2, book.Open("harbor"));
            Assert.AreEqual(1, book.Open("mine"));
            for (int heat = 2; heat <= Contract.MaxHeat; heat++)
                Assert.IsTrue(book.Cleared("harbor", heat));
            Assert.AreEqual(Contract.MaxHeat, book.Open("harbor"));
        }

        // ----- Wanted -----

        [Test]
        public void Wanted_ChangesEveryWeek_AndIsTheSameForEverybody()
        {
            string last = "";
            var seen = new HashSet<string>();
            for (int week = 2900; week < 2980; week++)
            {
                TrophyWall.Hook? pick = WantedBoss.Pick(week, TrophyWall.Hooks, last);
                Assert.AreEqual(pick.Value.Item, WantedBoss.Pick(week, TrophyWall.Hooks, last).Value.Item);
                Assert.AreNotEqual(last, pick.Value.Item);
                last = pick.Value.Item;
                seen.Add(last);
            }
            Assert.AreEqual(TrophyWall.Hooks.Length, seen.Count, "every boss gets a turn");
            Assert.IsNull(WantedBoss.Pick(1, new TrophyWall.Hook[0], ""));
            Assert.AreEqual("a", WantedBoss.Pick(7, new[] { new TrophyWall.Hook("a", "A", "valeria") }, "a").Value.Item);
        }

        [Test]
        public void Wanted_IsABossOnAnOpenMap_AndStaysForTheWeek()
        {
            GameState state = GameState.CreateNew(catalog);
            Assert.IsNull(WantedBoss.Current(state), "not for beginners");
            while (state.Profile.Level < Contract.UnlockLevel)
                state.Profile.AddXp(state.Profile.XpToNext);
            TrophyWall.Hook? wanted = WantedBoss.Current(state);
            Assert.IsNotNull(wanted);
            Assert.IsTrue(RaidMapAccess.CanPlay(state, wanted.Value.Map));
            state.Wanted.paid = true;
            Assert.AreEqual(wanted.Value.Item, WantedBoss.Current(state).Value.Item);
            Assert.IsTrue(state.Wanted.paid);
            state.Wanted.week--;
            Assert.IsNotNull(WantedBoss.Current(state));
            Assert.IsFalse(state.Wanted.paid, "a new week pays again");
        }

        [Test]
        public void EveryWantedBoss_IsFoundByItsName()
        {
            var bosses = new List<string>();
            foreach (var enemy in Resources.FindObjectsOfTypeAll<Dustline.Enemies.EnemyDefinition>())
                bosses.Add(enemy.DisplayName);
#if UNITY_EDITOR
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:EnemyDefinition"))
            {
                var enemy = UnityEditor.AssetDatabase.LoadAssetAtPath<Dustline.Enemies.EnemyDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                foreach (TrophyWall.Hook hook in TrophyWall.Hooks)
                    if (enemy.DisplayName == hook.Boss)
                    {
                        Assert.IsTrue(WantedBoss.Is(enemy, hook), hook.Boss);
                        WantedBoss.Take(hook, 2);
                        Assert.AreEqual(WantedBoss.PlatedHealth, WantedBoss.HealthOf(enemy));
                        WantedBoss.Take(null, 2);
                        Assert.AreEqual(1f, WantedBoss.HealthOf(enemy));
                    }
                bosses.Add(enemy.DisplayName);
            }
#endif
            foreach (TrophyWall.Hook hook in TrophyWall.Hooks)
                CollectionAssert.Contains(bosses, hook.Boss);
        }

        [Test]
        public void WantedTrophy_DropsMoreOften()
        {
            var dropped = new[] { "reaper_sickle" };
            Assert.AreEqual(1f, BossTrophies.Chance("reaper_sickle", new string[0], WantedBoss.TrophyChance));
            Assert.AreEqual(WantedBoss.TrophyChance, BossTrophies.Chance("reaper_sickle", dropped, WantedBoss.TrophyChance));
            Assert.AreEqual(BossTrophies.RepeatChance, BossTrophies.Chance("reaper_sickle", dropped));
        }

        [Test]
        public void Save_KeepsHeatAndWanted_AndOlderFilesHaveNone()
        {
            GameState state = GameState.CreateNew(catalog);
            state.Contracts.Cleared("harbor", 2);
            state.Wanted.week = 2970;
            state.Wanted.trophy = "mungel_mask";
            state.Wanted.paid = true;
            GameState copy = Load(JsonUtility.ToJson(state.ToSaveData()));
            Assert.AreEqual(3, copy.Contracts.Open("harbor"));
            Assert.AreEqual("mungel_mask", copy.Wanted.trophy);
            Assert.IsTrue(copy.Wanted.paid);
            GameState older = Load("{\"version\":1}");
            Assert.AreEqual(1, older.Contracts.Open("harbor"));
            Assert.AreEqual("", older.Wanted.trophy);
        }

        GameState Load(string json)
        {
            ItemCatalog items = ItemCatalog.CreateRuntime();
            GameState state = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), items, catalog);
            Object.DestroyImmediate(items);
            return state;
        }
    }
}
