# Signal Mountain: Entwurf und Bauplan

Stand 25.12.2026. Map-ID `signal`, Szene `Raid_Signal`, Level 25, nach `Q-MAIN-5-02`. Von Orhan freigegeben: The Announcer und seine Geschichte. Vorgabe: sehr groß, sehr voll, einzigartig, drei Bosse, sehr schwer, neue Items nur hier. Die Bosse 1 und 2, die Items und der Grundriss sind Vorschläge von Claude dazu. Vorbild für Dateien und Tests: Hollow Mine und Kestrel Quarry (Terrassen).

## 1. Die Idee

**Ein ganzer Berg, der zuhört. Man steigt drei Stufen hinauf, und eine Stimme liest vor, was man gerade tut.**

1. **Aufstieg:** Start unten im Südwesten, Gipfel im Nordosten. Fünf Stufen zu je 4 m, vom Fuß (0 m) über Wiese, Schulter und Grat bis zum Gipfel (16 m). Die Kamera schaut aus Südwesten, das Höhere liegt also immer hinter dem Spieler und verdeckt ihn nie. Unter der Kante liegt das **Wolkenmeer**.
2. **Die Stimme:** Lautsprecher auf der ganzen Karte. Sie meldet echte Taten: „Somebody opened the archive.“ „Shots at the west dish.“ Trupps in der Nähe gehen nachsehen. Lautsprecher lassen sich zerschießen, dann ist dieser Bereich taub.
3. **Drei Sender**, jeder gibt dem Berg eine Fähigkeit, die nach dem Abschalten weg ist: Suchscheinwerfer (West), Wetter (Ost), Störsender auf der Minimap (Relay Hall). Reihenfolge frei. Die Lichter am Mast zeigen den Stand von überall.
4. **Sind alle drei aus, öffnet sich das Studio.** Dort wartet The Announcer.
5. Niemand kommt nach. Geräumt bleibt geräumt.

## 2. Größe und Orte

240 x 240 m (Industrial: 220 x 220). Raid-Zeit 32 Minuten, die längste im Spiel.

| Stufe | Ort | Was |
| --- | --- | --- |
| Fuß | Pass Road | Serpentine, Schranke, umgekippter Übertragungswagen |
| Fuß | Pilgrim Camp | Zelte von Leuten, die der Stimme gefolgt sind; Radios an Schnüren |
| Fuß | Valley Station | Talstation der Seilbahn, Werkstatt |
| Fuß | Antenna Farm | Wald aus Drahtantennen und Spanndrähten |
| Fuß | Radio Museum | begehbar, alte Geräte, ein Rätsel |
| Schulter | West Dish | drehende Riesenschüssel auf Schienen, Sender 1, **Boss 1** |
| Schulter | Staff Village | sechs begehbare Häuser, Küche, Schule für drei Kinder |
| Schulter | Relay Hall | Röhrenschränke, zwei Stockwerke, Sender 3, stärkste Wache |
| Schulter | Tape Archive | Tonbänder bis unter die Decke, Schlüsselraum |
| Schulter | Concert Hall | leerer Sendesaal mit Flügel, Bühne, Rang |
| Schulter | Weather Garden | Messfeld, Ballonhalle, Blitzableiter, Sender 2, **Boss 2** |
| Schulter | Wind Bridge | Hängebrücke über die Schlucht, kürzester Weg, ohne Deckung |
| Gipfel | Bunker Door | Notstudio im Fels, Zugang zum geheimen Raum |
| Gipfel | Mirror Lake | kleiner Bergsee, der Mast spiegelt sich |
| Gipfel | The Mast | rot-weißer Sendemast, 60 m, von überall zu sehen |
| Gipfel | The Studio | runde Arena unter dem Mast, **Boss 3** |

**Ausgänge:** Cable Car (`CallIn`, laut, Schulter), Pass Road (`Always`, ganz unten), Goat Path (`OpensAfter` 300 s, Westkante), Rescue Balloon (nur mit dem Item).

**Wege:** Von jeder Stufe führen mindestens drei Wege zur nächsten: Straße, Treppe, Klettersteig oder Brücke. Nichts endet einfach.

**Farben:** Fels blaugrau, Gras blass, Beton hell, Mast rot-weiß, Schüsseln creme, Warnlicht rot, Sonne warm und tief. Kein Schnee, der gehört Blackpine.

**Es gelten die Zahlen in `Scripts/Raid/Signal/SignalPlan.cs`** (Kanten, Orte, Rampen), Bild: `docs/devlog/signal/grundriss.png`. Vom Start zum Gipfel sind es rund 300 m, ohne Kampf 100 Sekunden. Klettersteig, Hängebrücke und Seilbahn kommen als Abkürzungen dazu.

## 3. Die drei Bosse

### The Lineman (West Dish)
Hielt die Leitungen instand und hört nur noch auf den Strom. Klein, schnell, Klettergurt, Schweißmaske, Kabeltrommel auf dem Rücken.
- Er hängt an Seilen zwischen drei Masten und schießt von oben. Ein Schuss auf den Isolator des Mastes holt ihn herunter, dann ist er offen.
- Am Boden legt er Kabel. Nach 1,2 s Glühen stehen sie unter Strom und teilen den Platz.
- Ab 50 % dreht sich die Schüssel und schiebt einen Strahl über den Platz; hinter den Betonsockeln ist man sicher.

### The Weatherman (Weather Garden)
Sagte das Wetter voraus, bis er beschloss, es selbst zu machen. Groß, Regenmantel, Schirm als Schild, Ballon am Rücken.
- Drei Wetter im Wechsel, vorher angesagt: Nebel (er verschwindet, sein Barometer tickt), Hagel (Kreise am Boden), Gewitter.
- **Der Blitz schlägt in den höchsten Punkt neben ihm.** Lockt man ihn zu einem Blitzableiter, trifft es ihn selbst und der Schirm zerbricht. Ohne das hält der Schirm von vorn fast alles auf.
- Ab 40 % hebt ihn der Ballon an; den Ballon zerschießen, dann fällt er.

### The Announcer (The Studio)
Schmaler Mensch im Anzug, Kopfhörer, Panzerglas. Liest vor, ruft nie.
- **On Air (100 bis 50 %):** sagt jeden Angriff an, auch als Text: „Left side.“ (Schallwelle), „Stand still.“ (trifft nur Bewegung), „Take cover.“ (Druckwelle). Dazwischen ist das Glas offen.
- **Dead Air (50 %):** Licht aus, drei Lautsprecher reden, nur einer ist er. Der echte rauscht nicht, sein Licht blinkt im Takt.
- **Correction (ab 50 %):** schneller, und eine von vier Ansagen wird berichtigt: „Left side. Correction: right.“ Danach bleibt Zeit zum Laufen.
- **Final Bulletin (15 %):** er liest die Taten dieses Raids vor (Kills, Sender, Bosse), während alle drei Angriffe nacheinander kommen.

Alle Angriffe sind zu Fuß zu vermeiden (3,12 m/s, 0,6 s Reaktion), das prüft ein Test wie bei The Mori. Jeder Boss hat seine eigene Trophäe, die Trophäenwand wächst von 13 auf 16 Haken.

## 4. Geschichte

Emil Sander war Sprecher bei Radio Haldenmark: Wetter, Zugzeiten, Geburtstagsgrüße. Am letzten Tag bekam er einen Zettel: „Weiterlesen, bis neue Meldungen kommen.“ Es kamen keine, also schrieb er sie selbst. Die drei Tage an der Grenze, der neue Foreman, die Befehle an die Raider: alles vorgelesen, nichts davon hatte jemand befohlen. **Es gibt niemanden über ihm.** Damit ist die Stimme aus Akt VI aufgelöst (Masterplan 10.7 anpassen).

**Finale:** Mara spricht über den letzten Sender zu allen Karten. Danach läuft im Camp ihr Radio.

## 5. Neue Items, nur hier

| Item | Art | Woher | Was |
| --- | --- | --- | --- |
| Long Wave | Gewehr, legendär | The Announcer, Bauplan | langsam, durchschlägt einen Gegner und trifft den dahinter |
| Arc Caster | Nahkampfwaffe mit Strom, episch | The Lineman | springt auf einen zweiten Gegner im Umkreis über |
| Storm Coat | Rüstung, episch | The Weatherman | weniger Schaden durch Strom, Feuer und Explosion |
| Studio Headset | Helm, episch | Tape Archive | zeigt schießende Gegner kurz auf der Minimap |
| Signal Jammer | Wurfgerät | Relay Hall | 10 s: Trupps in der Nähe rufen keine Hilfe, Geschütze schweigen |
| Rescue Balloon | Einmal-Gerät | Ballonhalle, selten | 30 s laut warten, dann Ausgang an Ort und Stelle, nur im Freien |
| Golden Record, Storm Glass, Glass Valve | Wertsachen | Karte | Verkauf, Quests, Tausch |
| Microphone, Climbing Spurs, Barometer | Trophäen | Bosse | Trophäenwand |

Werte über die Wirtschafts-Simulation; keine Waffe über dem Schaden pro Sekunde der heutigen Spitze, der Reiz liegt in der Eigenart.

## 6. Schwierigkeit

Sehr schwer, die schwerste Karte: 36 bis 46 Gegner, `RaidThreat` über Checkpoint Zero, auf dem Gipfel mindestens Veteranen. Suchscheinwerfer und Durchsagen machen lautes Spielen teuer, bis die Sender aus sind. Fair bleibt: jeder tödliche Angriff ist vorher zu sehen, ein Raid lohnt sich auch ohne Bosse.

## 7. Ereignisse und Leben

Sechs Ereignisse, je Raid ein bis zwei: Gewitterfront, Versorgungsballon, stehende Seilbahnkabine mit Beute, Sendepause (60 s völlige Stille, alle Gegner taub), Wunschkonzert (Musik aus allen Lautsprechern übertönt Schüsse), Echo (Schüsse werden an falscher Stelle gemeldet). Dazu Ziegen, Dohlen, Windräder, wehende Tücher, wandernde Wolken, Radios mit Fetzen aus anderen Karten.

## 8. Technik und Grenzen

- **Handy:** nur Bereiche nahe am Spieler sind aktiv (wie Industrial), gleiche Bauteile als Instanzen. Ziel im APK höchstens 45 MB, Planwert sonst 30.
- **Höhe:** Terrassen-Gelände wie Kestrel Quarry, Häuser mit Stockwerken nur in Relay Hall und Concert Hall. Vor dem Bau prüfen, ob `Storeys` und Terrassen zusammen gehen.
- **Speicherplatz am Mac:** 13 GB frei (25.12.2026).

## 9. Reihenfolge

1. `SignalPlan.cs` (gemeinsame Zahlen) mit Tests, Kasten-Version der Karte zum Durchlaufen
2. Baukasten in Blender, Gelände, Orte
3. Sender, Lautsprecher, Scheinwerfer, Wetter
4. Lineman, Weatherman, Announcer
5. Items, Quests, Schlüsselraum, Trophäen, Ereignisse
6. Musik, Kartenbild, Handy-Messung, voller Testlauf

Nach 1, 2 und 4 bekommt Orhan etwas zum Ansehen oder Spielen.
