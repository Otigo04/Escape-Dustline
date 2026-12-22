using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Kestrel Quarry: a hot bright noon over pale stone, dust in the wind around the player, the flood lights of the
    // workers at night. Sits on the level root (QuarryBuilder) and finds its marks (Light_Flood) among the children. A few real
    // lights are enough: they are always at the marks next to the player. No sounds, no colliders.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class QuarryAmbience : MonoBehaviour
    {
        const int Lights = 6;
        const float PickEvery = 0.4f, FadeSpeed = 3f;
        const float LampRange = 11f, LampPower = 7f;

        static readonly Color SunTint = new Color(1f, 0.95f, 0.82f), SkyTint = new Color(0.62f, 0.72f, 0.84f);
        static readonly Color HorizonTint = new Color(0.8f, 0.74f, 0.62f), GroundTint = new Color(0.62f, 0.54f, 0.42f);
        static readonly Color LampColor = new Color(1f, 0.86f, 0.6f);
        // the dust drifts in a box this big that goes with the player
        static readonly Vector3 DustBox = new Vector3(28f, 3f, 28f);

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
        Transform player, dust;
        Material particles;
        float nextPick;
        bool lightsOn;

        // Noon: a strong warm sun, and light thrown back by the stone. Night stays night.
        public static SkyState Tint(SkyState s)
        {
            float day = 1f - Mathf.Clamp01(s.Darkness);
            s.SunColor = Color.Lerp(s.SunColor, SunTint, 0.6f * day);
            s.SunIntensity *= 1f + 0.06f * day;
            s.AmbientSky = Color.Lerp(s.AmbientSky, SkyTint, 0.35f * day);
            s.AmbientEquator = Color.Lerp(s.AmbientEquator, HorizonTint, 0.35f * day);
            s.AmbientGround = Color.Lerp(s.AmbientGround, GroundTint, 0.4f * day);
            return s;
        }

        void OnEnable()
        {
            DayNightCycle.DarknessChanged += OnDarkness;
            // another look that is already there stays
            if (MapSky.Modifier == null)
                MapSky.Modifier = sky = Tint;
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

        void OnDarkness(float darkness) => lightsOn = NightLights.On(darkness);

        void Start()
        {
            lightsOn = NightLights.On(DayNightCycle.CurrentDarkness);
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            var source = Resources.Load<Material>("Fx/CampParticle");
            if (source != null)
                particles = new Material(source);

            // the warning lamps are switched by the blasts and the crusher, only the flood lights are for the night
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Light_Flood") && t.TryGetComponent(out Renderer r))
                    AddMark(r.bounds.center);
            for (int i = 0; i < Lights; i++)
                lamps[i] = new Lamp { Light = MakeLight(i) };
            if (particles != null)
                Air();
        }

        // the lamps of one tower are one mark, lower than they hang so the light reaches the ground
        void AddMark(Vector3 lamp)
        {
            Vector3 at = lamp + Vector3.down * 1.2f;
            foreach (Vector3 m in marks)
                if ((m - at).sqrMagnitude < 2.2f * 2.2f)
                    return;
            marks.Add(at);
        }

        Light MakeLight(int number)
        {
            var go = new GameObject("Lamp Glow " + number);
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = LampColor;
            light.range = LampRange;
            light.enabled = false;
            return light;
        }

        void Air()
        {
            dust = new GameObject("Dust").transform;
            dust.SetParent(transform, false);
            AmbientParticles.Create(dust, "Drift", dust.position + Vector3.up * 1.4f, 5f, 7f, 0.05f, 0.07f, new Color(0.96f, 0.88f, 0.7f, 0.5f), DustBox, particles, new Vector2(0.9f, 0.3f));
            AmbientParticles.Create(dust, "Haze", dust.position + Vector3.up * 0.5f, 0.7f, 8f, 0.06f, 2.4f, new Color(0.9f, 0.82f, 0.66f, 0.07f), DustBox, particles, new Vector2(1.1f, 0.35f));
        }

        void Update()
        {
            // on the level of the player
            if (dust != null && player != null)
                dust.position = new Vector3(player.position.x, Storeys.Feet(player), player.position.z);
            bool on = lightsOn && player != null;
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

        // The marks next to the player; a lamp that is at one of them already stays there.
        void Pick(Vector3 at)
        {
            int found = 0, floor = Storeys.FloorOf(Storeys.Feet(player));
            for (int m = 0; m < marks.Count; m++)
            {
                float dx = marks[m].x - at.x, dz = marks[m].z - at.z, d = dx * dx + dz * dz;
                // those of another level come last
                if (Storeys.FloorOf(marks[m].y - 2.8f) != floor)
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
