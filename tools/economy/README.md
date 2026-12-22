# Wirtschaft: Daten und Generatoren

Eine Datenquelle für den Wirtschaftsentwurf. Daraus entstehen Spec, Katalog, Icon-Liste und das Artifact, damit alles dieselben Zahlen zeigt. Die Spiel-Daten in Unity (`PriceRules`, Builder) sind davon getrennt und werden beim Bauen jeder Phase aus diesen Dateien übernommen.

| Datei | Inhalt |
| --- | --- |
| `data.js` | erste Welle: Seltenheiten, Kategorien, Tags, Items, Rezepte, Zerlegen, Händler, Barter-Deals, Tauschbrett, Sammlungen, Loot |
| `data2.js` | Erweiterung (mehr Items und Arten, Mechaniken, Präfixe), hängt sich an `data.js` an |
| `data3.js` | Zweite Welle im Spiel: neue Tauschwaren, Wertsachen, Ausrüstung mit Modifikatoren (`wear`, `wearMods`), Verpflegung und Stims (`supplies`), Regale und Beute; wird von `data2.js` geladen. Danach im Editor `Dustline > Build Gear and Supplies` |
| `checks.js` | die Invarianten (gleiche Regeln wie `EconomyChecks.cs` im Spiel) |
| `motifs.js` | Gemini-Motive je Item für die Icon-Liste |
| `spec.tpl.md` | Text der Spec mit `{{PLATZHALTERN}}` für Tabellen |
| `page.tpl.html` | das Artifact (Daten werden bei `/*DATA*/` eingesetzt) |

Befehle (Node 22, aus der Repo-Wurzel):

```sh
node tools/economy/validate.js                      # prüft alle Invarianten, muss "OK" enden
node tools/economy/gen-spec.js tools/economy/spec.tpl.md docs/superpowers/specs/2026-12-20-economy-design.md
node tools/economy/gen-md.js docs/wirtschaft-katalog.md
node tools/economy/gen-icons.js "Icon Dump/Anforderungen/ICON-LISTE-WIRTSCHAFT.md"
node tools/economy/build-artifact.js                # schreibt tools/economy/dustline-economy.html
node tools/economy/gen-cs.js                        # schreibt Assets/_Project/Scripts/Economy/EconomyContent.cs (Spiel-Daten, dann Dustline > Build Economy Content)
node tools/economy/sim/sim.js all --md tools/economy/sim/ergebnis.md   # Progressions-Simulation (180 Tage, 4 Spielertypen, Szenarien ist/plan/fix)
node tools/economy/sim/sim.js fix --runs 100 --set xp.curve.c=14       # einzelnes Szenario, Werte aus sim/config.js überschreiben
```

Die Simulation (`sim/`) liest die Loot-Werte aus `data.js`/`data2.js`, alle anderen Annahmen stehen in `sim/config.js` (jede Zahl mit Quelle: code, spec oder geschätzt). Auswertung und Empfehlungen: `docs/analyse-progression.md`.

Das Artifact liegt unter https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat, gehört Orhan). Neu veröffentlichen: in Claude Code die erzeugte HTML mit dem Artifact-Werkzeug und dieser URL hochladen (vorher lesen). Für die Render-Prüfung beim Bauen: `cd tools/economy && npm i jsdom@24` (nicht im Git).

Ablauf bei Änderungen: erst `data.js`/`data2.js` ändern, `validate.js` laufen lassen, dann die Generatoren. Dokumente nie von Hand an den generierten Tabellen ändern, sonst überschreibt sie der nächste Lauf. Prosa steht in `spec.tpl.md` und in den Generatoren.
