using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Old Tungelheim: a late autumn afternoon after the rain. Low golden sun, linden leaves that sail down around
    // the player, a little mist over the wet cobbles, smoke from the chimneys where somebody still heats. In the tunnel
    // there is no sky: dim green light, dust, no leaves. Sits on the level root (OldTownBuilder) and finds its marks (Light_*)
    // among the children. Four real lights, always at the marks next to the player: the lanterns at night, the lamps of the
    // tunnel always. No sounds, no colliders, nothing that touches the fight.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class OldTownAmbience : MonoBehaviour
    {
        // of the six lights of the map (design, section 4) two are left for clock, trams and events
        public const int Lights = 4;
        // of the 250 particles of the map
        public const int MaxParticles = 110;
        const float PickEvery = 0.4f, FadeSpeed = 3f;
        const float LampRange = 9f, LampPower = 5f;
        const float LeafRate = 5f, LeafLife = 7f, MistRate = 0.7f, MistLife = 8f, DustRate = 3f, DustLife = 7f;
        const float SmokeRate = 2f, SmokeLife = 4.5f, SmokeRange = 30f;

        static readonly Color SunTint = new Color(1f, 0.83f, 0.6f), SkyTint = new Color(0.56f, 0.62f, 0.72f);
        static readonly Color HorizonTint = new Color(0.86f, 0.68f, 0.5f), GroundTint = new Color(0.4f, 0.34f, 0.3f);
        static readonly Color TunnelSky = new Color(0.2f, 0.27f, 0.26f), TunnelSide = new Color(0.17f, 0.23f, 0.21f), TunnelGround = new Color(0.1f, 0.12f, 0.11f);
        static readonly Color LampColor = new Color(1f, 0.77f, 0.42f), TunnelLamp = new Color(0.62f, 1f, 0.82f);
        // leaves and mist drift in a box this big that goes with the player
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
        readonly List<ParticleSystem> smoke = new List<ParticleSystem>();
        System.Func<SkyState, SkyState> sky;
        ParticleSystem leaves, mist, dust;
        Transform player;
        Material particles;
        float nextPick;
        bool night, below, first = true;

        // particles in the air at once, if everything runs
        public static float MostParticles => LeafRate * LeafLife + MistRate * MistLife + DustRate * DustLife + OldTownDressing.WarmChimneys.Length * SmokeRate * SmokeLife;

        // The town: a low golden sun, long soft shadows, warm walls. Night stays night.
        public static SkyState Tint(SkyState s)
        {
            float day = 1f - Mathf.Clamp01(s.Darkness);
            s.SunColor = Color.Lerp(s.SunColor, SunTint, 0.65f * day);
            s.SunIntensity *= 1f - 0.08f * day;
            s.AmbientSky = Color.Lerp(s.AmbientSky, SkyTint, 0.4f * day);
            s.AmbientEquator = Color.Lerp(s.AmbientEquator, HorizonTint, 0.4f * day);
            s.AmbientGround = Color.Lerp(s.AmbientGround, GroundTint, 0.4f * day);
            return s;
        }

        // The tunnel: the same by day and by night.
        public static SkyState TintBelow(SkyState s)
        {
            s.SunIntensity *= 0.12f;
            s.AmbientSky = TunnelSky;
            s.AmbientEquator = TunnelSide;
            s.AmbientGround = TunnelGround;
            return s;
        }

        SkyState Look(SkyState s) => below ? TintBelow(s) : Tint(s);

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

        // What glows of its own accord: faces, windows, dials and trams have their own light or none.
        public static bool IsLamp(string name) =>
            name.StartsWith("Light_") && !name.StartsWith("Light_Face") && !name.StartsWith("Light_Window") && !name.StartsWith("Light_Dial") && !name.StartsWith("Light_Head");

        void Start()
        {
            night = NightLights.On(DayNightCycle.CurrentDarkness);
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            var source = Resources.Load<Material>("Fx/CampParticle");
            if (source != null)
                particles = new Material(source);

            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (IsLamp(t.name) && t.TryGetComponent(out Renderer r))
                    AddMark(r.bounds.center);
            for (int i = 0; i < Lights; i++)
                lamps[i] = new Lamp { Light = MakeLight(i) };
            if (particles != null)
                Air();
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

        void Air()
        {
            // leaves fall slowly and sail to the north east, away from the camera
            leaves = AmbientParticles.Create(transform, "Leaves", transform.position, LeafRate, LeafLife, -0.75f, 0.13f, new Color(0.82f, 0.46f, 0.18f, 0.9f), AirBox, particles, new Vector2(0.6f, 0.35f));
            mist = AmbientParticles.Create(transform, "Mist", transform.position, MistRate, MistLife, 0.03f, 2.6f, new Color(0.86f, 0.82f, 0.76f, 0.06f), AirBox, particles, new Vector2(0.25f, 0.1f));
            dust = AmbientParticles.Create(transform, "Tunnel Dust", transform.position, DustRate, DustLife, 0.04f, 0.05f, new Color(0.72f, 0.9f, 0.82f, 0.4f), AirBox, particles, new Vector2(0.15f, 0f));
            foreach (Vector3 at in OldTownDressing.WarmChimneys)
                smoke.Add(AmbientParticles.Create(transform, "Chimney Smoke", at, SmokeRate, SmokeLife, 0.7f, 0.7f, new Color(0.62f, 0.6f, 0.58f, 0.22f), new Vector3(0.3f, 0.1f, 0.3f), particles, new Vector2(0.4f, 0.2f)));
        }

        void Update()
        {
            if (player != null)
            {
                bool now = OldTownPlan.InTunnel(player.position);
                if (now != below || first)
                {
                    below = now;
                    first = false;
                    Switched();
                }
                float feet = Storeys.Feet(player);
                var at = new Vector3(player.position.x, feet, player.position.z);
                Follow(leaves, at + Vector3.up * 4f);
                Follow(mist, at + Vector3.up * 0.5f);
                Follow(dust, at + Vector3.up * 1.4f);
            }

            bool on = (night || below) && player != null;
            if (player != null && Time.time >= nextPick)
            {
                nextPick = Time.time + PickEvery;
                if (on)
                    Pick(player.position);
                Weather();
            }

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
                        lamp.Light.transform.position = marks[lamp.Mark];
                        lamp.Light.color = OldTownPlan.InTunnel(marks[lamp.Mark]) ? TunnelLamp : LampColor;
                    }
                }
                bool lit = lamp.Shown > 0f;
                if (lamp.Light.enabled != lit)
                    lamp.Light.enabled = lit;
                if (lit)
                    lamp.Light.intensity = lamp.Shown * LampPower;
            }
        }

        // Up or down the stairs: another sky, and nothing of the air comes along.
        void Switched()
        {
            nextPick = 0f;
            foreach (ParticleSystem system in new[] { leaves, mist, dust })
                if (system != null)
                    system.Clear();
            DayNightCycle.Instance?.Refresh();
        }

        static void Follow(ParticleSystem system, Vector3 at)
        {
            if (system != null)
                system.transform.position = at;
        }

        // no leaves in a room, and smoke only where one sees it
        void Weather()
        {
            StoreyBuilding house = StoreyBuilding.At(player.position);
            bool indoors = house != null && Storeys.FloorOf(Storeys.Feet(player)) < house.Storeys;
            Emit(leaves, !below && !indoors);
            Emit(mist, !below && !indoors);
            Emit(dust, below);
            foreach (ParticleSystem s in smoke)
            {
                Vector3 to = s.transform.position - player.position;
                Emit(s, !below && to.x * to.x + to.z * to.z < SmokeRange * SmokeRange);
            }
        }

        static void Emit(ParticleSystem system, bool on)
        {
            if (system == null)
                return;
            ParticleSystem.EmissionModule emission = system.emission;
            if (emission.enabled != on)
                emission.enabled = on;
        }

        // The marks next to the player, those of another level last; a lamp that is at one of them already stays there.
        void Pick(Vector3 at)
        {
            int found = 0, floor = Storeys.FloorOf(Storeys.Feet(player));
            for (int m = 0; m < marks.Count; m++)
            {
                float dx = marks[m].x - at.x, dz = marks[m].z - at.z, d = dx * dx + dz * dz;
                if (Storeys.FloorOf(marks[m].y - 2.6f) != floor)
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
