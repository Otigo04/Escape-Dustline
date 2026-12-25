# Weitermachen (Stand 25.12., abends, Mac, nach der Pause)

Branch `signal/map` (gepusht). Zuerst `docs/next-session.md`, Abschnitt „Hier weitermachen“: Dort stehen die To-dos.

1. **Orhan testet das Wetter:** Cheat-Menü, Reiter World, „Weather (all maps)“. Regen, Sturm, Nebel, Geräusche, Anzeige in der Kartenauswahl.
2. **Wetter nachbessern:** Schneesturm stärker, Geschütz im Nebel, Nacht und Signal Mountain ansehen.
3. **Signal Mountain:** The Garrison als nächstes großes Haus.
4. **Nur auf Ansage von Orhan:** APK bauen, mergen, Multiplayer.

---

# Weitermachen (Stand 25.12., abends, Mac)

Branch `feedback-paul-5`. Zuerst `docs/next-session.md`, die Abschnitte „25.12. abends“ und „25.12. nachmittags, Mac“.

0. **Ragdoll:** gefällt Orhan („klappt super“), gepusht. Noch am Handy ansehen.
1. **Orhan spielt Hollow Mine an:** Ist es zu dunkel? Ist The Mori zu leicht oder zu schwer? Reicht die Zeit bis zum Stein?
2. **Am Handy prüfen:** Bildrate in Hollow Mine (mehr Lampen pro Bodenplatte), vor allem auf niedriger Grafikstufe.
3. **Noch prüfen:** Liste „Nicht geprüft“ in der Übergabe.
4. **Nur auf Ansage von Orhan:** pushen, Version bauen, nach `main` mergen, Multiplayer.

---

# Weitermachen (Stand 25.12., mittags, Mac)

Branch `feedback-0.6.1`. Zuerst `docs/next-session.md`, Abschnitt „25.12. mittags, Mac“.

1. **Orhan spielt an:** Warlord rückwärts laufend, Türen, orange Figur hinter Häusern, Sirene am lauten Ausgang.
2. **Entscheidungen von Orhan:** Schädel auch bei Bossen, die sich verstecken (Reaper, Poacher, Paulingo, Dschungelmungel)? Granaten vom Captain entschärfen? Was meinte Paul mit „NPCs vor Häusern“: Gegner im Raid oder Händler im Camp?
3. **Noch prüfen:** Liste „Nicht im Spiel geprüft“ in der Übergabe.
4. **Nur auf Ansage von Orhan:** pushen, Version bauen, nach `main` mergen, Multiplayer.

---

# Weitermachen (Stand 25.12., 1 Uhr nachts, PC)

Branch `feedback-0.6.1`. Zuerst `git pull`, dann in `docs/next-session.md` den Abschnitt „25.12. nachts, PC“.

1. **Rückmeldung von Orhan zu 0.7.0 auf dem Handy:** Startet die APK? Fallen der Panzer von Bullnuss und der Loader jetzt schnell genug? Passt das ruhigere Tempo? Bildrate bei Nacht und in Checkpoint und Forest?
2. **Neue Platten nachmessen:** Boss-Bot auf Old Town und Industrial laufen lassen (Ziel: je unter 20 s) und klären, warum er den Loader beim Foreman so oft verfehlt.
3. **Nur auf Ansage von Orhan:** Windows-Version 0.7.0 bauen, `feedback-0.6.1` nach `main` mergen, Multiplayer weitermachen (Branch `online-phase1`).

---

# Weitermachen (Stand 24.12., 1 Uhr nachts, PC)

1. **Rückmeldung von Orhan zu Rust Harbor** (hat in der Nacht kurz hineingespielt): Karte, Boot, Boss?
2. Vollen EditMode-Lauf starten, dann die Listen „noch nicht angesehen“, „noch nicht geprüft“ und „fehlt“ in `docs/next-session.md`, Abschnitt „24.12. nachts, PC“.
3. Nur auf Ansage von Orhan: `harbor` nach `main` mergen, Version bauen.

---

# Weitermachen (Stand 23.12., 22 Uhr, PC)

1. **Orhan spielt 0.6.2 an** (`Builds/Windows/EscapeDustline-0.6.2/`, nur auf dem PC): Fühlt sich das Loch in den Wänden gut an? Stimmt die schmalere Figur? Gefallen die neuen Quests?
2. **iPhone-Build 12 am Mac** aus `main` bauen und an die Freunde geben. `main` hat alles.
3. Danach die offenen Punkte in `docs/next-session.md`, Abschnitt „23.12. abends, PC“.

---

# Morgen weitermachen (Stand 23.12., nachts, PC)

Zuerst `git pull`, dann diese Datei, dann in `docs/next-session.md` den Abschnitt „23.12., PC“. Gearbeitet wird auf dem Branch `quarry` (enthält alles Bisherige), noch nicht in `main`.

## Hier geht es weiter

1. **Rückmeldung von Orhan abwarten:** Eine Runde Kestrel Quarry spielen: Passt die Schwierigkeit von The Powderman? Ist die Lautstärke von Musik und Effekten jetzt angenehm?
2. **Quarry, im Spiel noch nicht angesehen:** Schüsse aus der Gondel, Laster auf den Rampen, Wiederfüllen des Sees.
3. ~~Sounds ohne Aufnahme~~: `wolf_yelp`, `kestrel_call` und `kestrel_cry` sind da (Alpha 0.6.2), bitte im Spiel anhören.
4. **Nur auf Ansage von Orhan:** nach `main` mergen, APK bauen (Punkte 1 bis 4 unten), am Handy messen.
5. **Danach:** nächste Karte laut `docs/karten-plan.md`.

Nur auf dem PC, nicht im Repo: Rohaufnahmen in `.claude/audio-raw` (`python tools/audio/master.py .claude/audio-raw AUSGABE`), Prüfskripte in `.claude/check-scripts` (enthalten noch Pfade in den alten Temp-Ordner). Vor jedem Skript in Unity prüfen, ob Orhan gerade spielt.

---

# Ältere Liste (Stand 22.12., 1 Uhr nachts, PC)

Zuerst `git pull`, dann diese Datei, dann `docs/next-session.md` (Details je Bereich). Gearbeitet wird auf dem Branch `layout-verdichten`, noch nicht in `main`.

## 0. Damals zuerst

1. **APK bauen und messen (von Orhan am 22.12. verschoben, erst auf Ansage).** Der Build vom 22.12. um 1:08 brach nach wenigen Sekunden ab: `Build process aborted (Detecting Android SDK)`. Grund ungeklärt. Zuerst in Unity unter Preferences > External Tools prüfen, ob SDK, NDK und JDK gefunden werden, dann `Dustline > Build Android Dev APK`. `Builds/Android/Dustline-dev.apk` ist noch die alte vom 21.12. (166,7 MB, ohne Industrial-Map).
2. **Größe vergleichen.** Alt unkomprimiert: Meshes 176 MB, Bilder 50 MB, Compute-Shader 30,8 MB (27,5 davon aus `com.unity.ai.inference`). Im neuen Build prüfen, ob `InferenceShaderStripper` wirkt; er lief noch in keinem Build. Danach auch `Dustline > Build Android Release APK` (neu, ohne Dev-Anteile).
3. **Falls noch zu groß:** Die Karten sind der größte Teil. Ideen: gleiche Bauteile als Instanzen statt fest verschmolzen, verdeckte Flächen weglassen. Die Icons bringen kaum noch etwas.
4. **APK auf dem Handy testen:** Start, alle Maps, FPS, Schärfe der Icons (jetzt 256 statt 512 Pixel), Portraits und Karten (jetzt komprimiert).
5. **Schmiede von Hand prüfen (Orhan):** Wischen durch die 20 Plätze mit echtem Touch, Nachrücken, „Collect all“, Preise und Mengen. Die Preise sind geschätzt: `CraftPlaces`, Mengen `BuildingLevels.CraftBatch`.
6. **Entscheidung Orhan:** Spielstand als Ausgleich auf Level 7 plus Loot anheben? Ein Testlauf hatte ihn auf Level 5 zurückgesetzt. Ohne ein Ja nichts daran ändern.
7. **Icons fehlen:** `case_junk`, `case_ammo`, `case_medical`.
8. **Danach:** Industrial durchspielen (Compactor, Gegnergruppen), dann den Branch nach `main` bringen.

Die Abschnitte 1 bis 4 sind vom 20.12. und teilweise überholt.

## 1. Zuerst von Hand prüfen (Orhan, Play Mode)

Nichts davon wurde von einem Menschen gespielt, nur Tests und Screenshots:

- **Geschossene Kugeln:** Tracer sind wieder da (wie vorher). Die dauerhafte gelbe Ziellinie ist aus (`PlayerWeapon.ShowAimLine = false`). Bitte bestätigen, dass es jetzt stimmt.
- **Valeria (neu, `Raid.unity`):** Start, Kamera, Wege, Trupps, Ausgänge (immer offen / ab Minute 4 / Call-in), Raid-Uhr 12 min (Banner, Verstärkung ab 60 %, Sturm), Totenköpfe der Bosse auf der Minimap, Windmühlen-Rotor, Cutaway-Räume, Draw Calls. Tutorial läuft separat über `Raid_Tutorial.unity` und ist unverändert (Test schützt es).
- **Suburbs:** Schaukel (hängt jetzt), Tor von Sunset Heights (Öffnungen), Camps, Nacht (Fensterlicht), Draw Calls Westbresche (208, Ziel 160).
- **Kampf:** Vorhalt der Gegner, Ziel-Linie (rot), Tank, Bomber, Stürmer, Marksman, Veteran/Champion lesbar? Stürmer zu hart? Rail Gun (52 Schaden, 0,6 s).
- **Sound:** `Dustline > Audio Preview`. Schritte liegen bei −50/−48 LUFS (vermutlich zu leise), Schüsse −14 dBFS. Regler in `tools/audio/params.py`, neu bauen mit `python tools/audio/build_all.py`.
- **Meta:** Skill-Baum (Charakterfenster), Season Pass + Orders (Geschenk-Button), „Requires level X“ im Händlerfenster, Ziel-Zeile unter der Profilkarte, Raid-Abbruch zählt als Tod (Editor: Play Mode mitten im Raid stoppen = Tod beim nächsten Start), Reparatur-Reiter in den Schmieden, Safe-Leiste, Gebäude-Upgrades und Ansehen (Hammer-Knopf), Cheat-Menü (F1, O blendet DEV-Knopf aus), Arena.
- ~~Material-Anzeige~~: bleibt weg (Orhan, 21.12.).
- Valeria und Suburbs am 21.12. am Mac geprüft, Ergebnis in `next-session.md` oben.

## 2. Entscheidungen offen

- ~~Depth/Opaque-Texture~~: aus (21.12.).
- Lore bestätigt (21.12.): Block Captain war Sicherheitschef von Sunset Heights (`docs/questline-masterplan.md` 14.5). GDD: Gegnertyp „Nahkampf“ heißt jetzt „Stürmer“.
- Battle Pass: Defaults gelten (Premium 180 Kristalle, Skip 15, Deckel 10, Karawane 20/Woche, Echtgeld später). Rest der 10 Live-Ops-Fragen in `docs/liveops-konzept.md` Abschnitt 8.
- Kristall-Kisten mit Top-Waffen bleiben (bewusst etwas Pay-to-Win).

## 3. Als Nächstes bauen (nach Priorität)

**P0**
- **Handy-Build** (Development Build) und Test mit echtem Touch (Zielen, Cheat-Menü mit 3 Fingern, Minimap-Tippen). MVP-Check P0-1.
- Musik und Umgebungsgeräusche (Phase 2 des Sound-Agents, nicht angefangen; Auftrag: sehr leise, Base chillig, Raid Action mit Ebenen explore/alert/combat; Details in `docs/sound-design.md`).

**P1**
- Icons: P6 (9), P7 (16), P8 (8) und 18 UI-Symbole per `tools/slice_sheets.py`; die 90 importierten Icons aus P2–P5 brauchen noch ihre Items im Spiel; `q_badge` hat „POLICE“-Text im Bild (neu generieren).
- Wirtschaft W3: Werkbank als eigenes Gebäude, Komponenten, Zerlegen; Armor-Dealer-Deals brauchen Komponenten; Item-Kategorie `Quest` und neue Quest-Arten (FETCH, PLACE, VISIT, CHOICE, STREAK) für die 73 Händler-Quests (`docs/questline-masterplan.md`); Tages-/Wochenaufträge sind schon da.
- Stufentabellen `Loot_Tier1-3`: Tauschwaren mit Faktor 0,5 gewichten (sonst 46–75 % der Beute), danach `Build Suburbs Content` UND danach `Dustline > Build Enemy Roster`.
- Trophäen-Regel: erst bei Extraktion als „gefallen“ zählen (heute schon in der Leiche).
- Raid-HUD: Auftrags-Zeile im laufenden Raid; „worth X c“ im Inventar zeigt Grundpreis (nicht Ansehen/Verschleiß).
- Season Pass: Kosmetik-Vorschau am Charakter, Teaser vor Saisonstart, Texte in `strings.json`, Titel/Rahmen/Deko als Belohnungen; Raid über 04:00 soll zum Tag des Raid-Starts zählen.
- ~~Aufträge: Neu-Würfeln für 10 % und Treuekiste (Masterplan 11.1)~~: fertig (22.12.).

**P2**
- Kampf: Champion-Namen anzeigen, Schadenszahlen nach Platte, gespawnte Scavenger ohne Avatar, Nacht-Bonus (mvp-check P2-1).
- Suburbs: Bäume wiegen, Graffiti an Wänden, Laternenglow schwingt mit.
- Extraktions-Piepen (erzeugt, nicht angeschlossen), Gegner-Sound auf Handy prüfen.
- `docs/mvp-check.md` abhaken (Valeria, XP, Aufträge etc.), Progressions-Simulation nach Quests neu laufen lassen (`tools/economy/sim`).
- Industrial Zone (T10) erst, wenn Suburbs und Valeria sitzen.

## 4. Stolperfallen

- `Build Combat Content`, `Build Traders`, `Build Economy Content`, `Build Suburbs Content` setzen Werte zurück bzw. schreiben Prefabs neu. Nach Combat/Suburbs-Content immer `Build Enemy Roster`.
- Menüs `Set Up Raid Enemies`, `ContainerBuilder`, `RaidSceneryBuilder` zielen auf Szene „Raid“ = jetzt die NEUE Valeria. Nicht laufen lassen.
- Mehrere Agents im selben Editor: Unity-Sperre `scratchpad/unity.lock` (mkdir-Mutex) benutzen. Immer nur eigene Pfade committen (nie `git add -A`).
- Nicht im Repo, nicht von uns: `tools/Shorts/`, `Editor/Shorts/`, `ShowcaseCamera.cs`, `AgentScripts/`, Package-Dateien, geänderte `.png.meta`, `UI-ANFORDERUNGEN.md`, `Mat_EnemyMarker.mat`, `Stock_*.asset` (nur `minLevel: 0`).
- Spielstand vor Play-Mode-Tests sichern (`%USERPROFILE%\AppData\LocalLow\Otigo\Dustline\save.json` / `save.bak`), `Dustline.FreshStart` prüfen.
