# Dressing mit Sinn (Teil C) Implementation Plan

Spec: `docs/superpowers/specs/2026-12-21-lebendige-maps-design.md`, Abschnitte C und „Glaubwürdigkeit“. Geschichten und Orte: Tabellen „Kleine Geschichten“ in den beiden Layout-Entwürfen.

## C1: Neue Teile in Blender (`tools/blender/kit2/stories.py`)
Alle über `ADD_TO` in `suburbs_life.fbx`. Budget 600 Dreiecke, größere Teile 1.200. Namen und Maße (Breite x, Tiefe z, Höhe y) sind verbindlich, Unity trägt sie so ein:

| Name | B x T x H | fest | Inhalt |
|---|---|---|---|
| Grave_Stone | 0,8 x 0,4 x 1,0 | ja | verwitterter Stein, Moos, Sockel |
| Grave_Cross | 1,0 x 2,0 x 1,1 | nein | Erdhügel mit Holzkreuz |
| Picnic_Set | 2,2 x 1,8 x 0,4 | nein | Decke, Korb, Thermoskanne |
| Shelf_Fallen | 2,2 x 1,2 x 0,7 | ja | umgekipptes Ladenregal, Schachteln |
| Luggage_Pile | 1,6 x 1,2 x 0,9 | nein | Koffer, Taschen |
| Greenhouse_Broken | 3,0 x 2,4 x 2,1 | ja | Rahmen, Glas halb zerschlagen |
| Hunting_Stand | 1,8 x 2,2 x 4,2 | ja | Hochsitz mit Leiter |
| Goal_Post | 5,0 x 1,4 x 2,1 | ja | Fußballtor, Netzrest (nur Pfosten kollidieren) |
| Barrier_Pole | 4,6 x 0,5 x 1,1 | ja | Schlagbaum, rot-weiß |
| Workbench | 2,0 x 0,8 x 1,2 | ja | Werkbank mit Werkzeug |
| Coop | 1,8 x 1,4 x 1,5 | ja | Hühnerstall |
| Reed_Clump | 1,2 x 1,2 x 1,3 | nein | Schilf |
| Grass_Tuft | 0,7 x 0,7 x 0,45 | nein | hohes Gras, höchstens 60 Dreiecke |
| Flower_Patch | 0,9 x 0,9 x 0,35 | nein | Blumen, höchstens 120 Dreiecke |
| Crop_Row | 3,0 x 0,6 x 0,6 | nein | Feldreihe, höchstens 150 Dreiecke |

Dazu ein Huhn als eigenes Tier `Hen` (Datei wie `Cat.fbx`, höchstens 300 Dreiecke, ein Mesh).

## C2: Boden (`GroundDetail`, `GroundDetailBuilder`)
Flache, unregelmäßige Flecken mit Seed: Erde vor Türen und Toren, Reifenspuren auf Wegen, Risse und Flicken auf Asphalt, Pfützen, Ölflecken, Laub unter Bäumen, helle und dunkle Grasflecken. Kein Collider, kein Schatten, über die Palette in 16-m-Chunks.

## C3: Zonen und Geschichten
Beide Dressings: Streuung nur nach Regel (Waldrand, Feldrain, Garten, Straßenrand, Hof, Platz). 12 Geschichten je Map. Jeder Garten bekommt ein Tor (neun Flächen in den Suburbs sind heute zu).

## C4: Leben
Valeria: Krähen, Hund, Katze, Hühner auf dem Hof, Vogelschwarm. Beide: mehr Rauch, Laub.

## C5: Abnahme
Tests, NavCheck, Draw Calls an den Punkten aus `docs/devlog/layout-b/messung.md` (Ziel unter 200), Bilder, Handy-Build, Changelog.
