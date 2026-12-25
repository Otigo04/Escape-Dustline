// Everything but the player page.
import { $, h, clean, app, api, act, get, can, button, section, select, now, date, ago, num, isMuted, until, doing, place, icon, gifts, table, facts, show, playerLink, marks, mark, logTable, actionName, toast, download, ROLE_NAMES } from "./lib.js";
import { write } from "./letters.js";
import { mute, banPlayer } from "./player.js";

// ----- Overview: the world map with the players on it -----
function pins(list, chosen, choose) {
    const spots = [{ id: "camp", n: "Camp", ...app.game.camp }, ...app.game.maps.filter((m) => m.open)];
    const at = (p) => p.presence?.state === "raid" ? spots.find((s) => s.id === p.presence.map)?.id ?? "camp" : "camp";
    return { at, nodes: spots.map((s) => {
        const n = list.filter((p) => at(p) === s.id).length, b = button("", () => choose(chosen === s.id ? "" : s.id), "pin" + (n ? " busy" : "") + (s.y > .85 ? " up" : ""));
        b.append(h("i"), h("span", {}, h("em", {}, s.s ?? s.n), h("b", {}, num(n))));
        b.setAttribute("aria-pressed", chosen === s.id);
        b.title = s.n;
        b.setAttribute("aria-label", `${s.n}: ${n} Spieler`);
        b.style.left = s.x * 100 + "%";
        b.style.top = s.y * 100 + "%";
        return b;
    }) };
}

// One series as columns, a day each. Arrow keys move through the days; the numbers are also there as a table.
function days(title, list, key) {
    const values = list.map((d) => d[key]), known = values.filter((v) => v !== null), top = Math.max(1, ...known);
    const text = (d) => new Date(d.day + "T12:00").toLocaleDateString("de-DE", { weekday: "short", day: "numeric", month: "numeric" });
    const tip = (i) => {
        plot.querySelector(".at")?.classList.remove("at");
        $("tip").hidden = i < 0;
        if (i < 0) return;
        const bar = plot.children[i], r = bar.getBoundingClientRect();
        bar.classList.add("at");
        $("tip").replaceChildren(h("b", {}, list[i][key] === null ? "nicht gezählt" : num(list[i][key])), h("span", {}, text(list[i])));
        $("tip").style.left = Math.min(innerWidth - 90, Math.max(60, r.left + r.width / 2)) + "px";
        $("tip").style.top = r.top - 6 + "px";
    };
    let at = -1;
    const plot = h("div", { className: "plot", tabIndex: 0, role: "img", "aria-label": `${title}, letzte 30 Tage, höchstens ${num(top)} an einem Tag`, onpointerleave: () => tip(at = -1), onblur: () => tip(at = -1), onfocus: () => tip(at = at < 0 ? list.length - 1 : at),
        onkeydown: (e) => { const step = { ArrowLeft: -1, ArrowRight: 1 }[e.key]; if (step) { e.preventDefault(); tip(at = Math.min(list.length - 1, Math.max(0, at + step))); } } },
        list.map((d, i) => { const bar = h("i"); bar.style.height = d[key] ? Math.max(3, 100 * d[key] / top) + "%" : "0"; return h("div", { className: "day", onpointerenter: () => tip(at = i) }, bar); }));
    return h("figure", { className: "chart" }, h("figcaption", {}, title), h("div", { className: "area" }, h("span", { className: "top" }, num(top)), h("span", { className: "zero" }, "0"), plot), h("div", { className: "ends" }, h("span", {}, text(list[0])), h("span", {}, "heute")),
        h("details", {}, h("summary", {}, "Als Tabelle"), table(["Tag", "Zahl"], list.filter((d) => d[key] !== null).reverse().map((d) => [text(d), d[key]]), "Noch keine Zahlen.")));
}

export async function overview() {
    let o, list, chosen = "";
    const layer = h("div", { className: "pins" }), head = h("h1"), around = h("div"), todo = h("div"), figures = h("div");
    const draw = () => {
        const p = pins(list, chosen, (id) => { chosen = id; draw(); });
        layer.replaceChildren(...p.nodes);
        head.textContent = list.length === 1 ? "1 Spieler ist online" : `${num(list.length)} Spieler sind online`;
        const shown = chosen ? list.filter((x) => p.at(x) === chosen) : list;
        around.replaceChildren(table(["Spieler", "Level", "Was gerade", "Version", ""], shown.map((x) => [playerLink(x), x.level, doing(x), `${x.version} ${x.platform}`, marks(x)]), chosen ? "Hier ist gerade niemand." : "Gerade ist niemand online."));
        const hints = [];
        const hint = (text, href, alarm) => hints.push(h("a", { className: "todo" + (alarm ? " alarm" : ""), href }, text));
        if (o.service.maintenance) hint(`Wartung ist an: „${o.service.maintenance}“`, "#/betrieb", true);
        if (o.openBugs && can("bugs")) hint(o.openBugs === 1 ? "1 neuer Bug-Report" : `${num(o.openBugs)} neue Bug-Reports`, "#/meldungen/bugs");
        if (o.openSuspects && can("ban")) hint(o.openSuspects === 1 ? "1 auffälliger Spieler" : `${num(o.openSuspects)} auffällige Spieler`, "#/meldungen/auffaellig", true);
        if (o.openReports) hint(o.openReports === 1 ? "1 Meldung wartet" : `${num(o.openReports)} Meldungen warten`, "#/meldungen", true);
        if (!o.lastBackup) hint("Es gibt noch keine Sicherung.", "#/betrieb", true);
        else if (now() - o.lastBackup > 26 * 3600) hint(`Letzte Sicherung ${ago(o.lastBackup)}`, "#/betrieb", true);
        if (o.refused) hint(o.refused === 1 ? "1 Spielstand abgelehnt, weil Fortschritt fehlte" : `${num(o.refused)} Spielstände abgelehnt, weil Fortschritt fehlte`, "#/spieler?refused");
        if (o.banner.id) hint(`Laufband im Spiel: „${o.banner.text}“`, "#/betrieb");
        todo.replaceChildren(...(hints.length ? hints : [h("p", { className: "empty" }, "Nichts zu tun. Alles läuft.")]));
        figures.replaceChildren(facts([["Heute aktiv", num(o.activeToday)], ["In 7 Tagen aktiv", num(o.activeWeek)], ["Heute neu", num(o.newToday)], ["Spieler gesamt", num(o.players)], ["Mindestversion", o.service.minVersion], ["Letzte Sicherung", ago(o.lastBackup)], ["Datenbank", num(Math.round(o.databaseBytes / 1048576)) + " MB"]]));
    };
    const load = async () => { [o, { players: list }] = await Promise.all([get("admin_overview"), get("admin_live_list")]); draw(); badge(waitingOf(o)); };
    await load();
    return { refresh: load, content: [head, h("div", { className: "front" },
        h("div", {}, h("div", { className: "world" }, h("img", { src: "/game/world.webp", alt: "Karte von Haldenmark", width: 1600, height: 900 }), layer), around),
        h("div", {}, section("Zu tun", todo), section("Zahlen", figures))),
        h("div", { className: "halves" }, days("Neue Spieler je Tag", o.days, "fresh"), days("Aktive Spieler je Tag", o.days, "active")),
        o.latest.length > 0 && section("Zuletzt im Portal", logTable(o.latest))] };
}
export const waitingOf = (o) => (can("chat") ? o.openReports : 0) + (can("bugs") ? o.openBugs : 0) + (can("ban") ? o.openSuspects : 0);
export function badge(n) {
    const b = $("reports");
    if (b) { b.textContent = n || ""; b.hidden = !n; }
}

// ----- Players -----
const FILTERS = { all: "Alle", tester: "Tester", fresh: "Neu in 7 Tagen", away: "Über 14 Tage weg", banned: "Gesperrt", muted: "Stumm", refused: "Stand abgelehnt", noted: "Mit Notiz" };
const ORDERS = { seen: "zuletzt da", level: "Level", coins: "Coins", crystals: "Kristalle", raids: "Raids", kills: "Kills", created: "neueste zuerst" };
export async function players(_, start = "") {
    const [text, startFilter] = start.startsWith("text=") ? [decodeURIComponent(start.slice(5)), "all"] : ["", FILTERS[start] ? start : "all"];
    let filter = startFilter, page = 0, shown = [];
    const chosen = new Map(), box = h("div"), chips = h("div", { className: "chips", role: "group", "aria-label": "Filter" }), picked = h("div", { className: "row picked" });
    const search = h("input", { type: "search", value: text, placeholder: "Name, Spielercode oder Konto-ID", "aria-label": "Suchen" }), order = select(ORDERS);
    order.addEventListener("change", () => { page = 0; load(); });
    const drawPicked = () => {
        picked.hidden = !chosen.size;
        picked.replaceChildren(h("b", {}, `${chosen.size} ausgewählt`), ...clean([can("mail") && button("Brief oder Geschenk", () => chosen.size <= 100 ? write([...chosen.keys()], `${chosen.size} Spieler`) : toast("Höchstens 100 auf einmal.", true), "main", "ui_mail"),
            can("tester") && button("Zu Testern machen", () => { const ids = [...chosen.keys()]; act("Als Tester markieren", async (reason) => { for (const userId of ids) await api("admin_account_flag", { reason, data: { userId, tester: true } }); }, { text: `${ids.length} Spieler dürfen dann auch während der Wartung spielen.` }); }),
            button("Als Tabelle speichern", csv), button("Auswahl aufheben", () => { chosen.clear(); load(); }, "quiet")]));
    };
    const csv = () => {
        // a leading = + - @ would run as a formula in Excel
        const field = (v) => `"${String(v).replace(/^([=+\-@\t])/, "'$1").replaceAll('"', '""')}"`;
        const rows = [["Name", "Code", "Level", "Coins", "Kristalle", "Raids", "Kills", "Zuletzt", "Dabei seit", "Version"], ...[...chosen.values()].map((p) => [p.name, p.code, p.level, p.coins, p.crystals, p.raids, p.kills, date(p.lastSeen), date(p.created), p.version])];
        download("spieler.csv", "\ufeff" + rows.map((r) => r.map(field).join(";")).join("\r\n"), "text/csv");
    };
    const load = async () => {
        chips.replaceChildren(...Object.entries(FILTERS).map(([k, label]) => { const b = button(label, () => { filter = k; page = 0; load(); }, "chip"); b.setAttribute("aria-pressed", k === filter); return b; }));
        try {
            const r = await get("admin_player_find", { text: search.value, page, filter, order: order.value });
            shown = r.players;
            const every = h("input", { type: "checkbox", "aria-label": "Alle auf dieser Seite", checked: shown.length > 0 && shown.every((p) => chosen.has(p.userId)), onchange: () => { for (const p of shown) if (every.checked) chosen.set(p.userId, p); else chosen.delete(p.userId); load(); } });
            box.replaceChildren(table([every, "Spieler", "Level", "Coins", "Kristalle", "Raids", "Kills", "Zuletzt", ""], shown.map((p) => { const c = h("input", { type: "checkbox", "aria-label": `${p.name} auswählen`, checked: chosen.has(p.userId), onchange: () => { if (c.checked) chosen.set(p.userId, p); else chosen.delete(p.userId); drawPicked(); } }); return [c, playerLink(p), p.level, p.coins, p.crystals, p.raids, p.kills, doing(p), marks(p)]; }), "Kein Spieler gefunden."),
                h("div", { className: "row" }, ...clean([page > 0 && button("Zurück", () => { page--; load(); }), r.more && button("Weiter", () => { page++; load(); })])));
        } catch (x) { box.replaceChildren(h("p", { className: "alarmbox" }, x.message)); }
        drawPicked();
    };
    await load();
    // exactly one hit for a search: go there
    if (text && shown.length === 1) { location.replace("#/spieler/" + shown[0].userId); }
    return [h("h1", {}, "Spieler"), h("form", { className: "row", onsubmit: (e) => { e.preventDefault(); page = 0; load(); } }, search, h("button", { className: "main" }, "Suchen"), h("label", { className: "inline" }, "Sortieren: ", order)), chips, picked, box];
}

// ----- Post -----
export async function post() {
    const { letters } = await get("admin_mail_list"), t = now();
    const state = (l) => l.recalled ? "zurückgezogen" : l.startsUtc > t ? mark("geht raus um " + date(l.startsUtc), "good") : l.expiresUtc < t ? "abgelaufen" : "läuft bis " + date(l.expiresUtc);
    const back = (l) => act("Zurückziehen", (reason) => api("admin_mail_recall", { reason, data: { id: l.id } }), { danger: true, text: "Wer den Brief schon hat, behält ihn. Niemand bekommt ihn neu." });
    return [h("h1", {}, "Post"), h("div", { className: "row" }, can("mailAll") && button("Brief an alle", () => write("all"), "main", "ui_mail"), h("span", { className: "dim" }, "An einzelne schreibst du auf ihrer Spielerseite, an mehrere über die Auswahl in der Spielerliste.")),
        table(["Geschickt", "Betreff", "An", "Geschenk", "Zugestellt", "Gelesen", "Abgeholt", "Stand", ""], letters.map((l) => [date(l.sentUtc), l.subject, l.to ? (l.to.length === 1 ? h("a", { href: "#/spieler/" + l.to[0] }, "1 Spieler") : l.to.length + " Spieler") : mark("alle"),
            gifts(l.attachments), l.delivered, l.read, l.claimed, state(l), h("span", { className: "row tight" }, ...clean([can("mailAll") && button("Als Vorlage an alle", () => write("all", "", l)), can("mailAll") && !l.recalled && l.expiresUtc > t && button("Zurückziehen", () => back(l), "danger")]))]), "Noch keine Post.")];
}

// ----- Reports -----
const REASONS = { threat: "Drohung", sexual: "Sexuell", hate: "Hass", insult: "Beleidigung", contact: "Kontaktdaten", cheating: "Schummeln", spam: "Spam", other: "Anderes" };
const BUG_STATES = { open: "Neu", doing: "In Arbeit", done: "Behoben", none: "Kein Fehler" };
// tab -> name, right, what is in it
const REPORTS = {
    spieler: ["Spieler", "chat", "Ein Spieler hat einen anderen gemeldet. Hier steht, warum. Schlimmes steht oben."],
    chat: ["Chat", "chat", "Gemeldete Nachrichten aus dem Chat, mit dem Gespräch drumherum. Schlimmes steht oben."],
    clans: ["Clans", "chat", "Gemeldete Clans, meist wegen Name oder Beschreibung."],
    bugs: ["Bugs", "bugs", "Fehler, die Spieler im Spiel mit „Report a bug“ geschickt haben, mit Bild und Text."],
    auffaellig: ["Auffällig", "ban", "Spieler, die auf einmal viel mehr Coins, Kristalle oder XP hatten, als man in der Zeit verdienen kann. Geschenke aus dem Portal sind abgezogen. Das ist nur ein Verdacht, gesperrt wird niemand von selbst."],
    abstuerze: ["Abstürze", "bugs", "Das Spiel ist beim letzten Mal abgestürzt und hat beim nächsten Start von selbst einen Bericht geschickt."]
};
const TAB_OF = { player: "spieler", message: "chat", clan: "clans" };

export async function reports(tab) {
    const mine = Object.keys(REPORTS).filter((k) => can(REPORTS[k][1])), open = can("chat") ? (await get("admin_report_list")).reports : [], odd = can("ban") ? (await get("admin_suspect_list")).players : [], bugs = can("bugs") ? (await get("admin_bug_list")).counts : {};
    const waiting = { spieler: 0, chat: 0, clans: 0, auffaellig: odd.length, bugs: bugs.bug_open ?? 0, abstuerze: bugs.crash_open ?? 0 };
    for (const r of open) waiting[TAB_OF[r.kind]]++;
    badge(Object.values(waiting).reduce((a, b) => a + b, 0));
    const at = mine.includes(tab) ? tab : mine.find((k) => waiting[k]) ?? mine[0];
    if (!at) return h("p", { className: "alarmbox" }, "Dafür fehlt dir das Recht.");
    const tabs = h("div", { className: "tabs" }, mine.map((k) => { const a = h("a", { href: "#/meldungen/" + k }, REPORTS[k][0], waiting[k] > 0 && h("em", {}, num(waiting[k]))); if (k === at) a.setAttribute("aria-current", "page"); return a; }));
    return [h("h1", {}, "Meldungen"), tabs, h("p", { className: "dim" }, REPORTS[at][2]), at === "auffaellig" ? suspectList(odd) : REPORTS[at][1] === "bugs" ? await bugList(at === "abstuerze", bugs) : await reportList(at, open)];
}

const chips = (names, chosen, choose) => h("div", { className: "chips", role: "group" }, Object.entries(names).map(([k, label]) => { const b = button(label, () => choose(k), "chip"); b.setAttribute("aria-pressed", k === chosen); return b; }));

const JUMPED = { coins: "Coins", crystals: "Kristalle", totalXp: "XP" };
const span = (s) => s < 120 ? `${num(s)} Sekunden` : s < 7200 ? `${num(Math.round(s / 60))} Minuten` : `${num(Math.round(s / 3600))} Stunden`;
function suspectList(list) {
    if (!list.length) return h("p", { className: "empty" }, "Niemand auffällig.");
    return list.map((p) => h("section", { className: "report" }, h("h2", {}, playerLink(p)),
        h("ul", { className: "voices" }, p.jumps.slice().reverse().map((j) => h("li", {}, `${date(j.at)}: ${JUMPED[j.what]} von ${num(j.from)} auf ${num(j.to)} in ${span(j.seconds)}${j.gifts ? `, davon ${num(j.gifts)} geschenkt` : ""}`))),
        h("div", { className: "row" }, button("In Ordnung", () => act("In Ordnung", (reason) => api("admin_suspect_close", { reason, data: { userId: p.userId } }), { text: "Verschwindet aus der Liste. Beim nächsten Sprung taucht der Spieler wieder auf." }), "main"), button("Sperren", () => banPlayer(p.userId), "danger"))));
}

async function reportList(tab, open) {
    const box = h("div");
    const draw = (closed, list) => {
        const shown = list.filter((r) => TAB_OF[r.kind] === tab);
        box.replaceChildren(chips({ open: "Offen", closed: "Erledigt" }, closed ? "closed" : "open", async (k) => { try { draw(k === "closed", k === "closed" ? (await get("admin_report_list", { closed: true })).reports : open); } catch (x) { toast(x.message, true); } }),
            ...(shown.length ? shown.map((r) => reportCard(r, closed)) : [h("p", { className: "empty" }, closed ? "Noch nichts erledigt." : "Nichts offen.")]));
    };
    draw(false, open);
    return box;
}
function reportCard(r, closed) {
    const close = (action, title, text) => act(title, (reason) => api("admin_report_close", { reason, data: { key: r.key, action } }), { text, danger: action === "remove" });
    const count = {};
    for (const x of r.reports) count[x.reason] = (count[x.reason] ?? 0) + 1;
    const remove = { message: ["Nachricht löschen", "Die Nachricht verschwindet für alle."], player: ["Name zurücksetzen", "Der Spieler heißt danach „Survivor“ mit einer Zahl. Die Meldung ist damit erledigt."], clan: ["Beschreibung leeren", "Den Namen änderst du auf der Clan-Seite. Die Meldung ist damit erledigt."] }[r.kind];
    return h("section", { className: "report" }, h("h2", {}, Object.entries(count).map(([k, n]) => n > 1 ? `${REASONS[k]} (${n} Mal)` : REASONS[k]).join(", ")),
        h("p", {}, "Gemeldet wurde ", playerLink({ userId: r.offender, name: r.offenderName, code: r.offenderCode }), isMuted(r) && [" ", mark("stumm " + until(r.mutedUntil), "alarm")], r.clan && [" im Clan ", h("a", { href: "#/clans/" + r.clan }, "ansehen")]),
        r.context.length ? h("div", { className: "talk" }, r.context.map((m) => h("p", { className: m.kind === "reported" ? "reported" : "" }, h("span", { className: "dim" }, `${date(m.at)} ${m.name || m.code}: `), m.kind === "text" || m.kind === "reported" ? m.text || "(entfernt)" : `(${m.kind})`)))
            : r.kind === "clan" && h("p", { className: "talk" }, r.text),
        h("ul", { className: "voices" }, r.reports.map((x) => h("li", {}, x.user ? playerLink({ userId: x.user, name: x.name, code: x.code }) : "Gelöschtes Konto", ` ${ago(x.at)}: ${REASONS[x.reason]}`, x.note && h("q", {}, x.note)))),
        closed ? h("p", { className: "dim" }, `${r.state === "ok" ? "In Ordnung" : "Eingegriffen"}, ${r.closedBy}, ${date(r.closedAt)}`) : h("div", { className: "row" },
            button(r.kind === "message" ? "In Ordnung" : "Erledigt", () => close("ok", r.kind === "message" ? "In Ordnung" : "Erledigt", r.kind === "message" ? "Die Meldung wird geschlossen. Eine versteckte Nachricht erscheint wieder." : "Die Meldung wird geschlossen."), "main"),
            button(remove[0], () => close("remove", ...remove), "danger"), button("Stummschalten", () => mute(r.offender)), can("ban") && button("Sperren", () => banPlayer(r.offender), "danger")));
}

async function bugList(crash, counts) {
    const box = h("div");
    let state = "open", page = 0;
    const load = async () => {
        try {
            const r = await get("admin_bug_list", { state, crash, page });
            counts = r.counts;
            const names = Object.fromEntries(Object.entries(BUG_STATES).map(([k, label]) => [k, `${label} (${num(counts[(crash ? "crash_" : "bug_") + k])})`]));
            box.replaceChildren(chips(names, state, (k) => { state = k; page = 0; load(); }), ...(r.bugs.length ? r.bugs.map((b) => bugCard(b, load)) : [h("p", { className: "empty" }, "Nichts hier.")]),
                h("div", { className: "row" }, ...clean([page > 0 && button("Neuere", () => { page--; load(); }), r.more && button("Ältere", () => { page++; load(); })])));
        } catch (x) { box.replaceChildren(h("p", { className: "alarmbox" }, x.message)); }
    };
    await load();
    return box;
}
function bugCard(b, load) {
    const src = `/picture/${b.userId}/${b.id}`;
    const set = async (state, answer) => { try { await api("admin_bug_set", { data: { userId: b.userId, id: b.id, state, answer } }); toast(`${BUG_STATES[state]}.`); load(); get("admin_overview").then((o) => badge(waitingOf(o))).catch(() => {}); } catch (x) { toast(x.message, true); } };
    const note = h("input", { value: b.answer, maxLength: 1000, placeholder: "Notiz für euch, z. B. Ursache oder Version", "aria-label": "Notiz" });
    const facts = h("details", {}, h("summary", {}, "Technische Angaben"));
    facts.addEventListener("toggle", async () => { try { facts.append(h("pre", {}, (await get("admin_bug_get", { userId: b.userId, id: b.id })).text)); } catch (x) { toast(x.message, true); } }, { once: true });
    const big = () => show(h("div", {}, h("img", { className: "shot", src, alt: "Bild zum Bug" }), h("div", { className: "row" }, h("a", { href: src, download: `bug-${b.id.slice(0, 8)}.jpg` }, "Bild speichern"), button("Schließen", () => $("dialog").close(), "quiet"))), "wide");
    return h("section", { className: "report bug" }, b.picture ? h("button", { type: "button", className: "thumb", onclick: big, "aria-label": "Bild vergrößern" }, h("img", { src, alt: "", loading: "lazy" })) : h("p", { className: "thumb dim" }, "Kein Bild"),
        h("div", {}, h("p", { className: "said" }, b.note || (b.crash ? "Spiel abgestürzt" : "Nichts dazu geschrieben")), h("p", {}, "Von ", playerLink(b), ` ${ago(b.madeAt)}`),
            h("p", { className: "dim" }, [b.map, `Version ${b.version} ${b.platform}`, b.by && `zuletzt bearbeitet von ${b.by}`].filter(Boolean).join(", ")), facts, note,
            h("div", { className: "row" }, Object.entries({ open: "Wieder öffnen", doing: "In Arbeit", done: "Behoben", none: "Kein Fehler" }).filter(([k]) => k !== b.state && (k !== "open" || b.state !== "open")).map(([k, label]) => button(label, () => set(k, note.value), k === "done" ? "main" : "")),
                note && button("Notiz speichern", () => set(b.state, note.value), "quiet"), can("mail") && button("Danke schreiben", () => write([b.userId], b.name || b.code, null, "bug"), "", "ui_mail"))));
}

// ----- Clans -----
const JOINS = { open: "offen", request: "auf Anfrage", invite: "nur Einladung" }, CLAN_ROLES = { leader: "Leader", co: "Co-Leader", member: "Mitglied" };
export async function clans() {
    const box = h("div"), search = h("input", { type: "search", placeholder: "Name, Kürzel oder ID", "aria-label": "Clan suchen" });
    const load = async () => {
        try {
            const { clans: list } = await get("admin_clan_find", { text: search.value });
            box.replaceChildren(table(["Clan", "Mitglieder", "Beitritt", "Sprache"], list.map((c) => [h("a", { className: "player", href: "#/clans/" + c.id }, h("b", {}, c.name), " ", h("span", { className: "code" }, c.tag)), `${c.members} von ${c.maxMembers}`, JOINS[c.join], c.language]), "Kein Clan gefunden."));
        } catch (x) { box.replaceChildren(h("p", { className: "alarmbox" }, x.message)); }
    };
    await load();
    return [h("h1", {}, "Clans"), h("form", { className: "row", onsubmit: (e) => { e.preventDefault(); load(); } }, search, h("button", { className: "main" }, "Suchen")), box];
}
export async function clan(id) {
    const d = await get("admin_clan_get", { id }), c = d.clan;
    const set = (title, data, o) => act(title, (reason) => api("admin_clan_set", { reason, data: { id, ...data() } }), { danger: true, ...o });
    const rename = () => { const name = h("input", { value: c.name, minLength: 3, maxLength: 20, required: true }); set("Umbenennen", () => ({ name: name.value }), { danger: false, fields: [["Neuer Name", name]] }); };
    const leader = () => { const who = select(Object.fromEntries(d.members.filter((m) => m.role !== "leader").map((m) => [m.userId, `${m.name} ${m.code}`]))); set("Leitung übertragen", () => ({ leader: who.value }), { danger: false, fields: [["Neuer Leader", who]] }); };
    return [h("h1", {}, c.name, " ", h("span", { className: "code" }, c.tag)), h("p", {}, c.description || h("span", { className: "dim" }, "Keine Beschreibung.")),
        h("div", { className: "columns" }, h("div", {}, section("Mitglieder", table(["Spieler", "Rolle", "Level", "Zuletzt"], d.members.map((m) => [playerLink(m), CLAN_ROLES[m.role], m.level, m.online ? h("span", { className: "on" }, "online") : ago(m.lastSeen)]), "")), can("log") && section("Was Admins hier gemacht haben", logTable(d.log, false))),
            h("div", { className: "actions" }, h("div", { className: "group" }, h("h3", {}, "Clan"), facts([["Mitglieder", `${c.members} von ${c.maxMembers}`], ["Beitritt", JOINS[c.join]], ["Ab Level", c.minLevel], ["Gegründet", date(d.created)]])),
                can("mail") && h("div", { className: "group" }, h("h3", {}, "Schreiben und schenken"), button("Brief an alle Mitglieder", () => write(d.members.map((m) => m.userId), `${d.members.length} Mitglieder von ${c.name}`), "main", "ui_mail")),
                can("clan") && h("div", { className: "group" }, h("h3", {}, "Verwalten"), button("Umbenennen", rename, "", "act_rename"), button("Beschreibung leeren", () => set("Beschreibung leeren", () => ({ clear: true }))), d.members.length > 1 && button("Leitung übertragen", leader, "", "ui_person"),
                    button("Auflösen", () => set("Auflösen", () => ({ dissolve: true }), { typed: c.tag, text: "Der Clan und sein Chat verschwinden für immer. Das lässt sich nicht zurücknehmen." }), "danger", "act_reset"))))];
}

// ----- Service -----
const FEATURES = { clan_chat: "Clan-Chat", global_chat: "Globaler Chat" }, STANDARD = { clan_chat: "on", global_chat: "off" };
export async function service() {
    const o = await get("admin_overview"), s = o.service;
    const maintenance = h("input", { value: s.maintenance, maxLength: 200, placeholder: "z. B. We are updating the server. Back at 6 pm." }), version = h("input", { value: s.minVersion, pattern: "\\d+(\\.\\d+){1,3}", required: true });
    const send = (title, change, text, danger, done) => act(title, (reason) => api("admin_service", { reason, data: { maintenance: s.maintenance, minVersion: s.minVersion, features: s.features, ...change } }), { text, danger, done });
    const switches = Object.keys({ ...FEATURES, ...s.features }).map((k) => {
        const choice = select({ on: "An", tester: "Nur für Tester", off: "Aus" }, s.features[k] ?? STANDARD[k] ?? "off"), old = choice.value;
        choice.addEventListener("change", () => { const v = choice.value; choice.value = old; send("Umschalten", { features: { ...s.features, [k]: v } }, `${FEATURES[k] ?? k}: ${{ on: "an", tester: "nur für Tester", off: "aus" }[v]}. Gilt sofort.`, false); });
        return [FEATURES[k] ?? k, choice];
    });
    const line = h("input", { maxLength: 90, required: true, placeholder: "z. B. Server restart in 10 minutes" }), minutes = select({ 5: "5 Minuten", 15: "15 Minuten", 60: "1 Stunde", 360: "6 Stunden", 1440: "1 Tag" }, "15");
    const banner = (text, m) => act(text ? "Laufband zeigen" : "Laufband beenden", (reason) => api("admin_banner", { reason, data: { text, minutes: m } }), { text: text ? `„${text}“ erscheint bei allen, die gerade spielen, innerhalb einer Minute.` : "" });
    return [h("h1", {}, "Betrieb"), h("div", { className: "halves" },
        section("Laufband im Spiel", h("p", { className: "dim" }, "Ein kurzer Satz auf Englisch über dem laufenden Spiel. Das Spiel zeigt ihn ab der Version, die das Laufband kennt."), o.banner.id && h("p", { className: "hint" }, `Läuft ${until(o.banner.until)}: „${o.banner.text}“ `, button("Beenden", () => banner("", 0))),
            h("form", { onsubmit: (e) => { e.preventDefault(); banner(line.value.trim(), Number(minutes.value)); } }, h("label", {}, h("span", {}, "Text"), line), h("label", {}, h("span", {}, "Wie lange"), minutes), h("button", { className: "main" }, "Zeigen"))),
        section("Wartung", h("p", { className: "dim" }, "Mit Wartung ist das Spiel für alle außer Testern zu. Wer spielt, sieht den Text."), s.maintenance && h("p", { className: "alarmbox" }, `Wartung ist an: „${s.maintenance}“`),
            h("form", { onsubmit: (e) => { e.preventDefault(); send(s.maintenance ? "Text ändern" : "Wartung einschalten", { maintenance: maintenance.value.trim() }, "Niemand außer Testern kann dann spielen.", true); } }, h("label", {}, h("span", {}, "Text für die Spieler (Englisch)"), Object.assign(maintenance, { required: true })),
                h("div", { className: "row" }, h("button", { className: "danger" }, s.maintenance ? "Text ändern" : "Wartung einschalten"), s.maintenance && button("Wartung beenden", () => send("Wartung beenden", { maintenance: "" }, "Alle können wieder spielen.", false), "main")))),
        section("Funktionen", facts(switches)),
        section("Mindestversion", h("p", { className: "dim" }, "Ältere Apps müssen erst ein Update laden."), h("form", { onsubmit: (e) => { e.preventDefault(); send("Mindestversion setzen", { minVersion: version.value }, `Wer eine ältere Version als ${version.value} hat, kann erst nach dem Update weiterspielen.`, true); } }, h("label", {}, h("span", {}, "Version"), version), h("button", {}, "Setzen"))),
        section("Sicherung", facts([["Letzte Sicherung", o.lastBackup ? `${date(o.lastBackup)} (${ago(o.lastBackup)})` : "noch keine"], ["Aufbewahrt", "14 Tage auf dem Server"], ["Datenbank", num(Math.round(o.databaseBytes / 1048576)) + " MB"]])))];
}

// ----- Admins -----
export async function admins() {
    const { admins: list } = await get("admin_user_list");
    const change = (a, role, disabled, title) => act(title, (reason) => api("admin_user_change", { reason, data: { name: a.name, role, disabled } }), { danger: disabled, text: "Gilt sofort, auch wenn diese Person gerade angemeldet ist." });
    return [h("h1", {}, "Admins"), h("p", { className: "dim" }, "Neue Zugänge legst du auf dem Server an, dort wählt jeder sein Passwort selbst. Wie das geht, steht in Multiplayer/admin/README.md."),
        table(["Name", "Rolle", "Angelegt", "Letzte Änderung", ""], list.map((a) => {
            const self = a.name === app.me.name, role = select(ROLE_NAMES, a.role);
            role.disabled = self || a.disabled;
            role.setAttribute("aria-label", "Rolle von " + a.name);
            role.addEventListener("change", () => { const next = role.value; role.value = a.role; change(a, next, a.disabled, "Rolle ändern"); });
            return [h("b", {}, a.name, self && " (du)"), role, date(a.created), ago(a.lastAction), self ? "" : a.disabled ? button("Zugang wieder geben", () => change(a, a.role, false, "Zugang geben")) : button("Zugang entziehen", () => change(a, a.role, true, "Zugang entziehen"), "danger")];
        }), "Keine Admins."),
        section("Was die Rollen dürfen", facts([[ROLE_NAMES.owner, "alles"], [ROLE_NAMES.support, "sperren, stummschalten, schreiben, Kopien wiederherstellen, neu verbinden lassen, Protokoll lesen"], [ROLE_NAMES.moderation, "bis 30 Tage sperren, stummschalten, schreiben, Meldungen bearbeiten"], [ROLE_NAMES.read, "nur ansehen"]]))];
}

// ----- Log -----
export async function log() {
    let lines = [], page = 0, more = true;
    const box = h("div"), who = select({ "": "Alle Admins" }), what = select({ "": "Alles" });
    const draw = () => {
        const options = (s, key, name) => { const old = s.value, first = s.options[0]; s.replaceChildren(first, ...[...new Set(lines.map((l) => l[key]))].sort().map((v) => h("option", { value: v }, name(v)))); s.value = old; };
        options(who, "admin", (x) => x);
        options(what, "action", actionName);
        box.replaceChildren(logTable(lines.filter((l) => (!who.value || l.admin === who.value) && (!what.value || l.action === what.value))), ...(more ? [h("div", { className: "row" }, button("Ältere laden", load))] : []));
    };
    const load = async () => { const next = (await get("admin_log", { page: page++ })).lines; more = next.length === 100; lines = lines.concat(next); draw(); };
    who.setAttribute("aria-label", "Admin");
    what.setAttribute("aria-label", "Was");
    who.addEventListener("change", draw);
    what.addEventListener("change", draw);
    await load();
    return [h("h1", {}, "Protokoll"), h("div", { className: "row" }, who, what, h("span", { className: "dim" }, "Einträge lassen sich nicht ändern oder löschen.")), box];
}
