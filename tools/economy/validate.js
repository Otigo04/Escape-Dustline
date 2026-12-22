global.ECON = require("./data.js"); require("./data2.js"); const E = global.ECON;
const C = require("./checks.js")(E);
let bad = 0;
const ids = new Set();
for (const i of E.items) { if (ids.has(i.id)) { console.log("DUP", i.id); bad++; } ids.add(i.id); }
const ref = (id, where) => { if (!C.byId[id] && !["crystals", "top_duster"].includes(id)) { console.log("MISSING", id, where); bad++; } };
E.recipes.forEach(r => { ref(r.out, "recipe"); r.in.forEach(([id]) => ref(id, "recipe " + r.out)); });
E.barters.forEach(b => { ref(b.out, "barter"); b.pay.forEach(([id]) => ref(id, "barter " + b.out)); });
E.dismantle.forEach(d => { ref(d.item, "dis"); d.out.forEach(([id]) => ref(id, "dis " + d.item)); });
E.collections.forEach(c => c.need.forEach(id => ref(id, "coll " + c.id)));

console.log("--- barter");
for (const b of E.barters) { const x = C.barter(b); if (!x.ok) { console.log(b.st, b.t, b.out, x.note); if (b.st !== "ersetzt") bad++; } }
console.log("--- recipes");
for (const r of E.recipes) { const x = C.recipe(r); if (!x.ok) { console.log(r.out, x.note); bad++; } }
console.log("--- dismantle");
for (const d of E.dismantle) { const x = C.dismantle(d); console.log(d.item, x.pct + "%", x.note); if (!x.ok) bad++; }
console.log("--- markup");
for (const i of E.items) { const x = C.markup(i); if (!x.ok) { console.log(i.id, x.ratio && x.ratio.toFixed(2), x.worst && x.worst.toFixed(2)); bad++; } }
console.log("--- rarity order");
C.rarityOrder().forEach(l => { console.log(l); bad++; });
console.log("--- gear and supplies");
const sold = new Set(E.shelves.flatMap(([, , ids]) => ids));
const looted = new Set(Object.values(E.wearLoot).flatMap(t => Object.keys(t)));
const say = (id, what) => { console.log(id, what); bad++; };
for (const id of Object.keys(E.wear).concat(Object.keys(E.supplies))) {
  const i = C.byId[id];
  if (!i || i.status !== "neu" || !i.d) { say(id, "no new item with a text"); continue; }
  if (sold.has(id) !== i.buy > 0) say(id, "on a shelf without a price, or a price without a shelf");
  if (!looted.has(id)) say(id, "in no loot table");
}
for (const id of [...sold, ...looted]) if (!E.wear[id] && !E.supplies[id]) say(id, "neither gear nor supply");
for (const id of Object.keys(E.wearMods)) if (!C.byId[id] || C.byId[id].status === "neu") say(id, "is not older gear");
console.log("items", E.items.length, "new", E.items.filter(i => i.status === "neu").length, "barters", E.barters.length, "recipes", E.recipes.length);
console.log(bad ? `FAIL ${bad}` : "OK");
