# Lager-Kisten (Storage Cases)

Wunsch: Eine Kiste wie die Scav Junk Box in Tarkov, in der der ganze Tausch- und Bastelkram liegt, statt das Lager zu verstopfen.

## So funktioniert es

- Kisten sind eine **feste Erweiterung des Lagers**, kein Gegenstand. Man schiebt nichts herum, und es gibt keine Kiste in der Kiste.
- Über dem Lager liegen vier Reiter: **Storage | Junk | Ammo | Medical**, jeweils mit Füllstand. Eine noch nicht gekaufte Kiste zeigt Schloss und Preis, ein Tipp darauf öffnet die Seite mit dem Kaufknopf.
- **To cases** räumt mit einem Tipp alles Passende aus dem Lager und die Beute aus dem Rucksack in die gekauften Kisten. Munition, Heilsachen und Granaten im Rucksack bleiben für den nächsten Raid gepackt. Passt etwas wegen Lücken nicht, wird die Kiste neu gepackt; ist sie wirklich voll, nennt die Meldung sie beim Namen.
- Beute aus dem Raid, Einkäufe, Belohnungen und fertige Handwerksstücke landen zuerst in der passenden Kiste. Ist sie voll, gehen sie ins Lager.
- „Store loot“ verteilt den Rucksack ebenso. Zurück geht es mit „Take“ (Rucksack) oder „To storage“ (Lager).
- Der Inhalt zählt überall als Besitz: Schmieden, Ausbau, Quests, Abgaben, Händler, Verkauf. Verbraucht wird zuerst aus der Kiste, dann aus dem Lager.

| Kiste | Nimmt an |
|---|---|
| Junk Case | Materialien und Tauschware (Kategorien `Material`, `Barter`, `Component`), auch Trophäen und medizinische Tauschware |
| Ammo Case | Munition und Granaten |
| Medical Case | Heilsachen und Essen (Kategorie `Consumable`) |

Ausrüstung, Wertsachen und Quest-Gegenstände bleiben im Lager. Jeder Gegenstand gehört in höchstens eine Kiste.

## Größen und Preise

Jede Kiste ist sechs Zellen hoch wie das Lager und wächst in die Breite.

| Kiste | Stufe 1 | Stufe 2 | Stufe 3 |
|---|---|---|---|
| Junk Case | 48 Zellen: 600 Coins, 30 Scrap, 10 Metal | 84 Zellen: 1800 Coins, 30 Metal, 5 Electronics | 132 Zellen: 5000 Coins, 80 Metal, 20 Electronics |
| Ammo Case | 24 Zellen: 400 Coins, 15 Metal | 48 Zellen: 1200 Coins, 30 Metal, 5 Electronics | 72 Zellen: 3000 Coins, 60 Metal, 15 Electronics |
| Medical Case | 24 Zellen: 400 Coins, 20 Cloth | 48 Zellen: 1200 Coins, 40 Cloth, 5 Electronics | 72 Zellen: 3000 Coins, 80 Cloth, 15 Electronics |

Warum diese Zahlen:

- Ein Raid bringt laut Questline-Masterplan 120 bis 250 Coins auf Valeria, 300 bis 650 in den Suburbs und 700 bis 1500 in der Industrial Zone. Die erste Junk Case kostet also etwa drei bis fünf Valeria-Raids.
- Der Lagerausbau gibt 24 Zellen für 500, 875, 1531, 2680 … Coins. Eine volle Junk Case (132 Zellen, 7400 Coins) ist je Zelle rund ein Drittel günstiger als fünf Lagerstufen (120 Zellen, etwa 10 300 Coins), nimmt dafür aber nur eine Warenart. Beides bleibt sinnvoll.
- Die Materialien sind Dinge, die ohnehin im Weg liegen. Der Kauf schafft also sofort Platz.

Alle Werte stehen an einer Stelle: `Assets/_Project/Scripts/Loot/StorageCases.cs`. Eine neue Kiste ist dort ein Eintrag; die `Id` steht im Spielstand und darf sich nie ändern.

## Technik in Kürze

- Besitz fragen und bewegen: `GameState.CountOwned`, `TakeOwned`, `CanStore`, `StoreItem` (`GameState.Cases.cs`). Zum Ausprobieren ohne Folgen: `state.Owned.Clone()`.
- Spielstand: neues Feld `cases`. Ältere Spielstände haben es nicht und laden unverändert, ohne gekaufte Kisten.

## Nächste Ideen

- Eigene Icons `case_junk`, `case_ammo`, `case_medical` (bis dahin die Bilder der Beutekisten).
- Eine Wertsachen-Kiste (Valuables) und eine Waffenkiste.
- „Pack for raid“: Munition und Heilsachen mit einem Tipp aus den Kisten in den Rucksack.
- Eine Kiste als Quest- oder Season-Pass-Belohnung.
- Getrennt davon die „Scav Case“ aus dem Tarkov-Versteck: Coins oder Kram einsetzen, nach einer Wartezeit zufällige Beute abholen.
