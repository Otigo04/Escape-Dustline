# Alle Raid-Events

Stand 22.12.2026. Alles hier lässt sich im Cheat-Menü auslösen: Reiter **Events** (F1, DEV-Knopf oder drei Finger). Läuft ein Event, ist sein Knopf grün. **Go there** teleportiert neben das Event. Laufende Events haben ein oranges „!“ auf beiden Karten (außer Staubsturm und Blackout, die sind überall). Map-Events gehen nur im Raid auf ihrer Map, nicht in der Arena.

Im Code: `CheatEvents.cs` (Liste für das Menü), `IndustrialDirector`, `HarvestDirector`, `RaidEscalation`.

## Jede Map: Raid-Uhr

| Cheat-Knopf | Was passiert | Wann normal |
|---|---|---|
| Reinforcements | Erste Welle kommt vom Kartenrand, Patrouillen suchen dich. Danach alle 90 s eine Welle | nach 60 % der Zeit: Valeria 7:12, Harvest 9:36, Suburbs 12:00, Industrial 13:12 |
| One more wave | Ein Trupp sofort, die Uhr bleibt stehen, wo sie ist | nur Cheat |
| Storm warning | Banner „Dust storm in 2:00“ | 2 min vor Ablauf |
| Last call | Sturm kommt, alle Ausgänge offen, 60 s | Valeria 12, Harvest 16, Suburbs 20, Industrial 22 min |
| Overtime | Alle 30 s eine Welle, alle jagen dich | 60 s nach Last call |

Die Knöpfe spulen die Uhr vor, nie zurück. Geplante Map-Events, die dabei fällig werden, starten mit. Nachts kommt die Verstärkung schon nach 45 % und mit einem Gegner mehr pro Welle.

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

## Valeria Village und Tungelheim Suburbs

Keine eigenen Events, nur die Raid-Uhr. Acht weitere Maps sind erst angekündigt und haben noch keine Szene.

## Kein Event, aber auch wechselnd (nicht im Reiter)

- **Varianten:** Lager, Straßensperren, Konvoi, Verstecke. Werden beim Laden der Map ausgewürfelt und lassen sich danach nicht zuschalten.
- **Tag oder Nacht:** Auswahl beim Raidstart; die Uhrzeit steht im Reiter **World**.
- **Feste Gefahren in Industrial:** Autopresse, Dampfventile, Förderbänder. Sind immer da.
