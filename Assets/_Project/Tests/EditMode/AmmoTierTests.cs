using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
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
            plain = Round("plain", 1f, AmmoTier.Plain);
            ap = Round("ap", 0.9f, AmmoTier.ArmorPiercing);
            hp = Round("hp", 1.25f, AmmoTier.HollowPoint);
            other = Round("rifle", 1f, AmmoTier.Plain, AmmoType.Rifle);
        }

        static ItemDefinition Round(string id, float damage, AmmoTier tier, AmmoType type = AmmoType.Pistol) =>
            ItemDefinition.CreateRuntime(id, ItemCategory.Ammo, Rarity.Common, 60, id: id, ammoType: type, ammoDamage: damage, ammoTier: tier);

        [TearDown]
        public void TearDown()
        {
            foreach (ItemDefinition item in new[] { plain, ap, hp, other })
                Object.DestroyImmediate(item);
        }

        [TestCase(ArmorClass.None, "hp", "plain", "ap")]
        [TestCase(ArmorClass.Light, "ap", "plain", "hp")]
        [TestCase(ArmorClass.Heavy, "ap", "plain", "hp")]
        public void TakeAmmo_TakesTheRoundsForThatArmorFirst(ArmorClass armor, string first, string second, string last)
        {
            var pack = new GridInventory(6, 3);
            pack.Add(plain, 10);
            pack.Add(hp, 10);
            pack.Add(ap, 10);

            List<ItemStack> taken = pack.TakeAmmo(AmmoType.Pistol, 24, armor);

            CollectionAssert.AreEqual(new[] { first, second, last }, taken.Select(s => s.Item.Id));
            CollectionAssert.AreEqual(new[] { 10, 10, 4 }, taken.Select(s => s.Count));
            Assert.AreEqual(6, pack.CountAmmo(AmmoType.Pistol));
        }

        [Test]
        public void TakeAmmo_IgnoresOtherWeaponsRounds()
        {
            var pack = new GridInventory(6, 3);
            pack.Add(other, 20);

            Assert.IsEmpty(pack.TakeAmmo(AmmoType.Pistol, 5));
            Assert.AreEqual(20, pack.CountOf(other));
        }

        // Every special round of the game: better than plain somewhere, worse somewhere else.
        [Test]
        public void NoRoundIsSimplyTheBest()
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            int special = 0;
            foreach (ItemDefinition item in catalog.Items.Where(i => i != null && i.AmmoType != AmmoType.None))
            {
                float none = item.AmmoDamageAgainst(ArmorClass.None), light = item.AmmoDamageAgainst(ArmorClass.Light), heavy = item.AmmoDamageAgainst(ArmorClass.Heavy);
                if (item.AmmoTier == AmmoTier.Plain)
                {
                    Assert.AreEqual(1f, none, 0.001f, item.Id);
                    continue;
                }

                special++;
                Assert.LessOrEqual(Mathf.Max(none, Mathf.Max(light, heavy)), 1.26f, item.Id);
                if (item.AmmoTier == AmmoTier.HollowPoint)
                {
                    Assert.Greater(none, 1.1f, item.Id);
                    Assert.Less(light, 1f, item.Id);
                    Assert.Less(heavy, 0.7f, item.Id);
                }
                else
                {
                    Assert.Less(none, 1f, item.Id);
                    Assert.Greater(light, 1f, item.Id);
                    Assert.Greater(heavy, light, item.Id);
                }
            }
            Assert.AreEqual(6, special);
        }

        [Test]
        public void Armor_FollowsRankHealthAndTier()
        {
            Assert.AreEqual(ArmorClass.None, EnemyArmor.Of(EnemyRank.Scavenger, 40f));
            Assert.AreEqual(ArmorClass.None, EnemyArmor.Of(EnemyRank.Raider, 60f));
            Assert.AreEqual(ArmorClass.Light, EnemyArmor.Of(EnemyRank.Raider, 85f));
            Assert.AreEqual(ArmorClass.Heavy, EnemyArmor.Of(EnemyRank.Raider, 320f));
            Assert.AreEqual(ArmorClass.Heavy, EnemyArmor.Of(EnemyRank.Boss, 460f));
            Assert.AreEqual(ArmorClass.Light, EnemyArmor.Of(EnemyRank.Scavenger, 40f, EnemyTier.Veteran));
            Assert.AreEqual(ArmorClass.Heavy, EnemyArmor.Of(EnemyRank.Scavenger, 40f, EnemyTier.Champion));
        }

        [Test]
        public void ArmorCountsOnlyForTheRound()
        {
            var body = new GameObject("body");
            try
            {
                var health = body.AddComponent<Health>();
                health.Configure(Team.Enemy, 100f);
                health.Armor = ArmorClass.Heavy;
                health.TakeDamage(new DamageInfo(10f, Team.Player));
                Assert.AreEqual(90f, health.Current, 0.001f);
                health.TakeDamage(new DamageInfo(10f, Team.Player, round: AmmoTier.HollowPoint));
                Assert.AreEqual(85f, health.Current, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        // One special round on top used to turn the whole magazine special, and unloading gave them all back as special ones.
        [Test]
        public void Magazine_KeepsTheKindsApart()
        {
            var magazine = new LoadedRounds();
            magazine.Load(plain, 29);
            magazine.Load(hp, 1);

            Assert.AreEqual(30, magazine.Count);
            Assert.AreSame(hp, magazine.Next);
            magazine.Spend();
            Assert.AreSame(plain, magazine.Next);

            magazine.Load(ap, 1);
            List<ItemStack> all = magazine.TakeAll();
            Assert.AreEqual(29, all.Single(s => s.Item == plain).Count);
            Assert.AreEqual(1, all.Single(s => s.Item == ap).Count);
            Assert.AreEqual(0, magazine.Count);
            Assert.IsNull(magazine.Next);
        }
    }
}
