using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The flight of the balloon and the fall of what it throws out, without a scene.
    public static class BalloonFlight
    {
        public const float Speed = 4.6f;
        // ballast: the ring shows this long before it lands, and so long it falls
        public const float RingSeconds = 3.2f, FallSeconds = 1.7f;
        public const float LandWarnSeconds = 6f;
        // it flies this much lower than the plan says where nothing tall stands, so one sees it come: the camera looks down
        const float Low = 0.6f, WallClear = 16f, Blend = 14f, Soft = 7f, Sway = 0.5f;
        // where it throws a bag out: over the queue, before the canopy, before the impound yard, twice over the strip
        public static readonly float[] BallastX = { -98f, -68f, -41f, 5f, 32f };

        static readonly StreetCourse course = new StreetCourse(CheckpointLayout.BalloonCourse, Soft, 2f, 2f);

        public static float Seconds => course.Length / Speed;

        // How much of its planned height it keeps here: all of it over the wall.
        public static float Keeps(float x)
        {
            float away = Mathf.Abs(x - (CheckpointPlan.WallWest + CheckpointPlan.WallEast) * 0.5f) - WallClear;
            return Mathf.Lerp(1f, Low, Mathf.SmoothStep(0f, 1f, away / Blend));
        }

        // the basket, t seconds after it set out
        public static Vector3 At(float t)
        {
            float s = Mathf.Clamp(t * Speed, 0f, course.Length);
            // the soft bends would stop it short of its landing place
            Vector3 p = Vector3.Lerp(course.Point(s), CheckpointLayout.BalloonCourse[CheckpointLayout.BalloonCourse.Length - 1], Mathf.Clamp01((s - course.Length + Soft * 2f) / (Soft * 2f)));
            p.y = Mathf.Max(0f, p.y * Keeps(p.x) + Mathf.Sin(t * 0.9f) * Sway * Mathf.Clamp01(p.y / 4f));
            return p;
        }

        // when the basket is over this x
        public static float TimeAt(float x)
        {
            for (float t = 0f; t < Seconds; t += 0.1f)
                if (At(t).x >= x)
                    return t;
            return Seconds;
        }

        // A bag between the basket and its place on the ground, u from 0 to 1.
        public static Vector3 Fall(Vector3 from, Vector3 to, float u)
        {
            u = Mathf.Clamp01(u);
            Vector3 p = Vector3.Lerp(from, to, u);
            p.y = Mathf.Lerp(from.y, to.y, u * u);
            return p;
        }
    }

    // Look up: a hot air balloon sewn from bed sheets and rain jackets drifts over the whole map, its shadow on the ground
    // below. It throws out ballast, bags with things in them, a ring on the ground shows where, and it comes down on the
    // other side of the river. Its basket is the best crate of the raid. It hurts nobody.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PatchworkBalloon
    {
        const float SinkSeconds = 5f, ShadowRadius = 4f, RingRadius = 1.4f, LandRadius = 3.2f, BurnerEvery = 5f;

        // What people took along when they flew over a border. Ids of the item catalog.
        static readonly string[] Useful = { "canned_beans", "thermos", "bandage", "coffee_tin", "cigarettes", "medkit" };
        static readonly string[] Dear = { "silver_locket", "vintage_camera", "old_watch", "pearl_necklace", "music_box" };

        sealed class Ballast
        {
            public float Lands;
            public Vector3 From, To;
            public Transform Look;
            public bool Aimed, Falling, Down;
        }

        readonly Transform parent;
        readonly Mark ring, landing;
        readonly Transform shadow;
        readonly Ballast[] bags = new Ballast[BalloonFlight.BallastX.Length];
        readonly List<Transform> cloth = new List<Transform>();
        readonly List<Vector3> clothScale = new List<Vector3>();
        Transform balloon;
        System.Random random;
        float t, nextBurner;
        bool used, down, solid;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }
        public float LandsIn => Running && !down ? Mathf.Max(0f, BalloonFlight.Seconds - t) : 0f;
        // beside its shadow, or where it came down
        public Vector3 Beside => Place + new Vector3(down ? -4f : 6f, 0f, down ? -4f : 0f);

        public PatchworkBalloon(Transform parent)
        {
            this.parent = parent;
            ring = Mark.Disc(CheckpointModels.Amber);
            landing = Mark.Disc(CheckpointModels.Green);
            shadow = QuarryModels.Empty("Balloon Shadow", parent, Vector3.zero);
            shadow.gameObject.AddComponent<MeshFilter>().sharedMesh = Enemies.AbilityFx.Disc;
            var renderer = shadow.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Enemies.AbilityFx.Clear(new Color(0.05f, 0.07f, 0.1f, 0.38f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            shadow.gameObject.SetActive(false);
        }

        // everything that can be in a bag
        public static IEnumerable<string> Things()
        {
            foreach (string[] list in new[] { Useful, Dear })
                foreach (string id in list)
                    yield return id;
        }

        public bool Begin(System.Random dice)
        {
            if (used)
                return false;
            used = Running = true;
            random = dice;
            t = 0f;
            Vector3 at = BalloonFlight.At(0f);
            balloon = CheckpointModels.Make(CheckpointContent.Balloon, parent, at, 0f);
            if (balloon == null)
                balloon = Plain(at);
            // so the camera's fader takes it as one thing and lets the player through it
            balloon.gameObject.AddComponent<CameraRig.FadeGroup>();
            foreach (Renderer r in balloon.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Transform basket = HazardParts.Find(balloon, "Anim_Basket");
            // the basket stays as it is when the cloth comes down
            if (basket != null && basket.parent != balloon)
                basket.SetParent(balloon, true);
            foreach (Transform child in balloon)
                if (child != basket)
                {
                    cloth.Add(child);
                    clothScale.Add(child.localScale);
                }
            for (int i = 0; i < bags.Length; i++)
                bags[i] = new Ballast { Lands = BalloonFlight.TimeAt(BalloonFlight.BallastX[i]) + BalloonFlight.FallSeconds };
            Follow(at);
            CheckpointSounds.PlayFlat(CheckpointSounds.BalloonBurner, 0.6f);
            return true;
        }

        Transform Plain(Vector3 at)
        {
            Transform made = QuarryModels.Empty("Patchwork Balloon", parent, at);
            Transform basket = QuarryModels.Empty("Anim_Basket", made, at);
            HazardParts.Box(basket, "Basket", new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 1.2f, 1.6f), QuarryModels.Rust);
            Transform bag = QuarryModels.Empty("Envelope", made, at);
            Color[] patches = { new Color(0.85f, 0.8f, 0.68f), new Color(0.72f, 0.28f, 0.24f), new Color(0.29f, 0.5f, 0.63f), new Color(0.84f, 0.66f, 0.25f) };
            float[] height = { 3.6f, 5.6f, 8.2f, 11f }, width = { 3.2f, 5.8f, 8f, 5.6f };
            for (int i = 0; i < height.Length; i++)
                for (int turn = 0; turn < 2; turn++)
                    HazardParts.Box(bag, "Patch", new Vector3(0f, height[i], 0f), new Vector3(width[i], 2.6f, width[i]), patches[(i + turn) % patches.Length]).transform.localRotation = Quaternion.Euler(0f, turn * 45f, 0f);
            return made;
        }

        void Follow(Vector3 at)
        {
            balloon.SetPositionAndRotation(at, Quaternion.Euler(Mathf.Sin(t * 0.7f) * 2.5f, t * 3f, Mathf.Sin(t * 0.55f) * 2.5f));
            Place = new Vector3(at.x, 0f, at.z);
            bool lit = CheckpointPlan.InMap(at.x, at.z) && CheckpointPlan.SectionAt(at.x, at.z) == null;
            if (shadow.gameObject.activeSelf != lit)
                shadow.gameObject.SetActive(lit);
            if (lit)
            {
                shadow.position = new Vector3(at.x, 0.05f, at.z);
                shadow.localScale = new Vector3(ShadowRadius, 1f, ShadowRadius);
            }
        }

        public void Tick(float dt, CheckpointLanding ground, EventLoot loot)
        {
            if (!Running)
            {
                if (down && !solid)
                    Settle();
                return;
            }
            t += dt;
            if (down)
            {
                Sink(t - BalloonFlight.Seconds);
                return;
            }
            Vector3 at = BalloonFlight.At(t);
            Follow(at);
            if (t >= nextBurner)
            {
                nextBurner = t + BurnerEvery;
                CheckpointSounds.Play(CheckpointSounds.BalloonBurner, at);
            }
            bool shown = false;
            foreach (Ballast bag in bags)
                shown |= Drop(bag, at, ground);
            if (!shown)
                ring.Hide();
            if (LandsIn < BalloonFlight.LandWarnSeconds)
                landing.ShowDisc(BalloonFlight.At(BalloonFlight.Seconds), LandRadius, 1f - LandsIn / BalloonFlight.LandWarnSeconds);
            if (t >= BalloonFlight.Seconds)
                Land(ground, loot);
        }

        // True while its ring shows. They are far enough apart to share one.
        bool Drop(Ballast bag, Vector3 basket, CheckpointLanding ground)
        {
            float left = bag.Lands - t;
            if (bag.Down || left > BalloonFlight.RingSeconds)
                return false;
            if (!bag.Aimed)
            {
                bag.Aimed = true;
                bag.To = ground.Find(BalloonFlight.At(bag.Lands), 1.5f);
            }
            if (!bag.Falling && left <= BalloonFlight.FallSeconds)
            {
                bag.Falling = true;
                bag.From = basket;
                bag.Look = LuggageLook.Make(parent, basket, random.Next(CheckpointContent.Bags.Length), t * 90f);
                CheckpointSounds.Play(CheckpointSounds.BalloonDrop, bag.To);
            }
            if (bag.Falling)
            {
                float u = 1f - left / BalloonFlight.FallSeconds;
                bag.Look.SetPositionAndRotation(BalloonFlight.Fall(bag.From, bag.To, u), Quaternion.Euler(u * 300f, t * 90f, u * 160f));
            }
            if (left > 0f)
            {
                ring.ShowDisc(bag.To, RingRadius, 1f - left / BalloonFlight.RingSeconds);
                return true;
            }
            bag.Down = true;
            LuggageLook.Burst(bag.Look, bag.To, random.Next(360));
            QuarryPuffs.Burst(bag.To, 1f, CheckpointModels.Dust, 4, 1.2f);
            LuggageLook.Spill(bag.To, Useful[random.Next(Useful.Length)], Useful[random.Next(Useful.Length)], Dear[random.Next(Dear.Length)]);
            return false;
        }

        void Land(CheckpointLanding ground, EventLoot loot)
        {
            down = true;
            landing.Hide();
            ring.Hide();
            shadow.gameObject.SetActive(false);
            Vector3 at = BalloonFlight.At(BalloonFlight.Seconds);
            Place = at;
            balloon.position = at;
            CheckpointSounds.Play(CheckpointSounds.BalloonLand, at);
            QuarryPuffs.Burst(at, 2f, CheckpointModels.Dust, 8, 1.4f);
            CombatFx.Shake(0.25f * QuarryModels.Near(at, 20f));
            // beside the basket, on the side of the camera
            string[] load = { EventLoot.Weapons, EventLoot.Weapons, EventLoot.Crate };
            Vector3[] beside = { new Vector3(-2.2f, 0f, -0.6f), new Vector3(0.4f, 0f, -2.4f), new Vector3(2.4f, 0f, 0.4f) };
            for (int i = 0; i < load.Length; i++)
            {
                Vector3 to = ground.Find(at + beside[i], 0.6f);
                loot.Make(load[i], to, Quaternion.Euler(0f, 200f - i * 25f, 0f), null);
                CombatFx.Sparkle(to + Vector3.up * 0.6f);
            }
        }

        // The cloth comes down slowly and lies over to one side.
        void Sink(float since)
        {
            float u = Mathf.SmoothStep(0f, 1f, since / SinkSeconds);
            for (int i = 0; i < cloth.Count; i++)
                if (cloth[i] != null)
                    cloth[i].localScale = Vector3.Scale(clothScale[i], new Vector3(1f + 0.15f * u, 1f - 0.82f * u, 1f + 0.15f * u));
            balloon.rotation = Quaternion.Euler(0f, balloon.eulerAngles.y, 0f);
            if (since >= SinkSeconds)
                Running = false;
        }

        void Settle()
        {
            if (!QuarryModels.Clear(Place, 1.8f))
                return;
            solid = true;
            Transform block = QuarryModels.Empty("Basket Block", parent, Place, balloon.eulerAngles.y);
            var size = new Vector3(1.6f, 1.2f, 1.6f);
            var box = block.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.6f;
            box.size = size;
            QuarryModels.Block(block, box.center, size);
        }

        public void Stop()
        {
            ring.Hide();
            landing.Hide();
        }

        public void Destroy()
        {
            ring.Destroy();
            landing.Destroy();
        }
    }
}
