// Writes Assets/_Project/Scripts/Economy/EconomyContent.cs from data.js, data2.js and data3.js: the items, barter deals, container
// loot shares and boss trophies of the phases built so far (W2: barter goods and new valuables), the quest items (phase Q)
// and the names of the items still to come.
// Usage (repo root): node tools/economy/gen-cs.js Assets/_Project/Scripts/Economy/EconomyContent.cs
global.ECON = require("./data.js"); require("./data2.js"); const E = global.ECON;
const fs = require("fs");

const out = process.argv[2] || "Assets/_Project/Scripts/Economy/EconomyContent.cs";

// W2 builds every barter good plus the new valuables (gold bar included).
const built = E.items.filter(i => i.status === "neu" && (i.cat === "Barter" || i.cat === "Valuable"));
const builtIds = new Set(built.map(i => i.id));
// Weapons, armor and throwables with their own builder (Industrial Zone); their combat values live in IndustrialWeaponBuilder.
const gearIds = new Set(E.gear.map(([id]) => id));
// Worn gear and supplies with all their numbers in the data (data3.js), built by Dustline > Build Gear and Supplies.
const wearIds = new Set(Object.keys(E.wear).concat(Object.keys(E.supplies)));
const inGame = new Set(E.items.filter(i => i.status !== "neu").map(i => i.id).concat([...builtIds], [...gearIds], [...wearIds]));

const pascal = id => id.split("_").map(s => s[0].toUpperCase() + s.slice(1)).join("");
const str = s => JSON.stringify(s == null ? "" : s);
const tags = list => list.length ? list.map(t => "ItemTag." + t).join(" | ") : "ItemTag.None";
const rarity = ["Common", "Uncommon", "Rare", "Epic", "Legendary", "Unique"];

// Placeholder look until the Gemini icons arrive: an existing item with a fitting tag.
function borrow(i) {
  const has = t => i.tags.includes(t);
  if (has("Trophy")) return "gold_ring";
  if (has("Valuable")) return i.r >= 3 ? "gold_ring" : i.r <= 1 ? "silver_locket" : "old_watch";
  if (has("Electric") || has("Intel")) return "electronics";
  if (has("Medical")) return "bandage";
  if (has("Chemical")) return "painkillers";
  if (has("Tools") || has("Fuel")) return "metal";
  if (has("Household")) return "energy_bar";
  return "scrap";
}

function about(i) {
  if (i.d) return i.d;
  const de = { Tools: "tools", Electric: "electric", Chemical: "chemical", Medical: "medical", Household: "household",
    Fuel: "fuel", Valuable: "valuable", Intel: "intel", Trophy: "trophy" };
  return `Barter goods (${i.tags.map(t => de[t]).join(", ")}). Traders trade for it.`;
}

const itemLine = (i, look) => {
  const [w, h] = i.size.split("x").map(Number);
  return `            new Item(${str(i.id)}, ${str("Item_" + pascal(i.id))}, ${str(i.name)}, ItemCategory.${i.cat}, Rarity.${rarity[i.r]}, ` +
    `${tags(i.tags)}, ${w}, ${h}, ${i.stack}, ${i.sell}, ${i.buy}, ${str(look)}, ${str(about(i))}),`;
};
const items = built.map(i => itemLine(i, borrow(i)));

const gearLines = E.gear.map(([id, look]) => itemLine(E.items.find(i => i.id === id), look));
const gearLootLines = E.gearLoot.map(([table, id, percent]) => `            (${str(table)}, ${str(id)}, ${percent}),`);

const num = n => Number.isInteger(n) ? String(n) : +n.toFixed(4) + "f";
// percent points in the data, shares in the game; dodge is in seconds
const fields = { speed: "MoveSpeed", reload: "Reload", spread: "Spread", noise: "Noise", search: "Search", healing: "Healing", dodge: "Dodge", damage: "Damage", armor: "Armor" };
const mods = m => {
  const list = Object.entries(m || {}).map(([k, v]) => {
    if (!fields[k]) throw new Error("unknown modifier " + k);
    return `${fields[k]} = ${num(k === "dodge" ? v : v / 100)}`;
  });
  return list.length ? `new GearModifiers { ${list.join(", ")} }` : "default";
};
const nested = (id, look) => itemLine(E.items.find(i => i.id === id), look).trim().replace(/,$/, "");
const wearLines = Object.entries(E.wear).map(([id, w]) =>
  `            new Wearable(${nested(id, w.lend)},\n                EquipSlot.${w.slot}, ${num(w.armor)}, ${str(w.look)}, ${str(w.color)}, ` +
  `${w.carry ? w.carry.join(", ") : "0, 0"}, ${mods(w.mods)}),`);
const wearModLines = Object.entries(E.wearMods).map(([id, m]) => `            (${str(id)}, ${mods(m)}),`);
const supplyLines = Object.entries(E.supplies).map(([id, s]) =>
  `            new Supply(${nested(id, s.lend)},\n                ${s.heal}, ${num(s.seconds || 0)}, ${mods(s.mods)}),`);
const shelfLines = E.shelves.flatMap(([stock, level, ids]) => ids.map(id => `            (${str(stock)}, ${level}, ${str(id)}),`));
const wearLootLines = Object.entries(E.wearLoot).flatMap(([table, list]) =>
  Object.entries(list).map(([id, percent]) => `            (${str(table)}, ${str(id)}, ${percent}),`));

// Phase Q: the quest items (category Quest, no price), built by Dustline > Build Quest Items. Their look until an icon
// exists: a document, a case or a tag from the game.
const questItems = E.items.filter(i => i.cat === "Quest");
const questLook = i => i.size === "1x1" ? (i.tags.includes("Intel") ? "raider_orders" : "old_watch") : "electronics";
const questLines = questItems.map(i => itemLine(i, questLook(i)));

// Everything else of the economy catalog that is not in the game yet (keys, mods, new medicine ...): quest
// rewards that wait for these items name and price them from here.
const planned = E.items.filter(i => i.status === "neu" && !builtIds.has(i.id) && !gearIds.has(i.id) && !wearIds.has(i.id) && !E.gadgets.includes(i.id) && !E.blueprints.includes(i.id) && i.cat !== "Quest");
const plannedLines = planned.map(i => `            (${str(i.id)}, ${str(i.name)}, ${str(i.cat)}, ${i.sell}),`);

const stockOf = { quartermaster: "Quartermaster", weapon_dealer: "WeaponDealer", armor_dealer: "ArmorDealer", scrap_dealer: "ScrapDealer" };
const deals = E.barters.filter(b => b.st === "neu" && stockOf[b.t] && inGame.has(b.out) && b.pay.every(([id]) => inGame.has(id)));
const dealLines = deals.map(b =>
  `            new Deal(${str(stockOf[b.t])}, ${b.lvl}, ${str(b.out)}, ${b.n}, ${b.pay.map(([id, n]) => `(${str(id)}, ${n})`).join(", ")}),`);

// Container names in the data -> loot table assets in the game.
const tables = {
  "Supply Crate": ["Loot_SupplyCrate"], "Toolbox": ["Loot_Toolbox"], "Suitcase": ["Loot_Suitcase"], "Weapon Case": ["Loot_WeaponCase"],
  "Medical Box": ["Loot_MedicalBox"], "Duffel Bag": ["Loot_DuffelBag"],
  "Leiche Scavenger/Raider": ["Loot_CorpseScavenger", "Loot_CorpseRaider"], "Leiche Captain/Boss": ["Loot_CorpseWarlord", "Loot_CorpseCaptain", "Loot_CorpseForeman", "Loot_CorpseDynamo", "Loot_CorpseCompactor"]
};
const map = name => E.lootByMap.find(m => m.map === name).w;
const lootLines = [];
for (const c of E.containers) {
  for (const table of tables[c.name] || []) {
    const w = table === "Loot_CorpseCaptain" ? map("Tungelheim Suburbs")
      : /Foreman|Dynamo|Compactor/.test(table) ? map("Tungelheim Industrial Zone") : map("Valeria Village");
    const prefer = c.tags.includes("*") ? "Everything" : tags(c.tags);
    lootLines.push(`            new Share(${str(table)}, ${c.barter}, ${prefer}, new[] { ${w.join(", ")} }),`);
  }
}

// Boss bodies that exist in the game and the trophy each one drops.
const corpseOf = { "Scrap Warlord (Valeria)": "Container_CorpseWarlord", "Block Captain (Suburbs)": "Container_CorpseCaptain",
  "The Foreman (Industrial Zone)": "Container_CorpseForeman", "The Dynamo (Industrial Zone)": "Container_CorpseDynamo",
  "The Compactor (Industrial Zone)": "Container_CorpseCompactor" };
const trophies = built.filter(i => i.tags.includes("Trophy") && corpseOf[i.boss]).map(i => `            (${str(corpseOf[i.boss])}, ${str(i.id)}),`);

const cs = `// <auto-generated> by tools/economy/gen-cs.js from tools/economy/data.js, data2.js and data3.js. Do not edit by hand:
// change the data, run node tools/economy/validate.js, then the generator, then Dustline > Build Economy Content.
using System.Collections.Generic;
using System.Linq;
using Dustline.Loot;

namespace Dustline.Economy
{
    // The economy content built so far (phase W2: barter goods and valuables), as plain data.
    public static class EconomyContent
    {
        public const ItemTag Everything = (ItemTag)~0;

        public readonly struct Item
        {
            public readonly string Id, Asset, Name, Borrow, About;
            public readonly ItemCategory Category;
            public readonly Rarity Rarity;
            public readonly ItemTag Tags;
            public readonly int Width, Height, Stack, Sell, Buy;

            public Item(string id, string asset, string name, ItemCategory category, Rarity rarity, ItemTag tags,
                int width, int height, int stack, int sell, int buy, string borrow, string about)
            {
                Id = id; Asset = asset; Name = name; Category = category; Rarity = rarity; Tags = tags;
                Width = width; Height = height; Stack = stack; Sell = sell; Buy = buy; Borrow = borrow; About = about;
            }
        }

        // A barter deal: the trader (stock asset name) gives Count of Out at Level for the goods.
        public readonly struct Deal
        {
            public readonly string Stock, Out;
            public readonly int Level, Count;
            public readonly (string id, int count)[] Pay;

            public Deal(string stock, int level, string output, int count, params (string id, int count)[] pay)
            {
                Stock = stock; Level = level; Out = output; Count = count; Pay = pay;
            }
        }

        // Something to wear: Carry is the grid of a backpack, Color the main color of its part on the character.
        public readonly struct Wearable
        {
            public readonly Item Item;
            public readonly EquipSlot Slot;
            public readonly float Armor;
            public readonly string Look, Color;
            public readonly int CarryWidth, CarryHeight;
            public readonly GearModifiers Mods;

            public Wearable(Item item, EquipSlot slot, float armor, string look, string color, int carryWidth, int carryHeight, GearModifiers mods)
            {
                Item = item; Slot = slot; Armor = armor; Look = look; Color = color; CarryWidth = carryWidth; CarryHeight = carryHeight; Mods = mods;
            }
        }

        // Something to use in a raid: health at once, and an effect for some seconds.
        public readonly struct Supply
        {
            public readonly Item Item;
            public readonly int Heal;
            public readonly float Seconds;
            public readonly GearModifiers Mods;

            public Supply(Item item, int heal, float seconds, GearModifiers mods)
            {
                Item = item; Heal = heal; Seconds = seconds; Mods = mods;
            }
        }

        // Share of a loot table's rolls that are economy goods, the tags the spot prefers, and the weight per rarity.
        public readonly struct Share
        {
            public readonly string Table;
            public readonly int Percent;
            public readonly ItemTag Prefer;
            public readonly int[] RarityWeights;

            public Share(string table, int percent, ItemTag prefer, int[] rarityWeights)
            {
                Table = table; Percent = percent; Prefer = prefer; RarityWeights = rarityWeights;
            }
        }

        public static readonly Item[] Items =
        {
${items.join("\n")}
        };

        public static readonly Deal[] Deals =
        {
${dealLines.join("\n")}
        };

        public static readonly Share[] Loot =
        {
${lootLines.join("\n")}
        };

        // Weapons, armor and throwables of the economy catalog that are in the game: names, prices and sizes. Their combat
        // values are in IndustrialWeaponBuilder (Dustline > Build Industrial Weapons). Borrow lends icon and model until the own ones exist.
        public static readonly Item[] Gear =
        {
${gearLines.join("\n")}
        };

        // Container and body tables that hold gear: percent of the table's ordinary weight (LootShares.WithGear).
        public static readonly (string table, string item, int percent)[] GearLoot =
        {
${gearLootLines.join("\n")}
        };

        // Armor, helmets, boots and backpacks with everything they do (Dustline > Build Gear and Supplies).
        public static IEnumerable<Item> WearAndSupplies => Wear.Select(w => w.Item).Concat(Supplies.Select(s => s.Item));

        public static readonly Wearable[] Wear =
        {
${wearLines.join("\n")}
        };

        // What the gear from before the modifiers does besides its armor.
        public static readonly (string id, GearModifiers mods)[] WearMods =
        {
${wearModLines.join("\n")}
        };

        // Food, medicine and stims (Dustline > Build Gear and Supplies).
        public static readonly Supply[] Supplies =
        {
${supplyLines.join("\n")}
        };

        // Where gear and supplies stand on the shelf: stock asset name, trader level, item.
        public static readonly (string stock, int level, string item)[] Shelves =
        {
${shelfLines.join("\n")}
        };

        // Gear and supplies in the loot tables: table, item, percent of the table's ordinary weight (like GearLoot).
        public static readonly (string table, string item, int percent)[] WearLoot =
        {
${wearLootLines.join("\n")}
        };

        // Quest items (phase Q): not sold, not in loot tables, placed by the quests themselves.
        public static readonly Item[] QuestItems =
        {
${questLines.join("\n")}
        };

        // Items of the economy catalog that are not in the game yet: id, name, category, sell value.
        public static readonly (string id, string name, string category, int sell)[] Planned =
        {
${plannedLines.join("\n")}
        };

        // Boss body (container asset name) and the trophy it drops.
        public static readonly (string corpse, string trophy)[] Trophies =
        {
${trophies.join("\n")}
        };
    }
}
`;
fs.writeFileSync(out, cs.replace(/\n/g, "\r\n").replace(/\r\r\n/g, "\r\n"));
console.log(`items ${built.length}, quest items ${questItems.length}, planned ${planned.length}, deals ${deals.length}, loot tables ${lootLines.length}, trophies ${trophies.length} -> ${out}`);
