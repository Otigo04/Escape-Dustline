# Questline-Masterplan: Dustline

Stand 2026-12-20 · Orhan · überarbeitet nach der Entscheidung „Wirtschaft gilt, Questline wird eingepasst“ (Optionen a und c)

Dieser Plan beschreibt die Händler-Questlines, die Hauptstory und die wiederholbaren Aufträge für Escape Dustline. Er baut auf dem Spiel auf, wie es ist: Camp, die vier Händler, die drei Maps, die drei Bosse, Coins und Kristalle. Der erste Entwurf (Welt „Kaltenbruch“, sechs andere Händler, Kron und Dollar) ist ersetzt. Alle Dialoge sind deutsche Entwürfe; im Spiel stehen die Texte englisch (Konvention aus `docs/hub-plan.md`).

## Regeln seit dem Feedback zu 0.6.1

Diese Regeln gelten vor allem, was weiter unten steht. Coins, Items und XP in den Quest-Tabellen unten sind die alten Werte, es zählen die JSON-Dateien.

- **Questlinien je Person.** Jeder Geber erzählt Geschichten, jede ist eine Linie aus 3 bis 11 Quests mit eigenem Namen (`Resources/Quests/quests.lines.json`, 70 Linien, davon drei Abzweige zu einem Boss mit nur einer Quest; dort steht die Reihenfolge, `QuestPack.Link` macht daraus die `after`-Verbindungen). Wer eine Quest abgibt, bekommt von derselben Person sofort die nächste. Manche Quests öffnen dazu die Linie einer anderen Person; das steht als `after` an der ersten Quest dieser Linie.
- **Was offen ist** (`QuestBook.UpdateOpen`). Höchstens 5 Quests insgesamt (`MaxOpen`), 2 je Person (`MaxPerGiver`), 1 je Linie. Mara hat immer einen Schritt der Hauptstory offen, wenn es einen gibt. Fehlt für den nächsten Schritt Level, Rang oder die Quest eines anderen, pausiert die Linie, sagt das in einer Zeile und geht von selbst weiter. Neue Linien beginnen nur, wenn höchstens eine Quest übrig ist, dann bis 3 offen sind (`WaveSize`): Das ist die alte Wellenregel als Sicherheit. Alte Spielstände behalten jede angebotene, laufende und fertige Quest; Neues kommt erst, wenn Platz ist. Probelauf über 60 Raids: `QuestPaceTests`.
- **Reihenfolge.** `QuestLines` sortiert alle Quests nach Map-Freischaltung, Map, Level und Kapitel. `after`, Rang und Level gelten weiter, und keine Quest schickt auf eine gesperrte Map. Neue Quests müssen in eine Linie eingetragen werden; geheime stehen in keiner. `python3 tools/quest_audit.py` prüft das, `--lines` zeigt alle Linien mit Leveln.
- **Markierungen im Raid** nur für verfolgte Quests, die erste davon groß.
- **Belohnungen.** Alle XP-Stufen ein Viertel der alten Werte, Coins etwa die Hälfte (höchstens 1200 je Quest). Epische Waffen und Rüstung erst ab Level 14, legendäre und einzigartige ab Level 26. Munition höchstens 40 Stück, AP und HP 30. Test: `Rewards_AreAHelp_GoodGearComesLate`.
- **Aufträge.** Tagesaufträge verlangen etwa das Doppelte bis Dreifache der ersten Fassung, Wochenaufgaben ungefähr so viel wie damals, Saisonaufgaben des Passes mehr. Ein Gelegenheitsspieler (20 Minuten an 5 Tagen je Woche) soll alle 30 Pass-Stufen mit kleiner Reserve schaffen (`tools/economy/pass/pass.js`). Es zählen `orders.base.json` und das Pass-Paket.

## Abgleich mit der Wirtschaft

Entscheidung von Orhan (2026-12-20): Die Wirtschaft aus `docs/superpowers/specs/2026-12-20-economy-design.md` und `docs/wirtschaft-katalog.md` ist verbindlich (Option a), dazu wird die Questline eingepasst (Option c). Was in der Wirtschaft schon steht, wird benutzt. Was fehlt und die Quests wirklich brauchen, wird hinzugefügt. Es wird nichts Neues erfunden, was nicht aus dem Spiel oder dem alten Plan kommt.

### Währung

| Alt | Neu | Regel |
| --- | --- | --- |
| ₭ Kron (Hauptwährung) | **Coins** | Beträge nicht umgerechnet, sondern nach Kapitelband gesetzt (14.1). Ein Preis wie 400.000 ₭ passt nicht zu einem Verbandspäckchen für 12 Coins. |
| $ Dollar | entfällt | Wolhas Dollar-Geschäfte laufen in Coins. |
| Graumarken | **Kristalle** | 1 Graumarke = 2 Kristalle, nur an Kapitel-Finalen, Bossen und Enden. Kristalle gibt es nur einmalig und gedeckelt (14.1). |
| Händlerumsatz (400.000 ₭ …) | Rang-Kosten in Coins | Die Kosten stehen in `TraderContentBuilder.cs` (zum Beispiel Weapon Dealer 400 / 1200 / 3000 / 8000). |
| Ruf (REP, LL1 bis LL4) | **Händler-Rang 1 bis 4 (Weapon Dealer 5)** | Der Rang kommt aus den Rang-Quests der Händler (`TraderRanks.cs`), nicht aus Ruf. Rabatt und Verkaufsbonus je Rang stehen in der Spec (8.2). |
| XP in Zehntausenden | Spiel-XP | `PlayerProfile.XpForLevel`: Level 1 zu 2 kostet 600 XP, Level 10 zu 11 etwa 21.300. Hier als Stufen S 50 / M 100 / L 225 / XL 500 / Boss 1000. |

Preisregeln für Belohnungen: Eine Abgabe-Quest zahlt Coins plus Itemwert (Verkaufswert laut Katalog) höchstens das 1,5-Fache des Abgabewerts. Sonst druckt die Quest Geld und bricht Invariante 3 der Spec. Fund-Quests (ein Questitem bergen) haben keinen Abgabewert und zahlen nach dem Kapitelband.

### Die sechs alten Händler auf die vier Händler im Spiel

Die Namen im Spiel bleiben (Quartermaster, Weapon Dealer, Armor Dealer, Scrap Dealer). Von den alten Figuren kommen Vorgeschichte, Stimme, Geheimnis und Quests, nicht die Eigennamen.

| Alter Händler | Wird | Übernommen | Entfällt oder wartet |
| --- | --- | --- | --- |
| Konrad „Der Brauer“ Hagel (Waffen, Munition, Mods) | **Weapon Dealer** | brummige Stimme, Waffenlager-Vergangenheit, Geheimnis „hat die Raider mitbewaffnet“, Gegenspieler Block Captain, Quest-Bogen | Bier-Brennerei und Bier-Craft (Versteck-Module gibt es nicht) |
| Schwester Ilka Morand (Medizin, Proviant) | **Quartermaster** | ruhige, genaue Stimme, Schuld an den neun zurückgelassenen Patienten, Medizin-Quests | Gegenmittel, Kontamination, Hebamme, Strahlung |
| Kommandant Elias Rask (Rüstung Klasse 5 bis 6, Elite-Ausrüstung) | **Armor Dealer** | knappe Militär-Stimme, ehemaliger Polizeichef, Plan „das Tor von Sunset Heights fällt“, Gegenspieler Block Captain | Damm und Flutentscheidung, Wache als Fraktion |
| Mütterchen Wolha (Tauschhandel, Raritäten) | **Scrap Dealer** | Sprichwörter, „Kindchen“, harte Verhandlerin, Schmugglerrouten, Schwarzmarkt-Kapitel | Enkel-Zwillinge, Graumarken-Währung |
| „Zeiger“ (Elektronik, Intel, Optiken, Schlüssel) | **später freischaltbar** (nicht jetzt) | seine Elektrik-Quests laufen vorläufig im Kapitel 3 des Scrap Dealers („Wire and Sparks“, Rang 3 passt zu seinem Elektronik-Sortiment) | eigener Händler mit Schlüsseln, Stash-Karten, Mods und Intel: Abschnitt 3.4 |
| Förster Matthis Brandt (Jagd, Fallen) | **später freischaltbar** (nicht jetzt) | Abschnitt 3.4 | alles bis dahin |

Die beiden späteren Händler sind nur vorgemerkt. Es gibt dafür kein Gebäude, keinen Stand und keinen Platz in den Zahlen unten.

### Items

| Alt | Neu |
| --- | --- |
| Tauschwaren `IT-BAR-xxx`, Wertsachen `IT-VAL-xxx`, Medizin `IT-MED-xxx`, Elektronik `IT-TEC-xxx`, Dokumente `IT-DOC-xxx`, Schlüssel `KEY-Zxx-xx`, Ausrüstung und Werkzeug | **IDs aus dem Katalog** (`cigarettes`, `circuit_board`, `valeria_barn_key`, `bp_suppressor` …), Zuordnung in 5.1 |
| Questitems `IT-QST-xxx` (51 Stück) | **18 neue Questitems** in der Kategorie `Quest` (`q_…`, 5.2). Sie stehen jetzt in `tools/economy/data2.js`, im Katalog und in der Icon-Liste. Der Rest entfällt oder nutzt Katalog-Items. |
| Waffen und Munition der alten Welt | Waffen, Munition und Mods aus dem Katalog (zum Beispiel Habicht = Blueprint: Longshot .50, Valks Sturmgewehr = Captain's Burst Rifle) |

### Entfernt

- **PvP und Konkurrenz um Questitems:** Fraktion „Andere Berger“, `shared_spawn`, Wettlauf um Fundstücke. Das Spiel ist offline PvE (GDD).
- **Nahkampf:** `cond.weapon=melee`, Nahkampf-Gegner als Quest-Ziel („Die Grauen: Nahkampf“), alle Nahkampf-Items. Es gibt nur Schießen (Orhan, 2026-12-20).
- **Blutung, Schmerz, Vergiftung:** `cond.status=bleeding/pain`, Atropin, Wundklammer-Set, Giftpfeile der Hebamme, Strahlung, Gasfilter. Weder GDD noch Wirtschaft sehen diese Zustände vor. Sie stehen in der Später-Liste (Abschnitt 15).
- **Server-Dinge:** Saison, Community-Abstimmung für das Ende, Prestige-Reset, serverweite Flags. Das Spiel läuft offline, ein Ende wird pro Spielstand gewählt.
- **Alte Maps und ihre Welt:** Velmor-Chemiewerk, Staudamm, Klinikum, Moorwald, Bunker, Prototyp K-7, ORDNA, Graufalter. Ersatz: Valeria, Suburbs, Industrial (Abschnitt 2).
- **Neue Figuren:** Dr. Sieg, Pater Anselm, Lotte, Echo-3, Kalle Ruß, die Zwillinge Hartung, die Hebamme und Oberst Valk als eigene NPCs kommen nicht vor. Ihre Rollen übernehmen vorhandene Figuren (Mara, die drei Bosse) oder sie fallen weg.

### Was an der Wirtschaft hängt

- Quest-Belohnungen und Abgaben nutzen nur Katalog-Items und die Preise aus der Spec. Kein Quest-Item hat einen Preis.
- Blaupausen aus dem Katalog (`bp_…`) sind die Belohnungen für Kapitel-Finale. Alle 9 sind verteilt (Abschnitt 5.3).
- Die Rang-Quests der Händler bleiben, wie sie in `TraderContentBuilder.cs` stehen. Die Story-Quests aus diesem Plan sind **zusätzliche Aufträge**: Sie kommen in kleinen Wellen (nächster Abschnitt), sind freiwillig und blockieren keinen Rang.

## 1. Überblick und Konventionen

Der Plan umfasst **4 Händler mit 248 Story-Quests in 58 Kapiteln, 56 Hauptstory-Quests in 12 Akten, 3 Boss-Aufträge (`Q-IND`), 3 Geheimquests**, dazu wiederholbare Aufträge und ein Endgame. Jede Quest, jedes Item und jeder Dialog hat eine feste ID, damit neue Inhalte ohne Umbau dazukommen.

### 1.1 Designziele

- **Extraction-Gefühl:** Questitems müssen gefunden, *überlebt* und rausgebracht werden. Tod mit dem Item = das Item geht verloren wie alles im Raid-Inventar, liegt aber beim nächsten Raid wieder am Fundort (kein Questitem geht dauerhaft verloren).
- **Zwei Sorten Arbeit:** Abgeben (Items aus dem Lager) und Handeln vor Ort (finden, ablegen, besuchen, besiegen).
- **Händler als Menschen:** Jeder Händler hat Motiv, Geheimnis und Gegenspieler. Die Dialoge verraten nach und nach, wie Camp, Raider und die drei Bosse zusammenhängen.
- **Entscheidungen ohne Sackgasse:** Es gibt Wahlen mit Folgen für Text, Belohnung und Ende, aber nie eine, die Fortschritt sperrt.
- **Modular:** Neue Händler, Kapitel oder Items sind neue Abschnitte mit eigenem Kürzel, ohne Änderung an bestehenden IDs.

### 1.2 ID-Schema

| Objekt | Schema | Beispiel |
| --- | --- | --- |
| Händler | Stock-ID aus dem Spiel, Kürzel `QM`, `WD`, `AD`, `SD` (später `ZEI`, `FOR`) | `weapon_dealer`, `WD` |
| Map | ID aus `RaidMaps` | `valeria`, `suburbs`, `fields`, `industrial`, `depot`, `forest`, `quarry`, `oldtown`, `checkpoint`, `harbor`, `mine` |
| Quest | `Q-<KÜRZEL>-<KAPITEL>-<NR>` | `Q-WD-02-02` |
| Hauptstory-Quest | `Q-MAIN-<AKT>-<NR>` | `Q-MAIN-3-02` |
| Wiederholbare Quest | `R-<KÜRZEL>-<NR>`, `R-WEEK-<NR>` | `R-QM-01` |
| Geheimquest | `Q-SEC-<NR>` | `Q-SEC-01` |
| Item | ID aus dem Katalog (`snake_case`); Questitems `q_…` | `cigarettes`, `q_captain_iou` |
| Dialog | `DLG-<QUEST-ID>-<PHASE>` | `DLG-Q-WD-02-02-OFFER` |
| Flag | `FLAG_<NAME>` | `FLAG_AD_TOR_LAUT` |
| Event | `EV-<NR>` | `EV-01` |

Dialogphasen: `OFFER` (Angebot), `ACCEPT`, `DECLINE`, `PROGRESS` (Zwischenstand), `TURNIN` (Abgabe), `FAIL`, `AFTER` (Nachgespräch, optional).

### 1.3 Item-Kategorien

Es gelten die Kategorien der Wirtschaft: Verbrauchsgut, Rohstoff, Wertsache, Ausrüstung, Munition, Wurfwaffe, Tauschware, Komponente, Schlüssel und Karten, Waffenmod, Bauplan und neu **Questitem** (`Quest`, nicht käuflich, nicht verkäuflich, nicht zerlegbar).

### 1.4 Wie dieses Dokument erweitert wird

1. Neuer Händler → neuer Abschnitt hinter Kapitel 9, Kürzel in Tabelle 3.1 eintragen. Die späteren Händler (3.4) haben ihre Kürzel schon.
2. Neues Kapitel eines Händlers → Unterabschnitt anhängen, nächste freie Kapitelnummer.
3. Neues Item → zuerst im Katalog suchen. Nur wenn nichts passt: `tools/economy/data2.js` (Kategorie `Quest`), `node tools/economy/validate.js`, dann die Generatoren.
4. Jede Quest folgt dem Muster aus Kapitel 13.
5. Gestrichene Inhalte werden als `DEPRECATED` markiert, nicht gelöscht (Spielstände verweisen auf IDs).

## 2. Welt und Zonen

### 2.1 Die Welt

Die **Dustline** ist die staubige Grenzzone zwischen den verlassenen Ortschaften Valeria und Tungelheim. Raider-Banden halten die Gegend. Wer hier strandet, sammelt sich im **Camp**, das Mara (die Älteste) zusammenhält: Dein Truck ist hin, die Raider haben dem Camp fast alles genommen, und es wird Stück für Stück neu aufgebaut. Das ist der Stand aus dem Spiel (Mara per Funk im Tutorial, `HubGuide`, Camp-Führung).

Die Spieler sind namenlose Läufer: Sie gehen im Auftrag der Händler hinaus, holen, was das Camp braucht, und kommen über die Extraktion zurück.

### 2.2 Fraktionen

| Fraktion | Wer | Verhalten | Rolle in Quests |
| --- | --- | --- | --- |
| **Camp** | Mara und die Händler | friedlich, auf Läufer angewiesen | Questgeber, Ziel der Lieferungen |
| **Raider** | Scavenger, Raider (MP, Salven), Tank, Sprengstoff, Elite-Raider | feindlich, Lärm lockt sie an, Routinen am Lagerfeuer und auf Wache | Ziele der Eliminieren-Quests |
| **Die drei Bosse** | Scrap Warlord, Block Captain, The Foreman | feste Plätze, mindestens Loot-Stufe Epic | Meilensteine der Story |

Mehr Fraktionen gibt es nicht. Die alten Gruppen (Graue, Wache, ORDNA) fallen weg oder stehen in Abschnitt 15.

### 2.3 Maps und Orte

Quests benutzen nur Orte, die es in den Map-Specs gibt.

| ID | Map | Schwierigkeit | Orte, die Quests brauchen | Stand |
| --- | --- | --- | --- | --- |
| `valeria` | Valeria Village | leicht | Ruine, alter Wachposten, Bauernhaus, Scheune, Kapelle, Waldrand, Absturzstelle deines Trucks (aus dem Tutorial, Lage offen) | spielbar |
| `suburbs` | Tungelheim Suburbs | mittel | Ortseingang mit Tankstelle, Altdorf (Linden Allee, Kirche, Kneipe, Bäckerei), Stadtpark, Supermarkt (Büro, Lager, Kühlschrank), Grundschule mit Turnhalle, Apotheke, Sunset Heights (Villen, Tor, Pool, Boss), Ausgänge Bus Hall, Drain Outlet, Rail Crossing | spielbar |
| `fields` | Harvest Fields | mittel | Bauernhaus, rote Scheune, Kornkreis, Erntefest, Friedhof der Mähdrescher, Hangar, Windmühle, Kathedrale, Dreschplatz (Liste mit Punkten in 10.8), Ausgänge County Road, Grain Train, Crop Duster | im Bau (`docs/superpowers/specs/2026-12-22-harvest-fields-design.md`) |
| `industrial` | Tungelheim Industrial Zone | schwer | Werktor, Lagerhallen, Rail Yard, Kraftwerk, Raffinerie, Fabrikhalle, Schrottplatz, Schmelze mit Foreman-Büro und Tresor | geplant, „Coming soon“ |
| `depot` | Tungelheim Depot | mittel | Güterschuppen, Rangierbahnhof, Ablaufberg-Turm, Stellwerk, Tafel, Bahnsteig, Kohlenhof, Wasserturm, Nordstern (Speisewagen, Schlafwagen), Bahnhofsplatz, Lokschuppen (Liste mit Punkten in 10.9), Ausgänge Service Road, The 4:15, Handcar | im Bau (`docs/superpowers/specs/2026-12-22-rail-depot-design.md`) |
| `forest` | Blackpine Forest | schwer | Försterhaus, Wintermarkt mit Baum und Karussell, Sägewerk, Jägerlager, gefrorener See mit Flugzeug und Bootshaus, Seilbahnstation, Steinkreis, Wolfshöhle, Jagdhütte, Rodelbahn (Liste mit Punkten in 10.10), Ausgänge Forest Road, Last Gondola, Ranger Flare | im Bau (`docs/superpowers/specs/2026-12-22-blackpine-forest-design.md`) |
| `quarry` | Kestrel Quarry | mittel | Waage, Badeplatz am türkisen See, Schaufelradbagger, Werkstatthalle, Brecher, Bohrfeld, Falkenstatue, Goldader, Bergstation, Kantine, Pulvermagazin, Aussichtspunkt (Liste mit Punkten in 10.12), Ausgänge Quarry Gate, Stone Truck, Rim Trail | im Bau (`docs/superpowers/specs/2026-12-23-kestrel-quarry-design.md`) |
| `oldtown` | Old Tungelheim | schwer | Stadttor, Stierbrunnen, Bäckerei, Puppendoktor, Taubenschläge, Uhrmacher, Druckerei, Kräutergarten auf dem Dach, alte Tram, Theater, Bahnsteig im Tunnel, Ratssaal, drei Stundentüren (Liste mit Punkten in 10.13), Ausgänge City Gate, Last Line, Tower Rope | im Bau (`docs/superpowers/specs/2026-12-23-old-tungelheim-design.md`) |
| `checkpoint` | Checkpoint Zero | schwer | die Schlange, Schulbus, Feldküche, Zollhalle, Abschlepphof mit Gepäckkarussell, Zellen, Funkraum und Wehrgang in der Mauer, Panzerwrack im Mohn, The Eye, weiße Linie, Café, Gästehaus, Kapelle (Liste mit Punkten in 10.14), Ausgänge The Way Back, River Boat, Border House (nur mit Visum) | im Bau (`docs/superpowers/specs/2026-12-23-checkpoint-zero-design.md`) |
| `harbor` | Rust Harbor | schwer | Fischmarkt, Pfahldorf, Leuchtturm, Karaokebar, Hotel, Seemannskirche, Aquarium, Boxtown, Laderaum und Brücke der MS Halden, Kasino, Helling, Wracks, Sardinenfabrik, Obsthalle, Baumhaus (Liste mit Punkten in 10.16), Ausgänge Harbor Road, Night Submarine, Pilot Boat (nur bei brennendem Leuchtturm) | im Bau (`docs/superpowers/specs/2026-12-23-rust-harbor-design.md`) |
| `mine` | Hollow Mine | sehr schwer | Lampenraum, Kristallgrotte mit altem Stollen, schwarzer See, Kapelle der heiligen Barbara, Knochengalerie, Pochwerk, Aufzughalle (Liste mit Punkten in 10.17), eine Ebene; Ausgänge The Lift (laut), Old Adit, Drainage Tunnel | spielbar (`docs/superpowers/specs/2026-12-25-hollow-mine-design.md`) |

Quests, die Industrial brauchen, tragen das Zeichen **[IND]** und bleiben unsichtbar, bis die Map spielbar ist. Seit der Weltkarte (`RaidMaps.cs`, `docs/karten-plan.md`) **öffnen die Maps nach Level**: Valeria 1, Suburbs 4, Harvest Fields 7, Industrial 10, Depot 12, Kestrel Quarry 14, Rust Harbor 15, Old Tungelheim 17, Blackpine Forest 18, Hollow Mine 20, Checkpoint Zero 22 (dazu `Q-MAIN-4-03`). Jede Quest mit einer Map trägt deshalb mindestens deren Level als `level`; `QuestContentTests` prüft das. Die letzte übrige Map (Signal Mountain) hat noch keine Szene: Keine Quest darf sie verlangen, Texte dürfen auf sie hinweisen (Akt VI). `UNLOCK_ZONE` gibt es weiterhin nicht.

### 2.4 Bosse

| Boss | Map | Gefolge | Beute (Wirtschaft) | Rolle im Plan |
| --- | --- | --- | --- | --- |
| **Scrap Warlord** (ca. 520 LP, Salven, Granaten) | Valeria | 2 Raider | Warlord's Crown (erster Sieg sicher, danach 25 %), Warlord's Scattergun und Moonshine (5 %) | Akt II, Scrap Dealer, Armor Dealer |
| **Block Captain** (ca. 650 LP, Sturmgewehr in 3er-Salven, Granaten) | Suburbs, Sunset Heights | 2 Raider | Captain's Signet, Captain's Burst Rifle (5 %) | Akt III, Gegenspieler von Weapon Dealer, Quartermaster und Armor Dealer |
| **The Reaper** (Sense in Schlagfolgen, Sicheln, Erdreihen, taucht im Weizen unter, ruft seine Erntehelfer als Vogelscheuchen, zündet am Ende seinen Weizenring an) | Harvest Fields, Dreschplatz | keins | Reaper's Sickle | Akt VII, Weapon Dealer Kapitel 8; war der Erntemeister Lindner (10.8) |
| **The Switchman** (Weichenhebel, Signallaterne, dreht die Drehscheibe, lässt Wagen aus den Toren rollen) | Depot, Lokschuppen | keins | Switchman's Lantern | Akt VIII, Weapon Dealer Kapitel 9; war der Stellwerksmeister Konrad Ahlers (10.9) |
| **The Poacher** (lange Büchse, wirft Bäreneisen, pfeift zwei Hunde heran, löscht am Ende die Lampen: dann sieht man nur noch seine Spuren) | Blackpine Forest, Jagdhütte | zwei Hunde | Poacher's Whistle | Akt IX, Weapon Dealer Kapitel 10; war der Förster Elias Kray (10.10) |
| **The Powderman** (Dynamit, rollende Fässer, Bohrlochreihen, sprengt die Deckung weg, zieht jeden Angriff mit Horn oder Zuruf vor) | Kestrel Quarry, Pulvermagazin | keins | Powderman's Plunger | Akt X, Weapon Dealer und Armor Dealer Kapitel 13; war der Sprengmeister Anton Rieker (10.12) |
| **The Bullnuss** (eiserne Nuss an der Ankerkette, rennt in Säulen und ist dann benommen, schlägt die gefallene Glocke, wirft Leute hinaus) | Old Tungelheim, Ratssaal | keins, er ruft nie Hilfe | The Bullnuss Helmet | Akt XI, Weapon Dealer und Armor Dealer Kapitel 14; war Kraftmensch und Türsteher Bruno Nussbaum (10.13) |
| **Paulingo** (1750 LP, Phasen bei 65 % und 30 %; wirft Molotows, legt Benzinspuren, schwingt den Beutesack, ruft den Fluchtwagen; je weniger Leben, desto schneller und stärker; Flasche aus der Hand schießen, vier Hydranten löschen) | Checkpoint Zero, Zero Plaza | kleine Maskierte (`matchstick`), höchstens drei zugleich und acht im Kampf | Paulingo's Mask | Akt XII (Abzweig `Q-MAIN-12-07`), Weapon Dealer Kapitel 15; ein Bankräuber (10.14) |
| **The Dschungelmungel** (1550 LP, Phasen bei 66 % und 33 %; Kokosnüsse, Sturmlauf, Lianen, Wurzeln, Bananenschalen; sein Papagei sagt jeden Angriff an und lügt zuletzt manchmal; die Riesenblume Old Gertrude verschluckt ihn, wenn man ihn hineinlockt) | Rust Harbor, Lichtung im Dschungel | keins | The Mungel Mask | Akt XIII (Abzweig `Q-MAIN-13-07`), Weapon Dealer Kapitel 17; war der Schiffskoch Manfred Ungel (10.16) |
| **The Lampman** (Salven aus dem Maschinengewehr mit ruhigen Phasen dazwischen, Laser aus der großen Lampe, Artillerie von oben; bei 50 % ETERNAL DEATH: es wird dunkel, dreimal zielt er 5 Sekunden, nur hinter einem Stein überlebt man) | Hollow Mine, The Great Dark | keins | The Lampman's Lantern | Akt XIV (Abzweig `Q-MAIN-14-05`); war der Lampenmeister Osric Hale (10.17) |
| **The Foreman** (Phasen, ruft Verstärkung, Ofen als Gefahrenzone) | Industrial, Schmelze | Elite-Raider | Foreman's Master Key, Rivet Cannon und Welding Mask (5 %) | Akt IV, Weapon Dealer Kapitel 5 |

### 2.5 Weltzustands-Flags

Flags gelten pro Spielstand. Sie ändern Dialoge, Belohnungen und das Ende, nie den Zugang.

| Flag | Gesetzt durch | Wirkung |
| --- | --- | --- |
| `FLAG_QM_VERGEBEN` / `FLAG_QM_ARMOR_INFORMIERT` / `FLAG_QM_SCHWEIGEN` | `Q-QM-03-04` | Dialog des Quartermasters in `Q-QM-04-04` |
| `FLAG_WD_BEICHTE` / `FLAG_WD_GEHEIM` | `Q-WD-03-05` | Dialog des Armor Dealers, kleine Belohnung |
| `FLAG_AD_TOR_LAUT` / `FLAG_AD_TOR_LEISE` | `Q-AD-04-03` | Sunset-Heights-Tor gesprengt oder geöffnet (Text und Belohnung) |
| `FLAG_SD_LISTE_CAMP` / `FLAG_SD_LISTE_BEHALTEN` | `Q-SD-04-03` | Dialog der Scrap-Dealer-Enden, Maras Reaktion |
| `FLAG_END_QM` / `_WD` / `_AD` / `_SD` | `Q-MAIN-5-02` | gewähltes Ende (10.6) |

## 3. Händler und NPCs

Vier Händler geben Quests. Jeder hat einen Rang (1 bis 4, der Weapon Dealer bis 5), ein Sortiment aus `TraderContentBuilder.cs` und ein Geheimnis, das seine Questline aufdeckt. Das Kapitel n öffnet mit Rang n; bei den Langzeit-Kapiteln (Quartermaster, Armor Dealer und Scrap Dealer ab 5, Weapon Dealer ab 6) steht der Rang in der Quest (`rank`), dazu kommt ein Spieler-Level (`level`).

### 3.1 Übersicht

| Kürzel | Händler im Spiel | Standort | Sortiment und Ankauf (Wirtschaft) | Vorbild im alten Plan | Rang-Titel (Kapitel) |
| --- | --- | --- | --- | --- | --- |
| `QM` | **Quartermaster** | Trader Post (60 Münzen) | Verbandszeug, Munition, Granaten, Energiezellen; kauft Verbrauchsgüter, Munition, Wurfwaffen | Schwester Ilka | Open Shelves, Paying Dues, Dead Men's Pockets, Warehouse Rights |
| `WD` | **Weapon Dealer** | Weapon Dealer (120 Münzen) | Waffen von der Sawed-Off bis zur Rail Gun, AP- und HP-Munition; kauft Waffen | Der Brauer | Open for Business, Proof of Steel, Raider Bounty, The Collector, Legends |
| `AD` | **Armor Dealer** | Armor Dealer (120 Münzen) | Helme, Westen, Stiefel, Rucksäcke bis zur Warlord Plate; kauft Rüstung, Rucksäcke, Komponenten | Kommandant Rask | Hand-Me-Downs, Padded and Patched, Plated, Warlord's Weight |
| `SD` | **Scrap Dealer** | Scrap Dealer (80 Münzen) | Scrap, Cloth, Metal, Electronics, viele Barter-Deals; kauft Rohstoffe, Wertsachen, alle Tauschwaren | Mütterchen Wolha (und Zeigers Elektrik) | Open Heap, Fair Weights, Wire and Sparks, The Black Market |

Dazu bleiben die Figuren des Camps unverändert: **Mara** (Älteste, Erzählerin, Funk), **Gatekeeper** (Raid-Tor), **Tailor** (Kosmetik) und die **Dust Caravan** (Wanderhändler alle 4 Raids).

### 3.2 Profile

**Quartermaster (Vorbild: Ilka)**

- *Vorgeschichte:* Krankenschwester in Tungelheim, führte in der Turnhalle der Grundschule ein Notlazarett. 31 Patienten hat sie hinausgebracht, 9 musste sie zurücklassen. Im Camp versorgt sie alle mit dem, was fehlt.
- *Stimme:* Ruhig, genau, medizinisch trocken, wird scharf bei Respektlosigkeit. Sagt „Läufer“.
- *Geheimnis:* Sie hat dem Block Captain Medikamente überlassen, damit seine Leute die Turnhalle in Ruhe ließen. Die neun starben trotzdem.
- *Gegenspieler:* Block Captain.
- *Typischer Satz:* „Ich frage nicht, woher du das hast. Ich frage, ob es steril ist.“

**Weapon Dealer (Vorbild: der Brauer)**

- *Vorgeschichte:* Früher Waffenhändler und Lagerhalter der Gegend. Sein Lager hat er nie verlassen.
- *Stimme:* Brummig, trockener Humor, Vergleiche aus dem Brauhandwerk (Waffen „lagern“, Munition „reift“). Nennt den Läufer „Jungspund“, ab Rang 4 „Stammgast“.
- *Geheimnis:* Vor dem Zusammenbruch hat er dem Block Captain achthundert Gewehre verkauft, Seriennummern ab 4400. Der Captain hat nie bezahlt und die Waffen gegen das Camp gewendet.
- *Gegenspieler:* Block Captain.
- *Typischer Satz:* „Gutes Bier braucht Zeit. Gute Munition braucht Geld. Du hast keins von beidem, also lauf.“

**Armor Dealer (Vorbild: Rask)**

- *Vorgeschichte:* Früher Polizeichef von Tungelheim. Das Tor und die Barrikaden von Sunset Heights hat er selbst planen lassen, als es noch Schutz bedeutete. Heute will er die Suburbs zurückholen.
- *Stimme:* Knapp, militärisch, misstrauisch gegenüber Läufern, lobt selten. Sagt „Rekrut“, ab Rang 3 „Soldat“.
- *Geheimnis:* Das Tor ist sein Entwurf. Der Block Captain hat es nur übernommen. Er weiß, wo seine Schwachstelle liegt, und das hat er dem Camp lange verschwiegen.
- *Gegenspieler:* Block Captain.
- *Typischer Satz:* „Ich bezahle nicht für Versuche. Ich bezahle für Ergebnisse.“

**Scrap Dealer (Vorbild: Wolha, dazu Zeigers Elektrik)**

- *Vorgeschichte:* Alte Schmugglerin, schon vor dem Zusammenbruch im Grenzhandel. Kennt jeden Pfad und jedes Versteck. Ihr Mann war Signalwärter am Bahnübergang (Rail Crossing).
- *Stimme:* Sprichwörter, „Kindchen“, handelt hart und gern.
- *Geheimnis:* Sie hat jahrelang Beute der Raider aufgekauft („Ich nehme alles“) und erst spät begriffen, dass ein Teil davon dem Camp gehörte.
- *Gegenspieler:* The Foreman, der Mann hinter den Raidern, der die Beute weiterverkauft.
- *Typischer Satz:* „Alles hat seinen Preis, Kindchen. Nur Dummheit gibt’s umsonst.“

### 3.3 Nicht-Händler-Figuren

| Figur | Ort | Funktion |
| --- | --- | --- |
| **Mara** | Camp, Ältestenplatz; per Funk im Tutorial | Erzählerin der Hauptstory, Ziel der Hauptstory-Abgaben, Tagesbonus |
| **Gatekeeper** | Raid-Tor | Raid-Start, ein Satz zu jedem Akt |
| **Tailor** | Schneiderzelt | Kosmetik-Belohnungen und Titel-Anzeige |
| **Dust Caravan** | Camp, alle 4 Raids | nimmt Trophäen und Intel, Tausch-Deals |

Es werden keine neuen Figuren angelegt. Bosse sind keine Dialogpartner.

### 3.4 Später freischaltbar (nicht Teil dieses Umfangs)

Diese zwei bleiben aus dem alten Plan übrig. Sie sind **ausdrücklich nicht jetzt**: kein Gebäude, kein Stand, keine Quests in den Zahlen dieses Dokuments. Sie sind als Erweiterung gedacht, die ohne Umbau einhängt.

| Kürzel | Händler | Idee | Reservierte Quests | Voraussetzung |
| --- | --- | --- | --- | --- |
| `ZEI` | „Zeiger“, ehemaliger Funker, nur per Funk | Händler für Schlüssel, Stash-Karten, Bauplan-Rezepte, Waffenmods (Visiere) und Intel. Stimme: schnell, sarkastisch, sagt „Node“ zum Läufer. Geheimnis: Er hat die Funk-Warnung vor dem Zusammenbruch nicht weitergegeben. | `Q-ZEI-01-01` bis `Q-ZEI-04-05` (20 Quests, noch nicht ausgearbeitet; erste Idee: Sender auf Kirchturm, Supermarktdach und Schuldach, siehe `Q-SD-03-01`) | Schlüssel-System (W11) und Mod-System (W10) im Spiel; ein Gebäude „Radio Shack“ |
| `FOR` | Förster | Händler für Fallen (Bear Trap, Tripwire Mine), Ghillie Poncho, Armbrust-Munition. Stimme: wortkarg, Naturvergleiche. Geheimnis offen. | `Q-FOR-01-01` bis `Q-FOR-01-05` (5 Quests, Muster für kleine Händler) | Fallen und Armbrust (W12) im Spiel; Platz im Camp |

## 4. Systeme: Rang, Quest-Arten, Belohnungen

Rang und Preise bleiben bei den Händlern (Spec 8). Quests sind der erzählte Teil: Sie schalten Dialog, Blaupausen, Schlüssel, einzelne Deals und Titel frei.

### 4.1 Rang und Kapitel

| Rang | Kapitel | Rang-Kosten | Rabatt beim Kaufen | Bonus beim Verkaufen |
| --- | --- | --- | --- | --- |
| 1 | Kapitel 1 | 0 | 0 % | 0 % |
| 2 | Kapitel 2 | Münzen und Rang-Quests laut `TraderContentBuilder.cs` | 3 % | 2 % |
| 3 | Kapitel 3 | wie oben | 6 % | 4 % |
| 4 | Kapitel 4 | wie oben | 9 % | 6 % |
| 5 (nur Weapon Dealer) | Kapitel 5 | 8000 Münzen und Rang-Quests | 12 % | 8 % |

Story-Quests eines Kapitels sind verfügbar, sobald der Rang erreicht ist und die Map spielbar ist. Sie müssen nicht in der Reihenfolge der Tabelle gespielt werden, außer bei „Voraussetzung“.

### 4.2 Quest-Arten

Die Arten, die das Spiel schon zählt (`QuestKind` in `TraderRanks.cs`), und die, die neu gebaut werden müssen.

| Art | Ziel | Im Spiel heute | Neu zu bauen |
| --- | --- | --- | --- |
| `HANDIN` | Items aus dem Lager abgeben | ja (`HandIn`) | Abgabe an einen anderen Händler |
| `KILL` | Gegner besiegen | ja (`DefeatEnemies`, `DefeatRaiders`) | Filter: Map, Waffe, Munitionsart, Nacht, Entfernung, Kopfschuss, leise |
| `SEARCH` | Container oder Leichen durchsuchen | ja (`SearchCrates`, `SearchBodies`) | Filter nach Containerart (Weapon Case, Apothekenregal, Kühlschrank) |
| `BOSS` | Boss besiegen | ja (`DefeatBoss`) | welcher Boss, Tageszeit |
| `EXTRACT` | Raid überleben und extrahieren | ja (`Extract`) | Serie ohne Tod (`STREAK`) |
| `FETCH` | Questitem finden und herausbringen | nein | Questitem-Kategorie, Fundort-Spawn, Wiederkehr bei Tod |
| `PLACE` | Questitem an einem Ort ablegen: Knopf drücken, 15 s dabei bleiben (`QuestActions`); `VISIT` mit `action` genauso | nein | Interaktionspunkt im Raid |
| `VISIT` | Ort betreten oder beobachten | nein | Trigger-Zonen, Haltezeit |
| `MULTI` | mehrere Teilziele | nein | Ziel-Liste je Quest |
| `CHOICE` | Entscheidung im Dialog | nein | Dialogbaum und Flags |
| `DIALOG` | Gespräch ohne Wahl | nein | Dialogfenster mit Sprechblase (gibt es im Camp schon) |

**Bedingungen:** `night` (Tageszeit „Night“ im Raid-Fenster gibt es schon), `map=<id>`, `weapon=<id>`, `class=pistol|rifle`, `ammo=energy`, `distance>=<m>`, `headshot`, `silent` (Suppressor oder Scrap Crossbow), `no_death` (Serie), `raid_minutes<=<n>` (Zeitlimit ⏱). **Gestrichen:** `melee`, `status=bleeding/pain`, `armor=none`, `gear=gasmask`, `in_zone` (ersetzt durch `map`).

**Neu seit 2026-12-22** (`QuestData.cs`, `QuestBook.cs`, `QuestRaidDirector.cs`):

| Baustein | Bedeutung | Gilt für |
| --- | --- | --- |
| Art `USE` | einen Vorrat (Essen, Medizin, Stim) im Raid benutzen; zählt auch, wenn der Raid verloren geht | `item`, `count` |
| Bedingung `wear:<item>` | das Teil ist angezogen; mehrere gelten zusammen | `KILL`, `BOSS` (beim Kill), `VISIT`, `SEARCH` (vor Ort), `EXTRACT`, `RAIDS`, `STREAK` (am Ende des Raids) |
| Bedingung `buff:<item>` | die Wirkung des Stims läuft gerade | `KILL`, `BOSS` |
| `night`, `day` | jetzt auch ohne Kills | zusätzlich `SEARCH`, `EXTRACT`, `RAIDS`, `STREAK` |

**Neu für die Harvest Fields** (nur dort erfüllbar, `QuestContentTests` prüft das):

| Baustein | Bedeutung | Gilt für |
| --- | --- | --- |
| Bedingung `in_wheat` | der Läufer steht in hohem Korn, Mais oder Sonnenblumen (`Wheat.IsTall`) | `KILL`, `BOSS`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten) |
| Bedingung `storm` | der Staubsturm läuft (`QuestRaidDirector.StormNow`, gesetzt vom `HarvestDirector`) | wie `in_wheat`, dazu `SEARCH` |
| Bedingung `ring_stands` | vom Weizen um den Dreschplatz steht noch mindestens ein Drittel | `BOSS` |
| `EXTRACT` mit `place` | zählt nur, wenn der Läufer am Ende an diesem Ausgang steht | alle Maps |

**Neu für das Depot** (nur dort erfüllbar, `QuestContentTests` prüft das). Beide Fragen beantworten die Züge über eine statische Funktion am `QuestRaidDirector`; ohne sie gilt „nein“:

| Baustein | Bedeutung | Gilt für |
| --- | --- | --- |
| Bedingung `on_train` | der Läufer steht auf einem Wagen, der gerade rollt (`QuestRaidDirector.OnTrainNow`) | `KILL`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten), `SEARCH` (beim Öffnen) |
| Bedingung `the_415` | der Läufer ist mit dem 4:15 hinausgefahren (`QuestRaidDirector.In415Now` am Ende des Raids) | `EXTRACT` |

**Neu für den Blackpine Forest** (nur dort erfüllbar, `QuestContentTests` prüft das). Beide Fragen beantwortet die Map über eine statische Funktion am `QuestRaidDirector`; ohne sie gilt „nein“:

| Baustein | Bedeutung | Gilt für |
| --- | --- | --- |
| Bedingung `on_sled` | der Läufer sitzt gerade auf dem fahrenden Schlitten (`QuestRaidDirector.OnSledNow`) | `KILL`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten) |
| Bedingung `last_gondola` | der Läufer ist mit der Seilbahn hinausgefahren (`QuestRaidDirector.InGondolaNow` am Ende des Raids) | `EXTRACT` |
| `PLACE` am Ort `f_market_tree` | löst sofort das Ereignis „The Lights Come On“ aus (`ForestDirector.Force`) | `PLACE` |

**Neu für Kestrel Quarry** (nur dort erfüllbar, `QuestContentTests` prüft das). Beide Fragen beantwortet die Map über eine statische Funktion am `QuestRaidDirector`; ohne sie gilt „nein“ und null Wege:

| Baustein | Bedeutung | Gilt für |
| --- | --- | --- |
| Bedingung `on_ropeway` | der Läufer fährt gerade in einem Kübel der Seilbahn (`QuestRaidDirector.OnRopewayNow`) | `KILL`, `BOSS`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten) |
| Bedingung `blasts:<n>` | mindestens n der vier Wege sind freigesprengt (`QuestRaidDirector.BlastsOpenedNow`), n von 1 bis 4 | `KILL`, `BOSS`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten), `EXTRACT` (am Ende des Raids) |
| `SEARCH` mit `places` | ein Container an irgendeinem der Orte zählt (alle Maps) | `SEARCH` |

**Neu für Old Tungelheim** (nur dort erfüllbar, `QuestContentTests` prüft das). Die Map antwortet über drei statische Funktionen am `QuestRaidDirector`; ohne sie gilt „nein“ und null Schläge:

| Baustein | Bedeutung | Gilt für |
| --- | --- | --- |
| Bedingung `on_roof` | der Läufer steht gerade auf einem Dach oder einer Dachbrücke (`QuestRaidDirector.OnRoofNow`) | `KILL`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten), `SEARCH` (beim Öffnen) |
| Bedingung `bells:<n>` | die Rathausuhr hat in diesem Raid mindestens n-mal geschlagen (`QuestRaidDirector.BellsHeardNow`), n von 1 bis 5 | `KILL`, `BOSS`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten), `EXTRACT` (am Ende des Raids) |
| Bedingung `bell_rings` | die Uhr schlägt gerade: 14 s ab jedem neuen Schlag (`OldTownPlan.BellSeconds`), abgeleitet aus `BellsHeardNow` | `KILL`, `BOSS`, `STREAK`, `RAIDS` (beim Kill), `VISIT` (beim Halten) |
| Bedingung `rode_tram` | der Läufer ist in diesem Raid mit der Last Tram gefahren (`QuestRaidDirector.RodeTramNow`; einmal „ja“ gilt für den ganzen Raid) | `EXTRACT` |

**Neu für Checkpoint Zero** (nur dort erfüllbar, `QuestContentTests` prüft das). Die Grenztechnik der Map setzt fünf statische Funktionen am `QuestRaidDirector`; ohne sie gilt „nein“:

| Baustein | Bedeutung | Gilt für |
| --- | --- | --- |
| Bedingung `visa` | ein Visum wurde in diesem Raid gestempelt (`VisaStampedNow`) | `EXTRACT`, `STREAK`, `RAIDS` (am Ende des Raids) |
| Bedingung `rode_belt` | der Läufer ist auf dem Kofferband durch die Mauer gefahren (`BeltRiddenNow`) | wie `visa` |
| Bedingung `alarm` | in diesem Raid hat der Alarm geläutet (`AlarmRaisedNow`) | wie `visa` |
| Bedingung `no_alarm` | es gab bis zum Ende keinen Alarm; ohne die Funktion gilt auch das als „nein“ | wie `visa` |
| Bedingung `crossed_line` | der Läufer ist über die weiße Linie gegangen (`ZeroLineCrossedNow`) | wie `visa` |
| Bedingung `wall_gun` | der Läufer sitzt beim Kill an einem Wandgeschütz (`WallGunKillNow`) | `KILL`, `STREAK`, `RAIDS` (beim Kill) |

Die ersten vier Funktionen fragt der Director in jedem Bild; einmal „ja“ gilt für den ganzen Raid.

Der Validator meldet eine Bedingung, auf die die Art nicht achtet.

### 4.3 Belohnungs-Bausteine

| Baustein | Code | Beschreibung |
| --- | --- | --- |
| Erfahrung | `XP` | Stufen S 50 / M 100 / L 225 / XL 500 / Boss 1000 |
| Münzen | `COINS` | nach Kapitelband (14.1) |
| Kristalle | `CRYSTALS` | nur Kapitel-Finale, Bosse, Enden; höchstens 110 aus allen Festquests zusammen |
| Item | `ITEM` | Katalog-Item |
| Früher Deal | `DEAL` | schaltet einen Barter-Deal aus Spec 9.2 vor seinem Rang frei |
| Bauplan | `BLUEPRINT` | `bp_…` aus dem Katalog; Rezept lernen verbraucht das Item |
| Schlüssel | `KEY` | Schlüssel mit Nutzungen laut Spec |
| Kosmetik | `COSMETIC` | Look beim Tailor, Camp-Dekoration |
| Titel | `TITLE` | Anzeige im Profil |
| Flag | `SET_FLAG` | Flag aus 2.5 |

Gestrichen: `UNLOCK_ZONE` (Maps öffnen nach Level, nicht durch Quests), `UNLOCK_HIDE` (Versteck-Module; das ersetzt die Werkbank in W3), `REP`.

### 4.4 Questitem-Regeln

- Kategorie `Quest`: kein Preis, nicht verkäuflich, nicht zerlegbar, nicht im sicheren Container, nach der Abgabe weg.
- Stirbt der Läufer mit einem Questitem, erscheint es wieder am Fundort (alle Questitems sind „geschützt“). Ausnahme: ausgegebene Items (`q_dispatch_crate`, `q_final_notice`) bekommt man neu beim Händler.
- Ein Questitem pro Exemplar gleichzeitig (Stapel nur bei `q_dog_tag` und `q_foreman_dispatch`).
- Zeitlimit ⏱: nur auf Raid-Minuten, nie auf Echtzeit-Stunden. Die Raids dauern 3 bis 8 Minuten, ein Limit darunter ist ein Aufpasser, kein Rätsel.
- Tragen: `q_icon_crate` (2x2, schwer) macht langsamer (−15 % Tempo), sonst nichts.
- Abgaben nehmen Items **aus dem Lager**. Damit man nicht beim Händler kauft und gleich zurückgibt, verlangen Abgaben keine Items, die der Händler gegen Münzen verkauft. Items, die er nur gegen Tausch herausgibt, sind erlaubt (Prüfung beim Schreiben jeder Quest, Regeln in 14.1).

### 4.5 Gesperrte und alternative Quests

- `exclusive_with` gibt es nur noch in Entscheidungen innerhalb einer Quest (Option A oder B). Keine Quest sperrt eine andere Questline.
- `fail_on`: nur für Zeitlimit (Raid-Minuten) und `STREAK`.
- `requires_flag`: nur für Dialogvarianten, nie für Zugang.
- `repeatable_after`: Wiederholbare Aufträge (Kapitel 11) werden täglich neu gewürfelt, mit dem Datum als Seed (wie das Tagesgesuch).

## 5. Item-Katalog

Die Wirtschaft hat Vorrang. Dieses Kapitel sagt nur, welches Katalog-Item welches alte Item ersetzt und welche Questitems neu sind.

### 5.1 Zuordnung alt auf Katalog

| Alter Plan | Katalog-ID | Anmerkung |
| --- | --- | --- |
| Zigaretten „Kaltstern“ | `cigarettes` | Lagerwährung, fast jeder Händler nimmt sie |
| Kaffeebohnen | `coffee_tin` | |
| Wodka „Moorgeist“ | `whiskey` (Old Whiskey) | |
| Brauer-Pils-Kiste | `q_dispatch_crate` | neutrale Lieferkiste statt Bier |
| Zucker, Salz, Streichhölzer, Kerzen | `sugar`, `salt`, `matchbox`, `candle` | |
| Panzerband, Schrauben, Waffenöl | `duct_tape`, `rusty_bolts`, `oil_can` | |
| Hopfen, Kupferbrennblase | entfällt | Brennerei gibt es nicht |
| Bernsteinkette, Münzsammlung, Ehering, Taschenuhr „Chronex“ | `pearl_necklace`, `gold_bar`, `gold_ring`, `old_watch` | |
| Abendmahlskelch, Ikone, Schellackplatte | `silver_cutlery`, `old_painting`, `vinyl_record` | |
| Bernsteinfigur „Falter“ | `jeweled_egg` | die große Wertsache der Scrap-Dealer-Linie |
| Verbandspäckchen, Erste-Hilfe-Tasche | `bandage`, `medkit` | |
| Wundklammer-Set, Chirurgie-Set, Blutkonserve | `trauma_kit`, `surgical_kit`, `saline` | |
| Antibiotikum „Aurelin“, Morphin | `antibiotics`, `painkillers` | |
| Wachmacher-Ampulle | `rush_soda`, `combat_stim` | |
| Atropin, Jodtabletten, Gegenmittel, Gasfilter | entfällt | Vergiftung und Strahlung gibt es nicht |
| Serum „Nachtschatten“ | `nightshade` (Nightshade Drops) | Nachtsicht, keine Vergiftung |
| Leiterplatte, Kondensatorbündel, Funkmodul, Glasfaserrolle | `circuit_board`, `battery_pack`, `transmitter`, `copper_wire` | |
| Militärakku, Wärmesensor, Rechenkern, Festplatte, Richtantenne | `car_battery`, `scope_thermal`, `prototype_chip`, `survey_drive`, `military_radio` | |
| Dosimeter-Platine, Handfunkgerät | `gas_analyzer`, `transmitter` | |
| Intel-Mappe, Dienstplan | `raider_ledger`, `raider_orders` | |
| Schlüssel `KEY-Zxx-xx` | `valeria_barn_key`, `valeria_chapel_key`, `suburbs_office_key`, `suburbs_pharmacy_key`, `industrial_locker_key`, `control_keycard`, `villa_safe_code`, `smelter_vault_card` | passen zu den Orten der Maps |
| Habicht-Repetierer | Blueprint: Longshot .50 (`bp_longshot`) | |
| Valks Sturmgewehr | `captain_burst` | Boss-Unikat des Block Captain |
| Los 77 panzerbrechend | `ammo_rifle_ap` | |
| Plattenträger „Hagel“, Ghillie „Moorgeist“ | `plate_carrier`, `ghillie_poncho` | |
| Markierungsspray, Funkmarker, Bolzenschneider, Dosimeter, Gasmaske | entfällt | `PLACE` und `VISIT` brauchen kein Werkzeug; `lockpick_set` übernimmt Schlösser |
| Händler-Abzeichen | Kosmetik und Titel | über den Tailor |

### 5.2 Neue Questitems (39)

Diese Items sind neu und stehen in `tools/economy/data2.js` (Kategorie `Quest`), im Katalog und in der Icon-Liste. Seltenheit gibt die Farbe des Rahmens an, hat aber keinen Wert.

| ID | Name | Größe | Seltenheit | Fundort | Quest |
| --- | --- | --- | --- | --- | --- |
| `q_supply_ledger` | Supply Ledger | 1x1 | Common | Valeria, Ruine (Keller) | `Q-WD-01-02` |
| `q_nurse_logbook` | Nurse's Logbook | 1x1 | Common | Valeria, Bauernhaus | `Q-QM-01-02` |
| `q_badge` | Old Police Badge | 1x1 | Common | Valeria, Wachposten | `Q-AD-01-01` |
| `q_dog_tag` | Guard Dog Tag | 1x1 (4 Stück) | Common | Suburbs: Ortseingang, Linden Allee, Stadtpark, Schulhof | `Q-AD-02-03` |
| `q_pocket_watch` | Signalman's Pocket Watch | 1x1 | Uncommon | Valeria, Ruine; in `Q-SD-08-04` ausgegeben | `Q-SD-01-02`, `Q-SD-08-04` |
| `q_smuggler_book` | Smuggler's Green Book | 1x1 | Uncommon | Valeria, Scheune (`valeria_barn_key`) | `Q-SD-02-02` |
| `q_icon_crate` | Chapel Icon Crate | 2x2 | Uncommon | Valeria, Kapelle (`valeria_chapel_key`) | `Q-SD-02-04` |
| `q_dispatch_crate` | Sealed Crate | 2x2 | Common | ausgegeben | `Q-WD-01-03`, `Q-SD-02-03` |
| `q_shipping_papers` | Shipping Papers | 1x1 | Uncommon | Suburbs, Supermarkt-Büro (`suburbs_office_key`) | `Q-WD-02-03` |
| `q_ammo_case` | Sealed Ammo Case | 2x2 | Uncommon | Suburbs, Supermarkt-Lager | `Q-WD-02-02` |
| `q_final_notice` | Final Notice | 1x1 | Common | ausgegeben | `Q-WD-03-03` |
| `q_captain_iou` | Captain's IOU | 1x1 | Rare | Suburbs, Sunset Heights, Villa-Safe (`villa_safe_code`) | `Q-WD-03-02` |
| `q_red_notebook` | Red Notebook | 1x1 | Epic | Suburbs, Sunset Heights, Villa | `Q-WD-04-02` |
| `q_patrol_plan` | Patrol Plan | 1x1 | Uncommon | Suburbs, Supermarkt-Büro (`suburbs_office_key`) | `Q-AD-02-02` |
| `q_cooler_box` | Cooler Box | 2x2 | Rare | Suburbs, Kühlschrank im Supermarkt; verdirbt 4 Minuten nach dem Aufheben | `Q-QM-02-04` |
| `q_medical_reserve` | Medical Reserve Case | 2x1 | Epic | Suburbs, Sunset Heights, Villa (`villa_safe_code`) | `Q-QM-03-03` |
| `q_foreman_dispatch` | Foreman's Dispatch | 1x1 (3 Stück) | Rare | je ein Fund auf Valeria, Suburbs, Industrial | `Q-MAIN-2-01`, `3-01`, `4-01` |
| `q_stolen_list` | Ledger of Stolen Goods | 1x1 | Epic | Industrial, Foreman-Büro (`smelter_vault_card`) | `Q-SD-04-02` |
| `q_harvest_log` | Harvest Log | 1x1 | Uncommon | Harvest Fields, rote Scheune | `Q-MAIN-7-02` |
| `q_whetstone` | Worn Whetstone | 1x1 | Rare | Harvest Fields, Kathedrale; in `Q-MAIN-7-05` ausgegeben | `Q-MAIN-7-03`, `Q-MAIN-7-05` |
| `q_combine_box` | Combine Control Box | 2x1 | Uncommon | Harvest Fields, Friedhof der Mähdrescher | `Q-SD-07-01` |
| `q_signal_log` | Signal Box Log | 1x1 | Uncommon | Depot, Stellwerk | `Q-MAIN-8-02` |
| `q_passenger_list` | Passenger List | 1x1 | Rare | Depot, Bahnsteig | `Q-MAIN-8-03` |
| `q_arrived_flap` | Split-Flap Plate | 2x1 | Rare | Depot, Ablaufberg-Turm; in `Q-MAIN-8-05` ausgegeben | `Q-MAIN-8-03`, `Q-MAIN-8-05` |
| `q_search_book` | Ranger's Search Book | 1x1 | Uncommon | Blackpine Forest, Försterhaus | `Q-MAIN-9-02` |
| `q_pilot_log` | Pilot's Log | 1x1 | Uncommon | Blackpine Forest, Flugzeug im Eis | `Q-MAIN-9-03` |
| `q_gondola_ticket` | Gondola Ticket No. 64 | 1x1 | Rare | Blackpine Forest, Seilbahnstation; in `Q-MAIN-9-06` ausgegeben | `Q-MAIN-9-05`, `Q-MAIN-9-06` |
| `q_blast_log` | Blast Log | 1x1 | Uncommon | Kestrel Quarry, Bohrfeld | `Q-MAIN-10-02` |
| `q_falcon_sketch` | Falcon Sketch | 1x1 | Rare | Kestrel Quarry, Kantine | `Q-MAIN-10-03` |
| `q_evac_order` | Clearance Order | 1x1 | Rare | Kestrel Quarry, Bergstation; in `Q-MAIN-10-06` ausgegeben | `Q-MAIN-10-05`, `Q-MAIN-10-06` |
| `q_clock_roll` | Clockmaker's Paper Roll | 1x1 | Uncommon | Old Tungelheim, Uhrmacher | `Q-MAIN-11-02` |
| `q_door_page` | Page from the Door List | 1x1 | Rare | Old Tungelheim, Bäckerei | `Q-MAIN-11-05` |
| `q_mayor_chain` | Mayor's Chain | 1x1 | Rare | Old Tungelheim, Bahnsteig im Tunnel; in `Q-MAIN-11-06` ausgegeben | `Q-MAIN-11-05`, `Q-MAIN-11-06` |
| `q_class_register` | Class Register | 1x1 | Uncommon | Checkpoint Zero, Schulbus | `Q-MAIN-12-02` |
| `q_name_book` | Albin's Name Book | 1x1 | Rare | Checkpoint Zero, Zollhalle | `Q-MAIN-12-03` |
| `q_morning_tape` | Morning Tape | 1x1 | Rare | Checkpoint Zero, Funkraum in der Mauer; in `Q-MAIN-12-06` ausgegeben | `Q-MAIN-12-04`, `Q-MAIN-12-06` |
| `q_shift_book` | Shift Book | 1x1 | Uncommon | Hollow Mine, Lampenraum | `Q-MAIN-14-01` |
| `q_miner_tags` | Bundle of Miner's Tags | 1x1, 4 je Stapel | Rare | Hollow Mine, See, Kapelle, Knochengalerie, Pochwerk; in `Q-MAIN-14-04` ausgegeben | `Q-MAIN-14-02`, `Q-MAIN-14-04` |
| `q_tag_one` | Tag Number One | 1x1 | Rare | wird nur ausgegeben | `Q-MAIN-14-04` |

Die Gemini-Motive stehen in `tools/economy/motifs.js`, die Liste in `Icon Dump/Anforderungen/ICON-LISTE-WIRTSCHAFT.md` (Paket P5).

### 5.3 Blaupausen und Schlüssel als Belohnung

Die Blaupausen und alle Schlüssel des Katalogs sind in den Quests verteilt, damit die Systeme W10 und W11 ein Ziel haben. Blaupausen gibt es im Spiel noch nicht als Item: Sie werden vorgemerkt (`owed`) und nachgereicht. Die Langzeit-Kapitel zahlen deshalb mit fertiger Ausrüstung.

| Katalog-Item | Seltenheit | Belohnung in |
| --- | --- | --- |
| `bp_molotov` | Uncommon | `Q-QM-01-04` |
| `bp_tripwire` | Rare | `Q-QM-02-05` |
| `bp_crossbow` | Uncommon | `Q-WD-01-04` (dazu die fertige Scrap Crossbow) |
| `bp_suppressor` | Rare | `Q-WD-03-02` |
| `bp_drum_mag` | Epic | `Q-WD-04-04` |
| `bp_longshot` | Legendary | `Q-WD-05-02` |
| `bp_ghillie` | Rare | frei: `Q-AD-02-04` gibt jetzt den fertigen Ghillie Poncho |
| `bp_assault_rig` | Epic | `Q-AD-03-04` |
| `bp_mule_frame` | Legendary | `Q-AD-04-04` |
| `valeria_chapel_key` | Uncommon | `Q-QM-01-02` |
| `suburbs_pharmacy_key` | Rare | `Q-QM-02-02` |
| `valeria_barn_key` | Common | `Q-SD-02-01` |
| `control_keycard` | Rare | `Q-SD-03-02` |
| `stash_map_valeria`, `stash_map_suburbs`, `stash_map_industrial` | Uncommon, Rare, Epic | `Q-SD-02-01`, `Q-SD-03-01`, `Q-WD-04-02` |
| `lockpick_set` | Uncommon | `Q-WD-02-04` |
| `suburbs_office_key`, `villa_safe_code` | Uncommon, Epic | Fund im Raid (Loot), nicht als Belohnung |
| `industrial_locker_key`, `control_keycard`, `smelter_vault_card` | Uncommon, Rare, Legendary | als Schlüsselkette im Raid gefunden, gebraucht in `Q-MAIN-4-02` und `Q-SD-04-02` |

## 6. Questline Quartermaster (`QM`) – „Neun Betten“

18 Quests in 4 Kapiteln. Roter Faden: Der Quartermaster sucht die Namen der neun Patienten, die er in der Turnhalle zurückließ, und muss sich dem stellen, was er dem Block Captain dafür gab. Die Rang-Quests aus `TraderContentBuilder.cs` (Extract, Container und Leichen durchsuchen, Gegner, Granaten, Beute-Wert) bleiben das Tor zum nächsten Rang.

Reihenfolge der Spalten: ID · Name · Art · Ziele · Belohnung. Abkürzungen: XP S/M/L/XL/Boss siehe 4.3.

### 6.1 Kapitel 1 – „Erstversorgung“ (Rang 1, Open Shelves, Valeria)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-QM-01-01` | Erste Hilfe | `HANDIN` | 3× `medical_tape`, 2× `antiseptic` (Abgabewert 55) | 40 Coins · 1× `medkit` · XP S |
| `Q-QM-01-02` | Das Dienstbuch | `FETCH` | `q_nurse_logbook` im Bauernhaus von Valeria bergen | 50 Coins · `valeria_chapel_key` · XP M |
| `Q-QM-01-03` | Nachtwache | `KILL` | 8 Gegner in `valeria`, Bedingung `night` | 60 Coins · 2× `healing_salve` · XP M |
| `Q-QM-01-04` | Das Kapellen-Depot | `MULTI` | Voraussetzung `Q-QM-01-02`. Mit dem Kapellenschlüssel 3 Container in der Kapelle durchsuchen, extrahieren | 80 Coins · 3 Kristalle · `bp_molotov` · XP L |

> **OFFER `Q-QM-01-02` – Quartermaster:** „In der Nacht, als alles brach, habe ich meine Schicht stehen lassen. Mein Dienstbuch auch. Darin stehen die Namen. Alle Namen. Ich will sie nicht vergessen. Ich habe es auf der Flucht im Bauernhaus liegen lassen.“\
> **TURNIN `Q-QM-01-02` – Quartermaster:** *(schlägt die letzte Seite auf, Finger auf einer Liste mit neun Namen)* „Neun Betten in der Turnhalle. Ich hatte nur zwei Hände. Danke. Geh bitte, ich brauche einen Moment. Hier, der Schlüssel zur Kapelle. Dort liegt mein erstes Depot.“\
> **OFFER `Q-QM-01-04` – Quartermaster:** „Verbandszeug, Spritzen, ein paar Ampullen. Die Raider haben die Tür aufgebrochen, aber nicht alles gefunden. Sieh nach. Und sei leise.“

### 6.2 Kapitel 2 – „Visite“ (Rang 2, Paying Dues, Valeria und Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-QM-02-01` | Verwundete der Wache | `HANDIN` | 2× `surgical_kit`, 2× `saline` (188) | 160 Coins · XP M |
| `Q-QM-02-02` | Kaltes Gold | `SEARCH` + `HANDIN` | 8 Leichen durchsuchen, 4× `silver_locket` abgeben (160) | 150 Coins · `suburbs_pharmacy_key` · XP M |
| `Q-QM-02-03` | Die Apotheke | `MULTI` | Voraussetzung `Q-QM-02-02`. Mit dem Apothekenschlüssel 3 Apothekenregale in `suburbs` durchsuchen, extrahieren | 180 Coins · XP L |
| `Q-QM-02-04` | Kühlkette ⏱ | `FETCH` | `q_cooler_box` aus dem Kühlschrank im Supermarkt bergen und innerhalb von 4 Minuten nach dem Aufheben extrahieren | 220 Coins · XP L |
| `Q-QM-02-05` | Kreidezeichen | `VISIT` | Turnhalle, Kirche und Zaun von Sunset Heights: je ein Kreidezeichen finden, Raid ohne Tod | 200 Coins · 3 Kristalle · `bp_tripwire` · XP L |

> **OFFER `Q-QM-02-01` – Quartermaster:** „Der Armor Dealer hat letzte Nacht sechs Leute verloren und acht Verletzte. Er ist ein Sturkopf, aber seine Leute verbluten mir sonst im Vorraum. Bring Material, und er hört von dir.“\
> **TURNIN `Q-QM-02-01` – Quartermaster:** „Er lässt ausrichten, du sollst vorbeikommen. Er sagt nicht danke. Das ist bei ihm das Gleiche.“\
> **OFFER `Q-QM-02-02` – Quartermaster:** „Auf den Toten liegen Anhänger, die sie nicht mehr brauchen. Die Apotheke gibt ihr Hinterzimmer nur gegen Silber frei. Ich weiß, wie das klingt. Lebende gehen vor.“\
> **DECLINE – Spieler:** „Das mach ich nicht.“ → **Quartermaster:** „Respektiere ich. Dann bleibt das Regal leer. Komm wieder, wenn du deine Meinung änderst.“\
> **OFFER `Q-QM-02-05` – Quartermaster:** „Läufer erzählen von Kreidezeichen: ein Kreis mit einem Kreuz darin. So haben wir in der Turnhalle die Kisten markiert. Jemand benutzt mein Zeichen. Finde es.“\
> **TURNIN `Q-QM-02-05` – Quartermaster:** „Drei Zeichen, alle nach Norden gerichtet. Zum Villenviertel. Das kann kein Zufall sein.“

### 6.3 Kapitel 3 – „Diagnose“ (Rang 3, Dead Men's Pockets, Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-QM-03-01` | Fieberkurve | `HANDIN` | 3× `battery_pack`, 2× `circuit_board`, 1× `car_battery` (244) | 260 Coins · XP L |
| `Q-QM-03-02` | Ruhige Hand | `KILL` | 8 Gegner in `suburbs`, Bedingungen `night` und `silent` | 280 Coins · XP L |
| `Q-QM-03-03` | Der Medizinkoffer | `FETCH` | `q_medical_reserve` in der Villa von Sunset Heights (Safe, `villa_safe_code`) bergen, extrahieren | 250 Coins · 3× `trauma_kit` · 1× `adrenaline` · XP XL |
| `Q-QM-03-04` | Geständnis | `CHOICE` | Voraussetzung `Q-QM-03-03`, Dialog siehe unten | A 3 Kristalle · B 200 Coins · C keine |
| `Q-QM-03-05` | Probelauf | `MULTI` | im Raid 10× heilen, 3 Raids extrahieren | 250 Coins · 1× `trauma_kit` · XP L |

> **OFFER `Q-QM-03-01` – Quartermaster:** „Ich will ein Messgerät bauen, das mir sagt, wie es dem Camp geht, bevor es krank wird. Teile habe ich keine. Du schon.“\
> **TURNIN `Q-QM-03-03` – Quartermaster:** *(dreht den Koffer um, auf dem Deckel ein Kreis mit einem Kreuz)* „Das Zeichen. Es ist meine Handschrift. Ich habe diese Kisten selbst beschriftet. Setz dich bitte.“\
> **`Q-QM-03-04` – Quartermaster:** „Der Block Captain kam in den ersten Tagen zur Turnhalle und wollte die Medikamente. Ich habe ihm die Hälfte gegeben, damit er meine Patienten in Ruhe ließ. Die neun sind trotzdem gestorben. Ich zähle es jeden Abend.“\
> **Option A – Verzeihen:** „Du hast versucht, sie zu retten.“ → „Das sage ich mir jeden Abend. Es hilft nicht. Aber dass du es sagst, hilft ein bisschen.“ (Flag `FLAG_QM_VERGEBEN`)\
> **Option B – Armor Dealer informieren:** „Der Armor Dealer muss das wissen.“ → „Ja. Wahrscheinlich. Ich werde nicht weglaufen.“ (Flag `FLAG_QM_ARMOR_INFORMIERT`, der Armor Dealer zahlt 200 Coins für die Auskunft)\
> **Option C – Schweigen:** *(geht)* → „Verstehe.“ (Flag `FLAG_QM_SCHWEIGEN`)

### 6.4 Kapitel 4 – „Neun Betten“ (Rang 4, Warehouse Rights, Suburbs und Industrial)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-QM-04-01` | Nachtschicht | `BOSS` | Block Captain bei Nacht besiegen. Der Kampf zählt auch für `Q-WD-04-03` und `Q-AD-04-01`, wenn sie offen sind | 500 Coins · 5 Kristalle · Titel „Nachtschicht“ · XP Boss |
| `Q-QM-04-02` | Großbestellung | `HANDIN` | 1× `defibrillator`, 2× `surgical_kit`, 3× `saline`, 2× `antibiotics` (517) | 600 Coins · XP XL |
| `Q-QM-04-03` | Hausrecht | `STREAK` | 3 Raids in Folge in `suburbs` oder `industrial` ohne Tod | 400 Coins · XP XL |
| `Q-QM-04-04` | Neun Betten | `HANDIN` | je 1× `bandage`, `painkillers`, `healing_salve`, `medkit`, `adrenaline`, `antiseptic`, `saline`, `syringe`, `antibiotics` (184, Ausnahme von 4.4: Finale) | 250 Coins · 10 Kristalle · Titel „Sanitäter“ · Kosmetik „Medic Armband“ · XP Boss |

> **OFFER `Q-QM-04-04` – Quartermaster:** „Ich will Betten beziehen. Neun, wie damals, jedes mit dem, was ein Kranker braucht. Nicht für die Toten. Damit es wieder einen Ort gibt, an dem jemand gesund werden darf.“\
> **TURNIN `Q-QM-04-04` – Quartermaster (nach Option A):** „Du hast mir einmal verziehen, als ich es nicht verdient hatte. Heute verdiene ich es vielleicht. Danke, Läufer.“\
> **TURNIN `Q-QM-04-04` – Quartermaster (nach Option B oder C):** „Es steht. Das ist alles, was zählt. Was zwischen uns war, zählt weniger.“

Geheimquest dazu: `Q-SEC-01` (Abschnitt 12.2).

### 6.5 Kapitel 5 – „Hausbesuche“ (Rang 3, ab Level 7, Suburbs und Industrial)

Im Camp geht ein Fieber um. Die Spur führt vom Essen über das Wasser am Drain Outlet zu den Fässern der Industrial Zone, die jahrelang in den Fluss geleert wurden.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-05-01` | First Fever | 7 | 2× Pill Bottle abgeben; 1× Steel Thermos abgeben; 1× Alarm Clock abgeben; 1× Stethoscope abgeben | 130 Coins, XP M, 2× Healing Salve | – |
| `Q-QM-05-02` | Eat Something | 8 | 2× Canned Beans benutzen; 2× Dried Jerky benutzen; 2× extrahieren (Suburbs) | 200 Coins, XP L, 3× Field Ration, 2× Rush Soda | `Q-QM-05-01` |
| `Q-QM-05-03` | Bad Water | 9 | `s_drain` 20 s halten; 3 Medical Boxes durchsuchen (Suburbs) | 230 Coins, XP L, 2× Antibiotics | `Q-QM-05-02` |
| `Q-QM-05-04` | Yellow Barrels | 13 | 3 Hazmat Drums durchsuchen mit Gas Mask am Körper (Industrial) | 500 Coins, XP XL, Medic Vest | `Q-QM-05-03` |
| `Q-QM-05-05` | The Cure | 15 | 1× Lab Microscope abgeben; 3× Pill Bottle abgeben; 1× Stethoscope abgeben | 320 Coins, XP XL, 2× Trauma Kit, Titel „Fever Breaker“ | `Q-QM-05-04` |

### 6.6 Kapitel 6 – „Nachtrunde“ (Rang 4, Level 16 bis 28)

Sie schreibt auf, was Stims mit Läufern machen, zeigt dem Tal wieder ein rotes Kreuz und schließt am Ende ihr altes Logbuch: neun Raids, neunmal heimgekommen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-06-01` | Side Effects | 16 | 2× Combat Stim benutzen; 6 Gegner unter Combat Stim (Suburbs/Industrial) | 600 Coins, XP XL, 3× Combat Stim | – |
| `Q-QM-06-02` | Soft Steps | 18 | 2× Shadow Stim benutzen; 10 Gegner nachts, mit Silent Soles am Körper (Industrial) | 900 Coins, XP XL, 2× Shadow Stim | `Q-QM-06-01` |
| `Q-QM-06-03` | White Vest | 20 | 3 Raids in Folge mit 3+ Kills mit Medic Vest am Körper (Suburbs/Industrial) | 1100 Coins, XP XL, Iron Stim, 2× Trauma Kit | `Q-QM-06-02` |
| `Q-QM-06-04` | A Real Ward | 23 | 1× Portable Defibrillator abgeben; 1× Lab Microscope abgeben; 1× Gas Analyzer abgeben; 2× Stethoscope abgeben | 750 Coins, XP Boss, 2× Iron Stim | `Q-QM-06-03` |
| `Q-QM-06-05` | Nobody Left Behind | 28 | 9 Raids mit 6+ Kills (Suburbs/Industrial); 5× Trauma Kit benutzen | 4000 Coins, XP Boss + 4000, 3× Iron Stim, 3× Shadow Stim, Titel „Chief Medic“ | `Q-QM-06-04` |

### 6.7 Kapitel 7 – „Brot und Staub“ (Rang 3 bis 4, Level 7 bis 14, Harvest Fields)

Mehl fürs Camp, ein Huhn, das bleibt, und Läufer, die braun husten: Im Staub ist Asche. Zuletzt stellt sie elf Kerzen in den Kornkreis, für Lindners Leute (10.8). Wer neun Betten gezählt hat, zählt auch elf Kerzen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-07-01` | Daily Bread | 7 | `h_farmhouse` 10 s halten; 6 Container durchsuchen | 170 Coins, XP L, 2× Healing Salve | – |
| `Q-QM-07-02` | Dust Lung | 9 | `h_windmill` 10 s im Staubsturm halten; 2× Fabric Roll abgeben; 2× Rubber Hose abgeben | 240 Coins, XP L, 2× Antibiotics | `Q-QM-07-01` |
| `Q-QM-07-03` | Eleven Candles | 14 | 11× Candle auf `h_crop_circle` ablegen | 450 Coins, XP XL, 2× Trauma Kit | `Q-QM-07-02`, `Q-MAIN-7-04` |

### 6.8 Kapitel 8 – „Nachtzug“ (Rang 3 bis 4, Level 12 bis 20, Depot)

Der Arztkoffer im Nordstern, ein Schlafwagen, der ohne Lok schaukelt, und eine warme Schaufel im Kohlenhof. Sie notiert nur, was man messen kann. Ihre 31 Patienten sollten in den 4:15 und durften nicht: Der Zug war voll. Sie liefen, fluchten und lebten. Zuletzt will sie zählen, wie jemand aussteigt.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-08-01` | First Class | 12 | `d_dining_car` 10 s halten; 4 Container im Nordstern (`d_nordstern`) durchsuchen | 300 Coins, XP L, 2× Antibiotics | – |
| `Q-QM-08-02` | Night Sleeper | 14 | `d_sleeper` nachts 30 s halten | 420 Coins, XP XL, 2× Focus Stim | `Q-QM-08-01` |
| `Q-QM-08-03` | Hot Water | 16 | `d_coal_yard` 15 s halten; `d_water_tower` 10 s halten; 3× Healing Salve benutzen | 500 Coins, XP XL, 2× Trauma Kit | `Q-QM-08-02` |
| `Q-QM-08-04` | Headcount | 20 | 3× mit dem 4:15 extrahieren | 1000 Coins, XP XL, 2× Iron Stim | `Q-QM-08-03`, `Q-MAIN-8-04` |

### 6.9 Kapitel 9 – „Zehn Zehen“ (Rang 3 bis 4, Level 18 bis 24, Blackpine Forest)

Frost, Bisse, eine Leuchtkugel. In der Wolfshöhle liegt ein Halsband: „Blackpine Rescue, dog number three.“ Die Wölfe stammen von Krays Suchhunden ab. Menschen im Schnee zu finden hat man der Großmutter beigebracht, was danach kommt, hat den Jungen niemand gezeigt. Mit Kray hatte sie eine Abmachung: Eine Leuchtkugel über der Nordecke heißt „gefunden, lebt, Bett herrichten“.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-09-01` | Ten Toes | 18 | `f_camp` 20 s halten (am Feuer); 2× Field Ration benutzen | 480 Coins, XP L, 2× Trauma Kit | – |
| `Q-QM-09-02` | Clear Eyes | 20 | `f_wolf_den` 20 s halten | 800 Coins, XP XL, 2× Antibiotics | `Q-QM-09-01` |
| `Q-QM-09-03` | Found | 24 | 2× über die Ranger Flare extrahieren | 1400 Coins, XP XL, 2× Iron Stim | `Q-QM-09-02`, `Q-MAIN-9-05` |

### 6.10 Kapitel 12 – „Kalk und Ohren“ (Rang 3 bis 4, Level 14 bis 22, Kestrel Quarry)

Die Kapitel 10 und 11 gehören den Runden (10.11). Sie prüft, ob der türkise See giftig ist (nein, nur Kalk und Licht), und macht im Steinbruch einen Hörtest. Einmal saß ein Mann von dort bei ihr, Blut am Kragen, und fragte, warum sie flüstert. Sie flüsterte nicht. Dass sie ihm damals sagte, da sei nichts zu machen, war nur halb wahr: Knochen hören noch. Zuletzt legt der Läufer ein Stethoskop an den Fuß der Falkenstatue, in deren Flügel Junge sitzen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-12-01` | Bathing Season | 14 | `k_jetty` bei Tag 30 s halten; 2× Healing Salve benutzen | 420 Coins, XP L, 2× Trauma Kit | – |
| `Q-QM-12-02` | Say That Again | 15 | `k_drill` 20 s halten, wenn zwei Wege freigesprengt sind | 500 Coins, XP XL, 2× Focus Stim | `Q-QM-12-01` |
| `Q-QM-12-03` | Six Tins of Beans | 17 | 6× Canned Beans in `k_canteen` ablegen, 5 s; `k_canteen` 20 s halten | 560 Coins, XP XL, Shadow Stim | `Q-QM-12-02` |
| `Q-QM-12-04` | Second Opinion | 22 | 1× Stethoscope an `k_statue` ablegen, 5 s; 8 Raider | 1000 Coins, XP XL, 2× Iron Stim | `Q-QM-12-03`, `Q-MAIN-10-04` |

### 6.11 Kapitel 13 – „Kleine Stiche“ (Rang 3 bis 4, Level 17 bis 24, Old Tungelheim)

Woher sie kann, was sie kann: Die Salve ist von der Apothekerin Agnes Lenz, die ihre Kräuter auf dem Dach zog. Das Nähen lernte sie bei der Puppendoktorin Adele Finck: „Kleine Stiche. Niemand soll sehen, dass es wehgetan hat.“ Dort liegen die Puppen noch, jede mit einem Zettel am Handgelenk. Dann verschreibt sie vierzehn Sekunden Schreien, wenn die Uhr schlägt. Zuletzt macht sie einen Hausbesuch bei einem, der seine Tür nicht verlassen kann.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-13-01` | Sage and Marigold | 17 | `t_garden` bei Tag 20 s halten; 8 Container durchsuchen | 520 Coins, XP L, 5× Healing Salve | – |
| `Q-QM-13-02` | The Doll Doctor | 18 | 3× Sewing Kit in `t_dolls` ablegen, 5 s; `t_dolls` 20 s halten | 600 Coins, XP XL, 2× Focus Stim | `Q-QM-13-01` |
| `Q-QM-13-03` | Fourteen Seconds | 20 | `t_fountain` 10 s halten, während die Uhr schlägt | 640 Coins, XP XL, Shadow Stim | `Q-QM-13-02` |
| `Q-QM-13-04` | Standing Job | 24 | 3× Medical Tape in `t_hall` ablegen, 5 s; 8 Raider | 1050 Coins, XP XL, 2× Iron Stim | `Q-QM-13-03`, `Q-MAIN-11-04` |

### 6.12 Kapitel 14 – „Wartezimmer“ (Rang 4, Level 22 bis 26, Checkpoint Zero)

Sie sieht die Schlange mit den Augen einer Ärztin: Latrinen unten, Wasser oben, die Ältesten am Ofen, kein Ausbruch in einem ganzen Jahr. Niemand hat das angeordnet. Der Bäcker Toni Krume führte in seinem Laster eine Strichliste, „bezahlt“ und „später“, und zählte „später“ nie nach. Ida Kreiders Lied zum Händewaschen dauert zwanzig Sekunden, und ein Kind im Camp summt es noch. Der Kofferscanner wird ihr Röntgengerät. Am Ende stehen im Gästehaus der Deckers neun gemachte Betten, so viele wie bei ihr.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-14-01` | The Waiting Room | 22 | `c_kitchen` 15 s halten; 8 Container durchsuchen | 780 Coins, XP L, 2× Trauma Kit | `Q-MAIN-4-03` |
| `Q-QM-14-02` | No School Today | 23 | 4× Soap in `c_school` ablegen, 5 s; `c_school` 20 s halten | 880 Coins, XP XL, 2× Focus Stim | `Q-QM-14-01` |
| `Q-QM-14-03` | Breathe In | 24 | Nach einer Fahrt auf dem Kofferband extrahieren | 950 Coins, XP XL, Shadow Stim | `Q-QM-14-02` |
| `Q-QM-14-04` | Fresh Sheets | 26 | 2× Antibiotics in `c_guest` ablegen, 5 s; `c_guest` 15 s halten; 8 Raider | 1500 Coins, XP XL, 2× Iron Stim | `Q-QM-14-03`, `Q-MAIN-12-05` |

### 6.13 Kapitel 16 – „Vitamin C“ (Rang 3 bis 4, Level 15 bis 23, Rust Harbor)

Kapitel 15 gehört den kleinen Geschichten (10.15). Das ganze Camp hat Zahnfleisch wie Piraten, aber die Hafenleute kamen mit allen Zähnen durch den Winter: Das Schiff, das sie verfluchten, hat sie ernährt. Sie prüft Singen als Medizin, gibt dem letzten Pinguin Salz (Pinguine an Süßwasser brauchen das wirklich) und lässt den Läufer unter dem Walskelett stehen und dann still im Boot sitzen. Das Kalb schwamm damals elf Tage vor dem Hafen auf und ab. Sie kennt das, wegen der neun in der Turnhalle. Am Ende hängt am Zeltpfosten ein Gießplan für den Dschungel mit sieben Namen, und der siebte Tag gehört dem Koch.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-16-01` | Vitamin C | 15 | `b_fruit` 15 s halten; 8 Container durchsuchen | 480 Coins, XP L, 5× Healing Salve | – |
| `Q-QM-16-02` | Sing It Out | 17 | 2× Rush Soda benutzen; `b_karaoke` 30 s halten nachts | 580 Coins, XP XL, 2× Focus Stim | `Q-QM-16-01` |
| `Q-QM-16-03` | The Last Penguin | 18 | 3× Salt in `b_aquarium` ablegen, 5 s; `b_aquarium` 20 s halten | 620 Coins, XP XL, Shadow Stim | `Q-QM-16-02` |
| `Q-QM-16-04` | Under the Boats | 21 | `b_aquarium` 10 s halten; `b_basin` 20 s halten im Boot | 700 Coins, XP XL, 2× Adrenaline | `Q-QM-16-03` |
| `Q-QM-16-05` | Who Waters Them Now? | 23 | 6× Water Bottle in `b_treehouse` ablegen, 5 s; `b_treehouse` 20 s halten | 600 Coins, XP XL, 2× Iron Stim | `Q-QM-16-04`, `Q-MAIN-13-07` |

## 7. Questline Weapon Dealer (`WD`) – „Das Fass ist nie leer“

20 Quests in 5 Kapiteln (der Weapon Dealer hat 5 Ränge). Roter Faden: Der Läufer findet heraus, dass der Weapon Dealer den Block Captain bewaffnet hat, und hilft ihm, das wiedergutzumachen oder es zu vertuschen. Die Kapitel-Namen: Frisch angezapft, Gärzeit, Trübes Fass, Letzte Runde, Legenden.

### 7.1 Kapitel 1 – „Frisch angezapft“ (Rang 1, Open for Business, Valeria)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-WD-01-01` | Erster Ausschank | `MULTI` | 5 Gegner in `valeria` besiegen, 2× `cigarettes` abgeben (18) | 40 Coins · 40× `ammo_pistol` · XP S |
| `Q-WD-01-02` | Das Lagerbuch | `FETCH` | `q_supply_ledger` im Keller der Ruine von Valeria bergen | 50 Coins · XP M |
| `Q-WD-01-03` | Alte Freundin | `HANDIN` (an den Scrap Dealer) | `q_dispatch_crate` (ausgegeben) dem Scrap Dealer bringen | 30 Coins · 4× `rusty_bolts` · XP S |
| `Q-WD-01-04` | Leergut | `HANDIN` | 3× `oil_can`, 2× `duct_tape`, 1× `rusty_bolts` (36) | 25 Coins · `bp_crossbow` · 3 Kristalle · XP M |

Hinweis zu `Q-WD-01-03`: Die Quest setzt den gebauten Scrap Dealer voraus. Ohne ihn legt Mara die Kiste im Camp ab und die Quest wird übersprungen (Belohnung bleibt).

> **OFFER `Q-WD-01-01` – Weapon Dealer:** „Neu hier, was? Riechst noch nach Straße. Pass auf: Unten haben sich fünf Halunken eingenistet und klauen meinen Lieferanten die Kippen. Mach sie kalt und bring mir zwei Schachteln. Dann reden wir übers Geld.“\
> **TURNIN `Q-WD-01-01` – Weapon Dealer:** „Ha! Und kein Loch im Hemd. Hier, ein paar Patronen. Behandle sie wie ein gutes Bier: kalt lagern, nicht schütteln.“\
> **OFFER `Q-WD-01-02` – Weapon Dealer:** „Mein Lagerbuch liegt in der Ruine, im Keller. Da steht drin, wo meine Vorräte liegen. Ich traue mich seit Wochen nicht hin.“\
> **OFFER `Q-WD-01-03` – Weapon Dealer:** „Am Camp wohnt eine alte Dame, die alles nimmt. Bring ihr die Kiste. Wenn sie fragt, ob du von mir kommst: ja. Wenn sie fragt, ob ich ihr noch Geld schulde: weiß nicht.“\
> **TURNIN `Q-WD-01-03` – Weapon Dealer:** „Hat sie geflucht? Gut. Wenn sie flucht, mag sie dich. Sie wird dir Geschäfte anbieten. Zähl danach deine Finger.“

### 7.2 Kapitel 2 – „Gärzeit“ (Rang 2, Proof of Steel, Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-WD-02-01` | Probeschießen | `KILL` | 15 Gegner mit der Sawed-Off (`weapon=sawed_off`) | 120 Coins · 20× `ammo_shell` · XP M |
| `Q-WD-02-02` | Los 77 | `FETCH` | `q_ammo_case` im Lager des Supermarkts (Suburbs) bergen | 150 Coins · früher Deal „20× Rifle Ammo AP“ (Spec 9.2, Stufe 3) · XP L |
| `Q-WD-02-03` | Kundschafter | `MULTI` | Die Raider-Lager am Ortseingang, in der Allee West und am Schulhof besuchen; dazu `q_shipping_papers` im Supermarkt-Büro (`suburbs_office_key`) bergen | 130 Coins · XP L |
| `Q-WD-02-04` | Familiensilber | `HANDIN` | 1× `silver_cutlery`, 2× `brass_lighter` (48) | 45 Coins · `lockpick_set` · XP M |

> **OFFER `Q-WD-02-02` – Weapon Dealer:** „Los 77. Die beste Charge, die ich je hatte. Panzerbrechend, in einer Kiste im Supermarkt. Wenn du sie bringst, verkaufe ich dir davon, bevor es meine Regeln erlauben.“\
> **TURNIN `Q-WD-02-03` – Weapon Dealer:** *(liest, wird still)* „Gewehre. Seriennummern ab 4400 aufwärts … Kenn ich. Nichts. Gute Arbeit. Geh jetzt.“ *(Erster Hinweis auf sein Geheimnis; die Nummern kommen in `Q-WD-03-01` wieder.)*\
> **TURNIN `Q-WD-02-04` – Weapon Dealer:** *(lange Pause)* „Das Besteck hat meinem Großvater gehört, siehst du die Delle? … Danke. Ich zeig dir, wie man Munition richtig lagert. Wird Zeit, dass es jemand weiß, der jung genug ist.“

### 7.3 Kapitel 3 – „Trübes Fass“ (Rang 3, Raider Bounty, Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-WD-03-01` | Gerüchteküche | `HANDIN` | 3× `raider_orders`, 1× `raider_ledger` (225) | 250 Coins · XP L |
| `Q-WD-03-02` | Der Schuldschein | `FETCH` | `q_captain_iou` im Villa-Safe von Sunset Heights bergen (`villa_safe_code`) | 220 Coins · `bp_suppressor` · XP XL |
| `Q-WD-03-03` | Mahnung | `MULTI` | `q_final_notice` (ausgegeben) auf den Schreibtisch des Captains in der Villa legen (`PLACE`), 3 Raider mit Kopfschuss besiegen (`headshot`) | 260 Coins · XP XL |
| `Q-WD-03-04` | Rückruf | `SEARCH` | 4 Weapon Cases in `suburbs` durchsuchen (Seriennummern ab 4400) | 200 Coins · 20× `ammo_rifle_ap` · XP L |
| `Q-WD-03-05` | Beichte | `CHOICE` | Voraussetzung `Q-WD-03-04`, Dialog siehe unten | A 2 Kristalle · B `scope_4x` |

> **OFFER `Q-WD-03-01` – Weapon Dealer:** „Gerüchte sagen, die Gewehre der Raider kämen aus einem alten Lager. Ich will wissen, wer das erzählt. Bring mir alles, was sie aufschreiben.“\
> **TURNIN `Q-WD-03-01` – Weapon Dealer:** *(Seriennummer 4400 springt ihm ins Auge)* „Da ist es. Okay. Setz dich. Ich muss dir was erzählen … nein. Noch nicht. Erst brauch ich einen Schuldschein zurück.“\
> **OFFER `Q-WD-03-02` – Weapon Dealer:** „Vor dem Zusammenbruch hat der Captain mir achthundert Gewehre abgekauft. Bezahlt hat er mit einem Schuldschein. Den will ich wiederhaben, nicht wegen des Geldes. Wegen meiner Unterschrift darauf.“\
> **ACCEPT – Spieler (Option):** „Du hast die Raider bewaffnet?“ → **Weapon Dealer:** „Ich hab Kunden bewaffnet. Dass die Kunden Raider werden, stand nicht auf der Rechnung.“\
> **TURNIN `Q-WD-03-02` – Weapon Dealer:** *(verbrennt den Schein im Ofen)* „So. Jetzt kann mich keiner mehr damit erpressen. Außer dir. Wirst du?“\
> **`Q-WD-03-05` – Weapon Dealer:** „Der Armor Dealer wird fragen, woher die Raider ihre Waffen haben. Er ist kein Dummkopf. Ich bitte dich nicht zu lügen. Ich bitte dich nur, nicht freiwillig zu reden.“\
> **Option A – Wahrheit sagen:** „Er hat ein Recht, es zu wissen.“ → „Ja. Hat er. Dann geh. Und sag ihm, er kann mich besuchen. Ich hab noch Munition.“ (Flag `FLAG_WD_BEICHTE`, der Armor Dealer schaltet seinen Deal „Riot Helmet“ sofort frei)\
> **Option B – Schweigen:** „Von mir erfährt er nichts.“ → „Du bist ein schlechter Mensch, Jungspund. Gut, dass du auf meiner Seite bist.“ (Flag `FLAG_WD_GEHEIM`)

### 7.4 Kapitel 4 – „Letzte Runde“ (Rang 4, The Collector, Suburbs und Industrial)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-WD-04-01` | Der lange Atem | `KILL` | 20 Raider mit einem Gewehr (`class=rifle`) aus mindestens 15 m (`distance>=15`) besiegen | 500 Coins · XP XL |
| `Q-WD-04-02` | Das rote Notizbuch | `FETCH` | `q_red_notebook` in der Villa von Sunset Heights bergen (nach `Q-WD-03-03`) | 400 Coins · `stash_map_industrial` · XP XL |
| `Q-WD-04-03` | Zapfenstreich | `BOSS` | Block Captain besiegen (zählt auch für `Q-QM-04-01` und `Q-AD-04-01`) | 600 Coins · 5 Kristalle · Titel „Zapfenstreich“ · XP Boss |
| `Q-WD-04-04` | Stammgast | `STREAK` | 5 Raids in Folge in `suburbs` oder `industrial` ohne Tod | 800 Coins · `bp_drum_mag` · Titel „Stammgast“ · XP XL |

> **OFFER `Q-WD-04-02` – Weapon Dealer:** „Der Captain hat Buch geführt über jeden, der ihm was verkauft hat. Ein rotes Notizbuch. Mein Name steht drin. Und viele andere Namen, die uns interessieren.“\
> **TURNIN `Q-WD-04-02` – Weapon Dealer:** „Letzte Seite: ‚Schmelze – Vorarbeiter – Befehl.‘ Es gibt also einen über dem Captain. Den Mann an der Schmelze. Das erklärt, warum die Raider nie weniger werden.“\
> **OFFER `Q-WD-04-03` – Weapon Dealer:** „Seriennummer 4401. Das erste Gewehr, das ich ihm verkauft habe. Er trägt es immer noch. Ich will, dass es aufhört zu schießen. Was mit dem Captain passiert, ist mir egal. Nein. Ist es nicht.“\
> **TURNIN `Q-WD-04-03` – Weapon Dealer:** *(sagt lange nichts)* „Seriennummer 4401 liegt jetzt irgendwo im Staub. Gut so. Danke, Stammgast.“

### 7.5 Kapitel 5 – „Legenden“ (Rang 5, Legends, [IND])

Alle drei Quests brauchen die Industrial Zone.

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-WD-05-01` | Schmelzprobe | `KILL` | 15 Gegner in `industrial` mit Energiewaffen (`ammo=energy`) besiegen | 1000 Coins · XP XL |
| `Q-WD-05-02` | Der Sammler | `HANDIN` | 1× `prototype_chip`, 1× `fusion_cell` (1080) | 900 Coins · `bp_longshot` · XP XL |
| `Q-WD-05-03` | Schlussrunde | `BOSS` | The Foreman beim ersten Mal besiegen | 1500 Coins · 10 Kristalle · Titel „Waffenmeister“ · Kosmetik „Dealer’s Apron“ · XP Boss |

> **OFFER `Q-WD-05-03` – Weapon Dealer:** „Der Mann hinter dem Captain, hinter dem Warlord, hinter allem. Wenn du ihm den Schlüssel abnimmst, hängt die Rail Gun nicht mehr an der Wand, sondern an dir. Das ist meine Rente. Mach sie wahr.“

Geheimquest dazu: `Q-SEC-02` (Abschnitt 12.2).


### 7.6 Kapitel 6 – „Verkostung“ (Rang 2 bis 3, Level 6 bis 17)

Der Weapon Dealer lässt den Läufer sein Sortiment kosten. Jede Quest zahlt mit der Waffe, die die nächste (oder übernächste) verlangt.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-06-01` | House Blend | 6 | 8 Gegner mit Pipe SMG; 8 Gegner mit Service Pistol | 150 Coins, XP L, Machine Pistol | – |
| `Q-WD-06-02` | Quiet Beer | 8 | 6 Gegner nachts, mit Scrap Crossbow (Suburbs) | 240 Coins, XP L, Lever Rifle | `Q-WD-06-01` |
| `Q-WD-06-03` | Grandfather's Rifle | 10 | 12 Gegner mit Lever Rifle, ab 12 m (Suburbs/Industrial) | 420 Coins, XP L, 40× Rifle Ammo HP | `Q-WD-06-02` |
| `Q-WD-06-04` | Spare Parts | 12 | 2× Gun Parts abgeben; 2× Gunpowder abgeben; 10 Gegner nachts, mit Machine Pistol (Suburbs/Industrial) | 480 Coins, XP L, Burst Carbine | `Q-WD-06-03` |
| `Q-WD-06-05` | Big Pour | 14 | 12 Raider mit Pump Shotgun (Industrial) | 800 Coins, XP XL, 3× Shock Grenade | `Q-WD-06-04` |
| `Q-WD-06-06` | Three at a Time | 17 | 18 Gegner mit Burst Carbine (Industrial); 2× Focus Stim benutzen | 1200 Coins, XP XL, 60× Rifle Ammo AP, Titel „Steady Pour“ | `Q-WD-06-05` |

### 7.7 Kapitel 7 – „Fassstärke“ (Rang 4 bis 5, Level 20 bis 34)

Während der Läufer die schweren Waffen führt, baut der Weapon Dealer an etwas Geheimem: einem eigenen Glas für die Longshot. Zum Schluss gibt er die Rail Gun her, die in `Q-WD-05-03` noch seine Rente war.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-07-01` | Drum Roll | 20 | 20 Gegner mit Drumbeat SMG (Industrial) | 1200 Coins, XP XL, 80× Pistol Ammo HP | – |
| `Q-WD-07-02` | Door Opener | 22 | The Compactor besiegen mit Breacher | 1300 Coins, XP Boss, Battle Rifle | `Q-WD-07-01` |
| `Q-WD-07-03` | Full Bodied | 24 | 20 Raider mit Battle Rifle, ab 15 m (Suburbs/Industrial) | 1500 Coins, XP XL, 100× Rifle Ammo AP | `Q-WD-07-02` |
| `Q-WD-07-04` | Fine Mechanics | 26 | 2× Precision Parts abgeben; 2× Optic Lens abgeben; 1× Reloading Press abgeben | 1000 Coins, XP Boss | `Q-WD-07-03` |
| `Q-WD-07-05` | Harvest Time | 30 | 40 Gegner mit Harvester LMG (Industrial); 2× Iron Stim benutzen | 3000 Coins, XP Boss, Grinder LMG | `Q-WD-07-04` |
| `Q-WD-07-06` | One Shot | 34 | 15 Veteranen oder Champions mit Longshot .50, ab 20 m (Industrial) | 3000 Coins, XP Boss + 4000, Rail Gun, Titel „Master Brewer“ | `Q-WD-07-05` |

### 7.8 Kapitel 8 – „Der Kornkreis“ (Rang 2 bis 3, Level 7 bis 16, Harvest Fields)

Den ersten Kornkreis hat er selbst gemacht, vor vierzig Jahren, mit zwei Freunden, einem Brett und einem Fass Bier. Den neuen nicht. Wer es war, bleibt offen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-08-01` | The Circle | 7 | `h_crop_circle` 15 s halten; 6 Gegner | 170 Coins, XP L, 60× Rifle Ammo | – |
| `Q-WD-08-02` | One Scarecrow Too Many | 10 | 10 Gegner mit Gewehr ab 14 m | 380 Coins, XP L, 40× Rifle Ammo AP | `Q-WD-08-01` |
| `Q-WD-08-03` | No Smoke | 16 | The Reaper besiegen, solange sein Weizenring noch steht | 350 Coins, XP Boss, Hunting Rifle | `Q-WD-08-02`, `Q-MAIN-7-04` |

### 7.9 Kapitel 9 – „Bahnhofsbier“ (Rang 3, Level 12 bis 18, Depot)

Schießen vom fahrenden Güterzug, Manieren in der Bar des Hotels Terminus (206 Bier stehen noch auf seinem Deckel) und Abstand zum Switchman.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-09-01` | Rolling Barrel | 12 | 6 Gegner vom fahrenden Zug aus | 360 Coins, XP L, 60× Rifle Ammo AP | – |
| `Q-WD-09-02` | Last Call at the Terminus | 14 | `d_square` 15 s halten; 10 Gegner mit Pistole | 600 Coins, XP XL, 3× Shock Grenade | `Q-WD-09-01` |
| `Q-WD-09-03` | Signal Distance | 18 | The Switchman ab 12 m besiegen | 280 Coins, XP Boss, Dust Torch | `Q-WD-09-02`, `Q-MAIN-8-04` |

### 7.10 Kapitel 10 – „Auf Eis“ (Rang 3 bis 4, Level 18 bis 24, Blackpine Forest)

Früher fuhr er sein Bier auf der Rodelbahn zum Wintermarkt. Kray kaufte jeden Herbst zwanzig Patronen bei ihm und brachte im Frühjahr siebzehn zurück. Darum soll das Ende ehrlich sein, mit einer Hunting Rifle.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-10-01` | Free Delivery | 18 | 5 Gegner vom Schlitten aus | 550 Coins, XP L, 3× Shock Grenade | – |
| `Q-WD-10-02` | On the Rocks | 20 | 6 Gegner am gefrorenen See (`f_lake`) | 800 Coins, XP XL, 80× Rifle Ammo AP | `Q-WD-10-01` |
| `Q-WD-10-03` | Fair Chase | 24 | The Poacher mit der Hunting Rifle besiegen | 850 Coins, XP Boss, Military Ruck | `Q-WD-10-02`, `Q-WD-08-03`, `Q-MAIN-9-04` |

### 7.11 Kapitel 13 – „Der Korken“ (Rang 3 bis 4, Level 14 bis 26, Kestrel Quarry)

Die Kapitel 11 und 12 gehören den Runden (10.11). Ein Steinbruch ist eine Flasche, und in jedem Hals steckt ein Korken. Früher fuhr sein Bier mit der Seilbahn hinunter, ein Fass je Kübel. Rieker kaufte seine Zünder bei ihm, zählte sie zweimal und grüßte den Hund. Für ihn stand etwas im Keller, das zu laut ist für jeden, der Ohren hat.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-13-01` | Pulling the Cork | 14 | 10 Gegner; extrahieren, wenn zwei Wege freigesprengt sind | 600 Coins, XP L, 4× Frag Grenade | – |
| `Q-WD-13-02` | Bucket Service | 16 | 4 Gegner von der fahrenden Seilbahn aus | 620 Coins, XP XL, 80× Rifle Ammo AP | `Q-WD-13-01` |
| `Q-WD-13-03` | On the House | 19 | 10 Raider am Fuß der Nordwand (`k_north_wall`), dort rollen die losen Blöcke hin | 850 Coins, XP XL, 4× Shock Grenade | `Q-WD-13-02` |
| `Q-WD-13-04` | Faster Than the Plan ⏱ | 22 | 6 Gegner; mit allen vier Wegen frei extrahieren – alles in einem Raid, 8 Minuten | 950 Coins, XP XL, Hand Cannon | `Q-WD-13-03` |
| `Q-WD-13-05` | The Big One | 26 | The Powderman 3× besiegen; 6 Veteranen oder Champions; einmal mit allen vier Wegen frei extrahieren | 200 Coins, XP Boss + 4000, Compactor's Scrap Launcher, Titel „The Big One“ | `Q-WD-13-04`, `Q-MAIN-10-04` |

### 7.12 Kapitel 14 – „Hausverbot“ (Rang 3 bis 4, Level 17 bis 27, Old Tungelheim)

Die besten Tische standen auf den Dächern, und der tiefste Keller war der Straßenbahntunnel. Dreißig Jahre probierte er dort Gewehre aus, immer beim Glockenschlag, darum hat sich nie jemand beschwert. Aus jeder Kneipe warf ihn derselbe Mann hinaus: Bruno. Neunzehnmal verlor er gegen ihn im Armdrücken. Auch die eiserne Nuss ist von ihm, gegossen als Scherzpreis fürs Stadtfest.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-14-01` | The Roof Terrace | 17 | 8 Gegner von einem Dach aus | 680 Coins, XP L, 4× Frag Grenade | – |
| `Q-WD-14-02` | On the Stroke | 18 | 5 Gegner, während die Uhr schlägt | 700 Coins, XP XL, 80× Rifle Ammo AP | `Q-WD-14-01` |
| `Q-WD-14-03` | The Deep Cellar | 20 | 10 Gegner im Tunnel (`t_tunnel`), über mehrere Raids | 880 Coins, XP XL, 4× Shock Grenade | `Q-WD-14-02` |
| `Q-WD-14-04` | Out by the Window ⏱ | 23 | 8 Gegner; über das Tower Rope extrahieren – alles in einem Raid, 11 Minuten (das Seil öffnet nach 7) | 950 Coins, XP XL, Drumbeat SMG | `Q-WD-14-03` |
| `Q-WD-14-05` | Arm Wrestling | 27 | The Bullnuss 3× besiegen; 6 Veteranen oder Champions; einmal nach dem dritten Schlag extrahieren | 400 Coins, XP Boss + 4000, Dynamo's Storm Coil, Titel „Tough Nut“ | `Q-WD-14-04`, `Q-MAIN-11-04` |

### 7.13 Kapitel 15 – „Der Mann an der Tür“ (Rang 4, Level 22 bis 28, Checkpoint Zero)

Mohn statt Biergarten: Im Todesstreifen lief jahrelang niemand, darum blüht er. Er schickt den Läufer an Geschütze mit Rückenlehne, zu einem Panzer mit Rotschwänzen im Rohr und mit der letzten Runde aufs Boot. Der rote Faden ist sein alter Türsteher, der niemanden hineinließ: „Wen beschützt du?“ – „Die Tür.“ Mit seinem Zeugnis ging der Mann zur Grenze. Und ein Satz, der zur ganzen Map gehört: Man darf Nein sagen, aber man darf nicht „gleich“ sagen. Zuletzt treibt er bei Paulingo eine alte Zeche ein, samt Flaschenpfand.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-15-01` | Mind the Flowers | 22 | 6 Gegner in `c_strip` | 920 Coins, XP L, 5× Frag Grenade | `Q-MAIN-4-03` |
| `Q-WD-15-02` | Please Take a Seat | 23 | 5 Gegner mit einem Wandgeschütz | 980 Coins, XP XL, 100× Rifle Ammo AP | `Q-WD-15-01` |
| `Q-WD-15-03` | Tenants | 24 | `c_tank` 10 s halten; 6 Gegner ab 40 m | 1000 Coins, XP XL, Ridge DMR | `Q-WD-15-02` |
| `Q-WD-15-04` | Closing Time ⏱ | 26 | 6 Gegner; mit dem River Boat extrahieren – alles in einem Raid, 14 Minuten | 1450 Coins, XP XL, 5× Shock Grenade | `Q-WD-15-03` |
| `Q-WD-15-05` | The Man at the Door | 27 | 8 Gegner mit einem Wandgeschütz; 6 Veteranen oder Champions; nach dem Schritt über die weiße Linie extrahieren | 1700 Coins, XP Boss + 4000, Harvester LMG, Titel „The Bouncer“ | `Q-WD-15-04`, `Q-MAIN-12-05` |
| `Q-WD-15-06` | Paid in Full | 28 | Paulingo 3× besiegen | 3000 Coins, XP Boss + 4000, Dust Torch, Titel „Paid in Full“ | `Q-WD-15-05`, `Q-MAIN-12-07` |

### 7.14 Kapitel 17 – „Bananenbier“ (Rang 3 bis 4, Level 15 bis 28, Rust Harbor)

Kapitel 16 gehört den kleinen Geschichten (10.15). Das Meer bewegt sich, und Bier mag das nicht. Trotzdem: Boot, Harpune, Kasino, Schiffstaufe ohne Scherben (der Läufer tauft das Schiff nach dem Hund) und eine Tonne Fisch. Zum Schluss die Beichte: Zwölf Kisten auf der Queen of Bananas waren für ihn, für Bananenbier. Auf dem Lieferschein steht „nur gegen Unterschrift des Kochs“.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-17-01` | Cheers, Captain | 15 | 5 Gegner im Boot | 640 Coins, XP L, 4× Frag Grenade | – |
| `Q-WD-17-02` | One Skewer, Please | 17 | 5 Gegner mit einer Harpune | 680 Coins, XP XL, 80× Ammo Rifle AP | `Q-WD-17-01` |
| `Q-WD-17-03` | The House Always Wins | 19 | `b_casino` 15 s halten; **Wahl A:** 2× Silver Coins in `b_casino` ablegen, 4 s (2× Whiskey); **Wahl B:** 4 Gegner in `b_barge` (200 Coins) | 520 Coins, XP XL | `Q-WD-17-02` |
| `Q-WD-17-04` | Never Waste a Bottle | 20 | 1× Whiskey in `b_helling` ablegen, 6 s; `b_helling` 10 s halten | 650 Coins, XP XL, Scope 4x | `Q-WD-17-03` |
| `Q-WD-17-05` | Catch of the Day | 22 | 3 Gegner unter einem Fischnetz | 80 Coins, XP XL, Breacher | `Q-WD-17-04` |
| `Q-WD-17-06` | Signature Required | 28 | The Dschungelmungel 3× besiegen; 6 Veteranen oder Champions | 1800 Coins, XP Boss + 4000, Longshot, Titel „The Harpooner“ | `Q-WD-17-05`, `Q-MAIN-13-07` |

## 8. Questline Armor Dealer (`AD`) – „Das Tor“

17 Quests in 4 Kapiteln. Roter Faden: Der Armor Dealer will die Suburbs zurückholen. Das Tor von Sunset Heights ist sein eigener Entwurf, und er kennt seine Schwachstelle. Der Läufer entscheidet, wie das Tor fällt.

### 8.1 Kapitel 1 – „Vereidigung“ (Rang 1, Hand-Me-Downs, Valeria)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-AD-01-01` | Dienstmarke | `FETCH` | `q_badge` im alten Wachposten von Valeria bergen | 40 Coins · XP M |
| `Q-AD-01-02` | Streife | `KILL` | 12 Gegner in `valeria` besiegen | 50 Coins · XP M |
| `Q-AD-01-03` | Nachschub | `HANDIN` | 3× `sewing_kit`, 2× `duct_tape`, 2× `rubber_hose` (80) | 55 Coins · 1× `work_helmet` · XP M |
| `Q-AD-01-04` | Vorposten | `VISIT` | Das Lager des Scrap Warlord in Valeria 30 Sekunden aus der Deckung beobachten und überleben | 80 Coins · 3 Kristalle · XP L |

> **OFFER `Q-AD-01-01` – Armor Dealer:** „Der Quartermaster sagt, du bist brauchbar. Ich entscheide das selbst. Meine alte Dienstmarke liegt im Wachposten. Hol sie. Das ist kein Gefallen. Das ist ein Test.“\
> **TURNIN `Q-AD-01-01` – Armor Dealer:** „Die hat mir der Bürgermeister an die Brust gesteckt. Zwanzig Jahre Dienst. … Test bestanden. Weggetreten.“\
> **OFFER `Q-AD-01-04` – Armor Dealer:** „Beobachte das Lager des Warlords. Zähl die Wachen, merk dir die Posten. Ab morgen gehst du da hinein.“

### 8.2 Kapitel 2 – „Frontlinie“ (Rang 2, Padded and Patched, Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-AD-02-01` | Erstschlag | `KILL` | 10 Raider in `suburbs` besiegen | 130 Coins · XP M |
| `Q-AD-02-02` | Dienstplan | `FETCH` | `q_patrol_plan` im Supermarkt-Büro bergen (`suburbs_office_key`) | 140 Coins · XP L |
| `Q-AD-02-03` | Gefallene | `FETCH` | 4× `q_dog_tag` einsammeln (Ortseingang, Linden Allee, Stadtpark, Schulhof) | 180 Coins · Titel „Heimbringer“ · XP L |
| `Q-AD-02-04` | Lagebild | `HANDIN` | 1× `binoculars`, 1× `transmitter`, 2× `raider_orders` (132) | 120 Coins · `bp_ghillie` · 3 Kristalle · XP L |

> **OFFER `Q-AD-02-03` – Armor Dealer:** „Vier meiner Leute liegen in den Suburbs. Ich will ihre Marken. Ihre Mütter sollen wissen, dass sie nicht weggelaufen sind.“\
> **TURNIN `Q-AD-02-03` – Armor Dealer:** *(legt die Marken in eine Munitionskiste mit vielen anderen)* „Siebenundvierzig. Jetzt einundfünfzig. Danke, Rekrut.“

### 8.3 Kapitel 3 – „Belagerung“ (Rang 3, Plated, Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-AD-03-01` | Sprengmeister | `HANDIN` | 2× `sticky_bomb`, 2× `battery_pack`, 1× `circuit_board` (131) | 170 Coins · XP L |
| `Q-AD-03-02` | Brückenkopf | `MULTI` | 3 Raids in `suburbs`, in jedem mindestens 5 Raider besiegen und extrahieren | 300 Coins · XP XL |
| `Q-AD-03-03` | Torhaus | `VISIT` | Das Torhaus von Sunset Heights mit der `control_keycard` (zum Beispiel aus `Q-SD-03-02`) betreten | 280 Coins · XP XL |
| `Q-AD-03-04` | Der Plan | `DIALOG` | Den Plan anhören; Voraussetzung für Kapitel 4 | 100 Coins · `bp_assault_rig` · XP M |

> **`Q-AD-03-04` – Armor Dealer:** „Ich will ehrlich sein. Wir können den Captain nicht aushungern. Aber ich kenne sein Tor. Ich habe es planen lassen, als es noch Schutz war. Es hat zwei Schwachstellen: den Sprengpunkt am Pfeiler und das Torhaus mit dem Schalter. Eins davon hilft uns. Du entscheidest.“\
> **Spieler (Option):** „Und wenn das Tor nachgibt, wer steht dahinter?“ → **Armor Dealer:** „Der Captain. Seine Leute. Und alles, was er sich genommen hat. Wir holen es zurück.“

### 8.4 Kapitel 4 – „Das Tor“ (Rang 4, Warlord's Weight, Suburbs und Industrial)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-AD-04-01` | Der Captain | `BOSS` | Block Captain besiegen (zählt auch für `Q-QM-04-01` und `Q-WD-04-03`) | 500 Coins · XP Boss |
| `Q-AD-04-02` | Funkgeräte | `HANDIN` | 3× `transmitter` (186) | 220 Coins · XP L |
| `Q-AD-04-03` | Das Tor | `CHOICE` + `PLACE` | Option A: 3× `sticky_bomb` am Torpfeiler anbringen (laut, alle Trupps in Sunset Heights werden alarmiert). Option B: das Tor über den Schalter im Torhaus öffnen (leise, `control_keycard`) | 500 Coins · 5 Kristalle · A: 3× `sticky_bomb` zurück · B: `lockpick_set` |
| `Q-AD-04-04` | Aufräumen | `KILL` | 10 Elite-Raider in Sunset Heights besiegen, nachdem das Tor gefallen ist | 600 Coins · `bp_mule_frame` · XP XL |
| `Q-AD-04-05` | Ehrenwache | `STREAK` | 3 Raids in Folge in `suburbs` ohne Tod, in jedem mindestens 1 Gegner im Bereich von Sunset Heights besiegen | 800 Coins · 5 Kristalle · Titel „Wachmann“ · Kosmetik „Guard Cap“ · XP XL |

> **OFFER `Q-AD-04-03` – Armor Dealer:** „Das Tor oder der Schalter. Laut oder leise. Der Captain hat es nie gemerkt, dass sein Tor von mir kommt. Es ist an der Zeit, dass er es merkt.“\
> **TURNIN (A) – Armor Dealer:** „Es hat in vier Sekunden nachgegeben. Ich habe das Tor von hier aus gehört. Es stand, solange ich es gebaut habe. Gut so.“\
> **TURNIN (B) – Armor Dealer:** „Du hast es anders gemacht, als ich befohlen hätte. Es hat funktioniert. Ich hasse es, wenn Leute recht haben, die nicht auf mich hören.“\
> **TURNIN `Q-AD-04-05` – Armor Dealer:** „Sie sagen, du gehörst dazu. Ich sage: Willkommen zu Hause.“

### 8.5 Kapitel 5 – „Grundausbildung“ (Rang 2 bis 3, Level 5 bis 13)

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-05-01` | Dress Code | 5 | 8 Raider mit Kevlar Vest + Biker Helmet am Körper (Suburbs) | 180 Coins, XP L, Raider Helmet | `Q-AD-02-01` |
| `Q-AD-05-02` | Quarters | 7 | 5 Footlocker durchsuchen (Suburbs); 2× Padlock abgeben; 1× Claw Hammer abgeben; 2× Paint Can abgeben | 260 Coins, XP L, Dust Windbreaker | `Q-AD-05-01` |
| `Q-AD-05-03` | Shift Whistle | 10 | `i_gate_lodge` 20 s halten; 10 Raider (Industrial) | 480 Coins, XP XL, Plate Carrier | `Q-AD-05-02` |
| `Q-AD-05-04` | Thick Skin | 13 | 1× Composite Plate abgeben; 2× Metal Plate abgeben; 2× Fabric Roll abgeben | 200 Coins, XP L, Scavenger Coat | `Q-AD-05-03` |

### 8.6 Kapitel 6 – „Soldat“ (Rang 3, Level 14 bis 17)

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-06-01` | Part of the Hedge | 14 | 8 Raider ab 12 m, mit Ghillie Poncho am Körper (Suburbs) | 500 Coins, XP XL, Gas Mask | `Q-AD-02-04`, `Q-AD-05-04` |
| `Q-AD-06-02` | Forced March | 17 | `i_gate_lodge` 3 s halten; `i_locker_room` 3 s halten; `i_rail_yard` 3 s halten; 1× Rush Soda benutzen; 1× extrahieren (Industrial) – alles in einem Raid, 10 Minuten | 900 Coins, XP XL, Night Ops Helmet, Titel „Pathrunner“ | `Q-AD-06-01` |

### 8.7 Kapitel 7 – „Die Mauer“ (Rang 4, Level 22 bis 38)

Der Anzug für den schlimmsten Tag: Die Polizei hatte genau einen Juggernaut. Der Armor Dealer setzt ihn wieder zusammen, Stück für Stück, und gibt ihn her. Zum Schluss streicht er das alte Tor aus seinen Plänen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-07-01` | Night Exercise | 22 | 15 Raider nachts, mit Night Ops Helmet am Körper (Industrial) | 1300 Coins, XP XL, Assault Rig | – |
| `Q-AD-07-02` | Under Load | 24 | 4 Raids mit 8+ Raider mit Assault Rig am Körper (Industrial) | 2200 Coins, XP Boss, Military Ruck | `Q-AD-07-01` |
| `Q-AD-07-03` | Steel for One Man | 26 | 2× Composite Plate abgeben; 3× Metal Plate abgeben; 2× Charge Coil abgeben | 800 Coins, XP Boss | `Q-AD-07-02` |
| `Q-AD-07-04` | Foundation | 28 | 3 Raids in Folge mit 8+ Raider mit Heavy Boots am Körper (Industrial) | 1500 Coins, XP Boss, Juggernaut Boots | `Q-AD-07-03` |
| `Q-AD-07-05` | Head Held High | 31 | The Foreman besiegen nachts, mit Juggernaut Boots am Körper | 750 Coins, XP Boss, Juggernaut Helmet | `Q-AD-07-04` |
| `Q-AD-07-06` | The Worst Day | 35 | The Dynamo besiegen mit Juggernaut Boots + Juggernaut Helmet am Körper; The Compactor besiegen mit Juggernaut Boots + Juggernaut Helmet am Körper; 10 Veteranen oder Champions mit Juggernaut Boots + Juggernaut Helmet am Körper (Industrial) | 4000 Coins, XP Boss + 4000, Juggernaut Suit, Titel „Juggernaut“ | `Q-AD-07-05` |
| `Q-AD-07-07` | The Wall | 38 | 5 Raids in Folge mit 10+ Kills mit Juggernaut Suit + Juggernaut Helmet + Juggernaut Boots am Körper (Industrial) | 6500 Coins, XP Boss + 8000, 5× Iron Stim, Titel „The Wall“ | `Q-AD-07-06` |

### 8.8 Kapitel 8 – „Im Korn“ (Rang 2 bis 3, Level 8 bis 20, Harvest Fields)

Deckung, die nichts aufhält: aus dem Weizen schießen, den Raidern das Brot nehmen, im Sturm arbeiten. `Q-AD-08-03` schließt an den Ghillie Poncho aus `Q-AD-02-04` an.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-08-01` | Heads Down | 8 | 8 Gegner aus dem Weizen | 220 Coins, XP L, Dust Runner Boots | – |
| `Q-AD-08-02` | Bread Line | 12 | 10 Raider in `h_grain_yard`; `h_cathedral` 30 s halten | 480 Coins, XP XL, Riot Helmet | `Q-AD-08-01` |
| `Q-AD-08-03` | The Bush That Walks | 14 | 8 Raider aus dem Weizen, mit Ghillie Poncho am Körper | 550 Coins, XP XL, Hauler Pack | `Q-AD-08-02`, `Q-AD-02-04` |
| `Q-AD-08-04` | Blind Drill | 20 | 5 Gegner im Staubsturm, mit Scavenger Goggles am Körper | 800 Coins, XP XL, Iron Stim | `Q-AD-08-03` |

### 8.9 Kapitel 9 – „Pünktlichkeit“ (Rang 2 bis 3, Level 12 bis 21, Depot)

Gleise überqueren wie früher mit den Rekruten, das Labyrinth im Rangierbahnhof, Deckung, die von selbst vorbeifährt. Sein Geheimnis kommt am Schluss: Auch er hatte einen Platz im 4:15 und hat ihn verpasst, weil er mit dem Megafon am Tor stand.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-09-01` | Stand Clear | 12 | `d_goods_shed`, `d_signal_box` und `d_platform` je 3 s halten – alles in einem Raid | 320 Coins, XP L, Heavy Boots | – |
| `Q-AD-09-02` | Ticket Control | 14 | `d_yard` 20 s halten; 12 Raider | 620 Coins, XP XL, Tactical Pack | `Q-AD-09-01` |
| `Q-AD-09-03` | The Wall on Wheels | 17 | 8 Raider vom fahrenden Zug aus, mit Riot Helmet am Körper | 700 Coins, XP XL, Iron Stim | `Q-AD-09-02` |
| `Q-AD-09-04` | Six Minutes ⏱ | 21 | `d_board` 5 s halten; 6 Gegner; mit dem 4:15 extrahieren – alles in einem Raid, 6 Minuten (also der erste 4:15) | 1000 Coins, XP XL, 2× Iron Stim | `Q-AD-09-03` |

### 8.10 Kapitel 10 – „Der Schneebericht“ (Rang 3 bis 4, Level 18 bis 25, Blackpine Forest)

„Schnee ist ein Bericht, und niemand kann ihn fälschen.“ Der Läufer liest eine Spur zu Ende: vier Mann am Feuer, drei bei den Steinen, zwei an der Rodelbahn. Das Holz aller Barrikaden kam aus Blackpine, die Raider bauen jetzt Palisaden gegen einen Mann. Auch er suchte in jenem Winter zwei seiner Leute hier. Kray sagte ihm: „Sie gehen gleichmäßig. Sie haben keine Angst.“ Erst nach `Q-MAIN-9-05` versteht er, dass das eine gute Nachricht war.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-10-01` | Reading Lesson | 18 | `f_camp`, `f_stone_circle` und `f_sled_start` je 3 s halten – alles in einem Raid | 600 Coins, XP L, Scavenger Coat | – |
| `Q-AD-10-02` | Three Winters | 20 | Serie: 3 Raids nacheinander extrahieren, je 5+ Kills | 1300 Coins, XP XL, Night Ops Helmet | `Q-AD-10-01` |
| `Q-AD-10-03` | Good Timber | 22 | 10 Raider im Hof des Sägewerks (`f_sawmill_yard`); `f_sawmill` 25 s halten | 1000 Coins, XP XL, Composite Plate | `Q-AD-10-02` |
| `Q-AD-10-04` | An Uninvited Guest | 25 | `f_lodge` 25 s halten (vor der Tür des Poachers); 6 Veteranen oder Champions | 1200 Coins, XP XL, 2× Iron Stim | `Q-AD-10-03`, `Q-MAIN-9-05` |

### 8.11 Kapitel 13 – „Die Prüfung“ (Rang 3 bis 4, Level 14 bis 28, Kestrel Quarry)

Die Kapitel 11 und 12 gehören den Runden (10.11). Erst geht es um Höhe, Leitplanken und die Steine für die Grenzmauer. Dann sein zweites Geheimnis nach dem Tor: Als Polizeichef musste er einmal im Jahr die Sirene im Steinbruch prüfen. Beim letzten Mal regnete es, und er unterschrieb am Schreibtisch „Geprüft. In Ordnung.“ Vier Wochen später kam Sprengung 2207. Zuletzt streicht er die Zeile durch.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-13-01` | Three Floors | 14 | `k_wheel`, `k_drill` und `k_cable` je 5 s halten – alles in einem Raid | 560 Coins, XP L, Plate Carrier | – |
| `Q-AD-13-02` | King of the Hill | 16 | 12 Raider auf der nördlichen Kante (`k_rim`) | 1000 Coins, XP XL, Heavy Boots | `Q-AD-13-01` |
| `Q-AD-13-03` | Keep Hands Clear | 18 | 4 Raider in den Backen des Brechers (`k_jaws`) | 600 Coins, XP XL, Riot Helmet | `Q-AD-13-02` |
| `Q-AD-13-04` | Three Loads of Stone | 23 | Serie: 3 Raids nacheinander extrahieren, je 6+ Kills | 1400 Coins, XP XL, Warlord Plate | `Q-AD-13-03` |
| `Q-AD-13-05` | The Inspection | 28 | `k_drill` 10 s halten; 5 Veteranen oder Champions; The Powderman; über den Rim Trail extrahieren – alles in einem Raid | 1700 Coins, XP Boss + 4000, Juggernaut Suit, Titel „Safety First“ | `Q-AD-13-04`, `Q-MAIN-10-05` |

### 8.12 Kapitel 14 – „Der erste Wagen“ (Rang 3 bis 4, Level 17 bis 28, Old Tungelheim)

Häuserkampf in Ruhe: Was geräumt ist, bleibt geräumt, und danach setzt man sich auf eine Bank. Rosalie Tauber hielt Tauben und schrieb ihm jeden Montag eine Beschwerde; ein Satz darin hilft gegen Scharfschützen. Zum Schluss sein Anteil an Brunos Geschichte: In der Nacht der Räumung stand er am Stadttor (mit dem Megafon, `Q-AD-09-04`) und salutierte vor dem ersten Wagen. Zehn Minuten später kam der Bürgermeister zu Fuß zurück. Er dachte, der hole Bruno, trug es so ein und schickte niemanden. Der Bürgermeister ging zum Tunnel. Jetzt streicht er die Zeile durch: „Nobody went.“

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-14-01` | Three Front Doors | 17 | `t_bakery`, `t_dolls` und `t_garden` je 5 s halten – alles in einem Raid | 640 Coins, XP L, Riot Helmet | – |
| `Q-AD-14-02` | Clear Is Clear | 18 | 10 Gegner in Linden Row (`t_linden`); 10 Container durchsuchen | 1000 Coins, XP XL, Heavy Boots | `Q-AD-14-01` |
| `Q-AD-14-03` | Ask the Pigeons | 20 | `t_pigeons` 10 s halten; 6 Gegner von einem Dach aus, ab 20 m | 780 Coins, XP XL, Night Ops Helmet | `Q-AD-14-02` |
| `Q-AD-14-04` | The Evening Round | 24 | Serie: 3 Raids nacheinander extrahieren, je 6+ Kills | 1600 Coins, XP XL, Military Ruck | `Q-AD-14-03` |
| `Q-AD-14-05` | The First Car | 28 | `t_gate` 10 s halten; 4 Veteranen oder Champions; The Bullnuss; durch das City Gate extrahieren – alles in einem Raid | 1800 Coins, XP Boss + 4000, Juggernaut Boots, Titel „Man at the Gate“ | `Q-AD-14-04`, `Q-MAIN-11-05` |

### 8.13 Kapitel 15 – „Vorläufig“ (Rang 4, Level 22 bis 28, Checkpoint Zero)

Seine Mauer (`Q-AD-13-04`). Er hat jede Ladung Stein unterschrieben und war nie drin. Auf dem Plan hießen die Zellen „Diensträume“. Bestellt war „vorläufig, nach drei Tagen zu entfernen“, aber mit dem guten Stein: „Wenn etwas wieder weg soll, nimmt man nicht den guten Stein.“ Der Alarm ist ein Versprechen, dass jemand kommt. Es kommt niemand. Zoller schrieb ihm jahrelang „Quiet shift. Nothing happened.“, und er hielt ihn für faul. Zum Schluss unterschreibt er die leere Zeile: „Removed.“ Die Mauer bleibt stehen, aber man geht hindurch. Die Mauer, für die der Helm aus `Q-AD-10-06` gedacht war und die nie gebaut wurde, ist eine andere.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-15-01` | Load-Bearing | 22 | `c_cells` 5 s halten; `c_signals` 5 s halten; `c_walk` 5 s halten – alles in einem Raid | 1050 Coins, XP L, Plate Carrier | `Q-MAIN-4-03` |
| `Q-AD-15-02` | False Alarm | 23 | Nach einem Alarm extrahieren | 1000 Coins, XP XL, Gas Mask | `Q-AD-15-01` |
| `Q-AD-15-03` | Cracks | 25 | 8 Raider in `c_wall` | 800 Coins, XP XL, Military Ruck | `Q-AD-15-02` |
| `Q-AD-15-04` | A Quiet Shift | 26 | `c_hall` 10 s halten; `c_line` 10 s halten; ohne einen einzigen Alarm extrahieren – alles in einem Raid | 1650 Coins, XP XL, Night Ops Helmet | `Q-AD-15-03` |
| `Q-AD-15-05` | Temporary | 28 | `c_walk` 10 s halten; 4 Veteranen oder Champions; durch das Border House nach dem Schritt über die weiße Linie extrahieren – alles in einem Raid | 1450 Coins, XP Boss + 4000, Exo Greaves, Titel „Through the Wall“ | `Q-AD-15-04`, `Q-MAIN-12-05` |

### 8.14 Kapitel 17 – „Seepferdchen“ (Rang 3 bis 4, Level 15 bis 28, Rust Harbor)

Kapitel 16 gehört den kleinen Geschichten (10.15). Sein kleinstes Geheimnis: Der Polizeichef einer Hafenstadt kann nicht schwimmen. Darum war das Patrouillenboot immer „in Reparatur“. Dazwischen der Wasserwerfer, den er nie gegen die Fischer eingesetzt hat, die Hausnummern von Boxtown (auf der Sieben steht sein Name) und ein Strafzettel für ein U-Boot. Zuletzt legt der Läufer an allen sechs Stellen an, und dann steigt der Alte in den Wassertank. Ein Kind im Camp bringt es ihm bei.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-AD-17-01` | Harbor Patrol | 15 | extrahieren nach Landung an `market` und `mole` (ein Raid) | 540 Coins, XP L, Riot Helmet | – |
| `Q-AD-17-02` | Man Overboard | 17 | 4 Gegner ins Hafenbecken gespült | 620 Coins, XP XL, Plate Carrier | `Q-AD-17-01` |
| `Q-AD-17-03` | House Numbers | 20 | `b_boxtown` 10 s halten; 6 Raider in `b_boxes` | 480 Coins, XP XL, Night Ops Helmet | `Q-AD-17-02` |
| `Q-AD-17-04` | Illegally Parked | 22 | `b_wreck` 10 s halten nachts; extrahieren über `b_exit_sub` nachts – alles in einem Raid | 640 Coins, XP XL, Heavy Boots | `Q-AD-17-03` |
| `Q-AD-17-05` | Seahorse | 28 | 4 Veteranen oder Champions; extrahieren nach Landung an allen sechs Stellen – alles in einem Raid | 1500 Coins, XP Boss + 4000, Juggernaut Boots, Titel „Seahorse“ | `Q-AD-17-04` |

## 9. Questline Scrap Dealer (`SD`) – „Alles hat seinen Preis“

18 Quests in 4 Kapiteln. Roter Faden: Der Scrap Dealer nimmt alles an, und das hat sie selbst verfolgt: Ein Teil der Beute gehörte dem Camp. Am Ende steht die Frage, ob sie das wiedergutmacht oder für sich behält. Das Kapitel 3 trägt die Elektrik-Aufträge aus dem alten Plan von „Zeiger“ (3.4).

### 9.1 Kapitel 1 – „Kindchen“ (Rang 1, Open Heap, Valeria)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-SD-01-01` | Probepackung | `HANDIN` | 5× `cigarettes`, 3× `sugar`, 2× `matchbox` (94) | 70 Coins · XP S |
| `Q-SD-01-02` | Die Taschenuhr | `FETCH` | `q_pocket_watch` in der Ruine von Valeria bergen | 50 Coins · XP M |
| `Q-SD-01-03` | Kundenwunsch | `HANDIN` | 2× `vinyl_record`, 1× `brass_lighter` (28) | 35 Coins · XP S |
| `Q-SD-01-04` | Wegezoll | `KILL` | 8 Gegner in `valeria` besiegen | 60 Coins · XP M |
| `Q-SD-01-05` | Gefälligkeit | `HANDIN` | 1× `pearl_necklace` (95) | 100 Coins · 3 Kristalle · XP M |

> **OFFER `Q-SD-01-01` – Scrap Dealer:** „Der Weapon Dealer schickt dich? Dann bist du entweder ehrlich oder dumm. Wir finden es heraus. Bring mir Kleinkram, Kindchen. Mal sehen, ob du zählen kannst.“\
> **TURNIN `Q-SD-01-01` – Scrap Dealer:** „Alles da, nichts geklaut. Hm. Ehrlich also. Schade, Dumme verdienen mehr.“\
> **OFFER `Q-SD-01-02` – Scrap Dealer:** „Mein Mann war Signalwärter am Bahnübergang. Er liegt noch in der Ruine, wo er sich versteckt hat. Die Uhr an seiner Weste war ein Hochzeitsgeschenk. Er braucht sie nicht mehr. Ich schon.“\
> **TURNIN `Q-SD-01-02` – Scrap Dealer:** *(zieht sie auf, sie tickt)* „Läuft noch. Er hat sie jeden Sonntag geputzt. … Was guckst du? Raus, Kindchen.“

### 9.2 Kapitel 2 – „Grenzgänger“ (Rang 2, Fair Weights, Valeria und Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-SD-02-01` | Eulenpfad | `VISIT` | 4 Schmuggler-Wegmarken (geschnitzte Eulen) in `suburbs` finden: Ortseingang, Linden Allee, Bahndamm, Feld mit Scheune | 100 Coins · `valeria_barn_key` · `stash_map_valeria` · XP M |
| `Q-SD-02-02` | Das grüne Heft | `FETCH` | `q_smuggler_book` in der Scheune von Valeria bergen (`valeria_barn_key`) | 140 Coins · XP L |
| `Q-SD-02-03` | Zollfrei | `PLACE` | 2× `q_dispatch_crate` (ausgegeben) ablegen: eine am Rail Crossing, eine am Drain Outlet | 150 Coins · XP L |
| `Q-SD-02-04` | Heilige Ware | `FETCH` | `q_icon_crate` aus der Kapelle von Valeria bergen (`valeria_chapel_key`, schwer) | 180 Coins · 1× `silver_cutlery` · XP L |
| `Q-SD-02-05` | Freie Fahrt | `CHOICE` | Entscheidung über die Zöllner (siehe unten) | A 120 Coins · B 220 Coins |

> **OFFER `Q-SD-02-01` – Scrap Dealer:** „Es gibt einen Pfad, der an den Raidern vorbei zu den Ausgängen führt. Wer ihn kennt, kommt raus. Wer ihn nicht kennt, läuft den Raidern in die Arme. Folge den Eulen.“\
> **OFFER `Q-SD-02-04` – Scrap Dealer:** „Jemand hat die Ikonen vor dem Zusammenbruch in der Kapelle versteckt. Er braucht sie nicht mehr. Ich kenne einen Kunden, der Heilige sammelt.“\
> **TURNIN `Q-SD-02-04` – Scrap Dealer:** „Schwer, was? Sünden wiegen immer mehr als Gold.“\
> **`Q-SD-02-05` – Scrap Dealer:** „Die Zöllner an meinem Bahndamm nehmen Wegezoll. Ich kann sie bezahlen oder … entfernen lassen. Du entscheidest, Kindchen. Ich bin alt. Ich habe keine Zeit für Gewissen.“\
> **Option A – Bezahlen:** 4× `cigarettes` abgeben (36). → 120 Coins.\
> **Option B – Ausschalten:** 6 Raider am Ortseingang besiegen. → 220 Coins.

### 9.3 Kapitel 3 – „Wire and Sparks“ (Rang 3, Suburbs, Zeigers Elektrik)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-SD-03-01` | Antennenwald | `PLACE` | 3× `transmitter` (ausgegeben) auf Kirchturm, Supermarktdach und Schuldach anbringen | 220 Coins · `stash_map_suburbs` · XP XL |
| `Q-SD-03-02` | Klonkrieger | `HANDIN` | 2× `circuit_board`, 1× `transmitter`, 2× `copper_wire` (204) | 180 Coins · `control_keycard` · XP L |
| `Q-SD-03-03` | Datenleck | `HANDIN` | 3× `raider_orders`, 1× `encrypted_phone` (145) | 200 Coins · XP L |
| `Q-SD-03-04` | Terminals ⏱ | `MULTI` | In einem Raid 3 Funkterminals je 20 Sekunden bedienen (Supermarkt-Büro, Schulbüro, Kneipe), `raid_minutes<=6` | 320 Coins · `scope_2x` · XP XL |

> **OFFER `Q-SD-03-01` – Scrap Dealer:** „Drei hohe Punkte, drei Sender, ein Netz. Ich seh dann, wer sich im Raid wohin bewegt, und kann dich besser bezahlen. Und bevor du fragst: Auf dem Kirchturm sitzt ein Schütze. Nicht mein Problem.“\
> **TURNIN `Q-SD-03-01` – Scrap Dealer:** „Das Signal steht. Jetzt weiß ich, wo die Kisten liegen, bevor die Raider sie finden. Kindchen, ich muss dich öfter einladen.“\
> **OFFER `Q-SD-03-04` – Scrap Dealer:** „Die Raider haben Funkterminals für ihre Befehle. Drei Stück, zwanzig Sekunden pro Stück. Wenn du schnell bist, ist alles vorbei, bevor sie die Lage kapieren.“

### 9.4 Kapitel 4 – „Der Schwarzmarkt“ (Rang 4, The Black Market, Suburbs und Industrial)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-SD-04-01` | Rarität | `HANDIN` | 1× `jeweled_egg` (800) | 700 Coins · 5 Kristalle · XP XL |
| `Q-SD-04-02` | Die Hehlerliste [IND] | `FETCH` | `q_stolen_list` im Foreman-Büro der Schmelze bergen (`smelter_vault_card`) | 700 Coins · XP XL |
| `Q-SD-04-03` | Wiedergutmachung | `CHOICE` | Voraussetzung `Q-SD-04-02`, Dialog siehe unten | A 5 Kristalle · Titel „Ehrlich“ · B 600 Coins |
| `Q-SD-04-04` | Karawanen-Freund | `HANDIN` | 3× `gold_ring` (780) | 700 Coins · 5 Kristalle · Titel „Schmuggelkönig“ · die nächste Dust Caravan kommt sofort (einmalig) · XP XL |

> **OFFER `Q-SD-04-02` – Scrap Dealer:** „In der Schmelze sitzt der Mann, der alles kauft, was die Raider stehlen, und es weiterverkauft. Er führt Buch. Ich will dieses Buch. Ich muss wissen, wie viel davon durch meine Hände ging.“\
> **`Q-SD-04-03` – Scrap Dealer:** *(liest die Liste, lange)* „Dreihundertvierzehn Posten. Siebzig davon habe ich selbst gekauft. Das Zeug gehörte dem Camp. Ich habe es erkannt und trotzdem gezahlt. … Was machen wir damit, Kindchen?“\
> **Option A – Liste an Mara:** „Mara muss das wissen.“ → „Ja. Muss sie. Ich gehe selbst hin. Mit dem, was ich noch habe.“ (`FLAG_SD_LISTE_CAMP`, der Scrap Dealer gibt dem Camp ihre Waren zurück)\
> **Option B – Behalten:** „Vergiss die Liste.“ → „Ich vergesse nie etwas. Ich bin nur sehr gut im Schweigen.“ (`FLAG_SD_LISTE_BEHALTEN`)\
> **TURNIN `Q-SD-04-04` – Scrap Dealer:** „Jetzt, wo du Familie bist, zeige ich dir meinen Schwarzmarkt. Dort kaufen nur Leute, die es sich verdient haben.“

Geheimquest dazu: keiner. Die Dust Caravan gehört zum Scrap Dealer als Kontakt.

### 9.5 Kapitel 5 – „Drei kurze Lichter“ (Rang 3 bis 4, Level 6 bis 12)

Der Schmugglerweg und der Mann im Stellwerk: In der letzten Nacht gab er einem Zug ohne Nummer Grün. Darin saß der Foreman. Die Entscheidung in `Q-SD-05-05` setzt kein Flag.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-05-01` | Lost Luggage | 6 | 4 Koffer durchsuchen; 2× Snow Globe abgeben; 1× Lucky Dice abgeben; 1× Bowling Trophy abgeben | 170 Coins, XP L, Scavenger Goggles | – |
| `Q-SD-05-02` | The Needle | 7 | 2× Brass Compass abgeben; 1× Officer's Map Case abgeben | 180 Coins, XP L | `Q-SD-05-01` |
| `Q-SD-05-03` | Owls Fly at Night | 8 | `s_owl_field` 5 s halten nachts, mit Sneakers am Körper; `s_owl_rail` 5 s halten nachts, mit Sneakers am Körper | 260 Coins, XP L, Silent Soles | `Q-SD-05-02` |
| `Q-SD-05-04` | The Signal Lamp | 10 | `i_rail_yard` 30 s halten nachts; 2× Dead Flashlight abgeben; 1× Battery Pack abgeben | 480 Coins, XP XL, Officer's Map Case | `Q-SD-05-03` |
| `Q-SD-05-05` | The Last Train | 11 | Entscheidung (A oder B) | XP XL, A: Titel „Signalman“, B: 500 Coins | `Q-SD-05-04` |
| `Q-SD-05-06` | Pay Day | 12 | 3 Payroll Safes durchsuchen (Industrial); 2× Scavenger Stim benutzen | 750 Coins, XP XL, Tactical Pack | `Q-SD-05-05` |

### 9.6 Kapitel 6 – „Das Museum“ (Rang 4, Level 14 bis 34, Sammler-Kette)

Vier Regale voller Wertsachen, danach der ganze Weg mit dem Traggestell ihres Mannes.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-06-01` | Shelf One: Sundays | 14 | 2× Perfume Bottle abgeben; 2× Roll of Silver Coins abgeben; 2× Gold Tooth abgeben; 1× Brass Compass abgeben | 330 Coins, XP XL | `Q-SD-05-05` |
| `Q-SD-06-02` | Shelf Two: Evenings | 18 | 1× Music Box abgeben; 1× Vintage Camera abgeben; 2× War Medal abgeben; 2× Video Tape abgeben | 620 Coins, XP XL | `Q-SD-06-01` |
| `Q-SD-06-03` | Shelf Three: Rich People | 24 | 1× Golden Duck abgeben; 1× Ruby Brooch abgeben; 1× Marble Bust abgeben | 1200 Coins, XP Boss | `Q-SD-06-02` |
| `Q-SD-06-04` | Shelf Four: The Skull | 30 | 1× Gold Bar abgeben; 1× Cut Diamond abgeben; 1× Crystal Skull abgeben | 1500 Coins, XP Boss + 4000, Mule Frame, Titel „Curator“ | `Q-SD-06-03` |
| `Q-SD-06-05` | The Whole Road | 34 | 5 Raids in Folge mit 5+ Kills mit Mule Frame am Körper (Industrial) | 5000 Coins, XP Boss + 4000, Exo Greaves, Titel „Heir of the Road“ | `Q-SD-06-04` |

### 9.7 Kapitel 7 – „Niemand am Steuer“ (Rang 3 bis 4, Level 8 bis 18, Harvest Fields)

Der führerlose Mähdrescher, die falsche Karte ihres Mannes, der Zug ohne Nummer und das Flugzeug. Im Deckel des Steuerkastens steht Lindners Befehl: „Drive until the field is empty.“ In `Q-SD-07-04` bezahlt eine ruhige Stimme im Funk die Abwürfe, dieselbe wie in Akt VI.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-07-01` | Nobody at the Wheel | 8 | `q_combine_box` im Friedhof der Mähdrescher (`h_graveyard`) bergen | 220 Coins, XP L, Scavenger Stim | – |
| `Q-SD-07-02` | Last Dance | 9 | nachts 1 Container auf dem Festplatz (`h_fair`) durchsuchen | 260 Coins, XP L | `Q-SD-07-01` |
| `Q-SD-07-03` | Night Freight | 12 | 3 Container in `h_grain_yard` durchsuchen; nachts mit dem Grain Train extrahieren | 550 Coins, XP XL, Tactical Pack | `Q-SD-07-02` |
| `Q-SD-07-04` | Air Mail | 18 | `h_hangar` 20 s halten; 6 Veteranen oder Champions; mit dem Crop Duster extrahieren | 900 Coins, XP XL, 2× Shadow Stim | `Q-SD-07-03` |

### 9.8 Kapitel 8 – „Ohne Fahrschein“ (Rang 4, Level 12 bis 19, Depot)

Schwarzfahren, Kisten vom fahrenden Zug, die Draisine ihrer Hochzeit. `Q-SD-08-04` schließt den Kreis zu ihrem Mann (`Q-SD-01-02`, `Q-SD-05-05`): Im nächsten Stellwerk saß er. Jede Nacht um 4:10 rief er Konrad an, die Strecke sei frei. In jener Nacht kamen die Leute des Foreman die Treppe herauf, und er lief. Die Taschenuhr blieb schon in `Q-SD-01-02` bei zehn nach vier stehen; das war der Anruf, der nie kam.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-08-01` | No Ticket | 12 | auf der Güterstrecke (`d_freight_line`) 12 s auf einem fahrenden Zug bleiben | 360 Coins, XP L, Scavenger Stim | – |
| `Q-SD-08-02` | Fell Off a Train | 13 | 2 Container auf einem fahrenden Zug durchsuchen | 480 Coins, XP XL | `Q-SD-08-01` |
| `Q-SD-08-03` | The Handcar | 15 | 3 Container in `d_goods_shed` durchsuchen; mit der Handcar extrahieren | 620 Coins, XP XL, Shadow Stim | `Q-SD-08-02` |
| `Q-SD-08-04` | Ten Past Four | 19 | `q_pocket_watch` (ausgegeben) in `d_signal_box` ablegen, 5 s; `d_signal_box` nachts 30 s halten | 600 Coins, XP XL | `Q-SD-08-03`, `Q-SD-05-05`, `Q-MAIN-8-04` |

### 9.9 Kapitel 9 – „Der Wintermarkt“ (Rang 4, Level 18 bis 26, Blackpine Forest)

Elf Jahre hatte sie dort einen Stand, ihr Mann hat die Lichter verkabelt. Auf der Theke stehen noch dreiundsechzig Becher und einer umgedreht, für einen, der später kommt. Am Steinkreis lässt jeder eine Münze, der lebend durch den Wald kommt. Sie bezahlt für alle dreiundsechzig, und eine Münze kommt zurück: Der Vierundsechzigste ist noch nicht durch.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-09-01` | Nobody at the Till | 18 | 5 Container auf dem Wintermarkt (`f_market`) durchsuchen | 600 Coins, XP L, 2× Scavenger Stim | – |
| `Q-SD-09-02` | Let There Be Light | 19 | 1× Car Battery an `f_market_tree` ablegen, 5 s (die Lichter gehen an); `f_carousel` 20 s halten | 700 Coins, XP XL, Music Box | `Q-SD-09-01` |
| `Q-SD-09-03` | The Honest Road | 21 | `f_boathouse` 5 s halten; 2 Container am See (`f_lake`) durchsuchen – alles in einem Raid | 800 Coins, XP XL, Shadow Stim | `Q-SD-09-02` |
| `Q-SD-09-04` | Three Rolls of Silver | 26 | 3× Roll of Silver Coins an `f_stone_circle` ablegen, 5 s; `f_stone_circle` nachts 30 s halten | 650 Coins, XP XL, Ruby Brooch | `Q-SD-09-03`, `Q-MAIN-9-05` |

### 9.10 Kapitel 12 – „Der Ring und der Vogel“ (Rang 4, Level 14 bis 25, Kestrel Quarry)

Die Kapitel 10 und 11 gehören den Runden (10.11). Ein Falke hat ihr beim Baden den Ring gestohlen. Seitdem respektiert sie ihn und will ihn trotzdem kriegen. Dazwischen: Branntwein unter Kies im Kübel, ihr Mann mit Höhenangst im Kübel dahinter und eine Goldader, über die alle lachten, bis einer ein Haus kaufte. Am Ende liegen zwei Ringe im Nest.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-12-01` | Thieves With Feathers | 14 | 2 Falkenverstecke durchsuchen (je Raid liegt eins unter dem kreisenden Falken) | 480 Coins, XP L, 2× Scavenger Stim | – |
| `Q-SD-12-02` | Nothing to Declare | 16 | mit der Seilbahn fahren (`k_ropeway`, 4 s); mit dem Stone Truck extrahieren – alles in einem Raid | 700 Coins, XP XL, Shadow Stim | `Q-SD-12-01` |
| `Q-SD-12-03` | Fool's Gold | 20 | `k_vein` 20 s halten (erst nach der Sprengung erreichbar); 10 Container durchsuchen | 700 Coins, XP XL, Gold Bar | `Q-SD-12-02` |
| `Q-SD-12-04` | The Ring and the Bird | 25 | 4 Falkenverstecke durchsuchen; 8 Veteranen oder Champions; `k_lookout` nachts 30 s halten | 1000 Coins, XP Boss + 2000, Exo Greaves, Gold Ring, Titel „Falconer“ | `Q-SD-12-03`, `Q-MAIN-10-04` |

### 9.11 Kapitel 13 – „Stehplatz“ (Rang 4, Level 17 bis 26, Old Tungelheim)

Die drei Stundentüren von Valentin Uhl haben kein Schlüsselloch, das nimmt sie ihm bis heute übel. Der Tunnel gehörte ihr, nicht auf dem Papier, aber mit Regeln: keine Waffen, keine Namen, und man grüßt den Fahrer. In der Oper hatten sie und ihr Mann nur Stehplätze hinter der Säule, darum sahen sie jede zweimal, einmal links und einmal rechts. Mit der Straßenbahn oben ist sie nie gefahren. Wer die Last Tram fährt, bleibt offen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-13-01` | Opening Hours | 17 | 2 Container hinter den Stundentüren durchsuchen (je Schlag geht eine auf) | 640 Coins, XP L, 2× Scavenger Stim | – |
| `Q-SD-13-02` | Everybody Down Here Is Family | 19 | `t_platform` 10 s halten; über die Last Line extrahieren – alles in einem Raid | 850 Coins, XP XL, Shadow Stim | `Q-SD-13-01` |
| `Q-SD-13-03` | Standing Room | 21 | `t_stage` nachts 20 s halten; 3 Container im Theater (`t_theatre`) | 600 Coins, XP XL, Old Painting | `Q-SD-13-02` |
| `Q-SD-13-04` | Without a Ticket | 26 | `t_tram` 10 s halten; extrahieren nach einer Fahrt mit der Last Tram; 8 Veteranen oder Champions | 1000 Coins, XP Boss + 2000, Jeweled Egg, Cut Diamond, Titel „Fare Dodger“ | `Q-SD-13-03`, `Q-MAIN-11-04` |

### 9.12 Kapitel 14 – „Nichts zu verzollen“ (Rang 4, Level 22 bis 27, Checkpoint Zero)

Vierhundertmal ist sie über diese Grenze gegangen und hat keinen einzigen Stempel im Pass. Albin wusste alles und schrieb „visiting family“ in sein Buch. Im Abschlepphof liegt, was man den Leuten abnahm: „Und wir waren die Verbrecher.“ Den Flicks verkaufte sie vierzig gelbe Regenmäntel zu teuer; daraus wurde der Ballon. Ihre letzte Fahrt endete in der Kapelle drüben, als sie das Fundament gossen. Die Tasche liegt noch hinter dem Altar.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-14-01` | Lost and Found | 22 | `c_impound` 10 s halten; 4 Container in `c_yard` durchsuchen | 900 Coins, XP L, Music Box | `Q-MAIN-4-03` |
| `Q-SD-14-02` | An Honest Stamp | 23 | Mit gestempeltem Visum extrahieren | 880 Coins, XP XL, Gold Ring | `Q-SD-14-01` |
| `Q-SD-14-03` | Forty Yellow Raincoats | 25 | 4× Fabric Roll in `c_kitchen` ablegen, 5 s; `c_chapel` 15 s halten | 900 Coins, XP XL, Ruby Brooch | `Q-SD-14-02` |
| `Q-SD-14-04` | Nothing to Declare | 27 | `c_chapel` nachts 15 s halten; 6 Veteranen oder Champions; nach dem Schritt über die weiße Linie extrahieren | 1500 Coins, XP Boss + 2000, Cut Diamond, Crystal Skull, Titel „Nothing to Declare“ | `Q-SD-14-03`, `Q-MAIN-12-05` |

### 9.13 Kapitel 16 – „Donnerstags um zehn“ (Rang 4, Level 15 bis 24, Rust Harbor)

Kapitel 15 gehört den kleinen Geschichten (10.15). Münzen im Aquariumbecken, die Hochzeitsnacht im Hotel Dry Land mit dem Meer aus Kreide, Uhren in Räucheraalen und die Suche nach der vierten Sardine. Dahinter liegt ihre Schuld: Der Leuchtturmwärter machte jeden Donnerstag um zehn für ihr Boot zehn Minuten das Licht aus. An jenem Donnerstag fuhr es nicht, sie lag mit Zwiebeln auf den Ohren im Bett und vergaß, ihm Bescheid zu geben. Nach dem Buch des Kapitäns weiß sie nicht mehr, ob das schlecht war oder gut.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-16-01` | Forty Years of Wishes | 15 | extrahieren nachdem das große Becken geborsten ist | 520 Coins, XP L, 3× Silver Coins | – |
| `Q-SD-16-02` | Room With a View | 17 | 1× Vinyl Record in `b_hotel` ablegen, 5 s; `b_hotel` 20 s halten nachts | 480 Coins, XP XL, Gold Ring | `Q-SD-16-01` |
| `Q-SD-16-03` | Eel With Filling | 19 | `b_stilts` 10 s halten; 3 Container durchsuchen in `b_village` | 720 Coins, XP XL, Old Watch | `Q-SD-16-02` |
| `Q-SD-16-04` | The Fourth Sardine | 21 | `b_factory` 10 s halten; 4 Container durchsuchen in `b_cannery` | 200 Coins, XP XL, Gold Bar | `Q-SD-16-03` |
| `Q-SD-16-05` | Thursday, Ten O'Clock | 24 | `b_church` 10 s halten nachts; 4 Veteranen oder Champions; extrahieren bei brennendem Leuchtturm – alles in einem Raid | 900 Coins, XP Boss + 2000, Jeweled Egg, Pearl Necklace, Titel „Keeper of the Light“ | `Q-SD-16-04`, `Q-MAIN-13-05` |

## 10. Hauptstory – „Die Dustline“ (14 Akte, 68 Quests)

Die Hauptstory verbindet die vier Händler-Linien mit Mara und den drei Bossen. Der rote Faden: Die Raider sind keine zufälligen Banden. Auf Befehlsblättern mit einem Nietenkopf-Stempel steht eine Hand, die den Scrap Warlord, den Block Captain und alles dahinter führt. Der Läufer folgt den Blättern von Map zu Map bis zur Schmelze. Am Ende entscheidet er, wem die Beute des Foreman nützen soll.

```mermaid
flowchart TD
  A1["Akt I · Ankunft (Tutorial)"] --> A2["Akt II · Die Krone (Valeria, Scrap Warlord)"]
  A2 --> A3["Akt III · Sunset Heights (Suburbs, Block Captain)"]
  A3 --> A4["Akt IV · Die Schmelze (Industrial, The Foreman)"]
  A4 --> A5["Akt V · Die Dustline (Tresor, Wahl)"]
  A5 --> E1["Morgenrot (Quartermaster)"]
  A5 --> E2["Schmiedefeuer (Weapon Dealer)"]
  A5 --> E3["Schildwall (Armor Dealer)"]
  A5 --> E4["Schwarzmarkt (Scrap Dealer)"]
```

Die Akte II bis IV sind im Spiel an die drei Maps gebunden. Die Händler-Quests laufen frei daneben; Mara fragt nach jedem Akt, was die Händler wissen.

### 10.1 Akt I – „Ankunft“ (Tutorial, bestehende Führung)

Das Tutorial gibt es schon (`TutorialDirector`, `CampScript`, `HubGuide`). Die Quests hängen sich nur als Namen und Belohnung dran.

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-1-01` | Erster Atemzug | `EXTRACT` | Den Tutorial-Raid in Valeria überleben und extrahieren | wie das Tutorial |
| `Q-MAIN-1-02` | Ein Dach über dem Kopf | `MULTI` | Camp-Führung bis zum Storage abschließen | wie das Tutorial |
| `Q-MAIN-1-03` | Drei Türen | `MULTI` | Trader Post und zwei weitere Händler bauen, bei drei Händlern Rang 2 erreichen | 200 Coins · 3 Kristalle · Titel „Läufer“ · XP L |

> **Mara (Funk):** „Hey! Dein Truck ist hin, ich hab den Rauch gesehen. Mein Camp ist nicht weit. Nimm unterwegs mit, was du findest. Folge den gelben Pfeilen, ich führe dich.“ *(bestehender Text aus dem Spiel)*

### 10.2 Akt II – „Die Krone“ (Valeria)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-2-01` | Erste Depesche | `FETCH` | `q_foreman_dispatch` in der Zeltkiste im Lager des Scrap Warlord bergen | 150 Coins · XP M |
| `Q-MAIN-2-02` | Der Warlord | `BOSS` | Scrap Warlord besiegen (erster Sieg: Warlord's Crown sicher) | 300 Coins · XP Boss |
| `Q-MAIN-2-03` | Maras Frage | `DIALOG` | Depesche und Krone zu Mara bringen | 5 Kristalle · XP L |

> **Mara (`Q-MAIN-2-03`):** „Ein Nietenkopf als Stempel. Auf jedem Blatt derselbe. Wer immer das schreibt, schickt dem Warlord Befehle wie einem Angestellten. Die Krone gehört an die Wand der Trophäen, hier am Platz. Und frag die Händler. Einer von ihnen hat mehr gesehen, als er sagt.“

### 10.3 Akt III – „Sunset Heights“ (Suburbs)

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-3-01` | Zweite Depesche | `FETCH` | `q_foreman_dispatch` im Schulbüro der Grundschule bergen | 250 Coins · XP L |
| `Q-MAIN-3-02` | Der Captain | `BOSS` | Block Captain besiegen (erster Sieg: Captain's Signet sicher; zählt auch für die Boss-Quests der Händler) | 500 Coins · XP Boss |
| `Q-MAIN-3-03` | Maras Plan | `DIALOG` | Beide Depeschen und das Signet zu Mara bringen | 5 Kristalle · XP L |

> **Mara (`Q-MAIN-3-03`):** „Die Depesche sagt: ‚Alle zehn Tage Ladung zur Schmelze.‘ Die Schmelze liegt in der Industrial Zone, hinter den Lagerhallen. Dort sitzt der, der die Raider zusammenhält. Dort gibt es auch einen Ofen, der nie ausgeht. Geh nicht ohne Rüstung.“

### 10.4 Akt IV – „Die Schmelze“ ([IND])

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-4-01` | Dritte Depesche | `FETCH` | `q_foreman_dispatch` im Stellwerk am Rail Yard bergen | 400 Coins · XP XL |
| `Q-MAIN-4-02` | Drei Schlüssel | `FETCH` | Die Schlüsselkette: `industrial_locker_key` (Werktor-Pförtnerhaus) öffnet die Umkleide (Fabrikhalle), dort liegt die `control_keycard`, sie öffnet den Kontrollraum (Kraftwerk), dort liegt die `smelter_vault_card` | 600 Coins · XP XL |
| `Q-MAIN-4-03` | The Foreman | `BOSS` | The Foreman besiegen (erster Sieg: Foreman's Master Key sicher) | 1000 Coins · 5 Kristalle · XP Boss |

### 10.5 Akt V – „Die Dustline“ ([IND])

| ID | Name | Art | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-5-01` | Der Tresor | `MULTI` | Den Schmelztresor mit `smelter_vault_card` und `foreman_key` öffnen und die Beute bergen | `gold_bar`, `power_core`, `survey_drive` (Itemwert 1730) |
| `Q-MAIN-5-02` | Wem gehört die Beute? | `CHOICE` | Der Läufer entscheidet bei Mara, welcher Händler die Beute des Foreman nutzen darf (Enden in 10.6) | 10 Kristalle · Titel und Kosmetik laut Ende |

> **Mara (`Q-MAIN-5-02`):** „Da liegt, was dem Camp gestohlen wurde, und was der Foreman für sich behielt. Es reicht nicht für alle. Wem soll es zuerst helfen? Du hast jeden von ihnen kennengelernt. Du entscheidest.“

### 10.6 Die vier Enden

Ein Spielstand hat genau ein Ende. Die Wahl ändert Dialoge, Camp-Dekoration und Titel, aber nichts, was Fortschritt sperrt.

| Ende | Händler | Camp-Folge | Titel | Kosmetik / Deko | Flag |
| --- | --- | --- | --- | --- | --- |
| **Morgenrot** | Quartermaster | Im Camp steht ein Lazarett-Zelt, Mara nennt den Quartermaster „unsere Hoffnung“ | „Morgenrot“ | Deko „Infirmary Tent“ | `FLAG_END_QM` |
| **Schmiedefeuer** | Weapon Dealer | Am Stand des Weapon Dealers hängt ein Banner, die Raider im Camp-Zaun sind seltener (nur Dialog) | „Schmiedefeuer“ | Deko „Forge Banner“ | `FLAG_END_WD` |
| **Schildwall** | Armor Dealer | Das Camp bekommt einen Wachturm, der Armor Dealer führt eine Wache | „Schildwall“ | Deko „Watchtower“ | `FLAG_END_AD` |
| **Schwarzmarkt** | Scrap Dealer | Die Dust Caravan hat im Camp einen Platz, der Scrap Dealer zahlt Mara ihre Schuld | „Schwarzmarkt“ | Deko „Caravan Banner“ | `FLAG_END_SD` |

### 10.7 Akt VI – „Die Stimme“ (nach der Wahl, Level 15 bis 30)

Der Ofen ist kalt, aber jemand gibt weiter Befehle: eine ruhige Stimme im Funk, die von Signal Mountain kommt. Mara peilt sie an, packt für den Weg nach Norden, und das Camp repariert heimlich den Truck des Läufers. Der Akt führt auf die gesperrten Maps hin, verlangt sie aber nicht. Die Stimme bleibt ohne Namen und ist keine Dialogfigur.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-6-01` | A Voice at Night | 15 | 2× Walkie-Talkie abgeben; 1× Battery Pack abgeben | 90 Coins, XP L | `Q-MAIN-5-02` |
| `Q-MAIN-6-02` | Three High Places | 17 | `s_church_tower` 15 s halten nachts; `s_school_roof` 15 s halten nachts; `i_control_room` 15 s halten nachts | 800 Coins, XP XL, Shadow Stim | `Q-MAIN-6-01` |
| `Q-MAIN-6-03` | A Road on Paper | 19 | 2× Officer's Map Case abgeben; 1× Geiger Counter abgeben; 3× Rope Coil abgeben | 300 Coins, XP XL | `Q-MAIN-6-02` |
| `Q-MAIN-6-04` | The New Man | 22 | The Foreman besiegen; 8 Veteranen oder Champions (Industrial) | 1800 Coins, XP Boss, 4× Field Ration | `Q-MAIN-6-03` |
| `Q-MAIN-6-05` | Your Truck | 25 | 2× Engine Piston abgeben; 2× Wiring Harness abgeben; 2× Fuel Canister abgeben; 1× Power Core abgeben | 1000 Coins, XP Boss + 4000, Titel „Driver“ | `Q-MAIN-6-04` |
| `Q-MAIN-6-06` | The Long Watch | 30 | 10 Raids mit 8+ Kills nachts (Suburbs/Industrial) | 6000 Coins, XP Boss + 8000, Dustline AR, Titel „Warden of the Dustline“ | `Q-MAIN-6-05` |

### 10.8 Akt VII – „Die letzte Reihe“ (Harvest Fields, Level 7 bis 24)

Ein Nebenakt: Er hängt nur an `Q-MAIN-1-02` und läuft neben den Akten III bis VI her. Er erzählt, wer der Reaper war.

**Die Geschichte des Reapers.** Lindner war der Erntemeister: dünn, höflich, beim Essen immer der Letzte. Jeden Sommer brachte er mit elf Leuten die Ernte ein, Mara buk das Brot dazu. Am letzten Tag kamen die Raider die Straße herunter. Lindner sagte seinen Leuten: „Legt euch in den Weizen, da findet euch keiner.“ Es fand sie auch keiner. Aber die Mähdrescher liefen noch, nach seinem eigenen Programm: fahren, bis das Feld leer ist. Seitdem mäht er selbst weiter und schärft jeden Tag die Klinge. In seinem Buch steht unter dem letzten Tag „Not finished.“ Er versteckt sich dort, wo er die anderen versteckt hat. Die Raider legen ihm Brot hin, damit er sie vorbeilässt. Besiegt man ihn, steht er am nächsten Morgen wieder im Feld: Solange es nicht fertig ist, ist er es auch nicht (so erklärt die Story, dass der Boss wiederkommt). Am Ende bringt der Läufer den Sommer zu Ende, und Mara schreibt „Done“ in das Buch.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-7-01` | Sit Still | 7 | `h_deep_wheat` 15 s halten, im Weizen versteckt; über die County Road extrahieren | 160 Coins, XP L | `Q-MAIN-1-02` |
| `Q-MAIN-7-02` | Twelve Names | 8 | `q_harvest_log` in der roten Scheune (`h_barn`) bergen | 220 Coins, XP L | `Q-MAIN-7-01` |
| `Q-MAIN-7-03` | The Polite Man | 10 | `q_whetstone` in der Kathedrale (`h_cathedral`) bergen | 350 Coins, XP XL | `Q-MAIN-7-02` |
| `Q-MAIN-7-04` | The Reaper | 11 | The Reaper besiegen | 700 Coins, XP Boss | `Q-MAIN-7-03` |
| `Q-MAIN-7-05` | Give It Back | 19 | `q_whetstone` (ausgegeben) auf `h_threshing_floor` ablegen, 5 s; The Reaper nachts besiegen | 1000 Coins, XP Boss | `Q-MAIN-7-04` |
| `Q-MAIN-7-06` | The Last Row | 24 | 5 Raids mit 8+ Kills; 8 Veteranen oder Champions aus dem Weizen; `h_threshing_floor` 15 s im Staubsturm halten | 3000 Coins, XP Boss + 4000, Ridge Carbine, Titel „Harvest Master“ | `Q-MAIN-7-05` |

> **Mara (`Q-MAIN-7-04`):** „Danke. Ich decke heute Abend für zwölf. ... Wie? Wer sagt das? Heute früh? Er mäht? (lange Stille) Dann lasse ich den zwölften Teller stehen.“

**Quest-Orte auf den Harvest Fields** (`quests.places.json`):

| ID | Ort | Punkt | Benutzt von |
| --- | --- | --- | --- |
| `h_farmhouse` | Bauernhaus | (-46, -40) r 5 | `Q-QM-07-01` |
| `h_barn` | rote Scheune | (-36, -26) r 6 | `Q-MAIN-7-02` |
| `h_deep_wheat` | tiefer Weizen | (-18, -6) r 8 | `Q-MAIN-7-01` |
| `h_crop_circle` | Kornkreis | (0, 8) r 5 | `Q-WD-08-01`, `Q-QM-07-03` |
| `h_fair` | Festplatz des Erntefests | (-57, 23) r 5 | `Q-SD-07-02` |
| `h_graveyard` | Friedhof der Mähdrescher | (62, 4) r 8 | `Q-SD-07-01` |
| `h_hangar` | Hangar | (-40, 66) r 6 | `Q-SD-07-04` |
| `h_windmill` | Windmühle | (-74, 52) r 4 | `Q-QM-07-02` |
| `h_cathedral` | Kathedrale (Getreidespeicher) | (6, 58) r 8 | `Q-MAIN-7-03`, `Q-AD-08-02` |
| `h_grain_yard` | Hof um die Kathedrale | (6, 58) 44 x 40 | `Q-AD-08-02`, `Q-SD-07-03` |
| `h_threshing_floor` | Dreschplatz des Reapers | (58, 58) r 10 | `Q-MAIN-7-05`, `Q-MAIN-7-06` |
| `h_exit_road`, `h_exit_train`, `h_exit_plane` | County Road, Grain Train, Crop Duster | (76, -72), (30, 74), (-70, 66), je r 8 | `Q-MAIN-7-01`, `Q-SD-07-03`, `Q-SD-07-04` |
| `h_pivot`, `h_fruit_stand` | Beregnungsarm, Obststand | (46, -46) r 5, (-60, -62) r 4 | `Q-QM-15-03`, `Q-SD-15-03` |

### 10.9 Akt VIII – „The 4:15“ (Depot, Level 12 bis 24)

Ein Nebenakt wie Akt VII: Er hängt nur an `Q-MAIN-1-02`. Er erzählt, warum die Züge noch fahren.

**Die Geschichte des Switchman.** Konrad Ahlers war Stellwerksmeister, genau und freundlich. Einmal hielt er einen Express für einen Igel an und schrieb einen Bericht darüber. In der Nacht, in der Tungelheim geräumt wurde, war der letzte Zug der um 4:15, mit 212 Namen auf der Liste. Um 4:10 rief sonst das nächste Stellwerk an und meldete die Strecke frei. In dieser Nacht blieb das Telefon still. Er musste raten, stellte die Weiche, und der Zug fuhr pünktlich ab, auf das falsche Gleis. Er kam nirgends an. Seitdem hält Konrad die Strecke frei: Alle Züge fahren auf die Minute, damit der eine, der sich verspätet hat, ein offenes Gleis findet. In seinem Buch steht jede Nacht „4:15. Expected.“ Aus der Tafel hat er das Blatt „ARRIVED“ genommen, damit es niemand zu früh einhängt. Mara stand in jener Nacht am Bahnsteig. Nummer 80 auf der Liste ist ihr Name, ihren Platz gab sie einem Mädchen mit einer Katze.

Was mit dem Zug geschah, bleibt offen, ebenso, wer die Loks fährt. Der Boss kommt wieder, weil sein Dienst nicht endet, solange der Zug aussteht. Das Finale löst das leise auf: Der Läufer hängt das Blatt ein, fährt selbst mit dem 4:15 und ist der erste, der ankommt.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-8-01` | On Time | 12 | `d_board` 10 s halten (die Tafel lesen); 1× extrahieren (Depot) | 300 Coins, XP L | `Q-MAIN-1-02` |
| `Q-MAIN-8-02` | Expected | 13 | `q_signal_log` im Stellwerk (`d_signal_box`) bergen | 380 Coins, XP XL | `Q-MAIN-8-01` |
| `Q-MAIN-8-03` | The Missing Flap | 15 | `q_passenger_list` am Bahnsteig (`d_platform`) bergen; `q_arrived_flap` am Ablaufberg-Turm (`d_hump_tower`) bergen | 480 Coins, XP XL | `Q-MAIN-8-02` |
| `Q-MAIN-8-04` | The Switchman | 16 | The Switchman besiegen | 900 Coins, XP Boss | `Q-MAIN-8-03` |
| `Q-MAIN-8-05` | Arrived | 24 | 4 Raids mit 8+ Kills; The Switchman nachts besiegen; `q_arrived_flap` (ausgegeben) an `d_board` ablegen, 5 s; mit dem 4:15 extrahieren | 3200 Coins, XP Boss + 4000, Drumbeat SMG, Titel „Stationmaster“ | `Q-MAIN-8-04` |

> **Mara (`Q-MAIN-8-04`):** „Dann ist es vorbei. Setz dich, ich habe Suppe gekocht. ... (weit weg ein Pfiff) ... Wie spät ist es? (sie sieht nicht auf die Uhr) Nein. Sag es mir nicht. Ich weiß, wie spät es ist.“

**Quest-Orte im Depot** (`quests.places.json`; die drei Orte `d_nordstern`, `d_freight_line` und `d_exit_handcar` kamen zu den zwölf aus dem Entwurf dazu):

| ID | Ort | Punkt | Benutzt von |
| --- | --- | --- | --- |
| `d_goods_shed` | Güterschuppen | (-42, -38) r 6 | `Q-AD-09-01`, `Q-SD-08-03` |
| `d_yard` | Rangierbahnhof | (37, -50) r 8 | `Q-AD-09-02` |
| `d_hump_tower` | Ablaufberg-Turm | (74, -40) r 4 | `Q-MAIN-8-03` |
| `d_signal_box` | Stellwerk | (22, -8) r 4 | `Q-MAIN-8-02`, `Q-AD-09-01`, `Q-SD-08-04` |
| `d_board` | Fallblatt-Tafel | (0, 28) r 5 | `Q-MAIN-8-01`, `Q-MAIN-8-05`, `Q-AD-09-04` |
| `d_platform` | Bahnsteig | (-20, 16) r 4 | `Q-MAIN-8-03`, `Q-AD-09-01` |
| `d_coal_yard` | Kohlenhof | (-64, 28) r 7 | `Q-QM-08-03` |
| `d_water_tower` | Wasserturm | (-74, 44) r 4 | `Q-QM-08-03` |
| `d_dining_car` | Speisewagen des Nordstern | (-34, 66) r 4 | `Q-QM-08-01` |
| `d_sleeper` | Schlafwagen des Nordstern | (-18, 66) r 4 | `Q-QM-08-02` |
| `d_square` | Bahnhofsplatz | (4, 60) r 6 | `Q-WD-09-02` |
| `d_nordstern` | ganzer Nordstern | (-39, 66) 62 x 6 | `Q-QM-08-01` |
| `d_freight_line` | Gütergleis von Rand zu Rand | (0, -20) 176 x 5 | `Q-SD-08-01` |
| `d_exit_handcar` | Ausgang Handcar | (-80, 70) r 8 | `Q-SD-08-03` |
| `d_roundhouse` | Lokschuppen mit Drehscheibe | (52, 46) r 10 | noch frei |

### 10.10 Akt IX – „Vierundsechzig Spuren“ (Blackpine Forest, Level 18 bis 28)

Ein Nebenakt wie VII und VIII: Er hängt nur an `Q-MAIN-1-02`. Er erzählt, wohin die Leute gingen, die im 4:15 keinen Platz bekamen.

**Die Geschichte des Poachers.** Elias Kray war Förster in Blackpine und hat dreißig Winter lang jeden Vermissten gefunden, weil er Spuren lesen konnte. In der Nacht, in der Tungelheim geräumt wurde, schickte Mara die Leute ohne Sitzplatz zu ihm. Er brachte sie durch den Schnee zum Wintermarkt und ging als Letzter, damit niemand zurückbleibt. Dann zählte er: vierundsechzig Spuren hinein, dreiundsechzig Köpfe am Baum. Also ging er wieder hinaus und suchte den, der fehlte. Greta Holm von der Seilbahn konnte nicht länger warten und fuhr alle dreiundsechzig über den Berg. Eine Gondel hinterlässt keine Spur. Als Kray zurückkam, endeten alle Spuren am Baum, und keine führte hinaus. Die vierundsechzigste war seine eigene. Jede Nacht geht er wieder los, und jeden Morgen liegt eine frische Spur mehr im Schnee. Inzwischen hält er jede für ein Tier.

Die Quests geben die Teile einzeln heraus: der Baum, an dem alles endet (9-01), „Sixty-four in, none out“ (9-02), „sixty-three heads“ (9-03), die Becher auf dem Markt (`Q-SD-09-01`), dann das ungenutzte Ticket mit Gretas Zeile (9-05). Alles, was im Wald keine Spur hinterlässt, macht der Läufer vorher selbst: Eis, Schlitten, Gondel. Der Boss kommt wieder, weil er immer als Letzter geht und nachsieht, ob noch jemand draußen ist. Offen bleibt, was die dreiundsechzig hinter dem Berg fanden.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-9-01` | Nobody Came Out | 18 | `f_ranger_house` 10 s halten; `f_market_tree` 10 s halten (die Spuren zu Ende gehen) | 500 Coins, XP L | `Q-MAIN-1-02` |
| `Q-MAIN-9-02` | The Search Book | 19 | `q_search_book` im Försterhaus (`f_ranger_house`) bergen | 550 Coins, XP XL | `Q-MAIN-9-01` |
| `Q-MAIN-9-03` | Good Ice, Bad Ice | 20 | `q_pilot_log` aus dem Flugzeug (`f_plane`) bergen | 750 Coins, XP XL | `Q-MAIN-9-02` |
| `Q-MAIN-9-04` | The Poacher | 21 | The Poacher besiegen | 1200 Coins, XP Boss | `Q-MAIN-9-03` |
| `Q-MAIN-9-05` | What Leaves No Tracks | 23 | `q_gondola_ticket` in der Seilbahnstation (`f_gondola`) bergen; mit der Gondel extrahieren | 900 Coins, XP XL | `Q-MAIN-9-04` |
| `Q-MAIN-9-06` | Number Sixty-Four | 28 | 10 Veteranen oder Champions; The Poacher nachts besiegen; `q_gondola_ticket` (ausgegeben) an `f_lodge` ablegen, 5 s; mit der Gondel extrahieren | 4000 Coins, XP Boss + 4000, Longshot .50, Titel „Last One Out“ | `Q-MAIN-9-05` |

> **Mara (`Q-MAIN-9-06`):** „Heute Morgen war da eine Spur. Schneeschuhe, von der Hütte zur Station. Er stand lange vor der Kabine, und dann ging er wieder hinein. ... Nein, sei nicht traurig. Er hat hinter dich gesehen, Läufer. Er hat nachgesehen, ob noch jemand draußen ist. Er geht als Letzter. Er geht immer als Letzter.“

**Neu im Kanon:** Elias Kray, Greta Holm (Seilbahn, tritt nicht auf), der namenlose Pilot; die Räumung von Tungelheim war im Winter; Mara schickte die Leute ohne Sitzplatz nach Blackpine; Krays Suchhunde; der Marktstand des Scrap Dealers. Der spätere Händler Förster (`FOR`, 3.4) ist ein anderer Mann.

**Quest-Orte im Blackpine Forest** (`quests.places.json`; die letzten vier kamen zu den zwölf aus dem Entwurf dazu, Karussell und Bootshaus haben einen größeren Kreis, weil das Bauwerk ihn sonst ausfüllt):

| ID | Ort | Punkt | Benutzt von |
| --- | --- | --- | --- |
| `f_ranger_house` | Försterhaus | (-58, -62) r 5 | `Q-MAIN-9-01`, `Q-MAIN-9-02` |
| `f_market_tree` | großer Baum auf dem Markt | (0, -48) r 7 | `Q-MAIN-9-01`, `Q-SD-09-02` |
| `f_carousel` | Karussell | (-14, -54) r 6 | `Q-SD-09-02` |
| `f_sawmill` | Sägehalle | (54, -54) r 6 | `Q-AD-10-03` |
| `f_camp` | Jägerlager | (18, 12) r 6 | `Q-QM-09-01`, `Q-AD-10-01` |
| `f_plane` | Flugzeug im Eis | (-42, 20) r 5 | `Q-MAIN-9-03` |
| `f_boathouse` | Bootshaus | (-14, 24) r 7 | `Q-SD-09-03` |
| `f_gondola` | Seilbahnstation | (68, -4) r 5 | `Q-MAIN-9-05` |
| `f_stone_circle` | Steinkreis | (-4, 66) r 6 | `Q-AD-10-01`, `Q-SD-09-04` |
| `f_wolf_den` | Wolfshöhle | (-62, 66) r 6 | `Q-QM-09-02` |
| `f_lodge` | Lichtung vor der Jagdhütte | (56, 58) r 10 | `Q-MAIN-9-06`, `Q-AD-10-04` |
| `f_sled_start` | oberes Ende der Rodelbahn | (30, 64) r 4 | `Q-AD-10-01` |
| `f_market` | ganzer Wintermarkt | (0, -48) 40 x 36 | `Q-SD-09-01` |
| `f_lake` | See mit Ufer | (-42, 20) 62 x 44 | `Q-WD-10-02`, `Q-SD-09-03` |
| `f_sawmill_yard` | Hof des Sägewerks | (54, -54) 44 x 36 | `Q-AD-10-03` |
| `f_exit_flare` | Ausgang Ranger Flare | (-80, 80) r 8 | `Q-QM-09-03` |

### 10.11 Runden: Quests quer über alle Karten (31 Quests)

Daten: `Resources/Quests/quests.rounds.json`. Jede Karte hat normale Aufträge, ein paar ausgefallene und mindestens einen mit einem richtig großen Preis (Test `EveryMap_HasQuestsWithAPrize`).

**„Die letzte Runde“ (Scrap Dealer).** Emmerich war der Postbote, gelbes Fahrrad, furchtbarer Sänger. Am Tag der Räumung ließ er seine Tasche da: „Back on Monday.“ Sechs Briefe stecken noch darin (`q_letter`), einer für jede Karte. Der letzte führt hinauf nach Blackpine.

| ID | Name | Karte | Level | Belohnung | Voraussetzung |
| --- | --- | --- | --- | --- | --- |
| `Q-SD-11-01` | Back on Monday | `valeria` | 3 | 140 Coins, XP M, 3x `bandage` | – |
| `Q-SD-11-02` | To the Top Floor | `suburbs` | 6 | 420 Coins, XP L, `scav_stim` | – |
| `Q-SD-11-03` | To the Gentleman in the Wheat | `fields` | 9 | 420 Coins, XP L, `focus_stim` | – |
| `Q-SD-11-04` | Locker Seventeen | `industrial` | 13 | 1100 Coins, XP XL, `gold_bar` | – |
| `Q-SD-11-05` | Carriage Three, Seat Forty | `depot` | 16 | 600 Coins, XP XL, `silver_coins` | – |
| `Q-SD-11-06` | The Last Letter | `forest` | 26 | 3000 Coins, XP Boss, `mule_frame`, `gold_bar`, Titel „Last Postman“ | – |

**Die großen Preise.** Schwer, mit Titel und einem Stück, das man sonst kaum bekommt.

| ID | Name | Karte | Level | Belohnung | Voraussetzung |
| --- | --- | --- | --- | --- | --- |
| `Q-WD-11-03` | Three Men, One Shift | `industrial` | 24 | 1000 Coins, XP Boss, `rivet_cannon`, Titel „Shift Killer“ | – |
| `Q-SD-07-05` | First Prize | `fields` | 23 | 1600 Coins, XP Boss, `exo_greaves`, Titel „First Prize“ | – |
| `Q-AD-09-05` | The Whole Timetable | `depot` | 23 | 550 Coins, XP Boss, `juggernaut_boots`, Titel „Right on Time“ | – |
| `Q-AD-10-06` | The Coldest Night | `forest` | 28 | 2200 Coins, XP Boss, `juggernaut_helm`, Titel „Winterproof“ | – |

**Aufträge zwischendurch.**

| ID | Name | Karte | Level | Belohnung | Voraussetzung |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-10-01` | Metal Fever | `industrial` | 11 | 700 Coins, XP XL, 2x `trauma_kit` | – |
| `Q-QM-10-02` | Night Air | `industrial` | 16 | 900 Coins, XP XL, `iron_stim` | – |
| `Q-WD-11-01` | After-Work Beer | `industrial` | 11 | 1200 Coins, XP XL, 60x `ammo_pistol_hp` | – |
| `Q-WD-11-02` | Hot Metal | `industrial` | 18 | 1000 Coins, XP XL, `plasma_rifle` | – |
| `Q-AD-11-01` | Hard Hat Area | `industrial` | 11 | 1400 Coins, XP XL, `composite_plate` | – |
| `Q-AD-11-02` | Clock In, Clock Out | `industrial` | 17 | 1500 Coins, XP XL, `assault_rig` | – |
| `Q-SD-10-01` | Pay Day Never Came | `industrial` | 12 | 700 Coins, XP XL, `gold_bar` | – |
| `Q-SD-10-02` | The Boss's Chair | `industrial` | 19 | 700 Coins, XP XL, `jeweled_egg` | – |
| `Q-AD-08-05` | Weeding | `fields` | 11 | 1100 Coins, XP XL, 60x `ammo_rifle_ap` | – |
| `Q-QM-07-04` | Doctor's Orders: Nothing | `fields` | 13 | 450 Coins, XP XL, 2x `focus_stim` | – |
| `Q-WD-08-04` | High Noon at the Windmill | `fields` | 18 | 600 Coins, XP XL, `battle_rifle` | – |
| `Q-WD-09-04` | Closing the Buffet | `depot` | 13 | 900 Coins, XP XL, 120x `ammo_rifle` | – |
| `Q-QM-08-05` | Do Not Lean Out | `depot` | 16 | 500 Coins, XP XL, `shadow_stim` | – |
| `Q-SD-08-05` | A Table for One | `depot` | 18 | 300 Coins, XP XL, `gold_bar` | – |
| `Q-AD-10-05` | Shovel Duty | `forest` | 19 | 1800 Coins, XP XL, `night_ops_helmet` | – |
| `Q-WD-10-04` | Shaken, Not Spilled | `forest` | 22 | 700 Coins, XP XL, 4x `shock_grenade` | – |
| `Q-SD-09-05` | Silent Night | `forest` | 24 | 900 Coins, XP XL, `cut_diamond` | – |
| `Q-AD-12-01` | Hide and Seek | `valeria` | 7 | 180 Coins, XP L, `scav_stim` | – |
| `Q-WD-12-01` | The King Is Dead, Again | `valeria` | 8 | 500 Coins, XP Boss, `hunting_rifle` | – |
| `Q-QM-11-01` | House Calls | `suburbs` | 6 | 600 Coins, XP L, 3x `healing_salve` | – |
| `Q-WD-12-02` | Noise Complaint | `suburbs` | 14 | 1300 Coins, XP Boss, `breacher` | – |

### 10.12 Akt X – „Entwarnung“ (Kestrel Quarry, Level 14 bis 26)

Ein Nebenakt wie VII bis IX: Er hängt nur an `Q-MAIN-1-02`. Er erzählt, warum einer jeden warnt, den er umbringen will. Daten: `Resources/Quests/quests.quarry.json`.

**Die Geschichte des Powderman.** Anton Rieker war Sprengmeister, sein Bruder Jonas Steinmetz. Vor jeder Sprengung das Horn, dann zählen, dann feuern, und jede bekam eine Zeile im Buch. Bei Nummer 2207 war die Sirene tot. Er zündete trotzdem, weil der Plan es sagte. Jonas stand noch in der Grube. Der Knall nahm Anton das Gehör, und seitdem fehlt das Horn in keiner Zeile mehr. In der Nacht der Räumung heulten in Tungelheim eine Stunde lang die Sirenen. Er hörte sie nicht. Für ihn ist die Schicht nie zu Ende gegangen.

Die Quests geben die Teile einzeln heraus: ein Horn, das jemand gelernt hat (10-01); die Zeile 2207 und darunter nur „Jonas.“ (10-02); die Skizze auf der Speisekarte: Den Falken haute Jonas in seinen Mittagspausen, für Antons vierzigsten Geburtstag, „der Einzige, der aufsieht, wenn sie fliegen“ (10-03); „Jonas. Shift’s over.“ (10-04); der Räumungsbefehl, noch versiegelt: „Achtet auf die Sirenen“, in Maras eigener Schrift, an einen Mann, von dem sie wusste, dass er taub ist (10-05). Am Ende schreibt sie ihm auf die Rückseite, groß, damit es niemand hören muss, und der Läufer legt es an die Statue.

Der Boss kommt wieder, weil er jeden Morgen zur Frühschicht geht. Aber seit dem Finale bläst er um fünf ein einziges langes Mal: Entwarnung. Er geht jetzt nach Hause.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-10-01` | Three Times the Horn | 14 | `k_weigh` 10 s halten; extrahieren, wenn mindestens ein Weg freigesprengt ist | 380 Coins, XP L | `Q-MAIN-1-02` |
| `Q-MAIN-10-02` | Number 2207 | 15 | `q_blast_log` auf dem Bohrfeld (`k_drill`) bergen | 450 Coins, XP XL | `Q-MAIN-10-01` |
| `Q-MAIN-10-03` | On the Back of the Menu | 16 | `q_falcon_sketch` in der Kantine (`k_canteen`) bergen; `k_statue` 15 s halten | 520 Coins, XP XL | `Q-MAIN-10-02` |
| `Q-MAIN-10-04` | The Powderman | 18 | The Powderman besiegen | 1000 Coins, XP Boss | `Q-MAIN-10-03` |
| `Q-MAIN-10-05` | Listen for the Sirens | 21 | `q_evac_order` an der Bergstation (`k_cable`) bergen; `k_lookout` 15 s halten | 750 Coins, XP XL | `Q-MAIN-10-04` |
| `Q-MAIN-10-06` | All Clear | 26 | 10 Veteranen oder Champions; The Powderman nachts besiegen; `q_evac_order` (ausgegeben) an `k_statue` ablegen, 5 s; über den Rim Trail extrahieren | 3600 Coins, XP Boss + 4000, Harvester LMG, Titel „All Clear“ | `Q-MAIN-10-05` |

> **Mara (`Q-MAIN-10-05`):** „Noch versiegelt. ... ‚Räumt das Gelände bis Mitternacht. Achtet auf die Sirenen.‘ Das ist meine Schrift. Vierzig davon habe ich am Küchentisch geschrieben. Und einen an Anton Rieker, der seit Nummer 2207 nichts mehr hört. Alle wussten das. Ich wusste das. Ich habe geschrieben: Achtet auf die Sirenen.“

**Neu im Kanon:** Anton und Jonas Rieker; Mara schrieb die Räumungsbefehle; der Armor Dealer unterschrieb die Prüfung der Sirene am Schreibtisch (`Q-AD-13-05`); der Quartermaster hat Anton einmal untersucht (`Q-QM-12-02`, `Q-QM-12-04`).

**Große Preise:** vier Quests mit Titel, nämlich `Q-MAIN-10-06`, `Q-WD-13-05`, `Q-AD-13-05` und `Q-SD-12-04`.

**Quest-Orte im Steinbruch** (`quests.places.json`; die ersten zwölf stehen im Entwurf):

| ID | Ort | Punkt (x; z) | Ebene | Benutzt von |
| --- | --- | --- | --- | --- |
| `k_weigh` | Waage an der Zufahrt | (-66; -64) r 5 | 0 | `Q-MAIN-10-01` |
| `k_jetty` | Steg am Badeplatz | (-34; -42) r 4 | 0 | `Q-QM-12-01` |
| `k_wheel` | Schaufelradbagger | (-4; -22) r 6 | 0 | `Q-AD-13-01` |
| `k_garage` | Werkstatthalle | (4; -66) r 6 | 0 | `Q-AD-16-05` |
| `k_crusher` | Brecher | (60; -56) r 5 | 0 | noch frei |
| `k_drill` | Bohrfeld | (-34; 34) r 5 | 1 | `Q-MAIN-10-02`, `Q-QM-12-02`, `Q-AD-13-01`, `Q-AD-13-05` |
| `k_statue` | Falkenstatue | (34; 4) r 6 | 1 | `Q-MAIN-10-03`, `Q-MAIN-10-06`, `Q-QM-12-04` |
| `k_vein` | Schlucht mit der Goldader | (11; 51) r 5 | 1 | `Q-SD-12-03` |
| `k_cable` | Bergstation der Seilbahn | (-66; 60) r 5 | 2 | `Q-MAIN-10-05`, `Q-AD-13-01` |
| `k_canteen` | Kantine | (-10; 68) r 6 | 2 | `Q-MAIN-10-03`, `Q-QM-12-03` |
| `k_magazine` | Pulvermagazin | (68; 66) r 9 | 2 | `Q-WD-16-05` |
| `k_lookout` | Aussichtspunkt | (56; 10) r 4 | 2 | `Q-MAIN-10-05`, `Q-SD-12-04` |
| `k_jaws` | Backen des Brechers mit Bandende | (56,5; -56) 7 x 5 | 0 | `Q-AD-13-03` |
| `k_north_wall` | Fuß der Nordwand, Landeplatz der losen Blöcke | (-17; 11) 82 x 18 | 0 | `Q-WD-13-03` |
| `k_rim` | ganze nördliche Kante | (0; 67) 176 x 42 | 2 | `Q-AD-13-02` |
| `k_ropeway` | oberer Teil der Seilbahn | (-62; 58) r 40 | 2 | `Q-SD-12-02` |
| `k_exit_truck` | Ausgang Stone Truck | (76; -80) r 8 | 0 | `Q-SD-12-02` |
| `k_exit_rim` | Ausgang Rim Trail | (-82; 80) r 8 | 2 | `Q-MAIN-10-06`, `Q-AD-13-05` |
| `k_cache_1` bis `k_cache_6` | die sechs möglichen Falkenverstecke (`QuarryLayout.FalconCaches`) | je r 3 | 0 bis 2 | `Q-SD-12-01`, `Q-SD-12-04` |

### 10.13 Akt XI – „In einer Stunde zurück“ (Old Tungelheim, Level 17 bis 26)

Ein Nebenakt wie VII bis X: Er hängt nur an `Q-MAIN-1-02`. Er erzählt, warum eine Uhr schlägt, die jeden Abend jemand aufziehen muss, in einer Stadt, in der niemand mehr wohnt. Daten: `Resources/Quests/quests.oldtown.json`.

**Die Geschichte von The Bullnuss.** Bruno Nussbaum war Kraftmensch auf dem Jahrmarkt und das übrige Jahr Türsteher am Rathaus. Mit dem bronzenen Stierhelm vom Stadtfest knackte er Walnüsse in der Armbeuge. Die Kinder nannten ihn „Bullnuss“, der Drucker Ferdinand Blei druckte es aus Versehen zweihundertmal aufs Plakat, und Bruno kaufte alle. In der Nacht der Räumung ging der Bürgermeister mit zwei Koffern an ihm vorbei: „Halt die Tür, Bruno. In einer Stunde bin ich zurück.“ Welche Stunde, sagte er nicht. Seitdem zieht Bruno jeden Abend um sechs die Rathausuhr auf, mit sechs großen Umdrehungen statt Uhls vierzig kleinen, damit der Bürgermeister die richtige Zeit findet. Und bei jedem Schlag denkt er: jetzt.

**Was er nicht weiß.** Der Bäcker Hannes Semmel blieb in jener Nacht, weil der Teig schon ging. Um fünf brachte er Bruno wie immer zwei Brötchen und bekam die Seite der Nacht zum Anheizen. Er hat sie nie verbrannt. Darauf steht: vierzehn mit Gewehren, nicht auf der Liste; vierzig, nicht auf der Liste; 4:15, Zug, pünktlich; 4:30, sie gehen heim. Hinter dieser Tür beginnt die Straße zum Bahnhof. Deshalb kam niemand den Leuten am Bahnsteig nach (10.9). Bruno hat die Tür nicht für den Bürgermeister gehalten, sondern für alle.

**Der Bürgermeister** bleibt ohne Namen. Er fuhr im ersten Wagen durchs Stadttor, kam nach zehn Minuten zu Fuß zurück, ging an der Rathausstraße vorbei in den Tunnel und gab den Schmugglern seine Amtskette für einen Platz auf einem Karren. Sie ist nur vergoldet. Was aus ihm wurde, bleibt offen.

Die Quests geben die Teile einzeln heraus: eine Uhr, die jemand aufzieht (11-01); sechs große Umdrehungen (11-02); das Plakat (11-03); „Tell him I held the door“ (11-04); die Seite und die Kette (11-05). Im Finale löst das Camp die Sache auf seine Art: Bruno wartet auf den Bürgermeister, also wird einer gewählt. Elf Stimmen für den Läufer, zwei für den Hund. Der Läufer hängt die Kette an die Tür und sagt Entschuldigung für die Verspätung.

Der Boss kommt wieder, weil er seine Tür mag und jeden hinauswirft, das ist sein Beruf. Aber seit dem Finale geht er um sechs nach Hause, und hinter der Bäckerei brennt wieder Licht.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-11-01` | What Time Is It? | 17 | `t_fountain` 10 s halten; extrahieren, nachdem die Uhr geschlagen hat | 460 Coins, XP L | `Q-MAIN-1-02` |
| `Q-MAIN-11-02` | Six Big Turns | 18 | `q_clock_roll` beim Uhrmacher (`t_clockmaker`) bergen | 520 Coins, XP XL | `Q-MAIN-11-01` |
| `Q-MAIN-11-03` | In Big Letters | 19 | `t_printer` 15 s halten; `t_stage` 10 s halten | 580 Coins, XP XL | `Q-MAIN-11-02` |
| `Q-MAIN-11-04` | The Bullnuss | 20 | The Bullnuss besiegen | 1100 Coins, XP Boss | `Q-MAIN-11-03` |
| `Q-MAIN-11-05` | Not on the List | 23 | `q_door_page` in der Bäckerei (`t_bakery`) bergen; `q_mayor_chain` am Bahnsteig im Tunnel (`t_platform`) bergen | 850 Coins, XP XL | `Q-MAIN-11-04` |
| `Q-MAIN-11-06` | Back in an Hour | 26 | 8 Veteranen oder Champions; The Bullnuss nachts besiegen; `q_mayor_chain` (ausgegeben) in `t_hall` ablegen, 5 s; durch das City Gate extrahieren | 3800 Coins, XP Boss + 4000, Tesla Scatter, Titel „The Mayor“ | `Q-MAIN-11-05` |

> **Mara (`Q-MAIN-11-06`):** „Heute Nacht war Licht in der kleinen Wohnung hinter der Bäckerei. Das ist seine. ... Ja, heute früh stand er wieder an der Tür. Natürlich, er mag diese Tür. Aber in der Bäckerei hängt eine neue Seite am Nagel. Ganz oben: ‚Bürgermeister. Zurück.‘ Und darunter: ‚Bisschen spät.‘“

**Die Uhr ruft niemanden.** Kein Text darf andeuten, dass mit dem Schlag oder später im Raid Gegner kommen. Sie übertönt 14 Sekunden lang jeden Lärm und öffnet je Schlag eine Stundentür. Mara sagt es in `Q-MAIN-11-01`, der Armor Dealer in `Q-AD-14-02`. Kill-Ziele bleiben deshalb klein (24 bis 28 Gegner je Raid) und zählen über mehrere Raids.

**Neu im Kanon:** Bruno Nussbaum; der namenlose Bürgermeister (er steckte dem Armor Dealer die Marke an, `Q-AD-01-01`); die Leute aus den Häusern, die nicht auftreten: Valentin Uhl (Uhrmacher), Ferdinand Blei (Drucker), Hannes Semmel (Bäcker), Adele Finck (Puppendoktorin), Agnes Lenz (Apothekerin), Rosalie Tauber (Tauben). Der Glöckner aus `Q-SD-11-02` gehört zum Kirchturm in den Suburbs, nicht zur Rathausuhr. Der Name des Bosses wird immer „The Bullnuss“ geschrieben.

**Große Preise:** vier Quests mit Titel, nämlich `Q-MAIN-11-06`, `Q-WD-14-05`, `Q-AD-14-05` und `Q-SD-13-04`.

**Quest-Orte in Old Tungelheim** (`quests.places.json`; die ersten zwölf stehen im Entwurf):

| ID | Ort | Punkt (x; z) | Ebene | Benutzt von |
| --- | --- | --- | --- | --- |
| `t_gate` | Stadttor | (-66; -64) r 6 | 0 | `Q-AD-14-05` |
| `t_fountain` | Brunnen mit dem bronzenen Stier | (0; 12) r 5 | 0 | `Q-MAIN-11-01`, `Q-QM-13-03` |
| `t_bakery` | Bäckerei von Hannes Semmel (w2) | (-45; 11) r 6 | 0 | `Q-MAIN-11-05`, `Q-AD-14-01` |
| `t_dolls` | Wohnung der Puppendoktorin Adele Finck (nw1) | (-63; 35) r 6 | 1 | `Q-QM-13-02`, `Q-AD-14-01` |
| `t_pigeons` | Taubenschläge von Rosalie Tauber (w3) | (-28; 11) r 6 | 2 | `Q-AD-14-03` |
| `t_clockmaker` | Laden des Uhrmachers Valentin Uhl (e2) | (45; 11) r 6 | 0 | `Q-MAIN-11-02` |
| `t_printer` | Wohnung des Druckers Ferdinand Blei (ne3) | (63; 35) r 6 | 1 | `Q-MAIN-11-03` |
| `t_garden` | Kräutergarten der Apothekerin Agnes Lenz (ne1) | (28; 35) r 6 | 2 | `Q-QM-13-01`, `Q-AD-14-01` |
| `t_tram` | stehende Tram, Linie 4 | (-8; -30) r 5 | 0 | `Q-SD-13-04` |
| `t_stage` | Bühne des Theaters | (56; -59) r 6 | 0 | `Q-MAIN-11-03`, `Q-SD-13-03` |
| `t_platform` | Bahnsteig im Tunnel | (-20; -132) r 6 | 0 | `Q-MAIN-11-05`, `Q-SD-13-02` |
| `t_hall` | Ratssaal | (0; 60) r 10 | 0 | `Q-MAIN-11-06`, `Q-QM-13-04` |
| `t_linden` | ganze Weststadt, alle Ebenen | (-46; 11) 48 x 62 | 0 | `Q-AD-14-02` |
| `t_tunnel` | ganzer Tunnel | (0; -140) 128 x 24 | 0 | `Q-WD-14-03` |
| `t_theatre` | ganzes Theater | (50; -59) 32 x 26 | 0 | `Q-SD-13-03` |
| `t_exit_gate` | Ausgang City Gate | (-76; -74) r 8 | 0 | `Q-MAIN-11-06`, `Q-AD-14-05` |
| `t_exit_line` | Ausgang Last Line | (58; -140) r 8 | 0 | `Q-SD-13-02` |
| `t_exit_rope` | Ausgang Tower Rope | (-23; 31) r 8 | 2 | `Q-WD-14-04` |
| `t_hour_1` | Stundentür am Uhrturm | (-26; 48) r 3 | 0 | `Q-SD-13-01` |
| `t_hour_2` | Stundentür am Theater | (30; -43) r 3 | 0 | `Q-SD-13-01` |
| `t_hour_3` | Stundentür an der Tramstraße | (-60; -42) r 3 | 0 | `Q-SD-13-01` |

### 10.14 Akt XII – „Drei Tage“ (Checkpoint Zero, Level 22 bis 28)

Er öffnet mit der Map nach `Q-MAIN-4-03` (The Foreman). Er erzählt vom Warten auf eine Erlaubnis, die niemand mehr geben musste. Daten: `Resources/Quests/quests.checkpoint.json`.

**Die Geschichte.** Früher standen dort zwei Hütten und eine Brücke mit einer weißen Linie. Der Grenzer Albin Zoller kannte alle beim Namen und schrieb jeden Übertritt in ein Buch, auch den der grauen Katze. Dann kam der Befehl: drei Tage geschlossen, Nummern statt Namen. Er kam als Tonband, mit einer ruhigen Stimme wie beim Wetterbericht, und mit dem Zettel: „Play every day at seven, until you hear from us.“ Also spielte man es jeden Morgen, und jeden Morgen waren es wieder drei Tage. Nach dem Datum auf dem Etikett war es am vierten Tag vorbei. **Die Grenze war die ganze Zeit offen.** Alle warteten, dass ein anderer etwas sagt. Um die drei Tage herum wuchs über ein Jahr die Mauer aus dem Stein der Kestrel Quarry (`Q-AD-13-04`). In der Nacht der Räumung stellten sich die Autos aus Tungelheim hinten an.

**Die Leute.** Sie treten nicht auf, man erfährt von ihnen aus Texten und Fundstücken:

- **Albin Zoller**, Grenzer. Nach „numbers, no names“ schrieb er nur noch: „I will not manage that.“
- **Ida Kreider**, Lehrerin im Schulbus: 26 Kinder aus drei Ländern, vierhundert Tage Klassenbuch, jede Stunde beginnt mit der Durchsage.
- **Gustav Reiher**, verkaufte früher Fahrkarten und gab die Wartenummern aus. „Wer eine Nummer hat, schläft besser.“ Die Anzeige kam nie über null.
- **Toni Krume**, Bäcker im Laster, Lehrling von Hannes Semmel (10.13).
- **Familie Flick**, Eltern und vier Kinder, nähte aus Bettlaken und vierzig gelben Regenmänteln einen Ballon. Sie sind drüben angekommen.
- **Hedwig und Oskar Decker** deckten auf der anderen Seite jeden Morgen die Tische. Eines Tages gingen sie hinüber, um zu sehen, wo alle bleiben. Gustav gab ihnen 318 und 319.

**Mara** hatte Nummer 317. Sie sagte den Deckers: nur drei Tage. Am neunzehnten Tag drehte sie um, wegen der Kinder. Wo sie Wasser fand, machte sie Feuer, und das ist das Camp. Ob die Deckers wieder zu Hause sind, bleibt offen: Die Tassen sind sauber, und im Gästehaus sind die Betten gemacht.

**Die zwei Stimmen.** Die ruhige auf dem Band ist die Stimme aus Akt VI (10.7). Sie bleibt namenlos und wird hier nur beschrieben, nicht aufgelöst. Die müde im Lautsprecher („THE BORDER IS OPEN FOR SIXTY SECONDS“) ist Albin. Er sitzt irgendwo in der Mauer und drückt den Knopf, wenn er es nicht mehr aushält. Im Finale antwortet er Mara mit ihrem Namen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-12-01` | For Three Days | 22 | `c_queue` 10 s halten; extrahieren | 620 Coins, XP L | `Q-MAIN-4-03` |
| `Q-MAIN-12-02` | Now Serving Zero | 22 | `q_class_register` in `c_school` bergen | 720 Coins, XP XL | `Q-MAIN-12-01` |
| `Q-MAIN-12-03` | He Knew Everybody | 23 | `q_name_book` in `c_hall` bergen; `c_line` 10 s halten | 800 Coins, XP XL | `Q-MAIN-12-02` |
| `Q-MAIN-12-04` | The Morning Tape | 24 | `q_morning_tape` in `c_signals` bergen; `c_eye` 10 s halten | 1000 Coins, XP XL | `Q-MAIN-12-03` |
| `Q-MAIN-12-05` | The Other Side | 25 | `c_cafe` 15 s halten; durch das Border House mit gestempeltem Visum extrahieren | 1200 Coins, XP XL | `Q-MAIN-12-04` |
| `Q-MAIN-12-06` | Further Notice | 28 | 8 Veteranen oder Champions; `q_morning_tape` (ausgegeben) in `c_signals` ablegen, 5 s; durch das Border House nach dem Schritt über die weiße Linie extrahieren | 4000 Coins, XP Boss + 4000, Plasma Rifle, Titel „Number One“ | `Q-MAIN-12-05` |
| `Q-MAIN-12-07` | Paulingo | 26 | Paulingo besiegen | 1400 Coins, XP Boss | `Q-MAIN-12-05` |

> **Mara (`Q-MAIN-12-06`):** „Sieben Uhr. Komm, setz dich, hör zu. ... ‚Guten Morgen. Hier ist Mara, Nummer 317. Die Grenze ist offen. Sie war die ganze Zeit offen. Bitte fahrt langsam, da sind Kinder.‘ (es knistert lange, dann sagt eine müde Stimme: ‚Guten Morgen, Mara. Geh nur.‘)“

**Die Geschichte von Paulingo** (Vorgabe von Orhan, 23.12.2026; der Name wird immer genau so geschrieben, ohne „The“). Er hat die Bank von Tungelheim ausgeraubt und wollte mit dem Sack über die Grenze. **Er stand als Einziger nicht in der Schlange.** Drüben wollte er reich sein. Aber dort war alles umsonst: der Kuchen, das Bett, die Musik am Sonntag. Er hielt Hedwig Decker die Flinte hin, und sie fragte: „Mit Sahne?“ Das hat er nicht verkraftet. Seitdem sitzt er auf dem runden Festplatz und wirft Feuer: ein Räuber in einem Dorf, in dem es nichts zu rauben gibt. Unter der Maske ist ein ganz gewöhnliches Gesicht. „Heh. I just wanted across.“ Er kommt wieder, weil er sonst nichts zu tun hat.

Man hört früh von ihm: Am Rand von Idas Klassenbuch rennt ein Mann in Schwarz am Schulbus vorbei, und die Kinder zeigen ihm das Ende der Schlange (`Q-MAIN-12-02`). Im kaputten Fenster des Cafés hängt ein zweiter Zettel: „To the gentleman in the mask: it is free. It was free yesterday too. Please use the door.“ (`Q-MAIN-12-05`). Seine Rufe („This round's on me!“, „Last call!“) hat er aus der Kneipe des Weapon Dealers, wo er nach einer Runde für einundvierzig Leute durchs Klofenster verschwand (`Q-WD-15-06`).

`Q-MAIN-12-07` ist ein Abzweig nach `Q-MAIN-12-05`. Das Finale (`Q-MAIN-12-06`) hängt nicht daran, der Akt lässt sich auch ohne Sieg über ihn beenden.

**Der Alarm ruft niemanden.** Kein Text darf andeuten, dass später im Raid Gegner kommen. Es sind 20 bis 28, alle von Anfang an da. Einzige Ausnahme, von Orhan gewünscht: Im Kampf pfeift Paulingo seine kleinen Maskierten herbei. Sie bleiben auf dem Platz und fliehen, wenn er fällt. Kill-Ziele bleiben bei höchstens acht und zählen über mehrere Raids, in Aufträgen für einen Raid bei höchstens sechs. Ereignisse sind gewürfelt (drei von sechs), darum verlangt keine Quest eines.

**Neu im Kanon:** die Leute oben; Paulingo und der Bankraub in Tungelheim; Maras Nummer 317 und wie das Camp entstand; die Sperre begann über ein Jahr vor der Räumung; der Türsteher des Weapon Dealers ging zur Grenze (er bleibt namenlos und ist nicht Bruno Nussbaum); die vierhundert Übertritte des Scrap Dealers.

**Große Preise:** sechs Quests, nämlich `Q-MAIN-12-06`, `Q-WD-15-05`, `Q-WD-15-06`, `Q-AD-15-05` und `Q-SD-14-04` mit Titel, dazu `Q-WD-15-03` mit dem Ridge DMR.

**Quest-Orte in Checkpoint Zero** (`quests.places.json`; die ersten dreizehn stehen im Entwurf):

| ID | Ort | Punkt (x; z) | Ebene | Benutzt von |
| --- | --- | --- | --- | --- |
| `c_queue` | die Schlange, zwischen den Autos | (-104; 0) r 6 | 0 | `Q-MAIN-12-01` |
| `c_school` | Schule im Schulbus von Ida Kreider | (-112; 62) r 6 | 0 | `Q-MAIN-12-02`, `Q-QM-14-02` |
| `c_kitchen` | Feldküche in der Wartestadt, daneben nähten die Flicks | (-94; 36) r 6 | 0 | `Q-QM-14-01`, `Q-SD-14-03` |
| `c_hall` | Zollhalle | (-56; 40) r 7 | 0 | `Q-MAIN-12-03`, `Q-AD-15-04` |
| `c_impound` | Gepäckkarussell im Abschlepphof | (-61; -49) r 7 | 0 | `Q-SD-14-01` |
| `c_cells` | Zellen in der Mauer | (-23; 48) r 6 | 1 | `Q-AD-15-01` |
| `c_signals` | Funkraum in der Mauer | (-23; 70) r 6 | 1 | `Q-MAIN-12-04`, `Q-MAIN-12-06`, `Q-AD-15-01` |
| `c_walk` | Wehrgang | (-23; -28) r 6 | 2 | `Q-AD-15-01`, `Q-AD-15-05` |
| `c_tank` | altes Panzerwrack im Mohn, im Rohr nisten Rotschwänze | (12; -46) r 5 | 0 | `Q-WD-15-03` |
| `c_eye` | The Eye, der runde Turm | (20; 46) r 6 | 1 | `Q-MAIN-12-04` |
| `c_line` | die weiße Linie auf der Brücke | (58; 0) r 4 | 0 | `Q-MAIN-12-03`, `Q-AD-15-04` |
| `c_cafe` | Café der Deckers | (92; -34) r 6 | 0 | `Q-MAIN-12-05` |
| `c_chapel` | weiße Kapelle | (112; -58) r 6 | 0 | `Q-SD-14-03`, `Q-SD-14-04` |
| `c_guest` | Gästehaus der Deckers | (88; 13) r 6 | 0 | `Q-QM-14-04` |
| `c_strip` | ganzer Mohnstreifen | (18; 0) 56 x 160 | 0 | `Q-WD-15-01` |
| `c_wall` | ganze Mauer, alle Ebenen | (-23; 0) 14 x 160 | 0 | `Q-AD-15-03` |
| `c_yard` | ganzer Abschlepphof | (-61; -49) 46 x 46 | 0 | `Q-SD-14-01` |
| `c_exit_boat` | Ausgang River Boat | (47.5; 72) r 8 | 0 | `Q-WD-15-04` |
| `c_exit_border` | Ausgang Border House | (122; -8) r 8 | 0 | `Q-MAIN-12-05`, `Q-MAIN-12-06`, `Q-AD-15-05` |

### 10.15 Kleine Geschichten (30 Quests, 0.6.2)

Datei `quests.stories.json`. Drei Quests je Karte, in Valeria, den Suburbs und der Industrial Zone vier. Keine reine Kill-Liste: Jede nutzt etwas, das nur ihre Karte hat, und erzählt einen kleinen Moment aus der Zeit davor. Keine Kristalle, keine neuen Quest-Items, keine neuen Zieltypen. Kapitel 15 (Quartermaster, Scrap Dealer) und 16 (Weapon Dealer, Armor Dealer); den Rang gibt jede Quest selbst an. In Checkpoint Zero warten alle auf `Q-MAIN-4-03`.

| ID | Titel | Karte | Level | Aufgabe |
| --- | --- | --- | --- | --- |
| `Q-QM-15-01` | Two Candles | Valeria | 3 | zwei Kerzen in die Kapelle stellen, nachts zwanzig Sekunden bleiben |
| `Q-WD-16-01` | A Table by the Window | Valeria | 5 | **Wahl:** den Warlord besiegen, oder nachts in sein Zelt schleichen und wieder raus |
| `Q-AD-16-01` | The Morning Round | Valeria | 2 | ein Raid am Tag: Wachposten, Farmhaus, Scheune, extrahieren |
| `Q-SD-15-01` | It Still Has a Horn | Valeria | 4 | vier Schrotthaufen, dann beim eigenen Truck sitzen |
| `Q-QM-15-02` | Tuesday, Three O'Clock | Suburbs | 5 | am Tag dreißig Sekunden im Park sitzen, ein Jerky essen |
| `Q-WD-16-02` | The Dripping Tap | Suburbs | 8 | nachts hinter die Theke des Pubs, fünf Kills nachts mit der Pistole |
| `Q-AD-16-02` | Two Ways to Count | Suburbs | 9 | **Wahl:** von Kirchturm und Schuldach zählen, oder acht Raider |
| `Q-SD-15-02` | Twelve Minutes, Three Bags | Suburbs | 8 | Schmugglerrunde in einem Raid von höchstens zwölf Minuten |
| `Q-QM-15-03` | Rain on Order | Harvest Fields | 9 | Ölkanne an den Beregnungsarm, zwanzig Sekunden warten |
| `Q-AD-16-03` | Where the Rows Lie Flat | Harvest Fields | 11 | nachts auf den Dreschplatz, fünf Kills nachts im Weizen |
| `Q-SD-15-03` | The Honesty Box | Harvest Fields | 10 | eine Silbermünze in die Kasse des Obststands, über die Straße heim |
| `Q-QM-15-04` | Days Without an Accident | Industrial Zone | 12 | drei Medizinkisten, fünfzehn Sekunden im Umkleideraum |
| `Q-WD-16-03` | Liquid Courage | Industrial Zone | 16 | vier Kills unter Iron Stim |
| `Q-AD-16-04` | Unannounced Visit | Industrial Zone | 18 | ein Raid: Stellwerk, Büro des Foreman, raus |
| `Q-SD-15-04` | My Husband's Press | Industrial Zone | 15 | **Wahl:** den Compactor besiegen, oder sechs Werkzeugschränke |
| `Q-QM-15-05` | The Hedgehog Report | Depot 9 | 15 | zwei Jerky für die Igel am Kohlenplatz (nach `Q-MAIN-8-02`) |
| `Q-WD-16-04` | Tickets, Please | Depot 9 | 16 | am Bahnsteig stehen, vier Pistolen-Kills vom fahrenden Zug |
| `Q-SD-15-05` | Arms Like a Sailor | Depot 9 | 14 | Picknickplatz am Wasserturm, heim mit der Handdraisine |
| `Q-WD-16-05` | Keep It Dry | Kestrel Quarry | 16 | fünfzehn Sekunden im Pulvermagazin, drei Munitionskisten |
| `Q-AD-16-05` | Roadworthy | Kestrel Quarry | 17 | Werkstatthalle, Fahrzeugwaage, raus mit dem Steinlaster |
| `Q-SD-15-06` | The Bird Does Not Blink | Kestrel Quarry | 18 | nach drei Sprengungen vor dem Falken stehen |
| `Q-QM-15-06` | The First Batch | Old Tungelheim | 18 | zwei Zucker auf die Theke von Hannes Semmel, dann weg |
| `Q-AD-16-06` | A Patient for Mr. Uhl | Old Tungelheim | 19 | einen Wecker zu Valentin Uhl, raus nach dem zweiten Glockenschlag |
| `Q-SD-15-07` | Lost Property | Old Tungelheim | 20 | vier Koffer, unter die Sitze der alten Tram schauen |
| `Q-QM-15-07` | Old Number Three | Blackpine Forest | 21 | drei Jerky für Suchhündin Nummer drei (nach `Q-QM-09-02`) |
| `Q-WD-16-06` | A Proper Winter Holiday | Blackpine Forest | 20 | ein Raid: zwei Kills vom Schlitten, Lagerfeuer, letzte Gondel |
| `Q-AD-16-07` | Noise From the Sawmill | Blackpine Forest | 21 | **Wahl:** sechs Raider im Hof des Sägewerks, oder nachts zuhören |
| `Q-QM-15-08` | Did Not Say What For | Checkpoint Zero | 24 | der Weg der grauen Katze über die Grenze (nach `Q-MAIN-12-03`) |
| `Q-WD-16-07` | Other People's Tools | Checkpoint Zero | 25 | drei Kills mit einem Geschütz der Mauer, Kaffee bei den Deckers |
| `Q-SD-15-08` | Once as a Suitcase | Checkpoint Zero | 24 | Abschlepphof, über das Gepäckband hinaus |

**Neu im Kanon:** der Mann des Scrap Dealers pflegte einen Sommer lang die Autopresse, die heute der Compactor ist; der Armor Dealer kam zu spät zum Geburtstag seiner Tochter und erzählte dem Uhrmacher etwas von einem Unfall; im Sägewerk von Blackpine baut jemand nachts eine Wiege (`Q-AD-16-07`, Wahl B); die graue Katze aus Zollers Buch hatte zwei Zuhause.

**Prüfung:** `python tools/quest_audit.py` prüft alle Quests in Sekunden gegen Layouts, Items, Bosse und Händler. Vor jedem Commit an den Quest-Dateien laufen lassen.

### 10.16 Akt XIII – „Obst zuerst“ (Rust Harbor, Level 15 bis 26)

Ein Nebenakt wie VII bis XI: Er hängt nur an `Q-MAIN-1-02`. Er erzählt von einer halben Stunde, die man immer zu haben glaubt. Daten: `Resources/Quests/quests.harbor.json`.

**Die letzte Nacht.** 213 Hafenleute standen am Kai, die MS Halden lag bereit. Die Hafenmeisterin hielt den Liegeplatz bis 22:30 frei: zuerst die Queen of Bananas, „fruit spoils faster than people“. Um 22:00 ging wie jeden Donnerstag der Leuchtturm aus, zehn Minuten, für das Boot des Scrap Dealers. Um 22:06 fuhr der Bananendampfer im Nebel auf den Kai und versperrte die Ausfahrt. Niemand fuhr, niemand wurde verletzt. In der Karaokebar musste jeder einmal singen, damit niemand sitzt und nachdenkt. Um halb sechs kam nass der Koch herein, mit einer Bananenstaude und einem Papagei, und sang Nummer 214: „Sorry“. Langer Applaus.

**Was niemand wusste.** Die Halden hatte Wasser im Laderaum und eine einzige alte Pumpe. Kapitän Behrens war froh, dass er nicht fahren musste, und hat es nie gesagt. Neun Tage hielt er die Maschine warm, damit alle auf einen Bananendampfer böse sein konnten und nicht auf ihn. Ob das Unglück ein Glück war, lässt der Akt offen.

**Die Leute.** Sie treten nicht auf: **Wilma Harms** (Hafenmeisterin), **Lale** (Wirtin von The Drowned Note), **Kapitän Behrens** (MS Halden), **Fiete Kok** (Leuchtturmwärter, schrieb an die Wand: „22:06, a very long noise. 22:10, lamp on. Oh no.“). Als die Raider kamen, fuhren sie in kleinen Booten hinaus. Wie weit, weiß niemand. Seit dem Finale antwortet nachts weit draußen ein Licht.

**The Dschungelmungel** ist Manfred Ungel, Koch der Queen of Bananas, auf der Lohnliste „M. Ungel“. Er ging nach seinem Lied zurück an Bord und goss die Ladung. Sein Papagei Captain Peanut konnte den Namen nie richtig sagen. „Who waters them now?“ Er bewacht den Wald nicht, er traut sich nur nicht, einen Tag frei zu nehmen. Darum kommt er wieder. Der Name wird immer genau so geschrieben, ein Wort nach „The“.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-13-01` | It Smells of Bananas | 15 | `b_market` 10 s halten; extrahieren nach Landung an `market` | 420 Coins, XP L | `Q-MAIN-1-02` |
| `Q-MAIN-13-02` | Fruit First | 16 | `q_berth_order` in `b_market` bergen | 480 Coins, XP XL | `Q-MAIN-13-01` |
| `Q-MAIN-13-03` | Song Number 214 | 17 | `q_song_list` in `b_karaoke` bergen; `b_hotel` 10 s halten | 560 Coins, XP XL | `Q-MAIN-13-02` |
| `Q-MAIN-13-04` | Water in the Hold | 19 | `q_halden_log` in `b_bridge` bergen; `b_hold` 10 s halten | 700 Coins, XP XL | `Q-MAIN-13-03` |
| `Q-MAIN-13-05` | Ten Minutes of Dark | 22 | `b_lamp` 10 s halten nachts; extrahieren bei brennendem Leuchtturm | 850 Coins, XP XL | `Q-MAIN-13-04` |
| `Q-MAIN-13-06` | The Light Stays On | 26 | 8 Veteranen oder Champions; 1× `q_song_list` in `b_karaoke` ablegen, 5 s; extrahieren über `b_exit_pilot` bei brennendem Leuchtturm | 3600 Coins, XP Boss + 4000, Battle Rifle, Titel „Harbor Light“ | `Q-MAIN-13-05` |
| `Q-MAIN-13-07` | The Dschungelmungel | 20 | The Dschungelmungel besiegen | 1050 Coins, XP Boss | `Q-MAIN-13-03` |

`Q-MAIN-13-07` ist ein Abzweig nach `Q-MAIN-13-03`. Das Finale (`Q-MAIN-13-06`) hängt nicht daran.

> **Mara (`Q-MAIN-13-06`):** „Und um Mitternacht hat weit draußen etwas geantwortet. Zweimal lang, einmal kurz. Das war kein Stern, Läufer, Sterne zählen nicht. ... Du hast meine Zeile gelesen, ich sehe es dir an. ‚Nummer 215. Mara. Niemand lacht.‘“

**Fundstücke:** `q_berth_order` (Liegeplatz-Zettel, darunter mit Bleistift „Fair enough.“), `q_song_list` (214 Lieder einer Nacht), `q_halden_log` (Buch der MS Halden). Dazu nur im Text: die Wand des Leuchtturms, die Speisekarte der Obsthalle, der Aushang der Sardinenfabrik, der bezahlte Strafzettel.

**Ereignisse** sind gewürfelt (drei von sechs), darum verlangt keine Quest eines. Zwei Nebenquests erzählen davon: Tanzende Raider in `Q-QM-16-02`, der Wal in `Q-QM-16-04`. Beide gehen auch ohne. Kein Text deutet an, dass später im Raid Gegner kommen.

**Bedingungen nur hier** (Haken in `QuestRaidDirector`, gesetzt von der Hafentechnik): `on_boat`, `harpoon`, `drowned`, `fish_net` für Kills (`on_boat` auch für `VISIT`), `tank_burst`, `lamp_lit` und `landed:<Anlegestelle>` für `EXTRACT`.

**Große Preise:** vier Quests mit Titel, nämlich `Q-MAIN-13-06`, `Q-WD-17-06`, `Q-AD-17-05` und `Q-SD-16-05`, dazu `Q-WD-17-05` mit dem Breacher.

**Neu im Kanon:** die Leute oben; das Donnerstagsboot; der Armor Dealer kann nicht schwimmen; das Bananenbier; der Scrap Dealer und ihr Mann hatten eine Tochter (`Q-SD-16-02`).

**Quest-Orte in Rust Harbor** (`quests.places.json`; die ersten sechzehn stehen im Entwurf und in `HarborLayout.QuestPlaces`):

| ID | Ort | Punkt (x; z) | Ebene | Benutzt von |
| --- | --- | --- | --- | --- |
| `b_stilts` | the smoke ovens | (-90; 62) r 7 | 0 | `Q-SD-16-03` |
| `b_lamp` | the lamp of the lighthouse | (-103; 19) r 5 | 2 | `Q-MAIN-13-05` |
| `b_market` | the fish market | (-43; 46) r 8 | 0 | `Q-MAIN-13-01`, `Q-MAIN-13-02` |
| `b_karaoke` | The Drowned Note | (17; 43) r 6 | 0 | `Q-MAIN-13-03`, `Q-MAIN-13-06`, `Q-QM-16-02` |
| `b_hotel` | the hotel Dry Land | (17; 66) r 6 | 0 | `Q-MAIN-13-03`, `Q-SD-16-02` |
| `b_church` | the seamen's church | (12; 84) r 6 | 0 | `Q-SD-16-05` |
| `b_aquarium` | the aquarium | (65; 66) r 8 | 0 | `Q-QM-16-03`, `Q-QM-16-04` |
| `b_boxtown` | the middle of Boxtown | (62; 22) r 8 | 0 | `Q-AD-17-03` |
| `b_bridge` | the bridge of the MS Halden | (12; -25) r 5 | 2 | `Q-MAIN-13-04` |
| `b_hold` | the hold of the MS Halden | (-20; -25) r 7 | 0 | `Q-MAIN-13-04` |
| `b_casino` | The Lucky Herring | (-27; -1) r 7 | 0 | `Q-WD-17-03` |
| `b_helling` | the slipway | (-32; -68) r 8 | 0 | `Q-WD-17-04` |
| `b_wreck` | the wrecks on Cutters' Beach | (-86; -70) r 7 | 0 | `Q-AD-17-04` |
| `b_factory` | the Three Sardines factory | (12; -70) r 8 | 0 | `Q-SD-16-04` |
| `b_fruit` | the fruit hall | (42; -76) r 7 | 0 | `Q-QM-16-01` |
| `b_treehouse` | the tree house | (44; -36) r 6 | 0 | `Q-QM-16-05` |
| `b_village` | the stilt village | (-89; 62,5) 46 x 61 | 0 | `Q-SD-16-03` |
| `b_boxes` | Boxtown | (63; 22) 50 x 40 | 0 | `Q-AD-17-03` |
| `b_barge` | The Lucky Herring | (-27; -1) 26 x 12 | 0 | `Q-WD-17-03` |
| `b_cannery` | the Three Sardines factory | (12; -71) 28 x 38 | 0 | `Q-SD-16-04` |
| `b_basin` | the harbor basin | (-19; -9) 86 x 46 | 0 | `Q-QM-16-04` |
| `b_exit_pilot` | the Pilot Boat | (-92; 20) r 8 | 0 | `Q-MAIN-13-06` |
| `b_exit_sub` | the Night Submarine | (-107; -48) r 8 | 0 | `Q-AD-17-04` |

### 10.17 Akt XIV – „Einundvierzig“ (Hollow Mine, Level 20 bis 25)

Ein Nebenakt wie VII bis XIII: Er hängt nur an `Q-MAIN-1-02`. Er erzählt von einer Nachricht, die niemand überbracht hat, weil jeder dachte, ein anderer tut es. Daten: `Resources/Quests/quests.mine.json`.

**Was war.** Osric Hale war dreißig Jahre lang Lampenmeister. Am Tag der Räumung blieb der Aufzug stehen. In seinem Schichtbuch stehen einundvierzig Leute unter „hinunter“, in der Spalte „herauf“ steht nichts, und darunter: „Going down to fetch them. Back for supper. O. Hale.“ Die Marken der einundvierzig hängen in vier ordentlichen Bündeln in den Kammern: Sie klappern beim Laufen. An der Wand des alten Stollens steht mit Kreide: „41 of 41. All out. Somebody tell Osric.“ Alle waren draußen. Gesagt hat es ihm niemand.

**Der Schluss.** Mara poliert die Marken und lässt eine neue stanzen, die Nummer eins: Osric gab jedem eine und hatte selbst nie eine, darum fiel nie auf, dass er fehlt. Der Läufer hängt sie an sein Brett und läutet den Aufzug. In der Nacht steht ein Licht oben am Förderturm und geht am Morgen wieder hinunter. „Thirty years of habit. But he took his break.“

**The Lampman** ist Osric Hale. Er ist kein Böser, er macht Feierabend-Zählung. Wer eine Lampe trägt, gehört zu seinen Leuten; wer keine Marke hat, ist ein Dieb. Nach dem Kampf fragt er den Läufer nach seiner Nummer: „Forty-two.“ Er kommt wieder, darum darf man ihn mehrmals besiegen.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-MAIN-14-01` | Sign Here for a Lamp | 20 | `m_lamp` 10 s halten; `q_shift_book` in `m_lamp` bergen | 340 Coins, XP XL | `Q-MAIN-1-02` |
| `Q-MAIN-14-02` | Forty-One Hooks | 21 | 4× `q_miner_tags` in `m_lake`, `m_chapel`, `m_bones`, `m_mill` bergen | 420 Coins, XP XL | `Q-MAIN-14-01` |
| `Q-MAIN-14-03` | The Other Way Out | 22 | in `m_adit` die Kreide an der Wand lesen; extrahieren über `m_exit_adit` | 480 Coins, XP XL | `Q-MAIN-14-02` |
| `Q-MAIN-14-04` | Somebody Tell Osric | 25 | 4× `q_miner_tags` und 1× `q_tag_one` in `m_lamp` aufhängen; extrahieren über `m_exit_lift` | 1100 Coins, XP Boss + 1000, Grinder LMG, Titel „Number Forty-Two“ | `Q-MAIN-14-03` |
| `Q-MAIN-14-05` | The Lampman | 23 | The Lampman besiegen | 620 Coins, XP Boss | `Q-MAIN-14-02` |

`Q-MAIN-14-05` ist ein Abzweig nach `Q-MAIN-14-02` mit eigener Linie (`mara_lampman`). Das Finale (`Q-MAIN-14-04`) hängt nicht daran.

**Händler.** Die sieben Händler-Quests stehen nicht in eigenen Linien, sondern in den langen Linien ab Level 14 bis 22, die über mehrere Karten laufen (`qm_vest`, `wd_strong`, `ad_wall`, `sd_museum`). So bleibt es bei einer Quest je Linie und höchstens zwei je Person.

| Quest | Name | ab Level | Aufgabe | Belohnung | nach |
| --- | --- | --- | --- | --- | --- |
| `Q-QM-17-01` | Bad Air | 20 | `m_lake` 15 s halten; 10 Behälter durchsuchen | 380 Coins, XP XL, 4× Healing Salve | `Q-QM-06-03` |
| `Q-QM-17-02` | Three Candles | 22 | 3× Candle in `m_chapel` anzünden; dort 20 s halten | 340 Coins, XP XL, 2× Iron Stim | `Q-QM-17-01` |
| `Q-WD-18-01` | Dark Beer | 20 | 8 Gegner | 420 Coins, XP XL, 30× Ammo Rifle AP | `Q-WD-07-01` |
| `Q-WD-18-02` | Going Up | 23 | **ein Raid:** 4 Veteranen oder Champions, extrahieren über `m_exit_lift` | 60 Coins, XP XL, Harvester LMG | `Q-WD-07-02` |
| `Q-AD-18-01` | What Holds the Roof | 20 | `m_bones` und `m_mill` je 10 s halten | 340 Coins, XP XL, Blasting Store Key | – |
| `Q-AD-18-02` | Hold the Hall | 23 | 6 Raider in `m_hall` | 260 Coins, XP XL, Night Ops Helmet | `Q-AD-07-01` |
| `Q-SD-17-01` | It Only Knows One Note | 20 | den größten Kristall in `m_grotto` ansehen; 8 Behälter durchsuchen | 180 Coins, XP XL, Singing Crystal | `Q-SD-06-02` |

**Regeln hier.** Es ist immer Nacht: Keine Quest fragt nach `night` oder `day`. Ereignisse sind gewürfelt, darum verlangt keine Quest eines. Es gibt keine neuen Bedingungen. Der Kampfplatz (Great Dark) und die zwei verschlossenen Räume haben keinen Quest-Ort.

**Neu im Kanon:** der Armor Dealer hat den Schlüssel zum Pulverlager, weil der Sprengmeister ihn bei der Polizei abgab (`Q-AD-18-01`), und saß in der letzten Woche mit elf Mann und einer Lampe in der Mine (`Q-AD-18-02`); in der Kapelle brennen frische Kerzen, von wem, bleibt offen (`Q-QM-17-02`).

**Quest-Orte in der Hollow Mine** (`quests.places.json`, alle Ebene 0; `QuestContentTests` prüft gegen `MinePlan`):

| ID | Ort | Punkt (x; z) | Benutzt von |
| --- | --- | --- | --- |
| `m_lamp` | the lamp room | (-56; -46) r 8 | `Q-MAIN-14-01`, `Q-MAIN-14-04` |
| `m_grotto` | the crystal grotto | (50; -47) r 7 | `Q-SD-17-01` |
| `m_adit` | the Old Adit | (60; -48) r 6 | `Q-MAIN-14-03` |
| `m_lake` | the shore of the black lake | (-41; -3) r 6 | `Q-MAIN-14-02`, `Q-QM-17-01` |
| `m_chapel` | the chapel of Saint Barbara | (50; -6) r 7 | `Q-MAIN-14-02`, `Q-QM-17-02` |
| `m_bones` | the bone gallery | (-14; 40) r 8 | `Q-MAIN-14-02`, `Q-AD-18-01` |
| `m_mill` | the ore mill | (-52; 50) r 8 | `Q-MAIN-14-02`, `Q-AD-18-01` |
| `m_hall` | the lift hall | (0; 2) r 13 | `Q-AD-18-02` |
| `m_exit_lift` | the Lift | (2; 8) r 8 | `Q-MAIN-14-04`, `Q-WD-18-02` |
| `m_exit_adit` | the Old Adit | (62; -48) r 8 | `Q-MAIN-14-03` |

## 11. Wiederholbare Quests und Events

Wiederholbare Aufträge halten das Spiel nach den Questlines am Laufen. Sie sind kein Ersatz für das Tagesgesuch der Händler (Spec 8.3): Das Tagesgesuch ist ein besserer Preis, die Aufträge hier sind Aufgaben. Alles wird offline mit dem Datum als Seed gewürfelt.

### 11.1 Tägliche Aufträge (Pool, 1 Auftrag je freigeschaltetem Händler, 4 am Tag)

Werte in eckigen Klammern werden beim Ziehen gewürfelt und wachsen mit dem Rang des Händlers.

| ID | Händler | Name | Ziel | Belohnung |
| --- | --- | --- | --- | --- |
| `R-QM-01` | Quartermaster | Sanitätskoffer | [3–6] Items mit Tag Medical abgeben | Coins in Höhe von 1,3× Abgabewert |
| `R-QM-02` | Quartermaster | Erste Hilfe | [5–10] Mal im Raid heilen | 40–80 Coins · XP M |
| `R-WD-01` | Weapon Dealer | Schießstand | [8–20] Gegner mit [Pistole oder Gewehr] in [Map] besiegen | 60–200 Coins · 20× Munition |
| `R-WD-02` | Weapon Dealer | Zielwasser | [3–6] Kopfschüsse auf Raider | 80–160 Coins · ein zufälliger Common-Mod |
| `R-AD-01` | Armor Dealer | Streife | [10–25] Raider in [Suburbs oder Industrial] besiegen | 100–300 Coins · XP L |
| `R-AD-02` | Armor Dealer | Lagebild | [Ort] in [Map] 30 Sekunden beobachten | 60–140 Coins |
| `R-SD-01` | Scrap Dealer | Tauschgeschäft | [1–3] Items mit Tag Valuable abgeben | Coins in Höhe von 1,2× Abgabewert |
| `R-SD-02` | Scrap Dealer | Paket | `q_dispatch_crate` an [Extraktion] in [Map] ablegen | 80–180 Coins |
| `R-SD-03` | Scrap Dealer | Altmetall | [2–5] Items mit Tag Electric abgeben | Coins in Höhe von 1,2× Abgabewert |

**Regeln:** Neu würfeln kostet 10 % der Belohnung in Coins. Abbrechen kostet nichts (Rang gibt es nicht zu verlieren). Nach 7 Tagen in Folge gibt es eine **Treuekiste**: eine zufällige Wertsache (Common bis Rare). Der Tagesbonus mit 5 Kristallen am 7. Tag (`DailyBonus`) bleibt davon getrennt.

**XP (2026-12-20, aus `docs/analyse-progression.md`):** Seit dem Test von 0.6.1 (24.12.2026) gibt ein Tagesauftrag 80 bis 240 XP (vorher mindestens 400). Wenn die 90 festen Quests durch sind (Simulation: Regelmäßig nach etwa 52 Tagen), tragen die Aufträge das Level-Tempo, sonst fällt es auf ein Drittel.

### 11.2 Wöchentliche Aufträge (je 2 Kristalle, höchstens 8 pro Woche)

| ID | Name | Ziel | Belohnung |
| --- | --- | --- | --- |
| `R-WEEK-01` | Großreinemachen | 50 Gegner in beliebigen Maps | 500 Coins · 2 Kristalle |
| `R-WEEK-02` | Der Sammler | 5 verschiedene Valuable-Items abgeben | 2 Kristalle · Coins 1,2× Abgabewert |
| `R-WEEK-03` | Bosshatz | 1 Boss besiegen | 600 Coins · 2 Kristalle |
| `R-WEEK-04` | Überlebenskünstler | 5 Raids ohne Tod | 400 Coins · 2 Kristalle |
| `R-WEEK-05` | Lieferkette | je 1 Tagesauftrag bei 4 Händlern | 200 Coins |

Jeder Wochenauftrag gibt zusätzlich 500 XP (bis 0.6.2: 2000; `docs/analyse-progression.md`, Abschnitt 9).

Die Dust Caravan hat ihr eigenes Kristall-Limit (20 pro Woche, Spec 11; vorher 40, gesenkt nach Analyse F7). Wöchentliche Aufträge zählen dazu nicht; zusammen bleibt die Menge klein genug, um die Kristall-Crates (25 bis 220) nicht zu entwerten.

### 11.3 Events (Vorlagen, kein Teil des ersten Umfangs)

Events laufen über das Datum und geben nur Kosmetik. So schaden Zeitsprünge am Gerät nichts.

| Event-ID | Name | Dauer | Ablauf | Belohnung |
| --- | --- | --- | --- | --- |
| `EV-01` | **Dunkle Woche** | 7 Tage | Nacht-Raids zählen doppelt für Serien-Quests; Raider-Routinen am Lagerfeuer (Spec Lebendig-Baukasten) | Kosmetik „Night Cap“ |
| `EV-02` | **Altmetall-Woche** | 5 Tage | Tagesgesuch wird +75 % statt +50 % | Kosmetik „Scrap Mask“ |
| `EV-03` | **Maras Fest** | 2 Tage | Camp-Feuer, Tagesbonus doppelt, keine Quests | Camp-Deko „Festival Lights“ |

## 12. Endgame und Geheimnisse

### 12.1 Der Schmelztresor (Akt V)

Das Endgame ist kein eigener Bunker, sondern die Schmelze der Industrial Zone mit dem Tresor des Foreman. Er öffnet nur mit `smelter_vault_card` und `foreman_key` (Foreman's Master Key). Beute: `gold_bar`, `power_core`, `survey_drive`. Danach ist die Schmelze ein normaler Raid-Ort: The Foreman kehrt jede Woche zurück (Boss-Regeln der Wirtschaft: Trophäe 25 %, Unikate 5 %).

### 12.2 Geheimquests (nirgends angekündigt)

| ID | Name | Auslöser | Ziel | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-SEC-01` | Das neunte Bett | Nach `Q-QM-04-04`: nachts in der Turnhalle der Grundschule (Suburbs) das neunte Bett 30 Sekunden untersuchen | Kreidezeichen führen zu einem versteckten Raum mit einem Satz Notizen des Quartermasters | Titel „Zeuge“ · Lore |
| `Q-SEC-02` | Fünf Flaschen | Ohne Anzeige: 5× `whiskey` aus 5 verschiedenen Container-Arten finden und dem Weapon Dealer bringen | Er erzählt die Geschichte seines Großvaters | 300 Coins · 2 Kristalle · Titel „Kenner“ |
| `Q-SEC-03` | Das Handschuhfach | Nach `Q-MAIN-2-02`: das Truck-Wrack (Absturzstelle aus dem Tutorial) in Valeria bei Nacht untersuchen | Dein eigener Truck. Im Handschuhfach liegt, was du vor dem Absturz versteckt hast | 1× `old_watch` · Lore · Titel „Überlebender“ |

### 12.3 Lore-Texte: die drei Depeschen

> **Depesche 1 (`q_foreman_dispatch`, Valeria, Warlord-Lager):** „W. Der Truck an der Landstraße gehört euch. Die Fahrer lebend lassen. Wer laufen kann, kommt wieder und bringt mehr. [Nietenkopf]“\
> **Depesche 2 (Suburbs, Schulbüro):** „C. Sunset Heights hält. Die Schwester vom Camp bleibt nützlich, solange sie liefert. Gewehre für den Zaun, Ladung zur Schmelze alle zehn Tage. [Nietenkopf]“\
> **Depesche 3 (Industrial, Rail Yard):** „V. Die Läufer werden mehr, das Camp wächst. Ofen auf volle Leistung. Wer die Schlüssel hat, hat die Dustline. [Nietenkopf]“

*Hinweis:* Depesche 2 verrät, dass die Quartermaster-Ware beim Captain landete (`Q-QM-03-04`). Der Quartermaster liest sie nur, wenn `FLAG_QM_SCHWEIGEN` nicht gesetzt ist.

## 13. Datenformat, Muster und Erweiterung

Vorschlag für die Daten: eine Datei je Quest, Item und Dialog, später von einem Editor-Menü (`Dustline > Build Quests`) in Assets umgesetzt, nach dem Muster von `TraderContentBuilder`. Items stehen nie hier, sondern im Katalog (`tools/economy/data*.js`).

### 13.1 Quest-Muster (JSON)

```json
{
  "id": "Q-WD-02-02",
  "trader": "weapon_dealer",
  "chapter": 2,
  "name_key": "quest.wd.02.02.name",
  "kind": "FETCH",
  "map": ["suburbs"],
  "requires": { "rank": { "weapon_dealer": 2 }, "quests": [], "flags": [] },
  "time_limit_raid_min": null,
  "objectives": [
    { "id": "o1", "kind": "FETCH", "item": "q_ammo_case", "count": 1 }
  ],
  "conditions": [],
  "rewards": [
    { "kind": "COINS", "value": 150 },
    { "kind": "XP", "tier": "L" },
    { "kind": "DEAL", "trader": "weapon_dealer", "out": "ammo_rifle_ap" }
  ],
  "choices": [],
  "dialog": "DLG-Q-WD-02-02",
  "status": "DESIGN"
}
```

Entscheidungs-Quests haben `choices`: jede Option hat `id`, `label_key`, eigene `rewards` und `set_flags`.

### 13.2 Dialog-Muster (JSON)

```json
{
  "id": "DLG-Q-WD-03-05",
  "speaker": "weapon_dealer",
  "nodes": [
    { "id": "OFFER", "text_key": "dlg.wd.03.05.offer",
      "options": [
        { "text_key": "dlg.wd.03.05.opt_a", "next": "A", "choice": "A" },
        { "text_key": "dlg.wd.03.05.opt_b", "next": "B", "choice": "B" }
      ] },
    { "id": "A", "text_key": "dlg.wd.03.05.reply_a", "end": true },
    { "id": "B", "text_key": "dlg.wd.03.05.reply_b", "end": true }
  ]
}
```

Texte liegen getrennt in einer Sprachdatei, damit der englische Spieltext dieselben Schlüssel nutzt.

### 13.3 Status-Werte

`DESIGN` (nur im Dokument) → `DATA` (Datei angelegt) → `IMPL` (Mechanik eingebaut) → `QA` (getestet) → `LIVE` → ggf. `DEPRECATED`.

### 13.4 Checkliste für neue Inhalte

**Neue Quest:** nächste freie Nummer im Kapitel, Art aus 4.2, Belohnung aus 4.3 und Band aus 14.1, Abgabe-Items nicht aus dem eigenen Sortiment des Händlers, mindestens `OFFER` und `TURNIN`, Status `DESIGN`.

**Neues Item:** erst im Katalog suchen. Fehlt es, in `tools/economy/data2.js` eintragen (Kategorie `Quest`, Preis 0), Motiv in `motifs.js`, dann `validate.js` und die Generatoren laufen lassen.

**Neuer Händler:** Kürzel, Profil nach 3.2, Gebäude und Stand im Spiel, Kapitel 1 mit 4 bis 5 Quests, mindestens 1 Verbindung zur Hauptstory.

## 14. Balancing, Roadmap und offene Punkte

### 14.1 Belohnungs-Richtwerte pro Kapitel

| Kapitel | Rang | Maps | Coins pro Quest | XP-Stufe | Kristalle (nur Finale und Wahl) | Abgabewert (Items) |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 1 | Valeria | 25 bis 100 | S bis M | 3 | bis 100 |
| 2 | 2 | Valeria, Suburbs | 100 bis 220 | M bis L | 3 | bis 250 |
| 3 | 3 | Suburbs | 170 bis 320 | L bis XL | 0 bis 3 | bis 250 |
| 4 | 4 | Suburbs, Industrial | 220 bis 800 | XL bis Boss | 5 bis 10 | bis 800 |
| 5 (nur Weapon Dealer) | 5 | Industrial | 900 bis 1500 | XL bis Boss | 10 | bis 1100 |
| Hauptstory | – | alle | 150 bis 1000 | L bis Boss | 3 bis 10 | – |

Zum Vergleich: Ein Raid bringt auf Valeria 120 bis 250 Coins, auf den Suburbs 300 bis 650, in der Industrial Zone 700 bis 1500 (Spec 13). Eine Kapitel-Quest ist also etwa einen halben Raid wert, ein Kapitel-Finale ein bis zwei.

**Regeln**

- Abgabe-Quests: Coins plus Itemwert höchstens 1,5× Abgabewert. Abgaben verlangen keine Items, die der Händler selbst gegen Münzen verkauft. Items, die er nur gegen Tausch herausgibt, sind erlaubt, weil der Tausch (Spec 9) teurer ist als die Belohnung. Ausnahme: das Finale `Q-QM-04-04`.
- Kristalle aus allen Festquests zusammen: höchstens 110 (Händler 78, Hauptstory 28, Geheimquest 2, Rest Reserve). Wöchentlich höchstens 8 aus Aufträgen.
- Pro Kapitel höchstens ein Zeitlimit (⏱) und eine Serie (`STREAK`).
- Boss-Quests nie als einzige Bedingung einer Pflicht-Quest der Hauptstory ohne Alternative (Mara kann alternativ nach dem Boss-Kill der Händler-Quest fragen).
- Entscheidungen: die „bequeme“ Option gibt weniger Belohnung, aber nie einen Nachteil, der Fortschritt blockiert.
- Questitems belegen Rucksack-Zellen wie alles andere. Eine Quest verlangt nie mehr als 6 Zellen Questitems gleichzeitig.

**Langzeit-Kapitel (ab Level 5, `QuestContentTests`)**

| Level | Coins pro Quest | XP-Stufe | Dazu |
| --- | --- | --- | --- |
| 5 bis 9 | 130 bis 260 | M bis L | Ausrüstung bis Uncommon, einzelne Rare |
| 10 bis 19 | 90 bis 1200 | L bis XL, Boss-Quests Boss | Rare, einzelne Epic |
| 20 bis 29 | 750 bis 4000 | XL bis Boss (Finale + 4000) | Epic, ab Level 28 Legendary |
| 30 bis 38 | 750 bis 6500 | Boss (Finale + 4000 oder + 8000) | Legendary und Titel |

- Eine Belohnung (Coins plus Verkaufswert der Items) ist nie mehr wert als die Arbeit: Abgaben mal 1,5, dazu geschätzte Raids mal Raid-Ertrag der Map (250 / 650 / 1500, Harvest Fields und Depot wie Suburbs 650, Kestrel Quarry 800, Rust Harbor 850, Hollow Mine 1100, Old Tungelheim 900, Blackpine Forest 1000, Checkpoint Zero 1200). Ein Falkenversteck oder ein Container hinter einer Stundentür zählt als ein ganzer Raid.
- Keine Kristalle: Die 110 sind mit 108 praktisch vergeben.
- Jedes verlangte Item fällt auf einer offenen Map oder steht bei einem Händler, dessen Rang mit dem Level der Quest erreichbar ist.

### 14.2 Questanzahl

| Bereich | Quests |
| --- | --- |
| Quartermaster | 70 (18 + 10 + 3 + 4 + 3 + 4 + 4 + 4 + 5 + 5 Runden + 8 Geschichten + 2 Mine) |
| Weapon Dealer | 80 (20 + 12 + 3 + 3 + 3 + 5 + 5 + 6 + 6 + 8 Runden + 7 Geschichten + 2 Mine) |
| Armor Dealer | 78 (17 + 13 + 4 + 4 + 4 + 5 + 5 + 5 + 5 + 7 Runden + 7 Geschichten + 2 Mine) |
| Scrap Dealer | 78 (18 + 11 + 4 + 4 + 4 + 4 + 4 + 4 + 5 + 11 Runden + 8 Geschichten + 1 Mine) |
| Hauptstory | 68 (14 + 6 + 6 + 5 + 6 + 6 + 6 + 7 + 7 + 5) |
| Boss-Aufträge `Q-IND` | 3 |
| Geheimquests | 3 |
| **Summe fest** | **380** |
| Tägliche Aufträge (Pool) | 9 |
| Wöchentliche Aufträge (Pool) | 5 |
| Events (Vorlagen) | 3 |

Von den alten Quests brauchen die Industrial Zone: `Q-WD-05-01` bis `05-03`, `Q-SD-04-02`, `Q-MAIN-4-01` bis `4-03`, `Q-MAIN-5-01` und `5-02` (9 Quests).

**Geänderte alte Quests (2026-12-22).** Anzahl, Reihenfolge und Art der Ziele blieben gleich, laufende Quests zählen also weiter.

- Level-Sperre 4 für alle Suburbs-Quests, 10 für alle Industrial-Quests.
- Andere Abgabe: `Q-QM-03-01` Wiring Harness statt Car Battery, `Q-QM-04-02` Stethoscope statt Syringe, `Q-WD-01-04` Claw Hammer statt Duct Tape, `Q-AD-02-04` Officer's Map Case statt Binoculars.
- Harvest Fields zählt mit bei: `Q-QM-05-02` (Extrahieren), `Q-WD-06-02`, `Q-WD-06-03`, `Q-WD-06-04` (Kills).
- Neue Ausrüstung oder Vorräte als Belohnung: `Q-QM-03-02`, `Q-QM-04-03`, `Q-WD-01-02`, `Q-WD-01-04`, `Q-WD-02-03`, `Q-AD-01-02`, `Q-AD-02-01`, `Q-AD-02-03`, `Q-AD-02-04` (Ghillie Poncho statt Blaupause, 70 statt 120 Coins), `Q-AD-03-02`, `Q-SD-01-02`, `Q-IND-03` (Military Ruck statt 4 Electronics).

### 14.3 Erweiterungs-Roadmap

| Phase | Inhalt | Abhängigkeit |
| --- | --- | --- |
| Q1 Kern | Kategorie `Quest` (Enum-Wert 8, ans Ende), Quest-Arten `FETCH`, `PLACE`, `VISIT`, `MULTI`, `CHOICE`, `DIALOG`, `STREAK`, Filter für `KILL` und `SEARCH`, Questitem-Spawn mit Wiederkehr bei Tod, Dialogfenster | W2 (Items im Spiel) |
| Q2 Kapitel 1 und 2, Akt I und II | Quartermaster, Weapon Dealer, Armor Dealer, Scrap Dealer, Valeria, Akt II, 4 Dialogtexte je Händler | Q1 |
| Q3 Kapitel 3, Akt III | Suburbs, `villa_safe_code`, Blaupausen als Belohnung | Q2, W10 und W11 für Blaupausen und Schlüssel |
| Q4 Kapitel 4 und 5, Akt IV und V | Industrial Zone | Q3, Industrial Zone und The Foreman gebaut |
| Q5 Wiederholbare, Geheimquests, Events | Tages- und Wochenaufträge, 3 Geheimquests, EV-01 bis EV-03 | Q2 |
| später | die Erweiterungen aus Abschnitt 15 | siehe dort |

### 14.4 Stand der Items in der Wirtschaft

- Je drei Questitems der Harvest Fields, des Depots, des Blackpine Forest, der Kestrel Quarry, von Old Tungelheim, von Checkpoint Zero und von Rust Harbor kommen mit ihrer Map dazu. Die von Depot, Forest, Quarry, Old Tungelheim, Checkpoint Zero und Rust Harbor stehen samt den Boss-Trophäen bisher nur in `EconomyContent.cs`, noch nicht in `tools/economy/data.js` und `data2.js`: Vor dem nächsten Lauf von `gen-cs.js` müssen sie dort nachgetragen werden, sonst gehen sie verloren.
- Hollow Mine: drei Questitems, die Trophäe `lampman_lantern` und zwei Waren (`carbide_lamp`, `singing_crystal`) stehen ebenfalls nur in `EconomyContent.cs`.
- Die ersten 18 Questitems (5.2) stehen in `tools/economy/data2.js` (Kategorie `Quest`, Status „neu“), im Katalog (`docs/wirtschaft-katalog.md`) und in der Icon-Liste (Paket P5, 18 neue Motive in `motifs.js`).
- Alles andere sind Katalog-Items. Es wurden keine Items der Wirtschaft verändert.
- Die Wirtschafts-Invarianten bleiben grün (`node tools/economy/validate.js`): Questitems haben Preis 0 und fallen aus den Preisprüfungen.
- Im Spiel gibt es die Kategorie `Quest` noch nicht (`ItemCategory`, Q1). Bis dahin bauen `EconomyContentBuilder` und `gen-cs.js` nur Tauschwaren und Wertsachen und ignorieren Questitems.

### 14.5 Offene Fragen an Orhan

- Dürfen die Händler im Spiel Vornamen bekommen (zum Beispiel für die Dialoge), oder bleiben sie bei Quartermaster, Weapon Dealer, Armor Dealer und Scrap Dealer?
- Reicht ein Boss-Kill, der gleichzeitig drei Händler-Quests und eine Hauptstory-Quest abschließt (Block Captain), oder sollen die Quests getrennte Kämpfe verlangen?
- Sollen Zeigers Elektrik-Quests im Kapitel 3 des Scrap Dealers bleiben, auch wenn Zeiger später einzieht? (Vorschlag: ja, sie bleiben, Zeiger bekommt eigene.)
- Die Namen der Kosmetik (Medic Armband, Dealer’s Apron, Guard Cap, Night Cap, Scrap Mask) sind Platzhalter, die der Tailor-Katalog noch nicht hat.
- Sind 110 Kristalle aus Quests richtig, oder soll es weniger sein (die Caravan gibt schon bis zu 20 pro Woche)?

## 15. Später und offen (nicht im aktuellen Umfang)

Diese Inhalte aus dem alten Plan sind **nicht** gestrichen, sondern warten auf Systeme oder Entscheidungen, die es noch nicht gibt.

| Thema | Was aus dem alten Plan | Warum nicht jetzt |
| --- | --- | --- |
| Händler „Zeiger“ (`ZEI`) | Funk-Händler für Schlüssel, Stash-Karten, Mods, Intel; 20 Quests | kein Gebäude, braucht W10 und W11 (3.4) |
| Händler „Förster“ (`FOR`) | Fallen, Ghillie, Armbrust; 5 Quests | braucht W12 (Fallen), Platz im Camp (3.4) |
| Blutung und Vergiftung | `cond.status`, Atropin, Giftpfeile, Wundklammer | weder GDD noch Wirtschaft sehen sie vor; Giftbecken der Raffinerie (Industrial) sind nur Umweltschaden |
| Strahlung, Kontamination, Gasmaske als Pflicht | Gasmasken-Zonen, Dosimeter | gibt es nur als Gefahrenzone der Raffinerie (Spec Industrial), kein Quest-Bedingungssystem |
| Nahkampf | Nahkampf-Waffen und -Quests | gestrichen (Orhan, 2026-12-20) |
| PvP | Konkurrenz um Questitems, `shared_spawn` | gestrichen, das Spiel ist offline PvE |
| Saison, Community-Ende, Prestige | Server-Abstimmung, Reset, Prestige-Stufen | brauchen einen Server; offline gibt es ein Ende pro Spielstand. Möglich später als „Neues Spiel+“ |
| Neue Figuren aus dem alten Plan | Dr. Sieg, Pater Anselm, Lotte, Echo-3, Kalle Ruß, Zwillinge Hartung, Hebamme | keine neuen Figuren ohne Orhans Wunsch |
| Neue Orte aus dem alten Plan | Chemiewerk, Klinikum, Staudamm, Moorwald, Bunker Kellerfalter, Prototyp K-7 | gehören zur alten Welt; Valeria, Suburbs und Industrial tragen die Story |
| Hinweis-System (Gerüchte kaufen) | Kalle Ruß verkauft Gerüchte | keine Figur dafür |
| Versteck-Module (Brennerei, Analyse-Labor) | `UNLOCK_HIDE` | die Werkbank (W3) ersetzt sie |
| Sprachaufnahmen und neue Sounds | alle Dialoge vertont | keine neuen Sounds (Orhan) |
| Mehr Hauptstory-Enden und Wiederspielbarkeit | Kern-Wahl, vier Enden pro Saison | ein Ende pro Spielstand reicht fürs Erste |
