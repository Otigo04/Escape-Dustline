using System;
using System.IO;
using Dustline.BaseBuilding;
using Dustline.Loot;
using Dustline.Online;
using Dustline.Profile;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class VisitSessionTests
    {
        ItemCatalog items;
        PlaceableCatalog placeables;
        CosmeticCatalog cosmetics;
        string directory;

        [SetUp]
        public void SetUp()
        {
            items = Resources.Load<ItemCatalog>("ItemCatalog");
            placeables = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            cosmetics = Resources.Load<CosmeticCatalog>("CosmeticCatalog");
            directory = Path.Combine(Path.GetTempPath(), "dustline-visit-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            VisitSession.Exit();
            GameSession.Reset();
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        GameState Own(int coins, out SaveService service)
        {
            GameState own = GameState.CreateNew(placeables, items, cosmetics);
            own.Wallet.Add(Dustline.Economy.Currency.Coins, coins - own.Wallet.Coins);
            own.Profile.Rename("Ann");
            service = new SaveService(directory);
            GameSession.Use(own, service);
            Assert.IsTrue(GameSession.SaveNow());
            return own;
        }

        // the camp of somebody else, as the server sends it: only what may be seen
        BaseOut Theirs(string id = "small_tent", int storageLevel = 3)
        {
            GameState other = GameState.CreateNew(placeables, items, cosmetics);
            SaveData full = other.ToSaveData();
            var seen = new SaveData { version = 1, placed = full.placed, quarters = full.quarters };
            seen.buildings.Add(new SavedBuilding { id = "storage", level = storageLevel });
            seen.placed.Add(new PlacedObject { uid = 900, definitionId = "from_the_future", x = 3, z = 3 });
            seen.appearance = new Appearance { hat = "hat_cowboy", skinTone = 2 };
            return new BaseOut { userId = "u2", name = "Bob", code = "#BBBBBB", level = 7, updatedAt = 1000, json = JsonUtility.ToJson(seen) };
        }

        [Test]
        public void NothingOfTheVisit_IsSaved()
        {
            GameState own = Own(500, out SaveService service);
            string before = File.ReadAllText(Path.Combine(directory, SaveService.FileName));
            int written = 0;
            Action<SaveData> count = _ => written++;
            GameSession.Written += count;
            try
            {
                Assert.IsTrue(VisitSession.Enter(Theirs(), items, placeables, cosmetics));
                Assert.IsTrue(VisitSession.Active);
                Assert.AreNotSame(own, GameSession.Current);
                Assert.IsFalse(GameSession.CanSave);

                GameSession.Current.Wallet.Add(Dustline.Economy.Currency.Coins, 9999);
                GameSession.Current.Profile.Rename("Somebody");
                Assert.IsFalse(GameSession.SaveNow());
                GameSession.Flush();
                Assert.AreEqual(0, written);
                Assert.AreEqual(before, File.ReadAllText(Path.Combine(directory, SaveService.FileName)));

                VisitSession.Exit();
                Assert.IsFalse(VisitSession.Active);
                Assert.IsFalse(GameSession.IsLoaded);
                SaveData saved = service.Load(out _);
                Assert.AreEqual(500, saved.coins);
                Assert.AreEqual("Ann", saved.playerName);
            }
            finally
            {
                GameSession.Written -= count;
            }
        }

        [Test]
        public void OpenChanges_AreWrittenBeforeTheVisit()
        {
            GameState own = Own(500, out SaveService service);
            own.Wallet.Add(Dustline.Economy.Currency.Coins, 20);
            GameSession.MarkDirty();
            Assert.IsTrue(VisitSession.Enter(Theirs(), items, placeables, cosmetics));
            Assert.AreEqual(520, service.Load(out _).coins);
        }

        [Test]
        public void TheirCamp_AndTheirLooks_ButTheVisitorStaysThemselves()
        {
            Own(500, out _);
            string ownHat = GameSession.Current.Wardrobe.Look.hat;
            Assert.IsTrue(VisitSession.Enter(Theirs(), items, placeables, cosmetics));
            Assert.AreEqual(3, GameSession.Current.Buildings.Level("storage"));
            Assert.AreEqual("hat_cowboy", VisitSession.HostState.Wardrobe.Look.hat);
            Assert.AreEqual(ownHat, GameSession.Current.Wardrobe.Look.hat);
            // a building this version does not know is left out
            foreach (PlacedObject placed in GameSession.Current.Layout.Objects)
                Assert.AreNotEqual("from_the_future", placed.definitionId);
        }

        [Test]
        public void BrokenAnswer_KeepsThePlayerAtHome()
        {
            GameState own = Own(500, out _);
            foreach (BaseOut bad in new[] { null, new BaseOut(), new BaseOut { json = "{nonsense" } })
            {
                Assert.IsFalse(VisitSession.Enter(bad, items, placeables, cosmetics));
                Assert.IsFalse(VisitSession.Active);
                Assert.AreSame(own, GameSession.Current);
            }
        }
    }
}
