# Tungelheim Suburbs, Meilenstein 3: Innenräume und Cutaway, Design

Stand 20.12.2026. Von Orhan freigegeben: Dach weg und vordere Wände halb durchsichtig, solange der Spieler im Haus ist; Möbel in allen Häusern; Innenleben der Landmarks; Wasserturm. Baut auf Meilenstein 2 (`2026-12-20-suburbs-village-design.md`) und dem Performance-Durchgang auf.

## Ziel

Häuser fühlen sich bewohnt an und sind als Räume spielbar: Man sieht hinein, sobald man drin ist, Möbel geben Deckung, die großen Gebäude haben ein erkennbares Innenleben.

## Entscheidungen

- **Cutaway-Look:** Dach ganz ausgeblendet, die zwei zur Kamera zeigenden Wandseiten als Geist (Opazität wie der `OcclusionFader`, rund 20 %). Die anderen zwei Wände bleiben voll.
- **Umsetzung über den vorhandenen Fader:** `OcclusionFader.Hold(object owner, IEnumerable<Renderer>)` und `Release(object owner)`. Gehaltene Renderer gelten als verdeckend, solange sie gehalten werden. Geist-Material, Dach-ganz-aus und weiches Ein- und Ausblenden kommen von dort.
- **Drinnen-Erkennung:** Punkt im gedrehten Grundriss (kein Trigger, kein Rigidbody), einmal pro Frame für alle Gebäude, reine Logik in `CutawayMath`.
- **Nahe Seiten:** eine Wandseite ist nah, wenn ihre Außennormale zur Kamera zeigt (Skalarprodukt mit der Richtung zur Kamera auf der Ebene > 0). Bei der isometrischen Kamera sind das immer zwei.
- **Innenraum** (Gruppe `Inside`) bleibt immer sichtbar, er kostet nach dem Performance-Durchgang einen Draw Call pro Haus.
- **Möbel stehen an den Wänden.** Die Mitte (Kiste) und der Weg von der Tür bleiben frei. Große Möbel (Schrank, Regal, Sofa, Tresen, Kirchenbank, Supermarktregal) bekommen `COL_` und geben Deckung; Kleinkram nicht.
- **Wasserturm** als massives Wahrzeichen im Nordwesten (Grundriss 6 x 6 m, etwa 14 m hoch). Kein Kran.
- Keine neuen Sounds, keine Obergeschosse.

## Inhalt

| Gebäude | Innen |
|---|---|
| Einfamilienhaus | Bett, Schrank, Tisch mit zwei Stühlen, Küchenzeile, Teppich |
| Doppelhaus | je Hälfte Sofa und Regal, eine Küchenzeile, ein Tisch |
| Bungalow | Sofa, Fernseher, Esstisch, Teppich |
| Supermarkt | vier Regalreihen mit 2 m Gängen, Kassen, umgekippte Einkaufswagen |
| Schule | Bankreihen, Tafel, Lehrerpult |
| Turnhalle | Matten, Kasten, Bank |
| Tankstelle | Shop-Regale, Tresen |
| Kneipe | Tresen, Tische, Fässer |
| Kirche | Kirchenbänke (mit Kollision), Altar |
| Bäckerei | Tresen, Regal |
| Villen | Sofa, Kamin, Bett; Boss-Villa zusätzlich Tresor und Möbel-Barrikaden |
| Scheune | Heuballen (mit Kollision) |

## Bausteine

- `Scripts/Raid/Maps/CutawayMath.cs`: `Inside(center, yaw, size, point, margin)`, `NearSides(yaw, toCamera)` → Menge aus Front/Back/Left/Right.
- `Scripts/Raid/Maps/BuildingCutaway.cs`: Komponente pro Gebäude mit Mitte, Drehung, Größe und den Renderern Dach und vier Seiten; prüft jeden Frame, ob der Spieler drin ist, und hält bzw. gibt die Renderer beim Fader.
- `OcclusionFader`: `Hold`/`Release`, gehaltene Gruppen werden wie blockierende behandelt.
- `tools/blender/make_suburbs_kit.py`: Möbel in `house()` und den Landmark-Funktionen, `WaterTower`.
- `SuburbsLayout`: Gebäude `water_tower` (BuildingKind `WaterTower`, nicht betretbar). `SuburbsKit` kennt das Modell.
- `SuburbsBuilder`: setzt `BuildingCutaway` an jedes betretbare Gebäude nach dem Verschmelzen.

## Tests (EditMode)

- `CutawayMath`: drinnen und draußen bei gedrehtem Grundriss, Rand mit Toleranz; nahe Seiten für Kamera von -x/-z bei Drehung 0, 90, 180 und 45 Grad (immer zwei Seiten, die richtigen).
- Szene: jedes betretbare Gebäude hat einen `BuildingCutaway` mit Dach und vier Seiten.
- Erreichbarkeit, Laufzeiten, Layout- und Dressing-Tests bleiben grün (Möbel versperren keine Tür, keine Kiste).
- Sicht: Play-Mode-Screenshots in einem Haus, im Supermarkt, in der Boss-Villa; Draw Calls an den fünf Messstellen bleiben unter etwa 160.

## Nicht in diesem Umfang

Loot-Stufen, Trupps, Block Captain, Balance (Meilenstein 4). Obergeschosse, zerstörbare Möbel, Türen zum Öffnen.
