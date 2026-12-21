# Industrial Zone: Umsetzungsplan

Stand: 21.12.2026. Grundlage: `../specs/2026-12-21-industrial-map-design.md` („Design“) und `../specs/2026-12-21-layout-industrial-entwurf.md` („Layout“). Ersetzt `2026-12-20-industrial-greybox.md`.

## 0. Regeln für alle Pakete

1. **Dateien gehören genau einem Paket.** Wer eine fremde Datei braucht, ändert sie nicht, sondern meldet es. Neue Dateien nur unter den genannten Namen.
2. **Unity benutzt nur die Hauptsession.** Kein anderes Paket öffnet den Editor, startet Tests darin oder schreibt `.unity`, `.prefab`, `.asset`, `.meta`.
3. **Alte Maps ändern sich nicht.** Kein vorhandener Test wird gelockert. Ausnahmen stehen einzeln in Paket P6.
4. `Suburbs*`, `Valeria*`, `WildLife`, `GroundDetail*` und `tools/blender/kit2/stories.py` gehören der laufenden Arbeit an den anderen Maps. Nur lesen und aufrufen.
5. Code und Texte im Spiel Englisch, Dokumente Deutsch. Klassen mit statischem Zustand tragen `[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]` und setzen sich über `RuntimeInitializeOnLoadMethod(SubsystemRegistration)` zurück.
6. Nur eigene Pfade committen, nie `git add -A`.

### 0.1 Kompilieren ohne Unity
Am 21.12. ausprobiert, 0 Fehler, unter 10 s für Spiel, Tests und Editor-Code:

1. `Dustline.csproj`, `Dustline.Tests.EditMode.csproj` und `Assembly-CSharp-Editor.csproj` in einen Ordner **außerhalb** des Repos kopieren.
2. In den Kopien `Include="Assets\`, `Include="Packages\`, `Include="Library\` und die gleichen Anfänge in `<HintPath>` auf den absoluten Repo-Pfad setzen.
3. In den ersten beiden alle `<Compile Include=…>` durch ein Muster ersetzen (`…\Assets\_Project\Scripts\**\*.cs` bzw. `…\Assets\_Project\Tests\EditMode\**\*.cs`), sonst fehlen neue Dateien. In der Editor-Kopie neue Dateien einzeln ergänzen.
4. `dotnet build Dustline.Tests.EditMode.csproj -v q --nologo`, danach `Assembly-CSharp-Editor.csproj`.

In einem eigenen Worktree fehlt `Library/`: dann zeigen die `HintPath`-Einträge auf das Haupt-Repo, die `Compile`-Muster auf den Worktree. Das prüft nur das Kompilieren. Tests laufen erst in Unity.

## 1. Pakete im Überblick

| Paket | Inhalt | Braucht | Kann sofort starten |
|---|---|---|---|
| **P0** | Vorprobe in Unity: Kamera und Schatten, Treppe, NavMesh auf zwei Ebenen | – | ja (Hauptsession) |
| **K1** | Blender: Bauteile für Hallen und Gebäude | – | ja |
| **K2** | Blender: Props für draußen und drinnen | – | ja |
| **K3** | Blender: Waffen, Gegnerteile, Drohne, Turm, Trophäen | – | ja |
| **P1** | Layoutdaten, reine Logik, NavCheck | – | ja |
| **P2** | Ebenen (`Storeys`) und Haken für Fähigkeiten | – | ja |
| **P3** | 10 Gegner und 3 Bosse | P2 (Schnittstellen in Abschnitt 5 reichen zum Anfangen), P1 für `SquadTiers` | ja, gegen die Schnittstelle |
| **P4** | Waffen, Items, Brand und Kette | – | ja |
| **P5** | Gefahren und Ereignisse | P1, P2 | nach P1 und P2 |
| **P6** | Map-Auswahl, Quests, Minimap, Himmel | P1, P2 | nach P1; die Dateien aus P2 (QuestData und Ähnliche) übernimmt P2 |
| **P7** | Editor-Builder für die Szene | P1, P2; Namen aus K1, K2 | nach P1, mit Platzhaltern |
| **P8** | Zusammenbau in Unity | alle | nein (Hauptsession) |
| **P9** | Messen, Bilder, Nachbessern | P8 | nein (Hauptsession) |

**Sofort und parallel:** P0, K1, K2, K3, P1, P2, P3, P4. Danach P5, P6, P7. Zuletzt P8 und P9.

Reihenfolge beim Zusammenführen: P1, P2, P4, P3, P5, P6, P7. Nach jedem Schritt kompilieren. In Unity erst nach P2 einmal alle vorhandenen Tests, dann weiter.

## 2. P0: Vorprobe (Hauptsession)
Vor allem anderen, weil das Ergebnis Maße ändern kann. In einer Wegwerfszene, nichts committen.

- [ ] Kopie von `Raid_Suburbs`, Quader 20 × 16 × 12 m neben eine Straße. Kamera 10 m auf der eigenen Achse zurück, Schattenweite 34. Bild mit und ohne Änderung vergleichen: Ausschnitt gleich, kein aufgeschnittenes Gebäude, Schatten brauchbar.
- [ ] Platte auf y 4 mit Loch 7 × 2,4 m, Rampe 7 m lang, 4 m hoch, 2,4 m breit, zweite Platte auf y 8. NavMesh backen: Weg von unten bis oben ist `PathComplete`.
- [ ] Spieler läuft und weicht auf der Rampe aus, hoch und runter, ohne hängen zu bleiben.

**Entscheidung danach:** Schatten schlecht → Rückfall aus Design 4.6. Rampe hakt → Lauf auf 8 m verlängern (Layout: Löcher und Treppen wachsen am unteren Ende; Prüfung wiederholen). Sonst weiter wie geplant.

## 3. K1 bis K3: Blender

Gemeinsam: Blender 4.3 ohne Fenster, Regeln aus `tools/blender/kit2/TEMPLATE.md`. Ursprung Mitte der Grundfläche am Boden, Unity-Achsen, Maße in Metern mit ±2 %. Fase 1 bis 4 cm, nur Farben aus Design 2.1. Teile mit Kollision haben Kinder `COL_*`; begehbare Teile heißen `Deck_*` und bekommen **keinen** `COL_`-Namen, weil der Import `COL_` als nicht begehbar behandelt. Leuchtende Flächen nutzen Materialien mit dem Anfang `Glow_`. Bewegte Teile `Anim_<Name>`.

Prüfen: `blender -b --factory-startup --python tools/blender/kit2/run.py -- --family <name>`; Kontaktbogen ansehen, nicht nur die Zahlen. Exportziel `Assets/_Project/Art/Models/Industrial/`. Die `.meta`-Dateien entstehen erst in P8.

### 3.1 K1: Gebäude
**Dateien:** `tools/blender/kit2/industrial_halls.py`, `tools/blender/make_industrial_halls.py` (Export), `Art/Models/Industrial/Halls/*.fbx`.

Gebäude werden in Unity aus Bauteilen zusammengesetzt. So hat jede Ebene eigene Teile, und kein Teil ist breiter als 8 m.

| FBX | B × T × H | Hinweis |
|---|---|---|
| `Wall_<S>_Solid_4`, `_2`, `_1` | 4 / 2 / 1 × 0,4 × 4 | `<S>` = `Brick`, `Metal`, `Concrete`; Außenseite +z |
| `Wall_<S>_Window_4` | 4 × 0,4 × 4 | Stahlsprossen, Scheiben trüb, zwei zerbrochen; Scheiben `Glow_Window` |
| `Wall_<S>_Door_2`, `_3`, `_4`, `_5`, `_6` | Breite × 0,4 × 4 | lichte Höhe 2,6 (bis 3 m Breite), sonst 3,4; ab 4 m hochgezogenes Rolltor |
| `Wall_<S>_Parapet_4` | 4 × 0,4 × 1,5 | Traufe über der obersten Ebene |
| `Wall_Corner_<S>` | 0,4 × 0,4 × 4 | Pfeiler |
| `Wall_Inner_4`, `_2` | 4 / 2 × 0,2 × 3 | Innenwand, Putz und Kacheln |
| `Deck_Concrete_4x4`, `_2x2` | × 0,3 | **Oberkante auf y = 0**, der Körper liegt darunter |
| `Deck_Grate_4x4`, `_2x2` | × 0,3 | Gitterrost aufmodelliert, keine Löcher |
| `Rail_2`, `Rail_1` | 2 / 1 × 0,1 × 1,1 | Geländer, unten 0,5 m Blech |
| `Stair_Steel`, `Stair_Concrete` | 2,4 × 7 × 4 | steigt nach +z; Stufen nur Optik; Kinder `Deck_Ramp` (schiefe Fläche) und Wangen 1,1 m |
| `Gallery_Post` | 0,4 × 0,4 × 3,7 | Stahlstütze |
| `Roof_Metal_8x8`, `Roof_Saw_8x8`, `Roof_Flat_8x8` | × 1,2 / 2,2 / 0,4 | Teile `Deco_Roof_*`; Sägezahn für Montage und Walzwerk |
| `Cooling_Tower_Broken` | Ø 16 × 9 | Wand 0,6, Eingang +x 3,5 m; `Deco_`-Trümmer oben |
| `Catwalk_4` | 3,2 × 4 × 0,3 | Oberkante y = 0, `Deck_*` |
| `Yard_Wall_8`, `Yard_Gate_8` | 8 × 0,5 × 4 | Werksmauer, Stacheldraht |
| `Skyline_A` bis `_D` | 20 × 6 × 12 | dunkle Silhouetten hinter der Mauer, höchstens 150 Dreiecke |
| `Rail_Track_8`, `Rail_Buffer`, `Rail_Crossing_8`, `Rail_Tunnel` | 8 × 3 × 0,15; 2,4 × 1 × 1,2; 8 × 8 × 0,1; 18 × 6 × 6 | Schienen ohne Kollision |

Budget: Wandteil 300, Tor 700, Dachfeld 500, Treppe 900, Kühlturm 3.000 Dreiecke.

**Abnahme:** `run.py` ohne Fehler; Bild einer zusammengesetzten Probehalle 16 × 12 m mit Galerie, ohne Dach; Fugen unter 1 cm.

### 3.2 K2: Props
**Dateien:** `tools/blender/kit2/industrial_props.py`, `industrial_yard.py`, `tools/blender/make_industrial_props.py`, `Art/Models/Industrial/Props/*.fbx`. Darf von zwei Agents gemacht werden: einer nimmt `industrial_props.py` („drinnen“), einer `industrial_yard.py` („draußen“).

FBX heißt wie das Teil. Maße sind die Kollisionsflächen aus dem Layout; stehen mehrere da, wird das Teil als Varianten `_A`, `_B` gebaut oder aus Stücken gereiht. Alles ab 1,1 m Höhe ist Deckung.

**Feste Teile drinnen** (L × B × H):

`Desk_Guard` 2×1×1,1 · `Locker_Row` 5×1,2 / 5×1,4×2 · `Bench_Long` 4×0,6×0,5 · `Shower_Wall` 3×0,3×2 · `Rack_High` 8×1,4×3,4 · `Loading_Bay_Office` 8×5×3 · `Rack_Low` 6×1,2×1,8 · `Crate_Stack` 3×2 / 3×3×1,8 · `Desk_Office` 2,4×1,2 / 2,5×1,2×1,1 · `Rack_Cold` 3,5×1,3×2,4 · `Truck_Lifted` 9×3×3,4 · `Workbench_Long` 5×1 / 5×1,4×1,2 · `Tire_Rack` 5×1,4×2 · `Relay_Cabinet` 4×1×2 · `Lever_Frame` 6×1×1,6 · `Wall_In` 5×0,2 / 5,6×0,2 / 6,6×0,2 / 7,6×0,2×3 · `Reception` 5×1,2×1,2 · `Meeting_Table` 8×2,4×0,8 · `File_Shelves` 6×0,8×2 · `Canteen_Table` 2,6×1×0,8 · `Serving_Counter` 10×1×1,2 · `Fire_Truck` 7,5×2,8×3 · `Hose_Rack` 4×1×2 · `Conveyor_Long` 12×1,6 / 24×1,6×0,5 · `Press_Big` 4×4×3,4 · `Robot_Arm` 2×2×2,6 · `Car_Body` 4,4×2×1,3 · `Cable_Drum_Big` 2×2×1,6 · `Break_Room` 8×5,1×3 · `Office_Box` 7×5,1 / 7×5,4×3 · `Parts_Shelf` 6×1,2 / 7×1,2 / 8×1,2×2 · `Lathe` 4×1,8×1,5 · `Mill_Machine` 2,6×2,6×2,2 · `Sofa` 3×1,4×0,9 · `Bunk_Bed` 2×1×1,8 · `Lab_Bench` 4×1,2×1,4 · `Turbine` 9×4×2,8 · `Generator` 5×4×2,6 · `Pump_Block` 3×2 / 4×2,5×1,6 · `Switch_Panel_Row` 3,5×1 / 8×0,8 / 10×0,8×2 · `Control_Desk` 8×1,3×1,2 · `Server_Rack_Row` 5×1×2 · `Roller_Line` 30×3×0,9 · `Roll_Stand` 4×2,3×3 · `Reheat_Furnace` 10×4,5×3,2 · `Coil_Row` 9,5×2,5 / 10×2,4×1,6 · `Slab_Stack` 6×3×1,4 · `Crane_Cab` 3×3×2,4 · `Locomotive` 11×3,2×3,6 · `Rail_Buffer` 2,4×1×1,2 · `Sand_Bin` 5×3,4×2,4 · `Ore_Hopper` 6×4,5×3,4 · `Ore_Pile_S` 4×3,3×1,8 · `Car_Press` 7×5,5×4,4 · `Tool_Rack` 6×1×2 · `Blast_Furnace` 9×8,5×7,5 · `Ladle_Big` 4×4×3 · `Casting_Line` 16×2,4×1,1 · `Mold_Stack` 4×4×1,8 · `Slag_Channel` 6×2×0,3 · `Pillar_Big` 1,4×1,4×7 · `Vault_Wall` 2×0,4 / 6,6×0,4×3,6 · `Foreman_Desk` 4×1,6×1,1 · `Trophy_Shelf` 7×0,8×2,4

**Feste Teile draußen** (L × B × H):

`Container_Stack` 12,2×2,5 / 12,2×5×5,2 · `Crane_Leg` 1,6×1,6×7 · `Wagon_Box` 12×3×3,6 · `Wagon_Ore` 12×3×2,6 · `Wagon_Tank` 12×3×3,4 · `Platform` 34×6×1 · `Transformer` 4×4×3 · `Truck_Parked` 7×2,8 / 10×2,8×3,2 · `Column_Block` 12×6×6 · `Heat_Exchanger` 5×3,6×2,4 · `Slab_Stack` 7×5 / 8×4×1,4 · `Coil_Row` 12×3×1,6 · `Car_Wall` 5,8×3,5 / 12×3,5 / 14×4 / 16×3 / 16×3,5 / 16×4 / 22×3,5×3,6 · `Magnet_Crane` 4×4×8 · `Slag_Wall` 4×1 / 26×1×2,6 · `Slag_Pot` 3×3×2 · `Monument_Clock` 2×2×4,5 · `Bus_Shelter` 5×2,4×2,6 · `Bike_Shed` 7×2×2,2 · `Weighbridge_Hut` 4×2,5×2,8

**Runde Teile** (Ø × H): `Tank_Big` 12×7 · `Tank_Mid` 10×5,5 · `Cooling_Tower_B` 15×9 · `Coal_Pile` 11×3 (Variante 13×3,4) · `Silo` 7×9 · `Slag_Heap` 10×2,6 · `Column` 3,6×9 · `Flare_Stack` 3×11

**Streuteile** (B × T × H, alle fest): `Barrel_Group` 1,6×1,6×1,2 · `Barrier_Jersey` 2,4×0,7×1,1 · `Bin_Container` 2,6×1,6×1,4 · `Cage_Trolley` 1,4×1×1,8 · `Car_Cube` 1,6×1,6×1,4 · `Car_Rust` 4,2×2×1,4 · `Chair_Tipped` 0,8×0,8×0,6 · `Coil_Single` 1,6×1,6×1,5 · `Crate_Stack` 2×2×1,8 · `Engine_Block` 1,4×1×1 · `Forklift` 2,6×1,3×2,2 · `Gas_Bottle_Cage` 2×1,2×1,8 · `Ingot_Stack` 1,8×1,2×0,9 · `Insulator_Stack` 1,6×1,2×1,4 · `Ladle_Small` 1,8×1,8×1,6 · `Locker_Pair` 1×0,6×2 · `Mold_Stack_S` 2×1,6×1,4 · `Pallet_Stack` 1,4×1,2×1,3 · `Parts_Bin` 1,6×1,2×1 · `Pipe_Elbow` 2,4×2,4×1,6 · `Pipe_Rack_S` 4×1,4×1,6 · `Planter_Dead` 2×1,2×0,9 · `Rail_Signal` 0,6×0,6×3,6 · `Rail_Wheels` 2,2×1,6×1,1 · `Scrap_Heap` 3×2,6×1,6 · `Slag_Lump` 2×1,8×1,1 · `Sleeper_Stack` 2,6×1,6×1,2 · `Tire_Pile` 2,2×2,2×1,2 · `Tool_Trolley` 1,2×0,7×1,1 · `Valve_Station` 2,4×1,2×1,6 · `Vent_Cap` 1,6×1,6×1,2 · `Washing_Machines` 2×1,4×1,7
**Ohne Kollision:** `Wall_Pipe`, `Wall_Vent`, `Wall_Duct`, `Wall_CableTray`, `Wall_Poster`, `Wall_Lamp` (je höchstens 2 × 0,5 × 2) · `Ceiling_Lamp_Chain` 0,6 × 0,6 × 1,6 (`Anim_Swing`) · `Crane_Beam` 8 × 1 × 1 · `Drain_Grate` 1,2 × 0,4 × 0,03 · `Pipe_Bridge_S` 10 × 2 × 6 (Stützen außerhalb der Fahrbahn) · `Fan_Big` 2 × 0,5 × 2 (`Anim_Fan`) · Bodenflecken `Decal_Oil`, `Decal_Rust`, `Decal_Puddle`, `Decal_Tracks`, `Decal_Scale` mit je drei Formen.

**Bewegt:** `Train_Loco` 12 × 3 × 3,8, `Train_Wagon_Open` 12 × 3 × 3,4 (Tür nach Westen, Ladefläche y 1,0 mit Rampe) · `Crossing_Barrier` 4,6 × 0,5 × 1,2 (`Anim_Arm`) · `Vault_Door` 3 × 0,3 × 3 · `Magnet_Hook` 1,6 × 1,6 × 3 (`Anim_Magnet`) · `Fuse_Box` 1 × 0,6 × 1,6 · `Press_Plate` 6,6 × 2,3 × 0,6.

**Geschichten:** 26 Szenen aus dem Layout, Abschnitt 15. Sie bestehen aus vorhandenen Teilen und diesen Neuen, alle ohne Kollision und höchstens 400 Dreiecke: `St_TimeClock`, `St_StrikeSigns`, `St_BabyCorner`, `St_Stretchers`, `St_CakeMetal`, `St_ChalkCrosses`, `St_CandleGroup`, `St_BikeDynamo`, `St_AltarHood`, `St_DogHut`, `St_BellHalf`, `St_RivetWall`, `St_TeaTable`, `St_Notice`.

Budget: Kleinteil 500, Maschine 1.500, Wagen und Fahrzeug 1.800, Hochofen und Turbine 3.500 Dreiecke. `Car_Wall` und `Container_Stack` höchstens 1.200, sie stehen oft im Bild.

**Abnahme:** `run.py --family industrial_props` und `industrial_yard` ohne Fehler; jede FBX aus dieser Liste vorhanden; Kontaktbogen je 20 Teile bei 50° Blickwinkel: Umriss auf den ersten Blick zu erkennen, 2 bis 3 Töne je Teil, Abnutzung sichtbar.

### 3.3 K3: Waffen und Gegnerteile
**Dateien:** `tools/blender/make_industrial_gear.py`; `Art/Models/Items/{nail_gun,dust_torch,rivet_cannon,storm_coil,scrap_launcher,welding_mask,dynamo_core,compactor_plate}.fbx`; `UI/Icons/<id>.png` im Stil der vorhandenen; `Art/Models/Industrial/Enemies/*.fbx`. `make_weapons.py` nur lesen (Griff im Ursprung, Lauf nach −Y, oben +Z, Mündungspunkt wie dort).

| FBX in `Industrial/Enemies` | Maß | Knochen |
|---|---|---|
| `Acc_WeldMask`, `Acc_InsulatorHelm`, `Acc_WhiteHelmet`, `Acc_YellowHelmet` | 0,34³ | Kopf |
| `Acc_GasTank`, `Acc_CoilPack`, `Acc_SlagPot`, `Acc_ToolPack`, `Acc_GreenTanks` | 0,5 × 0,3 × 0,7 | Brust, hinten |
| `Acc_SteelDoor` | 0,9 × 0,12 × 1,4 | linke Hand |
| `Acc_CarDoor` | 1,3 × 0,2 × 1,5 | linke Hand (Compactor) |
| `Acc_TirePlates`, `Acc_RivetShoulders` | 0,9 × 0,5 × 0,4 | Brust |
| `Acc_Megaphone`, `Acc_SawBlade` | 0,4 × 0,2 × 0,3; 0,7 × 0,08 × 0,5 | rechte Hand |
| `Drone_Spotter` | 1,0 × 1,0 × 0,5 | eigenes Modell, `Anim_Rotor_0..3` |
| `Turret_Small`, `Tesla_Coil` | 0,8 × 0,8 × 1,1; 0,5 × 0,5 × 1,2 | eigene Modelle, `Anim_Head` |

Budget: Waffe 900, Zubehör 350, Drohne 700. **Abnahme:** alle Dateien da, Bild jeder Waffe neben `rail_gun`, Zubehör auf dem Figurenmodell aus Spielsicht.

## 4. P1: Daten und reine Logik
**Dateien:** `Scripts/Raid/Maps/IndustrialLayout.cs`, `IndustrialProps.cs` (nur die Streuteil-Tabelle), `IndustrialNavCheck.cs`, `Scripts/Raid/Industrial/IndustrialEventPlan.cs`, `Tests/EditMode/IndustrialLayoutTests.cs`, `IndustrialEventPlanTests.cs`.

```csharp
namespace Dustline.Raid
{
    public enum IndustrialZone { Gate, Warehouses, RailYard, Factory, Refinery, Scrapyard, PowerPlant, Foundry }
    public enum IndustrialWall { Brick, Metal, Concrete }

    public static class IndustrialLayout
    {
        public const float Half = 110f, Inner = 108.5f, StoreyHeight = 4f;
        public static readonly Vector3 PlayerStart = new Vector3(-100f, 0f, -100f);

        public readonly struct Opening { public readonly DoorSide Side; public readonly float At, Width; }
        public readonly struct Plate { public readonly int Floor; public readonly Rect Area; }
        public readonly struct Stair { public readonly int From; public readonly Rect Area; public readonly DoorSide Up; }
        public readonly struct Fixture { public readonly string Piece; public readonly Rect Area; public readonly int Floor; }

        public sealed class Building
        {
            public string Id, Name; public IndustrialZone Zone; public IndustrialWall Wall;
            public Rect Footprint; public int Storeys;
            public Opening[] Doors; public Plate[] Plates; public Stair[] Stairs; public Fixture[] Fixtures;
        }
        public sealed class Road { public string Id, Name; public bool AlongX; public float At, From, To, Width; }
        public sealed class Lane { public string Name; public float Width; public Vector2[] Points; }
        public sealed class Block { public string Piece; public IndustrialZone Zone; public Rect Area; public float Radius; } // Radius > 0: rund
        public readonly struct Prop { public readonly string Piece; public readonly IndustrialZone Zone; public readonly Vector2 At; public readonly int Floor; public readonly float Yaw; }
        public sealed class Container { public string Kind; public IndustrialZone Zone; public Vector2 At; public int Floor; public string Variant; }
        public readonly struct Member { public readonly string Prefab; public readonly int Count; }
        public sealed class Squad { public string Id; public IndustrialZone Zone; public Vector2 At; public int Floor; public Member[] Members; public SquadRoutine Routine; public Vector2[] Way; public bool Boss; public string Variant; }
        public sealed class Exit { public string Id, Name; public Vector2 At; public ExitRule Rule; public float OpensAfter; public bool Hidden; }
        public enum HazardKind { SlagChannel, FurnaceHeat, CastingLine, Conveyor, Transformer, Steam, Gas, Press, Train, Fire }
        public sealed class Hazard { public string Id; public HazardKind Kind; public Rect Area; public float Radius; public int Floor; }
        public sealed class Story { public string Id; public Vector2 At; public int Floor; public float Radius; }

        public static readonly Building[] Buildings; public static readonly Road[] Roads; public static readonly Lane[] Lanes;
        public static readonly Block[] Blocks; public static readonly Container[] Containers; public static readonly Squad[] Squads;
        public static readonly Exit[] Exits; public static readonly Hazard[] Hazards; public static readonly Story[] Stories;
        public static readonly MapVariant[] Variants; public static readonly Vector2[] ReinforcementSpots;
        public static Prop[] Props => IndustrialProps.All;

        public static Vector3 World(Vector2 at, int floor); // (x, floor * 4, z)
        public static int LootTier(IndustrialZone zone, int floor);
        public static float Difficulty(IndustrialZone zone);
        public static Squad FindSquad(string brainName);    // "Squad <id>"
        public static IEnumerable<Vector3> BossHomes();
    }

    public enum IndustrialEvent { NightFreight, ShiftSiren, Blackout, ToxicLeak, MagnetDrop, Tapping }
    public readonly struct PlannedEvent { public readonly IndustrialEvent Kind; public readonly float At; }
    public static class IndustrialEventPlan
    {
        // zwei verschiedene; das erste zwischen 180 und 480 s, das zweite zwischen 660 und 960 s
        public static PlannedEvent[] Roll(int seed);
        public static string Banner(IndustrialEvent kind);
    }
}
```

Wandstil: Brick für `gatehouse, washhouse, admin, canteen, fire_station, turbine_hall, signal_box, engine_shed, foundry_hall, foreman_tower`; Concrete für `cold_store, switchgear, social_block, lab, pump_house, ore_bunker`; Metal für den Rest. Kühlturm A ist ein eigener Eintrag `Building` mit Id `cooling_tower_a`, runde Wand über `Block` mit Radius 8; der Builder setzt das fertige Modell.

Die Tabellen werden **aus dem Layout abgeschrieben, nicht neu erfunden**; am sichersten mit einem kleinen Skript, das die Markdown-Tabellen liest.

**Tests:** Anzahl je Tabelle wie im Layout (25 Gebäude und der Kühlturm, 6 Straßen, 35 Gassen, 94 Kisten, 24 Trupps, 4 Ausgänge, 26 Geschichten); keine Überschneidung von Gebäuden, Blöcken, Straßen; keine Kiste und kein Prop in Gasse, Tür oder Straße; jede Treppe liegt auf einem Loch der oberen Platte und ihr Ende auf der Platte; gebaute Gebäudefläche ≥ 30 %; Rastertest wie im Layout-Abschnitt 2 mit 0,5 m Zellen: alles vom Start erreichbar; Trupps auf einer Ebene mindestens 15 m auseinander; Ereignisplan über 1.000 Seeds: nie zwei gleiche, Zeiten im Fenster.

`IndustrialNavCheck.Run(out string report)`: für die gebackene Szene, prüft mit `NavMesh.CalculatePath` vom Start zu jeder Kiste, jedem Trupp und Wegpunkt, Ausgang, Questort und jeder Geschichte, je Ebene, und meldet jeden Weg, der nicht `PathComplete` ist.

## 5. P2: Ebenen und Fähigkeiten-Haken
Der Ordner `Scripts/World` ist neu.

**Dateien neu:** `Scripts/World/Storeys.cs`, `StoreyMath.cs`, `FloorTracker.cs`, `StoreyBuilding.cs`, `Scripts/Enemies/IEnemyAbility.cs`, `EnemySleep.cs`, `Tests/EditMode/StoreysTests.cs`, `StoreyRuleTests.cs`.

**Dateien geändert (nur P2 darf sie anfassen):** `Enemies/RangedEnemy.cs, EnemyMind.cs, EnemyNavigator.cs, SquadBrain.cs, ExplosiveVest.cs`; `Combat/NoiseBus.cs, Blast.cs, Destructible.cs, Grenade.cs, ExplosiveProp.cs`; `Loot/LootContainer.cs, LootPickup.cs`; `UI/Hub/ContainerInteraction.cs, GroundLoot.cs`; `UI/Minimap/MinimapView.cs`; `Raid/ExtractionZone.cs, DestructibleScatter.cs`; `Fx/GuideMarkers.cs`; `Quests/QuestData.cs, QuestRaidDirector.cs`; `Audio/Sfx.cs, SurfaceMap.cs`; `Player/PlayerWeapon.cs`.

Was wo hineinkommt, steht im Design 4.3 bis 4.5. Schnittstellen über das dort Gezeigte hinaus:

```csharp
namespace Dustline.World
{
    // zusätzlich zu den Mitgliedern aus Design 4.3, dieselbe Klasse
    public static class Storeys
    {
        internal static void Register(); internal static void Unregister(); // nur FloorTracker und Tests
        public static bool Sample(Vector3 centre, float feet, float radius, out Vector3 point); // NavMesh auf eigener Ebene
    }
    public static class StoreyMath
    {
        public static int NextFloor(int current, float feetY); // hoch ab +2,4 m, runter ab +1,6 m
        public static bool Hidden(int partFloor, bool roof, int playerFloor, bool inside, bool blocking);
        public static bool Contains(Rect footprint, float margin, Vector3 point);
    }
    public sealed class FloorTracker : MonoBehaviour
    {
        public static FloorTracker Current { get; }
        public int Floor { get; }
        public event System.Action<int> FloorChanged;
    }
    // Kinder heißen L0, L1, L2, Roof; Außenwände darunter Wall_N, Wall_E, Wall_S, Wall_W
    public sealed class StoreyBuilding : MonoBehaviour
    {
        public void Setup(Rect footprint, int storeys, bool open); // open: Rohrbrücke
        public bool Contains(Vector3 point); public int Storeys { get; }
    }
}
namespace Dustline.Enemies
{
    public interface IEnemyAbility
    {
        // jedes Bild, wenn der Gegner kämpft und das Ziel auf seiner Ebene ist. true: die Fähigkeit steuert
        // dieses Bild selbst, RangedEnemy bewegt sich und schießt nicht.
        bool Tick(RangedEnemy self, Health target, float distance, bool clearShot, float dt);
    }
    // neue Mitglieder in der vorhandenen Klasse RangedEnemy (sie bleibt eine Datei, nicht partial)
    public class RangedEnemy
    {
        public void AbilityMove(Vector3 flatVelocity);
        public void AbilityFace(Vector3 flatDirection, float dt);
        public bool ClearShotTo(Vector3 point);
        public bool Asleep { get; set; }        // gesetzt von EnemySleep: Update macht nichts, Figur aus
        public float WeaponPace { get; set; }   // 1 = normal; Boss-Phasen
        public System.Action<Health> OnFired;
    }
}
```

`RangedEnemy` holt die Fähigkeit in `Awake` mit `TryGetComponent(out IEnemyAbility)`; steht keine da, ist der Ablauf unverändert. Der Aufruf kommt nach der Betäubung und nach dem Nachladen, vor Bomber, Flanke und Schuss. `PlayerWeapon` und `Projectile` werden zusätzlich von P4 gebraucht: `Projectile.cs` gehört P4, für `PlayerWeapon.cs` baut P2 den Lärmwert `weapon.NoiseScale` mit ein (Feld kommt aus P4; bis dahin auskommentiert mit `// P4`).

`QuestPlace.floor`: `public int floor = -1;`. `QuestData.Bosses` bekommt `"the_dynamo", "the_compactor"`.

**Tests:** `Storeys` aus: `Same` ist für alle Höhen wahr, `Tilt` gibt die Eingabe bitgleich zurück, `FeetOf` ist 0. An: Grenzen 2,19 / 2,21; Ebenen mit Trägheit. Blast, Beute, Kiste, Ausgang, Geräusch je einmal aus und an. Granate: Ring und Mitte bei 0 unverändert 0,07 und 0,3; bei Ebene 1 4,07 und 4,3. Sichtregel als Tabelle für alle Fälle aus Design 4.5. **Alle vorhandenen Tests bleiben unverändert grün** (in P8 bestätigt).

**Abnahme ohne Unity:** kompiliert; `git diff` zeigt in jeder geänderten Datei nur Zeilen, die an `Storeys.Active`, `IEnemyAbility`, `Asleep` oder neuen Feldern hängen.

## 6. P3: Gegner und Bosse
**Dateien neu:** `Scripts/Enemies/Industrial/` mit `WelderAbility.cs, ShieldPlate.cs, RipperAbility.cs, ElectricianAbility.cs, TeslaCoil.cs, GasserAbility.cs, GasCloud.cs, EngineerAbility.cs, MiniTurret.cs, OverseerAura.cs, SlaggerAbility.cs, SlagPool.cs, DroneBody.cs, BossBase.cs, ForemanBoss.cs, DynamoBoss.cs, FuseBox.cs, CompactorBoss.cs, BossMath.cs`; `Editor/IndustrialEnemyBuilder.cs`; `Tests/EditMode/IndustrialEnemyTests.cs`.
**Geändert:** `Enemies/EnemyRoster.cs, SquadTiers.cs`; `Raid/RaidEscalation.cs` und `Raid/DayNight/NightRaid.cs` (nur der Aufruf von `Pick`).

```csharp
public static class EnemyRoster
{
    public const string Riveter = "Enemy_Riveter", Welder = "Enemy_Welder", Loader = "Enemy_Loader", Ripper = "Enemy_Ripper",
        Electrician = "Enemy_Electrician", Gasser = "Enemy_Gasser", Engineer = "Enemy_Engineer", Overseer = "Enemy_Overseer",
        Slagger = "Enemy_Slagger", Drone = "Enemy_Drone", Foreman = "Enemy_Foreman", Dynamo = "Enemy_Dynamo", Compactor = "Enemy_Compactor";
    public static readonly string[] Industrial;       // die zehn
    public static readonly string[] IndustrialBosses; // die drei
    public static (string prefab, EnemyTier tier) Pick(string mapId, float difficulty, System.Random random); // andere Maps: altes Pick
}
public abstract class BossBase : MonoBehaviour, IEnemyAbility
{
    public int Phase { get; }                      // 0, 1, 2
    public void Configure(Vector3 home, float leash);
    protected abstract float[] PhaseAt { get; }    // z. B. { 0.6f, 0.3f }
}
public sealed class ForemanBoss : BossBase { public static event System.Action TapRequested; }  // P5 hört zu
public sealed class DynamoBoss : BossBase { public void Link(IReadOnlyList<FuseBox> boxes); }
public sealed class CompactorBoss : BossBase { public static event System.Action<Vector3> CubeThrown; }
```

- `Regular`, `Bosses`, `Weight` und `Pick(float, Random)` bleiben unverändert. Gewichte der neuen Liste: Riveter 4; Raider 2; Ripper 2; Welder, Loader, Electrician, Gasser, Slagger 1,5 ab 0,5; Engineer, Overseer 1 ab 0,6; Drone 1,5; Rifleman 1.
- Werte aus Design 5 und 6. Rollen: Riveter, Electrician, Gasser, Engineer, Overseer, Drone, Dynamo, Foreman `Gunner`; Welder, Ripper `Stormer`; Loader, Slagger, Compactor `Tank`. `TankPlate` bleibt unberührt, `ShieldPlate` ist die neue Fassung mit einstellbarem Winkel (`IDamageModifier`).
- Drohne: `RangedEnemy` mit `CharacterController`, ohne `EnemyAvatar`; `DroneBody` hält das Modell 0,9 m über der Figurenmitte und schwingt.
- Gasser und Slagger werfen ohne `Grenade`: eigener Wurf mit `CombatFx`-Ring in der Bodenhöhe aus `Storeys.GroundAt`.
- `Combat/Projectile`-Erweiterungen kommen aus P4 und werden hier nicht gebraucht.
- `IndustrialEnemyBuilder` folgt dem Muster von `EnemyRosterBuilder` (Menü `Dustline/Build Industrial Enemies`), hängt die Prefabs an `EnemyContent.asset` an und ersetzt keine Einträge. `EnemyRosterBuilder` schreibt die Liste neu; deshalb läuft der Industrial-Builder immer **danach**.

**Tests:** `Pick(float, Random)` liefert für 200 feste Seeds dieselbe Folge wie vor der Änderung (Folge im Test festschreiben, bevor die Datei geändert wird); `Pick("valeria", …)` ebenso; neue Typen erscheinen nur bei `industrial`. `ShieldPlate`: vorn 0,25, bei 54° / 56° Wechsel, hinten 1,3. Phasenwechsel genau einmal. Dynamo: 0,3 mit Kasten, 1 ohne. Leine und Heilung. Rammen gegen Wand betäubt 2,5 s (Logik in `BossMath`).

## 7. P4: Waffen und Items
**Dateien neu:** `Scripts/Combat/BurnStatus.cs, ChainHit.cs`; `Editor/IndustrialWeaponBuilder.cs`; `Tests/EditMode/IndustrialWeaponTests.cs`.
**Geändert:** `Combat/WeaponDefinition.cs, Projectile.cs`; `Economy/EconomyContent.cs`; `Loot/ItemDefinition.cs` (nur `bool fireProof`).

```csharp
// neue Felder in der vorhandenen Klasse, je [SerializeField] privat mit öffentlichem Getter wie die alten
public class WeaponDefinition { float BurnDamage, BurnSeconds; int ChainTargets; float ChainRange; float ChainFactor; float BlastRadius; float NoiseScale = 1f; }
public sealed class BurnStatus : MonoBehaviour { public static void Apply(Health target, float perSecond, float seconds, Team team, GameObject source); }
public static class ChainHit { public static int Pick(Vector3 from, IReadOnlyList<Health> all, Health first, int count, float range, List<Health> result); }
```

- Alle Werte aus Design 7. Neue Felder stehen auf 0 (Lärm 1); vorhandene Waffen-Assets werden nicht neu geschrieben.
- `ChainHit` und Explosion achten auf `Storeys.Same`. Bis P2 da ist, gegen eine lokale Kopie der Signatur arbeiten.
- `EconomyContent`: `nail_gun`, `dust_torch`, `rivet_cannon`, `welding_mask` aus `Planned` in die Itemliste, dazu `storm_coil`, `scrap_launcher`, `dynamo_core`, `compactor_plate`; Trophäen für `Container_CorpseForeman`, `Container_CorpseDynamo`, `Container_CorpseCompactor`. `dust_torch`, Bosswaffen und Maske haben keinen Kaufpreis.
- Der Builder legt Items, Waffen, drei Bosskisten und die 5-%-Einträge an, trägt sie in den `ItemCatalog` ein und lässt andere Einträge in Ruhe. Rezepte: keine.

**Tests:** jede alte Waffe verhält sich gleich (Projektil ohne neue Felder erzeugt keinen Brand, keine Kette); Brand nimmt den stärkeren Wert; Kette springt nie zweimal auf dasselbe Ziel; Ids eindeutig und nicht mehr in `Planned`; feuerfeste Maske hebt Brand auf.

## 8. P5: Gefahren und Ereignisse
**Dateien:** `Scripts/Raid/Industrial/HazardZone.cs, HazardMath.cs, HazardVisual.cs, ConveyorBelt.cs, SteamVent.cs, CarPress.cs, FreightTrain.cs, VaultDoor.cs, PowerGrid.cs, IndustrialDirector.cs, SirenSquads.cs, MagnetCrane.cs`; `Tests/EditMode/IndustrialHazardTests.cs`.

```csharp
public sealed class HazardZone : MonoBehaviour
{
    public void Setup(IndustrialLayout.Hazard data);
    public bool Hot { get; }                    // gerade gefährlich
    public void Trigger(float warn, float hot); // Abstich, Leck, Presse
    public void SetPowered(bool on);
}
public static class HazardMath
{
    public static bool Hot(float time, float warn, float on, float period);
    public static float Damage(float perSecond, float tick, Team victim, bool permanent); // Gegner 25 % bei Dauerzonen
}
public static class PowerGrid { public static bool On { get; } public static event System.Action<bool> Changed; }
public sealed class IndustrialDirector : MonoBehaviour
{
    public static IndustrialDirector Current { get; }
    public void Force(IndustrialEvent kind);    // Cheat und Tests
    public event System.Action<IndustrialEvent, Vector3, bool> Changed; // Beginn / Ende, für die Minimap
}
```

- Schaden über `Health.TakeDamage` mit `Team.Enemy` für den Spieler und `Team.Player` für Gegner; die Quelle trägt `IKillCreditRelay`.
- Förderbänder verschieben die Figur über `CharacterController.Move`, nur wenn sie darauf steht. Zug: Kollider fährt mit, Treffer über eine eigene Box, nicht über Physik.
- Banner: `RaidEscalation.Banner` ist ein `event` und von außen nicht auslösbar. P3 besitzt die Datei und ergänzt `public static void Announce(string text)`.
- `VaultDoor` öffnet, wenn der Foreman besiegt ist oder `PowerGrid.On == false`; von innen immer. Kein Teil des NavMesh.
- `ToxicLeak` und `SirenSquads` erzeugen Gegner über `EnemyRoster.Spawn` und ein `SquadBrain` wie `RaidEscalation.SpawnWave`.

**Tests:** Takte an den Grenzen, Schaden je Sekunde unabhängig von der Bildrate (60 gegen 20 Bilder), Dauerzone gegen Gegner 25 %, Tür-Regeln, Ereignis verschiebt sich bei Extraktion um 20 s.

## 9. P6: Auswahl, Quests, Himmel
**Dateien neu:** `Scripts/World/MapSky.cs, IndustrialLook.cs`; `Scripts/Raid/Maps/IndustrialAmbience.cs`; `Resources/Quests/quests.industrial.json`; `Resources/UI/map_industrial.png` (entsteht in P9 aus einem echten Bild).
**Geändert:** `Core/SceneNames.cs`; `Raid/RaidMaps.cs, MapBosses.cs`; `Raid/DayNight/DayNightCycle.cs`; `Quests/QuestText.cs`; `Resources/Quests/quests.places.json` (nur die sechs `i_`-Zeilen); `Editor/MinimapBaker.cs, DestructiblesBuilder.cs`; Tests `RaidMapsTests, QuestTests`.

```csharp
public static class MapSky
{
    public static System.Func<SkyState, SkyState> Modifier; // null: Himmel unverändert
    public static SkyState Apply(SkyState s) => Modifier == null ? s : Modifier(s);
}
```

- `DayNightCycle`: nur die Stelle, an der das Licht gesetzt wird, ruft `Apply` auf. `darkness` für die Sicht der Gegner bleibt der unveränderte Wert. Stromausfall setzt seinen eigenen Faktor in `IndustrialLook` und verkürzt die Sicht über einen Multiplikator in `RangedEnemy.EffectiveDetectionRange` (neues Feld `public static System.Func<float> SightScale`, liefert P2 mit, Standard `() => 1f`; das vorhandene `DetectionScale` gehört `DayNightCycle` und bleibt unberührt).
- `IndustrialLook`: Kamera 10 m zurück, bevor `IsometricFollowCamera.Start` den Abstand merkt (Szenenwert, gesetzt von P7), Schattenweite beim Laden merken und in `OnDisable` zurücksetzen. Im Editor darf das `RPAsset` danach nicht geändert auf der Platte liegen.
- `RaidMaps`: `Scene = SceneNames.RaidIndustrial`, Uhr und Punkte aus Design 3 und Layout 10, Text ohne „Not on the map yet“, Boss „The Foreman, The Dynamo, The Compactor“.
- `DestructiblesBuilder`: `Map("industrial", (Barrel, 22), (Canister, 12), (Crate, 16), (Fence, 0), (Sandbags, 10))`.
- `MinimapBaker`: Szene und Grenzen ergänzen; vor dem Bild alle `Roof` und `L1`/`L2` ausblenden, damit die Karte Grundrisse zeigt.
- **Tests, die sich ändern müssen, weil sie das Fehlen der Map festschreiben:** `RaidMapsTests` (Liste der angekündigten Maps wird leer), `QuestTests` (`MapAvailable("industrial")` wird wahr; Halbmaß 110; die Kistenprüfung gilt jetzt auch hier; in die feste Liste der Industrial-Quests kommen Q-IND-01 bis -03). Sonst keiner.

**Abnahme:** `quests.*.json` gültig, jede Orts-Id vorhanden, Ziele in `QuestData.Bosses`.

## 10. P7: Builder
**Dateien:** `Editor/IndustrialBuilder.cs, IndustrialBuildingAssembler.cs, IndustrialDresser.cs, IndustrialChunkMerger.cs, IndustrialKit.cs, IndustrialStories.cs`; `Tests/EditMode/IndustrialSceneTests.cs`.

```csharp
public static class IndustrialBuilder { [MenuItem("Dustline/Build Industrial")] public static void Build(); }
public static class IndustrialBuildingAssembler { public static StoreyBuilding Assemble(IndustrialLayout.Building b, Transform parent); }
public static class IndustrialKit { public static GameObject Piece(string name, float w, float d, float h, bool solid); } // fehlt die FBX: grauer Quader in Sollgröße und Warnung
```

Ablauf in `Build()`: Szene aus `Raid.unity` kopieren und Valeria-Wurzeln entfernen (Muster `SuburbsBuilder`); Boden (Kollider-Oberkante y 0); Mauer, Tore, Kulisse; Straßen, Gleise, Patches; Gebäude; Blöcke; Streuteile; Wandregel; Geschichten; Gefahren, Ereignisorte; Kisten, Trupps, Bosse, Ausgänge, Start; NavMesh; Zusammenfassen; Bau-Einstellungen; `IndustrialNavCheck`.

- Bodenkollider heißen `Deck_L0`, `Deck_L1`, `Deck_L2`, nie „Slab“ (das wird als nicht begehbar behandelt). Unter Treppen steht ein Sperrkollider. `VaultDoor`, Schranken und Zug bekommen `NavMeshModifier` mit „ignorieren“.
- Außenwände: Wandstücke von Ecke zu Ecke, Türen genau auf `At`; Reste mit 2-m- und 1-m-Teilen, der letzte Rest wird höchstens ±6 % gestreckt.
- Geländer an allen offenen Plattenkanten außer an Treppenmündungen. Galeriestützen alle 8 m an der Kante, nie in einer Gasse.
- `IndustrialChunkMerger` fasst je 16-m-Feld **und Ebene** zusammen, Gebäude je 8-m-Feld, Ebene und Wandseite. Hoch ist ein Teil, wenn es mehr als 2,3 m **über seiner eigenen Ebene** steht. Speicher wie in Design 10, binär über `SuburbsAssetStore`.
- Farbpalette: `SuburbsPalette.Begin(texture, material)` mit eigenen Pfaden unter `Art/Models/Industrial/Generated/`.
- Wiederholbar: zweimal bauen ergibt dieselbe Szene.

**Szenentests:** Szene lädt und steht in den Bau-Einstellungen; Zahl der Kisten, Trupps, Ausgänge wie im Layout; Unterkanten nach Design 4.8; alle `StoreyBuilding` haben ihre Ebenen und ein Dach; kein Teil über 14 m ohne `FadeGroup`; NavCheck ohne Befund; keine Datei unter `Industrial/` über 50 MB.

## 11. P8: Zusammenbau (Hauptsession, in dieser Reihenfolge)
1. P1, P2 zusammenführen, Unity importieren lassen, **alle vorhandenen Tests**. Sind sie grün, Valeria und Suburbs je einmal kurz spielen.
2. P4: `Dustline/Build Industrial Weapons`.
3. P3: `Dustline/Build Enemy Roster`, dann `Dustline/Build Industrial Enemies`.
4. FBX aus K1 bis K3 importieren; Größenprüfung gegen die Tabellen.
5. P5, P6, P7. `Dustline/Build Destructibles`, dann `Dustline/Build Industrial`, dann `Dustline/Bake Minimaps`.
6. Alle Tests; NavCheck; ein ganzer Raid von Hand, ein Raid bei Nacht, jedes Ereignis über `Force`.

Fehlt ein Paket, geht es trotzdem weiter: fehlende Modelle werden graue Quader, fehlende Gegner ersetzt der Builder durch `Enemy_Raider` und warnt.

## 12. P9: Messen und Abnahme
- Draw Calls und Dreiecke an zehn Punkten: Start, Verwaltung E2, Lagerhalle Mitte, Containergasse (56, −82), Montagehalle E0 und E1, Walzwerk, Raffinerie unter der Brücke, Schrotthof, Schmelze. Ziel unter 200, Wunsch 160.
- Bilder der gleichen Punkte bei Tag und Nacht nach `docs/devlog/industrial/`. Prüfen: Figur lesbar (Design 2.2), Raum nie leer, nichts eingesunken, nichts aufgeschnitten.
- Beute aus 20 simulierten Raids: 700 bis 1.500 Münzen je Weg mit rund 25 Kisten.
- `docs/next-session.md` und Changelog. Handy-Test macht Orhan später, eine APK gehört nicht zum Auftrag.

Reißt ein Punkt die Grenze: zuerst Streuteile in dem Feld halbieren, dann Wandteile, dann Kulisse. Laufwege, Deckung und Geschichten bleiben.
