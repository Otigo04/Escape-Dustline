using System.Collections.Generic;
using System.Linq;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // Feedback 0.6.1: too much and too good loot on the early maps, forges without a use, everything unlocked too fast.
    public class LootLevelTests
    {
        const string Root = "Assets/_Project/ScriptableObjects";

        static ContainerDefinition Body(string name) =>
            AssetDatabase.LoadAssetAtPath<ContainerDefinition>($"{Root}/Containers/Container_{name}.asset");

        static List<ItemDefinition> Found(ContainerDefinition box, LootLevel level, LootSource source, LootBonus bonus, int rolls = 400)
        {
            var found = new List<ItemDefinition>();
            for (int seed = 0; seed < rolls; seed++)
                found.AddRange(ContainerLoot.Roll(box.Table, box.MinItems, box.MaxItems, new System.Random(seed), box.Guaranteed, bonus,
                    level: level, source: source).Items.Select(e => e.Item));
            return found;
        }

        [Test]
        public void EveryMap_HasALevel_AndLaterMapsNeverGiveLess()
        {
            LootLevel last = null;
            foreach (RaidMap map in RaidMaps.All)
            {
                LootLevel level = LootLevels.For(map);
                Assert.IsNotNull(level, map.Id);
                Assert.IsNotEmpty(map.Loot, map.Id);
                if (last != null && map.LootLevel == 0)
                    Assert.GreaterOrEqual(level.Number, last.Number, map.Id);
                last = level;
            }
            for (int i = 1; i < LootLevels.All.Count; i++)
            {
                LootLevel a = LootLevels.All[i - 1], b = LootLevels.All[i];
                Assert.AreEqual(i + 1, b.Number);
                Assert.GreaterOrEqual(b.Crate, a.Crate);
                Assert.GreaterOrEqual(b.Body, a.Body);
                Assert.Greater(b.Xp, a.Xp);
                for (int r = 0; r < 6; r++)
                    Assert.GreaterOrEqual(b.Rarity[r], a.Rarity[r]);
            }
            Assert.IsNull(LootLevels.For((RaidMap)null), "no raid map, nothing changed");
            Assert.AreEqual(LootLevels.VeryHard, LootLevels.For(new RaidMap { UnlockLevel = 5, LootLevel = LootLevels.VeryHard }).Number);
        }

        [Test]
        public void FirstMaps_NeverGiveEpicOrLegendary([Values("valeria", "suburbs", "fields")] string id)
        {
            LootLevel level = LootLevels.For(RaidMaps.Get(id));
            Assert.IsFalse(level.Allows(Rarity.Epic));
            Assert.IsFalse(level.Allows(Rarity.Legendary));

            var best = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/LootTables/Loot_Tier3.asset");
            var bonus = new LootBonus(best, 1, 2);
            foreach (string box in new[] { "WeaponCase", "SupplyCrate", "Suitcase", "CorpseRaider" })
                Assert.IsFalse(Found(Body(box), level, box.StartsWith("Corpse") ? LootSource.Body : LootSource.Crate, bonus)
                    .Any(i => LootLevels.Graded(i) && i.Rarity >= Rarity.Epic), box);
            foreach (string boss in new[] { "CorpseWarlord", "CorpseCaptain", "CorpseReaper" })
                Assert.IsFalse(Found(Body(boss), level, LootSource.Boss, bonus).Any(i => LootLevels.Graded(i) && i.Rarity >= Rarity.Epic), boss);
        }

        [Test]
        public void TheWarlord_HasNoDustlineAr_ButHisOwnGun()
        {
            List<string> sure = Body("CorpseWarlord").Guaranteed.Where(e => e.item != null).Select(e => e.item.Id).ToList();
            CollectionAssert.DoesNotContain(sure, "dustline_ar");
            CollectionAssert.Contains(sure, "rattler_smg");
        }

        [Test]
        public void Level_LeavesStacksOut_ButNeverAnEmptyCrate_AndKeepsQuestItems()
        {
            var metal = ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Uncommon, 50, id: "metal");
            var gun = ItemDefinition.CreateRuntime("Gun", ItemCategory.Equipment, Rarity.Legendary, 1, id: "gun", equipSlot: EquipSlot.Weapon);
            var letter = ItemDefinition.CreateRuntime("Letter", ItemCategory.Quest, Rarity.Legendary, 1, id: "q_letter");
            var table = LootTable.CreateRuntime(new[]
            {
                new LootEntry { item = metal, weight = 1f, minCount = 1, maxCount = 3 }, new LootEntry { item = gun, weight = 9f, minCount = 1, maxCount = 1 }
            }, 1, 1);
            int stacks = 0;
            for (int seed = 0; seed < 500; seed++)
            {
                var rolled = new List<ItemStack> { new ItemStack(gun, 1), new ItemStack(gun, 1), new ItemStack(metal, 2), new ItemStack(letter, 1) };
                LootLevels.Apply(rolled, LootLevels.Get(1), LootSource.Crate, 0, table, new System.Random(seed));
                Assert.IsFalse(rolled.Any(s => s.Item == gun));
                Assert.IsTrue(rolled.Any(s => s.Item == letter), "quest items stay");
                stacks += rolled.Count - 1;

                rolled = new List<ItemStack> { new ItemStack(gun, 1) };
                LootLevels.Apply(rolled, LootLevels.Get(1), LootSource.Crate, 0, table, new System.Random(seed));
                Assert.AreEqual(1, rolled.Count);
                Assert.AreSame(metal, rolled[0].Item);
            }
            Assert.AreEqual(3f * LootLevels.Get(1).Crate, stacks / 500f, 0.15f);
            foreach (Object o in new Object[] { metal, gun, letter, table })
                Object.DestroyImmediate(o);
        }

        [Test]
        public void WantedGoods_TurnUp_ButTheBestNeverOnTheFirstMaps()
        {
            var egg = ItemDefinition.CreateRuntime("Egg", ItemCategory.Valuable, Rarity.Legendary, 1, id: "egg", sellValue: 400);
            var wire = ItemDefinition.CreateRuntime("Wire", ItemCategory.Barter, Rarity.Uncommon, 5, id: "wire", sellValue: 8);
            int Hits(ItemDefinition item, int level)
            {
                int hits = 0;
                for (int seed = 0; seed < 2000; seed++)
                    if (ContainerLoot.Roll(null, 0, 0, new System.Random(seed), level: LootLevels.Get(level), wishes: new[] { item }).Items.Any(e => e.Item == item))
                        hits++;
                return hits;
            }
            Assert.IsTrue(LootWishes.Findable(egg) && LootWishes.Findable(wire));
            Assert.AreEqual(LootWishes.CrateChance, Hits(wire, 1) / 2000f, 0.03f);
            Assert.AreEqual(0, Hits(egg, 1));
            Assert.AreEqual(0, Hits(egg, 2));
            Assert.Greater(Hits(egg, 4), 0);
            Object.DestroyImmediate(egg);
            Object.DestroyImmediate(wire);
        }

        [Test]
        public void Recipes_AreTheOnesInForgeRecipes()
        {
            var recipes = Resources.Load<RecipeCatalog>("RecipeCatalog").Recipes.Where(r => r != null).ToList();
            foreach (ForgeRecipes.Recipe data in ForgeRecipes.All)
            {
                CraftingRecipe recipe = recipes.Single(r => r.Output.Id == data.Output);
                string hint = $"{data.Asset} (run Dustline > Build Forge Recipes)";
                Assert.AreEqual(data.Workshop, recipe.Workshop, hint);
                Assert.AreEqual(data.Count, recipe.OutputCount, hint);
                Assert.AreEqual(data.Coins, recipe.CoinCost, hint);
                Assert.AreEqual(data.Seconds, recipe.Seconds, hint);
                CollectionAssert.AreEquivalent(data.Parts, recipe.Ingredients.Select(i => (i.item.Id, i.count)), hint);
            }
        }

        // What it costs to buy everything a recipe asks for is still clearly below the trader's price for rare and better gear.
        [Test]
        public void Forge_IsTheCheapWayToGoodGear()
        {
            foreach (CraftingRecipe recipe in Resources.Load<RecipeCatalog>("RecipeCatalog").Recipes)
            {
                if (recipe == null || !recipe.Output.IsEquipment || recipe.Output.Rarity < Rarity.Rare || recipe.Output.BuyPrice <= 0)
                    continue;
                int cost = recipe.CoinCost + recipe.Ingredients.Sum(i => i.count * Mathf.Max(i.item.BuyPrice, i.item.SellValue));
                Assert.LessOrEqual(cost, recipe.Output.BuyPrice * 0.8f, recipe.Output.Id);
            }
        }

        [Test]
        public void Forge_AsksForALevel_ForBetterThings()
        {
            var metal = ItemDefinition.CreateRuntime("Metal", ItemCategory.Material, Rarity.Uncommon, 50, id: "metal");
            var gun = ItemDefinition.CreateRuntime("Gun", ItemCategory.Equipment, Rarity.Rare, 1, id: "gun", equipSlot: EquipSlot.Weapon);
            CraftingRecipe recipe = CraftingRecipe.CreateRuntime(Workshop.WeaponForge, gun, 1, 0, new Ingredient(metal, 1));
            GameState state = GameState.CreateNew();
            state.StoreItem(metal, 10);
            Assert.AreEqual(CraftResult.ForgeLevel, CraftingService.Start(state, recipe, 1000));
            StringAssert.Contains("3", CraftingService.Describe(CraftResult.ForgeLevel, recipe));

            SaveData data = state.ToSaveData();
            data.buildings.Clear();
            data.buildings.Add(new BaseBuilding.SavedBuilding { id = "weapon_forge", level = CraftingService.RareForge });
            GameState better = GameState.FromSaveData(data, null);
            better.StoreItem(metal, 10);
            Assert.AreEqual(CraftResult.Ok, CraftingService.Start(better, recipe, 1000));
            foreach (Object o in new Object[] { metal, gun, recipe })
                Object.DestroyImmediate(o);
        }

        [Test]
        public void OldFiles_KeepTheirSafeCells()
        {
            SaveData old = SaveData.CreateEmpty();
            old.buildings.Add(new BaseBuilding.SavedBuilding { id = "container", level = 4 });
            GameState loaded = GameState.FromSaveData(old, null);
            Assert.AreEqual(BaseBuilding.BuildingLevels.OldSafeSlots(4), loaded.SafeBox.Width);
            Assert.AreEqual(loaded.SafeBox.Width, GameState.FromSaveData(loaded.ToSaveData(), null).SafeBox.Width);
        }

        [Test]
        public void HiddenPocket_NeedsMoreOfTheBranch_WithEveryRank_AndCanBeMaxed()
        {
            var tree = new SkillTree();
            foreach (TreeSkill skill in new[] { TreeSkill.Looting, TreeSkill.Extraction, TreeSkill.LootLuck })
                for (int i = 0; i < 3; i++)
                    Assert.IsTrue(tree.Raise(skill, 99));
            Assert.IsTrue(tree.Raise(TreeSkill.Inventory, 99));
            Assert.IsFalse(tree.Raise(TreeSkill.Inventory, 99), "the second cell wants two more points in the branch");
            foreach (TreeSkill skill in new[] { TreeSkill.Looting, TreeSkill.Extraction, TreeSkill.LootLuck })
                while (tree.Raise(skill, 99)) { }
            while (tree.Raise(TreeSkill.Inventory, 99)) { }
            Assert.AreEqual(SkillTree.MaxRank, tree.Rank(TreeSkill.Inventory));
        }

        [Test]
        public void PracticeSkills_TakeManyRaids()
        {
            var skills = new PlayerSkills();
            for (int crate = 0; crate < 137; crate++)
                skills.AddSearchingXp(PlayerSkills.XpForOpening + 2 * PlayerSkills.XpForFind(Rarity.Common) + PlayerSkills.XpForFind(Rarity.Uncommon));
            Assert.That(skills.SearchingLevel, Is.InRange(2, 4));
        }

        [Test]
        public void PracticeSkills_GetSlowerWithEveryRank()
        {
            foreach (Skill skill in System.Enum.GetValues(typeof(Skill)))
                for (int level = 2; level < PlayerSkills.MaxLevel; level++)
                    Assert.Greater(PlayerSkills.XpForLevel(skill, level), PlayerSkills.XpForLevel(skill, level - 1), $"{skill} {level}");
        }
    }
}
