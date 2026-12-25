# Plan 3c: Admin-Portal, Schnittstelle

Gehört zu [Plan 3](03-admin-portal.md). Format wie in Plan 0, Abschnitt 5: `{opId, clientVersion, data}` → `{ok, serverTime, data}` oder `{ok:false, code}`. Namen und Felder sind ein Vorschlag, bis der Server sie baut.

## RPCs für das Portal

Jeder Aufruf trägt zusätzlich `admin` (Konto des Admins, vom Portal-Server gesetzt) und `reason`. Alle prüfen Rolle und Grenzen und schreiben ins Protokoll.

| RPC | rein | raus | Fehler |
|---|---|---|---|
| `admin_overview` | Zeitraum | Zahlen der Übersicht | |
| `admin_live_list` | Filter, Seite | Spieler mit Status | |
| `admin_player_find` | Text oder Filter, Seite | Treffer | |
| `admin_player_get` | `userId`, Reiter | Daten des Reiters | `NOT_FOUND` |
| `admin_player_edit` | `userId`, Schritte (unten) | `editId`, `waiting` oder `done` | `BAD_ID`, `LIMIT`, `BUSY` |
| `admin_player_edit_undo` | `editId` | neuer Stand | `TOO_OLD` |
| `admin_save_list` / `admin_save_restore` | `userId`, Kopie | neue `rev` | `NOT_FOUND`, `BUSY` |
| `admin_account_flag` | `userId`, sperren, stumm, Tester, bis wann, Text | Zustand | |
| `admin_account_logout` | `userId` | | |
| `admin_mail_send` | Empfänger, Brief, Start, Ende, `newAccounts` | `mailId`, Empfängerzahl | `BAD_ID`, `LIMIT` |
| `admin_mail_status` / `admin_mail_recall` | `mailId` | zugestellt, gelesen, abgeholt | |
| `admin_broadcast` | Empfänger, Text, Dauer | erreicht | |
| `admin_rules_get` / `admin_rules_set` | Regeln, Zeitfenster, Gruppe | Fassung | `OUT_OF_RANGE`, `CONFLICT` |
| `admin_calendar_*` | Eintrag | Eintrag | `CONFLICT` |
| `admin_command` | `userId` oder Karte, Befehl (unten) | `commandId` | `NOT_IN_RAID`, `OFFLINE` |
| `admin_command_status` | `commandId` | zugestellt, ausgeführt, abgelehnt mit Text | |
| `admin_service` | Wartung, Mindestversion, Schalter | Zustand | |
| `admin_log` | Filter, Seite | Einträge | |

`BUSY` heißt: Für dieses Konto läuft schon ein Eingriff oder eine Wiederherstellung.

### Schritte für `admin_player_edit`

```json
{ "steps": [
  { "do": "coins_add",   "amount": -500 },
  { "do": "item_take",   "id": "medkit", "count": 5, "from": "stash" },
  { "do": "xp_set",      "value": 48200 },
  { "do": "building_set","id": "storage", "level": 6 },
  { "do": "quest_set",   "id": "Q-MAIN-4-03", "state": "done" }
] }
```

Die Schritte wertet **das Spiel** aus (Ablauf in 03a). Ist der Spieler offline, warten sie bis zum nächsten Start und laufen vor dem Camp. Der Server ändert selbst nur, was ihm gehört: Sperren, Post, ab Phase 2 Kristalle, ab Phase 4 Coins und Items.

Das Spiel meldet je Schritt `done`, `partial` (mit Zahl) oder `failed` (mit Grund) und merkt sich die `editId` **im selben Spielstand**, damit nach einem Absturz nichts doppelt wirkt. Vorbild: `SavedMail.delivered`.

## Nachrichten vom Server an das Spiel

Über die offene Verbindung (Nakama-Benachrichtigung oder Stream).

| Nachricht | Inhalt | Was das Spiel tut |
|---|---|---|
| `mail_new` | `mailId` | Post holen, Punkt am Briefkasten |
| `banner` | Text, Dauer, dringend | Banner, im Kampf erst nach 5 s Ruhe, dringend sofort |
| `rules_changed` | Fassung | neue Regeln holen, gelten ab dem nächsten Raid |
| `edit_waiting` | `editId` | im Camp sofort, im Raid danach anwenden |
| `command` | `commandId`, Befehl, Ablaufzeit | `RaidCommands` ausführen, Ergebnis melden |
| `watch` | an, aus | Live-Meldungen alle 2 s starten oder beenden |
| `logout` | Grund | Stand hochladen, zurück zum Startbildschirm |
| `maintenance` | Startzeit, Text | Countdown, neue Raids gesperrt, laufende dürfen zu Ende |

## Nachrichten vom Spiel an den Server

| RPC | Wann | Inhalt |
|---|---|---|
| `presence_set` | bei jedem Wechsel | `camp`, `raid`, `shop`; Karte, seit wann |
| `raid_started` | Beginn | Karte, Seed, Fassung der Regeln, Regeln des Vertrags, Level |
| `raid_finished` | Ende | Ergebnis, Dauer, Kills, Beute, Todesursache, gelaufene Events, Boss da |
| `watch_state` | nur unter `watch` | Position, Leben, Waffe, Rucksack, Gegnerzahl, Phase |
| `command_result` / `edit_result` | nach der Ausführung | Ergebnis je Schritt |

`raid_started` und `raid_finished` werden bei fehlendem Netz gesammelt und nachgereicht. Mit dem Seed lässt sich ein Raid im Editor genau nachstellen (`RaidVariants.ForcedSeed`), das hilft bei Fehlermeldungen.

## Regeln als Dokument

```json
{ "version": 41, "groups": [
  { "id": "all", "rules": { "boss.chance": 0.4 } },
  { "id": "event:boss-weekend", "from": 1798221600, "to": 1798394400,
    "rules": { "boss.chance": 1.0, "loot.bosses.more": 1.15 } }
] }
```

- Der Server rechnet die gültigen Regeln für einen Spieler aus. Das Spiel bekommt nur das Ergebnis mit Ablaufzeit.
- Das Spiel merkt sich den letzten Stand. Ohne Netz gilt er bis zu seiner Ablaufzeit, danach die Werte im Spiel.
- Namen werden nie umbenannt. Unbekannte Namen überspringt das Spiel.
- `GameRules` im Spiel kennt zu jedem Namen Standardwert und Grenzen und schneidet alles außerhalb ab.
- Im Koop gelten die Regeln des Hosts für den Raid.

## Speicher auf dem Server

| Was | Inhalt | Aufheben |
|---|---|---|
| `admin_log` | wer, wann, wen, Aktion, vorher, nachher, Grund | dauerhaft, nur anfügen |
| `admin_edits` | offene und erledigte Schritte je Konto | 1 Jahr |
| `save_history` | Kopien der Spielstände | 7 Tage, vor Eingriffen 30 Tage |
| `rules`, `calendar` | alle Fassungen | dauerhaft |
| `mail_broadcasts`, `mail_claims` | Briefe einmal, Abholungen je Spieler | bis 30 Tage nach Ablauf |
| `events` | Raid-Anfang und -Ende, Käufe, Level | 90 Tage einzeln, danach Tagessummen |
| Online-Status | nur im Arbeitsspeicher | – |

Fristen sind Vorschläge und müssen zur Datenschutzerklärung passen (Plan 8).

## Was im Spiel gebaut werden muss

| Teil | Aufgabe |
|---|---|
| `Online/IBackend` | Verbindung, siehe Plan 0 |
| `Online/PresenceReporter` | Zustand melden |
| `Online/GameRules` | Werte mit Standard und Grenzen, eine Quelle für alle Stellen aus 03b |
| `Online/RaidCommands` | Befehle, gemeinsam mit dem Cheat-Menü |
| `Online/AccountEdits` | Schritte anwenden, `editId` merken |
| `Mail/GameMail` | Briefe vom Server zustellen. `GameMail.Send` gibt es schon |
| Export-Werkzeug | Items, Bilder, Karten, Events, Regeln als JSON |

## Tests

- Jeder Befehl und jeder Schritt zweimal mit derselben ID: wirkt einmal.
- Schritt mit unbekannter ID, negativer und riesiger Zahl: abgelehnt, Rest läuft weiter.
- Absturz direkt nach dem Anwenden: beim nächsten Start nicht noch einmal.
- Regel außerhalb der Grenzen, kaputtes Dokument, abgelaufene Regel ohne Netz: Spiel läuft mit seinen Werten.
- Export enthält jedes Item aus `ItemCatalog`, jede Karte aus `RaidMaps.All`, jedes Event aus `CheatEvents.All`.
