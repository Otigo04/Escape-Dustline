const fs = require("fs");
const E = require("./data.js");
const C = require("./checks.js")(E);
const R = E.rarities;
const N = id => (C.byId[id] ? C.byId[id].name : id === "crystals" ? "Crystals" : id === "top_duster" ? "Caravan Duster" : id);
const list = l => l.map(([id, n]) => `${n} ${N(id)}`).join(", ");
const tagDe = t => (E.tags.find(x => x.key === t) || { de: t }).de;
const row = a => `| ${a.join(" | ")} |`;
const table = (head, rows) => [row(head), row(head.map(() => "---")), ...rows.map(row)].join("\n");
const out = {};

out.RARITY = table(["Stufe", "Name (Spiel)", "Farbe", "Basiswert B", "Anteil GDD"],
  R.map(r => [r.id + 1, `${r.de} (${r.key})`, r.color, r.base, r.share + " %"]));

out.CATS = table(["Kategorie", "Enum", "Faktor K", "Händler-Aufschlag", "Status"],
  Object.entries(E.categories).map(([k, c]) => [c.de, "`" + k + "`", c.K, c.markup ? c.markup + "×" : "nicht käuflich", c.isNew ? "**neu**" : "ist"]));

out.TAGS = E.tags.map(t => `\`${t.key}\` (${t.de})`).join(", ");

const itemRow = i => [i.name, "`" + i.id + "`", R[i.r].key, i.tags.map(tagDe).join(", ") || "–", i.size, i.stack, i.sell, i.buy || "–"];
const head = ["Item", "id", "Seltenheit", "Tags", "Größe", "Stapel", "Verkauf", "Kauf"];
out.BARTER = table(head, E.items.filter(i => i.cat === "Barter").sort((a, b) => a.r - b.r || a.sell - b.sell).map(itemRow));
out.BOSS = table(["Trophäe", "Boss"], E.items.filter(i => i.boss).map(i => [i.name, i.boss]));
out.COMP = table(head, E.items.filter(i => (i.cat === "Component" || i.comp)).map(itemRow));
out.CHANGED = table(["Item", "Seltenheit", "Verkauf alt → neu", "Kauf alt → neu"],
  E.items.filter(i => i.status === "anders").map(i => [i.name, R[i.r].key, `${i.was.sell} → **${i.sell}**`, `${i.was.buy || "–"} → **${i.buy || "–"}**`]));
out.GOLDBAR = "Gold Bar (`gold_bar`, Legendary, Wertsache, Verkauf 650) kommt als neue Wertsache dazu.";

out.RECIPES = table(["Ergebnis", "Station", "Level", "Zutaten", "Münzen", "Zeit", "Wert raus / rein"],
  E.recipes.map(r => { const x = C.recipe(r); return [`${r.n > 1 ? r.n + "× " : ""}${N(r.out)}`, r.st, r.lvl, list(r.in), r.coins, r.min + " min", `${x.out} / ${x.cost}`]; }));

out.DISMANTLE = table(["Item", "Ergibt", "Anteil am Verkaufswert"],
  E.dismantle.map(d => { const x = C.dismantle(d); return [N(d.item), list(d.out), x.pct + " %"]; }));

out.TRADERS = table(["Händler", "Kauft an", "Vorliebe (+15 %)"],
  E.traders.map(t => [t.name, t.buys.join(", "), t.likes.map(tagDe).join(", ")]));
out.RANKS = table(["Händlerstufe", "Rabatt beim Kaufen", "Bonus beim Verkaufen"], E.ranks.map(r => [r.lvl, r.buy + " %", r.sell + " %"]));

const bRows = st => E.barters.filter(b => st.includes(b.st)).map(b => {
  const x = C.barter(b);
  const tname = E.traders.find(t => t.id === b.t).name;
  return [tname, b.t === "caravan" ? "–" : b.lvl, `${b.n > 1 ? b.n + "× " : ""}${N(b.out)}`, list(b.pay), x.goods, x.floor === null ? "–" : `${x.floor}–${x.ceil ?? "∞"}`, b.limit ? b.limit + " je Nachschub" : "frei", x.ok ? "ok" : "**" + x.note + "**"];
});
const bHead = ["Händler", "Stufe", "Bekommt", "Zahlt", "Warenwert", "Erlaubt", "Limit", "Prüfung"];
out.BARTER_OLD = table(bHead, bRows(["ist", "ersetzt"]));
out.BARTER_NEW = table(bHead, bRows(["neu"]).filter(r => r[0] !== "Dust Caravan"));
out.CARAVAN = table(bHead, bRows(["neu"]).filter(r => r[0] === "Dust Caravan"));

out.SWAP = table(["Von", "Nach", "Gebühr"], E.swap.map(s => [R[s.from].key, R[s.from + 1].key, s.fee + " Münzen"]));
out.COLL = table(["Sammlung", "Abgeben (je 1, wird verbraucht)", "Bonus (10 Raids)"],
  E.collections.map(c => [c.name, c.need.map(N).join(", "), c.bonus]));
out.LOOT = table(["Map", ...R.map(r => r.key), "Münzen je Raid (Ziel)"], E.lootByMap.map(m => [m.map, ...m.w.map(v => v + " %"), m.coins]));
out.CONT = table(["Container", "Bevorzugte Tags", "Anteil Tauschwaren an Würfen"], E.containers.map(c => [c.name, c.tags[0] === "*" ? "alle" : c.tags.map(tagDe).join(", "), c.barter + " %"]));

const old = E.barters.filter(b => b.st !== "neu");
out.OLDBAD = old.filter(b => !C.barter(b).ok).length;
out.OLDN = old.length;
out.NNEW = E.items.filter(i => i.status === "neu").length;
out.NBARTER = E.items.filter(i => i.cat === "Barter").length;
out.NDEALS = E.barters.filter(b => b.st === "neu").length;

let tpl = fs.readFileSync(process.argv[2], "utf8");
tpl = tpl.replace(/\{\{(\w+)\}\}/g, (_, k) => { if (!(k in out)) throw new Error("missing " + k); return out[k]; });
fs.writeFileSync(process.argv[3], tpl);
console.log("written", process.argv[3]);
