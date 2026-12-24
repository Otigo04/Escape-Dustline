# Game-Design-Dokument MVP

Dec 17, 2026 · @Orhan

## Spielkonzept und Ziele des MVP

Mobile-Spiel für Android und iOS, von Orhan solo entwickelt, in Unity 6.7 LTS mit C#. Der MVP zeigt den kompletten Kreislauf aus Basisaufbau und Extraction-Raid.

- Genre-Mix: Basisaufbau im Stil von Clash of Clans, kombiniert mit Extraction-Raids im Stil von Escape from Duckov
- Grafikstil: stilisiertes 3D
- Modell: Free-to-Play mit Premium-Währung
- Kampf: Halb-Action mit Stick-Bewegung, manuellem Zielen und Schießen über den rechten Stick (Twin-Stick) und Ausweichen als Skill
- Raids sind PvE gegen KI-Gegner und laufen offline

## Core Loop und Raid-Regeln

1. Basis ausbauen: Gebäude upgraden, Schmiede für bessere Ausrüstung
2. Ausrüstung und Vorräte für den Raid wählen
3. Raid: Loot finden, Gegner bekämpfen, XP und Skills sammeln, Extraktionspunkt erreichen
4. Loot sichern (Container) oder beim Tod verlieren, zurück zur Basis
5. Mit Materialien und Loot Basis und Charakter verbessern

- Raid-Dauer: ca. 3 bis 8 Minuten, klarer Extraktionspunkt
- Raid-Inventar: 8 Plätze zum Start, Auto-Sort und Tap-to-Equip statt Drag-and-Drop
- Loot-Kategorien: Verbrauchsgüter, Materialien, Wertgegenstände, Ausrüstung
- Lärm (Schiesse, Kämpfe) lockt weitere Gegner an
- Tod: Raid-Inventar geht verloren, Items im sicheren Container bleiben erhalten. Von der getragenen Ausrüstung geht zufällig ein Teil verloren (je Teil 30 %, höchstens 2, unter Level 5 höchstens 1), der Rest nutzt sich ab
- Container: 4 Plätze zum Start, in der Basis upgradebar
- Versicherung: Premium-Währung schützt Teile des Raid-Loots beim Tod, darf nie pay-to-win sein

## Maps (3 Stück, steigende Schwierigkeit)

Die Namen, Größen und Inhalte sind noch offen. Die Schwierigkeit steigt von Map 1 nach Map 3. Sie wird durch eine Mischung aus Faktoren bestimmt: mehr Gegner, stärkere Gegner, andere Gegnertypen, besserer und mehr Loot, größere Maps. Die ersten 3 Startermaps haben keine Level-Voraussetzung. Spätere Maps können eine Level-Voraussetzung haben und kosten Eintritt in Form von Premium-Währung oder Material.

| Map | Grösse | Zonen | Gegnergruppen | Raid-Dauer | Loot-Stufe |
| --- | --- | --- | --- | --- | --- |
| Dorf Valeria | klein | 4 | 4 bis 5 | 3 bis 4 Min. | Basis |
| Vorstadt Tungelheim | mittel | 6 | 6 bis 8 | 5 bis 6 Min. | besser |
| Industriezone Tungelheim | gross | 8 | 9 bis 12 | 7 bis 8 Min. | am besten |

Die Gegnergruppen sind Richtwerte, die wir beim Balancing festziehen.

| Map | Schwierigkeit | Gegnertypen | Extraktionspunkte | Status |
| --- | --- | --- | --- | --- |
| Dorf Valeria | leicht | noch offen | noch offen | Offen |
| Vorstadt Tungelheim | mittel | noch offen | noch offen | Offen |
| Industriezone Tungelheim | schwer | noch offen | noch offen | Offen |

## Gegnertypen (ca. 6 Stück)

Der MVP braucht etwa sechs KI-Gegnertypen. Namen, Werte und Verhalten sind noch offen.

| # | Gegnertyp | Verhalten | Status |
| --- | --- | --- | --- |
| 1 | Fernkampf A | Hält Abstand und schiesst aus der Deckung | Offen |
| 2 | Fernkampf B | Schnell, schiesst in Salven | Offen |
| 3 | Fernkampf C | Zielt auf den Spieler, weicht Stürmern aus | Offen |
| 4 | Tank | Viel Leben, langsam, drückt nach vorn | Offen |
| 5 | Stürmer | Stürmt auf den Spieler zu und schiesst aus kurzer Distanz (Schrotflinte) | Offen |
| 6 | Sprengstoff | Explodiert bei Nähe, lockt Gegner an | Offen |

## Offene Fragen

- [x] Namen und Größen der 3 Maps festlegen (siehe Entscheidungen und Map-Tabelle)
- [ ] Namen, Verhalten und Werte der 6 Gegnertypen festlegen
- [x] Waffenklassen festlegen (Pistole, Gewehr; Nahkampf gestrichen am 2026-12-20)
- [x] Skill "Nahkampf-Treffer" im Zweig Kampf durch "Nachladen" ersetzt (2026-12-20)
- [ ] Konkrete Balance-Werte (Loot-Raten, Container-Kosten, Schmiede-Level) festlegen
- [ ] Offline-Speicherstand: vorerst akzeptiert, später ggf. Server für Premium-Käufe
- [ ] Basis: Grundstücksgröße, Preise, Bauzeiten, weitere Baumeister (siehe `docs/base-plan.md`)

## Entscheidungen

- Setting: Post-Apokalypse
- Grundstimmung: ernst
- Maps: Dorf Valeria (leicht), Vorstadt Tungelheim (mittel), Industriezone Tungelheim (schwer)
- Map-Bosse: an festen Stellen auf der Map, erreichbar durch Erkundung
- Gegnertypen: 3 Fernkampf, 1 Tank, 1 Stürmer, 1 Sprengstoff
- Waffenklassen: Pistole, Gewehr. Kein Nahkampf für den Spieler, nur Schießen (Orhan, 2026-12-20)
- Ausweichen: 0,6 Sekunden Bewegung, davon 0,3 Sekunden unverwundbar, 3 Sekunden Abklingzeit, keine Ausdauerkosten
- Zielen (Orhan, 2026-12-17): manuell mit dem rechten Stick, gleichzeitig zielen und schießen, kein Auto-Zielen. Am PC Maus.
- Basis begehbar (Orhan, 2026-12-17): Der Spieler läuft durch die Basis, Gebäude sind Räume, es gibt NPCs, Händler und ein Raid-Tor. Wirtschaft, Items und 5 Waffen: `docs/hub-plan.md`.
- Basis (Orhan, 2026-12-17): frei gestaltbar. Gebäude und Deko werden auf einem Raster platziert, verschoben, gedreht und eingelagert, das Layout wird gespeichert. Deko ist nur kosmetisch. Upgrades laufen in Echtzeit, anfangs höchstens 2 gleichzeitig (Baumeister). Details und Vorschläge in `docs/base-plan.md`.

## Gebäude und Level (MVP)

Der MVP enthält 4 Gebäude: Waffenschmiede, Rüstungsschmiede, Container und Lager. Forschung und Verteidigung kommen später.

- Level pro Gebäude im Start: 5
- Spätere Level werden mit dem Fortschritt ergänzt. Der Ausbau bleibt bewusst offen, damit das Spiel mit der Spielzeit wächst.

### Was ein Level bringt

- Bessere Rezepte und neue Crafting-Optionen, z. B. bessere Waffen oder Ausrüstung
- Mehr NPCs für Quests
- Quests mit besseren Belohnungen
- Mehr Kauf- und Verkaufsoptionen
- Beispiel Waffenschmiede: Ab einem bestimmten Level kann man eine selbstgeflickte Pistole bauen, statt mit Bogen unterwegs zu sein

## Skill-Baum (MVP)

Jeder Charakter-Level gibt 1 Skillpunkt. Der MVP hat 3 Zweige mit je 4 Skills, jeder Skill hat 5 Stufen.

| Zweig | Skill | Effekt |
| --- | --- | --- |
| Kampf | Schaden | Mehr Schaden pro Treffer |
| Kampf | Feuerrate | Schneller schiessen |
| Kampf | Zielgenauigkeit | Bessere Trefferquote |
| Kampf | Nachladen | Schnelleres Nachladen |
| Überleben | Lebenspunkte | Mehr maximale Lebenspunkte |
| Überleben | Heilung | Mehr Heilung im Raid |
| Überleben | Ausweichen | Verbessert den Ausweich-Skill |
| Überleben | Lärm senken | Weniger Gegner werden angelockt |
| Plünderer | Loot-Glück | Bessere Loot-Chance |
| Plünderer | Plünderung | Schnellere Plünderung |
| Plünderer | Inventar | Mehr Raid-Plätze |
| Plünderer | Extraktion | Schnellere Extraktion |

Gebaut am 20.12. (`Profile/SkillTree.cs`, Reiter „Skill tree“ im Charakterfenster). Stufe 5 kostet 2 Punkte, der volle Baum also 72; mit Level 50 (49 Punkte) füllt man etwa 68 %. Innerhalb eines Zweigs öffnen die Skills nacheinander (Reihe t braucht 3·t Punkte im Zweig). Werte bei Stufe 5:

| Skill (im Spiel) | Wirkung Stufe 5 |
| --- | --- |
| Reloading | Nachladen −20 % (zusammen mit dem Übungs-Skill nie unter 45 %) |
| Accuracy | Streuung −20 % (Untergrenze 45 %) |
| Fire rate | Zeit zwischen Schüssen −10 % |
| Damage | Schaden +10 % |
| Toughness | +20 maximale Lebenspunkte |
| First aid | Heilung +25 % |
| Evasion | Ausweich-Abklingzeit −0,75 s (3 → 2,25 s) |
| Silent | Schuss-Lärmradius −20 % |
| Quick hands | Durchsuchen −20 % (Untergrenze 32 %) |
| Escape artist | Extraktion −40 % (3 → 1,8 s) |
| Lucky find | 20 % Chance auf ein Item mehr je Kiste/Leiche |
| Hidden pocket | +5 Zellen im sicheren Container |

Zurücksetzen kostet 100 Münzen je ausgegebenem Punkt, verdoppelt sich mit jedem Reset, höchstens 15 000. Die Übungs-Skills (Searching, Marksmanship, Reloading, Throwing) wachsen nur noch durch Benutzen.

## Materialien (MVP, vorläufig)

- Schrott: Basis-Material aus Raids
- Stoff: für Kleidung und Ausrüstung
- Metall: für Waffen und Rüstungen
- Elektronik: für Waffenmodule und Spezialausrüstung

Vorläufig, passt für den MVP. Werte und Mengen kommen beim Balancing.

## Seltenheitsstufen (MVP)

| Stufe | Name | Farbe | Anteil am Loot | Verhalten im Raid |
| --- | --- | --- | --- | --- |
| 1 | Gewöhnlich | Grau | 47 % | Häufig, wird meist verbraucht |
| 2 | Ungewöhnlich | Grün | 25 % | Solide Materialien |
| 3 | Selten | Blau | 15 % | Wertvoll, riskant beim Tod |
| 4 | Episch | Lila | 8 % | Starke Ausrüstung, hohes Risiko |
| 5 | Legendär | Gold | 4 % | Sehr selten, Prestige-Items |
| 6 | Einzigartig | Rot | 1 % | Nur an Map-Bossen, extrem selten |

Map-Bosse liefern garantiert mindestens Stufe 4. Die Prozentwerte sind Richtwerte für das Balancing.

## Loot-Umfang (MVP)

Mittlerer Umfang pro Loot-Kategorie:

| Kategorie | Anzahl Items |
| --- | --- |
| Verbrauchsgüter | 5 |
| Materialien | 4 |
| Wertgegenstände | 3 |
| Ausrüstung | 8 |

## Währungen (MVP)

| Währung | Typ | Quelle | Verwendung |
| --- | --- | --- | --- |
| Coins | Weiche Standardwährung | Verkauf von Loot, Quests | Kauf bei Händlern, Basis-Upgrades |
| Kristalle | Premium-Währung | Quests, Raids, Map-Bosse (kostenlos erspielbar), oder Kauf | Container-Plätze, Timer-Skips, Versicherung, Kosmetik |
| Schrott, Stoff, Metall, Elektronik | Rohstoffe | Raids, Quests | Crafting in der Schmiede |

## Plattformen (MVP)

- Android: Mindestversion Android 10 (API 29), Ziel laut Google-Play-Vorgabe
- iOS: Mindestversion iOS 16
- Tablets: unterstützt, UI skaliert mit dem Bildschirm

Die Mindestversionen sind Richtwerte nach Best Practice. Vor dem Release prüfen wir sie gegen die Unity-6.7-Support-Matrix und die aktuellen Geräte-Statistiken.

## Zeitrahmen (MVP)

- Entwicklungszeit: ca. 3 Monate, solo und nebenbei
- Spielzeit bis zum Durchspielen: ca. 4 bis 6 Stunden, alle 3 Maps und Map-Bosse

Die Entwicklungszeit ist ein Richtwert, der sich mit dem Fortschritt verschiebt.

## MVP-Umfang (Zusammenfassung)

- 3 Maps: Dorf Valeria, Vorstadt Tungelheim, Industriezone Tungelheim, mit Map-Bossen an festen Stellen
- 6 Gegnertypen: 3 Fernkampf, 1 Tank, 1 Stürmer, 1 Sprengstoff
- Waffenklassen: Pistole, Gewehr (kein Nahkampf, Orhan 2026-12-20)
- Ausweichen als Skill mit 0,6 Sekunden Bewegung, 0,3 Sekunden unverwundbar, 3 Sekunden Abklingzeit
- 4 Gebäude mit je 5 Leveln: Waffenschmiede, Rüstungsschmiede, Container, Lager
- Skill-Baum mit 3 Zweigen à 4 Skills, je 5 Stufen
- 6 Seltenheitsstufen mit Farben
- Währungen: Coins, Kristalle, Rohstoffe
- Plattformen: Android 10, iOS 16, Tablets
- Entwicklungszeit: offen, Orhan schätzt selbst

Nicht im MVP: Forschung, Verteidigung, weitere Maps, Server für Premium-Käufe.

## In-Game Glossary (English)

All in-game labels use these English names. The planning text above stays in German.

| German (planning) | In-game (English) |
| --- | --- |
| Gewöhnlich | Common |
| Ungewöhnlich | Uncommon |
| Selten | Rare |
| Episch | Epic |
| Legendär | Legendary |
| Einzigartig | Unique |
| Waffenschmiede | Weapon Forge |
| Rüstungsschmiede | Armor Forge |
| Container | Container |
| Lager | Storage |
| Coins | Coins |
| Kristalle | Crystals |
| Stürmer | Rusher |
| Pistole | Pistol |
| Gewehr | Rifle |
| Ausweichen | Dodge |
| Fernkampf | Ranged |
| Tank | Tank |
| Sprengstoff | Explosive |
| Dorf Valeria | Valeria Village |
| Vorstadt Tungelheim | Tungelheim Suburbs |
| Industriezone Tungelheim | Tungelheim Industrial Zone |
