# Alle Raid-Events

Stand 24.12.2026. Alles hier lässt sich im Cheat-Menü auslösen: Reiter **Events** (F1, DEV-Knopf oder drei Finger). Läuft ein Event, ist sein Knopf grün. **Go there** teleportiert neben das Event. Laufende Events haben ein oranges „!“ auf beiden Karten (außer Staubsturm, Blackout, Signalausfall und Whiteout, die sind überall). Map-Events gehen nur im Raid auf ihrer Map, nicht in der Arena.

Im Code: `CheatEvents.cs` (Liste für das Menü), `IndustrialDirector`, `HarvestDirector`, `DepotDirector`, `ForestDirector`, `QuarryDirector`, `OldTownDirector`, `CheckpointDirector`, `HarborDirector`, `ValeriaDirector`, `SuburbsDirector`, `RaidEscalation`, `StormToll`.

## Jede Map: Raid-Uhr

| Cheat-Knopf | Was passiert | Wann normal |
|---|---|---|
| Storm warning | Banner „Dust storm in 2:00. It will take your health, head for an exit“ | 2 min vor Ablauf |
| Last call | Sturm kommt, alle Ausgänge offen, 60 s. 10 s vor dem Ende Sirene und letzte Warnung | Valeria 12, Harvest 16, Depot 18, Suburbs, Blackpine und Kestrel 20, Industrial, Old Tungelheim und Rust Harbor 22, Checkpoint Zero 24 min |
| Overtime | Der Sturm zieht Leben ab: draußen 3 pro Sekunde, unter einem Dach oder im Tunnel 1. Unter der Uhr steht rot „STORM -3 HEALTH/S“ | 60 s nach Last call |

**Kein Nachschub auf keiner Map** (seit 23.12.2026): keine Wellen, niemand wird alarmiert oder auf dich gehetzt, auch nicht nachts oder im Sturm. Nur der Sturm drängt am Ende. Einsteiger in Valeria (bis Level 10) verlieren halb so viel (1,5 draußen, 0,5 drinnen) und hören 60 s und 25 s vor dem Sturm noch eine Warnung. Die alten Wellen gibt es im Code noch hinter `RaidClockSettings.Reinforcements`, keine Map schaltet sie ein.

**Gegnerzahl:** Jede Map würfelt pro Raid eine Zahl in ihrer Spanne (`EnemiesMin`/`EnemiesMax` in `RaidMaps.cs`, nachts obere Hälfte). Trupps, die ein Event oder ein Boss bringt, ersetzen gleich viele ruhige Gegner weit weg vom Spieler (`EnemyRange.MakeRoom`). Sind keine mehr da, kommt der Trupp kleiner oder gar nicht. Ausnahme: Wölfe und Hunde in Blackpine zählen nicht mit.

Die Knöpfe spulen die Uhr vor, nie zurück. Geplante Map-Events, die dabei fällig werden, starten mit.

## Harvest Fields (5)

Pro Raid drei: eins der vier anderen, dann immer der Staubsturm, dann noch eins.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Dust storm | DUST STORM INCOMING | 8 s Warnung, dann zieht die Front über die Map. Etwa 45 s sieht jeder nur 45 % so weit |
| Runaway combine | RUNAWAY COMBINE | Mähdrescher ohne Fahrer fährt durch das Golden Sea, das Mähwerk tötet, er verliert 2 Kisten. Gesprengt (700 HP) gibt er einen Waffenkoffer |
| Field fire | FIELD FIRE | 6 s Warnkreis, dann brennt das Feld mit dem Wind weiter |
| Supply drop | SUPPLY DROP INBOUND | Flugzeug wirft einen Waffenkoffer mit rotem Rauch ab |
| Irrigation | IRRIGATION ONLINE | Beregnungsarm dreht 70 s schneller, Matsch bremst auf 60 %, Wasser löscht Feuer |

## Tungelheim Industrial Zone (6)

Pro Raid zwei verschiedene: eins zwischen Minute 3 und 8, eins zwischen 11 und 16.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Freight train | FREIGHT TRAIN INBOUND | Zug fährt ein (überfährt alles), steht 75 s mit 2 Kisten und 2 Wachtrupps, fährt zurück |
| Shift change | SHIFT CHANGE | 6 s Sirene, zwei Dreiertrupps laufen zur Gießerei, ihr Umkleideraum mit Waffenkoffer ist frei |
| Blackout | POWER FAILURE | 60 s Strom weg: Lampen und Bänder aus, Tresortür offen, Gegner sehen 65 % so weit |
| Gas leak | GAS LEAK: REFINERY | Gaswolke wächst in 20 s von 4 auf 12 m, 80 s lang, 2 Gasser, 3 Kisten in der Nähe mit bester Beute |
| Crane drop | CRANE OVERLOAD | Kran schwenkt 8 s und lässt eine Kiste fallen, laut bis 40 m |
| Furnace tapping | FURNACE TAPPING | Schlackerinne dreimal je 8 s glühend, die Gießerei räumt sich |

## Tungelheim Depot (5)

Pro Raid zwei verschiedene: eins zwischen Minute 2:31 und 5:46, eins zwischen 9:22 und 13:19 (bei 18 min Raid-Uhr). Steht der Spieler gerade an einem Ausgang oder läuft schon ein Event, kommt es 20 s später.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Armored train | ARMORED TRAIN | Panzerzug hält 80 s mitten auf Gleis 2: Geschützturm (450 HP, rote Bahn 1 s vor jedem Schuss), zwei Dreiertrupps, zwei Wachen, Tresorwagen mit 2 Waffenkoffern |
| Unscheduled arrival | UNSCHEDULED ARRIVAL | Alle Lampen gehen aus, ein Zug ohne Nummer steht 50 s mit offenen Türen im Dampf, 2 Waffenkoffer. Er hält am Bahnsteig, wenn der 4:15 Platz lässt, sonst auf Gleis 2. Wer drin bleibt, wird am anderen Ende abgesetzt |
| Derailment | DERAILMENT | Die letzten drei Wagen eines Güterzugs kippen am Rangierbahnhof nach Süden, 5 s vorher rote Fläche. 3 Kisten, drei Brände für 75 s. Die Wagen bleiben bis zum Ende liegen |
| Signal failure | SIGNAL FAILURE | 60 s sind Tafel, Glocken, Signale und Schranken tot. Es bleiben das Pfeifen und das Glühen der Gleise, erst 2 s vorher |
| Mail run | MAIL RUN | Postzug rast über Gleis 2 und wirft 5 Säcke ab, Ringe am Boden zeigen vorher wo. 2 davon sind besser gefüllt |

Kein Event, sondern Fahrplan (immer da, `DepotTimetable`):

- **Güterzug, Gleis 1:** alle 90 bis 120 s, 5 m/s, hält 20 s am Güterschuppen, zum Mitfahren. Jeder dritte hat eine Kiste, Wachen hat keiner.
- **Express, Gleis 2:** alle 70 bis 110 s, hält nie, tötet. 6 s vorher Glocke, rote Signale, Schranken und glühende Schienen.
- **Der 4:15, Gleis 3:** steht ab 4:15 Raid-Zeit 45 s am Bahnsteig, danach alle 4 min. Ausgang „The 4:15“: 3 s im Kreis stehen oder beim Abfahren drin sitzen.
- **Rangierlok:** alle 100 bis 140 s verschiebt sie Wagen auf einem der fünf Gleise, 5 s vorher Glocke und Markierung. Ein Weg von Süd nach Nord bleibt immer offen.

Kommt ein Event-Zug dem Fahrplan in die Quere, steht der reguläre Zug als CANCELLED auf der Tafel. Spulen die Raid-Uhr-Knöpfe vor, fallen die übersprungenen Züge aus.

## Blackpine Forest (5)

Pro Raid zwei verschiedene: eins zwischen Minute 2:48 und 6:24, eins zwischen 10:24 und 14:48 (bei 20 min Raid-Uhr). Steht der Spieler an einem Ausgang, sitzt er auf dem Schlitten oder läuft schon ein Event, kommt es 20 s später. Findet es keinen Platz, versucht es das alle 20 s wieder.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| White stag | THE WHITE STAG | Leuchtende Hufspuren beginnen 8 m neben dir und führen 20 bis 110 m weit zu einem weißen Hirsch. Wer ohne Schuss herankommt, bekommt einen Waffenkoffer. Ein eigener Schuss im Umkreis von 28 m verscheucht ihn, dann gibt es nur eine einfache Kiste. Nach 150 s ist er weg |
| Whiteout | WHITEOUT | 5 s Wind, 6 s zieht es zu, 60 s Schneesturm. Gegner sehen nur 40 % so weit, alte Spuren verwehen und neue halten 3 s |
| Wolf moon | WOLF MOON | Ein Rudel aus bis zu 7 Wölfen kommt vom Kartenrand und jagt dich, der Leitwolf trägt gute Beute. Der Marker folgt dem Rudel, nach 150 s endet das Event |
| Lights come on | THE LIGHTS COME ON | Der große Baum am Wintermarkt leuchtet 75 s, das Karussell dreht sich, darunter liegen ein Waffenkoffer und eine Kiste (einmal je Raid). Nach 6 s kommen zwei Dreiertrupps. Startet auch durch die Quest am Marktbaum |
| Open season | OPEN SEASON | Leuchtkugel über dir, zwei Dreiertrupps gehen zuerst dorthin und folgen dann 60 s lang deinen Spuren. Sind alle tot, liegt beim letzten ein Waffenkoffer. Nach 120 s endet das Event |

Kein Event, sondern immer da:

- **Spuren:** halten im tiefen Schnee etwa 75 s, Rennen macht tiefere. Gegner, die dich im Kampf verlieren, folgen ihnen. Anzeige unter der Uhr: „HUNTERS ON YOUR TRAIL“, danach „TRAIL LOST“. Auf Wegen, Eis, Schlittenbahn und Böden bleiben keine.
- **Eis:** Stehen (ab 2,5 s), Rennen, Schüsse und Explosionen belasten dünne Schollen. Zwei Stufen Risse, dann 0,8 s roter Ring, dann bricht sie. Im Wasser: 20 Schaden, 1,5 s fest, danach ans feste Eis und 6 s langsamer. Dicke weiße Schollen halten immer und führen zum Flugzeug. Ein Loch friert nach 40 s zu.
- **Schlitten:** oben an der Bahn herantreten. Stick lenkt und bremst, Ausweichrolle springt ab, Bremsen bis zum Stand steigt ab. Fährt Gegner um. 45 s später steht wieder einer oben.
- **Fallen:** Bärenfalle 25 Schaden und 1,5 s fest, Netz 2,5 s fest, Baumstamm 40 Schaden und Stoß. In der Nähe zeigt ein Ring sie an. Schuss (Bärenfalle, Netz) oder Explosion löst sie aus. Gegner im Kampf tappen auch hinein.
- **Letzte Gondel:** steht ab 3:00 alle 3 min für 40 s, 10 s vorher Glocke.
- **Wolfsrudel:** 4 bis 5 Wölfe von der Höhle aus, Lagerfeuer halten sie fern.

## Kestrel Quarry (5)

Pro Raid zwei verschiedene: eins zwischen Minute 3:00 und 6:24, eins zwischen 10:24 und 14:48 (bei 20 min Raid-Uhr). Steht der Spieler an einem Ausgang, fährt er Seilbahn, zählt gerade eine Sprengung oder läuft schon ein Event, kommt es 20 s später. Findet es keinen Platz, versucht es das alle 20 s wieder.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Fire in the hole | FIRE IN THE HOLE | Acht Ladungen gehen in 20 s nacheinander die Terrasse entlang hoch, jede 1,5 s vorher rot (60 Schaden, Radius 3,4 m). Am Ende liegt eine Goldader frei, davor Waffenkoffer und Kiste (einmal je Raid) |
| Lake drains | THE LAKE DRAINS | Das Wasser sinkt in 20 s um 1,5 m, am versunkenen Kipper steht ein Waffenkoffer. Nach 90 s kommt es in 20 s zurück, Anzeige „WATER RETURNS“. Wer noch unten ist, wird ans Ufer gespült |
| Runaway truck | RUNAWAY TRUCK | 5 s Hupe, dann donnert ein Muldenkipper den ganzen Haul Road hinunter, rote Bahn voraus. 400 Schaden für Gegner, 120 für dich. Unten kippt er um: Waffenkoffer und 2 Kisten (einmal je Raid) |
| Lunch break | LUNCH BREAK | 45 s lang gehen alle zur Kantine, außer den Wachen an den Ausgängen und am Magazin und wer gerade kämpft |
| Falcon hour | FALCON HOUR | Alle Falken kreisen über einem Lager: Vierertrupp mit Champion, Waffenkoffer und Kiste. Endet, wenn der Trupp tot ist, sonst nach 170 s |

**Next blast** ist kein Event: Der Knopf zündet die nächste Ladung mit 15 s Warnung.

Kein Event, sondern immer da:

- **Sprengungen:** vier verschüttete Wege, der erste bei 2:30, dann alle 2:30 einer in zufälliger Reihenfolge. 15 s Warnung mit Horn, roter Zone und Countdown unter der Uhr, dann 80 Schaden im Umkreis von 9 m auf den Ebenen des Weges. Offene Wege zeigt die Karte mit „^“. Zwei offene Wege öffnen den Ausgang Rim Trail.
- **Zündkästen:** einer je Ladung, 1,5 s danebenstehen, dann geht sie nach 8 s hoch. Kills zählen für dich.
- **Seilbahn:** alle 9 s ein Kübel vom Rand in die Grube. Hineinlaufen genügt, unten steigt man von selbst aus. Schüsse gehen auch auf Gegner auf anderen Ebenen.
- **Brecher:** Hebel 1 s halten, 2 s Warnlampe, 30 s Band und Backen, 20 s Pause. Gegner sterben darin, du nimmst 60 Schaden und wirst zur Seite geworfen. Leichen und Beute bleiben vor den Backen liegen.
- **Lose Blöcke:** acht an den Kanten, 60 Leben. Sie fallen eine Ebene tiefer und rollen 12 m, 70 Schaden (Boss 80), danach sind sie Deckung.
- **Falken:** fliegen auf, wo jemand rennt, auch Gegner. Einer kreist über einer versteckten Kiste.

## Old Tungelheim (5)

Pro Raid zwei verschiedene: eins zwischen Minute 3:05 und 6:36, eins zwischen 11:00 und 15:50 (bei 22 min Raid-Uhr). Steht der Spieler an einem Ausgang, ist er im Tunnel oder läuft schon ein Event, kommt es 20 s später. Kein Event bringt Gegner, und Fraktionskämpfe gibt es hier nicht: Was geräumt ist, bleibt geräumt (`NoReinforcementsTests` prüft den Code darauf).

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Lights on | THE LIGHTS ARE ON | 60 s Strom: Fenster und Laternen leuchten, drei Rollläden gehen auf, dahinter liegt Beute. Danach schließen sie wieder, aber nie, solange du drin oder darunter stehst |
| Last tram | THE LAST TRAM IS RUNNING | Nach 6 s Glocke kommt eine Straßenbahn, hält 20 s am Markt und fährt nach Westen weiter. Von Norden aufsteigen: ein Waffenkoffer und zwei Kisten an Bord, Mitfahren geht. Vor ihr rote Bahn: 400 Schaden für Gegner, 90 für dich. Am Ende der Straße müssen alle raus, was noch in den Kisten liegt, ist weg |
| Opera night | THE CURTAIN RISES | 75 s Musik im Theater: Der Vorhang geht auf, ein Waffenkoffer und zwei Kisten kommen aus der Bühne hoch. Im Umkreis von 30 m hört niemand Schüsse. Ungeöffnetes versinkt am Ende wieder |
| Runaway float | THE PARADE ROLLS AGAIN | 5 s Orgel, dann rollt der Festwagen mit dem Pappstier durch die Straßen, rote Bahn voraus. Gleicher Schaden wie die Bahn. Er verliert drei Kisten und zerschellt am Ende mit einem Waffenkoffer (einmal je Raid) |
| Falling hand | THE CLOCK LOSES A HAND | 3 s roter Ring, dann stürzt der Minutenzeiger auf den Platz: 300 Schaden für Gegner, 70 für dich. Danach regnet es neun Messingteile, die man verkaufen kann, das beste zuletzt (einmal je Raid) |

**Next bell** ist kein Event: Der Knopf lässt die Rathausuhr sofort schlagen.

Kein Event, sondern immer da:

- **Rathausuhr:** schlägt zuerst nach 3:00, dann alle 4 min. 14 s lang hört niemand Schüsse, und die nächste Stundentür geht auf. Sie ruft niemanden.
- **Ausgang Tower Rope:** öffnet nach zwei Schlägen, vorher steht dort „2 bells to go“.
- **Ausgang Last Line:** im Tunnel, wird gerufen. Solange du im Kreis stehst, fährt die Bahn ein, die Geisterbahn bleibt dann weg.

## Checkpoint Zero (6)

Pro Raid drei verschiedene (bei 24 min Raid-Uhr): eins zwischen Minute 2:24 und 4:34, eins zwischen 8:38 und 11:17, eins zwischen 14:53 und 17:46. Nie zwei zugleich, auch nicht über das Cheat-Menü: Läuft eins, startet kein zweites. Danach sind mindestens 75 s Ruhe. Steht der Spieler an einem Ausgang oder fährt er Floß oder Seil, wartet das Event, bis er 6 s wieder auf eigenen Füßen steht. Kein Event bringt Gegner oder ruft welche, Fraktionskämpfe gibt es hier nicht (`NoReinforcementsTests` prüft den Code darauf).

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Breakthrough | SOMETHING HEAVY IS COMING | 8 s Motor, dann rollt der Panzer aus der Warteschlange los, rote Bahn voraus. Er walzt Autos platt, bricht die Schranken, drückt das Haupttor ein (es bleibt für den Raid offen) und zündet Minen. Am Ende seines Wegs im Mohn geht die Luke auf: 3 Behälter (einmal je Raid) |
| Patchwork balloon | LOOK UP | Ein Ballon aus Bettlaken zieht von West nach Ost über die Karte und wirft fünf Säcke ab, ein Ring zeigt 3 s vorher wo. Er landet jenseits des Flusses, dort liegen 3 Behälter (einmal je Raid) |
| Border open | THE BORDER IS OPEN FOR SIXTY SECONDS | 60 s sind alle Lampen am Tor grün, Tor und Schranken offen, Alarm, Scheinwerfer und Geschütze aus. Der Tresorraum steht offen: Waffenkoffer, Kiste und Schmuck. Er schließt danach wieder, aber nie, solange du drin bist. Das Border House braucht weiter ein Visum |
| Lost luggage | ALL BAGS MUST GO | Das Kofferband dreht durch und schleudert 20 Koffer über Zollhalle und Streifen. Ein roter Ring zeigt mindestens 2 s vorher den Einschlag (15 Schaden, Gegner 60). Jeder platzt auf, der letzte ist der beste (einmal je Raid) |
| Fireworks | WHO KEEPS FIREWORKS IN A SHED | 6 s brennt der Schuppen im Hof der beschlagnahmten Sachen, dann fliegt er in die Luft (roter Kreis, 55 Schaden, Gegner 200). 40 s Raketen, sieben davon flach über den Hof, rote Bahn 1,8 s vorher. Gegner im Umkreis von 20 m sind geblendet, Schüsse hört dort niemand. Ein Waffenkoffer und 2 Kisten (einmal je Raid) |
| Thunderstorm | THE WIRE HUMS | Es wird dunkel und regnet. 14 Blitze im Abstand von 3 s in Mast, Draht, Minenfelder und Mohn, Ring 2 s vorher (40 Schaden, Gegner 140 und betäubt). Vier Schränke mit Elektroschloss in der Mauer springen auf und bleiben offen |

Unter der Uhr steht, was läuft: „TANK ROLLS 0:06“, „BALLOON LANDS 0:31“, „BORDER CLOSES 0:42“, „7 BAGS LEFT“, „FIREWORKS 0:31“, „LIGHTNING 0:30“.

Kein Event, sondern immer da:

- **Ausgang Border House:** öffnet erst mit gestempeltem Visum, vorher steht dort „needs exit visa“. Die Visastellen zeigt die Karte mit „^“, bis du eins hast. Der Sturm öffnet ihn wie jeden Ausgang.
- **Ausgang River Boat:** wird gerufen. Solange du im Kreis stehst, kommt das Boot den Fluss herunter.
- **Sturm:** In der Mauer, in der Zollhalle und im Eye bist du geschützt, auf dem Wehrgang und in der Bresche nicht.

## Rust Harbor (6)

Pro Raid drei verschiedene (bei 22 min Raid-Uhr): eins zwischen Minute 2:12 und 4:24, eins zwischen 8:08 und 10:20, eins zwischen 14:05 und 16:17. Nie zwei zugleich, auch nicht über das Cheat-Menü. Danach sind mindestens 75 s Ruhe. Steht der Spieler an einem Ausgang oder sitzt er im Boot, wartet das Event. Kein Event bringt Gegner oder ruft welche, Fraktionskämpfe gibt es hier nicht (`NoReinforcementsTests` prüft den Code darauf). Gegner, die ein Schlag über die Kante wirft, fallen ins Wasser. Der Spieler fällt nie hinein.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| She is back | SOMETHING BIG IS UNDER THE BOATS | Ein Wal springt dreimal aus dem Wasser, jedes Mal woanders. Schatten und roter Ring zeigen 3 s vorher den Einschlag (25 Schaden, Gegner 120). Danach rollt eine Welle 4 m über den Kai, Streifen 2 s vorher (12 Schaden, Gegner 70). Jeder Sprung spült einen Behälter an Land, der letzte ist ein Waffenkoffer |
| Ghost liner | NOBODY IS AT THE WHEEL | Nebel und eine Glocke, dann gleitet ein weißer Dampfer an den Nordkai und liegt dort 60 s. Über die Gangway kommst du an Deck: 2 Waffenkoffer, eine Kiste und das Silber der Kapitänstafel. Er tutet 15, 10 und 5 s vor dem Ablegen. Wer dann noch an Bord ist, steht wieder am Kai, mit allem, was an Deck lag (einmal je Raid) |
| Waterspout | HATS OFF | Eine Wasserhose zieht über das Becken und die Kais, ihr Weg ist am Boden markiert. Sie wirbelt Gegner hoch und lässt sie fallen (95 Schaden), dich schiebt sie weg (7). Es regnet Fische, 2 Kisten und einen Waffenkoffer, Ring 1,6 s vorher |
| Fire barge | THAT IS NOT A LANTERN | Eine brennende Schute voller Fässer treibt 50 s auf den Ostkai zu, ein Fass nach dem anderen geht hoch (Ring 1,2 s vorher). Lösch sie: 5 s mit der Wasserkanone, 8 s mit dem Boot daneben oder zwei Harpunen in den Rumpf. Dann gehört dir die Ladung, 3 Behälter. Sonst explodiert sie am Kai (Ring 3 s vorher, 55 Schaden, Gegner 220) (einmal je Raid) |
| Shore leave | LAST ORDERS, SAILORS | 45 s gehen in der Anchor Street alle Leuchtschriften an und die Jukebox spielt. Gegner dort tanzen 30 s, bis du sie triffst oder ihnen zu nahe kommst. Der Tresor hinter der Bar von The Drowned Note steht danach offen: ein Waffenkoffer und Schmuck |
| Bloom | IT SMELLS OF BANANAS | Acht Riesenblüten wachsen in 20 s an Ostkai und Boxtown und spucken 60 s lang Früchte: Mangos heilen 25, Kokosnüsse explodieren (roter Ring, 24 Schaden, Gegner 110), goldene Bananen sind Beute |

Unter der Uhr steht, was läuft: „SHE SURFACES 0:09“, „LINER ARRIVES 0:18“, „LINER LEAVES 0:42“, „WATERSPOUT 0:20“, „FIRE BARGE 0:31  FIRE 60%“, „FIRE IS OUT“, „SHORE LEAVE 0:30“, „BLOOM 0:50“.

Kein Event, sondern immer da:

- **Ausgang Pilot Boat:** öffnet erst, wenn die Lampe im Leuchtturm brennt, vorher steht dort „light the lighthouse“. Den Schalter zeigt die Karte mit „^“, bis sie brennt. Der Sturm öffnet ihn wie jeden Ausgang.
- **Ausgang Night Submarine:** wird gerufen. Solange du im Kreis stehst, taucht das U-Boot auf.
- **Boote:** Liegt der Geisterdampfer da, sind die Anleger „mole“ und „market“ zu („NO ROOM HERE“). Beide liegen am Nordkai und sind zu Fuß erreichbar. Die anderen vier bleiben frei, Boote im Weg werden weggeschoben.
- **Sturm:** Im Laderaum und auf der Brücke des Frachters und im Leuchtturm bist du geschützt, auf dem Deck nicht.

## Valeria Village (5)

Pro Raid zwei verschiedene (bei 12 min Raid-Uhr): eins zwischen Minute 1:41 und 3:22, eins zwischen 6:14 und 8:10. **Bis Level 3 nur Stuck trader, Hen run und Pond fog**, ab Level 4 alle fünf. Nie zwei zugleich, danach mindestens 75 s Ruhe, nicht am Ausgang, nicht im Tutorial, nicht während ein Versorgungsflugzeug da ist. Kein Event bringt neue Gegner. Eine Event-Kiste ist eine normale Supply Crate ohne Bonus.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Chapel bell | THE BELL RINGS. NOBODY IS PULLING | 45 s läutet die Kirche. Bis zu drei Trupps, die ohnehin da sind, gehen zum Dorfplatz (ohne Bosse). Hinter ihrem Rücken steht eine Kiste im Kirchhof |
| Runaway hay cart | HAY COMING THROUGH | 5 s Warnung mit roter Spur, dann rollt ein Heuwagen die Dorfstraße hinunter bis zur Absturzstelle. Er schubst (höchstens 15 Schaden, tötet dich nie, Gegner 45). Am Ende fällt eine Kiste herunter |
| Stuck trader | A TRADER LOST A WHEEL AND HIS TEMPER | Ein Händler steht mit kaputtem Rad am Straßenrand (drei mögliche Stellen). Halte 8 s das Rad, das hört man 9 m weit. Er bezahlt mit einer Kiste. Nach 85 s ist er weg |
| Hen run | THE HENS HAVE HAD ENOUGH | Acht Hühner rennen vom Hof durch das Dorf. Vier haben etwas im Schnabel, fang sie |
| Pond fog | THE POND IS BREATHING | 76 s Nebel, Gegner sehen nur 55 % so weit. Am Teich brennt eine Laterne neben einer Kiste, mit dem Nebel verschwindet sie |

Im Code: `ValeriaDirector.Current.Force(ValeriaEvent.ChapelBell)`. Plan und Orte: `ValeriaEventPlan.cs`.

## Tungelheim Suburbs (5)

Pro Raid zwei verschiedene (bei 20 min Raid-Uhr): eins zwischen Minute 2:48 und 5:36, eins zwischen 10:24 und 13:36. Sonst die gleichen Regeln wie in Valeria, ohne Levelgrenze.

| Cheat-Knopf | Banner | Was passiert |
|---|---|---|
| Ice cream truck | THE ICE CREAM MAN IS STILL ON SHIFT | Ein Eiswagen fährt seine Runde mit drei Stopps zu 9 s. Ein Eis am Fenster heilt 20, die Melodie hört man 13 m weit. Er bremst für jeden. Am Ende fällt eine Kiste heraus |
| Power back | SOMEBODY PAID THE ELECTRICITY BILL | 60 s ist überall Strom, alle Fenster und Lampen gehen an. Der Lotto-Automat an der Kreuzung zahlt nach 10 s Hebelziehen vier Kleinigkeiten aus, laut (13 m) |
| Car alarms | WHO TOUCHED THE CAR | Vier Autos nacheinander heulen los, je 14 m weit zu hören. Beim letzten springt der Kofferraum auf. Nach 65 s ist er wieder zu |
| Closing sale | CLOSING SALE. SIXTY SECONDS | Das Lager hinter dem Supermarkt öffnet genau 60 s, darin steht eine Kiste. Was dann noch drin ist, bleibt drin. Du wirst nie eingesperrt. Steht dort in diesem Raid schon etwas anderes, kommt ein anderes Event |
| Fire drill | THIS IS A DRILL. WALK, DO NOT RUN | 50 s Feueralarm in der Schule. Bis zu drei vorhandene Trupps stellen sich auf dem Hof auf, hinter der Schule steht eine Kiste |

Im Code: `SuburbsDirector.Current.Force(SuburbsEvent.IceCreamTruck)`. Plan und Orte: `SuburbsEventPlan.cs`.

Acht weitere Maps sind erst angekündigt und haben noch keine Szene.

## Kein Event, aber auch wechselnd (nicht im Reiter)

- **Varianten:** Lager, Straßensperren, Konvoi, Verstecke. Werden beim Laden der Map ausgewürfelt und lassen sich danach nicht zuschalten.
- **Tag oder Nacht:** Auswahl beim Raidstart; die Uhrzeit steht im Reiter **World**.
- **Feste Gefahren in Industrial:** Autopresse, Dampfventile, Förderbänder. Sind immer da.
