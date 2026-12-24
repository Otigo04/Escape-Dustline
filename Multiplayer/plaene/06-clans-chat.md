# Plan 6: Clans und Chat

**Ziel:** Clans wie in Clash of Clans, Clan-Chat und Global-Chat, von Anfang an moderierbar.
**Braucht:** Phase 5 und Portal-Teil A.

## Clans

| | Platzhalter |
|---|---|
| Größe | 30 (Nakama-Standard wäre 100) |
| Gründen | ab Level 8, kostet Coins |
| Name, Kürzel | 3 bis 20 Zeichen, eindeutig, Wortfilter; Kürzel 2 bis 4 |
| Beschreibung | bis 200 Zeichen, Wortfilter |
| Wappen | Form, Symbol, 2 Farben aus fester Auswahl. **Keine eigenen Bilder** |
| Beitritt | offen, auf Anfrage, nur Einladung; dazu Mindestlevel und Sprache |

**Rollen** auf Nakama-Rollen: Superadmin = **Leader**, Admin = **Co-Leader**, Mitglied = **Member**.

| | Leader | Co-Leader | Member |
|---|---|---|---|
| Chat, einladen | ja | ja | ja |
| Anfragen annehmen, Mitglieder entfernen | ja | ja | – |
| Beschreibung, Wappen, Beitritt | ja | ja | – |
| Rollen vergeben, Clan auflösen | ja | – | – |

- Leader geht: Rolle geht an den dienstältesten Co-Leader, sonst Mitglied. Letzter geht: Clan wird aufgelöst.
- Leader 30 Tage weg: Co-Leader kann übernehmen.
- Nach dem Verlassen 1 Stunde Wartezeit bis zum nächsten Clan.
- Clan-Seite: Mitgliederliste mit Level, Rolle, online, Besuchen. Suche nach Name, Vorschläge nach Sprache und Level.
- **Nicht im ersten Schritt:** Clan-Kriege, Clan-Kasse, Spenden, Clan-Ränge. Spenden erst nach Phase 4 Teil D, sonst lassen sich Items verdoppeln.

## Chat

| Kanal | Regeln |
|---|---|
| Clan | alle Mitglieder, Verlauf 30 Tage |
| Global | nach Sprache getrennt (Start: Deutsch, Englisch, Türkisch), ab Level 5, Verlauf 24 Stunden |
| Direkt | nicht im ersten Schritt, schwerer zu moderieren |

- Bei vielen Spielern Global in Räume von etwa 200 aufteilen, sonst kann niemand mitlesen.
- Nur Text und feste Emotes. **Links und Telefonnummern werden blockiert.**
- Höchstens 200 Zeichen, eine Nachricht alle 3 s, keine Wiederholungen.
- Besondere Nachrichten: „ist beigetreten“, „lädt zum Raid ein“ mit Knopf (Phase 7).
- Jede Nachricht läuft über den Hook `ChannelMessageSend` auf dem Server: Stummschaltung → Tempo → Länge → Links → Wortfilter → senden.

## Moderation (Pflicht für die Stores)

Apple 1.2 verlangt Filter, Meldefunktion mit zügiger Reaktion, Blockieren und veröffentlichte Kontaktdaten. Google verlangt Melden, Blockieren und die Zustimmung zu Regeln, bevor jemand etwas schreibt.

- [ ] Vor der ersten Nachricht: Chat-Regeln annehmen.
- [ ] Lange auf eine Nachricht drücken: **Melden, Blockieren, Stummschalten**. Auch für Spielernamen, Clannamen und Beschreibungen.
- [ ] Eine Meldung speichert die Nachricht mit 10 davor und danach, auch wenn sie später gelöscht wird.
- [ ] Portal: Warteschlange, Schwerstes zuerst, Aktionen Löschen, Verwarnen, Stumm (1 h, 24 h, 7 Tage, dauerhaft), Sperren. Der Betroffene erfährt Grund und Dauer und kann widersprechen.
- [ ] Mehrere Meldungen verschiedener Spieler verstecken die Nachricht automatisch, bis jemand sie prüft.
- [ ] Chat in Einstellungen komplett abschaltbar. Schalter im Portal, um Global sofort für alle auszumachen.
- [ ] Kinder: Altersfrage und Standard „Global aus“ für Jüngere, mit Rechtsberatung klären.

**Ehrlich:** Der Global-Chat ist technisch leicht, aber dauerhafte tägliche Arbeit. Empfehlung: **erst Clan-Chat veröffentlichen, Global erst, wenn jemand täglich Meldungen prüft.**

## Aufgaben

- [ ] **1.** Clan-RPCs (gründen, suchen, beitreten, Anfrage, Rolle, entfernen, verlassen, auflösen). *Tests:* jede Rolle gegen jede Aktion, zwei Beitritte auf den letzten Platz, Leader geht.
- [ ] **2.** Clan-Fenster: ohne Clan (suchen, gründen), mit Clan (Mitglieder, Chat, Einstellungen).
- [ ] **3.** Chat-Hook mit allen Prüfungen, Wortfilter Deutsch, Englisch, Türkisch mit üblichen Umgehungen (`sch3isse`, Leerzeichen).
- [ ] **4.** Chat-Oberfläche: neue Nachrichten, Nachladen, Tastatur im Querformat.
- [ ] **5.** Moderation im Spiel und im Portal.
- [ ] **6.** Täglicher Lauf, der alte Nachrichten löscht.
- [ ] **7.** Clan-Chat veröffentlichen, Global getrennt schaltbar.

## Abnahme

- Drei Handys: Clan gründen, beitreten, schreiben, befördern, entfernen.
- Entfernter Spieler liest und schreibt sofort nicht mehr.
- Meldung bis Stummschaltung im Portal in unter einer Minute, wirkt sofort.
- 200 simulierte Schreiber in einem Raum ohne Ruckeln auf dem POCO X3.
