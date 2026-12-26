using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class GridInventoryTests
    {
        static ItemDefinition Item(string name, int w = 1, int h = 1, int stack = 1, ItemCategory category = ItemCategory.Material,
            AmmoType ammo = AmmoType.None) =>
            ItemDefinition.CreateRuntime(name, category, Rarity.Common, stack, id: name, size: new Vector2Int(w, h), ammoType: ammo);

        // What does not fit whole is not begun.
        [Test]
        public void Pack_TakesAllOrNothing()
        {
            var grid = new GridInventory(5, 2);
            var stacks = new List<ItemStack> { new ItemStack(Item("Case", 2, 2), 1), new ItemStack(Item("Pole", 5, 1), 1) };
            Assert.IsFalse(grid.Pack(new List<ItemStack>(stacks)), "nine cells, but never both");
            Assert.AreEqual(0, grid.UsedCells, "empty again");
            grid.Resize(5, 3);
            Assert.IsTrue(grid.Pack(stacks));
            Assert.AreEqual(9, grid.UsedCells);
        }

        [Test]
        public void Split_PutsAPartOnItsOwnPlace()
        {
            var grid = new GridInventory(2, 1);
            ItemDefinition ammo = Item("ammo", stack: 60);
            grid.Add(ammo, 40);

            GridInventory.Entry part = grid.Split(grid.Entries[0], 15);

            Assert.IsNotNull(part);
            Assert.AreEqual(15, part.Count);
            Assert.AreEqual(25, grid.Entries[0].Count);
            Assert.AreEqual(40, grid.CountOf(ammo));
            Assert.IsNull(grid.Split(part, 5), "no free cell is left");
            Assert.AreEqual(15, part.Count);
        }

        [TestCase(0)]
        [TestCase(-3)]
        [TestCase(40)]
        [TestCase(99)]
        public void Split_NothingOrEverything_ChangesNothing(int count)
        {
            var grid = new GridInventory(4, 1);
            ItemDefinition ammo = Item("ammo", stack: 60);
            grid.Add(ammo, 40);

            Assert.IsNull(grid.Split(grid.Entries[0], count));
            Assert.AreEqual(1, grid.UsedSlots);
            Assert.AreEqual(40, grid.CountOf(ammo));
        }

        [Test]
        public void MoveTo_PartOfAStack_LeavesTheRest()
        {
            var bag = new GridInventory(3, 1);
            var box = new GridInventory(1, 1);
            ItemDefinition ammo = Item("ammo", stack: 60);
            bag.Add(ammo, 40);
            box.Add(ammo, 50);
            GridInventory.Entry entry = bag.Entries[0];

            Assert.AreEqual(7, bag.MoveTo(entry, box, 7));
            Assert.AreEqual(33, entry.Count);
            Assert.AreEqual(3, bag.MoveTo(entry, box, 20), "only three more fit on the stack");
            Assert.AreEqual(30, entry.Count);
            Assert.AreEqual(60, box.CountOf(ammo));
        }

        [Test]
        public void Sort_BigThingsFirst_MergesStacks_AndKeepsWear()
        {
            var bag = new GridInventory(5, 4);
            ItemDefinition ammo = Item("ammo", stack: 60), vest = Item("vest", 2, 2), knife = Item("knife");
            bag.Place(ammo, 20, 0, 0, false);
            bag.Place(ammo, 30, 4, 3, false);
            bag.Place(knife, 1, 2, 2, false).Wear = 0.4f;
            bag.Place(vest, 1, 3, 0, false);

            Assert.IsTrue(bag.Sort());

            Assert.AreSame(vest, bag.EntryAt(0, 0).Item);
            Assert.AreEqual(3, bag.UsedSlots);
            Assert.AreEqual(50, bag.CountOf(ammo));
            Assert.AreEqual(0.4f, bag.Find(i => i == knife).Wear, 1e-5f);
        }

        [Test]
        public void Sort_LeavesACrateAloneThatIsNotSearchedYet()
        {
            var box = new GridInventory(3, 1);
            box.Place(Item("knife"), 1, 2, 0, false, hidden: true);

            Assert.IsFalse(box.Sort());
            Assert.IsTrue(box.EntryAt(2, 0).Hidden);
        }

        [Test]
        public void Items_TakeTheirCells_AndCannotOverlap()
        {
            var grid = new GridInventory(4, 3);
            var vest = Item("vest", 2, 2);
            Assert.IsNotNull(grid.Place(vest, 1, 0, 0, false));
            Assert.IsNull(grid.Place(vest, 1, 1, 1, false), "overlaps");
            Assert.IsNull(grid.Place(vest, 1, 3, 0, false), "leaves the grid");
            Assert.AreEqual(4, grid.UsedCells);
            Assert.AreSame(vest, grid.EntryAt(1, 1).Item);
            Assert.IsNull(grid.EntryAt(2, 0));
        }

        [Test]
        public void Add_TurnsAnItem_IfItOnlyFitsThatWay()
        {
            var grid = new GridInventory(2, 4);
            var rifle = Item("rifle", 4, 2);
            Assert.AreEqual(0, grid.Add(rifle, 1));
            Assert.IsTrue(grid.Entries[0].Rotated);
            Assert.AreEqual(2, grid.Entries[0].Width);
        }

        [Test]
        public void Add_FillsStacksFirst_AndReturnsTheRest()
        {
            var grid = new GridInventory(2, 1);
            var scrap = Item("scrap", stack: 10);
            grid.Add(scrap, 7);
            Assert.AreEqual(3, grid.Add(scrap, 16));
            Assert.AreEqual(20, grid.CountOf(scrap));
            Assert.IsFalse(grid.CanFit(scrap, 1));
        }

        [Test]
        public void MoveToCell_MovesBetweenGrids_SoTheItemCoversTheClickedCell()
        {
            var bag = new GridInventory(5, 3);
            var box = new GridInventory(6, 6);
            var pistol = Item("pistol", 2, 1);
            box.Add(pistol, 1);

            Assert.IsTrue(box.MoveToCell(box.Entries[0], bag, 4, 2), "the last cell");
            Assert.AreEqual(0, box.UsedSlots);
            Assert.AreSame(pistol, bag.EntryAt(4, 2).Item);
        }

        [Test]
        public void MoveToCell_MergesEqualStacks()
        {
            var grid = new GridInventory(3, 1);
            var scrap = Item("scrap", stack: 10);
            grid.Place(scrap, 8, 0, 0, false);
            grid.Place(scrap, 5, 1, 0, false);

            Assert.IsTrue(grid.MoveToCell(grid.EntryAt(1, 0), grid, 0, 0));
            Assert.AreEqual(10, grid.EntryAt(0, 0).Count);
            Assert.AreEqual(3, grid.EntryAt(1, 0).Count);
        }

        [Test]
        public void HiddenItems_CannotBeMovedOrCounted()
        {
            var box = new GridInventory(2, 2);
            var bag = new GridInventory(2, 2);
            var scrap = Item("scrap", stack: 10);
            GridInventory.Entry hidden = box.Place(scrap, 3, 0, 0, false, hidden: true);

            Assert.IsFalse(box.MoveToCell(hidden, bag, 0, 0));
            Assert.AreEqual(0, box.MoveTo(hidden, bag));
            Assert.AreEqual(0, box.CountOf(scrap));
        }

        [Test]
        public void Rotate_TurnsWhereThereIsRoom()
        {
            var grid = new GridInventory(2, 2);
            var pistol = Item("pistol", 2, 1);
            grid.Add(pistol, 1);
            Assert.IsTrue(grid.Rotate(grid.Entries[0]));
            Assert.AreEqual(1, grid.Entries[0].Width);
            Assert.AreEqual(2, grid.Entries[0].Height);
        }

        [Test]
        public void Resize_KeepsWhatFits_AndReturnsTheRest()
        {
            var grid = new GridInventory(4, 2);
            var vest = Item("vest", 2, 2);
            grid.Add(vest, 1);
            grid.Add(vest, 1);

            var overflow = grid.Resize(2, 2);
            Assert.AreEqual(1, grid.UsedSlots);
            Assert.AreEqual(1, overflow.Count);
        }

        [Test]
        public void TakeAmmo_TakesOnlyTheRightType()
        {
            var grid = new GridInventory(3, 1);
            var pistol = Item("9mm", stack: 60, category: ItemCategory.Ammo, ammo: AmmoType.Pistol);
            var rifle = Item("556", stack: 40, category: ItemCategory.Ammo, ammo: AmmoType.Rifle);
            grid.Add(pistol, 20);
            grid.Add(rifle, 9);

            List<ItemStack> taken = grid.TakeAmmo(AmmoType.Pistol, 12);
            Assert.AreEqual(1, taken.Count);
            Assert.AreSame(pistol, taken[0].Item);
            Assert.AreEqual(12, taken[0].Count);
            Assert.AreEqual(8, grid.CountAmmo(AmmoType.Pistol));
            Assert.AreEqual(9, grid.CountAmmo(AmmoType.Rifle));
            Assert.AreEqual(8, grid.TakeAmmo(AmmoType.Pistol, 12)[0].Count);
            Assert.IsEmpty(grid.TakeAmmo(AmmoType.Pistol, 12));
        }
    }

    public class BackpackSaveTests
    {
        static ItemDefinition Ammo() => ItemDefinition.CreateRuntime("Pistol Ammo", ItemCategory.Ammo, Rarity.Common, 60, id: "ammo_pistol",
            ammoType: AmmoType.Pistol);

        [TearDown]
        public void TearDown() => GameSession.Reset();

        [Test]
        public void Backpack_SurvivesSavingAndLoading_WithItsPlaces()
        {
            var ammo = Ammo();
            var items = ItemCatalog.CreateRuntime(ammo);
            var state = GameState.CreateNew();
            state.Backpack.Place(ammo, 33, 3, 2, false);
            state.Stats.scavengerKills = 4;

            GameState loaded = GameState.FromSaveData(state.ToSaveData(), items, null);
            Assert.AreEqual(33, loaded.Backpack.EntryAt(3, 2).Count);
            Assert.AreEqual(4, loaded.Stats.Kills);
        }

        [Test]
        public void AnOlderSave_GetsTheStarterSuppliesOnce()
        {
            var ammo = Ammo();
            var items = ItemCatalog.CreateRuntime(ammo);
            var data = GameState.CreateNew().ToSaveData();
            data.loadoutVersion = 0;

            GameState loaded = GameState.FromSaveData(data, items, null);
            int given = loaded.Backpack.CountOf(ammo);
            Assert.Greater(given, 0);

            GameState again = GameState.FromSaveData(loaded.ToSaveData(), items, null);
            Assert.AreEqual(given, again.Backpack.CountOf(ammo));
        }

        [Test]
        public void Extraction_KeepsSuppliesPacked_AndStoresTheLoot()
        {
            var ammo = Ammo();
            var watch = ItemDefinition.CreateRuntime("Watch", ItemCategory.Valuable, Rarity.Rare, 1);
            GameSession.Use(GameState.CreateNew());

            var playerObject = new GameObject("Player");
            var managerObject = new GameObject("Raid Manager");
            try
            {
                var health = playerObject.AddComponent<Health>();
                health.Configure(Team.Player, 100f);
                var inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Inventory.Add(ammo, 25);
                inventory.Inventory.Add(watch, 1);
                var manager = managerObject.AddComponent<RaidManager>();
                manager.Configure(health, inventory);

                manager.Extract();

                Assert.AreEqual(25, GameSession.Current.Backpack.CountOf(ammo));
                Assert.AreEqual(0, GameSession.Current.Storage.CountOf(ammo));
                Assert.AreEqual(1, GameSession.Current.Storage.CountOf(watch));
                Assert.AreEqual(1, GameSession.Current.Stats.extractions);
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
                Object.DestroyImmediate(managerObject);
            }
        }
    }
}
