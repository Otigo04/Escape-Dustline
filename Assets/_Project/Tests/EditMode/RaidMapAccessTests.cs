using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Orders;
using Dustline.Profile;
using Dustline.Quests;
using Dustline.Raid;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Which maps are open for whom, and where they lie on the world map.
    public class RaidMapAccessTests
    {
        static RaidMap Playable(int level, string quest = null) =>
            new RaidMap { Id = "x", Name = "X", Scene = "Raid_X", UnlockLevel = level, UnlockQuest = quest };

        static GameState AtLevel(int level)
        {
            var state = new GameState(0, 0);
            int xp = 0;
            for (int l = 1; l < level; l++)
                xp += PlayerProfile.XpForLevel(l);
            state.Profile.AddXp(xp);
            Assert.AreEqual(level, state.Profile.Level);
            return state;
        }

        [Test]
        public void Level_OpensTheMap()
        {
            RaidMapStatus status = RaidMapAccess.Of(Playable(10), 9);
            Assert.AreEqual(RaidMapLock.Level, status.Lock);
            Assert.AreEqual("Level 10", status.Short);
            Assert.AreEqual("Unlocks at level 10. You are level 9.", status.Text);
            Assert.IsTrue(RaidMapAccess.Of(Playable(10), 10).Open);
        }

        [Test]
        public void LateMaps_NeedTheQuestToo()
        {
            RaidMap map = Playable(22, "Q-1");
            Assert.AreEqual(RaidMapLock.Level, RaidMapAccess.Of(map, 21, id => true).Lock);
            RaidMapStatus status = RaidMapAccess.Of(map, 22, id => false, null, id => "The Foreman");
            Assert.AreEqual(RaidMapLock.Quest, status.Lock);
            StringAssert.Contains("\"The Foreman\"", status.Text);
            Assert.AreEqual(RaidMapLock.Quest, RaidMapAccess.Of(map, 50).Lock, "nobody to ask counts as not done");
            Assert.IsTrue(RaidMapAccess.Of(map, 22, id => id == "Q-1").Open);
        }

        [Test]
        public void KeptOpen_BeatsTheLevel_ButNotAMissingScene()
        {
            Assert.IsTrue(RaidMapAccess.Of(Playable(10), 1, null, id => id == "x").Open);
            var announced = new RaidMap { Id = "x", Name = "X", UnlockLevel = 1 };
            Assert.AreEqual(RaidMapLock.ComingSoon, RaidMapAccess.Of(announced, 50, id => true, id => true).Lock);
        }

        [Test]
        public void NewPlayer_StartsInValeria_AndOpensMapAfterMap()
        {
            GameState state = AtLevel(1);
            CollectionAssert.AreEqual(new[] { "valeria" }, RaidMaps.All.Where(m => RaidMapAccess.Of(state, m).Open).Select(m => m.Id).ToArray());
            Assert.AreEqual("valeria", RaidMapAccess.Best(state).Id);
            Assert.AreEqual("suburbs", RaidMapAccess.Best(AtLevel(4)).Id);
            Assert.AreEqual("suburbs", RaidMapAccess.Best(AtLevel(6)).Id);
            Assert.AreEqual("fields", RaidMapAccess.Best(AtLevel(7)).Id);
            Assert.AreEqual("industrial", RaidMapAccess.Best(AtLevel(10)).Id);
            Assert.AreEqual("depot", RaidMapAccess.Best(AtLevel(12)).Id);
            Assert.AreEqual("depot", RaidMapAccess.Best(AtLevel(13)).Id);
            Assert.AreEqual("quarry", RaidMapAccess.Best(AtLevel(14)).Id);
            Assert.AreEqual("harbor", RaidMapAccess.Best(AtLevel(15)).Id);
            Assert.AreEqual("harbor", RaidMapAccess.Best(AtLevel(16)).Id);
            Assert.AreEqual("oldtown", RaidMapAccess.Best(AtLevel(17)).Id);
            Assert.AreEqual("forest", RaidMapAccess.Best(AtLevel(18)).Id);
            Assert.AreEqual("mine", RaidMapAccess.Best(AtLevel(20)).Id);
            Assert.AreEqual("mine", RaidMapAccess.Best(AtLevel(50)).Id, "announced maps never count");
        }

        [Test]
        public void Deploy_NeedsAWeaponAndAnOpenMap()
        {
            GameState state = AtLevel(4);
            Assert.IsFalse(RaidDeploy.Allowed(state, RaidMaps.Get("suburbs")), "no weapon");
            var gun = ScriptableObject.CreateInstance<WeaponDefinition>();
            ItemDefinition pistol = ItemDefinition.CreateRuntime("Pistol", ItemCategory.Equipment, Rarity.Common, 1, id: "test_pistol",
                equipSlot: EquipSlot.Weapon, weapon: gun);
            state.Equipment.Set(EquipSlot.Weapon, pistol);
            Assert.IsTrue(RaidDeploy.Allowed(state, RaidMaps.Get("suburbs")));
            Assert.IsFalse(RaidDeploy.Allowed(state, RaidMaps.Get("industrial")), "level 10");
            foreach (RaidMap map in RaidMaps.All.Where(m => !m.Available))
                Assert.IsFalse(RaidDeploy.Allowed(state, map), map.Id);
            Object.DestroyImmediate(pistol);
            Object.DestroyImmediate(gun);
        }

        [Test]
        public void OldSave_WithRaids_KeepsTheOldMaps()
        {
            SaveData old = SaveData.CreateEmpty();
            old.stats.raids = 3;
            GameState state = GameState.FromSaveData(old, null);
            CollectionAssert.AreEqual(new[] { "valeria", "suburbs", "industrial" }, state.UnlockedMaps);
            Assert.IsTrue(RaidMapAccess.CanPlay(state, "industrial"));
            Assert.IsFalse(RaidMapAccess.CanPlay(state, "fields"), "Harvest Fields came later and follows its level");

            GameState again = GameState.FromSaveData(state.ToSaveData(), null);
            Assert.IsTrue(RaidMapAccess.CanPlay(again, "industrial"), "still there after the next save");
        }

        [Test]
        public void OldSave_WithoutRaids_AndNewSaves_FollowTheLevels()
        {
            Assert.IsEmpty(GameState.FromSaveData(SaveData.CreateEmpty(), null).UnlockedMaps);

            SaveData data = new GameState(0, 0).ToSaveData();
            Assert.AreEqual(GameState.MapsVersion, data.mapsVersion);
            data.stats.raids = 30;
            GameState state = GameState.FromSaveData(data, null);
            Assert.IsEmpty(state.UnlockedMaps);
            Assert.IsFalse(RaidMapAccess.CanPlay(state, "suburbs"));
        }

        [Test]
        public void DailyOrders_AskOnlyForMapsThePlayerCanEnter()
        {
            var order = new OrderDef { id = "t" };
            order.needs = new List<string> { "map:suburbs" };
            Assert.IsFalse(DailyOrders.For(AtLevel(3), DailyOrders.Pack).NeedsMet(order));
            Assert.IsTrue(DailyOrders.For(AtLevel(4), DailyOrders.Pack).NeedsMet(order));
            order.needs[0] = "map:mine";
            Assert.IsFalse(DailyOrders.For(AtLevel(19), DailyOrders.Pack).NeedsMet(order));
            Assert.IsTrue(DailyOrders.For(AtLevel(20), DailyOrders.Pack).NeedsMet(order));
        }

        [Test]
        public void Maps_UnlockInOrder_MostOfThemByLevel20()
        {
            Assert.AreEqual(1, RaidMaps.All[0].UnlockLevel);
            for (int i = 1; i < RaidMaps.All.Length; i++)
                Assert.Greater(RaidMaps.All[i].UnlockLevel, RaidMaps.All[i - 1].UnlockLevel, RaidMaps.All[i].Id);
            Assert.GreaterOrEqual(RaidMaps.All.Count(m => m.UnlockLevel <= 20), RaidMaps.All.Length * 3 / 4);
            Assert.LessOrEqual(RaidMaps.All.Max(m => m.UnlockLevel), PlayerProfile.MaxLevel);
            Assert.AreEqual(RaidMaps.All.Length, RaidMaps.All.Select(m => m.Id).Distinct().Count());
        }

        [Test]
        public void Maps_HaveTextsAndRealQuests()
        {
            foreach (RaidMap map in RaidMaps.All)
            {
                foreach (string text in new[] { map.Name, map.Short, map.Tagline, map.Description, map.Enemies, map.Loot, map.Boss })
                    Assert.IsNotEmpty(text ?? "", map.Id);
                Assert.LessOrEqual(map.Short.Length, 14, map.Id);
                if (!string.IsNullOrEmpty(map.UnlockQuest))
                    Assert.IsNotNull(QuestRuntime.Pack.Find(map.UnlockQuest), map.UnlockQuest);
            }
        }

        // The signposts stand above their pin and grow with the map. The room of the window on a 21:9, 19.5:9 and 16:9 phone
        // and on a 4:3 and a nearly square tablet.
        [TestCase(1760f, 760f)]
        [TestCase(1700f, 783f)]
        [TestCase(1588f, 882f)]
        [TestCase(1366f, 1020f)]
        [TestCase(1290f, 1080f)]
        public void Signposts_NeverOverlap(float roomWidth, float roomHeight)
        {
            WorldMapLayout.Sizes fit = WorldMapLayout.Fit(new Vector2(roomWidth, roomHeight));
            float width = fit.MapWidth, height = fit.MapHeight, scale = fit.Sign;
            Assert.LessOrEqual(height, roomHeight + 0.5f);
            float w = WorldMapLayout.SignWidth * scale, h = WorldMapLayout.SignHeight * scale, cw = WorldMapLayout.CampWidth * scale, ch = WorldMapLayout.CampHeight * scale;
            Rect[] signs = RaidMaps.All.Select(m => new Rect(m.Pin.x * width - w * 0.5f, m.Pin.y * height - h, w, h)).ToArray();
            var camp = new Rect(RaidMaps.CampPin.x * width - cw * 0.5f, RaidMaps.CampPin.y * height - WorldMapLayout.CampLift - ch, cw, ch);
            // the map stands on the lower edge, the heading hangs from the upper one
            var heading = new Rect(24f, 4f - (roomHeight - height), 360f, 96f);
            Assert.LessOrEqual(WorldMapLayout.PinsEnd * width + fit.Panel, roomWidth + 1f, "the panel covers signposts");
            for (int i = 0; i < signs.Length; i++)
            {
                string id = RaidMaps.All[i].Id;
                Assert.IsTrue(signs[i].xMin >= 0f && signs[i].yMin >= 0f && signs[i].yMax <= height, id + " leaves the map");
                Assert.LessOrEqual(signs[i].xMax, 0.655f * width + 1f, id + " lies under the panel");
                Assert.IsFalse(signs[i].Overlaps(camp), id + " covers the camp");
                Assert.IsFalse(signs[i].Overlaps(heading), id + " covers the heading");
                for (int k = i + 1; k < signs.Length; k++)
                    Assert.IsFalse(signs[i].Overlaps(signs[k]), $"{id} covers {RaidMaps.All[k].Id}");
            }
        }
    }
}
