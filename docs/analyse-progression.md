# Analyse: Progression, Grind und Wirtschaft über Monate

Stand: 2026-12-20. Auftrag von Orhan: prüfen, ob Spiel und Wirtschaft über Monate einen Reiz zum Weiterspielen erzeugen, ohne reine Zeitverschwendung zu sein. Geprüft wurde nicht im Spiel, sondern mit einer Simulation über die echten Zahlen aus Code, Assets und Spec.

Simulation: `tools/economy/sim/` (`config.js` = alle Annahmen, `sim.js` = Rechenwerk, `ergebnis.md` = volle Ausgabe mit allen Zeitreihen). Neu rechnen: `node tools/economy/sim/sim.js all --md tools/economy/sim/ergebnis.md`.

## 1. Kurzfassung

1. **Heute (Code-Stand) ist das Spiel für Vielspieler in 5 Tagen und für Regelmäßige in 3 Wochen „durch“.** Danach gibt es nichts mehr zu kaufen: alle Händler-Ränge, beste Waffe, beste Rüstung. Die Münzen stapeln sich bis 374 000 (Regelmäßig) und 1,9 Mio. (Hardcore) nach 180 Tagen, das sind 150 bis 170 Tage Einkommen, das niemand ausgeben kann.
2. **Die XP-Kurve ist das Gegenteil: eine Wand.** Level 50 braucht 8,2 Mio. XP, ein Raid gibt 50 bis 120. Ein Hardcore-Spieler ist nach einem halben Jahr Level 16, ein Gelegenheitsspieler Level 6. Level 20 erreicht in 180 Tagen niemand. Dazu bringt ein Level heute nichts (Skill-Baum aus dem GDD ist nicht gebaut).
3. **Der Tod tut ab der zweiten Woche nicht mehr weh.** Getragene Ausrüstung bleibt beim Tod (`RaidManager`), verloren geht nur der Rucksack-Loot. Ein Tod kostet etwa einen Raid-Gewinn, aber nach Tag 30 weniger als 0,2 % des Guthabens. Die Kernspannung des Extraction-Genres fehlt im Spätspiel.
4. **Der Plan (Spec W3 bis W7 + Questline) verlängert das nur wenig:** Inhalt durch nach 16 (Hardcore), 43 bis 54 (Regelmäßig) Tagen, danach 110 bis 165 Tage ohne Ziel und bis zu 2,9 Mio. Münzen. Die Gebäude-Upgrades (5 Level) sind zu billig und zu kurz, die Quests geben viel XP, aber die Kurve frisst sie.
5. **Mit den Empfehlungen (Szenario `fix`)** haben Gelegenheits- und Regelmäßige Spieler über 180 Tage keinen einzigen Tag ohne Ziel (es gibt Spar-Phasen, siehe P9), Regelmäßig ist nach 151 Tagen durch, Level 50 erreicht nur Hardcore (Tag 158). Münzen bleiben bei 5 bis 11 Tagen Einkommen statt 150. Ein Tod kostet 1 bis 1,8 Raid-Gewinne und 5 bis 12 % des Guthabens (Hardcore: 0,8 Raid-Gewinne, weil geübt und reich).
6. **Hardcore (3 h am Tag) ist auch mit Fix nach 69 Tagen durch.** Das ist kein Fehler der Zahlen, sondern der Normalfall: Für diese Gruppe müssen Events, Saisons und neue Inhalte im 4- bis 6-Wochen-Takt kommen (`docs/liveops-konzept.md`). Die Simulation zeigt, dass die Endlos-Senke (Ansehen, F8) die Münzen bindet, bis der nächste Inhalt kommt.

## 2. Methode

Monte-Carlo-Simulation, 200 Spielerleben je Spielertyp, 180 Tage, Ausgabe ist der Median. Jeder Raid wird einzeln gewürfelt: Map-Wahl, Extraktion oder Tod, Funde je Seltenheit, Kills, Boss, XP, Händler-Zähler. Nach jedem Raid kauft der simulierte Spieler, was er kann (Rang, Rucksack, Waffe, Rüstung, Gebäude, Sammlung, Endlos-Senke), mit einer Reserve für die nächsten Raids.

- **Map-Wahl:** Der Spieler nimmt die Map mit dem besten Netto-Ertrag pro Minute, aber nur, wenn seine Extraktions-Chance dort mindestens 60 % beträgt (Frust-Grenze). Braucht ein Händler-Rang einen Boss, geht er gezielt auf Bossjagd.
- **Fund-Werte:** aus dem Katalog (`tools/economy/data.js`/`data2.js`), alle Items der Kategorien Tauschware, Wertsache, Verbrauchsgut, Rohstoff, Wurfwaffe, Mod und Schlüssel, gewichtet nach den Seltenheits-Anteilen je Map (Spec 13). Mittlerer Wert je Fund: Valeria 30, Suburbs 54, Industrial 82 Münzen.
- **Messgrößen:**
  - *Wand-Tag:* Es gibt offene Ziele, aber das nächste ist mehr als 7 Tage Einkommen (oder Level) entfernt.
  - *Tag ohne Ziel:* Alles Endliche ist erledigt (Ränge, Ausrüstung, Gebäude, feste Quests), und es gibt auch keine Endlos-Senke.
  - *Tod kostet (× Raid-Gewinn):* verlorener Loot + Vorräte + Reparatur je Tod, geteilt durch den Netto-Gewinn eines erfolgreichen Raids.
  - *Inhalt durch:* erster Tag, an dem alles Endliche erledigt ist.

### Drei Szenarien

| Szenario | Inhalt |
| --- | --- |
| `ist` | nur was heute im Code ist: Ränge aus `TraderContentBuilder`, Waffen/Rüstung/Rucksäcke mit echten Preisen, XP aus `PlayerProfile`/`RaidRewards`, Tagesbonus aus `DailyBonus`, keine Gebäude-Upgrades, keine Story-Quests, kein sicherer Container, Industrial nicht spielbar |
| `plan` | `ist` + Industrial Zone + Spec W3 bis W7 (Karawane, Sammlungen, Rang-Rabatte) + 90 feste Quests, Tages- und Wochenaufträge aus dem Questline-Masterplan + Gebäude-Upgrades 1 bis 5 (Base-Plan) mit geschätzten Kosten |
| `fix` | `plan` + die Empfehlungen F1 bis F9 aus Abschnitt 6 |

## 3. Annahmen

Gelesen aus dem Code **[code]**, aus den Dokumenten **[spec]**, oder geschätzt **[geschätzt]**. Alles Geschätzte steht in `tools/economy/sim/config.js` und lässt sich mit `--set` ändern.

| Wert | Zahl | Quelle |
| --- | --- | --- |
| XP je Level | 600 + 500·s + 200·s² (s = Level − 1), Level 50 = 8,2 Mio. XP gesamt | [code] `PlayerProfile.XpForLevel` |
| XP je Raid | 5 je Kill, +15 und Lootwert/30 bei Extraktion, +3 bei Tod | [code] `RaidRewards` |
| Waffen-Stufen | T1 Dust Revolver 380, T2 Rattler SMG 750, T3 Hunting Rifle 1800, T4 Dustline AR 4500, T5 Rail Gun 9000 (Händler-Rang 1 bis 5) | [code] Item-Assets, `TraderContentBuilder` |
| Rüstungs-Stufen | T1 300, T2 +600, T3 +1120, T4 +3200 Münzen (Armor-Dealer-Rang 1 bis 4) | [code] |
| Rucksäcke | Taschen 15 Zellen, Small 20 (80), Scout 30 (200), Hauler 42 (440) | [code] `carrySize` |
| Händler-Ränge | Münzen und Zähler (Kills, Extraktionen, Bosse, Lootwert ...), zusammen 22 150 Münzen | [code] `TraderContentBuilder` |
| Tod | Rucksack weg, getragene Ausrüstung bleibt (seit 24.12. nicht mehr, siehe `Profile/GearLoss.cs`) | [code] `RaidManager` |
| Tagesbonus | 50 bis 200 Münzen, 5 Kristalle am 7. Tag, Serie beginnt nach einem Fehltag neu | [code] `DailyBonus` |
| Kristalle Start | 20 + 30 aus dem Tutorial | [spec] Base-Plan, [code] `TutorialCrystals` |
| Raid-Dauer | Valeria 3,5, Suburbs 5,5, Industrial 7,5 Minuten | [spec] GDD |
| Seltenheits-Anteile je Map | 55/27/12/5/1, 45/27/16/8/4, 34/26/20/13/7 | [spec] Spec 13 |
| Quests | 90 feste, Münzen je Kapitel 62/160/245/510/1200, XP 275/650/1450/3000/3000, 110 Kristalle gesamt | [spec] Masterplan 14.1, 14.2 |
| Aufträge | 4 Tagesaufträge (je ~130 Münzen), 4 Wochenaufträge (je 2 Kristalle, ~425 Münzen) | [spec] Masterplan 11 |
| Karawane | alle 4 Raids, 20 Kristalle gegen Survey Drive, höchstens 40 pro Woche | [spec] Spec 11 |
| Sammlung | alle 10 Raids ~1100 Münzen Itemwert für +5 % Verkaufspreis | [spec] Spec 12 (Old World) |
| Spielertypen | Gelegenheit 20 min an 5 von 7 Tagen, ungeübt; Regelmäßig 60 min an 6 Tagen, mittel; Regelmäßig ungeübt; Hardcore 180 min täglich, geübt | [geschätzt] |
| Hub-Zeit zwischen Raids | 2,5 Minuten; Tod nach 60 % der Raid-Zeit | [geschätzt] |
| Funde je Raid | Valeria 6, Suburbs 9, Industrial 13, begrenzt durch die Rucksack-Zellen (1,6 Zellen je Fund, 4 Zellen Vorräte) | [geschätzt], passend zur Spec-Zielspanne 120–250 / 300–650 / 700–1500 |
| Extraktions-Chance | geübt 90/80/70 %, mittel 80/68/55 %, ungeübt 68/52/38 % bei passender Ausrüstung; ±5 % je Ausrüstungsstufe; +0,25 % je Skillpunkt | [geschätzt] |
| Vorräte je Raid | 30 / 70 / 150 Münzen, +25 % je Waffenstufe (AP/HP-Munition) | [geschätzt] |
| Kills je Raid | 5 / 9 / 13 | [geschätzt], GDD Gegnergruppen |
| Boss | Versuch in 30 % der Raids (bei Bedarf immer), Erfolg geübt 65 %, mittel 50 %, ungeübt 30 % | [geschätzt] |
| Quest-Tempo | 0,3 erledigte Quests je Raid, solange welche offen sind | [geschätzt] |
| Gebäude im Plan | 5 Gebäude, Level 2 bis 5 für 400 / 1200 / 3000 / 7000 Münzen | [geschätzt], Base-Plan nennt keine Kosten |
| Sicherer Container (Plan) | schützt 15 % + 7 % je Container-Level des Raid-Loots beim Tod | [geschätzt], GDD „Container 4 Plätze, upgradebar“ |

Vereinfachungen: Schmieden wird nicht getrennt gerechnet (Craften kostet etwa dasselbe wie Kaufen, nur in Rohstoffen); Kristalle werden nicht ausgegeben, nur gezählt; Kosmetik und Deko kauft der simulierte Spieler nicht.

**Robustheit:** Mit 30 % weniger Loot (Funde 4/6 statt 6/9) ist der Ist-Stand für Regelmäßige nach 37 statt 22 Tagen durch, für Hardcore nach 8 statt 5. Mit 4 statt 2,5 Minuten Hub-Zeit und härteren Maps verschiebt sich `fix` um 10 bis 20 Tage nach hinten, ohne neue tote Zonen; Gelegenheitsspieler kommen dann erst an Tag 100 statt 29 in die Suburbs. Die Befunde hängen also nicht an einer einzelnen Schätzung.

## 4. Ergebnisse

Volle Tabellen mit Senken, Quellen und allen Stichtagen: `tools/economy/sim/ergebnis.md`.

### 4.1 Meilensteine (Tag, an dem der Median es erreicht; – = nicht in 180 Tagen)

| Szenario | Spielertyp | Suburbs | Industrial | Waffe T3 | Waffe T5 | Rüstung T4 | alle Ränge | alle Gebäude | alle Quests | Level 20 | Level 50 | Inhalt durch |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| ist | Gelegenheit | 68 | – | 41 | 121 | 68 | 101 | – | – | – | – | 121 |
| ist | Regelmäßig | 2 | – | 9 | 22 | 13 | 18 | – | – | – | – | 22 |
| ist | Regelmäßig ungeübt | 20 | – | 12 | 35 | 20 | 29 | – | – | – | – | 35 |
| ist | Hardcore | 1 | – | 2 | 5 | 3 | 4 | – | – | – | – | 5 |
| plan | Gelegenheit | 30 | – | 30 | 140 | 53 | 130 | 126 | – | – | – | – |
| plan | Regelmäßig | 2 | 15 | 8 | 25 | 12 | 22 | 28 | 54 | – | – | 54 |
| plan | Regelmäßig ungeübt | 10 | – | 9 | 35 | 15 | 33 | 33 | 43 | – | – | 43 |
| plan | Hardcore | 1 | 1 | 2 | 7 | 3 | 6 | 8 | 16 | 149 | – | 16 |
| fix | Gelegenheit | 29 | – | 32 | 160 | 78 | 151 | – | 178 | 58 | – | – |
| fix | Regelmäßig | 1 | 20 | 9 | 43 | 22 | 42 | 151 | 52 | 18 | – | 151 |
| fix | Regelmäßig ungeübt | 10 | – | 11 | 41 | 22 | 39 | – | 42 | 16 | – | – |
| fix | Hardcore | 1 | 2 | 4 | 22 | 9 | 22 | 69 | 22 | 7 | 158 | 69 |

### 4.2 Gesundheit der Wirtschaft (180 Tage)

| Szenario | Spielertyp | Wand-Tage | Tage ohne Ziel | nur Endlos-Senke | Münzen am Ende | in Tagen Einkommen | Kristalle/Woche | Tod kostet × Raid-Gewinn | Tod kostet % Guthaben |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| ist | Gelegenheit | 41 | 42 | – | 23k | 55 | 1,0 | 1,13 | 1,5 % |
| ist | Regelmäßig | 7 | 137 | – | 374k | 153 | 2,5 | 0,91 | 0,1 % |
| ist | Regelmäßig ungeübt | 10 | 125 | – | 235k | 149 | 2,5 | 1,07 | 0,2 % |
| ist | Hardcore | 1 | 176 | – | 1907k | 173 | 4,9 | 0,83 | 0,0 % |
| plan | Gelegenheit | 0 | 0 | – | 27k | 40 | 12,6 | 0,73 | 1,1 % |
| plan | Regelmäßig | 0 | 109 | – | 603k | 159 | 52,3 | 0,69 | 0,1 % |
| plan | Regelmäßig ungeübt | 0 | 119 | – | 312k | 152 | 42,7 | 0,70 | 0,1 % |
| plan | Hardcore | 0 | 165 | – | 2900k | 171 | 57,4 | 0,62 | 0,0 % |
| fix | Gelegenheit | 0 | 0 | 0 | 4,9k | 10 | 18,3 | 1,50 | 11,6 % |
| fix | Regelmäßig | 32 | 0 | 26 | 12k | 5 | 39,8 | 0,98 | 9,1 % |
| fix | Regelmäßig ungeübt | 49 | 0 | 0 | 15k | 10 | 39,3 | 1,82 | 5,5 % |
| fix | Hardcore | 24 | 31 | 82 | 234k | 11 | 42,0 | 0,78 | 0,5 % |

### 4.3 Verlauf je Spielertyp (Stichtage, Median)

Format: Level · Münzen · Waffe/Rüstung · Gebäude-Level (Summe aus 5 Gebäuden, Start 5) · feste Quests (von 90) · Map

| Spielertyp | Szenario | Tag 7 | Tag 30 | Tag 90 | Tag 180 |
| --- | --- | --- | --- | --- | --- |
| Gelegenheit | ist | 1 · 204 · T0/T1 · Valeria | 3 · 778 · T2/T3 · Valeria | 4 · 3,6k · T4/T4 · Suburbs | 6 · 23k · T5/T4 · Suburbs |
| Gelegenheit | fix | 8 · 885 · T1/T1 · 6 · 4 · Valeria | 16 · 988 · T2/T3 · 16 · 19 · Valeria | 25 · 3,0k · T4/T4 · 26 · 48 · Suburbs | 32 · 4,9k · T5/T4 · 33 · 90 · Suburbs |
| Regelmäßig | ist | 3 · 954 · T2/T3 · Suburbs | 5 · 20k · T5/T4 · Suburbs | 8 · 160k · T5/T4 · Suburbs | 10 · 374k · T5/T4 · Suburbs |
| Regelmäßig | fix | 13 · 2,6k · T2/T2 · 15 · 14 · Suburbs | 26 · 5,1k · T4/T4 · 31 · 54 · Industrial | 37 · 6,5k · T5/T4 · 44 · 90 · Industrial | 44 · 12k · T5/T4 · 50 · 90 · Industrial |
| Regelmäßig ungeübt | ist | 3 · 566 · T2/T2 · Valeria | 5 · 4,3k · T4/T4 · Suburbs | 8 · 90k · T5/T4 · Suburbs | 10 · 235k · T5/T4 · Suburbs |
| Regelmäßig ungeübt | fix | 13 · 2,5k · T2/T2 · 14 · 17 · Valeria | 27 · 3,4k · T4/T4 · 28 · 66 · Suburbs | 37 · 7,4k · T5/T4 · 37 · 90 · Suburbs | 44 · 15k · T5/T4 · 44 · 90 · Suburbs |
| Hardcore | ist | 5 · 24k · T5/T4 · Suburbs | 9 · 267k · T5/T4 · Suburbs | 13 · 915k · T5/T4 · Suburbs | 16 · 1,9M · T5/T4 · Suburbs |
| Hardcore | fix | 20 · 14k · T3/T3 · 27 · 42 · Industrial | 32 · 13k · T5/T4 · 45 · 90 · Industrial | 42 · 65k · T5/T4 · 50 · 90 · Industrial | 50 · 234k · T5/T4 · 50 · 90 · Industrial |

## 5. Probleme, nach Schwere

| # | Schwere | Problem | Beleg |
| --- | --- | --- | --- |
| P1 | kritisch | **Zu wenig Senken, zu viel Geld.** Alles Kaufbare kostet zusammen etwa 43 000 Münzen (Ränge 22 150, Waffen und Rüstung ~21 000). Danach gibt es keinen Grund mehr, Münzen zu verdienen. | `ist`: Inhalt durch an Tag 5 / 22 / 35 / 121; 1,9 Mio. Münzen bei Hardcore |
| P2 | kritisch | **XP-Kurve ist eine Wand, Level ist wertlos.** 8,2 Mio. XP bis Level 50 bei 50 bis 120 XP je Raid; der Skill-Baum, den Level freischalten soll, fehlt. Geld ist in Tagen fertig, Level nie: die beiden Fortschritts-Achsen laufen völlig auseinander. | `ist`: Hardcore Level 16, Gelegenheit Level 6 nach 180 Tagen |
| P3 | hoch | **Tod verliert im Spätspiel seinen Stachel.** Getragene Ausrüstung bleibt; verloren geht nur der Rucksack. Nach der ersten Woche ist ein Tod weniger als 1 % des Guthabens. GDD verlangt „Tod: Raid-Inventar geht verloren“ und eine Versicherung, die nur Sinn hat, wenn etwas zu verlieren ist. | Tod kostet 0,0 bis 0,2 % Guthaben (`ist`, `plan`) |
| P4 | hoch | **Gebäude-Upgrades fehlen im Code (B5), und der Plan ist zu kurz.** 5 Level mit Timern von 1 Minute bis 8 Stunden halten einen Regelmäßigen 4 Wochen, einen Hardcore 8 Tage. | `plan`: alle Gebäude an Tag 8 / 28 |
| P5 | hoch | **Händler-Ränge sind in Tagen erledigt.** Die Rang-Quests verlangen 2 bis 5 Extraktionen, 1 bis 2 Bosse; 22 150 Münzen sind für Regelmäßige 10 Tage Einkommen. Beste Waffe nach 5 (Hardcore) bis 22 (Regelmäßig) Tagen. | `ist`/`plan`: alle Ränge Tag 4 bis 22 |
| P6 | mittel | **Kristalle: heute fast keine, im Plan sehr viele.** Heute 1 bis 5 pro Woche; ein Gelegenheitsspieler mit Fehltagen bekommt nie die 5 Kristalle vom 7. Tag (Serie beginnt neu). Mit Plan 43 bis 57 pro Woche, davon 20 bis 40 aus der Karawane: ein Warlord Vault (150) alle 3 Wochen für Gratis-Spieler. | Kristalle/Woche `ist` 1,0 bis 4,9, `plan` 12,6 bis 57,4 |
| P7 | mittel | **Nach den 90 festen Quests fällt das Level-Tempo auf ein Drittel.** Quests liefern im Plan den Großteil der XP; Tagesaufträge geben im Mittel nur ~150 XP. | Regelmäßig `fix` ohne F9: Level 28 an Tag 60, 29 an Tag 90, 34 an Tag 180 |
| P8 | mittel | **Industrial Zone fehlt.** Ohne dritte Map endet die Loot-Leiter bei Suburbs, Händler-Kapitel 4 und 5, 9 Quests und der Foreman hängen daran. Ungeübte Spieler kommen auch mit Fix nicht hinein (Extraktions-Chance unter 60 %). | `ist`: Industrial nie; `fix`: Gelegenheit und Ungeübt nie |
| P9 | niedrig | **Spar-Phasen am Ende des Gebäudebaums.** Level 9 und 10 kosten 25 000 und 44 000 Münzen; bei 1500 bis 2500 Netto am Tag sind das 10 bis 30 Tage Sparen ohne Zwischenziel. | `fix`: 32 bis 49 Wand-Tage bei Regelmäßig, gut die Hälfte nach Tag 100 |
| P10 | niedrig | **Hardcore ist auch mit Fix nach gut 2 Monaten durch.** Erwartbar bei 3 Stunden täglich. Lösung ist Inhalt im Takt, nicht strengere Zahlen (sonst leiden die anderen Gruppen). | `fix`: Hardcore Inhalt durch Tag 69 |

Was gut funktioniert:

- **Die frühe Kurve stimmt.** In allen Szenarien gibt es in den ersten 2 Wochen ständig etwas zu kaufen; Rucksack, erste Waffe, erste Ränge kommen im Abstand von 1 bis 3 Tagen.
- **Die Vorräte sind eine gesunde Senke** (25 bis 30 % des Loots für Munition und Medizin), sie wachsen mit der Waffenstufe mit.
- **Die Wirtschafts-Invarianten (Spec 15) halten:** Kein Weg erzeugt Geld aus dem Nichts. Das Problem ist nicht eine Geldschleife, sondern dass es zu wenig gibt, wofür man Geld ausgeben will.
- **Der Plan behebt die toten Zonen für Gelegenheitsspieler**: Quests, Aufträge und Gebäude füllen deren 180 Tage.

## 6. Empfehlungen

Je Empfehlung: was, Werte, Wirkung in der Simulation (`fix` gegen `plan`). Alle Werte stehen in `tools/economy/sim/config.js` unter `fix` und lassen sich dort weiter drehen.

| # | Was | Werte | Wirkung (Simulation) |
| --- | --- | --- | --- |
| F1 | **Flachere XP-Kurve** | `XpForLevel = 350 + 160·s + 18·s²` statt `600 + 500·s + 200·s²`. Level 10 = 12,6k, 20 = 72k, 30 = 214k, 50 = 890k XP gesamt (vorher 64k / 519k / 1,76M / 8,2M). Raid-XP bleibt. | Level 50: Hardcore Tag 158, Regelmäßig Level 44, Gelegenheit Level 32 nach 180 Tagen (vorher 16 / 10 / 6 ohne Quests) |
| F2 | **Level-Tore für Händler-Ränge** | Rang 2/3/4/5 ab Spieler-Level: Weapon Dealer 5/12/20/30, Armor Dealer 5/13/22, Quartermaster 2/6/12, Scrap Dealer 2/5/10 | Beste Waffe Regelmäßig Tag 43 statt 25, Hardcore 22 statt 7; Level bekommt einen Zweck |
| F3 | **Verschleiß für getragene Ausrüstung** | Haltbarkeit −1 % je Extraktion, −25 % je Tod. Reparatur in der Schmiede kostet 20 % des Kaufpreises × verlorener Anteil (ein Tod mit Rail Gun und Warlord Plate ≈ 640 Münzen). Bei 0 % ist das Teil nicht nutzbar, bis es repariert ist; es geht nie verloren. | Tod kostet 1,0 bis 1,8 Raid-Gewinne und 5 bis 12 % Guthaben (vorher 0,1 %); Reparatur ist eine Senke von 27k bis 363k über 180 Tage |
| F4 | **Gebäude bis Level 10 mit Level-Toren** | 5 Gebäude (Weapon Forge, Armor Forge, Container, Storage, Workbench). Kosten Level 2 bis 10: 500 / 875 / 1531 / 2680 / 4689 / 8206 / 14 361 / 25 132 / 43 980 Münzen (500 × 1,75^(L−2), dazu Rohstoffe). Bauzeit 5 min / 30 min / 2 h / 4 h / 8 h / 12 h / 16 h / 20 h / 24 h. Ab Spieler-Level 2 / 4 / 7 / 10 / 14 / 19 / 25 / 31 / 38. Level 6 bis 10 können als spätere Inhalte nachgeliefert werden (GDD: „Spätere Level werden mit dem Fortschritt ergänzt“). | Alle Gebäude: Regelmäßig Tag 151, Hardcore Tag 69 (vorher 28 / 8); 510k Münzen gebunden |
| F5 | **Sicherer Container wächst mit dem Gebäude** | Container-Gebäude Level 1 schützt etwa 15 % des Raid-Loots (4 Plätze, GDD), +7 % je Level | gibt dem Container-Upgrade einen spürbaren Wert und mildert F3 für Ungeübte |
| F6 | **Tagesbonus ohne Neustart** | Ein Fehltag hält die Serie an, statt sie auf Tag 1 zu setzen. Tag 7: 10 statt 5 Kristalle. | Gelegenheit bekommt den Tag-7-Bonus überhaupt erst (vorher 1,0 Kristalle pro Woche gesamt) |
| F7 | **Karawane: 20 statt 40 Kristalle pro Woche** (Orhan hatte 40 bestätigt, Vorschlag zur Neubewertung) | `weeklyCap` 20 | Regelmäßig 40 statt 52 Kristalle pro Woche; ein Warlord Vault (150) etwa alle 4 Wochen statt alle 3 |
| F8 | **Endlos-Senke „Ansehen“** für die Zeit nach dem Inhalt | Ansehen-Stufe n kostet 1500 × 1,12^n Münzen, gibt +0,3 % Verkaufspreis, einen Rahmen im Profil und alle 10 Stufen eine Camp-Deko. Nur Überschuss fließt hinein. | Bindet bei Hardcore 2,9 Mio. Münzen; Münzen am Ende 234k statt 2,9 Mio. |
| F9 | **Aufträge tragen das Spätspiel** | Jeder Tagesauftrag mindestens XP M (400), jeder Wochenauftrag zusätzlich XP XL (2000) | Regelmäßig Level 44 statt 34 nach 180 Tagen; ohne F9 hängen Gebäude-Level 9/10 und die Rail Gun bis etwa Tag 180 hinter den Level-Toren. Ins Masterplan-Dokument eingetragen |

Zusammen ergibt das drei Fortschritts-Achsen, die sich gegenseitig ziehen: **Level** (XP aus Raids und Aufträgen) öffnet Ränge und Gebäude, **Münzen** bezahlen sie, **Ausrüstung** macht die nächste Map möglich und kostet bei jedem Tod etwas. Keine Achse ist allein in Tagen fertig.

### 6.1 Modular erweitern (für neue Inhalte)

Die Simulation zeigt, wo neuer Inhalt am meisten bringt:

- **Hardcore braucht ab etwa Tag 70 neuen Inhalt, Regelmäßige ab etwa Tag 150.** Ein Inhalts-Paket alle 4 bis 6 Wochen hält beide Gruppen. Events können Senke und Quelle zugleich sein (Konzept: `docs/liveops-konzept.md`).
- **Jeder neue Inhalt sollte mindestens eine der drei Achsen verlängern:** neues Gebäude-Level oder Gebäude (Münzen), neue Map mit höherer Anforderung (Ausrüstung), neue Händler wie Zeiger und Förster aus dem Masterplan (Level-Tore und Ränge).
- **Neue Werte prüfen:** in `config.js` eintragen, `node tools/economy/sim/sim.js fix` laufen lassen und auf drei Spalten schauen: „Tage ohne Ziel“ (soll 0 bleiben für Gelegenheit und Regelmäßig), „in Tagen Einkommen“ (unter 15) und „Tod kostet × Raid-Gewinn“ (1 bis 2).

## 7. Tickets für Code und Assets

Nicht umgesetzt, weil sie Code oder Unity-Assets ändern. Jeweils mit genauen Werten.

| Ticket | Wo | Änderung |
| --- | --- | --- |
| T1 XP-Kurve | `Profile/PlayerProfile.cs` `XpForLevel` | `return 350 + 160 * step + 18 * step * step;` Kommentar anpassen. Spielstände speichern `TotalXp`, Level wird neu berechnet: bestehende Spieler steigen beim Laden auf (gewollt). |
| T2 Level-Tor am Rang | `Trading/TraderRanks.cs` (`TraderRank.minLevel`), `Editor/TraderContentBuilder.cs`, Prüfung beim Ausbauen | Werte aus F2. Anzeige im Händlerfenster: „Requires level 12“. |
| T3 Haltbarkeit | `Loot/ItemStack` (Feld `durability` 0..1), `Raid/RaidManager.cs` (Extraktion −0,01, Tod −0,25 auf Waffe und Rüstung), Reparatur-Knopf in `ForgeWindow` | Kosten `ceil(buyPrice × lost × 0,2)`. Bei 0 nicht ausrüstbar. Spielstand: fehlendes Feld = 1,0. |
| T4 Gebäude-Upgrades (B5) | `BaseBuilding/BuildingDefinition.cs` (Level-Tabelle), Upgrade-Service mit Timer, Baumeister 2 | Kosten, Zeiten, Level-Tore aus F4; Rohstoffe als Zweitkosten (Vorschlag: 10 % der Münzkosten als Metall/Elektronik-Wert) |
| T5 Sicherer Container | neues Raster im Raid (4 Plätze, +1 je Container-Level), `RaidManager` behält es beim Tod | F5; GDD sagt das schon, Code fehlt |
| T6 Tagesbonus | `Profile/DailyBonus.cs` `NextDay`, `CrystalsFor` | Fehltag: `Streak` bleibt, nächster Tag = `Streak + 1`; Tag 7 = 10 Kristalle; Test in `DailyBonusTests` anpassen |
| T7 Karawane | Spec 11 / W6 | Kristall-Deckel 20 pro Woche, falls Orhan zustimmt |
| T8 Ansehen | neues `Profile/Renown.cs`, Profilfenster | F8 |
| T9 Skill-Baum | GDD Skill-Baum (3 Zweige × 4 Skills × 5 Stufen) | Ohne ihn bringt ein Level nur über die Tore aus F2/F4 etwas. Die Simulation rechnet je Skillpunkt +0,25 % Extraktion und +0,4 % Loot. |
| T10 Industrial Zone | Szene, Foreman, Loot-Tabellen | Voraussetzung für Kapitel 4/5, die Hälfte der Endspiel-Kurve und die Foreman-Trophäe |

## 8. Was ohne Code schon geändert ist

- `tools/economy/sim/`: Simulation mit Konfiguration und Ergebnis.
- `docs/questline-masterplan.md` 11.1 und 11.2: XP für Tages- und Wochenaufträge (F9).
- `docs/base-plan.md`: Verweis auf den Gebäude-Vorschlag (F4).
- `tools/economy/README.md`: Befehle für die Simulation.

Nicht geändert: Spec-Entscheidungen, die Orhan schon getroffen hat (Karawane 40 Kristalle pro Woche). F7 steht hier nur als Vorschlag.

## 9. Neu ausbalanciert nach dem Test von 0.6.1 (24.12.2026)

Rückmeldung: nach 3,5 Stunden (20 Raids) Level 20, 31.766 Münzen, halbe Ausrüstung legendär. Ziel: etwa Level 8 nach 20 guten Raids, viel weniger Loot, kaum seltener Loot auf den ersten Karten. Dieser Abschnitt ersetzt die Zahlen aus 1 bis 7, wo sie sich widersprechen (auch F9: Aufträge geben jetzt 80 bis 240 XP am Tag und 500 in der Woche).

**Was sich geändert hat**

- **Loot-Stufe je Karte** (`Economy/LootLevels.cs`): 7 Stufen, eine Zeile je Stufe. Valeria 1, Suburbs und Fields 2, Industrial und Depot 3, Quarry und Harbor 4, Old Town 5, Forest und Mine 6, Checkpoint und Signal 7 (Very Hard). Eine Karte kann ihre Stufe mit `RaidMap.LootLevel` selbst setzen. Episch gibt es ab Stufe 3, legendär ab Stufe 5.
- **Gesuchte Ware** (`Economy/LootWishes.cs`): was eine laufende Quest noch braucht, kommt zusätzlich in Kisten (12 %) und Leichen (5 %) vor.
- **XP-Kurve** 500 + 400·s + 22·s² (s = Level − 1). Alte Spielstände werden einmal umgerechnet und behalten ihr Level.
- **Preise**: gefundene Ausrüstung bringt weniger, beim Händler kostet sie deutlich mehr. Trophäen 540 bis 900.
- **Forge**: 50 statt 34 Rezepte, gute Ausrüstung für rund 35 bis 55 % des Händlerpreises. Selten ab Forge 3, episch ab 6, legendär ab 8, Rucksäcke zwei Stufen später.
- **Metall**: mehr in Werkzeugkisten, Waffenkisten, Schrott und bei Raidern.
- **Senken**: 3 % Verschleiß je Raid, 25 % je Tod, auch Fundstücke ohne Händlerpreis kosten Reparatur.

**Ergebnis** (`node tools/economy/sim/real.js`, liest die echten Assets, 200 Läufe, etwa 2 Sekunden)

**Vorher (830e93f7)**

| Raids | Level | verdient | in der Hand | Forge | getragen (Teile je Seltenheit) |
|---|---|---|---|---|---|
| 5 | 10.2 | 9123 | 9162 | 1.1 | C 0.5, U 0.7, R 1.1, E 1.0, L 1.1, X 0.0 |
| 10 | 14.1 | 26360 | 25309 | 2.1 | C 0.1, U 0.2, R 1.3, E 1.6, L 1.7, X 0.1 |
| 20 | 18.7 | 66951 | 61562 | 3.1 | R 0.5, E 1.9, L 2.5, X 0.1 |
| 50 | 27.2 | 194503 | 174263 | 4.0 | R 0.1, E 1.0, L 3.9, X 0.1 |
| 100 | 35.3 | 412178 | 366103 | 5.0 | E 0.4, L 4.5, X 0.1 |

Loot-Wert je geglücktem Raid nach 0: 1073, 1: 1693, 2: 1954, 3: 3939, 4: 3528, 5: 3845, 6: 4174, 7: 4328, 8: 4012, 9: 4573  
Metall je Raid 5.5, Ausrüstung gefunden je Raid C 0.021 U 0.336 R 2.621 E 1.424 L 0.212 X 0.001, gebaut je Raid 0.00  
Munition je Raid: gebraucht 94, gefunden 337

**Nachher**

| Raids | Level | verdient | in der Hand | Forge | getragen (Teile je Seltenheit) |
|---|---|---|---|---|---|
| 5 | 4.0 | 1461 | 863 | 1.9 | C 1.3, U 1.5, R 1.0 |
| 10 | 5.5 | 3581 | 966 | 2.6 | C 0.7, U 2.2, R 1.7 |
| 20 | 7.9 | 7866 | 1087 | 3.0 | C 0.1, U 1.2, R 3.7 |
| 50 | 13.0 | 29123 | 2007 | 4.4 | U 0.1, R 4.3, E 0.6 |
| 100 | 19.8 | 82119 | 5111 | 6.0 | R 1.5, E 3.3, L 0.2 |

Loot-Wert je geglücktem Raid nach 1: 304, 2: 482, 3: 756, 4: 892, 5: 1145, 6: 1283  
Metall je Raid 9.5, Ausrüstung gefunden je Raid C 0.307 U 0.408 R 0.585 E 0.091 L 0.002 X 0.000, gebaut je Raid 0.06  
Munition je Raid: gebraucht 118, gefunden 269

**Vorher, je geglücktem Raid**

| Karte | Loot-Wert | Metall | seltene Teile | epische | legendäre |
|---|---|---|---|---|---|
| valeria | 2543 | 3.5 | 1.42 | 0.16 | 0.60 |
| suburbs | 3076 | 2.3 | 1.85 | 1.45 | 0.18 |
| fields | 2876 | 2.1 | 2.36 | 1.11 | 0.21 |
| industrial | 4225 | 0.5 | 1.80 | 2.45 | 0.38 |
| depot | 2794 | 1.6 | 2.90 | 1.13 | 0.17 |
| quarry | 2823 | 1.6 | 2.92 | 1.21 | 0.20 |
| harbor | 2922 | 0.7 | 3.27 | 1.54 | 0.12 |
| oldtown | 2941 | 0.5 | 3.29 | 1.54 | 0.22 |
| forest | 2783 | 1.0 | 3.06 | 1.28 | 0.18 |
| checkpoint | 3043 | 0.6 | 3.23 | 1.65 | 0.19 |

**Nachher, je geglücktem Raid**

| Karte | Loot-Wert | Metall | seltene Teile | epische | legendäre |
|---|---|---|---|---|---|
| valeria | 414 | 6.6 | 0.34 | 0.00 | 0.00 |
| suburbs | 521 | 8.5 | 0.34 | 0.00 | 0.00 |
| fields | 518 | 9.9 | 0.31 | 0.00 | 0.00 |
| industrial | 799 | 13.0 | 0.58 | 0.11 | 0.00 |
| depot | 684 | 10.9 | 0.56 | 0.04 | 0.00 |
| quarry | 809 | 11.7 | 0.70 | 0.13 | 0.00 |
| harbor | 880 | 12.0 | 1.04 | 0.13 | 0.00 |
| oldtown | 1086 | 10.6 | 1.61 | 0.29 | 0.01 |
| forest | 1143 | 8.8 | 1.73 | 0.40 | 0.02 |
| checkpoint | 1439 | 5.3 | 2.92 | 0.80 | 0.05 |

**Annahmen und Grenzen**

- 7 Kisten je Raid wie beim Tester; vorher 5,5 Kills und 85 % Bosse, nachher 8 Kills, 50 % Bosse und 8 % Tode.
- 1,5 Quests je Raid mit den Belohnungen vom Zweig `fb/quests`, dazu die Hälfte der Aufträge. Mit 1 Quest je Raid ist es nach 20 Raids Level 7,0, mit 2 Quests Level 8,1.
- "Vorher" trifft das Level des Testers (18,7 statt 20), rechnet aber zu viele Münzen (62.000 statt 32.000 in der Hand). Die Münzen sind also eher ein Vergleich als eine Vorhersage.
- Munition zählt alle Sorten zusammen; was zur eigenen Waffe nicht passt, fehlt in der Praxis.

Weitere Prüfungen: `node tools/economy/sim/check.js` (Preise, Rezepte, Tauschgeschäfte), `node tools/economy/sim/quests.js` (Abgaben, die lange dauern würden; ohne die gesuchte Ware gerechnet).
