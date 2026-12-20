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
- **W2 kann beginnen.** Die Frage zur Questline ist entschieden (siehe unten).

## Entscheidungen von Orhan (alle in der Spec, Abschnitt 18 und 19)

- Kein Nahkampf, nur Schießen. GDD angepasst (Waffenklassen Pistole und Gewehr).
- Werkbank als eigenes Gebäude.
- Rüstung und Rucksäcke 4× Verkaufswert, Wertsachen 40 / 110 / 260.
- Präfixe kommen. Schlüssel haben viele Nutzungen (20 / 15 / 10 / 5, Lockpick 10) und verschwinden bei 0.
- Karawane alle 4 Raids, höchstens 40 Kristalle pro Woche.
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

## Nächster Schritt: W2 (Plan)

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
