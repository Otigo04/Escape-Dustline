using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // The animals of a raid map: cats, dogs, rats and hens roam around their home, crows and pigeons peck and lift off when
    // the player comes close. Where they live comes from the map's dressing (Life). No sounds, no collision, no effect on
    // the fight. Only what the camera sees moves.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class WildLife : MonoBehaviour
    {
        public enum Map { Suburbs, Valeria }

        [SerializeField] Map map;
        [SerializeField] GameObject catModel;
        [SerializeField] GameObject dogModel;
        [SerializeField] GameObject crowModel;
        [SerializeField] GameObject henModel;

        const float ScreenMargin = -0.25f;
        const float CatSpeed = 0.9f, DogSpeed = 1.5f, RatSpeed = 2.4f, HenSpeed = 0.6f;

        sealed class Walker
        {
            public Transform Body;
            // the turn the FBX root brings along (Blender axes)
            public Quaternion Model;
            public Vector3 Home, Target;
            public float Speed, Radius, WaitUntil, Bob;
            public int Seed, Step;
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

        void Start()
        {
            cam = Camera.main;
            PlayerController controller = FindAnyObjectByType<PlayerController>();
            player = controller != null ? controller.transform : null;
            foreach (LifeSpot spot in map == Map.Valeria ? ValeriaDressing.Life() : SuburbsDressing.Life())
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
            walkers.Add(new Walker { Body = body.transform, Model = model.transform.rotation, Home = home, Target = home, Speed = speed, Radius = radius, Seed = walkers.Count + 11 });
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
            if (!Seen(w.Body.position))
                return;

            Vector3 to = w.Target - w.Body.position;
            to.y = 0f;
            if (to.magnitude < 0.2f)
            {
                if (time < w.WaitUntil)
                    return;
                w.Step++;
                w.Target = LifeMath.Wander(w.Home, w.Radius, w.Seed, w.Step);
                // pause before the next stroll
                w.WaitUntil = time + 1.5f + (w.Step % 4);
                return;
            }

            Vector3 step = to.normalized * Mathf.Min(w.Speed * dt, to.magnitude);
            w.Bob += dt * w.Speed * 9f;
            Vector3 p = w.Body.position + step;
            p.y = Mathf.Abs(Mathf.Sin(w.Bob)) * 0.04f;
            w.Body.position = p;
            w.Body.rotation = Quaternion.RotateTowards(w.Body.rotation, Quaternion.LookRotation(to) * w.Model, 360f * dt);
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
