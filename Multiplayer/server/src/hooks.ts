// Clients may sign in, refresh their session and call our RPCs. Every other door of Nakama is closed here and
// opened on purpose by the phase that needs it (Plan 0, rule 4).

function closed(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, request: any): any {
    throw { message: "CLOSED", code: nkruntime.Codes.PERMISSION_DENIED } as nkruntime.Error;
}

function closedRealtime(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, envelope: any): any {
    throw { message: "CLOSED", code: nkruntime.Codes.PERMISSION_DENIED } as nkruntime.Error;
}

// Guest sign-in. The app sends a GUID it made up itself. The username is never the client's choice: it is the player code.
// Nakama ignores it when the account exists already.
function beforeAuthenticateDevice(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama,
    request: nkruntime.AuthenticateDeviceRequest): nkruntime.AuthenticateDeviceRequest {
    if (!request.account || !isGuid(request.account.id))
        throw { message: "BAD_DEVICE_ID", code: nkruntime.Codes.INVALID_ARGUMENT } as nkruntime.Error;
    // Several phones behind one address are normal, hundreds of accounts a minute are not.
    limit(nk, "signin/" + (ctx.clientIp || ""), 60);

    let code = drawCode(Math.random);
    for (let i = 0; i < 5 && nk.usersGetUsername([code]).length > 0; i++)
        code = drawCode(Math.random);
    request.username = code;
    // Goes into the session token, so every later call shows which device it comes from.
    request.account.vars = { device: (request.account.id as string).replace(/-/g, "").toLowerCase() };
    return request;
}
