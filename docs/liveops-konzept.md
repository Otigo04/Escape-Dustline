# Liveops-Konzept: Langzeit-Bindung und modulare Inhalte

Stand 2026-12-20 · Entwurf von Claude im Auftrag von Orhan · alle Zahlen sind Platzhalter. Wo eine Zahl vom echten Einkommen abhängt, steht „per Simulation prüfen“ (Auswertung in `docs/analyse-progression.md`, liegt bei einer anderen Session).

Auftrag: Das Spiel soll Spieler über Monate halten, Orhan will später Events und immer mehr Inhalt dazugeben, ohne umzubauen, und Wirtschaft, Fortschritt und Quests sollen sich wie eine Welt anfühlen. Dieses Dokument baut auf dem auf, was da ist: GDD, `questline-masterplan.md`, Wirtschafts-Spec (Karawane, Sammlungen, Werkbank, Kristall-Deckel), `wirtschaft-katalog.md`. Es erfindet keine neue Welt, keine neue Währung und keine neue Fraktion.

## 0. Kurzfassung

1. **Der Kern trägt etwa 6 bis 8 Wochen.** Camp, 4 Händler, 3 Maps, 90 feste Quests, 5 Akte, 4 Enden. Danach ist alles gesehen. Das GDD rechnet sogar nur mit 4 bis 6 Stunden für den MVP (Schätzung, per Simulation prüfen, was Masterplan und Wirtschaft daraus machen).
2. **Was ab Woche 8 trägt, ist ein Endgame aus fünf Teilen**, die alle an vorhandene Systeme andocken: **Kontrakt-Raids** (Modifier und Hitze), **Boss-Jagd mit Varianten**, **Meisterschaft** (Händler, Gebäude, Boss, Codex), **Saisons** (Wochen-Rhythmus mit Thema) und optional ein **Zweiter Lauf** (Neustart mit anderem Ende).
3. **Alles Neue kommt als „Content Pack“**: eine JSON-Datei mit Items, Loot-Patches, Quests, Angeboten, Zeitfenster und Texten. Dieselbe Datei wird vom Validator (`tools/economy`) geprüft, vom Editor-Builder zu Assets gebaut und, wenn sie nur Daten enthält, später auch aus einer statischen Datei im Netz geladen.
4. **Zeit öffnet nur Türen, Fortschritt kommt nur durchs Spielen.** Events laufen über die Gerätezeit, aber ihre Belohnungen hängen an gespielten Raids, nie am Warten. Dann schadet eine falsche Uhr kaum.
5. **Keine neue Währung.** Es bleibt bei Coins und Kristallen. Event-Marken sind Items (nicht verkäuflich, laufen ab). Jeder Pack hat ein Quellen-und-Senken-Budget, das der Validator rechnet.
6. **Die Welt reagiert.** Ein Weltzustand (Flags, Camp-Wohlstand, aktive Events, Boss-Zyklus) steuert Dialoge, Camp-Optik, Marktnachrichten und Loot. Zentrale Oberfläche ist ein diegetischer **Aushang** im Camp.

## 1. Spielschleifen

Annahme für alle Zeiten: Spieler mit 20 bis 45 Minuten pro Tag, Handy, offline. Spielzeiten sind Schätzungen, per Simulation prüfen.

| Schleife | Dauer | Frage, die den Spieler zieht | Was es dafür schon gibt | Was neu dazukommt |
| --- | --- | --- | --- | --- |
| **Minute** (ein Raid) | 3 bis 8 Min. | „Noch eine Kiste, oder raus?“ Der Zug zur Extraktion mit vollem Rucksack. | Container und Leichen mit Seltenheits-Würfen, Lärm lockt Gegner, Tag und Nacht, Boss mit sicherer Trophäe, Rucksack mit 8 Plätzen, Tod verliert den Rucksack | **Abschlussbericht** nach dem Raid: Fund, Coins und drei „Nächstes Ziel“-Chips (Quest, Sammlung, Gebäude, Meisterschaft) mit Balken. So endet jeder Raid mit einem Grund für den nächsten. Raid-Ereignisse aus dem Lebendig-Baukasten (Airdrop, Alarm, Konvoi, Staubsturm) als Würze |
| **Session** (3 bis 5 Raids, 15 bis 30 Min.) | | „Was ist fertig, wenn ich zurückkomme?“ Plan: Loadout, Raid, verkaufen, Werkbank füllen, Zeitgeber starten. | Händlerfenster, Barter, Schmieden mit Warteschlange, **Karawane nach jedem 4. Raid** (der Takt der Session), Tauschbrett, Gebäude-Upgrades | Karawanen-Pool mit Saisonangeboten, „Kontrakt“ vor dem Raid wählbar (Abschnitt 2.1). Optionale lokale Benachrichtigung „Baumeister fertig“ (Opt-in) |
| **Tag** | 1 bis 2 Sessions | „Habe ich heute alles abgeholt?“ | **Tagesbonus** (7-Tage-Zyklus, 5 Kristalle am Tag 7), **Tagesgesuch** je Händler (+50 % Preis auf ein Tag), Nachschub der Händler, 5 Tauschbrett-Tausche, 4 tägliche Aufträge (R-QM/WD/AD/SD), Treuekiste nach 7 Tagen | **Aushang** im Camp als eine Liste „Heute“ (Abschnitt 5). Tageskontrakt (3 Stück, Seed = Datum) |
| **Woche** | 4 bis 6 Tage Spiel | „Welcher Boss ist diese Woche gesucht?“ | 5 wöchentliche Aufträge (je 2 Kristalle, höchstens 8), Karawane höchstens 20 Kristalle, Foreman kehrt wöchentlich zurück (Masterplan 12.1), Sammlungs-Boni laufen nach 10 Raids ab und lassen sich neu füllen | **Wanted-Boss der Woche** mit Variante, **Kontrakt der Woche** (Seed = ISO-Woche, bei allen Spielern gleich, also Gesprächsstoff ohne Server), Wochenziel „Camp-Versorgung“ (Abschnitt 5.3) |
| **Monat** | 4 Wochen | „Was bringt das nächste Update?“ | Kristall-Ziel: eine Treasure Chest (220) kostet etwa 4 Wochen freie Kristalle (nur grob, per Simulation prüfen) | **Monatsdrop** (neues Kapitel, neue Items, Event). Meisterschafts-Sterne, Gebäude-Meisterstufen mit 1 bis 3 Tagen Bauzeit |
| **Saison** | 8 Wochen | „Wie weit komme ich im Saisonbuch, welches Thema hat es?“ | – | **Saisonbuch** (30 Seiten, Fortschritt nur durch Spielen), Saison-Sammlung, Wanted-Boss-Zyklus, Saison-Finale im Camp (Maras Fest), Archiv |

Warum diese Staffelung hält: Jede Schleife hat einen **Abschluss** (Abschlussbericht, Aushang „alles erledigt“, Wochenbalken, Saisonbuch-Seite) und einen **offenen Faden** in der nächsten (Karawane in 2 Raids, Gebäude in 6 Stunden, Wanted-Boss bis Sonntag). Der Spieler hört an einem Abschluss auf, nicht an einer Wand, und hat beim Zurückkommen einen Grund.

**Wichtig für das Tempo:** Es gibt nur wenige echte Wartezeiten (Schmiede, Werkbank, Gebäude, Karawane). Wartezeit ist Rhythmus, keine Sperre. Der Kristall-Skip bleibt eine Bequemlichkeit (GDD) und darf nie die einzige Abkürzung sein (siehe Risiken).

## 2. Langzeit-Ziele und Endgame

Gewählt wird ein zusammenhängender Satz. Leitidee: **Die Spannung bleibt, weil der Spieler freiwillig mehr Risiko eingeht, nicht weil Zahlen wachsen.** Die Werte (Schaden, Rüstung) laufen bei der Industrial Zone in ein Plateau. Was danach zählt: Vielfalt (Präfixe, Mods, Varianten), Beherrschung (Hitze, Boss-Serien) und Gestaltung (Camp, Looks, Titel). Das hält die Wirtschaft stabil (kein Power-Creep, der alte Beute entwertet).

Markierung: **[MVP]** zum Start, **[Live 1]** erste drei Monate, **[Live 2]** danach, **[Später]** nur wenn es läuft.

### 2.1 Kontrakt-Raids mit Hitze [Live 1] (Kern des Endgames)

Ein Kontrakt ist ein normaler Raid auf einer bekannten Map mit **1 bis 3 Modifiern**, die der Spieler vor dem Raid wählt oder die Mara ihm anbietet. Jeder Modifier hat Hitze-Punkte. Die Summe ist die **Hitze** (1 bis 5 je Map). Höhere Hitze gibt bessere Würfe, nie neue Items. Hitze n+1 einer Map schaltet frei, wer Hitze n dort einmal extrahiert hat.

| Modifier | Wirkung (Platzhalter) | Hitze | Technische Grundlage |
| --- | --- | --- | --- |
| Night Run | feste Nacht, Gegner +15 % Sicht | 1 | Tag-Nacht-Zyklus (Haken „Gewichte ab Rare ×1,3“ steht in Spec 13) |
| Dust Storm | Sicht sinkt, ein Trupp mehr | 1 | `RaidDirector`-Wetter (nur Nebel) |
| Hunted | Lärm wirkt doppelt, Trupps ziehen schneller zusammen | 2 | `SquadBrain`-Lärm |
| Light Pack | nur 6 statt 8 Rucksack-Plätze, dafür Rare-Anteil höher | 1 | Rucksack-Größe aus Skill |
| Closing Gate | Extraktion schließt nach der Hälfte der Raid-Zeit | 2 | Extraktion-Timer |
| Elite Patrol | ein Elite-Trupp wandert, keine Boss-Änderung | 2 | Gegnerleben, Layout-Routine |
| Scarce | weniger Kisten, dafür höhere Seltenheit je Wurf | 1 | Loot-Patch mit `condition` |

**Belohnung nur über vorhandene Hebel**: (a) Seltenheits-Gewichte ab Rare mal `1 + 0,10 × Hitze` (Deckel 1,5, in Spec 13 gilt für Nacht schon ×1,3), (b) Münzen je Raid plus 8 % je Hitze, (c) Kontrakt-Marken (`tok_contract_mark`, Item, nicht verkäuflich) je Abschluss. Marken kauft man am Aushang gegen Kosmetik, Deko, Titel, Umschmiede-Material (Abschnitt 2.4) und Karawanen-Schnellwahl. Kalibrierung: **Hitze 3 auf Suburbs soll im Münzertrag etwa einen Raid der Industrial Zone treffen, mit höherem Risiko**, per Simulation prüfen. So wird jede Map im Endgame wieder interessant, ohne neue Karte.

**Daten-Anteil:** Modifier, Hitze-Tabelle, Belohnungsfaktoren, Marken-Shop sind Pack-Daten. **Code-Anteil:** `ContractRules` (reine Logik), Hitze-Auswahl im Raid-Fenster, ein Hook je Modifier-Typ. Neue Modifier, die einen vorhandenen Typ nutzen, sind reine Daten.

### 2.2 Boss-Jagd mit Varianten [Live 1]

Es gibt drei Bosse (Warlord, Captain, Foreman), erster Sieg gibt die Trophäe sicher, danach 25 % und Unikate 5 % (Spec 18). Das wird nach dem ersten Sieg schnell langweilig. Darum:

- **Wanted der Woche:** ein Boss, Seed = ISO-Woche. Er kommt in einer **Variante** (Daten: Gegnerausrüstung, Trupp, ein Modifier): Standard, *Plated* (mehr Rüstung, langsamer), *Night Hunt* (nur nachts, mehr Salven), *Overseen* (zusätzlicher Elite-Trupp). Varianten benutzen nur vorhandene Gegner-Bausteine.
- **Beute der Variante:** gleiche Tabellen, aber die Unikat-Chance von 5 % auf 7 % für die gesuchte Variante in dieser Woche (Platzhalter). Dazu ein **Skin-Pfad** als Kosmetik: Trophäen-Waffenlook („Gilded“, „Burnt“), der nur den Look ändert.
- **Boss-Meisterschaft:** Siege je Boss und Variante zählen. Stufen 1, 5, 15, 40 (Titel, Camp-Trophäe, Skin). Keine Werte.
- Trophy Hall (vorhandene Sammlung) bleibt die große Senke für Trophäen.

### 2.3 Meisterschaft: Händler, Gebäude, Codex [Live 1 bis Live 2]

**Händler-Meisterschaft („Stammkunde“).** Nach Rang 4 (Weapon Dealer 5) zählen lebenslang Abgaben und Käufe als Punkte, 5 Sterne je Händler. Rabatte wachsen **nicht** weiter (Invariante 1 der Spec bleibt: Kaufpreis ≥ 1,6× Verkaufswert). Stattdessen: Stern 1 ein zusätzlicher Tagesauftrag, Stern 2 ein **Spezialbestand** (3 Plätze, rotiert wöchentlich mit Seed, nur Katalog-Items, Preis nach den normalen Regeln), Stern 3 ein Titel und Kosmetik (Dealer’s Apron, Medic Armband laut Masterplan 14.5), Stern 4 eine Vertrauens-Szene (Dialog, Lore), Stern 5 eine Camp-Dekoration. Das gibt Händlern eine Bindung jenseits der Rang-Quests.

**Gebäude-Meisterschaft.** Das GDD sagt: „Der Ausbau bleibt bewusst offen.“ Level 1 bis 5 sind MVP. **Level 6 bis 8 („Meister“)** brauchen eine **Meisterprobe** (zum Beispiel in der Waffenschmiede 20 Teile aus Rare oder besser gebaut, Boss-Trophäe abgegeben), Bauzeit 24, 48, 72 Stunden und Material aus Komponenten (die Werkbank-Kette, Spec 6). Nutzen ohne Werte-Inflation: zusätzliche Schmiede-Warteschlange, Zerlegen +10 %, **Umschmieden** (Abschnitt 2.4) ab Meister 7, Camp-Optik ändert sich (Rauch, Schild, Schornstein). Der Kristall-Skip bleibt, kostet aber nach Stunde (progressiv) und ist ab Meisterstufe gedeckelt auf einen Skip je Tag, damit er kein Pflichtkauf wird.

**Codex („Fundbuch“).** Jedes Item, jede Map, jeder Gegner und jede Variante, die der Spieler einmal gefunden oder besiegt hat, wird eingetragen (nur Merk-Liste in `SaveData`, nichts verbraucht). Die **Sammlungen der Spec 12** sind verbrauchend und zeitlich; der Codex ist dauerhaft und kostenlos, nur Vervollständigen. Belohnung: Titel und Kosmetik pro Seite (Wertsachen, Waffen, Tauschwaren, Boss, Map). 240 Katalog-Items sind ein natürliches Langzeitziel, besonders mit Präfixen (W13) als Zusatzspalte („Gefunden mit Präfix: …“).

### 2.4 Umschmieden und Präfixe als Endgame-Senke [Live 2]

Spec W13 bringt Präfixe, die beim Fund gewürfelt und am Item gespeichert werden. Im Endgame sucht man nicht „Rail Gun“, sondern „Rail Gun mit dem Präfix, das zu meinem Spielstil passt“. Dafür **Umschmieden** in der Meister-Waffenschmiede: ein Präfix neu würfeln gegen Komponenten, Coins und Marken. Das ist eine saubere **Senke für Komponenten und Coins**, die sonst im Endgame überlaufen (Lager voller Power Cores). Regel: Umschmieden würfelt nur unter gleichwertigen Präfixen, kein Aufstieg in der Seltenheit. Kein Power-Creep, aber ein Grund, weiter zu raiden.

### 2.5 Camp-Wohlstand und Gestaltung [Live 1]

Das Camp wächst sichtbar (Abschnitt 5). Kosmetik ist die größte freiwillige Senke und bleibt ohne Werte: Looks (Tailor), Camp-Deko, Titel, Waffen-Skins, Stempelrahmen im Profil. Das Basis-System (freie Platzierung, Raster, Layout im Spielstand) ist dafür schon da.

### 2.6 Zweiter Lauf („Neuer Läufer“) [Später, Entscheidung offen]

Es gibt 4 Enden pro Spielstand (Masterplan 10.6). Ein **freiwilliger Neustart** nach dem Ende gibt Wiederspielwert, ohne Wipe-Druck: Quests, Händler-Rang, Gebäude, Lager und Coins starten neu, **bleiben** dagegen Titel, Kosmetik, Codex, Meisterschafts-Sterne und ein **Erbstück** (ein Katalog-Item, einmal wählbar). Der zweite Lauf muss ein *anderes* Ende wählen, um das Ende-Abzeichen zu bekommen (bei allen vier Enden: Titel „Dustline Legend“). Für die Wirtschaft ist das unkritisch, weil Coins, Lager und Rang neu anfangen. Empfehlung: erst bauen, wenn Saisons und Meisterschaft laufen, weil das dann mehr von Spielern bekommt als vom reinen Neustart. **Entscheidung Orhan: ja/nein.**

### 2.7 Was ausdrücklich nicht kommt

- Kein PvP, keine Ranglisten, kein Matchmaking (Offline-PvE, GDD).
- Kein hartes Prestige mit Verlust von Items und Gebäuden (Spieler kündigt sonst).
- Keine Stats-Skalierung nach oben (kein Level-Cap über 50, `PlayerProfile.MaxLevel`). Der Skillbaum bleibt mit 12 Skills × 5 Stufen bei einem Gesamtpunkte-Plateau; mehr Spieler-XP kommt nicht dazu. Vorschlag: nach Level 50 sammelt XP „Meister-Punkte“, die nur Titel und Looks freischalten.

## 3. Modulare Content-Architektur

### 3.1 Ist-Stand: was schon Daten ist und was nicht

| Bereich | Heute | Folgerung |
| --- | --- | --- |
| Items, Loot-Tabellen, Container, Händler-Bestand, Gebäude, Kosmetik | ScriptableObjects in `Assets/_Project/ScriptableObjects` (Items, LootTables, Containers, Trading, Base, Cosmetics), von Editor-Buildern erzeugt | gute Basis |
| Wirtschafts-Items, Deals, Loot-Anteile, Trophäen | Quelldaten in `tools/economy/data*.js`, `gen-cs.js` erzeugt `EconomyContent.cs`, `Build Economy Content` baut Assets, `validate.js` und `EconomyChecks` prüfen Invarianten | **Vorbild für Packs** |
| Quests und Händler-Ränge | `TraderRanks.cs` mit `QuestKind`, Quests hängen im Händler-Asset | Story-Quests aus dem Masterplan (Kapitel 13) sind als JSON geplant, Code fehlt |
| Maps | `RaidMaps.All` ist **Code** (statisches Array mit Szene), Industrial als „Coming soon“ | → Daten |
| Crates (Kristall-Truhen) | `Crates.All` ist **Code** (statisches Array), `Odds()` zeigt Chancen | → Daten, siehe Risiken |
| Tagesbonus | `DailyBonus` mit festen Formeln, nutzt `DateTime.UtcNow` | → Tabelle, Tageswechsel prüfen |
| Spielstand | `SaveData` mit `CurrentVersion = 1`, Regel „nur Felder mit Standardwert ergänzen oder Version erhöhen und migrieren“, `SaveService.Migrate` leer | tragfähig, braucht Pack-Fortschritt und Weltzustand |
| Zeit | Echtzeit nur im Crafting (`startAt`/`readyAt` als long) und beim Tagesbonus | eine zentrale Uhr fehlt (`LiveClock`, Abschnitt 3.5) |
| Texte | alles englisch im Code, kein Localization-Paket im `manifest.json` | eigene Textschlüssel-Datei (Abschnitt 3.2) |
| JSON | `JsonUtility` für den Spielstand, kein Newtonsoft-Paket | Schema so entwerfen, dass `JsonUtility` es lesen kann (keine Dictionaries, keine Mischtypen) |

### 3.2 Pack-Schema

Ein Pack ist ein Ordner `content/packs/<id>/` mit `pack.json` und optional Strings und Assets. **Alle** Inhalte jenseits des Basisspiels sind Packs, auch der Launch-Inhalt später (MVP-Inhalt bleibt, wo er ist, bis er einmal migriert wird).

Pack-Arten (Feld `kind`):

| `kind` | Enthält | Braucht App-Update? |
| --- | --- | --- |
| `event` | Zeitfenster, Modifier, Quests, Shop mit Event-Marken, Tuning (z. B. Tagesgesuch +75 %), Kosmetik | nein, wenn nur Katalog-Items, vorhandene Kosmetik und vorhandene Quest-Arten |
| `season` | Event plus Saisonbuch, Saison-Sammlung, Wanted-Zyklus, Karawanen-Zusatz | nein bis auf neue Kosmetik-Assets |
| `itempack` | Items, Rezepte, Deals, Loot-Patches, Icons und Modelle | ja (Art), bei geliehenen Platzhalter-Icons nein |
| `questpack` | Quests, Dialoge, Flags, Texte | nein, wenn die Quest-Arten schon da sind |
| `trader` | Händler, Gebäude, Bestand, Ränge, Questline, Dialoge | ja (Gebäude, Figur, Stand) |
| `map` | Karte, Szene, Gegner-Layout, Loot-Patches, Quests, Boss | ja, immer |
| `tuning` | nur Zahlen (Preise, Gewichte, Limits, Zeitpläne) | nein |

Aufbau von `pack.json` (Auszug, `JsonUtility`-tauglich: Listen von Strukturen, `type` als Text):

```json
{
  "schema": 1,
  "id": "pk.ev.scrap-week",
  "version": "1.0.0",
  "kind": "event",
  "minApp": "0.9.0",
  "delivery": "remote",
  "name_key": "pk.ev.scrap-week.name",
  "requires": { "packs": [], "flags": [], "rank": [{ "trader": "scrap_dealer", "min": 2 }], "maps": [] },
  "window": { "start": "2027-04-12T00:00:00Z", "end": "2027-04-17T00:00:00Z", "grace_hours": 36, "archive": "rerun" },
  "budget": { "coins_in_max": 1500, "crystals_in_max": 4, "coins_sink_min": 1200, "value_in_max": 2500 },
  "tuning": [ { "key": "demand.bonus", "value": 0.75, "scope": "scrap_dealer" } ],
  "loot_patches": [],
  "items": [ { "id": "tok_scrap_week", "category": "Token", "rarity": 1, "value": 0, "icon": "ui_token_scrap" } ],
  "quests": [
    { "id": "R-EV-SCRAP-01", "kind": "HANDIN", "trader": "scrap_dealer",
      "objectives": [ { "item": "scrap", "count": 40 } ],
      "rewards": [ { "kind": "ITEM", "id": "tok_scrap_week", "count": 5 }, { "kind": "COINS", "value": 80 } ] }
  ],
  "shop": [ { "id": "ev.scrap.mask", "price_item": "tok_scrap_week", "price": 25, "gives": { "kind": "COSMETIC", "id": "hat_scrap_mask" } } ],
  "modifiers": [],
  "world_flags": [ { "id": "WS_EV_SCRAP_WEEK", "from_window": true } ],
  "strings": "strings.json"
}
```

Typen, die ein Pack enthalten darf (jeweils eine Liste, mit festen Feldern): `items`, `items_patch`, `loot_patches`, `containers`, `recipes`, `deals`, `collections`, `caravan_pool`, `quests`, `dialogs`, `daily_pool_add`, `shop`, `modifiers`, `boss_variants`, `maps`, `traders`, `cosmetics`, `decorations`, `titles`, `season_book`, `tuning`, `world_flags`.

**Regeln, die das Schema hart macht (Namespaces):**

- Jede ID trägt das Pack-Kürzel oder folgt dem bestehenden Schema (`Q-WD-…`, `R-…`, `EV-…`, `FLAG_…`). Kollision = Fehler.
- IDs werden nie gelöscht oder umbenannt, nur `deprecated: true` mit `replaced_by` (Masterplan 1.4: Spielstände verweisen auf IDs).
- Ein Pack darf Katalog-Items nicht verändern, nur **per Patch** (`items_patch` mit `op`: `add_tag`, `scale_weight`, `set_price_mod`) und nur innerhalb der Klemmen aus 3.4.
- Ein Pack enthält nie Code. Neue Mechanik = neuer **Typ**, den die App kennt (z. B. `modifier.type: "dust_storm"`). Pack-Daten wählen nur aus dem, was die App-Version kann (`minApp`).
- Texte stehen nur als Schlüssel im Pack (`strings.json` je Sprache). Fehlt eine Sprache, fällt die Anzeige auf Englisch zurück.

### 3.3 Laden und Gating

`ContentRegistry` (neue reine Logik, ohne Szene, testbar):

1. Beim Start liest sie die gebündelten Packs (aus dem Editor-Build erzeugte Assets, wie `Build Economy Content` es heute tut) und optional den Cache der Fernkonfiguration.
2. Sie prüft je Pack `schema`, `minApp`, `requires`, Prüfsumme (bei Remote), und merkt sich den Zustand `Hidden`, `Teaser`, `Active`, `Grace`, `Archived`.
3. Aktive Packs legen **Overlays** über den Katalog (zusätzliche Items, Loot-Gewichte, Deals, Quests). Nicht aktive Packs verändern nichts. Unbekannte IDs in einem Pack führen zum **Überspringen des Eintrags** mit Log, nie zum Absturz.
4. **Zeitfenster und Freischalt-Bedingungen** sind getrennt: ein Pack kann `window` (Datum), `unlock` (Flag, Rang, Level, Akt) oder beides haben. Zeiger und Förster sind reine `unlock`-Packs (z. B. „Akt III abgeschlossen und W10/W11 im Build“), ohne Datum.
5. Beim Raid-Start wird der Pack-Zustand **eingefroren** (`RaidContext`). Läuft ein Event im Raid ab, gilt der Raid noch zu Ende.

**Gebündelt oder Remote?** Gebündelt ist der Normalfall für alles mit Art (Items mit Icons, Karten, Händler). Remote ist die Ausnahme für **reine Daten**, die nur auf vorhandene Assets zeigen. Das prüft der Validator gegen `content/asset-index.json` (Liste aller Icon-, Modell-, Kosmetik-IDs eines Builds), damit ein Remote-Pack nie auf ein Asset zeigt, das die App nicht kennt.

### 3.4 Validierung: `tools/economy` erweitern

Die Prüfung läuft in drei Stufen, jede mit denselben Regeln:

| Stufe | Wo | Was |
| --- | --- | --- |
| 1 Pack-Schema | `tools/economy/validate-pack.js` (neu, Node, ohne Unity) | Schema, IDs eindeutig und im Namespace, alle Verweise (Item, Händler, Quest, Kosmetik, Text) existieren im Katalog oder in `requires`, Texte in jeder Sprache, `asset-index` passt |
| 2 Wirtschaft | derselbe Aufruf, nutzt `checks.js` | Katalog + Pack zusammengeführt, dann die sechs Invarianten der Spec 15, die Quest-Regeln (Masterplan 14.1: Abgabewert, 1,5×, Kapitelband), **Budget** (3.5) |
| 3 Laufzeit | `EconomyChecks` und `LiveGuards` im Spiel | Klemmen beim Laden: Preisfaktor nie unter 1,6× Verkauf, Kristalle je Woche nie über Deckel, Gewichte in [0,5; 2] |

Ablauf für Orhan: Pack schreiben, `node tools/economy/validate-pack.js content/packs/<id>` muss „OK“ enden, dann Editor-Menü `Dustline > Build Content Packs` (baut gebündelte Packs zu Assets, analog `Build Economy Content`), dann EditMode-Tests, die alle Packs im Ordner laden. Ein CI-Schritt ist optional.

**Szenario-Rechner für Packs:** `validate-pack.js --sim` lässt 1000 simulierte Spieler (nach Simulationsmodell aus `analyse-progression.md`) den Pack durchspielen und meldet Netto-Fluss an Coins, Kristallen und Itemwert. So fallen Inflationsfehler vor dem Release auf. Das Modell selbst kommt aus der Simulation der anderen Session.

### 3.5 Event-Budget: Quellen und Senken

Jeder Pack hat im Feld `budget` Grenzen, die der Validator mit Erwartungswerten (Gewicht × Wert) nachrechnet:

| Regel | Wert (Platzhalter, per Simulation prüfen) |
| --- | --- |
| Coins aus dem Event (alle Quellen) | höchstens 10 % des wöchentlichen Coin-Einkommens des Spielers der Zielstufe je Woche Laufzeit |
| Wert neuer Items aus dem Event (Verkaufswert, Erwartung) | höchstens 15 % des Wocheneinkommens |
| Kristalle je Event | höchstens 20, und die Gesamtsumme je Woche inklusive Karawane (40) und Wochenaufträge (8) bleibt unter einem App-weiten Deckel (Vorschlag 60) |
| Jede Coin- oder Itemquelle braucht eine Senke im selben Pack | Event-Shop, der die Marken (Items) gegen Kosmetik, Deko und Titel tauscht; mindestens so viel Senke wie Marken-Quelle |
| Event-Marken | Kategorie `Token`, nicht verkäuflich, nicht zerlegbar, **laufen am Ende der Gnadenfrist ab** (werden zu Coins mit kleinem Faktor, oder verschwinden) |
| Macht-Items | ein Event gibt nie neue Macht, nur Kosmetik, Marken und Bequemlichkeit (Tagesgesuch, Preis-Tag). Ausnahme: vorhandene Katalog-Items im Rahmen der Quest-Regeln |
| Preisereignisse | Marktnachrichten verändern Nachfrage (Tagesgesuch) um höchstens ±25 %, der Kaufpreis bleibt unter allen Aufschlägen ≥ 1,6× Verkaufswert |

Damit läuft jedes Event in einer festen Bilanz, und die Inflation bleibt kontrollierbar. Die Event-Marken bleiben Items statt einer dritten Währung, passend zu Orhans Entscheidung „nur Coins und Kristalle“. **Entscheidung Orhan: Marken als Items okay?** (Empfehlung: ja.)

### 3.6 Zeitgesteuerte Events offline

`LiveClock` (neu) ist die einzige Zeitquelle für Events, Tagesbonus, Tagesaufträge, Wanted-Boss und Nachschub:

- **Hochwassermarke:** Der Spielstand speichert `lastSeenUtc` (größte jemals gesehene Zeit). `LiveClock.Now = max(Geräteuhr, lastSeenUtc)`. Wird die Uhr zurückgestellt, bleibt die Zeit stehen: Event-Fenster, Tagesbonus und Wanted bleiben, wie sie sind, ein Hinweis erscheint („Uhr wurde zurückgestellt“). Nichts geht verloren, aber auch nichts wird doppelt geöffnet.
- **Laufzeit-Sprung:** Während einer Sitzung vergleicht `LiveClock` die Geräteuhr mit einer monotonen Uhr (`Stopwatch`). Springt die Geräteuhr um mehr als 2 Minuten, gilt der monotone Wert bis zum nächsten Start.
- **Tageswechsel:** feste Uhrzeit **04:00 lokal** statt UTC-Mitternacht (die heutige Logik `DailyBonus.DayNumber` wechselt in Deutschland um 01:00 oder 02:00 Uhr, mitten in der Abendsession). Kleine Änderung, spürbarer Effekt.
- **Gnadenfrist (`grace_hours`, Standard 36):** Nach `end` dürfen angefangene Event-Ziele noch abgegeben und Belohnungen abgeholt werden. **Neue Fortschrittspunkte** zählen nach `end` nicht mehr. Vor `start` gibt es keine Gnade.
- **Vorwärtssprung:** Wer die Uhr vorstellt, öffnet nur Türen (Event früher, Tageswechsel früher, Timer fertig). Weil Event-Belohnungen am **Spielfortschritt** hängen (Raids, Abgaben) und höchstens einmal je Tag und Auftrag zählen, gewinnt er nichts, was er nicht auch durch Warten bekäme. Timer (Schmiede, Gebäude) sind die einzige Ausnahme, und dort ist es Orhans Entscheidung, wie weit er das schützt: Offline gilt als „Singleplayer, Schummeln schadet nur dem Schummler“. Geschützt wird nur, was Geld bedeutet: Kristall-Käufe laufen über Store-Belege, nicht über die Uhr.
- **Optionaler Ankerpunkt:** Wenn die Fernkonfiguration (3.8) erreichbar ist, liefert der HTTP-Kopf `Date` eine „vertrauenswürdige“ Zeit. Weicht die Geräteuhr um mehr als 24 Stunden ab, nutzt `LiveClock` für Event-Fenster die vertrauenswürdige Zeit. Offline-First bleibt: ohne Netz gilt die Hochwassermarke.
- **Archiv statt FOMO:** Ein Event-Pack mit `archive: "rerun"` kommt nach 2 bis 3 Saisons in der **Wiederkehr** im Aushang zurück (gleiches Ziel, Belohnung als Variante). Nichts „Verpasstes“ ist für immer weg. Das passt zu einem Offline-Spiel ohne soziale Vergleiche und senkt den Druck.

### 3.7 Versionierung und Spielstand-Migration

- **`SaveData.CurrentVersion` 2** beim ersten Pack-Release, danach nur noch bei Strukturänderung. Alles Neue ist ein Feld mit Standardwert (Regel aus `SaveData.cs`).
- Neue Blöcke (Listen aus Schlüssel/Wert-Strukturen statt Dictionaries, wegen `JsonUtility`):

| Block | Inhalt |
| --- | --- |
| `liveOps` | `lastSeenUtc`, `seasonId`, `weekSeed`, geplante lokale Benachrichtigungen |
| `packs` | je Pack: `id`, `version`, `state`, Zähler (`counters`), abgeholte Belohnungen (`claimed`) |
| `worldFlags` | Liste von `FLAG_…`-Texten, optional mit Gültigkeitsende |
| `mastery` | Händler-Punkte und Sterne, Gebäude-Meisterproben, Boss-Siege je Variante, Hitze-Stufen je Map |
| `codex` | gefundene Item-IDs, Map-IDs, Gegner-IDs, Varianten |
| `campProsperity` | Wohlstand-Zähler (Zahl) |

- **Packdaten stehen nie im Spielstand**, nur Fortschritt unter der Pack-ID. Wird ein Pack aus der App entfernt, bleibt der Fortschritt als „verwaist“ liegen und wird ignoriert, bis das Pack wiederkommt.
- **Pack-Version nach Semver:** Patch = Texte und Zahlen, Minor = neue Einträge, Major = braucht ein `migrate`-Skript (Datei im Pack, nur Typen wie `rename_id`, `move_counter`, `grant_compensation`). Entfernte Items werden über `replaced_by` ersetzt oder mit dem Verkaufswert in Coins abgegolten (Tombstones), nie still gelöscht.
- **Test:** `SaveMigrationTests` lädt je eine gespeicherte Datei pro Versionsstand aus `Tests/Fixtures` und prüft, dass sie fehlerfrei auf `CurrentVersion` kommt.

### 3.8 Fernkonfiguration (optional, offline-first)

Eine statische Datei auf einem beliebigen Webspace (GitHub Pages, Cloudflare R2, eigener Server), ohne Konto, ohne Spielerdaten.

```json
{ "schema": 1, "generated": "2027-03-01T08:00:00Z",
  "disabled": ["pk.ev.broken-one"],
  "caps": { "crystals_per_week": 60 },
  "packs": [ { "id": "pk.ev.scrap-week", "url": "packs/scrap-week.json", "sha256": "…", "minApp": "0.9.0",
               "window": { "start": "…", "end": "…" }, "enabled": true } ],
  "tuning": [ { "key": "daily.coins.base", "value": 50 } ] }
```

- Die App ruft die Datei beim Start asynchron ab (Timeout 3 s, `ETag`), legt sie in `persistentDataPath` ab und nutzt sie nur, wenn Schema, `minApp` und Prüfsumme stimmen. Ohne Netz, bei Fehler oder ungültiger Datei: eingebettete Standardwerte. Das Spiel hängt nie an dieser Datei.
- **Notbremse:** `disabled` schaltet ein fehlerhaftes Pack ab, `caps` überschreibt Deckel (Kristalle je Woche). Beide wirken nur „restriktiv“: Die Fernkonfiguration kann **abschalten und dämpfen**, aber nur innerhalb der eingebauten Klemmen (`LiveGuards`) **erhöhen**.
- Es werden nur reine Daten-Packs geladen (3.3). Neue Szenen, Icons oder Mechaniken brauchen ein App-Update. Die Konfiguration verhindert, dass ein falscher Wert Spielern die Wirtschaft sprengt, weil Klemmen und Validator immer gelten.
- Datenschutz: Die Anfrage enthält keine Spieler-ID. Das Hosting zählt höchstens Zugriffe.
- Später optional: Signatur (Ed25519) über die Manifest-Datei. Für den Anfang genügen HTTPS und `sha256`, weil Pack-JSON keinen Code enthält und `LiveGuards` das Schlimmste klemmen.

## 4. 12-Monats-Content-Plan

Annahme: Launch mit Valeria, Suburbs, den vier Händlern und W3 bis W7 der Wirtschaft (Werkbank, Händler 2.0, Tauschbrett, Karawane, Sammlungen) und den Quest-Systemen Q1/Q2. M0 ist der Launch. Ein Solo-Entwickler schafft pro Monat **einen Monatsdrop** und **ein kleines Daten-Event**, in dieser Reihenfolge: erst Daten und Code ohne Art, dann Art in Paketen. Gemini-Icons macht Orhan, 3D-Modelle laufen über die Blender-Pipeline (`tools/blender`), Szenen im Unity-Editor.

Aufwand: **S** unter einem Tag, **M** 1 bis 3 Tage, **L** mehr als 3 Tage, in Spalten für Art (Orhan mit Gemini bzw. Blender), Code (Unity), Daten (JSON/Quests/Texte).

| Monat | Drop | Event | Händler / Karte | Saison | Art | Code | Daten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **M0 Launch** | Kern, Aushang, Tages- und Wochenaufträge (Q5) | EV-03 Maras Fest (2 Tage, Deko) | – | – | S | L (Q1, Q2, W3 bis W7) | L |
| **M1** | Pack-System, `LiveClock`, `SaveData` v2 | EV-02 Altmetall-Woche (5 Tage) als erstes reines Daten-Event | – | – | S | M | S |
| **M2** | **Industrial Zone** (Karte 3, Foreman, Akt IV und V, `Q-WD-05`) | Eröffnungswoche (Tagesgesuch +25 %) | Karte 3 | **Saison 1 „Staubwinter“** beginnt | L (Karte, Foreman, Icons) | L (Karte) | M (9 Quests) |
| **M3** | **Kontrakte und Hitze** (Abschnitt 2.1) | EV-01 Dunkle Woche (Nacht-Raids, 7 Tage) | – | Saisonbuch Seite 1 bis 15 | S | L (`ContractRules`, Modifier) | M |
| **M4** | **Wanted-Boss** mit 3 Varianten | Boss-Woche (Warlord Plated) | – | Saisonbuch Seite 16 bis 30, Finale im Camp | M (Skins) | M | S |
| **M5** | **Händler-Meisterschaft** (Sterne, Spezialbestand) | Märkte-Woche (Preisereignisse) | – | **Saison 2 „Funkstille“**: Funk-Signal, Vorbereitung auf Zeiger | M | M | M |
| **M6** | **Händler „Zeiger“** (nur Funk, Schlüssel, Stash-Karten, Mods; 20 Quests) | Zeiger-Eröffnungswoche | Händler | Saison 2 | L (Figur, Icons, Funkgerät) | M (W10 und W11 müssen stehen) | L (20 Quests) |
| **M7** | **Gebäude-Meisterschaft** (Level 6 bis 8), Umschmieden (nach W13) | Schmiede-Woche | – | Saison 2 Finale | M | M | M |
| **M8** | **Item-Pack „Gunsmith II“** (Armbrust-, Energie-, Schrotflinten-Varianten, 5 Mods, 10 Rezepte) | Waffenschau (Sammlung) | – | **Saison 3 „Jagdzeit“** | L (10 bis 20 Icons und Modelle) | S | M |
| **M9** | **Händler „Förster“** (Fallen, Ghillie, Armbrust-Munition; 5 Quests) | Jagd-Woche (Fallen) | Händler | Saison 3 | M | M (W12 Fallen) | M |
| **M10** | **Karte 4** (Arbeitstitel „Tungelheim Depot“, Rail-Gleisanlage) *oder* **Zweiter Lauf** | Saison-Finale | Karte 4 | Saison 3 Finale | L | L | M |
| **M11** | Codex-Erweiterung, Saison-Sammlung 3 | Winter-Event (Camp) | – | **Saison 4 „Dustline“** (Rückblick, Archiv) | M | S | M |
| **M12** | **Jahres-Bilanz** („Dein Jahr in der Dustline“: Statistik im Camp) | Jahres-Fest (EV, Wiederkehr der besten Events) | – | Saison 4 Finale | S | S | S |

Anmerkungen zum Plan:

- Der **Takt** ist: ungerade Monate Daten und Meisterschaft, gerade Monate Inhalte mit Art. So wechselt Aufwand und Spieler sehen jede Woche etwas Neues.
- Der Plan hängt von Systemen aus der Wirtschafts-Spec ab (W10 Mods, W11 Schlüssel, W12 Fallen, W13 Präfixe, Q1 Quest-Kern). Zeiger und Förster sind ausdrücklich freischaltbar und kommen erst, wenn diese Systeme im Build stehen (Masterplan 3.4).
- Die Industrial Zone ist der **größte Einzelposten** (Karte plus Boss plus 9 Quests plus Icons). Sie kommt früh, weil die Endgame-Hitzestufen und die Saisons auf ihrer Beute aufsetzen (Spec 13: 700 bis 1500 Münzen je Raid).
- **M10 Entscheidung:** Karte 4 ist die teuerste Option. Billiger und wirkungsvoller sind **Karten-Varianten** (Valeria bei Staubsturm, Suburbs nachts mit anderem Loot-Patch), die über Kontrakte kommen. Karte 4 nur, wenn die Varianten den Reiz nicht mehr tragen.
- Saison-Namen halten sich an die vorhandene Welt (Staub, Funk, Jagd). Neue Fraktionen sind nicht vorgesehen (Masterplan 2.2). Wer sich ein „Nietenkopf-Rätsel“ als Saison-Thema wünscht, nutzt die drei Depeschen als Anfang (Masterplan 12.3): zwölf weitere Depeschen als sammelbare Lore-Fundstücke, die nur Text und Codex sind. **Entscheidung Orhan** über Thema und Ton.

### 4.1 Aufwand pro Drop (typisch)

| Drop-Art | Orhan / Gemini (Art) | Blender (3D) | Code (Unity) | Daten |
| --- | --- | --- | --- | --- |
| Daten-Event (EV-02-Typ) | 1 Token-Icon, 1 Kosmetik-Icon | selten | nichts (nach M1) | 1 Pack-Datei, 8 Textschlüssel |
| Saison | 6 bis 10 Icons, Saisonbuch-Rahmen | 1 bis 2 Deko-Modelle | nichts, wenn Saisonbuch-Code steht | 1 Pack, 30 Buchseiten, 1 Sammlung, Karawanen-Zusatz |
| Item-Pack (10 Items) | 10 Icons | 3 bis 6 Waffen- oder Gegenstandsmodelle | nichts, bei neuer Mod-Art Code | Items, Rezepte, Deals, Loot-Patches |
| Händler (Zeiger/Förster) | Porträt, 10 bis 20 Icons | Stand, Funkgerät | Gebäude-Eintrag, Dialogfenster-Hook | Ränge, Bestand, 5 bis 20 Quests, Dialoge, Strings |
| Karte | Karten-Icon, Boss-Icons | Props, Gebäude (Pipeline) | Szene, Gegnerlayout, Minimap-Bake | Loot-Patches, 5 bis 9 Quests, Boss-Tabelle |
| Kontrakt-Modifier (neuer Typ) | 1 Icon | – | 1 Hook im Raid | 1 Datenzeile |

## 5. Immersion: Wirtschaft, Quests und Welt greifen ineinander

Die Welt ist klein und stimmig: Camp, Mara, vier Händler, Raider und drei Bosse, die von Befehlsblättern des „Nietenkopf“ geführt werden. Immersion entsteht, wenn **alles, was der Spieler tut, sichtbar etwas verändert** und wenn Zahlen eine Erklärung in der Welt haben.

### 5.1 Weltzustand (`WorldState`)

Ein kleines Modul liest Spielstand und Uhr und liefert dem Rest des Spiels **abgeleitete Zustände** (nur lesen, nie von UI schreiben):

| Art | Präfix | Quelle | Beispiele |
| --- | --- | --- | --- |
| Gespeicherte Flags | `FLAG_` (Masterplan 2.5) | Quest-Entscheidungen | `FLAG_QM_VERGEBEN`, `FLAG_AD_TOR_LAUT`, `FLAG_END_WD` |
| Abgeleitet (nicht gespeichert) | `WS_` | berechnet aus Spielstand, Uhr, Packs | `WS_CAMP_TIER` (0 bis 4 aus Wohlstand), `WS_ACT` (aus Hauptstory), `WS_BOSS_ALIVE_<id>` (Wochenzyklus), `WS_EV_<id>` (Zeitfenster), `WS_NIGHT_RAIDS_STREAK` |

Dialoge, Kosmetik-Schalter, Loot-Patches und Quest-Verfügbarkeit fragen nur dieses Modul. So kommt ein neues Event ohne Eingriff in Dialogcode aus: Es setzt ein `WS_EV_…`, und die Dialogtabelle des Händlers enthält schon die Zeile dafür.

Nötig dafür: ein **Flag-Verzeichnis** (`content/flags.json`), in dem jedes Flag mit Besitzer, Zweck und Lebenszeit steht, damit sich die Flags nicht vermehren und niemand ein Flag doppelt vergibt (neue Quests tragen es ein, der Validator prüft es).

### 5.2 Händler reagieren

Dialogzeilen („Barks“) sind Daten mit Bedingungen: `{flag, min_rank, min_mastery, event, map_last, died_last_raid, time_of_day}`. Beispiele (deutsche Entwürfe, im Spiel englisch):

- Weapon Dealer, nachdem der Spieler dreimal in Folge gestorben ist: „Sparst du an der Munition? Ich geb dir was auf Kredit, aber dann kommst du lebend wieder.“ (Auslöser `died_last_raid` mal 3, belohnt kein Geld, nur Ton).
- Scrap Dealer in der Altmetall-Woche: „Alles, was klappert, zählt doppelt, Kindchen.“ (Auslöser `WS_EV_SCRAP_WEEK`, passend zum +75 % Tagesgesuch.)
- Quartermaster nach dem Ende `FLAG_END_QM`: ruhiger Ton, Lazarett-Zelt im Camp.
- Alle vier bei Stern 5: ein Satz über den Läufer, der anderes bedeutet als vorher.

**Marktnachrichten:** Jede Preisänderung (Tagesgesuch, Preisereignis) hat eine **Erklärung als Satz** („Die Karawane hat gestern zwei Wagen verloren, Treibstoff ist knapp“), die im Händlerfenster neben dem Preis steht. Das ist das stärkste Immersionsmittel pro Aufwand: die Wirtschaft *erzählt* sich selbst. Dem Spieler wird damit auch klar, *warum* heute der Verkauf von `Fuel` lohnt.

### 5.3 Camp-Wohlstand: eine Senke mit Geschichte

Das Camp wächst, weil Läufer es versorgen. **Camp-Versorgung** ist ein wöchentliches Ziel am Aushang (Quest-Art `HANDIN`, schon vorhanden): Ein Katalog-Tag wird verlangt („Medizin“, „Treibstoff“, „Haushalt“), der Spieler gibt ab, ein Balken füllt sich, `campProsperity` wächst (dauerhaft, nie sinkend). Die **Belohnung ist das Camp selbst:**

| Camp-Stufe (`WS_CAMP_TIER`) | Sichtbar | Spielerisch |
| --- | --- | --- |
| 0 | Anfangslager (heute) | – |
| 1 | mehr Zelte, ein zweites Lagerfeuer, 2 Läufer als Idle-NPCs | 3. Spezialbestand-Platz möglich |
| 2 | Wäscheleine, Fahnen am Händlerstand, 5 Idle-NPCs | 2. Baumeister gegen Wohlstand statt Kristalle (**ein Weg ohne Geld, GDD „Baumeister“-Frage**) |
| 3 | Beleuchtung, Zaun mit Wache, Tiere | Händlerfenster-Nachrichten häufiger |
| 4 | Eigener Platz für das gewählte Ende (Lazarett, Banner, Wachturm, Karawanenplatz laut Masterplan 10.6) | Titel |

Das gibt überschüssigen Items (Tauschwaren, Medizin) einen **Zweck jenseits von Münzen** und senkt Inflationsdruck. Der Baumeister-Weg ohne Kristalle ist zugleich ein Beitrag zur Fairness. Das Camp-Wachstum nutzt die vorhandene Basis-Platzierung und die Idle-NPCs aus `CampLife`.

### 5.4 Der Aushang: eine Oberfläche für alles Lebendige

Ein diegetisches **Schwarzes Brett** im Camp (nahe Mara, Funkgerät daneben). Es ist die einzige Stelle für Events, Saisons, Tagesaufträge, Wanted, Kontrakte, Marktnachrichten, Funksprüche und die Versorgungs-Balken. Jeder Pack liefert **Karten** (Titel, Bild, Zeitrest, Fortschritt, Einsprung „Zum Auftrag“). Ohne Code kommt jede neue Art Inhalt dazu, weil die Karte aus Pack-Daten gebaut wird. Das ersetzt Pop-ups und hält die Bedienung klein. Bei mehr als 3 offenen Karten sortiert es nach „bald weg“.

Funksprüche (Zeiger, später Förster) sind Dialogzeilen am Funkgerät: Der Spieler hört sie im Camp, auch bevor die Händler sich freischalten. Das ist der **Teaser** für `unlock`-Packs: Zeiger funkt in Saison 2, bevor er einzieht.

### 5.5 Lore innerhalb des Vorhandenen

- Keine neuen Fraktionen. Neue Gegnervarianten entstehen aus Ausrüstung, Trupp und Nachtverhalten.
- Neue Questlines hängen an vorhandene Figuren (Mara, die vier Händler, später Zeiger und Förster) oder an die drei Depeschen (Nietenkopf-Stempel als roter Faden).
- Tonfall bleibt „ernst“ (GDD). Events sind keine Spaßfeste mit Quatsch, sondern das Camp, das trotzdem Fest macht („Maras Fest“, `EV-03`).
- Ein Ende pro Spielstand, aber die Camp-Stufe 4 und die Titel zeigen es dauerhaft. Beim Zweiten Lauf bleibt das alte Ende als Titel.

## 6. Risiken

### 6.1 Monetarisierung (nur grob) und Fairness

- GDD: Free-to-Play mit Kristallen, „nie pay-to-win“. Kristalle sind kostenlos erspielbar (Quests, Bosse, Tagesbonus 5, Karawane bis 40 je Woche, Wochenaufträge bis 8), Kauf möglich.
- **Konfliktstelle:** `Crates.All` enthält Legendary-Waffen (Dustline AR, Rail Gun), Warlord Plate und Münzen-Treffer bis 9000. Sobald Kristalle für Geld verkauft werden, sind das **zufällige Pay-to-Win-Kisten** (und je nach Land Glücksspiel-Regeln, Chancenanzeige ist da). Empfehlung: Kisten, die man mit gekauften Kristallen öffnen kann, enthalten nur Kosmetik, Deko, Marken und Rohstoffe; Waffen und Rüstung aus Kisten entfallen oder gelten nur als **Look** (Skin). Das erhält den Reiz, nimmt aber den Kern des Risikos. **Entscheidung Orhan.**
- Zeit-Skip für Kristalle bleibt, solange die Wartezeiten kurz sind (Schmiede Minuten bis Stunden) und der Wohlstands-Weg (5.3) für den zweiten Baumeister gratis ist. Meister-Gebäude (24 bis 72 Stunden) bekommen einen Skip-Deckel pro Tag.
- Das Saisonbuch hat **eine** Spur für alle (Fortschritt nur durch Spielen). Eine optionale bezahlte Spur darf nur Kosmetik enthalten. Keine Zeit-Boosts, keine Verlustschutz-Pakete mit realen Euros, die den Tod entschärfen (die Versicherung ist schon eine Kristallsenke, Preis so setzen, dass sie nicht zum Kauf-Zwang wird).
- Keine Werbung im Raid, optional belohnte Werbung nur außerhalb (später).
- Alle Chancen sind sichtbar (`Crates.Odds()` existiert, bleibt Pflicht). Eine „Garantie“ („nach N Kisten sicher Epic“) schützt vor Frust und ist auch ein Store-Argument.
- Der Kristall-Kauf kommt **erst**, wenn die Wirtschaft in der Simulation und im Test stabil ist. Empfehlung: nicht zum Launch, sondern nach M3.

### 6.2 Inflation und Balance

- Coin-Spitzen in Kisten (5000 bis 9000 in Kristall-Truhen) gegen 700 bis 1500 je Raid in der Industrial Zone: **per Simulation prüfen**, ob eine Treasure Chest die Wirtschaft verschiebt. Event-Budgets (3.5) und Wohlstand (5.3) senken den Druck.
- Hitze: zu hohe Boni machen die leichte Map im Endgame zur besten Farm. Kalibrierung gegen die Industrial-Rate und ein Deckel (`1,5×`).
- Zu viele Zeitgeber ergeben Benachrichtigungs-Stress. Regel: höchstens 3 Benachrichtigungen, nur Opt-in, nie zwischen 22 und 08 Uhr.

### 6.3 Technik und Projekt

- **Zwei Quellen der Wahrheit:** Node (`data.js`) und Unity-Assets. Regel bleibt: Daten zuerst, Generator, dann Builder. Packs gehören in dieselbe Kette, nicht daneben.
- **Remote-Pack mit falscher Zahl:** abgesichert durch Validator, Klemmen und `disabled` (3.8).
- **Solo-Aufwand:** ein Monatsdrop plus ein Event ist die Obergrenze. Wenn die Qualität sinkt, lieber ein Event auslassen, nicht die Saison.
- **Spielstand-Bruch:** jede Änderung am Spielstand mit Fixture-Test (3.7).
- **GDD-Widerspruch:** „4 bis 6 Stunden Durchspielen“ im GDD und ein Masterplan mit 90 Quests passen nicht zusammen. Vor dem Launch die Spielzeit realistisch schätzen (Simulation), sonst setzt das Marketing falsche Erwartungen.
- **Fehlende Kategorien:** `Token` ist neu (Enum-Wert ans Ende, wie `Quest = 8`, Vorschlag `Token = 9`).
- **Verteilte Zeitbasis:** Tagesbonus nutzt UTC, Crafting `long`-Zeitstempel. Beide auf `LiveClock` umstellen, sonst hat das Spiel zwei Uhren.
- **Flag-Wildwuchs:** Verzeichnis (5.1) und Validator.
- **Performance auf Handy:** Modifier (Sturm, Nachtlicht) müssen im Handy-Budget der Raid-Specs bleiben.

## 7. Umsetzungs-Roadmap (priorisiert)

Größen: **S** unter einem Tag, **M** 1 bis 3 Tage, **L** mehr als 3 Tage. Spalte „Typ“: **Daten** (nur JSON, Tabellen, Quests, Texte), **Code** (Unity-C#), **Tools** (Node), **Art**.

| Prio | Paket | Größe | Typ | Abhängig von |
| --- | --- | --- | --- | --- |
| 1 | `LiveClock` (Hochwassermarke, 04:00-Wechsel), Umstellung von `DailyBonus` und Crafting | S | Code | – |
| 2 | `SaveData` v2 (`liveOps`, `packs`, `worldFlags`, `mastery`, `codex`, `campProsperity`) mit Migration und Fixture-Tests | M | Code | – |
| 3 | `ContentRegistry` und Pack-Loader für gebündelte Packs, Menü `Build Content Packs`, Pack-Zustände | L | Code | 2 |
| 4 | `validate-pack.js` (Schema, Verweise, Invarianten, Budget, Strings) und `asset-index.json` | M | Tools | 3 (Schema fest) |
| 5 | `Crates.All`, `RaidMaps.All`, `DailyBonus`-Tabelle in Daten umwandeln | M | Code und Daten | 3 |
| 6 | **Aushang** (UI, Karten aus Pack-Daten) | M | Code (UI) | 3 |
| 7 | Tages- und Wochenaufträge, Tagesgesuch, Nachschub als Pack-Typ (Q5, W4 laut Spec) | L | Code und Daten | 1, 3 |
| 8 | Abschlussbericht im Raid mit „Nächstes Ziel“-Chips | M | Code (UI) | 6 |
| 9 | Event-Laufzeit: Zeitfenster, Marken (`Token`), Shop, Preisereignisse, Budget-Laufzeitklemmen (`LiveGuards`) | M | Code | 3, 4 |
| 10 | Erstes Daten-Event (EV-02) als Pack-Probe | S | Daten | 9 |
| 11 | Weltzustand (`WorldState`, `WS_`-Zustände, Flag-Verzeichnis), Dialog-Bedingungen („Barks“) | M | Code | 2, Q1 |
| 12 | Camp-Wohlstand (Versorgung, Camp-Stufen) | M | Code und Art | 6, 11 |
| 13 | Kontrakt-Raids (`ContractRules`, Modifier-Typen, Hitze-Auswahl) | L | Code | RaidDirector, Tag-Nacht Teil 3 |
| 14 | Wanted-Boss mit Varianten, Boss-Meisterschaft | M | Code und Daten | 13 |
| 15 | Saisonbuch (30 Seiten, Fortschritt, Saison-Sammlung, Archiv und Wiederkehr) | L | Code und Daten | 9 |
| 16 | Händler-Meisterschaft (Sterne, Spezialbestand) | M | Code und Daten | 7 |
| 17 | Gebäude-Meisterschaft (Level 6 bis 8, Meisterprobe), Umschmieden | L | Code | W13 |
| 18 | Codex (Fundbuch) | M | Code (UI) | 2 |
| 19 | Fernkonfiguration (statische JSON, Cache, Prüfsumme, `disabled`) | S bis M | Code | 3 |
| 20 | Zeiger und Förster als `trader`-Packs | L je Händler | Daten, Art, Code | W10, W11, W12, 3 |
| 21 | Zweiter Lauf | M | Code | 16, 18, Entscheidung |
| 22 | Benachrichtigungen (lokal, Opt-in) | S | Code (Plattform) | 1 |

**Nur Daten (nach Paket 3 bis 10 ohne neuen Code):** Daten-Events, Saison-Texte und Sammlungen, Karawanen-Zusatzangebote, neue Tages- und Wochenauftrag-Vorlagen, Loot-Patches, Händler-Spezialbestand, neue Quests mit den vorhandenen Arten, Kosmetik-Shop-Einträge. Jede neue **Art** von Inhalt (Modifier-Typ, Quest-Art, Karte, Händler) braucht Code oder Art einmalig, danach wieder Daten.

**Vor dem Launch nötig (Minimum, damit Live-Inhalt überhaupt möglich ist):** Paket 1 bis 6, 9 und 10. Alles andere kann in den ersten drei Monaten kommen. Paket 7 und 8 gehören zum Quest-Kern und sollten möglichst im Launch sein, weil sie den Tag tragen.

## 8. Entscheidungen, die Orhan treffen muss

1. **Event-Marken als Items** (`Token`, nicht verkäuflich, laufen ab) statt dritter Währung? Empfehlung: ja.
2. **Zweiter Lauf** (freiwilliger Neustart mit Erbstück, Meisterschaft bleibt)? Empfehlung: ja, aber nach Saisons und Meisterschaft (frühestens M10).
3. **Kisten mit Waffen und Rüstung** (Rail Gun, Dustline AR, Warlord Plate): bleiben sie, sobald Kristalle gekauft werden können? Empfehlung: nein, nur Looks und Rohstoffe, oder Kristall-Kauf erst nach M3 mit Waffen als Skin.
4. **Saison-Länge:** 8 Wochen mit zwei Monatsdrops je Saison. Passt das zum Solo-Takt?
5. **Tageswechsel 04:00 lokal** statt UTC-Mitternacht: ja?
6. **Archiv/Wiederkehr** vergangener Events: ja (Empfehlung) oder echte Exklusivität?
7. **Karte 4** (M10): neue Karte oder erst mehr Kontrakt-Varianten auf den bekannten?
8. **Fernkonfiguration:** jetzt vorbereiten (S bis M, nur Daten) oder erst nach dem Launch?
9. **Saison-Thema:** innerhalb der Welt (Staub, Funk, Jagd, Depeschen), oder darf es neue Figuren geben?
10. **Kristall-Kauf** zum Launch oder erst später?

## 9. Prüfliste für jedes neue Pack

- [ ] ID mit Namespace, Version, `minApp`, `schema`.
- [ ] Alle Verweise existieren (Items, Händler, Kosmetik, Flags, Texte in jeder Sprache).
- [ ] Quellen-und-Senken-Bilanz nach 3.5 im Rahmen, Marken laufen ab.
- [ ] Belohnungen nur innerhalb der Quest-Regeln (Masterplan 14.1), nie neue Macht aus Events.
- [ ] Zeitfenster mit Gnadenfrist, Archiv-Modus gesetzt.
- [ ] `validate-pack.js` mit „OK“, EditMode-Tests grün, Fixture für den Spielstand.
- [ ] Remote-Packs: nur vorhandene Assets, Prüfsumme in der Manifest-Datei.
- [ ] Aushang-Karte, ein Händlerzeile und eine Marktnachricht geschrieben (damit das Event in der Welt vorkommt).
