using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Playtest 0.6.1: "a new backpack makes the old one vanish". Changing gear never loses a piece: not the old one, and not
    // what was packed, however full the storage and the backpack are.
    public class GearSwapTests
    {
        readonly List<ItemDefinition> all = new List<ItemDefinition>();
        ItemDefinition sling, scout, ruck, mule, helmet, hood, pistol, rifle, vest, ammo, junk;
        GameState state;

        ItemDefinition Make(string id, EquipSlot slot, int w, int h, int stack = 1, Vector2Int carry = default, ItemCategory category = ItemCategory.Equipment)
        {
            var item = ItemDefinition.CreateRuntime(id, category, Rarity.Common, stack, id: id, equipSlot: slot, size: new Vector2Int(w, h), carrySize: carry);
            all.Add(item);
            return item;
        }

        [SetUp]
        public void SetUp()
        {
            // the sizes of the real packs
            sling = Make("sling", EquipSlot.Backpack, 2, 2, carry: new Vector2Int(6, 3));
            scout = Make("scout", EquipSlot.Backpack, 3, 3, carry: new Vector2Int(6, 5));
            ruck = Make("ruck", EquipSlot.Backpack, 3, 4, carry: new Vector2Int(6, 8));
            mule = Make("mule", EquipSlot.Backpack, 4, 4, carry: new Vector2Int(7, 8));
            helmet = Make("helmet", EquipSlot.Head, 2, 2);
            hood = Make("hood", EquipSlot.Head, 1, 1);
            pistol = Make("pistol", EquipSlot.Weapon, 2, 1);
            rifle = Make("rifle", EquipSlot.Weapon, 4, 2);
            vest = Make("vest", EquipSlot.Body, 2, 3);
            ammo = Make("ammo", EquipSlot.None, 1, 1, 40, category: ItemCategory.Ammo);
            junk = Make("junk", EquipSlot.None, 1, 1, category: ItemCategory.Material);
            state = GameState.CreateNew();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in all)
                Object.DestroyImmediate(item);
            all.Clear();
        }

        // Every piece there is, by item: worn and in all grids.
        Dictionary<ItemDefinition, int> Census(Equipment gear, params GridInventory[] grids)
        {
            var n = new Dictionary<ItemDefinition, int>();
            foreach (ItemDefinition item in all)
            {
                n[item] = 0;
                foreach (GridInventory grid in grids)
                    n[item] += grid.CountOf(item);
                foreach (var pair in gear.All)
                    if (pair.Value == item)
                        n[item]++;
            }

            return n;
        }

        Dictionary<ItemDefinition, int> Home() => Census(state.Equipment, state.Backpack, state.Storage, state.SafeBox);

        static void AreSame(Dictionary<ItemDefinition, int> before, Dictionary<ItemDefinition, int> after, string what)
        {
            foreach (var pair in before)
                Assert.AreEqual(pair.Value, after[pair.Key], $"{what}: {pair.Key.Id}");
        }

        [Test]
        public void Locker_FullBackpackAndFullStorage_LosesNothing()
        {
            // a ruck full of ammo, the smaller sling bag in the storage, and room there for only one of the two:
            // the old pack, or what the new one cannot hold
            state.Equipment.Set(EquipSlot.Backpack, ruck);
            state.Backpack.Add(ammo, 40 * state.Backpack.Capacity);
            state.Storage.Add(sling, 1);
            state.Storage.Add(junk, state.Storage.Capacity - 4 - 30);
            var before = Home();

            bool can = state.CanSwitchBackpack(sling);
            state.Equipment.Equip(sling, state.Storage);

            Assert.IsFalse(can, "the window has to say no here");
            AreSame(before, Home(), "equipped anyway");
        }

        [Test]
        public void KeepItem_NoRoomAnywhere_GrowsTheBackpack_UntilThereIsRoomAgain()
        {
            state.Storage.Add(junk, state.Storage.Capacity);
            state.Backpack.Add(junk, state.Backpack.Capacity);

            Assert.AreEqual(1, state.KeepItem(new ItemStack(mule, 1, 0.5f)));

            Assert.AreEqual(1, state.Backpack.CountOf(mule));
            state.Storage.TakeAll();
            state.Equipment.Set(EquipSlot.Head, hood);
            Assert.AreEqual(Loadout.Pockets.y, state.Backpack.Height, "back to its size");
            Assert.AreEqual(1, state.Backpack.CountOf(mule) + state.Storage.CountOf(mule));
        }

        [Test]
        public void Loading_StacksAboveTodaysSize_AndPlacesThatAreTaken_KeepsEverything()
        {
            state.Backpack.Add(ammo, 40);
            state.Storage.Add(ammo, 40);
            state.SafeBox.Add(ammo, 40);
            SaveData data = state.ToSaveData();
            // an older version allowed bigger stacks, and two things lie on the same cells
            data.backpack[0].count = 100;
            data.stash[0].count = 100;
            data.safeBox[0].count = 100;
            data.stash.Add(new SavedCell { itemId = "helmet", count = 1, x = 0, y = 0 });

            ItemCatalog catalog = ItemCatalog.CreateRuntime(all.ToArray());
            GameState loaded = GameState.FromSaveData(data, catalog);
            Object.DestroyImmediate(catalog);

            Assert.AreEqual(300, loaded.Backpack.CountOf(ammo) + loaded.Storage.CountOf(ammo) + loaded.SafeBox.CountOf(ammo));
            Assert.AreEqual(1, loaded.Backpack.CountOf(helmet) + loaded.Storage.CountOf(helmet));
        }

        [Test]
        public void AtHome_ThousandsOfSwaps_LoseNothing()
        {
            var random = new System.Random(61);
            for (int round = 0; round < 60; round++)
            {
                state = GameState.CreateNew();
                Fill(state.Storage, random, random.Next(20, 160));
                Fill(state.Backpack, random, random.Next(0, 20));
                var before = Home();
                for (int step = 0; step < 40; step++)
                {
                    string what = $"round {round}, step {step}";
                    switch (random.Next(4))
                    {
                        case 0:
                            RaidGear.Equip(state.Equipment, state.Backpack, state.Storage, Pick(random.Next(2) == 0 ? state.Backpack : state.Storage, random));
                            break;
                        case 1:
                            GridInventory.Entry entry = Pick(state.Storage, random);
                            if (entry != null)
                                state.Equipment.Equip(entry.Item, state.Storage);
                            break;
                        case 2:
                            state.Equipment.Unequip((EquipSlot)random.Next(1, 7), state.Storage);
                            break;
                        default:
                            RaidGear.TakeOff(state.Equipment, state.Backpack, state.Storage, (EquipSlot)random.Next(1, 7));
                            break;
                    }

                    AreSame(before, Home(), what);
                }
            }
        }

        [Test]
        public void InTheRaid_ThousandsOfSwaps_LoseNothing()
        {
            var random = new System.Random(62);
            for (int round = 0; round < 60; round++)
            {
                var gear = new Equipment();
                gear.Set(EquipSlot.Backpack, scout);
                var pack = new GridInventory(6, 5);
                var crate = new GridInventory(6, random.Next(3, 7));
                Fill(pack, random, random.Next(0, 30));
                Fill(crate, random, random.Next(2, 20));
                var before = Census(gear, pack, crate);
                for (int step = 0; step < 40; step++)
                {
                    if (random.Next(5) == 0)
                        RaidGear.TakeOff(gear, pack, crate, (EquipSlot)random.Next(1, 7));
                    else
                        RaidGear.Equip(gear, pack, crate, Pick(random.Next(2) == 0 ? pack : crate, random));
                    AreSame(before, Census(gear, pack, crate), $"round {round}, step {step}");
                }
            }
        }

        void Fill(GridInventory grid, System.Random random, int pieces)
        {
            for (int i = 0; i < pieces; i++)
            {
                ItemDefinition item = random.Next(2) == 0 ? junk : all[random.Next(all.Count)];
                grid.Add(item, random.Next(1, item.MaxStack + 1));
            }
        }

        static GridInventory.Entry Pick(GridInventory grid, System.Random random) =>
            grid.Entries.Count == 0 ? null : grid.Entries[random.Next(grid.Entries.Count)];
    }
}
