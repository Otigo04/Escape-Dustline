# Dustline Online: Übersicht

Stand 2026-12-24. **Phase 1 läuft** auf dem Branch `online-phase1`. Vorbereitet sind Schutz neuerer Spielstände, korrigierbare Uhr und Spielercode. Ein Server steht noch nicht.

Ziel: Konto und Spielstand auf dem Server, sichere Käufe, Admin-Portal, Freunde, Basisbesuche, Clans, Chat und Raids zu dritt.

## Pläne

| Nr. | Plan | Ergebnis | Braucht | Aufwand |
|---|---|---|---|---|
| 0 | [Architektur](plaene/00-architektur.md) | gemeinsame Regeln für alle Phasen | – | zuerst lesen |
| 1 | [Server, Konto, Cloud-Spielstand](plaene/01-server-konto-spielstand.md) | Handywechsel ohne Verlust | – | mittel |
| 2 | [Bezahlen und Kristalle](plaene/02-bezahlen-kristalle.md) | Käufe geprüft, Kristalle sicher | 1 | mittel |
| 3 | [Admin-Portal](plaene/03-admin-portal.md) | Spieler sehen, suchen, beschenken, anschreiben | 1, 2 | mittel |
| 4 | [Wirtschaft auf dem Server](plaene/04-wirtschaft.md) | Coins, Handel, Bauen, Beute geprüft | 2 | groß |
| 5 | [Freunde und Basisbesuch](plaene/05-freunde-basisbesuch.md) | Freunde adden, Camp besuchen | 1 | mittel |
| 6 | [Clans und Chat](plaene/06-clans-chat.md) | Clans, Clan-Chat, Global-Chat, Moderation | 3, 5 | mittel |
| 7 | [Koop-Raid zu dritt](plaene/07-koop-raid.md) | erst Prototyp, dann Ausbau | 5 | sehr groß, riskant |
| 8 | [Betrieb, Sicherheit, Recht](plaene/08-betrieb-sicherheit-recht.md) | Checklisten vor jedem Start | läuft mit | – |

**Vor dem ersten Echtgeld-Verkauf** müssen Phase 1 und 2, der Kern von Phase 3 und die Checkliste „Vor Echtgeld“ in Plan 8 fertig sein. Der Rest kann danach kommen.

## Entscheidungen

| Thema | Stand |
|---|---|
| Alles läuft über einen Server, auch Käufe | entschieden (Orhan, 24.12.2026) |
| Eigenes Admin-Portal | entschieden (Orhan, 24.12.2026) |
| Raids mit höchstens 3 Spielern | entschieden (Orhan, 24.12.2026) |
| Start mit Phase 1, Reihenfolge: 1, 2, 3 Teil A, 5, 6, 7, 4 | entschieden (Orhan, 24.12.2026) |
| Server in der Cloud, unabhängig von Mac und PC. Jeder Spieler muss sich verbinden | entschieden (Orhan, 24.12.2026) |
| Vorerst kein Docker auf dem Entwicklungsrechner | entschieden (Orhan, 24.12.2026) |
| Spielercode neben dem Namen, Format `#K7M2XP` | entschieden (Orhan, 24.12.2026), Zeichenvorrat von Claude |
| Nakama als Server | Empfehlung, Orhan hat nicht widersprochen |
| **Mischform:** Camp und Shop nur online; ein gestarteter Solo-Raid läuft ohne Netz weiter | entschieden (Orhan, 24.12.2026) |
| **Koop nur mit Freunden und Clan**, keine Suche nach Fremden | entschieden (Orhan, 24.12.2026) |
| Clan-Größe 30, Koop-Regeln, alle Zahlen in den Plänen | Platzhalter |

Passt nicht mehr und muss beim Start geändert werden: GDD („Raids laufen offline“) und `docs/liveops-konzept.md` (offline zuerst). „Kein PvP, keine Ranglisten“ bleibt.

## Jetzt schon beachten, während das Spiel fertig wird

Kostet fast nichts und spart später viel. Es ist kein Auftrag, alten Code umzubauen.

1. **Neuer Raid-Code kennt nicht „den einen Spieler“.** Kein neues `FindAnyObjectByType<PlayerController>()`. Den Spieler übergeben bekommen oder über `Health.Active` gehen.
2. **Logik und Aussehen trennen.** Erst entscheiden („Kiste enthält X“, „Tür geht auf“), dann zeigen. Synchronisiert wird später nur die Entscheidung.
3. **Zufall, der das Spiel verändert, bekommt ein `System.Random` übergeben.** `UnityEngine.Random` nur für Optik.
4. **Zeit für Belohnungen und Wartezeiten nur über eine Stelle**, am besten `LiveClock`. Kein neues `DateTime.UtcNow`.
5. **Geld nur in Service-Klassen buchen** (wie `BuildingService`), nie direkt in einem Fenster.
6. **IDs von Items, Gebäuden, Quests, Kisten und Angeboten nie umbenennen oder neu vergeben.** Sie stehen später in der Datenbank.
7. **Keine neuen `Time.timeScale`-Tricks im Raid.** Zu dritt kann niemand die Zeit anhalten.
8. **Neue Bosse:** Angriffe als klare Zustände mit Startzeit, Ort und Ziel. Das lässt sich übertragen.

## So startest du später

Neue Claude-Session im Projekt öffnen und schreiben:

> Lies `Multiplayer/README.md` und `Multiplayer/plaene/00-architektur.md`. Wir starten Phase 1. Prüfe zuerst den Startcheck im Plan gegen den aktuellen Code, dann schreib den Detailplan und zeig ihn mir, bevor du etwas baust.

Immer nur **eine** Phase auf einmal, jede in eigenem Branch, mit Test auf dem Handy am Ende.

**Warum hier kein fertiger Code steht:** Das Spiel ändert sich bis dahin noch. Die Pläne legen Aufbau, Daten, Schnittstellen, Reihenfolge und Abnahme fest. Den Schritt-für-Schritt-Plan mit Code schreibt Claude direkt vor jeder Phase gegen den dann aktuellen Stand.

## Ordner

```
Multiplayer/
  README.md      diese Datei
  plaene/        die Pläne
  server/        kommt in Phase 1 (Nakama-Module, Docker, Tests)
  admin/         kommt in Phase 3 (Webseite des Portals)
```

Der Spielcode dazu muss in Unity liegen: `Assets/_Project/Scripts/Online/`. Der Ordner hier liegt absichtlich außerhalb von `Assets`, damit Unity den Servercode nicht importiert.
