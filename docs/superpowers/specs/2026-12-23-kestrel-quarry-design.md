# Kestrel Quarry: Entwurf und Arbeitspakete

Stand 23.12.2026. Map-ID `quarry`, Szene `Raid_Quarry`, Level 14, Schwierigkeit mittel. Auftrag von Orhan: „einfach nur richtig geile Map“. Texte im Spiel englisch, Dokumente deutsch, Kommentare im Code englisch und knapp.

## 1. Die Idee

**Der Berg geht auf, während du drin bist.** Drei Terrassen, ein einziger Weg nach oben. Dann heult die Sirene, und danach gibt es einen Weg mehr. Kein Raid endet auf der Karte, auf der er angefangen hat.

Sieben Dinge, die es nur hier gibt:
1. **Echte Terrassen.** Grube (0 m), Terrasse (4 m), Kante (8 m) unter freiem Himmel. Der Haul Road ist anfangs der einzige Weg.
2. **Sprengungen.** Sirene, rote Zone, Countdown, Knall, Staub: Ein verschütteter Weg ist für den Rest des Raids frei. Wer den Zündkasten findet, sprengt früher und bestimmt, was sich öffnet.
3. **Die Seilbahn.** Erzkübel schweben von der Kante quer über die Grube. Aufspringen, über allen hinwegfahren, unten abspringen.
4. **Der Brecher.** Ein Förderband zieht alles in die Backen, auch Raider. Der Hebel gehört dem, der ihn zuerst erreicht.
5. **Lose Blöcke** an den Kanten. Ein paar Schüsse, und sie rollen auf die nächste Ebene hinunter, durch alles, was dort steht.
6. **Die Falken.** Turmfalken kreisen und sitzen auf den Felsen. Fliegen sie auf, kommt jemand. Kreist einer lange über einer Stelle, liegt dort etwas.
7. **Der Türkise See.** Leuchtendes Wasser in der hellen Grube, und auf dem Grund liegt etwas.

**Wahrzeichen:** der *Kestrel*, eine 14 m hohe, nie fertig gehauene Falkenstatue auf der Terrasse, noch halb im Block, mit Gerüst. Dazu ein Schaufelradbagger in der Grube.

**Stimmung:** Mittag, heller warmer Kalkstein, harte Schatten, Hitze, Staub in der Sonne, das Türkis des Sees. Die hellste Karte im Spiel, Gegenbild zu Blackpine.

**Farben:** Stein #CDBE9F, Schatten #A5926F, Licht #E6DBC2, Goldader #D9A441, Maschinengelb #E0A526, Rost #9C5230, Stahl #6F7A80, Wasser #3FB8B2, Sprengstoffrot #C8452F. Leuchtend nur: Warnrot #FF4A2E, Bernstein #FFB347, Türkis #7FFFF0.

**Lage:** ganz im Süden der Region, wo es heiß und trocken ist. Aus diesem Stein wurde Tungelheim gebaut: das Rathaus, der Bahnhof, die Mauer von Checkpoint Zero. Der Name kommt von den Turmfalken in den Wänden.

**Geschichte:** Jonas und Anton Rieker waren Brüder. Anton war der Sprengmeister, der Powderman. Eines Morgens fiel die Sirene aus, und er zündete trotzdem, weil der Plan es sagte. Jonas stand noch in der Grube. Seitdem hat Anton keine Ladung mehr ohne Warnung gezündet: erst das Horn, dann zählen, dann feuern. Der Knall damals nahm ihm das Gehör, darum hat er in der Nacht der Räumung die Sirenen von Tungelheim nicht gehört. Für ihn ist die Schicht nie zu Ende gegangen. Er warnt jeden, auch dich, auch wenn er dich umbringen will. **Das ist der Grund, warum man jeden seiner Angriffe kommen sieht.** Die Statue haute Jonas. Anton lässt niemanden an sie heran. Ton wie bei Harvest, Depot und Blackpine: leise, menschlich, mit trockenem Humor.

## 2. Grundriss

176 x 176 m, Mitte (0, 0), `Half = 88`, +z ist Norden, Kamera aus -x/-z (50 Grad). **Alle gemeinsamen Zahlen stehen in `Scripts/Raid/Quarry/QuarryPlan.cs` und gelten**, die übrigen legt Paket M in `QuarryLayout.cs` fest. Das Gelände steigt nur nach +x und +z: Jede Wand zeigt zur Kamera, keine verdeckt den Spieler.

Drei Ebenen nach den Regeln von `World/Storeys.cs` (wie Industrial): Sicht, Schüsse, Explosionen und Beute wirken nur auf der eigenen Ebene, Lärm halb. `FloorTracker` in der Szene. Kanten sind durch niedrige Felsbermen mit Kollision gesichert (0,6 m sichtbar, Kollision höher), niemand fällt.

| Zone | Mitte, Ebene | Inhalt | Härte |
|---|---|---|---|
| WeighStation | (-68, -68), 0 | Zufahrt, Waage, Wiegehaus (begehbar), abgestellte Muldenkipper | 0.3 |
| TurquoiseLake | (-46, -28), 0 | See, Steg, Badeplatz der Arbeiter mit Liegestühlen, Pumpe | 0.35 |
| PitFloor | (-4, -20), 0 | Schaufelradbagger, Bohrlöcher, Zündkasten, Schutthaufen, Endpunkt der Seilbahn | 0.5 |
| Garage | (4, -66), 0 | Werkstatthalle für Muldenkipper (begehbar), Reifenstapel, Tanks | 0.5 |
| CrusherPlant | (58, -58), 0 | Brecher, Förderband, Siebturm, Halden, Steuerhaus | 0.6 |
| DrillField | (-34, 34), 1 | Bohrwagen, Sprengmatten, Pulverfässer, Lore auf Schienen | 0.55 |
| StatueYard | (38, 6), 1 | die Falkenstatue im Gerüst, Steinmetzplatz, Steinsäge, gehauene Blöcke | 0.6 |
| CableStation | (-66, 62), 2 | Bergstation der Seilbahn, Kübel, Winde | 0.6 |
| Canteen | (-10, 68), 2 | Kantine (begehbar), Biertische, Bauwagen, Schichtpfeife | 0.65 |
| Magazine | (68, 66), 2 | Pulverbunker im Hang, Sprengwagen, Platz Radius 17, Boss | 0.85 |

**Ausgänge:** `quarry_gate` „Quarry Gate“ (-82, -80, 0) immer offen · `stone_truck` „Stone Truck“ (76, -80, 0) Rufausgang, ein Muldenkipper holt dich · `rim_trail` „Rim Trail“ (-82, 80, 2) öffnet, sobald zwei Wege freigesprengt sind.
**Uhr:** 20 min. **Sechs Startpunkte**, alle auf Ebene 0, keiner näher als 14 m an Gegnern.

**Quest-Orte** (ID, Punkt, Ebene, Radius): `k_weigh` (-66, -64) 0, 5 · `k_jetty` (-34, -42) 0, 4 · `k_wheel` (-4, -22) 0, 6 · `k_garage` (4, -66) 0, 6 · `k_crusher` (60, -56) 0, 5 · `k_drill` (-34, 34) 1, 5 · `k_statue` (34, 4) 1, 6 · `k_vein` (11, 51) 1, 5 · `k_cable` (-66, 60) 2, 5 · `k_canteen` (-10, 68) 2, 6 · `k_magazine` (68, 66) 2, 9 · `k_lookout` (56, 10) 2, 4

## 3. Regeln fürs Spiel

- **Sprengungen** (`QuarryBlasts`): Vier Ladungen: `north_cut`, `east_cut`, `falcon_cut`, `vein`. Plan je Raid aus dem Samen: erste bei 150 s, dann alle 150 s, zufällige Reihenfolge. Ablauf: 15 s Warnung (Horn dreimal, rote Zone mit 9 m Radius am Boden, Countdown im HUD), Knall, Trümmer weg, 5 s Staub, Weg frei. In der Zone 80 Schaden und wegschleudern, nur auf Ebenen, die der Weg berührt. Der Weg liegt im gebackenen NavMesh und ist bis dahin durch `NavMeshObstacle` (carve) und Kollision gesperrt, danach laufen auch Gegner darüber. Freie Rampen zeigt die Karte.
- **Zündkästen** (`BlastBox`): je Ladung einer, in Sichtweite, 1,5 s halten, dann läuft dieselbe Ladung mit 8 s Warnung.
- **Seilbahn** (`OreRopeway`): alle 9 s ein Kübel ab `Ropeway[0]`, 7 m/s. Einsteigen durch Hineinlaufen, am Ende steigt man selbst aus, vorher geht es nicht. Während der Fahrt unverwundbar nicht, aber Ebene wechselt mit der Höhe. Schießen erlaubt. Gegner fahren nicht mit. Aufwärts geht nichts.
- **Brecher** (`StoneCrusher`): aus, bis der Hebel am Steuerhaus gezogen wird (1 s), läuft 30 s, 20 s Pause. Band 3 m/s, trägt Spieler, Gegner, Leichen und Beute. In den Backen: 60 Schaden je Schlag, Gegner sterben, Spieler wird nach einem Schlag zur Seite geworfen. Gelbe Warnlampe 2 s vor dem Anlauf.
- **Lose Blöcke** (`LooseRocks`): 8 Stellen an den Kanten von Ebene 1 und 2. 60 Leben, jeder Schuss lässt sie sichtbar wackeln. Dann 0,8 s Bodenspur auf der tieferen Ebene, dann rollen sie 12 m weit: 70 Schaden, Boss 80. Danach liegt der Block als Deckung da.
- **Falken** (`Kestrels`): 6 Vögel, ein Mesh, kein NavMesh. Sitzen auf Wänden, fliegen bei Läufern im Umkreis von 10 m auf (auch bei Gegnern, das ist das Warnzeichen). Einer kreist über einer versteckten Kiste („falcon cache“), die je Raid an einer von sechs Stellen liegt.
- **Ereignisse** (`QuarryDirector`, zwei von fünf je Raid):
  - *Fire in the Hole* „FIRE IN THE HOLE“: eine Kette aus acht Ladungen läuft 20 s lang die Terrasse entlang, jede 1,5 s vorher rot. In der Wand liegt danach eine Goldader mit guter Beute.
  - *The Lake Drains* „THE LAKE DRAINS“: Gurgeln, das Wasser sinkt in 20 s um 1,5 m. Auf dem Grund steht ein alter Muldenkipper mit sehr guter Kiste. Nach 90 s kommt das Wasser zurück.
  - *Runaway Truck* „RUNAWAY TRUCK“: Ein Muldenkipper löst sich oben und donnert den ganzen Haul Road hinunter (Bahn aus `QuarryPlan.Ramps`), hupt, plättet alles. Unten kippt er um und verliert die Ladung.
  - *Lunch Break* „LUNCH BREAK“: Die Schichtpfeife geht. 45 s lang legen alle Raider außer Wachen die Arbeit nieder und gehen zur Kantine. Freie Bahn überall sonst, volles Haus oben.
  - *Falcon Hour* „FALCON HOUR“: Alle Falken steigen auf und ziehen einen Kreis über einem Lager der Raider, das erst jetzt aufgedeckt wird: Trupp mit Anführer, beste Kiste.
- **The Powderman** (Anton Rieker, `the_powderman`): breit, Lederschürze, Gehörschutz um den Hals, weißer Schnurrbart, Sprengfass auf dem Rücken, Zündkasten am Gürtel, Horn, Dynamit im Bandelier. 1040 Leben, Phasen bei 65 % und 30 %. **Springt über Hindernisse** (`BossVault`, von Anfang an) und zieht jeden Angriff mit Horn oder Zuruf vor.
  1. *Sticks* „FIRE IN THE HOLE!“: drei Stangen, Bodenringe 1,2 s, die zweite und dritte zielen dahin, wohin man läuft (`ReaperMath.Lead`).
  2. *Keg* „ROLL IT DOWN!“: ein Fass rollt, prallt zweimal ab, explodiert. Anschießen lässt es sofort hochgehen, auch neben ihm.
  3. *Drill Line* „DRILL. LOAD. STAND CLEAR.“: Reihe aus sieben Ladungen läuft auf den Spieler zu, ab Phase 2 zwei gekreuzte Reihen.
  4. *Plunger Slam* nah: schlägt den Zündkasten auf den Boden, Ring 4 m, 0,8 s, dann Druckwelle.
  5. ab 65 % *Clear the Face* „THAT ROCK IS IN MY WAY!“: Er sprengt die Deckung, hinter der man steht. Der Platz hat sechs Felsen (`Quarry_ArenaRock`), sie kommen nicht wieder.
  6. ab 65 % *The Big One* „EVERYBODY TAKES COVER. EVERYBODY.“: 4 s Horn, dann eine Druckwelle über den ganzen Platz. Nur hinter einem Felsen ist man sicher (Linie von ihm zum Spieler). Wer ihm zu viele Felsen geopfert hat, muss ganz an den Rand und nimmt halben Schaden. Es bleiben immer mindestens zwei Felsen stehen, bis Phase 3.
  7. ab 30 % *Short Fuse* „I COUNT. YOU RUN. FIVE. FOUR.“: Er zündet das Fass auf dem Rücken und rennt los, fünf Sekunden. Trifft man das Fass (die Rückseite), geht es hoch: 4 s betäubt, anderthalbfacher Schaden. Sonst explodiert er in 5 m Umkreis und nimmt selbst keinen Schaden.
  Tod: Er setzt sich, nimmt den Gehörschutz ab und hört zum ersten Mal wieder die Falken. Zeile: „Jonas. Shift's over.“ Trophäe `powderman_plunger` „Powderman's Plunger“.
  Lehre aus dem Reaper: Wer nur im Kreis um einen Felsen läuft, muss getroffen werden. Test dafür im Plan (reines C#).

## 4. Grenzen fürs Handy

Je Bild höchstens 130 Draw Calls ohne Gegner. Wände, Terrassen und Bermen werden zu Stücken von 32 m zusammengefasst (`IndustrialChunkMerger`-Muster oder das von `ForestBuilder`). Wasser ohne Transparenz und Spiegelung, bewegte Farbe reicht. Höchstens 6 Lichter ohne Schatten, 250 Partikel, Staub als wenige große Flächen. Map im APK höchstens 25 MB, keine Datei über 60 MB.

**Lehren aus den letzten Karten, gelten für alle:**
- **Bodenschichten liegen mindestens 2 mm auseinander**, sonst flackert es. Gleiches Material auf gleicher Höhe ist erlaubt. Zwei Teile haben nie eine gemeinsame sichtbare Ebene.
- Nichts steckt in etwas anderem, nichts schwebt. Lange Schatten oder Spritzer nie als spitze Zacken.
- `CombineMeshes` nimmt keine gepackten Normalen (`LakeIce.Unpacked`); FBX-Wurzeln und `Anim_*` ohne Drehung (`ForestContentBuilder.Upright`).
- `NavMesh.SamplePosition` immer vom Boden der richtigen Ebene aus (`Storeys.Sample`), nie von der Körpermitte.

## 5. Arbeitspakete

**Alle arbeiten in `C:/Users/Otigo/Documents/GitHub/Escape-Dustline/.claude/worktrees/quarry` (Branch `quarry`). Jede Datei gehört genau einem Paket.** Kein git-Schreibbefehl, kein Unity, nie im Hauptordner arbeiten, nichts anderes löschen. Keine eigenen Unteragenten. C# prüft `bash tools/compile-check.sh`; Fehler in fremden Dateien, die gerade entstehen, ignorieren. Neue Dateien ohne `.meta` (macht Unity). Blender 4.3 headless: `"/c/Program Files/Blender Foundation/Blender 4.3/blender.exe" -b --factory-startup --python …`; die offene Blender-Sitzung des Nutzers nie anfassen, höchstens zwei eigene Blender gleichzeitig.

| Paket | Eigene Dateien |
|---|---|
| **M Map** | `Scripts/Raid/Maps/Quarry*.cs`, `Editor/QuarryBuilder*.cs`, `Editor/QuarryContentBuilder.cs`, `tools/quarry_*.py`; Verdrahtung in `SceneNames`, `RaidMaps`, `MapBosses`, `SquadTiers`, `EnemyRoster`, `MinimapBaker`, `DestructiblesBuilder`, `GroundLook`, `OcclusionFader`; Tests `QuarryLayoutTests`, `QuarrySceneTests`, `RaidMapsTests`, `RaidMapAccessTests`, `RaidSpawnsTests` |
| **P1 Fels, Maschinen** | `tools/blender/quarry/rock.py`, `machines.py` und ihre FBX |
| **P2 Bauten, Ausstattung** | `tools/blender/quarry/buildings.py`, `props.py` und ihre FBX |
| **T Mechaniken, Ereignisse** | `Scripts/Raid/Quarry/**` außer `QuarryPlan.cs`; `ExtractionZone.cs`, `ExitRules.cs`, `MinimapView.cs`, `CheatEvents.cs`, `RaidClockView.cs`, `docs/events.md`, `Icon Dump/Anforderungen/SOUND-LISTE.md` (nur Abschnitt Quarry anhängen); kleine Eingriffe in `RangedEnemy.cs`, `PlayerController.cs`; Tests `QuarryMechanicsTests`, `QuarryEventTests`, `CheatTests` |
| **B Boss** | `Scripts/Enemies/Quarry/**`, `Editor/QuarryEnemyBuilder.cs`, `tools/blender/powderman/`, `boss_anim.py`, `render_boss_anim.py`, `BossMoves.cs`, `BossAnimator.cs`, `Art/Models/Quarry/Enemies/`, `BossClips.fbx`; Tests `PowdermanTests`, `BossMoveTests` |
| **Q Quests, Lore** | `Resources/Quests/*.json`, `Scripts/Quests/**`, `EconomyContent.cs`, `docs/questline-masterplan.md`, `docs/karten-plan.md`; Tests `Quest*Tests`, `TraderContentTests` |

`QuarryPlan.cs`, `tools/blender/quarry/kit.py`, `tools/blender/make_quarry_kit.py`, dieses Dokument, Sounds, Unity und git gehören der Hauptsession.

### Modelle

Ordner `Assets/_Project/Art/Models/Quarry/`. Ursprung Mitte der Grundfläche am Boden, Front +z, Meter (Breite x, Höhe y, Tiefe z). **Die Kamera sieht -x und -z:** Was man sehen soll, gehört auf diese Seiten. `COL_*` Kollision, `Anim_*` bewegt, `Light_*` schaltbare Lampe als eigenes Mesh, `Floor` Oberkante 0,02 m, `Deco_Roof` blendet beim Betreten aus. Kalkstaub auf Oberseiten. Prüfen: `blender … --python tools/blender/make_quarry_kit.py -- --module rock|machines|buildings|props [--only A,B] [--sheet x.png] [--views game,iso,front,left]`, Blätter ansehen, bevor etwas als fertig gilt. Maßstab für Güte: `docs/devlog/props-muster/`.

| Datei | Maß | Paket, Hinweis |
|---|---|---|
| `Quarry_Cliff_A/B/C` | 8 x 4 x 1.6 | P1, Terrassenwand, Front -z, Rückseite offen; Oberkante genau 4,0; nahtlos aneinanderreihbar; Sägespuren, Bohrlöcher, einzelne Goldader in C |
| `Quarry_Cliff_Corner_In`, `Quarry_Cliff_Corner_Out`, `Quarry_Cliff_End` | 2 x 4 x 2 | P1 |
| `Quarry_CliffHigh_A/B` | 8 x 9 x 3 | P1, Kartenrand im Norden und Osten |
| `Quarry_Ramp_9`, `Quarry_Ramp_6` | 9 / 6 x 4 x 16 | P1, steigt nach +z von 0 auf 4, Fahrspuren, Seitenwände, glatte Kollision `COL_Ramp` |
| `Quarry_Rubble_Ramp`, `Quarry_Rubble_Gorge` | 7 x 5 x 16; 14 x 4.5 x 3 | P1, Schutt, der den Weg versperrt; einzelne Brocken als `Anim_Rock_*` für den Knall |
| `Quarry_Berm_A/B` | 4 x 0.7 x 1 | P1, Felskante oben an jeder Wand |
| `Quarry_Rock_A/B/C/D`, `Quarry_LooseRock`, `Quarry_ArenaRock` | 1.5 bis 4; Ø 1.8; 3 x 2.4 x 2 | P1, `ArenaRock` mit `State_0..2` heil bis zerbrochen |
| `Quarry_Block_A/B/C`, `Quarry_BlockStack` | gesägte Quader, 2 bis 4 | P1 |
| `Quarry_Kestrel` | 9 x 14 x 8 | P1, **Glanzstück**: Falke mit halb ausgebreiteten Flügeln, Kopf fertig gemeißelt, unten noch roher Block, eigenes Gerüst |
| `Quarry_Pine`, `Quarry_Bush_A/B`, `Quarry_GrassDry`, `Quarry_Reeds` | klein, zäh, krumm | P1 |
| `Quarry_BucketWheel` | 26 x 12 x 9 | P1, Schaufelradbagger, `Anim_Wheel`, Ausleger zeigt nach -x, darunter durchlaufen möglich |
| `Quarry_HaulTruck`, `Quarry_HaulTruck_Wreck` | 5 x 5 x 9 | P1, riesiger gelber Muldenkipper, `Anim_Wheel_*`, `Anim_Bed` |
| `Quarry_Crusher` | 9 x 8 x 8 | P1, Backen `Anim_Jaw_L/R`, Einlauf nach -x auf Höhe 0, `Light_Warn` |
| `Quarry_Belt_8`, `Quarry_BeltHead` | 3 x 0.35 x 8; 3 x 1 x 1.5 | P1, begehbares Band |
| `Quarry_DrillRig`, `Quarry_Excavator`, `Quarry_StoneSaw`, `Quarry_Pump` | 3 x 6 x 5; 4 x 5 x 8; 5 x 4 x 3; 2 x 2 x 2 | P1, `Anim_Drill`, `Anim_Blade` |
| `Quarry_Garage` | 20 x 8 x 12 | P2, begehbar, zwei Tore 5 m nach -z, Grube, Kran |
| `Quarry_Canteen` | 14 x 5 x 9 | P2, begehbar, Theke, Tische, Schichtpfeife `Light_Whistle` |
| `Quarry_WeighHouse`, `Quarry_ControlHut`, `Quarry_SiteTrailer_A/B` | 6 x 4 x 5; 4 x 4 x 4; 6 x 3 x 2.6 | P2, Wiegehaus begehbar |
| `Quarry_Magazine` | 14 x 6 x 8 | P2, Pulverbunker im Fels, Stahltor nach -z, Warnschilder, `Light_Warn` |
| `Quarry_CableTop`, `Quarry_CableMast`, `Quarry_CableEnd` | 9 x 9 x 8; 2 x 10 x 2; 5 x 6 x 5 | P2, `Anim_Wheel` |
| `Quarry_OreBucket` | 2.2 x 2.6 x 2.2 | P2, Ursprung am Boden des Kübels, Gehänge oben, offen nach +x |
| `Quarry_ScreenTower` | 6 x 11 x 6 | P2, Siebturm |
| `Quarry_BlastBox` | 0.8 x 1.1 x 0.8 | P2, Zündkasten, `Anim_Plunger`, `Light_Ready` |
| `Quarry_Siren`, `Quarry_BlastSign`, `Quarry_Charge` | Höhe 5; 2; klein | P2, `Light_Siren`; Ladung in der Wand mit rotem Licht |
| `Quarry_PowderKeg`, `Quarry_KegStack`, `Quarry_DynamiteCrate`, `Quarry_BlastMats` | klein | P2, `PowderKeg` zerstörbar |
| `Quarry_Jetty`, `Quarry_Deckchairs`, `Quarry_Parasol`, `Quarry_RowBoat` | passend | P2, Badeplatz der Arbeiter |
| `Quarry_Scale`, `Quarry_Barrier`, `Quarry_TireStack`, `Quarry_FuelTank`, `Quarry_MineCart`, `Quarry_CartTrack_4`, `Quarry_BeerTable`, `Quarry_LightTower`, `Quarry_ToolRack`, `Quarry_Fence`, `Quarry_Nest`, `Quarry_Memorial` | passend | P2, `Memorial`: Jonas' Helm und Brotdose vor einem Stein |

### Schnittstellen im Code

- **T liefert** `QuarryDirector` (wie `ForestDirector`: `Current`, `Force(QuarryEvent)`, `IsRunning`, `PlaceOf`, `Changed`), `QuarryContent` (Prefab-Liste in `Resources/Quarry`, befüllt durch `QuarryContentBuilder`), `QuarryBlasts` mit `static QuarryBlasts Current`, `int Opened`, `bool IsOpen(string id)`, `bool Trigger(string id, float warnSeconds)`, `event Action<string> Blasted`; `ExitRule.TwoBlasts` für `rim_trail`.
- **B** braucht nichts von T. Arena-Felsen stellt M als `Quarry_ArenaRock` auf (sechs, `QuarryLayout.ArenaRocks`), B findet sie über den Komponententyp `ArenaRock` (liefert B, `Scripts/Enemies/Quarry/ArenaRock.cs`, M hängt ihn an). Alle `Current` sind außerhalb der Karte `null`, der Boss läuft auch dann. Prefab `Enemy_Powderman`, Leiche `Container_CorpsePowderman`.
- **Q** definiert Haken wie bei Depot und Forest in `QuestRaidDirector`: `OnRopewayNow`, `BlastsOpenedNow`; **T** setzt sie.
- **M stellt** alles Feste unter seinem Dateinamen auf; Bewegtes, `Anim_*`, `Light_*` nicht statisch und nicht im NavMesh. Schutt, Kübel, Band, lose Blöcke, Zündkästen und Falken stellt T zur Laufzeit auf, Orte stehen in `QuarryLayout` (`BlastSites`, `BlastBoxes`, `LooseRocks`, `Perches`, `FalconCaches`, `CrusherLever`). **M legt diese Listen als Erstes an**, damit T dagegen übersetzen kann.
- Boden: M erzeugt Flächen je Ebene und Rampen als eigenes Mesh (`QuarryBuilder.Ground`), Wände sind die Cliff-Modelle davor.
