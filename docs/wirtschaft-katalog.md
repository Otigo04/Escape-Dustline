# Dustline Economy (Artifact als Markdown)
Stand: 2026-12-20. Export des Artifacts https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat). Beide kommen aus denselben Daten, Begründungen und Architektur stehen in `docs/superpowers/specs/2026-12-20-economy-design.md`. Alle Zahlen sind Vorschläge bis zum Balancing. Namen im Spiel englisch, Text deutsch.
Status in den Tabellen: **neu** = neues Item, **geändert** = bestehendes Asset mit neuen Werten, leer = unverändert.

> Stand vor dem 24.12.2026. Preise, Rezepte und Fundorte von Ausrüstung haben sich danach geändert: `docs/analyse-progression.md`, Abschnitt 9, und `Scripts/Economy/ForgeRecipes.cs`.

## Überblick
| Kennzahl | Wert |
| --- | --- |
| Items gesamt | 245 |
| davon neu | 198 |
| Tauschwaren | 61 |
| Rezepte | 88 |
| Barter-Deals neu | 77 |
| Alte Deals, die Geld drucken | 9 von 13 |

### Stufenkette
| Stufe | Was | Woher | Wohin |
| --- | --- | --- | --- |
| 0 Fund | alles im Raid | Container, Leichen, Bosse | Lager |
| 1 Rohstoff und Tauschware | 4 Rohstoffe, Tauschwaren in 9 Tags | Fund, Händler, Tauschbrett, Zerlegen | Verkauf, Barter, Werkbank, Sammlungen |
| 2 Komponente | 10 Bauteile | nur Werkbank | Schmieden, Barter |
| 3 Produkt | Waffen, Rüstung, Rucksäcke, Mods, Munition, Medizin, Granaten | Schmieden, Händler, Barter, Fund | Ausrüsten, Verkauf, Zerlegen |
| 4 Prestige | Legendary und Unique | Bosse, Karawane, Sammlungen | Top-Deals, dauerhafte Boni |
Rückwärts: Zerlegen (40 bis 60 % Wert). Seitwärts: Tauschbrett (3 gleiche Stufe → 1 nächste Stufe, gleicher Tag). Senken: Rezepte, Barter, Sammlungen, Tod im Raid. Veredeln lohnt sich zum Benutzen, nie zum Verkaufen.

### Seltenheit
| Stufe | Name | Farbe | Basiswert | Anteil GDD |
| --- | --- | --- | --- | --- |
| 1 | Common (Gewöhnlich) | #9e9e9e | 6 | 47 % |
| 2 | Uncommon (Ungewöhnlich) | #4ccc4c | 18 | 25 % |
| 3 | Rare (Selten) | #4080f2 | 55 | 15 % |
| 4 | Epic (Episch) | #a64dd9 | 160 | 8 % |
| 5 | Legendary (Legendär) | #ffc733 | 480 | 4 % |
| 6 | Unique (Einzigartig) | #e63333 | 1400 | 1 % |
Verkaufswert = Basiswert × Kategorie-Faktor × Item-Faktor (0,5 bis 2).

### Kategorien und Tags
| Kategorie | Enum | Faktor | Händler-Aufschlag |
| --- | --- | --- | --- |
| Verbrauchsgut | `Consumable` | 0.6 | 2.5× |
| Rohstoff | `Material` | 0.3 | 3× |
| Wertsache | `Valuable` | 1.5 | nicht käuflich |
| Ausrüstung | `Equipment` | 4 | 3.5× |
| Munition | `Ammo` | 0.03 | nicht käuflich |
| Wurfwaffe | `Throwable` | 0.6 | 4× |
| Tauschware (neu) | `Barter` | 1 | 3× |
| Komponente (neu) | `Component` | 1 | nicht käuflich |
| Schlüssel & Karten (neu) | `Key` | 1 | 4× |
| Waffenmod (neu) | `Mod` | 1.5 | 4× |
| Bauplan (neu) | `Blueprint` | 1.2 | nicht käuflich |
| Questitem (neu) | `Quest` | 0 | nicht käuflich |
Tags: Werkzeug (`Tools`), Elektrik (`Electric`), Chemie (`Chemical`), Medizin (`Medical`), Haushalt (`Household`), Treibstoff (`Fuel`), Wertsache (`Valuable`), Info (`Intel`), Trophäe (`Trophy`).

## Item-Katalog

### Verbrauchsgut (5)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Bandage | `bandage` | Common | Medizin | +25 LP | 1x1 | 10 | 5 | 12 |  |
| Energy Bar | `energy_bar` | Common | Haushalt | +15 LP | 1x1 | 10 | 6 | 15 |  |
| Painkillers | `painkillers` | Common | Medizin | +40 LP | 1x1 | 10 | 10 | 25 |  |
| Medkit | `medkit` | Uncommon | Medizin | +70 LP | 2x2 | 5 | 18 | 45 |  |
| Adrenaline Shot | `adrenaline` | Rare | Medizin | +50 LP | 1x1 | 3 | 45 | 140 |  |

### Verbrauchsgut · Boss (1)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Warlord's Moonshine | `warlord_moonshine` | Unique | Haushalt, Trophäe | Volle LP und +20 % Schaden, 60 s | 1x2 | 1 | 840 | – | **neu** |

- *Warlord's Moonshine:* „Brewed in an engine block. Burns twice.“

### Verbrauchsgut · Essen (5)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Bottled Water | `water_bottle` | Common | Haushalt | +10 LP über 10 s | 1x1 | 5 | 3 | 8 | **neu** |
| Canned Beans | `canned_beans` | Common | Haushalt | +12 LP über 10 s | 1x1 | 5 | 4 | 10 | **neu** |
| Dried Jerky | `jerky` | Common | Haushalt | +15 LP über 15 s | 1x1 | 10 | 5 | 12 | **neu** |
| Rush Soda | `rush_soda` | Uncommon | Haushalt | +12 % Tempo, 45 s | 1x1 | 5 | 14 | 35 | **neu** |
| Field Ration | `mre` | Uncommon | Haushalt | +40 LP über 20 s, 10 % Schutz 60 s | 1x1 | 3 | 16 | 40 | **neu** |

- *Bottled Water:* „Clear enough. Mostly.“
- *Canned Beans:* „Cold, salty, perfect.“
- *Dried Jerky:* „Don't ask what animal.“
- *Rush Soda:* „Sugar, caffeine and regret.“
- *Field Ration:* „Army issue. Tastes like duty.“

### Verbrauchsgut · Medizin (3)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Healing Salve | `healing_salve` | Uncommon | Medizin | +30 LP über 30 s | 1x1 | 5 | 12 | 30 | **neu** |
| Antibiotics | `antibiotics` | Rare | Medizin | +15 max. LP bis Raidende | 1x1 | 3 | 40 | 120 | **neu** |
| Trauma Kit | `trauma_kit` | Rare | Medizin | +120 LP in 4 s, stehen bleiben | 2x1 | 2 | 50 | 150 | **neu** |

- *Healing Salve:* „Smells of pine tar and hope.“
- *Antibiotics:* „Finish the whole course. Or don't.“
- *Trauma Kit:* „For the days that go very wrong.“

### Verbrauchsgut · Stim (7)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Scavenger Stim | `scav_stim` | Rare | Medizin, Chemie | Suchen 40 % schneller, 90 s | 1x1 | 3 | 40 | – | **neu** |
| Nightshade Drops | `nightshade` | Rare | Medizin, Chemie | Nachtsicht 120 s | 1x1 | 3 | 42 | – | **neu** |
| Focus Stim | `focus_stim` | Rare | Medizin, Chemie | Streuung −40 %, 30 s | 1x1 | 3 | 45 | – | **neu** |
| Combat Stim | `combat_stim` | Rare | Medizin, Chemie | +15 % Schaden, 30 s | 1x1 | 3 | 48 | – | **neu** |
| Shadow Stim | `shadow_stim` | Epic | Medizin, Chemie | Lärm −50 %, Erkennung −30 %, 45 s | 1x1 | 2 | 110 | – | **neu** |
| Iron Stim | `iron_stim` | Epic | Medizin, Chemie | 25 % Schutz, 30 s | 1x1 | 2 | 120 | – | **neu** |
| Phoenix Shot | `phoenix_shot` | Legendary | Medizin | Einmal pro Raid: statt Tod mit 30 % LP weiter | 1x1 | 1 | 350 | – | **neu** |

- *Scavenger Stim:* „Your fingers move before you think.“
- *Nightshade Drops:* „Pupils like dinner plates.“
- *Focus Stim:* „The world slows down. Your aim doesn't.“
- *Combat Stim:* „Red label. Red mist.“
- *Shadow Stim:* „Become a rumor.“
- *Iron Stim:* „Skin like old leather, for a while.“
- *Phoenix Shot:* „One more chance. Only one.“

### Rohstoff (4)
| Item | id | Seltenheit | Tags | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Scrap | `scrap` | Common | – | 1x1 | 50 | 2 | 6 |  |
| Cloth | `cloth` | Common | – | 1x1 | 50 | 3 | 9 |  |
| Metal | `metal` | Uncommon | – | 1x1 | 50 | 5 | 15 |  |
| Electronics | `electronics` | Rare | Elektrik | 1x1 | 30 | 12 | 40 |  |

### Wertsache (13)
| Item | id | Seltenheit | Tags | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Brass Lighter | `brass_lighter` | Common | Wertsache, Treibstoff | 1x1 | 5 | 8 | – | **neu** |
| Vinyl Record | `vinyl_record` | Common | Wertsache, Haushalt | 2x2 | 3 | 10 | – | **neu** |
| Mint Comic | `comic_book` | Uncommon | Wertsache | 1x1 | 3 | 30 | – | **neu** |
| Silver Cutlery | `silver_cutlery` | Uncommon | Wertsache, Haushalt | 1x2 | 3 | 32 | – | **neu** |
| Silver Locket | `silver_locket` | Uncommon | Wertsache | 1x1 | 5 | 60 → 40 | – | **geändert** |
| Tin Robot Toy | `tin_robot` | Rare | Wertsache | 1x1 | 2 | 85 | – | **neu** |
| Pearl Necklace | `pearl_necklace` | Rare | Wertsache | 1x1 | 3 | 95 | – | **neu** |
| Old Watch | `old_watch` | Rare | Wertsache | 1x1 | 5 | 40 → 110 | – | **geändert** |
| Gold Ring | `gold_ring` | Epic | Wertsache | 1x1 | 5 | 120 → 260 | – | **geändert** |
| Old Painting | `old_painting` | Epic | Wertsache | 3x2 | 1 | 300 | – | **neu** |
| Gold Bar | `gold_bar` | Legendary | Wertsache | 1x1 | 3 | 650 | – | **neu** |
| Cut Diamond | `cut_diamond` | Legendary | Wertsache | 1x1 | 3 | 720 | – | **neu** |
| Jeweled Egg | `jeweled_egg` | Legendary | Wertsache | 2x2 | 1 | 800 | – | **neu** |

- *Brass Lighter:* „Engraved: FOR DAD.“
- *Vinyl Record:* „Side B is scratched. Side A is perfect.“
- *Mint Comic:* „Issue #1. Still in the bag.“
- *Silver Cutlery:* „For dinners nobody hosts anymore.“
- *Tin Robot Toy:* „Wind it up. It still walks.“
- *Pearl Necklace:* „Real pearls. Probably.“
- *Old Painting:* „Too big for your bag. Too good to leave.“
- *Gold Bar:* „Stamped by a bank that no longer exists. Still heavy, still gold.“
- *Cut Diamond:* „Fits in a tooth. Ask the Warlord.“
- *Jeweled Egg:* „Gold, enamel and a tiny clockwork bird.“

### Ausrüstung · Rucksack (7)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sling Bag | `sling_bag` | Common | – | Rucksack 3 × 3 | 2x2 | 1 | 10 | 40 | **neu** |
| Small Pack | `pack_small` | Common | – | – | 2x2 | 1 | 20 | 80 |  |
| Scout Pack | `pack_scout` | Uncommon | – | – | 3x3 | 1 | 50 | 320 → 200 | **geändert** |
| Hauler Pack | `pack_big` | Rare | – | – | 3x3 | 1 | 110 | 800 → 440 | **geändert** |
| Tactical Pack | `tactical_pack` | Rare | – | Rucksack 5 × 5 | 3x3 | 1 | 180 | 720 | **neu** |
| Military Ruck | `military_ruck` | Epic | – | Rucksack 6 × 6 | 3x4 | 1 | 520 | 2000 | **neu** |
| Mule Frame | `mule_frame` | Legendary | – | Rucksack 7 × 7 · −5 % Tempo | 4x4 | 1 | 1500 | – | **neu** |

- *Sling Bag:* „One strap, many dreams.“
- *Tactical Pack:* „MOLLE everything.“
- *Military Ruck:* „Built for marches nobody came back from.“
- *Mule Frame:* „Carry the whole town home.“

### Ausrüstung · Rüstung (22)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Sneakers | `sneakers` | Common | – | Füße · +5 % Tempo | 2x2 | 1 | 12 | 48 | **neu** |
| Padded Jacket | `padded_jacket` | Common | – | Körper · 8 % Schutz | 2x2 | 1 | 18 | 72 | **neu** |
| Work Helmet | `work_helmet` | Common | – | Kopf · 8 % Schutz | 2x2 | 1 | 20 | 180 → 80 | **geändert** |
| Scrap Vest | `scrap_vest` | Common | – | Körper · 12 % Schutz | 2x2 | 1 | 25 | 220 → 100 | **geändert** |
| Trail Boots | `trail_boots` | Uncommon | – | Füße · 5 % Schutz | 2x2 | 1 | 30 | 260 → 120 | **geändert** |
| Biker Helmet | `biker_helmet` | Uncommon | – | Kopf · 10 % Schutz | 2x2 | 1 | 45 | 180 | **neu** |
| Raider Helmet | `raider_helmet` | Uncommon | – | – | 2x2 | 1 | 70 | 420 → 280 | **geändert** |
| Kevlar Vest | `kevlar_vest` | Uncommon | – | Körper · 16 % Schutz | 2x2 | 1 | 75 | 300 | **neu** |
| Dust Runner Boots | `runner_boots` | Uncommon | – | – | 2x2 | 1 | 80 | 520 → 320 | **geändert** |
| Plate Carrier | `plate_carrier` | Rare | – | – | 2x2 | 1 | 120 | 900 → 480 | **geändert** |
| Gas Mask | `gas_mask` | Rare | Chemie | Kopf · 8 % Schutz · −30 % Explosions- und Feuerschaden | 2x2 | 1 | 150 | 600 | **neu** |
| Riot Helmet | `riot_helmet` | Rare | – | – | 2x2 | 1 | 160 | 1100 → 640 | **geändert** |
| Silent Soles | `silent_soles` | Rare | – | Füße · 4 % Schutz · Schritte −40 % Lärm | 2x2 | 1 | 180 | 720 | **neu** |
| Ghillie Poncho | `ghillie_poncho` | Rare | – | Körper · 6 % Schutz · Erkennung −30 % | 2x2 | 1 | 190 | 760 | **neu** |
| Heavy Boots | `heavy_boots` | Rare | – | – | 2x2 | 1 | 200 | 1300 → 800 | **geändert** |
| Night Ops Helmet | `night_ops_helmet` | Epic | Elektrik | Kopf · 18 % Schutz · Nachtsicht eingebaut | 2x2 | 1 | 520 | 2000 | **neu** |
| Assault Rig | `assault_rig` | Epic | – | Körper · 26 % Schutz · +2 Schnellplätze | 2x3 | 1 | 580 | 2300 | **neu** |
| Warlord Plate | `warlord_plate` | Epic | – | – | 2x3 | 1 | 600 | 3800 → 2400 | **geändert** |
| Juggernaut Helmet | `juggernaut_helm` | Legendary | – | Kopf · 25 % Schutz · −5 % Tempo | 2x2 | 1 | 1500 | – | **neu** |
| Exo Greaves | `exo_greaves` | Legendary | Elektrik | Füße · 10 % Schutz · Ausweichen −1 s Abklingzeit | 2x2 | 1 | 1500 | – | **neu** |
| Juggernaut Suit | `juggernaut_suit` | Legendary | – | Körper · 40 % Schutz · −12 % Tempo | 3x3 | 1 | 1600 | – | **neu** |
| Foreman's Welding Mask | `welding_mask` | Unique | Trophäe | Kopf · 30 % Schutz · immun gegen Blenden und Feuer | 2x2 | 1 | 4800 | – | **neu** |

- *Sneakers:* „Laces optional.“
- *Padded Jacket:* „Warm. Sort of protective.“
- *Biker Helmet:* „Stickers included.“
- *Kevlar Vest:* „Police surplus. Holes patched.“
- *Gas Mask:* „Breathe easy. Look terrifying.“
- *Silent Soles:* „Felt-wrapped and smug about it.“
- *Ghillie Poncho:* „You are a bush now.“
- *Night Ops Helmet:* „Own the dark.“
- *Assault Rig:* „Plates, pouches, purpose.“
- *Juggernaut Helmet:* „Visibility: optional.“
- *Exo Greaves:* „Pre-war servos. Post-war attitude.“
- *Juggernaut Suit:* „Walk slowly. Carry nothing small.“
- *Foreman's Welding Mask:* „The last thing many workers saw.“

### Ausrüstung · Waffe (27)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Scrap Pistol | `scrap_pistol` | Common | – | 10 Schaden · 0,45 s · 11 m · 3° | 2x1 | 1 | 10 | – |  |
| Nail Gun | `nail_gun` | Common | Werkzeug | 8 Schaden · 0,3 s · 8 m · leise | 2x1 | 1 | 18 | 70 | **neu** |
| Flare Pistol | `flare_pistol` | Uncommon | – | 20 Schaden + Brand · 1,5 s · leuchtet nachts 20 s | 2x1 | 1 | 70 | 280 | **neu** |
| Service Pistol | `service_pistol` | Uncommon | – | 14 Schaden · 0,3 s · 12 m · 2° | 2x1 | 1 | 75 | 300 | **neu** |
| Scrap Crossbow | `scrap_crossbow` | Uncommon | – | 40 Schaden · 1,4 s · 18 m · lautlos | 3x2 | 1 | 85 | 340 | **neu** |
| Dust Revolver | `dust_revolver` | Uncommon | – | 26 Schaden · 0,80 s · 13 m · 1,5° | 2x1 | 1 | 90 | 380 |  |
| Sawed-Off | `sawed_off` | Uncommon | – | – | 3x1 | 1 | 140 | 420 |  |
| Rattler SMG | `rattler_smg` | Rare | – | 7 Schaden · 0,11 s · 10 m · 8° | 3x2 | 1 | 250 | 750 |  |
| Pump Shotgun | `pump_shotgun` | Rare | – | 9 × 8 Schaden · 0,9 s · 9 m | 4x1 | 1 | 270 | 1000 | **neu** |
| Burst Carbine | `burst_carbine` | Rare | – | 3 × 12 Schaden · 0,6 s · 15 m | 4x1 | 1 | 300 | 1100 | **neu** |
| Hand Cannon | `hand_cannon` | Rare | – | – | 2x1 | 1 | 320 | 950 |  |
| Arc Pistol | `arc_pistol` | Rare | – | – | 2x1 | 1 | 380 | 1150 |  |
| Hunting Rifle | `hunting_rifle` | Epic | – | 48 Schaden · 1,10 s · 21 m · 0,5° | 5x1 | 1 | 600 | 1800 |  |
| Dust Torch | `dust_torch` | Epic | Treibstoff | Flammenstrahl · 6 m · Brand | 4x2 | 1 | 680 | – | **neu** |
| Ridge Carbine | `ridge_dmr` | Epic | – | – | 5x1 | 1 | 700 | 2600 |  |
| Breacher Auto-Shotgun | `breacher` | Epic | – | 8 × 9 Schaden · 0,35 s · 9 m | 4x2 | 1 | 720 | 2800 | **neu** |
| Grinder LMG | `grinder_lmg` | Epic | – | – | 5x2 | 1 | 900 | – |  |
| Tesla Scatter | `tesla_scatter` | Epic | – | – | 4x2 | 1 | 1000 | – |  |
| Plasma Rifle | `plasma_rifle` | Epic | – | – | 4x2 | 1 | 1300 | 5200 |  |
| Dustline AR | `dustline_ar` | Legendary | – | 15 Schaden · 0,14 s · 17 m · 3° | 4x2 | 1 | 1500 | 4500 |  |
| Longshot .50 | `longshot` | Legendary | – | 140 Schaden · 2,2 s · 30 m · 0° | 6x1 | 1 | 1800 | 7000 | **neu** |
| Rail Gun | `rail_gun` | Legendary | – | – | 5x2 | 1 | 2200 | 9000 |  |
| Warlord's Scattergun | `warlord_scattergun` | Unique | Trophäe | 10 × 10 Schaden · 0,8 s · 10 m · Kugeln prallen ab | 4x1 | 1 | 5000 | – | **neu** |
| Captain's Burst Rifle | `captain_burst` | Unique | Trophäe | 3 × 22 Schaden · 0,45 s · 19 m | 4x2 | 1 | 5200 | – | **neu** |
| Dynamo's Storm Coil | `storm_coil` | Unique | Trophäe, Elektrik | 26 Schaden · 0,5 s · 12 m · springt auf 2 weitere Ziele | 4x2 | 1 | 5300 | – | **neu** |
| Compactor's Scrap Launcher | `scrap_launcher` | Unique | Trophäe, Werkzeug | 55 Schaden · 1,1 s · 13 m · Explosion 2,2 m | 5x2 | 1 | 5400 | – | **neu** |
| Foreman's Rivet Cannon | `rivet_cannon` | Unique | Trophäe, Werkzeug | 70 Schaden · 0,7 s · 14 m · durchschlägt | 5x2 | 1 | 5600 | – | **neu** |

- *Nail Gun:* „Construction grade. Destruction ready.“
- *Flare Pistol:* „Light up the night. And him.“
- *Service Pistol:* „Standard issue from a world with standards.“
- *Scrap Crossbow:* „Silent, slow, deadly.“
- *Pump Shotgun:* „Shuck-shuck. Conversation over.“
- *Burst Carbine:* „Three rounds, one opinion.“
- *Dust Torch:* „Bring your own marshmallows.“
- *Breacher Auto-Shotgun:* „Doors are a suggestion.“
- *Longshot .50:* „Reach out and end someone.“
- *Warlord's Scattergun:* „Loaded with bolts, glass and grudges.“
- *Captain's Burst Rifle:* „Engraved: ORDER IS MERCY.“
- *Dynamo's Storm Coil:* „She wore the grid on her back. Now you carry it.“
- *Compactor's Scrap Launcher:* „Everything is ammunition if you press hard enough.“
- *Foreman's Rivet Cannon:* „Built to hold a bridge together.“

### Munition (16)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Pistol Ammo | `ammo_pistol` | Common | – | – | 1x1 | 60 | 0 | 2 |  |
| Nails | `ammo_nail` | Common | – | Nail Gun | 1x1 | 60 | 0 | 1 | **neu** |
| Crossbow Bolts | `ammo_bolt` | Common | – | Scrap Crossbow · aufhebbar | 1x1 | 20 | 1 | 5 | **neu** |
| Rifle Ammo | `ammo_rifle` | Uncommon | – | – | 1x1 | 60 | 1 | 4 |  |
| Pistol Ammo AP | `ammo_pistol_ap` | Uncommon | – | Schaden × 0,9, gegen Panzerung bis × 1,2 | 1x1 | 60 | 1 | 4 |  |
| Rifle Ammo AP | `ammo_rifle_ap` | Uncommon | – | Schaden × 0,9, gegen Panzerung bis × 1,2 | 1x1 | 60 | 1 | 8 |  |
| Charged Cell | `energy_cell_ap` | Uncommon | – | – | 1x1 | 60 | 1 | 10 |  |
| Buckshot Shells | `ammo_shell` | Uncommon | – | Schrotflinten · 9 Kugeln | 1x1 | 30 | 1 | 6 | **neu** |
| Flares | `ammo_flare` | Uncommon | – | Flare Pistol | 1x1 | 10 | 1 | 10 | **neu** |
| Energy Cell | `energy_cell` | Rare | – | – | 1x1 | 60 | 1 | 5 |  |
| Pistol Ammo HP | `ammo_pistol_hp` | Rare | – | Schaden × 1,25, gegen Panzerung bis × 0,6 | 1x1 | 60 | 1 | 5 |  |
| Rifle Ammo HP | `ammo_rifle_hp` | Rare | – | Schaden × 1,2, gegen Panzerung bis × 0,6 | 1x1 | 60 | 1 | 10 |  |
| Overcharged Cell | `energy_cell_hp` | Rare | – | – | 1x1 | 60 | 1 | 12 |  |
| Slug Shells | `ammo_slug` | Rare | – | Schrotflinten · 1 Kugel, Schaden × 4 | 1x1 | 30 | 1 | 12 | **neu** |
| Torch Fuel | `ammo_fuel` | Rare | Treibstoff | Dust Torch | 1x1 | 60 | 1 | 8 | **neu** |
| .50 Rounds | `ammo_50` | Epic | – | Longshot .50 | 1x1 | 20 | 3 | 25 | **neu** |

### Wurfwaffe (1)
| Item | id | Seltenheit | Tags | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Frag Grenade | `frag_grenade` | Rare | – | 1x1 | 5 | 15 | 60 |  |

### Wurfwaffe · Falle (2)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Bear Trap | `bear_trap` | Uncommon | Werkzeug | Hält 4 s fest, 30 Schaden | 2x1 | 3 | 10 | 40 | **neu** |
| Tripwire Mine | `tripwire_mine` | Rare | Chemie, Werkzeug | Mine mit Draht, 80 Schaden | 1x1 | 3 | 22 | 90 | **neu** |

- *Bear Trap:* „Set it, walk away, wait.“
- *Tripwire Mine:* „Watch your step. They won't.“

### Wurfwaffe · Granate (7)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Smoke Grenade | `smoke_grenade` | Uncommon | Chemie | Sichtschutz 12 s, 6 m | 1x1 | 5 | 10 | 40 | **neu** |
| Fire Bottle | `fire_bottle` | Uncommon | Treibstoff | 12 Schaden, Feuerfläche 2,5 m, 5 s, 8 Schaden/s | 1x1 | 5 | 11 | 44 | **neu** |
| Flashbang | `flashbang` | Uncommon | Chemie | Blendet 3 s, 8 m | 1x1 | 5 | 12 | 48 | **neu** |
| Shock Grenade | `shock_grenade` | Rare | Elektrik | 8 Schaden, betäubt 2,5 s im Umkreis von 4 m | 1x1 | 3 | 18 | 72 | **neu** |
| Sticky Bomb | `sticky_bomb` | Rare | Chemie | Klebt, 60 Schaden nach 2 s | 1x1 | 3 | 20 | 80 | **neu** |
| Cluster Grenade | `cluster_grenade` | Epic | Chemie | 5 kleine Explosionen, 4 × 40 Schaden | 1x1 | 2 | 60 | – | **neu** |
| Mortar Beacon | `mortar_beacon` | Legendary | Elektrik, Info | 3 Granaten fallen nach 3 s | 1x1 | 1 | 180 | – | **neu** |

- *Smoke Grenade:* „Now you see me.“
- *Fire Bottle:* „Diesel, a rag, a prayer. Leaves a burning patch.“
- *Flashbang:* „Very bright. Very loud.“
- *Shock Grenade:* „A coil, a cell and a very bad mood. Stuns everyone close by.“
- *Sticky Bomb:* „Duct tape makes everything better.“
- *Cluster Grenade:* „One pin, five problems.“
- *Mortar Beacon:* „Someone out there still answers the radio.“

### Wurfwaffe · Lärm (1)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Noise Maker | `noise_maker` | Common | Haushalt | Lockt Gegner an, 22 m Lärm | 1x1 | 5 | 4 | 15 | **neu** |

- *Noise Maker:* „A tin can, a battery and a bad idea.“

### Tauschware (61)
| Item | id | Seltenheit | Tags | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Empty Tin Can | `tin_can` | Common | Haushalt | 1x1 | 20 | 3 | – | **neu** |
| Light Bulb | `light_bulb` | Common | Elektrik | 1x1 | 10 | 3 | 9 | **neu** |
| Toothpaste | `toothpaste` | Common | Haushalt | 1x1 | 10 | 3 | – | **neu** |
| Rusty Bolts | `rusty_bolts` | Common | Werkzeug | 1x1 | 20 | 4 | 12 | **neu** |
| Candle Stub | `candle` | Common | Haushalt | 1x1 | 10 | 4 | – | **neu** |
| Old Fuse | `old_fuse` | Common | Elektrik | 1x1 | 10 | 4 | 12 | **neu** |
| Soap Bar | `soap` | Common | Haushalt, Medizin | 1x1 | 10 | 4 | 12 | **neu** |
| Matchbox | `matchbox` | Common | Haushalt, Treibstoff | 1x1 | 10 | 5 | 15 | **neu** |
| Bleach Jug | `bleach` | Common | Chemie, Haushalt | 1x2 | 3 | 5 | 15 | **neu** |
| Medical Tape | `medical_tape` | Common | Medizin | 1x1 | 10 | 5 | 15 | **neu** |
| Rubber Hose | `rubber_hose` | Common | Werkzeug | 1x2 | 5 | 6 | 18 | **neu** |
| Screwdriver Set | `screwdriver_set` | Common | Werkzeug | 1x1 | 5 | 6 | 18 | **neu** |
| Salt Pack | `salt` | Common | Haushalt | 1x1 | 10 | 6 | 18 | **neu** |
| Motor Oil | `oil_can` | Common | Treibstoff, Werkzeug | 1x1 | 5 | 6 | 18 | **neu** |
| Duct Tape | `duct_tape` | Common | Werkzeug, Haushalt | 1x1 | 10 | 7 | 21 | **neu** |
| Fertilizer Bag | `fertilizer` | Common | Chemie | 1x2 | 5 | 8 | 24 | **neu** |
| Cigarette Pack | `cigarettes` | Common | Wertsache, Haushalt | 1x1 | 20 | 9 | 30 | **neu** |
| Sugar Sack | `sugar` | Uncommon | Haushalt | 1x2 | 5 | 13 | – | **neu** |
| Spark Plug | `spark_plug` | Uncommon | Werkzeug, Treibstoff | 1x1 | 10 | 14 | – | **neu** |
| Lighter Fluid | `lighter_fluid` | Uncommon | Treibstoff, Chemie | 1x1 | 5 | 15 | – | **neu** |
| Pipe Wrench | `pipe_wrench` | Uncommon | Werkzeug | 1x2 | 3 | 15 | – | **neu** |
| Clean Syringe | `syringe` | Uncommon | Medizin | 1x1 | 10 | 15 | – | **neu** |
| Copper Wire | `copper_wire` | Uncommon | Elektrik | 1x1 | 10 | 16 | – | **neu** |
| Battery Acid | `battery_acid` | Uncommon | Chemie | 1x1 | 5 | 16 | – | **neu** |
| Saltpeter | `saltpeter` | Uncommon | Chemie | 1x1 | 10 | 17 | – | **neu** |
| Battery Pack | `battery_pack` | Uncommon | Elektrik | 1x1 | 10 | 18 | – | **neu** |
| Sewing Kit | `sewing_kit` | Uncommon | Haushalt, Werkzeug | 1x1 | 5 | 18 | – | **neu** |
| Saline Bag | `saline` | Uncommon | Medizin | 1x1 | 5 | 19 | – | **neu** |
| Antiseptic | `antiseptic` | Uncommon | Medizin, Chemie | 1x1 | 5 | 20 | – | **neu** |
| Broken Binoculars | `binoculars` | Uncommon | Werkzeug | 2x1 | 2 | 20 | – | **neu** |
| Seed Packets | `seed_packets` | Uncommon | Haushalt | 1x1 | 10 | 20 | – | **neu** |
| Diesel Jug | `diesel_jug` | Uncommon | Treibstoff | 1x2 | 3 | 22 | – | **neu** |
| Coffee Tin | `coffee_tin` | Uncommon | Haushalt | 1x1 | 5 | 24 | – | **neu** |
| Raider Orders | `raider_orders` | Uncommon | Info | 1x1 | 5 | 25 | – | **neu** |
| Pressure Gauge | `pressure_gauge` | Rare | Werkzeug | 1x1 | 5 | 48 | – | **neu** |
| Circuit Board | `circuit_board` | Rare | Elektrik | 1x1 | 5 | 55 | – | **neu** |
| Hand Drill | `hand_drill` | Rare | Werkzeug | 2x1 | 1 | 58 | – | **neu** |
| Old Whiskey | `whiskey` | Rare | Haushalt, Wertsache | 1x2 | 2 | 60 | – | **neu** |
| Radio Transmitter | `transmitter` | Rare | Elektrik, Info | 1x1 | 2 | 62 | – | **neu** |
| Propane Tank | `propane_tank` | Rare | Treibstoff | 2x2 | 1 | 64 | – | **neu** |
| Thermite Powder | `thermite_powder` | Rare | Chemie | 1x1 | 3 | 66 | – | **neu** |
| Fuel Canister | `fuel_canister` | Rare | Treibstoff | 2x2 | 1 | 70 | – | **neu** |
| Encrypted Phone | `encrypted_phone` | Rare | Info, Elektrik | 1x1 | 2 | 70 | – | **neu** |
| Surgical Kit | `surgical_kit` | Rare | Medizin | 2x1 | 1 | 75 | – | **neu** |
| Car Battery | `car_battery` | Rare | Elektrik | 2x2 | 1 | 80 | – | **neu** |
| Raider Ledger | `raider_ledger` | Epic | Info | 1x1 | 3 | 150 | – | **neu** |
| Mechanic Toolkit | `toolkit` | Epic | Werkzeug | 2x2 | 1 | 170 | – | **neu** |
| Gas Analyzer | `gas_analyzer` | Epic | Elektrik, Chemie | 1x2 | 1 | 180 | – | **neu** |
| Reloading Press | `reloading_press` | Epic | Werkzeug | 2x2 | 1 | 200 | – | **neu** |
| Folding Solar Panel | `solar_panel` | Epic | Elektrik | 2x2 | 1 | 210 | – | **neu** |
| Military Radio | `military_radio` | Epic | Elektrik, Info | 2x2 | 1 | 220 | – | **neu** |
| Portable Defibrillator | `defibrillator` | Epic | Medizin, Elektrik | 2x2 | 1 | 230 | – | **neu** |
| Night Vision Tube | `nv_tube` | Epic | Elektrik | 1x1 | 2 | 240 | – | **neu** |
| Survey Drive | `survey_drive` | Legendary | Info | 1x1 | 2 | 480 | – | **neu** |
| Fusion Cell | `fusion_cell` | Legendary | Elektrik, Treibstoff | 1x1 | 2 | 520 | – | **neu** |
| Prototype Chip | `prototype_chip` | Legendary | Elektrik, Info | 1x1 | 2 | 560 | – | **neu** |
| Captain's Signet (Boss: Block Captain (Suburbs)) | `captain_signet` | Unique | Trophäe | 1x1 | 1 | 1400 | – | **neu** |
| Dynamo's Core (Boss: The Dynamo (Industrial Zone)) | `dynamo_core` | Unique | Trophäe | 1x1 | 1 | 1400 | – | **neu** |
| Warlord's Crown (Boss: Scrap Warlord (Valeria)) | `warlord_crown` | Unique | Trophäe | 2x2 | 1 | 1500 | – | **neu** |
| Compactor's Plate (Boss: The Compactor (Industrial Zone)) | `compactor_plate` | Unique | Trophäe | 2x2 | 1 | 1500 | – | **neu** |
| Foreman's Master Key (Boss: The Foreman (Industrial Zone)) | `foreman_key` | Unique | Trophäe | 1x1 | 1 | 1800 | – | **neu** |

- *Empty Tin Can:* „Rattles nicely. Traders use them as alarm strings.“
- *Rusty Bolts:* „A fistful of bolts. Half of them still turn.“
- *Candle Stub:* „Light for one more night.“
- *Matchbox:* „Dry matches are worth more than you think.“
- *Rubber Hose:* „Siphons fuel, ties splints, whips raiders.“
- *Duct Tape:* „Holds the camp together. Literally.“
- *Fertilizer Bag:* „Grows potatoes. Or gunpowder, if you ask nicely.“
- *Cigarette Pack:* „The real currency of the Dustline.“
- *Spark Plug:* „Every engine in the camp needs one more.“
- *Lighter Fluid:* „Starts fires, cleans guns, burns eyebrows.“
- *Copper Wire:* „Stripped from walls, coiled with care.“
- *Battery Pack:* „Four cells. Probably three are dead.“
- *Sewing Kit:* „Needles, thread, a button nobody needs.“
- *Antiseptic:* „Stings like the desert sun. Works better.“
- *Coffee Tin:* „The Quartermaster would kill for this. Do not test it.“
- *Pressure Gauge:* „The needle still moves. Machinists love it.“
- *Circuit Board:* „Green, gold and full of old-world magic.“
- *Old Whiskey:* „Aged twenty years, ten of them after the end.“
- *Fuel Canister:* „Half full. Smells like a working generator.“
- *Surgical Kit:* „Scalpels, clamps, sutures. Sterile-ish.“
- *Car Battery:* „Heavy, leaky, and the heart of any camp light.“
- *Raider Ledger:* „Names, debts and stash locations. Someone wants it back.“
- *Gas Analyzer:* „Beeps before the air kills you.“
- *Reloading Press:* „Turns brass and powder into bullets.“
- *Military Radio:* „Still crackles with voices from somewhere.“
- *Night Vision Tube:* „The green glow that owns the night.“
- *Survey Drive:* „Pre-war maps of the whole valley. The Caravan pays well.“
- *Fusion Cell:* „Hums softly. Do not lick.“
- *Prototype Chip:* „Labelled DO NOT REMOVE. Someone removed it.“
- *Captain's Signet:* „His seal opened every door in Tungelheim.“
- *Dynamo's Core:* „Still spinning. The whole plant went quiet without it.“
- *Warlord's Crown:* „Welded from hubcaps and teeth. Proof you ended his reign.“
- *Compactor's Plate:* „A car door, pressed flat, with a dent for every scavenger.“
- *Foreman's Master Key:* „Opens the smelter vault. And a lot of questions.“

### Komponente (10)
| Item | id | Seltenheit | Tags | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Fabric Roll | `fabric_roll` | Uncommon | Haushalt | 1x1 | 10 | 14 | – | **neu** |
| Gunpowder | `gunpowder` | Uncommon | Chemie | 1x1 | 20 | 18 | – | **neu** |
| Metal Plate | `metal_plate` | Uncommon | Werkzeug | 1x1 | 10 | 20 | – | **neu** |
| Gun Parts | `gun_parts` | Uncommon | Werkzeug | 1x1 | 10 | 22 | – | **neu** |
| Optic Lens | `optic_lens` | Rare | – | 1x1 | 5 | 58 | – | **neu** |
| Wiring Harness | `wiring_harness` | Rare | Elektrik | 1x1 | 5 | 60 | – | **neu** |
| Charge Coil | `charge_coil` | Rare | Elektrik | 1x1 | 5 | 60 | – | **neu** |
| Composite Plate | `composite_plate` | Epic | – | 1x1 | 5 | 180 | – | **neu** |
| Precision Parts | `precision_parts` | Epic | Werkzeug | 1x1 | 5 | 190 | – | **neu** |
| Power Core | `power_core` | Legendary | Elektrik, Treibstoff | 1x1 | 2 | 600 | – | **neu** |

- *Fabric Roll:* „Patched cloth, taped into something useful.“
- *Gunpowder:* „Keep away from the campfire.“
- *Metal Plate:* „Flattened, cut and drilled. Ready for armor.“
- *Gun Parts:* „Springs, pins and a trigger group.“
- *Optic Lens:* „Ground glass, salvaged clarity.“
- *Wiring Harness:* „Every wire where it belongs, for once.“
- *Charge Coil:* „Copper, acid and a spark.“
- *Composite Plate:* „Lighter than steel, meaner than steel.“
- *Precision Parts:* „Tolerances a pre-war factory would be proud of.“
- *Power Core:* „Enough juice to make a rail gun sing.“

### Schlüssel & Karten · Karte (3)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Stash Map: Valeria | `stash_map_valeria` | Uncommon | Info | Markiert ein verstecktes Lager im nächsten Valeria-Raid | 1x1 | 1 | 24 | – | **neu** |
| Stash Map: Suburbs | `stash_map_suburbs` | Rare | Info | Markiert ein verstecktes Lager im nächsten Suburbs-Raid | 1x1 | 1 | 70 | – | **neu** |
| Stash Map: Industrial | `stash_map_industrial` | Epic | Info | Markiert ein verstecktes Lager im nächsten Industrie-Raid | 1x1 | 1 | 190 | – | **neu** |

- *Stash Map: Valeria:* „X marks the spot. Hopefully.“
- *Stash Map: Suburbs:* „Drawn on a pizza menu.“
- *Stash Map: Industrial:* „Blueprint paper, red circles.“

### Schlüssel & Karten · Schlüssel (8)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Barn Key (Valeria) | `valeria_barn_key` | Common | – | Scheunentor Valeria · 20/20 Nutzungen | 1x1 | 1 | 6 | – | **neu** |
| Locker Room Key | `industrial_locker_key` | Uncommon | – | Umkleide Industriezone · 20/20 Nutzungen | 1x1 | 1 | 16 | – | **neu** |
| Chapel Key (Valeria) | `valeria_chapel_key` | Uncommon | – | Kapelle Valeria · 20/20 Nutzungen | 1x1 | 1 | 18 | – | **neu** |
| Supermarket Office Key | `suburbs_office_key` | Uncommon | – | Büro im Supermarkt · 20/20 Nutzungen | 1x1 | 1 | 20 | – | **neu** |
| Pharmacy Key | `suburbs_pharmacy_key` | Rare | – | Apotheke Suburbs · 15/15 Nutzungen | 1x1 | 1 | 60 | – | **neu** |
| Control Room Keycard | `control_keycard` | Rare | Elektrik | Leitstand Industriezone · 15/15 Nutzungen | 1x1 | 1 | 65 | – | **neu** |
| Villa Safe Code | `villa_safe_code` | Epic | Info | Tresor der Boss-Villa · 10/10 Nutzungen | 1x1 | 1 | 170 | – | **neu** |
| Smelter Vault Keycard | `smelter_vault_card` | Legendary | Elektrik | Tresor in der Schmelze · 5/5 Nutzungen | 1x1 | 1 | 500 | – | **neu** |

- *Barn Key (Valeria):* „Rusty, heavy, smells like hay.“
- *Locker Room Key:* „Number 13. Of course.“
- *Chapel Key (Valeria):* „The bell tower hides more than a bell.“
- *Supermarket Office Key:* „The manager never left.“
- *Pharmacy Key:* „Behind the counter, the good stuff.“
- *Control Room Keycard:* „Blue stripe, cracked chip.“
- *Villa Safe Code:* „Six digits on a napkin.“
- *Smelter Vault Keycard:* „Gold stripe. Warm to the touch.“

### Schlüssel & Karten · Werkzeug (1)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Lockpick Set | `lockpick_set` | Uncommon | Werkzeug | Öffnet Common- und Uncommon-Schlösser · 10/10 Nutzungen | 1x1 | 1 | 22 | 90 | **neu** |

- *Lockpick Set:* „Patience in a leather wrap.“

### Waffenmod · Licht (2)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Tactical Light | `tactical_light` | Common | Elektrik | Licht · Taschenlampe am Lauf, Hände frei | 1x1 | 1 | 8 | 30 | **neu** |
| Laser Sight | `laser_sight` | Uncommon | Elektrik | Licht · Streuung −15 % beim Zielen | 1x1 | 1 | 24 | 96 | **neu** |

- *Tactical Light:* „Point, shoot, see.“
- *Laser Sight:* „Red line, red result.“

### Waffenmod · Magazin (3)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Extended Mag | `extended_mag` | Uncommon | – | Magazin · +50 % Kapazität | 1x1 | 1 | 28 | 110 | **neu** |
| Speed Loader | `speed_loader` | Rare | – | Magazin · Nachladen −35 % | 1x1 | 1 | 75 | 300 | **neu** |
| Drum Mag | `drum_mag` | Epic | – | Magazin · +150 % Kapazität · Nachladen +20 % | 1x1 | 1 | 230 | 900 | **neu** |

- *Extended Mag:* „More talking, less reloading.“
- *Speed Loader:* „Reload like you mean it.“
- *Drum Mag:* „Hold the trigger. Keep holding.“

### Waffenmod · Mündung (3)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Soda Can Suppressor | `soda_suppressor` | Common | Haushalt | Mündung · Lärm −30 % · Schaden −10 % | 1x1 | 1 | 8 | 30 | **neu** |
| Compensator | `compensator` | Uncommon | – | Mündung · Streuung −15 % | 1x1 | 1 | 26 | 104 | **neu** |
| Suppressor | `suppressor` | Rare | – | Mündung · Lärm −60 % · Schaden −5 % | 2x1 | 1 | 90 | 360 | **neu** |

- *Soda Can Suppressor:* „It works. Barely. Twice.“
- *Compensator:* „Muzzle climb, tamed.“
- *Suppressor:* „Pfft.“

### Waffenmod · Optik (4)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Red Dot | `scope_reddot` | Uncommon | Elektrik | Optik · Streuung −10 %, Reichweite +10 % | 1x1 | 1 | 25 | 100 | **neu** |
| 2x Scope | `scope_2x` | Uncommon | – | Optik · Reichweite +20 %, Kamera weiter | 1x1 | 1 | 30 | 120 | **neu** |
| 4x Scope | `scope_4x` | Rare | – | Optik · Reichweite +35 %, Kamera weiter | 1x1 | 1 | 85 | 340 | **neu** |
| Thermal Scope | `scope_thermal` | Epic | Elektrik | Optik · Gegner leuchten nachts · Reichweite +25 % | 1x1 | 1 | 260 | – | **neu** |

- *Red Dot:* „Put the dot on the problem.“
- *2x Scope:* „A little closer.“
- *4x Scope:* „See them before they see you.“
- *Thermal Scope:* „Warm bodies glow.“

### Waffenmod · Schaft (2)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Padded Stock | `padded_stock` | Common | – | Schaft · Streuung −5 % | 1x1 | 1 | 9 | 36 | **neu** |
| Gyro Stabilizer | `gyro_stabilizer` | Legendary | Elektrik | Schaft · keine Streuung im Stand | 1x1 | 1 | 700 | – | **neu** |

- *Padded Stock:* „Comfier shoulder, steadier shot.“
- *Gyro Stabilizer:* „Pre-war gimbal, post-war precision.“

### Bauplan · Bauplan (9)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Blueprint: Molotov | `bp_molotov` | Uncommon | Info | Schaltet Fire Bottle in der Werkbank frei | 1x1 | 1 | 22 | – | **neu** |
| Blueprint: Scrap Crossbow | `bp_crossbow` | Uncommon | Info | Schaltet Scrap Crossbow frei | 1x1 | 1 | 24 | – | **neu** |
| Blueprint: Tripwire Mine | `bp_tripwire` | Rare | Info | Schaltet Tripwire Mine frei | 1x1 | 1 | 60 | – | **neu** |
| Blueprint: Suppressor | `bp_suppressor` | Rare | Info | Schaltet Suppressor frei | 1x1 | 1 | 66 | – | **neu** |
| Blueprint: Ghillie Poncho | `bp_ghillie` | Rare | Info | Schaltet Ghillie Poncho frei | 1x1 | 1 | 70 | – | **neu** |
| Blueprint: Drum Mag | `bp_drum_mag` | Epic | Info | Schaltet Drum Mag frei | 1x1 | 1 | 190 | – | **neu** |
| Blueprint: Assault Rig | `bp_assault_rig` | Epic | Info | Schaltet Assault Rig frei | 1x1 | 1 | 200 | – | **neu** |
| Blueprint: Mule Frame | `bp_mule_frame` | Legendary | Info | Schaltet Mule Frame frei | 1x1 | 1 | 560 | – | **neu** |
| Blueprint: Longshot .50 | `bp_longshot` | Legendary | Info | Schaltet Longshot .50 frei | 1x1 | 1 | 580 | – | **neu** |

### Questitem · Quest (18)
| Item | id | Seltenheit | Tags | Werte | Größe | Stapel | Verkauf | Kauf | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Supply Ledger | `q_supply_ledger` | Common | – | Questitem · Valeria, Ruine | 1x1 | 1 | 0 | – | **neu** |
| Nurse's Logbook | `q_nurse_logbook` | Common | – | Questitem · Valeria, Bauernhaus | 1x1 | 1 | 0 | – | **neu** |
| Old Police Badge | `q_badge` | Common | – | Questitem · Valeria, Wachposten | 1x1 | 1 | 0 | – | **neu** |
| Guard Dog Tag | `q_dog_tag` | Common | – | Questitem · Suburbs, 4 Fundorte | 1x1 | 4 | 0 | – | **neu** |
| Sealed Crate | `q_dispatch_crate` | Common | – | Questitem · wird bei Annahme ausgegeben | 2x2 | 1 | 0 | – | **neu** |
| Final Notice | `q_final_notice` | Common | – | Questitem · wird bei Annahme ausgegeben | 1x1 | 1 | 0 | – | **neu** |
| Signalman's Pocket Watch | `q_pocket_watch` | Uncommon | – | Questitem · Valeria, Ruine | 1x1 | 1 | 0 | – | **neu** |
| Smuggler's Green Book | `q_smuggler_book` | Uncommon | Info | Questitem · Valeria, Scheune (Barn Key) | 1x1 | 1 | 0 | – | **neu** |
| Chapel Icon Crate | `q_icon_crate` | Uncommon | – | Questitem · Valeria, Kapelle (Chapel Key), schwer: -15 % Tempo | 2x2 | 1 | 0 | – | **neu** |
| Shipping Papers | `q_shipping_papers` | Uncommon | Info | Questitem · Suburbs, Supermarkt-Büro (Office Key) | 1x1 | 1 | 0 | – | **neu** |
| Sealed Ammo Case | `q_ammo_case` | Uncommon | – | Questitem · Suburbs, Supermarkt-Lager | 2x2 | 1 | 0 | – | **neu** |
| Patrol Plan | `q_patrol_plan` | Uncommon | Info | Questitem · Suburbs, Supermarkt-Büro (Office Key) | 1x1 | 1 | 0 | – | **neu** |
| Captain's IOU | `q_captain_iou` | Rare | Info | Questitem · Suburbs, Sunset Heights (Villa Safe Code) | 1x1 | 1 | 0 | – | **neu** |
| Cooler Box | `q_cooler_box` | Rare | Medizin | Questitem · Suburbs, Kühlschrank, verdirbt 4 min nach dem Aufheben | 2x2 | 1 | 0 | – | **neu** |
| Foreman's Dispatch | `q_foreman_dispatch` | Rare | Info | Questitem · je ein Fund pro Map (3 Stück) | 1x1 | 3 | 0 | – | **neu** |
| Red Notebook | `q_red_notebook` | Epic | Info | Questitem · Suburbs, Sunset Heights, Villa | 1x1 | 1 | 0 | – | **neu** |
| Medical Reserve Case | `q_medical_reserve` | Epic | Medizin | Questitem · Suburbs, Sunset Heights, Villa | 2x1 | 1 | 0 | – | **neu** |
| Ledger of Stolen Goods | `q_stolen_list` | Epic | Info | Questitem · Industrial, Foreman-Büro (Smelter Vault Keycard) | 1x1 | 1 | 0 | – | **neu** |

- *Supply Ledger:* „A tradesman's book with a dozen crates marked in pencil.“
- *Nurse's Logbook:* „Nine names on the last page. Someone circled them twice.“
- *Old Police Badge:* „Scratched, bent, still polished on the inside.“
- *Guard Dog Tag:* „A stamped tag on a bootlace. Somebody's mother wants it back.“
- *Sealed Crate:* „Nailed shut. The trader says do not ask.“
- *Final Notice:* „A letter in block capitals. It ends with a date.“
- *Signalman's Pocket Watch:* „Stopped at ten past four. The chain is wound round the lid.“
- *Smuggler's Green Book:* „Names, weights, debts. Half of them are crossed out.“
- *Chapel Icon Crate:* „Painted saints in straw. Heavier than it looks.“
- *Shipping Papers:* „Crates of rifles, serial numbers from 4400 up.“
- *Sealed Ammo Case:* „Lot 77. The best batch the dealer ever had.“
- *Patrol Plan:* „Who walks where, and when they change shifts.“
- *Captain's IOU:* „Eight hundred guns, one signature, no payment.“
- *Cooler Box:* „Samples on ice. The ice does not last.“
- *Foreman's Dispatch:* „Orders signed with a rivet-head stamp. Same hand every time.“
- *Red Notebook:* „Every name the Captain ever owed. The last page says Smelter.“
- *Medical Reserve Case:* „A locked case with a red cross, kept like a treasure.“
- *Ledger of Stolen Goods:* „Everything the raiders took from the camp, and who bought it.“

## Werkbank und Schmieden
Neues Gebäude Workbench (entschieden; Vorschlag 100 Münzen, 5 Level). „Raus / rein“ = Verkaufswert des Ergebnisses gegen Zutaten plus Gebühr, raus ist nie größer.

### Workbench
| Ergebnis | Level | Zutaten | Gebühr | Zeit | Bauplan | Raus / rein |
| --- | --- | --- | --- | --- | --- | --- |
| Metal Plate | 1 | 6 Scrap, 2 Metal | 10 | 1 min | – | 20 / 32 |
| Gun Parts | 1 | 4 Metal, 2 Rusty Bolts | 15 | 2 min | – | 22 / 43 |
| Fabric Roll | 1 | 6 Cloth, 1 Duct Tape | 5 | 1 min | – | 14 / 30 |
| Rush Soda | 1 | 1 Sugar Sack, 1 Bottled Water | 5 | 1 min | – | 14 / 21 |
| 2× Noise Maker | 1 | 2 Empty Tin Can, 1 Battery Pack | 5 | 1 min | – | 8 / 29 |
| 2× Fire Bottle | 1 | 1 Diesel Jug, 2 Cloth, 1 Matchbox | 5 | 1 min | Blueprint: Molotov | 22 / 38 |
| Soda Can Suppressor | 1 | 2 Empty Tin Can, 1 Duct Tape | 5 | 1 min | – | 8 / 18 |
| Tactical Light | 1 | 1 Light Bulb, 1 Battery Pack | 5 | 1 min | – | 8 / 26 |
| Padded Stock | 1 | 1 Fabric Roll, 2 Scrap | 5 | 1 min | – | 9 / 23 |
| 40× Nails | 1 | 3 Scrap | 5 | 1 min | – | 0 / 11 |
| 20× Crossbow Bolts | 1 | 2 Metal, 1 Rusty Bolts | 10 | 2 min | – | 20 / 24 |
| 2× Gunpowder | 2 | 2 Fertilizer Bag, 1 Matchbox, 1 Lighter Fluid | 10 | 3 min | – | 36 / 46 |
| Wiring Harness | 2 | 3 Copper Wire, 2 Electronics, 1 Duct Tape | 25 | 5 min | – | 60 / 104 |
| Medkit | 2 | 1 Antiseptic, 2 Bandage, 1 Duct Tape | 5 | 2 min | – | 18 / 42 |
| Field Ration | 2 | 1 Canned Beans, 1 Dried Jerky, 1 Salt Pack, 1 Sugar Sack | 5 | 2 min | – | 16 / 33 |
| Healing Salve | 2 | 1 Antiseptic, 1 Medical Tape | 5 | 2 min | – | 12 / 30 |
| Bear Trap | 2 | 4 Metal, 2 Rusty Bolts | 10 | 3 min | – | 10 / 38 |
| 2× Smoke Grenade | 2 | 1 Saltpeter, 1 Sugar Sack, 2 Empty Tin Can | 10 | 3 min | – | 20 / 46 |
| Laser Sight | 2 | 1 Battery Pack, 1 Light Bulb, 1 Duct Tape | 10 | 3 min | – | 24 / 38 |
| Circuit Board | 3 | 4 Electronics, 2 Copper Wire | 30 | 8 min | – | 55 / 110 |
| Optic Lens | 3 | 2 Broken Binoculars, 1 Duct Tape | 20 | 6 min | – | 58 / 67 |
| Charge Coil | 3 | 2 Copper Wire, 1 Battery Acid, 1 Battery Pack | 15 | 6 min | – | 60 / 81 |
| Trauma Kit | 3 | 1 Surgical Kit, 2 Bandage | 20 | 5 min | – | 50 / 105 |
| Combat Stim | 3 | 1 Clean Syringe, 1 Saltpeter, 1 Antiseptic | 20 | 5 min | – | 48 / 72 |
| Scavenger Stim | 3 | 1 Clean Syringe, 1 Coffee Tin | 20 | 5 min | – | 40 / 59 |
| Nightshade Drops | 3 | 1 Clean Syringe, 1 Seed Packets, 1 Sugar Sack | 20 | 5 min | – | 42 / 68 |
| 20× Torch Fuel | 3 | 1 Diesel Jug | 10 | 2 min | – | 20 / 32 |
| Precision Parts | 4 | 3 Gun Parts, 1 Pressure Gauge, 2 Circuit Board | 80 | 20 min | – | 190 / 304 |
| Composite Plate | 4 | 3 Metal Plate, 2 Fabric Roll, 1 Thermite Powder | 60 | 20 min | – | 180 / 214 |
| Shadow Stim | 4 | 2 Clean Syringe, 1 Nightshade Drops, 1 Saline Bag | 60 | 12 min | – | 110 / 151 |
| Iron Stim | 4 | 2 Clean Syringe, 2 Saline Bag, 1 Antibiotics | 60 | 12 min | – | 120 / 168 |
| Power Core | 5 | 1 Fusion Cell, 2 Wiring Harness, 1 Car Battery | 200 | 60 min | – | 600 / 920 |

### Weapon Forge
| Ergebnis | Level | Zutaten | Gebühr | Zeit | Bauplan | Raus / rein |
| --- | --- | --- | --- | --- | --- | --- |
| 20× Pistol Ammo | 1 | 1 Gunpowder, 4 Scrap | 10 | 1 min | – | 0 / 36 |
| Dust Revolver | 1 | 2 Gun Parts, 4 Scrap | 150 | 5 min | – | 90 / 202 |
| Nail Gun | 1 | 1 Gun Parts, 1 Battery Pack | 30 | 3 min | – | 18 / 70 |
| 20× Rifle Ammo | 2 | 2 Gunpowder, 2 Metal | 20 | 2 min | – | 20 / 66 |
| 2× Frag Grenade | 2 | 1 Gunpowder, 1 Metal Plate, 1 Duct Tape | 20 | 3 min | – | 30 / 65 |
| Rattler SMG | 2 | 3 Gun Parts, 1 Wiring Harness | 400 | 15 min | – | 250 / 526 |
| 2× Flashbang | 2 | 1 Gunpowder, 1 Battery Acid, 2 Empty Tin Can | 15 | 3 min | – | 24 / 55 |
| Red Dot | 2 | 1 Battery Pack, 1 Light Bulb, 1 Metal Plate | 20 | 4 min | – | 25 / 61 |
| Compensator | 2 | 1 Metal Plate, 1 Gun Parts | 15 | 4 min | – | 26 / 57 |
| Extended Mag | 2 | 2 Metal Plate, 1 Rusty Bolts | 20 | 4 min | – | 28 / 64 |
| Scrap Crossbow | 2 | 2 Gun Parts, 1 Rubber Hose, 2 Fabric Roll | 80 | 8 min | Blueprint: Scrap Crossbow | 85 / 158 |
| Flare Pistol | 2 | 2 Gun Parts, 1 Metal Plate | 80 | 8 min | – | 70 / 144 |
| 10× Flares | 2 | 1 Gunpowder, 1 Matchbox | 10 | 2 min | – | 10 / 33 |
| Service Pistol | 2 | 3 Gun Parts, 1 Metal Plate | 150 | 10 min | – | 75 / 236 |
| 20× Buckshot Shells | 2 | 1 Gunpowder, 4 Scrap | 10 | 2 min | – | 20 / 36 |
| 20× Rifle Ammo AP | 3 | 2 Gunpowder, 1 Metal Plate | 40 | 3 min | – | 20 / 96 |
| 20× Pistol Ammo HP | 3 | 1 Gunpowder, 2 Copper Wire | 30 | 3 min | – | 20 / 80 |
| 20× Energy Cell | 3 | 1 Battery Pack, 2 Electronics | 20 | 3 min | – | 20 / 62 |
| Hunting Rifle | 3 | 4 Gun Parts, 1 Precision Parts, 4 Cloth | 900 | 30 min | – | 600 / 1190 |
| Sticky Bomb | 3 | 1 Gunpowder, 1 Duct Tape, 1 Metal Plate | 15 | 4 min | – | 20 / 60 |
| Tripwire Mine | 3 | 1 Gunpowder, 1 Copper Wire, 1 Empty Tin Can | 20 | 4 min | Blueprint: Tripwire Mine | 22 / 57 |
| Speed Loader | 3 | 2 Gun Parts, 2 Metal Plate | 40 | 8 min | – | 75 / 124 |
| 4x Scope | 3 | 1 Optic Lens, 2 Metal Plate | 60 | 10 min | – | 85 / 158 |
| Suppressor | 3 | 2 Metal Plate, 1 Gun Parts, 1 Hand Drill | 60 | 10 min | Blueprint: Suppressor | 90 / 180 |
| 20× Charged Cell | 3 | 1 Charge Coil, 1 Battery Pack | 20 | 3 min | – | 20 / 98 |
| Pump Shotgun | 3 | 4 Gun Parts, 2 Metal Plate, 1 Pipe Wrench | 500 | 25 min | – | 270 / 643 |
| 20× Slug Shells | 3 | 1 Gunpowder, 1 Metal Plate | 15 | 3 min | – | 20 / 53 |
| Burst Carbine | 3 | 4 Gun Parts, 1 Wiring Harness, 1 Metal Plate | 700 | 30 min | – | 300 / 868 |
| Plasma Rifle | 4 | 1 Fusion Cell, 2 Wiring Harness, 1 Precision Parts | 2500 | 90 min | – | 1300 / 3330 |
| Dustline AR | 4 | 2 Precision Parts, 4 Gun Parts, 1 Old Watch | 2500 | 120 min | – | 1500 / 3078 |
| Cluster Grenade | 4 | 2 Frag Grenade, 1 Gunpowder, 1 Metal Plate | 40 | 10 min | – | 60 / 108 |
| Drum Mag | 4 | 1 Precision Parts, 3 Metal Plate, 1 Gun Parts | 150 | 30 min | Blueprint: Drum Mag | 230 / 422 |
| Breacher Auto-Shotgun | 4 | 2 Precision Parts, 4 Gun Parts, 2 Metal Plate | 1500 | 60 min | – | 720 / 2008 |
| Dust Torch | 4 | 1 Propane Tank, 2 Precision Parts, 2 Rubber Hose, 1 Fuel Canister | 1200 | 60 min | – | 680 / 1726 |
| 10× .50 Rounds | 4 | 2 Gunpowder, 1 Metal Plate | 30 | 5 min | – | 30 / 86 |
| Rail Gun | 5 | 1 Power Core, 2 Precision Parts, 3 Wiring Harness | 4000 | 240 min | – | 2200 / 5160 |
| Thermal Scope | 5 | 2 Optic Lens, 1 Night Vision Tube, 1 Circuit Board | 200 | 45 min | – | 260 / 611 |
| Gyro Stabilizer | 5 | 1 Power Core, 1 Precision Parts | 500 | 90 min | – | 700 / 1290 |
| Longshot .50 | 5 | 3 Precision Parts, 1 Optic Lens, 4 Gun Parts | 4000 | 180 min | Blueprint: Longshot .50 | 1800 / 4716 |

### Armor Forge
| Ergebnis | Level | Zutaten | Gebühr | Zeit | Bauplan | Raus / rein |
| --- | --- | --- | --- | --- | --- | --- |
| Scrap Vest | 1 | 2 Fabric Roll, 2 Metal Plate | 60 | 5 min | – | 25 / 128 |
| Padded Jacket | 1 | 2 Fabric Roll | 20 | 3 min | – | 18 / 48 |
| Sneakers | 1 | 1 Fabric Roll, 1 Rubber Hose | 10 | 2 min | – | 12 / 30 |
| Biker Helmet | 1 | 2 Metal Plate, 1 Fabric Roll | 60 | 5 min | – | 45 / 114 |
| Sling Bag | 1 | 2 Fabric Roll | 10 | 2 min | – | 10 / 38 |
| Plate Carrier | 2 | 4 Metal Plate, 2 Fabric Roll, 1 Sewing Kit | 200 | 15 min | – | 120 / 326 |
| Kevlar Vest | 2 | 3 Fabric Roll, 2 Metal Plate, 1 Sewing Kit | 120 | 10 min | – | 75 / 220 |
| Riot Helmet | 3 | 4 Metal Plate, 2 Fabric Roll, 1 Duct Tape | 300 | 25 min | – | 160 / 415 |
| Gas Mask | 3 | 1 Optic Lens, 2 Rubber Hose, 1 Fabric Roll | 200 | 15 min | – | 150 / 284 |
| Ghillie Poncho | 3 | 6 Fabric Roll, 2 Sewing Kit, 1 Seed Packets | 250 | 20 min | Blueprint: Ghillie Poncho | 190 / 390 |
| Silent Soles | 3 | 2 Fabric Roll, 2 Rubber Hose, 1 Sewing Kit | 300 | 15 min | – | 180 / 358 |
| Tactical Pack | 3 | 5 Fabric Roll, 2 Sewing Kit, 2 Metal Plate | 300 | 20 min | – | 180 / 446 |
| Night Ops Helmet | 4 | 1 Composite Plate, 1 Night Vision Tube, 1 Wiring Harness | 900 | 60 min | – | 520 / 1380 |
| Assault Rig | 4 | 2 Composite Plate, 3 Fabric Roll, 1 Sewing Kit | 1000 | 60 min | Blueprint: Assault Rig | 580 / 1420 |
| Military Ruck | 4 | 8 Fabric Roll, 3 Sewing Kit, 1 Composite Plate | 900 | 60 min | – | 520 / 1246 |
| Warlord Plate | 5 | 6 Metal Plate, 2 Precision Parts, 3 Fabric Roll | 1200 | 120 min | – | 600 / 1742 |
| Mule Frame | 5 | 2 Composite Plate, 10 Fabric Roll, 1 Precision Parts | 2500 | 150 min | Blueprint: Mule Frame | 1500 / 3190 |

### Zerlegen
Nur ab Uncommon. Tauschwaren geben 40 bis 60 % ihres Werts. Ausrüstung gibt die Hälfte der Rezept-Zutaten, abgerundet (meist 15 bis 30 %).
| Item | Ergibt | Anteil |
| --- | --- | --- |
| Car Battery | 2 Electronics, 4 Metal | 55 % |
| Military Radio | 2 Circuit Board, 1 Copper Wire | 57 % |
| Fuel Canister | 2 Lighter Fluid, 3 Scrap | 51 % |
| Surgical Kit | 1 Antiseptic, 4 Bandage | 53 % |
| Old Whiskey | 1 Antiseptic, 1 Lighter Fluid | 58 % |
| Gas Analyzer | 1 Circuit Board, 2 Battery Pack | 51 % |
| Night Vision Tube | 2 Circuit Board, 1 Battery Pack | 53 % |
| Prototype Chip | 4 Circuit Board, 1 Wiring Harness | 50 % |
| Reloading Press | 2 Gun Parts, 1 Metal Plate, 1 Pressure Gauge | 56 % |
| Pressure Gauge | 2 Metal, 1 Copper Wire | 54 % |
| Sewing Kit | 3 Cloth | 50 % |
| Hand Drill | 2 Metal, 1 Copper Wire | 45 % |
| Folding Solar Panel | 2 Circuit Board | 52 % |
| Portable Defibrillator | 1 Car Battery, 1 Circuit Board | 59 % |
| Radio Transmitter | 1 Copper Wire, 1 Battery Pack | 55 % |
| Mechanic Toolkit | 1 Pipe Wrench, 1 Screwdriver Set, 1 Hand Drill | 46 % |
| Encrypted Phone | 1 Battery Pack, 1 Copper Wire | 49 % |
| Propane Tank | 6 Metal | 47 % |
| Broken Binoculars | 1 Metal, 1 Screwdriver Set | 55 % |

## Händler
| Händler | Ort | Kauft an | Vorliebe (+15 %) |
| --- | --- | --- | --- |
| Quartermaster | Trader Post | Consumable, Ammo, Throwable, Essen, Stims | Medizin, Haushalt |
| Weapon Dealer | Weapon Dealer | Equipment (Waffen), Mod | Werkzeug, Treibstoff |
| Armor Dealer | Armor Dealer | Equipment (Rüstung, Rucksäcke), Component | Chemie |
| Scrap Dealer | Scrap Dealer | Material, Valuable, Barter (alle, 100 %), Key, Blueprint | Elektrik, Wertsache |
| Dust Caravan | Wanderhändler | nur Intel und Trophy | Info, Trophäe |
Der Scrap Dealer kauft alle Tauschwaren zu 100 %. Trophäen kauft nur die Karawane (Intel 130 %).

### Rang-Rabatt
| Stufe | Rabatt Kaufen | Bonus Verkaufen |
| --- | --- | --- |
| 1 | 0 % | 0 % |
| 2 | 3 % | 2 % |
| 3 | 6 % | 4 % |
| 4 | 9 % | 6 % |
| 5 | 12 % | 8 % |
Tagesgesuch: jeden Tag sucht ein Händler einen Tag zu +50 % (höchstens 10 Stück), gewürfelt aus dem Datum, offline. Bestand ab Rare: 5 / 2 / 1 je Nachschub (6 Stunden oder 3 Raids).

## Barter-Deals
Erlaubt: Warenwert zwischen 1,1× Verkaufswert des Ergebnisses und 0,7× Münzpreis. Darunter druckt der Deal Geld.

### Quartermaster
| Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 4× Energy Bar | 3 Cigarette Pack, 1 Empty Tin Can | 30 | 27–42 | frei | ok | neu |
| 1 | 4× Bandage | 1 Duct Tape, 2 Candle Stub, 1 Cigarette Pack | 24 | 22–33 | frei | ok | neu |
| 1 | 4× Canned Beans | 2 Cigarette Pack | 18 | 18–28 | frei | ok | neu |
| 1 | 3× Noise Maker | 3 Empty Tin Can, 1 Light Bulb, 1 Soap Bar | 16 | 14–31 | frei | ok | neu |
| 2 | 3× Painkillers | 1 Coffee Tin, 2 Cigarette Pack | 42 | 33–52 | frei | ok | neu |
| 2 | 2× Medkit | 2 Antiseptic, 1 Duct Tape | 47 | 40–62 | frei | ok | neu |
| 2 | 2× Rush Soda | 1 Sugar Sack, 2 Cigarette Pack | 31 | 31–49 | frei | ok | neu |
| 2 | 2× Healing Salve | 1 Saline Bag, 1 Medical Tape, 1 Soap Bar | 28 | 27–42 | frei | ok | neu |
| 3 | Adrenaline Shot | 1 Surgical Kit | 75 | 50–98 | frei | ok | neu |
| 3 | 2× Frag Grenade | 1 Gunpowder, 1 Metal Plate, 1 Duct Tape | 45 | 33–84 | frei | ok | neu |
| 3 | Antibiotics | 1 Saline Bag, 2 Clean Syringe | 49 | 44–84 | frei | ok | neu |
| 3 | Trauma Kit | 1 Surgical Kit | 75 | 56–105 | frei | ok | neu |
| 4 | 2× Medkit | 1 Silver Locket | 40 | 40–62 | frei | ok | bleibt |
| 4 | 2× Adrenaline Shot | 1 Old Watch | 110 | 100–196 | frei | ok | bleibt |
| 4 | 4× Frag Grenade | 6 Metal, 10 Scrap | 50 | 66–168 | frei | **druckt Geld: Waren 50 < 66** | wird ersetzt |
| 4 | 4× Medkit | 1 Old Whiskey, 1 Antiseptic | 80 | 80–125 | frei | ok | neu |
| 4 | Iron Stim | 1 Portable Defibrillator | 230 | 132–∞ | 2 je Nachschub | ok | neu |

### Weapon Dealer
| Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 40× Pistol Ammo | 1 Matchbox, 2 Rusty Bolts | 13 | 0–56 | frei | ok | neu |
| 1 | 60× Nails | 2 Rusty Bolts | 8 | 0–42 | frei | ok | neu |
| 2 | 40× Rifle Ammo | 1 Gunpowder, 2 Spark Plug | 46 | 44–112 | frei | ok | neu |
| 2 | Sawed-Off | 4 Gun Parts, 1 Fuel Canister | 158 | 154–294 | frei | ok | neu |
| 2 | Scrap Crossbow | 1 Hand Drill, 2 Rubber Hose, 2 Fabric Roll | 98 | 94–237 | frei | ok | neu |
| 2 | 20× Buckshot Shells | 1 Saltpeter, 1 Motor Oil | 23 | 22–84 | frei | ok | neu |
| 3 | 20× Rifle Ammo AP | 1 Metal Plate, 1 Gunpowder, 1 Pressure Gauge | 86 | 22–112 | frei | ok | neu |
| 3 | Hand Cannon | 2 Old Watch, 4 Gun Parts, 1 Fuel Canister | 378 | 352–665 | frei | ok | neu |
| 3 | Suppressor | 1 Hand Drill, 1 Pipe Wrench, 1 Metal Plate, 2 Motor Oil | 105 | 100–251 | frei | ok | neu |
| 3 | Pump Shotgun | 1 Mechanic Toolkit, 5 Gun Parts, 2 Motor Oil, 1 Diesel Jug | 314 | 297–700 | frei | ok | neu |
| 4 | Grinder LMG | 2 Gold Ring, 10 Metal | 570 | 991–∞ | frei | **druckt Geld: Waren 570 < 991** | wird ersetzt |
| 4 | Grinder LMG | 1 Gold Bar, 2 Precision Parts | 1030 | 991–∞ | 1 je Nachschub | ok | neu |
| 4 | Hunting Rifle | 1 Night Vision Tube, 2 Precision Parts, 1 Fuel Canister | 690 | 660–1260 | 1 je Nachschub | ok | neu |
| 4 | Longshot .50 | 1 Jeweled Egg, 1 Gold Bar, 3 Precision Parts | 2020 | 1981–4900 | 1 je Nachschub | ok | neu |
| 5 | Tesla Scatter | 2 Old Watch, 12 Electronics | 364 | 1100–∞ | frei | **druckt Geld: Waren 364 < 1100** | wird ersetzt |
| 5 | Tesla Scatter | 1 Prototype Chip, 1 Fusion Cell, 1 Wiring Harness | 1140 | 1100–∞ | 1 je Nachschub | ok | neu |
| 5 | Plasma Rifle | 1 Fusion Cell, 1 Night Vision Tube, 2 Precision Parts, 2 Wiring Harness, 1 Military Radio | 1480 | 1431–3639 | 1 je Nachschub | ok | neu |
| 5 | Drum Mag | 1 Precision Parts, 1 Hand Drill, 1 Motor Oil | 254 | 254–630 | 2 je Nachschub | ok | neu |

### Armor Dealer
| Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Small Pack | 2 Fabric Roll, 1 Duct Tape | 35 | 22–56 | frei | ok | neu |
| 1 | Work Helmet | 1 Metal Plate, 1 Rubber Hose | 26 | 22–56 | frei | ok | neu |
| 1 | Sneakers | 1 Rubber Hose, 1 Sewing Kit | 24 | 14–33 | frei | ok | neu |
| 1 | Sling Bag | 1 Fabric Roll | 14 | 11–28 | frei | ok | neu |
| 2 | Trail Boots | 2 Fabric Roll, 1 Sewing Kit | 46 | 33–84 | frei | ok | neu |
| 2 | Scout Pack | 3 Fabric Roll, 1 Sewing Kit, 2 Duct Tape | 74 | 56–140 | frei | ok | neu |
| 2 | Kevlar Vest | 4 Fabric Roll, 2 Sewing Kit | 92 | 83–210 | frei | ok | neu |
| 2 | Biker Helmet | 2 Metal Plate, 1 Motor Oil, 1 Duct Tape | 53 | 50–125 | frei | ok | neu |
| 3 | Riot Helmet | 6 Electronics, 8 Metal | 112 | 176–448 | frei | **druckt Geld: Waren 112 < 176** | wird ersetzt |
| 3 | Plate Carrier | 18 Metal, 12 Cloth | 126 | 132–336 | frei | **druckt Geld: Waren 126 < 132** | wird ersetzt |
| 3 | Plate Carrier | 4 Metal Plate, 2 Fabric Roll, 1 Sewing Kit, 1 Duct Tape | 133 | 132–336 | frei | ok | neu |
| 3 | Riot Helmet | 3 Metal Plate, 1 Gas Analyzer | 240 | 176–448 | frei | ok | neu |
| 3 | Gas Mask | 1 Gas Analyzer | 180 | 165–420 | frei | ok | neu |
| 3 | Ghillie Poncho | 7 Fabric Roll, 4 Seed Packets, 2 Sewing Kit | 214 | 210–532 | frei | ok | neu |
| 3 | Tactical Pack | 1 Composite Plate, 2 Fabric Roll | 208 | 199–503 | frei | ok | neu |
| 4 | Heavy Boots | 5 Metal Plate, 4 Fabric Roll, 1 Fuel Canister | 226 | 221–560 | frei | ok | neu |
| 4 | Hauler Pack | 5 Fabric Roll, 2 Sewing Kit, 2 Duct Tape, 1 Rubber Hose | 126 | 122–308 | frei | ok | neu |
| 4 | Warlord Plate | 6 Metal Plate, 2 Precision Parts, 1 Gas Analyzer | 680 | 660–1680 | 1 je Nachschub | ok | neu |
| 4 | Assault Rig | 4 Composite Plate, 2 Fabric Roll | 748 | 638–1610 | 1 je Nachschub | ok | neu |
| 4 | Military Ruck | 3 Composite Plate, 4 Fabric Roll | 596 | 572–1400 | 1 je Nachschub | ok | neu |
| 4 | Exo Greaves | 1 Fusion Cell, 2 Composite Plate, 1 Power Core, 1 Folding Solar Panel | 1690 | 1651–∞ | 1 je Nachschub | ok | neu |

### Scrap Dealer
| Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 10× Cloth | 3 Cigarette Pack, 2 Candle Stub | 35 | 33–62 | frei | ok | neu |
| 1 | 6× Metal | 8 Rusty Bolts, 1 Empty Tin Can | 35 | 33–62 | frei | ok | neu |
| 1 | 2× Duct Tape | 2 Cigarette Pack | 18 | 16–29 | frei | ok | neu |
| 2 | 3× Frag Grenade | 4 Metal, 6 Scrap | 32 | 50–125 | frei | **druckt Geld: Waren 32 < 50** | wird ersetzt |
| 2 | 3× Electronics | 1 Copper Wire, 2 Battery Pack | 52 | 40–84 | frei | ok | neu |
| 2 | 2× Copper Wire | 4 Cigarette Pack | 36 | 36–∞ | frei | ok | neu |
| 2 | 2× Fire Bottle | 1 Diesel Jug, 1 Matchbox | 27 | 25–61 | frei | ok | neu |
| 2 | Seed Packets | 1 Sugar Sack, 1 Salt Pack, 1 Soap Bar | 23 | 22–∞ | frei | ok | neu |
| 3 | 2× Medkit | 10 Cloth, 6 Scrap | 42 | 40–62 | frei | ok | bleibt |
| 3 | Sawed-Off | 30 Scrap, 6 Metal | 90 | 154–294 | frei | **druckt Geld: Waren 90 < 154** | wird ersetzt |
| 3 | Circuit Board | 2 Copper Wire, 2 Battery Pack | 68 | 61–∞ | frei | ok | neu |
| 3 | Car Battery | 3 Battery Pack, 2 Copper Wire, 1 Spark Plug | 100 | 88–∞ | frei | ok | neu |
| 3 | Lockpick Set | 1 Screwdriver Set, 2 Rusty Bolts, 1 Pipe Wrench | 29 | 25–62 | frei | ok | neu |
| 3 | Thermite Powder | 2 Battery Acid, 2 Saltpeter, 1 Metal, 1 Bleach Jug | 76 | 73–∞ | frei | ok | neu |
| 4 | 2× Adrenaline Shot | 1 Silver Locket | 40 | 100–196 | frei | **druckt Geld: Waren 40 < 100** | wird ersetzt |
| 4 | Scout Pack | 20 Cloth, 8 Metal | 100 | 56–140 | frei | ok | bleibt |
| 4 | Hand Cannon | 2 Old Watch, 6 Electronics | 292 | 352–665 | frei | **druckt Geld: Waren 292 < 352** | wird ersetzt |
| 4 | Gold Ring | 2 Old Watch, 1 Old Whiskey, 1 Coffee Tin | 304 | 286–∞ | frei | ok | neu |
| 4 | Gold Bar | 3 Gold Ring | 780 | 716–∞ | 1 je Nachschub | ok | neu |
| 4 | Folding Solar Panel | 3 Circuit Board, 1 Car Battery | 245 | 232–∞ | 1 je Nachschub | ok | neu |
| 4 | Jeweled Egg | 1 Gold Bar, 1 Pearl Necklace, 1 Tin Robot Toy, 1 Silver Cutlery, 1 Mint Comic | 892 | 881–∞ | 1 je Nachschub | ok | neu |

### Dust Caravan
| Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| – | Rail Gun | 1 Warlord's Crown, 1 Power Core, 1 Prototype Chip | 2660 | 2420–6300 | 1 je Nachschub | ok | neu |
| – | Dustline AR | 1 Gold Bar, 2 Precision Parts, 1 Survey Drive, 1 Military Radio | 1730 | 1651–3150 | 1 je Nachschub | ok | neu |
| – | Warlord Plate | 1 Captain's Signet | 1400 | 660–1680 | 1 je Nachschub | ok | neu |
| – | Power Core | 1 Foreman's Master Key | 1800 | 660–∞ | 1 je Nachschub | ok | neu |
| – | Fusion Cell | 1 Survey Drive, 1 Night Vision Tube | 720 | 572–∞ | 1 je Nachschub | ok | neu |
| – | 20× Kristalle | 1 Survey Drive | 480 | – | 1 je Nachschub | ok | neu |
| – | Kosmetik: Caravan Duster | 2 Raider Ledger | 300 | – | 1 je Nachschub | ok | neu |
| – | Juggernaut Helmet | 1 Captain's Signet, 2 Composite Plate | 1760 | 1651–∞ | 1 je Nachschub | ok | neu |
| – | Juggernaut Suit | 1 Warlord's Crown, 1 Composite Plate, 1 Mechanic Toolkit | 1850 | 1761–∞ | 1 je Nachschub | ok | neu |
| – | Stash Map: Industrial | 1 Raider Ledger, 1 Encrypted Phone | 220 | 210–∞ | 1 je Nachschub | ok | neu |
| – | Blueprint: Longshot .50 | 1 Survey Drive, 1 Encrypted Phone, 1 Raider Ledger | 700 | 638–∞ | 1 je Nachschub | ok | neu |
| – | Blueprint: Mule Frame | 2 Raider Ledger, 1 Survey Drive | 780 | 616–∞ | 1 je Nachschub | ok | neu |
| – | Phoenix Shot | 1 Portable Defibrillator, 1 Raider Ledger, 1 Saline Bag | 399 | 386–∞ | 1 je Nachschub | ok | neu |

## Tauschbrett
3 Tauschwaren derselben Seltenheit mit gemeinsamem Tag → 1 zufällige der nächsten Stufe mit diesem Tag. Höchstens 5 am Tag, nie zu Unique. Im Schnitt etwa 20 % Wertverlust, dafür gezielt.
| Von | Nach | Gebühr |
| --- | --- | --- |
| Common | Uncommon | 15 Münzen |
| Uncommon | Rare | 40 Münzen |
| Rare | Epic | 120 Münzen |
| Epic | Legendary | 350 Münzen |

## Dust Caravan
Kommt nach jedem 4. Raid und bleibt 2 Raids (Raid 5–6, 9–10, 13–14 …). 4 Angebote aus dem Pool oben, Seed = Raid-Nummer. Kristalle höchstens 20 pro Woche.

## Sammlungen
Am Ältestenplatz. Je ein Stück abgeben (wird verbraucht). Der Bonus hält 10 Raids, danach lässt sich die Sammlung neu füllen. Nur über Funde, nie für Kristalle.
| Sammlung | Abgeben | Bonus | Gebundener Wert |
| --- | --- | --- | --- |
| Old World | Silver Locket, Old Watch, Gold Ring, Old Whiskey, Gold Bar | +5 % Verkaufspreis bei allen Händlern | 1120 |
| Electrician's Box | Copper Wire, Battery Pack, Circuit Board, Car Battery, Military Radio, Fusion Cell | Werkbank und Schmieden 15 % schneller | 909 |
| Field Hospital | Antiseptic, Painkillers, Medkit, Surgical Kit, Adrenaline Shot | +10 % Heilung im Raid | 168 |
| Mechanic's Shelf | Rusty Bolts, Duct Tape, Spark Plug, Pressure Gauge, Reloading Press | Zerlegen gibt 20 % mehr | 273 |
| Intel Wall | Raider Ledger, Survey Drive, Prototype Chip | Karawane bringt 5 statt 4 Angebote | 1190 |
| Trophy Hall | Warlord's Crown, Captain's Signet, Foreman's Master Key | +1 Locker-Platz und Titel "Dustline Legend" | 4700 |
| Collector's Shelf | Vinyl Record, Mint Comic, Tin Robot Toy, Old Painting, Jeweled Egg | Storage +1 Spalte (6 Zellen) | 1225 |
| Survivalist's Pantry | Bottled Water, Canned Beans, Dried Jerky, Field Ration, Salt Pack, Sugar Sack | Essen heilt 25 % mehr | 47 |
| Gunsmith's Rack | Nail Gun, Service Pistol, Flare Pistol, Scrap Crossbow, Pump Shotgun | +5 % Waffenschaden | 518 |
| Locksmith's Board | Lockpick Set, Barn Key (Valeria), Supermarket Office Key, Locker Room Key | Neue Schlüssel bekommen +5 Nutzungen | 64 |

## Loot
| Map | Common | Uncommon | Rare | Epic | Legendary | Unique | Münzen je Raid |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Valeria Village | 55 % | 27 % | 12 % | 5 % | 1 % | 0 % | 120–250 |
| Tungelheim Suburbs | 45 % | 27 % | 16 % | 8 % | 4 % | 0 % | 300–650 |
| Tungelheim Industrial Zone | 34 % | 26 % | 20 % | 13 % | 7 % | 0 % | 700–1500 |
Unique nur vom Boss (Trophäe beim ersten Sieg sicher, danach 25 %; Boss-Waffen, -Rüstung und Moonshine 5 % je Sieg). Nachts Gewichte ab Rare × 1,3.
| Container | Bevorzugte Tags | Anteil Tauschwaren |
| --- | --- | --- |
| Supply Crate | Haushalt, Treibstoff | 40 % |
| Toolbox | Werkzeug, Elektrik | 55 % |
| Suitcase | Wertsache, Haushalt | 50 % |
| Weapon Case | Werkzeug, Chemie | 25 % |
| Medical Box | Medizin | 35 % |
| Duffel Bag | alle | 35 % |
| Leiche Scavenger/Raider | Wertsache, Haushalt | 30 % |
| Leiche Captain/Boss | Info, Wertsache | 45 % |
| Safe (verschlossen) | Wertsache, Info | 60 % |
| Pharmacy Shelf | Medizin, Chemie | 40 % |
| Fridge | Haushalt | 30 % |
| Tool Rack | Werkzeug, Treibstoff | 60 % |
| Cash Register | Wertsache | 50 % |
| Jacket | Haushalt, Wertsache | 70 % |
| Military Crate (verschlossen) | Chemie, Werkzeug | 20 % |
| Server Rack | Elektrik, Info | 65 % |

## Systeme
Was die neuen Items an Mechanik brauchen.
| System | Stand | Für | Umsetzung |
| --- | --- | --- | --- |
| Effekte (Buffs über Zeit) | teilweise | Essen, Stims, Phoenix Shot, Rüstungs-Spezialwerte | Heilen gibt es, Effekte mit Dauer fehlen. Eine `StatusEffects`-Liste am Spieler deckt alles ab. |
| Waffenmods | teilweise | 14 Mods in 5 Slots | Visier-Icons liegen bereit. Mods ändern Werte der WeaponDefinition beim Ausrüsten. |
| Neue Munitionsarten | teilweise | Nails, Bolts, Shells, Flares, Fuel, .50 | AmmoType um 6 Werte erweitern, am Ende anhängen. |
| Schlüssel und Schlösser | fehlt | 9 Schlüssel, Lockpick | Verschlossene Türen und Container mit Schloss-Stufe. Schlüssel zeigen ihre Nutzungen (z. B. 20/20) und verschwinden bei 0. Nutzungen nach Seltenheit: Common und Uncommon 20, Rare 15, Epic 10, Legendary 5, Lockpick 10. Stash-Karten bleiben einmalig. |
| Stash-Karten | fehlt | 3 Karten | Merkt sich im Spielstand ein verstecktes Lager für den nächsten Raid auf der Map. |
| Baupläne | fehlt | 9 Baupläne | Lernen verbraucht das Item, das Rezept bleibt im Spielstand. Händler-Ränge schalten weiter normal frei. |
| Fallen und Lärm-Items | teilweise | Noise Maker, Bear Trap, Tripwire | NoiseBus ist da. Fallen sind abgelegte Objekte mit Auslöser. |
| Feuer, Rauch, Blenden | teilweise | Molotov, Smoke, Flashbang, Flare, Dust Torch | Granaten-System ist da, braucht Flächeneffekte. |
| Tarnung und Lärm an Rüstung | teilweise | Ghillie, Silent Soles, Shadow Stim | Haken `RangedEnemy.DetectionScale` ist da. |
| Präfixe (beschlossen) | fehlt | alle Waffen und Rüstungen aus Raids | Präfix wird beim Fund gewürfelt und im Spielstand am Item gespeichert. |
| Boss-Unikate | teilweise | 8 Unique-Items | Bosse und Leichen-Loot sind da, Unique-Drops fehlen. Trophäe beim ersten Sieg sicher, danach 25 %; Boss-Waffen, -Rüstung und Moonshine 5 % je Sieg. |

### Präfixe
Nur auf Waffen und Rüstung aus Raids. Chance: Common 0 %, Uncommon 15 %, Rare 25 %, Epic 40 %, Legendary 60 %.
| Präfix | Wirkung | Wert | Ab |
| --- | --- | --- | --- |
| Rusty | −10 % Schaden oder Schutz | × 0,7 | Common, Uncommon |
| Tuned | +8 % Schaden | × 1,2 | ab Uncommon |
| Rapid | +10 % Feuerrate | × 1,25 | ab Uncommon |
| Steady | −20 % Streuung | × 1,15 | ab Uncommon |
| Lightweight | +6 % Tempo beim Tragen | × 1,15 | ab Uncommon |
| Quiet | −25 % Lärm | × 1,2 | ab Rare |
| Reinforced | +5 Prozentpunkte Schutz (Rüstung) | × 1,2 | ab Rare |
| Masterwork | zwei Präfixe zugleich | × 1,6 | ab Epic |

## Invarianten
| # | Regel | Erfüllt |
| --- | --- | --- |
| 1 | Kaufpreis mindestens 1,6× Verkaufswert, auch mit Rang, Vorliebe, Tagesgesuch und Old World zusammen | 109 / 109 |
| 2 | Jeder Barter-Deal liegt im erlaubten Band (ohne ersetzte) | 81 / 81 |
| 3 | Kein Rezept bringt beim Verkauf mehr als Zutaten plus Gebühr | 88 / 88 |
| 4 | Zerlegen einer Tauschware gibt 40 bis 60 % | 19 / 19 |
| 5 | Mittlerer Verkaufswert steigt je Kategorie mit der Seltenheit | 12 / 12 |
| 6 | Jede id existiert im Katalog | 706 / 706 |
