# Industrial Zone: Design

Stand: 21.12.2026. Auftrag von Orhan: riesig, dicht, große begehbare Hallen, möglichst mit 2. und 3. Stockwerk, 3 Bosse, 10 Gegner, neue Waffen, Gefahren und Events, sauber wie die anderen Maps, aber düster.

- Koordinaten: `2026-12-21-layout-industrial-entwurf.md` (im Folgenden „Layout“)
- Arbeitspakete: `../plans/2026-12-21-industrial-map.md`
- Ersetzt `2026-12-20-industrial-zone-design.md` und `../plans/2026-12-20-industrial-greybox.md`, wo sie abweichen. Beide bleiben als Verlauf stehen.

Codeverhalten in diesem Dokument ist aus den Quelldateien gelesen. Nichts davon wurde für dieses Design in Unity ausprobiert. Wo eine Annahme erst in Unity bestätigt werden kann, steht es dabei.

## 1. Entscheidungen auf einen Blick

| Frage | Entscheidung | Grund |
|---|---|---|
| Größe | 220 × 220 m | War schon freigegeben und ist fast doppelt so viel Fläche wie die Suburbs (160 × 160). Größer hieße mehr leerer Weg und größere Dateien. „Riesig“ entsteht durch Dichte: 30,7 % Gebäudefläche statt 19,7 %, dazu 4.394 m² Obergeschoss. |
| Stockwerke | Ja. 9 von 25 Gebäuden haben ein begehbares Obergeschoss, drei davon zwei; dazu eine Rohrbrücke im Freien | Siehe Abschnitt 4. Große Hallen bekommen Galerien statt voller Decken, damit man die Halle weiter als Halle erlebt. |
| Kampf zwischen Stockwerken | **Gibt es nicht.** Sicht, Schüsse, Explosionen, Beute und Zonen wirken nur auf der eigenen Ebene (Höhenunterschied unter 2,2 m) | Schüsse fliegen im Spiel waagerecht, und ein Gegner über dem Spieler ist mit dieser Kamera nicht lesbar. Eine klare Regel ist fair und klein im Code. |
| Alte Maps | Neue Prüfungen sind aus, solange die Map keine Ebenen anmeldet | Verhalten von Valeria, Suburbs und Tutorial bleibt gleich. Das sichert ein Test. |
| Nebel | Kein echter Nebel | Bei einer orthografischen Kamera liegt fast alles in gleicher Tiefe, Nebel würde nur alles gleichmäßig grau färben. Ersatz: Dunst- und Rußpartikel, Dampf, dunkler Rand. |
| Neue Munition | Keine | Neue Waffen nutzen Pistol, Rifle und Energy. Die geplanten Sorten (Nägel, Treibstoff) brauchen Händler, Kisten und Speicherstände und bringen hier wenig. |
| Schlüsselsystem | Keines | Ist nicht gebaut. Der Tresor öffnet sich durch den Sieg über den Foreman oder den Stromausfall. |
| Levelsperre | Keine | Das GDD kennt keine. Die Karte warnt mit „Hard“. |

## 2. Thema, Stimmung, Geschichte

Tungelheims Werk hat als Letztes aufgehört. Als die Städte leer wurden, lief hier noch die Schicht: Die Leitung versprach einen Rettungszug, der nie kam. Um 06:12 Uhr blieb die Stempeluhr stehen. Der Vorarbeiter schloss die Tore von innen und machte aus der Belegschaft eine Bande. Heute gießt **The Foreman** aus Kirchenglocken und Autos Waffen und Panzerung für alle Raider der Gegend. Der Scrap Warlord liefert Schrott, der Block Captain Leute. **The Dynamo** hält ihm im Kraftwerk den Strom am Laufen, **The Compactor** bewacht den Schrottplatz.

Der Spieler liest das an Orten, nicht in Texten: 26 kleine Szenen (Layout, Abschnitt 15) erzählen die Reihenfolge Haltestelle, Stempeluhr, Streik, Rettungszug, Schmelze.

### 2.1 Farben
Grundsatz: kaltes, entsättigtes Stahlgrau, dagegen wenige heiße Lichter. Orange heißt immer Hitze oder Gefahr, Cyan immer Strom, Giftgrün immer Gas. Diese drei Farben kommen sonst nirgends vor.

| Rolle | Farben |
|---|---|
| Boden | Beton `#4B4C4C`, dunkler Beton `#3A3B3D`, Asphalt `#333438`, Gleisschotter `#4A423C`, Schlacke `#2C2A2C`, Erde `#4A3D31` |
| Wände | Ziegel `#5E3B32`, rußiger Ziegel `#432D2A`, Wellblech `#5A6468`, Rostblech `#6E4630`, Putz `#77746A` |
| Stahl | Stahl `#6B7378`, dunkler Stahl `#3F464B`, Rost `#8A4B2A`, heller Rost `#B0673A` |
| Akzent | Warngelb `#C99A2E`, Signalrot `#A8362B`, verblasstes Werksblau `#3E5F78`, Kreideweiß `#C9C5B8` |
| Leuchtend | Glut `#FF7A1F`, Glutkern `#FFD08A`, Strom `#5FE3FF`, Gas `#A8E04A`, Natriumlampe `#FFB45C` |
| Grün | nur tot: `#5C5F3C`, `#6E6845` |

Eigene Palette (32 × 32) für die Map. Leuchtende Teile laufen über ein zweites Material, insgesamt höchstens drei: Palette, Leuchten, Glasscheiben.

### 2.2 Licht
`DayNightCycle` schreibt Sonne und Umgebungslicht bei jedem Schritt neu. Deshalb bekommt es genau eine Stelle, an der eine Map den Himmel ändern darf (`MapSky.Modifier`, sonst null). Für Industrial:

| Wert | Änderung gegenüber dem normalen Himmel |
|---|---|
| Sonnenfarbe | 45 % Richtung `#9FB0BC` |
| Sonnenstärke | × 0,62 |
| Umgebung Himmel / Horizont / Boden | je 50 % Richtung `#56626C` / `#4C4A48` / `#33302E`, danach × 0,85 |
| Schattenstärke | × 0,8 |
| Dunkelheit | mindestens 0,35 (Lampen und Glut leuchten auch am Tag) |

Untergrenze: Figuren müssen lesbar bleiben. Abnahme per Bild: Helligkeitsunterschied Figur zu Boden mindestens 25 von 255 in allen acht Zonen. Wird das nicht erreicht, steigt die Sonnenstärke in Schritten von 0,05.

Die Sicht der Gegner hängt an `Darkness`. Der neue Mindestwert darf sie nicht verschlechtern: Das Licht liest den geänderten Wert, die Sichtweite weiterhin den unveränderten.

### 2.3 Wetter und Partikel
- Tag: leichter Rußfall (`AmbientParticles`, höchstens 60 Partikel um die Kamera, Farbe `#6B6764`, Treiben nach Südwest).
- In 40 % der Raids Nieselregen (höchstens 110 kurze Striche), nur über freien Flächen, dazu glänzende Pfützen. Keine Spielwirkung.
- Fest: Dampf an Rohren (8 Quellen), Funken an Trafos (3), Glutflug über der Schmelze (2), Fackel der Raffinerie (1). Eine Quelle läuft nur, wenn sie näher als 30 m an der Kamera ist.
- Bewegung ohne Kollision: Ventilatoren, Hängelampen, Ketten, Krähen auf den Containern.

## 3. Karte
Acht Zonen, Plan und Koordinaten im Layout. Beutestufe und Schwierigkeit steigen nach Norden und Osten.

| Zone | Was man dort erlebt | Schwierigkeit | Beutestufe |
|---|---|---|---|
| Gate | Start, Verwaltung mit drei Etagen, Kantine, Feuerwehr | 0,25 | 1 |
| Warehouses | Regalgänge, Galerie, Laderampe | 0,45 | 2 |
| RailYard | Containergassen, Waggons, Stellwerk, Güterzug | 0,5 | 2 |
| Factory | Montagehalle, Maschinenhalle, Labor, Walzwerk | 0,6 | 2 |
| Refinery | Tanks, Rohrbrücke, Dampf und Gas | 0,6 | 2 |
| Scrapyard | Gassen aus Autowänden, Compactor | 0,7 | 2 |
| PowerPlant | Turbinenhalle, Leitwarte, Dynamo | 0,8 | 3 |
| Foundry | Schmelze, Meisterturm, Tresor, Foreman | 0,95 | 3 |

Auf Ebene 1 und 2 zählt eine Stufe mehr (höchstens 3): Der Weg nach oben lohnt sich, dafür gibt es dort meist nur ein bis zwei Treppen.

**Raid-Uhr:** 22 Minuten, Welle alle 90 s, Wellengröße 3, Nachspielzeit alle 30 s mit 4, höchstens 12 Verstärkungen zugleich, Startschwierigkeit 0,6. Die ältere Angabe von 7 bis 8 Minuten passt nicht zu den inzwischen gebauten Maps (12 und 20 Minuten).

**Beuteziel:** 700 bis 1.500 Münzen Verkaufswert je geglücktem Raid. 94 Kisten sind bewusst mehr, als man in einem Raid schafft.

**Ausgänge:** Main Gate (öffnet nach 300 s), Rail Tunnel (immer offen, weit weg), Cooling Tunnel (Signal, laut), Furnace Vent (versteckt hinter der Schmelze, immer offen).

**Quests:** Die zehn vorhandenen Industrial-Quests öffnen sich von selbst, sobald die Map eine Szene hat. Sie bekommen echte Orte (Layout, Abschnitt 16). Neu sind drei Bossquests:

| Id | Text im Spiel | Ziel | Belohnung |
|---|---|---|---|
| Q-IND-01 | Pull the Plug | `the_dynamo` besiegen und entkommen | 900 Münzen, XP-Stufe Boss |
| Q-IND-02 | Scrap Value | `the_compactor` besiegen und entkommen | 1.000 Münzen, XP-Stufe Boss |
| Q-IND-03 | Shift Change | alle drei Industrial-Bosse, über mehrere Raids | 2.500 Münzen, 4 × `electronics`, XP-Stufe Boss |

Händler und Voraussetzung: Q-IND-01 und -02 brauchen Q-MAIN-4-01, Q-IND-03 braucht beide.

## 4. Stockwerke

### 4.1 Was heute schon trägt
- Spieler und Gegner laufen per `CharacterController` mit 45° Steigung und Schwerkraft. Rampen mit 29,7° gehen ohne Änderung.
- Die Kamera folgt der Höhe des Spielers. Das Zielen per Maus rechnet auf Spielerhöhe.
- Kugeln fliegen waagerecht auf der Höhe der Mündung und treffen Wände und Böden. Sie bleiben von selbst auf ihrer Ebene.
- `NavMeshSurface` backt übereinanderliegende Flächen. Agentenhöhe 2 m, Radius 0,5 m, Steigung 45°, bei 3,7 m lichter Höhe passt das.

### 4.2 Was bricht
Sehr viele Regeln rechnen flach, also ohne y: Beute aufheben, Kisten anbieten, Explosionen, Ausgänge, Geräusche, Sicht der Gegner, Trupp-Befehle, Questorte. Ohne Änderung sprengt eine Granate im Erdgeschoss jemanden im zweiten Stock, und eine Leiche im Erdgeschoss lässt ihre Beute auf die Galerie fallen (`LootPickup.Spawn` sucht den Boden ab 3 m über der Figur).

### 4.3 Die Lösung: `Storeys`
Eine kleine statische Klasse mit einer Regel. Sie ist aus, bis eine Map sie anmeldet.

```csharp
namespace Dustline.World
{
    public static class Storeys
    {
        public const float Height = 4f;       // Geschosshöhe
        public const float SameWithin = 2.2f; // Höhenunterschied, bis zu dem zwei Punkte "auf einer Ebene" sind
        public static bool Active { get; }
        public static bool Same(float ya, float yb); // !Active || |ya - yb| < SameWithin
        public static bool Same(Vector3 a, Vector3 b);
        public static int FloorOf(float feetY);      // 0, 1, 2
        public static float FeetOf(Vector3 centre, float scale = 1f); // Mitte - 1,1 * scale, nur wenn Active, sonst 0
        public static float GroundAt(Vector3 point, float fallback);  // Boden der eigenen Ebene
        public static Vector3 Tilt(Vector3 flatDirection, Vector3 origin, Vector3 target);
    }
}
```

2,2 m ist so gewählt, dass jemand auf halber Treppe (2 m) von unten und oben gesehen und getroffen werden kann, volle Ebenen (4 m) aber getrennt sind. `Tilt` neigt einen Schuss nur, wenn Schütze und Ziel auf derselben Ebene, aber unterschiedlich hoch stehen, also auf Treppen. Auf alten Maps gibt es die Richtung unverändert zurück.

### 4.4 Änderungen Datei für Datei
Jede Zeile ist eine zusätzliche Bedingung oder ein ersetzter fester Wert. Mit `Storeys.Active == false` ist das Ergebnis dasselbe wie heute.

| Datei | Änderung |
|---|---|
| `World/Storeys.cs` (neu) | Regel wie oben; `ResetStatics`, wird beim Szenenwechsel zurückgesetzt |
| `World/FloorTracker.cs` (neu) | sitzt in der Industrial-Szene, meldet Ebenen an und ab, bestimmt die Ebene des Spielers mit Trägheit (hoch ab +2,4 m, runter ab +1,6 m), Event `FloorChanged` |
| `World/StoreyBuilding.cs` (neu) | blendet Ebenen und Dach aus, siehe 4.5 |
| `Enemies/RangedEnemy.cs` | `FindTarget`, `NearestRival`: Ziele auf anderer Ebene überspringen. Entdecken und Schießen: zusätzlich `Same`. `KeepRoom`, `MatesFighting`: nur eigene Ebene. `Fire`: Richtung durch `Tilt`. Dazu ein Haken für Fähigkeiten (Abschnitt 6) |
| `Enemies/EnemyMind.cs` | `SeesPlayer` verlangt `Same`; `Arrived` verlangt `Same` mit dem Ziel; zuletzt gesehene Position behält ihr y |
| `Enemies/EnemyNavigator.cs` | Ecken der Route zählen nur als erreicht, wenn sie auch in der Höhe unter 1,2 m liegen (nur wenn aktiv). `SamplePosition` ab Fußhöhe mit Prüfung auf eigene Ebene |
| `Enemies/SquadBrain.cs` | Flankenpunkt und `SpreadAround` nur auf der Ebene des Spielers, sonst kein Flankieren; Alarm an Mitglieder bleibt ebenenübergreifend |
| `Combat/NoiseBus.cs` | Geräusch auf anderer Ebene: Reichweite × 0,5. Gegner kommen dann über die Treppe |
| `Combat/Blast.cs`, `Combat/Destructible.cs` (`BlastAll`) | Opfer nur auf gleicher Ebene |
| `Combat/Grenade.cs` | fester Ring 0,07 und fester Explosionsort 0,3 werden zu `Bodenhöhe + Wert`; auf alten Maps ist die Bodenhöhe 0 |
| `Combat/ExplosiveProp.cs`, `Enemies/ExplosiveVest.cs`, `Audio/Sfx.cs` | feste Höhen 0,35 / 0,3 / 0,05 ebenso |
| `Player/PlayerWeapon.cs` | Zielhilfe und Granatenziel nur eigene Ebene; Schuss mit Zielhilfe durch `Tilt` |
| `Loot/LootContainer.cs`, `UI/Hub/ContainerInteraction.cs` | Kiste nur anbieten, wenn `Same` |
| `Loot/LootPickup.cs`, `UI/Hub/GroundLoot.cs` | Aufheben nur eigene Ebene; Bodensuche startet bei aktiven Ebenen 1,0 m statt 3 m über der Figur |
| `Raid/ExtractionZone.cs` | Ausgang verlangt `Same` |
| `Raid/DestructibleScatter.cs` | nur Dreiecke des NavMesh unter y 1, wenn aktiv |
| `Fx/GuideMarkers.cs`, `Quests/QuestRaidDirector.cs`, `Quests/QuestData.cs` | `QuestPlace.floor` (Standard −1 = egal); Ring auf Höhe `floor × 4`; Besuch zählt nur auf dieser Ebene |
| `Audio/SurfaceMap.cs` | auf Ebene 1 und 2 zählt der Boden unter der Figur vor dem Grundriss: Galerie klingt nach Metall |
| `UI/Minimap/MinimapView.cs` | Schild „F1“/„F2“; Gegner- und Kistenmarken anderer Ebenen mit 35 % Deckkraft |

Nicht geändert werden Projektil, Kamera, Gesundheitsbalken, Ausweichen und die Verstärkung (sie kommt immer auf Ebene 0). Ausweichen läuft ohne Schwerkraft, man schwebt deshalb kurz an Kanten. Das fangen die Geländer ab; an Treppen fällt man danach höchstens 1,5 m, ohne Schaden.

### 4.5 Was man sieht
Jedes Gebäude ist ein `StoreyBuilding` mit Teilen je Ebene: `L0`, `L1`, `L2`, `Roof`. Regeln:

1. **Spieler drin auf Ebene n:** Dach und alles über n verschwindet, auch Gegner und Kisten dort. Die Außenwand der Ebene n auf der Süd- und Westseite wird bis auf 0,8 m Sockel ausgeblendet. Ebenen darunter bleiben sichtbar; durch den Luftraum schaut man von der Galerie in die Halle.
2. **Spieler draußen, Gebäude verdeckt ihn:** Dach und Ebenen über ihm verschwinden in dem betroffenen 8-m-Feld, die Wand davor wird durchscheinend (vorhandener `Camera/OcclusionFader`).
3. **Spieler draußen, nichts verdeckt:** Gebäude ganz sichtbar, Gegner innen unsichtbar.
4. **Rohrbrücke im Freien:** gilt als Gebäude ohne Wände. Wer darunter steht, sieht nur ihre Stützen.

Gegner, die auf einer tieferen Ebene sichtbar sind, werden um 45 % abgedunkelt und haben keinen Balken: „zu sehen, aber nicht zu treffen“.

Technisch hält `StoreyBuilding` die Renderer-Listen und nutzt `OcclusionFader.Hold/Release`. Die Regel steht als reine Funktion in `StoreyMath` und ist ohne Szene testbar. Felder sind höchstens 8 × 8 m groß, weil der Fader Teile über 14 m nie ausblendet.

### 4.6 Kamera
Die Kamera steht heute 10,4 m über dem Spieler. An der unteren Bildkante liegt ihre Ebene nur rund 7 m über dem Boden; Gebäude mit 8 bis 12 m würden dort aufgeschnitten. In der Industrial-Szene steht sie deshalb **10 m weiter hinten auf derselben Blickachse**. Bei orthografischer Kamera ändert sich das Bild nicht. Weil die Schattenweite (24 m) ab Kamera zählt, setzt `IndustrialLook` sie beim Laden auf 34 m und beim Verlassen zurück. Das kostet Schattenschärfe (gleiche Textur über mehr Tiefe). **Muss in Unity angesehen werden.** Rückfall: Kamera bleibt, dreistöckige Gebäude bekommen vor der Südwand 6 m Abstand ohne Laufweg.

### 4.7 Warum nicht mehr
Volle Decken in den großen Hallen würden den Eindruck der Halle zerstören und die Fläche verdoppeln, die Gegner und Beute braucht. Schießen zwischen Ebenen bräuchte geneigte Schüsse, eine Anzeige für Ziele darüber und eine neue Zielhilfe auf dem Handy. Beides ist später möglich, `Storeys` steht dem nicht im Weg.

### 4.8 Boden ohne Einsinken
Orhans Fehler (Truhen und Figuren stecken im Hallenboden) entsteht, wenn die sichtbare Platte höher liegt als der Boden, auf dem alles steht. Für diese Map gilt: **Sichtbare Oberkante, Kollider und Standhöhe sind dieselbe Zahl: 0, 4 und 8.** Es gibt keine Platte mit 10 cm über Null. Ein Szenentest prüft für jede Kiste, jeden Gegner und jedes feste Teil, dass die Unterkante höchstens 1 cm unter ihrer Ebene liegt und höchstens 3 cm darüber.

## 5. Bosse

Alle drei bauen auf `RangedEnemy` auf (Balken, Bosskiste, Minimap funktionieren damit) und bekommen je eine Komponente mit Phasen. Namen im Spiel sind englisch. Jeder Angriff kündigt sich mindestens 0,7 s vorher am Boden an.

### 5.1 The Foreman (`Enemy_Foreman`, Quest `the_foreman`)
Schweißmaske, Lederschürze, Nieten auf den Schultern, Größe 1,45. **1.000 LP**, 2,6 m/s, Sicht 18 m, Abstand 5 bis 10 m.

| Angriff | Werte | Ankündigung | Gegenmittel |
|---|---|---|---|
| Nietkanone | 3 × 18 Schaden, Abstand 0,28 s, alle 2,2 s, 16 m | rote Ziellinie 0,7 s | quer laufen, Pfeiler |
| Hammerschlag | 40 Schaden, Kreis 3,5 m, wenn der Spieler näher als 3 m ist, alle 6 s | Ring füllt sich 0,9 s | ausweichen oder weggehen |
| Abstich (ab 60 % LP, alle 25 s) | Schlackerinne wird 8 s heiß, 14 Schaden/s | Glocke, Rinne glüht 2 s vor | Seite wechseln, sie teilt die Arena |
| Schichtwechsel (30 % LP, einmal) | ruft 2 `Enemy_Riveter` und 1 `Enemy_Loader` durch Tor West | Sirene, Licht am Tor | vorher Platz schaffen |

Unter 30 % feuert er 25 % schneller, und seine Maske fällt: Treffer von vorn machen dann 20 % mehr. Beute: Bosskiste, Trophäe `foreman_key`, `rivet_cannon` (5 %), `welding_mask` (5 %).

### 5.2 The Dynamo (`Enemy_Dynamo`, Quest `the_dynamo`)
Elektrikerin mit Spulen auf dem Rücken, Kabel und Isolatorhelm, Größe 1,3, cyanfarbenes Leuchten. **780 LP**, 3,0 m/s, Abstand 7 bis 11 m.

| Angriff | Werte | Ankündigung | Gegenmittel |
|---|---|---|---|
| Bogenschuss | 5 Kugeln × 7 im Fächer von 40°, alle 1,8 s, 12 m | Spule lädt 0,6 s | zwischen die Kugeln, Deckung |
| Netzschild | nimmt nur 30 % Schaden, solange mindestens ein Sicherungskasten lebt | Kabel vom Kasten zu ihr leuchtet | 3 Kästen mit je 60 LP zerstören |
| Entladung | 45 Schaden, Kreis 6 m, alle 12 s | Ring wächst 1,4 s, Brummen | hinauslaufen, Ausweichen |
| Kurzschluss (50 % LP, einmal) | Kästen kommen mit halben LP zurück, Licht der Halle flackert | Stimme, Funkenregen | Kästen sind bekannt, schnell nochmal |

Beute: Bosskiste, Trophäe `dynamo_core`, `storm_coil` (5 %).

### 5.3 The Compactor (`Enemy_Compactor`, Quest `the_compactor`)
Koloss mit Autotür als Schild, Reifenpanzer, Größe 1,5. **1.150 LP**, 1,9 m/s, Schrotkanone 9 × 5 auf 8 m.

| Angriff | Werte | Ankündigung | Gegenmittel |
|---|---|---|---|
| Schild | vorn (±55°) nur 25 % Schaden, hinten 130 % | Tür deutlich sichtbar | umlaufen, Granaten |
| Sturmlauf | 9 m/s, bis 14 m, 45 Schaden und Rückstoß, alle 9 s | gerade Bahn 0,9 s | seitlich ausweichen. Trifft er eine Autowand: **2,5 s betäubt, doppelter Schaden** |
| Magnet | zieht den Spieler 2 s mit 2,2 m/s heran, 9 m Reichweite, alle 14 s | Ringe laufen auf ihn zu 0,8 s | wegrennen (4 m/s reicht), Ausweichen |
| Autowurf (unter 50 %, alle 10 s) | Kran wirft einen Schrottwürfel, 35 Schaden, Kreis 2,5 m; Würfel bleibt 12 s als Deckung liegen | Schatten am Boden 1,3 s | Deckung nutzen |

Beute: Bosskiste, Trophäe `compactor_plate`, `scrap_launcher` (5 %).

**Gemeinsame Regeln:** Trophäen folgen `BossTrophies` (beim ersten Sieg sicher, danach mit der vorhandenen Chance). Verlässt der Spieler die Arena um mehr als 25 m, geht der Boss zurück und heilt 4 % je Sekunde. Bosse nehmen keine Treppe. Die Karte zeigt die drei Wohnorte über `MapBosses`. Alle drei gehören zu den Raidern.

## 6. Zehn neue Gegner

Jeder Gegner verlangt eine andere Antwort. Alle außer der Drohne nutzen das vorhandene Figurenmodell mit eigener Kleidung und `EnemyAccents` (Teile an Knochen), keine neuen Animationen. Neue Regel im Code: `RangedEnemy` fragt vor dem Schießen eine optionale Komponente `IEnemyAbility`. Ohne sie bleibt alles wie heute.

| Prefab, Name | LP | m/s | Waffe | Besonderheit | Erkennen | Gegenmittel |
|---|---|---|---|---|---|---|
| `Enemy_Riveter` Riveter | 80 | 3,3 | Nagelgewehr 3 × 6, 13 m, alle 1,1 s | Grundtyp der Map, hält Abstand | gelber Helm | Deckung zwischen den Salven |
| `Enemy_Welder` Welder | 130 | 3,0 | Flamme 5 m, 16 Schaden/s als Kegel von 35° | Gasflasche hinten: 160 % Schaden von hinten; explodiert beim Tod (3 m, 25) | Maske, Flasche, blaue Zündflamme | Abstand, Flasche treffen, nicht daneben stehen |
| `Enemy_Loader` Loader | 240 | 2,2 | Schrot 7 × 4, 8 m | Stahltür: vorn 25 % Schaden | Tür, breite Schultern | umlaufen, Granate |
| `Enemy_Ripper` Ripper | 70 | 5,0 | Sägeblatt 20, Nahkampf 1,8 m | rennt an, Ausfallschritt 3 m nach 0,45 s Ansage | oranges Sägeblatt | ausweichen, dann 0,9 s Pause nutzen |
| `Enemy_Electrician` Electrician | 75 | 3,2 | Bogenpistole 14, 11 m, alle 1,4 s | stellt eine Spule (25 LP, 8 s): Kreis 2,5 m, 10 Schaden/s | cyanfarbene Rolle | Spule zerschießen |
| `Enemy_Gasser` Gasser | 85 | 3,0 | Pistole 9, 10 m | wirft Gaskanister alle 8 s: Wolke 3 m, 6 s, 9 Schaden/s | Gasmaske, grüne Tanks | rausgehen, Wurfbogen sehen |
| `Enemy_Engineer` Engineer | 70 | 3,1 | Pistole 9, 10 m | baut einmal einen Geschützturm (60 LP, 5 Schaden alle 0,35 s, 11 m, dreht 90°/s) | Rucksack mit Antenne | in den Rücken, Turm hat 1,2 s Aufbau |
| `Enemy_Overseer` Overseer | 120 | 3,0 | Karabiner 11, 14 m | Trupp im Umkreis von 10 m nimmt 25 % weniger Schaden; Pfiff alarmiert | weißer Helm, Megafon, Ring am Boden | zuerst ausschalten |
| `Enemy_Slagger` Slagger | 110 | 2,6 | Schlackewerfer, Bogen, 7 bis 14 m, alle 5 s | 20 Schaden, Pfütze 2 m brennt 4 s mit 10/s | glühender Topf auf dem Rücken | nah ran, er wirft nicht unter 5 m |
| `Enemy_Drone` Spotter Drone | 35 | 4,5 | Nadelfeuer 4 × 3, 9 m | schwebt, läuft nicht über Treppen; meldet den Spieler dem nächsten Trupp im Umkreis von 30 m nach 2,5 s Sicht | roter Lichtkegel, Surren | schnell abschießen |

Mischung und Orte stehen im Layout. Alte Gegner bleiben dabei (Raider, Rifleman, Shotgunner, Stormer, einzelne Scavenger).

**Kein Einfluss auf alte Maps:** Die neuen Typen stehen in einer eigenen Liste `EnemyRoster.Industrial`. `EnemyRoster.Pick(float, Random)` bleibt unverändert; Industrial ruft `Pick(string mapId, float, Random)`. Betrifft Verstärkung und den Zusatzgegner bei Nacht.

**Anzahl:** 19 feste und 5 wechselnde Trupps, im Schnitt 56 Gegner, bei Nacht rund 78. Die Suburbs haben 29 feste und bis zu 6 wechselnde. Deshalb kommt `EnemySleep` dazu: Gegner in Ruhe, die weiter als 45 m weg sind, prüfen nur zweimal je Sekunde, ob sie aufwachen; Figur und Animation sind so lange aus. Aufwachen bei unter 40 m, Schaden, Lärm oder Befehl. Läuft nur in der Industrial-Szene.

## 7. Waffen und Beute

Fünf Waffen, davon drei Bosswaffen (je 5 %). Zwei stehen schon mit Namen und Preis im Wirtschaftskatalog als „geplant“ und wechseln von dort in den Bestand.

| Id, Name | Seltenheit | Werte | Munition | Magazin / Nachladen | Größe | Verkauf / Kauf | Quelle |
|---|---|---|---|---|---|---|---|
| `nail_gun` Nail Gun | Common | 8 Schaden, 0,3 s, 8 m, 3° , Lärm × 0,4 | Pistol | 24 / 1,4 s | 2×1 | 18 / 70 | Kisten Stufe 1, Riveter |
| `dust_torch` Dust Torch | Epic | Flammenstrahl 6 m, 5 Kugeln × 0,9 alle 0,1 s, 14° , Brand 2 s mit 6/s | Energy | 60 / 2,4 s | 4×2 | 680 / nicht käuflich | Stufe 3, Welder |
| `rivet_cannon` Foreman's Rivet Cannon | Unique | 70 Schaden, 0,7 s, 14 m, durchschlägt 2 | Rifle | 6 / 2,2 s | 5×2 | 5.600 / nie | Foreman |
| `storm_coil` Dynamo's Storm Coil | Unique | 26 Schaden, 0,5 s, 12 m, springt auf 2 weitere Ziele im Umkreis von 4,5 m mit je 60 % | Energy | 14 / 2,0 s | 4×2 | 5.300 / nie | Dynamo |
| `scrap_launcher` Compactor's Scrap Launcher | Unique | 55 Schaden, Explosion 2,2 m, 1,1 s, 13 m | Rifle | 4 / 2,8 s | 5×2 | 5.400 / nie | Compactor |

Dazu `welding_mask` (Kopf, 30 % Schutz, immun gegen Feuer; das Blenden gibt es noch nicht) sowie die Trophäen `dynamo_core` (Verkauf 1.400) und `compactor_plate` (1.500).

Rechnung gegen die Rail Gun (52 Schaden alle 0,6 s, Durchschlag 2, also 87 je Sekunde): Nietkanone 100 bei 14 m und sechs Schuss, Spule 52 auf ein Ziel und 114 auf drei, Werfer 50 mit Fläche. Die Bosswaffen sind stark, aber in Reichweite oder Magazin begrenzt.

**Umsetzung:** `WeaponDefinition` bekommt vier Felder mit Standard 0: `burnDamage`, `burnSeconds`, `chainTargets`, `blastRadius`, und `noiseScale` mit Standard 1. Neue Status-Komponente `BurnStatus` (nimmt den stärkeren Brand, stapelt nicht).

**Verworfen:** eigene Nägel, Treibstoff und Schrotpatronen (Abschnitt 1); der Breacher bleibt „geplant“, weil Tesla Scatter und Sawed-Off seinen Platz schon füllen.

## 8. Gefahren

Alle Zonen nutzen zwei Bausteine: `HazardZone` (Form, Ebene, Schaden je Sekunde, Takt, Ankündigung) und `HazardVisual`. Schaden kommt alle 0,25 s. Dauerzonen verletzen Gegner nur mit 25 %, damit Trupps sich nicht selbst auslöschen; ausgelöste Gefahren (Zug, Presse, Abstich) treffen beide Seiten voll. Tote durch ausgelöste Gefahren zählen für den Spieler nur, wenn er sie ausgelöst hat (`IKillCreditRelay`).

| Gefahr | Orte | Werte | Ankündigung | Gegenmittel |
|---|---|---|---|---|
| Schlackerinne | Schmelze | beim Abstich 14/s, 8 s | Glut 2 s, Glocke | nicht überqueren |
| Ofenhitze | Schmelze, 4,5 m um den Ofen | 4/s nach 1,5 s im Kreis | Luftflimmern, Bildrand orange | kurz hindurch |
| Gießlinie | Schmelze Ost | 10/s, 5 s heiß alle 18 s | Tropfen, 1,5 s Glühen | Takt abwarten |
| Förderbänder | Montage, Maschinenhalle | schieben 1,6 m/s, kein Schaden | laufende Pfeile | schneller laufen oder als Hilfe nutzen |
| Trafohof | Kraftwerk | 18/s, 1,2 s an, 2,8 s aus | Knistern 0,7 s, Funken | im Takt; bei Stromausfall aus |
| Dampfventile | 4 Orte | 22 je Stoß, alle 6 s, Stoß 0,8 s, Rückstoß 2 m | Zischen, weißer Faden 1 s | Takt |
| Gas | Kühlhaus, Labor, Raffinerie | 5/s; ab 3 s 8/s | grüner Schleier, Blubbern | durchrennen, Kisten lohnen sich |
| Autopresse | Pressenhaus | 80, einmal je Hub, alle 9 s; startet erst mit dem Hebel daneben | Hupe, Rahmen blinkt 1,5 s | Gegner hineinlocken |
| Güterzug | Gleis 1 | 120 und Wegstoßen | Horn und Schranken 5 s | Gleis verlassen |
| Brennende Lache | Fackel | 10/s | Feuer | umgehen |

Kein Tod ohne Ansage: Aus vollem Leben tötet nur der Zug, und der hupt 5 s. Förderbänder haben eine geprüfte Gegenrichtung: Spieler 4 m/s gegen 1,6 m/s kommt voran. Sie sind in den Tabellen feste Teile von 0,5 m Höhe mit Kollider; begehbar macht sie eine 1 m lange Schräge an beiden Enden. Wegen `stepOffset` 0,3 kommt man seitlich nicht hinauf, das ist gewollt.

Gegner meiden Zonen nicht über das NavMesh (keine neue Fläche in den Projekteinstellungen). Nachgerechnet: Keine Zone liegt in einer Hauptgasse, außer Dampfventil 1 (lässt in der Raffineriegasse 2,2 m frei) und dem Zug, der Gleisweg, Containergasse und die beiden Bahnübergänge kreuzt. Die Presse beginnt am Ende der Gasse ins Pressenhaus.

## 9. Ereignisse

`IndustrialDirector` würfelt je Raid **zwei** Ereignisse aus sechs, Start zwischen Minute 3 und 8 und zwischen Minute 11 und 16, nie beide gleich, nie wenn der Spieler gerade an einem Ausgang steht (dann 20 s später). Der Plan entsteht in einer reinen Klasse aus einem Seed. Ansage als Banner (`RaidEscalation`), dazu Ton und eine Marke auf der Minimap. Der Abstich ist zusätzlich Teil des Foreman-Kampfs.

| Id | Ansage im Spiel | Ablauf | Lohn | Gegenspiel |
|---|---|---|---|---|
| `night_freight` | FREIGHT TRAIN INBOUND | 5 s Horn und Schranken, Zug fährt von Süden bis zum Erzbunker ein, hält 75 s, zwei offene Waggons mit je einer Kiste Stufe 3, 4 Wachen (Riveter, Loader), dann 5 s Horn und Rückfahrt | 2 Kisten Stufe 3 | Gleis meiden, Zeit |
| `shift_siren` | SHIFT CHANGE | Sirene 6 s, zwei Trupps zu je 3 laufen vom Sozialgebäude durch die Hallenstraße zur Schmelze; das Sozialgebäude ist danach leer, sein Spindraum offen | 1 Waffenkiste | ausweichen oder abfangen |
| `blackout` | POWER FAILURE | 60 s: Lampen aus, Dunkelheit 0,85, Gegner sehen 35 % weniger weit, Trafohof und Förderbänder aus, Tresortür offen, Taschenlampe nützlich | Tresor (2 Waffenkisten) | schleichen, Uhr im Blick |
| `toxic_leak` | GAS LEAK: REFINERY | Wolke wächst in 20 s von 4 auf 12 m um (−22, 38), hält 60 s, 7/s; 2 Gasser kommen | 3 Kisten in der Raffinerie werden auf Stufe 3 gehoben | Rohrbrücke liegt über dem Gas |
| `magnet_drop` | CRANE OVERLOAD | Kran schwenkt 8 s, wirft eine Beutekiste auf (−50, 92); Lärm 40 m weit | 1 Kiste Stufe 3 | Compactor ist in der Nähe |
| `tapping` | FURNACE TAPPING | drei Abstiche im Abstand von 15 s, Gegner in der Schmelze ziehen sich auf die Südseite zurück | Weg zum Meisterturm wird frei | zwischen den Abstichen queren |

Mit dem Stromausfall gibt es zwei Wege zum Tresor. Die Tür bleibt offen, wenn der Spieler darin steht, sonst schließt sie nach Ende des Ereignisses. Eingesperrt wird niemand: Von innen öffnet sie immer.

## 10. Leistung und Dateien

| Größe | Ziel | Weg |
|---|---|---|
| Draw Calls | unter 200 auf dem Handy, Ziel 160 ohne Gegner | sichtbar sind nur rund 23 × 14 m, also höchstens etwa 9 Felder von 16 m. Je Feld und Ebene ein Mesh, ein Material. Gemessen: Valeria höchstens 127, Suburbs 130 |
| Dreiecke im Bild | unter 180.000 | Budget im Plan je Teil |
| Dateien | keine über 50 MB (GitHub-Grenze 100 MB) | Meshes je Quadrant und Art getrennt: `Ind_Chunks_SW/SE/NW/NE`, `Ind_Buildings_L0/L1/L2/Roof`, binär gespeichert. Kein Waldrand: Der kostete in den Suburbs 32 MB, hier steht eine Mauer mit 40 einfachen Silhouetten |
| Gegner | höchstens 25 wach | `EnemySleep` |
| Lichter | keine Echtzeitlichter außer Sonne und Taschenlampe | Leuchtmaterial und Lichtflecken als Flächen, wie nachts in den Suburbs |

Diese Ziele sind geschätzt. Gemessen wird nach dem ersten Bau in Paket P9 an zehn Punkten.

## 11. Bewusst nicht dabei
Kämpfe zwischen Ebenen, Leitern, Aufzüge, Schlüssel, neue Animationen, eigene Musik, neue Munition, Zerstörung von Gebäuden. Töne: nur vorhandene aus `Sfx`; fehlt einer (Horn, Sirene, Glocke), nimmt das Paket den nächstliegenden und trägt den Wunsch in `docs/sound-design.md` ein.

## 12. Risiken
1. **Schatten und Schnittkante** bei der zurückgesetzten Kamera (4.6). Zuerst prüfen, bevor Gebäude gebaut werden.
2. **`RangedEnemy.cs`** (über 1.000 Zeilen) bekommt Ebenen und Fähigkeiten zugleich. Nur ein Paket darf die Datei anfassen, alte Tests müssen ohne Änderung bestehen.
3. **NavMesh auf Treppen und Galerien**: Das Raster zeigt genug Platz, das echte Backen ist ungeprüft. `IndustrialNavCheck` prüft jeden Punkt aus dem Layout.
4. **Lesbarkeit im Dunkeln** auf dem Handy: Abnahme per Bild, dann am Gerät.
5. **Gegnerzahl** auf dem Handy, besonders nachts. Rückfall: wechselnde Trupps auf 30 % und Nacht ohne Zusatzgegner.
