# Übergabe: hier weitermachen

Wird nach jedem fertigen Block aktualisiert, committet und gepusht (Wunsch von Orhan: bei Session-Limit geht nichts verloren).
Start in einer neuen Session: pullen, diese Datei lesen, dann `session-notes.md`.

## Stand 20.12., PC: Soundeffekte (neu), Musik/Ambience noch offen

- **Soundeffekte** (Orhan wollte jetzt doch welche): 341 selbst synthetisierte WAVs (77 Sounds mit Varianten) in `Assets/_Project/Audio/Sfx` (Schüsse je Waffenklasse nah/fern, Explosion, Nachladen in Teilen, Hülsen, Einschläge je Material, Kugel-Vorbeiflug, Schritte gehen/rennen auf 7 Böden, Ausweichrolle, Treffer, UI-Tick). Sehr leise abgemischt (Schuss -14 dBFS Spitze, Schritte ca. -50 LUFS), Effekte-Regler Standard 70 %. Details, Pegeltabelle und Neubau: `docs/sound-design.md`.
- **Nicht angehört** (ich kann nicht hören, nur messen): Orhan bitte im Editor **Dustline > Audio Preview** oder im Cheat-Menü-Tab **Audio** durchhören und sagen, was zu laut/leise/künstlich ist. Änderungen: `tools/audio/params.py`, dann `python tools/audio/build_all.py`.
- Code: `Scripts/Audio` (AudioService, Sfx, FootstepTracker, SurfaceMap, UiSounds), die alte Laufzeit-Synthese (`FxSynth`) ist raus, `FxSynth.Sound`-Namen laufen über `Sfx.Legacy`. Tests: `AudioTests`.
- **Offen (Phase 2, noch nicht angefangen):** Musik (Base chillig, Raid mit Ebenen explore/alert/combat) und Umgebungsgeräusche (Tag/Nacht/innen/Camp), eigene Regler Musik 0,5 / Ambience 0,6 mit Stumm-Schalter. Weitermachen: Generator `tools/audio/music.py` + `ambience.py` (gleiche dsp.py), Ausgabe `Assets/_Project/Audio/Music|Ambience` (Importregeln stehen schon in `Editor/Audio/SoundLibraryBuilder.cs`: Musik Streaming, Ambience Compressed In Memory), Abspielen als eigener Teil im AudioService (Loops mit Überblendung), Zustandslogik als reine Klasse mit Tests. Extraktions-Piepen (`extract_beep`) liegt bereit, ist aber noch nicht angeschlossen.

## Stand 20.12. abends, PC: Valeria neu (WIP), Raid-Uhr, Boss-Totenköpfe auf der Minimap

- **Tutorial unverändert:** Die alte Valeria-Karte liegt byte-gleich als `Scenes/Raid_Tutorial.unity` (Kopie des Originals), der Tutorial-Raid lädt nur sie (`SceneNames.RaidTutorial`, HubController). Keine Uhr, keine Trupps, keine neuen Props dort. Test `ValeriaSceneTests.TutorialScene_IsTheUnchangedOriginalMap` (Start, Ausgang, 7 Gegner, 16 Kisten, Tutorial-Objekt) schützt sie.
- **Neue Valeria Village** (`Scenes/Raid.unity`, 112 m, Bauerntal): Lastwagen-Unfall am Start, Hof mit Scheune, Wasserturm und Windmühle, Kapelle, Dorf mit Brunnen und Laden, Ruine, alter Wachposten mit Wachturm, Lager des Scrap Warlord. Daten in `ValeriaLayout.cs`, Bau mit **`Dustline > Build Valeria`** (wiederholbar; NavMesh, Minimap-Bake, NavCheck). Eigener kleiner Bausatz `tools/blender/make_valeria_kit.py` → `Art/Models/Valeria` (Windmühle, Silo, Wachturm, Brunnen, Heu, Zaun, Tränke, Heuwagen, Ortsschild), Rest aus dem Suburbs-Kit. `ValeriaLife`: Lichter nachts, Rauch, Windmühle dreht.
- **Inhalt:** 3 Ausgänge (North Road immer offen; Creek Ford ab Minute 4; Radio Mast „Call-in“ 10 s laut, lockt Gegner), 27 Kisten mit Loot-Stufen (Straße 0, Hof/Dorf 1, Wachposten/Lager 2), 6 Trupps (Camp/Wache/Runde) inkl. Bomber, Marksman, Stürmer; Veteran/Champion je Zone über `SquadTiers`, Boss-Wache mindestens Veteran.
- **Raid-Uhr** (`RaidClock`, `RaidEscalation`, HUD `RaidClockView` links neben der Minimap): Valeria 12 min, Suburbs 20 min. Ab 60 %: Verstärkung vom Kartenrand (EnemyRoster, nie Scavenger, härter mit der Zeit), Warnung 2 min vorher, bei 100 % Sturm (alle Ausgänge offen, Call-in ohne Wartezeit), danach Overtime mit Jagd. Nur Text-Banner, keine neuen Sounds. Nicht im Tutorial, nicht in der Cheat-Arena.
- **Minimap:** roter Totenkopf am Boss-Heim (klein und groß), nur solange der Boss lebt; geschlossene Ausgänge grau, Name mit Status.
- **Ansehen:** Szene `Assets/_Project/Scenes/Raid.unity` im Editor öffnen, oder im Spiel Raid-Auswahl → „Valeria Village“.
- **Nicht gemacht / offen:** kein Play-Mode-Test der neuen Karte (Wege, Trupps, Uhr-HUD bei 2340x1080, Boss-Totenkopf, Kamera am Start) — das ist der erste Schritt morgen. Windmühlen-Rotor-Achse und die Höhe der neuen Blender-Teile nur in Blender geprüft. Cutaway in Kapelle/Laden/Scheune ungesehen. Performance (Draw Calls) ungemessen. `mvp-check.md` noch nicht abgehakt (P1-5, P1-8).
- **Weiter:** 1) Play Mode Valeria (Save sichern), Kamera/Startbereich, Trupps, Ausgänge prüfen. 2) Bei Bedarf `ValeriaLayout` anpassen, `Dustline > Build Valeria` neu laufen lassen. 3) Draw Calls messen, ggf. Dressing/Forest ausdünnen. 4) mvp-check aktualisieren.
- **Achtung:** Menüs, die auf die Szene „Raid“ zielen (`Set Up Raid Enemies`, `ContainerBuilder`, `RaidSceneryBuilder`, `TutorialBuilder` jetzt auf Raid_Tutorial), würden jetzt die neue Valeria verändern; nicht laufen lassen. `SuburbsBuilder` liest das Scavenger-Aussehen weiter aus Raid.unity (funktioniert, die neuen Scavenger tragen es).

## Stand 20.12., PC: 156 neue Item-Icons aus Raster-Sheets

- **Importiert** (`Assets/_Project/UI/Icons/<id>.png`, 512 x 512, Pipeline `tools/slice_sheets.py` + `tools/sheets/mapping.json`; Rohbilder in `Icon Dump/Gemini_Generated_Image_*.png`, nicht in Git): **P1 66/66** (alle schon im Spiel, `Dustline > Build Economy Content` neu gelaufen, Icons verknüpft statt Platzhalter), **P2 10/10, P3 15/15, P4 26/26, P5 39/39** (die Items dazu gibt es noch nicht im Spiel, die PNGs liegen bereit). Sheet-Zuordnung: 11 Dateien, kein Sheet doppelt (die Endungen „ (1)“/„ (2)“ sind weitere Seiten desselben Pakets, nicht Wiederholungen). Alle Zellen belegt, keine Lücken; nur `q_badge` hat „POLICE“ als Schrift im Bild (Vorgabe war kein Text).
- **Questitems (Kategorie Quest, noch nicht im Spiel):** `q_final_notice`, `q_dog_tag`, `q_nurse_logbook`, `q_badge`, `q_dispatch_crate`, `q_supply_ledger`, `q_icon_crate`, `q_patrol_plan`, `q_ammo_case`, `q_shipping_papers`, `q_pocket_watch`, `q_smuggler_book`, `q_captain_iou`, `q_cooler_box`, `q_foreman_dispatch`, `q_stolen_list`, `q_medical_reserve`, `q_red_notebook` (dazu Schlüssel, Karten, Baupläne `bp_*`, `stash_map_*`, `villa_safe_code`, `smelter_vault_card`).
- **Nicht geprüft:** Play-Mode-Screenshot (Lager/Shop) und volle EditMode-Suite, weil der Editor wegen fremder Audio-Dateien (`Scripts/Audio/SurfaceMap.cs`, CS0619) nicht kompilierte. `Build Economy Content` lief (69 Items, 66 mit neuem Icon, `Item_*.asset` committet; die drei `Stock_*.asset` hat der Lauf nebenbei mitgeändert, nicht committet). Texturen: `IconImportPostprocessor` setzt Sprite-Import automatisch.
- **Fehlt noch:** P6 (9), P7 (16), P8 (8), UI-Symbole (18) → neue Sheets nach gleichem Muster: Datei in `Icon Dump`, Eintrag in `tools/sheets/mapping.json` (Raster + IDs zeilenweise, `null` für leere Zelle), `python tools/slice_sheets.py --preview <Ordner>`, die IDs in `ITEMS` von `tools/import_icons.py` eintragen. Neue Items brauchen danach nur den Eintrag in `EconomyContent`, `Build Economy Content` nimmt `UI/Icons/<id>.png` automatisch.
- **Achtung:** `tools/import_icons.py` überspringt die Rohsheets (`Gemini_Generated_Image*`); es hat außerdem noch neuere Dateien aus `ErstellteIcons` (Buttons, Slots, `bld_*`, `sprite_*`, `ui_lock`) in der Warteschlange, die bisher niemand importiert hat.

## Stand 20.12., PC: Raid-XP, Tages-/Wochenaufträge, Raid-Abbruch zählt als Tod, „Nächstes Ziel“

- **Raid-XP (MVP-Check P0-3):** `RaidRewards` Kill 5 → 12, Extraktion 15 → 50, Lootwert/30 → /15 (Lootwert = Verkaufswert der mitgebrachten Items inkl. Safe). Valeria-Raid etwa 135 statt 50 XP. Simulation (`fix`, ohne Industrial, ohne die 90 Quests, ohne Karawane/Sammlungen), Regelmäßig: heute Level 10 an Tag 32, Waffe T3 Tag 49, 85 Wand-Tage → nur neue Raid-XP Tag 13 / 22 / 83 → **neue Raid-XP + 3 Tages- und 4 Wochenaufträge (gebaut) Tag 7 / 11 / 46**, Gelegenheit Level 10 an Tag 14 statt 147. Ziel der Analyse (Level 26 an Tag 30) braucht noch die Quests. Befehl: `node tools/economy/sim/sim.js fix --set industrial=false --set quests=null --set caravan=null --set collections=null --set dailies.perDay=3 --set xp.perKill=12 --set xp.extractBonus=50 --set xp.lootDivisor=15`.
- **Aufträge (P1-1)** `Scripts/Orders/`: Daten `Resources/Orders/orders.base.json` (gleiches Schema wie die Pass-Challenges + `name`, `xp`, `coins`, `crystals`; Zählen über `Pass.ChallengeCount`, das jetzt auch der Pass nutzt). Täglich 3 (leicht/mittel/schwer, 400–600 XP, 90–200 Münzen), wöchentlich 4 aus 7 (2000 XP, 300–600 Münzen, je 2 Kristalle = 8/Woche). Ziehung wie beim Pass (Seed = Tag/Woche, gleich für alle), Wechsel 04:00 bzw. Montag 04:00 (`LiveClock`), Fertiges wird beim Wechsel automatisch ausgezahlt. `needs`: `map:<id>`, `level:<n>`. Abholen sendet `quest_daily`/`quest_weekly` an den Pass. **Neue Aufträge/Events = weitere JSON-Datei in `Resources/Orders`** (Pools werden zusammengelegt, Validator prüft XP-Untergrenzen und Kristall-Deckel). UI: Geschenk-Fenster, neuer Reiter **Orders** (Daily Bonus | Orders | Season Pass | Challenges), Zeilen-Code mit den Challenges geteilt. Spielstand `SaveData.orders`.
- **Raid-Abbruch (P1-6):** `RaidManager.BeginRaidSave` schreibt beim Start einmal `raidInProgress` (nicht im Tutorial-Raid, Arena schreibt nie), `EndRaid` löscht es. Ist es beim Laden noch gesetzt (`GameState.ResolveAbandonedRaid`): wie Tod (Rucksack weg, 25 % Verschleiß, Safe bleibt, +1 Tod), Toast im Camp.
- **Nächstes Ziel (P1-2)** `Scripts/Progression/NextGoal.cs` (rein, getestet): Belohnung abholen → Händler-Rang bereit → Gebäude-Upgrade möglich → Skillpunkt → Händler-Aufgabe mit Fortschritt → offener Auftrag → Level-Tor → sparen auf Gebäude → Pass-Tier → Raid. Eine Zeile unter der Profilkarte (erst nach dem Camp-Tutorial) und im Raid-Ergebnis; Antippen öffnet das Fenster (aus dem Raid: zurück ins Camp, dann öffnen).
- Tests: `OrderBoardTests`, `NextGoalTests`, `RaidSaveIntegrityTests`. Offen: Tageswechsel mitten im Raid zählt zum neuen Tag; Neu-Würfeln (10 %) und Treuekiste aus Masterplan 11.1 nicht gebaut; Auftrags-Zeile im Raid-HUD (nur im Ergebnis).

## Stand 20.12., PC: Kampfdruck, vier neue Gegnertypen, Veteranen und Champions

- **Zielen (MVP-Check Befund 2, P1-3):** Gegner halten vor (`EnemyAim.LeadPoint`: Abfangpunkt aus Spieler-Geschwindigkeit und Kugelflugzeit, je Schuss mit Fehler `aimNoise`). Vorhalten je Typ: Scavenger 0 (bleibt dumm), Shotgunner 0,3, Tank/Stürmer 0,4, Warlord 0,5, Raider 0,6, Captain 0,75, Rifleman 0,85, Marksman 0,9. Kugeln statt überall 13 m/s: Scavenger 14, Warlord/Tank 15, Shotgunner/Stürmer 16, Raider 18, Captain 20, Rifleman 24, Marksman 32. Vorwarnung: das rote Glühen wie bisher plus eine dünne rote **Ziel-Linie** in den letzten 0,3 s der Vorwarnung (Raider, Rifleman, Captain, Warlord, Tank); der Marksman zeigt sie die ganze Vorwarnung (1,1 s) und **friert sein Ziel 0,25 s vor dem Schuss ein** (Linie wird weiß): wer dann die Richtung wechselt, wird verfehlt.
- **Trupp-Taktik:** Raider (50 %), Shotgunner (50 %), Stürmer (60 %) umkreisen den Spieler dauerhaft in eine Richtung, sobald ein Kamerad in 15 m kämpft (Flanke). Raider werfen eine Granate (`Grenade_Enemy`, alle 12 s) nur auf einen Spieler, der 2,5 s sichtbar hinter Deckung steht (`grenadeOnlyAtCover`). Tank feuert Salven von 10 Schuss und dreht sich dabei halb so schnell.
- **Rüstung (P1-4):** Teile wirken multiplikativ, Obergrenze 60 % (`Equipment.ArmorCap`, `Equipment.Stack`). Spätausrüstung 0,42/0,22/0,16 = 62 % → 60 %. Begründung: die volle Ausrüstung verlängert das Überleben um ×2,5 (vorher ×5 bei 80 %), jedes Teil zählt noch auf dem Weg zur Grenze, ein Raider-Trupp bleibt gefährlich.
- **Rail Gun:** 52 Schaden alle 0,6 s (vorher 140 / 1,6 s), 6 Schuss je Ladung (vorher 4), **durchschlägt 2 Körper und die Tank-Platte** (`WeaponDefinition.pierce`, `DamageFlags.Piercing`). Kein normaler Gegner stirbt mehr mit einem Schuss Standardmunition (Raider 2 Schuss / 0,6 s), Einzelziel-DPS 87 (AR 107), gegen Gruppen in Reihe die beste Waffe. Zugang über Kristallkisten unverändert.
- **Neue Typen** (Prefabs `Prefabs/Enemies/Enemy_Tank|Bomber|Stormer|Marksman`, Daten `ScriptableObjects/Enemies`, Rolle `EnemyDefinition.role`):
  - **Tank** 320 HP, 2 m/s, dreht 70°/s, Abstand 3–6,5 m, Tank-LMG 10 × 3,5 mit 14° Streuung, 0,8 s Vorwarnung. `TankPlate`: von vorn (120°) nur 35 % Schaden, der orange Kanister auf dem Rücken nimmt 130 %, Rail Gun und Explosionen ignorieren die Platte. Aussehen: Helm, Schwarz, Stahlplatte mit Warnstreifen, Schulterplatten, Größe 1,3.
  - **Bomber** („Sprengstoff“) 45 HP, 4,4 m/s (schneller als der Spieler), keine Waffe. Läuft auf den Spieler zu, zündet auf 2,2 m: blinkendes Licht, roter Ring mit dem Radius, 0,9 s Zündzeit, dann 45 Schaden in 3,5 m (am Rand 35 %), **trifft auch Gegner**. Wird er vorher erschossen, explodiert er 0,15 s später, wo er fällt. Explosionen treffen Westen ×3, deshalb Kettenreaktion bis etwa 3,5 m. `ExplosiveVest`, gelbe Weste aus Primitiven, Irokese.
  - **Stürmer** 90 HP, 4,6 m/s, kommt im Zickzack, Abstand 1,5–3,5 m, Scattergun 5 × 4 (26°), 0,3 s Vorwarnung. Blau, Schutzbrille, lange Haare.
  - **Marksman** 60 HP, 3 m/s, bleibt auf 12–17 m, 22 Schaden alle 3,2 s, Laser-Vorwarnung 1,1 s (siehe oben). Kapuze, Grün/Tarnhose, Ridge-Karabiner.
- **Stufen** (`EnemyTiers`, `RangedEnemy.SetTier`): **Veteran** ×1,45 HP, ×1,2 Schaden, +0,15 Vorhalten, Streuung ×0,8, nimmt 85 % Schaden, Größe 1,1, orange Schulterplatten und Ring am Boden, orange Lebensleiste, +1 Item aus `Loot_Tier2`. **Champion** ×2,4 HP, ×1,35 Schaden, +0,25 Vorhalten, nimmt 75 %, Größe 1,22, goldener Ring, goldene Schulterplatten, rotes Visier, Banner auf dem Rücken, +1–2 Items aus `Loot_Tier3`. Kosten: 2–5 Draw Calls je Elite (eigene Teile, ein geteiltes Unlit-Material je Farbe, keine Schatten).
- **Suburbs** (`SuburbsLayout.Squads`, Szene neu bestückt mit `Dustline > Place Suburbs Enemies`): Allee West Raider + Stürmer, Kirche 2 Scavenger + Bomber, Park Marksman + Scavenger (Runde), Supermarkt + Bomber, Schule Tank + Raider + Rifleman (Runde), Boss Captain + Raider + Stürmer. Stufen würfelt `SquadTiers` beim Laden von `Raid_Suburbs` je Trupp nach Zone (Eingang 0,05, Allee 0,3, Park 0,4, Markt 0,55, Schule 0,65, Sunset Heights 0,9): Veteran-Chance 5–41 %, Champion 0–11 %, höchstens ein Champion je Trupp, keiner am Eingang, die Boss-Wache ist mindestens Veteran.
- **Haken für andere Karten (Valeria, Industrial, Verstärkung):** `EnemyRoster` (Prefab-Namen, `Pick(difficulty, random)` → Typ + Stufe, Bosse nie, Tank ab 0,5, Marksman ab 0,3, Stürmer ab 0,2, Bomber ab 0,15; `Spawn(prefab, tier, pos, rot)`), `EnemyTiers.Roll/Escalation(minuten)` (ab Minute 4 +0,06 je Minute, max. +0,5), `SquadTiers.AssignSquad(brain, difficulty, bossSquad, random)`. Laufzeit-Zugriff auf alle Prefabs und Stufen-Loot: `Resources/Enemies/EnemyContent.asset`. Achtung: das Scavenger-Prefab hat keinen Avatar (die Szene-Scavenger tragen ihn), gespawnte Scavenger wären Kapseln; per Spawn lieber andere Typen nehmen. `Spawn` meldet den Gegner beim `RaidManager` an (Kills/XP).
- **Werkzeuge:** `Dustline > Build Enemy Roster` (nur Gegner-Werte, neue Typen, Kugeltempo, Rail Gun, `EnemyContent`, Cheat-Menü-Liste; wiederholbar; **nach `Build Combat Content`/`Build Suburbs Content` erneut ausführen**, die setzen die Raider-Granate zurück). `Dustline > Place Suburbs Enemies` (nur die Gegner der Suburbs-Szene neu, über `SuburbsBuilder.PlaceEnemies`). Neue Typen stehen im Cheat-Menü/Arena.
- **Zahlen** (Monte Carlo, `node tools/combat/combat-sim.js new|old`; 100 HP, Trefferquote und Zeit bis zum Tod bei 0 / 37 / 60 % Rüstung; „läuft“ = immer seitwärts, „Haken“ = Richtungswechsel alle 0,3–0,7 s, „geübt“ = Haken + Ausweichen am Ende der Vorwarnung):

| Gegner | steht | läuft seitwärts | Haken | geübt |
| --- | --- | --- | --- | --- |
| Scavenger | 100 %, 22 / 35 / 55 s | 0 % | 18 % | 7 % |
| Raider | 100 %, 16 / 25 / 39 s | 53 %, 30 / 47 / 74 s | 41 % | 28 %, 57 / 90 / 141 s |
| Rifleman | 100 %, 25 / 40 / 63 s | 76 %, 33 / 52 / 82 s | 46 % | 3 % |
| Shotgunner | 72 %, 15 / 24 / 38 s | 44 % | 48 % | 19 % |
| Captain | 100 %, 10 / 15 / 24 s | 75 %, 13 / 20 / 32 s | 52 % | 32 %, 30 / 48 / 75 s |
| Tank | 91 %, 12 / 19 / 30 s | 35 % | 39 % | 17 %, 64 / 101 / 159 s |
| Stürmer (auf 2,5 m) | 98 %, 8 / 13 / 20 s | 72 % | 72 % | 58 %, 14 / 22 / 34 s |
| Marksman | 100 %, 19 / 31 / 49 s | 76 % | 33 % | 0 % |

  Vorher (alle 13 m/s, ohne Vorhalten) traf seitwärts Laufen **0 %** bei jedem Fernkämpfer. Jetzt: Stehen und stur Laufen werden bestraft, Haken und Ausweichen halbieren bis dritteln den Schaden. Stürmer muss man töten oder auf Abstand halten. **Spieler gegen neue Gegner** (DPS-Tabelle MVP-Check): Tank von vorn AR 8,5 s / Pistole 42 s, von der Seite AR 3,0 s, von hinten AR 2,3 s / SMG 3,8 s, Rail Gun 3,6 s (7 Treffer); Bomber Pistole 5 Treffer ≈ 2 s, SMG 0,6 s; Stürmer Pistole 4 s, AR 0,8 s; Marksman Pistole 2,5 s, Rail 2 Schuss. Champion-Raider ≈ 270 effektive HP (AR 2,5 s).
- **Tests:** `CombatPressureTests` (Vorhalten, Rüstung, Platte, Durchschlag, Bomber-Kette, Typ-Werte, Stufen, Roster, Rail Gun, TTK-Grenzen), `BalanceTests` (Bomber ohne Waffe), `GearWearTests`/`HubDataTests` auf multiplikative Rüstung angepasst.
- **Offen:** Schadenszahlen zeigen den Rohschaden (nicht den von der Platte geminderten). Champions haben einen Namen (`EnemyTiers.ChampionName`), der noch nirgends angezeigt wird. Nacht-Bonus (P2-1) nicht gebaut. Am Handy nicht gespielt: ob die Ziel-Linie auf 6 Zoll gut lesbar ist und ob der Stürmer zu hart ist (Playtest-Frage).

## Stand 20.12., PC: Camp-Performance (Draw Calls)

- **Gemessen** im Play Mode bei 2340 x 1080 (`UnityStats`, Editor mit `PC_RPAsset`, dieselben Punkte vorher/nachher): Spawn 456 → 200, Mara/Zelt 394 → 180, Händlerreihe (4 Gebäude) 826 → 250 (SetPass 175 → 62), Händlerreihe mit offenem Lager-Fenster 847 → 266. Mit dem Handy-Asset (`Mobile_RPAsset`, zur Laufzeit umgeschaltet) nachher: 114 / 100 / 152 / etwa 170, also unter 200. Ein „vorher“ mit Handy-Asset wurde nicht gemessen (grob geschätzt 500 an der Händlerreihe). Am Gerät nicht gemessen.
- **Der Editor misst doppelt:** `PC_RPAsset` hat Depth- und Opaque-Texture an (kein Shader nutzt sie), dadurch zeichnet URP alles ein zweites Mal vor. Das Handy-Asset hat beides aus. Nicht angefasst (globale Einstellung); wer im Editor ehrlich messen will, schaltet `QualitySettings.renderPipeline` auf `Mobile_RPAsset`.
- **Gebäude, Stände, Zelt, Wegweiser** (`Scripts/Hub/CampMerge.cs`): die vielen Teile eines Modells (45 bis 100 Renderer) werden beim Aufbau zu einem Mesh je Aussehen verschmolzen (Shader, Farbe, Glätte, Textur, Schatten, Klasse), 10 bis 26 je Gebäude. Collider, `Interact`, Namen, Auswahl, Vorschau-Tönung (`PlacedObjectView`) und `HubInteractable` bleiben. Teile mit Animator werden nie angefasst.
- **OcclusionFader bleibt gleich:** Böden/flache Teile heißen danach `Floor Merged ...` (blenden nicht mit aus), Dächer `Deco_Roof Merged ...` (weichen aus, wenn der Spieler darunter steht), und `MergedBoundsHint` merkt sich die Kästen der Einzelteile, damit nur Teile ausblenden, die wirklich zwischen Kamera und Spieler stehen (kleiner Haken in `OcclusionFader.Refresh/LateUpdate`). Vorher/nachher-Screenshot der Händlerreihe verglichen: Boden bleibt fest, Dach wird durchsichtig wie vorher.
- **Szenerie:** `BaseEnvironment` (Kiefern, Felsen, Container, Sandsäcke) und Zaun (`Border`) werden zu 12/16-m-Chunks verschmolzen. Die großen Boden-Meshes bleiben, werfen aber keinen Schatten mehr (auch die Boden-Quads in `BaseWorld`). Teile unter 0,7 m werfen im Szenenkram keinen Schatten.
- **Gras und Kiesel** (`CampClutter`, aus `CampLife`): 170 einzelne Objekte → je 16-m-Chunk ein Mesh pro Sorte, unter Gebäuden ausgeblendet (baut nur geänderte Chunks neu). Gleiche Streuung wie vorher.
- **Animation nur im Bild:** Siedler und NPCs rufen `CharacterVisual.Tick` nur noch auf, wenn sie im Kamera-Frustum sind (`CampCulling.InView`, ein Frustum pro Frame).
- **Voraussetzung:** Alle Camp-FBX (`Buildings`, `Hub`, `Deco`, `Hub_Environment`) sind jetzt lesbar importiert (Read/Write), sonst bleibt ein Teil unverschmolzen und `CampMerge` warnt einmal. Das war auch für die Runtime-`MeshCollider` im Build nötig.
- **UI:** UI Toolkit macht im Camp nur etwa 6 bis 20 Draw Calls (offenes Lager-Fenster +18), kein Handlungsbedarf.
- Neu zu Gebäuden: Neue Modelle brauchen nichts, `PlacedObjectView` verschmilzt jedes. Teile, die später animiert werden sollen, bekommen einen `Animator`/`Animation` im Elternobjekt, dann bleiben sie einzeln.
- Tests `CampMergeTests` (13); EditMode 612/616, die 4 roten sind `RaidClockTests`/`ValeriaSceneTests` (Valeria-Arbeit, nicht von diesem Block). Nicht gepusht.

## Stand 20.12., PC: Suburbs lebendiger, Wege nach Sunset Heights, Schaukel

- **Bugs:** Die alte Schaukel hatte 2-cm-Ketten (aus der Spielkamera unsichtbar, Sitze schwebten); ersetzt durch `Swing_Fixed` aus `suburbs_life.fbx`, Sitze pendeln (`Anim_SwingSeat*`). Sunset Heights: Zaun hat jetzt 4 Öffnungen (`SuburbsLayout.FenceOpenings`): Haupttor 8 m mit Wrack-Van quer (Lücke ca. 3 m), Barrikaden, Wachposten (Schuppen, Sandsäcke, Laterne), schwingender Torflügel; Breschen West (x -53), Park (x -20, mit Trampelpfad `side_path` vom Park) und Ost (x 46). NavMesh: alle Öffnungen begehbar, Start bis Boss-Villa 175 m ≈ 44 s, Ausgänge unverändert (28 / 46 / 57 s).
- **Leben (Daten in `SuburbsDressing`/`SuburbsLayout`, Laufzeit in `SuburbsLife` und neu `SuburbsAmbience`):** 37 Props verdrahtet (`SuburbsKit.IsLifeProp`, Placer nimmt das Kind aus der FBX): Lager an den Camp-Trupps und drei verlassene Lager (Zelt, Plane, Feuer, Matratze, Laterne), Autoschlangen in einer Spur (Heights West, Allee Ost; `OnRoads`), Graffiti an Wänden, bunte Wäsche, Spielzeug, Wippe, Vogelscheuchen, Billboard, Bushaltestelle, Müllcontainer, Einkaufswagen, umgestürzte Bäume, Lichterketten am Platz. Tauben (heben als Schwarm ab), Ratten, Vogelschwärme starten ab und zu von selbst, Rauchsäulen (Villa, Allee, Scheune), Dampf, fliegendes Papier, roter Blinker auf dem Wasserturm, Windrad am Feld, flackernde Neonschilder (Kneipe, Tankstelle), laufender Van hinter dem Supermarkt, ferne Mündungsblitze am Kartenrand. Nachts: warmes Licht in etwa 45 % der Fenster (`Glow_Windows`, aus im Cutaway), Glühbirnen/Glut/Laternen (`Glow_Night`), alles unlit (kein Emission-Risiko). Drei Tote unter Planen mit Behälter (Bresche West, Lazarett vor der Turnhalle, Reisender an der Hauptstraße).
- Fix nebenbei: `Anim_*` bekommen kein `BatchingStatic` mehr (sonst würde Wäsche/Schaukel im Build einfrieren).
- **Draw Calls** (Editor, 2340 x 1080, ohne Gegner): Start 79, Platz 140 Tag / 145 Nacht (vorher mit 12 Tauben 234, deshalb kleine Tiere ohne Schatten), Allee 139, Markt 143, Schule 153, Heights 163, Kirche 187, Bresche West 208. SetPass 35 bis 50.
- Geprüft im Play Mode (Screenshots): Platz Tag/Nacht, Tor, Spielplatz, Lager Tag/Nacht, Villen nachts, Tote. Minimap neu gebacken. EditMode 539/539.
- **Offen:** Bäume wiegen sich nicht (statisch gebatcht). Graffiti nur grob an Hauswände gesetzt. Nicht am Handy gemessen.

## Stand 20.12., PC: Cheat-Menü, Arena und Aufnahme-Modus

- **Anleitung: `docs/cheat-menue.md`.** Nur Editor und Development Build. Öffnen mit F1, drei Fingern oder dem kleinen DEV-Knopf oben in der Mitte. Reiter Player (God mode, Infinite ammo/grenades, No reload, One-hit kill, Speed, Münzen/Kristalle/XP/Level, alles freischalten, Loadouts), Items (jedes Item geben/anziehen), Enemies (alle 6 Gegnertypen vor dem Spieler, Trupp, Kill all), World (Uhrzeit, Taschenlampe, Zeitlupe, Extraktion, Teleport), Arena, Record (Clean recording).
- **Arena:** Kampf-Sandbox auf Valeria oder Suburbs mit Loadout-Preset, Gegnerwellen (endlos möglich). Läuft auf einer Kopie des Spielstands ohne `SaveService` (`Cheats/ArenaSession`), der echte Spielstand wird nie geschrieben; die Raid-Szene beendet die Sitzung beim Verlassen. Auch `Dustline > Open Arena`.
- Code: `Scripts/Cheats/` (neu), Einzeiler in `PlayerWeapon` (Munition, Nachladen, Granaten), `PlayerController` (Tempo), `Health` (One-hit kill), `CheatMode` hängt das Menü an. Gegnerliste `Resources/Cheats/CheatContent.asset`. Tests `CheatTests` (10).
- Im Play Mode bei 2340 x 1080 geprüft: Menü im Camp, Arena in Suburbs (Wellen, God mode hält gegen Captain, Kill all, Nacht + Taschenlampe), Clean recording, Verlassen der Arena (Münzen der Arena nicht im Spielstand). Mit echtem Touch (drei Finger) nicht getestet.

## Stand 20.12., PC: Skill-Baum (T9)

- **Baum** (`Profile/SkillTree.cs`, `GameState.Tree`): 3 Zweige (Combat, Survival, Scavenger) × 4 Skills × 5 Stufen, Werte und Tabelle im GDD (Abschnitt Skill-Baum). 1 Punkt je Level, Stufe 5 kostet 2 → voller Baum 72, Level 50 füllt 68 %. Reihe t eines Zweigs braucht 3·t Punkte in diesem Zweig. Alle Effekte klein und gedeckelt (Plateau).
- **Verdrahtet:** Schaden, Feuerrate, Streuung, Nachladen (`PlayerWeapon`), Lärm (`NoiseBus`-Radius), Max-HP (`RaidManager.Start`), Heilung (`PlayerHealer.HealAmountOf`, auch Inventar), Ausweich-Abklingzeit (`DodgeAbility.Cooldown`), Durchsuchen/Aufdecken (`GameState.SearchTimeMultiplier`), Extraktionszeit (`ExtractionZone.HoldSeconds`), +1 Item mit Chance (`LootContainer.Open(random, chance)`), Safe-Zellen (`ApplyBuildingLevels`). Übungs-Skills und Baum werden multipliziert, mit Untergrenze (`SkillTree.*Floor`).
- **Punkte gehen nur noch in den Baum.** Die Übungs-Skills wachsen nur durch Benutzen (Reiter „Practice“, ohne +). Alte Spielstände: früher gekaufte Bonus-Level (`searchingBonus` ...) werden nicht mehr geladen, die Punkte sind wieder frei. `SaveData.treeRanks`, `treeRespecs` (fehlend = 0).
- **Reset:** 100 Münzen je Punkt, ×2 je Reset, max. 15 000; zweimal tippen. Ein kleinerer Safe schiebt Überzähliges ins Lager.
- UI: Reiter „Skill tree“ (Stil `Resources/UI/SkillTree.uss`, feste Kartengröße, + nur unsichtbar statt entfernt). Per Screenshot bei 2340 × 1080 geprüft. HubGuide öffnet bei freien Punkten den Baum.
- Tests `SkillTreeTests` (10), `Session6Tests` angepasst. Simulation: Konstanten (`survivalPerSkillPoint`, `lootPerSkillPoint`) bleiben als obere Schätzung, nicht neu gerechnet.
- Offen: Effekte nicht im echten Raid gespielt (nur EditMode + Screenshot). Kein Hinweis im HUD auf kürzere Extraktion. Nach Level 50 gibt es keine weiteren Punkte (Meister-Punkte aus dem LiveOps-Konzept wären der nächste Schritt).

## Stand 20.12., PC: Season Pass hinter dem Geschenk-Button (Mindestweg)

- **Spielbar:** Geschenk-Button öffnet `GiftWindow` (Tabs Daily Bonus | Season Pass | Challenges, ersetzt `DailyWindow`, Tagesbonus unverändert, Elder öffnet Daily-Tab). Punkt am Button zeigt die Zahl wartender Dinge (Tagesbonus, Stufen, Aufgaben). Stil `Resources/UI/Pass.uss`, feste Größen, per Screenshot bei 2340 × 1080 geprüft.
- **Code** `Scripts/Pass/`: `LiveClock` (Hochwassermarke im Spielstand `clockSeenUtc`, Tag ab 04:00 lokal, Woche ab Montag), `PassPack` (JsonUtility + Validator: V1–V9, Macht-Arten, Klemmen; ungültig = Pass unsichtbar, Warnung im Log), `PassMath`, `PassService` (SP, Tageslimit 400, Aufholen ×1,25, Aufgaben-Ziehung deterministisch, Abholen, Premium 180 Kristalle rückwirkend, Skip 15 bis Tier 25 max. 10, Überlauf, 72 h Gnadenfrist, Auto-Gutschrift, Saisonwechsel → `passHistory`), `Progress` (Ereignis-Bus), `SeasonPass` (Laufzeit-Klebstoff, `GameStateRewards`). `IPassPurchase` mit `CrystalPurchase`/`GrantPurchase`, Echtgeld nur Steckplatz (`iap_sku`).
- **Ereignisse verdrahtet:** Raid-Ende (`raid_extract`, `_value`, `_night`, `raid_death`, `kill`, `boss_kill`; nicht im Tutorial), Durchsuchen, Verkauf (`sell_coins` + `handin_tag/cat`), Händler-Rang (`quest_story` + Abgaben), Craft-Abholen, Tagesbonus (`daily_claim`).
- **Saison-Daten:** `tools/economy/pass/pk.se.staubwinter.json` = `Resources/Packs/` (Test prüft Gleichheit). Fenster jetzt **2026-12-14 bis 2027-02-08**, damit sie läuft. 10 Kosmetik (vorhandene Shop-Kosmetik als Platzhalter), keine Titel/Rahmen/Deko/Waffen-Looks, `metal_plate` (nicht im Spiel) ersetzt, Überlauf 80 Coins + 10 Scrap statt Wohlstand. `pass.js` OK.
- Tests `SeasonPassTests` (21), ganze EditMode-Suite grün (536).
- **Offen:** `quest_daily`/`quest_weekly` werden nie gesendet (gibt noch keine Tages-/Wochenaufträge). Raid über die Tagesgrenze zählt zum End-Tag. Kosmetik-Vorschau am Charakter, Teaser-Karte, Texte in `strings.json` (Name aus Pack-ID), Titel/Rahmen/Deko-Belohnungen (P9), Echtgeld (P14). Neue Saison: JSON in `Resources/Packs` legen, sonst kein Code.

## Stand 20.12., PC: Verschleiß (T3) und sicherer Container (T5)

- **Verschleiß** (`Profile/GearWear.cs`): Waffe und Rüstung (nicht der Rucksack) verlieren 1 % je Extraktion und 25 % je Tod (nicht im Tutorial-Raid). Gespeichert wird der verbrauchte Anteil `wear` (0 = neu), deshalb sind alte Spielstände automatisch 100 %. Der Wert hängt am einzelnen Stück: `GridInventory.Entry.Wear`, `ItemStack.Wear`, pro Slot in `Equipment`, auch beim Tauschen im Raid, Fallenlassen/Aufheben (`LootPickup.Wear`), Sortieren und in `SavedCell`/`SavedEquip`. Abgenutzte Stücke stapeln nie.
- **Kaputt (0 %)**: geht nie verloren, bleibt im Slot, gibt aber keinen Schutz bzw. die Waffe wird nicht benutzt (der Raid nimmt dann die Ersatzwaffe der Figur). Anziehen aus Lager oder Raid wird verweigert ("It is broken, repair it in the forge").
- **Reparatur**: neuer Reiter "Repair (n)" in Weapon Forge (Waffen) und Armor Forge (Rüstung), `Crafting/GearRepair.cs`. Kosten `ceil(Kaufpreis × verlorener Anteil × 0,2)`, mindestens 1 Münze, sofort. Erfasst getragene Stücke, Rucksack und Lager.
- **Anzeige**: dünner Balken unten im Item und im getragenen Slot (grün/gelb/rot, "BROKEN"), in der einzeiligen Detailzeile "durability 38%". Die Detailbox behält ihre feste Höhe.
- **Sicherer Container** (`Loot/SafeBox.cs`, `GameState.SafeBox`, `RaidManager.Safe`): eine Reihe, 4 Plätze + 1 je Locker-Level (`BuildingLevels.SafeSlots`, über `ApplyBuildingLevels` nach jedem Upgrade und beim Laden). Der Inhalt bleibt bei Tod und Extraktion und auch zwischen den Raids drin. Der Raid arbeitet auf einer Kopie, die erst beim Raid-Ende zurückgeschrieben wird. Nur Beute, keine Ausrüstung. Leiste unter dem Rucksack (Raid-Inventar, Kisten, Lager) mit Knopf "To safe"; der Rucksack zeigt dafür eine Reihe weniger, die Zellgröße bleibt.
- Tests `GearWearTests` (13), `SafeBoxTests` (8), EditMode 489/489 grün. Lager-Fenster im Play Mode bei 2340 x 1080 angesehen (Balken, BROKEN, Safe-Leiste, Detailzeile, Zellgröße unverändert). **Nicht im Play Mode geprüft:** Repair-Reiter in der Schmiede, Safe-Leiste im echten Raid und im Kisten-Fenster, Antippen von "To safe".
- Erledigt (Nachtrag): Ein Preis für alle Verkäufe in `GameState.SalePrice` (Ansehen-Bonus einmal, Verschleiß `price × (1 − 0,5 × wear)`, kaputt = halb); Händlerfenster zeigt den echten Preis plus Hinweis "+x % Renown, worn: -y %".
- Erledigt: Raid-Briefing warnt (nicht blockierend) bei Ausrüstung unter 30 % oder kaputt (`GearWear.Warnings`); Beute im Raid-Safe zählt bei Extraktion für `lootValue`/XP (nur der Zuwachs, `SafeBox.Gained`), bei Tod nicht.
- Nicht im Play Mode geprüft: Hinweiszeilen im Händler- und Raid-Fenster (nur EditMode-Tests).

## Stand 20.12., PC: Gebäude-Upgrades (T4/B5) und Ansehen (T8)

- **Gebäude bis Level 10** (`BaseBuilding/BuildingLevels.cs` Tabelle, `BuildingUpgrades` Zustand, `BuildingService` Prüfen/Bezahlen/Skip): Storage, Weapon Forge, Armor Forge, Locker. Kosten `500 × 1,75^(L−2)` Münzen plus etwa 10 % als Metall (6 %) und Elektronik (4 %), Bauzeit 5 min bis 24 h in Echtzeit (läuft offline weiter, `HubScreen` ruft jede Sekunde `Complete`), Spieler-Level 2/4/7/10/14/19/25/31/38, 2 Baumeister, Skip 1 Kristall je angefangene 15 min. Wirkung (eigener Vorschlag, Doku hatte keine): Storage +4 Spalten je Level (144 → 360 Zellen), Schmieden je Level 5 % schneller und ab Level 4/7/10 ein Platz mehr in der Warteschlange (3 → 6), Locker `SafeSlots` = 4 + 1 je Level (für T5). Händler wachsen weiter über ihre Ränge. Workbench (W3) kommt in `BuildingLevels.Upgradable` dazu, sobald es sie gibt.
- **Ansehen** (`Profile/Renown.cs`): Münzen spenden, Stufe n kostet `1500 × 1,12^n`, Teilspenden bleiben stehen. Belohnung ohne Kraft: +0,3 % Verkaufspreis je Stufe bis Stufe 50 (+15 %, in `GameState.SellFromStorage`), Rahmen um die Profilkarte (Rope 1, Bronze 10, Silver 20, Gold 35, Legend 50), alle 10 Stufen eine Camp-Deko (banner, campfire, tent, lamp, bench, tree). Die Preisanzeige im Händlerfenster zeigt noch den Grundpreis.
- **Oberfläche:** runder Hammer-Knopf oben rechts neben dem Geschenk (rot, wenn ein Upgrade startbar ist) öffnet `CampWindow` mit den Reitern Buildings und Renown. An einem upgradebaren Gebäude erscheint über dem Interact-Knopf „Upgrade Lv N“ und öffnet dessen Karte zuerst. Stil in `Resources/UI/Camp.uss`. Geschenk-Knopf bleibt frei für den Battle Pass. Per Screenshot bei 2340 × 1080 geprüft (beide Reiter, HUD an der Weapon Forge); Upgrade und Spende selbst nicht im Play Mode ausgelöst (nur EditMode-Tests).
- Spielstand: `SaveData.buildings`, `builders`, `renownLevel`, `renownProgress`, `renownDonated` (fehlend = Level 1 / 0). Tests `BuildingUpgradeTests` (11), `RenownTests` (6), EditMode 481/481 grün.
- Simulation `tools/economy/sim/config.js` (`fix`) auf die gebauten Werte gesetzt (Rohstoffe als Münzwert, Verkaufsbonus-Deckel 50): alle Gebäude Regelmäßig Tag 161 statt 151, Hardcore Tag 70 statt 69, Tage ohne Ziel bleiben 0 für Gelegenheit und Regelmäßig.

## Stand 20.12., PC: Progression T1, T2, T6, T7 (aus `docs/analyse-progression.md`)

- **T1 XP-Kurve:** `PlayerProfile.XpForLevel` = `350 + 160·s + 18·s²` (s = Level − 1). Level 10 = 12,6k, Level 50 = 890k XP gesamt (vorher 8,2 Mio.). Spielstände speichern nur die Gesamt-XP: alte Spieler steigen beim Laden auf, nichts geht verloren.
- **T2 Level-Tore:** `TraderRank.minLevel` (0 = Tabelle `TraderLevelGates` in `Trading/TraderRanks.cs`). Weapon Dealer 5/12/20/30, Armor Dealer 5/13/22, Quartermaster 2/6/12, Scrap Dealer 2/5/10. `TraderStock.SetRanks` schreibt die Werte beim nächsten Builder-Lauf ins Asset; bis dahin greift die Tabelle (kein Builder gelaufen). Händlerfenster zeigt „Requires level X“ als Bedingung mit Schloss, Ausbau-Knopf bleibt bis dahin gesperrt.
- **T6 Tagesbonus:** Fehltag hält die Serie an statt sie neu zu starten; Tag 7 gibt 10 statt 5 Kristalle.
- **T7 Karawane:** Kristall-Deckel 20 pro Woche (Orhan bestätigt). Karawane gibt es im Code noch nicht: nur `crystalWeeklyCap` in `tools/economy/data.js`, Spec, Katalog, Masterplan, LiveOps-Konzept angepasst.
- Simulation `fix` unverändert (stimmt mit der Analyse überein), `validate.js` OK. EditMode-Tests 451/451 grün. Nicht im Play Mode geprüft. Nicht gepusht.

## Stand 20.12., PC: Wirtschaft, Phase W2 (Tauschwaren, Loot, Trophäen)

- **Weitermachen mit `docs/baustelle-wirtschaft.md`.** Entscheidung: die Wirtschaft gilt (Coins, Kristalle, 4 Händler, Katalog-IDs).
- 69 neue Items (59 Tauschwaren inklusive der 3 Boss-Trophäen, 10 Wertsachen inklusive Gold Bar), 20 neue Barter-Deals, Tauschwaren in 10 Container- und Leichen-Tabellen, Trophäe beim ersten Boss-Sieg sicher, danach 25 % (im Spielstand `trophiesDropped`). Menü `Dustline > Build Economy Content`. Datenquelle: `node tools/economy/gen-cs.js` erzeugt `Scripts/Economy/EconomyContent.cs`.
- Icons und Weltmodelle sind geliehen (Platzhalter). EditMode-Tests 447/447 grün. Nicht im Play Mode geprüft. Nicht gepusht.

## Stand 20.12., PC: Minimap im Raid-HUD

- Spec `docs/superpowers/specs/2026-12-20-minimap-design.md`. Kleine Karte oben rechts links neben dem Rucksack (Valeria und Suburbs, nicht im Tutorial-Raid). Zeigt Spieler mit Blickrichtung und die Ausgänge, nie Gegner oder Beute. Ausgänge außerhalb des Ausschnitts kleben am Rand (Richtung). Antippen öffnet die ganze Karte groß mit Namen der Ausgänge, nochmal antippen schließt sie; das Spiel läuft weiter.
- Kein zweites Kamerabild zur Laufzeit: `Dustline > Bake Minimaps` rendert jede Raid-Map einmal von oben nach `Resources/Minimap/<Szene>.png` + `.asset` (`MinimapData`). Gegner, Kisten, Beute, Spieler und Fackeln werden dabei ausgeblendet, die Szenen bleiben unverändert. **Nach Änderungen an einer Map neu backen.** Ausrichtung wie die Spielkamera (45°), nicht nach Norden. Nachts bleibt die Karte hell (UI).
- Code: `Scripts/UI/Minimap/` (`MinimapMath`, `MinimapData`, `MinimapView`), `Editor/MinimapBaker.cs`, 3 Zeilen in `RaidHud`. Tests `MinimapMathTests` (8).
- Geprüft im Play Mode bei 2340 x 1080 (Suburbs klein und groß, Valeria klein): kein Überlappen mit Lampen-Knopf (Abstand knapp 15 px) und Rucksack; Pfeil zeigt richtig. Die große Karte deckt die Munitionsanzeige teilweise ab. Antippen selbst nicht mit echtem Touch getestet (per Skript geöffnet). Auf 21:9-Handys (2520 x 1080) rückt der Lampen-Knopf an die Karte heran, dort prüfen.

## Stand 20.12., PC: Fixes nach Orhans Test (Nachtleuchten, Inventar, Cutaway, Laternen)

- **Nachtleuchten entfernt** (Spec `docs/superpowers/specs/2026-12-20-remove-night-glow.md`): `NightGlow`, `NightGlowKind`/`NightGlowStrength`, die Haken in `DayNightCycle` und `LootPickup` sowie `RangedEnemy.Spawned`/`AnnounceSpawned` sind weg. Taschenlampe, Dunkelheit, Laternen und `NightSight` bleiben. Damit entfällt auch das `_EMISSION`-Build-Risiko aus Teil 2.
- **Inventar springt nicht mehr:** Die Detailbox unter dem Rucksack hat eine feste Höhe (`InventoryWindow.DetailMin` 160), Beschreibung einzeilig mit "...", Knöpfe in einer Zeile. Vorher wuchs die Seite beim Antippen, `ModalHost.Fit` skalierte sie, die Zellen änderten die Größe. Im Play Mode geprüft (2340 x 1080): Zelle 118 vor und nach Auswahl.
- **Cutaway:** Teile im Raum höher als 2,5 m (`CutawayMath.RoomMaxHeight`) gehören jetzt zum Dach: Kirchturm samt Spitze, Balkenband der Kneipe, Gesimsband der Schule. Die blieben vorher als "Inside" fest stehen und verdeckten den Spieler. Dazu blendet `OcclusionFader` Gebäude mit `FadeGroup` auch über 14 m aus (Kirche, Schule, Supermarkt). Suburbs neu gebaut. Neuer Test `Greybox_EveryCutaway_OpensInTheMiddle_AndItsRoomStaysLow`. Im Play Mode gesehen: Kirche, Schule, Supermarkt, Kneipe, Bäckerei, Haus h07.
- **Gegner-Beute:** funktioniert. Gegner lassen nichts fallen, die Leiche wird wie eine Kiste durchsucht. In Suburbs alle 5 Gegnertypen getötet, jede Leiche hatte 3 bis 10 Items. Valeria nutzt dieselben Leichen-Daten (nur in den Assets geprüft).
- **Laternen** in Suburbs: Intensität 12, Reichweite 11 (vorher 3,5 / 8,5), um 23:00 per Screenshot geprüft. Auf dunklem Asphalt bleibt der Lichtfleck schwach. Hinweis: Der Mobile-Renderer ist Forward mit 4 Zusatzlichtern pro Objekt, große Boden-Meshes bekommen am Handy evtl. nicht jede Laterne ab.
- Minimap nach dem Suburbs-Neubau neu gebacken. EditMode-Tests: 443/447, die 4 roten sind `EconomyTests` der laufenden Wirtschafts-Arbeit (nicht von diesem Block).

## Stand 20.12., Mac: Wirtschaft, Phase W1 (Baustelle)

- **Weitermachen mit `docs/baustelle-wirtschaft.md`**: Stand, Entscheidungen, offene Frage (Questline-Katalog gegen Wirtschaft, vor W2 klären) und der genaue Plan für W2. Kein Nahkampf, nur Schießen (Orhan). Entwurfsdaten und Generatoren in `tools/economy/`.

- Spec `docs/superpowers/specs/2026-12-20-economy-design.md` (Entscheidungen in Abschnitt 18 und 19), voller Katalog mit 231 Items `docs/wirtschaft-katalog.md`, Artifact https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat). Nicht gepusht.
- W1 gebaut: `ItemTag` (Flags) am `ItemDefinition`, `ItemCategory.Barter` und `.Component` am Ende, `Economy/PriceRules` (Basiswerte, Bonus-Obergrenzen, `Baseline`-Preise und -Tags), `Economy/EconomyChecks` (Barter-Band, Aufschlag, Rezepte, Seltenheits-Reihenfolge). Menü `Dustline > Apply Economy Baseline`; `Build Traders`, `Build Weapon Pack` und `Build Combat Content` rufen es am Ende auf, damit sie die Preise nicht zurücksetzen. Neue Preise bei Wertsachen (40 / 110 / 260) und Rüstung (4× Verkaufswert). Die 9 Barter-Deals, die Geld druckten, zahlen jetzt genug (vorerst nur mit vorhandenen Items). `EconomyTests` (13), alle 436 EditMode-Tests grün.
- Die Gemini-Liste für die 180 neuen Icons liegt in `Icon Dump/Anforderungen/ICON-LISTE-WIRTSCHAFT.md`, nach Paketen und Phasen sortiert. Für neue Items muss `tools/import_icons.py` die IDs in `ITEMS` kennen, sonst landen sie in `Resources/Icons`. Das in W2 mit den Items erweitern.
- Nächster Schritt: W2 (Tauschwaren als Assets, Loot-Tabellen mit Tags, Boss-Trophäen), dann W3 (Werkbank als eigenes Gebäude).

## Stand 20.12., Mac: Tag-Nacht-Zyklus, Teil 2 (Licht und Hervorhebung)

- Spec: `docs/superpowers/specs/2026-12-20-day-night-part2-light-design.md`, Plan: `docs/superpowers/plans/2026-12-20-day-night-part2-light.md`. EditMode-Tests 436/436, nicht gepusht.
- **Taschenlampe** (`PlayerFlashlight`): Spotlicht am Spieler (12 m, 50°, Intensität 8, 15° nach unten), ohne Schatten, ohne Batterie. Knopf im Raid-HUD über dem Nachladen-Knopf (gedimmt = aus), am PC Taste F. Geht beim Raid-Start an, wenn es dunkel ist (`NightLights.On`, ab Darkness 0,5).
- **Dunkelheit:** neues Feld `SkyState.Darkness` (Tag 0, Abend 0,2, Dämmerung 0,6, Morgengrauen 0,5, Nacht 1). `DayNightCycle.Darkness`/`LightsOn`/`CurrentDarkness` und das statische Event `DarknessChanged` (etwa einmal pro Spielminute; in OnEnable abonnieren, in OnDisable abmelden). Die Nacht ist deutlich dunkler (Mond 0,22, Ambient halbiert).
- **Nachtleuchten** (`NightGlow`): Gegner (0,3), Container (0,3) und Beute (0,6, in Seltenheitsfarbe) leuchten nachts leicht in ihren eigenen Farben, über eigene Materialkopien mit Emission. Geteilte Materialien bleiben unberührt, tags gibt es keine Kopien. Hängt sich beim Raid-Start an alles in der Szene, an gespawnte Beute (`LootPickup`) und an später erscheinende Gegner (`RangedEnemy.Spawned`); das greift erst, wenn jemand `RangedEnemy.AnnounceSpawned` aufruft, heute ruft das niemand.
- **Gegner-Sicht:** `RangedEnemy.DetectionScale` (Hook von fc) = `NightSight.Scale`: nachts mit Lampe × 1,5, ohne Lampe × 0,7, tags × 1. Gemessen: 13 / 19,5 / 9,1 m bei Grundwert 13.
- **Laternen und Feuertonnen** in Suburbs (fc, `SuburbsLife`) gehen über `LightsOn` nachts an. Die Lichtkegel der Straßenlaternen sind zu schwach (Intensität 1,4), Hinweis an fc ist raus.
- **Abnahme im Play Mode** (echter Ablauf, Valeria und Suburbs): Beute und Container ohne Lampe am Leuchten gut erkennbar. Gegner ohne Lampe grenzwertig (bis etwa 8 m über roten Schal oder Helm). Mit Lampe ist im Kegel alles klar. Um 13:00 leuchtet nichts. Keine Konsolenfehler.
- **Risiko vor Geräte-Build:** `NightGlow` schaltet `_EMISSION` zur Laufzeit ein. URP kann diese Shader-Variante im Build weglassen, dann leuchtet auf dem Handy nichts. Prüfen, Gegenmittel steht im Plan (Material mit Emission unter `Resources/` oder Shader-Variant-Collection).
- Nicht getestet: Verhaltenstest der Gegner-Reaktion mit und ohne Lampe (Gegner über 10 m sind außerhalb des Bildes), Tutorial-Raid, 2340 x 1080, Dorfplatz mit mehr als 4 Lichtern plus Lampe, Feuertonnen-Licht. Die Lampe schaltet sich nur beim Raid-Start automatisch an; wird es während eines Tag-Raids Nacht, muss der Spieler sie selbst einschalten.
- **Offen:** Teil 3 (stärkere Gegner, besserer Loot, XP-Aufschlag bei Nacht) braucht einen eigenen Spec.

## Stand 20.12., Mac: Tag-Nacht-Zyklus, Teil 1 (Zyklus und Optik)

- Spec: `docs/superpowers/specs/2026-12-20-day-night-cycle-design.md`, Plan: `docs/superpowers/plans/2026-12-20-day-night-cycle.md`. Nicht gepusht. EditMode-Tests 351/351.
- Im Raid-Fenster wählt der Spieler "Day" (Start 13:00) oder "Night" (Start 22:00), Zeile "TIME" über "Deploy". Die Uhr läuft im Raid weiter (1 Min real = 30 Min Spiel) und steuert Sonne/Mond und Ambient. Gilt für Valeria und Suburbs, nicht fürs Camp. Tutorial-Raid ist immer Tag (`HubController` setzt die Wahl zurück). Die Wahl gilt nur für die Sitzung, nicht im Spielstand.
- Code: `Scripts/Raid/DayNight/` (`TimeOfDay`, `SkyKeyframes`, `RaidTimeChoice`, `DayNightCycle`). `DayNightCycle` legt sich bei **jedem** Szenenwechsel selbst an (`sceneLoaded`-Haken), aber nur wo ein `RaidManager` ist, und schreibt jede Spielminute Licht und Ambient. Keine Szene wurde geändert.
- Prüfen: im Play Mode am Objekt "Cheat Mode" das Feld "Hour" einstellen und "Set Hour" drücken (oder `DayNightCycle.Instance.SetHour(h)`).
- **Wichtig, Vorläufer-Lücke:** `SceneLook` läuft nur für die erste geladene Szene. Im echten Ablauf Boot → Camp → Raid gibt es in Raids deshalb kein "Scene Look Volume" und kein Post-Processing (Tonemapping, Bloom, Vignette; Kamera `renderPostProcessing = false`). Entscheidung von Orhan: Post bleibt aus (Handy-Performance). Darum sind die Werte `Exposure` und `Temperature` in `SkyKeyframes` im echten Ablauf wirkungslos (sie wirken nur, wenn ein Raid die erste Szene ist, z. B. beim direkten Öffnen im Editor). Die Keyframes sind für den Fall ohne Post-Processing per Augenmaß abgestimmt, nur über Sonnenfarbe, Intensität und Ambient. Wer SceneLook später für jede Szene laufen lässt, muss die Keyframes neu abstimmen. Auch der Tag-Anker (13:00) übernimmt die SceneLook-Sonne und -Ambientwerte, die im echten Ablauf bisher nicht galten.
- Look (Valeria, Suburbs): Tag wie SceneLook, Abend rot-braun mit langen Schatten (der Pfad wirkt dabei stark gesättigt rot, Geschmackssache), Morgen malvenrosa und klar anders als der Abend, Nacht blau und lesbar mit etwas mehr Pfadkontrast.
- **Nacht-Lesbarkeit geprüft (20.12., Valeria und Suburbs, ohne Post, Screenshots 13:00 / 20:30 / 23:00 / 02:00 / 05:00):** Gegner **grenzwertig**: dunkle Körper auf gleich dunklem Boden, nur roter Schal oder Helm fallen auf (am schlechtesten um 20:30 sowie 23:00 bis 02:00); schießende Gegner blitzen gelb und sind immer gut zu sehen. Container **grenzwertig**: Versorgungskiste und Medizinkiste lesbar, Seesack und Waffenkoffer ohne Akzentfarbe nachts fast nicht. Abgelegte Beute **am schwächsten**: winzig, ohne Leuchten oder Seltenheitsfarbe, dunkle Teile (Platine, Stoff, Schrott, Metall) nachts kaum zu sehen. Brennende Fässer in Suburbs beleuchten ihre Umgebung gut. Heißt für Teil 2: bevor die Nacht dunkler wird, brauchen Gegner, Container und Beute eine Hervorhebung (Randlicht, Umriss oder Seltenheits-Leuchten), sonst wird es unspielbar. Ein getöteter Gegner ließ im Test keine Beute fallen (Beute wurde per Skript erzeugt, das nochmal prüfen). Screenshots lagen im Scratchpad der Session, nicht im Repo.
- Nicht getestet: Tutorial-Raid im Spiel (braucht frischen Spielstand), 2340 x 1080 (getestet bei 1280 x 720), Cutaway-Räume und Wege in Suburbs bei tiefer Sonne.
- Der Tag-Anker-Test pinnt die Keyframe-Werte an die `SceneLook`-Zahlen als Literale. Ändert jemand `SceneLook.cs`, muss `SkyKeyframes.Day` von Hand nachgezogen werden.
- **Offen:** Teil 2 (Taschenlampe, Laternen und Feuertonnen nachts, dunklere Nacht) und Teil 3 (stärkere Gegner, besserer Loot, XP-Aufschlag bei Nacht) brauchen je einen eigenen Spec. Keine Uhr im HUD.

## Stand 20.12., Mac: Tungelheim Suburbs, Inhalt und Gegnerleben (Meilenstein 4)

- Spec `docs/superpowers/specs/2026-12-20-suburbs-content-design.md`, Plan `docs/superpowers/plans/2026-12-20-suburbs-content.md`. EditMode-Tests 418/418 (inklusive der Tag-Nacht-Tests). Nicht gepusht.
- Beute nach Zone: Kisten bekommen Bonus-Items aus `Loot_Tier1` bis `Loot_Tier3` (`SuburbsLayout.LootTier`: Ortseingang 0, Altdorf und Park 1, Supermarkt und Schule 2, Sunset Heights 3). Neuer Menüpunkt `Dustline > Build Suburbs Content` baut Stufen-Tabellen und Captain. **Achtung:** `Dustline > Build Combat Content` setzt Preise, Rezepte und Händler-Bestand auf seine alten Startwerte zurück, nur gezielt benutzen.
- Block Captain (`Enemy_Captain`): 650 Lebenspunkte, Sturmgewehr mit 3er-Salven, Granaten, Mütze und Brille, Leiche mit 1 bis 2 Items ab Epic. Zwei Raider bewachen ihn.
- Gegnerleben (Schicht 1 der Lebendig-Spec): `EnemyMind` (Routine, Alarm, Kampf, Suche 8 s, Rückkehr), `SquadBrain` pro Trupp, `NoiseBus` (Spielerschuss 22 m, Gegnerschuss 14 m, Explosion 28 m). Routinen: Lager am Feuer (Ortseingang, Allee West), Wache (Kirche, Supermarkt, Boss), Patrouille (Linden Allee, Park, Schulhof). Gegner halten Abstand zueinander; wer blockiert ist, gilt als angekommen. Valeria ohne Trupps unverändert.
- Im Play Mode gesehen: Patrouille läuft die Runde mit Pausen, ein Schuss holt den Supermarkt-Trupp, der sucht und kehrt zurück; Kampf, dann Spieler weg: Nachsetzen, Suche, Rückkehr.
- Balance: Raider-MP 4 statt 5 Schaden pro Kugel (drei Raider brauchen rechnerisch 5,5 s für 100 Lebenspunkte). Gilt auch in Valeria.
- Haken für Tag-Nacht Teil 2: `RangedEnemy.DetectionScale`, `RangedEnemy.Spawned`. Laternen und Feuertonnen in den Suburbs leuchten nur nachts (`NightLights.On`).
- Offen: echtes Durchspielen mit Touch, Spielgefühl der Gegner (Abstände, Tempo), ob die Captain-Beute zu großzügig ist.

## Stand 20.12., Mac: Tungelheim Suburbs, Innenräume und Cutaway (Meilenstein 3)

- Spec `docs/superpowers/specs/2026-12-20-suburbs-interiors-design.md`, Plan `docs/superpowers/plans/2026-12-20-suburbs-interiors.md`. Branch `suburbs-greybox`, **nicht gepusht**. EditMode-Tests 359/359.
- Cutaway: Steht der Spieler in einem Gebäude, verschwindet das Dach, die zwei zur Kamera zeigenden Wände werden halb durchsichtig, die hinteren bleiben (`BuildingCutaway`, `CutawayMath`, neu `OcclusionFader.Hold/Release`). Bei der Tankstelle gilt nur der Shop als Raum.
- Fader-Fix: `FadeGroup` markiert ein Set-Piece. Vorher wurden in den Suburbs alle Häuser bzw. alle Bäume gemeinsam durchsichtig, weil sie unter demselben Elternobjekt hängen.
- Möbel an den Wänden aller Häuser (Bett, Schrank, Küche, Tisch, Sofa, Regal, Fernseher), Supermarkt mit Regalreihen und Kassen, Kirche mit Bänken und Altar, Schule mit Tischen und Tafel, Turnhalle mit Matten und Kasten, Kneipe, Bäckerei, Tankstellen-Shop, Villen mit Kamin, Boss-Villa mit Tresor und Barrikaden, Scheune mit Heuballen. Große Möbel haben Kollision (Deckung). Wasserturm bei (-74, 48).
- Im Play Mode gesehen: Haus h07 innen, Supermarkt. Draw Calls in Gebäuden 175 bis 207 (leicht über dem Ziel 160).
- Nächster Meilenstein: 4 Inhalt (Loot-Stufen pro Zone, Trupps mit Wache und Patrouille, Block Captain, Balance).

## Stand 20.12., Mac: Tungelheim Suburbs, Dorf und Baukasten (Meilenstein 2)

- Map auf 160 x 160 m vergrößert und als Dorf angelegt: gekrümmte Straßen, Dorfplatz mit Kirche, Brunnen, Kneipe und Bäckerei, 14 Häuser auf Grundstücken (zur Straße gedreht), Park mit Teich, Supermarkt mit Parkplatz, Schule mit Turnhalle, Villen hinter dem Tor, Feld mit Scheune, Schrebergärten, Bahndamm, Waldrand. Spezifikation `docs/superpowers/specs/2026-12-20-suburbs-village-design.md`, Plan `docs/superpowers/plans/2026-12-20-suburbs-village.md`. Branch `suburbs-greybox`, **nicht gepusht**.
- Daten: `SuburbsLayout` (Grundstücke, Landmarks, Straßen, Flächen), `SuburbsKit` (Modellnamen und Maße), `SuburbsDressing` (Seed 1312: rund 790 Zäune, Hecken, Bäume, Autos, Laternen, Bänke, Spielplatz, Schuppen, Feuertonnen, Straßensperren; nie auf Straßen, vor Türen oder an Containern, Ausgängen und Trupps).
- Blender: `tools/blender/make_suburbs_kit.py` (3 Haustypen x 4 Farbsets, 12 Landmarks) und `make_suburbs_props.py` (25 Props, Katze, Hund, Krähe), je Teil eine FBX in `Art/Models/Suburbs/`. In Blender per `exec(open(pfad).read())`, danach `asset refresh` und `Dustline > Build Suburbs (Greybox)`. Fehlt ein Modell, setzt der Builder eine Greybox-Box ein.
- Builder in Teilen: `SuburbsGeometry` (Boden, Straßen, Blocker, Wald), `SuburbsKitPlacer` (FBX, `COL_` → Collider), `SuburbsChunkMerger` (niedriger Kleinkram pro 16-m-Chunk und Material verschmolzen; hohe Teile wie Bäume bleiben einzeln, damit der `OcclusionFader` sie einzeln ausblendet; der Fader überspringt `Chunk `-Objekte).
- Leben (`SuburbsLife`): Rauch aus jedem dritten Schornstein, flackernde Laternen, Feuertonnen, wehende Wäsche, Laub und Staub, Krähen fliegen bei weniger als 6 m auf, Katzen und Hunde streunen. Nur was im Bild ist, wird bewegt. Im Play Mode gesehen: Hund, Laub, Rauch, 18 Krähen (fliegen auf), 7 Katzen, 4 Hunde.
- Laufzeiten vom Start (NavMesh, 4 m/s): Bus Hall 113 m ≈ 28 s, Drain Outlet 185 m ≈ 46 s, Rail Crossing 227 m ≈ 57 s. Ein Test hält sie in ihren Fenstern.
- EditMode-Tests 343/343 grün (inklusive der Tag-Nacht-Tests aus der anderen Session).
- **Performance-Durchgang (20.12., vor Meilenstein 3):** Im Editor gemessen an Start, Platz, Allee, Markt, Schule, mit Gegnern und Schatten: vorher 340 bis 918 Draw Calls, jetzt 84 bis 152 (SetPass 32 bis 53, Schattenwerfer 12 bis 37). Maßnahmen:
  - Häuser und Landmarks: je Dach, vier Wandseiten, Innen ein Renderer (`SuburbsMeshMerge`). Hohe Einzelteile (Bäume, Laternen) ein Renderer pro Teil, niedriger Kleinkram ein Mesh pro 16-m-Chunk. Alle Kit-Farben in einer Palette (`SuburbsPalette`, 32x32-Textur, ein Material). Kleinkram unter 1,4 m wirft keinen Schatten.
  - Schatten global: 24 m, 1 Kaskade (vorher 34 m, 2), in Camp und Valeria per Screenshot geprüft.
  - Figuren: alle Teile zur Laufzeit zu einem SkinnedMesh mit eigener Mini-Farbtextur gebacken (`CharacterBake`, aufgerufen von `CharacterVisual.Apply`/`SetExtras`), Waffen ebenso. Animation, Blinzeln, Kosmetik und Treffer-Blitz (setzt dafür eine weiße Textur) laufen weiter. Im Editor außerhalb von Play bleiben die Einzelteile (Vorschauen, Porträts). `Character.fbx` und die Item-Modelle sind dafür lesbar importiert.
  - Das Camp hat noch etwa 500 Draw Calls (Camp-Kleinkram, UI), nicht Teil dieser Runde. Am Gerät nicht gemessen.
- Nicht geprüft: Valeria nach diesen Änderungen (nur `OcclusionFader` und `CampLife` wurden angefasst, `CampLife` mit gleichen Werten), echte Touch-Eingabe, Gegner in den neuen Häusern.
- Nächste Meilensteine: 3 Innenräume mit Cutaway (Wände heißen `Wall_Front/Back/Left/Right`, Dächer `Deco_Roof*`), 4 Inhalt und Block Captain, 5 Performance.

## Stand 20.12., Mac: Tungelheim Suburbs, Greybox (Meilenstein 1)

- Neue Map `Raid_Suburbs.unity`, 110 x 110 m, in der Raid-Auswahl spielbar. Spezifikation: `docs/superpowers/specs/2026-12-19-suburbs-map-design.md`, Plan: `docs/superpowers/plans/2026-12-19-suburbs-greybox.md`. Branch `suburbs-greybox`, **nicht gepusht**. EditMode-Tests 298/298.
- Alle festen Daten in `Scripts/Raid/Maps/SuburbsLayout.cs` (Gebäude, Blocker, 3 Ausgänge, 8 Trupps, 25 Container). `Dustline > Build Suburbs (Greybox)` baut die Szene neu (kopiert `Raid.unity`, leert Valeria, Boxen und hohle Häuser, Start, Ausgänge, Container, Gegner, NavMesh). Sicher wiederholbar. Bricht mit Fehlermeldung ab, wenn eine offene Szene ungespeichert ist (kein Dialog, der die CLI blockiert). Szene nie auf der Platte ändern, solange sie offen ist.
- Gegner laufen jetzt um Wände (`EnemyNavigator`, NavMesh) und schießen nur mit freier Linie. Ohne NavMesh (Valeria) unverändert. Im Play Mode geprüft: Trupp im Haus läuft durch die Tür ums Haus und schießt erst mit freier Sicht.
- NavMesh wird nur aus Objekten unter `Suburbs Level` gebacken. Feste Objekte brauchen einen `NavMeshModifier` (Area „Not Walkable"), sonst entstehen begehbare Inseln auf Dächern.
- Stolpersteine: `NavMeshPath` darf nicht im Feld-Initializer eines MonoBehaviour entstehen (deshalb legt `EnemyNavigator` ihn erst beim ersten Pfad an). Die Follow-Kamera übernimmt ihren Abstand aus der Szene, deshalb verschiebt der Builder sie mit dem Spieler. Scavenger-Prefab hat kein Aussehen, der Builder kopiert es von einem Valeria-Scavenger.
- Laufwege vom Start (NavMesh-Pfadlänge bei 4 m/s, nicht von Hand gelaufen): Bus Hall 26 m ≈ 7 s, Drain 109 m ≈ 27 s, Rail Crossing 147 m ≈ 37 s. **Offen für Orhan:** Bus Hall liegt laut Spezifikation „nah am Start“, mit 7 s ist sie aber fast ein Sofort-Ausgang. Der Plan nannte 25 bis 60 s.
- Der Boss ist vorerst der Scrap Warlord als Platzhalter (`SuburbsLayout.BossPrefab`). Block Captain kommt in Meilenstein 4.
- Nächste Meilensteine (je eigener Plan): 2 Baukasten in Blender, 3 Innenräume mit Cutaway und Landmarks, 4 Inhalt (Loot, Trupps, Block Captain, Balance), 5 Performance-Durchgang.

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

## Stand 19.12., Mac: Playtest-Anpassungen (Reihenfolge von Orhans Liste)

Erledigt und gepusht: Loot-/Rucksack-Fenster ohne großes Seitenpanel (schmale Leiste unten, größere Zellen), statischer Ladebildschirm mit neuem Balken, XP etwa auf ein Drittel (Level 2 = 600, Level 3 = 1300 XP, ein Raid gibt 30 bis 60), Tutorial-Zeiger ignoriert Ziele, die nicht wirklich sichtbar sind, Shop mit Kategorie-Kacheln (Shop / Kategorie / Dinge), größere Icons in der Schmiede-Warteschlange und bei den Ausrüstungs-Slots.

Händler (`Trading/Dealers.cs`, Shop > Trading): Quartermaster (Trader Post, kauft Verbrauchsgüter und Munition, verkauft wie bisher) plus drei neue baubare Händler, die nur kaufen: Weapon Dealer (Waffen), Armor Dealer (Rüstung, Rucksäcke), Scrap Dealer (Material, Wertsachen). Verkaufen im Lager ist weg. `Dustline > Build Dealers` legt die Gebäude an (schon gelaufen).
- Modelle, Shop-Icons und Portraits der drei Händler sind gebaut: `tools/blender/make_dealers.py` (in Blender per `exec`, schreibt `Art/Models/Hub/dealer_*.fbx` und `Resources/Icons/bld_*_dealer.png`), danach `Dustline > Build Dealers` und `Dustline > Render NPC Portraits` in Unity. Die NPCs stehen in `HubLayout.Staff`.
- Zweite Runde 19.12.: Inventar-Fenster nutzt die freie Fläche (Wearing-Reihe und Detailfeld unter dem Rucksack, Zellen größer), Heilen-Knopf im Raid links neben dem Stick (lag auf der Munitionsanzeige), Ausrüstungsleiste im Camp über dem Stick (lag unter dem Menü), volles Lager: das Ergebnis nennt jetzt, was im Rucksack bleibt und was zurückbleibt, das Raid-Briefing warnt ab 10 freien Plätzen.
- Getestet wurde mit einem frischen Spielstand (Start mit Scrap Pistol) und per Capture bei 2340x1080 und 1600x1200.
- Preise: Weapon und Armor Dealer 120, Scrap Dealer 80 Münzen. Zahlen sind geschätzt.
- Offen von Orhans Liste: der Satz „ebenfalls kann man soweit ich getestet habe im raid.“ war abgeschnitten.

## Stand 19.12., Mac: Storage als Raster, Cheat-Modus

- **Storage ist jetzt ein `GridInventory`** (24 x 6 Zellen, wächst seitlich wie der Stash, `FillColumns`). Items haben ihren Platz und liegen so im Spielstand (`SaveData.stash`; ältere Saves mit `storage`-Stapeln werden weiter gelesen und finden selbst Platz). `StorageWindow` ist jetzt ein `InventoryWindow` auf dem echten Raster: Rucksack und „Wearing“-Reihe links, Storage rechts mit „Sort“, Belegung `x / 144`. Anlegen und Ablegen von Rüstung geht dort über `RaidGear` wie im Raid. Das alte Fenster mit Liste und Filtern ist weg, `Inventory` (Stapel-Slots) gibt es nur noch in den Tests.
- Raid-Fenster: der Verschieben-Knopf heißt „Drop“ / „Pick up“ (Boden) und „Put in“ / „Take“ (Kisten). Worn Rüstung: „Take off“, dann „Drop“. Waffe und Rucksack werden nur getauscht, nicht abgelegt.
- **Cheat-Modus (provisorisch):** In Editor und Development-Builds gibt es ein Objekt „Cheat Mode“ in der Hierarchie (`Core/CheatMode.cs`). Im Play Mode auswählen, im Inspector „Give Gems“ und „Give Coins“ (Menge einstellbar). Nicht in Release-Builds.

## Stand 19.12., Mac: Tutorial-Skip, größeres Loot-Fenster

- **Tutorial überspringen, Spielstand bleibt:** `Dustline > Skip Tutorial` (Haken) oder der zweite Haken am `FreshStartSwitch` auf dem Player (`EditorPrefs` `Dustline.SkipTutorial`, pro Rechner). Beim Laden zählen Tutorial, Ankunftsgeschichte und Camp-Führung als erledigt (`FreshStartSwitch.SkipTutorialIfAsked`, gerufen aus `GameSession`). „Komplett neu starten“ (`Dustline.FreshStart`) löscht weiter den Spielstand: für Fortschritt aus lassen. Am Mac sind beide gesetzt: Fresh aus, Skip an.
- **Loot-Fenster:** Boden und Kisten zeigen nur die Zeilen, die sie brauchen (Inhalt + 1, mindestens 3, höchstens 6) und wachsen um eine Zeile, wenn etwas nicht passt (`OtherGrows`). Das Detailfeld sitzt in der kürzeren Spalte. Die Zellen sind dadurch etwa 15 % größer, Breite und Höhe sind fast ausgereizt.

## Stand 19.12., Mac: Inventar-Layout, Händler im Tarkov-Stil

- **Inventar-Fenster (`InventoryWindow`):** drei Spalten. Links die getragene Ausrüstung von oben nach unten (Waffe, Kopf, Körper, Füße, Rucksack), in der Mitte der Rucksack, rechts Boden, Kiste oder Storage. Der Rucksack zeigt immer 5 Spalten und scrollt in beide Richtungen (`DragScroll`), wenn er größer ist. Die Zellengröße hängt **nicht** von der Rucksackgröße ab (getestet mit dem 6x7-Hauler-Pack). Das Detailfeld sitzt unter dem Rucksack.
- **Händler (`TradeView`, `TraderWindow`, `DealerWindow`):** Angebote als Kachelraster mit Preis, rechts Seitenfeld mit Mengenwahl (−, +, Max), Kaufen. Das Gekaufte landet direkt im Storage. Sell-Seite mit Raster und Menge. **Barter** ist vorbereitet: `TradeOffer` (Münzen und/oder Tauschware), `BarterDeal` im `TraderStock` (Feld `barters`), `TradeService.BuyOffer` und `MaxDeals` (mit Tests, `TradeOfferTests`). Es gibt noch keine Barter-Daten in den Assets. Die drei Spezialhändler kaufen nur, haben noch keine Waren (gleiche Oberfläche, wenn Waren dazukommen).
- Listen für Grafiken: `Icon Dump/Anforderungen/ICON-LISTE.md` und Nachtrag in `UI-ANFORDERUNGEN.md` (nicht im Git).

## Stand 19.12., Mac (spät): Händler-Questlines, Crates, Raid-Auswahl

- **Vier Händler mit Questlines** (`Editor/TraderContentBuilder.cs`, Menü `Dustline > Build Traders`, schon gelaufen, sicher wiederholbar): Quartermaster (4 Stufen: Vorräte, Munition, Medizin, Granaten; Barter ab Stufe 4), Weapon Dealer (5 Stufen von der Sawed-Off bis Rail Gun, Barter für Grinder LMG und Tesla Scatter), Armor Dealer (4 Stufen, sechs neue Rüstungsteile, Rucksäcke), Scrap Dealer (4 Stufen, Material, viele Barter-Deals). Jede Stufe hat Titel, Geschichte (`TraderRank.title/story`) und Aufgaben. Neue Aufgabenarten: `SearchBodies`, `ThrowGrenades`, `LootValue`. Alle Händler benutzen dasselbe Fenster (`TraderWindow`), `DealerWindow` ist weg. Tests: `TraderContentTests`.
- **Handeln ohne Laufen:** Im Shop unter Trading steht bei jedem gebauten Händler ein „Trade“-Knopf (`ShopWindow` → `HubScreen.OpenTrader`). Am Stand geht es wie vorher.
- **Mehr Crates:** insgesamt 8 (neu: Medic, Armory, Plate, Outfit, Treasure Chest) mit eigenen Drop-Tabellen (`Crates.cs`, Test `CrateContentTests`) und Icons aus Blender (`make_crates.py`, Argument `ONLY`).
- **Raid-Auswahl:** `RaidWindow` ist ein Vollbild „Select Raid“ (`RaidMaps.cs`): drei Karten, nur Valeria Village ist spielbar, die anderen zeigen „Coming soon“. Hintergrund `Resources/UI/bg_raid_select` und Kartenbilder `UI/map_<id>`, solange sie fehlen, steht das Ladebild abgedunkelt da.
- **Keine Soundeffekte:** neu kommt keiner dazu (Wunsch von Orhan). Die synthetisierten Kampfgeräusche aus früheren Sessions sind noch drin; nachfragen, ob sie raus sollen.

## Stand 19.12., Mac (spät): Look und Profilkarte

- **Haare und Hüte:** `CharacterVisual.HairHiddenBy`: Irokese und Dutt werden unter jedem Hut ausgeblendet (außer Brille), unter Helm und Mütze auch Short und Buzz. Long bleibt (hängt hinten heraus). Sechs Kombinationen im Look-Fenster angesehen.
- **Rucksack im Look:** der Reiter ist weg, der Charakter trägt nur den Rucksack aus dem Gear (auch in der Vorschau). Kosmetische Rucksäcke gibt es nicht mehr, alte Looks werden bereinigt, die Crates geben dafür andere Kosmetik.
- **Profilkarte oben links:** nur Name und Level in einer kleinen Pille, der Erfahrungsbalken steht nur im Character-Fenster.

## Stand 19.12., Mac (nachts): neue Grafiken eingebaut

- Alle Bilder aus dem Icon Dump von heute sind zugeschnitten (512 x 512) und eingebaut (die Zuordnung steht oben in `Icon Dump/Anforderungen/ICON-LISTE.md`): Rüstungs-Icons, Aktions-Icons (`act_*`, `ui_lock`), Shop-Kategorie-Bilder (`cat_*`), Händlerstände, Händler-Porträts (auch im Kopf des Händlerfensters), Quest-Symbole, dazu Munition und Visiere.
- **Munitionsarten sind jetzt im Spiel:** `ItemDefinition.AmmoDamage` (Standard 1, AP 1,3, HP 1,6), neun Items (plain, AP, HP für Pistole, Gewehr, Energie). Die Waffe nimmt die stärkste Munition im Rucksack zuerst (`GridInventory.TakeAmmo`), der Schaden skaliert über `Projectile.Spawn(..., damageScale)`. Der Weapon Dealer verkauft AP ab Stufe 3 und HP ab Stufe 4, Armory-Crates geben sie auch. Die Notmunition zu Raidbeginn ist immer die einfachste Sorte. Tests: `AmmoTierTests`.
- **Visiere:** Icons liegen bereit (`scope_*`), das System fehlt noch.
- Händlerfenster: Porträt, Quest-Symbole, Schloss auf gesperrten Angeboten, Tausch-Zeichen auf Barter-Angeboten.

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
