// More goods, gear and supplies. Appends to ECON from data.js and data2.js (loaded at the end of data2.js).
// Everything listed here is in the game: barter goods and valuables like all others (Build Economy Content), gear and
// supplies with their numbers in E.wear and E.supplies (Dustline > Build Gear and Supplies).
(function (E) {
  const S = "neu";
  const I = (id, name, cat, r, tags, size, stack, sell, buy, d) => ({ id, name, cat, r, tags, size, stack, sell, buy, status: S, d });
  const byId = id => E.items.find(i => i.id === id);

  // The parts for the workbench can be found and traded too. comp keeps them apart in the documents.
  E.items.filter(i => i.cat === "Component").forEach(i => { i.cat = "Barter"; i.comp = true; });

  E.items.push(
    // ---- Barter goods ----
    I("dead_flashlight", "Dead Flashlight", "Barter", 0, ["Electric"], "1x1", 5, 4, 12, "Three batteries, no light. Someone will fix it. Not you."),
    I("padlock", "Padlock", "Barter", 0, ["Tools"], "1x1", 10, 5, 15, "Locked. The key left town before you did."),
    I("paint_can", "Paint Can", "Barter", 0, ["Household", "Chemical"], "1x1", 5, 5, 15, "Barn red. Everything else out here is already rust red."),
    I("rope_coil", "Rope Coil", "Barter", 0, ["Tools"], "1x1", 5, 6, 18, "Ten metres of not falling down."),
    I("hammer", "Claw Hammer", "Barter", 0, ["Tools"], "1x2", 3, 7, 21, "Fixes most things. Breaks the rest."),
    I("video_tape", "Video Tape", "Barter", 1, ["Household", "Intel"], "1x1", 5, 14, 0, "The label says HOLIDAY. The camera saw more than that."),
    I("alarm_clock", "Alarm Clock", "Barter", 1, ["Household", "Electric"], "1x1", 3, 17, 0, "Still goes off at six. Nobody has a job."),
    I("pill_bottle", "Pill Bottle", "Barter", 1, ["Medical"], "1x1", 10, 18, 0, "Take two with water. The rest of the label is gone."),
    I("thermos", "Steel Thermos", "Barter", 1, ["Household"], "1x2", 3, 19, 0, "Keeps coffee hot and secrets dry."),
    I("engine_piston", "Engine Piston", "Barter", 1, ["Tools", "Fuel"], "1x1", 3, 21, 0, "One of eight. The other seven are somebody else's problem."),
    I("walkie_talkie", "Walkie-Talkie", "Barter", 1, ["Electric", "Intel"], "1x1", 3, 24, 0, "Half of a pair. The other half answers sometimes."),
    I("stethoscope", "Stethoscope", "Barter", 2, ["Medical"], "1x1", 3, 56, 0, "Hears a heartbeat through a jacket. Or a tumbler in a safe."),
    I("map_case", "Officer's Map Case", "Barter", 2, ["Intel"], "1x2", 2, 62, 0, "Rolled maps with other people's plans on them."),
    I("geiger_counter", "Geiger Counter", "Barter", 2, ["Electric"], "1x1", 1, 72, 0, "It clicks. That is all you want to know."),
    I("microscope", "Lab Microscope", "Barter", 3, ["Medical", "Tools"], "2x2", 1, 190, 0, "Makes small problems look big."),
    I("pocket_generator", "Pocket Generator", "Barter", 3, ["Fuel", "Electric"], "2x2", 1, 225, 0, "You need large pockets."),
    I("satellite_receiver", "Satellite Receiver", "Barter", 4, ["Electric", "Intel"], "2x2", 1, 500, 0, "Something up there is still sending."),

    // ---- Valuables ----
    I("lucky_dice", "Lucky Dice", "Valuable", 0, ["Valuable"], "1x1", 5, 7, 0, "They always roll seven. Do not ask."),
    I("snow_globe", "Snow Globe", "Valuable", 0, ["Valuable", "Household"], "1x1", 3, 9, 0, "The only snow the Dustline has seen in years."),
    I("bowling_trophy", "Bowling Trophy", "Valuable", 0, ["Valuable", "Household"], "1x2", 1, 11, 0, "Second place, 1998. Still counts."),
    I("perfume_bottle", "Perfume Bottle", "Valuable", 1, ["Valuable", "Chemical"], "1x1", 3, 28, 0, "One spray left. Raiders could use it."),
    I("gold_tooth", "Gold Tooth", "Valuable", 1, ["Valuable"], "1x1", 5, 34, 0, "You did not pull it. You only found it."),
    I("brass_compass", "Brass Compass", "Valuable", 1, ["Valuable", "Tools"], "1x1", 3, 36, 0, "Points north. Or at the nearest trouble."),
    I("silver_coins", "Roll of Silver Coins", "Valuable", 1, ["Valuable"], "1x1", 5, 38, 0, "Real silver from a country that is not there any more."),
    I("vintage_camera", "Vintage Camera", "Valuable", 2, ["Valuable", "Electric"], "1x1", 2, 88, 0, "One picture left on the film. Make it a good one."),
    I("war_medal", "War Medal", "Valuable", 2, ["Valuable", "Intel"], "1x1", 3, 100, 0, "For bravery. The name on the back is scratched out."),
    I("music_box", "Music Box", "Valuable", 2, ["Valuable"], "1x1", 2, 115, 0, "Plays four notes too slowly. Everyone stops to listen."),
    I("golden_duck", "Golden Duck", "Valuable", 3, ["Valuable"], "1x1", 1, 240, 0, "Solid gold. It still squeaks, if you believe hard enough."),
    I("ruby_brooch", "Ruby Brooch", "Valuable", 3, ["Valuable"], "1x1", 3, 270, 0, "Red as a raider flag, and worth more than the raiders."),
    I("marble_bust", "Marble Bust", "Valuable", 3, ["Valuable"], "2x2", 1, 320, 0, "Some mayor. He looks disappointed in you."),
    I("crystal_skull", "Crystal Skull", "Valuable", 4, ["Valuable"], "2x2", 1, 760, 0, "It smiles at everyone who carries it. That is not a good sign."),

    // ---- Gear that data2.js did not plan ----
    I("windbreaker", "Dust Windbreaker", "Equipment", 1, [], "2x2", 1, 60, 240, "Too thin for bullets. Too light to mind."),
    I("scav_goggles", "Scavenger Goggles", "Equipment", 1, ["Tools"], "2x2", 1, 50, 200, "A lamp and two lenses. Nothing hides in a drawer any more."),
    I("scav_coat", "Scavenger Coat", "Equipment", 2, [], "2x2", 1, 170, 680, "Eleven pockets. Ten of them have a hole."),
    I("medic_vest", "Medic Vest", "Equipment", 2, ["Medical"], "2x2", 1, 185, 740, "White once. Everything you need is on the left side."),
    I("juggernaut_boots", "Juggernaut Boots", "Equipment", 4, [], "2x2", 1, 1450, 0, "Every step is a statement. A slow one.")
  );

  // Texts that promised something else than the game does.
  Object.assign(byId("sneakers"), { d: "Laces optional. Running is not." });
  Object.assign(byId("mule_frame"), { d: "Carry the whole town home. Slowly." });

  // Gear that is worn. armor: share of damage, look: part of the character model (GearLooks), color: its main color,
  // lend: item whose world model lies on the ground, carry: backpack grid, mods: what it does besides (percent points,
  // dodge in seconds). Positive is always good for the player.
  E.wear = {
    padded_jacket: { slot: "Body", armor: 0.08, look: "Gear_Vest_Jacket", color: "#8A5A34", lend: "scrap_vest", mods: { noise: 5 } },
    windbreaker: { slot: "Body", armor: 0.04, look: "Gear_Vest_Jacket", color: "#2F8C86", lend: "scrap_vest", mods: { speed: 6 } },
    kevlar_vest: { slot: "Body", armor: 0.16, look: "Gear_Vest_Police", color: "#5B6470", lend: "scrap_vest", mods: { reload: 5 } },
    scav_coat: { slot: "Body", armor: 0.10, look: "Gear_Vest_Coat", color: "#8C7A52", lend: "scrap_vest", mods: { search: 15 } },
    medic_vest: { slot: "Body", armor: 0.15, look: "Gear_Vest_Medic", color: "#D8D6CC", lend: "scrap_vest", mods: { healing: 25 } },
    ghillie_poncho: { slot: "Body", armor: 0.06, look: "Gear_Vest_Poncho", color: "#5E6E34", lend: "scrap_vest", mods: { noise: 25, spread: 8 } },
    assault_rig: { slot: "Body", armor: 0.26, look: "Gear_Vest_Plate", color: "#3A3F45", lend: "scrap_vest", mods: { reload: 15, speed: -3 } },
    juggernaut_suit: { slot: "Body", armor: 0.40, look: "Gear_Vest_Heavy", color: "#7A5A2E", lend: "scrap_vest", mods: { speed: -12, noise: -15, dodge: -0.5 } },

    biker_helmet: { slot: "Head", armor: 0.10, look: "Gear_Helm_Biker", color: "#A8352C", lend: "work_helmet", mods: { dodge: 0.2 } },
    scav_goggles: { slot: "Head", armor: 0.05, look: "Gear_Helm_Scav", color: "#7B5B38", lend: "work_helmet", mods: { search: 20 } },
    gas_mask: { slot: "Head", armor: 0.08, look: "Gear_Helm_Gas", color: "#4E5A3C", lend: "work_helmet", mods: { healing: 15 } },
    night_ops_helmet: { slot: "Head", armor: 0.18, look: "Gear_Helm_Night", color: "#39423A", lend: "work_helmet", mods: { spread: 12, noise: 10 } },
    juggernaut_helm: { slot: "Head", armor: 0.25, look: "Gear_Helm_Jugg", color: "#7A5A2E", lend: "work_helmet", mods: { speed: -5, search: -10 } },

    sneakers: { slot: "Feet", armor: 0.02, look: "Gear_Boots_Runner", color: "#B8443A", lend: "trail_boots", mods: { speed: 5 } },
    silent_soles: { slot: "Feet", armor: 0.04, look: "Gear_Boots_Trail", color: "#4A4652", lend: "trail_boots", mods: { noise: 20 } },
    exo_greaves: { slot: "Feet", armor: 0.10, look: "Gear_Boots_Exo", color: "#C98F2B", lend: "trail_boots", mods: { speed: 8, dodge: 0.6 } },
    juggernaut_boots: { slot: "Feet", armor: 0.18, look: "Gear_Boots_Heavy", color: "#7A5A2E", lend: "trail_boots", mods: { speed: -6, noise: -10 } },

    sling_bag: { slot: "Backpack", armor: 0, look: "Backpack_Sling", color: "#6E4A6B", lend: "pack_small", carry: [6, 3], mods: { speed: 3 } },
    tactical_pack: { slot: "Backpack", armor: 0, look: "Backpack_Scout", color: "#3C4048", lend: "pack_scout", carry: [6, 6], mods: { reload: 8 } },
    military_ruck: { slot: "Backpack", armor: 0, look: "Backpack_Big", color: "#7D6B45", lend: "pack_big", carry: [6, 8], mods: { speed: -4 } },
    mule_frame: { slot: "Backpack", armor: 0, look: "Backpack_Mule", color: "#8A4B2A", lend: "pack_big", carry: [7, 8], mods: { speed: -8, dodge: -0.3 } }
  };

  // What the gear that was there before does now. Armor, price and look stay as they are.
  E.wearMods = {
    work_helmet: { search: 5 }, trail_boots: { speed: 2 }, runner_boots: { speed: 7 }, heavy_boots: { speed: -4 },
    plate_carrier: { speed: -3 }, warlord_plate: { speed: -7 }, pack_big: { speed: -2 }
  };

  // Food, medicine and stims. heal: health at once; mods for seconds. lend: world model until there is an own one.
  E.supplies = {
    water_bottle: { heal: 8, lend: "energy_bar" },
    canned_beans: { heal: 12, lend: "energy_bar" },
    jerky: { heal: 18, lend: "energy_bar" },
    rush_soda: { heal: 10, seconds: 45, mods: { speed: 12 }, lend: "energy_bar" },
    mre: { heal: 45, seconds: 60, mods: { armor: 10 }, lend: "medkit" },
    healing_salve: { heal: 35, lend: "painkillers" },
    antibiotics: { heal: 55, seconds: 180, mods: { healing: 25 }, lend: "painkillers" },
    trauma_kit: { heal: 120, lend: "medkit" },
    scav_stim: { heal: 5, seconds: 90, mods: { search: 40 }, lend: "adrenaline" },
    focus_stim: { heal: 5, seconds: 30, mods: { spread: 40 }, lend: "adrenaline" },
    combat_stim: { heal: 5, seconds: 30, mods: { damage: 15, reload: 10 }, lend: "adrenaline" },
    shadow_stim: { heal: 10, seconds: 45, mods: { noise: 50, speed: 5 }, lend: "adrenaline" },
    iron_stim: { heal: 15, seconds: 30, mods: { armor: 25, speed: -5 }, lend: "adrenaline" }
  };

  // Where the gear and the supplies are sold for coins: [stock, trader level, items].
  E.shelves = [
    ["Quartermaster", 1, ["water_bottle", "canned_beans", "jerky"]],
    ["Quartermaster", 2, ["rush_soda", "mre", "healing_salve"]],
    ["Quartermaster", 3, ["antibiotics", "trauma_kit"]],
    ["ArmorDealer", 1, ["padded_jacket", "sneakers", "sling_bag"]],
    ["ArmorDealer", 2, ["biker_helmet", "kevlar_vest", "windbreaker", "scav_goggles"]],
    ["ArmorDealer", 3, ["gas_mask", "ghillie_poncho", "silent_soles", "tactical_pack", "scav_coat", "medic_vest"]],
    ["ArmorDealer", 4, ["night_ops_helmet", "assault_rig", "military_ruck"]]
  ];

  // Loot tables: { table: { item: percent of the table's ordinary weight } }. From Uncommon on the loot tiers hold them too.
  E.wearLoot = {
    Loot_SupplyCrate: { water_bottle: 6, canned_beans: 6, jerky: 4, rush_soda: 3, mre: 2, sling_bag: 1 },
    Loot_Toolbox: { scav_goggles: 1, biker_helmet: 1 },
    Loot_Suitcase: { sneakers: 3, padded_jacket: 3, sling_bag: 2, windbreaker: 2, water_bottle: 2, scav_coat: 1 },
    Loot_WeaponCase: { focus_stim: 2, combat_stim: 2, kevlar_vest: 2, tactical_pack: 1, assault_rig: 1, night_ops_helmet: 1 },
    Loot_MedicalBox: { healing_salve: 8, antibiotics: 4, trauma_kit: 3, scav_stim: 2, shadow_stim: 1, iron_stim: 1, gas_mask: 1, medic_vest: 1 },
    Loot_DuffelBag: { jerky: 4, canned_beans: 3, rush_soda: 3, mre: 3, padded_jacket: 2, kevlar_vest: 2, biker_helmet: 2, scav_stim: 1, silent_soles: 1, ghillie_poncho: 1 },
    Loot_CorpseScavenger: { water_bottle: 4, jerky: 4, canned_beans: 3, padded_jacket: 2, sneakers: 1, sling_bag: 1, scav_goggles: 1 },
    Loot_CorpseRaider: { jerky: 4, mre: 3, kevlar_vest: 2, biker_helmet: 2, windbreaker: 1, combat_stim: 1 },
    Loot_CorpseWarlord: { iron_stim: 4, military_ruck: 3, juggernaut_helm: 3, juggernaut_boots: 3 },
    Loot_CorpseCaptain: { night_ops_helmet: 4, assault_rig: 4, focus_stim: 4, juggernaut_suit: 3 },
    Loot_CorpseForeman: { iron_stim: 4, juggernaut_suit: 4, mule_frame: 4 },
    Loot_CorpseDynamo: { shadow_stim: 4, exo_greaves: 6 },
    Loot_CorpseCompactor: { iron_stim: 4, juggernaut_boots: 4, mule_frame: 4 }
  };

  const B = (t, lvl, out, n, pay, limit) => ({ t, lvl, out, n, pay, st: S, limit });
  E.barters.push(
    B("quartermaster", 1, "water_bottle", 5, [["thermos", 1]]),
    B("quartermaster", 1, "jerky", 4, [["candle", 1], ["soap", 1], ["alarm_clock", 1]]),
    B("quartermaster", 2, "mre", 2, [["dead_flashlight", 1], ["walkie_talkie", 1], ["paint_can", 2]]),
    B("quartermaster", 3, "scav_stim", 1, [["syringe", 2], ["coffee_tin", 1]]),
    B("quartermaster", 3, "focus_stim", 1, [["pill_bottle", 2], ["antiseptic", 1]]),
    B("quartermaster", 3, "combat_stim", 1, [["syringe", 1], ["saltpeter", 1], ["pill_bottle", 2]]),
    B("quartermaster", 4, "shadow_stim", 2, [["microscope", 1], ["stethoscope", 1]]),
    B("quartermaster", 4, "trauma_kit", 2, [["stethoscope", 2], ["pill_bottle", 1]]),
    B("weapon_dealer", 1, "ammo_pistol", 30, [["padlock", 2]]),
    B("weapon_dealer", 2, "ammo_rifle", 30, [["engine_piston", 1], ["hammer", 2]]),
    B("weapon_dealer", 3, "gun_parts", 3, [["engine_piston", 2], ["hammer", 5]]),
    B("weapon_dealer", 4, "precision_parts", 1, [["microscope", 1], ["engine_piston", 1]]),
    B("armor_dealer", 1, "padded_jacket", 1, [["fabric_roll", 1], ["rope_coil", 1]]),
    B("armor_dealer", 2, "windbreaker", 1, [["fabric_roll", 4], ["sewing_kit", 1]]),
    B("armor_dealer", 2, "scav_goggles", 1, [["optic_lens", 1], ["dead_flashlight", 1]]),
    B("armor_dealer", 2, "metal_plate", 2, [["engine_piston", 1], ["padlock", 3], ["hammer", 1], ["rope_coil", 1]]),
    B("armor_dealer", 3, "scav_coat", 1, [["fabric_roll", 6], ["rope_coil", 4], ["map_case", 2]]),
    B("armor_dealer", 3, "medic_vest", 1, [["stethoscope", 2], ["pill_bottle", 3], ["fabric_roll", 3]]),
    B("armor_dealer", 3, "silent_soles", 1, [["fabric_roll", 5], ["rubber_hose", 4], ["sewing_kit", 6]]),
    B("armor_dealer", 4, "night_ops_helmet", 1, [["nv_tube", 1], ["composite_plate", 2]], 1),
    B("armor_dealer", 4, "juggernaut_helm", 1, [["captain_signet", 1], ["composite_plate", 2]], 1),
    B("armor_dealer", 4, "juggernaut_suit", 1, [["warlord_crown", 1], ["composite_plate", 2]], 1),
    B("armor_dealer", 4, "juggernaut_boots", 1, [["compactor_plate", 1], ["metal_plate", 5]], 1),
    B("armor_dealer", 4, "mule_frame", 1, [["foreman_key", 1]], 1),
    B("scrap_dealer", 1, "rope_coil", 2, [["padlock", 1], ["paint_can", 2]]),
    B("scrap_dealer", 2, "battery_pack", 2, [["dead_flashlight", 4], ["alarm_clock", 1], ["walkie_talkie", 1]]),
    B("scrap_dealer", 2, "fabric_roll", 3, [["rope_coil", 4], ["paint_can", 5]]),
    B("scrap_dealer", 3, "encrypted_phone", 1, [["map_case", 1], ["alarm_clock", 1]]),
    B("scrap_dealer", 3, "old_watch", 1, [["silver_coins", 2], ["brass_compass", 1], ["gold_tooth", 1]]),
    B("scrap_dealer", 3, "charge_coil", 1, [["copper_wire", 2], ["alarm_clock", 1], ["walkie_talkie", 1]]),
    B("scrap_dealer", 3, "wiring_harness", 1, [["copper_wire", 3], ["walkie_talkie", 1]]),
    B("scrap_dealer", 4, "golden_duck", 1, [["music_box", 1], ["war_medal", 1], ["perfume_bottle", 2]], 1),
    B("scrap_dealer", 4, "crystal_skull", 1, [["ruby_brooch", 1], ["marble_bust", 1], ["golden_duck", 1], ["snow_globe", 1]], 1),
    B("scrap_dealer", 4, "power_core", 1, [["satellite_receiver", 1], ["geiger_counter", 3]], 1),
    B("scrap_dealer", 4, "fusion_cell", 1, [["pocket_generator", 2], ["geiger_counter", 2]], 1)
  );
})(global.ECON || ECON);
