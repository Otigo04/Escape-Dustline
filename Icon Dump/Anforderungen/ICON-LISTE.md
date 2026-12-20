# Icon-Liste für Escape Dustline (Stand 19.12.2026, spät)

> Neue Wirtschafts-Items (171 Icons in Paketen): siehe `ICON-LISTE-WIRTSCHAFT.md` im selben Ordner.

## GELIEFERT UND EINGEBAUT (19.12.)

Aus dem Dump von heute Nachmittag ist alles drin und benannt: `act_search`, `act_barter`, `ui_lock`, `act_sort`, `act_drop`, `act_pickup`, die fünf `cat_*` (Shop-Kacheln), die drei Händlerstände (`bld_*_dealer`), die vier Händler-Porträts (`Resources/Portraits`), die fünf Quest-Symbole, `ui_upgrade`, `ui_build_time`, `bld_builder_house`, `ui_level_pip_on/off`, sechs neue Rüstungsteile, neun Munitionsbilder (plain, AP, HP für Pistole, Gewehr und Energie) und vier Visiere (`scope_*`). Dateien ohne Namen im Dump (zum Beispiel `2451231.png`, `4123.png`, `Slice-12.png`) sind leer und wurden ignoriert.

Noch nicht im Spiel benutzt, weil das System dazu fehlt: `ui_upgrade`, `ui_build_time`, `ui_level_pip_*` (Gebäude-Stufen), `bld_builder_house` (Bauarbeiterhaus), `scope_*` (Visiere). Sie liegen bereit in `Resources/Icons`.

**Bitte beim nächsten Mal einen sprechenden Dateinamen geben** (zum Beispiel `riot_helmet.png`): ich musste alles nach dem Bild zuordnen. Die Zuordnung steht oben, korrigiere mich, wenn ein Bild falsch benannt wurde.

## Noch offen (kurz)

- `quest_bodies.png` (Hand durchsucht eine Jackentasche), `quest_grenade.png`, `quest_loot.png` (Münzsack mit Pfeil nach oben): die drei Aufgabenarten benutzen bisher Ersatzsymbole.
- `crate_medic`, `crate_armory`, `crate_plate`, `crate_outfit`, `crate_treasure` als gemalte Versionen (die jetzigen kommen aus Blender).
- `bg_raid_select.png` und `map_valeria|suburbs|industrial.png` (siehe `UI-ANFORDERUNGEN.md`).
- Gemalte Raster, Preisschild, Mengen-Knöpfe und der Rest aus `UI-ANFORDERUNGEN.md`.
- Ob die Visiere ein Spielsystem bekommen sollen (weiter sehen), sag mir.

---

## Technische Vorgaben (wie bisher)

- PNG, transparent, quadratisch, **512 x 512 px**. Motiv füllt etwa 80 %, Rand frei. Ein Icon pro Datei.
- Ablage: `Icon Dump/ErstellteIcons/<datei>.png`.
- Stil: weicher, sauberer Low-Poly-Look wie im Spiel, dunkle Kontur ca. 3 px `#1E2230`, Licht von oben links, **kein Text im Bild**, kein Hintergrundkasten. Items leicht schräg von oben (Isometrie), UI-Symbole frontal und flach. Alle Icons einer Gruppe müssen gleich aussehen.
- Palette: Dunkelblau `#1E2230` / `#2A2F45`, Orange `#F2A33A`, Gold `#F2C94C`, Kristallblau `#5CC8FF`, Grün `#5ED97B`, Rot `#D9534F`.

**Gemeinsamer Vorspann für jeden Gemini-Auftrag** (einmal vor die Beschreibung kopieren):
> Erzeuge ein einzelnes Spiel-Icon, 512 x 512 Pixel, transparenter Hintergrund, im Stil eines sauberen, weichen Low-Poly-Mobile-Spiels (wie Clash of Clans, leicht abgenutzt, post-apokalyptisch aber freundlich). Dunkle Kontur von etwa 3 Pixeln in der Farbe #1E2230. Weiches Licht von oben links, leichte Schattierung, kräftige aber nicht zu gesättigte Farben. Das Motiv füllt etwa 80 Prozent der Fläche, mit freiem Rand. Kein Text, keine Buchstaben, kein Hintergrundkasten. Ansicht: Items leicht schräg von oben (Isometrie), UI-Symbole frontal und flach.

---

## P1: fehlt jetzt, im Spiel schon eingebaut (springt auf Ersatz ein)

| Datei | Beschreibung | DONE
|---|---|
| `act_search.png` | UI-Symbol, frontal. Eine Hand greift von oben in eine offene Holzkiste, ein kleiner goldener Funke steigt auf. Orange und Gold. Steht auf dem orangen „Search“-Knopf (jetzt springt eine Kiste ein). |
| `act_barter.png` | UI-Symbol, frontal. Zwei geschwungene Pfeile im Kreis (Tausch), links ein kleines Zahnrad, rechts ein kleiner Kristall oder eine Münze. Gold auf Dunkelblau. Kennzeichnet Tauschgeschäfte beim Händler (Barter). |
| `ui_lock.png` | UI-Symbol, frontal. Geschlossenes Vorhängeschloss, grau-silbern mit goldenem Bügelrand. Für noch gesperrte Händlerangebote („Level 2“). |
| `act_sort.png` | UI-Symbol, frontal. Drei waagerechte Balken untereinander, oben kurz, unten lang, rechts ein kleiner Pfeil nach unten. Orange. Für den „Sort“-Knopf im Lager. |
| `act_drop.png` | UI-Symbol, frontal. Eine Hand lässt einen kleinen Rucksack fallen, ein Pfeil zeigt nach unten auf einen Strich (Boden). Orange. Für „Drop“ im Raid. |
| `act_pickup.png` | UI-Symbol, frontal. Eine Hand hebt einen kleinen Rucksack vom Boden, Pfeil nach oben. Grün. Für „Pick up“. |

## P1: Händler (damit sie wie echte Händler wirken)

Die Köpfe der Händler werden bisher aus dem 3D-Modell fotografiert. Wenn du gemalte Porträts willst, ersetzen diese Dateien die Fotos (sonst nichts tun).

| Datei | Beschreibung | DONE
|---|---|
| `portrait_weapon_dealer.png` | Brustbild, 512 x 512, Hintergrund transparent. Kantiger Mann, Irokesenschnitt, Schürze, verschränkte Arme, ein Gewehr über der Schulter. Low-Poly-Gesicht passend zu den Spielfiguren (blockiger Kopf, kleine schwarze Augen). |
| `portrait_armor_dealer.png` | Brustbild. Bulliger Mann mit Helm, Bart und Weste voller Taschen, hält eine Schulterplatte. |
| `portrait_scrap_dealer.png` | Brustbild. Schlanke Frau mit langem Haar und Schweißerbrille auf der Stirn, Schürze, hält ein Zahnrad. |
| `portrait_quartermaster.png` | Brustbild. Mann mit Cap, grünem Oberteil und Schürze, ein Klemmbrett in der Hand. |
| `bld_weapon_dealer.png`, `bld_armor_dealer.png`, `bld_scrap_dealer.png` | Isometrische Händlerstände wie die jetzigen Blender-Bilder, nur gemalt: Weapon Dealer mit dunkelgrau-rotem Dach und Waffenregalen, Armor Dealer mit blau-weißem Dach und Puppen mit Westen, Scrap Dealer mit blau-grünem Dach und Schrotthaufen samt Waage. (Optional, die Blender-Bilder gehen schon.) |

## P1: Shop-Kategorien (große Kacheln, jetzt benutzt der Shop Gebäude-Icons als Ersatz) DONE

Jeweils eine kleine Szene, isometrisch, 512 x 512, füllt die Fläche stärker (ca. 90 %).

| Datei | Beschreibung |
|---|---|
| `cat_buildings.png` | Kleine Gruppe: Lagerzelt, Schmiede mit Schornstein und ein Spind nebeneinander. |
| `cat_trading.png` | Händlerstand mit gestreiftem Dach, davor Münzstapel und eine Kiste. |
| `cat_defense.png` | Sandsackwall mit einem Stück Zaun und einem Scheinwerfer. |
| `cat_decorations.png` | Lagerfeuer mit zwei Baumstämmen als Sitze, ein Bannerfähnchen, ein kleiner Baum im Topf. |
| `cat_crates.png` | Drei Kisten verschiedener Größe (blau, golden, rot) mit leuchtenden Kristallen obendrauf. |

## P2: Händler-Aufträge und Basis-Ausbau (Systeme sind geplant, Daten stehen) DONE

| Datei | Beschreibung |
|---|---|
| `quest_extract.png` | UI-Symbol: Rucksack, der in grünen Rauch läuft (Extraktion). |
| `quest_search.png` | UI-Symbol: Kiste mit Lupe. |
| `quest_kill.png` | UI-Symbol: Fadenkreuz über einem Totenkopf-losen, einfachen Helm (kein Blut). |
| `quest_boss.png` | UI-Symbol: Krone auf einem dicken Helm, goldener Rand. |
| `quest_handin.png` | UI-Symbol: Hand reicht eine Kiste weiter, Pfeil nach rechts. |
| `ui_upgrade.png` | UI-Symbol: Dicker grüner Pfeil nach oben über einem Hammer. Für „Gebäude upgraden“. |
| `ui_build_time.png` | UI-Symbol: Sanduhr mit goldenem Sand und kleinem Hammer davor. |
| `bld_builder_house.png` | Isometrisch, ca. 4 x 3 Felder: kleines Bauarbeiterhaus mit Holzgerüst, Zementsack, Schubkarre, gelber Helm auf dem Dach. |
| `ui_level_pip.png` | 128 x 128: kleiner runder Punkt mit goldenem Rand. Leer (dunkel) und gefüllt (gold): bitte zwei Dateien `ui_level_pip_off.png`, `ui_level_pip_on.png`. Für Gebäude-Stufen 1 bis 5. |

## P2: Munition und Zubehör (Tarkov-Stil, kommt als Nächstes) DONE

Munition nach Kaliber und Güte. Grau = Standard, grün = ungewöhnlich, blau = selten (Rahmenfarbe macht das Spiel, das Icon trägt die Farbe auf der Schachtel).

| Datei | Beschreibung |
|---|---|
| `ammo_pistol_std.png`, `ammo_pistol_ap.png`, `ammo_pistol_hp.png` | Schachtel mit Pistolenpatronen (kurz, goldene Hülsen). Standard grau, AP (panzerbrechend) grün mit schwarzer Spitze, HP (Hohlspitz) blau mit rotem Band. |
| `ammo_rifle_std.png`, `ammo_rifle_ap.png`, `ammo_rifle_hp.png` | Wie oben, längere Gewehrpatronen. |
| `ammo_energy_std.png`, `ammo_energy_ap.png`, `ammo_energy_hp.png` | Energiezellen: kleine Batterien mit blauem Glühen, drei Stärken (ein, zwei, drei Leuchtstreifen). |
| `scope_reddot.png`, `scope_2x.png`, `scope_4x.png`, `scope_thermal.png` | Visiere, schräg von oben, grauschwarzes Gehäuse. Reflexvisier mit rotem Punkt, kurzes 2x, langes 4x, Wärmebild mit orange leuchtender Linse. |

## P3: später

| Datei | Beschreibung |
|---|---|
| `item_key.png` | Rostiger Schlüssel mit orangem Anhänger (für abgeschlossene Räume). |
| `item_map.png` | Gefaltete Karte mit rotem X. |
| `ui_cooldown_ring.png` | Dünner Ring, hell, für Abklingzeiten (wird eingefärbt). |
| `fx_smoke_green.png` | 512 x 512, weiche grüne Rauchwolke für die Extraktionsfackel (nur als Textur). |

---

## NEU 19.12. (abends): Händler-Waren, Crates, Questlines

### Neue Rüstung (die Händler verkaufen sie schon, sie benutzt noch die Bilder der alten Rüstung)

Ablage `Icon Dump/ErstellteIcons/`, Dateiname = Item-Name. Items stehen leicht schräg von oben, einzeln, 512 x 512. Je höher die Stufe, desto aufwendiger, mehr Metall, mehr Zierde.

| Datei | Beschreibung |
|---|---|
| `raider_helmet.png` | Ein Motorradhelm in matt Schwarz mit rotem Streifen und Kratzern, kleiner Riss im Visier. Uncommon. |
| `riot_helmet.png` | Bereitschaftshelm: dunkelblau, dickes durchsichtiges Visier, Nackenschutz. Rare. |
| `plate_carrier.png` | Olivgrüne Trageweste mit zwei sichtbaren Stahlplatten vorn, Taschen am Gürtel. Rare. |
| `warlord_plate.png` | Schwere schwarze Rüstung aus Altmetall mit goldenen Nieten, Schulterplatten, ein Schädel-Emblem in Rost-Rot. Epic. |
| `runner_boots.png` | Leichte braune Stiefel mit gelben Schnürsenkeln und dünner Sohle, sportlich. Uncommon. |
| `heavy_boots.png` | Schwere graue Stiefel mit Stahlkappen und Metallschnallen. Rare. |

### Crates (Blender-Icons sind eingebaut, gemalte Versionen ersetzen sie)

Eine Truhe, schräg von oben, geschlossen, 512 x 512, Motiv füllt 90 %, Ablage `Icon Dump/ErstellteIcons/`.

| Datei | Beschreibung |
|---|---|
| `crate_medic.png` | Weiße Truhe mit grünen Bändern, großem rotem Kreuz vorn. |
| `crate_armory.png` | Olivgrüne Waffenkiste mit schwarzen Bändern, zwei gelben Streifen vorn, ein Gewehrlauf ragt seitlich heraus. |
| `crate_plate.png` | Graue Stahltruhe mit Nietenreihe, schwere dunkle Bänder, orange Schloss. |
| `crate_outfit.png` | Lila Truhe mit goldenen Bändern, türkisfarbene Schleife obendrauf, ein Hut schaut aus dem Deckelspalt. |
| `crate_treasure.png` | Goldene Schatztruhe, offen genug, dass Münzen und bunte Edelsteine oben herausquellen. |

### Händler-Questlines (kein Icon nötig, aber Wünsche)

- Die Aufgaben der Händler (Extract, Crates durchsuchen, Gegner, Raider, Boss, Leichen, Granaten, Beutewert, Abgabe) zeigen bisher nur Text. Wenn du magst: `quest_extract`, `quest_search`, `quest_kill`, `quest_boss`, `quest_handin` (siehe P2 oben) plus `quest_bodies.png` (Hand durchsucht eine Jackentasche), `quest_grenade.png` (Granate mit Sternchen), `quest_loot.png` (Münzsack mit Pfeil nach oben).
