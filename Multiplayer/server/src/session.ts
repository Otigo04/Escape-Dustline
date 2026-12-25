// Who is calling, and may they? Every RPC except hello starts with enter().

interface Call {
    error: string;
    user: string;
    opId: string;
    clientVersion: string;
    device: string;
    data: any;
}

function refuse(code: string): Call {
    return { error: code, user: "", opId: "", clientVersion: "", device: "", data: {} };
}

// The device this session was signed in with. beforeAuthenticateDevice put it into the token, a client cannot change it.
function deviceOf(ctx: nkruntime.Context): string {
    return (ctx.vars && ctx.vars["device"]) || "";
}

// Same order as FakeServer.Handle: device, maintenance, then the request itself. Nakama keeps banned accounts out before that.
function enter(ctx: nkruntime.Context, nk: nkruntime.Nakama, payload: string): Call {
    if (!ctx.userId)
        return refuse("NOT_SIGNED_IN");
    limit(nk, "calls/" + ctx.userId, 240);
    const device = deviceOf(ctx);
    const active = readOne(nk, "session", "device", ctx.userId);
    if (device === "" || !active || active.value.id !== device)
        return refuse("OTHER_DEVICE");
    if (ctx.env["MAINTENANCE"])
        return refuse("MAINTENANCE");
    const request = parseRequest(payload);
    if (request === null)
        return refuse("BAD_INPUT");
    return { error: "", user: ctx.userId, opId: request.opId, clientVersion: request.clientVersion, device: device, data: request.data };
}

// At most so many a minute, then HTTP 429. Counts in memory: a restart forgets it, which does no harm.
function limit(nk: nkruntime.Nakama, what: string, perMinute: number): void {
    const key = "limit/" + what + "/" + Math.floor(serverTime() / 60);
    const count = Number(nk.localcacheGet(key, "0")) + 1;
    nk.localcachePut(key, String(count), 60);
    if (count > perMinute)
        throw { message: "TOO_MANY", code: nkruntime.Codes.RESOURCE_EXHAUSTED } as nkruntime.Error;
}

// hello: from now on only this device may play.
function takeOver(ctx: nkruntime.Context, nk: nkruntime.Nakama, user: string): void {
    const device = deviceOf(ctx);
    const active = readOne(nk, "session", "device", user);
    if (!active || active.value.id !== device)
        nk.storageWrite([secret("session", "device", user, { id: device, since: serverTime() })]);
}
