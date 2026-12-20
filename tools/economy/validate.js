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
console.log("items", E.items.length, "new", E.items.filter(i => i.status === "neu").length, "barters", E.barters.length, "recipes", E.recipes.length);
console.log(bad ? `FAIL ${bad}` : "OK");
