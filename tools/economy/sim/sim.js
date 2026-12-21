// Progressions- und Wirtschafts-Simulation für Escape Dustline (Monte-Carlo, ohne Abhängigkeiten).
// Aufruf aus der Repo-Wurzel:
//   node tools/economy/sim/sim.js                 # alle Szenarien, Kurzbericht
//   node tools/economy/sim/sim.js fix --runs 400  # ein Szenario
//   node tools/economy/sim/sim.js all --md tools/economy/sim/ergebnis.md
//   node tools/economy/sim/sim.js fix --set survivalPerGearStep=0.04 --set xp.curve.c=8
// Alle Annahmen stehen in config.js. Ausgabe = Median über alle Läufe.

global.ECON = require("../data.js"); require("../data2.js");
const E = global.ECON;
const { base, scenarios } = require("./config.js");

// ---------- Hilfen ----------
function rng(seed) { let a = seed >>> 0; return () => { a = (a + 0x6D2B79F5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; }; }
const median = a => { const s = [...a].sort((x, y) => x - y); return s.length ? s[Math.floor(s.length / 2)] : NaN; };
const clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
function setPath(o, path, v) { const k = path.split("."); let x = o; while (k.length > 1) { const p = k.shift(); x[p] = x[p] && typeof x[p] === "object" ? { ...x[p] } : {}; x = x[p]; } x[k[0]] = v; }

function buildConfig(name, sets) {
  const c = { ...base, ...scenarios[name], name };
  for (const [p, v] of sets) setPath(c, p, v); // setPath kopiert entlang des Pfads, Funktionen bleiben erhalten
  return c;
}

// Verkaufswerte der Funde je Seltenheit aus dem Katalog (data.js/data2.js)
function lootPools(cfg) {
  const pools = [[], [], [], [], [], []];
  for (const i of E.items) if (cfg.lootCats.includes(i.cat) && i.sell > 0 && i.r <= 4) pools[i.r].push(i.sell);
  return pools;
}

const xpFor = (cfg, L) => { const s = Math.max(1, L) - 1, k = cfg.xp.curve; return k.a + k.b * s + k.c * s * s; };
function cumXp(cfg, L) { let t = 0; for (let l = 1; l < L; l++) t += xpFor(cfg, l); return t; }

// ---------- ein Spielerleben ----------
function simulate(cfg, arch, seed, pools) {
  const R = rng(seed);
  const A = cfg.archetypes[arch];
  const maps = Object.entries(cfg.maps).filter(([id]) => id !== "industrial" || cfg.industrial);
  const tradersIds = Object.keys(cfg.traders);
  const totalQuests = cfg.quests ? Object.values(cfg.quests.chapters).flat().reduce((a, b) => a + b, 0) + cfg.quests.main + cfg.quests.secret : 0;

  const P = {
    coins: cfg.startCoins, crystals: cfg.startCrystals + cfg.tutorialCrystals, crystalsEarned: 0,
    xp: 0, level: 1, w: 0, a: 0, pack: 0, wear: 0,
    rank: Object.fromEntries(tradersIds.map(t => [t, 1])),
    cnt: { kills: 0, extract: 0, raiders: 0, bosses: 0, grenades: 0, lootValue: 0, bodies: 0, crates: 0 },
    baseCnt: Object.fromEntries(tradersIds.map(t => [t, null])),
    bld: cfg.buildings ? Array(cfg.buildings.count).fill(1) : [], building: [],
    qDone: Object.fromEntries(tradersIds.map(t => [t, 0])), mainDone: 0, secretDone: 0,
    survey: 0, caravanWeek: 0, collLeft: 0, mastery: 0,
    streak: 0, lastPlay: -2, raids: 0, raidsWeek: 0,
    deaths: 0, extracts: 0, deathLoss: 0, extractGain: 0,
    sink: { supplies: 0, gear: 0, ranks: 0, buildings: 0, repairs: 0, collections: 0, mastery: 0 },
    src: { loot: 0, quests: 0, dailies: 0, weeklies: 0, login: 0 },
  };
  for (const t of tradersIds) P.baseCnt[t] = { ...P.cnt };
  const M = {}; const hit = (k, d) => { if (M[k] === undefined) M[k] = d; };
  const timeline = {}; const mapDays = {};
  let wallDays = 0, deadDays = 0, endlessDays = 0, emaNet = 0, emaXp = 0, emaBoss = 0, prevCoins = P.coins, prevXp = 0;

  const skillPts = () => P.level - 1;
  const gear = () => cfg.gearScore(P.w, P.a);
  const gearValue = () => cfg.weapons[P.w].buy + cfg.armor[P.a].value;
  const sellMult = () => (cfg.quests ? 1 + 0.02 * (P.rank.scrap - 1) : 1) * (P.collLeft > 0 ? 1 + cfg.collections.bonusSell : 1) * (1 + (cfg.mastery ? cfg.mastery.sellBonusEach * Math.min(P.mastery, cfg.mastery.sellBonusCap || Infinity) : 0));
  const buyMult = t => (cfg.quests ? 1 - 0.03 * (P.rank[t] - 1) : 1);
  const addXp = x => {
    if (P.level >= cfg.xp.maxLevel) return;
    P.xp += x;
    while (P.level < cfg.xp.maxLevel && P.xp >= xpFor(cfg, P.level)) { P.xp -= xpFor(cfg, P.level); P.level++; }
    for (const L of [5, 10, 20, 30, 50]) if (P.level >= L) hit("level" + L, day);
  };
  let day = 0, clock = 0;

  function survivalP(mid, boss) {
    const m = cfg.maps[mid];
    const p = cfg.survival[A.skill][mid] + cfg.survivalPerGearStep * (gear() - m.req) + cfg.survivalPerSkillPoint * skillPts() - (boss ? 0.08 : 0);
    return clamp(p, cfg.survivalMin, cfg.survivalMax);
  }
  const rollsFor = mid => Math.min(cfg.maps[mid].rolls, Math.floor((cfg.packs[P.pack].cells - cfg.supplyCells) / cfg.cellsPerRoll));
  const evRoll = mid => { const w = cfg.maps[mid].w, s = w.reduce((a, b) => a + b, 0); return w.reduce((a, x, r) => a + x / s * (pools[r].reduce((p, q) => p + q, 0) / pools[r].length), 0); };
  const supplyCost = mid => cfg.maps[mid].supply * (1 + cfg.supplyTierScale * P.w);
  const repairCost = wear => cfg.deathGear === "durability" ? gearValue() * wear * cfg.durability.repairFactor : 0;

  // Braucht ein Händler-Rang noch einen Boss? Dann geht der Spieler gezielt auf Bossjagd (Map, auf der er den Boss schafft).
  function bossNeeded() {
    for (const t of tradersIds) {
      const r = cfg.traders[t][P.rank[t] - 1];
      if (r && r.req.bosses && P.cnt.bosses - P.baseCnt[t].bosses < r.req.bosses) return true;
    }
    return false;
  }
  const bossPossible = mid => gear() >= cfg.maps[mid].req + 1;
  function pickMap() {
    let best = null, bestV = -Infinity;
    const hunt = bossNeeded() && maps.some(([mid]) => bossPossible(mid));
    for (const [mid, m] of maps) {
      if (hunt && !bossPossible(mid)) continue;
      const p = survivalP(mid, false);
      const loot = rollsFor(mid) * evRoll(mid) * (1 + cfg.lootPerSkillPoint * skillPts()) * sellMult();
      const ev = p * loot - supplyCost(mid) - p * repairCost(cfg.durability.extractWear) - (1 - p) * repairCost(cfg.durability.deathWear);
      const t = p * (m.minutes + cfg.hubMinutes) + (1 - p) * (m.minutes * cfg.deathTimeShare + cfg.hubMinutes);
      const v = (p < cfg.comfortSurvival && mid !== maps[0][0] ? -1e9 : 0) + ev / t;
      if (process.env.DBG) console.log(mid, p.toFixed(2), Math.round(loot), Math.round(ev), t.toFixed(1), v.toFixed(1));
      if (v > bestV) { bestV = v; best = mid; }
    }
    return best;
  }

  function raid(mid) {
    const m = cfg.maps[mid];
    const boss = bossPossible(mid) && R() < (bossNeeded() ? 1 : cfg.boss.attemptChance);
    const p = survivalP(mid, boss);
    const ok = R() < p;
    const sc = supplyCost(mid); P.coins -= sc; P.sink.supplies += sc;
    const kills = Math.round(m.kills * (0.7 + 0.6 * R()) * (ok ? 1 : 0.5));
    let loot = 0; const rolls = Math.round(rollsFor(mid) * (ok ? 1 : 0.6));
    const w = m.w, ws = w.reduce((a, b) => a + b, 0);
    for (let i = 0; i < rolls; i++) {
      let x = R() * ws, r = 0; while (x > w[r]) { x -= w[r]; r++; }
      if (r === 4 && cfg.caravan && R() < cfg.caravan.surveyShare) { if (ok) P.survey++; continue; }
      const pool = pools[r]; loot += pool[Math.floor(R() * pool.length)];
    }
    loot *= (1 + cfg.lootPerSkillPoint * skillPts());
    let bossKill = false;
    if (boss && ok && R() < cfg.boss.killChance[A.skill]) { bossKill = true; loot += m.bossLoot; }
    // Zähler
    P.cnt.kills += kills; P.cnt.raiders += kills * m.raiderShare; P.cnt.bodies += kills * cfg.bodiesPerKill;
    P.cnt.crates += rolls * cfg.cratesPerRoll; P.cnt.grenades += cfg.grenadesPerRaid;
    let xp = kills * cfg.xp.perKill;
    const wear = ok ? cfg.durability.extractWear : cfg.durability.deathWear;
    const rep = repairCost(wear); P.coins -= rep; P.sink.repairs += rep;
    if (ok) {
      const gain = loot * sellMult();
      P.coins += gain; P.src.loot += gain; P.extracts++; P.cnt.extract++; P.cnt.lootValue += loot;
      P.extractGain += gain - sc - rep;
      if (bossKill) { P.cnt.bosses++; emaBoss++; }
      xp += cfg.xp.extractBonus + Math.floor(loot / cfg.xp.lootDivisor);
    } else {
      const kept = cfg.containerProtect ? loot * cfg.containerProtect(P.bld[2] || 1) : 0; // Gebäude 3 = Container
      P.coins += kept * sellMult(); P.src.loot += kept * sellMult();
      P.deaths++; P.deathLoss += (loot - kept) * sellMult() + sc + rep;
      xp += cfg.xp.deathConsolation;
    }
    addXp(xp);
    P.raids++; P.raidsWeek++;
    // Quests
    if (cfg.quests) {
      const q = cfg.quests;
      if (R() < q.perRaid) {
        let done = false;
        for (const t of tradersIds) {
          const ch = q.chapters[t]; let idx = 0, acc = 0;
          while (idx < ch.length && P.qDone[t] >= acc + ch[idx]) { acc += ch[idx]; idx++; }
          if (idx < ch.length && idx < P.rank[t] && !(idx >= (q.indFrom ?? 3) && !cfg.industrial && t !== "quarter")) {
            P.qDone[t]++; P.coins += q.coins[idx]; P.src.quests += q.coins[idx]; addXp(q.xp[idx]); done = true; break;
          }
        }
        if (!done) {
          const acts = [3, 3, 3, 3, 2], gates = [0, 0, 2, 3.5, 3.5]; let avail = 0;
          acts.forEach((n, i) => { if (gear() >= gates[i] && (i < 3 || cfg.industrial)) avail += n; });
          if (P.mainDone < avail) { P.mainDone++; P.coins += q.mainCoins; P.src.quests += q.mainCoins; addXp(q.mainXp); done = true; }
          else if (P.mainDone >= q.main && P.secretDone < q.secret) { P.secretDone++; done = true; }
        }
        if (done) { const c = q.crystalsTotal / totalQuests; P.crystals += c; P.crystalsEarned += c; }
      }
    }
    // Karawane
    if (cfg.caravan && P.raids % cfg.caravan.every === 0 && R() < cfg.caravan.offerChance && P.survey > 0 && P.caravanWeek + cfg.caravan.crystals <= cfg.caravan.weeklyCap) {
      P.survey--; P.caravanWeek += cfg.caravan.crystals; P.crystals += cfg.caravan.crystals; P.crystalsEarned += cfg.caravan.crystals;
    }
    if (cfg.collections && P.collLeft > 0) P.collLeft--;
    hit("map_" + mid, day);
  }

  // ---------- offene Ziele ----------
  function rankReqMet(t) {
    const r = cfg.traders[t][P.rank[t] - 1]; if (!r) return false;
    const b = P.baseCnt[t];
    for (const [k, v] of Object.entries(r.req)) if (P.cnt[k] - b[k] < v) return false;
    const g = cfg.rankLevelGate && cfg.rankLevelGate[t]; if (g && P.level < g[P.rank[t] - 1]) return false;
    return true;
  }
  function goals() {
    const out = [];
    for (const t of tradersIds) { const r = cfg.traders[t][P.rank[t] - 1]; if (r) out.push({ kind: "rank", t, cost: r.coins + (r.hand || 0), ready: rankReqMet(t), r }); }
    const nw = cfg.weapons.filter(x => x.tier > P.w); if (nw.length) out.push({ kind: "weapon", list: nw });
    const na = cfg.armor.filter(x => x.tier > P.a); if (na.length) out.push({ kind: "armor", list: na });
    if (P.pack < cfg.packs.length - 1) out.push({ kind: "pack" });
    if (cfg.buildings) for (let i = 0; i < P.bld.length; i++) if (P.bld[i] < cfg.buildings.levels) out.push({ kind: "bld", i });
    return out;
  }
  const buildingBusy = i => P.building.some(b => b.i === i);
  function spend() {
    const reserve = 2 * supplyCost(pickMap()) + repairCost(cfg.durability.deathWear);
    let bought = true;
    // fertige Bauten
    P.building = P.building.filter(b => { if (b.done <= clock) { P.bld[b.i]++; return false; } return true; });
    while (bought) {
      bought = false;
      const can = c => P.coins - c >= reserve;
      for (const t of tradersIds) {
        const r = cfg.traders[t][P.rank[t] - 1];
        if (r && rankReqMet(t) && can(r.coins + (r.hand || 0))) {
          P.coins -= r.coins + (r.hand || 0); P.sink.ranks += r.coins + (r.hand || 0); P.rank[t]++; P.baseCnt[t] = { ...P.cnt }; bought = true;
        }
      }
      const pk = cfg.packs[P.pack + 1];
      if (pk && P.rank.armor >= pk.rank && can(pk.buy * buyMult("armor"))) { P.coins -= pk.buy * buyMult("armor"); P.sink.gear += pk.buy * buyMult("armor"); P.pack++; bought = true; }
      const ws = cfg.weapons.filter(x => x.tier > P.w && x.rank <= P.rank.weapon && can(x.buy * buyMult("weapon")));
      if (ws.length) { const x = ws[ws.length - 1]; P.coins -= x.buy * buyMult("weapon"); P.sink.gear += x.buy * buyMult("weapon"); P.w = x.tier; P.wear = 0; bought = true; }
      const as = cfg.armor.filter(x => x.tier === P.a + 1 && x.rank <= P.rank.armor && can(x.buy * buyMult("armor")));
      if (as.length) { const x = as[0]; P.coins -= x.buy * buyMult("armor"); P.sink.gear += x.buy * buyMult("armor"); P.a = x.tier; bought = true; }
      if (cfg.buildings && P.building.length < cfg.buildings.builders) {
        const B = cfg.buildings;
        const idx = P.bld.map((l, i) => i).filter(i => !buildingBusy(i) && P.bld[i] < B.levels && P.level >= B.levelGate(P.bld[i] + 1)).sort((x, y) => P.bld[x] - P.bld[y])[0];
        if (idx !== undefined && can(B.cost(P.bld[idx] + 1))) {
          const L = P.bld[idx] + 1; P.coins -= B.cost(L); P.sink.buildings += B.cost(L);
          P.building.push({ i: idx, done: clock + B.timerMin(L) }); bought = true;
        }
      }
    }
    // Sammlungen und Meisterschaft nur mit Überschuss
    if (cfg.collections && P.collLeft === 0 && (M.map_suburbs !== undefined) && P.coins > reserve + cfg.collections.value * 3) {
      P.coins -= cfg.collections.value; P.sink.collections += cfg.collections.value; P.collLeft = cfg.collections.everyRaids;
    }
    if (cfg.mastery) {
      // Endlos-Senke: nur Überschuss, der über dem Mehrfachen des billigsten offenen Ziels liegt
      const open = goalCosts(); const keep = open.length ? cfg.mastery.keepGoals * Math.min(...open) : 0;
      let c; while (P.coins - (c = cfg.mastery.costBase * Math.pow(cfg.mastery.growth, P.mastery)) >= reserve * 3 + keep) { P.coins -= c; P.sink.mastery += c; P.mastery++; P.masteryDay = day; }
    }
  }
  function goalCosts() {
    const c = [];
    for (const g of goals()) {
      if (g.kind === "rank") { if (g.ready) c.push(g.cost); }
      else if (g.kind === "weapon") c.push(g.list[0].buy);
      else if (g.kind === "armor") c.push(g.list[0].buy);
      else if (g.kind === "pack") c.push(cfg.packs[P.pack + 1].buy);
      else if (g.kind === "bld") { const L = P.bld[g.i] + 1; if (P.level >= cfg.buildings.levelGate(L)) c.push(cfg.buildings.cost(L)); }
    }
    return c;
  }
  const questsDoneN = () => Object.values(P.qDone).reduce((a, b) => a + b, 0) + P.mainDone + P.secretDone;
  function finiteDone() {
    const g = goals();
    return g.length === 0 && P.building.length === 0 && (!cfg.quests || questsDoneN() >= totalQuests);
  }

  // Wie viele Tage bis zum nächsten erreichbaren Ziel?
  function etaDays() {
    let best = Infinity;
    const net = Math.max(1, emaNet), xpd = Math.max(1, emaXp);
    for (const g of goals()) {
      let cost, gate = 0;
      if (g.kind === "rank") {
        if (!g.ready) {
          const b = P.baseCnt[g.t]; let blocked = 0;
          for (const [k, v] of Object.entries(g.r.req)) if (P.cnt[k] - b[k] < v) blocked = Math.max(blocked, k === "bosses" ? (emaBoss > 0.02 ? (v - (P.cnt[k] - b[k])) / emaBoss : Infinity) : 1);
          const lg = cfg.rankLevelGate && cfg.rankLevelGate[g.t];
          if (lg && P.level < lg[P.rank[g.t] - 1]) blocked = Math.max(blocked, (cumXp(cfg, lg[P.rank[g.t] - 1]) - cumXp(cfg, P.level) - P.xp) / xpd);
          gate = blocked;
        }
        cost = g.cost;
      } else if (g.kind === "weapon") { const x = g.list.find(x => x.rank <= P.rank.weapon); if (!x) continue; cost = x.buy; }
      else if (g.kind === "armor") { const x = g.list.find(x => x.rank <= P.rank.armor); if (!x) continue; cost = x.buy; }
      else if (g.kind === "pack") { const x = cfg.packs[P.pack + 1]; if (P.rank.armor < x.rank) continue; cost = x.buy; }
      else if (g.kind === "bld") {
        const L = P.bld[g.i] + 1; cost = cfg.buildings.cost(L);
        if (P.level < cfg.buildings.levelGate(L)) gate = (cumXp(cfg, cfg.buildings.levelGate(L)) - cumXp(cfg, P.level) - P.xp) / xpd;
      }
      best = Math.min(best, Math.max(gate, (cost - P.coins) / net, 0));
    }
    if (cfg.quests && questsDoneN() < totalQuests) best = Math.min(best, 1);
    return best;
  }

  // ---------- Tage ----------
  const playP = A.playDaysPerWeek / 7;
  let dayRaids = 0, streakMap = {};
  for (day = 1; day <= cfg.days; day++) {
    clock = day * 1440;
    if ((day - 1) % 7 === 0) { P.caravanWeek = 0; }
    const plays = playP >= 1 || R() < playP;
    dayRaids = 0;
    if (plays) {
      // Tagesbonus [code DailyBonus]
      const cont = P.lastPlay === day - 1;
      let d = cont || !cfg.dailyBonus.resetOnMiss ? P.streak + 1 : 1; if (d > 7) d = 1;
      P.streak = d; P.lastPlay = day;
      P.coins += cfg.dailyBonus.coins(d); P.src.login += cfg.dailyBonus.coins(d);
      P.crystals += cfg.dailyBonus.crystals(d); P.crystalsEarned += cfg.dailyBonus.crystals(d);
      spend();
      let left = A.minutes;
      while (true) {
        const mid = pickMap(); const m = cfg.maps[mid];
        if (left < m.minutes + cfg.hubMinutes) break;
        const before = P.deaths;
        raid(mid); dayRaids++;
        streakMap[mid] = (streakMap[mid] || 0) + 1;
        const used = (P.deaths > before ? m.minutes * cfg.deathTimeShare : m.minutes) + cfg.hubMinutes;
        left -= used; clock += used;
        spend();
      }
      if (cfg.dailies) { const n = Math.min(cfg.dailies.perDay, Math.floor(dayRaids / cfg.dailies.raidsEach)); P.coins += n * cfg.dailies.coins; P.src.dailies += n * cfg.dailies.coins; addXp(n * cfg.dailies.xp); }
      spend();
    }
    if (cfg.weeklies && day % 7 === 0) {
      const n = Math.min(cfg.weeklies.max, Math.floor(P.raidsWeek / cfg.weeklies.raidsPer));
      P.crystals += n * cfg.weeklies.crystals; P.crystalsEarned += n * cfg.weeklies.crystals; P.coins += n * cfg.weeklies.coins; P.src.weeklies += n * cfg.weeklies.coins; addXp(n * (cfg.weeklies.xp || 0));
      P.raidsWeek = 0;
    }
    // Messwerte des Tages
    const net = P.coins - prevCoins, dxp = cumXp(cfg, P.level) + P.xp - prevXp;
    emaNet = emaNet ? emaNet * 0.85 + Math.max(0, net + 0) * 0.15 : Math.max(1, net); emaXp = emaXp ? emaXp * 0.85 + dxp * 0.15 : dxp;
    emaBoss *= 0.97;
    prevCoins = P.coins; prevXp = cumXp(cfg, P.level) + P.xp;
    const done = finiteDone();
    if (done) hit("exhausted", day);
    if (!done && plays) { const e = etaDays(); if (e > cfg.wallDays) wallDays++; }
    if (done && plays) { if (P.masteryDay !== undefined && P.masteryDay > day - 7) endlessDays++; else deadDays++; }
    if (P.w >= 3) hit("weapon3", day); if (P.w >= 5) hit("weapon5", day); if (P.a >= 4) hit("armor4", day);
    if (tradersIds.every(t => !cfg.traders[t][P.rank[t] - 1])) hit("allRanks", day);
    if (cfg.buildings && P.bld.every(l => l >= cfg.buildings.levels)) hit("allBuildings", day);
    if (cfg.quests && questsDoneN() >= totalQuests) hit("allQuests", day);
    if ([1, 3, 7, 14, 30, 60, 90, 120, 150, 180].includes(day)) {
      const favMap = Object.entries(streakMap).sort((a, b) => b[1] - a[1])[0]; streakMap = {};
      timeline[day] = { level: P.level, coins: Math.round(P.coins), crystals: Math.round(P.crystals), w: P.w, a: P.a,
        ranks: tradersIds.reduce((s, t) => s + P.rank[t], 0), bld: P.bld.reduce((a, b) => a + b, 0), quests: questsDoneN(),
        map: favMap ? cfg.maps[favMap[0]].label : "-", net: Math.round(emaNet), mastery: P.mastery };
    }
  }
  return { M, timeline, P, wallDays, deadDays, endlessDays, emaNet, totalQuests };
}

// ---------- Auswertung ----------
function runScenario(cfg) {
  const pools = lootPools(cfg);
  const res = {};
  for (const arch of Object.keys(cfg.archetypes)) {
    const runs = [];
    for (let i = 0; i < cfg.runs; i++) runs.push(simulate(cfg, arch, cfg.seed + i * 7919, pools));
    const mil = {};
    const keys = ["map_suburbs", "map_industrial", "weapon3", "weapon5", "armor4", "allRanks", "allBuildings", "allQuests", "level10", "level20", "level30", "level50", "exhausted"];
    for (const k of keys) { const v = median(runs.map(r => r.M[k] === undefined ? Infinity : r.M[k])); mil[k] = v; }
    const tl = {};
    for (const d of Object.keys(runs[0].timeline)) {
      tl[d] = {};
      for (const f of Object.keys(runs[0].timeline[d])) tl[d][f] = f === "map" ? mode(runs.map(r => r.timeline[d][f])) : median(runs.map(r => r.timeline[d][f]));
    }
    const P = runs.map(r => r.P);
    const raids = median(P.map(p => p.raids));
    const sting = median(P.map(p => (p.deaths ? p.deathLoss / p.deaths : 0) / Math.max(1, p.extracts ? p.extractGain / p.extracts : 1)));
    const lateLossShare = median(P.map(p => (p.deaths ? p.deathLoss / p.deaths : 0) / Math.max(1, p.coins)));
    const sinks = {}; for (const k of Object.keys(P[0].sink)) sinks[k] = Math.round(median(P.map(p => p.sink[k])));
    const srcs = {}; for (const k of Object.keys(P[0].src)) srcs[k] = Math.round(median(P.map(p => p.src[k])));
    res[arch] = {
      label: cfg.archetypes[arch].label, mil, tl, raids,
      deathRate: median(P.map(p => p.deaths / Math.max(1, p.raids))),
      sting, lateLossShare,
      crystalsPerWeek: median(P.map(p => p.crystalsEarned / (cfg.days / 7))),
      coinsEnd: median(P.map(p => p.coins)), netEnd: median(runs.map(r => r.emaNet)),
      wallDays: median(runs.map(r => r.wallDays)), deadDays: median(runs.map(r => r.deadDays)), endlessDays: median(runs.map(r => r.endlessDays)),
      sinks, srcs, totalQuests: runs[0].totalQuests,
    };
  }
  return res;
}
function mode(a) { const c = {}; a.forEach(x => c[x] = (c[x] || 0) + 1); return Object.entries(c).sort((x, y) => y[1] - x[1])[0][0]; }

const fd = v => (v === Infinity || Number.isNaN(v) ? "–" : String(Math.round(v)));
const fk = v => (Math.abs(v) >= 10000 ? (v / 1000).toFixed(0) + "k" : String(Math.round(v)));
function report(name, res, cfg) {
  const L = [];
  L.push(`### Szenario \`${name}\` (${cfg.days} Tage, ${cfg.runs} Läufe je Archetyp, Median)`, "");
  L.push("| Archetyp | Raids | Tod-Quote | Suburbs ab Tag | Industrial ab Tag | Waffe T3 | Waffe T5 | Rüstung T4 | alle Ränge | alle Gebäude | alle Quests | Level 10 | Level 20 | Level 30 | Level 50 | Inhalt durch |");
  L.push("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
  for (const r of Object.values(res)) {
    const m = r.mil;
    L.push(`| ${r.label} | ${fd(r.raids)} | ${Math.round(r.deathRate * 100)} % | ${fd(m.map_suburbs)} | ${fd(m.map_industrial)} | ${fd(m.weapon3)} | ${fd(m.weapon5)} | ${fd(m.armor4)} | ${fd(m.allRanks)} | ${cfg.buildings ? fd(m.allBuildings) : "n/a"} | ${cfg.quests ? fd(m.allQuests) : "n/a"} | ${fd(m.level10)} | ${fd(m.level20)} | ${fd(m.level30)} | ${fd(m.level50)} | ${fd(m.exhausted)} |`);
  }
  L.push("", "| Archetyp | Wand-Tage | Tage ohne Ziel | Tage nur Endlos-Senke | Münzen Tag " + cfg.days + " | Netto/Tag am Ende | Kristalle/Woche | Tod kostet (× Raid-Gewinn) | Tod kostet (% vom Guthaben) |");
  L.push("| --- | --- | --- | --- | --- | --- | --- | --- | --- |");
  for (const r of Object.values(res)) L.push(`| ${r.label} | ${fd(r.wallDays)} | ${fd(r.deadDays)} | ${fd(r.endlessDays)} | ${fk(r.coinsEnd)} | ${fk(r.netEnd)} | ${r.crystalsPerWeek.toFixed(1)} | ${r.sting.toFixed(2)} | ${(r.lateLossShare * 100).toFixed(1)} % |`);
  L.push("", "Senken und Quellen (Summe über alle Tage, Münzen):", "");
  L.push("| Archetyp | Loot | Quests | Aufträge | Login | Vorräte | Ausrüstung | Ränge | Gebäude | Reparatur | Sammlungen | Meisterschaft |");
  L.push("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
  for (const r of Object.values(res)) { const s = r.srcs, k = r.sinks; L.push(`| ${r.label} | ${fk(s.loot)} | ${fk(s.quests)} | ${fk(s.dailies + s.weeklies)} | ${fk(s.login)} | ${fk(k.supplies)} | ${fk(k.gear)} | ${fk(k.ranks)} | ${fk(k.buildings)} | ${fk(k.repairs)} | ${fk(k.collections)} | ${fk(k.mastery)} |`); }
  for (const r of Object.values(res)) {
    L.push("", `**${r.label}**`, "", "| Tag | Level | Münzen | Kristalle | Waffe | Rüstung | Ränge (Summe) | Gebäude (Summe) | Quests | Map | Netto/Tag |", "| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
    for (const [d, t] of Object.entries(r.tl)) L.push(`| ${d} | ${t.level} | ${fk(t.coins)} | ${t.crystals} | T${t.w} | T${t.a} | ${t.ranks} | ${t.bld || "–"} | ${cfg.quests ? t.quests : "–"} | ${t.map} | ${fk(t.net)} |`);
  }
  return L.join("\n");
}

// ---------- CLI ----------
if (require.main === module) {
  const args = process.argv.slice(2);
  let which = "all", md = null, runs = null, days = null; const sets = [];
  for (let i = 0; i < args.length; i++) {
    const a = args[i];
    if (a === "--md") md = args[++i]; else if (a === "--runs") runs = +args[++i]; else if (a === "--days") days = +args[++i];
    else if (a === "--set") { const [p, v] = args[++i].split("="); let val; try { val = JSON.parse(v); } catch { val = v; } sets.push([p, val]); }
    else which = a;
  }
  const names = which === "all" ? Object.keys(scenarios) : [which];
  const out = [];
  for (const n of names) {
    const cfg = buildConfig(n, sets); if (runs) cfg.runs = runs; if (days) cfg.days = days;
    out.push(report(n, runScenario(cfg), cfg));
  }
  const text = out.join("\n\n");
  if (md) { require("fs").writeFileSync(md, text + "\n"); console.log("geschrieben:", md); } else console.log(text);
}

module.exports = { simulate, runScenario, buildConfig, lootPools, xpFor, cumXp };
