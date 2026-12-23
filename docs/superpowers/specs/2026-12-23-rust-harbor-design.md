# Rust Harbor: Entwurf und Arbeitspakete

Stand 23.12.2026. Map-ID `harbor`, Szene `Raid_Harbor`, Level 15, Schwierigkeit schwer. Texte im Spiel englisch, Dokumente deutsch, Kommentare im Code englisch und knapp.

**Auftrag von Orhan:** „ein richtig geiler Hafen, aber so ein vielfältiger Hafen. Sei kreativ.“ **Ausdrücklich nicht:** Kräne, die Container versetzen, oder irgendetwas, das sich wie ein Rätselspiel anfühlt. Der Boss heißt genau **The Dschungelmungel** (ein Wort) und soll spektakulär sein. Es gilt weiter: Keine Karte ist aufgebaut wie eine andere, kein Nachschub, man muss in Ruhe looten können, die Karte darf nirgends leer wirken.

## 1. Die Idee

**Ein Hafen als U um ein Wasserbecken, und man fährt selbst Boot.** 230 x 190 m. Links herum, rechts herum oder mitten durchs Becken: Das Boot ist die Abkürzung und das Spielzeug der Karte. Jedes Viertel ist eine eigene Welt, vom Fischmarkt über die Neonstraße bis zu einem Dschungel, der hier nichts verloren hat.

| Karte | Das macht Rust Harbor nicht |
|---|---|
| Industrial, Depot | keine Fabrikhallen, Gleise, Züge |
| Quarry | keine Terrassen, keine Sprengungen |
| Old Town | kein Häuserraster, keine Dachsprünge |
| Checkpoint | keine Strecke, keine Mauer, kein Alarm, kein Dorf, kein Riesenrad |

Zehn Dinge, die es nur hier gibt:
1. **Selbst Boot fahren** (`HarborBoat`): einsteigen, mit dem linken Stick frei durchs Becken, Bugwelle, schießen während der Fahrt, an sechs Stellen anlegen.
2. **MS Halden**, ein 68 m langer Frachter zum Hineingehen: Laderaum, Deck, Brücke.
3. **Anchor Street:** Neonstraße der Matrosen. Karaokebar, Tätowierer, Seemannshotel, Pfandhaus, Waschsalon. Alles blinkt noch.
4. **Das Aquarium:** Quallen leuchten im Dunkeln, ein Walskelett hängt unter der Decke. **Das große Becken lässt sich aufschießen**, die Flut fegt alle aus der Halle.
5. **Boxtown:** Leute wohnen in Containern, zwei Etagen, bunt bemalt, mit Dachgärten, Wäscheleinen und Hängematten. Kein Containerlager, ein Dorf.
6. **Das Pfahldorf** der Fischer auf Stegen über der Lagune, mit Laternen und Räucheröfen.
7. **Cutters' Beach:** Schiffsfriedhof am Strand. Halb zerlegte Rümpfe, durch die man hindurchläuft, ein gestrandetes U-Boot.
8. **Harpunen, Wasserwerfer, Fischnetze:** Harpune spießt eine ganze Reihe auf, der Wasserwerfer spült Gegner vom Kai ins Hafenbecken, ein Netz mit einer Tonne Fisch fällt jemandem auf den Kopf.
9. **The Lucky Herring**, ein schwimmendes Kasino mitten im Becken, nur mit dem Boot zu erreichen.
10. **Der Dschungel:** Vor Jahren lief der Bananendampfer „Queen of Bananas“ auf Grund. Die Ladung keimte. Heute wächst ein Urwald über den Kai, Papageien, Riesenblüten, leuchtende Pilze, mitten im Rost.

**Wahrzeichen:** der Leuchtturm im Westen, der Bug des Bananendampfers, der aus dem Urwald ragt, und die Neonschilder dazwischen.

**Stimmung:** Rostrot und Teal, nasse Kais, Möwen. Pink und Violett in der Anchor Street. Kaltes Blau im Aquarium. Warmer Sand am Strand. Sattes, dampfendes Grün im Dschungel. Palette: `tools/blender/harbor/kit.py`, die Farben im Code sind dieselben.

**Geschichte:** Hier wurde verladen, was Haldenmark hatte, und zuletzt, was es nicht mehr hergeben wollte. In der letzten Nacht sollte die MS Halden alle Hafenleute hinausbringen. Sie warteten auf ein Schiff, das vorher anlegen durfte, weil Obst schneller verdirbt als Menschen: die Queen of Bananas. Sie fuhr im Nebel auf den Kai und blockierte die Ausfahrt. Niemand fuhr. Also blieben sie, zogen in Container, sangen Karaoke und sahen zu, wie aus der Ladung ein Wald wurde. Ton wie immer: leise, menschlich, trockener Humor.

## 2. Grundriss

`HalfX = 115`, `HalfZ = 95`, +x Osten, +z Norden, Kamera aus -x/-z (50 Grad). Alle gemeinsamen Zahlen stehen in `Scripts/Raid/Harbor/HarborPlan.cs` und gelten, die übrigen legt M1 in `HarborLayout.cs` fest. Das Wasser liegt bei -1,1 m und ist nicht betretbar.

| Zone | Bereich | Inhalt | Härte |
|---|---|---|---|
| StiltVillage | (-112..-66, 32..93) | 9 bis 12 Hütten auf Stegen, Räucheröfen, Netze, Bootsschuppen, zwei Zugänge vom Land | 0.35 |
| Lighthouse | (-103, 19) auf der Mole | Leuchtturm 0/4/8, Lampe | 0.5 |
| FishMarket | (-64..-22, 28..64) | große offene Markthalle, Auktionstribüne, Eis, Stände, Riesenthunfisch, Kai davor | 0.55 |
| AnchorStreet | (-18..34, 30..93) | krumme Neonstraße, fünf bis sieben begehbare Lokale, Plätzchen mit Jukebox, Seemannskirche am Nordende | 0.55 |
| Aquarium | (48..82, 52..82) | runde Halle, Becken, Tunnel, Walskelett, Souvenirladen, Pinguinhof | 0.6 |
| Boxtown | (38..88, 2..42) | Containerdorf 0/4 mit Stegen, Gärten, Garküche, Bolzplatz | 0.6 |
| Freighter | (-46..22, -32..-18) | Laderaum 0, Deck 4, Brücke 8, drei Türen und zwei Gangways zum Südkai | 0.7 |
| Barge | (-40..-14, -7..5) | The Lucky Herring: Roulette, Bühne, Tresor | 0.75, wenige harte Wachen |
| Shipyard | (-56..-8, -92..-46) | halbfertiger Rumpf auf der Helling (hindurch und darunter), Schweißplätze, Schraube, Segelwerkstatt | 0.55 |
| CuttersBeach | (-112..-60, -93..-46) | drei bis vier Wracks, U-Boot, Strandfeuer, Treibgut, Krabben | 0.4 |
| FishFactory | (-2..26, -90..-52) | Konservenfabrik „Three Sardines“ mit Eiskeller-Atmosphäre: Kühlraum, Dosenberge, Riesensardine auf dem Dach | 0.6 |
| Jungle | (30..113, -93..-20) | Urwald über Kaiplatten, Obsthalle voller Bananen, Baumhaus, Wasserfall aus dem Rumpf, Hängebrücke am Boden, leuchtende Pilze | 0.65 |
| BossGrove | (80, -58), Radius 21 | Lichtung des Bosses | 0.9 |

**Kein leerer Meter:** nirgends weiter als etwa 6 m bis zum nächsten festen Ding (außer Arena, Fahrwasser, Kaistraße 6 m breit). Alle 20 m etwas Neues. Jede Zone hat zwei Wege hinein und hinaus. Der Ringweg um das Becken (Kai) ist immer frei. Hinter dem Rand geht die Welt weiter: Meer mit Bojen und Wracks im Westen, Stadtsilhouette, Speicher, Kräne als Kulisse.

**Platz für die Figur:** Sie ist 0,76 m breit. Jede Lücke ist mindestens 1,1 m breit oder sichtbar zu. Kein Behälter steckt in etwas.

**Sechs Startpunkte:** ungefähr (-106, 88), (-2, 91), (108, 50), (110, -14), (-108, -90), (-30, -92). Keiner näher als 28 m an Gegnern, um jeden herum Beute in Ruhe.
**Ausgänge:** `harbor_road` „Harbor Road“ (111, 86) immer offen · `night_sub` „Night Submarine“ (-107, -48) Rufausgang, das U-Boot taucht auf · `pilot_boat` „Pilot Boat“ (-92, 20) auf der Mole: kommt, sobald die Lampe des Leuchtturms brennt (`ExitRule.Lamp`, 2 s halten auf Ebene 2).
**Uhr:** 22 min.

**Quest-Orte** (ID, Punkt, Ebene, Radius): `b_stilts` (-90, 62) 0, 7 · `b_lamp` (-103, 19) 2, 5 · `b_market` (-43, 46) 0, 8 · `b_karaoke`, `b_hotel`, `b_church` (M1 legt fest, 0, 6) · `b_aquarium` (65, 66) 0, 8 · `b_boxtown` (62, 22) 0, 8 · `b_bridge` (12, -25) 2, 5 · `b_hold` (-20, -25) 0, 7 · `b_casino` (-27, -1) 0, 7 · `b_helling` (-32, -68) 0, 8 · `b_wreck` (-86, -70) 0, 7 · `b_factory` (12, -70) 0, 8 · `b_fruit` (42, -76) 0, 7 · `b_treehouse` (44, -36) 0, 6

## 3. Regeln fürs Spiel

- **Kein Nachschub** (hart, mit Test): `RaidClockSettings.Reinforcements = false`, `FactionFeud` läuft hier nicht, kein Ereignis und kein Gerät erzeugt Gegner. Am Ende der Zeit gilt `StormToll`.
- **Gegner:** im Raid gewürfelt 18 bis 26, alle von Anfang an da. Zwei Scharfschützen (Deck, Boxtown oben), Schwere vor Kasino und Aquarium. Pfahldorf-Nord, Strand-West und Straßen-Nord sind ruhig.
- **Boot** (`HarborBoat`, zwei Stück): herangehen, 0,6 s stehen, einsteigen. Linker Stick steuert frei in `HarborPlan.IsBoatWater`, 9 m/s, weiches Beschleunigen und Drehen, an Kanten rutscht es entlang statt zu kleben. Schießen, Nachladen, Heilen gehen. An einem `Landing` (6 m) erscheint „LAND“: ranfahren und langsam werden genügt, das Boot legt selbst an. Man kann nie hängen bleiben: Kommt der Spieler anders weg (Tod, Ausgang), gibt das Boot ihn frei. Wer irgendwo ohne Boot festsitzt (Kasino), dem fährt ein Boot von selbst entgegen. Gegner fahren nicht. Kugeln, die das Boot treffen, schaden ihm nicht.
- **Ins Wasser gespült** (`HarborSplash`): Gegner, die über die Kaikante geworfen werden, platschen hinein und sind erledigt, ihre Beute schwimmt in einem Rettungsring an die Kante. Bosse nicht. Der Spieler kann nicht hineinfallen.
- **Harpune** (`HarpoonGun`): bemannen wie `WallGun`, ein Schuss je 1,4 s, durchbohrt alle in einer Linie, 14 m/s Rückstoß für Getroffene, 10 Schuss, dann 40 s Pause.
- **Wasserwerfer** (`WaterCannon`): Strahl 16 m, wenig Schaden, schiebt kräftig, löscht Feuer, 10 s Druck, dann 30 s Pause.
- **Fischnetz** (`FishNet`): Seil anschießen (großzügig zu treffen) oder Knall in der Nähe. 0,5 s Schatten, dann eine Tonne Fisch: schwerer Schaden 2,5 m, danach liegt ein zappelnder Haufen mit etwas Beute da. Trifft auch den Spieler (halb).
- **Aquariumbecken** (`GreatTank`): drei Treffer, Risse werden sichtbar größer, dann bricht die Scheibe. Flut 2,5 s durch `TankFlood` zu den Türen: Gegner werden umgerissen und verletzt, der Spieler wird geschoben, kaum verletzt. Danach knöcheltiefe Pfützen und Beute im leeren Becken.
- **Wände** schützen vor allen Flächenschäden (`Blast.Shielded`), Ebenen trennen (`Storeys`).
- **Ereignisse** (`HarborDirector`, **drei von sechs je Raid**, keins erzeugt Gegner, alle mit Ansage, Vorwarnung am Boden und Beute):
  - *She Is Back* „SOMETHING BIG IS UNDER THE BOATS“: Das Becken wird dunkel, Blasen, dann springt ein **Wal** ganz aus dem Wasser und klatscht zurück. Die Welle läuft als sichtbarer Kamm über die Kais (4 m weit, Vorwarnlinie 2 s), reißt Gegner um und spült Kisten an Land. Er taucht dreimal auf.
  - *Ghost Liner* „NOBODY IS AT THE WHEEL“: Nebel, eine Schiffsglocke. Ein weißer Dampfer mit warmen Fenstern gleitet lautlos herein und legt 60 s am Nordkai an, Walzer spielt, Gangway herunter, auf dem Promenadendeck stehen gedeckte Tische und die besten Koffer. Tutet er dreimal, geht man, sonst setzt er einen freundlich am Kai ab.
  - *Waterspout* „HATS OFF“: Eine Wasserhose wandert auf angesagter Bahn über Becken und Kai, wirbelt Fische, Kisten und Gegner hoch, lässt alles wieder fallen. Es regnet Fisch und Beute.
  - *Fire Barge* „THAT IS NOT A LANTERN“: Eine brennende Schute voller Fässer treibt durchs Becken, Fässer gehen nacheinander hoch. Wer sie mit Boot, Harpune oder Wasserwerfer löscht oder rechtzeitig versenkt, bekommt die Ladung unversehrt; sonst explodiert sie am Ostkai (großer Ring, 3 s Warnung).
  - *Shore Leave* „LAST ORDERS, SAILORS“: In der Anchor Street gehen alle Neonlichter an, die Jukebox spielt, Gegner dort legen 30 s die Waffen weg und **tanzen** (bis der erste Schuss sie trifft), der Safe hinter der Karaokebar steht offen.
  - *Bloom* „IT SMELLS OF BANANAS“: Der Dschungel wächst in 20 s über den Ostkai und Boxtown, riesige Blüten gehen auf und werfen Früchte: heilende Mangos, explodierende Kokosnüsse (Bodenring), goldene Bananen als Beute. Nach 60 s welkt alles.
- **Boss:** The Dschungelmungel, siehe Abschnitt 4. `BossVault` von Anfang an wie bei den anderen Bossen.

## 4. The Dschungelmungel (`dschungelmungel`)

**Figur:** Ein Berg von einem Mann, Maßstab 1,6, breit wie eine Tür. Halb Wilder, halb Smutje: zerrissene Matrosenhose, Gürtel aus Tau mit Fleischerbeil und Kokosnüssen, Schultern und Rücken von Moos, Farn und Blüten überwachsen, Mähne aus Palmblättern, vor dem Gesicht die geschnitzte **Maske eines Mungos** mit gelben Augen. Barfuß. Auf der Schulter sitzt sein Papagei **Captain Peanut** (`Anim_Parrot`), knallrot.
**Geschichte (Vorschlag, Orhan darf ändern):** Manfred Ungel, Koch auf der Queen of Bananas, auf der Lohnliste „M. Ungel“. Als alle von Bord gingen, blieb er, weil jemand die Pflanzen gießen musste. Der Papagei konnte seinen Namen nie richtig sagen.
**Leben:** 1550, Phasen bei 66 % und 33 %. **Aussehen:** 1 Mann mit Maske. 2 Ranken wachsen um Arme und Beine, Blüten gehen auf, die Fäuste sind Wurzelknollen. 3 Der ganze Rücken blüht und leuchtet, die Maske ist gesprungen, dahinter grünes Licht.

**Der Papagei sagt jeden Angriff an**, als Sprechblase über dem Boss („COCONUTS! RAAAK!“). **In Phase 3 lügt er manchmal.** Die Warnungen am Boden stimmen immer. Schießt man Captain Peanut an, flattert er beleidigt auf (kein Schaden), und der Mungel schaut ihm nach: 1,5 s frei, höchstens alle 25 s.

**Zwei Tricks im Kampf:**
- **Liane:** Schwingt er, kann man die Liane durchschießen (sie leuchtet): Er kracht zu Boden, 3 s benommen, anderthalbfacher Schaden.
- **Old Gertrude** (`GertrudeAt`), die fleischfressende Riesenblume. Ihr Biss-Kreis ist immer sichtbar. Wer zu nah kommt, wird geschnappt und ausgespuckt (auch der Spieler: mäßiger Schaden, 1 s). **Lockt man seinen Sturmlauf in sie hinein, verschluckt sie ihn:** Beine strampeln, 4 s, dann spuckt sie ihn quer über die Lichtung. Großer Schaden, danach ist sie 30 s satt.

Jeden Angriff sieht man kommen, nie derselbe zweimal hintereinander, immer gibt es einen freien Weg.
1. **Coconut Barrage** „COCONUTS!“: drei bis fünf Kokosnüsse im Bogen, Bodenringe 0,9 s. Glühende lassen sich im Flug abschießen; eine goldene darunter fliegt dann zu ihm zurück.
2. **Mungel Stampede** „HERE HE COMES!“: scharrt, trommelt, stürmt 14 m auf allen vieren (Bahn 1 s). In Phase 3 dreimal mit Haken.
3. **Liana Swing** „UP! UP! UP!“: springt an einen `LianaPost`, schwingt quer über die Lichtung, tritt alles in der Bahn um (Bahn 1,2 s), landet mit Stampfer (Ring).
4. **Chest Drum** „BOOM! BOOM!“: trommelt sich auf die Brust, vier Druckwellen im Rhythmus, je Ring mit Lücke zum Hindurchrollen. Der Boden bebt, Früchte fallen: eine davon heilt.
5. **Root Garden** „MIND THE FLOWERS!“: Faust in die Erde, Wurzeln brechen in drei Reihen auf den Spieler zu, bleiben 5 s als niedrige Hecke stehen und verengen den Platz.
6. **Banana Peel** „WHOOPS!“: wirft im Drehen acht Schalen aus. Wer drauftritt, rutscht 3 m (Spieler **und Boss**: rutscht er selbst beim Sturm aus, liegt er 2,5 s).
7. ab 66 % **Vine Whip** „RAAAK! BEHIND YOU!“: Rankenpeitsche 9 m im Dreiviertelkreis, zieht Getroffene heran, danach Umarmung: Griff, dreimal ausweichen drücken oder Schaden machen befreit sofort.
8. ab 66 % **Gone Green** „WHERE IS HE? WHERE IS HE?“: Blätterwirbel, weg ist er. Aus vier Büschen leuchten Augen, drei Paare blinzeln, seines nicht. Aus dem richtigen Busch springt er; vorher hineingeschossen fällt er heraus, benommen.
9. ab 33 % **Monsoon** „RAINY SEASON!“: Aus dem Rumpf des Dampfers bricht Wasser, Sturzbäche laufen in angesagten Bahnen über die Lichtung und schieben, dazwischen Inseln. Blitze sind nur Licht.
10. ab 33 % **King of the Jungle** „ALL HAIL! ALL HAIL!“: einmal im Kampf. Die Lichtung wächst zu, eine zwölf Meter hohe **Riesenranke** hebt ihn hoch, er trommelt von oben, Blüten spucken Kugeln in Spiralmustern mit klaren Gassen (10 s). Drei leuchtende Knollen am Fuß zerschießen: Alles stürzt ein, er liegt 5 s.
**Tod:** Er setzt sich hin, nimmt die Maske ab, ein freundliches, müdes Kochsgesicht. „Who waters them now?“ Captain Peanut setzt sich auf seine Schulter. Alle Blüten der Lichtung gehen auf. Trophäe `mungel_mask` „The Mungel Mask“.

Keine Tiere als Gegner, keine Helfer. Kein Klischee über Menschen aus den Tropen: Er ist ein Schiffskoch, der verwildert ist.

## 5. Grenzen fürs Handy und Lehren

Je Bild höchstens 130 Draw Calls ohne Gegner als Ziel. Statisches in Stücken von 32 m zusammengefasst, Innenräume nur sichtbar, wenn man drin ist. Höchstens 6 Lichter ohne Schatten (Neon leuchtet als Material, nicht als Licht), 250 Partikel. Wasser: ein Netz, ein billiger Shader oder bewegte Textur. Dschungel aus wenigen großen Netzen, Kronen ohne Kollision. Map höchstens 35 MB, keine Datei über 60 MB.

**Kamera:** steht im Südwesten, schaut nach Nordosten. Hohes verdeckt, was nördlich und östlich davon liegt. Häuser bleiben stehen, um den Spieler öffnet sich ein Loch (`OcclusionFader.Houses`), Gebäude brauchen dafür die Angaben wie in Checkpoint und Old Town (`StoreyBuilding`, `BuildingCutaway`). Frachter und Boxtown sind `StoreyBuilding`. Wege nie direkt nordöstlich hinter etwas Hohem.

- Bodenschichten mindestens 2 mm auseinander. Zwei Teile haben nie eine gemeinsame sichtbare Ebene. Nichts steckt in etwas, nichts schwebt. Boden nie eine leere Fläche.
- Lücken mindestens 1,1 m oder sichtbar zu. Kisten nicht in Möbeln und nicht hinter Schlitzen. Dafür prüft die Hauptsession mit `MapAudit`.
- Treppen fallen sofort auf und sind frei zu sehen: keine Innenwand auf der Kameraseite davor, helle Kante, eigenes Kind `Stair…`. Innenwände heißen `Inner…`.
- Ausgänge und Dinge auf oberen Ebenen dürfen von unten nicht aussehen, als stünden sie am Boden.
- `CombineMeshes` nimmt keine gepackten Normalen (`LakeIce.Unpacked`); FBX-Wurzeln und `Anim_*` ohne Drehung (`ForestContentBuilder.Upright`).
- `NavMesh.SamplePosition` immer vom Boden der richtigen Ebene (`Storeys.Sample`).
- Bedienelemente groß genug fürs iPhone. Maßstab für Güte: `docs/devlog/props-muster/`. Low Poly, aber schön, mit Kanten, Fugen, Details. Kollision so groß wie das Sichtbare.

## 6. Arbeitspakete

**Alle arbeiten in `C:/Users/Otigo/Documents/GitHub/Escape-Dustline/.claude/worktrees/harbor` (Branch `harbor`). Jede Datei gehört genau einem Paket.** Kein schreibender git-Befehl, kein Unity (auch nicht das `unity`-Programm: Orhan spielt gerade), nie außerhalb dieses Ordners schreiben (Scratchpad ausgenommen), nichts löschen, was man nicht selbst angelegt hat. Keine eigenen Unteragenten. Keine Downloads. C# prüft `bash tools/compile-check.sh`; Fehler in fremden Dateien, die gerade entstehen, ignorieren. Neue Dateien ohne `.meta`. **Der Speicher des PCs ist knapp:** je Paket höchstens ein Blender-Prozess gleichzeitig, immer im Hintergrundmodus, nur eigene Prozesse beenden. **Vorbild ist immer das entsprechende Teil von Checkpoint Zero** (`Checkpoint*`, `tools/blender/checkpoint/`): ansehen, dieselbe Bauart, neue Ideen.

| Paket | Eigene Dateien |
|---|---|
| **M1 Karte** | `Scripts/Raid/Maps/HarborLayout.cs`, `HarborKit.cs`, `HarborMeasures.cs`, `HarborNavCheck.cs`, `HarborCheck.cs`; `Editor/HarborBuilder*.cs`, `Editor/HarborContentBuilder.cs`; `tools/harbor_measures.py`; Verdrahtung in `SceneNames`, `RaidMaps`, `MapBosses`, `MinimapBaker`, `MapAudit` (Szenenliste), `OcclusionFader`, `GroundLook`, `MusicDirector`; Tests `HarborLayoutTests`, `HarborSceneTests`, `RaidMapsTests`, `RaidMapAccessTests`, `RaidSpawnsTests`, `AudioTests` |
| **M2 Inhalt** | `Scripts/Raid/Maps/HarborLayout.Content.cs`, `HarborDressing*.cs`, `HarborRooms.cs`, `HarborAmbience.cs`; `SquadTiers`, `EnemyRoster`, `DestructiblesBuilder`; Tests `HarborContentTests` |
| **P1 Schiff** | `tools/blender/harbor/ship.py` und ihre FBX |
| **P2 Stadt** | `tools/blender/harbor/town.py` und ihre FBX |
| **P3 Wildes** | `tools/blender/harbor/wild.py` und ihre FBX |
| **P4 Ausstattung** | `tools/blender/harbor/props.py` und ihre FBX |
| **T1 Hafentechnik** | `Scripts/Raid/Harbor/`: `HarborBoat*`, `HarborSplash`, `HarpoonGun`, `WaterCannon`, `FishNet`, `GreatTank`, `LighthouseLamp`, `HarborPaths*`; `PlayerController.cs`; Tests `HarborMechanicsTests` |
| **T2 Ereignisse, Ende** | `Scripts/Raid/Harbor/`: `HarborDirector*`, `HarborContent`, `HarborEventPlan`, `WhaleBreach`, `GhostLiner`, `Waterspout`, `FireBarge`, `ShoreLeave`, `JungleBloom`, `HarborMovers`; `RaidClock.cs`, `RaidEscalation.cs`, `FactionFeud.cs`, `StormToll.cs`, `ExtractionZone.cs`, `ExitRules.cs`, `RaidClockView.cs`, `MinimapView.cs`, `CheatEvents.cs`, `docs/events.md`; Tests `HarborEventTests`, `NoReinforcementsTests`, `CheatTests` |
| **B Boss** | `Scripts/Enemies/Harbor/**`, `Editor/HarborEnemyBuilder.cs`, `tools/blender/dschungelmungel/`, `boss_anim.py`, `render_boss_anim.py`, `BossMoves.cs`, `BossAnimator.cs`, `BossTrophies.cs`, `Art/Models/Harbor/Enemies/`, `BossClips.fbx`; Tests `DschungelmungelTests`, `BossMoveTests` |
| **Q Quests, Lore** | `Resources/Quests/*.json`, `Scripts/Quests/**`, `EconomyContent.cs`, `docs/questline-masterplan.md`, `docs/karten-plan.md`; Tests `Quest*Tests`, `TraderContentTests` |

`HarborPlan.cs`, `tools/blender/harbor/kit.py`, `tools/blender/make_harbor_kit.py`, dieses Dokument, Sounds, Musik, Unity und git gehören der Hauptsession. Wer dort oder in einem fremden Paket etwas braucht, schreibt es in seinen Abschlussbericht. Sounds: Namen im Code verwenden, fehlende dürfen nicht stören (still, keine Fehlermeldung je Bild), Liste mit Beschreibung in den Bericht.

### Modelle

Ordner `Assets/_Project/Art/Models/Harbor/`. Ursprung Mitte der Grundfläche am Boden, Front -z, Meter (x, y, z). **Die Kamera sieht -x und -z.** `COL_*` Kollision, `Anim_*` bewegt, `Light_*` schaltbar, `Floor` Oberkante 0,02 m, begehbare Häuser mit `Roof` (ausblendbar), Außenwände `Wall_N/E/S/W`, Innenwände `Inner…`, Türen mindestens 1,6 m breit, Möbel lassen mindestens 1,1 m Gang. Kisten (Behälter) nicht mitmodellieren, die stellt M2.
Bauen und prüfen: `"C:/Program Files/Blender Foundation/Blender 4.3/blender.exe" -b --factory-startup --python tools/blender/make_harbor_kit.py -- --module ship|town|wild|props [--only A,B] [--sheet x.png] [--views game,iso,front,left]`. Blätter ansehen, bevor etwas als fertig gilt; endgültige Blätter nach `docs/devlog/harbor/`.

**P1 Schiff.**

| Datei | Maß | Hinweis |
|---|---|---|
| `Ship_Bow`, `Ship_HoldA`, `Ship_HoldB`, `Ship_Stern` | je 17 x (9 bis 16) x 14 | MS Halden, zusammen 68 m, Bug im Westen, nahtlos. Kinder `L0` (Laderaum bzw. Maschinenraum), `L1` (Deck auf 4,0), am Heck `L2` (Brücke auf 8,0) und `Roof`; Treppen `Stair…` in HoldA und Stern; Türen in der Südwand laut `FreighterDoors`; unter 0 der Rumpf bis -1,6. Laderaum voller eingerichteter Schlafplätze, Deck mit Liegestühlen und Wäsche, auf der Brücke Ruder und Funk. Je Teil höchstens 9000 Dreiecke |
| `Ship_Gangway` | 3 x 4.2 x 8 | vom Kai auf Deck, begehbare Schräge, eigener `Stair` |
| `Ship_Barge` | 26 x 9 x 12 | The Lucky Herring: Deck auf 0, Saal mit Roulette, Bar, Bühne, Tresorraum, riesiger Neonhering `Light_Herring`, `Roof` |
| `Ship_Skiff` | 5 x 1.8 x 2 | das fahrbare Boot, Bug +z, `Anim_Motor`, `Anim_Wheel`, Schwimmlinie y = 0 |
| `Ship_GhostLiner` | 60 x 18 x 12 | weißer Dampfer, Promenadendeck, `Light_Windows`, `Anim_Gangway`; höchstens 9000 |
| `Ship_FireBarge` | 14 x 3 x 6 | Schute mit Fässern `Anim_Barrel_0..7` |
| `Ship_PilotBoat`, `Ship_NightSub` | 9 / 16 lang | Ausgänge, U-Boot mit `Anim_Hatch` |
| `Ship_Trawler_A/B`, `Ship_Rowboat_A/B`, `Ship_Yacht`, `Ship_Tug` | passend | liegen in Becken und Lagune |
| `Ship_WreckA`, `Ship_WreckB`, `Ship_WreckC` | 24 bis 34 lang, 8 bis 10 hoch | Strand: aufgeschnittene Rümpfe, durch die man ebenerdig hindurchläuft (freie Gasse 3 m) |
| `Ship_SubWreck` | 26 x 6 x 6 | gestrandetes U-Boot, Bugraum begehbar |
| `Ship_SlipHull` | 40 x 11 x 14 | halbfertiger Rumpf auf der Helling, Spanten offen, Gang darunter und hindurch, Gerüst |
| `Ship_Whale` | 16 x 6 x 6 | Buckelwal, `Anim_Tail`, `Anim_Jaw`, `Anim_Fin_L/R` |
| `Ship_Lighthouse` | 14 x 22 x 14 | `L0`, `L1`, `L2` mit Lampe `Anim_Lamp`, `Light_Lamp`, Treppen, Kinder wie beim Schiff |

**P2 Stadt.** Alle begehbar, wenn nicht anders gesagt; jedes Haus ein eigener Baukörper mit eigener Geschichte.

| Datei | Maß | Hinweis |
|---|---|---|
| `Town_FishHall` | 34 x 9 x 20 | offene Markthalle auf Stützen, geschwungenes Dach, Eistische, Auktionstribüne mit Uhr |
| `Town_Smokehouse`, `Town_NetLoft` | 8 x 7 x 7, 10 x 8 x 8 | am Markt |
| `Town_Karaoke` | 13 x 8 x 11 | „The Drowned Note“, Bühne, Mikrofon, `Light_Neon`, Hinterzimmer für den Safe |
| `Town_Tattoo`, `Town_Pawn`, `Town_Laundry` | je rund 8 x 6 x 8 | drei schmale Läden, `Light_Neon` |
| `Town_Hotel` | 14 x 11 x 10 | Seemannshotel „Dry Land“, Rezeption, zwei Zimmer |
| `Town_Diner` | 14 x 6 x 8 | Imbiss in einem umgedrehten Schiffsrumpf |
| `Town_Church` | 10 x 13 x 14 | Seemannskirche, Kanzel ist ein Schiffsbug, Votivschiffe hängen |
| `Town_Aquarium` | 34 x 11 x 30 | runde Halle, großes Becken laut `GreatTank` (`State_0/1` heil und geborsten, `Anim_Glass`), kleine Becken mit `Light_Jelly`, Glastunnel, Walskelett, Souvenirecke, Eingänge Süd und West |
| `Town_PenguinYard` | 12 x 3 x 9 | leerer Pinguinhof mit Rutsche |
| `Town_BoxA..F` | je 12 x 8.6 x 6 oder kleiner | Boxtown: je zwei Etagen (`L0`, `L1` auf 4,0) aus umgebauten Containern, sechs klar verschiedene: Wohnung, Garküche, Schule, Friseur, Werkstatt, Gewächshaus. Stockwerk als eigener Boden, Containerhaut als Fassade |
| `Town_BoxDeck_4`, `Town_BoxStair`, `Town_BoxBridge_6` | passend | Laufstege auf 4,0 mit Geländer, Treppe breit und auffällig |
| `Town_Factory` | 24 x 10 x 30 | „Three Sardines“: Abfülllinie, Kühlraum, Dosenberge, Riesensardine auf dem Dach |
| `Town_FruitHall` | 20 x 8 x 22 | Kühlhalle für Obst, vom Urwald gesprengt, Bananenkisten, Baum durchs Dach |
| `Town_SailLoft` | 12 x 7 x 9 | Segelwerkstatt in der Werft |
| `Town_StiltA..E` | je rund 6 x 5 x 6 | fünf Pfahlhütten, Boden auf 0, Pfähle bis -1,8 |
| `Town_PortOffice` | 9 x 11 x 9 | Hafenmeisterei mit Uhr, Erdgeschoss begehbar |
| `Town_Skyline_A/B/C` | bis 40 breit | Speicher und Kräne als Kulisse hinter dem Rand, nur von -x/-z schön, höchstens 1500 |

**P3 Wildes.** `Wild_Steamer` (12 x 20 x 64, Queen of Bananas, Bug nach Süden, vom Urwald überwachsen, Wasserfall `Anim_Fall`, höchstens 9000), `Wild_Tree_A..D` (Urwaldriesen 9 bis 14 hoch, Krone eigenes Kind `Crown`), `Wild_Palm_A..C`, `Wild_Banana_A/B`, `Wild_Fern_A..C`, `Wild_Undergrowth_A..D` (Felder 4 x 4, höchstens 500), `Wild_Flower_A..D` (mannshoch, eine leuchtet), `Wild_Mushrooms_A/B` (`Light_Spore`), `Wild_Lianas_A/B`, `Wild_Roots_A..C` (brechen Kaiplatten auf), `Wild_Treehouse` (9 x 9 x 9, unten begehbar), `Wild_RopeBridge_8` (am Boden über einen Bach), `Wild_Pond`, `Wild_Idol` (Statue aus Dosen und Bananenkisten), `Wild_BananaPile`, `Wild_Kitchen` (Freiluftküche des Mungels), `Wild_Grove` (runder Boden der Arena 42 x 0.1 x 42, ganz eben, dunkler Grund, damit Warnungen lesbar sind), `Wild_BloomA..C` (für das Ereignis, `Anim_Open`), `Wild_Fruit_Mango/Coconut/GoldBanana`; Strand: `Wild_Rocks_A..C`, `Wild_Driftwood_A..C`, `Wild_WhaleBones`, `Wild_Reeds`, `Wild_Dune`; Tiere als Kulisse: `Wild_Parrot`, `Wild_Gull`, `Wild_Pelican`, `Wild_Crab`, `Wild_Penguin` (einer ist noch da), mit `Anim_*`.

**P4 Ausstattung.** Kai: `Quay_Edge_4`, `Quay_Corner`, `Quay_Steps`, `Quay_Bollard`, `Quay_Ladder`, `Quay_Lamp`, `Quay_Crane` (alter Hafenkran als Landmarke, 14 hoch, bewegt nichts), `Quay_Rail_4`, `Dock_Plank_4`, `Dock_Corner`, `Dock_Post`, `Dock_Rail_4`, `Dock_Lanterns_6`. Geräte: `Gun_Harpoon`, `Gun_Water` (`Anim_Yaw` mit `Anim_Pitch`), `Net_Fish` (`Anim_Net`, `Rope`), `Net_Pile`. Kram: Kisten und Reusen `Prop_Crates_A..C`, `Prop_Pots_A/B`, `Prop_Barrels_A/B`, `Prop_Ropes_A/B`, `Prop_Buoys_A..C`, `Prop_Anchor`, `Prop_Propeller`, `Prop_Nets_A/B`, `Prop_IceTable_A/B`, `Prop_Tuna`, `Prop_Swordfish`, `Prop_Forklift`, `Prop_HandCart`, `Prop_Scooter`, `Prop_FoodCart_A/B`, `Prop_Jukebox` (`Light_Neon`), `Prop_NeonSign_A..F` (stehend oder an der Wand), `Prop_Umbrella`, `Prop_CafeTable`, `Prop_Bench`, `Prop_Bin`, `Prop_Planter_A..C`, `Prop_Laundry_A/B`, `Prop_Hammock`, `Prop_Antenna`, `Prop_WaterTank`, `Prop_Grill`, `Prop_Goal`, `Prop_Mural_A..C`, `Prop_Cans_A/B`, `Prop_Weld`, `Prop_Scaffold_4`, `Prop_Timber`, `Prop_Fence_4`, `Prop_Barrier`, `Prop_Sandbags`, `Prop_Signs_A..C`, `Prop_LifeRing`, `Prop_Campfire`, `Prop_Tent`, `Prop_Surfboard`, `Prop_Statue` (Bronzeseemann, eine Möwe auf dem Kopf).

### Schnittstellen im Code

- **T1 liefert** `HarborPaths` (stellt alles von T1 auf, wie `BorderPaths`; `Current`, `Travelling`), `HarborBoats` mit `bool Riding`, `Vector3 Position`, `event Action<string> Landed`; `HarborSplash.Drown(Health body)` und `bool OverWater(Vector3)`; `WaterCannon.Douse` (`event Action<Vector3, float>`, löscht Feuer am Punkt); `HarpoonGun.Hit` (`event Action<Vector3>`); `GreatTank.Current` mit `Burst()`; `LighthouseLamp.Lit` (statisch je Raid) mit `event Action LitChanged`.
- **T2 liefert** `HarborDirector` (wie `CheckpointDirector`: `Current`, `Force`, `IsRunning`, `PlaceOf`, `Changed`), `HarborContent` (Prefab-Liste in `Resources/Harbor`, befüllt durch `HarborContentBuilder` von M1; T2 legt die Klasse als Erstes an, T1 benutzt sie mit), `ExitRule.Lamp` für `pilot_boat`, `HarborMovers` (Möwen, schaukelnde Boote, Papageien). Nutzt die Schnittstellen von T1.
- **B liefert** Prefab `Enemy_Dschungelmungel`, Leiche `Container_CorpseDschungelmungel` und stellt Gertrude, Lianen, Büsche, Riesenranke zur Laufzeit selbst auf (eigene Modelle). M1 trägt ihn in `MapBosses` und `RaidMaps` ein und hält die Arena frei.
- **Q** legt in `QuestRaidDirector` die Haken `BoatLandedNow(string landing)`, `HarpoonKillNow`, `DrownedNow`, `FishNetKillNow`, `TankBurstNow`, `LampLitNow` an; **T1** setzt sie.
- **M1 stellt** Festes unter seinem Dateinamen auf. Boote, Geschütze, Netze, Becken-Logik und alle Ereignisse stellen T1 und T2 zur Laufzeit auf, Orte aus `HarborPlan` oder `HarborLayout`. **M1 legt die Listen in `HarborLayout` als Erstes an** (`Exits`, `PlayerStarts`, `EventSpots`, `Landmarks`, `WhaleSpots`, `LinerBerth`, `SpoutCourse`, `FireBargeCourse`, `BloomSpots`, `SafeSpot`, `VaultSpot`, `Snipers`), damit M2, T1 und T2 dagegen übersetzen können.
