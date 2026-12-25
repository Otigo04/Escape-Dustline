# Dustline-Server

Nakama 3.43.1 und PostgreSQL 17.12 in Docker, dazu eigene Module in TypeScript. Regeln: `../plaene/00-architektur.md`.

| Datei | Zweck |
|---|---|
| `src/rules.ts` | reine Regeln ohne Nakama |
| `src/hooks.ts` | Gast-Anmeldung; alles andere ist für Clients gesperrt |
| `src/hello.ts` | RPC `hello` |
| `src/main.ts` | meldet alles bei Nakama an. Keine Schleifen: Nakama liest die Namen aus dem Quelltext |
| `setup.sh` | legt auf dem Server einmalig `.env` mit frischen Schlüsseln an |
| `deploy.sh` | vom Entwicklungsrechner: übertragen, bauen, starten, testen |
| `test.sh` | Tests gegen die laufende Umgebung, läuft auf dem Server |

## Benutzen

SSH-Ziel `dustline` in `~/.ssh/config` anlegen, dann:

- Regeln testen: `npm ci --ignore-scripts && npm test`
- Ausliefern: `./deploy.sh dev`
- Logs: `ssh dustline "cd /opt/dustline/dev && docker compose logs -f nakama"`
- Konsole und API vom eigenen Rechner: `ssh -N -L 7350:127.0.0.1:7350 -L 7351:127.0.0.1:7351 dustline`, dann `http://localhost:7351`. Zugang steht in `/opt/dustline/dev/.env`.

## Beachten

- `.env` liegt nur auf dem Server, nie in Git. Wird sie gelöscht, passt das Datenbank-Passwort nicht mehr zu den Daten.
- Ports sind an `127.0.0.1` gebunden. Docker umgeht die Firewall, deshalb nie `0.0.0.0` eintragen.
- Der Spielercode ist der Nakama-Username (ohne `#`), so ist er in der Datenbank eindeutig.
- Braucht eine Phase eine gesperrte Funktion, wird sie in `main.ts` bewusst geöffnet und der Test in `integration.test.mjs` angepasst.
- Bei neuer Nakama-Version die Liste der Hooks mit `server/runtime_javascript_init.go` vergleichen: Die Typen von 1.50.0 weichen vom Server ab.
- `/v2/iap/purchase/{provider}` und `/v2/iap/subscription/{provider}` haben in 3.43.1 keinen Hook für JavaScript. Ohne Provider-Modul lehnen sie alles ab, der TLS-Proxy soll sie zusätzlich sperren.

## Fehlt noch

Domain und TLS (Caddy), Sicherung bei einem anderen Anbieter, Überwachung, staging, Tempolimits für die Anmeldung.
