# Harvest Fields: Entwurf und Arbeitspakete

Stand 22.12.2026. Map-ID `fields`, Szene `Raid_Harvest`, Level 7, Schwierigkeit mittel. Ziel: eine Map, die sich an nichts anderes im Spiel erinnert.

## 1. Die Idee

**Das Feld ist die Map.** Ein goldenes Meer aus Weizen, in dem man verschwindet, und das sich im Raid verändert: Mähdrescher schneiden Schneisen, Feuer frisst Felder, der Sturm nimmt die Sicht. Wer am Anfang gedeckt war, steht am Ende im Stoppelfeld.

Vier Dinge, die es nur hier gibt:
1. **Lebender Weizen:** wiegt im Wind, biegt sich um Figuren, wird geschnitten und verbrannt. Er versteckt Spieler und Gegner.
2. **Der Staubsturm:** einmal je Raid sicher, mit Ansage. Eine Wand aus Staub zieht über die Map, danach sieht 45 s lang niemand weit.
3. **Der Schnitter (The Reaper):** taucht im Weizen unter. Man sieht nur die Spur, die auf einen zukommt.
4. **Die Kathedrale:** ein riesiger Getreidespeicher, von überall zu sehen, innen begehbar.

**Farben:** Gold (Weizen #D9A83A, Schatten #A87424), Rost (#8A4A2A), verblichenes Scheunenrot (#9A3B2E), Himmelblau an Maschinen (#4E7F96), Beton (#B4AC9C). Stimmung: später Nachmittag, warmes Gegenlicht. Low Poly wie die anderen Maps.

## 2. Grundriss

168 x 168 m, Mitte (0, 0), `Half = 84`. Kamera schaut aus -x/-z, Start in dieser Ecke. +z ist Norden. Alle Zahlen stehen in `HarvestLayout.cs`; die Punkte hier sind fest, weil andere Pakete sie benutzen.

| Zone | Mitte | Inhalt | Härte |
|---|---|---|---|
| Roadside | (-66, -66) | Start (-72, -70), Landstraße nach Osten, Obststand, Bushaltestelle, umgekippter Getreidelaster | 0.1 |
| Homestead | (-42, -34) | Bauernhaus, rote Scheune, Hühnerhof, Werkstatt, Garten | 0.25 |
| GoldenSea | (0, 6) | Weizen x -32..32, z -22..34; Kornkreis (0, 8) mit Fund in der Mitte, Reihe Vogelscheuchen | 0.35 |
| PivotField | (46, -46) | runder Mais, Radius 24, Beregnungsarm dreht sich um (46, -46) | 0.4 |
| Fairground | (-56, 22) | Verlassenes Erntefest x -76..-38, z 4..42: Platz mit Erntekrone, Riesenrad, Karussell, Festzelt, Buden (statt des Labyrinths, Wunsch von Orhan) | 0.4 |
| Graveyard | (62, 4) | Friedhof der Mähdrescher, x 46..80, z -14..22 | 0.5 |
| Airstrip | (-54, 64) | Graspiste x -78..-28, z 58..72, Hangar, Windmühle, Sonnenblumen | 0.45 |
| Cathedral | (6, 58) | Getreidespeicher (Halle 22 x 14 m, begehbar), 6 Silos, Förderbrücke, Gleis z 78 | 0.6 |
| ThreshingFloor | (58, 58) | Arena des Reapers: Stoppelkreis Radius 13, darum Weizenring bis Radius 24 | 0.75 |

**Ausgänge:** `county_road` „County Road“ (76, -72) immer offen · `grain_train` „Grain Train“ (30, 74) öffnet nach 300 s · `airstrip` „Crop Duster“ (-70, 66) Rufausgang.
**Uhr:** 16 min. **Boss-Heim:** (58, 58), Leine 30 m.

**Quest-Orte** (ID, Punkt, Radius): `h_farmhouse` (-46, -40) 5 · `h_barn` (-36, -26) 6 · `h_crop_circle` (0, 8) 5 · `h_pivot` (46, -46) 5 · `h_fair` (-57, 23) 5 · `h_graveyard` (62, 4) 8 · `h_hangar` (-40, 66) 6 · `h_windmill` (-74, 52) 4 · `h_cathedral` (6, 58) 8 · `h_threshing_floor` (58, 58) 10 · `h_fruit_stand` (-60, -62) 4

## 3. Regeln fürs Spiel

- **Weizen** (1,5 m): keine Kollision, bremst nicht. Wer darin steht und 1,5 s nicht geschossen hat, wird erst ab 7 m gesehen. Rennen verdoppelt das auf 14 m. Schüsse verraten immer. Gilt für beide Seiten: Lebensbalken und Marker von Gegnern im Weizen erst ab 9 m.
- **Mais** (2,6 m): auf dem Pivot-Feld wie Weizen.
- **Sonnenblumen** (1,8 m): wie Weizen.
- Geschnitten oder verbrannt = keine Deckung mehr, bis zum Ende des Raids.
- **Ereignisse** (`HarvestDirector`): Staubsturm immer einmal (zwischen 30 und 55 % der Uhr), dazu zwei aus vier:
  - *Combine Run:* führerloser Mähdrescher fährt eine Bahn durchs Goldene Meer, schneidet 5 m breit, Mähwerk tödlich mit klarer Warnung, verliert Loot.
  - *Field Fire:* ein Feld brennt, Wind treibt es, Schaden im Feuer, lässt Asche zurück. Höchstens 35 % des Weizens.
  - *Supply Drop:* Sprühflugzeug überfliegt die Map und wirft eine Kiste in ein Feld, Rauch markiert sie.
  - *Night Shift:* Beregnungsarm dreht schneller und spritzt: Matsch bremst, Regen löscht Feuer, Gegner kommen nachsehen.
- **The Reaper:** hager, Kapuze aus Sackleinen, Strohhut, Sense aus einem Mähbalken. Phasen bei 65 % und 30 %.
  1. *Sweep:* Kegel 5 m, 1,0 s Warnung, schneidet Weizen.
  2. *Sickle:* geworfene Sichel fliegt eine Bahn und kommt zurück, rote Linie als Warnung.
  3. ab 65 % *Stalk:* taucht im Weizen unter (nicht treffbar), eine Spur läuft auf den Spieler zu, Sprung mit Ring als Warnung. Wo der Weizen geschnitten ist, kann er nicht tauchen: Wer das Feld mäht, nimmt ihm die Waffe.
  4. ab 30 % *Harvest:* zündet den Weizenring an und wirft zwei Sicheln.
  Trophäe `reaper_sickle` „Reaper's Sickle“ (legendär, wie die anderen Boss-Trophäen).

## 4. Grenzen fürs Handy

Je Bild höchstens 130 Draw Calls ohne Gegner. Weizen: höchstens 60.000 Dreiecke im Bild, ein Material je Pflanze, GPU-Instancing, ohne Transparenz, auf „Low“ halbe Dichte. Keine Speicherzuteilung je Frame. Map im APK höchstens 30 MB, keine Datei über 60 MB.

## 5. Arbeitspakete

**Alle arbeiten im selben Worktree (Branch `harvest-fields`). Jede Datei gehört genau einem Paket.** Wer in einer fremden Datei etwas braucht, meldet es am Ende. Kein `git commit`, `git add`, `git stash`, `git checkout`: Das macht die Hauptsession.

| Paket | Eigene Dateien |
|---|---|
| **M Map** | `Scripts/Raid/Maps/HarvestLayout.cs`, `HarvestDressing.cs`, `HarvestNavCheck.cs`, `HarvestAmbience.cs`; `Editor/Harvest*.cs` außer `HarvestEnemyBuilder.cs`; `SceneNames`, `RaidMaps`, `MapBosses`, `SquadTiers`, `EnemyRoster`, `MapSky`, `MinimapBaker`, `DestructiblesBuilder`, `GroundLook`; Tests `HarvestLayoutTests`, `HarvestSceneTests`, `RaidMapsTests`, `RaidMapAccessTests` |
| **P Props** | `tools/blender/make_harvest_kit.py`, `tools/blender/harvest/`, `Art/Models/Harvest/*.fbx` |
| **W Weizen und Ereignisse** | `Scripts/Raid/Harvest/**`, `Art/Shaders/Harvest*`, `RangedEnemy.cs`, `EnemyHealthBar.cs`; Tests `WheatTests`, `HarvestEventTests` |
| **B Boss** | `Scripts/Enemies/Harvest/**`, `Scripts/Enemies/Industrial/Boss*.cs`, `Editor/HarvestEnemyBuilder.cs`, `tools/blender/reaper/`, `tools/blender/boss_anim.py`, `render_boss_anim.py`, `Art/Models/Harvest/Enemies/`, `Art/Models/BossClips.fbx`, Trophäe; Tests `BossMoveTests`, `ReaperTests` |
| **Q Quests** | `Resources/Quests/*.json`, `Scripts/Quests/**`, `docs/questline-masterplan.md`; Tests `Quest*Tests`, `TraderContentTests` |

### Modelle (Vertrag P → M, W)

Ordner `Art/Models/Harvest/`, Ursprung Mitte der Grundfläche am Boden, Tür/Front +z, Maße in Metern (Breite x, Höhe y, Tiefe z). `COL_*` = Kollision, `Anim_*` = bewegter Teil, `Deck_*` = begehbar, `Light` = Lampenpunkt, `Deco_Roof` = Dach, das beim Betreten ausblendet.

| Datei | Maß | Hinweis |
|---|---|---|
| `Cathedral` | 22 x 24 x 14 | Speicher mit Turm, Halle innen frei, Tore in +z und -z (4 m), `Deco_Roof` = alles über 4 m |
| `GrainSilo` | Ø 7, h 16 | Wellblech, Leiter |
| `ConveyorBridge` | 14 x 12 x 2 | schräg, vom Speicher zum Silo |
| `Combine` | 5.2 x 4 x 8 | Mähwerk vorn (+z), `Anim_Reel`, `Anim_WheelL/R` |
| `Combine_Wreck_A`, `_B`, `_C` | wie Combine | ausgeschlachtet, gekippt, überwachsen |
| `PivotArm` | 24 lang (+z), h 4 | Drehpunkt im Ursprung, `Anim_Wheel*`, `Spray*` als leere Punkte |
| `RedBarn` | 14 x 9 x 10 | begehbar, Tor +z 4 m, `Deco_Roof` |
| `Hangar` | 12 x 6 x 12 | begehbar, offen nach +z, `Deco_Roof` |
| `CropDuster` | 11 x 3 x 8 | Doppeldecker, `Anim_Prop` |
| `Tractor` | 2.4 x 2.6 x 4 | |
| `GrainTruck_Tipped` | 7 x 3 x 3 | Körnerhaufen |
| `GrainWagon` | 3 x 3.6 x 9 | Güterwagen fürs Gleis |
| `FruitStand` | 4 x 2.6 x 2.5 | |
| `ChickenCoop` | 3 x 2.2 x 2.5 | |
| `Scarecrow_A`, `_B`, `_C` | 1.6 x 2.4 x 0.5 | C unheimlich, mit Sense |
| `Corn_Wall` | 2 x 2.6 x 1 | aneinanderreihbar, `COL_` volle Größe |
| `Wheat_Clump`, `Corn_Clump`, `Sunflower_Clump` | 1 x h x 1 | ein Mesh, ein Material, höchstens 60 / 110 / 90 Dreiecke, Vertexfarbe Alpha = Biegegewicht (0 Boden, 1 Spitze) |
| `Stubble_Clump` | 1 x 0.18 x 1 | höchstens 24 Dreiecke |
| `RoundBale`, `BaleStack` | Ø 1.6; 4 x 2.6 x 2 | Deckung |
| `Plow`, `SeedDrill`, `FuelTank`, `Windsock` | klein | |

Kein Clipping: Jedes Modell läuft durch `tools/blender/check_coplanar.py` (Soll 0) und wird von vier Seiten angesehen.

### Schnittstelle Weizen (Vertrag W → B, M)

`Dustline.Raid.Wheat` (`Scripts/Raid/Harvest/Wheat.cs`), Signaturen stehen schon im Code. Außerhalb der Map ist alles wirkungslos und `IsTall` immer `false`. Die Felder kommen aus `HarvestLayout.Fields`.
