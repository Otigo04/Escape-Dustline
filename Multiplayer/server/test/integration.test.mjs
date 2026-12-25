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
    assert.deepEqual(Object.keys(body.data).sort(), ["features", "maintenance", "minVersion", "name", "playerCode"]);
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
    assert.equal((await rpc(token, "save_get")).code, "OTHER_DEVICE");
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
        ["admin_service", service, "owner"], ["admin_log", {}, "owner support"]];
    try {
        for (const [name, data, allowed] of actions) {
            for (const role of roles)
                assert.equal((await as(role, name, data)).code === "NOT_ALLOWED", !allowed.split(" ").includes(role), `${role} ${name}`);
            assert.equal((await http("POST", "/v2/rpc/" + name, JSON.stringify({ admin: "test-owner", reason: "attack", data }), token)).status, 403, name + " from a player");
        }
        for (const name of ["admin_user_get", "admin_user_set"])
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
        const { rev } = (await as("support", "admin_save_restore", { userId: id, copy: copy.key })).data;
        assert.equal((await rpc(token, "save_get")).code, "OTHER_DEVICE");
        await hello(token);
        const now = (await rpc(token, "save_get")).data;
        assert.deepEqual([now.rev, now.json], [rev, '{"totalXp":1000,"coins":77}']);

        // seen online, and all of it in the log
        await rpc(token, "presence_set", { state: "raid", map: "Rust Harbor" });
        assert.equal((await as("read", "admin_live_list")).data.players.find((p) => p.userId === id).presence.map, "Rust Harbor");
        assert.equal((await as("read", "admin_player_find", { text: "ester Ä" })).data.players.some((p) => p.userId === id), true);
        assert.equal((await as("read", "admin_player_find", { text: "%" })).data.players.length, 0, "% is no wildcard");
        const lines = (await as("owner", "admin_log")).data.lines;
        assert.deepEqual([lines[0].action, lines[0].admin, lines[0].target, lines[0].reason], ["save_restore", "test-support", id, "automatic test"]);
    } finally {
        for (const role of roles) await set(role, true);
    }
    assert.equal((await as("owner", "admin_overview")).code, "NOT_ALLOWED", "a disabled admin is out");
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
