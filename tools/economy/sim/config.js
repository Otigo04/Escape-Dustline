// Konfiguration der Progressions-Simulation. Hier drehen, dann `node tools/economy/sim/sim.js` neu laufen lassen.
// Quelle je Wert: [code] = aus Assets/Scripts gelesen, [spec] = aus docs/, [geschätzt] = Annahme von Claude (Balancing offen).
// Szenarien: "ist" (Stand Code heute), "plan" (Spec W3-W7 + Questline wie geplant), "fix" (plan + Empfehlungen aus docs/analyse-progression.md).

const base = {
  days: 180,
  runs: 200, // Monte-Carlo-Läufe je Archetyp, Ausgabe = Median
  seed: 1337,

  // ---------- Spieler-Archetypen [geschätzt] ----------
  archetypes: {
    casual:     { label: "Gelegenheit (20 min/Tag, ungeübt)", minutes: 20,  playDaysPerWeek: 5, skill: "low" },
    regular:    { label: "Regelmäßig (60 min/Tag, mittel)",   minutes: 60,  playDaysPerWeek: 6, skill: "mid" },
    regularLow: { label: "Regelmäßig ungeübt (60 min/Tag)",   minutes: 60,  playDaysPerWeek: 6, skill: "low" },
    hardcore:   { label: "Hardcore (180 min/Tag, geübt)",     minutes: 180, playDaysPerWeek: 7, skill: "high" },
  },

  // ---------- Raids ----------
  // Raid-Dauer [spec GDD: 3-4 / 5-6 / 7-8 min], Hub-Zeit zwischen Raids (Verkaufen, Packen) [geschätzt]
  maps: {
    valeria:    { label: "Valeria",    minutes: 3.5, req: 0,   rolls: 6,  kills: 5,  raiderShare: 0.4, supply: 30,  w: [55, 27, 12, 5, 1], bossLoot: 400 },
    suburbs:    { label: "Suburbs",    minutes: 5.5, req: 2,   rolls: 9,  kills: 9,  raiderShare: 0.8, supply: 70,  w: [45, 27, 16, 8, 4], bossLoot: 900 },
    industrial: { label: "Industrial", minutes: 7.5, req: 3.5, rolls: 13, kills: 13, raiderShare: 0.9, supply: 150, w: [34, 26, 20, 13, 7], bossLoot: 1800 },
  },
  // w = Seltenheitsgewichte je Wurf [spec 13]; rolls = Item-Würfe, die ein Spieler pro Raid einsammeln würde [geschätzt, so gewählt,
  // dass der Mittelwert in der Spec-Zielspanne 120-250 / 300-650 / 700-1500 liegt]; supply = Munition+Medizin je Raid [geschätzt]
  hubMinutes: 2.5,               // [geschätzt]
  deathTimeShare: 0.6,           // Tod nach 60 % der Raid-Zeit [geschätzt]
  cellsPerRoll: 1.6,             // mittlere Zellen je Fund [geschätzt]
  supplyCells: 4,                // Munition/Medizin im Rucksack [geschätzt]
  supplyTierScale: 0.25,         // Munition wird pro Waffenstufe 25 % teurer (AP/HP) [geschätzt]
  lootCats: ["Barter", "Valuable", "Consumable", "Material", "Throwable", "Mod", "Key"], // was in Containern liegt [spec 13 + Katalog]
  lootValueCap: 1.0,             // Anteil des Fundwerts, der verkauft wird (Rest = Rohstoffe, gleich viel wert) [geschätzt]

  // Extraktions-Chance bei Ausrüstung = Map-Anforderung [geschätzt]
  survival: {
    high: { valeria: 0.90, suburbs: 0.80, industrial: 0.70 },
    mid:  { valeria: 0.80, suburbs: 0.68, industrial: 0.55 },
    low:  { valeria: 0.68, suburbs: 0.52, industrial: 0.38 },
  },
  survivalPerGearStep: 0.05,     // je Ausrüstungsstufe über der Map-Anforderung [geschätzt]
  survivalPerSkillPoint: 0.0025, // je Skillpunkt (Skill-Baum gebaut, T9: +20 HP, Heilung, Ausweichen, Extraktion; obere Schätzung) [geschätzt]
  lootPerSkillPoint: 0.004,      // je Skillpunkt; gebaut ist weniger (Lucky find max. 20 % Chance auf +1 Item, Hidden pocket +5 Safe-Zellen): obere Grenze [geschätzt]
  survivalMin: 0.15, survivalMax: 0.95,
  comfortSurvival: 0.6,          // schwerere Map nur, wenn die Extraktions-Chance mindestens so hoch ist (Spieler meiden Frust) [geschätzt]

  // Boss [geschätzt]: Versuch, wenn Ausrüstung >= Anforderung+1; Erfolg nur bei Extraktion
  boss: { attemptChance: 0.3, killChance: { high: 0.65, mid: 0.5, low: 0.3 } },

  // ---------- XP [code: PlayerProfile.XpForLevel, RaidRewards] ----------
  xp: {
    maxLevel: 50,
    curve: { a: 600, b: 500, c: 200 },   // XpForLevel(L) = a + b*s + c*s², s = L-1; Stand vor T1 (Code nutzt seit T1 die fix-Kurve)
    perKill: 5, extractBonus: 15, deathConsolation: 3, lootDivisor: 30, // Stand der Analyse; Code seit MVP-Check P0-3: 12 / 50 / 15 (--set xp.perKill=12 ...)
  },

  // ---------- Ausrüstung [code: Item-Assets buyPrice, TraderContentBuilder Ränge] ----------
  // Stufe = beste Waffe, die der Spieler kauft; rank = Weapon-Dealer-Rang, ab dem sie im Sortiment ist
  weapons: [
    { tier: 0, id: "scrap_pistol",  buy: 0,    rank: 1 },
    { tier: 1, id: "dust_revolver", buy: 380,  rank: 1 },
    { tier: 2, id: "rattler_smg",   buy: 750,  rank: 2 },
    { tier: 3, id: "hunting_rifle", buy: 1800, rank: 3 },
    { tier: 4, id: "dustline_ar",   buy: 4500, rank: 4 },
    { tier: 5, id: "rail_gun",      buy: 9000, rank: 5 },
  ],
  // Rüstungssätze (Zusatzkosten je Stufe), rank = Armor-Dealer-Rang
  armor: [
    { tier: 0, buy: 0,    rank: 1, value: 0 },
    { tier: 1, buy: 300,  rank: 1, value: 300 },  // Work Helmet + Scrap Vest + Trail Boots
    { tier: 2, buy: 600,  rank: 2, value: 700 },  // Raider Helmet + Dust Runner Boots
    { tier: 3, buy: 1120, rank: 3, value: 1440 }, // Riot Helmet + Plate Carrier
    { tier: 4, buy: 3200, rank: 4, value: 3840 }, // Warlord Plate + Heavy Boots
  ],
  // Rucksäcke: Zellen [code: carrySize], Preis [code], rank = Armor-Dealer-Rang
  packs: [
    { cells: 15, buy: 0,   rank: 1 }, // Taschen 5x3
    { cells: 20, buy: 80,  rank: 1 }, // Small Pack 5x4
    { cells: 30, buy: 200, rank: 2 }, // Scout Pack 6x5
    { cells: 42, buy: 440, rank: 3 }, // Hauler Pack 6x7
  ],
  gearScore: (w, a) => (w + a * 1.25) / 2, // Waffe und Rüstung zählen etwa gleich [geschätzt]

  // ---------- Händler-Ränge [code: TraderContentBuilder] ----------
  // req zählt ab dem letzten Rang; hand = Abgabewert in Münzen (Rohstoffe, Gold Ring)
  traders: {
    weapon: [
      { coins: 400,  req: { kills: 10, extract: 2 } },
      { coins: 1200, req: { raiders: 6, grenades: 3 }, hand: 50 },
      { coins: 3000, req: { bosses: 1, extract: 4 }, hand: 100 },
      { coins: 8000, req: { bosses: 2, raiders: 15, lootValue: 6000 }, hand: 240 },
    ],
    armor: [
      { coins: 350,  req: { extract: 3, crates: 10 }, hand: 40 },
      { coins: 1100, req: { raiders: 5, bodies: 8 }, hand: 60 },
      { coins: 3500, req: { bosses: 1, extract: 5 }, hand: 130 },
    ],
    quarter: [
      { coins: 250,  req: { extract: 2, crates: 8 }, hand: 20 },
      { coins: 700,  req: { bodies: 6, kills: 12 }, hand: 75 },
      { coins: 1500, req: { extract: 5, grenades: 5, lootValue: 2000 } },
    ],
    scrap: [
      { coins: 150,  req: { crates: 15, extract: 2 } },
      { coins: 500,  req: { bodies: 10, extract: 3 }, hand: 40 },
      { coins: 1500, req: { lootValue: 3000, kills: 15 }, hand: 260 },
    ],
  },
  rankLevelGate: null,      // z. B. { weapon: [3, 7, 12, 18] } = Spieler-Level für Rang 2..5
  grenadesPerRaid: 0.4,     // [geschätzt]
  bodiesPerKill: 0.6, cratesPerRoll: 0.7,

  // ---------- Gebäude ----------
  // Ist: nur Platzieren (60-120 Münzen, einmalig) [code: Building_*.asset], keine Upgrades (B5 nicht gebaut)
  placeCost: 0,             // Startgebäude stehen schon; Händlerstände zusammen ~560 [code], hier vernachlässigt
  buildings: null,          // { count, levels, cost(L), timerMin(L), levelGate(L) } oder null
  containerProtect: null,   // Anteil des Raid-Loots, der beim Tod im sicheren Container bleibt (je Gebäude-Level) oder null

  // ---------- Verlust beim Tod ----------
  // keep = getragene Ausrüstung bleibt [code: RaidManager], durability = Verschleiß + Reparatur, lose = weg
  deathGear: "keep",
  durability: { extractWear: 0.03, deathWear: 0.3, repairFactor: 0.5 },

  // ---------- Quests [spec questline-masterplan 14.1/14.2] ----------
  quests: null,             // null = nur Rang-Quests (Ist)
  dailies: null,
  weeklies: null,

  // ---------- Kristalle ----------
  startCrystals: 20,        // [spec base-plan]
  tutorialCrystals: 30,     // [code: RaidManager.TutorialCrystals]
  dailyBonus: { coins: d => 50 + 25 * (d - 1), crystals: d => (d === 7 ? 5 : 0), resetOnMiss: true }, // [code: DailyBonus] Stand vor T6 (Code wie fix seit T6)
  caravan: null,            // { every, offerChance, crystals, weeklyCap, surveyDrop }
  startCoins: 200,          // [spec base-plan]

  // ---------- Wiederkehrende Senken ----------
  collections: null,        // { everyRaids, value, bonusSell, minMap }
  mastery: null,            // Endlos-Senke nach Max-Level (fix)

  // ---------- Erkennung ----------
  wallDays: 7,              // nächstes Ziel kostet mehr als 7 Tage Netto-Einkommen = harte Wand
  deadZoneDays: 3,          // so viele Tage am Stück ohne erreichbares Ziel = tote Zone
};

// ---------- Plan: Spec W3-W7 + Questline wie geschrieben ----------
const plan = {
  industrial: true,
  buildings: { // 4 GDD-Gebäude + Workbench, Level 1-5 [spec base-plan: Timer 1m/5m/30m/2h/8h; Kosten geschätzt, im Plan nicht festgelegt]
    count: 5, levels: 5, builders: 2,
    cost: L => [0, 0, 400, 1200, 3000, 7000][L],
    timerMin: L => [0, 0, 1, 5, 30, 120, 480][L],
    levelGate: () => 1,
  },
  containerProtect: L => 0.15 + 0.07 * (L - 1), // [geschätzt] GDD: Container 4 Plätze, upgradebar
  quests: { // [spec questline 14.1/14.2]
    chapters: { quarter: [4, 5, 5, 4], weapon: [4, 4, 4, 4, 4], armor: [4, 4, 4, 5], scrap: [4, 5, 4, 5] },
    main: 14, secret: 3,
    coins: [62, 160, 245, 510, 1200], mainCoins: 575,
    xp: [275, 650, 1450, 3000, 3000], mainXp: 2000,
    crystalsTotal: 110,
    perRaid: 0.3, // abgeschlossene Quests je Raid, solange welche offen sind [geschätzt]
  },
  dailies: { perDay: 4, raidsEach: 1.2, coins: 130, xp: 150 },          // [spec 11.1, Werte gemittelt]
  weeklies: { max: 4, raidsPer: 8, crystals: 2, coins: 425 },          // [spec 11.2]
  caravan: { every: 4, offerChance: 4 / 7, crystals: 20, weeklyCap: 40, surveyShare: 0.4 / 3 }, // [spec 11]
  collections: { everyRaids: 10, value: 1100, bonusSell: 0.05, minMap: "suburbs" },             // [spec 12, Old World ~1120]
};

// ---------- Fix: Empfehlungen (siehe docs/analyse-progression.md, Abschnitt 6) ----------
const fix = {
  ...plan,
  xp: { ...base.xp, curve: { a: 350, b: 160, c: 18 } },               // F1 flachere Kurve (Level 50 = 890k statt 8,2 Mio. XP)
  rankLevelGate: { weapon: [5, 12, 20, 30], armor: [5, 13, 22], quarter: [2, 6, 12], scrap: [2, 5, 10] }, // F2 Level-Tore
  deathGear: "durability",                                              // F3 Verschleiß + Reparatur
  durability: { extractWear: 0.01, deathWear: 0.25, repairFactor: 0.2 }, // Tod = 5 % vom Kaufwert der getragenen Ausrüstung
  buildings: {                                                          // F4: 10 Level, Level-Tore, echte Timer [code: BaseBuilding/BuildingLevels.cs, T4]
    // Code: 4 Gebäude (Storage, Weapon Forge, Armor Forge, Locker); die Workbench (W3) kommt dazu, deshalb hier 5
    count: 5, levels: 10, builders: 2,
    // Münzen plus Rohstoffe: 6 % Metall (5 c) + 4 % Elektronik (12 c) vom Münzpreis, gerundet wie im Code
    cost: L => { const c = Math.round(500 * Math.pow(1.75, L - 2)); return c + Math.max(1, Math.round(c * 0.06 / 5)) * 5 + Math.max(1, Math.round(c * 0.04 / 12)) * 12; },
    timerMin: L => [0, 0, 5, 30, 120, 240, 480, 720, 960, 1200, 1440][L],
    levelGate: L => [0, 0, 2, 4, 7, 10, 14, 19, 25, 31, 38][L],
  },
  dailyBonus: { coins: d => 50 + 25 * (d - 1), crystals: d => (d === 7 ? 10 : 0), resetOnMiss: false }, // F6
  caravan: { ...plan.caravan, weeklyCap: 20 },                         // F7, von Orhan bestätigt (Spec 11 jetzt 20)
  dailies: { ...plan.dailies, xp: 400 },                                // F9 Aufträge tragen das Spätspiel (XP M)
  weeklies: { ...plan.weeklies, xp: 2000 },                             // F9 (XP XL)
  mastery: { costBase: 1500, growth: 1.12, sellBonusEach: 0.003, sellBonusCap: 50, keepGoals: 3 }, // F8 Endlos-Senke (Ansehen) [code: Profile/Renown.cs, T8; Verkaufsbonus bis Stufe 50]
};

module.exports = { base, scenarios: { ist: {}, plan, fix } };
