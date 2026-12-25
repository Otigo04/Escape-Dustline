using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Tutorial order, quick heal, skill points and crystal crates.
    public class Session6Tests
    {
        static ItemCatalog Items => Resources.Load<ItemCatalog>("ItemCatalog");
        static CosmeticCatalog Cosmetics => Resources.Load<CosmeticCatalog>("CosmeticCatalog");

        [Test]
        public void Tutorial_GoesThroughItsStepsInOrder()
        {
            var facts = new TutorialFacts();
            TutorialStep step = TutorialStep.Story;
            void Expect(TutorialStep next)
            {
                step = TutorialScript.Next(step, facts);
                Assert.AreEqual(next, step);
            }

            Expect(TutorialStep.Story);
            facts.StoryRead = true;
            Expect(TutorialStep.Ruin);
            facts.RuinSearched = facts.WindowOpen = true;
            Expect(TutorialStep.Ruin);          // not while the crate window is still open
            facts.WindowOpen = false;
            Expect(TutorialStep.GuardPost);
            facts.PostSearched = 1;
            Expect(TutorialStep.GuardPost);
            facts.PostSearched = TutorialScript.PostCrates;
            Expect(TutorialStep.Fight);
            facts.EnemyDown = true;
            Expect(TutorialStep.LootBody);
            facts.BodySearched = true;
            Expect(TutorialStep.Backpack);
            facts.BackpackClosed = true;
            Expect(TutorialStep.Heal);
            facts.Healed = true;
            Expect(TutorialStep.Map);
            Expect(TutorialStep.Map);
            facts.MapSeen = true;
            Expect(TutorialStep.Exit);
            Expect(TutorialStep.Exit);
        }

        [Test]
        public void Tutorial_WithoutAMap_GoesStraightToTheExit()
        {
            var facts = new TutorialFacts { Healed = true, MapSeen = true };
            Assert.AreEqual(TutorialStep.Exit, TutorialScript.Next(TutorialStep.Heal, facts));
        }

        [Test]
        public void Tutorial_TheMapStep_AlwaysEnds()
        {
            Assert.IsFalse(TutorialScript.MapDone(false, false, false, 0f, false));
            Assert.IsFalse(TutorialScript.MapDone(true, true, false, 99f, false), "he is reading it");
            Assert.IsTrue(TutorialScript.MapDone(true, false, false, 1f, false), "looked at and closed");
            Assert.IsTrue(TutorialScript.MapDone(false, false, true, 1f, false), "sent away");
            Assert.IsTrue(TutorialScript.MapDone(false, false, false, TutorialScript.MapSeconds, false), "waited out");
            Assert.IsTrue(TutorialScript.MapDone(true, true, false, 1f, true), "in the exit with the map open");
        }

        [Test]
        public void QuickHeal_UsesTheSmallestItemThatFillsTheGap()
        {
            var bandage = ItemDefinition.CreateRuntime("Bandage", ItemCategory.Consumable, Rarity.Common, 5, healAmount: 25);
            var medkit = ItemDefinition.CreateRuntime("Medkit", ItemCategory.Consumable, Rarity.Uncommon, 3, healAmount: 60);
            var grid = new GridInventory(4, 4);
            grid.Add(medkit, 1);
            grid.Add(bandage, 2);

            Assert.AreEqual(bandage, HealSelection.Pick(grid, 20f).Item);
            Assert.AreEqual(medkit, HealSelection.Pick(grid, 40f).Item);
            Assert.AreEqual(medkit, HealSelection.Pick(grid, 90f).Item, "nothing fills it, take the strongest");
            Assert.IsNull(HealSelection.Pick(new GridInventory(2, 2), 10f));

            Object.DestroyImmediate(bandage);
            Object.DestroyImmediate(medkit);
        }

        [Test]
        public void SkillPoints_ComeWithLevels_AndRaiseASkill()
        {
            var state = new GameState(0, 0);
            Assert.AreEqual(0, state.FreeSkillPoints);
            Assert.IsFalse(state.TrySpendSkillPoint(TreeSkill.Reload));

            state.Profile.AddXp(state.Profile.XpToNext);

            Assert.AreEqual(1, state.FreeSkillPoints);
            Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Reload));
            Assert.AreEqual(1, state.Tree.Rank(TreeSkill.Reload));
            Assert.AreEqual(1, state.Skills.Level(Skill.Reloading), "points no longer raise the use-based skills");
            Assert.AreEqual(0, state.FreeSkillPoints);
        }

        [Test]
        public void StoryFlagsAndSpentPoints_SurviveSaving()
        {
            var state = new GameState(0, 0);
            state.Profile.AddXp(state.Profile.XpToNext);
            state.TrySpendSkillPoint(TreeSkill.Health);
            state.FinishTutorial();
            state.MarkArrivalSeen();

            GameState copy = GameState.FromSaveData(state.ToSaveData(), Items);

            Assert.IsTrue(copy.TutorialDone);
            Assert.IsTrue(copy.ArrivalSeen);
            Assert.IsFalse(copy.SkillTipSeen);
            Assert.AreEqual(1, copy.Tree.Rank(TreeSkill.Health));
            Assert.AreEqual(0, copy.FreeSkillPoints);
        }

        [Test]
        public void Crates_OnlyHoldThingsTheGameKnows()
        {
            var placeables = Resources.Load<Dustline.BaseBuilding.PlaceableCatalog>("PlaceableCatalog");
            foreach (CrateType crate in Crates.All)
                foreach (CrateDrop drop in crate.Drops)
                {
                    if (drop.Kind == CrateRewardKind.Item)
                        Assert.IsTrue(Items.TryGet(drop.Id, out _), $"{crate.Id}: {drop.Id}");
                    else if (drop.Kind == CrateRewardKind.Cosmetic)
                        Assert.IsTrue(Cosmetics.TryGet(drop.Id, out _), $"{crate.Id}: {drop.Id}");
                    else if (drop.Kind == CrateRewardKind.Decoration)
                        Assert.IsTrue(placeables.TryGet(drop.Id, out _), $"{crate.Id}: {drop.Id}");
                }
        }

        [Test]
        public void Crates_MainRewardIsAtLeastAsPromised_AndOddsAddUp()
        {
            var random = new System.Random(3);
            foreach (CrateType crate in Crates.All)
            {
                for (int i = 0; i < 200; i++)
                {
                    List<CrateReward> rewards = Crates.Roll(crate, random);
                    Assert.AreEqual(CrateType.RewardsPerCrate, rewards.Count);
                    Assert.GreaterOrEqual(rewards[rewards.Count - 1].Drop.Rarity, crate.Guaranteed);
                }

                float sum = 0f;
                foreach (var (rarity, chance) in Crates.Odds(crate))
                {
                    Assert.GreaterOrEqual(rarity, crate.Guaranteed);
                    sum += chance;
                }

                Assert.AreEqual(1f, sum, 0.001f);
            }
        }

        [Test]
        public void Crates_CostCrystals_AndNeverOpenWithoutEnough()
        {
            CrateType crate = Crates.Get("scrap");
            var state = new GameState(0, crate.Price - 1);
            Assert.IsNull(Crates.Open(crate, state, Items, Cosmetics, new System.Random(1)));
            Assert.AreEqual(crate.Price - 1, state.Wallet.Crystals);

            state.Wallet.Add(Currency.Crystals, 1);
            Assert.AreEqual(CrateType.RewardsPerCrate, Crates.Open(crate, state, Items, Cosmetics, new System.Random(1)).Count);
            Assert.AreEqual(0, state.Wallet.Crystals);
        }
    }
}
