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

### 2. C3: Ausrüstung im Raid bearbeiten (noch kein Code)
Wunsch: im Rucksack neben dem Inventar das angelegte Gear sehen und ändern; gefundene größere Rucksäcke und Waffen direkt ausrüsten.

Geplanter Weg:
- `RaidManager` bekommt `Gear` (eigene `Equipment`-Kopie, beim ersten Zugriff aus dem Spielstand gefüllt). **Nicht** während des Raids `GameState.Equipment` ändern: `ResizeBackpack` würde Sachen aus dem gepackten Rucksack ins Lager legen und damit verdoppeln.
- Neue reine Logik `RaidGear.Equip(gear, backpack, other, entry)` und `TakeOff(...)`: erst auf `GridInventory.Clone()` probieren (nichts darf verloren gehen), dann auf den echten Grids. Altes Teil in den Rucksack, sonst auf die andere Seite (Boden/Kiste). Rucksack-Wechsel über `Resize`, Überhang auf die andere Seite. Die andere Seite nie mit `CopyFrom` ersetzen (`ContainerLoot` hält Verweise auf die Einträge).
- Waffenwechsel: `PlayerWeapon.Unload()`, Patronen zurück, neue Waffe lädt normal nach. Rüstung: `Health.DamageTakenMultiplier`. Aussehen: `PlayerAvatar` liest dann das Raid-Gear. `RaidHud` (Waffenname, Rüstung) ebenfalls.
- `RaidManager.EndRaid`: Extraktion = zuerst `state.Backpack.TakeAll()`, dann Gear in den Spielstand, dann `kept` (Größe wie der Raid-Rucksack) zurück. Tod = mitgebrachtes Gear bleibt, Gefundenes ist weg, `state.Backpack` behält seine Größe (heute kommt die Größe per `CopyFrom` vom getragenen Grid).
- `InventoryWindow`: Gear-Spalte links, Knopf „Equip“ bzw. „Take off“ (Waffe und Rucksack nur tauschen). Aufrufer: `RaidInventoryScreen` und `ContainerInteraction`.
- Tests: Tausch ohne Verlust, kein Platz = nichts ändert sich, Tod und Extraktion.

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
