// The RPCs of the admin portal. Only the portal's server may call them, with the secret http_key; the proxy blocks that key from outside.
// Rights are checked here, not in the browser, and every change writes a line into admin_log.

const FOREVER = 253402300799;
const ROLES: { [role: string]: string[] } = {
    owner: ["view", "restore", "ban", "banLong", "logout", "tester", "service", "log", "mail", "mailAll", "gift", "chat", "clan", "delete", "edit", "note", "admins", "bugs", "trade"],
    support: ["view", "restore", "ban", "logout", "log", "mail", "chat", "note", "bugs"],
    moderation: ["view", "ban", "mail", "chat", "note"],
    read: ["view"]
};

interface AdminCall {
    error: string;
    admin: string;
    role: string;
    reason: string;
    data: any;
}

function may(role: string, right: string): boolean {
    return Object.prototype.hasOwnProperty.call(ROLES, role) && ROLES[role].indexOf(right) >= 0;
}

function adminEnter(ctx: nkruntime.Context, nk: nkruntime.Nakama, payload: string, right: string, changes: boolean): AdminCall {
    if (ctx.userId)
        throw { message: "CLOSED", code: nkruntime.Codes.PERMISSION_DENIED } as nkruntime.Error;
    const no = function (error: string): AdminCall { return { error: error, admin: "", role: "", reason: "", data: {} }; };
    let raw: any;
    try { raw = JSON.parse(payload); } catch (e) { return no("BAD_INPUT"); }
    if (!raw || typeof raw !== "object" || !isAdminName(raw.admin) || (raw.data !== undefined && (raw.data === null || typeof raw.data !== "object")))
        return no("BAD_INPUT");
    const user = readOne(nk, "admin_users", raw.admin, SYSTEM);
    if (!user || user.value.disabled || !may(user.value.role, right))
        return no("NOT_ALLOWED");
    const reason = typeof raw.reason === "string" ? raw.reason.trim() : "";
    if (changes && (reason.length < 3 || reason.length > 200))
        return no("REASON_MISSING");
    return { error: "", admin: raw.admin, role: user.value.role, reason: reason, data: raw.data || {} };
}

function isAdminName(name: any): boolean {
    return typeof name === "string" && /^[a-z0-9_-]{2,20}$/.test(name);
}

// One line of the log. Keys sort by time. There is no RPC to change or delete one.
function logLine(nk: nkruntime.Nakama, call: { admin: string, reason: string }, action: string, target: string, before: any, after: any): nkruntime.StorageWriteRequest {
    const key = new Date().toISOString() + "-" + nk.uuidv4().substring(0, 8);
    return secret("admin_log", key, SYSTEM, { at: serverTime(), admin: call.admin, action: action, target: target, before: before, after: after, reason: call.reason });
}

const PLAYER_ROWS = "select u.id::text as id, u.username, coalesce(u.display_name, '') as name, extract(epoch from u.create_time)::bigint as created,"
    + " coalesce((c.value->>'level')::int, 1) as level, coalesce(extract(epoch from greatest(c.update_time, d.update_time))::bigint, 0) as seen,"
    + " coalesce(d.value->>'version', '') as version, coalesce(d.value->>'platform', '') as platform,"
    + " coalesce((c.value->>'coins')::bigint, 0) as coins, coalesce((c.value->>'crystals')::bigint, 0) as crystals, coalesce((c.value->>'raids')::bigint, 0) as raids,"
    + " coalesce((c.value->>'kills')::bigint, 0) as kills, coalesce((f.value->>'mutedUntil')::bigint, 0) as muted,"
    + " coalesce((f.value->>'bannedUntil')::bigint, 0) as banned, coalesce((f.value->>'tester')::bool, false) as tester"
    + " from users u"
    + " left join storage c on c.collection = 'card' and c.key = 'main' and c.user_id = u.id"
    + " left join storage d on d.collection = 'session' and d.key = 'device' and d.user_id = u.id"
    + " left join storage f on f.collection = 'flags' and f.key = 'main' and f.user_id = u.id"
    + " where u.id <> '" + SYSTEM + "'";

function showPlayer(nk: nkruntime.Nakama): (row: any) => any {
    return function (r) {
        return {
            userId: r.id, code: "#" + r.username, name: r.name, level: Number(r.level), created: Number(r.created), lastSeen: Number(r.seen), version: r.version,
            platform: r.platform, bannedUntil: Number(r.banned), mutedUntil: Number(r.muted), tester: !!r.tester,
            coins: Number(r.coins), crystals: Number(r.crystals), raids: Number(r.raids), kills: Number(r.kills), presence: presenceOf(nk, r.id)
        };
    };
}

// hello and every upload leave a trace in the database, presence only in memory: together they give the list.
function onlinePlayers(nk: nkruntime.Nakama): any[] {
    return nk.sqlQuery(PLAYER_ROWS + " and greatest(c.update_time, d.update_time) > now() - interval '24 hours' order by u.id limit 2000")
        .map(showPlayer(nk)).filter(function (p) { return p.presence !== null; });
}

function rpcAdminOverview(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    if (call.error)
        return failure(call.error);
    const n = nk.sqlQuery("select (select count(*) from users where id <> '" + SYSTEM + "') as players,"
        + " (select count(*) from users where id <> '" + SYSTEM + "' and create_time > now() - interval '24 hours') as fresh,"
        + " (select count(*) from storage where collection = 'session' and key = 'device' and update_time > now() - interval '24 hours') as active,"
        + " (select count(*) from storage where collection = 'session' and key = 'device' and update_time > now() - interval '7 days') as week,"
        + " pg_database_size(current_database()) as bytes")[0];
    const states: { [state: string]: number } = {};
    const maps: { [map: string]: number } = {};
    const online = onlinePlayers(nk);
    online.forEach(function (p) {
        const state = p.presence.state || "start";
        states[state] = (states[state] || 0) + 1;
        if (p.presence.map)
            maps[p.presence.map] = (maps[p.presence.map] || 0) + 1;
    });
    return success({
        online: online.length, states: states, maps: maps, players: Number(n.players), newToday: Number(n.fresh), activeToday: Number(n.active),
        activeWeek: Number(n.week), databaseBytes: Number(n.bytes), openReports: openReports(nk), openBugs: openBugs(nk), openSuspects: openSuspects(nk), banner: bannerOf(nk), days: lastDays(nk),
        refused: Number(nk.sqlQuery("select count(*) as n from storage where collection = 'save_refused' and update_time > now() - interval '7 days'")[0].n),
        latest: may(call.role, "log") ? logRows(nk, "", 6, 0) : [], service: serviceOf(nk)
    });
}

function rpcAdminLiveList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    return call.error ? failure(call.error) : success({ players: onlinePlayers(nk) });
}

const PLAYER_FILTERS: { [name: string]: string } = {
    all: "", banned: " and (f.value->>'bannedUntil')::bigint > extract(epoch from now())", muted: " and (f.value->>'mutedUntil')::bigint > extract(epoch from now())",
    tester: " and (f.value->>'tester')::bool", fresh: " and u.create_time > now() - interval '7 days'", away: " and greatest(c.update_time, d.update_time) < now() - interval '14 days'",
    refused: " and exists (select 1 from storage x where x.collection = 'save_refused' and x.user_id = u.id)", noted: " and exists (select 1 from storage x where x.collection = 'admin_note' and x.user_id = u.id and x.value->>'text' <> '')"
};
const PLAYER_ORDERS = ["seen", "level", "coins", "crystals", "raids", "kills", "created"];

// By code, account id or part of the name, with a filter and an order. Nothing given: who was here last.
function rpcAdminPlayerFind(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    if (call.error)
        return failure(call.error);
    const text = typeof call.data.text === "string" ? call.data.text.trim().substring(0, 64) : "";
    const page = isCount(call.data.page) ? Math.min(call.data.page, 1000) : 0;
    const code = text.replace(/^#/, "").toUpperCase();
    const filter = Object.prototype.hasOwnProperty.call(PLAYER_FILTERS, call.data.filter) ? PLAYER_FILTERS[call.data.filter] : "";
    const order = PLAYER_ORDERS.indexOf(call.data.order) >= 0 ? call.data.order : "seen";
    let where = "", args: any[] = [];
    if (isGuid(text)) {
        where = " and u.id = $1::uuid";
        args = [text];
    } else if (text !== "") {
        where = " and (u.username = $1 or u.display_name ilike $2)";
        args = [code, "%" + text.replace(/[\\%_]/g, "\\$&") + "%"];
    }
    const rows = nk.sqlQuery(PLAYER_ROWS + where + filter + " order by " + order + " desc, u.id limit 51 offset " + page * 50, args);
    return success({ players: rows.slice(0, 50).map(showPlayer(nk)), more: rows.length > 50 });
}

function rpcAdminPlayerGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    if (call.error)
        return failure(call.error);
    const id = call.data.userId;
    const rows = isGuid(id) ? nk.sqlQuery(PLAYER_ROWS + " and u.id = $1::uuid", [id]) : [];
    if (rows.length === 0)
        return failure("NOT_FOUND");
    const found = readOne(nk, "save", "main", id);
    const save = found ? found.value as StoredSave : null;
    // Read here and not in SQL: a save is a text from a phone, the database may refuse to look into it.
    const copies = (nk.storageList(id, "save_history", 100).objects || []).map(function (o) {
        const c = o.value as StoredSave;
        let inside: any = {};
        try { inside = JSON.parse(c.json); } catch (e) { /* shown as empty */ }
        return { key: o.key, rev: c.rev, savedAt: c.savedAt, clientVersion: c.clientVersion, size: c.json.length, totalXp: Number(inside.totalXp) || 0, coins: Number(inside.coins) || 0 };
    }).sort(function (a, b) { return b.savedAt - a.savedAt; });
    return success({
        player: showPlayer(nk)(rows[0]), flags: flagsFrom((readOne(nk, "flags", "main", id) || { value: null }).value),
        save: save ? { rev: save.rev, saveVersion: save.saveVersion, clientVersion: save.clientVersion, savedAt: save.savedAt, json: save.json } : null,
        copies: copies, letters: lettersOf(nk, id, Number(rows[0].created)), note: (readOne(nk, "admin_note", "main", id) || { value: null }).value, refused: refusedOf(nk, id), clan: clanState(nk, id).clan, deleteAt: deleteAtOf(nk, id),
        friends: friendsOf(nk, id), log: may(call.role, "log") ? logRows(nk, id, 50, 0) : []
    });
}

// The last upload the server did not take because it had lost so much progress.
function refusedOf(nk: nkruntime.Nakama, id: string): any {
    const found = readOne(nk, "save_refused", "last", id);
    return found ? { at: found.value.at, clientVersion: found.value.clientVersion, totalXp: progressOf(found.value.json) || 0 } : null;
}

// Puts an older copy back. The current save becomes a copy itself, so this can be undone the same way.
function rpcAdminSaveRestore(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "restore", true);
    if (call.error)
        return failure(call.error);
    const id = call.data.userId;
    if (!isGuid(id) || typeof call.data.copy !== "string")
        return failure("BAD_INPUT");
    const found = readOne(nk, "save", "main", id), copy = readOne(nk, "save_history", call.data.copy, id);
    if (!found || !copy)
        return failure("NOT_FOUND");
    if (inRaid(nk, id))
        return failure("IN_RAID");
    const current = found.value as StoredSave, old = copy.value as StoredSave;
    const refused = replaceSave(nk, call, id, found, old, "save_restore", { rev: current.rev, savedAt: current.savedAt }, { rev: current.rev + 1, copy: call.data.copy, savedAt: old.savedAt });
    return refused ? failure(refused) : success({ rev: current.rev + 1 });
}

function rpcAdminAccountFlag(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", true);
    if (call.error)
        return failure(call.error);
    const id = call.data.userId;
    if (!isGuid(id) || nk.usersGetId([id]).length === 0)
        return failure("NOT_FOUND");
    const before = flagsFrom((readOne(nk, "flags", "main", id) || { value: null }).value);
    const after = flagsFrom(before);
    if (call.data.banDays !== undefined) {
        const days = call.data.banDays;
        // 0 lifts the ban, -1 is forever
        if (!isCount(days) && days !== -1)
            return failure("BAD_INPUT");
        const long = days === -1 || days > 7 || before.bannedUntil > serverTime() + 7 * 86400;
        if (!may(call.role, long ? "banLong" : "ban"))
            return failure("NOT_ALLOWED");
        after.bannedUntil = days === 0 ? 0 : days === -1 || days > 3650 ? FOREVER : serverTime() + days * 86400;
        after.banText = days === 0 ? "" : String(call.data.text || "").trim().substring(0, 200);
    }
    if (call.data.muteHours !== undefined) {
        const hours = call.data.muteHours;
        if (!isCount(hours) && hours !== -1)
            return failure("BAD_INPUT");
        if (!may(call.role, "chat"))
            return failure("NOT_ALLOWED");
        after.mutedUntil = hours === 0 ? 0 : hours === -1 || hours > 87600 ? FOREVER : serverTime() + hours * 3600;
        after.muteText = hours === 0 ? "" : String(call.data.text || "").trim().substring(0, 200);
    }
    if (call.data.tester !== undefined) {
        if (!may(call.role, "tester"))
            return failure("NOT_ALLOWED");
        after.tester = call.data.tester === true;
    }
    nk.storageWrite([secret("flags", "main", id, after), logLine(nk, call, "account_flag", id, before, after)]);
    return success(after);
}

function rpcAdminAccountLogout(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "logout", true);
    if (call.error)
        return failure(call.error);
    const id = call.data.userId;
    if (!isGuid(id) || nk.usersGetId([id]).length === 0)
        return failure("NOT_FOUND");
    nk.storageWrite([secret("session", "device", id, { id: "", since: serverTime() }), logLine(nk, call, "account_logout", id, null, null)]);
    return success({});
}

function rpcAdminService(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "service", true);
    if (call.error)
        return failure(call.error);
    const next = cleanService(call.data);
    if (next === null)
        return failure("BAD_INPUT");
    nk.storageWrite([secret("service", "main", SYSTEM, next), logLine(nk, call, "service", "", serviceOf(nk), next)]);
    nk.localcachePut("service", JSON.stringify(next), 30);
    return success(next);
}

function logRows(nk: nkruntime.Nakama, target: string, limit: number, page: number): any[] {
    const rows = nk.sqlQuery("select value::text as line from storage where collection = 'admin_log' and user_id = '" + SYSTEM + "'"
        + (target ? " and value->>'target' = $1" : "") + " order by key desc limit " + limit + " offset " + page * limit, target ? [target] : []);
    return rows.map(function (r) { return JSON.parse(r.line); });
}

function rpcAdminLog(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "log", false);
    if (call.error)
        return failure(call.error);
    return success({ lines: logRows(nk, "", 100, isCount(call.data.page) ? Math.min(call.data.page, 10000) : 0) });
}

// Sign-in data of one admin, for the portal's server, which checks password and code. Never goes to a browser.
function rpcAdminUserGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    if (ctx.userId)
        throw { message: "CLOSED", code: nkruntime.Codes.PERMISSION_DENIED } as nkruntime.Error;
    const name = JSON.parse(payload).name;
    const found = isAdminName(name) ? readOne(nk, "admin_users", name, SYSTEM) : null;
    return found && !found.value.disabled ? success(found.value) : failure("NOT_FOUND");
}

// Creates or replaces an admin. Called from the server's command line only (admin/create-admin.ts), so whoever can do this has the server anyway.
function rpcAdminUserSet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    if (ctx.userId)
        throw { message: "CLOSED", code: nkruntime.Codes.PERMISSION_DENIED } as nkruntime.Error;
    const u = JSON.parse(payload);
    if (!isAdminName(u.name) || !Object.prototype.hasOwnProperty.call(ROLES, u.role) || typeof u.salt !== "string" || typeof u.hash !== "string" || typeof u.totp !== "string")
        return failure("BAD_INPUT");
    const old = readOne(nk, "admin_users", u.name, SYSTEM);
    nk.storageWrite([
        secret("admin_users", u.name, SYSTEM, { role: u.role, salt: u.salt, hash: u.hash, totp: u.totp, disabled: u.disabled === true }),
        logLine(nk, { admin: "server", reason: "command line" }, "admin_user", u.name, old ? { role: old.value.role, disabled: old.value.disabled } : null, { role: u.role, disabled: u.disabled === true })
    ]);
    return success({});
}
