# Tag-Nacht-Zyklus, Teil 1: Zyklus und Optik, Design

Stand 20.12.2026. Von Orhan freigegeben: Spieler wählt Tag oder Nacht im Raid-Auswahlfenster, die Zeit läuft im Raid weiter (Tarkov-Gefühl), Nacht im Mondlicht und gut lesbar. Gilt für Valeria und Suburbs.

## Einordnung

Orhan will einen dynamischen Tag-Nacht-Wechsel wie in Tarkov, mit Taschenlampe, Belohnung für Nacht-Raids und stärkeren Gegnern bei Nacht. Das sind drei unabhängige Teile, jeder mit eigenem Spec, Plan und Commit:

1. **Zyklus und Optik (dieses Dokument):** Uhr, Sonne/Mond, Ambient, Post-Processing, Auswahl im Raid-Fenster.
2. **Licht (später):** Taschenlampe, Laternen und Feuertonnen nachts an, Lichtkegel, Handy-Performance. Baut auf Teil 1 auf. Dann darf die Nacht dunkler werden.
3. **Nacht-Balance (später):** stärkere Gegner, besserer Loot, XP-Aufschlag. Berührt Economy und `RaidRewards`. Die Werte nennt der Spec als Annahme, Orhan bestätigt sie.

Teil 2 und 3 werden erst begonnen, wenn Teil 1 steht und abgenommen ist.

## Entscheidungen

- **Zeitmodell:** Spieler wählt "Day" oder "Night" vor dem Raid. Danach tickt die Spieluhr im Raid weiter. Keine Weltuhr im Camp.
- **Tempo:** 1 Min real = 30 Min Spiel, ein Spieltag dauert also 48 Min. Ein Raid von etwa 15 Min deckt rund 7,5 Spielstunden ab.
- **Nachtlook:** Mondlicht, kühl und blau, gut lesbar. Gegner und Beute bleiben ohne Lampe erkennbar. Dunkler wird es erst in Teil 2.
- **Ansatz:** Laufzeit-Komponente mit Keyframe-Kurve. Keine Szenenänderungen, weil die Kamera isometrisch-orthografisch ist (kein sichtbarer Himmel) und die Suburbs-Szene vom Builder oft neu gebaut wird. Skybox-Shader und doppelte Szenenvarianten wurden verworfen.

## Bausteine

Neu unter `Assets/_Project/Scripts/Raid/DayNight/`.

| Datei | Aufgabe |
|---|---|
| `TimeOfDay` | Reine Uhr, kein Unity-Bezug. Stunde 0 bis 24, `Advance(realSeconds)` mit Faktor 30, Wrap bei 24, `IsNight`. |
| `SkyKeyframes` | Tabelle der Keyframes. `Evaluate(hour)` liefert einen `SkyState` (Sonnenfarbe, Intensität, Höhe, Schattenstärke, drei Ambient-Farben, Exposure, Farbtemperatur) und interpoliert, auch über Mitternacht. Reines C#. |
| `RaidTimeChoice` | Statische Wahl `Day` / `Night` (Standard `Day`) mit den Startstunden. Gilt für die Sitzung, nicht im Spielstand. |
| `DayNightCycle` | MonoBehaviour. Startet automatisch nach dem Szenen-Load, nur in Raid-Szenen (dort, wo ein `RaidManager` existiert). Liest die Wahl, setzt die Startstunde, tickt mit `Time.deltaTime` und schreibt den `SkyState` in die Directional Light, `RenderSettings` und das "Scene Look Volume". Schreibt nur, wenn sich die Zeit merklich geändert hat. |

Geändert:

- `UI/Hub/Windows/RaidWindow.cs`: zwei Umschaltknöpfe "Day" und "Night" über "Deploy", Hinweis "Starts 13:00" / "Starts 22:00". Deploy setzt `RaidTimeChoice` und lädt wie bisher über `LoadingScreen.Load(map.Scene)`.
- `Core/CheatMode.cs`: Entwicklerfeld "Hour" (nur Editor und Development-Builds) setzt die Uhr im Play Mode, damit man jede Tageszeit prüfen kann.

Unverändert: `SceneLook.cs`, alle `.unity`-Szenen, `RaidManager`, Gegner, Loot, HUD.

## Datenfluss

1. Spieler wählt Karte und "Day" oder "Night" im `RaidWindow`.
2. "Deploy" setzt `RaidTimeChoice` und startet den Ladebildschirm.
3. Nach dem Laden legt `DayNightCycle` sich selbst an, liest die Wahl und setzt die Startstunde (Day 13:00, Night 22:00).
4. Jeden Frame läuft die Uhr weiter, `SkyKeyframes.Evaluate` liefert den Zustand, `DayNightCycle` schreibt ihn in Licht, Ambient und Volume.
5. Raid-Ende oder Pause: `Time.deltaTime` steht, die Uhr steht.

Der Tutorial-Raid (`HubController.cs`, `LoadingScreen.Load(SceneNames.Raid)`) setzt keine Wahl und ist immer Tag.

## Zusammenspiel mit `SceneLook`

`SceneLook` setzt einmal nach dem Laden feste Werte. `DayNightCycle` schreibt danach jede Update-Runde und gewinnt damit unabhängig von der Reihenfolge der Auto-Start-Methoden. Das Volume wird per Name gefunden ("Scene Look Volume"), wie es `SceneLook` selbst tut.

## Keyframes (Startwerte)

Die Werte sind Startpunkte und werden im Play Mode nach Augenmaß abgestimmt.

| Stunde | Phase | Sonne/Mond | Intensität | Höhe | Ambient | Post |
|---|---|---|---|---|---|---|
| 13:00 | Tag | (1, 0.86, 0.66), wie heute | 1,5 | 50° | heutiges Teal | heutige Werte |
| 19:00 | Abend | (1, 0.62, 0.35) | 1,1 | 25° | wärmer, dunkler | Temperatur +14 |
| 20:30 | Dämmerung | (0.8, 0.5, 0.6) | 0,6 | 20° | blau-violett | Exposure −0,2 |
| 22:00 bis 04:00 | Nacht | (0.45, 0.58, 0.95) | 0,45 | 40° | tiefblau | Temperatur −18, Exposure +0,2 |
| 05:00 | Morgengrauen | (1, 0.6, 0.4) | 0,7 | 15° | kühl-violett | leicht warm |
| 07:30 | Morgen | warmes Weiß | 1,3 | 35° | Richtung Tag | Richtung Tag |

- **Schattenrichtung bleibt fest** (Yaw 100°, wie in `SceneLook` begründet: Räume mit Cutaway sollen nicht im Schatten der Rückwände liegen). Nur die Höhe ändert sich, also die Schattenlänge. Minimum 15°, die Sonne geht nie unter den Horizont.
- Der **Tag-Anker (13:00) ist der heutige Look**. Tag-Raids sehen zum Start so aus wie jetzt.

## Fehlerfälle

- Keine Directional Light in der Szene: eine Warnung, Zyklus bleibt aus.
- Kein "Scene Look Volume": Post-Processing wird übersprungen, Licht läuft weiter.
- Keine Raid-Szene (kein `RaidManager`): Komponente wird nicht angelegt, Camp bleibt wie es ist.
- Ungültige Wahl: Fallback `Day`.

## Tests (EditMode)

- `TimeOfDay`: 60 s real = +0,5 h, Wrap bei 24:00, `IsNight`-Grenzen.
- `SkyKeyframes`: Keyframe-Treffer exakt, Mittelwert zwischen zwei Keyframes, stetiger Übergang über Mitternacht, keine NaN von 0 bis 24 in 1-Min-Schritten, Sonnenhöhe nie unter 15°.
- Tag-Anker entspricht den `SceneLook`-Werten (fängt Drift, falls eine Seite geändert wird).
- `RaidTimeChoice`: Standard `Day`, Startstunden 13 und 22.

Play-Mode-Prüfung: Screenshots von Valeria und Suburbs zu vier Uhrzeiten (13:00, 19:30, 23:00, 05:30) über das Feld "Hour" am `CheatMode`. Prüfen, dass Gegner, Beute und Container bei Nacht erkennbar bleiben.

## Handy-Budget

Keine neuen Draw Calls, keine neuen Lichter, Schattenaufwand unverändert. Pro Update nur einige Zuweisungen an Licht, `RenderSettings` und Volume, und nur bei merklicher Zeitänderung.

## Nicht Teil von Teil 1

Taschenlampe, Laternen und Feuertonnen mit Licht, dunklere Nacht (Teil 2). Stärkere Nachtgegner, besserer Loot, XP-Aufschlag (Teil 3). Uhrzeit im HUD, Weltuhr im Camp, Wetter, neue Sounds, Speichern der Wahl im Spielstand.

## Risiken

- Schatten bei niedriger Sonne (15° bis 25°) können lange Streifen über Wege legen. Wird in der Play-Mode-Prüfung beurteilt, notfalls Minimum anheben.
- Nacht muss mit dem Bloom und der Vignette aus `SceneLook` lesbar bleiben. Bei Bedarf wird die Exposure der Nacht angehoben.
- Die Peers bauen vermutlich am Suburbs-Dorf. Teil 1 fasst keine Szene an, `RaidWindow.cs` und `CheatMode.cs` sind die einzigen geteilten Dateien. Vor dem Bauen auf Änderungen an diesen zwei Dateien prüfen.

## Nachtrag 20.12. (nach dem Play-Mode-Test)

- `SceneLook` läuft nur für die zuerst geladene Szene. Im echten Ablauf Boot → Camp → Raid gibt es deshalb in Raids kein "Scene Look Volume" und kein Post-Processing. Orhan hat entschieden: Post bleibt aus. `Exposure` und `Temperature` sind dort wirkungslos, die Keyframes sind für diesen Fall nur über Sonnenfarbe, Intensität und Ambient abgestimmt (Dawn 0,85 und Dusk 0,65 statt 0,7 und 0,6, Abend- und Morgenfarben weichen von der Tabelle oben ab). Der Abschnitt "Zusammenspiel mit `SceneLook`" gilt nur, wenn ein Raid die erste Szene ist (z. B. direkt im Editor geöffnet).
- `DayNightCycle` legt sich bei jedem Szenenwechsel an (`sceneLoaded`), nicht nur nach dem ersten Laden, sonst gäbe es ihn im echten Ablauf nie.
- Details und Stand: Abschnitt "Tag-Nacht-Zyklus, Teil 1" in `docs/next-session.md`.
