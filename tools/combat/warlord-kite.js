// Does walking backwards and shooting beat the Scrap Warlord? Before and after, on open ground.
//   node tools/combat/warlord-kite.js [commit to compare with, default 4b9a7d73] [runs]
// Numbers come from WarlordPlan.cs and the .asset files. The player has 100 health, no armor, hits with 9 of 10 bullets
// and does not die here: the damage he takes is counted. Off the screen the boss neither shoots nor attacks (RangedEnemy,
// BossBase), as in the game. No walls (a charge into one stuns him), no guards: compare columns, do not trust single numbers.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const root = path.resolve(__dirname, '../..'), base = process.argv[2] || '4b9a7d73', RUNS = +process.argv[3] || 300, P = 'Assets/_Project/';
const read = (file, old) => old ? execFileSync('git', ['-C', root, 'show', `${base}:${P}${file}`], { encoding: 'utf8' }) : fs.readFileSync(path.join(root, P, file), 'utf8');
const asset = (file, old) => Object.fromEntries([...read(file, old).matchAll(/^ {2}(\w+): (-?[\d.]+)\r?$/gm)].map(m => [m[1], +m[2]]));
const DT = 0.02, PACE = +read('Scripts/World/Pace.cs').match(/Walk = ([\d.]+)f/)[1], WALK = 4 * PACE, BODY = 0.35, REACT = 0.5;
// half the picture on the ground, to the edge that counts (3 % margin) and with the lean of the camera towards the aim
const VIEW = { down: 5.4 * 0.94 / Math.sin(50 * Math.PI / 180) + 0.38, side: 5.4 * 20 / 9 * 0.94 + 0.38 };
const gauss = () => Math.sqrt(-2 * Math.log(Math.random() || 1e-9)) * Math.cos(2 * Math.PI * Math.random());

function numbers(old) {
  const t = read('Scripts/Enemies/Valeria/WarlordPlan.cs', old), n = {};
  for (const m of t.matchAll(/(\w+) = (-?[\d.]+)f?(?=[,;])/g)) n[m[1]] ??= +m[2];
  for (const m of t.matchAll(/float\[\] (\w+) = \{ ([\d.]+)f, ([\d.]+)f \}/g)) n[m[1]] = [+m[2], +m[3]];
  n.weapon = t.match(/WeaponPace\(int phase\) => phase > 0 \? ([\d.]+)f : ([\d.]+)f/).slice(1).map(Number).reverse();
  n.pace = t.match(/WalkPace\(int phase\) => phase > 0 \? ([\d.]+)f : ([\d.]+)f/).slice(1).map(Number).reverse();
  n.e = asset('ScriptableObjects/Enemies/Enemy_Warlord.asset', old); n.gun = asset('ScriptableObjects/Weapons/Weapon_WarlordSmg.asset', old);
  n.nade = asset('ScriptableObjects/Combat/Grenade_Enemy.asset', old);
  n.farthest = n.ChargeFarthest || n.ChargeLength; n.follow = n.ChargeFollow || 0;
  return n;
}

// Seconds of fire until he is dead, every bullet a hit.
function kill(hp, w) {
  let t = 0, mag = w.magazineSize, burst = w.burstCount || 1;
  for (;;) {
    for (let i = 0; i < burst; i++) { hp -= w.damage; mag--; if (hp <= 0) return t + i * (w.burstInterval || 0); if (mag <= 0) break; }
    if (mag <= 0) { mag = w.magazineSize; t += (burst - 1) * (w.burstInterval || 0) + w.reloadSeconds; } else t += w.fireInterval;
  }
}

function fight(n, w, style, view) {
  let bx = 0, by = 0, px = 5, py = 0, hp = n.e.maxHealth, t = 0, hurt = { gun: 0, charge: 0, volley: 0, own: 0, kick: 0 }, charges = 0, seenFor = 0;
  let next = { kick: 0, charge: 2.5, volley: 5 }, nextAttack = 0, act = null, away = 0, mag = w.magazineSize, fire = 0;
  let wind = 0, burst = 0, shot = 0, gunAt = 0, volleys = 2, nadeAt = n.e.grenadeCooldown * 0.6, side = 1, flip = 0, dodge = 0, noticed = 0;
  const bullets = [], bombs = [];
  while (hp > 0 && t < 200) {
    let dx = px - bx, dy = py - by, d = Math.hypot(dx, dy) || 0.01; dx /= d; dy /= d;
    const phase = hp <= n.e.maxHealth / 2 ? 1 : 0, seen = d <= VIEW[view];
    if (seen) seenFor += DT;
    // the player
    let vx = 0, vy = 0;
    if (t >= flip) { side = Math.random() < 0.5 ? -1 : 1; flip = t + 0.7 + Math.random(); }
    const danger = act && act.kind === 'charge' && act.locked && t >= act.at + act.lockAt + REACT * (act.lockAt ? 0.7 : 1) ? act : null;
    const ring = bombs.find(b => t >= b.thrown + REACT && Math.hypot(b.x - px, b.y - py) < n.nade.radius + BODY);
    if (style !== 'kite' && danger && Math.abs((px - bx) * -danger.dy + (py - by) * danger.dx) < n.ChargeWidth / 2 + BODY + 0.1) {
      const s = (px - bx) * -danger.dy + (py - by) * danger.dx >= 0 ? 1 : -1; vx = -danger.dy * s; vy = danger.dx * s;
    } else if (style !== 'kite' && ring) { const s = (px - ring.x) * -dy + (py - ring.y) * dx >= 0 ? 1 : -1; vx = -dy * s; vy = dx * s; }
    else if (style === 'strafe') { vx = -dy * side + (d < 6 ? dx * 0.5 : 0); vy = dx * side + (d < 6 ? dy * 0.5 : 0); const l = Math.hypot(vx, vy); vx /= l; vy /= l; }
    else { vx = dx; vy = dy; }
    vx *= WALK; vy *= WALK; px += vx * DT; py += vy * DT;
    if (t >= fire && d <= w.range * 1.5) {
      for (let i = 0; i < (w.burstCount || 1) && mag > 0; i++, mag--) if (Math.random() < 0.9) hp -= w.damage * (act && act.kind === 'stun' ? n.StunFactor : 1);
      fire = t + w.fireInterval; if (mag <= 0) { mag = w.magazineSize; fire = t + w.reloadSeconds; }
    }
    // the boss
    const speed = n.e.moveSpeed * PACE, leaves = d >= (n.AwayFrom || 1e9) && vx * dx + vy * dy >= n.AwaySpeed;
    if (!act) {
      away = leaves ? away + DT : Math.max(0, away - 2 * DT);
      const sooner = away >= (n.AwaySeconds || 1e9) ? n.AwaySooner : 0;
      if (seen && t >= nextAttack) {
        if (d <= n.KickReach && t >= next.kick) act = { kind: 'kick', at: t, end: t + n.KickWarn };
        else if (t >= next.charge - sooner && d >= n.ChargeNearest && d <= n.farthest) { act = { kind: 'charge', at: t, end: t + n.ChargeWarn, left: n.ChargeLength, locked: false, lockAt: n.follow }; charges++; }
        else if (t >= next.volley && d > n.KickReach) act = { kind: 'volley', at: t, end: t + n.VolleyWarn };
      }
    }
    if (act) {
      wind = burst = 0;
      const done = every => { next[act.kind] = t + every[phase]; nextAttack = t + 0.8; act = null; };
      if (act.kind === 'charge') {
        if (!act.locked) {
          let ax = px, ay = py;
          if (leaves) for (let i = 0, time = act.end - t + d / n.ChargeSpeed; i < 4; i++) { ax = px + vx * time; ay = py + vy * time; time = act.end - t + Math.hypot(ax - bx, ay - by) / n.ChargeSpeed; }
          const l = Math.hypot(ax - bx, ay - by); act.dx = (ax - bx) / l; act.dy = (ay - by) / l;
          act.locked = t >= act.at + n.follow;
        }
        if (t >= act.end) {
          bx += act.dx * n.ChargeSpeed * DT; by += act.dy * n.ChargeSpeed * DT; act.left -= n.ChargeSpeed * DT;
          const along = (px - bx) * act.dx + (py - by) * act.dy, off = Math.abs((px - bx) * -act.dy + (py - by) * act.dx);
          if (!act.struck && along > -1 && along < 1.6 && off < n.ChargeWidth / 2) { act.struck = true; hurt.charge += 28; px += -act.dy * 1.5; py += act.dx * 1.5; }
          if (act.left <= 0) done(n.chargeEvery);
        }
      } else if (t >= act.end) {
        if (act.kind === 'kick') { if (d <= n.KickRadius) { hurt.kick += 18; px += dx * 1.5; py += dy * 1.5; } done(n.kickEvery); }
        else {
          const v = Math.hypot(vx, vy) || 1, ahead = n.VolleyFarthest ? Math.min(n.VolleyFarthest, Math.max(n.VolleyApart, v * n.nade.fuseSeconds)) : n.VolleyApart;
          for (const far of [0, ahead, -n.VolleyApart]) bombs.push({ x: px + vx / v * far, y: py + vy / v * far, thrown: t, at: t + n.nade.fuseSeconds, kind: 'volley' });
          done(n.volleyEvery);
        }
      }
    } else {
      const own = (n.stride && d > n.StrideFrom && d <= n.StrideTo ? Math.max(n.pace[phase], n.stride[phase] / speed) : n.pace[phase]) * speed;
      const hurry = d > n.e.preferredMaxDistance + 1 ? 1.5 + (d > 12 ? 0.2 : 0) : 1;
      let go = 0;
      if (seen) {
        if (burst > 0) { if (t >= shot) {
          burst--; shot = t + n.gun.burstInterval;
          const lead = Math.max(0, n.e.aimLead * (1 + gauss() * n.e.aimNoise)), f = d / n.gun.projectileSpeed;
          let ax = px + vx * f * lead, ay = py + vy * f * lead; const a = Math.atan2(ay - by, ax - bx) + (Math.random() - 0.5) * n.gun.spreadDegrees * Math.PI / 180;
          bullets.push({ x: bx, y: by, vx: Math.cos(a) * n.gun.projectileSpeed, vy: Math.sin(a) * n.gun.projectileSpeed, left: n.gun.range * 1.5 });
          if (!burst) { gunAt = t + n.gun.fireInterval / n.weapon[phase]; if (--volleys <= 0) { volleys = 2; gunAt = Math.max(gunAt, t + n.gun.reloadSeconds / n.weapon[phase]); } }
        } } else if (wind) { if (t >= wind) { wind = 0; burst = n.gun.burstCount; shot = t; } }
        else if (t >= gunAt && d <= n.gun.range) wind = t + n.e.windupSeconds;
        if (t >= nadeAt && d <= n.nade.throwRange && d >= n.nade.radius && !wind && !burst) { bombs.push({ x: px, y: py, thrown: t, at: t + n.nade.fuseSeconds, kind: 'own' }); nadeAt = t + n.e.grenadeCooldown; }
        go = d > 5.4 ? own * hurry : d < 2.2 ? -own : 0; if (wind) go *= 0.6;
      } else { wind = burst = 0; go = own * hurry; }
      bx += dx * go * DT; by += dy * go * DT;
    }
    for (let i = bullets.length - 1; i >= 0; i--) {
      const b = bullets[i]; b.x += b.vx * DT; b.y += b.vy * DT; b.left -= n.gun.projectileSpeed * DT;
      if (Math.hypot(b.x - px, b.y - py) < 0.34 + 0.15) { hurt.gun += n.gun.damage; bullets.splice(i, 1); } else if (b.left <= 0) bullets.splice(i, 1);
    }
    for (let i = bombs.length - 1; i >= 0; i--) if (t >= bombs[i].at) {
      const b = bombs[i], far = Math.hypot(b.x - px, b.y - py); bombs.splice(i, 1);
      if (far <= n.nade.radius) hurt[b.kind] += n.nade.damage * (1 - 0.65 * far / n.nade.radius);
    }
    t += DT;
  }
  return { time: t, seen: seenFor / t, charges, ...hurt };
}

const set = { before: numbers(true), after: numbers(false) }, guns = { 'Pistol (start)': 'Pistol', 'Burst Carbine': 'BurstCarbine' };
console.log('Every bullet a hit, seconds:', Object.entries(guns).map(([name, g]) => `${name} ${Object.values(set).map(n => kill(n.e.maxHealth, asset(`ScriptableObjects/Weapons/Weapon_${g}.asset`)).toFixed(1)).join(' -> ')}`).join(', '));
for (const [k, n] of Object.entries(set)) {
  // the farthest start of a charge that still reaches somebody who walks straight away: 1.6 m before his middle he hits
  const s = n.ChargeSpeed, reach = n.ChargeLength / s * (s - WALK) - n.ChargeWarn * WALK + 1.6;
  console.log(`${k}: charge reaches a player walking away from up to ${reach.toFixed(1)} m, begins at up to ${n.farthest} m`);
}
console.log('\n| Player | Weapon | Way over the screen | | seconds | on screen | charges | damage: SMG | charge | volley | grenade | kick | all | per second |\n' + '|---'.repeat(14) + '|');
for (const [style, label] of [['kite', 'straight back'], ['dodge', 'back, leaves lanes and rings'], ['strafe', 'sideways, leaves lanes and rings']])
  for (const [name, g] of Object.entries(guns)) for (const view of ['down', 'side']) for (const [k, n] of Object.entries(set)) {
    const w = asset(`ScriptableObjects/Weapons/Weapon_${g}.asset`), r = Array.from({ length: RUNS }, () => fight(n, w, style, view)), a = f => r.reduce((x, y) => x + y[f], 0) / RUNS;
    const all = a('gun') + a('charge') + a('volley') + a('own') + a('kick');
    console.log(`| ${label} | ${name} | ${view} | ${k} | ${a('time').toFixed(1)} | ${(a('seen') * 100).toFixed(0)} % | ${a('charges').toFixed(1)} | ${['gun', 'charge', 'volley', 'own', 'kick'].map(f => a(f).toFixed(0)).join(' | ')} | ${all.toFixed(0)} | ${(all / a('time')).toFixed(1)} |`);
  }
