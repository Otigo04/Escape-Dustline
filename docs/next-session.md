# Übergabe: hier weitermachen

Wird nach jedem fertigen Block aktualisiert, committet und gepusht (Wunsch von Orhan: bei Session-Limit geht nichts verloren).
Start in einer neuen Session: pullen, diese Datei lesen, dann `session-notes.md`.

## Stand 19.12., nachts (PC)

Alles geladen, committet und gepusht. Kompiliert fehlerfrei, EditMode-Tests 228/228.

Erledigt: Spielstand-Haken am Player, Fenster ohne Runterscrollen (nur seitlich), Lager mit „dabei“-Anzeige, Verkaufs-Münzen, Schmiede mit Zeit/Sortieren/Abbrechen, Händler-Stufen mit Quests, neue Waffen, kleine eigene Gebäude, dezente Mara-Sätze, Raid-Hinweis weg, Ladebildschirm (immer 3 s, gemaltes Bild), Wald um die Karte, Kamera näher, Raider nur im Bild aktiv, größere Schrift (Bebas Neue), neue Knöpfe, Seltenheits-Rahmen, App-Icon.

## Als Nächstes, in dieser Reihenfolge

### 1. Kurz nachprüfen (nach dem Grafik-Umbau noch nicht angesehen)
- [ ] Raid-HUD, Rucksack im Raid, Tutorial-Fenster: neue Knöpfe und Schrift, nichts überlappt
- [ ] Shop, Look, Charakter, Skills, Tagesbonus, Einstellungen, Raid-Briefing
- [ ] Schmiede und Händler nach der letzten Änderung (Beschreibung nicht mehr abgeschnitten)
- [ ] Tutorial im Camp: Pfeile und Ringe im Bau-Modus überlappen nichts (alter Auftrag, nur zum Teil geprüft)

### 2. C3: Ausrüstung im Raid bearbeiten (gebaut, 19.12. Mac, EditMode-Tests 250/250)
Gebaut nach dem alten Plan: `RaidManager.Gear` (Kopie von `GameState.Equipment`), `RaidManager.Worn` (Raid-Gear oder gespeichertes), `EquipGear`/`TakeOffGear`. Reine Logik in `Raid/RaidGear.cs` (erst auf Klonen probieren, nichts geht verloren, bei „kein Platz“ ändert sich nichts). Extraktion schreibt das Gear in den Spielstand (Rucksack vorher leeren, Größe folgt dem Gear), Tod lässt das mitgebrachte Gear und die alte Rucksackgröße. `PlayerWeapon.ChangeWeapon` gibt die Patronen zurück und lädt im nächsten Frame nach, Rüstung setzt `Health.DamageTakenMultiplier`. `PlayerAvatar` und `RaidHud` lesen das Raid-Gear. `InventoryWindow` hat links die Spalte „Wearing“ (Waffe, Kopf, Körper, Füße, Rucksack) mit Knöpfen „Equip“ und „Take off“ (nur Rüstung, Waffe und Rucksack werden getauscht).

Im Play Mode gesehen: Spalte „Wearing“, Helm und Weste per Skript angelegt, Rüstung 20 %, Rucksack danach leer. **Noch nicht von Hand getestet:** Antippen von „Equip“ und „Take off“ (die Pointer-Simulation traf das Raster nicht), Waffenwechsel mit Schießen danach, Rucksackwechsel im echten Raid, Container-Fenster mit Gear-Spalte, Aussehen der Figur nach dem Wechsel.

Offene Kleinigkeit: abgelegtes mitgebrachtes Gear zählt bei der Extraktion als Beute (`lootValue`, XP).

### 3. C2: Gebäude upgraden
Viel Gold, dazu Voraussetzungen (Anzahl überlebter Raids, erledigte Quests; `Quest`/`QuestKind` aus `TraderRanks.cs` wiederverwenden). Sinnvolle Wirkung: mehr Lagerplatz, schnelleres Craften, höhere Stufen. Speichern in `SaveData`.

## Später (angekündigt, jetzt noch nicht bauen)

- Bauarbeiterhäuser: 2 kann man bauen, weitere kosten Kristalle.
- Munitionsarten wie in Escape from Tarkov (grau = Standard, ungewöhnlich, selten: mehr Schaden).
- Visiere, mit denen man weiter sieht.

## Grafiken

- Neue Bilder legt Orhan in `Icon Dump/ErstellteIcons/` (nicht im Git). Namen nach `Icon Dump/Anforderungen/UI-ANFORDERUNGEN.md`. Eingebaut liegen sie verkleinert in `Assets/_Project/Resources/UI/`.
- Noch ungenutzt: `logo.png` (das Ladebild hat das Logo schon) und `bg_menu.jpeg`.

## Wichtig beim Testen

- Der Haken „komplett neu starten“ steht in den `EditorPrefs` (`Dustline.FreshStart`, am PC an): er löscht den Spielstand bei jedem Play. Vor eigenen Play-Tests den Stand sichern (`%USERPROFILE%\AppData\LocalLow\Otigo\Dustline\save.json` und `save.bak`), Haken aus, danach zurückspielen und wieder an.
- In `Boot.unity` ist die Komponente `FreshStartSwitch` derzeit deaktiviert (Stand aus Orhans Editor).
- Play per Werkzeug nur mit „run in background“, sonst sind die Screenshots veraltet.
- Weitere Stolpersteine: siehe `session-notes.md`.
