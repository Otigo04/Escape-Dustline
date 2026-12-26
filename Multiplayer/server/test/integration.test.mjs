// Acts like a normal, curious client against a running environment. Uses two fixed test accounts, so nothing piles up.
import { test, before } from "node:test";
import assert from "node:assert/strict";

const { API_PORT, SERVER_KEY, HTTP_KEY } = process.env;
const BASE = `http://127.0.0.1:${API_PORT}`;
const DEVICE_A2 = "000000000000400080000000000000a2";
const DEVICE_A = "000000000000400080000000000000a1", DEVICE_B = "000000000000400080000000000000b2";
const basic = (key) => "Basic " + Buffer.from(key + ":").toString("base64");

async function http(method, path, body, auth) {
    const r = await fetch(BASE + path, { method, headers: { authorization: auth, "content-type": "application/json" },
        body: body === undefined ? undefined : JSON.stringify(body) });
    const text = await r.text();
    let json = null;
    try { json = JSON.parse(text); } catch { /* not JSON */ }
    return { status: r.status, json };
}
const signIn = (id, query = "", key = SERVER_KEY) => http("POST", "/v2/account/authenticate/device?create=true" + query, { id }, basic(key));
const hello = async (auth, payload = { clientVersion: "0.9.0", data: { platform: "test" } }) => {
    const r = await http("POST", "/v2/rpc/hello", JSON.stringify(payload), auth);
    return { status: r.status, body: r.json?.payload ? JSON.parse(r.json.payload) : null };
};

let token;
before(async () => {
    const r = await signIn(DEVICE_A);
    assert.equal(r.status, 200, "sign-in: " + JSON.stringify(r.json));
    token = "Bearer " + r.json.token;
    assert.equal((await hello(token)).body.ok, true);
});

test("hello answers with time, version and player code", async () => {
    const { status, body } = await hello(token);
    assert.equal(status, 200);
    assert.equal(body.ok, true);
    assert.ok(Math.abs(body.serverTime - Date.now() / 1000) < 5);
    assert.deepEqual(Object.keys(body.data).sort(), ["deleteAt", "features", "maintenance", "minVersion", "name", "playerCode"]);
    assert.deepEqual([body.data.minVersion, body.data.maintenance, body.data.features], ["0.0.0", "", []]);
    assert.match(body.data.playerCode, /^#[BCDFGHJKMNPQRSTVWXYZ2-9]{6}$/);
});

test("the code stays the same and the client cannot choose it", async () => {
    const first = (await hello(token)).body.data.playerCode;
    const again = await signIn(DEVICE_A, "&username=ADMIN");
    assert.equal((await hello("Bearer " + again.json.token)).body.data.playerCode, first);
    const other = await signIn(DEVICE_B, "&username=ADMIN");
    const code = (await hello("Bearer " + other.json.token)).body.data.playerCode;
    assert.notEqual(code, "#ADMIN");
    assert.notEqual(code, first);
});

test("a malformed hello is refused", async () => {
    assert.equal((await hello(token, { clientVersion: "x" })).body.code, "BAD_INPUT");
});

test("default keys do not work", async () => {
    assert.equal((await signIn(DEVICE_A, "", "defaultkey")).status, 401);
    assert.equal((await http("POST", "/v2/rpc/hello?http_key=defaulthttpkey", "{}", "")).status, 401);
});

test("hello needs a player, a server key is not enough", async () => {
    assert.equal((await http("POST", "/v2/rpc/hello", "{}", "Bearer x")).status, 401);
    const r = await http("POST", "/v2/rpc/hello?http_key=" + HTTP_KEY, "{}", "");
    assert.equal(JSON.parse(r.json.payload).code, "NOT_SIGNED_IN");
});

test("device id has to be a GUID", async () => {
    assert.equal((await signIn("my-phone-12345")).status, 400);
});

const rpc = async (auth, name, data = {}, opId = "") => {
    const r = await http("POST", "/v2/rpc/" + name, JSON.stringify({ opId, clientVersion: "0.7.0", data }), auth);
    assert.equal(r.status, 200, name + ": " + JSON.stringify(r.json));
    return JSON.parse(r.json.payload);
};
const guid = () => crypto.randomUUID().replace(/-/g, "");

test("save: up, down, conflict, repeated and at the same time", async () => {
    const { rev } = (await rpc(token, "save_get")).data;
    const put = (baseRev, json, opId = guid(), replace = true) => rpc(token, "save_put", { baseRev, saveVersion: 1, json, replace }, opId);
    const json = JSON.stringify({ totalXp: 1000, text: 'quotes " and \\ and ü 日本 😀' }), op = guid();
    assert.equal((await put(rev, json, op)).data.rev, rev + 1);
    assert.equal((await put(rev, json, op)).data.rev, rev + 1, "same opId, same answer");
    assert.equal((await put(rev, json)).code, "CONFLICT");
    assert.equal((await put(rev + 1, '{"totalXp":1}', guid(), false)).code, "PROGRESS_LOST");
    assert.equal((await put(rev + 1, "{")).code, "BAD_INPUT");
    const got = (await rpc(token, "save_get")).data;
    assert.deepEqual([got.rev, got.json], [rev + 1, json]);

    const race = await Promise.all(Array.from({ length: 8 }, (_, i) => put(rev + 1, JSON.stringify({ totalXp: 1000, i }))));
    assert.equal(race.filter((r) => r.ok).length, 1, JSON.stringify(race));
    assert.equal(race.filter((r) => r.code === "CONFLICT").length, 7);
    assert.equal((await rpc(token, "save_get")).data.rev, rev + 2);
});

test("save: the largest one fits, one byte more is TOO_BIG", async () => {
    const { rev } = (await rpc(token, "save_get")).data;
    // quotes are the worst case, they grow each time they are packed into JSON
    const json = JSON.stringify({ totalXp: 1000, a: Array(120000).fill("") });
    const full = json + " ".repeat(512 * 1024 - json.length);
    const put = (text) => rpc(token, "save_put", { baseRev: rev, saveVersion: 1, json: text, replace: true }, guid());
    assert.equal((await put(full + " ")).code, "TOO_BIG");
    assert.equal((await put(full)).data.rev, rev + 1);
    assert.equal((await rpc(token, "save_get")).data.json.length, full.length);
});

test("name", async () => {
    assert.equal((await rpc(token, "profile_set_name", { name: "Tester Ä" })).data.name, "Tester Ä");
    assert.equal((await hello(token)).body.data.name, "Tester Ä");
    assert.equal((await rpc(token, "profile_set_name", { name: "<b>" })).code, "NAME_REJECTED");
});

// test.sh links this device to the account of DEVICE_A, no client can do that yet
test("a second device takes over", async () => {
    const second = "Bearer " + (await signIn(DEVICE_A2)).json.token;
    assert.equal((await rpc(second, "save_get")).code, "OTHER_DEVICE");
    assert.equal((await hello(second)).body.ok, true);
    const taken = await rpc(token, "save_get");
    assert.equal(taken.code, "OTHER_DEVICE");
    assert.ok((await rpc(second, "save_get")).data.rev > 0);
    assert.equal((await hello(token)).body.ok, true);
    assert.equal((await rpc(second, "save_get")).code, "OTHER_DEVICE");
});

test("a client cannot pretend to be another device", async () => {
    const r = await http("POST", "/v2/account/authenticate/device?create=true", { id: DEVICE_A2, vars: { device: DEVICE_A } }, basic(SERVER_KEY));
    assert.equal((await rpc("Bearer " + r.json.token, "save_get")).code, "OTHER_DEVICE");
});

test("friends: ask, accept, see, remove, block", async () => {
    const enter = async (device) => {
        const auth = "Bearer " + (await signIn(device)).json.token, h = (await hello(auth)).body;
        return { code: h.data.playerCode, call: (name, data, opId) => rpc(auth, name, data, opId) };
    };
    const a = await enter(DEVICE_A), b = await enter(DEVICE_B), ids = {};
    // clean up what an aborted run may have left
    for (const [me, other] of [[a, b], [b, a]]) {
        const all = (await me.call("friends_list")).data;
        for (const f of all.blocked) await me.call("friend_unblock", { userId: f.userId });
        for (const f of [...all.friends, ...all.incoming, ...all.outgoing]) await me.call("friend_remove", { userId: f.userId });
    }
    const codes = (list) => list.map((f) => f.code);
    const shape = (d) => [codes(d.friends), codes(d.incoming), codes(d.outgoing), codes(d.blocked)];

    assert.equal((await a.call("friend_add", { code: "hello" })).code, "BAD_INPUT");
    assert.equal((await a.call("friend_add", { code: a.code })).code, "SELF");
    const free = ["#ZZZZZZ", "#ZZZZZ9"].find((c) => c !== a.code && c !== b.code);
    assert.equal((await a.call("friend_add", { code: free })).code, "NOT_FOUND");

    const op = guid();
    assert.deepEqual(shape((await a.call("friend_add", { code: b.code }, op)).data), [[], [], [b.code], []]);
    assert.equal((await a.call("friend_add", { code: b.code }, op)).ok, true, "same opId, same answer");
    assert.equal((await a.call("friend_add", { code: b.code })).code, "ALREADY");

    await a.call("presence_set", { state: "raid", map: "Rust Harbor" });
    const asked = (await b.call("friends_list")).data;
    assert.deepEqual(shape(asked), [[], [a.code], [], []]);
    const seen = asked.incoming[0];
    assert.deepEqual([seen.online, seen.presence, seen.lastSeen, seen.name], [false, { state: "", map: "", since: 0 }, 0, "Tester Ä"], "no friend yet, sees nothing");
    ids.a = seen.userId;
    ids.b = (await a.call("friends_list")).data.outgoing[0].userId;
    assert.equal((await a.call("friend_answer", { userId: ids.b, accept: true })).code, "NOT_FOUND", "nobody accepts for the other side");

    const now = (await b.call("friend_answer", { userId: ids.a, accept: true })).data;
    assert.deepEqual(shape(now), [[a.code], [], [], []]);
    assert.deepEqual([now.friends[0].online, now.friends[0].presence.state, now.friends[0].presence.map], [true, "raid", "Rust Harbor"]);
    assert.ok(now.friends[0].lastSeen > 0);
    assert.deepEqual(shape((await a.call("friends_list")).data), [[b.code], [], [], []]);
    assert.equal((await a.call("friend_add", { code: b.code })).code, "ALREADY");

    assert.deepEqual(shape((await a.call("friend_remove", { userId: ids.b })).data), [[], [], [], []]);
    assert.deepEqual(shape((await b.call("friends_list")).data), [[], [], [], []]);

    await a.call("friend_add", { code: b.code });
    assert.deepEqual(shape((await b.call("friend_add", { code: a.code })).data), [[a.code], [], [], []], "both asked");

    assert.equal((await a.call("friend_block", { userId: ids.a })).code, "SELF");
    assert.deepEqual(shape((await a.call("friend_block", { userId: ids.b })).data), [[], [], [], [b.code]]);
    assert.deepEqual(shape((await b.call("friends_list")).data), [[], [], [], []]);
    assert.equal((await b.call("friend_add", { code: a.code })).code, "NOT_FOUND", "learns nothing about the block");
    assert.equal((await a.call("friend_add", { code: b.code })).code, "BLOCKED");
    await b.call("friend_remove", { userId: ids.a });
    await b.call("friend_unblock", { userId: ids.a });
    assert.deepEqual(shape((await a.call("friends_list")).data), [[], [], [], [b.code]], "the other side cannot lift it");
    assert.deepEqual(shape((await b.call("friend_block", { userId: ids.a })).data), [[], [], [], [a.code]], "both may block");
    assert.deepEqual(shape((await a.call("friend_unblock", { userId: ids.b })).data), [[], [], [], []]);
    assert.equal((await a.call("friend_add", { code: b.code })).code, "NOT_FOUND", "still blocked by the other side");
    await b.call("friend_unblock", { userId: ids.a });

    await a.call("friend_add", { code: b.code });
    assert.deepEqual(shape((await b.call("friend_answer", { userId: ids.a, accept: false })).data), [[], [], [], []]);
    assert.deepEqual(shape((await a.call("friends_list")).data), [[], [], [], []]);
    for (const userId of ["x", "", null, "0b9d3c1e-5f0a-4c57-9a55-0d6f1c2b3a49"])
        for (const name of ["friend_answer", "friend_remove", "friend_block", "friend_unblock"])
            assert.equal((await a.call(name, { userId, accept: true })).code, "NOT_FOUND", name + " " + userId);
});

test("too many sign-ins from one address are stopped", async () => {
    // an address nobody else uses, so the other tests and real players are not affected
    const headers = { authorization: basic(SERVER_KEY), "content-type": "application/json", "x-forwarded-for": "203.0.113." + Math.floor(Math.random() * 250) };
    const go = async () => (await fetch(BASE + "/v2/account/authenticate/device?create=true", { method: "POST", headers, body: JSON.stringify({ id: DEVICE_B }) })).status;
    const seen = [];
    for (let i = 0; i < 130 && !seen.includes(429); i++)
        seen.push(await go());
    assert.equal(seen[0], 200);
    assert.ok(seen.includes(429), "never stopped");
});

const server = async (name, body) => {
    const r = await http("POST", `/v2/rpc/${name}?http_key=${HTTP_KEY}`, JSON.stringify(body), "");
    assert.equal(r.status, 200, name + ": " + JSON.stringify(r.json));
    return JSON.parse(r.json.payload);
};
const NOBODY = "0b9d3c1e-5f0a-4c57-9a55-0d6f1c2b3a49";
const letterTo = (to, change = {}) => ({ id: "srv-" + guid().slice(0, 12), to, from: "Automatic test", subject: "Test", body: "First line\nsecond line", days: 1, attachments: [], ...change });

test("admin: every role against every action, and never a player", async () => {
    // password and code are worthless, nobody can sign in to the portal with these
    const set = (role, disabled) => server("admin_user_set", { name: "test-" + role, role, salt: "x", hash: "x", totp: "x", disabled });
    const roles = ["owner", "support", "moderation", "read"];
    for (const role of roles) assert.equal((await set(role, false)).ok, true);
    const as = (role, name, data, reason = "automatic test") => server(name, { admin: "test-" + role, reason, data });
    const id = (await rpc(token, "friends_list")).ok && (await as("read", "admin_player_find", { text: (await hello(token)).body.data.playerCode })).data.players[0].userId;
    const service = (await as("read", "admin_overview")).data.service;
    // the target does not exist, so whoever is allowed gets NOT_FOUND and nothing changes
    const actions = [
        ["admin_overview", {}, "owner support moderation read"], ["admin_live_list", {}, "owner support moderation read"],
        ["admin_player_find", {}, "owner support moderation read"], ["admin_player_get", { userId: id }, "owner support moderation read"],
        ["admin_save_restore", { userId: NOBODY, copy: "x" }, "owner support"], ["admin_account_logout", { userId: NOBODY }, "owner support"],
        ["admin_account_flag", { userId: id, banDays: 0 }, "owner support moderation"], ["admin_account_flag", { userId: id, tester: false }, "owner"],
        ["admin_service", service, "owner"], ["admin_log", {}, "owner support"], ["admin_mail_list", {}, "owner support moderation read"],
        ["admin_report_list", {}, "owner support moderation"], ["admin_report_close", { key: "x", action: "ok" }, "owner support moderation"], ["admin_account_name", { userId: NOBODY }, "owner support moderation"],
        ["admin_account_flag", { userId: id, muteHours: 0 }, "owner support moderation"], ["admin_clan_find", {}, "owner support moderation read"], ["admin_clan_get", { id: NOBODY }, "owner support moderation read"],
        ["admin_clan_set", { id: NOBODY }, "owner"], ["admin_account_delete", { userId: NOBODY, days: 14 }, "owner"], ["admin_save_edit", { userId: NOBODY, rev: 1, steps: [{ do: "finish" }] }, "owner"],
        ["admin_trade_get", {}, "owner"], ["admin_trade_set", { id: "nobody" }, "owner"], ["admin_trade_restock", { ids: [] }, "owner"], ["admin_suspect_list", {}, "owner support moderation"], ["admin_suspect_close", { userId: NOBODY }, "owner support moderation"], ["admin_bug_list", {}, "owner support"], ["admin_bug_get", { userId: NOBODY, id: NOBODY }, "owner support"], ["admin_bug_picture", { userId: NOBODY, id: NOBODY }, "owner support"], ["admin_bug_set", { userId: NOBODY, id: NOBODY, state: "done" }, "owner support"],
        ["admin_copy_get", { userId: NOBODY, copy: "x" }, "owner support moderation read"], ["admin_note_set", { userId: NOBODY, text: "" }, "owner support moderation"], ["admin_account_export", { userId: NOBODY }, "owner"],
        ["admin_user_list", {}, "owner"], ["admin_user_change", { name: "nobody" }, "owner"], ["admin_banner", { text: "a\nb" }, "owner"], ["admin_mail_recall", { id: "srv-000000000000" }, "owner"], ["admin_mail_send", letterTo([NOBODY]), "owner support moderation"],
        ["admin_mail_send", letterTo([NOBODY], { attachments: [{ kind: "COINS", id: "", count: 1 }] }), "owner"], ["admin_mail_send", letterTo("all", { receivers: -1 }), "owner"]];
    try {
        for (const [name, data, allowed] of actions) {
            for (const role of roles)
                assert.equal((await as(role, name, data)).code === "NOT_ALLOWED", !allowed.split(" ").includes(role), `${role} ${name}`);
            assert.equal((await http("POST", "/v2/rpc/" + name, JSON.stringify({ admin: "test-owner", reason: "attack", data }), token)).status, 403, name + " from a player");
        }
        for (const name of ["admin_user_get", "admin_user_set", "system_nightly"])
            assert.equal((await http("POST", "/v2/rpc/" + name, JSON.stringify({ name: "test-owner" }), token)).status, 403, name + " from a player");
        for (const days of [8, -1])
            assert.equal((await as("moderation", "admin_account_flag", { userId: id, banDays: days })).code, "NOT_ALLOWED");
        assert.equal((await as("owner", "admin_account_flag", { userId: id, banDays: 1 }, "")).code, "REASON_MISSING");
        assert.equal((await server("admin_overview", { admin: "nobody" })).code, "NOT_ALLOWED");

        // ban, and lift it
        assert.ok((await as("moderation", "admin_account_flag", { userId: id, banDays: 1, text: "Test" })).data.bannedUntil > 0);
        assert.equal((await hello(token)).body.code, "BANNED");
        assert.equal((await rpc(token, "save_get")).code, "BANNED");
        await as("support", "admin_account_flag", { userId: id, banDays: 0 });
        assert.equal((await hello(token)).body.ok, true);

        // the traders: publish, refuse nonsense, restock, back to the game's own list
        const shown = async () => (await rpc(token, "trade_get")).data, told = async () => (await rpc(token, "presence_set", { state: "camp", map: "" })).data.tradeRev;
        const shelf = async () => (await as("owner", "admin_trade_get")).data.traders.quartermaster, change = async (deals, rev) => as("owner", "admin_trade_set", { id: "quartermaster", rev: rev ?? (await shelf()).rev, deals });
        try {
            const deal = { item: "medkit", count: 2, coins: 123, level: 1, limit: 3, pay: [{ item: "scrap", count: 4 }] }, before = await told();
            assert.equal((await change([deal])).ok, true);
            assert.ok(await told() > before, "the game is told at once");
            const mine = (await shown()).traders.find((t) => t.id === "quartermaster");
            assert.deepEqual([mine.own, mine.deals], [true, [deal]]);
            assert.equal((await change([deal], (await shelf()).rev - 1)).code, "CHANGED");
            for (const [code, wrong] of [["BAD_ID", { item: "nothing" }], ["BAD_ID", { pay: [{ item: "constructor", count: 1 }] }], ["BAD_INPUT", { coins: 0, pay: [] }], ["BAD_INPUT", { coins: -1 }], ["BAD_INPUT", { count: 0 }], ["BAD_INPUT", { level: 5 }], ["BAD_INPUT", { limit: 1.5 }]])
                assert.equal((await change([{ ...deal, ...wrong }])).code, code, JSON.stringify(wrong));
            assert.equal((await change([deal, { ...deal, coins: 5 }])).code, "DOUBLE");
            const full = mine.restock;
            assert.equal((await as("owner", "admin_trade_restock", { ids: ["quartermaster"] })).ok, true);
            assert.ok((await shown()).traders.find((t) => t.id === "quartermaster").restock > full);
            assert.deepEqual((await as("owner", "admin_trade_get", { id: "quartermaster" })).data.kept[0].deals, null, "the list before is kept");
        } finally {
            assert.equal((await change(null)).ok, true);
        }
        assert.equal((await shown()).traders.find((t) => t.id === "quartermaster").own, false);
        assert.match(JSON.stringify((await as("owner", "admin_log", {})).data), /new: Medkit 2x for 4 Scrap/);

        // maintenance
        try {
            assert.equal((await as("owner", "admin_service", { ...service, maintenance: "Test" })).ok, true);
            assert.equal((await hello(token)).body.data.maintenance, "Test");
            assert.equal((await rpc(token, "save_get")).code, "MAINTENANCE");
            for (const bad of [{ minVersion: "x" }, { maintenance: 5 }, { features: { "A b": "on" } }, { features: { coop: "yes" } }])
                assert.equal((await as("owner", "admin_service", { ...service, ...bad })).code, "BAD_INPUT");
        } finally {
            await as("owner", "admin_service", service);
        }

        // restore a copy: the game has to sign in again and finds the old save
        const put = async (json) => rpc(token, "save_put", { baseRev: (await rpc(token, "save_get")).data.rev, saveVersion: 1, json, replace: true }, guid());
        await put('{"totalXp":1000,"coins":77}');
        await put('{"totalXp":5}');
        const player = (await as("read", "admin_player_get", { userId: id })).data;
        assert.equal(player.save.json, '{"totalXp":5}');
        const copy = player.copies.find((c) => c.coins === 77);
        await rpc(token, "presence_set", { state: "camp", map: "" });
        const { rev } = (await as("support", "admin_save_restore", { userId: id, copy: copy.key })).data;
        const now = (await rpc(token, "save_get")).data;
        assert.deepEqual([now.rev, now.json], [rev, '{"totalXp":1000,"coins":77}']);

        // change a save: only on the state the admin saw, never in a raid, and the game has to take it over
        const edit = (at, steps) => as("owner", "admin_save_edit", { userId: id, rev: at, steps });
        assert.equal((await edit(rev - 1, [{ do: "level", value: 5 }])).code, "BUSY");
        assert.equal((await edit(rev, [{ do: "set", what: "coins", value: 5 }, { do: "nonsense" }])).code, "BAD_INPUT", "all or nothing");
        await rpc(token, "presence_set", { state: "raid", map: "harbor" });
        assert.equal((await edit(rev, [{ do: "level", value: 5 }])).code, "IN_RAID");
        assert.equal((await as("support", "admin_save_restore", { userId: id, copy: copy.key })).code, "IN_RAID");
        await rpc(token, "presence_set", { state: "camp", map: "" });
        const edited = (await edit(rev, [{ do: "set", what: "coins", value: 123 }, { do: "level", value: 5 }])).data;
        assert.equal(edited.rev, rev + 1);
        // the game keeps its line, learns the new number and cannot overwrite the new save with its old one
        assert.equal((await rpc(token, "presence_set", { state: "camp", map: "" })).data.saveRev, rev + 1);
        assert.equal((await rpc(token, "save_put", { baseRev: rev, saveVersion: 1, json: '{"totalXp":1000,"coins":77}' })).code, "CONFLICT");
        assert.equal((await rpc(token, "save_get")).data.byAdmin, true);
        assert.equal(JSON.parse((await rpc(token, "save_get")).data.json).coins, 123);
        const after = (await as("read", "admin_player_get", { userId: id })).data;
        assert.deepEqual([after.player.level, after.player.coins], [5, 123]);
        const kept = after.copies.find((c) => c.key.startsWith("admin-") && c.coins === 77);
        assert.equal(JSON.parse((await as("read", "admin_copy_get", { userId: id, copy: kept.key })).data.json).coins, 77);

        // notes, filters, data export, banner, days
        assert.ok((await as("moderation", "admin_note_set", { userId: id, text: "watch <this> one" })).ok);
        assert.equal((await as("read", "admin_player_get", { userId: id })).data.note.text, "watch <this> one");
        for (const filter of ["all", "noted"]) for (const order of ["seen", "level", "coins", "crystals", "raids", "kills", "created"])
            assert.ok((await as("read", "admin_player_find", { text: id, filter, order })).data.players.length === 1, filter + order);
        for (const filter of ["banned", "muted", "tester", "away", "fresh", "refused"]) assert.ok((await as("read", "admin_player_find", { filter })).ok, filter);
        assert.match((await as("owner", "admin_account_export", { userId: id })).data.json, new RegExp(id));
        assert.ok((await as("owner", "admin_banner", { text: "Restart soon", minutes: 5 })).ok);
        assert.equal((await rpc(token, "presence_set", { state: "camp", map: "" })).data.banner.text, "Restart soon");
        assert.ok((await as("owner", "admin_banner", { text: "" })).ok);
        assert.equal((await rpc(token, "presence_set", { state: "camp", map: "" })).data.banner.text, "");
        assert.equal((await as("read", "admin_overview")).data.days.length, 30);

        // far too much at once: stored, but marked. A gift from the portal explains itself
        const marked = async () => (await as("moderation", "admin_suspect_list")).data.players.find((p) => p.userId === id);
        if (await marked()) await as("moderation", "admin_suspect_close", { userId: id });
        const more = async (change) => { const old = (await rpc(token, "save_get")).data, save = JSON.parse(old.json); change(save); assert.ok((await rpc(token, "save_put", { baseRev: old.rev, saveVersion: 1, json: JSON.stringify(save) })).ok); };
        await more((x) => { x.coins += 40000; x.crystals = 400; });
        const present = letterTo([id], { attachments: [{ kind: "COINS", id: "", count: 90000 }] }), gift = present.id;
        assert.ok((await as("owner", "admin_mail_send", present)).ok);
        await more((x) => { x.coins += 90000; x.mail = { delivered: [gift], inbox: [{ id: gift, claimed: true, read: true }] }; });
        assert.equal(await marked(), undefined, "normal gains and gifts are fine");
        await more((x) => { x.coins += 90000; });
        const jump = (await marked()).jumps.at(-1);
        assert.deepEqual([jump.what, jump.to - jump.from, jump.gifts], ["coins", 90000, 0]);
        assert.ok((await as("moderation", "admin_suspect_close", { userId: id })).ok);
        assert.equal(await marked(), undefined);

        // bug reports: arrive once, with picture, and are the player's own data
        const bug = { id: guid(), note: "Fell through\u0000 the <floor>", text: "Escape Dustline bug report\nFPS: 60", picture: "/9j/" + "A".repeat(400000), map: "Rust Harbor", crash: false, at: 5 };
        for (const bad of [{ id: "x" }, { text: 5 }, { text: "x".repeat(40001) }, { picture: "iVBORw0" }, { picture: 7 }])
            assert.equal((await rpc(token, "bug_report", { ...bug, ...bad })).code, "BAD_INPUT", JSON.stringify(bad).slice(0, 40));
        assert.equal((await rpc(token, "bug_report", { ...bug, picture: "/9j/" + "A".repeat(800000) })).code, "TOO_BIG");
        for (let i = 0; i < 2; i++) assert.ok((await rpc(token, "bug_report", bug)).ok);
        const bugs = async (data) => (await as("support", "admin_bug_list", data)).data.bugs.filter((b) => b.id === bug.id);
        const [seen] = await bugs({});
        assert.equal((await bugs({})).length, 1, "sent twice, there once");
        assert.deepEqual([seen.note, seen.userId, seen.map, seen.picture, seen.version, seen.madeAt, "text" in seen], ["Fell through  the <floor>", id, "Rust Harbor", true, "0.7.0", 5, false]);
        assert.equal((await bugs({ crash: true })).length, 0);
        assert.equal((await as("support", "admin_bug_get", { userId: id, id: bug.id })).data.text, bug.text);
        assert.equal((await as("support", "admin_bug_picture", { userId: id, id: bug.id })).data.jpg, bug.picture);
        assert.equal((await as("support", "admin_bug_set", { userId: id, id: bug.id, state: "eaten" })).code, "BAD_INPUT");
        for (let i = 0; i < 2; i++) assert.ok((await as("support", "admin_bug_set", { userId: id, id: bug.id, state: "done", answer: "fixed" })).ok);
        assert.deepEqual([(await bugs({})).length, (await bugs({ state: "done" }))[0].answer], [0, "fixed"]);

        // admins: change others, never yourself
        assert.equal((await as("owner", "admin_user_change", { name: "test-owner", role: "read", disabled: false })).code, "SELF");
        assert.ok((await as("owner", "admin_user_change", { name: "test-read", role: "read", disabled: true })).ok);
        assert.equal((await as("read", "admin_overview")).code, "NOT_ALLOWED");
        assert.ok((await as("owner", "admin_user_change", { name: "test-read", role: "read", disabled: false })).ok);
        const known = (await as("owner", "admin_user_list")).data.admins;
        assert.ok(known.some((a) => a.name === "test-owner" && a.role === "owner") && !JSON.stringify(known).includes("totp"), "no secrets in the list");

        // seen online, and all of it in the log
        await rpc(token, "presence_set", { state: "raid", map: "Rust Harbor" });
        assert.equal((await as("read", "admin_live_list")).data.players.find((p) => p.userId === id).presence.map, "Rust Harbor");
        assert.equal((await as("read", "admin_player_find", { text: "ester Ä" })).data.players.some((p) => p.userId === id), true);
        assert.equal((await as("read", "admin_player_find", { text: "%" })).data.players.length, 0, "% is no wildcard");
        const lines = (await as("owner", "admin_log")).data.lines.filter((l) => l.action === "save_restore");
        assert.deepEqual([lines[0].action, lines[0].admin, lines[0].target, lines[0].reason], ["save_restore", "test-support", id, "automatic test"]);
    } finally {
        for (const role of roles) await set(role, true);
    }
    assert.equal((await as("owner", "admin_overview")).code, "NOT_ALLOWED", "a disabled admin is out");
});

test("mail: arrives until the save says so, once, and only within the limits", async () => {
    const set = (disabled) => server("admin_user_set", { name: "test-owner", role: "owner", salt: "x", hash: "x", totp: "x", disabled });
    const as = (name, data = {}) => server(name, { admin: "test-owner", reason: "automatic test", data });
    const inbox = async (auth) => (await rpc(auth, "mail_list")).data.mails;
    const sent = [];
    const send = async (letter) => { const r = await as("admin_mail_send", letter); if (r.ok) sent.push(letter.id); return r; };
    assert.equal((await set(false)).ok, true);
    try {
        const code = (await hello(token)).body.data.playerCode;
        const id = (await as("admin_player_find", { text: code })).data.players[0].userId;
        const other = "Bearer " + (await signIn(DEVICE_B)).json.token;
        await hello(other);

        const gift = letterTo([id], { attachments: [{ kind: "COINS", id: "", count: 5 }, { kind: "ITEM", id: "ammo_pistol", count: 10 }] });
        assert.equal((await send(gift)).data.receivers, 1);
        assert.equal((await as("admin_mail_send", gift)).ok, true, "a repeated request is no error");
        const got = (await inbox(token)).filter((m) => m.id === gift.id);
        assert.equal(got.length, 1, "and the letter is there once");
        assert.deepEqual(Object.keys(got[0]).sort(), ["announcement", "attachments", "body", "expiresUtc", "from", "id", "sentUtc", "subject"]);
        assert.deepEqual([got[0].subject, got[0].announcement, got[0].attachments], [gift.subject, false, gift.attachments]);
        assert.equal((await inbox(other)).some((m) => m.id === gift.id), false, "nobody else gets it");

        // the save says it arrived and was claimed; an older save without it brings it back
        const put = async (save) => assert.equal((await rpc(token, "save_put", { baseRev: (await rpc(token, "save_get")).data.rev, saveVersion: 1, json: JSON.stringify(save), replace: true }, guid())).ok, true);
        const state = async () => { const l = (await as("admin_mail_list")).data.letters.find((x) => x.id === gift.id); return [l.delivered, l.read, l.claimed]; };
        await put({ totalXp: 1000, mail: { delivered: [gift.id], inbox: [{ id: gift.id, read: true, claimed: true }] } });
        assert.equal((await inbox(token)).some((m) => m.id === gift.id), false);
        assert.deepEqual(await state(), [1, 1, 1]);
        await put({ totalXp: 1000 });
        assert.equal((await inbox(token)).some((m) => m.id === gift.id), true);
        assert.deepEqual(await state(), [0, 0, 0]);

        const coins = (count) => ({ kind: "COINS", id: "", count });
        for (const [change, code] of [[{ attachments: [coins(500001)] }, "LIMIT"], [{ attachments: [coins(300000), coins(300000)] }, "LIMIT"], [{ attachments: [coins(-1)] }, "BAD_INPUT"],
            [{ attachments: [{ kind: "ITEM", id: "constructor", count: 1 }] }, "BAD_ID"], [{ attachments: [{ kind: "CASE", id: "x", count: 1 }] }, "BAD_ID"], [{ attachments: [{ kind: "GOLD", id: "x", count: 1 }] }, "BAD_INPUT"],
            [{ subject: "<b>x</b>" }, "BAD_INPUT"], [{ days: 0 }, "BAD_INPUT"], [{ id: "MAIL-WELCOME" }, "BAD_INPUT"], [{ to: [] }, "BAD_INPUT"]])
            assert.equal((await send(letterTo([id], change))).code, code, JSON.stringify(change));

        // to everybody: only with the right number, and with five minutes to take it back. Real players must never see this one.
        const count = (await as("admin_mail_list")).data.players;
        assert.equal((await send(letterTo("all", { receivers: count + 1 }))).code, "COUNT_CHANGED");
        assert.equal((await send(letterTo("all", { receivers: count, attachments: [coins(50001)] }))).code, "LIMIT");
        const news = letterTo("all", { receivers: count });
        const r = await send(news);
        assert.ok(r.data.startsUtc - r.serverTime >= 299);
        assert.equal((await inbox(token)).some((m) => m.id === news.id), false, "not before its time");
        assert.equal((await as("admin_log")).data.lines[0].action, "mail_send");
    } finally {
        for (const id of sent) assert.equal((await as("admin_mail_recall", { id })).ok, true, "recall " + id);
        const left = await inbox(token);
        await set(true);
        assert.equal(left.some((m) => sent.includes(m.id)), false, "a recalled letter is not delivered");
    }
});

const obj = { collection: "save", key: "main" };
const DOORS = [
    ["PUT", "/v2/storage", { objects: [{ ...obj, value: "{\"coins\":1}" }] }],
    ["PUT", "/v2/storage/delete", { object_ids: [obj] }],
    ["POST", "/v2/storage", { object_ids: [obj] }],
    ["GET", "/v2/storage/save"],
    ["PUT", "/v2/account", { display_name: "Admin" }],
    ["DELETE", "/v2/account"],
    ["POST", "/v2/group", { name: "Clan" }],
    ["GET", "/v2/group"],
    ["POST", "/v2/friend?usernames=x"],
    ["GET", "/v2/user?usernames=x"],
    ["POST", "/v2/leaderboard/x", { score: "1" }],
    ["POST", "/v2/iap/purchase/google", { purchase: "{}" }],
    ["POST", "/v2/iap/purchase/apple", { receipt: "x" }],
    ["POST", "/v2/iap/subscription", {}],
    ["GET", "/v2/iap/subscription/x"],
    ["POST", "/v2/account/link", { provider: "x", token: "x" }],
    ["POST", "/v2/account/link/device", { id: "0b9d3c1e-5f0a-4c57-9a55-0d6f1c2b3a49" }],
    ["POST", "/v2/account/link/email", { email: "a@example.com", password: "12345678" }],
];
for (const [method, path, body] of DOORS)
    test(`closed: ${method} ${path}`, async () => {
        assert.equal((await http(method, path, body, token)).status, 403);
    });

for (const [kind, body] of [["custom", { id: "abcdef123" }], ["email", { email: "a@example.com", password: "12345678" }],
    ["google", { token: "x" }], ["apple", { token: "x" }]])
    test(`closed: sign-in with ${kind}`, async () => {
        assert.equal((await http("POST", `/v2/account/authenticate/${kind}?create=true`, body, basic(SERVER_KEY))).status, 403);
    });

test("closed: sign-in with any other provider", async () => {
    assert.equal((await http("POST", "/v2/account/authenticate?create=true", { provider: "x", token: "x" }, basic(SERVER_KEY))).status, 403);
});

// Nakama 3.43.1 has no JavaScript hook for these two. They need a provider module, which we do not have.
for (const path of ["/v2/iap/purchase/other", "/v2/iap/subscription/other"])
    test(`useless: POST ${path}`, async () => {
        assert.ok((await http("POST", path, { receipt: "x" }, token)).status >= 400);
    });

test("closed: chat, matches, parties and status over the socket", async () => {
    const ws = new WebSocket(`ws://127.0.0.1:${API_PORT}/ws?lang=en&status=false&format=json&token=${token.slice(7)}`);
    const waiting = new Map();
    ws.onmessage = (m) => { const e = JSON.parse(m.data); waiting.get(e.cid)?.(e); };
    await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = () => no(new Error("socket refused")); });
    const send = (cid, message) => new Promise((ok, no) => {
        const timer = setTimeout(() => no(new Error("no answer: " + cid)), 5000);
        waiting.set(cid, (e) => { clearTimeout(timer); ok(e); });
        ws.send(JSON.stringify({ cid, ...message }));
    });
    try {
        for (const [cid, message] of Object.entries({
            chat: { channel_join: { type: 1, target: "global", persistence: true } },
            match: { match_create: {} },
            joining: { match_join: { match_id: crypto.randomUUID() + "." } },
            matchmaker: { matchmaker_add: { min_count: 2, max_count: 2, query: "*" } },
            party: { party_create: { open: true, max_size: 3 } },
            status: { status_update: { status: "hi" } } }))
            assert.ok((await send(cid, message)).error, cid + " is open");
        const r = await send("rpc", { rpc: { id: "hello", payload: JSON.stringify({ clientVersion: "0.9.0" }) } });
        assert.equal(JSON.parse(r.rpc.payload).ok, true);
    } finally {
        ws.close();
    }
});

test("after all attempts the account is unchanged", async () => {
    const { wallet, user, devices } = (await http("GET", "/v2/account", undefined, token)).json;
    assert.deepEqual([wallet, user.display_name, devices.length], ["{}", "Tester Ä", 2]);
});
