# Plan 4: Wirtschaft auf dem Server

**Ziel:** Coins, Items, Bauen, Schmieden, Handel und Belohnungen prüft der Server.
**Braucht:** Phase 2. **Aufwand:** groß, deshalb in fünf Teilen, jeder einzeln veröffentlichbar.

## Lohnt sich das?

Für ein Spiel ohne PvP, Rangliste und Tausch zwischen Spielern schadet jemand mit gefälschten Coins vor allem sich selbst. Kristalle sind schon in Phase 2 sicher. **Teil A ist Pflicht, B bis E erst, wenn echte Zahlen zeigen, dass betrogen wird oder Tausch zwischen Spielern kommen soll.** Vor dem Start mit Orhan entscheiden.

## Grundsatz

Der Server kennt **Mengen**, das Handy die **Anordnung** (Plan 0, Abschnitt 3). Regeln gibt es dann doppelt (C# für die Anzeige, TypeScript für die Entscheidung). Damit sie nicht auseinanderlaufen:

- Alle Zahlen kommen aus dem Export, nie aus dem Servercode.
- **Gemeinsame Testfälle** als JSON: Eingabe, erwartetes Ergebnis. Beide Seiten laufen gegen dieselben Dateien.

## Teile

### A. Prüfen, ohne zu sperren
- [x] `save_put` vergleicht alten und neuen Stand und meldet Sprünge zwischen zwei Uploads: mehr als 50.000 Coins, 13.000 Kristalle (größtes Paket: 12.500) oder 10.000 XP, Geschenke aus Briefen abgezogen (`src/suspects.ts`).
- [ ] Dazu Items, die es nicht gibt.
- [x] Auffällige Konten im Portal markieren (Meldungen, Auffällig). **Nie automatisch sperren.**
- [ ] Schwellen aus echten Daten ableiten, mindestens 2 Wochen beobachten.

### B. Zeiten
- [ ] Bauen, Schmieden, Händler-Nachschub, Tagesbonus, Aufträge: Server speichert Start und Ende.
- [ ] Betroffen: `BuildingService`, `CraftingService`, `CraftPlaces`, `TraderRestock`, `DailyBonus`, `DailyOrders`.
- [ ] Tageswechsel ist heute 04:00 **Ortszeit** (`LiveClock.DayStartHour`). Zeitzone je Konto speichern und höchstens alle 7 Tage ändern lassen, sonst gibt es mehrere Tage an einem Tag.

### C. Coins und Käufe im Spiel
- [ ] Coins in die Server-Geldbörse. Stellen heute: `TradeService`, `TraderRanks`, `BuildingService`, `CraftingService`, `GearRepair`, `Wardrobe`, `DecorationShop`, `GameState` (Skill-Reset, Verkauf), `GameState.Cases`, `Crates`, `WeaponMastery`, `CodexTracker`, `DailyOrders`, `QuestRuntime`, `SeasonPass`, `RaidManager`.
- [ ] Mehrere kleine Aktionen in einer Anfrage bündeln (z. B. 12 Items verkaufen).

### D. Items
- [ ] `items/main`: `{ itemId: Menge }`. Handel, Schmieden, Quests und Post buchen dort.
- [ ] `save_put` lehnt ab, wenn das Raster mehr enthält als der Server kennt, und schickt den richtigen Stand zurück.
- [ ] Abnutzung bleibt beim Handy, darf aber nur durch eine Reparatur besser werden.
- [ ] Übernahme: einmalige Zählung des vorhandenen Lagers je Konto.

### E. Raids

| RPC | Inhalt |
|---|---|
| `raid_start` | Karte, Tag/Nacht, Schwierigkeit, eingepackte Items → `raidId`. Braucht Netz |
| `raid_end` | `raidId`, Ergebnis, Dauer, Kills, Beute, Verbrauch. Darf später kommen |

- [ ] Nur **ein** offener Raid je Konto. Ein neuer startet erst, wenn der alte gemeldet ist oder als Tod zählt.
- [ ] Prüfen: Mindestdauer, höchste Beute je Karte und Minute, Items dieser Karte, Platz im Rucksack, Trophäe nur mit Boss-Kill.
- [ ] Grenzen aus `Economy/LootLevels.cs`, `Loot`-Tabellen und echten Raids. Großzügig wählen: Ein ehrlicher Glücksraid darf nie abgelehnt werden.
- [ ] Verdächtiges Ergebnis: gutschreiben, aber markieren.

**Bewusste Restlücke:** Der Raid läuft auf dem Handy. Wer ihn manipuliert, bekommt höchstens die beste noch glaubwürdige Beute. Ganz verhindern ginge nur mit Raids auf dem Server, das lohnt sich hier nicht.

## Abnahme je Teil

- Alle bestehenden EditMode-Tests grün, gemeinsame Testfälle auf beiden Seiten grün.
- 20 Raids mit normalem Spiel auf staging ohne eine falsche Ablehnung.
- Funkloch mitten in jeder Aktion: kein Verlust, keine Verdopplung.
- Umstellung per Funktionsschalter, zurückschaltbar.

## Fallen

- **Gefühl:** Verkaufen darf sich nicht nach Warten anfühlen. Ergebnis sofort zeigen, im Hintergrund bestätigen, bei Ablehnung sauber zurücksetzen. Für Kristalle und Kisten dagegen immer warten.
- **Nicht alles auf einmal umstellen.** Jeder Teil läuft erst zwei Wochen stabil.
