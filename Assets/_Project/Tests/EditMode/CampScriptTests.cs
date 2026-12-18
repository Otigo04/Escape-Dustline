using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Hub;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class CampScriptTests
    {
        [Test]
        public void EmptyCamp_StartsWithTheStorage_AndWaitsUntilItStands()
        {
            Assert.AreEqual(CampStep.Storage, CampScript.Advance(CampStep.Storage, id => false, false));
            Assert.AreEqual(CampStep.OpenStorage, CampScript.Advance(CampStep.Storage, id => id == "storage", false));
        }

        [Test]
        public void ActionSteps_OnlyMoveOnOnce_AndBuiltBuildingsAreSkipped()
        {
            var built = new HashSet<string> { "storage", "weapon_forge" };
            // opening the storage skips the forge that already stands, but not the crafting after it
            Assert.AreEqual(CampStep.Craft, CampScript.Advance(CampStep.OpenStorage, built.Contains, true));
            Assert.AreEqual(CampStep.Craft, CampScript.Advance(CampStep.Craft, built.Contains, false));
            Assert.AreEqual(CampStep.ArmorForge, CampScript.Advance(CampStep.Craft, built.Contains, true));
            Assert.AreEqual(CampStep.Done, CampScript.Advance(CampStep.Raid, built.Contains, true));
        }

        [Test]
        public void EveryStep_HasABuildingOrAPlace_AndEveryBuildingExists()
        {
            var catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            for (CampStep step = CampStep.Storage; step < CampStep.Done; step++)
            {
                string id = CampScript.BuildingFor(step);
                if (id != null)
                    Assert.IsTrue(catalog.TryGetDefinition(id, out _), id);
                else
                    Assert.AreNotEqual(HubPlace.None, CampScript.PlaceFor(step), step.ToString());
            }
        }
    }
}
