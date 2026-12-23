# Old Tungelheim: Entwurf und Arbeitspakete

Stand 23.12.2026. Map-ID `oldtown`, Szene `Raid_OldTown`, Level 17, Schwierigkeit schwer. Texte im Spiel englisch, Dokumente deutsch, Kommentare im Code englisch und knapp.

**Auftrag von Orhan:** Häuserkampf, viele Etagen, Brücken über den Dächern, von Dach zu Dach springen, Straßenbahntunnel, die Rathausuhr schlägt. **Die Uhr ruft keine Gegner, und es kommen keine neuen Gegner nach: Man soll in Ruhe looten können.** Der Boss heißt **The Bullnuss** (genau so geschrieben), ist stark und hat viele einzigartige Angriffe.

## 1. Die Idee

**Drei Städte übereinander.** Oben die Dächer, in der Mitte Wohnungen und Gassen, unten der Tunnel. Wer oben läuft, sieht alles und wird von allen gesehen. Wer unten läuft, hört nur sich selbst.

Sieben Dinge, die es nur hier gibt:
1. **Die Dächer.** 18 begehbare Häuser mit flachen Dachterrassen, verbunden durch Planken, Brücken und Gassen, über die man springt. Alle Dächer hängen zusammen.
2. **Seilrutschen** quer über den Marktplatz, und **Markisen**, auf die man vom Dach springt und weich auf der Straße landet.
3. **Der Tunnel.** Eine eigene, stille Welt unter der Stadt mit drei Aufgängen. Gegner von oben kommen nicht hinterher.
4. **Die Rathausuhr.** Schlägt sie, übertönt sie 14 Sekunden lang **jeden** Lärm: Niemand hört deine Schüsse. Und eine verschlossene Stundentür geht für 50 Sekunden auf.
5. **Geräumt bleibt geräumt.** Kein Nachschub, auch nicht am Ende. Wer ein Haus freigekämpft hat, hat es für sich.
6. **Häuser mit Leben von früher.** Jede Wohnung erzählt, wer dort gewohnt hat. Kein Zufallskram.
7. **The Bullnuss** im ausgebrannten Ratssaal unter der gefallenen Glocke.

**Wahrzeichen:** der Uhrturm (26 m) mit leuchtendem Zifferblatt, von überall zu sehen.

**Stimmung:** später Herbstnachmittag nach dem Regen. Nasses Kopfsteinpflaster, warme Fenster, rote Dächer und Fassaden in Senfgelb, Lachs, Salbei und Taubenblau, Wäscheleinen, Weinlaub, Laub in den Gassen. Die gemütlichste Karte, in der es am gefährlichsten ist.

**Farben:** Pflaster #7C756C, Pflaster nass #5F5B57, Putz Senf #D3A24A, Lachs #C97B62, Salbei #8FA083, Taubenblau #6F8797, Creme #E2D2B0, Ziegel #A5482F, Fachwerk #4C3527, Patina #5E9C86, Messing #C9973E, Laub #C8702E. Leuchtend nur: Fenster #FFC56B, Zifferblatt #FFE3A0, Signalrot #FF4A2E, Tunnelgrün #7FFFC4.

**Geschichte:** Bruno Nussbaum war Kraftmensch auf dem Jahrmarkt und Türsteher am Rathaus. Mit dem Stierhelm vom Stadtfest knackte er Walnüsse in der Armbeuge, die Kinder nannten ihn „Bullnuss“. In der Nacht der Räumung bat ihn der Bürgermeister, die Tür zu halten, bis er zurück sei. Der Bürgermeister saß im ersten Auto. Bruno hält die Tür immer noch. Ton wie bei Harvest, Depot, Blackpine und Quarry: leise, menschlich, trockener Humor.

## 2. Grundriss

160 x 160 m, Mitte (0, 0), `Half = 80`, +z ist Norden, Kamera aus -x/-z (50 Grad). **Alle gemeinsamen Zahlen stehen in `Scripts/Raid/OldTown/OldTownPlan.cs` und gelten**, die übrigen legt Paket M1 in `OldTownLayout.cs` fest. Drei Ebenen nach `World/Storeys.cs` (0, 4, 8 m), Häuser als `StoreyBuilding` (L0, L1, Roof als begehbare Ebene 2), `FloorTracker` in der Szene. Dächer haben eine Brüstung mit Kollision, niemand fällt; hinüber geht es nur an den `Links`.

| Zone | Mitte, Ebene | Inhalt | Härte |
|---|---|---|---|
| CityGate | (-68, -66), 0 | altes Stadttor, Pflasterstraße, Blumenladen, Bushaltestelle | 0.35 |
| LindenRow | (-46, 20), 0 bis 2 | Weststadt, neun Häuser, Lindenallee, Bäckerei, Puppendoktor, Kneipe | 0.5 |
| MarketSquare | (0, 8), 0 | Brunnen mit bronzenem Stier, Marktstände, Markisen, Straßencafé | 0.55 |
| GuildRow | (46, 20), 0 bis 2 | Oststadt, neun Häuser, Uhrmacher, Druckerei, Apotheke, Pension | 0.6 |
| TramStreet | (0, -30), 0 | Straßenbahnlinie, stehende Tram, Haltestelle, Oberleitung | 0.5 |
| TheatrePlace | (50, -58), 0 | kleines Theater mit Bühne, Plakatsäule, Kutschenhof | 0.65 |
| Rooftops | Ebene 2 | Gärten, Taubenschläge, Wäsche, Schornsteine, Scharfschützennester | 0.65 |
| TownHall | (0, 59), 0 | Ratssaal ohne Dach, sechs Säulen, gefallene Glocke, Uhrturm, Boss | 0.85 |
| Tunnel | (0, -140), 0 | zwei Bahnsteige, Gleis, Lager der Schmuggler, Wartungsräume | 0.6 |

Jedes Haus hat unten einen Laden oder Hausflur, oben eine Wohnung und auf dem Dach etwas Eigenes. Hintertüren und Durchgänge, damit man nie in einer Sackgasse festsitzt: jedes Erdgeschoss hat zwei Ausgänge.

**Ausgänge:** `city_gate` „City Gate“ (-76, -74, 0) immer offen · `last_line` „Last Line“ (58, -140, 0) im Tunnel, Rufausgang, eine Tram holt dich · `tower_rope` „Tower Rope“ (-23, 31, Ebene 2) auf dem Dach von nw3, öffnet nach dem zweiten Glockenschlag.
**Uhr:** 22 min. **Sechs Startpunkte** am Rand auf Ebene 0, keiner näher als 25 m an Gegnern.

**Quest-Orte** (ID, Punkt, Ebene, Radius): `t_gate` (-66, -64) 0, 6 · `t_fountain` (0, 12) 0, 5 · `t_bakery` (-45, 11) 0, 6 · `t_dolls` (-63, 35) 1, 6 · `t_pigeons` (-28, 11) 2, 6 · `t_clockmaker` (45, 11) 0, 6 · `t_printer` (63, 35) 1, 6 · `t_garden` (28, 35) 2, 6 · `t_tram` (-8, -30) 0, 5 · `t_stage` (56, -59) 0, 6 · `t_platform` (-20, -132) 0, 6 · `t_hall` (0, 60) 0, 10

## 3. Regeln fürs Spiel

- **Kein Nachschub** (hart, mit Test): keine Wellen, kein Alarm auf alle Gegner in der Nähe, keine Bandenkriege (`FactionFeud`), keine Ereignisse und keine Boss-Fähigkeit, die Gegner erzeugt. Neues Feld `RaidClockSettings.Reinforcements` (Standard `true`, hier `false`). Alle anderen Karten verhalten sich unverändert.
- **Ende der Zeit:** Bei 0:00 zieht der Staubsturm auf, alle Ausgänge öffnen. Nach der Nachspielzeit nimmt der Sturm im Freien 3 Leben pro Sekunde, in Häusern und im Tunnel 1. Das ist der einzige Druck, dafür zwei Minuten vorher warnen.
- **Gegner:** zusammen 24 bis 28, alle von Anfang an da. Erdgeschosse höchstens zwei je Haus, ein Drittel der Häuser ist leer. Vier Scharfschützen auf Dächern, sichtbar durch ein Glitzern, bevor sie schießen. Tunnel: sechs Schmuggler in drei Paaren.
- **Dachsprung** (`RoofJump`): in den markierten Rand hineinlaufen, 0,55 s Bogen, unterwegs nicht steuerbar, aber verwundbar. Kein eigener Knopf. Gegner springen nicht.
- **Brücken:** Teil des NavMesh, Gegner gehen darüber. **Seilrutsche** (`ZipCable`): 9 m/s, Schießen erlaubt. **Markise** (`AwningDrop`): federt, 0,7 s, kein Schaden.
- **Tunnel** (`TunnelStairs`): in die Treppe laufen, 0,35 s Blende, unten ankommen; Kamera springt mit. Gegner folgen nicht. Unten eigenes Licht, eigener Hall, die Minikarte zeigt den Tunnel. `OldTownPlan.InTunnel` sagt, wo man ist. Alle 75 s fährt eine Geister-Tram durch (10 s vorher Licht und Klingeln, 90 Schaden auf dem Gleis, auch für Gegner).
- **Uhr** (`TownClock`): erster Schlag nach `FirstBell`, dann alle `BellEvery`. Während `BellSeconds` verschluckt `NoiseBus` jeden Lärm. Tauben fliegen auf. HUD: kleine Uhr mit Restzeit bis zum Schlag. Je Schlag öffnet die nächste **Stundentür** (`HourDoor`) mit sehr guter Beute, `HourDoorSeconds` lang. Wer drin ist, wenn sie zufällt, kommt von innen immer hinaus.
- **Ereignisse** (`OldTownDirector`, zwei von fünf je Raid, keins erzeugt Gegner):
  - *Lights On* „THE LIGHTS ARE ON“: 60 s Strom. Fenster und Laternen leuchten, drei Rollläden gehen hoch, dahinter Beute.
  - *The Last Tram* „THE LAST TRAM IS RUNNING“: Eine beleuchtete Tram fährt die Tramstraße entlang, hält 20 s am Markt. Einsteigen, plündern, mitfahren. Unterwegs plättet sie alles.
  - *Opera Night* „THE CURTAIN RISES“: Im Theater geht Musik an, der Vorhang hebt sich, die Schatzkammer der Bühne steht 75 s offen. Die Musik übertönt Lärm im Umkreis von 30 m.
  - *Runaway Float* „THE PARADE ROLLS AGAIN“: Der Festwagen mit dem Pappmaché-Stier löst sich, rollt durch die Straßen, plättet Gegner und verliert Kisten.
  - *The Falling Hand* „THE CLOCK LOSES A HAND“: Der Minutenzeiger fällt vom Turm und bleibt im Platz stecken (Bodenring 3 s vorher). Dazu regnet es Messing-Zahnräder: wertvolle Beute.

### The Bullnuss (Bruno Nussbaum, `the_bullnuss`)

Riesig, breite Schultern, bronzener Stierhelm mit einem abgebrochenen Horn, Ringerweste in verblasstem Rot, Schärpe vom Stadtfest, eine Wange aus zwei großen Walnussschalen aus Eisen als Schulterpanzer. Waffe: eine **mannshohe eiserne Nuss an einer Ankerkette**. 1500 Leben, Phasen bei 65 % und 30 %. `BossVault` von Anfang an. Er ruft nie Hilfe. Jeden Angriff sieht man kommen.
1. **Bull Rush** „OUT OF MY DOORWAY!“: scharrt 0,9 s, rote Bahn, rennt 20 m. Trifft er eine Säule, bricht sie und er ist 3,5 s benommen (anderthalbfacher Schaden). **Das ist der Trick im Kampf.**
2. **The Nut** „CATCH!“: schleudert die Eisennuss geradeaus (Bahn 0,8 s) und reißt sie an der Kette zurück. Trifft hin und zurück, der Rückweg zielt auf den neuen Standort.
3. **Carousel** „ROUND AND ROUND!“: wirbelt die Nuss an der Kette. Gefährlich ist der Ring von 4 bis 10 m, sicher ist ganz nah oder ganz weit weg. Die Kette wird dabei länger und kürzer.
4. **Nutcracker** „KNOCK KNOCK!“: springt hoch, Schatten am Boden, landet: Druckwelle 5 m und fünf Risse, die sternförmig loslaufen.
5. **Hard Shell** „TOUGH NUT!“: klappt die Walnussschalen vor sich zu, 5 s. Von vorn prallt alles ab und fliegt zurück, von hinten normaler Schaden. Er dreht sich langsam mit.
6. ab 65 % **Ring the Bell** „LAST CALL, EVERYBODY OUT!“: schlägt die gefallene Glocke. Vier Schallringe laufen durch den Saal, jeder mit einer Lücke. Durch die Lücke gehen oder mit der Rolle durch.
7. ab 65 % **Doorman** „NOT ON THE LIST.“: packt nach vorn (Kegel 3,5 m, 1 s Warnung), wirft den Spieler quer durch den Saal. Kein Tod durch den Wurf, 35 Schaden, danach 2 s Ruhe.
8. ab 30 % **Stampede** „THE FESTIVAL STARTS NOW!“: drei Rushes hintereinander, jeder neu gezielt, dabei fallen Steine vom Turm (Bodenringe). Die letzte Bahn endet immer an einer Säule oder Wand: lange Benommenheit.
9. ab 30 % **Shell Shot**: die Schulterschalen brechen ab, Splitter im Fächer, danach ist er schneller, aber ohne Panzer.
Sind alle Säulen gebrochen, betäubt ihn auch die Wand, aber nur halb so lang. Wer im Kreis um eine Säule läuft, muss getroffen werden (Test in reinem C#, `BullnussPlan`). Derselbe Angriff nie zweimal hintereinander.
**Tod:** Er setzt sich in die Tür, nimmt den Helm ab. „Tell him... I held the door.“ Trophäe `bullnuss_helmet` „The Bullnuss Helmet“.

## 4. Grenzen fürs Handy

Je Bild höchstens 130 Draw Calls ohne Gegner. Häuser aus **fünf Grundtypen** mit wechselnden Farben und Anbauten, statische Teile zu Stücken von 32 m zusammengefasst, Innenräume nur sichtbar, wenn man drin ist. Höchstens 6 Lichter ohne Schatten, 250 Partikel. Nasser Boden durch Farbe und Glanz, keine Spiegelung. Map im APK höchstens 35 MB, keine Datei über 60 MB.

**Lehren aus den letzten Karten, gelten für alle:**
- Bodenschichten mindestens 2 mm auseinander, sonst flackert es. Zwei Teile haben nie eine gemeinsame sichtbare Ebene.
- Nichts steckt in etwas anderem, nichts schwebt. Straßen enden nie im Nichts.
- `CombineMeshes` nimmt keine gepackten Normalen (`LakeIce.Unpacked`); FBX-Wurzeln und `Anim_*` ohne Drehung (`ForestContentBuilder.Upright`).
- `NavMesh.SamplePosition` immer vom Boden der richtigen Ebene (`Storeys.Sample`), nie von der Körpermitte.
- Maßstab für Güte: `docs/devlog/props-muster/`. Low Poly, aber schön, mit Kanten, Fugen, Details.

## 5. Arbeitspakete

**Alle arbeiten in `/Users/otigo_mac/Dustline/Escape_Dustline-oldtown` (Branch `oldtown`). Jede Datei gehört genau einem Paket.** Kein schreibender git-Befehl, kein Unity (auch nicht das `unity`-Programm), nie in `/Users/otigo_mac/Dustline/Escape_Dustline` oder den anderen Nachbarordnern schreiben, nichts löschen, was man nicht selbst angelegt hat. Keine eigenen Unteragenten. Keine Downloads. C# prüft `bash tools/compile-check.sh`; Fehler in fremden Dateien, die gerade entstehen, ignorieren. Neue Dateien ohne `.meta`. Blender: `/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python …`, je Paket höchstens ein Blender gleichzeitig. Auf der Platte sind nur 14 GB frei: Zwischendateien in den Scratchpad und klein halten.

| Paket | Eigene Dateien |
|---|---|
| **M1 Stadt** | `Scripts/Raid/Maps/OldTownLayout.cs`, `OldTownKit.cs`, `OldTownMeasures.cs`, `OldTownNavCheck.cs`, `OldTownCheck.cs`; `Editor/OldTownBuilder*.cs`, `Editor/OldTownContentBuilder.cs`; Verdrahtung in `SceneNames`, `RaidMaps`, `MapBosses`, `MinimapBaker`, `OcclusionFader`, `GroundLook`; Tests `OldTownLayoutTests`, `OldTownSceneTests`, `RaidMapsTests`, `RaidMapAccessTests`, `RaidSpawnsTests` |
| **M2 Inhalt** | `Scripts/Raid/Maps/OldTownLayout.Content.cs` (Trupps, Kisten, Einrichtung je Haus), `OldTownDressing.cs`, `OldTownRooms.cs`, `OldTownAmbience.cs`; `SquadTiers`, `EnemyRoster`, `DestructiblesBuilder`; Tests `OldTownContentTests` |
| **P1 Häuser** | `tools/blender/oldtown/houses.py` und ihre FBX |
| **P2 Wahrzeichen** | `tools/blender/oldtown/landmarks.py`, `tunnel.py` und ihre FBX |
| **P3 Ausstattung** | `tools/blender/oldtown/props.py`, `rooms.py` und ihre FBX |
| **T1 Wege, Uhr** | `Scripts/Raid/OldTown/` : `RoofJump`, `ZipCable`, `AwningDrop`, `TunnelStairs`, `GhostTram`, `TownClock`, `HourDoor`, `OldTownPaths*`; `NoiseBus.cs`, `PlayerController.cs`, `MinimapView.cs`; Tests `OldTownPathTests`, `TownClockTests` |
| **T2 Ereignisse, Ende** | `Scripts/Raid/OldTown/` : `OldTownDirector*`, `OldTownContent`, `OldTownEventPlan`, `LightsOn`, `LastTram`, `OperaNight`, `RunawayFloat`, `FallingHand`, `StormToll`; `RaidClock.cs`, `RaidEscalation.cs`, `FactionFeud.cs`, `ExtractionZone.cs`, `ExitRules.cs`, `RaidClockView.cs`, `CheatEvents.cs`, `docs/events.md`; Tests `OldTownEventTests`, `NoReinforcementsTests`, `CheatTests` |
| **B Boss** | `Scripts/Enemies/OldTown/**`, `Editor/OldTownEnemyBuilder.cs`, `tools/blender/bullnuss/`, `boss_anim.py`, `render_boss_anim.py`, `BossMoves.cs`, `BossAnimator.cs`, `BossTrophies.cs`, `Art/Models/OldTown/Enemies/`, `BossClips.fbx`; Tests `BullnussTests`, `BossMoveTests` |
| **Q Quests, Lore** | `Resources/Quests/*.json`, `Scripts/Quests/**`, `EconomyContent.cs`, `docs/questline-masterplan.md`, `docs/karten-plan.md`; Tests `Quest*Tests`, `TraderContentTests` |

`OldTownPlan.cs`, `tools/blender/oldtown/kit.py`, `tools/blender/make_oldtown_kit.py`, dieses Dokument, Sounds, Unity und git gehören der Hauptsession. Wer dort oder in einem fremden Paket etwas braucht, schreibt es in seinen Abschlussbericht.

### Modelle

Ordner `Assets/_Project/Art/Models/OldTown/`. Ursprung Mitte der Grundfläche am Boden, Front -z (Tür zur Straße im Süden), Meter (x, y, z). **Die Kamera sieht -x und -z.** `COL_*` Kollision, `Anim_*` bewegt, `Light_*` schaltbar, `Floor` Oberkante 0,02 m. Prüfen: `… --python tools/blender/make_oldtown_kit.py -- --module houses|landmarks|tunnel|props|rooms [--only A,B] [--sheet x.png] [--views game,iso,front,left]`, Blätter ansehen, bevor etwas als fertig gilt.

| Datei | Maß | Paket, Hinweis |
|---|---|---|
| `Town_House_A/B/C` | 14 x 8 x 14 | P1; Kinder `L0`, `L1`, `Roof`, Außenwände je Stockwerk in `Wall_N/E/S/W` (Muster `StoreyBuilding`), Treppe L0 nach L1, Südtür Mitte, Hintertür Nord, Dach begehbar auf 8,0 mit Brüstung 0,9; Brüstung lässt bei Mitte Ost, West, Nord, Süd je 2 m als eigenes Teil `Rail_E/W/N/S` |
| `Town_House_D/E` | 12 x 8 x 14 | P1, wie oben |
| `Town_RoofStair` | 3 x 3 x 5 | P1, Treppe L1 nach Dach mit Häuschen; Loch im Dach als eigenes Teil `Hatch` in den Häusern |
| `Town_Front_Bakery/Clock/Dolls/Pub/Print/Pharmacy/Flowers/Plain_A/Plain_B` | 14 oder 12 breit, 0,8 tief | P1, Vorbauten vor die Südwand: Schaufenster, Schild, Markise |
| `Town_Balcony`, `Town_Ivy_A/B`, `Town_Chimney_A/B`, `Town_Dormer` | klein | P1 |
| `Town_Bridge_4`, `Town_Bridge_10`, `Town_Plank_4` | 2,4 breit, 6,4 / 12,4 lang | P1, begehbare Brücken zwischen Dächern, Oberkante 8,0 minus Ursprung |
| `Town_FacadeRow_A/B` | 16 x 11 x 3 | P1, nicht begehbare Häuserzeile für den Kartenrand |
| `Town_ClockTower` | 8 x 26 x 8 | P2, **Glanzstück**: `Anim_HandHour`, `Anim_HandMinute`, `Light_Face`, Tür im Süden |
| `Town_Hall` | 40 x 12 x 30 | P2, ausgebrannter Ratssaal ohne Dach, Mauern im Süden und Westen niedrig gebrochen (Kamera), Portal im Süden 6 m, Boden Schachbrett |
| `Town_HallColumn` | 1.6 x 6 x 1.6 | P2, `State_0..2` heil bis gebrochen |
| `Town_FallenBell` | 3.4 x 3 x 3.4 | P2, `Anim_Bell` |
| `Town_CityGate`, `Town_Fountain`, `Town_Theatre` | 14 x 12 x 6; 7 x 6 x 7; 32 x 9 x 26 | P2; Brunnen mit bronzenem Stier; Theater begehbar, `Anim_Curtain_L/R`, Stundentür-Kammer hinter der Bühne |
| `Town_Tram`, `Town_TramWreck` | 2.6 x 3.4 x 14 | P2, begehbar (Boden, Sitze, offene Türen nach -x), `Light_Window`, `Light_Head` |
| `Town_StationStair` | 5 x 3 x 6 | P2, Abgang mit Geländer und Stationsschild |
| `Town_Tunnel_8`, `Town_Tunnel_End`, `Town_Platform_8`, `Town_TunnelRoom` | Stücke von 8 m | P2, zur Kamera hin offen |
| `Town_HourDoor` | 3 x 3.2 x 0.5 | P2, `Anim_Leaf`, `Light_Dial` |
| `Town_Float` | 4 x 5 x 8 | P2, Festwagen mit Pappmaché-Stier, `Anim_Wheel_*` |
| `Town_Track_8`, `Town_Lantern`, `Town_Awning`, `Town_Stall_A/B/C`, `Town_CafeSet`, `Town_PosterColumn`, `Town_Bench`, `Town_Planter`, `Town_Linden`, `Town_Dovecote`, `Town_Laundry_4`, `Town_RoofGarden`, `Town_ZipPost`, `Town_JumpMark`, `Town_Barricade`, `Town_CrateStack`, `Town_Kiosk`, `Town_Bollard`, `Town_BikeRack`, `Town_SmugglerCamp`, `Town_ManHole` | passend | P3; `JumpMark`: bemalter Rand mit Fußspuren |
| `Room_Shop_*`, `Room_Flat_*` (Bäckerei, Uhrmacher, Puppendoktor, Kneipe, Druckerei, Apotheke, Schneider; Küche, Schlafzimmer, Stube, Bad, Kinderzimmer, Atelier) | Möbelgruppen bis 6 x 2.2 x 5 | P3 |

### Schnittstellen im Code

- **T1 liefert** `TownClock.Current` mit `int Strikes`, `bool Ringing`, `float NextIn`, `event Action<int> Struck`; `NoiseBus.Mute(float seconds)` und `NoiseBus.MuteAround(Vector3 at, float radius, float seconds)`; `OldTownPaths.Travelling` (Spieler gerade im Sprung, auf dem Seil, in der Blende).
- **T2 liefert** `OldTownDirector` (wie `QuarryDirector`: `Current`, `Force`, `IsRunning`, `PlaceOf`, `Changed`), `OldTownContent` (Prefab-Liste in `Resources/OldTown`, befüllt durch `OldTownContentBuilder` von M1), `ExitRule.TwoBells` für `tower_rope`. Liest `TownClock`.
- **B** braucht nichts von T. Säulen und Glocke stellt M1 an `OldTownPlan.Columns` und `FallenBell` auf und hängt die Komponenten `HallColumn` und `HallBell` an (liefert B in `Scripts/Enemies/OldTown/`). Der Boss läuft auch ohne sie. Prefab `Enemy_Bullnuss`, Leiche `Container_CorpseBullnuss`.
- **Q** legt in `QuestRaidDirector` die Haken `OnRoofNow`, `BellsHeardNow`, `RodeTramNow` an; **T1** und **T2** setzen sie.
- **M1 stellt** Festes unter seinem Dateinamen auf. Tunneltreppen, Seile, Sprungmarken, Stundentüren, Trams und den Festwagen stellen T1 und T2 zur Laufzeit auf, Orte aus `OldTownPlan` oder `OldTownLayout`. **M1 legt die Listen in `OldTownLayout` als Erstes an** (`Exits`, `PlayerStarts`, `EventSpots`, `Shutters`, `FloatCourse`, `Snipers`), damit M2, T1 und T2 dagegen übersetzen können.
- Der Tunnel liegt außerhalb von `Half`: Karten- und Navigationsprüfungen behandeln ihn als eigenes Gebiet.
