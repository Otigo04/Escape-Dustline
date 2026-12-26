// Letters and gifts, and the picker with the pictures of everything that can be given.
import { $, h, app, api, act, get, can, button, select, thing, goodsOf, KINDS, num } from "./lib.js";

const CATEGORIES = { "": "Alle", equipment: "Ausrüstung", ammo: "Munition", throwable: "Granaten", consumable: "Medizin und Essen", material: "Material", component: "Bauteile", barter: "Tauschware", valuable: "Wertsachen", key: "Schlüssel", blueprint: "Baupläne" };
const RARITIES = ["common", "uncommon", "rare", "epic", "legendary", "unique"];

// Lets the admin choose one thing and calls done(kind, id).
export function pick(done, onlyItems = false) {
    let kind = "ITEM";
    const box = h("div", { className: "goods" }), search = h("input", { type: "search", placeholder: "Suchen", "aria-label": "Suchen", oninput: () => fill() });
    const category = select(CATEGORIES);
    category.setAttribute("aria-label", "Art des Items");
    category.addEventListener("change", () => fill());
    const kinds = h("div", { className: "chips", role: "group", "aria-label": "Was" });
    const choose = (id) => { $("picker").close(); done(kind, id); };
    function fill() {
        kinds.replaceChildren(...Object.entries(KINDS).map(([k, label]) => { const b = button(label, () => { kind = k; if (k === "COINS" || k === "CRYSTALS") choose(""); else fill(); }, "chip"); b.setAttribute("aria-pressed", k === kind); return b; }));
        kinds.hidden = onlyItems;
        category.hidden = kind !== "ITEM";
        const text = search.value.trim().toLowerCase();
        const list = Object.entries(goodsOf(kind)).filter(([id, g]) => g.c !== "quest" && (kind !== "ITEM" || !category.value || g.c === category.value) && (g.n.toLowerCase().includes(text) || id.includes(text)))
            .sort((a, b) => RARITIES.indexOf(b[1].r) - RARITIES.indexOf(a[1].r) || a[1].n.localeCompare(b[1].n));
        box.replaceChildren(...list.map(([id]) => { const t = thing(kind, id); return h("button", { type: "button", className: "slot " + t.rarity, title: t.note, onclick: () => choose(id) }, h("span", { className: "frame" }, t.picture), h("span", { className: "name" }, t.name)); }));
        if (!list.length) box.append(h("p", { className: "empty" }, "Nichts gefunden."));
    }
    fill();
    $("picker").replaceChildren(h("div", { className: "row" }, h("h2", {}, "Was soll es sein?"), button("Schließen", () => $("picker").close(), "quiet")), kinds, h("div", { className: "row" }, search, category), box);
    $("picker").showModal();
    search.focus();
}

// Starting points. The players read English.
const TEMPLATES = {
    "": { name: "Leer beginnen" },
    sorry: { name: "Entschuldigung für einen Fehler", subject: "Sorry about that", body: "Hey Survivor,\n\nsomething went wrong on our side. We fixed it, and here is a little something for the trouble.\n\nSee you out there!", gifts: [{ kind: "COINS", id: "", count: 2000 }, { kind: "CRATE", id: "raider", count: 1 }] },
    lost: { name: "Verlorenes ersetzen", subject: "Your items are back", body: "Hey Survivor,\n\nwe looked into it and you are right. Here is what you lost.\n\nThanks for telling us!", gifts: [] },
    welcome: { name: "Willkommen", subject: "Welcome to the Dustline", body: "Hey Survivor,\n\ngood to have you here. This should help with the first raids.\n\nStay low, get out alive.", gifts: [{ kind: "COINS", id: "", count: 500 }, { kind: "ITEM", id: "medkit", count: 2 }, { kind: "CRATE", id: "scrap", count: 1 }] },
    tester: { name: "Dank an Tester", subject: "Thank you for testing", body: "Hey Survivor,\n\nyour feedback makes the game better. Take this as a thank you!", gifts: [{ kind: "CRYSTALS", id: "", count: 200 }, { kind: "CRATE", id: "warlord", count: 1 }] },
    bug: { name: "Danke für den Bug-Report", subject: "Thanks for your bug report", body: "Hey Survivor,\n\nyour report helped us find a bug, and it is fixed now. This is for you.\n\nKeep them coming!", gifts: [{ kind: "COINS", id: "", count: 1000 }] },
    warning: { name: "Verwarnung", subject: "Please keep it friendly", body: "Hey Survivor,\n\nwe got reports about your messages. Please be fair to other players. If it goes on, we have to mute your chat.", gifts: [] },
    event: { name: "Geschenk an alle", subject: "A gift for everyone", body: "Hey Survivors,\n\nthank you for playing! Here is a gift for all of you.", gifts: [{ kind: "CRATE", id: "raider", count: 1 }] }
};

// to: account ids, or "all". start: a letter to begin with.
export async function write(to, name, start = null, template = "") {
    if (template) start = { ...TEMPLATES[template], attachments: can("gift") ? TEMPLATES[template].gifts : [] };
    const all = to === "all", count = all ? (await get("admin_mail_list")).players : to.length;
    const mailId = "srv-" + [...crypto.getRandomValues(new Uint8Array(6))].map((b) => b.toString(16).padStart(2, "0")).join("");
    const from = h("input", { value: start?.from ?? "Dustline Team", maxLength: 30, required: true }), subject = h("input", { value: start?.subject ?? "", maxLength: 60, required: true });
    const body = h("textarea", { rows: 6, maxLength: 1500, required: true, value: start?.body ?? "" }), days = h("input", { type: "number", min: 1, max: 90, value: 30, required: true });
    const later = h("input", { type: "checkbox" }), typed = h("input", { inputMode: "numeric", required: true, placeholder: String(count) });
    const rows = h("div", { className: "giftrows" });
    const add = (kind, id, n = 1) => {
        if (rows.children.length >= 6) return;
        const t = thing(kind, id), amount = h("input", { type: "number", min: 1, value: n, required: true, "aria-label": "Menge" });
        const row = h("div", { className: "giftrow" }, h("span", { className: "slot small " + t.rarity }, h("span", { className: "frame" }, t.picture)), h("span", {}, t.name), amount, button("Entfernen", () => row.remove(), "quiet"));
        row.gift = () => ({ kind, id, count: Number(amount.value) });
        rows.append(row);
    };
    (start?.attachments ?? []).forEach((g) => add(g.kind, g.id, g.count));
    const choice = select(Object.fromEntries(Object.entries(TEMPLATES).map(([k, t]) => [k, t.name])));
    choice.value = template;
    choice.addEventListener("change", () => {
        const t = TEMPLATES[choice.value];
        subject.value = t.subject ?? "";
        body.value = t.body ?? "";
        rows.replaceChildren();
        if (can("gift")) (t.gifts ?? []).forEach((g) => add(g.kind, g.id, g.count));
    });
    const gift = can("gift") && h("div", { className: "field" }, h("span", {}, "Geschenke, höchstens 6"), rows, button("Geschenk aussuchen", () => pick((kind, id) => add(kind, id, kind === "COINS" ? 1000 : kind === "CRYSTALS" ? 100 : 1)), "", "ui_gift"));
    act(all ? "An alle schicken" : "Schicken", (reason) => api("admin_mail_send", { reason, data: {
        id: mailId, to, from: from.value, subject: subject.value, body: body.value, days: Number(days.value), newAccounts: later.checked, receivers: Number(typed.value), attachments: [...rows.children].map((r) => r.gift()) } }), {
        wide: true, danger: all, done: all ? "Der Brief geht in 5 Minuten raus." : "Brief geschickt.",
        text: all ? `An alle ${num(count)} Spieler. Geht nach 5 Minuten raus, bis dahin lässt er sich ohne Folgen zurückziehen.` : `An ${name}. Kommt an, sobald das Spiel im Camp nachsieht.`,
        fields: [["Vorlage", choice], ["Betreff", subject], ["Text (Spieler lesen Englisch)", body]],
        extra: [gift, h("div", { className: "pair" }, h("label", {}, h("span", {}, "Absender"), from), h("label", {}, h("span", {}, "Gültig für Tage"), days)),
            all && h("label", { className: "check" }, later, h("span", {}, "Auch für Konten, die später entstehen")), all && h("label", {}, h("span", {}, `Zur Sicherheit die Zahl der Empfänger eintippen: ${count}`), typed)]
    });
}
