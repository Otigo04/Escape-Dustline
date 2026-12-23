using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // One suitcase in the air: where it leaves the belt, where it comes down, when, and how high it has to go to clear the
    // customs hall and the wall on its way.
    public readonly struct BagThrow
    {
        public readonly Vector3 From, To;
        // seconds after the event began
        public readonly float Leaves, Lands;
        public readonly float Height;

        public BagThrow(Vector3 from, Vector3 to, float leaves, float seconds, float height)
        {
            From = from;
            To = to;
            Leaves = leaves;
            Lands = leaves + seconds;
            Height = height;
        }

        public Vector3 At(float t) => LuggageThrows.Arc(From, To, Height, Mathf.InverseLerp(Leaves, Lands, t));
    }

    // The twenty throws of a raid, without a scene: half of them over the customs hall, half over the strip. Same seed, same
    // throws.
    public static class LuggageThrows
    {
        public const int Count = 20;
        public const float WarnSeconds = 4f, Every = 1.15f;
        // it is in the air at least this long, and as long a ring shows where it comes down
        public const float LeastFlight = 2f;
        public const float HallHeight = 8f, WallHeight = 10f;
        const float Least = 7f, Most = 24f, Mouth = 1f, Apart = 4f, Room = 1.2f, Clear = 0.6f;
        const int Steps = 160;

        // The two mouths of the belt: between the hall and the wall, and its end on the strip.
        public static readonly Vector3 WestMouth = new Vector3(-33f, Mouth, 27f), EastMouth = new Vector3(-7.6f, Mouth, 24f);

        // Where the bags may land: north and south of the hall, and on the open ground of the strip north of the mines.
        public static readonly Rect[] West = { Rect.MinMaxRect(-76f, 57f, -40f, 74f), Rect.MinMaxRect(-62f, 15f, -34f, 22f) };
        public static readonly Rect[] East = { Rect.MinMaxRect(-7f, 35f, 9f, 74f), Rect.MinMaxRect(-7f, -9f, 36f, 12f) };

        public static float Seconds => WarnSeconds + Count * Every + 4f;

        public static Vector3 Arc(Vector3 from, Vector3 to, float height, float u)
        {
            Vector3 p = Vector3.Lerp(from, to, u);
            p.y += 4f * height * u * (1f - u);
            return p;
        }

        // How high what stands here is.
        static float Obstacle(float x, float z)
        {
            var p = new Vector2(x, z);
            if (CheckpointPlan.Wall.Contains(p))
                return WallHeight;
            return CheckpointPlan.CustomsHall.Contains(p) ? HallHeight : 0f;
        }

        // The lowest arc that clears everything between the two places.
        public static float HeightFor(Vector3 from, Vector3 to)
        {
            float height = Least;
            for (int i = 1; i < Steps; i++)
            {
                float u = i / (float)Steps;
                Vector3 p = Vector3.Lerp(from, to, u);
                float top = Obstacle(p.x, p.z);
                if (top > 0f)
                    height = Mathf.Max(height, (top + Clear - p.y) / (4f * u * (1f - u)));
            }
            return height;
        }

        public static BagThrow[] Roll(int seed)
        {
            var random = new System.Random(seed ^ 0x51AB);
            var throws = new BagThrow[Count];
            for (int i = 0; i < Count; i++)
            {
                bool west = i % 2 == 0;
                Vector3 from = west ? WestMouth : EastMouth, to = from;
                float height = Least;
                for (int attempt = 0; attempt < 80; attempt++)
                {
                    Rect field = (west ? West : East)[random.Next(2)];
                    to = new Vector3(Mathf.Lerp(field.xMin, field.xMax, (float)random.NextDouble()), 0f, Mathf.Lerp(field.yMin, field.yMax, (float)random.NextDouble()));
                    height = HeightFor(from, to);
                    if (height <= Most && CheckpointGround.Open(to.x, to.z, Room) && Free(throws, i, to))
                        break;
                }
                throws[i] = new BagThrow(from, to, WarnSeconds + i * Every, LeastFlight + (height - Least) * 0.06f, height);
            }
            return throws;
        }

        static bool Free(BagThrow[] throws, int count, Vector3 to)
        {
            for (int i = 0; i < count; i++)
                if ((throws[i].To - to).sqrMagnitude < Apart * Apart)
                    return false;
            return true;
        }
    }

    // A suitcase that bursts, for the luggage belt and the ballast of the balloon.
    public static class LuggageLook
    {
        static readonly Color[] leather = { new Color(0.47f, 0.29f, 0.18f), new Color(0.29f, 0.5f, 0.63f), new Color(0.71f, 0.32f, 0.29f), new Color(0.42f, 0.44f, 0.28f), new Color(0.84f, 0.66f, 0.25f) };

        public static Transform Make(Transform parent, Vector3 at, int number, float yaw)
        {
            Transform bag = CheckpointModels.Make(CheckpointContent.Bags[number], parent, at, yaw);
            if (bag != null)
            {
                CheckpointModels.SetState(bag, 0);
                return bag;
            }
            bag = QuarryModels.Empty("Suitcase", parent, at, yaw);
            HazardParts.Box(QuarryModels.Empty("State_0", bag, at, yaw), "Case", new Vector3(0f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 0.3f), leather[number]);
            Transform open = QuarryModels.Empty("State_1", bag, at, yaw);
            HazardParts.Box(open, "Half", new Vector3(0f, 0.08f, -0.3f), new Vector3(0.9f, 0.16f, 0.5f), leather[number]);
            HazardParts.Box(open, "Half", new Vector3(0f, 0.08f, 0.28f), new Vector3(0.9f, 0.15f, 0.5f), leather[number]);
            HazardParts.Box(open, "Shirt", new Vector3(0.1f, 0.17f, -0.25f), new Vector3(0.5f, 0.08f, 0.36f), new Color(0.9f, 0.87f, 0.77f));
            CheckpointModels.SetState(bag, 0);
            return bag;
        }

        // Lies open where it came down.
        public static void Burst(Transform bag, Vector3 at, float yaw)
        {
            if (bag == null)
                return;
            bag.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            CheckpointModels.SetState(bag, 1);
            CombatFx.Shatter(at + Vector3.up * 0.3f, DestructibleKind.Wood, leather[0], 0.7f);
            CheckpointSounds.Play(CheckpointSounds.BagBurst, at);
        }

        // Its things lie around it.
        public static void Spill(Vector3 at, params string[] ids)
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            for (int i = 0; i < ids.Length; i++)
            {
                if (catalog == null || !catalog.TryGet(ids[i], out ItemDefinition item))
                    continue;
                float a = (i + 0.3f) * Mathf.PI * 2f / ids.Length;
                LootPickup.SpawnDropped(item, 1, at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.75f, 0.3f);
            }
            CombatFx.Sparkle(at + Vector3.up * 0.4f);
        }
    }

    // All bags must go: the luggage belt runs wild and hurls twenty suitcases in high arcs over the hall and the strip. A
    // ring shows where each one comes down. They burst open, and what was packed for a new life lies in the grass.
    public sealed class LostLuggage
    {
        const float Radius = 1.4f, EnemyHit = 60f, PlayerHit = 15f, Shove = 6f;
        // as many bags can be on their way at once
        const int Rings = 4;

        // what is in them. Ids of the item catalog.
        static readonly string[] Packed = { "soap", "toothpaste", "cigarettes", "vinyl_record", "video_tape", "alarm_clock", "comic_book", "perfume_bottle", "sewing_kit", "snow_globe" };
        static readonly string[] Kept = { "silver_cutlery", "silver_coins", "silver_locket", "vintage_camera", "war_medal", "pearl_necklace", "old_watch" };
        static readonly string[] Hidden = { "gold_ring", "ruby_brooch", "old_painting" };

        readonly Transform parent;
        readonly HazardZone hand;
        readonly Mark[] rings = new Mark[Rings];
        readonly Transform[] looks = new Transform[LuggageThrows.Count];
        BagThrow[] throws;
        string[][] things;
        // first one that is not down yet, first one that has not left yet
        int landed, left;
        float t;
        bool used;

        public bool Running { get; private set; }
        public int BagsLeft => Running ? LuggageThrows.Count - landed : 0;
        public static Vector3 Place => CheckpointLayout.FindEvent(CheckpointEventPlan.SpotOf(CheckpointEvent.LostLuggage)).Position;
        // south of the belt, before the hall
        public static Vector3 Beside => new Vector3(-36f, 0f, 18f);

        public LostLuggage(Transform parent)
        {
            this.parent = parent;
            hand = QuarryModels.Hand(parent, "Lost Luggage Hits");
            for (int i = 0; i < Rings; i++)
                rings[i] = Mark.Disc(CheckpointModels.Red);
        }

        public static IEnumerable<string> Things()
        {
            foreach (string[] list in new[] { Packed, Kept, Hidden })
                foreach (string id in list)
                    yield return id;
        }

        // What is in bag number i: every one has something, every third something worth money, the last one the best.
        public static string[] Contents(int i, System.Random random)
        {
            string first = Packed[random.Next(Packed.Length)];
            if (i == LuggageThrows.Count - 1)
                return new[] { first, Kept[random.Next(Kept.Length)], Hidden[random.Next(Hidden.Length)] };
            return i % 3 == 2 ? new[] { first, Kept[random.Next(Kept.Length)] } : new[] { first };
        }

        // Once a raid: then the belt is empty.
        public bool Begin(int seed)
        {
            if (used)
                return false;
            used = Running = true;
            t = 0f;
            landed = left = 0;
            throws = LuggageThrows.Roll(seed);
            var random = new System.Random(seed ^ 0x77);
            things = new string[throws.Length][];
            for (int i = 0; i < throws.Length; i++)
                things[i] = Contents(i, random);
            LuggageBelt belt = LuggageBelt.Current;
            if (belt != null)
                belt.Overdrive(LuggageThrows.Seconds);
            CheckpointSounds.Play(CheckpointSounds.BeltRage, LuggageThrows.WestMouth);
            return true;
        }

        public void Tick(float dt, CheckpointLanding ground)
        {
            if (!Running)
                return;
            t += dt;
            // they leave and land in the same order, a few are in the air at once
            while (left < throws.Length && t >= throws[left].Leaves)
                Hurl(left++, ground);
            for (int i = landed; i < left; i++)
            {
                if (looks[i] == null)
                    continue;
                BagThrow bag = throws[i];
                if (t >= bag.Lands)
                {
                    Impact(i, bag.To);
                    continue;
                }
                rings[i % Rings].ShowDisc(bag.To, Radius, Mathf.InverseLerp(bag.Leaves, bag.Lands, t));
                looks[i].SetPositionAndRotation(bag.At(t), Quaternion.Euler(t * 260f, i * 47f, t * 190f));
            }
            while (landed < left && t >= throws[landed].Lands)
                landed++;
            if (landed >= throws.Length)
                Running = false;
        }

        void Hurl(int i, CheckpointLanding ground)
        {
            BagThrow plan = throws[i];
            // what the scene has standing there moves it a little
            Vector3 to = ground.Find(plan.To);
            throws[i] = new BagThrow(plan.From, to, plan.Leaves, plan.Lands - plan.Leaves, LuggageThrows.HeightFor(plan.From, to));
            looks[i] = LuggageLook.Make(parent, plan.From, i % CheckpointContent.Bags.Length, i * 47f);
            CheckpointSounds.Play(CheckpointSounds.BagThrow, plan.From);
            QuarryPuffs.Burst(plan.From, 0.5f, CheckpointModels.Dust, 2, 1.2f);
        }

        void Impact(int i, Vector3 at)
        {
            Transform bag = looks[i];
            looks[i] = null;
            rings[i % Rings].Hide();
            LuggageLook.Burst(bag, at, i * 73f);
            QuarryPuffs.Burst(at, 0.9f, CheckpointModels.Dust, 3, 1.2f);
            CombatFx.Shake(0.15f * QuarryModels.Near(at, 14f));
            CheckpointHits.Circle(hand, at, Radius, EnemyHit, PlayerHit, Shove);
            LuggageLook.Spill(at, things[i]);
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
