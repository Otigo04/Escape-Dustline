// Everything from players (names, saves) is foreign text: it only ever goes into the page as text, never as HTML.
const $ = (id) => document.getElementById(id);
function h(tag, props = {}, ...children) {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(props))
        if (k.startsWith("on")) e.addEventListener(k.slice(2), v);
        else if (k in e && k !== "list") e[k] = v;
        else e.setAttribute(k, v);
    e.append(...children.flat().filter((c) => c !== null && c !== undefined && c !== false).map((c) => c instanceof Node ? c : String(c)));
    return e;
}

const ERRORS = {
    NOT_ALLOWED: "Dafür fehlt dir das Recht.", REASON_MISSING: "Bitte einen Grund angeben (mindestens 3 Zeichen).", BAD_INPUT: "Eine Eingabe ist ungültig.",
    NOT_FOUND: "Nicht gefunden.", BUSY: "Der Spieler hat gerade gespeichert. Seite neu laden und noch einmal versuchen.",
    BAD_ID: "Dieses Item gibt es nicht. Bitte aus der Liste wählen.", LIMIT: "Zu viel auf einmal. Grenzen je Brief: 500.000 Coins, 5.000 Kristalle, 1.000 je Item; an alle 50.000, 500 und 100.",
    COUNT_CHANGED: "Die Zahl der Empfänger stimmt nicht. Bitte die aktuelle Zahl eintippen.",
    WRONG: "Name, Passwort oder Code stimmt nicht. Jeder Code gilt nur einmal.", TOO_MANY: "Zu viele Versuche. In 10 Minuten geht es wieder.", SERVER_ERROR: "Der Spielserver antwortet nicht."
};
class Failure extends Error {}

async function api(path, body = {}) {
    let r, json;
    try {
        r = await fetch("/api/" + path, { method: "POST", headers: { "x-portal": "1", "content-type": "application/json" }, body: JSON.stringify(body) });
        json = await r.json();
    } catch {
        throw new Failure("Keine Verbindung. Läuft der Tunnel noch?");
    }
    if (json.code === "SIGN_IN") { me = null; signIn(); }
    if (!json.ok) throw new Failure(ERRORS[json.code] ?? json.code);
    return json;
}
const get = async (rpc, data = {}) => (await api(rpc, { data })).data;

let me = null, timer = 0, shown = 0;
const date = (s) => s ? new Date(s * 1000).toLocaleString("de-DE", { dateStyle: "short", timeStyle: "short" }) : "–";
const num = (n) => Number(n).toLocaleString("de-DE");
const ago = (s) => {
    const d = Date.now() / 1000 - s;
    return !s ? "nie" : d < 90 ? "gerade eben" : d < 5400 ? `vor ${Math.round(d / 60)} Min.` : d < 129600 ? `vor ${Math.round(d / 3600)} Std.` : `vor ${Math.round(d / 86400)} Tagen`;
};
const STATES = { camp: "Camp", shop: "Shop", raid: "Raid", start: "Spielstart", "": "Spielstart" };
const isBanned = (p) => p.bannedUntil > Date.now() / 1000;
const banText = (until) => until > 32503680000 ? "dauerhaft gesperrt" : "gesperrt bis " + date(until);
function doing(p) {
    if (!p.presence) return h("span", { className: "dim" }, ago(p.lastSeen));
    const minutes = Math.max(0, Math.round((Date.now() / 1000 - p.presence.since) / 60));
    return h("span", { className: "good" }, [STATES[p.presence.state] ?? p.presence.state, p.presence.map, `${minutes} Min.`].filter(Boolean).join(" · "));
}
function toast(text) {
    $("toast").textContent = text;
    $("toast").classList.add("on");
    clearTimeout(toast.timer);
    toast.timer = setTimeout(() => $("toast").classList.remove("on"), 4000);
}

function table(heads, rows, empty) {
    if (!rows.length) return h("p", { className: "dim" }, empty);
    return h("div", { className: "scroll" }, h("table", {}, heads.some(Boolean) && h("thead", {}, h("tr", {}, heads.map((t) => h("th", {}, t)))),
        h("tbody", {}, rows.map((r) => h("tr", {}, r.map((c) => h("td", { className: typeof c === "number" ? "num" : "" }, typeof c === "number" ? num(c) : c)))))));
}
const playerLink = (p) => [h("a", { href: "#/spieler/" + p.userId }, p.name || "Ohne Namen"), " ", h("span", { className: "code" }, p.code)];
const marks = (p) => [isBanned(p) && h("span", { className: "bad" }, "gesperrt "), p.tester && h("span", { className: "good" }, "Tester")].filter(Boolean);
const figures = (list) => h("div", { className: "figures" }, list.map(([label, value]) => h("div", {}, h("b", {}, value), h("span", {}, label))));

// Asks for the details and a reason, then runs one change.
function act(title, fields, text, danger, run) {
    const error = h("p", { className: "bad", role: "alert" });
    const reason = h("input", { required: true, minLength: 3, maxLength: 200, placeholder: "Steht später im Protokoll" });
    const go = h("button", { className: danger ? "danger" : "main" }, title);
    const form = h("form", { onsubmit: async (e) => {
        e.preventDefault();
        go.disabled = true;
        error.textContent = "";
        try {
            await run(reason.value);
            $("dialog").close();
            toast("Erledigt: " + title);
            route();
        } catch (x) {
            error.textContent = x.message;
        }
        go.disabled = false;
    } }, h("h2", {}, title), text && h("p", {}, text), fields.map(([label, input]) => h("label", {}, h("span", {}, label), input)),
        h("label", {}, h("span", {}, "Grund"), reason), error, h("div", { className: "row" }, go, h("button", { type: "button", className: "quiet", onclick: () => $("dialog").close() }, "Abbrechen")));
    $("dialog").replaceChildren(form);
    $("dialog").showModal();
}

function signIn() {
    clearInterval(timer);
    $("top").hidden = true;
    const error = h("p", { className: "bad", role: "alert" });
    const name = h("input", { autocomplete: "username", required: true, autocapitalize: "none" });
    const password = h("input", { type: "password", autocomplete: "current-password", required: true });
    const code = h("input", { autocomplete: "one-time-code", inputMode: "numeric", required: true, maxLength: 7 });
    const go = h("button", { className: "main" }, "Anmelden");
    $("page").replaceChildren(h("form", { className: "sign", onsubmit: async (e) => {
        e.preventDefault();
        go.disabled = true;
        try {
            me = await api("sign-in", { name: name.value.trim().toLowerCase(), password: password.value, code: code.value });
            start();
        } catch (x) {
            error.textContent = x.message;
            code.value = "";
        }
        go.disabled = false;
    } }, h("h1", {}, "Dustline Portal"), h("label", {}, h("span", {}, "Name"), name), h("label", {}, h("span", {}, "Passwort"), password),
        h("label", {}, h("span", {}, "Code aus der App"), code), error, go));
    name.focus();
}

const pages = {
    "": () => overview(), async live() { return live(); }, async spieler(id) { return id ? player(id) : players(); }, async post() { return post(); }, async betrieb() { return service(); }, async protokoll() { return log(); }
};

async function overview() {
    const o = await get("admin_overview");
    const warnings = [];
    if (o.service.maintenance) warnings.push(`Wartung ist an: „${o.service.maintenance}“`);
    if (!o.lastBackup) warnings.push("Es gibt noch keine Sicherung.");
    else if (Date.now() / 1000 - o.lastBackup > 26 * 3600) warnings.push("Die letzte Sicherung ist älter als ein Tag: " + date(o.lastBackup));
    return [h("h1", {}, "Übersicht"), warnings.map((w) => h("p", { className: "note" }, w)),
        figures([["jetzt online", num(o.online)], ["heute aktiv", num(o.activeToday)], ["7 Tage aktiv", num(o.activeWeek)], ["heute neu", num(o.newToday)], ["Spieler gesamt", num(o.players)]]),
        h("h2", {}, "Wo sind sie gerade?"), table(["Ort", "Spieler"], [...Object.entries(o.states).map(([k, n]) => [STATES[k] ?? k, n]), ...Object.entries(o.maps).map(([k, n]) => ["Raid: " + k, n])], "Niemand online."),
        h("h2", {}, "Betrieb"), table(["", ""], [["Mindestversion", o.service.minVersion], ["Letzte Sicherung", date(o.lastBackup)], ["Datenbank", num(Math.round(o.databaseBytes / 1048576)) + " MB"]], "")];
}

async function live() {
    const { players: list } = await get("admin_live_list");
    return [h("h1", {}, `Live: ${list.length} online`), table(["Spieler", "Level", "Was gerade", "Version", "Plattform", ""], list.map((p) => [playerLink(p), p.level, doing(p), p.version, p.platform, marks(p)]), "Gerade ist niemand online.")];
}

async function players() {
    const box = h("div");
    const search = h("input", { type: "search", placeholder: "Name, Spielercode oder Konto-ID", "aria-label": "Spieler suchen" });
    let page = 0;
    const load = async () => {
        try {
            const r = await get("admin_player_find", { text: search.value, page });
            box.replaceChildren(table(["Spieler", "Level", "Zuletzt", "Dabei seit", "Version", ""], r.players.map((p) => [playerLink(p), p.level, doing(p), date(p.created), p.version, marks(p)]), "Kein Spieler gefunden."),
                h("div", { className: "row" }, page > 0 && h("button", { onclick: () => { page--; load(); } }, "Zurück"), r.more && h("button", { onclick: () => { page++; load(); } }, "Weiter")));
        } catch (x) { box.replaceChildren(h("p", { className: "bad" }, x.message)); }
    };
    await load();
    return [h("h1", {}, "Spieler"), h("form", { className: "row", onsubmit: (e) => { e.preventDefault(); page = 0; load(); } }, search, h("button", { className: "main" }, "Suchen")), box];
}

// The raw save, folded. Branches are built when they are opened, a big save has thousands of lines.
function tree(key, value) {
    if (value === null || typeof value !== "object") return h("div", {}, h("span", { className: "key" }, key), ": ", JSON.stringify(value));
    const entries = Object.entries(value);
    const label = Array.isArray(value) ? `[${entries.length}]` : [value.id, value.item, value.itemId, value.name].find((x) => typeof x === "string") ?? "";
    const d = h("details", {}, h("summary", {}, h("span", { className: "key" }, key), " ", h("span", { className: "dim" }, label)));
    d.addEventListener("toggle", () => d.append(...entries.map(([k, v]) => tree(k, v))), { once: true });
    return d;
}

async function player(id) {
    const d = await get("admin_player_get", { userId: id }), p = d.player;
    let save = null;
    try { save = JSON.parse(d.save.json); } catch { /* none, or broken */ }
    const flag = (title, data, fields, text, danger) => act(title, fields, text, danger, (reason) => api("admin_account_flag", { reason, data: { userId: id, ...data() } }));
    const ban = () => {
        const days = h("select", {}, h("option", { value: "1" }, "1 Tag"), h("option", { value: "7" }, "7 Tage"), h("option", { value: "30" }, "30 Tage"), h("option", { value: "-1" }, "dauerhaft"));
        const text = h("input", { maxLength: 200 });
        flag("Sperren", () => ({ banDays: Number(days.value), text: text.value }), [["Dauer", days], ["Text für den Spieler", text]], "Wirkt sofort, auch mitten im Spiel.", true);
    };
    const restore = (c) => act("Wiederherstellen", [], `Der Spielstand wird auf den ${date(c.savedAt)} zurückgesetzt (${num(c.coins)} Coins, ${num(c.totalXp)} XP). Der jetzige bleibt als Kopie erhalten. Der Spieler wird abgemeldet.`, true,
        (reason) => api("admin_save_restore", { reason, data: { userId: id, copy: c.key } }));
    const friends = d.friends;
    return [h("h1", {}, p.name || "Ohne Namen", " ", h("span", { className: "code" }, p.code)),
        isBanned(p) && h("p", { className: "note" }, `Dieses Konto ist ${banText(p.bannedUntil)}.`, d.flags.banText && ` Text: „${d.flags.banText}“`),
        h("div", { className: "row" },
            isBanned(p) ? h("button", { onclick: () => flag("Entsperren", () => ({ banDays: 0 }), [], "", false) }, "Entsperren") : h("button", { className: "danger", onclick: ban }, "Sperren"),
            me.role !== "read" && h("button", { className: "main", onclick: () => write([id], p.name || p.code) }, "Nachricht oder Geschenk"),
            h("button", { onclick: () => act("Abmelden erzwingen", [], "Das Spiel muss sich neu verbinden. Was noch nicht hochgeladen ist, klärt das Spiel beim nächsten Start.", false, (reason) => api("admin_account_logout", { reason, data: { userId: id } })) }, "Abmelden"),
            h("button", { onclick: () => flag(p.tester ? "Tester-Marke entfernen" : "Als Tester markieren", () => ({ tester: !p.tester }), [], "Tester dürfen während der Wartung spielen und sehen Funktionen, die nur für Tester an sind.", false) }, p.tester ? "Kein Tester mehr" : "Als Tester markieren")),
        figures([["Status", doing(p)], ["Level", p.level], ["Coins", save ? num(save.coins ?? 0) : "–"], ["Kristalle", save ? num(save.crystals ?? 0) : "–"], ["XP", save ? num(save.totalXp ?? 0) : "–"]]),
        h("h2", {}, "Konto"), table(["", ""], [["Konto-ID", h("span", { className: "code" }, id)], ["Dabei seit", date(p.created)], ["Version", `${p.version || "–"} ${p.platform}`], ["Spielstand", d.save ? `Fassung ${d.save.rev}, gespeichert ${date(d.save.savedAt)}` : "noch keiner"]], ""),
        h("h2", {}, "Kopien des Spielstands"), table(["Vom", "Coins", "XP", "Version", ""], d.copies.map((c) => [date(c.savedAt), c.coins, c.totalXp, c.clientVersion, h("button", { onclick: () => restore(c) }, "Wiederherstellen")]), "Noch keine Kopie. Eine entsteht jeden Tag, an dem gespielt wird."),
        h("h2", {}, "Freunde"), table(["Spieler", "Level", ""], [...friends.friends.map((f) => [playerLink(f), f.level, "Freund"]), ...friends.incoming.map((f) => [playerLink(f), f.level, "fragt an"]), ...friends.outgoing.map((f) => [playerLink(f), f.level, "angefragt"]), ...friends.blocked.map((f) => [playerLink(f), f.level, "blockiert"])], "Keine Freunde."),
        h("h2", {}, "Ganzer Spielstand (nur lesen)"), save ? h("div", { className: "tree" }, Object.entries(save).map(([k, v]) => tree(k, v))) : h("p", { className: "dim" }, "Kein lesbarer Spielstand."),
        h("h2", {}, "Admin-Verlauf"), logTable(d.log)];
}

const KINDS = { COINS: "Coins", CRYSTALS: "Kristalle", ITEM: "Item" };
const giftText = (list, items) => list.map((g) => `${num(g.count)} × ${g.kind === "ITEM" ? items[g.id] ?? g.id : KINDS[g.kind]}`).join(", ") || "–";

// to: account ids, or "all"
async function write(to, name) {
    const { players: count, items } = await get("admin_mail_list");
    const all = to === "all", gifts = me.role === "owner";
    const mailId = "srv-" + [...crypto.getRandomValues(new Uint8Array(6))].map((b) => b.toString(16).padStart(2, "0")).join("");
    const from = h("input", { value: "Dustline Team", maxLength: 30, required: true }), subject = h("input", { maxLength: 60, required: true });
    const body = h("textarea", { rows: 5, maxLength: 1500, required: true }), days = h("input", { type: "number", min: 1, max: 90, value: 30, required: true });
    const later = h("input", { type: "checkbox" }), typed = h("input", { inputMode: "numeric", required: true, placeholder: String(count) });
    const options = h("datalist", { id: "items" }, Object.entries(items).map(([id, label]) => h("option", { value: id }, label)));
    const rows = h("div");
    const add = () => {
        const kind = h("select", { "aria-label": "Art" }, Object.entries(KINDS).map(([k, label]) => h("option", { value: k }, label)));
        const id = h("input", { list: "items", placeholder: "Item suchen", "aria-label": "Item", hidden: true }), amount = h("input", { type: "number", min: 1, value: 1, "aria-label": "Menge", required: true });
        kind.addEventListener("change", () => { id.hidden = kind.value !== "ITEM"; });
        const row = h("div", { className: "row gift" }, kind, id, amount, h("button", { type: "button", className: "quiet", onclick: () => row.remove() }, "Entfernen"));
        row.gift = () => ({ kind: kind.value, id: kind.value === "ITEM" ? id.value.trim() : "", count: Number(amount.value) });
        rows.append(row);
    };
    act(all ? "An alle schicken" : "Schicken", [["Absender", from], ["Betreff", subject], ["Text (Spieler lesen Englisch)", body],
        ...(gifts ? [["Geschenke", h("div", {}, options, rows, h("button", { type: "button", onclick: () => rows.children.length < 6 && add() }, "Geschenk hinzufügen"))]] : []),
        ["Gültig für Tage", days], ...(all ? [["Auch für Konten, die später entstehen", later], [`Zur Sicherheit die Zahl der Empfänger eintippen: ${count}`, typed]] : [])],
        all ? "Geht nach 5 Minuten raus. Bis dahin lässt es sich ohne Folgen zurückziehen." : `An ${name}. Kommt an, sobald das Spiel im Camp nachsieht.`, all,
        (reason) => api("admin_mail_send", { reason, data: { id: mailId, to, from: from.value, subject: subject.value, body: body.value, days: Number(days.value), newAccounts: later.checked,
            receivers: Number(typed.value), attachments: [...rows.children].map((r) => r.gift()) } }));
}

async function post() {
    const { letters, items } = await get("admin_mail_list"), now = Date.now() / 1000;
    const state = (l) => l.recalled ? "zurückgezogen" : l.startsUtc > now ? "geht raus um " + date(l.startsUtc) : l.expiresUtc < now ? "abgelaufen" : "läuft bis " + date(l.expiresUtc);
    return [h("h1", {}, "Post"), h("p", { className: "dim" }, "An einzelne Spieler schreibst du auf ihrer Spielerseite."), me.role === "owner" && h("div", { className: "row" }, h("button", { className: "main", onclick: () => write("all") }, "Brief an alle")),
        table(["Geschickt", "Betreff", "An", "Geschenk", "Zugestellt", "Gelesen", "Abgeholt", "Stand", ""], letters.map((l) => [date(l.sentUtc), l.subject, l.to ? (l.to.length === 1 ? h("a", { href: "#/spieler/" + l.to[0] }, "1 Spieler") : l.to.length + " Spieler") : "alle",
            giftText(l.attachments, items), l.delivered, l.read, l.claimed, state(l), me.role === "owner" && !l.recalled && l.expiresUtc > now ? h("button", { className: "danger", onclick: () => act("Zurückziehen", [], "Wer den Brief schon hat, behält ihn. Niemand bekommt ihn neu.", true, (reason) => api("admin_mail_recall", { reason, data: { id: l.id } })) }, "Zurückziehen") : ""]), "Noch keine Post.")];
}

async function service() {
    const { service: s } = await get("admin_overview");
    const maintenance = h("input", { value: s.maintenance, maxLength: 200, placeholder: "leer = keine Wartung" });
    const version = h("input", { value: s.minVersion, pattern: "\\d+(\\.\\d+){1,3}", required: true });
    const features = h("textarea", { rows: 5, value: Object.entries(s.features).map(([k, v]) => `${k} = ${v}`).join("\n"), placeholder: "coop = tester" });
    return [h("h1", {}, "Betrieb"), h("form", { onsubmit: (e) => {
        e.preventDefault();
        const list = Object.fromEntries(features.value.split("\n").map((l) => l.split("=").map((x) => x.trim())).filter(([k]) => k));
        act("Übernehmen", [], maintenance.value.trim() ? "Achtung: Mit Wartungstext kann niemand außer Testern spielen." : "Gilt sofort für alle Spieler.", !!maintenance.value.trim(),
            (reason) => api("admin_service", { reason, data: { maintenance: maintenance.value, minVersion: version.value, features: list } }));
    } }, h("label", {}, h("span", {}, "Wartungstext. Steht hier etwas, ist das Spiel für alle außer Testern zu. Spieler lesen ihn auf Englisch."), maintenance),
        h("label", {}, h("span", {}, "Mindestversion. Ältere Apps verlangen ein Update."), version),
        h("label", {}, h("span", {}, "Funktionsschalter, einer je Zeile: name = on, off oder tester"), features), h("button", { className: "main" }, "Prüfen und übernehmen"))];
}

const ACTIONS = { save_restore: "Spielstand wiederhergestellt", account_flag: "Konto-Marken geändert", account_logout: "Abgemeldet", service: "Betrieb geändert", admin_user: "Admin-Zugang geändert", mail_send: "Post geschickt", mail_recall: "Post zurückgezogen" };
const logTable = (lines) => table(["Wann", "Wer", "Was", "Konto", "Grund", "Vorher → nachher"], lines.map((l) => [date(l.at), l.admin, ACTIONS[l.action] ?? l.action,
    /^[0-9a-f-]{36}$/.test(l.target) ? h("a", { href: "#/spieler/" + l.target }, l.target.slice(0, 8)) : l.target || "–", l.reason, h("span", { className: "dim" }, `${JSON.stringify(l.before)} → ${JSON.stringify(l.after)}`)]), "Noch keine Einträge.");
async function log() {
    return [h("h1", {}, "Protokoll"), logTable((await get("admin_log")).lines)];
}

const NAV = [["", "Übersicht"], ["live", "Live"], ["spieler", "Spieler"], ["post", "Post"], ["betrieb", "Betrieb", "owner"], ["protokoll", "Protokoll", "owner support"]];
async function route() {
    if (!me) return;
    clearInterval(timer);
    const [page, id] = location.hash.replace(/^#\/?/, "").split("/");
    const mine = ++shown;
    $("nav").replaceChildren(...NAV.filter((n) => !n[2] || n[2].includes(me.role)).map(([path, label]) => { const a = h("a", { href: "#/" + path }, label); if (path === page) a.setAttribute("aria-current", "page"); return a; }));
    const draw = async () => {
        try {
            const content = await (pages[page] ?? pages[""])(id);
            if (mine === shown && me) $("page").replaceChildren(...content.flat().filter(Boolean));
        } catch (x) {
            if (mine === shown && me) $("page").replaceChildren(h("p", { className: "note" }, x.message), h("button", { onclick: route }, "Noch einmal"));
        }
    };
    await draw();
    if (mine === shown && (page === "live" || page === "")) timer = setInterval(() => document.hidden || $("dialog").open || draw(), 5000);
}
function start() {
    $("top").hidden = false;
    $("who").textContent = me.name;
    route();
}
$("out").addEventListener("click", async () => { await api("sign-out").catch(() => {}); me = null; signIn(); });
addEventListener("hashchange", route);
try { me = await api("me"); start(); } catch { signIn(); }
