# Nachtleuchten entfernen

Datum: 20.12.2026. Anlass: Orhan findet das Leuchten von Gegnern, Kisten und Beute bei Nacht hässlich ("sieht scheiße aus, soll weg").

## Was wegfällt

- `NightGlow` (Materialkopien mit Emission an Gegnern, Containern und Beute) samt Datei.
- Die Haken dafür: `DayNightCycle.AttachNightGlows`, `DayNightCycle.LootTint`, die beiden `NightGlow.Attach`-Aufrufe in `LootPickup.Spawn` und `LootPickup.SpawnDropped`.
- `NightGlowKind` und `NightGlowStrength` in `NightRules.cs` und der zugehörige Test `GlowStrengthPerKind`.
- `RangedEnemy.Spawned` und `RangedEnemy.AnnounceSpawned`: Der einzige Nutzer war das Nachtleuchten, aufgerufen hat den Haken nie jemand.

## Was bleibt

- Tag-Nacht-Zyklus, dunkle Nacht (`SkyState.Darkness`, `DarknessChanged`).
- Taschenlampe (`PlayerFlashlight`) samt HUD-Knopf.
- Laternen und Feuertonnen (`NightLights.On`).
- Gegner-Sicht bei Nacht (`NightSight`, `RangedEnemy.DetectionScale`).

## Folgen

- Nachts sind Gegner, Container und Beute nur noch über Taschenlampe, Laternen, Feuer und ihre eigenen Farben zu erkennen. Das ist gewollt; wird es zu dunkel, lieber die Nacht etwas heller oder die Lampe stärker machen statt wieder Leuchten einzubauen.
- Das Build-Risiko aus Teil 2 entfällt: Nichts schaltet mehr `_EMISSION` zur Laufzeit ein, also kann URP auch keine benötigte Shader-Variante im Build weglassen.

## Abnahme

- Keine Verweise mehr auf `NightGlow` im Code, alle EditMode-Tests grün, keine Konsolenfehler im Raid bei Nacht.
