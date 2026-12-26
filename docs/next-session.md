# Übergabe: hier weitermachen

Wird nach jedem fertigen Block aktualisiert, committet und gepusht (Wunsch von Orhan: bei Session-Limit geht nichts verloren).
Start in einer neuen Session: pullen, diese Datei lesen, dann `session-notes.md`.

## 26.12. mittags, Mac: Koop und Freunde durchgespielt, Fehler behoben (HIER WEITERMACHEN)

**Kein Build, keine neue Version und kein Merge nach `main`, bevor Orhan „Build machen“ sagt.** Version bleibt 0.7.2. Alles auf `signal/map`, committet, **noch nicht gepusht**.

### Behoben

- **Gast hatte andere Häuser als der Host.** Die Würfel für Leute in Häusern, Festung und Lager liefen über eine Liste, die Unity in beliebiger Reihenfolge liefert. `Houses.InOrder` sortiert sie. Danach sind Gegner und Möbel auf beiden Geräten gleich (26 Gegner bei Level 12, 23 bei Level 9 nachts).
- **Leitung verliert nichts mehr.** Was passiert ist (Treffer, Kisten, Items, Tote, Start), bekommt in `CoopOutbox` eine Nummer, `CoopInbox` bestätigt sie; was fehlt, kommt gebündelt noch einmal, einmal und in Reihenfolge. Vorher ging es bei einem Abbruch verloren (doppelte Beute, fehlende Treffer, Start nur bei einem). Position und Schussbild werden nie wiederholt. **Alte und neue Fassung können nicht zusammen spielen**; 0.7.2 ist nirgends ausgeliefert.
- **Gegenseitig einladen blockierte beide.** Eine eigene Gruppe, in der noch niemand ist, versteckt keine Einladungen mehr (`CoopLobby.Free`, `CoopSession.Alone`).
- **Nach „Leave“ oder einem Nein blieb ein Freund zwei Minuten auf „Invited“ gesperrt.** Jetzt sofort bzw. nach 30 s wieder einladbar.
- **Meldungen im Camp liefen hinter dem Ladebildschirm ab**, auch „The host left the raid“. Sie warten jetzt, bis man etwas sieht (`HubScreen.unread`).
- Späte Antworten überschreiben keine neuere Liste mehr (Freunde, Clan, Koop). „Later“ bleibt „Later“. Abgelaufene Einladung wird so benannt. Beim Besuch steht auf dem Knopf nach Hause, wer wartet. Handy schläft in einer Gruppe nicht ein. „Older messages“ im Chat geht nach einem Fehler wieder. Wer am Boden liegt, liest, wer bei ihm steht.

### Geprüft (zwei Editoren im echten Camp, Dev-Server, Testkonten)

- Der alte Punkt 1 ist erledigt: Gast 31 von 44 Treffern, Host 34 von 44 am selben Gegner. Mit zweimal gekappter Leitung kamen 33 von 33 Treffern an.
- Angetippt: Co-op, Invite, Pop-up, Join, Decline, Leave, Tag/Nacht, Start, Give up, Continue. Fenster in 20:9, 16:9 und 4:3 angesehen, auch als Gast und mit voller Gruppe, das Pop-up in 20:9 und 4:3. Fünf Knöpfe passen bei 4:3.
- Raid: am Boden, Aufhelfen, Aufgeben, Gast geht zuerst, Host geht zuerst, Nacht, Level 9. Nach vier Abbrüchen standen alle 23 Gegner auf 1 cm gleich.
- Drei Plätze: dritter Spieler war ein Bot, der nie lädt. Die anderen warten 45 s und spielen dann weiter.
- Freund entfernen, per Code hinzufügen, annehmen; Clan gründen, einladen, beitreten, Chat in beide Richtungen, austreten, auflösen; Clan-Mitglied ohne Freundschaft in den Raid einladen; Camp besuchen. Anfragen und Nachrichten brauchen bis 20 s (Abfragetakt), Koop-Einladungen bis 8 s.
- Voller Testlauf: 3671 Tests, 4 rot. Drei davon sind die bekannten (siehe Punkt 4 im Abschnitt darunter). Der vierte (`ContractTests.HealthHook_IsSetAfterTheReset`) hing daran, ob im Editor zuletzt ein Nacht-Raid gespielt wurde, ist unabhängig gemacht und einzeln grün. Player-Code übersetzt für macOS, iOS und Android.
- **Nicht geprüft:** drei echte Spieler, echte Handys, lange Namen im Fenster.

### Nach Orhans erstem Koop-Test (iPhone als Host, Editor als Gast)

- **Mitspieler ruckelte, behoben.** Position und Gegnerbewegung tragen jetzt die Uhrzeit des Senders (`CoopTiming.Stamp`, am Ende der Nachricht). `CoopTiming` führt je Platz eine Uhr und hält nur so viel zurück, wie die Leitung schwankt (45 bis 350 ms). `CoopPath` blendet Korrekturen weich ein. Die eigene Position geht direkt vor dem Senden raus (`CoopSession.Sending`), 20-mal statt 12-mal je Sekunde.
- **Gemessen über den Dev-Server**, Mitspieler läuft mit 5 m/s: Schwankung des sichtbaren Tempos vorher 4,39 m/s mit Sprüngen bis 80 m/s, danach 0,16 m/s und höchstens 5,9 m/s. Gegenrichtung 0,36 m/s. Gegner beim Gast so gleichmäßig wie beim Host, ein gekappter Anschluss ist nicht zu sehen. Mit Handynetz nicht gemessen.
- Ein Spiel mit Build 15 versteht die neuen Nachrichten weiter (nicht ausprobiert), flüssig ist es nur mit Build 16 auf beiden Seiten.
- **Töne:** `ui_tap` neu (runder Plopp). Karten und Zeilen, die kein Knopf sind, melden sich mit `UiSounds.Taps`. `Sfx.Found` spielt beim Durchsuchen ab Blau `loot_rare`, `loot_epic`, `loot_legendary`. Nach neuen Tondateien prüfen, ob sie in `SoundLibrary.asset` stehen, sonst Dustline > Audio > Rebuild Sound Library. Rohtöne für den PC: Kenney „Interface Sounds“ in einen Ordner `kenney_interfaceSounds` legen.
- **Admin-Portal am Mac:** `~/Dustline/portal-oeffnen.command`, braucht das SSH-Ziel `dustline` in `~/.ssh/config`. Das gibt es bisher nur am PC.

- **Tests:** voller Lauf 3679, 6 rot: die drei bekannten und drei Koop-Tests, die an einem im Editor abgebrochenen Raid hingen. Die drei räumen jetzt selbst auf, alle 28 Koop-Tests sind danach grün.
- iOS-Build am Mac: Unity nach `Builds/iOS-Alpha` (Kennung `com.otigo.dustline.alpha`, nur für den Build gesetzt), dann `xcodebuild`, dann `xcrun devicectl device install app`. Den Unity-Teil direkt aufrufen, nicht über `delayCall`: im Hintergrund tickt der Editor nicht.

### Offen

1. **Server-Session (Branch `online-server`, auf dev erst nach Orhans Ja):** kurze Spitzen über 60 Nachrichten je Sekunde nicht still verwerfen; Host am Handy im Hintergrund länger als 15 s halten; wer das Spiel neu startet, kommt zurück in den laufenden Raid; dem Host sagen, dass jemand abgelehnt hat.
2. **Händlerfenster** mit Ware aus dem Portal ansehen, auch wenn ein Angebot verschwindet, während es ausgewählt ist.
3. **Konto sofort löschen im Spiel**, siehe Punkt 6 im Abschnitt darunter.
4. **Später:** weitere Karten für Koop, Gruppe nach dem Raid behalten, mehr Gegnerleben bei zwei und drei Spielern.

### So testet man mit zwei Spielern im echten Camp

`EditorPrefs "Dustline.TestPlayers"` = Ordner mit `host/device` und `guest/device` (Gerätekennung, eine GUID). Dann spielt der Haupt-Editor als Host und der virtuelle Spieler als Gast, jeder mit eigenem Speicherordner; der echte Spielstand wird nicht angefasst. **Schalter am Ende löschen.** Nach jedem Neuübersetzen verliert der virtuelle Spieler das Figurenmodell (Freund unsichtbar, Fenster hängen): vorher aus- und wieder einschalten. Seine Game View auf 1920x1080 stellen, sonst verdecken sich Knöpfe. Skripte und Testgeräte vom Mac liegen in `~/Dustline/coop-test-mac` (nicht im Repo; der Pfad `S=` in den Skripten ist der alte Scratchpad).

## 26.12. nachts, PC: Koop über den echten Server, Händler aus dem Portal

Orhan schläft, morgen geht es weiter. **Kein Build, keine neue Version und kein Merge nach `main`, bevor Orhan „Build machen“ sagt.** Projektversion ist 0.7.2, davon ist nichts ausgeliefert. Alles liegt auf `signal/map`, `online-accounts` ist auf demselben Stand.

### Was heute fertig wurde

- **Koop-Kern** (`Scripts/Coop/`): zwei bis drei Spieler in einem Raid auf Valeria. Der Host rechnet Gegner und Welt, der Server reicht nur weiter. Am Boden 30 s, aufhelfen 4 s mit 30 % Leben, gemeinsame Kisten, Host weg heißt Raid zu Ende ohne Verlust (`CoopKeep` verhindert doppelte Items).
- **Einladung und Lobby (neu, heute Nacht):**
  - `Online/CoopLobby.cs`: Gruppe öffnen, einladen, beitreten, ablehnen. Nachrichten in `CoopMessages.cs`, Testserver in `FakeCoop.cs`, Texte in `OnlineText.OfCoop`.
  - `UI/Hub/Windows/CoopWindow.cs`: Fenster „Raid together“ mit drei Plätzen, Leuten zum Einladen, offenen Einladungen, Tag oder Nacht, Leave und Start raid. Stil unten in `Resources/UI/Coop.uss`.
  - Fünfter Knopf „Co-op“ oben links im Camp (`HubScreen`), Pop-up für Einladungen (`AskCard`, `AskKind.Coop`). Das Camp fragt alle 6 s nach Einladungen (`OnlineService.AskCoop`).
  - Wer allein in einen Raid geht, jemanden besucht oder die Arena startet, verlässt die Gruppe. Mit Gruppe führt „Deploy“ zum Koop-Fenster. Ohne Waffe kommt niemand mit.
  - Außerhalb des Editors läuft das Spiel in einer Gruppe auch im Hintergrund weiter (`CoopSession.KeepRunning`), sonst flöge der Host beim Wegklicken nach 15 s raus.
- **Händler aus dem Portal** (`Trading/TraderShelves.cs`): Orhans Eintrag kommt an (Candle Stub beim Schrotthändler, 21 Münzen, Vorrat 8; 43 statt 42 Angebote). Geprüft, indem die echte Antwort des Servers durch den Spielcode lief.

### Über den echten Server geprüft (zwei Editoren, Testkonten #6NH4DY und #2K9PJT)

Einladen, beitreten, gemeinsam starten, gleiche Welt bei beiden (Prüfsumme gleich, 19 Gegner), zwei Raids. Laufzeit von Spiel zu Spiel im Mittel etwa 60 ms, 100 von 100 Nachrichten kamen beim Host an, 91 beim Gast (der Rest war beim Ablesen vermutlich noch unterwegs, nicht nachgeprüft). Leitung auf jeder Seite einmal gekappt: nach etwa 0,25 s wieder da. Am Boden und Aufhelfen in beide Richtungen. Beide tot: Endbildschirm kommt. Der längste Raid lief gut vier Minuten.

### Offen, in dieser Reihenfolge

1. **Trifft der Gast über den echten Server?** Im letzten Test schoss der Gast 24-mal aus 4 m mit freier Linie, der Gegner behielt 100 % Leben. Die Ursache ist nicht bekannt. Es kann am Testskript liegen (`fight2.cs` zielt über den Stick; auch der Host traf nichts, stand aber ohne geprüfte freie Linie). Über den lokalen Relay hatte der Gast vorher Gegner getötet. Zuerst nachstellen, wo die Schüsse landen, erst beim Host, dann beim Gast. Dann zählen, ob die Treffermeldung des Gasts beim Host ankommt: Kommt sie an, liegt es am Spielcode. Kommt sie nicht an, baut die Server-Session auf dem Testserver einen Zähler für verworfene Nachrichten ein (der Server verwirft still bei mehr als 60 Nachrichten je Sekunde, leeren Daten, über 8 KB oder leerem Zielplatz). Das Serverprotokoll beider Raids war fehlerfrei.
2. **Koop-Fenster, Knopf und Pop-up sind noch nie im laufenden Spiel angesehen worden.** Der Test am Server ging über `CoopTestStart`, also am Fenster vorbei. Ansehen und messen in 20:9, 16:9 und 4:3, mit langen Namen, leerer Liste, voller Gruppe, als Gast; besonders, ob fünf Knöpfe oben links bei 4:3 passen. Danach einmal echt durchklicken: einladen, Pop-up, Join, Start.
3. **Händlerfenster** im laufenden Spiel mit der Ware aus dem Portal ansehen, auch wenn ein Angebot verschwindet, während es ausgewählt ist.
4. **Voller Testlauf** (5 bis 10 Minuten) und die Prüfung des Player-Codes (`CompilePlayerScripts`). Beides lief seit dem Koop-Kern nicht. Bekannt rot sind genau drei: `AchievementTests.Bosses_AreTheOnesInTheCodex`, `GearModifierTests.EveryNewItem_CanBeFoundOrBought`, `LootSourcesTests.EveryContainer_IsListedOnce`.
5. **Koop noch ungeprüft:** drei Spieler, Nacht, höheres Level mit Lagern, mehrere Minuten ohne eigene Nachrichten, Anzeige am Boden und „Give up“ beim Gast, 20:9 und 4:3 im Raid, Abschiedsmeldung im Camp.
6. **Konto sofort löschen im Spiel** (Orhans Wunsch, noch nicht angefangen, Server kann es): `account_delete` mit `{confirm:true, now:true}`, gelöscht nur bei `deleted === true`. `HttpBackend.SignIn` nutzt noch `create=true` und legt nach einer Löschung still ein neues Konto an: `create=false`, sobald `CloudMark.userId` gesetzt ist; 404 heißt gelöscht. Dann Bild „This account was deleted“ mit „Start new“, erst danach die lokalen Dateien löschen. Nie mit echten Konten ausprobieren.
7. **Später:** weitere Karten für Koop (`CoopSession.CanPlay`), Gruppe nach dem Raid behalten, Gegnerleben ×1,6 und ×2,2 bei zwei und drei Spielern.

**Zum nächsten Build:** Am 26.12. um 00:28 und 00:29 UTC wies der Server noch einmal 176 Anfragen ab („Too much at once“), vermutlich von den ausgelieferten 0.7.1-Spielen. Die Behebung (`a2ec3924`) ist committet, aber noch in keinem ausgelieferten Build.

### Orhan fragen

- Passen die Koop-Regeln (30 s am Boden, Aufhelfen 4 s mit 30 % Leben, kein Beschuss untereinander, jeder extrahiert für sich, Host weg beendet den Raid)?
- Absturzberichte automatisch senden, ja oder nein?

### So testet man Koop

- Skripte und die zwei Testgeräte liegen lokal in `.claude/coop-test/` (nicht im Repo, nicht committen). In den Skripten steht oben der alte Scratchpad-Pfad (`W=`), den anpassen. Orhans Konto #NYFZGM nie benutzen.
- Zweiter Client: Multiplayer Play Mode, virtueller Spieler `mppmcf4a0428`. `vp.sh` startet ihn mit neuem Code, zurzeit ist er aus. Sein Log auf Größe prüfen, auf C: sind nur etwa 8 GB frei.
- Lokal: `python -u tools/coop/relay.py --delay 30 --jitter 15`, dann `coopstart.sh`. Echter Server: `coopserver.sh`. Der Schalter ist `EditorPrefs "Dustline.CoopTest"` (siehe `Editor/CoopTestStart.cs`), der Spielstand lebt dabei nur im Speicher.
- Die Testkonten sind zurzeit befreundet, sonst kommt `NOT_ALLOWED`. `friend.py` legt die Freundschaft an, mit einem vierten Argument entfernt es sie.
- Am Ende: Play Mode aus, Schalter löschen, `runInBackground` auf false, `vpoff.cs`. Nie Play Mode, solange `EscapeDustline.exe` läuft.

## 25.12. nachts, PC: Konten, Freunde und Post am echten Server

- **Das Spiel braucht beim Start über `Boot` jetzt eine Verbindung.** Adresse und `server_key` stehen in `Resources/ServerConfig.asset` (von Orhan freigegeben). Das ist der Entwicklungsserver. Eine Domain kommt erst kurz vor dem Release, dann nur das Feld `host` ändern.
- **Fertig in `Scripts/Online/`:** Anmelden, Spielstand auf dem Server, Name und Ort, Freunde (Fenster im Profil), Post vom Server (`mail_list`, nach dem Start und jede Minute im Camp), Verbindungsbilder im Stil des Spiels. `HttpBackend` spricht mit Nakama über HTTPS, ohne Paket. Felder und Fehlercodes stehen in Plan 1 und Plan 5, der Überblick in Plan 0.
- **Konto auf einem anderen Gerät offen, abgemeldet oder Stand im Portal wiederhergestellt:** Das Bild "Playing elsewhere" hat den Knopf "Play here". Danach vergleicht das Spiel die Stände neu (`OnlineService.Recheck`), genauso nach jeder Wiederverbindung. Ohne eigene offene Änderungen übernimmt es den Serverstand still und lädt das Camp neu, sonst fragt es. Ein laufender Raid geht immer zu Ende.
- **Ohne echten Server testen:** Menü Dustline > Online > Play with a fake server, dann `Boot` starten. Danach `cloud.json` und `save.before-online.json` neben dem Spielstand löschen, sonst hält das Spiel den nächsten Start für ein fremdes Konto und fragt nach.
- **Geprüft:** alle Aufrufe am echten Server mit Testkonten, zweimal Start bis ins Camp mit Orhans Stand, und mit dem Testserver "Play here", stille Übernahme, Konflikt mit der Wahl "Your account", Sperre und Ankunft eines Briefs. Die Bilder in 20:9, 16:9 und 4:3 angesehen und gemessen. Nicht gesehen: das Bild "Update needed" und eine Übernahme mitten im Raid.
- **Name:** Lehnt der Server einen Namen ab oder setzt ein Admin ihn zurück, übernimmt das Spiel den Namen des Servers und sagt es dem Spieler (`NameSync`). Nur mit Tests geprüft, die Meldung im Camp ist noch nicht angesehen.
- **Basisbesuch:** Freunde > Visit. `VisitSession` läuft auf einer Kopie des eigenen Stands mit den Gebäuden des Freundes, ohne `SaveService`: nichts wird gespeichert oder hochgeladen. `VisitScreen` ersetzt den `HubScreen`, der Besitzer steht mit eigenem Aussehen im Camp. Am echten Server mit zwei Testkonten geprüft (Fremde bekommen `NOT_FOUND`), im Spiel nur mit dem Testserver. Der Gruß fehlt.
- **Clans:** Character > Clan (`ClanWindow`, `Online/Clans.cs`, Testserver in `FakeClans.cs`): suchen, gründen, beitreten, einladen, Rollen, entfernen, besuchen, melden. Am echten Server mit zwei Testkonten durchgespielt. Gründen kostet 2500 Coins (`Clans.FoundingCost`), ein vorläufiger Wert. Wappen zeichnet `ClanBadge`; seine Listen dürfen nur hinten wachsen, die Nummern liegen auf dem Server.
- **Clan-Chat:** `Online/Chat.cs` und `ClanWindow.Chat.cs`, Testserver in `FakeChat.cs`. Regeln vor der ersten Nachricht, Antippen einer Nachricht zum Melden oder Blockieren, Stummschaltung, Schalter in den Einstellungen. Fragt alle 3 s bei offenem Chat, sonst alle 30 s im Camp (roter Punkt). Fremder Text nur über `Plain` (ohne Rich Text). Am echten Server mit zwei Testkonten geprüft. Mit Handytastatur noch nicht ausprobiert. Global-Chat ist im Spiel nicht eingebaut.
- **Melden und Bug-Reports:** Spieler melden geht an Freunden, Clan-Mitgliedern, Clans und Chat-Nachrichten, mit Grund und freiem Text (`ReportPopup`). „Report a bug“ lädt Bild (JPEG, höchstens 1280 px) und Text hoch (`Online/BugUpload.cs`, `bug_report`); ohne Netz wartet der Report als `upload.json` in seinem Ordner. Reports ohne diese Datei stammen von vor dem Update und werden nie gesendet. Absturzberichte gehen nur raus, wenn der Schalter im Report-Fenster an ist (`GameSettings.sendCrashes`, Standard aus, Orhan ist gefragt). Diesen Weg hat noch kein Handy-Build geprüft.
- **Konto löschen, Durchsage, Geschenke:** Einstellungen, „Delete account“ (`AccountWindow`, `Online/AccountDeletion.cs`): zwei Tipper, 14 Tage Frist, „Keep my account“; solange die Frist läuft, öffnet das Camp das Fenster einmal je Start. Durchsage vom Server (`BannerBox`, `BannerLine`) in Camp und Raid, kommt mit `presence_set` (höchstens eine Minute später), wartet auf 5 s Ruhe im Kampf, auf offene Fenster und auf den aufgeklappten Auftrags-Hinweis. Briefe zeigen alle Geschenkarten (`GiftWindow.RewardView`). **Offen:** Nach der endgültigen Löschung liegt der Spielstand noch auf dem Gerät; ungeprüft ist, was das Spiel dann beim nächsten Start macht (neues Konto, alter Stand).
- **Koop, Etappe A (Umbau ohne Netz):** Schritt 1 fertig. `RaidPlayer` hält alles, was ein Raid für einen Spieler führt (Körper, Rucksack, Ausrüstung, Safe, Buffs, Kills), `RaidManager.Players` kennt alle, `Players.Local` ist der Spieler dieses Geräts; `RaidManager.Player`, `Gear`, `Kills` und Co. meinen immer den. Gegner fragen `RaidPlayers.NearestBody`, nach einem Treffer gehen sie auf den Schützen (`KillCredit.Killer`). `GearEffects`, `FloorTracker`, Kamera, Geräusche und alles, was den eigenen Körper verletzt, bleiben mit Absicht beim lokalen Spieler, weil das jedes Handy selbst rechnet (Plan 7, „Wer entscheidet was“). Als Nächstes: Karten-Ereignisse und Gegner-Fähigkeiten einordnen, zählenden Zufall trennen.
- **Koop, Schritt 2 und Zufall fertig:** „Im Bild“ und Abstände fragen alle lebenden Spieler (`RangedEnemy.IsOnScreen`, `IsOnScreenOf`, `RaidPlayers.NearestTo`). `RaidThings` gibt Kisten, Türen und Fässern feste Nummern mit Prüfsumme, auf allen 12 Karten ohne Doppelte. `RaidDice` ist der eine Startwert je Raid: `RaidDice.Of(scene, name)`, nie wieder `TickCount`; mit `RaidVariants.ForcedSeed` ist ein Raid wiederholbar. **Noch offen in Etappe A:** Test mit zwei Spielern im Play Mode für Schritt 2, Wiederholbarkeit im echten Raid ansehen. **Vor Etappe B braucht es Orhan:** Projekt mit Unity Cloud verbinden (Relay) und die Spielregeln aus Plan 7 entscheiden.
- **Erster Test mit Freunden (25.12.2026), Funde behoben:** Gold aus dem Portal verschwand, weil `SettingsApplier` und `BugReporter` den Spielstand vor der Anmeldung laden und `Settle` danach den alten aus dem Speicher weiterspielte; jetzt immer `OnlineService.TakeServer(cloud)` (vergisst den Stand im Speicher). „Playing elsewhere“ kam von Portal-Änderungen, die das Gerät abmeldeten; Vertrag neu: `presence_set` liefert `saveRev`, `save_get` liefert `byAdmin`, der Server meldet nicht mehr ab (Server-Commit 7725d2f8, **auf dev erst nach Orhans Ja**). HTTP 500 und 429 trennen nicht mehr, eine Anfrage ohne Leitung holt sie zurück, Fehler stehen im `Player.log`. Freunde, Clan, Post und Anwesenheit alle 20 s. „Take all“ bleibt stehen, Rollen im Camp (`HubController.Roll`). Im Play Mode mit dem Testserver geprüft (26.12.): Rollknopf links neben dem Aktionsknopf (20:9, 16:9, 4:3, nichts verdeckt, auch beim längsten Text), „Take all“ bewegt sich 0 px, Münzen aus dem Portal kommen im Camp ohne Rückfrage an und bleiben nach dem nächsten Hochladen. **Gegen den echten Server erst nach dessen Update prüfbar.** Cheats: Server markiert nur Sprünge, verhindern erst mit Plan 4.
- **Freunde, Clan und Chat sichtbar gemacht (26.12.2026):** `Online/SocialNews.cs` vergleicht die Listen des Servers und sagt, was offen ist (`Next`) und was es zu melden gibt (`TakeWords`); `UI/Hub/AskCard.cs` ist das Pop-up im Camp (Anfrage, Clan-Einladung, Beitrittswunsch; erst wenn die Figur steht, „Later“ gilt bis zum Neustart). Vier Knöpfe links oben (Quests, Friends, Clan, Chat) mit Zahl, Stil `Resources/UI/Social.uss`. **Clan-Post** (`clan_post`, 50 Münzen, Shop > Build, Platz im Departure-Viertel): Modell `tools/blender/camp/clan_post.py`, Symbole und Schild `tools/textures/social_icons.py`, Asset `Editor/ClanPostBuilder.cs`. Geprüft: `SocialNewsTests`, im Spiel in 3 Formaten, und zwei Testkonten gleichzeitig am echten Server (Anfrage, Einladung, Beitritt, Chat). Nicht gebaut: Chat zwischen zwei Freunden (auch am Server nicht, siehe Plan 6), Abfragen während eines Raids. **Neuen Build erst, wenn Orhan alles für fertig hält** (Ansage vom 26.12.); `Builds/Windows/EscapeDustline-0.7.1` ist ein Zwischenstand und nicht ausgeliefert.
- **Clan-Fenster fragte endlos (26.12.2026, in 0.7.1, behoben in 0.7.2):** `Clans.Changed` baute das Fenster neu, und das lud beim Aufbau sofort wieder. `Load` meldet jetzt nur noch Unterschiede, und die Uhr zum Neuladen hängt nicht mehr an der Seite. Grenze am Server: 240 Aufrufe pro Minute und Konto.
- **Lager (26.12.2026):** 12 Spalten breit, wächst in Zeilen. `SaveData.storageColumns` 0 heißt alte Form, dann packt `GameState.RestoreOldShape` neu.
- **Windows-Build 0.7.0** (25.12.2026) liegt in `Builds/Windows`, ZIP ohne den Ordner „DontShipIt“. Die `.exe` hat eine eigene Geräte-ID, also ein anderes Konto als der Editor, aber **denselben Speicherordner**: nie Play Mode im Editor, solange die `.exe` läuft.
- **Als Nächstes:** Was nach der endgültigen Löschung auf dem Gerät passiert, Gruß beim Besuch (braucht den Server), Handy-Build gegen den Server, dann Koop nach Plan.
- **Offen:** Geräte-ID in Keychain und Keystore (bis dahin ist das Konto nach einer Neuinstallation weg), ein Handy-Build gegen den Server. `ConnectScreen` und `OnlineService` haben keinen eigenen Test.
- **Admin-Portal:** kompletter Plan in `Multiplayer/plaene/03-admin-portal.md` mit 03a bis 03c. Den Bau macht die Server-Session auf dem Branch `online-server`.
- **Loot-Knopf:** im Kampf aus, 1,25 s nach dem letzten Schuss wieder da (`FightPause`).
- **Credits:** Einstellungen > Credits. Namen trägt Orhan in `Assets/_Project/Resources/Credits.txt` ein.
- **Regen:** zog in Häusern über den aufgeschnittenen Raum, behoben (`WeatherDirector.SeenBehind`). Im Sturm in neun Häusern gemessen: höchstens ein Tropfen vor dem Raum.
- **Große Karte:** Alle Namen (Ausgänge, Quests, Events, Schlossräume) teilen sich den Platz über eine gemeinsame Suche (`MinimapView.PlaceNames`, `MinimapMath.FreeSide`). Vorher lagen in Old Tungelheim und Harvest Namen übereinander oder auf einem Schloss. Elf Karten mit allen Bossen gemessen und angesehen: nichts überdeckt, nichts ragt aus der Karte. Signal Mountain hat noch kein Kartenbild.
- **Spieltest im Editor:** Hollow Mine (alle Kisten und Ausgänge erreichbar, vier Events starten, 58 bis 60 fps), Signal Mountain (zehn Orte, 59 bis 60 fps, zwei Punkte im Hotel ohne Laufweg, vermutlich weil sie im verschlossenen Raum liegen, nicht einzeln geprüft), Blackpine im Schneesturm (60 fps, Kartenschrift lesbar). Keine Fehler im Log. Kleinigkeit in Hollow Mine: Eine Event-Kiste kann bei (-2,4 | -10,5) im Laufweg der Gegner stehen.
- **Tests:** voller Lauf 3639 von 3642, rot nur die drei bekannten von Signal Mountain.
- **Ton** von Schneesturm, Regen und Donner hat noch niemand mit dem Ohr geprüft.

## 25.12. spätabends, PC: Loot, Boss-Chance, Schneesturm, Kartenschrift (Branch `signal/map`)

- **Boss-Chance (Wunsch von Orhan):** Jeder Boss ist auf jeder Karte in 40 % der Raids da, vorher immer (`BossPresence.Chance`). Gewürfelt wird in `RaidVariants` für jeden Boss einzeln, also in Industrial dreimal. Keine Ausnahme für Boss-Quests und den Boss der Woche. Ist er weg, bleibt sein Trupp ohne ihn, und der Schädel fehlt auf der Karte. Der Tresor des Foreman geht dann nur bei Stromausfall auf.
- **Signal Mountain:** Die Szene hat noch kein `RaidVariants`. Ohne das gibt es dort keine Boss-Chance, beim Inhalt (Schritt 5) mit einbauen.
- **Loot:** Kisten, Events und Bosse etwas besser (`LootControl.asset`). Schlüsselräume (`fill` 2,73) und Gegner (1,35) standen schon verändert in der Datei, vermutlich von Orhan im Fenster eingestellt, und blieben so.
- **Events:** Ihr Bonus zog nur Episches und Legendäres, auf frühen Karten wurde das zu Schrott. Bis Beute-Stufe 4 kommt er jetzt aus `Loot_Tier2` (`EventLoot.BonusFor`).
- **Simulation (100 Raids):** mit den Loot-Werten allein Level 21,2 und 97.300 Münzen verdient; mit 40 % Bossen Level 20,5 und 85.100. `real.js` lief unter Windows nicht (CRLF), behoben.
- **Karte:** dunkle Fläche hinter allen Namen der großen Karte (`MinimapView.Plate`), Schlüsselräume fast weiß.
- **Schneesturm:** eigene Werte (`WeatherLook.Of(kind, snows)`), eigene Windschleife `blizzard_wind`. **Geschütz** hält die Nebelgrenze ein (`RangedEnemy.HazedFrom`).
- **Sounds:** Regen und Donner fehlten in `SoundLibrary.asset` und in der Sound-Liste, beides ergänzt.
- **Tests:** voller Lauf mit allem davon 3506 von 3509, rot nur die drei bekannten von Signal Mountain.

## Stand 25.12. abends, Mac (Branch `signal/map`)

Orhan hat pausiert. Das Hauptprojekt steht auf `signal/map`, der Arbeitsordner `agents-0.6.1/world` ist losgelöst (detached). Vorschaubilder: `~/Dustline/Signal_Mountain_Vorschau/` (1 bis 31).

### Fertig in dieser Session

- **Hotel Longwave:** drei Etagen, zwei Treppen, drei Eingänge, drei Schlossräume (Kitchen Store, Hotel Safe, Room 207), eigene Wachen. Im Editor gespielt: alle Treppen und Türen begehbar, Schlösser öffnen, Tresore stehen frei.
- **Tresore** suchen in jedem Schlossraum zuerst Plätze mit mehr Abstand (`KeyDirector`).
- **Wetter für alle Karten** (`Scripts/Raid/Weather/`): sonnig, bewölkt, Nieselregen, Regen, Sturm, Nebel. Ein Wetter für die ganze Region, bleibt 1 bis 4 Raids, steht im Spielstand (`GameState.Weather`). Übergänge und Dauer: `WeatherPlan`. Werte für Licht, Tropfen und Sicht: `WeatherLook`.
  - Blackpine Forest bekommt statt Regen Schnee, Hollow Mine liegt unter Tage und hat kein Wetter. Tutorial und Arena haben immer Sonne.
  - Nebel: Gegner sehen und schießen höchstens 8 m weit (`RangedEnemy.Haze`). Gemessen: 78 Schüsse im Nebel, der weiteste aus 7,97 m; bei Sonne bis 10,5 m.
  - Anzeige mit Symbol in der Kartenauswahl. Symbole zeichnet `tools/ui_weather_icons.py`.
  - Geräusche: CC0-Aufnahmen, Quellen in `Audio/QUELLEN.md`, Rezepte in `tools/audio/recipes.py`.
  - **Zum Testen:** Cheat-Menü, Reiter World, Abschnitt "Weather (all maps)".

### To-dos

1. **Wetter fertig prüfen**
   - Orhan testet alle sechs Arten und hört Regen und Donner an (Lautstärke wurde nie mit dem Ohr geprüft).
   - Angriffe der Bosse im Nebel einzeln ansehen.
   - Noch nicht angesehen: Nacht mit Regen und Nebel, Signal Mountain (verschiedene Höhen), Regen im offenen Haus, Blitz als Bild, Nebel zusammen mit den Events, die eigenen Nebel oder Sturm haben.
   - Bildrate auf dem Handy bei Sturm und Nebel messen.
2. **Signal Mountain, große Häuser:** The Garrison, Observatory, Power House, Cable Works. Danach die fünf Schlossräume in vorhandenen Häusern (Relay Hall, Tape Archive, Concert Hall, Radio Museum, Bunker). Entwurf: `superpowers/specs/2026-12-25-signal-mountain-dichte-design.md`.
3. **Dichte:** jetzt 23 Gebäude, Ziel mindestens 40, dazu Mauern und Höfe. Schlüssel sollen bevorzugt im Nachbarhaus liegen (noch nicht gebaut).
4. **Schritt 5, Inhalt:** Gegner und Kisten, vier Ausgänge, besondere Items, Trophäenwand und Erfolge, Quests, sechs Events, Bosse auf die Karte setzen, Karte überall eintragen. Mit den Ausgängen wird aus `RaidMap.Draft` `Scene`.
5. **Schritt 6:** Minimap, Handy-Messung, voller Testlauf. Dann Merge nach `feedback-paul-5` und Android-APK (Version über 0.7.0, Eintrag in `devlog/CHANGELOG.md`; dabei Backup, Vibration und Absturzbericht am Handy prüfen).
6. **Kleinigkeiten:** Rote Ansagen des Announcers sind auf rotem Boden schwer lesbar. `Acc_AnnouncerPapers.fbx` einmal neu exportieren. Musik im Hafen anhören. Das Schild am Hotel ist etwas schmaler als sein Text. Schlösser wurden nur per Skript geöffnet, noch nie mit einem echten Schlüssel aus der Tasche.

### Testlauf

Voller Lauf nach dem Wetter läuft noch, Ergebnis folgt. Vor dem Wetter: 3492 von 3495 grün.

### Stolperfallen

- Vor und hinter jeder Treppe 2 m Platz lassen, sonst reißt der Laufweg für Gegner ab. Der Kartenbau meldet dann "no whole path".
- Gegner für Bilder nicht mit `enabled = false` ruhigstellen: Sie fallen aus `RangedEnemy.Active`, und der FloorTracker versteckt sie nicht mehr.
- Schlösser auf der unfertigen Karte brauchen `RaidMap.Draft`.
- Das ffmpeg auf dem Mac kann kein Vorbis schreiben. `tools/audio/master.py` nimmt dann das Python-Paket `soundfile`.

## 25.12. nachts, Mac: Signal Mountain, Gelände und drei Bosse (Branch `signal/map`)

- **Stand:** Gelände, drei Sender, Stimme und Suchscheinwerfer stehen, dazu The Lineman, The Weatherman und The Announcer mit Modellen, Prefabs, Beute und Trophäen als Items. Entwurf: `superpowers/specs/2026-12-25-signal-mountain-design.md`. Bilder: `~/Dustline/Signal_Mountain_Vorschau/`.
- **Im Play Mode gesehen (Editor, unverwundbarer Spieler):** Lineman mit Sicherung, Absturz und Schüssel-Strahl; Weatherman mit Blitzableiter, Ballonseil und Nebel; Announcer mit Ansagen, Dead Air und Final Bulletin; Tod aller drei.
- **Danach geändert und im Spiel nachgesehen:** Ansagen erscheinen über dem Spieler, wenn der Announcer außerhalb des Bildes steht (`AnnouncerBoss.Say`); Lebensbalken versteckter Bosse ist aus (`EnemyHealthBar.Hidden`); Ballonhalle weiter weg von den Blitzableitern.
- **Karte ist noch gesperrt:** Eintrag in `RaidMaps` besteht, Szene und Einbindung folgen. Voller Testlauf 3486 von 3490. Rot bis Schritt 5: `AchievementTests.Bosses_AreTheOnesInTheCodex`, `GearModifierTests.EveryNewItem_CanBeFoundOrBought` (Trophäen-Paare fehlen), `LootSourcesTests.EveryContainer_IsListedOnce` (Leichen der drei Bosse fehlen in der Liste). `CampPathsTests.WholeCamp_RebuildsFastEnoughForAPhone` riss im vollen Lauf die Zeitgrenze (20,9 statt 12 ms), allein grün.
- **Offen (Schritt 5):** Gegner, Kisten, Ausgänge, besondere Items, Trophäenwand und Erfolge, Quests, Schlüsselraum, sechs Events, Wetter, Bosse auf die Karte setzen. **Schritt 6:** Minimap, Handy-Messung. Schwierigkeit und Bildrate sind nicht geprüft (im Editor einmal 5 bis 10, nach Neustart des Play Mode 49 bis 59 Bilder pro Sekunde, Ursache offen; Handy ungemessen). Rote Ansagen des Announcers sind auf rotem Boden schwer lesbar.
- **Kleinigkeit:** `Acc_AnnouncerPapers.fbx` einmal neu aus `tools/blender/signalboss/announcer.py` exportieren.

## 25.12. nachts, Mac: Vibration, Trophäenwand, Kontrakte, Backup (Branch `feedback-paul-5`, hier weitermachen)

Reihenfolge von Orhan freigegeben: 1 Vibration/Trophäen/Story-Orte, 2 Kontrakt-Raids und Boss der Woche, 3 Backup und Absturzberichte, 4 Signal Mountain. 1 bis 3 sind gebaut.

- **Vibration** (`Core/Haptics.cs`): nur schwerer Treffer (ab 30 % Leben), Boss tot, eigener Tod; schwach, höchstens alle 25 s. **Am Handy nicht geprüft.**
- **Trophäenwand** am Feuer (`Hub/TrophyWall.cs`) und vier Orte im Camp, die nach den Händler-Geschichten erscheinen.
- **Kontrakt-Raids** (`Raid/Contracts/Contract.cs`, ab Level 10): sechs Regeln, höchstens drei zugleich, Hitze 1 bis 5 je Karte. Je Hitze +10 % Funde und XP. Die nächste Stufe öffnet nach einem Raid mit 5 Kills und Extraktion.
- **Boss der Woche** (`WantedBoss.cs`): einmal je Woche 500 Coins und 5 Kristalle, Trophäe zu 50 statt 25 %.
- **Alter Fehler behoben:** +20 % Leben der Gegner bei Nacht kam nie an, `RangedEnemy` setzte den Haken beim Start wieder zurück. **Nacht-Raids sind jetzt spürbar schwerer als bisher getestet.**
- **Wirtschaft:** `real.js` rechnet Hitze mit. Nach 100 Raids immer mit Hitze 5: 8 % mehr Münzen, 2,7 Level mehr.
- **Backup:** fünf Tageskopien des Spielstands (`SaveBackups/`). Auf Android gehen nur die Spielstände ins Google-Backup (`Editor/AndroidBackupRules.cs`), die Bilder der Fehlerberichte hätten die Grenze von 25 MB sprengen können. **Greift erst im nächsten APK, dort prüfen.**
- **Absturzberichte** (`Core/CrashWatch.cs`): bleiben auf dem Gerät, der nächste Start legt den Bericht an. Nur im gebauten Spiel aktiv, im Editor nicht. Es wird nichts verschickt.
- **Signal Mountain:** Entwurf in `superpowers/specs/2026-12-25-signal-mountain-design.md`, wartet auf Orhans Ja zu Boss und Geschichte.
- **Musik für Rust Harbor:** zehn CC0-Stücke liegen in `~/Dustline/Musik-Auswahl/hafen/index.html`, Orhan nennt drei bis vier Nummern. Danach APK.

## 25.12. abends, Mac: kleine Baustellen (Branch `feedback-paul-5`)

- **Zielhilfe:** prüfte die Sicht 2 m über dem Boden und zog auf Gegner hinter mannshoher Deckung. Jetzt auf der Höhe der Kugel, 1,4 m (`AimAssist.Reaches`).
- **Panzer von Bullnuss nachgemessen:** 16,9 s mit Burst Carbine, immer nur von vorn (vorher 33 s, Ziel unter 20). Die anderen Panzer in Old Town: 26,6 s (viele Schüsse daneben) und 28,9 s (Champion, 768 Leben).
- **Ragdoll in Häusern:** 24 Raider auf Treppen, in Obergeschossen und an Wänden in Old Town; einer überlebte die Granate. Von 23 Körpern liegen 22 sauber, bei einem steckt ein Arm in der Deckenkante am Treppenloch (nur Optik, so gelassen).
- **Wirtschafts-Simulation:** rechnet mit Loot Control und den 5 % XP, `real.js` läuft wieder (brach ab, weil der alte Stand Hollow Mine nicht kennt). Mit dem Spiel verglichen: 14 von 16 Fällen auf rund 3 %, die Leiche von The Mori liegt 5 bis 8 % zu hoch (vermutlich passt im Spiel nicht alles ins Raster). Events fehlen in der Simulation.
- **Rust Harbor:** Kartenbild und Weltkarte sind fertig. Eigene Musik fehlt weiter, dafür braucht es Aufnahmen von Orhan.

## 25.12. abends, Mac: Ragdoll beim Sterben (Branch `feedback-paul-5`)

- **Raider und Scavs** werden beim Tod sofort schlaff und fallen in Schussrichtung (Pistole rund 0,5 m, Schrot bis 2 m, Granate rund 5 m). **Bosse** beginnen mit ihrer Todesanimation (0,6 s, Warlord und Captain 0,2 s) und sacken dann zusammen.
- **Eigene kleine Simulation statt Unity-Physik** (`RagdollSim.cs`, 15 Kugeln): Fast alle Abfragen im Spiel treffen alle Layer, echte Collider an Leichen hätten Schüsse, Sicht und Laufwege blockiert. `CharacterRagdoll.cs` setzt die Knochen, das Objekt folgt der Hüfte, also bleibt die Beute beim Körper.
- **Kosten:** rund 0,035 ms pro Körper und Schritt im Editor, kein Speichermüll, nach höchstens rund 3 s (im Fallen 6 s) Schluss. Gleichzeitig: Low 1, Medium 3, High 4 (`GraphicsKnobs.Ragdolls`), ein Boss darf einen mehr. Wer keinen Platz bekommt, stirbt mit der alten Animation.
- **Stellschrauben:** `CharacterRagdoll.Kick` (Wucht der Kugeln), der Faktor 0,75 in `CharacterRagdoll.Blast` (Granaten), `BossDelay`.
- **Im Play Mode geprüft:** Raider, Scav, Tank, Rifleman, Bomber und alle 13 Bosse, dazu Tod bei angehaltener Zeit.
- **Nicht geprüft:** Handy. Waffen in der Hand haben keine eigene Kollision, lange können in den Boden ragen.

## 25.12. nachmittags, Mac: Orhans Test von The Mori (Branch `feedback-paul-5`)

- **Schüsse aus dem Lauf:** `LampmanMath.GunShot`, vom `MuzzlePoint` der Waffe leicht nach unten auf Körperhöhe. Im Play Mode an 21 Schüssen gemessen.
- **Trümmer schneller:** `ShellWarn` 1,15 statt 1,5 s. Unter 1,11 s kommt man zu Fuß nicht mehr heraus (`LampmanTests`).
- **Dunkle Bodenplatten in der Mine:** bis zu 7 Lampen trafen eine Platte, 4 waren erlaubt. `MineAmbience` hebt die Grenze nur für diese Karte auf 8 (`GraphicsApplier.MapLights`), Bodenplatten jetzt 4 statt 8 m. **Bildrate am Handy nicht geprüft**, vor allem auf Low (vorher 2 Lampen).
- **Pfützen, Wege, Vögel:** Pfützen rund mit feuchtem Rand, Wege laufen in der Arena aus, keine Vögel unter Tage (`LifePlan.HasBirds`). Orhan hat nicht gesagt, welche Kartenfehler gemeint waren.
- **Base:** „QUESTS“ sitzt im runden Knopf.
- **Entschieden:** Häufigkeit der Events bleibt, NPCs bleiben vorerst, Kamera beim Mori bleibt (so verstanden).

## 25.12. nachmittags, Mac: Pauls Beute-Wünsche (Branch `feedback-paul-5`)

- **Stand:** baut auf `mine/integration` auf, lokal, nicht gepusht, keine Version gebaut.
- **Beute-Steuerung:** Menü `Dustline > Loot Control`, gespeichert in `Resources/LootControl.asset`. Reiter für Kisten, Schlüsselräume, Events, Gegner, Hausbewohner und Bosse, dazu jede Kistenart einzeln. Regler: Extra-Dinge, Wie voll, Glück, jede Seltenheit. Die Vorschau öffnet jede Kiste 600-mal mit dem Code des Spiels. Kein Builder überschreibt die Werte. Neue Kistenarten kommen beim Öffnen des Fensters dazu.
- **Grundlage bleibt:** Beute-Tabellen und `LootLevels.cs` (was es auf einer Karte überhaupt gibt).
- **Werte jetzt (Verkaufswert, gerechnet):** Kisten rund +2 bis +7 %, Gegner +6 %, Events +15 bis +31 %, Bosse +5 bis +24 % (mehr auf schweren Karten). 5 % mehr XP überall (`GameState.XpGain`).
- **Gerufene Abwürfe:** Marke „Your drop“ auf beiden Karten, bis die Kiste leer ist (`SupplyPlane.CalledAt`).

## 25.12. nachmittags, Mac: Hollow Mine und The Mori (Branch `mine/integration`)

- **Stand:** Karte 11 ist gebaut und spielbar, lokal auf `mine/integration` (enthält `feedback-0.6.1`), nicht gepusht, keine Version gebaut. Plan und Zahlen: `docs/superpowers/specs/2026-12-25-hollow-mine-design.md`, `MinePlan.cs`.
- **Boss nach Orhans Beschreibung:** Gewehr, Nachladen (ruhig), Strahl, Schwenk, Artillerie, Lampe kühlt ab (ruhig, 25 % mehr Schaden). Bei 50 % „Eternal Death“: dunkel, sechs Steine, dreimal 5 s Zielen und tödlicher Strahl, der Stein zerbricht. Werte in `LampmanPlan.cs`.
- **Im Play Mode geprüft:** alle Zonen angesehen, vier Ereignisse einzeln ausgelöst (Cheat-Tab Events), Aufzug gerufen; Boss mit Bot: hinter dem Stein dreimal überlebt, ohne Deckung sofort tot, danach Licht und Felsen wieder da. 58 bis 99 Draw Calls im Editor.
- **Dabei behoben:** Kristalle leuchteten nicht (URP nimmt `_EMISSION` weg, wenn das Flag `None` ist), Gewehr schoss über den Spieler, harte Lichtkanten am Boden, graue Kästen über den Steinen, große Bosse bemerkten den Spieler erst, wenn ihre Mitte im Bild war (`RangedEnemy.InPicture`, gilt für alle Bosse).
- **Schädel auf der Karte:** bleibt beim Zuhause des Bosses, rot bei Sichtkontakt, sonst grau (auch vor der ersten Begegnung).
- **Captain:** Granaten unverändert. Gemessen: Ausweichrolle und weiterlaufen 0 Treffer, stehen bleiben 2 von 3 und 4 von 5.
- **Neubauen, Reihenfolge:** Build Economy Content, Quest Items, Keys, Blueprints, Mine Enemies, Economy Content noch einmal, Mine Content, Destructibles, Hollow Mine.
- **Nicht geprüft:** Kampf von Hand mit normaler Ausrüstung (Leben 1700 ist geschätzt), Leibwachen im Kampf, die zwölf Quests im Spiel, Klang der Ereignisse, Bildrate am Handy. In der Arena steht der Boss auf 10 m schon am Bildrand.

## 25.12. mittags, Mac: Pauls Feedback zu 0.7.0 (Branch `feedback-0.6.1`)

- **Stand:** sechs Bereiche zusammengeführt (`fb5/…`), lokal, nicht gepusht, keine Version gebaut. Voller EditMode-Lauf: 3235 von 3235 grün. Pauls Fotos liegen nur lokal in `Feedback/runde4/`.
- **Tutorial:** lose Hölzer sind fest (`TutorialSolids.cs`), neuer Schritt 7 von 8 erklärt die Karte; bei offener Karte steht der Text auf der Karte (`MinimapView.SetCaption`).
- **Camp:** Textfelder bleiben über der Tastatur (`KeyboardFit.cs`, im Editor `KeyboardFit.TestKeyboard = true`), lose Dinge rücken beim Bauen zur Seite (`CampRoom.cs`), Quest-Knopf ist immer da.
- **Lager:** nutzt die ganze Breite, scrollt nur nach unten (`StorageFold.cs`), Details als Streifen.
- **Items:** Munition an Waffen und umgekehrt (`AmmoGuide.cs`), Infokarte mit Fundorten (`ItemInfoCard.cs`, `Resources/LootSources.asset` ist von Hand gepflegt), bis zu drei Dinge verfolgen (`GameState.Tracking.cs`).
- **Karte:** Schädel folgt dem Boss nach der ersten Begegnung, Schloss oder blauer Schlüssel an verschlossenen Räumen (`LockMark.cs`).
- **Raid:** lauter Ausgang mit Sirene und Kampfmusik (`ExitSiren.cs`), Türen sind beim Öffnen fest (`DoorSweep`), Orte in Häusern zählen nur im Haus (`QuestRaidDirector.HouseOf`), Gegner hinter Häusern als orange Figur bei freier Sicht (`OcclusionFader.People.cs`), ein sicheres gutes Teil je Schlüsselraum (`KeyPlan.PickPrize`).
- **Warlord:** hält Abstand 6 bis 10 m, 560 Leben, Werte in `WarlordPlan.cs`. **Loader:** stellt sich nicht mehr hinter Maschinen; beim Foreman fiel er einem Bot mit Burst Carbine in 13 s (Ziel unter 20).
- **Achievements:** 31 Stück mit 90 Stufen (`Scripts/Achievements/`), zusammen 14.000 Münzen und 45 Kristalle, zählen auch für alte Spielstände.
- **Im Play Mode geprüft:** Camp-Fenster in 20:9, Lager, HUD und Achievements auch in 4:3, Lager auch in 16:9; Tutorial (Hölzer, Kartenschritt); Valeria (Karte, Ausgänge, zwölf Türen, Warlord, Figur hinter Haus, Schlüsselraum); Loader in Industrial.
- **Nicht im Spiel geprüft:** echte Handy-Tastatur, Quest-Ort im Haus (nur Tests), Schlüssel- und Stundentür in Old Town, neue Marken auf den anderen Karten, Panzer von Bullnuss, Bildrate am Handy.
- **Offen:** Granaten vom Captain (Suburbs) lassen sich im ruhigeren Tempo nicht sicher zu Fuß verlassen (rund 2,3 m Weg bei 2,65 m Radius).

## 25.12. nachts, PC: Boss-Test, Version 0.7.0 (Branch `feedback-0.6.1`, hier weitermachen)

- **APK 0.7.0 (Build 14)** liegt in `Builds/Android/Dustline-0.7.0-alpha.apk` (Release, 382 MB, gleiche Signatur wie 0.6.9). Noch auf keinem Handy gestartet. Die Windows-Version ist noch 0.6.9.
- **Alle zwölf Bosse mit einem Bot gespielt** (Burst Carbine, Level 14, Godmode, fast jeder Schuss trifft): Warlord 9 s, Captain 19, Switchman 21, Powderman 23, Foreman 25, Compactor 26, Poacher 26, Bullnuss 32, Paulingo 36, Reaper 42, Dschungelmungel 44, Dynamo 53. Wachen fallen in 1 bis 5 s, nur zwei nicht: der Panzer von Bullnuss brauchte 33 s, der Loader 36 s (beim Foreman nach 150 s noch 49 % Leben, der Bot traf ihn dort selten).
- **Deshalb schwächere Platten:** `TankPlate.FrontFactor` 0,35 → 0,6, Loader `ShieldPlate.frontFactor` 0,25 → 0,5 (auch im Prefab `Enemy_Loader`, der Wert ist dort gespeichert). Gerechnet rund 19 und 18 s, **noch nicht nachgemessen**.
- **Nicht geklärt:** warum der Bot den Loader beim Foreman so oft verfehlte (70 Treffer bei 306 Schuss). Vielleicht steht dort etwas im Weg.
- **Icons:** Orhan wollte erst alle 310 Item-Icons neu, hat sich dann aber für die Gemini-Bilder entschieden. Im Spiel ist nichts geändert. Der fertige eigene Satz lässt sich mit `tools/blender/make_item_icons.py` in rund 30 s rendern (höchstens zwei Blender gleichzeitig, bei vier ging neben Unity der Speicher aus).
- **Multiplayer pausiert:** Paket 1.0 liegt auf dem Branch `online-phase1`. Weiter erst auf Orhans Ansage, für 1.1 braucht es einen gemieteten Cloud-Server.
- **Tests:** voller EditMode-Lauf nach allen Änderungen: 3116 von 3116 grün.
- **Skripte (nur PC):** `.claude/check-scripts/boss/` (`one.sh <Szene> burst_carbine`, Editor muss im Play Mode sein; vorher Spielstand sichern und prüfen, ob Orhan spielt).

## 24.12. mittags, Mac: Feedback zu 0.6.1 umgesetzt (Branch `feedback-0.6.1`, hier weitermachen)

- **Stand:** Branch von `harbor`, nicht gepusht, keine Version gebaut. Acht Bereiche zusammengeführt: Inventar, HUD, Quests, Wirtschaft, Bosse, Shop, Welt, Raider. Die Notizen des Testers liegen nur lokal in `Feedback/` (nicht ins Repo).
- **Entscheidungen von Orhan:** etwa Level 8 nach 20 Raids, wenig Beute; Quests in Linien je Person, höchstens 5 offen (Regeln in `questline-masterplan.md`, Linien in `quests.lines.json`); Bosse rufen Hilfe nur ab HARD; Raider kommen mitten im Raid nur auf HARD und VERY HARD; Season Pass 1000 Kristalle; Kristalle 4,99 bis 99,99 €; Pay-to-win ist gewollt.
- **Stellschrauben:** `Raid/DifficultyRules.cs` (Lager, Streifen, Nachzügler, Obergrenze), `Enemies/RaidThreat.cs` (Schaden, Zielen), `Economy/LootLevels.cs` (Beute, XP je Karte), `Store/StoreBundles.cs` (Inhalt der Bundles), `Raid/Life/LifePlan.cs` (Dinge zum Benutzen).
- **Neubauen:** Build Life Content, die Karten, Build Destructibles, Build Raider Specialists, Build Raider Camps, danach `Audit All Maps` und `Audit Container Reach`. Nach `Build Enemy Roster` immer Build Raider Specialists.
- **Im Play Mode angesehen:** alle Fenster im Camp, alle zehn Karten mit Lagern, Nacht in Suburbs, Rand des Tutorials, Teich in Valeria. Ein alter Spielstand lädt mit gleichem Level.
- **Noch nicht gespielt:** Bosskämpfe von Hand, Alarm und Nachzügler im Verlauf, Reaktion auf Tote, Türen im Kampf, Kauf eines Bundles, Tierbewegung, Bildrate am Handy (vor allem Checkpoint und Forest).
- **Vor dem Verkauf nötig:** Produkte in App Store und Play Store anlegen, Verträge und Steuern, Altersfreigabe, Kisten in Belgien und den Niederlanden, rechtliche Prüfung. Empfohlen: Cloud-Spielstand, sonst sind gekaufte Kristalle beim Löschen der App weg.

## 24.12. nachmittags, Mac: zweite Runde nach Orhans Test (Branch `feedback-0.6.1`)

- **Stand:** zusammengeführt sind Oberfläche, Questreihen je Person, Balance und Season Pass, Schlüssel, Raider in Häusern und Festungen, Zimmer, Kartenränder, Sounds. Nicht gepusht; Push und Handy-Version erst, wenn Orhan getestet und freigegeben hat.
- **Zimmer in Checkpoint und Harbor sind drin.** Runde drei (Branches `fb3/quests`, `fb3/view`, `fb3/valeria`) ist gemergt: Quest-Knopf (`UI/Hub/QuestInteraction.cs`, 15 s), Nachbarhäuser treten zur Seite (`OcclusionFader.Neighbours.cs`), Taschenlampe mit Schatten (`LightBlockers.cs`), Zäune (`FenceRun.cs`), 22 neue Orte in Valeria.
- **Ton beim Laden:** Das Aufräumen des Speichers hält den Audio-Thread 100 bis 140 ms an, sobald `OnAudioFilterRead` einmal lief (gemessen). Deshalb läuft der Start an `AudioOutput` vorbei (`Direct`), und bei Ladebildschirmen blendet der Limiter aus.
- **Am Handy messen:** Nacht mit Taschenlampe an und aus (neue Schattenkarte), Valeria am Platz und beim Warlord.
- **Voller EditMode-Lauf:** 2955 von 2956 grün. `BossFightTests.Threat_...` war rot, weil vorher ein Raid im Play Mode lief; nach dem Neuladen der Skripte ist er grün.
- **Plünderer:** `Enemy_Ranged` hat keine Figur, die Karten-Bauer ziehen ihn an. Für alle, die erst im Raid kommen, gibt es `Enemy_Scavenger` (`Build Raider Specialists`).
- **Entscheidungen von Orhan:** Season Pass mit dauerhaften Vorteilen (`Profile/Perks.cs`: Bauzeit -25 %, +10 % XP und mehr), starkes Teil um Raid 25; Raider Supply 500 Kristalle, einmal je Spieler; Starter Bundle 350; Extraction 8,5 s (`ExitRules.Hold`).
- **Neu beim Bauen:** `Build Keys` und `Build Raider Camps` sind nötig. `Plant Forest Around Raid Map` nicht mehr ausführen, es holt den alten Wald zurück. `Audit All Maps` meldet jetzt auch ROOM, DOOR, STAIR und INWALL.
- **Porträts** von Mara, Quartermaster und Scrap Dealer sind gezeichnet; `Render NPC Portraits` lässt sie in Ruhe.

## 24.12. spätabends, PC: Events, Kisten-Knopf, Gemini-Liste (Branch `feedback-0.6.1`, hier weitermachen)

- **Events geprüft:** Alle zehn Karten im Zeitraffer gespielt, die geplanten Events starten überall von selbst (Valeria und Suburbs je zwei). Der Tester hat 0.6.1 gespielt: dort gab es in Valeria und den Suburbs noch keine eigenen Events, die anderen Karten öffnen erst ab Level 7. Dazu war der Hinweis klein, kurz und ohne Ton.
- **Neuer Event-Hinweis:** `RaidEscalation.AnnounceEvent` statt `Announce`, kleiner Hinweis unter der Raid-Uhr für 6 s (das große Schild in der Mitte wollte Orhan nicht) mit Glocke (`harbor_buoy_bell`, Klang noch von niemandem angehört), Entfernung unter der Uhr (`MinimapView.EventLine`).
- **Kisten-Knopf „To cases“** (vorher „Sort into cases“): nimmt Beute aus dem Rucksack mit, packt die Kiste bei Lücken neu, nennt volle Kisten.
- **Festungen:** Wandteile mit gepackten Normalen ließ `CombineMeshes` weg, `RaiderCamps.Merge` entpackt sie jetzt.
- **Suburbs-Events und Heuwagen** im Spiel angesehen: starten, enden, Kiste am Schluss ist da.
- **Quests geprüft (24.12.2026):** Auf allen zehn Karten, Tag und Nacht, jede Aufgabe an einem Ort im Spiel ausgeführt (405 von 405 zählen), dazu einmal der echte Knopf mit 15 Sekunden. Die Bedingungen (Sturm, Zug, Dach …) waren dabei abgeschaltet, die prüfen die EditMode-Tests. Neu: Auch Orte zum Durchsuchen und Kämpfen und der verlangte Ausgang stehen als „!“ auf der Karte (`QuestRaidDirector.Area`). Falkenkisten und Stundentüren bleiben Rätsel ohne Markierung. Skripte: `.claude/check-scripts/quests/`. Achtung: `NavMesh.CalculatePath` meldet quer über die Industrial Zone „PathPartial“, das ist sein Suchlimit und keine Sperre.
- **Schlüsselräume behoben:** Der Schuppen hinter der Kapelle stand seit den neuen Orten in Valeria nie (neuer Platz am Friedhof, `LockPlan.KeptForHut` hält ihn frei). `harbor_stilt_key` blieb immer offen, weil die Wand einen Meter hinter dem Umriss steht (`KeyDirector.Measure` sucht jetzt weiter). In acht kleinen Räumen auf fünf Karten passten nicht alle Kisten: gesucht wird jetzt auch an Innenwänden, und was trotzdem nicht passt, liegt als Beute in den Kisten, die dort stehen. Alle zehn Karten laden ohne `[Keys]`-Warnung.
- **Lauftempo:** `World/Pace.cs` (`Walk = 0.78`, erst 0.88, Orhan wollte es noch langsamer) bremst Spieler, Gegner, Wölfe, Förderbänder und den Mähdrescher zusammen. Schwellen für Schritte und Weizen hängen daran, die Laufanimation misst das echte Tempo. Kugeln, Rolle, Boss-Angriffe und Tiere sind nicht betroffen.
- **Builds 0.6.9** (APK und Windows, 24.12.2026) sind gebaut. Die APK wurde um 23 Uhr mit neuem Tempo und den UI-Fixes neu gebaut (gleiche Nummer), die PC-ZIP noch nicht. Vor einem Build den Player-Code prüfen (`PlayerBuildInterface.CompilePlayerScripts`): Editor-Tests merken nicht, wenn Spielcode Klassen aus `#if UNITY_EDITOR` braucht. Das echte Log ist `Logs/Editor.log`.
- **Bilder von Orhan sind da und eingebaut** (94 Icons und das Porträt der Schneiderei). Quellen: `Icon Dump/sheet_*` (nur lokal, nicht im Repo), Zuordnung in `tools/sheets/mapping.json`. `tools/slice_sheets.py` stellt jetzt auch weiße Hintergründe frei (`glow`, `holes`, `stop` je Icon). Event-Symbole: `EventIcons`, Bosse: `UiKit.BossIcon`, Test: `IconTests`.
- **Kartenbilder** für Quarry, Harbor, Old Town und Checkpoint aus dem Spiel gerendert (`Resources/UI/map_*.png`).
- **Gemalt, aber noch ohne Platz im Spiel** (`sheet_07`, `sheet_09`, `sheet_10`): Bärenfalle, Streugranate, Mörser-Peilsender, neun Tag-Abzeichen, Karawane, Tauschbrett, Sammlung, Werkbank.
- **Noch im 3D-Look:** `biker_helmet` (das gelieferte Bild ist schwarz, der Helm im Spiel rot), `shock_grenade`, `welding_mask`.

## 24.12. abends: vierte Runde (Branch `feedback-0.6.1`, gepusht)

- **Als Nächstes:** alle EditMode-Tests laufen lassen (zuletzt 3075 grün, das war vor den Events; danach nur Event- und Cheat-Tests, 33 grün, und danach kam noch die Bretter-Korrektur), Suburbs-Events im Spiel ansehen, Heuwagen bis zum Ende rollen lassen (Kiste am Schluss), dann Handy-Version bauen und die Bildrate messen. Merge nach `main` erst auf Orhans Ansage.
- **Events in Valeria und Suburbs:** je 5, zwei pro Raid (`Raid/Valeria`, `Raid/Suburbs`, `Raid/Places`). Alle fünf in Valeria liefen im Spiel, die in Suburbs hat noch niemand gesehen. Heuwagen und Eiswagen fahren verstreute Bretter um (`PlaceRide.Smash`). Zum Testen: Cheat-Menü, Reiter Events.
- **Beobachten:** ob das Knacken beim Laden noch einmal kommt, und wenn ja, wann genau.
- **Baupläne** (`Economy/BlueprintPlan.cs`, `Build Blueprints`): 10 Stück, lernen im Lager, Rezept braucht Schmiede-Level. `EconomyContent.cs` nicht neu erzeugen, der Generator kennt den Stand nicht mehr. Wer noch auf Dietrich oder Schatzkarte wartet, bekommt Rauch- oder Blendgranate (`QuestBook.Instead`).
- **Leute in Häusern:** Anteil je Schwierigkeit in `DifficultyRules.Homes`; Valeria gemessen 10 von 24 Häusern, Suburbs 22 von 54. Wer weiter als 30 m weg ist, schläft.
- **Tiere** prüfen Boden und Weg gegen Dinge ohne Collider (`Raid/Maps/AnimalGround.cs`).
- **Ton:** Nur noch ein AudioListener (`Editor/OneListener.cs`), 0,7 s Stille nach jedem Ladebildschirm.
- **Quest-Knopf** klein über der Waffe (`RaidHudLayout.ActionWidth/Height`).

## 24.12. abends: Verlust beim Tod und der Name im Camp (Branch `fb4/loss`)

- **Verlust beim Tod** (`Profile/GearLoss.cs`, alle Zahlen dort; Anwendung `GameState.LoseGear`): Jedes getragene Teil würfelt für sich, 30 %, höchstens 2 je Tod, unter Level 5 höchstens 1. Im Tutorial und in der Arena nichts. Der Rest nutzt sich wie bisher um 25 % ab. Skins und Outfits sind nie betroffen.
- **Kein Neuwürfeln:** Der Zufall (`raidSeed`) steht ab dem Raid-Start im Spielstand. App schließen kostet genau dasselbe wie sterben.
- **Waffe weg:** Visier und Schalldämpfer würfeln selbst; was davon übrig ist, geht ins Lager.
- **Nie ohne Waffe:** Ohne brauchbare Waffe in Hand, Lager und Rucksack leiht das Camp eine Scrap Pistol (mit 30 Schuss, falls keine da sind). Geliehene Pistolen (`lentPistols`) verkaufen sich für 0. Die Startpistole würfelt nicht, wenn sie die letzte Waffe ist.
- **Simulation** (`real.js`, 600 Läufe): Level und Einkommen unverändert (Level 7,9 nach 20 Raids), je Tod im Schnitt 1,2 Teile. Auch bei 30 % Toden bleiben Level und Einkommen gleich, getragen werden nach 20 Raids 2,1 statt 2,7 seltene Teile.

- **Der Name:** Nach der ersten Ankunft fragt Mara einmal nach dem Namen (`UI/Hub/Windows/NameWindow.cs`, Regeln `Profile/NameIntro.cs`, gespeichert als `nameAsked`), noch vor Skillpunkt und Camp-Schritten. Überspringen lässt „Survivor“. Alte Spielstände ohne eigenen Namen werden in einem ruhigen Moment gefragt. Mara begrüßt danach bei jeder Rückkehr mit Namen. Umbenennen geht im Character-Fenster. `PlayerProfile.CleanName` entfernt Tags, Klammern und unsichtbare Zeichen.
- **Noch zu prüfen:** Tastatur am Handy (Dialog steht oben, Textfeld ohne Android-Eingabezeile). Tests grün, Dialog, Hinweiszeile und Ergebnis im Editor angesehen.

## 24.12. nachmittags: Schlüssel und verschlossene Räume (Branch `fb2/keys`)

- **Stand:** 25 Räume auf 10 Karten, je ein Schlüssel. Plan mit Räumen, Preisen und Chancen: `Raid/Keys/KeyPlan.cs`. Die Türen stehen nicht in den Szenen, `KeyDirector` misst beim Start des Raids die Öffnung und hängt sie ein. Steinbruch, Altstadt, Wald und der Schuppen hinter der Kapelle in Valeria bekommen dafür eine kleine Hütte.
- **Regeln:** Schlüssel nutzen sich ab (Common und Uncommon 10, Rare 8, Epic 5, Legendary 3 Mal). Nach Hause gebrachte hängen am Schlüsselbund (Lager, Knopf „Keys“): kein Platz, immer dabei, gehen beim Tod nicht verloren, unverkäuflich. Im Raid zählen Bund, Rucksack und Safe.
- **Beute:** ein Raum ist je nach Karte etwa 17 bis 91 % eines normalen Raids wert, Tabelle mit `node tools/economy/sim/keys.js`.
- **Bauen:** `Dustline/Build Keys`. Ohne diesen Lauf gibt es keine Schlüssel, dann bleiben alle Räume offen.
- **Noch nicht im Spiel angesehen.** Im Log nach `[Keys]` suchen: dort steht, welcher Raum offen bleibt oder einen zweiten Weg hinein hat.

## 24.12. abends: Wurfwaffen, Visiere, Schalldämpfer (Branch `fb2/gadgets`)

- **Stand:** 5 Wurfwaffen, 4 Visiere, 3 Schalldämpfer, neuer Platz `EquipSlot.Muzzle` (Nummer 7, am Ende). Alle Zahlen in `Economy/GadgetPlan.cs`, Rezepte in `ForgeRecipes.cs`.
- **Regeln:** Rauch in `Combat/SmokeCloud.cs`, Blenden in `FlashStatus.cs`. Bosse sind nach jedem Festhalten (Blitz oder Strom) 10 s immun. Was auf welche Waffe passt: `Loot/WeaponFit.cs`. Was nicht passt, bleibt dran und wirkt nicht.
- **Bauen:** `Dustline/Build Gadgets`. Ohne diesen Lauf gibt es die Items nicht. Die Quest „Terminals“ (Level 4) gibt jetzt das 2x Scope statt des Thermal Scope: Episches kommt erst ab Level 14.
- **In Unity gebaut**, zehn Sounds aus eigenen Aufnahmen (`recipes.py`). Rauch und Blendgranate angesehen; Lärmdose, Haftbombe, Mine, Visiere und Schalldämpfer noch nicht.

## 24.12. nachts, PC: Rust Harbor steht in Unity (Branch `harbor`)

- **Stand:** Karte gebaut („everything reachable“), Spec `docs/superpowers/specs/2026-12-23-rust-harbor-design.md`, gemeinsame Zahlen in `Raid/Harbor/HarborPlan.cs`. Nicht in `main`, keine Version gebaut.
- **Tests:** Voller EditMode-Lauf: 2437 grün, 8 rot. Die 8 sind behoben und einzeln grün, ebenso alle Harbor- und Boss-Tests nach dem letzten Bau. **Der volle Lauf danach steht noch aus.**
- **Im Play Mode geprüft:** fünf Bootsfahrten (Treppe, Markt, Mole, Südkai, Casino, Treppe), alle sechs Events, zwei Bosskämpfe per Skript bis zum Tod, höchstens 135 Draw Calls an 60 Stellen, keine Fehler aus dem Spiel.
- **Zuletzt geändert, im Spiel noch nicht angesehen:** sichtbare Flammen auf dem brennenden Kahn (`FireBarge.Kindle`), neuer Boden der Boss-Arena (`litter` in `tools/blender/harbor/wild.py`).
- **Noch nicht geprüft:** Harpune, Wasserwerfer, Netz, Aquarium, Lampe, Ausgänge, Tod im Boot, Anleger am Strand, steckenbleibende Gegner, Klang der neuen Sounds, Partikel im Monsun, Messung am Handy.
- **Fehlt:** eigene Musik (jetzt Stücke der anderen Karten).
- **Bauen:** Build Harbor Enemies, Build Harbor Content, Build Rust Harbor, danach `Audit All Maps`. Reste im Prüfer: SEALED/START im Casino (Insel, nur per Boot), OPEN im Dschungel (vor allem Pflanzen); einige GAP und POCKET sind noch nicht einzeln angesehen.
- **`Build Enemy Roster` behält jetzt die Gegner der anderen Karten.** Vorher fielen beim Lauf 19 aus `EnemyContent` heraus.
- Prüfskripte nur auf dem PC: `.claude/check-scripts/harbor` (enthalten Pfade in den alten Temp-Ordner).

## 23.12. abends, PC: Alpha 0.6.2 (in `main`, nicht veröffentlicht)

- **Karten-Prüfer:** `Dustline > Audit All Maps` (`Editor/MapAudit.cs`), Ergebnis in `Logs/map-audit/<Szene>.txt`. Er läuft jede Karte mit der echten Breite der Figur ab: GAP (sieht offen aus, ist zu eng), POCKET, SEALED, INSIDE, SUNK, INWALL (Deko steckt in einer Hauswand), START (Start, Ausgang, Gegner, Nachschub), GHOST, OPEN, OVERLAP. Nach jedem Umbau einer Karte laufen lassen.
- **Bekannte Reste, geprüft:** Kirchenbänke (Valeria, Suburbs), schmaler Streifen hinter der Theke im Pub (Depot), Checkpoint: Schulbus, Mauerdach, The Eye oben, Schafstall (Absicht). SEALED/START in Old Town: Tunnel und Dächer, erreichbar über Türen und Sprünge. START im Quarry: der Nachschub wird ohnehin aufs NavMesh gesetzt.
- **Figur:** `PlayerController.BodyRadius` 0.34, `BodySkin` 0.04. Wer Props setzt, lässt mindestens 1 m oder schließt die Lücke sichtbar.
- **Wände:** `OcclusionFader.Houses.cs` und `Ghost.shader` (`_DustlineHole`, Radius 2,5 m). Draw Calls mit und ohne Loch gleich. Im Loch liegt über allem Inneren eine dunkle Fläche (`OcclusionFader.Shades.cs`, `Resources/Fx/Shade.shader`, Stencil statt Tiefentextur); wer oder was im Haus steht, ist nur mit echter Sichtlinie zu sehen (`HidesInside`, `World/Unseen.cs`). Räume, in die man von innen nicht sieht, bleiben dunkel, sobald der Karten-Bauer `BuildingCutaway.SetRooms` füllt.
- **Draw Calls im Editor, Spitzenwerte je Karte (60 Stellen):** Valeria 223, Suburbs 246, Harvest 141, Industrial 277, Quarry 131, Depot 171, Forest 141, Old Town 152, Checkpoint 159. Über dem alten Ziel von 130, am Handy messen.
- **Neu:** `tools/quest_audit.py` (Quests prüfen ohne Unity), `Dustline > Build Windows Release`.
- **Entschieden (Auftrag Orhan):** Draw Calls bleiben so, bis am Handy gemessen ist (viele Zeichnungen, aber nur 21 bis 44 Materialwechsel). Boss-Flächenangriffe und Grenzminen achten auf Wände, Melde-Knopf auf dem Ergebnisbildschirm, keine Belohnung mehr ohne Gegenstück im Spiel.

## Projekt „Lebendige Maps“ (21.12., Mac) – Überblick, am PC hier weitermachen

Orhan nach Build 5: Maps leer und tot, Straßen wirken zu breit, Props hässlich, Platzierung zufällig. Spec `docs/superpowers/specs/2026-12-21-lebendige-maps-design.md` (mit Abschnitt „Glaubwürdigkeit“: Straßen enden nie einfach, Boden detaillierter, low poly aber schön). Drei Teile:

- **A – Prop-Kit neu: fertig.** Plan `docs/superpowers/plans/2026-12-21-prop-kit-neu.md`. Musterstücke `docs/devlog/props-muster/` (von Orhan abgenommen, Maßstab für alles). Neue Bauten in `tools/blender/kit2/` (vehicles, plants, street, life, landmarks, houses, buildings), Basis `bev.py`, Prüfer `contract.py`, Haken `overrides.py`, Anleitung `TEMPLATE.md`. Vergleichsblätter und Messung in `docs/devlog/props-kit2/`. In Unity exportiert, Maps neu gebaut, 776 Tests grün, Draw Calls etwa gleich (`messung.md`).
- **B – Layout verdichten: gebaut, Abnahme durch Orhan offen.** Plan `docs/superpowers/plans/2026-12-21-layout-verdichten.md`, Stand im nächsten Abschnitt.
- **C – Dressing mit Sinn: gebaut, Abnahme durch Orhan offen.** Plan `docs/superpowers/plans/2026-12-21-dressing-mit-sinn.md`, Stand im nächsten Abschnitt.

**Am PC beachten:** Blender läuft immer headless. Der Pfad zum Programm ist am PC ein anderer: in `kit2/TEMPLATE.md` steht der Mac-Pfad `/Applications/Blender.app/Contents/MacOS/Blender`, am PC die `blender.exe` aus der Installation nehmen. Die `make_*`-Skripte nur mit gesetztem `__file__` laufen lassen (siehe Abschnitt kit2-Export weiter unten), sonst fehlen Teile. Mehrere Agents dürfen parallel in Blender arbeiten. Unity dagegen immer nur ein Agent gleichzeitig.

## 23.12., PC: Kestrel Quarry spielbar, echte Sounds im Spiel (hier weitermachen)

**Stand:** Branch `quarry` (enthält `blackpine`), 1803 EditMode-Tests grün. Nicht nach `main` gemergt, keine APK gebaut (Orhan hat beides nicht freigegeben).

**Kestrel Quarry** ist in Unity gebaut („everything reachable“), Bild `docs/devlog/quarry/map.jpg`, Spec `docs/superpowers/specs/2026-12-23-kestrel-quarry-design.md`. Im Play Mode geprüft: Seilbahn trägt den Spieler und setzt ihn ab, Hebel und Band des Brechers, Sprengung öffnet den Nordweg, alle fünf Events starten, The Powderman kämpft durch alle drei Phasen und springt; höchstens 111 Draw Calls, 60 fps am PC, keine Fehler. Reihenfolge beim Neubauen: Build Quest Items, Build Quarry Enemies, Build Quarry Content, Build Kestrel Quarry, Build Destructibles.
**Offen:** Schwierigkeit des Bosses (Orhan), Messung am Handy, APK-Größe, Schüsse aus der Gondel, Laster auf den Rampen und Wiederfüllen des Sees noch nicht im Spiel angesehen. Schranken sind nur Kulisse.

**Sounds:** `tools/audio/master.py` macht nach `tools/audio/recipes.py` aus freien Aufnahmen die Spieldateien, Quellen und Lizenzen in `Assets/_Project/Audio/QUELLEN.md`. Die Rohaufnahmen liegen nicht im Repo. Unity hob jeden Mono-Sound beim Import auf volle Lautstärke; `SoundLibraryBuilder` schaltet das jetzt ab, die Dateien tragen ihren Pegel selbst. Musik: `MusicPlayer.MusicLevel`. Orhan hat die Sounds angehört: gut, `loot_reveal` soll ganz kurz und unauffällig bleiben. Ohne Aufnahme: Wolfsjaulen, Falkenruf.

## 22.12. nachts, PC: Orhans Rückmeldung zu den drei neuen Karten

**Stand:** `blackpine` (mit Depot und Blackpine Forest) ist nach `layout-verdichten` gemergt, beide Branches stehen gleich, 1667 EditMode-Tests grün, alle drei Karten neu gebaut („everything reachable“).

**Clipping und Texturen (Harvest, Depot, Forest):** Neuer Scanner: `Editor/ClipScan.cs` schreibt beim Kartenbau die Teile heraus (`ClipScan.Folder` setzen), `tools/blender/scan_map.py` meldet Durchdringungen, Schwebendes und Flackern. Danach Bilder aller auffälligen Stellen angesehen. Dachkronen, Schneewehen, Böden, Wege, Gleise und Kisten sind bereinigt, `ForestCheck`/`DepotCheck` und neue Tests halten es fest. Offen und klein: Beim Boss im Depot fährt ein Wagen etwa 0,1 s durch das Häuschen der Drehscheibe, wenn die Brücke quer steht. Fensterglas der Suburbs-Häuser liegt 0,7 bis 1,5 mm vor dem Rahmen.

**Bosse springen jetzt wirklich:** `BossVault.cs`, Sprung über alles bis Wagenhöhe, wenn der Spieler um Hindernisse läuft. In der ersten Fassung fand die Bodensuche auf flachen Karten nie einen Landeplatz (Suche ab Körpermitte), Orhan hat also ohne Sprung gespielt. Im Play Mode gemessen: Reaper 5 Sprünge in 46 s, Poacher 3 in 24 s, Switchman springt (nur bei Grün).

**The Reaper ist neu aufgebaut** (`ReaperPlan`, `ReaperBoss`, `ReaperRow`, `ReaperHand`): Schlagfolgen mit Ausfallschritt (2, 2, 3), Erdreihen fächerförmig unter Säcken und Ballen hindurch, danach die Lücken, Sicheln mit Vorhalt (1, 2, 3), mehrere Sprünge aus einem Tauchgang (1, 2, 3), schneller und mit kürzeren Pausen je Phase, 1000 statt 840 Leben. Bei 65 % und 30 % stehen Vogelscheuchen auf (seine elf Erntehelfer): Goldene Strohfäden zeigen zu ihnen, solange eine steht, nimmt er nur ein Viertel Schaden. Fällt die letzte, taumelt er 2 s (1,5-facher Schaden). Bilder: `docs/devlog/bosses/reaper-*.png`. Alle Werte stehen oben in `ReaperPlan` und `ReaperBoss`.

**Base:** Über einem Gebäude im Ausbau steht eine Zeitleiste in der Farbe seines Viertels mit Restzeit, daneben ein hüpfender Pfeil (`UpgradeBars.cs`, Bild aus `tools/textures/upgrade_bar.py`). Bild: `docs/devlog/base/upgrade-bar.png`.

**31 neue Quests** (`quests.rounds.json`, Masterplan 10.11), Lore zu Blackpine in `karten-plan.md`, Weltkarte mit verschneiter Hochebene.

**Offen:** Spielgefühl der drei Bosse (Orhan), Messung am Handy, Merge von `layout-verdichten` nach `main`.

**Industrial Zone, Boden:** Schichten lagen nur 0,2 bis 1 mm übereinander und flackerten bei bewegter Kamera, am stärksten an Kreuzungen und ersetzten Straßenplatten. Jetzt überall mindestens 2 mm Abstand (`IndustrialGround`, Konstanten oben), Kreuzungen sind eine Fläche. Die zackigen dunklen Flecken auf den Straßen sind jetzt durchgehende Reifenspuren. Auch die Oberkanten der Ziegel- und Betonwände überlappen nicht mehr (`industrial_halls.py`). Messung: `tools/unity-eval/flicker.cs` fotografiert jede Stelle zweimal und zählt abweichende Pixel; die übrigen Karten haben kein Bodenflackern.

**Base:** Die Leiste bleibt am Ende eines Ausbaus stehen, blitzt auf und blendet aus (vorher verschwand sie zu früh).

## 22.12. abends, PC: Blackpine Forest steht in Unity und ist im Raid geprüft

**Stand:** Map `forest` ist gebaut (`Raid_Forest`), Branch `blackpine` (enthält auch das Depot), noch nicht nach `layout-verdichten` gemergt. 1627 EditMode-Tests grün, NavMesh „everything reachable“. Kartenbild `Resources/UI/map_forest.png` ist da. Bilder aus dem Spiel: `docs/devlog/forest/ingame/`.

**Im Play Mode per Skript geprüft:** Eis (alle Stufen, Einbruch), Schlitten (Fahrt bis zum Markt, Absprung mit der Rolle an einer Stelle), alle drei Fallen, Gondel (180 bis 220 s, wieder ab 360 s), alle fünf Ereignisse, Fußspuren, Wölfe gegen Raider, The Poacher in allen Phasen (Hüttenlampen gehen aus, Kamin bleibt an, Treffer im Dunkeln öffnet ihn), Raid-Ende im Wasser und auf dem Schlitten. Draw Calls ohne Gegner an 121 Punkten: höchstens 96, im Mittel 64.

**Dabei behoben:** Laufzeitmodelle lagen auf der Seite (`ForestContentBuilder.Upright`: Wurzel und `Anim_*` ohne Drehung); das Eis war unsichtbar, weil `CombineMeshes` keine gepackten Normalen nimmt (`LakeIce.Unpacked`); Karussell und Gondelrad drehten um die falsche Achse; die HUD-Zeile zeigte „GONDOLA LEAVES“, obwohl der Ausgang nach einem nahen Start noch zurückgehalten war; `ForestContentBuilder` speicherte in dieselbe Datei, die der Map-Bau löscht (jetzt `ForestMovers.asset`); drei Stellen im Layout; `compile-check.sh` läuft jetzt auch am PC.

**Offen:** Spielgefühl von Hand (Orhan), Messung am Handy, Merge von `rail-depot` und `blackpine` nach `layout-verdichten`. Nicht geprüft: Low-Stufe, Draw Calls mit vielen Gegnern (Stichproben 71 bis 108).

**Stolperfallen:** „Build Wolves“ markiert die offene Szene als geändert, ohne etwas zu ändern. Der Start des Play Mode wertet einen nicht beendeten Raid im echten Spielstand als Tod: vor jedem Testskript Spielstand sichern und danach vergleichen.

## PAUSE 22.12., Mac: Depot fertig, Blackpine Forest vor dem ersten Bau in Unity (erledigt, siehe oben)

**Ordner:** Alles liegt in `~/Dustline` (nicht mehr in der iCloud). Hauptordner `Escape_Dustline` steht zum Testen losgelöst auf dem Stand von `rail-depot` (`8f25d692`), dort liegt Unity. `Escape_Dustline-depot` = Branch `rail-depot`, `Escape_Dustline-forest` = Branch `blackpine` (enthält das Depot), `Escape_Dustline-base` = `camp-quarters`.

**Base mit drei Vierteln:** in `layout-verdichten`. Offen: Fingertest durch Orhan; beide Schmieden haben dasselbe Schild (Vorschlag: Waffe und Helm).

**Rail Depot:** gebaut und im Play Mode geprüft (Mitfahren, 4:15, alle fünf Ereignisse, Weichenwärter), 1446 Tests grün, höchstens 108 Draw Calls ohne Gegner. Bilder: `docs/devlog/depot/ingame/`. Offen: Fingertest, Messung am Handy, Merge nach `layout-verdichten`.

**Blackpine Forest** (Winterwald, Design `docs/superpowers/specs/2026-12-22-blackpine-forest-design.md`): Modelle, Wölfe, Boss, Mechaniken, Ereignisse, 20 Quests und drei Quest-Icons sind fertig, aber nichts davon lief bisher in Unity. Das Paket **Map** (`ForestLayout`, `ForestBuilder*`, `ForestContentBuilder`, `tools/forest_*.py`) wurde mitten in der Arbeit angehalten und ist als Zwischenstand committet.

Nächste Schritte:
1. Map-Paket fertigstellen: `tools/compile-check.sh`, `ForestCheck` und `tools/forest_plan.py` prüfen. Abgleichen: `ExitRule.Gondola` für `last_gondola`; Schollen samt `Forest_IceFloe_Safe` lesbar und `State_0..3` getrennt; Farben von Bäumen, Häusern und Props zusammenfalten; Buden, Nussknacker und Schneemänner um 180 Grad gedreht; Gondelmast mit Gier 0 bei z -5.4 oder -2.6; ein Trupp neben der unteren Rodelbahn; `f_carousel` Radius 6, `f_boathouse` Radius 7. Maße: `docs/devlog/forest/kit_*.json`.
2. `blackpine` im Hauptordner auschecken (losgelöst), dann in dieser Reihenfolge: Build Economy Content, Build Quest Items, Build Forest Content, Build Wolves, Build Forest Enemies, Build Economy Content, Build Blackpine Forest, alle EditMode-Tests.
3. Im Raid prüfen: Eis, Schlitten (Absprung überall), Fallen, Gondel, Whiteout, alle fünf Ereignisse, Wölfe gegen Raider, Boss in der unsichtbaren Phase (Hüttenlampen aus, Kamin an), Raid-Ende im Wasser und auf dem Schlitten, Draw Calls (Grenze 130).
4. Kartenbild `Resources/UI/map_forest.png`, Metadateien committen.

**Achtung:** `tools/economy/gen-cs.js` nicht laufen lassen, es würde die Einträge von Depot und Wald in `EconomyContent.cs` löschen. Töne fehlen im ganzen Spiel, weil die generierten Sounds bewusst entfernt wurden (`SOUND-LISTE.md`).

## PAUSE 22.12., PC: Harvest Fields steht in Unity, Feinprüfung offen (hier weitermachen)

**Stand:** Map `fields` (Level 7) ist gebaut und in `layout-verdichten` gemergt. Szene `Raid_Harvest`, Boss The Reaper, 20 Quests, 50 Modelle, wachsender Weizen, 5 Events, 6 Startpunkte. Statt des Maislabyrinths steht ein verlassenes Erntefest (Wunsch von Orhan). Bilder: `docs/devlog/harvest/` (`unity_all.png`, `unity_play.png`, `plan.png`). Design: `docs/superpowers/specs/2026-12-22-harvest-fields-design.md`.

**Geprüft:** EditMode-Tests grün, NavMesh-Prüfung „everything reachable“, alle Zonen von außen angesehen. Im Play Mode: Weizen, Mais und Sonnenblumen stehen, „HIDDEN“ erscheint, Dächer von Zelt und Kathedrale öffnen sich, 60 fps im Editor, keine Fehler.

**Noch offen, in dieser Reihenfolge:**
1. ~~Boss ansehen und kämpfen~~: am 22.12. am Mac im Play Mode aufgezeichnet (alle Phasen, Tod mitten im Wurf, Sprung von 100 auf 20 %). Glieder, Sicheln am Rücken, Hut und Feuer im Ring stimmen. Behoben: Er verlor den Spieler, sobald er außerhalb des Bildes tauchte (`RangedEnemy.KeepsTrack`); er rannte gegen Strohballen statt in den Weizen (`FindWheat` prüft den Weg); ein abgebrochenes Feuer zählte als erledigt; zwei Sicheln trafen auf einem Weg doppelt; die Sichel mähte nur die halbe Bahn; Warnungen lagen unter dem Weizen; der Lebensbalken verriet ihn beim Tauchen. **Offen:** Spielgefühl von Hand (Orhan). Unsichtbar bleibt er fest (Kugeln stoppen an ihm). Brandflaschen zünden den Weizen an (`SpecialGrenades`, im Raid getestet: rund 8 % des Feldes, dann aus). Sicheln sind nach einem abgebrochenen Wurf kurz doppelt zu sehen.
2. ~~Jedes Event einmal auslösen~~: am 22.12. am Mac alle fünf im Play Mode gespielt, 0 Fehler. Auslösen jetzt im Cheat-Menü, Reiter **Events** (auch Industrial und Raid-Uhr). Liste: `docs/events.md`.
3. ~~Riesenrad und Karussell drehen sehen~~: am 22.12. gemessen, Kabinen bleiben beim Drehen aufrecht, das Karussell dreht um seine Säule. Lichterketten leuchten nachts, aber schwach.
4. ~~Clipping innen~~: alle neun begehbaren Gebäude angesehen, nichts gefunden. Kathedrale und Hangar haben jetzt Betonboden, die rote Scheune Dielen (vorher einfarbig, `GroundLook.LayFloor`).
5. Draw Calls im Editor: ohne Gegner höchstens 102. Mit sechs zusätzlichen Gegnern pro Ort und drei Events gleichzeitig (härter als ein normaler Raid) Spitze 156 an der Kathedrale und 147 am Fest, sonst höchstens 124 (Ziel höchstens 130). Low-Stufe: Spitze 152, spart also Dreiecke, kaum Draw Calls. **Offen:** auf dem Handy messen. Die ganze Szene hat 607 Renderer und 1,05 Mio. Dreiecke.
6. ~~Rasen an der Flugpiste zu grellgrün~~: Tönung von `Harvest_Strip` an die Wiese angeglichen.
7. ~~Kartenbild und Event-Marken~~: `Resources/UI/map_fields.png` ist da (im Play Mode in 16 Kacheln aufgenommen, sonst dünnt das Dreiecks-Budget den Weizen aus). Harvest- und Industrial-Events haben Marken auf beiden Karten.
8. Sounds, die fehlen können: `field_fire`, `storm_siren`, `storm_gust`, `combine_start`, `combine_engine`, `combine_stop`, `plane_flyby`, `crate_drop`, `pivot_start`, `sprinkler`.
9. `docs/karten-plan.md` ist nachgezogen. Offen: APK-Größe mit Harvest messen (Regel: höchstens 30 MB je Karte) und Branch `origin/harvest-fields` entfernen (ist gemergt).

**Code-Review der Events (22.12.), behoben:** Matsch ist ein Tempo-Faktor (`PivotSprinkler.SpeedAt`, gemessen 2,49 statt 3,68 m/s), Warnkreise liegen über der Pflanze (`Wheat.TopAt`), Wasser kommt vom ganzen Arm, `FireLongest` 180 s, kein angekündigtes Feuer ohne Feuer, `PlaceOf` folgt dem Mähdrescher, Mähwerk trifft genau die gezeigte Breite. **Bleibt so:** Das Flugzeug fliegt auf 10 m, höher wäre es hinter der Kamera; Silos und Kathedrale sind höher.

**Builder:** Build Quest Items → Build Harvest Enemies (setzt die Economy-Werte neu) → Build Weapon Pack 2 → Build Destructibles → Build Harvest Content → Build Harvest Fields. Nach „Build Enemy Roster“ oder „Build Economy Content“ immer wieder Build Harvest Enemies und danach Weapon Pack 2.

**Fallen:** `kit.U()` spiegelt, Platten in `tools/blender/harvest/kit.py` müssen deshalb gedreht werden (Unity zeigt keine Rückseiten, Blender schon). Kinder von FBX-Importen haben Blender-Achsen (z zeigt nach oben).

**Play-Test ohne den Spielstand anzufassen:** `tools/unity-eval/`. Spielstand in einen Ordner kopieren und dessen Pfad in `load.cs` eintragen, `enter.cs` startet eine leere Szene, `load.cs` setzt eine Wegwerf-Kopie ein und lädt die Map. Weizen ist nur auf `ScreenCapture`-Bildern zu sehen, nicht mit `Camera.Render`.

## Stand 22.12. abends, PC: Weltkarte Haldenmark, 75 neue Items, 12 Waffen

- **Weltkarte** (`RaidWindow`, `Resources/UI/WorldMap.uss`, Bild aus `tools/blender/make_world_map.py`): Region **Haldenmark**, 12 Orte zum Antippen, 3 spielbar (Valeria Level 1, Suburbs 4, Industrial 10), 9 „Coming soon“. Regel nur in `RaidMapAccess`; Spielstände mit mindestens einem Raid behalten die drei Maps. Plan, Bosse, Reihenfolge und Größenrechnung (Ziel höchstens 1 GB): `docs/karten-plan.md`.
- **Items** (`Editor/GearSupplyBuilder.cs`, `tools/economy/data3.js`, `tools/blender/make_goods2.py`): 27 Tauschwaren, 14 Valuables, 21 Ausrüstungsteile, 13 Supplies. Ausrüstung kann Werte ändern (`GearModifiers`: Tempo, Nachladen, Streuung, Lärm, Suchen, Heilung, Ausweichen, Schaden), Juggernaut-Satz viel Rüstung, aber 23 % langsamer. Essen und Stims wirken auf Zeit (`ActiveBuffs`), Restzeit neben dem Lebensbalken (`BuffStrip`).
- **12 Waffen** (`Editor/WeaponPack2Builder.cs`), darunter Salvengewehr (`BurstFire`), Service Pistol, Armbrust.
- **Reihenfolge der Builder:** „Build Character Clips“, „Build Gear and Supplies“, zuletzt „Build Weapon Pack 2“.
- **Zufällige Startpunkte** (`Scripts/Raid/Maps/RaidSpawns.cs`, `PlayerStarts` in den Layouts, `RaidMap.Spawns`): 6 pro Map, beim Raidstart gewürfelt, nie zweimal derselbe hintereinander, keiner mit Gegnern unter 14 m. Ausgänge unter 50 m vom Start öffnen erst nach 4 Minuten (`ExtractionZone.HoldBack`). Eine neue Map braucht ihre Punkte im Layout und ihre Ausgänge in `RaidSpawnsTests`. Im Play Mode noch nicht gespielt.
- **`PageFit`:** Die Startschätzung muss kleiner sein als der Platz im Fenster, sonst schrumpft `ModalHost` die Seite dauerhaft.
- **Nicht getestet:** Play Mode und Handy (Weltkarte antippen, Stims und Zeitanzeige, Salve, Tempo der schweren Ausrüstung). Die Armbrust hat einen Ersatz-Sound.
- **Quests überarbeitet:** 145 statt 93, 52 neue für Level 5 bis 38 (Kapitel und Belohnungen im Masterplan). Neue Zielart `USE` (Supply im Raid benutzen), neue Bedingungen `wear:<item>` und `buff:<item>`. Suburbs-Quests ab Level 4, Industrial ab 10. `QuestContentTests` prüft Level-Grenzen, Ketten und ob jedes Item zu bekommen ist. Laufende Quests behalten ihren Stand; vier verlangen ein anderes Item (`Q-QM-03-01`, `Q-QM-04-02`, `Q-WD-01-04`, `Q-AD-02-04`).
- **Behoben:** Ziele „durchsuche Container X“ zählten nie (`WeaponCase` gegen `weapon_case`), `Q-QM-02-03` und `Q-WD-03-04` waren unlösbar.
- **Offen:** Blaupausen gibt es noch nicht als Item, solche Belohnungen werden nur vorgemerkt. Quests geben 108 von höchstens 110 Kristallen, die neuen geben deshalb keine.

## Stand 22.12. nachmittags, PC: Fenster-Look, Waffenmodelle, Reiter

- **13 alte Waffen neu gebaut** (`tools/blender/make_guns_clean.py`). Ursache der Dellen und des Durchstechens: `style.JITTER` verschob beim Export jeden Punkt um bis zu 1 cm. Waffen nie damit exportieren. Das Skript meldet Flächenpaare, die flackern würden, Soll 0. Gemalte Icons blieben, 8 gerenderte sind neu. `make_items.py`/`make_weapons.py` für diese Waffen nicht mehr laufen lassen.
- **Neuer Fenster-Look „Werkstatt“** statt Dunkelblau: `tools/make_ui_skin.py` malt Blech, Kupferwinkel, Karten, Reiter, runde Knöpfe und färbt die gemalten Knöpfe um. Vorlagen in `tools/ui_source/`. Alle Navy-Töne in USS und UI-Code sind warm.
- **Reiter mit rotem Punkt:** ein `Button` mit Kindern misst seinen eigenen Text nicht mehr und schrumpft. Punkte nur über `UiKit.AddDot`. Alle 32 Fensterseiten offscreen gerendert und auf zu kleine Knöpfe und abgeschnittenen Text geprüft.
- **Meisterschaft jetzt für Monate:** 100/400/1200/3000/7500 Kills, Coins 250/750/2000/5000/15000.
- **12 neue Waffen** (`Editor/WeaponPack2Builder.cs`, Menü „Dustline/Build Weapon Pack 2“, nach allen anderen Item-Buildern laufen lassen; Modelle `tools/blender/make_weapons2.py`): Service Pistol (Glock-Art), Burst Carbine (3er-Salve, `BurstFire`), Pipe SMG, Scrap Crossbow (fast lautlos), Lever Rifle, Machine Pistol, Pump Shotgun, Drumbeat SMG, Breacher, Battle Rifle, Harvester LMG, Longshot .50. Armbrust hat noch einen Ersatz-Sound.
- **Offen:** nicht im Play-Mode und nicht auf dem Handy angesehen, vor allem das Salvengefühl auf Touch.

## Stand 22.12. mittags, PC: Waffen-Meisterschaft (Paket 2, erster Teil)

- **Regeln** in `Scripts/Mastery/WeaponMastery.cs`: 100/400/1200/3000/7500 Kills je Waffe geben Stufe 1 bis 5. Coins 250/750/2000/5000/15000, Skins ab Stufe 2 (Sandstorm, Frostbite, Crimson, Gold), Stufe 5 dazu Titel „<Waffe> Master“. Bewusst kein Schadensbonus. Belohnung kommt sofort beim Kill.
- **Zuordnung:** `DamageInfo.Weapon` nennt die Waffe des tödlichen Treffers, auch bei Brand, Blitz und Sprenggeschoss. Granaten und Fässer zählen für keine Waffe.
- **Skins** (`WeaponSkins`) tauschen nur Materialfarben am 3D-Modell in der Hand. Leuchtteile, Glas, Gummi und Schwarz bleiben. Die 2D-Symbole bleiben wie sie sind.
- **Seite:** Reiter „Weapons“ im Charakterfenster (`MasteryView`, 3D-Ansicht `WeaponPreview`). Gesperrte Skins kann man ansehen, nicht tragen.
- **Raid:** Meldung beim Aufstieg, eine Zeile auf dem Ergebnisbildschirm. Zum Testen: Cheat-Menü „Weapon mastery +1“.
- Alte Kills zählen nicht nach, sie waren nie je Waffe gespeichert. **Offen:** nichts davon im Play-Mode gespielt.

## Stand 22.12. vormittags, PC: Paket 1 „Juice und Progress“

- **Raid-Ende als Show:** `RaidResultShow` (Beute einzeln, beste zuletzt, Wert zählt hoch, Rekord-Stempel, XP-Balken). Tippen springt ans Ende, „Continue“ geht immer. Zahlen und Zeiten in `RaidShowMath`. Rekorde `bestLootValue` und `bestKills` in `PlayerStats`, auch auf der Statistik-Seite.
- **Loot-Moment:** `LootMoment` ab Epic im Behälter-Fenster (1 bis 1,7 s, nimmt keine Berührung weg), dazu Lichtsäule und kurzer Stopp in `FxHost.LootRevealed`.
- **Codex:** Reiter im Charakterfenster (`CodexView`, Logik `Scripts/Codex`). 7 Seiten, 25/50/75 % geben 50/100/150 Coins, 100 % einen Titel. Raid meldet über `CodexTracker.Found` und `Defeated`; Besitz wird beim Öffnen nachgetragen. Gegner haben noch keine Porträts, nur ein allgemeines Symbol.
- EditMode 1113/1113 grün, Seiten als Bild geprüft. **Offen:** nichts davon im Play-Mode gespielt.
- **Danach:** Präfixe (Rest von Paket 2), Paket 3 (Hitze-Stufen, Boss der Woche).

## Stand 22.12. vormittags, PC: Aufträge neu würfeln, Treuekiste

- **Neu würfeln:** `OrderBoard.Reroll`, nur offene Tagesaufträge, 10 % der Coins (aufgerundet), gleiche Schwierigkeit, Fortschritt weg (dann fragt der Knopf nach). Schon weggewürfelte kommen am selben Tag erst wieder, wenn nichts anderes übrig ist.
- **Treuekiste:** an 7 Tagen in Folge mindestens einen Tagesauftrag abschließen gibt eine Wertsache (Common bis Rare). Der Tag des Auftrags zählt, auch wenn er erst beim Tageswechsel ausgezahlt wird. Volles Lager: Die Kiste wartet. Gespeichert in `SavedOrders` (`loyalty*`, `rerolled`).
- EditMode 1096/1096 grün, Seite „Orders“ als Bild geprüft. **Offen:** nicht im Play-Mode und nicht mit Touch getestet.

## Stand 22.12. nachts, PC: Schmiede und APK-Größe

- **Schmiede:** Mengen pro Auftrag (3, 6, 12 bis 40 je nach Level, `BuildingLevels.CraftBatch`), jedes weitere Stück braucht die halbe Zeit. 20 Plätze (`CraftPlaces`): 2 frei, 3 für Coins, 15 für Kristalle, gemeinsam für beide Schmieden, gespeichert als `craftPlaces`. „Collect all“ und Nachrücken in `ForgeWindow`.
- **APK-Größe:** `MeshShrinker` (gleiche Punkte zusammengelegt, 20 Byte pro Punkt; hängt in `SuburbsPalette.Flatten` und `RaidSceneryBuilder`), Mesh-Dateien 255 auf 214 MB. Bildvergleich auf vier Szenen praktisch ohne Unterschied. `BuildSize.cs`: Icons 256 Pixel (Kisten 512), Portraits, Karten und Logo komprimiert, Shader des KI-Pakets fliegen beim Build raus. `AndroidBuild` hat jetzt auch einen Release-Build.
- **Roter Punkt** sitzt an der Ecke des Profil-Badges.
- EditMode 1090/1090 grün. **Offen:** Der APK-Build brach ab, die neue Größe ist nicht gemessen. Nichts davon lief auf dem Handy. Weiter in `docs/morgen.md`, Abschnitt 0.

## Stand 22.12., PC: Industrial-Feinschliff

- **Nichts steckt mehr ineinander:** `IndustrialSpace` merkt sich beim Bauen den Umriss jedes Teils. Was später kommt, rückt zur Seite oder fällt weg; Flecken und Pfützen liegen nur noch auf freiem Boden. Der Bericht (`IndustrialBuilder.LastReport`) nennt jede Überschneidung, Stand 0 von 2830. Teile der Szenen (Betten, Spinde, Zelte) haben jetzt Kollision.
- **Fünf neue Kisten:** Tool Cabinet, Control Cabinet, Hazmat Drum, Payroll Safe, Armored Crate. Modelle `tools/blender/make_industrial_crates.py`, Bau `Dustline > Build Industrial Containers`. Die Map hat 130 statt 94 Kisten.
- **Händler:** Waren sind begrenzt und füllen sich alle 3 Stunden auf (`TraderRestock`, alle Mengen dort; Händler 45 Minuten versetzt). `TradeService.MaxDeals` rechnet nur noch, statt den Spielstand bis zu 999-mal zu kopieren.
- **Listen im UI:** Umbrechende Kacheln nie direkt in den `contentContainer` einer ScrollView, sonst scrollt sie nicht. Eigenes Element dazwischen, Höhe über `PageFit.Fill`.
- **Lagerkisten:** Junk, Ammo, Medical (`docs/storage-cases.md`). Besitz immer über `CountOwned`, `TakeOwned`, `StoreItem`, nicht über `Storage`. Es fehlen die Icons `case_junk`, `case_ammo`, `case_medical`.
- **Figuren:** Schürze ist jetzt ein Ledergeschirr, Weste ein dunkles Chest Rig (`char5.py`). `make_character.py` ist veraltet und überschreibt `Character.fbx`, nicht ausführen.
- **Boss-Animationen:** eigener Satz mit 34 Clips für Foreman, Dynamo und Compactor (Stand, Gang, Angriffe, Brüllen, Wut, Treffer, Tod). Quelle `tools/blender/boss_anim.py`, Export `render_boss_anim.py -- export` (60 fps), danach `Dustline > Build Industrial Enemies` und `Build Industrial`. Abspielen: `BossAnimator`, Zeiten in `BossMoves`. Lange Warnungen färben Bosse nur noch ein (`HitFlash.KeepsDetail`), damit man den Schlag sieht. Der Sturmlauf des Compactors brach vorher immer direkt nach der Warnung ab, er läuft jetzt wirklich los (dadurch ist der Boss schwerer).
- **Offen:** Gefühl und Schwierigkeit im Spiel prüfen, vor allem Compactor und Gegnergruppen. FPS am Handy.
- **Gegner im Kampf:** `EnemyRing` gibt jedem eine eigene Richtung um den Spieler, ein Drittel drückt abwechselnd nach vorn. Gegner gehen aneinander vorbei statt sich zu blockieren (`MakeRoom` hält Abstand, Bosse weichen nicht aus), sie laufen nicht mehr in Wände oder aus dem Bild und machen einen Schritt zur Seite, wenn etwas klemmt. Gilt für alle Maps.

## Stand 21.12., PC: Industrial-Map, neues Camp, neuer Boden, HUD (Branch `layout-verdichten`)

- **Industrial Zone (spielbar):** 220 x 220 m, 26 Gebäude, bis 3 Stockwerke, 20 Treppen, Laufsteg. Daten `IndustrialLayout`, Bau `Dustline > Build Industrial` (etwa 10 s, überschreibt `Raid_Industrial.unity`, nichts von Hand ändern), Bericht in `IndustrialBuilder.LastReport`. Füllprops: `IndustrialClutter` (fester Seed). Prüfer `IndustrialNavCheck` geht in Etappen, weil Unitys Pfadsuche auf so langen Wegen aufgibt.
- **Gegner und Bosse:** `Scripts/Enemies/Industrial`, Prefabs über `Build Industrial Weapons`, dann `Build Industrial Enemies`. Bosse: Foreman (Gießerei), Dynamo (Turbinenhalle), Compactor (Schrottplatz).
- **Gefahren und Ereignisse:** `Scripts/Raid/Industrial`, zum Testen `IndustrialDirector.Current.Force(IndustrialEvent.X)`.
- **Stockwerke:** `FloorTracker`, `StoreyBuilding`, `Storeys` (nur auf Maps mit FloorTracker aktiv).
- **Camp:** alle Gebäude, Stände und Dekorationen neu (`tools/blender/camp/`), gemalter Boden, sichtbare Ausbaustufen 2 bis 10. Alte Camp-Skripte sind gesperrt.
- **Boden aller Maps:** gemalte Texturen aus `tools/textures/ground.py`, Farben je Material in `GroundLook`.
- **HUD:** Heilen und Granaten mit Auswahl (`QuickPicker`, halten oder auf das kleine Symbol tippen), Munition unten, Taschenlampen-Symbol neu. Rüstung am Körper sichtbar.
- **Audio:** generierte Sounds gelöscht, das Spiel ist bis auf Weiteres stumm. Wunschliste: `Icon Dump/Anforderungen/SOUND-LISTE.md`. Dateien mit dem Namen aus der Liste ablegen, mehr ist nicht nötig.
- **Kartenbilder** der Raid-Auswahl: `Resources/UI/map_*.png`, aus den Szenen gerendert.
- **Geprüft:** EditMode 1001/1001. Im Editor: Deploy, drei Bosse, Extraktion, alle Treppen, alle sechs Ereignisse, Tresor, Verfolgung über Treppen, Nacht. Draw Calls ohne Gegner höchstens 125.
- **Offen:** am Handy messen (FPS, Speicher, Lesbarkeit im Dunkeln). Balance von Gegnern und Bossen ist nur geschätzt. Förderbänder und Schlackerinne sind für Gegner nicht begehbar. Ausgang „Furnace Vent“ sollte versteckt sein, steht aber auf der Karte. Alte Raid-Bilder in `docs/devlog` sind groß (66 MB Industrial).

## Stand 21.12., PC: Dressing (Teil C) und Boden-Bug

- **Boden-Bug:** Möbel standen auf y 0, der Fußboden liegt auf 0,02; Teppiche ragten bis 0,045 hoch; viele Props reichen bis 8 cm unter ihren Nullpunkt. `MapFloor.LiftFor`, `BuildingFloors.Lower/Seat` (jetzt in `Scripts/Raid/Maps`, damit Tests sie erreichen) setzen alles auf den Boden. Der alte Szenen-Test rechnete mit lokalen Normalen und prüfte deshalb nichts; neu ist `InEveryModel_FurnitureStandsOnTheFloor`.
- **Neue Teile:** `tools/blender/kit2/stories.py` (15 Props), Huhn `Hen.fbx`.
- **Boden:** `GroundDetail` (Daten, mit Seed) und `GroundDetailBuilder` (ein Mesh je 32 m). Strommasten: `PowerLines`.
- **Dressing:** Zonen mit Regeln statt Streuung, `Stories()` in beiden Dressings, `GardenGates` öffnet eingezäunte Gärten.
- **Tiere:** `WildLife` für beide Maps (aus `SuburbsLife` herausgelöst).
- **Geprüft:** NavCheck beider Maps sauber, Draw Calls ohne Gegner höchstens 132 (Valeria) und 143 (Suburbs), `docs/devlog/dressing-c/`.
- **Offen:** am Handy ansehen, mit Gegnern messen. Orhans nächster Auftrag: Industrial-Map (`docs/superpowers/specs/2026-12-21-industrial-map-design.md`).

## Stand 21.12., PC: Layout B gebaut (B3 bis B5), Branch `layout-verdichten`

- **Valeria** (`ValeriaLayout`): 26 Gebäude nach Entwurf, Wege `village_street`, `obergasse`, `teichweg` neu, Mauern/Zäune/Hecken als `ValeriaLayout.Walls` (Lücken = Tore), 82 Kisten. Ausgänge 28,8 / 14,7 / 22,3 s.
- **Suburbs** (`SuburbsLayout`): Straßenraster mit Gehwegen, 35 Häuser auf Rechteck-Grundstücken, 10 Villen, Zaun auf z 44, 92 Kisten. Ausgänge bus 28,7 / drain 47,5 / rail 56,9 s (Untergrenze rail 55).
- **Bilder und Messung:** `docs/devlog/layout-b/`. Draw Calls ohne Gegner höchstens 127 (Valeria) und 130 (Suburbs).
- **Mesh-Format:** `SuburbsPalette.Flatten` packt Vertices auf 20 Byte. `ValeriaPieces.asset` war 106 MB, jetzt 65 MB. GitHub nimmt keine Datei über 100 MB, es gibt kein LFS: bei dichteren Maps die Größe im Blick behalten.
- **Tests:** EditMode 800/800. NavCheck beider Maps ohne Befund.
- **Offen:** 1) (erledigt in Teil C: Gartentore) 2) Nicht mit Gegnern durchgespielt, nicht am Handy gemessen. 3) Kies-Boden für den Maschinenhof (jetzt Pflaster). 4) Dann Teil C: Gräber, Geschichten-Orte aus den Entwürfen, Bodendetails.

## Stand 21.12., Mac: Prop-Kit 2 exportiert (Task 6)

- Alle kit2-Familien exportiert (`make_suburbs_props/life`, `make_valeria_kit`, Export ohne Fenster mit `__file__` gesetzt: `--python-expr "__file__='<abs>'; exec(compile(open(__file__).read(), __file__, 'exec'))"`, sonst greift `ADD_TO` nicht), Valeria und Suburbs neu gebaut, EditMode 776/776.
- Draw Calls (ohne Gegner, fester Varianten-/Scatter-Seed, Messpunkte und Tabelle in `docs/devlog/props-kit2/messung.md`): meist gleich oder weniger (Heights 104 → 88), Unfall +6, Spielplatz +7 (Rauschen durch Tiere ±8).
- Behoben: bewegte Teile/Tiere werden beim Export je Pivot zu einem Mesh (`kit2/overrides.compact`), Wald nahm nur Submesh 0, Valeria-Brunnen und -Wald über die Palette.
- Messen im Editor ohne Fokus: `Application.runInBackground = true` nach Play setzen, sonst läuft kein Frame.

## Stand 21.12., Mac: Mehr Action im Kampf (Orhan: „monoton, nicht spektakulär“)

- **Paket 1, Umgebung kämpft mit:** Explosive Fässer und Gaskanister (`ExplosiveProp`): angeschossen brennen sie, zeigen 0,7 s (Kanister 0,45 s) einen roten Explosionsring, dann Explosion (Fass 75 Schaden / 4,5 m, Kanister 48 / 3,2 m) für Spieler *und* Gegner, Feuerball, Rauchsäule, Wackeln nach Entfernung, Nachbarn gehen 0,14 s + 0,05 s je Glied später hoch (Kette). Kisten, Bretterzäune, Sandsackwände (`Destructible`) nehmen Kugeln und Explosionen nach Material (Sandsack 30 % Kugeln, Holz doppelt bei Explosion), wackeln bei Treffern, brechen zu flachem Schutt ohne Kollision (NavMesh-Hindernis aus), Splitter/Staub/Geräusch. Explosionen (Fass, Granate, Bomber-Weste) werfen Körper ~2 m weg (`KnockbackReceiver.AddThrow`, über den CharacterController, keine Physik), Gegner sind solange benommen. Lichter/Partikel laufen über FxHost (Effekt-Licht-Deckel, Partikeldichte, Low ohne Mesh-Splitter).
- **Platzierung:** `DestructibleScatter` beim Raid-Start (Valeria 40, Suburbs 50 Teile; Zahlen in `Resources/Destructibles/DestructibleContent.asset`, ohne Code änderbar), neuer Seed je Raid (steht im Log `[Scatter]`). Regeln `ScatterRules`: nicht < 13 m vom Start, < 7 m von Ausgängen, < 2,2 m von Kisten, < 2 m von Gegnern, nur auf dem NavMesh, freie Wegbreite ≥ 4,5 m, Abstand 3 m (Fass-Gruppen 1,15 m). Fässer bei Camps/Trupps, Kisten und Sandsäcke an Deckung, Zäune an Gebäuden. Prefabs: `Dustline > Build Destructibles` → `Prefabs/Destructibles` (je ein Renderer, Materialien aus den Deco-Modellen).
- **Für die Map-Session (von Hand platzieren):** Prefabs aus `Prefabs/Destructibles` in die Szene ziehen (Fass, Kanister, Kiste, Zaun, Sandsäcke) – sie zählen gegen die Zahl der Map, der Scatter füllt nur auf. Stellen, die frei bleiben sollen (Tore, enge Brücken, Skript-Szenen): leeres Objekt mit `ScatterBlocker` (Radius). Ganz ohne Scatter: Eintrag der Map in `DestructibleContent` auf 0 setzen. Feindliche Camps (Scavenger vs. Raider) besser > 15 m auseinander, sonst schießen sie sich ab Sekunde 1 gegenseitig ab.
- **Paket 2, Gegner:** Zurufe über dem Kopf (`Barks`, gepoolte `BarkBubbles`): „There he is!“, „Reloading!“, „Flank him!“, „Cover me!“, „Grenade!“, „Man down!“, „Raiders!“/„Scavs!“ … nur sichtbare Gegner, max. 1 Zeile je 1,3 s raidweit, 5 s je Sprecher, Granatwarnung immer; Event `Barks.Said` für spätere Sprachaufnahmen. Trupps mit ≥ 2 Kämpfern teilen sich (`FlankPlanner`): Stürmer/Gunner laufen per NavMesh zur Seite des Spielers (6,5 m), der Rest deckt mit 30 % schnellerem Feuer. Gegner laden nach 2–6 Salven nach (Waffen-Nachladezeit, Ruf + Geräusch). Granaten: Ziel wird beim Ausholen (0,75 s) festgelegt, orangefarbener Bogen + „Grenade!“, dann wie gehabt Ring am Boden; zusätzlich werfen Veteran/Champion-Raider (Gunner, Stürmer) die Raider-Granate, nur auf Spieler in Deckung, Abklingzeit ≥ 12,6 s. Scavenger nie.
- **Scavenger gegen Raider:** Jeder Trupp bekommt eine Seite nach Mehrheit (Gleichstand → Raider; Nacht-Zusatzmitglied ändert nichts). Sie schießen sich mit halbem Schaden ab, außerhalb des Bildes mit 1,8× langsamerem Feuer; Rivalen werden auf 75 % der Sichtweite bemerkt. Wer vom Spieler getroffen wird, nimmt sofort ihn ins Visier. `FactionFeud` schickt alle 75–130 s (erstes Mal nach 30–60 s) einen untätigen Trupp zu einem feindlichen in 16–80 m, nicht in Spielernähe. Nicht im Tutorial, nicht in der Arena.
- **Kills zählen nur für den Spieler:** `Health.LastDamage` + `KillCredit`: eigene Kugeln/Granaten und Ketten, die er ausgelöst hat (Fass, erschossener Bomber). Ein Bomber, der sich neben dem Spieler selbst sprengt, ist **kein** Kill mehr. `RaidManager` zählt Kills/XP/Statistik und `EnemyDefeated` (Quests) nur dafür; neues Event `EnemyDied(enemy, byPlayer)`. Leichen bleiben lootbar. Kämpfe zwischen Gegnern: Treffer sichtbar/hörbar, aber kein Kamerawackeln, Hit-Stop, Schadenszahlen oder Kill-Serie.
- **Geprüft im Play Mode** (Valeria und Suburbs, God Mode, Spielstand gesichert/zurückgelegt, Screenshots im Scratchpad `pkg/`): Fass-Kette mit Raidern (Raider geworfen und tot, 2 Kills für den Spieler), Zurufe, Flanken („Going around!“), Nachladen („Changing mag!“), Granatbogen + Ring (Warlord), Scavenger-gegen-Raider-Gefecht mit lootbarer Leiche, Feud gestartet. Valeria: in 4,5 min starben 11 Scavenger durch Raider (vor dem Tempo-Tuning), keiner zählte als Kill.
- **Messung** (Editor, Mobile-Asset, je 4 Proben, gleiche Stelle mit/ohne Scatter-Teile): Valeria +4 bis +8 Draw Calls (51→59, 63→67, 68→76, 71→79; an einer Fass-Gruppe mitten im Gefecht ~+25), Suburbs +4 bis +20 (61→80, 102→119, 109→112, 67→78); SetPass unverändert (12–30, Schwankung durch Gefechte). Höchster Wert 130 (Suburbs, Gefecht). Scatter beim Laden einmalig (Zeit steht im Log).
- EditMode **776/776** grün (neu `FightChaosTests`, 23).
- **Annahmen:** Selbstsprengender Bomber = kein Spieler-Kill. Gegner laden jetzt nach (leicht weniger Schaden pro Minute, mehr Lücken zum Angreifen). Mischtrupps bei Gleichstand = Raider. Fass-Explosion trifft auch den Spieler voll (75 in der Mitte). Teile werfen Schatten (außer Kanister).
- **Offen:** am POCO X3 FPS mit vielen Explosionen messen; Sprachaufnahmen für Barks (Hook `Barks.Said`); Raider sind deutlich in der Überzahl (Valeria 8:4, Suburbs 10:3 Trupps) – Scavenger verlieren fast jedes Gefecht, evtl. mehr Scavenger-Camps; Gegner weichen brennenden Fässern nicht aus; Flanken braucht ein NavMesh (ohne: wie vorher seitliches Kreisen).

## Stand 21.12., Mac: Dichtere Maps, Boden-Bug, Varianten pro Raid (Orhan: „zu leer, zu verbuggt“)

- **Boden-Bug (Ursache):** Jedes Kit-Gebäude hat eine 10-cm-Bodenplatte (Oberkante 0,10), Möbel, Kisten (0,02), Props, Spieler und Gegner stehen aber auf y = 0 → drinnen 8–10 cm eingesunken. **Fix an der Wurzel:** `BuildingFloors.Lower` senkt beim Bau Platte und was darauf liegt (Teppiche, Matten, Heu) auf `MapFloor.Top` = 0,02; `BuildingFloors.Seat` stellt Kisten mit ihrer tiefsten Kante auf 0,02 (die WeaponCase ragte 3 cm unter ihren Ursprung). Gemessen: alle Kisten-Unterkanten 0,020, keine Bodenfläche mehr auf 0,10 (Test `MapFloorTests`). Lose Items schweben wie immer 0,4 m (unverändert).
- **Valeria:** Gebäude 10 → 21 (Zollhaus, abgebrannter Hof, Haus am Platz, Ruine West, Haus West, Haus NW, Cottage, Doppelhaus Nord, Maschinenscheune, Traktorschuppen, Lagerraum am Posten), Schrottplatz, Sandsack-Nester, Wracks, Schuppen, Barrikaden. Kisten 27 → 72 Plätze (56 immer, 16 nur in manchen Raids; ~65 je Raid), Trupps 6 → 10 fest + 4 Camps (Gegner Tag ~15 → ~27). Jedes betretbare Gebäude hat mindestens eine feste Kiste.
- **Suburbs:** Gebäude 29 → 36 (6 Häuser, davon eine Ruine, Hofscheune), 18 Deckungs-Props, Kisten 30 → 72 Plätze (60 fest), Trupps 8 → 12 fest + 3 Camps (Gegner 21 → ~31). h03 schaut jetzt nach Norden (sein Gartentor lag vor der Kirchenwand, das Haus war nicht erreichbar).
- **Neue kleine Kisten** (`Dustline > Build Small Containers`, Primitive, kein Blender): Ammo Can, Footlocker, Scrap Pile; 1–3 Items, nie Zonen-Bonus (`RaidVariety.BonusTier`). WeaponCase-Zahl unverändert (4 / 2).
- **Innenräume:** `InteriorPlanner` (rein, getestet) stellt je Gebäude bis 6 Kit-Props an die Wände (Thema nach Gebäudeart), frei bleiben Türgang, Möbel des Modells, Kisten.
- **Varianten pro Raid:** Layout-Einträge mit `variant`/`Optional(...)`, Liste `Variants` je Map (Chance, Gruppe = genau eine). `RaidVariants` (Ausführungsreihenfolge -1000, Awake) würfelt beim Raid-Start und löscht nicht gewählte Camps, Straßensperren, Konvoi, Verstecke samt Kisten und Trupps, bevor NightRaid, SquadTiers, Quests und RaidManager sie sehen. `RaidVariants.ForcedSeed` für Tests/Cheats. Valeria 11 Varianten, Suburbs 9.
- **Performance (Handy-Asset, Play Mode, gleiche Punkte):** Valeria vorher 54–158 Draw Calls (SetPass 28–49) → nachher 42–90 (30–41), obwohl doppelt so viel drin ist: Valeria nutzt jetzt eine eigene Palette (`ValeriaPalette`, wie Suburbs), Kisten werden zu Korpus + Deckel gefaltet (`ContainerMerge`). Suburbs vorher 52–125 (29–41) → nachher 58–158 (30–52), meist durch mehr Gegner im Bild. FPS am Handy nicht gemessen.
- **Offen:** am POCO X3 FPS messen (v. a. Suburbs Allee/Feldweg). Minimap zeigt Varianten-Props immer (Bake mit allen). NavMesh ist mit allen Varianten gebacken (fehlt eine Sperre, umgehen Gegner ein leeres Loch). Innenräume könnten dichter sein (Häuser haben schon Möbel, es passt oft nur 1–2 Teil dazu).

## Stand 21.12., Mac: Grafik-Einstellung, billigere Effekt-Lichter (Orhan: „ruckelt beim Schießen“)

- **Ursache:** Jeder Schuss, Treffer und Tod machte ein echtes Punktlicht (Pool 6, Mündung 11 x Stärke über 7,5 m), dazu je Gegner-Telegraph ein neues Licht. Nachtkampf im Editor: bis 9 Punktlichter gleichzeitig (5 davon Effekte), auf jedes Pixel in Reichweite gerechnet, dazu volle Auflösung mit 4x MSAA auf dem Mobile-Asset.
- **Einstellung Graphics** (Settings, `GameSettings.graphics`: -1 Auto, 0 Low, 1 Medium, 2 High; fehlt = Auto, altes Low/High bleibt). Auto: Handy < 3,8 GB oder < 6 Kerne Low, bis ~11 GB Medium (POCO X3), darüber High; PC High. Tabelle `GraphicsLevels.For`:
  - Low: Auflösung 0,7, kein MSAA, kein HDR, Schatten 20 m/1024, 2 Lichter je Objekt, **keine Effekt-Lichter**, 40 % Funken/Rauch, keine Hülsen/Splitter.
  - Medium: 0,85, 2x MSAA, Schatten 24 m/1024, 4 Lichter, **1 Effekt-Licht** nur für eigene Schüsse, Tode, Explosionen; 70 % Partikel.
  - High: 1,0, 4x MSAA, 24 m/2048, **max. 2 Effekt-Lichter** + 1 Telegraph-Licht, alle Partikel.
  - Angewandt auf eine Laufzeit-Kopie des aktiven URP-Assets (`GraphicsApplier`), beim Start und bei jeder Änderung, Camp und Raid. Projekt-Assets bleiben unberührt, beim Ende des Play Mode kommt das Original zurück. Qualitätsstufe wird nicht mehr umgeschaltet (vorher lud „High“ am Handy das PC-Asset!). Frame-Rate bleibt eigene Zeile (30/60), Kamerawackeln/Hit-Stop unverändert.
- **Effekt-Lichter immer billiger:** 2 Lichter im Pool, `EffectLightCap` (größeres Ereignis übernimmt das kleinste), Mündung 6 x Stärke über 5 m, 0,06 s, keine Schatten. Telegraph nutzt ein festes Licht statt jedes Mal ein neues.
- **Vulkan-Fehler** `unity_ParticleInstanceData`: Hülsen und Splitter (Mesh-Partikel in `FxHost`) hatten GPU-Instancing → aus. Waren die einzigen Mesh-Partikel. Am Handy nicht geprüft.
- **Rosa Rechteck in Suburbs:** war das Tankstellen-Schild aus `SuburbsAmbience` (unlit, Farbe 1/0,32/0,55). Schilder (Tankstelle, Pub) sind jetzt beleuchtete Farbe, nur dünne Neonröhren flackern nachts. Valeria nachts durchgesehen: keine unlit Deko (nur Weste-Lampe, Extraktionsring, Laternen).
- **Messung** (Editor, Mobile-Asset, Suburbs 23 Uhr, 6 Raider + God Mode, Spieler feuert dauernd; je 10–12 Proben): Draw Calls 117–127 vorher, 118–130 nachher (Lichter kosten in Forward keine Draw Calls, sondern Pixel); SetPass 35–51 / 38–49. Punktlichter gleichzeitig max. 9 (Effekte 5) → High 7 (Effekte 3 inkl. Telegraph), Medium 4 (0–1), Low 4 (0). Testsalve 4 Schüsse + 4 Treffer + Explosion: 9 → 3 / 1 / 0 Effektlichter. Pixel: Medium 72 %, Low 49 % von High. FPS im Editor nicht aussagekräftig.
- EditMode 721/721 grün (neu `GraphicsQualityTests`, 12). **Offen:** am POCO X3 FPS mit Auto/Medium und Low messen; `NightFill` ist ein zweites Richtungslicht und belegt nachts bei jedem Objekt einen der Zusatzlicht-Plätze (evtl. ins Ambient verlegen).

## Stand 21.12., Mac: Camp-HUD nach dem Handytest (Ausrüstung oben, Mara antippen, Hinweise treffen)

- **Ausrüstung („schwarzer Rahmen muss weg“):** Waffe, Munition, Granaten, Heilung sitzen jetzt klein rechts neben der Profilkarte in der oberen Zeile (`.top-left` in `HubScreen.BuildHud`), ohne Kasten, Zahlen mit Schatten, 0 in Rot. Weiter ein Knopf (öffnet das Packen-Fenster), Padding = Touch-Fläche (~104 px hoch). Kein Konflikt mit Ziel-Pille, Währung, runden Knöpfen (2400x1080 und 2340x1080 angesehen).
- **Mara antippen (Orhan: „links löst immer der Stick aus“):** Die Stick-Zone nahm jeden Touch. Jetzt unterscheidet der Camp-Stick Tipp und Ziehen (`TapGesture`: < 0,25 s, < 24 Ref-px Weg). Ein Tipp geht in die Welt (`HubController.TapAt`, Raycast; ein Tipp bis 70 Ref-px neben einer Figur zählt für sie). Fester Stick: ein Druck abseits vom Ring bewegt erst, wenn es sicher kein Tipp ist (max. 0,25 s Verzögerung nur dort; auf dem Ring sofort). Ziehen läuft wie bisher. Raid-Sticks unverändert. Rechte Hälfte: gleicher Tipp (jetzt beim Loslassen statt beim Drücken).
- **Hinlaufen:** Angetippter Ort/Figur: steht man dort → sofort benutzen; sonst läuft die Figur gerade hin (`HubWalkTo`) und benutzt ihn bei Ankunft (1,6 m). Abbruch durch Stick, WASD/Pfeile, Fenster, Baumodus; hängt sie 0,8 s an einer Wand → „Walk closer to …“ (oder benutzen, falls schon in Reichweite).
- **Hinweise zweimal tippen — Ursache:** Ziel-Pille nur 58 px hoch (eingeklappt ~95 x 58), liegt auf der Stick-Zone (bei 2400x1080 reicht sie fast bis oben). Daneben getroffen → fester Stick → voller Ausschlag sofort → Figur läuft. Behoben doppelt: größere Touch-Flächen (Pille +32 px je Seite = 122 hoch, `PaddedButton` zählt auch beim Loslassen; Mara-Banner +26 px und hält den Finger fest, Abrutschen von Text auf Gesicht verlor früher den Druck; Toasts in einem durchsichtigen 26-px-Rahmen `.toast-hit`) und der Stick hält Tipps zurück. Stale-Position im Input-Modul geprüft: nicht die Ursache.
- **Geprüft im Play Mode** mit echtem Touch über das Input System (virtueller Touchscreen, 2400x1080, Spielstand zurückgelegt): Mara rechts angetippt → hingelaufen 5,2 m, Gespräch; Mara in der Stick-Zone → Stick 0, hingelaufen 9,4 m, Gespräch; 21 px unter / 28 px rechts der eingeklappten Pille → Tagebuch; 81 px darunter → Stick 0, keine Bewegung; Ziehen 0,7 s → läuft 2,2 m; Toast 50 px unter der Mitte → weg; Banner 16 px darunter → Storage; Ausrüstung → Packen-Fenster; Baumodus → nichts passiert. EditMode 721/721 (`CampTapTests` neu, 9). **Nicht am Handy geprüft.**
- **Offen:** Hinlaufen ist eine gerade Linie ohne Wegfindung (hinter Gebäuden bleibt sie hängen → Hinweis). Im Log spammt `AudioService.Update` (Zeile 270) `ArgumentOutOfRange` im Play Mode (nicht von mir, vorher schon da). `HubController.Current` war im Editor nach einer Weile null (unbenutzt, Statics-Analyzer-Warnung).

## Stand 21.12., Mac: Trennlinie unter Fenstertiteln, Listen behalten ihre Scrollposition

- **Trennlinie (Orhan: „komplett gestreckt“):** Ursache: die Linie unter dem Titel war ein einziges Bild (`UI/divider`, 655 x 40 mit Raute in der Mitte), per `background-size: 100% 14px` auf die ganze Fensterbreite gezogen → Enden und Raute gequetscht/verschmiert. Jetzt in Teilen (`ModalHost`, `.window-rule` in `HubScreen.uss`): `UI/divider_bar` als 9-Slice (Enden fest, Mittelstück dehnt sich), `UI/divider_gem` als eigene Raute in der Mitte, 26 px hoch. Vollbild-Fenster (Shop, Händler, Lager, Raid) zeigen keine Linie (dort gab es nur das X). Angesehen: Character, Camp, Gifts, Settings, Equipment, Shop, Lager, Raid, Händler bei 2400x1080, Character auch 2340x1080. `UI/divider.png` ist ungenutzt (Quelle der beiden Teile).
- **Quest-Liste springt nach oben (Orhan):** Ursache: Antippen einer Quest baut das ganze Fenster neu, `ModalHost` stellte nur Karussells (waagrechte Reihen) wieder her. Jetzt behält jede mit `DragScroll.Keep(liste, schlüssel)` markierte Liste ihre Position: Quest-Liste (Tagebuch, Main story, je Händler getrennt), Quest-Text rechts (je Quest), Kauf-/Verkaufsraster der Händler (je Händler und Kauf/Verkauf), Rucksack und Safe im Inventar. Ein neu geöffnetes Fenster startet oben; das Tagebuch scrollt beim Öffnen einmal zur gewählten Quest, falls sie weiter unten liegt. Gift/Pass und Shop waren schon Karussells (behielten ihre Position), Aufträge haben keine Scroll-Liste.
- Geprüft im Play Mode (Spielstand gesichert und zurückgelegt): Tagebuch mit 13 Quests auf 430 px bzw. ganz unten gescrollt, drei Quests angetippt → Position bleibt; Quartermaster-Kaufliste auf 158 px, Teil angetippt → bleibt. EditMode 700/700 grün. **Nicht am Handy geprüft.**

## Stand 21.12., Mac: HUD nach dem Handytest (Hinweise, Munition, Treffer, Kill-Serie)

- **Hinweise antippen (Orhan: „Figur läuft nach oben“):** Ursache: die Stick-Zone im Camp (900 x 700 unten links, `.joystick-zone`) wurde *nach* der Ziel-Pille ins HUD gelegt und reicht bis zu ihr hoch → sie bekam den Tipp zuerst, der feste Stick las ihn als „hoch“. Jetzt liegt der Stick als Erstes im HUD (`HubScreen.BuildHud`), alles darüber nimmt seine Touches selbst. Mara-Banner im Camp (`GuideBanner.Solid`) schluckt Tipps immer; mit Aktion Pfeil + Drück-Effekt: „Open the Shop…“ öffnet den Shop, „Tap Open Storage“ benutzt den Ort, „Tap Done“ verlässt den Baumodus; „Walk to …“ hat keinen Pfeil (kein Fenster). Camp-Toasts verschwinden beim Antippen (über offenen Fenstern durchlässig). Raid: Quest-Tracker mit Pfeil, Tipp klappt alle Ziele mit Zählern auf, nochmal Tipp zu; feuert nicht die Waffe. Raid-Tutorial-Banner bleibt durchlässig (Sticks darunter).
- **Munition:** kleine Anzeige „12 /18“ mit dünnem Magazinbalken links neben dem Reload-Knopf (kein Touch-Ziel mehr, Reload-Knopf daneben). „RELOAD“ gelb, „NO AMMO“ rot, Zahl rot ab einem Viertel Magazin. Waffenname und Patronen-Pips weg.
- **Treffer:** roter Rand nur an den Bildschirmkanten (Textur `RaidHud.EdgeTexture`, Mitte frei), Stärke nach Schaden (30 % bei Streifschuss, voll ab 25 % der HP), 0,35 s in Echtzeit (Hit-Stop hält ihn nicht mehr fest).
- **Kill-Serie:** 38 statt 84 px, oben Mitte zwischen Boss-Leiste und Toast-Zeile, 1,1 statt 1,8 s. FX-Canvas skaliert jetzt wie das UI-Toolkit-HUD.
- Geprüft im Play Mode (2400x1080, 2340x1080, Spielstand zurückgelegt): Tipp auf Pille → Skill-Baum, Stick bleibt 0 (Gegenprobe daneben: Stick 0,84 hoch); Banner → Storage; Toast weg; Tracker auf/zu, `IsOnHud` true. EditMode 700/700 (`HudPolishTests` neu). **Nicht am Handy geprüft.**
- **Annahme:** Im Raid öffnet der Tracker kein Tagebuch (dort ginge Annehmen/Abgeben/Skill-Baum mitten im Raid), sondern klappt auf.

## Stand 21.12., Mac: Mara ansprechbar, Trampelpfade im Camp

- **Mara (Orhan: „kann nicht mit Mara reden, sie steht neben dem Camp Elder“):** Mara *ist* der Camp Elder. Die Interaktion hing aber am Zelt (Türpunkt 2,5 m neben Mara), Knopf hieß „Camp Elder“. Neben Mara (z. B. rechts von ihr) war man außerhalb der 3,1 m → kein Knopf; sonst stand dort „Camp Elder“, als wäre das jemand anderes. Jetzt: Wer an einer festen Struktur steht, trägt die Interaktion selbst (`HubController.Spawn`), das Zelt ist nur noch „Home Tent“. Knopf „Mara · Talk“, Hinweise „Walk to Mara“ (`HubPlaceInfo.Named`). Die Auswahl bevorzugt, wohin der Spieler schaut, und bleibt beim aktuellen Ziel, bis ein anderes klar besser ist (`HubInteractable.Score`, kein Flackern zwischen Mara und einem Stand daneben).
- **Mit Mara reden:** Story-Quest abgabebereit → Tagebuch Main story; sonst Tagesgeschenk, falls offen; sonst immer ihre Story im Tagebuch (vorher kam ein leeres Geschenkfenster „Come back tomorrow“).
- **Pfade:** Bei jedem Platzieren/Verschieben/Drehen/Einlagern entstehen Trampelpfade von jedem Gebäude, Zelt, Wegweiser und Mara/Home Tent zum Lagerfeuer (ohne Feuer: zur Tür des Home Tent). `CampPaths` (rein): Türzelle je Ausrichtung, dann Prim-artiges Wachstum (Dijkstra vom ganzen Netz aus, nächste Tür schließt am nächsten Weg an → Stamm mit Ästen, keine parallelen Wege), Abstand zu Wänden/Zaun, bis 3 Abkürzungen zwischen nahen Türen mit großem Umweg. `CampPathShape` (rein): glätten, Feld 3 Proben/m mit Rauschen, Vorplatz an Türen, runder Platz ums Feuer, unter Gebäuden ausgeschnitten, Marching Squares → eine überlappungsfreie Fläche (kein Z-Fighting), 16-m-Chunks. `CampPathView` in `CampLife`: flache, helle Erde (Lit, keine Textur), 2 cm über dem Boden. Gras wächst nicht auf Pfaden (Kiesel bleiben).
- **Messung:** Neubau ca. 3 ms im Editor (ganzes `Changed` ~3,5 ms), Handy geschätzt < 20 ms. Draw Calls (Handy-Asset, 13 Objekte inkl. Feuer): am Feuer 198 → 203, Übersicht 318 → 322 (+4, ein Mesh je Chunk). EditMode 700/700 grün (neu `CampPathsTests`, 12).
- **Offen:** Siedler laufen noch nicht auf den Pfaden. Türzelle ist die Mitte der Vorderseite (nicht der echte `Interact`-Punkt). Farbe/Breite nur im Editor angesehen, nicht am Handy; Nacht nicht geprüft.

## Stand 21.12., Mac: Inventar zeigt den ganzen Rucksack (Orhans POCO-Test)

- **Ganzer Rucksack sichtbar, kein Scrollen mehr** (Raid-Inventar, Kiste/Leiche, Lager): Die Zellgröße richtet sich jetzt nach dem Rucksack (`InventoryWindow.PickCell`), gleich für alle Raster. Bei 2400 x 1080: Hauler 6x7 = 78 px Zelle (ca. 6,5 mm am POCO X3), kleine Packs bis ca. 100 px. Untergrenze `MinCell` 72; erst darunter scrollt der Rucksack wieder (kommt bei den heutigen Packs nicht vor).
- **Detailbox wandert nach rechts:** feste Spalte `DetailWidth` 290 rechts neben den Rastern (Icon, Name, Seltenheit/Wert, Haltbarkeit, Beschreibung, Knöpfe untereinander). Feste Breite und Höhe, die Zellen springen weiterhin nicht. Die alte feste Höhe `DetailMin` 160 unter dem Rucksack ist weg (sie fraß die Zeilen).
- Kopf zeigt den getragenen Rucksack mit Füllstand ("HAULER PACK 18 / 42", rot bei voll; "Pockets" ohne Rucksack). Safe-Leiste bleibt unter dem Rucksack. Inventar-Fenster nutzen die volle Breite (`.window.wide.full.inventory`, Klasse aus `ModalHost`), andere Vollbild-Fenster unverändert.
- Tests `InventoryLayoutTests` (9), EditMode 675/675 grün. Im Play Mode bei 2400 x 1080 und 2340 x 1080 angesehen: Lager mit Small und Hauler Pack, Raid-Rucksack (Arena) mit Small und Hauler, Kiste mit Hauler. Leichenfenster nicht extra (gleicher Code wie die Kiste). Mit echtem Touch am Handy noch nicht geprüft.

## Stand 21.12., Mac: Quest-Tagebuch und kleine Ziel-Pille

- **Orhan (Handy):** „Neue Quest von Mara: 3 Doors“, aber kein Ort zum Ansehen/Annehmen; die Hinweisleiste nimmt fast den halben Bildschirm.
- **Tagebuch:** Reiter **Quests** im Character-Fenster (Profilkarte oben links und Knopf „Character“). „Open quests“: alle Quests aller Händler und Maras, gruppiert *Ready to turn in / Active / Available*, je Karte Geber + nächstes Ziel; rechts Text, Ziele mit Fortschritt, Belohnung, Knöpfe Accept / Turn in / Track / Abandon (zweimal tippen) / „Go to the …“ für Lieferungen. „Main story“: Maras ganze Story nach Akten. Gleiche `QuestsView` wie im Händlerfenster (Modus `Journal`).
- **Roter Punkt** auf Profilkarte, Character-Knopf und Reiter, solange eine Quest neu (noch nicht angesehen, `SavedQuests.seen`) oder abgabebereit ist. Mit Punkt öffnet die Profilkarte direkt den Quests-Reiter.
- **Mara** (Camp Elder): Story-Quest abgabebereit → Tagebuch Story; sonst Tagesgeschenk, falls offen; sonst laufende/neue Story → Tagebuch; sonst Geschenke wie bisher.
- **Ziel-Pille:** max. 540 px, kurzer Text mit „…“, Pfeil rechts, „NEW“/„DONE“ mit kurzem Pulsieren, klappt nach 6 s auf Symbol + Pfeil zusammen (wieder offen bei neuem Ziel, Szenenstart oder nach dem Schließen eines Fensters). Quest-Ziel öffnet das Tagebuch an genau der Quest, auch aus dem Raid-Ergebnis.
- **Abandon:** nur Händler-Quests (nicht Story, Geheim, automatisch), Fortschritt weg, ausgegebene Items und gefundene Questitems gehen zurück. Ablehnen gibt es nicht: verfügbare Quests bleiben einfach verfügbar (ohne Punkt, sobald angesehen).
- Behoben nebenbei: lange Quest-Listen verkleinerten die ganze Seite (Händler-Quests winzig). Die Seite ist jetzt so hoch wie das Fenster, die Liste scrollt.
- Geprüft im Play Mode (2400x1080, 2340x1080, Spielstand gesichert/zurückgelegt): Pille offen/zu, Tagebuch, Annehmen, Abandon, Main story, Händler-Quests, Raid-Ergebnis. 683 EditMode-Tests grün (neu: Journal, Seen, Abandon).
- **Annahme (bitte bestätigen):** Abgeben geht direkt im Tagebuch, nicht nur beim Händler. Nur Lieferungen an einen anderen Händler führen zu dessen Quests-Seite.

## Stand 21.12., Mac: Nacht-Raid, Loot-Stufen, kleinerer Safe

- **Nacht-Raid** (`Raid/DayNight/NightRaid.cs`, Wahl „Night“ im Raid-Fenster, nicht Tutorial/Arena), Orhan: „nachts soll wirklich schwer sein“: +1 Gegner je Trupp (gespawnt beim Szenenladen vor `SquadBrain.Start`, keine Scavenger, nicht extra registriert, `RaidManager.Start` zählt alle), Stufen-Würfe +0,15 Schwierigkeit, Gegner-HP ×1,2 (`RangedEnemy.HealthScale`), Verstärkung ab 45 % statt 60 %, Wellen alle 0,75×, +1 je Welle, max. +3 gleichzeitig. Belohnung: Kisten/Leichen +25 % Items (`NightRaid.ExtraItems`), Raid-XP +25 %. Play Mode Suburbs: Tag 21 Gegner / 7 Elite, Nacht 29 / 15, keine Fehler. Tests `NightRaidTests`.
- **Loot-Stufen:** `Loot_Tier1-3` enthielten bisher keine W2-Ware (Builder lief nicht). Jetzt neu gebaut mit festen 25 % Tauschwaren je Seltenheit (`CombatContentBuilder.BarterShare`), neues Menü `Dustline > Build Loot Tiers` (nur die Stufen-Tabellen, nichts sonst).
- **Safe:** Locker gibt `3 + (L+2)/2` = 4 bis 9 Plätze (vorher 4 bis 13), mit Hidden pocket max. 14 (vorher 18). `SafeBox.Slots` nutzt jetzt dieselbe Regel.
- Questitems (Kategorie `Quest`) filtert der Stufen-Builder aus.

## Stand 21.12., Mac: Questlines und Hauptstory (Quest-System)

- **Gebaut:** Quest-System `Scripts/Quests/` nach `docs/questline-masterplan.md`. Daten als JSON in `Resources/Quests/` (eine Datei je Händler, `quests.main.json` mit Hauptstory und Geheimquests, `quests.places.json` mit 46 Orten auf Valeria/Suburbs/Industrial). `QuestPack` lädt und prüft (Items, Maps, Orte, `after`-Ketten ohne Kreis, Flags, Kristall-Deckel 110), `QuestBook` ist die Zustandsmaschine (Locked → Available → Accept → Active → Ready → Turn in → Done, dazu Hidden für [IND] und Geheimquests), `QuestRaidDirector` hängt sich selbst in jeden Raid auf Valeria/Suburbs (nicht Tutorial/Arena): legt Questitems in die nächste Kiste am Fundort (`LootContainer.AddExtra`), zeigt Quest-Orte mit Pfeil und Ring (`GuideMarkers`), zählt Kills mit Map/Waffe/Klasse/Entfernung/Ort, durchsuchte Kisten/Leichen, Heilen, Halten/Ablegen, Verderben (Kühlbox 4 min) und gibt am Raid-Ende einen `RaidReport` an das Buch.
- **Arten:** KILL, BOSS, SEARCH, EXTRACT, FETCH (nur mit Extraktion), HANDIN (live aus dem Lager), DELIVER (an anderen Händler, ohne ihn an den Geber), VISIT (Halten, mit Extraktion, optional `night`), PLACE (Item aus dem Rucksack ablegen), STREAK (Tod bricht die Serie), RAIDS (Raids mit Mindest-Kills), HEAL, STATE (Tutorial, Camp-Führung, gebaute Händler, Rang 2). Entscheidungen (`choices`) mit eigenen Zielen, Belohnungen und Flags; `one_raid` + `raid_minutes` für Zeitlimits; ausgegebene Items (`issue`) mit „New …“-Knopf bei Verlust; Belohnungen: Coins, XP-Stufe S/M/L/XL/Boss, Kristalle, Items, Titel, Kosmetik, Flags, frühe Deals (`TraderStock.OpenedEarly`).
- **Inhalt:** 90 Quests: Quartermaster 18, Weapon Dealer 20, Armor Dealer 17, Scrap Dealer 18, Hauptstory 14, Geheim 3. **10 davon brauchen Industrial** (WD 05-01..03, SD 04-02 und 04-03, MAIN 4-01..5-02): versteckt, bis `RaidMaps` die Map spielbar meldet, dann öffnen sie von selbst. Kapitel n öffnet mit Händler-Rang n (Rang-Quests der Händler unverändert, wie im Masterplan). Kristalle gesamt 108 (spielbar heute 78).
- **Questitems:** Kategorie `Quest` (Enum-Wert 8, am Ende), 18 Assets `Item_Q*` per **`Dustline > Build Quest Items`** (nur Questitems + Katalog, sonst nichts). `gen-cs.js` schreibt jetzt auch `EconomyContent.QuestItems` und `EconomyContent.Planned` (Katalog-Items, die es im Spiel noch nicht gibt). Kein Händler kauft Questitems, sie passen nicht in den Safe.
- **UI:** Händlerfenster hat den Reiter **Quests** (Liste nach Kapitel, Chip „Main story“ für Maras Story, Lieferungen, rechts Text/Ziele/Belohnung/Knopf). Raid-HUD: bis zu 2 verfolgte Quests oben links unter der Lebensleiste (`QuestTracker`, nimmt keine Touches), Halte-Balken und Verderb-Timer; Raid-Ergebnis zeigt bis 3 Quest-Zeilen. „Nächstes Ziel“ kennt Quests (fertig → laufend → neu, vor den Rang-Aufgaben) und öffnet den Quests-Reiter. Neues Fortschritts-Ereignis `quest_done` (Pass und Aufträge kennen es).
- **Per Screenshot geprüft** (Play Mode, 2340x1080, Spielstand gesichert und zurückgelegt): Quests-Reiter Quartermaster, Main-Story-Chip, Tracker im Valeria-Raid (keine Überlappung mit Lebensleiste, Uhr, Minimap, Knöpfen, Sticks), Logbuch lag im Koffer im Bauernhaus. **Nicht gespielt:** echte Abgabe im Raid, PLACE/VISIT-Zonen, Kühlbox-Timer, Boss-Quests.
- **Simulation** (`fix`, ohne Industrial, Werte aus den echten Quests, Befehl unten): Regelmäßig **Level 27 an Tag 30** (ohne Quests 22; Ziel der Analyse 26), Level 10 Tag 4, Level 30 Tag 42; alle spielbaren Quests nach ~60 Tagen. Gelegenheit Level 10 an Tag 9 (vorher 14).
  `node tools/economy/sim/sim.js fix --set industrial=false --set 'quests={"chapters":{"quarter":[4,5,5,4],"weapon":[4,4,5,4],"armor":[4,4,4,5],"scrap":[5,5,4,2]},"main":14,"secret":3,"coins":[53,146,212,536,1200],"mainCoins":140,"xp":[390,706,1210,2420,3000],"mainXp":1200,"crystalsTotal":78,"perRaid":0.3,"indFrom":4}' --set caravan=null --set collections=null --set dailies.perDay=3 --set xp.perKill=12 --set xp.extractBonus=50 --set xp.lootDivisor=15`
- **Tests:** `QuestTests` (24: Zustände, Zählen mit Filtern, Serie, Zeitlimit, Entscheidungen, Lieferung/Neuausgabe, versteckte/automatische Quests, Belohnungen auf später, Speichern/alte Dateien, Validator, Inhalt gegen echten Katalog, Maps, Händler-Sortiment und 1,5×-Regel). Ganze EditMode-Suite 662/662 grün.
- **Neue Quest anlegen:** Eintrag in die passende `Resources/Quests/quests.*.json` (Felder siehe `QuestData.cs`; `giver`, `chapter` bzw. `act`, `objectives`, `reward`, optional `after`, `maps`, `choices`, `issue`, `turnin_if`). Neuer Ort → `quests.places.json` (x/z aus `ValeriaLayout`/`SuburbsLayout`, Kiste in < 9 m für FETCH). Neues Questitem → `tools/economy/data2.js` (Kategorie `Quest`), `node tools/economy/gen-cs.js`, `Dustline > Build Quest Items`. Danach `QuestTests` laufen lassen (prüft alles); ein Fehler schaltet im Spiel alle Quests ab (Warnung im Log).
- **Annahmen (bitte bestätigen):** Kopfschuss/leise gibt es nicht → WD-03-03 „3 Raider in Sunset Heights“, QM-03-02 „nachts mit Pistole“; Schrotpatronen fehlen → 40 Pistolenmunition; Antibiotika/Heilsalbe/Haftbombe fehlen in Abgaben → Spritze, Medical Tape, Chirurgie-Set, Splittergranate (AD-03-01, AD-04-03 A). QM-01-04: 2 Kisten in der Kapelle (es stehen nur 2). QM-02-03: 3 Medical Boxes in den Suburbs statt Apothekenregale. SD-03-01: Sender bringt der Spieler selbst mit (ausgegebene echte Sender wären eine Geldquelle beim Verkaufen). Schlüssel sperren noch nichts (W11). Hauptstory liegt im Tagebuch (Character > Quests > Main story) und weiter als Chip bei jedem Händler; Mara öffnet sie. Questitems liegen in der nächsten Kiste am Fundort, gibt es keine, auf dem Boden.
- **Offen:** Belohnungen, die es im Spiel noch nicht gibt (Blaupausen, Schlüssel, Stash-Karten, Lockpick, Scopes, Trauma Kit, Heilsalbe, Power Core), bleiben als „owed“ im Spielstand und kommen automatisch, sobald das Item im Katalog ist. Werkbank/W3 nicht nötig gewesen. Kosmetik (Medic Armband, Dealer's Apron, Guard Cap, End-Dekos) und Titel werden gespeichert, aber nirgends getragen/angezeigt außer im Quests-Reiter. Karawanen-Belohnung (SD-04-04) und −15 % Tempo der Ikonenkiste fehlen. Quest-Orte nicht auf der Minimap. Texte nur im JSON (kein `strings.json`). Tages-/Wochenaufträge bleiben getrennt (`Scripts/Orders`). Industrial: Orte `i_*` sind Platzhalter-Koordinaten, beim Bau der Map anpassen.

## Stand 21.12., Mac: Prüfrunde Valeria/Suburbs, erster Android-Build

- **Valeria geprüft (Play Mode, 2340x1080):** Start, Wege (NavCheck ok), 6 Trupps, Stufen, Ausgänge (North Road, Creek Ford ab 4:00, Radio Mast), Raid-Uhr bis Sturm/Overtime, Boss-Totenkopf, Windmühle, Cutaway Kapelle/Laden/Scheune: ok. Behoben: Sturm-Banner lag über der Lebensleiste (`RaidClockView`, `e12c7af`); Dressing zu 16-m-Chunks verschmolzen, Kisten-Deko ohne Schatten (`ValeriaBuilder`, `801af16`, `ValeriaPieces.asset` 16,9 → 21,8 MB).
- **Valeria Draw Calls (Handy-Asset, mit Gegnern):** Spawn 69, Unfall 128, Hof 204, Scheune 168, Kapelle 169, Platz 216, Ruine 257, Wachposten 235, Camp 263, Radio Mast 190. Noch über 200 an 5 Stellen. Größte Kosten: Kisten-Prefabs (~17 Renderer je Kiste), Häuser (~28 Submeshes), Chunks mit bis zu 21 Materialien (Paletten-Merge wie `SuburbsPalette` würde helfen, betrifft geteilte Assets, offen). Erst am Handy messen, dann entscheiden.
- **Valeria offen (Gestaltung):** am Radio Mast steht kein Mast (kein Modell), `Silo.fbx` ungenutzt, Windmühle beim Ausblenden SetPass ~117, „SCRAP WARLORD“ überlappt den DEV-Knopf (nur Dev-Build).
- **Suburbs geprüft:** Schaukel hängt, Tor mit Van passierbar, Westbresche ok, Nacht: Lichterketten an. Draw Calls Handy-Asset: Westbresche 166 (Tag) / 168 (Nacht), Tor 102, Spielplatz 133, Ost 98, Start 61, Kirche 133, Heights nachts 148. Die alten 208 waren mit PC-Asset gemessen.
- **Entschieden (Orhan):** Material-Anzeige im Camp bleibt weg. Lore Block Captain = Sicherheitschef von Sunset Heights gilt. Depth/Opaque-Texture im `PC_RPAsset` aus (Mobile-Praxis, kein Shader nutzt sie, `4214199`).
- **Android:** Modul am Mac installiert (Unity CLI `install-modules -m android`). Build: Menü `Dustline > Build Android Dev APK` oder batch `unity build --target Android --execute-method Dustline.EditorTools.AndroidBuild.BuildDev -o Builds/Android/Dustline-dev.apk` (Development, Debug-Key, `/Builds/` ignoriert).
- Kampf-Lesbarkeit und Sound noch nicht angefasst (Orhan: später).

## Stand 20.12. abends, PC: Valeria neu (WIP), Raid-Uhr, Boss-Totenköpfe auf der Minimap

- **Tutorial unverändert:** Die alte Valeria-Karte liegt byte-gleich als `Scenes/Raid_Tutorial.unity` (Kopie des Originals), der Tutorial-Raid lädt nur sie (`SceneNames.RaidTutorial`, HubController). Keine Uhr, keine Trupps, keine neuen Props dort. Test `ValeriaSceneTests.TutorialScene_IsTheUnchangedOriginalMap` (Start, Ausgang, 7 Gegner, 16 Kisten, Tutorial-Objekt) schützt sie.
- **Neue Valeria Village** (`Scenes/Raid.unity`, 112 m, Bauerntal): Lastwagen-Unfall am Start, Hof mit Scheune, Wasserturm und Windmühle, Kapelle, Dorf mit Brunnen und Laden, Ruine, alter Wachposten mit Wachturm, Lager des Scrap Warlord. Daten in `ValeriaLayout.cs`, Bau mit **`Dustline > Build Valeria`** (wiederholbar; NavMesh, Minimap-Bake, NavCheck). Eigener kleiner Bausatz `tools/blender/make_valeria_kit.py` → `Art/Models/Valeria` (Windmühle, Silo, Wachturm, Brunnen, Heu, Zaun, Tränke, Heuwagen, Ortsschild), Rest aus dem Suburbs-Kit. `ValeriaLife`: Lichter nachts, Rauch, Windmühle dreht.
- **Inhalt:** 3 Ausgänge (North Road immer offen; Creek Ford ab Minute 4; Radio Mast „Call-in“ 10 s laut, lockt Gegner), 27 Kisten mit Loot-Stufen (Straße 0, Hof/Dorf 1, Wachposten/Lager 2), 6 Trupps (Camp/Wache/Runde) inkl. Bomber, Marksman, Stürmer; Veteran/Champion je Zone über `SquadTiers`, Boss-Wache mindestens Veteran.
- **Raid-Uhr** (`RaidClock`, `RaidEscalation`, HUD `RaidClockView` links neben der Minimap): Valeria 12 min, Suburbs 20 min. Ab 60 %: Verstärkung vom Kartenrand (EnemyRoster, nie Scavenger, härter mit der Zeit), Warnung 2 min vorher, bei 100 % Sturm (alle Ausgänge offen, Call-in ohne Wartezeit), danach Overtime mit Jagd. Nur Text-Banner, keine neuen Sounds. Nicht im Tutorial, nicht in der Cheat-Arena.
- **Minimap:** roter Totenkopf am Boss-Heim (klein und groß), nur solange der Boss lebt; geschlossene Ausgänge grau, Name mit Status.
- **Ansehen:** Szene `Assets/_Project/Scenes/Raid.unity` im Editor öffnen, oder im Spiel Raid-Auswahl → „Valeria Village“.
- **Nicht gemacht / offen:** kein Play-Mode-Test der neuen Karte (Wege, Trupps, Uhr-HUD bei 2340x1080, Boss-Totenkopf, Kamera am Start) — das ist der erste Schritt morgen. Windmühlen-Rotor-Achse und die Höhe der neuen Blender-Teile nur in Blender geprüft. Cutaway in Kapelle/Laden/Scheune ungesehen. Performance (Draw Calls) ungemessen. `mvp-check.md` noch nicht abgehakt (P1-5, P1-8).
- **Weiter:** 1) Play Mode Valeria (Save sichern), Kamera/Startbereich, Trupps, Ausgänge prüfen. 2) Bei Bedarf `ValeriaLayout` anpassen, `Dustline > Build Valeria` neu laufen lassen. 3) Draw Calls messen, ggf. Dressing/Forest ausdünnen. 4) mvp-check aktualisieren.
- **Achtung:** Menüs, die auf die Szene „Raid“ zielen (`Set Up Raid Enemies`, `ContainerBuilder`, `RaidSceneryBuilder`, `TutorialBuilder` jetzt auf Raid_Tutorial), würden jetzt die neue Valeria verändern; nicht laufen lassen. `SuburbsBuilder` liest das Scavenger-Aussehen weiter aus Raid.unity (funktioniert, die neuen Scavenger tragen es).

## Stand 20.12., PC: Soundeffekte (neu), Musik/Ambience noch offen

- **Soundeffekte** (Orhan wollte jetzt doch welche): 341 selbst synthetisierte WAVs (77 Sounds mit Varianten) in `Assets/_Project/Audio/Sfx` (Schüsse je Waffenklasse nah/fern, Explosion, Nachladen in Teilen, Hülsen, Einschläge je Material, Kugel-Vorbeiflug, Schritte gehen/rennen auf 7 Böden, Ausweichrolle, Treffer, UI-Tick). Sehr leise abgemischt (Schuss -14 dBFS Spitze, Schritte ca. -50 LUFS), Effekte-Regler Standard 70 %. Details, Pegeltabelle und Neubau: `docs/sound-design.md`.
- **Nicht angehört** (ich kann nicht hören, nur messen): Orhan bitte im Editor **Dustline > Audio Preview** oder im Cheat-Menü-Tab **Audio** durchhören und sagen, was zu laut/leise/künstlich ist. Änderungen: `tools/audio/params.py`, dann `python tools/audio/build_all.py`.
- Code: `Scripts/Audio` (AudioService, Sfx, FootstepTracker, SurfaceMap, UiSounds), die alte Laufzeit-Synthese (`FxSynth`) ist raus, `FxSynth.Sound`-Namen laufen über `Sfx.Legacy`. Tests: `AudioTests`.
- **Offen (Phase 2, noch nicht angefangen):** Musik (Base chillig, Raid mit Ebenen explore/alert/combat) und Umgebungsgeräusche (Tag/Nacht/innen/Camp), eigene Regler Musik 0,5 / Ambience 0,6 mit Stumm-Schalter. Weitermachen: Generator `tools/audio/music.py` + `ambience.py` (gleiche dsp.py), Ausgabe `Assets/_Project/Audio/Music|Ambience` (Importregeln stehen schon in `Editor/Audio/SoundLibraryBuilder.cs`: Musik Streaming, Ambience Compressed In Memory), Abspielen als eigener Teil im AudioService (Loops mit Überblendung), Zustandslogik als reine Klasse mit Tests. Extraktions-Piepen (`extract_beep`) liegt bereit, ist aber noch nicht angeschlossen.

## Stand 20.12., PC: Kampfdruck, vier neue Gegnertypen, Veteranen und Champions

- **Zielen (MVP-Check Befund 2, P1-3):** Gegner halten vor (`EnemyAim.LeadPoint`: Abfangpunkt aus Spieler-Geschwindigkeit und Kugelflugzeit, je Schuss mit Fehler `aimNoise`). Vorhalten je Typ: Scavenger 0 (bleibt dumm), Shotgunner 0,3, Tank/Stürmer 0,4, Warlord 0,5, Raider 0,6, Captain 0,75, Rifleman 0,85, Marksman 0,9. Kugeln statt überall 13 m/s: Scavenger 14, Warlord/Tank 15, Shotgunner/Stürmer 16, Raider 18, Captain 20, Rifleman 24, Marksman 32. Vorwarnung: das rote Glühen wie bisher plus eine dünne rote **Ziel-Linie** in den letzten 0,3 s der Vorwarnung (Raider, Rifleman, Captain, Warlord, Tank); der Marksman zeigt sie die ganze Vorwarnung (1,1 s) und **friert sein Ziel 0,25 s vor dem Schuss ein** (Linie wird weiß): wer dann die Richtung wechselt, wird verfehlt.
- **Trupp-Taktik:** Raider (50 %), Shotgunner (50 %), Stürmer (60 %) umkreisen den Spieler dauerhaft in eine Richtung, sobald ein Kamerad in 15 m kämpft (Flanke). Raider werfen eine Granate (`Grenade_Enemy`, alle 12 s) nur auf einen Spieler, der 2,5 s sichtbar hinter Deckung steht (`grenadeOnlyAtCover`). Tank feuert Salven von 10 Schuss und dreht sich dabei halb so schnell.
- **Rüstung (P1-4):** Teile wirken multiplikativ, Obergrenze 60 % (`Equipment.ArmorCap`, `Equipment.Stack`). Spätausrüstung 0,42/0,22/0,16 = 62 % → 60 %. Begründung: die volle Ausrüstung verlängert das Überleben um ×2,5 (vorher ×5 bei 80 %), jedes Teil zählt noch auf dem Weg zur Grenze, ein Raider-Trupp bleibt gefährlich.
- **Rail Gun:** 52 Schaden alle 0,6 s (vorher 140 / 1,6 s), 6 Schuss je Ladung (vorher 4), **durchschlägt 2 Körper und die Tank-Platte** (`WeaponDefinition.pierce`, `DamageFlags.Piercing`). Kein normaler Gegner stirbt mehr mit einem Schuss Standardmunition (Raider 2 Schuss / 0,6 s), Einzelziel-DPS 87 (AR 107), gegen Gruppen in Reihe die beste Waffe. Zugang über Kristallkisten unverändert.
- **Neue Typen** (Prefabs `Prefabs/Enemies/Enemy_Tank|Bomber|Stormer|Marksman`, Daten `ScriptableObjects/Enemies`, Rolle `EnemyDefinition.role`):
  - **Tank** 320 HP, 2 m/s, dreht 70°/s, Abstand 3–6,5 m, Tank-LMG 10 × 3,5 mit 14° Streuung, 0,8 s Vorwarnung. `TankPlate`: von vorn (120°) nur 35 % Schaden, der orange Kanister auf dem Rücken nimmt 130 %, Rail Gun und Explosionen ignorieren die Platte. Aussehen: Helm, Schwarz, Stahlplatte mit Warnstreifen, Schulterplatten, Größe 1,3.
  - **Bomber** („Sprengstoff“) 45 HP, 4,4 m/s (schneller als der Spieler), keine Waffe. Läuft auf den Spieler zu, zündet auf 2,2 m: blinkendes Licht, roter Ring mit dem Radius, 0,9 s Zündzeit, dann 45 Schaden in 3,5 m (am Rand 35 %), **trifft auch Gegner**. Wird er vorher erschossen, explodiert er 0,15 s später, wo er fällt. Explosionen treffen Westen ×3, deshalb Kettenreaktion bis etwa 3,5 m. `ExplosiveVest`, gelbe Weste aus Primitiven, Irokese.
  - **Stürmer** 90 HP, 4,6 m/s, kommt im Zickzack, Abstand 1,5–3,5 m, Scattergun 5 × 4 (26°), 0,3 s Vorwarnung. Blau, Schutzbrille, lange Haare.
  - **Marksman** 60 HP, 3 m/s, bleibt auf 12–17 m, 22 Schaden alle 3,2 s, Laser-Vorwarnung 1,1 s (siehe oben). Kapuze, Grün/Tarnhose, Ridge-Karabiner.
- **Stufen** (`EnemyTiers`, `RangedEnemy.SetTier`): **Veteran** ×1,45 HP, ×1,2 Schaden, +0,15 Vorhalten, Streuung ×0,8, nimmt 85 % Schaden, Größe 1,1, orange Schulterplatten und Ring am Boden, orange Lebensleiste, +1 Item aus `Loot_Tier2`. **Champion** ×2,4 HP, ×1,35 Schaden, +0,25 Vorhalten, nimmt 75 %, Größe 1,22, goldener Ring, goldene Schulterplatten, rotes Visier, Banner auf dem Rücken, +1–2 Items aus `Loot_Tier3`. Kosten: 2–5 Draw Calls je Elite (eigene Teile, ein geteiltes Unlit-Material je Farbe, keine Schatten).
- **Suburbs** (`SuburbsLayout.Squads`, Szene neu bestückt mit `Dustline > Place Suburbs Enemies`): Allee West Raider + Stürmer, Kirche 2 Scavenger + Bomber, Park Marksman + Scavenger (Runde), Supermarkt + Bomber, Schule Tank + Raider + Rifleman (Runde), Boss Captain + Raider + Stürmer. Stufen würfelt `SquadTiers` beim Laden von `Raid_Suburbs` je Trupp nach Zone (Eingang 0,05, Allee 0,3, Park 0,4, Markt 0,55, Schule 0,65, Sunset Heights 0,9): Veteran-Chance 5–41 %, Champion 0–11 %, höchstens ein Champion je Trupp, keiner am Eingang, die Boss-Wache ist mindestens Veteran.
- **Haken für andere Karten (Valeria, Industrial, Verstärkung):** `EnemyRoster` (Prefab-Namen, `Pick(difficulty, random)` → Typ + Stufe, Bosse nie, Tank ab 0,5, Marksman ab 0,3, Stürmer ab 0,2, Bomber ab 0,15; `Spawn(prefab, tier, pos, rot)`), `EnemyTiers.Roll/Escalation(minuten)` (ab Minute 4 +0,06 je Minute, max. +0,5), `SquadTiers.AssignSquad(brain, difficulty, bossSquad, random)`. Laufzeit-Zugriff auf alle Prefabs und Stufen-Loot: `Resources/Enemies/EnemyContent.asset`. Achtung: das Scavenger-Prefab hat keinen Avatar (die Szene-Scavenger tragen ihn), gespawnte Scavenger wären Kapseln; per Spawn lieber andere Typen nehmen. `Spawn` meldet den Gegner beim `RaidManager` an (Kills/XP).
- **Werkzeuge:** `Dustline > Build Enemy Roster` (nur Gegner-Werte, neue Typen, Kugeltempo, Rail Gun, `EnemyContent`, Cheat-Menü-Liste; wiederholbar; **nach `Build Combat Content`/`Build Suburbs Content` erneut ausführen**, die setzen die Raider-Granate zurück). `Dustline > Place Suburbs Enemies` (nur die Gegner der Suburbs-Szene neu, über `SuburbsBuilder.PlaceEnemies`). Neue Typen stehen im Cheat-Menü/Arena.
- **Zahlen** (Monte Carlo, `node tools/combat/combat-sim.js new|old`; 100 HP, Trefferquote und Zeit bis zum Tod bei 0 / 37 / 60 % Rüstung; „läuft“ = immer seitwärts, „Haken“ = Richtungswechsel alle 0,3–0,7 s, „geübt“ = Haken + Ausweichen am Ende der Vorwarnung):

| Gegner | steht | läuft seitwärts | Haken | geübt |
| --- | --- | --- | --- | --- |
| Scavenger | 100 %, 22 / 35 / 55 s | 0 % | 18 % | 7 % |
| Raider | 100 %, 16 / 25 / 39 s | 53 %, 30 / 47 / 74 s | 41 % | 28 %, 57 / 90 / 141 s |
| Rifleman | 100 %, 25 / 40 / 63 s | 76 %, 33 / 52 / 82 s | 46 % | 3 % |
| Shotgunner | 72 %, 15 / 24 / 38 s | 44 % | 48 % | 19 % |
| Captain | 100 %, 10 / 15 / 24 s | 75 %, 13 / 20 / 32 s | 52 % | 32 %, 30 / 48 / 75 s |
| Tank | 91 %, 12 / 19 / 30 s | 35 % | 39 % | 17 %, 64 / 101 / 159 s |
| Stürmer (auf 2,5 m) | 98 %, 8 / 13 / 20 s | 72 % | 72 % | 58 %, 14 / 22 / 34 s |
| Marksman | 100 %, 19 / 31 / 49 s | 76 % | 33 % | 0 % |

  Vorher (alle 13 m/s, ohne Vorhalten) traf seitwärts Laufen **0 %** bei jedem Fernkämpfer. Jetzt: Stehen und stur Laufen werden bestraft, Haken und Ausweichen halbieren bis dritteln den Schaden. Stürmer muss man töten oder auf Abstand halten. **Spieler gegen neue Gegner** (DPS-Tabelle MVP-Check): Tank von vorn AR 8,5 s / Pistole 42 s, von der Seite AR 3,0 s, von hinten AR 2,3 s / SMG 3,8 s, Rail Gun 3,6 s (7 Treffer); Bomber Pistole 5 Treffer ≈ 2 s, SMG 0,6 s; Stürmer Pistole 4 s, AR 0,8 s; Marksman Pistole 2,5 s, Rail 2 Schuss. Champion-Raider ≈ 270 effektive HP (AR 2,5 s).
- **Tests:** `CombatPressureTests` (Vorhalten, Rüstung, Platte, Durchschlag, Bomber-Kette, Typ-Werte, Stufen, Roster, Rail Gun, TTK-Grenzen), `BalanceTests` (Bomber ohne Waffe), `GearWearTests`/`HubDataTests` auf multiplikative Rüstung angepasst.
- **Offen:** Schadenszahlen zeigen den Rohschaden (nicht den von der Platte geminderten). Champions haben einen Namen (`EnemyTiers.ChampionName`), der noch nirgends angezeigt wird. Nacht-Bonus (P2-1) nicht gebaut. Am Handy nicht gespielt: ob die Ziel-Linie auf 6 Zoll gut lesbar ist und ob der Stürmer zu hart ist (Playtest-Frage).

## Stand 20.12., PC: Camp-Performance (Draw Calls)

- **Gemessen** im Play Mode bei 2340 x 1080 (`UnityStats`, Editor mit `PC_RPAsset`, dieselben Punkte vorher/nachher): Spawn 456 → 200, Mara/Zelt 394 → 180, Händlerreihe (4 Gebäude) 826 → 250 (SetPass 175 → 62), Händlerreihe mit offenem Lager-Fenster 847 → 266. Mit dem Handy-Asset (`Mobile_RPAsset`, zur Laufzeit umgeschaltet) nachher: 114 / 100 / 152 / etwa 170, also unter 200. Ein „vorher“ mit Handy-Asset wurde nicht gemessen (grob geschätzt 500 an der Händlerreihe). Am Gerät nicht gemessen.
- **Der Editor misst doppelt:** `PC_RPAsset` hat Depth- und Opaque-Texture an (kein Shader nutzt sie), dadurch zeichnet URP alles ein zweites Mal vor. Das Handy-Asset hat beides aus. Nicht angefasst (globale Einstellung); wer im Editor ehrlich messen will, schaltet `QualitySettings.renderPipeline` auf `Mobile_RPAsset`.
- **Gebäude, Stände, Zelt, Wegweiser** (`Scripts/Hub/CampMerge.cs`): die vielen Teile eines Modells (45 bis 100 Renderer) werden beim Aufbau zu einem Mesh je Aussehen verschmolzen (Shader, Farbe, Glätte, Textur, Schatten, Klasse), 10 bis 26 je Gebäude. Collider, `Interact`, Namen, Auswahl, Vorschau-Tönung (`PlacedObjectView`) und `HubInteractable` bleiben. Teile mit Animator werden nie angefasst.
- **OcclusionFader bleibt gleich:** Böden/flache Teile heißen danach `Floor Merged ...` (blenden nicht mit aus), Dächer `Deco_Roof Merged ...` (weichen aus, wenn der Spieler darunter steht), und `MergedBoundsHint` merkt sich die Kästen der Einzelteile, damit nur Teile ausblenden, die wirklich zwischen Kamera und Spieler stehen (kleiner Haken in `OcclusionFader.Refresh/LateUpdate`). Vorher/nachher-Screenshot der Händlerreihe verglichen: Boden bleibt fest, Dach wird durchsichtig wie vorher.
- **Szenerie:** `BaseEnvironment` (Kiefern, Felsen, Container, Sandsäcke) und Zaun (`Border`) werden zu 12/16-m-Chunks verschmolzen. Die großen Boden-Meshes bleiben, werfen aber keinen Schatten mehr (auch die Boden-Quads in `BaseWorld`). Teile unter 0,7 m werfen im Szenenkram keinen Schatten.
- **Gras und Kiesel** (`CampClutter`, aus `CampLife`): 170 einzelne Objekte → je 16-m-Chunk ein Mesh pro Sorte, unter Gebäuden ausgeblendet (baut nur geänderte Chunks neu). Gleiche Streuung wie vorher.
- **Animation nur im Bild:** Siedler und NPCs rufen `CharacterVisual.Tick` nur noch auf, wenn sie im Kamera-Frustum sind (`CampCulling.InView`, ein Frustum pro Frame).
- **Voraussetzung:** Alle Camp-FBX (`Buildings`, `Hub`, `Deco`, `Hub_Environment`) sind jetzt lesbar importiert (Read/Write), sonst bleibt ein Teil unverschmolzen und `CampMerge` warnt einmal. Das war auch für die Runtime-`MeshCollider` im Build nötig.
- **UI:** UI Toolkit macht im Camp nur etwa 6 bis 20 Draw Calls (offenes Lager-Fenster +18), kein Handlungsbedarf.
- Neu zu Gebäuden: Neue Modelle brauchen nichts, `PlacedObjectView` verschmilzt jedes. Teile, die später animiert werden sollen, bekommen einen `Animator`/`Animation` im Elternobjekt, dann bleiben sie einzeln.
- Tests `CampMergeTests` (13); EditMode 612/616, die 4 roten sind `RaidClockTests`/`ValeriaSceneTests` (Valeria-Arbeit, nicht von diesem Block). Nicht gepusht.

## Stand 20.12., PC: Raid-XP, Tages-/Wochenaufträge, Raid-Abbruch zählt als Tod, „Nächstes Ziel“

- **Raid-XP (MVP-Check P0-3):** `RaidRewards` Kill 5 → 12, Extraktion 15 → 50, Lootwert/30 → /15 (Lootwert = Verkaufswert der mitgebrachten Items inkl. Safe). Valeria-Raid etwa 135 statt 50 XP. Simulation (`fix`, ohne Industrial, ohne die 90 Quests, ohne Karawane/Sammlungen), Regelmäßig: heute Level 10 an Tag 32, Waffe T3 Tag 49, 85 Wand-Tage → nur neue Raid-XP Tag 13 / 22 / 83 → **neue Raid-XP + 3 Tages- und 4 Wochenaufträge (gebaut) Tag 7 / 11 / 46**, Gelegenheit Level 10 an Tag 14 statt 147. Ziel der Analyse (Level 26 an Tag 30) braucht noch die Quests. Befehl: `node tools/economy/sim/sim.js fix --set industrial=false --set quests=null --set caravan=null --set collections=null --set dailies.perDay=3 --set xp.perKill=12 --set xp.extractBonus=50 --set xp.lootDivisor=15`.
- **Aufträge (P1-1)** `Scripts/Orders/`: Daten `Resources/Orders/orders.base.json` (gleiches Schema wie die Pass-Challenges + `name`, `xp`, `coins`, `crystals`; Zählen über `Pass.ChallengeCount`, das jetzt auch der Pass nutzt). Täglich 3 (leicht/mittel/schwer, 400–600 XP, 90–200 Münzen), wöchentlich 4 aus 7 (2000 XP, 300–600 Münzen, je 2 Kristalle = 8/Woche). Ziehung wie beim Pass (Seed = Tag/Woche, gleich für alle), Wechsel 04:00 bzw. Montag 04:00 (`LiveClock`), Fertiges wird beim Wechsel automatisch ausgezahlt. `needs`: `map:<id>`, `level:<n>`. Abholen sendet `quest_daily`/`quest_weekly` an den Pass. **Neue Aufträge/Events = weitere JSON-Datei in `Resources/Orders`** (Pools werden zusammengelegt, Validator prüft XP-Untergrenzen und Kristall-Deckel). UI: Geschenk-Fenster, neuer Reiter **Orders** (Daily Bonus | Orders | Season Pass | Challenges), Zeilen-Code mit den Challenges geteilt. Spielstand `SaveData.orders`.
- **Raid-Abbruch (P1-6):** `RaidManager.BeginRaidSave` schreibt beim Start einmal `raidInProgress` (nicht im Tutorial-Raid, Arena schreibt nie), `EndRaid` löscht es. Ist es beim Laden noch gesetzt (`GameState.ResolveAbandonedRaid`): wie Tod (Rucksack weg, 25 % Verschleiß, Verlust getragener Teile nach `GearLoss`, Safe bleibt, +1 Tod), Toast im Camp.
- **Nächstes Ziel (P1-2)** `Scripts/Progression/NextGoal.cs` (rein, getestet): Belohnung abholen → Händler-Rang bereit → Gebäude-Upgrade möglich → Skillpunkt → Händler-Aufgabe mit Fortschritt → offener Auftrag → Level-Tor → sparen auf Gebäude → Pass-Tier → Raid. Eine Zeile unter der Profilkarte (erst nach dem Camp-Tutorial) und im Raid-Ergebnis; Antippen öffnet das Fenster (aus dem Raid: zurück ins Camp, dann öffnen).
- Tests: `OrderBoardTests`, `NextGoalTests`, `RaidSaveIntegrityTests`. Offen: Tageswechsel mitten im Raid zählt zum neuen Tag; Auftrags-Zeile im Raid-HUD (nur im Ergebnis).

## Stand 20.12., PC: Suburbs lebendiger, Wege nach Sunset Heights, Schaukel

- **Bugs:** Die alte Schaukel hatte 2-cm-Ketten (aus der Spielkamera unsichtbar, Sitze schwebten); ersetzt durch `Swing_Fixed` aus `suburbs_life.fbx`, Sitze pendeln (`Anim_SwingSeat*`). Sunset Heights: Zaun hat jetzt 4 Öffnungen (`SuburbsLayout.FenceOpenings`): Haupttor 8 m mit Wrack-Van quer (Lücke ca. 3 m), Barrikaden, Wachposten (Schuppen, Sandsäcke, Laterne), schwingender Torflügel; Breschen West (x -53), Park (x -20, mit Trampelpfad `side_path` vom Park) und Ost (x 46). NavMesh: alle Öffnungen begehbar, Start bis Boss-Villa 175 m ≈ 44 s, Ausgänge unverändert (28 / 46 / 57 s).
- **Leben (Daten in `SuburbsDressing`/`SuburbsLayout`, Laufzeit in `SuburbsLife` und neu `SuburbsAmbience`):** 37 Props verdrahtet (`SuburbsKit.IsLifeProp`, Placer nimmt das Kind aus der FBX): Lager an den Camp-Trupps und drei verlassene Lager (Zelt, Plane, Feuer, Matratze, Laterne), Autoschlangen in einer Spur (Heights West, Allee Ost; `OnRoads`), Graffiti an Wänden, bunte Wäsche, Spielzeug, Wippe, Vogelscheuchen, Billboard, Bushaltestelle, Müllcontainer, Einkaufswagen, umgestürzte Bäume, Lichterketten am Platz. Tauben (heben als Schwarm ab), Ratten, Vogelschwärme starten ab und zu von selbst, Rauchsäulen (Villa, Allee, Scheune), Dampf, fliegendes Papier, roter Blinker auf dem Wasserturm, Windrad am Feld, flackernde Neonschilder (Kneipe, Tankstelle), laufender Van hinter dem Supermarkt, ferne Mündungsblitze am Kartenrand. Nachts: warmes Licht in etwa 45 % der Fenster (`Glow_Windows`, aus im Cutaway), Glühbirnen/Glut/Laternen (`Glow_Night`), alles unlit (kein Emission-Risiko). Drei Tote unter Planen mit Behälter (Bresche West, Lazarett vor der Turnhalle, Reisender an der Hauptstraße).
- Fix nebenbei: `Anim_*` bekommen kein `BatchingStatic` mehr (sonst würde Wäsche/Schaukel im Build einfrieren).
- **Draw Calls** (Editor, 2340 x 1080, ohne Gegner): Start 79, Platz 140 Tag / 145 Nacht (vorher mit 12 Tauben 234, deshalb kleine Tiere ohne Schatten), Allee 139, Markt 143, Schule 153, Heights 163, Kirche 187, Bresche West 208. SetPass 35 bis 50.
- Geprüft im Play Mode (Screenshots): Platz Tag/Nacht, Tor, Spielplatz, Lager Tag/Nacht, Villen nachts, Tote. Minimap neu gebacken. EditMode 539/539.
- **Offen:** Bäume wiegen sich nicht (statisch gebatcht). Graffiti nur grob an Hauswände gesetzt. Nicht am Handy gemessen.

## Stand 20.12., PC: Season Pass hinter dem Geschenk-Button (Mindestweg)

- **Spielbar:** Geschenk-Button öffnet `GiftWindow` (Tabs Daily Bonus | Season Pass | Challenges, ersetzt `DailyWindow`, Tagesbonus unverändert, Elder öffnet Daily-Tab). Punkt am Button zeigt die Zahl wartender Dinge (Tagesbonus, Stufen, Aufgaben). Stil `Resources/UI/Pass.uss`, feste Größen, per Screenshot bei 2340 × 1080 geprüft.
- **Code** `Scripts/Pass/`: `LiveClock` (Hochwassermarke im Spielstand `clockSeenUtc`, Tag ab 04:00 lokal, Woche ab Montag), `PassPack` (JsonUtility + Validator: V1–V9, Macht-Arten, Klemmen; ungültig = Pass unsichtbar, Warnung im Log), `PassMath`, `PassService` (SP, Tageslimit 400, Aufholen ×1,25, Aufgaben-Ziehung deterministisch, Abholen, Premium 180 Kristalle rückwirkend, Skip 15 bis Tier 25 max. 10, Überlauf, 72 h Gnadenfrist, Auto-Gutschrift, Saisonwechsel → `passHistory`), `Progress` (Ereignis-Bus), `SeasonPass` (Laufzeit-Klebstoff, `GameStateRewards`). `IPassPurchase` mit `CrystalPurchase`/`GrantPurchase`, Echtgeld nur Steckplatz (`iap_sku`).
- **Ereignisse verdrahtet:** Raid-Ende (`raid_extract`, `_value`, `_night`, `raid_death`, `kill`, `boss_kill`; nicht im Tutorial), Durchsuchen, Verkauf (`sell_coins` + `handin_tag/cat`), Händler-Rang (`quest_story` + Abgaben), Craft-Abholen, Tagesbonus (`daily_claim`).
- **Saison-Daten:** `tools/economy/pass/pk.se.staubwinter.json` = `Resources/Packs/` (Test prüft Gleichheit). Fenster jetzt **2026-12-14 bis 2027-02-08**, damit sie läuft. 10 Kosmetik (vorhandene Shop-Kosmetik als Platzhalter), keine Titel/Rahmen/Deko/Waffen-Looks, `metal_plate` (nicht im Spiel) ersetzt, Überlauf 80 Coins + 10 Scrap statt Wohlstand. `pass.js` OK.
- Tests `SeasonPassTests` (21), ganze EditMode-Suite grün (536).
- **Offen:** `quest_daily`/`quest_weekly` werden nie gesendet (gibt noch keine Tages-/Wochenaufträge). Raid über die Tagesgrenze zählt zum End-Tag. Kosmetik-Vorschau am Charakter, Teaser-Karte, Texte in `strings.json` (Name aus Pack-ID), Titel/Rahmen/Deko-Belohnungen (P9), Echtgeld (P14). Neue Saison: JSON in `Resources/Packs` legen, sonst kein Code.

## Stand 20.12., PC: Skill-Baum (T9)

- **Baum** (`Profile/SkillTree.cs`, `GameState.Tree`): 3 Zweige (Combat, Survival, Scavenger) × 4 Skills × 5 Stufen, Werte und Tabelle im GDD (Abschnitt Skill-Baum). 1 Punkt je Level, Stufe 5 kostet 2 → voller Baum 72, Level 50 füllt 68 %. Reihe t eines Zweigs braucht 3·t Punkte in diesem Zweig. Alle Effekte klein und gedeckelt (Plateau).
- **Verdrahtet:** Schaden, Feuerrate, Streuung, Nachladen (`PlayerWeapon`), Lärm (`NoiseBus`-Radius), Max-HP (`RaidManager.Start`), Heilung (`PlayerHealer.HealAmountOf`, auch Inventar), Ausweich-Abklingzeit (`DodgeAbility.Cooldown`), Durchsuchen/Aufdecken (`GameState.SearchTimeMultiplier`), Extraktionszeit (`ExtractionZone.HoldSeconds`), +1 Item mit Chance (`LootContainer.Open(random, chance)`), Safe-Zellen (`ApplyBuildingLevels`). Übungs-Skills und Baum werden multipliziert, mit Untergrenze (`SkillTree.*Floor`).
- **Punkte gehen nur noch in den Baum.** Die Übungs-Skills wachsen nur durch Benutzen (Reiter „Practice“, ohne +). Alte Spielstände: früher gekaufte Bonus-Level (`searchingBonus` ...) werden nicht mehr geladen, die Punkte sind wieder frei. `SaveData.treeRanks`, `treeRespecs` (fehlend = 0).
- **Reset:** 100 Münzen je Punkt, ×2 je Reset, max. 15 000; zweimal tippen. Ein kleinerer Safe schiebt Überzähliges ins Lager.
- UI: Reiter „Skill tree“ (Stil `Resources/UI/SkillTree.uss`, feste Kartengröße, + nur unsichtbar statt entfernt). Per Screenshot bei 2340 × 1080 geprüft. HubGuide öffnet bei freien Punkten den Baum.
- Tests `SkillTreeTests` (10), `Session6Tests` angepasst. Simulation: Konstanten (`survivalPerSkillPoint`, `lootPerSkillPoint`) bleiben als obere Schätzung, nicht neu gerechnet.
- Offen: Effekte nicht im echten Raid gespielt (nur EditMode + Screenshot). Kein Hinweis im HUD auf kürzere Extraktion. Nach Level 50 gibt es keine weiteren Punkte (Meister-Punkte aus dem LiveOps-Konzept wären der nächste Schritt).

## Stand 20.12., PC: Verschleiß (T3) und sicherer Container (T5)

- **Verschleiß** (`Profile/GearWear.cs`): Waffe und Rüstung (nicht der Rucksack) verlieren 1 % je Extraktion und 25 % je Tod (nicht im Tutorial-Raid). Gespeichert wird der verbrauchte Anteil `wear` (0 = neu), deshalb sind alte Spielstände automatisch 100 %. Der Wert hängt am einzelnen Stück: `GridInventory.Entry.Wear`, `ItemStack.Wear`, pro Slot in `Equipment`, auch beim Tauschen im Raid, Fallenlassen/Aufheben (`LootPickup.Wear`), Sortieren und in `SavedCell`/`SavedEquip`. Abgenutzte Stücke stapeln nie.
- **Kaputt (0 %)**: verschwindet nicht durch Verschleiß, bleibt im Slot, gibt aber keinen Schutz bzw. die Waffe wird nicht benutzt (der Raid nimmt dann die Ersatzwaffe der Figur). Anziehen aus Lager oder Raid wird verweigert ("It is broken, repair it in the forge").
- **Reparatur**: neuer Reiter "Repair (n)" in Weapon Forge (Waffen) und Armor Forge (Rüstung), `Crafting/GearRepair.cs`. Kosten `ceil(Kaufpreis × verlorener Anteil × 0,2)`, mindestens 1 Münze, sofort. Erfasst getragene Stücke, Rucksack und Lager.
- **Anzeige**: dünner Balken unten im Item und im getragenen Slot (grün/gelb/rot, "BROKEN"), in der einzeiligen Detailzeile "durability 38%". Die Detailbox behält ihre feste Höhe.
- **Sicherer Container** (`Loot/SafeBox.cs`, `GameState.SafeBox`, `RaidManager.Safe`): eine Reihe, 4 Plätze + 1 je Locker-Level (`BuildingLevels.SafeSlots`, über `ApplyBuildingLevels` nach jedem Upgrade und beim Laden). Der Inhalt bleibt bei Tod und Extraktion und auch zwischen den Raids drin. Der Raid arbeitet auf einer Kopie, die erst beim Raid-Ende zurückgeschrieben wird. Nur Beute, keine Ausrüstung. Leiste unter dem Rucksack (Raid-Inventar, Kisten, Lager) mit Knopf "To safe"; der Rucksack zeigt dafür eine Reihe weniger, die Zellgröße bleibt.
- Tests `GearWearTests` (13), `SafeBoxTests` (8), EditMode 489/489 grün. Lager-Fenster im Play Mode bei 2340 x 1080 angesehen (Balken, BROKEN, Safe-Leiste, Detailzeile, Zellgröße unverändert). **Nicht im Play Mode geprüft:** Repair-Reiter in der Schmiede, Safe-Leiste im echten Raid und im Kisten-Fenster, Antippen von "To safe".
- Erledigt (Nachtrag): Ein Preis für alle Verkäufe in `GameState.SalePrice` (Ansehen-Bonus einmal, Verschleiß `price × (1 − 0,5 × wear)`, kaputt = halb); Händlerfenster zeigt den echten Preis plus Hinweis "+x % Renown, worn: -y %".
- Erledigt: Raid-Briefing warnt (nicht blockierend) bei Ausrüstung unter 30 % oder kaputt (`GearWear.Warnings`); Beute im Raid-Safe zählt bei Extraktion für `lootValue`/XP (nur der Zuwachs, `SafeBox.Gained`), bei Tod nicht.
- Nicht im Play Mode geprüft: Hinweiszeilen im Händler- und Raid-Fenster (nur EditMode-Tests).

## Stand 20.12., PC: Cheat-Menü, Arena und Aufnahme-Modus

- **Anleitung: `docs/cheat-menue.md`.** Nur Editor und Development Build. Öffnen mit F1, drei Fingern oder dem kleinen DEV-Knopf oben in der Mitte. Reiter Player (God mode, Infinite ammo/grenades, No reload, One-hit kill, Speed, Münzen/Kristalle/XP/Level, alles freischalten, Loadouts), Items (jedes Item geben/anziehen), Enemies (alle 6 Gegnertypen vor dem Spieler, Trupp, Kill all), World (Uhrzeit, Taschenlampe, Zeitlupe, Extraktion, Teleport), Arena, Record (Clean recording).
- **Arena:** Kampf-Sandbox auf Valeria oder Suburbs mit Loadout-Preset, Gegnerwellen (endlos möglich). Läuft auf einer Kopie des Spielstands ohne `SaveService` (`Cheats/ArenaSession`), der echte Spielstand wird nie geschrieben; die Raid-Szene beendet die Sitzung beim Verlassen. Auch `Dustline > Open Arena`.
- Code: `Scripts/Cheats/` (neu), Einzeiler in `PlayerWeapon` (Munition, Nachladen, Granaten), `PlayerController` (Tempo), `Health` (One-hit kill), `CheatMode` hängt das Menü an. Gegnerliste `Resources/Cheats/CheatContent.asset`. Tests `CheatTests` (10).
- Im Play Mode bei 2340 x 1080 geprüft: Menü im Camp, Arena in Suburbs (Wellen, God mode hält gegen Captain, Kill all, Nacht + Taschenlampe), Clean recording, Verlassen der Arena (Münzen der Arena nicht im Spielstand). Mit echtem Touch (drei Finger) nicht getestet.

## Stand 20.12., PC: Gebäude-Upgrades (T4/B5) und Ansehen (T8)

- **Gebäude bis Level 10** (`BaseBuilding/BuildingLevels.cs` Tabelle, `BuildingUpgrades` Zustand, `BuildingService` Prüfen/Bezahlen/Skip): Storage, Weapon Forge, Armor Forge, Locker. Kosten `500 × 1,75^(L−2)` Münzen plus etwa 10 % als Metall (6 %) und Elektronik (4 %), Bauzeit 5 min bis 24 h in Echtzeit (läuft offline weiter, `HubScreen` ruft jede Sekunde `Complete`), Spieler-Level 2/4/7/10/14/19/25/31/38, 2 Baumeister, Skip 1 Kristall je angefangene 15 min. Wirkung (eigener Vorschlag, Doku hatte keine): Storage +4 Spalten je Level (144 → 360 Zellen), Schmieden je Level 5 % schneller und ab Level 4/7/10 ein Platz mehr in der Warteschlange (3 → 6), Locker `SafeSlots` = 4 + 1 je Level (für T5). Händler wachsen weiter über ihre Ränge. Workbench (W3) kommt in `BuildingLevels.Upgradable` dazu, sobald es sie gibt.
- **Ansehen** (`Profile/Renown.cs`): Münzen spenden, Stufe n kostet `1500 × 1,12^n`, Teilspenden bleiben stehen. Belohnung ohne Kraft: +0,3 % Verkaufspreis je Stufe bis Stufe 50 (+15 %, in `GameState.SellFromStorage`), Rahmen um die Profilkarte (Rope 1, Bronze 10, Silver 20, Gold 35, Legend 50), alle 10 Stufen eine Camp-Deko (banner, campfire, tent, lamp, bench, tree). Die Preisanzeige im Händlerfenster zeigt noch den Grundpreis.
- **Oberfläche:** runder Hammer-Knopf oben rechts neben dem Geschenk (rot, wenn ein Upgrade startbar ist) öffnet `CampWindow` mit den Reitern Buildings und Renown. An einem upgradebaren Gebäude erscheint über dem Interact-Knopf „Upgrade Lv N“ und öffnet dessen Karte zuerst. Stil in `Resources/UI/Camp.uss`. Geschenk-Knopf bleibt frei für den Battle Pass. Per Screenshot bei 2340 × 1080 geprüft (beide Reiter, HUD an der Weapon Forge); Upgrade und Spende selbst nicht im Play Mode ausgelöst (nur EditMode-Tests).
- Spielstand: `SaveData.buildings`, `builders`, `renownLevel`, `renownProgress`, `renownDonated` (fehlend = Level 1 / 0). Tests `BuildingUpgradeTests` (11), `RenownTests` (6), EditMode 481/481 grün.
- Simulation `tools/economy/sim/config.js` (`fix`) auf die gebauten Werte gesetzt (Rohstoffe als Münzwert, Verkaufsbonus-Deckel 50): alle Gebäude Regelmäßig Tag 161 statt 151, Hardcore Tag 70 statt 69, Tage ohne Ziel bleiben 0 für Gelegenheit und Regelmäßig.

## Stand 20.12., PC: Progression T1, T2, T6, T7 (aus `docs/analyse-progression.md`)

- **T1 XP-Kurve:** `PlayerProfile.XpForLevel` = `350 + 160·s + 18·s²` (s = Level − 1). Level 10 = 12,6k, Level 50 = 890k XP gesamt (vorher 8,2 Mio.). Spielstände speichern nur die Gesamt-XP: alte Spieler steigen beim Laden auf, nichts geht verloren.
- **T2 Level-Tore:** `TraderRank.minLevel` (0 = Tabelle `TraderLevelGates` in `Trading/TraderRanks.cs`). Weapon Dealer 5/12/20/30, Armor Dealer 5/13/22, Quartermaster 2/6/12, Scrap Dealer 2/5/10. `TraderStock.SetRanks` schreibt die Werte beim nächsten Builder-Lauf ins Asset; bis dahin greift die Tabelle (kein Builder gelaufen). Händlerfenster zeigt „Requires level X“ als Bedingung mit Schloss, Ausbau-Knopf bleibt bis dahin gesperrt.
- **T6 Tagesbonus:** Fehltag hält die Serie an statt sie neu zu starten; Tag 7 gibt 10 statt 5 Kristalle.
- **T7 Karawane:** Kristall-Deckel 20 pro Woche (Orhan bestätigt). Karawane gibt es im Code noch nicht: nur `crystalWeeklyCap` in `tools/economy/data.js`, Spec, Katalog, Masterplan, LiveOps-Konzept angepasst.
- Simulation `fix` unverändert (stimmt mit der Analyse überein), `validate.js` OK. EditMode-Tests 451/451 grün. Nicht im Play Mode geprüft. Nicht gepusht.

## Stand 20.12., PC: Wirtschaft, Phase W2 (Tauschwaren, Loot, Trophäen)

- **Weitermachen mit `docs/baustelle-wirtschaft.md`.** Entscheidung: die Wirtschaft gilt (Coins, Kristalle, 4 Händler, Katalog-IDs).
- 69 neue Items (59 Tauschwaren inklusive der 3 Boss-Trophäen, 10 Wertsachen inklusive Gold Bar), 20 neue Barter-Deals, Tauschwaren in 10 Container- und Leichen-Tabellen, Trophäe beim ersten Boss-Sieg sicher, danach 25 % (im Spielstand `trophiesDropped`). Menü `Dustline > Build Economy Content`. Datenquelle: `node tools/economy/gen-cs.js` erzeugt `Scripts/Economy/EconomyContent.cs`.
- Icons und Weltmodelle sind geliehen (Platzhalter). EditMode-Tests 447/447 grün. Nicht im Play Mode geprüft. Nicht gepusht.

## Stand 20.12., PC: Minimap im Raid-HUD

- Spec `docs/superpowers/specs/2026-12-20-minimap-design.md`. Kleine Karte oben rechts links neben dem Rucksack (Valeria und Suburbs, nicht im Tutorial-Raid). Zeigt Spieler mit Blickrichtung und die Ausgänge, nie Gegner oder Beute. Ausgänge außerhalb des Ausschnitts kleben am Rand (Richtung). Antippen öffnet die ganze Karte groß mit Namen der Ausgänge, nochmal antippen schließt sie; das Spiel läuft weiter.
- Kein zweites Kamerabild zur Laufzeit: `Dustline > Bake Minimaps` rendert jede Raid-Map einmal von oben nach `Resources/Minimap/<Szene>.png` + `.asset` (`MinimapData`). Gegner, Kisten, Beute, Spieler und Fackeln werden dabei ausgeblendet, die Szenen bleiben unverändert. **Nach Änderungen an einer Map neu backen.** Ausrichtung wie die Spielkamera (45°), nicht nach Norden. Nachts bleibt die Karte hell (UI).
- Code: `Scripts/UI/Minimap/` (`MinimapMath`, `MinimapData`, `MinimapView`), `Editor/MinimapBaker.cs`, 3 Zeilen in `RaidHud`. Tests `MinimapMathTests` (8).
- Geprüft im Play Mode bei 2340 x 1080 (Suburbs klein und groß, Valeria klein): kein Überlappen mit Lampen-Knopf (Abstand knapp 15 px) und Rucksack; Pfeil zeigt richtig. Die große Karte deckt die Munitionsanzeige teilweise ab. Antippen selbst nicht mit echtem Touch getestet (per Skript geöffnet). Auf 21:9-Handys (2520 x 1080) rückt der Lampen-Knopf an die Karte heran, dort prüfen.

## Stand 20.12., PC: Fixes nach Orhans Test (Nachtleuchten, Inventar, Cutaway, Laternen)

- **Nachtleuchten entfernt** (Spec `docs/superpowers/specs/2026-12-20-remove-night-glow.md`): `NightGlow`, `NightGlowKind`/`NightGlowStrength`, die Haken in `DayNightCycle` und `LootPickup` sowie `RangedEnemy.Spawned`/`AnnounceSpawned` sind weg. Taschenlampe, Dunkelheit, Laternen und `NightSight` bleiben. Damit entfällt auch das `_EMISSION`-Build-Risiko aus Teil 2.
- **Inventar springt nicht mehr:** Die Detailbox unter dem Rucksack hat eine feste Höhe (`InventoryWindow.DetailMin` 160), Beschreibung einzeilig mit "...", Knöpfe in einer Zeile. Vorher wuchs die Seite beim Antippen, `ModalHost.Fit` skalierte sie, die Zellen änderten die Größe. Im Play Mode geprüft (2340 x 1080): Zelle 118 vor und nach Auswahl.
- **Cutaway:** Teile im Raum höher als 2,5 m (`CutawayMath.RoomMaxHeight`) gehören jetzt zum Dach: Kirchturm samt Spitze, Balkenband der Kneipe, Gesimsband der Schule. Die blieben vorher als "Inside" fest stehen und verdeckten den Spieler. Dazu blendet `OcclusionFader` Gebäude mit `FadeGroup` auch über 14 m aus (Kirche, Schule, Supermarkt). Suburbs neu gebaut. Neuer Test `Greybox_EveryCutaway_OpensInTheMiddle_AndItsRoomStaysLow`. Im Play Mode gesehen: Kirche, Schule, Supermarkt, Kneipe, Bäckerei, Haus h07.
- **Gegner-Beute:** funktioniert. Gegner lassen nichts fallen, die Leiche wird wie eine Kiste durchsucht. In Suburbs alle 5 Gegnertypen getötet, jede Leiche hatte 3 bis 10 Items. Valeria nutzt dieselben Leichen-Daten (nur in den Assets geprüft).
- **Laternen** in Suburbs: Intensität 12, Reichweite 11 (vorher 3,5 / 8,5), um 23:00 per Screenshot geprüft. Auf dunklem Asphalt bleibt der Lichtfleck schwach. Hinweis: Der Mobile-Renderer ist Forward mit 4 Zusatzlichtern pro Objekt, große Boden-Meshes bekommen am Handy evtl. nicht jede Laterne ab.
- Minimap nach dem Suburbs-Neubau neu gebacken. EditMode-Tests: 443/447, die 4 roten sind `EconomyTests` der laufenden Wirtschafts-Arbeit (nicht von diesem Block).

## Stand 20.12., Mac: Wirtschaft, Phase W1 (Baustelle)

- **Weitermachen mit `docs/baustelle-wirtschaft.md`**: Stand, Entscheidungen, offene Frage (Questline-Katalog gegen Wirtschaft, vor W2 klären) und der genaue Plan für W2. Kein Nahkampf, nur Schießen (Orhan). Entwurfsdaten und Generatoren in `tools/economy/`.

- Spec `docs/superpowers/specs/2026-12-20-economy-design.md` (Entscheidungen in Abschnitt 18 und 19), voller Katalog mit 231 Items `docs/wirtschaft-katalog.md`, Artifact https://claude.ai/artifact/8T2gK6o8G96d3trepNhLmN (privat). Nicht gepusht.
- W1 gebaut: `ItemTag` (Flags) am `ItemDefinition`, `ItemCategory.Barter` und `.Component` am Ende, `Economy/PriceRules` (Basiswerte, Bonus-Obergrenzen, `Baseline`-Preise und -Tags), `Economy/EconomyChecks` (Barter-Band, Aufschlag, Rezepte, Seltenheits-Reihenfolge). Menü `Dustline > Apply Economy Baseline`; `Build Traders`, `Build Weapon Pack` und `Build Combat Content` rufen es am Ende auf, damit sie die Preise nicht zurücksetzen. Neue Preise bei Wertsachen (40 / 110 / 260) und Rüstung (4× Verkaufswert). Die 9 Barter-Deals, die Geld druckten, zahlen jetzt genug (vorerst nur mit vorhandenen Items). `EconomyTests` (13), alle 436 EditMode-Tests grün.
- Die Gemini-Liste für die 180 neuen Icons liegt in `Icon Dump/Anforderungen/ICON-LISTE-WIRTSCHAFT.md`, nach Paketen und Phasen sortiert. Für neue Items muss `tools/import_icons.py` die IDs in `ITEMS` kennen, sonst landen sie in `Resources/Icons`. Das in W2 mit den Items erweitern.
- Nächster Schritt: W2 (Tauschwaren als Assets, Loot-Tabellen mit Tags, Boss-Trophäen), dann W3 (Werkbank als eigenes Gebäude).

## Stand 20.12., Mac: Tag-Nacht-Zyklus, Teil 2 (Licht und Hervorhebung)

- Spec: `docs/superpowers/specs/2026-12-20-day-night-part2-light-design.md`, Plan: `docs/superpowers/plans/2026-12-20-day-night-part2-light.md`. EditMode-Tests 436/436, nicht gepusht.
- **Taschenlampe** (`PlayerFlashlight`): Spotlicht am Spieler (12 m, 50°, Intensität 8, 15° nach unten), ohne Schatten, ohne Batterie. Knopf im Raid-HUD über dem Nachladen-Knopf (gedimmt = aus), am PC Taste F. Geht beim Raid-Start an, wenn es dunkel ist (`NightLights.On`, ab Darkness 0,5).
- **Dunkelheit:** neues Feld `SkyState.Darkness` (Tag 0, Abend 0,2, Dämmerung 0,6, Morgengrauen 0,5, Nacht 1). `DayNightCycle.Darkness`/`LightsOn`/`CurrentDarkness` und das statische Event `DarknessChanged` (etwa einmal pro Spielminute; in OnEnable abonnieren, in OnDisable abmelden). Die Nacht ist deutlich dunkler (Mond 0,22, Ambient halbiert).
- **Nachtleuchten** (`NightGlow`): Gegner (0,3), Container (0,3) und Beute (0,6, in Seltenheitsfarbe) leuchten nachts leicht in ihren eigenen Farben, über eigene Materialkopien mit Emission. Geteilte Materialien bleiben unberührt, tags gibt es keine Kopien. Hängt sich beim Raid-Start an alles in der Szene, an gespawnte Beute (`LootPickup`) und an später erscheinende Gegner (`RangedEnemy.Spawned`); das greift erst, wenn jemand `RangedEnemy.AnnounceSpawned` aufruft, heute ruft das niemand.
- **Gegner-Sicht:** `RangedEnemy.DetectionScale` (Hook von fc) = `NightSight.Scale`: nachts mit Lampe × 1,5, ohne Lampe × 0,7, tags × 1. Gemessen: 13 / 19,5 / 9,1 m bei Grundwert 13.
- **Laternen und Feuertonnen** in Suburbs (fc, `SuburbsLife`) gehen über `LightsOn` nachts an. Die Lichtkegel der Straßenlaternen sind zu schwach (Intensität 1,4), Hinweis an fc ist raus.
- **Abnahme im Play Mode** (echter Ablauf, Valeria und Suburbs): Beute und Container ohne Lampe am Leuchten gut erkennbar. Gegner ohne Lampe grenzwertig (bis etwa 8 m über roten Schal oder Helm). Mit Lampe ist im Kegel alles klar. Um 13:00 leuchtet nichts. Keine Konsolenfehler.
- **Risiko vor Geräte-Build:** `NightGlow` schaltet `_EMISSION` zur Laufzeit ein. URP kann diese Shader-Variante im Build weglassen, dann leuchtet auf dem Handy nichts. Prüfen, Gegenmittel steht im Plan (Material mit Emission unter `Resources/` oder Shader-Variant-Collection).
- Nicht getestet: Verhaltenstest der Gegner-Reaktion mit und ohne Lampe (Gegner über 10 m sind außerhalb des Bildes), Tutorial-Raid, 2340 x 1080, Dorfplatz mit mehr als 4 Lichtern plus Lampe, Feuertonnen-Licht. Die Lampe schaltet sich nur beim Raid-Start automatisch an; wird es während eines Tag-Raids Nacht, muss der Spieler sie selbst einschalten.
- **Offen:** Teil 3 (stärkere Gegner, besserer Loot, XP-Aufschlag bei Nacht) braucht einen eigenen Spec.

## Stand 20.12., Mac: Tag-Nacht-Zyklus, Teil 1 (Zyklus und Optik)

- Spec: `docs/superpowers/specs/2026-12-20-day-night-cycle-design.md`, Plan: `docs/superpowers/plans/2026-12-20-day-night-cycle.md`. Nicht gepusht. EditMode-Tests 351/351.
- Im Raid-Fenster wählt der Spieler "Day" (Start 13:00) oder "Night" (Start 22:00), Zeile "TIME" über "Deploy". Die Uhr läuft im Raid weiter (1 Min real = 30 Min Spiel) und steuert Sonne/Mond und Ambient. Gilt für Valeria und Suburbs, nicht fürs Camp. Tutorial-Raid ist immer Tag (`HubController` setzt die Wahl zurück). Die Wahl gilt nur für die Sitzung, nicht im Spielstand.
- Code: `Scripts/Raid/DayNight/` (`TimeOfDay`, `SkyKeyframes`, `RaidTimeChoice`, `DayNightCycle`). `DayNightCycle` legt sich bei **jedem** Szenenwechsel selbst an (`sceneLoaded`-Haken), aber nur wo ein `RaidManager` ist, und schreibt jede Spielminute Licht und Ambient. Keine Szene wurde geändert.
- Prüfen: im Play Mode am Objekt "Cheat Mode" das Feld "Hour" einstellen und "Set Hour" drücken (oder `DayNightCycle.Instance.SetHour(h)`).
- **Wichtig, Vorläufer-Lücke:** `SceneLook` läuft nur für die erste geladene Szene. Im echten Ablauf Boot → Camp → Raid gibt es in Raids deshalb kein "Scene Look Volume" und kein Post-Processing (Tonemapping, Bloom, Vignette; Kamera `renderPostProcessing = false`). Entscheidung von Orhan: Post bleibt aus (Handy-Performance). Darum sind die Werte `Exposure` und `Temperature` in `SkyKeyframes` im echten Ablauf wirkungslos (sie wirken nur, wenn ein Raid die erste Szene ist, z. B. beim direkten Öffnen im Editor). Die Keyframes sind für den Fall ohne Post-Processing per Augenmaß abgestimmt, nur über Sonnenfarbe, Intensität und Ambient. Wer SceneLook später für jede Szene laufen lässt, muss die Keyframes neu abstimmen. Auch der Tag-Anker (13:00) übernimmt die SceneLook-Sonne und -Ambientwerte, die im echten Ablauf bisher nicht galten.
- Look (Valeria, Suburbs): Tag wie SceneLook, Abend rot-braun mit langen Schatten (der Pfad wirkt dabei stark gesättigt rot, Geschmackssache), Morgen malvenrosa und klar anders als der Abend, Nacht blau und lesbar mit etwas mehr Pfadkontrast.
- **Nacht-Lesbarkeit geprüft (20.12., Valeria und Suburbs, ohne Post, Screenshots 13:00 / 20:30 / 23:00 / 02:00 / 05:00):** Gegner **grenzwertig**: dunkle Körper auf gleich dunklem Boden, nur roter Schal oder Helm fallen auf (am schlechtesten um 20:30 sowie 23:00 bis 02:00); schießende Gegner blitzen gelb und sind immer gut zu sehen. Container **grenzwertig**: Versorgungskiste und Medizinkiste lesbar, Seesack und Waffenkoffer ohne Akzentfarbe nachts fast nicht. Abgelegte Beute **am schwächsten**: winzig, ohne Leuchten oder Seltenheitsfarbe, dunkle Teile (Platine, Stoff, Schrott, Metall) nachts kaum zu sehen. Brennende Fässer in Suburbs beleuchten ihre Umgebung gut. Heißt für Teil 2: bevor die Nacht dunkler wird, brauchen Gegner, Container und Beute eine Hervorhebung (Randlicht, Umriss oder Seltenheits-Leuchten), sonst wird es unspielbar. Ein getöteter Gegner ließ im Test keine Beute fallen (Beute wurde per Skript erzeugt, das nochmal prüfen). Screenshots lagen im Scratchpad der Session, nicht im Repo.
- Nicht getestet: Tutorial-Raid im Spiel (braucht frischen Spielstand), 2340 x 1080 (getestet bei 1280 x 720), Cutaway-Räume und Wege in Suburbs bei tiefer Sonne.
- Der Tag-Anker-Test pinnt die Keyframe-Werte an die `SceneLook`-Zahlen als Literale. Ändert jemand `SceneLook.cs`, muss `SkyKeyframes.Day` von Hand nachgezogen werden.
- **Offen:** Teil 2 (Taschenlampe, Laternen und Feuertonnen nachts, dunklere Nacht) und Teil 3 (stärkere Gegner, besserer Loot, XP-Aufschlag bei Nacht) brauchen je einen eigenen Spec. Keine Uhr im HUD.

## Stand 20.12., Mac: Tungelheim Suburbs, Inhalt und Gegnerleben (Meilenstein 4)

- Spec `docs/superpowers/specs/2026-12-20-suburbs-content-design.md`, Plan `docs/superpowers/plans/2026-12-20-suburbs-content.md`. EditMode-Tests 418/418 (inklusive der Tag-Nacht-Tests). Nicht gepusht.
- Beute nach Zone: Kisten bekommen Bonus-Items aus `Loot_Tier1` bis `Loot_Tier3` (`SuburbsLayout.LootTier`: Ortseingang 0, Altdorf und Park 1, Supermarkt und Schule 2, Sunset Heights 3). Neuer Menüpunkt `Dustline > Build Suburbs Content` baut Stufen-Tabellen und Captain. **Achtung:** `Dustline > Build Combat Content` setzt Preise, Rezepte und Händler-Bestand auf seine alten Startwerte zurück, nur gezielt benutzen.
- Block Captain (`Enemy_Captain`): 650 Lebenspunkte, Sturmgewehr mit 3er-Salven, Granaten, Mütze und Brille, Leiche mit 1 bis 2 Items ab Epic. Zwei Raider bewachen ihn.
- Gegnerleben (Schicht 1 der Lebendig-Spec): `EnemyMind` (Routine, Alarm, Kampf, Suche 8 s, Rückkehr), `SquadBrain` pro Trupp, `NoiseBus` (Spielerschuss 22 m, Gegnerschuss 14 m, Explosion 28 m). Routinen: Lager am Feuer (Ortseingang, Allee West), Wache (Kirche, Supermarkt, Boss), Patrouille (Linden Allee, Park, Schulhof). Gegner halten Abstand zueinander; wer blockiert ist, gilt als angekommen. Valeria ohne Trupps unverändert.
- Im Play Mode gesehen: Patrouille läuft die Runde mit Pausen, ein Schuss holt den Supermarkt-Trupp, der sucht und kehrt zurück; Kampf, dann Spieler weg: Nachsetzen, Suche, Rückkehr.
- Balance: Raider-MP 4 statt 5 Schaden pro Kugel (drei Raider brauchen rechnerisch 5,5 s für 100 Lebenspunkte). Gilt auch in Valeria.
- Haken für Tag-Nacht Teil 2: `RangedEnemy.DetectionScale`, `RangedEnemy.Spawned`. Laternen und Feuertonnen in den Suburbs leuchten nur nachts (`NightLights.On`).
- Offen: echtes Durchspielen mit Touch, Spielgefühl der Gegner (Abstände, Tempo), ob die Captain-Beute zu großzügig ist.

## Stand 20.12., Mac: Tungelheim Suburbs, Innenräume und Cutaway (Meilenstein 3)

- Spec `docs/superpowers/specs/2026-12-20-suburbs-interiors-design.md`, Plan `docs/superpowers/plans/2026-12-20-suburbs-interiors.md`. Branch `suburbs-greybox`, **nicht gepusht**. EditMode-Tests 359/359.
- Cutaway: Steht der Spieler in einem Gebäude, verschwindet das Dach, die zwei zur Kamera zeigenden Wände werden halb durchsichtig, die hinteren bleiben (`BuildingCutaway`, `CutawayMath`, neu `OcclusionFader.Hold/Release`). Bei der Tankstelle gilt nur der Shop als Raum.
- Fader-Fix: `FadeGroup` markiert ein Set-Piece. Vorher wurden in den Suburbs alle Häuser bzw. alle Bäume gemeinsam durchsichtig, weil sie unter demselben Elternobjekt hängen.
- Möbel an den Wänden aller Häuser (Bett, Schrank, Küche, Tisch, Sofa, Regal, Fernseher), Supermarkt mit Regalreihen und Kassen, Kirche mit Bänken und Altar, Schule mit Tischen und Tafel, Turnhalle mit Matten und Kasten, Kneipe, Bäckerei, Tankstellen-Shop, Villen mit Kamin, Boss-Villa mit Tresor und Barrikaden, Scheune mit Heuballen. Große Möbel haben Kollision (Deckung). Wasserturm bei (-74, 48).
- Im Play Mode gesehen: Haus h07 innen, Supermarkt. Draw Calls in Gebäuden 175 bis 207 (leicht über dem Ziel 160).
- Nächster Meilenstein: 4 Inhalt (Loot-Stufen pro Zone, Trupps mit Wache und Patrouille, Block Captain, Balance).

## Stand 20.12., Mac: Tungelheim Suburbs, Dorf und Baukasten (Meilenstein 2)

- Map auf 160 x 160 m vergrößert und als Dorf angelegt: gekrümmte Straßen, Dorfplatz mit Kirche, Brunnen, Kneipe und Bäckerei, 14 Häuser auf Grundstücken (zur Straße gedreht), Park mit Teich, Supermarkt mit Parkplatz, Schule mit Turnhalle, Villen hinter dem Tor, Feld mit Scheune, Schrebergärten, Bahndamm, Waldrand. Spezifikation `docs/superpowers/specs/2026-12-20-suburbs-village-design.md`, Plan `docs/superpowers/plans/2026-12-20-suburbs-village.md`. Branch `suburbs-greybox`, **nicht gepusht**.
- Daten: `SuburbsLayout` (Grundstücke, Landmarks, Straßen, Flächen), `SuburbsKit` (Modellnamen und Maße), `SuburbsDressing` (Seed 1312: rund 790 Zäune, Hecken, Bäume, Autos, Laternen, Bänke, Spielplatz, Schuppen, Feuertonnen, Straßensperren; nie auf Straßen, vor Türen oder an Containern, Ausgängen und Trupps).
- Blender: `tools/blender/make_suburbs_kit.py` (3 Haustypen x 4 Farbsets, 12 Landmarks) und `make_suburbs_props.py` (25 Props, Katze, Hund, Krähe), je Teil eine FBX in `Art/Models/Suburbs/`. In Blender per `exec(open(pfad).read())`, danach `asset refresh` und `Dustline > Build Suburbs (Greybox)`. Fehlt ein Modell, setzt der Builder eine Greybox-Box ein.
- Builder in Teilen: `SuburbsGeometry` (Boden, Straßen, Blocker, Wald), `SuburbsKitPlacer` (FBX, `COL_` → Collider), `SuburbsChunkMerger` (niedriger Kleinkram pro 16-m-Chunk und Material verschmolzen; hohe Teile wie Bäume bleiben einzeln, damit der `OcclusionFader` sie einzeln ausblendet; der Fader überspringt `Chunk `-Objekte).
- Leben (`SuburbsLife`): Rauch aus jedem dritten Schornstein, flackernde Laternen, Feuertonnen, wehende Wäsche, Laub und Staub, Krähen fliegen bei weniger als 6 m auf, Katzen und Hunde streunen. Nur was im Bild ist, wird bewegt. Im Play Mode gesehen: Hund, Laub, Rauch, 18 Krähen (fliegen auf), 7 Katzen, 4 Hunde.
- Laufzeiten vom Start (NavMesh, 4 m/s): Bus Hall 113 m ≈ 28 s, Drain Outlet 185 m ≈ 46 s, Rail Crossing 227 m ≈ 57 s. Ein Test hält sie in ihren Fenstern.
- EditMode-Tests 343/343 grün (inklusive der Tag-Nacht-Tests aus der anderen Session).
- **Performance-Durchgang (20.12., vor Meilenstein 3):** Im Editor gemessen an Start, Platz, Allee, Markt, Schule, mit Gegnern und Schatten: vorher 340 bis 918 Draw Calls, jetzt 84 bis 152 (SetPass 32 bis 53, Schattenwerfer 12 bis 37). Maßnahmen:
  - Häuser und Landmarks: je Dach, vier Wandseiten, Innen ein Renderer (`SuburbsMeshMerge`). Hohe Einzelteile (Bäume, Laternen) ein Renderer pro Teil, niedriger Kleinkram ein Mesh pro 16-m-Chunk. Alle Kit-Farben in einer Palette (`SuburbsPalette`, 32x32-Textur, ein Material). Kleinkram unter 1,4 m wirft keinen Schatten.
  - Schatten global: 24 m, 1 Kaskade (vorher 34 m, 2), in Camp und Valeria per Screenshot geprüft.
  - Figuren: alle Teile zur Laufzeit zu einem SkinnedMesh mit eigener Mini-Farbtextur gebacken (`CharacterBake`, aufgerufen von `CharacterVisual.Apply`/`SetExtras`), Waffen ebenso. Animation, Blinzeln, Kosmetik und Treffer-Blitz (setzt dafür eine weiße Textur) laufen weiter. Im Editor außerhalb von Play bleiben die Einzelteile (Vorschauen, Porträts). `Character.fbx` und die Item-Modelle sind dafür lesbar importiert.
  - Das Camp hat noch etwa 500 Draw Calls (Camp-Kleinkram, UI), nicht Teil dieser Runde. Am Gerät nicht gemessen.
- Nicht geprüft: Valeria nach diesen Änderungen (nur `OcclusionFader` und `CampLife` wurden angefasst, `CampLife` mit gleichen Werten), echte Touch-Eingabe, Gegner in den neuen Häusern.
- Nächste Meilensteine: 3 Innenräume mit Cutaway (Wände heißen `Wall_Front/Back/Left/Right`, Dächer `Deco_Roof*`), 4 Inhalt und Block Captain, 5 Performance.

## Stand 20.12., Mac: Tungelheim Suburbs, Greybox (Meilenstein 1)

- Neue Map `Raid_Suburbs.unity`, 110 x 110 m, in der Raid-Auswahl spielbar. Spezifikation: `docs/superpowers/specs/2026-12-19-suburbs-map-design.md`, Plan: `docs/superpowers/plans/2026-12-19-suburbs-greybox.md`. Branch `suburbs-greybox`, **nicht gepusht**. EditMode-Tests 298/298.
- Alle festen Daten in `Scripts/Raid/Maps/SuburbsLayout.cs` (Gebäude, Blocker, 3 Ausgänge, 8 Trupps, 25 Container). `Dustline > Build Suburbs (Greybox)` baut die Szene neu (kopiert `Raid.unity`, leert Valeria, Boxen und hohle Häuser, Start, Ausgänge, Container, Gegner, NavMesh). Sicher wiederholbar. Bricht mit Fehlermeldung ab, wenn eine offene Szene ungespeichert ist (kein Dialog, der die CLI blockiert). Szene nie auf der Platte ändern, solange sie offen ist.
- Gegner laufen jetzt um Wände (`EnemyNavigator`, NavMesh) und schießen nur mit freier Linie. Ohne NavMesh (Valeria) unverändert. Im Play Mode geprüft: Trupp im Haus läuft durch die Tür ums Haus und schießt erst mit freier Sicht.
- NavMesh wird nur aus Objekten unter `Suburbs Level` gebacken. Feste Objekte brauchen einen `NavMeshModifier` (Area „Not Walkable"), sonst entstehen begehbare Inseln auf Dächern.
- Stolpersteine: `NavMeshPath` darf nicht im Feld-Initializer eines MonoBehaviour entstehen (deshalb legt `EnemyNavigator` ihn erst beim ersten Pfad an). Die Follow-Kamera übernimmt ihren Abstand aus der Szene, deshalb verschiebt der Builder sie mit dem Spieler. Scavenger-Prefab hat kein Aussehen, der Builder kopiert es von einem Valeria-Scavenger.
- Laufwege vom Start (NavMesh-Pfadlänge bei 4 m/s, nicht von Hand gelaufen): Bus Hall 26 m ≈ 7 s, Drain 109 m ≈ 27 s, Rail Crossing 147 m ≈ 37 s. **Offen für Orhan:** Bus Hall liegt laut Spezifikation „nah am Start“, mit 7 s ist sie aber fast ein Sofort-Ausgang. Der Plan nannte 25 bis 60 s.
- Der Boss ist vorerst der Scrap Warlord als Platzhalter (`SuburbsLayout.BossPrefab`). Block Captain kommt in Meilenstein 4.
- Nächste Meilensteine (je eigener Plan): 2 Baukasten in Blender, 3 Innenräume mit Cutaway und Landmarks, 4 Inhalt (Loot, Trupps, Block Captain, Balance), 5 Performance-Durchgang.

## Stand 19.12., nachts (PC)

Alles geladen, committet und gepusht. Kompiliert fehlerfrei, EditMode-Tests 228/228.

Erledigt: Spielstand-Haken am Player, Fenster ohne Runterscrollen (nur seitlich), Lager mit „dabei“-Anzeige, Verkaufs-Münzen, Schmiede mit Zeit/Sortieren/Abbrechen, Händler-Stufen mit Quests, neue Waffen, kleine eigene Gebäude, dezente Mara-Sätze, Raid-Hinweis weg, Ladebildschirm (immer 3 s, gemaltes Bild), Wald um die Karte, Kamera näher, Raider nur im Bild aktiv, größere Schrift (Bebas Neue), neue Knöpfe, Seltenheits-Rahmen, App-Icon.

## Als Nächstes, in dieser Reihenfolge

### 1. Kurz nachprüfen (nach dem Grafik-Umbau noch nicht angesehen)
- [ ] Raid-HUD, Rucksack im Raid, Tutorial-Fenster: neue Knöpfe und Schrift, nichts überlappt
- [ ] Shop, Look, Charakter, Skills, Tagesbonus, Einstellungen, Raid-Briefing
- [ ] Schmiede und Händler nach der letzten Änderung (Beschreibung nicht mehr abgeschnitten)
- [ ] Tutorial im Camp: Pfeile und Ringe im Bau-Modus überlappen nichts (alter Auftrag, nur zum Teil geprüft)

### 2. C3: Ausrüstung im Raid bearbeiten (gebaut, 19.12. Mac, EditMode-Tests 250/250)
Gebaut nach dem alten Plan: `RaidManager.Gear` (Kopie von `GameState.Equipment`), `RaidManager.Worn` (Raid-Gear oder gespeichertes), `EquipGear`/`TakeOffGear`. Reine Logik in `Raid/RaidGear.cs` (erst auf Klonen probieren, nichts geht verloren, bei „kein Platz“ ändert sich nichts). Extraktion schreibt das Gear in den Spielstand (Rucksack vorher leeren, Größe folgt dem Gear), Tod lässt das mitgebrachte Gear und die alte Rucksackgröße. `PlayerWeapon.ChangeWeapon` gibt die Patronen zurück und lädt im nächsten Frame nach, Rüstung setzt `Health.DamageTakenMultiplier`. `PlayerAvatar` und `RaidHud` lesen das Raid-Gear. `InventoryWindow` hat links die Spalte „Wearing“ (Waffe, Kopf, Körper, Füße, Rucksack) mit Knöpfen „Equip“ und „Take off“ (nur Rüstung, Waffe und Rucksack werden getauscht).

Im Play Mode gesehen: Spalte „Wearing“, Helm und Weste per Skript angelegt, Rüstung 20 %, Rucksack danach leer. **Noch nicht von Hand getestet:** Antippen von „Equip“ und „Take off“ (die Pointer-Simulation traf das Raster nicht), Waffenwechsel mit Schießen danach, Rucksackwechsel im echten Raid, Container-Fenster mit Gear-Spalte, Aussehen der Figur nach dem Wechsel.

Offene Kleinigkeit: abgelegtes mitgebrachtes Gear zählt bei der Extraktion als Beute (`lootValue`, XP).

### 3. C2: Gebäude upgraden
Viel Gold, dazu Voraussetzungen (Anzahl überlebter Raids, erledigte Quests; `Quest`/`QuestKind` aus `TraderRanks.cs` wiederverwenden). Sinnvolle Wirkung: mehr Lagerplatz, schnelleres Craften, höhere Stufen. Speichern in `SaveData`.

## Stand 19.12., Mac: Playtest-Anpassungen (Reihenfolge von Orhans Liste)

Erledigt und gepusht: Loot-/Rucksack-Fenster ohne großes Seitenpanel (schmale Leiste unten, größere Zellen), statischer Ladebildschirm mit neuem Balken, XP etwa auf ein Drittel (Level 2 = 600, Level 3 = 1300 XP, ein Raid gibt 30 bis 60), Tutorial-Zeiger ignoriert Ziele, die nicht wirklich sichtbar sind, Shop mit Kategorie-Kacheln (Shop / Kategorie / Dinge), größere Icons in der Schmiede-Warteschlange und bei den Ausrüstungs-Slots.

Händler (`Trading/Dealers.cs`, Shop > Trading): Quartermaster (Trader Post, kauft Verbrauchsgüter und Munition, verkauft wie bisher) plus drei neue baubare Händler, die nur kaufen: Weapon Dealer (Waffen), Armor Dealer (Rüstung, Rucksäcke), Scrap Dealer (Material, Wertsachen). Verkaufen im Lager ist weg. `Dustline > Build Dealers` legt die Gebäude an (schon gelaufen).
- Modelle, Shop-Icons und Portraits der drei Händler sind gebaut: `tools/blender/make_dealers.py` (in Blender per `exec`, schreibt `Art/Models/Hub/dealer_*.fbx` und `Resources/Icons/bld_*_dealer.png`), danach `Dustline > Build Dealers` und `Dustline > Render NPC Portraits` in Unity. Die NPCs stehen in `HubLayout.Staff`.
- Zweite Runde 19.12.: Inventar-Fenster nutzt die freie Fläche (Wearing-Reihe und Detailfeld unter dem Rucksack, Zellen größer), Heilen-Knopf im Raid links neben dem Stick (lag auf der Munitionsanzeige), Ausrüstungsleiste im Camp über dem Stick (lag unter dem Menü), volles Lager: das Ergebnis nennt jetzt, was im Rucksack bleibt und was zurückbleibt, das Raid-Briefing warnt ab 10 freien Plätzen.
- Getestet wurde mit einem frischen Spielstand (Start mit Scrap Pistol) und per Capture bei 2340x1080 und 1600x1200.
- Preise: Weapon und Armor Dealer 120, Scrap Dealer 80 Münzen. Zahlen sind geschätzt.
- Offen von Orhans Liste: der Satz „ebenfalls kann man soweit ich getestet habe im raid.“ war abgeschnitten.

## Stand 19.12., Mac: Storage als Raster, Cheat-Modus

- **Storage ist jetzt ein `GridInventory`** (24 x 6 Zellen, wächst seitlich wie der Stash, `FillColumns`). Items haben ihren Platz und liegen so im Spielstand (`SaveData.stash`; ältere Saves mit `storage`-Stapeln werden weiter gelesen und finden selbst Platz). `StorageWindow` ist jetzt ein `InventoryWindow` auf dem echten Raster: Rucksack und „Wearing“-Reihe links, Storage rechts mit „Sort“, Belegung `x / 144`. Anlegen und Ablegen von Rüstung geht dort über `RaidGear` wie im Raid. Das alte Fenster mit Liste und Filtern ist weg, `Inventory` (Stapel-Slots) gibt es nur noch in den Tests.
- Raid-Fenster: der Verschieben-Knopf heißt „Drop“ / „Pick up“ (Boden) und „Put in“ / „Take“ (Kisten). Worn Rüstung: „Take off“, dann „Drop“. Waffe und Rucksack werden nur getauscht, nicht abgelegt.
- **Cheat-Modus (provisorisch):** In Editor und Development-Builds gibt es ein Objekt „Cheat Mode“ in der Hierarchie (`Core/CheatMode.cs`). Im Play Mode auswählen, im Inspector „Give Gems“ und „Give Coins“ (Menge einstellbar). Nicht in Release-Builds.

## Stand 19.12., Mac: Tutorial-Skip, größeres Loot-Fenster

- **Tutorial überspringen, Spielstand bleibt:** `Dustline > Skip Tutorial` (Haken) oder der zweite Haken am `FreshStartSwitch` auf dem Player (`EditorPrefs` `Dustline.SkipTutorial`, pro Rechner). Beim Laden zählen Tutorial, Ankunftsgeschichte und Camp-Führung als erledigt (`FreshStartSwitch.SkipTutorialIfAsked`, gerufen aus `GameSession`). „Komplett neu starten“ (`Dustline.FreshStart`) löscht weiter den Spielstand: für Fortschritt aus lassen. Am Mac sind beide gesetzt: Fresh aus, Skip an.
- **Loot-Fenster:** Boden und Kisten zeigen nur die Zeilen, die sie brauchen (Inhalt + 1, mindestens 3, höchstens 6) und wachsen um eine Zeile, wenn etwas nicht passt (`OtherGrows`). Das Detailfeld sitzt in der kürzeren Spalte. Die Zellen sind dadurch etwa 15 % größer, Breite und Höhe sind fast ausgereizt.

## Stand 19.12., Mac: Inventar-Layout, Händler im Tarkov-Stil

- **Inventar-Fenster (`InventoryWindow`):** drei Spalten. Links die getragene Ausrüstung von oben nach unten (Waffe, Kopf, Körper, Füße, Rucksack), in der Mitte der Rucksack, rechts Boden, Kiste oder Storage. Der Rucksack zeigt immer 5 Spalten und scrollt in beide Richtungen (`DragScroll`), wenn er größer ist. Die Zellengröße hängt **nicht** von der Rucksackgröße ab (getestet mit dem 6x7-Hauler-Pack). Das Detailfeld sitzt unter dem Rucksack.
- **Händler (`TradeView`, `TraderWindow`, `DealerWindow`):** Angebote als Kachelraster mit Preis, rechts Seitenfeld mit Mengenwahl (−, +, Max), Kaufen. Das Gekaufte landet direkt im Storage. Sell-Seite mit Raster und Menge. **Barter** ist vorbereitet: `TradeOffer` (Münzen und/oder Tauschware), `BarterDeal` im `TraderStock` (Feld `barters`), `TradeService.BuyOffer` und `MaxDeals` (mit Tests, `TradeOfferTests`). Es gibt noch keine Barter-Daten in den Assets. Die drei Spezialhändler kaufen nur, haben noch keine Waren (gleiche Oberfläche, wenn Waren dazukommen).
- Listen für Grafiken: `Icon Dump/Anforderungen/ICON-LISTE.md` und Nachtrag in `UI-ANFORDERUNGEN.md` (nicht im Git).

## Stand 19.12., Mac (spät): Händler-Questlines, Crates, Raid-Auswahl

- **Vier Händler mit Questlines** (`Editor/TraderContentBuilder.cs`, Menü `Dustline > Build Traders`, schon gelaufen, sicher wiederholbar): Quartermaster (4 Stufen: Vorräte, Munition, Medizin, Granaten; Barter ab Stufe 4), Weapon Dealer (5 Stufen von der Sawed-Off bis Rail Gun, Barter für Grinder LMG und Tesla Scatter), Armor Dealer (4 Stufen, sechs neue Rüstungsteile, Rucksäcke), Scrap Dealer (4 Stufen, Material, viele Barter-Deals). Jede Stufe hat Titel, Geschichte (`TraderRank.title/story`) und Aufgaben. Neue Aufgabenarten: `SearchBodies`, `ThrowGrenades`, `LootValue`. Alle Händler benutzen dasselbe Fenster (`TraderWindow`), `DealerWindow` ist weg. Tests: `TraderContentTests`.
- **Handeln ohne Laufen:** Im Shop unter Trading steht bei jedem gebauten Händler ein „Trade“-Knopf (`ShopWindow` → `HubScreen.OpenTrader`). Am Stand geht es wie vorher.
- **Mehr Crates:** insgesamt 8 (neu: Medic, Armory, Plate, Outfit, Treasure Chest) mit eigenen Drop-Tabellen (`Crates.cs`, Test `CrateContentTests`) und Icons aus Blender (`make_crates.py`, Argument `ONLY`).
- **Raid-Auswahl:** `RaidWindow` ist ein Vollbild „Select Raid“ (`RaidMaps.cs`): drei Karten, nur Valeria Village ist spielbar, die anderen zeigen „Coming soon“. Hintergrund `Resources/UI/bg_raid_select` und Kartenbilder `UI/map_<id>`, solange sie fehlen, steht das Ladebild abgedunkelt da.
- **Keine Soundeffekte:** neu kommt keiner dazu (Wunsch von Orhan). Die synthetisierten Kampfgeräusche aus früheren Sessions sind noch drin; nachfragen, ob sie raus sollen.

## Stand 19.12., Mac (spät): Look und Profilkarte

- **Haare und Hüte:** `CharacterVisual.HairHiddenBy`: Irokese und Dutt werden unter jedem Hut ausgeblendet (außer Brille), unter Helm und Mütze auch Short und Buzz. Long bleibt (hängt hinten heraus). Sechs Kombinationen im Look-Fenster angesehen.
- **Rucksack im Look:** der Reiter ist weg, der Charakter trägt nur den Rucksack aus dem Gear (auch in der Vorschau). Kosmetische Rucksäcke gibt es nicht mehr, alte Looks werden bereinigt, die Crates geben dafür andere Kosmetik.
- **Profilkarte oben links:** nur Name und Level in einer kleinen Pille, der Erfahrungsbalken steht nur im Character-Fenster.

## Stand 19.12., Mac (nachts): neue Grafiken eingebaut

- Alle Bilder aus dem Icon Dump von heute sind zugeschnitten (512 x 512) und eingebaut (die Zuordnung steht oben in `Icon Dump/Anforderungen/ICON-LISTE.md`): Rüstungs-Icons, Aktions-Icons (`act_*`, `ui_lock`), Shop-Kategorie-Bilder (`cat_*`), Händlerstände, Händler-Porträts (auch im Kopf des Händlerfensters), Quest-Symbole, dazu Munition und Visiere.
- **Munitionsarten sind jetzt im Spiel:** `ItemDefinition.AmmoDamage` (Standard 1, AP 1,3, HP 1,6), neun Items (plain, AP, HP für Pistole, Gewehr, Energie). Die Waffe nimmt die stärkste Munition im Rucksack zuerst (`GridInventory.TakeAmmo`), der Schaden skaliert über `Projectile.Spawn(..., damageScale)`. Der Weapon Dealer verkauft AP ab Stufe 3 und HP ab Stufe 4, Armory-Crates geben sie auch. Die Notmunition zu Raidbeginn ist immer die einfachste Sorte. Tests: `AmmoTierTests`.
- **Visiere:** Icons liegen bereit (`scope_*`), das System fehlt noch.
- Händlerfenster: Porträt, Quest-Symbole, Schloss auf gesperrten Angeboten, Tausch-Zeichen auf Barter-Angeboten.

## Später (angekündigt, jetzt noch nicht bauen)

- Bauarbeiterhäuser: 2 kann man bauen, weitere kosten Kristalle.
- Munitionsarten wie in Escape from Tarkov (grau = Standard, ungewöhnlich, selten: mehr Schaden).
- Visiere, mit denen man weiter sieht.

## Grafiken

- Neue Bilder legt Orhan in `Icon Dump/ErstellteIcons/` (nicht im Git). Namen nach `Icon Dump/Anforderungen/UI-ANFORDERUNGEN.md`. Eingebaut liegen sie verkleinert in `Assets/_Project/Resources/UI/`.
- Noch ungenutzt: `logo.png` (das Ladebild hat das Logo schon) und `bg_menu.jpeg`.

## Wichtig beim Testen

- Der Haken „komplett neu starten“ steht in den `EditorPrefs` (`Dustline.FreshStart`, am PC an): er löscht den Spielstand bei jedem Play. Vor eigenen Play-Tests den Stand sichern (`%USERPROFILE%\AppData\LocalLow\Otigo\Dustline\save.json` und `save.bak`), Haken aus, danach zurückspielen und wieder an.
- In `Boot.unity` ist die Komponente `FreshStartSwitch` derzeit deaktiviert (Stand aus Orhans Editor).
- Play per Werkzeug nur mit „run in background“, sonst sind die Screenshots veraltet.
- Weitere Stolpersteine: siehe `session-notes.md`.
