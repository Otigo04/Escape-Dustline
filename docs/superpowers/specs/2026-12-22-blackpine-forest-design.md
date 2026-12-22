# Blackpine Forest: Entwurf und Arbeitspakete

Stand 22.12.2026. Map-ID `forest`, Szene `Raid_Forest`, Level 18, Schwierigkeit schwer. Auftrag von Orhan: „soll auch geil sein und Spaß machen“, Wahl der Karte frei. Texte im Spiel englisch, Dokumente deutsch.

## 1. Die Idee

**Im Schnee lügt keiner.** Jeder Schritt bleibt liegen: deiner, ihrer, der von etwas Größerem. Wer Spuren liest, jagt. Wer sie nicht liest, wird gejagt.

Sechs Dinge, die es nur hier gibt:
1. **Spuren.** Alle hinterlassen echte Fußabdrücke. Frische sind tief und dunkel, alte verwehen. Jäger folgen deiner Spur, du folgst ihrer. Auf Wegen, Eis und der Rodelbahn bleibt keine Spur: So schüttelt man sie ab.
2. **Der See.** Eis trägt, bis man darauf steht, schießt oder etwas explodiert. Risse zeigen es, dann bricht die Scholle. Gegner brechen genauso ein. Im Eis steckt ein Wasserflugzeug mit bester Beute.
3. **Der Schlitten.** Rodelbahn von der Jagdhütte bis zum Wintermarkt: aufspringen, lenken, Gegner umfahren.
4. **Wölfe.** Ein Rudel, das niemandem gehört. Lärm lockt es, Feuer hält es fern. Es greift auch Raider an.
5. **Fallen.** Bäreneisen, Netz, Pendelstamm. Sie stehen gegen dich, du kannst sie sehen, umgehen und Gegner hineinlocken.
6. **Der Wintermarkt.** Verlassene Buden und ein Karussell um einen riesigen Baum. Manchmal gehen die Lichter wieder an.

**Stimmung:** blaue Stunde, frischer Schnee, fast schwarze Tannen, dazwischen kleine warme Lichter. Still, schön, falsch. Gegenbild zu allen bisherigen Karten: kein Stahl, kein Staub.

**Farben:** Schnee #DDE6EC mit blauen Schatten #8FA6BA, Tanne #25443F, Rinde #4A3A30, Blockholz #6E4A30, Rot #9E3730, Eis #8DB6C6. Leuchtend nur: Lampengelb #FFB65A, Eisblau #9FE8FF, Signalrot #FF4A36, Polarlicht-Violett sehr sparsam.

**Geschichte:** Elias Kray war Förster und hat jeden Winter Vermisste gefunden, weil er Spuren lesen konnte. In dem Winter, in dem alle flohen, führten viele Spuren in den Wald und keine heraus. Er sucht weiter. Inzwischen hält er jede Spur für ein Tier. Ton wie bei Harvest und Depot: leise, menschlich, etwas unheimlich.

## 2. Grundriss

176 x 176 m, Mitte (0, 0), `Half = 88`. +z ist Norden, Kamera schaut aus -x/-z. **Alle gemeinsamen Zahlen stehen in `Scripts/Raid/Forest/ForestPlan.cs` und gelten**, die übrigen legt Paket M in `ForestLayout.cs` fest. Alles auf einer Ebene, keine Stockwerke. Höhe nur optisch: Felsen, Schneewehen, Böschungen.

| Zone | Mitte | Inhalt | Härte |
|---|---|---|---|
| Trailhead | (-64, -68) | Start (-78, -76), Waldstraße, Försterhaus (begehbar), eingeschneite Autos, Wandertafel | 0.3 |
| WinterMarket | (0, -48) | großer Baum, Buden im Kreis, Karussell, Lichterketten, Ende der Rodelbahn | 0.45 |
| Sawmill | (54, -54) | Sägehalle (begehbar), Blockband, Holzstapel, Holzlaster | 0.55 |
| HuntersCamp | (18, 12) | Zelte, Feuer, Trockengestelle, Hochsitze, Fallenlager | 0.6 |
| FrozenLake | (-42, 20) | Eis, Bootshaus, Anglerzelte, Wasserflugzeug im Eis bei (-42, 20) | 0.5 |
| GondolaStation | (68, -4) | Talstation der Seilbahn (begehbar), Mast, Skiverleih | 0.55 |
| DeepWood | (-4, 66) | dichte alte Tannen, Steinkreis, umgestürzter Riese, wenig Licht | 0.7 |
| WolfDen | (-62, 66) | Felsen, Höhle, Knochen, Rudel | 0.65 |
| Lodge | (56, 58) | große Jagdhütte (begehbar) am Rand, Lichtung Radius 20 | 0.85 |

**Ausgänge:** `forest_road` „Forest Road“ (80, -76) immer offen · `last_gondola` „Last Gondola“ (72, -4), nur wenn die Kabine steht · `ranger_flare` „Ranger Flare“ (-80, 80) Rufausgang.
**Uhr:** 20 min. **Sechs Startpunkte**, keiner näher als 14 m an Gegnern.

**Quest-Orte** (ID, Punkt, Radius): `f_ranger_house` (-58, -62) 5 · `f_market_tree` (0, -48) 7 · `f_carousel` (-14, -54) 4 · `f_sawmill` (54, -54) 6 · `f_camp` (18, 12) 6 · `f_plane` (-42, 20) 5 · `f_boathouse` (-14, 24) 4 · `f_gondola` (68, -4) 5 · `f_stone_circle` (-4, 66) 6 · `f_wolf_den` (-62, 66) 6 · `f_lodge` (56, 58) 10 · `f_sled_start` (30, 64) 4

## 3. Regeln fürs Spiel

- **Spuren** (`SnowTracks`): Ringpuffer, höchstens 500 Abdrücke in einem Mesh, ein Draw Call, keine Zuteilung je Frame. Lebensdauer 75 s, werden heller und flacher. Spieler, Raider, Wolf und Boss haben eigene Formen. Jägertrupps, die den Spieler verlieren, folgen seiner Spur bis zu ihrem Ende; Rennen macht tiefere Spuren, die länger halten.
- **Eis** (`LakeIce`): Raster aus Schollen (etwa 3 m), Zustand reines C#. Stehen über 2,5 s, Rennen, Schüsse und Explosionen belasten; drei sichtbare Stufen mit Knacken, dann bricht die Scholle nach 0,8 s Warnung. Wer hineinfällt: 20 Schaden, 1,5 s im Wasser, wird an den nächsten festen Rand gesetzt, 6 s langsamer. Schollen frieren nach 40 s wieder zu. Eine Reihe fester Schollen führt immer vom Ufer zum Flugzeug (Test); man muss sie an der Farbe erkennen.
- **Schlitten** (`SledRide`): steht oben bereit, automatischer Aufsprung, folgt der Bahn mit bis 13 m/s, Stick lenkt seitlich und bremst. Gegner werden umgeworfen und nehmen Schaden. Absprung jederzeit, am Ende rollt er aus. Nach 45 s steht oben ein neuer. Schießen ist möglich.
- **Fallen** (`ForestTraps`): Bäreneisen 25 Schaden und 1,5 s fest, Netz 2,5 s fest, Pendelstamm 40 Schaden. Immer sichtbar, nie auf Wegen oder unter Kisten, wirken auf alle, sind entschärfbar durch Schuss. Nie zwei so nah, dass eine in die andere treibt.
- **Wölfe** (`WolfPack`, `Wolf`): Rudel aus 4 bis 5. Streifen umher, hören Schüsse, umkreisen, greifen einzeln an (12 Schaden, 45 Leben, klare Ansage durch Ducken). Halten 5 m Abstand zu Lagerfeuern. Greifen den an, der ihnen am nächsten ist, auch Raider. Fällt die Hälfte, flieht der Rest.
- **Gondel** (`ForestGondola`): kommt alle 180 s, erstmals bei Raid-Zeit 180 s, steht 40 s, Glocke 10 s vorher.
- **Ereignisse** (`ForestDirector`, zwei von fünf je Raid):
  - *The White Stag* „THE WHITE STAG“: leuchtende Spur beginnt in der Nähe. Wer ihr folgt, ohne zu schießen, findet den weißen Hirsch und unter ihm im Schnee eine sehr gute Kiste. Schüsse in der Nähe vertreiben ihn, dann bleibt nur eine gute.
  - *Whiteout* „WHITEOUT“: 60 s Schneesturm. Sicht aller schrumpft, Spuren verwehen sofort.
  - *Wolf Moon* „WOLF MOON“: Geheul, ein großes Rudel zieht quer über die Karte und jagt jeden. Leitwolf mit Beute.
  - *The Lights Come On* „THE LIGHTS COME ON“: Der Markt leuchtet, das Karussell dreht sich, Musik. Geschenke unterm Baum, zwei Trupps kommen dem Licht entgegen.
  - *Open Season* „OPEN SEASON“: Leuchtkugel über dem Spieler, Jäger kommen 60 s lang der Spur nach. Wer durchhält, bekommt ihre Kasse.
- **The Poacher** (Elias Kray): groß, Mantel aus Fellen, Geweih am Rucksack, Schneeschuhe, Pelzmütze, lange Büchse, Trillerpfeife. Phasen bei 65 % und 30 %. 1080 Leben.
  1. *Shot:* Ziellinie 1,2 s, Schuss durch die ganze Lichtung. Deckung hilft.
  2. *Snare:* wirft zwei Bäreneisen, 1,0 s Bodenring.
  3. *Butt:* Kolbenschlag nah, Kegel 3,5 m, 0,9 s.
  4. ab 65 % *Hounds:* Pfiff, zwei Hunde aus der Hütte.
  5. ab 30 % *Lights Out:* Die Lampen der Hütte gehen aus, er verschwindet im Schneetreiben. Man sieht nur, wie seine **Spuren** entstehen, und seinen Atem. Er greift dreimal an, jedes Mal nach einer sichtbaren Ansage. Wer ihn vorher trifft, reißt ihn heraus: 4 s wehrlos, anderthalbfacher Schaden.
  Trophäe `poacher_whistle` „Poacher's Whistle“ (wie die anderen Boss-Trophäen).

## 4. Grenzen fürs Handy

Je Bild höchstens 130 Draw Calls ohne Gegner. Bäume sind das meiste: höchstens vier Tannenformen, Instanzen, je 250 bis 450 Dreiecke, ein Material. Kronen, die den Spieler verdecken, blenden wie auf den anderen Karten aus. Kein echter Bodenschatten von Schneeflocken, höchstens 250 Partikel. Echte Lichter höchstens 6, ohne Schatten. Eis und Wasser ohne Spiegelung und ohne Transparenz. Map im APK höchstens 25 MB, keine Datei über 60 MB.

## 5. Arbeitspakete

**Alle arbeiten im Worktree `/Users/otigo_mac/Dustline/Escape_Dustline-forest` (Branch `blackpine`). Jede Datei gehört genau einem Paket.** Kein git-Schreibbefehl, kein Unity. C# prüft `tools/compile-check.sh`.

| Paket | Eigene Dateien |
|---|---|
| **M Map** | `Scripts/Raid/Maps/Forest*.cs`, `Editor/ForestBuilder*.cs`, `Editor/ForestContentBuilder.cs`, `tools/forest_*.py`; Verdrahtung in `SceneNames`, `RaidMaps`, `MapBosses`, `SquadTiers`, `EnemyRoster`, `MinimapBaker`, `DestructiblesBuilder`, `GroundLook`; Tests `ForestLayoutTests`, `ForestSceneTests`, `RaidMapsTests`, `RaidMapAccessTests`, `RaidSpawnsTests` |
| **P1 Natur** | `tools/blender/forest/nature.py` und ihre FBX |
| **P2 Bauten** | `tools/blender/forest/buildings.py` und ihre FBX |
| **P3 Ausstattung** | `tools/blender/forest/props.py` und ihre FBX |
| **T Mechaniken, Ereignisse** | `Scripts/Raid/Forest/**` außer `ForestPlan.cs` und `Wolf*.cs`, `ExtractionZone.cs`, `ExitRules.cs`, `MinimapView.cs`, `CheatEvents.cs`, `RaidClockView.cs`, `docs/events.md`, `SOUND-LISTE.md`; kleine Eingriffe in `RangedEnemy.cs` und `PlayerController.cs` nur für Spurfolgen, Verlangsamen, Festhalten; Tests `ForestMechanicsTests`, `ForestEventTests`, `CheatTests` |
| **W Wölfe** | `Scripts/Raid/Forest/Wolf*.cs`, `Editor/WolfBuilder.cs`, `tools/blender/wolf/`, `Art/Models/Forest/Animals/`; Tests `WolfTests` |
| **B Boss** | `Scripts/Enemies/Forest/**`, `Editor/ForestEnemyBuilder.cs`, `tools/blender/poacher/`, `tools/blender/boss_anim.py`, `tools/blender/render_boss_anim.py`, `BossMoves.cs`, `BossAnimator.cs`, `Art/Models/Forest/Enemies/`, `BossClips.fbx`; Tests `PoacherTests`, `BossMoveTests` |
| **Q Quests** | `Resources/Quests/*.json`, `Scripts/Quests/**`, `EconomyContent.cs`, `docs/questline-masterplan.md`; Tests `Quest*Tests`, `TraderContentTests` |

`ForestPlan.cs`, `tools/blender/forest/kit.py`, `tools/blender/make_forest_kit.py` und dieses Dokument gehören der Hauptsession.

### Modelle

Ordner `Assets/_Project/Art/Models/Forest/`. Ursprung Mitte der Grundfläche am Boden, Front +z, Meter (Breite x, Höhe y, Tiefe z). **Die Kamera sieht -x und -z:** Was man sehen soll, gehört auf diese Seiten oder das Teil wird gedreht (im Bericht nennen). `COL_*` Kollision, `Anim_*` bewegt, `Light_*` schaltbare Lampe als eigenes Mesh, `Floor` Oberkante 0,02 m, `Deco_Roof` blendet beim Betreten aus, `Crown*` Baumkrone. Schnee liegt auf allen Oberseiten. Prüfen: `blender -b --factory-startup --python tools/blender/make_forest_kit.py -- --module nature|buildings|props [--only A,B] [--sheet x.png] [--views game,iso,front,left]`.

| Datei | Maß | Paket, Hinweis |
|---|---|---|
| `Forest_Pine_A/B/C/D` | Höhe 7, 9, 11, 5 | P1, verschneite Tannen, `Crown`, Stamm mit schmaler Kollision |
| `Forest_Pine_Dead`, `Forest_Birch_A/B`, `Forest_Stump_A/B`, `Forest_FallenGiant` | Höhe 7; 6; klein; 14 x 2.4 x 3 | P1 |
| `Forest_Rock_A/B/C/D`, `Forest_Cliff_A/B` | 1.5 bis 4; 8 x 5 x 4 | P1, Cliff aneinanderreihbar für den Kartenrand |
| `Forest_Drift_A/B/C`, `Forest_Bush_A/B`, `Forest_Reeds`, `Forest_Icicles` | flach; klein | P1 |
| `Forest_Den` | 12 x 5 x 9 | P1, Wolfshöhle, offen nach -z/-x, innen begehbar |
| `Forest_StoneCircle_A/B/C` | Höhe 3 | P1, Menhire mit Rillen, `Light_Rune` |
| `Forest_IceFloe_A/B/C` | 3 x 0.12 x 3 | P1, Schollen, füllen lückenlos ein 3-m-Raster; je Datei `State_0..3` heil bis gebrochen |
| `Forest_MarketTree` | Ø 9 x 16 | P1, geschmückter Riesenbaum, `Light_Chain_0..3`, Stern `Light_Star` |
| `Forest_RangerHouse` | 9 x 5 x 7 | P2, begehbar, eingerichtet |
| `Forest_Sawmill` | 22 x 8 x 12 | P2, begehbar, Tore 4 m in ±z, Säge `Anim_Saw` |
| `Forest_GondolaStation` | 14 x 8 x 12 | P2, begehbar, offen nach +x, Umlenkrad `Anim_Wheel` |
| `Forest_GondolaMast`, `Forest_GondolaCabin` | 3 x 12 x 3; 3 x 3 x 4 | P2, Kabine begehbar, `Deco_Roof`, `Light_Cabin` |
| `Forest_Lodge` | 18 x 10 x 11 | P2, große Jagdhütte, begehbar, Kamin, Geweihe, `Light_Window_*` |
| `Forest_Boathouse`, `Forest_SkiRental`, `Forest_HunterHut` | 8 x 5 x 6; 7 x 4 x 5; 5 x 4 x 4 | P2 |
| `Forest_Seaplane` | 10 x 4 x 9 | P2, schräg im Eis, rot, Laderaum offen |
| `Forest_Carousel` | Ø 7 x 5.5 | P3, `Anim_Turn`, Tiere statt Pferde, `Light_Ring` |
| `Forest_Stall_A/B/C/D`, `Forest_Nutcracker`, `Forest_Presents_A/B`, `Forest_LightPole`, `Forest_Snowman_A/B` | 3 x 3 x 2.5; Höhe 4; klein | P3, Marktbuden mit eigenen Waren |
| `Forest_Sled` | 1.2 x 0.8 x 2.2 | P3 |
| `Forest_BearTrap`, `Forest_NetTrap`, `Forest_LogTrap` | 1; 2.5; 5 breit | P3, `Anim_Jaw_L/R`; `Anim_Net`; `Anim_Log` |
| `Forest_HighSeat`, `Forest_Tent_A/B`, `Forest_FishTent`, `Forest_Campfire`, `Forest_HideRack`, `Forest_Snowmobile`, `Forest_LogPile_A/B`, `Forest_LogTruck`, `Forest_SnowCar_A/B` | passend | P3 |
| `Forest_TrailBoard`, `Forest_SignPost`, `Forest_Lantern`, `Forest_Fence`, `Forest_Bridge`, `Forest_SledGate` | passend | P3 |

### Schnittstellen im Code

- **T liefert** `ForestDirector` (wie `DepotDirector`: `Current`, `Force(ForestEvent)`, `IsRunning`, `PlaceOf`, `Changed`), `ForestContent` (Prefab-Liste in `Resources/Forest`, befüllt durch `ForestContentBuilder`), `SnowTracks` mit `static SnowTracks Current`, `void Step(Vector3 at, float yaw, TrackKind kind, float depth)` und `bool TryFollow(Vector3 from, TrackKind kind, float radius, out Vector3 next)`, `enum TrackKind { Player, Raider, Wolf, Poacher, Stag }`, `BurningFires` mit `static bool Near(Vector3 p, float radius)`, `ForestTraps` mit `static bool Throw(Vector3 at, float warnSeconds)`.
- **W liefert** `WolfPack` mit `static WolfPack Spawn(Vector3 at, int count, bool hunts)` und `int Alive`; Wölfe benutzen `SnowTracks` und `BurningFires`. **B** ruft für die Hunde `WolfPack.SpawnHounds(Vector3 at, int count)`.
- **B** benutzt von T nur `SnowTracks.Step` und `ForestTraps.Throw`. Alle `Current` sind außerhalb der Karte `null`, der Boss läuft auch dann. Boss-Id `the_poacher`, Prefab `Enemy_Poacher`, Leiche `Container_CorpsePoacher`.
- **Q** definiert Haken wie beim Depot in `QuestRaidDirector`: `OnSledNow`, `InGondolaNow`; **T** setzt sie.
- **M stellt** alles Feste unter seinem Dateinamen auf, Bewegtes, `Anim_*`, `Light_*` und Schollen nicht statisch und nicht im NavMesh. Schlitten, Kabine, Fallen und Schollen stellt T zur Laufzeit auf, Orte dafür stehen in `ForestLayout` (`Traps`, `Fires`, `WolfPaths`).
