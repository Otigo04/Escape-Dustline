// The save of a player in the cloud. Same rules as FakeServer in Assets/_Project/Scripts/Online/FakeBackend.cs.

const MAX_SAVE = 512 * 1024;
const KEEP_OPS = 20;
const KEEP_DAYS = 7;
const KEEP_REPLACED = 5;
const KEEP_ADMIN = 20;

interface StoredSave {
    rev: number;
    saveVersion: number;
    clientVersion: string;
    savedAt: number;
    deviceId: string;
    json: string;
    // the last uploads with their answer: one that is repeated must not count twice
    ops: { id: string, rev: number }[];
}

// The code to refuse an upload with, or "" if it may replace the current save.
function checkSave(current: StoredSave | null, put: any): string {
    if (!isCount(put.baseRev) || !isCount(put.saveVersion) || typeof put.json !== "string" || put.json === "")
        return "BAD_INPUT";
    if (put.json.length > MAX_SAVE)
        return "TOO_BIG";
    const progress = progressOf(put.json);
    if (progress === null)
        return "BAD_INPUT";
    if (put.baseRev !== (current ? current.rev : 0))
        return "CONFLICT";
    if (put.replace !== true && current && progress < Math.floor((progressOf(current.json) || 0) / 2))
        return "PROGRESS_LOST";
    return "";
}

function isCount(x: any): boolean {
    return typeof x === "number" && isFinite(x) && Math.floor(x) === x && x >= 0 && x <= 2147483647;
}

// Null if the text is no save at all.
function progressOf(json: string): number | null {
    try {
        const save = JSON.parse(json);
        if (save === null || typeof save !== "object" || Array.isArray(save))
            return null;
        return typeof save.totalXp === "number" ? save.totalXp : 0;
    } catch (e) {
        return null;
    }
}

function answerOf(save: StoredSave | null, opId: string): number | null {
    if (save && opId !== "")
        for (let i = 0; i < save.ops.length; i++)
            if (save.ops[i].id === opId)
                return save.ops[i].rev;
    return null;
}

function dayOf(seconds: number): string {
    return new Date(seconds * 1000).toISOString().substring(0, 10);
}

// Where the current save goes before a new one takes its place: one copy a day, and one whenever the player gives it up.
function historyKey(current: StoredSave, now: number, replace: boolean): string | null {
    if (replace)
        return "replaced-" + ("000000000" + current.rev).slice(-10);
    return dayOf(current.savedAt) !== dayOf(now) ? "day-" + dayOf(current.savedAt) : null;
}

// Names sort by age, the oldest beyond the limit go.
function outdated(keys: string[]): string[] {
    const over = function (prefix: string, keep: number): string[] {
        const own = keys.filter(function (k) { return k.indexOf(prefix) === 0; }).sort();
        return own.slice(0, Math.max(0, own.length - keep));
    };
    return over("day-", KEEP_DAYS).concat(over("replaced-", KEEP_REPLACED), over("admin-", KEEP_ADMIN));
}

function secret(collection: string, key: string, userId: string, value: any, version?: string): nkruntime.StorageWriteRequest {
    const write: nkruntime.StorageWriteRequest = { collection: collection, key: key, userId: userId, value: value, permissionRead: 0, permissionWrite: 0 };
    if (version !== undefined)
        write.version = version;
    return write;
}

function readOne(nk: nkruntime.Nakama, collection: string, key: string, userId: string): nkruntime.StorageObject | null {
    const found = nk.storageRead([{ collection: collection, key: key, userId: userId }]);
    return found.length > 0 ? found[0] : null;
}

function rpcSaveGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);

    const found = readOne(nk, "save", "main", call.user);
    if (!found)
        return success({ rev: 0, saveVersion: 0, savedAt: 0, json: "", byAdmin: false });
    const save = found.value as StoredSave;
    return success({ rev: save.rev, saveVersion: save.saveVersion, savedAt: save.savedAt, json: save.json, byAdmin: save.deviceId === "admin" });
}

function rpcSavePut(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);

    const put = call.data;
    const found = readOne(nk, "save", "main", call.user);
    const current = found ? found.value as StoredSave : null;
    const answered = answerOf(current, call.opId);
    if (answered !== null)
        return success({ rev: answered });

    const now = serverTime();
    const refused = checkSave(current, put);
    if (refused !== "") {
        // kept for support: was it a bug or somebody trying?
        if (refused === "PROGRESS_LOST")
            nk.storageWrite([secret("save_refused", "last", call.user, { at: now, clientVersion: call.clientVersion, deviceId: call.device, json: put.json })]);
        return failure(refused);
    }

    const rev = put.baseRev + 1;
    const ops = current ? current.ops.slice() : [];
    if (call.opId !== "")
        ops.push({ id: call.opId, rev: rev });
    const next: StoredSave = { rev: rev, saveVersion: put.saveVersion, clientVersion: call.clientVersion, savedAt: now, deviceId: call.device,
        json: put.json, ops: ops.slice(-KEEP_OPS) };

    // One transaction. The version makes sure that nobody else wrote in between, "*" that there is none yet.
    const writes = [secret("save", "main", call.user, next, found ? found.version : "*")];
    writes.push(cardOf(call.user, put.json, now));
    const copy = current ? historyKey(current, now, put.replace === true) : null;
    if (copy !== null)
        writes.push(secret("save_history", copy, call.user, current));
    const suspect = put.replace === true || !current ? null : suspectOf(nk, call.user, current, put.json, now);
    if (suspect !== null)
        writes.push(suspect);
    try {
        nk.storageWrite(writes);
    } catch (e) {
        const other = readOne(nk, "save", "main", call.user);
        if ((other ? other.version : "") === (found ? found.version : ""))
            throw e;
        // the same upload, sent twice at once, or really somebody else's
        const twin = answerOf(other ? other.value as StoredSave : null, call.opId);
        return twin !== null ? success({ rev: twin }) : failure("CONFLICT");
    }

    if (copy !== null) {
        const keys = (nk.storageList(call.user, "save_history", 100).objects || []).map(function (o) { return o.key; });
        const old = outdated(keys);
        if (old.length > 0)
            nk.storageDelete(old.map(function (key) { return { collection: "save_history", key: key, userId: call.user }; }));
    }
    return success({ rev: rev });
}
