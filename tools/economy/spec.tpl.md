# Spec: Wirtschaftssystem (Tauschwaren, Veredelung, Händler 2.0)

Stand: 2026-12-20. Auftrag von Orhan: außerhalb der Quests ein durchdachtes, modulares, vielfältiges und mehrstufiges Wirtschaftssystem mit Items, Tauschwaren und den Seltenheitsstufen aus dem GDD, dazu ein Artifact zum Durchklicken: https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat, Daten identisch mit diesem Dokument).

Alle Zahlen sind Vorschläge von Claude und Platzhalter bis zum Balancing. Namen im Spiel sind englisch, dieses Dokument ist deutsch. Die Quests und Händler-Ränge aus `TraderRanks.cs` bleiben, wie sie sind. Das System hängt sich nur an die Ränge an (Stufe schaltet Deals frei).

## 1. Befund: was heute da ist

- 47 Items in `ScriptableObjects/Items`, 6 Kategorien, 6 Seltenheitsstufen (GDD-Farben in `Rarity.cs`).
- Barter ist im Code fertig (`TradeOffer`, `BarterDeal`, `TradeService.BuyOffer`, `MaxDeals`), es gibt {{OLDN}} Deals aus `TraderContentBuilder`. Bezahlt wird nur mit Rohstoffen und den drei Wertsachen. Eigene Tauschwaren gibt es nicht.
- **Werte-Inversion:** Silver Locket (Uncommon) bringt 60, Old Watch (Rare) nur 40.
- **Aufschlag schwankt stark:** Waffen kosten beim Händler etwa 3× ihren Verkaufswert, Rüstung 7× bis 9× (Work Helmet 20 → 180).
- **{{OLDBAD}} von {{OLDN}} bestehenden Barter-Deals drucken Geld:** Die Waren sind weniger wert als das, was man für das Ergebnis beim Händler bekommt. Beispiel: Grinder LMG für 2 Gold Ring und 10 Metal (Warenwert 570, mit den neuen Ring-Preisen), Verkauf des Grinder 900. Man tauscht, verkauft und hat 330 Münzen mehr. Das gilt schon mit den alten Preisen.
- Die Menüs `Build Combat Content` und `Build Traders` schreiben Preise und Deals neu. Neue Werte müssen deshalb in den Buildern stehen, nicht nur in den Assets.

## 2. Das Stufenmodell

Jedes Item hat genau einen Platz in dieser Kette. Die Kette ist der Kern des Systems: Funde aus dem Raid werden über Stufen zu Ausrüstung, und Ausrüstung lässt sich wieder zerlegen.

| Stufe | Was | Woher | Wohin |
| --- | --- | --- | --- |
| 0 Fund | alles, was im Raid liegt | Container, Leichen, Bosse | Lager |
| 1 Rohstoff und Tauschware | Scrap, Cloth, Metal, Electronics, {{NBARTER}} Tauschwaren | Fund, Händler, Tauschbrett, Zerlegen | Verkauf, Barter, Werkbank, Sammlungen |
| 2 Komponente | 7 Bauteile (Metal Plate bis Power Core) | nur Werkbank | Schmieden, Barter |
| 3 Produkt | Waffen, Rüstung, Rucksäcke, Munition, Medizin | Schmieden, Händler, Barter, Fund | Ausrüsten, Verkauf, Zerlegen |
| 4 Prestige | Legendary und Unique | Bosse, Karawane, Sammlungen | Top-Deals, dauerhafte Boni |

Rückwärts geht es über **Zerlegen** (Stufe 3 oder 2 → Stufe 1). Seitwärts geht es über das **Tauschbrett** (3 gleiche Stufe → 1 nächste Stufe).

Regel für jede Stufe: Veredeln lohnt sich nur zum Benutzen, nie zum Verkaufen. Eine Komponente bringt beim Händler höchstens so viel wie ihre Zutaten plus Gebühr. Sonst entsteht eine Geldschleife.

## 3. Seltenheit und Wertformel

{{RARITY}}

Verkaufswert = Basiswert B der Seltenheit × Kategorie-Faktor K × Item-Faktor (0,5 bis 2,0). Jede Stufe ist etwa 3× so viel wert wie die vorige. Die bestehenden Items passen fast alle schon in diese Formel (Ausnahme: die Startpistole, absichtlich billig). Für neue Items gibt die Formel den Startwert, der Item-Faktor bildet Nützlichkeit und Größe ab.

## 4. Kategorien und Tags

{{CATS}}

`Barter` und `Component` kommen **ans Ende** von `ItemCategory` (Werte 6 und 7). Unity speichert Enums als Zahl, so bleiben alle Assets und Spielstände gültig.

Neu ist ein `[Flags]`-Enum `ItemTag` am `ItemDefinition`. Tags steuern, welcher Händler etwas lieber kauft, wo etwas im Raid liegt, was das Tauschbrett zusammenwürfelt und was in eine Sammlung gehört. Tags: {{TAGS}}.

## 5. Neue und geänderte Items ({{NNEW}} neu)

### 5.1 Tauschwaren

Tauschwaren haben drei Zwecke: Verkaufen, Barter, Werkbank. Zigaretten sind die Lagerwährung: fast jeder Händler nimmt sie im Barter.

{{BARTER}}

Einzigartige Tauschwaren fallen nur beim Boss: beim ersten Sieg sicher, danach mit 25 % (Orhan: etwas seltener als zuerst vorgeschlagen). Normale Händler kaufen sie nicht, nur die Karawane, die Sammlung „Trophy Hall“ und Top-Deals nehmen sie.

{{BOSS}}

### 5.2 Komponenten (nur aus der Werkbank)

{{COMP}}

### 5.3 Geänderte Werte (Vorschlag)

Wertsachen bekommen eine aufsteigende Reihe, Rüstung und Rucksäcke einen Aufschlag von 4× statt bis zu 9×. Waffen, Munition und Verbrauchsgüter bleiben.

{{CHANGED}}

{{GOLDBAR}}

## 6. Werkbank und Rezepte

Neues Gebäude **Workbench** im Camp (entschieden von Orhan; Vorschlag: 100 Münzen, 5 Level wie die Schmieden). Sie macht Komponenten und einfache Medizin. Die Schmieden stellen ihre Rezepte nach und nach auf Komponenten um. Die Zeiten laufen über die bestehende Schmiede-Warteschlange.

{{RECIPES}}

„Wert raus / rein“: Verkaufswert des Ergebnisses gegen Wert der Zutaten plus Münzen. Links ist immer kleiner oder gleich, sonst druckt das Rezept Geld.

## 7. Zerlegen

Knopf „Dismantle“ im Lager und an der Werkbank. Nur ab Uncommon. Ertrag 40 bis 60 % des Verkaufswerts, als Rohstoffe oder Komponenten. Zerlegen lohnt sich, wenn man Rohstoffe braucht, nicht für Münzen.

{{DISMANTLE}}

Ausrüstung folgt nicht der 40-bis-60-%-Regel, sondern der Rezept-Regel: die Hälfte der Rezept-Zutaten, abgerundet, mindestens 1 Stück der Hauptzutat. Das liegt meist bei 15 bis 30 % des Verkaufswerts, damit Waffen keine bequeme Rohstoffquelle werden. Waffen ohne Rezept (Grinder LMG, Tesla Scatter) geben 2 Gun Parts und 1 Wiring Harness.

## 8. Händler 2.0

### 8.1 Wer kauft was

{{TRADERS}}

Der Scrap Dealer kauft alle Tauschwaren zu 100 %. Ein Händler mit passender Vorliebe zahlt 115 %. Wer gut verkaufen will, läuft also zum richtigen Stand. Trophäen kauft nur die Karawane.

### 8.2 Rang-Rabatt

{{RANKS}}

Die Stufe kommt aus den bestehenden Quests. Neu ist nur, dass sie Preise beeinflusst.

### 8.3 Tagesgesuch

Jeden Tag (lokale Mitternacht) sucht ein Händler einen Tag zu +50 %, höchstens 10 Stück. Händler und Tag würfelt ein Zufallsgenerator mit dem Datum als Seed, offline und ohne Server. Kein Quest: es gibt nichts abzuhaken, nur einen besseren Preis. Anzeige: Schild am Stand und Zeile im Händlerfenster.

### 8.4 Bestand und Nachschub

Ab Rare haben Angebote einen Bestand je Nachschub: Rare 5, Epic 2, Legendary 1. Top-Barter haben ihr eigenes Limit (siehe Tabellen). Nachschub nach 6 Stunden Echtzeit oder nach 3 Raids, was zuerst kommt. Der Bestand steht im Spielstand.

## 9. Barter-Deals

Prüfregel für jeden Deal: Der Warenwert (Verkaufswert der Waren) liegt zwischen 1,1× dem Verkaufswert des Ergebnisses und 0,7× dem Münzpreis. Darunter druckt der Deal Geld, darüber nimmt ihn niemand.

### 9.1 Bestehende Deals

„ist“ bleibt, „ersetzt“ fliegt raus und wird durch einen neuen Deal ersetzt.

{{BARTER_OLD}}

### 9.2 Neue Deals ({{NDEALS}} inklusive Karawane)

{{BARTER_NEW}}

## 10. Tauschbrett

Neues Brett im Camp (kein Gebäude, steht neben dem Trader Post). Man legt 3 Tauschwaren derselben Seltenheit ab, die einen gemeinsamen Tag haben, wählt diesen Tag und bekommt 1 zufällige Tauschware der nächsten Stufe mit demselben Tag. Höchstens 5 Tausche am Tag. Nie zu Unique.

{{SWAP}}

Im Schnitt verliert man etwa 20 % Wert. Dafür bekommt man gezielt, was man braucht (zum Beispiel Electric für die Werkbank).

## 11. Dust Caravan

Ein Wanderhändler kommt nach jedem 4. Raid (egal ob überlebt) und bleibt 2 Raids lang. Er bringt 4 Angebote aus einem Pool, gewürfelt mit der Raid-Nummer als Seed. Er kauft Intel zu 130 % und Trophäen zu 100 %, sonst nichts. Kristalle gibt es höchstens 20 pro Woche über die Karawane (GDD: Kristalle sind erspielbar, dürfen aber nicht ausufern; Orhan hat am 20.12. die Senkung von 40 auf 20 nach `docs/analyse-progression.md` F7 bestätigt, Wert `crystalWeeklyCap` in `data.js`).

{{CARAVAN}}

## 12. Sammlungen

Am Ältestenplatz gibt es eine Wand mit Sammlungen. Man gibt je ein Stück ab (es wird verbraucht) und bekommt einen Bonus für 10 Raids. Danach lässt sich die Sammlung neu füllen (Orhan: Boni nur auf Zeit, sonst zu stark). Das ist die große Senke für seltene Items und gibt Funden einen Wert über Münzen hinaus. Kein Quest: die Wand zeigt, was fehlt, mehr nicht.

{{COLL}}

## 13. Loot-Verteilung

Gewichte für Item-Würfe in Containern. Unique kommt nur vom Boss. Bosse geben laut GDD mindestens Epic.

{{LOOT}}

Nacht (Haken für Tag-Nacht Teil 3): Gewichte ab Rare × 1,3.

{{CONT}}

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
| W2 Tauschwaren | {{NBARTER}} Items, Loot-Tabellen mit Tags je Container und Map, Boss-Trophäen | EditMode: Loot-Gewichte, Boss-Drop; Play Mode: Funde im Raid |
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
