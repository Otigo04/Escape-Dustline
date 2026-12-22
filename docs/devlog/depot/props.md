# Tungelheim Depot: Ausstattung (P3)

Quelle `tools/blender/depot/props.py`, Kinder und Lampenpunkte in `kit_props.json`. Maße Breite x Höhe x Tiefe in Metern, Front +z.
Bilder: `props_board.png` (Text nur zur Probe eingesetzt, im Modell sind die Felder leer), `props_signals.png`, `props_square.png`, `props_station.png`, `props_yard.png`, `props_stories.png`.

| Name | Maße | Dreiecke | Zweck |
|---|---|---|---|
| `Depot_Board` | 8,00 x 3,21 x 0,54 | 1338 | Fallblatt-Tafel der Halle, Felder `Flap_<Zeile>_<Spalte>` |
| `Depot_Gantry` | 16,00 x 7,00 x 1,00 | 1771 | Signalbrücke über Haupt- und Bahnsteiggleis, vier schaltbare Lampen |
| `Depot_Signal` | 2,00 x 5,19 x 0,80 | 680 | Formsignal, `Anim_Arm` waagerecht = Halt, 45 bis 60 Grad um z = Fahrt |
| `Depot_Barrier` | 5,87 x 2,07 x 0,90 | 603 | Schranke, in Ruhe zu, `Anim_Arm` +80 Grad um z = offen, zwei Blinklampen |
| `Depot_Bell` | 1,23 x 3,12 x 0,96 | 476 | Läutewerk, `Anim_Arm` ist der Hammer (-14 bis 8 Grad um z) |
| `Depot_ClockPillar` | 1,63 x 5,00 x 1,62 | 727 | Uhrensäule mit vier Zifferblättern, steht auf 4:15 |
| `Depot_Tram` | 2,66 x 3,42 x 10,00 | 1855 | gestrandete Straßenbahn Linie 4, Deckung auf dem Vorplatz |
| `Depot_Kiosk_A` | 2,94 x 3,00 x 2,40 | 754 | Zeitungskiosk, Theke nach +z |
| `Depot_Kiosk_B` | 2,94 x 2,98 x 2,40 | 1482 | Kaffeekiosk mit Riesentasse, Theke nach +z |
| `Depot_MailCar` | 2,02 x 2,18 x 4,50 | 1187 | Postauto, hintere Türen offen, Säcke geladen |
| `Depot_Bench` | 2,36 x 1,08 x 0,80 | 296 | Bahnsteigbank |
| `Depot_Luggage_A` | 1,69 x 1,38 x 1,26 | 491 | Kofferberg einer Familie |
| `Depot_Luggage_B` | 1,49 x 1,46 x 1,13 | 461 | aufgeplatzter Schrankkoffer mit Abendkleidern |
| `Depot_Luggage_C` | 1,03 x 0,94 x 1,07 | 372 | Koffer mit leerem Vogelkäfig |
| `Depot_LuggageCart` | 1,50 x 1,78 x 2,64 | 1364 | Gepäckkarren, voll beladen |
| `Depot_Lamp` | 1,70 x 4,30 x 0,50 | 420 | Bahnsteiglampe mit zwei Kugeln |
| `Depot_TicketDesk` | 4,16 x 2,70 x 1,36 | 718 | Fahrkartenschalter, Fenster nach +z |
| `Depot_WaitingRow` | 3,20 x 1,23 x 1,44 | 553 | Wartebänke Rücken an Rücken |
| `Depot_Phone` | 1,22 x 2,78 x 1,22 | 577 | Telefonzelle, Tür angelehnt, Hörer hängt |
| `Depot_Planter` | 2,05 x 2,03 x 1,87 | 465 | Steinschale mit halb vertrockneter Palme |
| `Depot_Statue` | 3,15 x 4,25 x 2,36 | 1115 | geflügeltes Rad der Bahngesellschaft, „ON TIME“ |
| `Depot_Chandelier` | 2,80 x 2,40 x 2,79 | 895 | Kronleuchter, Ursprung unten, hängt am Punkt 2,4 m darüber |
| `Depot_Track_Straight` | 3,00 x 0,32 x 6,00 | 289 | 6 m Gleis, kachelt entlang z, Schienenoberkante 0,12 m |
| `Depot_Switch` | 2,70 x 1,73 x 0,96 | 475 | Handweiche mit Laterne, `Anim_Arm` 0 bis 62 Grad um z |
| `Depot_Buffer` | 2,90 x 1,65 x 2,21 | 527 | Prellbock, Gleis kommt aus +z, rote Lampe |
| `Depot_WheelSets` | 2,02 x 1,19 x 3,69 | 850 | drei Radsätze |
| `Depot_RailStack` | 6,09 x 0,92 x 1,94 | 442 | Schienenstapel |
| `Depot_SleeperPile` | 2,60 x 1,19 x 2,42 | 267 | Schwellenstapel |
| `Depot_CoalHeap_A` | 5,22 x 1,95 x 4,26 | 336 | große Kohlehalde mit Schaufel |
| `Depot_CoalHeap_B` | 3,05 x 1,05 x 2,58 | 233 | kleine Halde mit Schubkarre |
| `Depot_SteamCrane` | 3,00 x 6,00 x 6,04 | 1788 | Dampfkran mit Greifer, Ausleger nach +z |
| `Depot_Handcar` | 1,70 x 1,60 x 2,71 | 1070 | Draisine (Ausgang), `Anim_Arm` wippt ±15 Grad um x |
| `Depot_MailBag` | 1,12 x 0,72 x 1,07 | 213 | abgeworfener Postsack, ohne Kollision |
| `Depot_Mannequin` | 0,90 x 1,94 x 0,60 | 482 | Schaufensterpuppe, winkt mit Koffer, ohne Kollision |
| `Depot_St_NameBoard` | 4,99 x 2,79 x 0,82 | 607 | Stationsschild TUNGELHEIM, von beiden Seiten lesbar |
| `Depot_St_LostChildren` | 2,54 x 2,58 x 1,21 | 921 | Treffpunkt für verlorene Kinder, nur ein Teddy wartet |
| `Depot_St_TimetablePillar` | 1,83 x 3,50 x 1,80 | 724 | Litfaßsäule, alle Züge durchgestrichen bis auf einen |
| `Depot_St_LuggageCat` | 1,45 x 1,53 x 1,22 | 517 | Bahnhofskatze auf dem Kofferberg |
| `Depot_St_ShoeShine` | 1,53 x 2,36 x 1,66 | 566 | Schuhputzstand, ein geputzter Schuh steht noch da |
| `Depot_St_Piano` | 1,85 x 1,73 x 1,66 | 803 | Klavier der Wartehalle, Hut mit Münzen |
| `Depot_St_Queue` | 3,50 x 2,07 x 1,46 | 1226 | Schlange für die 4:15, nur das Gepäck steht noch an |
| `Depot_St_CafeTable` | 1,79 x 1,25 x 1,63 | 633 | Tisch für zwei, ein Stuhl umgeworfen |

Zusammen 42 Modelle, 31569 Dreiecke.

## Hinweise

- **Tafel:** gelesen von +z, für die Spielkamera um 180 Grad drehen. Zeile 0 ist oben; Spalte 0 Zeit (5 Zeichen), 1 Zug (11), 2 Gleis (2). Zeichenabstand 0,361 m, Feldhöhe 0,37 m. Die Punkte sind die Feldmitten, ungedreht: Unity-Text braucht dort 180 Grad um y.
- **Schaltbare Lampen** sind eigene Meshes `Light_Red_<n>` / `Light_Green_<n>` mit Material `Glow_Red` / `Glow_Green`. Beim Zusammenfassen der Meshes müssen `Light_*` und `Anim_*` ausgenommen bleiben. Im Modell sind alle an.
- **Signalbrücke:** Gleise bei lokal x +3,5 (`_0`) und -3,5 (`_1`). Um 90 Grad um y gedreht hängt `_0` über dem Hauptgleis. Freie Höhe unter den Nummernschildern 3,9 m.
- **Schranke:** Der Pfosten steht bei lokal x -2,2, nicht in der Mitte.
- **Gleis:** Schienen bei x ±0,76, Oberkante 0,12 m, keine Kollision.
