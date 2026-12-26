// The traders: what they offer, for what and how much of it. Changes are collected per trader and go to all players together.
import { $, h, clean, app, api, act, get, button, section, select, date, ago, num, icon, thing, mark, toast, show, table } from "./lib.js";
import { pick } from "./letters.js";

const FILTERS = { all: "Alle", coins: "Für Coins", barter: "Tausch", changed: "Anders als im Spiel", bad: "Zu billig" };
let trade = null, open = "quartermaster", filter = "all", search = "";
// trader -> { rev, deals }, not published yet
const drafts = new Map();

const clone = (x) => JSON.parse(JSON.stringify(x));
const game = (id) => app.game.traders[id].deals;
const live = (id) => trade.traders[id].deals ?? game(id);
const shelf = () => drafts.get(open)?.deals ?? live(open);
const keyOf = (d) => d.item + "+" + d.pay.map((p) => p.item).sort().join("+");
const same = (a, b) => a && b && ["count", "coins", "level", "limit"].every((k) => a[k] === b[k]) && a.pay.every((p) => b.pay.some((q) => q.item === p.item && q.count === p.count));
const inList = (list, d) => list.find((x) => keyOf(x) === keyOf(d));
const differs = (a, b) => a.length !== b.length || a.some((d) => !same(d, inList(b, d)));
const name = (id) => thing("ITEM", id).name;
const priceText = (d) => [...d.pay.map((p) => `${num(p.count)} × ${name(p.item)}`), (d.coins > 0 || !d.pay.length) && `${num(d.coins)} Coins`].filter(Boolean).join(" + ");
const stock = (n) => n ? num(n) : "ohne Grenze";

// What a player earns who takes the deal and sells everything again with the best bonus there is. Above 0 the deal prints coins.
function gain(d) {
    const worth = (i, n) => (app.game.items[i]?.v ?? 0) * n;
    return Math.floor((worth(d.item, d.count) - d.pay.reduce((n, p) => n + worth(p.item, p.count), 0)) * (1 + app.game.sellBonus / 1000) - d.coins);
}

function setShelf(deals) {
    if (differs(deals, live(open))) drafts.set(open, { rev: drafts.get(open)?.rev ?? trade.traders[open].rev, deals }); else drafts.delete(open);
    drawTradeBar();
}
function changes(id) {
    const before = live(id), after = drafts.get(id)?.deals ?? before, list = [];
    for (const d of after) {
        const was = inList(before, d);
        if (!was) list.push(["neu", d, `${num(d.count)} Stück für ${priceText(d)}, Stufe ${d.level}, Vorrat ${stock(d.limit)}`]);
        else if (!same(d, was)) list.push(["geändert", d, [was.count !== d.count && `Menge ${num(was.count)} → ${num(d.count)}`, priceText(was) !== priceText(d) && `${priceText(was)} → ${priceText(d)}`, was.level !== d.level && `Stufe ${was.level} → ${d.level}`, was.limit !== d.limit && `Vorrat ${stock(was.limit)} → ${stock(d.limit)}`].filter(Boolean).join(", ")]);
    }
    for (const d of before) if (!inList(after, d)) list.push(["raus", d, `${num(d.count)} Stück für ${priceText(d)}`]);
    return list;
}

export function drawTradeBar() {
    if (!app.me || !location.hash.startsWith("#/haendler") || !trade) return;
    const list = drafts.has(open) ? changes(open) : [];
    $("bar").hidden = !list.length;
    if (list.length)
        $("bar").replaceChildren(h("div", {}, h("b", {}, `${app.game.traders[open].n}: ${list.length === 1 ? "1 Änderung" : list.length + " Änderungen"}, noch nicht im Spiel`), h("span", { className: "dim" }, list.map(([what, d]) => `${name(d.item)} (${what})`).join(", "))),
            button("Verwerfen", () => { drafts.delete(open); app.redraw(); }, "quiet"), button("Ansehen und veröffentlichen", publish, "main"));
    for (const t of document.querySelectorAll(".dealer")) t.classList.toggle("draft", drafts.has(t.dataset.id));
}
function publish() {
    const id = open, draft = drafts.get(id), bad = draft.deals.filter((d) => gain(d) > 0 && !same(d, inList(game(id), d)));
    act("Veröffentlichen", async (reason) => { await api("admin_trade_set", { reason, data: { id, rev: draft.rev, deals: draft.deals } }); drafts.delete(id); }, {
        wide: true, done: `${app.game.traders[id].n}: Änderungen sind veröffentlicht.`, text: "Gilt für alle Spieler. Wer gerade im Camp ist, bekommt es nach etwa 30 Sekunden.",
        extra: [bad.length > 0 && h("p", { className: "alarmbox" }, `Zu billig: ${bad.map((d) => name(d.item)).join(", ")}. Spieler können das kaufen und mit Gewinn wieder verkaufen.`),
            table(["", "Item", "", "Was sich ändert"], changes(id).map(([what, d, text]) => [h("span", { className: "mini" }, thing("ITEM", d.item).picture), name(d.item), mark(what, what === "neu" ? "good" : what === "raus" ? "alarm" : ""), text]), "")] });
}

// ----- One deal -----
const tile = (id, count) => { const t = thing("ITEM", id); return h("span", { className: "slot small " + t.rarity, title: t.name }, h("span", { className: "frame" }, t.picture, count > 1 && h("b", {}, num(count)))); };

// d: the deal to change, or null for a new one. barter: starts with goods instead of coins
function edit(d, barter = false) {
    const x = d ? clone(d) : { item: "", count: 1, coins: 0, level: 1, limit: 0, pay: [] };
    const ranks = app.game.traders[open].ranks, box = h("form", { onsubmit: (e) => { e.preventDefault(); done(); } }), error = h("p", { className: "alarmtext", role: "alert" }), note = h("p", { className: "dim" });
    const field = (key, min, max) => h("input", { type: "number", min, max, required: true, value: x[key], oninput: (e) => { x[key] = Number(e.target.value); look(); } });
    const look = () => {
        if (!x.item) return note.replaceChildren();
        const g = gain(x), worth = (app.game.items[x.item]?.v ?? 0) * x.count, goods = x.pay.reduce((n, p) => n + (app.game.items[p.item]?.v ?? 0) * p.count, 0);
        note.className = g > 0 ? "alarmbox" : "hint";
        note.textContent = `Händler zahlen dafür ${num(worth)} Coins.` + (x.pay.length ? ` Die Tauschware ist ${num(goods)} Coins wert.` : "") + (g > 0 ? ` Mit dem besten Bonus macht ein Spieler je Kauf bis zu ${num(g)} Coins Gewinn.` : "");
    };
    const choose = () => pick((_, id) => {
        x.item = id;
        const g = app.game.items[id];
        if (!d) { x.count = g.c === "ammo" ? 20 : 1; if (!barter) x.coins = (g.b || Math.max(1, g.v * 4)) * x.count; }
        draw();
    }, true);
    const done = () => {
        const bad = !x.item ? "Bitte erst ein Item aussuchen." : !x.coins && !x.pay.length ? "Bitte einen Preis oder Tauschware angeben. Verschenken geht per Post." : x.pay.some((p) => p.item === x.item) ? "Das Item kann nicht mit sich selbst bezahlt werden."
            : shelf().some((o) => (!d || keyOf(o) !== keyOf(d)) && keyOf(o) === keyOf(x)) ? "Dieses Angebot gibt es bei dem Händler schon." : "";
        if (bad) { error.textContent = bad; return; }
        const list = clone(shelf()), at = d ? list.findIndex((o) => keyOf(o) === keyOf(d)) : -1;
        if (at >= 0) list[at] = x; else list.push(x);
        setShelf(list);
        $("dialog").close();
        app.redraw();
    };
    const draw = () => {
        const rows = x.pay.map((p, i) => h("div", { className: "giftrow" }, tile(p.item), h("span", {}, name(p.item)), h("input", { type: "number", min: 1, max: 1000, required: true, value: p.count, "aria-label": "Menge " + name(p.item), oninput: (e) => { p.count = Number(e.target.value); look(); } }), button("Entfernen", () => { x.pay.splice(i, 1); draw(); }, "quiet")));
        box.replaceChildren(...clean([h("h2", {}, d ? "Angebot ändern" : barter ? "Neuer Tausch" : "Neues Angebot"),
            h("div", { className: "deal-pick" }, x.item ? tile(x.item) : icon("ui_storage", 48), h("b", {}, x.item ? name(x.item) : "Was verkauft der Händler?"), button(x.item ? "Anderes Item" : "Item aussuchen", choose, x.item ? "" : "main")),
            h("div", { className: "pair" }, h("label", {}, h("span", {}, "Stück je Kauf"), field("count", 1, 1000)), h("label", {}, h("span", {}, "Preis in Coins (0: nur Tausch)"), field("coins", 0, 10000000))),
            h("div", { className: "field" }, h("span", {}, "Was der Spieler dafür abgibt, höchstens 6"), rows, x.pay.length < 6 && button("Tauschware dazu", () => pick((_, id) => { if (!x.pay.some((p) => p.item === id)) x.pay.push({ item: id, count: 1 }); draw(); }, true), "", "act_barter")),
            h("div", { className: "pair" }, h("label", {}, h("span", {}, "Ab Händler-Stufe"), (() => { const s = select(Object.fromEntries(ranks.map((r, i) => [i + 1, `${i + 1}: ${r.n}`])), x.level); s.addEventListener("change", () => { x.level = Number(s.value); }); return s; })()),
                h("label", {}, h("span", {}, "Vorrat je Spieler (0: ohne Grenze)"), field("limit", 0, 999))),
            note, error, h("div", { className: "row" }, h("button", { className: "main" }, "Vormerken"), button("Abbrechen", () => $("dialog").close(), "quiet"))]));
        look();
    };
    draw();
    show(box, "wide");
    if (!d) choose();
}

function row(d) {
    const was = inList(live(open), d), own = inList(game(open), d), cost = h("div", { className: "cost" }), notes = h("div", { className: "notes" });
    const line = h("div", { className: "deal" });
    // changed in place, without drawing the page again: the next field keeps the focus
    const field = (key, label, max) => {
        // no limit is an empty field with a ∞ in it
        const shown = () => key === "limit" && !d.limit ? "" : d[key];
        const input = h("input", { type: "number", min: 0, max, value: shown(), placeholder: "∞", "aria-label": `${label} ${name(d.item)}` });
        input.addEventListener("change", () => {
            const n = Number(input.value);
            if ((input.value === "" && key !== "limit") || input.validity.badInput || !Number.isInteger(n) || n < 0 || n > max || (key === "coins" && n === 0 && !d.pay.length)) { toast(`${label}: eine ganze Zahl von ${key === "coins" && !d.pay.length ? 1 : 0} bis ${num(max)}.`, true); input.value = shown(); return; }
            const list = clone(shelf());
            inList(list, d)[key] = n;
            d = inList(list, d);
            input.value = shown();
            setShelf(list);
            look();
        });
        return input;
    };
    const coins = field("coins", "Preis", 10000000), limit = field("limit", "Vorrat", 999);
    const look = () => {
        coins.classList.toggle("changed", !!was && was.coins !== d.coins);
        limit.classList.toggle("changed", !!was && was.limit !== d.limit);
        line.classList.toggle("touched", !same(d, was));
        const g = gain(d);
        notes.replaceChildren(...clean([!was && mark("neu", "good"), g > 0 && h("span", { className: "alarmtext", title: "Kaufen und mit dem besten Bonus wieder verkaufen" }, `Spieler gewinnt ${num(g)}`),
            !own ? was && h("span", { className: "dim" }, "eigenes Angebot") : !same(d, own) && h("span", { className: "dim" }, `im Spiel: ${own.count !== d.count ? own.count + " Stück für " : ""}${priceText(own)}${own.limit !== d.limit ? ", Vorrat " + stock(own.limit) : ""}${own.level !== d.level ? ", Stufe " + own.level : ""}`)]));
    };
    cost.append(...d.pay.map((p) => h("span", { className: "payitem" }, tile(p.item), h("span", {}, `${num(p.count)} × ${name(p.item)}`))), ...(d.pay.length && !d.coins ? [] : [h("label", { className: "coins" }, icon("ui_coin", 24), coins)]));
    line.append(tile(d.item, d.count), h("div", { className: "what" }, h("b", {}, name(d.item)), h("span", { className: "dim" }, d.count === 1 ? "1 Stück" : `${num(d.count)} Stück`)), cost, h("label", { className: "stock" }, h("span", { className: "dim" }, "Vorrat"), limit), notes,
        h("div", { className: "row tight" }, button("Ändern", () => edit(d)), button("Entfernen", () => { setShelf(shelf().filter((x) => keyOf(x) !== keyOf(d))); app.redraw(); }, "quiet")));
    look();
    return line;
}

// ----- For the whole trader -----
const which = () => select({ [open]: "Nur " + app.game.traders[open].n, all: "Alle vier Händler" });
const chosen = (s) => s.value === "all" ? Object.keys(app.game.traders) : [s.value];
function restock() {
    const s = which();
    act("Regale auffüllen", (reason) => api("admin_trade_restock", { reason, data: { ids: chosen(s) } }), { done: "Die Regale sind für alle wieder voll.", fields: [["Händler", s]],
        text: "Alle Spieler können sofort wieder den vollen Vorrat kaufen. Preise und Angebote bleiben, wie sie sind. Von selbst füllt jeder Händler alle 3 Stunden auf." });
}
function original() {
    const s = which();
    act("Auf Original zurücksetzen", async (reason) => {
        for (const id of chosen(s)) {
            if (trade.traders[id].deals) await api("admin_trade_set", { reason, data: { id, rev: trade.traders[id].rev, deals: null } });
            drafts.delete(id);
        }
    }, { danger: true, done: "Es gilt wieder das Angebot aus dem Spiel.", fields: [["Händler", s]], text: "Alle deine Angebote und Preise verschwinden, für alle Spieler gilt wieder das, was im Spiel eingebaut ist. Deine jetzige Liste bleibt unter „Frühere Listen“." });
}
async function earlier() {
    try {
        const { kept } = await get("admin_trade_get", { id: open });
        const load = (k) => { setShelf(clone(k.deals ?? game(open))); $("dialog").close(); app.redraw(); };
        show(h("div", {}, h("h2", {}, "Frühere Listen"), h("p", { className: "dim" }, "Laden merkt die alte Liste nur vor. Ins Spiel kommt sie erst mit „Veröffentlichen“."),
            table(["Galt ab", "Von", "Angebote", ""], kept.map((k) => [k.at ? date(k.at) : "Anfang", k.by || "–", k.deals ? k.deals.length : "Original aus dem Spiel", button("Laden", () => load(k))]), "Noch keine. Die letzten 10 bleiben aufgehoben."),
            h("div", { className: "row" }, button("Schließen", () => $("dialog").close(), "quiet"))), "wide");
    } catch (x) { toast(x.message, true); }
}
function percent() {
    const n = h("input", { type: "number", min: -90, max: 900, step: 1, value: 10, required: true });
    show(h("form", { onsubmit: (e) => {
        e.preventDefault();
        setShelf(shelf().map((d) => ({ ...clone(d), coins: d.coins && Math.min(10000000, Math.max(1, Math.round(d.coins * (100 + Number(n.value)) / 100))) })));
        $("dialog").close();
        app.redraw();
    } }, h("h2", {}, "Alle Coin-Preise ändern"), h("p", {}, `Bei ${app.game.traders[open].n}. Minus macht billiger. Tauschware bleibt gleich.`), h("label", {}, h("span", {}, "Prozent"), n), h("div", { className: "row" }, h("button", { className: "main" }, "Vormerken"), button("Abbrechen", () => $("dialog").close(), "quiet"))));
}

const TESTS = { all: () => true, coins: (d) => !d.pay.length, barter: (d) => d.pay.length > 0, changed: (d) => !same(d, inList(game(open), d)), bad: (d) => gain(d) > 0 };

export async function traders(id) {
    trade = await get("admin_trade_get");
    if (app.game.traders[id]) open = id;
    const tabs = h("div", { className: "dealers", role: "tablist" }), head = h("div", {}), list = h("div", {});
    const find = h("input", { type: "search", placeholder: "Angebote durchsuchen", "aria-label": "Angebote durchsuchen", value: search, oninput: () => { search = find.value; fill(); } });
    const chips = h("div", { className: "chips", role: "group", "aria-label": "Filter" });
    function fill() {
        const text = search.trim().toLowerCase(), all = shelf(), fits = (d) => TESTS[filter](d) && (!text || [d.item, ...d.pay.map((p) => p.item)].some((i) => name(i).toLowerCase().includes(text)));
        chips.replaceChildren(...Object.entries(FILTERS).map(([k, label]) => { const b = button(`${label} (${all.filter(TESTS[k]).length})`, () => { filter = k; fill(); }, "chip"); b.setAttribute("aria-pressed", k === filter); return b; }));
        const gone = [...live(open), ...game(open).filter((d) => !inList(live(open), d))].filter((d) => !inList(all, d));
        list.replaceChildren(...clean([app.game.traders[open].ranks.map((r, i) => {
            const deals = all.filter((d) => d.level === i + 1 && fits(d)).sort((a, b) => a.pay.length - b.pay.length || a.coins - b.coins || name(a.item).localeCompare(name(b.item)));
            return deals.length > 0 && section(`Stufe ${i + 1}: ${r.n}`, h("p", { className: "dim" }, r.level ? `Ausbau möglich ab Spieler-Level ${r.level}` : "Von Anfang an offen"), deals.map(row));
        }), !all.some(fits) && h("p", { className: "empty" }, all.length ? "Kein Angebot passt zum Filter." : "Dieser Händler verkauft gerade nichts."),
        gone.length > 0 && filter === "all" && !text && section(`Nicht im Angebot (${gone.length})`, h("p", { className: "dim" }, "Gibt es im Spiel, verkauft der Händler aber gerade nicht."), gone.map((d) => h("div", { className: "deal gone" }, tile(d.item, d.count), h("div", { className: "what" }, h("b", {}, name(d.item)), h("span", { className: "dim" }, priceText(d))), button("Zurückholen", () => { setShelf([...clone(shelf()), clone(d)]); app.redraw(); }))))]));
    }
    app.redraw = () => {
        const at = scrollY, s = trade.traders[open];
        tabs.replaceChildren(...Object.entries(app.game.traders).map(([k, t]) => {
            const b = h("button", { type: "button", role: "tab", className: "dealer", onclick: () => { open = k; history.replaceState(null, "", "#/haendler/" + k); app.redraw(); } }, h("img", { src: `/game/portraits/${k}.webp`, alt: "" }),
                h("span", {}, h("b", {}, t.n), h("span", { className: "dim" }, `${(drafts.get(k)?.deals ?? live(k)).length} Angebote, ${trade.traders[k].deals ? "eigene Liste" : "wie im Spiel"}`)));
            b.dataset.id = k;
            b.setAttribute("aria-selected", k === open);
            return b;
        }));
        head.replaceChildren(h("div", { className: "row" }, button("Item verkaufen", () => edit(null), "main", "act_trade"), button("Tausch anlegen", () => edit(null, true), "", "act_barter"), button("Regale auffüllen", restock, "", "ui_storage"), button("Preise in Prozent", percent, "", "ui_coin"), button("Frühere Listen", earlier, "", "raid_timer"), button("Auf Original", original, "danger")),
            h("p", { className: "dim" }, s.at ? `Zuletzt veröffentlicht ${ago(s.at)} von ${s.by}. ` : "Noch nie geändert. ", s.restock ? `Für alle aufgefüllt ${ago(s.restock)}. ` : "", "Der Vorrat gilt je Spieler und füllt sich alle 3 Stunden, ∞ heißt ohne Grenze. Außer bei Ausrüstung wächst er mit jeder weiteren Händler-Stufe um ein Viertel."));
        fill();
        drawTradeBar();
        scrollTo(0, at);
    };
    app.redraw();
    return [h("h1", {}, "Händler"), tabs, head, h("div", { className: "row" }, find), chips, list];
}
addEventListener("beforeunload", (e) => { if (drafts.size && app.me) e.preventDefault(); });
