# Tag-Nacht-Zyklus, Teil 2: Licht und Hervorhebung, Design

Stand 20.12.2026. Von Orhan freigegeben. Baut auf Teil 1 auf (`2026-12-20-day-night-cycle-design.md`, mit Nachtrag) und auf der Nacht-Prüfung in `docs/next-session.md` (Gegner und Container grenzwertig, abgelegte Beute nachts kaum lesbar).

## Ziel

Die Nacht wird deutlich dunkler und damit riskant, bleibt aber spielbar: Der Spieler hat eine Taschenlampe, Gegner, Container und Beute leuchten nachts leicht in ihren eigenen Farben, Laternen und Feuertonnen werfen nachts Licht. Die Lampe hat einen Preis: Wer sie anlässt, wird früher entdeckt.

## Entscheidungen

- **Taschenlampe:** Jeder Spieler hat sie immer dabei. Knopf im Raid-HUD (am PC Taste F) schaltet sie an und aus. Beim Raid-Start geht sie automatisch an, wenn es dunkel ist. Keine Batterie, kein Verschleiß, kein Item.
- **Verrat durch Licht:** Nachts sehen Gegner den Spieler mit Lampe weiter, ohne Lampe kürzer als am Tag.
- **Hervorhebung:** Selbstleuchten (Emission) für Gegner, Container und Beute, nur nachts, Stärke folgt der Dunkelheit.
- **Dunkelheit:** Deutlich dunkler als in Teil 1. Mond etwa halb so hell, Ambient etwa halbiert.
- **Post-Processing bleibt in Raids aus** (Entscheidung aus Teil 1). Alles läuft über Licht, Ambient und Materialien.
- Keine neuen Sounds (Wunsch von Orhan).

## Bausteine

Neu unter `Assets/_Project/Scripts/Raid/DayNight/`, Namespace `Dustline.Raid`.

| Baustein | Aufgabe |
|---|---|
| `SkyState.Darkness` | Neues Feld in den Keyframes, 0 bis 1: Tag und Morgen 0, Abend 0,2, Dämmerung 0,6, Morgengrauen 0,5, Nacht 1. Wird wie alle anderen Felder interpoliert. Die eine Quelle für "wie dunkel ist es". |
| `DayNightCycle.Darkness`, `LightsOn`, `DarknessChanged` | Öffentlich lesbar. `LightsOn` gilt ab Darkness 0,5. Das Event feuert bei jeder Übernahme eines neuen Zustands (etwa einmal pro Spielminute). Ohne Zyklus (Camp) gilt Darkness 0. |
| Dunklere Nacht | Neue Werte für Night, Dusk und Dawn in `SkyKeyframes`: Mond 0,45 → etwa 0,22, Ambient etwa halbiert. Endgültige Werte per Augenmaß im Play Mode. |
| `PlayerFlashlight` | MonoBehaviour am Spieler: Spotlicht in Blickrichtung, Reichweite 12 m, Kegel 50°, ohne Schatten. `On` (lesbar), `Toggle()`. Geht beim Start an, wenn `LightsOn`. |
| `NightGlow` | Komponente an Gegnern, Containern und Beute. Legt pro Renderer eine Materialkopie mit Emission an (Emission-Map = eigene Grundtextur, die Dinge leuchten also in ihren eigenen Farben), Stärke × Darkness. Gibt die Kopien beim Zerstören frei. Bei Darkness 0 ist die Emission aus. |
| `NightGlowStrength` (rein) | Stärke je Art: Beute 0,6 (getönt in Seltenheitsfarbe), Container 0,3, Gegner 0,2. |
| `NightSight` (rein) | Faktor für die Gegner-Erkennung: `Lerp(1, Lampe an ? 1,5 : 0,7, Darkness)`. |

Geändert (fremde oder geteilte Dateien, je kleinstmöglich):

- `Enemies/RangedEnemy.cs`: `DetectionRange` wird mit `NightSight` multipliziert (eine Stelle).
- Raid-HUD: Knopf für die Lampe (Stil wie die übrigen Rundknöpfe), Taste F am PC.
- `Loot/LootPickup.cs` und der Ort, an dem Gegner entstehen: hängen `NightGlow` an. Container bekommen ihn beim Raid-Start.
- `Raid/Maps/SuburbsLife.cs` (gehört fc): Laternen- und Feuertonnen-Lichter folgen `LightsOn`, das Feuer selbst brennt tags weiter. fc entscheidet, ob er das einbaut oder ob es nach Absprache hier gemacht wird. Gleiches gilt für `LightFlicker` aus dem Lebendig-Spec.

## Datenfluss

1. `DayNightCycle` wertet die Keyframes aus und hat damit auch `Darkness`. Bei jeder Übernahme feuert `DarknessChanged`.
2. `PlayerFlashlight` prüft beim Start `LightsOn` und schaltet sich an. Danach entscheidet nur der Spieler.
3. `NightGlow` hört auf `DarknessChanged` und setzt die Emission jeder seiner Materialkopien.
4. `RangedEnemy` fragt beim Prüfen der Sichtweite `NightSight` mit der aktuellen Dunkelheit und dem Lampenzustand.
5. Laternen und Feuertonnen hören auf `DarknessChanged` bzw. lesen `LightsOn`.

## Zusammenspiel mit fc

- **Gebackene Charaktere:** fc legt das Charakter-Material zur Laufzeit an. `NightGlow` übernimmt Materialien erst beim ersten `DarknessChanged`, also nach dem Backen. Wird ein Material später getauscht (z. B. der weiße Treffer-Blitz), setzt `NightGlow` beim nächsten Update die Emission auf dem aktuellen Material wieder.
- **Geteilte Materialien** (Paletten-Material der Suburbs) werden nie verändert. Es wird immer nur die eigene Kopie geändert.
- Vor dem Bauen: Abgleich, ob fc an `RangedEnemy.cs`, dem Raid-HUD, `LootPickup.cs` oder den Spawn-Stellen arbeitet.

## Handy-Budget

- **Lampe:** genau ein zusätzliches Spotlicht, ohne Schatten. Auf dem Handy-Renderer (Forward, höchstens 4 Zusatzlichter pro Objekt, keine Schatten für Zusatzlichter) reicht das. Laternen zählen nur, solange sie im Bild sind (`SuburbsLife` schaltet sie außerhalb des Bildes ab).
- **`NightGlow`:** etwa 50 bis 100 Materialkopien pro Raid, gleicher Shader, also SRP-Batcher-fähig. Aktualisierung nur bei `DarknessChanged`, nicht pro Frame.

## Fehlerfälle

- Material ohne Emission-Unterstützung (kein `_EmissionColor`): wird übersprungen, eine Warnung pro Shader.
- Kein Spieler in der Szene: keine Lampe.
- Kein Zyklus (Camp, Boot): Darkness 0, kein Leuchten, Erkennungsfaktor 1, Lampe nicht automatisch an.
- Renderer ohne `_BaseMap`: Emission in der Grundfarbe statt mit Textur.

## Tests

EditMode, reine Funktionen:

- `Darkness`: 0 um 13:00, 1 um 23:00 und 02:00, exakte Werte an den Keyframes, keine Sprünge zwischen benachbarten Minuten.
- `NightSight`: Tag 1. Volle Nacht mit Lampe 1,5, ohne Lampe 0,7. Halbe Dunkelheit liegt genau dazwischen.
- `NightGlowStrength`: Werte je Art, 0 bei Darkness 0, Beute in Seltenheitsfarbe.
- Auto-an der Lampe: an ab Darkness 0,5, sonst aus.
- Bestehende `SkyKeyframes`-Tests bleiben grün (Tag-Anker unverändert).

Play-Mode-Abnahme im echten Ablauf (Boot → Camp → Raid), dieselben Ziele wie bei der Nacht-Prüfung (Gegner, Seesack, Waffenkoffer, dunkle Beute), um 13:00, 20:30, 23:00, 02:00 und 05:00, jeweils mit und ohne Lampe:

- **Ohne Lampe nachts:** Beute und Container sind am Leuchten erkennbar, Gegner bis etwa 8 m.
- **Mit Lampe:** im Kegel ist alles klar.
- **Um 13:00:** nichts leuchtet, der Tag sieht aus wie vorher.
- Gegner bemerken den Spieler nachts mit Lampe früher als ohne (Abstand messen).

## Nicht Teil von Teil 2

Stärkere Gegner, besserer Loot, XP-Aufschlag bei Nacht (Teil 3). Batterie oder Verschleiß der Lampe, Lampe als Waffen-Aufsatz, Schatten der Lampe am PC, Uhr im HUD, Post-Processing in Raids.

## Risiken

- Emission kann Charaktere flach aussehen lassen. Die Stärken sind Startwerte und werden im Play Mode abgestimmt.
- Viele Laternen nahe am Spieler plus Lampe können das Limit von 4 Zusatzlichtern pro Objekt überschreiten. Dann fällt das schwächste Licht auf dem Objekt weg. Im Play Mode an der Dorfplatz-Stelle prüfen.
- fc ändert parallel Charaktere und Suburbs-Dateien. Abstimmung vor jedem Task, der fremde Dateien berührt.

## Nachtrag 20.12. (nach der Abstimmung)

- Abgestimmt im Play Mode: Taschenlampe Intensität 8 (statt 3) und 15° nach unten (statt 25°), Leuchtstärke Gegner 0,3 (statt 0,2). Beute 0,6 und Container 0,3 bleiben.
- Nur der Nacht-Keyframe wurde dunkler (Mond 0,22, Ambient halbiert). Dämmerung und Morgengrauen blieben unverändert, weil sie im Test ausreichend wirkten.
- `DarknessChanged` feuert nur noch, wenn sich die Dunkelheit wirklich ändert (und beim Start), damit `NightGlow` tagsüber keine Arbeit macht.
- `NightGlow` nimmt Materialien schon beim Anhängen und einmal nach allen `Start`-Methoden (nicht erst beim ersten `DarknessChanged`). Gegner werden vorher gebacken (`EnemyAvatar.Awake`), das ist also unkritisch.
