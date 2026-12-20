# Plan: Basis (Platzieren, Ausbauen, Dekorieren)

Stand: 2026-12-17. Grundlage: `docs/Game-Design-Dokument MVP.md`, `docs/session-notes.md`, `docs/vertical-slice-plan.md`.

## Entscheidung

Orhan hat am 2026-12-17 entschieden: Die Basis ist im MVP frei gestaltbar. Gebäude und Deko werden auf einem Raster platziert, verschoben, gedreht und eingelagert. Das Layout wird gespeichert. Das GDD nennt bisher nur "Basisaufbau im Stil von Clash of Clans", 4 Gebäude mit je 5 Leveln und Kosmetik als Kristalle-Verwendung. Am selben Tag hat Orhan drei Punkte festgelegt:

- Deko ist nur kosmetisch und hat keine Wirkung.
- Baumeister-Limit: zu Beginn 2 gleichzeitige Upgrades (wie bei Clash of Clans). Die Zahl ist ein Datenwert im Spielstand, mehr Baumeister können später dazukommen.
- Die Basis-Oberfläche nutzt UI Toolkit (UXML und USS). Das Raid-HUD bleibt uGUI.

Alles Weitere in diesem Dokument sind Vorschläge von Claude, die Orhan abnehmen oder ändern soll. Zahlen sind Platzhalter bis zum Balancing.

## Warum die Basis jetzt

Der Vertical Slice hat den Raid, aber der Loot im Lager hat keinen Zweck. Ohne Ausgaben (Upgrades, Crafting, Deko) schließt sich der Core Loop nicht, und ohne Speicherstand geht jeder Fortschritt beim Beenden verloren. Beides kommt mit der Basis.

## Ziel der Basis im MVP

1. Der Spieler sieht seine Basis isometrisch, kann die Kamera verschieben und zoomen.
2. Die 4 GDD-Gebäude (Weapon Forge, Armor Forge, Container, Storage) stehen von Anfang an auf dem Grundstück, auf Level 1. Sie lassen sich verschieben und drehen, aber nicht entfernen.
3. Der Spieler kauft Deko mit Coins und stellt sie frei auf das Raster. Deko lässt sich verschieben, drehen und wieder einlagern (kostenlos, der Besitz bleibt).
4. Gebäude werden mit Coins und Rohstoffen aus dem Lager upgegradet (Level 1 bis 5). Ein Upgrade braucht Echtzeit, Kristalle überspringen den Rest (GDD: Timer-Skips). Der Timer läuft auch bei geschlossenem Spiel weiter.
5. Loot lässt sich gegen Coins verkaufen (GDD: Coins aus Verkauf von Loot).
6. Alles (Coins, Kristalle, Lager, Layout, Level, Timer) wird als JSON auf dem Gerät gespeichert.
7. Aus der Basis startet der Raid, nach dem Raid kommt man zurück.

## Nicht im Basis-MVP

- Forschung und Verteidigung (GDD: später).
- Angriffe auf die Basis, Basis-Besuche anderer Spieler, Server-Speicherstand.
- NPCs, Quests, Händler-Sortimente (GDD "Was ein Level bringt"). Die Level schalten im ersten Schritt nur Kapazität und Rezepte frei, NPCs und Quests kommen danach.
- Echtgeld-Käufe (`com.unity.purchasing` ist im Projekt, wird aber nicht angebunden).
- Ausrüstungs-Auswahl vor dem Raid und Crafting-Rezepte im Detail. Dafür gibt es einen eigenen Schritt (B6), weil er Raid und Basis verbindet.

## Festlegungen (Vorschläge)

| Thema | Vorschlag |
| --- | --- |
| Raster | 1 Zelle = 1 m. Grundstück 24 x 24 Zellen. Erweiterbar, das Grundstück ist ein Datenwert. |
| Drehung | 90-Grad-Schritte. Gebäude und Deko haben eine Grundfläche in Zellen (Breite x Tiefe). |
| Gebäude | Weapon Forge 4x4, Armor Forge 4x4, Container 2x2, Storage 3x3. Je eines, nicht entfernbar. |
| Deko | 1x1, 1x2, 2x2 Platzhalter (Kiste, Fass, Zaunstück, Lampe, Zelt). Besitzmenge, Platzieren zählt nur gegen den Besitz. Kosten in Coins, einzelne Stücke in Kristallen (Kosmetik). |
| Upgrade | Kosten in Coins und Rohstoffen, Bauzeit je Level (Platzhalter: 1 min, 5 min, 30 min, 2 h, 8 h; Vorschlag mit Kosten, Level-Toren und Leveln 6 bis 10 als spätere Inhalte: `docs/analyse-progression.md`, Empfehlung F4). Ein Upgrade pro Gebäude gleichzeitig. Insgesamt laufen höchstens so viele Upgrades parallel, wie Baumeister da sind (Start: 2, Orhan 2026-12-17). |
| Timer überspringen | Kristalle, grob proportional zur Restzeit. Der Preis ist ein Platzhalter. |
| Startwerte | Coins 200, Kristalle 20. Platzhalter zum Testen. |
| Item-Verkaufswert | Neues Feld `sellValue` in `ItemDefinition`, nach Seltenheit gestaffelt. |
| Speicherstand | `save.json` in `Application.persistentDataPath`, mit Versionsnummer. Schreiben über Temp-Datei und Umbenennen, dazu eine Sicherung `save.bak`. |
| Uhrzeit | Timer speichern einen UTC-Zeitstempel. Manipulation der Geräteuhr ist bei einem Offline-Spiel akzeptiert. |

## Architektur

Neue Ordner unter `Assets/_Project/Scripts/`, alles in der Assembly `Dustline`.

| Ordner / Namespace | Inhalt |
| --- | --- |
| `Economy` | `Currency` (Coins, Kristalle), `Wallet` (Guthaben, Ausgeben mit Prüfung, Ereignisse), `Cost` (Coins, Kristalle, Rohstoffe) |
| `Save` | `SaveData` (serialisierbare Daten), `SaveService` (Laden, Speichern, Migration), `GameSession` (hält den Spielstand zur Laufzeit, ersetzt `SessionStash` als Eigentümer des Lagers) |
| `BaseBuilding` | `GridPlot`, `PlacementRules`, `BaseLayout` (reines C#, testbar), `BuildingDefinition`, `DecorationDefinition`, `PlacedObjectData`, `BuildingUpgradeState` |
| `BaseBuilding/View` | `BaseWorld` (erzeugt Objekte aus dem Layout), `PlacedObjectView`, `BasePlacementController` (Eingabe, Vorschau), `BaseCameraController` (Pan und Zoom) |
| `UI` | Basis-Oberfläche, siehe Entscheidung zur UI unten |

Daten als ScriptableObjects unter `Assets/_Project/ScriptableObjects/Base/` (`Buildings`, `Decorations`). Werte stehen im Inspector.

Regeln, damit wenig kaputtgeht:

- Das Layout-Modell (`BaseLayout`, `PlacementRules`) ist reines C# ohne Szene. Platzieren, Verschieben, Drehen, Überlappung, Grenzen und Einlagern werden per EditMode-Test geprüft, bevor eine Oberfläche existiert.
- Der Spielstand hat genau einen Eigentümer (`GameSession`). Raid und Basis lesen und schreiben darüber, `SessionStash` entfällt dann. Gespeichert wird nach jeder Änderung mit Entprellung, beim Pausieren der App und beim Beenden (Mobile kann jederzeit beendet werden).
- Zeitabhängiges (Upgrade fertig?) rechnet mit übergebener Uhrzeit, damit Tests ohne Warten laufen.
- Ladefehler (kaputte Datei) fallen auf die Sicherung zurück, danach auf einen neuen Spielstand, mit einer Meldung im Log.

### Entscheidung zur Oberfläche

Die Basis braucht viele Listen und Panels (Shop, Inventar, Gebäudeinfo, Verkauf). Das HUD im Raid bleibt uGUI (Stick und Dodge-Button nutzen `OnScreenStick`). Für die Basis-Oberfläche gilt UI Toolkit (UXML und USS), entschieden von Orhan am 2026-12-17: Layout und Stil lassen sich ohne Code ändern, Scroll-Listen sind eingebaut und skalieren gut auf Tablets. Die Basis-Oberfläche wird schon in B1 auf UI Toolkit umgestellt, damit nichts doppelt gebaut wird.

## Schritte (jeweils ein Commit, kein Push)

| Schritt | Inhalt | Test |
| --- | --- | --- |
| B1 | Wirtschaft und Speicherstand: `Wallet`, `SaveData`, `SaveService`, `GameState`, `GameSession`, `ItemCatalog`, `sellValue`, Raid schreibt in den Spielstand. Basis-Oberfläche in UI Toolkit: Coins und Kristalle, Lager-Liste, Loot verkaufen, Raid starten | EditMode: Speichern und Laden Rundlauf, Wallet-Regeln, Migration, kaputte Datei |
| B2 | Layout-Modell: `GridPlot`, `PlacementRules`, `BaseLayout`, Definitionen, Start-Layout | EditMode: Grenzen, Überlappung, Drehung, Verschieben, Einlagern, Besitzmenge |
| B3 | Basis-Welt: Raster-Boden, Objekte aus dem Layout, Kamera mit Pan und Zoom (Touch und Maus), Platzhalter-Optik | Play Mode: Capture, Kamera-Grenzen |
| B4 | Platzieren und Dekorieren: Shop, Vorschau mit gültig/ungültig, Verschieben, Drehen, Einlagern (Loslassen setzt das Objekt, kein eigener Bestätigen-Knopf; das Speichern des Layouts ist schon in B3 erledigt) | **Fertig.** Play Mode: Ablauf, Neustart behält das Layout |
| B5 | Upgrades: Kosten, Timer, Fertigstellung auch offline, Kristalle überspringen, Gebäudeinfo, Level wirken auf Kapazität (Container, Storage) | EditMode: Timer mit fester Uhrzeit, Kosten, Offline-Fortschritt |
| B6 | Raid-Vorbereitung: Ausrüstung wählen, Weapon Forge stellt Waffen her, Container als sicherer Platz im Raid | wird vor Beginn separat geplant |
| B7 | Deko-Inhalte und Feinschliff | Play Mode |

B1 und B2 sind unabhängig und rein logisch. Sie sind der Teil, bei dem Fehler am teuersten wären (Speicherstand), deshalb zuerst und mit Tests.

## Abnahmekriterien

- Spielstand überlebt das Beenden und Neustarten des Spiels (Coins, Lager, Layout, Gebäude-Level, laufende Timer).
- Ein Objekt lässt sich nur auf freien, gültigen Zellen platzieren. Überlappung und Grundstücksrand werden abgelehnt, die Vorschau zeigt das.
- Gebäude lassen sich nicht entfernen, Deko lässt sich einlagern und erneut platzieren, ohne dass man sie neu kaufen muss.
- Ein Upgrade zieht die Kosten einmal ab, läuft nach der Bauzeit durch (auch wenn das Spiel in der Zeit geschlossen war) und kann mit Kristallen übersprungen werden.
- Kaputte oder fehlende Speicherdatei stürzt das Spiel nicht ab.
- Bedienung mit dem Finger: Kamera verschieben, Zoomen, Objekt ziehen, ohne dass beides sich gegenseitig stört.

## Offene Punkte für Orhan

- Größe des Grundstücks und ob es sich später erweitern lässt (Vorschlag 24 x 24, erweiterbar).
- Ob man Gebäude ganz frei bewegen darf oder ob die Schmieden an feste Bereiche gebunden sind (Vorschlag: frei).
- Verkaufspreise, Deko-Preise, Upgrade-Kosten und Bauzeiten (Platzhalter bis zum Balancing).
- Wie man weitere Baumeister bekommt (Kristalle? Level?), im MVP erst einmal fest 2.

Geklärt am 2026-12-17: Deko nur kosmetisch, Baumeister-Limit 2, UI Toolkit für die Basis.
