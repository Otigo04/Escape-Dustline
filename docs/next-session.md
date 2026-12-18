# Übergabe: hier weitermachen

Wird nach jedem fertigen Block aktualisiert, committet und gepusht (Wunsch von Orhan: bei Session-Limit geht nichts verloren).
Start in einer neuen Session: pullen, diese Datei lesen, dann `session-notes.md`.

## Auftrag vom 2026-12-18 (Abend)

- [ ] Haken am Player im Inspector: beim Play komplett neues Spiel (Spielstand weg), zum Testen
- [ ] Tutorial-Texte, Pfeile, Ringe dürfen nirgends etwas überlappen (wirklich prüfen)
- [ ] Shop (und andere Kartenlisten) seitlich scrollen wie Clash of Clans, nicht nach unten
- [ ] Raid-/Tutorial-Karte: außen dichter Wald (nur Baumkronen) plus unsichtbare Wand
- [ ] Kamera im Raid etwas näher
- [ ] Raider reagieren nicht, solange sie außerhalb des sichtbaren Bildes sind (Visiere mit mehr Sicht: später)
- [ ] Craften dauert Zeit (9-mm-Standardmunition: 10 Stück in 10 Sekunden)
- [ ] Mehr Waffen, gern auch Sci-Fi

## Später (von Orhan angekündigt, jetzt noch nicht bauen)

- Gebäude upgraden. Dafür Bauarbeiterhäuser: 2 kann man bauen, weitere kosten Kristalle.
- Munitionsarten wie in Escape from Tarkov (grau = Standard, ungewöhnlich, selten: mehr Schaden).
- Visiere, mit denen man weiter sieht.

## Stand

Noch nichts vom Auftrag oben geändert; Code gerade gelesen. Alles davor ist committet und getestet (223 EditMode-Tests grün).

## Wichtig beim Testen

- Vor jedem Play-Test den Spielstand sichern und danach zurückspielen: `%USERPROFILE%\AppData\LocalLow\Otigo\Dustline\save.json` und `save.bak`.
- Stolpersteine: siehe `session-notes.md`.
