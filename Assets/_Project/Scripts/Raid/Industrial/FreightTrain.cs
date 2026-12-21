using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The freight train on track 1. Five seconds of horn, closing barriers and a blinking track, then it comes in from
    // the tunnel in the south, stands for 75 s with two open wagons, sounds the horn again and backs out. It hits with a
    // box of its own and always throws the body off the track, so nobody gets stuck in it.
    [RequireComponent(typeof(HazardZone))]
    public sealed class FreightTrain : MonoBehaviour
    {
        public enum Stage { Away, HornIn, ComingIn, Standing, HornOut, Leaving }

        public const float HornSeconds = 5f, RunSeconds = 11f, StandSeconds = 75f;
        // where the wagons stop (z), as in the layout; the engine is in front of them, short of the crossing
        public const float EngineZ = -12f, WagonA = -30f, WagonB = -50f;
        const float HalfWidth = 1.5f, HalfCar = 6f;
        const float Way = 122f;
        // south of this the train is inside the tunnel
        const float TunnelZ = -113f;
        const float WagonFloor = 1f;

        HazardZone zone;
        Transform train;
        readonly Transform[] cars = new Transform[5];
        readonly float[] carZ = { EngineZ, WagonA, WagonB, -21f, -40f };
        readonly List<Health> hit = new List<Health>(8);
        NavMeshObstacle[] obstacles;
        Transform[] arms;
        Quaternion[] armsClosed;
        Vector3[] armAxes;
        Renderer[] lamps;
        float armOpen = 1f;
        float stageStart;
        float wayLeft = Way;
        float nextHorn;
        float trackX;
        bool built;

        public Stage Now { get; private set; } = Stage.Away;
        public event System.Action Arrived;
        public event System.Action Gone;

        public void Setup(IndustrialLayout.Hazard data) => GetComponent<HazardZone>().Setup(data);

        // Where the crate of an open wagon stands: at the door in the west, in reach from the ground.
        public Transform Wagon(int index)
        {
            Build();
            return cars[index == 0 ? 1 : 2];
        }

        public Vector3 CratePoint(int index) => Wagon(index).position + new Vector3(-HalfWidth + 0.65f, WagonFloor, 0f);

        // Starts one visit. False while the train is still here.
        public bool Run()
        {
            if (Now != Stage.Away)
                return false;
            Build();
            Enter(Stage.HornIn);
            return true;
        }

        void Awake() => zone = GetComponent<HazardZone>();

        void Start() => Build();

        void Build()
        {
            if (built)
                return;
            built = true;
            trackX = zone.Area.center.x;

            train = new GameObject("Train").transform;
            train.SetParent(transform, false);
            train.position = new Vector3(trackX, zone.GroundY, 0f);
            var body = train.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            obstacles = new NavMeshObstacle[cars.Length];
            for (int i = 0; i < cars.Length; i++)
            {
                bool flat = i >= 3;
                Transform car = new GameObject(i == 0 ? "Engine" : flat ? "Flat Car" : "Open Wagon").transform;
                car.SetParent(train, false);
                car.localPosition = new Vector3(0f, 0f, carZ[i]);
                cars[i] = car;

                Transform model = flat ? null : FindModel(i == 0 ? "Train_Loco" : "Train_Wagon_Open");
                if (model != null)
                    Fit(model, car);
                else if (i == 0)
                    BuildEngine(car);
                else if (flat)
                    BuildFlatCar(car, i == 3 ? 5.4f : 7.4f);
                else
                    BuildWagon(car);

                if (i == 0)
                    Collide(car, new Vector3(0f, 1.9f, 0f), new Vector3(3f, 3.8f, 12f));
                else if (flat)
                    Collide(car, new Vector3(0f, 0.6f, 0f), new Vector3(2.6f, 1.2f, i == 3 ? 6f : 8f));
                else
                {
                    Collide(car, new Vector3(0f, WagonFloor * 0.5f, 0f), new Vector3(3f, WagonFloor, 12f));
                    Collide(car, new Vector3(1.4f, 2f, 0f), new Vector3(0.2f, 2.2f, 12f));
                    Collide(car, new Vector3(0f, 2f, 5.9f), new Vector3(3f, 2.2f, 0.2f));
                    Collide(car, new Vector3(0f, 2f, -5.9f), new Vector3(3f, 2.2f, 0.2f));
                }

                // enemies walk around it while it stands
                var obstacle = car.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = new Vector3(0f, 1f, 0f);
                obstacle.size = new Vector3(3.2f, 2f, flat ? 8f : 12f);
                obstacle.carving = true;
                obstacle.enabled = false;
                obstacles[i] = obstacle;
            }

            BuildBarriers();
            Place();
        }

        // models the scene builder put on this track
        Transform FindModel(string prefix)
        {
            Transform model = HazardParts.InScene(prefix, new Vector3(trackX, zone.GroundY, -40f), 90f);
            if (model != null)
                HazardParts.DropColliders(model);
            return model;
        }

        // Puts a model onto a car: along the track, middle on the car, wheels on the ground.
        static void Fit(Transform model, Transform car)
        {
            model.gameObject.SetActive(true);
            model.SetParent(car, true);
            Bounds b = BoundsOf(model);
            if (b.size.x > b.size.z)
            {
                model.Rotate(0f, 90f, 0f, Space.World);
                b = BoundsOf(model);
            }
            model.position += new Vector3(car.position.x - b.center.x, car.position.y - b.min.y, car.position.z - b.center.z);
        }

        static Bounds BoundsOf(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(root.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers)
                b.Encapsulate(r.bounds);
            return b;
        }

        static void Collide(Transform car, Vector3 centre, Vector3 size)
        {
            var box = car.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        static void Wheels(Transform car, float half)
        {
            HazardParts.Box(car, "Frame", new Vector3(0f, 0.65f, 0f), new Vector3(2.5f, 0.35f, half * 2f), HazardParts.Dark);
            foreach (float z in new[] { -half + 1.3f, half - 1.3f })
                HazardParts.Box(car, "Bogie", new Vector3(0f, 0.32f, z), new Vector3(2.1f, 0.6f, 1.9f), HazardParts.Steel);
        }

        static void BuildEngine(Transform car)
        {
            Wheels(car, HalfCar);
            HazardParts.Box(car, "Hood", new Vector3(0f, 1.75f, 1.4f), new Vector3(2.2f, 1.9f, 8.8f), HazardParts.Red);
            HazardParts.Box(car, "Cab", new Vector3(0f, 2.3f, -4.1f), new Vector3(2.9f, 3f, 2.8f), HazardParts.Red);
            HazardParts.Box(car, "Cab Window", new Vector3(0f, 3f, -2.68f), new Vector3(2.4f, 0.7f, 0.06f), new Color(0.95f, 0.82f, 0.5f), true);
            HazardParts.Box(car, "Cab Roof", new Vector3(0f, 3.85f, -4.1f), new Vector3(3.1f, 0.14f, 3.1f), HazardParts.Dark);
            HazardParts.Box(car, "Stripe", new Vector3(0f, 1.1f, 5.9f), new Vector3(2.7f, 0.5f, 0.14f), HazardParts.Yellow);
            HazardParts.Box(car, "Stack", new Vector3(0f, 2.95f, 3.4f), new Vector3(0.5f, 0.6f, 0.9f), HazardParts.Dark);
            foreach (float x in new[] { -0.7f, 0.7f })
                HazardParts.Box(car, "Head Light", new Vector3(x, 1.9f, 5.84f), new Vector3(0.35f, 0.35f, 0.1f), new Color(1f, 0.95f, 0.75f), true);
            foreach (float z in new[] { -0.5f, 1f, 2.5f, 4f })
                HazardParts.Box(car, "Vent", new Vector3(0f, 1.8f, z), new Vector3(2.26f, 1f, 0.5f), HazardParts.Dark);
        }

        static void BuildWagon(Transform car)
        {
            Wheels(car, HalfCar);
            HazardParts.Box(car, "Floor", new Vector3(0f, WagonFloor - 0.08f, 0f), new Vector3(3f, 0.16f, 12f), HazardParts.Steel);
            HazardParts.Box(car, "Back", new Vector3(1.42f, 2.1f, 0f), new Vector3(0.12f, 2.2f, 12f), HazardParts.Rust);
            HazardParts.Box(car, "End N", new Vector3(0f, 2.1f, 5.94f), new Vector3(3f, 2.2f, 0.12f), HazardParts.Rust);
            HazardParts.Box(car, "End S", new Vector3(0f, 2.1f, -5.94f), new Vector3(3f, 2.2f, 0.12f), HazardParts.Rust);
            // the west side is open around the door
            HazardParts.Box(car, "Side N", new Vector3(-1.42f, 1.7f, 4.2f), new Vector3(0.12f, 1.4f, 3.5f), HazardParts.Rust);
            HazardParts.Box(car, "Side S", new Vector3(-1.42f, 1.7f, -4.2f), new Vector3(0.12f, 1.4f, 3.5f), HazardParts.Rust);
            HazardParts.Box(car, "Sill", new Vector3(-1.48f, 1f, 0f), new Vector3(0.1f, 0.18f, 4.8f), HazardParts.Yellow, true);
            for (int i = -2; i <= 2; i++)
                HazardParts.Box(car, "Rib", new Vector3(1.52f, 2.1f, i * 2.6f), new Vector3(0.12f, 2.2f, 0.16f), HazardParts.Dark);
        }

        static void BuildFlatCar(Transform car, float length)
        {
            Wheels(car, length * 0.5f);
            HazardParts.Box(car, "Deck", new Vector3(0f, 0.92f, 0f), new Vector3(2.7f, 0.14f, length), HazardParts.Steel);
            HazardParts.Box(car, "Load", new Vector3(0f, 1.12f, 0f), new Vector3(1.5f, 0.3f, length - 1f), HazardParts.Rust);
            HazardParts.Box(car, "Coupler", new Vector3(0f, 0.62f, 0f), new Vector3(0.24f, 0.2f, length + 1.4f), HazardParts.Dark);
        }

        void BuildBarriers()
        {
            var found = new List<Transform>();
            HazardParts.AllInScene("Crossing_Barrier", found);
            if (found.Count == 0)
            {
                foreach (float z in new[] { -58f, 0f })
                {
                    found.Add(MakeBarrier(new Vector3(trackX - 4.2f, zone.GroundY, z - 4.6f), -90f));
                    found.Add(MakeBarrier(new Vector3(trackX + 4.2f, zone.GroundY, z + 4.6f), 90f));
                }
            }

            arms = new Transform[found.Count];
            armsClosed = new Quaternion[found.Count];
            armAxes = new Vector3[found.Count];
            lamps = new Renderer[found.Count];
            for (int i = 0; i < found.Count; i++)
            {
                Transform post = found[i];
                // a raised arm must not stop anybody, and a closed one must not lock the player in with the train
                HazardParts.DropColliders(post);
                Transform arm = HazardParts.Find(post, "Anim_Arm");
                arms[i] = arm;
                if (arm == null)
                    continue;
                armsClosed[i] = arm.rotation;
                // the free end goes up, whichever side of the pivot it is on
                bool right = Vector3.Dot(BoundsOf(arm).center - arm.position, post.right) >= 0f;
                armAxes[i] = right ? post.forward : -post.forward;
                lamps[i] = HazardParts.Box(transform, "Barrier Lamp", Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), new Color(1f, 0.12f, 0.08f), true);
                lamps[i].transform.position = post.position + Vector3.up * 1.65f;
                lamps[i].enabled = false;
            }
            PlaceArms();
        }

        Transform MakeBarrier(Vector3 at, float yaw)
        {
            var post = new GameObject("Barrier").transform;
            post.SetParent(transform, false);
            post.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            HazardParts.Box(post, "Post", new Vector3(0f, 0.75f, 0f), new Vector3(0.4f, 1.5f, 0.4f), HazardParts.Dark);
            var arm = new GameObject("Anim_Arm").transform;
            arm.SetParent(post, false);
            arm.localPosition = new Vector3(0f, 1.05f, 0f);
            for (int i = 0; i < 6; i++)
                HazardParts.Box(arm, "Stripe", new Vector3(0.38f + i * 0.76f, 0f, 0f), new Vector3(0.76f, 0.14f, 0.1f), i % 2 == 0 ? HazardParts.Red : Color.white);
            return post;
        }

        // ---------- running ----------

        void Enter(Stage stage)
        {
            Now = stage;
            stageStart = Time.time;
            hit.Clear();
            switch (stage)
            {
                case Stage.HornIn:
                case Stage.HornOut:
                    zone.Trigger(HornSeconds, RunSeconds);
                    nextHorn = Time.time;
                    break;
                case Stage.ComingIn:
                case Stage.Leaving:
                    NoiseBus.Emit(transform.position, 40f);
                    break;
                case Stage.Standing:
                    Audio.Sfx.Play("train_brake", cars[1].position);
                    Arrived?.Invoke();
                    break;
                case Stage.Away:
                    Gone?.Invoke();
                    break;
            }
            foreach (NavMeshObstacle obstacle in obstacles)
                obstacle.enabled = stage == Stage.Standing || stage == Stage.HornOut;
        }

        void Update()
        {
            bool warned = Now != Stage.Away && Now != Stage.Standing;
            TickBarriers(warned);
            if (Now == Stage.Away)
                return;
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running)
                return;

            float time = Time.time - stageStart;
            switch (Now)
            {
                case Stage.HornIn:
                case Stage.HornOut:
                    if (Time.time >= nextHorn)
                    {
                        nextHorn = Time.time + 1.7f;
                        Audio.Sfx.PlayFlat("train_horn", 0.8f);
                    }
                    if (time >= HornSeconds)
                        Enter(Now == Stage.HornIn ? Stage.ComingIn : Stage.Leaving);
                    break;
                case Stage.ComingIn:
                    wayLeft = HazardMath.TrainWayLeft(time, RunSeconds, Way);
                    Place();
                    Sweep(manager, true);
                    if (time >= RunSeconds)
                        Enter(Stage.Standing);
                    break;
                case Stage.Standing:
                    if (time >= StandSeconds)
                        Enter(Stage.HornOut);
                    break;
                case Stage.Leaving:
                    // the same way backwards: slow at first, then faster
                    wayLeft = HazardMath.TrainWayLeft(RunSeconds - time, RunSeconds, Way);
                    Place();
                    Sweep(manager, false);
                    if (time >= RunSeconds)
                        Enter(Stage.Away);
                    break;
            }
        }

        void Place()
        {
            train.position = new Vector3(trackX, zone.GroundY, -wayLeft);
            for (int i = 0; i < cars.Length; i++)
            {
                bool outside = Now != Stage.Away && cars[i].position.z > TunnelZ;
                if (cars[i].gameObject.activeSelf != outside)
                    cars[i].gameObject.SetActive(outside);
            }
        }

        void Sweep(RaidManager manager, bool north)
        {
            float nose = cars[0].position.z + HalfCar, tail = cars[2].position.z - HalfCar;
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead)
                    continue;
                Vector3 p = body.transform.position;
                if (Mathf.Abs(p.x - trackX) > HalfWidth + 0.45f || p.z > nose + 0.5f || p.z < tail - 0.5f || !World.Storeys.Same(zone.GroundY + 1.1f, p.y))
                    continue;
                // in the tunnel there is no train yet
                if (p.z < TunnelZ)
                    continue;

                ThrowOff(body);
                if (hit.Contains(body))
                    continue;
                hit.Add(body);
                zone.Strike(body, zone.Spec.Blow);
                if (body == manager.Player)
                    CombatFx.Shake(0.8f);
            }
        }

        // Next to the track, on the side the body is on if there is room, and a push away from it.
        void ThrowOff(Health body)
        {
            if (!body.TryGetComponent(out CharacterController controller))
                return;
            Vector3 p = body.transform.position;
            float side = p.x < trackX ? -1f : 1f;
            Vector3 beside = Beside(p, side);
            if (Blocked(beside, controller) && !Blocked(Beside(p, -side), controller))
            {
                side = -side;
                beside = Beside(p, side);
            }
            controller.enabled = false;
            body.transform.position = beside;
            controller.enabled = true;
            KnockbackReceiver.Throw(body.gameObject, Vector3.right * side * 9f);
        }

        Vector3 Beside(Vector3 p, float side) => new Vector3(trackX + side * (HalfWidth + 0.85f), p.y + 0.05f, p.z);

        static bool Blocked(Vector3 at, CharacterController controller) =>
            Physics.CheckSphere(at + Vector3.up * 0.1f, 0.35f, ~0, QueryTriggerInteraction.Ignore);

        void TickBarriers(bool closed)
        {
            float target = closed ? 0f : 1f;
            if (!Mathf.Approximately(armOpen, target))
            {
                armOpen = Mathf.MoveTowards(armOpen, target, Time.deltaTime / 1.6f);
                PlaceArms();
            }
            bool lit = closed && Mathf.Repeat(Time.time, 0.7f) < 0.35f;
            for (int i = 0; i < lamps.Length; i++)
                if (lamps[i] != null && lamps[i].enabled != lit)
                    lamps[i].enabled = lit;
        }

        void PlaceArms()
        {
            for (int i = 0; i < arms.Length; i++)
                if (arms[i] != null)
                    arms[i].rotation = Quaternion.AngleAxis(82f * armOpen, armAxes[i]) * armsClosed[i];
        }
    }
}
