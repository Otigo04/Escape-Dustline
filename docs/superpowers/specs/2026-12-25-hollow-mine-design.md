# Hollow Mine: Entwurf und Arbeitspakete

Stand 25.12.2026. Map-ID `mine`, Szene `Raid_Mine`, Level 20, Schwierigkeit VERY HARD. Auftrag von Orhan: Höhlenkarte bauen, Boss nach seiner Beschreibung. Texte im Spiel englisch, Dokumente deutsch, Kommentare im Code englisch und knapp. Vorbild für Aufbau, Dateien und Tests ist überall **Kestrel Quarry** (`Quarry*`).

## 1. Die Idee

**Unter Tage, und das Licht gehört dem Boss.** Kammern und Stollen aus dem Fels geschnitten, dunkel, warme Inseln aus Grubenlampen, dazwischen Schwarz. Alles liegt auf einer Ebene (Höhe 0), keine Stockwerke.

1. **Dunkelheit.** Es ist immer Nacht, egal wie spät. Mit Lampe siehst du mehr und wirst weiter gesehen (`NightSight`, gibt es schon).
2. **Der Aufzug.** Lauter Ausgang (`ExitRule.CallIn`) in der Lift Hall: Glocke, der Korb kommt.
3. **Der Geisterzug.** Eine Kette Loren rollt auf den Schienen durch die Karte, Licht voraus, überfährt alles.
4. **Kristalle** singen und leuchten in der Grotto, sie geben Licht ohne Lampe.
5. **The Lampman** in „The Great Dark“, der großen runden Halle im Nordosten.

**Farben:** Fels #4A4048, Fels dunkel #2A242C (Deckfläche der Wände fast schwarz #17131A), Boden #6B5A4C, Weg #7E6A56, Holz #7A5534, Eisen #5C6066, Rost #9C5230, Messing #C99A3B, Knochen #D9CDB4, Wasser #0E1A22. Leuchtend: Lampe #FFB45A, Kristall #4FE3D6 und #B46BFF, Pilz #7CF08A, Boss-Laser #FF3B24. Low poly, aber schön: klare Formen, gebrochene Kanten, warm gegen kalt. Nichts endet einfach, der Boden hat Details (Schotter, Bohlen, Pfützen, Schienen).

**Geschichte:** Osric Hale war der Lampenmeister. Jeden Morgen gab er jedem Bergmann eine Lampe und eine Marke, jeden Abend zählte er die Marken. Am letzten Tag fehlten einundvierzig. Er ging hinunter, sie zu holen, und zählt bis heute. Wer eine Lampe trägt, ist für ihn einer, der noch nicht oben ist; wer keine Marke hat, ist ein Dieb. Ton wie bei Quarry und Checkpoint: leise, menschlich, trockener Humor.

## 2. Grundriss

144 x 144 m, `Half = 72`, +z Norden, Kamera aus -x/-z (50 Grad). **Alle gemeinsamen Zahlen stehen in `Scripts/Raid/Mine/MinePlan.cs` und gelten** (Kammern, Stollen, See, Schienen, Aufzug, Arena, Steine). `MinePlan.Depth(x, z)` sagt, wo offen ist. Nicht ändern; passt etwas nicht, in der Rückgabe sagen.

**Wände:** Der Fels ist eine Masse mit Oberseite. Wo er zwischen Kamera und offenem Boden steht (offener Boden liegt innerhalb von rund 4 m in Richtung +x/+z), ist er nur 1,2 m hoch, sonst steigt er auf 3,5 bis 5 m. So verdeckt keine Wand den Spieler. Der Collider ist überall 4 m hoch, damit niemand darüber schießt oder hinübersieht.

**Zonen:** LampRoom (Lampenausgabe, Regale mit Marken), CartYard (Loren, Weichen), CrystalGrotto, LiftHall (Förderkorb, Glocke), BlackLake (Wasser, Pilze, Boot), Chapel (Kapelle der heiligen Barbara, Kerzen, Bänke), BoneGallery (riesiges Fossil in der Wand), PowderStore (verschlossen, Schlüssel), OreMill (Pochwerk, Erzhaufen), GreatDark (Arena).

**Ausgänge:** `mine_lift` „The Lift“ `CallIn` vor `MinePlan.Lift`; `mine_adit` „Old Adit“ `Always` im CrystalGrotto am Ostrand; `mine_drain` „Drainage Tunnel“ `OpensAfter` 240 s am BlackLake, Westrand.

## 3. Baukasten (Paket K baut, M und E benutzen)

FBX in `Art/Models/Mine/`, Ursprung am Boden in der Mitte, Vorderseite -z, Maße in Meter (B x T x H):

| Name | Maß | Was |
| --- | --- | --- |
| `Mine_Frame` | 6 x 0,5 x 3,2 | Türstock über einen Stollen (offen, nur Pfosten sind fest) |
| `Mine_FrameBroken` | 6 x 1,2 x 2,4 | gebrochen |
| `Mine_Post` | 0,5 x 0,5 x 3 | Pfosten mit Keil |
| `Mine_LampPost` | 0,5 x 0,5 x 2,4 | Pfosten mit Grubenlampe (Licht bei 0; 2,1; -0,3) |
| `Mine_LampWall` | 0,4 x 0,4 x 0,6 | Lampe an Haken, Ursprung an der Wand |
| `Mine_LampFloor` | 0,4 x 0,4 x 0,5 | Lampe am Boden |
| `Mine_Rail_4` | 1,4 x 4 x 0,15 | gerade Schiene, Länge auf z |
| `Mine_RailEnd` | 1,6 x 1 x 1 | Prellbock |
| `Mine_Cart`, `Mine_CartOre`, `Mine_CartTipped` | 1,3 x 2 x 1,3 | Lore leer, voll, umgekippt |
| `Mine_Loco` | 1,4 x 3 x 1,9 | Akkulok mit Scheinwerfer, vorne -z |
| `Mine_Lift` | 4 x 4 x 6 | Förderkorb im Gerüst, Tor offen nach -z |
| `Mine_Winch` | 3 x 2,4 x 2,2 | Haspel |
| `Mine_Bell` | 0,8 x 0,8 x 2,2 | Schachtglocke am Pfosten |
| `Mine_CrystalBig`, `Mine_CrystalMid`, `Mine_CrystalSmall` | 3 x 3 x 3,2 / 1,6 x 1,6 x 1,6 / 0,8 x 0,8 x 0,6 | Kristalle türkis und violett, Material `crystal` leuchtet |
| `Mine_Mushrooms` | 1,2 x 1,2 x 0,6 | Leuchtpilze, Material `fungus` |
| `Mine_RockBig`, `Mine_RockMid`, `Mine_RockSmall` | 2,6 / 1,5 / 0,7 | Felsbrocken |
| `Mine_Stalagmites` | 1,8 x 1,8 x 2 | Gruppe |
| `Mine_ArenaRock` | 4 x 4 x 3,2 | Deckungsfels, `MinePlan.ArenaRockRadius` |
| `Mine_EternalStone` | 2,6 x 2,6 x 2,8 | Grabstein-artiger Fels mit eingeritzten Marken |
| `Mine_OrePile` | 3 x 3 x 1,3 | Erzhaufen |
| `Mine_StampMill` | 5 x 2,4 x 3,8 | Pochwerk |
| `Mine_Conveyor` | 1,2 x 5 x 1,4 | stehendes Band |
| `Mine_Fossil` | 9 x 3 x 3 | Skelett eines Urtiers im Fels |
| `Mine_Bones` | 1,6 x 1,2 x 0,5 | lose Knochen |
| `Mine_Altar`, `Mine_Pew`, `Mine_Barbara` | 2,4 x 1 x 1,2 / 2,2 x 0,7 x 0,9 / 1 x 1 x 2,6 | Kapelle |
| `Mine_Candles` | 0,8 x 0,8 x 0,4 | Kerzen, Material `flame` |
| `Mine_TagBoard` | 3 x 0,3 x 2,2 | Markenbrett, 41 Haken leer |
| `Mine_LampShelf` | 2,4 x 0,6 x 2 | Regal mit Lampen |
| `Mine_Bench`, `Mine_Locker` | 2 x 0,5 x 0,5 / 0,9 x 0,5 x 1,9 | Kaue |
| `Mine_PowderKegs`, `Mine_Crates` | 1,6 x 1,2 x 1,1 / 1,6 x 1,4 x 1,4 | Vorrat |
| `Mine_Tools` | 1,2 x 0,5 x 1,2 | Hacken, Schaufeln an Kiste |
| `Mine_Pipe_4`, `Mine_Pump` | 0,4 x 4 x 0,5 / 1,8 x 1,4 x 1,5 | Wasserhaltung |
| `Mine_Boat` | 1,4 x 3,2 x 0,8 | Kahn |
| `Mine_Planks_4` | 2 x 4 x 0,1 | Bohlenweg |
| `Mine_AditGate` | 5 x 1 x 3,4 | Mundloch mit Tageslicht dahinter |
| `Mine_DrainGate` | 3,4 x 1 x 2,6 | Gitter, Wasser läuft |

Fehlt ein Modell, stellt der Builder einen grauen Kasten hin und nennt es im Bericht (wie bei Quarry).

## 4. Der Boss: The Lampman

Vorlage (nur Stimmung, nicht kopieren): `/Users/otigo_mac/Dustline/Escape_Dustline/Feedback/boss-lampman-vorlage.png`. Riesiger, massiger Räuber: dunkle Kapuze, Maske mit gebleckten Zähnen und zwei glühenden Lampenaugen, dunkelrotes Gewand mit orangem Saum, brauner Umhang, breite Gürtel mit Nieten, daran Grubenmarken. Rechts ein schweres Maschinengewehr, links ein schwarzer, genieteter Eisenkasten über der Faust: die große Lampe, aus ihr kommt der Laser. `BossKind.Lampman`, Prefab `Enemy_Lampman`, deutlich größer als alle anderen (Skalierung etwa 1,9).

Orhans Beschreibung ist bindend:
- Vier große Steine, je einer in den Ecken der Arena (`MinePlan.ArenaRocks`), Deckung für den ganzen Kampf.
- Er beginnt mit leichten Salven. In den ruhigen Phasen dazwischen (nachladen, Lampe kühlt ab, klar zu sehen) greift man ihn an.
- Bis 50 % Leben: abwechselnd Laserstrahlen (Linie wird angezeigt, dann Schuss; Deckung hält sie auf) und Artillerie von oben (Kreise am Boden, Laufen oder Dodge hilft).
- Bei 50 %: **ETERNAL DEATH.** Die Arena wird dunkler (`MineGloom.Ask`), die vier Eckfelsen sinken ein, mehrere Steine brechen aus dem Boden (`MinePlan.EternalStones`). Er visiert den Spieler 5 Sekunden an, dann ein tödlicher Laser. Nur wer hinter einem Stein steht, überlebt; der Stein zerspringt danach. Das dreimal. Er ist dabei unverwundbar und steht in der Mitte. Danach kommen die Felsen und das Licht zurück, der Kampf geht weiter wie vorher.
- Fair: 5 s klar sichtbare Ziellinie und Countdown, von jedem Punkt der Arena ist zu Fuß (3,12 m/s, 0,6 s Reaktion) bei jedem der drei Schüsse ein noch stehender Stein erreichbar. Dodge hilft nicht (der Strahl steht länger). Der Laser trifft auch Gegner.
- Stirbt er, sinkt das Licht wieder auf normal, auch wenn der Spieler flieht (Leine) oder stirbt.

## 5. Ereignisse (`MineEvent`)

- `CaveIn`: Grollen, Staub, 6 s Warnkreise in einem Stollen, dann Steinschlag; danach liegt eine Erzader mit Kiste frei. Kein Weg wird dauerhaft gesperrt.
- `GhostTrain`: Licht und Klingeln, Lok mit vier Loren fährt `MinePlan.Rails` ab, tödlich, die letzte Lore verliert eine Kiste.
- `CrystalSong`: 60 s leuchten alle Kristalle hell, solange hören Gegner in der Grotto nichts; ein seltener Kristall wird abbaubar.
- `LampsOut`: 45 s gehen alle Lampen aus (`MineGloom`), nur Kristalle, Pilze und Taschenlampe leuchten.

Niemand kommt nach: keine Wellen, 20 bis 26 Gegner von Anfang an.

## 6. Pakete und wem welche Datei gehört

Jede gemeinsame Datei hat **einen** Besitzer; wer etwas darin braucht, schreibt die Zeilen in seine Rückgabe.

- **M, Karte** (`mine/map`): `Scripts/Raid/Maps/Mine*.cs` (Layout, Kit, Dressing, Walls, Ambience, Check, NavCheck), `Editor/MineBuilder*.cs`, `RaidMaps.cs`, `MapBosses.cs`, `MapBorders.cs`, `SurfaceMap.cs`, `DayNightCycle.cs`, `ExitRules`, Testlisten der Karten, `MineLayoutTests`, `MineSceneTests`.
- **K, Baukasten** (`mine/kit`): `tools/blender/make_mine_kit.py`, `Art/Models/Mine/*.fbx`, `Resources/UI/map_mine.png`.
- **B, Boss** (`mine/boss`): `Scripts/Enemies/Mine/*`, `BossMoves.cs`, `BossGuards`, `BossClips.fbx` und `boss_anim.py`, `Art/Models/Mine/Enemies/*`, `Editor/MineEnemyBuilder.cs`, `EnemyRoster`, `LampmanTests`, `BossMoveTests`.
- **E, Mechanik** (`mine/events`): `Scripts/Raid/Mine/*` außer `MinePlan`/`MineGloom` (`MineDirector`, `MineEventPlan`, `MineContent`, Aufzug, Zug, Steinschlag, Kristalle), `Editor/MineContentBuilder.cs`, `CheatEvents.cs`, `EventIcons.cs`, `MinimapView.cs`, `RaidClockView.cs`, `MineEventTests`, `CheatTests`.
- **C, Inhalt** (`mine/content`): `EconomyContent.cs`, `BlueprintPlan.cs`, Quests und ihre JSON, `QuestText`, Schlüsselräume, `AchievementList.cs`, `MusicDirector.cs`, Codex, Händlertexte, `questline-masterplan.md`, `karten-plan.md`, deren Tests.

**Szene:** Die Eckfelsen baut M als Objekte mit Namen `Arena Rock 0..3` (Collider darauf), der Boss sucht sie per Name. Die Gegner setzt M über `MineLayout.Squads`, der Boss-Trupp steht an `MinePlan.BossHome`.
