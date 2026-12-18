using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class HubLayoutTests
    {
        [Test]
        public void Obstacles_BlockPlacement_AndDoNotOverlapEachOther()
        {
            IReadOnlyList<RectInt> obstacles = HubLayout.Obstacles;
            // one strip per fixed structure
            Assert.AreEqual(HubLayout.Structures.Length, obstacles.Count);

            for (int i = 0; i < obstacles.Count; i++)
                for (int j = i + 1; j < obstacles.Count; j++)
                    Assert.IsFalse(obstacles[i].Overlaps(obstacles[j]), $"obstacles {i} and {j} overlap");

            var crate = DecorationDefinition.CreateRuntime("crate", "Crate", 1, 1);
            var catalog = PlaceableCatalog.CreateRuntime(new BuildingDefinition[0], new[] { crate });
            var layout = new BaseLayout(32, 32, catalog);
            layout.SetObstacles(obstacles);
            layout.AddOwned("crate", 1);

            RectInt blocked = obstacles[0];
            Assert.AreEqual(PlacementResult.Overlap, layout.Check("crate", blocked.x + 1, blocked.y + 1, 0));
            Assert.AreEqual(PlacementResult.Ok, layout.Check("crate", 1, 1, 0));
        }

        [Test]
        public void SpawnPoint_IsFree_AndEveryStaffMemberHasABuilding()
        {
            var spawn = new Vector2Int(Mathf.FloorToInt(HubLayout.SpawnPoint.x), Mathf.FloorToInt(HubLayout.SpawnPoint.z));
            foreach (RectInt area in HubLayout.Obstacles)
                Assert.IsFalse(area.Contains(spawn));

            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            foreach (HubLayout.Npc npc in HubLayout.Staff)
            {
                bool found = false;
                foreach (BuildingDefinition b in catalog.Buildings)
                    found |= HubPlaceInfo.ForBuilding(b.Id) == npc.Place;
                Assert.IsTrue(found, $"{npc.Id} has no building");
            }
        }

        [Test]
        public void Structures_AndNpcs_StayInsideThePlot()
        {
            foreach (RectInt r in HubLayout.Obstacles)
            {
                Assert.GreaterOrEqual(r.xMin, 0);
                Assert.GreaterOrEqual(r.yMin, 0);
                Assert.LessOrEqual(r.xMax, PlaceableCatalog.DefaultPlotWidth);
                Assert.LessOrEqual(r.yMax, PlaceableCatalog.DefaultPlotDepth);
            }

            foreach (HubLayout.Npc npc in HubLayout.Npcs)
            {
                bool found = false;
                foreach (HubLayout.Structure s in HubLayout.Structures)
                    found |= s.Place == npc.Place;
                Assert.IsTrue(found, $"{npc.Id} has no structure");
            }
        }

        [Test]
        public void RealCatalog_EveryBuildingFitsOnItsDefaultCell()
        {
            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            Assert.IsNotNull(catalog);
            BaseLayout layout = catalog.CreateStartLayout();

            Assert.AreEqual(0, layout.Objects.Count, "a new camp is empty");
            foreach (BuildingDefinition b in catalog.Buildings)
            {
                Assert.IsTrue(layout.AddOwned(b.Id, 1), b.Id);
                Assert.AreEqual(PlacementResult.Ok, layout.TryPlace(b.Id, b.DefaultX, b.DefaultZ, b.DefaultRotation, out _), b.Id);
            }
        }

        [Test]
        public void HubPlaces_CoverEveryBuilding_AndHaveTexts()
        {
            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            foreach (BuildingDefinition b in catalog.Buildings)
                Assert.AreNotEqual(HubPlace.None, HubPlaceInfo.ForBuilding(b.Id), b.Id);

            foreach (HubPlace place in System.Enum.GetValues(typeof(HubPlace)))
            {
                if (place == HubPlace.None)
                    continue;
                Assert.IsNotEmpty(HubPlaceInfo.Title(place));
                Assert.IsNotEmpty(HubPlaceInfo.Action(place));
            }
        }

        [Test]
        public void RaidRewards_DeathGivesKillsPlusConsolation_ExtractionAddsBonusAndLootValue()
        {
            ItemDefinition watch = ItemDefinition.CreateRuntime("Watch", ItemCategory.Valuable, Rarity.Rare, 5, "watch", 200);
            var items = new List<ItemStack> { new ItemStack(watch, 2) };

            Assert.AreEqual(2 * RaidRewards.XpPerKill + RaidRewards.XpSurviveConsolation, RaidRewards.Xp(RaidState.Died, 2, items));
            Assert.AreEqual(RaidRewards.XpExtractBonus + 400 / RaidRewards.LootValueDivisor, RaidRewards.Xp(RaidState.Extracted, 0, items));
            Assert.AreEqual(RaidRewards.XpExtractBonus, RaidRewards.Xp(RaidState.Extracted, 0, null));
        }

        [Test]
        public void ModelsAndIcons_AreAssigned()
        {
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            foreach (ItemDefinition item in items.Items)
            {
                Assert.IsNotNull(item.WorldModel, $"{item.Id} has no model");
                Assert.IsNotNull(item.Icon, $"{item.Id} has no icon");
            }

            var config = Resources.Load<HubConfig>("HubConfig");
            Assert.IsNotNull(config);
            Assert.IsNotNull(config.CharacterModel);
            foreach (HubLayout.Structure s in HubLayout.Structures)
                Assert.IsNotNull(config.StructureModel(s.ModelKey), s.ModelKey);

            var placeables = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            foreach (BuildingDefinition b in placeables.Buildings)
                Assert.IsNotNull(b.Model, b.Id);
            foreach (DecorationDefinition d in placeables.Decorations)
                Assert.IsNotNull(d.Model, d.Id);
        }
    }
}
