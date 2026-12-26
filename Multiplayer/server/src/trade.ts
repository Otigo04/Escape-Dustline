// What the traders offer. Without a word from the portal the game sells what it was built with (SHELVES is a copy of that).
// A change replaces the whole list of one trader and reaches every game within half a minute: presence_set tells the number,
// and when it is a new one the game asks trade_get.

interface Pay { item: string; count: number; }
interface Deal {
    item: string;
    // pieces per deal
    count: number;
    coins: number;
    // the rank of the trader that offers it
    level: number;
    // deals per restock and player, 0: no limit
    limit: number;
    // goods the player hands over
    pay: Pay[];
}
interface Shelf {
    // null: as in the game
    deals: Deal[] | null;
    rev: number;
    // unix seconds of the last restock for everybody, 0: never
    restock: number;
    at: number;
    by: string;
}
interface Trade { rev: number; traders: { [id: string]: Shelf }; }

const MAX_DEALS = 200;
const MAX_PAY = 6;
const KEPT_SHELVES = 10;

function tradeOf(nk: nkruntime.Nakama): { trade: Trade, version: string } {
    const found = readOne(nk, "trade", "main", SYSTEM), trade = (found ? found.value : { rev: 0, traders: {} }) as Trade;
    Object.keys(SHELVES).forEach(function (id) { trade.traders[id] = trade.traders[id] || { deals: null, rev: 0, restock: 0, at: 0, by: "" }; });
    return { trade: trade, version: found ? found.version : "*" };
}

// Asked with every presence_set, so it comes from the cache.
function tradeRev(nk: nkruntime.Nakama): number {
    let rev = nk.localcacheGet("trade/rev", "");
    if (!rev) {
        rev = String(tradeOf(nk).trade.rev);
        nk.localcachePut("trade/rev", rev, 30);
    }
    return Number(rev);
}

function rpcTradeGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = enter(ctx, nk, payload);
    if (call.error)
        return failure(call.error);
    const trade = tradeOf(nk).trade;
    return success({ rev: trade.rev, traders: Object.keys(SHELVES).map(function (id) {
        const s = trade.traders[id];
        return { id: id, own: s.deals !== null, deals: s.deals || [], restock: s.restock };
    }) });
}

// ----- rules, without Nakama -----

function isItem(id: any): boolean {
    return typeof id === "string" && Object.prototype.hasOwnProperty.call(GOODS.ITEM, id);
}

// How the game tells the deals of one trader apart (TradeOffer.Key).
function dealKey(d: Deal): string {
    return d.item + d.pay.map(function (p) { return "+" + p.item; }).join("");
}

function sameGoods(d: Deal): string {
    return d.item + "+" + d.pay.map(function (p) { return p.item; }).sort().join("+");
}

// The list as it is kept, or the code of what is wrong with it.
function cleanDeals(trader: string, list: any): Deal[] | string {
    if (!Array.isArray(list) || list.length > MAX_DEALS)
        return "BAD_INPUT";
    const within = function (x: any, from: number, to: number): boolean { return isCount(x) && x >= from && x <= to; };
    const seen: { [key: string]: boolean } = {}, deals: Deal[] = [];
    for (let i = 0; i < list.length; i++) {
        const d = list[i];
        if (!d || typeof d !== "object" || !Array.isArray(d.pay) || d.pay.length > MAX_PAY)
            return "BAD_INPUT";
        if (!isItem(d.item) || d.pay.some(function (p: any) { return !p || !isItem(p.item); }))
            return "BAD_ID";
        // for nothing is a gift, that is what letters are for
        if (!within(d.count, 1, 1000) || !within(d.coins, 0, 10000000) || !within(d.level, 1, TRADERS[trader]) || !within(d.limit, 0, 999)
            || d.pay.some(function (p: any) { return !within(p.count, 1, 1000); }) || (d.coins === 0 && d.pay.length === 0))
            return "BAD_INPUT";
        const deal: Deal = { item: d.item, count: d.count, coins: d.coins, level: d.level, limit: d.limit, pay: d.pay.map(function (p: any) { return { item: p.item, count: p.count }; }) };
        const key = sameGoods(deal), goods = deal.pay.map(function (p) { return p.item; });
        if (seen[key] || goods.some(function (g, n) { return goods.indexOf(g) !== n; }))
            return "DOUBLE";
        seen[key] = true;
        deals.push(deal);
    }
    return deals;
}

// For the log: what is different, one line per deal.
function dealChanges(before: Deal[], after: Deal[]): string[] {
    const old: { [key: string]: Deal } = {}, steps: string[] = [];
    before.forEach(function (d) { old[dealKey(d)] = d; });
    const name = function (d: Deal): string { return GOODS.ITEM[d.item] || d.item; };
    const price = function (d: Deal): string {
        return d.count + "x for " + d.pay.map(function (p) { return p.count + " " + (GOODS.ITEM[p.item] || p.item); }).concat(d.coins || !d.pay.length ? [d.coins + " Coins"] : []).join(" + ");
    };
    after.forEach(function (d) {
        const was = old[dealKey(d)];
        delete old[dealKey(d)];
        if (!was) {
            steps.push("new: " + name(d) + " " + price(d));
            return;
        }
        const parts: string[] = [];
        if (price(was) !== price(d))
            parts.push(price(was) + " > " + price(d));
        if (was.level !== d.level)
            parts.push("level " + was.level + " > " + d.level);
        if (was.limit !== d.limit)
            parts.push("stock " + was.limit + " > " + d.limit);
        if (parts.length > 0)
            steps.push(name(d) + ": " + parts.join(", "));
    });
    Object.keys(old).forEach(function (k) { steps.push("gone: " + name(old[k]) + " " + price(old[k])); });
    return steps;
}

// ----- the portal -----

function rpcAdminTradeGet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "trade", false);
    if (call.error)
        return failure(call.error);
    const id = call.data.id;
    if (id === undefined)
        return success(tradeOf(nk).trade);
    if (!Object.prototype.hasOwnProperty.call(SHELVES, id))
        return failure("NOT_FOUND");
    // the earlier lists of one trader
    const kept = readOne(nk, "trade_kept", id, SYSTEM);
    return success({ kept: kept ? kept.value.list : [] });
}

function rpcAdminTradeSet(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "trade", true);
    if (call.error)
        return failure(call.error);
    const id = call.data.id;
    if (typeof id !== "string" || !Object.prototype.hasOwnProperty.call(SHELVES, id))
        return failure("NOT_FOUND");
    const deals = call.data.deals === null ? null : cleanDeals(id, call.data.deals);
    if (typeof deals === "string")
        return failure(deals);
    const now = tradeOf(nk), shelf = now.trade.traders[id];
    // somebody else has published since this list was opened
    if (call.data.rev !== shelf.rev)
        return failure("CHANGED");
    const steps = dealChanges(shelf.deals || SHELVES[id], deals || SHELVES[id]);
    if (steps.length === 0 && (deals === null) === (shelf.deals === null))
        return success({ rev: shelf.rev });
    const found = readOne(nk, "trade_kept", id, SYSTEM);
    const kept = [{ rev: shelf.rev, at: shelf.at, by: shelf.by, deals: shelf.deals }].concat(found ? found.value.list : []).slice(0, KEPT_SHELVES);
    now.trade.traders[id] = { deals: deals, rev: shelf.rev + 1, restock: shelf.restock, at: serverTime(), by: call.admin };
    const more = steps.length > 40 ? ["and " + (steps.length - 40) + " more"] : [];
    if (!putTrade(nk, now, [secret("trade_kept", id, SYSTEM, { list: kept }, found ? found.version : "*"),
        logLine(nk, call, deals === null ? "trade_reset" : "trade_set", id, null, { steps: steps.slice(0, 40).concat(more) })]))
        return failure("CHANGED");
    return success({ rev: shelf.rev + 1 });
}

// Full shelves for everybody: the game forgets what the player bought since the last restock.
function rpcAdminTradeRestock(ctx: nkruntime.Context, logger: nkruntime.Logger, nk: nkruntime.Nakama, payload: string): string {
    const call = adminEnter(ctx, nk, payload, "trade", true);
    if (call.error)
        return failure(call.error);
    const ids = call.data.ids, now = tradeOf(nk);
    if (!Array.isArray(ids) || ids.length === 0 || ids.some(function (id: any) { return typeof id !== "string" || !Object.prototype.hasOwnProperty.call(SHELVES, id); }))
        return failure("NOT_FOUND");
    // twice in one second is still two restocks, the game only looks whether the number is another one
    ids.forEach(function (id: string) { now.trade.traders[id].restock = Math.max(serverTime(), now.trade.traders[id].restock + 1); });
    if (!putTrade(nk, now, [logLine(nk, call, "trade_restock", "", null, { steps: ids })]))
        return failure("CHANGED");
    return success({});
}

function putTrade(nk: nkruntime.Nakama, now: { trade: Trade, version: string }, others: nkruntime.StorageWriteRequest[]): boolean {
    now.trade.rev++;
    try {
        nk.storageWrite([secret("trade", "main", SYSTEM, now.trade, now.version)].concat(others));
    } catch (e) {
        return false;
    }
    nk.localcachePut("trade/rev", String(now.trade.rev), 30);
    return true;
}
