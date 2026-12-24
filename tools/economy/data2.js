// Content expansion: more items and more kinds of items. Appends to ECON from data.js.
(function (E) {
  const S = "neu";
  // compact item: [id, name, cat, rarity, tags, size, stack, sell, buy, extra]
  const I = (id, name, cat, r, tags, size, stack, sell, buy, x) => Object.assign({ id, name, cat, r, tags, size, stack, sell, buy, status: S }, x || {});
  const W = (st, d) => ({ sub: "Waffe", st, d });
    const A = (st, d) => ({ sub: "Rüstung", st, d });
  const P = (st, d) => ({ sub: "Rucksack", st, d });
  const X = (st, d, sub) => ({ st, d, sub });
  const Q = (st, d) => ({ st, d, sub: "Quest" });

  Object.assign(E.categories, {
    Key: { de: "Schlüssel & Karten", K: 1, markup: 4, isNew: true },
    Mod: { de: "Waffenmod", K: 1.5, markup: 4, isNew: true },
    Blueprint: { de: "Bauplan", K: 1.2, markup: 0, isNew: true },
    // Quest items (docs/questline-masterplan.md): no price, not for sale, gone after the hand-in. K 0 = outside the value formula.
    Quest: { de: "Questitem", K: 0, markup: 0, isNew: true }
  });

  // stats for existing items (from the asset tables in the docs)
  const known = {
    scrap_pistol: "10 Schaden · 0,45 s · 11 m · 3°", dust_revolver: "26 Schaden · 0,80 s · 13 m · 1,5°",
    rattler_smg: "7 Schaden · 0,11 s · 10 m · 8°", hunting_rifle: "48 Schaden · 1,10 s · 21 m · 0,5°",
    dustline_ar: "15 Schaden · 0,14 s · 17 m · 3°", work_helmet: "Kopf · 8 % Schutz", scrap_vest: "Körper · 12 % Schutz",
    trail_boots: "Füße · 5 % Schutz", bandage: "+25 LP", energy_bar: "+15 LP", painkillers: "+40 LP", medkit: "+70 LP",
    adrenaline: "+50 LP", ammo_pistol_ap: "Schaden × 0,9, gegen Panzerung bis × 1,2", ammo_rifle_ap: "Schaden × 0,9, gegen Panzerung bis × 1,2", ammo_pistol_hp: "Schaden × 1,25, gegen Panzerung bis × 0,6", ammo_rifle_hp: "Schaden × 1,2, gegen Panzerung bis × 0,6"
  };
  E.items.forEach(i => { if (known[i.id]) i.st = known[i.id]; });

  E.items.push(
    // ---- Food and drink (heal over time, small buffs) ----
    I("water_bottle", "Bottled Water", "Consumable", 0, ["Household"], "1x1", 5, 3, 8, X("+10 LP über 10 s", "Clear enough. Mostly.", "Essen")),
    I("canned_beans", "Canned Beans", "Consumable", 0, ["Household"], "1x1", 5, 4, 10, X("+12 LP über 10 s", "Cold, salty, perfect.", "Essen")),
    I("jerky", "Dried Jerky", "Consumable", 0, ["Household"], "1x1", 10, 5, 12, X("+15 LP über 15 s", "Don't ask what animal.", "Essen")),
    I("rush_soda", "Rush Soda", "Consumable", 1, ["Household"], "1x1", 5, 14, 35, X("+12 % Tempo, 45 s", "Sugar, caffeine and regret.", "Essen")),
    I("mre", "Field Ration", "Consumable", 1, ["Household"], "1x1", 3, 16, 40, X("+40 LP über 20 s, 10 % Schutz 60 s", "Army issue. Tastes like duty.", "Essen")),
    // ---- Medical and stims (Effekte) ----
    I("healing_salve", "Healing Salve", "Consumable", 1, ["Medical"], "1x1", 5, 12, 30, X("+30 LP über 30 s", "Smells of pine tar and hope.", "Medizin")),
    I("antibiotics", "Antibiotics", "Consumable", 2, ["Medical"], "1x1", 3, 40, 120, X("+15 max. LP bis Raidende", "Finish the whole course. Or don't.", "Medizin")),
    I("trauma_kit", "Trauma Kit", "Consumable", 2, ["Medical"], "2x1", 2, 50, 150, X("+120 LP in 4 s, stehen bleiben", "For the days that go very wrong.", "Medizin")),
    I("scav_stim", "Scavenger Stim", "Consumable", 2, ["Medical", "Chemical"], "1x1", 3, 40, 0, X("Suchen 40 % schneller, 90 s", "Your fingers move before you think.", "Stim")),
    I("nightshade", "Nightshade Drops", "Consumable", 2, ["Medical", "Chemical"], "1x1", 3, 42, 0, X("Nachtsicht 120 s", "Pupils like dinner plates.", "Stim")),
    I("focus_stim", "Focus Stim", "Consumable", 2, ["Medical", "Chemical"], "1x1", 3, 45, 0, X("Streuung −40 %, 30 s", "The world slows down. Your aim doesn't.", "Stim")),
    I("combat_stim", "Combat Stim", "Consumable", 2, ["Medical", "Chemical"], "1x1", 3, 48, 0, X("+15 % Schaden, 30 s", "Red label. Red mist.", "Stim")),
    I("shadow_stim", "Shadow Stim", "Consumable", 3, ["Medical", "Chemical"], "1x1", 2, 110, 0, X("Lärm −50 %, Erkennung −30 %, 45 s", "Become a rumor.", "Stim")),
    I("iron_stim", "Iron Stim", "Consumable", 3, ["Medical", "Chemical"], "1x1", 2, 120, 0, X("25 % Schutz, 30 s", "Skin like old leather, for a while.", "Stim")),
    I("phoenix_shot", "Phoenix Shot", "Consumable", 4, ["Medical"], "1x1", 1, 350, 0, X("Einmal pro Raid: statt Tod mit 30 % LP weiter", "One more chance. Only one.", "Stim")),
    I("warlord_moonshine", "Warlord's Moonshine", "Consumable", 5, ["Household", "Trophy"], "1x2", 1, 840, 0, X("Volle LP und +20 % Schaden, 60 s", "Brewed in an engine block. Burns twice.", "Boss"), { boss: "Scrap Warlord (Valeria)" }),

    // ---- Throwables and traps ----
    I("noise_maker", "Noise Maker", "Throwable", 0, ["Household"], "1x1", 5, 4, 15, X("Lockt Gegner 8 s lang an, 19 m Lärm", "A tin can, a battery and a bad idea.", "Lärm")),
    I("smoke_grenade", "Smoke Grenade", "Throwable", 1, ["Chemical"], "1x1", 5, 10, 40, X("Sichtschutz 11 s, Radius 3,5 m", "Now you see me.", "Granate")),
    I("fire_bottle", "Molotov", "Throwable", 1, ["Fuel"], "1x1", 5, 11, 44, X("12 Schaden, Feuerfläche 2,5 m, 5 s, 8 Schaden/s", "Diesel, a rag, a prayer. Leaves a burning patch.", "Granate")),
    I("bear_trap", "Bear Trap", "Throwable", 1, ["Tools"], "2x1", 3, 10, 40, X("Hält 4 s fest, 30 Schaden", "Set it, walk away, wait.", "Falle")),
    I("flashbang", "Flashbang", "Throwable", 1, ["Chemical"], "1x1", 5, 12, 48, X("Blendet 3,5 s, 7 m, Bosse 1 s", "Very bright. Very loud.", "Granate")),
    I("shock_grenade", "Shock Grenade", "Throwable", 2, ["Electric"], "1x1", 3, 18, 72, X("8 Schaden, betäubt 2,5 s im Umkreis von 4 m", "A coil, a cell and a very bad mood. Stuns everyone close by.", "Granate")),
    I("sticky_bomb", "Sticky Bomb", "Throwable", 2, ["Chemical"], "1x1", 3, 20, 80, X("Klebt, 110 Schaden nach 2,2 s", "Duct tape makes everything better.", "Granate")),
    I("tripwire_mine", "Tripwire Mine", "Throwable", 2, ["Chemical", "Tools"], "1x1", 3, 22, 90, X("Mine, 85 Schaden, höchstens 3 zugleich", "Watch your step. They won't.", "Falle")),
    I("cluster_grenade", "Cluster Grenade", "Throwable", 3, ["Chemical"], "1x1", 2, 60, 0, X("5 kleine Explosionen, 4 × 40 Schaden", "One pin, five problems.", "Granate")),
    I("mortar_beacon", "Mortar Beacon", "Throwable", 4, ["Electric", "Intel"], "1x1", 1, 180, 0, X("3 Granaten fallen nach 3 s", "Someone out there still answers the radio.", "Granate")),


    // ---- Firearms ----
    I("nail_gun", "Nail Gun", "Equipment", 0, ["Tools"], "2x1", 1, 18, 70, W("8 Schaden · 0,3 s · 8 m · leise", "Construction grade. Destruction ready.")),
    I("service_pistol", "Service Pistol", "Equipment", 1, [], "2x1", 1, 75, 300, W("14 Schaden · 0,3 s · 12 m · 2°", "Standard issue from a world with standards.")),
    I("flare_pistol", "Flare Pistol", "Equipment", 1, [], "2x1", 1, 70, 280, W("20 Schaden + Brand · 1,5 s · leuchtet nachts 20 s", "Light up the night. And him.")),
    I("scrap_crossbow", "Scrap Crossbow", "Equipment", 1, [], "3x2", 1, 85, 340, W("40 Schaden · 1,4 s · 18 m · lautlos", "Silent, slow, deadly.")),
    I("pump_shotgun", "Pump Shotgun", "Equipment", 2, [], "4x1", 1, 270, 1000, W("9 × 8 Schaden · 0,9 s · 9 m", "Shuck-shuck. Conversation over.")),
    I("burst_carbine", "Burst Carbine", "Equipment", 2, [], "4x1", 1, 300, 1100, W("3 × 12 Schaden · 0,6 s · 15 m", "Three rounds, one opinion.")),
    I("dust_torch", "Dust Torch", "Equipment", 3, ["Fuel"], "4x2", 1, 680, 0, W("Flammenstrahl · 6 m · Brand", "Bring your own marshmallows.")),
    I("breacher", "Breacher Auto-Shotgun", "Equipment", 3, [], "4x2", 1, 720, 2800, W("8 × 9 Schaden · 0,35 s · 9 m", "Doors are a suggestion.")),
    I("longshot", "Longshot .50", "Equipment", 4, [], "6x1", 1, 1800, 7000, W("140 Schaden · 2,2 s · 30 m · 0°", "Reach out and end someone.")),
    I("warlord_scattergun", "Warlord's Scattergun", "Equipment", 5, ["Trophy"], "4x1", 1, 5000, 0, W("10 × 10 Schaden · 0,8 s · 10 m · Kugeln prallen ab", "Loaded with bolts, glass and grudges."), { boss: "Scrap Warlord (Valeria)" }),
    I("captain_burst", "Captain's Burst Rifle", "Equipment", 5, ["Trophy"], "4x2", 1, 5200, 0, W("3 × 22 Schaden · 0,45 s · 19 m", "Engraved: ORDER IS MERCY."), { boss: "Block Captain (Suburbs)" }),
    I("rivet_cannon", "Foreman's Rivet Cannon", "Equipment", 5, ["Trophy", "Tools"], "5x2", 1, 5600, 0, W("70 Schaden · 0,7 s · 14 m · durchschlägt", "Built to hold a bridge together."), { boss: "The Foreman (Industrial)" }),
    I("storm_coil", "Dynamo's Storm Coil", "Equipment", 5, ["Trophy", "Electric"], "4x2", 1, 5300, 0, W("26 Schaden · 0,5 s · 12 m · springt auf 2 weitere Ziele", "She wore the grid on her back. Now you carry it."), { boss: "The Dynamo (Industrial)" }),
    I("scrap_launcher", "Compactor's Scrap Launcher", "Equipment", 5, ["Trophy", "Tools"], "5x2", 1, 5400, 0, W("55 Schaden · 1,1 s · 13 m · Explosion 2,2 m", "Everything is ammunition if you press hard enough."), { boss: "The Compactor (Industrial)" }),

    // ---- Armor ----
    I("padded_jacket", "Padded Jacket", "Equipment", 0, [], "2x2", 1, 18, 72, A("Körper · 8 % Schutz", "Warm. Sort of protective.")),
    I("sneakers", "Sneakers", "Equipment", 0, [], "2x2", 1, 12, 48, A("Füße · +5 % Tempo", "Laces optional.")),
    I("biker_helmet", "Biker Helmet", "Equipment", 1, [], "2x2", 1, 45, 180, A("Kopf · 10 % Schutz", "Stickers included.")),
    I("kevlar_vest", "Kevlar Vest", "Equipment", 1, [], "2x2", 1, 75, 300, A("Körper · 16 % Schutz", "Police surplus. Holes patched.")),
    I("gas_mask", "Gas Mask", "Equipment", 2, ["Chemical"], "2x2", 1, 150, 600, A("Kopf · 8 % Schutz · −30 % Explosions- und Feuerschaden", "Breathe easy. Look terrifying.")),
    I("ghillie_poncho", "Ghillie Poncho", "Equipment", 2, [], "2x2", 1, 190, 760, A("Körper · 6 % Schutz · Erkennung −30 %", "You are a bush now.")),
    I("silent_soles", "Silent Soles", "Equipment", 2, [], "2x2", 1, 180, 720, A("Füße · 4 % Schutz · Schritte −40 % Lärm", "Felt-wrapped and smug about it.")),
    I("night_ops_helmet", "Night Ops Helmet", "Equipment", 3, ["Electric"], "2x2", 1, 520, 2000, A("Kopf · 18 % Schutz · Nachtsicht eingebaut", "Own the dark.")),
    I("assault_rig", "Assault Rig", "Equipment", 3, [], "2x3", 1, 580, 2300, A("Körper · 26 % Schutz · +2 Schnellplätze", "Plates, pouches, purpose.")),
    I("juggernaut_helm", "Juggernaut Helmet", "Equipment", 4, [], "2x2", 1, 1500, 0, A("Kopf · 25 % Schutz · −5 % Tempo", "Visibility: optional.")),
    I("juggernaut_suit", "Juggernaut Suit", "Equipment", 4, [], "3x3", 1, 1600, 0, A("Körper · 40 % Schutz · −12 % Tempo", "Walk slowly. Carry nothing small.")),
    I("exo_greaves", "Exo Greaves", "Equipment", 4, ["Electric"], "2x2", 1, 1500, 0, A("Füße · 10 % Schutz · Ausweichen −1 s Abklingzeit", "Pre-war servos. Post-war attitude.")),
    I("welding_mask", "Foreman's Welding Mask", "Equipment", 5, ["Trophy"], "2x2", 1, 4800, 0, A("Kopf · 30 % Schutz · immun gegen Blenden und Feuer", "The last thing many workers saw."), { boss: "The Foreman (Industrial)" }),

    // ---- Backpacks ----
    I("sling_bag", "Sling Bag", "Equipment", 0, [], "2x2", 1, 10, 40, P("Rucksack 3 × 3", "One strap, many dreams.")),
    I("tactical_pack", "Tactical Pack", "Equipment", 2, [], "3x3", 1, 180, 720, P("Rucksack 5 × 5", "MOLLE everything.")),
    I("military_ruck", "Military Ruck", "Equipment", 3, [], "3x4", 1, 520, 2000, P("Rucksack 6 × 6", "Built for marches nobody came back from.")),
    I("mule_frame", "Mule Frame", "Equipment", 4, [], "4x4", 1, 1500, 0, P("Rucksack 7 × 7 · −5 % Tempo", "Carry the whole town home.")),

    // ---- Weapon mods (slots: Optik, Mündung, Magazin, Laser/Licht, Schaft) ----
    I("soda_suppressor", "Soda Can Suppressor", "Mod", 0, ["Household"], "1x1", 1, 8, 30, X("Mündung · Lärm −45 % · Schaden −10 %", "It works. Barely.", "Mündung")),
    I("tactical_light", "Tactical Light", "Mod", 0, ["Electric"], "1x1", 1, 8, 30, X("Licht · Taschenlampe am Lauf, Hände frei", "Point, shoot, see.", "Licht")),
    I("padded_stock", "Padded Stock", "Mod", 0, [], "1x1", 1, 9, 36, X("Schaft · Streuung −5 %", "Comfier shoulder, steadier shot.", "Schaft")),
    I("laser_sight", "Laser Sight", "Mod", 1, ["Electric"], "1x1", 1, 24, 96, X("Licht · Streuung −15 % beim Zielen", "Red line, red result.", "Licht")),
    I("scope_reddot", "Red Dot", "Mod", 1, ["Electric"], "1x1", 1, 25, 100, X("Optik · Streuung −10 %, Reichweite +10 %", "Put the dot on the problem.", "Optik")),
    I("compensator", "Compensator", "Mod", 1, [], "1x1", 1, 26, 104, X("Mündung · Streuung −15 %", "Muzzle climb, tamed.", "Mündung")),
    I("extended_mag", "Extended Mag", "Mod", 1, [], "1x1", 1, 28, 110, X("Magazin · +50 % Kapazität", "More talking, less reloading.", "Magazin")),
    I("scope_2x", "2x Scope", "Mod", 1, [], "1x1", 1, 30, 120, X("Optik · Reichweite +20 %, Kamera weiter", "A little closer.", "Optik")),
    I("speed_loader", "Speed Loader", "Mod", 2, [], "1x1", 1, 75, 300, X("Magazin · Nachladen −35 %", "Reload like you mean it.", "Magazin")),
    I("scope_4x", "4x Scope", "Mod", 2, [], "1x1", 1, 85, 340, X("Optik · Reichweite +35 %, Kamera weiter", "See them before they see you.", "Optik")),
    I("suppressor", "Suppressor", "Mod", 2, [], "2x1", 1, 90, 360, X("Mündung · Lärm −60 % · Schaden −7 %", "Pfft.", "Mündung")),
    I("suppressor_long", "Long Suppressor", "Mod", 3, [], "2x1", 1, 190, 760, X("Mündung · Gewehre, Scharfschütze · Lärm −70 % · Schaden −6 %", "As long as your arm.", "Mündung")),
    I("scope_holo", "Holo Sight", "Mod", 2, [], "1x1", 1, 45, 180, X("Optik · Streuung −22 %, Reichweite +6 %", "A ring of light that is always where you want it.", "Optik")),
    I("scope_3x", "3x Prism Sight", "Mod", 2, [], "1x1", 1, 60, 240, X("Optik · Reichweite +27 %, Kamera weiter", "A thick little brick of glass.", "Optik")),
    I("scope_6x", "6x Long Scope", "Mod", 3, [], "1x1", 1, 170, 680, X("Optik · Gewehre, Scharfschütze · Reichweite +45 %, Tempo −5 %", "Count their buttons.", "Optik")),
    I("drum_mag", "Drum Mag", "Mod", 3, [], "1x1", 1, 230, 900, X("Magazin · +150 % Kapazität · Nachladen +20 %", "Hold the trigger. Keep holding.", "Magazin")),
    I("scope_thermal", "Thermal Scope", "Mod", 3, ["Electric"], "1x1", 1, 260, 0, X("Optik · Gegner leuchten nachts · Reichweite +25 %", "Warm bodies glow.", "Optik")),
    I("gyro_stabilizer", "Gyro Stabilizer", "Mod", 4, ["Electric"], "1x1", 1, 700, 0, X("Schaft · keine Streuung im Stand", "Pre-war gimbal, post-war precision.", "Schaft")),

    // ---- Keys, keycards and stash maps ----
    I("valeria_barn_key", "Barn Key (Valeria)", "Key", 0, [], "1x1", 1, 6, 0, X("Scheunentor Valeria · 20/20 Nutzungen", "Rusty, heavy, smells like hay.", "Schlüssel")),
    I("industrial_locker_key", "Locker Room Key", "Key", 1, [], "1x1", 1, 16, 0, X("Umkleide Industriezone · 20/20 Nutzungen", "Number 13. Of course.", "Schlüssel")),
    I("valeria_chapel_key", "Chapel Key (Valeria)", "Key", 1, [], "1x1", 1, 18, 0, X("Kapelle Valeria · 20/20 Nutzungen", "The bell tower hides more than a bell.", "Schlüssel")),
    I("suburbs_office_key", "Supermarket Office Key", "Key", 1, [], "1x1", 1, 20, 0, X("Büro im Supermarkt · 20/20 Nutzungen", "The manager never left.", "Schlüssel")),
    I("lockpick_set", "Lockpick Set", "Key", 1, ["Tools"], "1x1", 1, 22, 90, X("Öffnet Common- und Uncommon-Schlösser · 10/10 Nutzungen", "Patience in a leather wrap.", "Werkzeug")),
    I("stash_map_valeria", "Stash Map: Valeria", "Key", 1, ["Intel"], "1x1", 1, 24, 0, X("Markiert ein verstecktes Lager im nächsten Valeria-Raid", "X marks the spot. Hopefully.", "Karte")),
    I("suburbs_pharmacy_key", "Pharmacy Key", "Key", 2, [], "1x1", 1, 60, 0, X("Apotheke Suburbs · 15/15 Nutzungen", "Behind the counter, the good stuff.", "Schlüssel")),
    I("control_keycard", "Control Room Keycard", "Key", 2, ["Electric"], "1x1", 1, 65, 0, X("Leitstand Industriezone · 15/15 Nutzungen", "Blue stripe, cracked chip.", "Schlüssel")),
    I("stash_map_suburbs", "Stash Map: Suburbs", "Key", 2, ["Intel"], "1x1", 1, 70, 0, X("Markiert ein verstecktes Lager im nächsten Suburbs-Raid", "Drawn on a pizza menu.", "Karte")),
    I("villa_safe_code", "Villa Safe Code", "Key", 3, ["Intel"], "1x1", 1, 170, 0, X("Tresor der Boss-Villa · 10/10 Nutzungen", "Six digits on a napkin.", "Schlüssel")),
    I("stash_map_industrial", "Stash Map: Industrial", "Key", 3, ["Intel"], "1x1", 1, 190, 0, X("Markiert ein verstecktes Lager im nächsten Industrie-Raid", "Blueprint paper, red circles.", "Karte")),
    I("smelter_vault_card", "Smelter Vault Keycard", "Key", 4, ["Electric"], "1x1", 1, 500, 0, X("Tresor in der Schmelze · 5/5 Nutzungen", "Gold stripe. Warm to the touch.", "Schlüssel")),

    // ---- Blueprints (learn once, recipe stays) ----
    I("bp_molotov", "Blueprint: Molotov", "Blueprint", 1, ["Intel"], "1x1", 1, 22, 0, X("Lehrt Molotov, Weapon Forge 2", "", "Bauplan")),
    I("bp_crossbow", "Blueprint: Scrap Crossbow", "Blueprint", 1, ["Intel"], "1x1", 1, 24, 0, X("Lehrt Scrap Crossbow, Weapon Forge 1", "", "Bauplan")),
    I("bp_tripwire", "Blueprint: Tripwire Mine", "Blueprint", 2, ["Intel"], "1x1", 1, 60, 0, X("Lehrt Tripwire Mine, Weapon Forge 2", "", "Bauplan")),
    I("bp_suppressor", "Blueprint: Suppressor", "Blueprint", 2, ["Intel"], "1x1", 1, 66, 0, X("Lehrt Suppressor, Weapon Forge 3", "", "Bauplan")),
    I("bp_ghillie", "Blueprint: Ghillie Poncho", "Blueprint", 2, ["Intel"], "1x1", 1, 70, 450, X("Lehrt Ghillie Poncho, Armor Forge 3", "", "Bauplan")),
    I("bp_drum_mag", "Blueprint: Drumbeat SMG", "Blueprint", 3, ["Intel"], "1x1", 1, 190, 0, X("Lehrt Drumbeat SMG, Weapon Forge 6", "", "Bauplan")),
    I("bp_assault_rig", "Blueprint: Assault Rig", "Blueprint", 3, ["Intel"], "1x1", 1, 200, 0, X("Lehrt Assault Rig, Armor Forge 6", "", "Bauplan")),
    I("bp_thermal", "Blueprint: Thermal Scope", "Blueprint", 3, ["Intel"], "1x1", 1, 210, 0, X("Lehrt Thermal Scope, Weapon Forge 7", "", "Bauplan")),
    I("bp_mule_frame", "Blueprint: Mule Frame", "Blueprint", 4, ["Intel"], "1x1", 1, 560, 0, X("Lehrt Mule Frame, Armor Forge 9", "", "Bauplan")),
    I("bp_longshot", "Blueprint: Longshot .50", "Blueprint", 4, ["Intel"], "1x1", 1, 580, 0, X("Lehrt Longshot .50, Weapon Forge 8", "", "Bauplan")),

    // ---- Ammo ----
    I("ammo_nail", "Nails", "Ammo", 0, [], "1x1", 60, 0, 1, X("Nail Gun", "")),
    I("ammo_bolt", "Crossbow Bolts", "Ammo", 0, [], "1x1", 20, 1, 5, X("Scrap Crossbow · aufhebbar", "")),
    I("ammo_shell", "Buckshot Shells", "Ammo", 1, [], "1x1", 30, 1, 6, X("Schrotflinten · 9 Kugeln", "")),
    I("ammo_flare", "Flares", "Ammo", 1, [], "1x1", 10, 1, 10, X("Flare Pistol", "")),
    I("ammo_slug", "Slug Shells", "Ammo", 2, [], "1x1", 30, 1, 12, X("Schrotflinten · 1 Kugel, Schaden × 4", "")),
    I("ammo_fuel", "Torch Fuel", "Ammo", 2, ["Fuel"], "1x1", 60, 1, 8, X("Dust Torch", "")),
    I("ammo_50", ".50 Rounds", "Ammo", 3, [], "1x1", 20, 3, 25, X("Longshot .50", "")),

    // ---- More valuables ----
    I("brass_lighter", "Brass Lighter", "Valuable", 0, ["Valuable", "Fuel"], "1x1", 5, 8, 0, X("", "Engraved: FOR DAD.")),
    I("vinyl_record", "Vinyl Record", "Valuable", 0, ["Valuable", "Household"], "2x2", 3, 10, 0, X("", "Side B is scratched. Side A is perfect.")),
    I("comic_book", "Mint Comic", "Valuable", 1, ["Valuable"], "1x1", 3, 30, 0, X("", "Issue #1. Still in the bag.")),
    I("silver_cutlery", "Silver Cutlery", "Valuable", 1, ["Valuable", "Household"], "1x2", 3, 32, 0, X("", "For dinners nobody hosts anymore.")),
    I("tin_robot", "Tin Robot Toy", "Valuable", 2, ["Valuable"], "1x1", 2, 85, 0, X("", "Wind it up. It still walks.")),
    I("pearl_necklace", "Pearl Necklace", "Valuable", 2, ["Valuable"], "1x1", 3, 95, 0, X("", "Real pearls. Probably.")),
    I("old_painting", "Old Painting", "Valuable", 3, ["Valuable"], "3x2", 1, 300, 0, X("", "Too big for your bag. Too good to leave.")),
    I("cut_diamond", "Cut Diamond", "Valuable", 4, ["Valuable"], "1x1", 3, 720, 0, X("", "Fits in a tooth. Ask the Warlord.")),
    I("jeweled_egg", "Jeweled Egg", "Valuable", 4, ["Valuable"], "2x2", 1, 800, 0, X("", "Gold, enamel and a tiny clockwork bird.")),

    // ---- More barter goods ----
    I("light_bulb", "Light Bulb", "Barter", 0, ["Electric"], "1x1", 10, 3, 9),
    I("toothpaste", "Toothpaste", "Barter", 0, ["Household"], "1x1", 10, 3, 0),
    I("old_fuse", "Old Fuse", "Barter", 0, ["Electric"], "1x1", 10, 4, 12),
    I("soap", "Soap Bar", "Barter", 0, ["Household", "Medical"], "1x1", 10, 4, 12),
    I("bleach", "Bleach Jug", "Barter", 0, ["Chemical", "Household"], "1x2", 3, 5, 15),
    I("medical_tape", "Medical Tape", "Barter", 0, ["Medical"], "1x1", 10, 5, 15),
    I("screwdriver_set", "Screwdriver Set", "Barter", 0, ["Tools"], "1x1", 5, 6, 18),
    I("salt", "Salt Pack", "Barter", 0, ["Household"], "1x1", 10, 6, 18),
    I("oil_can", "Motor Oil", "Barter", 0, ["Fuel", "Tools"], "1x1", 5, 6, 18),
    I("sugar", "Sugar Sack", "Barter", 1, ["Household"], "1x2", 5, 13, 0),
    I("pipe_wrench", "Pipe Wrench", "Barter", 1, ["Tools"], "1x2", 3, 15, 0),
    I("syringe", "Clean Syringe", "Barter", 1, ["Medical"], "1x1", 10, 15, 0),
    I("battery_acid", "Battery Acid", "Barter", 1, ["Chemical"], "1x1", 5, 16, 0),
    I("saltpeter", "Saltpeter", "Barter", 1, ["Chemical"], "1x1", 10, 17, 0),
    I("saline", "Saline Bag", "Barter", 1, ["Medical"], "1x1", 5, 19, 0),
    I("binoculars", "Broken Binoculars", "Barter", 1, ["Tools"], "2x1", 2, 20, 0),
    I("seed_packets", "Seed Packets", "Barter", 1, ["Household"], "1x1", 10, 20, 0),
    I("diesel_jug", "Diesel Jug", "Barter", 1, ["Fuel"], "1x2", 3, 22, 0),
    I("raider_orders", "Raider Orders", "Barter", 1, ["Intel"], "1x1", 5, 25, 0),
    I("hand_drill", "Hand Drill", "Barter", 2, ["Tools"], "2x1", 1, 58, 0),
    I("transmitter", "Radio Transmitter", "Barter", 2, ["Electric", "Intel"], "1x1", 2, 62, 0),
    I("propane_tank", "Propane Tank", "Barter", 2, ["Fuel"], "2x2", 1, 64, 0),
    I("thermite_powder", "Thermite Powder", "Barter", 2, ["Chemical"], "1x1", 3, 66, 0),
    I("encrypted_phone", "Encrypted Phone", "Barter", 2, ["Intel", "Electric"], "1x1", 2, 70, 0),
    I("toolkit", "Mechanic Toolkit", "Barter", 3, ["Tools"], "2x2", 1, 170, 0),
    I("solar_panel", "Folding Solar Panel", "Barter", 3, ["Electric"], "2x2", 1, 210, 0),
    I("defibrillator", "Portable Defibrillator", "Barter", 3, ["Medical", "Electric"], "2x2", 1, 230, 0),

    // ---- More components ----
    I("optic_lens", "Optic Lens", "Component", 2, [], "1x1", 5, 58, 0, X("", "Ground glass, salvaged clarity.")),
    I("charge_coil", "Charge Coil", "Component", 2, ["Electric"], "1x1", 5, 60, 0, X("", "Copper, acid and a spark.")),
    I("composite_plate", "Composite Plate", "Component", 3, [], "1x1", 5, 180, 0, X("", "Lighter than steel, meaner than steel.")),

    // ---- Quest items: only what the traders' story quests really need (everything else uses catalog items) ----
    // Price 0: cannot be sold, bought or dismantled; handed in once, then gone. Where they lie: docs/questline-masterplan.md, 5.2.
    I("q_supply_ledger", "Supply Ledger", "Quest", 0, [], "1x1", 1, 0, 0, Q("Questitem · Valeria, Ruine", "A tradesman's book with a dozen crates marked in pencil.")),
    I("q_nurse_logbook", "Nurse's Logbook", "Quest", 0, [], "1x1", 1, 0, 0, Q("Questitem · Valeria, Bauernhaus", "Nine names on the last page. Someone circled them twice.")),
    I("q_badge", "Old Police Badge", "Quest", 0, [], "1x1", 1, 0, 0, Q("Questitem · Valeria, Wachposten", "Scratched, bent, still polished on the inside.")),
    I("q_dog_tag", "Guard Dog Tag", "Quest", 0, [], "1x1", 4, 0, 0, Q("Questitem · Suburbs, 4 Fundorte", "A stamped tag on a bootlace. Somebody's mother wants it back.")),
    I("q_pocket_watch", "Signalman's Pocket Watch", "Quest", 1, [], "1x1", 1, 0, 0, Q("Questitem · Valeria, Ruine", "Stopped at ten past four. The chain is wound round the lid.")),
    I("q_smuggler_book", "Smuggler's Green Book", "Quest", 1, ["Intel"], "1x1", 1, 0, 0, Q("Questitem · Valeria, Scheune (Barn Key)", "Names, weights, debts. Half of them are crossed out.")),
    I("q_icon_crate", "Chapel Icon Crate", "Quest", 1, [], "2x2", 1, 0, 0, Q("Questitem · Valeria, Kapelle (Chapel Key), schwer: -15 % Tempo", "Painted saints in straw. Heavier than it looks.")),
    I("q_dispatch_crate", "Sealed Crate", "Quest", 0, [], "2x2", 1, 0, 0, Q("Questitem · wird bei Annahme ausgegeben", "Nailed shut. The trader says do not ask.")),
    I("q_shipping_papers", "Shipping Papers", "Quest", 1, ["Intel"], "1x1", 1, 0, 0, Q("Questitem · Suburbs, Supermarkt-Büro (Office Key)", "Crates of rifles, serial numbers from 4400 up.")),
    I("q_ammo_case", "Sealed Ammo Case", "Quest", 1, [], "2x2", 1, 0, 0, Q("Questitem · Suburbs, Supermarkt-Lager", "Lot 77. The best batch the dealer ever had.")),
    I("q_final_notice", "Final Notice", "Quest", 0, [], "1x1", 1, 0, 0, Q("Questitem · wird bei Annahme ausgegeben", "A letter in block capitals. It ends with a date.")),
    I("q_captain_iou", "Captain's IOU", "Quest", 2, ["Intel"], "1x1", 1, 0, 0, Q("Questitem · Suburbs, Sunset Heights (Villa Safe Code)", "Eight hundred guns, one signature, no payment.")),
    I("q_red_notebook", "Red Notebook", "Quest", 3, ["Intel"], "1x1", 1, 0, 0, Q("Questitem · Suburbs, Sunset Heights, Villa", "Every name the Captain ever owed. The last page says Smelter.")),
    I("q_patrol_plan", "Patrol Plan", "Quest", 1, ["Intel"], "1x1", 1, 0, 0, Q("Questitem · Suburbs, Supermarkt-Büro (Office Key)", "Who walks where, and when they change shifts.")),
    I("q_cooler_box", "Cooler Box", "Quest", 2, ["Medical"], "2x2", 1, 0, 0, Q("Questitem · Suburbs, Kühlschrank, verdirbt 4 min nach dem Aufheben", "Samples on ice. The ice does not last.")),
    I("q_medical_reserve", "Medical Reserve Case", "Quest", 3, ["Medical"], "2x1", 1, 0, 0, Q("Questitem · Suburbs, Sunset Heights, Villa", "A locked case with a red cross, kept like a treasure.")),
    I("q_foreman_dispatch", "Foreman's Dispatch", "Quest", 2, ["Intel"], "1x1", 3, 0, 0, Q("Questitem · je ein Fund pro Map (3 Stück)", "Orders signed with a rivet-head stamp. Same hand every time.")),
    I("q_stolen_list", "Ledger of Stolen Goods", "Quest", 3, ["Intel"], "1x1", 1, 0, 0, Q("Questitem · Industrial, Foreman-Büro (Smelter Vault Keycard)", "Everything the raiders took from the camp, and who bought it.")),
    I("q_harvest_log", "Harvest Log", "Quest", 1, ["Intel"], "1x1", 1, 0, 0, Q("Questitem · Harvest Fields", "Twelve names. Eleven are crossed out with a ruler.")),
    I("q_whetstone", "Worn Whetstone", "Quest", 2, [], "1x1", 1, 0, 0, Q("Questitem · Harvest Fields", "Thin as a coin. Somebody uses it every day.")),
    I("q_combine_box", "Combine Control Box", "Quest", 1, [], "2x1", 1, 0, 0, Q("Questitem · Harvest Fields", "A note inside the lid: Drive until the field is empty. L."))
  );

  const R = (out, n, st, lvl, inp, coins, min, bp) => ({ out, n, st, lvl, in: inp, coins, min, bp });
  E.recipes.push(
    R("optic_lens", 1, "Workbench", 3, [["binoculars", 2], ["duct_tape", 1]], 20, 6),
    R("charge_coil", 1, "Workbench", 3, [["copper_wire", 2], ["battery_acid", 1], ["battery_pack", 1]], 15, 6),
    R("composite_plate", 1, "Workbench", 4, [["metal_plate", 3], ["fabric_roll", 2], ["thermite_powder", 1]], 60, 20),
    R("rush_soda", 1, "Workbench", 1, [["sugar", 1], ["water_bottle", 1]], 5, 1),
    R("mre", 1, "Workbench", 2, [["canned_beans", 1], ["jerky", 1], ["salt", 1], ["sugar", 1]], 5, 2),
    R("healing_salve", 1, "Workbench", 2, [["antiseptic", 1], ["medical_tape", 1]], 5, 2),
    R("trauma_kit", 1, "Workbench", 3, [["surgical_kit", 1], ["bandage", 2]], 20, 5),
    R("combat_stim", 1, "Workbench", 3, [["syringe", 1], ["saltpeter", 1], ["antiseptic", 1]], 20, 5),
    R("scav_stim", 1, "Workbench", 3, [["syringe", 1], ["coffee_tin", 1]], 20, 5),
    R("nightshade", 1, "Workbench", 3, [["syringe", 1], ["seed_packets", 1], ["sugar", 1]], 20, 5),
    R("shadow_stim", 1, "Workbench", 4, [["syringe", 2], ["nightshade", 1], ["saline", 1]], 60, 12),
    R("iron_stim", 1, "Workbench", 4, [["syringe", 2], ["saline", 2], ["antibiotics", 1]], 60, 12),
    R("noise_maker", 2, "Workbench", 1, [["tin_can", 2], ["battery_pack", 1]], 5, 1),
    R("fire_bottle", 2, "Workbench", 1, [["diesel_jug", 1], ["cloth", 2], ["matchbox", 1]], 5, 1, "bp_molotov"),
    R("bear_trap", 1, "Workbench", 2, [["metal", 4], ["rusty_bolts", 2]], 10, 3),
    R("smoke_grenade", 2, "Workbench", 2, [["saltpeter", 1], ["sugar", 1], ["tin_can", 2]], 10, 3),
    R("flashbang", 2, "Weapon Forge", 2, [["gunpowder", 1], ["battery_acid", 1], ["tin_can", 2]], 15, 3),
    R("sticky_bomb", 1, "Weapon Forge", 3, [["gunpowder", 1], ["duct_tape", 1], ["metal_plate", 1]], 15, 4),
    R("tripwire_mine", 1, "Weapon Forge", 3, [["gunpowder", 1], ["copper_wire", 1], ["tin_can", 1]], 20, 4, "bp_tripwire"),
    R("cluster_grenade", 1, "Weapon Forge", 4, [["frag_grenade", 2], ["gunpowder", 1], ["metal_plate", 1]], 40, 10),
    R("soda_suppressor", 1, "Workbench", 1, [["tin_can", 2], ["duct_tape", 1]], 5, 1),
    R("tactical_light", 1, "Workbench", 1, [["light_bulb", 1], ["battery_pack", 1]], 5, 1),
    R("padded_stock", 1, "Workbench", 1, [["fabric_roll", 1], ["scrap", 2]], 5, 1),
    R("laser_sight", 1, "Workbench", 2, [["battery_pack", 1], ["light_bulb", 1], ["duct_tape", 1]], 10, 3),
    R("scope_reddot", 1, "Weapon Forge", 2, [["battery_pack", 1], ["light_bulb", 1], ["metal_plate", 1]], 20, 4),
    R("compensator", 1, "Weapon Forge", 2, [["metal_plate", 1], ["gun_parts", 1]], 15, 4),
    R("extended_mag", 1, "Weapon Forge", 2, [["metal_plate", 2], ["rusty_bolts", 1]], 20, 4),
    R("speed_loader", 1, "Weapon Forge", 3, [["gun_parts", 2], ["metal_plate", 2]], 40, 8),
    R("scope_4x", 1, "Weapon Forge", 3, [["optic_lens", 1], ["metal_plate", 2]], 60, 10),
    R("suppressor", 1, "Weapon Forge", 3, [["metal_plate", 2], ["gun_parts", 1], ["hand_drill", 1]], 60, 10, "bp_suppressor"),
    R("drum_mag", 1, "Weapon Forge", 4, [["precision_parts", 1], ["metal_plate", 3], ["gun_parts", 1]], 150, 30),
    R("scope_thermal", 1, "Weapon Forge", 5, [["optic_lens", 2], ["nv_tube", 1], ["circuit_board", 1]], 200, 45, "bp_thermal"),
    R("gyro_stabilizer", 1, "Weapon Forge", 5, [["power_core", 1], ["precision_parts", 1]], 500, 90),
    R("energy_cell_ap", 20, "Weapon Forge", 3, [["charge_coil", 1], ["battery_pack", 1]], 20, 3),
    R("nail_gun", 1, "Weapon Forge", 1, [["gun_parts", 1], ["battery_pack", 1]], 30, 3),
    R("ammo_nail", 40, "Workbench", 1, [["scrap", 3]], 5, 1),
    R("scrap_crossbow", 1, "Weapon Forge", 2, [["gun_parts", 2], ["rubber_hose", 1], ["fabric_roll", 2]], 80, 8, "bp_crossbow"),
    R("ammo_bolt", 20, "Workbench", 1, [["metal", 2], ["rusty_bolts", 1]], 10, 2),
    R("flare_pistol", 1, "Weapon Forge", 2, [["gun_parts", 2], ["metal_plate", 1]], 80, 8),
    R("ammo_flare", 10, "Weapon Forge", 2, [["gunpowder", 1], ["matchbox", 1]], 10, 2),
    R("service_pistol", 1, "Weapon Forge", 2, [["gun_parts", 3], ["metal_plate", 1]], 150, 10),
    R("pump_shotgun", 1, "Weapon Forge", 3, [["gun_parts", 4], ["metal_plate", 2], ["pipe_wrench", 1]], 500, 25),
    R("ammo_shell", 20, "Weapon Forge", 2, [["gunpowder", 1], ["scrap", 4]], 10, 2),
    R("ammo_slug", 20, "Weapon Forge", 3, [["gunpowder", 1], ["metal_plate", 1]], 15, 3),
    R("burst_carbine", 1, "Weapon Forge", 3, [["gun_parts", 4], ["wiring_harness", 1], ["metal_plate", 1]], 700, 30),
    R("breacher", 1, "Weapon Forge", 4, [["precision_parts", 2], ["gun_parts", 4], ["metal_plate", 2]], 1500, 60),
    R("dust_torch", 1, "Weapon Forge", 4, [["propane_tank", 1], ["precision_parts", 2], ["rubber_hose", 2], ["fuel_canister", 1]], 1200, 60),
    R("ammo_fuel", 20, "Workbench", 3, [["diesel_jug", 1]], 10, 2),
    R("longshot", 1, "Weapon Forge", 5, [["precision_parts", 3], ["optic_lens", 1], ["gun_parts", 4]], 4000, 180, "bp_longshot"),
    R("ammo_50", 10, "Weapon Forge", 4, [["gunpowder", 2], ["metal_plate", 1]], 30, 5),
    R("padded_jacket", 1, "Armor Forge", 1, [["fabric_roll", 2]], 20, 3),
    R("sneakers", 1, "Armor Forge", 1, [["fabric_roll", 1], ["rubber_hose", 1]], 10, 2),
    R("biker_helmet", 1, "Armor Forge", 1, [["metal_plate", 2], ["fabric_roll", 1]], 60, 5),
    R("kevlar_vest", 1, "Armor Forge", 2, [["fabric_roll", 3], ["metal_plate", 2], ["sewing_kit", 1]], 120, 10),
    R("gas_mask", 1, "Armor Forge", 3, [["optic_lens", 1], ["rubber_hose", 2], ["fabric_roll", 1]], 200, 15),
    R("ghillie_poncho", 1, "Armor Forge", 3, [["fabric_roll", 6], ["sewing_kit", 2], ["seed_packets", 1]], 250, 20, "bp_ghillie"),
    R("silent_soles", 1, "Armor Forge", 3, [["fabric_roll", 2], ["rubber_hose", 2], ["sewing_kit", 1]], 300, 15),
    R("night_ops_helmet", 1, "Armor Forge", 4, [["composite_plate", 1], ["nv_tube", 1], ["wiring_harness", 1]], 900, 60),
    R("assault_rig", 1, "Armor Forge", 4, [["composite_plate", 2], ["fabric_roll", 3], ["sewing_kit", 1]], 1000, 60, "bp_assault_rig"),
    R("sling_bag", 1, "Armor Forge", 1, [["fabric_roll", 2]], 10, 2),
    R("tactical_pack", 1, "Armor Forge", 3, [["fabric_roll", 5], ["sewing_kit", 2], ["metal_plate", 2]], 300, 20),
    R("military_ruck", 1, "Armor Forge", 4, [["fabric_roll", 8], ["sewing_kit", 3], ["composite_plate", 1]], 900, 60),
    R("mule_frame", 1, "Armor Forge", 5, [["composite_plate", 2], ["fabric_roll", 10], ["precision_parts", 1]], 2500, 150, "bp_mule_frame")
  );

  const B = (t, lvl, out, n, pay, limit, special) => ({ t, lvl, out, n, pay, st: S, limit, special });
  E.barters.push(
    B("quartermaster", 1, "canned_beans", 4, [["cigarettes", 2]]),
    B("quartermaster", 1, "noise_maker", 3, [["tin_can", 3], ["light_bulb", 1], ["soap", 1]]),
    B("quartermaster", 2, "rush_soda", 2, [["sugar", 1], ["cigarettes", 2]]),
    B("quartermaster", 2, "healing_salve", 2, [["saline", 1], ["medical_tape", 1], ["soap", 1]]),
    B("quartermaster", 3, "antibiotics", 1, [["saline", 1], ["syringe", 2]]),
    B("quartermaster", 3, "trauma_kit", 1, [["surgical_kit", 1]]),
    B("quartermaster", 4, "iron_stim", 1, [["defibrillator", 1]], 2),
    B("weapon_dealer", 1, "ammo_nail", 60, [["rusty_bolts", 2]]),
    B("weapon_dealer", 2, "scrap_crossbow", 1, [["hand_drill", 1], ["rubber_hose", 2], ["fabric_roll", 2]]),
    B("weapon_dealer", 2, "ammo_shell", 20, [["saltpeter", 1], ["oil_can", 1]]),
    B("weapon_dealer", 3, "suppressor", 1, [["hand_drill", 1], ["pipe_wrench", 1], ["metal_plate", 1], ["oil_can", 2]]),
    B("weapon_dealer", 3, "pump_shotgun", 1, [["toolkit", 1], ["gun_parts", 5], ["oil_can", 2], ["diesel_jug", 1]]),
    B("weapon_dealer", 4, "longshot", 1, [["jeweled_egg", 1], ["gold_bar", 1], ["precision_parts", 3]], 1),
    B("weapon_dealer", 5, "drum_mag", 1, [["precision_parts", 1], ["hand_drill", 1], ["oil_can", 1]], 2),
    B("armor_dealer", 1, "sneakers", 1, [["rubber_hose", 1], ["sewing_kit", 1]]),
    B("armor_dealer", 1, "sling_bag", 1, [["fabric_roll", 1]]),
    B("armor_dealer", 2, "kevlar_vest", 1, [["fabric_roll", 4], ["sewing_kit", 2]]),
    B("armor_dealer", 2, "biker_helmet", 1, [["metal_plate", 2], ["oil_can", 1], ["duct_tape", 1]]),
    B("armor_dealer", 3, "gas_mask", 1, [["gas_analyzer", 1]]),
    B("armor_dealer", 3, "ghillie_poncho", 1, [["fabric_roll", 7], ["seed_packets", 4], ["sewing_kit", 2]]),
    B("armor_dealer", 3, "tactical_pack", 1, [["composite_plate", 1], ["fabric_roll", 2]]),
    B("armor_dealer", 4, "assault_rig", 1, [["composite_plate", 4], ["fabric_roll", 2]], 1),
    B("armor_dealer", 4, "military_ruck", 1, [["composite_plate", 3], ["fabric_roll", 4]], 1),
    B("armor_dealer", 4, "exo_greaves", 1, [["fusion_cell", 1], ["composite_plate", 2], ["power_core", 1], ["solar_panel", 1]], 1),
    B("scrap_dealer", 1, "duct_tape", 2, [["cigarettes", 2]]),
    B("scrap_dealer", 2, "fire_bottle", 2, [["diesel_jug", 1], ["matchbox", 1]]),
    B("scrap_dealer", 2, "seed_packets", 1, [["sugar", 1], ["salt", 1], ["soap", 1]]),
    B("scrap_dealer", 3, "lockpick_set", 1, [["screwdriver_set", 1], ["rusty_bolts", 2], ["pipe_wrench", 1]]),
    B("scrap_dealer", 3, "thermite_powder", 1, [["battery_acid", 2], ["saltpeter", 2], ["metal", 1], ["bleach", 1]]),
    B("scrap_dealer", 4, "solar_panel", 1, [["circuit_board", 3], ["car_battery", 1]], 1),
    B("scrap_dealer", 4, "jeweled_egg", 1, [["gold_bar", 1], ["pearl_necklace", 1], ["tin_robot", 1], ["silver_cutlery", 1], ["comic_book", 1]], 1),
    B("caravan", 1, "juggernaut_helm", 1, [["captain_signet", 1], ["composite_plate", 2]], 1),
    B("caravan", 1, "juggernaut_suit", 1, [["warlord_crown", 1], ["composite_plate", 1], ["toolkit", 1]], 1),
    B("caravan", 1, "stash_map_industrial", 1, [["raider_ledger", 1], ["encrypted_phone", 1]], 1),
    B("caravan", 1, "bp_longshot", 1, [["survey_drive", 1], ["encrypted_phone", 1], ["raider_ledger", 1]], 1),
    B("caravan", 1, "bp_mule_frame", 1, [["raider_ledger", 2], ["survey_drive", 1]], 1),
    B("caravan", 1, "phoenix_shot", 1, [["defibrillator", 1], ["raider_ledger", 1], ["saline", 1]], 1)
  );

  E.dismantle.push(
    { item: "hand_drill", out: [["metal", 2], ["copper_wire", 1]] },
    { item: "solar_panel", out: [["circuit_board", 2]] },
    { item: "defibrillator", out: [["car_battery", 1], ["circuit_board", 1]] },
    { item: "transmitter", out: [["copper_wire", 1], ["battery_pack", 1]] },
    { item: "toolkit", out: [["pipe_wrench", 1], ["screwdriver_set", 1], ["hand_drill", 1]] },
    { item: "encrypted_phone", out: [["battery_pack", 1], ["copper_wire", 1]] },
    { item: "propane_tank", out: [["metal", 6]] },
    { item: "binoculars", out: [["metal", 1], ["screwdriver_set", 1]] }
  );

  E.collections.push(
    { id: "collector", name: "Collector's Shelf", need: ["vinyl_record", "comic_book", "tin_robot", "old_painting", "jeweled_egg"], bonus: "Storage +1 Spalte (6 Zellen)" },
    { id: "pantry", name: "Survivalist's Pantry", need: ["water_bottle", "canned_beans", "jerky", "mre", "salt", "sugar"], bonus: "Essen heilt 25 % mehr" },
    { id: "gunsmith", name: "Gunsmith's Rack", need: ["nail_gun", "service_pistol", "flare_pistol", "scrap_crossbow", "pump_shotgun"], bonus: "+5 % Waffenschaden" },
    { id: "locksmith", name: "Locksmith's Board", need: ["lockpick_set", "valeria_barn_key", "suburbs_office_key", "industrial_locker_key"], bonus: "Neue Schlüssel bekommen +5 Nutzungen" }
  );

  // Weapons, armor and throwables that are in the game with their own builder (gen-cs.js writes them as EconomyContent.Gear):
  // [id, item that lends icon and model while the own files are missing]
  E.gear = [
    ["nail_gun", "hand_cannon"], ["dust_torch", "grinder_lmg"], ["rivet_cannon", "rail_gun"], ["storm_coil", "tesla_scatter"],
    ["scrap_launcher", "sawed_off"], ["welding_mask", "work_helmet"], ["fire_bottle", "frag_grenade"], ["shock_grenade", "frag_grenade"]
  ];
  // Built by Dustline > Build Gadgets with the numbers of Assets/_Project/Scripts/Economy/GadgetPlan.cs (same prices as here).
  E.gadgets = ["noise_maker", "smoke_grenade", "flashbang", "sticky_bomb", "tripwire_mine", "soda_suppressor", "suppressor", "suppressor_long",
    "scope_holo", "scope_3x", "scope_6x", "scope_thermal"];
  // Built by Dustline > Build Blueprints with the numbers of Assets/_Project/Scripts/Economy/BlueprintPlan.cs (same prices as here).
  E.blueprints = E.items.filter(i => i.cat === "Blueprint").map(i => i.id);
  // Loot tables that hold this gear: [table, item, percent of the table's ordinary weight]. The loot tiers find it by rarity.
  E.gearLoot = [
    ["Loot_Toolbox", "nail_gun", 4], ["Loot_WeaponCase", "nail_gun", 8],
    ["Loot_SupplyCrate", "fire_bottle", 3], ["Loot_WeaponCase", "fire_bottle", 5], ["Loot_DuffelBag", "fire_bottle", 3], ["Loot_CorpseRaider", "fire_bottle", 4],
    ["Loot_WeaponCase", "shock_grenade", 4], ["Loot_DuffelBag", "shock_grenade", 2], ["Loot_CorpseCaptain", "shock_grenade", 6]
  ];

  E.containers.push(
    { name: "Safe (verschlossen)", tags: ["Valuable", "Intel"], barter: 60 },
    { name: "Pharmacy Shelf", tags: ["Medical", "Chemical"], barter: 40 },
    { name: "Fridge", tags: ["Household"], barter: 30 },
    { name: "Tool Rack", tags: ["Tools", "Fuel"], barter: 60 },
    { name: "Cash Register", tags: ["Valuable"], barter: 50 },
    { name: "Jacket", tags: ["Household", "Valuable"], barter: 70 },
    { name: "Military Crate (verschlossen)", tags: ["Chemical", "Tools"], barter: 20 },
    { name: "Server Rack", tags: ["Electric", "Intel"], barter: 65 }
  );

  // Collection bonuses are temporary (Orhan): they hold for 10 raids, then the wall can be filled again.
  E.collectionRaids = 10;

  // Who buys the new kinds
  const T = id => E.traders.find(t => t.id === id);
  T("quartermaster").buys.push("Essen, Stims");
  T("weapon_dealer").buys.push("Mod");
  T("scrap_dealer").buys.push("Key", "Blueprint");

  // Random prefixes on weapons and armor found in raids (never on bought or crafted items)
  E.affixes = [
    { name: "Rusty", fx: "−10 % Schaden oder Schutz", value: 0.7, from: "Common, Uncommon" },
    { name: "Tuned", fx: "+8 % Schaden", value: 1.2, from: "ab Uncommon" },
    { name: "Rapid", fx: "+10 % Feuerrate", value: 1.25, from: "ab Uncommon" },
    { name: "Steady", fx: "−20 % Streuung", value: 1.15, from: "ab Uncommon" },
    { name: "Lightweight", fx: "+6 % Tempo beim Tragen", value: 1.15, from: "ab Uncommon" },
    { name: "Quiet", fx: "−25 % Lärm", value: 1.2, from: "ab Rare" },
    { name: "Reinforced", fx: "+5 Prozentpunkte Schutz (Rüstung)", value: 1.2, from: "ab Rare" },
    { name: "Masterwork", fx: "zwei Präfixe zugleich", value: 1.6, from: "ab Epic" }
  ];
  E.affixChance = [0, 15, 25, 40, 60, 0];

  // Systems the new items need. state: "da", "teilweise", "fehlt"
  E.mechanics = [
    { name: "Effekte (Buffs über Zeit)", state: "teilweise", need: "Essen, Stims, Phoenix Shot, Rüstungs-Spezialwerte", note: "Heilen gibt es, Effekte mit Dauer fehlen. Eine `StatusEffects`-Liste am Spieler deckt alles ab." },
    { name: "Waffenmods", state: "teilweise", need: "14 Mods in 5 Slots", note: "Visier-Icons liegen bereit. Mods ändern Werte der WeaponDefinition beim Ausrüsten." },
    { name: "Neue Munitionsarten", state: "teilweise", need: "Nails, Bolts, Shells, Flares, Fuel, .50", note: "AmmoType um 6 Werte erweitern, am Ende anhängen." },
    { name: "Schlüssel und Schlösser", state: "fehlt", need: "9 Schlüssel, Lockpick", note: "Verschlossene Türen und Container mit Schloss-Stufe. Schlüssel zeigen ihre Nutzungen (z. B. 20/20) und verschwinden bei 0. Nutzungen nach Seltenheit: Common und Uncommon 20, Rare 15, Epic 10, Legendary 5, Lockpick 10. Stash-Karten bleiben einmalig." },
    { name: "Stash-Karten", state: "fehlt", need: "3 Karten", note: "Merkt sich im Spielstand ein verstecktes Lager für den nächsten Raid auf der Map." },
    { name: "Baupläne", state: "da", need: "10 Baupläne", note: "Lernen verbraucht das Item, das Rezept bleibt im Spielstand. Händler-Ränge schalten weiter normal frei." },
    { name: "Fallen und Lärm-Items", state: "teilweise", need: "Noise Maker, Bear Trap, Tripwire", note: "NoiseBus ist da. Fallen sind abgelegte Objekte mit Auslöser." },
    { name: "Feuer, Rauch, Blenden", state: "teilweise", need: "Molotov, Smoke, Flashbang, Flare, Dust Torch", note: "Granaten-System ist da, braucht Flächeneffekte." },
    { name: "Tarnung und Lärm an Rüstung", state: "teilweise", need: "Ghillie, Silent Soles, Shadow Stim", note: "Haken `RangedEnemy.DetectionScale` ist da." },
    { name: "Präfixe (beschlossen)", state: "fehlt", need: "alle Waffen und Rüstungen aus Raids", note: "Präfix wird beim Fund gewürfelt und im Spielstand am Item gespeichert." },
    { name: "Boss-Unikate", state: "teilweise", need: "8 Unique-Items", note: "Bosse und Leichen-Loot sind da, Unique-Drops fehlen. Trophäe beim ersten Sieg sicher, danach 25 %; Boss-Waffen, -Rüstung und Moonshine 5 % je Sieg." }
  ];
})(ECON);

// more goods, gear and supplies
if (typeof require !== "undefined") require("./data3.js");
