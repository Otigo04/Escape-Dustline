using Dustline.Combat;
using Dustline.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class AmmoTierTests
    {
        ItemDefinition plain, ap, hp, other;

        [SetUp]
        public void SetUp()
        {
            plain = ItemDefinition.CreateRuntime("Plain", ItemCategory.Ammo, Rarity.Common, 60, id: "plain", ammoType: AmmoType.Pistol);
            ap = ItemDefinition.CreateRuntime("AP", ItemCategory.Ammo, Rarity.Uncommon, 60, id: "ap", ammoType: AmmoType.Pistol, ammoDamage: 1.3f);
            hp = ItemDefinition.CreateRuntime("HP", ItemCategory.Ammo, Rarity.Rare, 60, id: "hp", ammoType: AmmoType.Pistol, ammoDamage: 1.6f);
            other = ItemDefinition.CreateRuntime("Rifle", ItemCategory.Ammo, Rarity.Common, 60, id: "rifle", ammoType: AmmoType.Rifle, ammoDamage: 2f);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in new[] { plain, ap, hp, other })
                Object.DestroyImmediate(item);
        }

        [Test]
        public void PlainRounds_HitNormally()
        {
            Assert.AreEqual(1f, plain.AmmoDamage);
            Assert.AreEqual(1.6f, hp.AmmoDamage, 0.001f);
        }

        [Test]
        public void TakeAmmo_TakesTheHardestHittingRoundsFirst()
        {
            var pack = new GridInventory(6, 3);
            pack.Add(plain, 10);
            pack.Add(hp, 4);
            pack.Add(ap, 6);

            int taken = pack.TakeAmmo(AmmoType.Pistol, 7, out ItemDefinition first);

            Assert.AreEqual(7, taken);
            Assert.AreSame(hp, first);
            Assert.AreEqual(0, pack.CountOf(hp));
            Assert.AreEqual(3, pack.CountOf(ap));
            Assert.AreEqual(10, pack.CountOf(plain));
        }

        [Test]
        public void TakeAmmo_IgnoresOtherWeaponsRounds()
        {
            var pack = new GridInventory(6, 3);
            pack.Add(other, 20);

            Assert.AreEqual(0, pack.TakeAmmo(AmmoType.Pistol, 5, out ItemDefinition none));
            Assert.IsNull(none);
            Assert.AreEqual(20, pack.CountOf(other));
        }
    }
}
