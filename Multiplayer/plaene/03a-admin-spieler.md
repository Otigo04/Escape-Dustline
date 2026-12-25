# Plan 3a: Admin-Portal, Spieler

Gehört zu [Plan 3](03-admin-portal.md). Alle Feldnamen stammen aus `Save/SaveData.cs` (Stand 25.12.2026).

## Spielerseite: Kopf

Immer sichtbar: Name, Spielercode, Level, Coins, Kristalle, Status („Raid · Hollow Mine · 7:42“ oder „offline seit 3 Std.“), Version, Plattform, Marken (Käufer, Tester, stumm, gesperrt).
Knöpfe: **Nachricht · Geschenk · Wegnehmen · Wert ändern · Live-Befehl · Wiederherstellen · Sperren · Mehr**.

## Reiter

| Reiter | Was man sieht | Quelle im Spielstand |
|---|---|---|
| **Überblick** | Level, XP, Spielzeit, Raids, Überlebensrate, Kills, bester Raid, erstellt, zuletzt online, Notizen der Admins | `totalXp`, `stats` |
| **Inventar** | Lager als Raster mit Bildern, Kisten im Lager, Rucksack, sicherer Behälter, Ausrüstung mit Abnutzung, Schlüsselbund mit Rest-Benutzungen. Gesamtwert, Suche | `stash`, `cases`, `backpack`, `safeBox`, `equipment`, `keyRing` |
| **Geld** | Coins und Kristalle, jede Bewegung mit Grund und Zeit | `coins`, `crystals`; Verlauf erst ab Phase 2 vom Server |
| **Fortschritt** | Fähigkeiten, Skillbaum, Renown, Perks, Baupläne, Meisterschaft, Codex, Erfolge, Trophäen, offene Karten | `searchingXp` …, `treeRanks`, `renownLevel`, `perks`, `blueprints`, `mastery`, `codex`, `achievements`, `trophiesHome`, `unlockedMaps` |
| **Quests** | laufend, erledigt, verfolgt, Flags, Tages- und Wochenaufträge | `quests`, `orders` |
| **Händler** | Rang je Händler, Fortschritt zum nächsten | `traders` |
| **Basis** | Gebäude mit Stufe und laufendem Bau, Camp von oben, Schmiede-Warteschlange | `buildings`, `placed`, `quarters`, `crafting`, `builders` |
| **Season Pass** | Stufe, Punkte, Premium, abgeholt | `seasonPass`, `passHistory` |
| **Shop** | Käufe mit Transaktions-ID, offene Kisten, Skins, Kosmetik | `store`, `ownedCosmetics` |
| **Post** | alle Briefe: gelesen, abgeholt, abgelaufen | `mail` |
| **Welt** | sein Wetter, gesuchter Boss, Hitze je Karte | `weather`, `wanted`, `heat` |
| **Raids** | letzte 50: Karte, Seed, Ergebnis, Dauer, Kills, Beute, Todesursache | Meldung nach jedem Raid (neu) |
| **Sozial** | Freunde, Clan, Meldungen (Phase 5 und 6) | Server |
| **Technik** | Gerät, Version, Fehlerberichte, `rev` des Spielstands, Rohdaten zum Lesen | Server |
| **Admin-Verlauf** | alles, was wir an diesem Konto getan haben | Protokoll |

## Live-Ansicht im Raid

Solange der Spieler im Raid und verbunden ist, öffnet „Live“ eine Karte:

- Punkt des Spielers, alle 2 s, dazu Startpunkt und offene Ausgänge.
- Leben, Waffe, Munition, Uhrzeit im Raid, Phase der Raid-Uhr, Wetter, laufendes Event.
- Rucksack, wie er gerade ist, mit Wert.
- Lebende Gegner als Zahl, Boss da oder nicht.

Diese Meldungen schickt das Spiel **nur, solange ein Admin zusieht** (der Server bittet darum). Sonst kostet es jeden Spieler Akku und Daten.

## Geben

Alles, was man geben kann, geht **als Post**:

| Art | Heute im Spiel als Anhang möglich | Bemerkung |
|---|---|---|
| Coins, Kristalle | ja | |
| jedes der gut 300 Items, mit Menge | ja | auch bei vollem Lager, bleibt im Brief |
| Kosmetik | ja | |
| Kisten (scrap, raider, warlord, medic, armory, plate, outfit, treasure) | prüfen, sonst ergänzen | ungeöffnet, damit der Spieler selbst öffnet |
| XP, Season-Pass-Punkte, Premium-Pass | ergänzen | |
| Schlüssel, Baupläne | ergänzen | kommen an den Schlüsselbund bzw. ins Lager |
| Skins, Titel, Perks | ergänzen | |

Geschenk-Pakete als Vorlage speichern: „Starthilfe“, „Entschuldigung Absturz“, „Creator-Paket“.

## Wegnehmen und Werte setzen

Was der Spieler schon hat, liegt bis Phase 4 in seinem Spielstand. Einfach überschreiben geht nicht: Sein Handy lädt beim nächsten Speichern den alten Stand wieder hoch. Deshalb dieses Verfahren:

1. Portal schickt die Änderung als **Liste kleiner Schritte** („nimm 5 × `medkit`“, „setze XP auf 48200“), nie einen ganzen Spielstand.
2. Server legt eine Kopie des Spielstands an und stellt die Schritte in die Warteschlange des Kontos.
3. **Das Spiel des Spielers führt sie aus**, denn nur das Spiel kennt Raster, Freischaltungen und Folgequests:
   - **im Camp:** sofort, die Anzeige aktualisiert sich.
   - **im Raid:** erst nach dem Raid. So geht kein Raid verloren.
   - **offline:** beim nächsten Start, bevor das Camp erscheint.
4. Danach lädt das Spiel den neuen Stand hoch und meldet das Ergebnis je Schritt.
5. Portal zeigt „wartet“, „erledigt“ oder „teilweise“ (z. B. nur noch 3 von 5 Medkits da).

Ein manipuliertes Handy könnte die Schritte ignorieren. Der Server vergleicht deshalb den nächsten hochgeladenen Stand und meldet Abweichungen. Wirklich erzwingen lässt es sich für Kristalle ab Phase 2, für Coins und Items ab Phase 4. Sperren und Stummschalten wirken immer sofort, weil sie nur der Server braucht.

| Wert | Bearbeiten als | Schutz |
|---|---|---|
| Coins, Kristalle | ± Betrag oder festen Wert | nie unter 0. Gekaufte Kristalle nur mit Rückfrage |
| Item im Lager, Rucksack, Behälter | Menge, Abnutzung, entfernen | Raster bleibt gültig, das macht das Spiel |
| Ausrüstung | ausziehen ins Lager, Abnutzung setzen, entfernen | |
| Level und XP | XP setzen, Level zeigt sich daraus | Anzeige, was sich dadurch öffnet oder schließt |
| Fähigkeiten, Skillbaum, Renown | Wert setzen, Skillbaum zurücksetzen und Punkte erstatten | |
| Gebäude | Stufe 1 bis 10, laufenden Bau fertigstellen | |
| Schmiede, Werkbank | Auftrag fertigstellen oder abbrechen mit Erstattung | |
| Händler | Rang setzen, Nachschub auslösen | |
| Quest | annehmen, als erledigt setzen, zurücksetzen, Flag setzen | Hinweis auf Folgequests |
| Karten | öffnen, schließen | |
| Trophäen, Codex, Erfolge | eintragen, entfernen | |
| Season Pass | Punkte, Premium an | Premium entfernen nur nach Erstattung |
| Schlüssel | geben, Benutzungen setzen, entfernen | |
| Name, Titel | ändern, zurücksetzen | |
| Tutorial | überspringen, neu starten | |
| Wetter, gesuchter Boss, Hitze | setzen | |

**Mehrere Konten auf einmal** geht für alles in dieser Tabelle, aber mit Vorschau und Verzögerung (Plan 3, Sicherheit).

## Konto

- **Nachricht schreiben:** als Post oder, wenn online, als Banner. Antworten kann der Spieler nur mit festen Knöpfen („Danke“, „Problem besteht noch“), bis es einen Support-Chat mit Moderation gibt.
- **Wiederherstellen:** Liste der Kopien (7 Tage, vor jedem Eingriff, vor jeder Wiederherstellung) mit Level, Coins, Raids, dazu ein Vergleich „was ändert sich“. Käufe nach dieser Kopie bleiben erhalten.
- **Sperren:** Grund, Dauer, Text für den Spieler. Stufen: Verwarnung, 1 Tag, 7 Tage, dauerhaft. Aufheben jederzeit.
- **Stummschalten:** Chat aus, Spiel geht weiter.
- **Abmelden erzwingen:** alle Sitzungen beenden.
- **Tester-Marke:** darf in der Wartung spielen und sieht Funktionen, die noch aus sind.
- **Gerät gewechselt, Konto verloren:** Konto mit neuer Anmeldung verknüpfen, nur nach Nachweis (Kaufbeleg, Spielercode, Name, ungefährer Stand).
- **Daten exportieren, Konto löschen** (Datenschutz, Plan 8).

## Auffällige Konten

Das Portal meldet, entscheidet aber nichts allein. Auslöser zum Start: mehr Coins in einer Stunde als die beste Karte hergibt, Item mit einer Menge weit über dem Üblichen, Level-Sprung ohne Raids, Raid unter 60 s mit voller Beute, viele Konten auf einem Gerät.
