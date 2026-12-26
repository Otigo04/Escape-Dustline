# Plan 7: Koop-Raid zu dritt

**Ziel:** Bis zu 3 Freunde oder Clan-Mitglieder spielen einen Raid zusammen.
**Braucht:** Phase 5. **Größtes Risiko im ganzen Vorhaben:** erst Prototyp, dann Entscheidung.

## Startcheck (Code-Stand 24.12.2026)

| Fund | Folge |
|---|---|
| `RaidManager` hat einen Spieler, ein Inventar, eine Ausrüstung, ein Ergebnis | in Raid und Spieler aufteilen |
| `RaidManager.Instance` in 59 Dateien | alte Zugriffe bleiben als „lokaler Spieler“, Schritt für Schritt umstellen |
| 16-mal `FindAnyObjectByType<PlayerController>` | jede Stelle: lokal (Optik) oder alle Spieler (Logik)? |
| `GearEffects` ist statisch und liest die eine Ausrüstung | je Spieler rechnen |
| `RangedEnemy.FindPlayer()` nimmt den nächsten lebenden `Team.Player` | funktioniert schon mit mehreren |
| `RangedEnemy.OnDamaged` sucht nach einem Treffer den **nächsten** Spieler | muss der Schütze sein |
| Bosse gehen über `Health.Active` | Flächenschaden trifft schon mehrere |
| `UnityEngine.Random` und Co. in 82 Dateien | nach Logik und Optik sortieren |
| `RaidInventoryScreen.Pause` setzt `Time.timeScale = 0`, `FxHost` nutzt Zeitlupe bei Treffern | im Koop aus |
| Leiche bekommt `LootContainer` per `AddComponent` | Netzwerk-Komponenten gehen so nicht, siehe „Raid-Funk“ |

## Technik

Überholt, siehe „Leitung über Nakama“:

- **Netcode for GameObjects.** 3.x bringt das Entities-Paket mit (größerer Build, längere Bauzeit). Zuerst 2.13.x mit der dann aktuellen Unity-Version testen. Läuft es und wird noch gepflegt, das nehmen.
- **Unity Relay** mit DTLS verbindet die Handys. Anmeldung bei Unity anonym, echte Identität bleibt Nakama.
- **Lobby läuft über Nakama** (Party: einladen, bereit). Erst wenn alle bereit sind, legt der Host die Relay-Verbindung an und schickt den Code über die Party. So greift die 60-s-Grenze für wartende Hosts nicht.

### Leitung über Nakama (Stand 26.12.2026, ersetzt Netcode und Unity Relay)

Kein Unity-Konto, keine laufenden Kosten. Der Server (`server/src/coop.ts`) kennt nur Plätze und leitet weiter, der Host entscheidet das Spiel.

| RPC | rein | raus | Fehler |
|---|---|---|---|
| `coop_create` | `map, version` | `id`. Ein alter Raid des Hosts wird geschlossen | `BAD_INPUT` |
| `coop_invite` | `id, userId` | – | `NOT_FOUND`, `SELF`, `NOT_ALLOWED`, `FULL`, `ALREADY` (sitzt schon), `STARTED` |
| `coop_list` | – | `invites: [{ id, map, version, host, players, until }]`, `host` wie in `friends_list` | – |
| `coop_decline` | `id` | – | – |

**Socket:** `wss://<Host>/ws?format=json&status=false&token=<Token aus der Anmeldung>`. Offen sind nur `match_join`, `match_leave`, `match_data_send`, `ping`.

- Beitreten: `{"cid":"1","match_join":{"match_id":"<id>","metadata":{"version":"0.8.0"}}}`. Ablehnung im Fehlertext: `VERSION, NOT_ALLOWED, FULL, STARTED, CLOSED, BANNED, OTHER_DEVICE, MAINTENANCE`. Auch der Host tritt bei, spätestens 30 s nach `coop_create`.
- Senden: `{"match_data_send":{"match_id":"<id>","op_code":"7","data":"<Base64>","reliable":true}}`. Es kommt als `match_data` mit denselben Feldern an, `op_code` ist ein Text.
- Op 1 bis 99: erstes Byte beim Senden das Ziel (255 alle anderen, sonst Platz 0 bis 2), beim Empfang der Platz des Absenders. Reihenfolge je Absender bleibt.
- Op 100 (Server): `{ map, started, you, players: [{ slot, userId, name, code, level, here }] }` bei jeder Änderung. Op 101 (Host): Raid beginnt. Op 102 (Server): `{ reason: "HOST_LEFT" | "CLOSED" }`.
- Leitung gerissen: Platz bleibt 60 s, beim Host 15 s. Mit `match_leave` gegangen: Platz sofort frei, beim Host endet der Raid sofort.
- Grenzen: 8 KB Daten je Nachricht und 60 je Sekunde und Spieler, mehr wird verworfen. Über 16 KB JSON trennt Nakama die Leitung.
- Ein Neustart von Nakama beendet alle Raids (Op 102 `CLOSED`, wenn er geordnet ist).
- Gemessen auf dem Server: 25 ms im Mittel, 34 ms bei 95 % (Takt 30 je Sekunde). Dazu kommt der Weg von und zu beiden Handys.

### Wer entscheidet was

| Sache | Entscheidet | Warum |
|---|---|---|
| eigene Bewegung, Ausweichen | jedes Handy selbst | muss sich sofort anfühlen |
| eigener Schuss trifft Gegner | Schütze meldet, Host prüft grob und zieht Leben ab | sonst schießt man ständig daneben |
| **Gegner trifft Spieler** | **Handy des Getroffenen** | sonst stirbt man trotz rechtzeitigem Ausweichen |
| Gegner-KI, Bosse, Beute, Türen, Ereignisse | Host | eine Wahrheit |
| Funken, Geräusche, Tiere, Wetter-Optik | jeder selbst | muss nicht gleich sein |

Man vertraut damit den Mitspielern. In Ordnung, weil nur Freunde und Clan mitspielen und es kein PvP gibt.

### Raid-Funk: ein Netzwerkobjekt statt hunderter
Kisten, Türen, Fässer und Maschinen werden **keine** eigenen Netzwerkobjekte. Alle laden dieselbe Szene, also bekommt jedes Ding beim Start eine feste Nummer (Szenenpfad, sortiert). Ein einziges Objekt `RaidNet` verschickt Ereignisse: „Kiste 41 offen, Inhalt …“, „Tür 7 auf“. Der Host schickt eine Prüfsumme aller Nummern; passt sie nicht, startet der Raid nicht.

Echte Netzwerkobjekte sind nur **Spieler, Gegner und Bosse**.

### Gleiche Welt auf allen Handys
- Der Host würfelt alles, was zählt (Lager, Schlüsselräume, Kisteninhalt, Varianten), und schickt **Ergebnisse**, nicht nur einen Startwert.
- Ein gemeinsamer Startwert reicht nur für Deko ohne Einfluss.

## Spielregeln (Vorschlag, Orhan entscheidet)

| Thema | Vorschlag |
|---|---|
| Start | Host wählt Karte. Alle müssen sie freigeschaltet haben |
| Pause | keine. Inventar offen heißt: man steht ungeschützt da |
| Am Boden | 30 s, Mitspieler belebt in 4 s wieder, mit 30 % Leben. Danach tot und zuschauen |
| Allein übrig | am Boden = tot |
| Beute | gemeinsame Kisten, wer zuerst kommt. Mehr Items je Kiste bei mehr Spielern |
| Boss-Trophäe | für jeden einzeln gewürfelt |
| Extraktion | jeder für sich. Host bleibt danach als Zuschauer, bis alle fertig sind |
| Schwierigkeit | Gegnerleben ×1,6 bei 2 und ×2,2 bei 3 Spielern, Schaden gleich |
| Kills für Quests | zählen für alle in 40 m Umkreis |
| Beschuss untereinander | aus |
| Tutorial, Arena | nur solo |

### Verbindung weg

| Fall | Verhalten |
|---|---|
| Mitspieler weg | Figur bleibt 60 s verwundbar stehen, Wiedereinstieg möglich. Danach Tod |
| **Host weg** | Raid endet. Die anderen behalten, **was sie mitgebracht haben**, ohne neue Beute. Für den Host zählt es als Tod |
| App im Hintergrund | Warnung vorher, nach etwa 10 s trennt Relay |

Kein automatischer Host-Wechsel: Der gesamte Zustand von KI, Bossen und Karte müsste umziehen. Aufwand steht in keinem Verhältnis.

## Etappe A: Umbau ohne Netzwerk
Hilft auch dem Solo-Spiel und ist einzeln veröffentlichbar.

- [ ] **1.** `RaidPlayer` je Spieler (Health, Inventar, Ausrüstung, Safe, Buffs, Kills, Ergebnis) und `RaidPlayers` (`All`, `Local`, `Nearest(pos)`). `RaidManager.Player` zeigt auf `Local`.
- [ ] **2.** `GearEffects`, `KillCredit`, `RaidThreat` und Lärm je Spieler.
- [ ] **3.** Alle 16 Spielersuchen und 59 `RaidManager`-Dateien einordnen: lokal, alle, nächster.
- [ ] **4.** Zufall trennen, zählender Zufall über eine übergebene Quelle.
- [ ] **5.** Test mit zwei Spielern in einer Szene, ohne Netz: Gegner wechseln Ziele, zwei Inventare, einer stirbt, Raid läuft weiter.
- [ ] *Abnahme:* Solo spielt sich unverändert, alle Tests grün.

## Etappe B: Prototyp
**Eine Karte (Valeria), normale Gegner, kein Boss, keine Ereignisse.**

- [ ] **6.** Netcode und Relay im Projekt, Verbindung zweier Handys im Mobilfunk.
- [ ] **7.** Spieler sehen sich: Bewegung, Zielen, Schießen, Ausweichen, Waffe, Aussehen.
- [ ] **8.** Gegner auf dem Host, Kopien ohne KI auf den anderen.
- [ ] **9.** Treffer nach der Tabelle oben. Test mit 150 ms künstlicher Verzögerung.
- [ ] **10.** `RaidNet` mit Kisten, Türen, Bodenbeute. Zwei greifen gleichzeitig zu: nur einer bekommt es.
- [ ] **11.** Am Boden, Wiederbeleben, Tod, Extraktion, Ergebnis je Spieler.
- [ ] **12.** Abbruch: Mitspieler weg, Host weg, Wiedereinstieg.

### Entscheidung: weiter oder stoppen

| Messung | Ziel |
|---|---|
| 3 echte Handys, eines im Mobilfunk, 20 Minuten | kein Absturz, keine verschobene Welt |
| Host auf POCO X3 | mindestens 30 Bilder/s |
| Daten je Spieler | unter 20 KB/s |
| Hitze und Akku beim Host | kein Drosseln in 20 Minuten |
| Ausweichen bei 150 ms | fühlt sich fair an (Orhans Urteil) |
| **Spaß** | die Tester wollen sofort noch einen Raid |

Scheitert es an Leistung oder Verbindung, sind die Auswege: nur 2 Spieler, kleine Koop-Karten oder ein Wellenmodus. Clans, Freunde und Chat hängen **nicht** davon ab.

## Etappe C: Ausbau, erst nach „weiter“

- [ ] **13.** Lobby im Spiel, Einladung aus Freundesliste und Clan-Chat.
- [ ] **14.** Quests, Pass, Aufträge, Meisterschaft im Koop.
- [ ] **15.** Schlüsselräume, Festungen, Lager, Nacht, Ereignisse von Valeria.
- [ ] **16.** Karten einzeln, einfachste zuerst. Jede mit eigener Abnahme. Bis dahin nur solo wählbar. Karten mit Fahrzeugen, Zügen und Booten (Depot, Harbor) zuletzt.
- [ ] **17.** Bosse einzeln: Angriff als Ereignis (Art, Startzeit, Ort, Ziel), jedes Handy spielt ihn ab.
- [ ] **18.** Server prüft Koop-Ergebnisse (Plan 4, Teil E): gleiche Raid-ID, Beute aller zusammen glaubwürdig.

## Fallen

- **Beute verdoppeln:** Item ablegen, Verbindung kappen, wieder einsteigen. Jedes Item hat genau einen Besitzer, der Host führt Buch.
- **Absichtlich trennen, um den Tod zu vermeiden:** zählt nach 60 s als Tod.
- **Verschiedene Versionen:** Lobby lässt nur gleiche App- und Datenversion zusammen.
- **Laufende Kosten:** Relay ab 50 gleichzeitigen Spielern im Monatsschnitt. Kostengrenze und Warnung einstellen.
