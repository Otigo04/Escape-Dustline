// Season-Pass: Prüfung (validate) und Abschluss-Simulation.
//   node tools/economy/pass/pass.js                      # Prüfung + Simulation der Beispiel-Saison
//   node tools/economy/pass/pass.js path/zu/pack.json    # eine andere Saison
//   node tools/economy/pass/pass.js --runs 2000 --md out.md
//   node tools/economy/pass/pass.js --compare            # Inhalt je Tier und Premium gegen Gratis nach 20/50/100 Raids
// Alle Spieler-Annahmen stehen unten in ARCH [geschätzt, abgeleitet aus tools/economy/sim, Szenario fix].
//   --orders path/zu/orders.json                       # andere Aufträge als orders.base.json
// Spec: docs/superpowers/specs/2026-12-20-battle-pass-design.md

const { load } = require("../sim/assets.js"); const GAME = load(); // Items und Kisten aus den echten Assets
const fs = require("fs");
const args = process.argv.slice(2);
const opt = (n, d) => { const i = args.indexOf("--" + n); return i >= 0 ? args[i + 1] : d; };
const file = args.find((a, i) => a.endsWith(".json") && !["--md", "--orders"].includes(args[i - 1])) || __dirname + "/pk.se.staubwinter.json";
const pack = JSON.parse(fs.readFileSync(file, "utf8"));
const P = pack.season_pass;
const byId = GAME.items;

// ---------- Prüfung ----------
const errs = [], warns = [];
const err = m => errs.push(m), warn = m => warns.push(m);
const KNOWN_EVENTS = ["raid_extract", "raid_death", "daily_claim", "quest_daily", "quest_story", "quest_weekly", "kill", "search", "boss_kill", "handin_tag", "handin_cat", "sell_coins", "craft", "raid_extract_night", "raid_extract_value", "raid_extract_streak"];
const KNOWN_KINDS = ["ITEM", "COINS", "CRYSTALS", "COSMETIC", "DECO", "TITLE", "FRAME", "WEAPON_SKIN", "CRATE", "CASE", "PERK", "PROSPERITY"];
const SHORTCUT_KINDS = ["XP_BOOST", "SP_BOOST", "TIMER_SKIP"]; // dürfen nie in einer Spur stehen (Entscheidung Orhan 24.12.: Stärke ja, Abkürzung nein)
const ALLOWED_ITEM_CATS = [0, 1, 4, 5, 6, 7]; // Verbrauch, Material, Munition, Granate, Tauschware, Komponente; Ausrüstung nur nach GEAR
// Ausrüstung: nur Premium, frühestens ab Tier und Spieler-Level je Seltenheit (wie PassValidator), höchstens zwei legendäre
const GEAR = [[1, 1], [1, 1], [1, 3], [5, 8], [28, 22]]; let legendaries = 0;
const MAX_ITEM_RARITY = 2; // r: 0 Common .. 5; Spur-Items höchstens Rare (r=2: Adrenaline, Electronics)

const tiers = P.tiers;
const tierId = new Set();
tiers.forEach((t, k) => { if (t.tier !== k + 1) err(`Tier ${t.tier}: Reihenfolge/Lücke (erwartet ${k + 1})`); if (tierId.has(t.tier)) err("Tier doppelt " + t.tier); tierId.add(t.tier); if (!(t.sp > 0)) err(`Tier ${t.tier}: sp <= 0`); });

const sum = (a, f) => a.reduce((s, x) => s + f(x), 0);
const valueOf = r => r.kind === "ITEM" ? (byId[r.id] ? byId[r.id].sell * r.count : 0) : 0;
const tot = { free: { coins: 0, crystals: 0, value: 0, cos: 0 }, premium: { coins: 0, crystals: 0, value: 0, cos: 0 } };
let maxTierCrystals = 0;
const ids = new Set();
for (const t of tiers) {
  let tc = 0;
  for (const track of ["free", "premium"]) {
    if (!t[track] || !t[track].length) err(`Tier ${t.tier} ${track}: leer`);
    for (const r of t[track] || []) {
      if (!KNOWN_KINDS.includes(r.kind)) err(`Tier ${t.tier} ${track}: unbekannte Art ${r.kind}`);
      if (SHORTCUT_KINDS.includes(r.kind)) err(`Tier ${t.tier} ${track}: Abkürzung ${r.kind}`);
      if (!(r.count >= 1)) err(`Tier ${t.tier} ${track}: count < 1`);
      if (r.kind === "ITEM") {
        const it = byId[r.id];
        if (!it) { err(`Tier ${t.tier} ${track}: Item ${r.id} nicht im Katalog`); continue; }
        if (it.slot > 0) {
          const g = GEAR[it.rarity];
          if (track === "free" || !g || r.count !== 1 || t.tier < g[0] || (t.premium_level || 0) < g[1]) err(`Tier ${t.tier} ${track}: Ausrüstung ${r.id} hier nicht erlaubt`);
          if (it.rarity === 4 && ++legendaries > 2) err("Mehr als zwei legendäre Teile");
        } else {
          if (!ALLOWED_ITEM_CATS.includes(it.category)) err(`Tier ${t.tier} ${track}: ${r.id} Kategorie ${it.category} nicht erlaubt`);
          if (it.rarity > MAX_ITEM_RARITY) err(`Tier ${t.tier} ${track}: ${r.id} Seltenheit ${it.rarity} über Klemme`);
        }
        tot[track].value += valueOf(r);
      }
      if (r.kind === "COINS") tot[track].coins += r.count;
      if (r.kind === "CRYSTALS") { tot[track].crystals += r.count; tc += r.count; }
      if (["COSMETIC", "DECO", "TITLE", "FRAME", "WEAPON_SKIN"].includes(r.kind)) {
        tot[track].cos++;
        if (ids.has(r.id)) err("Kosmetik-ID doppelt: " + r.id); ids.add(r.id);
        if (!/^(hat|jacket|top|scarf|pants|backpack|outfit|deco|title|frame|skin|hair|glacier)_?/.test(r.id)) warn(`ID ${r.id} folgt nicht dem Namensschema`);
      }
    }
  }
  maxTierCrystals = Math.max(maxTierCrystals, tc);
}
// Dauerhafte Vorteile (Profile/Perks.cs): nur Premium, jeder höchstens einmal, dazu was es sofort beim Kauf gibt
const PERKS = [...GAME.code("Profile/Perks.cs").matchAll(/new Perk\((\w+), "/g)].map(m => m[1].toLowerCase()), seen = new Set();
for (const [where, r] of [...(P.premium.instant || []).map(r => ["sofort", r]), ...tiers.flatMap(t => t.premium.map(r => ["Tier " + t.tier, r])), ...tiers.flatMap(t => t.free.map(r => ["gratis", r]))]) {
  if (r.kind !== "PERK") { if (where === "sofort" && r.kind !== "CRATE") err(`sofort: ${r.kind} hier nicht vorgesehen`); continue; }
  if (where === "gratis" || !PERKS.includes(r.id) || seen.has(r.id)) err(`${where}: Vorteil ${r.id} unbekannt, doppelt oder in der Gratis-Spur`);
  seen.add(r.id);
}
const spTotal = sum(tiers, t => t.sp);
const ov = P.overflow, ovCoins = sum(ov.reward.filter(r => r.kind === "COINS"), r => r.count) * ov.max;
const coinsIn = tot.free.coins + tot.premium.coins + ovCoins;
const crystalsIn = tot.free.crystals + tot.premium.crystals;
const valueIn = tot.free.value + tot.premium.value;
const B = pack.budget;
if (coinsIn > B.coins_in_max) err(`Coins ${coinsIn} > Budget ${B.coins_in_max}`);
if (crystalsIn > B.crystals_in_max) err(`Kristalle ${crystalsIn} > Budget ${B.crystals_in_max}`);
if (valueIn > B.value_in_max) err(`Itemwert ${valueIn} > Budget ${B.value_in_max}`);
// Kristall-Regeln
const price = P.premium.price.crystals;
const netPremium = price - tot.premium.crystals; // was der Käufer netto zahlt, ohne Gratis-Spur
if (netPremium < 0) err(`Premium zahlt mehr Kristalle zurück (${tot.premium.crystals}) als es kostet (${price}): Geldschleife`);
if (tot.premium.crystals > price * 0.5) err(`Premium zahlt ${tot.premium.crystals} Kristalle zurück, mehr als die Hälfte des Preises ${price}`);
if (P.skip.price_crystals <= maxTierCrystals) err(`Skip-Preis ${P.skip.price_crystals} <= Kristalle je Tier ${maxTierCrystals}: Geldschleife`);
if (P.premium.sp_boost !== 0) err("Premium darf keinen SP-Boost haben");
if (P.skip.max_tier > tiers.length - 4) err("Skip darf die letzten 4 Tiers nicht überspringen");
// SP-Quellen und Aufgaben
for (const s of P.sp.sources) if (!KNOWN_EVENTS.includes(s.event)) err("Unbekanntes Ereignis " + s.event);
const cid = new Set();
for (const c of P.challenges) {
  if (cid.has(c.id)) err("Aufgabe doppelt " + c.id); cid.add(c.id);
  if (!KNOWN_EVENTS.includes(c.event)) err(`${c.id}: unbekanntes Ereignis ${c.event}`);
  if (c.event === "handin_tag" && !c.tag) err(`${c.id}: tag fehlt`);
  if (!(c.count >= 1) || !(c.sp > 0)) err(`${c.id}: count/sp`);
  for (const n of c.needs || []) { const m = /^map:(\w+)$/.exec(n); if (!m) err(`${c.id}: unbekannte Bedingung ${n}`); else if (!["valeria", "suburbs"].includes(m[1]) && !(pack.requires.maps || []).includes(m[1])) err(`${c.id}: Karte ${m[1]} nicht verfügbar (requires.maps)`); }
}
const by = (s, d) => P.challenges.filter(c => c.scope === s && (!d || c.diff === d));
for (const d of ["easy", "medium", "hard"]) if (by("daily", d).length < 3) err(`Tages-Pool ${d}: mindestens 3 Aufgaben (sonst Wiederholung binnen 3 Tagen)`);
if (by("weekly").length < P.sp.weekly_draw * 2) err("Wochen-Pool kleiner als 2x Ziehung");
for (const d of ["easy", "medium", "hard"]) if (by("daily", d).filter(c => !(c.needs || []).length).length < 2) err(`Tages-Pool ${d}: mindestens 2 Aufgaben ohne Bedingung (Neulinge sonst ohne Aufgabe)`);
const dailyMax = sum(["easy", "medium", "hard"], d => Math.max(...by("daily", d).map(c => c.sp)));
const weeklyMax = P.sp.weekly_draw * Math.max(...by("weekly").map(c => c.sp));
const seasonSp = sum(by("season"), c => c.sp);
const weeks = Math.round((new Date(pack.window.end) - new Date(pack.window.start)) / 6048e5);
// SP-Budget: das Maximum, das ein Spieler holen kann, muss Tier 30 erlauben, aber nicht in unter 70 % der Laufzeit
const maxSp = weeks * (7 * P.sp.daily_cap + weeklyMax + P.sp.sources.find(s => s.event === "quest_weekly").sp * 4) + seasonSp;
if (maxSp < spTotal + ov.every_sp * ov.max) warn(`Maximal holbare SP ${maxSp} < Tiers+Überlauf ${spTotal + ov.every_sp * ov.max}: Überlauf nicht ausschöpfbar`);
const earliestDay = (() => { // Obergrenze: jeden Tag Tageslimit, jede Woche alle Wochenaufgaben, Saison-Aufgaben sofort
  let sp = 0, d = 0; const wk = weeklyMax + 600; const ms = seasonSp;
  while (sp < spTotal && d < weeks * 7) { d++; sp += P.sp.daily_cap; if (d % 7 === 0) sp += wk; if (d % 7 === 0 && d / 7 >= 2) sp += ms / 6; }
  return d;
})();
if (earliestDay < weeks * 7 * 0.45) err(`Frühestes Ende Tag ${earliestDay} < 45 % der Laufzeit: Tageslimit zu hoch oder Tiers zu billig`);

// ---------- Simulation ----------
const skipPrice = n => P.skip.price_crystals + (P.skip.price_step || 0) * n;
// Spielertypen [geschätzt aus sim/ergebnis.md Szenario fix: Raids je Spieltag, Tod-Quote]. Ob eine Aufgabe fertig wird, folgt
// aus ihrer Größe: je Raid werden Kills, Kisten, Waren usw. gezählt (je Extraktion: mat, med, val, sell; je Spieltag: craft).
// boss und night = Anteil der Raids mit besiegtem Boss bzw. bei Nacht, qd = geholte Story-Quests je Raid.
const ARCH = {
  "Gelegenheit light (20 min, 3 Tage/Woche)": { pd: 3 / 7, raids: 2.4, ext: 0.72, kill: 9, search: 7, mat: 8, med: 1.2, val: 0.6, sell: 220, craft: 1.3, boss: 0.12, night: 0.3, story: 0.8, cry: 14 },
  "Gelegenheit (20 min, 5 Tage/Woche)": { pd: 5 / 7, raids: 2.4, ext: 0.72, kill: 9, search: 7, mat: 8, med: 1.2, val: 0.6, sell: 220, craft: 1.3, boss: 0.12, night: 0.3, story: 0.8, cry: 18 },
  "Regelmäßig (60 min, 6 Tage/Woche)": { pd: 6 / 7, raids: 6.3, ext: 0.69, kill: 10, search: 7, mat: 8, med: 1.2, val: 0.8, sell: 320, craft: 2.5, boss: 0.25, night: 0.3, story: 0.8, cry: 40 },
  "Hardcore (180 min, 7 Tage/Woche)": { pd: 1, raids: 18.4, ext: 0.84, kill: 11, search: 6, mat: 8, med: 1.2, val: 1, sell: 450, craft: 4, boss: 0.4, night: 0.3, story: 0.5, cry: 42 },
};
const orderFile = __dirname + "/../../../Assets/_Project/Resources/Orders/orders.base.json";
const ORDERS = JSON.parse(fs.readFileSync(opt("orders", orderFile), "utf8"));
let seed = 1337; const rnd = () => (seed = (seed * 1664525 + 1013904223) >>> 0) / 4294967296;
const poisson = l => { let L = Math.exp(-l), k = 0, p = 1; do { k++; p *= rnd(); } while (p > L); return k - 1; };
const src = Object.fromEntries(P.sp.sources.map(s => [s.event, s.sp]));
const days = weeks * 7;
const tierOfSp = sp => { let a = 0, t = 0; for (const x of tiers) { if (a + x.sp <= sp) { a += x.sp; t = x.tier; } else break; } return t; };
const cum = []; { let a = 0; for (const x of tiers) { a += x.sp; cum.push(a); } }

// Ein Spieltag als Zähler je Ereignis
// run.n = Extraktionen in Folge, run.stock = Waren im Lager; beides läuft über die Tage weiter. want(ereignis) = es gibt eine
// offene Aufgabe dafür: dann spielt man danach (öfter nachts, öfter zum Boss, mehr Crafting) und gibt Waren aus dem Lager ab.
function playDay(a, run, want) {
  const n = { raids: poisson(a.raids), raid_extract: 0, kill: 0, search: 0, boss_kill: 0, raid_extract_night: 0, rich: 0, best: 0, mat: 0, med: 0, val: 0, sell_coins: 0, craft: poisson(a.craft * (want("craft") ? 2 : 1)) };
  const boss = a.boss * (want("boss_kill") ? 1.5 : 1), night = want("raid_extract_night") ? 0.6 : a.night;
  for (let i = 0; i < n.raids; i++) {
    const out = rnd() < a.ext;
    n.kill += poisson(out ? a.kill : a.kill * 0.6); n.search += poisson(out ? a.search : a.search * 0.6);
    if (rnd() < boss) n.boss_kill++;
    if (!out) { run.n = 0; continue; }
    n.raid_extract++; n.best = Math.max(n.best, ++run.n);
    if (rnd() < night) n.raid_extract_night++;
    if (rnd() < 0.4) n.rich++;
    run.stock.mat += poisson(a.mat); run.stock.med += poisson(a.med); run.stock.val += poisson(a.val); n.sell_coins += a.sell * (0.5 + rnd());
  }
  for (const [k, most] of [["mat", 60], ["med", 8], ["val", 6]]) if (want(k)) { n[k] = Math.min(run.stock[k], most); run.stock[k] -= n[k]; }
  return n;
}
const got = (c, n) => c.event === "raid_extract_streak" ? 0 : c.event === "raid_extract_value" ? n.rich
  : c.event === "handin_tag" || c.event === "handin_cat" ? (c.tag || c.cat) === "Material" ? n.mat : (c.tag || c.cat) === "Medical" ? n.med : n.val
  : n[c.event] || 0;
const add = (t, n) => { t.count += got(t.c, n); if (t.c.event === "raid_extract_streak") t.count = Math.max(t.count, n.best); };
const draw = (list, k) => { const l = [...list], o = []; while (o.length < k && l.length) o.push({ c: l.splice(Math.floor(rnd() * l.length), 1)[0], count: 0 }); return o; };
// welche Tage der Woche gespielt wird: immer gleich viele, an zufälligen Tagen
const playDays = k => draw([0, 1, 2, 3, 4, 5, 6], k).map(x => x.c);
const full = t => t.count >= t.c.count;
const pool = (list, scope, diff) => list.filter(c => c.scope === scope && (!diff || c.diff === diff));
const DIFF = ["easy", "medium", "hard"];

function life(a, premiumFrom) {
  let sp = 0, skips = 0;
  const finish = { day: null };
  const tierAt = [];
  const ms = by("season").map(c => ({ c, count: 0, from: (c.weeks || [1, weeks])[0], done: false }));
  let wch, word, on; const run = { n: 0, stock: { mat: 0, med: 0, val: 0 } };
  for (let d = 0; d < days; d++) {
    const wk = Math.floor(d / 7) + 1;
    if (d % 7 === 0) { on = playDays(Math.round(a.pd * 7)); wch = draw(by("weekly"), P.sp.weekly_draw); word = draw(pool(ORDERS.orders, "weekly"), ORDERS.weekly_draw); }
    if (on.includes(d % 7)) {
      const orders = DIFF.flatMap(k => draw(pool(ORDERS.orders, "daily", k), 1)), chs = DIFF.flatMap(k => draw(pool(by("daily"), "daily", k), 1));
      const open = [...orders, ...chs, ...wch, ...word, ...ms.filter(m => wk >= m.from)].filter(t => !full(t));
      const want = e => open.some(t => t.c.event === e || t.c.event.startsWith("handin") && { mat: "Material", med: "Medical", val: "Valuable" }[e] === (t.c.tag || t.c.cat));
      const n = playDay(a, run, want);
      for (const t of [...orders, ...chs, ...wch, ...word]) add(t, n);
      for (const m of ms) if (wk >= m.from) add(m, n);
      const claimed = orders.filter(full).length;
      for (const t of word) if (t.c.event === "quest_daily") t.count += claimed;
      let gain = n.raid_extract * src.raid_extract + (n.raids - n.raid_extract) * src.raid_death + src.daily_claim + claimed * src.quest_daily + Math.round(n.raids * 0.3 * a.story * 0.8) * src.quest_story;
      gain += sum(chs.filter(full), t => t.c.sp);
      const behind = (d / days) * tiers.length - tierOfSp(sp) >= P.sp.catchup.behind_tiers;
      if (behind) gain *= P.sp.catchup.mult;
      sp += Math.min(P.sp.daily_cap * (behind ? P.sp.catchup.mult : 1), gain);
      // Wochen- und Saisonaufgaben zählen nicht zum Tageslimit
      for (const t of [...wch, ...ms]) if (!t.done && full(t)) { t.done = true; sp += t.c.sp; }
      for (const t of word) if (!t.done && full(t)) { t.done = true; sp += src.quest_weekly; }
    }
    tierAt[d] = tierOfSp(sp);
    if (finish.day === null && sp >= cum[cum.length - 1]) finish.day = d + 1;
  }
  const raw = tierOfSp(sp);
  // Kristall-Skip: ein Spieler, der zum Ende noch < Tier 30 ist, kauft Skips (bis Deckel), falls er das kann
  let tier = raw, spent = 0;
  const canSpend = a.cry * weeks; // grobe Kristall-Einnahme der Saison (sim fix), ohne Premium
  while (tier < tiers.length && tier < P.skip.max_tier && skips < P.skip.max_per_season && spent + skipPrice(skips) <= canSpend * 0.5) { tier++; spent += skipPrice(skips++); }
  return { sp, tier: raw, tierSkip: tier, finish: finish.day, skips, ovStages: Math.min(ov.max, Math.max(0, Math.floor((sp - cum[cum.length - 1]) / ov.every_sp))), tierAt };
}
const pct = (arr, p) => { const a = arr.filter(x => x !== null).sort((x, y) => x - y); return a.length ? a[Math.min(a.length - 1, Math.floor(p * a.length))] : null; };
const runs = +opt("runs", 1000);
const rows = [];
for (const [name, a] of Object.entries(ARCH)) {
  const R = []; for (let i = 0; i < runs; i++) R.push(life(a));
  const fin = R.map(r => r.finish);
  const done = fin.filter(x => x !== null).length / runs;
  const tiersAt = k => pct(R.map(r => r.tierAt[Math.min(days - 1, k)]), 0.5);
  rows.push({ name, done, p25: pct(fin, 0.25), p50: pct(fin.map(x => x === null ? 1e9 : x), 0.5), tier28: tiersAt(27), tier56: tiersAt(55), end: pct(R.map(r => r.tier), 0.5), endP10: pct(R.map(r => r.tier), 0.1), skipEnd: pct(R.map(r => r.tierSkip), 0.1), ov: pct(R.map(r => r.ovStages), 0.5) });
}

// ---------- Ausgabe ----------
const out = [];
out.push(`Datei: ${file}`);
out.push(`Saison ${pack.id} v${pack.version}: ${weeks} Wochen, ${tiers.length} Tiers, ${spTotal} SP, Tageslimit ${P.sp.daily_cap} SP`);
out.push(`Free: Coins ${tot.free.coins}, Kristalle ${tot.free.crystals}, Itemwert ${tot.free.value}, Kosmetik ${tot.free.cos}`);
out.push(`Premium: Coins ${tot.premium.coins}, Kristalle ${tot.premium.crystals}, Itemwert ${tot.premium.value}, Kosmetik ${tot.premium.cos}; Preis ${price} (netto ${netPremium})`);
out.push(`Überlauf: ${ov.max} x ${ov.every_sp} SP, Coins ${ovCoins}. Coins gesamt ${coinsIn}/${B.coins_in_max}, Kristalle ${crystalsIn}/${B.crystals_in_max}, Itemwert ${valueIn}/${B.value_in_max}`);
out.push(`Kristalle: max je Tier ${maxTierCrystals}, Skip ab ${P.skip.price_crystals}, jeder weitere +${P.skip.price_step || 0} (max ${P.skip.max_per_season}, bis Tier ${P.skip.max_tier})`);
out.push(`Aufgaben: Tages-Maximum ${dailyMax} SP, Wochen-Maximum ${weeklyMax} SP, Saison-Aufgaben ${seasonSp} SP; frühestes Ende (Obergrenze) Tag ${earliestDay} von ${days}`);
out.push("");
out.push("| Spielertyp | fertig (Tier 30) | Median Tag fertig | schnellste 25 % | Tier Tag 28 | Tier Tag 56 | Tier Ende, 10. Perzentil | +Skip, 10. Perzentil | Überlauf-Stufen |");
out.push("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");
for (const r of rows) out.push(`| ${r.name} | ${(r.done * 100).toFixed(0)} % | ${r.p50 >= 1e9 ? "-" : r.p50} | ${r.p25 ?? "-"} | ${r.tier28} | ${r.tier56} | ${r.endP10} | ${r.skipEnd} | ${r.ov} |`);
if (warns.length) out.push("", ...warns.map(w => "WARN " + w));
out.push("", errs.length ? errs.map(e => "FEHLER " + e).join("\n") + `\nFAIL ${errs.length}` : "OK");
const text = out.join("\n");
if (args.includes("--compare")) require("./compare.js")(pack);
else {
const md = opt("md", null);
if (md) { fs.writeFileSync(md, text + "\n"); console.log("geschrieben:", md); } else console.log(text);
}
process.exitCode = errs.length ? 1 : 0;
