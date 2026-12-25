// Was ein verschlossener Raum im Schnitt bringt, gegen einen normalen Raid auf derselben Karte: node tools/economy/sim/keys.js [Git-Stand]
// Die Räume selbst: rooms.js. "ohne guten Fund" = so oft liegt kein Stück ab selten darin.
const { load } = require('./assets.js');
const { rules, play, random, fresh, MAPS, ASSUME } = require('./real.js');
const { rooms, graded } = require('./rooms.js');
const RUNS = 4000;

const d = load(process.argv[2]), r = rules(d), raid = {};
console.log('| Karte | Schlüssel | Seltenheit | sicher | Raum | derselbe Raum offen | Raid | Anteil | Teile ab selten | ab episch | ohne guten Fund |\n|---|---|---|---|---|---|---|---|---|---|---|');
for (const row of MAPS.map(map => ({ map }))) {
  const o = fresh();
  for (let i = 0; i < 600; i++) play(d, r, { ...ASSUME.after, death: 0 }, random(5000 + i), o, row);
  const v = Object.values(o.value)[0]; raid[row.map[0]] = v[0] / v[1];
}
const sum = loot => loot.reduce((s, [item, n]) => s + item.sell * n, 0);
for (const room of rooms(d, r)) {
  const rnd = random(77);
  let value = 0, plain = 0, good = 0, epic = 0, none = 0;
  for (let i = 0; i < RUNS; i++) {
    const loot = room.open(rnd), fine = loot.filter(([item]) => item.rarity > 1 && graded(item)).length;
    value += sum(loot); plain += sum(room.plain(rnd));
    good += fine; epic += loot.filter(([item]) => item.rarity > 2 && graded(item)).length; if (!fine) none++;
  }
  console.log(`| ${room.map} | ${room.key} | ${room.rarity} | ${room.prize} | ${Math.round(value / RUNS)} | ${Math.round(plain / RUNS)} | ${Math.round(raid[room.map])} | ${Math.round(value / RUNS / raid[room.map] * 100)} % | ${(good / RUNS).toFixed(2)} | ${(epic / RUNS).toFixed(2)} | ${Math.round(none / RUNS * 100)} % |`);
}
