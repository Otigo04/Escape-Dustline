// Clan chat and global chat. The messages lie in Nakama's own table, so its sockets can take over later. Until then the game asks every
// few seconds. Every message passes the same checks, in the order of chatRefusal.

const CHAT_RULES = 1;
const GLOBAL_LEVEL = 5;
const CHAT_PAUSE = 3;
const REPEAT_SECONDS = 60;
const HIDE_REPORTS = 3;
const NOBODY_ID = "00000000-0000-0000-0000-000000000000";
// worst first
const REPORT_REASONS = ["threat", "sexual", "hate", "insult", "contact", "cheating", "spam", "other"];

// Where the messages of a channel lie in the table.
interface Channel { name: string; mode: number; subject: string; label: string; }

function clanChannel(clan: string): Channel {
    return { name: "clan", mode: 3, subject: clan, label: "" };
}

// The channel by its name in the game: "clan", or "en", "de", "tr" for the global ones. Or the code why not.
// The clan chat is on unless switched off, the global one is off unless switched on (portal, features clan_chat and global_chat).
function channelOf(nk: nkruntime.Nakama, call: Call): Channel | string {
    const name = call.data.channel, features = serviceOf(nk).features;
    const on = function (feature: string, standard: string): boolean {
        const s = features[feature] || standard;
        return s === "on" || (s === "tester" && call.flags.tester);
    };
    if (name === "clan") {
        if (!on("clan_chat", "on"))
            return "CHAT_OFF";
        const mine = membershipOf(nk, call.user);
        return mine ? clanChannel(mine.group.id) : "NOT_FOUND";
    }
    if (LANGUAGES.indexOf(name) < 0)
        return "BAD_INPUT";
    return on("global_chat", "off") ? { name: name, mode: 2, subject: NOBODY_ID, label: "global-" + name } : "CHAT_OFF";
}

// Code 0: Nakama writes empty messages of its own into the channel when somebody joins or is promoted.
const MESSAGE_ROWS = "select id::text as id, sender_id::text as sender, username, content::text as content, stream_mode as mode, stream_subject::text as subject, stream_label as label,"
    + " (extract(epoch from create_time) * 1000000)::bigint as created, (extract(epoch from update_time) * 1000000)::bigint as updated from message where code = 0 and ";
const IN_CHANNEL = "stream_mode = $1 and stream_subject = $2::uuid and stream_descriptor = '" + NOBODY_ID + "' and stream_label = $3";

function showMessage(r: any): any {
    const c = JSON.parse(r.content);
    return {
        id: r.id, at: Math.floor(Number(r.created) / 1000000), created: Number(r.created), updated: Number(r.updated), userId: r.sender, code: "#" + r.username, name: c.name || "", level: c.level || 1,
        kind: c.kind || "text", text: c.gone || c.hidden ? "" : c.text || "", by: c.by || "", hidden: c.hidden === true, gone: c.gone === true
    };
}

// The newest 100, oldest first. Everybody in a channel asks for the same, so they are read once a second at most.
function recentMessages(nk: nkruntime.Nakama, ch: Channel): any[] {
    const key = "chat/" + ch.subject + ch.label;
    const cached = nk.localcacheGet(key, "");
    if (cached)
        return JSON.parse(cached);
    const list = nk.sqlQuery(MESSAGE_ROWS + IN_CHANNEL + " order by create_time desc, id desc limit 100", [ch.mode, ch.subject, ch.label]).map(showMessage).reverse();
    nk.localcachePut(key, JSON.stringify(list), 1);
    return list;
}

function forgetRecent(nk: nkruntime.Nakama, subject: string, label: string): void {
    nk.localcachePut("chat/" + subject + label, "", 1);
}

function put(nk: nkruntime.Nakama, ch: Channel, sender: string, content: any): string {
    const user = nk.usersGetId([sender])[0];
    const id = nk.channelIdBuild(undefined, ch.mode === 3 ? ch.subject : ch.label, ch.mode === 3 ? nkruntime.ChanType.Group : nkruntime.ChanType.Room);
    content.name = user.displayName || "";
    content.level = levelOf(nk, sender);
    const sent = nk.channelMessageSend(id, content, sender, user.username, true);
    forgetRecent(nk, ch.subject, ch.label);
    return sent.messageId as string;
}

// What happened in the clan: joined, left, kicked, role_leader, role_co, role_member. The game writes the sentence in its own language.
function noteInChat(nk: nkruntime.Nakama, clan: string, kind: string, who: string, by: string): void {
    const other = by ? nk.usersGetId([by])[0] : null;
    put(nk, clanChannel(clan), who, { kind: kind, by: other ? other.displayName || "#" + other.username : "" });
}

function rulesAccepted(nk: nkruntime.Nakama, user: string): boolean {
    const found = readOne(nk, "chat", "main", user);
    return found !== null && found.value.rules >= CHAT_RULES;
}

// Characters nobody sees are only good for getting past the filter.
function cleanMessage(text: any): string {
    return typeof text === "string" ? text.replace(/[\u00ad\u200b-\u200f\u2028-\u202e\u2060-\u206f\ufeff]/g, "").replace(/[\u0000-\u001f\u007f-\u009f\s]+/g, " ").trim() : "";
}

function chatRefusal(nk: nkruntime.Nakama, call: Call, ch: Channel, text: string): string {
    if (text === "" || text.length > 200)
        return "BAD_INPUT";
    if (!rulesAccepted(nk, call.user))
        return "RULES";
    if (call.flags.mutedUntil > serverTime())
        return "MUTED";
    if (ch.mode === 2 && levelOf(nk, call.user) < GLOBAL_LEVEL)
        return "LEVEL";
    const last = JSON.parse(nk.localcacheGet("chatlast/" + call.user, "{\"at\":0,\"text\":\"\"}"));
    if (Date.now() - last.at < CHAT_PAUSE * 1000)
        return "SLOW";
    if (last.text === text.toLowerCase() && Date.now() - last.at < REPEAT_SECONDS * 1000)
        return "REPEAT";
    if (hasContact(text))
        return "LINK";
    return hasBadWord(text, false) ? "WORDS" : "";
}

// Messages that are new or changed since "after" (the cursor of the answer before), or the 50 before "before". A message can come twice:
// the game goes by id. Whom the player has blocked is left out.
function chatAnswer(nk: nkruntime.Nakama, call: Call, ch: Channel): string {
    const after = Number(call.data.after) || 0, before = Number(call.data.before) || 0;
    let list: any[];
    if (before > 0)
        list = nk.sqlQuery(MESSAGE_ROWS + IN_CHANNEL + " and create_time < to_timestamp($4::float8 / 1000000) order by create_time desc, id desc limit 50", [ch.mode, ch.subject, ch.label, before])
            .map(showMessage).reverse();
    else {
        list = recentMessages(nk, ch);
        // two seconds back: a message can become visible a moment after a younger one
        list = after > 0 ? list.filter(function (m) { return m.updated > after - 2000000; }) : list.slice(-50);
    }
    const cursor = list.reduce(function (max, m) { return Math.max(max, m.updated); }, after);
    const blocked = nk.sqlQuery("select destination_id::text as id from user_edge where source_id = $1::uuid and state = 3", [call.user]).map(function (r) { return r.id; });
    return success({
        messages: list.filter(function (m) { return blocked.indexOf(m.userId) < 0; }), cursor: cursor, rules: rulesAccepted(nk, call.user),
        mutedUntil: call.flags.mutedUntil > serverTime() ? call.flags.mutedUntil : 0, muteText: call.flags.mutedUntil > serverTime() ? call.flags.muteText : ""
    });
}

function rpcChatList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const ch = channelOf(nk, call);
    return typeof ch === "string" ? failure(ch) : chatAnswer(nk, call, ch);
}

// Answers like chat_list, so the own message is there at once.
function rpcChatSend(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const ch = channelOf(nk, call);
    if (typeof ch === "string")
        return failure(ch);
    const key = "op/" + call.user + "/" + call.opId;
    if (call.opId === "" || !nk.localcacheGet(key, "")) {
        const text = cleanMessage(call.data.text);
        const refused = chatRefusal(nk, call, ch, text);
        if (refused !== "")
            return failure(refused);
        nk.localcachePut("chatlast/" + call.user, JSON.stringify({ at: Date.now(), text: text.toLowerCase() }), REPEAT_SECONDS);
        put(nk, ch, call.user, { kind: "text", text: text });
        if (call.opId !== "")
            nk.localcachePut(key, "done", 600);
    }
    return chatAnswer(nk, call, ch);
}

function rpcChatRules(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    if (call.data.accept !== true)
        return failure("BAD_INPUT");
    nk.storageWrite([secret("chat", "main", call.user, { rules: CHAT_RULES, at: serverTime() })]);
    return success({});
}

function changeMessage(nk: nkruntime.Nakama, id: string, change: any): void {
    const rows = nk.sqlQuery("update message set content = content || $2::jsonb, update_time = now() where id = $1::uuid returning stream_subject::text as subject, stream_label as label", [id, JSON.stringify(change)]);
    rows.forEach(function (r) { forgetRecent(nk, r.subject, r.label); });
}

// What is reported: who is behind it and what it looked like at that moment. Null if there is no such thing for this player.
function reported(nk: nkruntime.Nakama, call: Call): any {
    const kind = call.data.kind, id = call.data.id;
    if (!isGuid(id))
        return null;
    if (kind === "player") {
        const other = otherOf(nk, id);
        return other && other.userId !== SYSTEM ? { offender: other.userId, text: other.displayName || "", code: "#" + other.username, clan: "", context: [] } : null;
    }
    if (kind === "clan") {
        const clan = clanById(nk, id);
        return clan ? { offender: clan.creatorId, text: clan.name + " [" + clan.metadata.tag + "]\n" + (clan.description || ""), code: "", clan: clan.id, context: [] } : null;
    }
    const row = kind === "message" ? nk.sqlQuery(MESSAGE_ROWS + "id = $1::uuid", [id])[0] : null;
    if (!row)
        return null;
    const mine = membershipOf(nk, call.user), mode = Number(row.mode);
    // only what the player can read
    if (mode === 3 ? !mine || mine.group.id !== row.subject : mode !== 2)
        return null;
    const message = showMessage(row);
    if (message.kind !== "text" || message.gone)
        return null;
    const near = function (sign: string, order: string): any[] {
        return nk.sqlQuery(MESSAGE_ROWS + IN_CHANNEL + " and create_time " + sign + " to_timestamp($4::float8 / 1000000) and id <> $5::uuid order by create_time " + order + " limit 10",
            [mode, row.subject, row.label, message.created, id]).map(showMessage).map(function (m) { return { at: m.at, name: m.name, code: m.code, kind: m.kind, text: m.text }; });
    };
    return { offender: message.userId, text: JSON.parse(row.content).text, code: message.code, clan: mode === 3 ? row.subject : "", context: near("<=", "desc").reverse().concat([{ at: message.at, name: message.name, code: message.code, kind: "reported", text: JSON.parse(row.content).text }], near(">", "asc")) };
}

function rpcReport(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const reason = call.data.reason;
    if (REPORT_REASONS.indexOf(reason) < 0)
        return failure("BAD_INPUT");
    const note = freeText(call.data.note, 300);
    limit(nk, "report/" + call.user, 10);
    const what = reported(nk, call);
    if (what === null)
        return failure("NOT_FOUND");
    if (what.offender === call.user)
        return failure("SELF");
    const key = call.data.kind + "-" + call.data.id, now = serverTime();
    for (let i = 0; i < 3; i++) {
        const found = readOne(nk, "report", key, SYSTEM);
        let report: any = found ? found.value : null;
        // Checked once, a message stays checked. A name can be changed and is worth another look a day later.
        if (report && report.state !== "open") {
            if (call.data.kind === "message" || report.closedAt > now - 86400)
                return success({});
            report = null;
        }
        if (!report)
            report = { key: key, kind: call.data.kind, id: call.data.id, offender: what.offender, code: what.code, clan: what.clan, text: what.text, context: what.context, first: now, state: "open", reports: [] };
        // the very same once more: Nakama refuses to write a value that changes nothing
        if (report.reports.some(function (r: any) { return r.user === call.user && r.reason === reason && r.note === note; }))
            return success({});
        // Again by the same player: counts once, with what was said last. Built anew, because what filter() makes of a list that comes
        // from the storage does not keep a push().
        const others: any[] = [];
        report.reports.forEach(function (r: any) { if (r.user !== call.user && others.length < 49) others.push(r); });
        report.reports = others.concat({ user: call.user, reason: reason, note: note, at: now });
        report.last = now;
        report.rank = Math.min.apply(null, report.reports.map(function (r: any) { return REPORT_REASONS.indexOf(r.reason); }));
        try {
            nk.storageWrite([secret("report", key, SYSTEM, report, found ? found.version : "*")]);
        } catch (e) {
            // somebody else reported the same in this moment
            continue;
        }
        if (call.data.kind === "message" && report.reports.length === HIDE_REPORTS)
            changeMessage(nk, call.data.id, { hidden: true });
        return success({});
    }
    return failure("BUSY");
}
