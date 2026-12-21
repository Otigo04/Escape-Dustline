# Layout Suburbs: Entwurf (Teilprojekt B)

Stand 21.12.2026. Vorschlag, noch nicht abgenommen. Kein Code geändert. Grundlage: `2026-12-21-lebendige-maps-design.md`, Abschnitt B und „Rahmen“.

Skizzen (Raster 10 m, Norden oben, Kamera schaut von Südwest):

- heute: `2026-12-21-layout-suburbs-vorher.svg` (`.png`)
- Entwurf: `2026-12-21-layout-suburbs-entwurf.svg` (`.png`)

Alle Zahlen wurden mit einem Prüfskript nachgerechnet: keine Überschneidung, kein Haus auf Fahrbahn oder Gehweg, jedes Haus mindestens 1 m innerhalb seines Grundstücks, Hauptwege mindestens 4,5 m breit.

## Idee

Tungelheim wird eine Kleinstadt auf einem einfachen Straßenraster. Der Marktplatz bleibt in der Mitte. Von dort gehen vier Straßen ab, zwei weitere laufen als Querstraßen durch. Jede Straße ist auf beiden Seiten bebaut. Die Häuser stehen in Reihen, mit der Tür zur Straße. Zwischen den Häusern liegen Einfahrten und Garagen, hinter den Häusern Gärten. Um den Platz stehen Läden mit Wohnung darüber. Jede freie Fläche hat einen Zweck: Park mit Weiher, Friedhof, Hof mit Äckern, Kleingärten, Sportplatz, Parkplatz, Bahnhofsplatz.

Der Querschnitt einer Wohnstraße, von der Mitte nach außen:

- Fahrbahn 5,5–6,5 m (Hauptwege also immer über 4,5 m),
- Bordstein und Gehweg 1,5 m,
- Vorgarten 2,5 m mit niedrigem Zaun oder Hecke und Gartentor (Läden: 1 m Vorplatz),
- Hausfront. Sie steht also 4 m von der Fahrbahnkante (Läden 2,5 m),
- Haus 7–9 m tief, dahinter 2–6 m Garten bis zur Grundstücksgrenze.

Gegenüberliegende Fassaden stehen damit 13–17 m auseinander statt 20–30 m. Der Abstand zum nächsten Haus sinkt im Mittel von 18 m auf 15 m (Mitte zu Mitte), die Lücke zwischen zwei Häusern ist meist 2–5 m (Einfahrt). Bebaut sind 19,7 % der Fläche statt 13 %.

**Kamera-Regel:** Die Kamera schaut von Südwest. Häuser auf der Nord- und Ostseite einer Straße zeigen ihr die Front und dürfen das Fassaden-Obergeschoss haben. Häuser auf der Süd- und Westseite bleiben einstöckig (Einzelhaus, Bungalow, Doppelhaus). Ausnahmen sind die Stadthäuser h20 und h26 und die Läden m01 und m05; sie bekommen den `OcclusionFader`.

## Was sich am Rahmen ändert

1. **Zaun von z 55 auf z 44.** Sonst passen keine Villen auf beide Seiten der Heights-Straße (Streifen bis zum Bahndamm z 77 ist zu schmal). Sunset Heights wird dadurch 11 m tiefer. Die Öffnungen bleiben an derselben x-Stelle, nur `breach_park` rückt 3,5 m nach Westen und das Tor 2 m nach Osten (auf die gerade Marktstraße).
2. **Neues Grundstücks-Modell.** `Plot` bekommt ein rechteckiges Grundstück, eine Türseite (N/O/S/W statt Blickpunkt) und die Zahl der Geschosse: `Plot(id, zone, house, palette, x, z, door, lot, storeys = 1, ruin = false)`. Die Gärten (`Ground Garden`) folgen dem neuen Rechteck.
3. **Neue Hausformen** in `HouseType` und `SizeOf`: `Townhouse` 7x9, `BungalowGarage` 15x7 (Bungalow 11x7 plus Garage 4x6, 1 m zurückgesetzt), `Terrace` 18x8, `Shop` 8x9. `Single`, `Double`, `Bungalow` bleiben. Valeria nutzt dasselbe Enum, dort ändert sich nichts.
4. **Gehwege.** `Road` bekommt `Sidewalk` (1,5 m bei Straßen, 0 bei Fußwegen). `Width` bleibt die Fahrbahn. `SuburbsGeometry` legt einen Pflasterstreifen `Width + 2 * Sidewalk` und einen schmalen Bordstein an der Fahrbahnkante. Alle „nichts auf die Straße“-Prüfungen nehmen `Width / 2 + Sidewalk`.
5. **Ausgänge, Start, Kartengröße bleiben.** Die Landmarken bleiben in ihrem Viertel; die größten Wege sind Kneipe (7,5 m), Bäckerei (9 m), Pavillon (22 m, in den Park), Villa des Captains (20 m, auf die Südseite der Heights-Straße) und Hofscheune `farm_shed` (25 m, zum Hof).

## Straßen

| id | Verlauf | Fahrbahn | Gehweg | neu/alt |
|---|---|---|---|---|
| landstrasse (`main`) | z −56, Westrand bis Ostrand | 6,5 | 2 × 1,5 | gerade statt Diagonale |
| busweg | x 44, von der Landstraße nach Süden aus der Karte | 5,5 | 2 × 1,5 | neu, Bushalt am Ausgang `bus` |
| hauptstrasse | x −8, Landstraße bis Marktplatz (z −56 bis −20) | 6 | 2 × 1,5 | neu, Weg in die Mitte |
| kirchstrasse | x −44, z −56 bis 25 | 6 | 2 × 1,5 | neu |
| weiherstrasse | z −22, Westrand bis Hauptstraße | 5,5 | 2 × 1,5 | neu |
| gartenstrasse | z 26, Kirchstraße bis Marktstraße | 5,5 | 2 × 1,5 | neu, ersetzt die Reihe nördlich der Bäckerei |
| marktstrasse (`market`) | x 12, Allee bis Heights (z −14 bis 60), durchs Tor | 6 | 2 × 1,5 | gerade statt Schlangenlinie |
| allee | z −14, Platz bis Ostrand | 6,5 | 2 × 1,5 | gerade statt Knick |
| schulstrasse (`school`) | x 50, Allee bis Schulhof (z −14 bis 18) | 6 | 2 × 1,5 | gerade |
| heights | z 61,5, Rand zu Rand | 5 | 2 × 1,5 | Privatstraße, schmal |
| kirchgasse | x −14,25, Weiherstraße bis Gartenstraße | 4,5 (Pflaster) | – | neu, Fußweg am Platz entlang |
| parkweg, parkrunde, bruchweg | durch den Park, zum Weiher, zu `breach_west` | 3 | – | ersetzt `park` |
| zaunpfad | x −21,75, Gartenstraße bis `breach_park` | 3 | – | ersetzt `side_path` |
| feldweg | x −30, Landstraße nach Süden zwischen den Äckern | 3 | – | ersetzt `field` |
| gartenweg | z −70, durch die Kleingärten | 3 | – | neu |
| ladehof | Schulstraße-Ende nach Norden zu `breach_east` | 4,5 | – | neu |

Straßen am Rand laufen weiter in den Wald, wie heute.

## Straße für Straße

**Landstraße.** Der Weg vom Start. Südseite: Bushäuschen, Tankstelle (Front 2,5 m hinter dem Gehweg), Acker mit Feldweg, der Hof mit Scheune und Hofscheune, ein zweiter Acker, der Bushalt am Busweg, die Kleingärten. Nordseite durchgehend Häuser: h01, h23, Lücke Kirchstraße, h24 an der Ecke, Hauptstraße, h15 an der Ecke, Reihenhaus-Block h05, h06, die ausgebrannte h18, h17 mit Garage.

**Hauptstraße.** 36 m vom Hof zum Marktplatz. Westseite Doppelhaus h04 und Stadthaus h26, Ostseite Stadthaus h15 und der Laden m01 an der Platzecke. Hier läuft man in die Stadt hinein.

**Kirchstraße.** Westseite unten Gärten der Eckhäuser, oben h31 am Weiher und der Parkrand. Ostseite h24, h25, das Pfarrhaus h03 neben der Kirche, der Friedhof hinter der Kirche, h29 an der Ecke zur Gartenstraße.

**Weiherstraße.** Südseite Bungalow h14 mit Garage und h02, Nordseite h22 und h30 mit Garage, beide mit dem Weiher als Hintergarten. Östlich der Kirchstraße: Südseite die Hintergärten von h25/h26, Nordseite die Kirche mit Vorplatz zur Straße.

**Marktplatz.** Bleibt 24 x 20 m mit Brunnen. Westseite Kirche (Tür zum Platz), Kirchgasse. Südseite Laden m01 (Drogerie), Hauptstraße, Kneipe. Nordseite Laden m04 (Zeitungen), Bäckerei. Ostseite öffnet sich zur Allee und Marktstraße.

**Marktstraße.** Westseite: Bäckerei, Apotheke m05, der Hinterhof der Ladenzeile, Gartenstraße, Doppelhaus h21. Ostseite: Eckladen m02, Parkplatz, Supermarkt, Ladehof. Durchs Tor weiter zur Heights-Straße, genau auf die Villa villa_1 zu.

**Gartenstraße.** Nordseite durchgehend: h12, Stadthaus h13, der Zaunpfad zur Lücke im Zaun, Stadthaus h19, Doppelhaus h21. Südseite: h29 an der Ecke, Stadthaus h20, Kirchgasse, Hinterhof, Apotheke.

**Lindenallee.** Nordseite Läden m02 (Eisenwaren) und m03 (Metzger), Stadthaus h07, Schulstraße, h08, Stadthaus h28, dann 5 m Durchgang zum Ausgang `drain`. Südseite Kneipe, Doppelhaus h09, h27, Bungalow h10 mit Garage, h11. Linden stehen später (Teil C) nur auf der Nordseite, damit sie die Fahrbahn nicht verdecken.

**Schulstraße.** Kurz, von der Allee zum Schulhof. Westseite Parkplatz, Ostseite Schulhof und Turnhalle.

**Heights-Straße.** Nordseite fünf Villen (villa_w2, villa_n2, villa_w1, villa_1, villa_2), Südseite vier Villen und die Villa des Captains (villa_s1, villa_s2, villa_s3, villa_boss, villa_s4). Zwischen den Südvillen liegen die drei Zaunlücken und das Tor, jeweils mit rund 20 m Platz. Ostende: Bahnhofsplatz und Bahnübergang (Ausgang `rail`).

## Häuser (Grundstücke)

Die alten ids h01–h21 bleiben (h16 gab es nie) und wandern auf neue Grundstücke, meist in der Nähe. Neu sind h22–h31 und die Läden m01–m05. Mitte = Hausmitte, Yaw wie heute aus der Türseite (N 0, O 90, S 180, W 270). Bungalow+Garage: die Garage sind die 4 m am Ostende des Rechtecks. OG = Fassaden-Obergeschoss.

| id | Typ | Mitte x, z | Tür (Yaw) | Haus x / z | Grundstück x / z | Straße | OG |
|---|---|---|---|---|---|---|---|
| h01 | Einzelhaus | -74.5, -44.75 | S (180) | -79..-70 / -48.75..-40.75 | -80..-65 / -51.25..-38.75 | landstrasse | - |
| h23 | Doppelhaus | -57.5, -44.75 | S (180) | -64..-51 / -48.75..-40.75 | -65..-48.5 / -51.25..-38.75 | landstrasse | ja |
| h14 | Bungalow+Garage | -71.5, -32.25 | N (0) | -79..-64 / -35.75..-28.75 | -80..-63 / -38.75..-26.25 | weiherstrasse | - |
| h02 | Einzelhaus | -55.75, -32.75 | N (0) | -60.25..-51.25 / -36.75..-28.75 | -63..-48.5 / -38.75..-26.25 | weiherstrasse | - |
| h24 | Einzelhaus | -33, -45 | W (270) | -37..-29 / -49.5..-40.5 | -39.5..-26 / -51.25..-38.75 | kirchstrasse | ja |
| h25 | Einzelhaus | -33, -32.5 | W (270) | -37..-29 / -37..-28 | -39.5..-26 / -38.75..-26.25 | kirchstrasse | ja |
| h04 | Doppelhaus | -19, -43.75 | E (90) | -23..-15 / -50.25..-37.25 | -26..-12.5 / -51.25..-36.25 | hauptstrasse | - |
| h26 | Stadthaus | -19.5, -31.25 | E (90) | -24..-15 / -34.75..-27.75 | -26..-12.5 / -36.25..-26.25 | hauptstrasse | ja |
| h15 | Stadthaus | 3.5, -41.12 | W (270) | -1..8 / -44.62..-37.62 | -3.5..10 / -51.25..-31 | hauptstrasse | ja |
| m01 | Laden+Wohnung | 2, -25.5 | N (0) | -2..6 / -30..-21 | -3.5..7 / -31..-20 | Marktplatz | ja |
| h09 | Doppelhaus | 26, -25.25 | N (0) | 19.5..32.5 / -29.25..-21.25 | 18.5..34.5 / -35..-18.75 | allee | - |
| h27 | Einzelhaus | 40, -25.25 | N (0) | 35.5..44.5 / -29.25..-21.25 | 34.5..47.5 / -35..-18.75 | allee | - |
| h10 | Bungalow+Garage | 56, -24.75 | N (0) | 48.5..63.5 / -28.25..-21.25 | 47.5..64.5 / -35..-18.75 | allee | - |
| h11 | Einzelhaus | 70, -25.25 | N (0) | 65.5..74.5 / -29.25..-21.25 | 64.5..77.5 / -35..-18.75 | allee | - |
| h05 | Reihenhaus-Block | 20, -44.75 | S (180) | 11..29 / -48.75..-40.75 | 10..30 / -51.25..-35 | landstrasse | ja |
| h06 | Einzelhaus | 35.5, -44.75 | S (180) | 31..40 / -48.75..-40.75 | 30..43 / -51.25..-35 | landstrasse | - |
| h18 (Ruine) | Doppelhaus | 50.5, -44.75 | S (180) | 44..57 / -48.75..-40.75 | 43..59 / -51.25..-35 | landstrasse | ja |
| h17 | Bungalow+Garage | 67.5, -45.25 | S (180) | 60..75 / -48.75..-41.75 | 59..76 / -51.25..-35 | landstrasse | - |
| m02 | Laden+Wohnung | 21.5, -3.75 | S (180) | 17.5..25.5 / -8.25..0.75 | 16.5..26.5 / -9.25..2 | allee | ja |
| m03 | Laden+Wohnung | 31.5, -3.75 | S (180) | 27.5..35.5 / -8.25..0.75 | 26.5..36.5 / -9.25..2 | allee | ja |
| h07 | Stadthaus | 41, -2.25 | S (180) | 37.5..44.5 / -6.75..2.25 | 36.5..45.5 / -9.25..3.5 | allee | ja |
| h08 | Einzelhaus | 60, -2.75 | S (180) | 55.5..64.5 / -6.75..1.25 | 54.5..66 / -9.25..2.5 | allee | ja |
| h28 | Stadthaus | 70.5, -2.25 | S (180) | 67..74 / -6.75..2.25 | 66..75 / -9.25..3.25 | allee | ja |
| m04 | Laden+Wohnung | -7, 5.5 | S (180) | -11..-3 / 1..10 | -12..-2 / 0..11 | Marktplatz | ja |
| m05 | Laden+Wohnung | 2, 16 | E (90) | -2.5..6.5 / 12..20 | -3.5..7.5 / 11..21.5 | marktstrasse | ja |
| h03 | Einzelhaus | -33, -9.12 | W (270) | -37..-29 / -13.62..-4.62 | -39.5..-28 / -17.75..-0.5 | kirchstrasse | ja |
| h29 | Einzelhaus | -33, 15.88 | W (270) | -37..-29 / 11.38..20.38 | -39.5..-28 / 10..21.75 | kirchstrasse | ja |
| h20 | Stadthaus | -23.5, 15.75 | N (0) | -27..-20 / 11.25..20.25 | -28..-19 / 10..21.75 | gartenstrasse | ja |
| h12 | Einzelhaus | -40.5, 36.75 | S (180) | -45..-36 / 32.75..40.75 | -46..-33.5 / 30.25..43.5 | gartenstrasse | ja |
| h13 | Stadthaus | -29, 37.25 | S (180) | -32.5..-25.5 / 32.75..41.75 | -33.5..-24.5 / 30.25..43.5 | gartenstrasse | ja |
| h19 | Stadthaus | -14.5, 37.25 | S (180) | -18..-11 / 32.75..41.75 | -19..-10 / 30.25..43.5 | gartenstrasse | ja |
| h21 | Doppelhaus | -1.25, 36.75 | S (180) | -7.75..5.25 / 32.75..40.75 | -10..7.5 / 30.25..43.5 | gartenstrasse | ja |
| h22 | Einzelhaus | -74.5, -11.25 | S (180) | -79..-70 / -15.25..-7.25 | -80..-66 / -17.75..-4 | weiherstrasse | ja |
| h30 | Bungalow+Garage | -57, -11.75 | S (180) | -64.5..-49.5 / -15.25..-8.25 | -66..-48.5 / -17.75..-4 | weiherstrasse | - |
| h31 | Einzelhaus | -55, 2.5 | E (90) | -59..-51 / -2..7 | -61..-48.5 / -4..9 | kirchstrasse | - |

## Landmarken und Villen

Größe wie im Code: Breite in x mal Tiefe in z. Die Villen bleiben Landmarken (`Buildings`), bekommen für die Prüfung aber ebenfalls ein Grundstück (3 m seitlich, bis Zaun bzw. Bahndamm).

| id | Art | Mitte x, z | Größe | Tür | vorher |
|---|---|---|---|---|---|
| gas_station | GasStation | -60, -68.25 | 14x10 | N | -60, -70 |
| bus_shelter | BusShelter | -76, -62.5 | 6x3 | N | -70, -54 |
| barn | Barn | -14, -72 | 12x8 | N | -14, -74 |
| farm_shed | Barn | 4, -72 | 12x8 | N | 28, -65 |
| bus_stop | BusShelter | 36.5, -74 | 3x6 | E | neu |
| church | Church | -22, -8 | 10x14 | E | -22, -8 (gleich) |
| pub | Pub | 12.5, -25 | 10x8 | N | 20, -26 |
| bakery | Bakery | 2.5, 4.5 | 8x7 | S | -6, 8 |
| pavilion | Pavilion | -62, 22 | 6x6 | S | -40, 26 |
| water_tower | WaterTower | -73, 37 | 6x6 | S | -74, 48 |
| supermarket | Supermarket | 31, 32 | 28x14 | S | 27, 32 |
| school_main | School | 64, 27.5 | 22x9 | S | 64, 26 |
| school_gym | Gym | 70.5, 10.5 | 9x14 | W | 71, 8 |
| villa_w2 | Villa | -66, 72 | 9x8 | S | -56, 70 |
| villa_n2 | Villa | -42, 72 | 9x8 | S | neu |
| villa_w1 | Villa | -18, 72 | 9x8 | S | -30, 70 |
| villa_1 | Villa | 12, 72 | 9x8 | S | 0, 70 |
| villa_2 | Villa | 36, 72 | 9x8 | S | 44, 70 |
| villa_s1 | Villa | -66, 51 | 9x8 | N | neu |
| villa_s2 | Villa | -36, 51 | 9x8 | N | neu |
| villa_s3 | Villa | -6, 51 | 9x8 | N | neu |
| villa_boss | VillaLarge | 31, 51 | 14x10 | N | 24, 70 |
| villa_s4 | Villa | 62, 51 | 9x8 | N | neu |

## Freie Flächen und ihr Zweck

Neue Bodenflächen (`Patches`, Rechteck xMin..xMax / zMin..zMax):

| Fläche | Art | Bereich | Zweck |
|---|---|---|---|
| plaza | Pflaster | −12..12 / −20..0 | Marktplatz, unverändert |
| parking | Asphalt | 18..44 / 10..23 | Supermarkt-Parkplatz (war 13..41 / 12..24) |
| schoolyard | Asphalt | 55..66 / 4..20 | Schulhof |
| loading_yard | Asphalt | 17..47 / 39,5..43,5 | Ladehof hinter dem Supermarkt, Lieferwagen |
| allotments | Garten | 50..78 / −78..−62 | Kleingärten mit Gartenweg, Parzellen etwa 7 x 6,5 m beidseits, Schuppen, Zäune |
| field | Acker | −50..−32 / −79..−63 | Acker West mit Vogelscheuchen, Feldweg am Ostrand |
| field_east | Acker | 12..34 / −79..−63 | Acker Ost bis zum Bushalt |
| farmyard | Pflaster | −22..12 / −67..−61 | Hof zwischen Scheune und Hofscheune |
| cemetery | Garten | −39,5..−17,5 / −0,5..9,5 | Friedhof hinter der Kirche, niedrige Mauer |
| backyard | Pflaster | −12..−3,5 / 11,5..21,5 | Hinterhof der Ladenzeile, Garagen, Werkstatt |
| pitch | Acker (Rasen) | 56..78 / 34..43 | Sportplatz der Schule, zwei Tore |
| station_lot | Asphalt | 44..58 / 66,5..76 | Bahnhofsplatz am Übergang |
| park | Garten | −80..−48,5 / 10..43,5 | Stadtpark: Weiher, Pavillon, Spielplatz, Wasserturm, drei Wege |

Die leeren Zonen aus dem Audit:

- **West x −78..−50, z −2..22:** Weiher (verlegt auf −76..−62 / −2..10, so groß wie heute) mit Uferweg, dahinter der Stadtpark. Nach Süden schließen die Gärten von h22 und h30 an.
- **Nordost x 64..80, z 40..80:** Sportplatz südlich vom Zaun, Villa villa_s4 und Bahnhofsplatz nördlich davon, Bahnübergang mit Ausgang.
- **Südost (Kleingärten) x 48..80, z −78..−54:** echte Kleingartenanlage am Gartenweg, Landstraße davor ist beidseitig gesäumt.
- **Streifen x −42..−34, z −54..−26:** liegt jetzt auf Kirchstraße und den Häusern h24/h25.
- **Streifen x −26..10, z 46..54:** liegt jetzt hinter dem Zaun in Sunset Heights (Südvillen villa_s2, villa_s3).

Übrig bleibt nur der 2,5 m schmale Waldrand-Streifen am Ostrand (x 77,5..80), ein Versteck für `stash_school`.

## Kleine Geschichten (12, von Hand gesetzt)

Die Nummern stehen in der Skizze. Teil C baut sie aus; hier stehen Ort und Inhalt.

| Nr. | Geschichte | x, z | Inhalt |
|---|---|---|---|
| 1 | Geplünderte Apotheke | 8,2, 16 | vor m05: Regal umgekippt, Schachteln und Glas auf dem Gehweg, Tür offen |
| 2 | Autobarrikade an der Kreuzung | −8, −52,5 | zwei Autos quer über die Hauptstraße, 5 m Lücke, Sandsäcke, Schild |
| 3 | Picknick am Weiher | −70, 16,5 | Decke, Korb, Thermoskanne, Kinderrad im Gras |
| 4 | Unfall an der Schulstraße | 54, −17 | Auto um eine Laterne gewickelt, Scherben, Warndreieck |
| 5 | Notlager im Garten | 72, −32 | Zelt, Regentonne, Feuerstelle, Gemüsebeet im Garten von h11 |
| 6 | Umzug, der nie fertig wurde | 35, −51 | Transporter vor h06, Kartons und Matratze auf dem Gehweg |
| 7 | Frische Gräber | −30, 4 | drei Holzkreuze, Schaufel, Blumen auf dem Friedhof |
| 8 | Werkstatt im Hinterhof | −8, 16 | offene Garage, Werkbank, ausgeschlachtetes Auto auf Böcken |
| 9 | Schulbus am Sportplatz | 60, 37 | Schulbus-Wrack, Turnbeutel verstreut, ein Tor umgekippt |
| 10 | Flucht zum Zug | 50, 71 | Autos dicht an dicht, Koffer-Haufen am Bahnsteig-Rand |
| 11 | Gewächshaus in Scherben | 64, −74 | Kleingarten: Gewächshaus zerschlagen, Gartenzwerge, leerer Hühnerstall |
| 12 | Schlange an der Tankstelle | −62, −58,2 | vier Autos in einer Spur vor der Zapfsäule, Kanister |

Alle zwölf Punkte liegen auf freiem Boden (geprüft).

## Nachziehen

### Kisten (`Containers`)

Regel: Eine Kiste in einem Haus oder einer Landmarke zieht mit und behält ihren Platz im Gebäude (Mitte bleibt Mitte; die „freie Ecke“ der Build-5-Paare ist die hintere Ecke 1,3 m von den Wänden, weg von der Tür). Kisten im Freien bekommen einen neuen Platz an ihrer Deckung. Jedes neue Haus, jeder Laden und jede neue Villa bekommt eine feste Kiste, meist klein. Danach: 92 Kisten (80 fest, 32 klein), WeaponCase weiter nur 2, jede Zone mindestens 3.

| Kiste | Zone | x, z | Variante | wo |
|---|---|---|---|---|
| MedicalBox | Entrance | -60, -68.2 | - | gas_station |
| SupplyCrate | Entrance | -14, -72 | - | barn |
| Suitcase | Entrance | -72.5, -65.5 | - | behind the bus shelter |
| Toolbox | Entrance | -74.5, -44.8 | - | h01 |
| MedicalBox | LindenAllee | -55.8, -32.8 | - | h02 |
| DuffelBag | LindenAllee | 20, -44.8 | - | h05 |
| Suitcase | LindenAllee | -22, -3 | - | church (unchanged) |
| SupplyCrate | LindenAllee | 12.5, -25 | - | pub |
| Toolbox | LindenAllee | 26, -25.2 | - | h09 |
| Suitcase | LindenAllee | 41, -2.2 | - | h07 |
| DuffelBag | LindenAllee | 2.5, 4.5 | - | bakery |
| MedicalBox | LindenAllee | 70, -25.2 | - | h11 |
| SupplyCrate | Park | -29, 37.2 | - | h13 |
| Toolbox | Park | -58, 18 | - | park, by the pavilion |
| MedicalBox | Park | -40.5, 36.8 | - | h12 |
| SupplyCrate | Supermarket | 22, 30 | - | supermarket (+4 x) |
| DuffelBag | Supermarket | 38, 30 | - | supermarket (+4 x) |
| MedicalBox | Supermarket | 31, 36 | - | supermarket (+4 x) |
| Suitcase | Supermarket | 40, 18 | - | parking lot |
| MedicalBox | School | 58, 27.5 | - | school_main (+1.5 z) |
| SupplyCrate | School | 70, 27.5 | - | school_main (+1.5 z) |
| DuffelBag | School | 70.5, 6.5 | - | gym |
| Suitcase | School | 70.5, 14.5 | - | gym |
| WeaponCase | SunsetHeights | 31, 51 | - | villa_boss |
| DuffelBag | SunsetHeights | 12, 72 | - | villa_1 |
| WeaponCase | SunsetHeights | 36, 72 | - | villa_2 |
| SupplyCrate | SunsetHeights | -18, 72 | - | villa_w1 |
| Suitcase | LindenAllee | 3.5, -41.1 | - | h15 |
| Footlocker | LindenAllee | 6.7, -43.3 | - | h15 corner |
| MedicalBox | LindenAllee | 67.5, -45.2 | - | h17 |
| Footlocker | LindenAllee | 73.7, -43 | - | h17 corner |
| SupplyCrate | LindenAllee | 50.5, -44.8 | - | h18 |
| ScrapPile | LindenAllee | 55.7, -42 | - | h18 corner |
| DuffelBag | Park | -14.5, 37.2 | - | h19 |
| Footlocker | Park | -12.3, 40.5 | - | h19 corner |
| Suitcase | Park | -23.5, 15.8 | - | h20 |
| Footlocker | Park | -25.7, 12.6 | - | h20 corner |
| MedicalBox | Park | -1.2, 36.8 | - | h21 |
| Footlocker | Park | 4, 39.5 | - | h21 corner |
| SupplyCrate | Entrance | 5.5, -72 | - | farm_shed |
| Toolbox | Entrance | 2.5, -69.8 | - | farm_shed |
| Footlocker | Entrance | -71.5, -32.2 | - | h14 |
| Footlocker | LindenAllee | -33, -9.1 | - | h03 |
| Suitcase | LindenAllee | -19, -43.8 | - | h04 |
| Footlocker | LindenAllee | 35.5, -44.8 | - | h06 |
| Footlocker | LindenAllee | 60, -2.8 | - | h08 |
| Footlocker | LindenAllee | 56, -24.8 | - | h10 |
| DuffelBag | SunsetHeights | -66, 72 | - | villa_w2 |
| AmmoCan | LindenAllee | -4.5, -18.8 | - | sandbags on the square |
| ScrapPile | LindenAllee | 9.8, -15.5 | - | crates on the square |
| AmmoCan | Park | -55, 16.5 | - | sandbags in the park |
| AmmoCan | Supermarket | 41, 18.5 | - | sandbags on the parking lot |
| ScrapPile | Entrance | 16, -62.5 | - | wreck at the field |
| AmmoCan | LindenAllee | 2, -48 | - | sandbags in h15's front garden (unchanged) |
| ScrapPile | Park | -52.5, 27 | - | wreck in the park |
| AmmoCan | LindenAllee | 74, -9.9 | - | sandbags on the Allee |
| ScrapPile | LindenAllee | 30, -37 | - | back gardens |
| Footlocker | Park | -74.5, -11.2 | - | h22 (new) |
| Suitcase | Entrance | -57.5, -44.8 | - | h23 (new) |
| Footlocker | Entrance | -33, -45 | - | h24 (new) |
| DuffelBag | LindenAllee | -33, -32.5 | - | h25 (new) |
| Footlocker | LindenAllee | -19.5, -31.2 | - | h26 (new) |
| Suitcase | LindenAllee | 40, -25.2 | - | h27 (new) |
| Footlocker | LindenAllee | 70.5, -2.2 | - | h28 (new) |
| Toolbox | Park | -33, 15.9 | - | h29 (new) |
| Footlocker | Park | -57, -11.8 | - | h30 (new) |
| Suitcase | Park | -55, 2.5 | - | h31 (new) |
| MedicalBox | LindenAllee | 2, -25.5 | - | m01 (new) |
| Toolbox | LindenAllee | 21.5, -3.8 | - | m02 (new) |
| Footlocker | LindenAllee | 31.5, -3.8 | - | m03 (new) |
| Suitcase | LindenAllee | -7, 5.5 | - | m04 (new) |
| MedicalBox | Park | 2, 16 | - | m05 (new) |
| DuffelBag | SunsetHeights | -42, 72 | - | villa_n2 (new) |
| Footlocker | SunsetHeights | -66, 51 | - | villa_s1 (new) |
| SupplyCrate | SunsetHeights | -36, 51 | - | villa_s2 (new) |
| DuffelBag | SunsetHeights | -6, 51 | - | villa_s3 (new) |
| Footlocker | SunsetHeights | 62, 51 | - | villa_s4 (new) |
| DuffelBag | Park | -69, 27 | camp_park | camp_park |
| AmmoCan | Park | -63, 26.5 | camp_park | camp_park |
| SupplyCrate | LindenAllee | 60, -67 | camp_allotments | camp_allotments |
| AmmoCan | LindenAllee | 68, -64.5 | camp_allotments | camp_allotments |
| DuffelBag | SunsetHeights | -54, 49 | camp_villas | camp_villas |
| AmmoCan | Entrance | -52, -52.2 | block_main | block_main |
| AmmoCan | School | 66, -10 | block_allee | block_allee |
| DuffelBag | School | 46, -4 | convoy | convoy |
| Suitcase | School | 53.8, 4 | convoy | convoy |
| SupplyCrate | LindenAllee | -77.5, 1.5 | stash_pond | stash_pond |
| DuffelBag | Park | -70.5, 42 | stash_tower | stash_tower |
| SupplyCrate | LindenAllee | 78.6, -36 | stash_school | stash_school |
| DuffelBag | Park | -52.5, 41.8 | - | vignette: west breach |
| MedicalBox | School | 64.5, 5.5 | - | vignette: medic by the gym |
| Suitcase | Entrance | -33, -52 | - | vignette: traveller on the Landstrasse (unchanged) |

Die drei Toten (`Bodies`, gehören zu den letzten drei Kisten): (−50,6, 41,2, 80), (62,5, 5, 200), (−31,4, −53,3, 135). Abstand zur Kiste jeweils 1,6–3 m.

### Trupps und Wegpunkte

Anzahl bleibt (12 fest, 3 in Varianten). Patrouillen laufen nur noch auf Straßen und offenen Höfen, nicht durch Gärten: die Gartenzäune werden Hindernisse im NavMesh.

| Trupp | vorher | neu | Runde (neu) |
|---|---|---|---|
| entrance | -48, -60 | -48, -67 | Wache/Lager |
| allee_west | -30, -36 | 13, -35 | Wache/Lager |
| church | -22, -8 | -22, -8 | Wache/Lager |
| allee_east | 36, -14 | 36, -14 | 22, -14 → 44, -14 → 62, -14 |
| park | -40, 18 | -56, 20 | -52, 14 → -70, 16 → -66, 30 → -54, 36 |
| market | 24, 18 | 30, 18 | Wache/Lager |
| school | 60, 14 | 60, 12 | 57, 8 → 63, 10 → 63, 18 → 57, 18 |
| boss | 24, 61 | 31, 61.5 | Wache/Lager |
| field_houses | 10, -60 | -2, -64 | Wache/Lager |
| east_lane | 58, -44 | 56, -56 | 30, -56 → 70, -56 → 44, -64 |
| north_row | 2, 32 | -4, 26 | Wache/Lager |
| fence_watch | -36, 50 | -21.75, 40 | Wache/Lager |
| camp_park (Variante) | -24, 44 | -66, 28 | Wache/Lager |
| camp_allotments (Variante) | 60, -62 | 64, -63.5 | Wache/Lager |
| camp_villas (Variante) | -43, 66 | -51, 52 | Wache/Lager |

### Props von Hand (`Props`) und Varianten

Die Varianten-ids bleiben gleich (`camp_park`, `camp_allotments`, `camp_villas`, `block_main`, `block_allee`, `convoy`, `stash_pond`, `stash_tower`, `stash_school`). Nur ihre Teile ziehen um. Feste Deckung und Varianten-Teile, neu:

| Teil | x, z, Yaw | Variante |
|---|---|---|
| Sandbags | -6, -17, 0 | - |
| Sandbags | -7.5, -18.5, 90 | - |
| Crates_Stack | 8, -17, 20 | - |
| Sandbags | -54, 18, 30 | - |
| Wreck_Burned | -52, 30, 70 | - |
| Board_Graffiti | -11, 18, 0 | - |
| Wreck_Flipped | 38, 13, 15 | - |
| Sandbags | 40.5, 16, 90 | - |
| Barrels_Group | 44.5, 6, 0 | - |
| Sandbags | 2, -46, 0 | - |
| Wreck_Pickup | 16, -57.5, 95 | - |
| Crates_Stack | -1.5, -52, 80 | - |
| Roadblock | 52, 40, 90 | - |
| Sandbags | 54, 41, 0 | - |
| Tree_Fallen | -74, 24, 30 | - |
| Trash_Burnt | 30, -37, 0 | - |
| Wreck_Kombi | -50, 36, 160 | - |
| Sandbags | 74, -12, 90 | - |
| Campfire | -66, 27, 0 | camp_park |
| Tent_Small | -69, 31, 200 | camp_park |
| Tarp_Shelter | -63, 31, 90 | camp_park |
| Campfire | 64, -66, 0 | camp_allotments |
| Tarp_Shelter | 60, -64.5, 20 | camp_allotments |
| Sandbags | 68, -67, 0 | camp_allotments |
| Campfire | -51, 50.5, 0 | camp_villas |
| Tent_Small | -48, 49, 250 | camp_villas |
| Roadblock | -56, -54.5, 90 | block_main |
| Sandbags | -53, -51.9, 90 | block_main |
| Cones | -60, -57.5, 0 | block_main |
| Roadblock | 64, -12.5, 90 | block_allee |
| Wreck_Burned | 70, -15.5, 10 | block_allee |
| Wreck_Van | 51.5, -2, 5 | convoy |
| Wreck_Pickup | 48.5, 6, 185 | convoy |
| JerryCans | 46, 0, 0 | convoy |
| Crates_Stack | -77.5, 8, 0 | stash_pond |
| Mattress | -77.5, 4.5, 10 | stash_pond |
| Tarp_Shelter | -73, 42, 0 | stash_tower |
| Crates_Stack | 78.6, -32, 90 | stash_school |
| JerryCans | 78.6, -39.5, 0 | stash_school |

### Quest-Orte (`quests.places.json`)

Nur Koordinaten, keine Inhalte.

| Ort | vorher | neu | Grund |
|---|---|---|---|
| s_gas_station | -60, -70 | -60, -68 | – |
| s_allee | -42, -26 | 24, -14 | was house h02, now on the Allee itself |
| s_park | -34, 20 | -60, 30 | park moved west of the Kirchstrasse |
| s_schoolyard | 71, 4 | 62, 16 | – |
| s_market_office | 27, 36 | 31, 36 | supermarket +4 x |
| s_market_store | 34, 30 | 38, 30 | – |
| s_market_fridge | 18, 30 | 22, 30 | – |
| s_villa_safe | 24, 70 | 31, 51 | Captain's villa now south of the road |
| s_villa_desk | 24, 68 | 31, 53 | towards the door, which faces north now |
| s_school_office | 58, 26 | 58, 27.5 | – |
| s_gym | 71, 8 | 70.5, 10.5 | – |
| s_church | -22, -8 | -22, -8 | unchanged |
| s_fence | -18, 53 | -21.75, 42 | at breach_park, fence now z 44 |
| s_camp_entrance | -48, -60 | -48, -67 | follows squad entrance |
| s_camp_allee | -30, -36 | 13, -35 | follows squad allee_west (behind the pub) |
| s_camp_school | 60, 14 | 60, 12 | follows squad school |
| s_owl_entrance | -56, -62 | -56, -62 | unchanged |
| s_owl_allee | 10, -14 | 10, -14 | unchanged |
| s_owl_rail | -30, 74 | -30, 74 | unchanged, between villa_n2 and villa_w1 |
| s_owl_field | -24, -72 | -24, -72 | unchanged |
| s_rail_crossing | 72, 70 | 72, 70 | unchanged |
| s_drain | 74, 16 | 77.5, 16 | gym now reaches x 75 |
| s_church_tower | -22, -4 | -22, -4 | unchanged |
| s_market_roof | 30, 34 | 34, 34 | – |
| s_school_roof | 66, 26 | 66, 27.5 | – |
| s_pub | 20, -26 | 12.5, -25 | – |
| s_gatehouse | 12, 57 | 20.5, 40 | the guard shed beside the gate (GatePost) |
| s_gate_pillar | 5, 53 | 7, 43 | – |
| s_entrance_area | -50, -58 | -50, -58 | unchanged (w 50, d 40) |
| s_sunset_heights | 0, 67.5 | 0, 62.5 | d 25 -> 35 (z 45..80) |

### Zaun-Öffnungen

| id | vorher x | neu x | Anmerkung |
|---|---|---|---|
| breach_west | −53..−49,5 | gleich | z jetzt 44; Bruchweg aus dem Park führt hin, dahinter das Lager `camp_villas` |
| breach_park | −20..−16 | −23,5..−20 | am Ende des Zaunpfads |
| gate | 6..14 | 8..16 | genau auf der Marktstraße, Lieferwagen-Wrack wie heute über die halbe Breite |
| breach_east | 46..49,5 | gleich | am Ende des Ladehof-Wegs |

`FenceZ` = 44. Die Blocker, `GatePost`, `Breaches` und das Tor in `SuburbsAmbience` lesen `FenceZ` und ziehen von selbst mit.

### Feste Koordinaten außerhalb von `SuburbsLayout`

- `SuburbsDressing.Vignettes`: Wreck_Kombi (−29,5, −50) → (−27, −54,5, 95) in die Spur der Landstraße; Bicycle (61, 1,5) → (61, 5,5).
- `SuburbsDressing.Camps`, verlassene Lager: (−47, 33) → (−75, 28); (−63, −33) → (24, −70); (−43, 67,5) → (72, 52).
- `SuburbsDressing.Junk`: Billboard_Torn → (−78, −66); RoadSign_Bent (56, −6) → (55, −10); Crates_Stack (43, 36) → (44, 41,5); Tree_Fallen (−48, 0) → (−77, 52), (70, 42) → (66, 70); Scarecrow → (−36, −75) und (−44, −70); Trash_Burnt (−20, −30) → (−26, −38), (50, 22) → (53,5, 21,5). Die übrigen bleiben.
- `SuburbsDressing.Walls`: Graffiti (17, 24,97) → (21, 24,97); (57, 21,47) → (57, 22,97); (75,53, 9) → (75,03, 10,5).
- `SuburbsDressing.Park`: Spielplatz um (−59, 38): Swing_Fixed (−60, 40), Slide (−58, 36,5), Seesaw_Fixed (−61, 36), Toys_Pile (−58,5, 39,5), Bike_KidsFallen (−56,5, 41,5).
- `SuburbsDressing.IdleTruck` (34, 45) → (36, 41,5), Yaw 90.
- `SuburbsDressing.Life`: Rauch (−56, 70) → (−66, 72), (68, −24) → (70, −25), (−14, −74) → (−14, −72); Dampf Supermarkt (32, 34) → (36, 34); Ratten (−14, −68,5) → (−14, −66,5), (64, 3) → (65, 19), (−66, −12) → (−61, −3); Tauben (−7, 2,5) → (−6, −1,5); Laub-Flächen auf die neuen Patches (Acker, Park, Kleingärten, Ladehof).
- `SuburbsDressing`, Regeln: Laternen und Straßenautos rechnen ab der Fahrbahnkante (`Width / 2`), Laternen stehen im Gehweg 0,4 m vor der Außenkante, Autos parken in der Spur oder in Einfahrten statt auf dem Gehweg. Gartenzäune: Vorderkante niedrig mit Tor in der Türachse und Lücke für die Einfahrt, Seiten und Rückseite höher.
- `SuburbsAmbience.WindWheel` (−24, −77,5): bleibt, steht zwischen Acker und Hof.

### Bauen und Backen

Suburbs-Builder neu laufen lassen (Szene nur über den Builder), NavMesh, `SuburbsNavCheck`, Minimap-Bake (`MinimapBaker`).

## Laufzeiten zu den Ausgängen

Geschätzt mit einem Raster-Wegsucher (0,5 m, Häuser und Blocker als Hindernis, 0,5 m Radius). Er rechnet heute etwas kürzer als das echte NavMesh (heute: drain 44,4 s und rail 53,8 s geschätzt, die Tests im Editor sind aber grün), deshalb zählt der Vergleich:

| Ausgang | Fenster | heute (Schätzung) | Entwurf (Schätzung) |
|---|---|---|---|
| bus | 25–40 s | 115 m, 28,8 s | 116 m, 29,0 s |
| drain | 45–70 s | 178 m, 44,4 s | 186 m, 46,4 s |
| rail | 55–85 s | 215 m, 53,8 s | 217 m, 54,3 s |

Alle drei werden etwas länger, keiner kürzer. Die Fenster bleiben deshalb, wie sie sind. `rail` liegt wie heute nah an der Untergrenze. Fällt es im Editor unter 55 s, ist die kleinste Änderung: `breach_east` 4 m nach Westen (x 42..45,5) oder der Ausgang `rail` auf (76, 75).

## Tests, die sich ändern

- `SuburbsLayoutTests.EveryHouse_FitsInItsPlot`: prüft zusätzlich 1 m Abstand zur Grundstücksgrenze.
- `SuburbsLayoutTests.Roads_DoNotCutIntoPlotsOrBuildings`: Abstand `Width / 2 + Sidewalk` statt `Width / 2`, Proben alle 1 m entlang der Kanten (die Grundstücke sind jetzt länger als 14 m).
- `SuburbsLayoutTests.Plot_DoorFacesItsPoint` wird `Houses_FaceTheirStreet`: die Türmitte jedes Hauses liegt 2–5 m von der Fahrbahnkante einer Straße (Läden am Platz: zum Platz).
- Neu `SuburbsLayoutTests.MainWays_AreAtLeast4_5mWide`: entlang jeder Straße, der Kirchgasse, des Ladehof-Wegs und der Durchgänge zu `drain` und zwischen Turnhalle und Schule mindestens 2,25 m zu jedem Gebäude oder Blocker.
- Neu `MapDensityTests.Suburbs_GroundPatches_DoNotLieUnderBuildings` (wie bei Valeria).
- `MapDensityTests.Suburbs_MoreToSearchAndMoreSquads_MostlySmallFinds`: Gebäude plus Häuser von ≥ 35 auf ≥ 55, damit die Dichte nicht wieder verloren geht.
- `SuburbsSceneTests.Greybox_EveryHouse_HasItsRoofAndWallSides_AsFewRenderers`: bleibt bei höchstens 6, wenn das Fassaden-OG im Dach-Renderer steckt (es blendet ohnehin mit dem Dach aus) und die Garage in den Wand-Renderern. Sonst auf 7 anheben, mit Begründung im Commit.
- `SuburbsSceneTests.Greybox_ExitsAreInTheirTimeWindows`: Fenster bleiben, nach dem Umbau neu messen.
- Unverändert, aber mit neuen Daten: Überschneidungen, Punkte nicht im Festen, Zaun von Rand zu Rand, Leichen neben Kisten, Kisten in jedem Haus, Patrouillen auf freiem Boden, `SuburbsDressingTests` (Mindestzahlen Zäune, Laternen, Bäume, Autos).

## Risiken

1. **Draw Calls.** 58 statt 37 Gebäude, davon viele mit eigenem Cutaway. Ohne Gegenmaßnahme steigen die Draw Calls an den Messpunkten. Gegenmittel: OG in den Dach-Renderer, Garagen und Vordächer in die Chunks, Häuser hinter dem Spieler (Nord-/Ostseite weit weg) ohne Schatten. Erst messen, dann entscheiden.
2. **Zaun 11 m weiter südlich.** Sunset Heights wird größer, Stufe-3-Beute rückt näher an die Mitte. Der Captain wohnt jetzt südlich der Straße, 8 m östlich vom Tor; der Boss-Trupp bleibt auf der Straße vor seiner Tür.
3. **Gartenzäune im NavMesh** können Gärten zu Sackgassen machen. Darum gibt es zu jedem Garten ein Tor, und Patrouillen laufen nicht durch Gärten.
4. **Verdeckung:** Die Südseiten-Reihen verdecken die Gehwege dahinter. Die Kamera-Regel hält sie flach; für h20, h26, m01 und m05 braucht es den `OcclusionFader`.
5. **Laufzeit `rail`** am unteren Rand (siehe oben).
6. **Neue Hausformen** kommen erst mit Teil A. Bis dahin baut der Builder sie als Greybox (Kiste mit Türlücke), die Tests laufen trotzdem.
7. **Handgesetzte Dressing-Teile** fallen weg, wenn `TryAdd` ihren Platz für belegt hält. Nach dem Umbau die Zahl der gesetzten Teile vorher/nachher vergleichen.
