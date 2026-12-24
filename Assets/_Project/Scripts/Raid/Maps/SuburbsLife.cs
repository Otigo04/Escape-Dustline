using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The pure part of the ambient life: numbers only, so they can be tested.
    public static class LifeMath
    {
        public const float StartleDistance = 6f;

        // Brightness of a failing lamp between 0.55 and 1: mostly steady, now and then it dips.
        public static float Flicker(float time, int seed)
        {
            float a = Mathf.PerlinNoise(time * 3.1f, seed * 7.13f);
            float b = Mathf.PerlinNoise(time * 11.7f, seed * 3.71f + 5f);
            float dip = Mathf.Clamp01((b - 0.62f) * 4f);
            return Mathf.Clamp(0.8f + (a - 0.5f) * 0.35f - dip * 0.3f, 0.55f, 1f);
        }

        // The next point an animal walks to: somewhere within radius of its home, the same for the same seed and step.
        public static Vector3 Wander(Vector3 home, float radius, int seed, int step)
        {
            var random = new System.Random(seed * 7919 + step * 104729);
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float distance = Mathf.Sqrt((float)random.NextDouble()) * radius;
            return home + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
        }

        public static bool Startled(Vector3 animal, Vector3 player)
        {
            Vector3 d = player - animal;
            d.y = 0f;
            return d.sqrMagnitude < StartleDistance * StartleDistance;
        }
    }

    // What makes Tungelheim feel lived in although nobody lives there any more: smoke from a few chimneys, failing street
    // lamps that come on at night, fire barrels at the raider posts, laundry moving in the wind, leaves and dust blowing over
    // the streets (the animals: WildLife). No sounds, no collision, no effect on the fight.
    // Only what the camera sees gets updated.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class SuburbsLife : MonoBehaviour
    {
        const float ScreenMargin = -0.25f;
        // share of the buildings with light behind the windows at night
        const float LitShare = 0.45f;

        sealed class Lamp
        {
            public Light Light;
            public float Base;
            public int Seed;
        }

        readonly List<Lamp> lamps = new List<Lamp>();
        // the houses that stay dark at night. Only with Power they are lit, too
        readonly List<(Renderer glow, BuildingCutaway cutaway)> darkWindows = new List<(Renderer, BuildingCutaway)>();
        // an event of the raid switches everything on, whatever the time (PowerBack)
        static bool power;
        static SuburbsLife here;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            power = false;
            here = null;
        }

        // The raid is gone and its lamps with it: only the switch goes back.
        public static void ForgetPower() => power = false;

        public static void Power(bool on)
        {
            if (power == on)
                return;
            power = on;
            if (here != null)
                here.OnDarkness(DayNightCycle.CurrentDarkness);
        }

        // street lamps and barrel fires light up once it is dark enough (Tag-Nacht part 2, NightLights)
        bool lightsOn;
        readonly List<Transform> cloths = new List<Transform>();
        readonly List<Quaternion> clothRest = new List<Quaternion>();
        readonly List<(Renderer glow, BuildingCutaway cutaway)> windows = new List<(Renderer, BuildingCutaway)>();
        // bulbs, embers and lanterns of the life props (Glow_Night), on at night
        readonly List<Renderer> nightGlows = new List<Renderer>();
        // swing seats, the seesaw board and hanging lanterns rock around their local x (pivots from the FBX)
        readonly List<(Transform part, Quaternion rest, float amplitude, float speed)> rockers = new List<(Transform, Quaternion, float, float)>();
        Material particleMaterial;
        Camera cam;

        void Start()
        {
            var particle = Resources.Load<Material>("Fx/CampParticle");
            if (particle != null)
                particleMaterial = new Material(particle);
            cam = Camera.main;
            lightsOn = power || NightLights.On(DayNightCycle.CurrentDarkness);

            var marks = new List<Transform>();
            transform.GetComponentsInChildren(true, marks);
            int chimney = 0;
            foreach (Transform t in marks)
            {
                if (t.name.StartsWith("Chimney") && chimney++ % 3 == 0 && particleMaterial != null)
                    AmbientParticles.Create(transform, "Chimney Smoke", t.position, 3f, 7f, 0.7f, 0.9f,
                        new Color(0.5f, 0.49f, 0.47f, 0.3f), new Vector3(0.2f, 0.1f, 0.2f), particleMaterial, new Vector2(0.5f, 0.15f));
                else if (t.name.StartsWith("Light") && t.parent != null)
                    AddLight(t);
                else if (t.name.StartsWith("Anim_Cloth"))
                {
                    cloths.Add(t);
                    clothRest.Add(t.localRotation);
                }
                else if (t.name.StartsWith("Anim_SwingSeat"))
                    rockers.Add((t, t.localRotation, 9f, 1.3f));
                else if (t.name.StartsWith("Anim_SeesawBoard"))
                    rockers.Add((t, t.localRotation, 6f, 0.5f));
                else if (t.name.StartsWith("Anim_Lantern"))
                    rockers.Add((t, t.localRotation, 7f, 1.1f));
                else if (t.name == "Glow_Night" && t.TryGetComponent(out Renderer night))
                    nightGlows.Add(night);
                else if (t.name == "Glow_Windows")
                {
                    var glow = t.GetComponent<Renderer>();
                    if (glow != null)
                        (Lit(t.parent.name) ? windows : darkWindows).Add((glow, t.parent.GetComponent<BuildingCutaway>()));
                }
            }
            ShowWindows();

            foreach (LifeSpot spot in SuburbsDressing.Life())
            {
                switch (spot.Kind)
                {
                    case "Trash":
                        if (particleMaterial != null)
                            AmbientParticles.Create(transform, "Trash", spot.Position + Vector3.up * 0.25f, 1.6f, 7f, 0.03f, 0.22f,
                                new Color(0.86f, 0.84f, 0.78f, 0.95f), new Vector3(8f, 0.3f, 8f), particleMaterial, new Vector2(1.6f, 0.5f));
                        break;
                    case "Smoke":
                        if (particleMaterial != null)
                            AmbientParticles.Create(transform, "Smoke Column", spot.Position, 2.2f, 14f, 1.1f, 3.2f,
                                new Color(0.2f, 0.19f, 0.18f, 0.55f), new Vector3(1.5f, 0.3f, 1.5f), particleMaterial, new Vector2(0.9f, 0.3f));
                        break;
                    case "Steam":
                        if (particleMaterial != null)
                            AmbientParticles.Create(transform, "Steam", spot.Position, 6f, 2.5f, 0.9f, 0.7f,
                                new Color(0.92f, 0.93f, 0.95f, 0.4f), new Vector3(0.5f, 0.1f, 0.5f), particleMaterial, new Vector2(0.3f, 0.1f));
                        break;
                    case "Leaves":
                        if (particleMaterial != null)
                            AmbientParticles.Create(transform, "Leaves", spot.Position + Vector3.up * 0.4f, 4f, 6f, 0.05f, 0.12f,
                                new Color(0.55f, 0.42f, 0.22f, 0.9f), new Vector3(10f, 0.4f, 10f), particleMaterial, new Vector2(1.1f, 0.4f));
                        break;
                }
            }

            // dust in the air all over the village
            if (particleMaterial != null)
                AmbientParticles.Create(transform, "Dust", new Vector3(0f, 1.6f, 0f), 60f, 7f, 0.12f, 0.09f,
                    new Color(1f, 0.9f, 0.65f, 0.45f), new Vector3(SuburbsLayout.Half * 2f, 2.5f, SuburbsLayout.Half * 2f), particleMaterial);
        }

        void OnEnable()
        {
            here = this;
            DayNightCycle.DarknessChanged += OnDarkness;
        }

        void OnDisable()
        {
            if (here == this)
                here = null;
            DayNightCycle.DarknessChanged -= OnDarkness;
        }

        void OnDarkness(float darkness)
        {
            lightsOn = power || NightLights.On(darkness);
            ShowWindows();
        }

        // the same buildings are lit in every raid
        static bool Lit(string building)
        {
            int hash = 17;
            foreach (char c in building)
                hash = hash * 31 + c;
            return Mathf.Abs(hash % 100) < LitShare * 100f;
        }

        void ShowWindows()
        {
            foreach (var (glow, cutaway) in windows)
                glow.enabled = lightsOn && (cutaway == null || !cutaway.IsOpen);
            foreach (var (glow, cutaway) in darkWindows)
                glow.enabled = power && (cutaway == null || !cutaway.IsOpen);
            foreach (Renderer glow in nightGlows)
                glow.enabled = lightsOn;
        }

        void OnDestroy()
        {
            if (particleMaterial != null)
                Destroy(particleMaterial);
        }

        // what a Light mark belongs to: a fire barrel or a camp fire, a lantern or a string of bulbs, else a street lamp
        static string Owner(Transform mark)
        {
            for (Transform t = mark.parent; t != null; t = t.parent)
                foreach (string kind in new[] { "FireBarrel", "Campfire", "Lantern", "StringLights" })
                    if (t.name.StartsWith(kind) || t.name.StartsWith("Anim_" + kind))
                        return kind;
            return "Lamp";
        }

        void AddLight(Transform mark)
        {
            string owner = Owner(mark);
            bool fire = owner == "FireBarrel" || owner == "Campfire";
            bool soft = owner == "Lantern" || owner == "StringLights";
            if (fire && particleMaterial != null)
                AmbientParticles.Create(transform, "Barrel Flames", mark.position - Vector3.up * (owner == "Campfire" ? 0.62f : 0.25f), 14f, 0.6f, 0.9f, 0.35f,
                    new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.35f, 0.05f, 0.35f), particleMaterial);

            var go = new GameObject(fire ? "Barrel Light" : "Lamp Light");
            go.transform.SetParent(transform, false);
            go.transform.position = mark.position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = fire ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.86f, 0.6f);
            // street lamps strong enough to throw a clear pool of light against the dark night (moon 0.22); checked at 23:00
            light.range = fire ? 6f : soft ? 5f : 11f;
            light.intensity = fire ? 2.2f : soft ? 2.5f : 12f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            lamps.Add(new Lamp { Light = light, Base = light.intensity, Seed = lamps.Count + 1 });
        }

        bool Seen(Vector3 position) => RangedEnemy.IsOnScreen(cam, position, ScreenMargin);

        void Update()
        {
            if (cam == null)
                cam = Camera.main;
            float time = Time.time;

            foreach (Lamp lamp in lamps)
            {
                bool seen = lightsOn && Seen(lamp.Light.transform.position);
                lamp.Light.enabled = seen;
                if (seen)
                    lamp.Light.intensity = lamp.Base * LifeMath.Flicker(time, lamp.Seed);
            }

            for (int i = 0; i < rockers.Count; i++)
            {
                var (part, rest, amplitude, speed) = rockers[i];
                if (Seen(part.position))
                    part.localRotation = rest * Quaternion.Euler(Mathf.Sin(time * speed + i * 1.7f) * amplitude, 0f, 0f);
            }

            for (int i = 0; i < cloths.Count; i++)
                if (Seen(cloths[i].position))
                    cloths[i].localRotation = clothRest[i] * Quaternion.Euler(Mathf.Sin(time * 2.3f + i) * 12f, 0f, Mathf.Sin(time * 1.7f + i * 0.5f) * 4f);

            // the glow goes while the player is inside and the cutaway shows the room
            foreach (var (glow, cutaway) in windows)
                if (lightsOn && cutaway != null)
                    glow.enabled = !cutaway.IsOpen;
            if (!power)
                return;
            foreach (var (glow, cutaway) in darkWindows)
                if (cutaway != null)
                    glow.enabled = !cutaway.IsOpen;
        }
    }
}
