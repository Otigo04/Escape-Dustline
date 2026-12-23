using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    public enum StrikeTarget { Mast, Wire, Mines, Meadow }

    // Where and when the lightning strikes, without a scene. Same seed, same strikes. Always in the open, never on a way
    // through the wall, and never twice in a row at about the same place.
    public static class LightningPlan
    {
        public const float WarnSeconds = 4f, RingSeconds = 2f, Every = 3f, Radius = 3f;
        public const int Strikes = 14;
        const float First = WarnSeconds + RingSeconds, Apart = 14f, Keep = 4f;
        // the middle of the wire at the foot of the wall
        public const float WireX = -12.6f;
        // the mast on the signals section stands on the wall walk
        public static readonly Vector3 Mast = new Vector3(-23f, CheckpointPlan.WalkLevel, 72f);

        public static float Seconds => First + (Strikes - 1) * Every + 4f;
        public static float At(int i) => First + i * Every;

        // Cabinet number i springs open with one of the strikes.
        public static int StrikeOfLocker(int i) => 1 + i * 2;

        public readonly struct Strike
        {
            public readonly StrikeTarget Target;
            public readonly Vector3 Position;

            public Strike(StrikeTarget target, Vector3 position)
            {
                Target = target;
                Position = position;
            }
        }

        public static Strike[] Roll(int seed)
        {
            var random = new System.Random(seed ^ 0x7A3D);
            var strikes = new Strike[Strikes];
            // the mast first: everybody sees where this comes from
            strikes[0] = new Strike(StrikeTarget.Mast, Mast);
            for (int i = 1; i < Strikes; i++)
            {
                StrikeTarget target = i % 3 == 1 ? StrikeTarget.Mines : i % 3 == 2 ? StrikeTarget.Wire : StrikeTarget.Meadow;
                Vector3 at = default;
                for (int attempt = 0; attempt < 60; attempt++)
                {
                    at = Pick(target, random);
                    if ((at - strikes[i - 1].Position).sqrMagnitude > Apart * Apart && Allowed(target, at))
                        break;
                }
                strikes[i] = new Strike(target, at);
            }
            return strikes;
        }

        static Vector3 Pick(StrikeTarget target, System.Random random)
        {
            float a = (float)random.NextDouble(), b = (float)random.NextDouble();
            switch (target)
            {
                case StrikeTarget.Mines:
                    Rect field = CheckpointPlan.MineFields[random.Next(CheckpointPlan.MineFields.Length)];
                    return new Vector3(Mathf.Lerp(field.xMin + 3f, field.xMax - 3f, a), 0f, Mathf.Lerp(field.yMin + 3f, field.yMax - 3f, b));
                case StrikeTarget.Wire:
                    return new Vector3(WireX, 0f, Mathf.Lerp(-CheckpointPlan.HalfZ + 6f, CheckpointPlan.HalfZ - 6f, b));
                default:
                    return new Vector3(Mathf.Lerp(-4f, 42f, a), 0f, Mathf.Lerp(-74f, 74f, b));
            }
        }

        public static bool Allowed(StrikeTarget target, Vector3 at)
        {
            if (target == StrikeTarget.Mast)
                return true;
            // not where people step out of the wall, and not into the tower
            if (target == StrikeTarget.Wire)
                return !CheckpointGround.InPassage(at.z, Keep);
            Vector3 eye = at - CheckpointPlan.Eye;
            if (eye.x * eye.x + eye.z * eye.z < (CheckpointPlan.EyeRadius + Keep) * (CheckpointPlan.EyeRadius + Keep))
                return false;
            return target == StrikeTarget.Mines || CheckpointGround.Open(at.x, at.z, Radius);
        }
    }

    // The wire hums: a thunderstorm over the wall. The light goes, it rains, and lightning strikes the mast, the wire and the
    // mine fields, a ring on the ground two seconds before. Mines go up in chains, and the electric locks of four cabinets
    // inside the wall spring open and stay open.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class WireStorm
    {
        const float EnemyHit = 140f, PlayerHit = 40f, Shove = 9f, StunSeconds = 1.5f, MinesWithin = 4.5f;
        const float BoltSeconds = 0.32f, BoltHeight = 30f, Dark = 0.62f, DarkSeconds = 4f, SkyEvery = 0.12f, HumEvery = 2.5f, LightRange = 30f;
        const int Drops = 100, BoltPoints = 12;

        readonly Transform parent;
        readonly HazardZone hand;
        readonly Mark ring;
        readonly LineRenderer[] bolt = new LineRenderer[2];
        readonly LockedCabinet[] cabinets = new LockedCabinet[CheckpointLayout.Lockers.Length];
        readonly System.Func<SkyState, SkyState> mine;
        System.Func<SkyState, SkyState> inner;
        LightningPlan.Strike[] strikes;
        ParticleSystem rain;
        Light flash;
        float t, dark, skyDark, nextSky, nextHum, boltUntil, nextJag;
        int next;
        bool sky;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, LightningPlan.Seconds - t) : 0f;
        // where it strikes next
        public Vector3 Place => strikes == null ? CheckpointLayout.FindEvent(CheckpointEventPlan.SpotOf(CheckpointEvent.Thunderstorm)).Position : strikes[Mathf.Min(next, strikes.Length - 1)].Position;
        // on the road, before the bridge
        public static Vector3 Beside => new Vector3(38f, 0f, -4f);

        public WireStorm(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Lightning Hits");
            ring = Mark.Disc(Enemies.AbilityFx.Current);
            for (int i = 0; i < bolt.Length; i++)
                bolt[i] = Enemies.AbilityFx.Line("Lightning", parent, CheckpointModels.Bolt, i == 0 ? 0.34f : 0.14f, BoltPoints);
            for (int i = 0; i < cabinets.Length; i++)
                cabinets[i] = new LockedCabinet(parent, CheckpointLayout.Lockers[i]);
            mine = Tint;
        }

        public bool Begin(int seed)
        {
            Running = true;
            t = nextHum = nextSky = 0f;
            next = 0;
            strikes = LightningPlan.Roll(seed);
            if (rain == null)
            {
                FxAssets fx = FxAssets.Load();
                if (fx != null)
                {
                    rain = AmbientParticles.Create(parent, "Rain", Vector3.zero, 0f, 0.5f, 0f, 0.09f, new Color(0.75f, 0.86f, 0.95f, 0.65f), new Vector3(26f, 1f, 26f), fx.smoke, new Vector2(2f, 1f));
                    ParticleSystem.MainModule main = rain.main;
                    main.prewarm = false;
                    main.maxParticles = Drops;
                    ParticleSystem.VelocityOverLifetimeModule velocity = rain.velocityOverLifetime;
                    velocity.x = new ParticleSystem.MinMaxCurve(2f, 2.6f);
                    velocity.y = new ParticleSystem.MinMaxCurve(-19f, -15f);
                    velocity.z = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
                    var look = rain.GetComponent<ParticleSystemRenderer>();
                    look.renderMode = ParticleSystemRenderMode.Stretch;
                    look.velocityScale = 0.05f;
                    look.lengthScale = 2f;
                }
                if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                    flash = ForestModels.Lamp(parent, "Lightning Light", Vector3.up * 8f, CheckpointModels.Bolt, LightRange, 0f);
            }
            if (!sky)
            {
                sky = true;
                inner = World.MapSky.Modifier;
                World.MapSky.Modifier = mine;
            }
            CheckpointSounds.PlayFlat(CheckpointSounds.ThunderFar, 0.8f, 0.7f);
            return true;
        }

        SkyState Tint(SkyState s)
        {
            if (inner != null)
                s = inner(s);
            if (dark <= 0f)
                return s;
            SkyState storm = s;
            storm.SunColor = Color.Lerp(s.SunColor, new Color(0.62f, 0.72f, 0.9f), 0.7f);
            storm.SunIntensity = s.SunIntensity * (1f - Dark);
            storm.ShadowStrength = s.ShadowStrength * 0.3f;
            storm.AmbientSky = s.AmbientSky * new Color(0.6f, 0.68f, 0.82f);
            storm.AmbientEquator = s.AmbientEquator * new Color(0.6f, 0.68f, 0.82f);
            return SkyState.Lerp(s, storm, dark);
        }

        // Every frame, also afterwards: the light comes back slowly, and the cabinets open.
        public void Tick(float dt, Health player, EventLoot loot)
        {
            foreach (LockedCabinet cabinet in cabinets)
                cabinet.Tick(dt);
            if (sky)
                Sky(dt, player);
            Fade(dt);
            if (!Running)
                return;
            t += dt;
            if (t >= nextHum)
            {
                nextHum = t + HumEvery;
                float z = player != null ? player.transform.position.z : 0f;
                CheckpointSounds.Play(CheckpointSounds.WireHum, new Vector3(LightningPlan.WireX, 1f, z), 0.8f);
                CombatFx.Arc(new Vector3(LightningPlan.WireX, 1.4f, z - 3f), new Vector3(LightningPlan.WireX, 1.2f, z + 3f), CheckpointModels.Bolt);
            }
            if (next < strikes.Length)
            {
                float left = LightningPlan.At(next) - t;
                if (left <= LightningPlan.RingSeconds)
                    ring.ShowDisc(strikes[next].Position, LightningPlan.Radius, 1f - left / LightningPlan.RingSeconds);
                if (left <= 0f)
                    Strike(next++, loot);
            }
            if (t >= LightningPlan.Seconds)
            {
                Running = false;
                ring.Hide();
            }
        }

        void Strike(int number, EventLoot loot)
        {
            LightningPlan.Strike strike = strikes[number];
            Vector3 at = strike.Position;
            ring.Hide();
            boltUntil = Time.time + BoltSeconds;
            nextJag = 0f;
            if (flash != null)
            {
                flash.transform.position = at + Vector3.up * 6f;
                flash.intensity = 14f;
            }
            CombatFx.Shock(at, LightningPlan.Radius);
            CombatFx.Shake(0.45f * QuarryModels.Near(at, 32f));
            QuarryPuffs.Burst(at, 1.2f, QuarryPuffs.Smoke, 4, 1.4f);
            CheckpointSounds.Play(CheckpointSounds.Thunder, at, 1f, 0.8f);
            CheckpointSounds.PlayFlat(CheckpointSounds.ThunderFar, 0.35f + 0.5f * QuarryModels.Near(at, 60f), 0.9f);
            CheckpointHits.Circle(hand, at, LightningPlan.Radius, EnemyHit, PlayerHit, Shove, StunSeconds);
            if (strike.Target == StrikeTarget.Mines)
                BorderMines.TriggerAround(at, MinesWithin);
            for (int i = 0; i < cabinets.Length; i++)
                if (LightningPlan.StrikeOfLocker(i) == number)
                    cabinets[i].Open(loot, i % 2 == 0 ? EventLoot.Weapons : EventLoot.Crate);
        }

        void Fade(float dt)
        {
            bool shows = Time.time < boltUntil;
            if (shows && Time.time >= nextJag)
            {
                nextJag = Time.time + 0.07f;
                Vector3 at = strikes[Mathf.Max(0, next - 1)].Position, top = at + new Vector3(3f, BoltHeight, 2f);
                Enemies.AbilityFx.Jag(bolt[0], top, at, 1.3f);
                Enemies.AbilityFx.Jag(bolt[1], Vector3.Lerp(top, at, 0.45f), at + new Vector3(2.4f, 0f, -1.8f), 1f);
            }
            if (!shows && bolt[0].enabled)
                bolt[0].enabled = bolt[1].enabled = false;
            if (flash != null && flash.intensity > 0f)
                flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, dt * 32f);
        }

        void Sky(float dt, Health player)
        {
            dark = Mathf.MoveTowards(dark, Running ? 1f : 0f, dt / DarkSeconds);
            if (rain != null)
            {
                ParticleSystem.EmissionModule emission = rain.emission;
                emission.rateOverTime = 180f * dark * Profile.GraphicsApplier.Knobs.ParticleDensity;
                if (player != null)
                    rain.transform.position = player.transform.position + Vector3.up * 7f;
            }
            if (Time.time >= nextSky && dark != skyDark)
            {
                nextSky = Time.time + SkyEvery;
                skyDark = dark;
                if (DayNightCycle.Instance != null)
                    DayNightCycle.Instance.Refresh();
            }
            if (!Running && dark <= 0f && skyDark <= 0f)
                Clear();
        }

        // Takes our sky away. Somebody may have put a new one over it, then ours only passes the light on.
        void Clear()
        {
            sky = false;
            if (World.MapSky.Modifier == mine)
                World.MapSky.Modifier = inner;
        }

        public void Stop()
        {
            ring.Hide();
            bolt[0].enabled = bolt[1].enabled = false;
            if (flash != null)
                flash.intensity = 0f;
        }

        public void Destroy()
        {
            ring.Destroy();
            // the map may have taken its own sky away already, so it is not put back
            if (sky && World.MapSky.Modifier == mine)
                World.MapSky.Modifier = null;
        }
    }

    // A steel cabinet with an electric lock, red until lightning strikes the wire. What is in it lies there only from then on,
    // so nobody can reach through the door.
    public sealed class LockedCabinet
    {
        const float Width = 1.6f, Height = 2.1f, Depth = 0.8f, Sheet = 0.06f, OpenSeconds = 0.5f, OpenDegrees = 115f;

        readonly CheckpointLayout.Locker locker;
        readonly Transform root;
        readonly Transform[] leaves = new Transform[2];
        readonly GameObject red, green;
        readonly StoreyThing storey;
        float swing;

        public bool IsOpen { get; private set; }

        public LockedCabinet(Transform parent, CheckpointLayout.Locker locker)
        {
            this.locker = locker;
            root = QuarryModels.Empty("Cabinet " + locker.Id, parent, locker.Position, locker.Yaw);
            Color steel = CheckpointModels.Steel, petrol = CheckpointModels.Petrol;
            HazardParts.Box(root, "Back", new Vector3(0f, Height * 0.5f, Depth * 0.5f - Sheet * 0.5f), new Vector3(Width, Height, Sheet), steel);
            HazardParts.Box(root, "Top", new Vector3(0f, Height - Sheet * 0.5f, 0f), new Vector3(Width - 0.01f, Sheet, Depth - 0.02f), steel);
            foreach (float side in new[] { -1f, 1f })
                HazardParts.Box(root, "Side", new Vector3(side * (Width - Sheet) * 0.5f, Height * 0.5f - 0.01f, -0.01f), new Vector3(Sheet, Height - 0.03f, Depth - 0.05f), steel);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                leaves[i] = QuarryModels.Empty("Leaf", root, root.TransformPoint(new Vector3(side * (Width * 0.5f - Sheet), 0f, -Depth * 0.5f)), locker.Yaw);
                HazardParts.Box(leaves[i], "Door", new Vector3(-side * (Width * 0.25f - Sheet * 0.5f), Height * 0.5f, 0f), new Vector3(Width * 0.5f - Sheet - 0.01f, Height - 0.14f, 0.05f), petrol);
                HazardParts.Box(leaves[i], "Handle", new Vector3(-side * (Width * 0.5f - 0.2f), Height * 0.5f, -0.05f), new Vector3(0.05f, 0.34f, 0.06f), CheckpointModels.Concrete);
            }
            HazardParts.Box(root, "Lock", new Vector3(0f, Height + 0.09f, -Depth * 0.25f), new Vector3(0.46f, 0.18f, 0.2f), HazardParts.Dark);
            red = HazardParts.Box(root, "Lock Red", new Vector3(-0.1f, Height + 0.09f, -Depth * 0.25f - 0.11f), new Vector3(0.1f, 0.1f, 0.04f), CheckpointModels.Red, true).gameObject;
            green = HazardParts.Box(root, "Lock Green", new Vector3(0.1f, Height + 0.09f, -Depth * 0.25f - 0.11f), new Vector3(0.1f, 0.1f, 0.04f), CheckpointModels.Green, true).gameObject;
            green.SetActive(false);
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * (Height * 0.5f);
            box.size = new Vector3(Width, Height, Depth);
            QuarryModels.Block(root, box.center, box.size);
            CheckpointModels.NoShadow(root);
            storey = new StoreyThing(root);
        }

        public void Open(EventLoot loot, string kind)
        {
            if (IsOpen)
                return;
            IsOpen = true;
            red.SetActive(false);
            green.SetActive(true);
            // on the threshold: the block of the cabinet would keep a hand away from its back
            loot.Make(kind, root.TransformPoint(new Vector3(0f, 0f, -0.12f)), Quaternion.Euler(0f, locker.Yaw, 0f), null);
            Vector3 at = root.TransformPoint(new Vector3(0f, Height, -Depth * 0.5f));
            CombatFx.Arc(at + root.right * 0.6f, at - root.right * 0.6f, CheckpointModels.Bolt);
            CheckpointSounds.Play(CheckpointSounds.LockPop, at);
        }

        public void Tick(float dt)
        {
            storey.Tick();
            if (!IsOpen || swing >= 1f)
                return;
            swing = Mathf.MoveTowards(swing, 1f, dt / OpenSeconds);
            float turn = OpenDegrees * Mathf.SmoothStep(0f, 1f, swing);
            leaves[0].localRotation = Quaternion.Euler(0f, turn, 0f);
            leaves[1].localRotation = Quaternion.Euler(0f, -turn, 0f);
        }
    }
}
