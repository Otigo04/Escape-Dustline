// Letters from the admins to the players. The game keeps the books: which letters arrived, were read and claimed is part of the save.
// So nothing is copied per player, and a restored save gets back exactly the gifts it has lost.

interface Reward { kind: string; id: string; count: number; }

interface Letter {
    id: string;
    from: string;
    subject: string;
    body: string;
    announcement: boolean;
    attachments: Reward[];
    // account ids, or null for everybody
    to: string[] | null;
    // also for accounts made after sending
    newAccounts: boolean;
    sentUtc: number;
    startsUtc: number;
    expiresUtc: number;
    recalled: boolean;
    by: string;
}

// Highest amount in one letter: to chosen players, to everybody.
const GIFT_LIMITS: { [kind: string]: number[] } = { COINS: [500000, 50000], CRYSTALS: [5000, 500], ITEM: [1000, 100], CRATE: [20, 3], COSMETIC: [6, 1], CASE: [3, 1], PERK: [6, 1], WEAPON_SKIN: [2, 1] };
const CANCEL_SECONDS = 300;

function isMailId(id: any): boolean {
    return typeof id === "string" && /^srv-[0-9a-f]{12}$/.test(id);
}

function textOf(x: any, min: number, max: number): string | null {
    const text = typeof x === "string" ? x.trim() : "";
    return text.length >= min && text.length <= max && !/[<>\u0000-\u0009\u000b-\u001f]/.test(text) ? text : null;
}

// The checked gifts, or the code of what is wrong with them.
function cleanGifts(list: any, all: boolean): Reward[] | string {
    if (!Array.isArray(list) || list.length > 6)
        return "BAD_INPUT";
    const gifts: Reward[] = [];
    for (let i = 0; i < list.length; i++) {
        const g = list[i] || {};
        if (!Object.prototype.hasOwnProperty.call(GIFT_LIMITS, g.kind) || !isCount(g.count) || g.count < 1)
            return "BAD_INPUT";
        if (GOODS[g.kind] && !(typeof g.id === "string" && Object.prototype.hasOwnProperty.call(GOODS[g.kind], g.id)))
            return "BAD_ID";
        // together, so the limit cannot be passed with several entries
        const sum = gifts.filter(function (x) { return x.kind === g.kind; }).reduce(function (n, x) { return n + x.count; }, g.count);
        if (sum > GIFT_LIMITS[g.kind][all ? 1 : 0])
            return "LIMIT";
        gifts.push({ kind: g.kind, id: GOODS[g.kind] ? g.id : "", count: g.count });
    }
    return gifts;
}

// All letters that are still on their way, for everybody the same, so they are read once for all.
function lettersUnderWay(nk: nkruntime.Nakama): Letter[] {
    const cached = nk.localcacheGet("mail", "");
    if (cached)
        return JSON.parse(cached);
    const rows = nk.sqlQuery("select value::text as letter from storage where collection = 'mail' and user_id = '" + SYSTEM + "'"
        + " and (value->>'expiresUtc')::bigint > $1 and not (value->>'recalled')::bool order by key limit 1000", [serverTime()]);
    const letters = rows.map(function (r) { return JSON.parse(r.letter); });
    nk.localcachePut("mail", JSON.stringify(letters), 30);
    return letters;
}

function isFor(letter: Letter, user: string, created: number, now: number): boolean {
    return !letter.recalled && letter.startsUtc <= now && letter.expiresUtc > now
        && (letter.to ? letter.to.indexOf(user) >= 0 : letter.newAccounts || created <= letter.sentUtc);
}

function rpcMailList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const now = serverTime();
    let letters = lettersUnderWay(nk);
    if (letters.length > 0) {
        const created = nk.accountGetId(call.user).user.createTime;
        const card = readOne(nk, "card", "main", call.user);
        const seen = (card && card.value.mail) || {};
        letters = letters.filter(function (l) { return !seen[l.id] && isFor(l, call.user, created, now); });
    }
    return success({
        mails: letters.slice(0, 50).map(function (l) {
            return { id: l.id, from: l.from, subject: l.subject, body: l.body, sentUtc: l.startsUtc, expiresUtc: l.expiresUtc, announcement: l.announcement, attachments: l.attachments };
        })
    });
}

// What a save says about our letters: d delivered, r read, c claimed. The save comes from a phone, so nothing in it is taken for granted.
function mailStates(save: any): { [id: string]: string } {
    const states: { [id: string]: string } = {};
    const mail = save && save.mail;
    if (!mail || typeof mail !== "object")
        return states;
    if (Array.isArray(mail.delivered))
        mail.delivered.filter(isMailId).slice(-300).forEach(function (id: string) { states[id] = "d"; });
    if (Array.isArray(mail.inbox))
        mail.inbox.forEach(function (m: any) {
            if (m && isMailId(m.id) && states[m.id])
                states[m.id] = m.claimed === true ? "c" : m.read === true ? "r" : "d";
        });
    return states;
}

function countPlayers(nk: nkruntime.Nakama): number {
    return Number(nk.sqlQuery("select count(*) as n from users where id <> '" + SYSTEM + "'")[0].n);
}

function rpcAdminMailSend(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "mail", true);
    if (call.error)
        return failure(call.error);
    const d = call.data, all = d.to === "all";
    const gifts = cleanGifts(d.attachments, all);
    if ((all && !may(call.role, "mailAll")) || (Array.isArray(d.attachments) && d.attachments.length > 0 && !may(call.role, "gift")))
        return failure("NOT_ALLOWED");
    if (typeof gifts === "string")
        return failure(gifts);
    const from = textOf(d.from, 1, 30), subject = textOf(d.subject, 1, 60), body = textOf(d.body, 1, 1500);
    if (!isMailId(d.id) || from === null || subject === null || body === null || !isCount(d.days) || d.days < 1 || d.days > 90)
        return failure("BAD_INPUT");
    if (!all && (!Array.isArray(d.to) || d.to.length < 1 || d.to.length > 100 || !d.to.every(isGuid)))
        return failure("BAD_INPUT");
    // the ids as Nakama writes them, whatever way they came in
    const to: string[] | null = all ? null : nk.usersGetId(d.to).map(function (u) { return u.userId; });
    if (to && to.length !== d.to.length)
        return failure("NOT_FOUND");
    const receivers = to ? to.length : countPlayers(nk);
    // typed in by hand, so nobody writes to everybody by accident
    if (all && d.receivers !== receivers)
        return failure("COUNT_CHANGED");
    const now = serverTime(), starts = all ? now + CANCEL_SECONDS : now;
    const letter: Letter = {
        id: d.id, from: from, subject: subject, body: body, announcement: all, attachments: gifts, to: to, newAccounts: all && d.newAccounts === true,
        sentUtc: now, startsUtc: starts, expiresUtc: starts + d.days * 86400, recalled: false, by: call.admin
    };
    try {
        nk.storageWrite([secret("mail", letter.id, SYSTEM, letter, "*"),
            logLine(nk, call, "mail_send", to && to.length === 1 ? to[0] : letter.id, null, { mail: letter.id, receivers: receivers, subject: subject, attachments: gifts })]);
    } catch (e) {
        // sent twice, by a second click or a lost answer: the letter is there, once
        if (!readOne(nk, "mail", letter.id, SYSTEM))
            throw e;
    }
    nk.localcachePut("mail", "", 1);
    return success({ id: letter.id, receivers: receivers, startsUtc: starts });
}

function rpcAdminMailList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    if (call.error)
        return failure(call.error);
    const rows = nk.sqlQuery("select m.value::text as letter, s.d, s.r, s.c from storage m left join lateral (select"
        + " count(*) filter (where c.value->'mail'->>m.key is not null) as d, count(*) filter (where c.value->'mail'->>m.key in ('r', 'c')) as r,"
        + " count(*) filter (where c.value->'mail'->>m.key = 'c') as c from storage c where c.collection = 'card' and c.key = 'main') s on true"
        + " where m.collection = 'mail' and m.user_id = '" + SYSTEM + "' order by (m.value->>'sentUtc')::bigint desc limit 50");
    return success({
        players: countPlayers(nk),
        letters: rows.map(function (r) {
            const l = JSON.parse(r.letter);
            l.delivered = Number(r.d);
            l.read = Number(r.r);
            l.claimed = Number(r.c);
            return l;
        })
    });
}

// The letters one player got or will get, newest first, with what the save says about them.
function lettersOf(nk: nkruntime.Nakama, user: string, created: number): any[] {
    const card = readOne(nk, "card", "main", user), states = (card && card.value.mail) || {};
    return nk.sqlQuery("select value::text as letter from storage where collection = 'mail' and user_id = '" + SYSTEM + "' and (value->'to' @> jsonb_build_array($1::text) or value->'to' = 'null'::jsonb)"
        + " order by (value->>'sentUtc')::bigint desc limit 50", [user]).map(function (r) { return JSON.parse(r.letter); })
        .filter(function (l) { return l.to || l.newAccounts || created <= l.sentUtc; })
        .map(function (l) { return { id: l.id, subject: l.subject, body: l.body, from: l.from, sentUtc: l.sentUtc, expiresUtc: l.expiresUtc, attachments: l.attachments, recalled: l.recalled, all: !l.to, by: l.by, state: states[l.id] || "" }; });
}

// Stops further deliveries. What has arrived stays with the players.
function rpcAdminMailRecall(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "mailAll", true);
    if (call.error)
        return failure(call.error);
    const found = isMailId(call.data.id) ? readOne(nk, "mail", call.data.id, SYSTEM) : null;
    if (!found)
        return failure("NOT_FOUND");
    const letter = found.value as Letter;
    letter.recalled = true;
    nk.storageWrite([secret("mail", letter.id, SYSTEM, letter, found.version), logLine(nk, call, "mail_recall", letter.id, null, { subject: letter.subject })]);
    nk.localcachePut("mail", "", 1);
    return success({});
}
