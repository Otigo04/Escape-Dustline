using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // Something heavy that goes down into the ground and comes up again: a stone of Eternal Death, or one of the great rocks
    // of the arena. Only the picture moves; the collider is there or not, so nobody is lifted, and whoever stands in the
    // way is pushed aside when it comes up.
    public sealed class LampmanStone
    {
        static readonly Color Dust = new Color(0.36f, 0.31f, 0.35f);

        readonly Transform root;
        readonly Collider[] colliders;
        readonly Renderer[] renderers;
        readonly NavMeshObstacle[] obstacles;
        readonly Vector3 stands;
        readonly float radius, height;
        // built by the boss, not by the map
        readonly bool own;
        float up, goal, speed;

        public Vector3 Ground => stands;
        public float Radius => radius;
        public bool Exists => root != null;
        // solid: it stops the beam
        public bool Stands { get; private set; }
        public bool Moving => !Mathf.Approximately(up, goal);

        LampmanStone(Transform root, float radius, float height, bool own, bool up)
        {
            this.root = root;
            this.radius = radius;
            this.height = height;
            this.own = own;
            stands = root.position;
            colliders = root.GetComponentsInChildren<Collider>(true);
            // not the boxes of the kit: they are for colliding only and stay unseen (grey blocks otherwise)
            renderers = System.Array.FindAll(root.GetComponentsInChildren<Renderer>(true), r => !IsBox(r));
            obstacles = root.GetComponentsInChildren<NavMeshObstacle>(true);
            this.up = goal = up ? 1f : 0f;
            Stands = up;
            if (!up)
            {
                Solid(false);
                Place();
            }
        }

        // A rock that is already there.
        public static LampmanStone Of(GameObject rock, float radius, float height) => new LampmanStone(rock.transform, radius, height, false, true);

        // A new stone under the ground.
        public static LampmanStone Create(GameObject model, Vector3 ground, float radius, float height, float turn)
        {
            Transform t = new GameObject("Eternal Stone").transform;
            t.SetPositionAndRotation(ground, Quaternion.Euler(0f, turn, 0f));
            GameObject look = model != null ? Object.Instantiate(model, t) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            foreach (Collider c in look.GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
                Remove(c);
            }
            // the boxes of the kit are for colliding only
            foreach (Renderer r in look.GetComponentsInChildren<Renderer>(true))
                if (IsBox(r))
                {
                    r.enabled = false;
                    Remove(r);
                }
            if (model == null)
            {
                look.transform.SetParent(t, false);
                look.transform.localPosition = Vector3.up * (height * 0.5f);
                look.transform.localScale = new Vector3(radius * 1.8f, height, radius * 1.4f);
                look.GetComponent<Renderer>().sharedMaterial = EnemyAccents.MaterialFor(Dust, false);
            }
            // reaches through the ground, so it is as wide as it looks where people stand
            var body = new GameObject("Body").AddComponent<CapsuleCollider>();
            body.transform.SetParent(t, false);
            body.radius = radius;
            body.height = height + 2f * radius;
            body.center = Vector3.up * (height * 0.5f);
            var hole = body.gameObject.AddComponent<NavMeshObstacle>();
            hole.shape = NavMeshObstacleShape.Capsule;
            hole.radius = radius;
            hole.height = height;
            hole.center = Vector3.up * (height * 0.5f);
            hole.carving = true;
            return new LampmanStone(t, radius, height, true, false);
        }

        public void Rise(float seconds) => Go(1f, seconds);
        public void Sink(float seconds) => Go(0f, seconds);

        void Go(float to, float seconds)
        {
            if (root == null)
                return;
            goal = to;
            speed = 1f / Mathf.Max(0.01f, seconds);
            bool solid = to > 0.5f;
            if (solid == Stands)
                return;
            Stands = solid;
            Solid(solid);
            if (solid)
                PushOut();
            CombatFx.Shatter(stands, DestructibleKind.Sandbag, Dust, radius);
        }

        public void Tick(float dt)
        {
            if (root == null || !Moving)
                return;
            up = Mathf.MoveTowards(up, goal, speed * dt);
            Place();
        }

        // At once, without a picture: the fight is over or the scene goes.
        public void Set(bool standing)
        {
            if (root == null)
                return;
            up = goal = standing ? 1f : 0f;
            bool was = Stands;
            Stands = standing;
            Solid(standing);
            Place();
            if (standing && !was)
                PushOut();
        }

        public void Shatter()
        {
            if (root == null || !Stands)
                return;
            Set(false);
            for (int i = 0; i < 3; i++)
                CombatFx.Shatter(stands + Vector3.up * (height * i * 0.3f), DestructibleKind.Sandbag, Dust, 2.4f);
        }

        public void Destroy()
        {
            if (own && root != null)
                Remove(root.gameObject);
        }

        static bool IsBox(Renderer r) => r.name.StartsWith("COL_", System.StringComparison.Ordinal);

        // also in the tests
        static void Remove(Object thing)
        {
            if (Application.isPlaying)
                Object.Destroy(thing);
            else
                Object.DestroyImmediate(thing);
        }

        void Solid(bool on)
        {
            foreach (Collider c in colliders)
                if (c != null)
                    c.enabled = on;
            foreach (NavMeshObstacle o in obstacles)
                if (o != null)
                    o.enabled = on;
        }

        void Place()
        {
            // out of the ground fast, then slower
            float share = 1f - (1f - up) * (1f - up);
            root.position = stands + Vector3.down * ((1f - share) * (height + 0.3f));
            bool seen = up > 0f;
            foreach (Renderer r in renderers)
                if (r != null && r.enabled != seen)
                    r.enabled = seen;
        }

        // Nobody is caught inside it.
        void PushOut()
        {
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
            {
                Vector3 away = all[i].transform.position - stands;
                away.y = 0f;
                float far = away.magnitude, room = radius + 0.5f * all[i].transform.lossyScale.x + 0.1f;
                if (all[i].IsDead || far >= room || !all[i].TryGetComponent(out CharacterController body))
                    continue;
                bool was = body.enabled;
                body.enabled = false;
                all[i].transform.position += (far > 0.05f ? away / far : Vector3.forward) * (room - far);
                body.enabled = was;
            }
            Physics.SyncTransforms();
        }
    }
}
