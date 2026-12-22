using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Harvest Fields: low warm sun, chaff and dust drifting over the wheat, crows that fly up out of the field
    // when somebody comes, ravens over the threshing floor, the turning windmill, washing and windsock in the wind, lamps
    // at night. Sits on the level root (HarvestBuilder) and finds its marks (Light*, Anim_*) among the children. No
    // sounds, no colliders, no effect on the fight.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class HarvestAmbience : MonoBehaviour
    {
        // the root of the pivot arm in the scene, turned slowly until somebody else takes over (event "Night Shift")
        public const string PivotArm = "PivotArm";
        const float PivotSpeed = 1.2f, RotorSpeed = 32f;
        const float Startle = 8f, FlySpeed = 6f, AwaySeconds = 14f;
        const int CrowsPerFlock = 4, Ravens = 5;

        static readonly Color SunTint = new Color(1f, 0.80f, 0.52f), SkyTint = new Color(0.78f, 0.66f, 0.52f);
        static readonly Color HorizonTint = new Color(0.80f, 0.62f, 0.40f), GroundTint = new Color(0.46f, 0.35f, 0.20f);

        [SerializeField] GameObject crowModel;

        sealed class Lamp
        {
            public Light Light;
            public float Base;
            public int Seed;
            public bool Fire;
        }

        sealed class Flock
        {
            public Vector3 Home, Away;
            public float Until;
            public bool Flying;
            public readonly Transform[] Birds = new Transform[CrowsPerFlock], WingL = new Transform[CrowsPerFlock], WingR = new Transform[CrowsPerFlock];
        }

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly List<Transform> rotors = new List<Transform>();
        readonly List<(Transform part, Quaternion rest, float amplitude, float speed)> sway = new List<(Transform, Quaternion, float, float)>();
        readonly List<Flock> flocks = new List<Flock>();
        readonly List<(Transform body, Transform left, Transform right)> ravens = new List<(Transform, Transform, Transform)>();
        System.Func<SkyState, SkyState> sky;
        Transform player, arm;
        Quaternion armLast;
        Material particles;
        bool lightsOn;

        // Late afternoon: a golden, slightly stronger sun and warm shadows. Night stays night.
        public static SkyState Tint(SkyState s)
        {
            float day = 1f - Mathf.Clamp01(s.Darkness);
            s.SunColor = Color.Lerp(s.SunColor, SunTint, 0.6f * day);
            s.SunIntensity *= 1f + 0.08f * day;
            s.AmbientSky = Color.Lerp(s.AmbientSky, SkyTint, 0.35f * day);
            s.AmbientEquator = Color.Lerp(s.AmbientEquator, HorizonTint, 0.4f * day);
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

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == PivotArm)
                    arm = t;
                else if (t.name.StartsWith("Light") && t.parent != null)
                    AddLight(t);
                else if (t.name.StartsWith("Anim_Cloth"))
                    sway.Add((t, t.localRotation, 8f, 1.6f));
                else if (t.name.StartsWith("Anim_Rotor"))
                    rotors.Add(t);
                else if (t.name.StartsWith("Anim_Lantern"))
                    sway.Add((t, t.localRotation, 7f, 1.1f));
                else if (t.name.StartsWith("Anim_Sock") || t.name.StartsWith("Anim_Wind"))
                    sway.Add((t, t.localRotation, 12f, 0.9f));
            }
            if (arm != null)
                armLast = arm.localRotation;

            Birds();
            if (particles != null)
                Air();
        }

        void Air()
        {
            // chaff over the wheat and the threshing floor, dust over everything
            foreach (var (at, size, rate) in new[] { (new Vector3(0f, 1.9f, 6f), new Vector3(64f, 0.8f, 56f), 30f), (new Vector3(58f, 1.2f, 58f), new Vector3(40f, 1.4f, 40f), 14f) })
                AmbientParticles.Create(transform, "Chaff", at, rate, 6f, 0.07f, 0.07f, new Color(0.92f, 0.78f, 0.42f, 0.9f), size, particles, new Vector2(1.6f, 0.4f));
            AmbientParticles.Create(transform, "Dust", new Vector3(0f, 1.6f, 0f), 60f, 7f, 0.12f, 0.09f,
                new Color(1f, 0.88f, 0.6f, 0.45f), new Vector3(HarvestLayout.Half * 2f, 2.5f, HarvestLayout.Half * 2f), particles, new Vector2(0.9f, 0.2f));
            // camp fires can be seen from far
            foreach (ValeriaLayout.Prop p in HarvestLayout.Props)
                if (p.Piece == "Campfire" && p.Variant == null)
                    AmbientParticles.Create(transform, "Smoke Column", p.Position + Vector3.up * 0.3f, 2f, 11f, 1f, 2.2f,
                        new Color(0.24f, 0.22f, 0.2f, 0.45f), new Vector3(0.8f, 0.2f, 0.8f), particles, new Vector2(1f, 0.3f));
        }

        void AddLight(Transform mark)
        {
            bool fire = false;
            for (Transform t = mark.parent; t != null && !fire; t = t.parent)
                fire = t.name.StartsWith("FireBarrel") || t.name.StartsWith("Campfire");
            if (fire && particles != null)
                AmbientParticles.Create(transform, "Flames", mark.position - Vector3.up * 0.4f, 14f, 0.6f, 0.9f, 0.35f,
                    new Color(1f, 0.55f, 0.12f, 0.9f), new Vector3(0.35f, 0.05f, 0.35f), particles);

            var go = new GameObject(fire ? "Fire Light" : "Lamp Light");
            go.transform.SetParent(transform, false);
            go.transform.position = mark.position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = fire ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.82f, 0.52f);
            light.range = fire ? 6f : 9f;
            light.intensity = fire ? 2.2f : 7f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            lamps.Add(new Lamp { Light = light, Base = light.intensity, Seed = lamps.Count + 1, Fire = fire });
        }

        // ----- birds -----

        void Birds()
        {
            if (crowModel == null)
                return;
            foreach (Vector2 at in HarvestDressing.Crows)
            {
                var flock = new Flock { Home = new Vector3(at.x, 0f, at.y) };
                for (int i = 0; i < CrowsPerFlock; i++)
                {
                    flock.Birds[i] = Bird(Seat(flock, i), at.x * 37f + i * 97f, 1f);
                    flock.WingL[i] = Find(flock.Birds[i], "Wing_L");
                    flock.WingR[i] = Find(flock.Birds[i], "Wing_R");
                }
                flocks.Add(flock);
            }
            for (int i = 0; i < Ravens; i++)
            {
                Transform body = Bird(HarvestLayout.BossHome, 0f, 1.5f);
                ravens.Add((body, Find(body, "Wing_L"), Find(body, "Wing_R")));
            }
        }

        Transform Bird(Vector3 at, float yaw, float scale)
        {
            GameObject body = Instantiate(crowModel, at, Quaternion.Euler(0f, yaw, 0f) * crowModel.transform.rotation, transform);
            body.transform.localScale *= scale;
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return body.transform;
        }

        static Vector3 Seat(Flock flock, int i) => flock.Home + new Vector3((i % 2) * 0.9f - 0.45f, 0f, (i / 2) * 0.8f - 0.4f + (i % 2) * 0.3f);

        static Transform Find(Transform root, string part)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == part)
                    return t;
            return null;
        }

        static void Flap(Transform left, Transform right, float angle)
        {
            if (left != null)
                left.localRotation = Quaternion.Euler(0f, angle, 0f);
            if (right != null)
                right.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }

        void UpdateFlock(Flock f, float time, float dt)
        {
            bool near = player != null && Flat(f.Home, player.position) < Startle;
            if (!f.Flying)
            {
                if (!near)
                    return;
                f.Flying = true;
                f.Until = time + AwaySeconds;
                Vector3 away = f.Home - player.position;
                away.y = 0f;
                f.Away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            }

            // back when the player is far away
            if (time > f.Until && (player == null || Flat(f.Home, player.position) > 30f))
            {
                f.Flying = false;
                for (int i = 0; i < CrowsPerFlock; i++)
                {
                    f.Birds[i].SetPositionAndRotation(Seat(f, i), Quaternion.Euler(0f, f.Home.x * 37f + i * 97f, 0f) * crowModel.transform.rotation);
                    Flap(f.WingL[i], f.WingR[i], 0f);
                    f.Birds[i].gameObject.SetActive(true);
                }
                return;
            }

            float flown = time - (f.Until - AwaySeconds);
            for (int i = 0; i < CrowsPerFlock; i++)
            {
                if (!f.Birds[i].gameObject.activeSelf || flown < i * 0.12f)
                    continue;
                if (flown > 6f)
                {
                    f.Birds[i].gameObject.SetActive(false);
                    continue;
                }
                Vector3 way = Quaternion.Euler(0f, (i - 1.5f) * 16f, 0f) * f.Away;
                f.Birds[i].position += (way * FlySpeed + Vector3.up * 3.6f) * dt;
                f.Birds[i].rotation = Quaternion.LookRotation(way) * crowModel.transform.rotation;
                Flap(f.WingL[i], f.WingR[i], Mathf.Sin(time * 22f + i) * 50f);
            }
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        void Update()
        {
            float time = Time.time, dt = Time.deltaTime;
            foreach (Lamp lamp in lamps)
            {
                if (lamp.Light == null)
                    continue;
                lamp.Light.enabled = lightsOn;
                if (lightsOn)
                    lamp.Light.intensity = lamp.Base * (lamp.Fire
                        ? 0.8f + 0.2f * Mathf.PerlinNoise(time * 4f, lamp.Seed)
                        : 0.95f + 0.05f * Mathf.PerlinNoise(time * 0.7f, lamp.Seed));
            }

            // the axis of the windmill is the local y of the Blender empty
            foreach (Transform rotor in rotors)
                if (rotor != null)
                    rotor.Rotate(0f, RotorSpeed * dt, 0f, Space.Self);
            foreach (var (part, rest, amplitude, speed) in sway)
                if (part != null)
                    part.localRotation = rest * Quaternion.Euler(Mathf.Sin(time * speed + part.position.x) * amplitude, 0f, 0f);

            if (arm != null)
            {
                if (Quaternion.Angle(arm.localRotation, armLast) > 0.05f)
                    arm = null; // somebody else turns it now
                else
                {
                    arm.Rotate(0f, PivotSpeed * dt, 0f, Space.World);
                    armLast = arm.localRotation;
                }
            }

            foreach (Flock f in flocks)
                UpdateFlock(f, time, dt);
            for (int i = 0; i < ravens.Count; i++)
            {
                float a = time * 0.42f + i * 1.3f, r = 8f + i * 1.7f;
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ravens[i].body.SetPositionAndRotation(HarvestLayout.BossHome + side * r + Vector3.up * (5.5f + i * 0.7f),
                    Quaternion.LookRotation(new Vector3(-side.z, 0f, side.x)) * crowModel.transform.rotation);
                Flap(ravens[i].left, ravens[i].right, Mathf.Sin(time * 5f + i * 2f) * 22f);
            }
        }
    }
}
