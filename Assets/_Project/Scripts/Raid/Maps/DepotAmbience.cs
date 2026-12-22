using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Tungelheim Depot: a wet evening after the rain, low mist over the lines, steam from engines and pipes,
    // smoke over the fires, lamps at night. Sits on the level root (DepotBuilder) and finds its marks (Light*) among the
    // children. A few real lights are enough: they are always at the marks next to the player. No sounds, no colliders.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class DepotAmbience : MonoBehaviour
    {
        const int Lights = 6;
        const float PickEvery = 0.4f, FadeSpeed = 3f;
        const float LampRange = 9f, LampPower = 6.5f, FireRange = 6f, FirePower = 2.4f;

        static readonly Color SunTint = new Color(1f, 0.72f, 0.5f), SkyTint = new Color(0.42f, 0.5f, 0.62f);
        static readonly Color HorizonTint = new Color(0.62f, 0.52f, 0.5f), GroundTint = new Color(0.26f, 0.28f, 0.32f);
        static readonly Color LampColor = new Color(1f, 0.77f, 0.42f), FireColor = new Color(1f, 0.6f, 0.25f);

        // where steam comes from: x, height, z. Engines that were left under fire, cranes, pipes between the lines
        static readonly Vector3[] Steam =
        {
            new Vector3(-68.6f, 4.3f, 66f), new Vector3(-55f, 0.4f, 63.7f), new Vector3(-23f, 0.4f, 64f), new Vector3(-69f, 1.4f, -36.6f), new Vector3(71.4f, 1.6f, -4.6f),
            new Vector3(-62f, 0.6f, 34.6f), new Vector3(-6f, 0.2f, 7.5f), new Vector3(30f, 0.2f, 7.5f), new Vector3(60f, 0.2f, -24f), new Vector3(43.4f, 0.4f, 39.4f), new Vector3(61f, 0.4f, 52.4f), new Vector3(4f, 0.2f, -46.5f)
        };

        struct Mark
        {
            public Vector3 At;
            public bool Fire;
        }

        sealed class Lamp
        {
            public Light Light;
            public int Mark = -1, Next = -1;
            public float Shown;
        }

        readonly List<Mark> marks = new List<Mark>();
        readonly Lamp[] lamps = new Lamp[Lights];
        readonly List<Renderer> glow = new List<Renderer>();
        readonly int[] nearest = new int[Lights];
        readonly float[] distance = new float[Lights];
        System.Func<SkyState, SkyState> sky;
        Transform player;
        Material particles;
        float nextPick;
        bool lightsOn;

        // Evening after rain: the sun is low and weak, the shadows are blue. Night stays night.
        public static SkyState Tint(SkyState s)
        {
            float day = 1f - Mathf.Clamp01(s.Darkness);
            s.SunColor = Color.Lerp(s.SunColor, SunTint, 0.65f * day);
            s.SunIntensity *= 1f - 0.18f * day;
            s.AmbientSky = Color.Lerp(s.AmbientSky, SkyTint, 0.45f * day);
            s.AmbientEquator = Color.Lerp(s.AmbientEquator, HorizonTint, 0.4f * day);
            s.AmbientGround = Color.Lerp(s.AmbientGround, GroundTint, 0.45f * day);
            return s;
        }

        void OnEnable()
        {
            DayNightCycle.DarknessChanged += OnDarkness;
            DepotLamps.Changed += OnLamps;
            // another look that is already there stays
            if (MapSky.Modifier == null)
                MapSky.Modifier = sky = Tint;
            DayNightCycle.Instance?.Refresh();
        }

        void OnDisable()
        {
            DayNightCycle.DarknessChanged -= OnDarkness;
            DepotLamps.Changed -= OnLamps;
            if (sky != null && MapSky.Modifier == sky)
                MapSky.Modifier = null;
            sky = null;
        }

        void OnDestroy()
        {
            if (particles != null)
                Destroy(particles);
        }

        void OnDarkness(float darkness) => lightsOn = NightLights.On(darkness);

        // the train without a number: the windows and bulbs go dark with the lamps
        void OnLamps(bool dark)
        {
            foreach (Renderer r in glow)
                if (r != null)
                    r.forceRenderingOff = dark;
        }

        void Start()
        {
            lightsOn = NightLights.On(DayNightCycle.CurrentDarkness);
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            var source = Resources.Load<Material>("Fx/CampParticle");
            if (source != null)
                particles = new Material(source);

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if ((t.name.StartsWith("Glow_") || t.name.StartsWith("Deco_Roof_Glow")) && t.TryGetComponent(out Renderer r))
                    glow.Add(r);
                else if (t.name.StartsWith("Light") && !IsSignal(t.name) && t.parent != null)
                    AddMark(t);
            }
            for (int i = 0; i < Lights; i++)
                lamps[i] = new Lamp { Light = MakeLight(i) };
            if (particles != null)
                Air();
        }

        static bool IsSignal(string name) => name.StartsWith("Light_Red") || name.StartsWith("Light_Green") || name.StartsWith("Light_Gate");

        void AddMark(Transform mark)
        {
            bool fire = false;
            for (Transform t = mark.parent; t != null && !fire; t = t.parent)
                fire = t.name.StartsWith("FireBarrel") || t.name.StartsWith("Campfire");
            if (fire && particles != null)
                AmbientParticles.Create(transform, "Flames", mark.position - Vector3.up * 0.4f, 14f, 0.6f, 0.9f, 0.35f,
                    new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.35f, 0.05f, 0.35f), particles);
            marks.Add(new Mark { At = mark.position, Fire = fire });
        }

        Light MakeLight(int number)
        {
            var go = new GameObject("Lamp Glow " + number);
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        void Air()
        {
            // mist lies on the wet ground of the lines and the yard and drifts to the east
            foreach (var (at, size, rate) in new[]
                     {
                         (new Vector3(0f, 0.7f, -8f), new Vector3(DepotPlan.Half * 2f, 0.6f, 24f), 5f), (new Vector3(34f, 0.7f, -50f), new Vector3(76f, 0.6f, 34f), 5f),
                         (new Vector3(-36f, 0.7f, 70f), new Vector3(90f, 0.6f, 18f), 3f)
                     })
                AmbientParticles.Create(transform, "Mist", at, rate, 12f, 0.06f, 4.6f, new Color(0.72f, 0.77f, 0.82f, 0.1f), size, particles, new Vector2(0.5f, 0.05f));
            foreach (Vector3 at in Steam)
                AmbientParticles.Create(transform, "Steam", at, 3.5f, 3.6f, 1.5f, 1.1f, new Color(0.86f, 0.88f, 0.9f, 0.3f), new Vector3(0.3f, 0.1f, 0.3f), particles, new Vector2(0.7f, 0.15f));
            // soot over the coal
            AmbientParticles.Create(transform, "Soot", new Vector3(-64f, 1.8f, 34f), 10f, 7f, 0.1f, 0.07f, new Color(0.12f, 0.12f, 0.13f, 0.6f), new Vector3(42f, 2f, 38f), particles, new Vector2(0.7f, 0.2f));
            // camp fires can be seen from far
            foreach (ValeriaLayout.Prop p in DepotLayout.Props)
                if (p.Piece == "Campfire" && p.Variant == null)
                    AmbientParticles.Create(transform, "Smoke Column", p.Position + Vector3.up * 0.3f, 2f, 10f, 1f, 2f,
                        new Color(0.24f, 0.23f, 0.23f, 0.42f), new Vector3(0.8f, 0.2f, 0.8f), particles, new Vector2(1f, 0.3f));
        }

        void Update()
        {
            bool dark = DepotLamps.Dark, on = lightsOn && !dark && player != null;
            if (on && Time.time >= nextPick)
            {
                nextPick = Time.time + PickEvery;
                Pick(player.position);
            }

            float step = FadeSpeed * Time.deltaTime;
            for (int i = 0; i < lamps.Length; i++)
            {
                Lamp lamp = lamps[i];
                if (lamp == null)
                    continue;
                // a lamp goes out before it moves on to another mark
                bool moves = lamp.Mark != lamp.Next;
                lamp.Shown = dark ? 0f : Mathf.MoveTowards(lamp.Shown, on && !moves && lamp.Mark >= 0 ? 1f : 0f, step);
                if (moves && lamp.Shown <= 0f)
                {
                    lamp.Mark = lamp.Next;
                    if (lamp.Mark >= 0)
                    {
                        Mark m = marks[lamp.Mark];
                        lamp.Light.transform.position = m.At;
                        lamp.Light.color = m.Fire ? FireColor : LampColor;
                        lamp.Light.range = m.Fire ? FireRange : LampRange;
                    }
                }
                bool lit = lamp.Shown > 0f;
                if (lamp.Light.enabled != lit)
                    lamp.Light.enabled = lit;
                if (lit)
                    lamp.Light.intensity = lamp.Shown * (marks[lamp.Mark].Fire ? FirePower * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 4f, i)) : LampPower);
            }
        }

        // The marks next to the player; a lamp that is at one of them already stays there.
        void Pick(Vector3 at)
        {
            int found = 0;
            for (int m = 0; m < marks.Count; m++)
            {
                float dx = marks[m].At.x - at.x, dz = marks[m].At.z - at.z, d = dx * dx + dz * dz;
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
