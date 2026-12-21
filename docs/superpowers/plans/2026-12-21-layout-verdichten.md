# Layout verdichten (Teil B) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Valeria und Suburbs werden nach den abgenommenen Grundriss-Entwürfen neu aufgebaut: Häuser an der Straße, Fassaden-Obergeschosse, Gehwege, keine leeren Flächen, Straßen enden nie einfach.

**Architecture:** Gebäude werden in Blender neu gebaut (Familien `kit2/houses.py` und `kit2/buildings.py`, gleicher Vertrag wie Teil A). Danach werden die Unity-Daten (`SuburbsLayout`, `ValeriaLayout`, `SuburbsKit`, `SuburbsGeometry`) auf die Entwürfe umgestellt. Neu gebaut wird über die bestehenden Builder.

**Tech Stack:** Blender 4.3 headless, Unity 6000.7.1f1 per Unity-CLI, EditMode-Tests.

## Global Constraints

- Entwürfe sind verbindlich: `docs/superpowers/specs/2026-12-21-layout-valeria-entwurf.md` und `…-layout-suburbs-entwurf.md` mit Bildern. Abweichungen nur, wenn ein Test oder die Glaubwürdigkeit es verlangt. Die Abweichung kommt in die Commit-Nachricht.
- Glaubwürdigkeitsregeln aus der Spec (Abschnitt „Glaubwürdigkeit“): Straßen enden nie einfach. Bekannte Stellen: Valeria „Obergasse“ und „Teichweg“, Suburbs Gartenstraße-West und Schulstraße-Nord.
- Orhan hat abgenommen: Der Zaun von Sunset Heights wandert in Suburbs von z 55 auf z 44.
- Obergeschoss nur als Fassade: Es blendet mit dem Dach aus (`Deco_Roof*`/`Deco_Gable*`), und der Raum bleibt bei `CutawayMath.RoomMaxHeight` = 2,5 m (Test `Greybox_EveryCutaway_OpensInTheMiddle_AndItsRoomStaysLow`).
- Häuser haben höchstens 6 Renderer (`SuburbsSceneTests`). Haus-Budget: 3.000 Dreiecke.
- Blender immer headless. Szenen nur über die Builder ändern. Die Tutorial-Map bleibt unverändert.
- Kamera schaut von Südwest: zweistöckige Fassaden nur auf der Nord- und Ostseite von Wegen.

---

### Task B1: Häuser in Blender (Agent, parallel zu B2)
**Files:** Create `tools/blender/kit2/houses.py`
- Bisherige Typen `Single`, `Double`, `Bungalow` in 4 Paletten im Musterstil, gleiche Maße und gleiche Aufteilung der Gruppen (Raum, Wände, Dach) wie heute.
- Neue Typen im gleichen Aufbau: `Townhouse` 7×9 mit Fassaden-Obergeschoss, `Terrace` 18×8 (3 Einheiten, Obergeschoss), `Shop` 8×9 (Laden unten mit Schaufenster und Markise, Wohnung oben als Fassade), `BungalowGarage` 11×7 plus Garage 4×6, `Farmhouse` 14×9 (Obergeschoss, Valeria).
- Prüfung: `run.py --family houses`, Vergleichsblatt. Dazu ein Prüfskript, das pro Haus die Raumhöhe ≤ 2,5 m und die Zahl der Materialgruppen meldet.

### Task B2: Landmarken-Gebäude in Blender (Agent, parallel zu B1)
**Files:** Create `tools/blender/kit2/buildings.py`
- Alle Gebäude-Landmarken aus `make_suburbs_kit.py` (Tankstelle, Bushäuschen, Scheune, Kirche, Pub, Bäckerei, Pavillon, Supermarkt, Schule, Turnhalle, Villa, Wasserturm) und die Valeria-Gebäude, die daraus stammen, im Musterstil. Gleiche Namen und Maße, gleiche Aufteilung der Gruppen für den Cutaway.

### Task B3: Unity-Modell (nach Task 6 von Teil A)
- `HouseType` um die neuen Typen erweitern, Modell-Zuordnung, Export der Häuser.
- `SuburbsLayout`: Grundstück mit Rechteck und Türseite, `Road.Sidewalk`. `SuburbsGeometry` baut Gehweg und Bordstein. Straßenenden: Wendeplatz, Einmündung oder ausgeformtes Ende.
- Tests zuerst: neue Typen haben Modelle, Gehweg liegt neben der Fahrbahn, kein Straßenende ohne Anschluss (neuer Test `Roads_NeverEndInTheOpen`: jedes Polylinien-Ende liegt am Kartenrand, auf einer anderen Straße, einem Platz oder einem markierten Ende).

### Task B4: Suburbs nach Entwurf
- Layout-Daten nach `…-layout-suburbs-entwurf.md`. Kisten, Trupps, Wegpunkte, Varianten, Zaunöffnungen und Quest-Orte (`Resources/Quests/quests.places.json`) werden umgezogen.
- Build, NavCheck, Gehzeiten zu den Ausgängen messen. Tests anpassen, mit Begründung.

### Task B5: Valeria nach Entwurf
- Wie B4 mit `…-layout-valeria-entwurf.md`. `Structures_DoNotOverlap` wird zum Rechteck-Test (aneinandergebaute Häuser).

### Task B6: Abnahme
- Alle Tests grün. Draw Calls an den Messpunkten, Ziel unter 200. Screenshots pro Zone. Handy-Build für Orhan, Eintrag in `docs/devlog/CHANGELOG.md`, `docs/next-session.md` aktualisieren.
