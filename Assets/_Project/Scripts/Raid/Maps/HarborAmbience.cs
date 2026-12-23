using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Rust Harbor. Each quarter has its own light: teal over the wet quays, pink and violet in Anchor Street, cold
    // blue at the aquarium, warm sand on the beach, steaming green in the jungle. The sky leans to it as the player walks (Tint),
    // slow enough that nobody sees it change. Over water and quays drifts sea mist, in the jungle pollen that glows at night,
    // over the beach fine sand, in Anchor Street steam. Sits on the level root and finds its marks (Light_*) among the children.
    // Four real lights, always at the marks next to the player, in the colour of what glows there. No colliders, nothing that
    // touches the fight. The voices are the sounds places make by themselves.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HarborAmbience : MonoBehaviour
    {
        // of the six lights of the map (design, section 5) two are left for events and the lighthouse
        public const int Lights = 4;
        // of the 250 particles of the map
        public const int MaxParticles = 110;
        const float PickEvery = 0.4f, FadeSpeed = 3f, LampRange = 8.5f, LampPower = 4.5f;
        // how far the player walks until the sky is asked again, and how long that takes at least
        const float SkyStep = 2f, SkyEvery = 0.5f;
        const float MistRate = 1.4f, MistLife = 9f, PollenRate = 5f, PollenLife = 7f, SandRate = 5f, SandLife = 5f, SteamRate = 1.2f, SteamLife = 6f;

        // ----- sounds -----

        // What a place says to whoever stands near it. Quiet and rare: steps and shots are always louder. The names that begin
        // with harbor_ are new; until they are recorded the place is silent.
        public static readonly CheckpointAmbience.Voice[] Voices =
        {
            // the hulls lean on the quay and complain about it
            new CheckpointAmbience.Voice("harbor_hull_groan", -30f, 1f, -32f, 26f, 14f, 28f, 0.3f, 0.9f),
            new CheckpointAmbience.Voice("harbor_hull_groan", 12f, 1f, -32f, 24f, 16f, 31f, 0.28f, 1f),
            // water under the planks, against the mole, against the steps
            new CheckpointAmbience.Voice("harbor_water_lap", -90f, 0f, 62f, 26f, 4f, 9f, 0.3f, 1f),
            new CheckpointAmbience.Voice("harbor_water_lap", -74f, 0f, 14f, 20f, 5f, 10f, 0.28f, 0.9f),
            new CheckpointAmbience.Voice("harbor_water_lap", 24f, 0f, 0f, 20f, 5f, 11f, 0.28f, 1.05f),
            new CheckpointAmbience.Voice("harbor_water_lap", -44f, 0f, 14f, 20f, 5f, 11f, 0.26f, 1.1f),
            // a bell buoy off the mole
            new CheckpointAmbience.Voice("harbor_buoy_bell", -112f, 0f, 2f, 46f, 13f, 27f, 0.3f, 1f),
            // ropes and planks of the stilt village
            new CheckpointAmbience.Voice("trap_creak", -84f, 1f, 46f, 18f, 9f, 19f, 0.3f, 0.75f),
            // the ice of the market melts and drips, for years
            new CheckpointAmbience.Voice("metal_drip", -43f, 1f, 46f, 15f, 4f, 9f, 0.28f, 1.15f),
            // the signs of Anchor Street hum and flicker
            new CheckpointAmbience.Voice("harbor_neon_buzz", 0f, 3f, 46f, 14f, 6f, 13f, 0.24f, 1f),
            new CheckpointAmbience.Voice("harbor_neon_buzz", 12f, 3f, 68f, 14f, 7f, 15f, 0.24f, 1.12f),
            // the karaoke machine plays the first two bars and waits for somebody
            new CheckpointAmbience.Voice("harbor_karaoke_waits", 6f, 2f, 56f, 20f, 26f, 48f, 0.26f, 1f),
            // the church of the sailors
            new CheckpointAmbience.Voice("furnace_bell", 8f, 10f, 86f, 32f, 28f, 50f, 0.22f, 1.3f),
            // the pumps of the aquarium
            new CheckpointAmbience.Voice("harbor_tank_bubbles", 65f, 2f, 72f, 20f, 5f, 11f, 0.3f, 1f),
            new CheckpointAmbience.Voice("harbor_whale_song", 65f, 6f, 62f, 18f, 24f, 44f, 0.24f, 1f),
            // sheet metal of Boxtown in the sun
            new CheckpointAmbience.Voice("harbor_box_ping", 52f, 3f, 14f, 18f, 9f, 20f, 0.26f, 1f),
            new CheckpointAmbience.Voice("harbor_box_ping", 74f, 3f, 32f, 18f, 11f, 22f, 0.26f, 0.88f),
            // the crane of the yard has nothing to lift
            new CheckpointAmbience.Voice("crane_groan", -48f, 6f, -44f, 26f, 18f, 34f, 0.24f, 0.65f),
            new CheckpointAmbience.Voice("storm_gust", -86f, 1f, -72f, 34f, 13f, 26f, 0.2f, 1.1f),
            new CheckpointAmbience.Voice("harbor_wreck_moan", -78f, 2f, -84f, 22f, 15f, 30f, 0.26f, 1f),
            // the cold store of the cannery never got the message
            new CheckpointAmbience.Voice("steam_hiss", 14f, 2f, -60f, 16f, 11f, 22f, 0.2f, 0.8f),
            new CheckpointAmbience.Voice("metal_drip", 4f, 1f, -80f, 14f, 4f, 10f, 0.26f, 0.95f),
            // the jungle: something calls, something falls
            new CheckpointAmbience.Voice("harbor_jungle_birds", 46f, 6f, -44f, 28f, 8f, 17f, 0.28f, 1f),
            new CheckpointAmbience.Voice("harbor_jungle_birds", 48f, 6f, -80f, 28f, 9f, 19f, 0.28f, 0.9f),
            new CheckpointAmbience.Voice("harbor_jungle_frogs", 36f, 0f, -60f, 20f, 7f, 15f, 0.24f, 1f),
            new CheckpointAmbience.Voice("harbor_fruit_drop", 52f, 1f, -30f, 18f, 16f, 34f, 0.26f, 1f),
        };

        // ----- the light of the quarters -----

        // The sun, sky, horizon and ground lean to these colours inside of Area and Fade meters around it.
        public readonly struct Mood
        {
            public readonly HarborZone Zone;
            public readonly Rect Area;
            public readonly float Sun, Blend;
            public readonly Color SunColor, Sky, Horizon, Ground;

            public Mood(HarborZone zone, Rect area, float sun, float blend, Color sunColor, Color sky, Color horizon, Color ground)
            {
                Zone = zone;
                Area = area;
                Sun = sun;
                Blend = blend;
                SunColor = sunColor;
                Sky = sky;
                Horizon = horizon;
                Ground = ground;
            }
        }

        public const float Fade = 14f;

        // wet quays, rust and teal: everywhere where nothing else is
        static readonly Mood quay = new Mood(HarborZone.Basin, default, 0.96f, 0.4f, new Color(1f, 0.92f, 0.82f), new Color(0.46f, 0.64f, 0.68f), new Color(0.7f, 0.74f, 0.7f), new Color(0.36f, 0.35f, 0.33f));

        static readonly Mood[] moods =
        {
            new Mood(HarborZone.StiltVillage, HarborPlan.StiltVillage, 0.95f, 0.45f, new Color(1f, 0.88f, 0.74f), new Color(0.55f, 0.68f, 0.72f), new Color(0.86f, 0.77f, 0.66f), new Color(0.36f, 0.38f, 0.36f)),
            new Mood(HarborZone.AnchorStreet, HarborPlan.AnchorStreet, 0.78f, 0.62f, new Color(1f, 0.74f, 0.84f), new Color(0.55f, 0.46f, 0.74f), new Color(0.86f, 0.52f, 0.7f), new Color(0.36f, 0.3f, 0.4f)),
            new Mood(HarborZone.Aquarium, HarborPlan.Aquarium, 0.74f, 0.62f, new Color(0.74f, 0.88f, 1f), new Color(0.38f, 0.56f, 0.78f), new Color(0.5f, 0.68f, 0.82f), new Color(0.26f, 0.32f, 0.4f)),
            new Mood(HarborZone.Boxtown, HarborPlan.Boxtown, 1.04f, 0.42f, new Color(1f, 0.9f, 0.72f), new Color(0.56f, 0.68f, 0.78f), new Color(0.92f, 0.78f, 0.6f), new Color(0.44f, 0.38f, 0.32f)),
            new Mood(HarborZone.CuttersBeach, HarborPlan.CuttersBeach, 1.08f, 0.58f, new Color(1f, 0.87f, 0.66f), new Color(0.58f, 0.7f, 0.8f), new Color(1f, 0.83f, 0.62f), new Color(0.52f, 0.44f, 0.32f)),
            new Mood(HarborZone.FishFactory, HarborPlan.FishFactory, 0.86f, 0.45f, new Color(0.88f, 0.94f, 0.98f), new Color(0.52f, 0.64f, 0.72f), new Color(0.68f, 0.76f, 0.78f), new Color(0.34f, 0.37f, 0.38f)),
            new Mood(HarborZone.Jungle, HarborPlan.Jungle, 0.84f, 0.62f, new Color(1f, 0.95f, 0.7f), new Color(0.42f, 0.64f, 0.48f), new Color(0.66f, 0.78f, 0.46f), new Color(0.24f, 0.34f, 0.2f)),
        };

        static float DistanceTo(Rect r, Vector2 p) =>
            new Vector2(Mathf.Max(0f, r.xMin - p.x, p.x - r.xMax), Mathf.Max(0f, r.yMin - p.y, p.y - r.yMax)).magnitude;

        static float Weight(Rect area, Vector2 p) => Mathf.SmoothStep(0f, 1f, 1f - DistanceTo(area, p) / Fade);

        public static Mood MoodAt(Vector2 p)
        {
            Mood now = quay;
            foreach (Mood to in moods)
            {
                float t = Weight(to.Area, p);
                if (t > 0f)
                    now = new Mood(t > 0.5f ? to.Zone : now.Zone, default, Mathf.Lerp(now.Sun, to.Sun, t), Mathf.Lerp(now.Blend, to.Blend, t), Color.Lerp(now.SunColor, to.SunColor, t),
                        Color.Lerp(now.Sky, to.Sky, t), Color.Lerp(now.Horizon, to.Horizon, t), Color.Lerp(now.Ground, to.Ground, t));
            }
            return now;
        }

        // The sky over a place of the map. Night stays night.
        public static SkyState Tint(SkyState s, Vector2 p)
        {
            Mood at = MoodAt(p);
            float day = 1f - Mathf.Clamp01(s.Darkness), blend = at.Blend * day;
            s.SunColor = Color.Lerp(s.SunColor, at.SunColor, blend);
            s.SunIntensity *= Mathf.Lerp(1f, at.Sun, day);
            s.AmbientSky = Color.Lerp(s.AmbientSky, at.Sky, blend);
            s.AmbientEquator = Color.Lerp(s.AmbientEquator, at.Horizon, blend);
            s.AmbientGround = Color.Lerp(s.AmbientGround, at.Ground, blend);
            return s;
        }

        // ----- the air -----

        public enum Air { Mist, Pollen, Sand, Steam }

        // What is in the air at a place under the open sky: at most one kind besides the smoke of HarborDressingLife. The grove
        // stays clear, its warnings must be read.
        public static bool Has(Air air, Vector2 p)
        {
            if (HarborPlan.InArena(new Vector3(p.x, 0f, p.y)))
                return false;
            switch (air)
            {
                case Air.Pollen: return HarborPlan.Jungle.Contains(p);
                case Air.Sand: return HarborPlan.CuttersBeach.Contains(p);
                case Air.Steam: return HarborPlan.AnchorStreet.Contains(p);
                default: return DistanceTo(HarborPlan.Basin, p) < 14f || DistanceTo(HarborPlan.Mouth, p) < 3f || HarborPlan.StiltVillage.Contains(p) || HarborPlan.Mole.Contains(p);
            }
        }

        // the most of them that are in the air at once: one kind still falls while the next one begins
        public static float MostParticles => PollenRate * PollenLife + SandRate * SandLife + MistRate * MistLife + SteamRate * SteamLife + HarborDressingLife.SmokeRate * HarborDressingLife.SmokeLife;

        // ----- lamps -----

        static readonly Color warm = new Color(1f, 0.82f, 0.52f), pink = new Color(1f, 0.42f, 0.72f), jelly = new Color(0.46f, 0.8f, 1f), spore = new Color(0.72f, 1f, 0.42f);

        // The light a mark gives. False: what glows, blinks or signals there has its own light or none (Light_Windows, Light_Lamp
        // of the lighthouse is LighthouseLamp's).
        public static bool Glow(string name, out Color color)
        {
            color = warm;
            if (name.StartsWith("Light_Neon") || name.StartsWith("Light_Herring"))
                color = pink;
            else if (name.StartsWith("Light_Jelly"))
                color = jelly;
            else if (name.StartsWith("Light_Spore"))
                color = spore;
            else
                return name.StartsWith("Light_Lamp") || name.StartsWith("Light_Lantern") || name.StartsWith("Light_Oven") || name.StartsWith("Light_Fire");
            return true;
        }

        sealed class Lamp
        {
            public Light Light;
            public int Mark = -1, Next = -1;
            public float Shown;
        }

        readonly List<(Vector3 at, Color color)> marks = new List<(Vector3, Color)>();
        readonly Lamp[] lamps = new Lamp[Lights];
        readonly int[] nearest = new int[Lights];
        readonly float[] distance = new float[Lights];
        readonly float[] nextVoice = new float[Voices.Length];
        static readonly Vector3 airBox = new Vector3(28f, 2.5f, 28f);
        System.Func<SkyState, SkyState> sky;
        ParticleSystem mist, pollen, sand, steam;
        Transform player;
        Material particles;
        Vector2 shown;
        float nextPick, nextSky;
        bool night, indoors;

        SkyState Look(SkyState s) => Tint(s, shown);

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

        void Start()
        {
            night = NightLights.On(DayNightCycle.CurrentDarkness);
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            if (player != null)
            {
                shown = new Vector2(player.position.x, player.position.z);
                DayNightCycle.Instance?.Refresh();
            }
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (Glow(t.name, out Color color) && t.TryGetComponent(out Renderer r) && !Lighthouse(r.bounds.center))
                    AddMark(r.bounds.center, color);
            for (int i = 0; i < Voices.Length; i++)
                nextVoice[i] = Time.time + Random.Range(1f, Voices[i].To);
            for (int i = 0; i < Lights; i++)
                lamps[i] = new Lamp { Light = MakeLight(i) };
            var source = Resources.Load<Material>("Fx/CampParticle");
            if (source != null)
                particles = new Material(source);
            HarborDressingLife.Create(transform, player, particles);
            if (particles == null)
                return;
            mist = AmbientParticles.Create(transform, "Sea Mist", transform.position, MistRate, MistLife, 0.03f, 3f, new Color(0.84f, 0.92f, 0.92f, 0.08f), airBox, particles, new Vector2(0.35f, 0.15f));
            pollen = AmbientParticles.Create(transform, "Pollen", transform.position, PollenRate, PollenLife, 0.08f, 0.07f, new Color(0.86f, 0.98f, 0.5f, 0.85f), airBox, particles, new Vector2(0.15f, 0.1f));
            sand = AmbientParticles.Create(transform, "Drifting Sand", transform.position, SandRate, SandLife, 0.05f, 0.09f, new Color(0.9f, 0.78f, 0.56f, 0.55f), new Vector3(28f, 0.8f, 28f), particles, new Vector2(1.8f, 0.7f));
            steam = AmbientParticles.Create(transform, "Street Steam", transform.position, SteamRate, SteamLife, 0.25f, 1.7f, new Color(0.92f, 0.76f, 0.9f, 0.08f), airBox, particles, new Vector2(0.12f, 0.08f));
        }

        // the lamp up there belongs to LighthouseLamp
        static bool Lighthouse(Vector3 at) => at.y > 7f && (new Vector2(at.x, at.z) - new Vector2(HarborPlan.LighthouseAt.x, HarborPlan.LighthouseAt.z)).magnitude < 9f;

        // lamps close together are one mark, a little lower than they hang so the light reaches the ground
        void AddMark(Vector3 lamp, Color color)
        {
            Vector3 at = lamp + Vector3.down * 0.5f;
            foreach (var m in marks)
                if ((m.at - at).sqrMagnitude < 2.2f * 2.2f)
                    return;
            marks.Add((at, color));
        }

        Light MakeLight(int number)
        {
            var go = new GameObject("Lamp Glow " + number);
            go.transform.SetParent(transform, false);
            var glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.shadows = LightShadows.None;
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
                var flat = new Vector2(at.x, at.z);
                Follow(mist, at + Vector3.up * 0.4f);
                Follow(pollen, at + Vector3.up * 1.3f);
                Follow(sand, at + Vector3.up * 0.4f);
                Follow(steam, at + Vector3.up * 0.5f);
                if (Time.time >= nextPick)
                {
                    nextPick = Time.time + PickEvery;
                    indoors = HarborLayout.Indoors(at);
                    if (night || indoors)
                        Pick(player.position);
                    Emit(mist, !indoors && Has(Air.Mist, flat));
                    Emit(pollen, !indoors && Has(Air.Pollen, flat));
                    Emit(sand, !indoors && Has(Air.Sand, flat));
                    Emit(steam, !indoors && Has(Air.Steam, flat));
                    Speak(player.position);
                }
                if (Time.time >= nextSky && (flat - shown).sqrMagnitude > SkyStep * SkyStep)
                {
                    nextSky = Time.time + SkyEvery;
                    // whoever drives the boat sees the light follow, not jump
                    shown = Vector2.MoveTowards(shown, flat, 8f);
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
                    {
                        lamp.Light.transform.position = marks[lamp.Mark].at;
                        lamp.Light.color = marks[lamp.Mark].color;
                    }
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

        static void Emit(ParticleSystem system, bool on)
        {
            if (system == null)
                return;
            ParticleSystem.EmissionModule emission = system.emission;
            if (emission.enabled != on)
                emission.enabled = on;
        }

        // A voice waits for somebody to hear it.
        void Speak(Vector3 ear)
        {
            for (int i = 0; i < Voices.Length; i++)
            {
                CheckpointAmbience.Voice v = Voices[i];
                if (Time.time < nextVoice[i] || (v.At - ear).sqrMagnitude > v.Reach * v.Reach)
                    continue;
                nextVoice[i] = Time.time + Random.Range(v.From, v.To);
                Audio.Sfx.Play(v.Sound, v.At, v.Volume, v.Pitch * Random.Range(0.95f, 1.05f));
            }
        }

        // The marks next to the player, those of another storey last; a lamp that is at one of them already stays there.
        void Pick(Vector3 at)
        {
            int found = 0, floor = Storeys.FloorOf(Storeys.Feet(player));
            for (int m = 0; m < marks.Count; m++)
            {
                float dx = marks[m].at.x - at.x, dz = marks[m].at.z - at.z, d = dx * dx + dz * dz;
                if (Storeys.FloorOf(marks[m].at.y - 2f) != floor)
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
