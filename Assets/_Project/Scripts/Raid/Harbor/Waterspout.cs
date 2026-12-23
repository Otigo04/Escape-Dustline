using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The way of the waterspout and what it lets fall, without a scene.
    public static class SpoutWay
    {
        public const float WarnSeconds = 7f, Speed = 5f, EndSeconds = 3f;
        // who is caught, and how far ahead the lane shows
        public const float Radius = 3.2f, Ahead = 9f;
        public const int Lanes = 2;
        public const float RingSeconds = 1.6f;

        public static readonly StreetCourse Course = new StreetCourse(HarborLayout.SpoutCourse, 5f, 2f, 2f);

        public static float Seconds => WarnSeconds + Course.Length / Speed + EndSeconds;

        // t seconds after the event began, on the water or on the quay
        public static Vector3 At(float t) => Grounded(Course.Point(Mathf.Clamp((t - WarnSeconds) * Speed, 0f, Course.Length)));

        public static Vector3 Grounded(Vector3 p) => new Vector3(p.x, HarborLayout.InWater(new Vector2(p.x, p.z)) ? HarborPlan.WaterY : 0f, p.z);

        public enum Load { Fish, Things, Crate, Case }

        public readonly struct Drop
        {
            // seconds after the event began, when it is on the ground
            public readonly float Lands;
            public readonly Load What;
            // where, beside the spout
            public readonly Vector3 Off;

            public Drop(float lands, Load what, Vector3 off)
            {
                Lands = lands;
                What = what;
                Off = off;
            }
        }

        public const int Drops = 30;

        // In the order in which they land. Every fifth is worth something, two crates on the way and a case at the end.
        public static Drop[] Roll(int seed)
        {
            var random = new System.Random(seed ^ 0x2F19);
            var drops = new Drop[Drops];
            float first = WarnSeconds + 4f, last = Seconds - EndSeconds;
            for (int i = 0; i < Drops; i++)
            {
                Load what = i == Drops - 1 ? Load.Case : i == Drops / 3 || i == Drops * 2 / 3 ? Load.Crate : i % 5 == 2 ? Load.Things : Load.Fish;
                float a = (float)random.NextDouble() * Mathf.PI * 2f, far = Radius + 1f + (float)random.NextDouble() * 4f;
                drops[i] = new Drop(Mathf.Lerp(first, last, i / (Drops - 1f)), what, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * far);
            }
            return drops;
        }
    }

    // Hats off: a waterspout wanders over the basin and along the quays, a lane on the ground shows where it goes next. It
    // whirls up fish, crates and enemies and lets all of it fall again. The player is only pushed around. Houses keep it out.
    public sealed class Waterspout
    {
        const float High = 15f, Wide = 6.4f, LiftSeconds = 2.2f, FallSeconds = 1f, LiftHeight = 4.4f, Swirl = 1.7f;
        const float DropEnemy = 95f, BossHit = 12f, PlayerHit = 7f, PlayerEvery = 0.6f, PlayerShove = 8f, CrateEnemy = 60f, CratePlayer = 15f;
        const float DropHeight = 13f, FlopSeconds = 4f, SoundEvery = 3f;
        const int FishLooks = 8;

        // what was on somebody's head, or in his pocket. Ids of the item catalog.
        static readonly string[] Blown = { "cigarettes", "old_watch", "silver_coins", "vinyl_record", "gold_ring", "silver_locket" };

        sealed class Caught
        {
            public Health Body;
            public float Since;
            public Vector3 From, To;
            public float Turn;
        }

        sealed class Falling
        {
            public SpoutWay.Drop Drop;
            public Vector3 From, To;
            public Transform Look;
            public bool Down;
        }

        readonly Transform parent, funnel, foam;
        readonly HazardZone hand;
        readonly Mark[] lanes = new Mark[SpoutWay.Lanes];
        readonly Mark soft, hard;
        readonly List<Caught> caught = new List<Caught>();
        readonly List<Falling> falling = new List<Falling>();
        readonly Transform[] fish = new Transform[FishLooks], junk = new Transform[4];
        SpoutWay.Drop[] drops;
        int next, things;
        float t, nextSound, nextPlayer, nextSpray;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, SpoutWay.Seconds - t) : 0f;
        public Vector3 Place { get; private set; } = HarborEventPlan.Spot(HarborEvent.Waterspout);
        // well off its way
        public Vector3 Beside => Running ? Place + new Vector3(-4f, 0f, 12f) : new Vector3(-20f, 0f, 24f);

        public Waterspout(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Waterspout Hits");
            for (int i = 0; i < lanes.Length; i++)
                lanes[i] = Mark.Lane(HarborModels.Red);
            soft = Mark.Disc(HarborModels.Amber);
            hard = Mark.Disc(HarborModels.Red);
            funnel = HarborMeshes.Show("Waterspout", parent, HarborMeshes.Funnel, new Color(0.62f, 0.82f, 0.84f, 0.55f));
            foam = HarborMeshes.Show("Waterspout Core", funnel, HarborMeshes.Funnel, new Color(0.93f, 0.98f, 0.98f, 0.5f));
            foam.localPosition = Vector3.zero;
            foam.localScale = new Vector3(0.55f, 0.97f, 0.55f);
            funnel.gameObject.SetActive(false);
        }

        public static IEnumerable<string> Things() => Blown;

        public bool Begin(int seed)
        {
            if (drops != null)
                return false;
            drops = SpoutWay.Roll(seed);
            Running = true;
            t = 0f;
            for (int i = 0; i < fish.Length; i++)
                fish[i] = Fish();
            for (int i = 0; i < junk.Length; i++)
            {
                junk[i] = i == 0 ? HarborModels.Make(HarborContent.Swordfish, parent, Vector3.zero, 0f) : i == 1 ? HarborModels.Make(HarborContent.Buoy, parent, Vector3.zero, 0f) : null;
                if (junk[i] == null)
                {
                    junk[i] = QuarryModels.Empty("Junk", parent, Vector3.zero);
                    HazardParts.Box(junk[i], "Box", Vector3.zero, Vector3.one * (0.6f + i * 0.12f), HarborModels.Wood);
                }
            }
            Follow(SpoutWay.At(0f), 0f);
            HarborSounds.PlayFlat(HarborSounds.SpoutRun, 0.6f, 0.8f);
            return true;
        }

        Transform Fish()
        {
            Transform made = QuarryModels.Empty("Fish", parent, Vector3.zero);
            HazardParts.Box(made, "Body", Vector3.zero, new Vector3(0.16f, 0.26f, 0.62f), HarborModels.Fish);
            HazardParts.Box(made, "Tail", new Vector3(0f, 0f, 0.4f), new Vector3(0.05f, 0.34f, 0.2f), HarborModels.Steel);
            made.gameObject.SetActive(false);
            return made;
        }

        void Follow(Vector3 at, float grown)
        {
            Place = new Vector3(at.x, 0f, at.z);
            if (!funnel.gameObject.activeSelf)
                funnel.gameObject.SetActive(true);
            funnel.SetPositionAndRotation(at, Quaternion.Euler(Mathf.Sin(t * 0.9f) * 4f, -t * 430f, Mathf.Cos(t * 0.7f) * 4f));
            funnel.localScale = new Vector3(Wide * Mathf.Lerp(0.2f, 1f, grown), High * Mathf.Max(0.05f, grown), Wide * Mathf.Lerp(0.2f, 1f, grown));
            for (int i = 0; i < junk.Length; i++)
            {
                float a = -t * (4.2f + i * 0.4f) + i * 1.7f, h = 2.5f + i * 2.2f + Mathf.Sin(t * 1.3f + i) * 0.8f, r = 1.6f + h * 0.17f;
                junk[i].SetPositionAndRotation(at + new Vector3(Mathf.Cos(a) * r, h * grown, Mathf.Sin(a) * r), Quaternion.Euler(t * 190f, t * 240f + i * 70f, 0f));
            }
        }

        public void Tick(float dt, Health player, HarborLanding ground, EventLoot loot)
        {
            Carry(dt);
            Fall(ground, loot);
            if (!Running)
                return;
            t += dt;
            float end = SpoutWay.Seconds - SpoutWay.EndSeconds;
            float grown = Mathf.SmoothStep(0f, 1f, Mathf.Min(Mathf.InverseLerp(1f, SpoutWay.WarnSeconds, t), Mathf.InverseLerp(SpoutWay.Seconds, end, t)));
            Vector3 at = SpoutWay.At(t);
            Follow(at, grown);
            Lanes(end);
            if (t >= nextSound)
            {
                nextSound = t + SoundEvery;
                HarborSounds.Play(HarborSounds.SpoutRun, at, 1f, 0.9f);
            }
            if (t >= nextSpray)
            {
                nextSpray = t + 0.12f;
                HarborSpray.Ring(at, SpoutWay.Radius * 0.7f, 2, 3f);
            }
            while (next < drops.Length && t >= drops[next].Lands - SpoutWay.RingSeconds)
                Let(drops[next++], ground);
            if (t > SpoutWay.WarnSeconds && t < end)
            {
                Catch(at, ground);
                Push(at, player);
            }
            if (t < SpoutWay.Seconds)
                return;
            Running = false;
            Stop();
            funnel.gameObject.SetActive(false);
            foreach (Transform one in junk)
                one.gameObject.SetActive(false);
        }

        void Lanes(float end)
        {
            float s = Mathf.Max(0f, (t - SpoutWay.WarnSeconds) * SpoutWay.Speed), fill = Mathf.Clamp01(t / SpoutWay.WarnSeconds);
            for (int i = 0; i < lanes.Length; i++)
            {
                float a = s + i * SpoutWay.Ahead, b = Mathf.Min(SpoutWay.Course.Length, a + SpoutWay.Ahead);
                if (t >= end || b - a < 0.5f)
                {
                    lanes[i].Hide();
                    continue;
                }
                Vector3 from = SpoutWay.Course.Point(a), to = SpoutWay.Course.Point(b), middle = SpoutWay.Grounded((from + to) * 0.5f);
                from.y = middle.y + i * 0.01f;
                lanes[i].ShowLane(from, to - from, SpoutWay.Radius * 2f, (to - from).magnitude, i == 0 ? fill : 0f);
            }
        }

        // ---------- who is caught ----------

        bool Reaches(Vector3 at, Health body)
        {
            Vector3 d = body.transform.position - at;
            return d.x * d.x + d.z * d.z < SpoutWay.Radius * SpoutWay.Radius && World.Storeys.Same(QuarryModels.Feet(body), 0f) && !Blast.Shielded(new Vector3(at.x, 0f, at.z), body);
        }

        void Catch(Vector3 at, HarborLanding ground)
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team == Team.Player || Flies(body) || !Reaches(at, body))
                    continue;
                if (QuarryModels.IsBoss(body))
                {
                    if (t >= nextPlayer)
                        hand.Strike(body, BossHit);
                    continue;
                }
                Vector3 from = body.transform.position - Vector3.up * (ForestBodies.Middle * body.transform.lossyScale.y);
                // where he comes down: beside its way, on ground one can walk on
                Vector3 way = SpoutWay.Course.Way(Mathf.Max(1f, (t - SpoutWay.WarnSeconds) * SpoutWay.Speed)), side = new Vector3(way.z, 0f, -way.x);
                Vector3 to = ground.Find(from + side * (Vector3.Dot(from - at, side) < 0f ? -5f : 5f), 0.6f);
                if ((to - from).sqrMagnitude > 14f * 14f)
                    to = from;
                caught.Add(new Caught { Body = body, From = from, To = to, Turn = Random.value * 6f });
            }
        }

        bool Flies(Health body)
        {
            foreach (Caught one in caught)
                if (one.Body == body)
                    return true;
            return false;
        }

        // Round and round and up, then down again. Also after the spout is gone: nobody stays in the air.
        void Carry(float dt)
        {
            for (int i = caught.Count - 1; i >= 0; i--)
            {
                Caught one = caught[i];
                if (one.Body == null || one.Body.IsDead)
                {
                    caught.RemoveAt(i);
                    continue;
                }
                one.Since += dt;
                float all = LiftSeconds + FallSeconds, u = Mathf.Clamp01(one.Since / all);
                float up = one.Since < LiftSeconds ? Mathf.SmoothStep(0f, 1f, one.Since / LiftSeconds) : 1f - Mathf.Pow((one.Since - LiftSeconds) / FallSeconds, 2f);
                KnockbackReceiver.Stun(one.Body.gameObject, 0.3f);
                Vector3 feet = Vector3.Lerp(one.From, one.To, Mathf.SmoothStep(0f, 1f, u));
                float a = one.Turn - one.Since * 6f, r = Swirl * Mathf.Sin(u * Mathf.PI);
                feet += new Vector3(Mathf.Cos(a) * r, Mathf.Max(0f, up) * LiftHeight, Mathf.Sin(a) * r);
                if (u < 1f)
                {
                    QuarryModels.PutDown(one.Body.transform, feet);
                    one.Body.transform.rotation = Quaternion.Euler(0f, one.Turn * 60f - one.Since * 420f, 0f);
                    continue;
                }
                caught.RemoveAt(i);
                QuarryModels.PutDown(one.Body.transform, one.To);
                QuarryPuffs.Burst(one.To, 0.8f, HarborModels.Spray, 4, 1.2f);
                HarborSounds.Play(HarborSounds.FishSlap, one.To, 1f, 0.7f);
                if (hand.Strike(one.Body, DropEnemy) && one.Body != null && !one.Body.IsDead)
                    KnockbackReceiver.Stun(one.Body.gameObject, 1.5f);
            }
        }

        void Push(Vector3 at, Health player)
        {
            if (t < nextPlayer)
                return;
            nextPlayer = t + PlayerEvery;
            if (player == null || player.IsDead || !Reaches(at, player) || !hand.Strike(player, PlayerHit))
                return;
            // out of it and around it, never onto the water by itself: the edge of the quay holds
            Vector3 away = BlastMath.ThrowDirection(at, player.transform.position, Vector3.forward);
            KnockbackReceiver.Throw(player.gameObject, (away + new Vector3(away.z, 0f, -away.x) * 0.5f).normalized * PlayerShove);
            CombatFx.Shake(0.2f);
        }

        // ---------- what falls ----------

        void Let(SpoutWay.Drop drop, HarborLanding ground)
        {
            Vector3 at = SpoutWay.At(drop.Lands), to = at + drop.Off;
            // fish may fall into the water, the rest is meant to be found
            to = drop.What == SpoutWay.Load.Fish ? SpoutWay.Grounded(to) : ground.Find(new Vector3(to.x, 0f, to.z), 1f);
            var one = new Falling { Drop = drop, To = to, From = funnel.position + Vector3.up * DropHeight };
            if (drop.What == SpoutWay.Load.Fish)
                one.Look = fish[falling.Count % fish.Length];
            else
            {
                one.Look = HarborModels.Make(HarborContent.Crates, parent, one.From, 0f);
                if (one.Look == null)
                {
                    one.Look = QuarryModels.Empty("Falling Crate", parent, one.From);
                    HazardParts.Box(one.Look, "Box", Vector3.up * 0.4f, new Vector3(0.9f, 0.8f, 0.8f), HarborModels.Wood);
                }
                if (drop.What == SpoutWay.Load.Things)
                    one.Look.localScale = Vector3.one * 0.5f;
            }
            // a look that still flops somewhere else is taken from there
            falling.RemoveAll(f => f.Look == one.Look);
            one.Look.gameObject.SetActive(true);
            falling.Add(one);
        }

        void Fall(HarborLanding ground, EventLoot loot)
        {
            bool softShows = false, hardShows = false;
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                Falling one = falling[i];
                float left = one.Drop.Lands - t, u = 1f - left / SpoutWay.RingSeconds;
                // the clock stands still once it is over, then all of them are down
                if (!Running)
                    left = Mathf.Min(left, -FlopSeconds);
                bool isFish = one.Drop.What == SpoutWay.Load.Fish, box = one.Drop.What == SpoutWay.Load.Crate || one.Drop.What == SpoutWay.Load.Case;
                if (left > 0f)
                {
                    one.Look.SetPositionAndRotation(Vector3.Lerp(one.From, one.To, u) + Vector3.up * (4f * 3f * u * (1f - u)), Quaternion.Euler(u * 420f, u * 300f, 0f));
                    if (box && !hardShows)
                    {
                        hardShows = true;
                        hard.ShowDisc(one.To, 1.8f, u);
                    }
                    else if (!isFish && !box && !softShows)
                    {
                        softShows = true;
                        soft.ShowDisc(one.To, 0.9f, u);
                    }
                    continue;
                }
                if (!one.Down)
                {
                    one.Down = true;
                    Land(one, loot);
                }
                if (isFish && -left < FlopSeconds)
                {
                    float hop = Mathf.Abs(Mathf.Sin(-left * 9f)) * 0.25f * (1f + left / FlopSeconds);
                    one.Look.SetPositionAndRotation(one.To + Vector3.up * (0.12f + hop), Quaternion.Euler(0f, one.Drop.Lands * 77f + Mathf.Sin(-left * 9f) * 25f, 90f));
                    continue;
                }
                one.Look.gameObject.SetActive(false);
                falling.RemoveAt(i);
            }
            if (!softShows)
                soft.Hide();
            if (!hardShows)
                hard.Hide();
        }

        void Land(Falling one, EventLoot loot)
        {
            switch (one.Drop.What)
            {
                case SpoutWay.Load.Fish:
                    HarborSounds.Play(HarborSounds.FishSlap, one.To, 0.5f, Random.Range(0.9f, 1.3f));
                    return;
                case SpoutWay.Load.Things:
                    LuggageLook.Spill(one.To, Blown[things++ % Blown.Length]);
                    HarborSounds.Play(HarborSounds.FishSlap, one.To, 0.8f);
                    return;
            }
            HarborHits.Circle(hand, one.To, 1.8f, CrateEnemy, CratePlayer, 6f, 1f);
            QuarryPuffs.Burst(one.To, 1.2f, QuarryPuffs.Dust, 6, 1.3f);
            CombatFx.Shake(0.2f * QuarryModels.Near(one.To, 15f));
            loot.Make(one.Drop.What == SpoutWay.Load.Case ? EventLoot.Weapons : EventLoot.Crate, one.To, Quaternion.Euler(0f, one.Drop.Lands * 53f, 0f), null);
            CombatFx.Sparkle(one.To + Vector3.up * 0.6f);
            HarborSounds.Play(HarborSounds.Gangway, one.To);
        }

        public void Stop()
        {
            soft.Hide();
            hard.Hide();
            foreach (Mark lane in lanes)
                lane.Hide();
        }

        public void Destroy()
        {
            soft.Destroy();
            hard.Destroy();
            foreach (Mark lane in lanes)
                lane.Destroy();
        }
    }
}
