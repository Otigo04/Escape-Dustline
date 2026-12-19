# Übergabe: hier weitermachen

Wird nach jedem fertigen Block aktualisiert, committet und gepusht (Wunsch von Orhan: bei Session-Limit geht nichts verloren).
Start in einer neuen Session: pullen, diese Datei lesen, dann `session-notes.md`.

## Auftrag vom 2026-12-18 (Abend)

- [x] Haken am Player im Inspector: beim Play komplett neues Spiel (Spielstand weg), zum Testen
- [ ] Tutorial-Texte, Pfeile, Ringe dürfen nirgends etwas überlappen (wirklich prüfen)
- [ ] Shop (und andere Kartenlisten) seitlich scrollen wie Clash of Clans, nicht nach unten
- [x] Raid-/Tutorial-Karte: außen dichter Wald (nur Baumkronen) plus unsichtbare Wand
- [x] Kamera im Raid etwas näher
- [x] Raider reagieren nicht, solange sie außerhalb des sichtbaren Bildes sind (Visiere mit mehr Sicht: später)
- [ ] Craften dauert Zeit (9-mm-Standardmunition: 10 Stück in 10 Sekunden)
- [ ] Mehr Waffen, gern auch Sci-Fi

## Auftrag vom 19.12. (nachts, nach dem Spieltest), kommt nach dem obigen

Fenster (gehört zum seitlichen Scrollen, gleich mit fixen):
- [ ] Alle Fenster passen komplett auf den Bildschirm, nie nach unten scrollen, nur seitlich wischen (Schmiede, Skills, alle)
- [ ] Lager: grauer Balken unten weg, Ansicht allgemein fixen
- [ ] Fenster bauen sich nicht mehr sichtbar neu auf, wenn etwas fertig wird oder man ausrüstet (Schmiede, Ausrüstung)

Neu:
- [ ] Verkaufen: Münz-Animation und sauberes gelbes Aufblitzen
- [ ] Schmiede sortierbar nach Stufe und Art
- [ ] Aufträge in der Schmiede abbrechen können (Material zurück)
- [ ] Lager, Rüstungsschmiede, Waffenschmiede kleiner und klar unterschiedlich (eigene Formen, nicht ähnlich)
- [ ] Händler (später mehrere) mit Stufen und Kategorien zum Sortieren; jede Stufe bringt mehr und bessere Ware; Stufe braucht erledigte Quests und Gebäude-Level
- [ ] In der Basis sehen, was man gerade dabei hat (auch im Inventar), aufgeräumt
- [ ] Wiederkehrende Mara-Sätze (z. B. beim 2. Raid) klein und dezent, kein großer Textblock
- [ ] Im Raid den Dauerhinweis („Loot what you can …“) weg
- [ ] Sauberer Ladebildschirm für die kurzen Ladezeiten

## Später (von Orhan angekündigt, jetzt noch nicht bauen)

- Gebäude upgraden. Dafür Bauarbeiterhäuser: 2 kann man bauen, weitere kosten Kristalle.
- Munitionsarten wie in Escape from Tarkov (grau = Standard, ungewöhnlich, selten: mehr Schaden).
- Visiere, mit denen man weiter sieht.

## Stand (19.12., Nacht)

Geschrieben und committet, kompiliert fehlerfrei (außerhalb von Unity geprüft), aber **noch nicht in Unity geladen und nicht getestet** (Editor lief im Play-Modus, Auto-Refresh gesperrt). `.meta`-Dateien der neuen Assets entstehen erst beim Laden und müssen dann mit committet werden:
Fenster ohne Runterscrollen, Lager mit „dabei“-Anzeige, Verkaufs-Münzen, Schmiede (Zeit, Sortieren, Abbrechen), Händler-Stufen, neue Waffen, Ladebildschirm, kleine Gebäude, Tragen-Leiste in der Basis, Raid-Hinweis entfernt.

Nach dem Laden in dieser Reihenfolge:
1. Sperre lösen: `AssetDatabase.AllowAutoRefresh(); AssetDatabase.Refresh();`, Kompilierfehler beheben.
2. Menüs ausführen: `Dustline/Build Weapon Pack`, dann `Dustline/Build Camp Content`.
3. EditMode-Tests, Screenshots aller Fenster, Überlappungen prüfen, committen, pushen.

## Neu vom 19.12. nachts (nach dem Schmiede-Test: „passt jetzt definitiv")

- [ ] C1 Schrift und Ressourcen-Anzeigen größer, weniger grauer Leerraum in Karten.
- [ ] C2 Gebäude-Upgrades: viel Gold, dazu Voraussetzungen (z. B. Anzahl überlebter Raids, abgeschlossene Quests).
- [ ] C3 Im Raid Ausrüstung bearbeiten: im Rucksack neben dem Inventar auch das angelegte Gear; gefundene größere Rucksäcke und Waffen direkt ausrüsten.
- [ ] C4 Neue Icons aus Downloads (Seltenheits-Rahmen + roter Knopf) umbenennen und einbauen.
- [ ] C5 Ladebildschirm immer 3 Sekunden mit sauberer Animation.

## Wichtig beim Testen

- Vor jedem Play-Test den Spielstand sichern und danach zurückspielen: `%USERPROFILE%\AppData\LocalLow\Otigo\Dustline\save.json` und `save.bak`.
- Stolpersteine: siehe `session-notes.md`.
