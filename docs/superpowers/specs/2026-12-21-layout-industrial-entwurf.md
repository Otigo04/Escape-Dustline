# Layout-Entwurf Industrial (Tungelheim Industrial Zone)

Stand: 21.12.2026. Gestaltung, Mechanik und Zahlen: `2026-12-21-industrial-map-design.md`. Umsetzung: `../plans/2026-12-21-industrial-map.md`. Dieses Dokument **ersetzt** das Raster in `../plans/2026-12-20-industrial-greybox.md` (dort nie gebaut). Die Größe von 220 × 220 m und die acht Zonen aus `2026-12-20-industrial-zone-design.md` bleiben.

**Verbindlich.** Alle Zahlen sind Meter in Weltkoordinaten: x nach Osten, z nach Norden, Mitte (0, 0), Rand ±110 (Innenseite der Werksmauer ±108,5). Rechtecke stehen als `xMin..xMax × zMin..zMax`. Ebene 0 liegt auf y = 0, Ebene 1 auf y = 4, Ebene 2 auf y = 8. Yaw: N 0, O 90, S 180, W 270.

## 1. Idee
Man kommt im Südwesten durch das Personaltor und arbeitet sich durch die Produktionskette: Lager und Gleise im Süden, Hallen in der Mitte, Kraftwerk und Raffinerie im Westen, Schmelze im Nordosten. Je weiter nach Norden und Osten, desto heißer, lauter und wertvoller. Sechs Straßen bilden ein Raster. Zwischen ihnen liegt fast überall eine Halle, durch die man hindurchgehen kann; jede große Halle hat Tore an mindestens drei Seiten und ist damit Weg und Kampfplatz zugleich. Offene Flächen sind Höfe mit Zweck, keine Wiesen.

```
 N  Schrottplatz (Compactor) | Kohle und Silos |  Schmelze (Foreman)  | Meisterturm
    -- Hüttenstraße --------------------------------------------------- Schlackenmauer
    Kraftwerk (Dynamo)       |  Raffinerie     |  Walzwerk            | Erzbunker
    ------------------------- Hallenstraße --------------------------- Gleis 1
    Verwaltung, Feuerwehr    |  Montagehalle   |  Maschinen, Labor    | Lokschuppen
    -- Südstraße ------------------------------------------------------------------
 S  Werktor, Waschkaue START |  Lagerhalle 1   |  Containerplatz      | Gleise
```

## 2. Prüfung
Geprüft am 21.12.2026 mit einem Python-Skript außerhalb des Repos (Raster 0,25 m, Figurenradius 0,5 m, drei Ebenen, Treppen als Verbindungen). Geprüft wurden **diese Tabellen**, nicht eine Unity-Szene. Drehwinkel der Streuteile (höchstens ±7° neben 0/90) und Galeriestützen sind im Raster nicht enthalten.

| Prüfung | Ergebnis |
|---|---|
| Überschneidungen Gebäude, Blocker, Tanks, Treppen, Einbauten, Straßen, Gleis 1 | 0 |
| Einbauten außerhalb der Bodenplatte oder in der Wand | 0 |
| Erreichbar ab Start, Ebene 0 / 1 / 2 | 100 % / 100 % / 99,98 % der begehbaren Fläche (Rest: einzelne Rasterzellen) |
| Freie Breite der sechs Straßen in der Mitte | mindestens 5,6 m (Fahrbahn 8 m) |
| Hauptgassen (Abschnitt 5) | 35 von 35 frei; 29 mit 4,5 m, vier kurze Zugänge mit 4 m, Kühlturm A 3,5 m, Meisterturm 3 m |
| Straßen und Gassen hängen zusammen | ja, ein Netz |
| Kisten, Geschichten, Trupps, Wegpunkte, Ausgänge, Questorte | alle erreichbar |
| Grundfläche Gebäude / alles Feste | 30,7 % / 38 % der Karte (Suburbs 19,7 % Gebäude) |
| Abstand einer begehbaren Zelle zum nächsten Teil, Ebene 0 | 95 % unter 5,2 m, größter Wert 9,2 m (Straßenkreuzung) |
| Trupps unter 15 m Abstand auf derselben Ebene | keine |

Zwei Truppenpaare stehen übereinander (Verwaltung EG und 2. OG, Turbinenhalle und Leitwarte). Das ist gewollt, die Ebenen sehen und hören einander nicht direkt (siehe Design, Abschnitt 4).

## 3. Straßen und Gleise
Fahrbahn 8 m Betonplatten mit Fugen, Ölspuren und Fahrspuren. Kein Gehweg, dafür eine 0,4 m breite Rinne an beiden Seiten.

| Id | Name | Verlauf | Enden |
|---|---|---|---|
| A | Werksallee | x = −62, z −110 bis 62 | Süd: Haupttor in der Werksmauer (Ausgang Werktor), Nord: mündet in S3 |
| B | Mittelweg | x = 10, z −58 bis 62 | Süd: mündet in S1, Nord: mündet in S3 |
| C | Kranstraße | x = 74, z −58 bis 62 | Süd: mündet in S1, Nord: mündet in S3 |
| S1 | Südstraße | z = −58, x −110 bis 110 | West: Westtor, von außen zugeschüttet; Ost: Osttor hinter dem Bahnübergang, verkeilter Sattelzug im Tor |
| S2 | Hallenstraße | z = 0, x −62 bis 110 | West: mündet in A; Ost: Tor zur Schlackenbahn, zugeschweißt, Bahnübergang davor |
| S3 | Hüttenstraße | z = 62, x −66 bis 78 | West: Ecke mit A, weiter als Schottergasse; Ost: Ecke mit C, Schlackenmauer dahinter |

Die sichtbare Straße geht hinter jedem Tor noch 12 m als nicht begehbare Kulisse weiter, dann Nebelwand aus dunklen Hallensilhouetten. Kein Weg endet im Nichts.

| Gleis | x | z | Verlauf |
|---|---|---|---|
| G1 | 98 | −110 bis 54 | kommt aus dem Gleistunnel (Südmauer), quert S1 und S2, endet im Erzbunker am Prellbock; Strecke des Güterzugs |
| G2 | 92 | −110 bis −13 | aus dem Tunnel, endet im Lokschuppen am Prellbock |
| G3 | 86 | −110 bis −13 | aus dem Tunnel, endet im Lokschuppen unter der Lok |

## 4. Gebäude
Tür: Seite, Mitte auf der Achse dieser Wand, lichte Breite. Tore ab 4 m sind offen oder halb hochgezogen (Unterkante mindestens 3 m), Türen haben kein Blatt. Außenwand 0,4 m, Geschosshöhe 4 m, Attika 1,1 m. Traufe: einstöckig 5,5 m; zweistöckig 8 m; dreistöckig 12 m.

| Id | Name | Zone | Grundriss | Ebenen | Türen |
|---|---|---|---|---|---|
| gatehouse | Pförtnerhaus | Gate | −76..−67 × −107..−99 | 1 | O −103 (2 m); N −73 (2 m) |
| washhouse | Waschkaue | Gate | −104..−82 × −82..−70 | 1 | S −93 (3 m); O −76 (2,5 m); N −101 (2 m) |
| wh_a | Lagerhalle 1 | Warehouses | −54..−4 × −102..−70 | 2 | S −40 (5 m); S −18 (5 m); W −88 (5 m); O −92 (5 m); N −46 (3 m); N −14 (5 m) |
| wh_office | Lagerbüro | Warehouses | −1,5..5,5 × −80..−70 | 1 | W −75 (2 m); S 2 (2 m) |
| cold_store | Kühlhaus | RailYard | 16..38 × −80..−64 | 1 | S 22 (3 m); N 32 (3 m); O −72 (3 m) |
| truck_shop | Lkw-Werkstatt | RailYard | 56..78 × −80..−64 | 1 | W −72 (5 m); S 70 (5 m); N 64 (3 m) |
| signal_box | Stellwerk | RailYard | 101..108 × −80..−64 | 2 | W −66,5 (2 m); S 103 (2 m) |
| admin | Verwaltung | Gate | −104..−72 × −50..−34 | 3 | S −88 (4 m); O −42 (2,5 m); N −98 (2,5 m) |
| canteen | Kantine | Gate | −105,5..−85,5 × −26..−12 | 1 | O −19 (3 m); N −95,5 (3 m); S −102,5 (2 m) |
| fire_station | Werkfeuerwehr | Gate | −80..−68 × −28..−14 | 1 | O −21 (5 m); N −78 (2 m) |
| assembly | Montagehalle | Factory | −55..3 × −50..−8 | 2 | S −40 (6 m); S −8 (5 m); N −26 (6 m); W −30 (5 m); O −20 (5 m) |
| machine_hall | Maschinenhalle | Factory | 18..66 × −50..−28 | 1 | W −39 (5 m); S 42 (5 m); O −33 (5 m); N 30 (4 m); N 56 (4 m) |
| social_block | Sozialgebäude | Factory | 18..42 × −22..−8 | 2 | N 30 (3 m); W −15 (2,5 m); S 38 (2,5 m) |
| lab | Prüflabor | Factory | 48..66 × −22..−8 | 1 | W −14 (2,5 m); S 60 (2,5 m); O −12 (2,5 m) |
| turbine_hall | Turbinenhalle | PowerPlant | −104..−68 × 12..38 | 3 | S −86 (5 m); O 18 (4 m); N −74 (4 m); W 34 (2,5 m) |
| switchgear | Schalthaus | PowerPlant | −104..−88 × −2..7 | 1 | O 2,5 (3 m); N −98 (2 m) |
| pump_house | Pumpenhaus | Refinery | −13..3 × 8..22 | 1 | O 15 (3 m); W 18 (3 m); S −5 (3 m) |
| rolling_mill | Walzwerk | Factory | 17..67 × 8..44 | 2 | W 18 (6 m); S 42 (6 m); O 30 (6 m); N 28 (4 m); N 56 (6 m) |
| engine_shed | Lokschuppen | RailYard | 82..96 × −36..−10 | 1 | S 86 (4 m); S 92 (4 m); W −20 (3 m); N 89 (3 m) |
| sand_house | Besandungsanlage | RailYard | 80..92 × 8..22 | 1 | W 15 (3 m); S 88 (3 m) |
| ore_bunker | Erzbunker | Foundry | 89..107 × 30..58 | 1 | S 98 (5 m); W 36 (4 m); W 52 (3 m) |
| press_shed | Pressenhaus | Scrapyard | −104..−82 × 88..102 | 1 | S −93 (5 m); O 95 (3 m) |
| scrap_office | Schrottplatzbüro | Scrapyard | −34..−22 × 96..104 | 1 | S −28 (2 m); W 101 (2 m) |
| foundry_hall | Schmelze | Foundry | 22..82 × 70..104 | 2 | S 34 (6 m); S 66 (6 m); W 84 (6 m); O 78 (4 m) |
| foreman_tower | Meisterturm | Foundry | 86..106 × 84..104 | 3 | S 96 (3 m); W 100 (3 m) |

Kühlturm A (`cooling_tower_a`, Zone PowerPlant): Kreis um (−98, 49), Radius 8, Wand 0,6 m, 9 m hoch abgebrochen, Eingang Ost 3,5 m, begehbar.

### 4.1 Bodenplatten und Treppen
Treppen sind Rampen mit aufgesetzten Stufen: Lauf 7 m, Höhe 4 m (29,7°). Über dem ganzen Lauf ist die obere Platte offen, der Raum darunter ist zu. „Richtung“ zeigt bergauf. Offene Plattenkanten bekommen überall ein festes Geländer (1,1 m, unterer Teil Blech), an der Mündung der Treppe eine Lücke.

| Gebäude | Platten | Treppen |
|---|---|---|
| wh_a | E1: −54..−4 × −78..−70 und −12..−4 × −102..−78 | E0→1: −51,8..−44,8 × −76..−73,6, O; E0→1: −11,4..−9 × −88..−81, N |
| signal_box | E1: 101..108 × −80..−64 | E0→1: 105..107,4 × −77..−70, N |
| admin | E1: −104..−72 × −50..−34; E2: −104..−72 × −50..−34 | E0→1: −85..−78 × −37..−34,6, O; E1→2: −95..−88 × −37..−34,6, W |
| assembly | E1: −55..3 × −16..−8 und −5..3 × −50..−16 und −55..−47 × −50..−16 | E0→1: −44..−37 × −14,6..−12,2, W; E0→1: −4,4..−2 × −40..−33, N; E0→1: −54,4..−52 × −43..−36, N |
| social_block | E1: 18..42 × −22..−8 | E0→1: 20..27 × −10,8..−8,4, W |
| turbine_hall | E1: −104..−68 × 30..38 und −76..−68 × 12..30; E2: −104..−68 × 30..38 | E0→1: −101,6..−94,6 × 30,6..33, O; E0→1: −75,4..−73 × 14..21, N; E1→2: −88..−81 × 35..37,4, W |
| rolling_mill | E1: 17..67 × 36..44 und 59..67 × 8..36 | E0→1: 38..45 × 37,4..39,8, W; E0→1: 59,6..62 × 12..19, N |
| foundry_hall | E1: 22..82 × 96..104 und 74..82 × 70..96 | E0→1: 34..41 × 96,6..99, O; E0→1: 74,6..77 × 84..91, N |
| foreman_tower | E1: 86..106 × 84..104; E2: 86..106 × 84..104 | E0→1: 103..105,4 × 87..94, N; E1→2: 88..95 × 101..103,4, O |
| catwalk (Rohrbrücke, im Freien) | E1: −40,6..−37,4 × 12..56 und −37,4..−8 × 38..41 | E0→1: −40,2..−37,8 × 5..12, N; E0→1: −8..−1 × 38,3..40,7, W |

Außer in Verwaltung, Sozialgebäude, Stellwerk und Meisterturm (ganze Platte) ist Ebene 1 eine Galerie um einen Luftraum. Galerien liegen an Nord-, Ost- und Westwand; die Südseite bleibt immer frei, damit die Kamera (steht im Südwesten) in die Halle sieht.

### 4.2 Feste Einbauten
Rechtecke sind Kollisionsflächen. Alles hier ist Deckung (ab 1,1 m hoch), Bänke und Tische sind niedrig.

- **gatehouse** E0: `Desk_Guard` −74,5..−72,5 × −104..−103
- **washhouse** E0: `Locker_Row` −100,6..−99,4 × −76,5..−71,5, −96,1..−94,9 × −76,5..−71,5; `Bench_Long` −91..−87 × −74,3..−73,7, −91..−87 × −78,8..−78,2; `Shower_Wall` −87..−84 × −76,5..−76,2
- **wh_a** E0: `Rack_High` −51..−43 × −83,7..−82,3, −51..−43 × −88,7..−87,3, −51..−43 × −93,7..−92,3, −40..−32 × −83,7..−82,3, −40..−32 × −88,7..−87,3, −40..−32 × −93,7..−92,3, −29..−21 × −83,7..−82,3, −29..−21 × −88,7..−87,3, −29..−21 × −93,7..−92,3; `Loading_Bay_Office` −30..−22 × −76..−71 — E1: `Rack_Low` −40..−34 × −74,6..−73,4, −31..−25 × −74,6..−73,4, −22..−16 × −74,6..−73,4; `Crate_Stack` −8,5..−5,5 × −100..−97
- **wh_office** E0: `Desk_Office` 1,5..4 × −73,5..−72,3
- **cold_store** E0: `Rack_Cold` 19,75..23,25 × −71,15..−69,85, 19,75..23,25 × −75,65..−74,35, 25,75..29,25 × −71,15..−69,85, 25,75..29,25 × −75,65..−74,35, 31,75..35,25 × −71,15..−69,85, 31,75..35,25 × −75,65..−74,35
- **truck_shop** E0: `Truck_Lifted` 62..71 × −75..−72; `Workbench_Long` 72..77 × −65,8..−64,8; `Tire_Rack` 76..77,4 × −78..−73
- **signal_box** E0: `Relay_Cabinet` 101,6..102,6 × −78..−74 — E1: `Lever_Frame` 101,8..102,8 × −76..−70
- **admin** E0: `Wall_In` −94..−93,8 × −49,6..−44,6, −82..−81,8 × −49,6..−44,6; `Reception` −91..−86 × −44..−42,8; `Desk_Office` −101..−98,6 × −47..−45,8, −78..−75,6 × −47..−45,8 — E1: `Wall_In` −94..−93,8 × −49,6..−44, −82..−81,8 × −49,6..−44; `Desk_Office` −100,2..−97,8 × −47,6..−46,4, −89,2..−86,8 × −47,6..−46,4, −78,2..−75,8 × −47,6..−46,4 — E2: `Meeting_Table` −92..−84 × −46..−43,6; `Wall_In` −79..−78,8 × −49,6..−42; `File_Shelves` −103,4..−102,6 × −48..−42
- **canteen** E0: `Canteen_Table` −101,8..−99,2 × −23..−22, −101,8..−99,2 × −19..−18, −96,8..−94,2 × −23..−22, −96,8..−94,2 × −19..−18, −91,8..−89,2 × −23..−22, −91,8..−89,2 × −19..−18; `Serving_Counter` −99,5..−89,5 × −14,6..−13,6
- **fire_station** E0: `Fire_Truck` −78,5..−71 × −23,5..−20,7; `Hose_Rack` −79,4..−78,4 × −19..−15
- **assembly** E0: `Conveyor_Long` −38..−14 × −41,8..−40,2, −38..−14 × −31,8..−30,2; `Press_Big` −46..−42 × −26..−22, −46..−42 × −39,5..−35,5; `Robot_Arm` −32..−30 × −37..−35, −21..−19 × −37..−35; `Car_Body` −36,2..−31,8 × −24..−22, −27,2..−22,8 × −24..−22, −18,2..−13,8 × −24..−22; `Cable_Drum_Big` −49,6..−47,6 × −21..−19; `Break_Room` −18..−10 × −13,5..−8,4 — E1: `Office_Box` −20..−13 × −13,5..−8,4; `Crate_Stack` −50..−48 × −48..−45; `Locker_Row` 1..2,4 × −46..−41; `Parts_Shelf` −32..−25 × −9,8..−8,6
- **machine_hall** E0: `Lathe` 23..27 × −35,4..−33,6, 32..36 × −35,4..−33,6, 48..52 × −35,4..−33,6, 57..61 × −35,4..−33,6; `Mill_Machine` 23,7..26,3 × −44,9..−42,3, 32,7..35,3 × −44,9..−42,3, 48,7..51,3 × −44,9..−42,3, 57,7..60,3 × −44,9..−42,3; `Conveyor_Long` 27..39 × −40,3..−38,7, 46..58 × −40,3..−38,7
- **social_block** E0: `Locker_Row` 22,9..24,1 × −21..−16, 27,9..29,1 × −21..−16; `Wall_In` 33..33,2 × −21,6..−15; `Bench_Long` 36..40 × −13..−12,4 — E1: `Wall_In` 30..30,2 × −21,6..−15; `Canteen_Table` 34..36,6 × −18..−17; `Sofa` 38,6..40 × −20..−17; `Bunk_Bed` 20..22 × −21..−20, 24,5..26,5 × −21..−20
- **lab** E0: `Lab_Bench` 52..56 × −13,6..−12,4, 52..56 × −17,6..−16,4, 59..63 × −13,6..−12,4, 59..63 × −17,6..−16,4
- **turbine_hall** E0: `Turbine` −99..−90 × 16..20, −99..−90 × 23..27; `Generator` −84..−79 × 23..27; `Pump_Block` −91..−87 × 33,5..36 — E1: `Switch_Panel_Row` −90..−82 × 30,6..31,4 — E2: `Control_Desk` −90..−82 × 32,5..33,8; `Server_Rack_Row` −103,4..−102,4 × 31..36
- **switchgear** E0: `Switch_Panel_Row` −100,75..−97,25 × 1..2, −94,75..−91,25 × 1..2
- **pump_house** E0: `Pump_Block` −10,5..−7,5 × 11..13, −10,5..−7,5 × 17,5..19,5, −3..0 × 11..13, −3..0 × 17,5..19,5
- **rolling_mill** E0: `Roller_Line` 24..54 × 24..27; `Roll_Stand` 29..33 × 21,5..23,8, 29..33 × 27,2..29,5, 41..45 × 21,5..23,8, 41..45 × 27,2..29,5; `Reheat_Furnace` 24..34 × 31..35,5; `Coil_Row` 45..54,5 × 33..35,5, 24..34 × 14..16,4; `Slab_Stack` 48..54 × 13..16 — E1: `Office_Box` 20..27 × 38..43,4; `Crane_Cab` 63..66 × 24..27; `Parts_Shelf` 49..57 × 42,2..43,4
- **engine_shed** E0: `Locomotive` 84,4..87,6 × −24..−13; `Rail_Buffer` 90,8..93,2 × −13..−12; `Workbench_Long` 94..95,4 × −30..−25
- **sand_house** E0: `Sand_Bin` 81..86 × 18..21,4; `Parts_Shelf` 90,4..91,6 × 11..17
- **ore_bunker** E0: `Rail_Buffer` 96,8..99,2 × 54..55; `Ore_Hopper` 101,5..106 × 33..39, 101,5..106 × 45..51; `Ore_Pile_S` 90,8..94,1 × 42..46
- **press_shed** E0: `Car_Press` −97..−90 × 94,5..100; `Tool_Rack` −103,4..−102,4 × 90..96
- **scrap_office** E0: `Desk_Office` −27..−24,6 × 101..102,2
- **foundry_hall** E0: `Blast_Furnace` 48..57 × 87..95,5; `Ladle_Big` 40..44 × 84..88, 62..66 × 84..88; `Casting_Line` 28..44 × 76..78,4, 52..68 × 76..78,4; `Mold_Stack` 24..28 × 89..93; `Slag_Channel` 50,5..52,5 × 81..87; `Pillar_Big` 33..34,4 × 86..87,4, 70..71,4 × 86..87,4 — E1: `Office_Box` 24..31 × 98..103,4; `Switch_Panel_Row` 58..68 × 102,4..103,2; `Crate_Stack` 79..81 × 72..75
- **foreman_tower** E0: `Vault_Wall` 86,4..93 × 90..90,4, 92,6..93 × 85..87; `Desk_Office` 97..99,4 × 96..97,2 — E1: `Bunk_Bed` 87..89 × 86..87, 91..93 × 86..87; `Canteen_Table` 96..98,6 × 90..91 — E2: `Foreman_Desk` 95..99 × 93..94,6; `Trophy_Shelf` 86,6..87,4 × 87..94

## 5. Hauptgassen
Breite ist die geprüfte freie Breite. In diesen Streifen steht nichts Festes, auch keine Streuteile und keine Kisten.

| Gasse | Breite | Verlauf (x, z) |
|---|---|---|
| Startweg | 4,5 | (−100; −100) → (−100; −90) → (−62; −90) |
| Ladegasse Süd | 4,5 | (−62; −105,25) → (8; −105,25) → (8; −62) |
| Lagerhalle durch | 4,5 | (−17,8; −105) → (−17,8; −80) → (−14; −79) → (−14; −62) |
| Containergasse Nord | 4,5 | (10; −82,4) → (81,2; −82,4) → (81,2; −58) |
| Containergasse Mitte | 4,5 | (10; −99,5) → (81,2; −99,5) → (81,2; −106,2) → (95; −106,2) → (97,8; −100) → (97,8; −58) |
| Werkstattgasse | 4,5 | (52,3; −82,4) → (52,3; −58) |
| Verwaltung | 4 | (−88; −58) → (−88; −47) |
| Parkhof | 4,5 | (−62; −31) → (−82,75; −31) → (−82,75; −11,5) → (−62; −11,5) |
| Kraftwerk Süd | 4,5 | (−82,75; −11,5) → (−82,75; −9,3) → (−85,75; −6,3) → (−85,75; 10) → (−86; 20) |
| Turbinenhalle Ost | 4 | (−62; 18) → (−70,5; 18) |
| Kühlturmgasse | 4,5 | (−62; 40,25) → (−86,75; 40,25) → (−86,75; 75,75) → (−78,4; 75,75) → (−78,4; 85) → (−93; 85) → (−93; 91) |
| Kühlturm A | 3,5 | (−86,75; 49) → (−98; 49) |
| Schrottgasse West | 4,5 | (−69; 62) → (−69; 78) → (−54; 78) → (−54; 86) |
| Schrottgasse Nord | 4,5 | (−78,4; 85) → (−69; 85) → (−69; 78) |
| Schrotttor | 4,5 | (−48; 62) → (−48; 80,5) → (−36; 77,3) → (−14,5; 77,3) → (−14,5; 62) |
| Kohlenplatz | 4,5 | (−14,5; 77,3) → (−14,5; 86,5) → (−6; 86,5) |
| Schmelze West | 4,5 | (10; 62) → (10; 72) → (15,8; 80) → (15,8; 84) → (26; 84) |
| Montage durch | 4,5 | (−40; −58) → (−40; −46) → (−8; −46) → (−8; −20) → (10; −20) |
| Montage Nord | 4,5 | (−26; 0) → (−26; −19) |
| Maschinenhalle | 4,5 | (42; −58) → (42; −47,4) |
| Werkgasse | 4,5 | (10; −25) → (74; −25) |
| Laborgasse | 4,5 | (45; −25) → (45; 0) |
| Raffinerie Nord-Süd | 4,5 | (−22,4; 0) → (−22,4; 62) |
| Raffinerie Ost | 4,5 | (−22,4; 25,5) → (10; 25,5) |
| Walzwerk durch | 4,5 | (10; 18) → (20; 18,9) → (57; 18,9) → (57; 30) → (74; 30) |
| Walzwerk Süd | 4,5 | (42; 0) → (42; 18,9) |
| Brammenlager | 4,5 | (57; 30) → (57; 38) → (56; 46,4) → (74; 46,4) |
| Brammenlager West | 4,5 | (56; 46,4) → (51; 47) → (51; 62) |
| Schmelze Süd | 4,5 | (34; 62) → (34; 73,1) → (47,6; 73,1) → (47,6; 80) |
| Schmelze Südost | 4,5 | (66; 62) → (66; 73,1) → (79,3; 73,1) → (79,3; 78) |
| Schlackenhof | 4 | (79,5; 78) → (92; 76,6) → (104; 76,6) |
| Meisterturm | 3 | (96; 76,6) → (96; 86) |
| Gleisweg | 4,5 | (98; −58) → (98; 36) |
| Erzbunker | 4 | (74; 36) → (91; 36) |
| Bunkerhof | 4,5 | (83,5; 36) → (83,5; 62) → (74; 62) |

## 6. Blocker im Freien

| Zone | Teil | Rechtecke |
|---|---|---|
| RailYard | `Container_Stack` | 19,9..32,1 × −107..−102; 37,9..50,1 × −107..−102; 55,9..68,1 × −107..−102; 16,9..29,1 × −97..−92; 34,9..47,1 × −97..−92; 59,9..72,1 × −97..−92; 23,9..36,1 × −87,25..−84,75; 42,4..54,6 × −87,25..−84,75; 60,9..73,1 × −87,25..−84,75; 45,75..48,25 × −79,1..−66,9 |
| RailYard | `Crane_Leg` | 52..53,6 × −105,3..−103,7; 52..53,6 × −95,3..−93,7; 76..77,6 × −105,3..−103,7; 76..77,6 × −95,3..−93,7 |
| RailYard | `Wagon_Box` | 84,5..87,5 × −104..−92; 90,5..93,5 × −98..−86 |
| RailYard | `Wagon_Ore` | 84,5..87,5 × −88..−76; 90,5..93,5 × −52..−40 |
| RailYard | `Wagon_Tank` | 90,5..93,5 × −80..−68 |
| RailYard | `Platform` | 102..108 × −48..−14 |
| PowerPlant | `Transformer` | −83..−79 × −3..1; −75,5..−71,5 × −3..1; −79,2..−75,2 × 4,4..8,4 |
| Warehouses | `Truck_Parked` | −38..−28 × −67,6..−64,8; −24..−17 × −67,6..−64,8 |
| Refinery | `Column_Block` | −18..−6 × 29..35 |
| Refinery | `Heat_Exchanger` | −20..−16,4 × 9..14 |
| Factory | `Slab_Stack` | 20..28 × 48..52; 59..66 × 49..54 |
| Factory | `Coil_Row` | 33..45 × 48..51; 33..45 × 54..57 |
| Scrapyard | `Car_Wall` | −76..−72 × 68..82; −76..−72 × 88..104; −66..−44 × 103,5..107; −42..−38,5 × 84..100; −42..−38,5 × 69..74,8; −66..−54 × 67..70,5; −104..−92 × 70..73,5; −100..−84 × 79..82; −32..−20 × 70..73,5; −34..−18 × 81..84 |
| Scrapyard | `Magnet_Crane` | −62..−58 × 84..88 |
| Foundry | `Slag_Wall` | 83..109 × 66..67; 82..83 × 66..70 |
| Foundry | `Slag_Pot` | 88..91 × 71..74; 86..89 × 79..82 |
| Gate | `Monument_Clock` | −77..−75 × −7,5..−5,5 |
| Gate | `Bus_Shelter` | −90..−85 × −107..−104,6 |
| Gate | `Bike_Shed` | −107..−105 × −92..−85 |
| Gate | `Weighbridge_Hut` | −57,5..−55 × −98..−94 |

| Zone | Rundes Teil | x | z | Radius |
|---|---|---|---|---|
| Refinery | `Tank_Big` | −48 | 13 | 6 |
| Refinery | `Tank_Big` | −48 | 30 | 6 |
| Refinery | `Tank_Big` | −48 | 48 | 6 |
| Refinery | `Tank_Mid` | −30 | 13 | 5 |
| Refinery | `Tank_Mid` | −30 | 28 | 5 |
| Refinery | `Tank_Mid` | −30 | 50 | 5 |
| PowerPlant | `Cooling_Tower_B` | −76 | 50 | 7,5 |
| Scrapyard | `Coal_Pile` | −6 | 76 | 5,5 |
| Scrapyard | `Coal_Pile` | 4 | 90 | 6,5 |
| Scrapyard | `Silo` | 14 | 100 | 3,5 |
| Scrapyard | `Silo` | 6 | 102 | 3,5 |
| Scrapyard | `Slag_Heap` | −8 | 97 | 5 |
| Refinery | `Column` | −18 | 46 | 1,8 |
| Refinery | `Column` | −13 | 51 | 1,8 |
| Refinery | `Column` | −8 | 46 | 1,8 |
| Refinery | `Flare_Stack` | 0 | 52 | 1,5 |

`Container_Stack` ist ein bis zwei Container hoch, höchstens 5,2 m. `Car_Wall` besteht aus zwei bis drei Lagen Autos, höchstens 3,6 m. Die Tanks der Raffinerie sind 7 m (`Tank_Big`) und 5,5 m (`Tank_Mid`) hoch, Kühlturm B 9 m, Silos 9 m, Kolonnen 9 m, die Fackel 11 m.

## 7. Bodenflächen (Patches)
| Zone | Fläche | Belag |
|---|---|---|
| Gate | −108,5..−66 × −108,5..−62 | Betonplatten, Moos in den Fugen, Parkbuchten verblasst |
| Gate | −108,5..−66 × −54..−8 | Pflaster vor Verwaltung und Kantine, Asphalt im Parkhof |
| PowerPlant | −108,5..−66 × −8..62 | grober Schotter, Kabelkanäle mit Blechdeckeln, um die Trafos nasser Beton |
| Warehouses | −58..6 × −108,5..−62 | Asphalt mit Fahrspuren und gelben Rampenmarken |
| RailYard | 14..82 × −108,5..−62 | Beton, Stellplatznummern, Rostfahnen unter den Containern |
| RailYard | 82..108,5 × −108,5..28 | Gleisschotter, Trampelpfad auf G1 |
| Factory | −58..6 und 14..70 × −54..−4 | Beton, Leitungsgräben mit Gitterrost |
| Refinery | −58..6 × 4..58 | ölgetränkter Beton, Auffangwannen um die Tanks (6 cm Rand, nur Optik) |
| Factory | 14..70 × 4..58 | Zunder und Walzstaub, Bodenplatten aus Stahl am Nordtor |
| Scrapyard | −108,5..20 × 62..108,5 | gestampfte Erde mit Glassplittern; Kohlestaub ab x > −16 |
| Foundry | 20..108,5 × 62..108,5 | Schlackesand, dunkle Gussplatten |

In den Hallen: Estrich mit gelben Wegmarken entlang der Hauptgassen; Fliesen in Waschkaue, Kantine und Sozialgebäude; Gitterrost auf Galerien und Rohrbrücke (geschlossene Fläche mit aufgemaltem Raster, keine Transparenz).

## 8. Start und Ausgänge
PlayerStart **(−100, 0, −100)**, Blick Nordost. Das Personaltor hinter ihm ist zugefallen.

| Id | Name im Spiel | x | z | Regel | Weg ab Start (Luftlinie) |
|---|---|---|---|---|---|
| gate_barrier | Main Gate | −62 | −104 | OpensAfter 300 s | 38 m |
| rail_end | Rail Tunnel | 95 | −105 | Always | 195 m |
| cooling_tunnel | Cooling Tunnel | −98 | 49 | CallIn (laut) | 149 m |
| furnace_vent | Furnace Vent | 104 | 77 | Always, versteckt | 270 m |

`rail_end` liegt neben der Zugstrecke, nicht darauf. `furnace_vent` erreicht man nur durch das Osttor der Schmelze; die Schlackenmauer sperrt den Weg von der Hüttenstraße. Er steht nicht auf der Startkarte, bis man ihn einmal betreten hat.

## 9. Kisten
94 Stück. „E“ ist die Ebene. Eine Kiste mit Variante gibt es nur in Raids, die diese Variante würfeln. Stufe: Gate 1; Warehouses, RailYard, Refinery, Factory, Scrapyard 2; PowerPlant, Foundry 3; auf Ebene 1 und 2 eine Stufe mehr, höchstens 3.

| Kiste | Zone | x | z | E | Variante | Wo |
|---|---|---|---|---|---|---|
| Suitcase | Gate | −103,25 | −107,75 | 0 |  | neben der Bushaltestelle, Anfängerfund |
| Toolbox | Gate | −74,25 | −100,5 | 0 |  | Pförtnerhaus |
| Footlocker | Gate | −103 | −71,75 | 0 |  | Waschkaue, zwischen den Spinden |
| DuffelBag | Gate | −83,25 | −78,25 | 0 |  | Waschkaue, Dusche |
| Footlocker | Gate | −103 | −36,25 | 0 |  | Verwaltung, Poststelle |
| Suitcase | Gate | −74,25 | −49 | 0 |  | Verwaltung, Empfang |
| SupplyCrate | Gate | −73,25 | −36,25 | 1 |  | Verwaltung 1. OG |
| MedicalBox | Gate | −103 | −49 | 1 |  | Verwaltung 1. OG, Sanitätsraum |
| WeaponCase | Gate | −103 | −35,25 | 2 |  | Verwaltung 2. OG, Direktion |
| Footlocker | Gate | −75,25 | −48,75 | 2 |  | Verwaltung 2. OG |
| SupplyCrate | Gate | −87,75 | −13,25 | 0 |  | Kantine, Küche |
| MedicalBox | Gate | −69,75 | −26,75 | 0 |  | Werkfeuerwehr |
| Toolbox | Gate | −77 | −15,25 | 0 |  | Werkfeuerwehr, Schlauchregal |
| SupplyCrate | Warehouses | −52,75 | −101 | 0 |  | Lagerhalle, Südwestecke |
| SupplyCrate | Warehouses | −31,5 | −88,25 | 0 |  | Lagerhalle, Regalgang |
| AmmoCan | Warehouses | −21,25 | −72,25 | 0 |  | Lagerhalle, Meisterbude |
| ScrapPile | Warehouses | −5,5 | −79,25 | 0 |  | Lagerhalle, unter der Galerie |
| WeaponCase | Warehouses | −5,75 | −71,5 | 1 |  | Lagerhalle, Galerie Ecke Nordost |
| Footlocker | Warehouses | −53 | −71,25 | 1 |  | Lagerhalle, Galerie West |
| DuffelBag | Warehouses | 4,25 | −71,75 | 0 |  | Lagerbüro |
| SupplyCrate | Warehouses | −27,25 | −66,25 | 0 | truck_loot | offener Lkw an der Rampe |
| Toolbox | Warehouses | −56,75 | −93,25 | 0 |  | Waage |
| SupplyCrate | RailYard | 17 | −79 | 0 |  | Kühlhaus |
| MedicalBox | RailYard | 36,75 | −65,25 | 0 |  | Kühlhaus, Tiefkühlregal |
| Toolbox | RailYard | 57 | −65,25 | 0 |  | Lkw-Werkstatt |
| SupplyCrate | RailYard | 76,75 | −79 | 0 |  | Lkw-Werkstatt |
| SupplyCrate | RailYard | 33,75 | −107,75 | 0 |  | Containerplatz, Gasse Süd |
| WeaponCase | RailYard | 71,75 | −107,75 | 0 |  | Containerplatz, Sackgasse |
| AmmoCan | RailYard | 49,75 | −88 | 0 |  | Containerplatz |
| ScrapPile | RailYard | 16,25 | −91,5 | 0 |  | Containerplatz West |
| Footlocker | RailYard | 104 | −79 | 0 |  | Stellwerk unten (q_foreman_dispatch) |
| WeaponCase | RailYard | 106,75 | −65,25 | 1 |  | Stellwerk oben |
| SupplyCrate | RailYard | 88,25 | −98,25 | 0 | wagon_open_a | offener Waggon A |
| SupplyCrate | RailYard | 89,5 | −46,25 | 0 | wagon_open_b | offener Waggon B |
| Toolbox | RailYard | 83 | −11,25 | 0 |  | Lokschuppen |
| SupplyCrate | RailYard | 94,75 | −34,75 | 0 |  | Lokschuppen Ost |
| ScrapPile | RailYard | 81 | 17,25 | 0 |  | Besandung |
| DuffelBag | RailYard | 101 | −31,25 | 0 |  | Laderampe |
| SupplyCrate | Factory | −53,75 | −49 | 0 |  | Montagehalle Südwest |
| Toolbox | Factory | −46,25 | −34,75 | 0 |  | Montagehalle, Presse |
| SupplyCrate | Factory | 1,75 | −10,25 | 0 |  | Montagehalle Nordost |
| AmmoCan | Factory | −19,25 | −9,5 | 0 |  | Montagehalle, Pausenraum |
| WeaponCase | Factory | −21,25 | −9,5 | 1 |  | Montagehalle Galerie, Meisterbüro |
| Footlocker | Factory | 1,75 | −48,75 | 1 |  | Montagehalle Galerie Ost |
| SupplyCrate | Factory | −54 | −17,75 | 1 |  | Montagehalle Galerie West |
| Toolbox | Factory | 19 | −49 | 0 |  | Maschinenhalle |
| SupplyCrate | Factory | 64,75 | −29,25 | 0 |  | Maschinenhalle Nordost |
| ScrapPile | Factory | 39,75 | −39,75 | 0 |  | Maschinenhalle, zwischen den Bändern |
| Footlocker | Factory | 21,75 | −21 | 0 |  | Sozialgebäude, Spinde |
| DuffelBag | Factory | 40,75 | −9,25 | 0 |  | Sozialgebäude, Dusche |
| MedicalBox | Factory | 40,75 | −21 | 1 |  | Sozialgebäude 1. OG, Sanitätsraum |
| Footlocker | Factory | 19 | −21 | 1 |  | Sozialgebäude 1. OG, Schlafraum |
| MedicalBox | Factory | 64,75 | −21 | 0 |  | Prüflabor |
| WeaponCase | Factory | 49 | −9,25 | 0 |  | Prüflabor, Giftschrank |
| SupplyCrate | PowerPlant | −103 | 13 | 0 |  | Turbinenhalle |
| Toolbox | PowerPlant | −69,25 | 36,75 | 0 |  | Turbinenhalle, unter der Galerie |
| SupplyCrate | PowerPlant | −69,25 | 13 | 1 |  | Turbinenhalle Galerie |
| WeaponCase | PowerPlant | −69,25 | 36,75 | 2 |  | Leitwarte |
| Footlocker | PowerPlant | −102,25 | 30,5 | 2 |  | Leitwarte, Serverecke |
| Toolbox | PowerPlant | −103 | 5,75 | 0 |  | Schalthaus |
| ScrapPile | PowerPlant | −98,5 | 55,25 | 0 |  | Kühlturm A |
| SupplyCrate | Refinery | −12 | 20,75 | 0 |  | Pumpenhaus |
| Toolbox | Refinery | 1,75 | 9 | 0 |  | Pumpenhaus |
| ScrapPile | Refinery | −52,25 | 35,5 | 0 |  | Tanklager West |
| AmmoCan | Refinery | −26 | 32,25 | 0 |  | Kolonne |
| WeaponCase | Refinery | −39,75 | 14 | 1 |  | Rohrbrücke Süd |
| MedicalBox | Refinery | −39,25 | 55 | 1 |  | Rohrbrücke Nord |
| SupplyCrate | Factory | 18 | 9 | 0 |  | Walzwerk Südwest |
| Toolbox | Factory | 65,75 | 42,75 | 0 |  | Walzwerk Nordost |
| AmmoCan | Factory | 34,75 | 34,75 | 0 |  | Walzwerk, Ofen |
| WeaponCase | Factory | 18 | 42,75 | 1 |  | Walzwerk Galerie, Büro |
| SupplyCrate | Factory | 65,75 | 9 | 1 |  | Walzwerk Galerie Ost |
| ScrapPile | Factory | 32 | 54,75 | 0 | camp_slabs | Brammenlager |
| SupplyCrate | Foundry | 90 | 56,75 | 0 |  | Erzbunker |
| Toolbox | Foundry | 105,75 | 41,75 | 0 |  | Erzbunker |
| ScrapPile | Scrapyard | −103 | 100,75 | 0 |  | Pressenhaus |
| Toolbox | Scrapyard | −83,25 | 89 | 0 |  | Pressenhaus |
| WeaponCase | Scrapyard | −23,25 | 102,75 | 0 |  | Schrottplatzbüro |
| ScrapPile | Scrapyard | −66,25 | 71,25 | 0 |  | Schrottgasse |
| SupplyCrate | Scrapyard | −44,25 | 102,5 | 0 |  | Boss-Hof |
| ScrapPile | Scrapyard | −83,5 | 82 | 0 |  | Schrottgasse Nord |
| ScrapPile | Scrapyard | −100,25 | 74,25 | 0 |  | Schrottgasse West |
| SupplyCrate | Scrapyard | 15,5 | 95,75 | 0 |  | Kohlenplatz, Silos |
| SupplyCrate | Foundry | 23 | 71 | 0 |  | Schmelze Südwest |
| AmmoCan | Foundry | 80,75 | 102,75 | 0 |  | Schmelze Nordost |
| WeaponCase | Foundry | 80,75 | 71 | 1 |  | Schmelze Galerie Ost |
| SupplyCrate | Foundry | 23 | 96,75 | 1 |  | Schmelze Galerie, Steiger |
| SupplyCrate | Foundry | 44,75 | 102,75 | 0 |  | Schmelze Nord |
| WeaponCase | Foundry | 87 | 85 | 0 |  | Tresorraum |
| WeaponCase | Foundry | 87 | 88,75 | 0 |  | Tresorraum |
| SupplyCrate | Foundry | 104,75 | 102,75 | 1 |  | Meisterturm 1. OG |
| WeaponCase | Foundry | 104,75 | 85 | 2 |  | Meisterbüro |
| Footlocker | Foundry | 96,75 | 95,25 | 2 |  | Meisterbüro (q_stolen_list) |
| SupplyCrate | Foundry | 107,5 | 68,75 | 0 |  | Schlackenhof |

## 10. Trupps
Position ist der Mittelpunkt des Postens. Prefabnamen sind `Enemy_<Name>`.

| Id | Zone | x | z | E | Mitglieder | Verhalten | Wegpunkte | Variante |
|---|---|---|---|---|---|---|---|---|
| gate_guard | Gate | −71 | −93 | 0 | 2 Riveter | Camp |  |  |
| south_patrol | Gate | −88 | −58 | 0 | 1 Raider, 1 Ripper | Patrol | (−102; −58) → (−70; −58) → (−62; −76) → (−70; −58) |  |
| admin_ground | Gate | −90 | −40 | 0 | 1 Overseer, 1 Raider, 1 Shotgunner | Guard |  |  |
| admin_top | Gate | −98 | −40 | 2 | 1 Rifleman, 1 Stormer | Guard |  |  |
| wh_floor | Warehouses | −30 | −90 | 0 | 1 Loader, 1 Riveter, 1 Rifleman | Patrol | (−42; −80) → (−16; −80) → (−16; −97) → (−42; −97) |  |
| wh_gallery | Warehouses | −8 | −86 | 1 | 1 Shotgunner, 1 Riveter | Patrol | (−6; −94) → (−6; −76) → (−22; −72) |  |
| container_yard | RailYard | 40 | −90 | 0 | 1 Riveter, 1 Drone, 1 Ripper | Patrol | (34; −90) → (56; −90) → (56; −82) → (34; −82) |  |
| rail_south | RailYard | 103 | −57 | 0 | 1 Engineer, 1 Rifleman | Camp |  |  |
| assembly | Factory | −20 | −27 | 0 | 1 Overseer, 1 Loader, 1 Welder, 1 Riveter | Patrol | (−38; −27) → (−10; −26) → (−10; −46) → (−38; −46) |  |
| assembly_gallery | Factory | −30 | −12 | 1 | 1 Engineer, 1 Riveter | Guard |  |  |
| machine_hall | Factory | 42 | −31 | 0 | 1 Welder, 1 Riveter, 1 Raider | Patrol | (24; −31) → (60; −31) → (63; −47) → (24; −47) |  |
| boss_dynamo | PowerPlant | −87 | 21 | 0 | 1 Dynamo, 2 Electrician | Boss |  |  |
| refinery | Refinery | −24 | 21 | 0 | 1 Slagger, 1 Gasser, 1 Riveter | Patrol | (−24; 6) → (−24; 41) → (−35; 41) → (−35; 6) |  |
| rolling_mill | Factory | 40 | 20 | 0 | 1 Slagger, 1 Welder, 1 Loader | Patrol | (22; 20) → (56; 20) → (56; 30) → (37; 30,6) |  |
| ore_gate | Foundry | 87 | 52 | 0 | 1 Electrician, 1 Raider | Guard |  |  |
| coal_yard | Scrapyard | −2 | 84 | 0 | 2 Drone, 1 Slagger | Patrol | (−14; 72) → (12; 76) → (12; 94) → (−2; 100) |  |
| boss_compactor | Scrapyard | −54 | 86 | 0 | 1 Compactor, 2 Ripper | Boss |  |  |
| boss_foreman | Foundry | 46 | 81 | 0 | 1 Foreman, 1 Overseer, 1 Loader | Boss |  |  |
| tower | Foundry | 96 | 95 | 1 | 1 Overseer, 1 Stormer | Guard |  |  |
| camp_canteen | Gate | −88 | −24,5 | 0 | 1 Raider, 1 Ripper, 1 Scavenger | Camp |  | camp_canteen |
| camp_lab | Factory | 57 | −19,5 | 0 | 2 Gasser | Guard |  | camp_lab |
| camp_catwalk | Refinery | −39 | 30 | 1 | 1 Riveter, 1 Electrician | Patrol | (−39; 18) → (−39; 54) → (−14; 39,5) | camp_catwalk |
| camp_slabs | Factory | 52 | 54 | 0 | 1 Loader, 1 Welder | Camp |  | camp_slabs |
| camp_control | PowerPlant | −80 | 32 | 2 | 1 Engineer, 1 Rifleman | Guard |  | camp_control |

19 feste Trupps mit 50 Gegnern (drei davon Bosstrupps) und fünf wechselnde mit zusammen 11, im Schnitt rund 56 je Raid. Reihenfolge der Schwierigkeit: Gate 0,25; Warehouses 0,45; RailYard 0,5; Refinery 0,6; Factory 0,6; Scrapyard 0,7; PowerPlant 0,8; Foundry 0,95.

**Verstärkung** (`ReinforcementSpots`): (−104, −58), (104, −58), (104, 0), (−104, 62), (−14, 70), (74, 62), (10, −100).

## 11. Bosse
| Boss | Mitte | Arena | Fluchtwege | Umgebung im Kampf |
|---|---|---|---|---|
| The Foreman (`Enemy_Foreman`) | (46, 81) | Schmelze, Südschiff 23..73 × 70..96 | Tore S 34, S 66, W 84, O 78 | Schlackerinne, Ofenhitze, Gießlinie Ost |
| The Dynamo (`Enemy_Dynamo`) | (−87, 21) | Turbinenhalle, −103..−77 × 13..30 | S −86, O 18, W 34 | drei Sicherungskästen: (−102; 21), (−80; 14), (−81,5; 29,2) |
| The Compactor (`Enemy_Compactor`) | (−54, 86) | Schrotthof −66..−44 × 74..100 | W-Gasse, Schrotttor S, Ostgasse z 77 | Autowände (Rammziele), Magnetkran (−60, 86) |

## 12. Gefahren

| Id | Name | Form | E |
|---|---|---|---|
| slag_channel | Schlackerinne | 50,5..52,5 × 72..81 | 0 |
| furnace_heat | Ofenhitze | Kreis (52,5; 85), r 4,5 | 0 |
| casting_east | Gießlinie | 52..68 × 78,6..80,6 | 0 |
| conv_a1 | Förderband 1 | −38..−14 × −41,8..−40,2 | 0 |
| conv_a2 | Förderband 2 | −38..−14 × −31,8..−30,2 | 0 |
| conv_m1 | Förderband 3 | 27..39 × −40,3..−38,7 | 0 |
| conv_m2 | Förderband 4 | 46..58 × −40,3..−38,7 | 0 |
| trafo | Trafohof | −83,5..−71 × −3,5..8,8 | 0 |
| steam_1 | Dampfventil 1 | Kreis (−24; 21), r 1,6 | 0 |
| steam_2 | Dampfventil 2 | Kreis (−34; 40), r 1,6 | 0 |
| steam_3 | Dampfventil 3 | Kreis (−86; 29), r 1,6 | 0 |
| steam_4 | Dampfventil 4 | Kreis (30; 29), r 1,6 | 0 |
| gas_cold | Ammoniak Kühlhaus | 17..24 × −79..−66 | 0 |
| gas_lab | Säuredampf Labor | 49..53 × −21..−10 | 0 |
| gas_pool | Giftlache Raffinerie | Kreis (−39; 54,5), r 3 | 0 |
| press | Autopresse | −97..−90 × 92..94,5 | 0 |
| train | Gleis 1 (Güterzug) | 96,4..99,6 × −110..30 | 0 |
| fire_flare | Brennende Lache Fackel | Kreis (−4; 52), r 2,2 | 0 |

Zahlen und Verhalten stehen im Design, Abschnitt 8. Die Schlackerinne ist nur beim Abstich heiß, sonst begehbar.

## 13. Ereignisorte

| Id | Ereignis | x | z |
|---|---|---|---|
| night_freight | Güterzug | 98 | −30 |
| shift_siren | Schichtsirene | 30 | −5 |
| blackout | Stromausfall | −98 | 2,5 |
| toxic_leak | Giftleck | −22 | 38 |
| magnet_drop | Magnetkran | −50 | 92 |
| tapping | Abstich | 52 | 79,5 |

Lichtquellen des Stromausfalls: alle `Light_*`-Teile. Beim Magnetkran fällt die Beutekiste auf (−50, 92). Beim Güterzug hält der Zug mit den zwei Beutewaggons auf Höhe z −50 und z −30, die Türen zeigen nach Westen.

## 14. Wechselnde Teile (`RaidVariants`)

| Id | Chance | Gruppe (eins davon) |
|---|---|---|
| camp_canteen | 0,55 |  |
| camp_lab | 0,5 |  |
| camp_catwalk | 0,45 |  |
| camp_slabs | 0,5 |  |
| camp_control | 0,5 |  |
| wagon_open_a | 1 | wagon |
| wagon_open_b | 1 | wagon |
| truck_loot | 0,5 |  |

## 15. Kleine Geschichten
26 Orte. Radius ist der freie Platz, der für die Szene reserviert ist.

| Nr. | Geschichte | x | z | E | Radius | Inhalt |
|---|---|---|---|---|---|---|
| 1 | Der letzte Bus | −96,25 | −104,25 | 0 | 2 | Haltestelle, zwei Koffer, liegen gebliebene Stempelkarten: die Schicht, die nie heimfuhr |
| 2 | Stempeluhr 06:12 | −77,75 | −95,25 | 0 | 1,2 | Alle Karten enden an derselben Minute; Uhr steht |
| 3 | Streikposten | −55,25 | −53 | 0 | 1 | Umgekippte Schilder, Feuertonne, Thermoskannen |
| 4 | Der Lkw ohne Fahrer | −33,25 | −69 | 0 | 1,2 | Tür offen, Frachtbrief für Valeria, Blutspur zur Halle |
| 5 | Barrikade im Regal | −50,25 | −79,85 | 0 | 1,6 | Paletten im Halbkreis, Hülsen, Schlafsack: hier hielt jemand zwei Nächte aus |
| 6 | Fahrerlager | 39,75 | −78,75 | 0 | 1,5 | Zelt zwischen Containern, Gaskocher, Karte mit eingezeichnetem Gleistunnel |
| 7 | Der halbe Container | 73,75 | −90,25 | 0 | 1,6 | Aufgeschnittener Container, Babybett und Lichterkette |
| 8 | Weichensteller | 104,75 | −69 | 1 | 1 | Teekanne, Fahrplan, letzte Zugnummer rot umkreist |
| 9 | Rettungszug | 102,25 | −9,75 | 0 | 1,8 | Tragen, Decken, Rot-Kreuz-Kisten auf der Rampe: der Zug kam nicht |
| 10 | Direktors Abschied | −98,25 | −46,25 | 2 | 1,4 | Leerer Tresor, zerrissene Verträge, Sektflasche |
| 11 | Kantinenplan | −88,25 | −16,25 | 0 | 1 | Speiseplan der letzten Woche, jeden Tag weniger |
| 12 | Werkfeuerwehr | −70,25 | −16,25 | 0 | 1,2 | Fünf Helme am Haken, der sechste fehlt |
| 13 | Halbes Auto | −26,25 | −25 | 0 | 0,8 | Karosse mit Blumen auf der Haube: das letzte Auto vom Band |
| 14 | Geburtstag am Band | −13,25 | −42,75 | 0 | 1,4 | Girlande, Torte aus Blech, 40 Dienstjahre |
| 15 | Spind 14 | 25,75 | −13,75 | 0 | 1 | Aufgebrochener Spind, Familienfoto, Brief |
| 16 | Versuch 9 | 63,75 | −15,25 | 0 | 1 | Gelbe Fässer, Zaun aus Absperrband, tote Pflanzen |
| 17 | Handbetrieb | −79,25 | 33,75 | 1 | 1,2 | Fahrrad mit Dynamo am Schaltpult, sie hielten das Licht an |
| 18 | Kreidekreuze | −94,75 | 45,25 | 0 | 1,4 | Im Kühlturm 31 Kreuze an der Wand, Grablichter |
| 19 | Leck geflickt | −39,25 | 21,75 | 0 | 1,2 | Rohr mit Matratze und Draht geflickt, daneben Schutzanzug |
| 20 | Fackelwache | 4,75 | 54,75 | 0 | 1,2 | Campingstuhl, Blick auf die Fackel, Funkgerät rauscht |
| 21 | Letzte Bramme | 45 | 15,5 | 0 | 1,2 | In die Bramme geschweißt: WIR WAREN HIER |
| 22 | Trauung | −36,25 | 81 | 0 | 1,6 | Zwei Autositze, Autodach als Altar, Blumen aus Blech |
| 23 | Bärenfalle | −90 | 75,75 | 0 | 1,2 | Hundehütte aus Motorhauben, lange Kette, kein Hund |
| 24 | Kohlenkinder | 11,75 | 85,75 | 0 | 1,2 | Kleine Schuhe, Loren als Bettchen, Kreidezeichnungen |
| 25 | Glocke der Schmelze | 31,25 | 74,75 | 0 | 1,2 | Umgeschmolzene Kirchenglocke aus Valeria, halb im Sand |
| 26 | Nietenkopf | 99,75 | 89,75 | 2 | 1 | Wand mit Nieten, je Niete ein Name, Karte der drei Gebiete |

## 16. Questorte (`quests.places.json`)

| Id | x | z | r | floor |
|---|---|---|---|---|
| i_gate_lodge | −70 | −103 | 4 | 0 |
| i_locker_room | 26 | −18 | 4 | 0 |
| i_control_room | −86 | 32 | 4 | 2 |
| i_rail_yard | 104 | −68 | 4 | 0 |
| i_foreman_office | 97 | 97 | 4 | 2 |
| i_vault | 89 | 87,5 | 2,5 | 0 |

Die beiden Holquests finden ihre Kiste innerhalb von 9 m: `i_rail_yard` und `i_foreman_office` (Abstand unter 6 m). Das neue Feld `floor` steht im Plan, Paket P3.

## 17. Streuteile
436 fest gesetzte Teile. Format: (x; z; Yaw). Alle liegen außerhalb von Straßen, Gassen, Türzonen (3 m), Ausgängen (5 m), Start (4 m) und Bossarenen.

**Ebene 0, Factory**

- `Barrel_Group`: (42,25; −34,25; 97) (−50,75; −24,75; 97) (61,75; −39,25; 0) (21; 12; 0)
- `Coil_Single`: (−30; −15,5; 7) (60,25; 37; 0) (−43; −30,75; −6) (−26; −36,25; 90) (−39,25; −19,25; 97) (−34,5; −18; 90)
- `Forklift`: (−49,75; −30; 90) (−47,25; −44,5; 84) (21,75; 39; 97) (−18,5; −18; 0) (62,25; 23; 0) (−15,25; −36,5; 0)
- `Pallet_Stack`: (−23,25; −16,25; 84) (−49,5; −14; 7) (−2; −28,75; 97) (−38; −36,25; 84) (27,25; 39,5; 97) (32; 39,25; 97) (−1,25; −46; 90) (38,5; −46; 7)
- `Parts_Bin`: (39; 13,5; 97) (−2,5; −13; 0) (37,25; −17,5; 7) (38,75; 32,75; 84) (−1,5; −23; 0) (30,25; −12,5; 84) (16,5; 53; 84) (−33,5; −12,25; 7) (21; 28,75; 0)
- `Tool_Trolley`: (−5,5; −25,25; 90) (14,5; 57; 90) (−4,5; −17,5; 7) (53,5; 57; 97) (60; 27,25; 0) (−10,75; −36,25; 84) (14,5; 48,75; 90) (20,5; 57,25; 0) (53,5; 49,5; 90) (26,5; 57,25; 0) (42,75; −44,75; 0) (−10,5; −18,5; 90) (−5,5; −44,75; 97) (14,5; −53,25; 90) (14,5; −5; 84) (69; −53,5; 7) (69; −4,75; 7) (69; 57,25; 0) (−10,75; −27,5; 90) (−42,25; −44; 0) (54; 39,5; 97) (−57,25; −4,75; 0) (5; −53,5; 0) (5; −4,75; 7) (14,75; 4,5; 0) (69; 4,5; 0) (48,75; 39,25; 90) (62,5; 32,5; 0) (21,5; −39,25; 97) (48,25; 52,25; 84) (21; 21,5; 0) (57,75; 57,25; 0)

**Ebene 0, Foundry**

- `Gas_Bottle_Cage`: (78,75; 32; 90) (70,75; 81,5; 0) (102,25; 71; 7) (91; 61,75; 97) (94; 93,75; 97)
- `Ingot_Stack`: (78,75; 51,75; 97) (80; 42; 97) (95; 36,25; 97) (97,75; 89,5; 84) (84,75; 33; 0) (80,5; 47; 90) (20; 66,75; 0) (70,5; 99,75; 0) (101,75; 99,75; 84)
- `Ladle_Small`: (67,75; 95,5; 97) (61,5; 98; 0) (62,75; 92,5; 7) (45; 98; 84) (54,75; 99,25; 0) (100,75; 61,75; 90) (94,5; 70,5; −6)
- `Mold_Stack_S`: (74,5; 77; −6) (75; 97; −6) (36,75; 91,5; 97) (57,75; 82,75; 97) (36,25; 82,5; 0) (31,75; 93; 0)
- `Pallet_Stack`: (97,75; 73,75; 0) (80,5; 59; 90) (91,75; 98; 90) (28,75; 83,25; 90) (93,5; 79,25; 7) (98; 41,75; 0) (86,25; 61,5; 0) (98,5; 79,75; 0) (50; 99,25; 97) (93; 53; 0)
- `Slag_Lump`: (28,5; 98; 0) (96,5; 49,25; 90) (43,25; 92,5; 0) (95,75; 61,75; 0) (68,25; 90,75; 0)

**Ebene 0, Gate**

- `Barrier_Jersey`: (−68,25; −83,75; 0) (−73; −75; 0) (−77,75; −62,75; −6) (−101; −62,75; 0) (−92,25; −62,75; 0) (−66,75; −7,5; 84) (−67,75; −92,75; 7) (−85; −64; −6) (−97,5; −95,25; 97) (−66,75; −42,25; 97) (−66,75; −77,75; 84) (−94,25; −87,5; 0) (−85,75; −87,5; −6) (−66,75; −35,5; 90) (−90; −7,25; 0) (−83; −92,75; 0) (−66,75; −71,5; 90) (−92,75; −39; 90) (−71,25; −9; 0) (−78,25; −75,5; 84) (−85,5; −30; 84) (−73,25; −95,5; −6) (−70,75; −87,5; 0) (−105; −53,5; 0) (−71,25; −53,5; 0)
- `Car_Rust`: (−68; −64,5; 97) (−76,5; −87; 0) (−100,25; −87; −6) (−96,75; −66; 90) (−104,75; −66,25; 97) (−71; −79,25; 84) (−89,5; −66,5; −6)
- `Pallet_Stack`: (−67; −53,25; 84) (−97,75; −40,25; 97) (−103,75; −7,25; 84) (−104; −96,75; 90) (−67,5; −48; 7) (−104,25; −103,25; 97) (−98,25; −30,25; 90) (−103; −30; 0) (−93,5; −30,25; 7) (−81; −6,75; 90)
- `Pipe_Rack_S`: (−90; −93,25; 7) (−74,75; −68,75; 0) (−76,75; −80,5; 0) (−91,5; −99,5; −6) (−80,75; −103,5; 84) (−78,75; −41,5; 0) (−80,5; −66,75; 90) (−72,75; −64,25; 90)
- `Planter_Dead`: (−84; −98,75; 0) (−95,75; −7,25; 97)

**Ebene 0, PowerPlant**

- `Barrel_Group`: (−96,5; 60,5; 7)
- `Cable_Drum_Big`: (−82; 32; 97) (−74,5; 25,5; 90)
- `Insulator_Stack`: (−67; 5,5; 84) (−83; 17,5; 97) (−67; 58,5; 90) (−67; −1,5; 90) (−84; 58,75; 90) (−89,75; 57,75; 90) (−67; 43,25; 97)
- `Pipe_Elbow`: (−104,75; 58,75; 90)
- `Vent_Cap`: (−74,75; 31,25; −6)

**Ebene 0, RailYard**

- `Barrel_Group`: (18,25; −85,75; 84) (90; −63,75; 0) (104; 16,5; −6) (56; −91; 97)
- `Cable_Drum_Big`: (11; −96; 7) (82,75; −48; 7) (85; 13; 84) (15,5; −104,25; 97) (91,25; −22,25; 0)
- `Pallet_Stack`: (84; −70; −6) (84,5; −42; 0) (104; −97,25; 84) (88,75; 26; 0) (91,25; −17,25; −6) (73,5; −69,5; 0) (104,75; −91,25; −6)
- `Rail_Signal`: (78,5; −52,25; 90) (78,5; −43,5; 90) (10,5; −85,5; 7) (85,25; −62,75; 0) (101; −101,25; −6) (101; −93,25; 90) (101; 4,5; 7) (101; 12,5; 90) (101; 20,5; 0) (78,5; −4,75; 97) (11,25; −102,25; 0) (84,75; −53,5; 7) (88,75; −4,75; 97) (94,75; −62,75; 90) (101; −53,5; −6) (10,5; −68,5; 97) (94,75; −4,75; 0) (43; −62,75; 0) (10,5; −79,75; 90) (11; −62,75; 97) (10,5; −74,25; 0) (49,5; −62,75; 90) (94,75; 4,5; 90) (94,75; 25,25; 7) (10,5; −90,5; 0) (78,5; 26; 90) (78,5; −38,75; 97) (72; −102,5; 90) (104,25; −4,75; 7) (41,5; −72,25; 84) (41,75; −67,75; −6) (78,5; 4,5; 7) (80,75; −97; 90) (78,5; −9; 84)
- `Rail_Wheels`: (102; −86,5; 84) (88; −30; 7) (78,75; −85,75; 7) (80,5; −90,75; 97) (60,25; −68,5; 84)
- `Sleeper_Stack`: (83,75; 27,5; 90) (103; 25,25; 90) (83,5; −5,5; 7) (104; 8,5; 7) (104,25; −104,5; 97) (65; −68,25; 7) (104,75; −51,75; −6) (14; −88; 97)

**Ebene 0, Refinery**

- `Barrel_Group`: (−37,25; 38,75; 0) (4,5; 37,75; −6) (−38; 44,25; 0) (−39; 26,5; 0) (−53; 39,5; −6)
- `Gas_Bottle_Cage`: (5; 31; 97) (5; 44,5; 90) (−57,25; 56,75; 97) (−19,5; 56,75; 90) (−57,25; 21,25; 90) (−19,5; 22,25; 97) (−57,25; 5; 90) (−13,5; 40,25; 97) (−19,5; 39,5; 84) (−42,75; 57; −6) (−14,25; 57; 7) (−7,25; 52; 97) (−25,75; 4,75; 0) (−34; 4,75; 0) (−17; 17,75; 90) (−35,5; 57; −6) (−1,5; 57; 7) (4,75; 4,75; −6) (−57,25; 9,75; 90) (−57,25; 45; 97)
- `Pipe_Elbow`: (−31,25; 38; 90) (−42,75; 38,75; −6) (−38,5; 16,5; 0)
- `Valve_Station`: (−6,75; 57; 7) (−25,5; 39,25; 84) (−57,25; 40; 90) (−0,75; 28,25; 0) (−1; 45,5; 97) (−16; 4,75; 0) (−57,25; 34,5; 84) (−52,5; 57; −6) (−19,5; 51,5; 97) (5; 49,75; 90) (−57,25; 51,75; 84) (−57,25; 26,25; 84) (−57,25; 16,25; 84) (−38,75; 50,5; 0) (−53; 21,25; 0)
- `Vent_Cap`: (0; 33,75; 90) (−38; 33,25; 97) (−34,75; 20,5; 7)

**Ebene 0, Scrapyard**

- `Car_Cube`: (−92; 62,75; 90) (−28,25; 90; 0) (16,5; 89,75; 0) (−17,75; 96,5; 7) (−1,75; 104; 97) (−38,5; 104; 0) (−86,5; 97,25; 97)
- `Car_Rust`: (4,25; 72,25; 90) (−104,25; 77,75; 0) (−80; 104,75; 0) (−12; 104,75; 90)
- `Engine_Block`: (7,25; 66,75; 90) (9,25; 76; 97) (15,25; 66,5; 0) (15,75; 73,25; 7) (0,5; 66,5; 0) (−71,75; 62,25; 90) (−66,75; 90,75; 90) (−66,75; 97; 90) (−11,75; 66,5; 7) (−35; 66,5; 7) (−50,75; 73; 90) (−17,5; 66,5; −6) (12,25; 80,25; 90) (−11,75; 83,75; 0) (−45,5; 66,75; 90) (−4,25; 66,5; −6) (−45,5; 76,5; 90) (−12,5; 89; 0) (18; 77,5; 90) (−89,75; 67; 84) (−45,5; 82,75; 84) (12,5; 70; 90)
- `Scrap_Heap`: (−18; 90,5; 7) (−77,75; 62,75; 90) (−34; 88,5; 97) (3,5; 79; 97)
- `Tire_Pile`: (−83; 72,25; 7) (−102; 63,25; 7) (−16,75; 103; 97)
- `Washing_Machines`: (−84; 64,25; 90) (−104,25; 83,25; 90) (−96,75; 65,5; 90) (−23,5; 88; 90) (−86,75; 92,5; 90) (−79,75; 68; 7)

**Ebene 0, Warehouses**

- `Barrel_Group`: (3,75; −100,75; −6) (−51,75; −65; −6) (−34; −78; 90) (−7; −66; 84)
- `Cage_Trolley`: (5,25; −92,25; 90) (−57,25; −62,75; 7) (−46,25; −62,75; 0) (−3; −62,75; 0) (5; −62,75; 7) (−10,75; −62,75; 0) (−39; −76,5; 84) (−16,75; −76,75; 90) (−57,5; −67,75; 90) (1; −66; 90) (−20,75; −97,75; 7) (−15; −89,5; 90)
- `Crate_Stack`: (−14,25; −94,5; 7) (0; −92,5; 7) (−42,25; −66; 0) (−30,75; −97,5; 0) (−25,75; −97,75; 84)
- `Forklift`: (−9,5; −97,5; 90) (−49,75; −97,75; −6) (−0,25; −97,5; 90) (−44,75; −98; 90)
- `Pallet_Stack`: (2; −86; 7) (−11; −76; −6) (−8,75; −92,75; 0) (−40,25; −98,25; −6) (−35,75; −97,75; 90)

**Ebene 1, Factory**

- `Barrel_Group`: (−50,25; −13; 90) (−51; −32,5; −6) (−51; −23; 97) (−1,5; −25; 97) (32,25; −12,25; 97) (−23,75; −12,75; 7) (27; −14; 0)
- `Chair_Tipped`: (30,5; 39,5; 7) (−50,5; −18,75; 90) (−0,75; −16,5; −6) (51,75; 39; 84)
- `Locker_Pair`: (−2; −13; 7) (−9,5; −12,5; 0) (−1,5; −20,25; 84) (62,75; 34,75; −6) (48; 39; −6) (−2; −46,5; 90)
- `Parts_Bin`: (23; −15,5; −6) (37; −13; 0) (−51; −27,75; 97) (−1,5; −29,5; 0) (34,5; 39,75; 90) (58,25; 39,25; 0) (−5,75; −12; 0) (−2,25; −43; 84)
- `Tool_Trolley`: (62; 39; 97) (62,5; 30,5; 0) (−33,75; −12,75; −6)

**Ebene 1, Foundry**

- `Barrel_Group`: (77; 99; 0) (48,75; 99,5; −6) (77,5; 94,5; 90) (99,75; 93,5; 0)
- `Chair_Tipped`: (92; 95; 97) (90,5; 90,75; 90) (77,5; 78,25; 0) (98; 100,25; 97)
- `Locker_Pair`: (98,25; 96,75; −6) (44,5; 99,5; 0) (62; 99; 97)
- `Parts_Bin`: (53,5; 99,5; 0) (57,75; 99,25; 0) (89,5; 97,75; 0) (99,5; 87,25; −6)
- `Tool_Trolley`: (70; 99,5; 0) (101,75; 99,25; 84) (65,75; 99; 90) (94,5; 97,75; 0)

**Ebene 1, Gate**

- `Barrel_Group`: (−91,5; −41; 90)
- `Locker_Pair`: (−98,5; −41,5; 90)
- `Parts_Bin`: (−77,5; −41,75; −6) (−100,25; −38; 90)
- `Tool_Trolley`: (−86,75; −41,75; 7) (−82,5; −40,75; 0)

**Ebene 1, PowerPlant**

- `Barrel_Group`: (−72,5; 28,75; 90)
- `Locker_Pair`: (−73; 33; 90)
- `Parts_Bin`: (−72,5; 24,5; 7) (−91,75; 34; 7)

**Ebene 1, Warehouses**

- `Chair_Tipped`: (−8,5; −93,5; 0) (−13,25; −75; 7)
- `Parts_Bin`: (−7,75; −78,5; 97)
- `Tool_Trolley`: (−9,5; −75; 0)

**Ebene 2, Foundry**

- `Barrel_Group`: (100,5; 98,75; −6)
- `Locker_Pair`: (91; 96,5; −6) (96; 87,75; 0)
- `Parts_Bin`: (90,75; 92,75; −6) (102; 94,75; 97)
- `Tool_Trolley`: (92; 89; −6) (94,25; 98; 7)

**Ebene 2, Gate**

- `Barrel_Group`: (−82,75; −39,25; 0) (−76,75; −38,75; 7) (−92; −40,5; 97)
- `Chair_Tipped`: (−95,75; −41,5; −6) (−100,25; −38,25; 97) (−99,5; −42,5; −6)
- `Locker_Pair`: (−75,75; −45,25; 97)
- `Parts_Bin`: (−87; −40,25; 90)

**Ebene 2, PowerPlant**

- `Barrel_Group`: (−94,75; 33,5; 90)
- `Chair_Tipped`: (−99; 33,5; 84) (−77,75; 33,5; 90)
- `Locker_Pair`: (−73,5; 33,5; 0)

### 17.1 Regel für Wände und Kanten
Diese Teile haben keinen Kollider und stehen deshalb nicht einzeln in der Tabelle. Der Builder setzt sie mit festem Seed 2112:
- Außenwände: alle 5 bis 7 m eines aus `Wall_Pipe`, `Wall_Vent`, `Wall_Duct`, `Wall_CableTray`, `Wall_Poster`, `Wall_Lamp`, nie näher als 1 m an einer Tür; Tiefe höchstens 0,5 m.
- Hallendecken: `Ceiling_Lamp_Chain` alle 8 m im Raster, `Crane_Beam` quer durch Montage, Walzwerk und Schmelze. Sie gehören zur Ebene über dem Spieler und verschwinden mit ihr.
- Straßenränder: `Drain_Grate` alle 12 m, `Pipe_Bridge_S` über B bei z −30 und z 30, über S1 bei x −30 (Unterkante 5 m).
- Boden: je Zone alle 6 bis 9 m ein Fleck (Öl, Rost, Pfütze, Reifenspur, Zunder), nie rund, nie zweimal derselbe nebeneinander.

## 18. Änderungen gegenüber dem alten Raster
Das Greybox-Raster hatte 11 einzeln stehende Gebäude ohne Obergeschoss und rund 11 % bebaute Fläche. Neu sind Verwaltung, Waschkaue, Kantine, Feuerwehr, Kühlhaus, Lkw-Werkstatt, Sozialgebäude, Labor, Walzwerk, Lokschuppen, Erzbunker und Meisterturm; die drei Lagerhallen sind zu einer großen mit Galerie geworden. Zonen und Ausgangsideen sind geblieben, die Koordinaten der Ausgänge sind neu.
