import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { runInNewContext } from "node:vm";

// The compiled script puts everything into the global scope, exactly as Nakama sees it.
const s = {};
runInNewContext(readFileSync(new URL("../build/index.js", import.meta.url), "utf8"), s);
const plain = (x) => JSON.parse(JSON.stringify(x));
const GUID = "0b9d3c1e-5f0a-4c57-9a55-0d6f1c2b3a49";

test("player codes use the alphabet of the game", () => {
    for (let i = 0; i < 2000; i++)
        assert.match(s.drawCode(Math.random), /^[BCDFGHJKMNPQRSTVWXYZ2-9]{6}$/);
    assert.equal(s.drawCode(() => 0), "BBBBBB");
    assert.equal(s.drawCode(() => 0.999999), "999999");
});

test("only GUIDs count as device id", () => {
    assert.ok(s.isGuid(GUID));
    assert.ok(s.isGuid(GUID.replace(/-/g, "")));
    for (const bad of ["", "abc", GUID + "0", GUID.replace("-", ""), null, undefined, 5, {}])
        assert.equal(s.isGuid(bad), false);
});

test("a proper request is read", () => {
    assert.deepEqual(plain(s.parseRequest(JSON.stringify({ opId: GUID, clientVersion: "0.9.0", data: { a: 1 } }))),
        { opId: GUID, clientVersion: "0.9.0", data: { a: 1 } });
    assert.deepEqual(plain(s.parseRequest('{"clientVersion":"0.9"}')), { opId: "", clientVersion: "0.9", data: {} });
});

test("malformed requests are refused", () => {
    for (const bad of [undefined, "", "{", "null", "[]", "5", "{}", '{"clientVersion":"x"}', '{"clientVersion":9}',
        '{"clientVersion":"0.9.0","opId":"1"}', '{"clientVersion":"0.9.0","data":[]}', '{"clientVersion":"0.9.0","data":"x"}'])
        assert.equal(s.parseRequest(bad), null, String(bad));
});

test("answers carry the server time in seconds", () => {
    const ok = JSON.parse(s.success({ a: 1 })), no = JSON.parse(s.failure("X"));
    assert.ok(Math.abs(ok.serverTime - Date.now() / 1000) < 2);
    assert.deepEqual([ok.ok, ok.data, no.ok, no.code], [true, { a: 1 }, false, "X"]);
});

test("letters: who gets one and when", () => {
    const letter = { recalled: false, startsUtc: 100, expiresUtc: 200, sentUtc: 90, to: null, newAccounts: false };
    assert.ok(s.isFor(letter, "a", 50, 100));
    assert.equal(s.isFor(letter, "a", 50, 99), false, "not started");
    assert.equal(s.isFor(letter, "a", 50, 200), false, "expired");
    assert.equal(s.isFor(letter, "a", 95, 150), false, "account made after sending");
    assert.ok(s.isFor({ ...letter, newAccounts: true }, "a", 95, 150));
    assert.equal(s.isFor({ ...letter, recalled: true }, "a", 50, 150), false);
    assert.deepEqual([s.isFor({ ...letter, to: ["a"] }, "a", 95, 150), s.isFor({ ...letter, to: ["a"] }, "b", 50, 150)], [true, false]);
});

test("letters: a strange save breaks nothing", () => {
    const id = "srv-0123456789ab";
    assert.deepEqual(plain(s.mailStates({ mail: { delivered: [id, "MAIL-WELCOME", 5, null], inbox: [{ id, read: true }, null, { id: "__proto__", claimed: true }] } })), { [id]: "r" });
    for (const bad of [null, {}, { mail: 5 }, { mail: { delivered: "x", inbox: {} } }])
        assert.deepEqual(plain(s.mailStates(bad)), {});
});

test("the word filter sees through the usual tricks and leaves normal words alone", () => {
    for (const bad of ["sch3isse", "SCHEISSE", "Scheiße", "f u c k", "f.u.c.k", "fuuuuck you", "fvck fuck", "du hurensohn", "Hurens0hn", "amk", "sıktır git", "piç", "göt", "kill   yourself", "$hit", "amına koyim", "OROSPU", "ﬁck fick dich"])
        assert.ok(s.hasBadWord(bad, false), bad);
    for (const good of ["hello there", "nice pic", "I got it", "cocktail bar", "Scunthorpe", "assassin class", "pass me the ammo", "das Tor ist dick", "it is as good as new", "Schießen und schieben", "fickle weather",
        "raid in 5 min?", "gg wp", "Şimdi geliyorum", "Merhaba arkadaşlar", "grape", "Therapist", "wer kommt mit nach Rust Harbor", "100 coins", "I am at A 1 B 2", "title", "document"])
        assert.equal(s.hasBadWord(good, false), false, good);
    assert.ok(s.hasBadWord("Huren Sohn", true), "a name is read without its spaces");
});

test("links, addresses and phone numbers are found, numbers of the game are not", () => {
    for (const bad of ["www.x.y", "http://a", "come to dustline.gg", "free-coins . com", "me@mail.com", "0176 123 45 67", "+49 (176) 1234567", "join my Discord", "bit.ly/x", "site dot com"])
        assert.ok(s.hasContact(bad), bad);
    for (const good of ["100000 coins", "ok.come here", "level 12.5", "wait...go", "24/7 raid", "at 20:15", "1 2 3 go", "e.g. me", "so.the end"])
        assert.equal(s.hasContact(good), false, good);
});

test("a visitor sees the camp and nothing else", () => {
    const save = { version: 1, coins: 5, crystals: 6, playerName: "x", totalXp: 7, settings: { a: 1 }, stash: [{ itemId: "gun" }], placed: [{ uid: 1, definitionId: "tent", x: 1, z: 2, rotation: 3, secret: 1 }],
        buildings: [{ id: "forge", level: 2, startAt: 5, readyAt: 9 }], quarters: [{ id: "q", x: 1, z: 1 }], equipment: [{ slot: "Head", itemId: "helmet", wear: 0.5 }], appearance: { skinTone: 1, hat: "", evil: { a: 1 } } };
    assert.deepEqual(plain(s.publicSave(save)), { version: 1, placed: [{ uid: 1, definitionId: "tent", x: 1, z: 2, rotation: 3 }], buildings: [{ id: "forge", level: 2 }],
        quarters: [{ id: "q", x: 1, z: 1 }], equipment: [{ slot: "Head", itemId: "helmet" }], appearance: { skinTone: 1, hat: "" } });
    assert.deepEqual(plain(s.publicSave({ placed: 5, buildings: "x", appearance: null })), { version: 1, placed: [], buildings: [], quarters: [], equipment: [], appearance: {} });
});

test("the next leader is the co-leader who is there longest, then the member", () => {
    const m = (userId, role, since) => ({ userId, role, since });
    assert.equal(s.heirOf([m("a", "leader", 1), m("b", "member", 2), m("c", "co", 9), m("d", "co", 5)], "a").userId, "d");
    assert.equal(s.heirOf([m("a", "leader", 1), m("b", "member", 7), m("c", "member", 3)], "a").userId, "c");
    assert.equal(s.heirOf([m("a", "leader", 1)], "a"), null);
});

test("whoever comes second for the last place of a clan is told that it is full", () => {
    const nk = (edgeCount, left = true) => ({ userGroupsList: () => ({}), groupUsersAdd() { throw new Error("refused"); }, groupsGetId: () => left ? [{ edgeCount, maxCount: 30 }] : [] });
    assert.equal(s.putIn(nk(30), GUID, "u", {}), "FULL");
    assert.equal(s.putIn(nk(0, false), GUID, "u", {}), "NOT_FOUND");
    assert.throws(() => s.putIn(nk(5), GUID, "u", {}), /refused/);
});

test("traders: the game's own lists pass the rules of the portal, and the log names what changed", () => {
    const lists = JSON.parse(runInNewContext("JSON.stringify(SHELVES)", s));
    assert.deepEqual(Object.keys(lists).sort(), ["armor_dealer", "quartermaster", "scrap_dealer", "weapon_dealer"]);
    for (const [id, deals] of Object.entries(lists))
        assert.equal(JSON.stringify(s.cleanDeals(id, deals)), JSON.stringify(deals.map(({ item, count, coins, level, limit, pay }) => ({ item, count, coins, level, limit, pay }))), id);
    const a = { item: "medkit", count: 1, coins: 100, level: 1, limit: 5, pay: [] }, b = { item: "bandage", count: 1, coins: 10, level: 1, limit: 0, pay: [] };
    assert.deepEqual([...s.dealChanges([a, b], [{ ...a, coins: 80, limit: 6 }])], ["Medkit: 1x for 100 Coins > 1x for 80 Coins, stock 5 > 6", "gone: Bandage 1x for 10 Coins"]);
    assert.equal(s.cleanDeals("quartermaster", [{ ...a, pay: [{ item: "scrap", count: 1 }, { item: "cloth", count: 1 }] }, { ...a, pay: [{ item: "cloth", count: 2 }, { item: "scrap", count: 1 }] }]), "DOUBLE");
});
