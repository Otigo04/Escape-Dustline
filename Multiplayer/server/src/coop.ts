// Co-op raids (plan 7). The server knows who sits where and passes messages on. What happens in the raid is decided by the game of the host.
// Everything lives in memory: after a restart of Nakama there are no open raids.

const COOP = "coop";
const COOP_TICKS = 30;
const COOP_SEATS = 3;
const INVITE_LASTS = 120;
// seconds without the host, without a fellow player, without anybody
const HOST_GONE = 15, SEAT_HELD = 60, ALL_GONE = 30;
const MAX_DATA = 8192, MAX_PER_SECOND = 60;
// 1 to 99 belong to the game
const OP_LAST_GAME = 99, OP_LIST = 100, OP_START = 101, OP_END = 102;
const TO_OTHERS = 255;

interface Seat {
    slot: number;
    userId: string;
    name: string;
    code: string;
    level: number;
    // null while the player is away
    presence: nkruntime.Presence | null;
    awaySince: number;
    sent: number;
}

interface CoopState {
    map: string;
    version: string;
    host: string;
    started: boolean;
    hostCame: boolean;
    seats: (Seat | null)[];
    // account id -> unix seconds
    invited: { [user: string]: number };
    emptySince: number;
    changed: boolean;
    end: string;
}

// ----- the calls of the game -----

// Invitations wait in the cache: { match id: until }. Two at the very same moment could lose one, then the host asks again.
function coopInvitesOf(nk: nkruntime.Nakama, user: string): { [id: string]: number } {
    return JSON.parse(nk.localcacheGet("coop/invites/" + user, "{}"));
}

function keepCoopInvites(nk: nkruntime.Nakama, user: string, invites: { [id: string]: number }): void {
    if (Object.keys(invites).length === 0)
        nk.localcacheDelete("coop/invites/" + user);
    else
        nk.localcachePut("coop/invites/" + user, JSON.stringify(invites), INVITE_LASTS);
}

function forgetCoopInvite(nk: nkruntime.Nakama, user: string, id: string): void {
    const invites = coopInvitesOf(nk, user);
    if (invites[id] === undefined)
        return;
    delete invites[id];
    keepCoopInvites(nk, user, invites);
}

function coopMatch(nk: nkruntime.Nakama, id: any): { map: string, version: string, host: string, players: number, started: boolean } | null {
    if (typeof id !== "string" || !/^[0-9a-f-]{36}\.[\w.-]{1,60}$/.test(id))
        return null;
    let match: nkruntime.Match | null = null;
    try {
        match = nk.matchGet(id);
    } catch (e) {
        return null;
    }
    return match && match.label ? JSON.parse(match.label) : null;
}

// What the match answers, or "GONE" if it ended in this moment.
function tellCoop(nk: nkruntime.Nakama, id: string, what: any): string {
    try {
        return nk.matchSignal(id, JSON.stringify(what));
    } catch (e) {
        return "GONE";
    }
}

function rpcCoopCreate(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const d = call.data;
    if (typeof d.map !== "string" || !/^[A-Za-z0-9_-]{1,40}$/.test(d.map) || typeof d.version !== "string" || !/^[\w.+-]{1,20}$/.test(d.version))
        return failure("BAD_INPUT");
    limit(nk, "coop/" + call.user, 20);
    const key = "coop/host/" + call.user, old = nk.localcacheGet(key, "");
    if (old)
        tellCoop(nk, old, { close: true });
    const id = nk.matchCreate(COOP, { map: d.map, version: d.version, host: call.user });
    nk.localcachePut(key, id, 6 * 3600);
    return success({ id: id });
}

function rpcCoopInvite(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const id = call.data.id, match = coopMatch(nk, id), other = otherOf(nk, call.data.userId);
    if (match === null || match.host !== call.user || other === null)
        return failure("NOT_FOUND");
    if (other.userId === call.user)
        return failure("SELF");
    limit(nk, "coop/" + call.user, 20);
    const mine = edge(nk, call.user, other.userId);
    if (mine === BLOCKED || edge(nk, other.userId, call.user) === BLOCKED || (mine !== FRIEND && !sameClan(nk, call.user, other.userId)))
        return failure("NOT_ALLOWED");
    const until = serverTime() + INVITE_LASTS;
    const refused = tellCoop(nk, id, { invite: other.userId, until: until });
    if (refused)
        return failure(refused === "GONE" ? "NOT_FOUND" : refused);
    const invites = coopInvitesOf(nk, other.userId);
    invites[id] = until;
    keepCoopInvites(nk, other.userId, invites);
    return success({});
}

// Asked every few seconds: without an invitation it costs one look into the cache.
function rpcCoopList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const invites = coopInvitesOf(nk, call.user), now = serverTime(), found: any[] = [];
    let dead = false;
    Object.keys(invites).forEach(function (id) {
        const match = invites[id] > now ? coopMatch(nk, id) : null;
        if (match === null || match.started) {
            delete invites[id];
            dead = true;
        } else
            found.push({ id: id, map: match.map, version: match.version, host: match.host, players: match.players, until: invites[id] });
    });
    if (dead)
        keepCoopInvites(nk, call.user, invites);
    if (found.length > 0) {
        const hosts = nk.usersGetId(found.map(function (f) { return f.host; })), cards: { [id: string]: any } = {};
        peopleOf(nk, hosts, function (id) { return edge(nk, call.user, id) === FRIEND; }).forEach(function (p) { cards[p.userId] = p; });
        found.forEach(function (f) { f.host = cards[f.host]; });
    }
    return success({ invites: found.filter(function (f) { return !!f.host; }) });
}

function rpcCoopDecline(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const id = call.data.id;
    if (typeof id !== "string")
        return failure("BAD_INPUT");
    if (coopInvitesOf(nk, call.user)[id] !== undefined) {
        forgetCoopInvite(nk, call.user, id);
        tellCoop(nk, id, { decline: call.user });
    }
    return success({});
}

// ----- the match -----

function seatOf(state: CoopState, user: string): Seat | null {
    for (let i = 0; i < COOP_SEATS; i++) {
        const seat = state.seats[i];
        if (seat && seat.userId === user)
            return seat;
    }
    return null;
}

function takenSeats(state: CoopState): number {
    let n = 0;
    for (let i = 0; i < COOP_SEATS; i++)
        if (state.seats[i])
            n++;
    return n;
}

function newSeat(nk: nkruntime.Nakama, slot: number, user: string, tick: number): Seat {
    const who = nk.usersGetId([user])[0], card = readOne(nk, "card", "main", user);
    return { slot: slot, userId: user, name: who ? who.displayName || "" : "", code: who ? "#" + who.username : "", level: card ? card.value.level : 1, presence: null, awaySince: tick, sent: 0 };
}

function coopLabel(state: CoopState): string {
    return JSON.stringify({ map: state.map, version: state.version, host: state.host, players: takenSeats(state), started: state.started });
}

// Everybody gets the list with their own seat in it.
function tellSeats(dispatcher: nkruntime.MatchDispatcher, state: CoopState): void {
    const players: any[] = [];
    for (let i = 0; i < COOP_SEATS; i++) {
        const s = state.seats[i];
        if (s)
            players.push({ slot: s.slot, userId: s.userId, name: s.name, code: s.code, level: s.level, here: s.presence !== null });
    }
    for (let i = 0; i < COOP_SEATS; i++) {
        const s = state.seats[i];
        if (s && s.presence)
            dispatcher.broadcastMessage(OP_LIST, JSON.stringify({ map: state.map, started: state.started, you: s.slot, players: players }), [s.presence], null, true);
    }
    dispatcher.matchLabelUpdate(coopLabel(state));
    state.changed = false;
}

function coopInit(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, params: { [key: string]: any }): { state: CoopState, tickRate: number, label: string } {
    const state: CoopState = { map: params.map, version: params.version, host: params.host, started: false, hostCame: false,
        seats: [newSeat(nk, 0, params.host, 0), null, null], invited: {}, emptySince: 0, changed: false, end: "" };
    return { state: state, tickRate: COOP_TICKS, label: coopLabel(state) };
}

// The seat is taken here already, so that two who come at once do not get the same one. Who never arrives loses it like somebody who left.
function coopJoinAttempt(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, dispatcher: nkruntime.MatchDispatcher, tick: number,
    state: CoopState, presence: nkruntime.Presence, metadata: { [key: string]: any }): { state: CoopState, accept: boolean, rejectMessage?: string } {
    const no = function (code: string) { return { state: state, accept: false, rejectMessage: code }; };
    const user = presence.userId, account = stateOf(nk, user);
    if (account.flags.bannedUntil > serverTime())
        return no("BANNED");
    if (deviceOf(ctx) === "" || deviceOf(ctx) !== account.device)
        return no("OTHER_DEVICE");
    if (serviceOf(nk).maintenance !== "" && !account.flags.tester)
        return no("MAINTENANCE");
    if (state.end)
        return no("CLOSED");
    if (!metadata || metadata.version !== state.version)
        return no("VERSION");
    if (seatOf(state, user))
        return { state: state, accept: true };
    if (state.started)
        return no("STARTED");
    if (!(state.invited[user] > serverTime()))
        return no("NOT_ALLOWED");
    let slot = 1;
    while (slot < COOP_SEATS && state.seats[slot])
        slot++;
    if (slot === COOP_SEATS)
        return no("FULL");
    state.seats[slot] = newSeat(nk, slot, user, tick);
    delete state.invited[user];
    forgetCoopInvite(nk, user, ctx.matchId as string);
    return { state: state, accept: true };
}

function coopJoin(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, dispatcher: nkruntime.MatchDispatcher, tick: number,
    state: CoopState, presences: nkruntime.Presence[]): { state: CoopState } | null {
    presences.forEach(function (p) {
        const seat = seatOf(state, p.userId);
        if (!seat)
            return dispatcher.matchKick([p]);
        const old = seat.presence;
        seat.presence = p;
        if (seat.slot === 0)
            state.hostCame = true;
        // came back before the old line was noticed to be dead
        if (old && old.sessionId !== p.sessionId)
            dispatcher.matchKick([old]);
    });
    tellSeats(dispatcher, state);
    return { state: state };
}

function coopLeave(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, dispatcher: nkruntime.MatchDispatcher, tick: number,
    state: CoopState, presences: nkruntime.Presence[]): { state: CoopState } | null {
    presences.forEach(function (p) {
        const seat = seatOf(state, p.userId);
        if (!seat || !seat.presence || seat.presence.sessionId !== p.sessionId)
            return;
        seat.presence = null;
        seat.awaySince = tick;
        state.changed = true;
        // 3: left on purpose (match_leave), nobody has to wait for them. A line that broke has another reason.
        if (Number(p.reason) !== 3)
            return;
        if (seat.slot === 0)
            state.end = "HOST_LEFT";
        else
            state.seats[seat.slot] = null;
    });
    return { state: state };
}

function passOn(dispatcher: nkruntime.MatchDispatcher, state: CoopState, message: nkruntime.MatchMessage): void {
    const seat = seatOf(state, message.sender.userId);
    if (!seat || !seat.presence || seat.presence.sessionId !== message.sender.sessionId || ++seat.sent > MAX_PER_SECOND)
        return;
    if (message.opCode === OP_START) {
        if (seat.slot === 0 && !state.started)
            state.started = state.changed = true;
        return;
    }
    if (message.opCode < 1 || message.opCode > OP_LAST_GAME || !message.data || message.data.byteLength < 1 || message.data.byteLength > MAX_DATA)
        return;
    const bytes = new Uint8Array(message.data), to: nkruntime.Presence[] = [], target = bytes[0];
    for (let i = 0; i < COOP_SEATS; i++) {
        const s = state.seats[i];
        if (s && s.presence && i !== seat.slot && (target === TO_OTHERS || target === i))
            to.push(s.presence);
    }
    if (to.length === 0)
        return;
    // the receiver reads here who sent it, and nobody can pretend to be somebody else
    bytes[0] = seat.slot;
    dispatcher.broadcastMessage(message.opCode, message.data, to, null, true);
}

function coopLoop(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, dispatcher: nkruntime.MatchDispatcher, tick: number,
    state: CoopState, messages: nkruntime.MatchMessage[]): { state: CoopState } | null {
    let here = 0;
    for (let i = 0; i < COOP_SEATS; i++) {
        const seat = state.seats[i];
        if (!seat)
            continue;
        if (tick % COOP_TICKS === 0)
            seat.sent = 0;
        if (seat.presence) {
            here++;
            continue;
        }
        const away = (tick - seat.awaySince) / COOP_TICKS;
        if (i === 0 && away > (state.hostCame ? HOST_GONE : ALL_GONE))
            state.end = state.end || "HOST_LEFT";
        else if (i > 0 && away > SEAT_HELD) {
            state.seats[i] = null;
            state.changed = true;
        }
    }
    if (here > 0)
        state.emptySince = tick;
    if (state.end || tick - state.emptySince > ALL_GONE * COOP_TICKS) {
        dispatcher.broadcastMessage(OP_END, JSON.stringify({ reason: state.end || "CLOSED" }), null, null, true);
        if (nk.localcacheGet("coop/host/" + state.host, "") === ctx.matchId)
            nk.localcacheDelete("coop/host/" + state.host);
        return null;
    }
    // before the messages: whoever answers the list must be in it
    if (state.changed)
        tellSeats(dispatcher, state);
    for (let i = 0; i < messages.length; i++)
        passOn(dispatcher, state, messages[i]);
    if (state.changed)
        tellSeats(dispatcher, state);
    return { state: state };
}

// The server stops.
function coopTerminate(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, dispatcher: nkruntime.MatchDispatcher, tick: number,
    state: CoopState, graceSeconds: number): { state: CoopState } | null {
    dispatcher.broadcastMessage(OP_END, JSON.stringify({ reason: "CLOSED" }), null, null, true);
    return null;
}

// From the calls above. The answer is a code, "" is fine.
function coopSignal(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, dispatcher: nkruntime.MatchDispatcher, tick: number,
    state: CoopState, data: string): { state: CoopState, data?: string } | null {
    const what = JSON.parse(data);
    let answer = "";
    if (what.close)
        state.end = "CLOSED";
    else if (what.decline)
        delete state.invited[what.decline];
    else if (state.started)
        answer = "STARTED";
    else if (seatOf(state, what.invite))
        answer = "ALREADY";
    else if (takenSeats(state) >= COOP_SEATS)
        answer = "FULL";
    else
        state.invited[what.invite] = what.until;
    return { state: state, data: answer };
}
