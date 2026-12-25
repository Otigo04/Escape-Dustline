// The owner changes a save: small steps, never a whole save. Works like putting a copy back: the old state is kept, the game has to say
// hello again and takes the new one. Not while the player is in a raid, that raid would count as lost.

const NUMBERS: { [name: string]: number } = {
    coins: 2000000000, crystals: 10000000, totalXp: 100000000, renownLevel: 1000, builders: 5
};
const GRIDS = ["stash", "backpack", "safeBox"];
const MAX_LEVEL = 50;
const MAX_BUILDING = 10;
// Highest rank per trader (TraderLevelGates) and the share of the skill curve (PlayerSkills.share).
const TRADERS: { [id: string]: number } = { weapon_dealer: 5, armor_dealer: 4, quartermaster: 4, scrap_dealer: 4 };
const SKILLS: { [name: string]: number } = { searching: 1, marksmanship: 0.5, reloading: 0.3, throwing: 0.3 };

// Total XP somebody has who just reached this level, on the current curve (PlayerProfile.XpForLevel).
function xpAtLevel(level: number): number {
    let sum = 0;
    for (let step = 0; step < level - 1; step++)
        sum += 500 + 400 * step + 22 * step * step;
    return sum;
}

// The same for a skill that grows by use (PlayerSkills.XpForLevel).
function skillXpAt(name: string, level: number): number {
    let sum = 0;
    for (let step = 0; step < level - 1; step++)
        sum += Math.round((600 + 500 * step + 350 * step * step) * SKILLS[name]);
    return sum;
}

function gridOf(save: any, where: any): any[] | null {
    if (GRIDS.indexOf(where) >= 0)
        return Array.isArray(save[where]) ? save[where] : null;
    const box = typeof where === "string" && where.indexOf("case:") === 0 && Array.isArray(save.cases) ? save.cases.filter(function (c: any) { return c.id === where.substring(5); })[0] : null;
    return box && Array.isArray(box.cells) ? box.cells : null;
}

function byId(list: any, id: any): any {
    return Array.isArray(list) ? list.filter(function (x: any) { return x && x.id === id; })[0] || null : null;
}

// Does one step to the save. The answer is the line for the log, or null if the step makes no sense.
function editStep(save: any, s: any): string | null {
    switch (s && s.do) {
        case "set": {
            if (!Object.prototype.hasOwnProperty.call(NUMBERS, s.what) || !isCount(s.value) || s.value > NUMBERS[s.what])
                return null;
            const before = save[s.what] || 0;
            save[s.what] = s.value;
            if (s.what === "totalXp")
                save.xpCurve = 1;
            return s.what + " " + before + " > " + s.value;
        }
        case "level": {
            if (!isCount(s.value) || s.value < 1 || s.value > MAX_LEVEL)
                return null;
            const before = levelFor(save.totalXp, save.xpCurve);
            save.totalXp = xpAtLevel(s.value);
            save.xpCurve = 1;
            return "level " + before + " > " + s.value;
        }
        case "item": {
            // the place and the item have to fit, so a list that is out of date hits nothing else
            const grid = gridOf(save, s.where), cell = grid && isCount(s.index) ? grid[s.index] : null;
            if (!grid || !cell || cell.itemId !== s.itemId || !isCount(s.count) || s.count > 9999)
                return null;
            const before = cell.count;
            if (s.count === 0)
                grid[s.index] = null;
            else
                cell.count = s.count;
            return s.itemId + " (" + s.where + ") " + before + " > " + s.count;
        }
        case "unequip": {
            const worn = Array.isArray(save.equipment) ? save.equipment : [];
            const left = worn.filter(function (e: any) { return e.slot !== s.slot; });
            if (left.length === worn.length)
                return null;
            save.equipment = left;
            return "removed worn " + s.slot;
        }
        case "repair": {
            let n = 0;
            const mend = function (list: any): void { if (Array.isArray(list)) list.forEach(function (c: any) { if (c && c.wear > 0) { c.wear = 0; n++; } }); };
            mend(save.equipment);
            GRIDS.forEach(function (g) { mend(save[g]); });
            return "repaired " + n;
        }
        case "key": {
            const key = byId(save.keyRing, s.id);
            if (!key || !isCount(s.uses) || s.uses > 99)
                return null;
            const before = key.uses;
            key.uses = s.uses;
            save.keyRing = save.keyRing.filter(function (k: any) { return k.uses > 0; });
            return "key " + s.id + " " + before + " > " + s.uses;
        }
        case "building": {
            if (BUILDING_IDS.indexOf(s.id) < 0 || !isCount(s.level) || s.level < 1 || s.level > MAX_BUILDING)
                return null;
            if (!Array.isArray(save.buildings))
                save.buildings = [];
            let b = byId(save.buildings, s.id);
            if (!b)
                save.buildings.push(b = { id: s.id, level: 1, startAt: 0, readyAt: 0 });
            const before = b.level;
            b.level = s.level;
            b.startAt = b.readyAt = 0;
            return s.id + " " + before + " > " + s.level;
        }
        case "finish": {
            // ready since long ago: the game completes them by itself on the next look
            let n = 0;
            [save.buildings, save.crafting].forEach(function (list) { if (Array.isArray(list)) list.forEach(function (x: any) { if (x && x.readyAt > 0) { x.startAt = 0; x.readyAt = 1; n++; } }); });
            return "finished " + n;
        }
        case "map": {
            if (MAP_IDS.indexOf(s.id) < 0 || typeof s.open !== "boolean")
                return null;
            const open = (Array.isArray(save.unlockedMaps) ? save.unlockedMaps : []).filter(function (m: any) { return m !== s.id; });
            save.unlockedMaps = s.open ? open.concat(s.id) : open;
            return "map " + s.id + (s.open ? " open" : " by level");
        }
        case "skill": {
            // a save from before the current curve: the game converts all four at once when it loads
            if (!Object.prototype.hasOwnProperty.call(SKILLS, s.what) || !isCount(s.value) || s.value < 1 || s.value > 10 || !(save.skillCurve >= 1))
                return null;
            save[s.what + "Xp"] = skillXpAt(s.what, s.value);
            return s.what + " level " + s.value;
        }
        case "trader": {
            if (!Object.prototype.hasOwnProperty.call(TRADERS, s.id) || !isCount(s.level) || s.level < 1 || s.level > TRADERS[s.id])
                return null;
            if (!Array.isArray(save.traders))
                save.traders = [];
            let t = byId(save.traders, s.id);
            if (!t)
                save.traders.push(t = { id: s.id, level: 1, restock: 0, sold: [] });
            const before = t.level, stats = save.stats || {};
            t.level = s.level;
            // the tasks for the next rank count from now on (TraderProgress.CountFrom)
            t.baseExtractions = stats.extractions || 0;
            t.baseSearched = stats.containersSearched || 0;
            t.baseKills = (stats.scavengerKills || 0) + (stats.raiderKills || 0) + (stats.bossKills || 0);
            t.baseRaiders = stats.raiderKills || 0;
            t.baseBosses = stats.bossKills || 0;
            t.baseBodies = stats.bodiesSearched || 0;
            t.baseGrenades = stats.grenadesThrown || 0;
            t.baseLootValue = stats.lootValue || 0;
            return "trader " + s.id + " " + before + " > " + s.level;
        }
        case "tree_reset":
            save.treeRanks = (Array.isArray(save.treeRanks) ? save.treeRanks : []).map(function () { return 0; });
            return "skill tree reset";
        case "premium":
            if (!save.seasonPass || !save.seasonPass.seasonId || save.seasonPass.premium)
                return null;
            save.seasonPass.premium = true;
            save.seasonPass.premiumSource = "grant";
            return "premium pass";
        case "tutorial":
            save.tutorialDone = save.arrivalSeen = true;
            return "tutorial done";
    }
    return null;
}

// Puts a new save in place of the current one. The answer is a code, "" is fine.
function replaceSave(nk: nkruntime.Nakama, call: AdminCall, id: string, found: nkruntime.StorageObject, from: { json: string, saveVersion: number, clientVersion: string }, action: string, before: any, after: any): string {
    const now = serverTime(), current = found.value as StoredSave;
    const next: StoredSave = { rev: current.rev + 1, saveVersion: from.saveVersion, clientVersion: from.clientVersion, savedAt: now, deviceId: "admin", json: from.json, ops: current.ops };
    try {
        nk.storageWrite([
            secret("save", "main", id, next, found.version),
            secret("save_history", "admin-" + ("000000000" + current.rev).slice(-10), id, current),
            cardOf(id, from.json, now),
            // The game has to say hello again and then finds the new save. Otherwise it would go on with its own.
            secret("session", "device", id, { id: "", since: now }),
            logLine(nk, call, action, id, before, after)
        ]);
        return "";
    } catch (e) {
        // the player saved in this very moment
        const other = readOne(nk, "save", "main", id);
        if (other && other.version !== found.version)
            return "BUSY";
        throw e;
    }
}

function inRaid(nk: nkruntime.Nakama, user: string): boolean {
    const p = presenceOf(nk, user);
    return p !== null && p.state === "raid";
}

function rpcAdminSaveEdit(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "edit", true);
    if (call.error)
        return failure(call.error);
    const id = call.data.userId, steps = call.data.steps;
    if (!isGuid(id) || !Array.isArray(steps) || steps.length < 1 || steps.length > 100)
        return failure("BAD_INPUT");
    const found = readOne(nk, "save", "main", id);
    if (!found)
        return failure("NOT_FOUND");
    if (found.value.rev !== call.data.rev)
        return failure("BUSY");
    if (inRaid(nk, id))
        return failure("IN_RAID");
    const save = JSON.parse(found.value.json), done: string[] = [];
    for (let i = 0; i < steps.length; i++) {
        const line = editStep(save, steps[i]);
        if (line === null)
            return failure("BAD_INPUT");
        done.push(line);
    }
    // removed items left a hole, so that the places of the others stayed right until here
    const pack = function (list: any[]): any[] { return list.filter(function (c) { return c !== null; }); };
    GRIDS.forEach(function (g) { if (Array.isArray(save[g])) save[g] = pack(save[g]); });
    if (Array.isArray(save.cases))
        save.cases.forEach(function (c: any) { if (c && Array.isArray(c.cells)) c.cells = pack(c.cells); });
    const json = JSON.stringify(save);
    if (json.length > MAX_SAVE)
        return failure("TOO_BIG");
    const refused = replaceSave(nk, call, id, found, { json: json, saveVersion: found.value.saveVersion, clientVersion: found.value.clientVersion }, "save_edit", { rev: found.value.rev }, { rev: found.value.rev + 1, steps: done });
    return refused ? failure(refused) : success({ rev: found.value.rev + 1, done: done });
}

// One copy as a whole, to compare it with the current save.
function rpcAdminCopyGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "view", false);
    if (call.error)
        return failure(call.error);
    const d = call.data, found = isGuid(d.userId) && typeof d.copy === "string" ? readOne(nk, d.copy === "refused" ? "save_refused" : "save_history", d.copy === "refused" ? "last" : d.copy, d.userId) : null;
    return found ? success({ json: found.value.json, savedAt: found.value.savedAt || found.value.at }) : failure("NOT_FOUND");
}

// What the admins want to remember about a player. The player never sees it.
function rpcAdminNoteSet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "note", false);
    if (call.error)
        return failure(call.error);
    const user = otherOf(nk, call.data.userId), text = typeof call.data.text === "string" ? call.data.text.trim() : null;
    if (user === null)
        return failure("NOT_FOUND");
    if (text === null || text.length > 2000)
        return failure("BAD_INPUT");
    nk.storageWrite([secret("admin_note", "main", user.userId, { text: text, by: call.admin, at: serverTime() })]);
    return success({});
}

// Everything the server has about a player, for a request under data protection law.
function rpcAdminAccountExport(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "delete", true);
    if (call.error)
        return failure(call.error);
    const user = otherOf(nk, call.data.userId);
    if (user === null)
        return failure("NOT_FOUND");
    const all = nk.accountExportId(user.userId);
    nk.storageWrite([logLine(nk, call, "account_export", user.userId, null, null)]);
    return success({ json: all });
}

function rpcAdminUserList(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "admins", false);
    if (call.error)
        return failure(call.error);
    const rows = nk.sqlQuery("select s.key as name, s.value->>'role' as role, s.value->>'disabled' as disabled, extract(epoch from s.create_time)::bigint as created,"
        + " (select max((l.value->>'at')::bigint) from storage l where l.collection = 'admin_log' and l.value->>'admin' = s.key) as last from storage s where s.collection = 'admin_users' order by s.key");
    return success({ admins: rows.map(function (r) { return { name: r.name, role: r.role, disabled: r.disabled === "true", created: Number(r.created), lastAction: Number(r.last) || 0 }; }) });
}

// Another role, or the access withdrawn or given back. New admins are made on the server's command line, where they choose their password.
function rpcAdminUserChange(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "admins", true);
    if (call.error)
        return failure(call.error);
    const d = call.data, found = isAdminName(d.name) ? readOne(nk, "admin_users", d.name, SYSTEM) : null;
    if (!found)
        return failure("NOT_FOUND");
    // so that nobody locks the last owner out
    if (d.name === call.admin)
        return failure("SELF");
    if (!Object.prototype.hasOwnProperty.call(ROLES, d.role) || typeof d.disabled !== "boolean")
        return failure("BAD_INPUT");
    const u = found.value, before = { role: u.role, disabled: u.disabled === true };
    u.role = d.role;
    u.disabled = d.disabled;
    nk.storageWrite([secret("admin_users", d.name, SYSTEM, u, found.version), logLine(nk, call, "admin_user", d.name, before, { role: u.role, disabled: u.disabled })]);
    return success({});
}

// A line across the running game. It comes with the answer to presence_set, so within a minute.
interface Banner { id: string; text: string; until: number; }

function bannerOf(nk: nkruntime.Nakama): Banner {
    const none: Banner = { id: "", text: "", until: 0 };
    let text = nk.localcacheGet("banner", "");
    if (!text) {
        const found = readOne(nk, "service", "banner", SYSTEM);
        text = JSON.stringify(found ? found.value : none);
        nk.localcachePut("banner", text, 30);
    }
    const banner = JSON.parse(text);
    return banner.until > serverTime() ? banner : none;
}

function rpcAdminBanner(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "service", true);
    if (call.error)
        return failure(call.error);
    const d = call.data, text = d.text === "" ? "" : textOf(d.text, 1, 90);
    if (text === null || text.indexOf("\n") >= 0 || (text !== "" && (!isCount(d.minutes) || d.minutes < 1 || d.minutes > 1440)))
        return failure("BAD_INPUT");
    const banner: Banner = { id: nk.uuidv4(), text: text, until: text === "" ? 0 : serverTime() + d.minutes * 60 };
    nk.storageWrite([secret("service", "banner", SYSTEM, banner), logLine(nk, call, "banner", "", null, { text: text, minutes: d.minutes || 0 })]);
    nk.localcachePut("banner", JSON.stringify(banner), 30);
    return success(banner);
}

// The numbers of the last 24 hours, kept for the curves in the portal. Written by the nightly run.
function writeDay(nk: nkruntime.Nakama): void {
    const n = nk.sqlQuery("select (select count(*) from users where id <> '" + SYSTEM + "') as players,"
        + " (select count(*) from storage where collection = 'session' and key = 'device' and update_time > now() - interval '24 hours') as active,"
        + " coalesce(sum((value->>'coins')::numeric), 0)::text as coins, coalesce(sum((value->>'crystals')::numeric), 0)::text as crystals, coalesce(sum((value->>'raids')::numeric), 0)::text as raids"
        + " from storage where collection = 'card' and key = 'main'")[0];
    // the run is at three in the morning: the day that has just ended
    const day = dayOf(serverTime() - 12 * 3600);
    nk.storageWrite([secret("daily", day, SYSTEM, { active: Number(n.active), players: Number(n.players), coins: Number(n.coins), crystals: Number(n.crystals), raids: Number(n.raids) })]);
}

function lastDays(nk: nkruntime.Nakama): any[] {
    const days: { [day: string]: any } = {};
    nk.sqlQuery("select key, value::text as v from storage where collection = 'daily' and user_id = '" + SYSTEM + "' order by key desc limit 30").forEach(function (r) { days[r.key] = JSON.parse(r.v); });
    const fresh: { [day: string]: number } = {};
    nk.sqlQuery("select to_char(create_time, 'YYYY-MM-DD') as day, count(*) as n from users where id <> '" + SYSTEM + "' and create_time > now() - interval '31 days' group by 1").forEach(function (r) { fresh[r.day] = Number(r.n); });
    const list: any[] = [];
    for (let i = 29; i >= 0; i--) {
        const day = dayOf(serverTime() - i * 86400), d = days[day];
        list.push({ day: day, fresh: fresh[day] || 0, active: d ? d.active : null, raids: d ? d.raids : null, coins: d ? d.coins : null });
    }
    return list;
}
