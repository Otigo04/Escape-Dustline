using Dustline.Combat;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Enemies
{
    // The rainy season: water shoots out of the holes in the hull of the steamer and runs across the clearing in streams, to the
    // west. Whoever stands in one is pushed along, slower than he walks. Between them there are dry islands. The lightning is
    // far away and only light.
    public sealed class MungelMonsoon
    {
        // The rain itself is two nets of streaks that fall through the ground and begin again: no particles. Only the splashes
        // are some, and few: the map has 250 for everything.
        const int Foam = 9, Nets = 2, Streaks = 80, Splashes = 24;
        const float NetHigh = 6f, StreakLong = 1.1f, StreakWide = 0.035f, FallSpeed = 15f, SplashEvery = 0.025f;
        static readonly Color Water = new Color(0.25f, 0.62f, 0.72f, 0.55f), Crest = new Color(0.85f, 0.97f, 1f, 0.7f), Sky = new Color(0.75f, 0.86f, 1f);

        readonly GroundMark[] marks = new GroundMark[MungelMath.Streams];
        readonly GameObject[] streams = new GameObject[MungelMath.Streams];
        readonly Mesh mesh;
        readonly GameObject[] nets = new GameObject[Nets];
        readonly Mesh netMesh;
        readonly ParticleSystem splashes;
        readonly Light sky;
        MungelArena arena;
        float start = float.NegativeInfinity, shift, nextDrip, nextSplash, flash;
        bool on;

        public MungelMonsoon(MungelThings things)
        {
            // one stream, a metre long and wide, with waves of foam across it that are seen to run (the mesh is scrolled by hand)
            corners = new PaulingoFlames.Corners(4 + Foam * 4, 6 + Foam * 6);
            Quad(-0.5f, 0.5f, 0f, Water);
            for (int i = 0; i < Foam; i++)
                Quad(0f, 0.02f, 0.012f, Crest);
            for (int i = 0; i <= Foam; i++)
            {
                corners.Triangle(i * 4, i * 4 + 1, i * 4 + 2);
                corners.Triangle(i * 4, i * 4 + 2, i * 4 + 3);
            }
            mesh = corners.Mesh("Stream");
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i] = GroundMark.Lane(AbilityFx.Danger);
                streams[i] = new GameObject("Stream");
                streams[i].transform.SetParent(things.Root, false);
                PaulingoFlames.Show(streams[i], mesh);
                streams[i].SetActive(false);
            }
            netMesh = Net();
            for (int i = 0; i < nets.Length; i++)
            {
                nets[i] = new GameObject("Rain");
                nets[i].transform.SetParent(things.Root, false);
                PaulingoFlames.Show(nets[i], netMesh);
                nets[i].SetActive(false);
            }
            splashes = AbilityFx.Puffs("Splashes", things.Root, false, new Color(0.8f, 0.94f, 1f, 0.7f), 0.2f, 0.3f, 0f, Splashes);
            var go = new GameObject("Far Lightning");
            go.transform.SetParent(things.Root, false);
            go.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            sky = go.AddComponent<Light>();
            sky.type = LightType.Directional;
            sky.shadows = LightShadows.None;
            sky.color = Sky;
            sky.intensity = 0f;
            sky.enabled = false;
        }

        readonly PaulingoFlames.Corners corners;

        // Streaks on a disc of the size 1, twice the same above each other: one height lower it looks as before. They face the
        // camera, which always looks north-east.
        static Mesh Net()
        {
            var net = new PaulingoFlames.Corners(Streaks * 8, Streaks * 24);
            Vector3 wide = new Vector3(1f, 0f, -1f).normalized * (StreakWide * 0.5f);
            Color head = new Color(0.86f, 0.96f, 1f, 0.55f), tail = new Color(0.86f, 0.96f, 1f, 0f);
            for (int i = 0; i < Streaks * 2; i++)
            {
                int n = i % Streaks;
                // evenly and without a pattern: the golden angle, and a height of its own
                Vector3 foot = PowdermanMath.Turned(Vector3.forward, n * 137.508f) * (HarborRadius * Mathf.Sqrt((n + 0.5f) / Streaks));
                foot.y = NetHigh * (Mathf.Repeat(n * 0.754878f, 1f) + i / Streaks);
                Vector3 top = foot + new Vector3(StreakLong * 0.16f, StreakLong, 0f);
                int a = net.Add(foot - wide, head);
                net.Add(foot + wide, head);
                net.Add(top + wide, tail);
                net.Add(top - wide, tail);
                net.Triangle(a, a + 1, a + 2);
                net.Triangle(a, a + 2, a + 3);
                net.Triangle(a, a + 2, a + 1);
                net.Triangle(a, a + 3, a + 2);
            }
            return net.Mesh("Rain");
        }

        const float HarborRadius = Dustline.Raid.HarborPlan.ArenaRadius;

        // Along x, looking up.
        void Quad(float from, float to, float height, Color color)
        {
            corners.Add(new Vector3(from, height, -0.5f), color);
            corners.Add(new Vector3(from, height, 0.5f), color);
            corners.Add(new Vector3(to, height, 0.5f), color);
            corners.Add(new Vector3(to, height, -0.5f), color);
        }

        public bool Runs => on;

        public void Begin(in MungelArena where, float randomShift)
        {
            arena = where;
            shift = randomShift;
            start = Time.time;
            nextDrip = 0f;
            on = true;
            flash = Time.time + 0.5f;
        }

        public void Tick(float dt, GameObject owner, Faction faction, float power)
        {
            if (!on)
                return;
            float age = Time.time - start, wet = age - MungelMath.RainWarn;
            if (wet >= MungelMath.RainSeconds)
            {
                Clear();
                return;
            }
            for (int i = 0; i < marks.Length; i++)
            {
                float z = MungelMath.StreamAt(i, shift), half = MungelMath.StreamHalfLength(z, arena.Radius);
                var middle = new Vector3(arena.Centre.x, arena.Centre.y, arena.Centre.z + z);
                if (wet < 0f)
                {
                    marks[i].ShowLane(middle + Vector3.right * half, Vector3.left, MungelMath.StreamHalf * 2f, half * 2f, age / MungelMath.RainWarn);
                    continue;
                }
                marks[i].Hide();
                // it shoots in from the hull and dries up behind itself
                float head = Mathf.Clamp01(wet / 0.35f), tail = Mathf.Clamp01((wet - MungelMath.RainSeconds + 0.5f) / 0.5f);
                Transform t = streams[i].transform;
                t.position = middle + new Vector3(half * (1f - head - tail), 0.05f, 0f);
                t.localScale = new Vector3(Mathf.Max(0.01f, 2f * half * (head - tail)), 1f, MungelMath.StreamHalf * 2f);
                streams[i].SetActive(true);
            }
            Rain(age);
            if (wet < 0.35f)
                return;
            corners.Again();
            Quad(-0.5f, 0.5f, 0f, Water);
            for (int i = 0; i < Foam; i++)
            {
                float x = 0.5f - Mathf.Repeat(i / (float)Foam + wet * 0.3f, 1f);
                Quad(Mathf.Max(-0.5f, x - 0.018f), x, 0.012f, Crest);
            }
            mesh.vertices = corners.At;
            Push(dt, owner, faction, power);
        }

        void Push(float dt, GameObject owner, Faction faction, float power)
        {
            bool drips = Time.time >= nextDrip;
            if (drips)
                nextDrip = Time.time + MungelMath.StreamDrip;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health who = Health.Active[i];
                Vector3 at = who.transform.position;
                if (who.gameObject == owner || who.Team != Team.Player || who.IsDead || !MungelMath.InStream(at, arena, shift))
                    continue;
                // the edge of the clearing holds him
                if (arena.ToEdge(at, Vector3.left, MungelMath.StreamEdge) > 0.05f && who.TryGetComponent(out PlayerController player) && !player.Carried && who.TryGetComponent(out CharacterController body) && body.enabled)
                    body.Move(Vector3.left * (MungelMath.StreamPush * dt));
                if (drips)
                    AbilityFx.Hurt(who, new Vector3(at.x, arena.Centre.y, at.z), MungelMath.StreamDamage * power, owner, faction);
            }
        }

        void Rain(float age)
        {
            for (int i = 0; i < nets.Length; i++)
            {
                float fallen = Mathf.Repeat(age * (FallSpeed + 4f * i), NetHigh);
                nets[i].transform.SetPositionAndRotation(arena.Centre + new Vector3(-0.16f * fallen, -fallen, 0f), Quaternion.Euler(0f, 0f, 0f));
                nets[i].transform.localScale = new Vector3(i == 0 ? 1f : -0.93f, 1f, i == 0 ? 1f : -0.93f);
                nets[i].SetActive(true);
            }
            if (Time.time >= nextSplash)
            {
                nextSplash = Time.time + SplashEvery;
                Vector2 spot = Random.insideUnitCircle * arena.Radius;
                splashes.Emit(new ParticleSystem.EmitParams { position = arena.Centre + new Vector3(spot.x, 0.12f, spot.y), velocity = Vector3.up * 0.8f }, 1);
            }
            // soft and rare: a glow that comes and goes, no flicker
            float glow = Mathf.Max(Glow(age - 0.5f), Glow(age - 4.6f));
            sky.enabled = glow > 0.01f;
            sky.intensity = 0.7f * glow;
            if (Time.time < flash)
                return;
            flash = Time.time + 4.1f;
            PaulingoFire.Sound("mungel_thunder", "", arena.Centre, 1f, 0.6f);
        }

        static float Glow(float age) => age < 0f || age > 0.7f ? 0f : Mathf.Sin(Mathf.PI * Mathf.Sqrt(age / 0.7f));

        public void Clear()
        {
            on = false;
            foreach (GroundMark mark in marks)
                mark.Hide();
            foreach (GameObject stream in streams)
                if (stream != null)
                    stream.SetActive(false);
            foreach (GameObject net in nets)
                if (net != null)
                    net.SetActive(false);
            if (sky != null)
                sky.enabled = false;
        }

        public void Destroy()
        {
            foreach (GroundMark mark in marks)
                mark.Destroy();
            Object.Destroy(mesh);
            Object.Destroy(netMesh);
        }
    }
}
