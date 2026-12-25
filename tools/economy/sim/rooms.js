// Die verschlossenen Räume aus Raid/Keys/KeyPlan.cs und was in ihnen liegt (KeyDirector.Strongboxes), für keys.js und real.js.
// Liest auch einen Stand vor dem sicheren Fund (kein EpicFrom in KeyPlan.cs).
const RARITY = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'];
const CHANCE = [0.5, 0.35, 0.22, 0.12, 0.06], USES = [10, 10, 8, 5, 3]; // KeyPlan.Chance, KeyRing.UsesOf

// Kisten, die laut Layout schon im Gebäude stehen
const INSIDE = {
  store: ['MedicalBox'], machine_barn: ['SupplyCrate', 'Toolbox'], m02: ['Toolbox'], m03: ['Footlocker'], villa_2: ['WeaponCase'], workshop: ['Toolbox', 'SupplyCrate'],
  flight_office: ['MedicalBox', 'Footlocker'], wh_office: ['DuffelBag'], switchgear: ['Toolbox'], scrap_office: ['WeaponCase', 'ArmoredCrate', 'DuffelBag'],
  keeper_house: ['Suitcase', 'MedicalBox'], post_office: ['Toolbox', 'Suitcase'], stilt_10: ['WeaponCase'], port_office: ['ControlCabinet', 'WeaponCase'],
  pawn: ['ArmoredCrate', 'WeaponCase'], ski_rental: ['DuffelBag'], caravan_hotel: ['Suitcase', 'WeaponCase', 'DuffelBag'], exchange: ['Suitcase', 'DuffelBag', 'ArmoredCrate'],
  bunker: ['ArmoredCrate', 'WeaponCase', 'AmmoCan'],
};

const rint = (rnd, a, b) => a + Math.floor(rnd() * (b - a + 1));
const pick = (rnd, list) => { let t = list.reduce((s, e) => s + e.weight, 0) * rnd(); for (const e of list) if ((t -= e.weight) < 0) return e; return list[list.length - 1]; };
const gear = i => i.slot > 0 || i.category === 3, graded = i => gear(i) || [2, 6, 7].includes(i.category);

function open(rnd, box, level, tier, more, locked, luck, odds) {
  const list = [], out = [], chance = l => l.map(e => ({ ...e, weight: e.weight * odds.rarity[e.item.rarity] }));
  const extra = odds.more ? Math.floor(odds.more) + (rnd() < odds.more % 1 ? 1 : 0) : 0; // aus der besseren Tabelle, wenn es eine gibt
  for (let n = rint(rnd, box.min, box.max) + (tier ? 0 : extra); n > 0; n--) { const e = pick(rnd, chance(box.table.entries)); list.push([e.item, rint(rnd, e.min, e.max)]); }
  if (tier) for (let n = more + extra; n > 0; n--) { const e = pick(rnd, chance(tier.entries)); list.push([e.item, rint(rnd, e.min, e.max)]); }
  const mats = box.table.entries.filter(e => e.item.category === 1), mat = () => mats.length ? [[pick(rnd, mats).item, rint(rnd, 1, 2)]] : [];
  for (const [item, n] of list) {
    let stays = locked ? (1 + level.crate) / 2 : level.crate;
    stays = Math.min(1, stays * odds.fill);
    if (item.category === 4) stays = (1 + stays) / 2;
    if (rnd() >= stays) continue;
    if (graded(item) && rnd() >= level.rarity[item.rarity] * (locked ? luck : 1) * odds.luck) { out.push(...mat()); continue; }
    out.push([item, n]);
  }
  return out.length ? out : mat();
}

function rooms(d, r) {
  const plan = d.code('Raid/Keys/KeyPlan.cs'), luck = +d.code('Economy/LootLevels.cs').match(/LockedLuck = ([\d.]+)f/)[1];
  const number = name => +(plan.match(new RegExp(`${name} = (\\d)`)) || [])[1] || 0;
  const rich = number('RichFrom'), epicFrom = number('EpicFrom');
  const names = Object.fromEntries([...plan.matchAll(/(common|uncommon|rare|epic|legendary) = \{ ([^}]*)\}/g)].map(m => [m[1], m[2].match(/\w+/g)]));
  const levelOf = map => { if (r.fixed[map]) return r.levels[r.fixed[map] - 1]; let n = 1; r.from.forEach((f, i) => { if (r.unlock[map] >= f) n = i + 1; }); return r.levels[n - 1]; };
  return [...plan.matchAll(/Map = "(\w+)", Key = "(\w+)", Rarity = Rarity\.(\w+), (?:Building = "(\w+)")?/g)].map(([, map, key, rarity, building]) => {
    const level = levelOf(map), q = RARITY.indexOf(rarity), inside = INSIDE[building] || [];
    const strong = names[rarity.toLowerCase()].slice(0, level.n >= rich ? -1 : undefined);
    const tier = d.tables['Loot_Tier' + (q <= 1 || level.n < epicFrom ? 2 : 3)], more = q === 4 || q === 3 && !building ? 2 : 1;
    const prize = !epicFrom ? -1 : level.n >= rich || level.n >= epicFrom && q >= 3 ? 3 : 2;
    const prizes = ['Loot_Tier1', 'Loot_Tier2', 'Loot_Tier3'].map(t => d.tables[t].entries.filter(e => e.item.rarity === prize && graded(e.item) && (q > 0 || !gear(e.item)))).find(l => l.length);
    return {
      map, key, rarity, chance: CHANCE[q], uses: USES[q], prize: prizes ? RARITY[prize] : '-',
      open(rnd) {
        const out = [];
        for (const name of inside) out.push(...open(rnd, d.containers[name], level, null, 0, true, luck, d.control.odds('locked', d.containers[name])));
        for (const name of strong) out.push(...open(rnd, d.containers[name], level, tier, more, true, luck, d.control.odds('locked', d.containers[name])));
        if (prizes) out.push([pick(rnd, prizes).item, 1]);
        return out;
      },
      plain: rnd => inside.flatMap(name => open(rnd, d.containers[name], level, null, 0, false, luck, d.control.odds('crates', d.containers[name]))),
    };
  });
}
module.exports = { rooms, graded };
