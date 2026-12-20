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
        const float CatSpeed = 0.9f, DogSpeed = 1.5f, RatSpeed = 2.4f;
        // share of the buildings with light behind the windows at night
        const float LitShare = 0.45f;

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
        readonly List<(Renderer glow, BuildingCutaway cutaway)> windows = new List<(Renderer, BuildingCutaway)>();
        // bulbs, embers and lanterns of the life props (Glow_Night), on at night
        readonly List<Renderer> nightGlows = new List<Renderer>();
        // swing seats, the seesaw board and hanging lanterns rock around their local x (pivots from the FBX)
        readonly List<(Transform part, Quaternion rest, float amplitude, float speed)> rockers = new List<(Transform, Quaternion, float, float)>();
        // crows sit in threes (pigeons in fours): now and then a whole group lifts without the player
        readonly List<List<Crow>> flocks = new List<List<Crow>>();
        float nextFlock;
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
                else if (t.name.StartsWith("Anim_SwingSeat"))
                    rockers.Add((t, t.localRotation, 9f, 1.3f));
                else if (t.name.StartsWith("Anim_SeesawBoard"))
                    rockers.Add((t, t.localRotation, 6f, 0.5f));
                else if (t.name.StartsWith("Anim_Lantern"))
                    rockers.Add((t, t.localRotation, 7f, 1.1f));
                else if (t.name == "Glow_Night" && t.TryGetComponent(out Renderer night))
                    nightGlows.Add(night);
                else if (t.name == "Glow_Windows" && Lit(t.parent.name))
                {
                    var glow = t.GetComponent<Renderer>();
                    if (glow != null)
                        windows.Add((glow, t.parent.GetComponent<BuildingCutaway>()));
                }
            }
            ShowWindows();

            foreach (LifeSpot spot in SuburbsDressing.Life())
            {
                switch (spot.Kind)
                {
                    case "Cat": AddWalker(catModel, spot.Position, CatSpeed, 4f); break;
                    case "Dog": AddWalker(dogModel, spot.Position, DogSpeed, 7f); break;
                    case "Crow":
                        flocks.Add(new List<Crow>());
                        for (int i = 0; i < 3; i++)
                            AddCrow(spot.Position + new Vector3(i * 0.7f - 0.7f, 0f, (i % 2) * 0.6f), 1f);
                        break;
                    case "Pigeon":
                        flocks.Add(new List<Crow>());
                        for (int i = 0; i < 3; i++)
                            AddCrow(spot.Position + new Vector3((i % 2) * 0.8f - 0.4f, 0f, (i / 2) * 0.7f - 0.35f), 0.72f);
                        break;
                    case "Rat":
                        AddWalker(catModel, spot.Position, RatSpeed, 3f, 0.38f, new Color(0.42f, 0.38f, 0.36f));
                        break;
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

        void OnEnable() => DayNightCycle.DarknessChanged += OnDarkness;

        void OnDisable() => DayNightCycle.DarknessChanged -= OnDarkness;

        void OnDarkness(float darkness)
        {
            lightsOn = NightLights.On(darkness);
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

        void AddWalker(GameObject model, Vector3 home, float speed, float radius, float scale = 1f, Color? tint = null)
        {
            if (model == null)
                return;
            GameObject body = Instantiate(model, home, model.transform.rotation, transform);
            body.transform.localScale *= scale;
            if (scale < 1f)
                NoShadows(body);
            if (tint.HasValue)
                Tint(body, tint.Value);
            walkers.Add(new Walker { Body = body.transform, Home = home, Target = home, Speed = speed, Radius = radius, Seed = walkers.Count + 11 });
        }

        void AddCrow(Vector3 perch, float scale)
        {
            if (crowModel == null)
                return;
            float yaw = (perch.x * 37f + perch.z * 11f) % 360f;
            GameObject body = Instantiate(crowModel, perch, Quaternion.Euler(0f, yaw, 0f) * crowModel.transform.rotation, transform);
            body.transform.localScale *= scale;
            if (scale < 1f)
                NoShadows(body);
            var crow = new Crow
            {
                Body = body.transform, Perch = perch, Yaw = yaw,
                WingL = FindDeep(body.transform, "Wing_L"), WingR = FindDeep(body.transform, "Wing_R")
            };
            crows.Add(crow);
            if (flocks.Count > 0)
                flocks[flocks.Count - 1].Add(crow);
        }

        // small animals throw no shadow: half the draw calls, nobody sees the difference
        static void NoShadows(GameObject body)
        {
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // darker fur for the rats (they are small cats in the model), without a material copy
        static void Tint(GameObject body, Color tint)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", tint);
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(block);
        }

        // Every 20 to 45 s a group of birds on screen takes off by itself, as if something far off scared it.
        void FlockEvent(float time)
        {
            if (time < nextFlock)
                return;
            nextFlock = time + 20f + Mathf.Abs(Mathf.Sin(time * 12.9898f)) * 25f;
            if (flocks.Count == 0)
                return;
            int start = (int)(time * 7f) % flocks.Count;
            for (int i = 0; i < flocks.Count; i++)
            {
                List<Crow> flock = flocks[(start + i) % flocks.Count];
                if (flock.Count == 0 || flock[0].Flying || !Seen(flock[0].Perch))
                    continue;
                float angle = time * 3.7f;
                var away = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                foreach (Crow c in flock)
                    TakeOff(c, time, away, 6f);
                return;
            }
        }

        static void TakeOff(Crow c, float time, Vector3 away, float seconds)
        {
            c.Flying = true;
            c.AwayUntil = time + seconds;
            c.FlyDirection = (away.normalized + Vector3.up * 0.8f).normalized;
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

            for (int i = 0; i < rockers.Count; i++)
            {
                var (part, rest, amplitude, speed) = rockers[i];
                if (Seen(part.position))
                    part.localRotation = rest * Quaternion.Euler(Mathf.Sin(time * speed + i * 1.7f) * amplitude, 0f, 0f);
            }

            for (int i = 0; i < cloths.Count; i++)
                if (Seen(cloths[i].position))
                    cloths[i].localRotation = clothRest[i] * Quaternion.Euler(Mathf.Sin(time * 2.3f + i) * 12f, 0f, Mathf.Sin(time * 1.7f + i * 0.5f) * 4f);

            foreach (Walker w in walkers)
                UpdateWalker(w, time, dt);
            foreach (Crow c in crows)
                UpdateCrow(c, time, dt);
            FlockEvent(time);

            // the glow goes while the player is inside and the cutaway shows the room
            foreach (var (glow, cutaway) in windows)
                if (lightsOn && cutaway != null)
                    glow.enabled = !cutaway.IsOpen;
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
                    Vector3 away = c.Body.position - player.position;
                    away.y = 0f;
                    TakeOff(c, time, away, 8f);
                }
                else if (Seen(c.Body.position))
                {
                    // pecking now and then
                    float peck = Mathf.Max(0f, Mathf.Sin(time * 1.3f + c.Perch.x)) * 20f;
                    c.Body.rotation = Quaternion.Euler(0f, c.Yaw, 0f) * Quaternion.Euler(peck, 0f, 0f) * crowModel.transform.rotation;
                }
                return;
            }

            // they keep flying until they may land: the player gone and the perch out of sight
            bool land = time >= c.AwayUntil && (player == null || !LifeMath.Startled(c.Perch, player.position)) && !Seen(c.Perch);
            if (!land)
            {
                c.Body.position += c.FlyDirection * 5f * dt;
                float flap = Mathf.Sin(time * 22f) * 50f;
                if (c.WingL != null)
                    c.WingL.localRotation = Quaternion.Euler(0f, flap, 0f);
                if (c.WingR != null)
                    c.WingR.localRotation = Quaternion.Euler(0f, -flap, 0f);
                return;
            }

            c.Flying = false;
            c.Body.position = c.Perch;
            if (c.WingL != null)
                c.WingL.localRotation = Quaternion.identity;
            if (c.WingR != null)
                c.WingR.localRotation = Quaternion.identity;
        }
    }
}
