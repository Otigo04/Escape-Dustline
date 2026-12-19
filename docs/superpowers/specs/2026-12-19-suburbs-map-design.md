# Tungelheim Suburbs: Map 2, Design

Stand 19.12.2026. Von Orhan freigegeben: Größe, Zonen, Extraktionen, Boss, Interieur-Prinzip. Pipeline (Abschnitt 2) ergibt sich daraus.

## Ziel

Zweite Raid-Map, mittlere Schwierigkeit (GDD: 5 bis 6 Min., 6 Zonen, 6 bis 8 Gegnertrupps, Loot Uncommon bis Epic). Großflächig, abwechslungsreich, begehbare Häuser, handytauglich.

## Entscheidungen

- **Größe:** etwa 110 x 110 m (Valeria: 40 x 40 m). Start unten links (-x/-z), weil die Kamera von dort schaut.
- **Interieurs:** ein Stockwerk, **Cutaway**: betritt der Spieler ein Haus, blenden Dach und die zur Kamera zeigenden Wände aus. Kein Obergeschoss.
- **Gelände flach** (CharacterController, keine Höhenunterschiede). Relief kommt von Böschungen, Bahndamm, Teich und Hecken als Kollisionsblocker.
- **Bauweise:** modularer Baukasten aus Blender plus Layout-Tabelle in C#. Ein Editor-Builder platziert, verschmilzt pro Chunk und bäckt das NavMesh. Kein Einzelmodell der ganzen Map.
- Neue Szene `Raid_Suburbs.unity`. Valeria (`Raid.unity`) bleibt unverändert und bleibt das Tutorial.

## Inhalt

| Zone | Inhalt | Gegner / Loot |
|---|---|---|
| 1 Ortseingang (Start) | Bushaltestelle, Tankstelle mit Shop, Autowracks, Straßensperre | Scavenger, wenig Loot |
| 2 Linden Allee | Hauptstraße, 8 begehbare Einfamilienhäuser (3 Varianten), Gärten, Zäune, Hecken, Autos | kleine Raider-Trupps, Haushalts-Loot |
| 3 Stadtpark | Teich, Spielplatz, Pavillon, Baumgruppen, offenes Schussfeld | wenig Deckung, Fernkampf-Gefahr |
| 4 Supermarkt | Parkplatz, großer Innenraum mit Regalreihen, Lager | gute Crates, mittlere Trupps |
| 5 Grundschule | L-Bau, Klassenzimmer, Turnhalle, Schulhof | hoher Loot, starke Trupps |
| 6 Sunset Heights | abgesperrte Sackgasse mit Villen, Barrikaden, Pool | **Block Captain** (Boss, mind. Loot-Stufe 4), Epic-Loot |

Füllstücke für Vielfalt: Hinterhof-Gassen mit Garagen, Baustelle mit Kran, Wasserturm, zerstörte Brücke am Rand, Bahndamm.

**Extraktionen (3), immer mit Fackel:** Bushalle (nah am Start), Abwasserkanal (Ost), Bahnübergang (Nord, hinter dem Boss).

## Gegner und Wegfindung

`RangedEnemy` bewegt sich über `CharacterController` und kennt keine Wege. Neu: `EnemyNavigator` (Hilfsklasse), berechnet alle 0,4 s per `NavMesh.CalculatePath` den Weg zum Ziel und gibt die Richtung zur nächsten Ecke zurück. `RangedEnemy` benutzt sie beim Verfolgen und beim Rückweg zum Posten, wenn ein NavMesh vorhanden ist. Ohne NavMesh (Valeria) bleibt das Verhalten wie heute. Kein `NavMeshAgent`, damit er nicht mit dem `CharacterController` kollidiert.

Trupps als Daten (`SquadSpawn`: Zone, Posten, Typen und Anzahl, Wache oder Patrouille). Der Builder legt sie als Szenenobjekte an. Neuer Boss `Block Captain` (`EnemyDefinition`, abgeleitet vom Scrap Warlord) mit Leibwache.

## Pipeline (Abschnitt 2)

**Blender** (`tools/blender/`, Stil wie `lp.py` und `style.py`: flache Farben, Material pro Farbe, keine Texturen):
- `make_suburbs_kit.py`: Hausschalen in 3 Varianten mit getrennten Gruppen `Walls`, `NearWalls` (zur Kamera), `Roof`, `Interior`, dazu `COL_`-Boxen. Möbel (Betten, Tische, Schränke, Regale, Spinde).
- `make_suburbs_props.py`: Autos, Zäune, Hecken, Bäume, Straßenstücke, Laternen, Briefkästen, Spielplatz, Bushaltestelle.
- `make_suburbs_landmarks.py`: Supermarkt, Schule, Tankstelle, Boss-Villa, Wasserturm, Kran, Garagen.
- Export nach `Assets/_Project/Art/Models/Suburbs/*.fbx`. Maße, Achsen und Ursprung wie `lp.py` (Unity x = -Blender x, z = -Blender y).

**Unity:**
- `Scripts/Raid/Maps/SuburbsLayout.cs`: reine Daten (Gebäude, Props, Straßen, Container, Trupps, Extraktionen, Spawn). Ohne Editor-Abhängigkeit, damit testbar.
- `Editor/SuburbsBuilder.cs` (Menü `Dustline > Build Suburbs`, wiederholbar): platziert aus dem Layout, setzt `COL_` zu Collidern, verschmilzt statische Teile pro 16-m-Chunk und Material, legt Container, Trupps, Extraktionen und Spieler-Start an, bäckt das NavMesh (`com.unity.ai.navigation`, ist installiert).
- `BuildingCutaway` (Laufzeit): Trigger pro Haus, blendet `Roof` und `NearWalls` aus und schaltet die Renderer von `Interior` nur an, solange der Spieler drin ist. Eigenes Bauteil, weil `OcclusionFader` Blocker über 14 m Breite ignoriert (Schule, Supermarkt).
- `RaidMaps.cs`: Eintrag `suburbs` bekommt `Scene = "Raid_Suburbs"`, Beschreibung ohne "Not on the map yet". `SceneNames` und Build Settings bekommen die Szene.

## Handy-Budget

- unter etwa 150 Draw Calls und 200k sichtbaren Dreiecken auf dem Weg durch die Map
- gemeinsame Material-Palette (Material pro Farbe, keine Texturen), statisches Batching pro Chunk
- Chunk-Culling per Entfernung, Gegner nur im Bild aktiv (wie in Valeria), Innenmöbel nur gerendert, wenn der Spieler im Haus ist
- einfache Schatten (ein Licht), Wald am Rand als verschmolzene Kronen wie in Valeria
- Messung im Editor (Stats, Frame Debugger). **Echtes Gerät steht aus** (Android-Umstellung ist noch nicht gemacht), Zahlen sind Richtwerte.

## Reihenfolge (jeder Schritt spielbar)

1. **Greybox:** Layout-Daten, Builder mit Boxen als Platzhalter, NavMesh, `EnemyNavigator`, Spawn, Extraktionen, Szene in der Auswahl. Prüft Größe, Wege und Tempo, bevor Kunst kommt.
2. **Baukasten in Blender:** Hausschalen und Props, eingebaut gegen die Boxen.
3. **Interieurs und Landmarks:** Cutaway, Möbel, Supermarkt, Schule, Boss-Villa.
4. **Inhalt:** Container und Loot-Stufen pro Zone, Trupps, Block Captain, Balance.
5. **Performance-Durchgang** und Doku-Update (`next-session.md`).

## Tests (EditMode)

- Layout: keine überlappenden Gebäude, alle Posten, Container und Extraktionen liegen auf dem NavMesh, jede Extraktion ist vom Start aus per Pfad erreichbar.
- Zahlen: Trupp- und Containeranzahl je Zone im GDD-Rahmen.
- `EnemyNavigator`: Weg um ein Hindernis, kein Pfad ergibt Richtung zum Ziel (Rückfall).
- `RaidMaps`: `suburbs` ist verfügbar und seine Szene steht in den Build Settings.
- Sicht: Play-Mode-Screenshots von Start, Allee, Supermarkt innen, Schule, Boss-Gasse und je einer Extraktion.

## Nicht in diesem Umfang

Obergeschosse, Zerstörbares, Tag-Nacht-Wechsel, neue Soundeffekte (Wunsch von Orhan), Visiere, Android-Build.

## Risiken

- Gegner-KI mit Wegfindung in Innenräumen kann hängen bleiben: früh mit Greybox testen.
- Größe der Map gegen Raid-Dauer: Greybox liefert die ersten echten Laufzeiten.
- Handy-Performance ist nur geschätzt, bis ein Gerätetest da ist.
