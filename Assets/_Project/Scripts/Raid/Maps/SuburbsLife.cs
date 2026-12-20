using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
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
    // lamps that come on at night, fire barrels at the raider posts, laundry moving in the wind, leaves and dust blowing over the streets, crows
    // that lift off when you come close, cats and dogs roaming about. No sounds, no collision, no effect on the fight.
    // Only what the camera sees gets updated.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class SuburbsLife : MonoBehaviour
    {
        [SerializeField] GameObject catModel;
        [SerializeField] GameObject dogModel;
        [SerializeField] GameObject crowModel;

        const float ScreenMargin = -0.25f;
        const float CatSpeed = 0.9f, DogSpeed = 1.5f;

        sealed class Walker
        {
            public Transform Body;
            public Vector3 Home, Target;
            public float Speed, Radius, WaitUntil, Bob;
            public int Seed, Step;
        }

        sealed class Crow
        {
            public Transform Body, WingL, WingR;
            public Vector3 Perch;
            public float Yaw;
            public float AwayUntil;
            public bool Flying;
            public Vector3 FlyDirection;
        }

        sealed class Lamp
        {
            public Light Light;
            public float Base;
            public int Seed;
        }

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Crow> crows = new List<Crow>();
        readonly List<Lamp> lamps = new List<Lamp>();
        // street lamps and barrel fires light up once it is dark enough (Tag-Nacht part 2, NightLights)
        bool lightsOn;
        readonly List<Transform> cloths = new List<Transform>();
        readonly List<Quaternion> clothRest = new List<Quaternion>();
        Material particleMaterial;
        Transform player;
        Camera cam;

        void Start()
        {
            var particle = Resources.Load<Material>("Fx/CampParticle");
            if (particle != null)
                particleMaterial = new Material(particle);
            cam = Camera.main;
            lightsOn = NightLights.On(DayNightCycle.CurrentDarkness);
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;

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
            }

            foreach (LifeSpot spot in SuburbsDressing.Life())
            {
                switch (spot.Kind)
                {
                    case "Cat": AddWalker(catModel, spot.Position, CatSpeed, 4f); break;
                    case "Dog": AddWalker(dogModel, spot.Position, DogSpeed, 7f); break;
                    case "Crow":
                        for (int i = 0; i < 3; i++)
                            AddCrow(spot.Position + new Vector3(i * 0.7f - 0.7f, 0f, (i % 2) * 0.6f));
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

        void OnEnable() => DayNightCycle.DarknessChanged += OnDarkness;

        void OnDisable() => DayNightCycle.DarknessChanged -= OnDarkness;

        void OnDarkness(float darkness) => lightsOn = NightLights.On(darkness);

        void OnDestroy()
        {
            if (particleMaterial != null)
                Destroy(particleMaterial);
        }

        void AddLight(Transform mark)
        {
            bool fire = mark.parent.name.StartsWith("FireBarrel");
            if (fire && particleMaterial != null)
                AmbientParticles.Create(transform, "Barrel Flames", mark.position - Vector3.up * 0.25f, 14f, 0.6f, 0.9f, 0.35f,
                    new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.35f, 0.05f, 0.35f), particleMaterial);

            var go = new GameObject(fire ? "Barrel Light" : "Lamp Light");
            go.transform.SetParent(transform, false);
            go.transform.position = mark.position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = fire ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.86f, 0.6f);
            // street lamps strong enough to throw a clear pool of light against the dark night (moon 0.22); checked at 23:00
            light.range = fire ? 6f : 11f;
            light.intensity = fire ? 2.2f : 12f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            lamps.Add(new Lamp { Light = light, Base = light.intensity, Seed = lamps.Count + 1 });
        }

        void AddWalker(GameObject model, Vector3 home, float speed, float radius)
        {
            if (model == null)
                return;
            GameObject body = Instantiate(model, home, model.transform.rotation, transform);
            walkers.Add(new Walker { Body = body.transform, Home = home, Target = home, Speed = speed, Radius = radius, Seed = walkers.Count + 11 });
        }

        void AddCrow(Vector3 perch)
        {
            if (crowModel == null)
                return;
            float yaw = (perch.x * 37f + perch.z * 11f) % 360f;
            GameObject body = Instantiate(crowModel, perch, Quaternion.Euler(0f, yaw, 0f) * crowModel.transform.rotation, transform);
            crows.Add(new Crow
            {
                Body = body.transform, Perch = perch, Yaw = yaw,
                WingL = FindDeep(body.transform, "Wing_L"), WingR = FindDeep(body.transform, "Wing_R")
            });
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        bool Seen(Vector3 position) => RangedEnemy.IsOnScreen(cam, position, ScreenMargin);

        void Update()
        {
            if (cam == null)
                cam = Camera.main;
            float time = Time.time, dt = Time.deltaTime;

            foreach (Lamp lamp in lamps)
            {
                bool seen = lightsOn && Seen(lamp.Light.transform.position);
                lamp.Light.enabled = seen;
                if (seen)
                    lamp.Light.intensity = lamp.Base * LifeMath.Flicker(time, lamp.Seed);
            }

            for (int i = 0; i < cloths.Count; i++)
                if (Seen(cloths[i].position))
                    cloths[i].localRotation = clothRest[i] * Quaternion.Euler(Mathf.Sin(time * 2.3f + i) * 12f, 0f, Mathf.Sin(time * 1.7f + i * 0.5f) * 4f);

            foreach (Walker w in walkers)
                UpdateWalker(w, time, dt);
            foreach (Crow c in crows)
                UpdateCrow(c, time, dt);
        }

        void UpdateWalker(Walker w, float time, float dt)
        {
            if (!Seen(w.Body.position))
                return;

            Vector3 to = w.Target - w.Body.position;
            to.y = 0f;
            if (to.magnitude < 0.2f)
            {
                if (time < w.WaitUntil)
                    return;
                w.Step++;
                w.Target = LifeMath.Wander(w.Home, w.Radius, w.Seed, w.Step);
                // pause before the next stroll
                w.WaitUntil = time + 1.5f + (w.Step % 4);
                return;
            }

            Vector3 step = to.normalized * Mathf.Min(w.Speed * dt, to.magnitude);
            w.Bob += dt * w.Speed * 9f;
            Vector3 p = w.Body.position + step;
            p.y = Mathf.Abs(Mathf.Sin(w.Bob)) * 0.04f;
            w.Body.position = p;
            w.Body.rotation = Quaternion.RotateTowards(w.Body.rotation, Quaternion.LookRotation(to) * Model(w.Body), 360f * dt);
        }

        // the turn the FBX root brings along (Blender axes)
        Quaternion Model(Transform body)
        {
            GameObject source = body.name.StartsWith(catModel != null ? catModel.name : "-") ? catModel : dogModel;
            return source != null ? source.transform.rotation : Quaternion.identity;
        }

        void UpdateCrow(Crow c, float time, float dt)
        {
            if (!c.Flying)
            {
                if (player != null && LifeMath.Startled(c.Body.position, player.position))
                {
                    c.Flying = true;
                    c.AwayUntil = time + 8f;
                    Vector3 away = c.Body.position - player.position;
                    away.y = 0f;
                    c.FlyDirection = (away.normalized + Vector3.up * 0.8f).normalized;
                }
                else if (Seen(c.Body.position))
                {
                    // pecking now and then
                    float peck = Mathf.Max(0f, Mathf.Sin(time * 1.3f + c.Perch.x)) * 20f;
                    c.Body.rotation = Quaternion.Euler(0f, c.Yaw, 0f) * Quaternion.Euler(peck, 0f, 0f) * crowModel.transform.rotation;
                }
                return;
            }

            if (time < c.AwayUntil)
            {
                c.Body.position += c.FlyDirection * 5f * dt;
                float flap = Mathf.Sin(time * 22f) * 50f;
                if (c.WingL != null)
                    c.WingL.localRotation = Quaternion.Euler(0f, flap, 0f);
                if (c.WingR != null)
                    c.WingR.localRotation = Quaternion.Euler(0f, -flap, 0f);
                return;
            }

            // back on the ground once the player is gone
            if (player == null || !LifeMath.Startled(c.Perch, player.position))
            {
                c.Flying = false;
                c.Body.position = c.Perch;
                if (c.WingL != null)
                    c.WingL.localRotation = Quaternion.identity;
                if (c.WingR != null)
                    c.WingR.localRotation = Quaternion.identity;
            }
        }
    }
}
