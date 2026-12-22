using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // What the mechanics of the quarry share: models of QuarryContent, blockers on the NavMesh, and hits that count for
    // whoever set them off.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryModels
    {
        public static readonly Color Stone = new Color(0.8f, 0.745f, 0.624f), StoneDark = new Color(0.647f, 0.573f, 0.435f), Gold = new Color(0.851f, 0.643f, 0.255f);
        public static readonly Color Yellow = new Color(0.878f, 0.647f, 0.149f), Rust = new Color(0.612f, 0.322f, 0.188f), Steel = new Color(0.435f, 0.478f, 0.502f);
        public static readonly Color Red = new Color(1f, 0.29f, 0.18f), Amber = new Color(1f, 0.7f, 0.28f);

        static QuarryContent content;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => content = null;

        // A copy without colliders to bump into, or null. solid: it keeps them.
        public static Transform Make(string model, Transform parent, Vector3 at, float yaw, bool solid = false)
        {
            if (content == null)
                content = QuarryContent.Load();
            GameObject prefab = content != null ? content.Get(model) : null;
            if (prefab == null)
                return null;
            Transform made = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), parent).transform;
            made.name = model;
            foreach (Collider c in made.GetComponentsInChildren<Collider>(true))
                c.enabled &= solid;
            foreach (Renderer r in made.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("COL_", System.StringComparison.Ordinal))
                    r.enabled = false;
                r.renderingLayerMask |= NightFill.FillLayer;
            }
            return made;
        }

        public static Transform Empty(string name, Transform parent, Vector3 at, float yaw = 0f)
        {
            Transform made = new GameObject(name).transform;
            made.SetParent(parent, false);
            made.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return made;
        }

        // The parts with this name, not what hangs inside them under the same name.
        public static void Parts(Transform root, string prefix, List<Transform> into)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.name.StartsWith(prefix, System.StringComparison.Ordinal) && !t.parent.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    into.Add(t);
        }

        // The lamps of a placed model, to switch.
        public static Renderer[] Lamps(string prefix, Vector3 around, float within)
        {
            var found = new List<Transform>();
            ForestModels.InScene(prefix, around, within, found);
            var lamps = new List<Renderer>();
            foreach (Transform t in found)
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                    if (!lamps.Contains(r))
                        lamps.Add(r);
            return lamps.ToArray();
        }

        public static void Switch(Renderer[] lamps, bool on)
        {
            foreach (Renderer lamp in lamps)
                if (lamp != null && lamp.enabled != on)
                    lamp.enabled = on;
        }

        // Nobody walks through here: the path finding goes around it. Its size is in the space of the parent.
        public static NavMeshObstacle Block(Transform parent, Vector3 center, Vector3 size)
        {
            var obstacle = parent.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = center;
            obstacle.size = size;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            return obstacle;
        }

        // Hits in the name of a mechanic. A HazardZone without a shape does nothing by itself, but it knows the rules: a boss
        // is never killed by the map, and kills count for the player only when he set it off.
        public static HazardZone Hand(Transform parent, string name) => Empty(name, parent, parent.position).gameObject.AddComponent<HazardZone>();

        public static bool IsBoss(Health body) => ForestBodies.IsBoss(body);

        public static float Feet(Health body) => World.Storeys.Feet(body.transform);

        // The nearest place on this storey where one can stand.
        public static bool Stand(Vector3 ground, float within, out Vector3 at)
        {
            at = ground;
            if (!NavMesh.SamplePosition(ground, out NavMeshHit hit, within, NavMesh.AllAreas) || !World.Storeys.Same(hit.position.y, ground.y))
                return false;
            at = hit.position;
            return true;
        }

        // Puts a body with its feet on the ground here.
        public static void PutDown(Transform body, Vector3 ground) => ForestBodies.Move(body, ground + Vector3.up * (ForestBodies.Middle * body.lossyScale.y + 0.05f));

        // Nobody alive within this distance on the storey of the point: something solid may appear.
        public static bool Clear(Vector3 ground, float radius)
        {
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || !World.Storeys.Same(Feet(body), ground.y))
                    continue;
                float dx = body.transform.position.x - ground.x, dz = body.transform.position.z - ground.z;
                if (dx * dx + dz * dz < radius * radius)
                    return false;
            }
            return true;
        }

        // How loud and how much of a jolt something is for the player, 1 next to it, 0 from this far on.
        public static float Near(Vector3 at, float within)
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.Player == null)
                return 0f;
            Vector3 d = manager.Player.transform.position - at;
            d.y = 0f;
            return 1f - Mathf.Clamp01(d.magnitude / within);
        }
    }
}
