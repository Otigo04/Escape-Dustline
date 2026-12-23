using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    public enum BloomFruit { Mango, Coconut, GoldBanana }

    // The bloom as a timetable, without a scene: when the blossoms open, which one spits what and where it lands.
    public static class BloomTimes
    {
        public const float GrowSeconds = 20f, FruitSeconds = 60f, WiltSeconds = 6f;
        public const int Fruits = 34;

        // how the shut blossom of each model is squeezed (HarborContent.Blooms): A and C stand up narrow, B is a small ball
        public static Vector3 Bud(int look) => look == 1 ? Vector3.one * 0.3f : new Vector3(0.22f, 1.15f, 0.22f);

        public const float Flight = 1.8f, Near = 3.5f, Far = 8f, CoconutRadius = 3f;

        public static float Seconds => GrowSeconds + FruitSeconds + WiltSeconds;

        // the blossoms come up one after the other, all of them within the growing time
        public static float OpensAt(int i) => GrowSeconds * (0.15f + 0.75f * i / Mathf.Max(1f, HarborLayout.BloomSpots.Length - 1f));

        public readonly struct Throw
        {
            // seconds after the event began
            public readonly float Leaves;
            public readonly int Blossom;
            public readonly BloomFruit Fruit;
            public readonly Vector3 From, To;

            public Throw(float leaves, int blossom, BloomFruit fruit, Vector3 from, Vector3 to)
            {
                Leaves = leaves;
                Blossom = blossom;
                Fruit = fruit;
                From = from;
                To = to;
            }

            public float Lands => Leaves + Flight;

            public Vector3 At(float t)
            {
                float u = Mathf.Clamp01((t - Leaves) / Flight);
                return Vector3.Lerp(From, To, u) + Vector3.up * (4f * 4.5f * u * (1f - u));
            }
        }

        // Of six fruits one is gold, two heal and three go off. They land on open ground.
        static readonly BloomFruit[] order = { BloomFruit.Coconut, BloomFruit.Mango, BloomFruit.Coconut, BloomFruit.GoldBanana, BloomFruit.Mango, BloomFruit.Coconut };

        public static Throw[] Roll(int seed)
        {
            var random = new System.Random(seed ^ 0x6B0B);
            Vector3[] spots = HarborLayout.BloomSpots;
            var throws = new Throw[Fruits];
            int blossom = random.Next(spots.Length);
            for (int i = 0; i < Fruits; i++)
            {
                // never the same one twice in a row
                blossom = (blossom + 1 + random.Next(spots.Length - 1)) % spots.Length;
                Vector3 spot = spots[blossom], to = spot;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float a = (float)random.NextDouble() * Mathf.PI * 2f, far = Mathf.Lerp(Near, Far, (float)random.NextDouble());
                    Vector3 wanted = spot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * far;
                    if (!HarborGround.Open(wanted.x, wanted.z, 0.8f))
                        continue;
                    to = wanted;
                    break;
                }
                if (to == spot)
                    HarborGround.Nearest(spot + Vector3.back * Near, 0.8f, out to);
                throws[i] = new Throw(GrowSeconds + i * (FruitSeconds - Flight - 1f) / Fruits, blossom, order[i % order.Length], spot + Vector3.up * 2.6f, to);
            }
            return throws;
        }
    }

    // It smells of bananas: the jungle grows over the east quay and Boxtown within twenty seconds, giant blossoms open and
    // spit fruit for a minute, a ring shows where each comes down. Green: a mango that heals. Red: a coconut that goes off.
    // Gold: a banana with something in it. Then all of it wilts. Nothing here can be bumped into, so nobody gets stuck.
    public sealed class JungleBloom
    {
        const float CoconutEnemy = 110f, CoconutPlayer = 24f, Shove = 9f, MangoHeals = 25f, EatWithin = 1.3f, LeafRadius = 5.5f, RustleEvery = 2.5f;
        const int RingsEach = 2;

        // what a golden banana is wrapped around. Ids of the item catalog.
        static readonly string[] Inside = { "gold_ring", "silver_locket", "pearl_necklace", "silver_coins", "ruby_brooch", "old_watch" };

        sealed class Blossom
        {
            public Transform Root, Leaves, Open;
            public Quaternion Shut;
            public Vector3 Full, Bud;
            public float OpensAt, Punch;
        }

        sealed class Flying
        {
            public BloomTimes.Throw Throw;
            public Transform Look;
        }

        readonly Transform parent;
        readonly HazardZone hand;
        readonly Mark[,] rings = new Mark[3, RingsEach];
        readonly List<Blossom> blossoms = new List<Blossom>();
        readonly List<Flying> flying = new List<Flying>();
        readonly List<Transform> mangos = new List<Transform>();
        BloomTimes.Throw[] throws;
        int next, gold;
        float t, nextRustle;
        bool half, whole;

        public bool Running { get; private set; }
        public float Left => Running ? Mathf.Max(0f, BloomTimes.Seconds - t) : 0f;

        public JungleBloom(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Coconut Hits");
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < RingsEach; i++)
                    rings[k, i] = Mark.Disc((BloomFruit)k == BloomFruit.Mango ? HarborModels.Green : (BloomFruit)k == BloomFruit.Coconut ? HarborModels.Red : HarborModels.Amber);
        }

        public static IEnumerable<string> Things() => Inside;

        public bool Begin(int seed)
        {
            if (throws != null)
                return false;
            throws = BloomTimes.Roll(seed);
            Running = true;
            t = 0f;
            Vector3[] spots = HarborLayout.BloomSpots;
            for (int i = 0; i < spots.Length; i++)
            {
                float yaw = 200f + i * 47f % 80f;
                Transform root = HarborModels.Make(HarborContent.Blooms[i % HarborContent.Blooms.Length], parent, spots[i], yaw) ?? Plain(spots[i], yaw, i);
                Transform leaves = HarborMeshes.Show("Bloom Leaves", parent, Enemies.AbilityFx.Disc, new Color(0.2f, 0.42f, 0.16f, 0.6f));
                // each a little higher than the last: where two of them overlap nothing flickers
                leaves.position = spots[i] + Vector3.up * (0.03f + i * 0.003f);
                Transform open = HarborModels.Part(root, "Anim_Open");
                blossoms.Add(new Blossom { Root = root, Leaves = leaves, Open = open, Shut = open != null ? open.localRotation : Quaternion.identity, Full = open != null ? open.localScale : Vector3.one, Bud = BloomTimes.Bud(i % HarborContent.Blooms.Length), OpensAt = BloomTimes.OpensAt(i) });
                CheckpointModels.NoShadow(root);
            }
            Grow(0f);
            HarborSounds.PlayFlat(HarborSounds.BloomGrow, 0.7f, 0.7f);
            return true;
        }

        Transform Plain(Vector3 at, float yaw, int number)
        {
            Transform made = QuarryModels.Empty("Blossom", parent, at, yaw);
            HazardParts.Box(made, "Stalk", new Vector3(0f, 1.1f, 0f), new Vector3(0.4f, 2.2f, 0.4f), HarborModels.Leaf);
            Transform open = QuarryModels.Empty("Anim_Open", made, at + Vector3.up * 2.3f, yaw);
            for (int i = 0; i < 5; i++)
                HazardParts.Box(open, "Petal", Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 0.15f, 0.9f), new Vector3(0.8f, 0.14f, 1.5f), number % 2 == 0 ? HarborModels.Coral : HarborModels.Pink).transform.localRotation = Quaternion.Euler(-24f, i * 72f, 0f);
            HazardParts.Box(open, "Heart", Vector3.up * 0.1f, new Vector3(0.7f, 0.5f, 0.7f), HarborModels.Banana);
            return made;
        }

        void Grow(float dt)
        {
            float wilt = Mathf.Clamp01((t - BloomTimes.GrowSeconds - BloomTimes.FruitSeconds) / BloomTimes.WiltSeconds);
            foreach (Blossom one in blossoms)
            {
                float u = Mathf.Clamp01(t / one.OpensAt), open = Mathf.Clamp01((t - one.OpensAt) / 1.2f);
                float was = Mathf.Clamp01((t - dt - one.OpensAt) / 1.2f);
                if (was <= 0f && open > 0f)
                {
                    HarborSounds.Play(HarborSounds.BloomOpen, one.Root.position, 0.8f);
                    one.Punch = 1f;
                }
                one.Punch = Mathf.MoveTowards(one.Punch, 0f, dt * 2.5f);
                float size = Mathf.SmoothStep(0f, 1f, u) * (0.75f + 0.25f * open) * (1f - wilt), puff = 1f + 0.22f * Mathf.Sin(one.Punch * Mathf.PI);
                one.Root.localScale = new Vector3(Mathf.Max(0.01f, size * puff), Mathf.Max(0.01f, size * (2f - puff)), Mathf.Max(0.01f, size * puff));
                float wide = LeafRadius * Mathf.SmoothStep(0f, 1f, u) * (1f - wilt);
                one.Leaves.localScale = new Vector3(Mathf.Max(0.01f, wide), 1f, Mathf.Max(0.01f, wide));
                if (one.Open == null)
                    continue;
                one.Open.localRotation = one.Shut * Quaternion.Euler(0f, 60f * (1f - open) + Mathf.Sin(t * 1.1f + one.OpensAt) * 6f, 0f);
                // from the bud to the open blossom
                one.Open.localScale = Vector3.Scale(one.Full, Vector3.Lerp(one.Bud, Vector3.one, Mathf.SmoothStep(0f, 1f, open)));
            }
        }

        public void Tick(float dt, Health player, HarborLanding ground, EventLoot loot)
        {
            if (!Running)
                return;
            t += dt;
            Grow(dt);
            if (t >= nextRustle && t < BloomTimes.GrowSeconds)
            {
                nextRustle = t + RustleEvery;
                Vector3 at = blossoms[Random.Range(0, blossoms.Count)].Root.position;
                HarborSounds.Play(HarborSounds.BloomGrow, at, 0.8f);
                CombatFx.Rustle(at);
            }
            while (next < throws.Length && t >= throws[next].Leaves)
                Spit(throws[next++]);
            Fly();
            Eat(player);
            // the largest crates come out of the blossoms themselves
            if (!half && t >= BloomTimes.GrowSeconds + BloomTimes.FruitSeconds * 0.4f)
            {
                half = true;
                Give(ground, loot, EventLoot.Crate, 2);
            }
            if (!whole && t >= BloomTimes.GrowSeconds + BloomTimes.FruitSeconds * 0.85f)
            {
                whole = true;
                Give(ground, loot, EventLoot.Weapons, 4);
            }
            if (t >= BloomTimes.Seconds)
                End();
        }

        void Give(HarborLanding ground, EventLoot loot, string kind, int blossom)
        {
            Blossom one = blossoms[blossom % blossoms.Count];
            one.Punch = 1f;
            Vector3 to = ground.Find(one.Root.position + new Vector3(-2.2f, 0f, -2.2f), 0.8f);
            loot.Make(kind, to, Quaternion.Euler(0f, 215f, 0f), null);
            CombatFx.Sparkle(to + Vector3.up * 0.6f);
            HarborSounds.Play(HarborSounds.BloomOpen, to);
        }

        static string ModelOf(BloomFruit fruit) => fruit == BloomFruit.Mango ? HarborContent.Mango : fruit == BloomFruit.Coconut ? HarborContent.Coconut : HarborContent.GoldBanana;

        void Spit(BloomTimes.Throw now)
        {
            blossoms[now.Blossom].Punch = 1f;
            Transform look = HarborModels.Make(ModelOf(now.Fruit), parent, now.From, 0f);
            if (look == null)
            {
                look = QuarryModels.Empty("Fruit", parent, now.From);
                Color color = now.Fruit == BloomFruit.Mango ? HarborModels.Mango : now.Fruit == BloomFruit.Coconut ? HarborModels.Coconut : HarborModels.Banana;
                HazardParts.Box(look, "Body", Vector3.up * 0.25f, now.Fruit == BloomFruit.GoldBanana ? new Vector3(0.25f, 0.25f, 0.8f) : Vector3.one * 0.5f, color);
            }
            flying.Add(new Flying { Throw = now, Look = look });
            HarborSounds.Play(HarborSounds.FruitSpit, now.From, 0.8f);
        }

        void Fly()
        {
            for (int k = 0; k < 3; k++)
            {
                int shown = 0;
                for (int i = 0; i < flying.Count && shown < RingsEach; i++)
                    if ((int)flying[i].Throw.Fruit == k)
                        rings[k, shown++].ShowDisc(flying[i].Throw.To, k == (int)BloomFruit.Coconut ? BloomTimes.CoconutRadius : 0.9f, (t - flying[i].Throw.Leaves) / BloomTimes.Flight);
                for (; shown < RingsEach; shown++)
                    rings[k, shown].Hide();
            }
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                Flying one = flying[i];
                float spin = (t - one.Throw.Leaves) * 300f;
                one.Look.SetPositionAndRotation(one.Throw.At(t), Quaternion.Euler(spin, one.Throw.Leaves * 90f, 0f));
                if (t < one.Throw.Lands)
                    continue;
                flying.RemoveAt(i);
                rings[(int)one.Throw.Fruit, 0].Hide();
                Land(one);
            }
        }

        void Land(Flying one)
        {
            Vector3 at = one.Throw.To;
            if (one.Throw.Fruit == BloomFruit.Mango)
            {
                one.Look.SetPositionAndRotation(at, Quaternion.Euler(0f, one.Throw.Leaves * 90f, 0f));
                mangos.Add(one.Look);
                return;
            }
            Object.Destroy(one.Look.gameObject);
            if (one.Throw.Fruit == BloomFruit.GoldBanana)
            {
                LuggageLook.Spill(at, Inside[gold++ % Inside.Length]);
                return;
            }
            CombatFx.Explosion(at + Vector3.up * 0.4f, BloomTimes.CoconutRadius);
            CombatFx.Shake(0.25f * QuarryModels.Near(at, 18f));
            HarborSounds.Play(HarborSounds.BarrelBlast, at, 0.8f, 1.3f);
            HarborHits.Circle(hand, at, BloomTimes.CoconutRadius, CoconutEnemy, CoconutPlayer, Shove, 0.8f);
        }

        void Eat(Health player)
        {
            for (int i = mangos.Count - 1; i >= 0; i--)
            {
                Transform mango = mangos[i];
                mango.position = new Vector3(mango.position.x, 0.1f + 0.08f * Mathf.Sin(t * 3f + i), mango.position.z);
                if (player == null || player.IsDead || player.Fraction >= 1f || !World.Storeys.Same(QuarryModels.Feet(player), 0f))
                    continue;
                Vector3 d = player.transform.position - mango.position;
                if (d.x * d.x + d.z * d.z > EatWithin * EatWithin)
                    continue;
                float healed = player.Heal(MangoHeals);
                CombatFx.Number(player.transform.position + Vector3.up * 1.4f, healed, HarborModels.Green);
                HarborSounds.Play(HarborSounds.FruitEat, mango.position);
                mangos.RemoveAt(i);
                Object.Destroy(mango.gameObject);
            }
        }

        void End()
        {
            Running = false;
            Stop();
            foreach (Transform mango in mangos)
                Object.Destroy(mango.gameObject);
            mangos.Clear();
            foreach (Blossom one in blossoms)
            {
                Object.Destroy(one.Root.gameObject);
                Object.Destroy(one.Leaves.gameObject);
            }
            blossoms.Clear();
        }

        public void Stop()
        {
            foreach (Mark ring in rings)
                ring.Hide();
        }

        public void Destroy()
        {
            foreach (Mark ring in rings)
                ring.Destroy();
        }
    }
}
