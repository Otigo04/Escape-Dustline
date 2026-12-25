// First call after sign-in: server time, required version, maintenance and the player's code.
function rpcHello(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    if (!ctx.userId)
        return failure("NOT_SIGNED_IN");
    const request = parseRequest(payload);
    if (request === null)
        return failure("BAD_INPUT");

    if (isErased(nk, ctx.userId))
        return failure("DELETED");
    const account = nk.accountGetId(ctx.userId);
    const flags = stateOf(nk, ctx.userId).flags;
    if (account.disableTime || flags.bannedUntil > serverTime())
        return failure("BANNED");
    const service = serviceOf(nk);
    takeOver(ctx, nk, ctx.userId, request);
    setPresence(nk, ctx.userId, "", "");
    return success({
        minVersion: service.minVersion,
        // testers may play while the others wait
        maintenance: flags.tester ? "" : service.maintenance,
        playerCode: "#" + account.user.username,
        name: account.user.displayName || "",
        features: featuresFor(service, flags.tester),
        // 0, or when the account will be deleted as the player asked
        deleteAt: deleteAtOf(nk, ctx.userId)
    });
}
