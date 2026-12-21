# Messung Layout B (Valeria und Suburbs neu), 21.12.

Editor am PC, Play Mode, `Mobile_RPAsset`, Seitenverhältnis 2340 x 1080 (Game View 1090 x 613), God Mode, alle Gegner aus.
Je Punkt Median aus 5 Proben. Suburbs mit Varianten-Seed 4242, Valeria mit zufälligem Seed. Zerstörbare Teile (Scatter) mit zufälligem Seed.
**Nicht direkt mit `props-kit2/messung.md` vergleichbar** (andere Punkte, Seeds, Rechner). Ziel war unter 200.

| Valeria | x, z | Draw Calls | SetPass |
|---|---|---|---|
| Spawn | -47, -45 | 58 | 29 |
| Unfall | -32, -40 | 81 | 30 |
| Zollhaus | -10, -29 | 79 | 30 |
| Hof | 26, -36 | 101 | 32 |
| Maschinenhof | 24, -13 | 127 | 30 |
| Platz | -3, 5 | 109 | 35 |
| Dorfstraße Nord | 0, 31 | 94 | 40 |
| Obergasse | -30, 13 | 109 | 42 |
| Ruine | -46, 30 | 94 | 32 |
| Wachposten | 32, 2 | 120 | 29 |
| Camp | 30, 36 | 80 | 30 |
| Radio Mast | -50, 41 | 94 | 36 |

| Suburbs | x, z | Draw Calls | SetPass |
|---|---|---|---|
| Start | -72, -72 | 61 | 13 |
| Landstraße | -30, -56 | 71 | 13 |
| Hauptstraße | -8, -38 | 87 | 13 |
| Marktplatz | 0, -12 | 130 | 19 |
| Kirche | -16, -14 | 99 | 32 |
| Allee | 32, -14 | 115 | 14 |
| Gartenstraße | -20, 26 | 121 | 14 |
| Park | -56, 30 | 128 | 14 |
| Parkplatz | 30, 18 | 93 | 13 |
| Schule | 60, 14 | 91 | 18 |
| Tor | 12, 46 | 119 | 19 |
| Heights | 0, 61,5 | 96 | 13 |
| Heights Ost | 47, 61,5 | 77 | 13 |

Offen: Mit Gegnern kommen Draw Calls dazu (nicht gemessen). Valeria hat rund doppelt so viele SetPass wie die Suburbs, Ursache
nicht untersucht. FPS am Handy nicht gemessen.
