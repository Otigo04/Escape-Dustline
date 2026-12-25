// Clans, chat, visits and moderation with four accounts of their own. Runs before integration.test.mjs, which uses up the sign-ins of the minute.
import { test, before, after } from "node:test";
import assert from "node:assert/strict";

const { API_PORT, SERVER_KEY, HTTP_KEY } = process.env;
const post = async (path, body, auth) => {
    const r = await fetch(`http://127.0.0.1:${API_PORT}${path}`, { method: "POST", headers: { authorization: auth, "content-type": "application/json" }, body: JSON.stringify(body) });
    return { status: r.status, json: await r.json() };
};
const guid = () => crypto.randomUUID().replace(/-/g, "");
const wait = (ms) => new Promise((r) => setTimeout(r, ms));

class Player {
    async signIn(n) {
        const id = "000000000000400080000000000000c" + n;
        const r = await post("/v2/account/authenticate/device?create=true", { id }, "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64"));
        assert.equal(r.status, 200, JSON.stringify(r.json));
        this.auth = "Bearer " + r.json.token;
        this.code = (await this.ok("hello", { platform: "test" })).playerCode;
        await this.ok("save_put", { baseRev: (await this.ok("save_get")).rev, saveVersion: 1, replace: true,
            json: JSON.stringify({ version: 1, totalXp: n === 4 ? 0 : 20000, xpCurve: 1, coins: 99, placed: [{ uid: 1, definitionId: "tent", x: 1, z: 2, rotation: 0 }] }) });
        await this.ok("profile_set_name", { name: "Clan Test " + n });
        this.id = (await admin("admin_player_find", { text: this.code })).data.players[0].userId;
        return this;
    }
    async rpc(name, data = {}, opId = "") {
        const r = await post("/v2/rpc/" + name, JSON.stringify({ opId, clientVersion: "0.7.0", data }), this.auth);
        assert.equal(r.status, 200, name + ": " + JSON.stringify(r.json));
        return JSON.parse(r.json.payload);
    }
    async ok(name, data, opId) { const r = await this.rpc(name, data, opId); assert.equal(r.ok, true, `${name}: ${r.code}`); return r.data; }
    async no(code, name, data) { assert.equal((await this.rpc(name, data)).code, code, `${name} ${JSON.stringify(data)}`); }
}
const server = async (name, body) => JSON.parse((await post(`/v2/rpc/${name}?http_key=${HTTP_KEY}`, JSON.stringify(body), "")).json.payload);
const admin = (name, data = {}) => server(name, { admin: "test-clans", reason: "automatic test", data });
const setAdmin = (disabled) => server("admin_user_set", { name: "test-clans", role: "owner", salt: "x", hash: "x", totp: "x", disabled });

const tag = "T" + Math.random().toString(36).slice(2, 5).toUpperCase().padEnd(3, "0");
const plan = (more = {}) => ({ name: "Testers " + tag, tag, description: "Only a test", badge: "1-2-3-4", join: "request", minLevel: 1, language: "de", ...more });
let leader, co, member, small, service;

before(async () => {
    assert.equal((await setAdmin(false)).ok, true);
    service = (await admin("admin_overview")).data.service;
    [leader, co, member, small] = await Promise.all([1, 2, 3, 4].map((n) => new Player().signIn(n)));
    // left over from a run that broke off
    for (const p of [leader, co, member, small]) {
        const { id } = (await p.ok("clan_get")).clan;
        if (id) assert.equal((await admin("admin_clan_set", { id, dissolve: true })).ok, true);
    }
});
after(async () => {
    for (const p of [leader, co, member, small])
        if (p && (await p.rpc("clan_get")).data?.role === "leader") await p.rpc("clan_dissolve");
    await admin("admin_service", service);
    await setAdmin(true);
});

let clan;
const SECOND = "second " + tag;
test("clan: create, with checks and unique name and tag", async () => {
    await small.no("LEVEL", "clan_create", plan());
    for (const bad of [{ tag: "t" }, { badge: "x" }, { join: "all" }, { minLevel: 0 }, { language: "xx" }, { description: "a".repeat(201) }])
        await leader.no("BAD_INPUT", "clan_create", plan(bad));
    for (const bad of [{ name: "Hurensohn" }, { name: "ab" }, { description: "www.x.com" }, { name: "<b>Clan" }])
        await leader.no("NAME_REJECTED", "clan_create", plan(bad));
    const op = guid();
    const made = await leader.ok("clan_create", plan(), op);
    clan = made.clan.id;
    assert.deepEqual([made.role, made.clan.tag, made.clan.members, made.clan.maxMembers, made.members[0].userId], ["leader", tag, 1, 30, leader.id]);
    assert.equal((await leader.ok("clan_create", plan(), op)).clan.id, clan, "repeated");
    await leader.no("ALREADY", "clan_create", plan({ name: "Another one", tag: "ZZZ9" }));
    await co.no("NAME_TAKEN", "clan_create", plan({ name: "TESTERS  ".trim() + " " + tag.toLowerCase(), tag: "ZZZ9" }));
    await co.no("TAG_TAKEN", "clan_create", plan({ name: "Another one" }));
    assert.equal((await co.ok("clan_get")).clan.id, "", "a failed attempt leaves nothing");
});

test("clan: find, show, ask, answer, invite", async () => {
    assert.ok((await co.ok("clan_find", { text: "#" + tag.toLowerCase() })).clans.some((c) => c.id === clan));
    assert.ok((await co.ok("clan_find", { text: "testers" })).clans.some((c) => c.id === clan));
    assert.equal((await co.ok("clan_find", { text: "%_%" })).clans.length, 0);
    assert.ok(Array.isArray((await co.ok("clan_find", { language: "de" })).clans));
    const seen = await co.ok("clan_show", { id: clan });
    assert.deepEqual([seen.members[0].online, seen.members[0].lastSeen, seen.members[0].since], [false, 0, 0], "strangers do not see who is online");

    assert.equal((await co.ok("clan_join", { id: clan })).asked[0].id, clan);
    await co.ok("clan_cancel", { id: clan });
    assert.equal((await leader.ok("clan_get")).requests.length, 0);
    await co.ok("clan_join", { id: clan });
    assert.equal((await leader.ok("clan_get")).requests[0].userId, co.id);
    await small.no("NOT_ALLOWED", "clan_answer", { userId: co.id, accept: true });
    assert.equal((await leader.ok("clan_answer", { userId: co.id, accept: true })).members.length, 2);
    assert.equal((await co.ok("clan_get")).role, "member");

    await leader.ok("clan_edit", plan({ join: "invite", description: "" }));
    await member.no("CLOSED", "clan_join", { id: clan });
    await co.ok("clan_invite", { code: member.code });
    const invite = (await member.ok("clan_get")).invites[0];
    assert.deepEqual([invite.clan.id, invite.by], [clan, "Clan Test 2"]);
    assert.equal((await member.ok("clan_join", { id: clan })).role, "member");
    await co.no("ALREADY", "clan_invite", { userId: member.id });
});

test("clan: every role against every action", async () => {
    await leader.ok("clan_role", { userId: co.id, role: "co" });
    const rights = [["clan_edit", plan({ join: "open", minLevel: 5 }), "leader co"], ["clan_answer", { userId: small.id, accept: true }, "leader co"], ["clan_kick", { userId: small.id }, "leader co"],
        ["clan_role", { userId: small.id, role: "co" }, "leader"], ["clan_claim", {}, "co"]];
    const all = { leader, co, member, none: small };
    for (const [name, data, allowed] of rights)
        for (const role in all)
            assert.equal((await all[role].rpc(name, data)).code === "NOT_ALLOWED", !allowed.split(" ").includes(role), `${role} ${name}`);
    for (const role of ["co", "member", "none"]) await all[role].no("NOT_ALLOWED", "clan_dissolve");
    await co.no("NOT_ALLOWED", "clan_kick", { userId: leader.id });
    await co.no("WAIT", "clan_claim");
    await small.no("LEVEL", "clan_join", { id: clan });
    assert.equal((await leader.ok("clan_get")).members.length, 3, "nothing has changed");
});

test("visit: friends and clan members, only the camp", async () => {
    const base = await member.ok("base_get", { userId: leader.id });
    assert.deepEqual([base.name, base.code, base.level], ["Clan Test 1", leader.code, 9]);
    assert.deepEqual(Object.keys(JSON.parse(base.json)).sort(), ["appearance", "buildings", "equipment", "placed", "quarters", "version"]);
    assert.doesNotMatch(JSON.stringify(base), /coins|99/);
    await small.no("NOT_FOUND", "base_get", { userId: leader.id });
    await leader.ok("friend_block", { userId: member.id });
    await member.no("NOT_FOUND", "base_get", { userId: leader.id });
    await leader.ok("friend_unblock", { userId: member.id });
});

test("chat: rules first, then only clean messages, for members only", async () => {
    const say = (who, text, more = {}) => who.rpc("chat_send", { channel: "clan", text, ...more });
    // the rules are asked for once per account, so the first run sees RULES and later ones do not
    if (!(await leader.ok("chat_list", { channel: "clan" })).rules) assert.equal((await say(leader, "hi")).code, "RULES");
    for (const p of [leader, co, member, small]) await p.ok("chat_rules", { accept: true });
    for (const [text, code] of [["", "BAD_INPUT"], ["a".repeat(201), "BAD_INPUT"], ["go to www.x.com", "LINK"], ["f u c k", "WORDS"]])
        assert.equal((await say(leader, text)).code, code, text);
    const op = guid();
    const text = "hello\u200b <3 " + op.slice(0, 5), shown = "hello <3 " + op.slice(0, 5);
    const sent = await leader.ok("chat_send", { channel: "clan", text }, op);
    await leader.ok("chat_send", { channel: "clan", text }, op);
    const first = await member.ok("chat_list", { channel: "clan" });
    const mine = first.messages.filter((m) => m.text === shown);
    assert.deepEqual([mine.length, mine[0].name, mine[0].code, mine[0].userId, mine[0].kind], [1, "Clan Test 1", leader.code, leader.id, "text"]);
    assert.equal(first.messages.some((m) => m.kind === "text" && !m.text), false, "no empty messages");
    assert.ok(first.messages.some((m) => m.kind === "joined" && m.userId === member.id));
    assert.ok(first.messages.some((m) => m.kind === "role_co" && m.by === "Clan Test 1"));
    assert.equal((await say(leader, "again")).code, "SLOW");
    await small.no("NOT_FOUND", "chat_list", { channel: "clan" });
    await small.no("NOT_FOUND", "chat_send", { channel: "clan", text: "x" });

    await co.ok("chat_send", { channel: "clan", text: SECOND });
    const news = await member.ok("chat_list", { channel: "clan", after: first.cursor });
    assert.ok(news.messages.some((m) => m.text === SECOND) && news.cursor > first.cursor);
    const older = await member.ok("chat_list", { channel: "clan", before: mine[0].created });
    assert.ok(older.messages.length > 0 && older.messages.every((m) => m.created < mine[0].created));

    await member.ok("friend_block", { userId: co.id });
    assert.equal((await member.ok("chat_list", { channel: "clan" })).messages.some((m) => m.userId === co.id), false, "blocked players are not heard");
    await member.ok("friend_unblock", { userId: co.id });
    await wait(3100);
    assert.equal((await say(leader, shown.toUpperCase())).code, "REPEAT");
});

test("chat: report, mute, remove, reset a name", async () => {
    const list = async (who) => (await who.ok("chat_list", { channel: "clan" })).messages;
    const target = (await list(leader)).find((m) => m.text === SECOND);
    await co.no("SELF", "report", { kind: "message", id: target.id, reason: "insult" });
    await small.no("NOT_FOUND", "report", { kind: "message", id: target.id, reason: "insult" });
    await leader.no("BAD_INPUT", "report", { kind: "message", id: target.id, reason: "x" });
    for (const p of [leader, leader, member]) await p.ok("report", { kind: "message", id: target.id, reason: "insult", note: "<b>he</b> keeps\u0007 doing it" });
    await member.ok("report", { kind: "message", id: target.id, reason: "hate", note: "worse" });
    await member.ok("report", { kind: "message", id: target.id, reason: "insult", note: "<b>he</b> keeps\u0007 doing it" });
    const report = (await admin("admin_report_list")).data.reports.find((r) => r.id === target.id);
    assert.equal(report.reports.length, 2, "twice by the same player counts once");
    assert.ok(report.reports.every((r) => r.note === "<b>he</b> keeps  doing it" && r.code.startsWith("#")));
    assert.deepEqual([report.reports.length, report.text, report.offenderName, report.context.filter((c) => c.kind === "reported").length], [2, SECOND, "Clan Test 2", 1]);
    assert.ok(report.context.length > 1);

    assert.equal((await admin("admin_account_flag", { userId: co.id, muteHours: 1, text: "Be nice" })).ok, true);
    const muted = await co.ok("chat_list", { channel: "clan" });
    assert.deepEqual([muted.muteText, muted.mutedUntil > 0], ["Be nice", true]);
    await co.no("MUTED", "chat_send", { channel: "clan", text: "let me talk" });
    await admin("admin_account_flag", { userId: co.id, muteHours: 0 });

    assert.equal((await admin("admin_report_close", { key: report.key, action: "remove" })).ok, true);
    assert.deepEqual((await list(leader)).filter((m) => m.id === target.id).map((m) => [m.gone, m.text]), [[true, ""]]);
    assert.equal((await admin("admin_report_list")).data.reports.some((r) => r.key === report.key), false);

    const name = (await admin("admin_account_name", { userId: co.id })).data.name;
    assert.match(name, /^Survivor \d{4}$/);
    assert.equal((await list(leader)).find((m) => m.userId === co.id).name, name);
    assert.equal((await co.ok("hello", { platform: "test" })).name, name);
});

test("chat: global is off, then testers only, and needs a level", async () => {
    await leader.no("CHAT_OFF", "chat_list", { channel: "de" });
    await leader.no("BAD_INPUT", "chat_list", { channel: "xx" });
    await admin("admin_service", { ...service, features: { ...service.features, global_chat: "tester" } });
    await leader.no("CHAT_OFF", "chat_list", { channel: "de" });
    for (const p of [leader, small]) await admin("admin_account_flag", { userId: p.id, tester: true });
    try {
        await wait(3100);
        const text = "global " + guid().slice(0, 6);
        await leader.ok("chat_send", { channel: "de", text });
        assert.ok((await small.ok("chat_list", { channel: "de" })).messages.some((m) => m.text === text));
        assert.equal((await small.ok("chat_list", { channel: "en" })).messages.some((m) => m.text === text), false);
        await small.no("LEVEL", "chat_send", { channel: "de", text: "hi" });
        await member.no("CHAT_OFF", "chat_list", { channel: "de" });
    } finally {
        for (const p of [leader, small]) await admin("admin_account_flag", { userId: p.id, tester: false });
        await admin("admin_service", service);
    }
});

test("clan: kick, two joins at once, leader leaves, last one leaves", async () => {
    await leader.ok("clan_kick", { userId: member.id });
    assert.equal((await member.ok("clan_get")).clan.id, "");
    await member.no("NOT_FOUND", "chat_list", { channel: "clan" });
    await leader.ok("clan_edit", plan({ join: "open", minLevel: 1 }));
    assert.equal((await admin("admin_clan_get", { id: clan })).data.members.length, 2);
    const twice = await Promise.all([member.rpc("clan_join", { id: clan }), member.rpc("clan_join", { id: clan })]);
    assert.ok(twice.some((r) => r.ok) && twice.every((r) => r.ok || ["BUSY", "ALREADY"].includes(r.code)), JSON.stringify(twice.map((r) => r.code)));
    assert.equal((await leader.ok("clan_get")).members.length, 3);

    assert.equal((await leader.ok("clan_leave")).clan.id, "");
    const now = await co.ok("clan_get");
    assert.deepEqual([now.role, now.members.length], ["leader", 2], "the co-leader leads");
    await leader.no("WAIT", "clan_join", { id: clan });

    assert.equal((await admin("admin_clan_set", { id: clan, leader: member.id })).ok, true);
    assert.deepEqual([(await member.ok("clan_get")).role, (await co.ok("clan_get")).role], ["leader", "co"]);
    assert.equal((await admin("admin_clan_set", { id: clan, name: "Renamed " + tag })).ok, true);
    assert.equal((await admin("admin_clan_find", { text: "renamed " + tag })).data.clans[0].id, clan);

    await co.ok("clan_leave");
    await member.ok("clan_leave");
    await small.no("NOT_FOUND", "clan_show", { id: clan });
});

test("clan: a dissolved clan frees its name", async () => {
    await small.ok("save_put", { baseRev: (await small.ok("save_get")).rev, saveVersion: 1, replace: true, json: JSON.stringify({ version: 1, totalXp: 20000, xpCurve: 1 }) });
    const again = await small.ok("clan_create", plan({ name: "Renamed " + tag }));
    assert.equal(again.clan.name, "Renamed " + tag);
    assert.equal((await admin("admin_clan_set", { id: again.clan.id, dissolve: true })).ok, true);
    assert.deepEqual([(await small.ok("clan_get")).clan.id, (await small.ok("clan_get")).waitUntil], ["", 0]);
});

// Nakama refuses the token of an erased account (401), unless it is from the same second or Nakama was restarted since: then we do.
const gone = async (p, name, data = {}) => {
    const r = await post("/v2/rpc/" + name, JSON.stringify({ opId: "", clientVersion: "0.7.0", data }), p.auth);
    assert.ok(r.status === 401 || JSON.parse(r.json.payload).code === "DELETED", `${name}: ${r.status} ${JSON.stringify(r.json)}`);
};

test("account: delete, change your mind, and really gone at the end", async () => {
    const goner = await new Player().signIn(5), op = guid();
    await goner.no("BAD_INPUT", "account_delete", {});
    const { deleteAt } = await goner.ok("account_delete", { confirm: true }, op);
    assert.ok(Math.abs(deleteAt - Date.now() / 1000 - 14 * 86400) < 10);
    assert.equal((await goner.ok("hello", { platform: "test" })).deleteAt, deleteAt);
    assert.equal((await goner.ok("account_delete", { confirm: true })).deleteAt, deleteAt, "asking again does not start over");
    const night = async () => (await server("system_nightly", {})).data;
    assert.equal((await night()).failed, 0);
    assert.equal((await admin("admin_player_find", { text: goner.code })).data.players.length, 1, "not before its time");
    await goner.ok("account_keep");
    assert.equal((await goner.ok("hello", { platform: "test" })).deleteAt, 0);

    // leaves as much behind as possible: a clan with an heir, a friend, a message, a report in both directions, a letter
    const host = await new Player().signIn(6);
    const old = (await host.ok("clan_get")).clan.id;
    if (old) await admin("admin_clan_set", { id: old, dissolve: true });
    const others = (await host.ok("clan_create", plan({ name: "Hosts " + tag, tag: "H" + tag.slice(1) }))).clan.id;
    assert.equal((await goner.ok("clan_join", { id: others })).asked.length, 1);
    const made = await goner.ok("clan_create", plan({ name: "Goners " + tag, tag: "G" + tag.slice(1), join: "open" }));
    assert.equal((await host.ok("clan_get")).requests.length, 0, "who has a clan asks nowhere else");
    await admin("admin_clan_set", { id: others, dissolve: true });
    await small.ok("clan_join", { id: made.clan.id });
    await goner.ok("chat_rules", { accept: true });
    await goner.ok("chat_send", { channel: "clan", text: "goodbye " + tag });
    await goner.ok("friend_add", { code: small.code });
    await small.ok("friend_answer", { userId: goner.id, accept: true });
    await small.ok("report", { kind: "player", id: goner.id, reason: "spam" });
    await goner.ok("report", { kind: "player", id: small.id, reason: "spam" });
    assert.equal((await admin("admin_mail_send", { id: "srv-" + guid().slice(0, 12), to: [goner.id], from: "Automatic test", subject: "x", body: "x", days: 1, attachments: [] })).ok, true);

    assert.equal((await admin("admin_account_delete", { userId: goner.id, days: 0 })).data.deleted, true);
    await gone(goner, "friends_list");
    await gone(goner, "hello", { platform: "test" });
    await gone(goner, "save_put", { baseRev: 0, saveVersion: 1, json: "{}" });
    assert.deepEqual(await night(), { erased: 0, failed: 0 }, "nothing left to do");
    assert.equal((await admin("admin_player_get", { userId: goner.id })).code, "NOT_FOUND");
    const left = await small.ok("clan_get");
    assert.deepEqual([left.role, left.members.length], ["leader", 1], "the clan goes on");
    const everything = JSON.stringify([left, await small.ok("friends_list"), await small.ok("chat_list", { channel: "clan" }), await admin("admin_report_list"), await admin("admin_mail_list")]);
    assert.equal(everything.includes(goner.id), false, "no trace of the account");
    assert.equal(everything.includes("goodbye " + tag), false);
    await admin("admin_report_close", { key: "player-" + small.id, action: "ok" });

    // by the player, at once: the last one in the clan takes it along, the friend loses a friend
    const quick = await new Player().signIn(5);
    assert.notEqual(quick.id, goner.id, "a new account, nothing comes back");
    const alone = (await quick.ok("clan_create", plan({ name: "Alone " + tag, tag: "A" + tag.slice(1) }))).clan.id;
    await quick.ok("friend_add", { code: small.code });
    await small.ok("friend_answer", { userId: quick.id, accept: true });
    await quick.no("BAD_INPUT", "account_delete", { now: true });
    assert.deepEqual(await quick.ok("account_delete", { confirm: true, now: true }), { deleted: true, deleteAt: 0 });
    await gone(quick, "account_delete", { confirm: true, now: true });
    await small.no("NOT_FOUND", "clan_show", { id: alone });
    assert.equal(JSON.stringify(await small.ok("friends_list")).includes(quick.id), false);
    // asking for the account without making a new one is how the game finds out at its next start
    const again = await post("/v2/account/authenticate/device?create=false", { id: "000000000000400080000000000000c5" }, "Basic " + Buffer.from(SERVER_KEY + ":").toString("base64"));
    assert.equal(again.status, 404);
});
