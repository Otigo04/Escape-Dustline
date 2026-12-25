// Who is calling, and may they? Every RPC except hello starts with enter().

interface Call {
    error: string;
    user: string;
    opId: string;
    clientVersion: string;
    device: string;
    data: any;
    flags: Flags;
}

function refuse(code: string): Call {
    return { error: code, user: "", opId: "", clientVersion: "", device: "", data: {}, flags: flagsFrom(null) };
}

// The device this session was signed in with. beforeAuthenticateDevice put it into the token, a client cannot change it.
function deviceOf(ctx: nkruntime.Context): string {
    return (ctx.vars && ctx.vars["device"]) || "";
}

// The active device and the marks of an account, in one read.
function stateOf(nk: nkruntime.Nakama, user: string): { device: string, flags: Flags } {
    let device = "", flags: any = null;
    nk.storageRead([{ collection: "session", key: "device", userId: user }, { collection: "flags", key: "main", userId: user }]).forEach(function (o) {
        if (o.collection === "session")
            device = o.value.id;
        else
            flags = o.value;
    });
    return { device: device, flags: flagsFrom(flags) };
}

// Same order as FakeServer.Handle: banned, device, maintenance, then the request itself.
function enter(ctx: nkruntime.Context, nk: nkruntime.Nakama, payload: string): Call {
    if (!ctx.userId)
        return refuse("NOT_SIGNED_IN");
    limit(nk, "calls/" + ctx.userId, 240);
    const device = deviceOf(ctx);
    const state = stateOf(nk, ctx.userId);
    if (state.flags.bannedUntil > serverTime())
        return refuse("BANNED");
    if (state.device === "" && isErased(nk, ctx.userId))
        return refuse("DELETED");
    if (device === "" || state.device !== device)
        return refuse("OTHER_DEVICE");
    if (serviceOf(nk).maintenance !== "" && !state.flags.tester)
        return refuse("MAINTENANCE");
    const request = parseRequest(payload);
    if (request === null)
        return refuse("BAD_INPUT");
    return { error: "", user: ctx.userId, opId: request.opId, clientVersion: request.clientVersion, device: device, data: request.data, flags: state.flags };
}

// At most so many a minute, then HTTP 429. Counts in memory: a restart forgets it, which does no harm.
function limit(nk: nkruntime.Nakama, what: string, perMinute: number): void {
    const key = "limit/" + what + "/" + Math.floor(serverTime() / 60);
    const count = Number(nk.localcacheGet(key, "0")) + 1;
    nk.localcachePut(key, String(count), 60);
    if (count > perMinute)
        throw { message: "TOO_MANY", code: nkruntime.Codes.RESOURCE_EXHAUSTED } as nkruntime.Error;
}

// hello: from now on only this device may play. Version and platform are what the portal shows.
function takeOver(ctx: nkruntime.Context, nk: nkruntime.Nakama, user: string, request: RpcRequest): void {
    const platform = typeof request.data.platform === "string" ? request.data.platform.substring(0, 40) : "";
    nk.storageWrite([secret("session", "device", user, { id: deviceOf(ctx), since: serverTime(), version: request.clientVersion, platform: platform })]);
}
