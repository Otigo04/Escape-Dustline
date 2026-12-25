using System.Collections.Generic;
using Dustline.Fx;
using Dustline.Player;
using Dustline.Profile;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The air of Hollow Mine: no sky and no sun whatever the clock says, a cool faint light, and warm islands around the lamps.
    // Few real lights are enough: they are always at the places next to the player, the rest only glows. MineGloom takes the
    // lamps and the faint light away (Eternal Death, lamps out), crystals and fungi stay. Dust and drops go with the player.
    // MineBuilder puts it on the level root and gives it the places.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class MineAmbience : MonoBehaviour
    {
        const int Lights = 7;
        // its own lamps, the flashlight and the lamp of the Mori meet on one piece of ground: the most URP can do
        public const int LightsTogether = 8;
        const float PickEvery = 0.35f, FadeSpeed = 3.5f, GloomSpeed = 1.6f, SkyEvery = 0.1f;
        // what is left at full gloom: of the lamps, and of the light that is everywhere (the arena must stay playable)
        const float LampsLeft = 0.08f, AirLeft = 0.3f;
        static readonly Vector3 AirBox = new Vector3(26f, 3f, 26f);

        static readonly Color SunColor = new Color(0.55f, 0.62f, 0.9f), AirSky = new Color(0.1f, 0.115f, 0.165f);
        static readonly Color AirSide = new Color(0.085f, 0.085f, 0.115f), AirGround = new Color(0.05f, 0.045f, 0.05f);
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        // place and MineGlow of every light
        [SerializeField] Vector4[] places = new Vector4[0];

        sealed class Lamp
        {
            public Light Light;
            public int Mark = -1, Next = -1;
            public float Shown;
        }

        readonly Lamp[] lamps = new Lamp[Lights];
        readonly int[] nearest = new int[Lights];
        readonly float[] distance = new float[Lights];
        readonly List<Material> made = new List<Material>();
        System.Func<SkyState, SkyState> sky;
        Transform player, air;
        Material lampGlow;
        Color lampBase;
        float gloom, setGloom, nextPick, nextSky;

        // 0 as always, 1 the dark of Eternal Death; follows MineGloom.Wanted smoothly.
        public float Gloom => gloom;

        public void Setup(IReadOnlyList<MineLight> lights)
        {
            places = new Vector4[lights.Count];
            for (int i = 0; i < places.Length; i++)
                places[i] = new Vector4(lights[i].At.x, lights[i].At.y, lights[i].At.z, (int)lights[i].Kind);
        }

        public static (Color color, float range, float power) Look(MineGlow kind)
        {
            switch (kind)
            {
                case MineGlow.Crystal: return (new Color(0.31f, 0.89f, 0.84f), 9f, 6f);
                case MineGlow.Violet: return (new Color(0.71f, 0.42f, 1f), 8f, 6f);
                case MineGlow.Fungus: return (new Color(0.49f, 0.94f, 0.54f), 5.5f, 2.6f);
                case MineGlow.Flame: return (new Color(1f, 0.72f, 0.4f), 6f, 3.4f);
                case MineGlow.Day: return (new Color(0.78f, 0.88f, 1f), 11f, 8f);
                default: return (new Color(1f, 0.71f, 0.35f), 10.5f, 7f);
            }
        }

        // The same at every hour.
        public static SkyState Under(float gloom)
        {
            float left = Mathf.Lerp(1f, AirLeft, gloom);
            return new SkyState
            {
                SunColor = SunColor, SunIntensity = 0.14f * left, SunPitch = 62f, ShadowStrength = 0f,
                AmbientSky = AirSky * left, AmbientEquator = AirSide * left, AmbientGround = AirGround * left,
                Exposure = 0.1f, Temperature = -8f, Darkness = 1f
            };
        }

        void OnEnable()
        {
            GraphicsApplier.MapLights = LightsTogether;
            // another look that is already there stays
            if (MapSky.Modifier != null)
                return;
            MapSky.Modifier = sky = _ => Under(gloom);
            MapSky.FixedDarkness = 1f;
            MapSky.Fill = 1f;
            DayNightCycle.Instance?.Refresh();
        }

        void OnDisable()
        {
            GraphicsApplier.MapLights = 0;
            if (sky != null && MapSky.Modifier == sky)
            {
                MapSky.Modifier = null;
                MapSky.FixedDarkness = null;
                MapSky.Fill = 1f;
            }
            sky = null;
        }

        void OnDestroy()
        {
            foreach (Material material in made)
                Destroy(material);
        }

        void Start()
        {
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            for (int i = 0; i < Lights; i++)
            {
                var go = new GameObject("Mine Light " + i);
                go.transform.SetParent(transform, false);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                light.enabled = false;
                lamps[i] = new Lamp { Light = light };
            }
            OwnLampGlow();
            Air();
        }

        // The shining glass of all lamps wears one material of this raid, so it can go dark.
        void OwnLampGlow()
        {
            foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
            {
                Material worn = r.sharedMaterial;
                if (worn == null || !worn.name.EndsWith("_lamp") || !worn.HasProperty(Emission))
                    continue;
                if (lampGlow == null)
                {
                    lampGlow = new Material(worn) { name = worn.name };
                    lampBase = worn.GetColor(Emission);
                    made.Add(lampGlow);
                }
                r.sharedMaterial = lampGlow;
            }
        }

        void Air()
        {
            var source = Resources.Load<Material>("Fx/CampParticle");
            if (source == null)
                return;
            var particles = new Material(source);
            made.Add(particles);
            air = new GameObject("Air").transform;
            air.SetParent(transform, false);
            AmbientParticles.Create(air, "Dust", Vector3.up * 1.5f, 5f, 8f, 0.03f, 0.05f, new Color(1f, 0.86f, 0.66f, 0.42f), AirBox, particles, new Vector2(0.12f, 0.07f));
            AmbientParticles.Create(air, "Haze", Vector3.up * 0.4f, 0.6f, 9f, 0.03f, 2.6f, new Color(0.55f, 0.6f, 0.75f, 0.05f), AirBox, particles, new Vector2(0.2f, 0.1f));
            // water from the roof
            AmbientParticles.Create(air, "Drops", Vector3.up * 5f, 3f, 0.75f, -7f, 0.06f, new Color(0.7f, 0.85f, 1f, 0.6f), new Vector3(24f, 0.4f, 24f), particles);
        }

        void Update()
        {
            gloom = Mathf.MoveTowards(gloom, MineGloom.Wanted, GloomSpeed * Time.deltaTime);
            if (gloom != setGloom && Time.time >= nextSky)
            {
                nextSky = Time.time + SkyEvery;
                setGloom = gloom;
                if (sky != null)
                {
                    MapSky.Fill = Mathf.Lerp(1f, AirLeft, gloom);
                    DayNightCycle.Instance?.Refresh();
                }
                if (lampGlow != null)
                    lampGlow.SetColor(Emission, lampBase * Mathf.Lerp(1f, LampsLeft, gloom));
            }

            if (player == null)
                return;
            if (air != null)
                air.position = new Vector3(player.position.x, 0f, player.position.z);
            if (Time.time >= nextPick)
            {
                nextPick = Time.time + PickEvery;
                Pick(player.position);
            }

            float step = FadeSpeed * Time.deltaTime, time = Time.time;
            for (int i = 0; i < lamps.Length; i++)
            {
                Lamp lamp = lamps[i];
                if (lamp == null)
                    continue;
                // it goes out before it moves on to another place
                bool moves = lamp.Mark != lamp.Next;
                lamp.Shown = Mathf.MoveTowards(lamp.Shown, !moves && lamp.Mark >= 0 ? 1f : 0f, step);
                if (moves && lamp.Shown <= 0f)
                {
                    lamp.Mark = lamp.Next;
                    if (lamp.Mark >= 0)
                    {
                        Vector4 to = places[lamp.Mark];
                        lamp.Light.transform.position = to;
                        lamp.Light.color = Look((MineGlow)(int)to.w).color;
                    }
                }
                bool lit = lamp.Shown > 0f && lamp.Mark >= 0;
                if (lamp.Light.enabled != lit)
                    lamp.Light.enabled = lit;
                if (!lit)
                    continue;
                var kind = (MineGlow)(int)places[lamp.Mark].w;
                var (_, range, power) = Look(kind);
                switch (kind)
                {
                    // flames are never still
                    case MineGlow.Lamp: power *= Mathf.Lerp(1f, LampsLeft, gloom) * (0.94f + 0.06f * Mathf.Sin(time * 7f + lamp.Mark * 1.7f)); break;
                    case MineGlow.Flame: power *= 0.86f + 0.14f * Mathf.Sin(time * 9f + lamp.Mark * 2.3f); break;
                    case MineGlow.Crystal:
                    case MineGlow.Violet: power *= 1f + 0.8f * CrystalSong.Glow; break;
                }
                lamp.Light.range = range;
                lamp.Light.intensity = lamp.Shown * power;
            }
        }

        // The places next to the player; a light that is at one of them already stays there.
        void Pick(Vector3 at)
        {
            int found = 0;
            for (int m = 0; m < places.Length; m++)
            {
                float dx = places[m].x - at.x, dz = places[m].z - at.z, d = dx * dx + dz * dz;
                // the small lights come after the lamps
                var kind = (MineGlow)(int)places[m].w;
                if (kind == MineGlow.Fungus || kind == MineGlow.Flame)
                    d *= 1.8f;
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
