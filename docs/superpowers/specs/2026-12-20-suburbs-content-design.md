# Tungelheim Suburbs, Meilenstein 4: Inhalt und Gegnerleben, Design

Stand 20.12.2026. Von Orhan freigegeben: Beute-Stufen pro Zone, Block Captain als echter Boss, Gegnerleben (Schicht 1 der Lebendig-Spec `2026-12-20-lebendig-baukasten-design.md`) und Balance, in dieser Reihenfolge. Baut auf Meilenstein 3 auf.

## Ziel

Die Suburbs spielen sich wie eine mittelschwere Map (GDD: 5 bis 6 Minuten, Loot Uncommon bis Epic, Boss mit mindestens Stufe 4): bessere Beute, je weiter man hineingeht, ein Boss mit eigener Beute und Gegner, die nicht nur herumstehen, sondern Wache halten, patrouillieren, auf Lärm reagieren, suchen und zurückkehren.

## 1. Beute nach Zone

- Stufe je Zone: Ortseingang 0, Linden Allee (Altdorf) 1, Park 1, Supermarkt 2, Schule 2, Sunset Heights 3.
- Jede Kiste würfelt wie bisher ihren eigenen Inhalt (Typ-Tabelle). Ab Stufe 1 kommen Bonus-Items aus einer Stufen-Tabelle dazu: Stufe 1 ein Item aus `Loot_Tier1` (Uncommon, Rare), Stufe 2 ein bis zwei aus `Loot_Tier2` (Rare, wenig Epic), Stufe 3 ein bis zwei aus `Loot_Tier3` (Epic, selten Legendary).
- `LootContainer` bekommt Bonus-Tabelle und Bonus-Anzahl (min, max). `ContainerLoot.Roll` nimmt die Bonus-Würfe auf. Der Suburbs-Builder setzt sie pro Kiste nach Zone. Valeria bleibt unverändert (keine Bonus-Tabelle).
- Die Stufen-Tabellen baut `CombatContentBuilder` (wie die übrigen Tabellen), aus den vorhandenen Items nach ihrer Seltenheit.

## 2. Block Captain

- `Enemy_Captain` (Rang Boss), etwa 650 Lebenspunkte, Sturmgewehr mit 3er-Salven (`Weapon_CaptainRifle`), Granaten, Erkennung 15 m, eigener Look (Mütze, Weste, dunkle Kleidung), Statur 1,35.
- Leiche `CorpseCaptain`: wie der Warlord, plus garantiert ein bis zwei Items aus `Loot_Tier3` (mindestens Epic, GDD). Kristalle bekommt er wie der Warlord, falls dessen Leiche schon welche enthält.
- Ersetzt den Warlord-Platzhalter im Boss-Trupp. Zwei Raider bewachen ihn.

## 3. Gegnerleben

### Zustände (`EnemyMind`, reine Logik, testbar)

| Zustand | Verhalten |
|---|---|
| Routine | am Posten: Wache stehen (dreht sich langsam), am Feuer sitzen (steht still), Wegpunkte ablaufen (Patrouille, mit Pause an jedem Punkt) |
| Alarm | hat Lärm gehört oder ein Truppmitglied ist im Kampf: läuft zum Ort |
| Kampf | wie heute (`engaged`): Abstand halten, zielen, schießen, Granaten |
| Suche | Spieler aus den Augen verloren: läuft zum letzten bekannten Ort, schaut sich um, gibt nach 8 s auf |
| Rückkehr | zurück zum Posten bzw. zum nächsten Wegpunkt, danach wieder Routine |

- Sehen: Spieler im Bild (wie heute), innerhalb der wirksamen Sichtweite und mit freier Linie, sobald ein NavMesh da ist. Die wirksame Sichtweite ist `definition.DetectionRange * DetectionScale()`.
- Wird ein Gegner getroffen, ist er sofort im Kampf (wie heute).

### Lärm und Trupp

- `NoiseBus`: Schüsse des Spielers (Radius 22 m), Schüsse von Gegnern (14 m) und Granaten (28 m) sind Lärm.
- `SquadBrain` pro Trupp (Szenenobjekt mit den Mitgliedern): hört ein Mitglied Lärm oder ist eines im Kampf, gehen alle in Alarm zum Ort. Verliert der Trupp den Spieler, sucht er gemeinsam und kehrt gemeinsam zurück. Geprüft wird alle 0,25 s.
- Gegner ohne Trupp (Valeria) verhalten sich wie heute: Routine = stehen, kein Lärm.

### Layout

- `SuburbsLayout.Squad` bekommt `Routine` (Guard, Camp, Patrol) und `Waypoints`.
- Patrouille: Linden Allee (Ost), Park, Schulhof. Wache: Kirche, Supermarkt, Boss. Lager am Feuer: Ortseingang, Allee West.

### Haken für Tag-Nacht Teil 2 (Session otigo-mac-61)

- `public static Func<float> RangedEnemy.DetectionScale = () => 1f;` wird überall benutzt, wo ein Gegner entscheidet, ob er den Spieler sieht.
- `public static event Action<RangedEnemy> RangedEnemy.Spawned`: feuert, wenn ein Gegner zur Laufzeit erzeugt und fertig eingerichtet ist (heute gibt es keine solchen, der Haken ist für Verstärkungen).

## 4. Balance

- Zahlen nur in Daten: Trupp-Größen im Layout, Leben, Schaden, Salven in `CombatContentBuilder`.
- Test: ein Trupp aus 3 Raidern braucht rechnerisch mindestens 5 s, um einen stehenden Spieler mit 100 Lebenspunkten zu töten (Schaden pro Sekunde aus Waffenwerten).
- Laufzeiten der Ausgänge und Kistenzahl bleiben, wie die Tests sie halten.

## Tests (EditMode)

- Beute: Bonus-Würfe kommen dazu, ohne Bonus-Tabelle ist alles wie vorher, Stufe 3 liefert nur Items ab Epic.
- Captain: Definition, Prefab und Leiche existieren, die Leiche garantiert mindestens ein Item ab Epic.
- `EnemyMind`: jede Zustandsänderung aus der Tabelle, Suche endet nach 8 s in Rückkehr, Rückkehr am Posten endet in Routine, Patrouille geht zum nächsten Wegpunkt.
- `SquadBrain`/`NoiseBus`: Lärm im Radius alarmiert, außerhalb nicht.
- Layout: jede Patrouille hat mindestens zwei Wegpunkte auf dem NavMesh, erreichbar.
- Balance-Rechnung wie oben.
- Bestehende Tests bleiben grün.

## Nicht in diesem Umfang

Schicht 2 bis 4 der Lebendig-Spec (Umwelt-Bausteine, `RaidDirector`, Geschichten), neue Gegnertypen (Tank, Melee, Explosive), Nacht-Verhalten (Tag-Nacht Teil 2), Sounds.
