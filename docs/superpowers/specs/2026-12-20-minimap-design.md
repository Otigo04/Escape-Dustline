# Minimap im Raid-HUD

Stand 20.12.2026. Wunsch von Orhan: "eine Art kleine Minimap".

## Ziel

Eine kleine Karte oben rechts im Raid-HUD (Valeria Village und Tungelheim Suburbs). Sie zeigt, wo der Spieler steht und wohin er schaut, wo die Ausgänge liegen und wie Straßen und Gebäude verlaufen. Gegner und Beute zeigt sie nie (Extraction-Spiel: man soll die Map lernen, nicht ablesen). Antippen öffnet die ganze Karte groß, nochmal antippen schließt sie.

## Entscheidung: gebackene Karte statt zweiter Kamera

| Weg | Kosten am Handy | Inhalt |
|---|---|---|
| Zweite Kamera, jedes Frame | ein zweiter Szenen-Durchlauf pro Frame, auch mit niedriger Auflösung teuer (Draw Calls, Schatten) | zeigt alles, auch Gegner, Beute und Nachtdunkel |
| Zweite Kamera, selten (z. B. 2 Hz) | weniger, aber Spitzen alle halbe Sekunde | wie oben |
| **Karte im Editor backen** | **nur ein Bild und ein paar UI-Elemente** | **Tageslicht, ohne Gegner und Beute** |

Gewählt: **im Editor backen**. Ein Menüpunkt `Dustline > Bake Minimaps` öffnet jede Raid-Szene, stellt eine orthografische Kamera senkrecht über die Map und rendert einmal ein 1024er Bild. Weil das Bild um 45° gedreht ist, muss das Quadrat die gedrehte Spielfläche ganz fassen (Valeria 42 m → 70 m, Suburbs 160 m → 234 m); die Ecken bleiben dunkel. Vorher werden Gegner, Container, Beute, Spieler und Ausgangsfackeln mit `forceRenderingOff` ausgeblendet (Laufzeit-Schalter, wird nicht gespeichert, die Szene bleibt unverändert). Das Bild wird leicht entsättigt und abgedunkelt, damit Markierungen darauf gut lesbar sind.

Ergebnis pro Szene unter `Resources/Minimap/`: `<Szene>.png` und `<Szene>.asset` (`MinimapData`: Bild, Mittelpunkt, Seitenlänge in Metern, Drehung). Fehlt das Asset, gibt es keine Minimap (kein Fehler). Nach Änderungen an einer Map den Menüpunkt neu ausführen.

## Ausrichtung

Die Karte ist nicht nach Norden, sondern **nach der Spielkamera** ausgerichtet (Yaw 45°): oben auf der Karte ist oben auf dem Bildschirm. Sonst müsste der Spieler im Kopf um 45° drehen. Die Drehung ist fest (Kamera dreht nie), also kein Mehraufwand. Die Bake-Kamera hat dieselbe Drehung, die Umrechnung steckt in `MinimapMath` (EditMode-Tests).

## Darstellung

- **Klein:** 180 x 180 (Panel-Einheiten), oben rechts links neben dem Rucksack-Knopf, über dem Lampen-Knopf. Ausschnitt von 60 m um den Spieler (Valeria ist mit 70 m fast ganz zu sehen), die Karte wandert unter dem Pfeil. Ausgänge außerhalb des Ausschnitts kleben am Rand und zeigen so die Richtung (ersetzt den fehlenden Richtungspfeil zur Fackel).
- **Groß:** Antippen öffnet die ganze Map (680 x 680) in der Mitte, mit Namen der Ausgänge. Das Spiel läuft weiter, die Sticks bleiben bedienbar. Antippen der großen Karte schließt sie.
- Spieler: gelber Pfeil in Blickrichtung. Ausgänge: grüne Punkte (gesperrt: grau).
- Nacht: Die Karte ist UI und zeigt immer das gebackene Tagesbild, bleibt also lesbar.
- Tutorial-Raid: keine Minimap (wie Ausweichen, Granate, Lampe). Der Tutorial-Hinweis sitzt zwar links, aber das Tutorial soll schlank bleiben.

## Code

- `Scripts/UI/Minimap/MinimapMath.cs`: Welt ↔ Karte (0..1), Blickrichtung → Winkel, Randklemme.
- `Scripts/UI/Minimap/MinimapData.cs`: ScriptableObject.
- `Scripts/UI/Minimap/MinimapView.cs`: UI-Toolkit-Element, Styles im Code (HubScreen.uss bleibt unberührt).
- `Editor/MinimapBaker.cs`: Menüpunkt und Bake.
- `RaidHud`: legt die Minimap an, tickt sie und blendet sie im Tutorial aus.

## Nicht drin

Nebel des Krieges, Markierungen setzen, Zoom-Gesten, Boss-Position, Questziele. Kann später kommen.
