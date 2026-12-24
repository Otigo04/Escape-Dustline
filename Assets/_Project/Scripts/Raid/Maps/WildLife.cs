using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The animals of a raid map: cats, dogs, rats and hens roam around their home, crows and pigeons peck and lift off when
    // the player comes close. Where they live comes from the map's dressing (Life). They keep to the NavMesh, so no wall, no
    // fence and no shut door is walked through, and they make way for the player. No sounds, no effect on the fight. Only
    // what the camera sees moves.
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
        // the height a shut door or a crate is felt at
        const float Whiskers = 0.3f;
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
            public float Speed, Radius, WaitUntil, NextFlight, Yaw, Now, Phase, Height;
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

        List<LifeSpot> given;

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
            foreach (LifeSpot spot in given ?? (map == Map.Valeria ? ValeriaDressing.Life() : SuburbsDressing.Life()))
            {
                switch (spot.Kind)
                {
                    case "Cat": AddWalker(catModel, spot.Position, CatSpeed, 4f); break;
                    case "Dog": AddWalker(dogModel, spot.Position, DogSpeed, 7f); break;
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
                        AddWalker(catModel, spot.Position, RatSpeed, 3f, 0.38f, new Color(0.42f, 0.38f, 0.36f));
                        break;
                    case "Hen":
                        for (int i = 0; i < 4; i++)
                            AddWalker(henModel, spot.Position + new Vector3((i % 2) * 0.9f - 0.45f, 0f, (i / 2) * 0.9f - 0.45f), HenSpeed, 2.2f);
                        break;
                }
            }
        }

        void Update()
        {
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

        void AddWalker(GameObject model, Vector3 home, float speed, float radius, float scale = 1f, Color? tint = null)
        {
            if (model == null)
                return;
            GameObject body = Instantiate(model, home, model.transform.rotation, transform);
            body.transform.localScale *= scale;
            if (scale < 1f)
                NoShadows(body);
            if (tint.HasValue)
                Tint(body, tint.Value);
            // home is where it can walk; without such a place it stays put
            if (NavMesh.SamplePosition(home, out NavMeshHit ground, 2f, NavMesh.AllAreas))
                home = new Vector3(ground.position.x, home.y, ground.position.z);
            else
                radius = 0f;
            int seed = walkers.Count + 11;
            var w = new Walker
            {
                Body = body.transform, Model = model.transform.rotation, Home = home, At = home, Speed = speed, Radius = radius, Seed = seed,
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
            // a wide turn must not lead it into a wall: there it keeps to the straight way, which is free
            if (NavMesh.Raycast(OnMesh(before), OnMesh(w.At), out NavMeshHit _, NavMesh.AllAreas))
                w.At = Vector3.MoveTowards(before, new Vector3(goal.x, before.y, goal.z), w.Now * dt);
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
            if (!NavMesh.SamplePosition(to, out NavMeshHit goal, 1f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(OnMesh(w.At), goal.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            int count = path.GetCornersNonAlloc(w.Corners);
            if (count < 2 || count >= MostCorners)
                return false;
            float length = 0f;
            for (int i = 1; i < count; i++)
            {
                length += Vector3.Distance(w.Corners[i - 1], w.Corners[i]);
                if (length > w.Radius * 2f + 4f || Stands(w.Corners[i - 1], w.Corners[i]))
                    return false;
            }
            w.Corner = 1;
            w.Count = count;
            return true;
        }

        bool Stands(Vector3 from, Vector3 to)
        {
            from.y = GroundAt(from) + Whiskers;
            to.y = GroundAt(to) + Whiskers;
            Vector3 way = to - from;
            int count = Physics.RaycastNonAlloc(from, way.normalized, felt, way.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!(felt[i].collider is CharacterController))
                    return true;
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
