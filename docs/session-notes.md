# Session-Notes: Dustline

Diese Datei wird am Ende jeder Session aktualisiert. Die nächste Session liest zuerst diese Datei und das Game-Design-Dokument (`docs/Game-Design-Dokument MVP.md`).

## Arbeitsweise (gilt für alle Sessions)

- Sprache der Dokumente: Deutsch. In-Game-Texte: Englisch (siehe Glossar im GDD).
- In Abschnitten arbeiten. Nach jedem abgeschlossenen Abschnitt ein Commit, kein Push.
- Push erst nach ausdrücklicher Abnahme durch Orhan.
- Nur ändern, was im jeweiligen Prompt steht. Keine ungefragte Feature-Umsetzung.
- Repo: https://github.com/Otigo04/Escape-Dustline.git (Branch `main`)

## Aktueller Stand

- Unity-Projekt ist noch nicht aufgesetzt. Es gibt keinen Code.
- Remote `main` enthält nur den Initial-Commit mit `.gitignore` (Unity-Vorlage).
- Lokal: Ordner `Escape_Dustline` ist als Git-Repo mit `origin/main` verknüpft.
- `docs/` enthält das Game-Design-Dokument (MVP) und diese Datei.

## Zuletzt erledigt (Session 1, 2026-12-17)

- Repo und `docs/` gelesen, Zusammenfassung an Orhan geliefert.
- Lokales Git-Repo eingerichtet und mit `origin/main` verbunden.
- GDD als eigenen Commit aufgenommen (inhaltlich unverändert).
- `docs/session-notes.md` angelegt.
- Nichts gepusht.

## Zusammenfassung des GDD (Kurzform)

- Ziel: Mobile-Spiel (Android/iOS) in Unity 6.7 mit C#, Solo-Entwicklung. Basisaufbau (Clash of Clans) kombiniert mit Extraction-Raids (Escape from Duckov). Stilisiertes 3D, Free-to-Play mit Premium-Währung, Post-Apokalypse, ernste Stimmung.
- Kampf: Halb-Action, Stick-Bewegung, Auto-Zielen, Ausweichen als Skill (0,6 s Bewegung, 0,3 s unverwundbar, 3 s Abklingzeit, keine Ausdauer).
- Raids: PvE gegen KI, offline, 3 bis 8 Minuten, Extraktionspunkt. Tod = Raid-Inventar weg, Container bleibt.
- MVP-Umfang: 3 Maps mit Bossen, 6 Gegnertypen, 3 Waffenklassen, 4 Gebäude je 5 Level, Skill-Baum (3 Zweige, 12 Skills, je 5 Stufen), 6 Seltenheitsstufen, Coins/Kristalle/Rohstoffe.
- Nicht im MVP: Forschung, Verteidigung, weitere Maps, Server für Premium-Käufe.

## Offene Fragen

Aus dem GDD:

- [ ] Namen und Größen der 3 Maps: Namen sind in "Entscheidungen" bereits festgelegt, Größen/Inhalte/Extraktionspunkte/Gegnertypen pro Map noch offen. Checkbox im GDD ist veraltet.
- [ ] Namen, Verhalten und Werte der 6 Gegnertypen
- [ ] Konkrete Balance-Werte (Loot-Raten, Container-Kosten, Schmiede-Level, Skill-Werte, Materialmengen)
- [ ] Offline-Speicherstand: vorerst akzeptiert, später ggf. Server für Premium-Käufe
- [ ] Waffenklassen sind in "Entscheidungen" festgelegt (Melee, Pistol, Rifle). Checkbox im GDD ist veraltet. Konkrete Waffen noch offen.

Beim Lesen aufgefallen (für Orhans Entscheidung):

- [ ] Seltenheits-Anteile summieren sich auf 98 % (45 + 25 + 15 + 8 + 4 + 1). Gewollt oder Rundungsfehler?
- [ ] Entwicklungszeit: "ca. 3 Monate" im Abschnitt Zeitrahmen, aber "offen, Orhan schätzt selbst" in der MVP-Zusammenfassung. Welche Angabe gilt?
- [ ] "Unity 6.7 LTS": Ist 6.7 tatsächlich eine LTS-Version? Vor Projektanlage gegen Unity Hub prüfen.
- [ ] Kristalle "Map-Bosse (frei)": Gemeint ist vermutlich, dass Kristalle auch kostenlos erspielbar sind. Bitte bestätigen.
- [ ] Mindestversionen Android 10 / iOS 16 gegen Unity-6.7-Support-Matrix prüfen (steht schon im GDD).
- [ ] `.DS_Store` ist nicht in `.gitignore`. Soll das ergänzt werden? (Nicht ohne Auftrag geändert.)

## Getroffene Entscheidungen

- Setting Post-Apokalypse, Stimmung ernst.
- Maps: Valeria Village (leicht), Tungelheim Suburbs (mittel), Tungelheim Industrial Zone (schwer). Bosse an festen Stellen.
- Gegnertypen: 3 Ranged, 1 Tank, 1 Melee, 1 Explosive.
- Waffenklassen: Melee, Pistol, Rifle.
- Dodge: 0,6 s Bewegung, 0,3 s unverwundbar, 3 s Abklingzeit, keine Ausdauerkosten.
- Raid-Inventar 8 Plätze, Container 4 Plätze, Tap-to-Equip statt Drag-and-Drop.
- Versicherung per Premium-Währung, darf nie Pay-to-Win sein.
- Tablets werden unterstützt, UI skaliert.
- Dokumente auf Deutsch, In-Game-Labels auf Englisch.

## Nächster Schritt

1. Orhan nimmt die Zusammenfassung und diese Notes ab (oder korrigiert sie) und beantwortet die Punkte unter "Beim Lesen aufgefallen".
2. Danach nach Orhans Wahl, zum Beispiel:
   - Unity-Projekt aufsetzen (Version, Render Pipeline, Ordnerstruktur, Packages) und Commit.
   - oder offene GDD-Punkte (Maps, Gegner) ausarbeiten.
3. Push erst nach Abnahme.
