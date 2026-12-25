using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Core;
using Dustline.Economy;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What the camp remembers: the trophy wall and the place the end of the main story leaves behind. And the rare buzz.
    public class CampMemoriesTests
    {
        static readonly string[] Ends = { "FLAG_END_QM", "FLAG_END_WD", "FLAG_END_AD", "FLAG_END_SD" };

        PlaceableCatalog catalog;
        GameObject root;

        [SetUp]
        public void SetUp() => catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");

        [TearDown]
        public void TearDown()
        {
            if (root != null)
                Object.DestroyImmediate(root);
        }

        GameState Load(SaveData data)
        {
            ItemCatalog items = ItemCatalog.CreateRuntime();
            GameState state = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data)), items, catalog);
            Object.DestroyImmediate(items);
            return state;
        }

        List<Rect> DefaultCamp()
        {
            BaseLayout layout = catalog.CreateStartLayout();
            foreach (BuildingDefinition b in catalog.Buildings)
            {
                layout.AddOwned(b.Id, 1);
                Assert.AreEqual(PlacementResult.Ok, layout.TryPlace(b.Id, b.DefaultX, b.DefaultZ, b.DefaultRotation, out _), b.Id);
            }
            return CampRoom.Taken(layout);
        }

        // ----- Trophy wall -----

        [Test]
        public void EveryBossTrophy_HasAHook_OnARealMap()
        {
            var hooks = new List<string>();
            foreach (TrophyWall.Hook hook in TrophyWall.Hooks)
            {
                hooks.Add(hook.Item);
                RaidMap map = RaidMaps.Get(hook.Map);
                Assert.AreEqual(hook.Map, map.Id);
                StringAssert.Contains(hook.Boss, map.Boss, hook.Item);
            }
            var trophies = new List<string>();
            foreach ((string _, string trophy) in EconomyContent.Trophies)
                trophies.Add(trophy);
            CollectionAssert.AreEquivalent(trophies, hooks);
        }

        [Test]
        public void Model_HasTrophyAndOutline_ForEveryHook()
        {
            Transform wall = null;
            foreach (Transform t in Resources.Load<GameObject>(CampDressing.Resource).transform)
                if (t.name == "Piece_" + TrophyWall.Piece)
                    wall = t;
            Assert.IsNotNull(wall);
            foreach (TrophyWall.Hook hook in TrophyWall.Hooks)
            {
                Assert.IsNotNull(wall.Find(TrophyWall.Full + hook.Item), hook.Item);
                Assert.IsNotNull(wall.Find(TrophyWall.Empty + hook.Item), hook.Item);
            }
        }

        [Test]
        public void AHook_ShowsTheTrophyOrTheOutline_NeverBoth()
        {
            var home = new[] { "reaper_sickle" };
            Assert.IsTrue(TrophyWall.Shows("Trophy_reaper_sickle", home));
            Assert.IsFalse(TrophyWall.Shows("Empty_reaper_sickle", home));
            Assert.IsFalse(TrophyWall.Shows("Trophy_foreman_key", home));
            Assert.IsTrue(TrophyWall.Shows("Empty_foreman_key", home));
            Assert.IsTrue(TrophyWall.Shows("Deco_Detail", home));
            Assert.IsTrue(TrophyWall.Shows("Empty_foreman_key", null));
        }

        [Test]
        public void ATrophy_CountsOnce_AndIsAnnouncedOnce()
        {
            GameState state = GameState.CreateNew(catalog);
            state.BringTrophyHome("reaper_sickle");
            state.BringTrophyHome("reaper_sickle");
            state.BringTrophyHome("rivet_cannon");
            CollectionAssert.AreEqual(new[] { "reaper_sickle" }, state.TrophiesHome);
            CollectionAssert.AreEqual(new[] { "reaper_sickle" }, state.TakeNewTrophies());
            Assert.IsEmpty(state.TakeNewTrophies());
        }

        // Dropped in a raid that was lost: not on the wall. An older file does not know the difference.
        [Test]
        public void Save_KeepsTheWall_AndOlderFilesHangUpWhatDropped()
        {
            GameState state = GameState.CreateNew(catalog);
            state.MarkTrophyDropped("foreman_key");
            state.BringTrophyHome("reaper_sickle");
            SaveData data = state.ToSaveData();
            CollectionAssert.AreEqual(new[] { "reaper_sickle" }, Load(data).TrophiesHome);

            data.trophyWall = false;
            data.trophiesHome.Clear();
            GameState older = Load(data);
            CollectionAssert.AreEqual(new[] { "foreman_key" }, older.TrophiesHome);
            Assert.IsEmpty(older.TakeNewTrophies());
        }

        // ----- The end of the story -----

        [Test]
        public void EachEnding_BringsExactlyItsPlace_IntoTheDefaultCamp()
        {
            List<Rect> taken = DefaultCamp();
            var seen = new HashSet<string>();
            foreach (string flag in Ends)
            {
                var plan = new CampDressingPlan(new CampQuarterPlaces(), new[] { flag });
                plan.Apply(taken);
                int story = 0;
                foreach (CampDressingPlan.Entry e in plan.Entries)
                {
                    Assert.AreEqual(e.Piece.Flag == null || e.Piece.Flag == flag, e.Visible, e.Piece.Model);
                    if (e.Piece.Flag == null || !e.Visible)
                        continue;
                    story++;
                    seen.Add(e.Piece.Model);
                    Assert.AreEqual(Vector2Int.zero, e.Shift, e.Piece.Model);
                }
                Assert.AreEqual(1, story, flag);
            }
            Assert.AreEqual(4, seen.Count);
        }

        [Test]
        public void StoryPlaces_DoNotNarrowWhereAQuarterCanGo()
        {
            Rect extent = CampQuarterPlaces.ExtentOf(CampQuarters.Of(QuarterId.Market), Vector2Int.zero);
            Assert.Less(extent.yMax, 5f);
            // the edge the washing line has set before there was a trophy wall
            Assert.LessOrEqual(extent.xMax, 5.0601f);
        }

        [Test]
        public void Dressing_ShowsWhatIsRemembered()
        {
            root = new GameObject("Dressing");
            var dressing = new CampDressing(root.transform, Resources.Load<GameObject>(CampDressing.Resource), new CampQuarterPlaces());
            dressing.Apply(new List<Rect>());
            Assert.IsTrue(dressing.Plan.IsVisible(QuarterId.Market, TrophyWall.Piece));
            Assert.IsFalse(dressing.Plan.IsVisible(QuarterId.Market, "Watchtower"));
            dressing.Remember(new[] { "FLAG_END_AD" }, new[] { "warlord_crown" });
            dressing.Apply(new List<Rect>());
            Assert.IsTrue(dressing.Plan.IsVisible(QuarterId.Market, "Watchtower"));
            Assert.LessOrEqual(dressing.RendererCount, 24);
        }

        // ----- Vibration -----

        [Test]
        public void Haptics_AreRare_AndCanBeSwitchedOff()
        {
            Assert.IsFalse(Haptics.IsHeavy(29f, 100f));
            Assert.IsTrue(Haptics.IsHeavy(31f, 100f));
            Assert.IsTrue(Haptics.Allowed(Haptics.Moment.HeavyHit, 30f, 0f, true));
            Assert.IsFalse(Haptics.Allowed(Haptics.Moment.HeavyHit, 20f, 0f, true));
            Assert.IsFalse(Haptics.Allowed(Haptics.Moment.BossDown, 20f, 0f, true));
            Assert.IsTrue(Haptics.Allowed(Haptics.Moment.Death, 20f, 0f, true));
            Assert.IsFalse(Haptics.Allowed(Haptics.Moment.Death, 100f, 0f, false));
            foreach (Haptics.Moment moment in System.Enum.GetValues(typeof(Haptics.Moment)))
            {
                (int ms, int strength) = Haptics.Shape(moment);
                Assert.LessOrEqual(ms, 50);
                Assert.LessOrEqual(strength, 100);
            }
        }
    }
}
