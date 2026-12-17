# Vertical Slice: kleinster spielbarer Raid

Stand: 2026-12-17 (umgesetzt in Session 3, siehe `docs/session-notes.md`). Grundlage: `docs/Game-Design-Dokument MVP.md` und `docs/session-notes.md`.

## Ziel

Ein kompletter Durchlauf des Core Loops in minimaler Form, spielbar auf dem PC und später auf dem Handy:

1. `Boot` lädt `Base`. In `Base` startet ein Button den Raid.
2. In `Raid` bewegt sich der Spieler, weicht aus, schießt automatisch auf Gegner, sammelt Loot ein und erreicht den Extraktionspunkt.
3. Extraktion sichert den Loot im Lager. Tod verliert das Raid-Inventar (GDD: "Tod: Raid-Inventar geht verloren").
4. Ein Ergebnisbildschirm zeigt, was gesichert oder verloren wurde. Danach zurück in `Base`.

Nicht Ziel: Balance, finale Optik, Audio, Basis-Ausbau, Skills, Shop, Speicherstand auf der Platte.

## Was der Slice enthält

| Baustein | Umfang im Slice | GDD-Bezug |
| --- | --- | --- |
| Lebenspunkte | `Health` mit Team, Schaden, Heilung, Tod. Der Dodge macht 0,3 s unverwundbar. | Dodge: 0,3 s unverwundbar |
| Spieler-Waffe | Auto-Zielen auf nächsten Gegner in Reichweite, Klasse Pistol. Ohne Waffe ließe sich kein Gegner besiegen, deshalb gehört sie zum Slice. | Halb-Action, Auto-Zielen, Waffenklasse Pistol |
| Gegner | Ein Typ: Ranged (Fernkampf A), hält Abstand und schießt mit kurzer Vorwarnzeit. Mehrere Instanzen in der Szene. | Gegnertyp 1: Ranged |
| Loot | `ItemDefinition` (Kategorie, Seltenheit, Stapelgröße), Pickups in der Welt, Drops von Gegnern über eine Loot-Tabelle. | Kategorien, 6 Seltenheiten mit Farben |
| Raid-Inventar | 8 Plätze, stapelbar, voll = nicht aufnehmen. Anzeige im HUD, kein Drag-and-Drop. | 8 Plätze, kein Drag-and-Drop |
| Extraktion | Zone, in der man 3 s stehen bleiben muss, Fortschrittsbalken. | Klarer Extraktionspunkt |
| Raid-Ablauf | `RaidManager` mit den Zuständen Running, Extracted, Dead. | Tod, Extraktion |
| Lager (Session) | `SessionStash` hält gesicherten Loot im Speicher, solange das Spiel läuft. | Container bleibt beim Tod erhalten |
| HUD | Lebensbalken, Inventar-Leiste, Extraktionsfortschritt, Meldungen, Ergebnisbildschirm. | HUD für Mobile (Touch) |
| Base-Minimum | Button "Start Raid" und Anzeige des Lagers. | Loop schließen |

## Bewusst nicht im Slice (spätere Schritte)

- Speicherstand auf der Platte (JSON). Ein Schnitt für später: `SessionStash` hinter einer Schnittstelle halten.
- Container-Upgrade, Versicherung, Raid-Timer von 3 bis 8 Minuten, Lärm, Boss.
- Weitere Gegnertypen, Rifle und Melee, Karten-Layout mit Zonen, Deckung, Navigation um Hindernisse (NavMesh).
- Tap-to-Equip, Ausrüstung, Crafting, Skills, Währungen, Shop.
- Projektil-Pooling (`Instantiate`/`Destroy` reicht für den Slice, Performance-Pass kommt mit dem Android-Build).
- Safe-Area-Anpassung der UI für Notch-Geräte, Audio, Partikel.
- Android- und iOS-Build: Plattformwechsel erst auf Orhans Kommando.

## Architektur

Alles in der Assembly `Dustline` unter `Assets/_Project/Scripts/`:

| Ordner / Namespace | Inhalt |
| --- | --- |
| `Combat` | `Team`, `DamageInfo`, `IInvulnerable`, `Health`, `Projectile`, `WeaponDefinition`, `AutoAimWeapon`, `HitFlash` |
| `Enemies` | `EnemyDefinition`, `RangedEnemy` (Zustände Idle, Engage), `EnemyHealthBar` |
| `Loot` | `Rarity`, `ItemCategory`, `ItemDefinition`, `LootTable`, `Inventory`, `PlayerInventory`, `LootPickup`, `LootDropper`, `SessionStash` |
| `Raid` | `RaidManager`, `ExtractionZone`, `RaidResult` |
| `UI` | `UiFactory`, `RaidHud`, `BaseScreen` |
| `Player` | bestehend. `DodgeAbility` implementiert `IInvulnerable`. |

Daten als ScriptableObjects unter `Assets/_Project/ScriptableObjects/` (`Weapons`, `Enemies`, `Items`, `LootTables`). Alle Werte sind Platzhalter und stehen im Inspector, damit das Balancing später ohne Code geht.

Regeln, damit wenig kaputtgeht:

- Logik ohne Unity-Abhängigkeit (`Inventory`, Schadensberechnung, `LootTable`-Auswahl mit übergebenem Zufallswert) ist so geschrieben, dass sie per EditMode-Test prüfbar ist.
- Treffer laufen über `Health.TakeDamage`. Es gibt keine Physik-Callbacks für Gameplay (Projektile nutzen `SphereCast` pro Frame, Pickups und Zonen prüfen den Abstand). Das ist deterministisch und mit `CharacterController` unkritisch.
- Das Team (`Player`, `Enemy`) verhindert Eigenbeschuss. Tote Objekte nehmen keinen Schaden mehr.
- UI-Texte im Spiel sind Englisch, Code-Kommentare ebenfalls (wie bisher).

## Startwerte (Platzhalter, zum Tunen)

| Wert | Spieler | Gegner Ranged |
| --- | --- | --- |
| Lebenspunkte | 100 | 40 |
| Waffe | Pistol: 12 Schaden, 0,35 s Feuerpause, Reichweite 11 m, Projektil 22 m/s | 8 Schaden, 1,4 s Feuerpause, 0,35 s Vorwarnzeit, Projektil 13 m/s, Streuung 4° |
| Bewegung | 5 m/s (bestehend) | 3,5 m/s, bevorzugter Abstand 6 bis 9 m, Erkennung ab 14 m |
| Loot | Pickup-Radius 1,5 m | Drop: 1 bis 2 Items aus der Tabelle |

Die Zahlen sind so gewählt, dass ein Gegner in etwa 4 Treffern fällt und der Spieler bei Dauerbeschuss durch zwei bis drei Gegner in Bedrängnis kommt, ohne dass der Dodge Pflicht ist.

## Szenen im Slice

- `Base`: Kamera, Licht, Boden (bestehend) plus Bildschirm "Start Raid" und Lageranzeige (`BaseScreen`).
- `Raid`: bestehender Spieler und Kamera, dazu 4 Gegner, 5 Loot-Pickups, eine Extraktionszone, `RaidManager`, `RaidHud`.

## Reihenfolge (jeweils ein Commit, kein Push)

1. Plan (dieses Dokument).
2. Kampf-Grundlage: `Health`, `Team`, `DamageInfo`, `IInvulnerable`, Dodge-Anbindung, Tests.
3. Loot-Daten und Inventar: `ItemDefinition`, `Inventory`, `LootTable`, Tests, Beispiel-Items.
4. Waffe und Projektile: `WeaponDefinition`, `Projectile`, `AutoAimWeapon`, Spieler-Setup.
5. Gegner: `EnemyDefinition`, `RangedEnemy`, Prefab, Drops.
6. Pickups, Extraktion, `RaidManager`, `SessionStash`.
7. HUD, Ergebnisbildschirm, `BaseScreen`.
8. Szenen aufbauen, Play-Mode-Test per Editor-Steuerung, Notes aktualisieren.

## Abnahmekriterien

- Keine Fehler und Warnungen aus dem eigenen Code in der Konsole, EditMode-Tests grün.
- Spieler stirbt nach genug Treffern. Treffer während der 0,3 s Dodge-Unverwundbarkeit wirken nicht.
- Gegner nimmt Schaden, stirbt und lässt Loot fallen. Gegner schießen nicht auf Gegner.
- Pickup füllt das Inventar, bei 8 vollen Plätzen wird nichts aufgenommen und eine Meldung erscheint. Stapel wachsen bis zur Stapelgröße.
- Extraktion braucht 3 s Stehen in der Zone, Verlassen setzt zurück. Danach liegt der Loot im Lager.
- Tod leert das Raid-Inventar, das Lager bleibt unverändert.
- `Boot` → `Base` → `Raid` → Ergebnis → `Base` funktioniert ohne Neustart und der zweite Raid beginnt sauber (keine Reste vom ersten).

## Offene Punkte für Orhan

- Gefühl der Werte (Gegnerdichte, Schaden) nach dem ersten Test.
- Soll der Spieler beim Schießen zum Ziel drehen? Der Slice dreht nur in Laufrichtung (bestehendes Verhalten).
- Ob der Raid-Timer schon in den nächsten Slice soll.
