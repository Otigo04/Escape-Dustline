# Tungelheim Depot (Rail Depot): Entwurf und Arbeitspakete

Stand 22.12.2026. Map-ID `depot`, Szene `Raid_Depot`, Level 12, Schwierigkeit mittel. Auftrag von Orhan: „richtig extravagant geil“. Texte im Spiel englisch, Dokumente deutsch.

## 1. Die Idee

**Der Fahrplan ist die Map.** Niemand ist mehr da, aber die Züge fahren. Pünktlich. Wer den Fahrplan lesen kann, reist, plündert und überlebt. Wer nicht, steht auf dem falschen Gleis.

Fünf Dinge, die es nur hier gibt:
1. **Züge, auf denen man mitfährt.** Der Güterzug rollt langsam quer über die Map: aufspringen, Kiste plündern, am anderen Ende abspringen. Der Express auf dem Hauptgleis tötet.
2. **Die Fallblatt-Tafel.** Eine riesige Tafel in der Bahnhofshalle und eine kleine Zeile im HUD zeigen, welcher Zug wann auf welchem Gleis kommt. Sie rattert beim Umspringen.
3. **Der Rangierbahnhof, der sich umbaut.** Fünf Gleise voller Wagen sind ein Labyrinth. Alle paar Minuten schiebt eine Lok Wagen weiter: Wege gehen auf, Wege gehen zu.
4. **The 4:15.** Ausgang ist ein Zug. Er kommt bei Raid-Zeit 4:15, wartet kurz und fährt. Wer drin sitzt, ist raus.
5. **Die Drehscheibe.** Bossarena auf einer drehenden Lok-Drehscheibe vor acht Toren. Auf der Tafel darüber steht, aus welchem Tor der nächste Zug kommt.

**Stimmung:** verlassene Pracht. Art-déco-Bahnhof mit Glasdach und einer großen Uhr, gestrandeter Luxuszug, Dampf zwischen den Gleisen, feuchter Abend, Signallampen rot und grün. Gegenbild zu Industrial (kalt, kaputt, grau): hier war es einmal schön.

**Farben:** Flaschengrün #1F4A3D, Burgunder #6B2230, Messing #B98A3C, Creme #D8CBAA, Ruß #2A2B2E, Backstein #7C4A38, Kachel #A9B7A8, nasser Schotter #5D5A57. Leuchtend nur: Signalrot #FF3B2E, Signalgrün #3BE08A, Lampengelb #FFC46B.

**Geschichte:** Konrad Ahlers war Stellwerksmeister. In der letzten Nacht stellte er für den Räumungszug um 4:15 die falsche Weiche. Seitdem lässt er alle Züge pünktlich fahren, damit der eine doch noch ankommt. Ton wie in den Harvest-Quests: leise, menschlich, etwas unheimlich.

## 2. Grundriss

176 x 176 m, Mitte (0, 0), `Half = 88`. +z ist Norden. Kamera schaut aus -x/-z. **Alle gemeinsamen Zahlen stehen in `Scripts/Raid/Depot/DepotPlan.cs` und gelten**; die übrigen legt Paket M in `DepotLayout.cs` fest.

Drei Durchgangsgleise laufen gerade von Rand zu Rand (x): Güter z -20, Haupt z 4, Bahnsteig z 11. Zwei Bahnübergänge bei x -30 und x 44. Gleise kann man überall überqueren, man muss nur hinsehen.

| Zone | Mitte | Inhalt | Härte |
|---|---|---|---|
| Forecourt | (-62, -66) | Start (-76, -74), Lieferstraße, Pförtnerhaus, Parkplatz mit Postautos | 0.15 |
| GoodsShed | (-42, -38) | Güterschuppen 26 x 12 (begehbar, Rampe am Gütergleis), Paletten, Kräne | 0.3 |
| MarshallingYard | (37, -50) | fünf Rangiergleise x 4..70, bewegliche Wagen, Ablaufberg-Turm | 0.5 |
| CoalYard | (-64, 28) | Bekohlung, Wasserturm, Kohlehalden, Dampfkräne | 0.4 |
| Station | (0, 26) | Bahnhofshalle 34 x 16 (begehbar, Mitte (0, 28)), Glasdach, Tafel, Uhr, Bahnsteig x -36..36 | 0.5 |
| Nordstern | (-38, 66) | gestrandeter Luxuszug, 4 begehbare Wagen in einer Reihe entlang x -70..-8, z 66: Lok, Salon, Speisewagen, Schlafwagen | 0.6 |
| TownSquare | (4, 60) | Vorplatz mit Uhrensäule, Straßenbahn, Kiosken, Hotel „Terminus“ (Fassade) | 0.45 |
| Roundhouse | (52, 46) | Drehscheibe Radius 9, Arena Radius 19, acht Lokstände im Halbkreis | 0.75 |

**Ausgänge:** `service_road` „Service Road“ (78, -78) immer offen · `the_415` „The 4:15“ am Bahnsteig, nur wenn der Zug steht · `handcar` „Handcar“ (-80, 70) Rufausgang.
**Uhr:** 18 min. **Sechs Startpunkte**, keiner näher als 14 m an Gegnern.

**Quest-Orte** (ID, Punkt, Radius): `d_goods_shed` (-42, -38) 6 · `d_yard` (37, -50) 8 · `d_hump_tower` (74, -40) 4 · `d_signal_box` (22, -8) 4 · `d_board` (0, 28) 5 · `d_platform` (-20, 16) 4 · `d_coal_yard` (-64, 28) 7 · `d_water_tower` (-74, 44) 4 · `d_dining_car` (-34, 66) 4 · `d_sleeper` (-18, 66) 4 · `d_square` (4, 60) 6 · `d_roundhouse` (52, 46) 10

## 3. Regeln fürs Spiel

- **Fahrplan** (`DepotTimetable`, reines C#, gleicher Seed = gleicher Plan):
  - *Freight* (Gütergleis): alle 90 bis 120 s, abwechselnd aus Osten und Westen, 5 m/s, hält 20 s am Güterschuppen. Flachwagen und offene Wagen zum Mitfahren. Jeder dritte Zug hat eine Kiste, jeder vierte zwei Wachen an Bord.
  - *Express* (Hauptgleis): alle 70 bis 110 s, 24 m/s, hält nie, tötet. 6 s vorher Glocke, rote Signale, Schranken, das Gleis leuchtet auf ganzer Länge.
  - *The 4:15* (Bahnsteiggleis): Raid-Zeit 255 s, danach alle 240 s. Fährt langsam ein, steht 45 s, fährt ab.
  - *Shunter*: alle 100 bis 140 s verschiebt er im Rangierbahnhof Wagen auf einem Gleis um eine Wagenlänge und mehr. Warnung vorher, niemand wird zerquetscht, der ausweichen kann. Es bleibt immer mindestens ein Weg von Süden nach Norden offen (Test).
- **Mitfahren:** Wer auf einem Wagenboden steht, wird mitbewegt, kann laufen, schießen, plündern. Vor der Kante der Map wird abgesetzt, nicht getötet. Der Zug trifft nur, wer vor ihm auf dem Gleis steht.
- **Ereignisse** (`DepotDirector`, zwei von fünf je Raid):
  - *Armored Train* „ARMORED TRAIN“: gepanzerter Raider-Zug hält 80 s auf dem Hauptgleis, Geschützturm, zwei Trupps, Tresorwagen mit der besten Beute.
  - *Unscheduled Arrival* „UNSCHEDULED ARRIVAL“: ein Zug ohne Nummer. Alle Lampen gehen aus, dunkler Zug im Dampf, Türen offen, drinnen eine sehr gute Kiste und Schaufensterpuppen auf den Sitzen. Wer bei der Abfahrt noch drin ist, wird am anderen Ende abgesetzt.
  - *Derailment* „DERAILMENT“: der nächste Güterzug entgleist am Rangierbahnhof, Ladung verstreut, es brennt an festen Stellen.
  - *Signal Failure* „SIGNAL FAILURE“: 60 s lang sind Tafel, Glocke und Signale tot. Nur Geräusch und Gleisleuchten (2 s vorher) warnen.
  - *Mail Run* „MAIL RUN“: Postzug rast durch und wirft fünf Postsäcke ab, Markierung am Boden.
- **The Switchman** (Konrad Ahlers): hager, langer Eisenbahnermantel, Schirmmütze, Signallaterne in der Linken, langer Weichenhebel als Waffe. Phasen bei 65 % und 30 %.
  1. *Lever:* Hebelschlag, Kegel 4,5 m, 1,0 s Warnung.
  2. *Points:* schlägt den Hebel in den Boden, ein Tor leuchtet rot, 1,3 s später schießt ein Wagen aus dem Tor quer über die Drehscheibe.
  3. *Lantern:* wirft die Laterne, Feuerfleck; grünes Licht = er geht selbst über, rotes Licht = Fernangriff. Die Farbe kündigt immer den nächsten Angriff an.
  4. ab 65 % *Turntable:* die Drehscheibe dreht und nimmt mit, wer darauf steht.
  5. ab 30 % *Last Train:* die Tafel über der Arena zeigt drei Gleisnummern, in genau dieser Reihenfolge kommen die Züge. Wer liest, überlebt.
  Danach ist er 4 s erschöpft (Fenster für Schaden). Trophäe `signal_lantern` „Switchman's Lantern“ (legendär, wie die anderen Boss-Trophäen).

## 4. Grenzen fürs Handy

Je Bild höchstens 130 Draw Calls ohne Gegner, höchstens zwei fahrende Züge zugleich sichtbar. Wagen je ein Mesh mit einem Material (Palette), Räder je Drehgestell ein Teil. Keine Speicherzuteilung je Frame, keine echten Lichter außer an Bossen und Ereignissen (eins). Keine Transparenz außer Dampf und Glasdach (Glasdach als opake Streben mit wenigen Scheiben). Map im APK höchstens 30 MB, keine Datei über 60 MB.

## 5. Arbeitspakete

**Alle arbeiten im Worktree `/Users/otigo_mac/Desktop/Escape_Dustline-depot` (Branch `rail-depot`). Jede Datei gehört genau einem Paket.** Wer in einer fremden Datei etwas braucht, meldet es am Ende. Kein `git commit/add/stash/checkout/reset`: Das macht die Hauptsession. Unity wird nicht geöffnet und nicht ferngesteuert, der Hauptordner `/Users/otigo_mac/Desktop/Escape_Dustline` wird nicht beschrieben: Dort spielt Orhan. C# prüft `tools/compile-check.sh` (2 s).

| Paket | Eigene Dateien |
|---|---|
| **M Map** | `Scripts/Raid/Maps/Depot*.cs`, `Editor/DepotBuilder*.cs`, `Editor/DepotContentBuilder.cs`; Verdrahtung in `SceneNames`, `RaidMaps`, `MapBosses`, `SquadTiers`, `EnemyRoster`, `MinimapBaker`, `DestructiblesBuilder`, `GroundLook`; Tests `DepotLayoutTests`, `DepotSceneTests`, `RaidMapsTests`, `RaidMapAccessTests`, `RaidSpawnsTests` |
| **P1 Züge** | `tools/blender/depot/trains.py`, die Zug-FBX |
| **P2 Bauten** | `tools/blender/depot/buildings.py`, die Bauten-FBX |
| **P3 Ausstattung** | `tools/blender/depot/props.py`, die übrigen FBX |
| **T Züge und Ereignisse** | `Scripts/Raid/Depot/**` außer `DepotPlan.cs`, `ExtractionZone.cs`, `ExitRules.cs`, `MinimapView.cs`, `CheatEvents.cs`, `RaidClockView` bzw. HUD-Zeile, `SOUND-LISTE.md`; Tests `DepotTrainTests`, `DepotEventTests`, `CheatTests` |
| **B Boss** | `Scripts/Enemies/Depot/**`, `Editor/DepotEnemyBuilder.cs`, `tools/blender/switchman/`, `tools/blender/boss_anim.py`, `Art/Models/Depot/Enemies/`, `Art/Models/BossClips.fbx`; Tests `SwitchmanTests`, `BossMoveTests` |
| **Q Quests** | `Resources/Quests/*.json`, `Scripts/Quests/**`, `Scripts/Economy/EconomyContent.cs` (nur Quest-Items und Trophäe), `docs/questline-masterplan.md`; Tests `Quest*Tests`, `TraderContentTests` |

`DepotPlan.cs`, `tools/blender/depot/kit.py`, `tools/blender/make_depot_kit.py` und dieses Dokument gehören der Hauptsession.

### Modelle (Vertrag P1, P2, P3 mit M, T, B)

Ordner `Assets/_Project/Art/Models/Depot/`. Ursprung Mitte der Grundfläche am Boden, Front +z, Maße Meter (Breite x, Höhe y, Tiefe z). Alles Fahrende: Länge entlang z, Front +z, Wagenboden 1,0 m hoch. `COL_*` Kollision, `Anim_*` bewegter Teil, `Light*` Lampenpunkt, `Floor` Boden mit Oberkante 0,02 m, `Deco_Roof` Dach, das beim Betreten ausblendet.

| Datei | Maß | Paket, Hinweis |
|---|---|---|
| `Depot_Express` | 3 x 4 x 16 | P1, Stromlinien-Dampflok, burgund und Messing, `Light_Head`, `Anim_Wheels*` |
| `Depot_Express_Coach` | 3 x 3.8 x 16 | P1 |
| `Depot_FreightLoco` | 3 x 4 x 12 | P1, grün, bullig |
| `Depot_Flat`, `Depot_Gondola` | 3 x 1.2 x 10; 3 x 2 x 10 | P1, begehbar: Boden frei, Gondola nach -x offen (4 m) |
| `Depot_Boxcar_A`, `_B`, `Depot_Tanker`, `Depot_Hopper` | 3 x 3.8 x 10 | P1, Deckung im Rangierbahnhof |
| `Depot_Shunter` | 2.8 x 3.4 x 7 | P1 |
| `Depot_415_Loco`, `Depot_415_Coach` | 3 x 4 x 12; 3 x 3.8 x 14 | P1, creme und grün, warm beleuchtet, Coach begehbar, zwei offene Türen auf beiden Längsseiten, `Deco_Roof` |
| `Depot_Armored_Loco`, `_Gun`, `_Vault` | 3 x 4 x 12; 10; 10 | P1, genietete Platten, `Anim_Turret`, Tresorwagen nach -x offen |
| `Depot_Ghost_Coach` | 3 x 3.8 x 14 | P1, wie 415 Coach, schwarz, Puppen auf den Sitzen, begehbar |
| `Nordstern_Loco`, `_Salon`, `_Dining`, `_Sleeper` | 4.4 x 4.2 x 14 | P1, breiter als echt, innen 3,8 m frei begehbar, Türen an beiden Enden und eine an der Seite -x, Inneneinrichtung, `Deco_Roof` |
| `Depot_Rolling` | 2.6 x 3 x 6 | P1, Wagen, der beim Boss aus dem Tor schießt |
| `Depot_Station` | 34 x 16 x 16 | P2, Art-déco-Halle, begehbar, Tore 4 m in +z und -z, `Deco_Roof` alles über 4 m, Turmuhr mit `Anim_Hour`, `Anim_Minute` |
| `Depot_TrainShed` | 24 x 9 x 14 | P2, Glasdachbogen über Bahnsteig, drei Stück nebeneinander, nur Säulen am Boden |
| `Depot_Platform` | 12 x 1 x 6.2 | P2, aneinanderreihbar entlang x, Rampen als `Depot_PlatformRamp` 3 x 1 x 6.2 |
| `Depot_Roundhouse_Stall` | Keil für einen Stand | P2, 8 Stück um die Drehscheibe (`DepotPlan.StallAngle`), Tor `Anim_Door_L/R`, `Light_Gate`; Ursprung = Mitte des Tors am Boden, Tor zeigt nach -z |
| `Depot_Turntable` | Ø 18 x 1.2 | P2, bündig mit dem Boden, Grube und `Anim_Bridge` mit Gleis, Führerhäuschen |
| `Depot_GoodsShed` | 26 x 8 x 12 | P2, begehbar, Tore 4 m in +z und -z, `Deco_Roof` |
| `Depot_SignalBox` | 7 x 7 x 5 | P2, Stellwerk auf Backsteinsockel, Fensterband |
| `Depot_HumpTower`, `Depot_WaterTower`, `Depot_CoalStage` | 5 x 12 x 5; 6 x 13 x 6; 14 x 11 x 8 | P2 |
| `Depot_Hotel`, `Depot_Gatehouse` | 22 x 14 x 9; 5 x 3.4 x 4 | P2, Fassade; Pförtnerhaus |
| `Depot_Board` | 8 x 3.2 x 0.5 | P3, Fallblatt-Tafel, Felder `Flap_<Zeile>_<Spalte>` als leere Punkte (4 Zeilen, 3 Spalten) |
| `Depot_Gantry` | 16 x 7 x 1 | P3, Signalbrücke über Haupt- und Bahnsteiggleis, `Light_Red_*`, `Light_Green_*` |
| `Depot_Signal`, `Depot_Barrier`, `Depot_Bell` | klein | P3, `Anim_Arm` |
| `Depot_ClockPillar`, `Depot_Tram`, `Depot_Kiosk_A/B`, `Depot_MailCar` | 1.6 x 5; 2.6 x 3.4 x 10; 3 x 3 x 2.4; 2 x 2.2 x 4.4 | P3 |
| `Depot_Bench`, `Depot_Luggage_A/B/C`, `Depot_LuggageCart`, `Depot_Lamp`, `Depot_TicketDesk`, `Depot_WaitingRow`, `Depot_Phone`, `Depot_Planter`, `Depot_Statue`, `Depot_Chandelier` | klein | P3 |
| `Depot_Switch`, `Depot_Buffer`, `Depot_WheelSets`, `Depot_RailStack`, `Depot_SleeperPile`, `Depot_CoalHeap_A/B`, `Depot_SteamCrane`, `Depot_Handcar`, `Depot_MailBag`, `Depot_Mannequin`, `Depot_Track_Straight` | klein bis 6 m | P3 |

Gebaut wird mit `blender -b --factory-startup --python tools/blender/make_depot_kit.py -- --module trains|buildings|props [--only A,B] [--sheet x.png]`. Kein Clipping, kein Flackern: Jedes Modell läuft durch `tools/blender/check_coplanar.py` (Soll 0) und wird von vier Seiten angesehen. Vorhandene Teile (`Art/Models/Industrial/Props`, Harvest, Suburbs) dürfen im Dressing mitbenutzt werden, aber keine Zone darf aussehen wie Industrial.

### Schnittstellen im Code

- `DepotPlan` (steht): gemeinsame Zahlen.
- **T liefert** `DepotDirector` (erzeugt sich in der Szene selbst wie `HarvestDirector`: `Current`, `Force(DepotEvent)`, `IsRunning`, `PlaceOf`, `Changed`), `DepotTimetable`, `DepotEventPlan` (`Banner`, `MapLabel`), `TrainRide` (Mitfahren) und `DepotTurntable` mit `static DepotTurntable Current`, `float Angle`, `void Spin(float degreesPerSecond, float seconds)`, `bool Launch(int stall, float warnSeconds)` (Tor leuchtet, dann rast `Depot_Rolling` heraus) und `void ShowStalls(int[] stalls)` (Tafel über der Arena).
- **B benutzt** nur diese vier Methoden der Drehscheibe und darf sich darauf verlassen, dass `Current` außerhalb der Map `null` ist. Boss-Id `the_switchman`, Prefab `Enemy_Switchman`.
- **M stellt** Modelle mit ihren Dateinamen als Objektnamen in die Szene; T findet sie über den Namen (`HazardParts.InScene`) und baut nichts Festes selbst. Züge stellt M **nicht** auf, T lädt sie über `DepotContent` (Prefab-Liste als ScriptableObject in `Resources/Depot`, Klasse von T, befüllt durch `DepotContentBuilder` von M).
