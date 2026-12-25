using System.Collections.Generic;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // "Found in" of the item card: always from the loot tables the game really uses.
    public class LootSourcesTests
    {
        static ItemDefinition Get(string id)
        {
            Assert.IsTrue(Resources.Load<ItemCatalog>("ItemCatalog").TryGet(id, out ItemDefinition item), id);
            return item;
        }

        // A new crate or body has to be entered in Resources/LootSources.asset, else the card does not know it.
        [Test]
        public void EveryContainer_IsListedOnce()
        {
            LootSources sources = LootSources.Load();
            Assert.IsNotNull(sources);
            var listed = new List<ContainerDefinition>();
            foreach (LootSources.Place place in sources.Places)
            {
                Assert.IsNotNull(place.container);
                Assert.IsFalse(listed.Contains(place.container), place.container.Id);
                listed.Add(place.container);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:ContainerDefinition", new[] { "Assets/_Project/ScriptableObjects/Containers" }))
            {
                var container = AssetDatabase.LoadAssetAtPath<ContainerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsTrue(listed.Contains(container), container.Id);
            }
        }

        [Test]
        public void MapIds_AreRealMaps()
        {
            foreach (LootSources.Place place in LootSources.Load().Places)
            {
                if (string.IsNullOrEmpty(place.maps))
                    continue;
                foreach (string id in place.maps.Split(','))
                    Assert.IsTrue(System.Array.Exists(RaidMaps.All, m => m.Id == id), id);
            }
        }

        // The two of Paul's picture, and a trophy only a boss has.
        [Test]
        public void Where_NamesRealPlaces()
        {
            LootSources sources = LootSources.Load();
            StringAssert.Contains("Suitcase", sources.Where(Get("matchbox")));
            StringAssert.StartsWith("Tool Cabinet (", sources.Where(Get("rusty_bolts")));
            StringAssert.Contains("Toolbox", sources.Where(Get("rusty_bolts")));
            StringAssert.Contains("Warlord", sources.Where(Get("warlord_crown")));
        }

        [Test]
        public void EveryNamedPlace_ReallyHoldsTheItem()
        {
            LootSources sources = LootSources.Load();
            foreach (ItemDefinition item in Resources.Load<ItemCatalog>("ItemCatalog").Items)
            {
                if (item == null)
                    continue;
                string where = sources.Where(item);
                Assert.LessOrEqual(where.Split(new[] { ", " }, System.StringSplitOptions.None).Length, 5, where);
                bool any = false;
                foreach (LootSources.Place place in sources.Places)
                    any |= LootSources.Expected(place.container, item) > 0f;
                Assert.AreEqual(any, where.Length > 0, item.Id);
            }
        }

        [Test]
        public void UnknownItem_SaysSo()
        {
            ItemDefinition item = ItemDefinition.CreateRuntime("Nowhere", ItemCategory.Material, Rarity.Common, 1);
            Assert.AreEqual("", LootSources.Load().Where(item));
            Assert.AreEqual("Not found in normal crates", ItemInfoCard.FoundText(LootSources.Load(), item));
        }

        [Test]
        public void OwnedText_KeepsStorageAndBackpackApart()
        {
            var state = new GameState(0, 0);
            ItemDefinition bolts = Get("rusty_bolts");
            Assert.AreEqual("0 of 2 in your storage", ItemInfoCard.OwnedText(state, bolts, 2));
            state.Storage.Add(bolts, 1);
            state.Backpack.Add(bolts, 1);
            Assert.AreEqual("1 of 2 in your storage, 1 in your backpack", ItemInfoCard.OwnedText(state, bolts, 2));
        }
    }
}
