# Plan 3b: Admin-Portal, das Spiel steuern

Gehört zu [Plan 3](03-admin-portal.md). Zahlen und Namen: Code-Stand 25.12.2026. Es gibt drei Werkzeuge:

| Werkzeug | Reichweite | Wirkt |
|---|---|---|
| **Regeln** | alle oder eine Gruppe | ab dem nächsten Raid |
| **Kalender** | Regeln, Post, Shop und Durchsage zusammen, mit Anfang und Ende | automatisch |
| **Live-Steuerung** | ein laufender Raid | sofort |

## 1. Regeln

Eine Regel ist ein Name mit Wert, Grenzen, Zeitfenster und Zielgruppe. Ohne Regel gilt der Wert im Spiel. Ein laufender Raid behält seine Regeln bis zum Ende, sonst ändert sich mitten im Kampf die Beute.

### Raid und Karten

| Regel | heute | Grenzen | Stelle im Code |
|---|---|---|---|
| Karte offen, gesperrt oder „bald“ (je Karte) | nach Level und Quest | an, aus | `RaidMapAccess` |
| Level zum Öffnen (je Karte) | 1 bis 25 | 1–50 | `RaidMap.UnlockLevel` |
| Raid-Dauer (je Karte) | 12 bis 24 min | 5–45 min | `RaidClockSettings.Minutes` |
| Zeit nach „Last call“ | 60 s | 20–180 s | `LastCallSeconds` |
| Schaden des Sturms draußen, drinnen | 3 und 1 pro s | 0–10 | `StormToll` |
| Gegnerzahl von, bis (je Karte) | z. B. Valeria 10–16 | 0–40 | `EnemiesMin`, `EnemiesMax` |
| Nachschub in Wellen | überall aus | an, aus | `RaidClockSettings.Reinforcements` |
| Leben und Schaden der Gegner | 1,0 | 0,5–2 | neu, nach dem Vorbild von `Contract` |
| Anteil Veteranen und Champions | je Karte | ±0,5 | `ReinforcementDifficulty`, `Contract.TierBonus` |
| Beute behalten beim Tod | nein | an, aus | neu |

Obergrenze 40 Gegner, weil sonst die Bildrate auf dem Handy leidet. Der Wert ist geschätzt und muss gemessen werden.

### Bosse

| Regel | heute | Grenzen | Stelle |
|---|---|---|---|
| Chance je Boss (gesamt, je Karte, je Boss) | 0,40 | 0–1 | `BossPresence.Chance` |
| Leben des Bosses | 1,0 | 0,5–3 | wie `WantedBoss.HealthOf` |
| Gesuchter Boss der Woche | gewürfelt je Spieler | Boss wählen | `WantedBoss.Pick` |
| Variante | gerade Woche Plated, sonst Guarded | wählen | `WantedBoss.VariantOf` |
| Belohnung | 500 Coins, 5 Kristalle, Trophäe 50 % | 0–5.000, 0–50 | `WantedBoss` |

### Beute

| Regel | heute | Grenzen | Stelle |
|---|---|---|---|
| Je Gruppe (Kisten, Schlüsselräume, Events, Gegner, zu Hause, Bosse): mehr Gegenstände, Füllung, Glück, Faktor je Seltenheit | `LootControl.asset` | wie im Fenster in Unity (0–5) | `LootControl`, `LootTuning` |
| Zusatz-XP in Prozent | `extraXpPercent` | 0–300 | `LootControl.ExtraXpPercent` |
| Bonus bei Nacht | Loot und XP je 25 % | 0–200 % | `NightRaid` |
| Bonus je Hitze-Punkt | Loot und XP je 10 % | 0–50 % | `Contract` |
| Ein Item öfter oder gar nicht | Loot-Tabellen | Faktor 0–5 | neu, Faktor auf die Item-ID |

Das Portal zeigt neben den Reglern sofort die Wirkung, so wie `LootPreview` im Editor: „Seltenes in Event-Kisten auf Harvest Fields: 29 % → 38 %“. Dazu eine Warnung ab +50 % Beutewert.

### Wetter

| Regel | heute | Stelle |
|---|---|---|
| Wetter für alle festsetzen (Sonne, Wolken, Nieselregen, Regen, Sturm, Nebel) | würfelt je Spieler, bleibt 1 bis 4 Raids | `WeatherPlan` |
| Chancen je Wetter | Tabelle `Next` | `WeatherPlan.Chance` |
| Tageszeit der Raids | je Raid | `DayNight` |

In Blackpine wird aus Regen Schnee, aus Sturm ein Schneesturm. Hollow Mine hat kein Wetter.

### Events auf den Karten

57 Karten-Events und die drei Schritte der Raid-Uhr. Je Karte einstellbar: wie viele pro Raid (heute 2 oder 3), Gewicht je Event (0 = kommt nie), ein Event erzwingen, Zeitfenster.

| Karte | Events (ID im Code) |
|---|---|
| alle | Storm warning, Last call, Overtime |
| Valeria Village | `ChapelBell`, `RunawayHay`, `StuckTrader`, `HenRun`, `PondFog` |
| Suburbs | `IceCreamTruck`, `PowerBack`, `CarAlarms`, `ClosingSale`, `FireDrill` |
| Harvest Fields | `DustStorm`, `CombineRun`, `FieldFire`, `SupplyDrop`, `NightShift` |
| Industrial Zone | `NightFreight`, `ShiftSiren`, `Blackout`, `ToxicLeak`, `MagnetDrop`, `Tapping` |
| Depot | `ArmoredTrain`, `UnscheduledArrival`, `Derailment`, `SignalFailure`, `MailRun` |
| Kestrel Quarry | `FireInTheHole`, `LakeDrains`, `RunawayTruck`, `LunchBreak`, `FalconHour` |
| Rust Harbor | `SheIsBack`, `GhostLiner`, `Waterspout`, `FireBarge`, `ShoreLeave`, `Bloom` |
| Old Tungelheim | `LightsOn`, `LastTram`, `OperaNight`, `RunawayFloat`, `FallingHand` |
| Blackpine Forest | `WhiteStag`, `Whiteout`, `WolfMoon`, `LightsComeOn`, `OpenSeason` |
| Hollow Mine | `CaveIn`, `GhostTrain`, `CrystalSong`, `LampsOut` |
| Checkpoint Zero | `Breakthrough`, `PatchworkBalloon`, `BorderOpen`, `LostLuggage`, `Fireworks`, `Thunderstorm` |
| Signal Mountain | noch keine, sechs geplant |

Was jedes Event tut, steht in `docs/events.md`. Die Liste im Portal kommt aus dem Export (Quelle `CheatEvents.All`), nicht aus dieser Tabelle.

### Wirtschaft und Fortschritt

| Regel | Stelle |
|---|---|
| XP aller Quellen × Faktor | `LootControl`, `RaidRewards` |
| Verkaufspreise × Faktor, gefragte Ware je Händler | `PriceRules`, `TraderStock` |
| Nachschub der Händler: Takt, Rabatt | `TraderRestock` |
| Bau- und Schmiedezeit × Faktor, Zahl der Baumeister | `BuildingUpgrades`, `ForgeRecipes` |
| Tagesbonus: Coins je Tag, 10 Kristalle an Tag 7 | `DailyBonus` |
| Abnutzung × Faktor, Verlust beim Tod | `GearWear`, `GearLoss` |

### Quests, Aufträge, Season Pass

- Tages- und Wochenaufträge: aktiv, pausiert, Belohnung, eigener Auftrag aus den vorhandenen Arten (Kills, durchsuchen, extrahieren, abgeben). Grundlage `orders.base.json`.
- Story-Quest abschalten, wenn sie kaputt ist: als erledigt werten oder überspringen, je nach Quest.
- Neue Quests nur, wenn sie aus vorhandenen Bausteinen bestehen. Neue Orte und Modelle brauchen ein App-Update.
- Season Pass: Start und Ende, Punkte-Faktor, Verlängern. Grundlage `pk.se.staubwinter.json`.

### Technik

Mindestversion · Wartung · Koop, Chat, Shop, Basisbesuch, einzelne Karten an oder aus · Fehlerberichte an oder aus.

### Händler (Server und Portal gebaut 26.12.2026, Einbau im Spiel offen)

Der Inhaber ändert im Portal unter „Händler“ das ganze Angebot: Items, Stück je Kauf, Preis, Tauschware, Stufe, Vorrat. Ohne eigene Liste gilt das Angebot aus dem Spiel.

- `presence_set` gibt zusätzlich `tradeRev`. Ist die Zahl eine andere als die letzte, holt das Spiel `trade_get`.
- `trade_get {}` → `{ rev, traders: [{ id, own, deals: [{ item, count, coins, level, limit, pay: [{ item, count }] }], restock }] }`
- `own: false`: das eingebaute Angebot (`TraderStock.Offers`). `own: true`: **nur** `deals`, auch wenn die Liste leer ist.
- `limit` 0 heißt ohne Grenze. Der Zuschlag je Händler-Stufe (`TraderRestock.LimitOf`) gilt wie bisher.
- `restock` ist eine Marke: Ist sie eine andere als die im Spielstand des Händlers gemerkte, `sold` leeren und die neue merken. Nicht mit der Uhr des Handys vergleichen.
- Kennt das Spiel ein Item nicht (ältere Version), lässt es das Angebot weg.
- Die letzte Antwort bleibt auf dem Gerät und gilt auch ohne Netz.
- `SHELVES` in `server/src/items.ts` ist die Kopie des eingebauten Angebots. Nach Änderungen an den Händlern im Spiel `python export.py` laufen lassen.

## 2. Kalender

Ein Eintrag bündelt mehrere Regeln mit Zeitfenster, Durchsage, Post, Shop-Angebot und Banner im Camp. Alles startet und endet von selbst nach Serverzeit.

**Vorlagen zum Anklicken:**

| Vorlage | Inhalt |
|---|---|
| Boss-Wochenende | Boss-Chance 100 %, Boss-Beute +20 %, Durchsage beim Start |
| Doppel-XP | XP × 2 |
| Sturmwoche | Wetter Sturm auf allen Karten, Loot +15 % |
| Goldrausch | Wertsachen × 1,5 auf einer Karte |
| Zug-Tag | im Depot in jedem Raid `ArmoredTrain` und `MailRun` |
| Nachschicht | nur Nacht-Raids, Bonus 50 % |
| Zusammenhalten | Gemeinschaftsziel: alle Spieler zusammen töten 10.000 Raiders, danach Geschenk für alle, die mitgemacht haben |
| Entschuldigung | Post mit Geschenk nach einem Ausfall |

**Regeln für Überschneidungen:** Zwei Einträge, die dieselbe Regel ändern, sind verboten. Das Portal zeigt den Konflikt beim Speichern. Ein laufendes Event lässt sich vorzeitig beenden oder verlängern.

**Gestaffelt starten:** erst eigene Testkonten, dann 10 % der Spieler, dann alle.

## 3. Live-Steuerung eines Raids

Auf der Spielerseite unter „Live“. Die Befehle gibt es im Spiel schon als Cheat-Menü (`Cheats/CheatActions.cs`, `CheatEvents.cs`). Für das Portal werden sie in eine Klasse `RaidCommands` herausgezogen, die beide benutzen. Das Cheat-Menü selbst bleibt aus der Store-Version draußen.

| Bereich | Befehle |
|---|---|
| **Events** | jedes Event der Karte starten, Raid-Uhr auf Warnung, Last call, Overtime vorspulen |
| **Welt** | Wetter, Uhrzeit, Licht an oder aus (Industrial, Old Tungelheim) |
| **Zeit** | Raid verlängern oder verkürzen, Uhr anhalten |
| **Gegner** | Trupp an einem Punkt der Karte erzeugen (Typ, Zahl, jagt den Spieler ja/nein), Boss holen, alle Gegner entfernen |
| **Beute** | Kiste an einem Punkt abwerfen: Art, Inhalt, mit Fallschirm und Marker. Beste Art, jemandem mitten im Raid etwas zu schenken |
| **Spieler** | heilen, Munition auffüllen, unverwundbar für x Sekunden, an einen Punkt oder Ausgang setzen, sicher extrahieren, Raid abbrechen **ohne Verlust** |
| **Nachricht** | Banner, Funkspruch von Mara oder dem Announcer |
| **Quest** | Ziel als erledigt werten, wenn es klemmt |
| **Tür, Ausgang** | Schloss öffnen, Ausgang öffnen oder schließen |

**Hilfe-Knopf „Spieler steckt fest“:** setzt den Spieler auf den nächsten begehbaren Punkt, ohne dass er etwas verliert.

**Koop (Phase 7):** Der Befehl geht an den Host und gilt für alle im Raid.

**An viele zugleich:** „Alle Spieler im Depot bekommen jetzt den Armored Train.“ Vorschau zeigt, wie viele gerade im Raid sind und wie viele das Event schon hatten. Wer die Warnung vor dem Sturm schon hat, wird ausgelassen.

### Grenzen der Live-Steuerung

- Ein Event braucht Platz und die richtige Lage (nicht am Ausgang, kein anderes läuft). Dann antwortet das Spiel „in 20 s“ oder „geht hier nicht“, und das Portal zeigt genau das.
- Jeder Befehl hat eine ID und läuft höchstens einmal. Nach 30 s ohne Zustellung verfällt er, damit nichts Minuten später überraschend passiert.
- Ein Gegner-Trupp braucht mindestens 15 m Abstand zum Spieler und keinen Sichtkontakt, außer der Admin schaltet das bewusst aus.

## 4. Was nur mit App-Update geht

Neue Karten, Modelle, Waffen, Items, Events, Bosse, Sounds, Texte in neuen Fenstern. Das Portal ändert **Zahlen und Ablauf von Vorhandenem**. So bleibt es auch mit den Regeln der App-Stores im Reinen, die nachgeladenen Programmcode verbieten.
