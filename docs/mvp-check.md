# MVP-Check: Ist Dustline spielbar, und macht es Spaß?

Stand 2026-12-20 (nach Commit `f199677`). Frage von Orhan: „Ist das Spiel schon so spielbar, ob der MVP erreicht ist, und könnte es Spaß machen?“ Die Industrial Zone fehlt bekannt und wird hier nicht gegen das Spiel gerechnet.

Methode: GDD, Pläne und Übergaben gelesen, jede Aussage über den Stand im Code oder in den Assets nachgeschaut (Grep/Read), Kampfwerte aus den `.asset`-Dateien ausgelesen und mit Node gerechnet, Wirtschaft mit `tools/economy/sim/` für den **heutigen** Code-Stand neu simuliert. Nicht gespielt, kein Editor.

Kennzeichnung:

- **[Code]**: im Code oder in einem Asset nachgesehen
- **[Play]**: laut `next-session.md`/`session-notes.md` von einer früheren Session im Play Mode gesehen (meist per Skript ausgelöst, nicht mit echtem Touch)
- **[Test]**: nur EditMode-Tests
- **[Sim]**: Ergebnis der Wirtschafts-Simulation (Annahmen in `tools/economy/sim/config.js`)
- **[geschätzt]**: eigene Schätzung, im Playtest prüfen

## 1. Urteil

**MVP: fast erreicht, etwa 80 % des GDD-Umfangs (ohne Industrial gerechnet etwa 85 %).**

Der Kreislauf Camp → Raid → Extraktion oder Tod → Camp läuft vollständig und hat schon mehr Meta-Spiel als ein typischer MVP (Season Pass, Tag/Nacht, Minimap, Ansehen, Kisten, Verschleiß, Cheat-Arena). Drei Dinge fehlen, bevor man „MVP erreicht“ sagen kann:

1. **Es gibt noch keinen einzigen Build auf einem Handy.** Build-Target ist Standalone, Performance wurde nur im Editor gemessen (Camp etwa 500 Draw Calls).
2. **Niemand hat das Spiel am Stück mit Touch gespielt.** Viele Teile sind nur per Skript oder EditMode-Test geprüft (Reparieren, Safe im Raid, Gebäude-Upgrade, Spenden, Skill-Effekte im Raid, Ausrüsten im Raid).
3. **Das Level-Tempo bricht nach dem Tutorial ein.** Die Level-Tore (T2, T4) sind gebaut, die XP-Quellen, mit denen die Analyse gerechnet hat (Tages-/Wochenaufträge, 90 Quests), aber nicht. Siehe P0-3.

### Spaß-Prognose

**Die erste Stunde macht wahrscheinlich Spaß, wenn sich das Zielen mit dem Daumen gut anfühlt. Über mehrere Tage hält das Spiel heute eher nicht, weil die Ziele zu weit weg sind und der Kampf zu wenig Druck macht.**

Stärkste Haken (im Code vorhanden):

1. **Kisten und Leichen durchsuchen**, mit Aufdecken nach Seltenheitsfarbe und Rucksack-Tetris im Raster (Duckov-Gefühl). Suburbs: 27 Kisten, 21 Gegnerleichen [Code].
2. **Eine klare Waffenleiter**: Revolver 33 → Rattler 64 → Dustline AR 107 Schaden pro Sekunde, 13 Spielerwaffen [Code]. Jeder Kauf fühlt sich deutlich stärker an.
3. **Das Camp wächst aus dem Nichts**: Zelt, dann Gebäude, Händler ziehen ein, 4 Gebäude mit je 10 Stufen und Echtzeit-Timern [Code].
4. **Lebendige Trupps in Suburbs**: Wache, Lagerfeuer, Patrouille, Lärm holt Nachbarn, Suche, Rückkehr [Code, Play].
5. **Nacht-Raids mit Taschenlampe** als Stimmungswechsel [Code, Play].
6. **Tägliche Gründe** zum Reinschauen: Tagesbonus, Season Pass mit Aufgaben, Bau-Timer, Ansehen als Endlos-Senke [Code].

Größte Spaß-Killer:

1. **Nach dem Tutorial gibt es etwa eine Stunde lang kein Level-up** (Level 3 braucht 528 XP, ein Valeria-Raid gibt etwa 50) [Code, geschätzt]. Der Skill-Baum, der gerade gebaut wurde, wird kaum benutzt.
2. **Der Kampf hat wahrscheinlich zu wenig Druck.** Gegner zielen auf die aktuelle Position, ihre Kugeln fliegen nur 13 m/s. Wer seitlich läuft, wird kaum getroffen [Code, gerechnet]. Dazu bis zu 80 % Rüstung im Spätspiel.
3. **Es fehlt ein sichtbares „nächstes Ziel“ im Camp.** Ziele stehen nur in den Händlerfenstern und als rote Punkte.
4. **Valeria wirkt statisch**: kein NavMesh, keine Trupps, Gegner stehen herum, bis man sie sieht, nur ein Ausgang [Code].
5. **Keine Musik und keine Umgebungsgeräusche** (Ordner `Audio` ist leer), nur synthetisierte Kampfgeräusche [Code].
6. **Das Spätspiel ist zu leicht**: Die Rail Gun tötet jeden normalen Gegner mit einem Schuss, und ohne Industrial gibt es keine härteren Gegner [Code].

## 2. MVP-Checkliste (GDD gegen Code)

| # | GDD-Punkt | Status | Beleg | Geprüft |
| --- | --- | --- | --- | --- |
| 1 | Kreislauf Basis → Raid → Loot sichern/verlieren → Basis | fertig | `RaidManager`, `HubController`, `GameSession` | Code, Play |
| 2 | Twin-Stick: rechter Stick zielt und schießt, Maus am PC | fertig | `PlayerWeapon.TryReadAim`, Zielhilfe-Linie, kein Auto-Zielen | Code; Touch nie getestet |
| 3 | Ausweichen 0,6 s / 0,3 s unverwundbar / 3 s Abklingzeit | fertig | `DodgeAbility` (Werte gleich), Skill „Evasion“ −0,75 s | Code, gemessen (Session 3) |
| 4 | Waffenklassen Pistole, Gewehr | fertig, übertroffen | 13 Spielerwaffen in `ScriptableObjects/Weapons`, Munitionsarten Standard/AP/HP | Code |
| 5 | Raid-Inventar, Auto-Sort, Tap-to-Equip | fertig | `GridInventory`, `InventoryWindow`, Rucksäcke 15 bis 42 Zellen | Code, Play; Equip im Raid nie von Hand angetippt |
| 6 | Loot-Kategorien (Verbrauch, Material, Wertsachen, Ausrüstung) | fertig, übertroffen | `ItemCategory` + Barter, Component; 231 Items im Katalog | Code |
| 7 | Lärm lockt Gegner an | teilweise | `NoiseBus` (Schuss 22 m, Explosion 28 m) wirkt nur auf Trupps (`SquadBrain`); Valeria hat keine Trupps | Code |
| 8 | Tod: Raid-Inventar weg, sicherer Container bleibt | fertig | `RaidManager`, `SafeBox` (3 + Locker-Level, +5 Skill), dazu Verschleiß 25 % je Tod (`GearWear`) und seit 24.12. zufälliger Verlust getragener Teile (`GearLoss`) | Code, Test |
| 9 | Container 4 Plätze, upgradebar | fertig | `BuildingLevels.SafeSlots` = 3 + Level (4 bis 13) | Code, Test |
| 10 | Versicherung gegen Kristalle | fehlt | kein Treffer für „insurance“ im Code | Code |
| 11 | 3 Maps mit steigender Schwierigkeit | teilweise (2 von 3) | `RaidMaps`: Valeria (`Raid.unity`), Suburbs (`Raid_Suburbs.unity`), Industrial „Coming soon“ | Code |
| 12 | Map-Bosse an festen Stellen, Beute ab Episch | teilweise (2 von 3) | Scrap Warlord 520 HP (Valeria), Block Captain 650 HP (Suburbs) | Code, Play |
| 13 | 6 Gegnertypen (3 Fernkampf, Tank, Stürmer, Sprengstoff) | teilweise (4 von 6) | Scavenger, Raider, Rifleman, Shotgunner; alle sind `RangedEnemy` mit anderen Werten. **Tank und Sprengstoff fehlen.** | Code |
| 14 | 4 Gebäude mit je 5 Leveln | fertig, übertroffen | `BuildingLevels` 10 Level, 2 Baumeister, Skip mit Kristallen | Code, Test; Upgrade nie im Play Mode ausgelöst |
| 15 | Skill-Baum 3 Zweige × 4 Skills × 5 Stufen | fertig | `Profile/SkillTree.cs`, Effekte in Waffe, Heilung, Lärm, Extraktion, Safe | Code, Test, Screenshot; nie im Raid gespielt |
| 16 | 6 Seltenheitsstufen mit Farben | fertig | `Rarity` bis `Unique` | Code |
| 17 | Coins, Kristalle, Rohstoffe | fertig | `Wallet`, `Currency`, Scrap/Cloth/Metal/Electronics | Code |
| 18 | Schmieden (Craften) | fertig | `CraftingService`, `RecipeCatalog`, Reparatur `GearRepair` | Code, Test; Repair-Reiter nie angesehen |
| 19 | Händler | fertig, übertroffen | 4 Händler mit Rängen, Rang-Quests, Barter (`TraderRanks`, `TradeService`) | Code, Play |
| 20 | Quests („mehr NPCs für Quests“) | teilweise | nur Rang-Quests der Händler; 90 Story-Quests und Tages-/Wochenaufträge aus dem Masterplan fehlen | Code |
| 21 | Raid-Dauer 3 bis 8 Minuten | teilweise | kein Raid-Timer, keine Eskalation; Dauer nie gemessen. Laufwege Suburbs 28 / 46 / 57 s | Code |
| 22 | Tutorial | fertig | Raid-Tutorial (7 Schritte, `TutorialDirector`) und Camp-Tutorial (10 Schritte, `CampScript`/`HubGuide`) | Code, Play |
| 23 | Offline-Spielstand | fertig | `SaveService` schreibt `save.tmp`, behält `save.bak`, liest beide als Rückfall | Code |
| 24 | Android 10 / iOS 16, Tablets | teilweise | PlayerSettings gesetzt, aber **nie für Android gebaut**, kein Gerätetest | Doku |
| 25 | Premium-Währung, nie Pay-to-Win | teilweise | Kristalle heute nur erspielt (Tutorial 30, Tag 7 = 10, Pass 25); Kisten enthalten aber Top-Waffen (siehe P1-7) | Code |

Wertung: 17 fertig, 7 teilweise, 1 fehlt = (17 + 3,5) / 25 = **82 %**. Wenn Map 3 und Boss 3 nicht zählen: etwa 86 %.

Über den GDD hinaus gebaut: Season Pass hinter dem Geschenk-Knopf, Tag/Nacht mit Taschenlampe, Minimap, Ansehen, Kristall-Kisten, Kosmetik und Look, Verschleiß und Reparatur, Cheat-Menü mit Arena und Aufnahme-Modus, Cutaway-Innenräume.

Was nur als Daten oder Doku existiert: Karawane (nur `crystalWeeklyCap`), Story-Questline (Masterplan), Content-Packs außer dem Pass (LiveOps-Konzept), Nacht Teil 3 (stärkere Gegner, mehr Beute), Werkbank (W3).

## 3. Kern-Schleife im Detail

### 3.1 Kampf (Moment zu Moment)

Spieler [Code]: 100 HP (+20 mit Toughness 5), 4 m/s, Ausweichen 3,6 m. Schießen, solange der rechte Stick gedrückt ist, Streuung je Waffe, **kein Rückstoß, keine Zielhilfe**, gelbe Ziel-Linie in Waffenreichweite. Nachladen automatisch bei leerem Magazin. Granaten fliegen ohne Zielen zum nächsten Gegner. Schnellheilung 1 s.

Rückmeldung [Code]: Treffer-Blitz, Schadenszahlen, Kamera-Wackeln, Hit-Stop, Rückstoß am Ziel, Mündungsfeuer, Leuchtspur, Kill-Serien, rote Rand-Warnung mit Herzschlag, Ergebnisbildschirm. Das ist für einen MVP sehr gut.

**Zeit bis zum Kill (Spieler gegen Gegner)**, Standardmunition, jeder Schuss trifft, Schrot mit 60 % der Kugeln, Treffer/Sekunden [Code, gerechnet]:

| Waffe (Preis) | DPS (Magazin) | Scavenger 40 | Rifleman 70 | Raider 85 | Shotgunner 100 | Warlord 520 | Captain 650 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Scrap Pistol (Start) | 22 (12) | 4 / 1,4 s | 7 / 2,7 s | 9 / 3,6 s | 10 / 4,0 s | 52 / 28,5 s | 65 / 35,8 s |
| Dust Revolver (380) | 33 (6) | 2 / 0,8 s | 3 / 1,6 s | 4 / 2,4 s | 4 / 2,4 s | 20 / 21,2 s | 25 / 27,2 s |
| Rattler SMG (750) | 64 (30) | 6 / 0,6 s | 10 / 1,0 s | 13 / 1,3 s | 15 / 1,5 s | 75 / 11,7 s | 93 / 15,5 s |
| Hand Cannon (950) | 56 (7) | 1 / 0 s | 2 / 0,8 s | 3 / 1,5 s | 3 / 1,5 s | 13 / 10,8 s | 16 / 14,8 s |
| Arc Pistol (1150) | 72 (20) | 3 / 0,5 s | 4 / 0,8 s | 5 / 1,0 s | 6 / 1,3 s | 29 / 8,2 s | 37 / 10,2 s |
| Hunting Rifle (1800) | 44 (5) | 1 / 0 s | 2 / 1,1 s | 2 / 1,1 s | 3 / 2,2 s | 11 / 15,8 s | 14 / 19,1 s |
| Ridge Carbine (2600) | 71 (15) | 2 / 0,5 s | 3 / 0,9 s | 3 / 0,9 s | 4 / 1,4 s | 17 / 9,4 s | 21 / 11,2 s |
| Dustline AR (4500) | 107 (30) | 3 / 0,3 s | 5 / 0,6 s | 6 / 0,7 s | 7 / 0,8 s | 35 / 6,9 s | 44 / 8,1 s |
| Plasma Rifle (5200) | 114 (24) | 1 / 0 s | 2 / 0,3 s | 3 / 0,7 s | 3 / 0,7 s | 13 / 4,2 s | 17 / 5,6 s |
| Rail Gun (9000) | 88 (4) | 1 / 0 s | 1 / 0 s | 1 / 0 s | 1 / 0 s | 4 / 4,8 s | 5 / 9,2 s |
| Grinder LMG (nur Barter/Kiste) | 144 (80) | 4 / 0,3 s | 6 / 0,4 s | 7 / 0,5 s | 8 / 0,6 s | 40 / 3,5 s | 50 / 4,4 s |

**Gegner gegen Spieler** (100 HP, jede Kugel trifft, Zyklus = Vorwarnung + Salve + Pause) [Code, gerechnet]:

| Gegner | Schaden je Zyklus | Zyklus | DPS | tot nach, bei 0 / 12 / 40 / 80 % Rüstung |
| --- | --- | --- | --- | --- |
| Scavenger | 8 | 1,75 s | 4,6 | 22 / 25 / 37 / 109 s |
| Rifleman | 12 | 3,1 s | 3,9 | 26 / 29 / 43 / 129 s |
| Raider | 16 | 2,5 s | 6,4 | 16 / 18 / 26 / 78 s |
| Shotgunner | 21 | 2,4 s | 8,8 | 11 / 13 / 19 / 57 s |
| Scrap Warlord | 48 | 2,7 s | 17,6 | 6 / 6,5 / 9,5 / 28 s |
| Block Captain (+ Granaten) | 24 | 2,3 s | 10,3 | 10 / 11 / 16 / 48 s |

Befunde:

- **Der Spieler ist klar stärker**, das passt zu Mobile (Machtgefühl). Gefahr entsteht nur durch Gruppen: drei Raider = 19 DPS, also 5 bis 6 s bis zum Tod ohne Rüstung.
- **Ausweichen durch Laufen ist zu leicht** [Code, gerechnet]: Gegner zielen auf die aktuelle Position (`RangedEnemy.Fire`, kein Vorhalten), ihre Kugeln fliegen 13 m/s (alle Gegnerwaffen). Auf 8 m ist die Kugel 0,62 s unterwegs, der Spieler läuft in der Zeit 2,5 m quer; das Trefferfenster ist etwa ±0,55 m (Kugelradius 0,15 + Körper). Seitlich laufen macht fast immun, die Ausweich-Taste wird selten gebraucht. Das muss der Playtest bestätigen (Streuung und mehrere Schützen treffen trotzdem).
- **Rüstung bis 80 %**: Warlord Plate 0,42 + Riot Helmet 0,22 + Heavy Boots 0,16 = 0,80, genau die Obergrenze in `Equipment.DamageReduction`. Damit braucht ein Raider 78 s Dauerfeuer.
- **Waffenwerte**: Die Hunting Rifle (1800) hat weniger DPS als die Arc Pistol (1150). Die Rail Gun kostet das Doppelte der AR und hat weniger DPS (nur Einzelschuss-Stärke). Der Grinder ist die beste Waffe und nur über Barter oder Kisten zu bekommen.
- **Gegner-Vielfalt**: alle 4 Typen sind dieselbe KI mit anderem Abstand und Salventakt. Der Shotgunner ist ein halber Stürmer (Abstand 2,5 bis 5 m). Es gibt keinen Gegner, der den Spieler zum Bewegen zwingt (Tank, Sprengstoff, Granatenwerfer außer den Bossen).
- Gegner schießen nur, wenn sie im Bild sind (`IsOnScreen`). Das ist fair. In Suburbs schießen sie nur mit freier Linie (NavMesh). In Valeria gibt es kein NavMesh, dort schießen sie auch gegen Deckung und können an Wänden hängen bleiben (Session 5, offen).

### 3.2 Raid-Tempo

| | Valeria | Suburbs |
| --- | --- | --- |
| Größe | klein (Start bei −16/−16, Ausgang bei 16/16) | 160 × 160 m |
| Gegner | 7 (4 Scavenger, 2 Raider, Warlord), ohne Trupps | 21 in 8 Trupps mit Routinen |
| Kisten | 16 + 5 lose Funde | 27 |
| Ausgänge | 1 | 3 (28 / 46 / 57 s Laufweg) |
| Boss | Scrap Warlord 520 HP | Block Captain 650 HP + 2 Wachen |

[Code, Szenen-Dateien gezählt]

- **Es gibt keinen Timer und keine Eskalation.** Ohne Druck ist „alles leer räumen“ immer die beste und sichere Strategie. Ein Raid wird mit der Zeit Routine, die Entscheidung „noch eine Kiste oder raus?“ hängt nur am Rucksackplatz.
- Mit der Startpistole braucht der Warlord 52 Treffer, mit Fehlschüssen etwa 70 Patronen. Notmunition ist 30, Startmunition einmalig 60. Ein neuer Spieler schafft den Boss also erst mit gekaufter Munition (2 Münzen je Schuss). Das ist ok, sollte aber im Briefing stehen.

### 3.3 Risiko und Belohnung

- Tod [Code]: Rucksack weg, getragene Waffe und Rüstung bleiben, verlieren aber 25 % Haltbarkeit. Reparatur = 20 % des Kaufpreises × verlorener Anteil, also 5 % des Kaufpreises (Rail Gun 450 Münzen). Safe-Inhalt bleibt. **Seit 24.12.:** je Teil 30 % Verlust, höchstens 2 (`GearLoss`).
- Die Simulation für heute zeigt: ein Tod kostet etwa 0,8 bis 1,1 Raid-Gewinne [Sim]. Das ist gesund für Mobile.
- **Lücke: Spiel schließen rettet vor dem Tod.** `RaidManager.Start` hält den Spielstand an (`GameSession.Hold(true)`), „closing the game in the middle leaves the save as before the raid“. Wer kurz vor dem Tod die App beendet, verliert nur Zeit, keinen Loot, keine Ausrüstung, keinen Verschleiß [Code]. Auf dem Handy liegt das nahe (App wischen).
- Im Spätspiel schützt der Safe bis 18 Zellen (13 + Hidden pocket 5). Bei einem Scout Pack (30 Zellen) sind die wertvollsten Funde fast immer sicher, der Tod verliert seinen Stachel.

### 3.4 Meta-Schleife

Gebaut [Code]: Camp mit freiem Bauen, 4 Gebäude × 10 Level (Kosten `500 × 1,75^(L−2)`, 5 min bis 24 h, Level-Tore 2 bis 38), 4 Händler mit Rängen und Level-Toren, Schmieden mit Warteschlange, Reparatur, Skill-Baum (72 Punkte, Reset mit steigenden Kosten), Season Pass (30 Stufen, 8 Wochen), Tagesbonus (Serie bleibt bei Fehltag), Ansehen (Endlos-Senke), Kisten für Kristalle, Kosmetik.

**Simulation des heutigen Code-Stands** (Szenario `fix` ohne Industrial, ohne Quests, ohne Tages-/Wochenaufträge, ohne Karawane und Sammlungen; 200 Läufe, Median) [Sim]:

| Spielertyp | Level Tag 7 | Level Tag 30 | Level 10 ab Tag | Waffe T3 ab Tag | Wand-Tage (von 180) |
| --- | --- | --- | --- | --- | --- |
| Gelegenheit (20 min, ungeübt) | 2 | 4 | 147 | nie | 64 |
| Regelmäßig (60 min) | 5 | 9 | 32 | 49 | 85 |
| Regelmäßig ungeübt | 4 | 9 | 37 | 58 | 81 |
| Hardcore (180 min) | 9 | 17 | 9 | 13 | 112 |

Zum Vergleich der Plan mit allen Empfehlungen (`analyse-progression.md`, 4.1/4.2): Regelmäßig Level 26 an Tag 30, Waffe T3 an Tag 9, 32 Wand-Tage. **Der heutige Stand hat die Bremsen der Analyse (Level-Tore) ohne die XP-Quellen (F9).** Ergebnis: fast die Hälfte der Tage hat das nächste Ziel mehr als eine Woche entfernt.

Gegenproben mit derselben Simulation [Sim]:

- **Mit 4 Tagesaufträgen à 400 XP** (Masterplan 11.1, F9): Regelmäßig Level 10 an Tag 8, Waffe T3 an Tag 13, Wand-Tage 63; Gelegenheit Level 10 an Tag 20.
- **Nur Raid-XP verdreifacht** (Kill 15, Extraktion 60, Lootwert/10): Regelmäßig Level 10 an Tag 10, Waffe T3 an Tag 17, Wand-Tage 69.
- **Raid-XP wie in P0-3** (Kill 12, Extraktion 50, Lootwert/15): Regelmäßig Level 10 an Tag 13, Waffe T3 an Tag 22; Wand-Tage bleiben aber bei 83, weil dann das Geld zur Wand wird (Gebäude-Level 8 bis 10 kosten 14 000 bis 44 000 Münzen, und ohne Quests fehlen deren Münzen).

Heißt: Mehr Raid-XP repariert den **Anfang**, die Tagesaufträge (mit Münzen und XP) reparieren die **Mitte**. Beides wird gebraucht.

### 3.5 Die ersten 30 Minuten und die ersten 3 Tage

Ablauf laut Code [Code, geschätzt]:

1. Ladebild 3 s, Geschichte mit Mara, Tutorial-Raid (Ruine, Wachposten, Gegner, Leiche, Sortieren, Heilen, Ausgang). Belohnung: genau ein Level, 150 Münzen, 30 Kristalle. Etwa 4 Minuten.
2. Camp-Tutorial in 10 Schritten (Storage, Weapon Forge, Armor Forge, Locker, Trader Post, Craften, Handeln, Raid). Fehlende Münzen legt Mara dazu. Etwa 5 bis 8 Minuten.
3. Danach etwa 3 Valeria-Raids (3,5 min Raid + 2,5 min Camp) mit der Scrap Pistol. Je etwa 50 XP (6 Kills × 5 + 15 + Lootwert/30).

Nach 30 Minuten: Level 2, etwa 150 von 528 XP für Level 3. **Das nächste Level-up kommt nach etwa 10 weiteren Raids, also nach rund einer Stunde.** Mobile-Spiele geben in der ersten halben Stunde üblicherweise 3 bis 5 Level-ups.

Erste 3 Tage (Regelmäßig, 60 min am Tag) [Sim]: Tag 3 Level 3, 925 Münzen, Waffe T1, Gebäude-Summe 10. Käufe kommen alle 1 bis 2 Raids (Rucksack, Revolver, Weste), das trägt. Ab Tag 7 bis 14 wird es zäh: Weapon Dealer Rang 2 braucht Level 5, Rang 3 Level 12.

### 3.6 Session-Länge (Mobile)

Ein Raid 3 bis 6 Minuten plus Camp: eine Runde in der Bahn (5 bis 10 Minuten) passt [geschätzt]. Gut: Bau-Timer und Schmiede laufen offline weiter, die Rückkehr am nächsten Tag hat immer etwas abzuholen. Schwach: Im Camp gibt es sehr viele Fenster (Shop, Camp, Charakter, Storage, Händler, Schmiede, Geschenk, Look, Einstellungen), das kostet zwischen den Raids Zeit.

### 3.7 Klarheit der Ziele

- Im Raid: Minimap mit Ausgängen, grüne Rauchfackel, Boss-Leiste [Code].
- Im Camp: rote Punkte am Hammer (Upgrade möglich) und am Geschenk (Pass), HubGuide öffnet bei freien Punkten den Skill-Baum [Code]. **Es gibt keine Zeile „Nächstes Ziel“.** Die Rang-Aufgaben der Händler sieht man nur im Händlerfenster, im Raid gar nicht.

### 3.8 Ton

Der Ordner `Assets/_Project/Audio` ist leer, es gibt keine Musik und keine Umgebungsgeräusche. Die synthetisierten Kampfgeräusche aus `FxSynth` (Schuss, Nachladen, Klick, Herzschlag, Explosion) sind noch da [Code]. Ohne sie würde der Kampf deutlich schwächer wirken; sie sollten bleiben, auch wenn keine neuen dazukommen. Für Shorts wird ohnehin im Schnitt vertont.

### 3.9 Touch und Oberfläche

Bedienung: linker Stick laufen, rechter Stick zielen und schießen, Knöpfe für Ausweichen, Granate, Nachladen, Heilen, Lampe, Rucksack, Minimap [Code]. Referenzauflösung 1660 × 934, Screenshots bei 2340 × 1080 [Play]. **Mit echten Daumen nie getestet**: Rastergröße im Inventar (Zelle 92 bis 190 px), Drei-Finger-Geste, Antippen von Equip/Take off. Bekannt: Die große Minimap deckt die Munitionsanzeige teilweise ab, auf 21:9 rückt der Lampen-Knopf an die Karte.

### 3.10 Performance

Gemessen nur im Editor [Doku]: Suburbs 84 bis 152 Draw Calls draußen, 175 bis 207 in Gebäuden (Ziel 160), Camp etwa 500. Schatten 24 m mit einer Kaskade, MSAA 4x, Forward mit 4 Zusatzlichtern. Figuren werden zur Laufzeit zu einem Mesh gebacken. **Das Camp ist das größte Risiko**, nicht der Raid.

### 3.11 Monetarisierung

Kristalle heute nur erspielt: Start 20, Tutorial 30, Tag 7 des Bonus 10, Pass gratis 25, Pass Premium 120 (bei Kauf für 180) [Code, Pass-Sim]. Senken: Gebäude-Skip (1 je 15 min), Kisten 25 bis 220, Pass 180, Kosmetik, Deko. Ein Gratisspieler hat in Saison 1 etwa 155 Kristalle, der Premium-Pass (180) ist damit knapp außer Reichweite. Das ist ok, solange es kein Echtgeld gibt. **Kritisch für später**: Warlord Vault, Armory Crate und Treasure Chest enthalten Rail Gun, Dustline AR, Plasma Rifle und Grinder LMG, ohne Level-Tor (`Crates.cs`). Kisten umgehen damit die Level-Tore aus T2, und mit Echtgeld wäre das Pay-to-Win (GDD: „darf nie pay-to-win sein“).

### 3.12 Spielstand

`SaveService` schreibt erst `save.tmp`, behält `save.bak`, liest beim Laden alle drei als Rückfall [Code]. Während des Raids wird nichts gespeichert. Das ist sicher gegen Abstürze, öffnet aber die Lücke aus 3.3. Pass-Uhr mit Hochwassermarke gegen Zeitreisen (`LiveClock`) [Code].

### 3.13 Bekannte offene Punkte aus den Notizen

- Schaukel schwebt, Gated Community (Sunset Heights) zu geschlossen (Orhan, läuft in einer anderen Session).
- `quest_daily` und `quest_weekly` werden nie gesendet, die Pass-Simulation hat sie aber mitgerechnet.
- Nacht ist dunkler und schwerer, bringt aber außer Pass-Punkten nichts (Teil 3 fehlt).
- Abgelegtes mitgebrachtes Gear zählt bei Extraktion als Beute (Session C3, offen).
- Cheat-Menü ist in jedem Development Build per drei Finger erreichbar (`CheatFlags.Allowed = isEditor || isDebugBuild`).

## 4. Prioritäten

### P0: vor jedem Test mit anderen Leuten

| # | Was | Vorschlag |
| --- | --- | --- |
| P0-1 | **Kein Handy-Build** | Android-Modul, Build-Target Android, ein Development Build auf einem 2 bis 3 Jahre alten Mittelklasse-Handy. Messen: FPS im Camp, in Suburbs am Dorfplatz und im Supermarkt, nachts mit Lampe, Temperatur nach 20 min. Ziel 30 FPS stabil. Wenn das Camp darunter liegt: Camp-Kleinkram wie in Suburbs pro Chunk verschmelzen. |
| P0-2 | **Kein Durchlauf von Hand** | Einmal frischer Spielstand bis zum fünften Raid mit Maus/Touch, ohne Skript (Playtest-Plan unten). Besonders: Ausrüsten im Raid, Reparieren, „To safe“, Gebäude-Upgrade mit Skip, Spenden, Skillpunkt, Pass abholen. |
| P0-3 | **XP-Loch nach dem Tutorial** (für jeden Test, der länger als einen Abend geht) | Sofort ohne neues System: `RaidRewards` XpPerKill 5 → 12, XpExtractBonus 15 → 50, LootValueDivisor 30 → 15. Valeria-Raid dann etwa 135 statt 50 XP, Level 3 nach 4 statt 10 Raids. Simulation: Regelmäßig Level 10 an Tag 13 statt 32, Waffe T3 an Tag 22 statt 49 (`node tools/economy/sim/sim.js fix --set industrial=false --set quests=null --set dailies=null --set weeklies=null --set caravan=null --set collections=null --set xp.perKill=12 --set xp.extractBonus=50 --set xp.lootDivisor=15`). Die Wand-Tage in der Mitte löst das nicht, dafür P1-1; danach die Raid-XP wieder etwas senken. |

### P1: vor einem längeren Test (Freunde, interne Testphase)

| # | Was | Vorschlag |
| --- | --- | --- |
| P1-1 | Tages- und Wochenaufträge fehlen | Masterplan 11.1/11.2: 4 Tagesaufträge (je ~130 Münzen, 400 XP), 4 Wochenaufträge (2 Kristalle, ~425 Münzen, 2000 XP). Sendet dann `quest_daily`/`quest_weekly` an den Pass. Laut Simulation der wirksamste einzelne Hebel (Level 10 an Tag 8 statt 32). Ort: in den Geschenk-Knopf als vierter Reiter oder an Maras Aushang. |
| P1-2 | Kein „nächstes Ziel“ | Eine Zeile im Camp-HUD unter der Profilkarte: das nächste erreichbare Ziel (Rang-Aufgabe mit Fortschritt „Extract in Suburbs 1/2“, sonst Gebäude-Upgrade, sonst Skillpunkt). Antippen öffnet das passende Fenster. Dieselbe Zeile klein im Raid-HUD. |
| P1-3 | Seitlich laufen macht fast immun | Vorhalten für Raider, Rifleman und Captain: Ziel = Position + Geschwindigkeit × Flugzeit × 0,5. Rifleman-Kugel 13 → 18 m/s. Scavenger bleiben dumm (Lernkurve). Erst nach dem Playtest entscheiden (Frage 1 unten). |
| P1-4 | Rüstung bis 80 % | Rüstungsteile multiplikativ verrechnen: `1 − (1 − 0,42)(1 − 0,22)(1 − 0,16)` = 62 %, oder Obergrenze 0,6. |
| P1-5 | Valeria ist statisch | NavMesh für Valeria backen, 2 bis 3 kleine Trupps mit Routinen (Lager, Wache) wie in `SuburbsLayout`, zweiter Ausgang. Damit wirkt auch Lärm dort. |
| P1-6 | App schließen rettet vor dem Tod | Beim Raid-Start ein Feld `raidInProgress` speichern (einmal schreiben ist erlaubt). Beim nächsten Laden, wenn es noch gesetzt ist: als „Flucht“ werten (Rucksack weg, 10 % Verschleiß, Safe bleibt). Mildere Variante: nur Verschleiß. |
| P1-7 | Kisten umgehen Level-Tore | Waffen und Rüstung aus Kisten nur bis zur Stufe, die der Spieler beim Händler schon freigeschaltet hat; sonst Ersatz durch Münzwert oder Kosmetik. Spätestens vor Echtgeld Pflicht. |
| P1-8 | Kein Druck im Raid | Weiche Eskalation statt Timer: ab Minute 5 alle 90 s ein Verstärkungstrupp an der lautesten Stelle der letzten 30 s, Banner „Reinforcements incoming“. Valeria ab Minute 4. So bleibt „noch eine Kiste?“ eine echte Entscheidung. |
| P1-9 | Cheat-Menü in Test-Builds | Für externe Tester einen Build ohne Development-Haken nehmen oder `CheatFlags.Allowed` zusätzlich an einen Editor-Schalter hängen. |

### P2: danach

| # | Was | Vorschlag |
| --- | --- | --- |
| P2-1 | Nacht ohne Belohnung | Nacht Teil 3: +25 % Lootwert, +25 % XP, Gegner +20 % HP. Sonst meiden Spieler die Nacht. |
| P2-2 | Spätspiel zu leicht | Ohne Industrial: „Veteran“-Varianten in Sunset Heights (+40 % HP, Vorhalten 0,7), oder Kontrakt-Raids mit Hitze (LiveOps 2.1). |
| P2-3 | Tank und Sprengstoff fehlen | Tank als `RangedEnemy` mit 300 HP, 2 m/s, Abstand 0 bis 4 m. Sprengstoff braucht eigenes Verhalten (läuft hin, 1 s Vorwarnung, Explosion 4 m, 45 Schaden, Lärm 28 m). |
| P2-4 | Waffenwerte | Hunting Rifle auf 1200 senken oder Schaden 48 → 60; Rail Gun Feuerpause 1,6 → 1,3 s, damit sie mehr ist als ein teureres Einzelschuss-Gewehr. |
| P2-5 | Safe im Spätspiel zu groß | Hidden pocket +5 → +3, oder Safe nur für Wertsachen und Tauschwaren. |
| P2-6 | Ton | Synth-Geräusche behalten. Wenn Orhan es später will: eine Umgebungsschleife je Map und je ein kurzer Klang für Extraktion und Tod. |
| P2-7 | Versicherung | Aus dem MVP streichen und im GDD vermerken; der Safe erfüllt die Rolle. |
| P2-8 | Pass Premium für Gratisspieler | Mit ~155 Kristallen pro Saison knapp unter 180. Entweder so lassen (Absicht) oder 10 Kristalle mehr auf die Gratis-Spur. |
| P2-9 | Oberfläche | Große Minimap über der Munitionsanzeige, Lampen-Knopf auf 21:9, Draw Calls in Suburbs-Gebäuden. |

## 5. Playtest-Plan (20 Minuten, Orhan)

Vorbereitung (2 min): Spielstand sichern (`%USERPROFILE%\AppData\LocalLow\Otigo\Dustline\save.json` und `save.bak`), dann `Dustline > New Game (keeps a backup)`, „Fresh Start“ und „Skip Tutorial“ aus. Game View auf 2340 × 1080. Am besten auf dem Handy, sonst mit Maus. Stoppuhr und dieser Zettel daneben.

| Minute | Was tun | Worauf achten, was aufschreiben |
| --- | --- | --- |
| 0 bis 4 | Tutorial-Raid spielen, ohne die Texte genau zu lesen | Zeit bis Ausgang (Ziel unter 4 min). Wusste ich ohne Text, was zu tun ist? Trifft der rechte Stick, wo ich hinwill? |
| 4 bis 10 | Camp-Tutorial durchklicken | Zeit bis zum zweiten Raid (Ziel unter 6 min). Zahl der Fenster, die ich nicht verstanden habe. Wurde ich irgendwo festgehalten? |
| 10 bis 14 | Valeria mit der Scrap Pistol. Erste Hälfte: gegen einen Raider stehen bleiben und schießen. Zweite Hälfte: beim nächsten Gegner nur seitlich laufen und schießen | Wie oft wurde ich im Stehen getroffen, wie oft beim Laufen? (Frage 1). Gefühl beim Durchsuchen: Wartezeit ok? Patronen nach dem Raid (Charakter > Statistik: Schüsse/Treffer). Raid-Dauer. |
| 14 bis 16 | Zurück im Camp: Skillpunkt setzen, ein Gebäude-Upgrade starten und skippen, Geschenk öffnen, Pass-Stufe abholen | Finde ich jedes davon ohne Suchen? Zeigt mir etwas, was ich als Nächstes tun soll? |
| 16 bis 20 | Cheat-Menü (F1): Level 8, Rattler SMG, Scout Pack, 120 Patronen (simuliert Tag 3). Suburbs bei Nacht. Einen Trupp mit einem Schuss anlocken, dann absichtlich am Captain sterben, vorher 2 Items in den Safe legen | Kommen die Nachbarn? Sehe ich Gegner nachts mit Lampe? Todesbildschirm verständlich? Danach: Safe-Items da? Haltbarkeit 75 %? Reparaturpreis in der Schmiede sichtbar? |

Am Ende ehrlich in einem Satz je Frage: „Wollte ich noch einen Raid spielen?“ (1 bis 5), „Was hat genervt?“, „Was war der beste Moment?“. Wenn möglich: FPS-Anzeige im Camp und am Dorfplatz notieren.

## 6. Fragen, die nur echtes Spielen beantwortet

1. Macht seitliches Laufen wirklich fast immun, oder treffen Streuung und mehrere Schützen genug? (entscheidet P1-3)
2. Ist manuelles Zielen mit dem Daumen bei 3° Streuung präzise genug, oder braucht es eine leichte Zielhilfe (z. B. 5° Magnet nur am Handy)?
3. Sind 4 m/s auf einer 160-m-Map zu langsam? Fühlt sich der Weg zum Rail Crossing (57 s) lang an?
4. Ist die Vorwarnung der Gegner (0,35 bis 0,7 s) auf dem Handy-Bildschirm lesbar?
5. Wie viele „guter Fund“-Momente hat ein Raid? Reicht das, um den nächsten zu starten?
6. Wie lang dauert ein Valeria- und ein Suburbs-Raid wirklich (GDD: 3 bis 4 und 5 bis 6 min)?
7. Ist das Camp-Tutorial mit 10 Schritten zu lang vor dem zweiten Raid?
8. Funktioniert das Inventar-Raster mit Daumen (Zellen, Antippen, Doppeltippen)?
9. Fühlt sich der Tod fair an, und tut er genug weh?
10. Ist die Nacht auf einem echten Handy-Display (Helligkeit, Spiegelung draußen) spielbar?
11. FPS, Temperatur und Akku nach 20 Minuten.
12. Verwirrt der Cutaway in Häusern, oder hilft er?
13. Gibt es nach dem dritten Raid noch die Lust auf einen vierten, und warum (oder warum nicht)?

## 7. Was in diesem Check geprüft und was angenommen wurde

- **Im Code geprüft**: alle Waffen-, Gegner-, Rüstungs-, Munitions- und Heil-Werte (Asset-Dateien), Gegner- und Kistenzahl je Szene, Zielen und Schießen (`PlayerWeapon`), Gegner-Schießen (`RangedEnemy`), Rüstungs-Obergrenze (`Equipment`), Safe-Größe (`BuildingLevels`), Kristall-Quellen und -Senken, Kisteninhalt (`Crates.cs`), Spielstand (`SaveService`, `RaidManager`), Cheat-Freigabe, Raid-XP (`RaidRewards`), fehlende Teile (Versicherung, Tank, Sprengstoff, Timer, Tagesaufträge, Musik).
- **Gerechnet** (Node, Scratchpad, nicht im Repo): Zeit bis zum Kill beidseitig, Seitwärts-Ausweichen gegen Kugelflugzeit.
- **Simuliert**: heutiger Stand und zwei Gegenproben mit `tools/economy/sim/sim.js`. Spielertypen, Todesraten, Funde je Raid und Hub-Zeit sind Annahmen der Simulation.
- **Aus den Notizen übernommen, nicht selbst gesehen**: alles mit [Play], Draw-Call-Zahlen, Laufzeiten in Suburbs.
- **Geschätzt**: Dauer von Tutorial und Camp-Tutorial, XP der ersten 30 Minuten, Treffer-Wirkung beim Seitwärtslaufen in echt, Spaß-Prognose.

## 8. Status (20.12.)

- **P0-3 erledigt:** Raid-XP 12 / 50 / Lootwert ÷ 15. Simulation Regelmäßig mit Aufträgen: Level 10 an Tag 7, Waffe T3 an Tag 11, Wand-Tage 46 (vorher 32 / 49 / 85).
- **P1-1 erledigt:** 3 Tages- und 4 Wochenaufträge (`Scripts/Orders`, `Resources/Orders`), Reiter „Orders“ im Geschenk-Fenster, `quest_daily`/`quest_weekly` an den Pass.
- **P1-2 erledigt:** Zeile „Nächstes Ziel“ im Camp und im Raid-Ergebnis (nicht im laufenden Raid-HUD).
- **P1-6 erledigt:** App schließen im Raid zählt beim nächsten Start als Tod (harte Variante).
- **P1-7 bleibt** (Entscheidung Orhan: Kisten dürfen Top-Waffen ohne Level-Tor geben).
- P2-1 (Nacht-Bonus) nicht gebaut: braucht Gegner-HP und Lootwert, also Kampf-Bereich.
- **P0-1 Camp-Performance erledigt (20.12.):** Draw Calls im Camp (Editor, PC-Asset) 456/394/826/847 → 200/180/250/266, mit Handy-Asset 100 bis 170; Kleinkram, Gebäude-Teile, Zaun, Szenerie und Gras verschmolzen, Animation nur im Bild (Details `next-session.md`). Am Gerät weiter ungemessen: der Handy-Build (P0-1) bleibt offen.

- **Befund 2, P1-3, P1-4 erledigt (Kampf):** Gegner halten vor, Kugeln 14–32 m/s, Ziel-Linie als Vorwarnung, Flanke im Trupp, Raider-Granate gegen Deckungs-Camper; Rüstung multiplikativ, höchstens 60 %; Rail Gun durchschlägt statt One-Shot (52 / 0,6 s). Zahlen in `next-session.md`.
- **Befund 4, P2-3 erledigt:** Tank, Bomber (Sprengstoff), Stürmer, Marksman mit eigenem Verhalten, Veteran- und Champion-Stufen; in Suburbs verteilt, Haken `EnemyRoster`/`EnemyTiers`/`SquadTiers` für Valeria. P2-4 nur für die Rail Gun (Hunting Rifle unverändert).
