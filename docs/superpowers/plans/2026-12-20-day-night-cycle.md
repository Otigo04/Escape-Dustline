# Tag-Nacht-Zyklus, Teil 1: Implementierungsplan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Ziel:** Raids bekommen eine laufende Spieluhr (Tag oder Nacht wählbar im Raid-Fenster), die Sonne, Ambient und Post-Processing über eine Keyframe-Kurve steuert.

**Architektur:** Reine, testbare C#-Bausteine (`TimeOfDay`, `SkyKeyframes`, `RaidTimeChoice`) plus ein MonoBehaviour `DayNightCycle`, das sich nach dem Szenen-Load selbst anlegt (nur wo ein `RaidManager` existiert) und jede Spielminute den Zustand in Licht, `RenderSettings` und das "Scene Look Volume" schreibt. Keine `.unity`-Szene wird geändert.

**Tech Stack:** Unity 6000.7 (URP), C#, NUnit EditMode-Tests, UI Toolkit (`UiKit`, `HubScreen.uss`), Unity-CLI (`~/.unity/bin/unity`).

Spec: `docs/superpowers/specs/2026-12-20-day-night-cycle-design.md`

## Global Constraints

- Tempo: 1 Min real = 30 Min Spiel (ein Spieltag = 48 Min). 60 s real = +0,5 h.
- Startstunden: Day = 13:00, Night = 22:00. Standard `Day`. Ungültige Wahl fällt auf `Day` zurück.
- Schattenrichtung fest: Yaw 100°. Sonnenhöhe nie unter 15°.
- Tag-Anker (13:00) = heutiger `SceneLook`-Look (Sonne (1, 0.86, 0.66), Intensität 1,5, Höhe 50°, Ambient Sky (0.36, 0.49, 0.53), Equator (0.31, 0.35, 0.33), Ground (0.16, 0.15, 0.12), Exposure −0,1, Temperatur 8).
- `SceneLook.cs` und alle `.unity`-Szenen bleiben unverändert. Camp (`Base`) bekommt keinen Zyklus.
- Keine neuen Sounds, kein Einfluss auf Gegner, Loot, HUD. Keine Uhr im HUD.
- Code und In-Game-Text englisch ("Day", "Night", "Starts 13:00"), Dokumente deutsch.
- Klassen mit statischen Feldern brauchen `[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]` (Analyzer UAL0010/0013, siehe `RaidManager`).
- Ein Commit pro Task, **nicht pushen** (Orhan gibt den Push frei). Commit-Trailer: `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- **Nur eigene Dateien stagen** (`git add <Pfad>`, nie `git add .` oder `-A`): zwei andere Agenten arbeiten im selben Arbeitsverzeichnis, es liegen fremde ungecommittete Änderungen (`Raid_Suburbs.unity`, Suburbs-FBX) herum.

## Abweichungen vom Spec (zur Kenntnis)

- Drei zusätzliche kleine Änderungen an geteilten Dateien, die der Spec nicht nennt: `HubController.cs` (Tutorial-Raid setzt die Wahl auf `Day`, sonst könnte eine frühere Nacht-Wahl hineinleaken, weil die Wahl statisch bleibt), `CheatModeEditor.cs` (Knopf "Set Hour") und `HubScreen.uss` (Stil der Umschaltzeile).
- Der Tag-Anker-Test pinnt die Keyframe-Werte an die `SceneLook`-Zahlen als Literale. Er fängt Drift auf der Keyframe-Seite. Ändert jemand `SceneLook`, merkt der Test das nicht, weil `SceneLook` seine Werte privat im Code hält und der Spec es unverändert lassen will.
- `IsNight` ist definiert als 22:00 bis 05:00 (Nacht-Keyframes 22:00 und 04:00, Morgengrauen-Keyframe 05:00).
- Exposure und Temperatur sind absolute Werte (Tag: −0,1 und 8), keine Offsets. Der Spec nennt je Zeile nur einen der beiden Werte, der andere ist von den Nachbarn abgeleitet. Alles Startwerte für die Abstimmung im Play Mode.
- Nach dem Play-Mode-Test (20.12.): `DayNightCycle` legt sich zusätzlich bei jedem Szenenwechsel an (`sceneLoaded`), weil `AfterSceneLoad` nur einmal feuert. Post-Processing bleibt in Raids aus (Entscheidung von Orhan), die Keyframes wurden dafür neu abgestimmt. Siehe Nachtrag im Spec.

## Dateistruktur

| Datei | Aktion | Aufgabe |
|---|---|---|
| `Assets/_Project/Scripts/Raid/DayNight/TimeOfDay.cs` | neu | Reine Uhr |
| `Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs` | neu | `SkyState` und Keyframe-Kurve |
| `Assets/_Project/Scripts/Raid/DayNight/RaidTimeChoice.cs` | neu | `RaidTime` und Wahl für die Sitzung |
| `Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs` | neu | MonoBehaviour, schreibt in Szene |
| `Assets/_Project/Tests/EditMode/TimeOfDayTests.cs` | neu | Tests Uhr |
| `Assets/_Project/Tests/EditMode/SkyKeyframesTests.cs` | neu | Tests Kurve |
| `Assets/_Project/Tests/EditMode/RaidTimeChoiceTests.cs` | neu | Tests Wahl |
| `Assets/_Project/Scripts/Core/CheatMode.cs` | ändern | Feld `hour`, Methode `SetHour()` |
| `Assets/_Project/Editor/CheatModeEditor.cs` | ändern | Knopf "Set Hour" |
| `Assets/_Project/Scripts/UI/Hub/Windows/RaidWindow.cs` | ändern | Umschalter Day/Night |
| `Assets/_Project/UI/Hub/HubScreen.uss` | ändern | Stil `.rs-time` |
| `Assets/_Project/Scripts/Hub/HubController.cs` | ändern | Tutorial-Raid immer Tag |
| `docs/next-session.md` | ändern | Stand |

Alle neuen Runtime-Typen liegen im Namespace `Dustline.Raid` (wie `RaidMaps`), Tests im Namespace `Dustline.Tests`.

## Test-Kommandos

- Neu kompilieren: `~/.unity/bin/unity recompile` (danach `~/.unity/bin/unity status`, bis `compiling: false`).
- Alle EditMode-Tests (Editor offen): `~/.unity/bin/unity command test run --mode editor`.
- Ausgangslage: 298 Tests grün (Stand Übergabe 20.12.). Schlägt ein fremder Test fehl, der nicht zu diesem Plan gehört, kommt das vermutlich von den ungecommitteten Suburbs-Änderungen der Peers. Nicht anfassen, nur melden.

---

### Task 0: Vorab prüfen, ob die Peers geteilte Dateien anfassen

**Files:** keine Änderung.

- [ ] **Step 1: Geteilte Dateien auf fremde Änderungen prüfen**

Run:
```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline && git status --short -- \
  Assets/_Project/Scripts/UI/Hub/Windows/RaidWindow.cs \
  Assets/_Project/Scripts/Core/CheatMode.cs \
  Assets/_Project/Editor/CheatModeEditor.cs \
  Assets/_Project/Scripts/Hub/HubController.cs \
  Assets/_Project/UI/Hub/HubScreen.uss \
  docs/next-session.md
```
Expected: leere Ausgabe. Steht dort eine Zeile (` M ...`), hat ein Peer die Datei geändert. Dann stoppen und Orhan fragen, wie vorgegangen wird (nicht überschreiben, nicht mitcommitten).

- [ ] **Step 2: Ausgangszustand der Tests festhalten**

Run: `~/.unity/bin/unity command test run --mode editor`
Expected: alle grün. Anzahl notieren (soll 298 sein, plus eventuell Tests der Peers).

---

### Task 1: `TimeOfDay`, die reine Uhr

**Files:**
- Create: `Assets/_Project/Scripts/Raid/DayNight/TimeOfDay.cs`
- Test: `Assets/_Project/Tests/EditMode/TimeOfDayTests.cs`

**Interfaces:**
- Produces:
  - `public sealed class TimeOfDay` in `Dustline.Raid`
  - `public const float HoursPerRealSecond` (= 30 / 3600)
  - `public const float NightStartHour = 22f`, `public const float NightEndHour = 5f`
  - `public TimeOfDay(float startHour)`
  - `public float Hour { get; }` (immer in [0, 24))
  - `public void Advance(float realSeconds)` (Werte ≤ 0 werden ignoriert)
  - `public void Set(float hour)`
  - `public bool IsNight { get; }`
  - `public static float Wrap(float hour)` (liefert Wert in [0, 24))

- [ ] **Step 1: Failing test schreiben**

`Assets/_Project/Tests/EditMode/TimeOfDayTests.cs`:
```csharp
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class TimeOfDayTests
    {
        [Test]
        public void SixtyRealSecondsAreHalfAGameHour()
        {
            var clock = new TimeOfDay(10f);
            clock.Advance(60f);
            Assert.AreEqual(10.5f, clock.Hour, 1e-4f);
        }

        [Test]
        public void OneRealMinuteIsThirtyGameMinutes()
        {
            Assert.AreEqual(0.5f / 60f, TimeOfDay.HoursPerRealSecond, 1e-6f);
        }

        [Test]
        public void ClockWrapsAtMidnight()
        {
            var clock = new TimeOfDay(23.9f);
            clock.Advance(60f);
            Assert.AreEqual(0.4f, clock.Hour, 1e-3f);
        }

        [Test]
        public void StartHourIsWrapped()
        {
            Assert.AreEqual(23f, new TimeOfDay(-1f).Hour, 1e-4f);
            Assert.AreEqual(1f, new TimeOfDay(25f).Hour, 1e-4f);
            Assert.AreEqual(0f, new TimeOfDay(24f).Hour, 1e-4f);
        }

        [Test]
        public void NegativeOrZeroAdvanceIsIgnored()
        {
            var clock = new TimeOfDay(12f);
            clock.Advance(-30f);
            clock.Advance(0f);
            Assert.AreEqual(12f, clock.Hour, 1e-6f);
        }

        [Test]
        public void SetJumpsToThatHour()
        {
            var clock = new TimeOfDay(3f);
            clock.Set(18.25f);
            Assert.AreEqual(18.25f, clock.Hour, 1e-6f);
        }

        [TestCase(21.99f, false)]
        [TestCase(22f, true)]
        [TestCase(23.5f, true)]
        [TestCase(0f, true)]
        [TestCase(4.99f, true)]
        [TestCase(5f, false)]
        [TestCase(13f, false)]
        public void NightRunsFromTwentyTwoToFive(float hour, bool night)
        {
            Assert.AreEqual(night, new TimeOfDay(hour).IsNight);
        }
    }
}
```

- [ ] **Step 2: Test laufen lassen, muss fehlschlagen**

Run: `~/.unity/bin/unity recompile`, dann `~/.unity/bin/unity status`.
Expected: Compile-Fehler `CS0246: The type or namespace name 'TimeOfDay' could not be found` (Test-Assembly kompiliert nicht).

- [ ] **Step 3: Minimale Implementierung**

`Assets/_Project/Scripts/Raid/DayNight/TimeOfDay.cs`:
```csharp
namespace Dustline.Raid
{
    // The clock of a raid, in game hours (0 to 24). One real minute is 30 game minutes, so a day lasts 48 real minutes.
    // Plain C#, no scene needed, so it can be tested.
    public sealed class TimeOfDay
    {
        public const float GameMinutesPerRealMinute = 30f;
        public const float HoursPerRealSecond = GameMinutesPerRealMinute / 3600f;

        // Night is 22:00 to 05:00 (the night keyframes sit at 22:00 and 04:00, dawn at 05:00).
        public const float NightStartHour = 22f;
        public const float NightEndHour = 5f;

        public float Hour { get; private set; }

        public TimeOfDay(float startHour) => Hour = Wrap(startHour);

        public bool IsNight => Hour >= NightStartHour || Hour < NightEndHour;

        public void Advance(float realSeconds)
        {
            if (realSeconds <= 0f)
                return;

            Hour = Wrap(Hour + realSeconds * HoursPerRealSecond);
        }

        public void Set(float hour) => Hour = Wrap(hour);

        // Into [0, 24).
        public static float Wrap(float hour)
        {
            hour %= 24f;
            if (hour < 0f)
                hour += 24f;
            if (hour >= 24f)
                hour -= 24f;
            return hour;
        }
    }
}
```

- [ ] **Step 4: Test laufen lassen, muss grün sein**

Run: `~/.unity/bin/unity recompile`, warten bis `compiling: false`, dann `~/.unity/bin/unity command test run --mode editor`.
Expected: alle Tests grün, die 12 neuen `TimeOfDayTests` dabei, Konsole ohne neue Fehler.

- [ ] **Step 5: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/TimeOfDay.cs Assets/_Project/Scripts/Raid/DayNight/TimeOfDay.cs.meta \
        Assets/_Project/Scripts/Raid/DayNight.meta \
        Assets/_Project/Tests/EditMode/TimeOfDayTests.cs Assets/_Project/Tests/EditMode/TimeOfDayTests.cs.meta
git commit -m "$(cat <<'EOF'
feat: raid clock for the day-night cycle

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 2: `SkyState` und `SkyKeyframes`

**Files:**
- Create: `Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs`
- Test: `Assets/_Project/Tests/EditMode/SkyKeyframesTests.cs`

**Interfaces:**
- Consumes: `TimeOfDay.Wrap(float)` aus Task 1.
- Produces (alles in `Dustline.Raid`):
  - `public struct SkyState` mit den Feldern `Color SunColor`, `float SunIntensity`, `float SunPitch`, `float ShadowStrength`, `Color AmbientSky`, `Color AmbientEquator`, `Color AmbientGround`, `float Exposure`, `float Temperature` und `public static SkyState Lerp(SkyState a, SkyState b, float t)`
  - `public static class SkyKeyframes` mit `public const float SunYaw = 100f`, `public const float MinSunPitch = 15f`, den Zuständen `Night`, `Dawn`, `Morning`, `Day`, `Evening`, `Dusk` (je `public static readonly SkyState`), `public static readonly float[] KeyHours` (aufsteigend: 4, 5, 7.5, 13, 19, 20.5, 22) und `public static SkyState Evaluate(float hour)`

- [ ] **Step 1: Failing test schreiben**

`Assets/_Project/Tests/EditMode/SkyKeyframesTests.cs`:
```csharp
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SkyKeyframesTests
    {
        static void AssertColor(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-4f, "r");
            Assert.AreEqual(expected.g, actual.g, 1e-4f, "g");
            Assert.AreEqual(expected.b, actual.b, 1e-4f, "b");
        }

        [Test]
        public void DayAnchorKeepsTodaysSceneLook()
        {
            // The literals are copied from SceneLook (sun, ambient, post). Keep them in sync by hand.
            SkyState s = SkyKeyframes.Evaluate(13f);
            AssertColor(new Color(1f, 0.86f, 0.66f), s.SunColor);
            Assert.AreEqual(1.5f, s.SunIntensity, 1e-4f);
            Assert.AreEqual(50f, s.SunPitch, 1e-4f);
            Assert.AreEqual(1f, s.ShadowStrength, 1e-4f);
            AssertColor(new Color(0.36f, 0.49f, 0.53f), s.AmbientSky);
            AssertColor(new Color(0.31f, 0.35f, 0.33f), s.AmbientEquator);
            AssertColor(new Color(0.16f, 0.15f, 0.12f), s.AmbientGround);
            Assert.AreEqual(-0.1f, s.Exposure, 1e-4f);
            Assert.AreEqual(8f, s.Temperature, 1e-4f);
        }

        [Test]
        public void KeyframeHoursReturnTheirExactState()
        {
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(22f).SunColor);
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(4f).SunColor);
            AssertColor(SkyKeyframes.Dawn.SunColor, SkyKeyframes.Evaluate(5f).SunColor);
            AssertColor(SkyKeyframes.Morning.SunColor, SkyKeyframes.Evaluate(7.5f).SunColor);
            AssertColor(SkyKeyframes.Evening.SunColor, SkyKeyframes.Evaluate(19f).SunColor);
            AssertColor(SkyKeyframes.Dusk.SunColor, SkyKeyframes.Evaluate(20.5f).SunColor);
        }

        [Test]
        public void MidpointBetweenTwoKeyframesIsTheAverage()
        {
            // 16:00 is halfway between Day (13:00) and Evening (19:00)
            SkyState s = SkyKeyframes.Evaluate(16f);
            Assert.AreEqual((1.5f + 1.1f) / 2f, s.SunIntensity, 1e-4f);
            Assert.AreEqual((50f + 25f) / 2f, s.SunPitch, 1e-4f);
        }

        [Test]
        public void NightHoldsFromTwentyTwoToFour()
        {
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(23.5f).SunColor);
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(0f).SunColor);
            AssertColor(SkyKeyframes.Night.SunColor, SkyKeyframes.Evaluate(2f).SunColor);
        }

        [Test]
        public void HoursOutsideTheDayWrap()
        {
            Assert.AreEqual(SkyKeyframes.Evaluate(13f).SunIntensity, SkyKeyframes.Evaluate(37f).SunIntensity, 1e-4f);
            Assert.AreEqual(SkyKeyframes.Evaluate(23f).SunIntensity, SkyKeyframes.Evaluate(-1f).SunIntensity, 1e-4f);
        }

        [Test]
        public void EveryMinuteOfTheDayIsFiniteAndAboveTheHorizon()
        {
            for (int minute = 0; minute < 24 * 60; minute++)
            {
                SkyState s = SkyKeyframes.Evaluate(minute / 60f);
                foreach (float v in new[] { s.SunIntensity, s.SunPitch, s.ShadowStrength, s.Exposure, s.Temperature,
                                            s.SunColor.r, s.SunColor.g, s.SunColor.b,
                                            s.AmbientSky.r, s.AmbientEquator.g, s.AmbientGround.b })
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), $"minute {minute}");

                Assert.GreaterOrEqual(s.SunPitch, SkyKeyframes.MinSunPitch - 1e-4f, $"minute {minute}");
                Assert.Greater(s.SunIntensity, 0f, $"minute {minute}");
            }
        }

        [Test]
        public void NeighbouringMinutesNeverJump()
        {
            float previous = SkyKeyframes.Evaluate(0f).SunIntensity;
            for (int minute = 1; minute <= 24 * 60; minute++)
            {
                float intensity = SkyKeyframes.Evaluate(minute / 60f).SunIntensity;
                Assert.Less(Mathf.Abs(intensity - previous), 0.02f, $"minute {minute}");
                previous = intensity;
            }
        }

        [Test]
        public void KeyHoursAreAscendingAndInsideTheDay()
        {
            for (int i = 0; i < SkyKeyframes.KeyHours.Length; i++)
            {
                Assert.GreaterOrEqual(SkyKeyframes.KeyHours[i], 0f);
                Assert.Less(SkyKeyframes.KeyHours[i], 24f);
                if (i > 0)
                    Assert.Greater(SkyKeyframes.KeyHours[i], SkyKeyframes.KeyHours[i - 1]);
            }
        }
    }
}
```

- [ ] **Step 2: Test laufen lassen, muss fehlschlagen**

Run: `~/.unity/bin/unity recompile`, `~/.unity/bin/unity status`.
Expected: Compile-Fehler `CS0246 ... 'SkyKeyframes' could not be found`.

- [ ] **Step 3: Minimale Implementierung**

`Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs`:
```csharp
using UnityEngine;

namespace Dustline.Raid
{
    // Everything the time of day changes in a scene: the sun (or moon), the ambient light and two post-processing values.
    public struct SkyState
    {
        public Color SunColor;
        public float SunIntensity;
        // degrees above the horizon (the light's x rotation)
        public float SunPitch;
        public float ShadowStrength;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        // absolute values for the ColorAdjustments and WhiteBalance overrides of "Scene Look Volume"
        public float Exposure;
        public float Temperature;

        public static SkyState Lerp(SkyState a, SkyState b, float t) => new SkyState
        {
            SunColor = Color.Lerp(a.SunColor, b.SunColor, t),
            SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
            SunPitch = Mathf.Lerp(a.SunPitch, b.SunPitch, t),
            ShadowStrength = Mathf.Lerp(a.ShadowStrength, b.ShadowStrength, t),
            AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t),
            AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t),
            AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t),
            Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t),
            Temperature = Mathf.Lerp(a.Temperature, b.Temperature, t)
        };
    }

    // The look of the day as a short table of keyframes, blended smoothly in between (and around midnight).
    // All values are starting points, tuned by eye in Play Mode.
    public static class SkyKeyframes
    {
        // The shadows always fall the same way (as SceneLook explains: cut-away rooms must not sit in the shadow of their
        // back walls). Only the sun's height changes, so only the shadow length does. Never below the horizon.
        public const float SunYaw = 100f;
        public const float MinSunPitch = 15f;

        // The day state is today's SceneLook look, so day raids look the way they do now.
        public static readonly SkyState Day = Make(
            new Color(1f, 0.86f, 0.66f), 1.5f, 50f, 1f,
            new Color(0.36f, 0.49f, 0.53f), new Color(0.31f, 0.35f, 0.33f), new Color(0.16f, 0.15f, 0.12f),
            -0.1f, 8f);

        public static readonly SkyState Night = Make(
            new Color(0.45f, 0.58f, 0.95f), 0.45f, 40f, 0.6f,
            new Color(0.12f, 0.16f, 0.28f), new Color(0.10f, 0.12f, 0.20f), new Color(0.05f, 0.06f, 0.09f),
            0.2f, -18f);

        public static readonly SkyState Dawn = Make(
            new Color(1f, 0.6f, 0.4f), 0.7f, 15f, 0.8f,
            new Color(0.28f, 0.27f, 0.42f), new Color(0.22f, 0.22f, 0.32f), new Color(0.10f, 0.09f, 0.12f),
            -0.1f, 12f);

        public static readonly SkyState Morning = Make(
            new Color(1f, 0.93f, 0.82f), 1.3f, 35f, 1f,
            new Color(0.34f, 0.46f, 0.52f), new Color(0.30f, 0.34f, 0.33f), new Color(0.15f, 0.14f, 0.12f),
            -0.1f, 9f);

        public static readonly SkyState Evening = Make(
            new Color(1f, 0.62f, 0.35f), 1.1f, 25f, 1f,
            new Color(0.40f, 0.40f, 0.45f), new Color(0.34f, 0.30f, 0.28f), new Color(0.14f, 0.12f, 0.10f),
            -0.1f, 14f);

        public static readonly SkyState Dusk = Make(
            new Color(0.8f, 0.5f, 0.6f), 0.6f, 20f, 0.8f,
            new Color(0.22f, 0.24f, 0.40f), new Color(0.18f, 0.18f, 0.30f), new Color(0.08f, 0.08f, 0.12f),
            -0.2f, 0f);

        // Ascending hours. Night comes first and last, so the table wraps around midnight on its own.
        public static readonly float[] KeyHours = { 4f, 5f, 7.5f, 13f, 19f, 20.5f, 22f };
        static readonly SkyState[] KeyStates = { Night, Dawn, Morning, Day, Evening, Dusk, Night };

        public static SkyState Evaluate(float hour)
        {
            hour = TimeOfDay.Wrap(hour);

            // last keyframe at or before this hour; before the first one, that is the last (22:00 of the day before)
            int previous = KeyHours.Length - 1;
            for (int i = 0; i < KeyHours.Length; i++)
            {
                if (KeyHours[i] > hour)
                    break;
                previous = i;
            }

            int next = (previous + 1) % KeyHours.Length;
            float from = KeyHours[previous];
            float to = KeyHours[next];
            if (to <= from)
                to += 24f;
            float now = hour < from ? hour + 24f : hour;

            float t = Mathf.Clamp01((now - from) / (to - from));
            t = t * t * (3f - 2f * t);
            return SkyState.Lerp(KeyStates[previous], KeyStates[next], t);
        }

        static SkyState Make(Color sun, float intensity, float pitch, float shadow, Color sky, Color equator, Color ground,
            float exposure, float temperature) => new SkyState
        {
            SunColor = sun,
            SunIntensity = intensity,
            SunPitch = pitch,
            ShadowStrength = shadow,
            AmbientSky = sky,
            AmbientEquator = equator,
            AmbientGround = ground,
            Exposure = exposure,
            Temperature = temperature
        };
    }
}
```
Die Reihenfolge der `static readonly`-Felder ist wichtig: `KeyStates` muss unter den sechs Zuständen stehen, sonst sind sie beim Initialisieren noch `default`.

- [ ] **Step 4: Tests laufen lassen, müssen grün sein**

Run: `~/.unity/bin/unity recompile`, warten bis `compiling: false`, dann `~/.unity/bin/unity command test run --mode editor`.
Expected: alle grün, 8 neue `SkyKeyframesTests` dabei. Schlägt `NeighbouringMinutesNeverJump` fehl, steht die Minute in der Meldung. Dann nicht die Schwelle anheben, sondern die Keyframe-Werte um diese Minute prüfen (zu großer Intensitätssprung zwischen zwei Keyframes).

- [ ] **Step 5: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs.meta \
        Assets/_Project/Tests/EditMode/SkyKeyframesTests.cs Assets/_Project/Tests/EditMode/SkyKeyframesTests.cs.meta
git commit -m "$(cat <<'EOF'
feat: sky keyframes for the day-night cycle

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 3: `RaidTimeChoice`

**Files:**
- Create: `Assets/_Project/Scripts/Raid/DayNight/RaidTimeChoice.cs`
- Test: `Assets/_Project/Tests/EditMode/RaidTimeChoiceTests.cs`

**Interfaces:**
- Produces (in `Dustline.Raid`):
  - `public enum RaidTime { Day, Night }`
  - `public static class RaidTimeChoice` mit `public const float DayStartHour = 13f`, `public const float NightStartHour = 22f`, `public static RaidTime Current { get; set; }` (Standard `Day`), `public static float StartHour { get; }`, `public static float StartHourOf(RaidTime time)` (alles außer `Night` ergibt `DayStartHour`), `public static void Reset()`

- [ ] **Step 1: Failing test schreiben**

`Assets/_Project/Tests/EditMode/RaidTimeChoiceTests.cs`:
```csharp
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class RaidTimeChoiceTests
    {
        [SetUp]
        public void SetUp() => RaidTimeChoice.Reset();

        [TearDown]
        public void TearDown() => RaidTimeChoice.Reset();

        [Test]
        public void DefaultIsDayAtThirteen()
        {
            Assert.AreEqual(RaidTime.Day, RaidTimeChoice.Current);
            Assert.AreEqual(13f, RaidTimeChoice.StartHour);
        }

        [Test]
        public void NightStartsAtTwentyTwo()
        {
            RaidTimeChoice.Current = RaidTime.Night;
            Assert.AreEqual(22f, RaidTimeChoice.StartHour);
        }

        [Test]
        public void UnknownValueFallsBackToDay()
        {
            Assert.AreEqual(13f, RaidTimeChoice.StartHourOf((RaidTime)7));
        }

        [Test]
        public void ResetGoesBackToDay()
        {
            RaidTimeChoice.Current = RaidTime.Night;
            RaidTimeChoice.Reset();
            Assert.AreEqual(RaidTime.Day, RaidTimeChoice.Current);
        }
    }
}
```

- [ ] **Step 2: Test laufen lassen, muss fehlschlagen**

Run: `~/.unity/bin/unity recompile`, `~/.unity/bin/unity status`.
Expected: Compile-Fehler `CS0246 ... 'RaidTimeChoice' could not be found`.

- [ ] **Step 3: Minimale Implementierung**

`Assets/_Project/Scripts/Raid/DayNight/RaidTimeChoice.cs`:
```csharp
namespace Dustline.Raid
{
    public enum RaidTime
    {
        Day,
        Night
    }

    // What the player picked on the raid screen: start the next raid by day or by night. Lives for the session only,
    // not in the save. The Deploy button sets it, DayNightCycle reads it when the raid scene has loaded.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RaidTimeChoice
    {
        public const float DayStartHour = 13f;
        public const float NightStartHour = 22f;

        public static RaidTime Current { get; set; } = RaidTime.Day;

        public static float StartHour => StartHourOf(Current);

        // anything that is not Night counts as Day
        public static float StartHourOf(RaidTime time) => time == RaidTime.Night ? NightStartHour : DayStartHour;

        public static void Reset() => Current = RaidTime.Day;
    }
}
```

- [ ] **Step 4: Tests laufen lassen, müssen grün sein**

Run: `~/.unity/bin/unity recompile`, warten bis `compiling: false`, dann `~/.unity/bin/unity command test run --mode editor`.
Expected: alle grün, 4 neue `RaidTimeChoiceTests` dabei. Meldet der Analyzer UAL0010/0013 etwas zum Attribut, den Wortlaut der Meldung lesen und das Attribut so setzen wie bei `RaidManager` (`Scripts/Raid/RaidManager.cs:18`).

- [ ] **Step 5: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/RaidTimeChoice.cs Assets/_Project/Scripts/Raid/DayNight/RaidTimeChoice.cs.meta \
        Assets/_Project/Tests/EditMode/RaidTimeChoiceTests.cs Assets/_Project/Tests/EditMode/RaidTimeChoiceTests.cs.meta
git commit -m "$(cat <<'EOF'
feat: raid time choice (day or night) for the session

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 4: `DayNightCycle` und Cheat-Feld "Hour"

**Files:**
- Create: `Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs`
- Modify: `Assets/_Project/Scripts/Core/CheatMode.cs`
- Modify: `Assets/_Project/Editor/CheatModeEditor.cs`

**Interfaces:**
- Consumes: `TimeOfDay(float)`, `TimeOfDay.Advance`, `TimeOfDay.Set`, `TimeOfDay.Hour`; `SkyKeyframes.Evaluate`, `SkyKeyframes.SunYaw`, `SkyState`; `RaidTimeChoice.StartHour`; `RaidManager.Instance` und `RaidManager.State` (`RaidState.Running`) aus `Scripts/Raid`.
- Produces: `public sealed class DayNightCycle : MonoBehaviour` mit `public static DayNightCycle Instance { get; }`, `public float Hour { get; }`, `public void SetHour(float hour)`. `CheatMode.hour` (öffentliches Feld, 0 bis 24) und `CheatMode.SetHour()`.

Dieser Task hat keinen EditMode-Test, weil er Szenenobjekte schreibt (Lichter, Volume). Er wird in Task 6 im Play Mode geprüft. Die gesamte Rechenlogik steckt in Tasks 1 bis 3 und ist getestet.

- [ ] **Step 1: `DayNightCycle` schreiben**

`Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs`:
```csharp
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dustline.Raid
{
    // Runs the time of day in a raid: ticks the clock and writes the matching look into the sun, the ambient light and
    // the "Scene Look Volume". Created automatically after a scene loads, but only where a RaidManager exists, so the camp
    // and the boot scene are untouched. Writes every update after SceneLook's one-time setup, so it always wins.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DayNightCycle : MonoBehaviour
    {
        // same name SceneLook gives its volume
        const string VolumeName = "Scene Look Volume";
        // only write when the clock moved by about a game minute
        const float ApplyStepHours = 1f / 60f;

        public static DayNightCycle Instance { get; private set; }

        public float Hour => clock.Hour;

        TimeOfDay clock;
        Light sun;
        ColorAdjustments color;
        WhiteBalance balance;
        float applied = float.NaN;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (FindAnyObjectByType<RaidManager>() == null || FindAnyObjectByType<DayNightCycle>() != null)
                return;

            new GameObject("Day Night Cycle").AddComponent<DayNightCycle>();
        }

        void Awake()
        {
            Instance = this;
            clock = new TimeOfDay(RaidTimeChoice.StartHour);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Start()
        {
            sun = FindSun();
            if (sun == null)
            {
                Debug.LogWarning("Day Night Cycle: no directional light in the scene, the cycle is off.");
                enabled = false;
                return;
            }

            FindVolumeOverrides();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Apply(true);
        }

        void Update()
        {
            // the clock stands still once the raid is over
            RaidManager raid = RaidManager.Instance;
            if (raid != null && raid.State != RaidState.Running)
                return;

            clock.Advance(Time.deltaTime);
            Apply(false);
        }

        // Jumps to an hour (used by Cheat Mode to look at every time of day).
        public void SetHour(float hour)
        {
            clock.Set(hour);
            if (sun != null)
                Apply(true);
        }

        static Light FindSun()
        {
            Light found = RenderSettings.sun;
            if (found != null)
                return found;

            foreach (Light l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional)
                    return l;

            return null;
        }

        void FindVolumeOverrides()
        {
            GameObject go = GameObject.Find(VolumeName);
            Volume volume = go != null ? go.GetComponent<Volume>() : null;
            if (volume == null || volume.sharedProfile == null)
                return;

            volume.sharedProfile.TryGet(out color);
            volume.sharedProfile.TryGet(out balance);
        }

        void Apply(bool force)
        {
            float moved = Mathf.Abs(clock.Hour - applied);
            if (moved > 12f)
                moved = 24f - moved;
            if (!force && moved < ApplyStepHours)
                return;

            applied = clock.Hour;
            SkyState s = SkyKeyframes.Evaluate(clock.Hour);

            sun.color = s.SunColor;
            sun.intensity = s.SunIntensity;
            sun.shadowStrength = s.ShadowStrength;
            sun.transform.rotation = Quaternion.Euler(s.SunPitch, SkyKeyframes.SunYaw, 0f);

            RenderSettings.ambientSkyColor = s.AmbientSky;
            RenderSettings.ambientEquatorColor = s.AmbientEquator;
            RenderSettings.ambientGroundColor = s.AmbientGround;

            if (color != null)
                color.postExposure.value = s.Exposure;
            if (balance != null)
                balance.temperature.value = s.Temperature;
        }
    }
}
```

- [ ] **Step 2: `CheatMode` um die Uhrzeit erweitern**

In `Assets/_Project/Scripts/Core/CheatMode.cs`:

`using Dustline.Economy;` ersetzen durch:
```csharp
using Dustline.Economy;
using Dustline.Raid;
```

Direkt unter `public int amount = 1000;` einfügen:
```csharp
        [Range(0f, 24f)] public float hour = 13f;
```

Direkt unter `public void GiveCoins() => Give(Currency.Coins);` einfügen:
```csharp
        // Jumps the raid clock to "hour" (only while a raid runs).
        public void SetHour()
        {
            DayNightCycle cycle = DayNightCycle.Instance;
            if (cycle == null)
            {
                Debug.LogWarning("Cheat Mode: no raid is running, so there is no day-night cycle.");
                return;
            }

            cycle.SetHour(hour);
            Debug.Log($"Cheat Mode: raid clock set to {hour:0.0}.");
        }
```

- [ ] **Step 3: Knopf im Editor-Inspector**

In `Assets/_Project/Editor/CheatModeEditor.cs` nach dem Knopf `Give Coins` (innerhalb des `using (new EditorGUI.DisabledScope(...))`-Blocks) einfügen:
```csharp
                if (GUILayout.Button("Set Hour (raid clock)", GUILayout.Height(24)))
                    cheat.SetHour();
```

- [ ] **Step 4: Kompilieren und alle Tests laufen lassen**

Run: `~/.unity/bin/unity recompile`, warten bis `compiling: false`, dann `~/.unity/bin/unity command test run --mode editor`.
Expected: Kompilierung ohne Fehler und ohne neue Warnungen (Konsole des Editors prüfen, z. B. per Screenshot oder `unity command` für das Console-Log), alle Tests weiter grün.

- [ ] **Step 5: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs Assets/_Project/Scripts/Raid/DayNight/DayNightCycle.cs.meta \
        Assets/_Project/Scripts/Core/CheatMode.cs Assets/_Project/Editor/CheatModeEditor.cs
git commit -m "$(cat <<'EOF'
feat: day-night cycle drives sun, ambient and post in raids

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 5: Umschalter "Day / Night" im Raid-Fenster, Tutorial immer Tag

**Files:**
- Modify: `Assets/_Project/Scripts/UI/Hub/Windows/RaidWindow.cs` (Feld oben, `Detail()` ab Zeile 83, neue Methode `TimeChoice()`)
- Modify: `Assets/_Project/UI/Hub/HubScreen.uss` (nach der Regel `.rs-facts`)
- Modify: `Assets/_Project/Scripts/Hub/HubController.cs:87`

**Interfaces:**
- Consumes: `RaidTime`, `RaidTimeChoice.Current`, `RaidTimeChoice.StartHourOf` aus Task 3; `UiKit.Div(params string[])`, `UiKit.Text(string, params string[])`, `UiKit.Btn(string, Action, params string[])` (liefert `Button`); die bestehenden Klassen `segments`, `segment`, `selected` (Muster in `SettingsWindow.ChoiceRow`) und `rs-fact-label`, `rs-fact-value`.

- [ ] **Step 1: Zustand im `RaidWindow`**

In `RaidWindow.cs` unter `RaidMap selected = RaidMaps.All[0];` einfügen:
```csharp
        // starts from the last pick of this session
        RaidTime time = RaidTimeChoice.Current;
```

- [ ] **Step 2: Umschaltzeile bauen**

In `RaidWindow.cs` direkt vor `static VisualElement Fact(string label, string value)` einfügen:
```csharp
        // Day or night for the raid that is about to start.
        VisualElement TimeChoice()
        {
            var row = UiKit.Div("rs-time");
            row.Add(UiKit.Text("TIME", "rs-fact-label"));

            var hint = UiKit.Text(StartsAt(time), "rs-fact-value");
            var group = UiKit.Div("segments");
            RaidTime[] options = { RaidTime.Day, RaidTime.Night };
            var buttons = new Button[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                RaidTime option = options[i];
                int index = i;
                buttons[i] = UiKit.Btn(option.ToString(), () =>
                {
                    time = option;
                    for (int k = 0; k < buttons.Length; k++)
                        buttons[k].EnableInClassList("selected", k == index);
                    hint.text = StartsAt(option);
                }, "segment");
                buttons[i].EnableInClassList("selected", option == time);
                group.Add(buttons[i]);
            }

            row.Add(group);
            row.Add(hint);
            return row;
        }

        static string StartsAt(RaidTime option) => $"Starts {RaidTimeChoice.StartHourOf(option):00}:00";
```

- [ ] **Step 3: Umschalter einbauen und Deploy setzt die Wahl**

In `Detail()` die Zeilen
```csharp
            var equipment = Ctx.State.Equipment;
            bool armed = equipment.Weapon != null;
            var go = UiKit.Btn(map.Available ? "Deploy" : "Coming soon", () => LoadingScreen.Load(map.Scene), "btn-primary", "btn-big");
```
ersetzen durch:
```csharp
            detail.Add(TimeChoice());

            var equipment = Ctx.State.Equipment;
            bool armed = equipment.Weapon != null;
            var go = UiKit.Btn(map.Available ? "Deploy" : "Coming soon", () =>
            {
                RaidTimeChoice.Current = time;
                LoadingScreen.Load(map.Scene);
            }, "btn-primary", "btn-big");
```
(`using Dustline.Raid;` steht schon oben in der Datei.)

- [ ] **Step 4: Stil der Zeile**

In `Assets/_Project/UI/Hub/HubScreen.uss` direkt unter die Regel `.rs-facts { margin-bottom: 8px; }` einfügen:
```css
.rs-time { flex-direction: row; align-items: center; margin-bottom: 10px; }
.rs-time .rs-fact-label { margin-right: 16px; }
.rs-time .segments .segment:first-child { margin-left: 0; }
.rs-time .rs-fact-value { margin-left: 18px; }
```

- [ ] **Step 5: Tutorial-Raid setzt immer Tag**

In `Assets/_Project/Scripts/Hub/HubController.cs` die Zeilen
```csharp
            if (!state.TutorialDone)
                Dustline.UI.LoadingScreen.Load(Core.SceneNames.Raid);
```
ersetzen durch:
```csharp
            if (!state.TutorialDone)
            {
                // the tutorial raid is always by day, whatever was picked before
                Dustline.Raid.RaidTimeChoice.Current = Dustline.Raid.RaidTime.Day;
                Dustline.UI.LoadingScreen.Load(Core.SceneNames.Raid);
            }
```

- [ ] **Step 6: Kompilieren und Tests laufen lassen**

Run: `~/.unity/bin/unity recompile`, warten bis `compiling: false`, dann `~/.unity/bin/unity command test run --mode editor`.
Expected: keine Compile-Fehler, alle Tests grün (inklusive der bestehenden `HubLayoutTests` o. ä.).

- [ ] **Step 7: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/UI/Hub/Windows/RaidWindow.cs Assets/_Project/UI/Hub/HubScreen.uss Assets/_Project/Scripts/Hub/HubController.cs
git commit -m "$(cat <<'EOF'
feat: pick day or night on the raid screen

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
EOF
)"
```

---

### Task 6: Play-Mode-Prüfung und Abstimmung der Looks

**Files:**
- Ändern nur bei Bedarf: Zahlen in `Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs` (danach Tests aus Task 2 erneut laufen lassen)

Der Editor ist von den Peers mitbenutzt (Suburbs-Builder schreibt Szenen). **Vorher Orhan fragen**, ob der Editor gerade frei ist und welche Szene offen sein darf. Keine Szene auf der Platte ändern, keine Szene speichern. Play Mode nur mit "run in background", sonst sind Screenshots veraltet (siehe `docs/next-session.md`).

- [ ] **Step 1: Freigabe holen**

Orhan fragen: "Ist der Editor frei für einen Play-Mode-Test? Ich öffne Valeria (`Raid.unity`) und, wenn kein Peer gerade baut, Suburbs." Auf Antwort warten.

- [ ] **Step 2: Valeria prüfen (Nacht-Wahl)**

Ablauf: Raid.unity öffnen, Play Mode starten, Objekt "Cheat Mode" wählen, `hour` auf 13 stellen, "Set Hour" drücken, Screenshot. Wiederholen für 19.5, 23, 5.5:
```bash
~/.unity/bin/unity command capture game_view --output-path "$TMPDIR/dn_valeria_13.png"
```
(Pfad je Uhrzeit ändern, bei Bedarf Scratchpad-Ordner nutzen.) Erwartet:
- 13:00 sieht aus wie vor dem Umbau (Vergleich mit einem Screenshot ohne Zyklus ist nicht nötig, der Anker ist die `SceneLook`-Zahl).
- 19:30 warm-orange, lange Schatten, Schattenrichtung unverändert.
- 23:00 blau, deutlich dunkler, aber Spieler, Gegner, Container und Beute klar erkennbar.
- 05:30 rosa-orange, Übergang zum Tag.
- Keine Fehler in der Konsole (`unity command console get`, o. ä.).

- [ ] **Step 3: Uhr läuft von selbst**

Im Play Mode `hour` auf 18 stellen, "Set Hour", 60 Sekunden warten, im Inspector des Objekts "Day Night Cycle" bzw. per Log prüfen: Uhr steht bei etwa 18,5. Prüfen, dass sich das Licht dabei sichtbar, aber ohne Ruckeln ändert.

- [ ] **Step 4: Raid-Fenster und echte Wahl prüfen**

Aus dem Camp (`Boot` oder `Base`) das Raid-Fenster öffnen: "Day" ist gewählt, Hinweis "Starts 13:00". "Night" antippen: Hinweis "Starts 22:00", Knopf "Night" orange. "Deploy" wählen. Im Raid: Hour steht kurz nach 22:00 (Cheat-Mode-Objekt oder Log), Look ist Nacht. Raid verlassen, Fenster neu öffnen: "Night" ist noch gewählt (Sitzungswahl). Screenshot des Fensters bei 2340x1080 prüfen: Zeile überlappt nichts, "Deploy" bleibt sichtbar.

- [ ] **Step 5: Suburbs prüfen (nur wenn der Editor frei ist)**

Gleicher Ablauf wie Step 2 auf `Raid_Suburbs` über "Raid > Tungelheim Suburbs > Deploy". Zusätzlich beurteilen: lange Abend-/Morgenschatten über Wegen und Cutaway-Räumen (Spec-Risiko). Wirken Schatten bei 15° bis 25° störend, `MinSunPitch` und die Pitch-Werte von `Dawn` und `Evening` anheben und `MinSunPitch` entsprechend setzen.

- [ ] **Step 6: Tutorial-Raid prüfen**

Im Spielstand-losen Zustand (oder mit dem Schalter für frischen Start, siehe `docs/next-session.md`, Abschnitt "Wichtig beim Testen") den Tutorial-Raid starten, nachdem vorher "Night" gewählt war: Raid beginnt bei 13:00. Den Spielstand vorher sichern, wie in der Übergabe beschrieben, und danach zurückspielen.

- [ ] **Step 7: Werte nachziehen und committen, falls nötig**

Wurden Keyframe-Zahlen geändert: `~/.unity/bin/unity recompile`, dann `~/.unity/bin/unity command test run --mode editor` (Tag-Anker-Test muss weiter grün sein).
```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add Assets/_Project/Scripts/Raid/DayNight/SkyKeyframes.cs
git commit -m "$(cat <<'EOF'
fix: tune the sky keyframes after the play mode check

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
EOF
)"
```
Wurde nichts geändert, entfällt der Commit.

---

### Task 7: Übergabe aktualisieren

**Files:**
- Modify: `docs/next-session.md` (neuer Abschnitt ganz oben unter "# Übergabe: hier weitermachen" und der Einleitung)

- [ ] **Step 1: Abschnitt einfügen**

Direkt vor `## Stand 20.12., Mac: Tungelheim Suburbs, Greybox (Meilenstein 1)` einfügen (Inhalt an das tatsächliche Ergebnis aus Task 6 anpassen, keine Platzhalter stehen lassen):
```markdown
## Stand 20.12., Mac: Tag-Nacht-Zyklus, Teil 1 (Zyklus und Optik)

- Spec: `docs/superpowers/specs/2026-12-20-day-night-cycle-design.md`, Plan: `docs/superpowers/plans/2026-12-20-day-night-cycle.md`. Nicht gepusht. EditMode-Tests grün.
- Im Raid-Fenster wählt der Spieler "Day" (Start 13:00) oder "Night" (Start 22:00). Die Uhr läuft im Raid weiter (1 Min real = 30 Min Spiel) und steuert Sonne/Mond, Ambient, Exposure und Farbtemperatur. Gilt für Valeria und Suburbs, nicht fürs Camp. Tutorial-Raid ist immer Tag.
- Code: `Scripts/Raid/DayNight/` (`TimeOfDay`, `SkyKeyframes`, `RaidTimeChoice`, `DayNightCycle`). `DayNightCycle` legt sich selbst an (nur wo ein `RaidManager` ist) und schreibt jede Spielminute nach `SceneLook`. Keine Szene wurde geändert.
- Prüfen: im Play Mode am Objekt "Cheat Mode" das Feld "Hour" einstellen und "Set Hour" drücken.
- Schattenrichtung bleibt fest (Yaw 100°), nur die Höhe wechselt. Keyframe-Zahlen sind Startwerte (im Play Mode abgestimmt, geänderte Werte hier nennen, oder "unverändert").
- Der Tag-Anker-Test pinnt die Keyframe-Werte an die `SceneLook`-Zahlen als Literale. Ändert jemand `SceneLook.cs`, muss `SkyKeyframes.Day` von Hand nachgezogen werden.
- **Offen:** Teil 2 (Taschenlampe, Laternen und Feuertonnen nachts, dunklere Nacht) und Teil 3 (stärkere Gegner, besserer Loot, XP-Aufschlag bei Nacht) brauchen je einen eigenen Spec. Keine Uhr im HUD.

```

- [ ] **Step 2: Commit**

```bash
cd /Users/otigo_mac/Desktop/Escape_Dustline
git add docs/next-session.md
git commit -m "$(cat <<'EOF'
docs: handoff for the day-night cycle, part 1

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
EOF
)"
```

- [ ] **Step 3: Nicht pushen**

Orhan Bescheid geben: Commits liegen lokal, Push nur auf sein ausdrückliches Okay (gilt für die Commits dieses Plans, nicht für spätere).

---

## Selbstprüfung gegen den Spec

| Spec-Anforderung | Task |
|---|---|
| `TimeOfDay`, Faktor 30, Wrap, `IsNight` | 1 |
| `SkyKeyframes`/`SkyState`, Interpolation über Mitternacht, Tag-Anker, Pitch ≥ 15°, feste Yaw | 2 |
| `RaidTimeChoice`, Standard `Day`, Startstunden 13/22, Fallback | 3 |
| `DayNightCycle`: Auto-Start nur mit `RaidManager`, Licht/`RenderSettings`/Volume, Schreiben nur bei merklicher Änderung, Pause/Raid-Ende, Fehlerfälle (kein Licht, kein Volume) | 4 |
| `CheatMode`-Feld "Hour" | 4 |
| `RaidWindow` Umschalter, Hinweis "Starts 13:00 / 22:00", Deploy setzt Wahl | 5 |
| Tutorial immer Tag | 5 |
| Tests (Faktor, Wrap, `IsNight`, Keyframe-Treffer, Mittelwert, Mitternacht, NaN, Tag-Anker, Standard `Day`) | 1, 2, 3 |
| Play-Mode-Prüfung, 4 Uhrzeiten, beide Maps, Erkennbarkeit bei Nacht, Schattenrisiko | 6 |
| Übergabe | 7 |
| Handy-Budget: keine neuen Lichter/Draw Calls | durch Aufbau erfüllt (nur Zuweisungen) |
