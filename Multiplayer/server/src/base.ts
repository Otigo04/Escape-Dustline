// What a visitor sees of somebody's camp. Taken from the save when asked for, field by field: whatever is not named here never leaves the server.

function pick(from: any, names: string[]): any {
    const to: any = {};
    if (from && typeof from === "object")
        names.forEach(function (n) { if (typeof from[n] === "string" || typeof from[n] === "number" || typeof from[n] === "boolean") to[n] = from[n]; });
    return to;
}

function pickAll(list: any, names: string[]): any[] {
    return Array.isArray(list) ? list.slice(0, 2000).map(function (x) { return pick(x, names); }) : [];
}

// A save file with nothing in it but the camp and the looks of its owner, so the game can load it like any other.
function publicSave(save: any): any {
    return {
        version: typeof save.version === "number" ? save.version : 1,
        placed: pickAll(save.placed, ["uid", "definitionId", "x", "z", "rotation"]),
        buildings: pickAll(save.buildings, ["id", "level"]),
        quarters: pickAll(save.quarters, ["id", "x", "z"]),
        equipment: pickAll(save.equipment, ["slot", "itemId"]),
        appearance: pick(save.appearance, ["skinTone", "hairColor", "hair", "hat", "top", "pants", "backpack"])
    };
}

function rpcBaseGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const other = otherOf(nk, call.data.userId);
    // strangers and the blocked learn nothing, not even that the account exists
    if (other === null || edge(nk, other.userId, call.user) === BLOCKED
        || (edge(nk, call.user, other.userId) !== FRIEND && !sameClan(nk, call.user, other.userId)))
        return failure("NOT_FOUND");
    const found = readOne(nk, "save", "main", other.userId);
    if (!found)
        return failure("NOT_FOUND");
    const save = JSON.parse(found.value.json);
    return success({
        userId: other.userId, name: other.displayName || "", code: "#" + other.username, level: levelFor(save.totalXp, save.xpCurve),
        updatedAt: found.value.savedAt, json: JSON.stringify(publicSave(save))
    });
}
