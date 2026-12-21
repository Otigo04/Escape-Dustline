# Prop-Kit neu (Teil A) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Jedes Prop der Maps Valeria und Suburbs wird im Stil der freigegebenen Musterstücke (`docs/devlog/props-muster/`) neu gebaut, ohne dass die Unity-Seite etwas merkt außer besserem Aussehen.

**Architecture:** Neue Bauten liegen pro Familie in `tools/blender/kit2/<familie>.py` und überschreiben die gleichnamigen alten Funktionen in `make_suburbs_props.py`, `make_suburbs_life.py` und `make_valeria_kit.py` über einen Override-Haken. Ein Vertragsprüfer (`kit2/contract.py`) baut alt und neu nebeneinander, vergleicht Namen, Sondernamen-Kinder, Grundfläche und Höhe, zählt Dreiecke und rendert ein Vergleichsblatt aus Spielkamera-Sicht. Die Familien laufen parallel, jede in ihrem eigenen Blender ohne Fenster.

**Tech Stack:** Blender 4.3 (bpy, bmesh), headless `/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python-expr`, Unity 6000.7.1f1 per Unity-CLI für den Import.

## Global Constraints

- Stilregeln aus der Spec, Abschnitt A: Bevel 1–4 cm mit 1 Segment, flach schattiert, 2–3 Töne pro Materialgruppe, Gebrauchsspuren, von oben lesbare Silhouette (Kamera 50° Neigung, 45° Drehung).
- Budget: kleines Prop bis 600 Dreiecke, Fahrzeug bis 1.200, Haus bis 3.000. Gilt für das ausgewertete Mesh ohne `COL_*`.
- Vertrag mit Unity, gilt für jedes Prop: gleicher Wurzelname, Ursprung = Mitte der Grundfläche am Boden, vorne = +z (Unity), Grundfläche (x/z) höchstens ±10 % vom alten Prop, Höhe höchstens ±15 %. Alle Kinder mit Sondernamen bleiben mit gleichem Namen und gleicher Aufgabe erhalten: `COL_*`, `Anim_*` (Pivot-Empty mit Mesh darunter), `Light`, `Crown*`, `Wing_*`, `Deco_Roof*`.
- Nur flache Materialien über `M(key, hex)`/Palette. Keine Texturen, keine neuen Shader.
- Blender immer headless starten, nie über das MCP in Orhans offenem Blender.
- Kein FBX-Export in den Familien-Tasks. Exportiert wird erst in Task 6.

---

### Task 0: Gemeinsame Basis `kit2`

**Files:**
- Create: `tools/blender/kit2/__init__.py` (leer)
- Create: `tools/blender/kit2/bev.py`: Bevel-Helfer aus `muster_props.py` (`box`, `cyl`, `prism`, `blob`, `patch`, `loft`, `seg`), umgestellt auf die Konvention der Kits (Unity-Koordinaten über `U()`, Material über `M()`, Parent-Pflicht).
- Create: `tools/blender/kit2/contract.py`: `check(name, old_fn, new_fn, budget) -> dict` und `sheet(pairs, png)`.
- Create: `tools/blender/kit2/run.py`: Einstieg ohne Fenster, `--family <name>` baut alle Props der Familie alt/neu, prüft sie und schreibt `docs/devlog/props-kit2/<familie>.png` und `<familie>.json`.
- Modify: `tools/blender/make_suburbs_props.py`, `make_suburbs_life.py`, `make_valeria_kit.py`: direkt vor `build_all()` den Haken `kit2.overrides.apply(globals())` einbauen. Er ersetzt Funktionen mit gleichem Namen aus allen `kit2/<familie>.py` (in `make_suburbs_life.py` zusätzlich die Einträge in `PROPS`).

**Interfaces:**
- Produces: `kit2.bev.box(name, size, center, mat, parent, bevel=0.02, rot_y=0, tone=None)` usw.; `kit2.contract.check(...)`; Befehl `Blender -b --factory-startup --python tools/blender/kit2/run.py -- --family <f>`; jede Familiendatei exportiert `PROPS = {"<AlterName>": fn}`.

- [ ] Step 1: `contract.check` gegen ein unverändertes Prop laufen lassen (alt gegen alt). Erwartet: `ok: true`, gleiche Dreiecke.
- [ ] Step 2: Absichtlich falsches Testprop (ohne `COL_*`, 30 % breiter). Erwartet: `ok: false` mit beiden Fehlern im Text.
- [ ] Step 3: Haken einbauen und alle drei `make_*`-Skripte mit `EXPORT=False` ohne Fenster laufen lassen. Erwartet: keine Fehler, gleiche Objektnamen wie vorher.
- [ ] Step 4: Commit `feat(art): kit2 base with bevel helpers, contract check and override hook`.

### Task 1: Familie Fahrzeuge (Agent)

**Files:** Create `tools/blender/kit2/vehicles.py`
**Props:** Car_Kombi, Car_Small, Car_Van, Wreck_Kombi, Wreck_Van (`make_suburbs_props.car`), Wreck_Burned, Wreck_Flipped, Wreck_Pickup, Cart_Overturned, Bike_KidsFallen (`make_suburbs_life`), Bicycle (`make_suburbs_props`), HayCart (`make_valeria_kit`). Maßstab ist das Muster-Auto aus `muster_props.build_car`.

- [ ] Step 1: Jedes Prop neu bauen, `run.py --family vehicles`.
- [ ] Step 2: Alle Einträge in `vehicles.json` `ok: true`, Vergleichsblatt mit `look`/Read ansehen und nachbessern, bis jedes Prop klar besser ist.
- [ ] Step 3: Commit `feat(art): detailed vehicles and wrecks (kit2)`.

### Task 2: Familie Pflanzen und Feld (Agent)

**Files:** Create `tools/blender/kit2/plants.py`
**Props:** Tree_Leaf, Tree_Pine, Bush, Hedge (`make_suburbs_props`), Tree_Fallen, Planter_Overgrown (`make_suburbs_life`), VegBed (`make_suburbs_props`), HayBale, Haystack (`make_valeria_kit`).
**Auftrag aus der Freigabe:** Baumkrone und Busch dürfen nicht mehr wie einzelne Kugeln aussehen: verschmolzene Büschel, Kronenrand mit Zacken, dunklere Unterseite. Heu ohne das graue Rohr, loses Heu mit Volumen. `Crown*`-Kinder bleiben, denn der Waldrand nutzt sie.

- [ ] Step 1–3 wie Task 1, Commit `feat(art): fuller trees, bushes, hedges and hay (kit2)`.

### Task 3: Familie Zäune, Straße und Dorf (Agent)

**Files:** Create `tools/blender/kit2/street.py`
**Props:** Fence_Wood, Fence_Wire, Lamp, Mailbox, TrashBin, Bench, Roadblock, Fountain (`make_suburbs_props`), RoadSign_Bent, Cones, Dumpster, BusStop_Wreck, Billboard_Torn, Lantern_Post (`make_suburbs_life`), Fence_Rural, Trough, Well, Sign_Valeria (`make_valeria_kit`).
**Neue Rand-Props** (neue Namen, kein Vergleich, nur Budget): `Wall_Garden` (2 m Stück), `Wall_Stone` (2 m Bruchstein), `Gate_Garden`, `Pole_Power` (mit Leitungsansatz), `Hydrant`, `Sign_Street`, `Mailbox_Row`, `Bins_Group`. Zaunlatten hell halten (Freigabe-Hinweis: im Schatten nicht blau-grau).

- [ ] Step 1–3 wie Task 1, Commit `feat(art): detailed fences, street furniture and edge props (kit2)`.

### Task 4: Familie Lager, Kram, Garten, Tiere (Agent)

**Files:** Create `tools/blender/kit2/life.py`
**Props:** Sandbags, Tent_Small, Tarp_Shelter, Campfire, Crates_Stack, Barrels_Group, JerryCans, Mattress, Couch_Outdoor, Fridge_Dumped, Trash_Burnt, Toys_Pile, Gnome_Green, Gnome_Fallen, BirdFeeder, Scarecrow, Clothesline_Colorful, StringLights, Graffiti_Tag, Graffiti_Face, Graffiti_Poster, Board_Graffiti, Swing_Fixed, Seesaw_Fixed (`make_suburbs_life`); FireBarrel, Shed, Clothesline, Gnome, Swing, Slide, Cat, Dog, Crow (`make_suburbs_props`). Maßstab ist der Muster-Schuppen. `Anim_*`, `Light` und `Wing_*` bleiben unverändert in Funktion.

- [ ] Step 1–3 wie Task 1, Commit `feat(art): detailed camp, junk, garden and animal props (kit2)`.

### Task 5: Familie Landmarken Valeria (Agent)

**Files:** Create `tools/blender/kit2/landmarks.py`
**Props:** Windmill, Silo, Watchtower (`make_valeria_kit`). Das Budget für Landmarken ist das Hausbudget (3.000). `Anim_Rotor` bleibt.
Häuser und Suburbs-Landmarken folgen in Teil B, weil ihre Maße sich mit dem Layout ändern.

- [ ] Step 1–3 wie Task 1, Commit `feat(art): detailed windmill, silo and watchtower (kit2)`.

### Task 6: Export und Abnahme in Unity (Hauptsitzung)

- [ ] Step 1: Die drei `make_*`-Skripte mit Export ohne Fenster laufen lassen, danach `unity command asset refresh` und warten, bis `compiling: false`.
- [ ] Step 2: `Dustline > Build Valeria` und den Suburbs-Builder laufen lassen (Szenen offen nur über den Editor).
- [ ] Step 3: EditMode-Tests per `unity command test run --mode editor`. Erwartet: alle grün wie vorher.
- [ ] Step 4: Draw Calls an den Messpunkten aus `docs/next-session.md` (Handy-Asset) messen. Erwartet: nicht höher als vorher, Abweichung ±5.
- [ ] Step 5: Screenshots pro Zone aus der Spielkamera, vorher/nachher nach `docs/devlog/props-kit2/`.
- [ ] Step 6: Commit `feat(art): export kit2 props, rebuild Valeria and Suburbs`, `docs/next-session.md` aktualisieren.
