# Plan 3: Admin-Portal

**Ziel:** Eine Webseite, auf der Orhan alles über Spieler sieht und handeln kann.
**Braucht:** Phase 1 und 2. Teil B wächst mit Phase 4 und 6.

## Seiten

### 1. Übersicht
Jetzt online, davon im Raid und im Camp · Spieler heute, neue Spieler, Rückkehrer · Käufe und geschätzter Umsatz · beliebteste Karten, Todesrate · Warnungen (Serverfehler, abgelehnte Käufe, letzte Sicherung).

### 2. Live
Liste aller Spieler online: Name, ID, Level, **was er gerade tut** („Raid · Rust Harbor · seit 4 Min.“, „Camp“, „Shop“), Plattform, Version. Aktualisiert sich selbst. Klick öffnet den Spieler.

### 3. Spieler suchen
Nach Name, Spieler-ID, Konto-ID oder Transaktions-ID eines Kaufs. Filter: Level, zuletzt online, hat gekauft, gesperrt.

### 4. Spielerseite

| Reiter | Inhalt |
|---|---|
| Überblick | Status, Level, Coins, Kristalle, Spielzeit, Raids, erstellt, zuletzt online, Notizen |
| Inventar | Lager, Kisten, Rucksack, sicherer Behälter, Ausrüstung, Schlüssel, mit Bild und Seltenheit |
| Basis | Gebäude mit Stufe, Karte von oben |
| Käufe | Datum, Produkt, Status, Transaktions-ID, Erstattung |
| Verlauf | jede Bewegung von Kristallen und Coins mit Grund |
| Raids | letzte 50: Karte, Ergebnis, Dauer, Kills, Beute |
| Sozial | Freunde, Clan, Meldungen (ab Phase 5 und 6) |
| Admin-Aktionen | was wir an diesem Konto getan haben |

**Aktionen:** Belohnung schicken · Nachricht schreiben · Kristalle oder Coins abziehen · Item wegnehmen (ab Phase 4) · Spielstand von einem früheren Tag wiederherstellen · Name zurücksetzen · Chat stummschalten · sperren und entsperren · Daten exportieren · Konto löschen.

### 5. Post
- Empfänger: **ein Spieler, Liste, Gruppe oder alle**. Gruppe z. B. Level, zuletzt online, Plattform, Sprache.
- Betreff, Text, Anhänge aus einer Suche mit Bildern (nur gültige IDs).
- Startzeit, Ablaufdatum, „auch für neue Spieler“ ja oder nein.
- Vorschau wie im Spiel, geschätzte Empfängerzahl, Testversand an eigenes Konto.
- Nach dem Senden: gelesen, abgeholt. **Zurückziehen** stoppt weitere Abholungen, holt aber nichts zurück.

### 6. Weitere
Käufe gesamt · Meldungen und Chat (Phase 6) · Clans (Phase 6) · Wartungsmodus, Mindestversion, Funktionsschalter · Protokoll · Admin-Nutzer.

## Aufbau

- `Multiplayer/admin/`: eine TypeScript-Webanwendung, ein Container auf demselben Server.
- Liest und handelt **nur über eigene Admin-RPCs** in Nakama (`admin_*`), mit dem geheimen `http_key` von Server zu Server. Nie direkt in Nakama-Tabellen schreiben.
- Admin-RPCs lehnen jeden Aufruf ab, der von einem Spielerkonto kommt.
- Auswertungen kommen aus einer eigenen Ereignistabelle, nicht aus Live-Abfragen über alle Spielstände.
- Itemnamen und Bilder aus dem Export von Phase 2.

**Online-Status:** Das Spiel meldet jeden Wechsel (`presence_set`: Zustand, Karte, seit wann) über die offene Verbindung. Der Server hält ihn in einem Nakama-Stream. Bricht die Verbindung ab, verschwindet der Spieler von selbst. Nichts davon in die Datenbank schreiben. Grenze: Wer ohne Netz raidet, erscheint offline.

**Belohnungen gehen immer als Post**, nie direkt ins Inventar. Das funktioniert auch bei vollem Lager und mitten im Raid.

## Rollen

| Rolle | darf |
|---|---|
| Besitzer | alles, Admins verwalten |
| Support | ansehen, Nachricht, Belohnung bis Tageslimit, wiederherstellen |
| Moderation | Meldungen, stummschalten, Namen zurücksetzen. Kein Geld, keine Käufe |
| Nur lesen | ansehen |

## Sicherheit

- Portal **nicht offen im Internet**: Zugang über privates Netz (z. B. Tailscale) oder vorgeschaltete Anmeldung. Geht auch vom Handy.
- Eigene Anmeldung mit Passkey oder Passwort plus Code-App. Kein gemeinsames Konto.
- **Protokoll für jede Aktion:** wer, wann, wen, vorher, nachher, Pflichtfeld „Grund“. Das Portal kann das Protokoll nicht löschen.
- Belohnung an alle oder über Limit: Vorschau, Zahl der Empfänger eintippen, 5 Minuten Verzögerung zum Abbrechen.
- Obergrenzen je Aktion auf dem **Server**, nicht nur im Browser. Ein Tippfehler darf nicht jedem Spieler eine Million Kristalle geben.
- Private Chats nur sichtbar, wenn sie gemeldet wurden.

## Aufgaben

**Teil A, direkt nach Phase 2**
- [ ] **1.** Admin-RPCs mit Rechteprüfung und Protokoll. *Test:* jede Rolle gegen jede Aktion, Aufruf vom Spielerkonto abgelehnt.
- [ ] **2.** Anmeldung mit zweitem Faktor, Rollen, privater Zugang.
- [ ] **3.** `presence_set` im Spiel (Camp, Raid mit Karte, Shop) und Live-Seite. *Test:* App abschießen, Spieler verschwindet nach kurzer Zeit.
- [ ] **4.** Suche und Spielerseite: Überblick, Käufe, Verlauf, Inventar.
- [ ] **5.** Post an einen Spieler, dann an Gruppe und alle, mit Vorschau und Rückzug.
- [ ] **6.** Wartungsmodus, Mindestversion, Funktionsschalter.
- [ ] **7.** Spielstand wiederherstellen. Vorher wird der aktuelle Stand gesichert, das Spiel lädt danach neu.

**Teil B, später**
- [ ] **8.** Ereignistabelle und Übersicht mit Verläufen.
- [ ] **9.** Item wegnehmen und Raid-Reiter (nach Phase 4).
- [ ] **10.** Meldungen, Chat, Clans (mit Phase 6).

## Abnahme

- Spieler geht in den Raid: in höchstens 5 s im Portal sichtbar.
- Belohnung an einen Spieler: kommt im laufenden Spiel an, lässt sich genau einmal abholen, steht im Verlauf und im Protokoll.
- Brief an alle mit 1000 Testkonten: jeder bekommt ihn einmal, später erstellte Konten nur, wenn so eingestellt.
- Rolle „Moderation“ kann auch per direktem Aufruf keine Kristalle vergeben.

## Fallen

- **Spielstand ändern, während der Spieler spielt:** Sein Handy überschreibt die Änderung. Deshalb Post für Geschenke und erzwungenes Neuladen beim Wiederherstellen.
- **Umsatz im Portal ist eine Schätzung.** Gültig sind nur die Berichte von Apple und Google (Steuern, Gebühren, Wechselkurse).
- **Brief an alle nicht je Spieler kopieren.** Einmal speichern, beim Abholen je Spieler vermerken.
