# Questline-Masterplan: Sperrzone Kaltenbruch

Dec 20, 2026 · @Orhan

## 1. Überblick & Konventionen

Die Questline umfasst **6 Händler, 8 Zonen, 128 feste Quests (103 bei Händlern, 19 Story in 5 Akten, 6 geheim)** plus wiederholbare Aufträge und ein Endgame. Jede Quest, jedes Item und jeder Dialog hat eine feste ID, damit neue Inhalte ohne Umbau eingehängt werden können.

### 1.1 Designziele

- **Extraction-Gefühl:** Questitems müssen gefunden, *überlebt* und rausgebracht werden. Tod = Item weg (außer markiert als `quest_protected`).
- **Zwei Sorten Arbeit:** Fetch/Hand-in (Items abgeben) und Aktion vor Ort (markieren, platzieren, eliminieren, erkunden).
- **Händler als Menschen:** Jeder Händler hat Motiv, Geheimnis und Gegenspieler. Dialoge verraten nach und nach die Hauptstory.
- **Entscheidungen mit Gewicht:** Ab Akt III schließen sich einige Quests gegenseitig aus (Fraktionswahl).
- **Modular:** Neue Händler, Kapitel oder Items = neue Datei/Abschnitt mit eigenem Präfix, keine Änderung an bestehenden IDs.

### 1.2 ID-Schema

| Objekt | Schema | Beispiel |
| --- | --- | --- |
| Händler | `TR-<KÜRZEL>` | `TR-BRA` (Brauer) |
| Zone/Map | `Z<NN>` | `Z02` Velmor-Chemiewerk |
| Quest | `Q-<KÜRZEL>-<KAPITEL>-<NR>` | `Q-BRA-02-04` |
| Hauptstory-Quest | `Q-MAIN-<AKT>-<NR>` | `Q-MAIN-3-02` |
| Wiederholbare Quest | `R-<KÜRZEL>-<NR>` | `R-ILK-03` |
| Item | `IT-<KATEGORIE>-<NR>` | `IT-QST-017` |
| Schlüssel | `KEY-<ZONE>-<NR>` | `KEY-Z04-03` |
| Dialog | `DLG-<QUEST-ID>-<PHASE>` | `DLG-Q-BRA-02-04-OFFER` |
| Flag/Weltzustand | `FLAG_<NAME>` | `FLAG_DAMM_GEFLUTET` |

**Dialogphasen:** `OFFER` (Angebot), `ACCEPT`, `DECLINE`, `PROGRESS` (Zwischenstand), `TURNIN` (Abgabe), `FAIL`, `AFTER` (Nachgespräch, optional).

### 1.3 Itemkategorien

`QST` Questitem (nur Quest) · `VAL` Wertsache · `MED` Medizin · `TEC` Elektronik · `BAR` Tauschware · `DOC` Dokument/Intel · `KEY` Schlüssel · `GEA` Ausrüstung · `WPN` Waffe · `MOD` Waffenmod · `AMM` Munition · `PRV` Proviant · `TOL` Werkzeug.

### 1.4 Wie dieses Dokument erweitert wird

1. Neuer Händler → neuer Abschnitt nach Kapitel 9, Kürzel in Tabelle 3.1 eintragen.
2. Neues Kapitel eines Händlers → Unterabschnitt `X.N` anhängen, Quests mit nächster freier Kapitelnummer.
3. Neue Items → ans Ende der passenden Tabelle in Kapitel 5, nächste freie Nummer, nie Nummern wiederverwenden.
4. Jede Quest folgt dem Template aus Kapitel 13.
5. Gelöschte Inhalte werden als `DEPRECATED` markiert, nicht entfernt (Savegames referenzieren IDs).

## 2. Welt & Zonen

Kaltenbruch ist ein abgeriegelter Landkreis in Mitteleuropa, 14 Monate nach dem **Velmor-Zwischenfall**: Im Chemiewerk Velmor entwich ein experimenteller Kampfstoff (Projektname *GRAUFALTER*). Die Regierung zog sich zurück, private Sicherheitsfirmen kamen. Die Spieler sind „Berger“ – Plünderer, die im Auftrag von Händlern in die Zone gehen und wieder raus.

### 2.1 Fraktionen in der Zone

| Fraktion | Wer | Verhalten | Rolle in Quests |
| --- | --- | --- | --- |
| **ORDNA Security** | Private Militärfirma, im Auftrag des Velmor-Konzerns | Gut ausgerüstet, patrouilliert, schießt auf Sicht | Hauptgegner, hält Labore und Damm |
| **Die Grauen** | Ehemalige Werksarbeiter, teils kontaminiert | Territorial, Fallen, Nahkampf | Feinde, später verhandelbar (Akt IV) |
| **Kaltenbrucher Wache** | Bürgermiliz der letzten Einwohner | Neutral, wird bei Beschuss feindlich | Questgeber-Unterstützung, Fraktionswahl |
| **Plünderer (Scavs-ähnlich)** | Lokale Banden | Schwach, zahlreich | Füllmaterial, Eliminierungsziele |
| **Andere Berger (PvP)** | Spieler | – | Konkurrenz um Questitems |

### 2.2 Zonen

| ID | Zone | Größe | Schwierigkeit | Besonderheit | Freischaltung |
| --- | --- | --- | --- | --- | --- |
| Z01 | **Altstadt Kaltenbruch** | mittel | ★☆☆ | Marktplatz, Rathaus, Apotheke, Kirche St. Veit | Start |
| Z02 | **Velmor-Chemiewerk** | groß | ★★★ | Labortrakt B, Kontaminationszonen (Gasmaske nötig) | Spielerlevel 15 |
| Z03 | **Güterbahnhof Nord** | groß | ★★☆ | Stellwerk, Waggon-Labyrinth, Zollamt | Start |
| Z04 | **Klinikum St. Aurel** | mittel | ★★☆ | Mehrstöckig, Keller-Leichenhalle, Isolierstation | Spielerlevel 8 |
| Z05 | **Moorwald Grimmach** | sehr groß | ★★☆ | Nebel, Jägerstände, Schmugglerhütten | Spielerlevel 5 |
| Z06 | **Staudamm Eisental** | mittel | ★★★ | Turbinenhalle, ORDNA-Basis, flutbar | Quest `Q-RAS-01-05` |
| Z07 | **Funkstation Hohe Warte** | klein | ★★★ | Bergspitze, Schneesturm-Wetter, Scharfschützen | Quest `Q-ZEI-03-02` |
| Z08 | **Bunker Kellerfalter** | klein | ★★★★ | Endgame-Raid, 3 Ebenen, Boss | Quest `Q-MAIN-5-01` |

### 2.3 Bosse

| Boss | Zone | Gefolge | Signature-Loot |
| --- | --- | --- | --- |
| **Oberst Valk** (ORDNA-Kommandant) | Z06 Staudamm | 4 Elitesoldaten | `IT-QST-061` Valks Befehlstablet, Valks Sturmgewehr |
| **Der Pfarrer** (Anführer der Grauen) | Z02 Chemiewerk | 6 Graue mit Molotows | `IT-QST-044` Rosenkranz mit Mikrofilm |
| **Zwillinge Hartung** | Z03 Bahnhof | 2 Brüder, Schrotflinten | `KEY-Z03-09` Zollkammer-Schlüssel |
| **Die Hebamme** | Z04 Klinikum | Allein, Giftpfeile, Tarnung | `IT-MED-030` Serum „Nachtschatten“ |
| **Prototyp K-7** (Endboss) | Z08 Bunker | Automaten-Geschütze | `IT-QST-090` Graufalter-Kern |

### 2.4 Weltzustands-Flags

Quests können die Welt dauerhaft verändern. Flags gelten pro Spieler (Instanz-Phasing) oder pro Wipe/Saison (globale Events).

| Flag | Ausgelöst durch | Wirkung |
| --- | --- | --- |
| `FLAG_DAMM_GEFLUTET` | `Q-RAS-04-03` (Option A) | Z06 Turbinenhalle unter Wasser, neue Tauch-Route, ORDNA-Basis verlassen |
| `FLAG_FUNK_AKTIV` | `Q-ZEI-03-05` | Funkgeräte zeigen Airdrop-Positionen, Hohe Warte besetzt |
| `FLAG_GRAUE_FRIEDEN` | `Q-MAIN-4-03` (Option B) | Graue in Z02 neutral, neuer Händler-Stand im Werk |
| `FLAG_KLINIK_SAUBER` | `Q-ILK-04-04` | Isolierstation Z04 ohne Gas, aber ORDNA-Patrouille |
| `FLAG_WACHE_VERRATEN` | `Q-WOL-04-02` | Wache in Z01 feindlich, Wolha-Preise -15 % |

## 3. Händler & NPCs

Sechs Händler geben Quests; jeder hat 4 Loyalitätsstufen (LL1–LL4), ein eigenes Sortiment und ein Geheimnis, das seine Questline aufdeckt.

### 3.1 Händlerübersicht

| Kürzel | Name | Standort | Sortiment | Freischaltung |
| --- | --- | --- | --- | --- |
| `TR-BRA` | **Konrad „Der Brauer“ Hagel** | Brauereikeller, Versteck | Waffen, Munition, Mods | Start |
| `TR-ILK` | **Schwester Ilka Morand** | Feldlazarett in der Turnhalle | Medizin, Stimulanzien, Proviant | Start |
| `TR-ZEI` | **„Zeiger“** (echter Name unbekannt) | Funkbude im Wasserturm | Elektronik, Intel, Optiken, Schlüssel | Start |
| `TR-WOL` | **Mütterchen Wolha** | Bauwagen am Bahndamm | Tauschhandel, Rüstung, Raritäten | `Q-BRA-01-03` |
| `TR-RAS` | **Kommandant Elias Rask** | Bunkerstellung der Wache | Elite-Ausrüstung, Rüstung Kl. 5–6 | Spielerlevel 12 + `Q-ILK-02-01` |
| `TR-FOR` | **Förster Matthis Brandt** | Jagdhütte im Moorwald | Jagdwaffen, Fallen, Survival | Quest `Q-ZEI-01-05` (Funksignal) |

### 3.2 Profile

**Konrad „Der Brauer“ Hagel (`TR-BRA`)**

- *Vorgeschichte:* Ehemaliger Quartiermeister der Bundeswehr-Reserve, blieb nach der Räumung, weil im Brauereikeller sein „Altersvorsorge“-Waffenlager lag.
- *Stimme:* Brummig, trockener Humor, redet in Bier-Metaphern. Nennt den Spieler „Jungspund“ bis LL3, dann beim Namen.
- *Geheimnis:* Hat ORDNA anfangs Waffen verkauft – und damit indirekt die Abriegelung ermöglicht.
- *Gegenspieler:* Oberst Valk (ORDNA), der ihm Geld schuldet.
- *Typischer Satz:* „Gutes Bier braucht Zeit. Gute Munition braucht Geld. Du hast keins von beidem, also lauf.“

**Schwester Ilka Morand (`TR-ILK`)**

- *Vorgeschichte:* Krankenschwester im Klinikum St. Aurel, war in der Nacht des Zwischenfalls im Dienst. Hat 31 Patienten evakuiert, 9 zurücklassen müssen.
- *Stimme:* Ruhig, präzise, medizinische Fachsprache, wird scharf bei Respektlosigkeit.
- *Geheimnis:* Hat Proben von Patienten an Velmor-Forscher gegeben, weil man ihr ein Gegenmittel versprach.
- *Gegenspieler:* Die Hebamme (Boss Z04), ihre ehemalige Kollegin.
- *Typischer Satz:* „Ich frage nicht, woher du das hast. Ich frage, ob es steril ist.“

**„Zeiger“ (`TR-ZEI`)**

- *Vorgeschichte:* Ex-Systemadministrator bei Velmor, floh mit einem Laptop voller Daten. Kommuniziert nur über Funk und Monitor.
- *Stimme:* Schnell, sarkastisch, Nerd-Referenzen, nennt den Spieler „Node“ oder „Paket“.
- *Geheimnis:* Er hat die Sicherheitssysteme des Labors falsch konfiguriert – der Zwischenfall ist teilweise seine Schuld.
- *Gegenspieler:* ORDNA-Cyberabteilung („Wachhund“).
- *Typischer Satz:* „Ich hab’s nicht kaputt gemacht. Ich hab’s nur … nicht verhindert.“

**Mütterchen Wolha (`TR-WOL`)**

- *Vorgeschichte:* Alte Schmugglerin, schon vor der Katastrophe im Grenzhandel aktiv. Kennt jeden, schuldet niemandem etwas.
- *Stimme:* Sprichwörter, nennt alle „Kindchen“, handelt hart.
- *Geheimnis:* Die Zwillinge Hartung sind ihre Enkel.
- *Gegenspieler:* Die Kaltenbrucher Wache, die ihre Routen blockiert.
- *Typischer Satz:* „Alles hat seinen Preis, Kindchen. Nur Dummheit gibt’s umsonst.“

**Kommandant Elias Rask (`TR-RAS`)**

- *Vorgeschichte:* Ehemaliger Polizeichef, führt jetzt die Bürgermiliz. Will Kaltenbruch zurückerobern.
- *Stimme:* Militärisch knapp, Ehrbegriffe, Misstrauen gegenüber Bergern.
- *Geheimnis:* Plant, den Staudamm zu sprengen und die ORDNA-Basis zu fluten – mit Kollateralschaden für Moorwald-Bewohner.
- *Gegenspieler:* Oberst Valk.
- *Typischer Satz:* „Ich bezahle nicht für Versuche. Ich bezahle für Ergebnisse.“

**Förster Matthis Brandt (`TR-FOR`)**

- *Vorgeschichte:* Revierförster, lebt allein im Moorwald, beobachtet Mutationen bei Wildtieren.
- *Stimme:* Wortkarg, Naturvergleiche, Abneigung gegen „Stadtleute“.
- *Geheimnis:* Seine Tochter ist eine der Grauen.
- *Typischer Satz:* „Der Wald vergisst nichts. Du solltest auch nichts vergessen.“

### 3.3 Nicht-Händler-NPCs (Questrelevanz)

| NPC | Ort | Funktion |
| --- | --- | --- |
| **Dr. Leonhard Sieg** | verschollen, Z02 / Z08 | Velmor-Chefwissenschaftler, Ziel der Hauptstory |
| **Pater Anselm** („Der Pfarrer“) | Z02 | Boss, später Verhandlungspartner |
| **Lotte Brandt** | Z02, bei den Grauen | Tochter des Försters, Schlüsselfigur Akt IV |
| **Funker „Echo-3“** | nur Funk | ORDNA-Deserteur, gibt Hinweise |
| **Kalle Ruß** | Z01, Marktplatz | Schrotthändler-Kind, verkauft Gerüchte (Hinweis-System) |

## 4. Systeme: Reputation, Questtypen, Belohnungen

Quests sind der Hauptweg zu Händlerstufen: Ruf (REP) kommt fast nur aus Quests, Umsatz und Spielerlevel kommen aus normalem Spielen.

### 4.1 Loyalitätsstufen (gilt für alle Händler)

| Stufe | Spielerlevel | Ruf (REP) | Umsatz bei Händler | Schaltet frei |
| --- | --- | --- | --- | --- |
| LL1 | 1 | 0,00 | 0 ₭ | Grundsortiment, Kapitel 1 |
| LL2 | 15 | 0,20 | 400.000 ₭ | Kapitel 2, bessere Preise (-5 %) |
| LL3 | 26 | 0,45 | 1.200.000 ₭ | Kapitel 3, Spezialmunition/-items |
| LL4 | 38 | 0,80 | 2.800.000 ₭ | Kapitel 4, Top-Sortiment, Händler-Endquest |

**Währungen:** ₭ Kron (Zonenwährung, Hauptwährung) · $ Dollar (Rask, Wolha) · **Graumarken** (seltene Spezialwährung aus Endgame-Quests, nur bei Zeiger und Wolha).

### 4.2 Questtypen

| Typ-Code | Name | Ziel | Beispiel |
| --- | --- | --- | --- |
| `HANDIN_FIR` | Abgabe (in Raid gefunden) | Items mit FIR-Status abgeben | 3× Pervitin-Ampullen |
| `HANDIN_ANY` | Abgabe (beliebig) | Items abgeben, auch gekauft | 500.000 ₭ |
| `FIND_EXTRACT` | Finden & rausbringen | Questitem an festem Ort finden, überleben | Ilkas Dienstbuch |
| `PLACE` | Platzieren | Item an Ort ablegen (Marker, Kamera, Sender) | Peilsender am ORDNA-LKW |
| `MARK` | Markieren | Ort mit Markierungsspray/MS-Gerät kennzeichnen | Tanklager markieren |
| `VISIT` | Erkunden | Ort betreten, ggf. bei Bedingung (Nacht) | Kirchturm St. Veit |
| `KILL` | Eliminieren | X Gegner, optional mit Bedingungen | 10 ORDNA mit Schalldämpfer |
| `SURVIVE` | Überleben | X Raids in Zone überleben | 3× Moorwald überleben |
| `CRAFT` | Herstellen | Item im Versteck bauen | Gasfilter improvisieren |
| `ESCORT` | Begleiten | NPC sicher zum Ausgang | Dr. Sieg evakuieren |
| `DIALOG` | Gespräch/Wahl | Entscheidung bei NPC treffen | Pfarrer verhandeln |
| `MULTI` | Kombiniert | mehrere Teilziele | fast alle Story-Quests |

**Bedingungs-Modifikatoren für KILL/VISIT/SURVIVE:** `cond.time=night` · `cond.weapon=suppressed|shotgun|bolt|melee` · `cond.armor=none` · `cond.distance>=100m` · `cond.headshot` · `cond.gear=gasmask|ordna_uniform` · `cond.status=pain|bleeding` · `cond.in_zone=Zxx` · `cond.no_death` (Kette resettet bei Tod).

### 4.3 Belohnungs-Bausteine

Jede Quest kombiniert Bausteine aus dieser Liste. Richtwerte stehen in Kapitel 14.

| Baustein | Code | Beschreibung |
| --- | --- | --- |
| Erfahrung | `XP` | 1.500 – 60.000 |
| Geld | `CUR` | ₭ / $ / Graumarken |
| Ruf | `REP` | +0,01 bis +0,15 beim Questgeber, ggf. -0,05 bei Rivalen |
| Items | `ITEM` | Ausrüstung, Munition, Medizin |
| Freischaltung im Sortiment | `UNLOCK_SHOP` | Item dauerhaft kaufbar ab LL x |
| Bauplan | `UNLOCK_CRAFT` | Herstellungsrezept im Versteck |
| Versteck-Ausbau | `UNLOCK_HIDE` | Modul im Versteck freigeschaltet |
| Neuer Ausgang | `UNLOCK_EXIT` | Extract-Punkt dauerhaft verfügbar |
| Händler | `UNLOCK_TRADER` | Neuer Händler |
| Zone | `UNLOCK_ZONE` | Neue Map |
| Weltzustand | `SET_FLAG` | Flag aus 2.4 |
| Kosmetik | `COSMETIC` | Patch, Abzeichen, Erkennungsmarke |
| Titel | `TITLE` | Anzeige-Titel im Profil |

### 4.4 Questitem-Regeln

- `quest_protected=true`: Item geht bei Tod **nicht** verloren, sondern erscheint neu am Fundort (für Story-kritische Items).
- `quest_unique=true`: Nur ein Exemplar im Inventar möglich, belegt eigenen Slot im “Questtaschen”-Container.
- `fir_required=true`: Muss im Raid gefunden sein (Kauf zählt nicht).
- `shared_spawn=true`: Mehrere Spieler können dasselbe Item im selben Raid sehen; nur der erste bekommt es → bewusstes PvP-Konfliktpotenzial.
- **Zeitlimit-Quests:** einige Quests (markiert ⏱) müssen innerhalb von X Echtzeit-Stunden nach Annahme erfüllt werden, sonst `FAIL` mit Rufverlust und Neustart nach Cooldown.

### 4.5 Gesperrte und alternative Quests

- `exclusive_with=[Q-…]`: Annahme einer Quest sperrt die anderen dauerhaft (Fraktionswahl).
- `fail_on=[Q-…]`: Wenn die andere Quest abgeschlossen wird, schlägt diese fehl.
- `requires_flag` / `blocks_flag`: Quest nur sichtbar, wenn Flag gesetzt / nicht gesetzt.
- `repeatable_after=Xh`: Nach Abschluss wieder annehmbar (Kapitel 11).

## 5. Item-Katalog

Alle Items in dieser Liste sind neu erfunden und noch nicht implementiert. Größe in Inventar-Slots (B×H), Wert in ₭ als Richtpreis beim Händler.

### 5.1 Questitems (`QST`)

Questitems sind nicht verkaufbar und verschwinden nach Abgabe.

| ID | Name | Größe | Fundort | Quest | Flags |
| --- | --- | --- | --- | --- | --- |
| `IT-QST-001` | Lagerbuch des Brauers | 1×1 | Z01 Rathauskeller, Schrank hinter Akten | `Q-BRA-01-02` | protected |
| `IT-QST-002` | Versiegelte ORDNA-Frachtpapiere | 1×1 | Z03 Zollamt, Tresorraum | `Q-BRA-01-04` | shared\_spawn |
| `IT-QST-003` | Valks Schuldschein | 1×1 | Z06 Offiziersbaracke, Spind 3 | `Q-BRA-03-02` | protected |
| `IT-QST-004` | Prototyp-Verschluss „Habicht“ | 2×1 | Z02 Werkschutz-Waffenkammer | `Q-BRA-02-05` | shared\_spawn |
| `IT-QST-005` | Munitionskiste „Los 77“ | 2×2 | Z03 Waggon 14 (verschlossen) | `Q-BRA-02-02` | – |
| `IT-QST-006` | Rotes Notizbuch (Hagel) | 1×1 | Z06 Valks Büro | `Q-BRA-04-02` | protected |
| `IT-QST-010` | Ilkas Dienstbuch | 1×1 | Z04 Schwesternzimmer 2. OG | `Q-ILK-01-02` | protected |
| `IT-QST-011` | Patientenakte M-19 | 1×1 | Z04 Archiv (`KEY-Z04-03`) | `Q-ILK-02-03` | – |
| `IT-QST-012` | Kühlbox mit Blutproben | 2×2 | Z04 Labor, Kühlraum | `Q-ILK-02-04` | ⏱ verdirbt nach 30 Min. Raidzeit |
| `IT-QST-013` | Gegenmittel „Charge 0“ | 1×1 | Z02 Labortrakt B, Tresor | `Q-ILK-03-03` | protected, unique |
| `IT-QST-014` | Foto der Station 4 | 1×1 | Z04 Station 4, Pinnwand | `Q-ILK-01-04` | – |
| `IT-QST-015` | Brief der Hebamme | 1×1 | Z04 Kapelle, Altar | `Q-ILK-04-01` | protected |
| `IT-QST-017` – `020` | Siegs Forschungsnotizen, Teil 1–4 | je 1×1 | verteilt, siehe Kapitel 10 | `Q-MAIN-2-xx` | protected |
| `IT-QST-021` | Festplatte „Mnemosyne“ | 1×2 | Z02 Serverraum (`KEY-Z02-02`) | `Q-ZEI-01-03` | protected |
| `IT-QST-022` | Defekte ORDNA-Schlüsselkarte | 1×1 | Drop von ORDNA-Offizieren (12 %) | `Q-ZEI-02-01` | – |
| `IT-QST-023` | USB-Stick „Wachhund“ | 1×1 | Z06 Kommunikationsraum | `Q-ZEI-02-04` | shared\_spawn |
| `IT-QST-024` | Funkcodebuch „Echo“ | 1×1 | Z07 Funkraum | `Q-ZEI-03-03` | – |
| `IT-QST-025` | Zeigers Peilsender | 1×1 | wird bei Annahme ausgegeben | `Q-ZEI-01-04` | Platzierungsitem |
| `IT-QST-026` | Relaiskomponente RK-3 | 2×1 | Z07 Antennenmast, Schaltkasten | `Q-ZEI-03-04` | – |
| `IT-QST-030` | Wolhas Taschenuhr | 1×1 | Z03 Stellwerk, Leiche am Fenster | `Q-WOL-01-02` | protected |
| `IT-QST-031` | Schmuggelbuch „Grünes Heft“ | 1×1 | Z05 Schmugglerhütte (`KEY-Z05-01`) | `Q-WOL-02-02` | – |
| `IT-QST-032` | Foto der Zwillinge | 1×1 | Z03 Stellwerk, Schreibtisch | `Q-WOL-03-01` | – |
| `IT-QST-033` | Kiste Ikonen | 2×2 | Z01 Kirche St. Veit, Krypta | `Q-WOL-02-04` | sehr schwer (+8 kg) |
| `IT-QST-040` | Rasks alte Dienstmarke | 1×1 | Z01 Polizeirevier, Asservatenkammer | `Q-RAS-01-01` | – |
| `IT-QST-041` | Damm-Bauplan | 1×1 | Z06 Verwaltung, Planschrank | `Q-RAS-02-03` | protected |
| `IT-QST-042` | Sprengsatz „C-Kit“ | 2×1 | wird bei Annahme ausgegeben | `Q-RAS-04-03` | Platzierungsitem |
| `IT-QST-043` | ORDNA-Patrouillenplan | 1×1 | Z06 Wachstube | `Q-RAS-02-02` | – |
| `IT-QST-044` | Rosenkranz mit Mikrofilm | 1×1 | Boss „Der Pfarrer“ | `Q-MAIN-3-03` | protected |
| `IT-QST-050` | Wildkamera-Speicherkarte | 1×1 | Z05, 4 Kameras an Hochständen | `Q-FOR-01-02` | – |
| `IT-QST-051` | Gewebeprobe (mutierter Hirsch) | 1×1 | Z05, Kadaver am Torfstich | `Q-FOR-01-03` | ⏱ |
| `IT-QST-052` | Lottes Halstuch | 1×1 | Z02 Lager der Grauen | `Q-FOR-01-05` | protected |
| `IT-QST-061` | Valks Befehlstablet | 1×1 | Boss Oberst Valk | `Q-RAS-04-01` | protected |
| `IT-QST-070` – `072` | Zugangscode Kellerfalter, Fragment A–C | je 1×1 | Endgame, Kapitel 12 | `Q-MAIN-5-01` | protected |
| `IT-QST-090` | Graufalter-Kern | 1×1 | Endboss Prototyp K-7 | `Q-MAIN-5-04` | protected, unique |

### 5.2 Wertsachen (`VAL`) – häufig für Abgabe-Quests

| ID | Name | Größe | Wert | Typischer Fundort | Seltenheit |
| --- | --- | --- | --- | --- | --- |
| `IT-VAL-001` | Bernsteinkette | 1×1 | 28.000 ₭ | Schmuckkästchen, Z01 | selten |
| `IT-VAL-002` | Silberner Abendmahlskelch | 1×2 | 45.000 ₭ | Kirche St. Veit | sehr selten |
| `IT-VAL-003` | Goldkrone (Zahn) | 1×1 | 9.000 ₭ | Leichen, Z04 Leichenhalle | häufig |
| `IT-VAL-004` | Velmor-Ehrennadel 25 Jahre | 1×1 | 14.000 ₭ | Büros Z02 | mittel |
| `IT-VAL-005` | Sammler-Bierkrug „Kaltenbrucher 1888“ | 1×2 | 32.000 ₭ | Brauerei, Wohnungen Z01 | selten |
| `IT-VAL-006` | Alte Münzsammlung | 2×1 | 60.000 ₭ | Tresore | sehr selten |
| `IT-VAL-007` | Heiligen-Ikone (klein) | 1×1 | 22.000 ₭ | Kirche, Wolhas Routen | selten |
| `IT-VAL-008` | Schellackplatte „Moorlied“ | 2×2 | 18.000 ₭ | Wohnungen | mittel |
| `IT-VAL-009` | Kupferbrennblase | 2×2 | 40.000 ₭ | Schmugglerhütten Z05 | selten |
| `IT-VAL-010` | Ehering mit Gravur | 1×1 | 11.000 ₭ | Leichen | häufig |
| `IT-VAL-011` | Taschenrechner-Uhr „Chronex“ | 1×1 | 16.000 ₭ | Büros | mittel |
| `IT-VAL-012` | Bernsteinfigur „Falter“ | 1×1 | 95.000 ₭ | Boss-Loot, Tresore | legendär |

### 5.3 Medizin (`MED`)

| ID | Name | Effekt | Größe | Wert |
| --- | --- | --- | --- | --- |
| `IT-MED-001` | Verbandspäckchen „Feld“ | stoppt leichte Blutung | 1×1 | 2.500 ₭ |
| `IT-MED-002` | Wundklammer-Set | stoppt schwere Blutung | 1×1 | 9.000 ₭ |
| `IT-MED-003` | Morphin-Autoinjektor | Schmerz weg 240 s | 1×1 | 14.000 ₭ |
| `IT-MED-004` | Atropin-Autoinjektor | heilt Vergiftung (Gas) | 1×1 | 18.000 ₭ |
| `IT-MED-005` | Jodtabletten | -50 % Strahlung/Kontamination 10 Min. | 1×1 | 6.000 ₭ |
| `IT-MED-006` | Blutkonserve 0 neg. | +HP, entfernt Erschöpfung | 1×2 | 30.000 ₭ |
| `IT-MED-007` | Chirurgie-Set „Aurel“ | repariert zerstörte Gliedmaßen | 2×1 | 55.000 ₭ |
| `IT-MED-008` | Antibiotikum „Aurelin“ | heilt Infektion | 1×1 | 12.000 ₭ |
| `IT-MED-009` | Wachmacher-Ampulle M-4 | +Ausdauer, +Tempo, danach Zittern | 1×1 | 25.000 ₭ |
| `IT-MED-010` | Erste-Hilfe-Tasche „Schwester“ | 400 HP, Blutung | 2×1 | 20.000 ₭ |
| `IT-MED-030` | Serum „Nachtschatten“ | 60 s Wahrnehmung + Tarnung, danach Vergiftung | 1×1 | nur Boss |
| `IT-MED-031` | Gegenmittel G-1 (stabil) | Immunität gegen Graufalter-Gas 15 Min. | 1×1 | Belohnung `Q-ILK-04-05` |

### 5.4 Elektronik (`TEC`)

| ID | Name | Größe | Wert | Verwendung |
| --- | --- | --- | --- | --- |
| `IT-TEC-001` | Leiterplatte | 1×1 | 7.000 ₭ | Crafting, Zeiger-Quests |
| `IT-TEC-002` | Kondensatorbündel | 1×1 | 5.000 ₭ | Crafting |
| `IT-TEC-003` | Funkmodul FM-12 | 1×1 | 19.000 ₭ | Zeiger, Funkstation |
| `IT-TEC-004` | Glasfaserkabel-Rolle | 1×2 | 15.000 ₭ | Zeiger |
| `IT-TEC-005` | Militärakku MB-40 | 1×2 | 24.000 ₭ | Rask, Versteck-Generator |
| `IT-TEC-006` | Wärmesensor-Modul | 1×1 | 48.000 ₭ | Zeiger LL3 |
| `IT-TEC-007` | Rechenkern „Velmor V3“ | 1×1 | 120.000 ₭ | Zeiger LL4, Krypto-Rig |
| `IT-TEC-008` | Festplatte (beschriftet) | 1×1 | 12.000 ₭ | Intel-Quests |
| `IT-TEC-009` | Richtantenne | 1×3 | 33.000 ₭ | Funkstation |
| `IT-TEC-010` | Dosimeter-Platine | 1×1 | 9.500 ₭ | Ilka, Förster |

### 5.5 Tauschwaren (`BAR`)

| ID | Name | Größe | Wert |
| --- | --- | --- | --- |
| `IT-BAR-001` | Zigaretten „Kaltstern“ | 1×1 | 3.000 ₭ |
| `IT-BAR-002` | Kaffeebohnen (500 g) | 1×1 | 8.000 ₭ |
| `IT-BAR-003` | Wodka „Moorgeist“ | 1×2 | 11.000 ₭ |
| `IT-BAR-004` | Brauer-Pils (Kiste) | 2×2 | 26.000 ₭ |
| `IT-BAR-005` | Zucker (1 kg) | 1×1 | 4.000 ₭ |
| `IT-BAR-006` | Salz (Sack) | 1×2 | 3.500 ₭ |
| `IT-BAR-007` | Sturmstreichhölzer | 1×1 | 1.500 ₭ |
| `IT-BAR-008` | Panzerband | 1×1 | 6.500 ₭ |
| `IT-BAR-009` | Schraubensortiment | 1×1 | 4.500 ₭ |
| `IT-BAR-010` | Waffenöl „Gleit“ | 1×1 | 7.500 ₭ |
| `IT-BAR-011` | Hopfen-Pellets | 1×1 | 9.000 ₭ |
| `IT-BAR-012` | Kerzenpaket | 1×1 | 2.000 ₭ |

### 5.6 Dokumente & Intel (`DOC`)

| ID | Name | Fundort | Nutzen |
| --- | --- | --- | --- |
| `IT-DOC-001` | Intel-Mappe | Büros, ORDNA-Zelte | Abgabe Zeiger/Rask |
| `IT-DOC-002` | ORDNA-Dienstplan | Z06, Z03 | Abgabe Rask |
| `IT-DOC-003` | Velmor-Personalakte | Z02 Verwaltung | Abgabe Zeiger, Lore |
| `IT-DOC-004` | Karte „Grimmach“ (handgezeichnet) | Z05 | zeigt Schmugglerverstecke |
| `IT-DOC-005` | Tagebuch eines Grauen | Z02 | Lore, Akt IV |

### 5.7 Schlüssel (`KEY`)

| ID | Name | Öffnet | Quelle | Questrelevanz |
| --- | --- | --- | --- | --- |
| `KEY-Z01-01` | Rathauskeller | Archiv + Lagerbuch | Rathaus-Pförtner (Leiche) | `Q-BRA-01-02` |
| `KEY-Z01-02` | Apotheke Hinterzimmer | Medizinlager | Ilka LL1 kaufbar | `Q-ILK-01-01` |
| `KEY-Z01-03` | Polizeirevier Asservate | Asservatenkammer | Rask schenkt ihn | `Q-RAS-01-01` |
| `KEY-Z02-01` | Schlüsselkarte Labor B (rot) | Labortrakt B | Belohnung `Q-ZEI-02-02` | Hauptstory |
| `KEY-Z02-02` | Serverraum | Serverraum | Velmor-Wachleiche | `Q-ZEI-01-03` |
| `KEY-Z03-04` | Stellwerk | Stellwerk OG | Bahnarbeiter-Spind | `Q-WOL-01-02` |
| `KEY-Z03-09` | Zollkammer | Zolltresor | Boss Zwillinge Hartung | `Q-WOL-03-04` |
| `KEY-Z04-03` | Archiv | Patientenarchiv | Ilka (Belohnung) | `Q-ILK-02-03` |
| `KEY-Z04-05` | Isolierstation | Isolierstation | Chefarzt-Büro | `Q-ILK-04-04` |
| `KEY-Z05-01` | Schmugglerhütte | Hütte + Keller | Wolha (Belohnung) | `Q-WOL-02-02` |
| `KEY-Z06-01` | Offiziersbaracke | Spinde, Valks Büro | ORDNA-Offiziere (4 %) | `Q-BRA-03-02` |
| `KEY-Z06-02` | Turbinensteuerung | Steuerraum | Belohnung `Q-RAS-03-04` | `Q-RAS-04-03` |
| `KEY-Z07-01` | Funkraum | Funkraum Hohe Warte | Zeiger | `Q-ZEI-03-03` |

### 5.8 Ausrüstung, Werkzeug & Unique-Belohnungen

| ID | Name | Typ | Besonderheit | Herkunft |
| --- | --- | --- | --- | --- |
| `IT-GEA-001` | Gasmaske GM-90 „Falter“ | Gesicht | Pflicht in Kontaminationszonen | Ilka LL1 |
| `IT-GEA-002` | Gasfilter F-3 | Verbrauch | 8 Min. Schutz | Ilka/Craft |
| `IT-GEA-003` | Questtasche „Kurier“ | Container 2×2 | nur Questitems | Belohnung `Q-BRA-01-05` |
| `IT-GEA-004` | ORDNA-Uniform | Verkleidung | ORDNA schießt erst bei < 15 m | Belohnung `Q-RAS-02-04` |
| `IT-GEA-005` | Plattenträger „Hagel“ Kl. 5 | Rüstung | Unique, reparierbar | `Q-BRA-04-05` |
| `IT-GEA-006` | Ghillie „Moorgeist“ | Tarnung | -40 % Sichtbarkeit im Moor | `Q-FOR-01-05` |
| `IT-TOL-001` | Markierungsspray | Werkzeug | für `MARK`-Quests | alle Händler LL1 |
| `IT-TOL-002` | Funkmarker MS-2 | Werkzeug | für `MARK` mit Fernortung | Zeiger LL1 |
| `IT-TOL-003` | Bolzenschneider | Werkzeug | öffnet Ketten/Zäune an Spezialstellen | Brauer LL2 |
| `IT-TOL-004` | Dosimeter „Geiger-K“ | Werkzeug | zeigt Kontamination | Ilka LL2 |
| `IT-WPN-101` | Repetierer „Habicht“ | Waffe | Prototyp-Verschluss, Unique | `Q-BRA-02-05` (Bauplan) |
| `IT-WPN-102` | Valks Sturmgewehr | Waffe | Boss-Drop | Oberst Valk |
| `IT-AMM-077` | 7,62 „Los 77“ Panzerbrechend | Munition | nur nach `Q-BRA-02-02` kaufbar | Brauer LL3 |
| `IT-COS-001` – `006` | Händler-Abzeichen (je Händler) | Kosmetik | Profil-Patch | Händler-Endquest |

## 6. Questline Brauer (`TR-BRA`) – „Das Fass ist nie leer“

20 Quests in 4 Kapiteln. Roter Faden: Der Spieler deckt auf, dass Hagel ORDNA einst bewaffnet hat, und hilft ihm, das wiedergutzumachen – oder es zu vertuschen.

### 6.1 Kapitel 1 – „Frisch angezapft“ (LL1)

#### Q-BRA-01-01 · Erster Ausschank

- **Typ:** MULTI · **Zone:** Z01 · **Voraussetzung:** keine
- **Ziele:** 5 Plünderer in Z01 eliminieren · 2× `IT-BAR-001` Zigaretten „Kaltstern“ (FIR) abgeben
- **Belohnung:** 2.000 XP · 12.000 ₭ · REP +0,02 · Pistole PM-K + 2 Magazine

> **OFFER – Brauer:** „Neu hier, was? Riechst noch nach Stadt. Pass auf: Unten auf dem Marktplatz hocken fünf Halunken und klauen meinen Lieferanten die Kippen. Mach sie kalt und bring mir zwei Schachteln mit. Dann reden wir übers Geld.“\
**ACCEPT – Spieler:** „Fünf Halunken, zwei Schachteln. Klingt machbar.“\
**DECLINE – Brauer:** „Auch gut. Durst kommt später von allein.“\
**TURNIN – Brauer:** „Ha! Und noch nicht mal ein Loch im Hemd. Hier, eine Pistole. Behandle sie wie ein gutes Bier: kalt lagern, nicht schütteln.“

#### Q-BRA-01-02 · Das Lagerbuch

- **Typ:** FIND\_EXTRACT · **Zone:** Z01 · **Voraussetzung:** `Q-BRA-01-01`
- **Ziele:** `KEY-Z01-01` beim toten Pförtner im Rathaus finden · `IT-QST-001` Lagerbuch im Rathauskeller finden · überleben und abgeben
- **Belohnung:** 3.500 XP · 20.000 ₭ · REP +0,03 · `UNLOCK_SHOP` 9×19 AP (LL1)

> **OFFER – Brauer:** „Bevor das hier alles den Bach runterging, hab ich mein Lagerbuch im Rathaus abgegeben. Zollkontrolle, frag nicht. Da steht drin, wo meine Vorräte liegen. Der Pförtner hatte den Kellerschlüssel – und der Pförtner liegt seit einem Jahr im Treppenhaus.“\
**PROGRESS – Brauer:** „Keller gefunden? Nein? Der Pförtner hatte immer eine Thermoskanne dabei. Such die Kanne, dann findest du ihn.“\
**TURNIN – Brauer:** „Mein Buch! Seite 14 – Fass 7 ist noch da. Du hast mir gerade die Rente gerettet, Jungspund.“

#### Q-BRA-01-03 · Alte Freundin

- **Typ:** PLACE · **Zone:** Z03 · **Voraussetzung:** `Q-BRA-01-02`
- **Ziele:** ausgegebene Kiste `IT-BAR-004` Brauer-Pils am Briefkasten des Bahnwärterhäuschens ablegen · 2× `IT-BAR-003` Wodka „Moorgeist“ abgeben
- **Belohnung:** 4.000 XP · REP +0,02 · `UNLOCK_TRADER` `TR-WOL`

> **OFFER – Brauer:** „Am Bahndamm wohnt eine alte Dame. Wolha. Wenn sie dich fragt, ob du von mir kommst: ja. Wenn sie fragt, ob ich ihr noch Geld schulde: weiß nicht. Bring ihr die Kiste, und bring mir ihren Wodka. Sie weiß Bescheid.“\
**TURNIN – Brauer:** „Hat sie geflucht? Gut. Wenn Wolha flucht, mag sie dich. Sie wird dir Geschäfte anbieten. Zähl danach deine Finger.“

#### Q-BRA-01-04 · Papierkram

- **Typ:** FIND\_EXTRACT · **Zone:** Z03 · **Voraussetzung:** `Q-BRA-01-02`
- **Ziele:** `IT-QST-002` ORDNA-Frachtpapiere im Zollamt-Tresorraum finden (shared\_spawn) · abgeben
- **Belohnung:** 5.000 XP · 25.000 ₭ · REP +0,03 · `UNLOCK_SHOP` `IT-TOL-003` Bolzenschneider (LL2)

> **OFFER – Brauer:** „ORDNA schickt Züge durch den Güterbahnhof. Ich will wissen, was drin ist. Im Zollamt liegen die Frachtpapiere. Andere Berger wollen die auch – sei schneller.“\
**TURNIN – Brauer:** *(liest, wird still)* „Sturmgewehre. Seriennummern 4400 aufwärts … Kenn ich. Nichts. Gute Arbeit. Geh jetzt.“\
*Hinweis:* Erster Hinweis auf sein Geheimnis. Seriennummern tauchen in `Q-BRA-03-01` wieder auf.

#### Q-BRA-01-05 · Leergut

- **Typ:** HANDIN\_FIR · **Voraussetzung:** `Q-BRA-01-03`, `Q-BRA-01-04`
- **Abgabe:** 3× `IT-BAR-010` Waffenöl · 2× `IT-BAR-008` Panzerband · 1× `IT-BAR-009` Schraubensortiment
- **Belohnung:** 6.000 XP · REP +0,04 · `IT-GEA-003` Questtasche „Kurier“ · `UNLOCK_CRAFT` Waffenöl

> **OFFER – Brauer:** „Mein Werkzeug rostet. Bring mir Öl, Band und Schrauben, und ich geb dir was, worin du deine wichtigen Sachen nicht verlierst.“\
**TURNIN – Brauer:** „Die Tasche hat schon drei Kuriere überlebt. Die Kuriere nicht. Sei der vierte, der beides schafft.“

### 6.2 Kapitel 2 – „Gärzeit“ (LL2)

#### Q-BRA-02-01 · Probeschießen

- **Typ:** KILL · **Zone:** Z03 · **Bedingung:** `cond.weapon=shotgun`
- **Ziele:** 15 Gegner mit Schrotflinte eliminieren
- **Belohnung:** 8.000 XP · 40.000 ₭ · REP +0,03 · Schrotflinte „Bockdoppel“

> **OFFER – Brauer:** „Ich hab Posten Schrotpatronen gekriegt, Herkunft fragwürdig. Teste sie. Im Bahnhof gibt’s genug enge Ecken.“\
**TURNIN – Brauer:** „Kein Rohrkrepierer? Dann kann ich sie verkaufen. Dein Name kommt aufs Etikett. Kleingedruckt.“

#### Q-BRA-02-02 · Los 77

- **Typ:** FIND\_EXTRACT · **Zone:** Z03 · **Benötigt:** `IT-TOL-003` Bolzenschneider
- **Ziele:** Waggon 14 aufbrechen · `IT-QST-005` Munitionskiste „Los 77“ bergen · extrahieren
- **Belohnung:** 12.000 XP · REP +0,05 · `UNLOCK_SHOP` `IT-AMM-077` (LL3)

> **OFFER – Brauer:** „Los 77. Die beste Charge, die ich je hatte. Panzerbrechend. Steht in Waggon 14, mit Kette gesichert. Nimm den Bolzenschneider mit, sonst stehst du da wie bestellt und nicht abgeholt.“\
**FAIL (Tod mit Kiste) – Brauer:** „Und jetzt hat irgendein Plünderer meine beste Munition. Großartig. Hol sie dir zurück – sie respawnt nicht, aber der Plünderer hat sie noch.“ *(Kiste droppt bei Spieler-Leiche und wird zu Lootziel)*\
**TURNIN – Brauer:** „Riech mal. Riecht nach Ordnung. Ab jetzt kannst du die bei mir kaufen – wenn wir gute Freunde bleiben.“

#### Q-BRA-02-03 · Schwarze Schafe

- **Typ:** MARK · **Zone:** Z03 · **Benötigt:** `IT-TOL-002` Funkmarker MS-2 ×3
- **Ziele:** 3 ORDNA-Lieferwagen am Laderampe Ost markieren
- **Belohnung:** 10.000 XP · 55.000 ₭ · REP +0,04 · REP Rask +0,02

> **OFFER – Brauer:** „Diese Lieferwagen bringen Waffen ins Werk. Ich will wissen, wohin genau. Kleb einen Marker dran, Zeiger verfolgt das Signal. Und ja, ich arbeite mit diesem Funkfreak zusammen. Sag’s keinem.“\
**TURNIN – Brauer:** „Zeiger sagt, sie fahren zum Staudamm. Valk sitzt also da oben. Interessant.“

#### Q-BRA-02-04 · Familiensilber

- **Typ:** HANDIN\_FIR
- **Abgabe:** 1× `IT-VAL-005` Sammler-Bierkrug „Kaltenbrucher 1888“ · 2× `IT-VAL-004` Velmor-Ehrennadel
- **Belohnung:** 14.000 XP · REP +0,05 · `UNLOCK_HIDE` Brauereiecke (Bier-Craft im Versteck)

> **OFFER – Brauer:** „Mein Großvater hat den Krug 1888 gemacht. Es gibt noch drei im Landkreis. Bring mir einen zurück. Und die Velmor-Nadeln? Die schmelz ich ein. Persönliche Gründe.“\
**TURNIN – Brauer:** *(lange Pause)* „Der hat meinem Onkel gehört, siehst du die Delle? … Danke. Ich zeig dir, wie man Bier braut. Wird Zeit, dass jemand das weiß, der jung genug ist.“

#### Q-BRA-02-05 · Habicht

- **Typ:** FIND\_EXTRACT · **Zone:** Z02 · **Voraussetzung:** Spielerlevel 18
- **Ziele:** Werkschutz-Waffenkammer im Verwaltungsgebäude finden · `IT-QST-004` Prototyp-Verschluss „Habicht“ bergen
- **Belohnung:** 18.000 XP · REP +0,06 · `UNLOCK_CRAFT` `IT-WPN-101` Repetierer „Habicht“

> **OFFER – Brauer:** „Velmor hatte einen eigenen Werkschutz. Und eine Waffenschmiede, von der keiner wissen sollte. Der Habicht-Verschluss ist das Beste, was da je rausgekommen ist. Hol ihn, und ich bau dir das Gewehr drumherum.“\
**TURNIN – Brauer:** „Schau dir die Toleranzen an. Wer so was baut, plant keinen Werkschutz. Der plant einen Krieg.“

### 6.3 Kapitel 3 – „Trübes Fass“ (LL3)

#### Q-BRA-03-01 · Gerüchteküche

- **Typ:** HANDIN\_FIR
- **Abgabe:** 3× `IT-DOC-001` Intel-Mappe · 1× `IT-DOC-002` ORDNA-Dienstplan
- **Belohnung:** 16.000 XP · 70.000 ₭ · REP +0,04

> **OFFER – Brauer:** „Es gibt Gerüchte, dass ORDNA-Gewehre aus alten Bundeswehrbeständen kommen. Ich will wissen, wer das erzählt. Bring mir alles, was sie aufschreiben.“\
**TURNIN – Brauer:** *(blättert, Seriennummer 4400 springt ins Auge)* „Da ist es. Okay. Setz dich. Ich muss dir was erzählen … nein. Noch nicht. Erst brauch ich einen Schuldschein zurück.“

#### Q-BRA-03-02 · Der Schuldschein

- **Typ:** FIND\_EXTRACT · **Zone:** Z06 · **Benötigt:** `KEY-Z06-01` Offiziersbaracke
- **Ziele:** Spind 3 öffnen · `IT-QST-003` Valks Schuldschein bergen · extrahieren
- **Belohnung:** 20.000 XP · REP +0,06 · 1× `IT-GEA-004` ORDNA-Uniform (Leihgabe, 3 Raids)

> **OFFER – Brauer:** „Valk hat mir vor dem Zwischenfall 800 Gewehre abgekauft. Bezahlt hat er mit einem Schuldschein. Den will ich wiederhaben – nicht wegen des Geldes. Wegen meiner Unterschrift drauf.“\
**ACCEPT – Spieler (Option):** „Du hast ORDNA bewaffnet?“ → **Brauer:** „Ich hab Kunden bewaffnet. Dass die Kunden Monster werden, stand nicht auf der Rechnung.“\
**TURNIN – Brauer:** *(verbrennt den Schein in der Sudpfanne)* „So. Jetzt kann mich keiner mehr erpressen. Außer dir. Wirst du?“

#### Q-BRA-03-03 · Mahnung

- **Typ:** PLACE + KILL · **Zone:** Z06
- **Ziele:** ausgegebenen Brief („Letzte Mahnung“) auf Valks Schreibtisch legen · 3 ORDNA-Offiziere mit Kopfschuss eliminieren
- **Belohnung:** 22.000 XP · 90.000 ₭ · REP +0,05 · REP Rask +0,03

> **OFFER – Brauer:** „Ich will, dass Valk weiß, dass ich weiß, wo er schläft. Leg ihm den Brief hin. Und für den Nachdruck: drei seiner Offiziere. Sauber.“\
**TURNIN – Brauer:** „Echo-3 hat gefunkt: Valk hat den Brief gelesen und seinen Becher an die Wand geschmissen. Bestes Ergebnis seit Jahren.“

#### Q-BRA-03-04 · Rückruf

- **Typ:** MARK · **Zone:** Z06, Z02 · **Benötigt:** `IT-TOL-001` Markierungsspray ×4
- **Ziele:** 4 Waffenkisten mit Seriennummern ab 4400 finden und markieren (2 in Z06 Waffenlager, 2 in Z02 Werkschutz)
- **Belohnung:** 24.000 XP · REP +0,05 · `UNLOCK_SHOP` Gewehrgranaten (LL3)

> **OFFER – Brauer:** „Ich kann nicht zurücknehmen, was ich verkauft habe. Aber Rasks Leute können die Kisten hochjagen, wenn sie wissen, wo sie stehen. Markier sie.“\
**TURNIN – Brauer:** „Vier Kisten weniger. Sechshundert Gewehre sind noch draußen. Ich weiß. Ich zähle mit.“

#### Q-BRA-03-05 · Beichte (Entscheidung)

- **Typ:** DIALOG · **Voraussetzung:** `Q-BRA-03-04`, `TR-RAS` freigeschaltet
- **Ziel:** Entscheiden, ob Rask die Wahrheit über Hagels Waffenhandel erfährt
- **Option A – Wahrheit sagen:** REP Rask +0,08 · REP Brauer -0,03 · `SET_FLAG` `FLAG_BRA_BEICHTE` · Rask gibt später Rabatt auf Sprengstoff
- **Option B – Schweigen:** REP Brauer +0,08 · `SET_FLAG` `FLAG_BRA_GEHEIM` · Brauer verkauft ab LL4 Schwarzmarkt-Granaten

> **Brauer:** „Rask wird fragen, woher ORDNA seine Waffen hat. Er ist kein Dummkopf. Ich bitte dich nicht, zu lügen. Ich bitte dich nur … nicht freiwillig zu reden.“\
**Option A – Spieler:** „Er hat ein Recht, es zu wissen.“ → **Brauer:** „Ja. Hat er. Dann geh. Und sag ihm, er kann mich gern besuchen. Ich hab Bier.“\
**Option B – Spieler:** „Von mir erfährt er nichts.“ → **Brauer:** „Du bist ein schlechter Mensch, Jungspund. Gut, dass du auf meiner Seite bist.“

### 6.4 Kapitel 4 – „Letzte Runde“ (LL4)

#### Q-BRA-04-01 · Der lange Atem

- **Typ:** KILL · **Bedingung:** `cond.weapon=bolt` · `cond.distance>=100m`
- **Ziele:** 20 ORDNA-Soldaten eliminieren (beliebige Zone)
- **Belohnung:** 30.000 XP · 150.000 ₭ · REP +0,04

> **OFFER – Brauer:** „Der Habicht ist kein Spielzeug. Zeig mir, dass er tut, wofür er gebaut wurde. Aus Distanz. Mit Geduld. Wie beim Lagern.“

#### Q-BRA-04-02 · Das rote Notizbuch

- **Typ:** FIND\_EXTRACT · **Zone:** Z06 · **Voraussetzung:** `Q-BRA-03-03`
- **Ziele:** Valks Büro im Turbinenhaus finden · `IT-QST-006` Rotes Notizbuch bergen
- **Belohnung:** 28.000 XP · REP +0,05 · Hinweis auf `IT-QST-070` (Kellerfalter-Fragment A)

> **OFFER – Brauer:** „Valk hat Buch geführt über jeden, der ihm was verkauft hat. Ein rotes Notizbuch. Mein Name steht drin. Und wahrscheinlich viele andere Namen, die uns interessieren.“\
**TURNIN – Brauer:** „Hier, letzte Seite: ‚Kellerfalter – Ebene 3 – Sieg.‘ Sieg ist der Chefchemiker von Velmor. Der lebt also noch. Bring das Zeiger. Und dann bring mir einen Schnaps.“

#### Q-BRA-04-03 · Der große Sud

- **Typ:** HANDIN\_FIR
- **Abgabe:** 1× `IT-VAL-009` Kupferbrennblase · 2× `IT-TEC-005` Militärakku · 5× `IT-BAR-011` Hopfen-Pellets · 3× `IT-BAR-005` Zucker
- **Belohnung:** 25.000 XP · REP +0,05 · `UNLOCK_HIDE` Brennerei (Craft `IT-BAR-003` und Desinfektionsalkohol)

> **OFFER – Brauer:** „Wenn das hier vorbei ist, will ich wieder Bier machen. Richtig. Für alle. Dafür brauch ich eine Brennblase, Strom und Hopfen. Und Zucker. Viel Zucker.“\
**TURNIN – Brauer:** „Der erste Sud seit dem Zwischenfall. Du kriegst das erste Glas. Und das zweite. Das dritte kriegt Valk – über den Kopf.“

#### Q-BRA-04-04 · Zapfenstreich

- **Typ:** KILL (Boss) · **Zone:** Z06 · **Teilt Fortschritt mit:** `Q-RAS-04-01`
- **Ziele:** Oberst Valk eliminieren · `IT-WPN-102` Valks Sturmgewehr abgeben (Seriennummer 4401)
- **Belohnung:** 45.000 XP · 300.000 ₭ · REP +0,08 · `TITLE` „Zapfenstreich“

> **OFFER – Brauer:** „Seriennummer 4401. Das erste Gewehr, das ich ihm verkauft hab. Er trägt es immer noch. Ich will es zurück. Was mit Valk passiert, ist mir egal. Nein. Ist es nicht.“\
**TURNIN – Brauer:** *(legt das Gewehr auf den Tresen, lädt es nicht)* „Das hängt jetzt über der Theke. Damit ich jeden Tag sehe, was ich angerichtet hab. Danke, dass du es mir gebracht hast.“

#### Q-BRA-04-05 · Stammgast

- **Typ:** SURVIVE · **Bedingung:** `cond.no_death` (Kette resettet bei Tod)
- **Ziele:** 5 Raids in Folge in Z02 oder Z06 überleben
- **Belohnung:** 50.000 XP · REP +0,10 · `IT-GEA-005` Plattenträger „Hagel“ · `IT-COS-001` Abzeichen „Brauerei Hagel“ · `TITLE` „Stammgast“

> **OFFER – Brauer:** „Ich hab eine letzte Weste. Meine eigene. Die geb ich nur jemandem, der zurückkommt. Fünfmal. Am Stück.“\
**TURNIN – Brauer:** „Ab heute hast du hier einen Stammplatz. Und einen Deckel, der nie bezahlt werden muss. Na ja. Fast nie.“

## 7. Questline Schwester Ilka (`TR-ILK`) – „Neun Betten“

20 Quests in 4 Kapiteln. Roter Faden: Ilka sucht ein Gegenmittel gegen Graufalter und muss sich ihrer Schuld an den neun zurückgelassenen Patienten stellen. Patientin **M-19** ist Lotte Brandt, die Tochter des Försters.

### 7.1 Kapitel 1 – „Erstversorgung“ (LL1)

#### Q-ILK-01-01 · Hinterzimmer

- **Typ:** HANDIN\_FIR · **Zone:** Z01 · **Benötigt:** `KEY-Z01-02` (bei Ilka kaufbar)
- **Abgabe:** 3× `IT-MED-001` Verbandspäckchen · 2× `IT-MED-008` Antibiotikum „Aurelin“
- **Belohnung:** 2.000 XP · 10.000 ₭ · REP +0,02 · 2× `IT-MED-010` Erste-Hilfe-Tasche

> **OFFER – Ilka:** „Die Apotheke am Markt hat ein Hinterzimmer. Der Apotheker hat dort gehortet, was ich brauche. Er braucht es nicht mehr. Du kannst ihn grüßen, er liegt hinter der Theke.“\
**TURNIN – Ilka:** „Alles noch versiegelt. Gut. Ich frage nicht, woher du das hast. Ich frage, ob es steril ist – und das ist es.“

#### Q-ILK-01-02 · Das Dienstbuch

- **Typ:** FIND\_EXTRACT · **Zone:** Z04 · **Voraussetzung:** Spielerlevel 8
- **Ziele:** Schwesternzimmer im 2. OG des Klinikums finden · `IT-QST-010` Ilkas Dienstbuch bergen
- **Belohnung:** 4.000 XP · 25.000 ₭ · REP +0,03 · `UNLOCK_SHOP` Morphin-Autoinjektor (LL2)

> **OFFER – Ilka:** „In der Nacht des Zwischenfalls habe ich alles stehen und liegen gelassen. Auch mein Dienstbuch. Darin stehen die Namen. Alle Namen. Ich will sie nicht vergessen.“\
**TURNIN – Ilka:** *(schlägt die letzte Seite auf, Finger auf einer Liste mit neun Namen)* „Neun Betten auf Station 4. Ich hatte nur zwei Hände. Danke. Geh bitte, ich brauche einen Moment.“

#### Q-ILK-01-03 · Sterile Hände

- **Typ:** HANDIN\_ANY
- **Abgabe:** 2× `IT-BAR-003` Wodka „Moorgeist“ · 2× `IT-BAR-008` Panzerband · 1× `IT-MED-010` Erste-Hilfe-Tasche
- **Belohnung:** 5.000 XP · REP +0,03 · `IT-GEA-001` Gasmaske GM-90 „Falter“ · 3× `IT-GEA-002` Gasfilter F-3

> **OFFER – Ilka:** „Der Wodka ist zum Desinfizieren. Wenn du ihn trinkst, verkaufe ich dir keine Gasmaske. Ohne Gasmaske stirbst du im Chemiewerk in vier Minuten. Ich habe nachgezählt.“\
**TURNIN – Ilka:** „Die Maske hat einem Feuerwehrmann gehört. Er hat sie mir gegeben, bevor er wieder reinging. Sie ist besser als jede, die du kaufen kannst.“

#### Q-ILK-01-04 · Station 4

- **Typ:** VISIT + FIND\_EXTRACT · **Zone:** Z04 · **Bedingung:** `cond.time=night`
- **Ziele:** Station 4 nachts betreten · `IT-QST-014` Foto von der Pinnwand nehmen · extrahieren
- **Belohnung:** 6.000 XP · REP +0,04 · `UNLOCK_SHOP` Atropin-Autoinjektor (LL2)

> **OFFER – Ilka:** „Station 4. Ich gehe da nicht mehr hin. Auf der Pinnwand hing ein Foto vom Team, Weihnachten. Bring es mir. Und geh nachts – tagsüber hält sich dort jemand auf. Jemand, den ich kannte.“\
**PROGRESS – Ilka:** „Du hast Pfeile gehört? Kleine, gefiederte? Dann ist sie noch da. Bleib in Bewegung.“\
**TURNIN – Ilka:** *(zeigt auf eine Frau am Rand des Fotos)* „Das ist Edda. Hebamme auf der Geburtsstation. Sie ist geblieben, als ich gegangen bin. Ich glaube, sie ist immer noch da.“

#### Q-ILK-01-05 · Atemnot

- **Typ:** VISIT · **Zone:** Z02 · **Benötigt:** `IT-TOL-004` Dosimeter (ausgeliehen), `cond.gear=gasmask`
- **Ziele:** 3 Messpunkte in Kontaminationszonen ablesen (Tanklager, Kühlturm, Klärbecken) · extrahieren
- **Belohnung:** 7.000 XP · 30.000 ₭ · REP +0,04 · `UNLOCK_CRAFT` Gasfilter F-3

> **OFFER – Ilka:** „Ich brauche Messwerte aus dem Werk. Wo das Gas am dichtesten ist, finden wir vielleicht die Quelle. Nimm mein Dosimeter. Bring es zurück. Und dich auch.“\
**TURNIN – Ilka:** „Kühlturm: 340 ppm. Das ist nicht Restgas. Da produziert noch jemand.“

### 7.2 Kapitel 2 – „Visite“ (LL2)

#### Q-ILK-02-01 · Rasks Verwundete

- **Typ:** HANDIN\_FIR
- **Abgabe:** 2× `IT-MED-007` Chirurgie-Set „Aurel“ · 3× `IT-MED-002` Wundklammer-Set
- **Belohnung:** 9.000 XP · REP +0,04 · REP Rask +0,05 · `UNLOCK_TRADER` `TR-RAS` (mit Spielerlevel 12)

> **OFFER – Ilka:** „Die Wache hat letzte Nacht sechs Leute verloren und acht Verletzte. Rask ist ein Sturkopf, aber seine Leute verbluten. Bring mir Material, und ich sorge dafür, dass er von dir hört.“\
**TURNIN – Ilka:** „Rask lässt ausrichten, du sollst ihn besuchen. Er sagt nicht danke. Das ist bei ihm das Gleiche.“

#### Q-ILK-02-02 · Kaltes Gold

- **Typ:** HANDIN\_FIR · **Zone:** Z04
- **Abgabe:** 5× `IT-VAL-003` Goldkrone (aus der Leichenhalle)
- **Belohnung:** 10.000 XP · 60.000 ₭ · REP +0,03 · `KEY-Z04-03` Archivschlüssel

> **OFFER – Ilka:** „Wolha tauscht Antibiotika nur gegen Gold. Im Keller des Klinikums liegen Tote mit Goldzähnen. Ich weiß, wie das klingt. Lebende gehen vor.“\
**DECLINE – Spieler:** „Das mach ich nicht.“ → **Ilka:** „Respektiere ich. Dann sterben eben drei Kinder an Lungenentzündung. Komm wieder, wenn du deine Meinung änderst.“\
**TURNIN – Ilka:** „Danke. Ich habe für jeden von ihnen eine Kerze angezündet. Nimm den Archivschlüssel – du wirst ihn brauchen.“

#### Q-ILK-02-03 · Akte M-19

- **Typ:** FIND\_EXTRACT · **Zone:** Z04 · **Benötigt:** `KEY-Z04-03`
- **Ziele:** `IT-QST-011` Patientenakte M-19 im Archiv finden · extrahieren
- **Belohnung:** 12.000 XP · REP +0,05 · `UNLOCK_SHOP` Jodtabletten (LL2)

> **OFFER – Ilka:** „Patientin M-19 war die erste. Sie kam vier Tage vor dem Zwischenfall mit Symptomen. Vier Tage. Das heißt, Velmor wusste es vorher.“\
**TURNIN – Ilka:** „Lotte Brandt, 19 Jahre, Laborpraktikantin bei Velmor. Brandt … Der Förster heißt Brandt. Weiß er, dass seine Tochter Patientin Null war?“\
*Hinweis:* Verbindet Ilka-Line mit `TR-FOR` und `Q-MAIN-4-xx`.

#### Q-ILK-02-04 · Kühlkette ⏱

- **Typ:** FIND\_EXTRACT · **Zone:** Z04 · **Zeitlimit:** Box verdirbt nach 30 Min. Raidzeit
- **Ziele:** `IT-QST-012` Kühlbox mit Blutproben im Laborkühlraum bergen · innerhalb von 30 Minuten extrahieren
- **Belohnung:** 14.000 XP · 70.000 ₭ · REP +0,05

> **OFFER – Ilka:** „Im Kühlraum steht eine Box mit Blutproben der neun Patienten. Das Notstromaggregat läuft noch, aber sobald du die Box rausnimmst, tickt die Uhr. Dreißig Minuten. Lauf.“\
**FAIL – Ilka:** „Verdorben. Die waren nicht zu ersetzen. … Es gibt noch eine zweite Box im Isolierlabor. Diesmal schneller.“ *(Retry nach 12 h, Fundort wechselt)*\
**TURNIN – Ilka:** „Kalt. Perfekt. Wenn in diesen Proben Antikörper sind, haben die neun vielleicht doch nicht umsonst …“ *(bricht ab)*

#### Q-ILK-02-05 · Die Spur der Hebamme

- **Typ:** VISIT · **Zone:** Z04 · **Bedingung:** `cond.no_death`
- **Ziele:** Kapelle, Kreißsaal und Dachgarten betreten · an jedem Ort die Kreidezeichen finden · Raid überleben
- **Belohnung:** 15.000 XP · REP +0,04 · Lore-Eintrag „Edda Kessler“

> **OFFER – Ilka:** „Berger erzählen von einer Frau, die mit Giftpfeilen jagt. Ich glaube, es ist Edda. Sie hinterlässt Zeichen – Kreide, wie wir früher auf der Station. Finde sie. Aber stell dich ihr nicht.“\
**TURNIN – Ilka:** „Drei Zeichen: ‚Mutter‘, ‚Wiege‘, ‚Schuld‘. Sie spricht mit mir. Sie weiß, dass ich zuhöre.“

### 7.3 Kapitel 3 – „Diagnose“ (LL3)

#### Q-ILK-03-01 · Fieberkurve

- **Typ:** HANDIN\_FIR
- **Abgabe:** 3× `IT-TEC-010` Dosimeter-Platine · 2× `IT-TEC-001` Leiterplatte · 1× `IT-TEC-005` Militärakku
- **Belohnung:** 16.000 XP · REP +0,04 · `UNLOCK_HIDE` Analyse-Labor (Versteck)

> **OFFER – Ilka:** „Ich will einen Analysator bauen. Zeiger hat mir gezeigt wie. Er redet zu viel, aber er weiß, was er tut.“\
**TURNIN – Ilka:** „Er piept. Das heißt, er lebt. Wie wir alle.“

#### Q-ILK-03-02 · Hausbesuch

- **Typ:** PLACE · **Zone:** Z02 · **Bedingung:** kein Grauer darf im Raid getötet werden
- **Ziele:** 3× ausgegebene `IT-MED-010` Erste-Hilfe-Tasche in den Lagern der Grauen ablegen (Kantine, Pförtnerhaus, Kesselhaus)
- **Belohnung:** 18.000 XP · REP +0,05 · `SET_FLAG` `FLAG_GRAUE_HILFE_1` (Graue greifen 1 Raid lang nicht zuerst an)

> **OFFER – Ilka:** „Die Grauen sind keine Monster. Es sind Arbeiter, Nachbarn, Patienten. Bring ihnen Medizin. Ohne Schuss. Wenn du schießt, ist alles umsonst.“\
**FAIL – Ilka:** „Du hast geschossen. Ich weiß, sie haben angefangen. Trotzdem. Versuch es nochmal.“\
**TURNIN – Ilka:** „Einer hat ein Zeichen an die Wand gemalt, nachdem du weg warst. Ein Kreuz in einem Kreis. Das ist das Zeichen für ‚Arzt‘ bei denen.“

#### Q-ILK-03-03 · Charge 0

- **Typ:** FIND\_EXTRACT · **Zone:** Z02 · **Benötigt:** `KEY-Z02-01` Schlüsselkarte Labor B (von `Q-ZEI-02-02`)
- **Ziele:** Tresor in Labortrakt B öffnen · `IT-QST-013` Gegenmittel „Charge 0“ bergen
- **Belohnung:** 25.000 XP · 120.000 ₭ · REP +0,06

> **OFFER – Ilka:** „Velmor hatte ein Gegenmittel. Charge 0, nie getestet. Es liegt in einem Tresor im Labor B. Zeiger hat eine Karte für die Tür. Ich habe Velmor einmal vertraut. Ich muss dir etwas sagen, wenn du zurückkommst.“\
**TURNIN – Ilka:** „Eine Ampulle. Eine einzige. Setz dich bitte.“ → leitet direkt zu `Q-ILK-03-04`

#### Q-ILK-03-04 · Geständnis (Entscheidung)

- **Typ:** DIALOG
- **Ziel:** Ilkas Geständnis anhören und reagieren
- **Option A – Verzeihen:** REP Ilka +0,06 · Ilka-Preise -5 %
- **Option B – Rask informieren:** REP Rask +0,05 · REP Ilka -0,04 · Ilka-Preise +10 % bis `Q-ILK-04-05` · `SET_FLAG` `FLAG_ILK_VERRATEN`
- **Option C – Schweigen und gehen:** keine Änderung, Dialog in `Q-ILK-04-05` verändert sich

> **Ilka:** „Velmor-Leute kamen nach dem Zwischenfall zu mir. Sie wollten Proben der neun Patienten. Sie versprachen mir ein Gegenmittel. Ich habe ihnen die Proben gegeben. Und dann habe ich die Patienten zurückgelassen, weil ich dachte, das Gegenmittel kommt. Es kam nie.“\
**Option A – Spieler:** „Du hast versucht, sie zu retten.“ → **Ilka:** „Das sage ich mir jeden Abend. Es hilft nicht. Aber dass du es sagst … hilft ein bisschen.“\
**Option B – Spieler:** „Rask muss das erfahren.“ → **Ilka:** „Ja. Wahrscheinlich. Ich werde nicht weglaufen.“\
**Option C – Spieler:** *(schweigt, geht)* → **Ilka:** *(leise)* „Verstehe.“

#### Q-ILK-03-05 · Feldtest

- **Typ:** SURVIVE · **Zone:** Z02 · **Benötigt:** `IT-QST-016` Testserum T-1 (ausgegeben)
- **Ziele:** Testserum in der Kontaminationszone Kühlturm injizieren · 10 Minuten ohne Gasmaske in der Zone überleben · extrahieren
- **Belohnung:** 28.000 XP · REP +0,06 · `UNLOCK_SHOP` `IT-MED-004` Atropin in Großpackung

> **OFFER – Ilka:** „Ich habe Charge 0 analysiert und eine Testversion gemischt. Ich teste es nicht an den Grauen. Ich teste es nicht an Kindern. Ich frage dich. Du darfst Nein sagen.“\
**TURNIN – Ilka:** „Zehn Minuten. Deine Werte sind stabil. Es wirkt. Nicht lange, nicht gut, aber es wirkt.“

### 7.4 Kapitel 4 – „Heilung“ (LL4)

#### Q-ILK-04-01 · Brief an Ilka

- **Typ:** FIND\_EXTRACT · **Zone:** Z04
- **Ziele:** `IT-QST-015` Brief der Hebamme am Altar der Kapelle bergen
- **Belohnung:** 22.000 XP · REP +0,04

> **OFFER – Ilka:** „In der Kapelle liegt ein Brief mit meinem Namen. Kreide auf dem Umschlag. Ich habe Angst, ihn selbst zu holen.“\
**TURNIN – Ilka:** *(liest vor)* „‚Ich habe die neun gepflegt, bis sieben gestorben sind. Zwei leben. Ich habe die Formel, die Velmor nie fertig hatte. Komm selbst, Ilka.‘ … Zwei leben.“

#### Q-ILK-04-02 · Nachtschicht (Entscheidung)

- **Typ:** MULTI · **Zone:** Z04 · **Bedingung:** `cond.time=night`
- **Ziele:** Die Hebamme im Kreißsaal finden · dann **entweder** töten **oder** ohne gezogene Waffe 30 Sekunden in ihrer Nähe bleiben (Gespräch)
- **Ausgang Töten:** 35.000 XP · `IT-MED-030` Serum „Nachtschatten“ · Formel teilweise (Ilka braucht in 04-05 zusätzlich 3× `IT-TEC-007`) · REP Ilka -0,02
- **Ausgang Gespräch:** 35.000 XP · Formel vollständig · REP Ilka +0,08 · Hebamme wird seltener Wander-NPC (tauscht Seren gegen Ikonen) · `SET_FLAG` `FLAG_HEBAMME_LEBT`

> **Hebamme (Gespräch):** „Du riechst nach ihr. Nach Desinfektion und schlechtem Gewissen. Sag Ilka: Die zwei, die leben, sind Kinder. Sie sind bei den Grauen. Und die Formel … nimm. Ich bin müde.“\
**TURNIN – Ilka (nach Gespräch):** „Sie lebt. Und zwei von meinen neun auch. Ich … ich weiß nicht, was ich sagen soll. Das ist neu für mich.“\
**TURNIN – Ilka (nach Töten):** „Ich habe dich gebeten, sie zu finden. Nicht … Gut. Es ist geschehen. Gib mir, was sie hatte.“

#### Q-ILK-04-03 · Großbestellung

- **Typ:** HANDIN\_FIR
- **Abgabe:** 2× `IT-MED-006` Blutkonserve · 3× `IT-MED-004` Atropin · 4× `IT-MED-005` Jodtabletten · 1× `IT-MED-007` Chirurgie-Set
- **Belohnung:** 25.000 XP · 200.000 ₭ · REP +0,05

> **OFFER – Ilka:** „Wenn das Gegenmittel funktioniert, brauche ich ein Feldlazarett für hundert Menschen. Bring mir alles, was du findest. Alles.“

#### Q-ILK-04-04 · Saubere Luft

- **Typ:** PLACE · **Zone:** Z04 · **Benötigt:** `KEY-Z04-05` Isolierstation
- **Ziele:** 3 ausgegebene Luftfilter-Kartuschen in den Lüftungsschächten der Isolierstation einsetzen
- **Belohnung:** 30.000 XP · REP +0,05 · `SET_FLAG` `FLAG_KLINIK_SAUBER` (Isolierstation ohne Gas, neuer Lootbereich)

> **OFFER – Ilka:** „Ich will zurück ins Klinikum. Auf meine Station. Dafür muss die Luft sauber sein.“\
**TURNIN – Ilka:** „Ich war heute auf Station 4. Zum ersten Mal seit vierzehn Monaten. Ich habe die Betten neu bezogen. Alle neun.“

#### Q-ILK-04-05 · Gegenmittel G-1

- **Typ:** SURVIVE · **Zone:** Z02 (Labortrakt B) · **Voraussetzung:** `Q-ILK-04-02`, `Q-ILK-04-03`
- **Ziele:** stabiles Gegenmittel G-1 injizieren · Labortrakt B komplett durchqueren (3 Checkpoints) · extrahieren
- **Belohnung:** 50.000 XP · REP +0,10 · `UNLOCK_CRAFT` `IT-MED-031` Gegenmittel G-1 · `IT-COS-002` Abzeichen „Rotes Kreuz Kaltenbruch“ · `TITLE` „Sanitäter“

> **OFFER – Ilka:** „G-1. Stabil, fünfzehn Minuten Immunität. Wenn du damit durch Labor B kommst, kann ich es allen geben. Den Grauen auch. Vor allem den Grauen.“\
**TURNIN – Ilka (Option A verziehen):** „Du hast mir einmal verziehen, als ich es nicht verdient hatte. Heute verdiene ich es vielleicht. Danke, Berger.“\
**TURNIN – Ilka (Option B/C):** „Es funktioniert. Das ist alles, was zählt. Was zwischen uns war, zählt weniger.“

## 8. Questline Zeiger (`TR-ZEI`) – „Root-Zugriff“

20 Quests in 4 Kapiteln. Roter Faden: Zeiger baut ein Funknetz über die Zone, jagt die Velmor-Daten – und gesteht am Ende, dass sein Konfigurationsfehler den Zwischenfall erst möglich machte.

### 8.1 Kapitel 1 – „Handshake“ (LL1)

#### Q-ZEI-01-01 · Ping

- **Typ:** HANDIN\_FIR
- **Abgabe:** 2× `IT-TEC-001` Leiterplatte · 2× `IT-TEC-002` Kondensatorbündel
- **Belohnung:** 2.500 XP · 12.000 ₭ · REP +0,02 · 3× `IT-TOL-002` Funkmarker MS-2

> **OFFER – Zeiger:** „Ping. Ping? Ah, du empfängst. Hallo, Paket. Ich brauche Hardware. Platinen, Kondensatoren. Nichts Exotisches. Noch nicht.“\
**TURNIN – Zeiger:** „Pong. Latenz okay, Lieferung okay. Du bist offiziell ein Node in meinem Netzwerk. Herzlichen Glückwunsch, das ist eine Ehre, die du noch nicht verstehst.“

#### Q-ZEI-01-02 · Antennenwald

- **Typ:** PLACE · **Zone:** Z01
- **Ziele:** je 1× `IT-TEC-003` Funkmodul FM-12 auf Kirchturm St. Veit, Rathausdach und Wasserturm platzieren
- **Belohnung:** 5.000 XP · REP +0,03 · `UNLOCK_EXIT` „Kanalisation Nord“ (Z01) · Zonenkarte zeigt aktive Extracts

> **OFFER – Zeiger:** „Drei hohe Punkte, drei Module, ein Netz. Und bevor du fragst: Ja, auf dem Kirchturm gibt’s einen Scharfschützen. Nein, das ist nicht mein Problem.“\
**TURNIN – Zeiger:** „Signal steht. Ich sehe jetzt die Kanalisation – da ist ein Ausgang, den keiner kennt. Jetzt du schon.“

#### Q-ZEI-01-03 · Mnemosyne

- **Typ:** FIND\_EXTRACT · **Zone:** Z02 · **Benötigt:** `KEY-Z02-02` Serverraum (Velmor-Wachleiche, Pförtnerhaus)
- **Ziele:** `IT-QST-021` Festplatte „Mnemosyne“ aus Rack 4 ausbauen · extrahieren
- **Belohnung:** 8.000 XP · 40.000 ₭ · REP +0,04

> **OFFER – Zeiger:** „Mnemosyne, griechische Göttin der Erinnerung, und zufällig auch das Backup-System von Velmor. Rack 4, unterste Einheit. Fass nichts anderes an. Wirklich. Nichts.“\
**TURNIN – Zeiger:** „Verschlüsselt. AES-256. Ich liebe es, wenn sie sich Mühe geben. Gib mir ein paar Wochen.“

#### Q-ZEI-01-04 · Peilsender

- **Typ:** PLACE · **Zone:** Z03 · **Benötigt:** `IT-QST-025` Peilsender (ausgegeben)
- **Ziele:** Peilsender unter dem Fahrgestell des ORDNA-Konvoi-LKW (fährt 12–18 Min. nach Raidstart durch das Osttor) anbringen
- **Belohnung:** 7.000 XP · REP +0,03 · REP Brauer +0,02

> **OFFER – Zeiger:** „Der Konvoi kommt einmal pro Raid. Du hast etwa 40 Sekunden, während sie am Tor kontrollieren. Klebe, renn, lebe. In der Reihenfolge.“\
**TURNIN – Zeiger:** „Signal läuft. Bahnhof, Moorwald, Damm. Valk hat da oben ein Nest. Sag’s dem Brauer, der zahlt für so was.“

#### Q-ZEI-01-05 · Funkstille

- **Typ:** VISIT · **Zone:** Z05
- **Ziele:** 3 Hochstände im Moorwald besuchen und mit dem Funkgerät peilen (je 15 s Interaktion) · überleben
- **Belohnung:** 9.000 XP · REP +0,04 · `UNLOCK_TRADER` `TR-FOR`

> **OFFER – Zeiger:** „Da sendet jemand im Moorwald. Morsezeichen. Analog. Wer macht heute noch Morse? Entweder ein Genie oder ein Opa. Find es raus.“\
**TURNIN – Zeiger:** „Ein Förster. Natürlich ein Förster. Er will nicht mit mir reden, aber mit dir. Er sagt, du ‚läufst wie jemand, der zuhört‘. Was auch immer das heißt.“

### 8.2 Kapitel 2 – „Exploit“ (LL2)

#### Q-ZEI-02-01 · Tote Karten

- **Typ:** HANDIN\_FIR
- **Abgabe:** 3× `IT-QST-022` defekte ORDNA-Schlüsselkarte (12 % Drop bei ORDNA-Offizieren)
- **Belohnung:** 12.000 XP · 60.000 ₭ · REP +0,04

> **OFFER – Zeiger:** „ORDNA-Offiziere tragen Schlüsselkarten. Kaputte Karten sind für mich wie offene Bücher. Bring mir drei.“

#### Q-ZEI-02-02 · Klonkrieger

- **Typ:** HANDIN\_ANY
- **Abgabe:** 2× `IT-TEC-003` Funkmodul FM-12 · 1× `IT-TEC-004` Glasfaserkabel-Rolle
- **Belohnung:** 14.000 XP · REP +0,05 · `KEY-Z02-01` Schlüsselkarte Labor B (rot)

> **OFFER – Zeiger:** „Ich hab die Karten ausgelesen. Jetzt brauch ich Hardware, um eine eigene zu schreiben. Rote Karte, Labor B. Da will jeder hin. Ilka auch.“\
**TURNIN – Zeiger:** „Frisch geklont. Funktioniert genau dreimal pro Raid. Danach musst du improvisieren.“

#### Q-ZEI-02-03 · Datenleck

- **Typ:** HANDIN\_FIR
- **Abgabe:** 4× `IT-DOC-003` Velmor-Personalakte
- **Belohnung:** 15.000 XP · REP +0,04 · startet `Q-MAIN-2-01`

> **OFFER – Zeiger:** „Mnemosyne will ein Passwort. Velmor-Leute haben ihre Passwörter auf Zettel geschrieben, in ihre Personalakten geheftet. Ich wünschte, ich würde Witze machen.“\
**TURNIN – Zeiger:** „Passwort von Dr. Leonhard Sieg: ‚Falter1988‘. Ein Chefchemiker. Unfassbar. Und weißt du, was das Erste ist, was ich auf Mnemosyne finde? Sein Tagebuch. Er lebt. Oder lebte.“

#### Q-ZEI-02-04 · Wachhund

- **Typ:** FIND\_EXTRACT · **Zone:** Z06
- **Ziele:** `IT-QST-023` USB-Stick „Wachhund“ im Kommunikationsraum finden (shared\_spawn) · extrahieren
- **Belohnung:** 18.000 XP · 80.000 ₭ · REP +0,05

> **OFFER – Zeiger:** „ORDNA hat eine Cyber-Abteilung. Sie nennen sich ‚Wachhund‘. Sie suchen mich. Ihr Werkzeug liegt auf einem Stick im Damm. Ich will ihn, bevor sie mich finden.“\
**TURNIN – Zeiger:** „Sie hatten meine IP. Fast. Jetzt haben sie eine IP in Kasachstan. Danke, Paket.“

#### Q-ZEI-02-05 · Gegenangriff ⏱

- **Typ:** MULTI · **Zone:** Z06 · **Zeitlimit:** 24 Echtzeit-Stunden
- **Ziele:** 3 ORDNA-Terminals (Wachstube, Turbinenhalle, Verwaltung) je 20 s hacken · überleben
- **Belohnung:** 20.000 XP · REP +0,05 · `UNLOCK_SHOP` Wärmebild-Monokular (LL3)

> **OFFER – Zeiger:** „Sie haben ein Update eingespielt. Ich hab ein Zeitfenster von 24 Stunden, bevor meine Hintertür zu ist. Drei Terminals, zwanzig Sekunden pro Stück. Sei ein Virus.“\
**FAIL – Zeiger:** „Patch durch. Hintertür zu. Ich such eine neue. Morgen. Vielleicht.“

### 8.3 Kapitel 3 – „Höhenluft“ (LL3)

#### Q-ZEI-03-01 · Bergfunk

- **Typ:** HANDIN\_FIR
- **Abgabe:** 2× `IT-TEC-009` Richtantenne · 1× `IT-TEC-005` Militärakku
- **Belohnung:** 20.000 XP · REP +0,04

> **OFFER – Zeiger:** „Mein Netz ist zu flach. Ich brauche Höhe. Die Hohe Warte. Alter Funkturm auf dem Berg. Aber erstmal Antennen.“

#### Q-ZEI-03-02 · Echo

- **Typ:** VISIT + DIALOG · **Zone:** Z03 · **Bedingung:** `cond.time=night`
- **Ziele:** Funkgerät im Stellwerk benutzen · Gespräch mit Echo-3 führen
- **Belohnung:** 22.000 XP · REP +0,05 · `UNLOCK_ZONE` Z07 Funkstation Hohe Warte

> **Echo-3 (Funk):** „Wer ist da? … Ein Berger. Hör zu, ich habe die Zugangsroute zur Hohen Warte. Der Pass ist vermint, außer am Bachlauf. Sag deinem Funkfreund, ich will raus aus ORDNA. Und ich will Garantien.“\
**TURNIN – Zeiger:** „Ein Deserteur. Großartig. Menschen sind unberechenbarer als Code, aber wir nehmen, was wir kriegen.“

#### Q-ZEI-03-03 · Codebuch

- **Typ:** FIND\_EXTRACT · **Zone:** Z07 · **Benötigt:** `KEY-Z07-01` (ausgegeben)
- **Ziele:** `IT-QST-024` Funkcodebuch „Echo“ im Funkraum bergen
- **Belohnung:** 24.000 XP · 100.000 ₭ · REP +0,05

> **OFFER – Zeiger:** „Ab hier wird’s kalt. Schneesturm, Scharfschützen, schlechte Laune. Im Funkraum liegt das Codebuch, mit dem ORDNA Airdrops anfordert.“\
**TURNIN – Zeiger:** „Jetzt kann ich mitlesen, wenn sie Kisten abwerfen. Bald kannst du das auch.“

#### Q-ZEI-03-04 · Relais

- **Typ:** FIND\_EXTRACT · **Zone:** Z07
- **Ziele:** `IT-QST-026` Relaiskomponente RK-3 aus dem Schaltkasten am Antennenmast ausbauen · extrahieren
- **Belohnung:** 22.000 XP · REP +0,04

> **OFFER – Zeiger:** „Das Relais ist durchgeschmort. Bring es mir, ich flicke es. Ja, ich weiß, du musst danach nochmal hoch. Fitness ist gesund.“

#### Q-ZEI-03-05 · Sendemast

- **Typ:** PLACE + SURVIVE · **Zone:** Z07
- **Ziele:** repariertes Relais einsetzen · 3 Minuten am Mast verteidigen (2 ORDNA-Wellen) · extrahieren
- **Belohnung:** 35.000 XP · REP +0,07 · `SET_FLAG` `FLAG_FUNK_AKTIV` · `UNLOCK_SHOP` Funkscanner (zeigt Airdrops)

> **OFFER – Zeiger:** „Wenn das Relais läuft, sehen wir alles. Airdrops, Patrouillen, Konvois. ORDNA wird das merken. Und sie werden kommen. Halt drei Minuten durch.“\
**TURNIN – Zeiger:** „Wir sind live. Die ganze Zone auf einem Bildschirm. Ich fühl mich wie ein Gott. Ein sehr müder, sehr paranoider Gott.“

### 8.4 Kapitel 4 – „Kernel Panic“ (LL4)

#### Q-ZEI-04-01 · Commit-Log (Entscheidung)

- **Typ:** DIALOG
- **Ziel:** Zeigers Geständnis anhören, entscheiden, was mit dem Beweis-Log passiert
- **Option A – Log an Ilka weitergeben:** REP Ilka +0,05 · REP Zeiger -0,03 · Ilka kann G-1 schneller herstellen (Craftzeit -30 %)
- **Option B – Log löschen:** REP Zeiger +0,07 · `SET_FLAG` `FLAG_ZEI_LOG_WEG`

> **Zeiger:** „Mnemosyne hat ein Commit-Log. Am Tag des Zwischenfalls habe ich eine Firewall-Regel geändert. Eine Zeile. Die Zeile hat die Notabschaltung im Labor blockiert. Ich hab’s nicht kaputt gemacht. Ich hab’s nur … nicht verhindert. Was machen wir jetzt mit dem Log?“\
**Option A – Spieler:** „Ilka braucht diese Daten. Die Wahrheit hilft ihr beim Gegenmittel.“ → **Zeiger:** „… Okay. Okay. Schick es. Ich geh dann mal ein paar Tage nicht ans Funkgerät.“\
**Option B – Spieler:** „Lösch es. Das bringt keinen zurück.“ → **Zeiger:** „Gelöscht. Unwiderruflich. Danke. Ich glaube, ich hasse mich jetzt ein bisschen weniger. Nur ein bisschen.“

#### Q-ZEI-04-02 · Wärmebild

- **Typ:** HANDIN\_FIR
- **Abgabe:** 2× `IT-TEC-006` Wärmesensor-Modul · 1× `IT-TEC-007` Rechenkern „Velmor V3“
- **Belohnung:** 30.000 XP · REP +0,05 · `UNLOCK_CRAFT` Wärmebild-Zielfernrohr „Glutauge“

> **OFFER – Zeiger:** „Ich baue dir ein Zielfernrohr, das Herzschläge sieht. Fast. Wärme jedenfalls. Dafür brauche ich die teuersten Teile der Zone. Viel Glück.“

#### Q-ZEI-04-03 · Fragment B

- **Typ:** FIND\_EXTRACT · **Zone:** Z07 (Notstrom-Bunker unter dem Mast)
- **Ziele:** Notstrom-Bunker finden (nur mit `FLAG_FUNK_AKTIV` sichtbar) · `IT-QST-071` Zugangscode Kellerfalter, Fragment B bergen
- **Belohnung:** 35.000 XP · REP +0,05 · Fortschritt `Q-MAIN-5-01`

> **OFFER – Zeiger:** „Seit der Mast sendet, sehe ich ein zweites Signal. Unter dem Mast. Ein Bunker. Kellerfalter-Protokoll. Das ist dasselbe Wort aus Valks Notizbuch.“

#### Q-ZEI-04-04 · Der Hund beißt

- **Typ:** KILL · **Zone:** Z06, Z07
- **Ziele:** 3 ORDNA-Signalaufklärer (Elite-Gegner mit Peilantenne auf dem Rücken) eliminieren · ihre Antennen zerstören
- **Belohnung:** 32.000 XP · 150.000 ₭ · REP +0,05

> **OFFER – Zeiger:** „Wachhund hat Leute losgeschickt. Mit Peilantennen. Sie suchen meinen Standort. Wenn sie ihn finden, habt ihr keinen Zeiger mehr. Und niemanden, der eure Schlüssel klont.“

#### Q-ZEI-04-05 · Root

- **Typ:** PLACE · **Zone:** Z06 (Turbinenhalle, Ebene -2)
- **Ziele:** Trojaner-Stick in den ORDNA-Hauptserver einstecken · 60 s Upload abwarten · extrahieren
- **Belohnung:** 50.000 XP · REP +0,10 · `SET_FLAG` `FLAG_ORDNA_BLIND` (ORDNA-Funk gestört: keine Verstärkungen für den Rest der Saison) · `IT-COS-003` Abzeichen „Root“ · `TITLE` „Root“ · 5 Graumarken

> **OFFER – Zeiger:** „Letzter Schritt. Ich will nicht nur mitlesen. Ich will die Kontrolle. Steck den Stick in ihren Hauptserver, und ORDNA ist taub und blind.“\
**TURNIN – Zeiger:** „sudo rm -rf ORDNA. Nur Spaß. Aber fast. Danke, Node. Du bist nicht mehr ‚Paket‘. Du bist Admin.“

## 9. Questlines Wolha, Rask & Förster

Drei Händler mit 43 Quests. Wolha und Rask stehen gegeneinander: Ihre Endquests (`Q-WOL-04-02` und `Q-RAS-04-05`) schließen sich aus. Der Förster ist ein kurzer Kapitel-1-Händler und das Muster für künftige Erweiterungs-Händler.

### 9.1 Mütterchen Wolha (`TR-WOL`) – „Alles hat seinen Preis“

Roter Faden: Wolha will ihre Enkel, die Zwillinge Hartung, aus der Zone holen – und dafür ist ihr jedes Mittel recht.

**Kapitel 1 – „Kindchen“ (LL1)**

#### Q-WOL-01-01 · Probepackung

- **Typ:** HANDIN\_FIR · **Abgabe:** 5× `IT-BAR-001` Zigaretten · 3× `IT-BAR-005` Zucker · 2× `IT-BAR-007` Sturmstreichhölzer
- **Belohnung:** 3.000 XP · REP +0,02 · Tauschangebot „Zucker → Verband“

> **OFFER – Wolha:** „Der Brauer schickt dich? Dann bist du entweder ehrlich oder dumm. Wir finden es heraus. Bring mir Kleinkram, Kindchen. Mal sehen, ob du zählen kannst.“\
**TURNIN – Wolha:** „Alles da, nichts geklaut. Hm. Ehrlich also. Schade, Dumme verdienen mehr.“

#### Q-WOL-01-02 · Die Taschenuhr

- **Typ:** FIND\_EXTRACT · **Zone:** Z03 · **Benötigt:** `KEY-Z03-04` Stellwerk (Bahnarbeiter-Spind)
- **Ziele:** `IT-QST-030` Wolhas Taschenuhr bei der Leiche am Stellwerksfenster bergen
- **Belohnung:** 5.000 XP · 30.000 ₭ · REP +0,04

> **OFFER – Wolha:** „Mein Mann war Stellwerker. Er ist noch da oben. Die Uhr an seiner Weste war ein Hochzeitsgeschenk. Er braucht sie nicht mehr. Ich schon.“\
**TURNIN – Wolha:** *(zieht sie auf, sie tickt)* „Läuft noch. Er hat sie jeden Sonntag geputzt. … Was guckst du? Raus, Kindchen.“

#### Q-WOL-01-03 · Kundenwunsch

- **Typ:** HANDIN\_FIR · **Abgabe:** 2× `IT-VAL-007` Heiligen-Ikone · 1× `IT-VAL-008` Schellackplatte „Moorlied“
- **Belohnung:** 6.000 XP · 50.000 ₭ · REP +0,03

> **OFFER – Wolha:** „Ich habe einen Kunden draußen, jenseits der Sperre. Er sammelt Ikonen und alte Musik. Er zahlt in Dollar. Ich zahle dich in Kron. So ist das Leben.“

#### Q-WOL-01-04 · Wegezoll

- **Typ:** KILL + MARK · **Zone:** Z03
- **Ziele:** 8 Plünderer im Waggon-Labyrinth eliminieren · 2 Straßensperren mit `IT-TOL-001` markieren
- **Belohnung:** 7.000 XP · REP +0,03 · `UNLOCK_SHOP` Weste Kl. 4 (LL2)

> **OFFER – Wolha:** „Banditen auf meiner Route. Sie nehmen Wegezoll. Ich nehme jetzt Wegezoll von ihnen. Du bist der Zolleintreiber.“

#### Q-WOL-01-05 · Gefälligkeit

- **Typ:** HANDIN\_FIR · **Abgabe:** 1× `IT-VAL-001` Bernsteinkette
- **Belohnung:** 8.000 XP · REP +0,05 · Tausch-Tier 2 (Waffen gegen Wertsachen)

> **OFFER – Wolha:** „Bernstein. Für meine Schwester. Frag nicht, ob ich eine Schwester habe.“

**Kapitel 2 – „Grenzgänger“ (LL2)**

#### Q-WOL-02-01 · Nebelpfad

- **Typ:** VISIT · **Zone:** Z05
- **Ziele:** 4 Schmuggler-Wegmarken (geschnitzte Eulen an Bäumen) finden · überleben
- **Belohnung:** 10.000 XP · REP +0,04 · `KEY-Z05-01` Schmugglerhütte · `IT-DOC-004` Karte „Grimmach“

> **OFFER – Wolha:** „Im Moorwald gibt es einen Pfad. Wer ihn kennt, kommt raus aus der Zone. Wer ihn nicht kennt, kommt ins Moor. Folge den Eulen.“

#### Q-WOL-02-02 · Das grüne Heft

- **Typ:** FIND\_EXTRACT · **Zone:** Z05 · **Benötigt:** `KEY-Z05-01`
- **Ziele:** `IT-QST-031` Schmuggelbuch aus dem Keller der Schmugglerhütte bergen
- **Belohnung:** 12.000 XP · 70.000 ₭ · REP +0,04

> **OFFER – Wolha:** „In dem grünen Heft steht, wer mir was schuldet. Viele Namen. Manche tot, manche nicht. Die Lebenden werden sich freuen, von mir zu hören.“

#### Q-WOL-02-03 · Zollfrei

- **Typ:** PLACE · **Zone:** Z03, Z05 · **Benötigt:** 2× `IT-QST-034` Schmuggelkiste (ausgegeben)
- **Ziele:** Kiste 1 unter dem Brückenpfeiler am Bahndamm ablegen · Kiste 2 im Hochstand „Alte Kanzel“ ablegen
- **Belohnung:** 14.000 XP · REP +0,05 · 90.000 ₭

> **OFFER – Wolha:** „Zwei Kisten, zwei Verstecke. Was drin ist? Liebe, Kindchen. Und ein bisschen Munition.“

#### Q-WOL-02-04 · Heilige Ware

- **Typ:** FIND\_EXTRACT · **Zone:** Z01
- **Ziele:** `IT-QST-033` Kiste Ikonen aus der Krypta von St. Veit bergen (+8 kg, Ausdauer!)
- **Belohnung:** 16.000 XP · REP +0,05 · 1× `IT-VAL-002` Abendmahlskelch

> **OFFER – Wolha:** „Der Pfarrer von St. Veit hat die Ikonen vor der Evakuierung versteckt. Er ist jetzt der Anführer der Grauen, sagt man. Er wird sie nicht vermissen.“\
**TURNIN – Wolha:** „Schwer, was? Sünden wiegen immer mehr als Gold.“

#### Q-WOL-02-05 · Freie Fahrt (Entscheidung)

- **Typ:** DIALOG / HANDIN / KILL
- **Option A – Bestechen:** 250.000 ₭ an Wolha abgeben, sie besticht die Wache · REP Wolha +0,03 · REP Rask +0,02
- **Option B – Posten ausschalten:** 3 Wache-Posten am Bahndamm eliminieren · REP Wolha +0,07 · REP Rask -0,10 · `SET_FLAG` `FLAG_WOL_BLUT`

> **Wolha:** „Rasks Leute blockieren meinen Bahndamm. Ich kann sie bezahlen oder … entfernen lassen. Du entscheidest, Kindchen. Ich bin alt. Ich habe keine Zeit für Gewissen.“

**Kapitel 3 – „Blut ist dicker“ (LL3)**

#### Q-WOL-03-01 · Familienfoto

- **Typ:** FIND\_EXTRACT · **Zone:** Z03
- **Ziele:** `IT-QST-032` Foto der Zwillinge vom Schreibtisch im Stellwerk bergen
- **Belohnung:** 18.000 XP · REP +0,04

> **OFFER – Wolha:** „Du hast die Zwillinge Hartung gesehen? Die mit den Schrotflinten? … Das sind meine Enkel. Jonas und Tobi. Auf dem Stellwerk liegt ein Foto von uns dreien. Bring es mir.“

#### Q-WOL-03-02 · Wiedersehen

- **Typ:** VISIT + DIALOG · **Zone:** Z03 · **Benötigt:** `IT-QST-032` im Inventar
- **Ziele:** Keller des Zollamts betreten · nicht schießen · Foto vorzeigen
- **Belohnung:** 20.000 XP · REP +0,05 · Zwillinge Hartung werden für diesen Spieler neutral (bis Spieler schießt)

> **Jonas Hartung:** „Waffe runter, oder du frisst Schrot. … Woher hast du das Foto? Oma? Oma lebt?“\
**Tobi Hartung:** „Sag ihr, wir kommen nicht. Hier unten sind wir wer. Draußen sind wir zwei Kinder ohne Eltern.“

#### Q-WOL-03-03 · Ausrüstung für die Jungs

- **Typ:** HANDIN\_ANY · **Abgabe:** 2× Weste Kl. 4 (beliebig) · 60× Schrotmunition 12/70 Flechette · 4× `IT-MED-010`
- **Belohnung:** 22.000 XP · REP +0,04

> **OFFER – Wolha:** „Wenn sie nicht kommen wollen, sollen sie wenigstens nicht sterben. Westen, Munition, Verband. Alles, was eine Großmutter so schickt.“

#### Q-WOL-03-04 · Die Zollkammer

- **Typ:** FIND\_EXTRACT · **Zone:** Z03 · **Benötigt:** `KEY-Z03-09` (Geschenk der Zwillinge nach 03-02, oder Drop vom Boss)
- **Ziele:** Zolltresor öffnen · Wolhas alten Schmuggelvorrat bergen (Kiste mit 3× `IT-VAL-006`, Inhalt bleibt beim Spieler)
- **Belohnung:** 25.000 XP · REP +0,05

> **OFFER – Wolha:** „In der Zollkammer liegt mein Notgroschen von vor dreizehn Jahren. Behalte ihn. Ich will nur wissen, dass ihn niemand anders hat.“

#### Q-WOL-03-05 · Heimkehr

- **Typ:** ESCORT · **Zone:** Z03 · **Voraussetzung:** Zwillinge neutral (nicht getötet)
- **Ziele:** Jonas Hartung vom Zollamt zum Extract „Bahndamm-Durchlass“ begleiten · Jonas muss überleben
- **Belohnung:** 30.000 XP · REP +0,08 · `IT-COS-004` Abzeichen „Eulenpfad“ · `TITLE` „Kindchen“
- **Alternative bei getöteten Zwillingen:** Quest wird zu „Trauerfall“: Erkennungsmarken beider abgeben → halbe Belohnung, REP +0,02, Wolha-Preise dauerhaft +5 %

> **TURNIN – Wolha:** *(umarmt Jonas, schaut über seine Schulter)* „Einer ist da. Einer bleibt. Das ist mehr, als ich gestern hatte. Du bist kein Kindchen mehr. Du bist Familie. Das ist teurer.“

**Kapitel 4 – „Letzter Handel“ (LL4)**

#### Q-WOL-04-01 · Rarität

- **Typ:** HANDIN\_FIR · **Abgabe:** 1× `IT-VAL-012` Bernsteinfigur „Falter“
- **Belohnung:** 40.000 XP · 3 Graumarken · REP +0,05

> **OFFER – Wolha:** „Es gibt eine Figur aus Bernstein, ein Falter. Velmor hat sie ihren Direktoren geschenkt. Wer sie hat, kann damit jeden ORDNA-Offizier bestechen. Ich will eine.“

#### Q-WOL-04-02 · Der große Deal (Entscheidung, exklusiv)

- **Typ:** PLACE · **Zone:** Z01 · `exclusive_with: [Q-RAS-04-05]`
- **Ziele:** Rasks Patrouillenplan (aus seinem Bunker kopiert) in den ORDNA-Briefkasten am Rathaus legen
- **Belohnung:** 60.000 XP · 10 Graumarken · 500.000 ₭ · `SET_FLAG` `FLAG_WACHE_VERRATEN` (Wache feindlich in Z01, Wolha-Preise -15 %) · Tobi Hartung darf ausreisen (Lore)

> **Wolha:** „ORDNA bietet mir eine Ausreise für Tobi. Dafür will Valks Nachfolger Rasks Patrouillenplan. Ich weiß, was das heißt. Ich bin eine alte Frau mit einem Enkel in der Hölle. Machst du es?“\
**ACCEPT – Spieler:** „Für Tobi.“ → **Wolha:** „Für Tobi. Und der Rest von uns muss damit leben.“\
**DECLINE – Spieler:** „Nicht auf Kosten der Wache.“ → **Wolha:** „Dann finde ich einen anderen Weg. Oder einen anderen Berger.“ *(Quest wird gesperrt, `Q-RAS-04-05` bleibt offen)*

#### Q-WOL-04-03 · Graumarkt

- **Typ:** HANDIN\_ANY · **Abgabe:** 20 Graumarken (kumulativ, über Endgame)
- **Belohnung:** `UNLOCK_SHOP` Graumarkt (rotierendes Unique-Sortiment) · `TITLE` „Schmuggelkönig/in“

> **OFFER – Wolha:** „Jetzt, wo du Familie bist, zeige ich dir den Graumarkt. Dort kaufen nur Leute, die es sich verdient haben. Und die zahlen nicht in Kron.“

### 9.2 Kommandant Elias Rask (`TR-RAS`) – „Hochwasser“

Roter Faden: Rask will ORDNA vom Staudamm vertreiben. Sein Plan, den Damm zu sprengen, würde den Moorwald fluten. Der Spieler entscheidet in `Q-RAS-04-03`.

**Kapitel 1 – „Vereidigung“ (LL1)**

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-RAS-01-01` | Dienstmarke | FIND\_EXTRACT, Z01 | `KEY-Z01-03` (ausgegeben), `IT-QST-040` aus der Asservatenkammer | 8.000 XP · REP +0,03 |
| `Q-RAS-01-02` | Nachtstreife | KILL, Z01, `cond.time=night` | 12 Plünderer | 10.000 XP · 50.000 ₭ · REP +0,03 |
| `Q-RAS-01-03` | Nachschub | HANDIN\_FIR | 2× `IT-TEC-005` · 3× `IT-BAR-008` · 2× `IT-MED-007` | 12.000 XP · REP +0,04 · Helm Kl. 4 |
| `Q-RAS-01-04` | Vorposten | MARK, Z05 | 3 ORDNA-Posten am Waldrand | 12.000 XP · REP +0,04 |
| `Q-RAS-01-05` | Damm in Sicht | VISIT, Z05 | Aussichtspunkt „Eisentaler Kanzel“, 60 s mit Fernglas beobachten | 15.000 XP · `UNLOCK_ZONE` Z06 |

> **OFFER Q-RAS-01-01 – Rask:** „Ilka sagt, du bist brauchbar. Ich entscheide das selbst. Meine alte Dienstmarke liegt im Revier. Hol sie. Das ist kein Gefallen. Das ist ein Test.“\
**TURNIN Q-RAS-01-01 – Rask:** „Die hat mir der Bürgermeister an die Brust gesteckt. Zwanzig Jahre Dienst. … Test bestanden. Weggetreten.“\
**OFFER Q-RAS-01-05 – Rask:** „Von der Kanzel aus siehst du den Damm. Zähl die Wachen, merk dir die Türme. Ab morgen gehst du da rein.“

**Kapitel 2 – „Frontlinie“ (LL2)**

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-RAS-02-01` | Erstschlag | KILL, Z06 | 15 ORDNA-Soldaten | 18.000 XP · 80.000 ₭ · REP +0,04 |
| `Q-RAS-02-02` | Dienstplan | FIND\_EXTRACT, Z06 | `IT-QST-043` aus der Wachstube | 18.000 XP · REP +0,04 |
| `Q-RAS-02-03` | Baupläne | FIND\_EXTRACT, Z06 | `IT-QST-041` aus dem Planschrank der Verwaltung | 20.000 XP · REP +0,05 |
| `Q-RAS-02-04` | Maskerade | MULTI, Z06 | 3× `IT-DOC-002` abgeben · 5 ORDNA-Offiziere mit Schalldämpfer | 22.000 XP · `UNLOCK_CRAFT` `IT-GEA-004` ORDNA-Uniform |
| `Q-RAS-02-05` | Gefallene | FIND\_EXTRACT, Z06 | 4× `IT-QST-045` Erkennungsmarke der Wache | 20.000 XP · REP +0,05 · `TITLE` „Heimbringer“ |

> **OFFER Q-RAS-02-05 – Rask:** „Vier meiner Leute liegen am Damm. Ich will ihre Marken. Ihre Mütter wollen wissen, dass sie nicht weggelaufen sind.“\
**TURNIN Q-RAS-02-05 – Rask:** *(legt die Marken in eine Munitionskiste mit vielen anderen)* „Siebenundvierzig. Jetzt einundfünfzig. Danke, Berger.“

**Kapitel 3 – „Belagerung“ (LL3)**

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-RAS-03-01` | Sprengmeister | HANDIN\_FIR | 4× Handgranate · 2× `IT-TEC-005` · 1× `IT-TEC-001` | 24.000 XP · REP +0,04 |
| `Q-RAS-03-02` | Brückenkopf | SURVIVE, Z06 | 3 Raids überleben mit je ≥ 5 ORDNA-Kills | 28.000 XP · 150.000 ₭ · REP +0,05 |
| `Q-RAS-03-03` | Echo-3 | ESCORT, Z06 | Echo-3 aus dem Gefangenenzelt zum Extract „Schleuse“ bringen | 30.000 XP · REP +0,06 · Echo-3 wird Funk-NPC |
| `Q-RAS-03-04` | Schaltzentrale | VISIT, Z06, `cond.gear=ordna_uniform` | Turbinensteuerung unentdeckt betreten | 28.000 XP · `KEY-Z06-02` |
| `Q-RAS-03-05` | Rasks Plan | DIALOG | Rasks Plan anhören | 10.000 XP · schaltet `Q-RAS-04-xx` frei |

> **Rask (Q-RAS-03-05):** „Ich will ehrlich sein. Wir können Valk nicht vertreiben. Aber wir können den Damm aufmachen. Das Wasser spült die Basis weg. Und ja, der Moorwald wird geflutet. Brandt hat seine Hütte da unten. Und die Schmuggler. Ich bin kein Heiliger. Ich bin Polizist. Ich will, dass es aufhört.“\
**Spieler (Option):** „Und die Leute im Moor?“ → **Rask:** „Warnen wir sie. Wenn du willst. Das ist dein Teil.“

**Kapitel 4 – „Hochwasser“ (LL4)**

#### Q-RAS-04-01 · Valk

- **Typ:** KILL (Boss) · **Zone:** Z06 · teilt Fortschritt mit `Q-BRA-04-04`
- **Ziele:** Oberst Valk eliminieren · `IT-QST-061` Befehlstablet bergen
- **Belohnung:** 45.000 XP · 300.000 ₭ · REP +0,08 · Fortschritt `Q-MAIN-4-01`

> **OFFER – Rask:** „Valk. Ich will ihn nicht lebend. Ich will sein Tablet. Darauf ist alles, was ORDNA hier geplant hat.“

#### Q-RAS-04-02 · Warnung

- **Typ:** HANDIN\_ANY · **an `TR-FOR` abgeben** · optional (beeinflusst 04-03)
- **Abgabe:** 3× `IT-TEC-011` Handfunkgerät an Förster Brandt
- **Belohnung:** 15.000 XP · REP Förster +0,06 · Moorwald-Bewohner werden evakuiert (halbiert Strafen aus Option A)

> **Förster:** „Rask will das Tal fluten. Und schickt mir Funkgeräte. Wie aufmerksam. … Ich nehme sie. Für die anderen. Ich bleibe.“

#### Q-RAS-04-03 · Der Damm (Entscheidung)

- **Typ:** PLACE · **Zone:** Z06 · **Benötigt:** `IT-QST-042` Sprengsatz „C-Kit“ ×3, `KEY-Z06-02`
- **Option A – Fluten:** 3 Sprengsätze an den Turbinenpfeilern · `SET_FLAG` `FLAG_DAMM_GEFLUTET` · REP Rask +0,10 · REP Förster -0,15 (-0,05 wenn `Q-RAS-04-02` erledigt) · Z05 Südteil überflutet (neue Tauch-Lootspots)
- **Option B – Turbinen sabotieren:** 3 Sprengsätze im Steuerraum · ORDNA verliert Strom und zieht ab, kein Hochwasser · REP Rask +0,03 · REP Förster +0,08 · `SET_FLAG` `FLAG_DAMM_DUNKEL`
- **Belohnung (beide):** 50.000 XP · 400.000 ₭

> **TURNIN – Rask (A):** „Das Wasser kam in vier Minuten. Die Basis ist weg. … Ich habe Brandts Hütte von hier aus gesehen. Sie stand noch. Gerade so.“\
**TURNIN – Rask (B):** „Du hast es anders gemacht als befohlen. Es hat funktioniert. Ich hasse es, wenn Leute recht haben, die nicht auf mich hören.“

#### Q-RAS-04-04 · Aufräumen

- **Typ:** KILL · **Zone:** Z06 · **Voraussetzung:** `Q-RAS-04-03`
- **Ziele:** 10 ORDNA-Elitesoldaten (Restkommando) eliminieren
- **Belohnung:** 40.000 XP · REP +0,05 · Rüstung Kl. 6 „Schleusenwärter“ im Sortiment

#### Q-RAS-04-05 · Ehrenwache (exklusiv)

- **Typ:** SURVIVE · `exclusive_with: [Q-WOL-04-02]` · **Bedingung:** `cond.no_death`
- **Ziele:** 3 Raids in Folge in Z01 überleben, dabei je 1 Wache-Patrouille begleiten (in Nähe bleiben)
- **Belohnung:** 60.000 XP · REP +0,10 · `IT-COS-005` Abzeichen „Kaltenbrucher Wache“ · `TITLE` „Wachmann/-frau“ · Wache wird in Z01 Verbündeter (feuert auf Spielerfeinde)

> **OFFER – Rask:** „Ich will dich vereidigen. Nicht als Berger. Als einen von uns. Geh drei Nächte mit meinen Leuten Streife. Wenn sie danach sagen, du gehörst dazu, dann gehörst du dazu.“\
**TURNIN – Rask:** „Sie sagen, du gehörst dazu. Ich sage: Willkommen zu Hause.“

### 9.3 Förster Matthis Brandt (`TR-FOR`) – „Der Wald vergisst nichts“

Kurz-Questline (Kapitel 1, 5 Quests) als Vorlage für Erweiterungs-Händler. Kapitel 2–4 sind als Slots reserviert (`Q-FOR-02-xx` ff.).

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-FOR-01-01` | Wildwechsel | VISIT, Z05, Morgendämmerung | 3 Wildwechsel besuchen, Spuren untersuchen | 10.000 XP · REP +0,04 |
| `Q-FOR-01-02` | Wildkamera | FIND\_EXTRACT, Z05 | 4× `IT-QST-050` von Hochständen | 14.000 XP · REP +0,05 · Jagdgewehr |
| `Q-FOR-01-03` | Probe ⏱ | FIND\_EXTRACT, Z05 | `IT-QST-051` innerhalb 20 Min. extrahieren | 16.000 XP · REP +0,05 |
| `Q-FOR-01-04` | Fallensteller | CRAFT + PLACE | 3 Tellereisen craften, an markierten Stellen auslegen | 15.000 XP · `UNLOCK_CRAFT` Tellereisen |
| `Q-FOR-01-05` | Lottes Tuch | FIND\_EXTRACT, Z02 | `IT-QST-052` aus dem Lager der Grauen | 25.000 XP · REP +0,08 · `IT-GEA-006` Ghillie „Moorgeist“ · startet `Q-MAIN-4-02` |

> **OFFER Q-FOR-01-01 – Förster:** „Die Hirsche laufen falsch. Seit dem Gas. Erst im Kreis, dann ins Moor. Sieh dir die Spuren an. Morgens, wenn der Boden weich ist.“\
**OFFER Q-FOR-01-05 – Förster:** „Meine Tochter heißt Lotte. Sie hat bei Velmor gearbeitet. Sie ist eine von denen jetzt. Den Grauen. Sie trägt ein rotes Halstuch, das ich ihr geschenkt habe. Wenn du es findest, weiß ich, wo sie schläft. Tu ihr nichts.“\
**TURNIN Q-FOR-01-05 – Förster:** *(riecht am Tuch, schweigt lange)* „Sie lebt. Sie riecht nach Rauch und nach Werk. Aber sie lebt. Nimm den Umhang. Im Moor sieht dich damit keiner mehr.“

## 10. Hauptstory – „Graufalter“ (5 Akte, 19 Quests)

Die Hauptstory verbindet alle Händlerlines: Der Spieler findet Dr. Leonhard Sieg, den Erfinder von Graufalter, im Bunker Kellerfalter und entscheidet am Ende, wer den Graufalter-Kern bekommt. Vier Enden, jedes verändert die nächste Saison.

```mermaid
flowchart TD
  A1["Akt I · Ankunft"] --> A2["Akt II · Spuren (4 Notizen)"]
  A2 --> A3a["Akt III · Zuhören"]
  A2 --> A3b["Akt III · Angreifen"]
  A3a --> A4a["Akt IV · Frieden (G-1 an Lotte)"]
  A3a --> A4b["Akt IV · Feuer (Grauen-Nest)"]
  A3b --> A4b
  A3b -. "nur über Lotte" .-> A4a
  A4a --> A5["Akt V · Bunker Kellerfalter"]
  A4b --> A5
  A5 -->|Q-MAIN-5-05| E1["Morgenrot – Kern an Ilka"]
  A5 --> E2["Offenlegung – Kern an Zeiger"]
  A5 --> E3["Graumarkt – Kern an Wolha"]
  A5 --> E4["Asche – Kern an Rask"]
```

Wer in Akt III zuhört, kann in Akt IV noch beide Wege wählen; wer angreift, kommt zum Frieden nur über Lotte. Alle Wege laufen in Kellerfalter zusammen, erst dort entscheidet sich das Ende.

### 10.1 Akt I – „Ankunft“ (Tutorial, Level 1–5)

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-1-01` | Erster Atemzug | SURVIVE, Z01 | ersten Raid überleben und extrahieren | 1.000 XP · Startrucksack |
| `Q-MAIN-1-02` | Der Junge am Markt | DIALOG, Z01 | Kalle Ruß finden, 1× `IT-BAR-002` Kaffee geben | 1.500 XP · Hinweis-System freigeschaltet |
| `Q-MAIN-1-03` | Drei Türen | META | je 1 Quest bei Brauer, Ilka und Zeiger abschließen | 3.000 XP · `TITLE` „Berger“ |

> **Kalle Ruß:** „Du bist neu. Neue sterben schnell. Aber für Kaffee erzähl ich dir, wer hier was weiß. Der Brauer weiß Waffen. Die Schwester weiß Medizin. Der Zeiger weiß alles, aber er sagt’s nicht umsonst.“

### 10.2 Akt II – „Spuren“ (ab `Q-ZEI-02-03`)

Vier Notizen von Dr. Sieg, verteilt über die Zonen. Jede Notiz enthält einen lesbaren Lore-Text (Kapitel 12.3).

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-2-01` | Erste Seite | FIND\_EXTRACT, Z02 | `IT-QST-017` in Siegs Büro (Verwaltung, 3. OG) | 12.000 XP |
| `Q-MAIN-2-02` | Visite beim Chefarzt | FIND\_EXTRACT, Z04 | `IT-QST-018` im Chefarztbüro | 12.000 XP |
| `Q-MAIN-2-03` | Fracht | FIND\_EXTRACT, Z03 | `IT-QST-019` im Zollamt-Archiv | 12.000 XP |
| `Q-MAIN-2-04` | Fluchtweg | FIND\_EXTRACT, Z05 | `IT-QST-020` in der Schmugglerhütte (Wolhas Route!) | 12.000 XP |
| `Q-MAIN-2-05` | Zusammensetzen | DIALOG | alle 4 Notizen Zeiger zeigen, dann Ilka | 20.000 XP · enthüllt „Kellerfalter“ |

> **Zeiger (2-05):** „Sieg hat Graufalter nicht als Waffe entwickelt. Als Dünger. Gegen Schädlinge. Velmor hat’s dann an ORDNA verkauft. Und als es ausgelaufen ist, ist Sieg in einen Bunker namens Kellerfalter abgehauen. Mit dem einzigen stabilen Kern.“\
**Ilka (2-05):** „Wenn Sieg den Kern hat, hat er auch die Heilung. Oder die nächste Katastrophe. Wahrscheinlich beides.“

### 10.3 Akt III – „Der Pfarrer“ (LL3)

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-3-01` | Graue Zone | VISIT, Z02 | Kesselhaus (Kirche der Grauen) erreichen | 15.000 XP |
| `Q-MAIN-3-02` | Predigt | DIALOG, Z02 | Pater Anselm anhören **oder** angreifen | 20.000 XP |
| `Q-MAIN-3-03` | Mikrofilm | MULTI | `IT-QST-044` erhalten (Geschenk nach Zuhören + 3× `IT-MED-010` **oder** Boss-Kill) | 25.000 XP |

> **Pater Anselm:** „Du kommst mit Waffen in mein Haus. Alle kommen mit Waffen. Wir waren Schlosser, Laboranten, Köchinnen. Velmor hat uns vergiftet und ORDNA hat uns gejagt. Und jetzt kommst du. Was willst du, Berger?“\
**Spieler – Zuhören:** „Ich suche Dr. Sieg.“ → **Anselm:** „Dann suchen wir dasselbe. Bring Medizin für meine Leute, und ich gebe dir, was ich von ihm habe.“\
**Spieler – Angreifen:** → Bossfight startet, alle Grauen in Z02 für 3 Raids aggressiv, Option „Frieden“ in Akt IV nur noch über Lotte möglich (schwerer).

### 10.4 Akt IV – „Die Wahl“ (LL3–LL4)

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-4-01` | Valks Tablet | HANDIN + FIND\_EXTRACT, Z06 | `IT-QST-061` an Zeiger · Valks Safe öffnen · `IT-QST-070` Fragment A bergen | 30.000 XP |
| `Q-MAIN-4-02` | Lotte | DIALOG, Z02 | Lotte Brandt im Lager der Grauen treffen (Halstuch `IT-QST-052` mitnehmen) | 25.000 XP |
| `Q-MAIN-4-03` | Frieden oder Feuer | Entscheidung | siehe unten | 50.000 XP |

**Q-MAIN-4-03 – Optionen**

- **Option A – Feuer:** Grauen-Nest im Kesselhaus zerstören (15 Graue + Pater Anselm, falls lebend) · `IT-QST-072` Fragment C aus Anselms Truhe · REP Rask +0,08 · REP Förster -0,20 · REP Ilka -0,08
- **Option B – Frieden:** 5× `IT-MED-031` Gegenmittel G-1 an Lotte übergeben (benötigt `Q-ILK-04-05`) · Lotte gibt `IT-QST-072` · `SET_FLAG` `FLAG_GRAUE_FRIEDEN` · REP Ilka +0,08 · REP Förster +0,10 · REP Rask -0,03

> **Lotte Brandt:** „Mein Vater schickt dich. Er hat mir das Tuch zum Achtzehnten geschenkt. … Ich bin keine Gefangene. Ich bin hier, weil ich hier gebraucht werde. Ich habe bei Velmor die Proben beschriftet. Ich wusste, was drin war. Wenn ihr ein Gegenmittel habt, gebt es uns. Dann gebe ich euch den letzten Code.“

### 10.5 Akt V – „Kellerfalter“ (Endgame, LL4)

| ID | Name | Typ | Ziele | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-MAIN-5-01` | Drei Schlüssel | HANDIN | `IT-QST-070`, `071`, `072` an Zeiger | 40.000 XP · `UNLOCK_ZONE` Z08 |
| `Q-MAIN-5-02` | Abstieg | VISIT, Z08 | Ebene 1 und 2 durchqueren, Aufzug zu Ebene 3 aktivieren | 40.000 XP |
| `Q-MAIN-5-03` | Der Chemiker | DIALOG / ESCORT, Z08 | Dr. Sieg finden, entscheiden | 50.000 XP |
| `Q-MAIN-5-04` | Herz des Falters | KILL (Endboss), Z08 | Prototyp K-7 zerstören, `IT-QST-090` bergen und extrahieren | 80.000 XP |
| `Q-MAIN-5-05` | Wem gehört der Kern? | DIALOG, Ende | Graufalter-Kern einem Händler übergeben | Saison-Ende (10.6) |

**Q-MAIN-5-03 – Dr. Sieg**

> **Dr. Sieg:** „Sie sind also der Berger, der meine Notizen gesammelt hat. Ordentliche Arbeit. Ich habe vierzehn Monate in diesem Bunker gesessen und versucht, das Gegenmittel zu vollenden. Der Kern ist da unten, in K-7. K-7 lässt niemanden ran. Nicht einmal mich.“\
**Option A – Evakuieren (ESCORT):** Sieg zum Extract bringen → er hilft Ilka (Crafting G-1 ohne `IT-QST-013`) · REP Ilka +0,05\
**Option B – Zurücklassen:** „Sie bleiben hier.“ → keine Folgen außer Lore\
**Option C – Hinrichten:** Sieg erschießen → REP Rask +0,05 · REP Ilka -0,10 · Sieg droppt `IT-DOC-006` „Siegs letzte Formel“

### 10.6 Die vier Enden (`Q-MAIN-5-05`)

| Ende | Kern geht an | Weltfolge nächste Saison | Belohnung |
| --- | --- | --- | --- |
| **Morgenrot** | Ilka | Kontaminationszonen schrumpfen um 50 %, Graue werden Händler-Fraktion | `TITLE` „Morgenrot“ · Unique-Gasmaske „Sonnenfalter“ |
| **Offenlegung** | Zeiger | Velmor-Konzern verklagt, ORDNA zieht Truppen ab, aber neue PMC „HALDE“ kommt | `TITLE` „Whistleblower“ · Funkscanner Stufe 2 |
| **Graumarkt** | Wolha | Graufalter wird verkauft, neue gefährlichere Kontaminationsevents, riesiger Graumarkt | 25 Graumarken · 2.000.000 ₭ · `TITLE` „Sündenbock“ |
| **Asche** | Rask (vernichten) | Bunker Kellerfalter versiegelt, Wache kontrolliert Z01 und Z06 | `TITLE` „Asche“ · Rüstung Kl. 6 „Aschenwache“ |

Das Ende, das die meisten Spieler eines Servers wählen, wird zum **kanonischen Ende** der nächsten Saison (Community-Event, Kapitel 11.3).

## 11. Wiederholbare Quests & Events

Wiederholbare Aufträge halten das Spiel nach den Questlines am Laufen: täglich 3 Aufträge pro freigeschaltetem Händler, wöchentlich 1 großer Auftrag, dazu zeitlich begrenzte Events.

### 11.1 Tägliche Aufträge (Pool, zufällig gezogen)

Werte in eckigen Klammern werden beim Ziehen gewürfelt und skalieren mit Spielerlevel.

| ID | Händler | Name | Ziel | Belohnung |
| --- | --- | --- | --- | --- |
| `R-BRA-01` | Brauer | Schießstand | \[8–20\] Gegner mit \[Waffenklasse\] in \[Zone\] | XP, ₭, 1 Munitionspack |
| `R-BRA-02` | Brauer | Leergut | \[2–4\]× `IT-BAR-010` oder `IT-BAR-008` | ₭, REP +0,01 |
| `R-BRA-03` | Brauer | Zielwasser | \[3–6\] Kopfschüsse auf ORDNA | Waffenmod (zufällig) |
| `R-ILK-01` | Ilka | Sanitätskoffer | \[3–6\] Medizin-Items (FIR) beliebiger Art | ₭, Medizin |
| `R-ILK-02` | Ilka | Messfahrt | Dosimeter an \[2–3\] Messpunkten in Z02/Z04 | XP, REP +0,01 |
| `R-ILK-03` | Ilka | Erste Hilfe | \[5–10\] Mal sich selbst oder Teammitglied heilen im Raid | XP |
| `R-ZEI-01` | Zeiger | Altmetall | \[2–5\] `TEC`-Items | ₭, Funkmarker |
| `R-ZEI-02` | Zeiger | Lauschposten | Funkmarker an \[Ort\] in \[Zone\] platzieren | XP, Intel-Mappe |
| `R-ZEI-03` | Zeiger | Stromausfall | \[1–2\] Generatoren in \[Zone\] einschalten | XP, REP +0,01 |
| `R-WOL-01` | Wolha | Tauschgeschäft | \[1–3\] `VAL`-Items | $ oder Graumarke (5 %) |
| `R-WOL-02` | Wolha | Paket | Paket in \[Zone\] am \[Ort\] ablegen | ₭ |
| `R-RAS-01` | Rask | Streife | \[10–25\] ORDNA in \[Z06/Z03\] | XP, Munition |
| `R-RAS-02` | Rask | Aufklärung | \[Ort\] in \[Zone\] 30 s beobachten | Intel, REP +0,01 |
| `R-FOR-01` | Förster | Jagdschein | \[2–4\] Wildtiere (mutiert) in Z05 erlegen | Fleisch (Proviant), Fell (Tausch) |

**Regeln:** Reroll kostet 10 % der Belohnung in ₭. Abbruch kostet REP -0,01. Nach 7 Tagen in Folge erledigten Dailys gibt es eine **Treuekiste** (zufällige Wertsache + 1 Graumarke).

### 11.2 Wöchentliche Aufträge

| ID | Name | Ziel | Belohnung |
| --- | --- | --- | --- |
| `R-WEEK-01` | Großreinemachen | 50 ORDNA in beliebigen Zonen | 1 Graumarke · Rüstungskiste |
| `R-WEEK-02` | Der Sammler | 5 verschiedene `VAL`-Items abgeben | 2 Graumarken |
| `R-WEEK-03` | Bosshatz | 1 Boss eliminieren (beliebig) | Boss-Loot-Kiste · 1 Graumarke |
| `R-WEEK-04` | Überlebenskünstler | 5 Raids überleben ohne Tod | 1 Graumarke · Medizinkiste |
| `R-WEEK-05` | Lieferkette | je 1 Daily bei 4 verschiedenen Händlern | REP +0,02 bei allen 4 |

### 11.3 Saison-Events (Vorlagen)

| Event-ID | Name | Dauer | Ablauf | Belohnung |
| --- | --- | --- | --- | --- |
| `EV-01` | **Gasnacht** | 3 Tage | Graufalter-Wolke zieht über Z01. Alle müssen Gasmasken tragen. Community-Ziel: 10.000 Gasfilter an Ilka. | Unique-Filter „Nachtluft“, Ilka-Preise -10 % |
| `EV-02` | **Konvoi-Woche** | 7 Tage | Doppelte ORDNA-Konvois in Z03. Peilsender-Quest wiederholbar. | Konvoi-Kisten, Graumarken |
| `EV-03` | **Hochwasser** | 5 Tage | Nur bei `FLAG_DAMM_GEFLUTET`: Tauchgang zur versunkenen ORDNA-Waffenkammer. | Unique-Waffe „Schleuse“ |
| `EV-04` | **Sankt-Veit-Messe** | 2 Tage | Waffenruhe in Z01: kein PvP am Marktplatz, Wanderhändler, Schießwettbewerb | Kosmetik „Kirmes“ |
| `EV-05` | **Der Falter fliegt** | Saisonfinale | Community wählt per Abgaben (`Q-MAIN-5-05`) das kanonische Ende | Titel + Weltzustand nächste Saison |
| `EV-06` | **Wildes Jagen** | 4 Tage | Mutierte Hirsche in Z05, Förster zahlt doppelt | Ghillie-Variante |

## 12. Endgame & Geheimnisse

Das Endgame besteht aus dem Raid Bunker Kellerfalter (Z08), dem Endboss Prototyp K-7 und versteckten Geheimquests, die nirgends angekündigt werden.

### 12.1 Bunker Kellerfalter (Z08)

| Ebene | Name | Inhalt | Gefahr |
| --- | --- | --- | --- |
| 1 | **Schleuse** | Dekontaminationskammern, Wachräume, ORDNA-Restkommando | ORDNA-Elite, Gasfallen |
| 2 | **Archiv & Labore** | Velmor-Akten, Laborloot (`IT-TEC-007`, `IT-MED-007`), Schlüsselkarten-Türen | Selbstschussanlagen, Stromausfälle |
| 3 | **Kernhalle** | Dr. Sieg (Wohnquartier), Prototyp K-7, Graufalter-Kern | Endboss, permanentes Gas (G-1 oder Maske Pflicht) |

- **Zugang:** nur mit allen 3 Fragmenten (`IT-QST-070` – `072`); nach Abschluss von `Q-MAIN-5-01` dauerhaft betretbar.
- **Raiddauer:** 35 Minuten, 1 Extract (Aufzugschacht) + 1 Geheimextract (siehe 12.4).
- **Gruppengröße:** empfohlen 2–4 Spieler, max. 5.

### 12.2 Endboss Prototyp K-7

K-7 ist eine automatisierte Schutzanlage um den Graufalter-Kern: drei Geschütztürme, ein zentrales Steuerungsmodul und Gasdüsen.

| Phase | Auslöser | Verhalten | Lösung |
| --- | --- | --- | --- |
| 1 – Wacht | Halle betreten | 3 Geschütztürme drehen langsam, Lichtkegel | Türme an Kabelverteilern einzeln abschalten (Interaktion 10 s) |
| 2 – Panik | 2 Türme aus | Gasdüsen fluten Halle, Sicht −60 % | G-1 nutzen oder Filter wechseln, Wärmebild hilft |
| 3 – Kern frei | alle Türme aus | Steuermodul fährt Panzerplatten hoch, Drohnen spawnen (4) | Steuermodul an 3 Schwachstellen treffen (Panzerbrechend, `IT-AMM-077`) |
| Abschluss | Modul zerstört | Kern-Behälter öffnet sich | `IT-QST-090` nehmen, 5 Minuten bis Notverriegelung |

### 12.3 Lore-Texte: Siegs Notizen

> **Notiz 1 (`IT-QST-017`):** „GF-Serie, Versuch 41. Die Verbindung zerlegt Chitin binnen Sekunden. Kein Schädling überlebt. Bei Säugetieren: Hautreizung, Desorientierung. Vertretbar. Der Vorstand ist begeistert. Ich bin es nicht mehr.“\
**Notiz 2 (`IT-QST-018`):** „Die Praktikantin Brandt hat Symptome. Ich habe sie ins Klinikum geschickt und die Akte fälschen lassen. Ich hätte es melden müssen. Vier Tage. Ich hatte vier Tage.“\
**Notiz 3 (`IT-QST-019`):** „ORDNA holt 40 Behälter über den Güterbahnhof. Als Dünger deklariert. Sie wissen genau, was es ist. Ich habe Valk die Hand geschüttelt. Seine Hand war kalt.“\
**Notiz 4 (`IT-QST-020`):** „Die Schmugglerin am Bahndamm bringt mich in den Moorwald. Von dort nach Kellerfalter. Ich nehme den einzigen stabilen Kern mit. Wenn ihn jemand findet: Er kann heilen. Oder alles beenden. Ich weiß nicht mehr, was davon besser wäre.“

*Hinweis:* Notiz 4 verrät, dass Wolha Sieg geholfen hat. Sie streitet es ab, außer der Spieler hat `Q-WOL-03-05` erfüllt (dann gesteht sie in einem `AFTER`-Dialog).

### 12.4 Geheimquests (nirgends angekündigt)

| ID | Name | Auslöser | Ziel | Belohnung |
| --- | --- | --- | --- | --- |
| `Q-SEC-01` | Das neunte Bett | Nach `FLAG_KLINIK_SAUBER` nachts auf Station 4 in Bett 9 „schlafen“ (Interaktion 30 s) | Traumsequenz, Kreidezeichen führen zu verstecktem Raum | Unique-Kette „Neun Perlen“ (Kosmetik), Lore |
| `Q-SEC-02` | Bierprobe | 5 verschiedene Bierflaschen-Sorten (versteckt in allen Zonen) zum Brauer bringen, ohne Quest | Brauer erkennt sie und erzählt Familiengeschichte | Rezept „Hagels Dunkles“ (+Ausdauer-Buff) |
| `Q-SEC-03` | Morsecode | Im Moorwald die Taschenlampe in Morse „SOS“ auf den Hochstand „Alte Kanzel“ richten | Förster antwortet, zeigt geheimen Extract „Wildschweinpfad“ | `UNLOCK_EXIT` dauerhaft |
| `Q-SEC-04` | Falter1988 | Siegs Passwort in einem beliebigen Terminal in Z08 eingeben | öffnet Siegs Privatsafe auf Ebene 2 | `IT-VAL-012` + Siegs Brille (Kosmetik) |
| `Q-SEC-05` | Glocken von St. Veit | Alle 3 Kirchenglocken in Z01 innerhalb von 60 s läuten (Schuss auf Glocke) | Graue in Z01 versammeln sich friedlich | Titel „Glöckner“ |
| `Q-SEC-06` | Echo-3s Geburtstag | Am 14. März (Echtzeit) mit Funkscanner Kanal 3 anhören | Echo-3 erzählt, wer er wirklich ist | Lore + Patch „Echo“ |

### 12.5 Prestige (nach Saisonende)

Nach Abschluss von `Q-MAIN-5-05` kann der Spieler **Prestige** wählen: Level, Inventar und Händlerstufen werden zurückgesetzt. Behalten werden Titel, Kosmetik, Wissen (Lore-Einträge) und 1 frei gewähltes Unique-Item. Jede Prestige-Stufe (P1–P5) schaltet eine zusätzliche Dialogzeile pro Händler frei („Du schon wieder? Ich hätte schwören können, du bist gestorben.“).

## 13. Datenformat, Templates & Erweiterung

Jede Quest, jedes Item und jeder Dialog wird als eigene JSON-Datei gespeichert. Die Engine lädt alle Dateien aus den Ordnern; neue Inhalte brauchen keinen Code, nur neue Dateien.

### 13.1 Ordnerstruktur

```
data/
  traders/        TR-BRA.json, TR-ILK.json …
  zones/          Z01.json … Z08.json
  items/
    qst/          IT-QST-001.json …
    val/ med/ tec/ bar/ doc/ key/ gea/ …
  quests/
    bra/          Q-BRA-01-01.json …
    ilk/ zei/ wol/ ras/ for/
    main/         Q-MAIN-1-01.json …
    repeatable/   R-BRA-01.json …
    secret/       Q-SEC-01.json …
  dialogs/
    de/           DLG-Q-BRA-01-01.json …
    en/           (Übersetzung, gleiche Keys)
  flags.json
  events/         EV-01.json …
```

### 13.2 Quest-Template (JSON)

```json
{
  "id": "Q-BRA-02-02",
  "trader": "TR-BRA",
  "chapter": 2,
  "name_key": "quest.bra.02.02.name",
  "type": "FIND_EXTRACT",
  "zone": ["Z03"],
  "requires": {
    "quests": ["Q-BRA-02-01"],
    "level": 15,
    "loyalty": { "TR-BRA": 2 },
    "flags": [],
    "blocks_flags": []
  },
  "exclusive_with": [],
  "fail_on": [],
  "time_limit_h": null,
  "objectives": [
    { "id": "o1", "kind": "INTERACT", "target": "Z03_WAGGON_14_CHAIN", "needs_item": "IT-TOL-003" },
    { "id": "o2", "kind": "FIND_EXTRACT", "item": "IT-QST-005", "count": 1 }
  ],
  "conditions": [],
  "rewards": [
    { "kind": "XP", "value": 12000 },
    { "kind": "REP", "trader": "TR-BRA", "value": 0.05 },
    { "kind": "UNLOCK_SHOP", "item": "IT-AMM-077", "loyalty": 3 }
  ],
  "choices": [],
  "dialog": "DLG-Q-BRA-02-02",
  "status": "DESIGN"
}
```

**Entscheidungs-Quests** nutzen `choices`: jede Option hat `id`, `label_key`, eigene `rewards` und optional `set_flags`, `exclusive_with`.

```json
"choices": [
  { "id": "A", "label_key": "quest.ras.04.03.a", "set_flags": ["FLAG_DAMM_GEFLUTET"],
    "rewards": [{ "kind": "REP", "trader": "TR-RAS", "value": 0.10 },
                { "kind": "REP", "trader": "TR-FOR", "value": -0.15 }] },
  { "id": "B", "label_key": "quest.ras.04.03.b", "set_flags": ["FLAG_DAMM_DUNKEL"],
    "rewards": [{ "kind": "REP", "trader": "TR-RAS", "value": 0.03 },
                { "kind": "REP", "trader": "TR-FOR", "value": 0.08 }] }
]
```

### 13.3 Item-Template (JSON)

```json
{
  "id": "IT-QST-005",
  "category": "QST",
  "name_key": "item.qst.005.name",
  "desc_key": "item.qst.005.desc",
  "size": [2, 2],
  "weight_kg": 6.5,
  "base_price": 0,
  "flags": { "quest_protected": false, "quest_unique": true, "fir_required": true, "shared_spawn": false },
  "spawns": [{ "zone": "Z03", "spawn_point": "Z03_WAGGON_14", "chance": 1.0 }],
  "decay_minutes": null,
  "icon": "icons/qst/ammo_crate_77.png",
  "status": "DESIGN"
}
```

### 13.4 Dialog-Template (JSON)

```json
{
  "id": "DLG-Q-BRA-03-05",
  "speaker": "TR-BRA",
  "nodes": [
    { "id": "OFFER", "text_key": "dlg.bra.03.05.offer",
      "options": [
        { "text_key": "dlg.bra.03.05.opt_a", "next": "A", "choice": "A" },
        { "text_key": "dlg.bra.03.05.opt_b", "next": "B", "choice": "B" }
      ] },
    { "id": "A", "text_key": "dlg.bra.03.05.reply_a", "end": true },
    { "id": "B", "text_key": "dlg.bra.03.05.reply_b", "end": true }
  ],
  "conditions": [
    { "node": "OFFER", "variant_if_flag": "FLAG_ILK_VERRATEN", "text_key": "dlg.bra.03.05.offer_alt" }
  ]
}
```

Texte liegen getrennt in `lang/de.json` (`"dlg.bra.03.05.offer": "Rask wird fragen …"`), damit Übersetzungen und Sprachaufnahmen dieselben Keys nutzen.

### 13.5 Status-Werte

`DESIGN` (nur im Dokument) → `DATA` (JSON angelegt) → `IMPL` (Mechanik eingebaut) → `VO` (vertont) → `QA` (getestet) → `LIVE` → ggf. `DEPRECATED`.

### 13.6 Checkliste für neue Inhalte

**Neuer Händler**

1. Kürzel wählen (3 Buchstaben, frei in Tabelle 3.1).
2. Profil nach Muster 3.2 schreiben: Vorgeschichte, Stimme, Geheimnis, Gegenspieler, typischer Satz.
3. Freischalt-Quest bei einem bestehenden Händler anlegen (`UNLOCK_TRADER`).
4. Kapitel 1 mit 5 Quests nach Muster 9.3 (Förster) anlegen.
5. Mindestens 1 Verbindung zur Hauptstory oder zu einem anderen Händler.
6. Daily-Pool mit 1–3 `R-<KÜRZEL>-xx` ergänzen.

**Neue Quest**

1. Nächste freie Nummer im Kapitel.
2. Typ aus 4.2, Bedingungen aus 4.2, Belohnung aus 4.3 und Richtwerte aus 14.1.
3. Mindestens `OFFER` + `TURNIN`-Dialog.
4. Neue Items zuerst in Kapitel 5 eintragen.
5. Status `DESIGN` setzen.

**Neues Item**

1. Nächste freie Nummer in der Kategorie, Nummern nie wiederverwenden.
2. Größe, Wert, Fundort, Seltenheit, Flags festlegen.
3. Bei Questitems: Quest-ID eintragen.

## 14. Balancing, Roadmap & offene Punkte

Questlines liefern etwa 80 % des Rufs, der für die nächste Loyalitätsstufe nötig ist; die restlichen 20 % kommen aus Dailys. So bleibt die Questline der Hauptweg, ohne dass Spieler bei schlechtem Loot hängen bleiben.

### 14.1 Belohnungs-Richtwerte pro Kapitel

| Kapitel | Spielerlevel | XP pro Quest | ₭ pro Quest | REP pro Quest | Abgabewert (Items) |
| --- | --- | --- | --- | --- | --- |
| K1 (LL1) | 1–14 | 2.000–9.000 | 10.000–50.000 | +0,02–0,04 | ≤ 40.000 ₭ |
| K2 (LL2) | 15–25 | 8.000–20.000 | 40.000–120.000 | +0,03–0,06 | ≤ 150.000 ₭ |
| K3 (LL3) | 26–37 | 16.000–35.000 | 70.000–200.000 | +0,04–0,08 | ≤ 400.000 ₭ |
| K4 (LL4) | 38+ | 25.000–60.000 | 150.000–500.000 | +0,05–0,10 | ≤ 1.000.000 ₭ |
| Story Akt V | 40+ | 40.000–80.000 | Saisonbelohnung | – | – |

**Faustregeln**

- Belohnung (₭ + Item-Marktwert) = 1,5–2,5 × Abgabewert, damit sich Abgaben lohnen.
- Pro Kapitel max. 1 Zeitlimit-Quest und max. 1 `cond.no_death`-Quest.
- `shared_spawn`-Items nur in Zonen mit ≥ 3 möglichen Spawnpunkten oder als Respawn nach 15 Min.
- Boss-Kills nie als einzige Bedingung einer Pflicht-Quest für die Hauptstory ohne Alternative (siehe `Q-MAIN-3-03`).
- Entscheidungs-Quests: die „moralisch bequeme“ Option gibt weniger Ruf, aber nie einen Spielnachteil, der Progression blockiert.

### 14.2 Questanzahl (Stand dieses Dokuments)

| Bereich | Quests |
| --- | --- |
| Brauer | 20 |
| Ilka | 20 |
| Zeiger | 20 |
| Wolha | 18 |
| Rask | 20 |
| Förster | 5 |
| Hauptstory | 19 |
| Geheimquests | 6 |
| **Summe fest** | **128** |
| Dailys (Pool) | 14 |
| Weeklys (Pool) | 5 |
| Events | 6 |

### 14.3 Erweiterungs-Roadmap

| Phase | Inhalt | Neue IDs (reserviert) |
| --- | --- | --- |
| 1 – Grundspiel | Kapitel 1 aller Händler, Akt I–II, Z01, Z03, Z04, Z05 | wie oben |
| 2 – Mittelspiel | Kapitel 2–3, Akt III, Z02, Z06 | wie oben |
| 3 – Endspiel | Kapitel 4, Akt IV–V, Z07, Z08, Bosse | wie oben |
| 4 – Förster komplett | `Q-FOR-02` – `04`, Lotte als Nebenfigur, Mutanten-Jagd | `IT-QST-053` – `059` |
| 5 – Die Grauen als Händler | neuer Händler `TR-GRA` (Pater Anselm oder Lotte, je nach Ende) | `Q-GRA-xx`, `IT-QST-100` – `119` |
| 6 – Neue Zone „Salzbergwerk Tannfeld“ | Z09, unterirdisch, Dunkelheit-Mechanik | `KEY-Z09-xx` |
| 7 – Rivalen-PMC „HALDE“ | Folgesaison nach Ende „Offenlegung“ | `Q-HAL-xx` |

### 14.4 Nachträge zum Item-Katalog

Diese Items werden in den Questlines verwendet und gehören in Kapitel 5:

| ID | Name | Typ | Quest |
| --- | --- | --- | --- |
| `IT-QST-007` | Brief „Letzte Mahnung“ | ausgegeben | `Q-BRA-03-03` |
| `IT-QST-008` | Trojaner-Stick | ausgegeben | `Q-ZEI-04-05` |
| `IT-QST-009` | Luftfilter-Kartusche (×3) | ausgegeben | `Q-ILK-04-04` |
| `IT-QST-016` | Testserum T-1 | ausgegeben | `Q-ILK-03-05` |
| `IT-QST-034` | Schmuggelkiste (×2) | ausgegeben | `Q-WOL-02-03` |
| `IT-QST-045` | Erkennungsmarke der Wache | Fund, Z06 | `Q-RAS-02-05` |
| `IT-TEC-011` | Handfunkgerät | Fund/Kauf, 1×2, 8.000 ₭ | `Q-RAS-04-02` |
| `IT-DOC-006` | Siegs letzte Formel | Drop Dr. Sieg | `Q-MAIN-5-03` (Option C) |

### 14.5 Offene Fragen

- PvP-Modus oder PvE-only? `shared_spawn` und Konkurrenz um Questitems setzen PvP voraus.
- Gilt der Weltzustand (Flags) pro Spieler oder serverweit? Empfehlung: pro Spieler, außer Saisonfinale.
- Wie viele Stunden soll eine komplette Saison dauern? Richtwert: 120–180 Spielstunden bis Akt V.
- Sprachaufnahmen für alle Dialoge oder nur Schlüsselszenen (Entscheidungen, Enden)?
- Währungssymbol ₭ (Kron) final oder eigenes Icon?
