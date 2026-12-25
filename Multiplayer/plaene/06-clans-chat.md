# Plan 6: Clans und Chat

**Ziel:** Clans wie in Clash of Clans, Clan-Chat und Global-Chat, von Anfang an moderierbar.
**Braucht:** Phase 5 und Portal-Teil A.

## Clans

| | Platzhalter |
|---|---|
| Größe | 30 (Nakama-Standard wäre 100) |
| Gründen | ab Level 8, kostet Coins |
| Name, Kürzel | 3 bis 20 Zeichen, eindeutig, Wortfilter; Kürzel 2 bis 4 |
| Beschreibung | bis 200 Zeichen, Wortfilter |
| Wappen | Form, Symbol, 2 Farben aus fester Auswahl. **Keine eigenen Bilder** |
| Beitritt | offen, auf Anfrage, nur Einladung; dazu Mindestlevel und Sprache |

**Rollen** auf Nakama-Rollen: Superadmin = **Leader**, Admin = **Co-Leader**, Mitglied = **Member**.

| | Leader | Co-Leader | Member |
|---|---|---|---|
| Chat, einladen | ja | ja | ja |
| Anfragen annehmen, Mitglieder entfernen | ja | ja | – |
| Beschreibung, Wappen, Beitritt | ja | ja | – |
| Rollen vergeben, Clan auflösen | ja | – | – |

- Leader geht: Rolle geht an den dienstältesten Co-Leader, sonst Mitglied. Letzter geht: Clan wird aufgelöst.
- Leader 30 Tage weg: Co-Leader kann übernehmen.
- Nach dem Verlassen 1 Stunde Wartezeit bis zum nächsten Clan.
- Clan-Seite: Mitgliederliste mit Level, Rolle, online, Besuchen. Suche nach Name, Vorschläge nach Sprache und Level.
- **Nicht im ersten Schritt:** Clan-Kriege, Clan-Kasse, Spenden, Clan-Ränge. Spenden erst nach Phase 4 Teil D, sonst lassen sich Items verdoppeln.

## Chat

| Kanal | Regeln |
|---|---|
| Clan | alle Mitglieder, Verlauf 30 Tage |
| Global | nach Sprache getrennt (Start: Deutsch, Englisch, Türkisch), ab Level 5, Verlauf 24 Stunden |
| Direkt | nicht im ersten Schritt, schwerer zu moderieren |

- Bei vielen Spielern Global in Räume von etwa 200 aufteilen, sonst kann niemand mitlesen.
- Nur Text und feste Emotes. **Links und Telefonnummern werden blockiert.**
- Höchstens 200 Zeichen, eine Nachricht alle 3 s, keine Wiederholungen.
- Besondere Nachrichten: „ist beigetreten“, „lädt zum Raid ein“ mit Knopf (Phase 7).
- Jede Nachricht läuft über den Hook `ChannelMessageSend` auf dem Server: Stummschaltung → Tempo → Länge → Links → Wortfilter → senden.

## Moderation (Pflicht für die Stores)

Apple 1.2 verlangt Filter, Meldefunktion mit zügiger Reaktion, Blockieren und veröffentlichte Kontaktdaten. Google verlangt Melden, Blockieren und die Zustimmung zu Regeln, bevor jemand etwas schreibt.

- [ ] Vor der ersten Nachricht: Chat-Regeln annehmen.
- [ ] Lange auf eine Nachricht drücken: **Melden, Blockieren, Stummschalten**. Auch für Spielernamen, Clannamen und Beschreibungen.
- [ ] Eine Meldung speichert die Nachricht mit 10 davor und danach, auch wenn sie später gelöscht wird.
- [ ] Portal: Warteschlange, Schwerstes zuerst, Aktionen Löschen, Verwarnen, Stumm (1 h, 24 h, 7 Tage, dauerhaft), Sperren. Der Betroffene erfährt Grund und Dauer und kann widersprechen.
- [ ] Mehrere Meldungen verschiedener Spieler verstecken die Nachricht automatisch, bis jemand sie prüft.
- [ ] Chat in Einstellungen komplett abschaltbar. Schalter im Portal, um Global sofort für alle auszumachen.
- [ ] Kinder: Altersfrage und Standard „Global aus“ für Jüngere, mit Rechtsberatung klären.

**Ehrlich:** Der Global-Chat ist technisch leicht, aber dauerhafte tägliche Arbeit. Empfehlung: **erst Clan-Chat veröffentlichen, Global erst, wenn jemand täglich Meldungen prüft.**

## Vertrag (Server gebaut)

Umschlag wie überall: `{opId, clientVersion, data}`. Code: `src/clans.ts`, `src/chat.ts`, Tests: `test/clans.test.mjs`.

**Clan.** Alle Änderungen antworten wie `clan_get`:
`{ clan, role, members[], requests[], invites[], asked[], waitUntil }`

- `clan`: `id, name, tag, description, badge, join, minLevel, language, members, maxMembers`. Ohne Clan ist `clan.id` leer.
- `role`: `leader`, `co`, `member` oder leer. `members[]`: wie ein Eintrag der Freundesliste, dazu `role, since`.
- `requests[]`: wer beitreten will (nur für Leader und Co-Leader). `asked[]`: Clans, bei denen ich angefragt habe. `invites[]`: `{ clan, by }`.
- `badge`: `"Form-Symbol-Farbe1-Farbe2"`, vier Zahlen 0 bis 99, Bedeutung bestimmt das Spiel. `join`: `open`, `request`, `invite`. `language`: `en`, `de`, `tr`. `tag`: 2 bis 4 Zeichen A-Z, 0-9.

| RPC | rein | Fehler |
|---|---|---|
| `clan_get` | – | |
| `clan_find` | `text` (Name oder Kürzel), leer: Vorschläge nach `language` | antwortet `{ clans[] }` |
| `clan_show` | `id` | `NOT_FOUND`; antwortet `{ clan, members[] }` ohne Online-Status |
| `clan_create` | `name, tag, description, badge, join, minLevel, language` | `LEVEL` (unter 8), `NAME_REJECTED`, `NAME_TAKEN`, `TAG_TAKEN`, `ALREADY`, `WAIT` |
| `clan_join` | `id` | `CLOSED`, `LEVEL`, `FULL`, `ALREADY`, `WAIT`, `TOO_MANY` (5 offene Anfragen) |
| `clan_cancel` | `id` | zieht Anfrage zurück oder lehnt Einladung ab |
| `clan_answer` | `userId, accept` | `NOT_FOUND`, `FULL` |
| `clan_invite` | `userId` oder `code` | `NOT_FOUND`, `ALREADY`, `FULL`, `TOO_MANY` |
| `clan_role` | `userId, role` | `role: leader` übergibt die Leitung |
| `clan_kick` | `userId` | nur niedrigerer Rang |
| `clan_edit` | wie `clan_create` ohne `name, tag` | `NAME_REJECTED` |
| `clan_leave`, `clan_dissolve` | – | |
| `clan_claim` | – | `WAIT`: Leader war in den letzten 30 Tagen da |

Fehlt das Recht: `NOT_ALLOWED`. `BUSY`: gleich noch einmal versuchen. Die Gründungskosten zieht das Spiel nach `ok` selbst ab, bis Coins auf dem Server liegen (Plan 4).

**Chat.** `channel`: `clan`, `en`, `de`, `tr`.

| RPC | rein | Fehler |
|---|---|---|
| `chat_list` | `channel, after` oder `before` | `CHAT_OFF`, `NOT_FOUND` (kein Clan) |
| `chat_send` | `channel, text, after` | `RULES`, `MUTED`, `LEVEL` (Global ab 5), `SLOW` (3 s), `REPEAT`, `LINK`, `WORDS`, `BAD_INPUT` |
| `chat_rules` | `accept: true` | vor der ersten Nachricht |
| `report` | `kind` (`message`, `player`, `clan`), `id`, `reason`, `note` (Begründung, freiwillig, bis 300 Zeichen) | `SELF`, `NOT_FOUND` |

- Beide Chat-RPCs antworten `{ messages[], cursor, rules, mutedUntil, muteText }`. `cursor` beim nächsten Mal als `after` schicken. Ältere: `before` = `created` der ältesten.
- Nachricht: `id, at, created, updated, userId, code, name, level, kind, text, by, hidden, gone`. **Nach `id` zusammenführen**: Eine Nachricht kann doppelt kommen oder später `hidden` oder `gone` werden.
- `kind`: `text`, sonst eine Clan-Meldung ohne Text: `joined`, `left`, `kicked`, `role_leader`, `role_co`, `role_member` (`by`: wer es war).
- `text` ist fremder Text und kann `<` enthalten: Textfeld **ohne Rich Text**.
- Abfragen: alle 3 s bei offenem Chat, sonst höchstens alle 30 s. Ein Konto darf 240 Aufrufe je Minute.
- `reason`: `threat, sexual, hate, insult, contact, cheating, spam, other`.
- Schalter im Portal: `clan_chat` (Standard an), `global_chat` (Standard aus).

**Bug-Reports.** `bug_report`, geht auch ohne Clan und Chat. Kommt im Portal unter Meldungen an.

| Feld | Inhalt |
|---|---|
| `id` | GUID, vom Spiel einmal je Report erzeugt. Beim Nachsenden dieselbe: doppelt kommt nichts an |
| `note` | was der Spieler schreibt, darf leer sein |
| `text` | der ganze Text von `BugReportText.Build`, bis 40 000 Zeichen |
| `picture` | JPEG als Base64, bis 800 000 Zeichen (rund 600 KB), kein PNG. Lange Seite höchstens 1280, Qualität 75. Leer: ohne Bild |
| `map` | Name der Karte, `Camp` oder leer |
| `crash` | `true` für den Bericht nach einem Absturz |
| `at` | Unix-Sekunden, wann er entstand |

Fehler: `BAD_INPUT`, `TOO_BIG` (ohne Bild noch einmal senden), `LIMIT` (20 in 24 Stunden, später noch einmal). Ohne Netz aufheben und beim nächsten Start senden.

## Aufgaben

- [x] **1.** Clan-RPCs (gründen, suchen, beitreten, Anfrage, Rolle, entfernen, verlassen, auflösen). *Tests:* jede Rolle gegen jede Aktion, zwei Beitritte auf den letzten Platz, Leader geht.
- [ ] **2.** Clan-Fenster: ohne Clan (suchen, gründen), mit Clan (Mitglieder, Chat, Einstellungen).
- [x] **3.** Chat-Hook mit allen Prüfungen, Wortfilter Deutsch, Englisch, Türkisch mit üblichen Umgehungen (`sch3isse`, Leerzeichen).
- [ ] **4.** Chat-Oberfläche: neue Nachrichten, Nachladen, Tastatur im Querformat.
- [ ] **5.** Moderation im Spiel und im Portal.
- [x] **6.** Täglicher Lauf, der alte Nachrichten löscht.
- [ ] **7.** Clan-Chat veröffentlichen, Global getrennt schaltbar.

## Abnahme

- Drei Handys: Clan gründen, beitreten, schreiben, befördern, entfernen.
- Entfernter Spieler liest und schreibt sofort nicht mehr.
- Meldung bis Stummschaltung im Portal in unter einer Minute, wirkt sofort.
- 200 simulierte Schreiber in einem Raum ohne Ruckeln auf dem POCO X3.
