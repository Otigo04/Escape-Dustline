// The grades of ammunition against armor: strength per round and how long enemies last, before and after.
//   node tools/combat/ammo-table.js [commit to compare with, default a962933e]
// Numbers come from the item, weapon and enemy assets, Ballistics.cs, EnemyArmor.cs and EnemyTiers.cs; the player hits with
// 65 % of his rounds and holds the trigger. The factors that bosses have in their own rules are left out (same on both sides).
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const root = path.resolve(__dirname, '../..'), base = process.argv[2] || 'a962933e', P = 'Assets/_Project/';
const read = (file, old) => old ? execFileSync('git', ['-C', root, 'show', `${base}:${P}${file}`], { encoding: 'utf8' }) : fs.readFileSync(path.join(root, P, file), 'utf8');
const num = (text, key, d) => { const m = text.match(new RegExp(`^ {2}${key}: (-?[\\d.]+)`, 'm')); return m ? +m[1] : d; };
const cs = read('Scripts/Combat/Ballistics.cs'), wear = read('Scripts/Enemies/EnemyArmor.cs'), tiers = read('Scripts/Enemies/EnemyTiers.cs');
const factors = {};
for (const m of cs.matchAll(/case AmmoTier\.(\w+):\s*return armor == ArmorClass\.Heavy \? ([\d.]+)f : armor == ArmorClass\.Light \? ([\d.]+)f/g)) factors[m[1]] = [1, +m[3], +m[2]];
const LIGHT = +wear.match(/LightFrom = (\d+)/)[1], HEAVY = +wear.match(/HeavyFrom = (\d+)/)[1];
const champ = tiers.match(/champion = new Stats\(([\d.]+)f, [\d.]+f, [\d.]+f, [\d.]+f, [\d.]+f, ([\d.]+)f/);
const ITEMS = { pistol: ['PistolAmmo', 'AmmoPistolAp', 'AmmoPistolHp'], rifle: ['RifleAmmo', 'AmmoRifleAp', 'AmmoRifleHp'], energy: ['EnergyCell', 'EnergyCellAp', 'EnergyCellHp'] };
const strength = (type, grade, armor, old) => {
  const d = num(read(`ScriptableObjects/Items/Item_${ITEMS[type][grade]}.asset`, old), 'ammoDamage', 1);
  return old || grade === 0 ? d : d * factors[grade === 1 ? 'ArmorPiercing' : 'HollowPoint'][armor];
};
const enemy = n => { const t = read(`ScriptableObjects/Enemies/Enemy_${n}.asset`); const rank = num(t, 'rank', 0), hp = num(t, 'maxHealth', 40); return { hp, armor: rank === 2 ? 2 : rank === 0 || hp < LIGHT ? 0 : hp < HEAVY ? 1 : 2 }; };
const gun = n => { const t = read(`ScriptableObjects/Weapons/Weapon_${n}.asset`); return { dmg: num(t, 'damage', 10) * num(t, 'pellets', 1), burst: num(t, 'burstCount', 1), gap: num(t, 'fireInterval', 0.5) + (num(t, 'burstCount', 1) - 1) * num(t, 'burstInterval', 0.1), mag: num(t, 'magazineSize', 12), reload: num(t, 'reloadSeconds', 1.5) }; };
const seconds = (hp, g, k) => { const shots = Math.ceil(Math.ceil(hp / (g.dmg * k) - 1e-6) / 0.65); return Math.ceil(shots / g.burst - 1) * g.gap + Math.floor((shots - 1) / g.mag) * g.reload; };
const GRADES = ['plain', 'AP', 'HP'], ARMOR = ['none', 'light', 'heavy'], pad = (s, n) => String(s).padEnd(n);

console.log('Strength per round, 1 = plain (before -> after)');
for (const type of Object.keys(ITEMS)) for (let g = 1; g < 3; g++)
  console.log(pad(type, 8), pad(GRADES[g], 4), ARMOR.map((a, i) => pad(`${a} ${strength(type, g, i, true).toFixed(2)} -> ${strength(type, g, i).toFixed(2)}`, 24)).join(''));

const MAPS = [['valeria', 'ServicePistol', 'pistol', 'Ranged', 'Raider', 'Warlord'], ['suburbs', 'Smg', 'pistol', 'Rifleman', 'Raider', 'Captain'], ['fields', 'BurstCarbine', 'rifle', 'Ranged', 'Stormer', 'Reaper'],
  ['industrial', 'AssaultRifle', 'rifle', 'Electrician', 'Riveter', 'Foreman'], ['depot', 'AssaultRifle', 'rifle', 'Rifleman', 'Stormer', 'Switchman'], ['quarry', 'BattleRifle', 'rifle', 'Rifleman', 'Raider', 'Powderman'],
  ['harbor', 'BattleRifle', 'rifle', 'Marksman', 'Stormer', 'Dschungelmungel'], ['oldtown', 'HarvesterLmg', 'rifle', 'Marksman', 'Raider', 'Bullnuss'], ['forest', 'HarvesterLmg', 'rifle', 'Marksman', 'Raider', 'Poacher'],
  ['checkpoint', 'HarvesterLmg', 'rifle', 'Marksman', 'Raider', 'Paulingo']];
console.log(`\nSeconds to kill: plain / AP / HP (before | after). elite = the armored type as a champion`);
for (const [map, w, type, soft, hard, boss] of MAPS) {
  const g = gun(w), h = enemy(hard);
  const targets = [[soft, enemy(soft)], [hard, h], [`elite ${hard}`, { hp: h.hp * champ[1] / champ[2], armor: 2 }], [boss, enemy(boss)]];
  for (const [name, t] of targets) {
    const row = old => GRADES.map((_, i) => seconds(t.hp, g, strength(type, i, t.armor, old)).toFixed(1).padStart(6)).join('');
    console.log(pad(name === soft ? map : '', 11), pad(name === soft ? w : '', 14), pad(`${name} (${ARMOR[t.armor]})`, 26), row(true), ' |', row(false));
  }
}
