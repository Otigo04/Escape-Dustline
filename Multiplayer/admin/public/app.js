// The frame: sign-in, navigation, which page is shown.
import { $, h, clean, app, api, get, can, icon, button, ROLE_NAMES } from "./lib.js";
import { overview, players, post, reports, clans, clan, service, admins, log, badge, waitingOf } from "./pages.js";
import { player, drawBar } from "./player.js";
import { traders, drawTradeBar } from "./trade.js";

const PAGES = { "": overview, spieler: (id, more, query) => id ? player(id, more) : players(id, query), clans: (id) => id ? clan(id) : clans(), meldungen: (tab) => reports(tab), post, haendler: (id) => traders(id), betrieb: service, admins, protokoll: log };
const NAV = [["", "Übersicht", "ui_flag"], ["spieler", "Spieler", "ui_person"], ["clans", "Clans", "npc_gatekeeper"], ["meldungen", "Meldungen", "event_alarm", "chat"], ["post", "Post", "ui_mail"], ["haendler", "Händler", "act_trade", "trade"], ["betrieb", "Betrieb", "ui_settings", "service"], ["admins", "Admins", "ui_lock", "admins"], ["protokoll", "Protokoll", "set_about", "log"]];
let timer = 0, shown = 0;

async function route() {
    if (!app.me) return;
    clearInterval(timer);
    const [path, query = ""] = location.hash.replace(/^#\/?/, "").split("?"), [page, id, more] = path.split("/"), mine = ++shown;
    for (const a of $("nav").children) if (a.dataset.page === page) a.setAttribute("aria-current", "page"); else a.removeAttribute("aria-current");
    drawBar();
    $("tip").hidden = true;
    try {
        const made = await (PAGES[page] ?? overview)(id, more, query);
        if (mine !== shown || !app.me) return;
        $("page").replaceChildren(...clean([made.content ?? made]));
        drawBar();
        drawTradeBar();
        if (made.refresh) timer = setInterval(() => document.hidden || $("dialog").open || made.refresh().catch(() => {}), 5000);
    } catch (x) {
        if (mine === shown && app.me) $("page").replaceChildren(h("p", { className: "alarmbox" }, x.message), button("Noch einmal", route));
    }
}

function signIn() {
    app.me = null;
    clearInterval(timer);
    $("shell").hidden = $("bar").hidden = true;
    if ($("dialog").open) $("dialog").close();
    if ($("picker").open) $("picker").close();
    const error = h("p", { className: "alarmtext", role: "alert" });
    const name = h("input", { autocomplete: "username", required: true, autocapitalize: "none", placeholder: "ein Wort, z. B. orhan" });
    const password = h("input", { type: "password", autocomplete: "current-password", required: true });
    const code = h("input", { autocomplete: "one-time-code", inputMode: "numeric", required: true, maxLength: 7, placeholder: "6 Ziffern" });
    const go = h("button", { className: "main" }, "Anmelden");
    $("door").replaceChildren(h("form", { onsubmit: async (e) => {
        e.preventDefault();
        go.disabled = true;
        try {
            app.me = await api("sign-in", { name: name.value.trim().toLowerCase(), password: password.value, code: code.value });
            await start();
        } catch (x) {
            error.textContent = x.message;
            code.value = "";
        }
        go.disabled = false;
    } }, h("img", { src: "/game/logo.webp", alt: "Escape Dustline", width: 300, height: 182 }), h("label", {}, h("span", {}, "Name"), name), h("label", {}, h("span", {}, "Passwort"), password),
        h("label", {}, h("span", {}, "Code aus der App"), code), error, go));
    $("door").hidden = false;
    name.focus();
}

async function start() {
    app.game ??= await (await fetch("/game/catalog.json")).json();
    $("door").hidden = true;
    $("door").replaceChildren();
    $("shell").hidden = false;
    $("who").replaceChildren(h("b", {}, app.me.name), h("span", { className: "dim" }, ROLE_NAMES[app.me.role]));
    $("nav").replaceChildren(...NAV.filter((n) => !n[3] || can(n[3])).map(([page, label, picture]) => { const a = h("a", { href: "#/" + page }, icon(picture, 26), h("span", {}, label), page === "meldungen" && h("em", { id: "reports", hidden: true })); a.dataset.page = page; return a; }));
    get("admin_overview").then((o) => badge(waitingOf(o))).catch(() => {});
    route();
}

app.again = route;
app.signedOut = signIn;
$("out").addEventListener("click", async () => { await api("sign-out").catch(() => {}); signIn(); });
$("find").addEventListener("submit", (e) => { e.preventDefault(); location.hash = "#/spieler?text=" + encodeURIComponent($("findtext").value.trim()); $("findtext").value = ""; $("findtext").blur(); });
addEventListener("keydown", (e) => { if (e.key === "/" && app.me && !$("dialog").open && !/^(INPUT|TEXTAREA|SELECT)$/.test(document.activeElement.tagName)) { e.preventDefault(); $("findtext").focus(); } });
addEventListener("hashchange", () => { scrollTo(0, 0); route(); });
try { app.me = await api("me"); await start(); } catch { if (!app.me) signIn(); }
