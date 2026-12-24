// Übungs-Skills (Profile/PlayerSkills.cs): Raids bis zu jedem Rang, vorher und nachher.
//   node tools/economy/sim/skills.js [Git-Stand für "vorher", Standard a962933e]
// Annahmen je Raid: Funde aus real.js (alles, was eine durchsuchte Kiste oder Leiche zeigt), 15 geöffnete Behälter,
// Munition aus real.js zur Hälfte getroffen, ein Nachladen je 12 Schuss, 1,5 geworfene Granaten mit 1,5 Treffern.
const { load } = require('./assets.js'), { play, rules, random, fresh, ASSUME } = require('./real.js');
const RUNS = 40, d = load(), r = rules(d), out = { ...fresh(), stacks: [0, 0, 0, 0, 0, 0] };
for (let i = 0; i < RUNS; i++) play(d, r, ASSUME.after, random(300 + i), out);
const perRaid = x => x / out.raids, FINDS = [3, 5, 9, 16, 30, 50], CONTAINERS = 15, KILLS = 8;
const xp = {
  Searching: CONTAINERS * 5 + perRaid(out.stacks.reduce((s, n, i) => s + n * FINDS[i], 0)),
  Marksmanship: perRaid(out.need) / 2 + KILLS * 4, // der tödliche Treffer zählt 5 statt 1
  Reloading: perRaid(out.need) / 12,
  Throwing: 1.5 * 3 + 1.5 * 5,
};
const curve = text => {
  const [a, b, c] = text.match(/(\d+) \+ (\d+) \* step \+ (\d+) \* step \* step/).slice(1).map(Number);
  const share = (text.match(/share = \{ ([^}]*) \}/) || [, '1,1,1,1'])[1].split(',').map(parseFloat);
  return skill => { let sum = 0; return Array.from({ length: 9 }, (_, s) => sum += (a + b * s + c * s * s) * share[skill]); };
};
const before = curve(load(process.argv[2] || 'a962933e').code('Profile/PlayerSkills.cs')), after = curve(d.code('Profile/PlayerSkills.cs'));
console.log(`| Skill (XP je Raid) | | ${[2, 3, 4, 5, 6, 7, 8, 9, 10].map(n => 'Rang ' + n).join(' | ')} |\n|---|---|${'---|'.repeat(9)}`);
Object.keys(xp).forEach((name, i) => {
  for (const [label, c] of [['vorher', before], ['nachher', after]])
    console.log(`| ${label === 'vorher' ? `${name} (${xp[name].toFixed(0)})` : ''} | ${label} | ${c(i).map(x => { const n = x / xp[name]; return n < 10 ? n.toFixed(1) : Math.round(n); }).join(' | ')} |`);
});
