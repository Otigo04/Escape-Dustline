# Admin-Portal

Webseite für Plan 3, bisher Teil A ohne Export: Übersicht, Live, Spieler, Sperren, Spielstand wiederherstellen, Post mit Geschenken, Wartung, Protokoll. Node ohne fremde Pakete.

**Öffnen:** Doppelklick auf `portal-oeffnen.cmd`. Es baut einen Tunnel zum Server auf (SSH-Ziel `dustline`) und öffnet `http://localhost:7360`. Das Portal ist nie aus dem Internet erreichbar.

**Zugang anlegen oder Passwort neu setzen** (Name danach eintippen, Passwort und Code-App folgen):

    ssh -t dustline "cd /opt/dustline/dev && docker compose exec admin node create-admin.ts NAME owner"

Rollen: `owner`, `support`, `moderation`, `read`. `off` entzieht den Zugang sofort.

| Datei | Zweck |
|---|---|
| `server.ts` | Anmeldung, Sitzungen, reicht Aufrufe an Nakama weiter |
| `auth.ts` | Passwort (scrypt) und Code-App (RFC 6238) |
| `nakama.ts` | einzige Stelle mit dem geheimen `http_key` |
| `public/` | Oberfläche. Texte von Spielern nur als Text einsetzen, nie als HTML |

Rechte, Grenzen und Protokoll liegen im Spielserver: `../server/src/admin.ts`. Ausgeliefert wird mit `../server/deploy.sh`, Tests in `../server/test/portal.test.mjs`.
