# Dustline-Server

Nakama 3.43.1 und PostgreSQL 17.12 in Docker, dazu eigene Module in TypeScript. Regeln: `../plaene/00-architektur.md`.

| Datei | Zweck |
|---|---|
| `src/rules.ts` | reine Regeln ohne Nakama |
| `src/hooks.ts` | Gast-Anmeldung; alles andere ist für Clients gesperrt |
| `src/session.ts` | wer ruft an: aktives Gerät, Wartung, Tempolimits. Jede RPC beginnt mit `enter()` |
| `src/hello.ts` | RPC `hello` |
| `src/save.ts` | `save_get`, `save_put`, Verlauf |
| `src/profile.ts`, `src/presence.ts`, `src/friends.ts` | Name, Online-Status, Freunde |
| `proxy/` | Caddy: TLS und die Liste erlaubter Adressen, ausliefern mit `./deploy.sh proxy` |
| `src/main.ts` | meldet alles bei Nakama an. Keine Schleifen: Nakama liest die Namen aus dem Quelltext |
| `setup.sh` | legt auf dem Server einmalig `.env` mit frischen Schlüsseln an |
| `deploy.sh` | vom Entwicklungsrechner: übertragen, bauen, starten, testen |
| `src/admin.ts`, `src/service.ts` | RPCs des Admin-Portals mit Rechten und Protokoll; Wartung, Mindestversion, Schalter |
| `src/clans.ts`, `src/chat.ts`, `src/words.ts` | Clans, Chat, Meldungen und Wortfilter (Vertrag in Plan 6) |
| `src/bugs.ts` | Bug-Reports aus dem Spiel mit Bild; Bilder gehen 30 Tage nach dem Schließen, spätestens nach 90 Tagen |
| `src/trade.ts` | Angebote der Händler: Liste fürs Spiel, ändern und auffüllen im Portal |
| `src/coop.ts` | Koop-Raids: Einladung, Plätze, Weiterleiten der Nachrichten (Vertrag in Plan 7) |
| `src/suspects.ts` | Markiert Spielstände, die auf einmal viel zu viel enthalten. Sperrt nie selbst |
| `src/moderation.ts` | Meldungen, Stummschalten, Clans im Portal |
| `src/account.ts` | Konto löschen: 14 Tage Bedenkzeit, dann räumt der nächtliche Lauf (`backup.sh`) alles weg |
| `src/base.ts` | was ein Besucher vom Camp sieht |
| `src/mail.ts` | Post an Spieler. Zugestellt und abgeholt steht nur im Spielstand, der Server liest es dort ab |
| `src/edits.ts` | Spielstand im Portal ändern, Notizen, Admins, Laufband, Tageszahlen |
| `src/items.ts` | was es im Spiel gibt. Erzeugt von `../admin/export.py`, nach neuen Items oder Karten neu ausführen |
| `pc/` | tägliche Kopie der Sicherung auf Orhans PC: `einrichten.ps1` legt die Windows-Aufgabe „Dustline Sicherung“ an, sie holt mittags die neueste nach `Dokumente\Dustline-Sicherung` und löscht danach die alte |
| `backup.sh` | nächtliche Sicherung auf demselben Server, 14 Tage |
| `test.sh` | Tests gegen die laufende Umgebung, läuft auf dem Server |

## Benutzen

SSH-Ziel `dustline` in `~/.ssh/config` anlegen, dann:

- Regeln testen: `npm ci --ignore-scripts && npm test`
- Ausliefern: `./deploy.sh dev`. Das spielt alles zuerst in die eigene Umgebung `test` und führt dort alle Tests aus. Nur wenn sie grün sind, kommt es nach `dev`, wo Freunde mit echten Spielständen spielen; davor wird die Datenbank gesichert. `./deploy.sh test` lässt `dev` in Ruhe.
- Logs: `ssh dustline "cd /opt/dustline/dev && docker compose logs -f nakama"`
- Konsole und API vom eigenen Rechner: `ssh -N -L 7350:127.0.0.1:7350 -L 7351:127.0.0.1:7351 dustline`, dann `http://localhost:7351`. Zugang steht in `/opt/dustline/dev/.env`.

## Beachten

- `.env` liegt nur auf dem Server, nie in Git. Wird sie gelöscht, passt das Datenbank-Passwort nicht mehr zu den Daten.
- Ports sind an `127.0.0.1` gebunden. Docker umgeht die Firewall, deshalb nie `0.0.0.0` eintragen.
- Der Spielercode ist der Nakama-Username (ohne `#`), so ist er in der Datenbank eindeutig.
- Braucht eine Phase eine gesperrte Funktion, wird sie in `main.ts` bewusst geöffnet und der Test in `integration.test.mjs` angepasst.
- Bei neuer Nakama-Version die Liste der Hooks mit `server/runtime_javascript_init.go` vergleichen: Die Typen von 1.50.0 weichen vom Server ab.
- `/v2/iap/purchase/{provider}` und `/v2/iap/subscription/{provider}` haben in 3.43.1 keinen Hook für JavaScript. Ohne Provider-Modul lehnen sie alles ab, und der Proxy lässt sie nicht durch.
- Neue öffentliche Adresse gebraucht: in `proxy/Caddyfile` eintragen. Aufrufe mit `http_key` kommen von außen nie durch.
- Öffentlicher Name steht in `/opt/dustline/proxy/.env`. Bis zur eigenen Domain ist es der Hostname des Anbieters. Mit Domain nur dort ändern, den alten Namen für alte App-Versionen eine Weile mitführen.
- Hochgeladene Spielstände: die letzten 20 `opId` je Spieler werden gemerkt, statt aller aus 7 Tagen. Eine ältere bekommt `CONFLICT`, zählt also nie doppelt.
- Online ist, wer sich in den letzten 150 s mit `hello` oder `presence_set` gemeldet hat. Das Spiel wiederholt `presence_set` etwa jede Minute.
- Tempolimits je Minute: 60 Anmeldungen je IP-Adresse, 240 Aufrufe je Konto. Darüber HTTP 429.
- `src/presence.ts` rechnet das Level mit derselben Kurve wie `PlayerProfile`. `src/edits.ts` kennt dazu die Kurve der Fähigkeiten und die höchsten Händler-Ränge, `../admin/public/player.js` beide Kurven für die Anzeige. Ändert sich das im Spiel, dort nachziehen.

## Fehlt noch

Eigene Domain, Sicherung bei einem anderen Anbieter, Überwachung, staging, Konto verknüpfen.
