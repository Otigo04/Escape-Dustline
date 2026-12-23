# Checkpoint Zero: Entwurf und Arbeitspakete

Stand 23.12.2026. Map-ID `checkpoint`, Szene `Raid_Checkpoint`, Level 22 und `Q-MAIN-4-03`, Schwierigkeit schwer. Texte im Spiel englisch, Dokumente deutsch, Kommentare im Code englisch und knapp.

**Auftrag von Orhan:** „ein richtig geiler Ort, so richtig viel Zeug, viel Action“, ein bisschen größer als die letzten Karten. **Keine Karte darf aufgebaut sein wie eine andere, jede ist einzigartig.** Keine Container-Rätsel, nichts Repetitives. Kein Nachschub, man muss in Ruhe looten können. Der Boss heißt **Paulingo** (Vorgabe in Abschnitt 3).

## 1. Die Idee

**Eine Reise von West nach Ost, quer durch eine Mauer.** Alle bisherigen Karten sind Orte, um die man herumläuft. Diese hier ist eine Strecke: 260 m lang, 160 m breit. Man startet immer im Westen und will in den Osten. Dazwischen steht ein einziges, 160 m langes Bauwerk: die Mauer. Man geht nicht nur durch sie hindurch, sondern in ihr und auf ihr.

| Karte | Aufbau | Das macht Checkpoint Zero nicht |
|---|---|---|
| Valeria, Suburbs | Dorf, Straßenzüge | keine Wohnstraßen mit Hausnummern |
| Harvest, Blackpine | offene Felder, Waldlichtungen | keine freie Landschaft ohne Richtung |
| Industrial, Depot | Hallen, Gleise, Wagen | keine Fabrik, keine Züge, keine Container |
| Quarry | Terrassen, Sprengungen | keine Höhenstufen im Gelände |
| Old Tungelheim | Häuserraster, Dächer, Tunnel | kein Raster, keine Dachsprünge, kein Tunnel, keine Uhr |

Neun Dinge, die es nur hier gibt:
1. **Die Mauer als Haus.** 160 m lang, 14 m dick, zwei Stockwerke voller Räume und oben der Wehrgang über die ganze Karte.
2. **Fünf Wege hindurch**, jeder spielt sich anders: das große Tor, das Loch, das ein Lkw gerissen hat, der Dienstgang durch die Waffenkammer, der Zellentrakt und das **Kofferband**, auf dem man sich durch den Röntgenscanner fahren lässt.
3. **Suchscheinwerfer**, die wandern. Wer im Licht stehen bleibt, löst Alarm aus: Das Tor fällt zu, die Wandgeschütze wachen auf. **Der Alarm ruft niemanden.**
4. **Geschütze zum Selberschießen** auf dem Wehrgang: hinsetzen und den Streifen umpflügen.
5. **Der Mohnstreifen.** Im Todesstreifen ist seit Jahren niemand gelaufen, darum ist er der schönste Ort der Karte. Und voller Minen, die man sieht, umgeht oder Gegnern vor die Füße hochjagt.
6. **Die Schlange.** Hunderte warteten hier wochenlang. Autos, in denen gewohnt wurde, dahinter eine ganze Zeltstadt mit Schule, Küche und Fußballtor.
7. **Der Hof der beschlagnahmten Dinge:** ein Karussell, Klaviere, ein Segelboot, eine Kinoleinwand, ein ausgestopfter Bär, hundert Fahrräder. Alles, was man nicht mitnehmen durfte.
8. **Das Visum.** Das Grenzhaus am Ende lässt nur Leute mit Stempel hinaus. Drei Büros stempeln.
9. **Die andere Seite.** Hinter der Brücke liegt ein blitzsauberes Dorf mit Kirschblüten, gedeckten Tischen und einem Willkommensbanner. Es ist leer. Es hat immer nur gewartet.

**Wahrzeichen:** die Mauer selbst, das Torhaus und „The Eye“, der runde Beobachtungsturm im Mohn.

**Stimmung:** Die Farben wechseln mit dem Weg. Im Westen kalter blauer Morgen, nasser Asphalt, Petrol und Warngelb. An der Mauer heller Beton. Im Streifen knallroter Mohn in hohem Gras. Hinter dem Fluss Frühlingssonne, frisches Grün, rosa Kirschblüte, helle Fassaden. Wer drüben ankommt, soll aufatmen.
Palette und Leuchtfarben stehen in `tools/blender/checkpoint/kit.py`; die Farben im Code sind dieselben.

**Geschichte:** Zuerst standen hier zwei Häuschen und eine weiße Linie auf der Brücke, der Grenzer kannte jeden mit Namen. Dann kam der Befehl, die Linie „für drei Tage“ zu schließen. Die Leute stellten sich an und warteten, die Schlange wurde ein Ort. Die Mauer wuchs, das Radio wiederholte jeden Morgen dieselbe Durchsage. Drüben hat man das Dorf für die Ankommenden hergerichtet, Betten bezogen, Tische gedeckt, jeden Tag frisch, bis auch dort niemand mehr kam. Ton wie bei Harvest, Depot, Blackpine, Quarry und Old Tungelheim: leise, menschlich, trockener Humor.

## 2. Grundriss

`HalfX = 130`, `HalfZ = 80`, Mitte (0, 0), +x Osten, +z Norden, Kamera aus -x/-z (50 Grad). **Achtung, die Karte ist nicht quadratisch.** Alle gemeinsamen Zahlen stehen in `Scripts/Raid/Checkpoint/CheckpointPlan.cs` und gelten, die übrigen legt M1 in `CheckpointLayout.cs` fest.

| Zone | Mitte | Inhalt | Härte |
|---|---|---|---|
| LongQueue | (-104, 0) | dreispurige Autoschlange, Wohnmobile, Bus, Lkw, Bäckerwagen, Spuren vom Warten | 0.25, ruhiger Anfang |
| WaitingTown | (-104, 47) | Zeltstadt: Gemeinschaftsküche, Schulbus als Schule, Friseur, Fußballplatz, Nummernausgabe | 0.35 |
| Inspection | (-58, 0) | Kontrollspuren unter dem großen Vordach, Kabinen, Grube, Schranken | 0.55 |
| CustomsHall | (-56, 39) | Zollhalle zum Hineingehen: Schalter, Wartebänke, Kofferbänder, Visumbüro | 0.6 |
| Impound | (-61, -49) | Hof der beschlagnahmten Dinge, Asservatenschuppen, Feuerwerk | 0.5 |
| TheWall | (-23, 0), 0 und 4 | Mannschaftsräume, Waffenkammer, Torhaus, Scanner, Zellen, Funk- und Fernmelderaum | 0.75 |
| WallWalk | (-23, 0), 8 | Wehrgang, Scheinwerfer, Geschütze, Scharfschützen | 0.75 |
| PoppyStrip | (18, 0) | Mohn, Minen, Panzersperren, Draht, Krater, ausgebrannter Panzer, Hundezwinger | 0.7 |
| TheEye | (20, 46), 0 und 4 | runder Turm, Schaltraum der Scheinwerfer | 0.8 |
| River | (58, 0) | Fluss, Zero Bridge mit der weißen Linie, Fährfloß, Angelsteg | 0.6 |
| FarSide | (100, -29) | Dorfplatz, Café, Duty Free, Gästehaus, Kapelle, Kirschallee, Grenzhaus | 0.6 |
| ZeroPlaza | (100, 48) | runder Festplatz mit Fahnen, Bühne am Rand, Arena von Paulingo, vier Hydranten | 0.9 |

**Kein leerer Meter:** Vom Start bis zum Grenzhaus kommt alle 20 bis 25 m etwas Neues. Jede Zone hat zwei Wege hinein und hinaus. Straßen und Wege führen sichtbar weiter (im Westen die Landstraße mit noch mehr Autos hinter dem Rand, im Osten die Allee, Fluss und Mauer laufen über den Rand hinaus).

**Sechs Startpunkte**, alle im Westen (x < -84), keiner näher als 28 m an Gegnern, um jeden herum Beute in Ruhe.
**Ausgänge:** `way_back` „The Way Back“ (-124, -20) immer offen · `river_boat` „River Boat“ (47.5, 72) Rufausgang · `border_house` „Border House“ (122, -8), offen für den, der ein gestempeltes Visum hat (`ExitRule.Visa`).
**Uhr:** 24 min.

**Quest-Orte** (ID, Punkt, Ebene, Radius): `c_queue` (-104, 0) 0, 6 · `c_school` (-112, 62) 0, 6 · `c_kitchen` (-94, 36) 0, 6 · `c_hall` (-56, 40) 0, 7 · `c_impound` (-61, -49) 0, 7 · `c_cells` (-23, 48) 1, 6 · `c_signals` (-23, 70) 1, 6 · `c_walk` (-23, -28) 2, 6 · `c_tank` (12, -46) 0, 5 · `c_eye` (20, 46) 1, 6 · `c_line` (58, 0) 0, 4 · `c_cafe` (92, -34) 0, 6 · `c_chapel` (112, -58) 0, 6

## 3. Regeln fürs Spiel

- **Kein Nachschub** (hart, mit Test): `RaidClockSettings.Reinforcements = false`, `FactionFeud` läuft hier nicht, kein Alarm, kein Ereignis, kein Geschütz erzeugt Gegner oder hetzt alle auf den Spieler. Am Ende der Zeit gilt `StormToll` wie in Old Tungelheim.
- **Gegner:** im Raid gewürfelt 20 bis 28 (`EnemiesMin/Max`), alle von Anfang an da. Trupps und Streifen, drei Scharfschützen auf dem Wehrgang (glitzern vor dem Schuss), schwer Gepanzerte am Tor, in der Mauer höchstens drei je Abschnitt, zwei Abschnitte sind leer. Westlich von x = -84 keine.
- **Scheinwerfer** (`Searchlight`): deutlich sichtbarer Lichtkreis am Boden (Radius `BeamRadius`), wandert ruhig. `SpottedAfter` Sekunden im Licht, dazu ein Balken über dem Kopf, dann Alarm. Rolle, Deckung und Dach schützen. Lampen lassen sich ausschießen. Der Schaltraum in The Eye schaltet alle für 90 s aus.
- **Alarm** (`BorderAlarm`): `AlarmSeconds` lang Sirene, rotes Licht, das Tor fällt zu (langsam, zerquetscht niemanden, wer darunter steht wird hinausgeschoben), die Wandgeschütze schießen auf Ziele in ihrem Halbkreis, die sie sehen: 0,8 s roter Zielstrahl, dann kurze Salve, mäßiger Schaden. Danach `AlarmPause` Ruhe. Die vier anderen Wege bleiben immer offen, man sitzt nie fest. Geschütze lassen sich zerstören.
- **Geschütze bemannen** (`WallGun`): hingehen, halten, dann zielt der rechte Stick wie immer, breite Salven, 12 s, danach 40 s Abkühlen. Gegner in Deckung zucken zurück. Weglaufen beendet es.
- **Minen** (`BorderMine`): sichtbar, blinkend, mit Schildern am Feldrand. Drauftreten: Klick, 0,6 s, dann Knall. Schüsse und Explosionen zünden sie, Nachbarn mit Verzögerung: Kettenreaktion. Treffen auch Gegner. Gegner laufen auf ihren Wegen nicht hinein, man kann sie aber hineinlocken. Je Feld führt mindestens ein sicherer Trampelpfad hindurch.
- **Kofferband** (`LuggageBelt`): läuft von der Zollhalle durch den Scanner auf den Streifen, trägt Koffer und Leute mit 2,5 m/s. Im Scanner sieht man auf dem Schirm kurz, was man im Rucksack hat (reine Schau, ein Skelett aus Licht). Koffer lassen sich aufschießen: kleine Beute.
- **Floß** (`RopeRaft`): draufstehen, es zieht sich in 6 s hinüber. **Fluchtseil** (`EscapeLine`): vom Wehrgang über Streifen und Fluss ins Dorf, 11 m/s, Schießen erlaubt, nur in eine Richtung. Der Fluss ist sonst nicht betretbar.
- **Visum** (`VisaDesk`): 2 s halten, Stempel knallt, „EXIT VISA GRANTED“. Einer reicht. Bei Sturm sind alle Ausgänge offen.
- **Ereignisse** (`CheckpointDirector`, **drei von sechs je Raid**, keins erzeugt Gegner, alle haben Ansage, Vorwarnung am Boden und Beute):
  - *Breakthrough* „SOMETHING HEAVY IS COMING“: Ein führerloser Panzer erwacht in der Schlange, walzt die Straße entlang, plättet Autos und Gegner, durchbricht die Schranken, rollt durchs Tor und bleibt mit offener Luke im Mohn stehen. Innen: Beute. Autos auf seinem Weg stehen als eigene, zerdrückbare Teile da; ist das Tor zu, drückt er es auf.
  - *The Patchwork Balloon* „LOOK UP“: Ein aus Bettlaken und Regenjacken genähter Heißluftballon treibt über die ganze Karte, wirft Ballast ab (Taschen mit Beute), landet auf der anderen Seite, der Korb ist die beste Kiste.
  - *Border Open* „THE BORDER IS OPEN FOR SIXTY SECONDS“: Eine müde Stimme im Lautsprecher. Alle Lichter grün, Tor oben, Scheinwerfer und Geschütze aus, der Tresor mit den einbehaltenen Wertsachen steht offen.
  - *Lost Luggage* „ALL BAGS MUST GO“: Das Kofferband dreht durch und schießt zwanzig Koffer in hohem Bogen über Halle und Streifen, jeder platzt beim Aufprall auf.
  - *Confiscated Fireworks* „WHO KEEPS FIREWORKS IN A SHED“: Der Schuppen im Hof brennt. 40 s Raketen in allen Farben, ein paar fliegen flach (Bahnen am Boden), dazu Schätze aus dem gesprengten Schuppen. Gegner nahebei sind geblendet.
  - *Thunderstorm* „THE WIRE HUMS“: Blitze schlagen in Masten, Draht und Minenfeld (Bodenring 2 s vorher), Ketten von Minen gehen hoch, elektrische Schlösser springen auf: vier Schränke in der Mauer.
- **Boss:** Paulingo auf dem Festplatz, siehe unten. Arena frei und eben, `BossVault` von Anfang an wie bei den anderen Bossen.

### Paulingo (`paulingo`, Vorgabe von Orhan vom 23.12.2026)

**Vorgabe:** Er heißt genau „Paulingo“. Hauptfähigkeit: Er wirft Molotowcocktails. Er ruft kleine Raider herbei, die auch Molotows werfen. **Je weniger Leben er hat, desto stärker wird er**, mit Phasen, die ihn sichtbar verändern. Schlicht schwarz gekleidet, Kapuze, Sturmhaube wie ein Räuber, etwas größer als normal. Dazu weitere starke Angriffe.

**Figur:** Räuber, ganz in Schwarz: Kapuzenpulli mit hochgezogener Kapuze, gestrickte Sturmhaube mit Augenschlitzen, Handschuhe, Turnschuhe, Gurt mit klirrenden Flaschen, Beutesack über der Schulter. Maßstab 1,35. Das Schwarz braucht Kanten, Falten und einen warmen Feuerschein als Randlicht, damit er auf dem hellen Festplatz nicht zum Fleck wird. Einzige Farbe: die glühenden Lappen der Flaschen.
**Leben:** 1750, Phasen bei 65 % und 30 %. Zusätzlich steigen Tempo, Wurffolge und Schaden **stufenlos** mit dem fehlenden Leben (bis +35 % Tempo, +30 % Schaden), rein und testbar in `PaulingoPlan`.
**Aussehen je Phase:** 1 Kapuze auf, Sack über der Schulter. 2 Kapuze fällt, Sack brennt, eine Flasche in jeder Hand. 3 er steht selbst in Flammen, Ärmel verkohlt, Augen glühen.
**Der Trick im Kampf:** Holt er aus, leuchtet die Flasche. **Schießt man ihm die Flasche aus der Hand, brennt er selbst**: 3 s benommen, anderthalbfacher Schaden. Fliegende Flaschen lassen sich in der Luft zerschießen. Vier **Hydranten** am Platzrand (`CheckpointPlan.Hydrants`): anschießen, 6 s Wasserfontäne löscht alles im Umkreis von 6 m, danach 25 s Pause.

Feuerpfützen brennen 6 s, höchstens 10 gleichzeitig, immer mit einem freien Weg. Jeden Angriff sieht man kommen, nie derselbe zweimal hintereinander.
1. **Molotov** „HAVE A DRINK!“: Bogenwurf auf den Spieler, Bodenring 0,9 s, Pfütze 2,5 m.
2. **Round on Me** „THIS ROUND'S ON ME!“: drei, später fünf Flaschen als Fächer mit Lücken, zielt vor den laufenden Spieler.
3. **The Crew** „BOYS! LIGHT IT UP!“: pfeift, zwei kleine Maskierte (`Matchstick`) klettern über den Platzrand und werfen kleine Molotows. **Ausnahme von „kein Nachschub“, ausdrücklich von Orhan gewünscht:** nur im Bosskampf, höchstens drei zugleich, höchstens acht im ganzen Kampf, sie verlassen den Platz nicht, zählen nicht für `EnemiesMin/Max`, geben kaum Beute, und fliehen, wenn Paulingo fällt oder der Kampf abbricht.
4. **Fuse** „CATCH ME IF YOU CAN!“: sprintet mit leckem Kanister um den Spieler, die Benzinspur glänzt 1,2 s und geht dann der Länge nach hoch. Rechtzeitig heraustreten oder die Spur selbst mit einem Schuss zünden, solange er darauf steht: Dann trifft sie ihn.
5. **Smoke and Sack** „NOW YOU SEE ME...“: Rauchbombe, er ist weg, Fußspuren zeigen den Weg, dann schwingt er von der Seite den schweren Beutesack (Halbkreis 3 m, 0,8 s Warnung). Danebengeschlagen fallen Münzen heraus.
6. **Hold-Up** „HANDS UP!“: abgesägte Flinte, Kegel 9 m, 1 s Warnung, zwei Schüsse, der zweite neu gezielt.
7. beim Wechsel auf 65 % und danach selten **The Getaway** „WHERE'S MY RIDE?“: Ein schwarzer Fluchtwagen rast quer über den Platz (`CheckpointPlan.GetawayLane`, Bahn 1,6 s vorher), plättet alles, zieht Feuer hinter sich her und setzt zwei Matchsticks ab, sofern die Grenze es erlaubt.
8. ab 65 % **Ring of Fire** „NOBODY LEAVES!“: ein Feuerring um den Platz zieht sich zusammen, zwei Lücken wandern langsam. Hindurch oder mit der Rolle.
9. ab 30 % **Burning Man** „NOW I'M WARM!“: zündet sich selbst an, jeder Schritt hinterlässt Flammen, drei Sturmläufe. Im Wasser eines Hydranten zischt er aus: 4 s benommen.
10. ab 30 % **Last Call** „LAST CALL!“: wirft einen ganzen Kasten hoch, zwölf Flaschen regnen in einem Muster mit klaren sicheren Bahnen.
**Tod:** Das Feuer geht aus, er zieht die Haube ab, darunter ein ganz gewöhnliches Gesicht. „Heh. I just wanted across.“ Trophäe `paulingo_mask` „Paulingo's Mask“.

**Geschichte (Vorschlag, Orhan darf ändern):** Paulingo hat die Bank von Tungelheim ausgeraubt und wollte mit dem Sack über die Grenze. Er stand als Einziger nicht in der Schlange. Drüben gab es nichts zu kaufen und niemanden zu bestehlen: Alles war umsonst. Das hat er nicht verkraftet.

## 4. Grenzen fürs Handy

Je Bild höchstens 130 Draw Calls ohne Gegner. Statische Teile in Stücken von 32 m zusammengefasst, Innenräume nur sichtbar, wenn man drin ist. Höchstens 6 Lichter ohne Schatten (Scheinwerfer: ein Lichtkegel als Netz und ein Fleck am Boden, kein echtes Spotlight je Lampe), 250 Partikel. Mohn und Gras als wenige große Netze oder instanziert, ohne Schatten. Map im APK höchstens 35 MB, keine Datei über 60 MB.

**Kamera:** Sie steht im Südwesten und schaut nach Nordosten. Alles Hohe verdeckt, was nördlich und östlich davon liegt. Deshalb: östlich der Mauer 6 m Draht, die niemand betritt; in der Mauer werden die Wände zur Kamera weggeschnitten (`StoreyBuilding`); Vordach, Brückenbogen und Hallendächer blenden aus, wenn der Spieler darunter ist; Bögen und Masten der Brücke nur an ihrer Nordseite.

**Lehren aus den letzten Karten, gelten für alle:**
- Bodenschichten mindestens 2 mm auseinander, sonst flackert es. Zwei Teile haben nie eine gemeinsame sichtbare Ebene.
- Nichts steckt in etwas anderem, nichts schwebt. Straßen enden nie im Nichts. Boden nie eine leere Fläche.
- **Treppen müssen sofort auffallen und frei zu sehen sein:** keine Innenwand auf der Kameraseite davor, helle Kante, im Netz als eigenes Kind `Stair…`. Innenwände heißen `Inner…` (werden vor dem Spieler gekürzt).
- Ein Ausgang oder Gegenstand auf einer oberen Ebene darf von unten nicht aussehen, als stünde er am Boden.
- `CombineMeshes` nimmt keine gepackten Normalen (`LakeIce.Unpacked`); FBX-Wurzeln und `Anim_*` ohne Drehung (`ForestContentBuilder.Upright`).
- `NavMesh.SamplePosition` immer vom Boden der richtigen Ebene (`Storeys.Sample`), nie von der Körpermitte.
- Bedienelemente und Texte groß genug fürs iPhone.
- Maßstab für Güte: `docs/devlog/props-muster/`. Low Poly, aber schön, mit Kanten, Fugen, Details.

## 5. Arbeitspakete

**Alle arbeiten in `/Users/otigo_mac/Dustline/Escape_Dustline-checkpoint` (Branch `checkpoint`). Jede Datei gehört genau einem Paket.** Kein schreibender git-Befehl, kein Unity (auch nicht das `unity`-Programm), nie in `/Users/otigo_mac/Dustline/Escape_Dustline` oder den anderen Nachbarordnern schreiben, nichts löschen, was man nicht selbst angelegt hat. Keine eigenen Unteragenten. Keine Downloads. C# prüft `bash tools/compile-check.sh` (rund 20 s); Fehler in fremden Dateien, die gerade entstehen, ignorieren. Neue Dateien ohne `.meta`. Blender: je Paket höchstens ein Prozess gleichzeitig. Zwischendateien klein halten und in den Scratchpad.

| Paket | Eigene Dateien |
|---|---|
| **M1 Karte** | `Scripts/Raid/Maps/CheckpointLayout.cs`, `CheckpointKit.cs`, `CheckpointMeasures.cs`, `CheckpointNavCheck.cs`, `CheckpointCheck.cs`; `Editor/CheckpointBuilder*.cs`, `Editor/CheckpointContentBuilder.cs`; `tools/checkpoint_measures.py`; Verdrahtung in `SceneNames`, `RaidMaps`, `MapBosses`, `MinimapBaker`, `OcclusionFader`, `GroundLook`, `MusicDirector`; Tests `CheckpointLayoutTests`, `CheckpointSceneTests`, `RaidMapsTests`, `RaidMapAccessTests`, `RaidSpawnsTests`, `AudioTests` |
| **M2 Inhalt** | `Scripts/Raid/Maps/CheckpointLayout.Content.cs`, `CheckpointDressing.cs`, `CheckpointRooms.cs`, `CheckpointAmbience.cs`; `SquadTiers`, `EnemyRoster`, `DestructiblesBuilder`; Tests `CheckpointContentTests` |
| **P1 Mauer** | `tools/blender/checkpoint/wall.py` und ihre FBX |
| **P2 Orte** | `tools/blender/checkpoint/places.py` und ihre FBX |
| **P3 Schlange, Hof** | `tools/blender/checkpoint/queue.py` und ihre FBX |
| **P4 Ausstattung** | `tools/blender/checkpoint/props.py` und ihre FBX |
| **T1 Grenztechnik** | `Scripts/Raid/Checkpoint/`: `Searchlight*`, `BorderAlarm`, `BorderGate`, `WallTurret`, `WallGun`, `BorderMine*`, `LuggageBelt`, `RopeRaft`, `EscapeLine`, `VisaDesk`, `BorderPaths*`; `PlayerController.cs`; Tests `CheckpointBorderTests` |
| **T2 Ereignisse, Ende** | `Scripts/Raid/Checkpoint/`: `CheckpointDirector*`, `CheckpointContent`, `CheckpointEventPlan`, `Breakthrough`, `PatchworkBalloon`, `BorderOpen`, `LostLuggage`, `ShedFireworks`, `WireStorm`; `RaidClock.cs`, `RaidEscalation.cs`, `FactionFeud.cs`, `StormToll.cs`, `ExtractionZone.cs`, `ExitRules.cs`, `RaidClockView.cs`, `MinimapView.cs`, `CheatEvents.cs`, `docs/events.md`; Tests `CheckpointEventTests`, `NoReinforcementsTests`, `CheatTests` |
| **B Boss** | `Scripts/Enemies/Checkpoint/**`, `Editor/CheckpointEnemyBuilder.cs`, `tools/blender/paulingo/`, `boss_anim.py`, `render_boss_anim.py`, `BossMoves.cs`, `BossAnimator.cs`, `BossTrophies.cs`, `Art/Models/Checkpoint/Enemies/`, `BossClips.fbx`; Tests `PaulingoTests`, `BossMoveTests` |
| **Q Quests, Lore** | `Resources/Quests/*.json`, `Scripts/Quests/**`, `EconomyContent.cs`, `docs/questline-masterplan.md`, `docs/karten-plan.md`; Tests `Quest*Tests`, `TraderContentTests` |

`CheckpointPlan.cs`, `tools/blender/checkpoint/kit.py`, `tools/blender/make_checkpoint_kit.py`, dieses Dokument, Sounds, Musik, Unity und git gehören der Hauptsession. Wer dort oder in einem fremden Paket etwas braucht, schreibt es in seinen Abschlussbericht.

### Modelle

Ordner `Assets/_Project/Art/Models/Checkpoint/`. Ursprung Mitte der Grundfläche am Boden, Front -z, Meter (x, y, z). **Die Kamera sieht -x und -z.** `COL_*` Kollision, `Anim_*` bewegt, `Light_*` schaltbar, `Floor` Oberkante 0,02 m. Bauen und prüfen:
`/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/blender/make_checkpoint_kit.py -- --module wall|places|queue|props [--only A,B] [--sheet x.png] [--views game,iso,front,left]`, Blätter ansehen, bevor etwas als fertig gilt.

**P1.** Mauerabschnitte stehen in Weltrichtung: x = Dicke (14), z = Länge. Kinder `L0`, `L1`, `Roof` (Wehrgang, begehbar auf 8,0, Brüstung 1,0 mit Zinnen aus Beton), Außenwände je Stockwerk in `Wall_N/E/S/W`, Innenwände `Inner…`, Treppen `Stair…`. Stirnwände zwischen Abschnitten haben auf jeder Ebene eine Tür bei x = 0, damit man innen durch die ganze Mauer gehen kann (außer über den Breach und die Tordurchfahrt: dort oben über den Steg oder Raum darüber). Je Abschnitt höchstens 9000 Dreiecke.

| Datei | Maß | Hinweis |
|---|---|---|
| `Wall_Barracks` | 14 x 9 x 24 | Schlafraum, Waschraum, Küche; Treppe bis Wehrgang |
| `Wall_Breach` | 14 x 9 x 12 | aufgerissen, Bewehrung, Schutt an den Seiten, freie Gasse 7 m, oben Steg aus Stahl |
| `Wall_Armoury` | 14 x 9 x 32 | Dienstgang bei z = -28, Gitterräume, Treppe bis Wehrgang |
| `Wall_Gatehouse` | 14 x 14 x 24 | **Glanzstück:** Durchfahrt 10 m breit und 3,7 m hoch (der Boden der Ebene 1 liegt bei 4,0), Wachräume links und rechts, Visumbüro darüber (Ebene 1), auf dem Dach Turmaufbau mit einer großen Null aus Blech, der `MannedGuns`, `Searchlights` und den durchgehenden Wehrgang frei lässt; das Tor selbst ist eine eigene Datei |
| `Wall_Gate` | 10.4 x 3.7 x 0.6 | `Anim_Gate`, fährt senkrecht nach unten aus der Decke (offen bleibt nur die Unterkante sichtbar); die Tordurchfahrt verläuft in x |
| `Wall_Scanner` | 14 x 9 x 24 | Röntgentunnel für das Band bei z = 24, Schaltraum mit Schirmen (`Light_Scan`) |
| `Wall_Cells` | 14 x 9 x 24 | Zellen auf beiden Ebenen, Gang bei z = 48, `Anim_Door_*`, Treppe bis Wehrgang |
| `Wall_Signals` | 14 x 15 x 20 | Fernmelderaum, Antennenmast auf dem Dach |
| `Wall_End` | 14 x 9 x 16 | Mauer hinter dem Kartenrand, nicht begehbar |
| `Wall_Apron_8` | 6 x 1.6 x 8 | Draht und Panzersperren am Ostfuß |
| `Wall_Searchlight` | 1.6 x 2.4 x 1.6 | `Anim_Head`, `Light_Lamp` |
| `Wall_Turret`, `Wall_Gun` | 1.6 x 1.6 x 2.4 | `Anim_Yaw` mit `Anim_Pitch`, Automatik und bemanntes Geschütz |
| `Eye_Tower` | 16 x 16 x 16 | runder Turm, L0 und L1 (Schaltraum), Treppe, Kanzel; Kinder wie bei Abschnitten |

**P2.**

| Datei | Maß | Hinweis |
|---|---|---|
| `Place_Canopy` | 30 x 7 x 26 | geschwungenes Vordach auf Stützen, `Roof` ausblendbar, vier Spuren frei |
| `Place_CustomsHall` | 40 x 8 x 30 | Halle zum Hineingehen: Schalter, Wartebereich, Visumbüro (Schreibtisch bei Welt (-56, 48)), Durchlass fürs Band im Osten, Eingänge Süd und West, `Roof` |
| `Place_Belt_4`, `Place_BeltCurve`, `Place_BeltEnd` | 4 x 0.9 x 3 | Kofferband, Oberkante 0,35 begehbar |
| `Place_ImpoundShed` | 12 x 5 x 9 | Feuerwerksschuppen, `State_0/1` heil und gesprengt |
| `Place_Bridge` | 24 x 10 x 16 | Zero Bridge, Stahlbogen nur im Norden, weiße Linie, zwei Grenzhäuschen |
| `Place_BorderHouse` | 12 x 7 x 10 | Ausgang, Schlagbaum, `Light_Green`, `Light_Red` |
| `Place_Cafe`, `Place_DutyFree`, `Place_GuestHouse` | je rund 14 x 8 x 12 | begehbare Erdgeschosse, `Roof` ausblendbar, drei klar verschiedene Baukörper, hell und freundlich |
| `Place_Chapel` | 10 x 13 x 14 | kleine weiße Kapelle, begehbar |
| `Place_Plaza` | 44 x 0.1 x 44 | runder Festplatz als Pflasterrosette, ganz eben |
| `Place_Bandstand` | 10 x 6 x 8 | leere Bühne mit Willkommensbanner, steht außerhalb der Arena |
| `Place_Pier`, `Place_Raft`, `Place_BoatHouse`, `Place_RiverBoat` | passend | Floß mit Seil und Rollen, Boot für den Rufausgang |
| `Place_Kennels` | 14 x 3 x 7 | Zwinger, offen, ein Napf mit Namen |
| `Place_CableMast` | 2 x 6 x 2 | Anfang und Ende des Fluchtseils |

**P3.** `Car_Hatch`, `Car_Estate`, `Car_Pickup`, `Car_Oldtimer`, `Car_Van`, `Car_Micro`, `Car_Taxi`, `Car_Police` (je rund 4,5 m, 900 bis 1500 Dreiecke, Farbe über das Material `car_*`, je **zwei Fassungen `_A/_B`** mit anderem Dachgepäck und Leben), `Car_Flat` (zerdrückt), `Car_Camper`, `Car_BakeryTruck`, `Car_Truck` (Plane), `Car_SchoolBus` (begehbar, innen Klassenzimmer), `Car_RamTruck` (steckt im Breach), `Tank_Border` (7 x 3 x 3.6, höchstens 3,3 hoch, passt durchs Tor, `Anim_Turret`, `Anim_Hatch`, Ketten), `Tank_Wreck` (überwuchert, Vögel im Rohr), `Balloon_Patchwork` (9 x 14 x 9, `Anim_Basket`), `Camp_Tent_A..D`, `Camp_Kitchen`, `Camp_Barber`, `Camp_TicketBooth` (Nummernausgabe, Anzeige „NOW SERVING 0“), `Camp_Goal`, `Camp_Washing`, `Camp_Library`, `Camp_FireBarrel`, `Imp_Carousel` (8 m, `Anim_Ring`), `Imp_PianoStack`, `Imp_Sailboat`, `Imp_Screen` (Kinoleinwand mit Sesselreihen), `Imp_Bear`, `Imp_BikeHeap`, `Imp_Statue`, `Imp_Instruments`, `Imp_GardenGnomes`, `Imp_ToyPile`.

**P4.** Streifen: `Strip_Poppies_A/B/C` (Felder 4 x 0.7 x 4, je höchstens 500 Dreiecke), `Strip_Grass_A/B`, `Strip_Hedgehog`, `Strip_Teeth`, `Strip_Wire_4`, `Strip_Crater`, `Strip_Mine` (`Light_Blink`), `Strip_MineSign`, `Strip_PatrolPath_8`, `Strip_Scarecrow` (Uniform). Kontrolle: `Post_Barrier` (`Anim_Arm`), `Post_Booth`, `Post_Pit`, `Post_Sandbags_A/B`, `Post_Cones`, `Post_Signs_A/B/C`, `Post_Lamp`, `Post_Loudspeaker`, `Post_FlagRow`, `Post_Barricade`, `Post_Fence_4`. Koffer: `Bag_A..E` (`State_0/1` zu und aufgeplatzt), `Bag_Cart`, `Desk_Visa` (`Anim_Stamp`). Andere Seite: `Far_Cherry_A/B`, `Far_Table`, `Far_Lampions_6`, `Far_Planter`, `Far_Bench`, `Far_Fountain`, `Far_Signpost`, `Far_Hedge_4`, `Far_WelcomeArch`, `Far_BikeStand`. Räume (Möbelgruppen bis 6 x 2.2 x 5, ohne Wände, freie Gasse 1,4 m): `Room_Bunks`, `Room_Mess`, `Room_Washroom`, `Room_GunRacks`, `Room_Office`, `Room_Archive`, `Room_Cell_A/B`, `Room_Radio`, `Room_Switchboard`, `Room_ScreenDesk`, `Room_Interview`, `Room_GuestBeds`, `Room_CafeCounter`, `Room_DutyFreeShelves`, `Room_EyeControl`.

### Schnittstellen im Code

- **T1 liefert** `BorderAlarm.Current` mit `bool Ringing`, `event Action<bool> Changed`, `void Raise(Vector3 at)`, `void Silence(float seconds)` (Scheinwerfer, Alarm und Geschütze aus); `BorderGate.Current` mit `bool Shut`, `void ForceOpen(float seconds)`, `void Ram()`; `LuggageBelt.Current` mit `void Overdrive(float seconds)` und `Vector3 PointAt(float t)`; `BorderMines.TriggerAround(Vector3 at, float radius)`; `VisaDesk.Granted` (statisch, je Raid) mit `event Action GrantedChanged`; `BorderPaths.Travelling`.
- **T2 liefert** `CheckpointDirector` (wie `QuarryDirector` und `OldTownDirector`: `Current`, `Force`, `IsRunning`, `PlaceOf`, `Changed`), `CheckpointContent` (Prefab-Liste in `Resources/Checkpoint`, befüllt durch `CheckpointContentBuilder` von M1), `ExitRule.Visa` für `border_house`. Nutzt die Schnittstellen von T1.
- **B liefert** Prefab `Enemy_Paulingo`, `Enemy_Matchstick`, Leiche `Container_CorpsePaulingo` und stellt Hydranten und Fluchtwagen zur Laufzeit selbst auf (eigene Modelle). M1 trägt ihn in `MapBosses` und `RaidMaps` ein und hält Arena, Hydranten und `GetawayLane` frei.
- **Q** legt in `QuestRaidDirector` die Haken `VisaStampedNow`, `BeltRiddenNow`, `AlarmRaisedNow`, `ZeroLineCrossedNow`, `WallGunKillNow` an; **T1** setzt sie.
- **M1 stellt** Festes unter seinem Dateinamen auf. Scheinwerfer, Geschütze, Tor, Minen, Band, Floß, Seil, Schreibtische und alle Ereignisse stellen T1 und T2 zur Laufzeit auf, Orte aus `CheckpointPlan` oder `CheckpointLayout`. **M1 legt die Listen in `CheckpointLayout` als Erstes an** (`Exits`, `PlayerStarts`, `EventSpots`, `TankCourse`, `BalloonCourse`, `BeltCourse`, `Lockers`, `VaultSpot`, `Snipers`, `CrushableCars`, `SafePaths`), damit M2, T1 und T2 dagegen übersetzen können.
