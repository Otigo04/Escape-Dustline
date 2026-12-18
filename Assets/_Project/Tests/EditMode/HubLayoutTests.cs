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
            // one strip per fixed structure, plus the cells of the scenery props (HubLayout.DecorAreas)
            Assert.AreEqual(HubLayout.Structures.Length + HubLayout.DecorAreas.Length, obstacles.Count);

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
        public void DecorAreas_StayInsideThePlot()
        {
            foreach (RectInt area in HubLayout.DecorAreas)
            {
                Assert.GreaterOrEqual(area.xMin, 0);
                Assert.GreaterOrEqual(area.yMin, 0);
                Assert.LessOrEqual(area.xMax, PlaceableCatalog.DefaultPlotWidth);
                Assert.LessOrEqual(area.yMax, PlaceableCatalog.DefaultPlotDepth);
                // the player must still be able to spawn
                Assert.IsFalse(area.Contains(new Vector2Int(Mathf.FloorToInt(HubLayout.SpawnPoint.x), Mathf.FloorToInt(HubLayout.SpawnPoint.z))));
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
        public void RealCatalog_StartLayout_PlacesEveryBuildingOnItsDefaultCell()
        {
            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            Assert.IsNotNull(catalog);
            BaseLayout layout = catalog.CreateStartLayout();

            foreach (BuildingDefinition b in catalog.Buildings)
            {
                Assert.AreEqual(1, layout.PlacedCount(b.Id), b.Id);
                bool atDefault = false;
                foreach (PlacedObject o in layout.Objects)
                    if (o.definitionId == b.Id)
                        atDefault = o.x == b.DefaultX && o.z == b.DefaultZ;
                Assert.IsTrue(atDefault, $"{b.Id} was moved from its default cell");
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
