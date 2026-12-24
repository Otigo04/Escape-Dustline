using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The skill tree (T9): point math, prerequisites, caps, respec, saving and old files.
    public class SkillTreeTests
    {
        static ItemCatalog Items => Resources.Load<ItemCatalog>("ItemCatalog");

        static void LevelUpTo(GameState state, int level)
        {
            while (state.Profile.Level < level)
                state.Profile.AddXp(state.Profile.XpToNext, silent: true);
        }

        [Test]
        public void FullTree_Costs72_AndLevel50FillsAboutTwoThirds()
        {
            Assert.AreEqual(6, SkillTree.CostUpTo(SkillTree.MaxRank));
            Assert.AreEqual(72, SkillTree.FullTreeCost);
            float share = (PlayerProfile.MaxLevel - 1) / (float)SkillTree.FullTreeCost;
            Assert.That(share, Is.InRange(0.6f, 0.7f));
        }

        [Test]
        public void Tiers_OpenWithPointsSpentInTheirBranch()
        {
            var tree = new SkillTree();
            Assert.IsTrue(tree.Unlocked(TreeSkill.Reload));
            Assert.IsFalse(tree.Unlocked(TreeSkill.Accuracy));
            Assert.IsFalse(tree.Raise(TreeSkill.Accuracy, 99));

            for (int i = 0; i < 3; i++)
                Assert.IsTrue(tree.Raise(TreeSkill.Reload, 99));
            Assert.IsTrue(tree.Unlocked(TreeSkill.Accuracy));
            Assert.IsFalse(tree.Unlocked(TreeSkill.FireRate), "needs 6");
            Assert.IsFalse(tree.Unlocked(TreeSkill.Extraction), "other branches do not count");
        }

        [Test]
        public void RankFive_CostsTwo_AndRanksStopAtFive()
        {
            var tree = new SkillTree();
            for (int i = 0; i < 4; i++)
                tree.Raise(TreeSkill.Health, 99);
            Assert.AreEqual(4, tree.Spent);
            Assert.IsFalse(tree.Raise(TreeSkill.Health, 1), "rank 5 needs 2 free points");
            Assert.IsTrue(tree.Raise(TreeSkill.Health, 2));
            Assert.AreEqual(6, tree.Spent);
            Assert.IsFalse(tree.Raise(TreeSkill.Health, 99));
        }

        [Test]
        public void Points_ComeFromLevel_AndCannotBeOverspent()
        {
            var state = new GameState(0, 0);
            LevelUpTo(state, 3);
            Assert.AreEqual(2, state.FreeSkillPoints);
            Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Looting));
            Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Looting));
            Assert.IsFalse(state.TrySpendSkillPoint(TreeSkill.Looting));
            Assert.AreEqual(0, state.FreeSkillPoints);
        }

        [Test]
        public void Effects_AreSmallAndCapped()
        {
            var tree = new SkillTree();
            tree.Restore(new[] { 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 }, 0);
            Assert.AreEqual(SkillTree.MaxRank, tree.Rank(TreeSkill.Damage), "saved ranks are clamped");
            Assert.AreEqual(1.10f, tree.DamageMultiplier, 0.001f);
            Assert.AreEqual(0.90f, tree.FireIntervalMultiplier, 0.001f);
            Assert.AreEqual(20, tree.BonusHealth);
            Assert.AreEqual(1.25f, tree.HealMultiplier, 0.001f);
            Assert.AreEqual(0.75f, tree.DodgeCooldownCut, 0.001f);
            Assert.AreEqual(0.80f, tree.NoiseMultiplier, 0.001f);
            Assert.AreEqual(0.85f, tree.ExtractionMultiplier, 0.001f);
            Assert.AreEqual(0.20f, tree.ExtraItemChance, 0.001f);
            Assert.AreEqual(5, tree.BonusSafeSlots);

            // with a maxed use-based skill the floor holds
            Assert.AreEqual(SkillTree.ReloadFloor, SkillTree.Combine(0.55f, tree.ReloadMultiplier, SkillTree.ReloadFloor), 0.001f);
            Assert.AreEqual(SkillTree.SearchFloor, SkillTree.Combine(0.4f, tree.SearchMultiplier, SkillTree.SearchFloor), 0.001f);
            Assert.AreEqual(0.8f, SkillTree.Combine(1f, tree.SpreadMultiplier, SkillTree.SpreadFloor), 0.001f);
        }

        [Test]
        public void ExtraItem_NeverDrawsWithoutAChance()
        {
            var a = new System.Random(5);
            var b = new System.Random(5);
            Assert.AreEqual(0, Loot.LootContainer.ExtraItems(a, 0f));
            Assert.AreEqual(b.Next(), a.Next(), "no number was drawn");

            var random = new System.Random(7);
            int hits = 0, capped = 0;
            for (int i = 0; i < 4000; i++)
            {
                hits += Loot.LootContainer.ExtraItems(random, 0.2f);
                capped += Loot.LootContainer.ExtraItems(random, 5f);
            }
            Assert.That(hits / 4000f, Is.InRange(0.17f, 0.23f));
            Assert.That(capped / 4000f, Is.InRange(0.46f, 0.54f), "never more than 50 %");
        }

        // Toughness to rank 5 (6 points), First aid to rank 4 (4 points).
        static void SpendTen(GameState state)
        {
            for (int i = 0; i < 5; i++)
                Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Health));
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Healing));
        }

        [Test]
        public void Respec_CostsCoins_DoublesAndIsCapped()
        {
            var state = new GameState(100000, 0);
            LevelUpTo(state, 11);
            SpendTen(state);
            Assert.AreEqual(10, state.Tree.Spent);
            Assert.AreEqual(1000, state.Tree.RespecCost);

            Assert.IsTrue(state.TryRespec());
            Assert.AreEqual(99000, state.Wallet.Coins);
            Assert.AreEqual(0, state.Tree.Spent);
            Assert.AreEqual(10, state.FreeSkillPoints);
            Assert.IsFalse(state.TryRespec(), "nothing to reset");

            SpendTen(state);
            Assert.AreEqual(2000, state.Tree.RespecCost);

            state.Tree.Restore(state.Tree.ToSave(), 10);
            Assert.AreEqual(SkillTree.RespecCap, state.Tree.RespecCost);

            var poor = new GameState(10, 0);
            LevelUpTo(poor, 2);
            poor.TrySpendSkillPoint(TreeSkill.Reload);
            Assert.IsFalse(poor.TryRespec());
            Assert.AreEqual(1, poor.Tree.Rank(TreeSkill.Reload));
        }

        [Test]
        public void HiddenPocket_AddsSafeCells_AndRespecMovesOverflowToStorage()
        {
            var state = new GameState(100000, 0);
            int baseSlots = state.SafeBox.Width;
            LevelUpTo(state, 20);
            for (int i = 0; i < 9; i++)
                state.TrySpendSkillPoint(TreeSkill.Looting);
            for (int i = 0; i < 3; i++)
                state.TrySpendSkillPoint(TreeSkill.Extraction);
            Assert.IsTrue(state.TrySpendSkillPoint(TreeSkill.Inventory));
            Assert.AreEqual(baseSlots + 1, state.SafeBox.Width);

            var scrap = Loot.ItemDefinition.CreateRuntime("Scrap", Loot.ItemCategory.Material, Loot.Rarity.Common, 1);
            for (int i = 0; i < state.SafeBox.Width; i++)
                state.SafeBox.Place(scrap, 1, i, 0, false);
            int inSafe = state.SafeBox.CountOf(scrap);

            Assert.IsTrue(state.TryRespec());
            Assert.AreEqual(baseSlots, state.SafeBox.Width);
            Assert.AreEqual(inSafe, state.SafeBox.CountOf(scrap) + state.Storage.CountOf(scrap), "nothing is lost");
            Object.DestroyImmediate(scrap);
        }

        [Test]
        public void Tree_SurvivesSaving()
        {
            var state = new GameState(5000, 0);
            LevelUpTo(state, 8);
            for (int i = 0; i < 3; i++)
                state.TrySpendSkillPoint(TreeSkill.Health);
            state.TrySpendSkillPoint(TreeSkill.Healing);
            state.TrySpendSkillPoint(TreeSkill.Reload);
            state.TryRespec();
            for (int i = 0; i < 4; i++)
                state.TrySpendSkillPoint(TreeSkill.Health);

            GameState copy = GameState.FromSaveData(state.ToSaveData(), Items);
            Assert.AreEqual(4, copy.Tree.Rank(TreeSkill.Health));
            Assert.AreEqual(1, copy.Tree.Respecs);
            Assert.AreEqual(state.FreeSkillPoints, copy.FreeSkillPoints);
        }

        [Test]
        public void OldFiles_GetEveryLevelPointBack()
        {
            SaveData old = new GameState(0, 0).ToSaveData();
            old.treeRanks = null;
            old.treeRespecs = 0;
            old.reloadingBonus = 3;
            old.searchingBonus = 2;
            old.totalXp = 0;
            var leveled = new GameState(0, 0);
            LevelUpTo(leveled, 12);
            old.totalXp = leveled.Profile.TotalXp;

            GameState state = GameState.FromSaveData(old, Items);
            Assert.AreEqual(12, state.Profile.Level);
            Assert.AreEqual(0, state.Tree.Spent);
            Assert.AreEqual(11, state.FreeSkillPoints);
            Assert.AreEqual(1, state.Skills.Level(Skill.Reloading), "old bought levels are refunded as points");
        }
    }
}
