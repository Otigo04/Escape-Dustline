using System.Collections.Generic;
using System.Linq;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The storage grows downwards. Saves up to 0.7.0 have it six cells high and wide: their things are packed anew, none is lost.
    public class StorageShapeTests
    {
        static ItemCatalog Items() => Resources.Load<ItemCatalog>("ItemCatalog");

        // keys go to the key ring when a save is loaded
        static List<ItemDefinition> Things() => Items().Items.Where(i => i != null && i.Category != ItemCategory.Quest && i.Category != ItemCategory.Key).ToList();

        static Dictionary<string, int> Count(IEnumerable<(string id, int count)> all)
        {
            var sum = new Dictionary<string, int>();
            foreach ((string id, int count) in all)
                sum[id] = (sum.TryGetValue(id, out int n) ? n : 0) + count;
            return sum;
        }

        // A storage of the old shape, as full as it gets.
        static SaveData Old(int seed, int columns)
        {
            var random = new System.Random(seed);
            var grid = new GridInventory(columns, 6);
            List<ItemDefinition> things = Things();
            for (int miss = 0; miss < 80;)
            {
                ItemDefinition item = things[random.Next(things.Count)];
                if (grid.Add(item, 1 + random.Next(item.MaxStack)) > 0)
                    miss++;
            }
            SaveData data = SaveData.CreateEmpty();
            foreach (GridInventory.Entry e in grid.Entries)
                data.stash.Add(new SavedCell { itemId = e.Item.Id, count = e.Count, x = e.X, y = e.Y, rotated = e.Rotated });
            return data;
        }

        [Test]
        public void AFullOldStorage_LosesNothing()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                SaveData data = Old(seed, 24);
                Dictionary<string, int> before = Count(data.stash.Select(c => (c.itemId, c.count)));
                var problems = new List<string>();
                GameState state = GameState.FromSaveData(data, Items(), problems: problems);

                CollectionAssert.AreEquivalent(before, Count(state.Storage.Entries.Select(e => (e.Item.Id, e.Count))), "seed " + seed);
                Assert.AreEqual(GameState.StorageColumns, state.Storage.Width);
                Assert.LessOrEqual(state.Storage.Height, GameState.StorageRows + 3, "far more rows than bought, seed " + seed);

                // the second time every place is kept, those in spare rows too
                SaveData again = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData()));
                GameState loaded = GameState.FromSaveData(again, Items());
                CollectionAssert.AreEqual(state.Storage.Entries.Select(e => (e.Item.Id, e.Count, e.X, e.Y, e.Rotated)),
                    loaded.Storage.Entries.Select(e => (e.Item.Id, e.Count, e.X, e.Y, e.Rotated)), "seed " + seed);
            }
        }

        [Test]
        public void AnOldCase_KeepsItsContent()
        {
            SaveData data = SaveData.CreateEmpty();
            ItemDefinition scrap = Things().First(i => i.Id == "scrap");
            var box = new SavedCase { id = StorageCases.JunkId, level = 1, cells = new List<SavedCell>() };
            for (int i = 0; i < 48; i++)
                box.cells.Add(new SavedCell { itemId = scrap.Id, count = scrap.MaxStack, x = i / 6, y = i % 6 });
            data.cases = new List<SavedCase> { box };

            GameState state = GameState.FromSaveData(data, Items());
            StorageCase junk = state.Case(StorageCases.JunkId);
            Assert.AreEqual(48 * scrap.MaxStack, junk.Grid.CountOf(scrap));
            Assert.AreEqual(48, junk.Grid.Capacity);
        }

        [Test]
        public void ABrokenFile_DoesNotGrowForEver()
        {
            SaveData data = SaveData.CreateEmpty();
            data.stash.Add(new SavedCell { itemId = "scrap", count = 200000 });
            Assert.LessOrEqual(GameState.FromSaveData(data, Items()).Storage.Height, GameState.StorageRows + 41);
            data.storageColumns = GameState.StorageColumns;
            data.stash[0].count = 1;
            data.stash[0].y = int.MaxValue - 5;
            Assert.LessOrEqual(GameState.FromSaveData(data, Items()).Storage.Height, GameState.StorageRows + 40);
        }

        // Every size of every kind of thing has a place, also in the smallest case.
        [Test]
        public void EveryThing_FitsIntoItsPlace()
        {
            var state = new GameState(0, 0);
            foreach (ItemDefinition item in Things())
            {
                Assert.IsTrue(state.Storage.CanFit(item, 1), item.Id);
                foreach (StorageCaseDefinition box in StorageCases.All)
                    if (box.Accepts(item))
                        Assert.IsTrue(new GridInventory(StorageCases.Columns, box.Levels[0].Rows).CanFit(item, 1), box.Id + " " + item.Id);
            }
        }
    }
}
