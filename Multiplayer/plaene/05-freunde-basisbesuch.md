# Plan 5: Freunde und Basisbesuch

**Ziel:** Freunde hinzufügen, sehen, was sie tun, und ihr Camp besuchen.
**Braucht:** Phase 1.

## Freunde

- Hinzufügen über **Spieler-ID**, Einladungslink oder aus Clan und letztem Koop-Raid. Freie Namenssuche nur mit genauem Treffer, damit niemand Listen abgrast.
- Anfrage, annehmen, ablehnen, entfernen, **blockieren**. Nakama bringt das mit.
- Höchstens 100 Freunde, 20 offene Anfragen (Platzhalter).
- Liste: Name, Level, Bild der Figur, online, „im Raid“, zuletzt gesehen. Knöpfe: Besuchen, später Einladen.
- Einstellung „Online-Status zeigen“. Blockieren wirkt überall: Anfragen, Chat, Besuch, Einladung.

### RPCs

Jeder antwortet mit der ganzen Liste `friends[], incoming[], outgoing[], blocked[]`. Ein Eintrag: `userId, name, code, level, online, presence, lastSeen`. Gebaut in `Online/Friends.cs`, Regeln in `FakeServer`.

| RPC | rein | Fehler |
|---|---|---|
| `friends_list` | – | |
| `friend_add` | `code` (`#K7M2XP`) | `NOT_FOUND`, `SELF`, `ALREADY`, `BLOCKED`, `FULL` |
| `friend_answer` | `userId, accept` | `NOT_FOUND`, `FULL` |
| `friend_remove`, `friend_block`, `friend_unblock` | `userId` | `NOT_FOUND`, `SELF` |

- Haben beide einander angefragt, sind sie sofort Freunde.
- Wer blockiert ist, bekommt `NOT_FOUND`, nicht `BLOCKED`. So erfährt niemand, dass er blockiert wurde.
- Online-Status, Ort und „zuletzt gesehen“ stehen nur bei Freunden, nicht bei Anfragen.

## Basisbesuch

### Daten
`base_public/main` erzeugt der **Server** bei `save_put` aus dem Spielstand. Nur das, was man sehen soll:

```
name, level, title, appearance, equipment (nur Aussehen)
placed, buildings, quarters        Layout und Stufen
updatedAt
```
**Nie dabei:** Lager, Geld, Käufe, Einstellungen, Quests.

RPC `base_get { userId }`: erlaubt für Freunde und Clan-Mitglieder, nicht für Blockierte. Sonst `NOT_FOUND`.
Antwort: `{ userId, name, code, level, updatedAt, json }`. `json` ist ein `SaveData`, in dem nur `version, placed, buildings (id, level), quarters, equipment (slot, itemId), appearance` stehen.
**Gebaut** in `src/base.ts`, etwas einfacher als oben: Der Server nimmt die Felder beim Abruf aus dem Spielstand, eine zweite Kopie `base_public` gibt es nicht.

### Im Spiel
Es gibt schon ein Vorbild: `Cheats/ArenaSession.cs` tauscht den Spielstand gegen eine Wegwerf-Kopie, indem `GameSession.Use(copy)` **ohne** `SaveService` aufgerufen wird. Dann wird garantiert nichts gespeichert. Genauso funktioniert der Besuch:

1. Eigenen Stand sichern (`Flush`, hochladen).
2. Aus `base_public` einen `GameState` bauen, `GameSession.Use(visit)`.
3. Szene `Base` im Besuchsmodus laden.
4. Beim Verlassen eigenen Stand wieder laden.

Damit müssen `BaseWorld`, `HubController` und die anderen Leser von `GameSession.Current` kaum geändert werden.

**Besuchsmodus:** Bauen, Shop, Händler, Post, Lager und Raid-Tor sind aus. Eigene Figur läuft herum, der Besitzer steht als Figur im Camp. Schild „Camp von …“, Knöpfe „Zurück“ und „Gruß schicken“.

**Kein Live-Besuch:** Man sieht den letzten gespeicherten Stand und trifft den Besitzer nicht wirklich. Gemeinsam herumlaufen wäre erst nach Phase 7 sinnvoll.

## Aufgaben

- [x] **1.** Freunde-RPCs und Grenzen. *Tests:* doppelte Anfrage, sich selbst, blockiert, Limit.
- [ ] **2.** Freunde-Fenster im bestehenden Hub-Stil, Anzeige offener Anfragen.
- [x] **3.** `base_public` und `base_get`. *Test:* Antwort enthält kein einziges Feld außerhalb der Liste oben.
- [ ] **4.** `VisitSession` nach dem Muster von `ArenaSession`. *Tests:* Während des Besuchs wird nichts gespeichert und nichts hochgeladen, danach ist der eigene Stand unverändert.
- [ ] **5.** Besuchsmodus der Szene `Base`: alle Fenster und Knöpfe einzeln durchgehen.
- [ ] **6.** Gruß (feste Auswahl, kein freier Text), einmal am Tag je Freund, keine Belohnung mit Geldwert.

## Abnahme

- Zwei Handys werden Freunde und besuchen sich gegenseitig, auch mit voll gebautem Camp.
- App während des Besuchs abschießen: eigener Stand unverändert.
- Ein Freund mit neuerer Version und unbekanntem Gebäude: Besuch geht, das Gebäude fehlt oder ist ein Platzhalter.

## Fallen

- **Größtes Risiko: Besuchsstand landet auf dem eigenen Konto.** `CloudSave` muss `IsVisiting` hart prüfen und zusätzlich die Konto-ID im Stand vergleichen.
- Automatische Dinge im Camp (Tagesbonus, Tutorial, Karawane, Bau fertig) dürfen beim Besuch nicht loslaufen.
