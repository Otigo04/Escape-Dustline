// How dangerous are the enemies, and how long does a boss last? Before and after, for the gear that fits the map.
//   node tools/combat/threat-sim.js [commit to compare with, default 830e93f7]
// Enemy and weapon numbers come from the .asset files, the factors of the maps from RaidThreat.cs. The attacks of the
// bosses are a table below (damage from the prefabs, times from the scripts), the special rules of the seven late
// bosses are simplified to an even series of attacks. No walls, no cover: compare columns, do not trust single numbers.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const root = path.resolve(__dirname, '../..'), base = process.argv[2] || '830e93f7', P = 'Assets/_Project/';
const read = (file, old) => old ? execFileSync('git', ['-C', root, 'show', `${base}:${P}${file}`], { encoding: 'utf8' }) : fs.readFileSync(path.join(root, P, file), 'utf8');
const cache = {};
function asset(file, old) {
  const key = file + (old ? '@' : '');
  if (cache[key]) return cache[key];
  const out = {};
  for (const m of read(file, old).matchAll(/^ {2}(\w+): (-?[\d.]+)\r?$/gm)) out[m[1]] = +m[2];
  return cache[key] = out;
}
const enemy = (n, old) => asset(`ScriptableObjects/Enemies/Enemy_${n}.asset`, old);
// fields an asset does not hold have the default of WeaponDefinition
const gun = (n, old) => ({ pellets: 1, burstCount: 1, burstInterval: 0.1, reloadSeconds: 1.5, ...asset(`ScriptableObjects/Weapons/Weapon_${n}.asset`, old) });
const threats = {};
for (const m of read('Scripts/Enemies/RaidThreat.cs').matchAll(/\{ "(\w+)", new Level\(([^)]*)\)/g)) {
  const [damage, boss, windup, pace, lead] = m[2].split(',').map(parseFloat);
  threats[m[1]] = { damage, boss, windup, pace, lead };
}
const beginner = read('Scripts/Enemies/RaidThreat.cs').match(/beginner = new Level\(([^)]*)\)/)[1].split(',').map(parseFloat);
threats['valeria (beginner)'] = { damage: beginner[0], boss: beginner[1], windup: beginner[2], pace: beginner[3], lead: beginner[4] };
const neutral = { damage: 1, boss: 1, windup: 1, pace: 1, lead: 0 };
const gauss = () => Math.sqrt(-2 * Math.log(Math.random() || 1e-9)) * Math.cos(2 * Math.PI * Math.random());
const DT = 0.02, avg = a => a.reduce((x, y) => x + y, 0) / a.length;

// ---------- one gunner against a player who moves in a certain way: damage per second before armor ----------
const HIT = 0.55, WALK = 4;
const ways = { stand: null, strafe: [1.5, 3], juke: [0.3, 0.7] };
function gunner(e, w, t, way, seconds = 40) {
  const dist = (e.preferredMinDistance + e.preferredMaxDistance) / 2, speed = w.projectileSpeed;
  const windup = e.rank === 2 ? e.windupSeconds : Math.max(Math.min(e.windupSeconds, 0.3), e.windupSeconds * t.windup);
  const lead0 = e.aimLead > 0 ? Math.min(1, e.aimLead + t.lead) : 0;
  const volleys = Math.min(6, Math.max(2, Math.round(Math.max(1, w.magazineSize) / w.burstCount)));
  let x = 0, v = 0, sign = 1, flip = 0, time = 0, next = windup, burst = 0, left = volleys, dmg = 0;
  const bullets = [], hop = ways[way];
  while (time < seconds) {
    if (hop) {
      if (time >= flip) { sign = Math.random() < 0.5 ? -1 : 1; flip = time + hop[0] + Math.random() * (hop[1] - hop[0]); }
      v += Math.max(-30 * DT, Math.min(30 * DT, sign * WALK - v));
    }
    x += v * DT;
    if (time >= next) {
      const lead = Math.max(0, lead0 * (1 + gauss() * e.aimNoise)), flight = dist / speed;
      for (let i = 0; i < Math.max(1, w.pellets); i++)
        bullets.push({ at: time + flight, x: x + v * flight * lead + dist * Math.tan((Math.random() - 0.5) * w.spreadDegrees * Math.PI / 180) });
      if (++burst < w.burstCount) next = time + w.burstInterval;
      else {
        burst = 0;
        let pause = w.fireInterval / t.pace;
        if (--left <= 0) { left = volleys; pause = Math.max(pause, w.reloadSeconds / t.pace); }
        next = time + pause + windup;
      }
    }
    for (let i = bullets.length - 1; i >= 0; i--)
      if (time >= bullets[i].at) { if (Math.abs(bullets[i].x - x) < HIT) dmg += w.damage; bullets.splice(i, 1); }
    time += DT;
  }
  return dmg / seconds;
}

const weaponOf = { Ranged: 'EnemyRanged', Raider: 'RaiderSmg', Rifleman: 'RiflemanRifle', Shotgunner: 'RaiderShotgun', Stormer: 'StormerScatter', Tank: 'TankLmg', Marksman: 'MarksmanRifle', Riveter: 'Riveter', Overseer: 'OverseerCarbine', Electrician: 'ElectricianArc' };
// a typical group of three of the map, and what a player wears who goes there for the first time
const maps = [
  ['valeria (beginner)', 0.08, ['Ranged', 'Raider']],
  ['valeria', 0.18, ['Raider', 'Raider', 'Shotgunner']],
  ['suburbs', 0.25, ['Raider', 'Rifleman', 'Shotgunner']],
  ['fields', 0.33, ['Raider', 'Rifleman', 'Stormer']],
  ['industrial', 0.4, ['Riveter', 'Overseer', 'Electrician']],
  ['depot', 0.43, ['Raider', 'Rifleman', 'Stormer']],
  ['quarry', 0.46, ['Raider', 'Shotgunner', 'Rifleman']],
  ['harbor', 0.48, ['Raider', 'Stormer', 'Marksman']],
  ['oldtown', 0.5, ['Raider', 'Stormer', 'Tank']],
  ['forest', 0.52, ['Raider', 'Marksman', 'Shotgunner']],
  ['checkpoint', 0.56, ['Raider', 'Tank', 'Marksman']],
];
const pad = (s, n) => String(s).padEnd(n), num = (x, n = 7) => (isFinite(x) ? x.toFixed(0) : '-').padStart(n);
console.log('ORDINARY GROUPS (standard tier), damage per minute to the player after fitting armor; seconds a standing player lives');
console.log(pad('map', 20), pad('armor', 6), 'before: stand strafe  juke  dies | after: stand strafe  juke  dies');
for (const [map, armor, group] of maps) {
  const row = old => {
    const t = old ? neutral : threats[map];
    const per = Object.keys(ways).map(way => 60 * (1 - armor) * t.damage * group.reduce((sum, n) => sum + avg([1, 2, 3, 4, 5, 6].map(() => gunner(enemy(n, old), gun(weaponOf[n], old), t, way))), 0));
    return per.map(x => num(x)).join('') + num(6000 / per[0], 6);
  };
  console.log(pad(map, 20), pad(Math.round(armor * 100) + '%', 6), '      ', row(true), '|      ', row(false));
}

// ---------- bosses ----------
// attack: [name, every, warning, recovery, damage, from, to, phase it starts in (0-2), walks up to him]
const A = (name, every, warn, rest, damage, min, max, phase = 0, closes = false) => ({ name, every, warn, rest, damage, min, max, phase, closes });
const bosses = [
  { id: 'Warlord', map: 'valeria', gun: 'WarlordSmg', arms: 'ServicePistol', phases: [0.5],
    old: [A('grenade', 6, 0.75, 0, 34, 2.8, 11)],
    now: [A('grenade', 9, 0.75, 0, 34, 2.8, 11), A('kick', 3.5, 0.7, 0.8, 18, 0, 2.6), A('charge', 8, 1.1, 1.7, 28, 3.2, 9, 0, true), A('volley', 11, 0.8, 0.8, 34, 2.5, 13)] },
  { id: 'Captain', map: 'suburbs', gun: 'CaptainRifle', arms: 'Smg', phases: [0.6, 0.25],
    old: [A('grenade', 7, 0.75, 0, 34, 2.8, 11)],
    now: [A('grenade', 10, 0.75, 0, 34, 2.8, 11), A('fan', 6, 0.8, 1.2, 28, 0, 13), A('mortar', 10, 0.7, 0.8, 60, 0, 20)] },
  { id: 'Reaper', map: 'fields', arms: 'BurstCarbine', phases: [0.65, 0.3], taken: [0.8, 0.87],
    old: [A('sweep', 2.2, 1, 1.3, 30, 0, 4.2), A('sickle', 4, 0.9, 1.4, 22, 3.5, 11), A('rows', 8, 1.2, 1, 24, 3.2, 13), A('leap', 7, 1.1, 1, 26, 2.5, 13, 0, true)] },
  { id: 'Foreman', map: 'industrial', gun: 'ForemanRivets', arms: 'AssaultRifle', phases: [0.6, 0.3],
    old: [A('slam', 6, 0.9, 1.1, 40, 0, 3), A('slag', 25, 2, 0, 15, 4, 20, 1)],
    now: [A('slam', 4.5, 0.9, 0.8, 40, 0, 3), A('slag', 16, 2, 0, 15, 4, 20, 1), A('leap', 5.5, 1.1, 1.4, 32, 4, 13, 0, true)] },
  { id: 'Dynamo', map: 'industrial', arms: 'AssaultRifle', phases: [0.5], taken: [0.5, 0.7],
    old: [A('arc', 1.8, 0.6, 0, 7, 0, 14), A('burst', 12, 1.4, 1.1, 45, 0, 7.5)],
    now: [A('arc', 1.5, 0.6, 0, 7, 0, 14), A('burst', 7, 1.4, 0.8, 45, 0, 7.5), A('leap', 5.5, 1.1, 1.4, 26, 5, 13, 0, true)] },
  { id: 'Compactor', map: 'industrial', gun: 'CompactorScrap', arms: 'AssaultRifle', phases: [0.5], taken: [0.38, 0.68],
    old: [A('charge', 9, 0.9, 2, 45, 3.5, 14, 0, true), A('cube', 10, 1.3, 0, 35, 0, 20, 1)],
    now: [A('charge', 6, 0.9, 1.8, 45, 3.5, 14, 0, true), A('cube', 7, 1.3, 0, 35, 0, 20, 1), A('leap', 5.5, 1.1, 1.4, 34, 4, 13, 0, true)] },
  { id: 'Switchman', map: 'depot', arms: 'AssaultRifle', phases: [0.65, 0.3],
    old: [A('lever', 3, 1, 1.9, 30, 0, 3.4), A('points', 6, 0.9, 1.8, 28, 0, 14), A('lantern', 9, 0.9, 1.8, 26, 3, 12), A('leap', 7, 1.1, 1.8, 24, 3, 13, 0, true)] },
  { id: 'Powderman', map: 'quarry', arms: 'BattleRifle', phases: [0.65, 0.3],
    old: [A('slam', 1.4, 0.8, 1.3, 30, 0, 3.6), A('sticks', 2.5, 0.9, 1.4, 26, 2.5, 17), A('keg', 6, 0.9, 1.4, 34, 3.5, 16), A('drill', 5.5, 1, 1.4, 24, 3, 14), A('leap', 7, 1.1, 1.3, 26, 3, 13, 0, true)] },
  { id: 'Dschungelmungel', map: 'harbor', arms: 'BattleRifle', phases: [0.66, 0.33],
    old: [A('nuts', 4, 0.7, 2.2, 22, 0, 13), A('paw', 6, 0.9, 2.2, 26, 3, 13, 0, true), A('roots', 7, 0.9, 2, 16, 0, 12), A('drum', 12, 0.9, 3, 32, 0, 7), A('leap', 7, 1.1, 2, 24, 3, 13, 0, true)] },
  { id: 'Bullnuss', map: 'oldtown', arms: 'HarvesterLmg', phases: [0.65, 0.3],
    old: [A('rush', 3, 0.9, 2, 40, 2, 14, 0, true), A('nut', 4, 0.8, 2, 30, 3, 13), A('cracker', 3.5, 1.8, 2, 38, 0, 5), A('bell', 24, 0.9, 2, 20, 0, 30, 1)] },
  { id: 'Poacher', map: 'forest', arms: 'HarvesterLmg', phases: [0.65, 0.3],
    old: [A('shot', 4.5, 1.2, 1.6, 38, 3, 30), A('butt', 2.4, 0.9, 1.6, 28, 0, 3), A('snare', 10, 0.6, 1.5, 18, 4, 14), A('leap', 7, 1.1, 1.5, 26, 6, 13, 0, true)] },
  { id: 'Paulingo', map: 'checkpoint', arms: 'HarvesterLmg', phases: [0.65, 0.3],
    old: [A('bottle', 3.5, 0.8, 1.8, 30, 2, 14), A('fan', 5, 0.9, 1.8, 40, 0, 12), A('sack', 3, 0.8, 1.8, 30, 0, 3), A('holdup', 9, 1, 2.4, 52, 0, 14), A('leap', 7, 1.1, 1.8, 24, 3, 13, 0, true)] },
];
// how a player fights: share of his bullets that hit, share of announced attacks that hit him, how he takes the guns, does he shoot while they aim at him
const players = {
  sprays: { aim: 0.9, caught: 1, way: 'stand', fires: 1, keeps: 9, legs: 0 },
  normal: { aim: 0.65, caught: 0.35, way: 'strafe', fires: 0.6, keeps: 7, legs: 2 },
  skilled: { aim: 0.6, caught: 0.12, way: 'juke', fires: 0.55, keeps: 7, legs: 2.4 },
};
function bossFight(b, style, old) {
  const e = enemy(b.id, old), w = gun(b.arms, old), t = old ? neutral : threats[b.map], p = players[style];
  const attacks = old || !b.now ? b.old : b.now, taken = (b.taken || [1, 1])[old ? 0 : 1], armor = maps.find(m => m[0] === b.map)[1];
  const shove = (2.4 + w.damage * 0.07) * (old ? 1 : 0.06) / 12, pellets = Math.max(1, w.pellets), burst = Math.max(1, w.burstCount);
  const gunDps = b.gun ? avg([1, 2, 3].map(() => gunner(e, gun(b.gun, old), t, p.way))) : 0;
  let hp = e.maxHealth, d = 9, time = 0, rounds = 0, mag = w.magazineSize, nextShot = 0, hurt = 0, busy = 0, run = null, near = 0;
  const next = attacks.map((a, i) => 1.5 + i * 1.2);
  while (hp > 0 && time < 400) {
    const f = hp / e.maxHealth, phase = b.phases.filter(x => f <= x).length;
    if (time >= nextShot && Math.random() < p.fires * 1.0) {
      // one pull: a burst counts as so many rounds
      for (let i = 0; i < burst && mag > 0; i++, mag--, rounds++)
        if (Math.random() < p.aim) { hp -= w.damage * pellets * taken; d += shove * (d < 16 ? 1 : 0); }
      nextShot = time + w.fireInterval;
      if (mag <= 0) { mag = w.magazineSize; nextShot = time + w.reloadSeconds; }
    } else if (time >= nextShot) nextShot = time + w.fireInterval;
    // no men on Easy and Medium: there these three attack more often instead (BossBase.Furious)
    const furious = !old && phase > 0 && ['Warlord', 'Captain', 'Reaper'].includes(b.id);
    const pace = (old ? 1 : (1 + 0.12 * phase) / (furious ? 0.8 : 1));
    if (run && time >= run.at) {
      const a = run.a;
      if (a.closes) d = Math.max(1.5, d - 7);
      if (Math.random() < p.caught) hurt += a.damage * t.boss * (1 - armor);
      busy = time + a.rest / (old ? 1 : 1.15); run = null;
    }
    if (!run && time >= busy) {
      const i = attacks.findIndex((a, k) => time >= next[k] && phase >= a.phase && d >= a.min && d <= a.max);
      if (i >= 0) { run = { a: attacks[i], at: time + attacks[i].warn }; next[i] = time + attacks[i].every / pace; }
      else {
        // walks up to the distance he likes, if the bullets let him; the player backs off
        const like = b.gun ? (e.preferredMinDistance + e.preferredMaxDistance) / 2 : 2.2;
        if (d > like) d -= e.moveSpeed * (old ? 1 : 1 + 0.12 * phase) * DT;
        if (d < p.keeps) d += p.legs * DT;
        hurt += gunDps * t.boss * (1 - armor) * DT;
      }
    }
    if (d < 4) near += DT;
    d = Math.max(1.2, d);
    time += DT;
  }
  return { time, rounds, perMinute: hurt / time * 60, near: near / time };
}
console.log('\nBOSSES (day, without guards), weapon and armor that fit the map. sprays = the tester: stands and holds the trigger');
console.log(pad('boss', 16), pad('weapon', 14), pad('hp/eff before', 14), pad('hp/eff after', 13), 'player  | before: sec rounds  mags  dmg/min  dies | after: sec rounds  mags  dmg/min  dies');
for (const b of bosses)
  for (const style of Object.keys(players)) {
    const side = old => {
      const r = Array.from({ length: 30 }, () => bossFight(b, style, old)), m = k => avg(r.map(x => x[k])), mag = gun(b.arms, old).magazineSize;
      const dies = 6000 / m('perMinute');
      return num(m('time'), 5) + num(m('rounds')) + (m('rounds') / mag).toFixed(1).padStart(6) + num(m('perMinute'), 9) + (dies < m('time') ? num(dies, 5) + 's' : ' lives');
    };
    const eff = old => { const h = enemy(b.id, old).maxHealth; return `${h}/${Math.round(h / (b.taken || [1, 1])[old ? 0 : 1])}`; };
    const first = style === 'sprays';
    console.log(pad(first ? b.id : '', 16), pad(first ? b.arms : '', 14), pad(first ? eff(true) : '', 14), pad(first ? eff(false) : '', 13), pad(style, 7), '|       ', side(true), '|      ', side(false));
  }
