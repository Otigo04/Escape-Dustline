# Kartenplan: Haldenmark

Stand 23.12.2026. Die Karten stehen im Code in `Scripts/Raid/RaidMaps.cs`, die Regel fürs Freischalten in `Scripts/Raid/RaidMapAccess.cs`, die Weltkarte zeigt `RaidWindow` (Bild: `tools/blender/make_world_map.py`, Vorschau: `docs/devlog/world-map/`).

## 1. Name der Region

**Haldenmark** (Konstante `RaidMaps.Region`). „Mark“ ist ein altes Wort für Grenzland, „Halden“ sind die Schlacke- und Abraumberge der Schmelze, der Minen und des Steinbruchs. Der Name klingt nach derselben Gegend wie Tungelheim und lässt sich auch auf Englisch sprechen. Die **Dustline** bleibt, was sie im Kanon ist: der staubige Grenzstreifen zwischen Valeria (Westen) und Tungelheim (Osten). Er läuft sichtbar durch die Karte, der Checkpoint steht darauf.

Alternativen: **Dornmark** (kürzer, aber nah an „Denmark“) und **Tungel Basin** (sachlich, das Becken des Flusses Tungel).

## 2. Die Karten

12 Karten, 11 spielbar (Hollow Mine ab Dezember 2026), 1 angekündigt. 10 davon öffnen bis Level 20, die letzten zwei brauchen zusätzlich die Hauptstory.

| Nr. | ID | Name | Thema | Schwierigkeit | Level | Zusatz | Boss | Besonderheit |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `valeria` | Valeria Village | Bauerndorf | leicht | 1 | – | Scrap Warlord | Einstieg, **spielbar** |
| 2 | `suburbs` | Tungelheim Suburbs | Vorstadt | mittel | 4 | – | Block Captain | begehbare Häuser, **spielbar** |
| 3 | `fields` | Harvest Fields | Felder, Silos | mittel | 7 | – | The Reaper | hoher Weizen versteckt alle, Staubsturm, **spielbar** |
| 4 | `industrial` | Tungelheim Industrial Zone | Fabriken | schwer | 10 | – | Foreman, Dynamo, Compactor | Stockwerke, Maschinen, **spielbar** |
| 5 | `depot` | Tungelheim Depot | Güterbahnhof | mittel | 12 | – | The Switchman | Züge fahren nach Plan, Beute auf dem Zug, **spielbar** |
| 6 | `quarry` | Kestrel Quarry | Steinbruch | mittel | 14 | – | The Powderman | drei Terrassen, Sprengungen öffnen Wege, Seilbahn, Brecher, lose Blöcke, Falken |
| 7 | `harbor` | Rust Harbor | Hafen | schwer | 15 | – | The Dschungelmungel | ein U um ein Wasserbecken, man fährt selbst Boot; Frachter, Neonstraße, Aquarium, Containerdorf, schwimmendes Kasino, Urwald; Harpunen, Wasserwerfer, Fischnetze; **kein Nachschub**; im Bau |
| 8 | `oldtown` | Old Tungelheim | Altstadt | schwer | 17 | – | The Bullnuss | Häuserkampf auf drei Ebenen, Dächer, Tramtunnel; die Rathausuhr übertönt Lärm und öffnet Stundentüren, **ruft aber keine Gegner**; kein Nachschub, **spielbar** |
| 9 | `forest` | Blackpine Forest | Winterwald auf der Hochebene | schwer | 18 | – | The Poacher | Schnee, Fußspuren, brechendes Eis, Schlitten, Wölfe, Fallen, **spielbar** |
| 10 | `mine` | Hollow Mine | Bergwerk unter Tage | sehr schwer | 20 | – | The Lampman | immer dunkel, die Lampe verrät dich; eine Ebene aus Kammern und Stollen; lauter Aufzug, Geisterzug, singende Kristalle; kein Nachschub, **spielbar** |
| 11 | `checkpoint` | Checkpoint Zero | Grenzfestung | schwer | 22 | `Q-MAIN-4-03` (The Foreman) | Paulingo | Reise von West nach Ost durch eine begehbare Mauer: fünf Wege hindurch, Suchscheinwerfer, Alarm schließt das Tor und weckt die Wandgeschütze, **ruft aber niemanden**; Mohnfeld mit Minen, Visum für den Ausgang drüben; kein Nachschub |
| 12 | `signal` | Signal Mountain | Funkstation | schwer | 25 | `Q-MAIN-5-02` (Whose Loot Is It?) | The Announcer | Sender nacheinander abschalten |

Die neuen Bosse und die Stimme auf dem Signal Mountain sind Vorschläge und stehen noch nicht im Questline-Masterplan. Dessen Akt VI (10.7) deutet die Stimme nur an.

### Warum liegt in Blackpine Schnee?

Blackpine liegt im Norden der Region: eine Hochebene über den Suburbs, neben Old Tungelheim und im Schatten der Berge. Deshalb fährt eine Gondel hinauf. Die kalte Luft sammelt sich dort oben wie in einer Schüssel, der Schnee bleibt liegen, während unten im Süden der Weizen reift. Tungelheim wurde im Winter geräumt. Unten ging dieser Winter vorbei, oben ist er geblieben: Der Wintermarkt steht noch so da, wie ihn alle verlassen haben. Auf der Weltkarte ist Blackpine darum das einzige weiße Hochland.

### Warum ist die Kestrel Quarry so hell und so warm?

Der Steinbruch liegt ganz im Süden der Region, wo es heiß und trocken ist. Blackpine liegt genau am anderen Ende. Der Boden ist heller Kalkstein, er wirft das Licht zurück, und in der Grube steht die Luft. Der See ist türkis, weil feiner Kalkstaub im Wasser schwebt; giftig ist er nicht. Aus diesem Stein wurde Tungelheim gebaut: das Rathaus, der Bahnhof, die Mauer von Checkpoint Zero. Darum ist das Loch so groß, und darum fehlt der halbe Berg. Die drei Terrassen sind die Arbeitsebenen, der Haul Road ist der Weg der Muldenkipper. Der Name kommt von den Turmfalken (englisch *kestrel*) in den Wänden. Auf der Terrasse steht ein vierzehn Meter hoher Falke aus Stein, noch halb im Block: Jonas Rieker hat ihn in seinen Mittagspausen gehauen, und niemand hat ihn fertig gemacht (Questline-Masterplan, 10.12). Es soll die hellste Karte im Spiel werden, das Gegenbild zum dunklen Winterwald im Norden.

### Warum wächst in Rust Harbor ein Urwald?

Weil Obst schneller verdirbt als Menschen. In der letzten Nacht sollte die MS Halden 213 Hafenleute hinausbringen, aber zuerst durfte der Bananendampfer „Queen of Bananas“ anlegen. Der Leuchtturm war zehn Minuten aus, das Schiff fuhr im Nebel auf den Kai und versperrte die Ausfahrt. Niemand fuhr. Die Leute zogen in Container, sangen Karaoke und lebten einen Winter lang von Bananen, während die Ladung keimte. Der Koch blieb an Bord und goss sie, das ist **The Dschungelmungel** (Questline-Masterplan, 10.16). Kräne, die Container versetzen, gibt es nicht (Orhan, 23.12.2026), und es kommt kein Nachschub: Was geräumt ist, bleibt geräumt.

### Warum schlägt in Old Tungelheim noch die Uhr?

Die Altstadt ist das Herz von Tungelheim, älter als die Vorstadt und die Fabriken. Die Rathausuhr hat ein Werk zum Aufziehen, jeden Abend muss jemand hinauf. Das macht Bruno Nussbaum, „The Bullnuss“, früher Kraftmensch und Türsteher am Rathaus: Der Bürgermeister bat ihn in der Nacht der Räumung, die Tür zu halten, er sei in einer Stunde zurück (Questline-Masterplan, 10.13). **Die Uhr ruft niemanden.** Früher stand hier „jede volle Stunde Verstärkung“ und als Boss „The Mayor“. Das gilt nicht mehr (Orhan, 23.12.2026): Alle Gegner sind von Anfang an da, geräumt bleibt geräumt, damit man in Ruhe looten kann. Der Schlag hilft dem Läufer, denn 14 Sekunden lang hört niemand seine Schüsse. Einen Bürgermeister gibt es am Ende trotzdem: Das Camp wählt den Läufer.

### Warum ist die Grenze von Checkpoint Zero noch zu?

Ist sie nicht. Sie wurde für drei Tage geschlossen. Der Befehl kam als Tonband, das man jeden Morgen um sieben abspielen sollte, „bis Sie von uns hören“. Also waren es jeden Morgen wieder drei Tage, die Schlange wurde länger, und um die drei Tage herum wuchs eine Mauer aus dem Stein der Kestrel Quarry. Darum steht im Westen eine kleine Stadt aus Autos und Zelten, und auf der anderen Seite sind bis heute die Tische gedeckt (Questline-Masterplan, 10.14). **Der Alarm ruft niemanden:** Er schließt das Tor und weckt die Wandgeschütze, aber alle Gegner (20 bis 28) sind von Anfang an da, und was geräumt ist, bleibt geräumt. Die anderen vier Wege durch die Mauer bleiben offen.

Der Boss ist **Paulingo**, der Einzige, der nicht in der Schlange stand: Er hat die Bank von Tungelheim ausgeraubt und wollte drüben reich sein, aber dort war alles umsonst. Nun wirft er auf dem Festplatz Molotows. Nur in seinem Kampf kommen Gegner dazu, von Orhan so gewünscht: kleine Maskierte, höchstens drei zugleich und acht insgesamt, die den Platz nicht verlassen.

### Warum brennt in der Hollow Mine noch Licht?

Weil einer zählt. Osric Hale war der Lampenmeister: Morgens gab er jedem Bergmann eine Lampe und eine Messingmarke, abends zählte er die Marken. Am Tag der Räumung blieb der Aufzug stehen, und einundvierzig Marken fehlten. Er ging hinunter, um die Leute zu holen, „back for supper“. Sie waren aber längst draußen, durch den alten Stollen hinter den Kristallen, und jeder dachte, ein anderer sagt es ihm (Questline-Masterplan, 10.17). Seitdem zündet er die Lampen an und zählt: das ist **The Lampman**. Wer eine Lampe trägt, ist für ihn einer, der noch nicht oben ist. Wer keine Marke hat, ist ein Dieb.

Der frühere Plan mit drei Ebenen gilt nicht mehr: Alles liegt auf **einer Ebene**, in Kammern und Stollen (`MinePlan.cs`, Entwurf in `docs/superpowers/specs/2026-12-25-hollow-mine-design.md`). Es ist immer Nacht, und niemand kommt nach: 20 bis 26 Gegner sind von Anfang an da, geräumt bleibt geräumt.

### Wie schnell kommt man da hin?

XP-Summe aus der Formel in `PlayerProfile`: Level 4 = 1.620, Level 10 = 12.582, Level 20 = 71.972, Level 25 = 130.392. Tage aus der Simulation (`docs/analyse-progression.md`, 4.3, Szenario „fix“, Median; dort gab es noch keine Kartensperre):

| Spielertyp | Tag 7 | Tag 30 | Tag 90 |
| --- | --- | --- | --- |
| Gelegenheit | Level 8 | Level 16 | Level 25 |
| Regelmäßig | Level 13 | Level 26 | Level 37 |

Ein regelmäßiger Spieler hätte also nach rund drei bis vier Wochen alles offen. Bis neue Karten gebaut sind, liegt zwischen Suburbs (4) und Industrial (10) die einzige echte Lücke.

## 3. Größe: passen 12 Karten in 1 GB?

**Gemessen** (Dev-APK vom 21.12., 166,7 MB, noch ohne Industrial):

| Teil | Im APK | Entpackt |
| --- | --- | --- |
| Valeria (`sharedassets2`) | 29,0 MB | 65,8 MB |
| Suburbs (`sharedassets3`) | 28,0 MB | 69,8 MB |
| alles andere (Code, Engine, Icons, Ton, Camp) | rund 110 MB | – |

Fast alles an einer Karte sind Meshes (168 von 259 MB Inhalt im Build-Report), Texturen teilen sich die Karten.

**Geschätzt** für den Stand heute: Quelldateien der Karte (Meshes, Szene, NavMesh) mit gzip gepackt. Für die Dateien vom 21.12. trifft das den echten Build im Schnitt auf 4 % (59,5 statt 57,0 MB; einzeln +12 % bei Valeria, −4 % bei Suburbs).

| Karte | gzip heute | erwartet im APK |
| --- | --- | --- |
| Valeria | 23,6 MB | ca. 23 MB |
| Suburbs | 22,9 MB | ca. 22 MB |
| Industrial | 19,8 MB | ca. 19 MB |

Dazu Minimap und Kartenbild, zusammen ca. 2 MB. **Planwert je Karte: 30 MB**, mit Luft für eigene Bauteile, Boss und Umgebungsgeräusche.

| Posten | MB | Art |
| --- | --- | --- |
| Grundspiel heute | 110 | gemessen (Dev-Build, Release wird kleiner) |
| Musik, Sprache, Umgebung | 120 | Annahme |
| mehr Waffen, Ausrüstung, Icons, Figuren, Animationen | 170 | Annahme |
| Puffer 20 % für Entpacktes, Updates und Fehler | 200 | Annahme |
| **bleibt für Karten** | **400** | 400 / 30 = **13 Karten** |
| 12 Karten × 30 | 360 | Plan, Summe also ca. 960 MB inklusive Puffer |

12 passen, mehr nur, wenn die Karten kleiner werden. Der größte Hebel sind gleiche Bauteile als Instanzen statt fest verschmolzener Meshes (`docs/morgen.md`, Abschnitt 0). Der Engpass ist aber die Bauzeit, nicht der Speicher.

**Regel:** Eine Karte über 30 MB im APK wird verkleinert, bevor die nächste beginnt. Nach jeder neuen Karte einen APK bauen und hier eintragen. Vor dem Release die Größengrenzen des Play Store prüfen: Ein Spiel dieser Größe braucht voraussichtlich Asset-Packs (Play Asset Delivery).

## 4. Was sich wiederverwenden lässt, und die Reihenfolge

Budget in MB im APK (geschätzt). Gebaut wird nicht streng nach Level, sondern so, dass zuerst die Lücke 4 bis 10 schließt und viel vom vorhandenen Baukasten genutzt wird.

| Bau | Karte | Budget | Vorhanden | Neu zu bauen |
| --- | --- | --- | --- | --- |
| 1 | Harvest Fields | 20 | Valeria-Kit komplett (Scheune, Silo, Windmühle, Heu, Zäune) | **fertig** (22.12.2026): Weizen, 5 Events, Erntefest, Kathedrale. APK-Größe noch nicht gemessen |
| 2 | Tungelheim Depot | 25 | Industrial: Züge, Wagen, Gleise, Signale, Container, Hallen | **fertig** (22.12.2026): fahrende Züge, Drehscheibe, 5 Events, The Switchman. APK-Größe noch nicht gemessen |
| 3 | Kestrel Quarry | 25 | Industrial: Stockwerke, Förderband, Laster, Halden | **spielbar** (seit 23.12.2026): Terrassen-Gelände, Schaufelradbagger, Sprengungen, Seilbahn, Brecher, Falkenstatue, 5 Events, The Powderman. APK-Größe noch nicht gemessen |
| 4 | Rust Harbor | 30 | wenig: Stockwerke, Ausgänge, Geschütz der Mauer | **im Bau** (seit 23.12.2026): Wasser und Boot, MS Halden, Anchor Street, Aquarium, Boxtown, Pfahldorf, Strand, Dschungel, 6 Ereignisse, The Dschungelmungel |
| 5 | Old Tungelheim | 35 | Suburbs-Häuser (Townhouse, Terrace, Shop), Treppen und Stockwerke | **spielbar** (seit 23.12.2026): 18 begehbare Häuser mit Dächern, Uhrturm, Ratssaal, Theater, Straßenbahntunnel, 5 Ereignisse, The Bullnuss |
| 6 | Blackpine Forest | 25 | Bäume, Büsche, Wachturm, Zelte | Jagdhütte, Nebel, Fußspuren, Fallen |
| 7 | Hollow Mine | 30 | Kestrel Quarry als Vorbild (Aufbau, Dateien, Tests) | **spielbar** (seit 25.12.2026): Fels-Masse mit Kammern und Stollen, Grubenlampen, Aufzug, Geisterzug, Steinschlag, Kristallgrotte, 4 Ereignisse, The Lampman. APK-Größe noch nicht gemessen |
| 8 | Checkpoint Zero | 35 | wenig: Fahrzeuge, Container, Stockwerke | **spielbar** (seit 23.12.2026): Mauer mit Räumen und Wehrgang, Schlange, Wartestadt, Zollhalle, Mohnstreifen, andere Seite, Suchscheinwerfer, Alarm, Kofferband, 6 Ereignisse, Paulingo |
| 9 | Signal Mountain | 30 | Mauern, Hallen innen, Generatoren | Funkmast, Schüsseln, Berggelände |

Summe der neun: 255 MB, mit den drei fertigen (ca. 70 MB) also rund 325 MB und damit unter dem Plan von 360 MB.

**Eine neue Karte einschalten:** Szene bauen, in `RaidMaps.cs` beim vorhandenen Eintrag `Scene`, `Clock` und `ReinforcementSpots` setzen, `Resources/UI/map_<id>.png` anlegen, die Liste in `RaidMapsTests.Industrial_IsPlayable` ergänzen. Schild, Weg und Sperre auf der Weltkarte stimmen dann schon.

## 5. Freischalten und alte Spielstände

- Eine Karte ist offen, wenn es sie gibt und der Spieler ihr Level hat, bei den letzten zwei zusätzlich die Quest. Der Deploy-Knopf fragt dieselbe Regel (`RaidDeploy`).
- **Alte Spielstände:** Welche Karten jemand gespielt hat, steht in keinem alten Spielstand. Wer schon mindestens einen Raid hinter sich hat, behält deshalb Valeria, Suburbs und Industrial dauerhaft (`SaveData.unlockedMaps`, einmalig beim Laden). Neue Spieler und alte Stände ohne Raid folgen den Levels.
- Tagesaufträge und Saison-Aufgaben kommen nur für Karten, die der Spieler betreten kann. Quests bleiben sichtbar, auch wenn die Karte noch gesperrt ist: Sie laufen nicht ab und lassen sich nach dem Aufstieg erledigen.

### Quests, die eine Karte vor ihrem Level brauchen

Erledigt am 2026-12-22: Alle Quests tragen jetzt mindestens das Level ihrer Karte, `QuestContentTests` prüft es. Die Tabelle zeigt, was gefehlt hat.

| Karte | Quests | Grund | Vorschlag |
| --- | --- | --- | --- |
| Suburbs (4) | `Q-QM-02-03`, `Q-QM-02-04`, `Q-QM-02-05`, `Q-SD-02-01`, `Q-SD-02-03`, `Q-SD-02-05` | Händler-Rang 2 geht ab Level 2 | `level: 4` |
| Suburbs (4) | `Q-MAIN-3-01` (danach `Q-MAIN-3-02`) | kein Level, nur Vorgänger | `level: 4` |
| Industrial (10) | `Q-MAIN-4-01` (danach alle `Q-IND-*`, `Q-MAIN-4-*`, `Q-MAIN-5-*`) | kein Level, nur Vorgänger | `level: 10` |

Alle übrigen Quests für Suburbs und Industrial hängen an Rängen, die erst ab dem Level der Karte oder später gehen.
