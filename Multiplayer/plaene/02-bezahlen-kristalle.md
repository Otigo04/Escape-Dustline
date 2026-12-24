# Plan 2: Bezahlen und Kristalle auf dem Server

**Ziel:** Käufe prüft der Server, Kristalle und alles Gekaufte gehören dem Konto. Muss vor dem ersten Echtgeld-Verkauf fertig sein.
**Braucht:** Phase 1.

## Startcheck (Code-Stand 24.12.2026)

- `Store/OfferStore.cs` hat schon die richtige Reihenfolge: bezahlt → prüfen → buchen → speichern → erst dann beim Store bestätigen. **Beibehalten.**
- `IReceiptValidator` ist der vorbereitete Anschluss. `DeviceOnlyValidator` sagt immer „gültig“ und muss aus der Store-Version raus.
- `IPurchaseLedger` ist die Stelle, an der gebucht wird. `StoreGoods.Book` bucht heute lokal.
- `UnityStore.cs` liefert bei Apple den JWS-Beleg, bei Google den normalen Beleg.
- **Wiederherstellen bringt heute keine Kristalle zurück**, nur Skins, Outfits und Titel.

### Stellen, an denen Kristalle bewegt werden

| Ausgeben | Bekommen |
|---|---|
| `Economy/Crates.cs` (Kiste) | `Store/StoreGoods.cs` (Kauf) |
| `Pass/SeasonPass.cs` (Pass, Stufen) | `Pass/SeasonPass.cs` (Belohnung, auch Post-Anhänge) |
| `BaseBuilding/BuildingService.cs` (Bauzeit abkürzen) | `Quests/QuestRuntime.cs` |
| `BaseBuilding/DecorationShop.cs` | `Orders/DailyOrders.cs` |
| `Profile/Wardrobe.cs` | `Profile/DailyBonus.cs` |
| `Crafting/CraftPlaces.cs` | `Raid/RaidManager.cs` (Tutorial) |

Vor dem Start neu suchen: `Currency.Crystals`, `TrySpendCrystals`, `Wallet.Add`, `Wallet.TrySpend`.

## Ablauf eines Kaufs

```
1  Handy   kauft über Apple/Google
2  Handy   purchase_submit { store, sku, transactionId, receipt }
3  Server  Beleg bei Apple/Google prüfen
4  Server  prüfen: richtige App, bekanntes Produkt, wirklich bezahlt (nicht „ausstehend“)
5  Server  in EINER Transaktion:
             purchase_grants/<transactionId> anlegen, nur wenn es ihn noch nicht gibt
             Geldbörse + Kristalle, Grants für Bundle-Inhalt
6  Server  antwortet mit neuem Guthaben
7  Handy   bestätigt jetzt den Kauf beim Store
```

**Nicht auf `seenBefore` von Nakama verlassen.** Stürzt der Server zwischen Prüfen und Gutschreiben ab, gilt der Beleg als „gesehen“, der Spieler hat aber nichts bekommen. Entscheidend ist nur der eigene Eintrag in `purchase_grants`, weil er zusammen mit den Kristallen geschrieben wird.

`purchase_grants` gehört dem System, nicht dem Spieler. Nur so fällt auf, wenn derselbe Beleg auf einem zweiten Konto eingereicht wird.

## Daten

| Objekt | Inhalt |
|---|---|
| Geldbörse | `{ crystals }`, jede Änderung mit Grund, Bezug und `opId` im Verlauf |
| `purchase_grants/<transactionId>` | Konto, Produkt, Kristalle, Umgebung (sandbox/echt), Zeit, Status |
| `entitlements/main` | Skins, Outfits, Titel, bezahlte Kistenöffnungen |
| `pass/<seasonId>` | XP, Premium, abgeholte Stufen |
| `grants/<id>` | offene Lieferungen (Plan 0, Abschnitt 4) |
| `mail_broadcasts/<id>` | Brief an alle, einmal gespeichert |
| `mail_claims/<briefId>` | je Spieler, Beweis der Abholung |

**RPCs:** `purchase_submit`, `wallet_get`, `crate_open`, `pass_buy`, `pass_claim`, `crystal_spend` (nur mit bekanntem Zweck aus der Preisliste), `reward_claim` (Quest, Auftrag, Tagesbonus), `grants_get`, `mail_sync`, `mail_claim`.

`crystal_spend` nimmt **keinen Betrag** vom Handy an, nur Zweck und ID. Den Preis kennt der Server.

## Aufgaben

- [ ] **1. Spieldaten-Export:** Menü `Dustline > Export Server Catalog` schreibt Kisten mit Chancen, Preise, Angebote und Bundles, Season Pass, Quest- und Auftragsbelohnungen nach `Multiplayer/server/catalog/` mit Versionsnummer. *Test:* Export schlägt fehl bei doppelten IDs, fehlenden Items oder Chancen ohne Summe.
- [ ] **2. Geldbörse und Verlauf** mit `opId`-Schutz. *Tests* aus Plan 0, Abschnitt 8.
- [ ] **3. `purchase_submit`** für Apple und Google. *Tests:* gültig, gefälscht, fremde App, unbekanntes Produkt, ausstehend, doppelt, gleicher Beleg auf zwei Konten, Absturz zwischen Prüfen und Buchen, Store nicht erreichbar (`Later`).
- [ ] **4. Unity anschließen:** `ServerReceiptValidator : IReceiptValidator` und `ServerLedger : IPurchaseLedger`. `Book` erzeugt kein Guthaben mehr, sondern übernimmt die Serverantwort. Bestehende `OfferStoreTests` müssen weiter grün sein.
- [ ] **5. Kristalle umstellen:** jede Stelle aus der Tabelle. `GameState.Wallet.Crystals` wird nur noch Anzeige. *Fertig, wenn* ein Test beweist, dass kein Spielcode Kristalle lokal verändert.
- [ ] **6. Kisten:** Server würfelt, Handy zeigt nur die Show. Verbindungsabbruch nach dem Bezahlen: Inhalt kommt als Grant.
- [ ] **7. Season Pass** auf den Server.
- [ ] **8. Post:** `mail_sync` füllt das vorhandene Postfach über `GameMail.Send`. Abholen läuft für Serverbriefe über `mail_claim`. Der Eintrag in `mail_claims` und die Gutschrift stehen in einer Transaktion, also genau einmal.
- [ ] **9. Erstattungen:** Benachrichtigungen von Apple und Google annehmen, Eintrag markieren, Kristalle abziehen. Reicht das Guthaben nicht, eine **Schuld** speichern und mit dem nächsten Zugang verrechnen. Gekaufte Skins entziehen. Keine automatische Sperre.
- [ ] **10. Übernahme:** Beim Umstieg das lokale Guthaben **einmalig** übernehmen, mit Obergrenze und Eintrag im Verlauf. Konten, die nach dem Umstieg entstehen, bekommen nichts aus lokalen Dateien.
- [ ] **11. Produkte** in App Store Connect und Play Console anlegen, Sandbox-Käufe auf beiden Plattformen.

## Abnahme

- Kaufen, App sofort abschießen, neu starten: Kristalle genau einmal da.
- Kaufen, App löschen, neu installieren, anmelden: Kristalle da.
- `save.json` von Hand auf 999999 Kristalle ändern: hat keine Wirkung.
- Erstattung in der Sandbox: Kristalle weg, Vorgang im Verlauf sichtbar.

## Fallen

- **Google erstattet nach 3 Tagen ohne Bestätigung.** Heute wird während eines Raids nicht gebucht. Mit dem Server geht das sofort, die Sperre für Serverkäufe entfernen.
- **Apples Prüfer kaufen in der Store-Version mit Sandbox-Konto.** Sandbox-Belege auf production also nicht hart ablehnen, sondern markieren, begrenzen und aus dem Umsatz heraushalten.
- **„Ask to Buy“ und Barzahlung:** Kauf kann Stunden später fertig werden, auch wenn die App zu ist.
- **Falsches Konto:** Käufe möglichst schon beim Kauf mit der Spieler-ID kennzeichnen (Apple `appAccountToken`, Google `obfuscatedAccountId`). Prüfen, ob Unity IAP 5 beides anbietet.
- **Kisten-Chancen** müssen vor dem Kauf sichtbar sein (Apple 3.1.1, Google ebenso). Vorhanden in `Store/CrateOdds.cs`; die Anzeige muss aus demselben Export kommen, mit dem der Server würfelt.
