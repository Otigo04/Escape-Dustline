# Baustelle: Wirtschaft (Stand 2026-12-20, Mac)

Hier weitermachen, wenn es um Wirtschaft, Items, Händler oder Loot geht. Zuerst diese Datei, dann die Spec.

## Wo alles liegt

| Was | Wo |
| --- | --- |
| Spec (Regeln, Begründungen, Phasen, Entscheidungen) | `docs/superpowers/specs/2026-12-20-economy-design.md` |
| Voller Katalog (240 Items, Rezepte, Deals, Loot, Systeme) | `docs/wirtschaft-katalog.md` |
| Gemini-Liste für 189 neue Icons, in Paketen | `Icon Dump/Anforderungen/ICON-LISTE-WIRTSCHAFT.md` |
| Entwurfsdaten und Generatoren | `tools/economy/` (README dort) |
| Artifact zum Durchklicken | https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat) |
| Code im Spiel | `Scripts/Economy/PriceRules.cs`, `EconomyChecks.cs`, `Scripts/Loot/ItemTag.cs`, `Editor/EconomyBaseline.cs`, `Tests/EditMode/EconomyTests.cs` |

## Stand

- **W1 fertig** (Commits `1b3b8ce`, `e6cfda8`): Tags, Kategorien `Barter` und `Component`, Preisregeln, Invarianten als Tests, neue Preise für Wertsachen und Rüstung, die 9 geldruckenden Barter-Deals ersetzt (vorerst mit vorhandenen Items). Alle 436 EditMode-Tests grün.
- **W2 fertig** (20.12., PC), Details im Abschnitt „W2: umgesetzt“. Alle 447 EditMode-Tests grün.

## Entscheidungen von Orhan (alle in der Spec, Abschnitt 18 und 19)

- Kein Nahkampf, nur Schießen. GDD angepasst (Waffenklassen Pistole und Gewehr).
- Werkbank als eigenes Gebäude.
- Rüstung und Rucksäcke 4× Verkaufswert, Wertsachen 40 / 110 / 260.
- Präfixe kommen. Schlüssel haben viele Nutzungen (20 / 15 / 10 / 5, Lockpick 10) und verschwinden bei 0.
- Karawane alle 4 Raids, höchstens 20 Kristalle pro Woche (20.12. von 40 gesenkt, Analyse F7; Wert `crystalWeeklyCap` in `tools/economy/data.js`, Karawane selbst noch nicht im Code).
- Progression nach `docs/analyse-progression.md` (20.12. bestätigt, umgesetzt T1/T2/T6): XP je Level `350 + 160·s + 18·s²` (s = Level − 1, Level 50 = 890k XP gesamt), Händler-Ränge 2/3/4/5 ab Spieler-Level: Weapon Dealer 5/12/20/30, Armor Dealer 5/13/22, Quartermaster 2/6/12, Scrap Dealer 2/5/10. Tagesbonus: Fehltag hält die Serie an, Tag 7 gibt 10 Kristalle.
- Sammlungs-Boni nur auf Zeit (10 Raids), dann neu füllen.
- Boss-Drops: Trophäe beim ersten Sieg sicher, danach 25 %; Boss-Unikate 5 %.
- Icons: Orhan macht sie mit Gemini nach der Liste, Claude setzt bis dahin Platzhalter.

## Entschieden: Wirtschaft und Questline (Orhan, 2026-12-20)

Die Wirtschaft gilt (Option a), gemischt mit Zusammenführen (Option c). `docs/questline-masterplan.md` ist neu geschrieben und eingepasst:

- Nur Coins und Kristalle. Kron, Dollar und Graumarken sind raus, Belohnungen nach Kapitelband gesetzt.
- Die 6 Händler des alten Plans sind auf die 4 im Spiel verteilt: Ilka auf Quartermaster, Brauer auf Weapon Dealer, Rask auf Armor Dealer, Wolha auf Scrap Dealer. Zeiger und Förster bleiben als „später freischaltbar“ vorgemerkt, ohne Gebäude und ohne Zahlen.
- Items kommen aus dem Katalog. Neu sind nur **18 Questitems** (Kategorie `Quest`, Präfix `q_`, Preis 0), eingetragen in `tools/economy/data2.js`, im Katalog und in der Icon-Liste (Paket P5). Spec: neue Phase **Q** (Enum-Wert `Quest = 8` ans Ende, Questitem-Regeln, neue Quest-Arten).
- Entfernt: PvP, Nahkampf, Blutung und Vergiftung (stehen in der Später-Liste, Abschnitt 15 im Masterplan), Server-Dinge, alte Welt und neue Figuren.
- `validate.js` bleibt grün (240 Items, 193 davon neu).

Für W2 ändert sich nichts: Die Questitems kommen erst mit Phase Q. `gen-cs.js` baut nur Tauschwaren und Wertsachen und ignoriert die Kategorie `Quest`.

## W2: umgesetzt (20.12., PC)

- **Daten:** `node tools/economy/gen-cs.js` erzeugt aus `data.js`/`data2.js` die Datei `Scripts/Economy/EconomyContent.cs` (Items, Deals, Loot-Anteile, Trophäen). Nie von Hand ändern: Daten ändern, `validate.js`, Generator, dann `Dustline > Build Economy Content`.
- **Items:** 69 neue Assets in `ScriptableObjects/Items` und im `ItemCatalog`: alle 59 Tauschwaren (Kategorie `Barter`, inklusive Warlord's Crown, Captain's Signet, Foreman's Master Key) und 10 neue Wertsachen (Gold Bar und die 9 aus der Erweiterung). Die 66 im Plan waren zu knapp gezählt. Icon und Weltmodell sind von einem Item mit passendem Tag geliehen (Elektrik/Info → Electronics, Wertsache → Locket/Watch/Ring je Seltenheit, Medizin → Bandage, Chemie → Painkillers, Werkzeug/Treibstoff → Metal, Haushalt → Energy Bar, Trophäe → Gold Ring). Liegt ein eigenes Icon unter `UI/Icons/<id>.png`, nimmt der Builder das. `tools/import_icons.py` kennt die neuen IDs.
- **Deals:** 20 Deals aus Abschnitt 9.2, bei denen es Waren und Ergebnis schon gibt (Quartermaster 6, Weapon Dealer 1, Scrap Dealer 13; der Armor Dealer braucht Komponenten, kommt mit W3). Ohne Karawane und ohne Limits (gibt es im Spiel noch nicht). Der Builder ersetzt nur Deals, die ein Wirtschafts-Item geben oder nehmen; die Ersatz-Deals aus W1 bleiben. `Build Traders` ruft am Ende `EconomyContentBuilder.ApplyDeals()` auf, damit die Deals nicht verloren gehen.
- **Loot:** `Editor/EconomyLoot.Apply()` mischt die Waren in `Loot_SupplyCrate`, `Toolbox`, `Suitcase`, `WeaponCase`, `MedicalBox`, `DuffelBag` und die vier Leichen-Tabellen, mit dem Anteil aus dem Katalog (z. B. Toolbox 55 %). Gewichte je Seltenheit wie Valeria (55/27/12/5/1), beim Captain wie Suburbs; Waren mit bevorzugtem Tag kommen 3× so oft (`Economy/LootShares`). Trophäen nie aus Kisten. Wiederholbar. Hook am Ende von `Build Combat Content` und `Build Suburbs Content`.
- **Trophäen:** neues Feld `ContainerDefinition.trophy` (Warlord-Leiche: Crown, Captain-Leiche: Signet). `LootContainer.Open` würfelt mit `Economy/BossTrophies`: erster Sieg sicher, danach 25 %. Sie gilt als gefallen, sobald sie in der Leiche liegt (auch wenn der Spieler danach stirbt). Spielstand: `SaveData.trophiesDropped` (fehlt in alten Dateien = leer, keine neue Version nötig).
- **Tests:** 8 neue in `EconomyTests` (Items mit Daten im Katalog, Deals bei den Händlern, Loot-Anteil je Tabelle, Mischregel, Trophäen-Regel mit festem Zufall, Speichern und Laden, Trophäe an den Boss-Leichen).

**Offen nach W2:**

- **Stufentabellen:** `Loot_Tier1-3` sind noch nicht neu gebaut (das macht `Build Suburbs Content`, der auch Gegner-Prefabs neu schreibt, darum nicht mitlaufen lassen). Danach wären Wirtschafts-Items etwa 59 % (Uncommon), 46 % (Rare), 56 % (Epic) und 75 % (Legendary) der Stufen-Beute, weil `TierTables` gleich pro Item verteilt. Vorschlag: dort Barter und Valuable mit Faktor 0,5 gewichten. Mit der Suburbs-Session entscheiden.
- Nicht im Play Mode geprüft (Funde im Raid, Trophäe am Boss, Deals im Händlerfenster).
- Im Lager haben Tauschwaren keinen eigenen Reiter; der Scrap Dealer kauft sie (zählen als Material).
- Foreman's Master Key gibt es als Item, er fällt erst mit der Industriezone.

## W2-Plan (erledigt, zum Nachlesen)

1. **Items anlegen:** 66 Items, alle `Barter` aus dem Katalog plus die neuen Wertsachen und Gold Bar, inklusive der 3 Boss-Trophäen. Neues Editor-Menü `Dustline > Build Economy Content` (`Editor/EconomyContentBuilder.cs`), sicher wiederholbar, nach dem Muster von `TraderContentBuilder`. Die Item-Tabelle im C# aus `tools/economy/data*.js` erzeugen, nicht abtippen. Neue Items in `Resources/ItemCatalog.asset` eintragen.
2. **Platzhalter:** Icon und Weltmodell von einem vorhandenen Item mit passendem Tag leihen (z. B. Elektrik → Electronics, Wertsache → Old Watch), wie `TraderContentBuilder` es bei neuer Rüstung macht. `tools/import_icons.py`: neue IDs in `ITEMS` aufnehmen, sonst landen die Gemini-Icons in `Resources/Icons` statt `UI/Icons`.
3. **Loot:** `EconomyLoot.Apply()` hängt Tauschwaren an die Container- und Leichen-Tabellen (`ScriptableObjects/Containers/Loot_*.asset`), mit dem Anteil und den Tags aus dem Katalog (Abschnitt Loot). Sie entfernt vorher alle eigenen Einträge (Kategorie `Barter`), damit sie wiederholbar ist. `Loot_Tier1-3` nicht anfassen: `CombatContentBuilder.TierTables` nimmt neue Items dort automatisch nach Seltenheit auf. Prüfen, ob dann zu viele Tauschwaren in den Stufentabellen landen.
4. **Hook in `CombatContentBuilder.cs`:** `EconomyLoot.Apply()` am Ende von `Build()` und `BuildSuburbsContent()` (so mit der Suburbs-Session abgesprochen; nur diese Zeilen committen, die Datei teilen wir).
5. **Trophäen:** Trophäe beim ersten Sieg sicher, danach 25 %. Dazu im Spielstand merken, welche Trophäen schon gefallen sind (neues Feld in `SaveData`, Migration beachten), und beim Würfeln der Boss-Leiche (`LootContainer.Open` → `ContainerLoot.Roll`) die Chance setzen. Foreman gibt es noch nicht, seine Trophäe kommt mit der Industriezone.
6. **Deals:** Aus Abschnitt 9.2 nur die Deals, deren Waren es nach W2 schon gibt (keine Komponenten, die kommen mit W3). Die Prüfung `Traders_EveryBarterDealIsInTheBand` muss grün bleiben.
7. **Tests:** neue Items im Katalog mit Tags und Preisen laut Daten, Loot-Anteile je Container, Trophäen-Regel mit festem Zufall, alle Invarianten über den echten Katalog.

Danach W3 (Werkbank, Komponenten, Zerlegen).

## Zusammenarbeit mit anderen Sessions

- Mehrere Claude-Sessions arbeiten parallel im selben Repo, auf demselben Branch (`suburbs-greybox`) und im selben offenen Unity-Editor. Vor Play Mode, Buildern, Testläufen oder Kompilieren kurz absprechen. Nur eigene Pfade committen, nie `git add -A`.
- Die Suburbs-Session besitzt `Scripts/Raid/Maps/*`, `Scripts/Enemies/*`, `RaiderLooks`, `EnemyAvatar`, `CharacterBake`, `OcclusionFader`, `Editor/Suburbs*.cs`, die Suburbs-Szene und `Art/.../Suburbs`. `CombatContentBuilder.cs` teilen wir.
- Push nur nach Orhans Freigabe. Durch den gemeinsamen Branch hat ein Push einer anderen Session schon einmal fremde Commits mitgenommen.

## Weitere offene Punkte

- GDD: Skill „Nahkampf-Treffer“ ist durch „Nachladen“ ersetzt, der Gegnertyp „Nahkampf“ heißt jetzt „Stürmer“ (kurze Distanz, schießt). Die Gegner im Code müssen nicht umbenannt werden.
- Fragen zur Questline an Orhan stehen in `docs/questline-masterplan.md`, Abschnitt 14.5.
- Werte, die Claude gesetzt hat und Orhan bestätigen kann: 10 Raids für Sammlungs-Boni, 25 % / 5 % Boss-Drops, Workbench 100 Münzen.
