using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // One piece of rolling stock: the model (or boxes of its size), colliders, wheels, and what rides on it.
    // All of them stand along x, so a place on a wagon is simply a difference in x and z (TrainRide).
    public sealed class DepotCar
    {
        public string Model;
        public Transform Root;
        public float HalfLength;
        // the floor of the wagon can be walked on
        public bool Deck;
        public Transform Turret;
        public NavMeshObstacle Obstacle;
        // how far it moved this frame, and the speed its timetable says (m/s along x, with sign)
        public Vector3 Step;
        public float Speed;
        // the riders of this wagon leave with it at the edge (guards nobody met)
        public bool KeepsCrew;
        // things that lie on it and drive along
        public readonly List<Transform> Cargo = new List<Transform>();

        internal Renderer[] Roof = new Renderer[0];
        internal Transform[] Wheels = new Transform[0];
        internal float WheelRadius = 0.7f;
        internal Transform Rods;
        internal Vector3 RodsAt;
        bool roofOpen;
        float turned;

        public Vector3 Position => Root.position;
        public bool OnMap => Root != null && Root.gameObject.activeSelf;

        // Moves it and turns the wheels. speed: along x, as planned, so a slow frame does not read as a stop.
        public void MoveTo(Vector3 position, float speed)
        {
            Step = OnMap ? position - Root.position : Vector3.zero;
            // the clock jumped (cheats): nobody is thrown across the map
            if (Step.sqrMagnitude > 9f)
                Step = Vector3.zero;
            Speed = speed;
            Root.position = position;
            if (Wheels.Length == 0 || Step.x == 0f)
                return;
            float turn = Vector3.Dot(Step, Root.forward) / WheelRadius;
            for (int i = 0; i < Wheels.Length; i++)
                Wheels[i].Rotate(Root.right, turn * Mathf.Rad2Deg, Space.World);
            if (Rods == null)
                return;
            // a rod does not turn, it goes round with the cranks; at rest it is at the lowest point
            turned = Mathf.Repeat(turned + turn, Mathf.PI * 2f);
            Rods.position = Root.TransformPoint(RodsAt + new Vector3(0f, DepotStock.Crank * (1f - Mathf.Cos(turned)), -DepotStock.Crank * Mathf.Sin(turned)));
        }

        public void Still()
        {
            Step = Vector3.zero;
            Speed = 0f;
        }

        public void OpenRoof(bool open)
        {
            if (roofOpen == open)
                return;
            roofOpen = open;
            foreach (Renderer r in Roof)
                if (r != null)
                    r.enabled = !open;
        }

        public void Block(bool on)
        {
            if (Obstacle != null && Obstacle.enabled != on)
                Obstacle.enabled = on;
        }
    }

    // Makes the cars and keeps them for the next train, so nothing is built any more once each kind was here.
    public sealed class DepotStock
    {
        // the rods go round in a circle of this radius
        public const float Crank = 0.3f;

        readonly Transform home;
        readonly DepotContent content;
        readonly Dictionary<string, Stack<DepotCar>> free = new Dictionary<string, Stack<DepotCar>>();

        public DepotStock(Transform parent)
        {
            home = parent;
            content = DepotContent.Load();
        }

        public GameObject Prefab(string model) => content != null ? content.Get(model) : null;

        public static float LengthOf(string model)
        {
            switch (model)
            {
                case DepotContent.Express:
                case DepotContent.ExpressCoach: return 16f;
                case DepotContent.FreightLoco:
                case DepotContent.Loco415:
                case DepotContent.ArmoredLoco: return 12f;
                case DepotContent.Coach415:
                case DepotContent.GhostCoach: return 14f;
                case DepotContent.Shunter: return ShuntYard.LocoLength;
                case DepotContent.Rolling: return 6f;
                default: return 10f;
            }
        }

        public static bool HasDeck(string model) => model == DepotContent.Flat || model == DepotContent.Gondola || model == DepotContent.Coach415 ||
                                                    model == DepotContent.GhostCoach || model == DepotContent.ArmoredVault || model == DepotContent.ArmoredGun;

        static bool IsCoach(string model) => model == DepotContent.Coach415 || model == DepotContent.GhostCoach;

        // Makes sure there are this many without using them.
        public void Prepare(string model, int count)
        {
            Stack<DepotCar> pool = PoolOf(model);
            while (pool.Count < count)
                pool.Push(Make(model));
        }

        public DepotCar Take(string model)
        {
            Prepare(model, 1);
            return PoolOf(model).Pop();
        }

        public void Return(DepotCar car)
        {
            if (car == null || car.Root == null)
                return;
            foreach (Transform thing in car.Cargo)
                if (thing != null && thing.parent == car.Root)
                    Object.Destroy(thing.gameObject);
            car.Cargo.Clear();
            car.Still();
            car.KeepsCrew = false;
            car.OpenRoof(false);
            car.Block(false);
            car.Root.gameObject.SetActive(false);
            PoolOf(car.Model).Push(car);
        }

        Stack<DepotCar> PoolOf(string model)
        {
            if (!free.TryGetValue(model, out Stack<DepotCar> pool))
                free[model] = pool = new Stack<DepotCar>();
            return pool;
        }

        DepotCar Make(string model)
        {
            Transform root = new GameObject(model).transform;
            root.SetParent(home, false);
            GameObject prefab = Prefab(model);
            if (prefab != null)
                // the root of an import carries the turn from Blender's axes, only its place is ours
                Object.Instantiate(prefab, root).transform.localPosition = Vector3.zero;
            else
                StandIn(root, model);
            DepotCar car = Adopt(root, model);
            root.gameObject.SetActive(false);
            return car;
        }

        // Makes a car out of what is there: a fresh model, or a wagon the scene builder placed.
        public static DepotCar Adopt(Transform root, string model)
        {
            float length = LengthOf(model);
            var car = new DepotCar { Model = model, Root = root, HalfLength = length * 0.5f, Deck = HasDeck(model) };
            if (!root.TryGetComponent(out Rigidbody body))
                body = root.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            bool solid = false;
            var roof = new List<Renderer>();
            var wheels = new List<Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                string name = t.name;
                if (Is(name, "COL_"))
                {
                    if (t.TryGetComponent(out Renderer shell))
                        shell.enabled = false;
                    if (t.GetComponent<Collider>() == null && t.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                    {
                        var box = t.gameObject.AddComponent<BoxCollider>();
                        box.center = filter.sharedMesh.bounds.center;
                        box.size = filter.sharedMesh.bounds.size;
                    }
                }
                else if (Is(name, "Anim_Wheels"))
                {
                    wheels.Add(t);
                    // they stand on the rail, so the axle is as high as the wheel is big
                    car.WheelRadius = Mathf.Max(0.2f, root.InverseTransformPoint(t.position).y);
                }
                else if (Is(name, "Anim_Rods"))
                {
                    car.Rods = t;
                    car.RodsAt = root.InverseTransformPoint(t.position);
                }
                else if (Is(name, "Anim_Turret"))
                    car.Turret = t;
                else if (Is(name, "Deco_Roof"))
                    foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                        if (!roof.Contains(r))
                            roof.Add(r);
                solid |= t.GetComponent<Collider>() != null;
            }
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                r.renderingLayerMask |= NightFill.FillLayer;
            car.Roof = roof.ToArray();
            car.Wheels = wheels.ToArray();
            if (!solid)
                Solid(root, model, length);

            // enemies walk around it while it stands
            if (!root.TryGetComponent(out car.Obstacle))
                car.Obstacle = root.gameObject.AddComponent<NavMeshObstacle>();
            car.Obstacle.shape = NavMeshObstacleShape.Box;
            car.Obstacle.center = new Vector3(0f, 1f, 0f);
            car.Obstacle.size = new Vector3(DepotPlan.TrainWidth + 0.1f, 2f, length);
            car.Obstacle.carving = true;
            car.Obstacle.enabled = false;
            return car;
        }

        // A place the model names (Point_...), in the world; without it the given one, in the space of the car.
        public static Vector3 PointOf(DepotCar car, string point, Vector3 otherwise)
        {
            Transform at = HazardParts.Find(car.Root, point);
            return at != null ? at.position : car.Root.TransformPoint(otherwise);
        }

        static bool Is(string name, string prefix) => name.StartsWith(prefix, System.StringComparison.Ordinal);

        // ---------- without a model ----------

        static void Solid(Transform root, string model, float length)
        {
            if (!HasDeck(model))
            {
                Collide(root, new Vector3(0f, 1.9f, 0f), new Vector3(3f, 3.8f, length));
                return;
            }
            Collide(root, new Vector3(0f, 0.5f, 0f), new Vector3(3f, 1f, length));
            float height = WallHeight(model);
            foreach (Vector4 wall in Walls(model, length))
                Collide(root, new Vector3(wall.x, 1f + height * 0.5f, wall.y), new Vector3(wall.z, height, wall.w));
        }

        static float WallHeight(string model) => model == DepotContent.Gondola ? 1f : 1.1f;

        // x, z, width and depth of the walls on a wagon floor, with the openings of the contract.
        static List<Vector4> Walls(string model, float length)
        {
            var walls = new List<Vector4>();
            if (model == DepotContent.Flat)
                return walls;
            float end = length * 0.5f - 0.1f;
            walls.Add(new Vector4(0f, end, 3f, 0.2f));
            walls.Add(new Vector4(0f, -end, 3f, 0.2f));
            if (IsCoach(model))
            {
                // two doors on both long sides, seats along the walls
                foreach (float x in new[] { -1.11f, 1.11f })
                {
                    walls.Add(new Vector4(x, 0f, 0.68f, 5.6f));
                    walls.Add(new Vector4(x, 5.55f, 0.68f, 2.3f));
                    walls.Add(new Vector4(x, -5.55f, 0.68f, 2.3f));
                }
                return walls;
            }
            if (model == DepotContent.ArmoredGun)
            {
                // the tower in the middle, room for the crew at both ends
                walls.Add(new Vector4(0f, 0f, 2.4f, 2.4f));
                return walls;
            }
            // open for 4 m towards -x
            walls.Add(new Vector4(1.4f, 0f, 0.2f, length));
            walls.Add(new Vector4(-1.4f, 3.5f, 0.2f, 3f));
            walls.Add(new Vector4(-1.4f, -3.5f, 0.2f, 3f));
            return walls;
        }

        static void Collide(Transform root, Vector3 centre, Vector3 size)
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        // Boxes of the right size, for a model that is not there yet.
        static void StandIn(Transform root, string model)
        {
            float length = LengthOf(model);
            Color paint = PaintOf(model);
            if (HasDeck(model))
            {
                float height = WallHeight(model);
                HazardParts.Box(root, "Frame", new Vector3(0f, 0.45f, 0f), new Vector3(2.5f, 0.7f, length), HazardParts.Dark);
                HazardParts.Box(root, "Floor", new Vector3(0f, 0.9f, 0f), new Vector3(3f, 0.2f, length), new Color(0.36f, 0.27f, 0.19f));
                foreach (Vector4 wall in Walls(model, length))
                    HazardParts.Box(root, "Wall", new Vector3(wall.x, 1f + height * 0.5f, wall.y), new Vector3(wall.z, height, wall.w), paint);
                if (model == DepotContent.ArmoredGun)
                    Turret(root);
                if (IsCoach(model))
                    HazardParts.Box(root, "Deco_Roof", new Vector3(0f, 3.5f, 0f), new Vector3(3.1f, 0.4f, length), paint);
                return;
            }

            HazardParts.Box(root, "Frame", new Vector3(0f, 0.6f, 0f), new Vector3(2.6f, 0.7f, length), HazardParts.Dark);
            HazardParts.Box(root, "Body", new Vector3(0f, 2.3f, 0f), new Vector3(3f, 2.8f, length - 0.1f), paint);
            if (model == DepotContent.Express || model == DepotContent.FreightLoco || model == DepotContent.Loco415 || model == DepotContent.ArmoredLoco || model == DepotContent.Shunter)
                HazardParts.Box(root, "Head Light", new Vector3(0f, 2.2f, length * 0.5f), new Vector3(0.6f, 0.6f, 0.12f), new Color(1f, 0.95f, 0.75f), true);
        }

        static void Turret(Transform root)
        {
            var turret = new GameObject("Anim_Turret").transform;
            turret.SetParent(root, false);
            turret.localPosition = new Vector3(0f, 2.1f, 0f);
            HazardParts.Box(turret, "Turret", new Vector3(0f, 0.4f, 0f), new Vector3(2f, 0.8f, 2f), HazardParts.Steel);
            HazardParts.Box(turret, "Barrel", new Vector3(0f, 0.4f, 1.8f), new Vector3(0.3f, 0.3f, 2f), HazardParts.Dark);
        }

        static Color PaintOf(string model)
        {
            switch (model)
            {
                case DepotContent.Express:
                case DepotContent.ExpressCoach: return new Color(0.42f, 0.13f, 0.19f);
                case DepotContent.FreightLoco:
                case DepotContent.BoxcarB:
                case DepotContent.Shunter: return new Color(0.12f, 0.29f, 0.24f);
                case DepotContent.Loco415:
                case DepotContent.Coach415: return new Color(0.85f, 0.8f, 0.67f);
                case DepotContent.GhostCoach: return HazardParts.Dark;
                case DepotContent.ArmoredLoco:
                case DepotContent.ArmoredGun:
                case DepotContent.ArmoredVault: return HazardParts.Steel;
                default: return new Color(0.49f, 0.29f, 0.22f);
            }
        }
    }
}
