using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // How the tank moves along its way, without a scene: it starts slowly, rolls, leans against a shut gate for a moment and
    // comes to a soft stop.
    public static class TankRide
    {
        public const float WarnSeconds = 8f, Speed = 6.2f, PushSeconds = 1.4f;
        public const float HalfLength = 3.5f, HalfWidth = CheckpointLayout.TankLane * 0.5f;
        const float Slowest = 0.8f, StartsWithin = 6f, StopsWithin = 9f, Soft = 2.4f;

        public static readonly StreetCourse Course = new StreetCourse(CheckpointLayout.TankCourse, Soft, HalfLength, HalfWidth);

        // meters per second, this far along
        public static float SpeedAt(float s, float length)
        {
            float start = Mathf.Clamp01(s / StartsWithin), stop = Mathf.Clamp01((length - s) / StopsWithin);
            return Mathf.Lerp(Slowest, Speed, Mathf.Min(start, stop));
        }

        public static float Next(float s, float length, float dt) => Mathf.Min(length, s + SpeedAt(s, length) * dt);

        // Its nose is at the gate, or some of it is still under it.
        public static bool AtGate(float x) => x + HalfLength > BorderGate.X - 0.6f && x - HalfLength < BorderGate.X + 0.6f;
    }

    // Something heavy is coming: the tank that has stood in the queue for years starts without a driver, rolls down the
    // middle lane over cars, barriers and whoever stands there, through the gate, shut or not, and dies in the poppies with
    // its hatch open. The red lane shows where it goes. Solid before and after, never while it moves: it hits, it does not push.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Breakthrough
    {
        const float LaneAhead = 30f, EngineEvery = 2.2f, MinesEvery = 0.35f, MinesWithin = 2.4f, HatchSeconds = 1.2f, FlatHeight = 0.24f, CarHalf = 1.6f;
        const float Tall = 2.6f, Wide = 3.6f;

        // one car on the way
        sealed class Car
        {
            public Transform Body;
            public Vector3 At;
            public float Yaw, S;
            public bool Flat;
        }

        // a barrier on the way
        sealed class Arm
        {
            public Transform Part;
            public float S;
            public bool Broken;
        }

        readonly Transform parent, tank;
        readonly StreetRoller roller;
        readonly StreetLane lane;
        readonly List<Car> cars = new List<Car>();
        readonly List<Arm> arms = new List<Arm>();
        readonly Transform hatch;
        readonly Quaternion hatchShut;
        Transform block;
        float t, s, push, nextEngine, nextDust, nextMines, opened;
        bool used, solid;

        public bool Running { get; private set; }
        public Vector3 Place => tank.position;
        // seconds until it starts to move
        public float StartsIn => Running ? Mathf.Max(0f, TankRide.WarnSeconds - t) : 0f;
        // on the meadow side of the queue, off its lane
        public static Vector3 Beside => TankRide.Course.Point(0f) + new Vector3(6f, 0f, -9f);

        public Breakthrough(Transform parent)
        {
            this.parent = parent;
            roller = new StreetRoller(parent, "Tank", TankRide.Course);
            lane = new StreetLane(parent, "Tank Lane", TankRide.Course);
            Vector3 at = TankRide.Course.Point(0f);
            float yaw = OldTownModels.YawTo(TankRide.Course.Way(0.5f));
            tank = CheckpointModels.Make(CheckpointContent.Tank, parent, at, yaw);
            if (tank == null)
            {
                tank = QuarryModels.Empty("Border Tank", parent, at, yaw);
                HazardParts.Box(tank, "Hull", new Vector3(0f, 1.05f, 0f), new Vector3(2.3f, 1.1f, 6.6f), CheckpointModels.Olive);
                foreach (float side in new[] { -1f, 1f })
                    HazardParts.Box(tank, "Track", new Vector3(side * 1.45f, 0.62f, 0f), new Vector3(0.65f, 1.2f, 7f), HazardParts.Dark);
                HazardParts.Box(tank, "Turret", new Vector3(0f, 2.05f, 0.4f), new Vector3(1.9f, 0.9f, 2.4f), CheckpointModels.Olive);
                HazardParts.Box(tank, "Barrel", new Vector3(0f, 2.1f, -2.4f), new Vector3(0.26f, 0.26f, 3.4f), CheckpointModels.Steel);
                HazardParts.Box(QuarryModels.Empty("Anim_Hatch", tank, tank.TransformPoint(new Vector3(0f, 2.52f, 1f)), yaw), "Lid", new Vector3(0f, 0f, -0.4f), new Vector3(0.8f, 0.08f, 0.8f), CheckpointModels.Steel);
            }
            hatch = HazardParts.Find(tank, "Anim_Hatch");
            hatchShut = hatch != null ? hatch.localRotation : Quaternion.identity;
            Stand(at, yaw);
            FindCars();
        }

        // The cars the builder put on the way as "Crush 0", "Crush 1", in the order of the layout.
        void FindCars()
        {
            for (int i = 0; i < CheckpointLayout.CrushableCars.Length; i++)
            {
                CheckpointLayout.CrushableCar car = CheckpointLayout.CrushableCars[i];
                GameObject body = GameObject.Find("Crush " + i);
                if (body != null)
                    cars.Add(new Car { Body = body.transform, At = car.Position, Yaw = car.Yaw, S = TankRide.Course.Nearest(car.Position) });
            }
        }

        // Only one a raid: it lies in the poppies afterwards.
        public bool Begin()
        {
            if (used)
                return false;
            used = Running = true;
            t = s = push = nextEngine = nextMines = 0f;
            var found = new List<Transform>();
            ForestModels.InScene("Anim_Arm", Vector3.zero, CheckpointPlan.HalfX * 2f, found);
            foreach (Transform arm in found)
            {
                Renderer look = arm.GetComponentInChildren<Renderer>();
                if (look == null)
                    continue;
                float along = TankRide.Course.Nearest(look.bounds.center);
                Vector3 d = TankRide.Course.Point(along) - look.bounds.ClosestPoint(TankRide.Course.Point(along));
                d.y = 0f;
                if (d.magnitude < TankRide.HalfWidth)
                    arms.Add(new Arm { Part = arm, S = along });
            }
            CheckpointSounds.PlayFlat(CheckpointSounds.TankWake, 0.9f, 0.7f);
            return true;
        }

        public void Tick(float dt, CheckpointLanding landing, EventLoot loot)
        {
            if (!Running)
            {
                if (used)
                    Rest(dt);
                return;
            }
            t += dt;
            StreetCourse course = TankRide.Course;
            lane.Show(s + TankRide.HalfLength * 0.6f, s + TankRide.HalfLength + LaneAhead);
            if (Time.time >= nextEngine)
            {
                nextEngine = Time.time + EngineEvery;
                CheckpointSounds.Play(CheckpointSounds.TankRun, tank.position, 1f, 0.75f);
            }
            if (t < TankRide.WarnSeconds)
            {
                // coughs, shakes and smokes
                float awake = Mathf.Clamp01(t / TankRide.WarnSeconds);
                tank.rotation = Quaternion.Euler(Mathf.Sin(t * 31f) * 0.5f * awake, OldTownModels.YawTo(course.Way(0.5f)), Mathf.Sin(t * 23f) * 0.7f * awake);
                Smoke(course.Point(0f), course.Way(0.5f), 0.4f);
                return;
            }

            // from here on it hits instead of standing in the way
            if (block != null)
            {
                Object.Destroy(block.gameObject);
                block = null;
            }
            Vector3 at = course.Point(s);
            BorderGate gate = BorderGate.Current;
            if (gate != null && !gate.Broken && TankRide.AtGate(at.x))
            {
                // a shut gate holds it for a moment: it leans against it until it gives way
                if (gate.Shut && push < TankRide.PushSeconds)
                {
                    push += dt;
                    CombatFx.Shake(0.12f * QuarryModels.Near(at, 24f));
                    return;
                }
                if (gate.Shut)
                {
                    CheckpointSounds.Play(CheckpointSounds.GateBreak, at);
                    QuarryPuffs.Cloud(at + course.Way(s) * TankRide.HalfLength + Vector3.up, 2.5f, CheckpointModels.Dust, 4, 3f);
                }
                // also one that hangs open: an alarm must not drop it on the tank
                gate.Ram();
            }

            s = TankRide.Next(s, course.Length, dt);
            at = course.Point(s);
            Vector3 way = course.Way(Mathf.Clamp(s, 0.5f, course.Length - 0.5f));
            tank.SetPositionAndRotation(at, Quaternion.Euler(Mathf.Sin(t * 9f) * 0.7f, OldTownModels.YawTo(way), Mathf.Sin(t * 7f) * 0.9f));
            CombatFx.Shake(0.14f * QuarryModels.Near(at, 18f));
            Smoke(at, way, 0.2f);
            roller.Hit(at, way);
            Crush(at);
            if (Time.time >= nextMines && at.x > CheckpointPlan.WallEast)
            {
                nextMines = Time.time + MinesEvery;
                BorderMines.TriggerAround(at + way * TankRide.HalfLength, MinesWithin);
            }
            if (s >= course.Length)
                Halt(at, way, landing, loot);
        }

        void Smoke(Vector3 at, Vector3 way, float every)
        {
            if (Time.time < nextDust)
                return;
            nextDust = Time.time + every;
            QuarryPuffs.Burst(at - way * TankRide.HalfLength + Vector3.up * 0.6f, 1.2f, QuarryPuffs.Smoke, 1, 1.4f);
        }

        void Crush(Vector3 at)
        {
            foreach (Car car in cars)
                if (!car.Flat && car.S < s + TankRide.HalfLength + CarHalf)
                    Flatten(car);
            foreach (Arm arm in arms)
                if (!arm.Broken && arm.S < s + TankRide.HalfLength)
                {
                    arm.Broken = true;
                    if (arm.Part == null)
                        continue;
                    CombatFx.Shatter(arm.Part.position + Vector3.up * 0.5f, DestructibleKind.Wood, Color.white, 1f);
                    arm.Part.gameObject.SetActive(false);
                }
        }

        void Flatten(Car car)
        {
            car.Flat = true;
            if (car.Body == null)
                return;
            Transform flat = CheckpointModels.Make(CheckpointContent.FlatCar, parent, car.At, car.Yaw);
            foreach (Collider c in car.Body.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            foreach (UnityEngine.AI.NavMeshObstacle o in car.Body.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true))
                o.enabled = false;
            if (flat != null)
                car.Body.gameObject.SetActive(false);
            else
                car.Body.localScale = Vector3.Scale(car.Body.localScale, new Vector3(1.12f, FlatHeight, 1.05f));
            QuarryPuffs.Burst(car.At, 1.8f, CheckpointModels.Dust, 5, 1.6f);
            CombatFx.Shatter(car.At + Vector3.up * 0.7f, DestructibleKind.Wood, CheckpointModels.Steel, 1.4f);
            CombatFx.Shake(0.3f * QuarryModels.Near(car.At, 26f));
            CheckpointSounds.Play(CheckpointSounds.TankCrush, car.At, 0.8f, 1.2f);
        }

        void Halt(Vector3 at, Vector3 way, CheckpointLanding landing, EventLoot loot)
        {
            Running = false;
            lane.Hide();
            tank.rotation = Quaternion.Euler(0f, OldTownModels.YawTo(way), 3f);
            CheckpointSounds.Play(CheckpointSounds.TankStop, at);
            QuarryPuffs.Cloud(at + Vector3.up * 1.5f, 1.8f, QuarryPuffs.Smoke, 4, 5f);
            // what the crew left behind, thrown out at the back and to the side the camera sees
            Vector3 right = new Vector3(way.z, 0f, -way.x);
            string[] load = { EventLoot.Weapons, EventLoot.Crate, EventLoot.Crate };
            Vector3[] to = { at - way * (TankRide.HalfLength + 1.8f), at - way * 1.6f + right * 3.6f, at + way * 1f + right * 3.6f };
            for (int i = 0; i < load.Length; i++)
            {
                Vector3 ground = landing.Find(to[i], 0.6f);
                loot.Make(load[i], ground, Quaternion.Euler(0f, 165f + i * 33f, 0f), null);
                CombatFx.Sparkle(ground + Vector3.up * 0.6f);
            }
        }

        void Rest(float dt)
        {
            if (hatch != null && opened < 1f)
            {
                opened = Mathf.MoveTowards(opened, 1f, dt / HatchSeconds);
                hatch.localRotation = hatchShut * Quaternion.Euler(-105f * Mathf.SmoothStep(0f, 1f, opened), 0f, 0f);
            }
            // whoever stands where it stopped walks out first
            if (solid || !QuarryModels.Clear(tank.position, TankRide.HalfLength + 0.8f))
                return;
            solid = true;
            Stand(tank.position, tank.eulerAngles.y);
        }

        void Stand(Vector3 at, float yaw)
        {
            block = QuarryModels.Empty("Tank Block", parent, at, yaw);
            var size = new Vector3(Wide, Tall, TankRide.HalfLength * 2f - 0.2f);
            var box = block.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * (Tall * 0.5f);
            box.size = size;
            QuarryModels.Block(block, box.center, size);
        }

        public void Stop() => lane.Hide();

        public void Destroy() => lane.Destroy();
    }
}
