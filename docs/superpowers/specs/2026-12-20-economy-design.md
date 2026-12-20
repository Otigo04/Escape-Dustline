# Spec: Wirtschaftssystem (Tauschwaren, Veredelung, Händler 2.0)

Stand: 2026-12-20. Auftrag von Orhan: außerhalb der Quests ein durchdachtes, modulares, vielfältiges und mehrstufiges Wirtschaftssystem mit Items, Tauschwaren und den Seltenheitsstufen aus dem GDD, dazu ein Artifact zum Durchklicken: https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat, Daten identisch mit diesem Dokument).

Alle Zahlen sind Vorschläge von Claude und Platzhalter bis zum Balancing. Namen im Spiel sind englisch, dieses Dokument ist deutsch. Die Quests und Händler-Ränge aus `TraderRanks.cs` bleiben, wie sie sind. Das System hängt sich nur an die Ränge an (Stufe schaltet Deals frei).

## 1. Befund: was heute da ist

- 47 Items in `ScriptableObjects/Items`, 6 Kategorien, 6 Seltenheitsstufen (GDD-Farben in `Rarity.cs`).
- Barter ist im Code fertig (`TradeOffer`, `BarterDeal`, `TradeService.BuyOffer`, `MaxDeals`), es gibt 13 Deals aus `TraderContentBuilder`. Bezahlt wird nur mit Rohstoffen und den drei Wertsachen. Eigene Tauschwaren gibt es nicht.
- **Werte-Inversion:** Silver Locket (Uncommon) bringt 60, Old Watch (Rare) nur 40.
- **Aufschlag schwankt stark:** Waffen kosten beim Händler etwa 3× ihren Verkaufswert, Rüstung 7× bis 9× (Work Helmet 20 → 180).
- **9 von 13 bestehenden Barter-Deals drucken Geld:** Die Waren sind weniger wert als das, was man für das Ergebnis beim Händler bekommt. Beispiel: Grinder LMG für 2 Gold Ring und 10 Metal (Warenwert 570, mit den neuen Ring-Preisen), Verkauf des Grinder 900. Man tauscht, verkauft und hat 330 Münzen mehr. Das gilt schon mit den alten Preisen.
- Die Menüs `Build Combat Content` und `Build Traders` schreiben Preise und Deals neu. Neue Werte müssen deshalb in den Buildern stehen, nicht nur in den Assets.

## 2. Das Stufenmodell

Jedes Item hat genau einen Platz in dieser Kette. Die Kette ist der Kern des Systems: Funde aus dem Raid werden über Stufen zu Ausrüstung, und Ausrüstung lässt sich wieder zerlegen.

| Stufe | Was | Woher | Wohin |
| --- | --- | --- | --- |
| 0 Fund | alles, was im Raid liegt | Container, Leichen, Bosse | Lager |
| 1 Rohstoff und Tauschware | Scrap, Cloth, Metal, Electronics, 32 Tauschwaren | Fund, Händler, Tauschbrett, Zerlegen | Verkauf, Barter, Werkbank, Sammlungen |
| 2 Komponente | 7 Bauteile (Metal Plate bis Power Core) | nur Werkbank | Schmieden, Barter |
| 3 Produkt | Waffen, Rüstung, Rucksäcke, Munition, Medizin | Schmieden, Händler, Barter, Fund | Ausrüsten, Verkauf, Zerlegen |
| 4 Prestige | Legendary und Unique | Bosse, Karawane, Sammlungen | Top-Deals, dauerhafte Boni |

Rückwärts geht es über **Zerlegen** (Stufe 3 oder 2 → Stufe 1). Seitwärts geht es über das **Tauschbrett** (3 gleiche Stufe → 1 nächste Stufe).

Regel für jede Stufe: Veredeln lohnt sich nur zum Benutzen, nie zum Verkaufen. Eine Komponente bringt beim Händler höchstens so viel wie ihre Zutaten plus Gebühr. Sonst entsteht eine Geldschleife.

## 3. Seltenheit und Wertformel

| Stufe | Name (Spiel) | Farbe | Basiswert B | Anteil GDD |
| --- | --- | --- | --- | --- |
| 1 | Gewöhnlich (Common) | #9e9e9e | 6 | 47 % |
| 2 | Ungewöhnlich (Uncommon) | #4ccc4c | 18 | 25 % |
| 3 | Selten (Rare) | #4080f2 | 55 | 15 % |
| 4 | Episch (Epic) | #a64dd9 | 160 | 8 % |
| 5 | Legendär (Legendary) | #ffc733 | 480 | 4 % |
| 6 | Einzigartig (Unique) | #e63333 | 1400 | 1 % |

Verkaufswert = Basiswert B der Seltenheit × Kategorie-Faktor K × Item-Faktor (0,5 bis 2,0). Jede Stufe ist etwa 3× so viel wert wie die vorige. Die bestehenden Items passen fast alle schon in diese Formel (Ausnahme: die Startpistole, absichtlich billig). Für neue Items gibt die Formel den Startwert, der Item-Faktor bildet Nützlichkeit und Größe ab.

## 4. Kategorien und Tags

| Kategorie | Enum | Faktor K | Händler-Aufschlag | Status |
| --- | --- | --- | --- | --- |
| Verbrauchsgut | `Consumable` | 0.6 | 2.5× | ist |
| Rohstoff | `Material` | 0.3 | 3× | ist |
| Wertsache | `Valuable` | 1.5 | nicht käuflich | ist |
| Ausrüstung | `Equipment` | 4 | 3.5× | ist |
| Munition | `Ammo` | 0.03 | nicht käuflich | ist |
| Wurfwaffe | `Throwable` | 0.6 | 4× | ist |
| Tauschware | `Barter` | 1 | 3× | **neu** |
| Komponente | `Component` | 1 | nicht käuflich | **neu** |

`Barter` und `Component` kommen **ans Ende** von `ItemCategory` (Werte 6 und 7). Unity speichert Enums als Zahl, so bleiben alle Assets und Spielstände gültig.

Neu ist ein `[Flags]`-Enum `ItemTag` am `ItemDefinition`. Tags steuern, welcher Händler etwas lieber kauft, wo etwas im Raid liegt, was das Tauschbrett zusammenwürfelt und was in eine Sammlung gehört. Tags: `Tools` (Werkzeug), `Electric` (Elektrik), `Chemical` (Chemie), `Medical` (Medizin), `Household` (Haushalt), `Fuel` (Treibstoff), `Valuable` (Wertsache), `Intel` (Info), `Trophy` (Trophäe).

## 5. Neue und geänderte Items (40 neu)

### 5.1 Tauschwaren

Tauschwaren haben drei Zwecke: Verkaufen, Barter, Werkbank. Zigaretten sind die Lagerwährung: fast jeder Händler nimmt sie im Barter.

| Item | id | Seltenheit | Tags | Größe | Stapel | Verkauf | Kauf |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Empty Tin Can | `tin_can` | Common | Haushalt | 1x1 | 20 | 3 | – |
| Rusty Bolts | `rusty_bolts` | Common | Werkzeug | 1x1 | 20 | 4 | 12 |
| Candle Stub | `candle` | Common | Haushalt | 1x1 | 10 | 4 | – |
| Matchbox | `matchbox` | Common | Haushalt, Treibstoff | 1x1 | 10 | 5 | 15 |
| Rubber Hose | `rubber_hose` | Common | Werkzeug | 1x2 | 5 | 6 | 18 |
| Duct Tape | `duct_tape` | Common | Werkzeug, Haushalt | 1x1 | 10 | 7 | 21 |
| Fertilizer Bag | `fertilizer` | Common | Chemie | 1x2 | 5 | 8 | 24 |
| Cigarette Pack | `cigarettes` | Common | Wertsache, Haushalt | 1x1 | 20 | 9 | 30 |
| Spark Plug | `spark_plug` | Uncommon | Werkzeug, Treibstoff | 1x1 | 10 | 14 | – |
| Lighter Fluid | `lighter_fluid` | Uncommon | Treibstoff, Chemie | 1x1 | 5 | 15 | – |
| Copper Wire | `copper_wire` | Uncommon | Elektrik | 1x1 | 10 | 16 | – |
| Battery Pack | `battery_pack` | Uncommon | Elektrik | 1x1 | 10 | 18 | – |
| Sewing Kit | `sewing_kit` | Uncommon | Haushalt, Werkzeug | 1x1 | 5 | 18 | – |
| Antiseptic | `antiseptic` | Uncommon | Medizin, Chemie | 1x1 | 5 | 20 | – |
| Coffee Tin | `coffee_tin` | Uncommon | Haushalt | 1x1 | 5 | 24 | – |
| Pressure Gauge | `pressure_gauge` | Rare | Werkzeug | 1x1 | 5 | 48 | – |
| Circuit Board | `circuit_board` | Rare | Elektrik | 1x1 | 5 | 55 | – |
| Old Whiskey | `whiskey` | Rare | Haushalt, Wertsache | 1x2 | 2 | 60 | – |
| Fuel Canister | `fuel_canister` | Rare | Treibstoff | 2x2 | 1 | 70 | – |
| Surgical Kit | `surgical_kit` | Rare | Medizin | 2x1 | 1 | 75 | – |
| Car Battery | `car_battery` | Rare | Elektrik | 2x2 | 1 | 80 | – |
| Raider Ledger | `raider_ledger` | Epic | Info | 1x1 | 3 | 150 | – |
| Gas Analyzer | `gas_analyzer` | Epic | Elektrik, Chemie | 1x2 | 1 | 180 | – |
| Reloading Press | `reloading_press` | Epic | Werkzeug | 2x2 | 1 | 200 | – |
| Military Radio | `military_radio` | Epic | Elektrik, Info | 2x2 | 1 | 220 | – |
| Night Vision Tube | `nv_tube` | Epic | Elektrik | 1x1 | 2 | 240 | – |
| Survey Drive | `survey_drive` | Legendary | Info | 1x1 | 2 | 480 | – |
| Fusion Cell | `fusion_cell` | Legendary | Elektrik, Treibstoff | 1x1 | 2 | 520 | – |
| Prototype Chip | `prototype_chip` | Legendary | Elektrik, Info | 1x1 | 2 | 560 | – |
| Captain's Signet | `captain_signet` | Unique | Trophäe | 1x1 | 1 | 1400 | – |
| Warlord's Crown | `warlord_crown` | Unique | Trophäe | 2x2 | 1 | 1500 | – |
| Foreman's Master Key | `foreman_key` | Unique | Trophäe | 1x1 | 1 | 1800 | – |

Einzigartige Tauschwaren fallen nur beim Boss: beim ersten Sieg sicher, danach mit 25 % (Orhan: etwas seltener als zuerst vorgeschlagen). Normale Händler kaufen sie nicht, nur die Karawane, die Sammlung „Trophy Hall“ und Top-Deals nehmen sie.

| Trophäe | Boss |
| --- | --- |
| Warlord's Crown | Scrap Warlord (Valeria) |
| Captain's Signet | Block Captain (Suburbs) |
| Foreman's Master Key | The Foreman (Industrial Zone) |

### 5.2 Komponenten (nur aus der Werkbank)

| Item | id | Seltenheit | Tags | Größe | Stapel | Verkauf | Kauf |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Metal Plate | `metal_plate` | Uncommon | Werkzeug | 1x1 | 10 | 20 | – |
| Gun Parts | `gun_parts` | Uncommon | Werkzeug | 1x1 | 10 | 22 | – |
| Fabric Roll | `fabric_roll` | Uncommon | Haushalt | 1x1 | 10 | 14 | – |
| Gunpowder | `gunpowder` | Uncommon | Chemie | 1x1 | 20 | 18 | – |
| Wiring Harness | `wiring_harness` | Rare | Elektrik | 1x1 | 5 | 60 | – |
| Precision Parts | `precision_parts` | Epic | Werkzeug | 1x1 | 5 | 190 | – |
| Power Core | `power_core` | Legendary | Elektrik, Treibstoff | 1x1 | 2 | 600 | – |

### 5.3 Geänderte Werte (Vorschlag)

Wertsachen bekommen eine aufsteigende Reihe, Rüstung und Rucksäcke einen Aufschlag von 4× statt bis zu 9×. Waffen, Munition und Verbrauchsgüter bleiben.

| Item | Seltenheit | Verkauf alt → neu | Kauf alt → neu |
| --- | --- | --- | --- |
| Silver Locket | Uncommon | 60 → **40** | – → **–** |
| Old Watch | Rare | 40 → **110** | – → **–** |
| Gold Ring | Epic | 120 → **260** | – → **–** |
| Work Helmet | Common | 20 → **20** | 180 → **80** |
| Scrap Vest | Common | 25 → **25** | 220 → **100** |
| Trail Boots | Uncommon | 30 → **30** | 260 → **120** |
| Raider Helmet | Uncommon | 70 → **70** | 420 → **280** |
| Dust Runner Boots | Uncommon | 80 → **80** | 520 → **320** |
| Scout Pack | Uncommon | 50 → **50** | 320 → **200** |
| Plate Carrier | Rare | 120 → **120** | 900 → **480** |
| Riot Helmet | Rare | 160 → **160** | 1100 → **640** |
| Heavy Boots | Rare | 200 → **200** | 1300 → **800** |
| Hauler Pack | Rare | 110 → **110** | 800 → **440** |
| Warlord Plate | Epic | 600 → **600** | 3800 → **2400** |

Gold Bar (`gold_bar`, Legendary, Wertsache, Verkauf 650) kommt als neue Wertsache dazu.

## 6. Werkbank und Rezepte

Neues Gebäude **Workbench** im Camp (entschieden von Orhan; Vorschlag: 100 Münzen, 5 Level wie die Schmieden). Sie macht Komponenten und einfache Medizin. Die Schmieden stellen ihre Rezepte nach und nach auf Komponenten um. Die Zeiten laufen über die bestehende Schmiede-Warteschlange.

| Ergebnis | Station | Level | Zutaten | Münzen | Zeit | Wert raus / rein |
| --- | --- | --- | --- | --- | --- | --- |
| Metal Plate | Workbench | 1 | 6 Scrap, 2 Metal | 10 | 1 min | 20 / 32 |
| Gun Parts | Workbench | 1 | 4 Metal, 2 Rusty Bolts | 15 | 2 min | 22 / 43 |
| Fabric Roll | Workbench | 1 | 6 Cloth, 1 Duct Tape | 5 | 1 min | 14 / 30 |
| 2× Gunpowder | Workbench | 2 | 2 Fertilizer Bag, 1 Matchbox, 1 Lighter Fluid | 10 | 3 min | 36 / 46 |
| Wiring Harness | Workbench | 2 | 3 Copper Wire, 2 Electronics, 1 Duct Tape | 25 | 5 min | 60 / 104 |
| Circuit Board | Workbench | 3 | 4 Electronics, 2 Copper Wire | 30 | 8 min | 55 / 110 |
| Precision Parts | Workbench | 4 | 3 Gun Parts, 1 Pressure Gauge, 2 Circuit Board | 80 | 20 min | 190 / 304 |
| Power Core | Workbench | 5 | 1 Fusion Cell, 2 Wiring Harness, 1 Car Battery | 200 | 60 min | 600 / 920 |
| Medkit | Workbench | 2 | 1 Antiseptic, 2 Bandage, 1 Duct Tape | 5 | 2 min | 18 / 42 |
| 20× Pistol Ammo | Weapon Forge | 1 | 1 Gunpowder, 4 Scrap | 10 | 1 min | 0 / 36 |
| 20× Rifle Ammo | Weapon Forge | 2 | 2 Gunpowder, 2 Metal | 20 | 2 min | 20 / 66 |
| 20× Rifle Ammo AP | Weapon Forge | 3 | 2 Gunpowder, 1 Metal Plate | 40 | 3 min | 20 / 96 |
| 20× Pistol Ammo HP | Weapon Forge | 3 | 1 Gunpowder, 2 Copper Wire | 30 | 3 min | 20 / 80 |
| 20× Energy Cell | Weapon Forge | 3 | 1 Battery Pack, 2 Electronics | 20 | 3 min | 20 / 62 |
| 2× Frag Grenade | Weapon Forge | 2 | 1 Gunpowder, 1 Metal Plate, 1 Duct Tape | 20 | 3 min | 30 / 65 |
| Dust Revolver | Weapon Forge | 1 | 2 Gun Parts, 4 Scrap | 150 | 5 min | 90 / 202 |
| Rattler SMG | Weapon Forge | 2 | 3 Gun Parts, 1 Wiring Harness | 400 | 15 min | 250 / 526 |
| Hunting Rifle | Weapon Forge | 3 | 4 Gun Parts, 1 Precision Parts, 4 Cloth | 900 | 30 min | 600 / 1190 |
| Plasma Rifle | Weapon Forge | 4 | 1 Fusion Cell, 2 Wiring Harness, 1 Precision Parts | 2500 | 90 min | 1300 / 3330 |
| Dustline AR | Weapon Forge | 4 | 2 Precision Parts, 4 Gun Parts, 1 Old Watch | 2500 | 120 min | 1500 / 3078 |
| Rail Gun | Weapon Forge | 5 | 1 Power Core, 2 Precision Parts, 3 Wiring Harness | 4000 | 240 min | 2200 / 5160 |
| Scrap Vest | Armor Forge | 1 | 2 Fabric Roll, 2 Metal Plate | 60 | 5 min | 25 / 128 |
| Plate Carrier | Armor Forge | 2 | 4 Metal Plate, 2 Fabric Roll, 1 Sewing Kit | 200 | 15 min | 120 / 326 |
| Riot Helmet | Armor Forge | 3 | 4 Metal Plate, 2 Fabric Roll, 1 Duct Tape | 300 | 25 min | 160 / 415 |
| Warlord Plate | Armor Forge | 5 | 6 Metal Plate, 2 Precision Parts, 3 Fabric Roll | 1200 | 120 min | 600 / 1742 |

„Wert raus / rein“: Verkaufswert des Ergebnisses gegen Wert der Zutaten plus Münzen. Links ist immer kleiner oder gleich, sonst druckt das Rezept Geld.

## 7. Zerlegen

Knopf „Dismantle“ im Lager und an der Werkbank. Nur ab Uncommon. Ertrag 40 bis 60 % des Verkaufswerts, als Rohstoffe oder Komponenten. Zerlegen lohnt sich, wenn man Rohstoffe braucht, nicht für Münzen.

| Item | Ergibt | Anteil am Verkaufswert |
| --- | --- | --- |
| Car Battery | 2 Electronics, 4 Metal | 55 % |
| Military Radio | 2 Circuit Board, 1 Copper Wire | 57 % |
| Fuel Canister | 2 Lighter Fluid, 3 Scrap | 51 % |
| Surgical Kit | 1 Antiseptic, 4 Bandage | 53 % |
| Old Whiskey | 1 Antiseptic, 1 Lighter Fluid | 58 % |
| Gas Analyzer | 1 Circuit Board, 2 Battery Pack | 51 % |
| Night Vision Tube | 2 Circuit Board, 1 Battery Pack | 53 % |
| Prototype Chip | 4 Circuit Board, 1 Wiring Harness | 50 % |
| Reloading Press | 2 Gun Parts, 1 Metal Plate, 1 Pressure Gauge | 56 % |
| Pressure Gauge | 2 Metal, 1 Copper Wire | 54 % |
| Sewing Kit | 3 Cloth | 50 % |

Ausrüstung folgt nicht der 40-bis-60-%-Regel, sondern der Rezept-Regel: die Hälfte der Rezept-Zutaten, abgerundet, mindestens 1 Stück der Hauptzutat. Das liegt meist bei 15 bis 30 % des Verkaufswerts, damit Waffen keine bequeme Rohstoffquelle werden. Waffen ohne Rezept (Grinder LMG, Tesla Scatter) geben 2 Gun Parts und 1 Wiring Harness.

## 8. Händler 2.0

### 8.1 Wer kauft was

| Händler | Kauft an | Vorliebe (+15 %) |
| --- | --- | --- |
| Quartermaster | Consumable, Ammo, Throwable | Medizin, Haushalt |
| Weapon Dealer | Equipment (Waffen) | Werkzeug, Treibstoff |
| Armor Dealer | Equipment (Rüstung, Rucksäcke), Component | Chemie |
| Scrap Dealer | Material, Valuable, Barter (alle, 100 %) | Elektrik, Wertsache |
| Dust Caravan | nur Intel und Trophy | Info, Trophäe |

Der Scrap Dealer kauft alle Tauschwaren zu 100 %. Ein Händler mit passender Vorliebe zahlt 115 %. Wer gut verkaufen will, läuft also zum richtigen Stand. Trophäen kauft nur die Karawane.

### 8.2 Rang-Rabatt

| Händlerstufe | Rabatt beim Kaufen | Bonus beim Verkaufen |
| --- | --- | --- |
| 1 | 0 % | 0 % |
| 2 | 3 % | 2 % |
| 3 | 6 % | 4 % |
| 4 | 9 % | 6 % |
| 5 | 12 % | 8 % |

Die Stufe kommt aus den bestehenden Quests. Neu ist nur, dass sie Preise beeinflusst.

### 8.3 Tagesgesuch

Jeden Tag (lokale Mitternacht) sucht ein Händler einen Tag zu +50 %, höchstens 10 Stück. Händler und Tag würfelt ein Zufallsgenerator mit dem Datum als Seed, offline und ohne Server. Kein Quest: es gibt nichts abzuhaken, nur einen besseren Preis. Anzeige: Schild am Stand und Zeile im Händlerfenster.

### 8.4 Bestand und Nachschub

Ab Rare haben Angebote einen Bestand je Nachschub: Rare 5, Epic 2, Legendary 1. Top-Barter haben ihr eigenes Limit (siehe Tabellen). Nachschub nach 6 Stunden Echtzeit oder nach 3 Raids, was zuerst kommt. Der Bestand steht im Spielstand.

## 9. Barter-Deals

Prüfregel für jeden Deal: Der Warenwert (Verkaufswert der Waren) liegt zwischen 1,1× dem Verkaufswert des Ergebnisses und 0,7× dem Münzpreis. Darunter druckt der Deal Geld, darüber nimmt ihn niemand.

### 9.1 Bestehende Deals

„ist“ bleibt, „ersetzt“ fliegt raus und wird durch einen neuen Deal ersetzt.

| Händler | Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Quartermaster | 4 | 2× Medkit | 1 Silver Locket | 40 | 40–62 | frei | ok |
| Quartermaster | 4 | 2× Adrenaline Shot | 1 Old Watch | 110 | 100–196 | frei | ok |
| Quartermaster | 4 | 4× Frag Grenade | 6 Metal, 10 Scrap | 50 | 66–168 | frei | **druckt Geld: Waren 50 < 66** |
| Weapon Dealer | 4 | Grinder LMG | 2 Gold Ring, 10 Metal | 570 | 991–∞ | frei | **druckt Geld: Waren 570 < 991** |
| Weapon Dealer | 5 | Tesla Scatter | 2 Old Watch, 12 Electronics | 364 | 1100–∞ | frei | **druckt Geld: Waren 364 < 1100** |
| Armor Dealer | 3 | Riot Helmet | 6 Electronics, 8 Metal | 112 | 176–448 | frei | **druckt Geld: Waren 112 < 176** |
| Armor Dealer | 3 | Plate Carrier | 18 Metal, 12 Cloth | 126 | 132–336 | frei | **druckt Geld: Waren 126 < 132** |
| Scrap Dealer | 2 | 3× Frag Grenade | 4 Metal, 6 Scrap | 32 | 50–125 | frei | **druckt Geld: Waren 32 < 50** |
| Scrap Dealer | 3 | 2× Medkit | 10 Cloth, 6 Scrap | 42 | 40–62 | frei | ok |
| Scrap Dealer | 4 | 2× Adrenaline Shot | 1 Silver Locket | 40 | 100–196 | frei | **druckt Geld: Waren 40 < 100** |
| Scrap Dealer | 4 | Scout Pack | 20 Cloth, 8 Metal | 100 | 56–140 | frei | ok |
| Scrap Dealer | 4 | Hand Cannon | 2 Old Watch, 6 Electronics | 292 | 352–665 | frei | **druckt Geld: Waren 292 < 352** |
| Scrap Dealer | 3 | Sawed-Off | 30 Scrap, 6 Metal | 90 | 154–294 | frei | **druckt Geld: Waren 90 < 154** |

### 9.2 Neue Deals (40 inklusive Karawane)

| Händler | Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Quartermaster | 1 | 4× Energy Bar | 3 Cigarette Pack, 1 Empty Tin Can | 30 | 27–42 | frei | ok |
| Quartermaster | 1 | 4× Bandage | 1 Duct Tape, 2 Candle Stub, 1 Cigarette Pack | 24 | 22–33 | frei | ok |
| Quartermaster | 2 | 3× Painkillers | 1 Coffee Tin, 2 Cigarette Pack | 42 | 33–52 | frei | ok |
| Quartermaster | 2 | 2× Medkit | 2 Antiseptic, 1 Duct Tape | 47 | 40–62 | frei | ok |
| Quartermaster | 3 | Adrenaline Shot | 1 Surgical Kit | 75 | 50–98 | frei | ok |
| Quartermaster | 3 | 2× Frag Grenade | 1 Gunpowder, 1 Metal Plate, 1 Duct Tape | 45 | 33–84 | frei | ok |
| Quartermaster | 4 | 4× Medkit | 1 Old Whiskey, 1 Antiseptic | 80 | 80–125 | frei | ok |
| Weapon Dealer | 1 | 40× Pistol Ammo | 1 Matchbox, 2 Rusty Bolts | 13 | 0–56 | frei | ok |
| Weapon Dealer | 2 | 40× Rifle Ammo | 1 Gunpowder, 2 Spark Plug | 46 | 44–112 | frei | ok |
| Weapon Dealer | 2 | Sawed-Off | 4 Gun Parts, 1 Fuel Canister | 158 | 154–294 | frei | ok |
| Weapon Dealer | 3 | 20× Rifle Ammo AP | 1 Metal Plate, 1 Gunpowder, 1 Pressure Gauge | 86 | 22–112 | frei | ok |
| Weapon Dealer | 3 | Hand Cannon | 2 Old Watch, 4 Gun Parts, 1 Fuel Canister | 378 | 352–665 | frei | ok |
| Weapon Dealer | 4 | Grinder LMG | 1 Gold Bar, 2 Precision Parts | 1030 | 991–∞ | 1 je Nachschub | ok |
| Weapon Dealer | 4 | Hunting Rifle | 1 Night Vision Tube, 2 Precision Parts, 1 Fuel Canister | 690 | 660–1260 | 1 je Nachschub | ok |
| Weapon Dealer | 5 | Tesla Scatter | 1 Prototype Chip, 1 Fusion Cell, 1 Wiring Harness | 1140 | 1100–∞ | 1 je Nachschub | ok |
| Weapon Dealer | 5 | Plasma Rifle | 1 Fusion Cell, 1 Night Vision Tube, 2 Precision Parts, 2 Wiring Harness, 1 Military Radio | 1480 | 1431–3639 | 1 je Nachschub | ok |
| Armor Dealer | 1 | Small Pack | 2 Fabric Roll, 1 Duct Tape | 35 | 22–56 | frei | ok |
| Armor Dealer | 1 | Work Helmet | 1 Metal Plate, 1 Rubber Hose | 26 | 22–56 | frei | ok |
| Armor Dealer | 2 | Trail Boots | 2 Fabric Roll, 1 Sewing Kit | 46 | 33–84 | frei | ok |
| Armor Dealer | 2 | Scout Pack | 3 Fabric Roll, 1 Sewing Kit, 2 Duct Tape | 74 | 56–140 | frei | ok |
| Armor Dealer | 3 | Plate Carrier | 4 Metal Plate, 2 Fabric Roll, 1 Sewing Kit, 1 Duct Tape | 133 | 132–336 | frei | ok |
| Armor Dealer | 3 | Riot Helmet | 3 Metal Plate, 1 Gas Analyzer | 240 | 176–448 | frei | ok |
| Armor Dealer | 4 | Heavy Boots | 5 Metal Plate, 4 Fabric Roll, 1 Fuel Canister | 226 | 221–560 | frei | ok |
| Armor Dealer | 4 | Hauler Pack | 5 Fabric Roll, 2 Sewing Kit, 2 Duct Tape, 1 Rubber Hose | 126 | 122–308 | frei | ok |
| Armor Dealer | 4 | Warlord Plate | 6 Metal Plate, 2 Precision Parts, 1 Gas Analyzer | 680 | 660–1680 | 1 je Nachschub | ok |
| Scrap Dealer | 1 | 10× Cloth | 3 Cigarette Pack, 2 Candle Stub | 35 | 33–62 | frei | ok |
| Scrap Dealer | 1 | 6× Metal | 8 Rusty Bolts, 1 Empty Tin Can | 35 | 33–62 | frei | ok |
| Scrap Dealer | 2 | 3× Electronics | 1 Copper Wire, 2 Battery Pack | 52 | 40–84 | frei | ok |
| Scrap Dealer | 2 | 2× Copper Wire | 4 Cigarette Pack | 36 | 36–∞ | frei | ok |
| Scrap Dealer | 3 | Circuit Board | 2 Copper Wire, 2 Battery Pack | 68 | 61–∞ | frei | ok |
| Scrap Dealer | 3 | Car Battery | 3 Battery Pack, 2 Copper Wire, 1 Spark Plug | 100 | 88–∞ | frei | ok |
| Scrap Dealer | 4 | Gold Ring | 2 Old Watch, 1 Old Whiskey, 1 Coffee Tin | 304 | 286–∞ | frei | ok |
| Scrap Dealer | 4 | Gold Bar | 3 Gold Ring | 780 | 716–∞ | 1 je Nachschub | ok |

## 10. Tauschbrett

Neues Brett im Camp (kein Gebäude, steht neben dem Trader Post). Man legt 3 Tauschwaren derselben Seltenheit ab, die einen gemeinsamen Tag haben, wählt diesen Tag und bekommt 1 zufällige Tauschware der nächsten Stufe mit demselben Tag. Höchstens 5 Tausche am Tag. Nie zu Unique.

| Von | Nach | Gebühr |
| --- | --- | --- |
| Common | Uncommon | 15 Münzen |
| Uncommon | Rare | 40 Münzen |
| Rare | Epic | 120 Münzen |
| Epic | Legendary | 350 Münzen |

Im Schnitt verliert man etwa 20 % Wert. Dafür bekommt man gezielt, was man braucht (zum Beispiel Electric für die Werkbank).

## 11. Dust Caravan

Ein Wanderhändler kommt nach jedem 4. Raid (egal ob überlebt) und bleibt 2 Raids lang. Er bringt 4 Angebote aus einem Pool, gewürfelt mit der Raid-Nummer als Seed. Er kauft Intel zu 130 % und Trophäen zu 100 %, sonst nichts. Kristalle gibt es höchstens 20 pro Woche über die Karawane (GDD: Kristalle sind erspielbar, dürfen aber nicht ausufern; Orhan hat am 20.12. die Senkung von 40 auf 20 nach `docs/analyse-progression.md` F7 bestätigt, Wert `crystalWeeklyCap` in `data.js`).

| Händler | Stufe | Bekommt | Zahlt | Warenwert | Erlaubt | Limit | Prüfung |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Dust Caravan | – | Rail Gun | 1 Warlord's Crown, 1 Power Core, 1 Prototype Chip | 2660 | 2420–6300 | 1 je Nachschub | ok |
| Dust Caravan | – | Dustline AR | 1 Gold Bar, 2 Precision Parts, 1 Survey Drive, 1 Military Radio | 1730 | 1651–3150 | 1 je Nachschub | ok |
| Dust Caravan | – | Warlord Plate | 1 Captain's Signet | 1400 | 660–1680 | 1 je Nachschub | ok |
| Dust Caravan | – | Power Core | 1 Foreman's Master Key | 1800 | 660–∞ | 1 je Nachschub | ok |
| Dust Caravan | – | Fusion Cell | 1 Survey Drive, 1 Night Vision Tube | 720 | 572–∞ | 1 je Nachschub | ok |
| Dust Caravan | – | 20× Crystals | 1 Survey Drive | 480 | – | 1 je Nachschub | ok |
| Dust Caravan | – | Caravan Duster | 2 Raider Ledger | 300 | – | 1 je Nachschub | ok |

## 12. Sammlungen

Am Ältestenplatz gibt es eine Wand mit Sammlungen. Man gibt je ein Stück ab (es wird verbraucht) und bekommt einen Bonus für 10 Raids. Danach lässt sich die Sammlung neu füllen (Orhan: Boni nur auf Zeit, sonst zu stark). Das ist die große Senke für seltene Items und gibt Funden einen Wert über Münzen hinaus. Kein Quest: die Wand zeigt, was fehlt, mehr nicht.

| Sammlung | Abgeben (je 1, wird verbraucht) | Bonus (10 Raids) |
| --- | --- | --- |
| Old World | Silver Locket, Old Watch, Gold Ring, Old Whiskey, Gold Bar | +5 % Verkaufspreis bei allen Händlern |
| Electrician's Box | Copper Wire, Battery Pack, Circuit Board, Car Battery, Military Radio, Fusion Cell | Werkbank und Schmieden 15 % schneller |
| Field Hospital | Antiseptic, Painkillers, Medkit, Surgical Kit, Adrenaline Shot | +10 % Heilung im Raid |
| Mechanic's Shelf | Rusty Bolts, Duct Tape, Spark Plug, Pressure Gauge, Reloading Press | Zerlegen gibt 20 % mehr |
| Intel Wall | Raider Ledger, Survey Drive, Prototype Chip | Karawane bringt 5 statt 4 Angebote |
| Trophy Hall | Warlord's Crown, Captain's Signet, Foreman's Master Key | +1 Locker-Platz und Titel "Dustline Legend" |

## 13. Loot-Verteilung

Gewichte für Item-Würfe in Containern. Unique kommt nur vom Boss. Bosse geben laut GDD mindestens Epic.

| Map | Common | Uncommon | Rare | Epic | Legendary | Unique | Münzen je Raid (Ziel) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Valeria Village | 55 % | 27 % | 12 % | 5 % | 1 % | 0 % | 120–250 |
| Tungelheim Suburbs | 45 % | 27 % | 16 % | 8 % | 4 % | 0 % | 300–650 |
| Tungelheim Industrial Zone | 34 % | 26 % | 20 % | 13 % | 7 % | 0 % | 700–1500 |

Nacht (Haken für Tag-Nacht Teil 3): Gewichte ab Rare × 1,3.

| Container | Bevorzugte Tags | Anteil Tauschwaren an Würfen |
| --- | --- | --- |
| Supply Crate | Haushalt, Treibstoff | 40 % |
| Toolbox | Werkzeug, Elektrik | 55 % |
| Suitcase | Wertsache, Haushalt | 50 % |
| Weapon Case | Werkzeug, Chemie | 25 % |
| Medical Box | Medizin | 35 % |
| Duffel Bag | alle | 35 % |
| Leiche Scavenger/Raider | Wertsache, Haushalt | 30 % |
| Leiche Captain/Boss | Info, Wertsache | 45 % |

## 14. Geldfluss

| Quelle (Münzen rein) | Senke (Münzen raus) |
| --- | --- |
| Verkauf von Funden | Händlerkäufe |
| Tagesgesuch | Werkbank- und Schmiedegebühren |
| Tagesbonus | Gebäude-Upgrades (C2) |
| Crates (Münzen-Treffer) | Tauschbrett-Gebühr |
| | Deko, Kosmetik |

Gegenstände verschwinden über Barter, Rezepte, Sammlungen, Tod im Raid und Tauschbrett. Ziel: ein durchschnittlicher Raid bringt die Münzen aus Abschnitt 13. Ein Waffen-Upgrade einer Stufe kostet etwa 3 bis 5 erfolgreiche Raids auf der passenden Map.

## 15. Invarianten (werden zu EditMode-Tests)

1. Kaufpreis mindestens 1,6× Verkaufswert, auch mit höchstem Rang-Rabatt, Vorliebe, Tagesgesuch und Sammlungsbonus zusammen (kein Kaufen und Wiederverkaufen mit Gewinn).
2. Jeder Barter-Deal liegt im erlaubten Band aus Abschnitt 9.
3. Kein Rezept bringt beim Verkauf mehr als Zutaten plus Gebühr.
4. Zerlegen einer Tauschware gibt 40 bis 60 % ihres Verkaufswerts. Zerlegen von Ausrüstung gibt nie mehr als 60 %.
5. Innerhalb jeder Kategorie steigt der mittlere Verkaufswert mit der Seltenheit.
6. Jede id in Rezepten, Deals, Sammlungen und Zerlegen-Tabellen gibt es im `ItemCatalog`.

Der Entwurf in diesem Dokument erfüllt alle sechs, geprüft mit einem Skript über dieselben Daten wie im Artifact.

## 16. Architektur

Alles in der Assembly `Dustline`, reine Logik ohne Szene, damit es testbar ist.

| Teil | Inhalt |
| --- | --- |
| `Loot/ItemCategory` | `Barter = 6`, `Component = 7` am Ende |
| `Loot/ItemTag` | `[Flags]`-Enum, neues Feld `tags` in `ItemDefinition` |
| `Economy/PriceRules` | Basiswerte, Faktoren, Aufschläge, Rang-Tabelle, `SellPrice(item, dealer, state)`, `BuyPrice(...)` |
| `Economy/EconomyChecks` | die sechs Invarianten als Funktionen, von Tests und vom Builder genutzt |
| `Trading/DailyDemand` | Tagesgesuch aus Datum, bekommt die Uhrzeit übergeben |
| `Trading/Restock` | Bestand je Angebot, Nachschub nach Zeit oder Raids, im `SaveData` |
| `Trading/SwapBoard` | Tauschbrett, Zufall übergeben |
| `Trading/Caravan` | Besuchsplan aus Raid-Zähler, Angebots-Pool |
| `Crafting/Dismantle` | Zerlegen nach Tabelle oder Rezept-Regel |
| `Economy/Collections` | Sammlungen, Boni als Abfrage (`Collections.SellBonus(state)` usw.) |
| `Editor/EconomyContentBuilder` | Menü `Dustline > Build Economy Content`: legt Tauschwaren, Komponenten, Rezepte, Deals an. Sicher wiederholbar. `Build Combat Content` und `Build Traders` lesen Preise danach aus `PriceRules`, damit sie nichts zurücksetzen |

Icons: 40 neue Item-Icons nach dem Vorspann in `inhalt-und-gemini-liste.md`. Bis sie da sind, ein Platzhalter-Icon je Tag. Weltmodelle: eine Kiste je Größe mit Tag-Farbe.

## 17. Reihenfolge (je ein Commit, Push nur nach Abnahme)

| Phase | Inhalt | Prüfung |
| --- | --- | --- |
| W1 Fundament | `ItemTag`, neue Kategorien, `PriceRules`, `EconomyChecks`, Wertsachen- und Rüstungspreise, kaputte Deals ersetzen | EditMode: alle Invarianten über den echten Katalog |
| W2 Tauschwaren | 32 Items, Loot-Tabellen mit Tags je Container und Map, Boss-Trophäen | EditMode: Loot-Gewichte, Boss-Drop; Play Mode: Funde im Raid |
| W3 Werkbank | Gebäude, 7 Komponenten, Rezepte, Zerlegen | EditMode: Rezepte, Zerlegen; Play Mode: Warteschlange |
| W4 Händler 2.0 | Vorlieben, Rang-Rabatt, Tagesgesuch, Bestand und Nachschub, neue Deals | EditMode: Preise mit fester Uhrzeit, Nachschub |
| W5 Tauschbrett | Brett, Fenster, Tageslimit | EditMode: Tags, Gebühr, Limit |
| W6 Karawane | Besuchsplan, Pool, Fenster, Kristall-Deckel | EditMode: Plan, Seed |
| W7 Sammlungen | Wand am Ältestenplatz, Boni für 10 Raids, neu füllen | EditMode: Boni wirken und laufen ab, Items verbraucht |

**W1 ist umgesetzt** (2026-12-20, Commits `1b3b8ce` und `e6cfda8`): `ItemTag`, Kategorien `Barter` und `Component`, `PriceRules` mit `Baseline`, `EconomyChecks`, Menü `Dustline > Apply Economy Baseline` (die drei Builder rufen es am Ende auf), neue Preise für Wertsachen und Rüstung, die 9 kaputten Deals ersetzt. Weil die neuen Tauschwaren erst mit W2 kommen, bezahlen die Ersatz-Deals vorerst mit vorhandenen Items (mehr Rohstoffe, Uhren, Ringe). Die Deals aus Abschnitt 9.2 kommen mit W2 bis W4. 13 neue EditMode-Tests, alle 436 grün.

## 18. Entscheidungen (Orhan, 2026-12-20)

- Werkbank: eigenes Gebäude.
- Rüstung und Rucksäcke: Aufschlag 4× (in W1 umgesetzt).
- Wertsachen: Silver Locket 40, Old Watch 110, Gold Ring 260 (in W1 umgesetzt).
- Karawane alle 4 Raids, höchstens 20 Kristalle pro Woche (vorher 40, gesenkt nach Analyse F7): passt.
- Sammlungs-Boni: ja, aber nur auf Zeit (10 Raids, Wert von Claude), danach neu füllen.
- Boss-Drops etwas seltener: Trophäe nach dem ersten Sieg 25 % statt 35 %, Boss-Unikate 5 % statt 8 % (Werte von Claude).

## 19. Erweiterung: mehr Items und mehr Arten (2026-12-20, zweiter Auftrag)

Auftrag von Orhan: deutlich mehr Items und mehr Vielfalt, damit es ein fertiges Spiel werden kann. Der vollständige Katalog mit allen 240 Items, Rezepten und Deals steht in `docs/wirtschaft-katalog.md` (Export des Artifacts). Die Abschnitte oben beschreiben die erste Welle, die Regeln gelten für alles.

Neu dazu (alle Invarianten aus Abschnitt 15 weiter erfüllt):

| Art | Anzahl neu | Beispiele |
| --- | --- | --- |
| Essen und Getränke | 5 | Bottled Water, Field Ration, Rush Soda |
| Medizin und Stims (Effekte mit Dauer) | 10 | Trauma Kit, Combat Stim, Shadow Stim, Phoenix Shot |
| Granaten, Fallen, Lärm | 9 | Noise Maker, Molotov, Flashbang, Bear Trap, Tripwire Mine |
| Schusswaffen | 9 | Nail Gun, Scrap Crossbow (lautlos), Pump Shotgun, Longshot .50 |
| Rüstung und Rucksäcke | 16 | Ghillie Poncho (Tarnung), Silent Soles, Night Ops Helmet, Mule Frame |
| Waffenmods in 5 Slots | 14 | Red Dot, 4x Scope, Suppressor, Drum Mag, Thermal Scope |
| Schlüssel, Lockpick, Stash-Karten | 12 | Pharmacy Key, Smelter Vault Keycard, Stash Map: Suburbs |
| Baupläne | 9 | Blueprint: Suppressor, Blueprint: Longshot .50 |
| Munition | 7 | Nails, Bolts, Buckshot, Slugs, Flares, Torch Fuel, .50 |
| Wertsachen und Sammlerstücke | 9 | Old Painting (3×2), Jeweled Egg, Tin Robot Toy |
| Tauschwaren | 27 | Saltpeter, Hand Drill, Encrypted Phone, Defibrillator |
| Komponenten | 3 | Optic Lens, Charge Coil, Composite Plate |
| Boss-Unikate | 5 | Warlord's Scattergun, Warlord's Moonshine, Captain's Burst Rifle, Foreman's Rivet Cannon, Foreman's Welding Mask |
| Questitems (Kategorie `Quest`) | 18 | Nurse's Logbook, Captain's IOU, Cooler Box, Foreman's Dispatch |

Dazu: 63 Rezepte, 36 Barter-Deals, 8 Zerlegen-Zeilen, 4 Sammlungen, 8 Container-Arten (Safe, Apothekenregal, Kühlschrank, Werkzeugwand, Kasse, Jacke, Militärkiste, Serverschrank) und 8 Präfixe für Waffen und Rüstung aus Raids.

### Neue Systeme und weitere Phasen

| Phase | System | Stand heute |
| --- | --- | --- |
| W8 Effekte | `StatusEffects` am Spieler: Heilung über Zeit, Tempo, Schaden, Schutz, Lärm, Erkennung, Nachtsicht, Suchtempo | Heilen da, Dauer-Effekte fehlen |
| W10 Mods und Munition | Slots Optik, Mündung, Magazin, Licht, Schaft; `AmmoType` um 6 Werte am Ende erweitern | Visier-Icons da |
| W11 Schlösser, Karten, Baupläne | Schloss-Stufen an Türen und Containern, Schlüssel mit Nutzungen, Stash für den nächsten Raid, gelernte Rezepte im Spielstand | fehlt |
| W12 Wurfzeug und Fallen | Flächeneffekte (Feuer, Rauch, Blenden), abgelegte Fallen mit Auslöser, Noise Maker über `NoiseBus` | Granaten und NoiseBus da |
| W13 Präfixe und Boss-Unikate | Präfix beim Fund würfeln und am Item speichern, Unique-Drops (5 %) | fehlt |
| Q Quests | Kategorie `Quest` (Wert 8, ans Ende), 18 Questitems ohne Preis, Quest-Arten Fundort, Ablegen, Besuchen, Nacht, Serie ohne Tod. Händler-Story-Quests laufen neben den Rang-Quests aus `TraderRanks.cs` | Entwurf: `docs/questline-masterplan.md`, Code fehlt |

Icons: 193 neue Items, davon brauchen 189 ein Icon (die 4 Visiere sind schon geliefert). Liste: `Icon Dump/Anforderungen/ICON-LISTE-WIRTSCHAFT.md`. Vorschlag: zuerst ein Platzhalter-Icon je Art und Tag, echte Icons in Paketen nach Phase.

### Entscheidungen (Orhan, 2026-12-20)

- Präfixe kommen ins Spiel (Phase W13).
- Schlüssel verschwinden, wenn ihre Nutzungen aufgebraucht sind. Sie haben aber viele Nutzungen und zeigen sie an (z. B. 20/20). Werte (bestätigt): Common und Uncommon 20, Rare 15, Epic 10, Legendary 5, Lockpick Set 10. Stash-Karten bleiben einmalig. Die Sammlung „Locksmith's Board“ gibt deshalb +5 Nutzungen für neue Schlüssel statt +1.
- **Questline und Wirtschaft (Orhan, 2026-12-20):** Die Wirtschaft gilt (nur Coins und Kristalle, die vier Händler, die IDs aus dem Katalog), die Questline aus `docs/questline-masterplan.md` wurde darauf abgebildet. Nur echte Questitems kommen neu dazu (18, Kategorie `Quest`, Preis 0, nicht verkäuflich). Kein PvP. Blutung und Vergiftung gibt es nicht und stehen in der Später-Liste des Masterplans.
- **Kein Nahkampf, nur Schießen** (Orhan, 2026-12-20, ersetzt die frühere Antwort zum Nahkampf-Knopf). Die 10 Nahkampfwaffen sind gestrichen, ihre Rezepte, Deals und die Sammlung „Arsenal Rack“ ebenso. Der Scrap Warlord bekommt statt des Hackbeils die Warlord's Scattergun. Die Sammlung „Gunsmith's Rack“ ersetzt „Arsenal Rack“. Die Komponente Charge Coil geht jetzt in Charged Cells (Energiemunition).
