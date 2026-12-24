// Kommt man an das heran, was Quests und Aufträge verlangen? node tools/economy/sim/quests.js [Git-Stand der Quests]
// Druckt Abgaben, die mit 7 Kisten und 8 Leichen je Raid auf der besten offenen Karte zu lange dauern und die kein Händler verkauft.
const { load } = require('./assets.js'), { play, rules, random, fresh, MAPS, ASSUME } = require('./real.js');
const { execFileSync } = require('child_process'), fs = require('fs'), path = require('path');
const rev = process.argv[2], root = path.resolve(__dirname, '../../..'), dir = 'Assets/_Project/Resources/Quests', RUNS = 1500;
const read = f => JSON.parse(rev ? execFileSync('git', ['show', `${rev}:${dir}/${f}`], { cwd: root, maxBuffer: 1 << 28 }) : fs.readFileSync(path.join(root, dir, f)));
const d = load(process.argv[3]), r = rules(d), seen = {};
for (const map of MAPS) {
  const out = { ...fresh(), seen: {} };
  for (let i = 0; i < RUNS; i++) play(d, r, { ...ASSUME.after, death: 0 }, random(i), out, { map });
  seen[map[0]] = out.seen;
}
const made = new Set(d.recipes.map(x => x.out.id));
const perRaid = (level, match) => Math.max(...MAPS.filter(m => r.unlock[m[0]] <= level).map(m => Object.keys(seen[m[0]]).filter(id => match(d.items[id])).reduce((n, id) => n + seen[m[0]][id], 0) / RUNS));
const rows = [];
for (const f of fs.readdirSync(path.join(root, dir)).filter(f => f.endsWith('.json'))) {
  const quests = read(f).quests || [];
  const byId = Object.fromEntries(quests.map(q => [q.id, q]));
  for (const q of quests) {
    const level = Math.max(1, ...JSON.stringify(q).match(/level:(\d+)/g)?.map(x => +x.slice(6)) || [1], ...(q.maps || []).map(m => r.unlock[m] || 1));
    for (const o of [...q.objectives || [], ...(q.choices || []).flatMap(c => c.objectives || [])]) {
      const item = d.items[o.item];
      if (!item || item.category === 8 || item.buy > 0 || made.has(item.id) || !/HAND/i.test(o.kind)) continue;
      const n = perRaid(level, i => i.id === item.id);
      if (n * 12 < o.count) rows.push([o.count / n, `${q.id} (Level ${level}): ${o.count}x ${item.id} (Seltenheit ${item.rarity}), ${n.toFixed(2)} je Raid`]);
    }
  }
}
rows.sort((a, b) => b[0] - a[0]);
console.log(rows.length ? `Mehr als 12 Raids für eine Abgabe:\n${rows.map(x => x[1]).join('\n')}` : 'keine Abgabe dauert länger als 12 Raids');
for (const l of [1, 4, 8, 14, 22]) console.log(`Level ${l}: Wertsachen je Raid ${perRaid(l, i => i.category === 2).toFixed(2)}, Material ${perRaid(l, i => i.category === 1).toFixed(1)}`);
