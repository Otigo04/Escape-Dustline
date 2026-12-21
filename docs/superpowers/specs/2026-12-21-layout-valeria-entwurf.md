# Valeria: Layout-Entwurf Dorf (Teilprojekt B)

Stand 21.12.2026, Entwurf zur Abnahme durch Orhan. Grundlage: `2026-12-21-lebendige-maps-design.md` (Teil B und „Rahmen“). Nur ein Vorschlag, noch kein Code geändert.

Skizzen (1 px = 8 cm, Raster 8 m, Norden oben):

- Nachher: `2026-12-21-layout-valeria-entwurf.svg` / `.png`
- Vorher, aus denselben Daten gezeichnet: `2026-12-21-layout-valeria-vorher.svg` / `.png`

## Idee

Valeria wird ein Straßendorf mit Anger. Die Landstraße kommt wie heute von der Unfallstelle im Südwesten, wird am Ortseingang zur Dorfstraße (5 m) und läuft am **Dorfplatz** vorbei nach Norden. Am Platz stehen Kapelle, Laden und Stadthäuser dicht beieinander. Von dort gehen drei Gassen ab: die **Obergasse** nach Westen zur Ruine und zum Funkmast, der **Postweg** nach Osten zum Wachposten und der **Hofweg** nach Südosten zum Großen Hof. Höfe haben Mauern und Tore. Freie Flächen bekommen einen Zweck (Feld, Weide, Obstwiese, Waldrand, Schrottplatz) statt leerem Gras.

Drei Regeln gelten überall:

1. **Front zur Straße, 2–5 m von der Straßenkante.** Ausnahme sind Hofgebäude, die zum Hof zeigen (Bauernhaus, Scheune, Remise, Maschinenscheune), und die Kapelle, die zum Platz zeigt.
2. **Hoch nur im Norden und Osten.** Die Kamera schaut von Südwest. Zweistöckige Typen (Stadthaus, Laden mit Wohnung, Reihenhaus) stehen deshalb nördlich oder östlich der Wege. Süd- und Westseiten bekommen Bungalow, Einfamilienhaus, Ruine (ohne Dach), Mauer oder Hecke. Wald steht nur am Nord- und Ostrand. Am Süd- und Westrand gibt es nur Wiese, Schilf und Hecke.
3. **Höfe sind von Norden und Osten umbaut**, im Süden und Westen nur von Mauer und Tor.

Die Map bleibt 112 x 112 m. Start (-47/-45) und alle drei Ausgänge bleiben auf ihren Koordinaten. Die Story-Orte bleiben erhalten: Lkw-Unfall am Start, Hof mit Scheune, Wasserturm und Windmühle, Kapelle, Ruine mit Keller, alter Wachposten mit Turm, Lager des Scrap Warlord, Schrottplatz.

## Zonen

| Zone | Lage (x / z) | Inhalt |
|---|---|---|
| A Ortseingang | -56..-8 / -56..-30 | Start, Lkw im Graben, abgebrannter Hof (`crash_farm`), Zollhaus, Plünderer-Feuer. Straßengraben an der Nordseite, Bruchsteinmauer am Nordrand der Straße |
| B Dorfplatz | -16..1,5 / -0,5..10,25 | Pflaster, Brunnen (`Fountain`, statt `Well`) in der Mitte, Bänke, Laternen. W: Kapelle, N: Laden + Stadthaus (aneinander gebaut), O (jenseits der Straße): zwei Stadthäuser, SO: Einfamilienhaus |
| C Kirchhof | -26..-10 / -15..-6 | Gräber, Bruchsteinmauer, Tore N und S |
| D Oberdorf | -20..16 / 14..52 | Dorfstraße Nord: Bungalow mit Garage, Reihenhaus-Block (Ostseite), Doppelhaus (Westseite, einstöckig). Autobarrikade am Ortsausgang |
| E Obergasse | -52..1,5 / 8..42 | Bungalow, Einfamilienhaus, Ruine mit Keller, Gemüsegarten mit Hecke, Funkmast am Ende |
| F Obstwiese und Teich | -56..-26 / -36..2 | Obstbäume im 5-m-Raster, Ruine darin, Teich mit Schilf, Mähwiese. Westrand: Hecke |
| G Großer Hof | 17,5..44 / -51..-21 | Hofplatz mit Bauernhaus (N), Scheune (O), dachloser Remise (S), Mauer mit Tor (W, Ende des Hofwegs). Silo neben der Scheune (`Silo.fbx` wird endlich benutzt), Wasserturm bleibt |
| H Felder | 11..55 / -54..-33 | Kartoffelacker südlich vom Hofweg, Weizenfeld mit Windmühle im Südosten, beide mit Reihen N-S. Graben am Bach beim Furt-Ausgang |
| I Maschinenhof und Weide | 19..55 / -20..-7 | Kieshof, Maschinenscheune mit Tor nach Westen, Weide mit Holzzaun und zwei Toren |
| J Wachposten | 20..50 / -8..20 | Schlagbaum mit Häuschen am Postweg, Baracke (N), Lager (S), Schmiede (neu), Turm, Drahtzaun |
| K Warlord-Lager | 24..44 / 32..50 | bleibt wie heute. Daneben Stoppelfeld mit Hochsitz (Blick aufs Lager) |
| L Waldrand | Nord- und Ostrand | dicht, mit Unterholz. Spart die Ausgänge mit 5 m Abstand aus |
| M Schrottplatz | -7..3,5 / -50..-39 | Drahtzaun mit zwei Toren, Wrackstapel |

## Gebäude (26, davon 24 begehbar)

Yaw = Blickrichtung der Tür (0 = Norden/+z, 90 = Osten). „Neu“ heißt: zusätzliches Gebäude. Neue Typen aus Teil A: `Townhouse` 7x9, `BungalowGarage` 15x7 (Haus 11x7 + Garage 4x6 am Nordende), `Farmhouse` 14x9, `Terrace` 18x8, `ShopFlat` 8x9. `Double` bleibt 13x8.

| id | Typ | x / z | Yaw | vorher | Notiz |
|---|---|---|---|---|---|
| `crash_farm` | Bungalow (Ruine) | -31 / -49 | 339 | -28 / -50 | abgebrannt, Südseite der Straße |
| `tollhouse` | Single | -14 / -41,5 | 328 | -14 / -49 | Zollhaus, einstöckig |
| `chapel` | Church | -21 / 2,5 | 90 | -30 / -8 | Tür nach Osten zum Platz |
| `store` | ShopFlat | -6 / 21,5 | 180 | -2 / 30, Bakery | **Bug-Fix:** stand auf der Landstraße. Jetzt 2,2 m von der Obergasse, Tür zum Platz |
| `house_well` | Townhouse | -14 / 21,5 | 180 | -14 / 18, Single | an den Laden gebaut (0,5 m Fuge) |
| `house_square` | Single | -4,5 / -5,5 | 90 | -14 / -16 | Südostecke des Platzes, einstöckig |
| `townhouse_e1` | Townhouse | 13 / 2 | 270 | neu | Ostseite der Straße, gegenüber dem Platz |
| `townhouse_e2` | Townhouse | 13 / 10 | 270 | neu | wie e1, 1 m Fuge |
| `cottage` | BungalowGarage | 12,5 / 22 | 270 | 14 / 30, Single | |
| `terrace_north` | Terrace | 5 / 41 | 248 | neu | Ostseite der Dorfstraße Nord |
| `house_north` | Double | -13 / 36 | 68 | 12 / 46 | Westseite, deshalb einstöckig |
| `house_lane` | Bungalow | -24 / 20,5 | 180 | -30 / 24 | Nordseite der Obergasse |
| `house_nw` | Single | -35 / 25,5 | 213 | -30 / 46 | Nordseite der Obergasse |
| `house_west` | Bungalow | -38,5 / 7,5 | 33 | -45 / 10 | Südseite der Obergasse |
| `ruin` | Single (Ruine) | -40,5 / 36,5 | 250 | -44 / 34 | Keller bleibt. **Bug-Fix:** ragte 0,6 m in den Dorfweg |
| `ruin_west` | Single (Ruine) | -43,5 / -6,5 | 198 | -45 / -16 | in der Obstwiese, Tür zum Teichweg |
| `farmhouse` | Farmhouse | 26 / -26 | 180 | 18 / -40, Double | Nordseite des Hofs |
| `barn` | Barn | 39,5 / -36,5 | 270 | 38 / -40 | Ostseite des Hofs, Tor nach Westen |
| `tractor_shed` | Single (Ruine) | 26 / -46,5 | 0 | 36 / -13 | Südseite des Hofs, niedrig, weil ohne Dach |
| `silo` | WaterTower | 48 / -24 | 0 | gleich | bleibt |
| `machine_barn` | Barn | 34 / -13 | 270 | 22 / -12 | Ostseite des Maschinenhofs |
| `house_crossing` | Single | 11 / -15,5 | 297 | neu | Ortseingang, zwischen Hofweg und Postweg |
| `smithy` | Single | 24,5 / 6,5 | 180 | neu | Schmiede am Postweg |
| `guard_post` | Bungalow | 41,5 / 14 | 180 | 38 / 6 | **Bug-Fix:** ragte 2 m in `post_track` und 0,8 m in `camp_track`. Jetzt 4 m Vorplatz |
| `post_store` | Single | 44,5 / -3,5 | 335 | 48 / -6 | Südseite des Postwegs |
| `guard_booth` | BusShelter | 28 / -5,5 | 339 | 26 / 18 | Häuschen am Schlagbaum (Schlagbaum bei 29 / -1) |

Code-Folgen: `HouseType` bekommt die neuen Werte und `SuburbsLayout.SizeOf` die Maße. `Structure.Home` dreht weiter per Blickpunkt. Für die Tabelle ist ein `Structure.House(id, zone, type, palette, x, z, yaw)` mit festem Yaw lesbarer. Landmark-Typen bleiben unverändert.

## Wege

| id | Art | Breite | Punkte (x, z) | Änderung |
|---|---|---|---|---|
| `country_road` | Street | 6 | (-80,-58) (-60,-50) (-44,-45) (-26,-38) (-10,-28) (0,-16) (4,-8) | endet am Ortseingang |
| `village_street` | Street | **5** | (4,-8) (4,13) (2,24) (-3,36) (-7,46) (-9,60) (-10,80) | neu als eigenes Stück: die Dorfstraße, 1 m schmaler, mit 1,2 m Grasrand auf beiden Seiten |
| `farm_lane` (Hofweg) | Path | 4,5 (war 4) | (-2,-18.4) (8,-24) (13,-33) (17,-36) | endet am Hoftor |
| `post_track` (Postweg) | Path | 4,5 (war 4) | (6.5,-5.5) (20,-4) (32,0.5) (44,6) (60,9) | |
| `camp_track` | Path | 3,5 (war 3) | (33,1) (31.5,18) (30,34) | Nebenweg, frei auf 9 m |
| `obergasse` | Path | 4,5 | (1.5,12.5) (-31,12.5) (-41,19) (-47,29) (-51,40) | ersetzt `village_path` |
| `teichweg` | Path | 3,5 | (-14,-30.5) (-26,-21) (-38,-17) (-53,-12) | neu, Nebenweg zu Teich und Obstwiese |

Die Straßen wirken schmaler, weil sie jetzt eingerahmt sind: Grasrand, Mauer, Graben und Hausfronten nach 2–5 m. Die gemessene freie Breite (Gebäude, Mauern und Blocker, ohne Kleinprops) ist an der engsten Stelle 6,3 m (Postweg am Schlagbaum). Überall sonst sind es mindestens 7,5 m.

## Mauern, Zäune, Ränder

- **Bruchsteinmauer (0,8 m, NavMesh-Hindernis):** Hof West (17,5/-30,5 → 17,5/-42,5 → 21,5/-42,5, Tor 17,5/-36), Hof Süd (30,5 → 35,5 bei z -42,5, Tor 33/-42,5), Durchgang Bauernhaus–Scheune (Tor 34,25/-30,5), Kirchhof rundum (Tore -12/-6 und -18/-15), Straßenmauer Nordseite (-35,5/-36,6 → -27,4/-33,5).
- **Holzzaun:** Weide (39..55 / -20..-10,5, Tore 39/-15 und 53/-10,5), Kartoffelacker Nordkante (z -41).
- **Drahtzaun:** Wachposten (34,5/19,5 → 50/19,5 → 50/10,5), Schrottplatz rundum (Tore -1,5/-39 und -7/-45).
- **Hecke:** hinter den Gärten der Obergasse (z 31,5), Westrand (x -55, z -34..-14).
- **Graben (nicht solide):** Nordseite der Landstraße vom Kartenrand bis -37/-37,5, dort liegt der Lkw. Bach am Südrand -6..12 bei z ≈ -54 mit der Furt.
- **Grasrand:** 1,2 m an beiden Straßen. Vorgärten an der Dorfstraße mit niedriger Gartenmauer und einem Tor vor jeder Tür (Teil C setzt die Teile).

Mauern und Zäune als einzelne Props sind teuer (Draw Calls). Deshalb sind es durchgehende Segmente unter 2,3 m, die in die 16-m-Chunks gemergt werden.

## Freie Flächen

| Fläche | Rechteck (xMin, zMin, B x T) | Art |
|---|---|---|
| `village_square` | -16, -0,5, 17,5 x 10,75 | Paving (ersetzt den alten Platz bei -18/0) |
| `farmyard` | 18, -42,5, 17,5 x 12 | Paving |
| `machine_yard` | 19, -19, 11 x 11,5 | Kies (neue `PatchKind.Gravel`, bis dahin Paving) |
| `wheat` | 44,5, -54, 10,5 x 21 | Field, Reihen N-S, Windmühle 51/-50, Vogelscheuche |
| `potato_field` | 11, -54, 9,5 x 13 | Field |
| `lookout_field` | 17,5, 19, 11 x 12 | Stoppelfeld (Dressing-Zone), Hochsitz an der Kante |
| `kitchen_garden` | -29,5, 25, 10 x 6 | Garden, Beete, Hecke |
| `camp_ground` | 24, 32, 20 x 18 | Asphalt, unverändert |
| `churchyard` | -26, -15, 16 x 9 | Dressing-Zone Kirchhof (Gräber, Kreuze) |
| `orchard` / `orchard_east` | -55, -9, 15 x 9 / -37, -9, 9 x 8 | Obstwiese (Bäume im Raster, Fallobst, Leiter) |
| `pasture` | 39, -20, 16 x 9,5 | Weide (Trog, Heu, später Tiere) |
| `scrapyard` | -7, -50, 10,5 x 11 | Schrottplatz |
| `reed`, `meadow_sw`, `hay_meadow` | -46,-36 / -54,-36 / -25,-20 | Schilf, Mähwiese mit Heuhaufen (niedrig, Kameraseite) |
| `forest_*` | Nordrand z 45..55, Ostrand x 46..55 ab z 20 | Waldrand dicht, mit Unterholz |

Teich (-34/-28, 12 x 8) bleibt. Der Blocker `well` wandert zur Platzmitte (-7/4,5, 3 x 3) und trägt den Brunnen (`Fountain`).

## Kleine Geschichten (12, von Hand)

| Nr | Ort (x / z) | Inhalt |
|---|---|---|
| 1 | -40 / -42 | Lkw im Straßengraben, Ladung verstreut, Warnschild (Start) |
| 2 | -20 / -30,5 | Plünderer-Feuer am Zollhaus: Zelt, Kanister an der Straßenmauer |
| 3 | -6 / 14,5 | geplünderter Laden: Kisten, Kühlschrank und Regal vor der Tür, Scherben |
| 4 | -13,5 / -2 | Sandsack-Nest am Kirchentor, Laterne |
| 5 | -6 / 47 | Autobarrikade am Ortsausgang Nord (Roadblock, Van quer, Kombi, Hütchen) |
| 6 | -48 / -6 | verlassenes Picknick in der Obstwiese (neu: Decke, Korb) |
| 7 | -25 / 28,5 | Notlager im Gemüsegarten: Plane, Matratze, zertrampelte Beete |
| 8 | 12 / -31 | Traktor-Wrack und umgekippter Heuwagen in der Hofeinfahrt |
| 9 | 49 / -40 | Vogelscheuche und ausgebrannter Mähdrescher im Weizen |
| 10 | 29 / -1 | Schlagbaum mit Wachhäuschen und Sandsäcken |
| 11 | 25 / 30,5 | Hochsitz mit Blick aufs Lager (Quest-Ort `v_warlord_lookout`) |
| 12 | 40 / 34 | Trophäenwand des Warlords: Graffiti-Tafeln, umgedrehtes Wrack, Feuertonnen |

## Was nachgezogen wird

**Kisten (82, davon 67 in jedem Raid, vorher 72/57).** Regel für Kisten in Gebäuden: Sie behalten ihren Platz im Gebäude (gleicher lokaler Versatz, mindestens 0,8 m von der Wand) und wandern mit dem Gebäude.

| Gebäude | alt → neu |
|---|---|
| `farmhouse` | MedicalBox (15,-41) → (29,-25); Suitcase (21,-39) → (23,-27) |
| `barn` | SupplyCrate (35,-41) → (40.5,-39.5); Toolbox (41,-39) → (38.5,-33.5) |
| `chapel` | Suitcase (-31,-12) → (-22,-1.5); MedicalBox (-29,-4) → (-20,6.5) |
| `house_well` | DuffelBag (-14,18) → (-14,21.5); Footlocker (-10.4,17.7) → (-11.5,19.5) |
| `house_lane` | Toolbox (-30,24) → (-24,20.5); Footlocker (-31.8,20.6) → (-27.5,18.5) |
| `store` | MedicalBox (-2,30) → (-6,21.5) |
| `ruin` | SupplyCrate (-44,34) → (-40.5,36.5); Suitcase (-46,33) → (-41.5,38.5) |
| `guard_post` | WeaponCase (38,6) → (41.5,14); MedicalBox (40,4) → (43,16.5) |
| `tollhouse` | Suitcase (-14,-49) → (-14,-41.5); Footlocker (-16.8,-46.7) → (-17.5,-41) |
| `crash_farm` | Toolbox (-28,-50) → (-31,-49); ScrapPile (-24.6,-48.2) → (-28.5,-46) |
| `house_square` | MedicalBox (-14,-16) → (-4.5,-5.5); Footlocker (-11.7,-13.2) → (-2,-2.5) |
| `ruin_west` | SupplyCrate (-45,-16) → (-43.5,-6.5); ScrapPile (-43.4,-12.8) → (-41.5,-9.5) |
| `house_west` | Suitcase (-45,10) → (-38.5,7.5); Footlocker (-42,7.6) → (-34.5,7) |
| `house_nw` | DuffelBag (-30,46) → (-35,25.5); Footlocker (-26.4,46.4) → (-34,22) |
| `cottage` | Footlocker (14,30) → (12.5,22); MedicalBox (12.3,26.8) → (10,19) |
| `house_north` | Suitcase (11.8,45.9) → (-13,36); Footlocker (8.1,47.6) → (-9.5,33.5) |
| `tractor_shed` | Toolbox (36,-13) → (26,-46.5); ScrapPile (33.2,-10.7) → (23,-44) |
| `post_store` | AmmoCan (48,-6) → (44.5,-3.5); MedicalBox (45.7,-8.8) → (41,-2.5) |
| `machine_barn` | SupplyCrate (23.5,-12) → (34,-11.5); Toolbox (20.5,-9.8) → (32,-14.5) |
| neu (je Mitte + Ecke) | `townhouse_e1` Suitcase (13,2), Footlocker (10,0); `townhouse_e2` MedicalBox (13,10), Footlocker (10,8); `terrace_north` DuffelBag (5,41), Footlocker (5.5,33); `smithy` Toolbox (24.5,6.5), AmmoCan (27.5,4); `house_crossing` Suitcase (11,-15.5), Footlocker (7.5,-17) |

Kisten draußen, die verschoben werden (alle übrigen bleiben, wo sie sind):

- Ortseingang: Suitcase (-33,-46) → (-44,-38.5), Toolbox (-14,-36) → (-11.5,-34), DuffelBag (-4,-30) → (-6,-33.5)
- Hof: DuffelBag (44,-28) → (43,-28.5), SupplyCrate (28,-24) → (36.5,-24.5), AmmoCan (15.5,-7.5) → (19.5,-9.5)
- Dorf: DuffelBag (-10,0) → (-3.5,9), AmmoCan (-40,4) → (-44,0), ScrapPile (-17,46) → (-20.5,47.5)
- Wachposten: SupplyCrate (24,13) → (23,-6.5), Toolbox (46,14) → (49,13), AmmoCan (42.5,1.5) → (35,6)
- Schrottplatz: ScrapPile (-2.5,-41) → (-2.5,-42.5), ScrapPile (-7,-41.5) → (-5,-47.5)
- Varianten: camp_mill (35.5,-52.5) → (47,-51) und (42,-50) → (45.5,-44); camp_pond (-38,-22.5) → (-43,-23.5) und (-31,-21) → (-48.5,-24); camp_scrap (-5,-47.5) → (1.5,-47); camp_north (-41,43) → (-30,43) und (-35,43.5) → (-25,41.5); block_road (9.5,10.5) → (-5.5,30.5); block_farm (12,-20) → (2,-25); convoy (-28,8) → (-30.5,8) und (-34,12.5) → (-35,10.5); stash_west (-52,-8) → (-51.5,-6); stash_mill (51,-36) → (53,-29); stash_post (52,26) → (52.5,25); stash_lane (-20,52) → (-20,50)

**Trupps und Wegpunkte**

| id | Posten | Wegpunkte |
|---|---|---|
| `road_fire` (Camp) | -24 / -31 | – |
| `farm` (Patrol) | 24 / -36 | (10,-27) (17.5,-36) (27,-36) (34.25,-29) (47,-34) (45,-47) (33,-45) (27,-38) |
| `chapel` | -13,5 / 2,5 | – (vor der Kapellentür auf dem Platz) |
| `village` (Patrol) | -3 / 6 | (-3,6) (-24,12.5) (-41,19.5) (-25,28) (-4,29) |
| `guard_post` | 36 / 7 | – |
| `boss` | 34 / 44 | unverändert |
| `machine_yard` (Patrol) | 24 / -12 | (12,-7) (24,-13) (40,-22.5) (44,-12.5) (33,-2) |
| `west_ruins` | -41 / -0,5 | – |
| `north_lane` (Patrol) | 6 / 28 | (5,26) (-3,46) (14,52.5) (17,33) |
| `toll` (Camp) | -15 / -35,5 | – |
| `camp_mill` (Var.) | 47 / -47 | – |
| `camp_pond` (Var.) | -46 / -19 | – (war -34/-19; westlich vom Teich, 26 m vom Start) |
| `camp_scrap` (Var.) | -1 / -45,5 | – |
| `camp_north` (Var.) | -28 / 40 | – |

**Requisiten.** 38 der 101 Props stehen danach in einem Gebäude, auf einem neuen Weg, einer Kiste oder einer Mauer. Neue Plätze (x, z, Yaw):

- Wreck_Van (-40,-42) → (-40.5,-39.5, 115) in den Graben; Wreck_Burned (-28,-44) → (-21.5,-41, 40); Cart_Overturned (-36,-48) → (-23,-44.5); Campfire (-20,-32) → (-22,-30); Tent_Small (-16,-27) → (-27,-30.5); Sandbags (-22,-22) → (-21,-19)
- Bench (-18,-3) → (-10.5,4.5, 90) an den Brunnen; Lamp (4,18) → (7,17); Dumpster (3,35) → (-5,27.5); Mattress (-38,40) → (-33,37); RoadSign_Bent (-8,48) → (-11.5,48); JerryCans (-37,4) → (-37.5,-1)
- Clothesline_Colorful (12,-33) → (16,-27); Wreck_Pickup (9.5,-14) → (8,-32) (Geschichte 8); HayBale (27,-46)/(25.4,-46.6) → (35.5,-46)/(37,-46.5); Shed (26,-1) → (16.5,-24.5); Cart_Overturned (30,-18.5) → (27,-17)
- Roadblock (22,7) → (29,-1, 110) als Schlagbaum; Sandbags (32,15) → (39,8.5), (31,1) → (32.5,-3), (44,0.5) → (36,-3.5), (14,-5.5) → (18.5,-8), (12.6,-7) → (17,-9.5)
- Wreck_Kombi (-4,-38.5) → (-4.5,-41.5); Shed (4,-50) → (-2,-52.5)
- Varianten: camp_pond Campfire → (-46,-22), Tarp → (-49.5,-20.5); camp_scrap Campfire → (-1.5,-48); block_road wandert an den Nordausgang des Platzes: Roadblock (0,30, 20), Sandbags (6.5,30), Cones (2,27); block_farm: Board (1,-23.5), Sandbags (4.5,-26.5), Wreck_Burned (6,-28.5); convoy: Wreck_Van (-28.5,10), JerryCans (-32,9.5), Wreck_Pickup bleibt (-31,15) auf der Obergasse; stash_west: Crates (-54,-8), Mattress (-53.5,-4.5)

Auf einem Weg stehen danach mit Absicht nur noch Roadblocks, Hütchen und das Konvoi-Wrack. Ob daneben ein Durchgang frei bleibt, zeigt erst der NavCheck nach dem Build, denn das Prüfskript kennt die Größe der Props nicht.

**Quest-Orte** (`quests.places.json`, Radius unverändert): `v_farmhouse` 23/-27, `v_ruin_cellar` -40,5/36,5, `v_ruin` -41,5/38,5, `v_guard_post` 43/16,5, `v_barn` 40,5/-39,5, `v_chapel` -21/2,5, `v_chapel_box` -22/-1,5, `v_warlord_lookout` 25/30,5. `v_warlord_tent` 28/39 und `v_truck` -40/-42 bleiben. Jeder Fetch-Ort hat weiter eine Kiste in weniger als 9 m Abstand (`QuestTests`).

**Varianten:** Die IDs und Chancen bleiben gleich, nur der Inhalt wandert wie oben. `block_road` sitzt jetzt am Nordausgang des Platzes statt an der alten Kreuzung.

**Verstärkung** (`ReinforcementSpots`): bleibt. Alle Punkte liegen frei am Rand. (-10,54) liegt auf der Dorfstraße, (-30,52) im Waldrand-Streifen. Dort lässt das Dressing eine Schneise.

**Dressing** (`ValeriaDressing`): Die Zufallsstreuung fällt weg (Teil C). Die Zäune und Beete von Hand werden durch die Listen oben ersetzt.

## Tests

- **`ValeriaLayoutTests.Structures_DoNotOverlap` ändert sich.** Der Kreis-Test (Abstand > 0,8 · Summe der halben Diagonalen) schlägt bei angebauten Häusern fehl: `store`/`house_well` (8,0 statt 9,4 m) und `townhouse_e1`/`e2` (8,0 statt 9,1 m). Er wird durch einen Rechteck-Test (gedrehte Grundrisse, mindestens 0,5 m Fuge) ersetzt. Begründung: Dichte Reihen sind jetzt gewollt.
- **Neu in `ValeriaLayoutTests`:** (a) kein Gebäude auf einem Weg (Rechteck gegen Weg-Breite), als Regressionstest für `store` und `guard_post`; (b) die Tür jedes Straßenhauses liegt 1,5–5,5 m von der nächsten Wegkante, mit einer Ausnahmeliste für Hof- und Platzgebäude; (c) Hauptwege mindestens 4,5 m breit.
- **`ValeriaSceneTests.Valeria_ExitsAreInTheirTimeWindows`:** Die Fenster bleiben voraussichtlich gleich. Schätzung auf einem 0,5-m-Raster mit Gebäuden, Mauern und Blockern (vorher → nachher): North Road 106 → 113 m (26,5 → 28,2 s, Fenster 25–60), Creek Ford 54 → 55 m (13,4 → 13,7 s, Fenster 12–60), Radio Mast 86 → 85 m (21,4 → 21,3 s, Fenster 20–60). Nach dem NavMesh-Bake neu messen. Ford und Mast liegen wie heute knapp über ihrem Minimum. Wenn eine Mauer oder ein Prop den Weg verkürzt, sinkt nur das Minimum, und das wird dann begründet angepasst.
- **`ValeriaLayoutTests` sonst grün** (im Entwurfs-Skript geprüft): alles mehr als 1 m innerhalb des Rands, nichts in Blockern oder geschlossenen Gebäuden, Trupps mehr als 25 m vom Start (dafür ist `camp_pond` verschoben), Kisten mehr als 1,8 m auseinander, Props nicht in Gebäuden, mehr als 1,5 m von Kisten und mehr als 3 m von Ausgängen.
- **`MapDensityTests`:** grün. 82 Kisten (≥ 65), 67 feste (≥ 50), 26 Gebäude (≥ 20), jedes begehbare Gebäude hat eine feste Kiste, keine Bodenfläche liegt unter einem begehbaren Gebäude, die Varianten sind vollständig.
- **`RaidClockTests`:** unverändert. `Nearest` findet jeden Trupp weiter, die Posten liegen mindestens 10 m auseinander.
- **`QuestTests`:** grün mit den neuen Koordinaten in `quests.places.json`.
- **Danach:** Build Valeria, NavMesh-Bake, `ValeriaNavCheck` (im Raster-Modell sind alle Trupps, Wegpunkte, Kisten draußen und Türen vom Start erreichbar), Minimap-Bake, Draw Calls an den Messpunkten.

## Risiken

- **Draw Calls:** 5 Gebäude mehr, Mauern und Zäune. Der Platz und die Dorfstraße Nord sind die neuen Hotspots. Dort zuerst messen. Notfalls fällt `house_crossing` oder `smithy` weg (dann sind es 24 Gebäude, der Test braucht ≥ 20).
- **Verdeckung:** Die Kapelle steht westlich vom Platz, der Laden mit Wohnung nordwestlich der Straße. Beide verdecken den Spieler zeitweise und brauchen den `OcclusionFader`.
- **Engstellen:** Die Häuserzeile Laden–Stadthaus–Bungalow (x -29,5..-2) ist von Süden nach Norden geschlossen. Man kommt über die Dorfstraße oder die Obergasse herum, eine Sackgasse entsteht nicht.
- **Neue Hausmodelle:** Der Entwurf setzt die Maße aus Teil A voraus. Weichen sie ab, verschieben sich Fugen und Kisten. Das Prüfskript lässt sich dann einfach neu laufen.
