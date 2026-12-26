// Co-op with three accounts of their own over real sockets: seats, invitations, who sent what, lost lines, limits and how fast it is.
import { test, before, after } from "node:test";
import assert from "node:assert/strict";

const { API_PORT, SERVER_KEY } = process.env, ROOT = `127.0.0.1:${API_PORT}`, V = "0.8.0";
const wait = (ms) => new Promise((r) => setTimeout(r, ms));
const post = async (path, body, authorization) => {
    const r = await fetch(`http://${ROOT}/v2/${path}`, { method: "POST", headers: { authorization }, body: JSON.stringify(body) });
    return { status: r.status, json: await r.json() };
};

class Line {
    seen = []; waiting = []; cid = 0; open = true;
    static async to(token) {
        const line = new Line(), ws = line.ws = new WebSocket(`ws://${ROOT}/ws?status=false&format=json&token=${token}`);
        ws.onmessage = (e) => {
            const m = JSON.parse(e.data), d = m.match_data;
            line.seen.push(d ? { op: Number(d.op_code), data: Buffer.from(d.data ?? "", "base64"), at: performance.now() } : m);
            line.waiting = line.waiting.filter((w) => !w());
        };
        ws.onclose = () => { line.open = false; line.waiting = line.waiting.filter((w) => !w()); };
        await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = () => no(new Error("socket refused")); });
        return line;
    }
    // the first message that fits, also one that is here already; taken out of the pile
    next(fits, ms = 4000, what = "message") {
        return new Promise((ok, no) => {
            const look = () => { const i = this.seen.findIndex(fits); if (i < 0) return false; clearTimeout(timer); ok(this.seen.splice(i, 1)[0]); return true; };
            const timer = setTimeout(() => { this.waiting = this.waiting.filter((w) => w !== look); no(new Error("nothing came: " + what + " " + JSON.stringify(this.seen).slice(0, 300))); }, ms);
            if (!look()) this.waiting.push(look);
        });
    }
    ask(what) { const cid = String(++this.cid); this.ws.send(JSON.stringify({ cid, ...what })); return this.next((m) => m.cid === cid, 4000, JSON.stringify(what).slice(0, 80)); }
    join(id, version = V) { this.id = id; return this.ask({ match_join: { match_id: id, metadata: { version } } }); }
    send(op, to, data = Buffer.alloc(0)) { this.ws.send(JSON.stringify({ match_data_send: { match_id: this.id, op_code: String(op), data: Buffer.concat([Buffer.from([to]), Buffer.from(data)]).toString("base64"), reliable: true } })); }
    op(op, ms) { return this.next((m) => m.op === op, ms, "op " + op); }
    async list(fits, ms) { return JSON.parse((await this.next((m) => m.op === 100 && fits(JSON.parse(m.data)), ms, "list " + fits)).data); }
    none() { return this.seen.filter((m) => m.op >= 1 && m.op < 100).length === 0; }
    drop() { this.ws.close(); }
}

class Player {
    async signIn(n) {
        const r = await post("account/authenticate/device?create=true", { id: "000000000000400080000000000000d" + n }, "Basic " + btoa(SERVER_KEY + ":"));
        assert.equal(r.status, 200);
        this.token = r.json.token;
        this.id = JSON.parse(Buffer.from(this.token.split(".")[1], "base64url")).uid;
        this.code = (await this.ok("hello", { platform: "test" })).playerCode;
        return this;
    }
    async rpc(name, data = {}) {
        const r = await post("rpc/" + name, JSON.stringify({ opId: "", clientVersion: V, data }), "Bearer " + this.token);
        assert.equal(r.status, 200, name + JSON.stringify(r.json));
        return JSON.parse(r.json.payload);
    }
    async ok(name, data) { const r = await this.rpc(name, data); assert.equal(r.ok, true, `${name}: ${r.code}`); return r.data; }
    async no(code, name, data) { assert.equal((await this.rpc(name, data)).code, code, name); }
    line() { return Line.to(this.token); }
}
let host, ann, bob, eve;
const lines = [];
const line = async (p) => { const l = await p.line(); lines.push(l); return l; };
const befriend = async (a, b) => {
    const list = await a.ok("friends_list");
    if (list.friends.some((f) => f.userId === b.id)) return;
    await a.rpc("friend_add", { code: b.code });
    await b.rpc("friend_answer", { userId: a.id, accept: true });
};
// a raid with everybody in their seat
const raid = async (first, ...guests) => {
    const { id } = await first.ok("coop_create", { map: "harbor", version: V }), h = await line(first);
    assert.ok((await h.join(id)).match, "the host gets in");
    const all = [h];
    for (const g of guests) {
        await first.ok("coop_invite", { id, userId: g.id });
        const l = await line(g);
        assert.ok((await l.join(id)).match, "a guest gets in");
        all.push(l);
    }
    await Promise.all(all.map((l) => l.list((x) => x.players.length === all.length && x.players.every((p) => p.here))));
    return [id, ...all];
};

before(async () => {
    [host, ann, bob, eve] = await Promise.all([1, 2, 3, 4].map((n) => new Player().signIn(n)));
    await Promise.all([befriend(host, ann), befriend(host, bob), befriend(ann, bob)]);
});
after(() => lines.forEach((l) => l.drop()));

test("coop: invite, list, decline, and who may not", async () => {
    await host.no("BAD_INPUT", "coop_create", { map: "<b>", version: V });
    const { id } = await host.ok("coop_create", { map: "harbor", version: V });
    assert.deepEqual((await ann.ok("coop_list")).invites, []);
    await host.no("NOT_ALLOWED", "coop_invite", { id, userId: eve.id });
    await host.no("SELF", "coop_invite", { id, userId: host.id });
    await ann.no("NOT_FOUND", "coop_invite", { id, userId: host.id });
    await host.no("NOT_FOUND", "coop_invite", { id: "x", userId: ann.id });
    await host.ok("coop_invite", { id, userId: ann.id });
    const [invite] = (await ann.ok("coop_list")).invites;
    assert.deepEqual([invite.id, invite.map, invite.version, invite.players, invite.host.userId, invite.host.code], [id, "harbor", V, 1, host.id, host.code]);
    assert.ok(invite.until > Date.now() / 1000 + 100);
    await ann.ok("coop_decline", { id });
    assert.deepEqual((await ann.ok("coop_list")).invites, []);
    const l = await line(ann);
    assert.match((await l.join(id)).error.message, /NOT_ALLOWED/, "declined is declined");
    const e = await line(eve);
    assert.match((await e.join(id)).error.message, /NOT_ALLOWED/);
    // a new raid closes the old one
    const h = await line(host);
    await h.join(id);
    await host.ok("coop_invite", { id, userId: ann.id });
    await host.ok("coop_create", { map: "mine", version: V });
    assert.equal(JSON.parse((await h.op(102)).data).reason, "CLOSED");
    assert.deepEqual((await ann.ok("coop_list")).invites, [], "an invitation to a closed raid is gone");
});

test("coop: seats, version, messages to one and to all, nobody pretends to be the host", async () => {
    const { id } = await host.ok("coop_create", { map: "harbor", version: V }), h = await line(host), a = await line(ann);
    await h.join(id);
    await host.ok("coop_invite", { id, userId: ann.id });
    assert.match((await a.join(id, "0.7.1")).error.message, /VERSION/);
    assert.ok((await a.join(id)).match);
    assert.deepEqual((await ann.ok("coop_list")).invites, [], "taken");
    await host.no("ALREADY", "coop_invite", { id, userId: ann.id });
    await host.ok("coop_invite", { id, userId: bob.id });
    const b = await line(bob);
    await b.join(id);
    const list = await b.list((x) => x.players.length === 3 && x.players.every((p) => p.here));
    assert.deepEqual([list.map, list.started, list.you, list.players.map((p) => p.userId)], ["harbor", false, 2, [host.id, ann.id, bob.id]]);
    await befriend(host, eve);
    await host.no("FULL", "coop_invite", { id, userId: eve.id });
    await host.ok("friend_remove", { userId: eve.id });

    a.send(7, 255, "hello");
    for (const l of [h, b]) { const m = await l.op(7); assert.deepEqual([m.data[0], m.data.subarray(1).toString()], [1, "hello"]); }
    b.send(8, 0, "only you");
    assert.equal((await h.op(8)).data[0], 2);
    h.send(9, 1); assert.equal((await a.op(9)).data[0], 0);
    a.send(100, 255, "{}"); a.send(102, 255, "{}"); a.send(0, 255); a.send(7, 1, "to myself"); a.send(7, 9, "nobody");
    // order of one sender
    for (let i = 0; i < 20; i++) a.send(10, 0, [i]);
    const order = []; for (let i = 0; i < 20; i++) order.push((await h.op(10)).data[1]);
    assert.deepEqual(order, [...Array(20).keys()]);
    assert.ok([h, a, b].every((l) => l.none()) && !b.seen.some((m) => m.op === 102), "nothing else came through");

    // only the host starts
    a.send(101, 255); await wait(200);
    h.send(101, 255);
    assert.equal((await a.list((x) => x.started)).started, true);
    await host.no("STARTED", "coop_invite", { id, userId: ann.id });
});

test("coop: size and number of messages have a limit", async () => {
    const [, h, a] = await raid(host, ann);
    a.send(1, 0, Buffer.alloc(8191, 7));
    assert.equal((await h.op(1)).data.length, 8192);
    a.send(1, 0, Buffer.alloc(8192, 7));
    await wait(1100);
    for (let i = 0; i < 100; i++) a.send(2, 0, [i]);
    await wait(500);
    const came = h.seen.filter((m) => m.op === 2).length;
    // 100 at once can fall into two seconds of the counter
    assert.ok(came >= 60 && came <= 100, "came " + came);
    assert.equal(h.seen.some((m) => m.op === 1), false, "too big is dropped");
    assert.ok(a.open, "and the line stays");
});

test("coop: a broken line keeps the seat, leaving gives it up, the host ends it", async () => {
    const [id, h, a, b] = await raid(host, ann, bob);
    h.send(101, 255);
    await h.list((x) => x.started);
    a.drop();
    assert.equal((await h.list((x) => x.players.some((p) => !p.here))).players.length, 3, "the seat is held");
    const back = await line(ann);
    assert.ok((await back.join(id)).match, "back after the start");
    assert.equal((await back.list((x) => x.players.every((p) => p.here))).you, 1);
    // a second line of the same player replaces the first
    const again = await line(ann);
    assert.ok((await again.join(id)).match);
    await again.list((x) => x.you === 1);
    again.send(5, 0, "new"); assert.equal((await h.op(5)).data[0], 1);
    await b.ask({ match_leave: { match_id: id } });
    assert.equal((await h.list((x) => x.players.length === 2)).players.length, 2, "left on purpose");
    assert.match((await b.join(id)).error.message, /STARTED/);
    await h.ask({ match_leave: { match_id: id } });
    assert.equal(JSON.parse((await again.op(102)).data).reason, "HOST_LEFT");
});

test("coop: the host is missed for 15 seconds", async () => {
    const [id, h, a] = await raid(host, ann), from = performance.now();
    h.drop();
    await a.list((x) => !x.players[0].here);
    const end = await a.op(102, 20000), after = (performance.now() - from) / 1000;
    assert.equal(JSON.parse(end.data).reason, "HOST_LEFT");
    assert.ok(after > 14 && after < 17, after + " s");
    assert.ok((await a.join(id)).error, "it is over");
});

test("coop: another device or a wrong token does not get in", async () => {
    const { id } = await host.ok("coop_create", { map: "harbor", version: V });
    await assert.rejects(Line.to("nonsense"));
    // same account, but hello was never said: a new account has no device yet
    const r = await post("account/authenticate/device?create=true", { id: crypto.randomUUID().replace(/-/g, "") }, "Basic " + btoa(SERVER_KEY + ":"));
    const l = await Line.to(r.json.token); lines.push(l);
    assert.match((await l.join(id)).error.message, /OTHER_DEVICE/);
    await post("rpc/hello", JSON.stringify({ opId: "", clientVersion: V, data: {} }), "Bearer " + r.json.token);
    await post("rpc/account_delete", JSON.stringify({ opId: "", clientVersion: V, data: { confirm: true, now: true } }), "Bearer " + r.json.token);
});

// another host: one account may only create and invite 20 times a minute
test("coop: how long a message takes", async () => {
    const [, h, a] = await raid(bob, ann, host), times = [];
    for (let i = 0; i < 100; i++) {
        const at = performance.now();
        a.send(3, 0, Buffer.alloc(200));
        times.push((await h.op(3)).at - at);
        await wait(23 + i % 20);
    }
    times.sort((x, y) => x - y);
    console.log(`one way over the server: median ${times[50].toFixed(1)} ms, 95 % ${times[95].toFixed(1)} ms, worst ${times[99].toFixed(1)} ms`);
    assert.ok(times[95] < 60);
});
