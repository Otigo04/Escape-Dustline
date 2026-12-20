// Economy invariants. Shared by the node validator and the artifact.
function makeChecks(E) {
  const byId = Object.fromEntries(E.items.map(i => [i.id, i]));
  const val = (list) => list.reduce((s, [id, n]) => s + (byId[id] ? byId[id].sell * n : 0), 0);

  // Barter: goods must be worth at least 1.1x what the output sells for (else: barter, sell, profit),
  // and at most 0.7x the coin price (else nobody barters).
  function barter(b) {
    const it = byId[b.out];
    const goods = val(b.pay);
    if (!it) return { goods, floor: null, ceil: null, ok: true, note: b.special || "" };
    const floor = Math.ceil(it.sell * b.n * 1.1);
    const ceil = it.buy > 0 ? Math.floor(it.buy * b.n * 0.7) : null;
    const ok = goods >= floor && (ceil === null || goods <= ceil);
    let note = "";
    if (goods < floor) note = `druckt Geld: Waren ${goods} < ${floor}`;
    else if (ceil !== null && goods > ceil) note = `zu teuer: Waren ${goods} > ${ceil}`;
    return { goods, floor, ceil, ok, note };
  }

  // Crafting: output sell value never above input value plus fee.
  function recipe(r) {
    const out = byId[r.out].sell * r.n;
    const cost = val(r.in) + r.coins;
    return { out, cost, ok: out <= cost, note: out <= cost ? "" : `Gewinn beim Verkauf: ${out} > ${cost}` };
  }

  // Dismantling: yield between 40 and 60 % of the item's sell value.
  function dismantle(d) {
    const it = byId[d.item];
    const y = val(d.out);
    const pct = Math.round((y / it.sell) * 100);
    return { y, pct, ok: pct >= 40 && pct <= 60, note: pct > 60 ? "zu viel" : pct < 40 ? "zu wenig" : "" };
  }

  // Trader markup: buy price at least 1.6x sell, after the best rank discount and sell bonus.
  function markup(i) {
    if (!i.buy || !i.sell) return { ratio: null, ok: true };
    const r = i.buy / i.sell;
    const worst = (i.buy * 0.88) / (i.sell * 1.08 * 1.15 * 1.5 * 1.05);
    return { ratio: r, worst, ok: worst >= 1.0 && r >= 1.6 };
  }

  // Median sell value per rarity must rise inside each category.
  function rarityOrder() {
    const out = [];
    const cats = [...new Set(E.items.map(i => i.cat))];
    for (const c of cats) {
      const meds = [];
      for (let r = 0; r < 6; r++) {
        const v = E.items.filter(i => i.cat === c && i.r === r && i.sell > 1).map(i => i.sell).sort((a, b) => a - b);
        if (v.length) meds.push([r, v[Math.floor((v.length - 1) / 2)]]);
      }
      for (let k = 1; k < meds.length; k++)
        if (meds[k][1] <= meds[k - 1][1]) out.push(`${c}: Median ${E.rarities[meds[k][0]].key} ${meds[k][1]} <= ${E.rarities[meds[k - 1][0]].key} ${meds[k - 1][1]}`);
    }
    return out;
  }

  return { byId, val, barter, recipe, dismantle, markup, rarityOrder };
}
if (typeof module !== "undefined") module.exports = makeChecks;
