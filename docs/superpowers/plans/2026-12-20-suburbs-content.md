# Tungelheim Suburbs, Milestone 4 (Content and Enemy Life) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Zone loot tiers, the Block Captain as a real boss, enemies with routines (guard, camp, patrol), noise, search and return per squad, and a balance check.

**Architecture:** Loot bonus rolls are data on `LootContainer` (set by the suburbs builder per zone) and on `ContainerDefinition` (boss corpse). Enemy decisions move into a pure `EnemyMind` state machine that `RangedEnemy` drives; `SquadBrain` (scene object per squad) shares alarms through a static `NoiseBus`. Enemies without a squad keep today's behaviour.

**Tech Stack:** Unity 6000.7 URP, NUnit EditMode, Unity CLI, existing `EnemyNavigator`.

**Spec:** `docs/superpowers/specs/2026-12-20-suburbs-content-design.md`

## Global Constraints

- Valeria plays as before: no bonus tables, no squads, no noise reactions.
- Hooks for the day-night session: `public static Func<float> RangedEnemy.DetectionScale = () => 1f;` used for every "can I see the player" decision; `public static event Action<RangedEnemy> RangedEnemy.Spawned` for runtime-created enemies. Report file:line to otigo-mac-61 with "RangedEnemy free" when Task 3 is committed.
- Stay out of `LootPickup.cs` (owned by otigo-mac-61).
- Code comments English, docs German, commits `feat:`/`test:`/`docs:` with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Push only when Orhan says so.

---

### Task 1: Zone loot tiers

**Files:** modify `Scripts/Loot/ContainerLoot.cs` (`Roll` gains `LootTable bonusTable, int bonusMin, int bonusMax`), `Scripts/Loot/LootContainer.cs` (serialized bonus table/min/max, `SetBonus`), `Scripts/Loot/ContainerDefinition.cs` (optional bonus table/min/max for corpses), `Editor/CombatContentBuilder.cs` (`TierTables()` builds `Loot_Tier1..3` from item rarities), `Scripts/Raid/Maps/SuburbsLayout.cs` (`static int LootTier(SuburbsZone)`), `Editor/SuburbsBuilder.cs` (set bonus per container); tests `ContainerLootTests` (new cases), `SuburbsLayoutTests` (tier per zone).

- [ ] Tests: bonus rolls add between min and max stacks; no bonus table means the old result for the same seed; a tier-3 table only holds items of Epic or better; tier per zone 0/1/1/2/2/3.
- [ ] Implement, run `Dustline > Build Combat Content`, rebuild the suburbs, tests green, commit `feat: better loot deeper in the suburbs`.

### Task 2: Block Captain

**Files:** `Editor/CombatContentBuilder.cs` (gun `Weapon_CaptainRifle`, corpse `CorpseCaptain` with tier-3 bonus 1 to 2, enemy `Enemy_Captain`, prefab with hat_cap, top_black, pants_black, Extra_Vest, Extra_Glasses, dustline_ar, scale 1.35), `SuburbsLayout.BossPrefab = "Enemy_Captain"`; tests: definition/prefab/corpse exist, corpse bonus table is tier 3 with at least one roll.

- [ ] Implement, build content, rebuild suburbs, tests, commit `feat: the Block Captain rules Sunset Heights`.

### Task 3: Enemy life

**Files:** create `Scripts/Enemies/EnemyMind.cs` (pure state machine), `Scripts/Enemies/NoiseBus.cs`, `Scripts/Enemies/SquadBrain.cs`; modify `RangedEnemy.cs` (drive `EnemyMind`, hooks), `PlayerWeapon`/`Grenade` (emit noise), `SuburbsLayout.Squad` (`SquadRoutine Routine`, `Vector3[] Waypoints`), `SuburbsBuilder.PlaceEnemies` (one `SquadBrain` per squad with post, routine, waypoints and members); tests `EnemyMindTests`, `SquadBrainTests` (pure parts), layout test (patrol waypoints on free ground, at least two).

`EnemyMind` interface: `enum MindState { Routine, Alerted, Engaged, Search, Return }`; `Update(MindInput input) -> MindOutput` with input = time, position, sees player, player position, was hit, squad alarm position (nullable), at-destination flag; output = state, move target (nullable), look direction mode. Search lasts 8 s; Return ends at the post (or next waypoint); Patrol advances waypoints with a 2 s pause.

- [ ] Tests first, then implement, wire into `RangedEnemy` (enemies without a mind setup keep the old path), noise from player and enemy shots and grenades, builder wiring.
- [ ] Rebuild, all tests, Play Mode: a patrol walks, a shot nearby pulls the squad in, losing the player leads to search and return. Commit `feat: enemies guard, patrol, hear and search`. Send "RangedEnemy free" with file:line to otigo-mac-61.

### Task 4: Balance and handoff

- [ ] `BalanceTests`: three raiders need at least 5 s to kill a standing 100 HP player (damage per second from `WeaponDefinition`: damage × burst / (fireInterval + windup + burst × burstInterval)).
- [ ] Play the map from start to an exit, note time, deaths and loot; adjust data if needed.
- [ ] Update `docs/next-session.md` (own section), commit `docs: handoff for the suburbs content`.
