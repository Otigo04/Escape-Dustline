// Pure rules without Nakama, covered by test/unit.test.mjs.
// All files share one global scope: Nakama loads a single script and finds handlers by their global name.

// Same alphabet and length as Assets/_Project/Scripts/Profile/PlayerCode.cs. Never change one without the other.
const CODE_ALPHABET = "BCDFGHJKMNPQRSTVWXYZ23456789";
const CODE_LENGTH = 6;

// A player code without the leading #. Kept as the Nakama username, so the database guarantees it is unique.
function drawCode(random: () => number): string {
    let code = "";
    for (let i = 0; i < CODE_LENGTH; i++)
        code += CODE_ALPHABET.charAt(Math.floor(random() * CODE_ALPHABET.length));
    return code;
}

// With or without dashes: the game writes GUIDs without.
function isGuid(text: any): boolean {
    return typeof text === "string" && /^([0-9a-f]{32}|[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i.test(text);
}

function isVersion(text: any): boolean {
    return typeof text === "string" && /^\d{1,4}(\.\d{1,4}){1,3}$/.test(text);
}

interface RpcRequest {
    opId: string;
    clientVersion: string;
    data: any;
}

// Reads the envelope of Plan 0, section 5. Null if it is malformed. A missing opId is fine for calls that only read.
function parseRequest(payload: any): RpcRequest | null {
    let raw: any;
    try {
        raw = JSON.parse(payload);
    } catch (e) {
        return null;
    }
    if (raw === null || typeof raw !== "object" || Array.isArray(raw))
        return null;
    if (raw.opId !== undefined && raw.opId !== null && raw.opId !== "" && !isGuid(raw.opId))
        return null;
    if (!isVersion(raw.clientVersion))
        return null;
    const data = raw.data === undefined || raw.data === null ? {} : raw.data;
    if (typeof data !== "object" || Array.isArray(data))
        return null;
    return { opId: raw.opId || "", clientVersion: raw.clientVersion, data: data };
}

function serverTime(): number {
    return Math.floor(Date.now() / 1000);
}

function success(data: any): string {
    return JSON.stringify({ ok: true, serverTime: serverTime(), data: data });
}

// RELOAD: no other device plays, the portal changed something. The game says hello again and fetches its save. Older games only know
// OTHER_DEVICE and ask the player to press "Play here".
function failure(code: string): string {
    if (code === "RELOAD")
        return JSON.stringify({ ok: false, code: "OTHER_DEVICE", reason: "RELOAD", serverTime: serverTime() });
    return JSON.stringify({ ok: false, code: code, serverTime: serverTime() });
}
