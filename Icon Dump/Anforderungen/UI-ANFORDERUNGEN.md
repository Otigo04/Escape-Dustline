# UI-Grafiken für Escape Dustline

Das UI ist bisher komplett per Stylesheet gezeichnet (Farbflächen mit runden Ecken). Es funktioniert, sieht aber flach aus. Mit eigenen Grafiken wird es deutlich schöner. Alles hier ist **optional und kann nach und nach kommen**: Claude baut jede Grafik ein, sobald sie im Ordner liegt, und fällt sonst auf den jetzigen Stil zurück.

## Technische Vorgaben

- PNG mit Transparenz. Ablage: `Icon Dump/ui/<datei>.png`.
- Spielfeld ist 1920 x 1080 (Querformat), die Größen unten gelten für diese Fläche.
- **9-Slice-Grafiken** (Rahmen, Knöpfe, Panels) müssen sich dehnen lassen: Ecken fest, Mitte einfarbig oder wiederholbar, keine Details in der Mitte. Ecken-Radius in der Tabelle angegeben.
- Stil: sauberer Low-Poly-/Flat-Look mit weichem Verlauf von oben, dunkle Kontur (`#1E2230`), Akzent Orange `#F2A33A`, Gold `#F2C94C`, Kristallblau `#5CC8FF`. Post-apokalyptisch, aber freundlich (Clash-of-Clans-Richtung): leicht abgenutztes Metall, Holz und Stoff als Materialanmutung, nicht schmutzig.
- Kein Text in den Grafiken (Texte kommen per Schrift). Ausnahme: Logo.

## Panels und Rahmen (9-Slice)

| Datei | Größe | Ecken | Inhalt |
|---|---|---|---|
| `panel_window.png` | 256 x 256 | 48 px | Hauptfenster (Lager, Händler …), dunkel, mit Zierkante |
| `panel_header.png` | 256 x 96 | 32 px | Titelleiste des Fensters, Banner-Form |
| `panel_card.png` | 128 x 128 | 24 px | Karte / Zeile in Listen, etwas heller als das Fenster |
| `panel_card_selected.png` | 128 x 128 | 24 px | Wie Karte, mit orangem Rand |
| `panel_inset.png` | 128 x 128 | 24 px | Vertiefte Fläche (Slots, Textfelder) |
| `panel_speech.png` | 256 x 160 | 32 px | Sprechblase der NPCs, mit kleinem Zipfel unten links |
| `panel_toast.png` | 256 x 96 | 32 px | Meldung am oberen Rand |
| `chip_bg.png` | 128 x 64 | 28 px | Hintergrund der Währungsanzeige (Pillenform) |
| `profile_card.png` | 384 x 128 | 40 px | Profilkarte oben links |

## Knöpfe (9-Slice, je Zustand)

| Datei | Größe | Ecken | Inhalt |
|---|---|---|---|
| `btn_primary.png` / `btn_primary_pressed.png` / `btn_primary_disabled.png` | 192 x 96 | 32 px | Hauptknopf (orange oder grün) |
| `btn_secondary.png` / `btn_secondary_pressed.png` | 192 x 96 | 32 px | Nebenknopf (dunkelblau) |
| `btn_danger.png` / `btn_danger_pressed.png` | 192 x 96 | 32 px | Rot (Schließen, Löschen) |
| `btn_round.png` / `btn_round_pressed.png` | 128 x 128 | – | Runder Icon-Knopf (Geschenk, Zahnrad) |
| `btn_menu.png` / `btn_menu_pressed.png` | 240 x 200 | 40 px | Knöpfe der unteren Leiste (Icon kommt oben drauf) |
| `btn_tab.png` / `btn_tab_active.png` | 160 x 80 | 24 px | Reiter |
| `btn_interact.png` | 256 x 256 | – | Großer runder Interaktionsknopf rechts unten |

## Anzeigen

| Datei | Größe | Inhalt |
|---|---|---|
| `bar_frame.png` | 256 x 48, Ecken 20 | Rahmen für XP- und Lebensleiste |
| `bar_fill.png` | 256 x 48, Ecken 20 | Füllung (hell, wird im Spiel eingefärbt) |
| `slot_empty.png` | 192 x 192 | Leerer Slot |
| `slot_common.png` … `slot_legendary.png` | 192 x 192 | Slot-Rahmen je Seltenheit (5 Stück) |
| `badge_new.png` | 64 x 64 | Roter Punkt für „neu“ (Tagesbonus) |
| `divider.png` | 256 x 8 | Trennlinie |

## Joystick und Raid-HUD

| Datei | Größe | Inhalt |
|---|---|---|
| `stick_base.png` | 512 x 512 | Äußerer Ring des Sticks, halbtransparent |
| `stick_knob.png` | 256 x 256 | Griff |
| `stick_aim_base.png` / `stick_aim_knob.png` | 512 / 256 | Zielstick (rechts), Fadenkreuz-Anmutung |
| `btn_dodge.png` | 256 x 256 | Ausweichknopf |
| `crosshair.png` | 128 x 128 | Fadenkreuz am Zielpunkt |

## Bildschirme

| Datei | Größe | Inhalt |
|---|---|---|
| `logo.png` | 1024 x 512 | Spiel-Logo „Escape Dustline“ (hier ist Text erlaubt) |
| `splash.png` | 1920 x 1080 | Ladebild mit Logo, Staubhorizont |
| `bg_menu.png` | 1920 x 1080 | Weicher Hintergrund hinter Fenstern (optional) |
| `app_icon.png` | 1024 x 1024 | App-Symbol, ohne Transparenz, Ecken eckig (iOS rundet selbst) |

## Was du mir sonst noch geben kannst

- **Schrift:** wenn dir eine Schrift gefällt (kostenlos nutzbar, TTF oder OTF), lege sie in `Icon Dump/fonts/` ab. Aktuell nutze ich eine Standardschrift.
- **Referenzbilder:** Screenshots von UIs, die dir gefallen (Clash of Clans, Duckov …), in `Icon Dump/referenz/`. Ich schaue sie an und passe den Stil an.

## Reihenfolge, wenn du Zeit sparen willst

1. `panel_window`, `panel_card`, `panel_header`, `btn_primary`, `btn_secondary`, `btn_round`, `btn_menu` (größter Effekt)
2. Währungs- und Menü-Icons aus `ICON-LISTE.md`
3. Slots, Leisten, Stick
4. Logo, Splash, App-Icon

---

# Nachtrag 19.12.2026: Was jetzt gebraucht wird (nach Wichtigkeit)

Der Rest dieser Datei ist größtenteils geliefert (Panels, Knöpfe, Slots, Logo, Splash, App-Icon sind eingebaut). Neu und wichtig:

## P1: Inventar, Loot und Händler (das Hauptbild für Handy)

Der Spieler hat angemerkt: zu viel „Graufläche“, die Raster wirken flach. Der größte Gewinn kommt von gemalten Rastern statt flacher Farbe.

| Datei | Größe | Ecken | Inhalt |
|---|---|---|---|
| `grid_cell.png` | 128 x 128 | – | Eine einzelne leere Rasterzelle, kachelbar: dunkelblaues Metall mit feinem hellerem Innenrand, ganz leichte Struktur, keine Muster in der Mitte. Ersetzt die graue Fläche der leeren Zellen. |
| `panel_grid.png` | 256 x 256 | 24 px | Rückwand hinter einem Raster (Rucksack, Kiste, Lager): dunkles Metall mit genieteter Kante. 9-Slice. |
| `panel_detail.png` | 256 x 160 | 28 px | Kasten für „gewähltes Item“ unter dem Rucksack, etwas heller als das Fenster, abgerundet. 9-Slice. |
| `panel_trade_side.png` | 256 x 256 | 32 px | Seitenfeld beim Händler (Preis, Menge, Kaufen). 9-Slice. |
| `trade_tile.png` | 128 x 160 | 24 px | Kachel eines Händlerangebots, Rahmen neutral (Seltenheit färbt das Spiel ein). 9-Slice. |
| `price_tag.png` | 192 x 72 | 24 px | Preisschild-Band am unteren Rand einer Kachel, Gold-Anmutung, Platz links für eine Münze. 9-Slice. |
| `btn_qty.png` / `btn_qty_pressed.png` | 96 x 96 | – | Runder Knopf für Plus und Minus bei der Mengenwahl, ohne Zeichen (Zeichen setzt das Spiel). |
| `slot_gear.png` | 192 x 192 | 28 px | Rahmen für die getragene Ausrüstung (Waffe, Kopf, Körper, Füße, Rucksack), etwas edler als `slot_empty`. 9-Slice. |
| `bg_inventory.png` | 1920 x 1080 | – | Ruhiger Hintergrund für die großen Fenster (Inventar, Händler): dunkle Metallwand mit sehr leiser Struktur, Vignette an den Rändern, keine Details in der Mitte. |

## P2: Ladebildschirm und HUD

| Datei | Größe | Inhalt |
|---|---|---|
| `loading_bar_frame.png` | 1024 x 64, Ecken 28 | Rahmen des Ladebalkens, Gold und Dunkelblau, Metall-Optik. Der Balken ist jetzt per Code gezeichnet und kann ersetzt werden. |
| `loading_bar_fill.png` | 256 x 64, Ecken 28 | Füllung, orange mit hellem Glanz oben, nahtlos wiederholbar. |
| `hud_ammo_panel.png` | 440 x 160, Ecken 32 | Hintergrund der Munitionsanzeige unten Mitte, dunkel mit goldenem Rand. 9-Slice. |
| `hud_heal_ring.png` | 256 x 256 | Ring für den Heilen-Knopf, grün, mit Platz für das Symbol in der Mitte. |

## P2: Shop

| Datei | Größe | Inhalt |
|---|---|---|
| `panel_category.png` | 384 x 512, Ecken 40 | Große Kachel für die Shop-Kategorien (Buildings, Trading, Defense, Decorations, Crates): Holz-Metall-Schild mit goldenem Rand, Mitte frei. 9-Slice. |
| `panel_card_locked.png` | 128 x 128, Ecken 24 | Wie `panel_card`, grau, mit leichtem Schloss-Wasserzeichen. |

## Schrift (wichtig fürs Handy)

Aktuell: Bebas Neue für Überschriften und Zahlen, für Fließtext eine Standardschrift, die auf dem Handy dünn wirkt. Bitte eine kostenlose, gut lesbare Schrift für Fließtext aussuchen (Vorschläge: Rubik, Nunito, Barlow Semi Condensed) und als TTF in `Icon Dump/fonts/` legen, plus die Lizenzdatei.

## Referenzbilder (sehr hilfreich)

In `Icon Dump/referenz/`: Screenshots vom Tarkov-Händlerfenster (Angebotsraster, Mengenwahl, Barter-Deals), vom Tarkov-Stash und vom Clash-of-Clans-Shop. Ich passe dann Abstände, Größen und Rahmen daran an.

## Ton

Es gibt keine neuen Soundeffekte und es werden keine verlangt (Wunsch von Orhan: nirgends Soundeffekte). Bitte keine Audiodateien liefern.

## Raid-Auswahl (neu, P1)

Der Bildschirm „Select Raid“ benutzt im Moment das Ladebild mit starkem Abdunkeln, weil nichts Besseres da ist. Das Logo scheint dadurch leicht durch. Mit eigenen Bildern wird er richtig schön.

| Datei | Größe | Inhalt |
|---|---|---|
| `bg_raid_select.png` | 1920 x 1080 | Ruhiger, malerischer Hintergrund ohne Logo und ohne Figuren: Blick über eine staubige Ebene bei Abendlicht, am Horizont Silhouetten von Dorf, Vorstadt und Fabrik, links und rechts dunkler Rand (Vignette), in der Mitte wenig Detail, damit Text darauf lesbar bleibt. Ablage `Icon Dump/ui/`. |
| `map_valeria.png` | 640 x 420 | Vorschaubild „Valeria Village“: ein ruhiges Dorf mit Feldweg, Scheune und Wachturm, Tageslicht, freundlich. |
| `map_suburbs.png` | 640 x 420 | „Tungelheim Suburbs“: Reihenhäuser, ausgebrannte Autos, Gärten, Dämmerlicht. |
| `map_industrial.png` | 640 x 420 | „Tungelheim Industrial Zone“: Fabrikhallen, Schornsteine, Bahngleise, orange-roter Rauchhimmel, bedrohlich. |

