using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Build 5: denser maps, small containers, interior clutter and content that only some raids have (RaidVariety).
    public class MapDensityTests
    {
        // ----- RaidVariety -----

        static readonly MapVariant[] Sample =
        {
            new MapVariant("camp", 0.5f), new MapVariant("block", 0.25f),
            new MapVariant("stash_a", 1f, "stash"), new MapVariant("stash_b", 3f, "stash"), new MapVariant("never", 0f),
        };

        [Test]
        public void Variety_SameSeedSameRaid()
        {
            for (int seed = 0; seed < 50; seed++)
                CollectionAssert.AreEquivalent(RaidVariety.Roll(Sample, seed), RaidVariety.Roll(Sample, seed));
        }

        [Test]
        public void Variety_ExactlyOneOfAGroup_AndChancesHold()
        {
            int camp = 0, block = 0, b = 0;
            const int runs = 4000;
            for (int seed = 0; seed < runs; seed++)
            {
                HashSet<string> active = RaidVariety.Roll(Sample, seed);
                Assert.AreEqual(1, active.Count(id => id.StartsWith("stash")), "one stash, never none, never two");
                Assert.IsFalse(active.Contains("never"));
                camp += active.Contains("camp") ? 1 : 0;
                block += active.Contains("block") ? 1 : 0;
                b += active.Contains("stash_b") ? 1 : 0;
            }

            Assert.That(camp / (float)runs, Is.InRange(0.45f, 0.55f));
            Assert.That(block / (float)runs, Is.InRange(0.2f, 0.3f));
            Assert.That(b / (float)runs, Is.InRange(0.7f, 0.8f), "weights 1 : 3");
        }

        [Test]
        public void Variety_DifferentSeeds_GiveDifferentRaids()
        {
            var seen = new HashSet<string>();
            for (int seed = 0; seed < 40; seed++)
                seen.Add(string.Join(",", RaidVariety.Roll(ValeriaLayout.Variants, seed).OrderBy(x => x)));
            Assert.That(seen.Count, Is.GreaterThan(15), "no two raids alike");
        }

        [Test]
        public void SmallContainers_NeverRollTheZoneBonus()
        {
            Assert.AreEqual(0, RaidVariety.BonusTier("AmmoCan", 2));
            Assert.AreEqual(0, RaidVariety.BonusTier("Footlocker", 3));
            Assert.AreEqual(0, RaidVariety.BonusTier("ScrapPile", 1));
            Assert.AreEqual(2, RaidVariety.BonusTier("SupplyCrate", 2));
            foreach (string model in RaidVariety.SmallContainers)
                Assert.IsNotNull(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Containers/Container_{model}.prefab"),
                    model + ": run Dustline > Build Small Containers");
        }

        // ----- InteriorPlanner -----

        [Test]
        public void Interior_AlongTheWalls_OutOfTheDoorLane_OffFurniture()
        {
            var size = new Vector2(9f, 8f);
            var blocked = new List<Rect> { new Rect(-4f, -3.6f, 2f, 1.4f), new Rect(-0.85f, -0.85f, 1.7f, 1.7f) };
            var wanted = new List<InteriorPlanner.Piece>
            {
                new InteriorPlanner.Piece("Crates_Stack", 2.2f, 1.3f), new InteriorPlanner.Piece("Mattress", 2.1f, 1.6f),
                new InteriorPlanner.Piece("JerryCans", 1.3f, 0.8f), new InteriorPlanner.Piece("Fridge_Dumped", 0.9f, 0.8f),
            };
            for (int seed = 0; seed < 30; seed++)
            {
                List<InteriorPlanner.Placement> plan = InteriorPlanner.Plan(size, blocked, wanted, new System.Random(seed));
                Assert.That(plan.Count, Is.GreaterThanOrEqualTo(3), "a 9 x 8 room has room for three");
                float hx = size.x * 0.5f - InteriorPlanner.WallInset, hz = size.y * 0.5f - InteriorPlanner.WallInset;
                for (int i = 0; i < plan.Count; i++)
                {
                    Rect a = plan[i].Area;
                    Assert.That(a.xMin >= -hx - 0.01f && a.xMax <= hx + 0.01f && a.yMin >= -hz - 0.01f && a.yMax <= hz + 0.01f, plan[i].Name + " leaves the room");
                    Assert.IsFalse(a.Overlaps(new Rect(-InteriorPlanner.DoorLane * 0.5f, 0f, InteriorPlanner.DoorLane, hz)), plan[i].Name + " in the door lane");
                    foreach (Rect b in blocked)
                        Assert.IsFalse(a.Overlaps(b), plan[i].Name + " on furniture");
                    for (int j = i + 1; j < plan.Count; j++)
                        Assert.IsFalse(a.Overlaps(plan[j].Area), "two pieces on each other");
                    // against a wall: one side touches the inset line
                    bool atWall = Mathf.Abs(a.xMin + hx) < 0.01f || Mathf.Abs(a.xMax - hx) < 0.01f || Mathf.Abs(a.yMin + hz) < 0.01f || Mathf.Abs(a.yMax - hz) < 0.01f;
                    Assert.IsTrue(atWall, plan[i].Name + " stands in the middle of the room");
                }
            }
        }

        [Test]
        public void Interior_CountGrowsWithTheRoom_AndEveryThemeIsKitPieces()
        {
            Assert.AreEqual(1, InteriorPlanner.CountFor(new Vector2(3f, 3f)));
            Assert.That(InteriorPlanner.CountFor(new Vector2(9f, 8f)), Is.InRange(5, 8));
            Assert.AreEqual(6, InteriorPlanner.CountFor(new Vector2(28f, 14f)));
            foreach (string theme in new[] { "House", "Ruin", "Barn", "Church", "School", "Gym", "Pub", "Bakery", "Supermarket", "GasStation", "Villa", "VillaLarge" })
                foreach (string piece in InteriorPlanner.Theme(theme))
                    Assert.IsTrue(ValeriaKit.Known(piece), $"{theme}: {piece}");
        }

        // ----- Valeria -----

        [Test]
        public void Valeria_EveryEnterableBuilding_HoldsAContainerInEveryRaid()
        {
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures.Where(s => s.Enterable))
                Assert.IsTrue(ValeriaLayout.Containers.Any(c => c.Variant == null && s.Inside(c.Position, 0f)), s.Id);
        }

        [Test]
        public void Valeria_MoreToSearch_MostlySmallFinds()
        {
            ValeriaLayout.ContainerSpot[] all = ValeriaLayout.Containers;
            Assert.That(all.Length, Is.GreaterThanOrEqualTo(65), "2-3x the 27 of Build 4 (with the variants)");
            Assert.That(all.Count(c => c.Variant == null), Is.GreaterThanOrEqualTo(50));
            Assert.That(all.Count(c => RaidVariety.IsSmall(c.Model)), Is.GreaterThanOrEqualTo(18), "small finds");
            Assert.That(all.Count(c => c.Model == "WeaponCase"), Is.LessThanOrEqualTo(4), "not more of the best loot");
            Assert.That(ValeriaLayout.Structures.Length, Is.GreaterThanOrEqualTo(20));
        }

        [Test]
        public void Valeria_VariantsAreUsed_AndEveryTagHasAVariant()
        {
            var ids = new HashSet<string>(ValeriaLayout.Variants.Select(v => v.Id));
            Assert.AreEqual(ValeriaLayout.Variants.Length, ids.Count, "unique ids");
            var used = new HashSet<string>();
            used.UnionWith(ValeriaLayout.Containers.Where(c => c.Variant != null).Select(c => c.Variant));
            used.UnionWith(ValeriaLayout.Props.Where(p => p.Variant != null).Select(p => p.Variant));
            used.UnionWith(ValeriaLayout.Squads.Where(s => s.Variant != null).Select(s => s.Variant));
            CollectionAssert.IsSubsetOf(used, ids, "a tag without a variant");
            CollectionAssert.AreEquivalent(ids, used, "a variant without content");
            foreach (MapVariant v in ValeriaLayout.Variants)
                Assert.That(v.Chance, Is.GreaterThan(0f), v.Id);
        }

        [Test]
        public void Valeria_GroundPatches_DoNotLieUnderBuildings()
        {
            // a patch at the floor's height under a floor would flicker
            foreach (SuburbsLayout.Patch patch in ValeriaLayout.Patches)
                foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures.Where(s => s.Enterable))
                    for (float x = patch.Area.xMin; x <= patch.Area.xMax; x += 0.5f)
                    for (float z = patch.Area.yMin; z <= patch.Area.yMax; z += 0.5f)
                        Assert.IsFalse(s.Inside(new Vector3(x, 0f, z), -0.3f), $"{patch.Id} under {s.Id}");
        }

        [Test]
        public void Valeria_Scene_RollsTheVariants()
        {
            MapFloorTests.InScene("Assets/_Project/Scenes/Raid.unity", () =>
            {
                var variants = Object.FindAnyObjectByType<RaidVariants>(FindObjectsInactive.Include);
                Assert.IsNotNull(variants, "RaidVariants on the level");
                CollectionAssert.AreEquivalent(ValeriaLayout.Variants.Select(v => v.Id), variants.Variants.Select(v => v.Id));
                var marks = Object.FindObjectsByType<RaidVariantMark>(FindObjectsInactive.Include).Select(m => m.Variant).Distinct();
                CollectionAssert.AreEquivalent(ValeriaLayout.Variants.Select(v => v.Id), marks, "every variant has its things in the scene");
                Assert.AreEqual(ValeriaLayout.Containers.Length, Object.FindObjectsByType<Loot.LootContainer>(FindObjectsInactive.Include).Length);
            });
        }

        // ----- Suburbs -----

        static bool InBuilding(SuburbsLayout.ContainerSpot c, SuburbsLayout.Building b) => b.Footprint.Contains(new Vector2(c.X, c.Z));

        [Test]
        public void Suburbs_EveryEnterableBuildingAndHouse_HoldsAContainerInEveryRaid()
        {
            SuburbsLayout.ContainerSpot[] fixedSpots = SuburbsLayout.Containers.Where(c => c.Variant == null).ToArray();
            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings.Where(b => b.Enterable))
                Assert.IsTrue(fixedSpots.Any(c => InBuilding(c, b)), b.Id);
            foreach (SuburbsLayout.Plot p in SuburbsLayout.Plots)
                Assert.IsTrue(fixedSpots.Any(c => p.InsideHouse(c.Position, 0f)), p.Id);
        }

        [Test]
        public void Suburbs_MoreToSearchAndMoreSquads_MostlySmallFinds()
        {
            SuburbsLayout.ContainerSpot[] all = SuburbsLayout.Containers;
            Assert.That(all.Length, Is.GreaterThanOrEqualTo(65), "2-3x the 30 of Build 4 (with the variants)");
            Assert.That(all.Count(c => c.Variant == null), Is.GreaterThanOrEqualTo(55));
            Assert.That(all.Count(c => RaidVariety.IsSmall(c.Model)), Is.GreaterThanOrEqualTo(18));
            Assert.That(all.Count(c => c.Model == "WeaponCase"), Is.LessThanOrEqualTo(2), "not more of the best loot");
            Assert.That(SuburbsLayout.Squads.Count(s => s.Variant == null), Is.GreaterThanOrEqualTo(12));
            Assert.IsTrue(SuburbsLayout.Squads.Where(s => s.Boss).All(s => s.Variant == null));
            Assert.That(SuburbsLayout.Buildings.Length + SuburbsLayout.Plots.Length, Is.GreaterThanOrEqualTo(55));
        }

        [Test]
        public void Suburbs_VariantsAreUsed_AndPropsAreKitPieces()
        {
            var ids = new HashSet<string>(SuburbsLayout.Variants.Select(v => v.Id));
            var used = new HashSet<string>();
            used.UnionWith(SuburbsLayout.Containers.Where(c => c.Variant != null).Select(c => c.Variant));
            used.UnionWith(SuburbsLayout.Props.Where(p => p.Variant != null).Select(p => p.Variant));
            used.UnionWith(SuburbsLayout.Squads.Where(s => s.Variant != null).Select(s => s.Variant));
            CollectionAssert.AreEquivalent(ids, used);
            foreach (SuburbsLayout.Prop p in SuburbsLayout.Props)
            {
                Assert.IsTrue(SuburbsKit.Props.ContainsKey(p.Piece), p.Piece);
                Assert.IsFalse(SuburbsLayout.IsSolid(p.Position), $"{p.Piece} at {p.X},{p.Z} in a blocker");
                foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                    Assert.IsFalse(plot.InsideHouse(p.Position, 0.3f), $"{p.Piece} at {p.X},{p.Z} in {plot.Id}");
                foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
                    Assert.IsFalse(b.Footprint.Contains(new Vector2(p.X, p.Z)), $"{p.Piece} at {p.X},{p.Z} in {b.Id}");
            }
        }

        [Test]
        public void Suburbs_GroundPatches_DoNotLieUnderBuildings()
        {
            // a patch at the floor's height under a floor would flicker
            foreach (SuburbsLayout.Patch patch in SuburbsLayout.Patches)
                for (float x = patch.Area.xMin; x <= patch.Area.xMax; x += 0.5f)
                for (float z = patch.Area.yMin; z <= patch.Area.yMax; z += 0.5f)
                {
                    var p = new Vector3(x, 0f, z);
                    foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                        Assert.IsFalse(plot.InsideHouse(p, -0.3f), $"{patch.Id} under {plot.Id}");
                    foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings.Where(b => b.Enterable))
                    {
                        Rect f = b.Footprint;
                        Assert.IsFalse(x > f.xMin + 0.3f && x < f.xMax - 0.3f && z > f.yMin + 0.3f && z < f.yMax - 0.3f, $"{patch.Id} under {b.Id}");
                    }
                }
        }

        [Test]
        public void Suburbs_Scene_RollsTheVariants()
        {
            MapFloorTests.InScene("Assets/_Project/Scenes/Raid_Suburbs.unity", () =>
            {
                var variants = Object.FindAnyObjectByType<RaidVariants>(FindObjectsInactive.Include);
                Assert.IsNotNull(variants);
                CollectionAssert.AreEquivalent(SuburbsLayout.Variants.Select(v => v.Id), variants.Variants.Select(v => v.Id));
                var marks = Object.FindObjectsByType<RaidVariantMark>(FindObjectsInactive.Include).Select(m => m.Variant).Distinct();
                CollectionAssert.AreEquivalent(SuburbsLayout.Variants.Select(v => v.Id), marks);
                Assert.AreEqual(SuburbsLayout.Containers.Length, Object.FindObjectsByType<Loot.LootContainer>(FindObjectsInactive.Include).Length);
                Assert.AreEqual("", SuburbsNavCheck.Run());
            });
        }
    }
}
