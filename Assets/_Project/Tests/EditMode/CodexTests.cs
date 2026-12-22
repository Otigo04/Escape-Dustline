using System.Collections.Generic;
using Dustline.Codex;
using Dustline.Economy;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CodexTests
    {
        static ItemDefinition Item(string id, ItemCategory category = ItemCategory.Valuable) =>
            ItemDefinition.CreateRuntime(id, category, Rarity.Common, 10, id);

        static EnemyDefinition Enemy(string assetName, string displayName)
        {
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
            JsonUtility.FromJsonOverwrite($"{{\"displayName\":\"{displayName}\"}}", enemy);
            enemy.name = assetName;
            return enemy;
        }

        static List<ItemDefinition> Valuables(int count)
        {
            var items = new List<ItemDefinition>();
            for (int i = 0; i < count; i++)
                items.Add(Item("v" + i));
            return items;
        }

        static CodexCatalog Catalog(IEnumerable<ItemDefinition> items, params EnemyDefinition[] enemies) => new CodexCatalog(items, enemies);

        [Test]
        public void Found_EntersOnce()
        {
            List<ItemDefinition> items = Valuables(2);
            var names = new List<string>();
            int changes = 0;
            var book = new CodexBook(Catalog(items), new SavedCodex(), changed: () => changes++, newEntry: names.Add);

            Assert.IsTrue(book.Found(items[0]));
            Assert.IsFalse(book.Found(items[0]));
            Assert.IsFalse(book.Found(null));

            Assert.AreEqual(1, changes);
            CollectionAssert.AreEqual(new[] { "v0" }, names);
            Assert.AreEqual(1, book.Count(book.Catalog.Page(CodexCatalog.Valuables)));
        }

        [Test]
        public void Milestones_PayOnceEach_AndTheFullPageGivesTheTitle()
        {
            List<ItemDefinition> items = Valuables(4);
            int coins = 0;
            var titles = new List<string>();
            var book = new CodexBook(Catalog(items), new SavedCodex(), c => coins += c, titles.Add);
            CodexPage page = book.Catalog.Page(CodexCatalog.Valuables);

            Assert.IsFalse(book.Claim(page).Any);
            book.Found(items[0]);
            Assert.AreEqual(1, book.Waiting());
            Assert.AreEqual(50, book.Claim(page).Coins);
            Assert.IsFalse(book.Claim(page).Any);
            Assert.AreEqual(0, book.Waiting());

            for (int i = 1; i < 4; i++)
                book.Found(items[i]);
            CodexReward rest = book.Claim(page);
            Assert.AreEqual(250, rest.Coins);
            Assert.AreEqual(page.Title, rest.Title);
            Assert.IsFalse(book.Claim(page).Any);
            Assert.AreEqual(300, coins);
            CollectionAssert.AreEqual(new[] { page.Title }, titles);
        }

        [Test]
        public void GrowingCatalog_NeverPaysAMilestoneAgain()
        {
            var save = new SavedCodex();
            List<ItemDefinition> items = Valuables(2);
            var before = new CodexBook(Catalog(items), save);
            foreach (ItemDefinition item in items)
                before.Found(item);
            Assert.AreEqual(300, before.Claim(before.Catalog.Page(CodexCatalog.Valuables)).Coins);

            List<ItemDefinition> more = Valuables(8);
            var after = new CodexBook(Catalog(more), save);
            CodexPage page = after.Catalog.Page(CodexCatalog.Valuables);
            Assert.AreEqual(2, after.Count(page));
            Assert.IsTrue(after.Claimed(page, 100));
            for (int i = 2; i < 8; i++)
                after.Found(more[i]);
            Assert.IsFalse(after.Claim(page).Any);
        }

        [Test]
        public void Catalog_LeavesOutQuestItemsAndEmptyPages()
        {
            ItemDefinition quest = Item("letter", ItemCategory.Quest);
            var book = new CodexBook(Catalog(new[] { quest, Item("ammo", ItemCategory.Ammo), Item("part", ItemCategory.Component) }), new SavedCodex());

            Assert.IsFalse(book.Found(quest));
            CollectionAssert.AreEqual(new[] { CodexCatalog.Supplies, CodexCatalog.Materials }, book.Catalog.Pages.ConvertAll(p => p.Id));
        }

        [Test]
        public void Enemies_WithTheSameNameAreOneType()
        {
            EnemyDefinition scavenger = Enemy("Enemy_Ranged", "Scavenger");
            EnemyDefinition tutorial = Enemy("Enemy_Tutorial", "Scavenger");
            var book = new CodexBook(Catalog(null, scavenger), new SavedCodex());

            Assert.IsTrue(book.Defeated(tutorial));
            Assert.IsFalse(book.Defeated(scavenger));
            Assert.AreEqual(1, book.Catalog.Page(CodexCatalog.EnemyPage).Entries.Count);
        }

        [Test]
        public void GameCatalog_ListsItemsAndEnemies()
        {
            CodexCatalog catalog = CodexCatalog.FromGame();

            CodexPage enemies = catalog.Page(CodexCatalog.EnemyPage);
            Assert.IsNotNull(enemies);
            Assert.IsTrue(enemies.Entries.Exists(e => e.Enemy.Rank == EnemyRank.Boss));
            Assert.IsNotNull(catalog.Page(CodexCatalog.Valuables));
            Assert.IsNotNull(catalog.Page(CodexCatalog.Weapons));
        }

        [Test]
        public void Sweep_EntersWhatIsOwned_Quietly()
        {
            List<ItemDefinition> items = Valuables(3);
            var state = new GameState(0, 0);
            state.Storage.Add(items[0], 1);
            state.Backpack.Add(items[1], 1);
            var names = new List<string>();
            CodexBook book = CodexTracker.For(state, Catalog(items), names.Add);

            book.Sweep(state);

            Assert.AreEqual(2, book.Count(book.Catalog.Page(CodexCatalog.Valuables)));
            Assert.IsEmpty(names);
        }

        [Test]
        public void SaveRoundTrip_KeepsEntriesClaimsAndTitle()
        {
            List<ItemDefinition> items = Valuables(1);
            ItemCatalog itemCatalog = ItemCatalog.CreateRuntime(items.ToArray());
            var state = new GameState(0, 0);
            CodexBook book = CodexTracker.For(state, Catalog(items));
            book.Found(items[0]);
            book.Claim(book.Catalog.Page(CodexCatalog.Valuables));
            Assert.AreEqual(300, state.Wallet.Get(Currency.Coins));

            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState copy = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), itemCatalog);

            CollectionAssert.AreEqual(new[] { "v0" }, copy.CodexSave.items);
            CollectionAssert.Contains(copy.CodexSave.claimed, "valuables:100");
            CollectionAssert.Contains(copy.QuestsSave.titles, "Treasure Hunter");
        }

        [Test]
        public void OldFileWithoutTheBlock_StartsEmpty()
        {
            ItemCatalog items = ItemCatalog.CreateRuntime();
            SaveData old = JsonUtility.FromJson<SaveData>("{\"version\":1}");
            Assert.IsEmpty(GameState.FromSaveData(old, items).CodexSave.items);

            old.codex = null;
            Assert.IsEmpty(GameState.FromSaveData(old, items).CodexSave.items);
        }
    }
}
