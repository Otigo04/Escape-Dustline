# Tungelheim Suburbs, Milestone 3 (Interiors and Cutaway) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Houses open up when the player is inside (roof off, the two camera-side walls ghosted), every house and landmark has furniture, and a water tower marks the north-west.

**Architecture:** Pure math (`CutawayMath`) decides inside/outside and the near sides. `BuildingCutaway` (one per enterable building, set by the builder) asks the existing `OcclusionFader` to hold the roof and near-side renderers, so the ghost look and fading come from one place. Furniture is part of the Blender kit (`Inside` group, `COL_` for big pieces).

**Tech Stack:** Unity 6000.7 URP, NUnit EditMode, Unity CLI, Blender 4.3 via MCP.

**Spec:** `docs/superpowers/specs/2026-12-20-suburbs-interiors-design.md`

## Global Constraints

- Cutaway: roof fully hidden, two camera-side walls as ghost, others solid. No new shader.
- Furniture along the walls; house center (container) and the door path stay free. Reachability and run-time tests stay green.
- Draw calls at the five measuring spots stay under about 160.
- Code comments English, docs German, commits `feat:`/`test:`/`docs:` with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. No push.
- Coordinate with session otigo-mac-61 before Play Mode or builders while it holds the editor.

---

### Task 1: CutawayMath

**Files:** Create `Assets/_Project/Scripts/Raid/Maps/CutawayMath.cs`, test `Assets/_Project/Tests/EditMode/CutawayMathTests.cs`.

**Interfaces:** `enum WallSide { Front, Back, Left, Right }`; `static bool CutawayMath.Inside(Vector3 center, float yaw, Vector2 size, Vector3 point, float margin)`; `static List<WallSide> CutawayMath.NearSides(float yaw, Vector3 toCamera)` (local +z = Front, +x = Right).

- [ ] Tests: point in a 9 x 8 house turned 90° (inside at local (3,0,0), outside at world (3,0,0) when that is local z beyond 4.5); margin grows the box; camera from (-1,1,-1) with yaw 0 gives Back and Left; yaw 180 gives Front and Right; yaw 90 gives Back and Right (Back faces -x... computed from normals); every yaw in 0..359 gives exactly two sides.
- [ ] Implement, tests green, commit `feat: cutaway math for the suburbs houses`.

### Task 2: Cutaway in the scene

**Files:** Create `Assets/_Project/Scripts/Raid/Maps/BuildingCutaway.cs`; modify `Assets/_Project/Scripts/Camera/OcclusionFader.cs` (`Hold`, `Release`, held groups count as blocking); modify `Assets/_Project/Editor/SuburbsBuilder.cs` (add `BuildingCutaway` to every enterable building after merging, wired to `Deco_Roof` and `Wall_*` renderers); test in `SuburbsSceneTests` (every enterable building has a cutaway with a roof and four sides).

- [ ] `BuildingCutaway`: serialized center, yaw, size, roof renderer, side renderers by `WallSide`; each frame finds the player once, checks `CutawayMath.Inside(..., margin 0.2)`, holds roof plus near sides with the fader while inside, releases when out.
- [ ] Rebuild, tests, Play Mode screenshot inside h07 and inside the church, commit `feat: houses open up when the player is inside`.

### Task 3: Furniture, landmark interiors, water tower

**Files:** Modify `tools/blender/make_suburbs_kit.py` (furniture helpers, per house type, per landmark, `WaterTower`); modify `SuburbsLayout.cs` (`BuildingKind.WaterTower`, `water_tower` at (-74, 48), 6 x 6, not enterable, zone Park), `SuburbsKit` picks it up through `LandmarkModel`; re-export in Blender, asset refresh, rebuild.

- [ ] Furniture only within 0.4 to 1.6 m of the walls, never within 2.2 m of the door, never within 1.5 m of the center. Big pieces get `COL_`.
- [ ] Supermarket shelves with `COL_`, aisles at least 2 m; church pews with `COL_`; barn hay with `COL_`.
- [ ] Rebuild, all tests (reachability, times, dressing), screenshots in a house, the supermarket and the boss villa, draw calls at the five spots, commit `feat: furniture and interiors for the suburbs`.

### Task 4: Handoff

- [ ] Update `docs/next-session.md` (own section only), commit `docs: handoff for the suburbs interiors`. Ask Orhan before pushing.
