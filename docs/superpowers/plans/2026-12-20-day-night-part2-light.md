# Tag-Nacht-Zyklus, Teil 2 (Licht und Hervorhebung): Implementierungsplan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Ziel:** Nachts hat der Spieler eine Taschenlampe, Gegner, Container und Beute leuchten leicht in ihren eigenen Farben, Laternen können nachts angehen, die Lampe verrät den Spieler, und die Nacht wird deutlich dunkler.

**Architektur:** `SkyState` bekommt ein Feld `Darkness` (0 bis 1). `DayNightCycle` gibt es als `Darkness`/`LightsOn`/`DarknessChanged` weiter. Reine Regeln (`NightLights`, `NightSight`, `NightGlowStrength`) sind getestet. `PlayerFlashlight` (Spotlicht am Spieler, Knopf im HUD) und `NightGlow` (Materialkopien mit Emission, nur nachts) hängen sich an diese Schnittstelle. Die Gegner-Erkennung kommt zuletzt über einen Hook, den fc in `RangedEnemy` einbaut.

**Tech Stack:** Unity 6000.7 (URP, Handy-Renderer Forward mit 4 Zusatzlichtern pro Objekt, keine Schatten für Zusatzlichter), C#, NUnit EditMode, UI Toolkit (`HudButton`, `Painter2D`), Unity-CLI.

Spec: `docs/superpowers/specs/2026-12-20-day-night-part2-light-design.md`

## Global Constraints

- Darkness je Keyframe: Day 0, Morning 0, Evening 0,2, Dusk 0,6, Dawn 0,5, Night 1. `LightsOn` ab Darkness 0,5.
- Lampe: Spotlicht, Reichweite 12 m, Kegel 50°, ohne Schatten, keine Batterie. Knopf im Raid-HUD, am PC Taste F. Beim Raid-Start an, wenn `LightsOn`.
- Erkennung: Faktor `Lerp(1, Lampe an ? 1,5 : 0,7, Darkness)` auf die Sichtweite der Gegner. Tagsüber 1.
- Leuchtstärken bei voller Dunkelheit: Beute 0,6 (getönt in Seltenheitsfarbe), Container 0,3, Gegner 0,2 (nach Abstimmung 0,3, siehe Nachtrag im Spec). Bei Darkness 0 kein Leuchten und keine Materialkopie.
- Geteilte Materialien werden nie verändert, nur eigene Kopien.
- Dunklere Nacht: Mond etwa halb so hell (0,45 → etwa 0,22), Ambient etwa halbiert. Endwerte nach Augenmaß im Play Mode (Task 7).
- Post-Processing bleibt in Raids aus. Keine neuen Sounds.
- Tag-Anker (13:00) bleibt unverändert (`DayAnchorKeepsTodaysSceneLook` muss grün bleiben).
- Klassen mit veränderlichen statischen Feldern brauchen `[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]`.
- Code und In-Game-Text englisch, Dokumente deutsch. Runtime im Namespace `Dustline.Raid`, Tests in `Dustline.Tests`.
- Ein Commit pro Task, **nicht pushen**. Trailer: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **Nur eigene Dateien stagen** (`git add <Pfad>`, nie `git add .`, `-A`, `commit -a`). fc arbeitet parallel im selben Baum und Editor.
- **Absprache mit fc:** `RangedEnemy.cs` und der Gegner-Spawn gehören bis zu fcs Meldung "RangedEnemy free" fc. `LootPickup.cs` gehört diesem Plan. `SuburbsLife.cs` gehört fc (fc schließt die Laternen selbst an `LightsOn` an, sobald Task 2 committet ist).

## Dateistruktur

| Datei | Aktion | Aufgabe |
|---|---|---|
| `Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs` | ändern | Feld `Darkness`, Werte je Keyframe, später dunklere Nacht |
| `Assets/_Project/Scripts/Raid/DayNight/NightRules.cs` | neu | `NightGlowKind`, `NightLights`, `NightSight`, `NightGlowStrength` (rein) |
| `Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs` | ändern | `Darkness`, `LightsOn`, `CurrentDarkness`, Event `DarknessChanged`, `NightGlow` anhängen |
| `Assets/_Project/Scripts/Raid/DayNight/PlayerFlashlight.cs` | neu | Spotlicht am Spieler |
| `Assets/_Project/Scripts/Raid/DayNight/NightGlow.cs` | neu | Materialkopien mit Emission |
| `Assets/_Project/Scripts/UI/Hub/HudParts.cs` | ändern | `HudIcon.Flashlight` und Zeichnung |
| `Assets/_Project/Scripts/UI/Hub/RaidHud.cs` | ändern | Lampen-Knopf, Taste F |
| `Assets/_Project/Scripts/Loot/LootPickup.cs` | ändern | `NightGlow` an gespawnte Beute |
| `Assets/_Project/Tests/EditMode/DarknessTests.cs` | neu | Tests Darkness |
| `Assets/_Project/Tests/EditMode/NightRulesTests.cs` | neu | Tests Regeln |
| `Assets/_Project/Scripts/Enemies/RangedEnemy.cs` (fc) | nach fc | Erkennungsfaktor, Spawn-Event (Task 6) |
| `docs/next-session.md` | ändern | Übergabe |

## Test-Kommandos

- Kompilieren: `~/.unity/bin/unity recompile`, dann `~/.unity/bin/unity status` (bereit, nicht kompilierend).
- EditMode-Tests: `~/.unity/bin/unity command test run --mode editor`. Ausgabe mit `grep` filtern (Klassenname, `Failed`, Anzahl `Passed`).
- Läuft fc gerade im Play Mode, schlagen EditMode-Läufe fehl: warten und erneut versuchen. Compile-Fehler aus fremden Dateien nicht anfassen, sondern melden.
- Ausgangslage: alle Tests grün (etwa 352, fc fügt laufend Tests hinzu, genaue Zahl vor dem Start notieren).

---

### Task 1: `SkyState.Darkness`

**Files:**
- Modify: `Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs`
- Test: `Assets/_Project/Tests/EditMode/DarknessTests.cs`

**Interfaces:**
- Produces: `public float Darkness` in `SkyState` (interpoliert in `SkyState.Lerp`), `SkyKeyframes.Evaluate(hour).Darkness`.

- [ ] **Step 1: Failing test**

`Assets/_Project/Tests/EditMode/DarknessTests.cs`:
```csharp
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class DarknessTests
    {
        [TestCase(13f, 0f)]
        [TestCase(7.5f, 0f)]
        [TestCase(19f, 0.2f)]
        [TestCase(20.5f, 0.6f)]
        [TestCase(22f, 1f)]
        [TestCase(23f, 1f)]
        [TestCase(2f, 1f)]
        [TestCase(4f, 1f)]
        [TestCase(5f, 0.5f)]
        public void DarknessAtTheKeyHours(float hour, float expected)
        {
            Assert.AreEqual(expected, SkyKeyframes.Evaluate(hour).Darkness, 1e-4f);
        }

        [Test]
        public void DarknessStaysBetweenZeroAndOne()
        {
            for (int minute = 0; minute < 24 * 60; minute++)
            {
                float d = SkyKeyframes.Evaluate(minute / 60f).Darkness;
                Assert.GreaterOrEqual(d, 0f, $"minute {minute}");
                Assert.LessOrEqual(d, 1f, $"minute {minute}");
            }
        }

        [Test]
        public void DarknessNeverJumpsBetweenNeighbouringMinutes()
        {
            float previous = SkyKeyframes.Evaluate(0f).Darkness;
            for (int minute = 1; minute <= 24 * 60; minute++)
            {
                float d = SkyKeyframes.Evaluate(minute / 60f).Darkness;
                Assert.Less(Mathf.Abs(d - previous), 0.02f, $"minute {minute}");
                previous = d;
            }
        }
    }
}
```

- [ ] **Step 2: Rot prüfen**

Run: `~/.unity/bin/unity recompile`, `~/.unity/bin/unity status`.
Expected: Compile-Fehler `CS1061: 'SkyState' does not contain a definition for 'Darkness'`.

- [ ] **Step 3: Implementierung**

In `SkyKeyframes.cs`:

a) In `SkyState` nach `public float Temperature;` einfügen:
```csharp
        // 0 by day, 1 at full night: how dark it is, for everything that reacts to the night (lights, glow, enemy sight)
        public float Darkness;
```
b) In `SkyState.Lerp` nach der Zeile `Temperature = Mathf.Lerp(a.Temperature, b.Temperature, t)` ein Komma anhängen und darunter einfügen:
```csharp
            Darkness = Mathf.Lerp(a.Darkness, b.Darkness, t)
```
c) `Make` bekommt einen letzten Parameter `float darkness` und setzt `Darkness = darkness` (Komma hinter `Temperature = temperature` ergänzen):
```csharp
        static SkyState Make(Color sun, float intensity, float pitch, float shadow, Color sky, Color equator, Color ground,
            float exposure, float temperature, float darkness) => new SkyState
        {
            SunColor = sun,
            SunIntensity = intensity,
            SunPitch = pitch,
            ShadowStrength = shadow,
            AmbientSky = sky,
            AmbientEquator = equator,
            AmbientGround = ground,
            Exposure = exposure,
            Temperature = temperature,
            Darkness = darkness
        };
```
d) Jeder der sechs `Make(...)`-Aufrufe bekommt das letzte Argument (die übrigen Werte bleiben unverändert): `Day` → `, 0f`, `Night` → `, 1f`, `Dawn` → `, 0.5f`, `Morning` → `, 0f`, `Evening` → `, 0.2f`, `Dusk` → `, 0.6f`. Beispiel `Day`:
```csharp
            -0.1f, 8f, 0f);
```

- [ ] **Step 4: Grün prüfen**

Run: `~/.unity/bin/unity recompile`, warten, `~/.unity/bin/unity command test run --mode editor`.
Expected: 11 neue `DarknessTests` grün, alle `SkyKeyframesTests` weiter grün, 0 Fehler.

- [ ] **Step 5: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs Assets/_Project/Tests/EditMode/DarknessTests.cs Assets/_Project/Tests/EditMode/DarknessTests.cs.meta
git commit -m "$(cat <<'EOF'
feat: darkness value in the sky keyframes

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: Reine Nacht-Regeln und die Schnittstelle in `DayNightCycle`

**Files:**
- Create: `Assets/_Project/Scripts/Raid/DayNight/NightRules.cs`
- Modify: `Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs`
- Test: `Assets/_Project/Tests/EditMode/NightRulesTests.cs`

**Interfaces:**
- Consumes: `SkyKeyframes.Evaluate(hour).Darkness` (Task 1).
- Produces:
  - `public enum NightGlowKind { Loot, Container, Enemy }`
  - `NightLights.Threshold = 0.5f`, `bool NightLights.On(float darkness)`
  - `float NightSight.Scale(float darkness, bool flashlightOn)`, Konstanten `WithLamp = 1.5f`, `WithoutLamp = 0.7f`
  - `float NightGlowStrength.For(NightGlowKind kind, float darkness)`
  - `DayNightCycle.Darkness` (float), `DayNightCycle.LightsOn` (bool), `static float DayNightCycle.CurrentDarkness` (0 ohne Zyklus), `static event System.Action<float> DayNightCycle.DarknessChanged` (feuert bei jeder Übernahme eines Zustands mit dem neuen Darkness-Wert)

- [ ] **Step 1: Failing test**

`Assets/_Project/Tests/EditMode/NightRulesTests.cs`:
```csharp
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class NightRulesTests
    {
        [TestCase(0f, false)]
        [TestCase(0.49f, false)]
        [TestCase(0.5f, true)]
        [TestCase(1f, true)]
        public void LightsGoOnFromHalfDarkness(float darkness, bool on)
        {
            Assert.AreEqual(on, NightLights.On(darkness));
        }

        [TestCase(0f, true, 1f)]
        [TestCase(0f, false, 1f)]
        [TestCase(1f, true, 1.5f)]
        [TestCase(1f, false, 0.7f)]
        [TestCase(0.5f, true, 1.25f)]
        [TestCase(0.5f, false, 0.85f)]
        [TestCase(2f, true, 1.5f)]
        [TestCase(-1f, false, 1f)]
        public void SightScaleFollowsDarknessAndLamp(float darkness, bool lamp, float expected)
        {
            Assert.AreEqual(expected, NightSight.Scale(darkness, lamp), 1e-4f);
        }

        [TestCase(NightGlowKind.Loot, 1f, 0.6f)]
        [TestCase(NightGlowKind.Container, 1f, 0.3f)]
        [TestCase(NightGlowKind.Enemy, 1f, 0.2f)]
        [TestCase(NightGlowKind.Loot, 0.5f, 0.3f)]
        [TestCase(NightGlowKind.Enemy, 0f, 0f)]
        [TestCase(NightGlowKind.Container, 3f, 0.3f)]
        public void GlowStrengthPerKind(NightGlowKind kind, float darkness, float expected)
        {
            Assert.AreEqual(expected, NightGlowStrength.For(kind, darkness), 1e-4f);
        }
    }
}
```

- [ ] **Step 2: Rot prüfen**

Run: `~/.unity/bin/unity recompile`, `~/.unity/bin/unity status`.
Expected: Compile-Fehler `CS0246 ... 'NightLights' could not be found`.

- [ ] **Step 3: `NightRules.cs`**

```csharp
using UnityEngine;

namespace Dustline.Raid
{
    public enum NightGlowKind
    {
        Loot,
        Container,
        Enemy
    }

    // When lamps and fire lights are on.
    public static class NightLights
    {
        public const float Threshold = 0.5f;

        public static bool On(float darkness) => darkness >= Threshold;
    }

    // How far enemies see the player at night: farther with the flashlight on, shorter without it. 1 by day.
    public static class NightSight
    {
        public const float WithLamp = 1.5f;
        public const float WithoutLamp = 0.7f;

        public static float Scale(float darkness, bool flashlightOn) =>
            Mathf.Lerp(1f, flashlightOn ? WithLamp : WithoutLamp, Mathf.Clamp01(darkness));
    }

    // How strongly things glow at night, at full darkness: loot most, then containers, enemies least.
    public static class NightGlowStrength
    {
        public const float Loot = 0.6f;
        public const float Container = 0.3f;
        public const float Enemy = 0.2f;

        public static float For(NightGlowKind kind, float darkness)
        {
            float full = kind == NightGlowKind.Loot ? Loot : kind == NightGlowKind.Container ? Container : Enemy;
            return full * Mathf.Clamp01(darkness);
        }
    }
}
```

- [ ] **Step 4: Schnittstelle in `DayNightCycle.cs`**

a) Unter `public float Hour => clock.Hour;` einfügen:
```csharp
        // 0 by day, 1 at full night. Computed from the clock, so it is valid from Awake on.
        public float Darkness => SkyKeyframes.Evaluate(clock.Hour).Darkness;
        public bool LightsOn => NightLights.On(Darkness);

        // Darkness of the running raid; 0 where there is no cycle (camp, boot).
        public static float CurrentDarkness => Instance != null ? Instance.Darkness : 0f;

        // Fires about once per game minute with the new darkness (lamps, fire lights, night glow listen to it).
        public static event System.Action<float> DarknessChanged;
```
b) In `Apply` als letzte Zeile (nach dem `balance`-Block) einfügen:
```csharp

            DarknessChanged?.Invoke(s.Darkness);
```

- [ ] **Step 5: Grün prüfen**

Run: `~/.unity/bin/unity recompile`, warten, `~/.unity/bin/unity command test run --mode editor`.
Expected: 18 neue `NightRulesTests` grün, alles andere grün.

- [ ] **Step 6: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/NightRules.cs Assets/_Project/Scripts/Raid/DayNight/NightRules.cs.meta \
        Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs \
        Assets/_Project/Tests/EditMode/NightRulesTests.cs Assets/_Project/Tests/EditMode/NightRulesTests.cs.meta
git commit -m "$(cat <<'EOF'
feat: night rules and the darkness API of the day-night cycle

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
EOF
)"
```

- [ ] **Step 7 (Controller, nicht der Implementer):** fc Bescheid geben, dass `DayNightCycle.LightsOn`, `DayNightCycle.CurrentDarkness` und `DayNightCycle.DarknessChanged` committet sind (mit Commit-SHA), damit fc die Laternen in `SuburbsLife` anschließen kann.

---

### Task 3: `PlayerFlashlight` und Lampen-Knopf im HUD

**Files:**
- Create: `Assets/_Project/Scripts/Raid/DayNight/PlayerFlashlight.cs`
- Modify: `Assets/_Project/Scripts/UI/Hub/HudParts.cs` (Enum `HudIcon`, `HudButton.Draw`)
- Modify: `Assets/_Project/Scripts/UI/Hub/RaidHud.cs` (Konstruktor, Update-Schleife)

**Interfaces:**
- Consumes: `NightLights.On`, `DayNightCycle.CurrentDarkness` (Task 2).
- Produces: `PlayerFlashlight` mit `static PlayerFlashlight Instance`, `static bool IsOn`, `bool On`, `void Toggle()`, `void Set(bool on)`, Konstanten `Range = 12f`, `Angle = 50f`. `HudIcon.Flashlight`.

Kein EditMode-Test (Szenenobjekte, UI). Die Auto-an-Regel ist `NightLights.On` aus Task 2 und dort getestet. Sichtprüfung in Task 7.

- [ ] **Step 1: `PlayerFlashlight.cs`**

```csharp
using UnityEngine;

namespace Dustline.Raid
{
    // The player's flashlight: a spot light at chest height, pointing where the player faces and a little down.
    // Toggled from the raid HUD (or F). Switches itself on at the start of a raid when it is dark. No shadows (mobile
    // has none for extra lights), no battery.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlayerFlashlight : MonoBehaviour
    {
        public const float Range = 12f;
        public const float Angle = 50f;

        public static PlayerFlashlight Instance { get; private set; }
        public static bool IsOn => Instance != null && Instance.On;

        public bool On => beam != null && beam.enabled;

        Light beam;

        void Awake()
        {
            Instance = this;

            var go = new GameObject("Flashlight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.4f, 0.3f);
            go.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);

            beam = go.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = Range;
            beam.spotAngle = Angle;
            beam.innerSpotAngle = Angle * 0.6f;
            beam.intensity = 3f;
            beam.color = new Color(1f, 0.95f, 0.85f);
            beam.shadows = LightShadows.None;
            beam.enabled = false;
        }

        void Start() => Set(NightLights.On(DayNightCycle.CurrentDarkness));

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Toggle() => Set(!On);

        public void Set(bool on)
        {
            if (beam != null)
                beam.enabled = on;
        }
    }
}
```

- [ ] **Step 2: Symbol im HUD**

In `HudParts.cs` im Enum `HudIcon` nach `Heal` ein Komma und `Flashlight` ergänzen:
```csharp
        Heal,
        Flashlight
```
In `HudButton.Draw`, im `switch (icon)`, direkt nach dem Ende des Falls `case HudIcon.Heal:` (nach dessen `break;`) einfügen:
```csharp
                case HudIcon.Flashlight:
                    // body
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-28f, -8f) * u);
                    p.LineTo(c + new Vector2(-4f, -8f) * u);
                    p.LineTo(c + new Vector2(-4f, 8f) * u);
                    p.LineTo(c + new Vector2(-28f, 8f) * u);
                    p.ClosePath();
                    p.Fill();
                    // head
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-4f, -12f) * u);
                    p.LineTo(c + new Vector2(6f, -17f) * u);
                    p.LineTo(c + new Vector2(6f, 17f) * u);
                    p.LineTo(c + new Vector2(-4f, 12f) * u);
                    p.ClosePath();
                    p.Fill();
                    // rays
                    p.lineWidth = 6f * u;
                    for (int i = -1; i <= 1; i++)
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(13f, i * 9f) * u);
                        p.LineTo(c + new Vector2(28f, i * 17f) * u);
                        p.Stroke();
                    }

                    break;
```

- [ ] **Step 3: Knopf und Taste in `RaidHud.cs`**

Vorher prüfen, dass F nicht schon belegt ist: `grep -rn "fKey" Assets/_Project/Scripts`. Ist F belegt, STOPP und als NEEDS_CONTEXT melden.

a) Unter `readonly PlayerHealer healer;` einfügen:
```csharp
        readonly HudButton flashlightButton;
        readonly Dustline.Raid.PlayerFlashlight flashlight;
```
b) Direkt nach `healer.Init(health, inventory);` einfügen:
```csharp
            flashlight = health.GetComponent<Dustline.Raid.PlayerFlashlight>();
            if (flashlight == null)
                flashlight = health.gameObject.AddComponent<Dustline.Raid.PlayerFlashlight>();
```
c) Direkt nach `Place(reloadButton, 180f, 340f);` einfügen:
```csharp
            // above the reload button, under the backpack; the position is checked in the play test
            flashlightButton = new HudButton(HudIcon.Flashlight, 112f, new Color(1f, 0.92f, 0.6f), () => flashlight.Toggle());
            Place(flashlightButton, 190f, 490f);
```
d) In der Update-Methode direkt nach der Zeile mit `Heal();` (Taste H) einfügen:
```csharp
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame && !windowOpen && manager.Result == null)
                flashlight.Toggle();
            flashlightButton.style.opacity = flashlight.On ? 1f : 0.5f;
```

- [ ] **Step 4: Kompilieren und Tests**

Run: `~/.unity/bin/unity recompile`, warten, `~/.unity/bin/unity command test run --mode editor`.
Expected: keine Compile-Fehler, keine neuen Warnungen aus diesen Dateien, alle Tests grün.

- [ ] **Step 5: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/PlayerFlashlight.cs Assets/_Project/Scripts/Raid/DayNight/PlayerFlashlight.cs.meta \
        Assets/_Project/Scripts/UI/Hub/HudParts.cs Assets/_Project/Scripts/UI/Hub/RaidHud.cs
git commit -m "$(cat <<'EOF'
feat: flashlight for the player with a HUD button and the F key

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: `NightGlow`

**Files:**
- Create: `Assets/_Project/Scripts/Raid/DayNight/NightGlow.cs`
- Modify: `Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs` (an Container, Beute und Gegner in der Szene anhängen)
- Modify: `Assets/_Project/Scripts/Loot/LootPickup.cs` (an gespawnte Beute anhängen)

**Interfaces:**
- Consumes: `NightGlowKind`, `NightGlowStrength.For`, `DayNightCycle.CurrentDarkness`, `DayNightCycle.DarknessChanged` (Task 2). `RarityColors.Get(Rarity)` und `ItemDefinition.Rarity` (Namespace `Dustline.Loot`). `LootPickup.Item`.
- Produces: `public static NightGlow NightGlow.Attach(GameObject target, NightGlowKind kind, Color tint)` (legt die Komponente an oder nutzt eine vorhandene).

Kein EditMode-Test (Materialien an Szenenobjekten). Die Stärke-Regel ist in Task 2 getestet. Sichtprüfung in Task 7.

- [ ] **Step 1: `NightGlow.cs`**

```csharp
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Makes an enemy, container or loot item glow faintly in its own colours at night, so it can be found in the dark.
    // Works on its own copies of the materials (shared materials such as the Suburbs palette are never touched), and
    // only while it is dark: by day the renderers get their shared materials back and the copies are freed.
    // Updates when the darkness changes (about once per game minute), not every frame.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class NightGlow : MonoBehaviour
    {
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly HashSet<Shader> warned = new HashSet<Shader>();

        NightGlowKind kind;
        Color tint = Color.white;
        // our copy -> the shared material it was made from
        readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
        readonly List<Renderer> renderers = new List<Renderer>();

        public static NightGlow Attach(GameObject target, NightGlowKind kind, Color tint)
        {
            NightGlow glow = target.GetComponent<NightGlow>();
            if (glow == null)
                glow = target.AddComponent<NightGlow>();
            glow.kind = kind;
            glow.tint = tint;
            glow.Refresh(DayNightCycle.CurrentDarkness);
            return glow;
        }

        void OnEnable() => DayNightCycle.DarknessChanged += Refresh;

        void OnDisable() => DayNightCycle.DarknessChanged -= Refresh;

        void OnDestroy()
        {
            foreach (Material copy in copies.Keys)
                Destroy(copy);
            copies.Clear();
        }

        void Refresh(float darkness)
        {
            float strength = NightGlowStrength.For(kind, darkness);
            // collected every time: loot swaps its placeholder for a model, characters get baked, both after Attach
            GetComponentsInChildren(renderers);
            foreach (Renderer r in renderers)
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer)
                    continue;

                Material[] slots = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    Material m = slots[i];
                    if (m == null)
                        continue;

                    bool ours = copies.TryGetValue(m, out Material shared);
                    if (strength <= 0.001f)
                    {
                        // day: back to the shared material, free the copy
                        if (ours)
                        {
                            slots[i] = shared;
                            copies.Remove(m);
                            Destroy(m);
                            changed = true;
                        }

                        continue;
                    }

                    if (!ours)
                    {
                        if (!m.HasProperty(EmissionColorId))
                        {
                            Warn(m);
                            continue;
                        }

                        var copy = new Material(m) { name = m.name + " (Night Glow)" };
                        copies[copy] = m;
                        slots[i] = copy;
                        m = copy;
                        changed = true;
                    }

                    SetEmission(m, strength);
                }

                if (changed)
                    r.sharedMaterials = slots;
            }
        }

        // glows in its own colours: the base texture doubles as the emission map
        void SetEmission(Material m, float strength)
        {
            Texture baseMap = m.HasProperty(BaseMapId) ? m.GetTexture(BaseMapId) : null;
            Color baseColor = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (baseMap != null && m.HasProperty(EmissionMapId))
                m.SetTexture(EmissionMapId, baseMap);
            m.SetColor(EmissionColorId, tint * baseColor * strength);
        }

        static void Warn(Material m)
        {
            if (m.shader != null && warned.Add(m.shader))
                Debug.LogWarning($"Night Glow: shader {m.shader.name} has no emission, skipped.");
        }
    }
}
```

- [ ] **Step 2: Anhängen in `DayNightCycle.cs`**

Vorher die Namespaces prüfen: `grep -n "^namespace\|class LootContainer\|class LootPickup\|class RangedEnemy\|class RarityColors\|Rarity Rarity" Assets/_Project/Scripts/Loot/*.cs Assets/_Project/Scripts/Enemies/RangedEnemy.cs`. Erwartet: `Dustline.Loot` für `LootContainer`, `LootPickup`, `RarityColors`, und `ItemDefinition` hat eine öffentliche `Rarity`. `RangedEnemy` liegt in `Dustline.Enemies`. Weicht etwas ab, die Namen unten entsprechend anpassen und im Bericht nennen. `RangedEnemy.cs` selbst wird **nicht** geändert.

a) In `Start()` direkt vor `Apply(true);` einfügen:
```csharp
            AttachNightGlows();
```
b) Unter der Methode `FindSun()` einfügen:
```csharp
        // Everything already in the scene that should glow at night. Loot dropped later attaches itself (LootPickup),
        // enemies that appear later come through the RangedEnemy spawn hook (added once fc frees RangedEnemy).
        static void AttachNightGlows()
        {
            foreach (Dustline.Loot.LootContainer container in FindObjectsByType<Dustline.Loot.LootContainer>())
                NightGlow.Attach(container.gameObject, NightGlowKind.Container, Color.white);
            foreach (Dustline.Loot.LootPickup pickup in FindObjectsByType<Dustline.Loot.LootPickup>())
                NightGlow.Attach(pickup.gameObject, NightGlowKind.Loot, LootTint(pickup));
            foreach (Dustline.Enemies.RangedEnemy enemy in FindObjectsByType<Dustline.Enemies.RangedEnemy>())
                NightGlow.Attach(enemy.gameObject, NightGlowKind.Enemy, Color.white);
        }

        public static Color LootTint(Dustline.Loot.LootPickup pickup) =>
            pickup.Item != null ? Dustline.Loot.RarityColors.Get(pickup.Item.Rarity) : Color.white;
```

- [ ] **Step 3: Gespawnte Beute in `LootPickup.cs`**

In `LootPickup.Spawn(...)` direkt vor `return pickup;` und in `LootPickup.SpawnDropped(...)` direkt vor dessen `return pickup;` jeweils einfügen:
```csharp
            Dustline.Raid.NightGlow.Attach(pickup.gameObject, Dustline.Raid.NightGlowKind.Loot,
                Dustline.Raid.DayNightCycle.LootTint(pickup));
```
Gibt es in `LootPickup.cs` weitere öffentliche Spawn-Methoden, dort ebenso und im Bericht nennen.

- [ ] **Step 4: Kompilieren und Tests**

Run: `~/.unity/bin/unity recompile`, warten, `~/.unity/bin/unity command test run --mode editor`.
Expected: keine Compile-Fehler, keine neuen Warnungen aus diesen Dateien, alle Tests grün.

- [ ] **Step 5: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/NightGlow.cs Assets/_Project/Scripts/Raid/DayNight/NightGlow.cs.meta \
        Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs Assets/_Project/Scripts/Loot/LootPickup.cs
git commit -m "$(cat <<'EOF'
feat: enemies, containers and loot glow faintly at night

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 5: Dunklere Nacht (Startwerte)

**Files:**
- Modify: `Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs` (nur der `Night`-Keyframe)

- [ ] **Step 1: Werte**

Den `Night`-Keyframe ersetzen durch (Mond halb so hell, Ambient halbiert, übrige Werte gleich):
```csharp
        public static readonly SkyState Night = Make(
            new Color(0.50f, 0.55f, 0.95f), 0.22f, 40f, 0.6f,
            new Color(0.065f, 0.075f, 0.145f), new Color(0.05f, 0.055f, 0.105f), new Color(0.025f, 0.025f, 0.045f),
            0.2f, -18f, 1f);
```

- [ ] **Step 2: Tests**

Run: `~/.unity/bin/unity recompile`, warten, `~/.unity/bin/unity command test run --mode editor`.
Expected: alles grün. Insbesondere `NeighbouringMinutesNeverJump` (der steilste Abschnitt Nacht → Morgengrauen bleibt unter 0,02 pro Minute) und `DayAnchorKeepsTodaysSceneLook`.

- [ ] **Step 3: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs
git commit -m "$(cat <<'EOF'
feat: darker night now that there is a flashlight

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 6: Gegner-Erkennung und spätere Gegner (erst nach "RangedEnemy free" von fc)

**Files:**
- Modify: die Stelle, die fc nennt (`RangedEnemy.cs` oder `DayNightCycle.cs`)
- Modify: `Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs`

**Voraussetzung:** fc hat "RangedEnemy free" mit Datei und Zeile für zwei Hooks geschickt. Vorher nicht beginnen. Der Controller trägt fcs Angaben in den Task-Brief ein.

**Interfaces:**
- Consumes: `NightSight.Scale`, `DayNightCycle.CurrentDarkness`, `PlayerFlashlight.IsOn`, `NightGlow.Attach`, fcs Hooks.

- [ ] **Step 1: Erkennungsfaktor**

Variante A (fc hat ein statisches Feld `public static System.Func<float> DetectionScale` auf `RangedEnemy`): In `DayNightCycle.Awake()` nach `clock = ...` einfügen:
```csharp
            Dustline.Enemies.RangedEnemy.DetectionScale = NightDetectionScale;
```
In `OnDestroy()` innerhalb von `if (Instance == this)` ergänzen:
```csharp
                Dustline.Enemies.RangedEnemy.DetectionScale = () => 1f;
```
Neue Methode in `DayNightCycle`:
```csharp
        static float NightDetectionScale() => NightSight.Scale(CurrentDarkness, PlayerFlashlight.IsOn);
```
Variante B (fc hat eine Methode `EffectiveDetectionRange()` in `RangedEnemy`): darin den Rückgabewert mit `Dustline.Raid.NightSight.Scale(Dustline.Raid.DayNightCycle.CurrentDarkness, Dustline.Raid.PlayerFlashlight.IsOn)` multiplizieren, sonst nichts in der Datei ändern.

- [ ] **Step 2: Gegner, die später erscheinen**

Hat fc ein statisches Event `RangedEnemy.Spawned` (Typ `System.Action<RangedEnemy>`) gebaut: In `DayNightCycle.Awake()` `Dustline.Enemies.RangedEnemy.Spawned += OnEnemySpawned;`, in `OnDestroy()` `Dustline.Enemies.RangedEnemy.Spawned -= OnEnemySpawned;` und:
```csharp
        static void OnEnemySpawned(Dustline.Enemies.RangedEnemy enemy) =>
            NightGlow.Attach(enemy.gameObject, NightGlowKind.Enemy, Color.white);
```
Gibt es kein solches Event, entfällt Step 2. Im Bericht vermerken.

- [ ] **Step 3: Kompilieren, Tests, Commit**

Run: `~/.unity/bin/unity recompile`, warten, `~/.unity/bin/unity command test run --mode editor`. Alles grün.
```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs   # und RangedEnemy.cs nur bei Variante B
git commit -m "$(cat <<'EOF'
feat: enemies see farther at night when the flashlight is on

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 7: Play-Mode-Abstimmung und Abnahme

**Files:** nur bei Bedarf Zahlen in `SkyKeyframes.cs` (Night, Dusk, Dawn), `PlayerFlashlight.cs` (Intensität, Winkel, Position), `NightRules.cs` (Leuchtstärken) und die Knopf-Position in `RaidHud.cs`.

Vorher: Orhan fragen und fc um den Editor bitten. Ablauf wie bei Teil 1: echter Ablauf Boot → Camp → Raid (nicht `Raid.unity` als erste Szene), Spielstand vorher sichern und danach byte-identisch zurückspielen, keine Szene speichern, kein Builder.

- [ ] **Step 1:** Valeria, Night, dieselben Ziele wie bei der Nacht-Prüfung (Gegner, Seesack, Waffenkoffer, dunkle Beute) um 13:00, 20:30, 23:00, 02:00, 05:00, jeweils mit und ohne Lampe. Screenshots ansehen.
- [ ] **Step 2:** Abnahme:
  - Ohne Lampe nachts: Beute und Container sind am Leuchten erkennbar, Gegner bis etwa 8 m.
  - Mit Lampe: Im Kegel ist alles klar.
  - 13:00: nichts leuchtet, der Tag sieht aus wie vorher.
  - Der Lampen-Knopf überlappt nichts, Taste F schaltet.
  - Beim Start eines Night-Raids ist die Lampe an.
- [ ] **Step 3:** Nur wenn Task 6 fertig ist: messen, ab welcher Entfernung ein Gegner den Spieler nachts mit und ohne Lampe bemerkt. Erwartet etwa Sichtweite × 1,5 bzw. × 0,7.
- [ ] **Step 4:** Suburbs: dieselben Prüfungen an zwei Stellen. Zusätzlich der Dorfplatz mit vielen Laternen plus Lampe (Limit von 4 Zusatzlichtern pro Objekt). Gilt nur, wenn fc die Laternen schon angeschlossen hat.
- [ ] **Step 5:** Werte nachziehen (höchstens 4 Runden), danach alle Tests grün und Commit nur der geänderten Dateien: `fix: tune the night, the flashlight and the night glow`.

---

### Task 8: Übergabe

**Files:** `docs/next-session.md`

- [ ] **Step 1:** Vor dem ersten `## Stand`-Abschnitt einen neuen Abschnitt "## Stand 20.12., Mac: Tag-Nacht-Zyklus, Teil 2 (Licht und Hervorhebung)" einfügen. Inhalt: was gebaut ist (Lampe mit Knopf und F, Auto-an, Nachtleuchten, dunklere Nacht, Erkennungsfaktor), die abgestimmten Endwerte aus Task 7, was getestet und was nicht getestet ist, die Absprache mit fc (Laternen, `RangedEnemy`-Hooks), das Risiko mit dem Emission-Keyword im Build (siehe unten) und was in Teil 3 bleibt. Keine fremden Abschnitte ändern. Vorher `git status --short -- docs/next-session.md` prüfen.
- [ ] **Step 2:** Commit `docs: handoff for the day-night cycle, part 2`, nicht pushen.

---

## Risiken (für Review und Übergabe)

- **Emission im Build:** `_EMISSION` wird zur Laufzeit eingeschaltet. URP entfernt beim Build Shader-Varianten, die kein Material im Build benutzt. Im Editor fällt das nicht auf. Vor einem Geräte-Build prüfen, ob es leuchtet. Falls nicht: ein Material mit eingeschalteter Emission und den gleichen Shader-Einstellungen unter `Resources/` ablegen oder eine Shader-Variant-Collection vorladen.
- **Material-Tausch durch andere:** Tauscht fcs Charakter-Backen das Material nach `Attach`, legt `NightGlow` beim nächsten `DarknessChanged` eine neue Kopie an. Die alte Kopie bleibt bis `OnDestroy` liegen (klein, pro Charakter einmal).
- **Zusatzlicht-Limit:** Lampe plus viele Laternen kann pro Objekt mehr als 4 Zusatzlichter ergeben. Dann fällt das schwächste Licht weg. Wird in Task 7 Step 4 geprüft.

## Selbstprüfung gegen den Spec

| Spec | Task |
|---|---|
| `SkyState.Darkness` mit Werten je Keyframe | 1 |
| `DayNightCycle.Darkness`, `LightsOn`, `DarknessChanged`, 0 ohne Zyklus | 2 |
| `NightSight`, `NightGlowStrength` (rein, getestet) | 2 |
| Lampe: 12 m, 50°, ohne Schatten, Knopf, F, Auto-an | 3 |
| `NightGlow`: Kopien mit Emission, eigene Farben, Beute in Seltenheitsfarbe, keine geteilten Materialien, tags keine Kopie, Warnung ohne Emission | 4 |
| Dunklere Nacht | 5, Abstimmung in 7 |
| Erkennungsfaktor in `RangedEnemy`, spätere Gegner | 6 (nach fc) |
| Laternen und Feuertonnen nachts an | fc, nach Task 2 |
| Play-Mode-Abnahme, Handy-Budget | 7 |
| Übergabe | 8 |
