// First call after sign-in: server time, required version, maintenance and the player's code.
function rpcHello(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    if (!ctx.userId)
        return failure("NOT_SIGNED_IN");
    if (parseRequest(payload) === null)
        return failure("BAD_INPUT");

    const account = nk.accountGetId(ctx.userId);
    if (account.disableTime)
        return failure("BANNED");
    const user = account.user;
    takeOver(ctx, nk, ctx.userId);
    setPresence(nk, ctx.userId, "", "");
    return success({
        minVersion: ctx.env["MIN_VERSION"] || "0.0.0",
        maintenance: ctx.env["MAINTENANCE"] || "",
        playerCode: "#" + user.username,
        name: user.displayName || "",
        features: []
    });
}
