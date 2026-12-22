const fs = require("fs");
global.ECON = require("./data.js"); require("./data2.js");
const E = global.ECON, M = require("./motifs.js"), R = E.rarities;
const have = new Set(["scope_reddot", "scope_2x", "scope_4x", "scope_thermal"]);
const items = E.items.filter(i => i.status === "neu" && !have.has(i.id));
const missing = items.filter(i => !M[i.id]).map(i => i.id);
if (missing.length) { console.log("MISSING", missing); process.exit(1); }
const pk = i =>
  i.boss || i.r === 5 ? "P8" :
  i.cat === "Barter" || i.cat === "Valuable" ? "P1" :
  (i.cat === "Component" || i.comp) ? "P2" :
  i.cat === "Consumable" ? "P3" :
  i.sub === "Waffe" || i.cat === "Mod" || i.cat === "Ammo" ? "P4" :
  i.cat === "Key" || i.cat === "Blueprint" || i.cat === "Quest" ? "P5" :
  i.cat === "Throwable" ? "P6" : "P7";
const PK = {
  P1: ["Tauschwaren und Wertsachen", "W2", "Kommen als Erstes ins Spiel. Sie liegen im Raid überall, deshalb sind sie am wichtigsten."],
  P2: ["Komponenten", "W3", "Für die Werkbank."],
  P3: ["Essen, Medizin, Stims", "W8", "Stims haben alle dieselbe Form (dicker Autoinjektor), nur Farbe und Symbol wechseln."],
  P4: ["Schusswaffen, Mods, Munition", "W10", "Waffen wie die bisherigen Waffen-Icons, diagonal. Die vier Visiere gibt es schon (`scope_*`)."],
  P5: ["Schlüssel, Karten, Baupläne, Questitems", "W11 und Q", "Baupläne alle gleich aufgebaut: eingerollte Blaupause mit weißer Zeichnung des Items, Randfarbe nach Seltenheit. Questitems sind Dokumente und Kisten, alle ohne Seltenheits-Leuchten, nur mit dünnem gelbem Rand als Questzeichen."],
  P6: ["Granaten, Fallen, Lärm", "W12", ""],
  P7: ["Rüstung und Rucksäcke", "W10 bis W12", "Wie die bisherigen Rüstungs-Icons."],
  P8: ["Boss-Unikate und Trophäen", "W2 und W13", "Einzigartig: dezentes rotes Leuchten am Rand, wirken wertvoll und bedrohlich."]
};
const UI = [
  ["bld_workbench", "Gebäude-Icon wie die anderen Gebäude: offene Holzwerkstatt mit Werkbank, Schraubstock, Werkzeugwand, kleine Lampe. Isometrisch."],
  ["ui_swap_board", "UI-Symbol, frontal: Holzbrett mit drei kleinen Kisten links, Pfeil, eine größere goldene Kiste rechts."],
  ["ui_caravan", "UI-Symbol, frontal: Planwagen mit Stoffdach, von einem Ochsen gezogen, Staubwolke. Orange und Braun."],
  ["ui_collection", "UI-Symbol, frontal: Regal mit drei Fächern, zwei gefüllt (Uhr, Ring), eins leer mit gestricheltem Umriss."],
  ["ui_daily_demand", "UI-Symbol, frontal: Kreidetafel-Schild mit nach oben zeigendem grünem Pfeil und Münze."],
  ["ui_uses", "UI-Symbol, frontal: Schlüssel mit kleinem Kreis-Zähler daneben (Ring halb gefüllt)."],
  ["ui_learn", "UI-Symbol, frontal: aufgerollte Blaupause mit grünem Haken."],
  ["ui_dismantle", "UI-Symbol, frontal: Schraubenschlüssel und Hammer gekreuzt über einem zerbrochenen Zahnrad."],
  ["ui_prefix", "UI-Symbol, frontal: kleiner Stern mit Funken, goldener Rand."],
  ["tag_tools", "Kleines rundes Abzeichen, frontal: Schraubenschlüssel. Kupferbraun."],
  ["tag_electric", "Kleines rundes Abzeichen: Blitz. Kristallblau."],
  ["tag_chemical", "Kleines rundes Abzeichen: Reagenzglas. Hellgrün."],
  ["tag_medical", "Kleines rundes Abzeichen: Kreuz. Hellrot."],
  ["tag_household", "Kleines rundes Abzeichen: Tasse. Sandfarben."],
  ["tag_fuel", "Kleines rundes Abzeichen: Tropfen mit Flamme. Orange."],
  ["tag_valuable", "Kleines rundes Abzeichen: Edelstein. Gold."],
  ["tag_intel", "Kleines rundes Abzeichen: Auge auf Papier. Violett."],
  ["tag_trophy", "Kleines rundes Abzeichen: Schädel mit Krone. Rot."]
];
const out = [];
out.push(`# Icon-Liste Wirtschaft (Stand 20.12.2026)`, ``,
`Neue Items aus \`docs/wirtschaft-katalog.md\`, in Paketen nach Bau-Reihenfolge. ${items.length} Item-Icons plus ${UI.length} UI-Symbole. Die vier Visiere (\`scope_reddot\`, \`scope_2x\`, \`scope_4x\`, \`scope_thermal\`) sind schon geliefert und fehlen deshalb hier.`, ``,
`**Dateiname = Spalte „Datei“**, genau so (Item-ID). Dann ordnet \`tools/import_icons.py\` sie ohne Raten zu. Ablage wie immer in \`Icon Dump/ErstellteIcons/\`. Ein Paket reicht, bevor die passende Phase gebaut wird; bis dahin springt ein Platzhalter ein.`, ``,
`## Technische Vorgaben (wie bisher)`, ``,
`- PNG, transparent, quadratisch, **512 x 512 px**. Motiv füllt etwa 80 %, Rand frei. Ein Icon pro Datei.`,
`- Stil: weicher, sauberer Low-Poly-Look wie im Spiel, dunkle Kontur ca. 3 px \`#1E2230\`, Licht von oben links, **kein Text im Bild**, kein Hintergrundkasten. Items leicht schräg von oben (Isometrie), UI-Symbole frontal und flach.`,
`- Palette: Dunkelblau \`#1E2230\` / \`#2A2F45\`, Orange \`#F2A33A\`, Gold \`#F2C94C\`, Kristallblau \`#5CC8FF\`, Grün \`#5ED97B\`, Rot \`#D9534F\`.`,
`- Seltenheit sieht man am Rahmen im Spiel, nicht am Icon. Nur Einzigartig (Boss) bekommt ein dezentes rotes Leuchten, Baupläne eine Randfarbe.`, ``,
`**Gemeinsamer Vorspann für jeden Gemini-Auftrag** (einmal vor die Beschreibung kopieren):`,
`> Erzeuge ein einzelnes Spiel-Icon, 512 x 512 Pixel, transparenter Hintergrund, im Stil eines sauberen, weichen Low-Poly-Mobile-Spiels (wie Clash of Clans, leicht abgenutzt, post-apokalyptisch aber freundlich). Dunkle Kontur von etwa 3 Pixeln in der Farbe #1E2230. Weiches Licht von oben links, leichte Schattierung, kräftige aber nicht zu gesättigte Farben. Das Motiv füllt etwa 80 Prozent der Fläche, mit freiem Rand. Kein Text, keine Buchstaben, kein Hintergrundkasten. Ansicht: Items leicht schräg von oben (Isometrie), UI-Symbole frontal und flach.`, ``,
`Tipp: Mehrere Icons pro Anfrage gehen schneller, wenn du Gemini ein Raster bestellst („4 Icons nebeneinander, gleicher Stil“). Ich schneide sie dann zu, wenn die Reihenfolge stimmt und du die Datei z. B. \`P1-01_rusty_bolts+duct_tape+tin_can+matchbox.png\` nennst.`, ``,
`## Übersicht`, ``, `| Paket | Inhalt | Phase | Anzahl |`, `|---|---|---|---|`);
const groups = {};
items.forEach(i => (groups[pk(i)] = groups[pk(i)] || []).push(i));
Object.keys(PK).forEach(k => out.push(`| ${k} | ${PK[k][0]} | ${PK[k][1]} | ${(groups[k] || []).length} |`));
out.push(`| UI | Gebäude, Systeme, Tag-Abzeichen | W2 bis W7 | ${UI.length} |`, ``);
for (const k of Object.keys(PK)) {
  const l = (groups[k] || []).sort((a, b) => a.r - b.r || a.name.localeCompare(b.name));
  out.push(`## ${k}: ${PK[k][0]} (${PK[k][1]}, ${l.length} Icons)`, ``);
  if (PK[k][2]) out.push(PK[k][2], ``);
  out.push(`| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |`, `|---|---|---|---|---|`);
  l.forEach(i => out.push(`| \`${i.id}.png\` | ${i.name} | ${R[i.r].key} | ${M[i.id]} | |`));
  out.push(``);
}
out.push(`## UI: Gebäude, Systeme, Tag-Abzeichen (${UI.length})`, ``, `Tag-Abzeichen als 256 x 256 reicht, alle gleich groß und rund.`, ``, `| Datei | Beschreibung für Gemini | DONE |`, `|---|---|---|`);
UI.forEach(([f, d]) => out.push(`| \`${f}.png\` | ${d} | |`));
fs.writeFileSync(process.argv[2], out.join("\n") + "\n");
console.log("items", items.length, "ui", UI.length, Object.fromEntries(Object.entries(groups).map(([k, v]) => [k, v.length])));
