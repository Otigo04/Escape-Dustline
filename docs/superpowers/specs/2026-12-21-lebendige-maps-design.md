# Lebendige Maps: Valeria und Suburbs (Design)

Stand 21.12.2026, abgenommen von Orhan im Chat. Grundlage: Audit beider Maps (Agents) nach Orhans Feedback zu Build 5: „Karten fühlen sich leer und tot an, Straßen zu breit, kein Stadt- oder Dorfgefühl, Props zu undetailliert und hässlich, Platzierung zu zufällig.“

## Befund

- **Abstände statt Straßenbreite.** Die Straßen sind nur 6–7 m breit. Sie wirken breit, weil sie von nichts eingerahmt werden. Valeria: 21 Gebäude, 14–20 m auseinander, 7 davon 10–20 m von der Straße weg. Suburbs: Häuser im Schnitt 19 m auseinander, 9–33 m Abstand zur Straße, manche drehen der Straße den Rücken zu, die Heights-Straße hat nur auf einer Seite Häuser. Alle Gebäude sind einstöckig.
- **Zufall statt Sinn.** Valeria streut bis zu 260 Büsche und Bäume gleichmäßig über die Map (`ValeriaDressing`), Suburbs 200 (`SuburbsDressing:564-585`). Dazu Gartenkram, Autos und Karren an zufälligen Stellen.
- **Nackte Ränder.** Keine Gehwege, Bordsteine, Einfahrten, Mauern, Strommasten oder Gräben.
- **Grobe Props.** Bevel fest aus (`fp` in `make_suburbs_kit.py:47-71`). Busch = 2 Kugeln, Auto = 2 Kisten mit Rädern, Schuppen = Kiste plus Keil, Heuballen = 1 Zylinder. Nur 3 Hausformen.
- **Flacher Boden.** Über 70 % einfarbiges Gras, keine Spuren, Flecken oder Markierungen.
- **Wenig Leben.** In Valeria gibt es keine Tiere. Suburbs hat auf 25.600 m² nur ein paar Hunde, Katzen und 3 Rauchsäulen.
- **Bugs nebenbei:** In Valeria steht der Laden `store` (-2,30) auf der Landstraße, und `guard_post` ragt 1–2 m in `post_track`. `Silo.fbx` und `Fountain` werden nicht benutzt.

## Entscheidungen (Orhan, 21.12.)

1. **Häuser verschieben:** Gebäude rücken an die Straße, Fronten zeigen zur Straße. Alles, was davon abhängt, wird nachgezogen.
2. **Obergeschoss nur als Fassade:** Ein Teil der Häuser bekommt einen 2. Stock mit Fenstern, Balkon oder Gaube, ohne begehbaren Raum. Er blendet zusammen mit dem Dach aus. `CutawayMath.RoomMaxHeight` (2,5 m) bleibt für den Raum gültig.
3. **Musterstücke zuerst:** 6 Props werden neu gebaut und aus Spielkamera-Sicht gerendert. Erst nach Orhans OK wird das ganze Kit überarbeitet.
4. Agents dürfen parallel arbeiten (Orhan ausdrücklich).

## Teilprojekte

Reihenfolge A → B → C. Jedes Teilprojekt hat seine eigenen Commits. B braucht die neuen Hausformen aus A.

### A – Prop-Kit neu

**Stilregeln** (gelten für jedes Prop, stehen später auch in `tools/blender/style.py`):

- Bevel an. Kanten 1–4 cm, 1 Segment, flach schattiert.
- Aufbau aus 15–40 Teilen statt 2–6. Silhouette von oben lesbar, denn die Kamera schaut mit 50° Neigung schräg von oben.
- Zwei bis drei Töne pro Material-Gruppe. Gebrauchsspuren als eigene Teile oder Farbflächen: Rost, Dellen, Moos, abgeblätterte Farbe, Flicken.
- Warme Erdpalette wie bisher. Alle Farben laufen weiter über die Palette (`SuburbsPalette`/`ValeriaPalette`, ein Material, max. 1.024 Farben). Neue Details kosten deshalb keine zusätzlichen Draw Calls.
- Budget: kleines Prop bis 600 Dreiecke, Auto oder Fahrzeug bis 1.200, Haus bis 3.000.

**Musterstücke (Freigabe-Runde):**

1. Auto (Kombi): Kotflügel, Stoßstangen, Scheiben, Spiegel, Felgen, Rost, Dachträger.
2. Haus mit Fassaden-Obergeschoss: Sockel, Fensterläden, Fensterbänke, Regenrinne, Schornstein, Vordach.
3. Busch und Laubbaum: Busch aus Blattbüscheln, Baum mit Ast-Ansätzen und unregelmäßiger Krone.
4. Schuppen: Bretter, Tür mit Beschlag, Wellblechdach, Werkzeug an der Wand.
5. Gartenzaun mit Tor: Pfosten mit Kappen, Latten mit Lücken, ein schiefes Feld.
6. Heuballen-Gruppe: gewickelte Rundballen, Rechteckballen, loses Heu.

Die Renders liegen in `docs/devlog/props-muster/`, jeweils aus Spielkamera-Sicht und neben dem alten Prop.

**Danach (alle Props):** jedes Prop aus `make_suburbs_props.py`, `make_suburbs_life.py` und `make_valeria_kit.py`. Dazu kommen:

- **Hausformen:** 5–6 statt 3 (Stadthaus schmal und zweistöckig, Doppelhaus, Bungalow mit Garage, Hof-Bauernhaus, Reihenhaus-Block, Laden mit Wohnung oben). Anbauten, Garagen und Vordächer als eigene Teile.
- **Rand-Props:** Bordstein, Gehwegplatten, Gartenmauer, Bruchsteinmauer, Tor, Strommast mit Leitung, Gully, Straßenschild, Briefkasten-Reihe, Mülltonnen-Gruppe, Hydrant, Bushaltestelle.

### B – Layout verdichten (beide Maps)

- **Abstand zur Straße:** Hausfront 2–5 m von der Straßenkante, Front zur Straße.
- **Stadtbild:** In Suburbs bilden Häuser Reihen entlang der Straßen, beide Seiten bebaut, Einfahrten und Garagen dazwischen. Gehweg 1,5 m mit Bordstein (`SuburbsGeometry`).
- **Dorfbild:** In Valeria stehen die Gebäude um einen echten Dorfplatz (Brunnen, Laden, Kapelle) dicht beieinander, Höfe mit Mauern und Toren. Statt Gehwegen gibt es Grasränder, Gräben und Bruchsteinmauern.
- **Die Map-Größe bleibt** (Valeria 112 m, Suburbs 160 m). Freie Fläche wird Feld, Wald, Garten oder Hof mit Rand und Zweck, kein leeres Gras.
- **Nachziehen:** Kisten (`Containers`), Trupps und Wegpunkte, Varianten, Quest-Orte (`Resources/Quests/quests.places.json`), Ausgänge prüfen, Laufzeit-Fenster in `SuburbsSceneTests`/`ValeriaSceneTests` neu messen und begründet anpassen, Layout-Tests (`*LayoutTests`, `MapDensityTests`), NavMesh, NavCheck, Minimap-Bake.
- Die Tutorial-Map (`Raid_Tutorial.unity`) bleibt unverändert.
- Bugs mitfixen: Laden auf der Straße, Wachposten über dem Weg.

### C – Dressing mit Sinn

- Die gleichmäßige Zufallsstreuung von Büschen und Bäumen fällt weg. Stattdessen gibt es **Zonen mit Regeln**:
  - Waldrand und Feldrain: dicht, mit Unterholz.
  - Gärten: Beete, Wäsche, Spielzeug, Gartenmöbel, ausgerichtet zum Haus.
  - Straßenrand: Masten mit Leitung im festen Takt, Autos in Parklücken oder Einfahrten, Mülltonnen an Einfahrten.
  - Höfe: Geräte, Ballen, Tröge, Karren.
  - Plätze: Bänke, Laternen, Brunnen.
- Zufall gibt es nur noch innerhalb einer Regel (Variante, kleine Drehung, Auswahl aus passenden Props), immer mit Seed und reproduzierbar.
- **Kleine Geschichten:** 8–12 pro Map, von Hand gesetzt (z. B. geplünderter Laden mit Kram vor der Tür, Barrikade mit Autos, verlassenes Picknick, Unfall, Notlager im Garten).
- **Boden:** Wegspuren, Erdflecken, Pfützen, Ölflecken, Laub, als Vertex-Farbe des Bodens oder als flaches Decal-Mesh, das in den Chunk gemergt wird.
- **Leben:** Tiere auch in Valeria (Krähen, Hund, Hühner), mehr Rauch, Vogelschwärme, Blätter und Staub im Wind. Die Laufzeit-Komponenten `ValeriaLife`/`SuburbsLife`/`SuburbsAmbience` werden erweitert.
- `DestructibleScatter` bleibt. Wo zu wenig Platz ist, setzt es weniger Teile; das ist so gewollt.

## Glaubwürdigkeit (Orhan, 21.12., nach den Grundriss-Entwürfen)

Die Entwürfe gefallen, beim Bauen darf aber nichts unrealistisch wirken.

- **Straßen und Wege enden nie einfach.** Jedes Ende führt sichtbar irgendwohin: an den Kartenrand (Straße läuft in den Wald oder hinter eine Kurve weiter), in eine Kreuzung oder Einmündung, in eine Einfahrt, ein Hoftor oder auf einen Platz, oder in eine Wendestelle oder Sackgasse mit Schild und Schranke. Feldwege laufen in ein Feld oder Gatter aus. Übergänge zwischen Straße, Weg, Platz und Hof sind ausgeformt (Rundung, Kante, Schotterkeil), keine stumpfen Rechteckenden.
- **Alles muss einen Grund haben:** Zäune schließen an Häuser oder Mauern an, Tore sitzen an Wegen, Einfahrten führen zu Garage oder Hof, Strommasten folgen der Straße und enden an einem Haus.
- **Boden detaillierter:** Grasflächen nicht einfarbig. Farbvariation, Trampelpfade, Erde um Höfe und Tore, Kies an Einfahrten, Reifenspuren, Pfützen, Laub unter Bäumen, Risse und Flicken im Asphalt, Randstreifen mit hohem Gras. Alles low poly mit flachen Farben, über Vertex-Farbe oder flache Decal-Meshes, die in die Chunks gemergt werden.
- **Low poly, aber schön.** Maßstab sind die freigegebenen Musterstücke.

## Rahmen, der eingehalten wird

- **Draw Calls:** pro Messpunkt nicht höher als heute (Handy-Asset, Messpunkte aus `docs/next-session.md`). Ziel bleibt unter 200. Kleine Props werden über `SuburbsChunkMerger`/Valeria-Chunks in 16-m-Chunks gemergt. Props über 2,3 m sind einzelne Renderer, deshalb sparsam damit umgehen.
- **Kamera:** Hohe Props auf der Süd- und Westseite verdecken den Spieler. Dort niedrig bauen oder über `OcclusionFader` ausblenden.
- **NavMesh:** Wegbreite mindestens 4,5 m auf Hauptwegen (Scatter-Regel). Engstellen sind gewollt, dürfen aber keine Sackgassen ohne Zweck bilden.
- **Szenen** werden nur über die Builder geändert (`Dustline > Build Valeria`, Suburbs-Builder), nie auf der Platte, solange sie im Editor offen sind.

## Prüfung

- EditMode-Tests grün. Angepasste Tests werden im Commit begründet.
- NavCheck beider Maps grün.
- Draw Calls an allen Messpunkten gemessen und mit vorher verglichen.
- Screenshots aus Spielkamera-Sicht pro Zone, vorher und nachher.
- Handy-Build für Orhan mit Eintrag in `docs/devlog/CHANGELOG.md`.

## Nicht in diesem Projekt

- Begehbare Obergeschosse.
- Industrial-Map.
- Neue Gegner, Loot-Balance, Quest-Inhalte (nur Koordinaten werden nachgezogen).
