// The portal's own door: sign-in, second factor, sessions. What an admin may do is tested in integration.test.mjs.
import { test, before, after } from "node:test";
import assert from "node:assert/strict";
import { request } from "node:http";
import { randomBytes } from "node:crypto";
import { codeAt, hash, newSecret, stepOf } from "/admin/auth.ts";

const PORT = Number(process.env.ADMIN_PORT ?? 7360), NAME = "test-portal";
const password = randomBytes(12).toString("hex"), totp = newSecret(), salt = randomBytes(16).toString("hex");
const nakama = (rpc, body) => fetch(`http://127.0.0.1:${process.env.API_PORT}/v2/rpc/${rpc}?http_key=${process.env.HTTP_KEY}`, { method: "POST", body: JSON.stringify(JSON.stringify(body)) });
const set = (disabled, role = "read") => nakama("admin_user_set", { name: NAME, role, salt, hash: hash(password, salt), totp, disabled });

// fetch does not let us forge Host, so plain http
function send(path, { body = {}, cookie = "", headers = {}, method = "POST" } = {}) {
    return new Promise((ok, no) => {
        const req = request({ host: "127.0.0.1", port: PORT, path, method, headers: { host: "localhost:" + PORT, "x-portal": "1", cookie, ...headers } }, (res) => {
            let text = "";
            res.setEncoding("latin1").on("data", (c) => text += c).on("end", () => { let json = null; try { json = JSON.parse(text); } catch { } ok({ status: res.statusCode, json, text, headers: res.headers }); });
        });
        req.on("error", no);
        req.end(method === "POST" ? JSON.stringify(body) : undefined);
    });
}
const now = () => codeAt(totp, Math.floor(Date.now() / 30000));

before(() => set(false));
after(() => set(true));

test("codes follow RFC 6238", () => {
    const rfc = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";
    assert.deepEqual([1, 37037036, 666666666].map((s) => codeAt(rfc, s)), ["287082", "081804", "353130"]);
    assert.equal(stepOf(rfc, "287082", 59000), 1);
    assert.equal(stepOf(rfc, "287082", 159000), 0);
});

test("nothing without a sign-in", async () => {
    for (const path of ["/api/me", "/api/admin_overview", "/api/admin_player_get"])
        assert.equal((await send(path)).status, 401, path);
    assert.equal((await send("/api/me", { cookie: "portal=" + "0".repeat(64) })).status, 401);
});

test("the page itself is served with a strict policy, other files are not", async () => {
    const page = await send("/", { method: "GET" });
    assert.equal(page.status, 200);
    assert.match(page.headers["content-security-policy"], /default-src 'none'; script-src 'self'/);
    for (const [path, type] of [["/app.js", "text/javascript"], ["/game/logo.webp", "image/webp"], ["/game/fonts/bebas.woff2", "font/woff2"], ["/game/catalog.json", "application/json"]]) {
        const file = await send(path, { method: "GET" });
        assert.ok(file.status === 200 && file.headers["content-type"].startsWith(type), path);
    }
    for (const path of ["/game", "/game/", "/game/../../server.ts", "/%2e%2e/server.ts", "/index.html", "/server.ts", "/../server.ts", "/constructor", "/api/me"])
        assert.equal((await send(path, { method: "GET" })).status, 404, path);
});

test("foreign host names and foreign sites are refused", async () => {
    assert.equal((await send("/", { method: "GET", headers: { host: "evil.example:7360" } })).status, 421);
    assert.equal((await send("/api/sign-in", { headers: { "x-portal": "" } })).status, 404);
});

test("sign in, use it, sign out", async () => {
    const code = now();
    assert.equal((await send("/api/sign-in", { body: { name: NAME, password: "wrong", code } })).status, 401);
    const missing = String((Number(code) + 1) % 1000000).padStart(6, "0");
    assert.equal((await send("/api/sign-in", { body: { name: NAME, password, code: missing } })).status, 401);
    const r = await send("/api/sign-in", { body: { name: NAME, password, code } });
    assert.equal(r.status, 200);
    assert.match(r.headers["set-cookie"][0], /HttpOnly; SameSite=Strict/);
    assert.equal((await send("/api/sign-in", { body: { name: NAME, password, code } })).status, 401, "a code works once");

    const cookie = r.headers["set-cookie"][0].split(";")[0];
    assert.deepEqual((await send("/api/me", { cookie })).json, { ok: true, name: NAME, role: "read" });
    const o = (await send("/api/admin_overview", { cookie })).json;
    assert.ok(o.ok && o.data.players > 0 && "lastBackup" in o.data);
    // the name in the request is ignored, the session decides
    assert.equal((await send("/api/admin_service", { cookie, body: { admin: "test-owner", reason: "attack", data: {} } })).json.code, "NOT_ALLOWED");
    for (const rpc of ["admin_user_get", "admin_user_set", "save_get"])
        assert.equal((await send("/api/" + rpc, { cookie, body: { name: NAME } })).status, 404, rpc);

    // the picture of a bug report: a JPEG for those who may see it, nothing for anybody else
    const api = `http://127.0.0.1:${process.env.API_PORT}/v2/`, post = async (path, auth, body) => (await fetch(api + path, { method: "POST", headers: { authorization: auth }, body: JSON.stringify(body) })).json();
    const { token } = await post("account/authenticate/device?create=true", "Basic " + btoa(process.env.SERVER_KEY + ":"), { id: "000000000000400080000000000000a1" });
    const user = JSON.parse(Buffer.from(token.split(".")[1], "base64url")).uid, id = crypto.randomUUID(), shot = `/picture/${user}/${id}`;
    const sent = JSON.parse((await post("rpc/bug_report", "Bearer " + token, JSON.stringify({ opId: "", clientVersion: "0.7.0", data: { id, text: "x", picture: "/9j/AAAA" } }))).payload);
    assert.ok(sent.ok, JSON.stringify(sent));
    assert.equal((await send(shot, { method: "GET", cookie })).status, 404, "read may not see bugs");
    await set(false, "support");
    assert.equal((await send(shot, { method: "GET" })).status, 404, "no session");
    const jpg = await send(shot, { method: "GET", cookie });
    assert.deepEqual([jpg.status, jpg.headers["content-type"], jpg.headers["x-content-type-options"], Buffer.from(jpg.text, "latin1").toString("base64")], [200, "image/jpeg", "nosniff", "/9j/AAAA"]);

    await set(true);
    assert.equal((await send("/api/admin_overview", { cookie })).json.code, "NOT_ALLOWED", "access withdrawn works at once");
    await send("/api/sign-out", { cookie });
    assert.equal((await send("/api/me", { cookie })).status, 401);
});
