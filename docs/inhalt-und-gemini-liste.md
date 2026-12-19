# Bestandsliste, Gemini-Aufträge und Lücken (Stand 2026-12-18, Nachtrag 2026-12-19)

> **Nachtrag 19.12.:** Die aktuelle, nach Wichtigkeit sortierte Liste von dem, was ich (Claude) von dir brauche, steht in `Icon Dump/Anforderungen/ICON-LISTE.md` (Icons, Händler-Porträts, Shop-Kacheln, Munition, Visiere) und am Ende von `Icon Dump/Anforderungen/UI-ANFORDERUNGEN.md` (gemalte Raster, Händlerfenster, HUD, Schrift, Referenzbilder, Audio). Dieser Abschnitt unten ist der Stand vom 18.12. und teils überholt: Rucksäcke und Munition gibt es inzwischen, Händler (Quartermaster plus drei Spezialhändler, Barter vorbereitet), Lager als Raster, Trading-Shop. Offen bleiben Munitionsarten, Visiere, Gebäude-Level, Gegnertypen, Karten.

Alle Namen im Spiel sind englisch, diese Doku ist deutsch. Zahlen stammen aus den Assets (`Assets/_Project/ScriptableObjects`).

## 1. Was es im Spiel gibt

### Gegner
| Name | HP | Tempo | Erkennung | Abstand | Anlegezeit | Waffe |
|---|---|---|---|---|---|---|
| Scavenger (Ranged) | 40 | 3,5 m/s | 14 m | 6 bis 9 m | 0,35 s | Scrap Pistol (Gegner): 8 Schaden, 1,4 s, Reichweite 11 |

Im Raid stehen 4 davon, jeder mit anderem Look (Kapuze, Helm, Brille, Weste, Schal, Bart). Laut GDD fehlen noch 5 Typen und die Bosse (siehe 4.).

### Waffen (Spieler)
| Item | Klasse | Seltenheit | Schaden | Feuerrate | Reichweite | Geschosstempo | Streuung | Verkauf |
|---|---|---|---|---|---|---|---|---|
| Scrap Pistol | Pistol | Common | 10 | 0,45 s | 11 | 22 | 3° | 10 |
| Dust Revolver | Pistol | Uncommon | 26 | 0,8 s | 13 | 26 | 1,5° | 90 |
| Rattler SMG | Pistol | Rare | 7 | 0,11 s | 10 | 24 | 8° | 250 |
| Hunting Rifle | Rifle | Epic | 48 | 1,1 s | 21 | 38 | 0,5° | 600 |
| Dustline AR | Rifle | Legendary | 15 | 0,14 s | 17 | 32 | 3° | 1500 |

Nahkampf (Melee) ist im GDD vorgesehen und noch nicht gebaut.

### Rüstung
| Item | Slot | Seltenheit | Schutz | Verkauf |
|---|---|---|---|---|
| Work Helmet | Kopf | Common | 8 % | 20 |
| Scrap Vest | Körper | Common | 12 % | 25 |
| Trail Boots | Füße | Uncommon | 5 % | 30 |

### Verbrauchsgüter
| Item | Seltenheit | Heilung | Stapel | Verkauf | Kaufpreis |
|---|---|---|---|---|---|
| Bandage | Common | 25 | 10 | 5 | 12 |
| Energy Bar | Common | 15 | 10 | 6 | 15 |
| Painkillers | Common | 40 | 10 | 10 | 25 |
| Medkit | Uncommon | 70 | 5 | 18 | 45 |
| Adrenaline Shot | Rare | 50 | 3 | 45 | nicht käuflich |

### Materialien
| Item | Seltenheit | Stapel | Verkauf |
|---|---|---|---|
| Scrap | Common | 50 | 2 |
| Cloth | Common | 50 | 3 |
| Metal | Uncommon | 50 | 5 |
| Electronics | Rare | 30 | 12 |

### Wertsachen (nur zum Verkaufen)
| Item | Seltenheit | Stapel | Verkauf |
|---|---|---|---|
| Silver Locket | Uncommon | 5 | 60 |
| Old Watch | Rare | 5 | 40 |
| Gold Ring | Epic | 5 | 120 |

### Rezepte (Schmieden)
| Ergebnis | Zutaten | Münzen |
|---|---|---|
| Trail Boots | 8 Cloth, 2 Metal | 50 |
| Work Helmet | 8 Metal, 4 Scrap | 60 |
| Scrap Vest | 10 Cloth, 6 Scrap | 80 |
| Dust Revolver | 8 Scrap, 4 Metal | 150 |
| Rattler SMG | 12 Metal, 6 Electronics | 400 |
| Hunting Rifle | 20 Metal, 4 Cloth, 8 Electronics | 900 |
| Dustline AR | 30 Metal, 15 Electronics, 1 Old Watch | 2500 |

### Lootbare Container im Raid (neu)
| Container | Items | Suchzeit | Inhalt (Schwerpunkt) |
|---|---|---|---|
| Supply Crate | 2 bis 5 | 2,0 s | Scrap, Cloth, Metal, Verbandszeug, selten Weste oder Helm |
| Toolbox | 2 bis 4 | 1,8 s | Metal, Scrap, Electronics, sehr selten Uhr oder Ring |
| Suitcase | 2 bis 4 | 2,2 s | Cloth, Wertsachen, Essen, Stiefel |
| Weapon Case | 2 bis 3 | 3,0 s | Waffen, Rüstung, Metal |
| Medical Box | 2 bis 4 | 2,0 s | Bandage, Painkillers, Medkit, Adrenaline |
| Duffel Bag | 3 bis 6 | 2,4 s | alles ein bisschen |

Ablauf: hingehen, "Search" tippen, Spieler hockt 2 s (mal Skill-Faktor), Deckel klappt auf, Items erscheinen einzeln im Fenster (1 s je Item, mal Skill-Faktor). Das Spiel läuft weiter. Laufen, Zielen oder Wegtreten bricht die Suche ab.

**Skill Searching:** Stufe 1 bis 10, jede Stufe 7 % schneller (Suche und Enthüllen), minimal 40 % der Grundzeit. XP: 12 fürs Öffnen, dazu je Fund nach Seltenheit 10 / 18 / 35 / 70 / 140 / 250. XP pro Stufe: 60, dann +40 je Stufe. Wird gespeichert.

### NPCs im Hub
| NPC | Ort | Aufgabe | Look |
|---|---|---|---|
| Gatekeeper | Raid Gate | Raid starten | Helm, Buzz Cut, schwarz, Weste |
| Quartermaster | Händlerstand | Verbrauchsgüter kaufen | Cap, grün, Schürze |
| Tailor | Schneiderzelt | Kosmetik kaufen | Dutt, gold |
| Camp Elder | Ältestenplatz | Tagesbelohnung | Cowboyhut, Bart |

### Gebäude (baubar, je 5 Level laut GDD, Level noch nicht gebaut)
Weapon Forge (7x6), Armor Forge (7x6), Storage (6x6), Container/Locker (4x4). Alle haben jetzt vier Wände, Dach und zwei Eingänge.

### Dekoration (Bau-Shop)
Banner, Barrel (30), Campfire (120), Fence (20), Bench (80), Crate (30), Potted Tree (90), Sandbags (60), Tent (150), Lamp (60).

### Kosmetik
Haare: Short, Buzz, Long (200), Mohawk (400), Bun (250). Hüte: Cap (150), Beanie (150), Cowboy (300), Goggles (10 Kristalle), Scout Helmet (8 Kristalle). Oberteile: Grey, Blue, Green, Red (je 100), Black (150), Gold Jacket (12 Kristalle). Hosen: Work Pants, Brown (100), Black (100), Camo (200). Rucksäcke: Small (250), Hiking (500), Scout (12 Kristalle).

### Effekte (neu)
Mündungsfeuer mit Licht, Leuchtspur, Einschläge, Todesexplosion, Schadenszahlen, Rückstoß, Kamera-Shake, Hit-Stop, Warnleuchte der Gegner, Brandflecken, rote Rand-Warnung mit Herzschlag unter 40 % HP, Kill-Serien (DOUBLE KILL bis RAMPAGE), Ausweich-Staub mit Whoosh. Alle Sounds sind synthetisiert und sollten später durch echte Aufnahmen ersetzt werden.

## 2. Gemini-Aufträge

Technik wie in `Icon Dump/Anforderungen/ICON-LISTE.md`: PNG, transparent, 512 x 512, Motiv füllt ca. 80 %, dunkle Kontur 3 px `#1E2230`, Licht von oben links, kein Text im Bild, weicher Low-Poly-Look, Items leicht schräg von oben, UI-Symbole frontal und flach. Palette: Dunkelblau `#1E2230`/`#2A2F45`, Orange `#F2A33A`, Gold `#F2C94C`, Kristallblau `#5CC8FF`, Grün `#5ED97B`, Rot `#D9534F`.

**Gemeinsamer Vorspann für jeden Auftrag** (einmal in die Anfrage kopieren):
> Erzeuge ein einzelnes Spiel-Icon, 512 x 512 Pixel, transparenter Hintergrund, im Stil eines sauberen, weichen Low-Poly-Mobile-Spiels (wie Clash of Clans, leicht abgenutzt, post-apokalyptisch aber freundlich). Dunkle Kontur von etwa 3 Pixeln in der Farbe #1E2230. Weiches Licht von oben links, leichte Schattierung, kräftige aber nicht zu gesättigte Farben. Das Motiv füllt etwa 80 Prozent der Fläche, mit freiem Rand. Kein Text, keine Buchstaben, kein Hintergrundkasten, kein Boden-Schatten außerhalb des Motivs. Ansicht: leicht schräg von oben (Isometrie).

### 2.1 Neues Scrap-Icon (ersetzt das jetzige, das man nicht erkennt)
Datei: `item_scrap.png`
> Motiv: ein kleiner, klar erkennbarer Haufen Schrott. Vorn und groß ein rostig-braunes Zahnrad mit sechs deutlichen Zähnen und einem Loch in der Mitte. Dahinter schräg eine verbogene graue Metallplatte mit zwei Schrauben, daneben eine einzelne große Sechskantschraube mit Mutter und ein kurzes verbogenes Rohrstück. Farben: Rost-Orange `#B5642E`, Stahlgrau `#8A95A3`, dunkles Grau `#4B525D`, ein heller Glanzpunkt auf jedem Teil. Wichtig: wenige große Teile statt vieler kleiner, klare Silhouette, hoher Kontrast zum Hintergrund, auch in 64 Pixeln noch als "Schrott" lesbar.

### 2.2 Aktions- und UI-Symbole (neu)
| Datei | Beschreibung für Gemini |
|---|---|
| `act_search.png` | Frontal, flach. Eine Hand von oben, die in eine offene Kiste greift, aus der ein kleiner goldener Funke aufsteigt. Alternativ: Lupe vor einer Holzkiste. Orange und Gold auf Dunkelblau-Kontur. Dieses Symbol steht auf dem orangen "Search"-Knopf (jetzt fehlt es und eine Kiste springt ein). |
| `skill_searching.png` | Frontal, flach. Eine Lupe mit goldenem Rahmen, in der Linse ein kleines Schloss, das aufspringt. Kristallblaue Lupen-Linse, Gold für Rahmen. Für die Skill-Anzeige. |
| `ui_slot_hidden.png` | Ein Item-Feld, quadratisch, 256 x 256, abgerundete Ecken, dunkelblau (`#2A2F45`) mit feinem helleren Rand und einem großen blassen Fragezeichen-Symbol ohne Buchstabenform (zwei Punkte und ein Bogen) in Hellgrau-Blau. Noch ungeöffnetes Fach. |
| `fx_search_bar.png` | 9-Slice, 256 x 48, Ecken 20 px. Eine Fortschrittsleiste: dunkle, eingedellte Rinne mit schmalem goldenem Rand. Die Füllung kommt aus dem Spiel. |
| `ui_streak_banner.png` | 9-Slice, 512 x 128, Ecken 40 px. Ein schräg geschnittenes, leicht aufgeraut wirkendes Banner in Dunkelblau mit orangem Streifen oben und unten, für Schriftzüge wie "DOUBLE KILL". Mitte einfarbig. |

### 2.3 Container-Symbole (für Karte, Fenster und Kompass später)
Jeweils frontal-isometrisch, geschlossen, mit Deckel.
| Datei | Beschreibung |
|---|---|
| `ct_supply_crate.png` | Hölzerne Vorratskiste, braune Latten, zwei dunkle Querbretter, weißes Schablonenfeld mit rotem Balken, ein Brecheisen auf dem Deckel. |
| `ct_toolbox.png` | Roter Werkzeugkasten mit Metallgriff oben, zwei silbernen Verschlüssen, ein Schraubenschlüssel liegt obenauf. |
| `ct_suitcase.png` | Brauner Lederkoffer mit goldenen Eckbeschlägen und zwei goldenen Schnallen, kleiner weißer Anhänger am Griff. |
| `ct_weapon_case.png` | Flacher olivgrüner Waffenkoffer, schwarze Rippen, gelber Streifen, zwei silberne Verschlüsse, schwarzer Griff. |
| `ct_medical_box.png` | Weiße Erste-Hilfe-Box mit rotem Kreuz vorn, schwarzem Griff und zwei Verschlüssen. |
| `ct_duffel_bag.png` | Olivgrüne Reisetasche, liegende Walze, zwei helle Gurte, gelbes Namensschild, Reißverschluss oben. |

### 2.4 Bereits geplante Wünsche aus früheren Listen
Die Listen in `Icon Dump/Anforderungen` sind abgearbeitet. Neu hinzugekommen ist nur das oben Genannte. Wenn Items dazukommen (siehe 4.), brauchen sie je ein Icon nach demselben Vorspann.

## 3. Was Claude noch einbaut, sobald die Grafiken da sind
`item_scrap.png` ersetzt das alte Scrap-Icon am Item-Asset. `act_search.png` kommt auf den Search-Knopf (`UiKit.UiIcon("act_search")`, bis dahin springt `ui_crate` ein). `skill_searching.png` und `ui_slot_hidden.png` kommen ins Containerfenster. Die Container-Symbole sind für eine spätere Karte gedacht.

## 4. Was noch fehlt (laut GDD und aus dem Spielgefühl)
- **Gegner:** nur 1 von 6 Typen. Es fehlen 2 weitere Fernkämpfer, Tank, Nahkämpfer (Melee), Explosiver. Dazu Bosse an festen Stellen. Außerdem Wegfindung und Deckung.
- **Waffen:** Nahkampf fehlt. Keine Munition, kein Nachladen, keine Waffenmodule (Electronics wird nur als Material verbraucht).
- **Maps:** nur ein Platzhalter-Raid. GDD: Valeria Village (leicht), Tungelheim Suburbs (mittel), Tungelheim Industrial Zone (schwer) mit Zonen, mehreren Extraktionspunkten, Raid-Timer 3 bis 8 min und Lärm.
- **Container im Raid:** nur im Raid platziert, noch keine Schlösser, Schlüssel oder Fallen. Kein zufälliges Platzieren je Raid, die 16 Plätze sind fest.
- **Skills:** nur "Searching". Der Skill-Baum aus dem GDD (3 Zweige, 12 Skills) fehlt, ebenso eine Skill-Anzeige im Profil. Skillpunkte pro Level gibt es nur als Zahl.
- **Basis:** Gebäude-Level 1 bis 5, Upgrades und Bauzeit (Plan B5), Raid-Vorbereitung (B6), Versicherung, Container-Kapazität. Kein Wirtschaftskreislauf mit Premium-Shop.
- **Items:** keine Munition, keine Granaten oder Fallen, keine Taschen/Rucksäcke als Ausrüstung (Rucksack ist nur Kosmetik), keine Schlüssel, keine Quest- oder Ereignis-Items.
- **UI:** keine Karte, keine Anzeige der Waffenklasse im Raid, kein Einstellungsfeld für Lautstärke der neuen Effekte, kein Tutorial, keine Ladeanzeige.
- **Audio:** alles synthetisiert. Es gibt keine Musik, keine Schritte, keine UI-Klicks, keine Umgebungsgeräusche.
- **Technik:** Android-/iOS-Module sind am Mac nicht installiert (am PC schon). Erster Gerätetest und Performance-Budget stehen aus (Gras ist ein verschmolzenes Mesh mit ca. 40k Dreiecken, die Effekte sind sparsam, aber nicht auf einem Gerät gemessen).
- **Raid-Look:** Bäume, Container und Felsen haben keine Kollision (kommt mit der Navigation). Die Hub-Räume sind noch glatt gebaut, der raue Wellblech-und-Bretter-Look der Referenz fehlt.
- **Gameplay-Balance:** alle Werte sind Platzhalter (Loot-Raten, Preise, Schaden, Skill-Kurve).
