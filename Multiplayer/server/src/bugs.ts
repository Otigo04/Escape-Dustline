// Bug reports from the game: what the player wrote, the facts the game gathered, and the picture. They belong to the account that sent them,
// so they go with it when it is deleted. The picture lies on its own, lists stay small that way.

const BUG_STATES = ["open", "doing", "done", "none"];
const BUGS_PER_DAY = 20;
const MAX_BUG_TEXT = 40000;
// base64, so about 600 KB of JPEG
const MAX_PICTURE = 800000;
const PICTURE_DAYS = 90;

// What a player typed. It is only ever shown as text, so nothing has to be refused, just control characters go.
function freeText(x: any, max: number): string {
    return typeof x === "string" ? x.replace(/[\u0000-\u0009\u000b-\u001f\u007f]/g, " ").trim().substring(0, max) : "";
}

function rpcBugReport(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const d = call.data, now = serverTime(), picture = d.picture || "";
    if (!isGuid(d.id) || typeof d.text !== "string" || d.text.length > MAX_BUG_TEXT || typeof picture !== "string" || (picture !== "" && picture.substring(0, 4) !== "/9j/"))
        return failure("BAD_INPUT");
    if (picture.length > MAX_PICTURE)
        return failure("TOO_BIG");
    // sent again because the answer got lost
    if (readOne(nk, "bug", d.id, call.user))
        return success({});
    const today = nk.sqlQuery("select count(*) as n from storage where collection = 'bug' and user_id = $1::uuid and create_time > now() - interval '24 hours'", [call.user])[0];
    if (Number(today.n) >= BUGS_PER_DAY)
        return failure("LIMIT");
    const device = readOne(nk, "session", "device", call.user);
    const writes = [secret("bug", d.id, call.user, {
        id: d.id, note: freeText(d.note, 1000), text: d.text, map: freeText(d.map, 60), crash: d.crash === true, picture: picture !== "", version: call.clientVersion,
        platform: (device && device.value.platform) || "", madeAt: isCount(d.at) && d.at < now ? d.at : now, at: now, state: "open", answer: "", by: ""
    })];
    if (picture !== "")
        writes.push(secret("bug_picture", d.id, call.user, { jpg: picture }));
    nk.storageWrite(writes);
    return success({});
}

function openBugs(nk: nkruntime.Nakama): number {
    return Number(nk.sqlQuery("select count(*) as n from storage where collection = 'bug' and value->>'state' = 'open'")[0].n);
}

// state: open, doing, done, none (no bug). crash: only crashes, or only what players wrote.
function rpcAdminBugList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "bugs", false);
    if (call.error)
        return failure(call.error);
    const d = call.data, state = BUG_STATES.indexOf(d.state) >= 0 ? d.state : "open", page = isCount(d.page) ? Math.min(d.page, 1000) : 0;
    const rows = nk.sqlQuery("select (b.value - 'text')::text as bug, u.id::text as user_id, u.username as code, coalesce(u.display_name, '') as name from storage b join users u on u.id = b.user_id"
        + " where b.collection = 'bug' and b.value->>'state' = $1 and (b.value->>'crash')::bool = $2 order by (b.value->>'at')::bigint desc, b.key limit 51 offset " + page * 50, [state, d.crash === true]);
    const counts: { [key: string]: number } = {};
    nk.sqlQuery("select value->>'state' as state, value->>'crash' as crash, count(*) as n from storage where collection = 'bug' group by 1, 2").forEach(function (r) { counts[(r.crash === "true" ? "crash_" : "bug_") + r.state] = Number(r.n); });
    return success({
        counts: counts, more: rows.length > 50,
        bugs: rows.slice(0, 50).map(function (r) { const bug = JSON.parse(r.bug); bug.userId = r.user_id; bug.code = "#" + r.code; bug.name = r.name; return bug; })
    });
}

function bugOf(nk: nkruntime.Nakama, d: any): nkruntime.StorageObject | null {
    return isGuid(d.id) && isGuid(d.userId) ? readOne(nk, "bug", d.id, d.userId) : null;
}

function rpcAdminBugGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "bugs", false);
    if (call.error)
        return failure(call.error);
    const found = bugOf(nk, call.data);
    return found ? success({ text: found.value.text }) : failure("NOT_FOUND");
}

// For the portal's server only, which hands it to the browser as a picture.
function rpcAdminBugPicture(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "bugs", false);
    if (call.error)
        return failure(call.error);
    const d = call.data, found = isGuid(d.id) && isGuid(d.userId) ? readOne(nk, "bug_picture", d.id, d.userId) : null;
    return found ? success({ jpg: found.value.jpg }) : failure("NOT_FOUND");
}

function rpcAdminBugSet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "bugs", false);
    if (call.error)
        return failure(call.error);
    const d = call.data, found = bugOf(nk, d);
    if (!found)
        return failure("NOT_FOUND");
    if (BUG_STATES.indexOf(d.state) < 0)
        return failure("BAD_INPUT");
    const bug = found.value, before = bug.state, answer = d.answer === undefined ? bug.answer : freeText(d.answer, 1000);
    // Nakama refuses to write a value that changes nothing
    if (before === d.state && bug.answer === answer)
        return success({});
    bug.state = d.state;
    bug.by = call.admin;
    if (before !== d.state)
        bug.closedAt = d.state === "done" || d.state === "none" ? serverTime() : 0;
    bug.answer = answer;
    nk.storageWrite([secret("bug", d.id, d.userId, bug, found.version), logLine(nk, { admin: call.admin, reason: bug.answer }, "bug_state", d.userId, { state: before }, { state: d.state })]);
    return success({});
}

// Pictures are by far the biggest thing in the database. The text stays, the picture goes 30 days after the bug was closed, or after 90 days.
function dropOldPictures(nk: nkruntime.Nakama): void {
    const old = "select b.key, b.user_id from storage b where b.collection = 'bug' and (b.value->>'picture')::bool and (b.create_time < now() - interval '" + PICTURE_DAYS + " days'"
        + " or (b.value->>'closedAt')::bigint between 1 and extract(epoch from now() - interval '30 days')::bigint)";
    nk.sqlExec("delete from storage p using (" + old + ") o where p.collection = 'bug_picture' and p.key = o.key and p.user_id = o.user_id", []);
    nk.sqlExec("update storage b set value = jsonb_set(b.value, '{picture}', 'false') where b.collection = 'bug' and (b.value->>'picture')::bool"
        + " and not exists (select 1 from storage p where p.collection = 'bug_picture' and p.key = b.key and p.user_id = b.user_id)", []);
}
