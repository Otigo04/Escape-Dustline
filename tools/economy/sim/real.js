// Fortschritt mit den ECHTEN Zahlen aus dem Projekt: node tools/economy/sim/real.js [Git-Stand für "vorher"] [Läufe]
// Spielt einen Raid nach dem anderen (Kisten der Karten-Szenen, Leichen, Bosse, Tagesaufträge, Reparatur, Munition, Forge, Ausbau)
// und druckt Level, Münzen, Metall und Ausrüstung nach 5/10/20/25/30/50/100 Raids. Vorher = Git-Stand, nachher = Arbeitsstand. Dauer: Sekunden.
// Loot Control (Menü Dustline > Loot Control) zählt mit: Kisten, Körper, Hausbewohner, Bosse, Schlüsselräume und die Extra-XP. Events fehlen.
// Verlust beim Tod: Zahlen aus Profile/GearLoss.cs. Weitere Tabellen: ohne Verlust, und beides mit 30 % Toden.
// "Vorher" trifft das Level des Testers (0.6.1: 20 Raids, 17 Bosse, Level 20, 52.000 Loot-Wert, 31.766 Münzen in der Hand).
const fs = require('fs'), path = require('path');
const { load, REPO } = require('./assets.js');

const MAPS = [['valeria', 'Raid', 'CorpseWarlord'], ['suburbs', 'Raid_Suburbs', 'CorpseCaptain'], ['fields', 'Raid_Harvest', 'CorpseReaper'],
  ['industrial', 'Raid_Industrial', 'CorpseForeman'], ['depot', 'Raid_Depot', 'CorpseSwitchman'], ['quarry', 'Raid_Quarry', 'CorpsePowderman'],
  ['harbor', 'Raid_Harbor', 'CorpseDschungelmungel'], ['oldtown', 'Raid_OldTown', 'CorpseBullnuss'], ['forest', 'Raid_Forest', 'CorpsePoacher'],
  ['mine', 'Raid_Mine', 'CorpseLampman'],
  ['checkpoint', 'Raid_Checkpoint', 'CorpsePaulingo']]
  // eine Karte, deren Szene oder Boss-Leiche noch nicht gebaut ist, zählt nicht mit
  .filter(m => fs.existsSync(path.join(REPO, `Assets/_Project/Scenes/${m[1]}.unity`)) && fs.existsSync(path.join(REPO, `Assets/_Project/ScriptableObjects/Containers/Container_${m[2]}.asset`)));

// ----- Annahmen (alles andere kommt aus dem Projekt) -----
const ASSUME = {
  before: { crates: 7, kills: 5.5, boss: 0.85, death: 0, quests: 1.6, questXp: () => 1750, questCoins: () => 700, orders: 0.7, sellLeft: 0.75 },
  // mehr Gegner und schwerere Bosse; Quests mit den Zahlen vom Zweig fb/quests (Schnitt der Belohnungen je Stufe,
  // ein Viertel der XP, die Hälfte der Münzen, in kleinen Wellen; Aufträge verlangen das Doppelte bis Vierfache)
  // boss: er ist in 40 % der Raids da (BossPresence.Chance), die Hälfte davon wird besiegt
  // home: Leute in den Häusern (Raid/Indoors, etwa sechs Häuser betreten, knapp die Hälfte bewohnt), meist Scavenger mit fast leeren Taschen
  after: { crates: 7, kills: 8, home: 3, boss: 0.2, death: 0.08, quests: 1.5, questXp: l => l < 10 ? 265 : l < 15 ? 460 : l < 22 ? 500 : 740,
    questCoins: l => l < 5 ? 127 : l < 10 ? 141 : l < 15 ? 320 : l < 22 ? 358 : 678, orders: 0.5, sellLeft: 0.75 },
};
// Ab diesem Level hat der Spieler den Bauplan aus der Quest (Economy/BlueprintPlan.cs), vorher baut die Forge das nicht
const BLUEPRINT = { scrap_crossbow: 1, ghillie_poncho: 13, assault_rig: 13, drumbeat_smg: 20, mule_frame: 22, longshot: 30 };
const RAIDS_PER_DAY = 7, MARKS = [5, 10, 20, 25, 30, 50, 100], R = ['C', 'U', 'R', 'E', 'L', 'X'];

function rules(d) {
  const get = (text, name, dflt) => { const m = text.match(new RegExp(`${name} = ([\\d.]+)f?;`)); return m ? +m[1] : dflt; };
  const rewards = d.code('Raid/RaidRewards.cs'), profile = d.code('Profile/PlayerProfile.cs'), wear = d.code('Profile/GearWear.cs');
  const curve = profile.match(/static int XpForLevel[\s\S]*?return (\d+) \+ (\d+) \* step \+ (\d+) \* step \* step/).slice(1).map(Number);
  const maps = d.code('Raid/RaidMaps.cs'), unlock = {}, fixed = {};
  for (const m of maps.matchAll(/Id = "(\w+)"[^\n]*?UnlockLevel = (\d+)/g)) unlock[m[1]] = +m[2];
  for (const m of maps.matchAll(/Id = "(\w+)"[^{]*?(?:\{[^{}]*\}[^{]*?)*?LootLevel = (?:Economy\.LootLevels\.VeryHard|(\d))/g)) fixed[m[1]] = +(m[2] || 7);
  let levels = null, from = null, luck = 1, home = 1;
  try {
    const t = d.code('Economy/LootLevels.cs');
    levels = [...t.matchAll(/Number = (\d), Crate = ([\d.]+)f, Body = ([\d.]+)f, Xp = ([\d.]+)f, Rarity = new\[\] \{ ([^}]*)\}/g)]
      .map(m => ({ n: +m[1], crate: +m[2], body: +m[3], xp: +m[4], rarity: m[5].split(',').map(parseFloat) }));
    from = t.match(/int\[\] from = \{ ([^}]*)\}/)[1].split(',').map(Number);
    luck = get(t, 'BossLuck', 1); home = get(t, 'HomeShare', 1);
  } catch { /* Stand vor den Loot-Stufen */ }
  const orders = JSON.parse(d.file('Assets/_Project/Resources/Orders/orders.base.json'));
  const avg = (scope, key) => { const o = orders.orders.filter(x => x.scope === scope); return o.reduce((s, x) => s + (x[key] || 0), 0) / o.length; };
  let blueprints = true;
  try { d.code('Economy/BlueprintPlan.cs'); } catch { blueprints = false; }
  let loss = null;
  try {
    const t = d.code('Profile/GearLoss.cs');
    loss = { chance: get(t, 'Chance'), max: get(t, 'MaxPieces'), below: get(t, 'BeginnerBelowLevel'), few: get(t, 'MaxPiecesBeginner') };
  } catch { /* Stand vor dem Verlust beim Tod */ }
  return { blueprints, loss, curve, unlock, fixed, levels, from, luck, home, forge: !!levels,
    killXp: get(rewards, 'XpPerKill'), extractXp: get(rewards, 'XpExtractBonus'), lootDiv: get(rewards, 'LootValueDivisor'), bossXp: get(rewards, 'XpPerBoss', 25),
    wearRun: get(wear, 'PerExtraction'), wearDeath: get(wear, 'PerDeath'), repair: get(wear, 'RepairShare'), unsold: get(wear, 'UnsoldPriceFactor', 0),
    day: { xp: 3 * avg('daily', 'xp'), coins: 3 * avg('daily', 'coins') }, week: { xp: 4 * avg('weekly', 'xp'), coins: 4 * avg('weekly', 'coins') } };
}

function random(seed) { // mulberry32
  return () => { seed = (seed + 0x6D2B79F5) | 0; let t = Math.imul(seed ^ (seed >>> 15), 1 | seed); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}

function play(d, r, A, rnd, out, only) {
  const rint = (a, b) => a + Math.floor(rnd() * (b - a + 1)), many = x => Math.floor(x) + (rnd() < x % 1 ? 1 : 0);
  const pick = (entries, w = e => e.weight) => { let t = entries.reduce((s, e) => s + w(e), 0) * rnd(); for (const e of entries) if ((t -= w(e)) < 0) return e; return entries[entries.length - 1]; };
  const graded = i => i.slot > 0 || i.category === 2 || i.category === 3 || i.category === 6 || i.category === 7;
  const cost = l => Math.round(500 * Math.pow(1.75, l - 2)), gates = { 2: 2, 3: 4, 4: 7, 5: 10, 6: 14, 7: 19, 8: 25, 9: 31, 10: 38 };
  const levelOf = map => { if (!r.levels) return null; if (r.fixed[map]) return r.levels[r.fixed[map] - 1]; let n = 1; r.from.forEach((f, i) => { if (r.unlock[map] >= f) n = i + 1; }); return r.levels[n - 1]; };

  // wie ContainerLoot.Roll und LootLevels.Apply
  const roll = (box, bonus, bMin, bMax, level, kind) => {
    const list = [], odds = d.control.odds({ boss: 'bosses', body: 'bodies', home: 'home' }[kind] || 'crates', box), chance = e => e.weight * odds.rarity[e.item.rarity];
    for (const g of box.guaranteed) if (rnd() <= g.weight) list.push([g.item, rint(g.min, g.max)]);
    if (box.trophy && kind === 'boss' && rnd() < (out.trophies.has(box.trophy.id) ? 0.25 : 1)) { list.push([box.trophy, 1]); out.trophies.add(box.trophy.id); }
    const sure = list.length;
    // eins mehr kommt aus der besseren Tabelle, wenn es eine gibt
    const b = bonus || box.bonus, better = b && (bonus ? bMax : box.bonusMax) > 0, more = odds.more ? many(odds.more) : 0;
    if (box.table) for (let n = rint(box.min, box.max) + (A.heat ? many((box.min + box.max) / 2 * heat()) : 0) + (!better && box.max > 0 ? more : 0); n > 0; n--) { const e = pick(box.table.entries, chance); list.push([e.item, rint(e.min, e.max)]); }
    if (b) for (let n = (bonus ? rint(bMin, bMax) : rint(box.bonusMin, box.bonusMax)) + (better ? more : 0); n > 0; n--) { const e = pick(b.entries, chance); list.push([e.item, rint(e.min, e.max)]); }
    if (!level) return list;
    const mats = box.table ? box.table.entries.filter(e => e.item.category === 1) : [], mat = () => mats.length ? [[pick(mats).item, rint(1, 2)]] : [];
    let kept = [];
    list.forEach(([item, n], i) => {
      if (item === box.trophy) return kept.push([item, n]);
      if (kind !== 'boss') { let s = kind === 'crate' ? level.crate : kind === 'home' ? level.body * r.home : level.body; s = Math.min(1, s * odds.fill); if (item.category === 4) s = (1 + s) / 2; if (rnd() >= s) return; }
      if (graded(item)) {
        let c = level.rarity[item.rarity];
        if (kind === 'boss') c = i < sure && c > 0 ? 1 : c * r.luck;
        c *= odds.luck;
        if (rnd() >= c) return kept.push(...mat());
      }
      kept.push([item, n]);
    });
    return kept.length || kind !== 'crate' ? kept : mat();
  };

  // Kontrakt-Raids (Raid/Contracts/Contract.cs): ab Level 10, je Hitze 10 % mehr Funde und XP
  const heat = () => s.level >= 10 ? (A.heat || 0) * 0.1 : 0;
  const s = { level: 1, xp: 0, coins: 150, metal: 0, elec: 0, cloth: 0, scrap: 0, earned: 0, spent: 0, builds: Array(9).fill(1), forge: 1, gear: {}, rounds: 60, keys: {}, perks: new Set() }; // perks: Profile/Perks.cs, nur mit Premium
  // ein alter Git-Stand kennt neuere Karten nur dem Namen nach
  const maps = out.maps ||= MAPS.filter(m => only || d.has(`Assets/_Project/Scenes/${m[1]}.unity`) && d.containers[m[2]]);
  out.trophies = new Set(only ? MAPS.filter(m => d.containers[m[2]]).map(m => d.containers[m[2]].trophy.id) : []);
  if (only) s.gear[5] = d.items.pack_big;
  const addXp = n => { s.xp += n * (1 + ((s.perks.has('xp') ? 10 : 0) + d.control.xp) / 100); const need = () => { const k = s.level - 1; return r.curve[0] + r.curve[1] * k + r.curve[2] * k * k; }; while (s.level < 50 && s.xp >= need()) { s.xp -= need(); s.level++; } };
  const earn = n => { s.coins += n; s.earned += n; }, pay = n => { s.coins -= n; s.spent += n; };
  const better = (i, slot) => { const o = s.gear[slot]; return !o || i.rarity > o.rarity || (i.rarity === o.rarity && i.sell > o.sell); };

  for (let raid = 1; raid <= (only ? 1 : 100); raid++) {
    const open = maps.filter(m => r.unlock[m[0]] <= s.level);
    const map = only ? only.map : open[open.length - 1 - Math.min(open.length - 1, rnd() < 0.6 ? 0 : rnd() < 0.6 ? 1 : 2)];
    const level = levelOf(map[0]), idx = MAPS.indexOf(map), boxes = out.boxes[map[1]] ||= d.scene(map[1]).list, stage = r.unlock[map[0]];
    const loot = [], kills = many(A.kills * (1 + idx * 0.08)), boss = rnd() < A.boss;
    for (let i = 0; i < A.crates; i++) { const b = boxes[Math.floor(rnd() * boxes.length)]; loot.push(...roll(b.box, b.bonus, b.min, b.max, level, 'crate')); }
    // Schlüsselräume (A.keys = Anteil der Schlüssel einer Karte, den man findet): Räume, für die ein Schlüssel am Ring hängt, werden meist geöffnet
    if (A.keys) for (const room of (out.rooms ||= require('./rooms.js').rooms(d, r))) {
      if (room.map !== map[0]) continue;
      if (s.keys[room.key] > 0) { if (rnd() < 0.7) { s.keys[room.key]--; loot.push(...room.open(rnd)); out.opened = (out.opened || 0) + 1; } }
      else if (rnd() < room.chance * A.keys) s.keys[room.key] = room.uses;
    }
    let hp = 0;
    for (let i = 0; i < kills; i++) {
      const raider = rnd() < (stage < 4 ? 0.4 : stage < 10 ? 0.75 : 0.95), t = rnd(), champ = stage >= 4 && t < 0.04 + stage * 0.002, vet = !champ && stage >= 4 && t < 0.2;
      hp += (raider ? 85 : 40) * (champ ? 1.8 : vet ? 1.35 : 1);
      loot.push(...roll(d.containers[raider ? 'CorpseRaider' : 'CorpseScavenger'], champ ? d.tables.Loot_Tier3 : vet ? d.tables.Loot_Tier2 : null, 1, 1, level, 'body'));
    }
    const guests = many(A.home || 0);
    for (let i = 0; i < guests; i++) {
      const raider = stage >= 4 && rnd() < 0.35;
      hp += raider ? 85 : 40;
      loot.push(...roll(d.containers[raider ? 'CorpseRaider' : 'CorpseScavenger'], null, 1, 1, level, 'home'));
    }
    if (boss) { loot.push(...roll(d.containers[map[2]], null, 0, 0, level, 'boss')); hp += 700; }
    // Was in den Rucksack passt: bessere Ausrüstung und Metall (Forge) zuerst, dann das Wertvollste je Feld; ein Teil der Felder ist mit Munition und Verbandszeug belegt
    let room = Math.max(8, (s.gear[5] ? s.gear[5].carry : 12) - 6);
    const wish = ([i, n]) => i.slot > 0 && i.slot < 6 && better(i, i.slot) ? 1e6 + i.sell : i.sell * n / i.cells * (i.id === 'metal' ? 4 : 1);
    const carry = loot.filter(([i]) => i.category !== 4).sort((x, y) => wish(y) - wish(x))
      .filter(([i, n]) => { const c = i.cells * Math.ceil(n / Math.max(1, i.stack)); if (c > room) return false; room -= c; return true; });
    if (out.stacks) for (const [i] of loot) out.stacks[i.rarity]++;
    if (out.seen) for (const [i, n] of loot) out.seen[i.id] = (out.seen[i.id] || 0) + n;
    const dead = rnd() < A.death, gear = Object.values(s.gear);
    const worth = i => i.buy || i.sell * r.unsold, whole = gear.filter(g => g.slot < 5).reduce((n, g) => n + worth(g), 0) * r.repair;
    // Munition: jeder zweite Schuss trifft, die Waffe passt zur Seltenheit
    const gun = [10, 14, 18, 26, 30, 40][s.gear[1] ? s.gear[1].rarity : 0], need = hp / (gun * 0.5);
    const found = loot.filter(([i]) => i.category === 4).reduce((n, [, c]) => n + c, 0);
    out.need += need; out.found += found; out.raids++;
    s.rounds += (dead ? 0 : found) - need;
    if (s.rounds < 0) { pay(Math.min(s.coins, -s.rounds * 2)); s.rounds = 0; }
    pay(Math.min(s.coins, whole * (s.perks.has('repair') ? 0.75 : 1) * (dead ? r.wearDeath : r.wearRun)));

    // Verlust beim Tod: jedes Teil würfelt; danach billiger Ersatz vom Händler (gewöhnlich oder ungewöhnlich), wenn das Geld reicht
    if (dead) {
      out.deaths++;
      if (r.loss && !A.noLoss) {
        let hit = Object.keys(s.gear).filter(() => rnd() < r.loss.chance);
        while (hit.length > (s.level < r.loss.below ? r.loss.few : r.loss.max)) hit.splice(Math.floor(rnd() * hit.length), 1);
        for (const slot of hit) {
          out.lost++; out.lostWorth += worth(s.gear[slot]); delete s.gear[slot];
          const spare = Object.values(d.items).filter(i => i.slot === +slot && i.rarity <= 1 && i.buy > 0 && i.buy <= s.coins * 0.6).sort((a, b) => b.rarity - a.rarity || b.buy - a.buy)[0];
          if (spare) { pay(spare.buy); s.gear[slot] = spare; out.rebuy += spare.buy; }
        }
        if (hit.length) out.hit++;
      }
    }

    let xp = ((kills + guests) * r.killXp + (boss ? r.bossXp : 0)) * (level ? level.xp : 1), value = 0;
    if (!dead) {
      for (const [item, n] of carry) {
        value += item.sell * n;
        if (item.slot) out.finds[item.rarity]++;
        if (item.id === 'metal') { s.metal += n; out.metal += n; } else if (item.id === 'electronics') s.elec += n; else if (item.id === 'cloth') s.cloth += n; else if (item.id === 'scrap') s.scrap += n;
        else if (item.slot > 0 && item.slot < 6 && better(item, item.slot)) { if (s.gear[item.slot]) earn(s.gear[item.slot].sell); s.gear[item.slot] = item; }
        else if (item.category !== 0 && item.category !== 4 && item.category !== 5) earn(Math.round(item.sell * n * A.sellLeft * (s.perks.has('trader') ? 1.05 : 1)));
      }
      xp += r.extractXp * (level ? level.xp : 1) + value / r.lootDiv;
      const v = out.value[level ? level.n : idx] ||= [0, 0]; v[0] += value; v[1]++;
    }
    addXp(xp * (1 + heat()));
    for (let q = many(A.quests); q > 0; q--) { addXp(A.questXp(s.level)); earn(A.questCoins(s.level)); }
    if (raid % RAIDS_PER_DAY === 0) { addXp(r.day.xp * A.orders); earn(r.day.coins * A.orders + 125 * (s.perks.has('gift') ? 1.5 : 1)); }
    if (raid % (RAIDS_PER_DAY * 7) === 0) { addXp(r.week.xp * A.orders); earn(r.week.coins * A.orders); }

    if (A.afterRaid) A.afterRaid(s, raid, { earn, better });

    // Ausgeben: erst die Waffenschmiede, dann Ausrüstung bauen, dann die anderen Gebäude; etwas bleibt in der Hand
    const reserve = 300 + 60 * s.level;
    for (let tries = 0; tries < 12; tries++) {
      const b = s.builds.findIndex((l, i) => l < 10 && gates[l + 1] <= s.level && s.coins >= cost(l + 1) + reserve && s.metal >= Math.round(cost(l + 1) * 0.012));
      if (b < 0) break;
      const l = ++s.builds[b]; pay(cost(l)); s.metal -= Math.round(cost(l) * 0.012); s.forge = s.builds[0];
      if (b > 0) break;
    }
    for (const c of d.recipes) {
      const i = c.out; if (!(i.slot > 0 && i.slot < 6) || !s.gear[i.slot] && i.rarity > 1 || s.gear[i.slot] && i.rarity <= s.gear[i.slot].rarity) continue;
      if (r.forge && s.forge < [1, 1, 3, 6, 8, 99][i.rarity] + (i.slot === 5 && i.rarity > 1 ? 2 : 0)) continue;
      if (r.blueprints && BLUEPRINT[i.id] > s.level) continue;
      const need = id => (c.parts.find(p => p.item.id === id) || { count: 0 }).count;
      if (s.coins < c.coins || s.metal < need('metal') || s.elec < need('electronics') || s.cloth < need('cloth')) continue;
      pay(c.coins); s.metal -= need('metal'); s.elec -= need('electronics'); s.cloth -= need('cloth');
      if (s.gear[i.slot]) earn(s.gear[i.slot].sell); s.gear[i.slot] = i; out.crafted++;
    }
    if (MARKS.includes(raid)) {
      const m = out.marks[raid] ||= { level: 0, xp: 0, earned: 0, hand: 0, forge: 0, worn: [0, 0, 0, 0, 0, 0], n: 0 };
      m.n++; m.level += s.level; m.earned += s.earned; m.hand += s.coins; m.forge += s.forge; for (const g of Object.values(s.gear)) m.worn[g.rarity]++;
    }
  }
}

const fresh = () => ({ marks: {}, boxes: {}, finds: [0, 0, 0, 0, 0, 0], value: {}, metal: 0, raids: 0, need: 0, found: 0, crafted: 0,
  deaths: 0, hit: 0, lost: 0, lostWorth: 0, rebuy: 0 });

// Was eine Karte im Schnitt bringt (Trophäe schon einmal geholt, großer Rucksack).
function perMap(rev, kind, runs = 600) {
  const d = load(rev), r = rules(d), rows = MAPS.filter(m => d.has(`Assets/_Project/Scenes/${m[1]}.unity`) && d.containers[m[2]]).map(map => ({ map }));
  for (const row of rows) {
    const o = fresh();
    for (let i = 0; i < runs; i++) play(d, r, { ...ASSUME[kind], death: 0 }, random(5000 + i), o, row);
    const v = Object.values(o.value)[0];
    console.log(`| ${row.map[0]} | ${Math.round(v[0] / v[1])} | ${(o.metal / runs).toFixed(1)} | ${o.finds.slice(2, 5).map(x => (x / runs).toFixed(2)).join(' | ')} |`);
  }
}

function simulate(rev, kind, runs, change) {
  const d = load(rev), r = rules(d);
  const out = fresh();
  for (let i = 0; i < runs; i++) play(d, r, { ...ASSUME[kind], ...change }, random(1000 + i), out);
  return out;
}

function print(title, o) {
  console.log(`\n${title}\n| Raids | Level | verdient | in der Hand | Forge | getragen (Teile je Seltenheit) |\n|---|---|---|---|---|---|`);
  for (const k of MARKS) { const m = o.marks[k], f = x => (x / m.n); console.log(`| ${k} | ${f(m.level).toFixed(1)} | ${Math.round(f(m.earned))} | ${Math.round(f(m.hand))} | ${f(m.forge).toFixed(1)} | ${m.worn.map((x, i) => x ? `${R[i]} ${f(x).toFixed(1)}` : '').filter(Boolean).join(', ')} |`); }
  console.log('Loot-Wert je geglücktem Raid nach', Object.keys(o.value).map(k => `${k}: ${Math.round(o.value[k][0] / o.value[k][1])}`).join(', '));
  console.log(`Metall je Raid ${(o.metal / o.raids).toFixed(1)}, Ausrüstung gefunden je Raid ${o.finds.map((x, i) => `${R[i]} ${(x / o.raids).toFixed(3)}`).join(' ')}, gebaut je Raid ${(o.crafted / o.raids).toFixed(2)}`);
  console.log(`Munition je Raid: gebraucht ${Math.round(o.need / o.raids)}, gefunden ${Math.round(o.found / o.raids)}`);
  if (o.lost) console.log(`Tod: ${(o.deaths / o.raids * 100).toFixed(0)} % der Raids, in ${(o.hit / o.deaths * 100).toFixed(0)} % der Tode geht etwas verloren, im Schnitt ${(o.lost / o.deaths).toFixed(2)} Teile (Wert neu ${Math.round(o.lostWorth / o.deaths)} Münzen), Ersatz ${Math.round(o.rebuy / o.deaths)} Münzen je Tod`);
}

if (require.main === module) {
  const runs = +process.argv[3] || 200;
  const old = process.argv[2] || '830e93f7';
  print(`Vorher (${old})`, simulate(old, 'before', runs));
  print('Nachher (Arbeitsstand)', simulate(undefined, 'after', runs));
  print('Nachher ohne Verlust beim Tod', simulate(undefined, 'after', runs, { noLoss: true }));
  print('Nachher mit Schlüsselräumen (die Hälfte der Schlüssel gefunden)', simulate(undefined, 'after', runs, { keys: 0.5 }));
  // Kontrakte sind schwerer, also mehr Tode
  for (const [heat, death] of [[2, 0.12], [5, 0.2]]) print(`Nachher, ab Level 10 immer Hitze ${heat} (${death * 100} % Tode)`, simulate(undefined, 'after', runs, { heat, death }));
  for (const noLoss of [true, false]) print(`Nachher, 30 % Tode, ${noLoss ? 'ohne' : 'mit'} Verlust`, simulate(undefined, 'after', runs, { death: 0.3, noLoss }));
  for (const [title, rev, kind] of [['Vorher', old, 'before'], ['Nachher', undefined, 'after']]) {
    console.log(`\n${title}, je geglücktem Raid\n| Karte | Loot-Wert | Metall | seltene Teile | epische | legendäre |\n|---|---|---|---|---|---|`);
    perMap(rev, kind);
  }
}
module.exports = { simulate, play, rules, random, fresh, MAPS, ASSUME };
