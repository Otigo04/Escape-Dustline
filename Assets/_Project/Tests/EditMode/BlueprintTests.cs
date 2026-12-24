using System.Collections.Generic;
using System.Linq;
using Dustline.BaseBuilding;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Blueprints: learned once at the right forge, kept for good, and none without a use.
    public class BlueprintTests
    {
        readonly List<Object> made = new List<Object>();
        ItemDefinition paper, bottle, cloth;
        CraftingRecipe recipe;
        ItemCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            paper = Keep(ItemDefinition.CreateRuntime("Blueprint: Molotov", ItemCategory.Blueprint, Rarity.Uncommon, 1, id: "bp_molotov"));
            bottle = Keep(ItemDefinition.CreateRuntime("Molotov", ItemCategory.Throwable, Rarity.Uncommon, 5, id: "fire_bottle"));
            cloth = Keep(ItemDefinition.CreateRuntime("Cloth", ItemCategory.Material, Rarity.Common, 50, id: "cloth"));
            recipe = Keep(CraftingRecipe.CreateRuntime(Workshop.WeaponForge, bottle, 2, 0, new Ingredient(cloth, 1)));
            catalog = Keep(ItemCatalog.CreateRuntime(paper, bottle, cloth));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in made)
                Object.DestroyImmediate(o);
            made.Clear();
        }

        T Keep<T>(T o) where T : Object
        {
            made.Add(o);
            return o;
        }

        // A camp with this weapon forge, one blueprint and some cloth.
        GameState Camp(int forge)
        {
            GameState state = At(GameState.CreateNew().ToSaveData(), "weapon_forge", forge, catalog);
            state.StoreItem(paper, 1);
            state.StoreItem(cloth, 10);
            return state;
        }

        static GameState At(SaveData data, string building, int level, ItemCatalog items)
        {
            data.buildings.RemoveAll(b => b.id == building);
            data.buildings.Add(new SavedBuilding { id = building, level = level });
            return GameState.FromSaveData(data, items);
        }

        LearnResult Learn(GameState state) =>
            Blueprints.Learn(state, state.Storage, state.Storage.Entries.FirstOrDefault(e => e.Item == paper));

        [Test]
        public void WithoutTheLevel_ItWaitsInTheStorage()
        {
            GameState state = Camp(1);
            Assert.AreEqual(LearnResult.ForgeLevel, Learn(state));
            Assert.AreEqual(1, state.CountOwned(paper), "nothing is used up");
            Assert.IsNull(Blueprints.Learnable(state));
            Assert.AreEqual("Weapon Forge level 2", Blueprints.Requirement(Blueprints.Of(paper)));
            Assert.AreEqual(CraftResult.Blueprint, CraftingService.Check(state, recipe));
        }

        [Test]
        public void Learning_UsesItUp_AndOpensTheRecipe()
        {
            GameState state = Camp(2);
            Assert.AreEqual(CraftResult.Blueprint, CraftingService.Start(state, recipe, 1000), "not before it is learned");
            Assert.AreSame(paper, Blueprints.Learnable(state));
            Assert.AreSame(paper, Blueprints.Learnable(state, "weapon_forge"));
            Assert.IsNull(Blueprints.Learnable(state, "armor_forge"));

            Assert.AreEqual(LearnResult.Ok, Learn(state));
            Assert.AreEqual(0, state.CountOwned(paper));
            Assert.IsNull(Blueprints.Learnable(state));
            Assert.AreEqual(CraftResult.Ok, CraftingService.Start(state, recipe, 1000));
        }

        [Test]
        public void ASecondOne_IsOnlyForSale()
        {
            GameState state = Camp(2);
            Learn(state);
            state.StoreItem(paper, 1);
            Assert.AreEqual(LearnResult.AlreadyKnown, Learn(state));
            Assert.AreEqual(1, state.CountOwned(paper));
            Assert.IsFalse(Blueprints.WorthKeeping(state, paper));
        }

        [Test]
        public void SellEverything_KeepsWhatCanStillBeLearned()
        {
            Dealer scrapper = Dealers.For("scrap_dealer");
            GameState state = Camp(2);
            Assert.IsTrue(Dealers.Accepts(scrapper, paper));
            Dealers.SellAll(state, scrapper);
            Assert.AreEqual(1, state.CountOwned(paper));
            Learn(state);
            state.StoreItem(paper, 1);
            Dealers.SellAll(state, scrapper);
            Assert.AreEqual(0, state.CountOwned(paper));
        }

        [Test]
        public void Knowledge_SurvivesSavingAndLoading()
        {
            GameState state = Camp(2);
            Learn(state);
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData()));
            GameState loaded = GameState.FromSaveData(data, catalog);
            CollectionAssert.AreEquivalent(new[] { "bp_molotov" }, loaded.KnownBlueprints);
            Assert.AreEqual(CraftResult.Ok, CraftingService.Check(loaded, recipe));
        }

        [Test]
        public void ANewGame_KnowsNothing()
        {
            GameState state = GameState.CreateNew();
            Assert.IsEmpty(state.KnownBlueprints);
            Assert.IsEmpty(GameState.FromSaveData(state.ToSaveData(), catalog).KnownBlueprints);
        }

        [Test]
        public void AnOldFile_KeepsWhatItCouldMake()
        {
            SaveData data = GameState.CreateNew().ToSaveData();
            data.blueprints = null;
            data.blueprintsVersion = 0;
            CollectionAssert.AreEquivalent(new[] { "bp_crossbow", "bp_tripwire" }, At(data, "weapon_forge", 1, catalog).KnownBlueprints);

            data.blueprintsVersion = 0;
            GameState far = At(data, "weapon_forge", 6, catalog);
            CollectionAssert.AreEquivalent(new[] { "bp_crossbow", "bp_tripwire", "bp_suppressor", "bp_drum_mag", "bp_thermal" }, far.KnownBlueprints);
            Assert.IsFalse(far.KnowsBlueprint("bp_molotov"), "nobody could make it before");
        }

        [Test]
        public void AnOldFile_KeepsWhatItOwns()
        {
            var gun = Keep(ItemDefinition.CreateRuntime("Longshot", ItemCategory.Equipment, Rarity.Legendary, 1, id: "longshot", equipSlot: EquipSlot.Weapon));
            ItemCatalog items = Keep(ItemCatalog.CreateRuntime(gun));
            GameState state = GameState.CreateNew();
            state.StoreItem(gun, 1);
            SaveData data = state.ToSaveData();
            data.blueprintsVersion = 0;
            Assert.IsTrue(GameState.FromSaveData(data, items).KnowsBlueprint("bp_longshot"));
        }

        // A quest that was done before blueprints existed pays as soon as they do.
        [Test]
        public void OwedBlueprints_ArePaidOut()
        {
            GameState state = GameState.CreateNew();
            state.QuestsSave.owed.Add(new SavedOwed { item = "bp_molotov", count = 1 });
            var pack = new QuestPack();
            QuestRuntime.For(state, pack, catalog).Refresh();
            Assert.AreEqual(1, state.CountOwned(paper));
            Assert.AreEqual(0, state.QuestsSave.owed.Count);
        }

        // ---------- the plan ----------

        [Test]
        public void EveryBlueprint_HasAFunction()
        {
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            var ids = BlueprintPlan.All.Select(b => b.Item.Id).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
            Assert.AreEqual(ids.Count, BlueprintPlan.All.Select(b => b.Output).Distinct().Count());
            foreach (BlueprintPlan.Blueprint plan in BlueprintPlan.All)
            {
                ForgeRecipes.Recipe data = ForgeRecipes.All.SingleOrDefault(r => r.Output == plan.Output);
                Assert.IsNotNull(data.Output, plan.Item.Id + " has no recipe");
                Assert.AreEqual(plan.Workshop, data.Workshop, plan.Item.Id);
                Assert.That(plan.Level, Is.InRange(1, BuildingLevels.MaxLevel), plan.Item.Id);
                Assert.IsTrue(items.TryGet(plan.Output, out ItemDefinition output), plan.Output);
                foreach (var (id, count) in data.Parts)
                    Assert.IsTrue(items.TryGet(id, out _) && count > 0, $"{plan.Item.Id}: {id}");
                StringAssert.Contains(Blueprints.Requirement(plan), plan.Item.About);
                Assert.AreEqual(ItemCategory.Blueprint, plan.Item.Category);
                Assert.IsNotEmpty(plan.Source);
                Assert.IsFalse(EconomyContent.Planned.Any(p => p.id == plan.Item.Id), plan.Item.Id);
            }
        }

        [Test]
        public void EveryBlueprintOfAQuest_IsInThePlan_AndEveryOneCanBeHad()
        {
            var given = new HashSet<string>();
            foreach (QuestDef q in QuestRuntime.Pack.quests)
                foreach (QuestReward r in new[] { q.reward }.Concat(q.choices.Select(c => c.reward)))
                    foreach (QuestItemCount item in r.items)
                        if (item.item.StartsWith("bp_"))
                            given.Add(item.item);
            CollectionAssert.IsSubsetOf(given, BlueprintPlan.All.Select(b => b.Item.Id));
            foreach (BlueprintPlan.Blueprint plan in BlueprintPlan.All)
                Assert.IsTrue(given.Contains(plan.Item.Id) || BlueprintPlan.Shelves.Any(s => s.item == plan.Item.Id && plan.Item.Buy > 0), plan.Item.Id);
        }

        [Test]
        public void Loot_HoldsFew()
        {
            foreach (var (table, item, percent) in BlueprintPlan.Loot)
            {
                Assert.IsTrue(BlueprintPlan.All.Any(b => b.Item.Id == item), item);
                Assert.IsTrue(EconomyContent.Loot.Any(s => s.Table == table), table + " is not mixed by EconomyLoot");
                Assert.That(percent, Is.InRange(1, 5), table);
            }
            Assert.IsTrue(LootLevels.Graded(paper), "the level of the map thins them out");
        }

        [Test]
        public void Assets_AreBuiltFromThePlan()
        {
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            if (!items.TryGet("bp_molotov", out _))
                Assert.Ignore("run Dustline > Build Blueprints first");
            foreach (BlueprintPlan.Blueprint plan in BlueprintPlan.All)
            {
                Assert.IsTrue(items.TryGet(plan.Item.Id, out ItemDefinition item), plan.Item.Id);
                Assert.IsNotNull(item.Icon, plan.Item.Id);
                Assert.AreEqual(ItemCategory.Blueprint, item.Category);
                Assert.AreEqual(plan.Item.Sell, item.SellValue);
                Assert.AreEqual(plan.Item.About, item.Description);
            }
            Assert.IsTrue(items.TryGet("scope_thermal", out ItemDefinition thermal));
            Assert.AreEqual(7500, thermal.BuyPrice);
        }
    }
}
