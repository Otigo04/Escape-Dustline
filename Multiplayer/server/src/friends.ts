// Friends on top of Nakama's friend graph. Same rules as FakeServer in the game.

const MAX_FRIENDS = 100;
const MAX_REQUESTS = 20;

// States of an edge in Nakama, seen from its owner.
const FRIEND = 0, ASKED = 1, INVITED = 2, BLOCKED = 3;

// What "from" has with "to", or -1 for nothing.
function edge(nk: nkruntime.Nakama, from: string, to: string): number {
    const rows = nk.sqlQuery("select state from user_edge where source_id = $1::uuid and destination_id = $2::uuid", [from, to]);
    return rows.length > 0 ? Number(rows[0].state) : -1;
}

function countEdges(nk: nkruntime.Nakama, user: string, state: number): number {
    return Number(nk.sqlQuery("select count(*) as n from user_edge where source_id = $1::uuid and state = $2", [user, state])[0].n);
}

function bothHaveRoom(nk: nkruntime.Nakama, a: string, b: string): boolean {
    return countEdges(nk, a, FRIEND) < MAX_FRIENDS && countEdges(nk, b, FRIEND) < MAX_FRIENDS;
}

function usersWith(nk: nkruntime.Nakama, user: string, state: number, max: number): nkruntime.User[] {
    return (nk.friendsList(user, max, state).friends || []).map(function (f) { return f.user as nkruntime.User; });
}

// Players as others see them, in the order of users. What somebody is doing and when they were here is only for those who are close to them.
function peopleOf(nk: nkruntime.Nakama, users: nkruntime.User[], close: (id: string) => boolean): any[] {
    const cards: { [id: string]: any } = {};
    const signedIn: { [id: string]: number } = {};
    const wanted = users.map(function (u) { return { collection: "card", key: "main", userId: u.userId }; })
        .concat(users.filter(function (u) { return close(u.userId); }).map(function (u) { return { collection: "session", key: "device", userId: u.userId }; }));
    if (wanted.length > 0)
        nk.storageRead(wanted).forEach(function (o) {
            if (o.collection === "card")
                cards[o.userId] = o.value;
            else
                signedIn[o.userId] = o.value.since;
        });
    return users.map(function (u) {
        const card = cards[u.userId] || { level: 1, lastSeen: 0 };
        const near = close(u.userId);
        const presence = near ? presenceOf(nk, u.userId) : null;
        return {
            userId: u.userId, name: u.displayName || "", code: "#" + u.username, level: card.level, online: presence !== null,
            presence: presence || { state: "", map: "", since: 0 }, lastSeen: !near ? 0 : presence !== null ? serverTime() : Math.max(card.lastSeen, signedIn[u.userId] || 0)
        };
    });
}

function friendsOf(nk: nkruntime.Nakama, user: string): any {
    const lists = [usersWith(nk, user, FRIEND, MAX_FRIENDS), usersWith(nk, user, INVITED, 100), usersWith(nk, user, ASKED, MAX_REQUESTS), usersWith(nk, user, BLOCKED, 100)];
    const friends: { [id: string]: boolean } = {};
    lists[0].forEach(function (u) { friends[u.userId] = true; });
    const people = peopleOf(nk, lists[0].concat(lists[1], lists[2], lists[3]), function (id) { return friends[id] === true; });
    const next = function (list: nkruntime.User[]): any[] { return people.splice(0, list.length); };
    return { friends: next(lists[0]), incoming: next(lists[1]), outgoing: next(lists[2]), blocked: next(lists[3]) };
}

// Runs one change and answers with the whole list. A request that is repeated because its answer got lost changes nothing.
function changeFriends(ctx: nkruntime.Context, nk: nkruntime.Nakama, payload: string, change: (call: Call) => string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const key = "op/" + call.user + "/" + call.opId;
    if (call.opId === "" || !nk.localcacheGet(key, "")) {
        const refused = change(call);
        if (refused !== "")
            return failure(refused);
        if (call.opId !== "")
            nk.localcachePut(key, "done", 600);
    }
    return success(friendsOf(nk, call.user));
}

// The other player of a request, or null if there is none.
function otherOf(nk: nkruntime.Nakama, userId: any): nkruntime.User | null {
    if (!isGuid(userId))
        return null;
    const found = nk.usersGetId([userId]);
    return found.length > 0 ? found[0] : null;
}

function rpcFriendsList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeFriends(ctx, nk, payload, function () { return ""; });
}

function rpcFriendAdd(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeFriends(ctx, nk, payload, function (call) {
        const code = call.data.code;
        if (typeof code !== "string" || !/^#[BCDFGHJKMNPQRSTVWXYZ2-9]{6}$/.test(code))
            return "BAD_INPUT";
        const found = nk.usersGetUsername([code.substring(1)]);
        if (found.length === 0)
            return "NOT_FOUND";
        const other = found[0].userId;
        if (other === call.user)
            return "SELF";
        const theirs = edge(nk, other, call.user), mine = edge(nk, call.user, other);
        // who is blocked learns nothing about it
        if (theirs === BLOCKED)
            return "NOT_FOUND";
        if (mine === BLOCKED)
            return "BLOCKED";
        if (mine === FRIEND || mine === ASKED)
            return "ALREADY";
        // both asked: friends at once
        if (mine === INVITED ? !bothHaveRoom(nk, call.user, other)
            : countEdges(nk, call.user, FRIEND) >= MAX_FRIENDS || countEdges(nk, call.user, ASKED) >= MAX_REQUESTS)
            return "FULL";
        nk.friendsAdd(call.user, ctx.username || "", [other], [], {});
        return "";
    });
}

function rpcFriendAnswer(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeFriends(ctx, nk, payload, function (call) {
        const other = otherOf(nk, call.data.userId);
        if (other === null || edge(nk, call.user, other.userId) !== INVITED)
            return "NOT_FOUND";
        if (call.data.accept !== true)
            nk.friendsDelete(call.user, ctx.username || "", [other.userId], []);
        else if (!bothHaveRoom(nk, call.user, other.userId))
            return "FULL";
        else
            nk.friendsAdd(call.user, ctx.username || "", [other.userId], [], {});
        return "";
    });
}

function rpcFriendRemove(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeFriends(ctx, nk, payload, function (call) {
        const other = otherOf(nk, call.data.userId);
        if (other === null)
            return "NOT_FOUND";
        const mine = edge(nk, call.user, other.userId);
        if (mine === FRIEND || mine === ASKED || mine === INVITED)
            nk.friendsDelete(call.user, ctx.username || "", [other.userId], []);
        return "";
    });
}

function rpcFriendBlock(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeFriends(ctx, nk, payload, function (call) {
        const other = otherOf(nk, call.data.userId);
        if (other === null)
            return "NOT_FOUND";
        if (other.userId === call.user)
            return "SELF";
        if (edge(nk, call.user, other.userId) !== BLOCKED)
            nk.friendsBlock(call.user, ctx.username || "", [other.userId], []);
        return "";
    });
}

function rpcFriendUnblock(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    return changeFriends(ctx, nk, payload, function (call) {
        const other = otherOf(nk, call.data.userId);
        if (other === null)
            return "NOT_FOUND";
        if (edge(nk, call.user, other.userId) === BLOCKED)
            nk.friendsDelete(call.user, ctx.username || "", [other.userId], []);
        return "";
    });
}
