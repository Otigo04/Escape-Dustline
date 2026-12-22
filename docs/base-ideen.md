# Ideen für die Basis

Stand 22.12.2026. Nur Konzept, nichts gebaut. Angesehen: Bilder in `docs/devlog/camp-neu/`, die Pläne und der Code. Nicht selbst gespielt.

## Entscheidung von Orhan (22.12.2026)

Zufällig wirkt beides, eigene Gebäude und feste Deko. Gebaut werden Schritt 1 und 2 als **drei Viertel** (Markt, Werkhof, Aufbruch) mit Bildschildern, Maras Vorschlag und „Mara räumt auf“ mit Zurück. **Der Spieler entscheidet selbst, wo was hinkommt:** Gebäude stehen frei, auch außerhalb ihres Viertels und ohne Nachteil, und die Viertel lassen sich im Baumodus verschieben. Trophäenwand und Heimkehr kommen erst danach.

## Empfehlung

Das Camp braucht nicht mehr Deko. Es muss zeigen, **was wo ist** und **was du getan hast**. Vier Ideen gehören zusammen, in dieser Reihenfolge:

1. **Zunftschilder**: jedes Gebäude sagt, was es kann und ob es etwas für dich hat.
2. **Maras Bauplatz**: neue Gebäude landen bei passenden Nachbarn.
3. **Trophäenwand am Feuer**: jeder Boss hinterlässt etwas Sichtbares.
4. **Heimkehr durchs Tor**: das Camp reagiert auf deinen letzten Raid.

1 und 2 lösen „man weiß nicht, was was ist“ und „wirkt zufällig“. 3 und 4 lösen „langweilig“. Nach Schritt 2 am Handy ansehen.

## Woran es liegt

**Gesehen (Bild oder Code)**

- **Namen fehlen beim Laufen.** Gebäude zeigen ihren Namen nur im Baumodus. Nur Mara, die vier Händler und der Schneider tragen Namen. Schmieden, Storage, Locker und der Ausgang bleiben stumm, bis du davorstehst.
- **Vieles sieht gleich aus.** Alle fünf Stände haben dieselbe Form, nur Dach und Ware sind anders. Rüstungsschmiede und Rüstungshändler sind beide blau-weiß gestreift.
- **Das Spiel schlägt keinen guten Platz vor.** Ein neues Gebäude erscheint am freien Platz nahe der Bildmitte. In den Daten stehen Standardplätze, aber der Code benutzt sie nicht.
- **Requisiten versprechen etwas und tun nichts:** Aushang, Kartentisch, Zielscheibe.
- **Die Siedler haben keine Aufgabe.** Bis zu sechs laufen zu zufälligen Punkten. Kein Name, kein Gespräch, nicht auf den Wegen.
- **Das Camp kennt deine Taten nicht.** Der Camp-Code fragt weder Raid-Ergebnis noch Trophäen, Quests oder Story-Enden ab. Nur vier Gebäude wachsen sichtbar. Du startest immer an derselben Stelle, Tag und Nacht gibt es dort nicht.
- **Laufen lohnt sich kaum.** Inventory, Gear und Look öffnen fast dasselbe wie Storage, Locker und Schneider. Auch handeln geht über den Shop.

**Vermutet**

- Der Locker ist ein Frachtcontainer, das Storage ein offener Schuppen. Viele halten wohl den Container für das Lager.
- Mara trägt im Modell einen Bart, in den Texten ist sie eine Frau. Das verwirrt vermutlich.
- `camp-gesamt.png` wirkt wie eine gestellte Aufstellung. Dein eigenes Camp kann anders aussehen.

## Das Paket

**1. Zunftschilder**
- *Sehen und tun:* Über jedem Ort hängt ein großes Bildschild: Kiste, Amboss, Helm, Münze, Nadel, Tor. Aus der Nähe kommt der Name dazu. Ein kleines Zeichen meldet: Quest fertig, Ware fertig, Ausbau möglich.
- *Gegen:* fehlende Orientierung. *Nutzt:* `HubInteractable`, `PlacedObjectView`, Symbole aus `HubScreen.InteractIconName`, `QuestBook.ReadyCount`, `CraftJobs`, `BuildingUpgrades`. *Aufwand:* klein. *Risiko:* zu viele Zeichen. Höchstens eines je Schild, alle Bilder in einer Textur.

**2. Maras Bauplatz**
- *Sehen und tun:* Beim Bauen liegt die Vorschau schon am passenden Platz, und Mara sagt warum: „Zur Schmiede, da ist es ohnehin laut.“ Drei Nachbarschaften: **Markt** am Feuer (Händler, Schneider), **Werkhof** (Schmieden, Storage), **Aufbruch** am Tor (Locker). Du darfst weiter alles frei verschieben. Stehen Nachbarn zusammen, wird der Boden dazwischen zum gemeinsamen Hof.
- *Gegen:* Zufall. *Nutzt:* `BasePlacementController.BeginPlacing`, `TryFindFreeSpot`, die Standardplätze in `BuildingDefinition` (Werte neu setzen), `CampPathShape`. *Aufwand:* klein für den Vorschlag, mittel mit Höfen. *Risiko:* bestehende Camps ändern sich nicht von selbst. Später ein Knopf „Mara räumt auf“, mit Zurück.

**3. Trophäenwand am Feuer**
- *Sehen und tun:* Mara sagt in der Story schon: „Die Krone gehört an die Wand der Trophäen, hier am Feuer.“ Diese Wand gibt es noch nicht. Sechs Haken: Krone, Siegel, Schlüssel, Dynamo-Kern, Platte, Sichel. Leere Haken zeigen einen Kreideumriss und den Namen der Karte. Für das Rail Depot hängt ein verhülltes Brett daneben. Antippen zeigt Boss und Karte.
- *Gegen:* fehlende Reaktion, wenig Gründe zum Laufen. *Nutzt:* `GameState.TrophiesDropped`, `BossTrophies`, die Wand als verschiebbare Gratis-Deko. *Aufwand:* mittel. Krone, Siegel und Schlüssel nutzen noch das Modell des Goldrings, sie brauchen eigene. *Risiko:* Eine Trophäe zählt heute schon beim Fund, auch wenn du danach stirbst. Für die Wand sollte erst die Heimkehr zählen.

**4. Heimkehr durchs Tor**
- *Sehen und tun:* Nach einer Extraktion kommst du am Tor an. Ein Siedler trägt eine Kiste zum Storage. Eine Person sagt einen Satz zum Raid: Boss, Rekord oder Nacht. Bei einer neuen Trophäe zeigt der Weg zur Wand. Nach einem Tod wachst du am Zelt auf, und die Quartermaster, die frühere Krankenschwester, redet mit dir (ist sie noch nicht da: Mara).
- *Gegen:* fehlende Reaktion. *Nutzt:* `RaidResult` (muss den Szenenwechsel überstehen, Vorbild `HubScreen.OpenOnArrival`), `HubLayout.SpawnPoint`, `CampLife`, `GuideMarkers`. *Aufwand:* mittel. *Risiko:* nervt bei vielen Raids. Du kannst deshalb sofort loslaufen.

## Danach

**5. Aushang, Kartentisch, Zielscheibe benutzen.** Der Aushang öffnet die Aufträge, der Kartentisch die Weltkarte, an der Scheibe testest du Waffen. *Gegen:* wenig Gründe zum Laufen. *Nutzt:* `CampDressing`, `HubInteractable`, `GiftWindow`, `RaidWindow`. *Aufwand:* klein, die Scheibe mittel. *Risiko:* Die Teile verschwinden, wenn man sie zubaut.

**6. Siedler mit Namen und Platz.** Sechs feste Leute: Gärtnerin, Holzhacker, Wäscherin, Mechaniker, Torwache, Kartenzeichner. Sie laufen auf den Trampelpfaden zu ihrem Platz und sagen beim Antippen einen Satz zu deinem Stand. *Gegen:* zielloses Leben. *Nutzt:* `CampLife`, `CampPaths`, `HubNpc`. *Aufwand:* mittel, mit Arbeitsbewegungen groß. *Risiko:* Rechenzeit, deshalb bei sechs bleiben.

**7. Abend nach dem Raid.** Nach einem Tag-Raid ist im Camp Abend: Laternen an, Siedler am Feuer. Nach einem Nacht-Raid ist Morgen. *Gegen:* immer gleiches Bild. *Nutzt:* `RaidTimeChoice`, Werte aus `SkyKeyframes`, das Feuer in `CampLife`. *Aufwand:* mittel. *Risiko:* Lesbarkeit und Licht am Handy. Laternen nur leuchten lassen, keine acht echten Lichter.

**8. Story-Folgen und der Truck.** Die Story verspricht Lazarett, Wachturm oder Banner je nach Ende, dazu den reparierten Truck hinter den Zelten. Beides ist im Camp nicht zu sehen. Der Truck steht dort erst unter einer Plane und wird dann fertig. *Gegen:* fehlende Folgen. *Nutzt:* `QuestBook.HasFlag` (`FLAG_END_…`), `Q-MAIN-6-05`, `CampDressing`. *Aufwand:* groß, vor allem Modelle. *Risiko:* sehen nur Spieler ab etwa Level 15 bis 25.

## Technik

Mit dem Handy-Asset lagen die letzten Messungen bei 203 Draw Calls am Feuer und 322 in der Übersicht. Sie stammen von vor dem neuen Camp. Also vor Schritt 1 neu messen. Neue feste Teile über `CampMerge` zusammenfassen.

## Fragen an dich

1. Was genau wirkt zufällig: deine eigenen Gebäude, die feste Deko oder beides?
2. Darf Mara einen Platz vorschlagen, und darf sie auf Knopfdruck ein fertiges Camp umräumen?
3. Bleiben Inventory, Gear und Look überall erreichbar? Mein Vorschlag: ja. Laufen soll sich lohnen, nicht Pflicht sein.
4. Bleibt die echte Trophäe im Lager und verkäuflich? Mein Vorschlag: ja, an der Wand hängt ein Abbild.
5. Soll ein Tod im Camp spürbar sein, oder willst du nur schnell wieder los?
6. Soll Mara wie eine Frau aussehen, also ohne Bart?
