# Checkpoint Zero, Nachtrag: voller

Orhan hat das Gameplay gesehen: Die Karte ist ihm zu leer. Er will mehr Gebäude, passende Sachen und dass mehr los ist.
Messung (Abstand zum nächsten Hindernis): Mohnstreifen 7–14 m, Dorf im Nordosten und Südosten 8–14 m, der Westen hat Kleinkram, aber kaum Häuser zum Hineingehen.
Ziel: Im Mohnstreifen und im Dorf ist man nirgends weiter als etwa 6 m von etwas Festem entfernt (außer Festplatz, Straße, Fluss, `GetawayLane`), im Westen gibt es Häuser zum Durchsuchen.

Regeln: keine neuen Gegner und kein Nachschub, keine Wiederholung, keine Containerrätsel. Low Poly, aber schön. Jedes Haus erzählt etwas. Es gelten die Bauregeln aus `2026-12-23-checkpoint-zero-design.md` und `tools/blender/checkpoint/places.py`.

## Neue Modelle (Name, Größe x/y/z in m, begehbar)

Westen und Mohnstreifen, Datei `tools/blender/checkpoint/west2.py`, Modul `west2`:

| Modell | Größe | Begehbar | Was es ist |
|---|---|---|---|
| `Place_PetrolStation` | 16/6/12 | Laden ja | „LAST PETROL": Zapfdach, zwei Säulen, kleiner Laden, Preis steht auf „ASK" |
| `Place_CaravanHotel` | 14/8/9 | Erdgeschoss ja | drei gestapelte Wohnwagen als Hotel, Leiter, Leuchtschild |
| `Place_FieldHospital` | 14/5/8 | ja | Lazarettzelt, Betten, Vorhänge |
| `Place_Exchange` | 7/5/6 | ja | Wechselstube, Kurstafel voller Striche |
| `Place_TruckHall` | 16/7/10 | ja | Halle für die Lastwagenkontrolle mit zerlegtem Laster |
| `Place_FarmRuin` | 14/7/10 | ja, ohne Dach | Bauernhaus, das vor der Grenze da war, der Tisch ist noch gedeckt |
| `Place_Windmill` | 9/14/9 | nein | alte Mühle, `Anim_Sails` dreht sich um z |
| `Place_Greenhouse` | 12/5/6 | ja | Gewächshaus voller Mohn, Glas halb zerbrochen |
| `Place_Bunker` | 10/4/8 | ja | Betonbunker mit Sehschlitzen, innen ein Wohnzimmer |
| `Place_PlaneWreck` | 14/4/12 | nein | abgestürztes Postflugzeug, Briefe überall |
| `Place_SpeakerTower` | 4/11/4 | nein | Lautsprecherturm der Grenze |

Dorf, Datei `tools/blender/checkpoint/far2.py`, Modul `far2`:

| Modell | Größe | Begehbar | Was es ist |
|---|---|---|---|
| `Place_FerrisWheel` | 14/15/6 | nein | kleines Riesenrad, `Anim_Wheel` dreht sich um z, Gondeln bleiben aufrecht (`Anim_Cabin_0..7`) |
| `Place_Bakery` | 12/8/10 | ja | Bäckerei, Riesenbrezel auf dem Dach |
| `Place_Cinema` | 14/9/12 | ja | Kino, Leuchttafel „NOW SHOWING: HOME", Sitzreihen |
| `Place_FireStation` | 14/9/11 | ja | Feuerwache mit rotem Löschwagen, Schlauchturm |
| `Place_RowHouses` | 18/9/9 | mittleres Haus | drei schmale bunte Häuser |
| `Place_SheepBarn` | 12/7/9 | ja | Schafstall mit Heuboden |
| `Place_Market` | 14/4/10 | ja, offen | Markthalle mit vier verschiedenen Ständen |
| `Place_Watermill` | 11/8/9 | ja | Wassermühle am Ufer, `Anim_Wheel` dreht sich um x, steht mit der Radseite zum Fluss (Westen) |
| `Place_FlowerShop` | 7/5/6 | ja | Blumenladen, gibt jedem Ankommenden einen Strauß |
| `Place_Treehouse` | 7/9/7 | nein | großer Kirschbaum mit Baumhaus und Schaukel |

Höchstens 5000 Dreiecke je Haus, 2500 je kleines Ding, zusammen höchstens 90.000. Wenige Materialien. Möbel, die zum Haus gehören, baut das Haus gleich mit (Räume brauchen keine eigenen `Room_`-Modelle).

## Platzierung

`CheckpointLayout.Landmarks` und der Rest gehören der Platzierung (Agent M2). Dazu pro begehbarem Haus zwei bis drei Kisten, Wege, Zäune, Kleinkram zwischen den Häusern und Leben: Tauben, Rauch aus Schornsteinen, Wäsche im Wind, Lichter am Abend.
