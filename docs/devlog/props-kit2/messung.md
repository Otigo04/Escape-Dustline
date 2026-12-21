# Messung Prop-Kit 2 (Task 6), 21.12.

Editor, Play Mode, Handy-Asset (`Mobile_RPAsset` zur Laufzeit), 2340 x 1080, God Mode.
Damit vorher/nachher vergleichbar sind: Varianten-Seed 4242 (Szene neu geladen mit `RaidVariants.ForcedSeed`),
Scatter neu mit Seed 777, **alle Gegner aus** (Zahlen daher niedriger als die alten Messungen mit Gegnern).
Je Punkt 3 Proben, hier der Median. Tiere (Katze, Hund, Krähen) laufen weiter: Schwankung zwischen zwei Läufen
mit gleichen Assets bis etwa ±8 (Spielplatz 99/108).

Screenshots: `before/`, `after/` (verkleinert auf 1170 px).

| Punkt | Position (x, z) | vorher DC | nachher DC | Δ | SetPass vorher → nachher |
|---|---|---|---|---|---|
| Valeria Spawn | -47, -45 | 30 | 29 | -1 | 12 → 12 |
| Valeria Unfall | -32, -40 | 41 | 47 | +6 | 13 → 13 |
| Valeria Hof | 26, -30 | 61 | 62 | +1 | 13 → 12 |
| Valeria Scheune | 38, -32 | 59 | 63 | +4 | 12 → 12 |
| Valeria Kapelle | -22, -8 | 67 | 59 | -8 | 25 → 26 |
| Valeria Platz | -18, 0 | 77 | 66 | -11 | 23 → 23 |
| Valeria Ruine | -40, 28 | 79 | 80 | +1 | 25 → 24 |
| Valeria Wachposten | 30, 8 | 76 | 74 | -2 | 12 → 12 |
| Valeria Camp | 26, 34 | 72 | 76 | +4 | 16 → 16 |
| Valeria Radio Mast | -48, 40 | 78 | 77 | -1 | 27 → 27 |
| Suburbs Westbresche | -51, 51 | 79 | 79 | 0 | 14 → 14 |
| Suburbs Tor | 10, 50 | 75 | 63 | -12 | 13 → 13 |
| Suburbs Spielplatz | -30, 28 | 101 | 108 | +7 | 12 → 12 |
| Suburbs Ost | 47, 50 | 86 | 78 | -8 | 24 → 24 |
| Suburbs Start | -72, -72 | 40 | 44 | +4 | 13 → 13 |
| Suburbs Kirche | -16, -8 | 71 | 68 | -3 | 25 → 30 |
| Suburbs Heights | 0, 64 | 104 | 88 | -16 | 13 → 13 |

Dreiecke im Bild: etwa 1,5- bis 2-fach (z. B. Westbresche 28k → 48k), weit unter jedem Limit.

## Was beim ersten Export auffiel und behoben ist

Erster Nachher-Lauf (nur exportiert und neu gebaut): Heights 104 → 232, Ost 86 → 136, Spielplatz 101 → 122.

- **Tiere und bewegte Teile bestanden aus vielen Einzel-Meshes.** Katze 26 Renderer, Krähe 22, Schaukelsitz 7,
  Wäschestück 7. Bewegte Teile (`Anim_*`, `Wing_*`) und die zur Laufzeit gespawnten Tiere werden in Unity nicht
  gemergt. Fix im Export (`kit2/overrides.compact`, Haken `lp.PRE_EXPORT`): je Pivot werden die Mesh-Kinder zu
  einem Mesh zusammengefasst. Katze/Hund jetzt 1 Renderer, Krähe 3 (Körper + 2 Flügel) mit nur 2 Materialien.
- **Valeria-Brunnen stand ungemergt in der Szene** (28 Renderer mit eigenen Materialien). `ValeriaBuilder` mergt ihn
  jetzt wie die anderen Teile in einen Paletten-Renderer.
- **Wald: nur Submesh 0 wurde übernommen.** Beide Wald-Builder (`ValeriaBuilder.PlantForest`,
  `SuburbsGeometry.PlantForest`) nahmen je Mesh nur das erste Material; die neue Kiefer hat mehrere Materialien je
  Teil, Teile fehlten. Jetzt alle Submeshes; Valeria-Wald läuft außerdem über die Palette (1 Renderer je Feld statt
  1 je Material; nach dem ersten Export waren es 325 Renderer).

## Offen

- Unfall +6 und Spielplatz +7 liegen knapp über ±5, aber innerhalb der Lauf-zu-Lauf-Schwankung durch die Tiere.
  Spielplatz: die bewegten Schaukel-/Wippen-Teile haben je 2–3 Materialien (plus Schatten); sie ließen sich noch über
  die Palette flachrechnen, falls es am Handy eng wird.
- Am Handy nicht gemessen.
