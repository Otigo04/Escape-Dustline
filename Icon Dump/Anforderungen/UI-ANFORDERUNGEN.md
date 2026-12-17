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
- **Sounds:** wenn du welche hast (Klick, Kauf, Schuss, Musik), in `Icon Dump/audio/`. Das Spiel hat bisher keinen Ton.

## Reihenfolge, wenn du Zeit sparen willst

1. `panel_window`, `panel_card`, `panel_header`, `btn_primary`, `btn_secondary`, `btn_round`, `btn_menu` (größter Effekt)
2. Währungs- und Menü-Icons aus `ICON-LISTE.md`
3. Slots, Leisten, Stick
4. Logo, Splash, App-Icon
