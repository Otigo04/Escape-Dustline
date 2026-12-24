# Plan 8: Betrieb, Sicherheit, Recht

Läuft neben allen Phasen mit. **Der Rechtsteil ist eine Merkliste, keine Rechtsberatung.**

## Server

- Ein V-Server in der EU, Start etwa 4 Kerne und 8 GB RAM (Schätzung, mit Lasttest prüfen). Staging getrennt von production.
- Offen nur 443. SSH nur mit Schlüssel. Datenbank, Nakama-Konsole und Portal nicht aus dem Internet erreichbar.
- Alles als Docker Compose im Repo, feste Versionen, kein `latest`. Ein neuer Server muss sich allein aus Repo, Geheimnissen und Sicherung aufbauen lassen.
- Geheimnisse in einem Passwortmanager und auf dem Server, nie in Git. Bei Verdacht sofort wechseln.

## Sicherung

- Laufende Sicherung der Datenbank plus täglich voll, verschlüsselt, bei **einem anderen Anbieter**. 30 Tage aufheben.
- Ziel: höchstens 5 Minuten Datenverlust, in 2 Stunden wieder online.
- **Wiederherstellung monatlich proben.** Eine nie getestete Sicherung ist keine.
- Nach dem Zurückspielen fehlen Käufe der letzten Minuten: bei Apple und Google abgleichen und nachbuchen.

## Überwachung

Alarm aufs Handy bei: Server nicht erreichbar, viele Fehler, Kaufprüfung schlägt fehl, Platte über 80 %, Sicherung fehlt, ungewöhnlich viele Kristalle vergeben. Prüfung von außen, nicht vom selben Server.

## Veröffentlichen

1. Server zuerst, und zwar so, dass alte und neue App funktionieren.
2. Auf staging mit echtem Handy testen.
3. Datenbankänderungen nur ergänzend, Sicherung davor.
4. App gestaffelt freigeben, neue Funktionen hinter Schalter.
5. `minVersion` erst erhöhen, wenn das Update überall verfügbar ist.

Wartung ankündigen: Text im Spiel, laufende Solo-Raids dürfen zu Ende gespielt werden.

## Missbrauch

- Tempolimits je Konto und IP auf Anmeldung, Käufe, Namen, Chat, Einladungen.
- Massenhaft Gast-Konten: Geschenke an alle nur ab Level oder Kontoalter.
- Protokolle ohne Belege, Tokens und Chat-Inhalte.
- Sperren stufenweise mit Grund und Widerspruch. Gekauftes nicht ohne klaren Verstoß wegnehmen.

## Kosten

| Posten | Art |
|---|---|
| V-Server ×2, Sicherungsspeicher, Domain | monatlich fest, Preise beim Start prüfen |
| Unity Relay | bis 50 gleichzeitige Spieler im Monatsschnitt frei, dann 0,16 $ je Spieler plus Daten |
| Apple, Google | Anteil am Umsatz, Entwicklerkonten |
| Rechtstexte, Beratung | einmalig und bei Änderungen |
| **Zeit für Support und Moderation** | täglich, wird am leichtesten unterschätzt |

## Checkliste: vor den ersten fremden Testern

- [ ] Datenschutzerklärung (auch, dass Admins Spielerdaten einsehen), Impressum, Nutzungsbedingungen
- [ ] Vertrag zur Auftragsverarbeitung mit dem Hoster
- [ ] Angaben zum Datenschutz in App Store und Play Console passen zu dem, was wirklich gespeichert wird
- [ ] Konto löschen im Spiel und im Web, Auskunft per Export
- [ ] Löschfristen: Chat, Meldungen, IP-Adressen, inaktive Gast-Konten. Kaufdaten nach steuerlichen Fristen
- [ ] Sicherung geprobt, Alarm getestet

## Checkliste: vor Echtgeld

- [ ] Plan 2 vollständig abgenommen, Portal zeigt Käufe und Verlauf
- [ ] `DeviceOnlyValidator`, Test-Store und Cheat-Menü nachweislich nicht in der Store-Version
- [ ] Verträge, Steuer- und Bankdaten in beiden Stores, Gewerbe und Umsatzsteuer mit Steuerberatung geklärt
- [ ] Kisten: Chancen vor dem Kauf sichtbar, Altersfreigabe mit „zufällige Gegenstände“ angegeben
- [ ] **Belgien und Niederlande:** Kisten rechtlich klären, sonst dort abschalten. Schalter je Land einbauen
- [ ] Widerruf, Preisangaben und Jugendschutz rechtlich geprüft (Käufe durch Minderjährige)
- [ ] Support-Adresse sichtbar, Ablauf für „Kauf nicht angekommen“ geübt
- [ ] Unabhängige Sicherheitsprüfung von Kauf, Geldbörse und Admin-RPCs

## Checkliste: vor dem Chat

- [ ] Moderation aus Plan 6 vollständig, Regeln im Spiel, Kontaktadresse veröffentlicht
- [ ] Wer prüft Meldungen, wie schnell, wer vertritt
- [ ] Ablauf für ernste Fälle (Drohung, Suizid, Gefährdung von Kindern): Beweise sichern, zuständige Stellen
- [ ] Pflichten aus dem EU-Gesetz über digitale Dienste und Altersfreigabe wegen Chat geprüft

## Offizielle Regeln

- [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/): 1.2 Nutzerinhalte, 3.1.1 Käufe und Kisten, 4.8 Anmeldung, 5.1.1 Daten und Kontolöschung
- [Google: Nutzerinhalte](https://support.google.com/googleplay/android-developer/answer/9876937)
- [Google: Kontolöschung](https://support.google.com/googleplay/android-developer/answer/13327111)
- [Google: Zahlungen](https://support.google.com/googleplay/android-developer/answer/10281818)
