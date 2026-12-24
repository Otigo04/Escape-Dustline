// Was in jedem Tier steckt (Händlerpreis in Münzen) und wie weit ein Premium-Spieler vor einem Gratis-Spieler ist.
// Aufruf über pass.js --compare. Der Raid-Ablauf kommt aus sim/real.js, der Pass wird nach jedem Raid ausgezahlt.
const fs = require('fs'), path = require('path');
const { load, REPO } = require('../sim/assets.js'), { play, rules, random, fresh, ASSUME } = require('../sim/real.js');
const SP_PER_RAID = 117; // "Regelmäßig" aus pass.js: Tier 25 an Tag 28, also gut 820 SP am Tag bei 7 Raids

module.exports = pack => {
  const d = load(), r = rules(d), tiers = pack.season_pass.tiers;
  const crates = {};
  for (const m of fs.readFileSync(path.join(REPO, 'Assets/_Project/Scripts/Economy/Crates.cs'), 'utf8').matchAll(/Id = "(\w+)", Name = "([^"]+)"[^\n]*Price = (\d+),[\s\S]*?Guaranteed = Rarity\.(\w+),[\s\S]*?Drops = new\[\]\s*\{([\s\S]*?)\n {16}\}/g)) {
    const R = ['Common', 'Uncommon', 'Rare', 'Epic', 'Legendary'];
    crates[m[1]] = { name: m[2], price: +m[3], sure: R.indexOf(m[4]), drops: [...m[5].matchAll(/\b([ICKD])\((?:"(\w+)", )?(?:(\d+), (\d+), )?Rarity\.(\w+), ([\d.]+)f?\)/g)]
      .map(x => ({ kind: x[1], id: x[2], min: +x[3] || 1, max: +x[4] || 1, r: R.indexOf(x[5]), w: +x[6] })) };
  }
  const label = x => x.kind === 'ITEM' ? `${x.count > 1 ? x.count + ' ' : ''}${d.items[x.id].name}` : x.kind === 'COINS' ? `${x.count} Münzen` : x.kind === 'CRYSTALS' ? `${x.count} Kristalle`
    : x.kind === 'CRATE' ? `${x.count > 1 ? x.count + ' ' : ''}${crates[x.id].name}` : x.kind === 'PERK' ? `Vorteil ${x.id} (für immer)` : x.kind === 'CASE' ? `${x.id} größer` : x.kind === 'WEAPON_SKIN' ? `Skin ${x.id}` : x.id;
  const worth = x => x.kind === 'ITEM' ? (d.items[x.id].buy || d.items[x.id].sell * 4) * x.count : x.kind === 'COINS' ? x.count : 0;
  const gems = x => x.kind === 'CRYSTALS' ? x.count : x.kind === 'CRATE' ? crates[x.id].price * x.count : 0;
  const total = { free: [0, 0], premium: [0, 0] };
  const cell = (t, k) => { const v = t[k].reduce((s, x) => s + worth(x), 0), g = t[k].reduce((s, x) => s + gems(x), 0); total[k][0] += v; total[k][1] += g;
    return `${t[k].map(label).join(' + ')} | ${[v ? v + ' M' : '', g ? g + ' K' : ''].filter(Boolean).join(', ') || 'Optik'}`; };
  console.log('Wert: M = Händlerpreis in Münzen, K = Kristalle (Kisten zum Preis im Shop)\n\n| Tier | ab Level | Premium | Wert | Gratis | Wert |\n|---|---|---|---|---|---|');
  console.log(`| Kauf | | ${pack.season_pass.premium.instant.map(label).join(' + ')} | sofort | | |`);
  for (const t of tiers) console.log(`| ${t.tier}${t.tier % 5 ? '' : ' *'} | ${t.premium_level || ''} | ${cell(t, 'premium')} | ${cell(t, 'free')} |`);
  console.log(`| Summe | | | ${total.premium.join(' M, ')} K | | ${total.free.join(' M, ')} K |`);

  const run = premium => {
    const out = fresh();
    for (let i = 0; i < 300; i++) {
      const rnd = random(9000 + i), got = new Set(); // eigener Zufall: die Raids selbst laufen gleich
      const give = (s, h, item, n) => {
        const it = d.items[item];
        if (it.slot > 0 && it.slot < 6) { if (h.better(it, it.slot)) { if (s.gear[it.slot]) h.earn(s.gear[it.slot].sell); s.gear[it.slot] = it; } else h.earn(it.sell); }
        else if (it.category === 4) s.rounds += n; else if (item === 'metal') s.metal += n; else if (item === 'electronics') s.elec += n; else if (item === 'cloth') s.cloth += n;
        else if (it.category !== 0 && it.category !== 5) h.earn(it.sell * n);
      };
      const open = (s, h, c) => [c.sure, 0, 0].forEach(least => {
        const pool = c.drops.filter(x => x.r >= least); let t = pool.reduce((a, x) => a + x.w, 0) * rnd();
        const x = pool.find(y => (t -= y.w) < 0) || pool[pool.length - 1], n = x.min + Math.floor(rnd() * (x.max - x.min + 1));
        if (x.kind === 'C') h.earn(n); else if (x.kind === 'I') give(s, h, x.id, n);
      });
      const hook = (s, raid, h) => {
        const pay = x => { if (x.kind === 'PERK') s.perks.add(x.id); else if (x.kind === 'ITEM') give(s, h, x.id, x.count); else if (x.kind === 'COINS') h.earn(x.count); else if (x.kind === 'CRATE') for (let c = 0; c < x.count; c++) open(s, h, crates[x.id]); };
        if (premium && !got.has('sofort')) { got.add('sofort'); pack.season_pass.premium.instant.forEach(pay); }
        let sum = 0;
        for (const t of tiers) {
          if ((sum += t.sp) > raid * SP_PER_RAID) break;
          for (const k of premium ? ['free', 'premium'] : ['free']) {
            if (got.has(t.tier + k) || k === 'premium' && s.level < (t.premium_level || 0)) continue;
            got.add(t.tier + k);
            t[k].forEach(pay);
          }
        }
      };
      play(d, r, { ...ASSUME.after, afterRaid: hook }, random(1000 + i), out);
    }
    return out;
  };
  console.log('\n| Raids | Tier | | Level | verdient | in der Hand | getragen |\n|---|---|---|---|---|---|---|');
  const rows = { Gratis: run(false), Premium: run(true) }, L = ['C', 'U', 'R', 'E', 'L', 'X'];
  for (const raids of [20, 25, 30, 50, 100]) {
    let sum = 0; const tier = tiers.filter(t => (sum += t.sp) <= raids * SP_PER_RAID).length;
    for (const [name, o] of Object.entries(rows)) { const m = o.marks[raids], f = x => x / m.n;
      console.log(`| ${raids} | ${tier} | ${name} | ${f(m.level).toFixed(1)} | ${Math.round(f(m.earned))} | ${Math.round(f(m.hand))} | ${m.worn.map((x, i) => f(x) >= 0.05 ? `${L[i]} ${f(x).toFixed(1)}` : '').filter(Boolean).join(', ')} |`); }
  }
};
