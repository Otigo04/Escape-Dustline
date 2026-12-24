# Gemini-Bestellliste (Stand 24.12.2026)

**Erledigt am 24.12.2026:** alle sechs Sheets und das Porträt sind geliefert und eingebaut. Diese Liste bleibt als Vorlage für die nächste Bestellung.

Ersetzt die offenen Punkte der älteren Listen. Geprüft gegen Code, Kataloge und Bilddateien: Alles, was hier nicht steht, ist schon da.

## So geht es

1. Je Sheet einen Auftrag: **Vorspann + Liste des Sheets** in Gemini einfügen.
2. Datei genau so speichern wie angegeben, zum Beispiel `sheet_01_ui.png`, direkt nach `Icon Dump/`.
3. Bescheid geben. Zuschneiden, Benennen und Einbauen macht Claude (`tools/slice_sheets.py`).

**Wichtig für das Zuschneiden:** Raster und Reihenfolge einhalten, zwischen den Motiven bleibt deutlich Luft, keine Linien und kein Text. Transparent ist am besten, sonst ein einfarbiger Hintergrund, der im Motiv nicht vorkommt. Kein aufgemaltes Schachbrett. Fehlt ein Motiv oder ist die Reihenfolge anders: kurz dazusagen.

## Vorspann für die Sheets 1 bis 6

> Create one sprite sheet for a mobile game: a strict grid of {COLUMNS} columns and {ROWS} rows, square cells of equal size, exactly one icon centered in every cell, each filling about 75 percent of its cell, with wide empty space between the icons. No grid lines, no frames, no text, no letters, no numbers. Plain transparent background (if that is not possible: one flat solid magenta #FF00FF, no checkerboard, no shadow on the ground). Style: clean hand-painted low-poly mobile game icons, slightly worn, post-apocalyptic but friendly, dark outline #1E2230, soft light from the top left, rich but not oversaturated colors. All icons share the same style, line width and light. The icons, row by row from left to right:

Am besten ein vorhandenes Icon aus `Assets/_Project/UI/Icons` als Stilvorlage mit hochladen, zum Beispiel `medkit.png` oder `toolkit.png`.

---

## P1: zuerst, hier fehlt etwas oder ein Ersatzbild ist zu sehen

### Sheet 1: `sheet_01_ui.png` (4 Spalten, 4 Zeilen)

Kisten, Kristallpakete (heute haben alle fünf Pakete dasselbe Bild) und Bundles.

| Platz | Datei | Motiv (englisch einfügen) |
|---|---|---|
| 1.1 | `case_junk` | open metal storage case full of screws, gears and scrap |
| 1.2 | `case_ammo` | open olive ammo storage case with cartridges and one grenade |
| 1.3 | `case_medical` | open white medical storage case with red cross, bandages and pills |
| 1.4 | `ui_keyring` | big steel key ring with five different keys |
| 2.1 | `crystals_500` | small handful of blue crystals |
| 2.2 | `crystals_1000` | small cloth pouch filled with blue crystals |
| 2.3 | `crystals_2000` | wooden box filled with blue crystals |
| 2.4 | `crystals_5000` | open treasure chest overflowing with blue crystals |
| 3.1 | `crystals_10000` | mine cart heaped with huge glowing blue crystals |
| 3.2 | `bundle_starter` | bundle: backpack, pistol and a few crystals tied with a ribbon |
| 3.3 | `bundle_raider` | bundle: rifle, armor vest and ammo boxes on a weapon crate |
| 3.4 | `bundle_founder` | golden chest with an orange cowboy hat and crystals, most precious of all |
| 4.1 | `bundle_builder` | bundle: hammer, planks, metal bars and a blueprint roll |
| 4.2 | `skill_quiet` | boot stepping softly on a feather |
| 4.3 | `skill_luck` | four-leaf clover on a gold coin |
| 4.4 | `skill_pocket` | jacket pocket with a hidden item peeking out |

### Sheet 2: `sheet_02_quests_events.png` (4 Spalten, 4 Zeilen)

Heute zeigen neun Aufgabenarten dasselbe Rucksack-Symbol. Die Event-Symbole kommen in den Event-Hinweis im Raid.

| Platz | Datei | Motiv |
|---|---|---|
| 1.1 | `quest_visit` | folded map with an orange location pin |
| 1.2 | `quest_place` | hand putting a small device on the ground, arrow down |
| 1.3 | `quest_streak` | three small flames in a row, rising in size |
| 1.4 | `quest_raids` | raid gate with a road leading through it |
| 2.1 | `quest_heal` | hand wrapping a bandage around an arm |
| 2.2 | `quest_use` | hand pulling a big lever |
| 2.3 | `quest_state` | glowing eye inside a checklist circle |
| 2.4 | `quest_fetch` | hand grabbing a brown package |
| 3.1 | `event_loot` | supply crate on a parachute |
| 3.2 | `event_danger` | red warning triangle with a flame |
| 3.3 | `event_weather` | dark storm cloud with dust swirl and lightning |
| 3.4 | `event_alarm` | ringing siren lamp, red light |
| 4.1 | `event_vehicle` | runaway cart with speed lines |
| 4.2 | `event_people` | travelling trader with a broken wagon wheel |
| 4.3 | `event_animals` | angry hen with flying feathers |
| 4.4 | `event_mystery` | old lantern glowing in blue fog |

### Sheet 3: `sheet_03_items.png` (3 Spalten, 3 Zeilen)

Neun Gegenstände, die sich ein fremdes Bild leihen (Boss-Trophäen zeigen den Goldring).

| Platz | Datei | Motiv |
|---|---|---|
| 1.1 | `warlord_crown` | crude crown welded from hubcaps and metal teeth |
| 1.2 | `captain_signet` | heavy silver signet ring with a tower seal |
| 1.3 | `foreman_key` | big sooty iron master key with a gear-shaped handle |
| 2.1 | `q_morning_tape` | audio cassette with a small sunrise drawn on the label |
| 2.2 | `q_berth_order` | stamped harbor paper with an anchor and a banana sticker |
| 2.3 | `q_class_register` | worn school class register, blue cover, with a pencil |
| 3.1 | `q_halden_log` | water-stained ship's logbook with an anchor on the cover |
| 3.2 | `q_name_book` | thick little notebook with a white line and a cat paw print on the cover |
| 3.3 | `q_song_list` | long handwritten song list with music notes and a wine stain, no readable letters |

### Einzelbild: `portrait_tailor.png` (hochkant oder quadratisch)

Der einzige Händler ohne gemaltes Porträt. Als Stilvorlage `Assets/_Project/Resources/Portraits/quartermaster.png` hochladen.

> Upper body portrait of a camp tailor in exactly the same art style as the attached picture: dark skin, red hair tied up in a small bun, round glasses with light blue lenses, yellow work shirt, measuring tape around the neck, scissors in one hand, friendly look. Transparent background, no text.

---

## P2: vorhanden, sieht aber nach 3D-Modell statt nach gemaltem Icon aus

### Sheet 4: `sheet_04_gear.png` (4 Spalten, 4 Zeilen)

| Platz | Datei | Motiv |
|---|---|---|
| 1.1 | `assault_rig` | black assault vest with many pouches |
| 1.2 | `ghillie_poncho` | green camouflage poncho made of leaves |
| 1.3 | `gas_mask` | olive gas mask with two filters |
| 1.4 | `exo_greaves` | yellow and black mechanical exoskeleton boots |
| 2.1 | `juggernaut_helm` | massive brown steel helmet with a narrow slit |
| 2.2 | `juggernaut_suit` | massive brown and red plate armor for the torso |
| 2.3 | `juggernaut_boots` | massive armored boots, brown steel |
| 2.4 | `medic_vest` | white vest with red cross and pouches |
| 3.1 | `padded_jacket` | brown quilted jacket |
| 3.2 | `windbreaker` | teal windbreaker jacket |
| 3.3 | `scav_coat` | patched olive scavenger coat |
| 3.4 | `scav_goggles` | brown leather cap with goggles |
| 4.1 | `night_ops_helmet` | dark helmet with green night vision goggles |
| 4.2 | `sling_bag` | purple and olive sling bag |
| 4.3 | `tactical_pack` | green tactical backpack |
| 4.4 | `military_ruck` | large olive military rucksack |

### Sheet 5: `sheet_05_camp.png` (4 Spalten, 4 Zeilen)

| Platz | Datei | Motiv |
|---|---|---|
| 1.1 | `deco_banner` | camp banner on a pole, orange cloth |
| 1.2 | `deco_barrel` | rusty red barrel |
| 1.3 | `deco_bench` | wooden bench |
| 1.4 | `deco_campfire` | campfire with stones |
| 2.1 | `deco_crate` | wooden supply crate |
| 2.2 | `deco_fence` | piece of a plank fence |
| 2.3 | `deco_lamp` | camp street lamp, warm light |
| 2.4 | `deco_sandbags` | stack of sandbags |
| 3.1 | `deco_tent` | small patched tent |
| 3.2 | `deco_tree` | small tree in a pot |
| 3.3 | `ui_flag` | orange flag on a pole |
| 3.4 | `frag_grenade` | green fragmentation grenade |
| 4.1 | `silent_soles` | soft dark shoes with felt soles |
| 4.2 | `sneakers` | red and white sneakers |
| 4.3 | `perk_xp` | open book with a green star |
| 4.4 | `perk_trader` | handshake in front of a gold coin |

---

## P3: schön zu haben

### Sheet 6: `sheet_06_bosses.png` (4 Spalten, 3 Zeilen)

Köpfe für Codex und Kopfgeld-Aufgaben, heute zeigen alle Bosse dieselbe Krone. Im Vorspann „icon“ durch „head and shoulders portrait of a boss character“ ersetzen.

Reihe 1: `boss_warlord`, `boss_captain`, `boss_reaper`, `boss_foreman`
Reihe 2: `boss_dynamo`, `boss_compactor`, `boss_switchman`, `boss_powderman`
Reihe 3: `boss_dschungelmungel`, `boss_bullnuss`, `boss_poacher`, `boss_paulingo`

---

## Nicht nötig

- **Kartenbilder** für Quarry, Harbor, Old Town und Checkpoint: macht Claude aus dem Spiel, wie bei den anderen sechs Karten.
- **Panels, Knöpfe, Rahmen, Slots, Logo:** vollständig.
