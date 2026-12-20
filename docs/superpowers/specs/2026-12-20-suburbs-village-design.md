# Tungelheim Suburbs, Meilenstein 2: Dorf und Baukasten, Design

Stand 20.12.2026. Von Orhan freigegeben: 160 x 160 m, Dorfgefühl statt Raster, Dorfplatz in der Mitte, Lebendigkeit ohne neue Sounds, modularer Baukasten. Baut auf `2026-12-19-suburbs-map-design.md` (Meilenstein 1, Greybox) auf und ersetzt dessen Layout.

## Ziel

Die Greybox wird zu einem Ort, der sich wie ein echtes, verlassenes Dorf anfühlt: weitläufig, unregelmäßig, voller Spuren der Leute, die hier gewohnt haben, und mit Bewegung im Bild. Spielbar wie bisher (Ausgänge, Trupps, Container, NavMesh), aber mit echten Modellen statt Boxen.

## Entscheidungen

- **Größe:** 160 x 160 m, Mitte (0, 0), x und z von -80 bis +80. Start in der Ecke -x/-z (Kamera schaut von dort).
- **Dorf statt Raster:** Straßen als leicht gekrümmte Linienzüge, nicht parallel. Häuser stehen auf **Grundstücken** (Plot) mit Garten, Zaun oder Hecke und sind zur Straße gedreht (beliebiger Winkel), nicht im Raster.
- **Zentrum:** Dorfplatz mit Kirche, Brunnen, Kneipe und Bäckerei. Teil von Zone 2, die Hauptstraße läuft vom Platz aus.
- **Bauweise:** modularer Baukasten (Blender, je Teil ein FBX) plus Layout-Daten in C#. Der Builder platziert, verschmilzt Kleinkram pro 16-m-Chunk und Material, bäckt das NavMesh. Häuser bleiben einzelne Objekte (Meilenstein 3 braucht sie für den Cutaway).
- **Straßen und Boden** werden im Unity-Builder als flache Meshes aus den Linienzügen erzeugt (Asphalt, Bürgersteig, Feldweg), nicht in Blender. Gelände bleibt flach (CharacterController).
- **Keine neuen Sounds** (Wunsch von Orhan). Lebendigkeit nur über Bild und Bewegung.
- Valeria (`Raid.unity`) bleibt unverändert.

## Layout (grob, Zahlen legt der Plan fest)

| Bereich | Lage (x, z) | Inhalt |
|---|---|---|
| 1 Ortseingang (Start) | Südwest, um (-60, -60) | Tankstelle mit Shop, Bushaltestelle, Straßensperre, Autowracks |
| 2 Altdorf / Linden Allee | Mitte, Dorfplatz um (0, -5) | Platz mit Kirche, Brunnen, Kneipe, Bäckerei; Hauptstraße mit 10 bis 12 Häusern auf Grundstücken |
| 3 Stadtpark | West, um (-50, 15) | Teich, Spielplatz, Pavillon, Baumgruppen |
| 4 Supermarkt | Mitte-Nord, um (25, 30) | Markt mit Parkplatz und Autos |
| 5 Grundschule | Ost, um (60, 15) | L-Bau, Turnhalle, Schulhof |
| 6 Sunset Heights | Nord, hinter dem Zaun bei z ≈ 55 | Villen, Barrikaden, Pool, Boss; nur durch das Tor erreichbar |
| Füllflächen | Südost, Süd, Nordrand, Außenrand | Schrebergärten, Feld mit Scheune, Bahndamm, Waldrand |

**Ausgänge (3, immer mit Fackel):** Bus Hall (Süden, nicht mehr direkt am Start), Drain Outlet (Osten), Rail Crossing (Nordost, hinter dem Boss-Bereich). Laufzeit vom Start (NavMesh-Pfadlänge bei 4 m/s): Bus Hall 25 bis 40 s, Drain 45 bis 70 s, Rail 55 bis 85 s.

Trupps und Container ziehen mit um (8 Trupps, mindestens 25 Container, mindestens 3 pro Zone). Inhalt und Balance bleiben Meilenstein 4.

## Bausteine

### Daten (`Scripts/Raid/Maps/`, reines C#, testbar)

- `SuburbsLayout` (erweitert): `Plot` (Grundstück als achsparalleles Rechteck, darin ein Haus mit Typ, Farbset, Drehung, Tür), `Landmark` (Kirche, Markt, Schule ...), `Road` (Linienzug, Breite, Art: Straße, Weg), `Blocker`, `Extraction`, `Squad`, `ContainerSpot`, `PlayerStart`, `Half = 80`.
- `SuburbsDressing`: erzeugt aus Plots, Straßen und einem festen Seed die Kleinkram-Liste (Zäune, Hecken, Bäume, Autos, Mülltonnen, Briefkästen, Wäscheleinen, Gartenzwerge, Spielzeug, Beete, Laternen). Deterministisch, ohne Szene, damit testbar. Regeln: nichts auf der Fahrbahn, nichts vor einer Tür, nichts im Laufweg zu Containern und Ausgängen.

### Blender (`tools/blender/`, Stil wie `lp.py`, `props.py`, `style.py`)

- `make_suburbs_kit.py`: drei Haustypen (Einfamilienhaus, Doppelhaus, Bungalow) mit je vier Farbsets (Putz, Dach, Fensterläden). Getrennte Gruppen `Walls`, `NearWalls`, `Roof`, ein Empty `Door`, ein Empty `Chimney` und `COL_`-Boxen. Landmarks in der Greybox-Größe: Kirche, Kneipe, Bäckerei, Tankstelle, Supermarkt, Schule mit Turnhalle, Villa, Scheune.
- `make_suburbs_props.py`: Autos (Kombi, Kleinwagen, Transporter, je auch als Wrack), Zaunstücke (Holz, Maschendraht), Hecke, Laub- und Nadelbaum, Laterne, Briefkasten, Mülltonne, Bank, Brunnen, Spielplatz-Teile, Wäscheleine mit Wäsche, Gartenzwerg, Fahrrad, Beet, Bushaltestelle, Straßensperre, Feuertonne, Katze, Hund, Krähe.
- Export nach `Assets/_Project/Art/Models/Suburbs/*.fbx`. Achsen und Ursprung wie bisher (Unity x = -Blender x, z = -Blender y, Ursprung Mitte der Grundfläche).

### Unity Editor

- `SuburbsBuilder` (erweitert, wiederholbar): Boden mit Gras- und Erdflächen, Straßen- und Wegmeshes, Häuser und Landmarks aus dem Kit (`COL_` werden Collider), Kleinkram aus `SuburbsDressing`, Verschmelzen pro 16-m-Chunk und Material (Meshes als Assets unter `Art/Models/Suburbs/Generated/`), Waldrand außen (gleiches Verfahren wie Valeria, `Plant Forest Around Raid Map`), dann Ausgänge, Container, Trupps und NavMesh wie in Meilenstein 1. Fehlt ein Kit-Modell, setzt er die Greybox-Box an seine Stelle und warnt, damit die Map immer spielbar bleibt.

### Laufzeit

- `SuburbsLife` (Muster wie `CampLife`): Rauch aus einigen Schornsteinen, flackernde Laternen und Feuertonnen mit Licht, wehende Wäsche, Laub und Müll treiben über die Straße, Krähen fliegen auf, wenn der Spieler näher als 6 m kommt, Katzen und Hunde laufen harmlos zwischen Punkten hin und her, Staub in der Luft. Alles nur aktiv, solange es im Bild ist. Keine Kollision, kein Einfluss auf Kampf oder NavMesh.

## Handy-Budget

Wie Meilenstein 1: Ziel unter etwa 150 Draw Calls und 200k sichtbaren Dreiecken. Gemeinsame Material-Palette, statisches Verschmelzen pro Chunk, Partikel sparsam (je Effekt kleine Anzahl), Leben nur im Bild. Gemessen wird in Meilenstein 5; in diesem Meilenstein nur eine Stichprobe im Editor (Stats-Fenster) an drei Stellen.

## Tests (EditMode)

- Layout: alles innerhalb der Map, Plots und Landmarks überlappen nicht, Häuser liegen ganz in ihrem Plot, Straßen schneiden keine Gebäude.
- Dressing: gleicher Seed ergibt gleiche Liste; kein Teil auf einer Fahrbahn, vor einer Tür oder näher als 1,5 m an Container, Ausgang oder Trupp-Posten.
- Szene: alles vom Start erreichbar (wie bisher), Laufzeiten der drei Ausgänge in den Grenzen oben, jedes Kit-Modell existiert, jeder Chunk hat höchstens ein Mesh pro Material.
- Bestehende Tests bleiben grün (Valeria, Navigator, RaidMaps).
- Sicht: Play-Mode-Screenshots von Start, Dorfplatz, Hauptstraße, Park, Supermarkt, Schule, Tor und je einem Ausgang.

## Nicht in diesem Umfang

Innenräume, Möbel, Cutaway und Innenleben der Landmarks (Meilenstein 3). Loot-Stufen, Patrouillen, Block Captain, Balance (Meilenstein 4). Performance-Durchgang (Meilenstein 5). Neue Sounds, Obergeschosse, Tag-Nacht, Android-Build.

## Risiken

- Viel Kleinkram kann die Draw Calls sprengen: Verschmelzen pro Chunk ist Pflicht, die Stichprobe zeigt früh, ob es reicht.
- Gedrehte Häuser und Zäune können Wege zuschneiden: Erreichbarkeits- und Laufzeit-Test fangen das.
- Blender-Export braucht das laufende Blender mit MCP. Fällt es aus, bleibt die Map über die Greybox-Ersatzboxen spielbar.
