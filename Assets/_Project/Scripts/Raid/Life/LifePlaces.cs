using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Finds free ground in the open on a raid map: the plan of the map says yes (LifePlan.Fits), nothing solid stands there,
    // the sky is free above it, the player can walk there, and there is room to pass on every side.
    public sealed class LifePlaces
    {
        const float SkyHeight = 40f, FromExit = 7f, FromCrate = 2.5f, Pass = 1f;
        static readonly RaycastHit[] hits = new RaycastHit[24];
        static readonly Collider[] touched = new Collider[8];

        readonly string mapId;
        readonly System.Random random;
        readonly ExtractionZone[] exits;
        readonly List<Vector3> taken = new List<Vector3>();
        readonly NavMeshPath path = new NavMeshPath();

        public LifePlaces(string mapId, int seed)
        {
            this.mapId = mapId;
            random = new System.Random(seed ^ 0x2C9);
            exits = Object.FindObjectsByType<ExtractionZone>();
        }

        // Somewhere on the map, away from what this has given out before. unseen: not where the camera looks.
        public bool Anywhere(Vector3 player, float radius, float apart, bool unseen, int tries, out Vector3 at)
        {
            float half = LifePlan.HalfOf(mapId);
            Camera view = unseen ? Camera.main : null;
            for (int i = 0; i < tries; i++)
            {
                var flat = new Vector2(Mathf.Lerp(-half, half, Next()), Mathf.Lerp(-half, half, Next()));
                if (!Free(flat, player, radius, out at) || Near(at, apart) || Flat(at - player) < 9f * 9f)
                    continue;
                if (view != null && RangedEnemy.IsOnScreen(view, at, -0.15f))
                    continue;
                taken.Add(at);
                return true;
            }
            at = Vector3.zero;
            return false;
        }

        // In a ring around a place.
        public bool Around(Vector3 middle, float from, float to, Vector3 player, float radius, int tries, out Vector3 at)
        {
            for (int i = 0; i < tries; i++)
            {
                float angle = Next() * Mathf.PI * 2f, far = Mathf.Lerp(from, to, Next());
                var flat = new Vector2(middle.x + Mathf.Cos(angle) * far, middle.z + Mathf.Sin(angle) * far);
                if (Free(flat, player, radius, out at) && !Near(at, 3f + radius))
                    return true;
            }
            at = Vector3.zero;
            return false;
        }

        float Next() => (float)random.NextDouble();

        static float Flat(Vector3 v) => v.x * v.x + v.z * v.z;

        bool Near(Vector3 at, float within)
        {
            foreach (Vector3 other in taken)
                if (Flat(at - other) < within * within)
                    return true;
            return false;
        }

        bool Free(Vector2 flat, Vector3 player, float radius, out Vector3 at)
        {
            at = Vector3.zero;
            if (!LifePlan.Fits(mapId, flat, radius) || !Ground(flat, out at))
                return false;
            if (!NavMesh.SamplePosition(at, out NavMeshHit on, 0.5f, NavMesh.AllAreas) || Flat(on.position - at) > 0.04f)
                return false;
            // nobody gets stuck behind it, and no gate is blocked by it
            if (NavMesh.FindClosestEdge(on.position, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance < radius + Pass)
                return false;
            var half = new Vector3(radius, 0.7f, radius);
            if (Physics.OverlapBoxNonAlloc(at + Vector3.up * 0.95f, half, touched, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore) > 0)
                return false;
            foreach (ExtractionZone exit in exits)
                if (exit != null && Flat(exit.transform.position - at) < FromExit * FromExit)
                    return false;
            foreach (LootContainer container in LootContainer.Active)
                if (Flat(container.transform.position - at) < (FromCrate + radius) * (FromCrate + radius))
                    return false;
            return NavMesh.SamplePosition(player, out NavMeshHit feet, 2.5f, NavMesh.AllAreas)
                   && NavMesh.CalculatePath(feet.position, on.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        // The highest thing under the sky has to be flat ground, not a roof and not a crown.
        static bool Ground(Vector2 flat, out Vector3 at)
        {
            at = Vector3.zero;
            int count = Physics.RaycastNonAlloc(new Vector3(flat.x, SkyHeight, flat.y), Vector3.down, hits, SkyHeight + 12f, ~0, QueryTriggerInteraction.Ignore);
            int best = -1;
            for (int i = 0; i < count; i++)
                if (best < 0 || hits[i].point.y > hits[best].point.y)
                    best = i;
            if (best < 0 || hits[best].normal.y < 0.99f)
                return false;
            at = hits[best].point;
            return true;
        }
    }
}
