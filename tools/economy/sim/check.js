// Prüft die Regeln aus EconomyTests ohne Unity an den echten Assets: node tools/economy/sim/check.js
const { load } = require('./assets.js');
const d = load(), problems = [], items = Object.values(d.items);
const worth = parts => parts.reduce((s, p) => s + p.item.sell * p.count, 0);

for (const [, id, sell, buy] of d.code('Economy/PriceRules.cs').matchAll(/\["(\w+)"\] = \((\d+), (\d+)\)/g))
  if (!d.items[id] || d.items[id].sell !== +sell || d.items[id].buy !== +buy) problems.push(`Baseline ${id} ${sell}/${buy}, Asset ${d.items[id] && d.items[id].sell}/${d.items[id] && d.items[id].buy}`);
const num = (name, t = d.code('Economy/PriceRules.cs')) => +t.match(new RegExp(`${name} = ([\\d.]+)`))[1];
const sellMax = (1 + num('MaxRankSellBonus')) * (1 + num('PreferenceBonus')) * (1 + num('DailyDemandBonus')) * (1 + num('CollectionSellBonus'));
for (const i of items)
  if (i.buy > 0 && i.sell > 0 && (i.buy < i.sell * num('MinBuyToSell') || i.buy * (1 - num('MaxRankBuyDiscount')) < i.sell * sellMax)) problems.push(`Aufschlag ${i.id} ${i.sell}/${i.buy}`);
for (const r of d.recipes) {
  if (r.out.sell * r.count > worth(r.parts) + r.coins) problems.push(`Rezept druckt Geld: ${r.name}`);
  const cost = r.coins + r.parts.reduce((s, p) => s + Math.max(p.item.buy, p.item.sell) * p.count, 0);
  if (r.out.slot && r.out.rarity >= 2 && r.out.buy && cost > r.out.buy * 0.8) problems.push(`Rezept lohnt nicht: ${r.name} ${cost} von ${r.out.buy}`);
}
for (const cat of new Set(items.map(i => i.category))) {
  let last = 0;
  for (let r = 0; r < 6; r++) {
    const v = items.filter(i => i.category === cat && i.rarity === r && i.sell > 1).map(i => i.sell).sort((a, b) => a - b);
    if (!v.length) continue;
    const m = v[(v.length - 1) >> 1];
    if (m <= last) problems.push(`Seltenheit Kategorie ${cat}: Stufe ${r} Median ${m} <= ${last}`);
    last = m;
  }
}
const band = (where, out, count, pay, coins) => {
  const goods = worth(pay) + coins, floor = Math.ceil(out.sell * count * 11 / 10 - 1e-9), top = out.buy ? Math.floor(out.buy * count * 7 / 10) : Infinity;
  if (goods < floor || goods > top) problems.push(`Tausch ${where}: ${count}x ${out.id} ${goods} erlaubt ${floor}..${top}`);
};
let deals = 0;
for (const [name, text] of Object.entries(d.stocks))
  for (const m of text.matchAll(/^( *)- item: \{fileID: 11400000, guid: (\w+), type: 2\}\n\1  count: (\d+)\n((?:\1  .*\n)+)/gm)) {
    const pay = [...m[4].matchAll(/item: \{fileID: 11400000, guid: (\w+), type: 2\}\n\s*count: (\d+)/g)].map(x => ({ item: d.byGuid[x[1]], count: +x[2] }));
    if (pay.length) { deals++; band(name, d.byGuid[m[2]], +m[3], pay, +(m[4].match(/^\s*coins: (\d+)/m) || [0, 0])[1]); }
  }
const eco = d.code('Economy/EconomyContent.cs'), goods = new Set([...eco.slice(eco.indexOf('Item[] Items'), eco.indexOf('Gear =')).matchAll(/new Item\("(\w+)"/g)].map(m => m[1]));
for (const [, t, p] of eco.matchAll(/new Share\("(\w+)", (\d+)/g)) {
  const e = d.tables[t].entries, s = e.filter(x => goods.has(x.item.id)).reduce((n, x) => n + x.weight, 0) / e.reduce((n, x) => n + x.weight, 0);
  if (Math.abs(s - p / 100) > 0.0099) problems.push(`Warenanteil ${t} ${s.toFixed(3)} statt ${p} %`);
}
console.log(`${items.length} Items, ${d.recipes.length} Rezepte, ${deals} Tauschgeschäfte geprüft`);
console.log(problems.length ? problems.join('\n') : 'alles in Ordnung');
process.exitCode = problems.length ? 1 : 0;
