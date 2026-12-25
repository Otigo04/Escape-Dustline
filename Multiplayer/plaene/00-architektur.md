# Plan 0: Architektur

Gilt für alle Phasen. Wer eine Phase baut, liest zuerst diese Datei.

## 1. Bild

```
 Handy (Unity)  ── HTTPS / WebSocket ──►  Caddy (TLS) ──► Nakama ──► PostgreSQL
   │                                                       ▲  │
   │  nur Koop-Raid                                        │  └──► Apple / Google (Kaufprüfung)
   └── Unity Relay ◄──► Handys der Mitspieler              │
                                                           │ nur internes Netz
 Admin (Browser) ── privater Zugang + 2FA ──► Admin-Portal ┘
```

| Teil | Wahl | Grund |
|---|---|---|
| Spielserver | **Nakama** (Open Source, Apache 2.0) | Konten, Freunde, Gruppen, Chat, Geldbörse mit Verlauf, Kaufprüfung eingebaut |
| Serverlogik | **TypeScript-Module** in Nakama | einfach auszuliefern, gut testbar. Go nur, wenn TypeScript messbar zu langsam ist |
| Datenbank | PostgreSQL | Standard von Nakama |
| Hosting | ein V-Server in der EU, Docker Compose | reicht zum Start. Alternative ohne eigene Wartung: gehostetes Nakama von Heroic Labs |
| Admin-Portal | eigene Webseite, TypeScript | die Nakama-Konsole bleibt als Notwerkzeug |
| Koop | Netcode for GameObjects + Unity Relay | Raids laufen beim Host, kein Raid-Server nötig |

Grenze: Ein einzelner V-Server ist ein einzelner Ausfallpunkt. Für den Start in Ordnung, weil Solo-Raids kurze Ausfälle überstehen. Nakama im Verbund mehrerer Server ist nach bisherigem Wissen Teil der Enterprise-Version (vor Wachstum prüfen).

## 2. Oberste Regeln

1. **Dem Handy wird nichts geglaubt, was Geld wert ist.** Das Handy schickt Absichten („öffne Kiste X“), nie Ergebnisse („gib mir 500 Kristalle“).
2. **Jede Buchung ist wiederholbar, ohne doppelt zu wirken.** Jede Anfrage trägt eine `opId` (GUID). Kommt sie zweimal, antwortet der Server mit dem gespeicherten Ergebnis.
3. **Alles, was zusammengehört, in einer Transaktion.** Nakama: `multiUpdate` (Speicher und Geldbörse zusammen).
4. **Der Client schreibt nie direkt in Nakama-Speicher.** Alle Objekte mit Schreibrecht 0, die direkten Client-Aufrufe für Speicher, Gruppen-Anlage und Profiländerung per Before-Hook sperren. Alles geht durch eigene RPCs.
5. **Serverzeit ist die einzige Zeit** für Belohnungen und Wartezeiten.
6. **Eine Quelle für Spieldaten.** Preise, Kisten, Angebote und Season Pass werden aus Unity als JSON exportiert. Nie von Hand auf dem Server nachpflegen.
7. **Keine Geheimnisse im Repo oder in der App.** Der Nakama-`server_key` steckt in der App und ist damit öffentlich, er schützt nichts.

## 3. Wem gehört welche Information

| Daten | Phase 1 | ab Phase 2 | ab Phase 4 |
|---|---|---|---|
| Spielstand (`SaveData`) | Server speichert, Handy schreibt | gleich | nur noch Anordnung und Unkritisches |
| Kristalle, Käufe, bezahlte Kisten, Season Pass | im Spielstand | **Server** | Server |
| Coins, Itemmengen, Gebäudestufen, Bau- und Schmiedezeiten | im Spielstand | im Spielstand | **Server** |
| Wo ein Item im Lager liegt, Camp-Layout, Einstellungen | Handy | Handy | Handy |
| Raid-Ergebnis | Handy | Handy | Handy meldet, Server prüft Plausibilität |
| Post mit Belohnung | Handy | **Server** | Server |

**Trick für Items:** Der Server besitzt nur die **Menge** je Item-ID. Die **Anordnung** im Raster (`GridInventory`) bleibt beim Handy. Der Server prüft nur: Summe im hochgeladenen Raster = Menge auf dem Server. So muss die Rasterlogik nicht ein zweites Mal gebaut werden.

## 4. Übergang: Server verschenkt etwas, Lager liegt noch beim Handy

Zwischen Phase 2 und 4 entscheidet der Server über Kisten und Post, das Lager liegt aber noch im Spielstand. Dafür gibt es **Grants**:

1. Server legt `grants/<grantId>` an (Inhalt, Herkunft).
2. Handy holt offene Grants, gibt die Sachen ins Lager und merkt sich die `grantId` **im selben Spielstand**.
3. Handy lädt den Spielstand hoch. Erst wenn der Server diesen Stand angenommen hat, markiert er den Grant als erledigt.
4. Absturz dazwischen: Grant kommt nochmal, bekannte ID wird übersprungen.

Vorbild im Spiel: `SavedMail.delivered` verhindert heute schon, dass ein Brief zweimal kommt.

## 5. Schnittstelle

Alle RPCs heißen `bereich_aktion`, z. B. `save_put`. JSON rein, JSON raus.

```json
{ "opId": "guid", "clientVersion": "0.9.0", "data": { } }
{ "ok": true, "serverTime": 1798106400, "data": { } }
{ "ok": false, "code": "NOT_ENOUGH_CRYSTALS", "serverTime": 1798106400 }
```

- Fehler sind **Codes**, der Text entsteht im Spiel (Englisch).
- Neue Felder nur ergänzen, nie umdeuten. Alte App-Versionen sind noch wochenlang im Umlauf.
- Unter `minVersion` zeigt das Spiel „Update nötig“.
- `opId`-Ergebnisse 7 Tage aufheben, für Käufe dauerhaft.

## 6. Unity-Seite

Neuer Ordner `Assets/_Project/Scripts/Online/`. Spielregeln bleiben reines C# und kennen Nakama nicht.

```csharp
public interface IBackend            // Einzige Tür zum Server, trägt nur Nachrichten
{
    Task<RpcResult<AccountInfo>> SignIn(string deviceId);
    Task<RpcResult<TOut>> Call<TIn, TOut>(string rpc, TIn data, string opId) where TOut : class;
}
```

| Klasse | Aufgabe | Stand |
|---|---|---|
| `IBackend`, `Messages`, `Codes` | Schnittstelle, Felder und Fehlercodes aller RPCs | gebaut |
| `FakeServer`, `FakeBackend` | Server im Speicher **mit den Regeln, die der echte erfüllen muss**. Vorlage für die Serverseite | gebaut |
| `OnlineSession` | Anmelden, `hello`, Zustand, Wiederholen mit derselben `opId`, wachsende Pausen | gebaut |
| `CloudSave` | Welcher Spielstand gilt, Hochladen, Konflikt | gebaut |
| `Friends` | Freunde, Anfragen, Blockieren | gebaut, Fenster fehlt |
| `OnlineService`, `ConnectScreen` | hängt alles ins Spiel: Start, Camp, Hintergrund | gebaut |
| `ServerConfig` | Adresse. Ohne Adresse läuft das Spiel wie bisher ohne Server | gebaut |
| `HttpBackend` | echte Verbindung: Nakama über HTTPS mit `UnityWebRequest`, ohne Nakama-Paket. Anmelden per Geräte-ID und RPC, mehr lässt der Server nicht zu | gebaut, am echten Server noch nicht geprüft |

Zum Ausprobieren im Editor: Menü **Dustline > Online > Play with a fake server**.

- Kein Nakama-Paket im Spiel. Braucht der Koop später den Socket (Phase 6), bekommt er eine eigene Assembly, so wie `Dustline.StoreSdk` heute den Store kapselt.
- Knöpfe, die auf den Server warten, sperren sich und zeigen einen Zustand. Ein zweiter Tipp darf nichts auslösen.
- Wiederholen mit wachsender Pause und **derselben** `opId`.

## 7. Umgebungen

| | Zweck | Echtgeld |
|---|---|---|
| Entwicklung | eigene Umgebung auf dem Cloud-Server, Unity-Editor. Kein Docker auf dem Entwicklungsrechner | Test-Store |
| staging | TestFlight, interne Testversion, Development-Builds | Sandbox |
| production | Store-Version | echt |

- Builds mit Cheat-Menü (`Debug.isDebugBuild`) dürfen **nur** zu Entwicklung und staging. Im Build erzwingen, nicht nur verabreden.
- TestFlight-Käufe kosten nichts. Deshalb nie auf production zeigen lassen.

## 8. Tests

- **Serverregeln:** reine Funktionen, Unit-Tests ohne Nakama. Dazu Integrationstests gegen die Entwicklungsumgebung.
- **Unity:** EditMode-Tests mit `FakeBackend`, wie die bestehenden Tests.
- **Pflichtfälle je Buchung:** doppelte Anfrage, zwei gleichzeitige Anfragen, Abbruch nach Buchung vor Antwort, zu wenig Guthaben, falsche ID, negative und riesige Zahlen.
- **Netz:** Flugmodus mitten in jeder Aktion, langsames Netz, App im Hintergrund.

## 9. Geprüfte Fakten (24.12.2026)

Vor jeder Phase neu prüfen, Versionen ändern sich.

| Fakt | Quelle |
|---|---|
| Nakama 3.43.1 ist aktuell, Lizenz Apache 2.0 | [Releases](https://github.com/heroiclabs/nakama/releases), [Lizenz](https://github.com/heroiclabs/nakama/blob/master/LICENSE) |
| Nakama prüft das neue Apple-Format (JWS) **ab 3.37.0**. Genau das schickt `UnityStore.cs` über `jwsRepresentation` | [Kaufprüfung](https://heroiclabs.com/docs/nakama/concepts/iap-validation/), [Releases](https://github.com/heroiclabs/nakama/releases) |
| `multiUpdate`, `walletUpdate`, `walletLedgerList`, `streamUserList`, `purchaseValidateApple/Google`, `accountExportId`, `accountDeleteId` gibt es in TypeScript | [Schnittstelle](https://github.com/heroiclabs/nakama-common/blob/master/index.d.ts) |
| Nakama-Gruppen: Rollen Superadmin, Admin, Mitglied, Anfrage; Standard 100 Mitglieder, vom Server änderbar | [Gruppen](https://heroiclabs.com/docs/nakama/concepts/groups/) |
| Google erstattet Käufe automatisch, die nicht binnen 3 Tagen bestätigt werden | [Play Billing](https://developer.android.com/google/play/billing/integrate) |
| Unity Relay: im Schnitt 50 gleichzeitige Spieler im Monat frei, danach 0,16 $ je weiterem, dazu Datenmenge | [Preise](https://unity.com/products/gaming-services/pricing) |
| Relay trennt nach 10 s ohne Lebenszeichen. Solange der Host allein ist, nach 60 s | [Relay-Server](https://docs.unity.com/relay/en/manual/relay-servers) |
| Netcode for GameObjects **3.x zieht das ganze Entities-Paket mit**, 2.13.x nicht | [Changelog](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.3/changelog/CHANGELOG.html) |
| Automatischer Host-Wechsel mit Datenübernahme ist bei Netcode for GameObjects nicht einfach dabei | [Host-Wechsel](https://docs.unity.com/en-us/mps-sdk/session-host-migration) |

**Nicht geprüft:** Verträglichkeit von Netcode 2.13.x mit Unity 6000.7, Nakama im Serververbund, Kosten eines V-Servers, Verhalten von Nakama bei Geldbörsen unter 0.
