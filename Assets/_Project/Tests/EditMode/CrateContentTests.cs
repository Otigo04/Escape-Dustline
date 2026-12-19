using System.Linq;
using Dustline.BaseBuilding;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The real crate tables: every drop points at something that exists, and every crate can give what it promises.
    public class CrateContentTests
    {
        [Test]
        public void EveryDrop_PointsAtSomethingThatExists()
        {
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            var cosmetics = Resources.Load<CosmeticCatalog>("CosmeticCatalog");
            var placeables = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            foreach (CrateType crate in Crates.All)
            {
                foreach (CrateDrop drop in crate.Drops)
                {
                    switch (drop.Kind)
                    {
                        case CrateRewardKind.Item:
                            Assert.IsTrue(items.TryGet(drop.Id, out _), $"{crate.Id}: item {drop.Id}");
                            break;
                        case CrateRewardKind.Cosmetic:
                            Assert.IsTrue(cosmetics.TryGet(drop.Id, out _), $"{crate.Id}: cosmetic {drop.Id}");
                            break;
                        case CrateRewardKind.Decoration:
                            Assert.IsTrue(placeables.TryGet(drop.Id, out _), $"{crate.Id}: decoration {drop.Id}");
                            break;
                    }
                }
            }
        }

        [Test]
        public void EveryCrate_HasDropsForTheGuaranteedRarity_AndPlainOnesToFillUp()
        {
            foreach (CrateType crate in Crates.All)
            {
                Assert.IsTrue(crate.Drops.Any(d => d.Rarity >= crate.Guaranteed), crate.Id);
                Assert.IsTrue(crate.Drops.Any(d => d.Rarity == Rarity.Common || d.Rarity == crate.Guaranteed), crate.Id);
            }
        }

        [Test]
        public void ThereAreMoreCratesNow_WithUniqueIds()
        {
            Assert.GreaterOrEqual(Crates.All.Length, 8);
            Assert.AreEqual(Crates.All.Length, Crates.All.Select(c => c.Id).Distinct().Count());
        }

        [Test]
        public void Rolling_AlwaysGivesThreeRewards_AndTheBestIsAtLeastTheGuaranteedRarity()
        {
            var random = new System.Random(7);
            foreach (CrateType crate in Crates.All)
                for (int i = 0; i < 50; i++)
                {
                    var rewards = Crates.Roll(crate, random);
                    Assert.AreEqual(CrateType.RewardsPerCrate, rewards.Count, crate.Id);
                    Assert.GreaterOrEqual(rewards[rewards.Count - 1].Drop.Rarity, crate.Guaranteed, crate.Id);
                }
        }
    }
}
