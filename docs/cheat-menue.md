# Cheat-Menü, Arena und Aufnahme-Modus

Für Tests und für Aufnahmen (YouTube Shorts, Videos). Gibt es **nur im Editor und in Development Builds**. In einem normalen Release-Build erscheint nichts davon.

## Öffnen

| Wo | Wie |
|---|---|
| Editor (Play Mode) | **F1**, oder oben in der Mitte auf den kleinen Knopf **DEV** tippen/klicken |
| Handy (Development Build) | **mit drei Fingern gleichzeitig** auf den Bildschirm tippen, oder auf **DEV** oben in der Mitte |
| Direkt in die Arena (Editor) | Menü **Dustline > Open Arena** (startet den Play Mode selbst) |

Schließen: **X** oben rechts im Menü, F1 oder wieder drei Finger. Solange das Menü offen ist, schießt ein Mausklick ins Menü nicht.

Die alten Inspector-Knöpfe gibt es weiter: im Play Mode in der Hierarchy „Cheat Mode“ auswählen, dann „Give Gems“, „Give Coins“, „Set Hour“.

## Alle Funktionen

| Reiter | Funktion | Was sie tut |
|---|---|---|
| Player | God mode | Spieler nimmt keinen Schaden |
| Player | Infinite ammo | Magazin wird nie leer (gibt einmal Munition, falls keine da ist) |
| Player | No reload | Nachladen geht sofort |
| Player | Infinite grenades | Granaten werden nicht verbraucht (gibt eine, falls keine da ist) |
| Player | One-hit kill | Jeder Treffer des Spielers tötet (auch Bosse) |
| Player | Heal | volle Lebenspunkte |
| Player | Walk (Regler) | Laufgeschwindigkeit x0,5 bis x3 |
| Player | Coins / Crystals | +1k/+10k/+100k Münzen, +100/+1000 Kristalle, auf 0 setzen |
| Player | XP / Lv | XP dazu oder direkt auf Level 5/10/20/30/50 (Level gehen nur nach oben) |
| Player | All traders + buildings max | alle Händler auf höchsten Rang, Storage/Schmieden/Locker auf Level 10 |
| Player | Loadout now | legt ein Loadout an (Waffe, Rüstung, Rucksack) und gibt Munition und Vorräte dazu, nimmt nichts weg |
| Items | Gruppen, Suche, Menge | jedes Item: Waffen, alle Munitionsarten (auch AP/HP/Energie), Granaten, Rüstung, Rucksäcke, Heilung, Tauschwaren. **Give** legt es im Raid in den Rucksack, im Camp ins Storage. **Equip** zieht Waffe/Rüstung/Rucksack sofort an |
| Enemies | Typ, Count, Distance | Gegner vor dem Spieler erzeugen (in Zielrichtung): Scavenger, Raider, Rifleman, Shotgunner, Scrap Warlord, Block Captain, 1 bis 12 Stück, 3 bis 20 m |
| Enemies | As squad / Hunt me | als Trupp mit gemeinsamem Alarm / laufen sofort auf den Spieler zu |
| Enemies | Kill all, Clear loot + bodies | alle Gegner tot / Beute am Boden und Leichen weg |
| World | Hour, Dawn/Day/Dusk/Night | Raid-Uhrzeit setzen (nur im Raid) |
| World | Flashlight | Taschenlampe an/aus |
| World | Speed (Zeitlupe) | Spieltempo x0,1 bis x1 (Zeitlupe für Clips) |
| World | Extract now, To nearest exit, To start point | sofort extrahieren, zum nächsten Ausgang oder zum Startpunkt teleportieren |
| Events | ein Knopf pro Event, Go there | startet jedes Raid-Event sofort oder teleportiert daneben. Liste mit allen Events: [events.md](events.md) |
| Arena | siehe unten | Kampf-Sandbox |
| Record | Clean recording, Show sticks, Hide enemy bars, Hide DEV button | Aufnahme-Modus, siehe unten |
| Record | God + ammo + grenades / All cheats off | Schnell-Setup für einen Kampfclip / alles zurück |

Hinweis: Cheats außerhalb der Arena wirken auf den **echten Spielstand** (gegebene Items, Münzen, Level bleiben). Für Aufnahmen deshalb die Arena nehmen.

## Arena (Kampf-Sandbox)

Reiter **Arena** oder **Dustline > Open Arena**:

1. Map wählen (Valeria Village oder Tungelheim Suburbs).
2. Loadout wählen: Pistol, Rifle + AP, Heavy (LMG + grenades), Rail Gun (energy), Shotgun, Full kit.
3. Gegner wählen: Scavengers, Raiders, Mixed, Bosses, Everything. Dazu „Per wave“, „More each wave“, „Waves (0 = endless)“.
4. Schalter: **Non-stop respawn** (immer gleich viele Gegner am Leben statt Wellen), **Keep map enemies** (die normalen Gegner der Map bleiben), **God mode** (an als Standard), **Night**.
5. **Start arena**. Oben in der Mitte steht Welle, lebende Gegner, Kills. **Restart arena** fängt neu an, **Leave arena** geht zurück ins Camp.

Die Arena läuft auf einer **Kopie des Spielstands**, die nie gespeichert wird. Nach dem Verlassen (oder Extraktion/Tod und „Continue“) ist der echte Spielstand genau wie vorher. Die Loadouts stehen in `Assets/_Project/Scripts/Cheats/LoadoutPresets.cs` (Liste zum Erweitern), die Gegnerliste in `Resources/Cheats/CheatContent.asset` (neue Gegner-Prefabs dort eintragen).

## Sauber aufnehmen

1. Arena starten, im Reiter **Record** „God + ammo + grenades“ drücken.
2. **Clean recording** an: HUD, Minimap, Knöpfe, Gegner-Lebensbalken und der DEV-Knopf werden unsichtbar. Die Steuerung bleibt an derselben Stelle und funktioniert weiter (unsichtbar). Mit **Show sticks** bleiben die zwei Sticks sichtbar.
3. Menü schließen und spielen. Zum Öffnen: F1, drei Finger, oder oben in der Mitte tippen (der DEV-Knopf ist nur unsichtbar).
4. Am Handy mit der Bildschirmaufnahme des Handys aufnehmen. Im Editor: **Dustline > Shorts > Record 15s** oder **Record until stopped** nimmt das Game-Fenster als 9:16-Video auf (Ordner `Recordings/Shorts`).
5. Für Zeitlupe im Reiter **World** den Speed-Regler oder x0,25 / x0,5.

## Development Build fürs Handy

1. **File > Build Profiles**, Plattform Android wählen.
2. Haken bei **Development Build** setzen.
3. Build (oder Build And Run).

Im Development Build ist das Menü da (drei Finger oder DEV). Unity zeigt dort unten rechts ein kleines „Development Build“-Wasserzeichen.

## Vor dem Veröffentlichen

- **Development Build** in den Build Profiles wieder **aus**. Dann gibt es kein Menü, keinen DEV-Knopf und keine Arena: das Menü entsteht nur, wenn `Application.isEditor` oder `Debug.isDebugBuild` gilt, und alle Cheat-Schalter bleiben im Release aus.
- Im Build bleiben nur kleine Reste (die Skripte unter `Scripts/Cheats` und `Resources/Cheats/CheatContent.asset`, das auf Gegner-Prefabs zeigt, die ohnehin im Spiel sind). Sie tun im Release nichts.
