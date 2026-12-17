# Session-Notes: Dustline

Diese Datei wird am Ende jeder Session aktualisiert. Die nächste Session liest zuerst diese Datei und das Game-Design-Dokument (`docs/Game-Design-Dokument MVP.md`).

## Arbeitsweise (gilt für alle Sessions)

- Sprache der Dokumente: Deutsch. In-Game-Texte: Englisch (siehe Glossar im GDD).
- In Abschnitten arbeiten. Nach jedem abgeschlossenen Abschnitt ein Commit, kein Push.
- Push erst nach ausdrücklicher Abnahme durch Orhan.
- Nur ändern, was im jeweiligen Prompt steht. Keine ungefragte Feature-Umsetzung.
- Repo: https://github.com/Otigo04/Escape-Dustline.git (Branch `main`)

## Aktueller Stand

- Unity-Projekt ist aufgesetzt: Editor 6000.7.0f1, Universal Render Pipeline (Vorlage "URP Blank"), Input System, Produktname "Dustline". Projektwurzel = Repo-Wurzel (`Assets/`, `Packages/`, `ProjectSettings/` neben `docs/`).
- Das Projekt lässt sich headless öffnen und importieren (ohne Fehler). Es gibt noch keinen eigenen Code und keine eigene Szene (nur `SampleScene` aus der Vorlage).
- Auf dem Mac ist für 6000.7.0f1 nur das Modul "Mac Standalone" installiert. **Android- und iOS-Build-Support fehlen.** Installation über Unity Hub nötig, bevor ein Mobile-Build möglich ist.
- Remote `main` ist bis Commit `22946ac` gepusht. Alles ist gepusht (Stand `79b264a`, Ende Session 2). Orhan macht am PC weiter.
- Die Unity-AI-Packages `com.unity.ai.assistant` und `com.unity.ai.inference` hat Orhan über das Banner im Editor selbst installiert. Sie sind im Repo, für die CLI-Steuerung aber nicht nötig.
- Editor-Steuerung: Package `com.unity.pipeline` 1.1.0 ist installiert. Die Unity-CLI (`~/.unity/bin/unity`, 1.0.0-beta.13, eingeloggt) steuert den offenen Editor (`unity status`, `unity list`, `unity command ...`, `unity recompile`, `unity test`). Das alte Unity-MCP (`com.unity.ai.assistant`) ist laut Unity veraltet und wurde nicht übernommen.
- PlayerSettings (Mobile) gesetzt: Company `Otigo`, Bundle-ID `com.otigo.dustline` (Android und iOS), nur Querformat, Android Min-API 29 / Target automatisch / IL2CPP / ARM64, iOS Min 16.0 / IL2CPP. Aktives Build-Target ist weiterhin StandaloneOSX, weil Android/iOS-Module fehlen.
- `Raid` enthält einen Testspieler (Kapsel `Player (Placeholder)` mit Blickmarker), Follow-Kamera und einen On-Screen-Stick (unten links). Steuerung: Stick (Maus/Touch), Gamepad, WASD, Pfeiltasten, relativ zur Kamera. Im Play Mode per CLI geprüft: Stick nach oben bewegt die Kapsel diagonal in Kamerarichtung mit 5 m/s, Kamera folgt, keine Konsolenfehler.
- `Boot` lädt per `BootLoader` die Szene `Base` (im Play Mode geprüft). Von `Base` gibt es noch keinen Weg nach `Raid`. Zum Testen `Raid` direkt öffnen.
- Dodge in `Raid`: `DodgeAbility` mit GDD-Werten (0,6 s Bewegung, 0,3 s unverwundbar, 3 s Abklingzeit). Eingabe: Leertaste, Gamepad Süd, Button unten rechts. Im Play Mode per simulierter Taste gemessen: 0,30 s unverwundbar, 0,60 s Bewegung, 5,4 m Strecke, zweiter Druck während der Abklingzeit wird ignoriert. Ablauf der Abklingzeit selbst nicht separat getestet. `IsInvulnerable` ist bereit, es gibt aber noch kein Lebenspunkte-System, das es abfragt.
- Code: `Assets/_Project/Scripts/` mit Assembly Definition `Dustline` (Namespace `Dustline`), `Player/PlayerController.cs`, `Camera/IsometricFollowCamera.cs`.
- Feintuning nach Orhans Test: Kamera steiler und näher am Boden wie bei Escape from Duckov (Pitch 50°, Yaw 45°, Höhe 11,5 bleibt, Position (-6,85 / 11,547 / -6,85)). Steuerung geglättet: Beschleunigung 35 m/s², Bremsen 45 m/s², Totzone 0,1, Drehung 540°/s. Gemessen: 0 auf 5 m/s in ca. 0,15 s, Bremsweg ca. 0,25 m.
- Szenen `Raid` und `Base` haben je eine orthografische isometrische Kamera (Größe 8, Pitch 35,264°, Yaw 45°, Position (-11,547 / 11,547 / -11,547)), ein Directional Light mit weichen Schatten und eine Plane `Ground (Placeholder)` (40 x 40). Kamera per Game-View-Capture mit einem temporären Würfel geprüft. `Boot` ist weiter leer.
- Struktur: `Assets/_Project/{Scripts,Art,Prefabs,Scenes,ScriptableObjects,UI,Audio}`. Szenen `Boot`, `Base`, `Raid` (leer, ohne Kamera und Licht) sind in dieser Reihenfolge im Build. `Assets/Scenes/SampleScene` aus der Vorlage liegt noch im Projekt, ist aber nicht im Build.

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

## Nächster Schritt

Für den Wechsel an einen anderen Rechner: Repo klonen, Unity 6000.7.0f1 installieren (mit Android- und iOS-Support inkl. OpenJDK und Android SDK & NDK), Projekt im Hub per "Add project from disk" öffnen. Die Unity-CLI (`~/.unity/bin/unity`) ist optional und wird nur für die Steuerung durch Claude gebraucht.

1. Orhan testet Kamera (Pitch 50°) und Steuerung und gibt Feedback. Falls "mehr runter" anders gemeint war (flachere Kamera), Winkel anpassen.
2. Android-Support installieren, Plattform auf Android umstellen, ersten Build auf ein echtes Gerät bringen (Touch-Gefühl, Framerate, Stickgröße prüfen).
3. Kleinster spielbarer Raid-Ablauf: Lebenspunkte und Schaden (damit `IsInvulnerable` etwas abfragt), ein Gegner, ein Loot-Objekt, ein Extraktionspunkt. Vorschlag zur Reihenfolge von Claude, mit Orhan noch abzustimmen.
4. Performance-Budget festlegen (z. B. 60 fps auf Mittelklasse-Handy), Items als ScriptableObjects, einfacher Speicherstand als JSON.
5. Basis, Menüs und Shop erst danach.
6. Push erst nach Abnahme.
