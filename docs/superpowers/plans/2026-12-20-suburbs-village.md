# Tungelheim Suburbs, Milestone 2 (Village and Kit) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the 110 m greybox into a 160 x 160 m village that feels lived in: curved roads, houses on plots with gardens, a village square, Blender models instead of boxes, and ambient life (smoke, lamps, laundry, leaves, crows, cats and dogs).

**Architecture:** All fixed data stays pure C# in the runtime assembly (`SuburbsLayout` for plots, landmarks, roads, patches; `SuburbsKit` for model names and sizes; `SuburbsDressing` for the seeded clutter). The editor builder is split into small parts (geometry, kit placement, chunk merging, orchestration). Blender scripts write one FBX per kit piece. A runtime `SuburbsLife` component animates the ambient life and only runs what the camera sees.

**Tech Stack:** Unity 6000.7 (URP), `com.unity.ai.navigation` 2.0.17, NUnit EditMode tests, Unity CLI (`~/.unity/bin/unity`), Blender 4.3 via MCP (`tools/blender/lp.py`, `style.py`).

**Spec:** `docs/superpowers/specs/2026-12-20-suburbs-village-design.md`

## Global Constraints

- Map 160 x 160 m, centered on (0, 0), x and z from -80 to +80 (`SuburbsLayout.Half = 80`). Player starts at (-72, -72). Camera looks from -x/-z.
- Terrain flat. Enemy pathfinding via NavMesh without `NavMeshAgent`. NavMesh baked only from objects under `Suburbs Level`; every solid thing carries a `NavMeshModifier` with area 1 ("Not Walkable").
- Run times from the start (NavMesh path length / 4 m/s): Bus Hall 25 to 40 s, Drain 45 to 70 s, Rail 55 to 85 s.
- No new sounds. No Android build. Valeria (`Raid.unity`) untouched.
- Houses stay separate objects (milestone 3 needs them for the cutaway). Only dressing is merged per 16 m chunk and material.
- FBX materials are embedded per file, so the merger maps materials by name to shared assets in `Assets/_Project/Art/Materials/Suburbs/`.
- Roof meshes are named `Deco_Roof*` / `Deco_Gable*` (the `OcclusionFader` fades them completely). Ground meshes start with `Ground` (the fader ignores them). Collision boxes start with `COL_`.
- Kit model front (door) is Unity local +Z = Blender -Y. Origin center of the footprint on the ground. Unity x = -Blender x.
- Code comments in English. Docs in German. Commit prefixes `feat:` / `fix:` / `test:` / `docs:`, messages end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. No push.
- Never edit `Raid_Suburbs.unity` on disk while open. Run tests with `~/.unity/bin/unity command test run --mode editor`, recompile with `~/.unity/bin/unity recompile`.
- Deviation from the spec, decided here: house walls are named by their local side (`Wall_Front`, `Wall_Back`, `Wall_Left`, `Wall_Right`) instead of a fixed `NearWalls` group, because houses are rotated freely; milestone 3 picks the near walls from the yaw.

## File Structure

| File | Responsibility |
|---|---|
| Rewrite `Assets/_Project/Scripts/Raid/Maps/SuburbsLayout.cs` | Plots, landmarks, roads, patches, blockers, exits, squads, containers on 160 m. |
| Create `Assets/_Project/Scripts/Raid/Maps/SuburbsKit.cs` | Model names, folder, sizes and solidity of every kit piece. |
| Create `Assets/_Project/Scripts/Raid/Maps/SuburbsDressing.cs` | Seeded clutter list and animal spots, with the free-space rules. |
| Create `Assets/_Project/Scripts/Raid/Maps/RoadMesh.cs` | Pure strip mesh data from a polyline. |
| Create `Assets/_Project/Scripts/Fx/AmbientParticles.cs` | Shared particle helper (moved out of `CampLife`). |
| Create `Assets/_Project/Scripts/Raid/Maps/SuburbsLife.cs` | Smoke, lamp flicker, fire barrels, laundry, leaves, crows, cats, dogs. |
| Rewrite `Assets/_Project/Editor/SuburbsBuilder.cs` | Orchestration: clear, call the parts, place content, bake, check. |
| Create `Assets/_Project/Editor/SuburbsGeometry.cs` | Ground, patches, roads, blockers, boundary, forest ring. |
| Create `Assets/_Project/Editor/SuburbsKitPlacer.cs` | Instantiate a kit model, turn `COL_` into colliders, greybox fallback. |
| Create `Assets/_Project/Editor/SuburbsChunkMerger.cs` | Merge dressing per 16 m chunk and shared material. |
| Create `tools/blender/make_suburbs_kit.py` | Houses (3 types x 4 palettes) and landmarks. |
| Create `tools/blender/make_suburbs_props.py` | Cars, fences, hedges, trees, street furniture, animals. |
| Tests in `Assets/_Project/Tests/EditMode/` | `SuburbsLayoutTests` (rewrite), `SuburbsDressingTests`, `RoadMeshTests`, `SuburbsSceneTests` (extended), `SuburbsLifeTests`. |

Task order keeps every commit green: data first (with the old greybox builder adapted), then kit, then life.

---
### Task 1: Village layout on 160 m

**Files:**
- Rewrite: `Assets/_Project/Scripts/Raid/Maps/SuburbsLayout.cs`
- Modify: `Assets/_Project/Editor/SuburbsBuilder.cs` (greybox draws plots as rotated hollow houses, landmarks as before, roads and patches as flat strips)
- Rewrite: `Assets/_Project/Tests/EditMode/SuburbsLayoutTests.cs`
- Modify: `Assets/_Project/Tests/EditMode/SuburbsSceneTests.cs` (run-time test)

**Interfaces (namespace `Dustline.Raid`):**
- `enum BuildingKind { GasStation, BusShelter, Barn, Church, Pub, Bakery, Pavilion, Supermarket, School, Gym, Villa, VillaLarge }`
- `enum HouseType { Single, Double, Bungalow }`, `enum RoadKind { Street, Path }`, `enum PatchKind { Paving, Asphalt, Garden, Field }`
- `Building` keeps `Id, Kind, Zone, Footprint, Enterable, Door` and gains `float Yaw` (North 0, East 90, South 180, West 270) and `Vector2 LocalSize` (width, depth in model space: door side is local +Z).
- `Plot`: `Id, Zone, Rect Area, HouseType House, int Palette, float Yaw, Vector3 Center, Vector2 HouseSize, Vector3 Door, Vector3 Front, bool InsideHouse(Vector3 p, float margin)`. Constructed with a point the house faces.
- `Road`: `Id, Kind, Width, Vector2[] Points, float DistanceTo(Vector2 p)`.
- `Patch`: `Id, Kind, Rect Area`.
- `SuburbsLayout`: `Half = 80`, `GateWidth = 4`, `FenceZ = 55`, `PlayerStart (-72,0,-72)`, arrays `Buildings, Plots, Roads, Patches, Blockers, Extractions, Squads, Containers`, `static Vector2 SizeOf(HouseType)` (Single 9x8, Double 13x8, Bungalow 11x7), `static bool IsSolid(Vector3)`.

**Data (starting numbers, the tests are the source of truth):**

Landmarks (center x, z, world width x depth, door): gas_station (-60,-70) 14x10 N; bus_shelter (-70,-54) 6x3 solid; barn (-14,-74) 12x8 N; church (-22,-8) 10x14 E; pub (20,-26) 10x8 N; bakery (-6,8) 8x7 S; pavilion (-40,26) 6x6 solid; supermarket (27,32) 28x14 S; school_main (64,26) 22x9 S; school_gym (71,8) 9x14 W; villa_boss VillaLarge (24,70) 14x10 S; villa_1 (0,70), villa_2 (44,70), villa_w1 (-30,70), villa_w2 (-56,70) each 9x8 S.

Plots (center, type, palette, faces point): h01 (-58,-40) Single 0 (-47,-51) Entrance; h02 (-42,-26) Double 1 (-27,-36); h03 (-34,-8) Bungalow 2 (-12,-8); h04 (-22,-52) Single 3 (-36,-44); h05 (-4,-36) Single 1 (0,-20); h06 (12,-40) Bungalow 0 (12,-20); h07 (24,0) Single 2 (24,-14); h08 (40,2) Double 3 (40,-14); h09 (36,-30) Single 0 (36,-15); h10 (52,-28) Bungalow 1 (52,-12); h11 (68,-24) Double 2 (68,-10); h12 (-62,40) Single 3 (-50,30) Park; h13 (-44,44) Bungalow 0 (-44,30) Park; h14 (-66,-20) Single 1 (-56,-30) Entrance. Plot size 14 (Double 16).

Roads: main Street 7 (-80,-64)(-58,-58)(-36,-44)(-18,-28)(-12,-16); allee Street 7 (12,-12)(32,-16)(52,-12)(80,-8); market Street 6 (4,0)(8,12)(12,20)(6,30)(4,44)(10,52)(10,62); school Street 6 (52,-12)(56,2)(60,12); heights Street 6 (-62,60)(-20,59)(10,60)(40,60)(68,62); park Path 3 (-12,0)(-28,8)(-46,14)(-60,24); field Path 4 (-50,-53)(-40,-68)(-14,-66)(10,-70)(40,-74).

Patches: plaza Paving (-12,-20, 24x20); parking Asphalt (13,12, 28x12); schoolyard Asphalt (54,4, 12x16); allotments Garden (46,-76, 30x30); field Field (-48,-80, 30x9).

Blockers: pond (-68,-7, 16x14); fountain (-1.5,-11.5, 3x3); fence_west (-80,55, 88x1); fence_east (12,55, 68x1); rail_embankment (-80,77, 140x3).

Exits: bus "Bus Hall" (40,-74); drain "Drain Outlet" (77,-2); rail "Rail Crossing" (74,74).

Squads: entrance (-48,-60) 2 Scavenger; allee_west (-30,-36) 2 Raider; church (-22,-8) 2 Scavenger; allee_east (36,-14) 2 Raider; park (-40,18) 1 Raider + 1 Scavenger; market (24,18) 3 Raider; school (60,14) 3 Raider; boss (24,61) boss + 2 Raider.

Containers (27): Entrance MedicalBox (-60,-70), SupplyCrate (-14,-74), Suitcase (-64,-50), Toolbox (-58,-40); LindenAllee MedicalBox (-42,-26), DuffelBag (-4,-36), Suitcase (-22,-3), SupplyCrate (20,-26), Toolbox (36,-30), Suitcase (24,0), DuffelBag (-6,8), MedicalBox (68,-24); Park SupplyCrate (-44,44), Toolbox (-34,20), MedicalBox (-62,40); Supermarket SupplyCrate (18,30), DuffelBag (34,30), MedicalBox (27,36), Suitcase (36,18); School MedicalBox (58,26), SupplyCrate (70,26), DuffelBag (71,4), Suitcase (71,12); SunsetHeights WeaponCase (24,70), DuffelBag (0,70), WeaponCase (44,70), SupplyCrate (-30,70).

- [ ] **Step 1: Rewrite the layout tests.** Keep the M1 tests (inside map with margin 1, not solid, three exits 15 m from start and 30 m apart, 6 to 8 squads with one boss in Sunset Heights, every zone has a building and 3 containers, prefabs exist, gate is the only way north) on the new data and add:
  - `Plots_AndLandmarks_DoNotOverlap` (plots, landmark footprints and blockers pairwise, `Rect.Overlaps`).
  - `EveryHouse_FitsInItsPlot` (the four rotated house corners lie inside `Plot.Area`).
  - `Roads_DoNotCutIntoPlotsOrBuildings` (for every plot rect and landmark footprint: the four corners, the edge midpoints and the center have `Road.DistanceTo > Width / 2`).
  - `Plot_DoorFacesItsPoint` (h07 faces (24,-14): `Front.z < -0.99`).
- [ ] **Step 2:** recompile, expect compile errors (new types missing).
- [ ] **Step 3:** rewrite `SuburbsLayout.cs` with the data above. Adapt `SuburbsBuilder` so the greybox still builds: landmarks with `LocalSize`/`Yaw`, plots as hollow houses rotated by `Plot.Yaw` with a 2 m door on the local front, roads and patches as thin colored quads without colliders (names start with `Ground`), blockers as before.
- [ ] **Step 4:** add `Greybox_ExitsAreInTheirTimeWindows` to `SuburbsSceneTests` (path length from start / 4 m/s against the windows in the global constraints).
- [ ] **Step 5:** recompile, run the builder, run all tests. Fix numbers in the layout (not in the tests) until green.
- [ ] **Step 6:** commit `feat: Tungelheim Suburbs grows to a 160 m village layout`.

---

### Task 2: Road meshes and ground

**Files:** Create `Assets/_Project/Scripts/Raid/Maps/RoadMesh.cs`, `Assets/_Project/Editor/SuburbsGeometry.cs`; test `RoadMeshTests.cs`; modify `SuburbsBuilder.cs`.

**Interfaces:** `static RoadMesh.Strip(Vector2[] points, float width, out Vector3[] vertices, out int[] triangles)` — two vertices per point, mitered corners (miter capped at 2x width), y = 0. `SuburbsGeometry.BuildGround(Transform level)`, `BuildRoads(Transform level)`, `BuildBlockers(Transform level)`, `BuildBoundary(Transform level)`.

- [ ] Tests: 3 points give 6 vertices and 12 triangle indices; on a straight segment both vertices of a point are `width/2` from the center line; a 90° corner keeps the strip continuous (vertex 2 and 3 are shared by both segments).
- [ ] Implement, move ground/boundary/blocker code out of the builder into `SuburbsGeometry`. Materials as shared assets `Art/Materials/Suburbs/Ground_<Kind>.mat` (grass, asphalt, dirt path, paving, garden, field, water). Streets get a 0.4 m curb strip of paving on both sides.
- [ ] Rebuild, tests, screenshot of start and square, commit `feat: suburbs roads and ground`.

---

### Task 3: Kit catalog and dressing

**Files:** Create `SuburbsKit.cs`, `SuburbsDressing.cs`, `Editor/SuburbsKitPlacer.cs`; test `SuburbsDressingTests.cs`; modify builder.

**Interfaces:**
- `SuburbsKit.Folder = "Assets/_Project/Art/Models/Suburbs"`, `HouseModel(HouseType, int palette) => $"House_{type}_{palette}"`, `LandmarkModel(BuildingKind) => kind.ToString()`, `struct Piece { string Name; Vector3 Size; bool Solid; }`, `IReadOnlyDictionary<string, Piece> Props`, `IEnumerable<string> AllModels()` (12 houses, 12 landmarks, props, plus `Cat`, `Dog`, `Crow`).
- Props: Car_Kombi, Car_Small, Car_Van, Wreck_Kombi, Wreck_Van, Fence_Wood, Fence_Wire, Hedge, Tree_Leaf, Tree_Pine, Bush, Lamp, Mailbox, TrashBin, Bench, Swing, Slide, Clothesline, Gnome, Bicycle, VegBed, Roadblock, FireBarrel, Shed, Fountain.
- `struct PropSpot { string Piece; Vector3 Position; float Yaw; }`, `struct LifeSpot { string Kind; Vector3 Position; }` (`Cat`, `Dog`, `Crow`, `Leaves`).
- `SuburbsDressing.Seed = 1312`, `List<PropSpot> Generate(int seed = Seed)`, `List<LifeSpot> Life(int seed = Seed)`.
- `SuburbsKitPlacer.Place(string model, Vector3 position, float yaw, Transform parent) : GameObject` (FBX instance, `COL_` → BoxCollider + NavMeshModifier area 1 + renderer off; missing model → greybox box of the catalog size, solid ones with collider).

**Rules (generator):** fences or hedges around every plot (2 m pieces, palette picks wood / hedge / wire), gap in front of the door; 3 garden props per plot; lamps every 16 m along streets at the shoulder; 10 cars at street shoulders; cars in the parking patch; about 120 trees in free ground; benches on the square and in the park; swing and slide in the park; shed + beds per allotment; fire barrels next to squad posts; road blocks beside the heights road. A spot is free when it is inside the map (2 m margin), off every road band (`DistanceTo >= Width/2 + radius`), outside landmarks, houses and blockers (plus radius), not in a door corridor (8 m in front of each door, 3 m wide), and at least 1.5 m + radius from containers, exits, squad posts and the start.

- [ ] Tests: same seed → same list; other seed → different list; every piece is in `SuburbsKit.Props`; nothing on a road band, nothing within 1.5 m of containers/exits/squads/start, nothing in a door corridor, nothing inside a house; at least 100 fence pieces, 15 lamps, 60 trees.
- [ ] Builder places dressing through `SuburbsKitPlacer` (greybox boxes until Task 4/5). Rebuild, all tests incl. reachability and times, commit `feat: seeded dressing for the suburbs`.

---

### Task 4: Blender kit, houses and landmarks

**Files:** Create `tools/blender/make_suburbs_kit.py`; output `Assets/_Project/Art/Models/Suburbs/House_*.fbx` and landmark FBX.

- [ ] Script (pattern of `make_raid_props.py`, `style.ACTIVE = True`): `house(name, W, D, wall_h, roof_h, palette, kind)` builds Floor, Wall_Front (2 m door gap, lintel), Wall_Back, Wall_Left, Wall_Right, windows with shutters in the accent color, door frame, step, `Deco_Roof` (gable, Bungalow hip-like and low), `Deco_Roof_Chimney`, empties `Door` and `Chimney`, `COL_` boxes for the walls (door open). Double houses split the front in two plaster colors. Palettes: 0 plaster #C9B48F roof #8A4B38 accent #5F7A5A; 1 #A9B5A1 / #55504A / #7A4E33; 2 #D2C3A8 / #6B3A2E / #3F5D7A; 3 #B98A6A / #4C4640 / #E0D4B8.
- [ ] Landmarks with their local size (door on local front): GasStation 14x10 (shop + canopy on pillars + pumps), BusShelter 6x3, Barn 12x8 (3 m door), Church 14x10 (nave, tower with spire at one end), Pub 10x8 (sign, barrels), Bakery 8x7 (shop window, striped awning), Pavilion 6x6, Supermarket 28x14 (flat roof, sign band, glass front, 4 m door), School 22x9 (tall, rows of windows, 4 m door), Gym 14x9 (tall, low roof, 4 m door), Villa 9x8 and VillaLarge 14x10 (hip roof, porch).
- [ ] Run in Blender via MCP, `look` at a few, export, `asset refresh` in Unity. Commit FBX + script `feat: suburbs house and landmark kit`.

### Task 5: Blender props and animals

**Files:** Create `tools/blender/make_suburbs_props.py`; output prop FBX.

- [ ] Every name in `SuburbsKit.Props` plus Cat, Dog, Crow, sized as the catalog says, `COL_` for solid ones, empties `Light` (Lamp, FireBarrel) and `Cloth` children named `Anim_Cloth*` (Clothesline). Run, look, export, refresh, commit `feat: suburbs props and animals`.

### Task 6: Kit in the scene, chunks, forest

**Files:** Create `Editor/SuburbsChunkMerger.cs`; modify builder, geometry, scene tests.

- [ ] `SuburbsChunkMerger.Merge(Transform dressingRoot, string meshAsset)`: every MeshRenderer under the root that is not `COL_`, not `Anim_*` and has no `Light`/`Chimney` role is combined per (16 m chunk, material name) into one mesh; materials map by name to `Art/Materials/Suburbs/<name>.mat` (created from the first embedded material). Originals lose renderer and filter, colliders stay.
- [ ] Forest ring 81 to 100 m from `Tree_Pine` meshes, merged per 13 m patch, no shadows.
- [ ] Scene tests: every `SuburbsKit.AllModels()` FBX exists; under `Suburbs Chunks` no two renderers share chunk and material.
- [ ] Rebuild, all tests, screenshots, Stats sample at three places, commit `feat: suburbs built from the kit, merged per chunk`.

### Task 7: Ambient life

**Files:** Create `Scripts/Fx/AmbientParticles.cs`, `Scripts/Raid/Maps/SuburbsLife.cs`; modify `CampLife.cs`; test `SuburbsLifeTests.cs`.

- [ ] `AmbientParticles.Create(Transform parent, string name, Vector3 position, float rate, float life, float speed, float size, Color color, Vector3 box, Material material)` (the body of `CampLife.Particles`), `CampLife` calls it.
- [ ] `SuburbsLife` (serialized: cat, dog, crow models, `LifeSpot[]`): smoke on every third chimney, flickering lamp lights (`LifeMath.Flicker(time, seed)` in [0.55, 1]), fire barrel flames and light, cloth sway, leaves drifting near the player, crows that lift off when the player is within 6 m and land again after 8 s, cats and dogs walking between random points within 6 m of their spot (`LifeMath.Wander`). Everything sleeps when off screen (`RangedEnemy.IsOnScreen`).
- [ ] Tests: flicker stays in range; wander targets stay within radius and are deterministic per seed; crow lift-off distance.
- [ ] Builder adds `SuburbsLife` to the level. Play, screenshots, commit `feat: life in the suburbs`.

### Task 8: Walk it and hand over

- [ ] Play Mode tour (start, square, main street, park, market, school, gate, three exits), console clean, Valeria spot check, times from the test, Stats numbers.
- [ ] Update `docs/next-session.md` and `docs/session-notes.md`, commit `docs: handoff for the suburbs village`. Ask Orhan before pushing.
