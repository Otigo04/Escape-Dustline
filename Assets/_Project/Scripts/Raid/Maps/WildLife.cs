using System.Collections.Generic;
using System.Threading.Tasks;
using Dustline.Enemies;
using Dustline.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The animals of a raid map: cats, dogs, rats and hens roam around their home, crows and pigeons peck and lift off when
    // the player comes close. Where they live comes from the map's dressing (Life). They keep to the NavMesh, and as it knows
    // neither shut doors, crates and things of this raid nor the small dressing without a collider (AnimalGround), every place
    // and every step is checked with the width of their body, against the other animals too. They make way for the player. No
    // sounds, no effect on the fight. Only what the camera sees moves.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class WildLife : MonoBehaviour
    {
        // Spots: a map without animals in its scene, MapLife says who lives where
        public enum Map { Suburbs, Valeria, Spots }

        [SerializeField] Map map;
        [SerializeField] GameObject catModel;
        [SerializeField] GameObject dogModel;
        [SerializeField] GameObject crowModel;
        [SerializeField] GameObject henModel;

        const float ScreenMargin = -0.25f;
        const float CatSpeed = 0.9f, DogSpeed = 1.5f, RatSpeed = 2.4f, HenSpeed = 0.6f;

        const int MostCorners = 12;
        // closer than this they run from the player
        const float Shy = 1.9f, HurryFactor = 2.4f;
        const float WalkReach = 24f, RunReach = 38f;
        // how wide they are (half of it); less than the NavMesh keeps from every wall, so a way along one stays free
        const float DogBody = 0.32f, CatBody = 0.22f, RatBody = 0.12f, HenBody = 0.2f, BirdBody = 0.16f;
        // the body is felt this high above the ground, over a kerb and a door sill
        const float Belly = 0.14f;
        // around a place that is taken it looks for another one this far
        const float Nearby = 3.2f;
        static readonly string[] legNames = { "Anim_Leg_FL", "Anim_Leg_FR", "Anim_Leg_BL", "Anim_Leg_BR" };

        sealed class Walker
        {
            public Transform Body;
            // the turn the FBX root brings along (Blender axes)
            public Quaternion Model;
            public Vector3 Home, At;
            // the way to the next place: Corner is the one it walks to, Count of them are used
            public readonly Vector3[] Corners = new Vector3[MostCorners];
            public int Corner, Count;
            public float Speed, Radius, Size, WaitUntil, NextFlight, Yaw, Now, Phase, Height;
            public bool Hurries;
            public int Seed, Step;
            // hips (Anim_Leg_FL, FR, BL, BR) and tail with their rest pose
            public readonly Transform[] Legs = new Transform[AnimalGait.Legs];
            public readonly Quaternion[] LegRest = new Quaternion[AnimalGait.Legs];
            public Transform Tail;
            public Quaternion TailRest;
            public float LegLength, Reach;
        }

        sealed class Crow
        {
            public Transform Body, WingL, WingR;
            public Vector3 Perch;
            public float Yaw;
            public float AwayUntil;
            public bool Flying;
            public Vector3 FlyDirection;
        }

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Crow> crows = new List<Crow>();
        // crows sit in threes (pigeons too): now and then a whole group lifts without the player
        readonly List<List<Crow>> flocks = new List<List<Crow>>();
        float nextFlock;
        Transform player;
        Camera cam;
        NavMeshPath path;
        readonly RaycastHit[] felt = new RaycastHit[8];
        readonly Collider[] touched = new Collider[8];

        List<LifeSpot> given;
        // what stands around without a collider: worked out beside the main thread, the animals come when it is there. The
        // same in every raid on a map.
        static readonly Dictionary<string, AnimalGround> grounds = new Dictionary<string, AnimalGround>();
        Task<AnimalGround> work;
        AnimalGround ground;

        // Before Start, for a map that has no animals of its own.
        public void Setup(LifeContent content, List<LifeSpot> spots)
        {
            map = Map.Spots;
            given = spots;
            catModel = content.cat;
            dogModel = content.dog;
            crowModel = content.crow;
            henModel = content.hen;
        }

        void Start()
        {
            cam = Camera.main;
            path = new NavMeshPath();
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            RaidMap raid = RaidMaps.ForScene(gameObject.scene.name);
            string id = raid != null ? raid.Id : map == Map.Valeria ? "valeria" : map == Map.Suburbs ? "suburbs" : "";
            if (!grounds.TryGetValue(id, out ground))
                work = Task.Run(() => AnimalGround.Of(id));
            else
                Settle();
            mapId = id;
        }

        string mapId;

        // Once the plan of the small things is there. Without one (an error in it) they still keep off everything solid.
        bool Ready()
        {
            if (work == null)
                return true;
            if (!work.IsCompleted)
                return false;
            if (work.IsFaulted)
                Debug.LogException(work.Exception);
            ground = work.IsFaulted ? new AnimalGround() : work.Result;
            work = null;
            grounds[mapId] = ground;
            Settle();
            return true;
        }

        void Settle()
        {
            foreach (LifeSpot spot in given ?? (map == Map.Valeria ? ValeriaDressing.Life() : SuburbsDressing.Life()))
            {
                switch (spot.Kind)
                {
                    case "Cat": AddWalker(catModel, spot.Position, CatSpeed, 4f, CatBody); break;
                    case "Dog": AddWalker(dogModel, spot.Position, DogSpeed, 7f, DogBody); break;
                    case "Crow":
                        flocks.Add(new List<Crow>());
                        for (int i = 0; i < 3; i++)
                            AddCrow(spot.Position + new Vector3(i * 0.7f - 0.7f, 0f, (i % 2) * 0.6f), 1f);
                        break;
                    case "Pigeon":
                        flocks.Add(new List<Crow>());
                        for (int i = 0; i < 3; i++)
                            AddCrow(spot.Position + new Vector3((i % 2) * 0.8f - 0.4f, 0f, (i / 2) * 0.7f - 0.35f), 0.72f);
                        break;
                    case "Rat":
                        AddWalker(catModel, spot.Position, RatSpeed, 3f, RatBody, 0.38f, new Color(0.42f, 0.38f, 0.36f));
                        break;
                    case "Hen":
                        for (int i = 0; i < 4; i++)
                            AddWalker(henModel, spot.Position + new Vector3((i % 2) * 0.9f - 0.45f, 0f, (i / 2) * 0.9f - 0.45f), HenSpeed, 2.2f, HenBody);
                        break;
                }
            }
        }

        void Update()
        {
            if (!Ready())
                return;
            if (cam == null)
                cam = Camera.main;
            float time = Time.time, dt = Time.deltaTime;
            foreach (Walker w in walkers)
                UpdateWalker(w, time, dt);
            foreach (Crow c in crows)
                UpdateCrow(c, time, dt);
            FlockEvent(time);
        }

        bool Seen(Vector3 position) => RangedEnemy.IsOnScreen(cam, position, ScreenMargin);

        void AddWalker(GameObject model, Vector3 home, float speed, float radius, float size, float scale = 1f, Color? tint = null)
        {
            // nobody starts in a crate, a bush or another animal: beside it, or not at all
            if (model == null || !Room(ref home, size, true))
                return;
            GameObject body = Instantiate(model, home, model.transform.rotation, transform);
            body.transform.localScale *= scale;
            if (scale < 1f)
                NoShadows(body);
            if (tint.HasValue)
                Tint(body, tint.Value);
            int seed = walkers.Count + 11;
            var w = new Walker
            {
                Body = body.transform, Model = model.transform.rotation, Home = home, At = home, Speed = speed, Radius = radius, Size = size, Seed = seed,
                Yaw = seed * 67f % 360f, WaitUntil = Time.time + seed % 5, Height = GroundAt(home)
            };
            for (int i = 0; i < legNames.Length; i++)
            {
                w.Legs[i] = FindDeep(body.transform, legNames[i]);
                if (w.Legs[i] == null)
                    continue;
                w.LegRest[i] = w.Legs[i].localRotation;
                w.LegLength = Mathf.Max(0.05f, w.Legs[i].position.y - home.y);
            }
            w.Tail = FindDeep(body.transform, "Anim_Tail");
            if (w.Tail != null)
                w.TailRest = w.Tail.localRotation;
            Pose(w, 0f);
            walkers.Add(w);
        }

        float GroundAt(Vector3 p)
        {
            if (map != Map.Spots)
                return map == Map.Suburbs ? SuburbsLayout.GroundHeight(p) : 0f;
            // the other maps have quays, terraces and platforms: what is really under it. Its own height when there is nothing
            int count = Physics.RaycastNonAlloc(p + Vector3.up * 0.7f, Vector3.down, felt, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (!(felt[i].collider is CharacterController) && felt[i].normal.y > 0.6f)
                    best = Mathf.Max(best, felt[i].point.y);
            return float.IsNegativeInfinity(best) ? p.y : best;
        }

        void AddCrow(Vector3 perch, float scale)
        {
            if (crowModel == null)
                return;
            // on the ground, not in something; up on a roof or a fence they sit where they were put
            if (Mathf.Abs(perch.y - GroundAt(perch)) < 0.3f && !Room(ref perch, BirdBody, false))
                return;
            float yaw = (perch.x * 37f + perch.z * 11f) % 360f;
            GameObject body = Instantiate(crowModel, perch, Quaternion.Euler(0f, yaw, 0f) * crowModel.transform.rotation, transform);
            body.transform.localScale *= scale;
            if (scale < 1f)
                NoShadows(body);
            var crow = new Crow
            {
                Body = body.transform, Perch = perch, Yaw = yaw,
                WingL = FindDeep(body.transform, "Wing_L"), WingR = FindDeep(body.transform, "Wing_R")
            };
            crows.Add(crow);
            if (flocks.Count > 0)
                flocks[flocks.Count - 1].Add(crow);
        }

        // small animals throw no shadow: half the draw calls, nobody sees the difference
        static void NoShadows(GameObject body)
        {
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // darker fur for the rats (they are small cats in the model), without a material copy
        static void Tint(GameObject body, Color tint)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", tint);
            foreach (Renderer r in body.GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(block);
        }

        // Every 20 to 45 s a group of birds on screen takes off by itself, as if something far off scared it.
        void FlockEvent(float time)
        {
            if (time < nextFlock)
                return;
            nextFlock = time + 20f + Mathf.Abs(Mathf.Sin(time * 12.9898f)) * 25f;
            if (flocks.Count == 0)
                return;
            int start = (int)(time * 7f) % flocks.Count;
            for (int i = 0; i < flocks.Count; i++)
            {
                List<Crow> flock = flocks[(start + i) % flocks.Count];
                if (flock.Count == 0 || flock[0].Flying || !Seen(flock[0].Perch))
                    continue;
                float angle = time * 3.7f;
                var away = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                foreach (Crow c in flock)
                    TakeOff(c, time, away, 6f);
                return;
            }
        }

        static void TakeOff(Crow c, float time, Vector3 away, float seconds)
        {
            c.Flying = true;
            c.AwayUntil = time + seconds;
            c.FlyDirection = (away.normalized + Vector3.up * 0.8f).normalized;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        void UpdateWalker(Walker w, float time, float dt)
        {
            if (!Seen(w.At))
                return;

            bool shy = player != null && !w.Hurries && Flat(player.position - w.At) < Shy * Shy;
            if (shy && w.Radius > 0f && time >= w.NextFlight)
            {
                w.NextFlight = time + 0.5f;
                w.Hurries = Flee(w);
            }
            if (w.Corner >= w.Count)
            {
                w.Hurries = false;
                w.Now = Mathf.MoveTowards(w.Now, 0f, w.Speed * 4f * dt);
                Pose(w, time);
                if (time < w.WaitUntil || w.Radius <= 0f)
                    return;
                w.Step++;
                FindWay(w, LifeMath.Wander(w.Home, w.Radius, w.Seed, w.Step));
                // pause before the next stroll
                w.WaitUntil = time + 1.5f + w.Step % 4;
                return;
            }

            Vector3 goal = w.Corners[w.Corner], before = w.At;
            bool last = w.Corner == w.Count - 1;
            AnimalGait.Walk(ref w.At, ref w.Yaw, ref w.Now, goal, w.Speed * (w.Hurries ? HurryFactor : 1f), w.Hurries ? 420f : 200f, dt);
            // a wide turn must not lead it into something: there it stops and turns on the spot until it looks along its way
            if (w.At != before && !MayStep(w, before))
            {
                w.At = before;
                w.Now = 0f;
                Vector3 ahead = goal - before;
                if (Mathf.Abs(Mathf.DeltaAngle(w.Yaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg)) < 4f)
                {
                    // and the way itself is blocked now, by a door or another animal: it goes somewhere else
                    w.Corner = w.Count = 0;
                    w.WaitUntil = time + 0.4f + w.Seed % 3 * 0.3f;
                }
            }
            float moved = Mathf.Sqrt(Flat(w.At - before));
            w.Reach = Mathf.Lerp(WalkReach, RunReach, Mathf.InverseLerp(w.Speed, w.Speed * HurryFactor, w.Now));
            w.Phase += moved * AnimalGait.StepsPerMeter(w.LegLength, w.Reach);
            if (Flat(goal - w.At) < (last ? 0.01f : 0.12f))
                w.Corner++;
            w.Height = Mathf.MoveTowards(w.Height, GroundAt(w.At), 0.9f * dt);
            // up and down a ramp the next look at the ground starts from here
            if (map == Map.Spots)
                w.At.y = w.Height;
            Pose(w, time);
        }

        static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;

        // the NavMesh lies a little above the ground
        static Vector3 OnMesh(Vector3 p) => NavMesh.SamplePosition(p, out NavMeshHit hit, 0.6f, NavMesh.AllAreas) ? hit.position : p;

        // Body and legs for this moment. Standing, the legs are straight and a dog's tail wags now and then.
        static void Pose(Walker w, float time)
        {
            float stride = w.Reach * Mathf.Clamp01(w.Now / (w.Speed * 0.5f));
            float dip = w.LegLength > 0f ? AnimalGait.Dip(w.Phase, w.LegLength, stride) : Mathf.Abs(Mathf.Sin(w.Phase * 6f)) * 0.03f;
            w.Body.SetPositionAndRotation(new Vector3(w.At.x, w.Height + dip, w.At.z), Quaternion.Euler(0f, w.Yaw, 0f) * w.Model);
            for (int i = 0; i < w.Legs.Length; i++)
                if (w.Legs[i] != null)
                    w.Legs[i].localRotation = w.LegRest[i] * Quaternion.AngleAxis(AnimalGait.Swing(i, w.Phase, stride), Vector3.right);
            if (w.Tail != null)
            {
                bool wags = Mathf.Sin(time * 0.6f + w.Seed) > 0.2f;
                w.Tail.localRotation = w.TailRest * Quaternion.AngleAxis(wags ? Mathf.Sin(time * 11f) * 24f : 0f, Vector3.forward);
            }
        }

        // Out of the player's way: straight away from him or to a side, still around its home if possible.
        bool Flee(Walker w)
        {
            Vector3 away = w.At - player.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Quaternion.Euler(0f, w.Yaw, 0f) * Vector3.forward;
            for (int i = 0; i < 5; i++)
                if (FindWay(w, w.At + Quaternion.Euler(0f, (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 50f, 0f) * away * 4f))
                    return true;
            return false;
        }

        // A way over the NavMesh that is no long detour and that nothing solid stands in: the NavMesh does not know shut
        // doors. False: it stays where it is and tries another place later.
        bool FindWay(Walker w, Vector3 to)
        {
            w.Corner = w.Count = 0;
            if (!NavMesh.SamplePosition(to, out NavMeshHit goal, 1f, NavMesh.AllAreas) || Occupied(w, goal.position)
                || !NavMesh.CalculatePath(OnMesh(w.At), goal.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            int count = path.GetCornersNonAlloc(w.Corners);
            if (count < 2 || count >= MostCorners)
                return false;
            float length = 0f;
            for (int i = 1; i < count; i++)
            {
                length += Vector3.Distance(w.Corners[i - 1], w.Corners[i]);
                if (length > w.Radius * 2f + 4f || Stands(w, w.Corners[i - 1], w.Corners[i]))
                    return false;
            }
            w.Corner = 1;
            w.Count = count;
            return true;
        }

        // Is something in the way of its body on this straight line? What it stands in already does not hold it back (a door
        // that swung over it, a crate that fell from the plane), or it would never get out.
        bool Stands(Walker w, Vector3 from, Vector3 to)
        {
            if (!ground.Blocked(from, w.Size) && ground.Blocked(from, to, w.Size))
                return true;
            from.y = GroundAt(from) + Belly + w.Size;
            to.y = GroundAt(to) + Belly + w.Size;
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.01f)
                return false;
            int count = Physics.SphereCastNonAlloc(from, w.Size, way / length, felt, length, ~0, QueryTriggerInteraction.Ignore);
            // more things than it can feel: a busy place, somewhere else then
            if (count == felt.Length)
                return true;
            for (int i = 0; i < count; i++)
                if (!(felt[i].collider is CharacterController) && felt[i].distance > 0f && felt[i].normal.y < 0.6f)
                    return true;
            return false;
        }

        // The step it just took: still on the NavMesh, in nothing and no closer to an animal it touches.
        bool MayStep(Walker w, Vector3 before)
        {
            if (NavMesh.Raycast(OnMesh(before), OnMesh(w.At), out NavMeshHit _, NavMesh.AllAreas))
                return false;
            foreach (Walker other in walkers)
            {
                if (other == w)
                    continue;
                float room = w.Size + other.Size, now = Flat(other.At - w.At);
                if (now < room * room && now < Flat(other.At - before))
                    return false;
            }
            return Clear(w.At, w.Size) || !Clear(before, w.Size);
        }

        // No collider and no piece of dressing where a body of this size stands. People do not count, they walk on.
        bool Clear(Vector3 at, float size)
        {
            if (ground.Blocked(at, size))
                return false;
            int count = Physics.OverlapSphereNonAlloc(new Vector3(at.x, GroundAt(at) + Belly + size, at.z), size, touched, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!(touched[i] is CharacterController))
                    return false;
            return true;
        }

        // Another animal is there, or on its way there.
        bool Occupied(Walker w, Vector3 at)
        {
            foreach (Walker other in walkers)
            {
                float room = w.Size + other.Size + 0.1f;
                if (other != w && (Flat(other.At - at) < room * room || other.Count > 0 && Flat(other.Corners[other.Count - 1] - at) < room * room))
                    return true;
            }
            return false;
        }

        // The nearest place beside at where a body of this size fits. walks: on the NavMesh.
        bool Room(ref Vector3 at, float size, bool walks)
        {
            const int Around = 10;
            for (int ring = 0; ring * 0.8f <= Nearby; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : Around); i++)
                {
                    Vector3 p = at + Quaternion.Euler(0f, i * 360f / Around + ring * 17f, 0f) * Vector3.forward * (ring * 0.8f);
                    if (walks)
                    {
                        if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 0.8f, NavMesh.AllAreas))
                            continue;
                        p = new Vector3(hit.position.x, at.y, hit.position.z);
                    }
                    if (!Clear(p, size) || walkers.Exists(o => Flat(o.At - p) < (o.Size + size + 0.05f) * (o.Size + size + 0.05f)))
                        continue;
                    at = p;
                    return true;
                }
            return false;
        }

        void UpdateCrow(Crow c, float time, float dt)
        {
            if (!c.Flying)
            {
                if (player != null && LifeMath.Startled(c.Body.position, player.position))
                {
                    Vector3 away = c.Body.position - player.position;
                    away.y = 0f;
                    TakeOff(c, time, away, 8f);
                }
                else if (Seen(c.Body.position))
                {
                    // pecking now and then
                    float peck = Mathf.Max(0f, Mathf.Sin(time * 1.3f + c.Perch.x)) * 20f;
                    c.Body.rotation = Quaternion.Euler(0f, c.Yaw, 0f) * Quaternion.Euler(peck, 0f, 0f) * crowModel.transform.rotation;
                }
                return;
            }

            // they keep flying until they may land: the player gone and the perch out of sight
            bool land = time >= c.AwayUntil && (player == null || !LifeMath.Startled(c.Perch, player.position)) && !Seen(c.Perch);
            if (!land)
            {
                c.Body.position += c.FlyDirection * 5f * dt;
                float flap = Mathf.Sin(time * 22f) * 50f;
                if (c.WingL != null)
                    c.WingL.localRotation = Quaternion.Euler(0f, flap, 0f);
                if (c.WingR != null)
                    c.WingR.localRotation = Quaternion.Euler(0f, -flap, 0f);
                return;
            }

            c.Flying = false;
            c.Body.position = c.Perch;
            if (c.WingL != null)
                c.WingL.localRotation = Quaternion.identity;
            if (c.WingR != null)
                c.WingR.localRotation = Quaternion.identity;
        }
    }
}
