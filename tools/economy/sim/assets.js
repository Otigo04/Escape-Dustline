// Liest die echten Zahlen aus den Unity-Assets (YAML) und dem Code: Items, Waffen, Kisten, Leichen, Loot-Tabellen, Rezepte,
// Gegner und welche Kisten in welcher Karten-Szene stehen. Kein Unity nötig. Mit { rev } kommen die Dateien aus einem Git-Stand.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const REPO = path.resolve(__dirname, '../../..');
const SO = 'Assets/_Project/ScriptableObjects';

function source(rev) {
  if (!rev) {
    return {
      list: dir => fs.readdirSync(path.join(REPO, dir)).map(f => `${dir}/${f}`),
      read: files => files.map(f => fs.readFileSync(path.join(REPO, f), 'utf8').replace(/\r\n/g, '\n')),
    };
  }
  const git = (args, input) => execFileSync('git', args, { cwd: REPO, input, maxBuffer: 1 << 30 });
  return {
    list: dir => git(['ls-tree', '--name-only', rev, dir + '/']).toString().trim().split('\n'),
    // ein git-Prozess für alle Dateien
    read: files => {
      const out = git(['cat-file', '--batch'], files.map(f => `${rev}:${f}`).join('\n') + '\n');
      const texts = [];
      let at = 0;
      for (const f of files) {
        const end = out.indexOf(10, at);
        const head = out.toString('utf8', at, end).split(' ');
        if (head[1] !== 'blob') throw new Error(`${f} fehlt in ${rev}`);
        const size = +head[2];
        texts.push(out.toString('utf8', end + 1, end + 1 + size));
        at = end + 1 + size + 1;
      }
      return texts;
    },
  };
}

// Loot Control (Dustline > Loot Control, Resources/LootControl.asset), gerechnet wie LootOdds in Economy/LootControl.cs.
const NO_ODDS = { more: 0, fill: 1, luck: 1, rarity: [1, 1, 1, 1, 1, 1] };
function lootControl(text, containerGuid) {
  if (!text) return { odds: () => NO_ODDS, xp: 0 };
  const knobs = block => {
    const v = k => { const m = block.match(new RegExp(`^\\s+${k}: ([\\d.e-]+)\\s*$`, 'm')); if (!m) throw new Error(`Loot Control: ${k} fehlt`); return +m[1]; };
    return { more: v('more'), fill: v('fill'), luck: v('luck'), rarity: ['common', 'uncommon', 'rare', 'epic', 'legendary', 'unique'].map(v) };
  };
  const groups = {}, kinds = new Map();
  for (const g of ['crates', 'locked', 'events', 'bodies', 'home', 'bosses']) groups[g] = knobs(text.match(new RegExp(`^  ${g}:\\n((?:    .*\\n)+)`, 'm'))[1]);
  for (const m of text.matchAll(/^  - container: \{fileID: \d+, guid: (\w+), type: 2\}\n    tuning:\n((?:      .*(?:\n|$))+)/gm)) kinds.set(containerGuid[m[1]], knobs(m[2]));
  const odds = (group, box) => {
    const a = groups[group], b = kinds.get(box) || NO_ODDS;
    return { more: Math.max(0, a.more + b.more), fill: a.fill * b.fill, luck: a.luck * b.luck, rarity: a.rarity.map((x, i) => x * b.rarity[i]) };
  };
  return { odds, xp: num(text, 'extraXpPercent') };
}

const num = (t, k, d = 0) => { const m = t.match(new RegExp(`^\\s*(?:- )?${k}: (-?[\\d.e-]+)\\s*$`, 'm')); return m ? +m[1] : d; };
const str = (t, k) => { const m = t.match(new RegExp(`^\\s*${k}: ?(.*)$`, 'm')); return m ? m[1].trim() : ''; };
const ref = (t, k) => { const m = t.match(new RegExp(`^\\s*(?:- )?${k}: \\{fileID: -?\\d+, guid: (\\w+)`, 'm')); return m ? m[1] : null; };

// Die Einträge unter "key:" (Loot-Einträge, Zutaten).
function entries(text, key) {
  const m = text.match(new RegExp(`^  ${key}:\\n((?:  - .*\\n(?:    .*\\n)*)*)`, 'm'));
  if (!m) return [];
  return m[1].split(/^  - /m).slice(1).map(e => ({
    item: (e.match(/item: \{fileID: -?\d+, guid: (\w+)/) || [])[1],
    weight: num(e, 'weight', 1), min: num(e, 'minCount', 1), max: num(e, 'maxCount', 1), count: num(e, 'count', 1),
  })).filter(e => e.item);
}

function load(rev) {
  const src = source(rev);
  const folder = dir => {
    const files = src.list(`${SO}/${dir}`);
    const assets = files.filter(f => f.endsWith('.asset') && files.includes(f + '.meta'));
    const texts = src.read(assets), metas = src.read(assets.map(f => f + '.meta'));
    return assets.map((f, i) => ({ name: path.basename(f, '.asset'), guid: str(metas[i], 'guid'), text: texts[i] + '\n' }));
  };

  const weapons = {};
  for (const a of folder('Weapons'))
    weapons[a.guid] = {
      name: a.name, damage: num(a.text, 'damage'), interval: num(a.text, 'fireInterval', 1), pellets: num(a.text, 'pellets', 1),
      burst: num(a.text, 'burstCount', 1), burstInterval: num(a.text, 'burstInterval'), mag: num(a.text, 'magazineSize'),
      reload: num(a.text, 'reloadSeconds'), spread: num(a.text, 'spreadDegrees'), range: num(a.text, 'range'), ammo: num(a.text, 'ammoType'),
    };

  const byGuid = {}, items = {};
  for (const a of folder('Items')) {
    const item = {
      id: str(a.text, 'id') || a.name, name: str(a.text, 'displayName'), category: num(a.text, 'category'), rarity: num(a.text, 'rarity'),
      sell: num(a.text, 'sellValue'), buy: num(a.text, 'buyPrice'), slot: num(a.text, 'equipSlot'), stack: num(a.text, 'maxStack', 1),
      armor: num(a.text, 'damageReduction'), weapon: weapons[ref(a.text, 'weapon')] || null, asset: a.name,
    };
    const size = a.text.match(/^  size: \{x: (\d+), y: (\d+)\}/m), carry = a.text.match(/^  carrySize: \{x: (\d+), y: (\d+)\}/m);
    item.cells = size ? size[1] * size[2] : 1;
    item.carry = carry ? carry[1] * carry[2] : 0;
    byGuid[a.guid] = items[item.id] = item;
  }

  const tables = {}, tableName = {};
  const readTable = a => {
    tables[a.guid] = { name: a.name, min: num(a.text, 'minRolls', 1), max: num(a.text, 'maxRolls', 1),
      entries: entries(a.text, 'entries').map(e => ({ ...e, item: byGuid[e.item] })).filter(e => e.item && e.weight > 0) };
    tableName[a.name] = tables[a.guid];
  };
  const boxes = folder('Containers');
  folder('LootTables').forEach(readTable);
  boxes.filter(a => a.name.startsWith('Loot_')).forEach(readTable);
  const containers = {}, containerGuid = {};
  for (const a of boxes.filter(a => a.name.startsWith('Container_'))) {
    const c = {
      name: a.name.slice(10), table: tables[ref(a.text, 'table')], min: num(a.text, 'minItems'), max: num(a.text, 'maxItems'),
      guaranteed: entries(a.text, 'guaranteed').map(e => ({ ...e, item: byGuid[e.item] })).filter(e => e.item),
      bonus: tables[ref(a.text, 'bonusTable')], bonusMin: num(a.text, 'bonusMin'), bonusMax: num(a.text, 'bonusMax'),
      trophy: byGuid[ref(a.text, 'trophy')],
    };
    containers[c.name] = containerGuid[a.guid] = c;
  }

  const recipes = folder('Crafting').map(a => ({
    name: a.name, out: byGuid[ref(a.text, 'output')], count: num(a.text, 'outputCount', 1), coins: num(a.text, 'coinCost'),
    seconds: num(a.text, 'seconds'), parts: entries(a.text, 'ingredients').map(e => ({ item: byGuid[e.item], count: e.count })),
  })).filter(r => r.out);

  const enemies = {};
  for (const a of folder('Enemies'))
    enemies[a.name] = { name: a.name, rank: num(a.text, 'rank'), health: num(a.text, 'maxHealth'), corpse: containerGuid[ref(a.text, 'corpse')] };

  const stocks = {};
  for (const a of folder('Trading')) stocks[a.name] = a.text;

  // Die Kisten einer Karten-Szene: Definition und Bonus-Tabelle des Platzes.
  const scene = file => {
    const [text] = src.read([`Assets/_Project/Scenes/${file}.unity`]);
    const list = [];
    for (const m of text.matchAll(/^  definition: \{fileID: 11400000, guid: (\w+), type: 2\}\n(?:  bonusTable: \{fileID: \d+(?:, guid: (\w+), type: 2)?\}\n  bonusMin: (\d+)\n  bonusMax: (\d+))/gm))
      if (containerGuid[m[1]]) list.push({ box: containerGuid[m[1]], bonus: tables[m[2]], min: +m[3], max: +m[4] });
    return { list, text };
  };
  const code = file => src.read([`Assets/_Project/Scripts/${file}`])[0];
  const file = name => src.read([name])[0];
  let panel = null;
  try { panel = file('Assets/_Project/Resources/LootControl.asset') + '\n'; } catch { /* Stand vor Loot Control */ }
  const control = lootControl(panel, containerGuid);
  const has = name => { try { file(name); return true; } catch { return false; } };
  return { control, has, file, items, byGuid, weapons, tables: tableName, tablesByGuid: tables, containers, containerGuid, recipes, enemies, stocks, scene, code, SO };
}

module.exports = { load, REPO, lootControl };
