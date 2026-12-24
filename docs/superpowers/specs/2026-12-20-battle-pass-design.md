# Season Pass (Battle Pass) hinter dem Geschenk-Button

> **Stand 24.12.2026 (Pack 2.0.0, Entscheidung Orhan: Premium darf stärker machen, aber nicht abkürzen).** Premium kostet 1000 Kristalle und gibt 300 zurück. Neue Arten: `CRATE`, `CASE`, `WEAPON_SKIN`; Ausrüstung als `ITEM` nur in Premium, mit `premium_level` (selten ab Level 3, episch ab Tier 10 und Level 12, legendär ab Tier 28 und Level 22, höchstens zwei). Verboten bleiben XP, SP und Zeit. Tier überspringen: 60 Kristalle, jedes weitere 20 mehr, höchstens 8 je Saison und bis Tier 25. `reopens_before` öffnet abgeholte Premium-Stufen alter Packs einmal neu. Zahlen: `tools/economy/pass/ergebnis.md`. Wo der Text unten widerspricht, gilt dieser Absatz.
>
> **Pack 2.1.0 (24.12.2026, Entscheidung Orhan: ein starkes Teil um Raid 25 und etwas Dauerhaftes).** Battle Rifle auf Tier 5 ab Level 8 (episch jetzt ab Tier 5 und Level 8). Neue Art `PERK` (`Profile/Perks.cs`, gespeichert in `SaveData.perks`): bleibt für immer, zählt nie doppelt, ein späterer Pass zahlt dafür eine Armory Crate. Kein Vorteil auf Schaden; +10 % XP seit Orhans Entscheidung vom 24.12.2026. `premium.instant` wird beim Kauf gezahlt, laufende Premium-Pässe bekommen es beim nächsten Laden (`instantPaid`).
>
> | Vorteil | Ab | Wirkung | Grenze |
> |---|---|---|---|
> | Master Builder | Kauf | Ausbau im Camp 25 % kürzer | nichts anderes verkürzt ihn |
> | Fast Learner | Kauf | +10 % XP aus Raids, Quests und Aufträgen | nicht für das Tutorial und die Übungs-Skills |
> | Night Shift | Tier 3 | Schmieden 20 % schneller | mal Schmiede-Level, nie unter 40 % der Zeit (Level 10: 44 %) |
> | Extra Shelves | Tier 7 | 24 Lagerfelder | einmalig, zum Lager-Level dazu |
> | Gunsmith Friend | Tier 13 | Reparatur 25 % billiger | nichts anderes senkt sie |
> | Bigger Gift | Tier 18 | Tagesgeschenk +50 % Münzen | Kristalle unverändert |
> | Good Name | Tier 23 | Verkauf +5 % | mit Ansehen höchstens +20 % |

Stand 2026-12-20 · Entwurf von Claude im Auftrag von Orhan · alle Zahlen sind Platzhalter, aber gegen die Simulation gerechnet (`tools/economy/pass/pass.js`).

Bezug: `docs/liveops-konzept.md` (Packs, Saison 8 Wochen, `LiveClock`, Budget, „Saisonbuch“), `docs/analyse-progression.md` (Quellen, Senken, Kristall-Einkommen, Tickets T1 bis T10), `docs/superpowers/specs/2026-12-20-economy-design.md` (Katalog, Invarianten, Kristall-Deckel). **Der Season Pass ist das „Saisonbuch“ des Liveops-Konzepts**, nur mit zwei Spuren (Gratis und Premium) und einem Fenster hinter dem Geschenk-Button statt am Aushang.

## 0. Kurzfassung

1. **Eine Saison = ein Pack** (`kind: "season"`, 8 Wochen). Der Pass ist ein Block `season_pass` in der `pack.json`: 30 Tiers, zwei Spuren, Aufgabenliste, Preis. Eine neue Saison ist eine neue JSON-Datei plus Texte und Icons, **kein Code** (Abschnitt 11).
2. **Fortschritt nur durchs Spielen.** Saison-Punkte (SP) kommen aus Raids, Quests, Tagesbonus und Aufgaben. Ein **Tageslimit von 400 SP** hält Vielspieler flach und gibt Gelegenheitsspielern Luft. Premium gibt **keinen SP-Boost**.
3. **Premium kostet 1000 Kristalle** (Entscheidung Orhan, 0.6.2; vorher 180), gibt 120 Kristalle zurück: **netto 880**. Die Gratis-Spur gibt 25 Kristalle. Mit dem Kristall-Einkommen der Simulation (18 bis 40 pro Woche) ist Premium in einer Saison nicht erspielbar. Kristalle gibt es im Camp Shop auch für Echtgeld (`Scripts/Store`).
4. **Nur Komfort und Kosmetik, nie Macht.** Spuren enthalten Kosmetik, Deko, Titel, Rohstoffe, Verbrauchsgüter, Coins und Kristalle in kleinen Mengen. Keine Waffen, Rüstung, Rucksäcke, keine Zeit-Skips, keine XP-Boosts. Das prüft der Validator.
5. **Rechnung (Simulation, 3000 Läufe je Typ):** Gelegenheit 5 Tage pro Woche fertig an Tag 52 (94 % schaffen es), Regelmäßig an Tag 39, Hardcore an Tag 35. Danach läuft der **Überlauf** (5 Stufen) und füllt bei Regelmäßigen genau die letzten Wochen. Wer nur 3 Tage pro Woche spielt, kommt auf Tier 23 und mit Kristall-Skips auf Tier 25 (Abschnitt 4).
6. **Offline und fair:** Zeit nur über `LiveClock` (Hochwassermarke, Tageswechsel 04:00). Die Saison endet nie hart: 72 Stunden Gnadenfrist zum Abholen, danach wird **alles Erreichte automatisch gutgeschrieben**. Verloren geht nur, was man nie erreicht hat.

## 1. Ziele und Leitplanken

| Ziel | Heißt konkret |
| --- | --- |
| Monatelanger Reiz | Der Pass ist die Saison-Schleife aus dem Liveops-Konzept: jede Woche eine neue Wochenaufgaben-Reihe, jeden Tag drei Aufgaben, alle 1 bis 2 Raids ein sichtbarer Schritt (Balken). |
| Modular | Alles Saison-Spezifische steht im Pack. Neue Saison, neues Event-Pass-Format (z. B. 2-Wochen-Event mit 10 Tiers) braucht nur Daten. Neue **Arten** (Aufgaben-Ereignis, Belohnungs-Art) brauchen einmalig Code. |
| Wirtschaft bleibt heil | Jede Quelle hat ein Budget im Pack (`budget`), der Validator rechnet nach. Kein Kristall-Kreislauf (Abschnitt 6). |
| Kein Pay-to-Win | Premium bringt nichts, was Raids leichter macht. Echtgeld (später) kauft dasselbe wie Kristalle: den Zugang zur Premium-Spur, sonst nichts. |
| Fair für Gelegenheitsspieler | Tageslimit, Aufholen, Überlauf für Vielspieler, Auto-Gutschrift am Ende, kein Verfall erreichter Belohnungen. |
| Offline-First | Keine Server-Abhängigkeit, Zeit nur über `LiveClock`. |

**Abweichung vom Liveops-Konzept (Entscheidung Orhan, Abschnitt 16, Punkt 1):** Liveops 6.1 sagt, eine bezahlte Spur dürfe nur Kosmetik enthalten. Orhan will Kristalle als Teil der Premium-Spur, damit sich der Pass selbst trägt. Dieser Entwurf nimmt **kleine, gedeckelte Mengen** Coins, Rohstoffe und Kristalle auf, die über das Budget und die Kristall-Regeln gehalten werden. Wer das strenger will, streicht die Premium-Kristalle (Preis dann auf etwa 60 senken) und lässt nur Kosmetik.

## 2. Einbau in das, was da ist

Gelesen (nur lesen, nichts geändert):

- `HubScreen.cs` Zeile 292: `RoundButton("ui_gift", () => OpenWindow(new DailyWindow(false)))`. Zeile 539: der Elder im Camp öffnet `DailyWindow(true)` (mit Sprechblase). Zeile 663: `dailyDot` zeigt den Punkt am Button, wenn `Daily.CanClaim`.
- `DailyWindow.cs`: baut 7 Tageskarten und einen Knopf „Claim reward“, nutzt `DailyBonus` und `Wallet`. Titel „Daily Reward“.
- `DailyBonus.cs`: Tag als Ganzzahl (UTC), 7-Tage-Serie. (Wird gerade von einer anderen Session angepasst: Ticket T6, Serie bleibt bei Fehltag. **Dateien nicht anfassen**, der Pass hängt sich nur an das Ereignis „Tagesbonus abgeholt“.)

Plan:

- Neues `GiftWindow : HubWindow` mit drei Tabs **Daily Bonus | Season Pass | Challenges**. Der Tab „Daily Bonus“ ist der heutige Inhalt von `DailyWindow` (in eine Methode `BuildDaily(body)` verschoben, kein Verhalten geändert). `HubScreen` ändert nur zwei Aufrufe (`new GiftWindow(Tab.Daily, withElder)`) und die Punkt-Logik.
- **Punkt am Button** (`dailyDot`): an, wenn Tagesbonus abholbar **oder** eine erreichte Pass-Stufe nicht abgeholt **oder** eine fertige Aufgabe nicht abgeholt ist. Eine kleine Zahl statt Punkt, wenn mehr als eine Sache wartet.
- Der Elder im Camp öffnet den Tab „Daily Bonus“ (Sprechblase bleibt), der Button im HUD den Tab, der zuletzt offen war, beim ersten Öffnen einer Saison den Pass.

## 3. Saison-Punkte (SP)

SP sind **keine Währung**, sondern ein Zähler. Man gibt sie nie aus. Das hält die Wirtschaft einfach.

### 3.1 Quellen

| Quelle | SP | Zählt zum Tageslimit | Anmerkung |
| --- | --- | --- | --- |
| Raid extrahiert | 40 | ja | Ereignis `raid_extract` |
| Raid gestorben | 10 | ja | Ereignis `raid_death`, damit ein Tod nicht ganz leer ausgeht |
| Tagesbonus abgeholt (Geschenk-Button) | 50 | ja | Ereignis `daily_claim`, bringt den Spieler jeden Tag zum Button |
| Tagesauftrag erledigt | 25 | ja | Ereignis `quest_daily` (4 Tagesaufträge laut Masterplan 11) |
| Story-Quest erledigt | 40 | ja | Ereignis `quest_story`, einmalig je Quest |
| Wochenauftrag erledigt | 150 | nein | Ereignis `quest_weekly`, 4 je Woche |
| **Tagesaufgabe** (Pass) | 100 / 150 / 250 | ja | 3 je Tag: 1 leicht, 1 mittel, 1 schwer |
| **Wochenaufgabe** (Pass) | 500 | nein | 4 je Woche aus einem Pool von 8 |
| **Saison-Aufgabe** (Pass) | 800 | nein | 6 feste Aufgaben, jede ab einer bestimmten Woche freigeschaltet |

**Tageslimit 400 SP.** Alles, was in der Tabelle „ja“ hat, zählt bis 400 SP je Spieltag (Tagesgrenze 04:00 lokal). Alles darüber verfällt still, die Anzeige zeigt „Heute 400/400“. Wochen- und Saison-Aufgaben sind nicht begrenzt, weil sie ohnehin nur einmal vorkommen. Wer 3 Stunden am Tag spielt, hat nach etwa 40 Minuten das Limit erreicht. Das ist Absicht: Der Pass soll jeden Tag einen Grund geben, **zu kommen**, nicht eine Pflicht, **lange zu bleiben**. Die Raid-Beute und der Rest des Spiels laufen unbegrenzt weiter.

### 3.2 Aufholen

Liegt der Spieler mehr als 3 Tiers hinter dem linearen Soll (`Tag/Saison-Tage × 30`), zählen Tageslimit und alle Tages-SP **×1,25**. Das betrifft nur Rückstand, nie Vorsprung, und schaltet sich aus, sobald er aufgeholt hat. Parameter im Pack (`catchup`).

### 3.3 Aufgaben

Aufgaben sind Daten (`event`, `count`, optionale Bedingungen). Alle Ereignisse kommen über den **Fortschritts-Bus**, den auch das Quest-System (Q1) nutzt: `Progress.Emit("kill", 1)`. Der Pass kennt keine Spielsysteme, sondern hört nur auf Ereignisse. Neue Aufgabe mit bekanntem Ereignis = nur Daten.

| Ereignis (v1) | Bedeutung |
| --- | --- |
| `raid_extract`, `raid_extract_night`, `raid_extract_value`, `raid_extract_streak` | extrahierte Raids, nachts, mit Mindestbeute, in Folge ohne Tod |
| `kill`, `search`, `boss_kill` | Gegner, geöffnete Container, Bosse |
| `handin_tag`, `handin_cat` | bei Händlern abgegebene Items nach Katalog-Tag oder Kategorie |
| `sell_coins`, `craft` | verkaufter Wert, gebaute Items |

Bedingungen (`needs`, z. B. `map:suburbs`) filtern die **Ziehung**: Es werden nur Aufgaben gezogen, die der Spieler heute erfüllen kann. Je Schwierigkeit müssen mindestens 2 Aufgaben ohne Bedingung im Pool sein (Validator), damit ein Neuling immer etwas hat. Ziehung: `seed = Hash(seasonId, dayKey)` (Tagesaufgaben) bzw. `Hash(seasonId, weekKey)` (Wochenaufgaben), also bei allen Spielern gleich und ohne Server. Gestern gezogene Aufgaben werden ausgelassen.

## 4. Tiers und Tempo

30 Tiers mit **30 000 SP** gesamt. Die ersten 5 Tiers sind kurz (600 SP, Erfolgserlebnis in der ersten Session), Tiers 6 bis 26 je 1000 SP, die letzten 4 je 1500 SP (Endspurt, das Capstone). Danach **Überlauf**: alle 2500 SP eine Stufe, höchstens 5, Belohnung 80 Coins und 1 Camp-Wohlstand (Liveops 5.3), gleich für beide Spuren.

Simulation (`node tools/economy/pass/pass.js --runs 3000`, Annahmen je Typ aus `tools/economy/sim` Szenario `fix`: Raids pro Spieltag, Tod-Quote, Quests) bei 56 Tagen:

| Spielertyp | fertig (Tier 30) | Median Tag fertig | Tier an Tag 28 | Tier an Tag 56 | Überlauf-Stufen |
| --- | --- | --- | --- | --- | --- |
| Gelegenheit light (20 min, 3 Tage/Woche) | 0 % | – | 13 | 26 (10. Perzentil 23) | 0 |
| Gelegenheit (20 min, 5 Tage/Woche) | 94 % | 52 | 18 | 30 | 1 |
| Regelmäßig (60 min, 6 Tage/Woche) | 100 % | 39 | 25 | 30 | 5 |
| Hardcore (180 min, 7 Tage/Woche) | 100 % | 35 | 27 | 30 | 5 |

Lesehilfe:

- **Gelegenheit schafft es mit 5 Spieltagen** (Median in Woche 7,5). Wer schlechter spielt, bekommt mit Aufholen und Kristall-Skips (Abschnitt 6.3) Tier 25 oder mehr.
- **Regelmäßig ist in Woche 5,5 durch** und hat danach den Überlauf (gut 2 Wochen bei 400 SP pro Spieltag plus Wochenaufgaben), also die Zeit bis zum Saisonende ausgefüllt. Hardcore ist wegen des Tageslimits nur 4 Tage früher fertig als Regelmäßig. Das ist gewollt (kein Wettlauf) und deckt sich mit `analyse-progression.md` P10: Hardcore braucht **mehr Inhalt**, nicht mehr Pass, dafür sind Events und Kontrakte da.
- Das früheste Ende bei maximaler Spielweise ist Tag 35 (Validator-Obergrenze, mindestens 45 % der Laufzeit wird geprüft).
- Annahmen sind **geschätzt** (Aufgaben-Erfolgsquote je Typ, Meilenstein-Chance je Woche). Vor dem Launch an echten Tester-Daten ziehen und die SP-Werte (nur Daten) anpassen.

## 5. Beispiel-Saison „Staubwinter“ (Saison 1, Liveops M2)

Datei: `tools/economy/pass/pk.se.staubwinter.json` (Beispielpack, 8 Wochen ab 2027-03-01 04:00 lokal). Namen der Kosmetik sind Platzhalter; IDs folgen dem Schema `hat_`, `jacket_`, `scarf_`, `pants_`, `backpack_`, `outfit_`, `deco_`, `title_`, `frame_`, `skin_`.

| Tier | SP | SP kumuliert | Gratis-Spur | Premium-Spur |
| --- | --- | --- | --- | --- |
| 1 | 600 | 600 | 50 Coins | Jacke `jacket_winter_patched` |
| 2 | 600 | 1200 | 20 Scrap | 100 Coins |
| 3 | 600 | 1800 | 5 Bandage | **12 Kristalle** |
| 4 | 600 | 2400 | Mütze `hat_frost_beanie` | 25 Metal |
| 5 | 600 | 3000 | 20 Cloth | Pelzmütze `hat_scrap_ushanka` |
| 6 | 1000 | 4000 | 80 Coins | **12 Kristalle** |
| 7 | 1000 | 5000 | 15 Metal | 100 Coins |
| 8 | 1000 | 6000 | **5 Kristalle** | 8 Electronics |
| 9 | 1000 | 7000 | 3 Medkit | **12 Kristalle** |
| 10 | 1000 | 8000 | Schal `scarf_dust_grey` | Waffen-Look `skin_rattler_frostbite` |
| 11 | 1000 | 9000 | 80 Coins | 4 Medkit |
| 12 | 1000 | 10000 | 4 Electronics | **12 Kristalle** |
| 13 | 1000 | 11000 | 60 Rifle Ammo | 150 Coins |
| 14 | 1000 | 12000 | 20 Metal | Deko `deco_lantern_frost` |
| 15 | 1000 | 13000 | Hose `pants_winter_work` | **12 Kristalle** |
| 16 | 1000 | 14000 | **5 Kristalle** | 4 Metal Plate |
| 17 | 1000 | 15000 | 100 Coins | 150 Coins |
| 18 | 1000 | 16000 | 1 Adrenaline | **12 Kristalle** |
| 19 | 1000 | 17000 | 30 Cloth | Schal `scarf_red_dust` |
| 20 | 1000 | 18000 | Titel „Winter Runner“ | Profilrahmen `frame_ice_stamp` |
| 21 | 1000 | 19000 | 6 Electronics | **12 Kristalle** |
| 22 | 1000 | 20000 | **5 Kristalle** | 10 Electronics |
| 23 | 1000 | 21000 | 100 Coins | 150 Coins |
| 24 | 1000 | 22000 | 2 Metal Plate | **12 Kristalle** |
| 25 | 1000 | 23000 | Rucksack-Look `backpack_skin_frost` | Waffen-Look `skin_hunting_rifle_frostbite` |
| 26 | 1000 | 24000 | **5 Kristalle** | 3 Adrenaline |
| 27 | 1500 | 25500 | 100 Coins | **12 Kristalle** |
| 28 | 1500 | 27000 | 1 Fuel Canister | 200 Coins |
| 29 | 1500 | 28500 | **5 Kristalle** | Deko `deco_snowman_scrap` |
| 30 | 1500 | 30000 | Deko `deco_fire_barrel_winter`, 150 Coins | **12 Kristalle**, Titel „Winter Veteran“, Outfit-Set `outfit_set_staubwinter` |
| Überlauf 1 bis 5 | je 2500 | bis 42500 | je 80 Coins und 1 Camp-Wohlstand (beide Spuren) | – |

Bilanz (vom Validator gerechnet, Budget im Pack):

| Posten | Gratis | Premium | Überlauf | Summe | Budget |
| --- | --- | --- | --- | --- | --- |
| Coins | 660 | 850 | 400 | 1910 | 2000 |
| Kristalle | 25 | 120 | – | 145 | 150 |
| Verkaufswert der Items (Katalog) | 779 | 628 | – | 1407 | 3000 |
| Kosmetik, Deko, Titel, Rahmen, Looks | 6 | 10 | – | 16 | – |

Einordnung der Budgets: Liveops 3.5 erlaubt Coins aus einem Event höchstens 10 % des Wochen-Einkommens eines Spielers der Zielstufe je Woche Laufzeit. 1910 Coins sind 239 je Woche, bei einem Gelegenheitsspieler mit etwa 2500 Coins Wocheneinkommen in der Saison-Mitte (Simulation `fix`, Netto je Tag 300 bis 500) rund 10 %, bei Regelmäßigen (über 15 000) unter 2 %. Der Itemwert liegt unter 15 %. Die Items sind ausschließlich Rohstoffe, Verbrauchsgüter, Munition, Komponenten und Tauschware bis Rare, also Dinge, die der Spieler ohnehin findet (Spec W3: Komponenten/Werkbank-Kette) und die als Senke wieder verschwinden.

**Art-Aufwand** (Liveops 4.1: Saison = 6 bis 10 Icons, 1 bis 2 Deko-Modelle): 16 Kosmetik-Einträge sind viel. Empfehlung für Saison 1: 8 davon sind **Umfärbungen** vorhandener Kosmetik (Mützen, Jacken, Schals, Hose, Rucksack, Outfit-Set, zwei Waffen-Looks als Materialvariante), 3 Deko (Fass mit Feuer, Laterne, Schneemann) als einfache Modelle, 1 Rahmen, 2 Titel (nur Text). Damit sind neue Icons etwa 16, neue 3D-Modelle 3, Rest Material.

## 6. Kristall-Wirtschaft des Passes

### 6.1 Preis und Rückfluss

| Größe | Wert | Quelle |
| --- | --- | --- |
| Preis Premium | **1000 Kristalle** | Entscheidung Orhan |
| Kristalle in der Premium-Spur | 120 (10 Tiers à 12: 3, 6, ..., 30) | Datei |
| Kristalle in der Gratis-Spur | 25 (5 Tiers à 5) | Datei |
| **Netto-Kosten für Premium** | **880** | 1000 − 120 |
| Wert zum Vergleich | eine Raider Crate kostet 60, ein Warlord Vault 150, die Treasure Chest 220 (`Crates.cs`) | Code |

Der Validator verlangt: Premium-Rückfluss höchstens die Hälfte des Preises (`PassPack.MaxPremiumReturn`), damit der Pass sich nie selbst bezahlt.

**Kann der Spieler es bezahlen?** (Rechnung zum alten Preis von 180, mit 1000 gilt sie nicht mehr.) Kristall-Einnahmen laut `analyse-progression.md` Szenario `fix` (Tabelle 4.2): Gelegenheit 18, Regelmäßig 40 pro Woche, Start 50 (20 plus 30 Tutorial). Regelmäßig hat die 180 nach etwa 3,5 Wochen, wenn er nichts anderes kauft. Gelegenheit hat sie nach etwa 6 Wochen (mit 25 Gratis-Kristallen vom Pass früher). Weil die Freischaltung **rückwirkend** ist (alle schon erreichten Premium-Tiers werden sofort gutgeschrieben, inklusive ihrer Kristalle), bekommt ein Käufer in Woche 3 bei Tier 12 sofort 48 Kristalle zurück. Wer erst in der letzten Woche kauft, bekommt alles auf einmal und hat nur die Stufen verpasst, in denen er nichts gespürt hätte (Kosmetik hat er dann kürzer). Empfehlung für **Saison 1: Einführungspreis 120** (Entscheidung Orhan), damit der erste Pass niemanden ausschließt.

### 6.2 Kristall-Deckel pro Woche

Liveops 3.5: App-weiter Deckel 60 Kristalle pro Woche, davon Karawane 40 (oder 20 nach Vorschlag F7), Wochenaufträge 8. Der Pass liefert über 8 Wochen höchstens 145, also **18 pro Woche**. Mit Tagesbonus (T6: 10 an Tag 7, also etwa 10 je Woche, vorher 5) kommen zusammen: Karawane 20 (F7) + Wochenaufträge 8 + Tagesbonus 10 + Pass 18 = **56 pro Woche, unter 60**. Bleibt die Karawane bei 40, sind es **76 und der Deckel muss auf 75 steigen** oder die Premium-Kristalle sinken (Entscheidung Orhan, Abschnitt 16, Punkt 4). Der Validator zählt `crystals_in_max` je Pack und meldet, wenn die Wochensumme aller aktiven Packs den Deckel aus `LiveGuards` überschreitet.

### 6.3 Tier-Skip (optional, gedeckelt)

- Preis **15 Kristalle** je Tier. Immer **größer als die Kristalle je Tier** (Maximum 12), damit „Skip, Kristalle zurück, Skip“ keine Schleife wird. Validator: `skip.price > max(Kristalle je Tier)`.
- Höchstens **10 Skips** je Saison und nur bis **Tier 25**. Die letzten 5 Tiers (Endspurt, Capstone) muss man spielen. Das schützt den „gespielt“-Wert des Passes und verhindert, dass ein reicher Spieler am ersten Tag alles kauft.
- Ein Skip schenkt die Stufe, nicht die SP. Spätere SP laufen normal weiter (Stufen, die schon übersprungen sind, sind abgeholt).
- Skip-Kristalle sind eine **Senke** (bis 150 je Spieler und Saison), sie decken den Rückfluss der Premium-Spur.
- Kein Skip für das Tageslimit, keine SP kaufen.

### 6.4 Kein Pay-to-Win, geprüft

| Frage | Antwort |
| --- | --- |
| Gibt Premium einen SP-Boost? | Nein (`sp_boost` muss 0 sein, Validator). |
| Gibt irgendeine Spur Waffen, Rüstung, Rucksäcke, Zeit-Skips? | Nein. Items nur aus Material, Verbrauchsgut, Munition, Komponente, Tauschware, höchstens Rare. Waffen-„Skin“ ändert nur den Look. |
| Kann man mit Premium im Raid mehr gewinnen? | Rohstoffe und Verbrauchsgüter sind in der Gratis-Spur ebenfalls, nur etwas weniger. Der Wert beider Spuren zusammen (1407 Coins Verkaufswert) entspricht einem halben Raid der Industrial Zone. |

## 7. UI-Skizze (Geschenk-Button-Fenster, 2340 × 1080, Querformat)

Das Fenster nutzt das vorhandene `HubWindow`-Gerüst (Titel, `tabs`, Inhalt, Karten mit Klassen wie `day`, `tag-ok`, `btn-primary`, `btn-big`, `section-title`). Es ist eine Seite für alle drei Tabs, nur der Inhalt wechselt. Fenster etwa 2000 × 900 in der Mitte, damit die Kamera-Ränder (Notch) frei bleiben.

```
+------------------------------------------------------------------------------------+
|  Gift                                                   [ Daily Bonus | SEASON PASS (2) | Challenges (1) ]   X |
+------------------------------------------------------------------------------------+
|  STAUBWINTER                Tier 14      Noch 23 Tage 6 Std                          |
|  [=========================>---------------------]  14 200 / 18 000 SP (Tier 15)    |
|  Heute: 280 / 400 SP        [ Unlock Premium: 1000 ◆ ]       [ Skip tier: 15 ◆ ]     |
+------------------------------------------------------------------------------------+
|  PREMIUM  |  [Jacke]   |  100 C     | 12 ◆       | 25 Metal   | Pelzmütze | 12 ◆ ...  |
|  (Schloss)|    1       |    2       |    3       |    4       |    5      |   6       |
|  ---------+------------+------------+------------+------------+-----------+------------|
|  GRATIS   |  50 C      | 20 Scrap   | 5 Bandage  | Mütze      | 20 Cloth  | 80 C      |
|           |  [Abholen] |  [Abholen] |  [Abholen] |  [Abholen] |  Claimed  |           |
|  <----------------- horizontal scrollen, springt zur ersten nicht abgeholten Stufe ----> |
+------------------------------------------------------------------------------------+
|  [ Alle abholen ]      Überlauf: 0 / 5      Tipp: Tageslimit setzt um 04:00 zurück   |
+------------------------------------------------------------------------------------+
```

Tab **Season Pass**:

- **Kopf:** Saison-Name, aktuelle Stufe, Rest-Zeit (aus `LiveClock`, in Gnadenfrist „Endet, abholen bis ...“), SP-Balken zur nächsten Stufe, Tageslimit-Anzeige (`Heute 280 / 400`).
- **Stufenleiste:** zwei Zeilen (oben Premium, unten Gratis) mit je einer Karte pro Stufe, 2340 Breite zeigt etwa 7 Karten, DragScroll wie die Inventare. Karten mit Zustand: gesperrt (grau), erreicht (hell, Knopf „Abholen“), abgeholt (Häkchen, `tag-ok`), Premium ohne Freischaltung (Schloss, Abdunkeln, tippen öffnet die Freischalt-Karte). Meilenstein-Karten (alle 5 Tiers, Capstone) größer.
- **Knöpfe:** „Unlock Premium: 1000 Kristalle“ (öffnet Bestätigungs-Karte mit Liste der Premium-Belohnungen, **sofortigem Rückfluss** der schon erreichten Stufen und Netto-Kosten), „Skip tier“ (zeigt Preis, Rest-Zahl, Bestätigung), „Alle abholen“.
- **Einzel-Vorschau:** Antippen einer Kosmetik zeigt sie am Charakter (wie im Outfit-Fenster).
- Nach Stufe 30: Leiste endet in der Überlauf-Anzeige (5 Pips).

Tab **Challenges:**

```
+------------------------------------------------------------------------------------+
|  TODAY   (Neu in 7 Std 12 Min)                                    Heute 280/400 SP |
|  [kill-Icon]  Kill 15 enemies        [=====>  ] 11/15      +150 SP   [ Abholen ]    |
|  [extract]    Extract 1 raid         [==========] done      +100 SP   Claimed       |
|  [handin]     Hand in 5 valuables    [>        ] 0/5        +250 SP                 |
+------------------------------------------------------------------------------------+
|  THIS WEEK (4)   noch 4 Tage                                                        |
|  ... vier Karten, je +500 SP                                                        |
+------------------------------------------------------------------------------------+
|  SEASON (6)                                                                          |
|  ... sechs Karten, je +800 SP, spätere gesperrt mit "ab Woche 5"                    |
+------------------------------------------------------------------------------------+
```

Tab **Daily Bonus:** unverändert (7 Karten, „Claim reward“). Oben rechts zusätzlich eine kleine Zeile „+50 SP Season Pass“, solange die Saison läuft, damit klar ist, dass der Tagesbonus auch Pass-Punkte gibt.

Weitere UI-Regeln: Belohnungs-Toast wie `Ctx.Toast`, bei Kristallen und Kosmetik zusätzlich der vorhandene Münz-/Crate-Effekt (`CoinFx`, `CrateShow`). Bei fehlenden Kristallen springt „Unlock Premium“ nicht in einen Kauf-Dialog, sondern zeigt „Dir fehlen X Kristalle“ und (später) den Verweis auf den Shop (Abschnitt 15). Texte englisch im Spiel, Schlüssel in `strings.json`.

## 8. Datenschema (Teil der `pack.json`)

Passt in das Schema aus Liveops 3.2 (`kind: "season"`, `window`, `budget`, `requires`). Der Pass ist ein zusätzlicher Block `season_pass`. `JsonUtility`-tauglich: nur Listen von Strukturen, keine Dictionaries, `kind` und `event` als Text. Vollständiges Beispiel: `tools/economy/pass/pk.se.staubwinter.json`.

```json
{
  "schema": 1, "id": "pk.se.staubwinter", "version": "1.0.0", "kind": "season", "minApp": "0.9.0",
  "delivery": "bundled", "name_key": "pk.se.staubwinter.name",
  "requires": { "packs": [], "flags": [], "rank": [], "maps": [] },
  "window": { "start": "2027-03-01T04:00:00", "end": "2027-04-26T04:00:00", "tz": "local", "grace_hours": 72, "archive": "rerun" },
  "budget": { "coins_in_max": 2000, "crystals_in_max": 150, "value_in_max": 3000 },
  "season_pass": {
    "sp": {
      "daily_cap": 400,
      "catchup": { "behind_tiers": 3, "mult": 1.25 },
      "sources": [ { "event": "raid_extract", "sp": 40, "capped": true }, { "event": "quest_weekly", "sp": 150, "capped": false } ],
      "daily_draw": { "easy": 1, "medium": 1, "hard": 1 }, "weekly_draw": 4
    },
    "premium": { "price": { "crystals": 1000 }, "iap_sku": null, "retroactive": true, "sp_boost": 0 },
    "skip": { "price_crystals": 15, "max_per_season": 10, "max_tier": 25 },
    "overflow": { "every_sp": 2500, "max": 5, "reward": [ { "kind": "COINS", "count": 80 }, { "kind": "PROSPERITY", "count": 1 } ] },
    "tiers": [ { "tier": 1, "sp": 600, "free": [ { "kind": "COINS", "count": 50 } ], "premium": [ { "kind": "COSMETIC", "id": "jacket_winter_patched", "count": 1 } ] } ],
    "challenges": [
      { "id": "CH-D-M1", "scope": "daily", "diff": "medium", "sp": 150, "event": "raid_extract", "count": 2, "needs": ["map:suburbs"] },
      { "id": "CH-S-2", "scope": "season", "diff": "season", "sp": 800, "event": "boss_kill", "count": 3, "weeks": [2, 8] }
    ]
  },
  "strings": "strings.json"
}
```

Felder:

| Feld | Bedeutung |
| --- | --- |
| `tiers[].free / .premium` | Liste von Belohnungen `{ kind, id, count }`, mindestens eine je Spur und Tier |
| Belohnungsarten `kind` (v1) | `ITEM`, `COINS`, `CRYSTALS`, `COSMETIC`, `DECO`, `TITLE`, `FRAME`, `WEAPON_SKIN` (nur Look), `PROSPERITY` (Camp-Wohlstand) |
| `sp.sources[]` | Ereignis, SP, `capped` (zählt zum Tageslimit) |
| `challenges[].scope` | `daily`, `weekly`, `season` |
| `challenges[].needs` | Bedingungen für die Ziehung, v1: `map:<id>` |
| `challenges[].weeks` | nur Saison-Aufgaben: Woche von, bis (1-basiert) |
| `premium.iap_sku` | `null` heute, später Store-Produkt-ID (Abschnitt 15) |
| `premium.retroactive` | `true`: beim Kauf werden alle schon erreichten Premium-Tiers gutgeschrieben |

Alle IDs (`CH-…`, Kosmetik) sind im Pack-Namespace, werden nie gelöscht (Liveops 3.2). Texte nur als Schlüssel (`pk.se.staubwinter.ch.CH-D-M1`, `…tier.14.title`).

## 9. Spielstand

Neuer Block in `SaveData`, mit `JsonUtility` lesbar (nur Listen und einfache Felder). Fügt `CurrentVersion` 2 an, gemeinsam mit den `liveOps` und `packs` Blöcken (Liveops 3.7), falls diese noch nicht gebaut sind. Fehlender Block = Standardwerte.

| Feld | Typ | Zweck |
| --- | --- | --- |
| `seasonPass.seasonId` | string | aktive Saison (Pack-ID), Wechsel löst Abschluss der alten aus |
| `seasonPass.packVersion` | string | Pack-Version beim Start, für Migration bei Patches |
| `seasonPass.sp` | int | gesamte SP der Saison |
| `seasonPass.dayKey` | int | Tag (04:00-Grenze) des letzten SP-Eintrags |
| `seasonPass.daySp` | int | heute schon gezählte SP (für das Limit) |
| `seasonPass.premium` | bool | Premium freigeschaltet |
| `seasonPass.premiumSource` | string | `crystals`, `store`, `grant` (Geschenk, Test) |
| `seasonPass.claimedFree` / `claimedPremium` | List&lt;int&gt; | abgeholte Tiers |
| `seasonPass.skipped` | List&lt;int&gt; | übersprungene Tiers (zählen für das Skip-Limit) |
| `seasonPass.overflowClaimed` | int | abgeholte Überlauf-Stufen |
| `seasonPass.tasks` | List&lt;PassTask&gt; | aktive Aufgaben: `{ id, scope, periodKey, count, done, claimed }`. `periodKey` ist Tag-/Wochen-Schlüssel |
| `seasonPass.lastSeenTier` | int | für „neu“-Markierung und Animation |
| `seasonPass.settled` | bool | Auto-Gutschrift nach Gnadenfrist erledigt |
| `passHistory` | List&lt;{id, tier, premium}&gt; | abgeschlossene Saisons (für Titel, Archiv, Wiederkehr) |

Packdaten stehen nie im Spielstand (nur Fortschritt unter der Pack-ID). Wird eine Saison per Remote deaktiviert, bleibt der Block liegen.

## 10. Zeit und Offline

- **Einzige Zeitquelle ist `LiveClock`** (Liveops 3.6, Paket 1): Hochwassermarke `lastSeenUtc`, Tageswechsel **04:00 lokal**, Wochenwechsel **Montag 04:00 lokal**. Der Pass nutzt weder `DateTime.UtcNow` noch `DailyBonus.DayNumber` direkt.
- **Saison-Fenster:** `start` bis `end` (lokal, 04:00). Vor `start`: Teaser (Karte „Beginnt in …“, keine SP). Zwischen: aktiv. Nach `end`: **Gnadenfrist 72 Stunden**, in der SP **nicht** mehr zählen, aber alle erreichten Stufen und fertigen Aufgaben abgeholt werden dürfen. Premium kaufen geht **nur bis `end`** (danach lohnt es nicht mehr und würde nur Zufallskäufe erzeugen).
- **Auto-Gutschrift:** Nach der Gnadenfrist (oder beim nächsten Start, wenn die App währenddessen zu war) werden **alle erreichten, nicht abgeholten Belohnungen** automatisch gutgeschrieben und der Spieler sieht eine Zusammenfassung. `settled = true`. Nur nie erreichte Stufen verfallen. Das nimmt dem Pass den Druck, „jede Woche abholen zu müssen“.
- **Uhr zurückgestellt:** `LiveClock.Now = max(Geräteuhr, lastSeenUtc)`. SP, Aufgaben und Tageslimit richten sich nach `LiveClock`, es entsteht kein doppelter Tag.
- **Uhr vorgestellt:** öffnet früher einen Tag (frisches Tageslimit, neue Tagesaufgaben). Der Gewinn ist höchstens 400 SP je vorgestelltem Tag und endet an Wochen-/Saison-Aufgaben (einmalig) und der Gesamt-Obergrenze von 30 000 SP bis Tier 30. Offline-Spiel: Schummeln schadet nur dem Schummler (Liveops 3.6). Geschützt wird, was Geld bedeutet: ein Kauf mit Echtgeld läuft über den Beleg des Stores, nicht über die Uhr. Optionaler Ankerpunkt (Datum-Kopf der Fernkonfiguration) greift ab 24 Stunden Abweichung.
- **App im Hintergrund über Mitternacht:** Aufgaben-Zustand wird beim Wechsel (`OnApplicationFocus`) und beim Öffnen des Fensters neu bewertet, Ziehung deterministisch aus Seed, also reproduzierbar.
- **Aufgaben im Raid:** Fortschritt wird beim Raid-Ende gutgeschrieben (nicht mitten im Raid), damit Abbruch/Absturz nichts doppelt zählt. Zählt ein Raid über die Tagesgrenze hinweg, gilt der Tag des Raid-Starts. Zustand wird beim Raid-Start eingefroren (Liveops 3.3: „Läuft ein Event im Raid ab, gilt der Raid noch zu Ende“).

## 11. Neue Saison ohne Code

Für jede weitere Saison (oder ein Mini-Event mit eigener Leiste) reichen diese Schritte, solange nur bekannte Ereignisse und Belohnungsarten benutzt werden:

1. `tools/economy/pass/pk.se.<name>.json` kopieren (Vorlage: `pk.se.staubwinter.json`), `id`, `window`, `name_key` ändern.
2. Tiers eintragen (Anzahl frei, 10 bis 40). Aufgaben-Pool anpassen (neue Aufgabe = neue Zeile mit bekanntem `event`).
3. Neue Kosmetik: Icons (Gemini) und ggf. Material-Variante im Editor; ID in der Belohnung eintragen. Sonst nur vorhandene Katalog-Items.
4. `strings.json` ergänzen (Name, Tier-Titel, Aufgaben-Texte), Englisch ist Pflicht (Fallback).
5. `node tools/economy/pass/pass.js tools/economy/pass/pk.se.<name>.json` muss mit **OK** enden (Abschnitt 12), Simulationstabelle prüfen (Fertig-Quote Gelegenheit 90 % oder mehr, Regelmäßig ab Tag 35).
6. Bündeln: Editor-Menü `Dustline > Build Content Packs` (Liveops 3.4), EditMode-Tests laufen lassen.
7. (Optional, später) Remote: Eintrag in `remote.json` mit `sha256`. Nur wenn alle Belohnungs-IDs im Build vorhanden sind (`asset-index.json`).

**Braucht Code:** neues Aufgaben-Ereignis (`event`), neue Belohnungsart (`kind`), neue Bedingung (`needs`). Einmalig je Art, danach wieder Daten.

## 12. Validierung (Soll, Stand: Teil schon umgesetzt)

Gleicher Stil wie `tools/economy/validate.js`: eine Datei, `OK` oder `FAIL n`. Umgesetzt in `tools/economy/pass/pass.js` (Prüfung und Simulation in einem Lauf), Beispiel für einen Fehlerfall: `scrap_pistol` als Premium-Belohnung wird abgelehnt.

| # | Prüfung | Status |
| --- | --- | --- |
| V1 | Tiers durchnummeriert ohne Lücke, `sp > 0`, mindestens eine Belohnung je Spur | umgesetzt |
| V2 | Belohnungsart bekannt, `count ≥ 1`, keine Macht-Art (Waffe, Rüstung, Rucksack, XP-/SP-Boost, Timer-Skip) | umgesetzt |
| V3 | Item-Belohnung existiert im Katalog (`data.js`), Kategorie nur Material, Verbrauchsgut, Munition, Komponente, Tauschware, Seltenheit höchstens Rare | umgesetzt |
| V4 | Budget: Coins, Kristalle, Itemwert (inklusive Überlauf) unter `budget` | umgesetzt |
| V5 | Premium-Rückfluss höchstens 50 % des Preises | umgesetzt |
| V6 | Skip-Preis > größte Kristall-Summe je Tier, Skip nicht in den letzten 4 Tiers | umgesetzt |
| V7 | `premium.sp_boost == 0` | umgesetzt |
| V8 | Ereignisse (Quellen, Aufgaben) bekannt, Aufgaben-IDs eindeutig, `count`/`sp` gültig, `handin_tag` hat `tag` | umgesetzt |
| V9 | Ziehungs-Pool: je Schwierigkeit mindestens 3 Aufgaben und 2 ohne Bedingung, Wochen-Pool mindestens 2 × Ziehung, `needs: map:x` nur für verfügbare Karten (`requires.maps`) | umgesetzt |
| V10 | Frühestes Ende bei Maximalspiel (Tageslimit, alle Wochen- und Saison-Aufgaben) ≥ 45 % der Laufzeit | umgesetzt |
| V11 | Simulationstabelle je Spielertyp, Soll: Gelegenheit (5 Tage/Woche) ≥ 90 % fertig, Regelmäßig nicht vor Tag 33 | gedruckt, **noch ohne harte Schwelle** |
| V12 | Namespace: Pack-ID, Aufgaben-IDs `CH-…`, Kosmetik-IDs nach Schema, keine Kollision mit anderen Packs und dem Katalog | teils (Schema-Warnung), Kollision gegen andere Packs fehlt |
| V13 | Texte: jeder Schlüssel in `strings.json` für Englisch, Länge der Titel (≤ 28 Zeichen), keine Texte im Pack | fehlt |
| V14 | Kosmetik-IDs existieren im `asset-index.json` des Builds (nur für Remote-Packs) | fehlt (Index noch nicht da) |
| V15 | Kristall-Wochensumme aller gleichzeitig aktiven Packs ≤ Deckel (`LiveGuards`, Liveops 3.5) | fehlt (braucht Pack-Ordner) |
| V16 | Fenster: `end − start` gleich ganzzahlige Wochen, `start` ein Montag 04:00, `grace_hours ≥ 48` | fehlt |
| V17 | Zeitliche Überschneidung von zwei Saison-Packs verboten (nur 1 aktive) | fehlt |

Laufzeit-Klemmen im Spiel (`LiveGuards`): Tageslimit nie höher als 600, Skip-Preis nie unter 12, Kristalle je Tier nie über 12, Fernkonfiguration darf nur senken oder abschalten.

## 13. Test-Liste

Reine Logik (`PassMath`, `PassService`) in EditMode-Tests, ohne Szene (wie `DailyBonusTests`).

| Bereich | Test |
| --- | --- |
| Tiers | SP → Tier an den Grenzen (0, 599, 600, 3000, 29 999, 30 000); Überlauf nach 2500 SP, höchstens 5 |
| Tageslimit | 399 + 50 → nur 1 SP zusätzlich; zweiter Tag setzt zurück; Wochen- und Saison-Aufgaben umgehen das Limit |
| Aufholen | 3 Tiers hinter Soll → ×1,25; zurückgefallen/aufgeholt wechselt sauber |
| Abholen | doppeltes Abholen gibt nichts; Gratis ohne Premium; Premium-Tier ohne Freischaltung blockiert |
| Premium | zu wenig Kristalle → nichts; genug → Kristalle weg, Flag an, **rückwirkend** alle erreichten Tiers gutgeschrieben; zweimal kaufen gibt nichts |
| Skip | Preis wird abgezogen, Tier +1, Belohnung wird gutgeschrieben, Deckel 10, nicht über Tier 25, nicht ohne Kristalle |
| Aufgaben | Ziehung deterministisch je Seed; gestern gezogene fehlt; `needs` filtert; Fortschritt zählt nur im Fenster; Abholen einmalig |
| Zeit | Uhr zurück → kein neuer Tag; vor `start` zählt nichts; nach `end` zählt nichts, abholen bis +72 h; Auto-Gutschrift danach genau einmal |
| Saison-Wechsel | alte Saison abgeschlossen (`passHistory`), neuer Block leer, alte Belohnungen nicht doppelt |
| Spielstand | Rundlauf (`JsonUtility`) unverändert; Fixture v1 ohne Block lädt mit Standardwerten; `SaveMigrationTests` mit Pass-Block v2 |
| Ereignisse | `Progress.Emit` an den Pass: Raid-Ende, Tagesbonus, Quest, Handin; **keine** Doppelzählung bei Raid-Wiederholung/Absturz |
| Wirtschaft | Beispielpack besteht `pass.js`; Negativ-Fixtures (Waffe, Skip-Preis ≤ Tier-Kristalle, SP-Boost) schlagen fehl |
| UI | Punkt am Geschenk-Button bei: Tagesbonus, erreichter Stufe, fertiger Aufgabe; kein Punkt, wenn alles abgeholt |

## 14. Umsetzung in Schritten

Größen: **S** unter einem Tag, **M** 1 bis 3 Tage, **L** mehr als 3 Tage. „Unity“ = braucht den Editor (Kompilieren, Tests, Szene), sonst reine Textarbeit oder Node.

| # | Schritt | Größe | Unity | Abhängig von |
| --- | --- | --- | --- | --- |
| P1 | Schema, Beispiel-Saison, Prüfung und Simulation (`tools/economy/pass`) | S | nein | **erledigt** |
| P2 | Texte (`strings.json` Englisch) und Namensliste der Kosmetik für Icons und Art (Gemini-Liste ergänzen) | S | nein | P1 |
| P3 | `LiveClock` (Hochwassermarke, 04:00 Tag, Montag-Woche) | S | ja | – (Liveops Paket 1); **erledigt** |
| P4 | `SaveData` v2: Block `seasonPass`, `passHistory`, Fixture-Test | M | ja | P3; **erledigt** (SaveData ohne Versionssprung, nur Felder) |
| P5 | `PassMath` (Tier aus SP, Tageslimit, Aufholen, Ziehung, Überlauf), reine Logik mit Tests | M | ja (Tests laufen) | P1; **erledigt** |
| P6 | Fortschritts-Bus `Progress.Emit` und Adapter (Raid-Ende, Tagesbonus, Quests, Handin, Craft, Verkauf) | M | ja | Quest-Kern Q1; **Hinweis:** fasst `RaidManager`, `DailyBonus`, Händler an, nicht mit T1 bis T9 vermischen; **erledigt** |
| P7 | `PassService`: SP gutschreiben, Abholen, Premium (Kristalle, rückwirkend), Skip, Saison-Wechsel, Gnadenfrist, Auto-Gutschrift | L | ja | P4, P5, P6; **erledigt** |
| P8 | Pack-Lader für `season_pass` (gebündeltes JSON aus `Resources`, später `ContentRegistry`) | M | ja | P5; Liveops Paket 3; **erledigt** |
| P9 | Belohnungs-Ziele: Kosmetik-Freischaltung (vorhandene `Cosmetic`-Assets), Deko, `PROSPERITY`; **Titel und Profilrahmen fehlen noch im Spiel** (Profil-Fenster) | M | ja | P7; **erledigt** (nur Kosmetik, Items, Coins, Kristalle) |
| P10 | `GiftWindow` mit drei Tabs (Daily-Tab aus `DailyWindow` verschieben), Stufenleiste, Aufgaben-Tab, `dailyDot`-Logik in `HubScreen` | L | ja | P7; **erledigt** |
| P11 | UI-Feinschliff: Vorschau am Charakter, Toasts, Münz-/Crate-Effekt, Teaser vor Beginn, „Skip“-Dialog | M | ja | P10 |
| P12 | Art: Icons und Umfärbungen, 3 Deko-Modelle (Blender), Banner für den Pass | L | ja (Import) | P2 |
| P13 | Balancing mit Test-Daten, SP-Werte nachziehen (Daten), `pass.js` auf Tester-Verläufe eichen | S | nein | P7 |
| P14 | **Später:** Store-Anbieter (Echtgeld), Belege prüfen, Preise je Region | M | ja | Entscheidung Orhan |
| P15 | **Später:** Benachrichtigung „Tier erreicht, Tageslimit zurück“ (Opt-in), Wiederkehr-Saison aus `archive: rerun` | S | ja | Liveops Paket 22 |

Mindestweg für eine erste spielbare Version ohne Titel, Rahmen und Deko: P3, P4, P5, P6, P7, P8, P9 (nur Kosmetik, Items, Coins, Kristalle), P10. **Umgesetzt am 20.12.2026** (Entscheidungen Abschnitt 16: Empfehlungen angenommen, aber kein Einführungspreis, 10 Kosmetik ohne Titel/Rahmen, Kristall-Deckel 60 mit Karawane 20). Das sind etwa 2 L, 4 M, 1 S. Der Rest ist Politur und Art.

**Abstimmung mit den anderen Aufgaben:** Die Sessions für T1 bis T9 ändern `PlayerProfile`, `DailyBonus`, `TraderRanks`, `TraderStock`, `TraderWindow`, Inventare. Dieser Plan fasst davon nichts an, außer P6 (dort nur Aufrufe von `Progress.Emit`, ein Zweizeiler je Stelle, nach dem Merge von T1 bis T9). Die SP-Werte hängen nicht an der Spieler-XP (T1), nur die Tagesaufgaben mit `needs: map:suburbs` an der Kartenfreischaltung. Industrial Zone (T10) ist **nicht nötig**: Saison 1 fordert keine Industrial-Aufgabe (V9).

## 15. Echtgeld später einsteckbar

Der Premium-Kauf geht über ein Interface `IPassPurchase` mit `Price`, `CanBuy`, `Buy`:

| Anbieter | Stand | Verhalten |
| --- | --- | --- |
| `CrystalPurchase` | **jetzt** | zieht `premium.price.crystals` vom Wallet ab |
| `StorePurchase` | später | Produkt `premium.iap_sku`, Beleg von Unity IAP (Skill `unity:implement-in-app-purchases`), Beleg-Prüfung, Wiederherstellen-Knopf (Pflicht der Stores) |
| `GrantPurchase` | Test und Support | setzt `premiumSource = "grant"` (Debug-Menü) |

Regeln, damit es später ohne Umbau geht: Premium ist ein **Flag am Spielstand** (`premium`, `premiumSource`), nie eine Währung. Beide Käufe liefern **dieselben** Belohnungen. Ein Spieler, der mit Echtgeld kauft, bekommt auch die Premium-Kristalle (120); damit wäre das Echtgeld-Premium effektiv „günstiger“ als Kristalle. Wenn das nicht passt, setzt man für Echtgeld-Käufer die Premium-Kristalle auf 0 oder man senkt den Preis in Kristallen (Entscheidung Orhan). Der Pass bleibt auch ohne Echtgeld vollständig spielbar. Kristall-Kauf (Shop) kommt laut Liveops 6.1 erst nach M3, Kisten mit Waffen werden vorher getrennt (Entscheidung dort).

## 16. Offene Entscheidungen für Orhan

| # | Frage | Empfehlung |
| --- | --- | --- |
| 1 | Premium-Spur mit Coins, Rohstoffen und Kristallen (dieser Entwurf) oder nur Kosmetik (Liveops 6.1)? | wie Entwurf, weil die Kristalle den Preis tragen; sonst Preis auf 60 und Kristalle raus |
| 2 | Preis in Kristallen | entschieden: 1000 |
| 3 | Tier-Skip: 15 pro Tier, 10 pro Saison, bis Tier 25: einführen oder streichen? | einführen, gedeckelt |
| 4 | Kristall-Deckel pro Woche: 60 bei Karawane 20 (F7) oder 75 bei Karawane 40 | F7 (20 Kristalle) annehmen, Deckel 60 |
| 5 | Echtgeld später: ja, nein, erst nach M3? Gleiche Belohnung inklusive Premium-Kristallen oder ohne? | erst nach M3, Belohnung ohne die 120 Premium-Kristalle, nur Kosmetik und Komfort |
| 6 | Tageslimit 400 SP: passt es zu „jeden Tag ein Grund“ oder eher 300 (mehr Streckung) oder 500? | 400, per Testdaten prüfen |
| 7 | Saison-Länge 8 Wochen fest, oder erste Saison kürzer (6 Wochen) zum Testen? | 8 Wochen, 30 Tiers, einmal pro Saison anpassbar |
| 8 | Wiederkehr alter Saisons (`archive: rerun`): ja? Mit dem alten Pass vollständig oder nur Kosmetik als Shop-Eintrag? | ja, als gekürzte Version nach 2 bis 3 Saisons |
| 9 | Auto-Gutschrift nach Ende (kein Verfall erreichter Stufen): ja? | ja |
| 10 | Titel und Profilrahmen fehlen im Spiel: in Saison 1 weglassen und nur Kosmetik, Deko und Waffen-Looks nutzen? | weglassen, wenn Profil-Ticket nicht bis dahin steht |
| 11 | Namensgebung: „Season Pass“ (Spielersprache) oder „Saisonbuch“ (Liveops-Welt)? Im Spiel englisch. | „Season Pass“ im Tab, „Staubwinter“ als Saison-Titel |
| 12 | Wie viel Kosmetik-Art je Saison: 16 Einträge (davon 8 Umfärbungen) tragbar? | 10 Einträge für Saison 1 reichen (Tiers mit Rohstoffen füllen) |

## 17. Dateien

- Spec: `docs/superpowers/specs/2026-12-20-battle-pass-design.md` (dieses Dokument)
- Beispiel-Saison (Daten): `tools/economy/pass/pk.se.staubwinter.json`
- Prüfung und Simulation: `tools/economy/pass/pass.js` (`node tools/economy/pass/pass.js [pack.json] [--runs 3000] [--md ausgabe.md]`)
- Letzte Ausgabe: `tools/economy/pass/ergebnis.md`
