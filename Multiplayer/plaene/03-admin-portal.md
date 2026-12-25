# Plan 3: Admin-Portal

**Ziel:** Eine Webseite (PC und Handy), auf der Orhan **alles sieht und alles steuern kann**: Spieler, Inventare, Geld, Post, Events, Raids, Loot, Wetter, Shop, Wartung.
**Braucht:** Phase 1. Kristalle und Käufe sauber erst ab Phase 2, einzelne Items ganz sicher erst ab Phase 4 (bis dahin über den Umweg in 03a).
**Stand:** 25.12.2026, nur Planung. Gebaut wird, wenn der V-Server steht.

| Datei | Inhalt |
|---|---|
| **03-admin-portal.md** (diese) | Überblick, Seiten, Rollen, Sicherheit, Aufgaben |
| [03a-admin-spieler.md](03a-admin-spieler.md) | Spielerliste, Spielerseite, jedes Feld: sehen, geben, wegnehmen, ändern |
| [03b-admin-spielwelt.md](03b-admin-spielwelt.md) | Events, Raids, Loot, Bosse, Wetter, Quests, Shop, Regeln für alle |
| [03c-admin-schnittstelle.md](03c-admin-schnittstelle.md) | RPCs, Live-Befehle, Tabellen, was das Spiel dafür können muss |

## Wie das Portal etwas ändert: vier Wege

Alles im Portal läuft über einen dieser Wege. Mehr braucht es nicht, und jede neue Funktion gehört zu genau einem.

| Weg | Wofür | Wann es wirkt | Beispiel |
|---|---|---|---|
| **1. Post** | etwas geben, etwas sagen | sofort, auch wenn der Spieler offline ist oder das Lager voll ist | 200 Kristalle an einen Spieler, Neujahrsgeschenk an alle |
| **2. Regeln** | Zahlen des Spiels für alle oder eine Gruppe | beim nächsten Raid oder Start, ohne App-Update | Boss-Chance 40 % → 100 % am Wochenende |
| **3. Live-Befehl** | jetzt in ein laufendes Spiel eingreifen | sofort, nur solange der Spieler verbunden ist | „Armored Train“ im laufenden Raid starten |
| **4. Konto-Eingriff** | Spielstand ändern, wegnehmen, wiederherstellen, sperren | sobald der Spieler im Camp ist oder das Spiel startet | 5 Medkits entfernen, Level auf 20 setzen |

**Reihenfolge der Wahl:** Geht es per Post, dann per Post. Weg 4 ist der gefährlichste, weil er einen Spielstand verändert.

### Grenze, die man kennen muss

Der Raid läuft auf dem **Handy des Spielers**, nicht auf dem Server. Daraus folgt:

- Das Portal sieht vom Raid, was das Handy meldet (Karte, Zeit, Kills, Inhalt des Rucksacks, Position als Punkt auf der Karte). Kein Live-Video.
- Ein Live-Befehl kommt nur an, wenn der Spieler verbunden ist. Wer im Funkloch raidet, bekommt ihn nicht. Das Portal zeigt „zugestellt“, „ausgeführt“ oder „nicht erreichbar“, nie einfach „OK“.
- Ein manipuliertes Handy kann Meldungen fälschen. Sichere Zahlen sind nur die, die der Server selbst führt (ab Phase 2 Kristalle, ab Phase 4 Coins und Items).

## Seiten

### 1. Übersicht
- **Jetzt:** online gesamt, im Camp, im Raid (je Karte), im Shop.
- **Heute und Verlauf (7, 30, 90 Tage):** aktive Spieler, neue Spieler, Rückkehrer nach 1, 7 und 30 Tagen, Raids, Todesrate, Spielzeit.
- **Wirtschaft:** Coins und Kristalle, die heute entstanden und verschwunden sind, nach Grund. Käufe und geschätzter Umsatz.
- **Läuft gerade:** aktive Events, geänderte Regeln, geplante Post, Wartung. Jede Zeile mit „Beenden“.
- **Warnungen:** Serverfehler, abgelehnte Käufe, Sicherung fehlt, auffällige Konten, ungewöhnlich viele Geschenke.

### 2. Live
Liste aller verbundenen Spieler, aktualisiert sich selbst:

| Spalte | Beispiel |
|---|---|
| Name und Code | `Mika #K7M2XP` |
| Level | 23 |
| Was gerade | „Raid · Blackpine Forest · 7:42 · 4 Kills“, „Camp · Schmiede“, „Shop“ |
| Leben, Rucksackwert | 62 / 100 · 1.840 Coins |
| Version, Plattform | 0.7.0 · Android |

Filter nach Karte, Level, Version. Klick öffnet die Spielerseite. Mehrere anhaken: Nachricht, Geschenk oder Live-Befehl an die Auswahl.

### 3. Spieler
Suche nach Name, Spielercode, Konto-ID, Transaktions-ID. Filter: Level, Coins, Kristalle, zuletzt online, Spielzeit, hat gekauft, gesperrt, Version, besitzt Item X. Sortierbar, Export als CSV. Einzelheiten in [03a](03a-admin-spieler.md).

### 4. Post
- Empfänger: **ein Spieler, eine Liste, eine Gruppe (gespeicherter Filter) oder alle.**
- Absender (z. B. „Mara“, „Dustline Team“), Betreff, Text, Anhänge aus einer Suche mit Bildern. Nur gültige IDs aus dem Item-Export.
- Startzeit, Ablaufdatum, „auch für Konten, die später entstehen“ ja/nein.
- Vorschau wie im Spiel, geschätzte Empfängerzahl und **Gesamtwert** („1.240 Spieler × 50 = 62.000 Kristalle“), Testversand an das eigene Konto.
- Vorlagen: Entschuldigung nach Ausfall, Update-Notizen, Feiertag, Dank fürs Melden.
- Danach: zugestellt, gelesen, abgeholt. **Zurückziehen** stoppt weitere Abholungen, holt aber nichts zurück.

Das Format gibt es im Spiel schon: `MailMessage` in `Mail/MailData.cs` (Anhänge, Ablauf, `announcement`, jede ID nur einmal zustellbar).

### 5. Durchsage
Banner im laufenden Spiel an alle, eine Karte oder eine Auswahl, höchstens 90 Zeichen. Im Kampf wartet das Banner, bis 5 s Ruhe ist. Für „Server startet in 10 Minuten neu“ gibt es einen Knopf mit Countdown.

### 6. Events, Raids, Regeln
Kalender mit allen geplanten und laufenden Änderungen, Regel-Editor, Live-Steuerung eines Raids. Einzelheiten in [03b](03b-admin-spielwelt.md).

### 7. Shop
Angebote an und aus, Zeitfenster, Rabatt auf Kisten, Reihenfolge. **Echtgeldpreise ändern nur Apple und Google**, nicht das Portal. Chancen der Kisten sind im Portal nur lesbar, weil das Spiel sie vor dem Kauf anzeigen muss. Eine Änderung geht als neue Fassung über den Export aus Unity.

### 8. Käufe
Alle Käufe mit Status, Transaktions-ID, Spieler, Erstattung. „Kauf nicht angekommen“: Beleg erneut prüfen, nachbuchen.

### 9. Meldungen und Chat (Phase 6), Clans (Phase 6)
Gemeldete Nachrichten mit Umfeld, stummschalten, Name zurücksetzen, Clan auflösen oder Leitung übertragen.

### 10. Betrieb
Wartungsmodus (Text, Startzeit, Ausnahme für Testkonten) · Mindestversion · Funktionsschalter (an, aus, nur Tester, Prozent der Spieler) · Serverzustand · letzte Sicherung.

### 11. Protokoll und Admins
Jede Aktion mit Suche und Filter, Rückgängig-Knopf wo möglich. Admins anlegen, Rolle ändern, Zugang sofort entziehen.

## Rollen

| Aktion | Besitzer | Support | Moderation | Nur lesen |
|---|---|---|---|---|
| Spieler ansehen | ja | ja | ohne Käufe | ja |
| Nachricht an einen Spieler | ja | ja | ja | nein |
| Geschenk an einen Spieler | ja | bis Tageslimit | nein | nein |
| Wegnehmen, Werte setzen | ja | nein | nein | nein |
| Spielstand wiederherstellen | ja | ja | nein | nein |
| Stummschalten, Name zurücksetzen | ja | ja | ja | nein |
| Sperren | ja | bis 7 Tage | bis 7 Tage | nein |
| Post an Gruppe oder alle | ja | nein | nein | nein |
| Events, Regeln, Shop, Wartung | ja | nein | nein | nein |
| Live-Befehle | ja | nein | nein | nein |
| Konto löschen, Admins verwalten | ja | nein | nein | nein |

Zum Start gibt es nur den Besitzer. Die Rollen werden trotzdem von Anfang an geprüft, weil Nachrüsten Lücken lässt.

## Sicherheit

Dieses Portal kann das ganze Spiel zerstören. Es ist das lohnendste Ziel für einen Angreifer.

- **Nicht offen im Internet:** Zugang nur über ein privates Netz (z. B. Tailscale, geht auch vom Handy) oder eine vorgeschaltete Anmeldung.
- Eigene Anmeldung je Person mit Passkey oder Passwort plus Code-App. Sitzung endet nach 12 Stunden.
- **Rechte und Grenzen prüft der Server**, nicht der Browser. Admin-RPCs lehnen jeden Aufruf von einem Spielerkonto ab.
- **Protokoll für jede Aktion:** wer, wann, wen, vorher, nachher, Pflichtfeld „Grund“. Das Portal kann das Protokoll nicht löschen.
- **Obergrenzen je Aktion.** Startwerte: 5.000 Kristalle oder 500.000 Coins an einen Spieler, 500 Kristalle je Spieler bei Post an alle. Höher nur nach Änderung der Grenze, die selbst im Protokoll steht.
- **Große Aktionen** (alle Spieler, Regeln, Wegnehmen bei mehr als einem Konto): Vorschau, Empfängerzahl eintippen, 5 Minuten Verzögerung mit „Abbrechen“.
- **Vor jedem Konto-Eingriff** legt der Server eine Kopie des Spielstands an. „Rückgängig“ spielt sie zurück.
- Private Chats sind nur sichtbar, wenn sie gemeldet wurden.
- Datenschutzerklärung muss nennen, dass Admins Spielerdaten einsehen (Plan 8).

## Aufbau

- `Multiplayer/admin/`: eine TypeScript-Webanwendung, ein Container auf demselben Server.
- Liest und handelt **nur über eigene Admin-RPCs** in Nakama (`admin_*`) mit dem geheimen `http_key` von Server zu Server. Nie direkt in Nakama-Tabellen schreiben.
- Auswertungen kommen aus einer eigenen Ereignistabelle, nicht aus Live-Abfragen über alle Spielstände.
- Itemnamen, Bilder, Karten, Events und Grenzen der Regeln kommen aus dem **Export aus Unity**. Nichts davon wird im Portal von Hand gepflegt, sonst fehlt nach jedem Update etwas.

## Aufgaben

**Teil A: sehen und helfen (nach Phase 1 und 2)**
- [ ] **1.** Export aus Unity (`tools/`): Items mit Bild, Karten, Events, Kisten, Quests, Gebäude, Kosmetik, Regeln mit Standardwert und Grenzen. *Test:* jede ID aus den Katalogen steht im Export.
- [x] **2.** Admin-RPCs mit Rechteprüfung, Grenzen und Protokoll. *Test:* jede Rolle gegen jede Aktion, Aufruf vom Spielerkonto abgelehnt.
- [x] **3.** Anmeldung mit zweitem Faktor, privater Zugang.
- [ ] **4.** `presence_set` im Spiel (Camp, Raid mit Karte, Shop) und Live-Seite. *Test:* App abschießen, Spieler verschwindet nach kurzer Zeit.
- [ ] **5.** Suche und Spielerseite, nur lesen: Überblick, Inventar, Fortschritt, Käufe, Verlauf.
- [ ] **6.** Post an einen Spieler, dann an Gruppe und alle, mit Vorschau und Rückzug.
- [ ] **7.** Wartungsmodus, Mindestversion, Funktionsschalter, Durchsage.
- [x] **8.** Spielstand wiederherstellen.

**Teil B: steuern**
- [ ] **9.** `GameRules` im Spiel: eine Klasse, aus der alle Stellen ihre Zahl lesen (Liste in 03b). Ohne Server gelten die heutigen Werte. *Test:* ohne Regeln verhält sich das Spiel genau wie vorher.
- [ ] **10.** Regel-Editor mit Zeitfenster, Zielgruppe, Vorschau, Rücknahme.
- [ ] **11.** Event-Kalender mit fertigen Vorlagen (Boss-Wochenende, Doppel-XP, Sturmwoche).
- [ ] **12.** Live-Befehle in einen Raid, zuerst Events und Durchsage, dann Wetter, Gegner, Uhr.
- [ ] **13.** Konto-Eingriff in Schritten: Items wegnehmen, Werte setzen (03a).

**Teil C: später**
- [ ] **14.** Ereignistabelle und Übersicht mit Verläufen, auffällige Konten.
- [ ] **15.** Raid-Reiter mit Karte und Weg des Spielers.
- [ ] **16.** Meldungen, Chat, Clans (mit Phase 6), Koop-Raids (mit Phase 7).

## Abnahme

- Spieler geht in den Raid: in höchstens 5 s im Portal sichtbar.
- Belohnung an einen Spieler: kommt im laufenden Spiel an, lässt sich genau einmal abholen, steht im Verlauf und im Protokoll.
- Brief an alle mit 1000 Testkonten: jeder bekommt ihn einmal, später erstellte Konten nur, wenn so eingestellt.
- Event im laufenden Raid eines Testkontos starten: läuft in höchstens 3 s, Portal zeigt „ausgeführt“.
- Regel „Boss-Chance 100 %“ für eine Stunde: neue Raids haben jeden Boss, nach der Stunde gilt wieder 40 %, ohne dass jemand etwas tut.
- Item wegnehmen, während der Spieler im Raid ist: kein Fortschritt des Raids geht verloren, das Item ist danach weg.
- Rolle „Moderation“ kann auch per direktem Aufruf keine Kristalle vergeben.

## Fallen

- **Spielstand ändern, während der Spieler spielt:** Sein Handy überschreibt die Änderung. Deshalb Post für Geschenke und die Schritte aus 03a für alles andere (03a).
- **Regel mit Tippfehler:** Boss-Chance `40` statt `0.4`. Jede Regel hat Unter- und Obergrenze, das Spiel prüft sie noch einmal selbst.
- **Regel ohne Ende:** Jede Änderung braucht ein Enddatum oder ein bewusstes „dauerhaft“.
- **Umsatz im Portal ist eine Schätzung.** Gültig sind nur die Berichte von Apple und Google.
- **Brief an alle nicht je Spieler kopieren.** Einmal speichern, beim Abholen je Spieler vermerken.
- **Alte App-Versionen** kennen neue Items, Regeln und Befehle nicht. Unbekanntes wird übersprungen und gemeldet, nie geraten.
