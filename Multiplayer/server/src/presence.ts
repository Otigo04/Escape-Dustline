// Who is online and where. Lives in memory only: the game repeats presence_set while it runs, and who falls silent is offline.

const ONLINE_SECONDS = 150;

interface Presence {
    state: string;
    map: string;
    since: number;
}

function cleanPresence(data: any): { state: string, map: string } | null {
    const map = data.map === undefined || data.map === null ? "" : data.map;
    if (["camp", "shop", "raid"].indexOf(data.state) < 0 || typeof map !== "string" || !/^[A-Za-z0-9_\- ]{0,40}$/.test(map))
        return null;
    return { state: data.state, map: data.state === "raid" ? map : "" };
}

// An empty state only says "online". It does not overwrite what is known.
function setPresence(nk: nkruntime.Nakama, user: string, state: string, map: string): void {
    const old = presenceOf(nk, user);
    const same = old !== null && (state === "" || (old.state === state && old.map === map));
    const next: Presence = same ? old as Presence : { state: state, map: map, since: serverTime() };
    // as text: the cache is shared between script engines, which must not share objects
    nk.localcachePut("presence/" + user, JSON.stringify(next), ONLINE_SECONDS);
}

function presenceOf(nk: nkruntime.Nakama, user: string): Presence | null {
    const text = nk.localcacheGet("presence/" + user, "");
    return text ? JSON.parse(text) : null;
}

function rpcPresenceSet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const at = cleanPresence(call.data);
    if (at === null)
        return failure("BAD_INPUT");
    setPresence(nk, call.user, at.state, at.map);
    // only the number: a whole save every 20 seconds would be a lot to read
    const save = nk.sqlQuery("select value->>'rev' as rev from storage where collection = 'save' and key = 'main' and user_id = $1::uuid", [call.user])[0];
    return success({ banner: bannerOf(nk), saveRev: save ? Number(save.rev) : 0, tradeRev: tradeRev(nk) });
}

// What others may know of a player without reading the whole save: written with every upload.
function cardOf(user: string, json: string, now: number): nkruntime.StorageWriteRequest {
    const save = JSON.parse(json);
    const stats = save.stats || {}, n = function (x: any): number { return typeof x === "number" && isFinite(x) ? Math.floor(x) : 0; };
    return secret("card", "main", user, {
        level: levelFor(save.totalXp, save.xpCurve), lastSeen: now, mail: mailStates(save), coins: n(save.coins), crystals: n(save.crystals),
        raids: n(stats.raids), kills: n(stats.scavengerKills) + n(stats.raiderKills) + n(stats.bossKills)
    });
}

// Same curves as PlayerProfile.XpForLevel and OldXpForLevel (SaveData.xpCurve 0) in the game.
function levelFor(totalXp: any, curve: any): number {
    let left = typeof totalXp === "number" ? totalXp : 0;
    let level = 1;
    for (; level < 50; level++) {
        const step = level - 1;
        const need = curve ? 500 + 400 * step + 22 * step * step : 350 + 160 * step + 18 * step * step;
        if (left < need)
            break;
        left -= need;
    }
    return level;
}
