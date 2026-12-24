// Was ein verschlossener Raum im Schnitt bringt, gegen einen normalen Raid auf derselben Karte: node tools/economy/sim/keys.js
// Liest Raum, Schlüssel und Seltenheit aus Raid/Keys/KeyPlan.cs und die Loot-Regeln aus Economy/LootLevels.cs.
const { load } = require('./assets.js');
const { rules, play, random, fresh, MAPS, ASSUME } = require('./real.js');
const RARITY = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'], RUNS = 4000;

// Kisten, die laut Layout schon im Gebäude stehen
const INSIDE = {
  store: ['MedicalBox'], machine_barn: ['SupplyCrate', 'Toolbox'], m02: ['Toolbox'], m03: ['Footlocker'], villa_2: ['WeaponCase'], workshop: ['Toolbox', 'SupplyCrate'],
  flight_office: ['MedicalBox', 'Footlocker'], wh_office: ['DuffelBag'], switchgear: ['Toolbox'], scrap_office: ['WeaponCase', 'ArmoredCrate', 'DuffelBag'],
  keeper_house: ['Suitcase', 'MedicalBox'], post_office: ['Toolbox', 'Suitcase'], stilt_10: ['WeaponCase'], port_office: ['ControlCabinet', 'WeaponCase'],
  pawn: ['ArmoredCrate', 'WeaponCase'], ski_rental: ['DuffelBag'], caravan_hotel: ['Suitcase', 'WeaponCase', 'DuffelBag'], exchange: ['Suitcase', 'DuffelBag', 'ArmoredCrate'],
  bunker: ['ArmoredCrate', 'WeaponCase', 'AmmoCan'],
};

const d = load(), r = rules(d), plan = d.code('Raid/Keys/KeyPlan.cs'), levels = d.code('Economy/LootLevels.cs');
const rich = +plan.match(/RichFrom = (\d)/)[1], luck = +levels.match(/LockedLuck = ([\d.]+)f/)[1];
const names = Object.fromEntries([...plan.matchAll(/(common|uncommon|rare|epic|legendary) = \{ ([^}]*)\}/g)].map(m => [m[1], m[2].match(/\w+/g)]));
const levelOf = map => { if (r.fixed[map]) return r.levels[r.fixed[map] - 1]; let n = 1; r.from.forEach((f, i) => { if (r.unlock[map] >= f) n = i + 1; }); return r.levels[n - 1]; };
const rint = (rnd, a, b) => a + Math.floor(rnd() * (b - a + 1));
const pick = (rnd, list) => { let t = list.reduce((s, e) => s + e.weight, 0) * rnd(); for (const e of list) if ((t -= e.weight) < 0) return e; return list[list.length - 1]; };

function open(rnd, box, level, tier, more, locked) {
  const list = [], out = [];
  for (let n = rint(rnd, box.min, box.max); n > 0; n--) { const e = pick(rnd, box.table.entries); list.push([e.item, rint(rnd, e.min, e.max)]); }
  if (tier) for (let n = more; n > 0; n--) { const e = pick(rnd, tier.entries); list.push([e.item, rint(rnd, e.min, e.max)]); }
  const mats = box.table.entries.filter(e => e.item.category === 1), mat = () => mats.length ? [[pick(rnd, mats).item, rint(rnd, 1, 2)]] : [];
  for (const [item, n] of list) {
    let stays = locked ? (1 + level.crate) / 2 : level.crate;
    if (item.category === 4) stays = (1 + stays) / 2;
    if (rnd() >= stays) continue;
    const graded = item.slot > 0 || [2, 3, 6, 7].includes(item.category);
    if (graded && rnd() >= level.rarity[item.rarity] * (locked ? luck : 1)) { out.push(...mat()); continue; }
    out.push([item, n]);
  }
  return out.length ? out : mat();
}

console.log('| Karte | Schlüssel | Seltenheit | Raum | derselbe Raum offen | Raid | Anteil | Teile ab selten |\n|---|---|---|---|---|---|---|---|');
const raid = {};
for (const [map] of MAPS) {
  const o = fresh(), row = { map: MAPS.find(m => m[0] === map) };
  for (let i = 0; i < 600; i++) play(d, r, { ...ASSUME.after, death: 0 }, random(5000 + i), o, row);
  const v = Object.values(o.value)[0]; raid[map] = v[0] / v[1];
}
for (const m of plan.matchAll(/Map = "(\w+)", Key = "(\w+)", Rarity = Rarity\.(\w+), (?:Building = "(\w+)")?/g)) {
  const [, map, key, rarity, building] = m, level = levelOf(map), q = RARITY.indexOf(rarity), rnd = random(77);
  const inside = INSIDE[building] || [], strong = names[rarity.toLowerCase()].slice(0, level.n >= rich ? -1 : undefined), tier = d.tables['Loot_Tier' + (q <= 1 ? 2 : 3)], more = q === 4 || q === 3 && !building ? 2 : 1;
  let value = 0, plain = 0, good = 0;
  for (let i = 0; i < RUNS; i++) {
    for (const [list, extra] of [[inside, null], [strong, tier]])
      for (const name of list) for (const [item, n] of open(rnd, d.containers[name], level, extra, more, true)) { value += item.sell * n; if (item.rarity > 1 && (item.slot > 0 || [2, 3, 6, 7].includes(item.category))) good++; }
    for (const name of inside) for (const [item, n] of open(rnd, d.containers[name], level, null, 0, false)) plain += item.sell * n;
  }
  console.log(`| ${map} | ${key} | ${rarity} | ${Math.round(value / RUNS)} | ${Math.round(plain / RUNS)} | ${Math.round(raid[map])} | ${Math.round(value / RUNS / raid[map] * 100)} % | ${(good / RUNS).toFixed(2)} |`);
}
