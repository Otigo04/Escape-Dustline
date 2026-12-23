using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The fireworks as a timetable, without a scene: when the shed goes up, which rockets fly flat over the yard and where.
    public static class FireworkShow
    {
        public const float WarnSeconds = 6f, ShowSeconds = 40f;
        public const float BlastRadius = 8.5f;
        public const int FlatRockets = 7;
        public const float LaneWarn = 1.8f, FlatSpeed = 26f, LaneWidth = 2f, FlatRange = 22f, FlatFrom = 7.6f;
        const float FirstFlat = 5f, Shortest = 9f;
        // seconds between two bursts in the sky
        public const float BurstEvery = 0.5f;

        public static float Seconds => WarnSeconds + ShowSeconds;
        public static Vector3 Shed => CheckpointLayout.FindLandmark("shed").Center;

        public readonly struct Flat
        {
            // seconds after the event began: the lane shows LaneWarn before
            public readonly float At;
            public readonly Vector3 From, Way;
            public readonly float Length;

            public Flat(float at, Vector3 from, Vector3 way, float length)
            {
                At = at;
                From = from;
                Way = way;
                Length = length;
            }

            public Vector3 End => From + Way * Length;
        }

        // Spread over the show and all around the shed, never through the wall.
        public static Flat[] Roll(int seed)
        {
            var random = new System.Random(seed ^ 0x3E11);
            var flats = new Flat[FlatRockets];
            float turn = (float)random.NextDouble() * 360f;
            for (int i = 0; i < FlatRockets; i++)
            {
                float at = WarnSeconds + FirstFlat + i * (ShowSeconds - FirstFlat - 3f) / FlatRockets + (float)random.NextDouble() * 1.5f;
                Vector3 way = Vector3.left, from = Shed;
                float length = 0f;
                // steps by the golden angle: two in a row never fly the same way
                for (int attempt = 0; attempt < 12 && length < Shortest; attempt++)
                {
                    turn += 137.5f;
                    float a = turn * Mathf.Deg2Rad;
                    way = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    from = Shed + way * FlatFrom;
                    length = Free(from, way);
                }
                flats[i] = new Flat(at, from, way, length);
            }
            return flats;
        }

        // How far a rocket flies before the wall, the hall or the edge of the map.
        static float Free(Vector3 from, Vector3 way)
        {
            for (float far = 0f; far < FlatRange; far += 0.5f)
            {
                Vector3 p = from + way * (far + 1f);
                if (p.x > CheckpointPlan.WallWest - 1f || !CheckpointPlan.InMap(p.x, p.z) || CheckpointPlan.CustomsHall.Contains(new Vector2(p.x, p.z)))
                    return far;
            }
            return FlatRange;
        }
    }

    // Who keeps fireworks in a shed: the shed in the yard of confiscated things burns, blows up and fires rockets in every
    // color for forty seconds. Most go up, some fly flat, a red lane shows where. What was locked away in there lies around
    // it, and nobody close by sees much. Their noise covers every shot.
    public sealed class ShedFireworks
    {
        const float BlastEnemy = 200f, BlastPlayer = 55f, RocketEnemy = 90f, RocketPlayer = 28f, RocketRadius = 2.4f, Shove = 11f;
        const float DazzleWithin = 20f, DazzleFirst = 4f, DazzleAgain = 1.2f, DazzleEvery = 9f, HushWithin = 45f;
        const int MostSparks = 110, SparksPerBurst = 20;

        static readonly Color[] colors =
        {
            new Color(1f, 0.32f, 0.26f), new Color(1f, 0.78f, 0.28f), new Color(0.42f, 1f, 0.55f), new Color(0.36f, 0.78f, 1f), new Color(1f, 0.5f, 0.86f), new Color(1f, 0.96f, 0.84f)
        };

        readonly Transform parent;
        readonly HazardZone hand;
        readonly Mark blast, lane;
        readonly HashSet<Health> struck = new HashSet<Health>();
        FireworkShow.Flat[] flats;
        ParticleSystem sparks;
        Transform shed, rocket;
        System.Random random;
        Light glow;
        float t, nextBurst, nextFlame, nextDazzle, laneLength;
        int flat;
        bool used, blown;

        public bool Running { get; private set; }
        public float Left => Running && blown ? Mathf.Max(0f, FireworkShow.Seconds - t) : 0f;
        public static Vector3 Place => FireworkShow.Shed;
        public static Vector3 Beside => FireworkShow.Shed + new Vector3(-11f, 0f, -11f);

        public ShedFireworks(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Fireworks Hits");
            blast = Mark.Disc(CheckpointModels.Red);
            lane = Mark.Lane(CheckpointModels.Red);
        }

        // Once a raid: then there is no shed.
        public bool Begin(int seed)
        {
            if (used)
                return false;
            used = Running = true;
            blown = false;
            t = nextBurst = nextFlame = 0f;
            flat = 0;
            random = new System.Random(seed ^ 0x1234);
            flats = FireworkShow.Roll(seed);
            var found = new List<Transform>();
            ForestModels.InScene("State_", FireworkShow.Shed, 10f, found);
            foreach (Transform state in found)
                if (OldTownModels.Under(state, "Place_ImpoundShed"))
                    shed = state.parent;
            if (sparks == null)
            {
                sparks = Enemies.AbilityFx.Puffs("Fireworks", parent, true, Color.white, 0.5f, 1.2f, 0f, MostSparks);
                ParticleSystem.MainModule main = sparks.main;
                main.gravityModifier = 0.35f;
                sparks.Play();
                rocket = QuarryModels.Empty("Rocket", parent, FireworkShow.Shed);
                HazardParts.Box(rocket, "Stick", new Vector3(0f, 0f, -0.35f), new Vector3(0.05f, 0.05f, 0.9f), QuarryModels.Rust);
                HazardParts.Box(rocket, "Head", new Vector3(0f, 0f, 0.2f), new Vector3(0.18f, 0.18f, 0.5f), colors[0], true);
                rocket.gameObject.SetActive(false);
                if (Profile.GraphicsApplier.Knobs.EffectLights != Profile.EffectLights.None)
                    glow = ForestModels.Lamp(parent, "Fireworks Light", FireworkShow.Shed + Vector3.up * 5f, colors[1], 22f, 0f);
            }
            CheckpointSounds.Play("field_fire", FireworkShow.Shed);
            return true;
        }

        public void Tick(float dt, CheckpointLanding ground, EventLoot loot)
        {
            if (!Running)
                return;
            t += dt;
            if (t >= nextFlame)
            {
                nextFlame = t + 0.16f;
                CombatFx.Flame(FireworkShow.Shed + new Vector3(Random.Range(-4f, 4f), blown ? 0.2f : Random.Range(0.5f, 3.4f), Random.Range(-3f, 3f)), blown ? 1f : 0.6f + t * 0.25f);
            }
            if (glow != null)
                glow.intensity = Mathf.MoveTowards(glow.intensity, blown ? 0.8f : t * 0.5f, dt * 9f);
            if (!blown)
            {
                blast.ShowDisc(FireworkShow.Shed, FireworkShow.BlastRadius, t / FireworkShow.WarnSeconds);
                if (t >= FireworkShow.WarnSeconds)
                    Blow(ground, loot);
                return;
            }
            if (t >= nextBurst && t < FireworkShow.Seconds - 0.6f)
            {
                nextBurst = t + FireworkShow.BurstEvery * Random.Range(0.7f, 1.3f);
                Vector3 up = FireworkShow.Shed + new Vector3(Random.Range(-11f, 11f), Random.Range(4.5f, 11f), Random.Range(-11f, 11f));
                Burst(up, SparksPerBurst, 6f);
                CheckpointSounds.Play(CheckpointSounds.RocketBurst, up, 0.5f, Random.Range(1f, 1.5f));
            }
            if (t >= nextDazzle)
            {
                nextDazzle = t + DazzleEvery;
                CheckpointHits.Dazzle(FireworkShow.Shed, DazzleWithin, DazzleAgain);
            }
            Fly();
            if (t >= FireworkShow.Seconds)
                End();
        }

        void Blow(CheckpointLanding ground, EventLoot loot)
        {
            blown = true;
            blast.Hide();
            Vector3 at = FireworkShow.Shed;
            nextBurst = t;
            nextDazzle = t + DazzleEvery;
            // nobody hears a shot next to this
            NoiseBus.MuteAround(at, HushWithin, FireworkShow.ShowSeconds);
            if (shed != null)
                CheckpointModels.SetState(shed, 1);
            CombatFx.BigExplosion(at + Vector3.up, 5f, true);
            CombatFx.Shake(0.7f * QuarryModels.Near(at, 45f));
            QuarryPuffs.Cloud(at + Vector3.up * 2f, 4f, QuarryPuffs.Smoke, 6, 6f);
            CheckpointSounds.Play(CheckpointSounds.ShedBlast, at);
            CheckpointHits.Circle(hand, at, FireworkShow.BlastRadius, BlastEnemy, BlastPlayer, Shove);
            CheckpointHits.Dazzle(at, DazzleWithin, DazzleFirst);
            for (int i = 0; i < 4; i++)
                Burst(at + new Vector3((i - 1.5f) * 3f, 4f + i % 2 * 3f, 0f), SparksPerBurst, 7f);
            string[] load = { EventLoot.Weapons, EventLoot.Crate, EventLoot.Crate };
            Vector3[] beside = { new Vector3(-8.5f, 0f, -3f), new Vector3(-2f, 0f, -8f), new Vector3(-6.5f, 0f, -7f) };
            for (int i = 0; i < load.Length; i++)
            {
                Vector3 to = ground.Find(at + beside[i], 0.6f);
                loot.Make(load[i], to, Quaternion.Euler(0f, 150f + i * 41f, 0f), null);
                CombatFx.Sparkle(to + Vector3.up * 0.6f);
            }
        }

        // The rockets that fly flat, one after the other: first the lane, then the rocket.
        void Fly()
        {
            if (flat >= flats.Length)
                return;
            FireworkShow.Flat now = flats[flat];
            if (t < now.At - FireworkShow.LaneWarn)
                return;
            if (!lane.Visible)
            {
                // what stands in the yard stops it
                laneLength = Mathf.Max(1f, Enemies.AbilityFx.FreeWay(now.From + Vector3.up * 0.9f, now.Way, now.Length, 0.25f));
                CheckpointSounds.Play(CheckpointSounds.RocketRise, now.From);
            }
            lane.ShowLane(now.From, now.Way, FireworkShow.LaneWidth, laneLength, 1f - (now.At - t) / FireworkShow.LaneWarn);
            if (t < now.At)
                return;
            if (!rocket.gameObject.activeSelf)
            {
                rocket.gameObject.SetActive(true);
                struck.Clear();
                CheckpointSounds.Play(CheckpointSounds.RocketFlat, now.From, 1f, 1.3f);
            }
            float far = Mathf.Min(laneLength, (t - now.At) * FireworkShow.FlatSpeed);
            Vector3 at = now.From + now.Way * far + Vector3.up * 0.9f;
            rocket.SetPositionAndRotation(at, Quaternion.LookRotation(now.Way) * Quaternion.Euler(0f, 0f, t * 700f));
            Emit(at, colors[flat % colors.Length], Vector3.up * 0.6f, 0.4f);
            Hit(at);
            if (far < laneLength)
                return;
            rocket.gameObject.SetActive(false);
            lane.Hide();
            Burst(at, SparksPerBurst, 5f);
            CheckpointSounds.Play(CheckpointSounds.RocketBurst, at);
            CheckpointHits.Circle(hand, at - Vector3.up * 0.9f, RocketRadius, RocketEnemy, 0f, Shove * 0.6f);
            flat++;
        }

        // Whoever it flies into, once.
        void Hit(Vector3 at)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || struck.Contains(body) || !World.Storeys.Same(QuarryModels.Feet(body), 0f))
                    continue;
                Vector3 d = body.transform.position - at;
                if (d.x * d.x + d.z * d.z > FireworkShow.LaneWidth * FireworkShow.LaneWidth * 0.25f)
                    continue;
                if (hand.Strike(body, body.Team == Team.Player ? RocketPlayer : QuarryModels.IsBoss(body) ? 30f : RocketEnemy))
                    struck.Add(body);
            }
        }

        void Burst(Vector3 at, int count, float speed)
        {
            Color color = colors[random.Next(colors.Length)];
            count = Mathf.CeilToInt(count * Profile.GraphicsApplier.Knobs.ParticleDensity);
            for (int i = 0; i < count; i++)
                Emit(at, i % 5 == 0 ? colors[5] : color, Random.onUnitSphere * speed, 1.2f);
            if (glow == null)
                return;
            glow.color = color;
            glow.intensity = 6f;
        }

        void Emit(Vector3 at, Color color, Vector3 velocity, float life)
        {
            var one = new ParticleSystem.EmitParams { position = at, startColor = color, startSize = Random.Range(0.3f, 0.6f), startLifetime = life * Random.Range(0.7f, 1f), velocity = velocity };
            sparks.Emit(one, 1);
        }

        void End()
        {
            Running = false;
            Stop();
            if (glow != null)
                glow.intensity = 0f;
        }

        public void Stop()
        {
            blast.Hide();
            lane.Hide();
            if (rocket != null)
                rocket.gameObject.SetActive(false);
        }

        public void Destroy()
        {
            blast.Destroy();
            lane.Destroy();
        }
    }
}
