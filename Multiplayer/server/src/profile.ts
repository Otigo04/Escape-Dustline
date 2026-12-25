// A tidy name, or null. Names need not be unique. No < and >: the game would read them as text formatting.
function cleanName(name: any, max: number): string | null {
    if (typeof name !== "string")
        return null;
    const tidy = name.trim();
    if (tidy.length < 3 || tidy.length > max || hasBadWord(tidy, true) || hasContact(tidy))
        return null;
    return /[<>\u0000-\u001f\u007f-\u009f\u00ad\u200b-\u200f\u2028-\u202e\u2060-\u206f\ufeff]|\s\s/.test(tidy) ? null : tidy;
}

function rpcProfileSetName(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const name = cleanName(call.data.name, 16);
    if (name === null)
        return failure("NAME_REJECTED");
    nk.accountUpdateId(call.user, null, name);
    return success({ name: name });
}
