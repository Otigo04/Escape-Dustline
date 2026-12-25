# Plan 1: Server, Konto, Cloud-Spielstand

**Ziel:** Jeder Spieler hat ein Konto. Der Spielstand liegt auf dem Server und überlebt Löschen und Handywechsel.
**Nicht dabei:** Schutz vor manipulierten Spielständen (kommt in Phase 2 und 4).

## Startcheck (Code-Stand 24.12.2026)

- `Save/GameSession.cs`: `Use(state, service)`, `Flush()`, `SaveNow()`, `Hold(bool)`. Während eines Raids wird nicht gespeichert.
- `Save/SaveService.cs`: schreibt `save.json` (etwa 30 KB) über eine Temp-Datei.
- `Save/SaveData.cs`: `version`, `raidInProgress`, Regel „Felder nur ergänzen“.
- `Pass/LiveClock.cs`: nimmt die Uhr als Parameter, geht nie rückwärts.

## Aufbau

**Konto**
- Erster Start: Gast-Konto ohne Eingabe. Eine selbst erzeugte GUID als Geräte-ID, abgelegt in Keychain bzw. Keystore, nicht `deviceUniqueIdentifier`.
- Sichern: **Sign in with Apple** und **Google** verknüpfen. Wer auf iOS Google anbietet, muss eine gleichwertige datensparsame Anmeldung anbieten (Apple-Regel 4.8), Apple-Login erfüllt das.
- Das Spiel erinnert freundlich ans Sichern: nach dem Tutorial, nach Level 5 und **vor dem ersten Kauf**.
- Ist das Apple/Google-Konto schon mit einem anderen Spielstand verknüpft: beide zeigen (Level, Coins, zuletzt gespielt), Spieler wählt, Rückfrage. Nie still überschreiben.
- Name: 3 bis 16 Zeichen, Wortfilter, nicht eindeutig. Dazu ein eindeutiger Spielercode wie `#K7M2XP` für Freunde und Support, sichtbar neben dem Namen und im Character-Fenster. Format und Zeichenvorrat stehen in `Profile/PlayerCode.cs`. Der Server würfelt ihn, prüft die Eindeutigkeit und vergibt ihn einmal fest; das Handy zeigt ihn nur an.

**Spielstand**

| Objekt | Inhalt |
|---|---|
| `save/main` | `{ rev, saveVersion, clientVersion, savedAt, deviceId, json }` |
| `save_history/<Zeit>` | Kopien: je 1 der letzten 7 Tage und 1 vor jeder Wiederherstellung |

- Das Handy schickt `baseRev`. Passt sie nicht zum Server, kommt `CONFLICT`.
- Lokal bleibt `save.json` als Zwischenspeicher mit `rev` und „noch nicht hochgeladen“.
- Hochladen: 10 s nach der letzten Änderung, sofort nach Raid-Ende, Kauf und beim Wechsel in den Hintergrund. Nicht bei jedem Tipp.
- Nur ein Gerät gleichzeitig: Neues Gerät übernimmt, altes zeigt „Auf anderem Gerät angemeldet“.

**RPCs**

Felder stehen in `Assets/_Project/Scripts/Online/Messages.cs`, das Verhalten zeigt `FakeServer` in `FakeBackend.cs`, die Tests dazu sind `OnlineTests`.

| RPC | rein | raus | Fehler |
|---|---|---|---|
| `hello` | `version, platform, deviceId` | `minVersion, maintenance, playerCode, name, features[]` | `BANNED` |
| `save_get` | – | `rev, saveVersion, savedAt, json` (`rev` 0 = noch keiner) | |
| `save_put` | `baseRev, saveVersion, json, replace` | `rev` | `CONFLICT`, `PROGRESS_LOST`, `TOO_BIG`, `BAD_INPUT` |
| `profile_set_name` | `name` | `name` | `NAME_REJECTED` |
| `presence_set` | `state (camp, shop, raid), map` | – | |
| `mail_list` | – | `mails[]` (`MailMessage`: `id, from, subject, body, sentUtc, expiresUtc, announcement, attachments[]`), höchstens 50 | |
| `account_delete` | Bestätigung | Löschtermin | noch nicht im Spiel |

- `hello` macht das Gerät zum aktiven. Jeder andere Aufruf von einem früheren Gerät bekommt `OTHER_DEVICE`. Im Spiel erscheint dann "Playing elsewhere" mit dem Knopf "Play here": neues `hello`, danach `save_get`. Hat das Gerät keine offenen Änderungen, übernimmt es den Serverstand still, sonst fragt es.
- Nach jedem `hello` vergleicht das Spiel die Stände neu, sobald der Spieler im Camp ist. So kommt auch ein im Portal wiederhergestellter Stand an.
- `mail_list` ruft das Spiel nach dem Start und jede Minute im Camp auf. Jede Brief-`id` kommt nur einmal in den Briefkasten und steht danach in `mail.delivered` im Spielstand. Daran erkennt der Server die Zustellung.
- In der Wartung antwortet `hello` normal, mit Text in `maintenance`. Alles andere bekommt `MAINTENANCE`.
- `replace: true` heißt: Der Spieler hat sich bewusst für den Stand auf dem Gerät entschieden. Dann entfällt `PROGRESS_LOST`. `baseRev` muss trotzdem stimmen, der alte Stand geht in den Verlauf.
- Kommt eine Antwort nicht an, erkennt das Spiel seinen eigenen Stand an einem Fingerabdruck (`CloudMark.unanswered`) und meldet keinen falschen Konflikt.

## Verhalten ohne Netz (Annahme Mischform)

| Situation | Verhalten |
|---|---|
| Start ohne Netz | „Keine Verbindung“ mit Wiederholen |
| Netz weg im Camp | Hinweis, Shop und Handel gesperrt, Umsehen geht |
| Netz weg im Solo-Raid | Raid läuft weiter, Ergebnis wird später hochgeladen |
| App im Raid beendet | wie heute: zählt als Tod (`ResolveAbandonedRaid`) |

## Aufgaben

- [x] **0. Vorarbeit im Spiel:** Neuerer Spielstand wird nicht mehr durch das Backup oder ein neues Spiel ersetzt (`SaveService.NewerSave`, `UpdateScreen`). Eine vorgestellte Uhr lässt sich mit Serverzeit zurückholen (`GameState.CorrectClock`). Spielercode vorbereitet, bleibt ohne Server leer.
- [ ] **1. Server in der Cloud:** `Multiplayer/server/` mit Nakama auf **fester Version**, PostgreSQL, TypeScript-Modul, Testlauf. *Fertig, wenn* ein Befehl alles startet und `hello` antwortet.
- [ ] **2. Absichern:** alle Standard-Schlüssel ersetzt (`server_key`, `session.encryption_key`, `session.refresh_encryption_key`, `runtime.http_key`, Konsolen-Passwort), direkte Client-Schreibzugriffe gesperrt. *Fertig, wenn* ein Test zeigt, dass ein normaler Client weder Speicher noch Geldbörse direkt ändern kann.
- [ ] **3. `save_get` / `save_put`** mit `rev`, Größenlimit (Start 512 KB), Verlauf. *Tests:* erster Stand, normaler Stand, veraltete `baseRev`, zwei gleichzeitige, kaputtes JSON, doppelte `opId`.
- [ ] **4. Unity-Grundlage:** `IBackend`, `FakeBackend`, Verbindungszustand und Wiederholen sind gebaut (Tests in `OnlineTests`). `HttpBackend` ist gebaut (Tests in `HttpBackendTests`), am echten Server noch nicht geprüft.
- [ ] **5. Gast-Anmeldung** und Startablauf in der Szene `Boot`. Gebaut gegen den Testserver. Offen: Geräte-ID aus `PlayerPrefs` in Keychain bzw. Keystore legen.
- [ ] **6. Cloud-Spielstand:** gebaut gegen den Testserver, am echten Server zu prüfen. Klasse `CloudSave` neben `SaveService`, `GameSession` bleibt die einzige Tür für das Spiel. *Tests:* offline geändert und später hochgeladen, Konflikt, Absturz zwischen lokal und Server.
- [ ] **7. Übernahme alter Spielstände:** Server leer und lokal vorhanden: hochladen, lokale Kopie als `save.before-online.json` behalten. *Test* mit echten Ständen alter Testversionen.
- [ ] **8. Serverzeit:** nach `hello` und bei jeder Rückkehr in die App `GameState.CorrectClock` aufrufen. Dann alle Stellen umstellen, die heute die Geräteuhr lesen: `BuildingService.Now`, `CraftingService.Now`, `TraderRestock.DeviceNow`, `HubScreen`, `GiftWindow`, `MailWindow`, `UpgradeBars`, `StoreGoods`. Zwischen zwei Abfragen mit `Time.realtimeSinceStartup` weiterzählen. *Fertig, wenn* Uhr vorstellen nichts beschleunigt.
- [ ] **9. Apple und Google verknüpfen**, Konflikt-Fenster, Erinnerungen.
- [ ] **10. Konto löschen** im Spiel (Apple und Google verlangen es) und als Webseite (Google). 14 Tage Bedenkzeit, danach endgültig.
- [ ] **11. Staging-Server**, Sicherung und **einmal geprobte Wiederherstellung** (Plan 8).

## Abnahme

- Handy A spielt, App löschen, neu installieren, anmelden: alles da.
- Handy A und B gleichzeitig: kein Stand geht still verloren.
- Flugmodus im Raid an, Raid beenden, Flugmodus aus: Beute ist auf dem Server.
- Alter Teststand kommt vollständig an.

## Fallen

- **iOS beendet Apps im Hintergrund schnell.** Beim Wechsel erst lokal schreiben, dann hochladen.
- **Neuer Spielstand, alte App:** Ist `saveVersion` höher als bekannt, nicht laden und nicht überschreiben, sondern Update verlangen.
- **Leerer Stand überschreibt vollen Stand:** Server lehnt ab, wenn Fortschritt (`totalXp`, Zahl der Raids) stark fällt, und hebt den Versuch zur Prüfung auf.
- **Gast löscht App:** Konto ist sehr wahrscheinlich verloren. Deshalb die Erinnerung.
