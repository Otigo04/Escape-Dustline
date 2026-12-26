// What all pages use. Everything from players (names, saves) is foreign text: it only ever goes into the page as text, never as HTML.
export const $ = (id) => document.getElementById(id);
export function h(tag, props = {}, ...children) {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(props))
        if (k.startsWith("on")) e.addEventListener(k.slice(2), v);
        else if (k in e && k !== "list") e[k] = v;
        else e.setAttribute(k, v);
    e.append(...clean(children));
    return e;
}
export const clean = (list) => list.flat(3).filter((c) => c !== null && c !== undefined && c !== false && c !== "").map((c) => c instanceof Node ? c : String(c));

const ERRORS = {
    NOT_ALLOWED: "Dafür fehlt dir das Recht.", REASON_MISSING: "Bitte einen Grund angeben (mindestens 3 Zeichen).", BAD_INPUT: "Eine Eingabe ist ungültig.",
    CHANGED: "Inzwischen hat jemand anderes veröffentlicht. Bitte verwerfen und neu ändern.", DOUBLE: "Ein Angebot kommt doppelt vor.",
    NOT_FOUND: "Nicht gefunden.", BUSY: "Der Spieler hat gerade gespeichert. Bitte noch einmal versuchen.", IN_RAID: "Der Spieler ist gerade im Raid. Danach geht es wieder.", TOO_BIG: "Der Spielstand wäre zu groß.",
    BAD_ID: "Das gibt es im Spiel nicht. Bitte aus der Liste wählen.", NAME_TAKEN: "Diesen Namen hat schon ein Clan.", SELF: "Den eigenen Zugang kannst du hier nicht ändern.",
    LIMIT: "Zu viel in einem Brief. Höchstens 500.000 Coins, 5.000 Kristalle, 1.000 Items, 20 Kisten. An alle: 50.000, 500, 100 und 3.",
    COUNT_CHANGED: "Die Zahl der Empfänger stimmt nicht. Bitte die aktuelle Zahl eintippen.",
    WRONG: "Name, Passwort oder Code stimmt nicht. Jeder Code gilt nur einmal.", TOO_MANY: "Zu viele Versuche. In 10 Minuten geht es wieder.", SERVER_ERROR: "Der Spielserver antwortet nicht."
};
export class Failure extends Error { constructor(code) { super(ERRORS[code] ?? code); this.code = code; } }

// me: who is signed in. game: names and pictures of everything in the game. again: draws the page once more.
export const app = { me: null, game: null, again: () => {}, signedOut: () => {} };
// The same rights as ROLES in the server's admin.ts. Only decides which buttons are shown, the server checks for itself.
const RIGHTS = {
    owner: null, support: ["restore", "ban", "logout", "log", "mail", "chat", "note", "bugs"], moderation: ["ban", "mail", "chat", "note"], read: []
};
export const can = (right) => app.me.role === "owner" || (RIGHTS[app.me.role] ?? []).includes(right);
export const ROLE_NAMES = { owner: "Inhaber", support: "Support", moderation: "Moderation", read: "Nur lesen" };

export async function api(path, body = {}) {
    let r, json;
    try {
        r = await fetch("/api/" + path, { method: "POST", headers: { "x-portal": "1", "content-type": "application/json" }, body: JSON.stringify(body) });
        json = await r.json();
    } catch {
        throw new Failure("Keine Verbindung. Läuft der Tunnel noch? (portal-oeffnen starten)");
    }
    if (json.code === "SIGN_IN") app.signedOut();
    if (!json.ok) throw new Failure(json.code);
    return json;
}
export const get = async (rpc, data = {}) => (await api(rpc, { data })).data;

export const now = () => Date.now() / 1000;
export const date = (s) => s ? new Date(s * 1000).toLocaleString("de-DE", { dateStyle: "short", timeStyle: "short" }) : "–";
export const num = (n) => Number(n ?? 0).toLocaleString("de-DE");
export const ago = (s) => {
    const d = now() - s;
    return !s ? "nie" : d < 90 ? "gerade eben" : d < 5400 ? `vor ${Math.round(d / 60)} Min.` : d < 129600 ? `vor ${Math.round(d / 3600)} Std.` : `vor ${Math.round(d / 86400)} Tagen`;
};
export const isBanned = (p) => p.bannedUntil > now();
export const isMuted = (p) => p.mutedUntil > now();
export const until = (t) => t > 32503680000 ? "dauerhaft" : "bis " + date(t);

const STATES = { camp: "Camp", shop: "Shop", raid: "Raid", start: "Spielstart", "": "Spielstart" };
export const mapName = (id) => app.game.maps.find((m) => m.id === id)?.n ?? id;
export const place = (at) => at.state === "raid" ? mapName(at.map) || "Raid" : STATES[at.state] ?? at.state;
export function doing(p) {
    if (!p.presence) return h("span", { className: "dim" }, ago(p.lastSeen));
    return h("span", { className: "on" }, place(p.presence), " ", h("span", { className: "dim" }, `seit ${Math.max(0, Math.round((now() - p.presence.since) / 60))} Min.`));
}

export const icon = (name, size = 22) => h("img", { className: "icon", src: `/game/icons/${name}.webp`, alt: "", width: size, height: size });
export function itemPicture(id) {
    const item = app.game.items[id];
    return h("img", { src: `/game/items/${item ? id : "scrap"}.webp`, alt: "", loading: "lazy", className: item ? "" : "missing" });
}
// kind and id as in a letter: name, picture and rarity
export const KINDS = { COINS: "Coins", CRYSTALS: "Kristalle", ITEM: "Items", CRATE: "Kisten", COSMETIC: "Kleidung", CASE: "Lagerkästen", PERK: "Perks", WEAPON_SKIN: "Waffen-Skins" };
const SOURCES = { ITEM: "items", CRATE: "crates", COSMETIC: "cosmetics", CASE: "cases", PERK: "perks", WEAPON_SKIN: "skins" };
const PERK_ICONS = { builder: "ui_build_time", xp: "perk_xp", forge: "ui_hammer", shelves: "ui_storage", repair: "act_craft", gift: "ui_gift", trader: "perk_trader" };
export const goodsOf = (kind) => app.game[SOURCES[kind]];
export function thing(kind, id) {
    const found = SOURCES[kind] ? goodsOf(kind)[id] : null;
    const picture = kind === "ITEM" ? itemPicture(id) : icon({ COINS: "ui_coin", CRYSTALS: "ui_crystal", CRATE: "crate_" + id, COSMETIC: id, CASE: "case_" + String(id).replace("_case", ""), PERK: PERK_ICONS[id], WEAPON_SKIN: "slot_weapon" }[kind], 64);
    return { name: found ? found.n : KINDS[kind] && !SOURCES[kind] ? KINDS[kind] : id, note: found?.t ?? "", rarity: found?.r ?? "common", picture };
}
export const giftText = (list) => list.map((g) => `${num(g.count)} × ${thing(g.kind, g.id).name}`).join(", ");
export function gifts(list) {
    return list.length ? h("span", { className: "gifts" }, list.map((g) => { const t = thing(g.kind, g.id); return h("span", { className: "giftmini", title: t.name }, t.picture, num(g.count)); })) : h("span", { className: "dim" }, "–");
}

export function toast(text, bad) {
    $("toast").textContent = text;
    $("toast").className = "on" + (bad ? " alarm" : "");
    clearTimeout(toast.timer);
    toast.timer = setTimeout(() => { $("toast").className = ""; }, bad ? 7000 : 4000);
}

export function table(heads, rows, empty) {
    if (!rows.length) return h("p", { className: "empty" }, empty);
    return h("div", { className: "scroll" }, h("table", {}, heads.some(Boolean) && h("thead", {}, h("tr", {}, heads.map((t) => h("th", {}, t)))),
        h("tbody", {}, rows.map((r) => h("tr", {}, r.map((c) => h("td", { className: typeof c === "number" ? "num" : "" }, typeof c === "number" ? num(c) : c)))))));
}
export const facts = (list) => h("dl", { className: "facts" }, list.map(([k, v]) => [h("dt", {}, k), h("dd", {}, v)]));
export const playerLink = (p) => h("a", { className: "player", href: "#/spieler/" + p.userId }, h("b", {}, p.name || "Ohne Namen"), " ", h("span", { className: "code" }, p.code));
export const mark = (text, kind = "") => h("span", { className: "mark " + kind }, text);
export const marks = (p) => [isBanned(p) && mark("gesperrt", "alarm"), isMuted(p) && mark("stumm", "alarm"), p.tester && mark("Tester", "good")];
export const button = (label, run, kind = "", picture = "") => h("button", { type: "button", className: kind, onclick: run }, picture && icon(picture, 20), label);
export const section = (title, ...children) => h("section", {}, h("h2", {}, title), children);

export function select(options, value) {
    const s = h("select", {}, Object.entries(options).map(([k, label]) => h("option", { value: k }, label)));
    if (value !== undefined) s.value = value;
    return s;
}
export function download(name, text, type = "application/json") {
    const url = URL.createObjectURL(new Blob([text], { type }));
    h("a", { href: url, download: name }).click();
    setTimeout(() => URL.revokeObjectURL(url), 10000);
}

// Asks for the details and a reason, then runs one change. o: fields [[label, input]], text, danger, wide, extra (more content), typed (text to type for safety), done
export function act(title, run, o = {}) {
    const error = h("p", { className: "alarmtext", role: "alert" });
    const reason = h("input", { required: true, minLength: 3, maxLength: 200, placeholder: "Steht später im Protokoll" });
    const typed = o.typed && h("input", { required: true, autocomplete: "off", placeholder: o.typed });
    const go = h("button", { className: o.danger ? "danger" : "main" }, title);
    const form = h("form", { onsubmit: async (e) => {
        e.preventDefault();
        if (typed && typed.value.trim().toUpperCase() !== o.typed.toUpperCase()) { error.textContent = `Bitte genau „${o.typed}“ eintippen.`; return; }
        go.disabled = true;
        error.textContent = "";
        try {
            await run(reason.value);
            $("dialog").close();
            toast(o.done ?? "Erledigt: " + title);
            if (o.then) o.then(); else app.again();
        } catch (x) {
            error.textContent = x.message;
        }
        go.disabled = false;
    } }, h("h2", {}, title), o.text && h("p", {}, o.text), (o.fields ?? []).map(([label, input]) => h("label", {}, h("span", {}, label), input)), o.extra,
        typed && h("label", {}, h("span", {}, `Zur Sicherheit „${o.typed}“ eintippen`), typed),
        h("label", {}, h("span", {}, "Grund"), reason), error, h("div", { className: "row" }, go, button("Abbrechen", () => $("dialog").close(), "quiet")));
    show(form, (o.danger ? "danger " : "") + (o.wide ? "wide" : ""));
}
export function show(content, kind = "") {
    $("dialog").className = kind;
    $("dialog").replaceChildren(content);
    if (!$("dialog").open) $("dialog").showModal();
}

const ACTIONS = { save_restore: "Spielstand wiederhergestellt", save_edit: "Spielstand geändert", account_flag: "Konto-Marken geändert", account_logout: "Abgemeldet", account_export: "Daten heruntergeladen", service: "Betrieb geändert", banner: "Laufband geändert",
    admin_user: "Admin-Zugang geändert", mail_send: "Post geschickt", mail_recall: "Post zurückgezogen", report_ok: "Meldung in Ordnung", report_remove: "Meldung entfernt", account_name: "Name zurückgesetzt", account_delete: "Konto gelöscht", clan_set: "Clan geändert", bug_state: "Bug bearbeitet", suspect_ok: "Auffälligkeit geprüft", trade_set: "Händler geändert", trade_reset: "Händler auf Original", trade_restock: "Regale aufgefüllt" };
const FIELDS = { bannedUntil: "Sperre", banText: "Text", mutedUntil: "Stumm", muteText: "Text", tester: "Tester", rev: "Fassung", minVersion: "Mindestversion", maintenance: "Wartung", features: "Schalter", role: "Rolle", disabled: "Gesperrt", state: "Stand", savedAt: "Stand vom", copy: "Kopie" };
const TIMES = ["bannedUntil", "mutedUntil", "savedAt"];
function valueText(k, v) {
    if (TIMES.includes(k)) return v ? until(v).replace(/^bis /, "") : "keine";
    if (v === true || v === false) return v ? "ja" : "nein";
    return v === "" ? "leer" : v !== null && typeof v === "object" ? JSON.stringify(v) : String(v);
}
// Only what changed, in words.
function changes(l) {
    if (l.after && Array.isArray(l.after.steps)) return l.after.steps.join(", ");
    const a = l.before ?? {}, b = l.after ?? {};
    if (typeof a !== "object" || typeof b !== "object") return `${JSON.stringify(a)} → ${JSON.stringify(b)}`;
    return [...new Set([...Object.keys(a), ...Object.keys(b)])].filter((k) => JSON.stringify(a[k]) !== JSON.stringify(b[k]))
        .map((k) => `${FIELDS[k] ?? k}: ${k in a ? valueText(k, a[k]) + " → " : ""}${k in b ? valueText(k, b[k]) : "–"}`).join(", ");
}
export const actionName = (a) => ACTIONS[a] ?? a;
export const logTable = (lines, withTarget = true) => table(["Wann", "Wer", "Was", ...(withTarget ? ["Konto"] : []), "Grund", "Änderung"], lines.map((l) => [date(l.at), l.admin, h("b", {}, actionName(l.action)),
    ...(withTarget ? [/^[0-9a-f-]{36}$/.test(l.target) ? h("a", { href: (l.action === "clan_set" ? "#/clans/" : "#/spieler/") + l.target }, "ansehen") : l.target || "–"] : []), l.reason, h("span", { className: "dim change" }, changes(l))]), "Noch keine Einträge.");
