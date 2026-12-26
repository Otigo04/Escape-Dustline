# Sound-Liste für Escape Dustline (Stand 21.12.2026)

Die alten, selbst erzeugten Sounds sind gelöscht. Das Spiel ist jetzt **stumm**, bis hier Dateien ankommen. Fehlt eine Datei, passiert nichts Schlimmes, der Sound bleibt nur still.

## So lieferst du

1. Datei genau so nennen wie in der Liste, dahinter `_01`, `_02`, … für Varianten. Beispiel: `shot_rifle_01.wav`, `shot_rifle_02.wav`. Musik braucht keine Nummer, außer du hast mehrere Stücke für dieselbe Stelle.
2. In den Ordner aus der Überschrift legen, zum Beispiel `Assets/_Project/Audio/Sfx/Weapons/`. Unity baut die Sounds dann selbst ein.
3. Format: **WAV, OGG oder MP3**. Effekte kurz schneiden (keine Stille am Anfang, sonst wirkt der Schuss verspätet), Musik mindestens 1:30 lang und ohne Einblenden, damit sie sauber im Kreis läuft.
4. Varianten sind wichtig bei allem, was oft kommt (Schüsse, Schritte, Einschläge). Mit nur einer Datei klingt es nach Maschine.

**Kostenlose Quellen:** freesound.org (Filter „Creative Commons 0“), kenney.nl (alles CC0), pixabay.com (Sounds und Musik), Sonniss GDC Audio Bundle (große Waffen- und Geräuschpakete), opengameart.org, mixkit.co. Bitte bei jeder Datei Link und Lizenz notieren, am besten in `Assets/_Project/Audio/QUELLEN.md`. CC0 ist am einfachsten. „CC BY“ geht, dann muss der Name in die Credits. „NC“ (nicht kommerziell) **nicht** nehmen.

**Stil:** satt und trocken, nicht zu laut, keine Comic-Sounds, keine echten Schreie.

**Reihenfolge:** P1 zuerst (hört man ständig), dann P2, dann P3.


## Waffen (`Assets/_Project/Audio/Sfx/Weapons/`)

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `shot_pistol` | 4–5 | P1 | Pistole, kurz und trocken. **Nur ein Schuss**, keine Salve. |
| `shot_revolver` | 4–5 | P2 | schwerer Revolver, dicker Knall. **Nur ein Schuss**, keine Salve. |
| `shot_smg` | 4–5 | P1 | Maschinenpistole, ein einzelner Schuss, hell und schnell. **Nur ein Schuss**, keine Salve. |
| `shot_rifle` | 4–5 | P1 | Sturmgewehr, ein einzelner Schuss, kräftig. **Nur ein Schuss**, keine Salve. |
| `shot_lmg` | 4–5 | P2 | schweres MG, ein einzelner Schuss, tief. **Nur ein Schuss**, keine Salve. |
| `shot_shotgun` | 4–5 | P1 | Pumpgun, breiter Wumms. **Nur ein Schuss**, keine Salve. |
| `shot_sawedoff` | 4–5 | P2 | abgesägte Schrotflinte, noch dreckiger und kürzer. **Nur ein Schuss**, keine Salve. |
| `shot_sniper` | 4–5 | P2 | Scharfschützengewehr, harter Knall mit Nachhall. **Nur ein Schuss**, keine Salve. |
| `shot_energy` | 4–5 | P2 | Energiewaffe, elektrischer Impuls. **Nur ein Schuss**, keine Salve. |
| `shot_railgun` | 4–5 | P2 | Railgun, Aufladen und harter Schlag. **Nur ein Schuss**, keine Salve. |
| `shot_pistol_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_revolver_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_smg_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_rifle_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_lmg_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_shotgun_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_sawedoff_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_sniper_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_energy_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `shot_railgun_far` | 3 | P3 | Dieselbe Waffe aus der Ferne: dumpf, mit Echo. |
| `explosion` | 3 | P1 | Explosion nah (Granate, Fass) |
| `explosion_far` | 3 | P3 | Explosion weit weg, dumpfes Grollen |
| `reload_mag_out` | 3 | P1 | Magazin herausziehen |
| `reload_mag_in` | 3 | P1 | Magazin einrasten |
| `reload_slide` | 3 | P1 | Pistolenschlitten zurück und vor |
| `reload_bolt` | 3 | P1 | Ladehebel am Gewehr |
| `reload_shell` | 4 | P2 | eine Schrotpatrone einschieben |
| `reload_pump` | 2 | P2 | Pumpgun durchladen (klack-klack) |
| `reload_cell_out` | 2 | P3 | Energiezelle herausnehmen, leises Zischen |
| `reload_cell_in` | 2 | P3 | Energiezelle einsetzen, kurzes Hochsummen |
| `dry_fire` | 2 | P1 | Klick, Magazin leer |
| `weapon_swap` | 3 | P1 | Waffe wechseln, Stoff und Metall |
| `grenade_pin` | 2 | P1 | Splint ziehen |
| `grenade_throw` | 3 | P1 | Wurf, kurzes Wusch |
| `casing_concrete` | 3 | P3 | Hülse fällt auf Beton |
| `casing_dirt` | 3 | P3 | Hülse fällt auf Erde |
| `casing_grass` | 3 | P3 | Hülse fällt ins Gras, fast nichts |
| `shot_pistol_suppressed` | 3 | P1 | Pistole mit Schalldämpfer: trockenes, kurzes Pffft mit Klacken des Schlittens |
| `shot_smg_suppressed` | 3 | P1 | Maschinenpistole mit Schalldämpfer, ein einzelner Schuss, dünn und schnell |
| `shot_rifle_suppressed` | 3 | P1 | Gewehr mit Schalldämpfer: gedämpfter Schlag, etwas mehr Druck als die Pistole |
| `shot_sniper_suppressed` | 2 | P2 | Scharfschützengewehr mit langem Schalldämpfer: tiefer, dumpfer Stoß, langer Luftzug |
| `smoke_hiss` | 2 | P1 | Rauchgranate öffnet sich: Plopp, dann 2 bis 3 s ausströmender Rauch |
| `flashbang_bang` | 2 | P1 | Blendgranate: ein harter, heller Knall, kein Pfeifton danach |
| `decoy_ring` | 3 | P1 | Lärmdose: blecherne Weckerklingel, knapp 1 s, wird jede Sekunde wiederholt |
| `mine_arm` | 1 | P2 | Mine wird scharf: Klicken, dann zwei steigende Piepser |
| `charge_beep` | 1 | P2 | Haftbombe piept, ein sehr kurzer Ton, wird immer schneller wiederholt |
| `sticky_attach` | 2 | P2 | Haftbombe klatscht fest: klebriger, satter Aufschlag |

## Einschläge (`Assets/_Project/Audio/Sfx/Impacts/`)

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `impact_flesh` | 4 | P1 | Treffer am Körper, dumpfer Schlag, nicht eklig |
| `impact_concrete` | 4 | P1 | Kugel in Beton oder Stein |
| `impact_metal` | 4 | P1 | Kugel auf Blech, kurzes Ping |
| `impact_wood` | 4 | P1 | Kugel in Holz |
| `impact_dirt` | 4 | P2 | Kugel in Erde |
| `impact_grass` | 4 | P3 | Kugel in Gras, weich |
| `impact_glass` | 3 | P2 | Scheibe splittert |
| `bullet_whiz` | 4 | P1 | Kugel fliegt knapp am Kopf vorbei |

## Schritte (`Assets/_Project/Audio/Sfx/Footsteps/`)

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `step_grass_walk` | 6 | P1 | Ein einzelner Schritt, gehen, Gras |
| `step_grass_run` | 6 | P1 | Ein einzelner Schritt, rennen, Gras |
| `step_dirt_walk` | 6 | P2 | Ein einzelner Schritt, gehen, Erde |
| `step_dirt_run` | 6 | P2 | Ein einzelner Schritt, rennen, Erde |
| `step_gravel_walk` | 6 | P2 | Ein einzelner Schritt, gehen, Kies |
| `step_gravel_run` | 6 | P2 | Ein einzelner Schritt, rennen, Kies |
| `step_concrete_walk` | 6 | P1 | Ein einzelner Schritt, gehen, Beton und Asphalt |
| `step_concrete_run` | 6 | P1 | Ein einzelner Schritt, rennen, Beton und Asphalt |
| `step_wood_walk` | 6 | P2 | Ein einzelner Schritt, gehen, Holzboden |
| `step_wood_run` | 6 | P2 | Ein einzelner Schritt, rennen, Holzboden |
| `step_metal_walk` | 6 | P2 | Ein einzelner Schritt, gehen, Metall, Gitterrost |
| `step_metal_run` | 6 | P2 | Ein einzelner Schritt, rennen, Metall, Gitterrost |
| `step_sand_walk` | 6 | P2 | Ein einzelner Schritt, gehen, Sand |
| `step_sand_run` | 6 | P2 | Ein einzelner Schritt, rennen, Sand |
| `step_snow_walk` | 6 | P2 | Ein einzelner Schritt, gehen, Schnee (Blackpine Forest) |
| `step_snow_run` | 6 | P2 | Ein einzelner Schritt, rennen, Schnee |

## Körper, Loot, Umgebung (`Assets/_Project/Audio/Sfx/Foley/`)

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `player_hurt` | 4 | P1 | Spieler wird getroffen: Schlag und kurzes Ausatmen |
| `body_fall` | 3 | P1 | Gegner fällt um |
| `dodge_roll` | 3 | P1 | Ausweichrolle, Stoff und Boden |
| `heartbeat` | 1 | P2 | Ein Herzschlag bei wenig Leben |
| `crate_open` | 3 | P1 | Kiste oder Schrank aufmachen |
| `loot_rummage` | 4 | P1 | in einer Kiste wühlen |
| `loot_reveal` | 4 | P1 | ein Gegenstand taucht beim Durchsuchen auf: ganz kurzes, leises Kramen (0,2 s) |
| `crate_reveal` | 2 | P2 | Enthüllung einer Kiste im Hub, kleiner schöner Klang |
| `kill_streak` | 2 | P2 | mehrere Gegner hintereinander, kurzer Belohnungston |

## Bedienung (`Assets/_Project/Audio/Sfx/UI/`)

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `ui_tap` | 3 | P1 | jeder Tipp auf Knopf, Karte oder Gegenstand: kleiner runder Plopp (0,1 s), beim Schließen tiefer |
| `loot_rare` | 2 | P1 | blauer Fund beim Durchsuchen: eine weiche Glocke, leise |
| `loot_epic` | 2 | P1 | lila Fund: zwei Glocken aufwärts, leise |
| `loot_legendary` | 2 | P1 | goldener oder einzigartiger Fund: drei Glocken aufwärts |

## Industrial-Map (`Assets/_Project/Audio/Sfx/Foley/`)

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `shift_siren` | 1 | P2 | Werkssirene, langsam hochlaufend, etwa 6 s |
| `train_horn` | 2 | P2 | Lokhupe, tief, zwei Stöße |
| `train_brake` | 1 | P2 | Güterzug bremst, langes Quietschen |
| `press_horn` | 1 | P2 | kurze Warnhupe der Schrottpresse |
| `press_slam` | 2 | P2 | riesige Presse schlägt zu, schweres Metall |
| `press_lever` | 1 | P3 | Hebel umlegen, klack |
| `furnace_bell` | 1 | P2 | Glocke vor dem Hochofen-Abstich, mehrere Schläge |
| `slag_flow` | 1 | P3 | flüssiges Metall fließt, dumpfes Brodeln, läuft im Kreis |
| `steam_hiss` | 2 | P2 | Dampf staut sich, leises Zischen als Warnung |
| `steam_burst` | 3 | P2 | Dampfstoß, laut und kurz |
| `gas_leak` | 1 | P3 | Gas strömt aus, läuft im Kreis |
| `electric_crackle` | 2 | P2 | Trafo knistert, Warnung |
| `electric_zap` | 3 | P2 | Stromschlag, harter Blitz |
| `power_down` | 1 | P2 | Strom fällt aus, Maschinen laufen aus |
| `power_up` | 1 | P3 | Strom kommt zurück, Summen fährt hoch |
| `vault_door` | 1 | P2 | schwere Tresortür rollt auf |
| `door_locked` | 2 | P2 | Klinke rüttelt, die Tür ist abgeschlossen |
| `key_unlock` | 1 | P2 | Schlüssel ins Schloss, dreht, Riegel springt auf (1,7 s) |
| `door_open` | 3 | P2 | Tür geht auf |
| `fort_radio` | 1 | P2 | blechernes Radio in einer Raider-Festung, 12 s, läuft als Schleife |
| `sting_extracted` | 1 | P1 | Raid geschafft: Orchesterschlag mit Wumms (5 s) |
| `sting_start` | 1 | P1 | Actionmusik zum ersten Ladebildschirm nach dem Studio-Logo (13 s, blendet aus) |
| `crane_groan` | 2 | P3 | Kran ächzt |
| `crate_drop` | 2 | P3 | Kiste oder Autowürfel kracht auf den Boden |
| `metal_drip` | 3 | P3 | Tropfen auf Blech |
| `field_fire` | 2 | P2 | Weizenfeld brennt, trockenes Knistern (Harvest Fields) |
| `storm_siren` | 1 | P2 | alte Sirene kündigt den Staubsturm an |
| `storm_gust` | 3 | P2 | harte Windböe mit Sand |
| `combine_start` | 1 | P2 | großer Diesel springt an |
| `combine_engine` | 2 | P2 | Mähdrescher fährt, Motor und Mähwerk |
| `combine_stop` | 1 | P3 | Diesel läuft aus |
| `plane_flyby` | 1 | P2 | Propellerflugzeug fliegt tief vorbei |
| `pivot_start` | 1 | P3 | Pumpe läuft an, Rohre ächzen |
| `sprinkler` | 2 | P3 | Beregnung spritzt, Takt eines Regners |

## Tungelheim Depot (`Assets/_Project/Audio/Sfx/Foley/`)

Wünsche für die Zugkarte. Der Code spielt vorerst die Namen in der rechten Spalte ab (aus der Industrial-Liste). Auch dafür gibt es noch keine Dateien, die Züge sind also stumm. Am wichtigsten sind `furnace_bell` und `train_horn`: Sie warnen vor dem Express.

| Datei | Varianten | Prio | Beschreibung | Ersatz bis dahin |
|---|---|---|---|---|
| `crossing_bell` | 2 | P1 | Läutewerk am Bahnübergang, ein heller Schlag, wird alle 0,9 s gespielt | `furnace_bell` |
| `express_pass` | 2 | P1 | Schnellzug rast vorbei, Druckwelle und Schienenstöße, etwa 4 s | `steam_hiss` im Takt |
| `steam_chuff` | 4 | P1 | ein Auspuffschlag einer Dampflok, kurz, wird im Fahrtakt gespielt | `steam_hiss` |
| `steam_whistle` | 2 | P1 | Dampfpfeife, zwei Töne, heller und älter als die Lokhupe | `train_horn` |
| `wagon_roll` | 3 | P2 | Güterwagen rollt langsam über Schienenstöße, klack-klack | kein Ersatz |
| `flap_board` | 3 | P2 | Fallblatt-Tafel rattert, etwa 0,2 s, wird aneinandergereiht | `press_lever` |
| `coupling_clank` | 3 | P2 | Rangierlok stößt an Wagen, Puffer und Kupplung | `crate_drop` |
| `turntable_turn` | 1 | P2 | Drehscheibe dreht, Motor und Eisen, läuft im Kreis | `crane_groan` |
| `gate_roll` | 2 | P2 | Wagen schießt aus dem Lokschuppen | `train_horn` |
| `ghost_arrival` | 1 | P2 | dunkler Zug kommt an: tiefes Atmen, Dampf, ferne Pfeife, etwa 6 s | `power_down` |
| `derail_crash` | 1 | P2 | Wagen kippen um, Eisen auf Schotter, etwa 3 s | `press_slam` |
| `turret_shot` | 2 | P2 | Geschütz auf dem Panzerzug, dumpf und schwer | `press_slam` |
| `mail_drop` | 2 | P3 | schwerer Stoffsack schlägt auf Schotter | `crate_drop` |

## Blackpine Forest (`Assets/_Project/Audio/Sfx/Foley/`)

Wünsche für die Winterkarte. Fehlt eine Datei, spielt der Code den Namen in der rechten Spalte (`ForestSounds.cs`), die Wölfe haben keinen Ersatz. Auch für die Ersatznamen gibt es noch keine Dateien, bis dahin ist alles stumm. Am wichtigsten sind `ice_crack`, `trap_creak` und `gondola_bell`: Sie warnen den Spieler.

| Datei | Varianten | Prio | Beschreibung | Ersatz bis dahin |
|---|---|---|---|---|
| `ice_crack` | 4 | P1 | Eis knackt unter den Füßen, kurz, hell, mit Nachhall über den See | `electric_crackle` |
| `ice_break` | 2 | P1 | Scholle bricht durch, tiefes Krachen | `press_slam` |
| `ice_splash` | 2 | P1 | Körper fällt ins Eiswasser, Platschen und Luftholen | `sprinkler` |
| `ice_freeze` | 1 | P3 | Wasser friert leise knisternd zu | `steam_hiss` |
| `trap_snap` | 2 | P1 | Bärenfalle schnappt zu, Eisen auf Eisen | `press_lever` |
| `trap_net` | 2 | P2 | Netz fällt, Seile sausen | `grenade_throw` |
| `trap_creak` | 2 | P1 | Seil und Holz ächzen, 0,4 s, kurz vor dem Zuschlagen | `crane_groan` |
| `trap_log` | 2 | P2 | Baumstamm schwingt durch und trifft | `press_slam` |
| `sled_ride` | 2 | P2 | Kufen zischen über Schnee, etwa 1,4 s, wird aneinandergereiht | `storm_gust` |
| `sled_hit` | 2 | P2 | Schlitten fährt jemanden um, dumpf, Schnee | `body_fall` |
| `gondola_bell` | 1 | P1 | Glocke der Talstation, drei Schläge | `furnace_bell` |
| `gondola_run` | 1 | P2 | Seilbahn fährt ein oder ab, Rollen und Motor, etwa 8 s | `crane_groan` |
| `stag_call` | 2 | P2 | Ruf des weißen Hirsches, fern und klar, etwas unwirklich | `loot_reveal` |
| `whiteout_wind` | 3 | P2 | Schneesturm, Böe von etwa 4 s, wird aneinandergereiht | `storm_gust` |
| `blizzard_wind` | 1 | P2 | Schneesturm als Wetter (Blackpine), gleichmäßiger Wind, Schleife | keiner |
| `rain_drizzle` | 1 | P2 | Wetter: Nieselregen, Schleife | keiner |
| `rain_steady` | 1 | P2 | Wetter: Regen, Schleife | keiner |
| `rain_storm` | 1 | P2 | Wetter: Sturmregen, Schleife | keiner |
| `thunder_roll` | 4 | P2 | Wetter: Donner im Sturm, verschieden weit weg | keiner |
| `market_music` | 1 | P2 | Spieluhr des Karussells, etwa 5 s, leicht verstimmt, wird aneinandergereiht | `loot_reveal` |
| `market_lights` | 1 | P2 | Lichterketten gehen an, Schalter und Summen | `power_up` |
| `season_flare` | 1 | P2 | Leuchtkugel steigt zischend auf (auch für die geworfene Falle) | `grenade_throw` |
| `season_horn` | 1 | P2 | Jagdhorn, zwei Töne | `train_horn` |
| `wolf_howl` | 3 | P1 | Wolf heult, fern (auch zu Beginn von Wolf Moon) | nur im Event `storm_siren` |
| `wolf_growl` | 3 | P1 | Wolf knurrt vor dem Sprung, kurz | kein Ersatz |
| `wolf_bite` | 3 | P2 | Biss, schnappende Kiefer | kein Ersatz |
| `wolf_yelp` | 3 | P2 | Wolf jault, wenn er getroffen wird | kein Ersatz |

## Kestrel Quarry (`Assets/_Project/Audio/Sfx/Foley/`)

Wünsche für den Steinbruch (`QuarrySounds.cs`). Ohne Datei bleibt es an der Stelle stumm, einen Ersatz gibt es nicht. Am wichtigsten sind `blast_horn`, `truck_horn` und `rock_crack`: Sie warnen den Spieler. Alles, was über die ganze Karte klingt (Horn, Sirene, Knall), bitte ohne schrille Höhen.

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `blast_horn` | 2 | P1 | Signalhorn vor der Sprengung, ein tiefer Ton von etwa 1 s, kommt dreimal |
| `quarry_siren` | 1 | P2 | Sirene am Mast läuft an und aus, fern, etwa 4 s |
| `quarry_blast` | 3 | P1 | Sprengung im Fels, tiefer Schlag mit langem Hall in der Grube |
| `rubble_fall` | 3 | P1 | Geröll prasselt und kommt zur Ruhe, 2 bis 3 s |
| `blast_plunger` | 2 | P1 | Zündkasten: Griff wird heruntergedrückt, Ratsche und Klick |
| `ropeway_run` | 2 | P2 | Kübel läuft am Seil, Rollen surren, etwa 2,5 s, wird aneinandergereiht |
| `ropeway_dock` | 2 | P2 | Eisenkübel schlägt leicht an, Ein- und Aussteigen |
| `crusher_lever` | 1 | P2 | schwerer Hebel rastet ein |
| `crusher_start` | 1 | P1 | Motor und Band laufen an, 2 s |
| `crusher_run` | 2 | P2 | Brecher und Band laufen, etwa 1,6 s, wird aneinandergereiht |
| `crusher_bite` | 3 | P1 | Backen schlagen zu, Stein und Eisen, kurz (kommt alle 0,8 s, also nicht zu laut) |
| `rock_crack` | 2 | P1 | Felsblock löst sich, Knacken und Knirschen, 0,8 s |
| `rock_roll` | 2 | P1 | Block schlägt auf und rollt aus, etwa 2 s |
| `kestrel_call` | 3 | P2 | Ruf eines Turmfalken, fern |
| `kestrel_cry` | 1 | P2 | Falkenschrei, wenn der Powderman tot ist und die Ohrenschützer ab sind |
| `kestrel_rise` | 2 | P1 | Falke fliegt erschrocken auf, Flügelschlag und kurzer Ruf (Warnzeichen) |
| `lake_drain` | 1 | P2 | See läuft ab, Gurgeln und Sog, etwa 6 s |
| `lake_fill` | 1 | P2 | Wasser strömt zurück, etwa 6 s |
| `truck_horn` | 2 | P1 | Drucklufthorn eines Muldenkippers, lang |
| `truck_engine` | 2 | P2 | großer Diesel fährt vorbei, etwa 4 s |
| `truck_crash` | 1 | P2 | Muldenkipper kippt um, Blech, Steine, Nachhall |
| `shift_whistle` | 1 | P2 | Dampfpfeife der Schicht, zwei Töne |

## Old Tungelheim (`Assets/_Project/Audio/Sfx/Foley/`)

Wünsche für die Altstadt und The Bullnuss. Bis eine Datei da ist, spielt ein vorhandener, ähnlicher Klang. Am wichtigsten sind die mit „Warnzeichen“.

| Datei | Varianten | Prio | Beschreibung |
|---|---|---|---|
| `roof_leap` | 2 | P2 | Absprung vom Dachrand, Stiefel auf Ziegel, kurzer Atemstoß |
| `roof_land` | 3 | P1 | Landung auf Dachziegeln, dumpf, ein, zwei Ziegel klappern |
| `zip_ride` | 2 | P2 | Rolle surrt am Stahlseil, etwa 2 s, wird aneinandergereiht |
| `zip_end` | 1 | P2 | Rolle schlägt am Ende an |
| `awning_bounce` | 2 | P2 | Fall in eine Markise, Stoff spannt und federt |
| `tunnel_stairs` | 2 | P2 | Schritte auf Steintreppe mit Hall, etwa 1 s |
| `town_bell` | 2 | P1 | große Turmglocke, ein Schlag mit langem Nachhall, trägt über die ganze Karte, nicht schrill |
| `pigeons_up` | 2 | P2 | Taubenschwarm fliegt auf |
| `hour_door` | 1 | P1 | schwere Tür mit Uhrwerk rollt auf, Zahnräder und Stein, etwa 2 s |
| `ghost_tram` | 2 | P1 | leere Straßenbahn rast durch den Tunnel, kommt und geht, etwa 4 s (Warnzeichen) |
| `tram_bell` | 2 | P1 | Straßenbahnklingel, zweimal kurz |
| `town_power_on` | 1 | P2 | Strom kommt zurück, Schütz und Summen, etwa 1,5 s |
| `town_power_off` | 1 | P2 | Strom fällt aus, Summen sinkt ab |
| `shutter_roll` | 2 | P2 | Rollladen eines Geschäfts fährt hoch |
| `tram_run` | 2 | P2 | Straßenbahn fährt, etwa 2 s, wird aneinandergereiht |
| `tram_brake` | 1 | P2 | Straßenbahn bremst, Schienenquietschen ohne schrille Höhen |
| `opera_music` | 1 | P2 | altes Orchester vom Band, leicht verzerrt, 1 bis 2 min |
| `curtain_run` | 1 | P2 | Theatervorhang fährt auf, Rollen und schwerer Stoff |
| `stage_lift` | 1 | P2 | Bühnenaufzug fährt hoch, etwa 2 s |
| `float_organ` | 1 | P2 | Jahrmarktsorgel, verstimmt, etwa 10 s, im Kreis |
| `float_roll` | 2 | P1 | Festwagen rollt über Pflaster, etwa 2 s, wird aneinandergereiht (Warnzeichen) |
| `float_crash` | 1 | P2 | Festwagen zerschellt, Holz, Blech, Orgel verstummt |
| `hand_creak` | 1 | P1 | Uhrzeiger löst sich, Metall ächzt hoch oben (Warnzeichen) |
| `hand_impact` | 1 | P1 | tonnenschwerer Zeiger schlägt ins Pflaster |
| `gear_drop` | 3 | P2 | Zahnrad fällt auf Stein und trudelt aus |
| `bullnuss_snort` | 3 | P1 | Stier-Schnauben vor dem Ansturm (Warnzeichen) |
| `bullnuss_rush` | 2 | P1 | schwere Schritte im Lauf, immer schneller |
| `bullnuss_column` | 2 | P1 | er rennt in eine Säule, Stein bricht |
| `bullnuss_wall` | 1 | P2 | er rennt gegen die Wand, dumpf |
| `bullnuss_throw` | 2 | P2 | Eisennuss fliegt los, tiefes Sausen |
| `bullnuss_chain` | 2 | P2 | Kette spannt sich und rasselt |
| `bullnuss_nut` | 2 | P1 | Eisennuss schlägt in den Boden |
| `bullnuss_land` | 2 | P1 | er landet nach dem Sprung, Platten bersten |
| `bullnuss_shell` | 2 | P2 | Walnussschale klappt zu, holzig und hart |
| `bullnuss_shell_break` | 1 | P2 | Schale zerplatzt in Splitter |

## Checkpoint Zero (`Assets/_Project/Audio/Sfx/Foley/`)

Bis die Dateien da sind, spielt das Spiel ähnliche Geräusche.

| Datei | Anzahl | Prio | Beschreibung |
|---|---|---|---|
| `border_siren` | 1 | P1 | Grenzalarm: alte Handsirene, heult hoch und bleibt stehen |
| `border_all_clear` | 1 | P2 | Entwarnung: zwei tiefe Hupentöne |
| `border_gate_fall` | 1 | P1 | schweres Tor rauscht an Ketten herunter und schlägt auf |
| `border_gate_hit` | 2 | P2 | dumpfer Schlag gegen das Stahltor |
| `border_gate_rise` | 1 | P2 | Tor wird hochgekurbelt, Kette rasselt |
| `gate_break` | 1 | P1 | Panzer durchbricht das Tor, Stahl reißt |
| `spotlight_on_you` | 1 | P1 | Suchscheinwerfer rastet auf dich ein, kurzer harter Klack mit Summen |
| `spotlight_break` | 2 | P2 | großes Lampenglas zerspringt |
| `wall_turret_wake` | 1 | P1 | Wandgeschütz fährt aus, Servos |
| `wall_turret_aim` | 1 | P2 | Geschütz zielt, ansteigendes Piepen |
| `wall_gun_mount` | 1 | P2 | du setzt dich ans Geschütz, Verschluss rastet ein |
| `wall_gun_overheat` | 1 | P2 | Lauf zu heiß, Dampf zischt |
| `mine_click` | 1 | P1 | Tretmine klickt unter dem Fuß |
| `luggage_belt` | 1 | P2 | Gepäckband läuft, Schleife |
| `belt_overdrive` | 1 | P2 | Gepäckband dreht durch, Motor jault |
| `bag_throw` | 2 | P2 | Koffer fliegt vom Band |
| `bag_burst` | 3 | P2 | Koffer platzt auf, Kleider und Kleinkram |
| `xray_scan` | 1 | P2 | Röntgengerät summt und piept |
| `rope_raft` | 1 | P2 | Seilfloß wird gezogen, Wasser und Seil |
| `rope_raft_dock` | 1 | P2 | Floß stößt an den Steg |
| `escape_line` | 1 | P2 | Rolle surrt über das Stahlseil |
| `escape_line_end` | 1 | P2 | Rolle schlägt am Ende an |
| `visa_stamp` | 1 | P1 | kräftiger Stempel auf Papier |
| `control_switch` | 1 | P2 | großer Hebelschalter, danach fällt der Strom ab |
| `tank_wake` | 1 | P1 | Panzermotor springt nach Jahren wieder an |
| `tank_run` | 1 | P1 | Panzer fährt, Ketten, Schleife |
| `tank_crush` | 3 | P1 | Panzer walzt ein Auto platt |
| `tank_stop` | 1 | P2 | Panzermotor stirbt ab |
| `balloon_burner` | 2 | P2 | Gasbrenner eines Heißluftballons |
| `ballast_drop` | 2 | P2 | Sandsack fällt aus der Höhe |
| `balloon_land` | 1 | P2 | Korb setzt auf, Hülle fällt zusammen |
| `border_open_voice` | 1 | P2 | Lautsprecherdurchsage, unverständlich, freundlich |
| `border_chime` | 1 | P2 | Gong vor der Durchsage |
| `border_vault` | 1 | P2 | Schranke hebt sich |
| `shed_blast` | 1 | P1 | Schuppen voller Feuerwerk explodiert |
| `rocket_rise` | 3 | P2 | Rakete steigt pfeifend |
| `rocket_burst` | 4 | P1 | Rakete platzt am Himmel, Knistern |
| `rocket_flat` | 2 | P1 | Rakete fliegt flach über den Boden |
| `thunder_strike` | 2 | P1 | Blitz schlägt ganz nah ein |
| `thunder_far` | 3 | P2 | ferner Donner |
| `wire_hum` | 1 | P2 | Zaun steht unter Strom, Brummen |
| `lock_pop` | 1 | P2 | Schloss springt durch den Strom auf |
| `river_boat_run` | 1 | P2 | kleiner Bootsmotor tuckert |
| `paulingo_bottle` | 2 | P1 | Flasche wird angezündet, Lappen fängt Feuer |
| `paulingo_throw` | 2 | P1 | Flasche fliegt, flackernd |
| `paulingo_fire` | 3 | P1 | Flasche zerspringt, Benzin fängt Feuer |
| `paulingo_backfire` | 1 | P1 | Flasche platzt ihm in der Hand |
| `paulingo_phase` | 1 | P1 | Phasenwechsel, große Stichflamme |
| `paulingo_whistle` | 1 | P1 | Pfiff auf zwei Fingern, ruft die Crew |
| `paulingo_petrol` | 1 | P2 | Benzin gluckert aus dem Kanister |
| `paulingo_line` | 1 | P2 | Benzinspur entzündet sich und läuft weiter |
| `paulingo_smoke` | 1 | P2 | Rauchbombe zischt |
| `paulingo_sack` | 2 | P2 | schwerer Geldsack trifft |
| `paulingo_shotgun` | 2 | P1 | abgesägte Schrotflinte |
| `paulingo_ring` | 1 | P2 | Feuerring breitet sich aus |
| `paulingo_burns` | 1 | P2 | er brennt selbst, Schleife |
| `paulingo_hiss` | 1 | P2 | Wasser löscht ihn, Zischen |
| `paulingo_crate` | 1 | P2 | Kiste voller Flaschen klirrt |
| `paulingo_car` | 1 | P1 | Fluchtwagen rast heran |
| `paulingo_horn` | 1 | P1 | Hupe des Fluchtwagens |
| `paulingo_crash` | 1 | P1 | Fluchtwagen kracht |
| `paulingo_splash` | 1 | P2 | Fluchtwagen landet im Fluss |
| `hydrant_burst` | 1 | P1 | Hydrant platzt auf |
| `hydrant_water` | 1 | P2 | Wasserfontäne, Schleife |

## Rust Harbor (`Assets/_Project/Audio/Sfx/Foley/`)

Alle Dateien sind da (`tools/audio/recipes.py`, Quellen in `QUELLEN.md`).

| Datei | Anzahl | Prio | Beschreibung |
|---|---|---|---|
| `boat_start` | 2 | P1 | Boot springt an |
| `boat_engine` | 1 | P1 | Bootsmotor, Schleife |
| `boat_bump` | 3 | P1 | Boot stößt an Holz oder Kai |
| `boat_moor` | 2 | P1 | Boot legt an, Holz und Tau |
| `splash_body` | 3 | P1 | jemand fällt ins Wasser |
| `harpoon_shot` | 3 | P1 | Harpune feuert |
| `harpoon_hit` | 3 | P1 | Harpune trifft |
| `harpoon_load` | 2 | P1 | Harpune wird geladen |
| `water_cannon` | 1 | P1 | Wasserwerfer, Schleife |
| `water_cannon_end` | 2 | P1 | Wasserwerfer läuft aus |
| `net_rope_cut` | 2 | P1 | Seil des Netzes reißt |
| `fish_net_fall` | 2 | P1 | Netz voller Fische fällt |
| `fish_flop` | 4 | P1 | Fisch zappelt am Boden |
| `fish_slap` | 4 | P1 | Fisch klatscht auf |
| `tank_crack` | 3 | P1 | Glas des großen Beckens bekommt Risse |
| `tank_burst` | 1 | P1 | das große Becken birst |
| `tank_flood` | 1 | P1 | das Wasser läuft aus |
| `lighthouse_on` | 1 | P1 | das Licht des Leuchtturms geht an |
| `neon_on` | 2 | P1 | Neonschild springt an |
| `jukebox_song` | 1 | P1 | Lied der Jukebox |
| `karaoke_safe` | 1 | P1 | Tresor der Karaokebar geht auf |
| `barrel_blast` | 3 | P1 | Fass fliegt in die Luft |
| `barge_fire` | 1 | P1 | Feuer auf dem brennenden Kahn, Schleife |
| `barge_blast` | 1 | P1 | der brennende Kahn explodiert |
| `fire_hiss` | 2 | P1 | Feuer wird gelöscht |
| `liner_horn` | 1 | P1 | Horn des Geisterschiffs |
| `liner_bell` | 1 | P1 | Schiffsglocke des Geisterschiffs |
| `liner_gangway` | 1 | P1 | Landgang wird heruntergelassen |
| `liner_waltz` | 1 | P1 | Walzer auf dem Geisterschiff |
| `pilot_boat_run` | 1 | P1 | Lotsenboot fährt |
| `sub_rise` | 1 | P1 | U-Boot taucht auf |
| `spout_run` | 1 | P1 | Wasserhose, Schleife |
| `wave_run` | 1 | P1 | große Welle läuft |
| `whale_song` | 2 | P1 | Wal singt (NOAA-Aufnahme) |
| `whale_breach` | 1 | P1 | Wal springt aus dem Wasser |
| `whale_slap` | 1 | P1 | Wal schlägt auf |
| `bloom_grow` | 2 | P1 | Dschungel wächst über Nacht |
| `bloom_open` | 3 | P1 | große Blüte geht auf |
| `fruit_eat` | 3 | P1 | Obst essen |
| `fruit_spit` | 3 | P1 | Kern ausspucken |
| `peanut_call` | 4 | P1 | Papagei Peanut ruft |
| `peanut_squawk` | 2 | P1 | Papagei Peanut schimpft |
| `gertrude_snap` | 2 | P1 | Gertrude schnappt zu |
| `gertrude_spit` | 2 | P1 | Gertrude spuckt aus |
| `harbor_box_ping` | 3 | P1 | Blech der Container knackt |
| `harbor_buoy_bell` | 3 | P1 | Glocke einer Boje |
| `harbor_fruit_drop` | 3 | P1 | Frucht fällt vom Baum |
| `harbor_gun_mount` | 2 | P1 | an eine Harpune oder einen Werfer treten |
| `harbor_hull_groan` | 3 | P1 | Rumpf ächzt |
| `harbor_jungle_birds` | 5 | P1 | Vögel im Dschungel |
| `harbor_jungle_frogs` | 2 | P1 | Frösche im Dschungel |
| `harbor_karaoke_waits` | 1 | P1 | die Karaokeanlage wartet auf jemanden |
| `harbor_neon_buzz` | 2 | P1 | Neonschild summt |
| `harbor_tank_bubbles` | 2 | P1 | Blasen im Aquarium |
| `harbor_water_lap` | 4 | P1 | Wasser plätschert am Kai |
| `harbor_whale_song` | 2 | P1 | ferner Walgesang |
| `harbor_wreck_moan` | 2 | P1 | Wrack stöhnt im Wind |
| `mungel_bulb_burst` | 3 | P1 | Knolle platzt |
| `mungel_coconut_burst` | 4 | P1 | Kokosnuss zerspringt |
| `mungel_drum` | 4 | P1 | er trommelt sich auf die Brust |
| `mungel_golden_nut` | 2 | P1 | goldene Kokosnuss |
| `mungel_grove_blooms` | 1 | P1 | der Hain blüht auf |
| `mungel_hug` | 2 | P1 | er drückt den Spieler |
| `mungel_land` | 3 | P1 | er landet schwer |
| `mungel_liana_snaps` | 2 | P1 | Liane reißt |
| `mungel_mango` | 2 | P1 | Mango klatscht auf |
| `mungel_monsoon` | 1 | P1 | Monsun, Schleife |
| `mungel_peels` | 2 | P1 | Bananenschalen fliegen |
| `mungel_phase` | 1 | P1 | neue Phase |
| `mungel_pounce` | 2 | P1 | er springt |
| `mungel_roots` | 3 | P1 | Wurzeln brechen aus dem Boden |
| `mungel_slip` | 2 | P1 | jemand rutscht aus |
| `mungel_stampede` | 2 | P1 | er stürmt los |
| `mungel_swing` | 2 | P1 | er schwingt an der Liane |
| `mungel_throw` | 3 | P1 | er wirft |
| `mungel_thunder` | 2 | P1 | Donner im Monsun |
| `mungel_vanish` | 2 | P1 | er verschwindet im Laub |
| `mungel_vine_falls` | 1 | P1 | Ranke fällt |
| `mungel_vine_rises` | 1 | P1 | Ranke steigt auf |
| `mungel_whip` | 3 | P1 | Peitschenhieb mit der Liane |

## Musik (`Assets/_Project/Audio/Music/`)

Läuft im Kreis, das Spiel blendet selbst über. Ohne Gesang. Lautstärke regelt der Spieler unter Einstellungen, „Music“. Fehlt ein Stück, nimmt das Spiel das nächstbeste (Boss → Kampf → Erkunden).

| Datei | Länge | Prio | Wo und wie |
|---|---|---|---|
| `music_base` | 2–3 min, gern 2–3 Stücke | P1 | Im Camp. Warm, ruhig, Akustikgitarre, leichte Percussion, Lagerfeuer nach dem Ende der Welt. Suchwörter: post apocalyptic calm, acoustic campfire, lofi western |
| `music_explore` | 2–4 min, gern 2–3 Stücke | P1 | Im Raid, wenn nichts los ist. Leise, angespannt, viel Raum, wenig Melodie. Suchwörter: dark ambient, tension underscore, survival exploration |
| `music_night` | 2–4 min | P2 | Im Raid bei Nacht. Wie oben, dunkler und kälter. Suchwörter: night drone, horror ambient |
| `music_combat` | 1:30–2:30 | P1 | Sobald Gegner den Spieler angreifen. Treibende Drums, Bass, nicht zu voll, damit man Schüsse hört. Suchwörter: action percussion loop, combat drums, industrial action |
| `music_boss` | 1:30–2:30 | P2 | Bosskampf. Schwerer und größer als der normale Kampf. Suchwörter: boss battle industrial, epic hybrid |

## Hintergrundgeräusche (`Assets/_Project/Audio/Ambience/`)

Laufen leise unter der Musik, 1–3 min lang, ohne auffällige Einzelgeräusche (die würde man beim Wiederholen merken).

| Datei | Prio | Beschreibung |
|---|---|---|
| `amb_camp` | P2 | Lagerfeuer, leichter Wind, fernes Werkeln |
| `amb_day` | P2 | Wind, vereinzelte Vögel und Insekten |
| `amb_night` | P2 | Grillen, Wind, ab und zu eine Eule |
| `amb_industrial` | P2 | Tiefes Brummen, tropfendes Wasser, knarrendes Metall, Wind in leeren Hallen |

