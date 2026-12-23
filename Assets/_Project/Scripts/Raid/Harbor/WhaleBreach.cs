using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The three leaps of the whale as a timetable, without a scene: where she comes out, where she falls back, and which
    // quays her waves run over.
    public static class WhaleJumps
    {
        public const int Count = 3;
        public const float WarnSeconds = 6f, Every = 14f, RingSeconds = 3f, AirSeconds = 2.4f, EndSeconds = 7f;
        // the way through the air, and how high her belly comes
        public const float Leap = 11f, Height = 7.5f, Dive = 7f;
        public const float SplashRadius = 7.5f;
        // over the quay: how far, how wide to each side, how long the lane shows before and how fast it is
        public const float WaveReach = 4f, WaveHalf = 21f, WaveWarn = 2f, WaveSpeed = 14f, WaveRange = 42f, FloodSeconds = 0.55f;
        const float Shortest = 6f;

        public static float Seconds => WarnSeconds + Count * Every + EndSeconds - RingSeconds;

        // when she leaves the water, and when she is back in it
        public static float LeavesAt(int i) => WarnSeconds + RingSeconds + i * Every;
        public static float SlapsAt(int i) => LeavesAt(i) + AirSeconds;

        public readonly struct Jump
        {
            public readonly Vector3 Spot, Way;

            public Jump(Vector3 spot, Vector3 way)
            {
                Spot = spot;
                Way = way;
            }

            public Vector3 From => Spot - Way * (Leap * 0.5f);
            public Vector3 To => Spot + Way * (Leap * 0.5f);

            // u: 0 out of the water, 1 back in it. Below it before and after.
            public Vector3 At(float u) => Spot + Way * ((u - 0.5f) * Leap) + Vector3.up * (4f * (Height + Dive) * u * (1f - u) - Dive);

            public Vector3 Heading(float u) => (Way * Leap + Vector3.up * (4f * (Height + Dive) * (1f - 2f * u))).normalized;
        }

        // Every spot once, in an order of its own each raid. She leaps along the free water.
        public static Jump[] Roll(int seed)
        {
            var random = new System.Random(seed ^ 0x77A1);
            var spots = (Vector3[])HarborLayout.WhaleSpots.Clone();
            for (int i = spots.Length - 1; i > 0; i--)
            {
                int k = random.Next(i + 1);
                (spots[i], spots[k]) = (spots[k], spots[i]);
            }
            var jumps = new Jump[Count];
            for (int i = 0; i < Count; i++)
            {
                Vector3 spot = spots[i % spots.Length];
                jumps[i] = new Jump(spot, WayAt(spot, random.Next(8)));
            }
            return jumps;
        }

        static Vector3 WayAt(Vector3 spot, int first)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (first + i) * Mathf.PI * 0.25f;
                var way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 from = spot - way * (Leap * 0.5f), to = spot + way * (Leap * 0.5f);
                if (HarborPlan.IsBoatWater(from.x, from.z, 3f) && HarborPlan.IsBoatWater(to.x, to.z, 3f))
                    return way;
            }
            return Vector3.right;
        }

        // An edge of the quay that can be flooded, and the way inland.
        public readonly struct Shore
        {
            public readonly Vector3 From, To, In;

            public Shore(Vector3 from, Vector3 to, Vector3 inland)
            {
                From = from;
                To = to;
                In = inland;
            }
        }

        static Vector3 P(float x, float z) => new Vector3(x, 0f, z);

        // north quay with the mole, east quay, the free piece of the south quay, the beach
        public static readonly Shore[] Shores =
        {
            new Shore(P(-111f, HarborPlan.Basin.yMax), P(HarborPlan.Basin.xMax, HarborPlan.Basin.yMax), Vector3.forward),
            new Shore(P(HarborPlan.Basin.xMax, -17f), P(HarborPlan.Basin.xMax, HarborPlan.Basin.yMax), Vector3.right),
            new Shore(P(HarborPlan.Mouth.xMax, HarborPlan.Basin.yMin), P(HarborPlan.Freighter.xMin, HarborPlan.Basin.yMin), Vector3.back),
            new Shore(P(-111f, HarborPlan.Mouth.yMin), P(HarborPlan.Mouth.xMax, HarborPlan.Mouth.yMin), Vector3.back)
        };

        // A wave over one shore. Hits: seconds after the slap.
        public readonly struct Wave
        {
            public readonly Vector3 Middle, In, Along;
            public readonly float Half, Hits;

            public Wave(Vector3 middle, Vector3 inland, float half, float hits)
            {
                Middle = middle;
                In = inland;
                Along = new Vector3(inland.z, 0f, -inland.x);
                Half = half;
                Hits = hits;
            }

            // how far inland a point lies, and whether it is beside the wave
            public float Depth(Vector3 at) => Vector3.Dot(at - Middle, In);
            public bool Beside(Vector3 at) => Mathf.Abs(Vector3.Dot(at - Middle, Along)) > Half;
        }

        public static List<Wave> WavesOf(Vector3 slap)
        {
            var waves = new List<Wave>();
            slap.y = 0f;
            foreach (Shore shore in Shores)
            {
                Vector3 along = (shore.To - shore.From).normalized;
                float length = (shore.To - shore.From).magnitude, near = Mathf.Clamp(Vector3.Dot(slap - shore.From, along), 0f, length);
                float far = (shore.From + along * near - slap).magnitude;
                if (far > WaveRange)
                    continue;
                float a = Mathf.Max(0f, near - WaveHalf), b = Mathf.Min(length, near + WaveHalf);
                if (b - a >= Shortest)
                    waves.Add(new Wave(shore.From + along * ((a + b) * 0.5f), shore.In, (b - a) * 0.5f, Mathf.Max(WaveWarn, far / WaveSpeed)));
            }
            return waves;
        }
    }

    // Something big is under the boats: a dark shape circles in the basin, bubbles, a ring on the water, and a humpback whale
    // leaps out of it as a whole and falls back. Her waves run over the quays, a lane shows where two seconds before. They
    // take everybody there off his feet and leave crates behind. Three times, then she sings and is gone.
    public sealed class WhaleBreach
    {
        const float SplashEnemy = 120f, SplashPlayer = 25f, WaveEnemy = 70f, WavePlayer = 12f, Shove = 11f, StunSeconds = 2.2f;
        const float ShadowLong = 8f, ShadowWide = 3f, CrestHigh = 2.6f;
        const int MostWaves = 4;

        // what she turned up from the bottom of the harbor. Ids of the item catalog.
        static readonly string[] Sunken = { "silver_coins", "gold_ring", "old_watch", "silver_cutlery", "pearl_necklace", "war_medal" };

        readonly Transform parent, shadow;
        readonly HazardZone hand;
        readonly Mark ring;
        readonly Mark[] lanes = new Mark[MostWaves];
        readonly Transform[] crests = new Transform[MostWaves], foams = new Transform[MostWaves];
        readonly HashSet<Health>[] wet = new HashSet<Health>[MostWaves];
        List<WhaleJumps.Wave> waves = new List<WhaleJumps.Wave>();
        Transform whale, tail, jaw;
        Quaternion tailRest;
        WhaleJumps.Jump[] jumps;
        int jump;
        bool slapped, landed, sprayed;
        float t, nextBubble, nextSong;

        public bool Running { get; private set; }
        public Vector3 Place => jumps == null ? HarborEventPlan.Spot(HarborEvent.SheIsBack) : Flat(jumps[Mathf.Min(jump, jumps.Length - 1)].Spot);
        public float NextIn => Running && jump < WhaleJumps.Count ? Mathf.Max(0f, WhaleJumps.LeavesAt(jump) - t) : 0f;
        // behind the edge of the north quay
        public static Vector3 Beside => new Vector3(4f, 0f, 22f);

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        public WhaleBreach(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Whale Hits");
            ring = Mark.Disc(HarborModels.Red);
            shadow = HarborMeshes.Show("Whale Shadow", parent, Enemies.AbilityFx.Disc, new Color(0.02f, 0.07f, 0.1f, 0.6f));
            shadow.gameObject.SetActive(false);
            for (int i = 0; i < lanes.Length; i++)
            {
                lanes[i] = Mark.Lane(HarborModels.Red);
                crests[i] = HarborMeshes.Show("Wave", parent, HarborMeshes.Crest, new Color(0.24f, 0.62f, 0.62f, 0.88f));
                foams[i] = HarborMeshes.Show("Foam", parent, HarborMeshes.Crest, new Color(0.94f, 0.98f, 0.97f, 0.9f));
                crests[i].gameObject.SetActive(false);
                foams[i].gameObject.SetActive(false);
                wet[i] = new HashSet<Health>();
            }
        }

        public static IEnumerable<string> Things() => Sunken;

        public bool Begin(int seed)
        {
            if (jumps != null)
                return false;
            jumps = WhaleJumps.Roll(seed);
            Running = true;
            t = 0f;
            whale = HarborModels.Make(HarborContent.Whale, parent, jumps[0].Spot, 0f) ?? Plain(jumps[0].Spot);
            tail = HarborModels.Part(whale, "Anim_Tail");
            jaw = HarborModels.Part(whale, "Anim_Jaw");
            if (tail != null)
                tailRest = tail.localRotation;
            whale.gameObject.SetActive(false);
            shadow.gameObject.SetActive(true);
            HarborSounds.PlayFlat(HarborSounds.WhaleSong, 0.8f, 0.6f);
            return true;
        }

        // head -z like the model
        Transform Plain(Vector3 at)
        {
            Transform made = QuarryModels.Empty("Whale", parent, at);
            HazardParts.Box(made, "Body", new Vector3(0f, 2f, -1f), new Vector3(4.2f, 3.8f, 9f), HarborModels.Whale);
            HazardParts.Box(made, "Head", new Vector3(0f, 1.9f, -6.6f), new Vector3(3.4f, 2.8f, 3f), HarborModels.Whale);
            HazardParts.Box(made, "Belly", new Vector3(0f, 0.3f, -2.6f), new Vector3(3.2f, 0.8f, 9.4f), HarborModels.White);
            Transform end = QuarryModels.Empty("Anim_Tail", made, at + new Vector3(0f, 2f, 3.4f));
            HazardParts.Box(end, "Stalk", new Vector3(0f, 0f, 1.8f), new Vector3(1.6f, 1.6f, 4f), HarborModels.Whale);
            HazardParts.Box(end, "Fluke", new Vector3(0f, 0f, 4f), new Vector3(5.4f, 0.4f, 1.6f), HarborModels.Whale);
            foreach (float side in new[] { -1f, 1f })
                HazardParts.Box(made, "Fin", new Vector3(side * 3.2f, 1.2f, -3.4f), new Vector3(3.4f, 0.3f, 1.4f), HarborModels.White);
            return made;
        }

        public void Tick(float dt, HarborLanding ground, EventLoot loot)
        {
            if (!Running)
                return;
            t += dt;
            if (jump < WhaleJumps.Count)
            {
                Circle(jumps[jump]);
                Leap(jumps[jump]);
                if (slapped)
                    Run(ground, loot);
                if (t >= WhaleJumps.LeavesAt(jump + 1) - WhaleJumps.RingSeconds - 0.2f)
                    Next();
                return;
            }
            // she swims off to the sea and sings
            Swim(new Vector3(-108f, 0f, -20f), 6f, dt);
            if (t < WhaleJumps.Seconds)
                return;
            Running = false;
            shadow.gameObject.SetActive(false);
        }

        void Next()
        {
            jump++;
            slapped = landed = sprayed = false;
            HideWaves();
            if (jump >= WhaleJumps.Count)
            {
                shadow.position = jumps[WhaleJumps.Count - 1].To;
                shadow.gameObject.SetActive(true);
                HarborSounds.PlayFlat(HarborSounds.WhaleSong, 0.7f, 0.7f);
            }
        }

        void Swim(Vector3 to, float speed, float dt)
        {
            Vector3 at = shadow.position, way = to - at;
            way.y = 0f;
            shadow.position = new Vector3(at.x, HarborPlan.WaterY + 0.05f, at.z) + Vector3.ClampMagnitude(way, speed * dt);
            if (way.sqrMagnitude > 0.5f)
                shadow.rotation = Quaternion.LookRotation(way);
        }

        // Her shadow goes round the spot closer and closer until it lies under the ring.
        void Circle(WhaleJumps.Jump next)
        {
            float left = WhaleJumps.LeavesAt(jump) - t;
            bool shows = left > 0f;
            if (shadow.gameObject.activeSelf != shows)
                shadow.gameObject.SetActive(shows);
            if (!shows)
            {
                ring.Hide();
                return;
            }
            float near = Mathf.Clamp01(left / 5f), a = t * 1.1f;
            Vector3 at = next.From + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (6f * near);
            shadow.SetPositionAndRotation(new Vector3(at.x, HarborPlan.WaterY + 0.05f, at.z), near > 0.05f ? Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f) : Quaternion.LookRotation(next.Way));
            float deep = Mathf.Lerp(1f, 0.6f, near);
            shadow.localScale = new Vector3(ShadowWide * deep, 1f, ShadowLong * deep);
            if (t >= nextBubble)
            {
                nextBubble = t + Mathf.Lerp(0.12f, 0.5f, near);
                HarborSpray.Ring(new Vector3(at.x, HarborPlan.WaterY, at.z), 2.4f, 2, 1.4f);
            }
            if (t >= nextSong && left > WhaleJumps.RingSeconds)
            {
                nextSong = t + 9f;
                HarborSounds.Play(HarborSounds.WhaleSong, Flat(at), 0.8f, 0.7f);
            }
            if (left <= WhaleJumps.RingSeconds)
                ring.ShowDisc(new Vector3(next.To.x, HarborPlan.WaterY, next.To.z), WhaleJumps.SplashRadius, 1f - left / WhaleJumps.RingSeconds);
        }

        void Leap(WhaleJumps.Jump now)
        {
            float u = (t - WhaleJumps.LeavesAt(jump)) / WhaleJumps.AirSeconds;
            bool shows = u > 0f && u < 1.25f;
            if (whale.gameObject.activeSelf != shows)
                whale.gameObject.SetActive(shows);
            if (!shows)
                return;
            if (!sprayed)
            {
                sprayed = true;
                HarborSpray.Ring(now.From, 3.5f, 30, 6f);
                HarborSounds.Play(HarborSounds.WhaleBreach, Flat(now.From));
                CombatFx.Shake(0.35f * QuarryModels.Near(now.From, 45f));
            }
            Vector3 heading = now.Heading(Mathf.Min(u, 1.1f));
            // she turns over onto her back while she falls
            whale.SetPositionAndRotation(now.At(u), Quaternion.LookRotation(-heading) * Quaternion.Euler(0f, 0f, 130f * Mathf.SmoothStep(0f, 1f, u)));
            if (tail != null)
                tail.localRotation = tailRest * Quaternion.Euler(Mathf.Sin(u * 9f) * 22f, 0f, 0f);
            if (jaw != null)
                jaw.localRotation = Quaternion.Euler(14f * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI), 0f, 0f);
            // water runs off her
            if (u < 0.8f && Random.value < 0.6f)
                HarborSpray.One(now.At(u) + Random.insideUnitSphere * 2.5f, Vector3.down * 2f, HarborModels.Spray, 0.9f, 0.7f);
            if (u >= 1f && !slapped)
                Slap(now);
        }

        void Slap(WhaleJumps.Jump now)
        {
            slapped = true;
            ring.Hide();
            Vector3 at = Flat(now.To);
            HarborSpray.Ring(now.To, 6f, 45, 8f);
            QuarryPuffs.Cloud(now.To + Vector3.up, 4f, HarborModels.Spray, 6, 2.5f);
            HarborSounds.Play(HarborSounds.WhaleSlap, at);
            HarborSounds.PlayFlat(HarborSounds.WaveRun, 0.4f + 0.4f * QuarryModels.Near(at, 60f));
            CombatFx.Shake(0.7f * QuarryModels.Near(at, 60f));
            // whoever is out there in a boat
            HarborHits.Circle(hand, at, WhaleJumps.SplashRadius, SplashEnemy, SplashPlayer, Shove, StunSeconds);
            waves = WhaleJumps.WavesOf(now.To);
            foreach (HashSet<Health> once in wet)
                once.Clear();
        }

        // The crests on their way: from the whale to the quay, over it, and back.
        void Run(HarborLanding ground, EventLoot loot)
        {
            float since = t - WhaleJumps.SlapsAt(jump), last = 0f;
            Vector3 from = Flat(jumps[jump].To);
            for (int i = 0; i < waves.Count && i < lanes.Length; i++)
            {
                WhaleJumps.Wave wave = waves[i];
                last = Mathf.Max(last, wave.Hits);
                float over = since - wave.Hits, flood = over / WhaleJumps.FloodSeconds;
                if (over < 0f && -over <= WhaleJumps.WaveWarn)
                    lanes[i].ShowLane(wave.Middle, wave.In, wave.Half * 2f, WhaleJumps.WaveReach, 1f + over / WhaleJumps.WaveWarn);
                else if (over >= WhaleJumps.FloodSeconds)
                    lanes[i].Hide();
                bool shows = flood < 2.2f;
                crests[i].gameObject.SetActive(shows);
                foams[i].gameObject.SetActive(shows);
                if (!shows)
                    continue;
                float grown = Mathf.Clamp01(since / wave.Hits), u = Mathf.Clamp01(flood), sinks = 1f - Mathf.Clamp01(flood - 1f) / 1.2f;
                Vector3 start = new Vector3(from.x, HarborPlan.WaterY, from.z), edge = wave.Middle + Vector3.up * HarborPlan.WaterY;
                Vector3 at = flood < 0f ? Vector3.Lerp(start, edge, grown) : wave.Middle + wave.In * (WhaleJumps.WaveReach * u) + Vector3.up * (HarborPlan.WaterY * (1f - u));
                float high = CrestHigh * (flood < 0f ? Mathf.Lerp(0.5f, 1f, grown) : sinks), wide = wave.Half * 2f * Mathf.Lerp(0.25f, 1f, grown);
                Quaternion ahead = Quaternion.LookRotation(wave.In);
                crests[i].SetPositionAndRotation(at, ahead);
                crests[i].localScale = new Vector3(wide, Mathf.Max(0.05f, high), 2.6f);
                foams[i].SetPositionAndRotation(at + Vector3.up * (high * 0.62f) + wave.In * 0.25f, ahead);
                foams[i].localScale = new Vector3(wide * 0.94f, Mathf.Max(0.03f, high * 0.45f), 1.1f);
                if (flood >= 0f && flood <= 1f)
                    Flood(wave, WhaleJumps.WaveReach * u, wet[i]);
            }
            if (landed || waves.Count == 0 || since < last + WhaleJumps.FloodSeconds * 2f)
                return;
            landed = true;
            Leave(ground, loot);
        }

        void Flood(WhaleJumps.Wave wave, float reach, HashSet<Health> once)
        {
            HarborHits.Strike(hand, 0f, p => !wave.Beside(p) && wave.Depth(p) > -0.6f && wave.Depth(p) < reach + 0.3f,
                p => p - wave.In * (wave.Depth(p) + 0.8f), WaveEnemy, WavePlayer, Shove, StunSeconds, once);
            if (Random.value < 0.5f)
                HarborSpray.One(wave.Middle + wave.Along * Random.Range(-wave.Half, wave.Half) + wave.In * reach + Vector3.up, wave.In * 3f + Vector3.up * 2f, HarborModels.Spray, 1.4f, 0.8f);
        }

        // What the water leaves on the quay: a crate every time, the last one is the best.
        void Leave(HarborLanding ground, EventLoot loot)
        {
            WhaleJumps.Wave best = waves[0];
            foreach (WhaleJumps.Wave wave in waves)
                if (wave.Hits < best.Hits)
                    best = wave;
            Vector3 at = ground.Find(best.Middle + best.In * 3f, 0.8f);
            loot.Make(jump == WhaleJumps.Count - 1 ? EventLoot.Weapons : EventLoot.Crate, at, Quaternion.Euler(0f, 200f + jump * 34f, 0f), null);
            LuggageLook.Spill(ground.Find(at + best.Along * 2.6f, 0.6f), Sunken[jump * 2 % Sunken.Length], Sunken[(jump * 2 + 1) % Sunken.Length]);
            HarborSounds.Play(HarborSounds.FishSlap, at);
        }

        void HideWaves()
        {
            for (int i = 0; i < lanes.Length; i++)
            {
                lanes[i].Hide();
                crests[i].gameObject.SetActive(false);
                foams[i].gameObject.SetActive(false);
            }
        }

        public void Stop()
        {
            ring.Hide();
            foreach (Mark lane in lanes)
                lane.Hide();
        }

        public void Destroy()
        {
            ring.Destroy();
            foreach (Mark lane in lanes)
                lane.Destroy();
        }
    }
}
