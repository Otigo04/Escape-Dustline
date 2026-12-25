# Admin-Portal

Webseite für Plan 3: Weltkarte mit den Spielern, Spielerseite mit Inventar zum Ändern, Post mit Geschenken, Clans, Meldungen, Betrieb, Admins, Protokoll. Node ohne fremde Pakete.

**Öffnen:** Doppelklick auf `portal-oeffnen.cmd`. Es baut einen Tunnel zum Server auf (SSH-Ziel `dustline`) und öffnet `http://localhost:7360`. Das Portal ist nie aus dem Internet erreichbar.

**Zugang anlegen oder Passwort neu setzen** (Name danach eintippen, Passwort und Code-App folgen):

    ssh -t dustline "cd /opt/dustline/dev && docker compose exec admin node create-admin.ts NAME owner"

Rollen: `owner`, `support`, `moderation`, `read`. `off` entzieht den Zugang sofort.

| Datei | Zweck |
|---|---|
| `server.ts` | Anmeldung, Sitzungen, reicht Aufrufe an Nakama weiter |
| `auth.ts` | Passwort (scrypt) und Code-App (RFC 6238) |
| `nakama.ts` | einzige Stelle mit dem geheimen `http_key` |
| `public/` | Oberfläche: `app.js` Rahmen und Anmeldung, `lib.js` Bausteine, `player.js` Spielerseite, `pages.js` alles andere, `letters.js` Briefe und Geschenkauswahl. Texte von Spielern nur als Text einsetzen, nie als HTML |
| `export.py` | holt Bilder, Items, Karten und Schriften aus dem Spiel nach `public/game/` (Python mit Pillow und fontTools). Nach neuen Items ausführen |

**Spielstand ändern:** Änderungen werden gesammelt und gehen zusammen raus. Der Server macht vorher eine Kopie, das Spiel muss sich neu verbinden und holt den neuen Stand. Während eines Raids geht es nicht. Neue Arten von Änderungen: `editStep` in `../server/src/edits.ts`, dazu ein Fall in `edits.test.mjs`.

Rechte, Grenzen und Protokoll liegen im Spielserver: `../server/src/admin.ts`. Ausgeliefert wird mit `../server/deploy.sh`, Tests in `../server/test/portal.test.mjs`.
