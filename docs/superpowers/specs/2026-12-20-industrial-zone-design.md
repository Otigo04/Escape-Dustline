# Tungelheim Industrial Zone: Map 3, Design

Stand 20.12.2026. Von Orhan freigegeben: Größe (größer als geplant), Zonen-Skizze, Reihenfolge. Das Eigenleben der Map kommt aus dem Lebendig-Baukasten (`2026-12-20-lebendig-baukasten-design.md`).

## Ziel

Dritte und schwerste Raid-Map (GDD: 8 Zonen, 9 bis 12 Gegnertrupps, 7 bis 8 Min., Loot Rare bis Legendary, Boss The Foreman). Groß, lebendig, handytauglich.

## Entscheidungen

- **Größe:** etwa 220 x 220 m (Valeria Village 40 x 40, Tungelheim Suburbs 160 x 160 laut Milestone 2 der Suburbs), mittig um (0, 0). Start unten links (-x/-z), weil die Kamera von dort schaut.
- **Gelände flach** (`CharacterController`). Relief nur über Blocker: Containerstapel, Tanks, Gleisdämme, Mauern.
- **Szene:** neue `Raid_Industrial.unity`. Die ID in `RaidMaps` bleibt `industrial`, der Name "Tungelheim Industrial Zone".
- **Bauweise:** wie bei den Suburbs: Layout-Daten in C#, Editor-Builder, Greybox zuerst, danach Blender-Baukasten.
- **NavMesh in Kacheln:** ein einziger Bake wäre bei 220 x 220 m zu groß. Kacheln pro Chunk, Chunks werden entfernungsabhängig geladen.
- Keine neuen Soundeffekte.

## Zonen (Skizze, Zahlen bewegen sich nach dem Ablaufen der Greybox)

| Zone | Inhalt | Gegner / Loot |
|---|---|---|
| 1 Werktor (Start) | Pförtnerhaus, Schranke, Autowracks, Zaun | Scavenger, wenig Loot |
| 2 Lagerhallen | Hallenreihen, Containerstapel, Stapler | Raider-Trupps, Material |
| 3 Rail Yard | Gleise, Waggons als Deckung, Stellwerk | Fernkampf-Gefahr, Zug-Event |
| 4 Kraftwerk | Kühltürme, Schaltanlage, Rohre | starke Trupps, Elektronik |
| 5 Raffinerie | Tanks, Rohrbrücken, Pumphaus | Hitze- und Giftgefahr, gute Crates |
| 6 Fabrikhalle | große Innenhalle, Förderbänder, Pressen | dichte Trupps, hoher Loot |
| 7 Schrottplatz | Kran, Schrottberge, Presse | Zwischenboss-Platz möglich |
| 8 Schmelze | Ofenhalle, Foreman-Büro, Stahlsteg | **The Foreman** (mind. Loot-Stufe 4), Legendary-Loot |

**Extraktionen (3 bis 4), immer mit Fackel:** Werktor-Schranke (nah am Start), Gleisende (Ost), Kühlturm-Tunnel (Nord), eine versteckte hinter der Schmelze.

## Eigenleben

- Durchfahrender Zug als Event-Gefahr (`RaidDirector`), warnt vorher mit Licht und Rauch.
- Laufende Förderbänder, schwingender Kran, Dampf, Funken, Schornsteinrauch, glühender Ofen (Licht).
- Alarm-Sirene, die Trupps zusammenzieht.
- Umweltgefahren als eigener Baustein: Hitzezone und Giftbecken (Schaden über Zeit, gut sichtbar markiert).
- Geschichten-Szenen: besetzte Werkskantine, Fluchtversuch am Tor, Foremans Notizen.

## Gegner

- Elite-Raider mit schwerer Rüstung, neue Trupp-Mischungen.
- **The Foreman:** Boss abgeleitet vom Scrap Warlord, eigene Phasen (ruft Verstärkung, nutzt den Ofen als Gefahrenzone). Genaue Werte entstehen im Balancing-Schritt.

## Pipeline

**Blender** (`tools/blender/`, Stil wie `lp.py`, flache Farben, Material pro Farbe): Hallen, Tanks, Kühltürme, Waggons, Kran, Förderbänder, Container, Rohre, Zäune, Fahrzeuge.
**Unity:** `IndustrialLayout.cs` (reine Daten), `Editor/IndustrialBuilder.cs` (`Dustline > Build Industrial Zone`, wiederholbar), NavMesh-Kacheln, `RaidMaps`-Eintrag mit `Scene = "Raid_Industrial"`, `SceneNames` und Build Settings.

## Reihenfolge (jeder Schritt spielbar)

1. Greybox: Layout-Daten, Builder mit Boxen, NavMesh-Kacheln, Spawn, Extraktionen, Szene in der Auswahl. Prüft Größe, Wegzeit und Tempo.
2. Baukasten in Blender, eingebaut gegen die Boxen.
3. Eigenleben aus dem Lebendig-Baukasten, Zug-Event, Umweltgefahren.
4. Inhalt: Container, Loot-Stufen, Trupps, The Foreman, Balance.
5. Performance-Durchgang, Doku-Update.

## Handy-Budget (Richtwerte)

- Unter etwa 200 Draw Calls und 300k sichtbare Dreiecke auf dem Weg durch die Map (größere Map als Tungelheim Suburbs, deshalb etwas höher, aber strenger gecullt).
- Statisches Batching pro Chunk, Entfernungs-Culling, Gegner nur im Bild aktiv.
- Echtes Gerät steht aus (Android-Umstellung fehlt).

## Tests (EditMode)

- Layout: keine überlappenden Gebäude, alle Posten, Container und Extraktionen auf dem NavMesh und vom Start erreichbar.
- Zahlen: Trupp- und Containeranzahl im GDD-Rahmen (9 bis 12 Trupps, 8 Zonen).
- `RaidMaps`: `industrial` verfügbar, Szene in den Build Settings.
- Wegzeit: Start bis zur entferntesten Extraktion als Zahl im Test festgehalten (Ziel etwa 110 s zu Fuß, geschätzt, nach der Greybox anpassen).
- Sicht: Play-Mode-Screenshots von Start, Rail Yard, Fabrikhalle, Schmelze und je einer Extraktion.

## Nicht in diesem Umfang

Obergeschosse, Zerstörbares, neue Soundeffekte, Android-Build, weitere Maps.

## Tag und Nacht

Der Tag-Nacht-Zyklus (`2026-12-20-day-night-cycle-design.md`) nennt als Geltungsbereich Valeria Village und Tungelheim Suburbs. Er legt sich aber selbst in jeder Szene an, in der ein `RaidManager` existiert, und `Raid_Industrial.unity` ist eine Kopie von `Raid.unity` und hat damit die "Directional Light" und einen `RaidManager`. Das "Scene Look Volume" steht nicht in der Szene, `SceneLook` legt es zur Laufzeit an. Die Tungelheim Industrial Zone bekommt den Zyklus also ohne eigene Arbeit mit, solange der Builder die Sonne und den `RaidManager` nicht löscht. Das wird beim Ablaufen der Greybox bei vier Uhrzeiten geprüft.

Ein Raid dauert hier 7 bis 8 Minuten, das sind bei 1 Min real = 30 Min Spiel etwa 3,5 bis 4 Spielstunden. Wer "Night" (22:00) wählt, bleibt also die ganze Zeit in der Nacht, wer "Day" (13:00) kommt höchstens in den frühen Abend. Licht aus Hallen, Ofen und Sirene (Eigenleben) ist erst mit Tag-Nacht Teil 2 sinnvoll sichtbar.

## Risiken

- 220 x 220 m: NavMesh-Größe und Laufzeit, früh mit der Greybox messen.
- Wege und Raid-Dauer: 7 bis 8 Min. kann bei dieser Größe zu lang oder zu leer werden, Greybox liefert die ersten Laufzeiten.
- Hitze- und Giftzonen müssen für Handy-Spieler klar lesbar sein.
- Handy-Performance ist nur geschätzt, bis ein Gerätetest da ist.
