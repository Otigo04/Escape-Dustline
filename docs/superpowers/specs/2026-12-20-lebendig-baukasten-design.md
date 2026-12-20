# Lebendig-Baukasten: Design

Stand 20.12.2026. Von Orhan freigegeben: vier Schichten, gemeinsamer Baukasten für alle Maps (Valeria Village, Tungelheim Suburbs, Tungelheim Industrial Zone). Die Tungelheim Industrial Zone hat ein eigenes Spec (`2026-12-20-industrial-zone-design.md`).

## Ziel

Die Maps sollen sich lebendig anfühlen. Heute stehen Gegner still, bis der Spieler in `DetectionRange` kommt (`RangedEnemy`), und es gibt in Raids keine Umgebungsbewegung, keine Events und keine erzählenden Szenen. Der Baukasten liefert vier Schichten, die jede Map über ihre Layout-Daten (`…Layout.cs`) nutzt. Valeria Village und Tungelheim Suburbs bekommen sie nachträglich, die Tungelheim Industrial Zone von Anfang an.

## Entscheidungen

- Ansatz B: gemeinsamer, datengetriebener Baukasten statt eigener Skripte pro Map.
- Vier Schichten, einzeln baubar und spielbar (siehe unten).
- Kein `NavMeshAgent` (Konflikt mit `CharacterController`), Wege über den vorhandenen `EnemyNavigator`.
- Keine neuen Soundeffekte (Wunsch von Orhan). Nur sichtbare Signale: Rauch, Licht, Bewegung.
- Alles Lebendige hängt an Chunks und läuft nur im Kamera-Radius.
- Kurz-IDs in `RaidMaps` (`valeria`, `suburbs`, `industrial`) bleiben. In Texten stehen die vollen Namen.

## Schicht 1: Gegnerleben

Neue Zustände in `RangedEnemy`:

| Zustand | Verhalten |
|---|---|
| Idle-Routine | am Posten: am Feuer sitzen, rauchen, umsehen, Wache stehen (Routine kommt aus dem Layout) |
| Patrol | läuft Wegpunkte ab (über `EnemyNavigator`), wartet an Punkten |
| Alerted | hat Lärm gehört oder den Spieler gesehen, läuft zur Quelle |
| Search | am letzten bekannten Ort, schaut sich um, gibt nach einer Zeit auf |
| Return | geht zurück zum Posten, danach wieder Idle oder Patrol |

Der bisherige Zustand "engaged" bleibt der Kampfzustand und ersetzt nichts, er wird um die Zustände davor und danach ergänzt.

**`SquadBrain`** pro Trupp: Schüsse und Granaten sind Lärm. Trupp-Mitglieder und Nachbartrupps im Radius hören ihn und ziehen zum Ort. Lärm wird nur alle 0,25 s geprüft. Ein Trupp, der den Spieler verliert, sucht gemeinsam und kehrt gemeinsam zurück.

**Layout-Daten:** `SquadSpawn` bekommt `Routine` (Enum) und `Waypoints` (Liste von Punkten). Der Builder legt sie als Szenenobjekte an.

## Schicht 2: Umwelt

Billige Bausteine ohne eigene Shader, alle mit Distanz-Culling:

- `AmbientSway`: Transform-Pendeln für Äste, Schilder, Ketten, Wäsche.
- `LightFlicker`: lässt die Intensität von Lampen und Feuerlicht flackern. Ob ein Licht an ist (Laternen, Feuertonnen nachts), entscheidet nicht dieser Baustein, das kommt aus Tag-Nacht Teil 2.
- Partikel: Rauch, Dampf, Funken, Staub (vorhandene Rauch-Prefabs wiederverwenden).
- Kleintiere (Vögel, Ratten) mit Fluchtverhalten, wenn der Spieler nah kommt.

## Schicht 3: Map reagiert (`RaidDirector`)

Event-Tabelle pro Map, seed-basierter Zufall, pro Raid ein Seed.

- **Airdrop:** Fackel plus umkämpfte Kiste. Zieht Trupps an.
- **Alarm:** eine Sirene (nur sichtbar, Licht und Rauch) zieht Trupps zu einem Ort.
- **Konvoi:** ein Fahrzeug fährt eine Route ab, Gegner begleiten es.
- **Wetterumschwung:** Staubsturm über URP-Nebel (Sicht sinkt). Schreibt nur in die Nebel-Einstellungen, nie in Sonne, Ambient oder "Scene Look Volume" (die gehören `DayNightCycle`).

**Tageszeit ist nicht Teil dieses Specs.** Uhr, Sonne/Mond, Ambient und Nachtlook kommen aus dem Tag-Nacht-Zyklus (`2026-12-20-day-night-cycle-design.md`, Teile 1 bis 3: Zyklus und Optik, Licht, Nacht-Balance). Der Baukasten wartet nicht darauf und überschreibt nichts davon. Events laufen in echten Sekunden, nicht in Spielstunden (1 Min real = 30 Min Spiel). Ein Haken `TimeOfDay.IsNight` für nachtabhängige Events oder Routinen ist erst nach Tag-Nacht Teil 3 sinnvoll.

Regeln: kein Event in den ersten 30 s, nie näher als 25 m am Spieler, höchstens ein Event gleichzeitig.

## Schicht 4: Geschichten (`Vignette`)

Mini-Szenen als Daten im Layout: Camp, Hinterhalt, Barrikade, Leiche mit Notiz. Jede hat Props, Loot und eine Blickführung (Licht, Rauch, Farbe). Ziel: etwa 6 bis 8 pro Map für Valeria Village und Tungelheim Suburbs.

## Reihenfolge (jeder Schritt spielbar)

1. Gegnerleben in Tungelheim Suburbs (NavMesh und Greybox stehen schon).
2. Umwelt-Bausteine, zuerst Tungelheim Suburbs, dann Valeria Village.
3. Geschichten für Valeria Village und Tungelheim Suburbs.
4. `RaidDirector`: zuerst Airdrop und Alarm, danach Wetter. Das Wetter erst, wenn Tag-Nacht Teil 1 steht, damit klar ist, welche Render-Einstellungen wem gehören.
5. Tungelheim Industrial Zone (eigenes Spec).

## Handy-Budget (Richtwerte, Gerätetest steht aus)

- Etwa 40 aktive Gegner gleichzeitig als Obergrenze.
- `SquadBrain` prüft Lärm alle 0,25 s, Pfade alle 0,4 s.
- Bewegung und Partikel nur im Kamera-Radius, sonst aus.
- Keine Echtzeit-Schatten für Ambient-Props, keine neuen Texturen.

## Tests (EditMode)

- `SquadBrain`: Lärm im Radius alarmiert, außerhalb nicht. Nach der Suche kehrt der Trupp zum Posten zurück.
- Wegpunkte im Layout liegen auf dem NavMesh und sind verbunden.
- `RaidDirector`: gleicher Seed, gleiche Events. Kein Event vor 30 s, keins näher als 25 m am Spieler.
- Sicht: Play-Mode-Screenshots. Spielgefühl beurteilt Orhan.

## Nicht in diesem Umfang

Neue Soundeffekte, Obergeschosse, Zerstörbares, weitere Maps. Tag-Nacht-Wechsel, Taschenlampe, Laternen nachts und Nacht-Balance (eigener Spec, eigene Teile).

## Risiken

- Alarm und Suche können in Innenräumen hängen bleiben: zuerst in den Suburbs testen.
- Zu viele aktive Trupps: Balance und Handy-Last hängen zusammen.
- Zufalls-Events können einen Raid unfair machen: Seed, Mindestabstand, Sperrzeit am Anfang.
- Wetter und Tag-Nacht schreiben beide in die Render-Einstellungen. Aufteilung: Wetter nur Nebel, Tag-Nacht Licht, Ambient und Volume. Vor dem Bau des Wetters mit Tag-Nacht Teil 1 abgleichen, sonst überschreiben sie sich jeden Frame.
- Mit Nacht kommen mehr Lichtquellen (Teil 2 des Tag-Nacht-Specs). Handy-Budget für Lichter und Partikel gemeinsam prüfen, nicht getrennt.
- **Abstimmung:** Schicht 1 ändert `RangedEnemy.cs` und `SuburbsLayout.cs`. Start erst, wenn die Arbeit an den Suburbs abgeschlossen ist und Orhan freigibt.
