using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Checkpoint Zero. The journey is also one through the light: cold and blue at the end of the queue, pale before
    // the wall, clear in the strip, and on the other side it is spring. The sky follows the player from west to east
    // (Tint), slow enough that nobody sees it change. Over the queue hang smoke and haze, in the strip poppy petals fly, over
    // the river lies mist, behind it cherry blossom comes down. Sits on the level root (CheckpointBuilder) and finds its marks
    // (Light_*) among the children. Four real lights, always at the marks next to the player, at night and in rooms. No
    // colliders, nothing that touches the fight.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CheckpointAmbience : MonoBehaviour
    {
        // of the six lights of the map (design, section 4) two are left for alarm and events
        public const int Lights = 4;
        // of the 250 particles of the map
        public const int MaxParticles = 110;
        const float PickEvery = 0.4f, FadeSpeed = 3f, LampRange = 8.5f, LampPower = 4.5f;
        // how far the player walks until the sky is asked again, and how long the way from one light to the next takes at least
        const float SkyStep = 2f, SkyEvery = 0.5f;
        const float HazeRate = 0.7f, HazeLife = 8f, PetalRate = 5f, PetalLife = 7f, MistRate = 1.6f, MistLife = 9f;

        // What a place says to whoever stands near it: a sound of Sfx, how far one hears it, the seconds between two of them.
        public readonly struct Voice
        {
            public readonly string Sound;
            public readonly Vector3 At;
            public readonly float Reach, From, To, Volume, Pitch;

            public Voice(string sound, float x, float y, float z, float reach, float from, float to, float volume, float pitch)
            {
                Sound = sound;
                At = new Vector3(x, y, z);
                Reach = reach;
                From = from;
                To = to;
                Volume = volume;
                Pitch = pitch;
            }
        }

        // Quiet and rare: steps and shots are always louder.
        public static readonly Voice[] Voices =
        {
            // the pump of Pump Yard has never stopped dripping
            new Voice("metal_drip", -114.6f, 1f, 39.4f, 14f, 3f, 7f, 0.3f, 1.1f),
            // the number board turns, and it is still 0
            new Voice("flap_board", -97.8f, 2f, 21.6f, 16f, 14f, 26f, 0.35f, 1f),
            new Voice("flap_board", -56f, 3f, 40f, 18f, 18f, 32f, 0.3f, 0.85f),
            // wind turns the carousel a hand's width
            new Voice("trap_creak", -61f, 2f, -49f, 16f, 9f, 18f, 0.35f, 0.7f),
            // the breach still works
            new Voice("crane_groan", -23f, 5f, -50f, 18f, 16f, 30f, 0.25f, 0.6f),
            // the wind over the poppies, on both sides of the road
            new Voice("storm_gust", 17f, 2f, -45f, 34f, 12f, 24f, 0.22f, 1.15f),
            new Voice("storm_gust", 17f, 2f, 28f, 34f, 13f, 25f, 0.22f, 1.05f),
            // the mill has nothing to grind, the wheel at the fair nobody to lift
            new Voice("trap_creak", 2f, 8f, -66f, 24f, 11f, 22f, 0.3f, 0.6f),
            new Voice("trap_creak", 78.6f, 6f, 72.8f, 22f, 12f, 24f, 0.28f, 0.85f),
            // the chapel
            new Voice("furnace_bell", 113f, 9f, -61f, 34f, 24f, 45f, 0.25f, 1.25f),
        };

        // One light of the way: at this x the sun, sky, horizon and ground lean to these colours.
        public readonly struct Stage
        {
            public readonly float X, Sun, Blend;
            public readonly Color SunColor, Sky, Horizon, Ground;

            public Stage(float x, float sun, float blend, Color sunColor, Color sky, Color horizon, Color ground)
            {
                X = x;
                Sun = sun;
                Blend = blend;
                SunColor = sunColor;
                Sky = sky;
                Horizon = horizon;
                Ground = ground;
            }
        }

        static readonly Stage[] stages =
        {
            // a morning that does not get going
            new Stage(-120f, 0.8f, 0.55f, new Color(0.78f, 0.86f, 1f), new Color(0.5f, 0.6f, 0.74f), new Color(0.6f, 0.68f, 0.76f), new Color(0.32f, 0.35f, 0.38f)),
            // concrete and floodlight
            new Stage(-40f, 0.92f, 0.45f, new Color(0.95f, 0.95f, 0.94f), new Color(0.58f, 0.65f, 0.72f), new Color(0.7f, 0.72f, 0.72f), new Color(0.38f, 0.38f, 0.37f)),
            // wind, clear air, too much red
            new Stage(10f, 1f, 0.4f, new Color(1f, 0.93f, 0.82f), new Color(0.55f, 0.68f, 0.82f), new Color(0.82f, 0.78f, 0.72f), new Color(0.42f, 0.38f, 0.32f)),
            // spring
            new Stage(84f, 1.08f, 0.6f, new Color(1f, 0.87f, 0.68f), new Color(0.56f, 0.71f, 0.86f), new Color(0.98f, 0.82f, 0.74f), new Color(0.46f, 0.43f, 0.32f)),
        };

        static readonly Color LampColor = new Color(1f, 0.82f, 0.52f);
        static readonly Vector3 AirBox = new Vector3(28f, 2.5f, 28f);

        sealed class Lamp
        {
            public Light Light;
            public int Mark = -1, Next = -1;
            public float Shown;
        }

        readonly List<Vector3> marks = new List<Vector3>();
        readonly Lamp[] lamps = new Lamp[Lights];
        readonly int[] nearest = new int[Lights];
        readonly float[] distance = new float[Lights];
        System.Func<SkyState, SkyState> sky;
        ParticleSystem haze, poppies, blossom, mist;
        Transform player;
        Material particles;
        float nextPick, nextSky, shownX = -120f;
        bool night, indoors;
        readonly float[] nextVoice = new float[Voices.Length];

        // particles in the air at once: poppy petals and cherry blossom never fly at the same place
        public static float MostParticles => HazeRate * HazeLife + 2f * PetalRate * PetalLife + MistRate * MistLife + CheckpointLife.SmokeRate * CheckpointLife.SmokeLife;

        public static Stage StageAt(float x)
        {
            if (x <= stages[0].X)
                return stages[0];
            for (int i = 1; i < stages.Length; i++)
                if (x < stages[i].X)
                {
                    Stage a = stages[i - 1], b = stages[i];
                    float t = Mathf.InverseLerp(a.X, b.X, x);
                    return new Stage(x, Mathf.Lerp(a.Sun, b.Sun, t), Mathf.Lerp(a.Blend, b.Blend, t), Color.Lerp(a.SunColor, b.SunColor, t), Color.Lerp(a.Sky, b.Sky, t),
                        Color.Lerp(a.Horizon, b.Horizon, t), Color.Lerp(a.Ground, b.Ground, t));
                }
            return stages[stages.Length - 1];
        }

        // The sky over a place of the map, by its x. Night stays night, on both sides.
        public static SkyState Tint(SkyState s, float x)
        {
            Stage at = StageAt(x);
            float day = 1f - Mathf.Clamp01(s.Darkness), blend = at.Blend * day;
            s.SunColor = Color.Lerp(s.SunColor, at.SunColor, blend);
            s.SunIntensity *= Mathf.Lerp(1f, at.Sun, day);
            s.AmbientSky = Color.Lerp(s.AmbientSky, at.Sky, blend);
            s.AmbientEquator = Color.Lerp(s.AmbientEquator, at.Horizon, blend);
            s.AmbientGround = Color.Lerp(s.AmbientGround, at.Ground, blend);
            return s;
        }

        public enum Air { Haze, Poppies, Mist, Blossom }

        // What is in the air at a place under the open sky. Mist lies on both banks, together with what else flies there.
        public static bool Has(Air air, float x)
        {
            switch (air)
            {
                case Air.Haze: return x < CheckpointPlan.WallWest;
                case Air.Poppies: return x > CheckpointPlan.WallEast && x < CheckpointPlan.RiverWest;
                case Air.Mist: return x > CheckpointPlan.RiverWest - 14f && x < CheckpointPlan.RiverEast + 12f;
                default: return x > CheckpointPlan.RiverEast;
            }
        }

        SkyState Look(SkyState s) => Tint(s, shownX);

        void OnEnable()
        {
            DayNightCycle.DarknessChanged += OnDarkness;
            // another look that is already there stays
            if (MapSky.Modifier == null)
                MapSky.Modifier = sky = Look;
            DayNightCycle.Instance?.Refresh();
        }

        void OnDisable()
        {
            DayNightCycle.DarknessChanged -= OnDarkness;
            if (sky != null && MapSky.Modifier == sky)
                MapSky.Modifier = null;
            sky = null;
        }

        void OnDestroy()
        {
            if (particles != null)
                Destroy(particles);
        }

        void OnDarkness(float darkness) => night = NightLights.On(darkness);

        // Lamps for a room or a place. What glows, blinks or signals (Light_Window, _Red, _Green, _Scan ...) has its own light or none.
        public static bool IsLamp(string name) => name.StartsWith("Light_Lamp") || name.StartsWith("Light_Counter") || name.StartsWith("Light_Oven");

        void Start()
        {
            night = NightLights.On(DayNightCycle.CurrentDarkness);
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            if (player != null)
            {
                shownX = player.position.x;
                DayNightCycle.Instance?.Refresh();
            }
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (IsLamp(t.name) && t.TryGetComponent(out Renderer r))
                    AddMark(r.bounds.center);
            for (int i = 0; i < Voices.Length; i++)
                nextVoice[i] = Time.time + Random.Range(1f, Voices[i].To);
            for (int i = 0; i < Lights; i++)
                lamps[i] = new Lamp { Light = MakeLight(i) };
            var source = Resources.Load<Material>("Fx/CampParticle");
            if (source != null)
                particles = new Material(source);
            CheckpointLife.Create(transform, player, particles);
            if (particles == null)
                return;
            haze = AmbientParticles.Create(transform, "Haze", transform.position, HazeRate, HazeLife, 0.05f, 2.4f, new Color(0.72f, 0.77f, 0.84f, 0.06f), AirBox, particles, new Vector2(0.3f, 0.1f));
            // petals sail to the north east, away from the camera: low and quick in the strip, from the trees on the other side
            poppies = AmbientParticles.Create(transform, "Poppy Petals", transform.position, PetalRate, PetalLife, 0.12f, 0.1f, new Color(0.85f, 0.2f, 0.15f, 0.9f), AirBox, particles, new Vector2(1.1f, 0.5f));
            blossom = AmbientParticles.Create(transform, "Blossom", transform.position, PetalRate, PetalLife, -0.6f, 0.11f, new Color(0.98f, 0.78f, 0.83f, 0.9f), AirBox, particles, new Vector2(0.5f, 0.3f));
            mist = AmbientParticles.Create(transform, "River Mist", transform.position, MistRate, MistLife, 0.02f, 3.4f, new Color(0.88f, 0.92f, 0.94f, 0.09f), new Vector3(16f, 0.6f, 30f), particles, new Vector2(0.08f, -0.3f));
        }

        // lamps close together are one mark, a little lower than they hang so the light reaches the ground
        void AddMark(Vector3 lamp)
        {
            Vector3 at = lamp + Vector3.down * 0.5f;
            foreach (Vector3 m in marks)
                if ((m - at).sqrMagnitude < 2.2f * 2.2f)
                    return;
            marks.Add(at);
        }

        Light MakeLight(int number)
        {
            var go = new GameObject("Lamp Glow " + number);
            go.transform.SetParent(transform, false);
            var glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
            glow.color = LampColor;
            glow.range = LampRange;
            glow.enabled = false;
            return glow;
        }

        void Update()
        {
            if (player != null)
            {
                float feet = Storeys.Feet(player);
                var at = new Vector3(player.position.x, feet, player.position.z);
                Follow(haze, at + Vector3.up * 0.6f);
                Follow(poppies, at + Vector3.up * 0.9f);
                Follow(blossom, at + Vector3.up * 4f);
                // the mist stays with its river
                Follow(mist, new Vector3(CheckpointPlan.ZeroLineX, 0.4f, at.z));
                if (Time.time >= nextPick)
                {
                    nextPick = Time.time + PickEvery;
                    indoors = CheckpointLayout.Indoors(at);
                    if (night || indoors)
                        Pick(player.position);
                    Weather(at.x);
                    Speak(player.position);
                }
                if (Time.time >= nextSky && Mathf.Abs(at.x - shownX) > SkyStep)
                {
                    nextSky = Time.time + SkyEvery;
                    // whoever flies on the cable or steps out of a raid start sees the light follow, not jump
                    shownX = Mathf.MoveTowards(shownX, at.x, 8f);
                    DayNightCycle.Instance?.Refresh();
                }
            }

            bool on = player != null && (night || indoors);
            float step = FadeSpeed * Time.deltaTime;
            foreach (Lamp lamp in lamps)
            {
                if (lamp == null)
                    continue;
                // a lamp goes out before it moves on to another mark
                bool moves = lamp.Mark != lamp.Next;
                lamp.Shown = Mathf.MoveTowards(lamp.Shown, on && !moves && lamp.Mark >= 0 ? 1f : 0f, step);
                if (moves && lamp.Shown <= 0f)
                {
                    lamp.Mark = lamp.Next;
                    if (lamp.Mark >= 0)
                        lamp.Light.transform.position = marks[lamp.Mark];
                }
                bool lit = lamp.Shown > 0f;
                if (lamp.Light.enabled != lit)
                    lamp.Light.enabled = lit;
                if (lit)
                    lamp.Light.intensity = lamp.Shown * LampPower;
            }
        }

        static void Follow(ParticleSystem system, Vector3 at)
        {
            if (system != null)
                system.transform.position = at;
        }

        // A voice waits for somebody to hear it.
        void Speak(Vector3 ear)
        {
            for (int i = 0; i < Voices.Length; i++)
            {
                Voice v = Voices[i];
                if (Time.time < nextVoice[i] || (v.At - ear).sqrMagnitude > v.Reach * v.Reach)
                    continue;
                nextVoice[i] = Time.time + Random.Range(v.From, v.To);
                Audio.Sfx.Play(v.Sound, v.At, v.Volume, v.Pitch * Random.Range(0.95f, 1.05f));
            }
        }

        void Weather(float x)
        {
            Emit(haze, !indoors && Has(Air.Haze, x));
            Emit(poppies, !indoors && Has(Air.Poppies, x));
            Emit(blossom, !indoors && Has(Air.Blossom, x));
            Emit(mist, !indoors && Has(Air.Mist, x));
        }

        static void Emit(ParticleSystem system, bool on)
        {
            if (system == null)
                return;
            ParticleSystem.EmissionModule emission = system.emission;
            if (emission.enabled != on)
                emission.enabled = on;
        }

        // The marks next to the player, those of another storey last; a lamp that is at one of them already stays there.
        void Pick(Vector3 at)
        {
            int found = 0, floor = Storeys.FloorOf(Storeys.Feet(player));
            for (int m = 0; m < marks.Count; m++)
            {
                float dx = marks[m].x - at.x, dz = marks[m].z - at.z, d = dx * dx + dz * dz;
                if (Storeys.FloorOf(marks[m].y - 2f) != floor)
                    d += 400f;
                int place = found;
                while (place > 0 && distance[place - 1] > d)
                    place--;
                if (place >= Lights)
                    continue;
                for (int k = Mathf.Min(found, Lights - 1); k > place; k--)
                {
                    nearest[k] = nearest[k - 1];
                    distance[k] = distance[k - 1];
                }
                nearest[place] = m;
                distance[place] = d;
                found = Mathf.Min(found + 1, Lights);
            }

            foreach (Lamp lamp in lamps)
            {
                int kept = -1;
                for (int k = 0; k < found; k++)
                    if (lamp.Next >= 0 && nearest[k] == lamp.Next)
                        kept = k;
                if (kept >= 0)
                    nearest[kept] = -1;
                else
                    lamp.Next = -1;
            }
            int next = 0;
            foreach (Lamp lamp in lamps)
            {
                if (lamp.Next >= 0)
                    continue;
                while (next < found && nearest[next] < 0)
                    next++;
                if (next >= found)
                    return;
                lamp.Next = nearest[next++];
            }
        }
    }
}
