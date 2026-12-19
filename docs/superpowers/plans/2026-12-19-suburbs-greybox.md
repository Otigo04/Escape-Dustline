# Tungelheim Suburbs, Milestone 1 (Greybox) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A playable greybox of the second raid map (110 x 110 m, 6 zones, 3 extractions, 8 enemy squads incl. boss, 25 containers) with NavMesh pathfinding for enemies, selectable in the raid map screen.

**Architecture:** Fixed content lives in a pure-data `SuburbsLayout` (runtime assembly, unit-testable). An editor builder (`Dustline > Build Suburbs (Greybox)`) copies `Raid.unity` to `Raid_Suburbs.unity`, strips Valeria content, builds boxes/hollow houses from the layout, places start, extractions, containers and enemies, and bakes a NavMesh from physics colliders under one `Suburbs Level` root. `RangedEnemy` learns to walk around walls through a small `EnemyNavigator`; without a NavMesh (Valeria) it behaves exactly as before.

**Tech Stack:** Unity 6000.7 (URP), `com.unity.ai.navigation` 2.0.17 (already installed), NUnit EditMode tests, Unity CLI (`~/.unity/bin/unity`).

**Scope of this plan:** Milestone 1 of `docs/superpowers/specs/2026-12-19-suburbs-map-design.md`. Milestones 2 to 5 (Blender kit, interiors + cutaway + landmarks, content + Block Captain, performance pass) get their own plans, written after the greybox has been walked, because layout numbers will move. Their outline is at the end of this file.

## Global Constraints

- Map is about 110 x 110 m, centered on (0, 0), x and z from -55 to +55. Valeria stays untouched (40 x 40 m, tutorial).
- Camera looks from -x/-z. The player starts in the -x/-z corner.
- Terrain is flat (CharacterController, no height). Relief only through blockers.
- Enemy pathfinding via NavMesh, **no `NavMeshAgent`** (it would fight the `CharacterController`).
- NavMesh is baked only from objects under the `Suburbs Level` root, so enemies and the player never carve holes into it.
- Every solid greybox object carries a `NavMeshModifier` with area "Not Walkable" (area index 1), so roofs and wall tops are never walkable.
- No new sound effects (Orhan's wish). No Android build in this plan.
- Code comments in English, matching the code base. Commit messages: `feat:` / `test:` / `docs:` prefix, lower case, end with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- Never edit `Raid_Suburbs.unity` on disk while the Editor has it open. Only through the builder or `unity command script eval`.
- Run EditMode tests with the Editor open: `~/.unity/bin/unity command test run --mode editor`. Recompile after code changes: `~/.unity/bin/unity recompile`, then wait until `compiling: false`.
- Do not push. Orhan decides when work is pushed.

## File Structure

| File | Responsibility |
|---|---|
| Create `Assets/_Project/Scripts/Raid/Maps/SuburbsLayout.cs` | All fixed map data: buildings, blockers, extractions, squads, containers, start. Pure C#, no scene access. |
| Create `Assets/_Project/Scripts/Raid/Maps/SuburbsNavCheck.cs` | Runtime-assembly check: every extraction, squad post and container reachable from the start on the baked NavMesh. Used by the builder and by a test. |
| Create `Assets/_Project/Scripts/Enemies/EnemyNavigator.cs` | `PathSteering.Steer` (pure) and `EnemyNavigator` (NavMesh path, corner following, straight fallback). |
| Modify `Assets/_Project/Scripts/Enemies/RangedEnemy.cs` | Use the navigator when chasing, require a clear line before shooting when a NavMesh exists. |
| Modify `Assets/_Project/Scripts/Core/SceneNames.cs` | New constant `RaidSuburbs`. |
| Modify `Assets/_Project/Scripts/Raid/RaidMaps.cs` | `suburbs` becomes available. |
| Modify `Assets/_Project/Editor/RaidSceneryBuilder.cs:243` | `MarkExits` becomes public so the new builder reuses it. |
| Create `Assets/_Project/Editor/SuburbsBuilder.cs` | The greybox builder and NavMesh bake. |
| Create `Assets/_Project/Tests/EditMode/SuburbsLayoutTests.cs` | Layout rules. |
| Create `Assets/_Project/Tests/EditMode/EnemyNavigatorTests.cs` | Steering and real NavMesh detour. |
| Create `Assets/_Project/Tests/EditMode/RaidMapsTests.cs` | Map registry and build settings. |
| Create `Assets/_Project/Tests/EditMode/SuburbsSceneTests.cs` | Reachability on the baked scene. |
| Modify `docs/next-session.md` | Handoff. |

---

### Task 1: Suburbs layout data

**Files:**
- Create: `Assets/_Project/Scripts/Raid/Maps/SuburbsLayout.cs`
- Test: `Assets/_Project/Tests/EditMode/SuburbsLayoutTests.cs`

**Interfaces:**
- Produces (used by Tasks 5 and 6), all in namespace `Dustline.Raid`:
  - `enum SuburbsZone { Entrance, LindenAllee, Park, Supermarket, School, SunsetHeights }`
  - `enum BuildingKind { House, GasStation, Supermarket, School, BusShelter, Pavilion, Garage, Villa }`
  - `enum DoorSide { North, South, East, West }`
  - `SuburbsLayout.Building` (class): `string Id; BuildingKind Kind; SuburbsZone Zone; Rect Footprint; bool Enterable; DoorSide Door;` (`Rect.x` is world x, `Rect.y` is world z)
  - `SuburbsLayout.Blocker` (class): `string Id; Rect Area;`
  - `SuburbsLayout.Extraction` (class): `string Id; string Name; Vector3 Position;`
  - `SuburbsLayout.Member` (struct): `string Prefab; int Count;`
  - `SuburbsLayout.Squad` (class): `string Id; SuburbsZone Zone; Vector3 Position; bool Boss; Member[] Members;`
  - `SuburbsLayout.ContainerSpot` (struct): `string Model; SuburbsZone Zone; float X, Z, Yaw;`
  - `SuburbsLayout.Half` (const float 55), `PlayerStart` (Vector3), arrays `Buildings`, `Blockers`, `Extractions`, `Squads`, `Containers`, and `static bool IsSolid(Vector3 p)`.

- [ ] **Step 1: Write the failing tests**

Create `Assets/_Project/Tests/EditMode/SuburbsLayoutTests.cs`:

```csharp
using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Blocker = Dustline.Raid.SuburbsLayout.Blocker;
using Squad = Dustline.Raid.SuburbsLayout.Squad;

namespace Dustline.Tests
{
    public class SuburbsLayoutTests
    {
        static IEnumerable<(string label, Vector3 point)> AllPoints()
        {
            yield return ("start", SuburbsLayout.PlayerStart);
            foreach (var e in SuburbsLayout.Extractions)
                yield return ("extraction " + e.Id, e.Position);
            foreach (var s in SuburbsLayout.Squads)
                yield return ("squad " + s.Id, s.Position);
            foreach (var c in SuburbsLayout.Containers)
                yield return ($"container {c.Model} at {c.X},{c.Z}", new Vector3(c.X, 0f, c.Z));
        }

        [Test]
        public void Buildings_StayInsideTheMap_AndDoNotOverlap()
        {
            var all = SuburbsLayout.Buildings.Select(b => (b.Id, b.Footprint))
                .Concat(SuburbsLayout.Blockers.Select(b => (b.Id, b.Area))).ToList();

            foreach (var (id, rect) in all)
            {
                Assert.GreaterOrEqual(rect.xMin, -SuburbsLayout.Half, id);
                Assert.LessOrEqual(rect.xMax, SuburbsLayout.Half, id);
                Assert.GreaterOrEqual(rect.yMin, -SuburbsLayout.Half, id);
                Assert.LessOrEqual(rect.yMax, SuburbsLayout.Half, id);
            }

            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    Assert.IsFalse(all[i].Item2.Overlaps(all[j].Item2), $"{all[i].Item1} overlaps {all[j].Item1}");
        }

        [Test]
        public void EveryPoint_IsInsideTheMap_AndNotInsideSolidThings()
        {
            foreach (var (label, p) in AllPoints())
            {
                Assert.LessOrEqual(Mathf.Abs(p.x), SuburbsLayout.Half - 1f, label);
                Assert.LessOrEqual(Mathf.Abs(p.z), SuburbsLayout.Half - 1f, label);
                Assert.IsFalse(SuburbsLayout.IsSolid(p), label + " stands inside something solid");
            }
        }

        [Test]
        public void ThreeExtractions_AreFarApart_AndNotRightAtTheStart()
        {
            Assert.AreEqual(3, SuburbsLayout.Extractions.Length);
            foreach (var e in SuburbsLayout.Extractions)
                Assert.GreaterOrEqual(Vector3.Distance(e.Position, SuburbsLayout.PlayerStart), 15f, e.Id);

            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                    Assert.GreaterOrEqual(Vector3.Distance(SuburbsLayout.Extractions[i].Position, SuburbsLayout.Extractions[j].Position), 30f);
        }

        [Test]
        public void Squads_FollowTheGdd_WithOneBossBehindTheGate()
        {
            Assert.That(SuburbsLayout.Squads.Length, Is.InRange(6, 8));
            Squad[] bosses = SuburbsLayout.Squads.Where(s => s.Boss).ToArray();
            Assert.AreEqual(1, bosses.Length);
            Assert.AreEqual(SuburbsZone.SunsetHeights, bosses[0].Zone);
            foreach (Squad s in SuburbsLayout.Squads)
            {
                Assert.IsNotEmpty(s.Members, s.Id);
                Assert.IsTrue(s.Members.All(m => m.Count > 0), s.Id);
            }
        }

        [Test]
        public void EveryZone_HasABuilding_AndAtLeastThreeContainers()
        {
            foreach (SuburbsZone zone in System.Enum.GetValues(typeof(SuburbsZone)))
            {
                Assert.IsTrue(SuburbsLayout.Buildings.Any(b => b.Zone == zone), zone + " has no building");
                Assert.GreaterOrEqual(SuburbsLayout.Containers.Count(c => c.Zone == zone), 3, zone + " has too few containers");
            }
        }

        [Test]
        public void ContainerModels_AndEnemyPrefabs_Exist()
        {
            foreach (string model in SuburbsLayout.Containers.Select(c => c.Model).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Containers/Container_{model}.prefab"), model);

            foreach (string prefab in SuburbsLayout.Squads.SelectMany(s => s.Members).Select(m => m.Prefab).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/{prefab}.prefab"), prefab);
        }

        [Test]
        public void TheGate_IsTheOnlyWayNorth()
        {
            Blocker[] fence = SuburbsLayout.Blockers.Where(b => b.Id.StartsWith("fence")).OrderBy(b => b.Area.xMin).ToArray();
            Assert.AreEqual(2, fence.Length);
            Assert.AreEqual(-SuburbsLayout.Half, fence[0].Area.xMin, 0.01f);
            Assert.AreEqual(SuburbsLayout.Half, fence[1].Area.xMax, 0.01f);
            Assert.AreEqual(SuburbsLayout.GateWidth, fence[1].Area.xMin - fence[0].Area.xMax, 0.01f);
            Assert.AreEqual(fence[0].Area.yMin, fence[1].Area.yMin, 0.01f);

            // everything past the fence lies north of it
            float fenceZ = fence[0].Area.yMax;
            Assert.Greater(SuburbsLayout.Extractions.First(e => e.Id == "rail").Position.z, fenceZ);
        }
    }
}
```

- [ ] **Step 2: Run the tests to see them fail**

Run: `~/.unity/bin/unity recompile` then `~/.unity/bin/unity command test run --mode editor`
Expected: compile error "The name 'SuburbsLayout' does not exist" (class not written yet).

- [ ] **Step 3: Write the layout**

Create `Assets/_Project/Scripts/Raid/Maps/SuburbsLayout.cs`:

```csharp
using UnityEngine;

namespace Dustline.Raid
{
    public enum SuburbsZone { Entrance, LindenAllee, Park, Supermarket, School, SunsetHeights }

    public enum BuildingKind { House, GasStation, Supermarket, School, BusShelter, Pavilion, Garage, Villa }

    public enum DoorSide { North, South, East, West }

    // Everything fixed about Tungelheim Suburbs, as plain data. Meters, centered on (0, 0), x and z from -Half to +Half.
    // The camera looks from -x/-z and the player starts in that corner. Rect.x is world x, Rect.y is world z.
    // A wall of fence runs along z = 38 with one gate: everything north of it (the boss compound and the rail crossing)
    // is only reachable through the gate.
    public static class SuburbsLayout
    {
        public const float Half = 55f;
        public const float GateWidth = 4f;
        public static readonly Vector3 PlayerStart = new Vector3(-48f, 0f, -48f);

        public const string Scavenger = "Enemy_Ranged";
        public const string Raider = "Enemy_Raider";
        // stands in for the Block Captain until milestone 4 adds his own prefab
        public const string BossPrefab = "Enemy_Warlord";

        public sealed class Building
        {
            public readonly string Id;
            public readonly BuildingKind Kind;
            public readonly SuburbsZone Zone;
            public readonly Rect Footprint;
            public readonly bool Enterable;
            public readonly DoorSide Door;

            public Building(string id, BuildingKind kind, SuburbsZone zone, float x, float z, float width, float depth, bool enterable, DoorSide door)
            {
                Id = id;
                Kind = kind;
                Zone = zone;
                Footprint = new Rect(x - width * 0.5f, z - depth * 0.5f, width, depth);
                Enterable = enterable;
                Door = door;
            }
        }

        public sealed class Blocker
        {
            public readonly string Id;
            public readonly Rect Area;

            public Blocker(string id, float xMin, float zMin, float width, float depth)
            {
                Id = id;
                Area = new Rect(xMin, zMin, width, depth);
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
            public readonly SuburbsZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;

            public Squad(string id, SuburbsZone zone, float x, float z, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = new Vector3(x, 0f, z);
                Boss = boss;
                Members = members;
            }
        }

        public readonly struct ContainerSpot
        {
            public readonly string Model;
            public readonly SuburbsZone Zone;
            public readonly float X, Z, Yaw;

            public ContainerSpot(string model, SuburbsZone zone, float x, float z, float yaw = 0f)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
            }
        }

        static Building House(string id, float x, float z, DoorSide door) =>
            new Building(id, BuildingKind.House, SuburbsZone.LindenAllee, x, z, 9f, 8f, true, door);

        static Building Villa(string id, float x, float z, float width, float depth) =>
            new Building(id, BuildingKind.Villa, SuburbsZone.SunsetHeights, x, z, width, depth, true, DoorSide.South);

        public static readonly Building[] Buildings =
        {
            // zone 1: the way in
            new Building("gas_station", BuildingKind.GasStation, SuburbsZone.Entrance, -34f, -42f, 14f, 10f, true, DoorSide.North),
            new Building("bus_shelter", BuildingKind.BusShelter, SuburbsZone.Entrance, -44f, -34f, 6f, 3f, false, DoorSide.North),

            // zone 2: Linden Allee runs east-west at z -18 to -10, houses on both sides
            House("house_s1", -12f, -24f, DoorSide.North), House("house_s2", 0f, -24f, DoorSide.North),
            House("house_s3", 12f, -24f, DoorSide.North), House("house_s4", 24f, -24f, DoorSide.North),
            House("house_n1", -12f, -4f, DoorSide.South), House("house_n2", 0f, -4f, DoorSide.South),
            House("house_n3", 12f, -4f, DoorSide.South), House("house_n4", 24f, -4f, DoorSide.South),
            new Building("garage_1", BuildingKind.Garage, SuburbsZone.LindenAllee, 36f, -24f, 7f, 6f, true, DoorSide.North),
            new Building("garage_2", BuildingKind.Garage, SuburbsZone.LindenAllee, 36f, -4f, 7f, 6f, true, DoorSide.South),

            // zone 3: park
            new Building("pavilion", BuildingKind.Pavilion, SuburbsZone.Park, -28f, 34f, 6f, 6f, false, DoorSide.South),

            // zone 4: supermarket, parking lot to the south
            new Building("supermarket", BuildingKind.Supermarket, SuburbsZone.Supermarket, 12f, 24f, 28f, 16f, true, DoorSide.South),

            // zone 5: school, an L of two wings around the yard
            new Building("school_main", BuildingKind.School, SuburbsZone.School, 44f, 32f, 20f, 9f, true, DoorSide.South),
            new Building("school_gym", BuildingKind.School, SuburbsZone.School, 49.5f, 19f, 9f, 16f, true, DoorSide.West),

            // zone 6: Sunset Heights, north of the fence
            Villa("villa_boss", 10f, 47f, 14f, 10f), Villa("villa_1", -2f, 46f, 7f, 8f), Villa("villa_2", 22f, 46f, 8f, 8f),
            Villa("villa_w1", -30f, 46f, 9f, 8f), Villa("villa_w2", -44f, 46f, 9f, 8f),
        };

        // things you cannot cross and that are not houses: the pond and the fence with its gate (x 8 to 12)
        public static readonly Blocker[] Blockers =
        {
            new Blocker("pond", -43f, 14f, 16f, 16f),
            new Blocker("fence_west", -Half, 38f, Half + 8f, 1f),
            new Blocker("fence_east", 12f, 38f, Half - 12f, 1f),
        };

        public static readonly Extraction[] Extractions =
        {
            new Extraction("bus", "Bus Hall", -22f, -48f),
            new Extraction("drain", "Drain Outlet", 52f, -14f),
            new Extraction("rail", "Rail Crossing", 46f, 50f),
        };

        public static readonly Squad[] Squads =
        {
            new Squad("entrance", SuburbsZone.Entrance, -26f, -36f, false, new Member(Scavenger, 2)),
            new Squad("allee_west", SuburbsZone.LindenAllee, -4f, -14f, false, new Member(Raider, 2)),
            new Squad("allee_house", SuburbsZone.LindenAllee, -12f, -4f, false, new Member(Scavenger, 2)),
            new Squad("allee_east", SuburbsZone.LindenAllee, 22f, -14f, false, new Member(Raider, 2)),
            new Squad("park", SuburbsZone.Park, -22f, 24f, false, new Member(Raider, 1), new Member(Scavenger, 1)),
            new Squad("market", SuburbsZone.Supermarket, 12f, 10f, false, new Member(Raider, 3)),
            new Squad("school", SuburbsZone.School, 42f, 22f, false, new Member(Raider, 3)),
            new Squad("boss", SuburbsZone.SunsetHeights, 10f, 41f, true, new Member(BossPrefab, 1), new Member(Raider, 2)),
        };

        public static readonly ContainerSpot[] Containers =
        {
            new ContainerSpot("MedicalBox", SuburbsZone.Entrance, -34f, -42f), new ContainerSpot("SupplyCrate", SuburbsZone.Entrance, -30f, -34f),
            new ContainerSpot("Toolbox", SuburbsZone.Entrance, -36f, -50f), new ContainerSpot("Suitcase", SuburbsZone.Entrance, -44f, -30f),

            new ContainerSpot("MedicalBox", SuburbsZone.LindenAllee, -12f, -24f), new ContainerSpot("DuffelBag", SuburbsZone.LindenAllee, 0f, -24f),
            new ContainerSpot("Suitcase", SuburbsZone.LindenAllee, 12f, -4f), new ContainerSpot("SupplyCrate", SuburbsZone.LindenAllee, 24f, -24f),
            new ContainerSpot("Toolbox", SuburbsZone.LindenAllee, 36f, -24f), new ContainerSpot("Suitcase", SuburbsZone.LindenAllee, 0f, -4f),

            new ContainerSpot("SupplyCrate", SuburbsZone.Park, -20f, 30f), new ContainerSpot("Toolbox", SuburbsZone.Park, -24f, 34f),
            new ContainerSpot("MedicalBox", SuburbsZone.Park, -16f, 16f),

            new ContainerSpot("SupplyCrate", SuburbsZone.Supermarket, 5f, 22f), new ContainerSpot("DuffelBag", SuburbsZone.Supermarket, 18f, 22f),
            new ContainerSpot("MedicalBox", SuburbsZone.Supermarket, 12f, 28f), new ContainerSpot("Suitcase", SuburbsZone.Supermarket, 22f, 20f),

            new ContainerSpot("MedicalBox", SuburbsZone.School, 40f, 32f), new ContainerSpot("SupplyCrate", SuburbsZone.School, 50f, 30f),
            new ContainerSpot("DuffelBag", SuburbsZone.School, 49f, 18f), new ContainerSpot("Suitcase", SuburbsZone.School, 49f, 24f),

            new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 10f, 48f), new ContainerSpot("DuffelBag", SuburbsZone.SunsetHeights, -2f, 46f),
            new ContainerSpot("WeaponCase", SuburbsZone.SunsetHeights, 22f, 46f), new ContainerSpot("SupplyCrate", SuburbsZone.SunsetHeights, 46f, 48f),
        };

        // True if the point is inside a blocker or a building nobody can enter.
        public static bool IsSolid(Vector3 p)
        {
            foreach (Blocker b in Blockers)
                if (Inside(b.Area, p))
                    return true;
            foreach (Building b in Buildings)
                if (!b.Enterable && Inside(b.Footprint, p))
                    return true;
            return false;
        }

        static bool Inside(Rect r, Vector3 p) => p.x >= r.xMin && p.x <= r.xMax && p.z >= r.yMin && p.z <= r.yMax;
    }
}
```

- [ ] **Step 4: Run the tests and make sure they pass**

Run: `~/.unity/bin/unity recompile`, wait for `compiling: false`, then `~/.unity/bin/unity command test run --mode editor`
Expected: all `SuburbsLayoutTests` pass (7 tests). If `Buildings_StayInsideTheMap_AndDoNotOverlap` names two overlapping ids, move the later one by a few meters in the table above and re-run. The test is the source of truth, the numbers are a starting point.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts/Raid/Maps Assets/_Project/Tests/EditMode/SuburbsLayoutTests.cs Assets/_Project/Tests/EditMode/SuburbsLayoutTests.cs.meta
git commit -m "feat: layout data for the Tungelheim Suburbs map

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 2: Enemy navigator

**Files:**
- Create: `Assets/_Project/Scripts/Enemies/EnemyNavigator.cs`
- Test: `Assets/_Project/Tests/EditMode/EnemyNavigatorTests.cs`

**Interfaces:**
- Produces (used by Task 3), namespace `Dustline.Enemies`:
  - `static class PathSteering { static Vector3 Steer(Vector3 from, Vector3[] corners, ref int index, float reach, Vector3 goal) }` returns a flat, normalized direction to the next corner, or straight to `goal` when no corner is left.
  - `sealed class EnemyNavigator { bool HasPath { get; } Vector3 Direction(Vector3 from, Vector3 goal, float time) }` returns a flat, normalized direction. Without a NavMesh or path, `HasPath` is false and the direction is straight to `goal`.

- [ ] **Step 1: Write the failing tests**

Create `Assets/_Project/Tests/EditMode/EnemyNavigatorTests.cs`:

```csharp
using System.Collections.Generic;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Tests
{
    public class EnemyNavigatorTests
    {
        // far away from the map, so a NavMesh of an open scene never gets in the way
        static readonly Vector3 Arena = new Vector3(5000f, 0f, 5000f);

        NavMeshDataInstance instance;

        [TearDown]
        public void TearDown()
        {
            if (instance.valid)
                NavMesh.RemoveNavMeshData(instance);
        }

        [Test]
        public void Steer_WalksToTheNextCorner_AndSkipsReachedOnes()
        {
            var corners = new[] { new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0f, 0f), new Vector3(0f, 0f, 10f) };
            int index = 1;
            Vector3 dir = PathSteering.Steer(Vector3.zero, corners, ref index, 0.6f, new Vector3(0f, 0f, 10f));

            Assert.AreEqual(2, index, "the corner 0.2 m away counts as reached");
            Assert.AreEqual(1f, dir.z, 0.001f);
            Assert.AreEqual(0f, dir.y, 0.001f);
        }

        [Test]
        public void Steer_WithoutCorners_GoesStraightToTheGoal()
        {
            int index = 1;
            Vector3 dir = PathSteering.Steer(Vector3.zero, new Vector3[0], ref index, 0.6f, new Vector3(3f, 2f, 0f));
            Assert.AreEqual(1f, dir.x, 0.001f);
            Assert.AreEqual(0f, dir.y, 0.001f);
        }

        [Test]
        public void NoNavMesh_FallsBackToStraight()
        {
            var nav = new EnemyNavigator();
            Vector3 from = new Vector3(9000f, 1f, 9000f);
            Vector3 dir = nav.Direction(from, from + new Vector3(0f, 0f, 8f), 0f);

            Assert.IsFalse(nav.HasPath);
            Assert.AreEqual(1f, dir.z, 0.001f);
        }

        [Test]
        public void AWall_IsWalkedAround()
        {
            BuildArena();
            var nav = new EnemyNavigator();
            Vector3 from = Arena + new Vector3(-10f, 0f, 0f);
            Vector3 goal = Arena + new Vector3(10f, 0f, 0f);

            Vector3 dir = nav.Direction(from, goal, 0f);

            Assert.IsTrue(nav.HasPath);
            Assert.Greater(Mathf.Abs(dir.z), 0.3f, "the first leg leaves the straight line to get around the wall");
        }

        // a 40 x 40 m floor with a wall (not walkable) across the middle, 20 m long
        void BuildArena()
        {
            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box, size = new Vector3(40f, 0.1f, 40f), area = 0,
                    transform = Matrix4x4.TRS(Arena + new Vector3(0f, -0.05f, 0f), Quaternion.identity, Vector3.one)
                },
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box, size = new Vector3(1f, 3f, 20f), area = 1,
                    transform = Matrix4x4.TRS(Arena + new Vector3(0f, 1.5f, 0f), Quaternion.identity, Vector3.one)
                },
            };

            NavMeshData data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources,
                new Bounds(Arena, new Vector3(50f, 10f, 50f)), Arena, Quaternion.identity);
            instance = NavMesh.AddNavMeshData(data);
        }
    }
}
```

- [ ] **Step 2: Run to verify failure**

Run: `~/.unity/bin/unity recompile`
Expected: compile error "The type or namespace name 'PathSteering' could not be found".

- [ ] **Step 3: Implement**

Create `Assets/_Project/Scripts/Enemies/EnemyNavigator.cs`:

```csharp
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // The pure part of path following: which way to walk, given the corners of a path.
    public static class PathSteering
    {
        // corners[0] is the start of the path, so following begins at index 1. Corners closer than `reach` are skipped.
        // Flat and normalized. Without a corner left it points straight at the goal.
        public static Vector3 Steer(Vector3 from, Vector3[] corners, ref int index, float reach, Vector3 goal)
        {
            while (corners != null && index < corners.Length)
            {
                Vector3 to = corners[index] - from;
                to.y = 0f;
                if (to.sqrMagnitude > reach * reach)
                    return to.normalized;
                index++;
            }

            Vector3 straight = goal - from;
            straight.y = 0f;
            return straight.sqrMagnitude > 1e-6f ? straight.normalized : Vector3.zero;
        }
    }

    // Lets an enemy walk around walls: asks the NavMesh for a path now and then and hands out the direction to the next
    // corner. It does not move anything itself (the enemy has a CharacterController, so no NavMeshAgent). Without a
    // baked NavMesh, as in Valeria, or without a path, it points straight at the goal and HasPath stays false.
    public sealed class EnemyNavigator
    {
        const float RepathSeconds = 0.4f;
        const float CornerReach = 0.6f;
        const float SnapDistance = 3f;
        const float GoalMovedSqr = 4f;

        readonly NavMeshPath path = new NavMeshPath();
        Vector3[] corners = new Vector3[0];
        int next = 1;
        float nextRepath;
        Vector3 pathGoal;

        public bool HasPath { get; private set; }

        public Vector3 Direction(Vector3 from, Vector3 goal, float time)
        {
            if (time >= nextRepath || (goal - pathGoal).sqrMagnitude > GoalMovedSqr)
            {
                Repath(from, goal);
                nextRepath = time + RepathSeconds;
            }

            return PathSteering.Steer(from, corners, ref next, CornerReach, goal);
        }

        void Repath(Vector3 from, Vector3 goal)
        {
            pathGoal = goal;
            HasPath = false;
            corners = new Vector3[0];
            next = 1;

            if (!NavMesh.SamplePosition(from, out NavMeshHit a, SnapDistance, NavMesh.AllAreas))
                return;
            if (!NavMesh.SamplePosition(goal, out NavMeshHit b, SnapDistance, NavMesh.AllAreas))
                return;
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid)
                return;

            corners = path.corners;
            HasPath = corners.Length > 1;
        }
    }
}
```

- [ ] **Step 4: Run tests and verify they pass**

Run: `~/.unity/bin/unity recompile`, wait for `compiling: false`, `~/.unity/bin/unity command test run --mode editor`
Expected: the 4 `EnemyNavigatorTests` pass. If `AWall_IsWalkedAround` fails because no NavMesh was built (HasPath false), check that the `NavMeshBuildSource` shape/size are applied (Box sources need `size`, not `transform.scale`) and that `NavMesh.GetSettingsByID(0)` is the humanoid agent.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts/Enemies/EnemyNavigator.cs Assets/_Project/Scripts/Enemies/EnemyNavigator.cs.meta Assets/_Project/Tests/EditMode/EnemyNavigatorTests.cs Assets/_Project/Tests/EditMode/EnemyNavigatorTests.cs.meta
git commit -m "feat: enemy navigator that follows NavMesh paths

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 3: RangedEnemy uses the navigator

**Files:**
- Modify: `Assets/_Project/Scripts/Enemies/RangedEnemy.cs` (fields near line 31, `Awake`, the engaged block of `Update`, `ChooseMovement`)

**Interfaces:**
- Consumes: `EnemyNavigator.Direction(Vector3, Vector3, float)` and `EnemyNavigator.HasPath` from Task 2.
- Produces: no new public API. Behavior: with a NavMesh, enemies walk around walls and only shoot with a clear line. Without one, nothing changes.

There is no existing movement test for `RangedEnemy`. The Valeria behavior is guarded by the `HasPath` condition. Verification is Step 4 (existing tests green) and Task 6 (play).

- [ ] **Step 1: Add the fields and the creation**

In `RangedEnemy.cs`, after the line `float verticalVelocity;` add:

```csharp
        // walks around walls when the scene has a NavMesh; stays idle logic-wise otherwise
        readonly EnemyNavigator navigator = new EnemyNavigator();
        float nextLineCheck;
        bool lineOpen = true;
        static readonly RaycastHit[] lineHits = new RaycastHit[8];
```

- [ ] **Step 2: Replace the engaged block in `Update`**

Replace this block:

```csharp
                if (engaged && distance > 0.01f)
                {
                    Vector3 toward = offset / distance;
                    FaceTowards(toward);
                    if (seen)
                    {
                        if (!UpdateThrowing(distance))
                            UpdateShooting(toward, distance);

                        // Stand still while winding up, so the shot is readable.
                        if (!windingUp && !throwing)
                            desired = ChooseMovement(toward, distance);
                    }
                    else
                    {
                        // out of the picture: no shots from nowhere, come closer first
                        windingUp = false;
                        throwing = false;
                        burstLeft = 0;
                        desired = toward * definition.MoveSpeed;
                    }
                }
```

with:

```csharp
                if (engaged && distance > 0.01f)
                {
                    Vector3 toward = offset / distance;
                    // around walls when there is a NavMesh, straight at the player when not
                    Vector3 walk = navigator.Direction(transform.position, target.transform.position, Time.time);
                    // with a NavMesh: no shots into stone, walk until there is a line to the player
                    bool openShot = !navigator.HasPath || HasClearShot();
                    FaceTowards(openShot ? toward : walk);
                    if (seen && openShot)
                    {
                        if (!UpdateThrowing(distance))
                            UpdateShooting(toward, distance);

                        // Stand still while winding up, so the shot is readable.
                        if (!windingUp && !throwing)
                            desired = ChooseMovement(toward, walk, distance);
                    }
                    else
                    {
                        // out of the picture or behind a wall: no shots from nowhere, come closer first
                        windingUp = false;
                        throwing = false;
                        burstLeft = 0;
                        desired = walk * definition.MoveSpeed;
                    }
                }
```

- [ ] **Step 3: Change `ChooseMovement` and add `HasClearShot`**

Replace the method head and the first branch:

```csharp
        Vector3 ChooseMovement(Vector3 toward, float distance)
        {
            float speed = definition.MoveSpeed;

            if (distance > definition.PreferredMaxDistance)
                return toward * speed;
```

with:

```csharp
        Vector3 ChooseMovement(Vector3 toward, Vector3 walk, float distance)
        {
            float speed = definition.MoveSpeed;

            if (distance > definition.PreferredMaxDistance)
                return walk * speed;
```

Add this method directly below `ChooseMovement`:

```csharp
        // True if nothing solid stands between this enemy and the player. Looked up five times a second, only when a
        // NavMesh exists (so never in Valeria).
        bool HasClearShot()
        {
            if (Time.time < nextLineCheck)
                return lineOpen;

            nextLineCheck = Time.time + 0.2f;
            Vector3 delta = target.transform.position - transform.position;
            float length = delta.magnitude;
            lineOpen = true;
            if (length < 0.01f)
                return true;

            int count = Physics.RaycastNonAlloc(transform.position, delta / length, lineHits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // bodies of the player and other enemies do not block, walls, houses and cover do
                if (lineHits[i].collider.GetComponentInParent<Health>() == null)
                {
                    lineOpen = false;
                    break;
                }
            }

            return lineOpen;
        }
```

Also update the class comment: replace `// No cover and no pathfinding yet, the slice map is open ground.` with `// With a NavMesh in the scene it walks around walls and waits for a clear line before it shoots.`

- [ ] **Step 4: Compile and run all tests**

Run: `~/.unity/bin/unity recompile`, wait for `compiling: false`, `~/.unity/bin/unity command test run --mode editor`
Expected: no compile errors, all tests green (previous 250 plus the new ones from Tasks 1 and 2).

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts/Enemies/RangedEnemy.cs
git commit -m "feat: enemies walk around walls and need a clear line to shoot

Only active when the scene has a NavMesh, Valeria plays as before.

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 4: Register the map

**Files:**
- Modify: `Assets/_Project/Scripts/Core/SceneNames.cs`
- Modify: `Assets/_Project/Scripts/Raid/RaidMaps.cs` (the `suburbs` entry)
- Modify: `Assets/_Project/Editor/RaidSceneryBuilder.cs:243` (`MarkExits` visibility)
- Test: `Assets/_Project/Tests/EditMode/RaidMapsTests.cs`

**Interfaces:**
- Produces: `SceneNames.RaidSuburbs == "Raid_Suburbs"`; `RaidMaps.Get("suburbs").Available == true`; `RaidSceneryBuilder.MarkExits(Scene)` is `public static` (used by Task 5).

- [ ] **Step 1: Write the failing test**

Create `Assets/_Project/Tests/EditMode/RaidMapsTests.cs`:

```csharp
using System.Linq;
using Dustline.Core;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;

namespace Dustline.Tests
{
    public class RaidMapsTests
    {
        [Test]
        public void Suburbs_IsPlayable_AndItsSceneIsInTheBuildSettings()
        {
            RaidMap map = RaidMaps.Get("suburbs");
            Assert.IsTrue(map.Available);
            Assert.AreEqual(SceneNames.RaidSuburbs, map.Scene);
            Assert.AreEqual("Raid_Suburbs", SceneNames.RaidSuburbs);

            bool inBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith("/Raid_Suburbs.unity"));
            Assert.IsTrue(inBuild, "run Dustline > Build Suburbs (Greybox), it adds the scene to the build settings");
        }

        [Test]
        public void OnlyTheIndustrialZone_IsStillAnnounced()
        {
            string[] announced = RaidMaps.All.Where(m => !m.Available).Select(m => m.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "industrial" }, announced);
        }
    }
}
```

- [ ] **Step 2: Run to verify failure**

Run: `~/.unity/bin/unity recompile`
Expected: compile error, `SceneNames.RaidSuburbs` does not exist.

- [ ] **Step 3: Implement**

`SceneNames.cs`: add after `Raid`:

```csharp
        public const string RaidSuburbs = "Raid_Suburbs";
```

`RaidMaps.cs`: replace the `suburbs` entry with

```csharp
            new RaidMap
            {
                Id = "suburbs", Name = "Tungelheim Suburbs", Tagline = "Rows of houses, cars and crossfire",
                Description = "Streets and gardens, a lot of cover and a lot of raiders. Houses you can walk into, a supermarket, a school and a gated block at the far end where the Block Captain sits. " +
                              "Better crates, tougher fights.",
                Difficulty = RaidDifficulty.Medium, Enemies = "Raiders in squads", Loot = "Uncommon to epic", Boss = "Block Captain",
                Scene = Dustline.Core.SceneNames.RaidSuburbs
            },
```

Also change the class comment above `RaidMap` from "Only the first one exists as a scene so far; the others are announced." to "The first two exist as scenes; the others are announced."

`RaidSceneryBuilder.cs`: change `static void MarkExits(Scene scene)` to `public static void MarkExits(Scene scene)`.

- [ ] **Step 4: Run tests**

Run: `~/.unity/bin/unity recompile`, then the test run.
Expected: `OnlyTheIndustrialZone_IsStillAnnounced` passes. `Suburbs_IsPlayable_AndItsSceneIsInTheBuildSettings` still **fails** on the build settings assertion until Task 5 has run. That is expected, do not skip it.

- [ ] **Step 5: Commit**

```bash
git add Assets/_Project/Scripts/Core/SceneNames.cs Assets/_Project/Scripts/Raid/RaidMaps.cs Assets/_Project/Editor/RaidSceneryBuilder.cs Assets/_Project/Tests/EditMode/RaidMapsTests.cs Assets/_Project/Tests/EditMode/RaidMapsTests.cs.meta
git commit -m "feat: Tungelheim Suburbs is a selectable raid map

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

---

### Task 5: Greybox builder and NavMesh

**Files:**
- Create: `Assets/_Project/Scripts/Raid/Maps/SuburbsNavCheck.cs`
- Create: `Assets/_Project/Editor/SuburbsBuilder.cs`
- Test: `Assets/_Project/Tests/EditMode/SuburbsSceneTests.cs`

**Interfaces:**
- Consumes: everything from Task 1, `RaidSceneryBuilder.MarkExits(Scene)` from Task 4, enemy prefabs `Assets/_Project/Prefabs/Enemies/<name>.prefab`, container prefabs `Assets/_Project/Prefabs/Containers/Container_<model>.prefab`.
- Produces: menu `Dustline/Build Suburbs (Greybox)`, scene `Assets/_Project/Scenes/Raid_Suburbs.unity` (in the build settings), NavMesh asset `Assets/_Project/Scenes/Raid_Suburbs_NavMesh.asset`, and `SuburbsNavCheck.Run() : string` (empty string means everything is reachable).

- [ ] **Step 1: Write the reachability check (runtime assembly)**

Create `Assets/_Project/Scripts/Raid/Maps/SuburbsNavCheck.cs`:

```csharp
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every extraction, squad post and container of the layout.
    // Returns an empty string when all of them are reachable, otherwise one line per problem.
    public static class SuburbsNavCheck
    {
        const float Snap = 3f;

        public static string Run()
        {
            var report = new StringBuilder();
            if (!NavMesh.SamplePosition(SuburbsLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            foreach (SuburbsLayout.Extraction e in SuburbsLayout.Extractions)
                Check(report, start.position, "extraction " + e.Id, e.Position);
            foreach (SuburbsLayout.Squad s in SuburbsLayout.Squads)
                Check(report, start.position, "squad " + s.Id, s.Position);
            foreach (SuburbsLayout.ContainerSpot c in SuburbsLayout.Containers)
                Check(report, start.position, $"container {c.Model} at {c.X},{c.Z}", new Vector3(c.X, 0f, c.Z));

            return report.ToString();
        }

        static void Check(StringBuilder report, Vector3 from, string label, Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out NavMeshHit to, Snap, NavMesh.AllAreas))
            {
                report.AppendLine(label + ": not on the NavMesh");
                return;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                report.AppendLine(label + ": no complete path from the start");
        }
    }
}
```

- [ ] **Step 2: Write the failing scene test**

Create `Assets/_Project/Tests/EditMode/SuburbsSceneTests.cs`:

```csharp
using System.IO;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;

namespace Dustline.Tests
{
    public class SuburbsSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Suburbs.unity";

        [Test]
        public void Greybox_EverythingIsReachableFromTheStart()
        {
            if (!File.Exists(ScenePath))
                Assert.Fail("Raid_Suburbs.unity is missing, run Dustline > Build Suburbs (Greybox)");

            string previous = EditorSceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Assert.AreEqual("", SuburbsNavCheck.Run());
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }
        }
    }
}
```

Add `using UnityEditor.SceneManagement;` is already present; `OpenSceneMode` lives in `UnityEditor.SceneManagement`, so no further using is needed.

- [ ] **Step 3: Run to verify failure**

Run: `~/.unity/bin/unity recompile`, then the test run.
Expected: `Greybox_EverythingIsReachableFromTheStart` fails with "Raid_Suburbs.unity is missing".

- [ ] **Step 4: Write the builder**

Create `Assets/_Project/Editor/SuburbsBuilder.cs`:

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
    // Builds the greybox of Tungelheim Suburbs from SuburbsLayout: boxes for what is solid, hollow houses with a door
    // for what you can enter, the start, three exits, containers and enemy squads, then bakes the NavMesh. The scene is a
    // copy of Raid.unity (player, camera, HUD and RaidManager come along), emptied of Valeria. Safe to run again.
    public static class SuburbsBuilder
    {
        const string SourceScene = "Assets/_Project/Scenes/Raid.unity";
        const string TargetScene = "Assets/_Project/Scenes/Raid_Suburbs.unity";
        const string NavMeshAsset = "Assets/_Project/Scenes/Raid_Suburbs_NavMesh.asset";
        const string MaterialFolder = "Assets/_Project/Art/Materials";
        const string ContainerFolder = "Assets/_Project/Prefabs/Containers";
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";
        const string LevelRoot = "Suburbs Level";
        const float WallThickness = 0.3f;
        const float EnemyHeight = 1.1f;

        // Valeria content that does not belong into the new scene
        static readonly string[] Valeria =
        {
            "Tutorial", "Raid Forest", "Raid Props", "Raid Environment", "Ground (Placeholder)", "Raid Bounds", "Containers", LevelRoot
        };

        [MenuItem("Dustline/Build Suburbs (Greybox)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!File.Exists(TargetScene) && !AssetDatabase.CopyAsset(SourceScene, TargetScene))
            {
                Debug.LogError("Could not copy " + SourceScene);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            Clear(scene);

            var level = new GameObject(LevelRoot);
            SceneManager.MoveGameObjectToScene(level, scene);
            BuildGround(level.transform);
            BuildBoundary(level.transform);
            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
            {
                if (b.Enterable)
                    BuildHollow(level.transform, b, Grey("Wall", new Color(0.62f, 0.6f, 0.56f)));
                else
                    BuildSolid(level.transform, b.Id, b.Footprint, Height(b.Kind), Grey("Wall", new Color(0.62f, 0.6f, 0.56f)));
            }

            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
                BuildSolid(level.transform, b.Id, b.Area, b.Id == "pond" ? 0.8f : 2f, Grey("Blocker", new Color(0.35f, 0.45f, 0.55f)));

            PlaceStart(scene);
            PlaceExtractions(scene);
            PlaceContainers(scene);
            PlaceEnemies(scene);
            BakeNavMesh(level);
            AddToBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            string problems = SuburbsNavCheck.Run();
            if (problems.Length > 0)
                Debug.LogWarning("Suburbs greybox built, but:\n" + problems);
            else
                Debug.Log("Suburbs greybox built, everything reachable.");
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

        // ----- geometry -----

        static void BuildGround(Transform parent)
        {
            float size = SuburbsLayout.Half * 2f + 4f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Ground";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, -0.1f, 0f);
            go.transform.localScale = new Vector3(size, 0.2f, size);
            go.GetComponent<Renderer>().sharedMaterial = Grey("Ground", new Color(0.55f, 0.47f, 0.35f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static void BuildBoundary(Transform parent)
        {
            float h = SuburbsLayout.Half, span = h * 2f + 2f;
            var sides = new[] { ("N", 0f, h + 0.5f, span, 1f), ("S", 0f, -h - 0.5f, span, 1f), ("E", h + 0.5f, 0f, 1f, span), ("W", -h - 0.5f, 0f, 1f, span) };
            foreach (var (name, x, z, sx, sz) in sides)
            {
                GameObject wall = Slab(parent, "Boundary_" + name, x, z, sx, sz, 4f, Grey("Wall", Color.grey));
                wall.GetComponent<Renderer>().enabled = false;
            }
        }

        static void BuildSolid(Transform parent, string name, Rect area, float height, Material material) =>
            Slab(parent, name, area.center.x, area.center.y, area.width, area.height, height, material);

        // four walls, one of them with a door gap in the middle, no roof (the greybox is looked into from above)
        static void BuildHollow(Transform parent, SuburbsLayout.Building b, Material material)
        {
            Rect r = b.Footprint;
            float h = Height(b.Kind), t = WallThickness;
            float door = b.Kind == BuildingKind.Supermarket || b.Kind == BuildingKind.School ? 4f : 2.4f;

            void Segment(string name, bool alongX, float fixedAt, float from, float to)
            {
                float mid = (from + to) * 0.5f, length = to - from;
                if (alongX)
                    Slab(parent, $"{b.Id}_{name}", mid, fixedAt, length, t, h, material);
                else
                    Slab(parent, $"{b.Id}_{name}", fixedAt, mid, t, length, h, material);
            }

            void Wall(string name, bool alongX, float fixedAt, float from, float to, bool hasDoor)
            {
                if (!hasDoor)
                {
                    Segment(name, alongX, fixedAt, from, to);
                    return;
                }

                float mid = (from + to) * 0.5f;
                Segment(name + "_a", alongX, fixedAt, from, mid - door * 0.5f);
                Segment(name + "_b", alongX, fixedAt, mid + door * 0.5f, to);
            }

            Wall("S", true, r.yMin + t * 0.5f, r.xMin, r.xMax, b.Door == DoorSide.South);
            Wall("N", true, r.yMax - t * 0.5f, r.xMin, r.xMax, b.Door == DoorSide.North);
            Wall("W", false, r.xMin + t * 0.5f, r.yMin, r.yMax, b.Door == DoorSide.West);
            Wall("E", false, r.xMax - t * 0.5f, r.yMin, r.yMax, b.Door == DoorSide.East);
        }

        // a solid box that is never walkable, not even on its top, so no NavMesh islands form on roofs and walls
        static GameObject Slab(Transform parent, string name, float cx, float cz, float sx, float sz, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(cx, height * 0.5f, cz);
            go.transform.localScale = new Vector3(sx, height, sz);
            go.GetComponent<Renderer>().sharedMaterial = material;
            var modifier = go.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // built-in "Not Walkable"
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static float Height(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.GasStation: return 4f;
                case BuildingKind.Supermarket:
                case BuildingKind.School: return 5f;
                case BuildingKind.Villa: return 4f;
                case BuildingKind.BusShelter: return 2.5f;
                default: return 3f;
            }
        }

        static Material Grey(string name, Color color)
        {
            string path = $"{MaterialFolder}/Greybox_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ----- content -----

        static void PlaceStart(Scene scene)
        {
            GameObject player = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Player (Placeholder)");
            if (player == null)
            {
                Debug.LogWarning("No 'Player (Placeholder)' in the scene.");
                return;
            }

            Vector3 p = player.transform.position;
            player.transform.position = new Vector3(SuburbsLayout.PlayerStart.x, p.y, SuburbsLayout.PlayerStart.z);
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

            for (int i = 0; i < SuburbsLayout.Extractions.Length; i++)
            {
                SuburbsLayout.Extraction e = SuburbsLayout.Extractions[i];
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
            foreach (SuburbsLayout.ContainerSpot spot in SuburbsLayout.Containers)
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

            foreach (Transform child in group.transform.Cast<Transform>().ToArray())
                Object.DestroyImmediate(child.gameObject);

            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
            {
                int total = squad.Members.Sum(m => m.Count);
                int index = 0;
                foreach (SuburbsLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{member.Prefab}.prefab");
                    for (int i = 0; i < member.Count; i++, index++)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        instance.transform.SetParent(group.transform, false);
                        instance.name = $"{squad.Id}_{member.Prefab}_{index}";
                        // spread along x, centered on the post, the warlord model stands taller (see CombatContentBuilder.SetUpRaid)
                        float height = member.Prefab == "Enemy_Warlord" ? EnemyHeight * 1.45f : EnemyHeight;
                        instance.transform.position = squad.Position + new Vector3((index - (total - 1) * 0.5f) * 1.6f, height, 0f);
                        instance.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
                    }
                }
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

- [ ] **Step 5: Compile, then run the builder**

Run: `~/.unity/bin/unity recompile`, wait for `compiling: false`.
Run: `~/.unity/bin/unity command editor invoke_menu --path "Dustline/Build Suburbs (Greybox)"`
Expected console: `Suburbs greybox built, everything reachable.` If a warning lists problems, read them: "not on the NavMesh" means a post/container sits inside a wall or box (move it in `SuburbsLayout.cs`), "no complete path" means a room has no usable door or the gate is blocked (check `DoorSide` and `GateWidth`). Fix the layout, re-run the builder.

- [ ] **Step 6: Run all tests**

Run: the test run.
Expected: all green, including `SuburbsSceneTests` and `RaidMapsTests.Suburbs_IsPlayable_AndItsSceneIsInTheBuildSettings`.

- [ ] **Step 7: Commit**

```bash
git add Assets/_Project/Scripts/Raid/Maps Assets/_Project/Editor/SuburbsBuilder.cs Assets/_Project/Editor/SuburbsBuilder.cs.meta Assets/_Project/Tests/EditMode/SuburbsSceneTests.cs Assets/_Project/Tests/EditMode/SuburbsSceneTests.cs.meta Assets/_Project/Scenes Assets/_Project/Art/Materials ProjectSettings/EditorBuildSettings.asset
git commit -m "feat: greybox of Tungelheim Suburbs with NavMesh

Hollow houses with doors, fence with one gate, three exits, 25 containers and eight squads.

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

Check `git status` first: do not add the unrelated `.meta` changes of the UI textures or `Mat_EnemyMarker.mat`.

---

### Task 6: Walk it and write it down

**Files:**
- Modify: `docs/next-session.md`

- [ ] **Step 1: Play the greybox**

Open `Raid_Suburbs.unity`, enter Play Mode with the run-in-background option so screenshots are fresh, and capture:
- `~/.unity/bin/unity command capture game_view --output-path <scratchpad>/suburbs_start.png` at the start
- the player walked (via script or by moving the `Player (Placeholder)` transform during Play) to: Linden Allee, the supermarket door, the school yard, the gate at x 10 / z 38, and each extraction

Check by looking at the screenshots and the console:
1. No console errors from `RangedEnemy`, `EnemyNavigator`, `NavMesh`.
2. An enemy engaged on the other side of a house wall walks around instead of pressing into the wall and does not shoot into the wall.
3. Walking from the start to each of the three extractions on foot takes a plausible time: note the seconds. Target 25 to 60 s for the bus hall and drain, longer for the rail crossing.
4. The player does not fall through anything and is not stuck in doorways of 2.4 m.
5. In Valeria (`Raid.unity`) enemies still behave as before (spot check one raider).

- [ ] **Step 2: Adjust the layout if needed**

Wrong distances, a squad that is too dense or a door that is too narrow are changes in `SuburbsLayout.cs` (or `door` in `SuburbsBuilder.BuildHollow`). Re-run the builder and the tests after each change.

- [ ] **Step 3: Update the handoff**

Add this section at the top of `docs/next-session.md`, directly under the heading block (above "Stand 19.12., nachts (PC)"), with the measured times from Step 1 filled in:

```markdown
## Stand 19.12., Mac: Tungelheim Suburbs, Greybox (Meilenstein 1)

- Neue Map `Raid_Suburbs.unity`, 110 x 110 m, in der Raid-Auswahl spielbar. Spezifikation: `docs/superpowers/specs/2026-12-19-suburbs-map-design.md`, Plan: `docs/superpowers/plans/2026-12-19-suburbs-greybox.md`.
- Alle festen Daten in `Scripts/Raid/Maps/SuburbsLayout.cs` (Gebäude, Blocker, 3 Ausgänge, 8 Trupps, 25 Container). `Dustline > Build Suburbs (Greybox)` baut die Szene neu (kopiert `Raid.unity`, leert Valeria, Boxen und hohle Häuser, Start, Ausgänge, Container, Gegner, NavMesh). Sicher wiederholbar. Szene nie auf der Platte ändern, solange sie offen ist.
- Gegner laufen jetzt um Wände (`EnemyNavigator`, NavMesh) und schießen nur mit freier Linie. Ohne NavMesh (Valeria) unverändert.
- NavMesh wird nur aus Objekten unter `Suburbs Level` gebacken. Feste Objekte brauchen einen `NavMeshModifier` (Area „Not Walkable"), sonst entstehen begehbare Inseln auf Dächern.
- Gemessene Laufzeiten vom Start: Bus Hall <Sekunden>, Drain <Sekunden>, Rail Crossing <Sekunden>.
- Der Boss ist vorerst der Scrap Warlord als Platzhalter (`SuburbsLayout.BossPrefab`). Block Captain kommt in Meilenstein 4.
- Nächste Meilensteine (je eigener Plan): 2 Baukasten in Blender, 3 Innenräume mit Cutaway und Landmarks, 4 Inhalt (Loot, Trupps, Block Captain, Balance), 5 Performance-Durchgang.
```

- [ ] **Step 4: Run all tests, then commit**

Run: the test run. Expected: all green.

```bash
git add docs/next-session.md Assets/_Project/Scripts/Raid/Maps Assets/_Project/Scenes
git commit -m "docs: handoff for the Suburbs greybox

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>"
```

Ask Orhan before pushing.

---

## Outline of the next plans (not part of this plan)

Written after the greybox has been walked, with real numbers.

2. **Blender kit.** `tools/blender/make_suburbs_kit.py` (3 house shells with groups `Walls`, `NearWalls`, `Roof`, `Interior`, plus `COL_` boxes), `make_suburbs_props.py` (cars, fences, hedges, trees, street furniture, bus stop, playground), exported to `Art/Models/Suburbs/`. The builder swaps greybox boxes for kit pieces, merges static parts per 16 m chunk and material. Stil und Achsen wie `lp.py`/`style.py`.
3. **Interiors and landmarks.** `BuildingCutaway` (trigger fades `Roof` and `NearWalls`, enables `Interior` renderers only while inside), furniture, supermarket, school, gas station, boss villa, water tower, crane. Cutaway must handle buildings wider than the 14 m `OcclusionFader` limit.
4. **Content.** Container tiers per zone (Uncommon to Epic), squad composition and patrol/guard behavior, `Enemy_Captain` plus `CorpseCaptain` in `CombatContentBuilder`, boss loot at least tier 4, balance.
5. **Performance.** Measure draw calls and triangles along the route (targets: under about 150 draw calls, under about 200k visible triangles), chunk culling by distance, shadow settings, interior renderer toggling. Real device test stays open until the Android switch.
