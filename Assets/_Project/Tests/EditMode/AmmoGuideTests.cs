using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Which gun takes which ammunition, read from the real items.
    public class AmmoGuideTests
    {
        static ItemCatalog Items => Resources.Load<ItemCatalog>("ItemCatalog");

        static ItemDefinition Get(string id)
        {
            Assert.IsTrue(Items.TryGet(id, out ItemDefinition item), id);
            return item;
        }

        [TestCase("scrap_pistol", "ammo_pistol")]
        [TestCase("lever_rifle", "ammo_rifle")]
        [TestCase("arc_pistol", "energy_cell")]
        public void Gun_NamesItsPlainRound(string gun, string round)
        {
            Assert.AreSame(Get(round), AmmoGuide.RoundFor(Items, Get(gun)));
        }

        [Test]
        public void EveryGunWithAmmunition_HasARoundWithAPicture()
        {
            foreach (ItemDefinition item in Items.Items)
            {
                if (item == null || item.Weapon == null || item.Weapon.AmmoType == AmmoType.None)
                    continue;
                ItemDefinition round = AmmoGuide.RoundFor(Items, item);
                Assert.IsNotNull(round, item.Id);
                Assert.IsNotNull(round.Icon, round.Id);
            }
        }

        [Test]
        public void OtherThings_NameNoRound()
        {
            Assert.IsNull(AmmoGuide.RoundFor(Items, Get("scrap")));
            Assert.IsNull(AmmoGuide.RoundFor(Items, null));
            Assert.IsNull(AmmoGuide.PlainRound(Items, AmmoType.None));
        }

        [Test]
        public void OwnedGuns_CountTheHandTheBackpackAndTheStorage_EachOnce()
        {
            var state = new GameState(0, 0);
            ItemDefinition pistol = Get("scrap_pistol"), smg = Get("pipe_smg"), rifle = Get("lever_rifle");
            state.Equipment.Set(EquipSlot.Weapon, pistol, 0f);
            Assert.AreEqual(0, state.Storage.Add(pistol, 1));
            Assert.AreEqual(0, state.Storage.Add(smg, 1));
            Assert.AreEqual(0, state.Storage.Add(rifle, 1));

            CollectionAssert.AreEqual(new[] { pistol, smg }, AmmoGuide.OwnedGuns(state, AmmoType.Pistol));
            CollectionAssert.AreEqual(new[] { rifle }, AmmoGuide.OwnedGuns(state, AmmoType.Rifle));
            Assert.IsEmpty(AmmoGuide.OwnedGuns(state, AmmoType.Energy));
        }

        [Test]
        public void Text_NamesOwnGunsFirst_ElseTheKinds()
        {
            var guns = new List<ItemDefinition>();
            StringAssert.Contains("pistols", AmmoGuide.UsersText(guns, AmmoGuide.Users(Items, AmmoType.Pistol)));
            StringAssert.Contains("You own none", AmmoGuide.UsersText(guns, GunKinds.Rifle));
            Assert.AreEqual("", AmmoGuide.UsersText(guns, GunKinds.None));

            for (int i = 1; i <= 5; i++)
                guns.Add(ItemDefinition.CreateRuntime("Gun " + i, ItemCategory.Equipment, Rarity.Common, 1));
            Assert.AreEqual("For your Gun 1, Gun 2, Gun 3 and 2 more", AmmoGuide.UsersText(guns, GunKinds.Pistol));
        }
    }
}
