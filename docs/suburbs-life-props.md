# Suburbs: Lebens-Props (`suburbs_life.fbx`)

Erzeugt von `tools/blender/make_suburbs_life.py` (in Blender per `exec(open(pfad).read())`, Lineup-Vorschau mit `LIFE_LINEUP=True` in den Exec-Globals). Eine FBX: `Assets/_Project/Art/Models/Suburbs/suburbs_life.fbx`, **37 Teile**, zusammen etwa 3700 Flächen. **Vor dem Verdrahten: `asset refresh`.**

## Aufbau der FBX

- Jedes Teil ist ein Wurzelobjekt (Empty) mit dem Namen aus der Tabelle. Alle liegen **übereinander im Ursprung**; der Builder nimmt das Kind mit dem Namen (nicht die ganze FBX) als Quelle.
- Konventionen wie im Kit: Unity-Koordinaten, **Vorderseite +z**, Ursprung = Mitte der Grundfläche am Boden, Maße in Metern.
- `COL_*` = Kollisionsquader (Placer macht BoxCollider, entfernt das Mesh). `Anim_*` = bewegtes Teil (Mesh-Merge lässt es einzeln). `Light` = Lichtpunkt (nachts, wie Laternen). `Deco_*` sind bündige Zierteile (leicht aufgeblasen gegen Z-Fighting).
- Farben: nur flache Materialien, überwiegend schon in der Palette (rust, soot, wood, steel ...). **Neu sind rund 30 Farben** (Zeltoliv, Plane, Sand, Wäschefarben, Graffiti, Glühbirnen). `SuburbsPalette` sammelt Farben zur Laufzeit (32x32 = 1024 Plätze), also keine Änderung an der Palette nötig. `Glow_*`-Materialien (`Glow_ember`, `Glow_bulb0..3`, `Glow_lantern`) sind unverwitterte Leuchtfarben.

## Teile (Breite x Tiefe x Höhe in m)

| Name | Maße | COL | Pivot / Hinweise |
|---|---|---|---|
| Wreck_Burned | 1,9 x 3,8 x 1,9 | 1 (Car) | ausgebrannt, Haube offen; COL ohne Haube (1,7 x 3,8 x 1,35) |
| Wreck_Flipped | 2,0 x 4,2 x 1,7 | 1 | Auto auf dem Dach, Räder oben |
| Wreck_Pickup | 1,9 x 5,2 x 1,5 | 1 | auf Betonklötzen, ohne Räder |
| Cart_Overturned | 1,2 x 1,1 x 0,7 | 0 | umgekippter Einkaufswagen, Drehung eingebacken |
| Mattress | 2,1 x 1,6 x 0,35 | 0 | flach, leicht gedreht |
| Sandbags | 2,4 x 0,4 x 0,8 | 1 | Barrikade, vier Lagen, Deckung |
| Tent_Small | 2,5 x 2,9 x 1,3 | 1 | Eingang auf +z |
| Tarp_Shelter | 3,2 x 2,4 x 2,1 | 2 (nur Hinterpfosten) | Plane fällt nach vorn (+z) ab, darunter Schlafsack, Kiste |
| Campfire | 2,3 x 1,4 x 0,4 | 0 | `Light` bei y=0,8, `Deco_Embers` (Glow). Ring-Radius 0,55, Baumstumpf-Sitze links und rechts |
| Crates_Stack | 2,2 x 1,3 x 1,6 | 1 | |
| Barrels_Group | 1,5 x 2,3 x 0,9 | 1 | drei stehende Fässer und ein liegendes |
| JerryCans | 1,3 x 0,8 x 0,5 | 0 | |
| RoadSign_Bent | 0,6 x 0,6 x 2,5 | 0 | Stoppschild, Mast verbogen |
| Cones | 0,7 x 0,5 x 0,6 | 0 | ein stehender, ein umgekippter Kegel |
| Dumpster | 2,0 x 1,9 x 1,6 | 1 | Deckel offen, Müll davor |
| BusStop_Wreck | 3,3 x 1,6 x 2,7 | 2 (Rückwand, Bank) | offen zur +z-Seite |
| Billboard_Torn | 3,9 x 0,7 x 4,7 | 2 (Pfosten) | Tafel zeigt +z, Plakatreste |
| Clothesline_Colorful | 4,0 x 0,1 x 1,9 | 0 | `Anim_Cloth0..5`: **Pivot sitzt an der Leine (y=1,8)**, Stoff hängt darunter; um lokale z oder x schwingen lassen. Ersetzt `Clothesline` |
| Toys_Pile | 1,0 x 0,9 x 0,3 | 0 | |
| Bike_KidsFallen | 1,2 x 0,7 x 0,4 | 0 | liegt auf der Seite |
| Gnome_Green | 0,6 x 0,3 x 0,6 | 0 | mit Angel und Pilz |
| Gnome_Fallen | 0,5 x 0,5 x 0,25 | 0 | umgefallen, Mütze daneben |
| BirdFeeder | 0,4 x 0,4 x 2,1 | 0 | |
| Scarecrow | 1,7 x 0,6 x 2,0 | 0 | fürs Feld |
| Couch_Outdoor | 2,3 x 1,8 x 0,9 | 1 | Kissen daneben |
| Fridge_Dumped | 0,9 x 0,8 x 1,7 | 1 | Tür offen |
| Graffiti_Tag | 1,8 x 0,04 x 1,2 | 0 | **Wand-Decal**, flach, ohne Hintergrund. Ursprung am Boden, die Farbe beginnt bei y=0,1. An die Wand setzen (z = Wandkante + 0,02), Höhe frei wählbar |
| Graffiti_Face | 1,2 x 0,04 x 1,4 | 0 | Decal, Farbe ab y=0,15 |
| Graffiti_Poster | 1,0 x 0,03 x 1,5 | 0 | Decal, Farbe ab y=0,15 |
| Board_Graffiti | 2,2 x 0,2 x 1,9 | 1 | freistehende Sperrholzplatte (Deckung) |
| StringLights | 4,1 x 0,1 x 2,6 | 0 | zwischen zwei Masten, 7 Birnen (`Glow_bulb*`), `Light` in der Mitte bei y=2,0 |
| Lantern_Post | 0,3 x 0,7 x 2,2 | 0 | `Anim_Lantern`: **Pivot am Haken (0, 2,12, 0,5)**, Laterne hängt darunter, um lokale x schwingen (ca. 10 Grad). `Light` ist Kind des Pivots |
| Trash_Burnt | 1,6 x 1,6 x 0,6 | 0 | Asche, Fass, Säcke |
| Tree_Fallen | 5,2 x 2,2 x 1,8 | 1 (Stamm 4,0 x 0,8 x 0,7) | Stamm liegt entlang x, Krone am +x-Ende |
| Planter_Overgrown | 1,3 x 0,7 x 1,1 | 0 | |
| **Swing_Fixed** | 3,5 x 1,7 x 2,5 | 2 (Endgestelle) | A-Gestell, Oberstange bei y=2,4. **`Anim_SwingSeat0/1`**: leere Pivots genau an der Oberstange (x=-0,6 und +0,6, y=2,34); Ketten und Sitz hängen als Kinder darunter (Sitz bei y=0,56 über dem Boden). Pendeln = Pivot um **lokale x-Achse** drehen (+-30 Grad). Ersetzt `Swing` |
| **Seesaw_Fixed** | 0,7 x 3,0 x 0,8 | 1 (Fuß) | **`Anim_SeesawBoard`**: Pivot auf der Drehachse (0, 0,52, 0). Kippen um **lokale x-Achse** bis +-18 Grad, dann berühren die Enden fast die Reifenstopper. Brett liegt entlang z |

## Verdrahten (Hinweise)

- Maße für `SuburbsKit.Add(name, breite, tiefe, höhe, solid)`: Spalten oben. `solid` = Spalte COL > 0.
- Swing/Seesaw: Der `SuburbsMeshMerge` lässt `Anim_*` einzeln, also bleibt das Pendeln möglich. Im alten `Swing.fbx` hingen Sitz und Ketten nicht an einem Pivot; die neue Schaukel ersetzt sie, Seesaw ist neu für den Spielplatz.
- Nachtlicht: `Light`-Empties (Campfire, StringLights, Lantern_Post) wie bei Laternen und Feuertonnen an `NightLights` hängen.
- Poly-Budget: jedes Teil 30 bis 220 Flächen (Planter und Barrels die meisten), alles ohne Texturen.
- Der Lineup-Test in Blender (Material-Ansicht, alle 37 Teile einzeln gerendert) zeigte keine schwebenden oder durchhängenden Teile; Teile sind auf y=0 gesetzt (Abweichung unter 7 cm).
