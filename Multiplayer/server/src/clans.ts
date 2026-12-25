// Clans on top of Nakama's groups. Who belongs where is Nakama's business, the rules are here. Every change answers with clan_get's answer,
// so the game never guesses.

const MAX_MEMBERS = 30;
const MAX_CLAN_REQUESTS = 5;
const CREATE_LEVEL = 8;
const LEAVE_WAIT = 3600;
const INVITE_SECONDS = 7 * 86400;
const ABSENT_SECONDS = 30 * 86400;
const LANGUAGES = ["en", "de", "tr"];

// States in a group in Nakama.
const LEADER = 0, CO_LEADER = 1, MEMBER = 2, APPLICANT = 3;
const ROLE_NAMES = ["leader", "co", "member"];

interface Membership { group: nkruntime.Group; role: number; }

// Own notes about a player, next to Nakama's: since when in the clan, and when the next one may be joined.
interface ClanNote { since: number; waitUntil: number; busy: number; }

function groupsOf(nk: nkruntime.Nakama, user: string): Membership[] {
    return (nk.userGroupsList(user, 100).userGroups || []).map(function (g) { return { group: g.group as nkruntime.Group, role: g.state as number }; });
}

function membershipOf(nk: nkruntime.Nakama, user: string): Membership | null {
    const mine = groupsOf(nk, user).filter(function (m) { return m.role <= MEMBER; });
    return mine.length > 0 ? mine[0] : null;
}

function sameClan(nk: nkruntime.Nakama, a: string, b: string): boolean {
    return nk.sqlQuery("select 1 as x from group_edge a join group_edge b on a.destination_id = b.destination_id where a.source_id = $1::uuid and b.source_id = $2::uuid"
        + " and a.state <= 2 and b.state <= 2 and exists (select 1 from groups g where g.id = a.destination_id)", [a, b]).length > 0;
}

function roleIn(nk: nkruntime.Nakama, clan: string, user: string): number {
    const rows = nk.sqlQuery("select state from group_edge where source_id = $1::uuid and destination_id = $2::uuid", [clan, user]);
    return rows.length > 0 ? Number(rows[0].state) : -1;
}

function clanById(nk: nkruntime.Nakama, id: any): nkruntime.Group | null {
    const found = isGuid(id) ? nk.groupsGetId([id]) : [];
    return found.length > 0 ? found[0] : null;
}

function showClan(g: nkruntime.Group): any {
    const m = g.metadata || {};
    return {
        id: g.id, name: g.name, tag: m.tag || "", description: (g.description || "").trim(), badge: g.avatarUrl || "", join: m.join || "invite", minLevel: m.minLevel || 1,
        language: g.langTag, members: g.edgeCount, maxMembers: g.maxCount
    };
}

function noClan(): any {
    return { id: "", name: "", tag: "", description: "", badge: "", join: "", minLevel: 0, language: "", members: 0, maxMembers: 0 };
}

function membersOf(nk: nkruntime.Nakama, clan: string, inside: boolean): any[] {
    const list = (nk.groupUsersList(clan, 100).groupUsers || []).filter(function (u) { return (u.state as number) <= MEMBER; });
    const people = peopleOf(nk, list.map(function (u) { return u.user; }), function () { return inside; });
    const since: { [id: string]: number } = {};
    if (inside && list.length > 0)
        nk.storageRead(list.map(function (u) { return { collection: "clan", key: "main", userId: u.user.userId }; })).forEach(function (o) { since[o.userId] = o.value.since; });
    people.forEach(function (p, i) {
        p.role = ROLE_NAMES[list[i].state as number];
        p.since = since[p.userId] || 0;
    });
    return people;
}

function invitesOf(nk: nkruntime.Nakama, user: string): any[] {
    const now = serverTime();
    const open = (nk.storageList(user, "clan_invite", 50).objects || []).filter(function (o) { return o.value.at > now - INVITE_SECONDS; });
    if (open.length === 0)
        return [];
    const clans = nk.groupsGetId(open.map(function (o) { return o.key; }));
    return clans.map(function (g) {
        return { clan: showClan(g), by: open.filter(function (o) { return o.key === g.id; })[0].value.by };
    });
}

function clanState(nk: nkruntime.Nakama, user: string): any {
    const all = groupsOf(nk, user);
    const mine = all.filter(function (m) { return m.role <= MEMBER; })[0];
    const note = readOne(nk, "clan", "main", user);
    const waitUntil = note && note.value.waitUntil > serverTime() ? note.value.waitUntil : 0;
    if (!mine)
        return {
            clan: noClan(), role: "", members: [], requests: [], invites: invitesOf(nk, user), waitUntil: waitUntil,
            asked: all.filter(function (m) { return m.role === APPLICANT; }).map(function (m) { return showClan(m.group); })
        };
    const applicants = mine.role > CO_LEADER ? [] : (nk.groupUsersList(mine.group.id, 100, APPLICANT).groupUsers || []).map(function (u) { return u.user; });
    return {
        clan: showClan(mine.group), role: ROLE_NAMES[mine.role], members: membersOf(nk, mine.group.id, true), requests: peopleOf(nk, applicants, function () { return false; }),
        invites: [], waitUntil: 0, asked: []
    };
}

// Out of a clan, or a request taken back. Nakama insists on the name of the account.
function leaveGroup(nk: nkruntime.Nakama, group: string, user: string): void {
    nk.groupUserLeave(group, user, nk.usersGetId([user])[0].username);
}

// One change at a time per player: otherwise two quick joins would end in two clans. The answer of change is a code, "" is fine.
function lockPlayer(nk: nkruntime.Nakama, user: string, change: (note: ClanNote) => string): string {
    const found = readOne(nk, "clan", "main", user);
    const note: ClanNote = found ? found.value as ClanNote : { since: 0, waitUntil: 0, busy: 0 };
    if (note.busy > serverTime() - 10)
        return "BUSY";
    try {
        nk.storageWrite([secret("clan", "main", user, { since: note.since, waitUntil: note.waitUntil, busy: serverTime() }, found ? found.version : "*")]);
    } catch (e) {
        return "BUSY";
    }
    try {
        return change(note);
    } finally {
        nk.storageWrite([secret("clan", "main", user, { since: note.since, waitUntil: note.waitUntil, busy: 0 })]);
    }
}

// Puts a player into a clan. Call it inside lockPlayer.
function putIn(nk: nkruntime.Nakama, clan: string, user: string, note: ClanNote): string {
    groupsOf(nk, user).forEach(function (m) {
        if (m.role === APPLICANT && m.group.id !== clan)
            leaveGroup(nk, m.group.id, user);
    });
    try {
        nk.groupUsersAdd(clan, [user]);
    } catch (e) {
        const now = clanById(nk, clan);
        if (now === null)
            return "NOT_FOUND";
        if (now.edgeCount >= now.maxCount)
            return "FULL";
        throw e;
    }
    note.since = serverTime();
    const invites = (nk.storageList(user, "clan_invite", 50).objects || []).map(function (o) { return { collection: "clan_invite", key: o.key, userId: user }; });
    if (invites.length > 0)
        nk.storageDelete(invites);
    noteInChat(nk, clan, "joined", user, "");
    return "";
}

function levelOf(nk: nkruntime.Nakama, user: string): number {
    const card = readOne(nk, "card", "main", user);
    return card ? card.value.level : 1;
}

// The parts of a clan that can be changed later, checked. Null: something is wrong.
function cleanClan(d: any): { description: string, badge: string, join: string, minLevel: number, language: string } | null {
    const description = d.description === "" ? "" : textOf(d.description, 0, 200);
    if (description === null || !/^\d{1,2}-\d{1,2}-\d{1,2}-\d{1,2}$/.test(d.badge) || ["open", "request", "invite"].indexOf(d.join) < 0
        || !isCount(d.minLevel) || d.minLevel < 1 || d.minLevel > 50 || LANGUAGES.indexOf(d.language) < 0)
        return null;
    return { description: description, badge: d.badge, join: d.join, minLevel: d.minLevel, language: d.language };
}

function reservations(name: string, tag: string): { collection: string, key: string }[] {
    return [{ collection: "clan_name", key: name.toLowerCase().replace(/\s/g, "") }, { collection: "clan_tag", key: tag }];
}

function dissolve(nk: nkruntime.Nakama, group: nkruntime.Group): void {
    nk.groupDelete(group.id);
    nk.storageDelete(reservations(group.name, group.metadata.tag || "").map(function (r) { return { collection: r.collection, key: r.key, userId: SYSTEM }; }));
    nk.sqlExec("delete from message where stream_mode = 3 and stream_subject = $1::uuid", [group.id]);
}

function setRole(nk: nkruntime.Nakama, clan: string, user: string, from: number, to: number): void {
    for (let r = from; r > to; r--)
        nk.groupUsersPromote(clan, [user]);
    for (let r = from; r < to; r++)
        nk.groupUsersDemote(clan, [user]);
}

// Who leads next: the co-leader who is there longest, otherwise the member who is.
function heirOf(members: any[], leader: string): any {
    const others = members.filter(function (m) { return m.userId !== leader; });
    others.sort(function (a, b) { return ROLE_NAMES.indexOf(a.role) - ROLE_NAMES.indexOf(b.role) || a.since - b.since; });
    return others[0] || null;
}

// A member goes. A leader hands over first, and the last one takes the clan along.
function takeOut(nk: nkruntime.Nakama, mine: Membership, user: string): void {
    const clan = mine.group.id;
    if (mine.role === LEADER) {
        const heir = heirOf(membersOf(nk, clan, true), user);
        if (heir === null)
            return dissolve(nk, mine.group);
        setRole(nk, clan, heir.userId, ROLE_NAMES.indexOf(heir.role), LEADER);
        noteInChat(nk, clan, "role_leader", heir.userId, "");
    }
    leaveGroup(nk, clan, user);
    noteInChat(nk, clan, "left", user, "");
}

// Runs one change and answers with the state after it. A repeated request changes nothing.
function changeClan(ctx: nkruntime.Context, nk: nkruntime.Nakama, payload: string, change: (call: Call, mine: Membership | null) => string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const key = "op/" + call.user + "/" + call.opId;
    if (call.opId === "" || !nk.localcacheGet(key, "")) {
        const refused = change(call, membershipOf(nk, call.user));
        if (refused !== "")
            return failure(refused);
        if (call.opId !== "")
            nk.localcachePut(key, "done", 600);
    }
    return success(clanState(nk, call.user));
}

function rpcClanGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function () { return ""; });
}

const CLAN_ROWS = "select id::text as id, name, coalesce(description, '') as description, coalesce(avatar_url, '') as badge, lang_tag, metadata->>'tag' as tag, metadata->>'join' as join,"
    + " coalesce((metadata->>'minLevel')::int, 1) as min_level, edge_count, max_count from groups where ";

function clanFromRow(r: any): any {
    return {
        id: r.id, name: r.name, tag: r.tag, description: r.description.trim(), badge: r.badge, join: r.join, minLevel: Number(r.min_level), language: r.lang_tag,
        members: Number(r.edge_count), maxMembers: Number(r.max_count)
    };
}

// With a text: name or tag. Without: clans that would take this player now.
function rpcClanFind(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const text = typeof call.data.text === "string" ? call.data.text.trim().substring(0, 20) : "";
    const rows = text !== ""
        ? nk.sqlQuery(CLAN_ROWS + "name ilike $1 or metadata->>'tag' = $2 order by metadata->>'tag' = $2 desc, edge_count desc limit 20",
            ["%" + text.replace(/[\\%_]/g, "\\$&") + "%", text.replace(/^#/, "").toUpperCase()])
        : nk.sqlQuery(CLAN_ROWS + "edge_count < max_count and metadata->>'join' <> 'invite' and coalesce((metadata->>'minLevel')::int, 1) <= $1"
            + " order by lang_tag = $2 desc, metadata->>'join' = 'open' desc, random() limit 20", [levelOf(nk, call.user), String(call.data.language)]);
    return success({ clans: rows.map(clanFromRow) });
}

// A clan as strangers see it: who is in it, but not what they are doing.
function rpcClanShow(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const group = clanById(nk, call.data.id);
    return group === null ? failure("NOT_FOUND") : success({ clan: showClan(group), members: membersOf(nk, group.id, false) });
}

function rpcClanCreate(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        const d = call.data, name = cleanName(d.name, 20), rest = cleanClan(d);
        if (rest === null || typeof d.tag !== "string" || !/^[A-Z0-9]{2,4}$/.test(d.tag))
            return "BAD_INPUT";
        if (name === null || hasBadWord(d.tag, true) || hasBadWord(rest.description, false) || hasContact(rest.description))
            return "NAME_REJECTED";
        if (mine)
            return "ALREADY";
        if (levelOf(nk, call.user) < CREATE_LEVEL)
            return "LEVEL";
        return lockPlayer(nk, call.user, function (note) {
            if (membershipOf(nk, call.user))
                return "ALREADY";
            if (note.waitUntil > serverTime())
                return "WAIT";
            const names = reservations(name, d.tag);
            try {
                nk.storageWrite(names.map(function (r) { return secret(r.collection, r.key, SYSTEM, { at: serverTime() }, "*"); }));
            } catch (e) {
                if (readOne(nk, "clan_name", names[0].key, SYSTEM))
                    return "NAME_TAKEN";
                if (readOne(nk, "clan_tag", names[1].key, SYSTEM))
                    return "TAG_TAKEN";
                throw e;
            }
            try {
                nk.groupCreate(call.user, name, call.user, rest.language, rest.description, rest.badge, rest.join === "open",
                    { tag: d.tag, join: rest.join, minLevel: rest.minLevel }, MAX_MEMBERS);
            } catch (e) {
                nk.storageDelete(names.map(function (r) { return { collection: r.collection, key: r.key, userId: SYSTEM }; }));
                throw e;
            }
            groupsOf(nk, call.user).forEach(function (m) {
                if (m.role === APPLICANT)
                    leaveGroup(nk, m.group.id, call.user);
            });
            note.since = serverTime();
            return "";
        });
    });
}

// Joins an open clan or one that sent an invitation, asks at the others.
function rpcClanJoin(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        const group = clanById(nk, call.data.id);
        if (group === null)
            return "NOT_FOUND";
        if (mine)
            return "ALREADY";
        const invite = readOne(nk, "clan_invite", group.id, call.user);
        const invited = invite !== null && invite.value.at > serverTime() - INVITE_SECONDS;
        const join = group.metadata.join;
        if (!invited && join !== "open" && join !== "request")
            return "CLOSED";
        if (!invited && levelOf(nk, call.user) < (group.metadata.minLevel || 1))
            return "LEVEL";
        if (group.edgeCount >= group.maxCount)
            return "FULL";
        return lockPlayer(nk, call.user, function (note) {
            const all = groupsOf(nk, call.user);
            if (all.some(function (m) { return m.role <= MEMBER; }))
                return "ALREADY";
            if (note.waitUntil > serverTime())
                return "WAIT";
            if (invited || join === "open")
                return putIn(nk, group.id, call.user, note);
            if (all.some(function (m) { return m.group.id === group.id; }))
                return "";
            if (all.length >= MAX_CLAN_REQUESTS)
                return "TOO_MANY";
            nk.groupUserJoin(group.id, call.user, ctx.username || "");
            return "";
        });
    });
}

// Takes back a request, or turns down an invitation.
function rpcClanCancel(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call) {
        if (!isGuid(call.data.id))
            return "BAD_INPUT";
        if (roleIn(nk, call.data.id, call.user) === APPLICANT)
            leaveGroup(nk, call.data.id, call.user);
        nk.storageDelete([{ collection: "clan_invite", key: call.data.id, userId: call.user }]);
        return "";
    });
}

function rpcClanAnswer(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        const user = call.data.userId;
        if (!mine || mine.role > CO_LEADER)
            return "NOT_ALLOWED";
        if (!isGuid(user) || roleIn(nk, mine.group.id, user) !== APPLICANT)
            return "NOT_FOUND";
        if (call.data.accept !== true) {
            nk.groupUsersKick(mine.group.id, [user]);
            return "";
        }
        return lockPlayer(nk, user, function (note) {
            return membershipOf(nk, user) ? "NOT_FOUND" : putIn(nk, mine.group.id, user, note);
        });
    });
}

// Every member may invite, by account id (friends) or by player code.
function rpcClanInvite(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        if (!mine)
            return "NOT_ALLOWED";
        const code = call.data.code;
        const other = typeof code === "string" && code !== "" ? nk.usersGetUsername([code.replace(/^#/, "").toUpperCase()])[0] || null : otherOf(nk, call.data.userId);
        // who blocked the player stays invisible to them
        if (other === null || other.userId === SYSTEM || edge(nk, other.userId, call.user) === BLOCKED)
            return "NOT_FOUND";
        if (mine.group.edgeCount >= mine.group.maxCount)
            return "FULL";
        if (sameClan(nk, call.user, other.userId))
            return "ALREADY";
        limit(nk, "invite/" + call.user, 10);
        const open = nk.storageList(other.userId, "clan_invite", 50).objects || [];
        const old = open.filter(function (o) { return o.value.at <= serverTime() - INVITE_SECONDS; });
        if (old.length > 0)
            nk.storageDelete(old.map(function (o) { return { collection: "clan_invite", key: o.key, userId: other.userId }; }));
        if (open.length - old.length >= 20)
            return "TOO_MANY";
        const me = nk.usersGetId([call.user])[0];
        nk.storageWrite([secret("clan_invite", mine.group.id, other.userId, { at: serverTime(), by: me.displayName || "#" + me.username })]);
        return "";
    });
}

function rpcClanRole(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        const user = call.data.userId, to = ROLE_NAMES.indexOf(call.data.role);
        if (!mine || mine.role !== LEADER)
            return "NOT_ALLOWED";
        if (!isGuid(user) || to < 0)
            return "BAD_INPUT";
        const other = otherOf(nk, user), from = roleIn(nk, mine.group.id, user);
        if (other === null || from < 0 || from > MEMBER)
            return "NOT_FOUND";
        if (other.userId === call.user)
            return "SELF";
        setRole(nk, mine.group.id, user, from, to);
        // there is one leader: the old one steps down
        if (to === LEADER)
            setRole(nk, mine.group.id, call.user, LEADER, CO_LEADER);
        if (from !== to)
            noteInChat(nk, mine.group.id, "role_" + ROLE_NAMES[to], user, call.user);
        return "";
    });
}

function rpcClanKick(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        const user = call.data.userId;
        if (!mine || mine.role > CO_LEADER)
            return "NOT_ALLOWED";
        const role = isGuid(user) ? roleIn(nk, mine.group.id, user) : -1;
        if (role < 0 || role > MEMBER)
            return "NOT_FOUND";
        // only somebody of lower rank
        if (role <= mine.role)
            return "NOT_ALLOWED";
        nk.groupUsersKick(mine.group.id, [user]);
        noteInChat(nk, mine.group.id, "kicked", user, call.user);
        return "";
    });
}

function rpcClanEdit(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        if (!mine || mine.role > CO_LEADER)
            return "NOT_ALLOWED";
        const rest = cleanClan(call.data);
        if (rest === null)
            return "BAD_INPUT";
        if (hasBadWord(rest.description, false) || hasContact(rest.description))
            return "NAME_REJECTED";
        nk.groupUpdate(mine.group.id, null, null, null, rest.language, rest.description, rest.badge, rest.join === "open",
            { tag: mine.group.metadata.tag, join: rest.join, minLevel: rest.minLevel }, null);
        return "";
    });
}

function rpcClanLeave(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        if (!mine)
            return "NOT_FOUND";
        return lockPlayer(nk, call.user, function (note) {
            takeOut(nk, mine, call.user);
            note.waitUntil = serverTime() + LEAVE_WAIT;
            return "";
        });
    });
}

function rpcClanDissolve(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        if (!mine || mine.role !== LEADER)
            return "NOT_ALLOWED";
        dissolve(nk, mine.group);
        return "";
    });
}

// A co-leader takes over from a leader who has not been here for 30 days.
function rpcClanClaim(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeClan(ctx, nk, payload, function (call, mine) {
        if (!mine || mine.role !== CO_LEADER)
            return "NOT_ALLOWED";
        const leader = membersOf(nk, mine.group.id, true).filter(function (m) { return m.role === "leader"; })[0];
        if (leader && leader.lastSeen > serverTime() - ABSENT_SECONDS)
            return "WAIT";
        setRole(nk, mine.group.id, call.user, CO_LEADER, LEADER);
        if (leader)
            setRole(nk, mine.group.id, leader.userId, LEADER, CO_LEADER);
        noteInChat(nk, mine.group.id, "role_leader", call.user, "");
        return "";
    });
}
