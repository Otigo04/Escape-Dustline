// The RPCs against a small Nakama in memory. Races and maintenance are easier to force here than on a real one.
import { test, beforeEach } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { runInNewContext } from "node:vm";

const s = {};
runInNewContext(readFileSync(new URL("../build/index.js", import.meta.url), "utf8"), s);

class FakeNakama {
    store = new Map(); count = 0; name = ""; disableTime = 0; beforeWrite = null;
    id = (o) => `${o.collection}/${o.key}`;
    // only presence_set asks: the number of the save
    sqlQuery(text, [user]) { const o = this.store.get(this.id({ collection: "save", key: "main", userId: user })); return o ? [{ rev: String(o.value.rev) }] : []; }
    storageRead(keys) { return keys.map((k) => this.store.get(this.id(k))).filter(Boolean).map((o) => structuredClone(o)); }
    storageWrite(writes) {
        const hook = this.beforeWrite; this.beforeWrite = null; hook?.();
        for (const w of writes) {
            assert.deepEqual([w.permissionRead, w.permissionWrite], [0, 0], "clients must not reach " + this.id(w));
            const old = this.store.get(this.id(w));
            if (w.version === "*" ? old : w.version && old?.version !== w.version) throw new Error("version check failed");
        }
        for (const w of writes)
            this.store.set(this.id(w), { collection: w.collection, key: w.key, version: "v" + ++this.count, value: JSON.parse(JSON.stringify(w.value)) });
    }
    storageList(user, collection) { return { objects: [...this.store.values()].filter((o) => o.collection === collection) }; }
    storageDelete(keys) { keys.forEach((k) => this.store.delete(this.id(k))); }
    cache = new Map();
    localcacheGet(key, or) { return this.cache.get(key) ?? or; }
    localcachePut(key, value) { assert.equal(typeof value, "string"); this.cache.set(key, value); }
    erased = false;
    usersGetId(ids) { return this.erased ? [] : ids.map((userId) => ({ userId })); }
    accountGetId() { return { disableTime: this.disableTime, user: { username: "K7M2XP", displayName: this.name } }; }
    accountUpdateId(user, username, name) { this.name = name; }
}

const op = (n) => n.toString(16).padStart(32, "0");
const xp = (n) => JSON.stringify({ version: 1, totalXp: n });
let nk, env;
const on = (device) => (rpc, data = {}, opId = "") =>
    JSON.parse(s[rpc]({ userId: "u", vars: { device }, env }, null, nk, JSON.stringify({ opId, clientVersion: "0.7.0", data })));
const phone = on("A"), tablet = on("B");
const put = (baseRev, json, more = {}, opId = "", from = phone) => from("rpcSavePut", { baseRev, saveVersion: 1, json, replace: false, ...more }, opId);
const keys = (prefix) => [...nk.store.keys()].filter((k) => k.startsWith(prefix)).sort();

const flag = (value) => nk.store.set("flags/main", { collection: "flags", key: "main", version: "x", value });

beforeEach(() => { nk = new FakeNakama(); env = {}; phone("rpcHello"); });

test("no save yet, then the first, then the next", () => {
    assert.deepEqual(phone("rpcSaveGet").data, { rev: 0, saveVersion: 0, savedAt: 0, json: "", byAdmin: false });
    assert.equal(put(0, xp(5)).data.rev, 1);
    assert.equal(put(1, xp(6), { saveVersion: 3 }).data.rev, 2);
    const got = phone("rpcSaveGet").data;
    assert.deepEqual([got.rev, got.saveVersion, got.json], [2, 3, xp(6)]);
    assert.ok(Math.abs(got.savedAt - Date.now() / 1000) < 2);
});

test("an outdated save is a conflict and changes nothing", () => {
    put(0, xp(5)); put(1, xp(6));
    for (const base of [0, 1, 3])
        assert.equal(put(base, xp(9), { replace: true }).code, "CONFLICT");
    assert.equal(phone("rpcSaveGet").data.json, xp(6));
});

test("the same upload counts once and gets the same answer", () => {
    assert.equal(put(0, xp(5), {}, op(1)).data.rev, 1);
    assert.equal(put(0, xp(5), {}, op(1)).data.rev, 1);
    put(1, xp(6), {}, op(2));
    assert.equal(put(0, xp(5), {}, op(1)).data.rev, 1);
    assert.deepEqual([phone("rpcSaveGet").data.rev, phone("rpcSaveGet").data.json], [2, xp(6)]);
});

test("two at once: one wins, the other is a conflict", () => {
    for (const base of [0, 1]) {
        nk.beforeWrite = () => assert.equal(put(base, xp(7), {}, op(10 + base)).ok, true);
        assert.equal(put(base, xp(8), {}, op(20 + base)).code, "CONFLICT");
        assert.equal(phone("rpcSaveGet").data.json, xp(7));
    }
});

test("the same upload twice at once: both get the answer", () => {
    nk.beforeWrite = () => put(0, xp(7), {}, op(1));
    assert.equal(put(0, xp(7), {}, op(1)).data.rev, 1);
    assert.equal(phone("rpcSaveGet").data.rev, 1);
});

test("a broken database is no conflict", () => {
    nk.beforeWrite = () => { throw new Error("database gone"); };
    assert.throws(() => put(0, xp(1)), /database gone/);
});

test("what is no save is refused", () => {
    for (const json of ["", "{", "null", "[]", "5", '"x"', null, undefined, {}])
        assert.equal(put(0, json).code, "BAD_INPUT", String(json));
    for (const bad of [-1, 1.5, "0", null, 1e12])
        assert.equal(put(bad, xp(1)).code, "BAD_INPUT", String(bad));
    assert.equal(put(0, xp(1), { saveVersion: -1 }).code, "BAD_INPUT");
    assert.equal(put(0, JSON.stringify({ a: "x".repeat(512 * 1024) })).code, "TOO_BIG");
    assert.equal(phone("rpcSaveGet").data.rev, 0);
});

test("an empty game does not replace a full one, unless the player wants it", () => {
    put(0, xp(1000));
    assert.equal(put(1, xp(499)).code, "PROGRESS_LOST");
    assert.equal(nk.store.get("save_refused/last").value.json, xp(499));
    assert.equal(put(1, xp(500)).ok, true);
    assert.equal(put(2, xp(0), { replace: true }).data.rev, 3);
    assert.equal(nk.store.get("save_history/replaced-0000000002").value.json, xp(500));
});

test("one copy per day, seven days, and the last five given up", () => {
    const now = s.serverTime;
    try {
        for (let day = 0; day < 12; day++)
            for (let i = 0; i < 2; i++) {
                s.serverTime = () => 1800000000 + day * 86400 + i;
                assert.equal(put(day * 2 + i, xp(100 + day * 2 + i)).ok, true);
            }
        assert.equal(keys("save_history/day-").length, 7);
        assert.equal(nk.store.get(keys("save_history/day-").at(-1)).value.json, xp(121), "the last save of yesterday");
        for (let i = 0; i < 8; i++)
            put(24 + i, xp(200), { replace: true });
        assert.equal(keys("save_history/replaced-").length, 5);
        assert.equal(keys("save_history/replaced-").at(-1), "save_history/replaced-0000000031");
    } finally { s.serverTime = now; }
});

test("the second device takes over, the first is told", () => {
    put(0, xp(5));
    tablet("rpcHello");
    for (const rpc of ["rpcSaveGet", "rpcSavePut", "rpcProfileSetName"])
        assert.equal(phone(rpc).code, "OTHER_DEVICE");
    assert.equal(put(1, xp(6), {}, "", tablet).data.rev, 2);
    phone("rpcHello");
    assert.equal(tablet("rpcSaveGet").code, "OTHER_DEVICE");
    assert.equal(phone("rpcSaveGet").data.rev, 2);
});

test("without hello or without a device nothing works", () => {
    nk = new FakeNakama();
    assert.equal(phone("rpcSaveGet").code, "OTHER_DEVICE");
    on("")("rpcHello");
    assert.equal(on("")("rpcSaveGet").code, "OTHER_DEVICE");
});

test("maintenance: hello tells why, everything else waits", () => {
    nk.store.set("service/main", { collection: "service", key: "main", version: "x", value: { maintenance: "Back at 8", minVersion: "0.8.0", features: { coop: "on", chat: "off", clans: "tester" } } });
    nk.cache.clear();
    const hello = phone("rpcHello");
    assert.deepEqual([hello.ok, hello.data.maintenance, hello.data.minVersion, hello.data.features], [true, "Back at 8", "0.8.0", ["coop"]]);
    for (const rpc of ["rpcSaveGet", "rpcSavePut", "rpcProfileSetName"])
        assert.equal(phone(rpc).code, "MAINTENANCE");
    flag({ tester: true });
    assert.deepEqual([phone("rpcHello").data.maintenance, phone("rpcHello").data.features], ["", ["clans", "coop"]]);
    assert.equal(phone("rpcSaveGet").ok, true);
});

test("a ban works at once and ends by itself", () => {
    flag({ bannedUntil: s.serverTime() + 60 });
    assert.deepEqual([phone("rpcHello").code, phone("rpcSaveGet").code, put(0, xp(1)).code], ["BANNED", "BANNED", "BANNED"]);
    flag({ bannedUntil: s.serverTime() - 1 });
    assert.equal(phone("rpcSaveGet").ok, true);
});

test("a banned player gets no hello and does not take over", () => {
    nk.disableTime = 1800000000;
    assert.equal(tablet("rpcHello").code, "BANNED");
    assert.equal(phone("rpcSaveGet").ok, true);
});

test("names", () => {
    assert.equal(phone("rpcProfileSetName", { name: "  Örhan 9 " }).data.name, "Örhan 9");
    assert.equal(phone("rpcHello").data.name, "Örhan 9");
    for (const name of ["ab", "a".repeat(17), "   ", "a\nbc", "<b>x", "a  bc", "ab\u200bc", "ab\u202ec", null, 5, undefined])
        assert.equal(phone("rpcProfileSetName", { name }).code, "NAME_REJECTED", String(name));
    assert.equal(nk.name, "Örhan 9");
});

test("too many calls a minute are stopped, the next minute is free again", () => {
    const now = s.serverTime;
    try {
        s.serverTime = () => 1800000000;
        for (let i = 0; i < 240; i++)
            assert.equal(phone("rpcSaveGet").ok, true);
        assert.throws(() => phone("rpcSaveGet"), (e) => e.message === "TOO_MANY" && e.code === 8);
        assert.equal(on("A")("rpcHello").ok, true, "hello always works");
        s.serverTime = () => 1800000060;
        assert.equal(phone("rpcSaveGet").ok, true);
    } finally { s.serverTime = now; }
});

test("presence: since stays while nothing changes", () => {
    const now = s.serverTime;
    const at = () => JSON.parse(nk.cache.get("presence/u"));
    try {
        s.serverTime = () => 100; assert.equal(phone("rpcPresenceSet", { state: "raid", map: "Rust Harbor" }).ok, true);
        s.serverTime = () => 160; phone("rpcPresenceSet", { state: "raid", map: "Rust Harbor" }); phone("rpcHello");
        assert.deepEqual(at(), { state: "raid", map: "Rust Harbor", since: 100 });
        s.serverTime = () => 200; phone("rpcPresenceSet", { state: "camp", map: "x" });
        assert.deepEqual(at(), { state: "camp", map: "", since: 200 });
    } finally { s.serverTime = now; }
    for (const bad of [{}, { state: "x" }, { state: "raid", map: "<b>" }, { state: "raid", map: 5 }, { state: "raid", map: "a".repeat(41) }])
        assert.equal(phone("rpcPresenceSet", bad).code, "BAD_INPUT", JSON.stringify(bad));
});

test("level on the card follows the curve of the game", () => {
    // 500 to level 2, another 922 to level 3; the old curve needed 350 and 528
    for (const [totalXp, curve, level] of [[0, 1, 1], [499, 1, 1], [500, 1, 2], [1421, 1, 2], [1422, 1, 3], [350, 0, 2], [877, undefined, 2], [878, 0, 3], [1e9, 1, 50], ["x", 1, 1]])
        assert.equal(s.levelFor(totalXp, curve), level, `${totalXp} on curve ${curve}`);
    put(0, JSON.stringify({ totalXp: 500, xpCurve: 1 }));
    assert.equal(nk.store.get("card/main").value.level, 2);
});

test("an erased account hears it, whatever it asks", () => {
    phone("rpcHello");
    nk.store.clear(); nk.erased = true;
    for (const rpc of ["rpcHello", "rpcSaveGet", "rpcPresenceSet", "rpcAccountDelete"])
        assert.equal(phone(rpc, { confirm: true, now: true }).code, "DELETED", rpc);
    assert.equal(nk.store.size, 0, "and leaves nothing behind");
});
