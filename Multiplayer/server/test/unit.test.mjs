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
