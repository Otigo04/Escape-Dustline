# Sound-Design: Soundeffekte

> **Überholt seit 21.12.:** Die synthetisierten Sounds sind auf Orhans Wunsch gelöscht (letzter Stand in `b8a2a86`). Orhan sucht freie Aufnahmen, die Liste steht in `Icon Dump/Anforderungen/SOUND-LISTE.md`. IDs: `Scripts/Audio/SoundIds.cs`. Musik und Ambience spielt `MusicPlayer`, die Auswahl trifft `MusicDirector`. Der Abschnitt „Im Spiel“ gilt weiter, `tools/audio` nicht mehr benutzen.

Stand: 2026-12-20. Alle Sounds sind **selbst synthetisiert** (Python, keine Samples, keine Lizenzfragen) und liegen als
WAV (44,1 kHz, mono, 16 bit) in `Assets/_Project/Audio/Sfx/<Kategorie>/<id>_<NN>.wav`.

> **Ehrlicher Hinweis:** Die Sounds wurden ohne Zuhören gebaut, nur nach Physik-Modell und Messung (Pegel, Lautheit,
> Spektrogramm, Hüllkurve). Orhan muss sie anhören und sagen, was anders klingen soll – dann Parameter ändern und neu bauen
> (siehe unten). Vorhören: **Dustline > Audio Preview** im Editor oder Cheat-Menü-Tab **Audio** im Spiel.

## Was es gibt

| Kategorie | Sounds (Varianten) |
|---|---|
| Weapons | Schüsse je Klasse (5) + Fern-Version (4): `pistol`, `revolver` (Hand Cannon), `smg`, `rifle` (AR, Carbine), `lmg`, `shotgun`, `sawedoff`, `sniper` (Hunting/Marksman), `energy` (Plasma/Arc/Tesla), `railgun`; Explosion nah/fern; Nachladen in Teilen (`reload_mag_out/in`, `reload_slide`, `reload_bolt`, `reload_shell`, `reload_pump`, `reload_cell_out/in`); `dry_fire`, `weapon_swap`, `grenade_pin/throw/bounce`, `flashlight_click`; Hülsen auf Beton/Erde/Gras |
| Impacts | `impact_concrete/metal/wood/dirt/grass/glass` (5), `impact_flesh` (Treffer-Feedback, dumpf, nicht eklig), `bullet_whiz` (Kugel fliegt knapp vorbei) |
| Footsteps | `step_<boden>_walk/run` (je 8) für grass, dirt, gravel, concrete, wood, metal, sand |
| Foley | `dodge_roll`, `cloth`, `jump`, `land`, `player_hurt` (Körper-Thud + Atemstoß, keine Stimme), `body_fall` (Gegner fällt), `loot_rummage`, `loot_pickup`, `crate_open`, `door_creak`, `heartbeat` |
| UI | `ui_tap` (kleiner runder Plopp bei jedem Tipp), `ui_confirm`, `loot_reveal`, `kill_streak` (weiche Holz-/Kalimba-Glocken statt Piepsen), `extract_beep` |

Aufbau eines Schusses: 1–3 ms Knall-Transient + Rausch-„Body“ mit schnell zulaufendem Tiefpass und Lauf-/Kammer-Resonanzen +
kurzer tiefer Druckstoß (Sinus-Sweep + tiefpassgefiltertes Rauschen, gesättigt, damit Handylautsprecher ihn hören) +
Überschall-N-Welle bei Gewehren + Verschluss-Klacken + kurze synthetische Außen-Reflexionen (Faltung). Fern-Versionen:
Höhen weg (Luftdämpfung), etwas Verzögerung, mehr Landschafts-Echo.

## Pegelplan

Alles ist leise abgemischt: der lauteste Sound (Schuss) hat **-14 dBFS** Spitze. Im Spiel kommt die Einstellung
„Effects“ (Standard **70 %**) und „Master“ obendrauf.

| Gruppe | Spitze (dBFS) | Lautheit (max. momentan) |
|---|---|---|
| Schüsse nah | -14 | ca. -31 … -38 LUFS |
| Schüsse/Explosion fern | -22 | ca. -34 … -39 LUFS |
| Explosion nah | -14 | ca. -29 LUFS |
| Einschläge | -17 … -27 (auf Lautheit angeglichen) | -41 LUFS (Fleisch -42) |
| Handling (Nachladen …) | -24 | ca. -44 … -49 LUFS |
| Schritte gehen / rennen | -30 … -24 (auf Lautheit angeglichen) | -50 / -48 LUFS |
| Bewegung, Körper | -26 / -22 | ca. -40 / -36 LUFS |
| Loot, Kisten | -28 / -24 | ca. -42 LUFS |
| UI | -28 | ca. -39 … -52 LUFS |

Die vollständige Tabelle pro Sound schreibt das Build-Skript nach `tools/audio/loudness_report.md`.

## Neu bauen / ändern

```
pip install numpy scipy matplotlib
python tools/audio/build_all.py                    # alles (ca. 20 s)
python tools/audio/build_all.py --only step_       # nur Ids, die so anfangen
python tools/audio/build_all.py --spectro <ordner> # zusätzlich Spektrogramm-PNGs
python tools/audio/analyze.py                      # Messwerte aller WAVs
```

Unity importiert die neuen WAVs und baut die `Resources/Audio/SoundLibrary` automatisch neu
(sonst **Dustline > Audio > Rebuild Sound Library**).

Stellschrauben (alle in `tools/audio/params.py`):
- **Lautstärke einer Gruppe:** `LEVELS` (Spitze in dBFS) bzw. `LUFS_TARGET` (Schritte, Einschläge). 3 dB = deutlich, 6 dB = doppelt so laut empfunden.
- **Charakter eines Schusses:** `SHOTS[...]`: `body_tau` (länger = voller/hallender), `body_lp` (Start-/Endhelligkeit),
  `formants` (Resonanzen: Frequenz, Güte, dB), `thump` (tiefer Druckstoß: Start-/End-Hz, Abklingzeit, Menge),
  `crack` (Überschallknall), `mech` (Verschluss-Klacken), `tail` (Hall-Anteil). Energiewaffen: `ENERGY[...]`.
- **Fern-Klang:** `FAR` (Tiefpass, Verzögerung, Hall).
- **Schritte:** `SURFACES[...]` (`thud` = Absatz-Dumpf, Länge), `STEP` (Abstand Ferse–Ballen, Lauf-Anhebung).
- **Varianten-Anzahl:** `VARIATIONS`.
- Laufzeit-Mischung je Kategorie (Lautstärke, Priorität, max. Stimmen, 3D-Reichweite): `Scripts/Audio/SoundCategory.cs`.

## Im Spiel

- `Scripts/Audio/AudioService`: 16 Stimmen mit Priorität (Schüsse > Einschläge > Schritte), nie dieselbe Variante zweimal
  hintereinander, ±3 % Tonhöhe und ±1,5 dB pro Abspielen, Mengenbremse für gleiche Sounds (Schrotkugeln → ein Einschlag),
  Schritte werden bei Schüssen kurz abgesenkt. Der Hörer sitzt **auf dem Spieler** (die Kamera ist zu hoch), 3D-Abfall
  bis ca. 25 m, ferne Gegnerschüsse über die Fern-Versionen bis 70 m.
- `Scripts/Audio/Sfx`: die Aufrufe des Spiels (Schuss, Einschlag, Nachladen als Ablauf über die Nachladezeit, Granate, …).
  Die alten Namen aus `FxSynth.Sound` laufen über `Sfx.Legacy` auf die neuen Sounds; die Laufzeit-Synthese ist entfernt.
- `Scripts/Audio/FootstepTracker`: Schritte für Spieler und Gegner aus der zurückgelegten Strecke (kein Eingriff in die
  Bewegungs-Skripte), Gehen/Rennen ab 2,8 m/s, Gegner leiser und nur bis 16 m.
- `Scripts/Audio/SurfaceMap`: Boden unter einem Punkt – im Gebäude (BuildingCutaway) Holz bzw. Beton (Garage, Laden,
  Schule), sonst Collider (PhysicMaterial, `COL_`-Name, Material), sonst die flachen „Ground …“-Meshes der Karte
  (Straße, Weg, Garten, Feld; einmal pro Szene in ein 1-m-Raster gelegt), sonst Gras.
- Import: mono, Vorbis 0.5, kurze Clips „Decompress On Load“, längere „Compressed In Memory“; Android/iOS: Schritte,
  Foley, UI mit 32 kHz.

## Musik (Stand 23.12.)

50 Stücke in `Assets/_Project/Audio/Music`, alle CC0, Herkunft in `QUELLEN.md`. Stücke 03 und höher (bei Kampf und Boss ab 02)
liegen bei -16 LUFS. Die acht älteren sind leiser, `MusicDirector.Trim` gleicht das beim Abspielen aus.

| Karte | Tag (`music_explore_NN`) | Nacht (`music_night_01`, `02` und dazu) |
|---|---|---|
| Valeria, Tutorial | 01, 02, 03, 06 | – |
| Suburbs | 02, 04, 05 | `music_explore_08` |
| Industrial | 05, 07, 08 | `music_explore_07` |
| Harvest | 01, 06, 11 | `music_explore_14` |
| Depot | 04, 08, 13 | `music_explore_08` |
| Forest | 09, 10, 11, 14 | `music_explore_14` |
| Quarry | 04, 06, 07, 12 | `music_explore_07` |
| Old Town | 02, 03, 05, 08 | `music_explore_08` |
| Rust Harbor | 15, 16, 17, 18 (eigene) | siehe `MapSet` |

Camp, Kampf und Boss nehmen alle Stücke ihrer Gruppe. Eine neue Karte ohne Eintrag nimmt alle Explore- bzw. Night-Stücke.
Die Tabelle steht in `MusicDirector.MapSet`.

- **Übergänge:** Kampf und Boss blenden in 0,5 s ein und nach dem Kampf in 3,5 s aus. Das Stück der Karte wartet so lange und
  läuft an derselben Stelle weiter. Am Ende eines Stücks folgt das nächste mit 3 s Überblendung; erst wenn alle dran waren,
  wiederholt sich eins.
- **Lautstärke:** `OutputLimiter` hebt die ganze Mischung um 12 dB an und hält Spitzen bei -1 dB. Hörbarer Musikpegel
  (`MusicDirector.Level`): Camp 0,7, Kampf und Boss 0,5, Erkunden und Nacht 0,4, Ambience-Bett 1,6 (`MusicPlayer`).
  Die Pegel der Dateien (Tabelle oben) bleiben wie sie sind.

## Alter Plan: Musik und Umgebungsgeräusche (Phase 2, überholt)

Gewünscht (Orhan, 20.12.): Base chillig/warm (2–3 Loops à ~2 min, gleiche Tonart), Raid zurückhaltend-actionreich mit
Ebenen (Erkunden / Alarm / Kampf, nach ~10 s ohne Kampf sanft zurück), Nachtvariante dunkler; Ambience-Betten (Tag: Wind,
Vögel, Insekten; Nacht: Grillen, Eule; innen: Raumton; Camp: Feuerknistern) plus seltene Einzelgeräusche 15–40 m um den
Spieler. Sehr leise: Musik ca. -34 … -30 LUFS, Betten ca. -42 … -38 LUFS. Eigene Regler Musik (0,5) und Ambience (0,6) mit
Stumm-Schalter in `GameSettings`/`SettingsWindow`.

Noch nichts davon existiert. So weitermachen:
1. `tools/audio/music.py` (Noten-Sequencer, Akkordfolgen, FM/Subtraktiv-Stimmen, Tape-Sättigung, Hall, stereo) und
   `tools/audio/ambience.py`; Stems taktgenau gleich lang (Base 90 BPM, Raid 110 BPM), Loop-Naht prüfen.
2. Ausgabe nach `Assets/_Project/Audio/Music/...` bzw. `Audio/Ambience/...` – die Importregeln (Streaming bzw.
   Compressed In Memory, Vorbis) und die Aufnahme in die SoundLibrary (Kategorie Music/Ambience) sind schon da.
3. Im AudioService eigene Loop-Spieler (nicht der 16er-Pool) mit 2–4 s Überblendung; Zustand (calm/alert/combat) als reine
   Klasse mit Hysterese + Tests; Pause im Hintergrund ist schon da (`OnApplicationPause`).
