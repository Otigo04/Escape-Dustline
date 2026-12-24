# Icon-Liste Wirtschaft (Stand 20.12.2026)

Neue Items aus `docs/wirtschaft-katalog.md`, in Paketen nach Bau-Reihenfolge. 189 Item-Icons plus 18 UI-Symbole. Die vier Visiere (`scope_reddot`, `scope_2x`, `scope_4x`, `scope_thermal`) sind schon geliefert und fehlen deshalb hier.

**Dateiname = Spalte „Datei“**, genau so (Item-ID). Dann ordnet `tools/import_icons.py` sie ohne Raten zu. Ablage wie immer in `Icon Dump/ErstellteIcons/`. Ein Paket reicht, bevor die passende Phase gebaut wird; bis dahin springt ein Platzhalter ein.

## Technische Vorgaben (wie bisher)

- PNG, transparent, quadratisch, **512 x 512 px**. Motiv füllt etwa 80 %, Rand frei. Ein Icon pro Datei.
- Stil: weicher, sauberer Low-Poly-Look wie im Spiel, dunkle Kontur ca. 3 px `#1E2230`, Licht von oben links, **kein Text im Bild**, kein Hintergrundkasten. Items leicht schräg von oben (Isometrie), UI-Symbole frontal und flach.
- Palette: Dunkelblau `#1E2230` / `#2A2F45`, Orange `#F2A33A`, Gold `#F2C94C`, Kristallblau `#5CC8FF`, Grün `#5ED97B`, Rot `#D9534F`.
- Seltenheit sieht man am Rahmen im Spiel, nicht am Icon. Nur Einzigartig (Boss) bekommt ein dezentes rotes Leuchten, Baupläne eine Randfarbe.

**Gemeinsamer Vorspann für jeden Gemini-Auftrag** (einmal vor die Beschreibung kopieren):
> Erzeuge ein einzelnes Spiel-Icon, 512 x 512 Pixel, transparenter Hintergrund, im Stil eines sauberen, weichen Low-Poly-Mobile-Spiels (wie Clash of Clans, leicht abgenutzt, post-apokalyptisch aber freundlich). Dunkle Kontur von etwa 3 Pixeln in der Farbe #1E2230. Weiches Licht von oben links, leichte Schattierung, kräftige aber nicht zu gesättigte Farben. Das Motiv füllt etwa 80 Prozent der Fläche, mit freiem Rand. Kein Text, keine Buchstaben, kein Hintergrundkasten. Ansicht: Items leicht schräg von oben (Isometrie), UI-Symbole frontal und flach.

Tipp: Mehrere Icons pro Anfrage gehen schneller, wenn du Gemini ein Raster bestellst („4 Icons nebeneinander, gleicher Stil“). Ich schneide sie dann zu, wenn die Reihenfolge stimmt und du die Datei z. B. `P1-01_rusty_bolts+duct_tape+tin_can+matchbox.png` nennst.

## Übersicht

| Paket | Inhalt | Phase | Anzahl |
|---|---|---|---|
| P1 | Tauschwaren und Wertsachen | W2 | 66 |
| P2 | Komponenten | W3 | 10 |
| P3 | Essen, Medizin, Stims | W8 | 15 |
| P4 | Schusswaffen, Mods, Munition | W10 | 26 |
| P5 | Schlüssel, Karten, Baupläne, Questitems | W11 und Q | 39 |
| P6 | Granaten, Fallen, Lärm | W12 | 9 |
| P7 | Rüstung und Rucksäcke | W10 bis W12 | 16 |
| P8 | Boss-Unikate und Trophäen | W2 und W13 | 8 |
| UI | Gebäude, Systeme, Tag-Abzeichen | W2 bis W7 | 18 |

## P1: Tauschwaren und Wertsachen (W2, 66 Icons)

**Status 20.12.: geliefert und importiert (66 von 66)**, 4 Raster-Sheets, per `tools/slice_sheets.py` geschnitten, im Spiel verknüpft.

Kommen als Erstes ins Spiel. Sie liegen im Raid überall, deshalb sind sie am wichtigsten.

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `bleach.png` | Bleach Jug | Common | Weißer Plastikkanister mit Griff, blaue Kappe, ein Warnzeichen als Symbol (kein Text). | ✓ |
| `brass_lighter.png` | Brass Lighter | Common | Messing-Sturmfeuerzeug, aufgeklappt, kleine Flamme, Gravur einer Blume. | ✓ |
| `candle.png` | Candle Stub | Common | Kurzer, heruntergebrannter weißer Kerzenstummel mit Wachsnasen auf einer kleinen Blechuntertasse, kleine Flamme. | ✓ |
| `cigarettes.png` | Cigarette Pack | Common | Eine Zigarettenschachtel, rot-weiß, oben offen, drei Zigaretten schauen heraus. Wirkt wie eine kleine Währung, leicht goldener Glanz. | ✓ |
| `duct_tape.png` | Duct Tape | Common | Eine dicke silbergraue Rolle Gewebeband, ein Stück hängt lose und eingerissen herunter. | ✓ |
| `tin_can.png` | Empty Tin Can | Common | Leere, eingedellte Blechdose ohne Etikett, Deckel halb aufgebogen, matt silbern mit Rostflecken. | ✓ |
| `fertilizer.png` | Fertilizer Bag | Common | Kleiner prall gefüllter Papiersack, braun, oben umgeschlagen, ein grünes Blattsymbol als Aufdruck (kein Text). | ✓ |
| `light_bulb.png` | Light Bulb | Common | Klassische Glühbirne mit Schraubgewinde, Glas leicht staubig, Glühfaden sichtbar. | ✓ |
| `matchbox.png` | Matchbox | Common | Kleine halb geöffnete Streichholzschachtel, rote Köpfe der Hölzer sichtbar, ein Holz liegt daneben. | ✓ |
| `medical_tape.png` | Medical Tape | Common | Kleine Rolle weißes Pflasterband auf rotem Kern, Ende abgerissen. | ✓ |
| `oil_can.png` | Motor Oil | Common | Flache Metallölkanne mit langer dünner Tülle, grün lackiert, ein Öltropfen an der Spitze. | ✓ |
| `old_fuse.png` | Old Fuse | Common | Alte Keramik-Schraubsicherung, weiß-grau, mit kleinem Sichtfenster und Messingkontakt. | ✓ |
| `rubber_hose.png` | Rubber Hose | Common | Zusammengerollter schwarzer Gummischlauch mit einer messingfarbenen Schlauchschelle am Ende. | ✓ |
| `rusty_bolts.png` | Rusty Bolts | Common | Eine Handvoll rostiger Sechskantschrauben und Muttern, locker übereinander, Rost-Orange mit grauen Glanzkanten. | ✓ |
| `salt.png` | Salt Pack | Common | Kleine Papiertüte Salz, oben offen, ein paar weiße Kristalle rieseln heraus. | ✓ |
| `screwdriver_set.png` | Screwdriver Set | Common | Drei Schraubendreher mit orangen Griffen in einer kleinen Stofftasche, nebeneinander. | ✓ |
| `soap.png` | Soap Bar | Common | Ein Stück helle, abgenutzte Seife mit kleinen Schaumblasen. | ✓ |
| `toothpaste.png` | Toothpaste | Common | Zerknautschte Zahnpastatube, weiß mit blauem Streifen, Kappe offen. | ✓ |
| `vinyl_record.png` | Vinyl Record | Common | Schwarze Schallplatte, halb aus einer verblichenen Papphülle gezogen, rotes Mittelfeld. | ✓ |
| `antiseptic.png` | Antiseptic | Uncommon | Braune Glasflasche mit weißem Etikett und rotem Kreuz, Pipettenverschluss. | ✓ |
| `battery_acid.png` | Battery Acid | Uncommon | Kleine transparente Plastikflasche mit gelbgrüner Flüssigkeit und Gefahrensymbol (Totenkopf als Bild, kein Text). | ✓ |
| `battery_pack.png` | Battery Pack | Uncommon | Vier zylindrische Batterien, mit Klebeband zu einem Block gebunden, eine hat einen kleinen grünen Ladepunkt. | ✓ |
| `binoculars.png` | Broken Binoculars | Uncommon | Altes Fernglas, ein Glas gesprungen, Riemen locker, schwarz mit Messingdetails. | ✓ |
| `syringe.png` | Clean Syringe | Uncommon | Saubere Einwegspritze mit grüner Flüssigkeit, Kappe auf der Nadel, glänzend. | ✓ |
| `coffee_tin.png` | Coffee Tin | Uncommon | Runde Kaffeedose, dunkelrot mit goldenem Rand, Deckel leicht angehoben, ein paar Kaffeebohnen daneben. | ✓ |
| `copper_wire.png` | Copper Wire | Uncommon | Aufgerollter Kupferdraht, glänzendes Orange-Kupfer, ein abisoliertes Ende steht ab. | ✓ |
| `diesel_jug.png` | Diesel Jug | Uncommon | Gelber Plastikkanister mit Griff und schwarzem Ausgießer, halb voll, ein Tropfen läuft herunter. | ✓ |
| `lighter_fluid.png` | Lighter Fluid | Uncommon | Kleine Metalldose Feuerzeugbenzin mit roter Spritzkappe, gelber Streifen. | ✓ |
| `comic_book.png` | Mint Comic | Uncommon | Comicheft in Schutzhülle, bunter Einband mit Held in Pose (kein Text), Hülle glänzt. | ✓ |
| `pipe_wrench.png` | Pipe Wrench | Uncommon | Schwerer roter Rohrzangen-Schlüssel, Backen silbern, leicht abgenutzt. | ✓ |
| `raider_orders.png` | Raider Orders | Uncommon | Zerknittertes, gefaltetes Papier mit rotem Wachssiegel und einer groben Raider-Schädelzeichnung. | ✓ |
| `saline.png` | Saline Bag | Uncommon | Durchsichtiger Infusionsbeutel mit klarer Flüssigkeit und kurzem Schlauch, blaue Klemme. | ✓ |
| `saltpeter.png` | Saltpeter | Uncommon | Kleines Glas mit weißen Kristallen, Korkdeckel, leichtes Funkeln. | ✓ |
| `seed_packets.png` | Seed Packets | Uncommon | Drei bunte Saatgut-Tütchen nebeneinander, mit gemalten Karotte, Tomate und Sonnenblume (Bilder, kein Text). | ✓ |
| `sewing_kit.png` | Sewing Kit | Uncommon | Offene kleine Blechdose mit Garnrollen in Rot, Blau und Gelb, Nadeln und einem Knopf. | ✓ |
| `silver_cutlery.png` | Silver Cutlery | Uncommon | Silbernes Besteck (Gabel, Messer, Löffel) mit einer Schleife zusammengebunden. | ✓ |
| `spark_plug.png` | Spark Plug | Uncommon | Eine Zündkerze, weißer Keramikkörper, silbernes Gewinde, kleine blaue Funken an der Spitze. | ✓ |
| `sugar.png` | Sugar Sack | Uncommon | Kleiner Stoffsack, oben zugebunden, weißer Zucker rieselt an einer Ecke heraus. | ✓ |
| `car_battery.png` | Car Battery | Rare | Schwarze Autobatterie mit rotem und blauem Pol, Tragegriff, leichte Säurespuren. | ✓ |
| `circuit_board.png` | Circuit Board | Rare | Grüne Platine mit goldenen Leiterbahnen, Chips und einem kleinen Kondensator, Ecken leicht abgebrochen. | ✓ |
| `encrypted_phone.png` | Encrypted Phone | Rare | Robustes schwarzes Handy mit Gummiecken, Bildschirm zeigt ein grünes Schloss-Symbol. | ✓ |
| `fuel_canister.png` | Fuel Canister | Rare | Roter Metall-Benzinkanister im klassischen Militärstil, Kratzer, Deckel mit Bügel. | ✓ |
| `hand_drill.png` | Hand Drill | Rare | Alte Handbohrmaschine mit Kurbel, Holzgriff, Bohrer eingespannt. | ✓ |
| `whiskey.png` | Old Whiskey | Rare | Bauchige Glasflasche mit bernsteinfarbenem Whiskey, Korken, verblichenes Etikett ohne Text. | ✓ |
| `pearl_necklace.png` | Pearl Necklace | Rare | Perlenkette mit glänzenden weißen Perlen, locker gelegt, kleiner Goldverschluss. | ✓ |
| `pressure_gauge.png` | Pressure Gauge | Rare | Runder Manometer mit Messinggehäuse, weißem Zifferblatt ohne Zahlen, Nadel im roten Bereich. | ✓ |
| `propane_tank.png` | Propane Tank | Rare | Kleine weiße Propangasflasche mit Messingventil und Rostflecken unten. | ✓ |
| `transmitter.png` | Radio Transmitter | Rare | Kleines tragbares Funkgerät mit Antenne, Drehknöpfen und grünem Lämpchen. | ✓ |
| `surgical_kit.png` | Surgical Kit | Rare | Aufgeklappte Ledertasche mit Skalpell, Klemme, Schere und Nahtgarn auf rotem Futter. | ✓ |
| `thermite_powder.png` | Thermite Powder | Rare | Verschlossene Metalldose mit rotem Pulver im Sichtfenster, Flammensymbol, kleine Glut. | ✓ |
| `tin_robot.png` | Tin Robot Toy | Rare | Kleiner Blechspielzeug-Roboter mit Aufziehschlüssel im Rücken, rot und silbern, Antennen. | ✓ |
| `solar_panel.png` | Folding Solar Panel | Epic | Zusammenklappbares Solarpanel, zwei blaue Zellenflächen, Stoffrand und ein Kabel mit Stecker. | ✓ |
| `gas_analyzer.png` | Gas Analyzer | Epic | Gelbes Handmessgerät mit kleinem Display (grüne Balken), Sensorkopf und Gummiwülsten. | ✓ |
| `toolkit.png` | Mechanic Toolkit | Epic | Roter Metall-Werkzeugkasten, aufgeklappt, mit Schraubenschlüsseln, Zange und Hammer in Fächern. | ✓ |
| `military_radio.png` | Military Radio | Epic | Olivgrünes Militärfunkgerät mit Hörer am Spiralkabel, Antenne und Knöpfen, kleine Funkwellen. | ✓ |
| `nv_tube.png` | Night Vision Tube | Epic | Zylindrische Nachtsicht-Röhre, schwarz, Linse leuchtet grün. | ✓ |
| `old_painting.png` | Old Painting | Epic | Querformat-Ölgemälde in schwerem Goldrahmen, zeigt eine Landschaft mit Bergen, eine Ecke beschädigt. | ✓ |
| `defibrillator.png` | Portable Defibrillator | Epic | Tragbarer Defibrillator, roter Koffer, zwei Elektroden mit Kabeln, gelber Blitz als Symbol. | ✓ |
| `raider_ledger.png` | Raider Ledger | Epic | Dickes ledergebundenes Notizbuch mit Riemen, Seiten mit Eselsohren, roter Lesebändel. | ✓ |
| `reloading_press.png` | Reloading Press | Epic | Kleine grüne Wiederladepresse aus Gusseisen mit Hebel, davor drei Messinghülsen. | ✓ |
| `cut_diamond.png` | Cut Diamond | Legendary | Großer facettierter Diamant, funkelt hellblau-weiß, kleine Lichtsterne. | ✓ |
| `fusion_cell.png` | Fusion Cell | Legendary | Leuchtende zylindrische Energiezelle mit Metallringen, Kern pulsiert kristallblau. | ✓ |
| `gold_bar.png` | Gold Bar | Legendary | Glänzender Goldbarren mit abgeschrägten Kanten und eingeprägtem Stern, kleine Lichtreflexe. | ✓ |
| `jeweled_egg.png` | Jeweled Egg | Legendary | Verziertes Schmuck-Ei, Gold mit Emaille in Blau und Rot, ein kleiner Uhrwerk-Vogel oben drauf. | ✓ |
| `prototype_chip.png` | Prototype Chip | Legendary | Großer goldener Mikrochip auf einem kleinen Sockel, Leiterbahnen leuchten violett. | ✓ |
| `survey_drive.png` | Survey Drive | Legendary | Robuster Datenstick mit Metallhülle und Gravur einer Landkarte, kleine blaue LED. | ✓ |

## P2: Komponenten (W3, 10 Icons)

**Status 20.12.: geliefert und importiert (10 von 10)**, Raster-Sheet, Icons liegen unter `UI/Icons`, Items kommen mit W3.

Für die Werkbank.

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `fabric_roll.png` | Fabric Roll | Uncommon | Aufgerollter Stoff aus geflickten Bahnen in Braun, Grün und Blau, mit Klebeband zusammengehalten. | ✓ |
| `gun_parts.png` | Gun Parts | Uncommon | Kleiner Haufen Waffenteile: Feder, Abzug, Bolzen und ein Stift, schwarz und silbern. | ✓ |
| `gunpowder.png` | Gunpowder | Uncommon | Kleines Holzfässchen oder Beutel mit schwarzem körnigem Pulver, oben offen. | ✓ |
| `metal_plate.png` | Metal Plate | Uncommon | Flache, rechteckige gebogene Stahlplatte mit vier gebohrten Löchern, gebürstet grau. | ✓ |
| `charge_coil.png` | Charge Coil | Rare | Kupferspule auf Keramikkern mit kleinen blauen Blitzen zwischen den Windungen. | ✓ |
| `optic_lens.png` | Optic Lens | Rare | Runde geschliffene Glaslinse in Messingfassung, Lichtreflex quer darüber. | ✓ |
| `wiring_harness.png` | Wiring Harness | Rare | Bündel bunter Kabel (rot, blau, gelb) mit Steckern an beiden Enden, mit Kabelbindern geordnet. | ✓ |
| `composite_plate.png` | Composite Plate | Epic | Dunkelgraue Verbundplatte mit sichtbaren Schichten an der Kante, sechseckige Prägung. | ✓ |
| `precision_parts.png` | Precision Parts | Epic | Präzise gefräste Metallteile (Zahnrad, Lager, Hülse) auf einem kleinen Tuch, glänzend. | ✓ |
| `power_core.png` | Power Core | Legendary | Kompakter Energiekern in Metallkäfig, innen wirbelndes kristallblaues Licht. | ✓ |

## P3: Essen, Medizin, Stims (W8, 15 Icons)

**Status 20.12.: geliefert und importiert (15 von 15)**, Raster-Sheet (Reihenfolge im Sheet weicht von der Tabelle ab, IDs wurden nach Motiv zugeordnet). Items kommen mit W8.

Stims haben alle dieselbe Form (dicker Autoinjektor), nur Farbe und Symbol wechseln.

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `water_bottle.png` | Bottled Water | Common | Durchsichtige Plastikwasserflasche mit blauer Kappe, Kondenstropfen. | ✓ |
| `canned_beans.png` | Canned Beans | Common | Geöffnete Konservendose mit braunen Bohnen, Löffel steckt drin. | ✓ |
| `jerky.png` | Dried Jerky | Common | Streifen Trockenfleisch, zusammengebunden mit Schnur, dunkelrot-braun. | ✓ |
| `mre.png` | Field Ration | Uncommon | Olivgrüner Rationsbeutel aus Folie, oben aufgerissen, ein Löffel daneben. | ✓ |
| `healing_salve.png` | Healing Salve | Uncommon | Kleiner runder Blechtiegel mit grüner Salbe, Deckel daneben, ein Blatt als Symbol. | ✓ |
| `rush_soda.png` | Rush Soda | Uncommon | Getränkedose, knallorange mit Blitzsymbol (kein Text), Kondenstropfen. | ✓ |
| `antibiotics.png` | Antibiotics | Rare | Weiße Pillendose mit orangem Deckel, zwei Kapseln (halb rot, halb weiß) daneben. | ✓ |
| `combat_stim.png` | Combat Stim | Rare | Autoinjektor mit rotem Band und Faust-Symbol, rote Flüssigkeit, leicht glühend. | ✓ |
| `focus_stim.png` | Focus Stim | Rare | Autoinjektor mit blauem Band und Fadenkreuz-Symbol, blaue Flüssigkeit im Fenster. | ✓ |
| `nightshade.png` | Nightshade Drops | Rare | Kleines Tropffläschchen mit violettem Inhalt, Pipette, ein Augen-Symbol. | ✓ |
| `scav_stim.png` | Scavenger Stim | Rare | Autoinjektor (dicker Stift) mit gelbem Band und Lupen-Symbol, gelbe Flüssigkeit im Fenster. | ✓ |
| `trauma_kit.png` | Trauma Kit | Rare | Kompakte schwarze Notfalltasche mit rotem Kreuz und Klettverschlüssen, prall gefüllt. | ✓ |
| `iron_stim.png` | Iron Stim | Epic | Autoinjektor mit silbernem Band und Schild-Symbol, metallisch glänzende Flüssigkeit. | ✓ |
| `shadow_stim.png` | Shadow Stim | Epic | Autoinjektor mit schwarzem Band und Rauch-Symbol, dunkelgraue wabernde Flüssigkeit. | ✓ |
| `phoenix_shot.png` | Phoenix Shot | Legendary | Goldener Autoinjektor mit Flügel-Symbol, orange-goldene leuchtende Flüssigkeit, kleine Funken. | ✓ |

## P4: Schusswaffen, Mods, Munition (W10, 26 Icons)

**Status 20.12.: geliefert und importiert (26 von 26)**, 2 Raster-Sheets, Items kommen mit W10.

Waffen wie die bisherigen Waffen-Icons, diagonal. Die vier Visiere gibt es schon (`scope_*`).

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `ammo_bolt.png` | Crossbow Bolts | Common | Drei Armbrustbolzen mit roten Federn. | ✓ |
| `nail_gun.png` | Nail Gun | Common | Gelber Akku-Nagler mit Nagelstreifen, wie eine Pistole gehalten. | ✓ |
| `ammo_nail.png` | Nails | Common | Streifen silberner Nägel, zusammengeklebt. | ✓ |
| `padded_stock.png` | Padded Stock | Common | Gewehrschaft mit dickem gepolstertem Kolbenpolster, Holz und Leder. | ✓ |
| `soda_suppressor.png` | Soda Can Suppressor | Common | Schalldämpfer, aus einer Getränkedose und Klebeband gebastelt. | ✓ |
| `tactical_light.png` | Tactical Light | Common | Kleine schwarze Waffenlampe mit Montageschiene, heller Lichtkegel. | ✓ |
| `ammo_shell.png` | Buckshot Shells | Uncommon | Drei rote Schrotpatronen mit Messingboden. | ✓ |
| `compensator.png` | Compensator | Uncommon | Mündungsaufsatz mit seitlichen Schlitzen, gebürsteter Stahl. | ✓ |
| `extended_mag.png` | Extended Mag | Uncommon | Verlängertes Magazin, sichtbar länger als normal, schwarz. | ✓ |
| `flare_pistol.png` | Flare Pistol | Uncommon | Orange Signalpistole mit dickem Lauf, ein kleiner Funken an der Mündung. | ✓ |
| `ammo_flare.png` | Flares | Uncommon | Zwei dicke orange Signalpatronen. | ✓ |
| `laser_sight.png` | Laser Sight | Uncommon | Kleines Lasermodul mit rotem Laserstrahl. | ✓ |
| `scrap_crossbow.png` | Scrap Crossbow | Uncommon | Armbrust aus Schrott: Bogen aus Blattfedern, Schaft aus Holz und Rohr, gespannte Sehne. | ✓ |
| `service_pistol.png` | Service Pistol | Uncommon | Schlichte schwarze Dienstpistole, Seitenansicht leicht schräg. | ✓ |
| `burst_carbine.png` | Burst Carbine | Rare | Kompakter Karabiner, schwarz mit kurzem Lauf, drei kleine Mündungsblitze angedeutet. | ✓ |
| `pump_shotgun.png` | Pump Shotgun | Rare | Pumpgun mit Holzvorderschaft, schwarzer Lauf, Seitenansicht schräg. | ✓ |
| `ammo_slug.png` | Slug Shells | Rare | Drei grüne Schrotpatronen mit Flintenlaufgeschoss sichtbar. | ✓ |
| `speed_loader.png` | Speed Loader | Rare | Schnelllader für Revolver, sechs Patronen im Kreis. | ✓ |
| `suppressor.png` | Suppressor | Rare | Langer zylindrischer Schalldämpfer, mattschwarz mit Gewinde. | ✓ |
| `ammo_fuel.png` | Torch Fuel | Rare | Kleiner Druckbehälter mit Flammensymbol und Ventil. | ✓ |
| `ammo_50.png` | .50 Rounds | Epic | Drei große Patronen Kaliber .50, Messing mit schwarzer Spitze. | ✓ |
| `breacher.png` | Breacher Auto-Shotgun | Epic | Wuchtige halbautomatische Schrotflinte mit Trommelmagazin, schwarz und olivgrün. | ✓ |
| `drum_mag.png` | Drum Mag | Epic | Trommelmagazin, rund und dick, schwarz mit Sichtfenster. | ✓ |
| `dust_torch.png` | Dust Torch | Epic | Flammenwerfer aus Gasflasche und Rohren, Zündflamme an der Spitze. | ✓ |
| `gyro_stabilizer.png` | Gyro Stabilizer | Legendary | Kompakter Kreisel-Stabilisator mit drehenden Ringen, leuchtende blaue Achse. | ✓ |
| `longshot.png` | Longshot .50 | Legendary | Langes Scharfschützengewehr Kaliber .50, Zweibein ausgeklappt, großes Zielfernrohr. | ✓ |

## P5: Schlüssel, Karten, Baupläne, Questitems (W11 und Q, 39 Icons)

**Status 20.12.: geliefert und importiert (39 von 39)**, 3 Raster-Sheets. Hinweis: `q_badge` trägt das Wort „POLICE“ im Bild (Vorgabe war kein Text), bei Bedarf neu generieren. Items kommen mit W11 und Q.

Baupläne alle gleich aufgebaut: eingerollte Blaupause mit weißer Zeichnung des Items, Randfarbe nach Seltenheit. Questitems sind Dokumente und Kisten, alle ohne Seltenheits-Leuchten, nur mit dünnem gelbem Rand als Questzeichen.

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `valeria_barn_key.png` | Barn Key (Valeria) | Common | Großer rostiger Bartschlüssel mit Ring und einem kleinen Holzanhänger mit Strohhalm. | ✓ |
| `q_final_notice.png` | Final Notice | Common | Weißer Briefumschlag mit rotem Rand und einem schwarzen Ausrufezeichen, Siegel gebrochen. | ✓ |
| `q_dog_tag.png` | Guard Dog Tag | Common | Ovale Erkennungsmarke aus Metall mit gestanzter Zahlenreihe (nur Striche, keine Schrift), an einem braunen Schnürsenkel. | ✓ |
| `q_nurse_logbook.png` | Nurse's Logbook | Common | Dünnes dunkelblaues Dienstbuch mit weißem Kreuz-Symbol auf dem Einband, Eselsohren, ein Bändchen hängt heraus. | ✓ |
| `q_badge.png` | Old Police Badge | Common | Zerkratzte, leicht verbogene Dienstmarke in Schildform, Silber mit einem Stern, ein Stück Leder-Clip dahinter. | ✓ |
| `q_dispatch_crate.png` | Sealed Crate | Common | Zugenagelte Holzkiste mit Seilgriffen und einem roten Wachssiegel, drei Nägel quer, neutral und unauffällig. | ✓ |
| `q_supply_ledger.png` | Supply Ledger | Common | Schmales Geschäftsbuch mit abgewetztem braunem Leineneinband und Gummiband, Bleistift steckt im Rücken, ein Zettel ragt heraus. | ✓ |
| `bp_molotov.png` | Blueprint: Molotov | Uncommon | Eingerolltes blaues Blaupausen-Papier, weiße Linienzeichnung einer Brandflasche, Ecke mit Klebeband. | ✓ |
| `bp_crossbow.png` | Blueprint: Scrap Crossbow | Uncommon | Blaupause mit weißer Linienzeichnung einer Armbrust. | ✓ |
| `q_icon_crate.png` | Chapel Icon Crate | Uncommon | Flache Holzkiste mit Stroh, aus der eine goldgerahmte Heiligen-Ikone mit Strahlenkranz herausschaut, schwer wirkend. | ✓ |
| `valeria_chapel_key.png` | Chapel Key (Valeria) | Uncommon | Verzierter alter Messingschlüssel mit Kreuz im Griff. | ✓ |
| `industrial_locker_key.png` | Locker Room Key | Uncommon | Kleiner Spindschlüssel mit Gummikappe und Nummernplakette (nur Form, keine Zahl). | ✓ |
| `lockpick_set.png` | Lockpick Set | Uncommon | Ledertasche, aufgerollt, mit fünf Dietrichen und einem Spanner. | ✓ |
| `q_patrol_plan.png` | Patrol Plan | Uncommon | Zusammengefaltete Papierkarte mit Pfeilen und kleinen Kreisen in Rot, Reißzwecken-Löcher an den Ecken. | ✓ |
| `q_ammo_case.png` | Sealed Ammo Case | Uncommon | Olivgrüne Metallkiste mit Klappgriff und aufgemalter gelber Zahl-Markierung als Balken, Verschlüsse zu. | ✓ |
| `q_shipping_papers.png` | Shipping Papers | Uncommon | Stapel gelblicher Frachtpapiere mit Klemme, ein roter Stempelabdruck, Zahlenkolonnen als Striche angedeutet. | ✓ |
| `q_pocket_watch.png` | Signalman's Pocket Watch | Uncommon | Alte Taschenuhr aus Messing mit aufgeklapptem Deckel, stehengebliebene Zeiger, Kette mehrfach um den Deckel gewickelt. | ✓ |
| `q_smuggler_book.png` | Smuggler's Green Book | Uncommon | Kleines grünes Heft mit fleckigem Einband, Seiten voller Striche und durchgestrichener Spalten (nur Striche, keine Buchstaben). | ✓ |
| `stash_map_valeria.png` | Stash Map: Valeria | Uncommon | Zerknitterte Karte auf Papier, Dorf mit Kirche, rotes X, Kaffeefleck. | ✓ |
| `suburbs_office_key.png` | Supermarket Office Key | Uncommon | Moderner Sicherheitsschlüssel mit blauer Kunststoffkappe am Schlüsselring. | ✓ |
| `bp_ghillie.png` | Blueprint: Ghillie Poncho | Rare | Blaupause mit weißer Linienzeichnung eines Tarnumhangs. | ✓ |
| `bp_suppressor.png` | Blueprint: Suppressor | Rare | Blaupause mit weißer Linienzeichnung eines Schalldämpfers. | ✓ |
| `bp_tripwire.png` | Blueprint: Tripwire Mine | Rare | Blaupause mit weißer Linienzeichnung einer Stolperdrahtmine. | ✓ |
| `q_captain_iou.png` | Captain's IOU | Rare | Zerknittertes Papier mit großer Unterschrift-Schlaufe unten und einer Reihe kleiner Gewehr-Symbole, Eselsohr, Kaffeeflecken. | ✓ |
| `control_keycard.png` | Control Room Keycard | Rare | Plastik-Schlüsselkarte mit blauem Streifen und Chip, Ecke gesprungen. | ✓ |
| `q_cooler_box.png` | Cooler Box | Rare | Weiße Kühlbox mit blauem Deckel und Reifbelag, ein kleines Thermometer-Symbol, Eisstücke am Boden. | ✓ |
| `q_foreman_dispatch.png` | Foreman's Dispatch | Rare | Zusammengerolltes Befehlsblatt mit Schnur und einem runden Stempel in Form eines Nietenkopfes, rostrot. | ✓ |
| `suburbs_pharmacy_key.png` | Pharmacy Key | Rare | Schlüssel mit grüner Kappe und kleinem Apothekenkreuz-Anhänger. | ✓ |
| `stash_map_suburbs.png` | Stash Map: Suburbs | Rare | Karte auf der Rückseite einer Pizzakarte gezeichnet, Straßen, rotes X. | ✓ |
| `bp_assault_rig.png` | Blueprint: Assault Rig | Epic | Blaupause mit weißer Linienzeichnung eines Plattenträgers, violetter Rand (Episch). | ✓ |
| `bp_drum_mag.png` | Blueprint: Drum Mag | Epic | Blaupause mit weißer Linienzeichnung eines Trommelmagazins, violetter Rand (Episch). | ✓ |
| `q_stolen_list.png` | Ledger of Stolen Goods | Epic | Dickes schwarzes Hauptbuch mit Metallecken, daneben ein loser Zettel mit Häkchen-Spalten, Siegelwachs in Rot. | ✓ |
| `q_medical_reserve.png` | Medical Reserve Case | Epic | Weißer Metallkoffer mit rotem Kreuz und Vorhängeschloss, flach und kantig, leicht goldener Rand. | ✓ |
| `q_red_notebook.png` | Red Notebook | Epic | Kleines rotes Notizbuch mit Gummiband, Ecken abgegriffen, ein schwarzer Schmelzofen als Prägung auf dem Deckel. | ✓ |
| `stash_map_industrial.png` | Stash Map: Industrial | Epic | Blaupause-Papier mit Fabrikgrundriss, rote Kreise. | ✓ |
| `villa_safe_code.png` | Villa Safe Code | Epic | Serviette mit sechs Punkten in einer Reihe (keine Zahlen) und einem kleinen Tresorsymbol. | ✓ |
| `bp_longshot.png` | Blueprint: Longshot .50 | Legendary | Blaupause mit weißer Linienzeichnung eines Scharfschützengewehrs, goldener Rand (Legendär). | ✓ |
| `bp_mule_frame.png` | Blueprint: Mule Frame | Legendary | Blaupause mit weißer Linienzeichnung eines Tragegestells, goldener Rand (Legendär). | ✓ |
| `smelter_vault_card.png` | Smelter Vault Keycard | Legendary | Schwarze Schlüsselkarte mit goldenem Streifen, leicht glühend warm (orange Kante). | ✓ |

## P6: Granaten, Fallen, Lärm (W12, 9 Icons)

**Status 20.12.: noch offen** (9 Icons).

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `noise_maker.png` | Noise Maker | Common | Blechdose mit Kabel und kleiner Batterie, Schallwellen-Linien gehen davon aus. | |
| `bear_trap.png` | Bear Trap | Uncommon | Offene Bärenfalle aus rostigem Stahl mit gezackten Backen, Kette daran. | |
| `flashbang.png` | Flashbang | Uncommon | Zylindrische Blendgranate, schwarz mit weißem Band, Lichtstrahlen-Symbol. | |
| `molotov.png` | Molotov | Uncommon | Glasflasche mit gelblicher Flüssigkeit, brennender Stofffetzen im Hals. | |
| `smoke_grenade.png` | Smoke Grenade | Uncommon | Zylindrische Rauchgranate, grau mit grünem Band, kleine Rauchwolke oben. | |
| `sticky_bomb.png` | Sticky Bomb | Rare | Kleiner Sprengsatz, mit Klebeband umwickelt, rote blinkende Lampe, klebrige Masse unten. | |
| `tripwire_mine.png` | Tripwire Mine | Rare | Kleine Mine auf Stelzen mit gespanntem dünnem Draht, rotes Lämpchen. | |
| `cluster_grenade.png` | Cluster Grenade | Epic | Große Granate, die aus fünf kleinen Granaten zusammengesetzt ist, olivgrün mit gelben Streifen. | |
| `mortar_beacon.png` | Mortar Beacon | Legendary | Kleiner Peilsender mit Antenne und rotem Blinklicht, darüber drei angedeutete fallende Granaten. | |

## P7: Rüstung und Rucksäcke (W10 bis W12, 16 Icons)

**Status 20.12.: noch offen** (16 Icons).

Wie die bisherigen Rüstungs-Icons.

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `padded_jacket.png` | Padded Jacket | Common | Dick gefütterte Steppjacke in Olivgrün mit Flicken. | |
| `sling_bag.png` | Sling Bag | Common | Kleine Umhängetasche mit einem Gurt, braunes Canvas. | |
| `sneakers.png` | Sneakers | Common | Ausgetretene Turnschuhe, weiß mit rotem Streifen, Schnürsenkel offen. | |
| `biker_helmet.png` | Biker Helmet | Uncommon | Motorradhelm in Mattschwarz mit Aufklebern und getöntem Visier. | |
| `kevlar_vest.png` | Kevlar Vest | Uncommon | Schwarze Schutzweste mit Klettfeldern und Flicken, Polizei-Stil ohne Text. | |
| `gas_mask.png` | Gas Mask | Rare | Gasmaske mit zwei runden Gläsern und einem Filter vorne, schwarz-grau. | |
| `ghillie_poncho.png` | Ghillie Poncho | Rare | Tarnumhang aus Stofffetzen und Blättern in Grün und Braun, buschig. | |
| `silent_soles.png` | Silent Soles | Rare | Stiefel, deren Sohlen mit grauem Filz umwickelt sind, Schnüre fest. | |
| `tactical_pack.png` | Tactical Pack | Rare | Taktischer Rucksack mit Schlaufenreihen, Hüftgurt, Grau-Oliv. | |
| `assault_rig.png` | Assault Rig | Epic | Plattenträger mit vielen Taschen und Magazinen, olivgrün, schwer beladen. | |
| `military_ruck.png` | Military Ruck | Epic | Großer Militärrucksack mit Außentaschen, Schlafsack obenauf geschnallt. | |
| `night_ops_helmet.png` | Night Ops Helmet | Epic | Taktischer Helm mit hochgeklapptem Nachtsichtgerät, Linsen leuchten grün. | |
| `exo_greaves.png` | Exo Greaves | Legendary | Mechanische Beinschienen mit Servos, Kolben und kleinen blauen Lichtern. | |
| `juggernaut_helm.png` | Juggernaut Helmet | Legendary | Massiver geschlossener Stahlhelm mit schmalem Sehschlitz und Nieten. | |
| `juggernaut_suit.png` | Juggernaut Suit | Legendary | Sehr schwerer Schutzanzug aus dicken Stahlplatten über Stoff, wuchtige Schultern. | |
| `mule_frame.png` | Mule Frame | Legendary | Tragegestell aus Metallrohr, beladen mit Kisten und Säcken, festgezurrt. | |

## P8: Boss-Unikate und Trophäen (W2 und W13, 8 Icons)

**Status 20.12.: noch offen** (8 Icons).

Einzigartig: dezentes rotes Leuchten am Rand, wirken wertvoll und bedrohlich.

| Datei | Item | Seltenheit | Beschreibung für Gemini | DONE |
|---|---|---|---|---|
| `captain_burst.png` | Captain's Burst Rifle | Unique | Sturmgewehr mit gravierten Goldverzierungen und Wappen am Schaft, roter Schimmer (Einzigartig). | |
| `captain_signet.png` | Captain's Signet | Unique | Schwerer Siegelring mit Wappen (Faust auf Schild), Gold und Schwarz, roter Schimmer (Einzigartig). | |
| `foreman_key.png` | Foreman's Master Key | Unique | Großer altmodischer Generalschlüssel aus Stahl mit Zahnrad als Griff, rot glühende Kante (Einzigartig). | |
| `rivet_cannon.png` | Foreman's Rivet Cannon | Unique | Schwere Nietkanone aus Industrieteilen, Druckluftflasche, glühende Niete in der Mündung, roter Schimmer (Einzigartig). | |
| `welding_mask.png` | Foreman's Welding Mask | Unique | Schweißermaske aus Stahl, dunkles Sichtglas, Brandspuren, roter Schimmer (Einzigartig). | |
| `warlord_crown.png` | Warlord's Crown | Unique | Grobe Krone, aus Radkappen, Schrauben und Zähnen zusammengeschweißt, rot glühende Schweißnähte. Rotes Leuchten (Einzigartig). | |
| `warlord_moonshine.png` | Warlord's Moonshine | Unique | Verbeulte Metallflasche, aus Motorteilen geschweißt, Korken mit Draht, roter Schimmer (Einzigartig). | |
| `warlord_scattergun.png` | Warlord's Scattergun | Unique | Abgesägte Schrotflinte aus Schrott, Lauf mit Draht umwickelt, Schrauben und Glassplitter in der Trommel, roter Schimmer (Einzigartig). | |

## UI: Gebäude, Systeme, Tag-Abzeichen (18)

**Status 20.12.: noch offen** (18 Symbole).

Tag-Abzeichen als 256 x 256 reicht, alle gleich groß und rund.

| Datei | Beschreibung für Gemini | DONE |
|---|---|---|
| `bld_workbench.png` | Gebäude-Icon wie die anderen Gebäude: offene Holzwerkstatt mit Werkbank, Schraubstock, Werkzeugwand, kleine Lampe. Isometrisch. | |
| `ui_swap_board.png` | UI-Symbol, frontal: Holzbrett mit drei kleinen Kisten links, Pfeil, eine größere goldene Kiste rechts. | |
| `ui_caravan.png` | UI-Symbol, frontal: Planwagen mit Stoffdach, von einem Ochsen gezogen, Staubwolke. Orange und Braun. | |
| `ui_collection.png` | UI-Symbol, frontal: Regal mit drei Fächern, zwei gefüllt (Uhr, Ring), eins leer mit gestricheltem Umriss. | |
| `ui_daily_demand.png` | UI-Symbol, frontal: Kreidetafel-Schild mit nach oben zeigendem grünem Pfeil und Münze. | |
| `ui_uses.png` | UI-Symbol, frontal: Schlüssel mit kleinem Kreis-Zähler daneben (Ring halb gefüllt). | |
| `ui_learn.png` | UI-Symbol, frontal: aufgerollte Blaupause mit grünem Haken. | |
| `ui_dismantle.png` | UI-Symbol, frontal: Schraubenschlüssel und Hammer gekreuzt über einem zerbrochenen Zahnrad. | |
| `ui_prefix.png` | UI-Symbol, frontal: kleiner Stern mit Funken, goldener Rand. | |
| `tag_tools.png` | Kleines rundes Abzeichen, frontal: Schraubenschlüssel. Kupferbraun. | |
| `tag_electric.png` | Kleines rundes Abzeichen: Blitz. Kristallblau. | |
| `tag_chemical.png` | Kleines rundes Abzeichen: Reagenzglas. Hellgrün. | |
| `tag_medical.png` | Kleines rundes Abzeichen: Kreuz. Hellrot. | |
| `tag_household.png` | Kleines rundes Abzeichen: Tasse. Sandfarben. | |
| `tag_fuel.png` | Kleines rundes Abzeichen: Tropfen mit Flamme. Orange. | |
| `tag_valuable.png` | Kleines rundes Abzeichen: Edelstein. Gold. | |
| `tag_intel.png` | Kleines rundes Abzeichen: Auge auf Papier. Violett. | |
| `tag_trophy.png` | Kleines rundes Abzeichen: Schädel mit Krone. Rot. | |
