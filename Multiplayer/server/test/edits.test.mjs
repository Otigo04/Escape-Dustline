// The save editor of the portal: every step on a small save.
import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import vm from "node:vm";

const world = vm.createContext({});
vm.runInContext(readFileSync(new URL("../build/index.js", import.meta.url), "utf8"), world);
const { editStep, xpAtLevel, skillXpAt, levelFor } = world;
const fresh = () => ({
    coins: 100, totalXp: 0, xpCurve: 0, skillCurve: 1, stash: [{ itemId: "scrap", count: 5, wear: 0 }, { itemId: "medkit", count: 1, wear: 3 }], backpack: [], safeBox: [],
    equipment: [{ slot: "Head", itemId: "helmet", wear: 9 }], keyRing: [{ id: "key_a", uses: 2 }], cases: [{ id: "junk_case", level: 1, cells: [{ itemId: "metal", count: 7 }] }],
    buildings: [{ id: "storage", level: 2, startAt: 5, readyAt: 99 }], crafting: [{ itemId: "medkit", count: 1, startAt: 1, readyAt: 50 }], unlockedMaps: ["mine"], treeRanks: [5, 2, 0],
    traders: [{ id: "scrap_dealer", level: 1 }], stats: { extractions: 4, raiderKills: 2, bossKills: 1 }, seasonPass: { seasonId: "s1", premium: false }
});
const run = (...steps) => { const save = fresh(); for (const s of steps) assert.notEqual(editStep(save, s), null, JSON.stringify(s)); return save; };

test("levels land exactly on the step", () => {
    for (const level of [1, 2, 17, 49, 50]) {
        assert.equal(levelFor(xpAtLevel(level), 1), level);
        if (level > 1) assert.equal(levelFor(xpAtLevel(level) - 1, 1), level - 1);
    }
    const save = run({ do: "level", value: 12 });
    assert.equal(save.xpCurve, 1);
    assert.equal(levelFor(save.totalXp, save.xpCurve), 12);
    assert.deepEqual([skillXpAt("searching", 1), skillXpAt("searching", 3), skillXpAt("throwing", 2)], [0, 600 + 1450, 180]);
});

test("money, items, keys and what is worn", () => {
    const save = run({ do: "set", what: "coins", value: 5000 }, { do: "item", where: "stash", index: 0, itemId: "scrap", count: 0 }, { do: "item", where: "stash", index: 1, itemId: "medkit", count: 3 },
        { do: "item", where: "case:junk_case", index: 0, itemId: "metal", count: 9 }, { do: "key", id: "key_a", uses: 0 }, { do: "unequip", slot: "Head" });
    assert.equal(save.coins, 5000);
    assert.equal(save.stash[0], null, "the hole keeps the places of the others right");
    assert.equal(save.stash[1].count, 3);
    assert.equal(save.cases[0].cells[0].count, 9);
    assert.deepEqual([save.keyRing.length, save.equipment.length], [0, 0]);
    const mended = run({ do: "repair" });
    assert.deepEqual([mended.equipment[0].wear, mended.stash[1].wear], [0, 0]);
});

test("base, maps, traders, skills", () => {
    const done = run({ do: "finish" });
    assert.deepEqual([done.buildings[0].readyAt, done.crafting[0].readyAt], [1, 1]);
    const save = run({ do: "building", id: "storage", level: 6 }, { do: "building", id: "weapon_forge", level: 3 }, { do: "map", id: "harbor", open: true }, { do: "map", id: "mine", open: false },
        { do: "trader", id: "scrap_dealer", level: 3 }, { do: "skill", what: "searching", value: 4 }, { do: "tree_reset" }, { do: "premium" }, { do: "tutorial" });
    assert.deepEqual([save.buildings[0].level, save.buildings[0].readyAt, save.buildings[1].level], [6, 0, 3]);
    assert.equal(save.unlockedMaps.join(), "harbor");
    assert.deepEqual([save.traders[0].level, save.traders[0].baseKills, save.traders[0].baseExtractions], [3, 3, 4]);
    assert.equal(save.treeRanks.join(), "0,0,0");
    assert.deepEqual([save.seasonPass.premium, save.seasonPass.premiumSource, save.tutorialDone, save.arrivalSeen], [true, "grant", true, true]);
});

test("a step that makes no sense changes nothing", () => {
    for (const s of [null, {}, { do: "constructor" }, { do: "set", what: "stats", value: 1 }, { do: "set", what: "__proto__", value: 1 }, { do: "set", what: "coins", value: -1 }, { do: "set", what: "coins", value: 1.5 },
        { do: "set", what: "coins", value: "5" }, { do: "level", value: 51 }, { do: "level", value: 0 }, { do: "item", where: "stash", index: 0, itemId: "medkit", count: 0 }, { do: "item", where: "stats", index: 0, itemId: "scrap", count: 0 },
        { do: "item", where: "stash", index: 9, itemId: "scrap", count: 0 }, { do: "item", where: "case:none", index: 0, itemId: "scrap", count: 0 }, { do: "building", id: "castle", level: 2 }, { do: "building", id: "storage", level: 11 },
        { do: "map", id: "moon", open: true }, { do: "map", id: "mine" }, { do: "trader", id: "scrap_dealer", level: 5 }, { do: "skill", what: "searching", value: 11 }, { do: "unequip", slot: "Feet" }, { do: "key", id: "none", uses: 1 }]) {
        const save = fresh();
        assert.equal(editStep(save, s), null, JSON.stringify(s));
        assert.deepEqual(save, fresh());
    }
});
