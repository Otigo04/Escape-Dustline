# Signal Mountain: Entwurf

Stand 25.12.2026, **Vorschlag, noch nicht von Orhan freigegeben**. Map-ID `signal`, Szene `Raid_Signal`, Level 25, nach `Q-MAIN-5-02`, Schwierigkeit VERY HARD, Boss The Announcer. Vorbild für Dateien, Pakete und Tests: Hollow Mine (`2026-12-25-hollow-mine-design.md`).

## 1. Die Idee

**Eine Funkstation über den Wolken. Die Stimme sieht dich, und du nimmst ihr Stück für Stück das Wort.**

1. **Drei Sender** (West, Ost, Nord) kann man in beliebiger Reihenfolge abschalten: Hebel halten, 8 s, laut. Jeder Sender gibt der Stimme etwas, das danach fehlt:
   - **Scheinwerfer** (West): zwei Lichtkegel wandern über den Hang. Wer drinsteht, wird gemeldet.
   - **Durchsagen** (Ost): die Stimme sagt den Trupps, wo zuletzt geschossen wurde. Sie gehen nachsehen.
   - **Störsender** (Nord): die Minimap rauscht.
2. **Der Mast** in der Mitte ist von überall zu sehen. Seine Lichter gehen mit jedem Sender aus.
3. **Sind alle drei aus, öffnet sich das Studio** unter dem Mast: dort wartet der Boss.
4. **Wolkenmeer** ringsum, Wind in Böen (nur Bild und Ton). Kein Schnee, der gehört Blackpine.
5. Niemand kommt nach. Alle Gegner sind von Anfang an da, geräumt bleibt geräumt.

**Farben:** Fels kühl blaugrau, Gras blass, Beton hell, Sendemast rot-weiß, Schüsseln cremeweiß, Warnlichter rot, Abendsonne warm von der Seite.

## 2. Grundriss

144 x 144 m, eine Ebene mit Terrassen und Rampen. Start im Süden an der Passstraße.

| Ort | Was |
| --- | --- |
| Pass Road (S) | Serpentine, Schranke, liegengebliebener Übertragungswagen |
| Cable Station (SW) | Bergstation der Seilbahn, Ausgang |
| West Dish | große Schüssel auf Schienen, Sender 1 |
| Staff Houses (W) | Wohnhäuser der Techniker, Küche, Bibliothek |
| Relay Hall (O) | Generatoren und Röhrenschränke, Sender 2 |
| Weather Post (N) | Wetterstation, Ballonhalle, Sender 3 |
| Tape Archive (NO) | Tonbandarchiv, Schlüsselraum |
| The Mast und Studio (Mitte) | Arena |

**Ausgänge:** Cable Car (`CallIn`, laut), Pass Road (`Always`, weit weg vom Boss), Goat Path (`OpensAfter` 240 s).

## 3. Der Boss: The Announcer

Kein Riese. Ein schmaler Mensch im Anzug mit Kopfhörern, hinter Panzerglas am Pult. Er ruft nie, er liest vor. Sein Ton passt zur Stimme aus Akt VI („Noted.“).

- **Phase 1, „On Air“ (100 bis 50 %):** Er sagt jeden Angriff an, bevor er kommt: „Left side.“ (Schallwelle über die linke Hälfte), „Stand still.“ (Laser nur auf Bewegung), „Take cover.“ (Druckwelle, Deckung nötig). Die Ansage steht auch als Text da, ohne Ton spielbar. Zwischen den Ansagen ist sein Glas offen: angreifen.
- **50 %, „Dead Air“:** Alle Lichter aus, drei Lautsprecher reden mit seiner Stimme. Nur einer ist er. Der echte rauscht nicht und sein rotes Licht blinkt im Takt. Falschen zerschießen kostet Zeit und gibt eine Druckwelle.
- **Phase 2, „Correction“:** Dieselben Ansagen schneller, und eine von vieren wird berichtigt: „Left side. Correction: right.“ Nach der Berichtigung bleibt genug Zeit zum Laufen.
- Trophäe: sein Mikrofon, für die Trophäenwand.

## 4. Die Geschichte

Er heißt Emil Sander und war Sprecher bei Radio Haldenmark. Er las das Wetter, die Zugzeiten, die Glückwünsche zum Geburtstag. Am letzten Tag bekam er einen Zettel: „Weiterlesen, bis neue Meldungen kommen.“ Es kamen keine. Also schrieb er sie selbst. Die drei Tage an der Grenze, der neue Foreman, der Befehl an die Raider: alles vorgelesen, nichts davon hatte jemand befohlen. **Es gibt niemanden über ihm.**

Damit bekommt die Stimme aus Akt VI einen Namen. Bisher steht im Masterplan, dass sie namenlos bleibt; das würde sich ändern.

**Finale:** Mara spricht über den letzten Sender zu allen Karten. Danach laufen im Camp ihre Durchsagen im Radio.

## 5. Umfang

Fünf Quests (Akt „Signal“), vier Ereignisse (Gewitter, Versorgungsballon, Seilbahnkabine mit Beute, Sendepause), ein Schlüsselraum, ein bis zwei besondere Funde, Musik, Kartenbild, Eintrag in Weltkarte und Wirtschafts-Simulation. Reihenfolge: Baukasten und Karte, Sender, Boss, Inhalt, Politur.

## 6. Was Orhan entscheidet

1. Boss: so, oder eigene Beschreibung wie bei The Mori und Paulingo?
2. Darf die Stimme einen Namen und eine Auflösung bekommen?
