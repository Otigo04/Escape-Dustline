// One player: who it is, everything the save holds, and everything an admin can do. Changes to the save are collected and go in together,
// because the game has to reconnect after each of them.
import { $, h, clean, app, api, act, get, can, button, section, select, date, ago, num, isBanned, isMuted, until, doing, mapName, icon, thing, itemPicture, gifts, table, facts, playerLink, mark, logTable, toast, show, download } from "./lib.js";
import { write } from "./letters.js";

const TABS = { ueberblick: "Überblick", inventar: "Inventar", fortschritt: "Fortschritt", basis: "Basis", post: "Post", sozial: "Freunde", kopien: "Kopien", verlauf: "Verlauf", rohdaten: "Rohdaten" };
const TRADERS = { weapon_dealer: ["Weapon Dealer", 5], armor_dealer: ["Armor Dealer", 4], quartermaster: ["Quartermaster", 4], scrap_dealer: ["Scrap Dealer", 4] };
const SKILLS = { searching: ["Suchen", 1], marksmanship: ["Schießen", .5], reloading: ["Nachladen", .3], throwing: ["Werfen", .3] };
const TREE = ["Nachladen", "Genauigkeit", "Feuerrate", "Schaden", "Leben", "Heilung", "Ausweichen", "Leise", "Plündern", "Flucht", "Beuteglück", "Sicherer Behälter"];
const SLOTS = { Weapon: "Waffe", Head: "Kopf", Body: "Körper", Feet: "Füße", Backpack: "Rucksack", Optic: "Visier", Muzzle: "Mündung" };

// ----- Collected changes: key -> { step, text }. They belong to one player. -----
let draft = { user: "", steps: new Map() };
let d = null, save = null;
const staged = (key) => draft.steps.get(key);
function stage(key, step, text) {
    if (step) draft.steps.set(key, { step, text }); else draft.steps.delete(key);
    drawBar();
}
export function drawBar() {
    const n = draft.steps.size, here = location.hash.startsWith("#/spieler/" + draft.user);
    $("bar").hidden = !n || !here || !app.me;
    if (!n) return;
    $("bar").replaceChildren(h("div", {}, h("b", {}, n === 1 ? "1 Änderung vorgemerkt" : `${n} Änderungen vorgemerkt`), h("span", { className: "dim" }, [...draft.steps.values()].map((s) => s.text).join(", "))),
        button("Verwerfen", () => { draft.steps.clear(); drawBar(); app.again(); }, "quiet"), button("Ansehen und übernehmen", apply, "main"));
}
function apply() {
    const id = draft.user, list = [...draft.steps.values()];
    act("Übernehmen", async (reason) => {
        // The game uploads often. Then the same steps go onto the newer save, as long as the items still lie where they did.
        for (let round = 0; ; round++) {
            const s = (await get("admin_player_get", { userId: id })).save, fresh = JSON.parse(s.json);
            for (const { step, text, was } of list.map((x) => ({ ...x, was: x.step.was })))
                if (step.do === "item") {
                    const cell = gridOf(fresh, step.where)?.[step.index];
                    if (cell?.itemId !== step.itemId || cell.count !== was) throw new Error(`„${text}“ passt nicht mehr, der Spieler hat etwas umgeräumt. Bitte verwerfen und neu vormerken.`);
                }
            try {
                await api("admin_save_edit", { reason, data: { userId: id, rev: s.rev, steps: list.map(({ step }) => { const { was, now, ...rest } = step; return rest; }) } });
                break;
            } catch (x) {
                if (x.code !== "BUSY" || round === 2) throw x;
            }
        }
        draft.steps.clear();
        drawBar();
    }, { text: "Der jetzige Spielstand bleibt als Kopie erhalten. Ist das Spiel gerade offen, holt es sich den neuen Stand im Camp nach etwa 20 Sekunden. Was es noch nicht hochgeladen hat, geht dabei verloren.",
        extra: h("ul", {}, list.map((s) => h("li", {}, s.text))), done: "Spielstand geändert." });
}

const editable = () => can("edit") && save !== null;
// A number that can be changed in place.
function number(key, label, value, max, step, min = 0) {
    if (!editable()) return num(value);
    const input = h("input", { type: "number", min, max, value: staged(key)?.step.now ?? value, "aria-label": label });
    const look = () => input.classList.toggle("changed", !!staged(key));
    input.addEventListener("change", () => {
        const n = Number(input.value);
        if (input.value === "" || !Number.isInteger(n) || n < min || n > max) { toast(`${label}: eine ganze Zahl von ${num(min)} bis ${num(max)}.`, true); input.value = value; stage(key, null); return look(); }
        stage(key, n === value ? null : { ...step(n), now: n }, `${label} ${num(value)} → ${num(n)}`);
        look();
    });
    look();
    return input;
}
const oneOff = (label, key, step, text, picture) => {
    const b = button(label, () => { stage(key, staged(key) ? null : step, text); b.setAttribute("aria-pressed", !!staged(key)); }, "", picture);
    b.setAttribute("aria-pressed", !!staged(key));
    return b;
};

const gridOf = (s, where) => where.startsWith("case:") ? s.cases?.find((c) => c.id === where.slice(5))?.cells : s[where];
const levelOf = (xp, curve) => { let left = xp ?? 0, level = 1; for (; level < 50; level++) { const s = level - 1, need = curve ? 500 + 400 * s + 22 * s * s : 350 + 160 * s + 18 * s * s; if (left < need) break; left -= need; } return level; };
const skillLevel = (xp, share) => { let left = xp ?? 0, level = 1; while (level < 10) { const s = level - 1, need = Math.round((600 + 500 * s + 350 * s * s) * share); if (left < need) break; left -= need; level++; } return level; };
const list = (x) => Array.isArray(x) ? x : [];

// ----- Tabs -----
function overview() {
    const s = save?.stats ?? {}, kills = (s.scavengerKills ?? 0) + (s.raiderKills ?? 0) + (s.bossKills ?? 0), p = d.player;
    const note = h("textarea", { rows: 3, maxLength: 2000, value: d.note?.text ?? "", placeholder: "Nur für Admins sichtbar", "aria-label": "Notiz", readOnly: !can("note") });
    return [
        section("Notiz", note, can("note") && h("div", { className: "row" }, button("Notiz speichern", async () => { try { await api("admin_note_set", { data: { userId: p.userId, text: note.value } }); toast("Notiz gespeichert."); } catch (x) { toast(x.message, true); } }),
            d.note?.text && h("span", { className: "dim" }, `zuletzt ${d.note.by}, ${ago(d.note.at)}`))),
        h("div", { className: "halves" },
            section("Im Raid", facts([["Raids", num(s.raids)], ["Entkommen", s.raids ? `${num(s.extractions)} (${Math.round(100 * s.extractions / s.raids)} %)` : "–"], ["Gestorben", num(s.deaths)], ["Kills", num(kills)], ["davon Bosse", num(s.bossKills)],
                ["Treffer", s.shotsFired ? Math.min(100, Math.round(100 * s.shotsHit / s.shotsFired)) + " %" : "–"], ["Beute nach Hause gebracht", num(s.lootValue) + " Coins"], ["Bester Raid", `${num(s.bestLootValue)} Coins, ${num(s.bestKills)} Kills`]])),
            section("Konto", facts([["Dabei seit", date(p.created)], ["Zuletzt da", p.presence ? "jetzt online" : date(p.lastSeen)], ["Version", `${p.version || "–"} ${p.platform}`], ["Clan", d.clan.id ? h("a", { href: "#/clans/" + d.clan.id }, `${d.clan.name} [${d.clan.tag}]`) : "keiner"],
                ["Tage in Folge", num(save?.dailyStreak)], ["Spielstand", d.save ? `Fassung ${d.save.rev}, ${ago(d.save.savedAt)}` : "noch keiner"], ["Konto-ID", h("span", { className: "code" }, p.userId)]]))),
        d.refused && h("p", { className: "hint" }, `Am ${date(d.refused.at)} hat der Server einen Spielstand abgelehnt, weil zu viel Fortschritt fehlte (${num(d.refused.totalXp)} XP). `, button("Vergleichen", () => compare("refused", "Abgelehnter Stand"), "quiet"))
    ];
}

function cell(where, c, index) {
    const t = thing("ITEM", c.itemId), key = `item:${where}:${index}`, change = staged(key);
    const count = change ? change.step.count : c.count;
    const tile = h("button", { type: "button", className: `slot ${t.rarity}${change ? " changed" : ""}${count === 0 ? " gone" : ""}`, title: t.name, onclick: () => open() },
        h("span", { className: "frame" }, t.picture, count > 1 && h("b", {}, num(count)), c.wear > 0 && h("i", { title: "abgenutzt" })), h("span", { className: "name" }, t.name));
    const open = () => {
        const g = app.game.items[c.itemId], amount = h("input", { type: "number", min: 0, max: 9999, value: count, disabled: !editable(), "aria-label": "Menge" });
        const set = (n) => { stage(key, n === c.count ? null : { do: "item", where, index, itemId: c.itemId, count: n, was: c.count }, n === 0 ? `${t.name} entfernen` : `${t.name} ${c.count} → ${n}`); $("dialog").close(); app.redraw(); };
        show(h("div", {}, h("div", { className: "thing" }, h("span", { className: "slot " + t.rarity }, h("span", { className: "frame" }, itemPicture(c.itemId))), h("div", {}, h("h2", {}, t.name), h("p", { className: "dim" }, `${c.itemId}, Verkauf ${num(g?.v)} Coins, höchstens ${num(g?.s ?? 1)} je Stapel`), c.wear > 0 && h("p", { className: "dim" }, `Abnutzung ${Math.round(c.wear)}`))),
            editable() ? [h("label", {}, h("span", {}, "Menge"), amount), h("div", { className: "row" }, button("Vormerken", () => { const n = Number(amount.value); if (Number.isInteger(n) && n >= 0 && n <= 9999) set(n); }, "main"), button("Entfernen", () => set(0), "danger"), button("Schließen", () => $("dialog").close(), "quiet"))]
                : button("Schließen", () => $("dialog").close())));
    };
    return tile;
}
function inventory() {
    if (!save) return h("p", { className: "empty" }, "Noch kein Spielstand.");
    const grid = (title, where, cells) => { const rows = list(cells); return section(`${title} (${rows.length})`, rows.length ? h("div", { className: "goods" }, rows.map((c, i) => cell(where, c, i))) : h("p", { className: "empty" }, "Leer.")); };
    const worth = [...list(save.stash), ...list(save.backpack), ...list(save.safeBox), ...list(save.cases).flatMap((c) => list(c.cells)), ...list(save.equipment)].reduce((n, c) => n + (app.game.items[c.itemId]?.v ?? 0) * (c.count ?? 1), 0);
    return [h("div", { className: "row" }, h("span", {}, "Verkaufswert von allem: ", h("b", {}, num(worth)), " Coins"), can("gift") && button("Item schenken", () => write([d.player.userId], d.player.name || d.player.code), "", "ui_gift"), editable() && oneOff("Alles reparieren", "repair", { do: "repair" }, "alles reparieren", "act_craft")),
        section("Angelegt", list(save.equipment).length ? h("div", { className: "goods" }, save.equipment.map((e) => {
            const t = thing("ITEM", e.itemId), key = "unequip:" + e.slot, tile = h("button", { type: "button", className: `slot ${t.rarity}${staged(key) ? " changed gone" : ""}`, title: editable() ? "Antippen: zum Entfernen vormerken" : t.name, disabled: !editable(), onclick: () => { stage(key, staged(key) ? null : { do: "unequip", slot: e.slot }, `${t.name} ablegen und entfernen`); app.redraw(); } },
                h("span", { className: "frame" }, t.picture, e.wear > 0 && h("i", { title: "abgenutzt" })), h("span", { className: "name" }, t.name), h("span", { className: "dim" }, SLOTS[e.slot] ?? e.slot));
            return tile;
        })) : h("p", { className: "empty" }, "Nichts angelegt.")),
        grid("Lager", "stash", save.stash), grid("Rucksack", "backpack", save.backpack), grid("Sicherer Behälter", "safeBox", save.safeBox), list(save.cases).filter((c) => c.level > 0).map((c) => grid(app.game.cases[c.id]?.n ?? c.id, "case:" + c.id, c.cells)),
        section(`Schlüssel (${list(save.keyRing).length})`, table(["", "Schlüssel", "Türen übrig"], list(save.keyRing).map((k) => { const t = thing("ITEM", k.id); return [h("span", { className: "mini" }, t.picture), t.name, number("key:" + k.id, t.name, k.uses, 99, (n) => ({ do: "key", id: k.id, uses: n }))]; }), "Keine Schlüssel."))];
}

function progress() {
    if (!save) return h("p", { className: "empty" }, "Noch kein Spielstand.");
    const level = levelOf(save.totalXp, save.xpCurve), pass = save.seasonPass ?? {}, quests = list(save.quests?.quests), old = !(save.skillCurve >= 1);
    return [h("div", { className: "halves" },
        section("Level und Fähigkeiten", facts([["Level", number("level", "Level", level, 50, (n) => ({ do: "level", value: n }), 1)], ["XP", num(save.totalXp)], ["Ruhm", number("renown", "Ruhm", save.renownLevel ?? 0, 1000, (n) => ({ do: "set", what: "renownLevel", value: n }))],
            ...Object.entries(SKILLS).map(([k, [label, share]]) => [label, old ? `${num(save[k + "Xp"])} XP` : number("skill:" + k, label, skillLevel(save[k + "Xp"], share), 10, (n) => ({ do: "skill", what: k, value: n }), 1)])])),
        section("Fähigkeitenbaum", facts(TREE.map((label, i) => [label, `${save.treeRanks?.[i] ?? 0} von 5`])), editable() && oneOff("Punkte zurückgeben", "tree", { do: "tree_reset" }, "Fähigkeitenbaum zurücksetzen"))),
        section("Karten", h("div", { className: "maps" }, app.game.maps.map((m) => {
            const forced = list(save.unlockedMaps).includes(m.id), open = forced || level >= m.level, key = "map:" + m.id;
            const b = editable() && m.open && (forced || !open) && oneOff(forced ? "Freigabe wegnehmen" : "Freischalten", key, { do: "map", id: m.id, open: !forced }, `${m.n} ${forced ? "nur noch ab Level " + m.level : "freischalten"}`);
            return h("div", { className: "map" + (open ? "" : " shut") }, m.art ? h("img", { src: `/game/maps/${m.id}.webp`, alt: "", loading: "lazy" }) : h("div", { className: "noart" }), h("b", {}, m.n), h("span", { className: "dim" }, !m.open ? "noch nicht im Spiel" : forced ? "dauerhaft offen" : open ? "offen" : `ab Level ${m.level}`), b);
        }))),
        h("div", { className: "halves" },
            section("Season Pass", pass.seasonId ? facts([["Season", pass.seasonId], ["Punkte", num(pass.sp)], ["Premium", pass.premium ? `ja (${{ crystals: "mit Kristallen", store: "gekauft", grant: "geschenkt" }[pass.premiumSource] ?? pass.premiumSource})` : "nein"], ["Abgeholt", `${list(pass.claimedFree).length} frei, ${list(pass.claimedPremium).length} Premium`]]) : h("p", { className: "empty" }, "Noch nie geöffnet."),
                editable() && pass.seasonId && !pass.premium && oneOff("Premium geben", "premium", { do: "premium" }, "Premium-Pass geben", "ui_level")),
            section("Aufgaben und Sammlung", facts([["Quests erledigt", num(quests.filter((q) => q.state === 2).length)], ["Quests offen", num(quests.filter((q) => q.state === 1).length)], ["Baupläne", num(list(save.blueprints).length)], ["Perks", list(save.perks).map((x) => app.game.perks[x]?.n ?? x).join(", ") || "keine"],
                ["Kleidung", num(list(save.ownedCosmetics).length)], ["Einführung", save.tutorialDone ? "geschafft" : "läuft noch"]]), editable() && !save.tutorialDone && oneOff("Einführung überspringen", "tutorial", { do: "tutorial" }, "Einführung überspringen")))];
}

function base() {
    if (!save) return h("p", { className: "empty" }, "Noch kein Spielstand.");
    const t = Date.now() / 1000, busy = [...list(save.buildings), ...list(save.crafting)].filter((x) => x.readyAt > t).length;
    return [editable() && h("div", { className: "row" }, oneOff("Alles sofort fertigstellen", "finish", { do: "finish" }, "Bauten und Werkstätten fertigstellen", "ui_build_time"), h("span", { className: "dim" }, busy ? `${busy} laufen gerade` : "gerade läuft nichts")),
        section("Gebäude", h("div", { className: "houses" }, app.game.upgradable.map((id) => {
            const b = list(save.buildings).find((x) => x.id === id) ?? { level: 1 };
            return h("div", { className: "house" }, h("img", { src: `/game/icons/bld_${id}.webp`, alt: "" }), h("b", {}, app.game.buildings[id]), h("label", {}, h("span", {}, "Stufe"), number("building:" + id, app.game.buildings[id], b.level, 10, (n) => ({ do: "building", id, level: n }), 1)), b.readyAt > t && h("span", { className: "dim" }, "Ausbau fertig " + date(b.readyAt)));
        }))),
        section("Händler", h("div", { className: "houses" }, Object.entries(TRADERS).map(([id, [name, max]]) => { const x = list(save.traders).find((y) => y.id === id) ?? { level: 1 }; return h("div", { className: "house" }, h("img", { src: `/game/portraits/${id}.webp`, alt: "" }), h("b", {}, name), h("label", {}, h("span", {}, `Rang, höchstens ${max}`), number("trader:" + id, name, x.level, max, (n) => ({ do: "trader", id, level: n }), 1))); }))),
        section("Werkstätten", table(["", "Item", "Menge", "Fertig"], list(save.crafting).map((j) => { const x = thing("ITEM", j.itemId); return [h("span", { className: "mini" }, x.picture), x.name, j.count, j.readyAt > t ? date(j.readyAt) : "abholbereit"]; }), "Gerade wird nichts hergestellt.")),
        section("Bautrupps", facts([["Gleichzeitige Ausbauten", number("builders", "Bautrupps", save.builders || 2, 5, (n) => ({ do: "set", what: "builders", value: n }), 1)]]))];
}

const LETTER = { delivered: "zugestellt", read: "gelesen", claimed: "abgeholt" };
const letters = () => section("Briefe an diesen Spieler", table(["Geschickt", "Betreff", "Geschenk", "Von", "Stand"], d.letters.map((l) => [date(l.sentUtc), h("details", {}, h("summary", {}, l.subject), h("p", { className: "letter" }, l.body)), gifts(l.attachments), l.all ? `${l.by} (an alle)` : l.by, LETTER[l.state] ?? (l.recalled ? "zurückgezogen" : l.expiresUtc < Date.now() / 1000 ? "abgelaufen" : "unterwegs")]), "Noch keine Post."));

function social() {
    const f = d.friends, rows = [[f.friends, "Freund"], [f.incoming, "fragt an"], [f.outgoing, "angefragt"], [f.blocked, "blockiert"]].flatMap(([l, what]) => l.map((x) => [playerLink(x), x.level, what]));
    return section("Freunde", table(["Spieler", "Level", ""], rows, "Keine Freunde."));
}

function summary(s) {
    const n = {};
    for (const c of [...list(s.stash), ...list(s.backpack), ...list(s.safeBox), ...list(s.cases).flatMap((x) => list(x.cells)), ...list(s.equipment)]) n[c.itemId] = (n[c.itemId] ?? 0) + (c.count ?? 1);
    return { figures: { Level: levelOf(s.totalXp, s.xpCurve), XP: s.totalXp, Coins: s.coins, Kristalle: s.crystals, Raids: s.stats?.raids, Kills: (s.stats?.scavengerKills ?? 0) + (s.stats?.raiderKills ?? 0) + (s.stats?.bossKills ?? 0), "Quests erledigt": list(s.quests?.quests).filter((q) => q.state === 2).length, ...Object.fromEntries(app.game.upgradable.map((id) => [app.game.buildings[id], list(s.buildings).find((b) => b.id === id)?.level ?? 1])) }, items: n };
}
async function compare(copy, title, restore) {
    try {
        const c = await get("admin_copy_get", { userId: d.player.userId, copy }), a = summary(save ?? {}), b = summary(JSON.parse(c.json));
        const diff = (x, y) => { const n = (y ?? 0) - (x ?? 0); return n ? h("b", { className: n > 0 ? "plus" : "minus" }, (n > 0 ? "+" : "−") + num(Math.abs(n))) : h("span", { className: "dim" }, "gleich"); };
        const items = [...new Set([...Object.keys(a.items), ...Object.keys(b.items)])].filter((i) => a.items[i] !== b.items[i]);
        show(h("div", {}, h("h2", {}, `${title} vom ${date(c.savedAt)}`), table(["", "Jetzt", "Dort", "Unterschied"], Object.keys(a.figures).map((k) => [k, num(a.figures[k]), num(b.figures[k]), diff(a.figures[k], b.figures[k])]), ""),
            h("h2", {}, "Items"), table(["", "Item", "Jetzt", "Dort", "Unterschied"], items.map((i) => { const t = thing("ITEM", i); return [h("span", { className: "mini" }, t.picture), t.name, a.items[i] ?? 0, b.items[i] ?? 0, diff(a.items[i], b.items[i])]; }), "Dieselben Items."),
            h("div", { className: "row" }, restore && button("Diesen Stand wiederherstellen", restore, "danger"), button("Schließen", () => $("dialog").close(), "quiet"))), "wide");
    } catch (x) { toast(x.message, true); }
}
function copies() {
    const restore = (c) => act("Wiederherstellen", (reason) => api("admin_save_restore", { reason, data: { userId: d.player.userId, copy: c.key } }), { danger: true, done: "Spielstand wiederhergestellt.",
        text: `Zurück auf den ${date(c.savedAt)}: ${num(c.coins)} Coins, ${num(c.totalXp)} XP. Der jetzige Stand bleibt als Kopie erhalten. Ist das Spiel offen, holt es sich den Stand im Camp nach etwa 20 Sekunden.` });
    const why = (k) => k.startsWith("admin-") ? "vor einer Änderung im Portal" : k.startsWith("replaced-") ? "vom Spieler ersetzt" : "Tageskopie";
    return section("Kopien des Spielstands", table(["Vom", "Warum", "Coins", "XP", "Version", ""], d.copies.map((c) => [date(c.savedAt), why(c.key), c.coins, c.totalXp, c.clientVersion,
        h("span", { className: "row tight" }, button("Vergleichen", () => compare(c.key, "Kopie", can("restore") && (() => restore(c)))), can("restore") && button("Wiederherstellen", () => restore(c), "danger"))]), "Noch keine Kopie. Eine entsteht jeden Tag, an dem gespielt wird."));
}

// The raw save, folded. Branches are built when they are opened, a big save has thousands of lines.
function tree(key, value) {
    if (value === null || typeof value !== "object") return h("div", {}, h("span", { className: "key" }, key), ": ", JSON.stringify(value));
    const entries = Object.entries(value), label = Array.isArray(value) ? `[${entries.length}]` : [value.id, value.itemId, value.name].find((x) => typeof x === "string") ?? "";
    const e = h("details", {}, h("summary", {}, h("span", { className: "key" }, key), " ", h("span", { className: "dim" }, label)));
    e.addEventListener("toggle", () => e.append(...entries.map(([k, v]) => tree(k, v))), { once: true });
    return e;
}
const raw = () => save ? [h("div", { className: "row" }, button("Spielstand herunterladen", () => download(`spielstand-${d.player.code.slice(1)}-${d.save.rev}.json`, d.save.json))), h("div", { className: "tree" }, Object.entries(save).map(([k, v]) => tree(k, v)))] : h("p", { className: "empty" }, "Kein lesbarer Spielstand.");

const CONTENT = { ueberblick: overview, inventar: inventory, fortschritt: progress, basis: base, post: letters, sozial: social, kopien: copies, verlauf: () => section("Was Admins hier gemacht haben", logTable(d.log, false)), rohdaten: raw };

// ----- Actions beside the tabs -----
export function mute(id) {
    const hours = select({ 1: "1 Stunde", 24: "24 Stunden", 168: "7 Tage", "-1": "dauerhaft" }), text = h("input", { maxLength: 200 });
    act("Stummschalten", (reason) => api("admin_account_flag", { reason, data: { userId: id, muteHours: Number(hours.value), text: text.value } }), { danger: true, text: "Der Spieler kann weiter mitlesen, aber nicht schreiben.", fields: [["Dauer", hours], ["Text für den Spieler (Englisch)", text]] });
}
export function banPlayer(id) {
    const days = select({ 1: "1 Tag", 7: "7 Tage", 30: "30 Tage", ...(can("banLong") ? { "-1": "dauerhaft" } : {}) }), text = h("input", { maxLength: 200 });
    act("Sperren", (reason) => api("admin_account_flag", { reason, data: { userId: id, banDays: Number(days.value), text: text.value } }), { danger: true, text: "Wirkt sofort, auch mitten im Spiel.", fields: [["Dauer", days], ["Text für den Spieler (Englisch)", text]] });
}
function actions() {
    const p = d.player, id = p.userId, name = p.name || p.code;
    const flag = (title, data, text) => act(title, (reason) => api("admin_account_flag", { reason, data: { userId: id, ...data } }), { text });
    const ban = () => banPlayer(id);
    const erase = () => act("Konto löschen", (reason) => api("admin_account_delete", { reason, data: { userId: id, days: 0 } }), { danger: true, typed: p.code, done: `${name} ist gelöscht.`, then: () => { location.hash = "#/spieler"; }, text: "Konto, Spielstand, Freunde, Post und Nachrichten verschwinden sofort und für immer. Einen Clan übernimmt das nächste Mitglied, ohne weitere Mitglieder wird er aufgelöst. Das lässt sich nicht zurücknehmen." });
    const all = () => act("Alle Daten herunterladen", async (reason) => { const r = await api("admin_account_export", { reason, data: { userId: id } }); download(`konto-${p.code.slice(1)}.json`, r.data.json); }, { text: "Alles, was der Server über diesen Spieler hat, zum Beispiel für eine Anfrage nach Datenschutzrecht.", done: "Datei gespeichert." });
    const group = (title, ...list) => { const l = clean(list); return l.length > 0 && h("div", { className: "group" }, h("h3", {}, title), l); };
    return h("div", { className: "actions" },
        group("Schreiben und schenken", can("mail") && button(can("gift") ? "Brief oder Geschenk" : "Brief schreiben", () => write([id], name), "main", "ui_mail")),
        group("Im Spiel", can("logout") && button("Neu verbinden lassen", () => act("Abmelden", (reason) => api("admin_account_logout", { reason, data: { userId: id } }), { text: "Das Spiel muss sich neu verbinden. Was noch nicht hochgeladen ist, klärt das Spiel beim nächsten Start." }), "", "raid_timer"),
            can("chat") && button("Name zurücksetzen", () => act("Name zurücksetzen", (reason) => api("admin_account_name", { reason, data: { userId: id } }), { danger: true, text: "Der Spieler heißt danach „Survivor“ mit einer Zahl und darf sich einen neuen Namen geben." }), "", "act_rename"),
            can("tester") && button(p.tester ? "Kein Tester mehr" : "Zum Tester machen", () => flag(p.tester ? "Tester-Marke entfernen" : "Als Tester markieren", { tester: !p.tester }, "Tester dürfen während der Wartung spielen und sehen Funktionen, die nur für Tester an sind."), "", "ui_check")),
        group("Strafen", can("chat") && (isMuted(p) ? button("Stumm aufheben", () => flag("Stummschaltung aufheben", { muteHours: 0 }), "", "set_sound") : button("Stummschalten", () => mute(id), "", "set_sound")),
            can("ban") && (isBanned(p) ? button("Entsperren", () => flag("Entsperren", { banDays: 0 }), "", "ui_lock") : button("Sperren", ban, "danger", "ui_lock"))),
        can("delete") && group("Konto", button("Alle Daten herunterladen", all, "", "ui_profile"), d.deleteAt ? button("Löschung zurücknehmen", () => act("Löschung zurücknehmen", (reason) => api("admin_account_delete", { reason, data: { userId: id, days: -1 } })), "", "act_done") : button("Konto löschen", erase, "danger", "act_reset"), d.deleteAt > 0 && button("Sofort löschen", erase, "danger", "act_reset")));
}

export async function player(id, tab) {
    d = await get("admin_player_get", { userId: id });
    save = null;
    try { save = JSON.parse(d.save.json); } catch { /* none, or broken */ }
    if (draft.user !== id) draft = { user: id, steps: new Map() };
    const p = d.player, tabs = h("div", { className: "tabs", role: "tablist" }), box = h("div", { className: "tab", role: "tabpanel" });
    let open = TABS[tab] ? tab : "ueberblick";
    app.redraw = () => {
        const at = scrollY;
        tabs.replaceChildren(...Object.entries(TABS).map(([k, label]) => { const b = h("button", { type: "button", role: "tab", onclick: () => { open = k; history.replaceState(null, "", `#/spieler/${id}/${k}`); app.redraw(); } }, label); b.setAttribute("aria-selected", k === open); return b; }));
        box.replaceChildren(...clean([CONTENT[open]()]));
        drawBar();
        scrollTo(0, at);
    };
    app.redraw();
    const code = button(p.code, () => navigator.clipboard.writeText(p.code).then(() => toast("Code kopiert.")), "code quiet");
    code.title = "Code kopieren";
    return [h("header", { className: "hero" },
        h("div", { className: "level", title: "Level" }, icon("ui_level", 84), h("b", {}, p.level)),
        h("div", { className: "whois" }, h("h1", {}, p.name || "Ohne Namen"), h("div", { className: "row tight" }, code, doing(p), p.tester && mark("Tester", "good"))),
        h("div", { className: "purse" }, h("label", {}, icon("ui_coin", 34), save ? number("coins", "Coins", save.coins ?? 0, 2000000000, (n) => ({ do: "set", what: "coins", value: n })) : "–"), h("label", {}, icon("ui_crystal", 34), save ? number("crystals", "Kristalle", save.crystals ?? 0, 10000000, (n) => ({ do: "set", what: "crystals", value: n })) : "–"))),
        isBanned(p) && h("p", { className: "alarmbox" }, `Gesperrt ${until(p.bannedUntil)}.`, d.flags.banText && ` Text: „${d.flags.banText}“`),
        isMuted(p) && h("p", { className: "alarmbox" }, `Im Chat stumm ${until(p.mutedUntil)}.`, d.flags.muteText && ` Text: „${d.flags.muteText}“`),
        d.deleteAt > 0 && h("p", { className: "alarmbox" }, `Dieses Konto wird in der Nacht nach dem ${date(d.deleteAt)} endgültig gelöscht.`),
        h("div", { className: "columns" }, h("div", {}, tabs, box), actions())];
}
