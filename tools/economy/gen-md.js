// Writes the whole artifact content as one Markdown document.
const fs = require("fs");
global.ECON = require("./data.js"); require("./data2.js");
const E = global.ECON, C = require("./checks.js")(E), R = E.rarities, by = C.byId;
const N = id => by[id] ? by[id].name : id === "crystals" ? "Crystals" : id === "top_duster" ? "Caravan Duster" : id;
const list = l => l.map(([id, n]) => `${n} ${N(id)}`).join(", ");
const tagDe = t => (E.tags.find(x => x.key === t) || { de: t }).de;
const cell = v => String(v ?? "–").replace(/\|/g, "/");
const table = (h, rows) => [`| ${h.join(" | ")} |`, `| ${h.map(() => "---").join(" | ")} |`, ...rows.map(r => `| ${r.map(cell).join(" | ")} |`)].join("\n");
const trader = id => E.traders.find(t => t.id === id).name;
const out = [];
const P = (...l) => out.push(...l, "");

const oldDeals = E.barters.filter(b => b.st !== "neu");
P("# Dustline Economy (Artifact als Markdown)",
  `Stand: 2026-12-20. Export des Artifacts https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat). Beide kommen aus denselben Daten, Begründungen und Architektur stehen in \`docs/superpowers/specs/2026-12-20-economy-design.md\`. Alle Zahlen sind Vorschläge bis zum Balancing. Namen im Spiel englisch, Text deutsch.`,
  "Status in den Tabellen: **neu** = neues Item, **geändert** = bestehendes Asset mit neuen Werten, leer = unverändert.");

P("## Überblick",
  table(["Kennzahl", "Wert"], [
    ["Items gesamt", E.items.length], ["davon neu", E.items.filter(i => i.status === "neu").length],
    ["Tauschwaren", E.items.filter(i => i.cat === "Barter").length], ["Rezepte", E.recipes.length],
    ["Barter-Deals neu", E.barters.filter(b => b.st === "neu").length],
    ["Alte Deals, die Geld drucken", `${oldDeals.filter(b => !C.barter(b).ok).length} von ${oldDeals.length}`]
  ]));
P("### Stufenkette",
  table(["Stufe", "Was", "Woher", "Wohin"], [
    ["0 Fund", "alles im Raid", "Container, Leichen, Bosse", "Lager"],
    ["1 Rohstoff und Tauschware", "4 Rohstoffe, Tauschwaren in 9 Tags", "Fund, Händler, Tauschbrett, Zerlegen", "Verkauf, Barter, Werkbank, Sammlungen"],
    ["2 Komponente", E.items.filter(i => (i.cat === "Component" || i.comp)).length + " Bauteile", "nur Werkbank", "Schmieden, Barter"],
    ["3 Produkt", "Waffen, Rüstung, Rucksäcke, Mods, Munition, Medizin, Granaten", "Schmieden, Händler, Barter, Fund", "Ausrüsten, Verkauf, Zerlegen"],
    ["4 Prestige", "Legendary und Unique", "Bosse, Karawane, Sammlungen", "Top-Deals, dauerhafte Boni"]
  ]),
  "Rückwärts: Zerlegen (40 bis 60 % Wert). Seitwärts: Tauschbrett (3 gleiche Stufe → 1 nächste Stufe, gleicher Tag). Senken: Rezepte, Barter, Sammlungen, Tod im Raid. Veredeln lohnt sich zum Benutzen, nie zum Verkaufen.");
P("### Seltenheit",
  table(["Stufe", "Name", "Farbe", "Basiswert", "Anteil GDD"], R.map(r => [r.id + 1, `${r.key} (${r.de})`, r.color, r.base, r.share + " %"])),
  "Verkaufswert = Basiswert × Kategorie-Faktor × Item-Faktor (0,5 bis 2).");
P("### Kategorien und Tags",
  table(["Kategorie", "Enum", "Faktor", "Händler-Aufschlag"], Object.entries(E.categories).map(([k, c]) => [c.de + (c.isNew ? " (neu)" : ""), "`" + k + "`", c.K, c.markup ? c.markup + "×" : "nicht käuflich"])),
  "Tags: " + E.tags.map(t => `${t.de} (\`${t.key}\`)`).join(", ") + ".");

// item catalog grouped
P("## Item-Katalog");
const cats = Object.keys(E.categories);
const groups = {};
E.items.forEach(i => { const k = i.cat + "|" + (i.sub || ""); (groups[k] = groups[k] || []).push(i); });
for (const k of Object.keys(groups).sort((a, b) => cats.indexOf(a.split("|")[0]) - cats.indexOf(b.split("|")[0]) || a.localeCompare(b))) {
  const [cat, sub] = k.split("|"), items = groups[k].sort((a, b) => a.r - b.r || a.sell - b.sell);
  const withStats = items.some(i => i.st), withBlurb = items.some(i => i.d);
  const head = ["Item", "id", "Seltenheit", "Tags", "Größe", "Stapel", "Verkauf", "Kauf", "Status"];
  if (withStats) head.splice(4, 0, "Werte");
  P(`### ${E.categories[cat].de}${sub ? " · " + sub : ""} (${items.length})`,
    table(head, items.map(i => {
      const row = [i.name + (i.boss ? ` (Boss: ${i.boss})` : ""), "`" + i.id + "`", R[i.r].key, i.tags.map(tagDe).join(", ") || "–", i.size, i.stack,
        i.was && i.was.sell !== i.sell ? `${i.was.sell} → ${i.sell}` : i.sell, i.was && i.was.buy !== i.buy ? `${i.was.buy || "–"} → ${i.buy || "–"}` : (i.buy || "–"),
        i.status === "neu" ? "**neu**" : i.status === "anders" ? "**geändert**" : ""];
      if (withStats) row.splice(4, 0, i.st || "–");
      return row;
    })));
  if (withBlurb) P(items.filter(i => i.d).map(i => `- *${i.name}:* „${i.d}“`).join("\n"));
}

P("## Werkbank und Schmieden", "Neues Gebäude Workbench (entschieden; Vorschlag 100 Münzen, 5 Level). „Raus / rein“ = Verkaufswert des Ergebnisses gegen Zutaten plus Gebühr, raus ist nie größer.");
for (const st of [...new Set(E.recipes.map(r => r.st))])
  P(`### ${st}`, table(["Ergebnis", "Level", "Zutaten", "Gebühr", "Zeit", "Bauplan", "Raus / rein"],
    E.recipes.filter(r => r.st === st).sort((a, b) => a.lvl - b.lvl).map(r => { const x = C.recipe(r); return [`${r.n > 1 ? r.n + "× " : ""}${N(r.out)}`, r.lvl, list(r.in), r.coins, r.min + " min", r.bp ? N(r.bp) : "–", `${x.out} / ${x.cost}`]; })));
P("### Zerlegen", "Nur ab Uncommon. Tauschwaren geben 40 bis 60 % ihres Werts. Ausrüstung gibt die Hälfte der Rezept-Zutaten, abgerundet (meist 15 bis 30 %).",
  table(["Item", "Ergibt", "Anteil"], E.dismantle.map(d => [N(d.item), list(d.out), C.dismantle(d).pct + " %"])));

P("## Händler",
  table(["Händler", "Ort", "Kauft an", "Vorliebe (+15 %)"], E.traders.map(t => [t.name, t.building, t.buys.join(", "), t.likes.map(tagDe).join(", ")])),
  "Der Scrap Dealer kauft alle Tauschwaren zu 100 %. Trophäen kauft nur die Karawane (Intel 130 %).");
P("### Rang-Rabatt", table(["Stufe", "Rabatt Kaufen", "Bonus Verkaufen"], E.ranks.map(r => [r.lvl, r.buy + " %", r.sell + " %"])),
  "Tagesgesuch: jeden Tag sucht ein Händler einen Tag zu +50 % (höchstens 10 Stück), gewürfelt aus dem Datum, offline. Bestand ab Rare: 5 / 2 / 1 je Nachschub (6 Stunden oder 3 Raids).");

P("## Barter-Deals", "Erlaubt: Warenwert zwischen 1,1× Verkaufswert des Ergebnisses und 0,7× Münzpreis. Darunter druckt der Deal Geld.");
const bt = l => table(["Stufe", "Bekommt", "Zahlt", "Warenwert", "Erlaubt", "Limit", "Prüfung", "Status"], l.sort((a, b) => a.lvl - b.lvl).map(b => {
  const x = C.barter(b);
  return [b.t === "caravan" ? "–" : b.lvl, `${b.n > 1 ? b.n + "× " : ""}${b.special || N(b.out)}`, list(b.pay), x.goods, x.floor == null ? "–" : `${x.floor}–${x.ceil ?? "∞"}`, b.limit ? b.limit + " je Nachschub" : "frei", x.ok ? "ok" : "**" + x.note + "**", { neu: "neu", ist: "bleibt", ersetzt: "wird ersetzt" }[b.st]];
}));
for (const t of E.traders) P(`### ${t.name}`, bt(E.barters.filter(b => b.t === t.id)));

P("## Tauschbrett", "3 Tauschwaren derselben Seltenheit mit gemeinsamem Tag → 1 zufällige der nächsten Stufe mit diesem Tag. Höchstens 5 am Tag, nie zu Unique. Im Schnitt etwa 20 % Wertverlust, dafür gezielt.",
  table(["Von", "Nach", "Gebühr"], E.swap.map(s => [R[s.from].key, R[s.from + 1].key, s.fee + " Münzen"])));
P("## Dust Caravan", `Kommt nach jedem 4. Raid und bleibt 2 Raids (Raid 5–6, 9–10, 13–14 …). 4 Angebote aus dem Pool oben, Seed = Raid-Nummer. Kristalle höchstens ${E.traders.find(t => t.id === "caravan").crystalWeeklyCap} pro Woche.`);
P("## Sammlungen", `Am Ältestenplatz. Je ein Stück abgeben (wird verbraucht). Der Bonus hält ${E.collectionRaids} Raids, danach lässt sich die Sammlung neu füllen. Nur über Funde, nie für Kristalle.`,
  table(["Sammlung", "Abgeben", "Bonus", "Gebundener Wert"], E.collections.map(c => [c.name, c.need.map(N).join(", "), c.bonus, c.need.reduce((s, id) => s + by[id].sell, 0)])));

P("## Loot", table(["Map", ...R.map(r => r.key), "Münzen je Raid"], E.lootByMap.map(m => [m.map, ...m.w.map(v => v + " %"), m.coins])),
  "Unique nur vom Boss (Trophäe beim ersten Sieg sicher, danach 25 %; Boss-Waffen, -Rüstung und Moonshine 5 % je Sieg). Nachts Gewichte ab Rare × 1,3.",
  table(["Container", "Bevorzugte Tags", "Anteil Tauschwaren"], E.containers.map(c => [c.name, c.tags[0] === "*" ? "alle" : c.tags.map(tagDe).join(", "), c.barter + " %"])));

P("## Systeme", "Was die neuen Items an Mechanik brauchen.",
  table(["System", "Stand", "Für", "Umsetzung"], E.mechanics.map(m => [m.name, m.state, m.need, m.note])));
P("### Präfixe", `Nur auf Waffen und Rüstung aus Raids. Chance: ${E.affixChance.slice(0, 5).map((c, r) => `${R[r].key} ${c} %`).join(", ")}.`,
  table(["Präfix", "Wirkung", "Wert", "Ab"], E.affixes.map(a => [a.name, a.fx, "× " + String(a.value).replace(".", ","), a.from])));

const allB = E.barters.filter(b => b.st !== "ersetzt");
const mk = E.items.filter(i => i.buy && i.sell);
const refs = [...E.recipes.flatMap(r => [r.out, ...r.in.map(x => x[0])]), ...E.barters.flatMap(b => [b.out, ...b.pay.map(x => x[0])]), ...E.collections.flatMap(c => c.need), ...E.dismantle.flatMap(d => [d.item, ...d.out.map(x => x[0])])].filter(id => !["crystals", "top_duster"].includes(id));
P("## Invarianten", table(["#", "Regel", "Erfüllt"], [
  [1, "Kaufpreis mindestens 1,6× Verkaufswert, auch mit Rang, Vorliebe, Tagesgesuch und Old World zusammen", `${mk.filter(i => C.markup(i).ok).length} / ${mk.length}`],
  [2, "Jeder Barter-Deal liegt im erlaubten Band (ohne ersetzte)", `${allB.filter(b => C.barter(b).ok).length} / ${allB.length}`],
  [3, "Kein Rezept bringt beim Verkauf mehr als Zutaten plus Gebühr", `${E.recipes.filter(r => C.recipe(r).ok).length} / ${E.recipes.length}`],
  [4, "Zerlegen einer Tauschware gibt 40 bis 60 %", `${E.dismantle.filter(d => C.dismantle(d).ok).length} / ${E.dismantle.length}`],
  [5, "Mittlerer Verkaufswert steigt je Kategorie mit der Seltenheit", `${cats.length - C.rarityOrder().length} / ${cats.length}`],
  [6, "Jede id existiert im Katalog", `${refs.filter(id => by[id]).length} / ${refs.length}`]
]));

fs.writeFileSync(process.argv[2], out.join("\n"));
console.log("written", process.argv[2], out.join("\n").length, "chars");
