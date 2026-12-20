# Tungelheim Industrial Zone, Greybox (Milestone 1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A playable greybox of the third raid map, Tungelheim Industrial Zone (220 x 220 m, 8 zones, 4 extractions, 11 enemy squads incl. boss, 34 containers), selectable in the raid map screen, with the NavMesh already baked so enemies can walk around walls.

**Architecture:** Fixed content lives in a pure-data `IndustrialLayout` (runtime assembly, unit-testable). An editor builder (`Dustline > Build Industrial Zone (Greybox)`) copies `Raid.unity` to `Raid_Industrial.unity`, strips Valeria content, builds boxes and hollow halls from the layout, places start, extractions, containers and enemies, and bakes a NavMesh from physics colliders under one `Industrial Level` root. The builder has its own small geometry helper, so it does not depend on the Suburbs editor files that are being reworked in parallel. Enemy pathfinding (`EnemyNavigator`) already exists.

**Tech Stack:** Unity 6000.7 (URP), `com.unity.ai.navigation` 2.0.17 (installed), NUnit EditMode tests, Unity CLI (`~/.unity/bin/unity`).

**Spec:** `docs/superpowers/specs/2026-12-20-industrial-zone-design.md`, milestone 1 only. Milestones 2 to 5 (Blender kit, life from the Lebendig-Baukasten, content, performance) get their own plans after the greybox has been walked.

**Deviations from the spec, on purpose:**
- NavMesh: one `NavMeshSurface` over the whole map (Unity tiles the bake internally). Splitting it into per-chunk surfaces that load by distance is only worth it if Task 3 shows a bad bake time or memory; measure first.
- The Foreman and elite raiders do not exist yet. The boss squad uses `Enemy_Warlord` plus `Enemy_Raider`, like the Suburbs do until their own boss exists.
- Rail tracks, heat and poison zones, the train and all lively parts come in later milestones. The greybox has only solid boxes and hollow halls.
- `RaidMaps` marks the map as available as soon as the greybox exists (same as the Suburbs did), so Orhan can walk it from the map screen.

## Global Constraints

- Map is 220 x 220 m, centered on (0, 0): x and z from -110 to +110. Valeria Village (`Raid.unity`) and Tungelheim Suburbs (`Raid_Suburbs.unity`) stay untouched. Do not edit any `Suburbs*` file.
- Camera looks from -x/-z. The player starts in the -x/-z corner, at (-100, 0, -100).
- Terrain is flat (`CharacterController`, no height). Relief only through blockers.
- Enemy pathfinding via NavMesh, **no `NavMeshAgent`**.
- NavMesh is baked only from objects under the `Industrial Level` root, so enemies and the player never carve holes into it.
- Every solid greybox object carries a `NavMeshModifier` with area "Not Walkable" (area index 1), so roofs and wall tops are never walkable.
- The ground is 2 m thick with its top at y = 0 (Valeria had a fall-through bug with a thin floor).
- No new sound effects (Orhan's wish). No Android build in this plan.
- Code comments in English, matching the code base. Commit messages: `feat:` / `test:` / `docs:` prefix, lower case, end with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Never edit `Raid_Industrial.unity` on disk while the Editor has it open. Only through the builder.
- Run EditMode tests with the Editor open: `~/.unity/bin/unity command test run --mode editor`. Recompile after code changes: `~/.unity/bin/unity recompile`, then wait until `compiling: false` (`~/.unity/bin/unity status`).
- Another Claude session may work in the same repo and Editor. Before starting, run `git status --short`. Always `git add` explicit paths, never `-A` or a whole folder. Do not touch files you did not create in this plan. Do not push. Orhan decides when work is pushed.
- Use macOS `sed -i ''` if you ever need `sed`.

## File Structure

| File | Responsibility |
|---|---|
| Create `Assets/_Project/Scripts/Raid/Maps/IndustrialLayout.cs` | All fixed map data: zones, buildings, blockers, extractions, squads, containers, start. Pure C#, no scene access. |
| Create `Assets/_Project/Scripts/Raid/Maps/NavReach.cs` | Generic NavMesh check: path length and "everything reachable from the start" report. |
| Modify `Assets/_Project/Scripts/Core/SceneNames.cs` | New constant `RaidIndustrial`. |
| Modify `Assets/_Project/Scripts/Raid/RaidMaps.cs` | `industrial` becomes available. |
| Create `Assets/_Project/Editor/IndustrialGeometry.cs` | Greybox pieces: ground, boundary, slabs, hollow halls, materials. |
| Create `Assets/_Project/Editor/IndustrialBuilder.cs` | The builder and NavMesh bake. |
| Create `Assets/_Project/Tests/EditMode/IndustrialLayoutTests.cs` | Layout rules. |
| Modify `Assets/_Project/Tests/EditMode/RaidMapsTests.cs` | Every map is playable now. |
| Create `Assets/_Project/Tests/EditMode/IndustrialSceneTests.cs` | Reachability, walking time, build settings on the baked scene. |
| Modify `docs/next-session.md` | Handoff (append a section, nothing else). |

Layout numbers were checked outside Unity with a grid search (0.5 m cells, agent radius 0.5): no overlaps, every start, extraction, squad member spot and container is free and reachable. The Unity tests below repeat the checks that do not need a NavMesh.

---

### Task 1: Industrial layout data

**Files:**
- Create: `Assets/_Project/Scripts/Raid/Maps/IndustrialLayout.cs`
- Test: `Assets/_Project/Tests/EditMode/IndustrialLayoutTests.cs`

**Interfaces:**
- Consumes: `Dustline.Raid.DoorSide` (enum `North, South, East, West`, defined in `SuburbsLayout.cs`).
- Produces (all in namespace `Dustline.Raid`):
  - enums `IndustrialZone { Gate, Warehouses, RailYard, PowerPlant, Refinery, Factory, Scrapyard, Foundry }` and `IndustrialKind { Gatehouse, Warehouse, SignalBox, Switchgear, PumpHouse, FactoryHall, PressShed, FoundryHall, ForemanOffice }`
  - `IndustrialLayout` constants `Half = 110f`, `WallThickness = 0.3f`, `GateWidth = 6f`, `FoundryWallZ = 52f`, `PlayerStart : Vector3`, `Scavenger`, `Raider`, `BossPrefab`
  - classes `IndustrialLayout.Building`, `Blocker`, `Extraction`, `Squad`, structs `Member`, `ContainerSpot`
  - arrays `Buildings`, `Blockers`, `Extractions`, `Squads`, `Containers`
  - `IndustrialLayout.IsSolid(Vector3) : bool`, `IndustrialLayout.Targets() : IEnumerable<(string label, Vector3 point)>`, `Squad.Spots() : Vector3[]`

- [ ] **Step 1: Write the failing tests**

Create `Assets/_Project/Tests/EditMode/IndustrialLayoutTests.cs`:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    public class IndustrialLayoutTests
    {
        static List<(string id, Rect rect)> Footprints() =>
            IndustrialLayout.Buildings.Select(b => (b.Id, b.Footprint))
                .Concat(IndustrialLayout.Blockers.Select(b => (b.Id, b.Area))).ToList();

        static IEnumerable<(string label, Vector3 point)> AllPoints()
        {
            yield return ("start", IndustrialLayout.PlayerStart);
            foreach (var target in IndustrialLayout.Targets())
                yield return target;
            foreach (IndustrialLayout.Squad s in IndustrialLayout.Squads)
            {
                Vector3[] spots = s.Spots();
                for (int i = 0; i < spots.Length; i++)
                    yield return ($"squad {s.Id} member {i}", spots[i]);
            }
        }

        [Test]
        public void Footprints_StayInsideTheMap_AndDoNotOverlap()
        {
            var all = Footprints();
            foreach (var (id, rect) in all)
            {
                Assert.GreaterOrEqual(rect.xMin, -IndustrialLayout.Half, id);
                Assert.LessOrEqual(rect.xMax, IndustrialLayout.Half, id);
                Assert.GreaterOrEqual(rect.yMin, -IndustrialLayout.Half, id);
                Assert.LessOrEqual(rect.yMax, IndustrialLayout.Half, id);
            }

            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    Assert.IsFalse(all[i].rect.Overlaps(all[j].rect), $"{all[i].id} overlaps {all[j].id}");
        }

        [Test]
        public void EveryPoint_IsInsideTheMap_AndNotInsideSolidThings()
        {
            foreach (var (label, point) in AllPoints())
            {
                Assert.LessOrEqual(Mathf.Abs(point.x), IndustrialLayout.Half - 1f, label);
                Assert.LessOrEqual(Mathf.Abs(point.z), IndustrialLayout.Half - 1f, label);
                Assert.IsFalse(IndustrialLayout.IsSolid(point), label + " stands inside something solid");
            }
        }

        [Test]
        public void EveryZone_HasABuilding_AndAtLeastThreeContainers()
        {
            foreach (IndustrialZone zone in Enum.GetValues(typeof(IndustrialZone)))
            {
                Assert.IsTrue(IndustrialLayout.Buildings.Any(b => b.Zone == zone), zone + " has no building");
                Assert.GreaterOrEqual(IndustrialLayout.Containers.Count(c => c.Zone == zone), 3, zone + " has too few containers");
            }
        }

        [Test]
        public void Squads_FollowTheGdd_WithOneBossInTheFoundry()
        {
            Assert.That(IndustrialLayout.Squads.Length, Is.InRange(9, 12));
            Assert.GreaterOrEqual(IndustrialLayout.Containers.Length, 30);

            var bosses = IndustrialLayout.Squads.Where(s => s.Boss).ToArray();
            Assert.AreEqual(1, bosses.Length);
            Assert.AreEqual(IndustrialZone.Foundry, bosses[0].Zone);
            Assert.Greater(bosses[0].Position.z, IndustrialLayout.FoundryWallZ);
            Assert.IsTrue(bosses[0].Members.Any(m => m.Prefab == IndustrialLayout.BossPrefab));
        }

        [Test]
        public void Extractions_AreFarApart_AndNotRightAtTheStart()
        {
            var exits = IndustrialLayout.Extractions;
            Assert.That(exits.Length, Is.InRange(3, 4));
            foreach (var e in exits)
                Assert.GreaterOrEqual(Vector3.Distance(e.Position, IndustrialLayout.PlayerStart), 25f, e.Id + " is too close to the start");
            for (int i = 0; i < exits.Length; i++)
                for (int j = i + 1; j < exits.Length; j++)
                    Assert.GreaterOrEqual(Vector3.Distance(exits[i].Position, exits[j].Position), 40f, exits[i].Id + " and " + exits[j].Id);
        }

        [Test]
        public void ContainerModels_AndEnemyPrefabs_Exist()
        {
            foreach (string model in IndustrialLayout.Containers.Select(c => c.Model).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Containers/Container_{model}.prefab"), model);

            foreach (string prefab in IndustrialLayout.Squads.SelectMany(s => s.Members).Select(m => m.Prefab).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/{prefab}.prefab"), prefab);
        }

        [Test]
        public void TheFoundryWall_LeavesOneGateGap()
        {
            var wall = IndustrialLayout.Blockers.Where(b => b.Id.StartsWith("foundry_wall")).OrderBy(b => b.Area.xMin).ToArray();
            Assert.AreEqual(2, wall.Length);
            Assert.AreEqual(IndustrialLayout.GateWidth, wall[1].Area.xMin - wall[0].Area.xMax, 0.01f);
            Assert.AreEqual(IndustrialLayout.Half, wall[1].Area.xMax, 0.01f);
            Assert.AreEqual(IndustrialLayout.FoundryWallZ, wall[0].Area.center.y, 0.01f);
        }

        [Test]
        public void IsSolid_SeesBlockersAndWalls_ButNotRoomsOrDoors()
        {
            Assert.IsTrue(IndustrialLayout.IsSolid(new Vector3(-38f, 0f, 0f)), "tank_1");
            Assert.IsFalse(IndustrialLayout.IsSolid(new Vector3(62f, 0f, 8f)), "inside the factory hall");
            Assert.IsTrue(IndustrialLayout.IsSolid(new Vector3(62f, 0f, 22.9f)), "north wall of the factory hall");
            Assert.IsFalse(IndustrialLayout.IsSolid(new Vector3(0f, 0f, 20f)), "open ground");
        }
    }
}
```

- [ ] **Step 2: Run to verify failure**

Run: `~/.unity/bin/unity recompile`
Expected: compile error, `IndustrialLayout` does not exist.

- [ ] **Step 3: Write the layout**

Create `Assets/_Project/Scripts/Raid/Maps/IndustrialLayout.cs`:

```csharp
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dustline.Raid
{
    public enum IndustrialZone { Gate, Warehouses, RailYard, PowerPlant, Refinery, Factory, Scrapyard, Foundry }

    public enum IndustrialKind { Gatehouse, Warehouse, SignalBox, Switchgear, PumpHouse, FactoryHall, PressShed, FoundryHall, ForemanOffice }

    // Everything fixed about Tungelheim Industrial Zone, as plain data. Meters, centered on (0, 0), x and z from -Half
    // to +Half. The camera looks from -x/-z and the player starts in that corner. Rect.x is world x, Rect.y is world z.
    // The gate is in the south-west, the foundry with the boss in the north-east behind a wall along z = FoundryWallZ
    // (one gate gap, the scrapyard on the west side is the long way round).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialLayout
    {
        public const float Half = 110f;
        public const float WallThickness = 0.3f;
        public const float GateWidth = 6f;
        public const float FoundryWallZ = 52f;
        public static readonly Vector3 PlayerStart = new Vector3(-100f, 0f, -100f);

        public const string Scavenger = "Enemy_Ranged";
        public const string Raider = "Enemy_Raider";
        // stands in for The Foreman until his own prefab exists
        public const string BossPrefab = "Enemy_Warlord";

        // A building with a fixed footprint. Its model is built with the door on the local front (+z), so a door to the
        // east means the model is turned by 90 degrees and its local width runs along world z.
        public sealed class Building
        {
            public readonly string Id;
            public readonly IndustrialKind Kind;
            public readonly IndustrialZone Zone;
            public readonly Rect Footprint;
            public readonly bool Enterable;
            public readonly DoorSide Door;

            public Building(string id, IndustrialKind kind, IndustrialZone zone, float x, float z, float width, float depth, bool enterable, DoorSide door)
            {
                Id = id;
                Kind = kind;
                Zone = zone;
                Footprint = new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
                Enterable = enterable;
                Door = door;
            }

            public Vector3 Center => new Vector3(Footprint.center.x, 0f, Footprint.center.y);

            public float Yaw
            {
                get
                {
                    switch (Door)
                    {
                        case DoorSide.East: return 90f;
                        case DoorSide.South: return 180f;
                        case DoorSide.West: return 270f;
                        default: return 0f;
                    }
                }
            }

            // width and depth of the model, before it is turned
            public Vector2 LocalSize => Door == DoorSide.North || Door == DoorSide.South
                ? Footprint.size
                : new Vector2(Footprint.height, Footprint.width);
        }

        // A solid box: stacks, wagons, tanks, walls. Given by its center.
        public sealed class Blocker
        {
            public readonly string Id;
            public readonly Rect Area;

            public Blocker(string id, float x, float z, float width, float depth)
            {
                Id = id;
                Area = new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
            }
        }

        public sealed class Extraction
        {
            public readonly string Id;
            public readonly string Name;
            public readonly Vector3 Position;

            public Extraction(string id, string name, float x, float z)
            {
                Id = id;
                Name = name;
                Position = new Vector3(x, 0f, z);
            }
        }

        public readonly struct Member
        {
            public readonly string Prefab;
            public readonly int Count;

            public Member(string prefab, int count)
            {
                Prefab = prefab;
                Count = count;
            }
        }

        public sealed class Squad
        {
            public readonly string Id;
            public readonly IndustrialZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;

            public Squad(string id, IndustrialZone zone, float x, float z, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = new Vector3(x, 0f, z);
                Boss = boss;
                Members = members;
            }

            // where each member stands: in a row along x, 1.6 m apart, centered on the post
            public Vector3[] Spots()
            {
                int total = Members.Sum(m => m.Count);
                var spots = new Vector3[total];
                for (int i = 0; i < total; i++)
                    spots[i] = Position + new Vector3((i - (total - 1) * 0.5f) * 1.6f, 0f, 0f);
                return spots;
            }
        }

        public readonly struct ContainerSpot
        {
            public readonly string Model;
            public readonly IndustrialZone Zone;
            public readonly float X, Z, Yaw;

            public ContainerSpot(string model, IndustrialZone zone, float x, float z, float yaw = 0f)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
            }
        }

        const DoorSide N = DoorSide.North, S = DoorSide.South, E = DoorSide.East, W = DoorSide.West;

        public static readonly Building[] Buildings =
        {
            new Building("gatehouse", IndustrialKind.Gatehouse, IndustrialZone.Gate, -86f, -90f, 8f, 6f, false, N),
            new Building("wh_a", IndustrialKind.Warehouse, IndustrialZone.Warehouses, -45f, -82f, 32f, 16f, true, N),
            new Building("wh_b", IndustrialKind.Warehouse, IndustrialZone.Warehouses, -45f, -56f, 32f, 16f, true, S),
            new Building("wh_c", IndustrialKind.Warehouse, IndustrialZone.Warehouses, 0f, -82f, 32f, 16f, true, N),
            new Building("signal_box", IndustrialKind.SignalBox, IndustrialZone.RailYard, 56f, -62f, 8f, 6f, true, W),
            new Building("switchgear", IndustrialKind.Switchgear, IndustrialZone.PowerPlant, -78f, 10f, 20f, 12f, true, E),
            new Building("pump_house", IndustrialKind.PumpHouse, IndustrialZone.Refinery, -20f, 22f, 16f, 12f, true, S),
            new Building("factory_hall", IndustrialKind.FactoryHall, IndustrialZone.Factory, 62f, 8f, 56f, 30f, true, S),
            new Building("press_shed", IndustrialKind.PressShed, IndustrialZone.Scrapyard, -72f, 80f, 22f, 14f, true, E),
            new Building("foundry_hall", IndustrialKind.FoundryHall, IndustrialZone.Foundry, 62f, 84f, 44f, 26f, true, S),
            new Building("foreman_office", IndustrialKind.ForemanOffice, IndustrialZone.Foundry, 98f, 96f, 14f, 10f, true, W),
        };

        public static readonly Blocker[] Blockers =
        {
            new Blocker("gate_wall", -92f, -70f, 36f, 1f),
            new Blocker("stack_1", -70f, -60f, 12f, 6f), new Blocker("stack_2", -70f, -48f, 12f, 6f),
            new Blocker("stack_3", -12f, -58f, 12f, 6f), new Blocker("stack_4", 14f, -60f, 6f, 12f),
            new Blocker("wagon_1", 40f, -80f, 24f, 3.4f), new Blocker("wagon_2", 40f, -72f, 24f, 3.4f),
            new Blocker("wagon_3", 70f, -48f, 24f, 3.4f), new Blocker("wagon_4", 82f, -90f, 18f, 3.4f),
            new Blocker("cooling_1", -84f, -14f, 18f, 18f), new Blocker("cooling_2", -84f, 34f, 18f, 18f),
            new Blocker("pipes_w", -60f, -4f, 2f, 60f),
            new Blocker("tank_1", -38f, 0f, 14f, 14f), new Blocker("tank_2", -38f, 30f, 14f, 14f),
            new Blocker("tank_3", 0f, 0f, 14f, 14f), new Blocker("tank_4", 14f, 40f, 14f, 14f),
            new Blocker("pipe_bridge", -8f, 40f, 2f, 20f),
            new Blocker("conveyor_1", 30f, -12f, 2f, 26f), new Blocker("conveyor_2", 94f, -12f, 2f, 26f),
            new Blocker("press_1", 62f, -12f, 10f, 6f),
            new Blocker("crane_base", -50f, 70f, 10f, 10f),
            new Blocker("scrap_1", -90f, 60f, 16f, 10f), new Blocker("scrap_2", -30f, 88f, 20f, 10f),
            new Blocker("scrap_3", -60f, 100f, 24f, 8f), new Blocker("scrap_4", -104f, 92f, 10f, 12f),
            new Blocker("furnace", 62f, 100f, 16f, 6f),
            new Blocker("slag_1", 30f, 70f, 10f, 8f), new Blocker("slag_2", 100f, 66f, 8f, 8f),
            // x -10 to 38 and 44 to 110: the gap between them is GateWidth
            new Blocker("foundry_wall_w", 14f, FoundryWallZ, 48f, 1f), new Blocker("foundry_wall_e", 77f, FoundryWallZ, 66f, 1f),
        };

        public static readonly Extraction[] Extractions =
        {
            new Extraction("gate_barrier", "Gate Barrier", -66f, -102f),
            new Extraction("rail_end", "Rail End", 104f, -60f),
            new Extraction("cooling_tunnel", "Cooling Tunnel", -104f, 22f),
            new Extraction("furnace_vent", "Furnace Vent", 106f, 74f),
        };

        public static readonly Squad[] Squads =
        {
            new Squad("gate", IndustrialZone.Gate, -88f, -76f, false, new Member(Scavenger, 2)),
            new Squad("wh_yard", IndustrialZone.Warehouses, -45f, -68f, false, new Member(Raider, 2)),
            new Squad("wh_east", IndustrialZone.Warehouses, -5f, -66f, false, new Member(Raider, 2)),
            new Squad("rail_a", IndustrialZone.RailYard, 50f, -56f, false, new Member(Raider, 2), new Member(Scavenger, 1)),
            new Squad("rail_b", IndustrialZone.RailYard, 90f, -70f, false, new Member(Raider, 3)),
            new Squad("power", IndustrialZone.PowerPlant, -70f, -4f, false, new Member(Raider, 3)),
            new Squad("refinery", IndustrialZone.Refinery, -18f, 10f, false, new Member(Raider, 3)),
            new Squad("factory", IndustrialZone.Factory, 62f, -2f, false, new Member(Raider, 4)),
            new Squad("scrap", IndustrialZone.Scrapyard, -40f, 76f, false, new Member(Raider, 3)),
            new Squad("foundry_gate", IndustrialZone.Foundry, 41f, 62f, false, new Member(Raider, 3)),
            new Squad("boss", IndustrialZone.Foundry, 62f, 86f, true, new Member(BossPrefab, 1), new Member(Raider, 3)),
        };

        public static readonly ContainerSpot[] Containers =
        {
            new ContainerSpot("SupplyCrate", IndustrialZone.Gate, -84f, -80f), new ContainerSpot("Toolbox", IndustrialZone.Gate, -96f, -84f),
            new ContainerSpot("DuffelBag", IndustrialZone.Gate, -78f, -100f),
            new ContainerSpot("SupplyCrate", IndustrialZone.Warehouses, -52f, -86f), new ContainerSpot("Toolbox", IndustrialZone.Warehouses, -38f, -60f),
            new ContainerSpot("WeaponCase", IndustrialZone.Warehouses, -4f, -86f), new ContainerSpot("DuffelBag", IndustrialZone.Warehouses, -50f, -46f),
            new ContainerSpot("MedicalBox", IndustrialZone.RailYard, 56f, -62f), new ContainerSpot("SupplyCrate", IndustrialZone.RailYard, 60f, -82f),
            new ContainerSpot("Suitcase", IndustrialZone.RailYard, 98f, -82f), new ContainerSpot("Toolbox", IndustrialZone.RailYard, 92f, -56f),
            new ContainerSpot("SupplyCrate", IndustrialZone.PowerPlant, -86f, 8f), new ContainerSpot("Toolbox", IndustrialZone.PowerPlant, -70f, 12f),
            new ContainerSpot("WeaponCase", IndustrialZone.PowerPlant, -66f, -26f), new ContainerSpot("DuffelBag", IndustrialZone.PowerPlant, -70f, 40f),
            new ContainerSpot("SupplyCrate", IndustrialZone.Refinery, -18f, 24f), new ContainerSpot("MedicalBox", IndustrialZone.Refinery, -24f, 20f),
            new ContainerSpot("WeaponCase", IndustrialZone.Refinery, 6f, 16f), new ContainerSpot("Toolbox", IndustrialZone.Refinery, -20f, -8f),
            new ContainerSpot("SupplyCrate", IndustrialZone.Factory, 62f, 16f), new ContainerSpot("WeaponCase", IndustrialZone.Factory, 48f, 6f),
            new ContainerSpot("MedicalBox", IndustrialZone.Factory, 74f, 10f), new ContainerSpot("Toolbox", IndustrialZone.Factory, 40f, -18f),
            new ContainerSpot("DuffelBag", IndustrialZone.Factory, 86f, 20f),
            new ContainerSpot("SupplyCrate", IndustrialZone.Scrapyard, -72f, 82f), new ContainerSpot("Toolbox", IndustrialZone.Scrapyard, -72f, 76f),
            new ContainerSpot("DuffelBag", IndustrialZone.Scrapyard, -40f, 60f), new ContainerSpot("WeaponCase", IndustrialZone.Scrapyard, -20f, 96f),
            new ContainerSpot("WeaponCase", IndustrialZone.Foundry, 62f, 90f), new ContainerSpot("MedicalBox", IndustrialZone.Foundry, 70f, 90f),
            new ContainerSpot("SupplyCrate", IndustrialZone.Foundry, 56f, 80f), new ContainerSpot("WeaponCase", IndustrialZone.Foundry, 98f, 96f),
            new ContainerSpot("DuffelBag", IndustrialZone.Foundry, 86f, 70f), new ContainerSpot("Suitcase", IndustrialZone.Foundry, 30f, 64f),
        };

        // True if the point lies in a blocker, a solid building, or in the wall of a hall (not its room, not its door).
        public static bool IsSolid(Vector3 p)
        {
            var point = new Vector2(p.x, p.z);
            foreach (Blocker b in Blockers)
                if (b.Area.Contains(point))
                    return true;

            foreach (Building b in Buildings)
            {
                if (!b.Footprint.Contains(point))
                    continue;
                if (!b.Enterable)
                    return true;

                var room = new Rect(b.Footprint.xMin + WallThickness, b.Footprint.yMin + WallThickness,
                    b.Footprint.width - 2f * WallThickness, b.Footprint.height - 2f * WallThickness);
                if (!room.Contains(point))
                    return true;
            }

            return false;
        }

        // Everything the player has to be able to reach from the start: exits, squad posts and containers.
        public static IEnumerable<(string label, Vector3 point)> Targets()
        {
            foreach (Extraction e in Extractions)
                yield return ("extraction " + e.Id, e.Position);
            foreach (Squad s in Squads)
                yield return ("squad " + s.Id, s.Position);
            foreach (ContainerSpot c in Containers)
                yield return ($"container {c.Model} at {c.X},{c.Z}", new Vector3(c.X, 0f, c.Z));
        }
    }
}
```

- [ ] **Step 4: Run the tests and make sure they pass**

Run: `~/.unity/bin/unity recompile`, wait for `compiling: false`, then `~/.unity/bin/unity command test run --mode editor`
Expected: all `IndustrialLayoutTests` pass (8 tests) and the rest stays green. If `EveryPoint_...` fails, the message names the point: move that point in the data (never the test).

- [ ] **Step 5: Commit**

```bash
git status --short
git add Assets/_Project/Scripts/Raid/Maps/IndustrialLayout.cs Assets/_Project/Scripts/Raid/Maps/IndustrialLayout.cs.meta Assets/_Project/Tests/EditMode/IndustrialLayoutTests.cs Assets/_Project/Tests/EditMode/IndustrialLayoutTests.cs.meta
git commit -m "feat: layout data for the Tungelheim Industrial Zone

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 2: Register the map

**Files:**
- Modify: `Assets/_Project/Scripts/Core/SceneNames.cs`
- Modify: `Assets/_Project/Scripts/Raid/RaidMaps.cs` (the `industrial` entry and the class comment)
- Modify: `Assets/_Project/Tests/EditMode/RaidMapsTests.cs`

**Interfaces:**
- Produces: `SceneNames.RaidIndustrial == "Raid_Industrial"`; `RaidMaps.Get("industrial").Available == true`.

- [ ] **Step 1: Write the failing test**

In `RaidMapsTests.cs` replace the test `OnlyTheIndustrialZone_IsStillAnnounced` with these two tests (keep `Suburbs_IsPlayable` as it is):

```csharp
        [Test]
        public void Industrial_IsPlayable()
        {
            RaidMap map = RaidMaps.Get("industrial");
            Assert.IsTrue(map.Available);
            Assert.AreEqual(SceneNames.RaidIndustrial, map.Scene);
            Assert.AreEqual("Raid_Industrial", SceneNames.RaidIndustrial);
        }

        [Test]
        public void EveryMap_IsPlayable()
        {
            string[] announced = RaidMaps.All.Where(m => !m.Available).Select(m => m.Id).ToArray();
            CollectionAssert.IsEmpty(announced);
        }
```

- [ ] **Step 2: Run to verify failure**

Run: `~/.unity/bin/unity recompile`
Expected: compile error, `SceneNames.RaidIndustrial` does not exist.

- [ ] **Step 3: Implement**

`SceneNames.cs`: add after `RaidSuburbs`:

```csharp
        public const string RaidIndustrial = "Raid_Industrial";
```

`RaidMaps.cs`: replace the `industrial` entry with

```csharp
            new RaidMap
            {
                Id = "industrial", Name = "Tungelheim Industrial Zone", Tagline = "Factories, rails and the best loot",
                Description = "Rusted halls, a rail yard, refinery tanks and a foundry at the far end. Big, loud and full of raiders. Only the best geared come back from here.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Elite raiders, heavy armor", Loot = "Rare to legendary", Boss = "The Foreman",
                Scene = Dustline.Core.SceneNames.RaidIndustrial
            },
```

Change the class comment above `RaidMap` from "The first two exist as scenes; the others are announced." to "All maps exist as scenes. A map without a scene would be shown as announced."

- [ ] **Step 4: Run tests**

Run: `~/.unity/bin/unity recompile`, then the test run.
Expected: both new `RaidMapsTests` pass, `Suburbs_IsPlayable` still passes. (That the scene is in the build settings is tested in Task 3.)

- [ ] **Step 5: Commit**

```bash
git status --short
git add Assets/_Project/Scripts/Core/SceneNames.cs Assets/_Project/Scripts/Raid/RaidMaps.cs Assets/_Project/Tests/EditMode/RaidMapsTests.cs
git commit -m "feat: Tungelheim Industrial Zone is a selectable raid map

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 3: Greybox builder, NavMesh and scene checks

**Files:**
- Create: `Assets/_Project/Scripts/Raid/Maps/NavReach.cs`
- Create: `Assets/_Project/Editor/IndustrialGeometry.cs`
- Create: `Assets/_Project/Editor/IndustrialBuilder.cs`
- Test: `Assets/_Project/Tests/EditMode/IndustrialSceneTests.cs`

**Interfaces:**
- Consumes: everything from Task 1 and 2, `RaidSceneryBuilder.MarkExits(Scene)` (public static, exists), enemy prefabs `Assets/_Project/Prefabs/Enemies/<name>.prefab`, container prefabs `Assets/_Project/Prefabs/Containers/Container_<model>.prefab`, `Dustline.Characters.EnemyAvatar`.
- Produces: menu `Dustline/Build Industrial Zone (Greybox)`, scene `Assets/_Project/Scenes/Raid_Industrial.unity` (in the build settings), NavMesh asset `Assets/_Project/Scenes/Raid_Industrial_NavMesh.asset`, `NavReach.PathLength(Vector3, Vector3) : float` (-1 when there is no complete path) and `NavReach.Run(Vector3, IEnumerable<(string, Vector3)>) : string` (empty string means everything is reachable).

- [ ] **Step 1: Write the reachability helper (runtime assembly)**

Create `Assets/_Project/Scripts/Raid/Maps/NavReach.cs`:

```csharp
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Asks the baked NavMesh whether a way exists, and how long it is.
    public static class NavReach
    {
        const float Snap = 3f;

        // Length of the complete path in meters, or -1 if a point is off the NavMesh or no complete path exists.
        public static float PathLength(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit a, Snap, NavMesh.AllAreas))
                return -1f;
            if (!NavMesh.SamplePosition(to, out NavMeshHit b, Snap, NavMesh.AllAreas))
                return -1f;

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return -1f;

            float length = 0f;
            Vector3[] corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
                length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        // One line per target that cannot be reached from the start. Empty string: everything can be reached.
        public static string Run(Vector3 start, IEnumerable<(string label, Vector3 point)> targets)
        {
            if (!NavMesh.SamplePosition(start, out NavMeshHit _, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            var report = new StringBuilder();
            foreach (var (label, point) in targets)
                if (PathLength(start, point) < 0f)
                    report.AppendLine(label + ": off the NavMesh or no complete path from the start");
            return report.ToString();
        }
    }
}
```

- [ ] **Step 2: Write the failing scene tests**

Create `Assets/_Project/Tests/EditMode/IndustrialSceneTests.cs`:

```csharp
using System;
using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Dustline.Tests
{
    public class IndustrialSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Industrial.unity";
        // PlayerController.moveSpeed
        const float WalkSpeed = 4f;

        // opens the baked scene, runs the check, and puts the previous scene back
        static void InScene(Action check)
        {
            if (!File.Exists(ScenePath))
                Assert.Fail("Raid_Industrial.unity is missing, run Dustline > Build Industrial Zone (Greybox)");
            if (EditorSceneManager.GetActiveScene().isDirty)
                Assert.Inconclusive("save the open scene first, the test would discard its changes");

            string previous = EditorSceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                check();
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }
        }

        [Test]
        public void Greybox_SceneIsInTheBuildSettings()
        {
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath),
                "run Dustline > Build Industrial Zone (Greybox), it adds the scene to the build settings");
        }

        [Test]
        public void Greybox_EverythingIsReachableFromTheStart()
        {
            InScene(() => Assert.AreEqual("", NavReach.Run(IndustrialLayout.PlayerStart, IndustrialLayout.Targets())));
        }

        [Test]
        public void Greybox_FarthestExtraction_IsAboutOneToTwoMinutesAway()
        {
            InScene(() =>
            {
                float longest = IndustrialLayout.Extractions.Max(e => NavReach.PathLength(IndustrialLayout.PlayerStart, e.Position));
                Assert.Greater(longest, 0f, "no path to an extraction");
                float seconds = longest / WalkSpeed;
                UnityEngine.Debug.Log($"Industrial Zone: longest way to an exit is {longest:0} m, {seconds:0} s on foot");
                Assert.That(seconds, Is.InRange(60f, 150f));
            });
        }
    }
}
```

- [ ] **Step 3: Run to verify failure**

Run: `~/.unity/bin/unity recompile`, then the test run.
Expected: the three `IndustrialSceneTests` fail ("Raid_Industrial.unity is missing" and "run Dustline > Build Industrial Zone").

- [ ] **Step 4: Write the geometry helper (editor)**

Create `Assets/_Project/Editor/IndustrialGeometry.cs`:

```csharp
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The greybox pieces of the Industrial Zone: ground, invisible boundary, solid boxes and hollow halls. Solid boxes
    // are never walkable, not even on their top, so no NavMesh islands form on roofs and wall tops.
    public static class IndustrialGeometry
    {
        const string MaterialFolder = "Assets/_Project/Art/Materials/Industrial";

        public static void BuildGround(Transform level)
        {
            float size = IndustrialLayout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(level, false);
            // 2 m thick, top at y = 0: a thin floor let the player fall through in Valeria
            go.transform.localPosition = new Vector3(0f, -1f, 0f);
            go.transform.localScale = new Vector3(size, 2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Material("Ind_Ground", new Color(0.5f, 0.48f, 0.44f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // invisible walls just outside the map, so nobody walks off it
        public static void BuildBoundary(Transform level)
        {
            float h = IndustrialLayout.Half, span = h * 2f + 2f;
            Material material = Material("Ind_Wall", new Color(0.55f, 0.55f, 0.52f));
            var sides = new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) };
            foreach (var (name, x, z, sx, sz) in sides)
                Slab(level, "Boundary_" + name, x, z, sx, sz, 4f, material).GetComponent<Renderer>().enabled = false;
        }

        public static void BuildBlockers(Transform level)
        {
            var root = new GameObject("Blockers").transform;
            root.SetParent(level, false);
            foreach (IndustrialLayout.Blocker b in IndustrialLayout.Blockers)
            {
                StyleOf(b.Id, out float height, out string material, out Color color);
                Slab(root, b.Id, b.Area.center.x, b.Area.center.y, b.Area.width, b.Area.height, height, Material(material, color));
            }
        }

        public static void BuildBuildings(Transform level)
        {
            var root = new GameObject("Buildings").transform;
            root.SetParent(level, false);
            Material wall = Material("Ind_Wall", new Color(0.55f, 0.55f, 0.52f));
            foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings)
            {
                if (b.Enterable)
                    BuildHollow(root, b.Id, b.Center, b.LocalSize, b.Yaw, Height(b.Kind), DoorWidth(b.Kind), wall);
                else
                    Slab(root, b.Id, b.Center.x, b.Center.z, b.Footprint.width, b.Footprint.height, Height(b.Kind), wall);
            }
        }

        // four walls, the front one (local +z) with a door gap in the middle, no roof (the greybox is looked into from
        // above). The walls hang under one object that carries the position and the turn.
        static void BuildHollow(Transform parent, string id, Vector3 center, Vector2 size, float yaw, float h, float door, Material material)
        {
            var group = new GameObject(id).transform;
            group.SetParent(parent, false);
            group.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            float t = IndustrialLayout.WallThickness, hx = size.x * 0.5f, hz = size.y * 0.5f;

            Slab(group, id + "_Back", 0f, -hz + t * 0.5f, size.x, t, h, material);
            Slab(group, id + "_Left", -hx + t * 0.5f, 0f, t, size.y, h, material);
            Slab(group, id + "_Right", hx - t * 0.5f, 0f, t, size.y, h, material);
            float piece = (size.x - door) * 0.5f;
            Slab(group, id + "_Front_a", -hx + piece * 0.5f, hz - t * 0.5f, piece, t, h, material);
            Slab(group, id + "_Front_b", hx - piece * 0.5f, hz - t * 0.5f, piece, t, h, material);
        }

        static GameObject Slab(Transform parent, string name, float cx, float cz, float sx, float sz, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(cx, height * 0.5f, cz);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(sx, height, sz);
            go.GetComponent<Renderer>().sharedMaterial = material;
            var modifier = go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // built-in "Not Walkable"
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static float Height(IndustrialKind kind)
        {
            switch (kind)
            {
                case IndustrialKind.Warehouse: return 6f;
                case IndustrialKind.FactoryHall: return 8f;
                case IndustrialKind.FoundryHall: return 9f;
                case IndustrialKind.PressShed: return 5f;
                case IndustrialKind.Switchgear:
                case IndustrialKind.PumpHouse:
                case IndustrialKind.ForemanOffice: return 4f;
                default: return 3f;
            }
        }

        // halls get a wide door, small buildings a narrow one
        static float DoorWidth(IndustrialKind kind) =>
            kind == IndustrialKind.Warehouse || kind == IndustrialKind.FactoryHall || kind == IndustrialKind.FoundryHall ? 4f : 2.4f;

        // height and color by the kind of blocker, read from the start of its id
        static void StyleOf(string id, out float height, out string material, out Color color)
        {
            height = 2.5f;
            material = "Ind_Misc";
            color = new Color(0.5f, 0.5f, 0.5f);

            if (id.StartsWith("stack")) { height = 2.6f; material = "Ind_Stack"; color = new Color(0.62f, 0.28f, 0.2f); }
            else if (id.StartsWith("wagon")) { height = 3.2f; material = "Ind_Wagon"; color = new Color(0.45f, 0.3f, 0.2f); }
            else if (id.StartsWith("cooling")) { height = 14f; material = "Ind_Cooling"; color = new Color(0.7f, 0.7f, 0.72f); }
            else if (id.StartsWith("tank")) { height = 8f; material = "Ind_Tank"; color = new Color(0.55f, 0.58f, 0.6f); }
            else if (id.StartsWith("pipe")) { height = 3f; material = "Ind_Pipe"; color = new Color(0.5f, 0.45f, 0.35f); }
            else if (id.StartsWith("conveyor")) { height = 1.2f; material = "Ind_Conveyor"; color = new Color(0.3f, 0.3f, 0.32f); }
            else if (id.StartsWith("press")) { height = 3f; material = "Ind_Press"; color = new Color(0.35f, 0.4f, 0.45f); }
            else if (id.StartsWith("crane")) { height = 6f; material = "Ind_Crane"; color = new Color(0.8f, 0.65f, 0.2f); }
            else if (id.StartsWith("scrap")) { height = 2.5f; material = "Ind_Scrap"; color = new Color(0.4f, 0.33f, 0.28f); }
            else if (id.StartsWith("furnace")) { height = 6f; material = "Ind_Furnace"; color = new Color(0.6f, 0.25f, 0.15f); }
            else if (id.StartsWith("slag")) { height = 2f; material = "Ind_Slag"; color = new Color(0.25f, 0.25f, 0.25f); }
            else if (id.EndsWith("wall") || id.Contains("wall_")) { height = 3f; material = "Ind_Wall"; color = new Color(0.55f, 0.55f, 0.52f); }
        }

        static Material Material(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            System.IO.Directory.CreateDirectory(MaterialFolder);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
```

- [ ] **Step 5: Write the builder (editor)**

Create `Assets/_Project/Editor/IndustrialBuilder.cs`:

```csharp
using System.IO;
using System.Linq;
using Dustline.Raid;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Builds the greybox of Tungelheim Industrial Zone from IndustrialLayout: boxes for what is solid, hollow halls with
    // a door for what you can enter, the start, the exits, containers and enemy squads, then bakes the NavMesh. The
    // scene is a copy of Raid.unity (player, camera, HUD and RaidManager come along), emptied of Valeria. Safe to run
    // again. Own helper files on purpose: the Suburbs builder is being reworked in parallel.
    public static class IndustrialBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Industrial.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Industrial_NavMesh.asset";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        const string LevelRoot = "Industrial Level";
        const float EnemyHeight = 1.1f;
        const float WalkSpeed = 4f;

        // Valeria content that does not belong into the new scene
        static readonly string[] Valeria =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", LevelRoot
        };

        [MenuItem("Dustline/Build Industrial Zone (Greybox)")]
        public static void Build()
        {
            // no save dialog: it would block the Editor when the builder runs from the command line
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError($"Save or discard the changes in {SceneManager.GetSceneAt(i).name} first, then build the Industrial Zone again.");
                    return;
                }
            }

            if (!File.Exists(TargetScene) && !AssetDatabase.CopyAsset(SourceScene, TargetScene))
            {
                Debug.LogError("Could not copy " + SourceScene);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            Clear(scene);

            var level = new GameObject(LevelRoot);
            SceneManager.MoveGameObjectToScene(level, scene);
            IndustrialGeometry.BuildGround(level.transform);
            IndustrialGeometry.BuildBoundary(level.transform);
            IndustrialGeometry.BuildBlockers(level.transform);
            IndustrialGeometry.BuildBuildings(level.transform);

            PlaceStart(scene);
            PlaceExtractions(scene);
            PlaceContainers(scene);
            PlaceEnemies(scene);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            BakeNavMesh(level);
            Debug.Log($"Industrial Zone NavMesh baked in {watch.ElapsedMilliseconds} ms.");
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            string problems = NavReach.Run(IndustrialLayout.PlayerStart, IndustrialLayout.Targets());
            if (problems.Length > 0)
                Debug.LogWarning("Industrial Zone greybox built, but:\n" + problems);
            else
                Debug.Log("Industrial Zone greybox built, everything reachable.");

            foreach (IndustrialLayout.Extraction e in IndustrialLayout.Extractions)
            {
                float length = NavReach.PathLength(IndustrialLayout.PlayerStart, e.Position);
                Debug.Log($"Way from the start to {e.Name}: {length:0} m, about {length / WalkSpeed:0} s on foot");
            }
        }

        static void Clear(Scene scene)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                if (Valeria.Contains(go.name))
                    Object.DestroyImmediate(go);

            // ground loot of the old map
            GameObject loot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Loot");
            if (loot != null)
                foreach (Transform child in loot.transform.Cast<Transform>().ToArray())
                    Object.DestroyImmediate(child.gameObject);
        }

        static void PlaceStart(Scene scene)
        {
            GameObject player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player (Placeholder)");
            if (player == null)
            {
                Debug.LogWarning("No 'Player (Placeholder)' in the scene.");
                return;
            }

            Vector3 p = player.transform.position;
            Vector3 moved = new Vector3(IndustrialLayout.PlayerStart.x, p.y, IndustrialLayout.PlayerStart.z);
            player.transform.position = moved;

            // the follow camera keeps the offset it has in the scene, so it moves along with the player
            GameObject camera = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Main Camera");
            if (camera != null)
                camera.transform.position += moved - p;
        }

        // the first Extraction Zone of the copied scene is the template, the others are clones of it
        static void PlaceExtractions(Scene scene)
        {
            var zones = scene.GetRootGameObjects().Where(g => g.name.StartsWith("Extraction Zone")).ToList();
            if (zones.Count == 0)
            {
                Debug.LogWarning("No 'Extraction Zone' to copy in the scene.");
                return;
            }

            GameObject template = zones[0];
            for (int i = 1; i < zones.Count; i++)
                Object.DestroyImmediate(zones[i]);

            for (int i = 0; i < IndustrialLayout.Extractions.Length; i++)
            {
                IndustrialLayout.Extraction e = IndustrialLayout.Extractions[i];
                GameObject zone = i == 0 ? template : Object.Instantiate(template);
                zone.name = "Extraction Zone " + e.Name;
                zone.transform.position = new Vector3(e.Position.x, template.transform.position.y, e.Position.z);
            }

            RaidSceneryBuilder.MarkExits(scene);
        }

        static void PlaceContainers(Scene scene)
        {
            var group = new GameObject("Containers");
            SceneManager.MoveGameObjectToScene(group, scene);
            foreach (IndustrialLayout.ContainerSpot spot in IndustrialLayout.Containers)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ContainerFolder}/Container_{spot.Model}.prefab");
                if (prefab == null)
                {
                    Debug.LogWarning($"Prefab for {spot.Model} is missing. Run Dustline > Build Containers first.");
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(group.transform, false);
                instance.transform.position = new Vector3(spot.X, 0.02f, spot.Z);
                instance.transform.rotation = Quaternion.Euler(0f, spot.Yaw, 0f) * instance.transform.rotation;
            }
        }

        static void PlaceEnemies(Scene scene)
        {
            GameObject group = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Enemies");
            if (group == null)
            {
                group = new GameObject("Enemies");
                SceneManager.MoveGameObjectToScene(group, scene);
            }

            GameObject keep = ScavengerLook();
            Characters.EnemyAvatar look = keep != null ? keep.GetComponent<Characters.EnemyAvatar>() : null;

            foreach (Transform child in group.transform.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);

            foreach (IndustrialLayout.Squad squad in IndustrialLayout.Squads)
            {
                Vector3[] spots = squad.Spots();
                int index = 0;
                foreach (IndustrialLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{member.Prefab}.prefab");
                    for (int i = 0; i < member.Count; i++, index++)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        instance.transform.SetParent(group.transform, false);
                        instance.name = $"{squad.Id}_{member.Prefab}_{index}";
                        // the warlord model stands taller (see CombatContentBuilder.SetUpRaid)
                        float height = member.Prefab == IndustrialLayout.BossPrefab ? EnemyHeight * 1.45f : EnemyHeight;
                        instance.transform.position = spots[index] + new Vector3(0f, height, 0f);
                        instance.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
                        if (look != null && member.Prefab == IndustrialLayout.Scavenger && instance.GetComponent<Characters.EnemyAvatar>() == null)
                            EditorUtility.CopySerialized(look, instance.AddComponent<Characters.EnemyAvatar>());
                    }
                }
            }

            if (keep != null)
                Object.DestroyImmediate(keep);
        }

        // The scavenger prefab has no avatar, the scavengers in Valeria carry it (see CombatContentBuilder). Copies the
        // look of one of them onto a temporary object, which the caller destroys. Null if Valeria has none.
        static GameObject ScavengerLook()
        {
            Scene valeria = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Additive);
            try
            {
                Characters.EnemyAvatar source = valeria.GetRootGameObjects()
                    .Where(g => g.name == "Enemies")
                    .SelectMany(g => g.GetComponentsInChildren<Characters.EnemyAvatar>(true))
                    .FirstOrDefault(a =>
                    {
                        GameObject prefab = PrefabUtility.GetCorrespondingObjectFromSource(a.gameObject);
                        return prefab != null && prefab.name == IndustrialLayout.Scavenger;
                    });
                if (source == null)
                {
                    Debug.LogWarning("No scavenger with an avatar in Valeria, the new scavengers stay plain capsules.");
                    return null;
                }

                var keep = new GameObject("Avatar Template");
                EditorUtility.CopySerialized(source, keep.AddComponent<Characters.EnemyAvatar>());
                return keep;
            }
            finally
            {
                EditorSceneManager.CloseScene(valeria, true);
            }
        }

        // ----- NavMesh and settings -----

        static void BakeNavMesh(GameObject level)
        {
            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            AssetDatabase.DeleteAsset(NavMeshAsset);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshAsset);
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == TargetScene))
                return;

            scenes.Add(new EditorBuildSettingsScene(TargetScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
```

- [ ] **Step 6: Compile, then run the builder**

Run: `~/.unity/bin/unity recompile`, wait for `compiling: false`. If the open scene is dirty, save or discard it first (the builder refuses and logs an error).
Run: `~/.unity/bin/unity command editor invoke_menu --path "Dustline/Build Industrial Zone (Greybox)"`
Expected console: `Industrial Zone NavMesh baked in ... ms.`, `Industrial Zone greybox built, everything reachable.`, and one `Way from the start to ...` line per extraction. If a warning lists problems: "off the NavMesh" means a point sits inside a wall or box (move it in `IndustrialLayout.cs`, then rerun Task 1 tests and the builder), "no complete path" means a room has no usable door or a gap is blocked (check the door side and `GateWidth`). If the bake takes more than about 60 s, note the number for Task 4 and do not split the NavMesh yet.

- [ ] **Step 7: Run all tests**

Run: the test run.
Expected: all green, including the three `IndustrialSceneTests`. If `Greybox_FarthestExtraction_IsAboutOneToTwoMinutesAway` fails, the log line names the real number: outside 60 to 150 s means the layout is too small or too winding. Do not change the bounds, report the number to Orhan in Task 4.

- [ ] **Step 8: Commit**

```bash
git status --short
git add Assets/_Project/Scripts/Raid/Maps/NavReach.cs Assets/_Project/Scripts/Raid/Maps/NavReach.cs.meta Assets/_Project/Editor/IndustrialGeometry.cs Assets/_Project/Editor/IndustrialGeometry.cs.meta Assets/_Project/Editor/IndustrialBuilder.cs Assets/_Project/Editor/IndustrialBuilder.cs.meta Assets/_Project/Tests/EditMode/IndustrialSceneTests.cs Assets/_Project/Tests/EditMode/IndustrialSceneTests.cs.meta Assets/_Project/Scenes/Raid_Industrial.unity Assets/_Project/Scenes/Raid_Industrial.unity.meta Assets/_Project/Scenes/Raid_Industrial_NavMesh.asset Assets/_Project/Scenes/Raid_Industrial_NavMesh.asset.meta ProjectSettings/EditorBuildSettings.asset
git add Assets/_Project/Art/Materials/Industrial.meta
git add Assets/_Project/Art/Materials/Industrial/*.mat Assets/_Project/Art/Materials/Industrial/*.mat.meta
git commit -m "feat: greybox of the Tungelheim Industrial Zone with NavMesh

Hollow halls with doors, a wall with one gate before the foundry, four exits, 34 containers and eleven squads.

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

Check `git status` first: `ProjectSettings/EditorBuildSettings.asset` may also carry a change from another session (for example a Suburbs scene entry). Look at `git diff ProjectSettings/EditorBuildSettings.asset`: if it contains lines that are not the `Raid_Industrial` entry, use `git add -p` for that file and take only the Industrial hunk. Do not add the unrelated changes of other sessions.

---

### Task 4: Walk it and write it down

**Files:**
- Modify: `docs/next-session.md` (append one section at the end, change nothing else; another session also edits this file, so check `git status` and `git diff docs/next-session.md` first)

- [ ] **Step 1: Play the greybox**

Open `Raid_Industrial.unity`, enter Play Mode, and walk (or let Orhan walk) from the start to every extraction. Look at and note down:
- The real walking times from the builder log (`Way from the start to ...`), the NavMesh bake time, and the frame rate in the Stats window.
- Where enemies get stuck (door gaps of 4 m and 2.4 m, corners of tanks and wagons) and whether the Warlord (scaled 1.45x) fits through the hall doors.
- Whether the camera sees enough around the tall blockers (cooling towers 14 m, tanks 8 m): can the player be shot from outside the picture? Does `OcclusionFader` hide what it should?
- Whether 11 squads on 220 x 220 m feel empty or crowded, and whether the foundry wall gate makes the boss area feel like a place of its own.
- Day and night: the day-night cycle (`docs/superpowers/specs/2026-12-20-day-night-cycle-design.md`) starts by itself in every scene with a `RaidManager`. If it is already in the project, set the hour with the "Hour" field of `CheatMode` to 13:00, 19:30, 23:00 and 05:30 and check that the sun moves, the map stays readable and nothing from the builder fights the light. If it is not in the project yet, skip this and note it in the handoff.
- Take screenshots of start, rail yard, factory hall, foundry hall and each extraction.

- [ ] **Step 2: Adjust the layout if needed**

Only data in `IndustrialLayout.cs` (positions, sizes, door sides). After each change: Task 1 tests, then rerun the builder, then the scene tests. Commit each adjustment on its own with `fix:` and a plain message.

- [ ] **Step 3: Update the handoff**

Append this section at the end of `docs/next-session.md`, filled with the real numbers from Step 1:

```markdown
## Stand 20.12., Mac: Tungelheim Industrial Zone, Greybox (Meilenstein 1)

Gebaut nach `docs/superpowers/plans/2026-12-20-industrial-greybox.md`, Spec `docs/superpowers/specs/2026-12-20-industrial-zone-design.md`. Menü `Dustline > Build Industrial Zone (Greybox)` (wiederholbar), Szene `Raid_Industrial.unity`, in der Raid-Karte wählbar. 220 x 220 m, 8 Zonen, 4 Ausgänge, 11 Trupps (Boss: Warlord als Platzhalter für The Foreman), 34 Kisten. Daten in `IndustrialLayout.cs`, eigene Helfer `IndustrialGeometry`/`IndustrialBuilder`, Erreichbarkeit über `NavReach`.

Gemessen: Weg zum weitesten Ausgang <X> m (<Y> s zu Fuß), NavMesh-Bake <Z> ms, Frame-Rate im Editor <F>. Aufgefallen: <Hängenbleiben, Türen, Kamera, Leere/Dichte>.

Noch nicht gebaut: Kacheln pro Chunk fürs NavMesh (erst nötig, wenn Bake oder Speicher zu schlecht sind), Blender-Baukasten, Gleise, Hitze- und Giftzonen, Zug, The Foreman, Elite-Raider, Lebendig-Baukasten. Nächster Schritt: Plan für Meilenstein 2 (Baukasten), nachdem Orhan die Greybox gespielt hat.
```

- [ ] **Step 4: Run all tests, then commit**

Run: the test run. Expected: all green.

```bash
git status --short
git add docs/next-session.md
git commit -m "docs: handoff for the Industrial Zone greybox

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

## Outline of the next plans (not part of this plan)

2. **Industrial kit in Blender:** halls, tanks, cooling towers, wagons, crane, conveyors, containers, pipes, fences, vehicles; built against the boxes.
3. **Life** from the Lebendig-Baukasten (`docs/superpowers/specs/2026-12-20-lebendig-baukasten-design.md`): squad routines, ambient props, train and alarm events, heat and poison zones, vignettes.
4. **Content:** loot tiers per zone, elite raiders, The Foreman with phases, balance.
5. **Performance pass:** chunking, NavMesh split if needed, draw calls, device test when the Android switch exists.
