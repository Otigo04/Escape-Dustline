# Plan: Begehbare Basis, Twin-Stick, komplettes Mobile-UI, Modelle

Stand: 2026-12-17. Auftrag von Orhan: begehbare Basis im Stil von Escape from Duckov und Clash of Clans, selbst zielen mit rechtem Stick, komplettes Mobile-UI, modularer Spieler mit Animation, Gebäude als Räume, erste Items und Rohstoffe als Modelle, 5 Waffen, Wirtschaftskonzept, Einstellungen. Stil: smoother, cleaner Low Poly. Orhan ist 1 bis 2 Stunden weg, Claude arbeitet durchgehend nach diesem Plan.

## Entscheidungen (aus Orhans Auftrag)

- **Zielen ist manuell.** Der GDD-Punkt "Auto-Zielen" fällt weg. Rechter Stick: Richtung ziehen = zielen, solange der Stick draußen ist, wird geschossen ("man zielt und schießt gleichzeitig"). Am PC: Maus zielt, linke Taste schießt.
- **Die Basis ist begehbar.** Der Spieler läuft mit dem linken Stick durch die Basis, Kamera näher dran als bisher. Gebäude, NPCs und das Raid-Tor löst man per Interaktionsknopf aus, wenn man davor steht, oder per Tippen auf das Gebäude.
- **Baumodus bleibt** (Clash-of-Clans-Stil): Knopf unten wechselt von Laufen zu freier Kamera mit Platzieren und Verschieben. Der Baumodus ist der bestehende Stand aus B4.
- **Gebäude sind Räume.** Offene Schnittmodelle mit Boden, Wänden hinten und seitlich, Möbeln, von der Isometrie aus einsehbar (die vorderen Wände fehlen). Modelliert in Blender, Export als FBX nach `Assets/_Project/Art/Models`.
- **Spieler ist modular.** Teile (Kopf, Körper, Arme, Beine, Haare, Hut, Rucksack) als einzelne Meshes, Farben und Teile frei wählbar, animiert per Code (Idle, Laufen, Schießen, Ausweichen), weil ein Skelett für Low Poly mehr kostet als bringt.
- **Texte im Spiel Englisch, Dokumente Deutsch.**

## Wirtschaftskonzept (Platzhalterwerte, später Balancing)

Kreislauf: Raid, Loot, Extraktion, Lager. Dann verkaufen (Coins), craften (Rohstoffe plus Coins), ausbauen (Coins plus Rohstoffe plus Zeit), schönbauen (Coins, Kristalle). Bessere Ausrüstung öffnet härtere Raids.

| Währung | Quelle | Senke |
| --- | --- | --- |
| Coins | Loot verkaufen, Quests, Tagesbonus | Händler, Crafting-Gebühr, Upgrades, Deko |
| Kristalle | Quests, Raid-Boni, Boss-Drops, Tagesbonus, Kauf | Timer überspringen, Kosmetik, Versicherung, Container-Plätze |
| Rohstoffe | Raids, Zerlegen von Loot | Crafting, Upgrades |

Preisregeln: Händler kauft Loot für den Verkaufswert, verkauft Verbrauchsgüter für etwa das 2,5-fache des Verkaufswerts. Waffen werden nicht gekauft, sondern in der Waffenschmiede gecraftet (Rohstoffe plus Coins), die Startpistole gibt es gratis. Versicherung kostet Kristalle und rettet beim Tod ein Item. Verlust beim Tod: das gesamte Raid-Inventar außer versichertem Item (GDD), das Lager ist sicher.

Rohstoffe (4, GDD): Scrap, Cloth, Metal, Electronics. Wertgegenstände (3): Old Watch, Gold Ring, Silver Locket. Verbrauchsgüter (5): Bandage, Medkit, Painkillers, Energy Bar, Adrenaline Shot. Ausrüstung: 5 Waffen und 3 Rüstungsteile (Vest, Helmet, Boots).

## Waffen (5, Platzhalterwerte)

| Waffe | Klasse | Seltenheit | Schaden | Intervall | Reichweite | Streuung | Crafting |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Scrap Pistol | Pistol | Common | 10 | 0,45 s | 11 | 3° | Startwaffe |
| Dust Revolver | Pistol | Uncommon | 26 | 0,80 s | 13 | 1,5° | 8 Scrap, 4 Metal, 150 Coins |
| Rattler SMG | Pistol | Rare | 7 | 0,11 s | 10 | 8° | 12 Metal, 6 Electronics, 400 Coins |
| Hunting Rifle | Rifle | Epic | 48 | 1,10 s | 21 | 0,5° | 20 Metal, 4 Cloth, 8 Electronics, 900 Coins |
| Dustline AR | Rifle | Legendary | 15 | 0,14 s | 17 | 3° | 30 Metal, 15 Electronics, 1 Old Watch, 2500 Coins |

## Reihenfolge

| Schritt | Inhalt | Prüfung |
| --- | --- | --- |
| H1 | Plan, GDD-Anpassung (manuelles Zielen) | Dokument |
| H2 | Daten: Items (Rohstoffe, Wertgegenstände, Verbrauch, Ausrüstung), 5 Waffen, Rezepte, Händler-Stock, Katalog-Assets | EditMode-Tests |
| H3 | Profil im Spielstand: Name, Level, XP, ausgerüstete Waffe, Kosmetik, Einstellungen | EditMode-Tests |
| H4 | Raid: Twin-Stick (rechter Stick zielt und schießt, Maus am PC), Waffe aus Ausrüstung | Play Mode |
| H5 | Modelle in Blender: Spieler-Teile, Gebäude als Räume, Items, Rohstoffe, Waffen, NPCs, Raid-Tor | Blender-Ansicht, Unity-Import |
| H6 | Begehbare Basis: Spieler, Kamera, Kollision, Wege, Interaktion, Gebäude-Räume, NPCs, Raid-Tor | Play Mode |
| H7 | Modularer Spieler mit Kosmetik und Code-Animation | Play Mode, Capture |
| H8 | Hauptoberfläche: Name, Level und XP links oben, Währungen und Rohstoffe rechts oben, unten Leiste (Storage, Build, Shop, Character, Quests, Settings), Interaktionsknopf, Joystick | Capture |
| H9 | Menüs: Storage, Händler, Schmiede (Craften), Ausrüstung, Charakter/Kosmetik, Einstellungen, Profil, Quests/Tagesbonus | Play Mode |
| H10 | NPCs und Dialoge | Play Mode |
| H11 | UI-Animationen (Übergänge, Pop-ups, Zähler), Feinschliff | Capture |
| H12 | Notizen, Tests, Aufräumen | Testlauf |

Was in diesem Durchlauf bewusst nicht kommt: Ton, echte Käufe, Server, Bosse, neue Maps, Forschung/Verteidigung. Skelett-Animation. Android-Build (erst auf Orhans Befehl).

## Stand (2026-12-17, nach der ersten großen Arbeitsrunde)

Alle Schritte H1 bis H12 sind umgesetzt (Details unten). Nicht auf echtem Touch-Gerät getestet.

| Schritt | Stand |
|---|---|
| H1 bis H4 | fertig (Plan, Daten, Profil im Spielstand, Twin-Stick) |
| H5 Modelle | fertig: Charakter (modular), 4 Gebäude als Schnitträume, 20 Item-Modelle plus Icons, 10 Deko-Modelle, Raid-Tor, Händlerstand, Schneiderzelt, Ältestenplatz, UI-Icons. Skripte in `tools/blender/` |
| H6 Begehbare Basis | fertig: `HubController` baut Spieler, Strukturen, NPCs, Zaun; Kamera folgt dem Spieler (Laufmodus) und ist frei im Baumodus; Grundstück 32 x 32; feste Strukturen sind Hindernisse im `BaseLayout` |
| H7 Modularer Spieler | fertig: `CharacterVisual` (Haare, Hut, Rucksack per Name, Tönung per Materialname, Waffe in der Hand, Code-Animation für Idle, Laufen, Zielen, Rückstoß, Ausweichrolle, Fallen), `PlayerAvatar`, `EnemyAvatar` |
| H8 Hauptoberfläche | fertig: `HubScreen` (Profilkarte, Währungen, Rohstoffe, Tagesbonus- und Einstellungsknopf, Joystick, Interaktionsknopf, Menüleiste Storage, Gear, Look, Build) |
| H9 Menüs | fertig: Lager (verkaufen, ausrüsten), Händler, Waffen- und Rüstungsschmiede, Ausrüstung mit Werten, Charakter mit 3D-Vorschau, Einstellungen, Profil, Tagesbonus, Raid-Briefing, Baumodus-Shop |
| H10 NPCs | fertig: Torwächter, Quartiermeister, Schneider, Ältester mit Sprechblase und Schreibmaschinen-Effekt, drehen sich zum Spieler |
| H11 Animationen | fertig: Pop-in der Fenster und Listen, Zähler für Coins und Kristalle, Bump, Toasts, Level-Up-Banner, Knopf-Druck |
| H12 | Tests (HubLayoutTests) und Doku |

Bewusst noch offen oder vereinfacht:

- Quests gibt es noch nicht (kein System dahinter). Der Tagesbonus ist als Geschenk-Knopf und beim Ältesten erreichbar.
- Fertigkeitspunkte werden angezeigt, aber noch nicht ausgegeben.
- Musik und Effekt-Lautstärke werden gespeichert, es gibt noch keinen Ton. Zielempfindlichkeit wirkt noch nicht.
- Verbrauchsgüter (Verbände usw.) kann man kaufen, aber im Raid noch nicht benutzen.
- Raid-HUD ist noch uGUI und zeigt die Waffe nur in der Hand, nicht als Text.
- Antippen von Gebäuden im Laufmodus öffnet noch nichts, man geht hin und drückt den Interaktionsknopf (am PC Taste E).
- Gebäude haben einen festen Stand (keine Drehung), weil die offene Seite zur Kamera zeigt.
- Upgrades mit Bauzeit (B5) und Versicherung gibt es noch nicht.


## Verfeinerungsrunde (2026-12-17)

Auftrag von Orhan: sauberere Low-Poly-Optik, Drag-Scrolling, Icon-Ablauf, näher gezoomte Kamera, Icons auf Knöpfen, schönerer Charakter, mehr Animation, größere Items, schönere UIs.

| Punkt | Stand |
|---|---|
| Kamera | Laufmodus `followSize` 3,5 (vorher 7,5), Raid-Kamera 6,5 |
| Drag-Scrolling | `DragScroll` (nur Maus, Schwelle 9 px, Trägheit, begrenzt) in Fenstern und Shop-Leiste. Touch nutzt das Scrollen von UI Toolkit |
| Charakter v2 | Chibi-Modell mit Knien, Ellbogen, Augen (Blinzeln), Haarschalen, Hüten, Rucksäcken. Neue Animation: Gehzyklus mit Knie und Ellbogen, Torso-Drehung, Kurvenneigung, Zielhaltung, Rückstoß, Zusammenzucken, Atmung, Nachschwingen von Haar und Hut, Squash and Stretch |
| Items und Gebäude | Neu exportiert mit Kantenglättung (`mesh_smooth_type='EDGE'`), mehr Bevel-Segmente, Abzugsbügel und Details an Waffen. Loot-Modelle in der Welt 2,6-fach |
| Icons | Orhan legt Bilder in `Icon Dump/ErstellteIcons/`. `python tools/import_icons.py` schneidet zu, benennt um und legt sie nach `Resources/Icons` bzw. `UI/Icons`. Vollständige Liste: `Icon Dump/Anforderungen/ICON-LISTE.md` |
| UI-Haut | `tools/make_ui_skin.py` erzeugt 9-Slice-Texturen nach `Resources/UI`. `HubScreen.uss` (Block "Skin") nutzt sie. Eigene KI-Bilder aus `Icon Dump/ui/` ersetzen sie 1:1 (siehe `UI-ANFORDERUNGEN.md`) |
| Knopf-Icons | `UiKit.Btn()` setzt automatisch ein Icon, wenn der Text in der Tabelle `ButtonIcons` steht und die Datei `Resources/Icons/<name>.png` existiert |

Noch offen aus dieser Runde:

- Gebäude sollen später gebaut werden müssen (nicht von Anfang an da). Zum Testen bleibt der Start wie er ist. Gehört zu B5.
- Mehr Icons, sobald Orhan sie liefert (Tabs, Slots, Statistik, Seltenheit, NPC-Porträts, Aktionen).
- Dächer ausblenden, wenn der Spieler dahinter steht.
- Kein Test auf echtem Gerät.

Hinweis zur Arbeit mit Unity: Offene Szenen nie auf der Platte per Skript ändern, Unity zeigt sonst den Dialog "scene modified externally" und blockiert die MCP-Verbindung. Szenen über `script_eval` ändern und speichern.
