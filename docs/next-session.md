# Übergabe: hier weitermachen

Wird nach jedem fertigen Block aktualisiert, committet und gepusht (Wunsch von Orhan: bei Session-Limit geht nichts verloren).
Start in einer neuen Session: pullen, diese Datei lesen, dann `session-notes.md`.

## Auftrag vom 2026-12-18 (Abend)

- [x] Haken am Player im Inspector: beim Play komplett neues Spiel (Spielstand weg), zum Testen
- [ ] Tutorial-Texte, Pfeile, Ringe dürfen nirgends etwas überlappen (wirklich prüfen)
- [ ] Shop (und andere Kartenlisten) seitlich scrollen wie Clash of Clans, nicht nach unten
- [x] Raid-/Tutorial-Karte: außen dichter Wald (nur Baumkronen) plus unsichtbare Wand
- [x] Kamera im Raid etwas näher
- [x] Raider reagieren nicht, solange sie außerhalb des sichtbaren Bildes sind (Visiere mit mehr Sicht: später)
- [ ] Craften dauert Zeit (9-mm-Standardmunition: 10 Stück in 10 Sekunden)
- [ ] Mehr Waffen, gern auch Sci-Fi

## Später (von Orhan angekündigt, jetzt noch nicht bauen)

- Gebäude upgraden. Dafür Bauarbeiterhäuser: 2 kann man bauen, weitere kosten Kristalle.
- Munitionsarten wie in Escape from Tarkov (grau = Standard, ungewöhnlich, selten: mehr Schaden).
- Visiere, mit denen man weiter sieht.

## Stand (19.12., ca. 1 Uhr)

- Fertig und gepusht: Frisch-Start-Haken, Wald um die Karte, Kamera 5.4, Raider nur im Bild.
- Geschrieben, kompiliert, aber noch **nicht getestet** (WIP-Commit): seitliche Kartenreihen (Shop, Schmiede, Händler, Spind, Look, Skills, Lager) und Crafting mit Zeit (3 Plätze pro Schmiede, Abholen, `CraftJob`).

Als Nächstes:
1. EditMode-Tests laufen lassen, Fenster per Screenshot prüfen.
2. Zeiten und Mengen in den Rezepten setzen (noch überall 10 s; Pistolenmunition soll 10 Stück / 10 s werden, sie steht noch auf 30): RifleAmmo 10 Stück/15 s, SmallPack 20 s, TrailBoots 30 s, FragGrenade 30 s, WorkHelmet 45 s, ScoutPack 45 s, ScrapVest 60 s, DustRevolver 60 s, HaulerPack 2 min, RattlerSmg 3 min, HuntingRifle 5 min, DustlineAr 10 min.
3. Neue Waffen: abgesägte Flinte (mehrere Projektile pro Schuss, neues Feld `pellets`), schwere Pistole, DMR, LMG; Sci-Fi: Laserpistole, Plasmagewehr, Railgun, Tesla-Streuer (neue Munition „Energy Cell“, `AmmoType.Energy`). Modelle: `tools/blender/make_items.py`, Inhalte: `Editor/CombatContentBuilder.cs`.
4. Überlappungs-Prüfung aller Tutorial-Schritte (Camp, Raid, Fenster, Bau-Modus).

## Wichtig beim Testen

- Vor jedem Play-Test den Spielstand sichern und danach zurückspielen: `%USERPROFILE%\AppData\LocalLow\Otigo\Dustline\save.json` und `save.bak`.
- Stolpersteine: siehe `session-notes.md`.
