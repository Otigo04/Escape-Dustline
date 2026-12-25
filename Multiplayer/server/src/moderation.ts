// The portal's side of chat and clans: open reports, muting, names, clans.

function openReports(nk: nkruntime.Nakama): number {
    return Number(nk.sqlQuery("select count(*) as n from storage where collection = 'report' and user_id = '" + SYSTEM + "' and value->>'state' = 'open'")[0].n);
}

function rpcAdminReportList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "chat", false);
    if (call.error)
        return failure(call.error);
    const closed = call.data.closed === true;
    const rows = nk.sqlQuery("select r.value::text as report, coalesce(u.display_name, '') as name, coalesce(u.username, '') as code, coalesce((f.value->>'mutedUntil')::bigint, 0) as muted"
        + " from storage r left join users u on u.id = (r.value->>'offender')::uuid left join storage f on f.collection = 'flags' and f.key = 'main' and f.user_id = u.id"
        + " where r.collection = 'report' and r.user_id = '" + SYSTEM + "' and r.value->>'state' " + (closed ? "<>" : "=") + " 'open'"
        + " order by " + (closed ? "(r.value->>'closedAt')::bigint desc" : "(r.value->>'rank')::int, (r.value->>'last')::bigint desc") + " limit 100", []);
    const all = rows.map(function (r) { return JSON.parse(r.report); }), names: { [id: string]: any } = {}, ids: string[] = [];
    all.forEach(function (report) { report.reports.forEach(function (x: any) { if (x.user && ids.indexOf(x.user) < 0) ids.push(x.user); }); });
    if (ids.length)
        nk.usersGetId(ids).forEach(function (u) { names[u.userId] = u; });
    return success({
        reports: rows.map(function (r, i) {
            const report = all[i];
            report.reports.forEach(function (x: any) { const u = names[x.user]; x.name = u ? u.displayName || "" : ""; x.code = u ? "#" + u.username : ""; });
            report.offenderName = r.name;
            report.offenderCode = r.code ? "#" + r.code : "";
            report.mutedUntil = Number(r.muted);
            return report;
        })
    });
}

// "ok": nothing wrong, a hidden message comes back. "remove": the message goes, the name of the player or the text of the clan is reset.
function rpcAdminReportClose(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "chat", true);
    if (call.error)
        return failure(call.error);
    const d = call.data;
    if (d.action !== "ok" && d.action !== "remove")
        return failure("BAD_INPUT");
    const found = typeof d.key === "string" && d.key.length < 60 ? readOne(nk, "report", d.key, SYSTEM) : null;
    if (!found)
        return failure("NOT_FOUND");
    const report = found.value;
    if (report.kind === "message")
        changeMessage(nk, report.id, d.action === "ok" ? { hidden: false } : { hidden: false, gone: true, text: "" });
    else if (d.action === "remove" && report.kind === "player")
        resetName(nk, report.id);
    else if (d.action === "remove") {
        const clan = clanById(nk, report.id);
        if (clan)
            nk.groupUpdate(clan.id, null, null, null, null, " ", null, null, null, null);
    }
    report.state = d.action;
    report.closedAt = serverTime();
    report.closedBy = call.admin;
    nk.storageWrite([secret("report", d.key, SYSTEM, report, found.version), logLine(nk, call, "report_" + d.action, report.kind === "clan" ? report.id : report.offender, null, { kind: report.kind, text: report.text })]);
    return success({});
}

// The player gets a name that says nothing, and may choose a new one. Old messages show it as well.
function resetName(nk: nkruntime.Nakama, user: string): string {
    const name = "Survivor " + (1000 + Math.floor(Math.random() * 9000));
    nk.accountUpdateId(user, null, name);
    nk.sqlQuery("update message set content = jsonb_set(content, '{name}', to_jsonb($2::text)), update_time = now() where sender_id = $1::uuid and code = 0"
        + " returning stream_subject::text as subject, stream_label as label", [user, name]).forEach(function (r) { forgetRecent(nk, r.subject, r.label); });
    return name;
}

function rpcAdminAccountName(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "chat", true);
    if (call.error)
        return failure(call.error);
    const user = otherOf(nk, call.data.userId);
    if (user === null || user.userId === SYSTEM)
        return failure("NOT_FOUND");
    const name = resetName(nk, user.userId);
    nk.storageWrite([logLine(nk, call, "account_name", user.userId, { name: user.displayName || "" }, { name: name })]);
    return success({ name: name });
}

function rpcAdminClanFind(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    if (call.error)
        return failure(call.error);
    const text = typeof call.data.text === "string" ? call.data.text.trim().substring(0, 40) : "";
    const rows = nk.sqlQuery(CLAN_ROWS + "name ilike $1 or metadata->>'tag' = $2 or id::text = $3 order by edge_count desc, name limit 50",
        ["%" + text.replace(/[\\%_]/g, "\\$&") + "%", text.replace(/^#/, "").toUpperCase(), text.toLowerCase()]);
    return success({ clans: rows.map(clanFromRow) });
}

function rpcAdminClanGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    if (call.error)
        return failure(call.error);
    const clan = clanById(nk, call.data.id);
    if (clan === null)
        return failure("NOT_FOUND");
    return success({ clan: showClan(clan), created: clan.createTime, members: membersOf(nk, clan.id, true), log: may(call.role, "log") ? logRows(nk, clan.id, 50, 0) : [] });
}

// One of: name (a new one), leader (account id of a member), clear (empties the description), dissolve.
function rpcAdminClanSet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "clan", true);
    if (call.error)
        return failure(call.error);
    const d = call.data, clan = clanById(nk, d.id);
    if (clan === null)
        return failure("NOT_FOUND");
    let done: any = null;
    if (d.dissolve === true) {
        dissolve(nk, clan);
        done = { dissolved: true };
    } else if (d.leader !== undefined) {
        const members = membersOf(nk, clan.id, true);
        const next = members.filter(function (m) { return m.userId === d.leader; })[0], old = members.filter(function (m) { return m.role === "leader"; })[0];
        if (!next)
            return failure("NOT_FOUND");
        if (next !== old) {
            setRole(nk, clan.id, next.userId, ROLE_NAMES.indexOf(next.role), LEADER);
            if (old)
                setRole(nk, clan.id, old.userId, LEADER, CO_LEADER);
            noteInChat(nk, clan.id, "role_leader", next.userId, "");
        }
        done = { leader: next.code };
    } else if (d.name !== undefined) {
        const name = cleanName(d.name, 20);
        if (name === null)
            return failure("BAD_INPUT");
        const from = reservations(clan.name, "")[0], to = reservations(name, "")[0];
        if (from.key !== to.key)
            try {
                nk.storageWrite([secret(to.collection, to.key, SYSTEM, { at: serverTime() }, "*")]);
            } catch (e) {
                if (readOne(nk, to.collection, to.key, SYSTEM))
                    return failure("NAME_TAKEN");
                throw e;
            }
        nk.groupUpdate(clan.id, null, name, null, null, null, null, null, null, null);
        if (from.key !== to.key)
            nk.storageDelete([{ collection: from.collection, key: from.key, userId: SYSTEM }]);
        done = { name: name };
    } else if (d.clear === true) {
        nk.groupUpdate(clan.id, null, null, null, null, " ", null, null, null, null);
        done = { description: "" };
    } else
        return failure("BAD_INPUT");
    nk.storageWrite([logLine(nk, call, "clan_set", clan.id, { name: clan.name, tag: clan.metadata.tag, description: clan.description }, done)]);
    return success({});
}
