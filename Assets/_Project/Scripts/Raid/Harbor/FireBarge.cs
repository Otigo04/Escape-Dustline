using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // How the burning barge drifts and what puts it out, without a scene.
    public static class BargeDrift
    {
        public const float WarnSeconds = 4f, DriftSeconds = 50f, BlastWarn = 3f, SinkSeconds = 6f, UnloadSeconds = 5f;
        public const float HalfLength = 7f, HalfWidth = 3f;
        public const int Barrels = 8;
        public const float BarrelWarn = 1.2f, BarrelRadius = 5f, BlastRadius = 10f;
        // the fire goes from 1 to 0: seconds under a water cannon, seconds with a boat beside it, share of a harpoon that opens
        // the hull to the water
        public const float CannonSeconds = 5f, BoatSeconds = 8f, HarpoonShare = 0.5f;
        public const float BoatWithin = 5.5f;

        public static readonly StreetCourse Course = new StreetCourse(HarborLayout.FireBargeCourse, 6f, HalfLength, HalfWidth);

        // Her middle stops where the bow touches the quay.
        public static readonly float Stop = FindStop();

        static float FindStop()
        {
            for (float s = Course.Length; s > 0f; s -= 0.1f)
                if (Course.Point(s).x + Course.Way(s).x * HalfLength <= HarborPlan.Basin.xMax - 0.2f)
                    return s;
            return 0f;
        }

        public static Vector3 Along(float s) => Course.Point(Mathf.Clamp(s, 0f, Stop));

        // the middle of the great blast: her bow at the edge of the quay
        public static Vector3 BlastAt
        {
            get
            {
                Vector3 bow = Course.Point(Stop) + Course.Way(Stop) * HalfLength;
                return new Vector3(bow.x, 0f, bow.z);
            }
        }

        // when a barrel goes up, seconds after the event began: spread over the drift, none in the last seconds
        public static float BarrelAt(int i) => WarnSeconds + Mathf.Lerp(0.14f, 0.86f, i / (Barrels - 1f)) * DriftSeconds;

        // Distance of a point from her hull, flat.
        public static float FromHull(Vector3 middle, Vector3 way, Vector3 point)
        {
            Vector3 d = point - middle;
            float along = Mathf.Max(0f, Mathf.Abs(d.x * way.x + d.z * way.z) - HalfLength), side = Mathf.Max(0f, Mathf.Abs(d.x * way.z - d.z * way.x) - HalfWidth);
            return Mathf.Sqrt(along * along + side * side);
        }
    }

    // That is not a lantern: a burning barge full of barrels drifts in from the sea, between casino and freighter, towards
    // the east quay. One barrel after the other goes up. Whoever puts the fire out in time, with a water cannon, a harpoon in
    // the hull or a boat beside her, gets the whole load on the quay. Otherwise she blows up there, a ring shows it 3 s before.
    public sealed class FireBarge
    {
        const float BarrelEnemy = 90f, BarrelPlayer = 20f, BlastEnemy = 220f, BlastPlayer = 55f, Shove = 12f, FlameEvery = 0.22f, HissEvery = 0.6f;
        const string Ship = "fire_barge";

        // the owner never came to fetch it. Ids of the item catalog.
        static readonly string[] Cargo = { "silver_cutlery", "music_box", "coffee_tin", "ruby_brooch" };

        readonly Transform parent;
        readonly HazardZone hand;
        readonly Mark barrelRing, blastRing;
        readonly Transform[] barrels = new Transform[BargeDrift.Barrels];
        Transform barge;
        Light glow;
        float t, s, nextFlame, nextSound, nextHiss, wetUntil, ends = float.PositiveInfinity, sinks = -1f;
        int gone;
        bool used, listening;

        public bool Running { get; private set; }
        // 1 burns, 0 is out
        public float Fire { get; private set; } = 1f;
        public bool Saved { get; private set; }
        public float Left => Running && !Saved ? Mathf.Max(0f, BlowsAt - t) : 0f;
        static float BlowsAt => BargeDrift.WarnSeconds + BargeDrift.DriftSeconds + BargeDrift.BlastWarn;
        public Vector3 Place { get; private set; } = Flat(HarborLayout.FireBargeCourse[0]);
        // on the east quay, out of the great ring
        public static Vector3 Beside => new Vector3(27f, 0f, 9f);

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        BoxCollider hull;

        public FireBarge(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Fire Barge Hits");
            barrelRing = Mark.Disc(HarborModels.Red);
            blastRing = Mark.Disc(HarborModels.Red);
        }

        public static IEnumerable<string> Things() => Cargo;

        public bool Begin()
        {
            if (used)
                return false;
            used = Running = true;
            t = s = 0f;
            Vector3 at = BargeDrift.Along(0f);
            // her length lies along x like that of the model
            barge = HarborModels.Make(HarborContent.FireBarge, parent, at, 0f) ?? Plain(at);
            // stops harpoons, water and bullets, whatever the model brings along
            hull = QuarryModels.Empty("Hull Collider", barge, at).gameObject.AddComponent<BoxCollider>();
            hull.center = new Vector3(0f, 0.6f, 0f);
            hull.size = new Vector3(BargeDrift.HalfLength * 2f - 0.6f, 3.6f, BargeDrift.HalfWidth * 2f - 0.4f);
            for (int i = 0; i < barrels.Length; i++)
                barrels[i] = HarborModels.Part(barge, "Anim_Barrel_" + i);
            if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                glow = ForestModels.Lamp(barge, "Barge Fire", at + Vector3.up * 4f, new Color(1f, 0.55f, 0.2f), 16f, 5f);
            Kindle();
            WaterCannon.Douse += OnDouse;
            HarpoonGun.Hit += OnHarpoon;
            listening = true;
            Follow();
            HarborSounds.PlayFlat(HarborSounds.BargeFire, 0.6f);
            return true;
        }

        Transform Plain(Vector3 at)
        {
            Transform made = QuarryModels.Empty("Fire Barge", parent, at);
            HazardParts.Box(made, "Hull", new Vector3(0f, 0.2f, 0f), new Vector3(14f, 1.6f, 5.4f), HarborModels.Rust);
            HazardParts.Box(made, "Deck", new Vector3(0f, 1.03f, 0f), new Vector3(13.4f, 0.08f, 4.8f), HarborModels.Wood);
            for (int i = 0; i < BargeDrift.Barrels; i++)
                HazardParts.Box(made, "Anim_Barrel_" + i, new Vector3(-4.8f + i / 2 * 3.2f, 1.6f, i % 2 == 0 ? -1.2f : 1.2f), new Vector3(0.8f, 1.1f, 0.8f), i % 3 == 0 ? HazardParts.Yellow : HazardParts.Red);
            return made;
        }

        void Quiet()
        {
            if (!listening)
                return;
            listening = false;
            WaterCannon.Douse -= OnDouse;
            HarpoonGun.Hit -= OnHarpoon;
        }

        void OnDouse(Vector3 at, float radius)
        {
            if (Running && BargeDrift.FromHull(Place, BargeDrift.Course.Way(s), at) < radius + 1f)
                wetUntil = Time.time + 0.3f;
        }

        void OnHarpoon(Vector3 at)
        {
            if (!Running || Saved || BargeDrift.FromHull(Place, BargeDrift.Course.Way(s), at) > 1f)
                return;
            HarborSpray.Ring(new Vector3(at.x, HarborPlan.WaterY, at.z), 1.5f, 10, 4f);
            Quench(BargeDrift.HarpoonShare);
        }

        void Quench(float share)
        {
            if (Saved || !Running || t >= BlowsAt)
                return;
            Fire = Mathf.Max(0f, Fire - share);
            if (Time.time >= nextHiss)
            {
                nextHiss = Time.time + HissEvery;
                HarborSounds.Play(HarborSounds.FireHiss, Place, 0.8f);
                for (int i = 0; i < HarborSpray.Share(4); i++)
                    HarborSpray.Rise(Place + Vector3.up * 2f, 3f, HarborModels.Mist, 2.4f, 2f);
            }
            if (Fire > 0f)
                return;
            Saved = true;
            barrelRing.Hide();
            blastRing.Hide();
            if (glow != null)
                glow.intensity = 0f;
            RaidEscalation.Announce("The fire is out. Her load is yours, on the east quay");
        }

        void Follow()
        {
            Vector3 at = BargeDrift.Along(s), way = BargeDrift.Course.Way(Mathf.Clamp(s, 0.6f, BargeDrift.Stop));
            Place = Flat(at);
            float deep = sinks >= 0f ? Mathf.Pow(Mathf.Clamp01(sinks / BargeDrift.SinkSeconds), 2f) * 5f : 0f;
            // its bow is +x or -x, she looks the same from both ends
            barge.SetPositionAndRotation(at + Vector3.up * (Mathf.Sin(t * 1.3f) * 0.07f - deep), Quaternion.LookRotation(new Vector3(-way.z, 0f, way.x)) * Quaternion.Euler(Mathf.Sin(t) * 1.5f, 0f, deep * 3f));
            if (sinks < 0f)
                HarborTraffic.Set(Ship, at, way, BargeDrift.HalfLength, BargeDrift.HalfWidth);
        }

        public void Tick(float dt, HarborLanding ground, EventLoot loot)
        {
            if (!Running)
                return;
            t += dt;
            Flicker();
            if (sinks >= 0f)
            {
                sinks += dt;
                Follow();
                if (Random.value < 0.3f)
                    HarborSpray.Ring(new Vector3(Place.x, HarborPlan.WaterY, Place.z), 4f, 2, 1.5f);
                if (sinks >= BargeDrift.SinkSeconds)
                    End();
                return;
            }
            // saved she is towed in by nobody in particular, a little faster
            s = Mathf.Min(BargeDrift.Stop, s + BargeDrift.Stop / BargeDrift.DriftSeconds * (Saved ? 2f : t < BargeDrift.WarnSeconds ? 0f : 1f) * dt);
            Follow();
            if (Saved)
            {
                if (s >= BargeDrift.Stop && float.IsPositiveInfinity(ends))
                {
                    ends = t + BargeDrift.UnloadSeconds;
                    Unload(ground, loot);
                }
                if (t >= ends)
                    Sink();
                return;
            }
            Burn();
            if (Time.time < wetUntil)
                Quench(dt / BargeDrift.CannonSeconds);
            if (HarborBoats.Riding && BargeDrift.FromHull(Place, BargeDrift.Course.Way(s), HarborBoats.Position) < BargeDrift.BoatWithin)
                Quench(dt / BargeDrift.BoatSeconds);
            if (Saved)
                return;
            Barrel();
            float left = BlowsAt - t;
            if (left <= BargeDrift.BlastWarn)
                blastRing.ShowDisc(BargeDrift.BlastAt, BargeDrift.BlastRadius, 1f - left / BargeDrift.BlastWarn);
            if (left <= 0f)
                Blow(ground, loot);
        }

        // The fire on her deck, seen from far: a few burning places that shrink while it is put out. X, z on the deck and size.
        static readonly Vector3[] Hearths = { new Vector3(-5.4f, 0.9f, 1.3f), new Vector3(-3.4f, -0.9f, 1.7f), new Vector3(-1.2f, 1.1f, 1.5f), new Vector3(0.9f, -0.8f, 1.8f), new Vector3(3f, 1f, 1.6f), new Vector3(5.2f, -0.6f, 1.4f) };
        static readonly Mesh[] pools = new Mesh[3];
        readonly Transform[] fires = new Transform[Hearths.Length];

        void Kindle()
        {
            for (int i = 0; i < fires.Length; i++)
            {
                Mesh pool = pools[i % pools.Length];
                if (pool == null)
                    pool = pools[i % pools.Length] = Enemies.PaulingoFlames.Pool(i);
                fires[i] = QuarryModels.Empty("Deck Fire", barge, barge.position);
                fires[i].localPosition = new Vector3(Hearths[i].x, 1.12f, Hearths[i].y);
                fires[i].localRotation = Quaternion.Euler(0f, i * 67f, 0f);
                Enemies.PaulingoFlames.Show(fires[i].gameObject, pool);
            }
        }

        void Flicker()
        {
            float size = Running && !Saved ? Mathf.Sqrt(Fire) : 0f;
            for (int i = 0; i < fires.Length; i++)
                if (fires[i] != null)
                {
                    fires[i].gameObject.SetActive(size > 0.02f);
                    float wide = Hearths[i].z * size;
                    fires[i].localScale = new Vector3(wide, wide * (1.5f + 0.5f * Mathf.PerlinNoise(t * 3.5f, i * 7.3f)), wide);
                }
        }

        void Burn()
        {
            if (glow != null)
                glow.intensity = (4f + Mathf.PerlinNoise(t * 5f, 0f) * 3f) * Fire;
            if (t >= nextSound)
            {
                nextSound = t + 3f;
                HarborSounds.Play(HarborSounds.BargeFire, Place, 0.4f + 0.6f * Fire);
            }
            if (t < nextFlame)
                return;
            nextFlame = t + FlameEvery;
            // on her deck, turned with her
            Vector3 at = barge.TransformPoint(new Vector3(Random.Range(-5.5f, 5.5f), 1.4f, Random.Range(-1.8f, 1.8f)));
            CombatFx.Flame(at, Mathf.Lerp(0.7f, 1.8f, Fire));
            HarborSpray.Rise(at + Vector3.up, 0.5f, QuarryPuffs.Smoke, 2.2f, 3f);
        }

        void Barrel()
        {
            if (gone >= BargeDrift.Barrels)
                return;
            float left = BargeDrift.BarrelAt(gone) - t;
            if (left > BargeDrift.BarrelWarn)
                return;
            Transform barrel = barrels[gone];
            Vector3 at = barrel != null ? Flat(barrel.position) : Place;
            var ring = new Vector3(at.x, HarborPlan.WaterY + 0.3f, at.z);
            if (left > 0f)
            {
                barrelRing.ShowDisc(ring, BargeDrift.BarrelRadius, 1f - left / BargeDrift.BarrelWarn);
                return;
            }
            barrelRing.Hide();
            gone++;
            if (barrel != null)
                barrel.gameObject.SetActive(false);
            CombatFx.BigExplosion(at + Vector3.up, 3f, false);
            CombatFx.Shake(0.3f * QuarryModels.Near(at, 30f));
            HarborSounds.Play(HarborSounds.BarrelBlast, at);
            HarborSpray.Ring(ring, 3f, 8, 4f);
            Blast(at, BargeDrift.BarrelRadius, BarrelEnemy, BarrelPlayer, Shove * 0.6f, 1f);
        }

        void Blow(HarborLanding ground, EventLoot loot)
        {
            blastRing.Hide();
            barrelRing.Hide();
            Vector3 at = BargeDrift.BlastAt;
            CombatFx.BigExplosion(at + Vector3.up, 7f, true);
            CombatFx.Shake(0.8f * QuarryModels.Near(at, 50f));
            QuarryPuffs.Cloud(at + Vector3.up * 2f, 5f, QuarryPuffs.Smoke, 8, 6f);
            HarborSpray.Ring(new Vector3(at.x, HarborPlan.WaterY, at.z), 6f, 30, 8f);
            HarborSounds.Play(HarborSounds.BargeBlast, at);
            Blast(at, BargeDrift.BlastRadius, BlastEnemy, BlastPlayer, Shove, 2f);
            // one crate was thrown clear of it
            Put(ground, loot, EventLoot.Crate, new Vector3(9f, 0f, 3f), 40f);
            Fire = 0f;
            Sink();
        }

        void Unload(HarborLanding ground, EventLoot loot)
        {
            HarborSounds.Play(HarborSounds.Gangway, BargeDrift.BlastAt);
            Put(ground, loot, EventLoot.Weapons, new Vector3(3.4f, 0f, -2.4f), 80f);
            Put(ground, loot, EventLoot.Weapons, new Vector3(3.4f, 0f, 2.4f), 100f);
            Put(ground, loot, EventLoot.Crate, new Vector3(6f, 0f, 0f), 90f);
            LuggageLook.Spill(ground.Find(BargeDrift.BlastAt + new Vector3(5f, 0f, 5f), 0.8f), Cargo);
        }

        static void Put(HarborLanding ground, EventLoot loot, string kind, Vector3 off, float yaw)
        {
            Vector3 to = ground.Find(BargeDrift.BlastAt + off, 0.8f);
            loot.Make(kind, to, Quaternion.Euler(0f, yaw, 0f), null);
            CombatFx.Sparkle(to + Vector3.up * 0.6f);
        }

        // Her own hull shields nobody from what goes up on her.
        void Blast(Vector3 at, float radius, float enemy, float player, float shove, float stun)
        {
            hull.enabled = false;
            HarborHits.Circle(hand, at, radius, enemy, player, shove, stun);
            hull.enabled = true;
        }

        void Sink()
        {
            sinks = 0f;
            hull.enabled = false;
            Quiet();
            HarborTraffic.Remove(Ship);
            if (glow != null)
                glow.intensity = 0f;
        }

        void End()
        {
            Running = false;
            Stop();
            barge.gameObject.SetActive(false);
        }

        public void Stop()
        {
            Quiet();
            HarborTraffic.Remove(Ship);
            barrelRing.Hide();
            blastRing.Hide();
        }

        public void Destroy()
        {
            Quiet();
            barrelRing.Destroy();
            blastRing.Destroy();
        }
    }
}
