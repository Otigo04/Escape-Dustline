using System.Collections.Generic;
using System.Linq;
using Dustline.Loot;
using Dustline.Player;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What the grenade button throws, with the real grenades of the game.
    public class GrenadeSelectionTests
    {
        static List<ItemDefinition> Kinds() =>
            Resources.Load<ItemCatalog>("ItemCatalog").Items.Where(i => i != null && i.Grenade != null).ToList();

        [Test]
        public void TheChoiceIsThrown_AndFallsBackWhenItIsUsedUp()
        {
            List<ItemDefinition> kinds = Kinds();
            Assert.GreaterOrEqual(kinds.Count, 3);
            var grid = new GridInventory(8, 8);
            var selection = new GrenadeSelection();
            Assert.IsNull(selection.Current(grid));

            grid.Add(kinds[0], 1);
            grid.Add(kinds[1], 1);
            Assert.AreSame(kinds[0], selection.Current(grid).Item, "automatic: the first");
            selection.Choose(kinds[1]);
            Assert.AreSame(kinds[1], selection.Current(grid).Item);
            grid.TakeFrom(selection.Current(grid), 1);
            Assert.AreSame(kinds[0], selection.Current(grid).Item, "used up: the other kind");
            grid.Add(kinds[1], 1);
            Assert.AreSame(kinds[1], selection.Current(grid).Item, "found again: the choice is back");
        }

        [Test]
        public void EveryKindIsListedOnce_WithItsOwnLabel()
        {
            var grid = new GridInventory(10, 10);
            List<ItemDefinition> kinds = Kinds();
            foreach (ItemDefinition kind in kinds)
                grid.Add(kind, 2);
            var listed = new List<HealSelection.Kind>();
            GrenadeSelection.List(grid, listed);
            CollectionAssert.AreEquivalent(kinds, listed.Select(k => k.Item));
            Assert.IsTrue(listed.All(k => k.Count == 2));
            Assert.AreEqual(2 * kinds.Count, GrenadeSelection.CountOf(grid));
            Assert.AreEqual(kinds.Count, kinds.Select(k => GrenadeSelection.LabelOf(k.Grenade)).Distinct().Count());
        }
    }
}
