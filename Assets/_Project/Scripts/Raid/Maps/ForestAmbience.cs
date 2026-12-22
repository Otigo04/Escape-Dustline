using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Blackpine Forest: the blue hour of a winter day, a little snow around the player, smoke and flames over the
    // fires, lamps at night. Sits on the level root (ForestBuilder) and finds its marks (Light*) among the children. A few real lights are enough: they are always at the marks next to the player. No sounds, no colliders.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class ForestAmbience : MonoBehaviour
    {
        const int Lights = 6;
        const float PickEvery = 0.4f, FadeSpeed = 3f;
        const float LampRange = 9f, LampPower = 6.5f, FireRange = 6f, FirePower = 2.4f;

        static readonly Color SunTint = new Color(0.78f, 0.84f, 1f), SkyTint = new Color(0.45f, 0.56f, 0.78f);
        static readonly Color HorizonTint = new Color(0.56f, 0.6f, 0.76f), GroundTint = new Color(0.38f, 0.44f, 0.58f);
        static readonly Color LampColor = new Color(1f, 0.77f, 0.42f), FireColor = new Color(1f, 0.6f, 0.25f), RuneColor = new Color(0.45f, 0.75f, 1f);
        // the snow falls in a box this big that goes with the player
        static readonly Vector3 SnowBox = new Vector3(30f, 1f, 30f);
        const float SnowFrom = 8f;

        struct Mark
        {
            public Vector3 At;
            public bool Fire, Rune;
        }

        sealed class Lamp
        {
            public Light Light;
            public int Mark = -1, Next = -1;
            public float Shown;
        }

        readonly List<Mark> marks = new List<Mark>();
        readonly Lamp[] lamps = new Lamp[Lights];
        readonly int[] nearest = new int[Lights];
        readonly float[] distance = new float[Lights];
        System.Func<SkyState, SkyState> sky;
        Transform player, snow;
        Material particles;
        float nextPick;
        bool lightsOn;

        // The blue hour: a pale cold sun, blue shadows on the snow. Night stays night.
        public static SkyState Tint(SkyState s)
        {
            float day = 1f - Mathf.Clamp01(s.Darkness);
            s.SunColor = Color.Lerp(s.SunColor, SunTint, 0.6f * day);
            s.SunIntensity *= 1f - 0.16f * day;
            s.AmbientSky = Color.Lerp(s.AmbientSky, SkyTint, 0.45f * day);
            s.AmbientEquator = Color.Lerp(s.AmbientEquator, HorizonTint, 0.4f * day);
            s.AmbientGround = Color.Lerp(s.AmbientGround, GroundTint, 0.45f * day);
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

            foreach (Vector3 fire in ForestLayout.Fires)
                AddFire(fire);
            // a lamp of several parts is one mark
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Light") && t.parent != null)
                    AddMark(t);
            for (int i = 0; i < Lights; i++)
                lamps[i] = new Lamp { Light = MakeLight(i) };
            if (particles != null)
                Air();
        }

        void AddFire(Vector3 at)
        {
            marks.Add(new Mark { At = at + Vector3.up * 0.7f, Fire = true });
            if (particles == null)
                return;
            AmbientParticles.Create(transform, "Flames", at + Vector3.up * 0.25f, 12f, 0.6f, 0.9f, 0.35f, new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.35f, 0.05f, 0.35f), particles);
            // can be seen from far
            AmbientParticles.Create(transform, "Smoke Column", at + Vector3.up * 0.4f, 1f, 8f, 1.1f, 1.8f, new Color(0.5f, 0.52f, 0.58f, 0.34f), new Vector3(0.6f, 0.2f, 0.6f), particles, new Vector2(0.8f, 0.3f));
        }

        void AddMark(Transform t)
        {
            // the part itself has its origin at the foot of the model
            Vector3 at = t.TryGetComponent(out Renderer r) ? r.bounds.center : t.position;
            // high up it lights nobody, and the eyes in the den are no lamp
            if (at.y > 6f || t.name.StartsWith("Light_Eyes"))
                return;
            foreach (Mark m in marks)
                if ((m.At - at).sqrMagnitude < 2.2f * 2.2f)
                    return;
            for (Transform up = t; up != null; up = up.parent)
                if (up.name.StartsWith("Forest_Campfire"))
                {
                    // one of a variant
                    AddFire(up.position);
                    return;
                }
            marks.Add(new Mark { At = at, Rune = t.name.StartsWith("Light_Rune") });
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
            snow = new GameObject("Snowfall").transform;
            snow.SetParent(transform, false);
            AmbientParticles.Create(snow, "Snow", snow.position + Vector3.up * SnowFrom, 11f, 7f, -1.7f, 0.09f, new Color(0.95f, 0.97f, 1f, 0.85f), SnowBox, particles, new Vector2(0.5f, 0.15f));
        }

        void Update()
        {
            if (snow != null && player != null)
                snow.position = new Vector3(player.position.x, 0f, player.position.z);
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
                    {
                        Mark m = marks[lamp.Mark];
                        lamp.Light.transform.position = m.At;
                        lamp.Light.color = m.Fire ? FireColor : m.Rune ? RuneColor : LampColor;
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
