// Enemy-vs-player hit simulation for Dustline (top-down 2D). Monte Carlo over player behaviours.
// node combat-sim.js [old|new]
const mode = process.argv[2] || 'new';
const DT = 0.01, HIT_R = 0.55, PLAYER_SPEED = 4, ACCEL = 30;
const DODGE = { dist: 3.6, dur: 0.6, inv: 0.3, cd: 3 };

// windup, interval (pause after burst), burst, burstInterval, pellets, damage, spread (deg, full), speed, lead, leadNoise, dist, lock
const OLD = {
  Scavenger:  { w: .35, i: 1.4, b: 1, bi: .1, p: 1, d: 8,   s: 4,  v: 13, lead: 0,   n: 0,   dist: 7.5 },
  Raider:     { w: .45, i: 1.7, b: 4, bi: .12, p: 1, d: 4,  s: 9,  v: 13, lead: 0,   n: 0,   dist: 6.5 },
  Rifleman:   { w: .7,  i: 2.4, b: 1, bi: .1, p: 1, d: 12,  s: 2.5, v: 13, lead: 0,  n: 0,   dist: 12 },
  Shotgunner: { w: .4,  i: 2.0, b: 1, bi: .1, p: 6, d: 3.5, s: 22, v: 13, lead: 0,   n: 0,   dist: 4 },
  Captain:    { w: .5,  i: 1.6, b: 3, bi: .11, p: 1, d: 8,  s: 6,  v: 13, lead: 0,   n: 0,   dist: 7.5 },
};
const NEW = {
  Scavenger:  { w: .35, i: 1.4, b: 1, bi: .1, p: 1, d: 8,   s: 4,  v: 14, lead: 0,   n: 0,   dist: 7.5 },
  Raider:     { w: .45, i: 1.7, b: 4, bi: .12, p: 1, d: 4,  s: 9,  v: 18, lead: .6,  n: .3,  dist: 6.5 },
  Rifleman:   { w: .7,  i: 2.4, b: 1, bi: .1, p: 1, d: 12,  s: 2.5, v: 24, lead: .85, n: .2, dist: 12 },
  Shotgunner: { w: .4,  i: 2.0, b: 1, bi: .1, p: 6, d: 3.5, s: 22, v: 16, lead: .3,  n: .3,  dist: 4 },
  Captain:    { w: .5,  i: 1.6, b: 3, bi: .11, p: 1, d: 8,  s: 6,  v: 20, lead: .75, n: .2,  dist: 7.5 },
  Stürmer:    { w: .3,  i: 1.3, b: 1, bi: .1, p: 5, d: 4,   s: 26, v: 16, lead: .4,  n: .3,  dist: 2.5 },
  Tank:       { w: .8,  i: 2.2, b: 10, bi: .1, p: 1, d: 3.5, s: 14, v: 15, lead: .4, n: .35, dist: 5 },
  Marksman:   { w: 1.1, i: 3.2, b: 1, bi: .1, p: 1, d: 22,  s: 0.8, v: 32, lead: .9, n: .15, dist: 15, lock: .25 },
};
const E = mode === 'old' ? OLD : NEW;

function gauss() { let u = 0, v = 0; while (!u) u = Math.random(); while (!v) v = Math.random(); return Math.sqrt(-2 * Math.log(u)) * Math.cos(2 * Math.PI * v); }

// behaviours: returns desired unit direction (tangential sign) given time; dodge policy
const BEHAVIOURS = {
  stand:  { dir: () => 0, dodge: false },
  strafe: { dir: () => 1, dodge: false },                                  // runs one way, constant
  casual: { flip: [1.5, 3], dodge: false },                                // changes direction every 1.5..3 s
  juke:   { flip: [0.3, 0.7], dodge: false },                              // jukes, no dodge
  skilled:{ flip: [0.3, 0.7], dodge: true, react: 0.25 },                  // jukes, dodges on telegraph end
};

function run(e, beh, seconds) {
  // player on circle of radius dist around enemy at origin; position in 2D
  let px = e.dist, py = 0, vx = 0, vy = 0, sign = 1, nextFlip = 0;
  let t = 0, dmg = 0, shots = 0, hits = 0;
  let dodgeEnd = -1, dodgeStart = -9, dodgeDir = [0, 0], dodgeReady = 0;
  const bullets = [];
  let phase = 'windup', phaseEnd = e.w, burstLeft = 0, lockDir = null;
  const B = BEHAVIOURS[beh];
  function aimDir(extra = 0) {
    // intercept with lead (extra = time until the shot leaves, for a locked aim)
    let tt = Math.hypot(px, py) / e.v + extra;
    const L = e.lead * (1 + gauss() * e.n);
    for (let k = 0; k < 3; k++) { const ax = px + vx * tt * L, ay = py + vy * tt * L; tt = Math.hypot(ax, ay) / e.v + extra; }
    const ax = px + vx * tt * L, ay = py + vy * tt * L; const m = Math.hypot(ax, ay);
    return [ax / m, ay / m];
  }
  function fire() {
    const base = lockDir || aimDir();
    for (let k = 0; k < e.p; k++) {
      const a = (Math.random() - .5) * e.s * Math.PI / 180;
      const c = Math.cos(a), s = Math.sin(a);
      bullets.push({ x: 0, y: 0, dx: base[0] * c - base[1] * s, dy: base[0] * s + base[1] * c, life: e.dist * 2.2 / e.v });
      shots++;
    }
  }
  while (t < seconds) {
    // player movement
    let want = [0, 0];
    const r = Math.hypot(px, py), tx = -py / r, ty = px / r;
    if (B.flip) { if (t >= nextFlip) { sign = Math.random() < .5 ? -1 : 1; nextFlip = t + B.flip[0] + Math.random() * (B.flip[1] - B.flip[0]); } want = [tx * sign, ty * sign]; }
    else if (B.dir() !== 0) want = [tx, ty];
    // keep distance (radial correction)
    const rad = (e.dist - r) * 0.8; want[0] += px / r * rad * 0.2; want[1] += py / r * rad * 0.2;
    let tvx = want[0] * PLAYER_SPEED, tvy = want[1] * PLAYER_SPEED;
    if (t < dodgeEnd) { tvx = dodgeDir[0] * DODGE.dist / DODGE.dur; tvy = dodgeDir[1] * DODGE.dist / DODGE.dur; vx = tvx; vy = tvy; }
    else { const dvx = tvx - vx, dvy = tvy - vy, dm = Math.hypot(dvx, dvy), st = ACCEL * DT; if (dm <= st) { vx = tvx; vy = tvy; } else { vx += dvx / dm * st; vy += dvy / dm * st; } }
    px += vx * DT; py += vy * DT;

    // enemy state machine
    if (phase === 'windup') {
      if (e.lock && !lockDir && t >= phaseEnd - e.lock) lockDir = aimDir(e.lock);
      // skilled player dodges shortly after the windup ends (reaction)
      if (t >= phaseEnd) { phase = 'burst'; burstLeft = e.b; phaseEnd = t; }
    }
    if (phase === 'burst' && t >= phaseEnd) {
      fire(); burstLeft--; phaseEnd = t + e.bi;
      if (burstLeft <= 0) { phase = 'pause'; phaseEnd = t + e.i; lockDir = null; }
    }
    if (phase === 'pause' && t >= phaseEnd) { phase = 'windup'; phaseEnd = t + e.w; }
    // skilled dodge: when the telegraph is about to end (it sees the glow), with reaction, if ready
    if (B.dodge && t >= dodgeReady && phase === 'windup' && phaseEnd - t <= 0.05 + Math.random() * 0.0) {
      const rr = Math.hypot(px, py); const s2 = Math.random() < .5 ? -1 : 1;
      dodgeDir = [-py / rr * s2, px / rr * s2]; dodgeStart = t + B.react; dodgeEnd = -1; dodgeReady = t + DODGE.cd; pendingDodge = true;
    }
    if (typeof pendingDodge !== 'undefined' && pendingDodge && t >= dodgeStart) { dodgeEnd = t + DODGE.dur; pendingDodge = false; }
    const invulnerable = t >= dodgeEnd - DODGE.dur && t < dodgeEnd - DODGE.dur + DODGE.inv && dodgeEnd > 0;

    // bullets
    for (let k = bullets.length - 1; k >= 0; k--) {
      const b = bullets[k];
      b.x += b.dx * e.v * DT; b.y += b.dy * e.v * DT; b.life -= DT;
      if (Math.hypot(b.x - px, b.y - py) < HIT_R) { if (!invulnerable) { dmg += e.d; hits++; } bullets.splice(k, 1); continue; }
      if (b.life <= 0) bullets.splice(k, 1);
    }
    t += DT;
  }
  return { dps: dmg / seconds, rate: hits / Math.max(1, shots) };
}
var pendingDodge = false;

const RUNS = 60, SECONDS = 30;
const armors = [0, 0.37, 0.6, 0.8];
console.log(`mode=${mode}  (player 100 HP, TTK in s at armor ${armors.map(a => a * 100 + '%').join(' / ')})`);
for (const [name, e] of Object.entries(E)) {
  const row = [];
  for (const beh of Object.keys(BEHAVIOURS)) {
    let dps = 0, rate = 0;
    for (let k = 0; k < RUNS; k++) { const r = run(e, beh, SECONDS); dps += r.dps; rate += r.rate; }
    dps /= RUNS; rate /= RUNS;
    const ttk = armors.map(a => dps > 0 ? (100 / (dps * (1 - a))).toFixed(0) : '∞').join('/');
    row.push(`${beh}: ${(rate * 100).toFixed(0)}% ${dps.toFixed(1)}dps ttk ${ttk}`);
  }
  console.log(name.padEnd(11), row.join(' | '));
}
