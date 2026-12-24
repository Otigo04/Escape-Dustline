# Session-Notes: Dustline

Diese Datei wird am Ende jeder Session aktualisiert. Die nächste Session liest zuerst diese Datei und das Game-Design-Dokument (`docs/Game-Design-Dokument MVP.md`).

## Arbeitsweise (gilt für alle Sessions)

- Sprache der Dokumente: Deutsch. In-Game-Texte: Englisch (siehe Glossar im GDD).
- In Abschnitten arbeiten. Nach jedem abgeschlossenen Abschnitt ein Commit, kein Push.
- Push erst nach ausdrücklicher Abnahme durch Orhan.
- Nur ändern, was im jeweiligen Prompt steht. Keine ungefragte Feature-Umsetzung.
- Repo: https://github.com/Otigo04/Escape-Dustline.git (Branch `main`)

## Aktueller Stand

- Unity-Projekt ist aufgesetzt: Editor 6000.7.1f1 (am PC, Upgrade von 6000.7.0f1 in Session 3, Commit `6013cfc`), Universal Render Pipeline (Vorlage "URP Blank"), Input System, Produktname "Dustline". Projektwurzel = Repo-Wurzel (`Assets/`, `Packages/`, `ProjectSettings/` neben `docs/`).
- Das Projekt lässt sich headless öffnen und importieren (ohne Fehler). Es gibt noch keinen eigenen Code und keine eigene Szene (nur `SampleScene` aus der Vorlage).
- Am PC ist 6000.7.1f1 in `D:\Unity\6000.7.1f1` installiert, mit Android Support, Android SDK/NDK, OpenJDK und iOS Support. Das aktive Build-Target ist trotzdem noch Standalone, der Wechsel auf Android ist noch nicht gemacht. Auf dem Mac fehlen Android/iOS weiterhin.
- Remote `main` ist auf dem Stand von Session 4 (Mac, 2026-12-18), Details im Abschnitt "Stand Session 4" weiter unten.
- Die Unity-AI-Packages `com.unity.ai.assistant` und `com.unity.ai.inference` hat Orhan über das Banner im Editor selbst installiert. Sie sind im Repo, für die CLI-Steuerung aber nicht nötig.
- Editor-Steuerung: Package `com.unity.pipeline` 1.1.0 ist installiert. Die Unity-CLI (`~/.unity/bin/unity`, 1.0.0-beta.13, eingeloggt) steuert den offenen Editor (`unity status`, `unity list`, `unity command ...`, `unity recompile`, `unity test`). Das alte Unity-MCP (`com.unity.ai.assistant`) ist laut Unity veraltet und wurde nicht übernommen. Am PC: Unity CLI 1.3.0 per `winget install Unity.CLI`, Login erledigt, MCP-Server `unity-editor-mcp` per `unity mcp configure claude-code` in der User-Config von Claude Code eingetragen (Tools erscheinen nach Neustart von Claude Code, solange ein Editor mit dem Projekt offen ist).
- PlayerSettings (Mobile) gesetzt: Company `Otigo`, Bundle-ID `com.otigo.dustline` (Android und iOS), nur Querformat, Android Min-API 29 / Target automatisch / IL2CPP / ARM64, iOS Min 16.0 / IL2CPP. Aktives Build-Target ist weiterhin StandaloneOSX, weil Android/iOS-Module fehlen.
- `Raid` enthält einen Testspieler (Kapsel `Player (Placeholder)` mit Blickmarker), Follow-Kamera und einen On-Screen-Stick (unten links). Steuerung: Stick (Maus/Touch), Gamepad, WASD, Pfeiltasten, relativ zur Kamera. Im Play Mode per CLI geprüft: Stick nach oben bewegt die Kapsel diagonal in Kamerarichtung mit 5 m/s, Kamera folgt, keine Konsolenfehler.
- `Boot` lädt per `BootLoader` die Szene `Base` (im Play Mode geprüft). Von `Base` gibt es noch keinen Weg nach `Raid`. Zum Testen `Raid` direkt öffnen.
- Dodge in `Raid`: `DodgeAbility` mit GDD-Werten (0,6 s Bewegung, 0,3 s unverwundbar, 3 s Abklingzeit). Eingabe: Leertaste, Gamepad Süd, Button unten rechts. Im Play Mode per simulierter Taste gemessen: 0,30 s unverwundbar, 0,60 s Bewegung, 5,4 m Strecke, zweiter Druck während der Abklingzeit wird ignoriert. Ablauf der Abklingzeit selbst nicht separat getestet. `IsInvulnerable` ist bereit, es gibt aber noch kein Lebenspunkte-System, das es abfragt.
- Code: `Assets/_Project/Scripts/` mit Assembly Definition `Dustline` (Namespace `Dustline`), `Player/PlayerController.cs`, `Camera/IsometricFollowCamera.cs`.
- Feintuning nach Orhans Test: Kamera steiler und näher am Boden wie bei Escape from Duckov (Pitch 50°, Yaw 45°, Höhe 11,5 bleibt, Position (-6,85 / 11,547 / -6,85)). Steuerung geglättet: Beschleunigung 35 m/s², Bremsen 45 m/s², Totzone 0,1, Drehung 540°/s. Gemessen: 0 auf 5 m/s in ca. 0,15 s, Bremsweg ca. 0,25 m.
- Szenen `Raid` und `Base` haben je eine orthografische isometrische Kamera (Größe 8, Pitch 35,264°, Yaw 45°, Position (-11,547 / 11,547 / -11,547)), ein Directional Light mit weichen Schatten und eine Plane `Ground (Placeholder)` (40 x 40). Kamera per Game-View-Capture mit einem temporären Würfel geprüft. `Boot` ist weiter leer.
- Struktur: `Assets/_Project/{Scripts,Art,Prefabs,Scenes,ScriptableObjects,UI,Audio}`. Szenen `Boot`, `Base`, `Raid` (leer, ohne Kamera und Licht) sind in dieser Reihenfolge im Build. `Assets/Scenes/SampleScene` aus der Vorlage liegt noch im Projekt, ist aber nicht im Build.

## Zuletzt erledigt (Session 3, PC, 2026-12-17)

- Unity-Projekt auf 6000.7.1f1 gehoben (ohne Cloud-Verknüpfung). Unity hat dabei die Xbox-GDK-Packages in `manifest.json` ergänzt, sie wurden wieder entfernt (Mobile-Spiel). Rider-Package auf 3.1.2.
- Plan geschrieben: `docs/vertical-slice-plan.md` (Umfang, Architektur, Startwerte, Reihenfolge, Abnahmekriterien).
- Vertical Slice gebaut, jeder Schritt als eigener Commit, kein Push:
  - Kampf: `Health` (Team, Schaden, Heilung, Tod, Unverwundbarkeit über `IInvulnerable`), `DodgeAbility` ist jetzt `IInvulnerable`, `InvulnerabilityFlag`, `Projectile` (SphereCast pro Frame), `WeaponDefinition`, `PlayerWeapon` (Auto-Zielen, Pistol, schießt nicht beim Ausweichen), `HitFlash`.
  - Gegner: `EnemyDefinition`, `RangedEnemy` (Erkennung ab 14 m, hält 6 bis 9 m Abstand, 0,35 s Vorwarnung vor jedem Schuss, driftet seitlich), `EnemyHealthBar`, Prefab `Enemy_Ranged`.
  - Loot: `Rarity` mit GDD-Farben, `ItemCategory`, `ItemDefinition`, `Inventory` (8 Plätze, Stapel), `LootTable`, `LootPickup` (automatisch aufsammeln, bei vollem Inventar bleibt es liegen), `LootDropper`, `SessionStash` (Lager nur im Speicher, 100 Plätze als Platzhalter). 6 Items und eine Loot-Tabelle als Assets.
  - Raid: `RaidManager` (Running, Extracted, Died), `ExtractionZone` (8,5 s halten, `ExitRules.Hold` für alle Karten, Verlassen setzt zurück), `RaidResult`.
  - UI: `UiFactory`, `RaidHud` (Lebensbalken, 8 Inventar-Slots mit Rarity-Rahmen, Extraktionsbalken, Meldungen, roter Treffer-Blitz, Ergebnisbildschirm), `BaseScreen` (Lageranzeige, Start Raid).
  - Szenen: `Raid` hat Startpunkt in der Ecke (-16, -16), 4 Gegner, 5 Pickups, Extraktionszone bei (16, 16). `Base` hat den Bildschirm.
- 36 EditMode-Tests (`Assets/_Project/Tests/EditMode`) für Health, Inventar, Loot-Tabelle, Lager und RaidManager, alle grün. Konsole ohne eigene Warnungen.
- Per Play Mode geprüft: `Boot` → `Base` → `Raid` → Extraktion → Ergebnis → `Base` mit Lager (8 Slots), zweiter Raid startet sauber (100 HP, 4 Gegner, leeres Inventar). Tod leert das Inventar, das Lager bleibt. Dodge: während der Bewegung kein Schaden, danach schon. Gegner stirbt nach 4 Treffern und lässt Loot fallen. Inventar voll zeigt "Inventory full". Extraktionsfortschritt wird beim Verlassen der Zone auf 0 gesetzt.
- Nicht per echter Touch-/Tastatureingabe getestet: Bewegung und Dodge wurden über Teleport und Aufruf der Methoden geprüft. Das Spielgefühl ist offen.
- Unity-6.7-Besonderheiten, die aufgefallen sind: Klassen mit statischen Feldern brauchen `[NoAutoStaticsCleanup]` (Analyzer UAL0010/0013), `FindObjectsSortMode` und `FindFirstObjectByType` sind veraltet. Reine Editor-Assemblies können ihre MonoBehaviours nicht an GameObjects hängen (deshalb kein Test-Helfer-Component).
- Der Editor ist einmal abgestürzt (`d3d12: Unrecoverable GPU device error`, AMD-Treiber, Reshape des Fensters). Neustart mit `unity open --args "-force-d3d11" --until-ready`, danach stabil. Falls es wieder passiert, den Editor so starten.
- Zeilenenden: `core.autocrlf=true` am PC. Unity schreibt einige Settings-Dateien (`ProjectAuditorSettings`, `ShaderGraphSettings`, `QualitySettings`, `EditorBuildSettings`, `URPProjectSettings`) immer wieder mit anderen Zeilenenden. Echte Änderungen sind das nicht, nicht committen.

## Zuletzt erledigt (Session 2, 2026-12-17)

- PlayerSettings, Ordnerstruktur und drei Szenen per Unity-CLI (`script.eval`, `scene.create`, `scene.add_to_build`) angelegt, jeweils eigener Commit. Bundle-ID `com.otigo.dustline` galt als bestätigt, weil Orhan auf den Vorschlag nicht widersprochen hat.
- Editor-Anbindung: Package `com.unity.ai.assistant` getestet und wieder entfernt (MCP veraltet, Relay fehlte). Stattdessen `com.unity.pipeline` installiert, Editor über `unity status` erreichbar (Port 7800).
- `Assets/.DS_Store` aus dem Index entfernt, `.gitignore` ergänzt.
- GDD bereinigt: Seltenheitsanteile auf 100 % (Common 47 %), Checkboxen abgehakt, Kristalle-Quelle präzisiert.
- Abnahme für Session 1 erhalten, Commits gepusht.
- Unity-Projekt aus der URP-Blank-Vorlage des installierten Editors angelegt, Tutorial-Beispieldateien entfernt, Produktname gesetzt, einmal headless importiert. Commit `319ee78`.
- Nicht committet: `.DS_Store`, `.vscode/` (von Unity erzeugt).

## Zuletzt erledigt (Session 1, 2026-12-17)

- Repo und `docs/` gelesen, Zusammenfassung an Orhan geliefert.
- Lokales Git-Repo eingerichtet und mit `origin/main` verbunden.
- GDD als eigenen Commit aufgenommen, `docs/session-notes.md` angelegt.

## Zusammenfassung des GDD (Kurzform)

- Ziel: Mobile-Spiel (Android/iOS) in Unity 6.7 mit C#, Solo-Entwicklung. Basisaufbau (Clash of Clans) kombiniert mit Extraction-Raids (Escape from Duckov). Stilisiertes 3D, Free-to-Play mit Premium-Währung, Post-Apokalypse, ernste Stimmung.
- Kampf: Halb-Action, Stick-Bewegung, Auto-Zielen, Ausweichen als Skill (0,6 s Bewegung, 0,3 s unverwundbar, 3 s Abklingzeit, keine Ausdauer).
- Raids: PvE gegen KI, offline, 3 bis 8 Minuten, Extraktionspunkt. Tod = Raid-Inventar weg, Container bleibt.
- MVP-Umfang: 3 Maps mit Bossen, 6 Gegnertypen, 3 Waffenklassen, 4 Gebäude je 5 Level, Skill-Baum (3 Zweige, 12 Skills, je 5 Stufen), 6 Seltenheitsstufen, Coins/Kristalle/Rohstoffe.
- Nicht im MVP: Forschung, Verteidigung, weitere Maps, Server für Premium-Käufe.

## Offene Fragen

Aus dem GDD:

- [ ] Map-Inhalte: Namen und Größen stehen fest. Layout, Zonen, Extraktionspunkte und Gegnertypen pro Map sind noch offen.
- [ ] Namen, Verhalten und Werte der 6 Gegnertypen
- [ ] Konkrete Balance-Werte (Loot-Raten, Container-Kosten, Schmiede-Level, Skill-Werte, Materialmengen)
- [ ] Offline-Speicherstand: vorerst akzeptiert, später ggf. Server für Premium-Käufe
- [ ] Konkrete Waffen pro Klasse (Melee, Pistol, Rifle) sind noch offen.

Beim Lesen aufgefallen, von Orhan geklärt (2026-12-17):

- Seltenheits-Anteile summierten sich auf 98 %. Korrigiert: Common 47 %, Rest unverändert, Summe 100 %.
- Entwicklungszeit: egal, bleibt wie im GDD.
- Veraltete Checkboxen (Maps, Waffenklassen) im GDD abgehakt.
- Unity 6.7: stimmt so.
- Kristalle aus Map-Bossen sind kostenlos erspielbar. Im GDD präzisiert.

Weiter offen:

- [ ] Mindestversionen Android 10 / iOS 16 gegen Unity-6.7-Support-Matrix prüfen (vor Release)
- [ ] Android- und iOS-Modul im Unity Hub für 6000.7.0f1 installieren (Orhan).
- [ ] Namespaces und Assembly Definitions festlegen (erst sinnvoll mit den ersten Skripten).

## Getroffene Entscheidungen

- Basis ist frei gestaltbar (Orhan, 2026-12-17): Gebäude und Deko auf Raster platzieren, verschieben, drehen, einlagern, Layout speichern. Plan in `docs/base-plan.md` (Vorschläge noch abzunehmen). Standalone bleibt das Build-Target, Android-Umstellung erst für den Gerätetest (Orhan, 2026-12-17).
- Dodge ist ein leichter Dodge (Orhan): Geschwindigkeit 6 m/s, ca. 3,6 m Strecke. Annahmen (noch zu bestätigen): Abklingzeit zählt ab Start des Ausweichens, Richtung = Eingaberichtung, ohne Eingabe Blickrichtung.
- Setting Post-Apokalypse, Stimmung ernst.
- Maps: Valeria Village (leicht), Tungelheim Suburbs (mittel), Tungelheim Industrial Zone (schwer). Bosse an festen Stellen.
- Gegnertypen: 3 Ranged, 1 Tank, 1 Melee, 1 Explosive.
- Waffenklassen: Melee, Pistol, Rifle.
- Dodge: 0,6 s Bewegung, 0,3 s unverwundbar, 3 s Abklingzeit, keine Ausdauerkosten.
- Raid-Inventar 8 Plätze, Container 4 Plätze, Tap-to-Equip statt Drag-and-Drop.
- Versicherung per Premium-Währung, darf nie Pay-to-Win sein.
- Tablets werden unterstützt, UI skaliert.
- Dokumente auf Deutsch, In-Game-Labels auf Englisch.
- Bildschirmausrichtung: Querformat (Orhan, 2026-12-17). Noch in den PlayerSettings zu setzen.
- Kamera: isometrisch (Orhan, 2026-12-17). Gilt als Annahme für Raid und Basis, bei Bedarf später trennen.
- `.gitignore` um `.DS_Store` und `.vscode/` ergänzt.
- Render Pipeline: URP (Standard für Mobile, Vorlage enthält schon Mobile- und PC-Renderer-Assets).
- Input: neues Input System (Package `com.unity.inputsystem`), passt zu Stick-Steuerung.
- Ordnerstruktur `Assets/_Project/...` und Szenen Boot/Base/Raid wie oben beschrieben.
- Editor-Steuerung per Unity-CLI + Pipeline-Package statt Unity-MCP. Ein MCP-Eintrag für Claude Code ist optional (`claude mcp add unity -- ~/.unity/bin/unity mcp --project-path <Pfad>`), noch nicht gesetzt.
- Unity-Version: 6000.7.0f1, bestätigt durch Orhan. Serialisierung: Force Text, Meta-Dateien sichtbar.

## Stand Hub-Runde (2026-12-17)

Orhan gab den großen Auftrag: begehbare Basis wie Clash of Clans und Escape from Duckov, Twin-Stick, komplettes Mobile-UI, modularer Spieler, Räume als Gebäude, Items und 5 Waffen, Wirtschaftskonzept. Alles nach `docs/hub-plan.md` umgesetzt und committet (nicht gepusht). Kurzfassung:

- Daten: 20 Items, 5 Waffen (Scrap Pistol, Dust Revolver, Rattler SMG, Hunting Rifle, Dustline AR), 7 Rezepte, Händler-Stock, 23 Kosmetik-Teile, Profil mit Level und XP, Einstellungen, Tagesbonus, alles im Spielstand.
- Raid: rechter Stick zielt und schießt gleichzeitig, Waffe und Rüstung aus der Ausrüstung, XP für Kills und Extraktion, Gegner mit Charaktermodell, Loot mit Item-Modellen.
- Blender-Pipeline in `tools/blender/` (FBX-Export ohne `bake_space_transform`, sonst sind die Gelenke verdreht).
- Basis: begehbar, UI Toolkit komplett in Code gebaut (`Scripts/UI/Hub`, Stil in `UI/Hub/HubScreen.uss`).
- 6 neue Tests (`HubLayoutTests`), vorher 28 `HubDataTests`.

Hinweise für Orhan beim Testen: Spiel ab Szene `Boot` oder `Base` starten. Laufen mit WASD oder dem Stick links, Interaktion mit E oder dem orangen Knopf, im Raid zielt die Maus (linke Taste halten) oder der rechte Stick. Der Spielstand liegt in `LocalLow/Otigo/Dustline/save.json`, löschen setzt alles zurück.

## Stand zweite Verfeinerungsrunde (2026-12-18)

Auftrag von Orhan: Charaktere und NPCs schöner, kein Clipping beim Laufen, lebendigere Animation, Heimkamera weniger nah, Kamera lehnt sich in Blickrichtung, UI-Fehler (X, Scrollen, NPC-Sprechblase, totes Menü nach Kauf), Inventar, Icons einbinden, mehr Farbe.

Erledigt und committet (nicht gepusht):
- UI: Ursache für das tote Menü und das unzuverlässige X war ein ungültiger USS-Wert (`inherit`), der jeden Frame einen Style-Fehler warf. Entfernt. Zusätzlich baut `ModalHost` nach einem Klick verzögert neu auf, die Sprechblase reserviert ihre Endhöhe (unsichtbarer Geisttext), das Fenster wächst nicht mehr.
- Kamera: Zuhause Größe 5.2, Raid wieder 8. `LookAhead` verschiebt den Fokus weich in Blickrichtung (Anteil der Kameragröße). `OcclusionFader` blendet Wände und Props zwischen Kamera und Spieler aus (nur Schatten bleiben), samt angehängter Fenster und Pflöcke.
- Charakter v3: facettiertes Low-Poly (Kopf größer, Gesicht, Haarschalen, Hüte, Rucksäcke, NPC-Extras Bart, Schürze, Weste, Schal, Brille, Maßband, Stock). Laufen mit Zwei-Knochen-IK, Füße bleiben am Boden, Beckenabsenkung aus dem Standbein. Modell per `tools/blender/make_character.py` und `lp.py`.
- Icons: Orhans gemalte Icons aus `Icon Dump/ErstellteIcons` (unbenannte `Slice-N.png`) werden nach `Icon Dump/Anforderungen/ICON-LISTE.md` umbenannt, dann `python tools/import_icons.py` und Unity-Refresh. Alle 147 Listeneinträge sind geliefert, die Liste ist leer. Eingebunden: Item-Icons, Kosmetik, Aktionsknöpfe, Leistenknöpfe, Level-Abzeichen, Interaktionsknopf (je nach Ort), Ausrüstungsslots (leer), Statwerte.
- Inventar: `BackpackWindow` im Raid (Raster, Details, Heilitem benutzen, Fallenlassen, Loot vom Boden aufnehmen, alles aufnehmen), Rucksack-Knopf mit Zahl der Beute in der Nähe, Spiel pausiert beim Öffnen (`RaidInventoryScreen`, UIDocument in Raid.unity). Taste Tab oder B öffnet es am PC.
- Look: `SceneLook` legt beim Laden jeder Szene ein globales Volume (Tonemapping, Kontrast, Sättigung, Bloom, Vignette) an und färbt Sonne und Umgebungslicht wärmer. Werte nur in dieser Datei.

Noch offen: detailliertere Gebäude und Items (Blender), Raid-Szene optisch (Boden ist Platzhalter), alte uGUI-Leiste im Raid durch das neue Fenster ersetzen, Ausweichen-Icon (`act_dodge`) im Raid-HUD, Feinschliff der Laufanimation am Gerät. Gebäude-Audit: nur ein kleiner Treffer (Pfahl gegen Kiste in der Waffenschmiede), sonst keine Durchdringungen zwischen Props und Wänden.

## Stand Session 4 (Mac, 2026-12-18)

Alles committet und gepusht. 191 EditMode-Tests grün, Konsole ohne Fehler. Orhan testet im Editor und gibt Feedback.

**Umgebung am Mac:** Unity 6000.7.1f1 ist installiert (Android/iOS-Module fehlen, Lizenzfrage liegt bei Orhan). Editor-Steuerung per `~/.unity/bin/unity command ...` (Version 1.0.1 der CLI: `unity test` braucht einen geschlossenen Editor, bei offenem Editor `unity command test run --mode editor`). Menüs per `unity command editor invoke_menu --path "Dustline/..."`, Screenshots per `unity command capture game_view --output-path ...`, C# per `unity command script eval --file ...`. Blender 4.3 mit MCP, Skripte in `tools/blender/` (immer `exec(open(pfad).read())`, Export-Schalter `EXPORT_FBX = True`).

**Was neu ist (in Reihenfolge):**
- Neuer Stil (Referenz: Duckov-artiges Top-Down, grob facettiert, warme Erdpalette, türkise Schatten). `look_dev.py` (Gelände, Gras, Kiefern, Felsen), `make_raid_env.py`, `make_hub_env.py`, `style.py` (Schalter für verwitterte Farben, flach, 1 cm Versatz; `style.ACTIVE = True` vor den Bauskripten).
- Charakter v5: `char5.py` (klobig, 75 % Beinlänge, 21 benannte Kosmetik-Teile, Clips aus `char_anim.py`). `char_anim.configure(0.75)`. Becken-Bob gedämpft, Spieler 4 m/s, Zyklus langsamer als der Schritt (Füße rutschen leicht).
- Gebäude: geschlossene Häuser mit vier Wänden, Satteldach, zwei Eingängen (`make_buildings.py`). `OcclusionFader` blendet Dächer komplett aus. Hub-Stände (Quartermaster, Ältester), Tor und Schneiderzelt neu (`make_hub.py`). Deko im Hub (`Hub Decor` in `Base.unity`, `HubLayout.DecorAreas` sperrt die Zellen).
- Kamera: Hub `followSize` 7, Raid 6,2. Hub-Kamera folgt in `LateUpdate`. URP: MSAA 4x, Schatten 2 Cascades 2048 über 34 m.
- Kampf-Feeling: `Scripts/Fx` (`CombatFx` als Fassade, `FxHost`, `ShakeModel`, `HitStopModel`, `FxSynth` für synthetisierte Sounds, `TracerVisual`, `KnockbackReceiver`). Materialien aus `Dustline > Build Combat FX Assets`. Waffenmodelle haben `MuzzlePoint`. Dazu Brandflecken, rote Rand-Warnung mit Herzschlag, Kill-Serien, Ausweich-Effekt.
- Lootbare Container: `LootContainer`, `ContainerLoot`, `ContainerDefinition`, `ContainerWindow`, `ContainerInteraction`. Sechs Typen (`make_containers.py`, `Dustline > Build Containers`, `Dustline > Place Raid Containers`, 16 Plätze fest). Durchsuchen-Animation `Search` im Rig. Skill `PlayerSkills` (Searching, Stufe 1 bis 10), gespeichert in `SaveData.searchingXp`.
- Doku: `docs/inhalt-und-gemini-liste.md` (Bestandsliste, Gemini-Aufträge, Lücken).

**Offen, in dieser Reihenfolge angehen:**
1. Orhans Feedback zu Container-Ablauf (Zeiten, Fenster), Effekten (Stärke ist Zahlenwerk in `FxHost.cs`), Gehgefühl, Kamerastand prüfen.
2. Gemini-Grafiken einbauen, sobald geliefert (`item_scrap.png` zuerst, `act_search.png`, `skill_searching.png`, `ui_slot_hidden.png`): in `Icon Dump/...` ablegen, mit `tools/import_icons.py` importieren, Scrap-Item-Asset auf das neue Sprite setzen.
3. Weitere Gegnertypen, Nahkampf, Bosse (siehe Abschnitt 4 in der Gemini-Liste), Wegfindung, Kollision für Bäume und Container.
4. Raid-Aufbau nach GDD: Timer, Maps, mehrere Extraktionspunkte, Lärm. Skill-Baum mit mehr als Searching.
5. Basis: B5 Upgrades, B6 Raid-Vorbereitung.
6. Android umstellen und Gerätetest (Module im Hub nachinstallieren), Performance messen.

**Stolpersteine, die uns Zeit gekostet haben:**
- Szenen nie auf der Platte ändern, solange sie im Editor offen sind (Dialog "extern geändert" blockiert den Editor komplett, dann hilft nur `unity close <pfad> --force`). Änderungen an Szenen per `unity command script eval` im Editor und danach `EditorSceneManager.SaveScene`.
- FBX-Wurzeln tragen eine Drehung (Blender Z-up): beim Platzieren die Rotation multiplizieren, nicht überschreiben. Die Umgebungs-FBX liegt am Platzmittelpunkt (16, 0, 16).
- `OcclusionFader`: Renderer breiter als 14 m sind keine Blocker (das verschmolzene Gras hat sonst alles ausgeblendet).
- Szenen-Objekte nur mit `BatchingStatic`, nicht "Contribute GI" (keine Lightmaps im Projekt).
- Zur Laufzeit erzeugte Texturen für den Bauplatz haben den UI-Text zerschossen: die Erde wird im Editor gebacken (`Dustline > Build Base Ground Textures`).
- Nach Neukompilieren war der Editor-UI-Text mehrfach verzogen (Fenster ohne Fokus). Nicht untersucht, aber nicht im Spiel selbst belegt.
- Bei geänderten Modellen: `asset refresh`, warten bis `compiling: false`, bei Charakter zusätzlich `Dustline > Build Character Clips`.
- Nicht committet, weil unklar welche Fassung gewollt ist: 24 `.meta`-Dateien der UI-Texturen (Mipmaps/Wrap) und eine Float-Rundung in `Mat_EnemyMarker.mat`. Am PC prüfen.

## Stand Session 5 (PC, 2026-12-18) – hier weitermachen

Alles committet, **nicht gepusht** (Abnahme durch Orhan offen). 216 EditMode-Tests grün. Loot-Fenster, Leichen, Boss, Extraktion, Character-Fenster, Rucksack packen und Raid-Briefing im Play Mode per Screenshot geprüft. Nicht mit echter Touch-Eingabe gespielt, Spielgefühl und Balance sind offen.

**Neu:**
- Durchsuchen-Animation lief nicht (Clip `Search` fehlte im Import), per `Dustline > Build Character Clips` behoben, Test `CharacterClipTests` sichert alle Clips.
- Raster-Inventar (`GridInventory`, `InventoryWindow`): links der eigene Rucksack, rechts Kiste, Leiche, Boden oder Lager. Antippen, dann Ziel antippen, doppelt antippen schickt auf die andere Seite.
- Rucksäcke als Items: ohne Rucksack 5x3 Taschen, Small 5x4, Scout 6x5, Hauler 6x7.
- Munition (Pistol, Rifle), Magazine, Nachladen (R), Handgranate (G). Alles muss vor dem Raid gepackt werden. Craftbar in den Schmieden, Händler verkauft Munition in 20er-Paketen. Neue und alte Spielstände bekommen einmalig 60 Schuss, 2 Verbände, 1 Granate.
- Gegner: Scavenger, Raider (MP, Salven), Scrap Warlord (520 HP, Salven, Granaten). Jede Leiche ist lootbar.
- Raid-HUD und Joysticks komplett neu in UI Toolkit (`RaidHud`, `HudParts`), alte uGUI-Objekte aus `Raid` entfernt.
- Character-Fenster (Überblick, Skills, Statistik). Skills: Searching, Marksmanship, Reloading, Throwing.
- Tutorial-Map: Ruine, Lager, Wachturm, Autowracks, Straßensperre, Kistendeckung, Büsche und Blumen. Deckung hat Kollision und stoppt Kugeln.

**Builder (beliebig oft ausführbar):** `Dustline > Build Combat Content`, `Dustline > Build Containers`, `Dustline > Set Up Raid Enemies` (Raid offen), `Dustline > Build Raid Scenery` (Raid offen). Blender: `tools/blender/make_items.py`, `make_raid_props.py`.

**Offen:**
1. Orhans Test: Balance (Munitionsmenge, Warlord-Leben und Schaden, Granaten), Größe der Rasterzellen am Handy.
2. Gegner haben keine Wegfindung, sie können an Wänden hängen bleiben und schießen auch auf Deckung.
3. Zwei neue Maps: Orhan liefert Kartenentwürfe (Draufsicht, Start, Extraktionen, Gebäude, Gefahrenzonen, Bossplatz). Die jetzige Map bleibt Tutorial.
4. Performance am Gerät messen (Android-Modul und Umstellung stehen aus).
5. Liste aus Session 4 (Raid-Timer, Skill-Baum, Upgrades) bleibt.

### Nachtrag Session 5: größere UI und Extraktions-Fackel
- UI rund 16 % größer (`BasePanelSettings`: Referenz 1660x934 statt 1920x1080). Inventar- und Loot-Fenster nutzen fast den ganzen Bildschirm, die Zellen wachsen mit dem Platz (`InventoryWindow.Fit`), Details stehen rechts. Boss-Leiste sitzt unter der Health-Zeile.
- Jeder Ausgang hat eine grüne Rauchfackel mit Licht und pulsierenden Ringen (`ExtractionFlare`, Modell `ExtractFlare.fbx`), die alte grüne Scheibe ist aus. Gesetzt von `Dustline > Build Raid Scenery`.
- Tutorial-Ausgang zusätzlich mit Tor, Wachhäuschen und Sandsäcken (Teil von `make_raid_props.py`). Auf späteren Maps: Fackel immer, Gebäude nur manchmal.
- Rotes Aufblitzen beim Raid-Start behoben.
- Stolperfalle (nur Editor): Nach Neukompilieren können alle UI-Texte fehlen, `EditorUtility.RequestScriptReload()` hilft. Direkt nach dem Import von USS/UXML kann beim ersten Play das HUD fehlen und `ContainerInteraction.cs:117` jeden Frame werfen: Play stoppen und neu starten.
- Offen: Am Handy prüfen, ob die Größe passt. Im Build-Modus ragen Buy/Place aus den Karten (war schon vorher so). Die Fackel ist außerhalb des Bildschirms nicht zu sehen; ein Richtungspfeil am Rand ist noch nicht gebaut.

## Stand Session 6 (PC, 2026-12-18) – hier weitermachen

Committet, **nicht gepusht** (Abnahme durch Orhan offen). 220 EditMode-Tests grün. Tutorial (alle 7 Schritte bis Level-up), leere Base, Ankunft, Shop, Bauen, Händler-Einzug und Kisten im Play Mode per Screenshot geprüft, Aktionen per Skript ausgelöst. Nicht mit echter Touch-Eingabe gespielt. Plan: `docs/plan-session-6.md`.

**Neu:**
- Bugs: Durchfallen am Kartenrand, Zeitlupen-Freeze, Boss-Leiste, Gebäude werden durchsichtig.
- Schnellheilung (grünes +, Taste H).
- Geführtes Tutorial (`TutorialDirector`, `TutorialScript`, Inhalt per `Dustline > Build Tutorial`, Raid offen).
- Shop (Gebäude, Verteidigung, Deko, Kisten), Platzieren mit OK / Drehen / Abbrechen, Einlagern. Preise in den Building-Assets (`coinCost`).
- Leere Start-Base, Geschichte mit Mara, Händler ziehen ein, Lagerfeuer, Rauch, Bewohner (`CampLife`).
- Drei Kisten für Kristalle (`Crates.cs`, `CrateShow.cs`, Icons aus `tools/blender/make_crates.py`).

**Neues Spiel zum Testen:** `Dustline > New Game (keeps a backup)` (Play gestoppt). Der alte Stand landet in einem `backup-...`-Ordner neben `save.json`. Alte Spielstände spielen das Tutorial einmal und behalten ihre Gebäude.

**Offen:**
1. Orhans Test: Tutorial am Stück, Preise (Lager gratis, Schmieden 100, Container 60), Kisten-Preise, Länge der Öffnungs-Animation.
2. Verteidigung ist nur Aussehen, Angriffe auf die Base gibt es nicht.
3. Falls Kristalle je für Echtgeld verkauft werden: Drop-Chancen müssen sichtbar bleiben (Knopf "Odds").

## Session 7 (PC): Mobile-Texte, Overlays, Grind, leeres Camp, Camp-Tutorial

- **Mobile-only:** keine Tasten mehr in Ingame-Texten ("or press E", "left mouse button" entfernt). Tastatur/Maus bleiben nur zum Testen.
- **Overlays:** Tutorial-Hinweis als kleine Karte mit Maras Gesicht oben links (`GuideBanner`), wird durchsichtig, wenn das Ziel dahinter liegt. In Fenstern steht der Hinweis als eigene Zeile im Fenster (`ModalHost.SetHint`), Pfeile dort nur als Rahmen.
- **Toter Maus-/Touch-Input:** `DragScroll` konnte den Pointer nach einem verlorenen Release festhalten. Behoben, plus Sicherheitsnetz `PointerGuard`. Der Moment beim Spielen selbst wurde nicht nachgestellt.
- **Grind:** Level 2 = 600 XP, 3 = +1100, dann quadratisch steiler; Skills 300 / 560 / 940 ... Bestehende Spielstände bekommen dadurch ein niedrigeres Level.
- **Leeres Camp:** nur eigenes Zelt (Mara daneben) und Wegweiser "Trail Out". Kein Stand, kein Deko, kein Feuer, bis man selbst baut. Neu im Shop: Trader Post (60) und Tailor Tent (120), erst damit ziehen Händler und Schneider ein. "Container" heißt jetzt "Locker".
- **Camp-Tutorial:** 10 Schritte (`CampScript` = Regeln, `HubGuide` = UI), Mara erklärt jeden Schritt, Pfeile zu Shop/Gebäude/Knopf. Fehlende Münzen/Material legt Mara dazu. Fertige Gebäude werden übersprungen.
- **NPC-Porträts:** `Dustline > Render NPC Portraits` -> `Resources/Portraits`. Nach Änderungen am NPC-Aussehen neu ausführen.
- **Modelle:** `tools/blender/make_camp.py` (Zelt, Wegweiser, Shop-Icons).

## Quest-Aktionen mit Knopf (Feedback-Runde 3, Branch `fb3/quests`)

- **Regel:** Was man im Raid mit den Händen tut, braucht einen Knopf und dauert immer 15 s (`QuestActions.Seconds`): jedes `PLACE` und jedes `VISIT` mit dem Feld `action` (Wort aus `QuestActions`, z. B. `read`, `hack`), optional `thing` (woran). `hold` gilt nur noch für `VISIT` ohne `action`: hingehen, halten, warten bleibt automatisch.
- **Aufbau:** `QuestActions` (Regeln, Zeitablauf `QuestActionRun`, ohne Unity), `QuestRaidDirector.JobHere/CanDo/Finish` (Orte, Items), `UI/Hub/QuestInteraction` (Knopf an der Stelle von SEARCH, eine Reihe höher, solange SEARCH oder eine Tür dort steht). Abbruch: laufen, zielen, Rolle, heilen, Treffer, Knopf „Cancel“. Items verschwinden erst am Ende, auch aus dem Safe.
- **Ursache des alten Fehlers:** Die Zone lief von selbst, legte beim Durchlaufen nach 3 bis 6 s ab, war nach einem Teil der Stücke für den ganzen Raid zu und sagte nichts, wenn das Item fehlte.
- **Markierung:** `Fx/QuestSpotMarker`, dünner durchsichtiger Ring (höchstens 2,2 m), weg sobald man im Ort steht.
- `tools/quest_audit.py` prüft `action`, `thing` und `hold`.
