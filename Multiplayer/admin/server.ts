// The admin portal: signs admins in, passes their requests on to Nakama and serves the pages. No packages, only Node.
// Listens on 127.0.0.1 of the server. The way in is an SSH tunnel, see README.
import { createServer, type IncomingMessage, type ServerResponse } from "node:http";
import { randomBytes } from "node:crypto";
import { readFileSync, readdirSync, statSync } from "node:fs";
import { call } from "./nakama.ts";
import { hash, same, stepOf } from "./auth.ts";

const PORT = 7360, HOURS = 12;
const RPCS = new Set(["admin_overview", "admin_live_list", "admin_player_find", "admin_player_get", "admin_save_restore",
    "admin_account_flag", "admin_account_logout", "admin_service", "admin_log",
    "admin_mail_send", "admin_mail_list", "admin_mail_recall",
    "admin_report_list", "admin_report_close", "admin_account_name", "admin_account_delete", "admin_clan_find", "admin_clan_get", "admin_clan_set",
    "admin_save_edit", "admin_copy_get", "admin_note_set", "admin_account_export", "admin_user_list", "admin_user_change", "admin_banner", "admin_trade_get", "admin_trade_set", "admin_trade_restock", "admin_suspect_list", "admin_suspect_close", "admin_bug_list", "admin_bug_get", "admin_bug_set"]);
const TYPES: Record<string, string> = { html: "text/html; charset=utf-8", js: "text/javascript; charset=utf-8", css: "text/css; charset=utf-8", json: "application/json; charset=utf-8", webp: "image/webp", woff2: "font/woff2" };
// Everything in public/, read once at the start. Only what is in here can be asked for, so no path can lead out of the folder.
const PUBLIC = new URL("public/", import.meta.url);
const pages = Object.fromEntries((readdirSync(PUBLIC, { recursive: true }) as string[]).map((f) => f.replaceAll("\\", "/")).filter((f) => TYPES[f.split(".").pop()!])
    .map((f) => ["/" + (f === "index.html" ? "" : f), { type: TYPES[f.split(".").pop()!], body: readFileSync(new URL(f, PUBLIC)), cache: /\.(webp|woff2)$/.test(f) ? "max-age=86400" : "no-cache" }]));

type Session = { name: string, role: string, until: number };
const sessions = new Map<string, Session>();
const lastStep = new Map<string, number>();
let failures: number[] = [];

function answer(res: ServerResponse, status: number, body: unknown, headers: Record<string, string> = {}): void {
    res.writeHead(status, { "content-type": "application/json; charset=utf-8", "cache-control": "no-store", ...headers }).end(JSON.stringify(body));
}

async function read(req: IncomingMessage): Promise<any> {
    let text = "";
    for await (const chunk of req) {
        text += chunk;
        if (text.length > 100000)
            throw new Error("too big");
    }
    const body = JSON.parse(text);
    if (body === null || typeof body !== "object")
        throw new Error("no object");
    return body;
}

const cookieOf = (req: IncomingMessage) => /(?:^|; )portal=([a-f0-9]{64})/.exec(req.headers.cookie ?? "")?.[1] ?? "";

function sessionOf(req: IncomingMessage): Session | null {
    const s = sessions.get(cookieOf(req));
    return s && s.until > Date.now() ? s : null;
}

async function signIn(req: IncomingMessage, res: ServerResponse): Promise<void> {
    const { name, password, code } = await read(req);
    const now = Date.now();
    failures = failures.filter((t) => t > now - 10 * 60000);
    if (failures.length >= 10)
        return answer(res, 429, { ok: false, code: "TOO_MANY" });
    // counted before checking, so many at once do not slip through
    failures.push(now);
    const found = await call("admin_user_get", { name: String(name) });
    // the same work for unknown names, so nobody can find out which ones exist
    const user = found.ok ? found.data : { salt: "00".repeat(16), hash: "", totp: "A".repeat(32) };
    const right = same(hash(String(password).slice(0, 200), user.salt), user.hash);
    const step = stepOf(user.totp, String(code).replace(/\s/g, ""));
    // every code works once
    if (!found.ok || !right || !step || step <= (lastStep.get(name) ?? 0)) {
        console.log(`sign-in refused: ${JSON.stringify(String(name).slice(0, 20))}`);
        return answer(res, 401, { ok: false, code: "WRONG" });
    }
    lastStep.set(name, step);
    failures.pop();
    for (const [id, s] of sessions)
        if (s.until < now)
            sessions.delete(id);
    const id = randomBytes(32).toString("hex");
    sessions.set(id, { name, role: user.role, until: now + HOURS * 3600000 });
    console.log(`signed in: ${name}`);
    answer(res, 200, { ok: true, name, role: user.role }, { "set-cookie": `portal=${id}; HttpOnly; SameSite=Strict; Path=/; Max-Age=${HOURS * 3600}` });
}

// Newest nightly backup in unix seconds, 0 if there is none.
function lastBackup(): number {
    try {
        return Math.max(0, ...readdirSync("/backups").filter((f) => f.endsWith(".dump")).map((f) => Math.floor(statSync("/backups/" + f).mtimeMs / 1000)));
    } catch {
        return 0;
    }
}

createServer(async (req, res) => {
    res.setHeader("content-security-policy", "default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; form-action 'none'; frame-ancestors 'none'; base-uri 'none'");
    res.setHeader("x-content-type-options", "nosniff");
    res.setHeader("referrer-policy", "no-referrer");
    try {
        // Only by the tunnel's own name: a foreign web page must not reach the portal through a name that points to 127.0.0.1.
        if (!/^(localhost|127\.0\.0\.1):\d+$/.test(req.headers.host ?? ""))
            return answer(res, 421, { ok: false, code: "WRONG_HOST" });
        const path = (req.url ?? "/").split("?")[0];
        if (req.method === "GET" && Object.hasOwn(pages, path)) {
            res.writeHead(200, { "content-type": pages[path].type, "cache-control": pages[path].cache }).end(pages[path].body);
            return;
        }
        // The picture of a bug report. The player's game made it, so it leaves here as a JPEG and nothing else.
        const shot = /^\/picture\/([0-9a-f-]{36})\/([0-9a-f-]{32,36})$/.exec(path);
        if (req.method === "GET" && shot) {
            const session = sessionOf(req);
            const found = session && await call("admin_bug_picture", { admin: session.name, reason: "", data: { userId: shot[1], id: shot[2] } });
            if (!found || !found.ok)
                return answer(res, 404, { ok: false, code: "NOT_FOUND" });
            res.writeHead(200, { "content-type": "image/jpeg", "cache-control": "private, max-age=3600" }).end(Buffer.from(found.data.jpg, "base64"));
            return;
        }
        // Another site can neither set this header nor send the cookie.
        if (req.method !== "POST" || req.headers["x-portal"] !== "1")
            return answer(res, 404, { ok: false, code: "NOT_FOUND" });
        if (path === "/api/sign-in")
            return await signIn(req, res);
        const session = sessionOf(req);
        if (!session)
            return answer(res, 401, { ok: false, code: "SIGN_IN" });
        if (path === "/api/me")
            return answer(res, 200, { ok: true, name: session.name, role: session.role });
        if (path === "/api/sign-out") {
            sessions.delete(cookieOf(req));
            return answer(res, 200, { ok: true });
        }
        const rpc = path.replace("/api/", "");
        if (!RPCS.has(rpc))
            return answer(res, 404, { ok: false, code: "NOT_FOUND" });
        const body = await read(req);
        // who it is comes from the session, never from the browser
        const result = await call(rpc, { admin: session.name, reason: body.reason, data: body.data });
        if (rpc === "admin_overview" && result.ok)
            result.data.lastBackup = lastBackup();
        answer(res, 200, result);
    } catch (e) {
        console.error(String(e));
        if (!res.headersSent)
            answer(res, 500, { ok: false, code: "SERVER_ERROR" });
    }
}).listen(PORT, "0.0.0.0", () => console.log("portal ready"));

for (const signal of ["SIGTERM", "SIGINT"] as const)
    process.on(signal, () => process.exit(0));
