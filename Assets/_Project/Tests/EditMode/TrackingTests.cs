using Dustline.Loot;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Tracked items: at most three, saved, and gone as soon as there are enough.
    public class TrackingTests
    {
        static readonly ItemDefinition[] Things = new ItemDefinition[5];
        static ItemCatalog catalog;

        [OneTimeSetUp]
        public void Create()
        {
            for (int i = 0; i < Things.Length; i++)
                Things[i] = ItemDefinition.CreateRuntime("Thing " + i, ItemCategory.Material, Rarity.Common, 10, id: "track_thing_" + i);
            catalog = ItemCatalog.CreateRuntime(Things);
        }

        [Test]
        public void ThreeAtMost_AndRoomAgainAfterUntracking()
        {
            var state = new GameState(0, 0);
            for (int i = 0; i < GameState.MaxTracked; i++)
                Assert.AreEqual(TrackResult.Ok, state.Track(Things[i], 2));
            Assert.AreEqual(TrackResult.Full, state.Track(Things[3], 2));
            Assert.AreEqual(TrackResult.Ok, state.Track(Things[0], 5), "a tracked one needs no new place");
            Assert.AreEqual(5, state.Tracked[0].Need);
            state.Track(Things[0], 1);
            Assert.AreEqual(5, state.Tracked[0].Need, "the bigger need stays");

            state.Untrack(Things[1]);
            Assert.IsFalse(state.IsTracked(Things[1]));
            Assert.AreEqual(TrackResult.Ok, state.Track(Things[3], 2));
        }

        [Test]
        public void EnoughOwned_IsNotTracked()
        {
            var state = new GameState(0, 0);
            state.Storage.Add(Things[0], 1);
            state.Backpack.Add(Things[0], 1);
            Assert.AreEqual(TrackResult.Enough, state.Track(Things[0], 2));
            Assert.IsEmpty(state.Tracked);
            Assert.AreEqual(TrackResult.Ok, state.Track(Things[0], 3));
        }

        [Test]
        public void EntryGoes_AsSoonAsThereAreEnough_AndDoesNotComeBack()
        {
            var state = new GameState(0, 0);
            state.Track(Things[0], 2);
            state.Track(Things[1], 2);
            state.Storage.Add(Things[0], 2);
            state.MarkSkillTipSeen(); // any change

            Assert.IsFalse(state.IsTracked(Things[0]));
            Assert.IsTrue(state.IsTracked(Things[1]));
            state.Storage.Remove(Things[0], 2);
            state.MarkSkillTipSeen();
            Assert.IsFalse(state.IsTracked(Things[0]), "it was spent on what it was for");
        }

        [Test]
        public void SaveAndLoad_KeepsThem()
        {
            var state = new GameState(0, 0);
            state.Track(Things[0], 2);
            state.Track(Things[2], 4);
            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), catalog);

            Assert.AreEqual(2, loaded.Tracked.Count);
            Assert.AreSame(Things[2], loaded.Tracked[1].Item);
            Assert.AreEqual(4, loaded.Tracked[1].Need);
        }

        [Test]
        public void OldAndBrokenFiles_Load()
        {
            SaveData old = new GameState(0, 0).ToSaveData();
            old.tracked = null;
            Assert.IsEmpty(GameState.FromSaveData(old, catalog).Tracked);

            SaveData odd = new GameState(0, 0).ToSaveData();
            odd.tracked.Add(null);
            odd.tracked.Add(new SavedTracked { itemId = "no_such_item", need = 2 });
            odd.tracked.Add(new SavedTracked { itemId = Things[0].Id, need = 0 });
            odd.tracked.Add(new SavedTracked { itemId = Things[1].Id, need = 1 });
            odd.tracked.Add(new SavedTracked { itemId = Things[1].Id, need = 1 });
            Assert.AreEqual(1, GameState.FromSaveData(odd, catalog).Tracked.Count);
        }

        [Test]
        public void RaidCount_IsStorageAndTheBagsOfTheRaid()
        {
            var state = new GameState(0, 0);
            state.Storage.Add(Things[0], 1);
            state.Backpack.Add(Things[0], 5); // the raid has its own copy
            var bag = new GridInventory(4, 3);
            var safe = new GridInventory(2, 2);
            bag.Add(Things[0], 2);
            safe.Add(Things[0], 1);
            Assert.AreEqual(4, TrackedList.Have(state, bag, safe, Things[0]));
            Assert.AreEqual(1, TrackedList.Have(state, null, null, Things[0]));
        }
    }
}
