// Plan 4, part A: a save that suddenly holds far more than anybody can earn is marked for the admins. It is never refused and nobody is
// ever banned by this: the phone may have been offline for long, and a wrong ban is worse than a cheater in a game without PvP.

// More than this between two uploads (usually 10 seconds to one raid apart). The biggest honest gains: one crystal pack 12,500,
// a quest 2,000 XP and several can be handed in at once. To be set from real data later; crystals once the server checks purchases.
const JUMPS: { [what: string]: number } = { coins: 50000, crystals: 13000, totalXp: 10000 };
const KEEP_JUMPS = 20;

interface Jump {
    at: number;
    what: string;
    from: number;
    to: number;
    // of these, the gifts in our letters account for
    gifts: number;
    seconds: number;
}

// What the letters claimed since the last upload held.
function giftsBetween(nk: nkruntime.Nakama, before: any, after: any): { [kind: string]: number } {
    const old = mailStates(before), now = mailStates(after), sum: { [kind: string]: number } = { COINS: 0, CRYSTALS: 0 };
    const fresh = Object.keys(now).filter(function (id) { return now[id] === "c" && old[id] !== "c"; });
    if (fresh.length > 0)
        nk.storageRead(fresh.map(function (id) { return { collection: "mail", key: id, userId: SYSTEM }; })).forEach(function (o) {
            (o.value.attachments || []).forEach(function (a: any) { if (sum[a.kind] !== undefined) sum[a.kind] += a.count; });
        });
    return sum;
}

function jumpsOf(before: any, after: any, gifts: { [kind: string]: number }, at: number, seconds: number): Jump[] {
    const found: Jump[] = [], n = function (x: any): number { return typeof x === "number" && isFinite(x) ? Math.floor(x) : 0; };
    Object.keys(JUMPS).forEach(function (what) {
        const from = n(before[what]), to = n(after[what]), given = what === "coins" ? gifts.COINS : what === "crystals" ? gifts.CRYSTALS : 0;
        if (to - from - given > JUMPS[what])
            found.push({ at: at, what: what, from: from, to: to, gifts: given, seconds: seconds });
    });
    return found;
}

// The mark to write together with the save, or null.
function suspectOf(nk: nkruntime.Nakama, user: string, current: StoredSave, json: string, now: number): nkruntime.StorageWriteRequest | null {
    const before = JSON.parse(current.json), after = JSON.parse(json), none = { COINS: 0, CRYSTALS: 0 }, seconds = now - current.savedAt;
    // letters are only read when there is something to explain
    if (jumpsOf(before, after, none, now, seconds).length === 0)
        return null;
    const jumps = jumpsOf(before, after, giftsBetween(nk, before, after), now, seconds);
    if (jumps.length === 0)
        return null;
    const known = readOne(nk, "suspect", "main", user);
    return secret("suspect", "main", user, { state: "open", last: now, jumps: (known ? known.value.jumps.slice() : []).concat(jumps).slice(-KEEP_JUMPS) });
}

function openSuspects(nk: nkruntime.Nakama): number {
    return Number(nk.sqlQuery("select count(*) as n from storage where collection = 'suspect' and value->>'state' = 'open'")[0].n);
}

function rpcAdminSuspectList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "ban", false);
    if (call.error)
        return failure(call.error);
    const rows = nk.sqlQuery("select s.value::text as mark, u.id::text as user_id, u.username as code, coalesce(u.display_name, '') as name from storage s join users u on u.id = s.user_id"
        + " where s.collection = 'suspect' and s.value->>'state' = $1 order by (s.value->>'last')::bigint desc limit 100", [call.data.closed === true ? "ok" : "open"]);
    return success({ players: rows.map(function (r) { const p = JSON.parse(r.mark); p.userId = r.user_id; p.code = "#" + r.code; p.name = r.name; return p; }) });
}

// Looked at. The next jump opens it again.
function rpcAdminSuspectClose(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "ban", true);
    if (call.error)
        return failure(call.error);
    const id = call.data.userId, found = isGuid(id) ? readOne(nk, "suspect", "main", id) : null;
    if (!found)
        return failure("NOT_FOUND");
    if (found.value.state !== "open")
        return success({});
    const mark = found.value;
    mark.state = "ok";
    mark.closedAt = serverTime();
    mark.closedBy = call.admin;
    nk.storageWrite([secret("suspect", "main", id, mark, found.version), logLine(nk, call, "suspect_ok", id, null, null)]);
    return success({});
}
