using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The parade rolls again: the festival float with the papier mache bull breaks loose in the north east and rolls through
    // the streets around the fountain to the west (OldTownLayout.FloatCourse), its organ playing and a red lane ahead of it.
    // It flattens whoever stands there and loses crates. At the end it crashes and stays. Solid only once it lies there and
    // nobody is in the way.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class RunawayFloat
    {
        public const float Speed = 7.5f, WarnSeconds = 5f;
        public const float HalfLength = 4f, HalfWidth = OldTownLayout.FloatLane * 0.5f;
        const float Soft = 3f, LaneAhead = 26f, OrganEvery = 4f, WheelRadius = 0.6f, BesideLane = 1.6f;
        // where it loses a crate, as shares of the way
        public static readonly float[] LoseAt = { 0.28f, 0.52f, 0.76f };

        readonly Transform parent;
        readonly StreetRoller roller;
        readonly StreetLane lane;
        readonly List<Transform> wheels = new List<Transform>();
        Transform wagon;
        float t, nextOrgan, nextDust;
        int lost;
        bool solid;

        public static readonly StreetCourse Course = new StreetCourse(OldTownLayout.FloatCourse, Soft, HalfLength, HalfWidth);
        public static float Seconds => WarnSeconds + Course.Length / Speed;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }
        // off the lane, near where it starts
        public static Vector3 Beside => OldTownLayout.FloatCourse[0] + new Vector3(-5f, 0f, 4f);

        public RunawayFloat(Transform parent)
        {
            this.parent = parent;
            roller = new StreetRoller(parent, "Runaway Float", Course);
            lane = new StreetLane(parent, "Float Lane", Course);
        }

        // Only one a raid: the wreck of the first lies at the end of the street.
        public bool Begin()
        {
            if (wagon != null)
                return false;
            Vector3 at = Course.Point(0f);
            wagon = OldTownModels.Make(OldTownContent.Float, parent, at, OldTownModels.YawTo(Course.Way(0.5f)));
            if (wagon == null)
            {
                wagon = QuarryModels.Empty("Runaway Float", parent, at);
                HazardParts.Box(wagon, "Deck", new Vector3(0f, 0.9f, 0f), new Vector3(3.8f, 0.5f, 7.6f), OldTownModels.TramRed);
                HazardParts.Box(wagon, "Bull", new Vector3(0f, 2.6f, 0.6f), new Vector3(2f, 2f, 4f), OldTownModels.Brass);
                HazardParts.Box(wagon, "Head", new Vector3(0f, 3.4f, -2.2f), new Vector3(1.3f, 1.3f, 1.4f), OldTownModels.Brass);
                foreach (float side in new[] { -1f, 1f })
                    HazardParts.Box(wagon, "Horn", new Vector3(side * 0.9f, 4.1f, -2.4f), new Vector3(0.25f, 0.8f, 0.25f), OldTownModels.Cream);
            }
            QuarryModels.Parts(wagon, "Anim_Wheel", wheels);
            Place = at;
            t = nextOrgan = 0f;
            lost = 0;
            Running = true;
            OldTownSounds.PlayFlat("float_organ", 0.6f, 0.9f);
            return true;
        }

        public void Tick(float dt, EventLoot loot)
        {
            if (!Running)
            {
                if (wagon != null && !solid)
                    Settle();
                return;
            }
            t += dt;
            float s = Mathf.Min(Course.Length, (t - WarnSeconds) * Speed);
            if (Time.time >= nextOrgan)
            {
                nextOrgan = Time.time + OrganEvery;
                OldTownSounds.Play("float_organ", wagon.position + Vector3.up * 2f, 1f, 1.1f);
                OldTownSounds.Play("float_roll", wagon.position);
            }
            float from = Mathf.Max(0f, s);
            lane.Show(from + HalfLength * 0.6f, from + HalfLength + LaneAhead);
            if (s <= 0f)
            {
                // strains at its ropes
                wagon.rotation = Quaternion.Euler(0f, OldTownModels.YawTo(Course.Way(0.5f)), Mathf.Sin(t * 18f) * 1.2f * Mathf.Clamp01(t / WarnSeconds));
                return;
            }
            Vector3 at = Course.Point(s), way = Course.Way(Mathf.Clamp(s, 0.5f, Course.Length - 0.5f));
            wagon.SetPositionAndRotation(at, Quaternion.Euler(0f, OldTownModels.YawTo(way), Mathf.Sin(t * 5f) * 2.5f));
            Place = at;
            // its front is -z
            foreach (Transform wheel in wheels)
                wheel.Rotate(Vector3.right, -Speed * dt / WheelRadius * Mathf.Rad2Deg, Space.Self);
            CombatFx.Shake(0.1f * QuarryModels.Near(at, 14f));
            if (Time.time >= nextDust)
            {
                nextDust = Time.time + 0.18f;
                QuarryPuffs.Burst(at - way * HalfLength, 1.4f, OldTownDirector.Dust, 1, 1.2f);
            }
            roller.Hit(at, way);
            while (lost < LoseAt.Length && s >= Course.Length * LoseAt[lost])
                Lose(loot, s - HalfLength, lost++);
            if (s >= Course.Length)
                Crash(at, way, loot);
        }

        // Beside the lane, on the side where there is room.
        void Lose(EventLoot loot, float s, int number)
        {
            Vector3 at = Course.Point(s), way = Course.Way(s), right = new Vector3(way.z, 0f, -way.x) * (HalfWidth + BesideLane);
            if (number % 2 == 1)
                right = -right;
            if (!QuarryModels.Stand(at + right, 1.2f, out Vector3 ground) && !QuarryModels.Stand(at - right, 1.2f, out ground) && !QuarryModels.Stand(at, 2f, out ground))
                ground = at;
            loot.Make(EventLoot.Crate, ground, Quaternion.Euler(0f, 160f + number * 47f, 0f), null);
            Audio.Sfx.Play("crate_drop", ground);
            CombatFx.Sparkle(ground + Vector3.up * 0.5f);
        }

        void Crash(Vector3 at, Vector3 way, EventLoot loot)
        {
            Running = false;
            lane.Hide();
            wagon.rotation = Quaternion.Euler(0f, OldTownModels.YawTo(way) + 14f, 5f);
            CombatFx.Shake(0.5f * QuarryModels.Near(at, 34f));
            QuarryPuffs.Cloud(at + Vector3.up, 3f, OldTownDirector.Dust, 4, 3f);
            OldTownSounds.Play("float_crash", at);
            NoiseBus.Emit(at, NoiseBus.Explosion);
            Vector3 to = at + new Vector3(way.z, 0f, -way.x) * (HalfWidth + BesideLane);
            if (!QuarryModels.Stand(to, 3f, out Vector3 ground) && !QuarryModels.Stand(at - way * (HalfLength + 1.5f), 3f, out ground))
                ground = to;
            loot.Make(EventLoot.Weapons, ground, Quaternion.Euler(0f, 200f, 0f), null);
        }

        void Settle()
        {
            Vector3 at = wagon.position;
            if (!QuarryModels.Clear(at, HalfLength + 1f))
                return;
            solid = true;
            Transform block = QuarryModels.Empty("Float Wreck", parent, at, wagon.eulerAngles.y);
            var size = new Vector3(3.8f, 3.2f, HalfLength * 2f - 0.4f);
            var box = block.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 1.6f;
            box.size = size;
            QuarryModels.Block(block, Vector3.up * 1.6f, size);
        }

        public void Stop() => lane.Hide();

        public void Destroy() => lane.Destroy();
    }
}
