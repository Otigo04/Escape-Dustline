using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class RaidGearTests
    {
        Equipment gear;
        GridInventory pack;
        GridInventory ground;
        ItemDefinition helmetA, helmetB, vest, pistol, rifle, smallPack, bigPack, scrap;

        static ItemDefinition Piece(string name, EquipSlot slot, int w = 1, int h = 1, Vector2Int carry = default) =>
            ItemDefinition.CreateRuntime(name, ItemCategory.Equipment, Rarity.Common, 1, id: name, equipSlot: slot, size: new Vector2Int(w, h), carrySize: carry);

        [SetUp]
        public void SetUp()
        {
            gear = new Equipment();
            pack = new GridInventory(4, 2);
            ground = new GridInventory(6, 4);
            helmetA = Piece("Helmet A", EquipSlot.Head);
            helmetB = Piece("Helmet B", EquipSlot.Head);
            vest = Piece("Vest", EquipSlot.Body, 2, 2);
            pistol = Piece("Pistol", EquipSlot.Weapon, 2, 1);
            rifle = Piece("Rifle", EquipSlot.Weapon, 4, 1);
            smallPack = Piece("Small Pack", EquipSlot.Backpack, 2, 2, new Vector2Int(4, 2));
            bigPack = Piece("Big Pack", EquipSlot.Backpack, 2, 2, new Vector2Int(6, 4));
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, id: "scrap");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in new[] { helmetA, helmetB, vest, pistol, rifle, smallPack, bigPack, scrap })
                Object.DestroyImmediate(item);
        }

        static int Count(ItemDefinition item, params GridInventory[] grids)
        {
            int n = 0;
            foreach (GridInventory grid in grids)
                n += grid.CountOf(item);
            return n;
        }

        [Test]
        public void Equip_FromTheBackpack_WearsIt()
        {
            pack.Add(helmetA, 1);

            RaidGearResult result = RaidGear.Equip(gear, pack, ground, pack.Entries[0]);

            Assert.AreEqual(RaidGearResult.Ok, result);
            Assert.AreSame(helmetA, gear.Get(EquipSlot.Head));
            Assert.AreEqual(0, pack.UsedSlots);
        }

        [Test]
        public void Equip_FromTheGround_WearsIt()
        {
            ground.Add(vest, 1);

            RaidGearResult result = RaidGear.Equip(gear, pack, ground, ground.Entries[0]);

            Assert.AreEqual(RaidGearResult.Ok, result);
            Assert.AreSame(vest, gear.Get(EquipSlot.Body));
            Assert.AreEqual(0, ground.UsedSlots);
        }

        [Test]
        public void Equip_ReplacesWornPiece_AndKeepsTheOldOneInTheBackpack()
        {
            gear.Set(EquipSlot.Head, helmetA);
            pack.Add(helmetB, 1);

            RaidGear.Equip(gear, pack, ground, pack.Entries[0]);

            Assert.AreSame(helmetB, gear.Get(EquipSlot.Head));
            Assert.AreEqual(1, Count(helmetA, pack));
            Assert.AreEqual(0, Count(helmetB, pack, ground));
        }

        [Test]
        public void Equip_OldPieceGoesToTheOtherSide_WhenTheBackpackIsFull()
        {
            gear.Set(EquipSlot.Weapon, pistol);
            ground.Add(rifle, 1);
            pack.Add(vest, 1);
            pack.Add(vest, 1);

            RaidGearResult result = RaidGear.Equip(gear, pack, ground, ground.Entries[0]);

            Assert.AreEqual(RaidGearResult.Ok, result);
            Assert.AreSame(rifle, gear.Get(EquipSlot.Weapon));
            Assert.AreEqual(1, Count(pistol, pack, ground));
        }

        [Test]
        public void Equip_NoRoomForTheOldPiece_ChangesNothing()
        {
            gear.Set(EquipSlot.Weapon, rifle);              // 4x1 does not fit into the 2x1 place the pistol leaves
            pack = new GridInventory(2, 1);
            ground = new GridInventory(1, 1);
            pack.Add(pistol, 1);
            ground.Add(helmetA, 1);
            GridInventory.Entry entry = pack.Entries[0];

            RaidGearResult result = RaidGear.Equip(gear, pack, ground, entry);

            Assert.AreEqual(RaidGearResult.NoRoom, result);
            Assert.AreSame(rifle, gear.Get(EquipSlot.Weapon));
            Assert.IsTrue(pack.Contains(entry));
            Assert.AreEqual(1, pack.UsedSlots);
            Assert.AreEqual(1, ground.UsedSlots);
        }

        [Test]
        public void Equip_NotEquipment_IsRejected()
        {
            pack.Add(scrap, 3);

            Assert.AreEqual(RaidGearResult.NotEquipment, RaidGear.Equip(gear, pack, ground, pack.Entries[0]));
            Assert.AreEqual(3, pack.CountOf(scrap));
        }

        [Test]
        public void Equip_AnEntryFromNowhere_IsRejected()
        {
            var stranger = new GridInventory(2, 2);
            stranger.Add(helmetA, 1);

            Assert.AreEqual(RaidGearResult.NotEquipment, RaidGear.Equip(gear, pack, ground, stranger.Entries[0]));
            Assert.IsNull(gear.Get(EquipSlot.Head));
        }

        [Test]
        public void Equip_BiggerBackpack_GrowsTheGrid_AndKeepsTheOldPackInside()
        {
            gear.Set(EquipSlot.Backpack, smallPack);
            pack.Add(scrap, 5);
            ground.Add(bigPack, 1);

            RaidGearResult result = RaidGear.Equip(gear, pack, ground, ground.Entries[0]);

            Assert.AreEqual(RaidGearResult.Ok, result);
            Assert.AreEqual(6, pack.Width);
            Assert.AreEqual(4, pack.Height);
            Assert.AreEqual(5, pack.CountOf(scrap));
            Assert.AreEqual(1, Count(smallPack, pack));
        }

        [Test]
        public void Equip_SmallerBackpack_SendsWhatDoesNotFitToTheOtherSide_WithoutLoss()
        {
            gear.Set(EquipSlot.Backpack, bigPack);
            pack = new GridInventory(6, 4);
            for (int i = 0; i < 6; i++)
                pack.Add(helmetA, 1);                       // 6 loose pieces in a big pack
            pack.Add(smallPack, 1);

            RaidGearResult result = RaidGear.Equip(gear, pack, ground, pack.Find(i => i == smallPack));

            Assert.AreEqual(RaidGearResult.Ok, result);
            Assert.AreEqual(4, pack.Width);
            Assert.AreEqual(2, pack.Height);
            Assert.AreEqual(6, Count(helmetA, pack, ground));
            Assert.AreEqual(1, Count(bigPack, pack, ground));
        }

        [Test]
        public void Equip_SmallerBackpack_NothingChanges_WhenTheOverflowHasNoRoom()
        {
            gear.Set(EquipSlot.Backpack, bigPack);
            pack = new GridInventory(6, 4);
            ground = new GridInventory(1, 1);
            pack.Add(smallPack, 1);
            for (int i = 0; i < 20; i++)
                pack.Add(helmetA, 1);
            GridInventory.Entry entry = pack.Find(i => i == smallPack);

            RaidGearResult result = RaidGear.Equip(gear, pack, ground, entry);

            Assert.AreEqual(RaidGearResult.NoRoom, result);
            Assert.AreSame(bigPack, gear.Get(EquipSlot.Backpack));
            Assert.AreEqual(6, pack.Width);
            Assert.AreEqual(4, pack.Height);
            Assert.IsTrue(pack.Contains(entry));
            Assert.AreEqual(20, pack.CountOf(helmetA));
            Assert.AreEqual(0, ground.UsedSlots);
        }

        [Test]
        public void TakeOff_PutsTheArmorInTheBackpack()
        {
            gear.Set(EquipSlot.Body, vest);

            RaidGearResult result = RaidGear.TakeOff(gear, pack, ground, EquipSlot.Body);

            Assert.AreEqual(RaidGearResult.Ok, result);
            Assert.IsNull(gear.Get(EquipSlot.Body));
            Assert.AreEqual(1, Count(vest, pack));
        }

        [Test]
        public void TakeOff_FullBackpack_UsesTheOtherSide()
        {
            gear.Set(EquipSlot.Body, vest);
            pack = new GridInventory(1, 1);
            pack.Add(helmetA, 1);

            RaidGear.TakeOff(gear, pack, ground, EquipSlot.Body);

            Assert.AreEqual(1, Count(vest, ground));
        }

        [Test]
        public void TakeOff_NoRoomAnywhere_ChangesNothing()
        {
            gear.Set(EquipSlot.Body, vest);
            pack = new GridInventory(1, 1);
            ground = new GridInventory(1, 1);
            pack.Add(helmetA, 1);
            ground.Add(helmetB, 1);

            RaidGearResult result = RaidGear.TakeOff(gear, pack, ground, EquipSlot.Body);

            Assert.AreEqual(RaidGearResult.NoRoom, result);
            Assert.AreSame(vest, gear.Get(EquipSlot.Body));
            Assert.AreEqual(1, pack.UsedSlots);
            Assert.AreEqual(1, ground.UsedSlots);
        }

        [Test]
        public void TakeOff_WeaponAndBackpack_AreOnlySwapped()
        {
            gear.Set(EquipSlot.Weapon, pistol);
            gear.Set(EquipSlot.Backpack, smallPack);

            Assert.AreEqual(RaidGearResult.NotRemovable, RaidGear.TakeOff(gear, pack, ground, EquipSlot.Weapon));
            Assert.AreEqual(RaidGearResult.NotRemovable, RaidGear.TakeOff(gear, pack, ground, EquipSlot.Backpack));
            Assert.AreSame(pistol, gear.Get(EquipSlot.Weapon));
        }

        [Test]
        public void TakeOff_EmptySlot_IsRejected() =>
            Assert.AreEqual(RaidGearResult.NothingWorn, RaidGear.TakeOff(gear, pack, ground, EquipSlot.Head));

        [Test]
        public void CopyFrom_WearsTheSame_WithOneChangeEvent()
        {
            var source = new Equipment();
            source.Set(EquipSlot.Head, helmetA);
            source.Set(EquipSlot.Weapon, pistol);
            gear.Set(EquipSlot.Body, vest);
            int changes = 0;
            gear.Changed += () => changes++;

            gear.CopyFrom(source);

            Assert.AreSame(helmetA, gear.Get(EquipSlot.Head));
            Assert.AreSame(pistol, gear.Get(EquipSlot.Weapon));
            Assert.IsNull(gear.Get(EquipSlot.Body));
            Assert.AreEqual(1, changes);
        }
    }
}
