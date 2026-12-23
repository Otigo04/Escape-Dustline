using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.Tests
{
    // The plan of Old Tungelheim, without a scene. What stands in the houses and who waits there: OldTownContentTests.
    public class OldTownLayoutTests
    {
        // nothing stands in anything else, before a door or in a lane, and every start, exit, quest place, container and post
        // can be reached, on every storey
        [Test]
        public void TheWholePlan_HasNoProblems()
        {
            List<string> problems = OldTownCheck.Problems();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void EveryHouse_HasAModelOfItsSize_AndAFront()
        {
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
            {
                Layout.HouseLook look = Layout.LookOf(h.Id);
                Vector3 size = OldTownKit.Info(look.Model).Size;
                // eaves and window sills reach a little over the walls
                Assert.That(size.x, Is.InRange(h.Area.width, h.Area.width + 1.4f), h.Id);
                Assert.That(size.z, Is.InRange(h.Area.height, h.Area.height + 1.4f), h.Id);
                Assert.IsTrue(OldTownKit.Has(look.Front), h.Id + " " + look.Front);
            }
            Assert.AreEqual(OldTownPlan.Houses.Length, Layout.HouseLooks.Select(l => l.Id).Distinct().Count());
        }

        // only house D (east side) and house E (west side) have pieces of railing where awnings and lines leave
        [Test]
        public void HousesAtTheMarket_OpenTowardsIt()
        {
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                foreach (Vector3 end in new[] { link.From, link.To })
                {
                    if (link.Kind != OldTownPlan.LinkKind.Awning && link.Kind != OldTownPlan.LinkKind.Zipline || Layout.LevelOf(end) != 2)
                        continue;
                    string house = OldTownPlan.HouseAt(end.x, end.z)?.Id;
                    Assert.IsNotNull(house, link.Id);
                    Assert.AreEqual(end.x < 0f ? "Town_House_D" : "Town_House_E", Layout.LookOf(house).Model, link.Id);
                }
        }

        [Test]
        public void HourVaults_LieBehindTheirDoors()
        {
            Assert.AreEqual(OldTownPlan.HourDoors.Length, Layout.HourVaults.Length);
            for (int i = 0; i < Layout.HourVaults.Length; i++)
            {
                Layout.Vault vault = Layout.HourVaults[i];
                Assert.AreEqual(OldTownPlan.HourDoors[i], vault.Door, vault.Id);
                Assert.IsTrue(vault.Area.Contains(Layout.Flat(vault.Loot)), vault.Id);
                Assert.IsTrue(Layout.Containers.Any(c => c.Level == 0 && vault.Area.Contains(new Vector2(c.X, c.Z))), vault.Id + " holds nothing");
            }
            // the event stocks these
            foreach (Layout.Vault vault in Layout.Shutters)
                Assert.IsFalse(Layout.Containers.Any(c => c.Level == 0 && vault.Area.Contains(new Vector2(c.X, c.Z))), vault.Id);
        }

        // the events copy them
        [Test]
        public void ACrateAndAWeaponCase_AreThere()
        {
            foreach (string kind in new[] { "SupplyCrate", "WeaponCase" })
                Assert.IsTrue(Layout.Containers.Any(c => c.Model == kind), kind);
        }

        [Test]
        public void Ids_AreUnique()
        {
            foreach (var ids in new[] { Layout.Squads.Select(s => s.Id), Layout.Exits.Select(e => e.Id), Layout.QuestPlaces.Select(p => p.Id), Layout.Landmarks.Select(m => m.Id), Layout.Vaults().Select(v => v.Id), OldTownPlan.Links.Select(l => l.Id) })
                CollectionAssert.AllItemsAreUnique(ids.ToArray());
        }

        [Test]
        public void Storeys_AreFourMetersApart()
        {
            Assert.AreEqual(OldTownPlan.RoofLevel, Storeys.Height * 2f, 0.001f);
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                Assert.AreEqual(2, Layout.LevelOf(link.From), link.Id);
        }

        [Test]
        public void EveryModel_IsThere_AndMeasured()
        {
            IEnumerable<string> pieces = Layout.HouseLooks.SelectMany(l => new[] { l.Model, l.Front }).Concat(Layout.Landmarks.Select(m => m.Model)).Concat(Layout.Props.Concat(Layout.Barricades).Concat(Layout.TunnelColumns).Select(p => p.Piece))
                .Concat(Layout.FacadeRows.Concat(Layout.Skyline).Select(r => r.Model)).Concat(OldTownContent.Needed)
                .Concat(new[] { "Town_RoofStair", "Town_Bridge_4", "Town_Bridge_10", "Town_HallColumn", "Town_FallenBell", "Town_Tunnel_8", "Town_Tunnel_End", "Town_Platform_8", "Town_Track_8", "Town_HourDoor" });
            string[] missing = pieces.Distinct().Where(p => !File.Exists(OldTownKit.PathOf(p)) || !OldTownMeasures.Models.ContainsKey(p)).ToArray();
            Assert.IsEmpty(missing, "no model, or run tools/oldtown_measures.py: " + string.Join(", ", missing));
        }

        [Test]
        public void TheBoss_WaitsInTheHall()
        {
            Layout.Squad boss = Layout.Squads.Single(s => s.Boss);
            Assert.AreEqual(OldTownPlan.BossHome, boss.Position);
            Assert.IsTrue(boss.Members.Any(m => m.Prefab == EnemyRoster.Bullnuss));
        }
    }
}
